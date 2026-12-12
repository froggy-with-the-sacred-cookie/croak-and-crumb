using System.Collections.Generic;
using Froggy.Deplacement;
using Froggy.Especes;
using Froggy.Interface;
using Froggy.Objets;
using Froggy.Regles;
using UnityEngine;
using UnityEngine.Rendering;

namespace Froggy.Personnages
{
    /// <summary>
    /// Ce qui se voit du dash d'une Froggy (11 décembre 2026, ReglesVueDash) : poussière au départ, images rémanentes et
    /// traits de vitesse pendant le geste, dérapage à l'arrivée. Le choc, lui, passe par RetourCoup et CartoonCoup
    /// (PartieDash.Appliquer). PartieDash le pose sur chaque Froggy qui dashe, la sienne comme celles des autres en
    /// ligne (Partir), et lui dit quand le dash finit sur un choc (Choc).
    ///
    /// Skill rendu-vivant :
    /// - ancré sur la cause : la poussière part des pieds, derrière eux au départ (ils poussent), devant à l'arrivée
    ///   (ils freinent) ; les images rémanentes sont la silhouette elle-même, posée là où elle est passée ;
    /// - varié dans des bornes étroites : éventail tiré au sort, couloirs des traits jamais deux fois les mêmes de suite
    ///   (VueElan.TirerCouloir), tirages d'un générateur à elle (Graine, pour un test) ;
    /// - rien ne s'éteint d'un coup : les images rémanentes s'effacent, la poussière se disperse ;
    /// - cosmétique et local : rien ne se décide d'après lui. Camouflée, la Froggy ne se trahit pas plus que son corps.
    /// Pas de poussière dans l'eau ni en l'air.
    /// </summary>
    [DisallowMultipleComponent]
    public class VueDash : MonoBehaviour
    {
        public const string NomTraits = "Traits du dash", NomPoussiere = "Poussière du dash", NomRemanentes = "Images rémanentes";

        /// <summary>Pour un test : la graine des tirages (0 : celle de la Froggy).</summary>
        public static int Graine;

        /// <summary>Ce qui est parti depuis le début (un test le lit).</summary>
        public int Departs { get; private set; }
        public int RemanentesPosees { get; private set; }
        public int TraitsEmis { get; private set; }
        public int Derapages { get; private set; }

        /// <summary>Le dash se dessine en ce moment.</summary>
        public bool EnCours => t < duree && !coupe;

        private float t = float.PositiveInfinity, duree, vitesse;
        private bool coupe, arrive = true;
        private Vector3 direction;
        private float aEmettre;
        private int posees;
        private int dernierCouloir = -1;
        private System.Random hasard;
        private float hauteur = 1.2f;
        private Collider corps;
        private FroggyApparence apparence;
        private EffetCamouflage camouflage;
        private ParticleSystem traits, poussiere;
        private readonly RaycastHit[] touches = new RaycastHit[8];

        // une image rémanente : une copie figée de chaque maillage du modèle, et son âge
        private class Remanente
        {
            public GameObject Racine;
            public readonly List<(MeshFilter filtre, MeshRenderer rendu)> Morceaux = new List<(MeshFilter, MeshRenderer)>();
            public float Age = float.PositiveInfinity;
            public Color Couleur;
        }

        private readonly List<Remanente> remanentes = new List<Remanente>();
        private MaterialPropertyBlock bloc;
        private static Material materiauRemanente;

