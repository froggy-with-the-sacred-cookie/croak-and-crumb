using System.Collections.Generic;
using Froggy.Especes;
using Froggy.Interface;
using Froggy.Objets;
using Froggy.Regles;
using UnityEngine;
using UnityEngine.Rendering;

namespace Froggy.Personnages
{
    /// <summary>
    /// Le repérage des autres joueurs dans le monde (11 décembre 2026, choix de Florent : on avait du mal à voir les
    /// rivales). Sur chaque Froggy qui n'est pas celle de ce joueur, un double de son contour porte deux matériaux :
    /// <list type="bullet">
    /// <item>Froggy/ContourJoueur, un contour à la couleur du joueur (celle de son jeton, ou de son équipe en 2v2), d'une
    /// largeur constante à l'écran, derrière le trait noir du modèle, et cerné d'un trait d'encre (le même shader, plus
    /// large) : un autocollant, comme les jetons du HUD, qui tranche sur l'herbe même quand la couleur s'en approche ;</item>
    /// <item>Froggy/SilhouetteJoueur, sa silhouette en hachures quand le décor la cache.</item>
    /// </list>
    /// Rien sur une camouflée (ReglesReperage.Marquer). Il s'installe seul en jeu ; chaque partie se coupe dans
    /// Froggy ▸ Repérage des joueurs (VersionReperage). Le double suit les os du modèle : il change avec lui (espèce,
    /// bascules des modèles).
    /// </summary>
    public class ReperageJoueurs : MonoBehaviour
    {
        /// <summary>Le nom du double posé dans le modèle (le camouflage et les autres effets le voient comme un rendu de plus).</summary>
        public const string NomDouble = "Repérage";

        private const float Recherche = 0.5f;
        private static readonly int IdCouleur = Shader.PropertyToID("_BaseColor");
        private static readonly int IdSens = Shader.PropertyToID("_Sens");
        private static readonly int IdCull = Shader.PropertyToID("_Cull");
        private static readonly int IdLargeur = Shader.PropertyToID("_Largeur");
        private static readonly int IdLargeurMax = Shader.PropertyToID("_LargeurMax");
        private static readonly int IdOpacite = Shader.PropertyToID("_Opacite");
        private static readonly int IdEcart = Shader.PropertyToID("_Ecart");
        // l'encre des jetons du HUD (VueHud.Encre)
        private static readonly Color Encre = new Color32(31, 58, 42, 255);

        public static ReperageJoueurs Actuel { get; private set; }

        private class Marque
        {
            public FroggyApparence froggy;
            public PorteurCookies porteur;
            public SkinnedMeshRenderer source, double_;
            public Material contour, encre, silhouette;
            public Material[] lesDeux, contourSeul, silhouetteSeule;
            public int formes;
        }

        private readonly Dictionary<FroggyApparence, Marque> marques = new Dictionary<FroggyApparence, Marque>();
        private readonly List<FroggyApparence> partis = new List<FroggyApparence>();
        private EffetCamouflage camouflage;
        private float prochaineRecherche;
        private bool listeFixe;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reinitialiser() => Actuel = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Installer()
        {
            if (Actuel != null) return;
            var objet = new GameObject("Repérage des joueurs");
            DontDestroyOnLoad(objet);
            objet.AddComponent<ReperageJoueurs>();
        }

        private void Awake()
        {
            if (Actuel == null) Actuel = this;
        }

        private void OnDestroy()
        {
            foreach (var m in marques.Values) Defaire(m);
            marques.Clear();
            if (Actuel == this) Actuel = null;
        }

        /// <summary>Vrai si cette Froggy porte en ce moment son double de repérage, allumé (pour les tests et les captures).</summary>
        public bool Marquee(FroggyApparence froggy) =>
            froggy != null && marques.TryGetValue(froggy, out var m) && m.double_ != null && m.double_.enabled;

