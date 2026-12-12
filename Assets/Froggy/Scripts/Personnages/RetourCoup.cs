using System.Collections.Generic;
using Froggy.Especes;
using Froggy.Interface;
using Froggy.Objets;
using Froggy.Socle;
using UnityEngine;
using UnityEngine.Rendering;

namespace Froggy.Personnages
{
    /// <summary>
    /// Ce qu'une torgnole qui touche fait voir et sentir (11 décembre 2026), au contact de la main (ReglesImpact) :
    /// - sur la cible (Encaisser) : un éclair blanc sur tout le corps, un éclat (des traits et un anneau) dans son corps,
    ///   du côté de la main, un gel d'image, et pour le joueur de cette machine la secousse et la vibration du coup reçu ;
    /// - sur le frappeur (Donner) : le même gel, et la secousse et la vibration du coup donné, plus légères.
    /// L'éclair est une coque : une copie des maillages animés du modèle (sans le contour) avec un matériau blanc
    /// transparent, allumée le temps de l'éclair (rien ne change sur les matériaux du modèle, que le camouflage échange).
    /// Le gel arrête l'Animator de la Froggy affichée, pas son corps ni les règles (skill impact-feedback § 2).
    /// Tout est local et cosmétique ; l'éclair et l'anneau suivent le réglage « flashs », la secousse et la vibration
    /// leurs réglages. GestesPartie le pose seul sur chaque Froggy, comme GestesFroggy.
    /// Éléments cartoon (11 décembre 2026, VersionCartoon) : l'anneau de l'éclat devient une étoile dessinée, et au
    /// contact CartoonCoup fait tourner des étoiles au-dessus de la tête, soulève la poussière au recul et, en option,
    /// fait sauter un « PAF ! ».
    /// </summary>
    [DisallowMultipleComponent]
    public class RetourCoup : MonoBehaviour
    {
        public const string NomCoque = "Éclair du coup";
        public const string CheminFlash = "Impact/FlashCoup";

        /// <summary>L'éclair en ce moment, de 0 à 1 (un test le lit).</summary>
        public float Eclair { get; private set; }

        /// <summary>Le gel d'image est en cours (un test le lit).</summary>
        public bool EnGel => gel > 0f;

        /// <summary>Les éclats lancés depuis le début (un test le lit).</summary>
        public int Eclats { get; private set; }

        /// <summary>Les étoiles d'impact lancées depuis le début, et le dessin de la dernière (un test les lit).</summary>
        public int Etoiles { get; private set; }
        public int DerniereEtoile { get; private set; } = -1;

        private FroggyApparence apparence;
        private Animator animateurConnu;
        private readonly List<(SkinnedMeshRenderer source, SkinnedMeshRenderer coque)> coques =
            new List<(SkinnedMeshRenderer, SkinnedMeshRenderer)>();
        private MaterialPropertyBlock bloc;
        private float hauteur = 1f;

        private struct Prevu
        {
            public float Reste;
            public bool Recu;
            public Vector3 Sens;
            public GameObject Frappeur;
            public ReglagesJoueur Reglages;
            public ReglesImpact.PoidsCoup Poids;
        }

        private readonly List<Prevu> prevus = new List<Prevu>();
        private float depuisEclair = float.PositiveInfinity, forceEclair;
        private float gel;
        private int coups;

        private ParticleSystem traits, anneau;
        private readonly ParticleSystem[] etoiles = new ParticleSystem[ReglesImpact.EtoilesImpact.Length];
        private CartoonCoup cartoon;

        /// <summary>
        /// La cible encaisse dans « dans » secondes : éclair, éclat, gel, secousse. « frappeur » sert à placer l'éclat du
        /// côté de sa main. « reglages » vide : ceux du joueur, lus au moment du contact.
        /// </summary>
        public void Encaisser(float dans, Vector3 sens, GameObject frappeur, ReglagesJoueur reglages = null) =>
            Encaisser(dans, sens, frappeur, ReglesImpact.Torgnole, reglages);

