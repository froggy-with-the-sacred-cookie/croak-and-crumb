using Froggy.Personnages;
using UnityEngine;
using UnityEngine.Rendering;

namespace Froggy.Deplacement
{
    /// <summary>
    /// Ce qui se voit de l'élan (11 décembre 2026, remplace les deux traits provisoires aux épaules) : des traits de
    /// vitesse de bande dessinée qui filent le long du corps, et de la poussière soulevée par les pieds quand l'élan est
    /// fort. PartieElan le pose sur chaque Froggy qui a de l'élan, la sienne comme celles des autres en ligne, et lui
    /// donne sa force à chaque image (Montrer).
    ///
    /// Skill rendu-vivant :
    /// - ancré sur la cause : les traits naissent autour du corps qui court et suivent sa direction (ils héritent d'une
    ///   part de sa vitesse, et restent en arrière) ; la poussière part du pied qui touche le sol, en alternance ;
    /// - varié dans des bornes étroites : six couloirs autour du corps, jamais deux fois le même de suite, un petit écart
    ///   de place, de taille et de vie, tirés d'un générateur à lui (Graine, pour un test) ;
    /// - entrée et sortie douces : chaque trait grossit puis s'amincit, la poussière s'efface ; quand l'élan retombe,
    ///   plus rien ne naît et ce qui est en l'air finit sa vie ;
    /// - cosmétique et local : rien ne se décide d'après lui. La direction vient du déplacement mesuré, pas du corps
    ///   physique : il marche aussi sur la copie d'un autre joueur en ligne (cinématique).
    /// Un camouflé ne se trahit pas plus que son corps : la force arrive déjà multipliée par son opacité.
    /// Pas dans l'eau (la nage a ses éclaboussures), pas de poussière en l'air.
    /// </summary>
    public class VueElan : MonoBehaviour
    {
        public const string NomTraits = "Traits d'élan", NomPoussiere = "Poussière d'élan";

        /// <summary>Les six couloirs des traits, en part de la hauteur de la Froggy : (côté, hauteur). Côtés alternés.</summary>
        public static readonly Vector2[] Couloirs =
        {
            new Vector2(-0.42f, 0.62f), new Vector2(0.40f, 0.56f), new Vector2(-0.34f, 0.36f),
            new Vector2(0.36f, 0.40f), new Vector2(-0.30f, 0.84f), new Vector2(0.32f, 0.80f),
        };

        public const float EcartCouloir = 0.05f;        // l'écart tiré autour du couloir, en part de la hauteur
        public const float TraitsParSeconde = 20f;      // à pleine force
        public const float VitesseMinimale = 2f;        // m/s : en dessous, pas de traits (on tourne sur place)
        public const float PartHeritee = 0.55f;         // la part de la vitesse de la Froggy que le trait garde
        public const float VieTrait = 0.3f;
        public const float LargeurTrait = 0.034f;        // en part de la hauteur
        public const float LongueurTrait = 22f;         // en largeurs (≈ 0,9 m : vu de dos, un trait raccourcit)
        public const float ForcePoussiere = 0.45f;      // la poussière ne vient qu'au-delà
        public const float DistanceParFoulee = 0.8f;    // m entre deux bouffées (un pied puis l'autre)

        /// <summary>Pour un test : la graine des tirages (0 : au hasard).</summary>
        public static int Graine;

        /// <summary>Le dernier couloir tiré (pour une sonde ou un test).</summary>
        public int DernierCouloir { get; private set; } = -1;

        public int TraitsEmis { get; private set; }
        public int BouffeesEmises { get; private set; }

        private System.Random hasard;
        private static int numero;   // chaque Froggy tire autre chose que sa voisine
        private ParticleSystem traits, poussiere;
        private Vector3 dernierePosition, vitesse;
        private bool connu;
        private float aEmettre, foulee, hauteur = 1.2f;
        private bool piedDroit;
        private FroggyApparence apparence;
        private Collider corpsCollision;
        private readonly RaycastHit[] touches = new RaycastHit[8];