        private void Update()
        {
            if (Time.unscaledTime >= prochaineRecherche)
            {
                prochaineRecherche = Time.unscaledTime + Recherche;
                Rechercher();
            }
            foreach (var m in marques.Values) MettreAJour(m);
        }

        /// <summary>Pour un test : une liste de Froggy fixe (pas de recherche dans les scènes), sans camouflage.</summary>
        public void Suivre(IEnumerable<FroggyApparence> liste)
        {
            listeFixe = true;
            foreach (var f in liste) Ajouter(f);
        }

        private void Ajouter(FroggyApparence f)
        {
            if (f != null && !marques.ContainsKey(f))
                marques[f] = new Marque { froggy = f, porteur = f.GetComponent<PorteurCookies>() };
        }

        /// <summary>Retrouve les Froggy de la scène.</summary>
        public void Rechercher()
        {
            if (!listeFixe)
            {
                foreach (var f in FindObjectsByType<FroggyApparence>(FindObjectsInactive.Exclude)) Ajouter(f);
                camouflage = FindAnyObjectByType<EffetCamouflage>();
            }

            partis.Clear();
            foreach (var paire in marques)
                if (paire.Key == null) partis.Add(paire.Key);
            foreach (var f in partis)
            {
                Defaire(marques[f]);
                marques.Remove(f);
            }
        }

        /// <summary>Allume, éteint et teint le double d'une Froggy pour cette image (un test l'appelle hors jeu).</summary>
        public void MettreAJourTout()
        {
            foreach (var m in marques.Values) MettreAJour(m);
        }

        private void MettreAJour(Marque m)
        {
            if (m.froggy == null) return;
            GameObject joueur = m.froggy.gameObject;
            bool camouflee = camouflage != null && camouflage.EstCamoufle(joueur);
            float opacite = camouflage != null ? camouflage.Opacite(joueur) : 1f;
            bool marquer = ReglesReperage.Marquer(HudPartie.EstJoueurLocal(m.froggy), camouflee, opacite);
            bool contour = marquer && !VersionReperage.ContourAvant;
            bool silhouette = marquer && !VersionReperage.SansSilhouette;

            if (!contour && !silhouette)
            {
                if (m.double_ != null) m.double_.enabled = false;
                return;
            }
            if (m.source == null || m.double_ == null) Construire(m);
            if (m.double_ == null) return;

            Material[] voulus = contour && silhouette ? m.lesDeux : contour ? m.contourSeul : m.silhouetteSeule;
            Material[] poses = m.double_.sharedMaterials;
            // le camouflage échange les matériaux de tous les rendus (le double compris) le temps de son effet, puis les
            // rend : tant que ce ne sont pas les nôtres, on attend
            bool notres = poses.Length > 0 && (poses[0] == m.contour || poses[0] == m.silhouette);
            if (!notres)
            {
                m.double_.enabled = false;
                return;
            }
            if (poses.Length != voulus.Length || poses[0] != voulus[0]) m.double_.sharedMaterials = voulus;

            Color couleur = m.porteur != null && m.porteur.Joueur > 0 ? HudPartie.CouleurJoueur(m.porteur.Joueur) : Color.white;
            m.contour.SetColor(IdCouleur, couleur);
            m.encre.SetColor(IdCouleur, Encre);
            m.silhouette.SetColor(IdCouleur, couleur);
            for (int i = 0; i < m.formes; i++)
                m.double_.SetBlendShapeWeight(i, m.source.GetBlendShapeWeight(i));
            m.double_.enabled = m.source.gameObject.activeInHierarchy;
        }