        /// <summary>
        /// Comme Encaisser, avec le poids d'un autre coup (la bousculade ou l'assommement du dash). « frappeur » null :
        /// l'éclat naît sur le devant du buste, du côté d'où vient le coup (-sens).
        /// </summary>
        public void Encaisser(float dans, Vector3 sens, GameObject frappeur, ReglesImpact.PoidsCoup poids,
            ReglagesJoueur reglages = null) =>
            Prevoir(new Prevu { Reste = dans, Recu = true, Sens = sens, Frappeur = frappeur, Reglages = reglages, Poids = poids });

        /// <summary>Le frappeur sent son coup dans « dans » secondes : gel et petite secousse.</summary>
        public void Donner(float dans, Vector3 sens, ReglagesJoueur reglages = null) =>
            Donner(dans, sens, ReglesImpact.Torgnole, reglages);

        /// <summary>Comme Donner, avec le poids d'un autre coup.</summary>
        public void Donner(float dans, Vector3 sens, ReglesImpact.PoidsCoup poids, ReglagesJoueur reglages = null) =>
            Prevoir(new Prevu { Reste = dans, Recu = false, Sens = sens, Reglages = reglages, Poids = poids });

        private void Prevoir(Prevu p)
        {
            if (p.Reste <= 0f) Toucher(p);
            else prevus.Add(p);
        }

        private void Update() => Avancer(Time.deltaTime);

        /// <summary>Le temps avance (un test l'appelle hors jeu).</summary>
        public void Avancer(float dt)
        {
            if (gel > 0f)
            {
                gel -= dt;
                if (gel <= 0f && animateurConnu != null) animateurConnu.speed = 1f;
            }

            depuisEclair += dt;
            float e = forceEclair * ReglesImpact.Flash(depuisEclair, ReglesImpact.DureeFlash);
            if (e > 0f) e *= Opacite();
            if (e > 0f || Eclair > 0f) Montrer(e);

            // puis les coups qui arrivent (un éclair qui part ici est plein jusqu'à l'image suivante)
            for (int i = 0; i < prevus.Count; i++)
            {
                var p = prevus[i];
                p.Reste -= dt;
                if (p.Reste > 0f) { prevus[i] = p; continue; }
                prevus.RemoveAt(i--);
                Toucher(p);
            }
        }

        private void LateUpdate()
        {
            // la coque suit les formes du modèle (gorge, joues) pendant l'éclair
            if (Eclair <= 0f) return;
            foreach (var (source, coque) in coques)
            {
                if (source == null || coque == null) continue;
                int n = Mathf.Min(source.sharedMesh != null ? source.sharedMesh.blendShapeCount : 0, coque.sharedMesh != null ? coque.sharedMesh.blendShapeCount : 0);
                for (int i = 0; i < n; i++) coque.SetBlendShapeWeight(i, source.GetBlendShapeWeight(i));
            }
        }

        private void Toucher(Prevu p)
        {
            Connaitre();
            var r = p.Reglages ?? ReglagesJoueur.Actuels;
            if (camouflage == null) camouflage = FindAnyObjectByType<EffetCamouflage>();
            var poids = p.Poids;
            Geler(poids.Gel);
            if (p.Recu)
            {
                forceEclair = ReglesImpact.Dose(ReglesImpact.FlashMax, r.flashs);
                depuisEclair = 0f;
                Montrer(forceEclair * Opacite());
                Vector3? ou = Eclater(p.Sens, p.Frappeur, r.flashs);
                Cartoon()?.Encaisser(ou ?? transform.position + Vector3.up * 0.55f * hauteur, p.Sens, Opacite(),
                    poids.Gel, poids.Etourdi);
                Ressenti.Coup(gameObject, p.Sens, poids.SecousseRecue, poids.VibrationRecue,
                    ReglesImpact.DureeSecousse, ReglesImpact.FrequenceSecousse, ReglesImpact.DureeVibration, r);
            }
            else
            {
                Ressenti.Coup(gameObject, p.Sens, poids.SecousseDonnee, poids.VibrationDonnee,
                    ReglesImpact.DureeSecousse, ReglesImpact.FrequenceSecousse, ReglesImpact.DureeVibration, r);
            }
        }

        // un gel en cours ignore le suivant (skill impact-feedback § 1.5)
        private void Geler(float duree)
        {
            if (gel > 0f || animateurConnu == null || duree <= 0f) return;
            gel = duree;
            animateurConnu.speed = 0f;
        }

