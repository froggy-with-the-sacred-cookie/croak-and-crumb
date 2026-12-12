using System.Collections.Generic;
using Froggy.Personnages;
using Froggy.Socle;
using UnityEngine;
using UnityEngine.Rendering;

namespace Froggy.Meteo
{
    /// <summary>
    /// Ce qui tombe (12 décembre 2026) : la pluie, la neige et les éclaboussures de la pluie. AmbianceMeteo lui donne l'état à
    /// chaque image. Les faits appliqués (Docs/Recherches/meteo-visuelle-2026-12-12.md) :
    /// - une goutte se voit en trait, par le flou de mouvement ; elle tombe entre 3 et 9 m/s (plus vite ici : pluie
    ///   tropicale, exagérée) ; un flocon entre 0,5 et 2 m/s, en flottant ;
    /// - la pluie se lit mal sur un fond clair : le ciel s'assombrit avec elle, et une nappe lointaine l'épaissit ;
    /// - les éclaboussures sont partout, les ronds seulement sur l'eau (Froggy/Eau) ;
    /// - le vent vient de VentJardin, jamais d'une direction en dur.
    /// Deux nappes par temps (près et loin) dessinées par Froggy/Precipitation. Un flocon réel mesure environ 1 cm : il est
    /// grossi pour se lire à l'écran.
    /// </summary>
    public class VueMeteo : MonoBehaviour
    {
        /// <summary>Une nappe : sa boîte autour de la caméra, son nombre de gouttes et leur allure.</summary>
        public sealed class Nappe
        {
            public string nom;
            public bool neige;
            public int nombre;
            public Vector3 boite;
            public float chute, prise;               // m/s vers le bas ; m/s de côté à pleine force de vent
            public float largeur, longueur, flottement;
            public Color couleur;
            internal Material matiere;
            internal MeshRenderer rendu;
            internal Vector3 decalage;
        }

        public readonly Nappe[] Nappes =
        {
            new Nappe { nom = "Pluie (près)", nombre = 3200, boite = new Vector3(20f, 12f, 20f), chute = 12f, prise = 5f,
                largeur = 0.013f, longueur = 0.6f, couleur = new Color(0.86f, 0.94f, 1f, 0.55f) },
            new Nappe { nom = "Pluie (loin)", nombre = 5200, boite = new Vector3(56f, 18f, 56f), chute = 13f, prise = 5f,
                largeur = 0.028f, longueur = 1.5f, couleur = new Color(0.82f, 0.90f, 0.97f, 0.34f) },
            new Nappe { nom = "Neige (près)", neige = true, nombre = 5000, boite = new Vector3(20f, 10f, 20f), chute = 1.3f, prise = 2.2f,
                largeur = 0.055f, flottement = 0.22f, couleur = new Color(1.12f, 1.15f, 1.2f, 1f) },
            new Nappe { nom = "Neige (loin)", neige = true, nombre = 9000, boite = new Vector3(56f, 18f, 56f), chute = 1.5f, prise = 2.2f,
                largeur = 0.095f, flottement = 0.35f, couleur = new Color(1.1f, 1.13f, 1.18f, 0.9f) },
        };

        public const float EclaboussuresParSeconde = 190f;   // autour de la caméra, à pleine pluie
        public const float RayonEclaboussures = 11f;

        /// <summary>Pour un test : la graine des tirages (0 : au hasard).</summary>
        public static int Graine;

        public int Eclaboussures { get; private set; }

        private System.Random hasard;
        private ParticleSystem couronnes, gouttes;
        private float aEclabousser;
        private readonly RaycastHit[] touches = new RaycastHit[12];

        private static readonly int IdQuantite = Shader.PropertyToID("_Quantite"), IdVitesse = Shader.PropertyToID("_Vitesse"),
            IdDecalage = Shader.PropertyToID("_Decalage");