        /// <summary>
        /// Un dash part vers « sens », pour « dureeGeste » s, à « vitesseDash » m/s : la poussière du départ tout de suite,
        /// puis les images rémanentes et les traits pendant le geste, le dérapage à la fin.
        /// </summary>
        public void Partir(Vector3 sens, float dureeGeste, float vitesseDash)
        {
            Connaitre();
            sens.y = 0f;
            direction = sens.sqrMagnitude > 1e-4f ? sens.normalized : transform.forward;
            duree = Mathf.Max(0.01f, dureeGeste);
            vitesse = Mathf.Max(0f, vitesseDash);
            t = 0f;
            posees = 0;
            coupe = false;
            arrive = false;
            aEmettre = 0f;
            if (VersionDash.Depart)
            {
                Departs++;
                Souffler(-direction, ReglesVueDash.DepartMin, ReglesVueDash.DepartMax, ReglesVueDash.OuvertureDepart,
                    ReglesVueDash.VitesseDepart, ReglesVueDash.TailleDepart, ReglesVueDash.VieDepart);
            }
            Avancer(0f);   // une image rémanente due dès le départ se pose tout de suite
        }

        /// <summary>Le dash finit sur un choc : plus d'image rémanente, plus de trait, pas de dérapage (l'impact le remplace).</summary>
        public void Choc()
        {
            coupe = true;
            arrive = true;
        }

        private void Update() => Avancer(Time.deltaTime);

        /// <summary>Le temps avance (un test l'appelle hors jeu).</summary>
        public void Avancer(float dt)
        {
            foreach (var r in remanentes)
                if (!float.IsPositiveInfinity(r.Age)) r.Age += dt;

            if (!float.IsPositiveInfinity(t))
            {
                float avant = t;
                t += dt;
                if (!coupe)
                {
                    float apres = Mathf.Min(t, duree);
                    int dues = ReglesVueDash.RemanentesDues(apres, duree);
                    while (posees < dues)
                    {
                        posees++;
                        if (VersionDash.Remanentes) Poser();
                    }
                    if (VersionDash.Traits && avant < duree)
                    {
                        aEmettre += ReglesVueDash.TraitsParDash * (apres - avant) / duree;
                        while (aEmettre >= 1f - 1e-4f)   // la somme des pas peut manquer l'entier d'un cheveu
                        {
                            aEmettre -= 1f;
                            Trait();
                        }
                    }
                }
                if (!arrive && t >= duree)
                {
                    arrive = true;
                    if (VersionDash.Arrivee)
                    {
                        Derapages++;
                        Souffler(direction, ReglesVueDash.ArriveeMin, ReglesVueDash.ArriveeMax, ReglesVueDash.OuvertureArrivee,
                            ReglesVueDash.VitesseArrivee, ReglesVueDash.TailleArrivee, ReglesVueDash.VieArrivee);
                    }
                }
                if (t > duree + 1f) t = float.PositiveInfinity;
            }
            Effacer();
        }