        private void OnDisable()
        {
            if (animateurConnu != null) animateurConnu.speed = 1f;
            gel = 0f;
            Montrer(0f);
        }

        // camouflé, il ne s'allume pas plus que son corps ne se voit (l'effet est cherché au coup, pas à chaque image)
        private EffetCamouflage camouflage;

        private float Opacite() => camouflage != null ? Mathf.Clamp01(camouflage.Opacite(gameObject)) : 1f;

        // les éléments cartoon de la cible, posés à côté s'ils manquent (GestesPartie les pose aussi)
        private CartoonCoup Cartoon()
        {
            if (cartoon == null) cartoon = GetComponent<CartoonCoup>();
            if (cartoon == null) cartoon = gameObject.AddComponent<CartoonCoup>();
            return cartoon;
        }

        // ── la coque de l'éclair ──

        private void Connaitre()
        {
            if (apparence == null) apparence = GetComponent<FroggyApparence>();
            Animator a = apparence != null ? apparence.Animateur : null;
            bool perdue = false;
            foreach (var (source, coque) in coques) if (source == null || coque == null) perdue = true;
            if (a == animateurConnu && !perdue) return;
            if (animateurConnu != null && animateurConnu != a) animateurConnu.speed = 1f;
            animateurConnu = a;
            gel = 0f;
            foreach (var (_, coque) in coques) if (coque != null) Detruire(coque.gameObject);
            coques.Clear();
            if (a == null) return;

            var materiau = Resources.Load<Material>(CheminFlash);
            if (materiau == null) materiau = MateriauDeSecours();
            Bounds b = default;
            bool premier = true;
            foreach (var smr in a.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null || smr.name == ModelesEspeces.NomContour || smr.name == NomCoque) continue;
                var go = new GameObject(NomCoque);
                go.transform.SetParent(smr.transform, false);
                var coque = go.AddComponent<SkinnedMeshRenderer>();
                coque.sharedMesh = smr.sharedMesh;
                coque.bones = smr.bones;
                coque.rootBone = smr.rootBone;
                coque.localBounds = smr.localBounds;
                coque.quality = smr.quality;
                coque.shadowCastingMode = ShadowCastingMode.Off;
                coque.receiveShadows = false;
                coque.lightProbeUsage = LightProbeUsage.Off;
                coque.reflectionProbeUsage = ReflectionProbeUsage.Off;
                var mats = new Material[Mathf.Max(1, smr.sharedMesh.subMeshCount)];
                for (int i = 0; i < mats.Length; i++) mats[i] = materiau;
                coque.sharedMaterials = mats;
                coque.enabled = false;
                coques.Add((smr, coque));
                if (premier) { b = smr.bounds; premier = false; }
                else b.Encapsulate(smr.bounds);
            }
            hauteur = !premier && b.size.y > 0.05f ? b.size.y : 1f;
        }

        private void Montrer(float force)
        {
            Eclair = Mathf.Clamp01(force);
            if (bloc == null) bloc = new MaterialPropertyBlock();
            bloc.SetColor("_BaseColor", new Color(1f, 1f, 1f, Eclair));
            foreach (var (_, coque) in coques)
            {
                if (coque == null) continue;
                coque.enabled = Eclair > 0.003f;
                if (coque.enabled) coque.SetPropertyBlock(bloc);
            }
        }

        // si le matériau du dossier Resources manque : le même, fait ici (dans un build, le shader pourrait manquer)
        private static Material secours;