        /// <summary>À chaque image : montre cet état. Tout à zéro : rien ne se dessine.</summary>
        public void Montrer(ReglesAmbiance etat, AmbianceMeteo ambiance, float dt)
        {
            bool montre = VersionMeteo.Chute;
            foreach (var n in Nappes)
            {
                float q = montre ? (n.neige ? etat.Neige : etat.Pluie) : 0f;
                if (q <= 0.001f)
                {
                    if (n.rendu != null) n.rendu.enabled = false;
                    n.decalage = Vector3.zero;   // repart de zéro : le décalage ne grossit pas toute la partie
                    continue;
                }
                if (n.rendu == null && !Preparer(n)) continue;
                Vector2 vent = Froggy.Jardin.VentJardin.Direction * Froggy.Jardin.VentJardin.Force * n.prise;
                var vitesse = new Vector3(vent.x, -n.chute, vent.y);
                n.decalage += vitesse * dt;
                n.rendu.enabled = true;
                n.matiere.SetFloat(IdQuantite, q * 1.06f);   // la marge du fondu d'arrivée de chaque goutte
                n.matiere.SetVector(IdVitesse, vitesse);
                n.matiere.SetVector(IdDecalage, n.decalage);
            }
            if (montre && etat.Pluie > 0.02f && dt > 0f) Eclabousser(etat.Pluie, ambiance, dt);
        }

        private bool Preparer(Nappe n)
        {
            var modele = Resources.Load<Material>("Precipitation");   // en asset : le build garde le shader
            if (modele == null) return false;
            var go = new GameObject(n.nom);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = Gouttes(n.nom, n.nombre, n.nombre * 31 + (n.neige ? 7 : 0));
            n.matiere = new Material(modele) { name = n.nom, hideFlags = HideFlags.DontSave };
            n.matiere.SetColor("_Couleur", n.couleur);
            n.matiere.SetVector("_Boite", n.boite);
            n.matiere.SetFloat("_Largeur", n.largeur);
            n.matiere.SetFloat("_Longueur", n.longueur);
            n.matiere.SetFloat("_Flottement", n.flottement);
            n.rendu = go.AddComponent<MeshRenderer>();
            n.rendu.sharedMaterial = n.matiere;
            n.rendu.shadowCastingMode = ShadowCastingMode.Off;
            n.rendu.receiveShadows = false;
            n.rendu.lightProbeUsage = LightProbeUsage.Off;
            n.rendu.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return true;
        }

