using System.Collections.Generic;
using Froggy.Deplacement;
using Froggy.Objets;
using Froggy.Regles;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Froggy.Personnages
{
    /// <summary>
    /// Les éléments cartoon de la torgnole (11 décembre 2026, demandés par Florent, TODOLIST § 2). L'étoile d'impact est
    /// dans RetourCoup (à la place de l'anneau) ; ici, le reste :
    /// - sur le frappeur (Elan, à « coup donné », touché ou raté) : deux traits de vitesse, sur la main droite et
    ///   l'avant-bras, de la fin de l'armée au contact (ReglesImpact.Traits) ;
    /// - sur la cible (Encaisser, au contact, appelé par RetourCoup) : trois étoiles qui tournent au-dessus de sa tête une
    ///   seconde (un deuxième coup les relance, il ne les empile pas), une poussière sous ses pieds quand elle recule
    ///   (au sol seulement, pas dans l'eau), et en option un « PAF ! » qui saute de l'impact (un mot dans le monde, tourné
    ///   vers la caméra, comme les étoiles).
    /// Chaque élément se coupe dans Froggy ▸ Personnages ▸ Torgnole cartoon (VersionCartoon). Les valeurs sont dans
    /// ReglesImpact (PROVISOIRES). Tout est local et cosmétique ; camouflée, la Froggy ne se trahit pas plus que son corps
    /// (opacité d'EffetCamouflage). Le hasard (phase du tour, bouffées, mot) vient d'un System.Random propre à la Froggy.
    /// GestesPartie le pose seul sur chaque Froggy, comme RetourCoup.
    /// </summary>
    [DisallowMultipleComponent]
    public class CartoonCoup : MonoBehaviour
    {
        public const string NomEtoiles = "Étoiles qui tournent", NomTrait = "Trait de vitesse";

        /// <summary>Les traits lancés par ce frappeur depuis le début (un test le lit).</summary>
        public int Elans { get; private set; }

        /// <summary>Les étourdissements, poussières et mots demandés sur cette cible (un test les lit).</summary>
        public int Etourdissements { get; private set; }
        public int Poussieres { get; private set; }
        public int Mots { get; private set; }

        /// <summary>Le dernier mot montré (null : aucun).</summary>
        public string DernierMot { get; private set; }

        /// <summary>Le temps depuis le dernier étourdissement, en s (l'infini : aucun).</summary>
        public float DepuisEtourdi => etourdi;

        /// <summary>Les étoiles tournent en ce moment.</summary>
        public bool Etourdi => etourdi < dureeEtourdi;

        /// <summary>Combien de temps tournent les étoiles du dernier coup, en s.</summary>
        public float DureeEtourdi => dureeEtourdi;

        /// <summary>Les traits de vitesse sont tracés en ce moment.</summary>
        public bool TraitsTraces { get; private set; }

        private float elan = float.PositiveInfinity, contactElan, opaciteElan = 1f;
        private float etourdi = float.PositiveInfinity, phase, inclinaison, dureeEtourdi = ReglesImpact.DureeEtourdi;
        private float avantPoussiere = -1f;
        private Vector3 sensPoussiere;
        private float mot = float.PositiveInfinity, rotationMot;
        private int dernierMot = -1;
        private Vector3 pointMot;
        private float opacite = 1f;
        private System.Random hasard;

        private FroggyApparence apparence;
        private Animator animateurConnu;
        private bool connu;
        private Transform tete, main, avantBras;
        private float hauteur = 1f, auDessusTete = 0.15f;
        private TrailRenderer traitMain, traitBras;
        private Transform groupeEtoiles;
        private readonly List<MeshRenderer> etoiles = new List<MeshRenderer>();
        private MaterialPropertyBlock bloc;
        private ParticleSystem bouffees;
        private Text texteMot;
        private GameObject motCanevas;   // le canevas du mot (Text.canvas rend null quand il est caché)
        private EffetCamouflage camouflage;

        // ── ce qui part ──

        /// <summary>Le frappeur lance son geste : les traits partent à la fin de l'armée et s'arrêtent après « contact ».</summary>
        public void Elan(float contact)
        {
            if (!VersionCartoon.Traits) return;
            Elans++;
            elan = 0f;
            contactElan = contact;
            opaciteElan = Opacite();
        }

        /// <summary>
        /// La cible est touchée en « point » (là où naît l'éclat), dans le sens « sens » ; elle reculera dans « avantRecul »
        /// secondes. « opaciteCible » : 1, ou celle de son camouflage. « etourdi » : combien de temps les étoiles
        /// tournent au-dessus de sa tête (0 : pas d'étoiles, une bousculade).
        /// </summary>
        public void Encaisser(Vector3 point, Vector3 sens, float opaciteCible, float avantRecul,
            float etourdi = ReglesImpact.DureeEtourdi)
        {
            opacite = Mathf.Clamp01(opaciteCible);
            Hasard();
            if (VersionCartoon.Etourdi && etourdi > 0f)
            {
                Etourdissements++;
                dureeEtourdi = etourdi;
                this.etourdi = 0f;
                phase = (float)(hasard.NextDouble() * 2.0 * Mathf.PI);
                inclinaison = ((float)hasard.NextDouble() * 2f - 1f) * 12f;
            }
            if (VersionCartoon.Poussiere)
            {
                Poussieres++;
                avantPoussiere = Mathf.Max(0f, avantRecul);
                sensPoussiere = sens;
            }
            if (VersionCartoon.Onomatopee)
            {
                Mots++;
                dernierMot = ReglesImpact.Mot(dernierMot, hasard);
                DernierMot = ReglesImpact.Mots[dernierMot];
                mot = 0f;
                pointMot = point;
                rotationMot = ((float)hasard.NextDouble() * 2f - 1f) * 12f;
            }
        }

        private void Update() => Avancer(Time.deltaTime);

        /// <summary>Le temps avance (un test l'appelle hors jeu).</summary>
        public void Avancer(float dt)
        {
            if (!float.IsPositiveInfinity(elan))
            {
                elan += dt;
                bool voulu = ReglesImpact.Traits(elan, contactElan);
                if (voulu != TraitsTraces) Tracer(voulu);
                if (elan > contactElan + 1f) elan = float.PositiveInfinity;
            }
            if (etourdi < dureeEtourdi) etourdi += dt;
            if (avantPoussiere >= 0f)
            {
                avantPoussiere -= dt;
                if (avantPoussiere < 0f) Soulever();
            }
            if (mot < ReglesImpact.DureeMot) mot += dt;
        }

        private void LateUpdate()
        {
            PlacerEtoiles();
            PlacerMot();
        }

        private void OnEnable() => RenderPipelineManager.beginCameraRendering += Orienter;

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Orienter;
            if (TraitsTraces) Tracer(false);
            elan = etourdi = mot = float.PositiveInfinity;
            avantPoussiere = -1f;
            if (groupeEtoiles != null) groupeEtoiles.gameObject.SetActive(false);
            if (motCanevas != null) motCanevas.SetActive(false);
        }

        private void OnDestroy()
        {
            if (motCanevas != null) Detruire(motCanevas);
        }

        private void Hasard()
        {
            if (hasard != null) return;
            var porteur = GetComponent<PorteurCookies>();
            hasard = new System.Random(7 + (porteur != null ? porteur.Joueur : 0) * 6007);
        }

        private float Opacite()
        {
            if (!Application.isPlaying) return 1f;
            if (camouflage == null) camouflage = FindAnyObjectByType<EffetCamouflage>();
            return camouflage != null ? Mathf.Clamp01(camouflage.Opacite(gameObject)) : 1f;
        }

        // ── les ancrages : la tête, la main et l'avant-bras du modèle affiché (il change avec l'espèce) ──

        private void Connaitre()
        {
            if (apparence == null) apparence = GetComponent<FroggyApparence>();
            Animator a = apparence != null ? apparence.Animateur : null;
            if (connu && a == animateurConnu && (a == null || tete != null)) return;
            connu = true;
            animateurConnu = a;
            if (traitMain != null) Detruire(traitMain.gameObject);
            if (traitBras != null) Detruire(traitBras.gameObject);
            traitMain = traitBras = null;
            tete = main = avantBras = null;
            hauteur = 1f;
            if (a == null) return;

            Bounds b = default;
            bool premier = true;
            foreach (var smr in a.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null || smr.name == RetourCoup.NomCoque) continue;
                if (premier) { b = smr.bounds; premier = false; }
                else b.Encapsulate(smr.bounds);
            }
            if (!premier && b.size.y > 0.05f) hauteur = b.size.y;
            if (!a.isHuman) return;
            tete = a.GetBoneTransform(HumanBodyBones.Head);
            main = a.GetBoneTransform(HumanBodyBones.RightHand);
            avantBras = a.GetBoneTransform(HumanBodyBones.RightLowerArm);
            auDessusTete = tete != null && !premier ? Mathf.Max(0.05f * hauteur, b.max.y - tete.position.y) : 0.15f * hauteur;
        }

        // ── les traits de vitesse ──

        private void Tracer(bool oui)
        {
            TraitsTraces = oui;
            if (!Application.isPlaying) return;
            Connaitre();
            if (oui && opaciteElan < 0.05f) return;
            if (oui)
            {
                if (traitMain == null && main != null) traitMain = Trainee(main, 1f);
                if (traitBras == null && avantBras != null) traitBras = Trainee(avantBras, 0.7f);
            }
            foreach (var t in new[] { traitMain, traitBras })
            {
                if (t == null) continue;
                if (oui)
                {
                    t.Clear();
                    t.colorGradient = Degrade(opaciteElan);
                }
                t.emitting = oui;
            }
        }

        private TrailRenderer Trainee(Transform os, float largeur)
        {
            var go = new GameObject(NomTrait);
            go.transform.SetParent(os, false);
            var t = go.AddComponent<TrailRenderer>();
            t.time = ReglesImpact.VieTraits;
            t.minVertexDistance = 0.01f;
            t.widthMultiplier = ReglesImpact.LargeurTraits * hauteur * largeur;
            t.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.15f));
            t.alignment = LineAlignment.View;
            t.textureMode = LineTextureMode.Stretch;
            t.numCapVertices = 2;
            t.shadowCastingMode = ShadowCastingMode.Off;
            t.receiveShadows = false;
            t.sharedMaterial = DessinsCoup.Materiau(DessinsCoup.Trait);
            t.colorGradient = Degrade(1f);
            t.emitting = false;
            return t;
        }

        // plein à la main, transparent à la queue ; un peu crème, pas blanc pur
        private static Gradient Degrade(float opacite)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.98f, 0.9f), 0f), new GradientColorKey(new Color(1f, 0.92f, 0.7f), 1f) },
                new[] { new GradientAlphaKey(0.9f * opacite, 0f), new GradientAlphaKey(0.5f * opacite, 0.4f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        // ── les étoiles qui tournent au-dessus de la tête ──

        private void PlacerEtoiles()
        {
            bool visible = Application.isPlaying && Etourdi && opacite > 0.02f;
            if (!visible)
            {
                if (groupeEtoiles != null && groupeEtoiles.gameObject.activeSelf) groupeEtoiles.gameObject.SetActive(false);
                return;
            }
            Connaitre();
            PreparerEtoiles();
            groupeEtoiles.gameObject.SetActive(true);

            Vector3 centre = tete != null
                ? tete.position + Vector3.up * (auDessusTete + 0.04f * hauteur)
                : transform.position + Vector3.up * 1.04f * hauteur;
            float s = ReglesImpact.EchelleEtourdi(etourdi, dureeEtourdi);
            Quaternion penche = Quaternion.AngleAxis(inclinaison, transform.right);
            float rayon = ReglesImpact.RayonEtourdi * hauteur;
            float echelleParent = Mathf.Max(1e-4f, transform.lossyScale.x);
            if (bloc == null) bloc = new MaterialPropertyBlock();
            bloc.SetColor("_BaseColor", new Color(1f, 1f, 1f, opacite));
            for (int i = 0; i < etoiles.Count; i++)
            {
                var e = etoiles[i].transform;
                Vector3 o = ReglesImpact.Etourdi(i, etoiles.Count, etourdi, phase);
                e.position = centre + penche * (o * rayon);
                // trois tailles un peu différentes, et chacune tourne sur elle-même à son rythme
                float taille = ReglesImpact.TailleEtourdi * hauteur * (1f + 0.14f * ((i % 3) - 1)) * s;
                e.localScale = Vector3.one * taille / echelleParent;
                tourEtoiles[i] = (i * 47f + phase * 57f) - etourdi * (200f + 40f * i);
                etoiles[i].SetPropertyBlock(bloc);
            }
            Orienter(default, Camera.main);
        }

        private readonly float[] tourEtoiles = new float[ReglesImpact.EtoilesEtourdi];

        /// <summary>
        /// Tourne les étoiles et le mot vers cette caméra. Le jeu le fait seul avant le rendu de chaque caméra ; une caméra
        /// de capture rendue par Camera.Render() ne déclenche pas ce rendu-là (mesuré le 11 décembre 2026) : la sonde
        /// l'appelle avant chaque image.
        /// </summary>
        public void TournerVers(Camera cam) => Orienter(default, cam);

        // chaque étoile face à la caméra qui dessine (le joueur, ou une caméra de capture), tournée sur elle-même
        private void Orienter(ScriptableRenderContext _, Camera cam)
        {
            if (cam == null) return;
            Quaternion face = Quaternion.LookRotation(cam.transform.forward, cam.transform.up);
            if (groupeEtoiles != null && groupeEtoiles.gameObject.activeSelf)
                for (int i = 0; i < etoiles.Count && i < tourEtoiles.Length; i++)
                    etoiles[i].transform.rotation = face * Quaternion.Euler(0f, 0f, tourEtoiles[i]);
            if (motCanevas != null && motCanevas.activeSelf)
                motCanevas.transform.rotation = face * Quaternion.Euler(0f, 0f, rotationMot);
        }

        private void PreparerEtoiles()
        {
            if (groupeEtoiles != null) return;
            var go = new GameObject(NomEtoiles);
            go.transform.SetParent(transform, false);
            groupeEtoiles = go.transform;
            var materiau = DessinsCoup.Materiau(DessinsCoup.Etourdi);
            for (int i = 0; i < ReglesImpact.EtoilesEtourdi; i++)
            {
                var e = new GameObject("Étoile " + (i + 1));
                e.transform.SetParent(groupeEtoiles, false);
                e.AddComponent<MeshFilter>().sharedMesh = Quad;
                var r = e.AddComponent<MeshRenderer>();
                r.sharedMaterial = materiau;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                etoiles.Add(r);
            }
        }

        private static Mesh quad;

        // un carré de 1 m tourné vers -Z (vers la caméra quand on le tourne comme elle)
        private static Mesh Quad
        {
            get
            {
                if (quad != null) return quad;
                quad = new Mesh { name = "Carré des étoiles", hideFlags = HideFlags.DontSave };
                quad.vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f), new Vector3(.5f, -.5f) };
                quad.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
                quad.colors = new[] { Color.white, Color.white, Color.white, Color.white };
                quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                quad.RecalculateNormals();
                quad.RecalculateBounds();
                return quad;
            }
        }

        // ── la poussière sous les pieds ──

        private void Soulever()
        {
            avantPoussiere = -1f;
            if (!Application.isPlaying) return;
            var nage = GetComponent<NageFroggy>();
            if (nage != null && nage.DansLEau) return;
            Connaitre();
            if (!Sol(out var sol)) return;
            Hasard();
            PreparerBouffees();
            float k = hauteur;
            Vector3 sens = new Vector3(sensPoussiere.x, 0f, sensPoussiere.z);
            sens = sens.sqrMagnitude > 1e-4f ? sens.normalized : -transform.forward;
            int n = ReglesImpact.BouffeesMin + hasard.Next(ReglesImpact.BouffeesMax - ReglesImpact.BouffeesMin + 1);
            float alpha = 0.95f * Opacite();
            if (alpha <= 0.02f) return;
            for (int i = 0; i < n; i++)
            {
                // en éventail autour du sens du recul : les pieds labourent devant eux et sur les côtés
                float angle = ((i + 0.5f) / n * 2f - 1f) * 110f + Tirer() * 12f;
                Vector3 d = Quaternion.AngleAxis(angle, Vector3.up) * sens;
                float vite = ReglesImpact.VitessePoussiere * k * (0.6f + 0.4f * (float)hasard.NextDouble());
                bouffees.Emit(new ParticleSystem.EmitParams
                {
                    position = sol.point + Vector3.up * 0.04f * k + d * 0.08f * k,
                    velocity = (d + Vector3.up * 0.3f) * vite,
                    startSize = ReglesImpact.TaillePoussiere * k * (0.8f + 0.4f * (float)hasard.NextDouble()),
                    startLifetime = ReglesImpact.ViePoussiere * (0.8f + 0.4f * (float)hasard.NextDouble()),
                    rotation = (float)hasard.NextDouble() * 360f,
                    startColor = new Color(0.95f, 0.9f, 0.78f, alpha),
                    applyShapeToPosition = false,
                }, 1);
            }
        }

        // le sol sous les pieds du modèle, à 0,35 m au plus (la racine de la Froggy est au centre de sa capsule)
        private bool Sol(out RaycastHit sol)
        {
            sol = default;
            float pieds = animateurConnu != null ? animateurConnu.transform.position.y : transform.position.y;
            Vector3 depart = transform.position + Vector3.up * 0.1f;
            float portee = depart.y - pieds + 0.35f;
            float meilleur = float.PositiveInfinity;
            foreach (var h in Physics.RaycastAll(depart, Vector3.down, portee, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.transform.IsChildOf(transform) || h.distance >= meilleur) continue;
                meilleur = h.distance;
                sol = h;
            }
            return meilleur < float.PositiveInfinity;
        }

        private float Tirer() => (float)(hasard.NextDouble() * 2.0 - 1.0);

        private void PreparerBouffees()
        {
            if (bouffees != null) return;
            var go = new GameObject("Poussière du recul");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var principal = ps.main;
            principal.loop = true;
            principal.playOnAwake = false;
            principal.simulationSpace = ParticleSystemSimulationSpace.World;
            principal.maxParticles = 32;
            principal.startSpeed = 0f;
            principal.gravityModifier = -0.04f;   // elle monte un peu
            var emission = ps.emission;
            emission.enabled = false;
            var forme = ps.shape;
            forme.enabled = false;
            // elle part vite et s'arrête : la vitesse fond au cours de sa vie
            var vitesse = ps.velocityOverLifetime;
            vitesse.enabled = true;
            vitesse.speedModifier = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f, 0f, -3f), new Keyframe(1f, 0.05f)));
            var taille = ps.sizeOverLifetime;
            taille.enabled = true;
            taille.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f, 0f, 3f), new Keyframe(1f, 1.35f, 0.2f, 0f)));
            var couleur = ps.colorOverLifetime;
            couleur.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.45f), new GradientAlphaKey(0f, 1f) });
            couleur.color = new ParticleSystem.MinMaxGradient(g);
            var rendu = go.GetComponent<ParticleSystemRenderer>();
            rendu.renderMode = ParticleSystemRenderMode.Billboard;
            rendu.shadowCastingMode = ShadowCastingMode.Off;
            rendu.receiveShadows = false;
            rendu.sharedMaterial = DessinsCoup.Materiau(DessinsCoup.Bouffee);
            ps.Play();
            bouffees = ps;
        }

        // ── l'onomatopée (en option) : un mot dans le monde, au-dessus du point d'impact, tourné vers la caméra ──

        private const float PixelsDuMot = 100f;   // la hauteur de la police, en unités du canevas

        private void PlacerMot()
        {
            bool visible = Application.isPlaying && mot < ReglesImpact.DureeMot && opacite > 0.02f;
            if (!visible)
            {
                if (motCanevas != null && motCanevas.activeSelf) motCanevas.SetActive(false);
                return;
            }
            PreparerMot();
            var go = motCanevas;
            if (!go.activeSelf) go.SetActive(true);
            texteMot.text = DernierMot;
            float u = Mathf.Clamp01(mot / ReglesImpact.DureeMot);
            // il saute de l'impact et monte un peu ; il avance vers la caméra pour passer devant le corps
            var cam = Camera.main;
            Vector3 devant = cam != null ? (cam.transform.position - pointMot).normalized * 0.3f * hauteur : Vector3.zero;
            go.transform.position = pointMot + devant + Vector3.up * (0.35f + 0.15f * u) * hauteur;
            float echelle = ReglesImpact.HauteurMot * hauteur / PixelsDuMot * ReglesImpact.EchelleMot(mot);
            go.transform.localScale = Vector3.one * echelle / Mathf.Max(1e-4f, transform.lossyScale.x);
            var c = texteMot.color;
            c.a = opacite * ReglesImpact.OpaciteMot(mot);
            texteMot.color = c;
            Orienter(default, cam);
        }

        private void PreparerMot()
        {
            if (texteMot != null) return;
            var cv = motCanevas = new GameObject("Onomatopée");
            cv.transform.SetParent(transform, false);
            var canevas = cv.AddComponent<Canvas>();
            canevas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)cv.transform).sizeDelta = new Vector2(600f, 200f);
            var go = new GameObject("Mot");
            go.transform.SetParent(cv.transform, false);
            texteMot = go.AddComponent<Text>();
            var police = Resources.Load<Font>("MenuEtang/Nunito-ExtraBold");
            texteMot.font = police != null ? police : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            texteMot.fontSize = Mathf.RoundToInt(PixelsDuMot);
            texteMot.alignment = TextAnchor.MiddleCenter;
            texteMot.horizontalOverflow = HorizontalWrapMode.Overflow;
            texteMot.verticalOverflow = VerticalWrapMode.Overflow;
            texteMot.raycastTarget = false;
            texteMot.color = new Color(1f, 0.86f, 0.2f);
            var rt = texteMot.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(600f, 200f);
            rt.anchoredPosition = Vector2.zero;
            var contour = go.AddComponent<Outline>();
            contour.effectColor = new Color(0.3f, 0.1f, 0.04f, 1f);
            contour.effectDistance = new Vector2(5f, -5f);
            var ombre = go.AddComponent<Shadow>();
            ombre.effectColor = new Color(0f, 0f, 0f, 0.4f);
            ombre.effectDistance = new Vector2(7f, -9f);
        }

        private static void Detruire(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }
    }
}