        private static Material MateriauDeSecours()
        {
            if (secours != null) return secours;
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) return null;
            secours = new Material(shader) { name = "Flash du coup (secours)", renderQueue = (int)RenderQueue.Transparent };
            secours.SetFloat("_Surface", 1f);
            secours.SetFloat("_Blend", 0f);
            secours.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            secours.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            secours.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            secours.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            secours.SetFloat("_ZWrite", 0f);
            secours.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            secours.SetColor("_BaseColor", Color.white);
            return secours;
        }

        // ── l'éclat : dans le corps de la cible, du côté de la main du frappeur (skill rendu-vivant) ──

        /// <summary>
        /// Où l'éclat naît : la main droite du frappeur au contact, ramenée dans le corps de la cible (pas plus loin que
        /// 18 % de sa hauteur de l'axe de son buste, à hauteur de buste), plus un petit écart tiré au sort. Sans main
        /// connue : sur le devant du buste, du côté du frappeur.
        /// </summary>
        public static Vector3 PointDEclat(Vector3 buste, float hauteurCible, Vector3 sens, Vector3? main, System.Random hasard)
        {
            Vector3 vers = main.HasValue ? main.Value - buste : -sens * hauteurCible;
            Vector3 plat = new Vector3(vers.x, 0f, vers.z);
            float rayon = 0.18f * hauteurCible;
            if (plat.magnitude > rayon) plat = plat.normalized * rayon;
            float dy = Mathf.Clamp(vers.y, -0.12f * hauteurCible, 0.12f * hauteurCible);
            Vector3 ecart = new Vector3(Tirer(hasard), Tirer(hasard), Tirer(hasard)) * (0.04f * hauteurCible);
            return buste + plat + Vector3.up * dy + ecart;
        }

        private static float Tirer(System.Random h) => (float)(h.NextDouble() * 2.0 - 1.0);

        // rend le point de l'éclat (null sans modèle animé)
        private Vector3? Eclater(Vector3 sens, GameObject frappeur, float flashs)
        {
            if (animateurConnu == null) return null;
            Vector3 plat = new Vector3(sens.x, 0f, sens.z);
            sens = plat.sqrMagnitude > 1e-4f ? plat.normalized : -transform.forward;
            Transform os = animateurConnu.isHuman ? animateurConnu.GetBoneTransform(HumanBodyBones.Chest) : null;
            if (os == null && animateurConnu.isHuman) os = animateurConnu.GetBoneTransform(HumanBodyBones.Spine);
            Vector3 buste = os != null ? os.position : transform.position + Vector3.up * 0.55f * hauteur;
            Vector3? main = null;
            var autre = frappeur != null ? frappeur.GetComponent<FroggyApparence>() : null;
            var a = autre != null ? autre.Animateur : null;
            if (a != null && a.isHuman)
            {
                var m = a.GetBoneTransform(HumanBodyBones.RightHand);
                if (m != null) main = m.position;
            }
            coups++;
            Eclats++;
            // une graine par coup : le numéro du joueur et le rang du coup (même suite d'une partie à l'autre)
            var porteur = GetComponent<Froggy.Regles.PorteurCookies>();
            var hasard = new System.Random((porteur != null ? porteur.Joueur : 0) * 7919 + coups * 104729);
            Vector3 ou = PointDEclat(buste, hauteur, sens, main, hasard);
            var (forme, alpha) = ReglesImpact.Eclat(VersionCartoon.Etoile, flashs);
            int dessin = -1;
            if (forme == ReglesImpact.FormeEclat.Etoile)
            {
                // jamais le même dessin deux fois de suite (skill rendu-vivant)
                dessin = (DerniereEtoile + 1) % etoiles.Length;
                DerniereEtoile = dessin;
                Etoiles++;
            }
            if (!Application.isPlaying) return ou;
            Preparer();
            float k = hauteur;   // tout à l'échelle de la grenouille

            // des traits qui partent dans le sens du coup (un cône de 55°), quelques-uns de côté
            int n = 7 + hasard.Next(4);
            Vector3 droite = Vector3.Cross(Vector3.up, sens);
            for (int i = 0; i < n; i++)
            {
                float lacet = (float)((i + 0.5) / n * 2.0 - 1.0) * 70f + Tirer(hasard) * 10f;
                float tangage = Tirer(hasard) * 40f + 10f;
                Vector3 d = Quaternion.AngleAxis(lacet, Vector3.up) * Quaternion.AngleAxis(-tangage, droite) * sens;
                var ep = new ParticleSystem.EmitParams
                {
                    position = ou,
                    velocity = d * (3.5f + 2.5f * (float)hasard.NextDouble()) * k,
                    startSize = (0.05f + 0.035f * (float)hasard.NextDouble()) * k,
                    startLifetime = 0.12f + 0.08f * (float)hasard.NextDouble(),
                    startColor = Color.white,
                    applyShapeToPosition = false,
                };
                traits.Emit(ep, 1);
            }
            if (forme == ReglesImpact.FormeEclat.Etoile)
            {
                // l'étoile d'impact (un éclair : elle suit le réglage « flashs ») ; née dans le buste, elle avance vers la
                // caméra pour passer devant le corps qu'elle désigne
                var cam = Camera.main;
                Vector3 devant = cam != null ? (cam.transform.position - ou).normalized * (ReglesImpact.AvanceEtoile * k) : Vector3.zero;
                etoiles[dessin].Emit(new ParticleSystem.EmitParams
                {
                    position = ou + devant,
                    velocity = Vector3.zero,
                    startSize = ReglesImpact.TailleEtoile * (0.92f + 0.16f * (float)hasard.NextDouble()) * k,
                    startLifetime = ReglesImpact.DureeEtoile,
                    rotation = (float)hasard.NextDouble() * 360f,
                    startColor = new Color(1f, 1f, 1f, alpha * Opacite()),
                    applyShapeToPosition = false,
                }, 1);
            }
            else if (forme == ReglesImpact.FormeEclat.Anneau)
                // l'anneau qui s'ouvre (d'avant les éléments cartoon ; un éclair : il suit le réglage « flashs »)
                anneau.Emit(new ParticleSystem.EmitParams
                {
                    position = ou,
                    velocity = Vector3.zero,
                    startSize = (0.75f + 0.2f * (float)hasard.NextDouble()) * k,
                    startLifetime = 0.14f,
                    rotation = (float)hasard.NextDouble() * 360f,
                    startColor = new Color(1f, 1f, 1f, alpha * Opacite()),
                    applyShapeToPosition = false,
                }, 1);
            return ou;
        }

        private void Preparer()
        {
            if (traits != null && anneau != null && etoiles[0] != null) return;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, .93f, .6f), .5f), new GradientColorKey(new Color(1f, .8f, .35f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(.9f, .5f), new GradientAlphaKey(0f, 1f) });
            if (traits == null)
                traits = Systeme("Éclat du coup (traits)", DessinsCoup.Point, gradient,
                    new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, .3f)), ParticleSystemRenderMode.Stretch);
            if (anneau == null)
                anneau = Systeme("Éclat du coup (anneau)", DessinsCoup.Anneau, gradient,
                    new AnimationCurve(new Keyframe(0f, .35f, 0f, 2.5f), new Keyframe(1f, 1f, .4f, 0f)), ParticleSystemRenderMode.Billboard);
            // l'étoile garde ses couleurs (dessinées) : elle jaillit en dépassant un peu, tient, puis s'efface
            var blanc = new Gradient();
            blanc.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, .55f), new GradientAlphaKey(0f, 1f) });
            var jaillit = new AnimationCurve(new Keyframe(0f, .55f, 0f, 5f), new Keyframe(.28f, 1.15f), new Keyframe(.55f, 1f), new Keyframe(1f, .92f));
            for (int i = 0; i < etoiles.Length; i++)
                if (etoiles[i] == null)
                    etoiles[i] = Systeme("Éclat du coup (étoile " + (i + 1) + ")", DessinsCoup.EtoileImpact(i), blanc, jaillit,
                        ParticleSystemRenderMode.Billboard);
        }

        private ParticleSystem Systeme(string nom, Texture2D texture, Gradient couleurs, AnimationCurve taille, ParticleSystemRenderMode mode)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 48;
            main.startSpeed = 0f;
            main.gravityModifier = 0f;
            var emission = ps.emission;
            emission.enabled = false;
            var forme = ps.shape;
            forme.enabled = false;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(couleurs);
            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, taille);
            var rendu = go.GetComponent<ParticleSystemRenderer>();
            rendu.renderMode = mode;
            if (mode == ParticleSystemRenderMode.Stretch)
            {
                rendu.velocityScale = 0.035f;
                rendu.lengthScale = 2f;
            }
            rendu.shadowCastingMode = ShadowCastingMode.Off;
            rendu.receiveShadows = false;
            rendu.sharedMaterial = DessinsCoup.Materiau(texture);
            ps.Play();
            return ps;
        }

        private static void Detruire(Object o)
        {
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }
    }
}
