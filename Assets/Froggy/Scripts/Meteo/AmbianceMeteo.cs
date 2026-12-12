using Froggy.Interface;
using Froggy.Jardin;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Froggy.Meteo
{
    /// <summary>
    /// La météo à l'écran (12 décembre 2026, proposition ; recherche : Docs/Recherches/meteo-visuelle-2026-12-12.md). Jusque-là
    /// la pluie et la neige changeaient la vitesse sans que rien ne tombe. S'installe seul en jeu et lit la phase du
    /// GestionnaireMeteo qui tourne (hors ligne, chez l'hôte ou en Miroir) : en ligne, chacun voit la même météo.
    ///
    /// Une seule source (skill tech-art) : il pose les globales de shader de Meteo.hlsl (pluie, mouillé, neige, couvert), que
    /// lisent le décor (Froggy/CouleurSommet), l'étang (Froggy/Eau) et le ciel (Froggy/Ciel) ; il baisse le soleil, épaissit
    /// la brume et renforce le vent (VentJardin.Renfort). Ce qui tombe est dans VueMeteo.
    /// Au calme, tout est remis exactement comme avant. Cosmétique : aucune règle ne le lit.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class AmbianceMeteo : MonoBehaviour
    {
        private const float Recherche = 0.5f;

        /// <summary>La couleur du ciel couvert et de la brume : gris bleu sous la pluie, presque blanc sous la neige.</summary>
        public static readonly Color CielPluie = new Color(0.56f, 0.64f, 0.70f), CielNeige = new Color(0.78f, 0.83f, 0.89f);
        public const float SoleilPluie = 0.4f, SoleilNeige = 0.6f;          // ce qui reste de l'intensité du soleil
        public const float BrumeDebut = 18f, BrumeFin = 105f;               // m : un cookie à l'autre bout se devine encore
        public const float VentPluie = 0.35f, VentNeige = 0.08f;

        /// <summary>L'orage : la même pluie sous un ciel d'ardoise, plus sombre, plus venteux, que la foudre éclaire (VueOrage).</summary>
        public static readonly Color CielOrage = new Color(0.36f, 0.42f, 0.50f);
        public const float SoleilOrage = 0.26f, VentOrage = 0.6f;
        public const float EclatSoleil = 1.1f;              // ce qu'un éclair proche ajoute à l'intensité du soleil

        private static readonly int IdMeteo = Shader.PropertyToID("_FroggyMeteo"), IdCouvert = Shader.PropertyToID("_FroggyCouvert"),
            IdNiveau = Shader.PropertyToID("_FroggyNiveauEau"), IdPlaques = Shader.PropertyToID("_FroggyPlaques"),
            IdGivre = Shader.PropertyToID("_FroggyGivre"), IdEclair = Shader.PropertyToID("_FroggyEclair");
        private static readonly Vector4[] plaques = new Vector4[ReglesVerglas.Max];

        /// <summary>L'ambiance de cette partie (celle qui s'est installée au lancement).</summary>
        public static AmbianceMeteo Actuelle { get; private set; }

        private ReglesAmbiance etat;
        private GestionnaireMeteo meteo;
        private VueMeteo vue;
        private float prochaineRecherche;
        private RenduMeteo dernier;          // la neige qui fond garde sa couleur de ciel
        private bool orageux;                // et l'orage qui s'éloigne, la sienne
        private VueOrage orage;

        // ce qu'on a changé, pour le rendre tel quel
        private Light soleil;
        private float soleilIntensite;
        private Color soleilCouleur;
        private bool brumePrise;
        private Scene brumeScene;
        private float brumeDebut, brumeFin;
        private Color brumeCouleur;

        public ReglesAmbiance Etat => etat;
        public VueMeteo Vue => vue;
        public VueOrage Orage => orage;

        /// <summary>L'événement annoncé ou en cours, ou null (AmbianceSonore l'écoute).</summary>
        public DefinitionEvenement Annoncee { get; private set; }

        /// <summary>La surface de l'étang et son emprise (x, z), s'il y en a un.</summary>
        public float NiveauEau { get; private set; } = -1000f;
        public Bounds Etang { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reinitialiser()
        {
            Actuelle = null;
            Vider();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Installer()
        {
            if (Actuelle != null) return;
            var objet = new GameObject("Ambiance météo");
            DontDestroyOnLoad(objet);
            objet.AddComponent<AmbianceMeteo>();
        }

        private void Awake()
        {
            if (Actuelle == null) Actuelle = this;
            vue = gameObject.AddComponent<VueMeteo>();
            orage = gameObject.AddComponent<VueOrage>();
        }

        private void OnDisable()
        {
            Rendre();
            Vider();
        }

        private void OnDestroy()
        {
            if (Actuelle == this) Actuelle = null;
        }

        private static void Vider()
        {
            Shader.SetGlobalVector(IdMeteo, Vector4.zero);
            Shader.SetGlobalVector(IdCouvert, Vector4.zero);
            Shader.SetGlobalVector(IdGivre, Vector4.zero);
            Shader.SetGlobalVector(IdEclair, Vector4.zero);
            VentJardin.Renfort = 0f;
        }

        private void LateUpdate() => Pas(Time.deltaTime);

        /// <summary>Une image : lit la météo, avance les fondus, pose tout.</summary>
        public void Pas(float dt)
        {
            Chercher();
            var phase = PhaseMeteo.Calme;
            var rendu = RenduMeteo.Aucun;
            bool verglas = false, foudre = false;
            Annoncee = null;
            if (meteo != null && meteo.EnMarche && meteo.Regles != null && meteo.Courant != null)
            {
                phase = meteo.Regles.Phase;
                Annoncee = meteo.Courant;
                rendu = Annoncee.rendu;
                verglas = Annoncee.plaquesDeVerglas > 0;
                foudre = Annoncee.foudre && VersionMeteo.Foudre;
            }
            bool avant = etat.Calme;
            if (rendu != RenduMeteo.Aucun) { dernier = rendu; orageux = Annoncee.foudre; }
            etat.Pas(phase, rendu, dt, verglas);
            if (!etat.Calme || orage.Lueur > 0f)
                orage.Suivre(foudre ? meteo.Graine : 0, foudre ? Annoncee.duree : 0f, foudre ? meteo.Ecoule : -1f, dt, ReglagesJoueur.Actuels.flashs);
            if (etat.Calme)
            {
                if (!avant) { Rendre(); Vider(); orage.Eteindre(); vue.Montrer(default, this, 0f); }
                return;
            }
            Poser(dt);
        }

        /// <summary>Saute les fondus, pour une capture ou un test : « secondes » de cet événement, d'un coup.</summary>
        public void Sauter(PhaseMeteo phase, RenduMeteo rendu, float secondes, bool verglas = false)
        {
            dernier = rendu;
            for (float t = 0f; t < secondes; t += 0.1f) etat.Pas(phase, rendu, 0.1f, verglas);
        }

        private void Poser(float dt)
        {
            bool neige = dernier == RenduMeteo.Neige;
            Color ciel = neige ? CielNeige : orageux ? CielOrage : CielPluie;
            float couvert = VersionMeteo.Ciel ? Mathf.SmoothStep(0f, 1f, etat.Couvert) : 0f;
            bool sol = VersionMeteo.Sol;
            Color l = ciel.linear;
            Shader.SetGlobalVector(IdMeteo, new Vector4(sol ? etat.Pluie : 0f, sol ? etat.Mouille : 0f, etat.Neige, sol ? etat.NeigeAuSol : 0f));
            Shader.SetGlobalVector(IdCouvert, new Vector4(l.r, l.g, l.b, couvert));
            Shader.SetGlobalFloat(IdNiveau, NiveauEau);
            VentJardin.Renfort = etat.Couvert * (neige ? VentNeige : orageux ? VentOrage : VentPluie);
            Givrer();
            Eclairer(couvert, neige);
            Embrumer(couvert, Color.Lerp(ciel, new Color(0.80f, 0.86f, 0.98f), orage.Lueur * 0.35f));
            vue.Montrer(etat, this, dt);
        }

        // les plaques de l'événement : elles informent, aucune bascule ne les cache
        private void Givrer()
        {
            int n = 0;
            if (etat.Givre > 0f && meteo != null)
                for (; n < meteo.Plaques.Count && n < plaques.Length; n++) plaques[n] = meteo.Plaques[n];
            if (n > 0) Shader.SetGlobalVectorArray(IdPlaques, plaques);
            Shader.SetGlobalVector(IdGivre, new Vector4(etat.Givre, n, 0f, 0f));
        }

        private void Eclairer(float couvert, bool neige)
        {
            if (soleil == null)
            {
                foreach (var l in FindObjectsByType<Light>())
                    if (l.type == LightType.Directional) { soleil = l; break; }
                if (soleil == null) return;
                soleilIntensite = soleil.intensity;
                soleilCouleur = soleil.color;
            }
            soleil.intensity = soleilIntensite * Mathf.Lerp(1f, neige ? SoleilNeige : orageux ? SoleilOrage : SoleilPluie, couvert)
                + orage.Lueur * EclatSoleil;
            soleil.color = Color.Lerp(soleilCouleur, new Color(0.86f, 0.93f, 1f), couvert * 0.8f);
        }

        private void Embrumer(float couvert, Color ciel)
        {
            Scene active = SceneManager.GetActiveScene();
            if (!brumePrise || brumeScene != active)   // le brouillard est celui de la scène active : le jardin arrive en différé
            {
                brumePrise = true;
                brumeScene = active;
                brumeDebut = RenderSettings.fogStartDistance;
                brumeFin = RenderSettings.fogEndDistance;
                brumeCouleur = RenderSettings.fogColor;
            }
            RenderSettings.fogStartDistance = Mathf.Lerp(brumeDebut, BrumeDebut, couvert);
            RenderSettings.fogEndDistance = Mathf.Lerp(brumeFin, BrumeFin, couvert);
            RenderSettings.fogColor = Color.Lerp(brumeCouleur, ciel, couvert);
        }

        private void Rendre()
        {
            if (soleil != null)
            {
                soleil.intensity = soleilIntensite;
                soleil.color = soleilCouleur;
            }
            soleil = null;
            if (brumePrise && brumeScene == SceneManager.GetActiveScene())
            {
                RenderSettings.fogStartDistance = brumeDebut;
                RenderSettings.fogEndDistance = brumeFin;
                RenderSettings.fogColor = brumeCouleur;
            }
            brumePrise = false;
        }

        private void Chercher()
        {
            if (meteo != null && meteo.isActiveAndEnabled && meteo.EnMarche) return;
            if (Time.unscaledTime < prochaineRecherche) return;
            prochaineRecherche = Time.unscaledTime + Recherche;
            // en ligne, celui de la scène est éteint et celui de PartieReseau tourne
            foreach (var m in FindObjectsByType<GestionnaireMeteo>())
                if (m.EnMarche) { meteo = m; break; }
            NiveauEau = -1000f;
            foreach (var r in FindObjectsByType<MeshRenderer>())
            {
                if (r.sharedMaterial == null || !r.sharedMaterial.shader.name.StartsWith("Froggy/Eau")) continue;
                NiveauEau = r.bounds.center.y;
                Etang = r.bounds;
                break;
            }
        }
    }
}