        private void OnDisable()
        {
            t = float.PositiveInfinity;
            arrive = true;
            foreach (var r in remanentes)
            {
                r.Age = float.PositiveInfinity;
                if (r.Racine != null) r.Racine.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            foreach (var r in remanentes)
            {
                foreach (var (filtre, _) in r.Morceaux)
                    if (filtre != null && filtre.sharedMesh != null) Detruire(filtre.sharedMesh);
                if (r.Racine != null) Detruire(r.Racine);
            }
            remanentes.Clear();
        }

        // à la première fois (pas dans Awake : un test le fait tourner hors jeu)
        private void Connaitre()
        {
            if (hasard == null)
            {
                var porteur = GetComponent<PorteurCookies>();
                hasard = new System.Random(Graine != 0 ? Graine : 31 + (porteur != null ? porteur.Joueur : 0) * 7121);
            }
            if (apparence == null) apparence = GetComponent<FroggyApparence>();
            if (corps == null) corps = GetComponent<Collider>();
            if (corps != null && corps.bounds.size.y > 0.2f) hauteur = corps.bounds.size.y;
        }

        private float Tirer() => (float)(hasard.NextDouble() * 2.0 - 1.0);

        private float Opacite()
        {
            if (!Application.isPlaying) return 1f;
            if (camouflage == null) camouflage = FindAnyObjectByType<EffetCamouflage>();
            return camouflage != null ? Mathf.Clamp01(camouflage.Opacite(gameObject)) : 1f;
        }

        // ── les images rémanentes ──

        private void Poser()
        {
            RemanentesPosees++;
            if (!Application.isPlaying) return;
            float alpha = Opacite();
            if (alpha <= 0.02f) return;
            var a = apparence != null ? apparence.Animateur : null;
            if (a == null) return;

            // la plus vieille sert de nouveau (trois au plus par Froggy : un dash les use toutes avant le suivant)
            Remanente r = null;
            foreach (var x in remanentes) if (float.IsPositiveInfinity(x.Age)) { r = x; break; }
            if (r == null && remanentes.Count < ReglesVueDash.MomentsRemanentes.Length) { r = new Remanente(); remanentes.Add(r); }
            if (r == null)
            {
                r = remanentes[0];
                foreach (var x in remanentes) if (x.Age > r.Age) r = x;
            }
            if (!Cuire(r, a)) return;
            var porteur = GetComponent<PorteurCookies>();
            Color joueur = porteur != null && porteur.Joueur > 0 ? HudPartie.CouleurJoueur(porteur.Joueur) : new Color(1f, 0.97f, 0.88f);
            if (Froggy.Socle.Ressenti.EstLocal(gameObject)) alpha *= ReglesVueDash.PartSienne;
            r.Couleur = ReglesVueDash.CouleurRemanente(joueur, alpha);
            r.Age = 0f;
            r.Racine.SetActive(false);   // elle se montre après RetardRemanente (Effacer)
        }

        // la pose du modèle en ce moment, figée dans les maillages de l'image rémanente
        private bool Cuire(Remanente r, Animator a)
        {
            if (r.Racine == null)
            {
                r.Racine = new GameObject(NomRemanentes + " (" + name + ")");
                r.Racine.hideFlags = HideFlags.DontSave;
            }
            int i = 0;
            foreach (var smr in a.GetComponentsInChildren<SkinnedMeshRenderer>(false))
            {
                if (smr.sharedMesh == null || !smr.enabled || smr.name == ModelesEspeces.NomContour || smr.name == RetourCoup.NomCoque
                    || smr.name == ReperageJoueurs.NomDouble) continue;
                if (i >= r.Morceaux.Count)
                {
                    var go = new GameObject("Morceau");
                    go.transform.SetParent(r.Racine.transform, false);
                    var filtre = go.AddComponent<MeshFilter>();
                    filtre.sharedMesh = new Mesh { name = "Image rémanente", hideFlags = HideFlags.DontSave };
                    var rendu = go.AddComponent<MeshRenderer>();
                    rendu.shadowCastingMode = ShadowCastingMode.Off;
                    rendu.receiveShadows = false;
                    rendu.lightProbeUsage = LightProbeUsage.Off;
                    rendu.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    r.Morceaux.Add((filtre, rendu));
                }
                var (f, rd) = r.Morceaux[i++];
                // BakeMesh sans l'échelle : la pose dans l'espace du maillage, sans l'échelle de son objet (×100 dans les
                // FBX) ; l'image prend la place et l'orientation de l'objet, à l'échelle 1
                smr.BakeMesh(f.sharedMesh, false);
                f.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
                f.transform.localScale = Vector3.one;
                var mats = new Material[Mathf.Max(1, f.sharedMesh.subMeshCount)];
                for (int m = 0; m < mats.Length; m++) mats[m] = Materiau();
                rd.sharedMaterials = mats;
                rd.gameObject.SetActive(true);
            }
            for (int k = i; k < r.Morceaux.Count; k++) r.Morceaux[k].rendu.gameObject.SetActive(false);
            return i > 0;
        }

        // chaque image rémanente s'efface, puis s'éteint
        private void Effacer()
        {
            if (!Application.isPlaying) return;
            if (bloc == null) bloc = new MaterialPropertyBlock();
            foreach (var r in remanentes)
            {
                if (r.Racine == null || float.IsPositiveInfinity(r.Age)) continue;
                if (ReglesVueDash.RemanenteFinie(r.Age))
                {
                    r.Age = float.PositiveInfinity;
                    r.Racine.SetActive(false);
                    continue;
                }
                Color c = r.Couleur;
                c.a = ReglesVueDash.Remanente(r.Age) * r.Couleur.a;
                bool visible = c.a > 0.003f;
                if (r.Racine.activeSelf != visible) r.Racine.SetActive(visible);
                if (!visible) continue;
                bloc.SetColor("_BaseColor", c);
                foreach (var (_, rendu) in r.Morceaux) if (rendu != null) rendu.SetPropertyBlock(bloc);
            }
        }

        private static Material Materiau()
        {
            if (materiauRemanente != null) return materiauRemanente;
            var modele = Resources.Load<Material>(RetourCoup.CheminFlash);   // blanc transparent, sans lumière
            if (modele == null) return null;
            materiauRemanente = new Material(modele) { name = "Image rémanente du dash", hideFlags = HideFlags.DontSave };
            return materiauRemanente;
        }

        // ── les traits de vitesse ──

        private void Trait()
        {
            TraitsEmis++;
            if (!Application.isPlaying) return;
            float alpha = Opacite();
            if (alpha <= 0.02f) return;
            PreparerTraits();
            int c = VueElan.TirerCouloir(hasard, dernierCouloir, VueElan.Couloirs.Length);
            dernierCouloir = c;
            Vector3 cote = Vector3.Cross(Vector3.up, direction);
            float x = (VueElan.Couloirs[c].x * 1.1f + Tirer() * VueElan.EcartCouloir) * hauteur;
            float y = (VueElan.Couloirs[c].y + Tirer() * VueElan.EcartCouloir) * hauteur;
            float z = (Tirer() * 0.2f) * hauteur;
            Vector3 bas = corps != null ? new Vector3(transform.position.x, corps.bounds.min.y, transform.position.z) : transform.position;
            traits.Emit(new ParticleSystem.EmitParams
            {
                position = bas + cote * x + Vector3.up * y + direction * z,
                velocity = direction * vitesse * ReglesVueDash.PartHeritee,
                startSize = ReglesVueDash.LargeurTrait * hauteur * (0.85f + 0.3f * (float)hasard.NextDouble()),
                startLifetime = ReglesVueDash.VieTrait * (0.8f + 0.4f * (float)hasard.NextDouble()),
                startColor = new Color(1f, 0.97f, 0.86f, 0.85f * alpha),
                applyShapeToPosition = false,
            }, 1);
        }

        // ── la poussière : en éventail autour de « sens », depuis les pieds ──

        private void Souffler(Vector3 sens, int min, int max, float ouverture, float vitesseBouffee, float taille, float vie)
        {
            if (!Application.isPlaying) return;
            var nage = GetComponent<NageFroggy>();
            if (nage != null && nage.DansLEau) return;
            if (!Sol(out Vector3 sol)) return;
            float alpha = 0.9f * Opacite();
            if (alpha <= 0.02f) return;
            PreparerPoussiere();
            int n = min + hasard.Next(Mathf.Max(1, max - min + 1));
            float k = hauteur;
            for (int i = 0; i < n; i++)
            {
                Vector3 d = Quaternion.AngleAxis(ReglesVueDash.AngleEventail(i, n, ouverture, Tirer()), Vector3.up) * sens;
                float vite = vitesseBouffee * k * (0.6f + 0.4f * (float)hasard.NextDouble());
                poussiere.Emit(new ParticleSystem.EmitParams
                {
                    position = sol + Vector3.up * 0.04f * k + d * 0.1f * k,
                    velocity = (d + Vector3.up * 0.28f) * vite,
                    startSize = taille * k * (0.8f + 0.4f * (float)hasard.NextDouble()),
                    startLifetime = vie * (0.8f + 0.4f * (float)hasard.NextDouble()),
                    rotation = (float)hasard.NextDouble() * 360f,
                    startColor = new Color(0.95f, 0.9f, 0.78f, alpha),
                    applyShapeToPosition = false,
                }, 1);
            }
        }

        // le sol sous la Froggy, pas l'eau (une ZoneEau croisée avant le sol : pas de poussière)
        private bool Sol(out Vector3 point)
        {
            point = default;
            float bas = corps != null ? corps.bounds.min.y : transform.position.y - hauteur * 0.5f;
            Vector3 depart = transform.position + Vector3.up * 0.1f;
            float portee = depart.y - bas + 0.3f;
            int n = gameObject.scene.GetPhysicsScene().Raycast(depart, Vector3.down, touches, portee, ~0, QueryTriggerInteraction.Collide);
            float meilleur = float.PositiveInfinity;
            bool eau = false;
            for (int i = 0; i < n; i++)
            {
                var h = touches[i];
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (h.collider.isTrigger)
                {
                    if (h.collider.GetComponentInParent<ZoneEau>() != null) eau = true;
                    continue;
                }
                if (h.distance < meilleur) { meilleur = h.distance; point = h.point; }
            }
            return !eau && meilleur < float.PositiveInfinity;
        }

        private void PreparerTraits()
        {
            if (traits != null) return;
            var ps = Systeme(NomTraits, 64);
            var taille = ps.sizeOverLifetime;
            taille.enabled = true;   // il grossit vite puis s'amincit
            taille.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f, 0f, 6f), new Keyframe(0.18f, 1f), new Keyframe(1f, 0f, -1.2f, 0f)));
            Fondu(ps, 0.2f);
            var rendu = ps.GetComponent<ParticleSystemRenderer>();
            rendu.renderMode = ParticleSystemRenderMode.Stretch;   // étiré dans le sens de sa vitesse : celui du dash
            rendu.lengthScale = ReglesVueDash.LongueurTrait;
            rendu.velocityScale = 0f;
            rendu.sharedMaterial = DessinsCoup.Materiau(DessinsCoup.Point);
            ps.Play();
            traits = ps;
        }

        private void PreparerPoussiere()
        {
            if (poussiere != null) return;
            var ps = Systeme(NomPoussiere, 32);
            var principal = ps.main;
            principal.gravityModifier = -0.03f;
            var vitesseVie = ps.velocityOverLifetime;
            vitesseVie.enabled = true;   // elle part vite et s'arrête
            vitesseVie.speedModifier = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f, 0f, -3f), new Keyframe(1f, 0.05f)));
            var taille = ps.sizeOverLifetime;
            taille.enabled = true;
            taille.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f, 0f, 3f), new Keyframe(1f, 1.35f, 0.2f, 0f)));
            Fondu(ps, 0.45f);
            var rendu = ps.GetComponent<ParticleSystemRenderer>();
            rendu.renderMode = ParticleSystemRenderMode.Billboard;
            rendu.sharedMaterial = DessinsCoup.Materiau(DessinsCoup.Bouffee);
            ps.Play();
            poussiere = ps;
        }

        // un système sans émission propre, dans le monde (ce qui est né reste où il est né), sous la Froggy
        private ParticleSystem Systeme(string nom, int max)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var principal = ps.main;
            principal.loop = true;
            principal.playOnAwake = false;
            principal.simulationSpace = ParticleSystemSimulationSpace.World;
            principal.maxParticles = max;
            principal.startSpeed = 0f;
            var emission = ps.emission;
            emission.enabled = false;
            var forme = ps.shape;
            forme.enabled = false;
            var rendu = go.GetComponent<ParticleSystemRenderer>();
            rendu.shadowCastingMode = ShadowCastingMode.Off;
            rendu.receiveShadows = false;
            return ps;
        }

        // l'opacité d'une particule au cours de sa vie : elle entre vite et s'efface (« plein » : jusqu'où elle reste pleine)
        private static void Fondu(ParticleSystem ps, float plein)
        {
            var couleur = ps.colorOverLifetime;
            couleur.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.85f, Mathf.Max(0.1f, plein)), new GradientAlphaKey(0f, 1f) });
            couleur.color = new ParticleSystem.MinMaxGradient(g);
        }

        private static void Detruire(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }
    }
}
