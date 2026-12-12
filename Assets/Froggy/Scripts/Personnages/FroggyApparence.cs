using System.Collections.Generic;
using System.Linq;
using Froggy.Especes;
using Froggy.Template;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Froggy.Personnages
{
    /// <summary>
    /// Outil de test : choisit le modèle de Froggy affiché (actions Previous / Next) et l'anime d'après le Rigidbody
    /// (Repos, Course, Saut, et Atterrissage au retour au sol si le modèle l'a : elle court dès qu'elle bouge, la marche
    /// revient par Froggy ▸ Personnages ▸ Marche (avant)) ; Interact lance la Victoire. Seul l'habillage change : déplacement, collider et
    /// physique restent ceux du joueur. Le choix n'est pas sauvegardé. Sans raccourcis (vitrines du jardin, où E est le pas
    /// de côté), le menu de debug choisit le modèle et joue ses gestes (Jouer). L'index -1 garde la forme provisoire du
    /// template.
    ///
    /// L'espèce (RETENTION.md, section 4) se pose par <see cref="Espece"/> : bots (BotsPartie), joueurs en ligne
    /// (FroggyReseau) ; sans quoi le joueur de cette machine prend celle qu'il a choisie au menu (ChoixEspece).
    /// Une espèce qui a son modèle (ModelesEspeces : Meshy, armé du squelette de P) l'affiche, avec ses propres gestes
    /// (son caractère, Docs/Design/CARACTERES.md ; ceux de P si Froggy ▸ Espèces ▸ Gestes de Froggy P est coché) ;
    /// sinon, ou si Froggy ▸ Espèces ▸ Froggy P teinte est coché (VersionEspeces), Froggy P mise à la taille de
    /// l'espèce, peau, ventre et joues reteints (copies de ses matériaux, que le camouflage peut encore rendre
    /// transparentes). Seule l'apparence change.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(PlayerInput))]
    public class FroggyApparence : MonoBehaviour
    {
        [System.Serializable]
        public class Modele
        {
            public string nom;
            [Tooltip("Racine du FBX qui porte le modèle (le Repos).")]
            public GameObject prefab;
            public RuntimeAnimatorController animateur;
            [Tooltip("Rotation du modèle autour de la verticale, en degrés, si son avant n'est pas l'avant du joueur.")]
            public float lacet;
        }

        [SerializeField] private List<Modele> modeles = new List<Modele>();

        [Tooltip("Partie visible du joueur, tournée vers la direction de course : le modèle y est posé.")]
        [SerializeField] private Transform visual;

        [Tooltip("Rendus de la forme provisoire du template, cachés tant qu'un modèle est affiché.")]
        [SerializeField] private List<Renderer> aCacher = new List<Renderer>();

        [Tooltip("Hauteur du modèle, en m, pieds posés en bas du collider. PROVISOIRE.")]
        [SerializeField] private float hauteur = 1f;

        [Tooltip("-1 : la forme provisoire du template.")]
        [SerializeField] private int modeleDeDepart;

        [Tooltip("Previous / Next changent de modèle, Interact lance la Victoire, et l'aide s'affiche. Sans : le menu de debug.")]
        [SerializeField] private bool raccourcis = true;

        [Tooltip("Durée de vol au-delà de laquelle Froggy joue son atterrissage en touchant le sol (s'il en a un), en s. PROVISOIRE.")]
        [SerializeField] private float volPourAtterrir = 0.25f;

        private static readonly int Vitesse = Animator.StringToHash("Vitesse");
        private static readonly int AuSol = Animator.StringToHash("AuSol");
        private static readonly int Saut = Animator.StringToHash("Saut");
        private static readonly int Victoire = Animator.StringToHash("Victoire");
        private static readonly int CouleurDeBase = Shader.PropertyToID("_BaseColor");

        // copies teintes des matériaux de P, partagées par toutes les Froggy d'une même espèce (9 au plus)
        private static readonly Dictionary<(Material, Espece), Material> teintes = new Dictionary<(Material, Espece), Material>();
        private static readonly Dictionary<Material, Material> origines = new Dictionary<Material, Material>();

        private Rigidbody body;
        private TemplatePlayerController controleur;
        private Froggy.Deplacement.DeplacementWow wow;   // la caméra WoW éteint le contrôleur du template : c'est lui qui sait le sol
        private InputAction precedent;
        private InputAction suivant;
        private InputAction victoire;

        // le dernier modèle choisi dans la partie : il suit un changement de scène (contour de l'arène dans les vitrines)
        private static int? choixDeLaPartie;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Oublier()
        {
            choixDeLaPartie = null;   // sans rechargement de domaine, il survivrait à la partie
            teintes.Clear();
            origines.Clear();
        }

        [System.NonSerialized] private Espece espece;
        [System.NonSerialized] private string skin;
        [System.NonSerialized] private bool especeDonnee;
        [System.NonSerialized] private float hauteurModele;   // hauteur du modèle affiché à l'échelle 1, en m

        private int courant = -1;
        private GameObject instance;
        private Animator animator;
        private bool etaitAuSol = true;
        private float enLAir;                 // durée du vol en cours, en s
        private bool aUnAtterrissage;         // le modèle affiché a son clip « Atterrissage »
        private readonly Dictionary<int, string> nomsEtats = new Dictionary<int, string>();   // couche de base : empreinte → nom

        // les clips du déplacement, joués par la vitesse : tous les autres sont des gestes qu'on lance par leur nom
        private static readonly string[] Deplacement = { "Repos", "Marche", "Course", CourseAvant };
        private const string CourseAvant = "CourseAvant";
        private RuntimeAnimatorController animateurDuModele;   // celui du modèle, sans la bascule de la course
        private bool courseAvant;                              // la bascule appliquée en ce moment
        private string[] gestes = new string[0];

        public string NomCourant => courant >= 0 ? modeles[courant].nom : "";
        public int Courant => courant;

        /// <summary>
        /// L'espèce de cette Froggy. À poser avant son activation (bots, joueurs en ligne) ; changée ensuite, le modèle
        /// affiché suit tout de suite.
        /// </summary>
        public Espece Espece
        {
            get => espece;
            set
            {
                espece = ContenuEspeces.Existe(value) ? value : Espece.Froggy;
                especeDonnee = true;
                if (instance != null && courant >= 0)
                    Habiller();
            }
        }

        /// <summary>Le skin de cette Froggy (ContenuSkins) ; null : son habit d'origine. À poser avant son espèce, ou après.</summary>
        public string Skin
        {
            get => skin;
            set
            {
                if (skin == value) return;
                skin = value;
                if (instance != null && courant >= 0)
                    Habiller();
            }
        }
        public Animator Animateur => animator;
        public int Nombre => modeles.Count;
        public string Nom(int index) => modeles[index].nom;

        /// <summary>
        /// Pour une Froggy pilotée ailleurs (un autre joueur en réseau, P2-02) : sa vitesse et son contact au sol, lus ici
        /// au lieu du Rigidbody et du contrôleur (qui sont coupés chez les autres). Vide : comme avant.
        /// </summary>
        public System.Func<Vector3> VitesseExterne { get; set; }
        public System.Func<bool> AuSolExterne { get; set; }

        /// <summary>Les gestes du modèle affiché (Saut, Victoire, Torgnole, Croassement…), dans l'ordre alphabétique.</summary>
        public IReadOnlyList<string> Gestes => gestes;

        /// <summary>
        /// Froggy nage (GestesFroggy le pose) : le vol ne se compte pas, et la sortie de l'eau ne finit pas en atterrissage.
        /// </summary>
        public bool DansLEau { get; set; }

        /// <summary>
        /// L'état joué par la couche de base (pendant un fondu, celui vers lequel on va) : « Deplacement », « Saut », un
        /// geste… ; null sans modèle animé ou pour un état inconnu.
        /// </summary>
        public string Etat
        {
            get
            {
                if (animator == null || animator.runtimeAnimatorController == null || !animator.isActiveAndEnabled) return null;
                int h = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0).shortNameHash
                                                   : animator.GetCurrentAnimatorStateInfo(0).shortNameHash;
                return nomsEtats.TryGetValue(h, out string nom) ? nom : null;
            }
        }

        private const string TorgnoleNeuve = "Torgnole", TorgnoleAvant = "TorgnoleAvant";
        private static readonly int HashTorgnoleAvant = Animator.StringToHash(TorgnoleAvant);

        /// <summary>
        /// Joue un geste du modèle affiché : l'état du même nom dans son contrôleur (« Deplacement » ramène au
        /// déplacement, utile après une boucle comme la nage). Un geste que le modèle n'a pas (« Dash ») ne fait rien.
        /// </summary>
        public void Jouer(string geste)
        {
            if (animator == null || animator.runtimeAnimatorController == null || string.IsNullOrEmpty(geste)) return;
            // Froggy ▸ Personnages ▸ Torgnole (avant) : le geste d'avant, s'il est rangé à côté (VersionGestes)
            if (geste == TorgnoleNeuve && VersionGestes.TorgnoleAvant && animator.HasState(0, HashTorgnoleAvant))
                geste = TorgnoleAvant;
            int h = Animator.StringToHash(geste);
            if (animator.HasState(0, h))
                animator.CrossFadeInFixedTime(h, 0.1f);
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            controleur = GetComponent<TemplatePlayerController>();
            wow = GetComponent<Froggy.Deplacement.DeplacementWow>();
            var actions = GetComponent<PlayerInput>().actions;
            precedent = actions["Previous"];
            suivant = actions["Next"];
            victoire = actions["Interact"];
        }

        private void OnEnable() => VersionEspeces.Change += Rhabiller;
        private void OnDisable() => VersionEspeces.Change -= Rhabiller;

        // une bascule du menu Froggy ▸ Espèces (P teinte, contour) : l'habit change tout de suite, même en partie
        private void Rhabiller()
        {
            if (instance != null && courant >= 0)
                Habiller();
        }

        private void Start()
        {
            // le joueur de cette machine (PlayerInput allumé) prend l'espèce choisie au menu ; les autres l'ont reçue
            if (!especeDonnee)
            {
                var entree = GetComponent<PlayerInput>();
                bool local = entree != null && entree.enabled;
                espece = local ? ChoixEspece.Locale : Espece.Froggy;
                if (local) skin = ChoixSkin.Porte(espece);
            }
            int depart = choixDeLaPartie ?? modeleDeDepart;
            if (modeles.Count > 0 && depart >= 0)
                Afficher(Mathf.Min(depart, modeles.Count - 1));
        }

        private void Update()
        {
            if (raccourcis && modeles.Count > 1)
            {
                if (suivant.WasPressedThisFrame()) Afficher((courant + 1) % modeles.Count);
                if (precedent.WasPressedThisFrame()) Afficher((courant + modeles.Count - 1) % modeles.Count);
            }
            if (animator == null)
                return;
            if (courseAvant != VersionGestes.CourseAvant)
                animator.runtimeAnimatorController = AvecSaCourse(animateurDuModele);

            Vector3 v = VitesseExterne != null ? VitesseExterne() : body.linearVelocity;
            bool auSol = AuSolExterne != null ? AuSolExterne()
                : wow != null && wow.enabled ? wow.AuSol : controleur == null || controleur.IsGrounded;
            float auSolVite = new Vector2(v.x, v.z).magnitude;
            animator.SetFloat(Vitesse, ReglesGestes.VitesseAnimee(auSolVite, !VersionGestes.Marche), 0.1f, Time.deltaTime);
            animator.SetBool(AuSol, auSol);
            if (etaitAuSol && !auSol && v.y > 0.5f)
                animator.SetTrigger(Saut);
            if (DansLEau)
                enLAir = 0f;   // nager n'est pas voler
            else if (!auSol)
                enLAir += Time.deltaTime;
            else
            {
                // retour au sol après un vrai vol (pas une marche qu'on descend) : l'atterrissage, s'il existe ; il ne
                // coupe pas un geste en cours (sortie de l'eau, repoussé, touché), qui a sa propre réception
                if (!etaitAuSol && aUnAtterrissage && enLAir > volPourAtterrir && EnDeplacement())
                    animator.CrossFadeInFixedTime("Atterrissage", 0.05f);
                enLAir = 0f;
            }
            etaitAuSol = auSol;
            if (raccourcis && victoire.WasPressedThisFrame())
                animator.SetTrigger(Victoire);
        }

        private bool EnDeplacement()
        {
            string etat = Etat;
            return etat == null || etat == "Deplacement" || etat == "Saut" || etat == "Atterrissage";
        }

        /// <summary>Lance la célébration du modèle affiché (aussi depuis le menu de debug).</summary>
        public void Celebrer()
        {
            if (animator != null)
                animator.SetTrigger(Victoire);
        }

        public void Afficher(int index)
        {
            if (index >= -1 && index < modeles.Count)
                choixDeLaPartie = index;
            if (index == -1 && courant != -1)
            {
                // retour à la forme provisoire du template
                if (instance != null)
                    Destroy(instance);
                instance = null;
                animator = null;
                courant = -1;
                foreach (var r in aCacher)
                    if (r != null) r.enabled = true;
                gestes = new string[0];
                nomsEtats.Clear();
                aUnAtterrissage = false;
                return;
            }
            if (index == courant || index < 0 || index >= modeles.Count || modeles[index].prefab == null)
                return;
            courant = index;
            Habiller();
        }

        /// <summary>
        /// (Re)pose le modèle affiché : celui de l'espèce s'il en a un (ModelesEspeces, sauf bascule vers P teinte), avec
        /// ses gestes (ou ceux de P, par bascule) ; sinon le modèle choisi (P par défaut). Mis à la taille de l'espèce,
        /// teint s'il est P.
        /// </summary>
        private void Habiller()
        {
            if (instance != null)
                Destroy(instance);

            var m = modeles[courant];
            var fiche = VersionEspeces.PTeinte || (espece == Espece.Froggy && VersionEspeces.FroggyP) ? null : ModelesEspeces.Actuels;
            ModelesEspeces.Modele propre = fiche != null ? fiche.Pour(espece) : null;
            RuntimeAnimatorController animateur = propre == null ? m.animateur
                : VersionEspeces.GestesP && propre.gestesP != null ? propre.gestesP
                : propre.animateur != null ? propre.animateur : m.animateur;
            instance = Instantiate(propre != null ? propre.modele : m.prefab, visual);
            instance.name = propre != null ? espece.ToString() : m.nom;
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.Euler(0f, propre != null ? propre.lacet : m.lacet, 0f);
            instance.transform.localScale = Vector3.one;

            // hauteur du modèle mesurée sur sa pose de liaison, à l'échelle 1 (contour compris, qu'il soit montré ou
            // non) ; Poser le met à la taille de l'espèce
            hauteurModele = Bornes(instance).size.y;
            if (propre != null)
                foreach (var r in instance.GetComponentsInChildren<Renderer>(true))
                    if (r.name == ModelesEspeces.NomContour) r.enabled = !VersionEspeces.SansContour;
            Poser();
            Teinter();
            if (propre != null && ContenuSkins.De(espece, skin).Skin != null) PeauSkin.Poser(instance, skin);

            animator = instance.GetComponent<Animator>();
            if (animator == null)
                animator = instance.AddComponent<Animator>();
            animateurDuModele = animateur;
            animator.runtimeAnimatorController = AvecSaCourse(animateur);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            etaitAuSol = true;
            gestes = animateur != null
                ? animateur.animationClips.Select(c => c.name).Where(n => !Deplacement.Contains(n)).Distinct().OrderBy(n => n).ToArray()
                : new string[0];
            aUnAtterrissage = gestes.Contains("Atterrissage");
            nomsEtats.Clear();
            foreach (string nom in gestes.Concat(new[] { "Deplacement", "Saut", "Victoire" }))
                nomsEtats[Animator.StringToHash(nom)] = nom;
            enLAir = 0f;

            foreach (var r in aCacher)
                if (r != null) r.enabled = false;
        }

        /// <summary>
        /// Le contrôleur à jouer : tel quel, ou avec l'ancien clip de course à la place du neuf (Froggy ▸ Personnages ▸
        /// Course pieds au sol (avant)), si le modèle l'a gardé.
        /// </summary>
        private RuntimeAnimatorController AvecSaCourse(RuntimeAnimatorController animateur)
        {
            courseAvant = VersionGestes.CourseAvant;
            if (!courseAvant || animateur == null) return animateur;
            var neuve = animateur.animationClips.FirstOrDefault(c => c.name == "Course");
            var avant = animateur.animationClips.FirstOrDefault(c => c.name == CourseAvant);
            if (neuve == null || avant == null) return animateur;
            var bascule = new AnimatorOverrideController(animateur);
            bascule[neuve] = avant;
            return bascule;
        }

        /// <summary>Mise à la hauteur voulue (celle de l'espèce), pieds en bas du collider.</summary>
        private void Poser()
        {
            float taille = hauteur * ContenuEspeces.De(espece).Taille;
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localScale = Vector3.one * (hauteurModele > 0.001f ? taille / hauteurModele : 1f);
            var box = GetComponent<BoxCollider>();
            float bas = box != null ? transform.TransformPoint(box.center - Vector3.up * box.size.y * 0.5f).y : transform.position.y;
            instance.transform.position += Vector3.up * (bas - Pieds(instance));
        }

        /// <summary>
        /// Le bas du modèle (ses pieds), en m dans le monde : la boîte de chaque maillage, en pose de liaison, pas celle de
        /// son rendu. Florent, 11 décembre 2026 : « Froggy ne touche pas le sol ». La boîte d'un SkinnedMeshRenderer
        /// importé descend de 9 à 19 cm sous les pieds (mesuré sur les quatre espèces : pieds à 0, contour à −0,9 cm,
        /// boîte du rendu à −10 à −20 cm) ; posée sur le bas du collider, elle les soulevait d'autant.
        /// </summary>
        public static float Pieds(GameObject racine)
        {
            float bas = float.PositiveInfinity;
            foreach (var r in racine.GetComponentsInChildren<Renderer>())
            {
                Mesh mesh = r is SkinnedMeshRenderer smr ? smr.sharedMesh
                    : r is MeshRenderer && r.TryGetComponent(out MeshFilter f) ? f.sharedMesh : null;
                if (mesh == null) { bas = Mathf.Min(bas, r.bounds.min.y); continue; }
                Bounds mb = mesh.bounds;
                Matrix4x4 versMonde = r.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var coin = mb.center + Vector3.Scale(mb.extents,
                        new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    bas = Mathf.Min(bas, versMonde.MultiplyPoint3x4(coin).y);
                }
            }
            return float.IsPositiveInfinity(bas) ? racine.transform.position.y : bas;
        }

        /// <summary>
        /// Les couleurs de l'espèce sur les matériaux de Froggy P (peau, ventre, joues), par copies partagées ; Froggy et
        /// les modèles aux autres matériaux (B, Kawaii) gardent les leurs.
        /// </summary>
        private void Teinter()
        {
            FicheEspece fiche = ContenuEspeces.De(espece);
            foreach (var r in instance.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
                Material[] mats = r.sharedMaterials;
                bool change = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    Material origine = origines.TryGetValue(mats[i], out Material o) && o != null ? o : mats[i];
                    Material voulu = origine;
                    if (CouleurVoulue(origine.name, fiche, out Color couleur))
                    {
                        if (!teintes.TryGetValue((origine, espece), out voulu) || voulu == null)
                        {
                            voulu = new Material(origine) { name = origine.name + " (" + espece + ")" };
                            if (voulu.HasProperty(CouleurDeBase)) voulu.SetColor(CouleurDeBase, couleur);
                            else if (voulu.HasProperty("_Color")) voulu.SetColor("_Color", couleur);
                            teintes[(origine, espece)] = voulu;
                            origines[voulu] = origine;
                        }
                    }
                    if (voulu == mats[i]) continue;
                    mats[i] = voulu;
                    change = true;
                }
                if (change) r.sharedMaterials = mats;
            }
        }

        /// <summary>
        /// La couleur que prend un matériau de Froggy P pour cette espèce : peau, ventre et joues (repérés par leur nom) ;
        /// faux pour les autres (yeux, contour) et pour une espèce qui garde les couleurs de Froggy.
        /// </summary>
        public static bool CouleurVoulue(string nomMateriau, FicheEspece fiche, out Color couleur)
        {
            couleur = default;
            if (!fiche.Teinte || string.IsNullOrEmpty(nomMateriau)) return false;
            if (nomMateriau.StartsWith("Froggy_Peau")) couleur = fiche.Peau;
            else if (nomMateriau.StartsWith("Froggy_Ventre")) couleur = fiche.Ventre;
            else if (nomMateriau.StartsWith("Froggy_Joue")) couleur = fiche.Joues;
            else return false;
            return true;
        }

        private static Bounds Bornes(GameObject racine)
        {
            var rendus = racine.GetComponentsInChildren<Renderer>();
            if (rendus.Length == 0)
                return new Bounds(racine.transform.position, Vector3.zero);
            Bounds b = rendus[0].bounds;
            foreach (var r in rendus)
                b.Encapsulate(r.bounds);
            return b;
        }

        private void OnGUI()
        {
            if (courant < 0 || !raccourcis)
                return;
            string texte = $"Modèle : {modeles[courant].nom}   ({precedent.GetBindingDisplayString()} / {suivant.GetBindingDisplayString()} : changer, " +
                           $"{victoire.GetBindingDisplayString()} : victoire)";
            GUI.Label(new Rect(16, 16, 900, 30), texte, new GUIStyle(GUI.skin.label) { fontSize = 20 });
        }
    }
}