        // à la première image (pas dans Awake : un test le fait tourner hors jeu, où Awake ne vient pas)
        private void Connaitre()
        {
            if (hasard != null) return;
            hasard = new System.Random(Graine != 0 ? Graine : System.Environment.TickCount ^ (++numero * 7919));
            apparence = GetComponent<FroggyApparence>();
            corpsCollision = GetComponent<Collider>();
            if (corpsCollision != null && corpsCollision.bounds.size.y > 0.2f) hauteur = corpsCollision.bounds.size.y;
        }

        private void OnDestroy()
        {
            Jeter(traits);
            Jeter(poussiere);
        }

        private static void Jeter(ParticleSystem ps)
        {
            if (ps == null) return;
            if (Application.isPlaying) Destroy(ps.gameObject);
            else DestroyImmediate(ps.gameObject);
        }

        /// <summary>Tire un couloir parmi n, jamais le précédent (règle 6 du skill rendu-vivant).</summary>
        public static int TirerCouloir(System.Random hasard, int precedent, int n)
        {
            if (n <= 1) return 0;
            int i = hasard.Next(n - 1);
            return precedent >= 0 && precedent < n && i >= precedent ? i + 1 : i;
        }

        /// <summary>
        /// À chaque image : la force de l'effet (0 à 1, déjà dosée par le camouflage), et si la Froggy est dans l'eau.
        /// Le pas de temps est passé pour qu'un test le fasse tourner hors jeu.
        /// </summary>
        public void Montrer(float force, bool dansLEau, float dt)
        {
            Connaitre();
            Vector3 ici = transform.position;
            if (!connu || dt <= 0f)
            {
                connu = true;
                dernierePosition = ici;
                return;
            }
            Vector3 mesure = (ici - dernierePosition) / dt;
            mesure.y = 0f;
            dernierePosition = ici;
            // la copie d'un autre joueur avance par à-coups (réseau) : la vitesse se lisse sur 0,08 s
            vitesse = Vector3.Lerp(vitesse, mesure, 1f - Mathf.Exp(-dt / 0.08f));
            float allure = vitesse.magnitude;
            if (force <= 0.01f || dansLEau || allure < VitesseMinimale)
            {
                aEmettre = 0f;
                foulee = 0f;
                return;
            }
            Vector3 sens = vitesse / allure;
            aEmettre += TraitsParSeconde * force * dt;
            while (aEmettre >= 1f)
            {
                aEmettre -= 1f;
                Trait(sens, force);
            }
            if (force < ForcePoussiere) { foulee = 0f; return; }
            foulee += allure * dt;
            if (foulee < DistanceParFoulee) return;
            foulee = 0f;
            piedDroit = !piedDroit;
            Poussiere(sens, Mathf.InverseLerp(ForcePoussiere, 1f, force));
        }

        private float Tirer() => (float)(hasard.NextDouble() * 2.0 - 1.0);

        private void Trait(Vector3 sens, float force)
        {
            PreparerTraits();
            int c = TirerCouloir(hasard, DernierCouloir, Couloirs.Length);
            DernierCouloir = c;
            Vector3 cote = Vector3.Cross(Vector3.up, sens);
            float x = (Couloirs[c].x + Tirer() * EcartCouloir) * hauteur;
            float y = (Couloirs[c].y + Tirer() * EcartCouloir) * hauteur;
            float z = (0.15f + Tirer() * 0.15f) * hauteur;   // un peu devant ou derrière le centre
            // la racine est au centre de la capsule : la hauteur part du bas du corps
            Vector3 bas = corpsCollision != null ? new Vector3(transform.position.x, corpsCollision.bounds.min.y, transform.position.z) : transform.position;
            traits.Emit(new ParticleSystem.EmitParams
            {
                position = bas + cote * x + Vector3.up * y + sens * z,
                velocity = vitesse * PartHeritee,
                startSize = LargeurTrait * hauteur * (0.8f + 0.4f * (float)hasard.NextDouble()),
                startLifetime = VieTrait * (0.8f + 0.4f * (float)hasard.NextDouble()),
                startColor = new Color(1f, 0.97f, 0.86f, 0.75f * force),
                applyShapeToPosition = false,
            }, 1);
            TraitsEmis++;
        }