        /// <summary>Un quad par goutte : la place dans la boîte (0-1) en position, le coin et deux hasards en UV.</summary>
        public static Mesh Gouttes(string nom, int nombre, int graine)
        {
            var h = new System.Random(graine);
            var places = new Vector3[nombre * 4];
            var coins = new Vector2[nombre * 4];
            var hasards = new Vector2[nombre * 4];
            var triangles = new int[nombre * 6];
            Vector2[] quatre = { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) };
            for (int i = 0; i < nombre; i++)
            {
                var place = new Vector3((float)h.NextDouble(), (float)h.NextDouble(), (float)h.NextDouble());
                var tire = new Vector2((float)h.NextDouble(), (float)h.NextDouble());
                for (int k = 0; k < 4; k++)
                {
                    places[i * 4 + k] = place;
                    coins[i * 4 + k] = quatre[k];
                    hasards[i * 4 + k] = tire;
                }
                int t = i * 6, v = i * 4;
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                triangles[t + 3] = v; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
            }
            var m = new Mesh { name = nom, hideFlags = HideFlags.DontSave };
            m.vertices = places;
            m.uv = coins;
            m.uv2 = hasards;
            m.triangles = triangles;
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f);   // replié autour de la caméra : jamais écarté
            m.UploadMeshData(true);
            return m;
        }

        // ── les éclaboussures : là où la goutte touche vraiment (un rayon vers le bas), jamais deux fois au même endroit ──

        private void Eclabousser(float pluie, AmbianceMeteo ambiance, float dt)
        {
            var cam = Camera.main;
            if (cam == null) return;
            hasard ??= new System.Random(Graine != 0 ? Graine : System.Environment.TickCount);
            aEclabousser = Mathf.Min(aEclabousser + EclaboussuresParSeconde * pluie * dt, 12f);
            Vector3 devant = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            Vector3 centre = cam.transform.position + devant * RayonEclaboussures * 0.75f;
            while (aEclabousser >= 1f)
            {
                aEclabousser -= 1f;
                float a = (float)hasard.NextDouble() * Mathf.PI * 2f;
                float r = Mathf.Sqrt((float)hasard.NextDouble()) * RayonEclaboussures;
                Vector3 haut = centre + new Vector3(Mathf.Cos(a) * r, 9f, Mathf.Sin(a) * r);
                if (Toucher(haut, ambiance, out Vector3 point, out bool eau)) Eclabousser(point, eau);
            }
        }

        private bool Toucher(Vector3 haut, AmbianceMeteo ambiance, out Vector3 point, out bool eau)
        {
            point = default;
            eau = false;
            int n = Physics.RaycastNonAlloc(haut, Vector3.down, touches, 30f, ~0, QueryTriggerInteraction.Ignore);
            float meilleur = float.PositiveInfinity;
            RaycastHit choc = default;
            for (int i = 0; i < n; i++)
                if (touches[i].distance < meilleur) { meilleur = touches[i].distance; choc = touches[i]; }
            if (meilleur < float.PositiveInfinity)
            {
                if (choc.collider.GetComponentInParent<Modificateurs>() != null) return false;   // une Froggy : rien autour d'elle (un camouflé)
                point = choc.point;
            }
            if (ambiance != null && (meilleur == float.PositiveInfinity || point.y < ambiance.NiveauEau))
            {
                Bounds e = ambiance.Etang;
                if (haut.x < e.min.x || haut.x > e.max.x || haut.z < e.min.z || haut.z > e.max.z) return false;
                point = new Vector3(haut.x, ambiance.NiveauEau, haut.z);
                eau = true;
                return true;
            }
            return meilleur < float.PositiveInfinity && choc.normal.y > 0.5f;
        }

        private float Entre(float a, float b) => Mathf.Lerp(a, b, (float)hasard.NextDouble());

        private void Eclabousser(Vector3 point, bool eau)
        {
            if (couronnes == null)
            {
                couronnes = Systeme("Éclaboussures (couronnes)", 160, ParticleSystemRenderMode.HorizontalBillboard, DessinsCoup.Anneau, 0f, true);
                gouttes = Systeme("Éclaboussures (gouttes)", 400, ParticleSystemRenderMode.Billboard, DessinsCoup.Point, 1f, false);
            }
            Eclaboussures++;
            if (!eau)   // sur l'étang, les ronds sont ceux de l'eau elle-même
                couronnes.Emit(new ParticleSystem.EmitParams
                {
                    position = point + Vector3.up * 0.015f,
                    startSize = Entre(0.12f, 0.22f),
                    startLifetime = Entre(0.16f, 0.26f),
                    startColor = new Color(0.9f, 0.96f, 1f, 0.6f),
                }, 1);
            int n = 2 + hasard.Next(2);
            for (int i = 0; i < n; i++)
            {
                float a = Entre(0f, Mathf.PI * 2f), cote = Entre(0.3f, 0.8f);
                gouttes.Emit(new ParticleSystem.EmitParams
                {
                    position = point + Vector3.up * 0.02f,
                    velocity = new Vector3(Mathf.Cos(a) * cote, Entre(1f, 1.9f), Mathf.Sin(a) * cote),
                    startSize = Entre(0.018f, 0.034f),
                    startLifetime = Entre(0.18f, 0.32f),
                    startColor = new Color(0.9f, 0.96f, 1f, 0.8f),
                }, 1);
            }
        }

        private ParticleSystem Systeme(string nom, int max, ParticleSystemRenderMode mode, Texture2D image, float gravite, bool grandit)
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
            principal.gravityModifier = gravite;
            var emission = ps.emission;
            emission.enabled = false;
            var forme = ps.shape;
            forme.enabled = false;
            if (grandit)
            {
                var taille = ps.sizeOverLifetime;
                taille.enabled = true;
                taille.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.2f, 0f, 2.5f), new Keyframe(1f, 1f, 0.2f, 0f)));
            }
            var couleur = ps.colorOverLifetime;
            couleur.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.4f), new GradientAlphaKey(0f, 1f) });
            couleur.color = new ParticleSystem.MinMaxGradient(g);
            var rendu = go.GetComponent<ParticleSystemRenderer>();
            rendu.renderMode = mode;
            rendu.shadowCastingMode = ShadowCastingMode.Off;
            rendu.receiveShadows = false;
            rendu.sharedMaterial = DessinsCoup.Materiau(image);
            ps.Play();
            return ps;
        }

        private void OnDestroy()
        {
            foreach (var n in Nappes)
            {
                if (n.matiere != null) Destroy(n.matiere);
                if (n.rendu != null) Destroy(n.rendu.GetComponent<MeshFilter>().sharedMesh);
            }
        }
    }
}