        // le double du contour du modèle affiché (coque retournée des espèces) ; à défaut (Froggy P, B, Kawaii), du plus
        // gros maillage, normales vers l'extérieur
        private void Construire(Marque m)
        {
            Detruire(m);
            SkinnedMeshRenderer source = null;
            float sens = -1f;
            foreach (var r in m.froggy.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r.name == ModelesEspeces.NomContour && r.sharedMesh != null) { source = r; break; }
            if (source == null)
            {
                sens = 1f;
                int sommets = 0;
                foreach (var r in m.froggy.GetComponentsInChildren<SkinnedMeshRenderer>(false))
                    if (r.name != NomDouble && r.sharedMesh != null && r.sharedMesh.vertexCount > sommets)
                    {
                        source = r;
                        sommets = r.sharedMesh.vertexCount;
                    }
            }
            if (source == null) return;

            var objet = new GameObject(NomDouble) { layer = source.gameObject.layer };
            objet.transform.SetParent(source.transform.parent, false);
            objet.transform.localPosition = source.transform.localPosition;
            objet.transform.localRotation = source.transform.localRotation;
            objet.transform.localScale = source.transform.localScale;
            var d = objet.AddComponent<SkinnedMeshRenderer>();
            d.sharedMesh = source.sharedMesh;
            d.bones = source.bones;
            d.rootBone = source.rootBone;
            d.localBounds = source.localBounds;
            d.quality = source.quality;
            d.shadowCastingMode = ShadowCastingMode.Off;
            d.receiveShadows = false;
            d.lightProbeUsage = LightProbeUsage.Off;
            d.reflectionProbeUsage = ReflectionProbeUsage.Off;
            d.skinnedMotionVectors = false;

            m.contour = new Material(Modele("ContourJoueur")) { name = "Contour du joueur" };
            m.contour.SetFloat(IdSens, sens);
            m.contour.SetFloat(IdCull, (float)(sens < 0f ? CullMode.Back : CullMode.Front));
            m.contour.SetFloat(IdLargeur, ReglesReperage.LargeurContour);
            m.contour.SetFloat(IdLargeurMax, ReglesReperage.LargeurMax);
            // l'encre : la même coque, un peu plus large ; plus loin derrière le corps, elle ne paraît qu'au-delà de la couleur
            m.encre = new Material(m.contour) { name = "Encre du contour" };
            m.encre.SetFloat(IdLargeur, ReglesReperage.LargeurContour + ReglesReperage.LargeurEncre);
            m.encre.SetFloat(IdLargeurMax, ReglesReperage.LargeurMax * 1.3f);
            // la face de la coque tournée vers la caméra : la plus proche, pour que le corps ne cache pas sa propre silhouette
            m.silhouette = new Material(Modele("SilhouetteJoueur")) { name = "Silhouette du joueur" };
            m.silhouette.SetFloat(IdCull, (float)(sens < 0f ? CullMode.Front : CullMode.Back));
            m.silhouette.SetFloat(IdOpacite, ReglesReperage.OpaciteSilhouette);
            m.silhouette.SetFloat(IdEcart, ReglesReperage.EcartSilhouette);
            m.lesDeux = new[] { m.contour, m.encre, m.silhouette };
            m.contourSeul = new[] { m.contour, m.encre };
            m.silhouetteSeule = new[] { m.silhouette };
            d.sharedMaterials = m.lesDeux;
            d.enabled = false;

            m.source = source;
            m.double_ = d;
            m.formes = source.sharedMesh.blendShapeCount;
        }

        private static Material Modele(string nom)
        {
            var m = Resources.Load<Material>("Reperage/" + nom);
            return m != null ? m : new Material(Shader.Find("Froggy/" + nom));
        }

        private static void Detruire(Marque m)
        {
            if (m.double_ != null) Jeter(m.double_.gameObject);
            if (m.contour != null) Jeter(m.contour);
            if (m.encre != null) Jeter(m.encre);
            if (m.silhouette != null) Jeter(m.silhouette);
            m.double_ = null;
            m.source = null;
            m.contour = m.encre = m.silhouette = null;
        }

        // hors jeu (tests), Destroy n'agit pas
        private static void Jeter(Object o)
        {
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }

        private static void Defaire(Marque m)
        {
            if (m != null) Detruire(m);
        }
    }
}