        private void Poussiere(Vector3 sens, float force)
        {
            if (!Sol(out Vector3 sol)) return;
            PreparerPoussiere();
            Vector3 cote = Vector3.Cross(Vector3.up, sens);
            Vector3 pied = sol + cote * (piedDroit ? 0.12f : -0.12f) * hauteur;
            var a = apparence != null ? apparence.Animateur : null;
            if (a != null && a.isHuman)
            {
                var os = a.GetBoneTransform(piedDroit ? HumanBodyBones.RightFoot : HumanBodyBones.LeftFoot);
                if (os != null) pied = new Vector3(os.position.x, sol.y, os.position.z);
            }
            int n = 2 + hasard.Next(2);
            for (int i = 0; i < n; i++)
            {
                // en arrière et un peu sur le côté du pied qui pousse
                float angle = (piedDroit ? 1f : -1f) * (15f + 20f * i) + Tirer() * 10f;
                Vector3 d = Quaternion.AngleAxis(angle, Vector3.up) * -sens;
                float vite = (1.2f + 0.6f * (float)hasard.NextDouble()) * (0.6f + 0.4f * force);
                poussiere.Emit(new ParticleSystem.EmitParams
                {
                    position = pied + Vector3.up * 0.04f * hauteur,
                    velocity = (d + Vector3.up * 0.35f) * vite,
                    startSize = 0.14f * hauteur * (0.8f + 0.4f * (float)hasard.NextDouble()) * (0.7f + 0.3f * force),
                    startLifetime = 0.42f * (0.8f + 0.4f * (float)hasard.NextDouble()),
                    rotation = (float)hasard.NextDouble() * 360f,
                    startColor = new Color(0.93f, 0.88f, 0.76f, 0.6f * force),
                    applyShapeToPosition = false,
                }, 1);
            }
            BouffeesEmises++;
        }

        // le sol sous la Froggy, pas l'eau (une ZoneEau croisée avant le sol : pas de poussière)
        private bool Sol(out Vector3 point)
        {
            point = default;
            float bas = corpsCollision != null ? corpsCollision.bounds.min.y : transform.position.y - hauteur * 0.5f;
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
            var ps = Systeme(NomTraits, 96);
            var taille = ps.sizeOverLifetime;
            taille.enabled = true;   // il grossit vite puis s'amincit
            taille.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.3f, 0f, 6f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0f, -1.2f, 0f)));
            Effacer(ps, 0.15f);
            var rendu = ps.GetComponent<ParticleSystemRenderer>();
            rendu.renderMode = ParticleSystemRenderMode.Stretch;   // étiré dans le sens de sa vitesse : celui de la course
            rendu.lengthScale = LongueurTrait;
            rendu.velocityScale = 0f;
            rendu.sharedMaterial = DessinsCoup.Materiau(DessinsCoup.Point);
            ps.Play();
            traits = ps;
        }

        private void PreparerPoussiere()
        {
            if (poussiere != null) return;
            var ps = Systeme(NomPoussiere, 48);
            var principal = ps.main;
            principal.gravityModifier = -0.03f;
            var vitesseVie = ps.velocityOverLifetime;
            vitesseVie.enabled = true;   // elle part vite et s'arrête
            vitesseVie.speedModifier = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f, 0f, -3f), new Keyframe(1f, 0.05f)));
            var taille = ps.sizeOverLifetime;
            taille.enabled = true;
            taille.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f, 0f, 3f), new Keyframe(1f, 1.3f, 0.2f, 0f)));
            Effacer(ps, 0.4f);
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
        private static void Effacer(ParticleSystem ps, float plein)
        {
            var couleur = ps.colorOverLifetime;
            couleur.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.85f, Mathf.Max(0.1f, plein)), new GradientAlphaKey(0f, 1f) });
            couleur.color = new ParticleSystem.MinMaxGradient(g);
        }
    }
}
