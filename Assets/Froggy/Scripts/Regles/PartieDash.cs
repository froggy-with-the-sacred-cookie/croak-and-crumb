using System.Collections.Generic;
using Froggy.Deplacement;
using Froggy.Personnages;
using Froggy.Socle;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Froggy.Regles
{
    /// <summary>
    /// Le dash dans le jeu (#134), à la place du sprint : Maj gauche ou R1 (l'action « Dash » de l'Input System, lue sur
    /// le joueur de cette machine). Il s'installe seul au lancement, comme le HUD : partout où il y a une Froggy (vitrine,
    /// scènes de test, partie complète), sans toucher à aucune scène.
    ///
    /// - Le geste est dans DeplacementWow.Dasher (au sol seulement, 4 m en 0,2 s) ; la recharge et l'assommement dans
    ///   ReglesDash ; les valeurs dans ReglagesDash (Resources/ReglagesDash).
    /// - Une Froggy en dash bouscule celle qu'elle percute (recul, son dash s'arrête) ; deux Froggy en dash qui se
    ///   touchent sont assommées toutes les deux (ni course, ni saut, ni torgnole, ni objet : Modificateurs). Une Froggy
    ///   intouchable (tombée, tout juste réapparue) ne subit rien.
    /// - Un bot dashe par Dasher(froggy), comme il frappe par PartieTorgnoles.Frapper.
    /// - En ligne (DashReseau, 11 décembre 2026) : chacun lance le dash de sa propre Froggy (sa position part avec
    ///   elle) et l'annonce (Parti) ; <b>seul l'hôte décide du choc</b>. Il apprend le dash des autres par DashExterne,
    ///   cherche les chocs avec les positions qu'il voit, et envoie chaque choc décidé (Choc) ; chacun l'applique chez lui
    ///   (Appliquer) : le recul ne bouge que la Froggy de cette machine. Chez un autre joueur, Miroir : rien ne se décide.
    /// </summary>
    public class PartieDash : MonoBehaviour
    {
        private const float Recherche = 0.5f;

        /// <summary>
        /// Chez l'hôte, le dash d'une Froggy pilotée ailleurs compte un peu plus longtemps que le geste (s) : ses positions
        /// arrivent en retard sur l'annonce (lissage du NetworkTransform). PROVISOIRE, à juger à deux fenêtres.
        /// </summary>
        public const float MargeDashExterne = 0.15f;

        // le dash d'une Froggy pilotée par une autre machine, tel que l'hôte le connaît
        private struct DashAilleurs
        {
            public Vector3 Direction;
            public float Reste;
        }

        private readonly Dictionary<DeplacementWow, DashAilleurs> externes = new Dictionary<DeplacementWow, DashAilleurs>();
        private readonly List<DeplacementWow> finis = new List<DeplacementWow>();

        /// <summary>En ligne, chez un joueur qui n'est pas l'hôte : aucun choc ne se décide ici (DashReseau).</summary>
        public bool Miroir { get; set; }

        /// <summary>Une Froggy vient de dasher sur cette machine (joueur local ou bot), et dans quelle direction.</summary>
        public event System.Action<DeplacementWow, Vector3> Parti;

        /// <summary>Un choc vient d'être décidé ici : son genre, la Froggy en dash, celle qu'elle percute, le sens.</summary>
        public event System.Action<ChocDash, DeplacementWow, DeplacementWow, Vector3> Choc;

        /// <summary>Le dash de cette partie (celui qui s'est installé au lancement).</summary>
        public static PartieDash Actuel { get; private set; }

        private ReglagesDash reglages;
        private PartieCookies cookies;
        private readonly List<DeplacementWow> froggys = new List<DeplacementWow>();
        private readonly Dictionary<DeplacementWow, int> ids = new Dictionary<DeplacementWow, int>();
        private readonly Dictionary<DeplacementWow, Transform> etoiles = new Dictionary<DeplacementWow, Transform>();
        private readonly List<DeplacementWow> aRelever = new List<DeplacementWow>();
        private int prochainId = 1000;
        private bool listeFixe;
        private float prochaineRecherche;
        private static Material matiereEtoile;

        public ReglesDash Regles { get; private set; }
        public ReglagesDash Reglages => reglages;

        /// <summary>L'action « Dash » du joueur de cette machine (le HUD y lit la touche), ou null.</summary>
        public InputAction ActionDash { get; private set; }

        /// <summary>Nombre de bousculades et d'assommements depuis le lancement (tests, réglages).</summary>
        public int Bousculades { get; private set; }
        public int Assommements { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reinitialiser()
        {
            Actuel = null;
            matiereEtoile = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Installer()
        {
            if (Actuel != null) return;
            var objet = new GameObject("Dash");
            DontDestroyOnLoad(objet);
            objet.AddComponent<PartieDash>();
        }

        private void Awake()
        {
            if (Actuel == null) Actuel = this;
            Preparer();
            EvenementsPartie.Emis += QuandEvenement;
        }

        private void OnDestroy()
        {
            EvenementsPartie.Emis -= QuandEvenement;
            foreach (var f in new List<DeplacementWow>(etoiles.Keys)) Relever(f);
            if (Actuel == this) Actuel = null;
        }

        private void Preparer()
        {
            if (Regles != null) return;
            if (reglages == null) reglages = Resources.Load<ReglagesDash>("ReglagesDash");
            if (reglages == null) reglages = ScriptableObject.CreateInstance<ReglagesDash>();
            Regles = new ReglesDash(reglages.recharge, reglages.dureeAssomme);
        }

        /// <summary>Pour un test : des réglages à soi et une liste de Froggy fixe (pas de recherche dans les scènes).</summary>
        public void Regler(ReglagesDash r, IEnumerable<DeplacementWow> liste)
        {
            reglages = r;
            Regles = null;
            Preparer();
            froggys.Clear();
            froggys.AddRange(liste);
            listeFixe = true;
        }

        // une partie qui (re)commence : tout le monde debout, dash prêt
        private void QuandEvenement(EvenementPartie e)
        {
            if (e.Type != TypeEvenement.PartieCommencee) return;
            Regles?.Vider();
            externes.Clear();
            foreach (var f in new List<DeplacementWow>(etoiles.Keys)) Relever(f);
        }

        private void Update()
        {
            if (!listeFixe && Time.unscaledTime >= prochaineRecherche)
            {
                prochaineRecherche = Time.unscaledTime + Recherche;
                froggys.Clear();
                froggys.AddRange(FindObjectsByType<DeplacementWow>(FindObjectsInactive.Exclude));
                if (cookies == null) cookies = FindAnyObjectByType<PartieCookies>();
            }

            DeplacementWow local = JoueurLocal();
            ActionDash = local != null ? local.GetComponent<PlayerInput>().actions.FindAction("Dash") : null;
            if (ActionDash != null && ActionDash.WasPressedThisFrame()) Dasher(local);

            // les étoiles tournent au-dessus des assommés
            foreach (var kv in etoiles)
                if (kv.Value != null) kv.Value.Rotate(0f, 360f * Time.deltaTime, 0f, Space.World);
        }

        private void FixedUpdate() => Pas(Time.fixedDeltaTime);

        /// <summary>La Froggy du joueur de cette machine : un PlayerInput allumé (les bots en gardent un, éteint).</summary>
        public DeplacementWow JoueurLocal()
        {
            foreach (var f in froggys)
            {
                if (f == null || !f.isActiveAndEnabled) continue;
                var entree = f.GetComponent<PlayerInput>();
                if (entree != null && entree.enabled && entree.actions != null) return f;
            }
            return null;
        }

        /// <summary>Le numéro d'une Froggy pour les règles : son numéro de joueur, sinon un numéro à elle.</summary>
        public int Cle(DeplacementWow froggy)
        {
            var porteur = froggy.GetComponent<PorteurCookies>();
            if (porteur != null && porteur.Joueur > 0) return porteur.Joueur;
            if (!ids.TryGetValue(froggy, out int id)) ids[froggy] = id = prochainId++;
            return id;
        }

        /// <summary>Le temps avant le prochain dash de cette Froggy ; 0 : prêt.</summary>
        public float Reste(DeplacementWow froggy)
        {
            Preparer();
            return froggy != null ? Regles.Reste(Cle(froggy)) : 0f;
        }

        /// <summary>Vrai si cette Froggy peut dasher maintenant (recharge finie, debout, au sol, partie en cours).</summary>
        public bool Pret(DeplacementWow froggy)
        {
            Preparer();
            return froggy != null && froggy.AuSol && !froggy.EnDash && Regles.Pret(Cle(froggy)) && !EnPause() && !Entravee(froggy);
        }

        private bool EnPause() => cookies != null && cookies.EnPause;   // compte à rebours, fin de partie

        private static bool Entravee(DeplacementWow froggy)
        {
            var m = froggy.GetComponent<Modificateurs>();
            return m != null && m.Entrave;
        }

        /// <summary>
        /// « froggy » dashe vers où elle va (devant elle sans direction). Faux si rien ne part : recharge, assommée ou
        /// gelée, en l'air, dans l'eau, partie arrêtée. C'est ce qu'un bot ou, plus tard, l'hôte appelle.
        /// </summary>
        public bool Dasher(DeplacementWow froggy)
        {
            Preparer();
            if (froggy == null || !froggy.isActiveAndEnabled || EnPause() || Entravee(froggy)) return false;
            int cle = Cle(froggy);
            if (!Regles.Dasher(cle, FacteurRecharge(froggy))) return false;
            if (!froggy.Dasher(froggy.DirectionVoulue, reglages.distance, reglages.duree))
            {
                Regles.Rendre(cle);   // refusé par le contrôleur (en l'air, dans l'eau) : la recharge n'a pas commencé
                return false;
            }
            froggy.SendMessage("Jouer", "Dash", SendMessageOptions.DontRequireReceiver);   // le geste du modèle, s'il en a un
            Vue(froggy)?.Partir(froggy.DirectionDash, reglages.duree, reglages.distance / Mathf.Max(0.01f, reglages.duree));
            Parti?.Invoke(froggy, froggy.DirectionDash);
            return true;
        }

        /// <summary>
        /// Chez l'hôte : « froggy », pilotée par une autre machine, vient de dasher vers « direction » (son propriétaire
        /// l'annonce). Elle compte comme en dash le temps du geste plus MargeDashExterne, pour les chocs. Joue son geste.
        /// </summary>
        public void DashExterne(DeplacementWow froggy, Vector3 direction)
        {
            Preparer();
            if (froggy == null) return;
            direction.y = 0f;
            if (direction.sqrMagnitude < 1e-4f) direction = froggy.transform.forward;
            direction.y = 0f;
            externes[froggy] = new DashAilleurs
            {
                Direction = direction.sqrMagnitude > 1e-6f ? direction.normalized : Vector3.forward,
                Reste = reglages.duree + MargeDashExterne,
            };
            MontrerDepart(froggy, direction);
        }

        /// <summary>
        /// Le dash d'une Froggy qui a dashé sur une autre machine, vers « direction » : elle ne fait que le montrer (son
        /// geste, et ses effets : VueDash).
        /// </summary>
        public void MontrerDepart(DeplacementWow froggy, Vector3 direction)
        {
            Preparer();
            if (froggy == null) return;
            froggy.SendMessage("Jouer", "Dash", SendMessageOptions.DontRequireReceiver);
            Vue(froggy)?.Partir(direction, reglages.duree, reglages.distance / Mathf.Max(0.01f, reglages.duree));
        }

        // ce qui se voit du dash (11 décembre 2026), posé sur la Froggy au premier dash
        private static VueDash Vue(DeplacementWow froggy)
        {
            if (froggy == null) return null;
            var vue = froggy.GetComponent<VueDash>();
            return vue != null ? vue : froggy.gameObject.AddComponent<VueDash>();
        }

        // le retour d'un coup (gel, éclair, étoile, secousse), le même que celui de la torgnole
        private static RetourCoup Retour(DeplacementWow froggy)
        {
            if (froggy == null) return null;
            var r = froggy.GetComponent<RetourCoup>();
            return r != null ? r : froggy.gameObject.AddComponent<RetourCoup>();
        }

        /// <summary>Vrai si cette Froggy dashe, ici ou (chez l'hôte) sur la machine qui la pilote.</summary>
        public bool EnDash(DeplacementWow froggy) => froggy != null && (froggy.EnDash || externes.ContainsKey(froggy));

        private Vector3 DirectionDe(DeplacementWow froggy) =>
            froggy.EnDash || !externes.TryGetValue(froggy, out var d) ? froggy.DirectionDash : d.Direction;

        private void Arreter(DeplacementWow froggy)
        {
            froggy.ArreterDash();
            externes.Remove(froggy);
        }

        /// <summary>
        /// La pile pèse sur le dash (11 décembre 2026) : le facteur de la recharge qui commence, selon les cookies portés
        /// (ReglesDash.FacteurPile). 1 sans cookie, avec rechargeParCookie à 0, ou en « course d'avant ».
        /// </summary>
        public float FacteurRecharge(DeplacementWow froggy)
        {
            Preparer();
            if (froggy == null || VersionCourse.Avant) return 1f;
            var porteur = froggy.GetComponent<PorteurCookies>();
            return ReglesDash.FacteurPile(porteur != null ? porteur.Nombre : 0, reglages.rechargeParCookie, reglages.rechargeMax);
        }

        /// <summary>Un pas, au pas physique (un test l'appelle hors jeu) : recharges, relevés, chocs.</summary>
        public void Pas(float dt)
        {
            Preparer();
            Regles.Pas(dt);

            aRelever.Clear();
            foreach (var f in etoiles.Keys)
                if (f == null || !Regles.Assomme(Cle(f))) aRelever.Add(f);
            foreach (var f in aRelever) Relever(f);

            // les dashs venus d'ailleurs s'écoulent
            finis.Clear();
            finis.AddRange(externes.Keys);
            foreach (var f in finis)
            {
                var d = externes[f];
                d.Reste -= dt;
                if (f == null || d.Reste <= 0f) externes.Remove(f);
                else externes[f] = d;
            }

            if (Miroir) return;   // en ligne, seul l'hôte décide des chocs

            for (int i = 0; i < froggys.Count; i++)
            {
                var a = froggys[i];
                if (a == null || !EnDash(a)) continue;
                Vector3 direction = DirectionDe(a);
                for (int j = 0; j < froggys.Count; j++)
                {
                    var b = froggys[j];
                    // une Froggy pilotée par une autre machine a son contrôleur éteint : elle reste percutable
                    if (j == i || b == null || !b.gameObject.activeInHierarchy) continue;
                    if (PorteurCookies.Allies(a, b)) continue;   // 2v2 : on traverse un allié, une autre Froggy reste percutable
                    Vector3 entre = b.transform.position - a.transform.position;
                    entre.y = 0f;
                    if (entre.magnitude > reglages.rayonChoc) continue;
                    // devant elle : on ne percute pas ce qu'on laisse derrière soi
                    if (entre.sqrMagnitude > 1e-4f && Vector3.Dot(entre.normalized, direction) < 0.2f) continue;

                    var porteur = b.GetComponent<PorteurCookies>();
                    ChocDash choc = ReglesDash.Choc(EnDash(b), porteur != null && porteur.Intouchable);
                    if (choc == ChocDash.Rien) continue;
                    Appliquer(choc, a, b, direction);
                    Choc?.Invoke(choc, a, b, direction);
                    break;   // un choc par dash
                }
            }
        }

        /// <summary>
        /// Applique un choc décidé (ici, ou chez l'hôte qui l'envoie) : le dash de « a » s'arrête ; bousculée, « b » recule
        /// dans le sens « sens » (seulement si c'est cette machine qui la fait bouger) ; assommées, les deux.
        /// </summary>
        public void Appliquer(ChocDash choc, DeplacementWow a, DeplacementWow b, Vector3 sens)
        {
            Preparer();
            if (a == null || b == null || choc == ChocDash.Rien) return;
            if (choc == ChocDash.DoubleAssomme)
            {
                Arreter(a);
                Arreter(b);
                Assommer(a);
                Assommer(b);
                Assommements++;
            }
            else
            {
                Arreter(a);
                Bousculer(b, sens);
                Bousculades++;
            }
            if (VersionDash.Impact) Impact(choc, a, b, sens);
        }

        /// <summary>
        /// Ce qui se voit et se sent du choc (11 décembre 2026) : le retour de la torgnole, au poids de la bousculade
        /// (la cible encaisse, celle qui percute le sent un peu) ou de l'assommement (les deux encaissent, et les étoiles
        /// tournent au-dessus de leur tête tant qu'elles sont assommées). Les effets du dash s'arrêtent sur le choc.
        /// </summary>
        private void Impact(ChocDash choc, DeplacementWow a, DeplacementWow b, Vector3 sens)
        {
            Vue(a)?.Choc();
            if (choc == ChocDash.DoubleAssomme)
            {
                Vue(b)?.Choc();
                var poids = ReglesImpact.Assommement(reglages.dureeAssomme);
                Vector3 versA = a.transform.position - b.transform.position;
                Retour(a)?.Encaisser(0f, versA, null, poids);
                Retour(b)?.Encaisser(0f, -versA, null, poids);
            }
            else
            {
                Retour(b)?.Encaisser(0f, sens, null, ReglesImpact.Bousculade);
                Retour(a)?.Donner(0f, sens, ReglesImpact.Bousculade);
            }
        }

        // le recul dit « bousculé » (skill impact-feedback) ; un corps cinématique (une Froggy d'un autre joueur) ne bouge pas
        private void Bousculer(DeplacementWow cible, Vector3 sens)
        {
            cible.SendMessage("FaireGeste", "Repousse", SendMessageOptions.DontRequireReceiver);   // GestesFroggy, s'il est là
            var corps = cible.GetComponent<Rigidbody>();
            if (corps == null || corps.isKinematic || reglages.recul <= 0f) return;
            Vector3 v = corps.linearVelocity;
            corps.linearVelocity = new Vector3(sens.x * reglages.recul, Mathf.Max(v.y, 0f), sens.z * reglages.recul);
        }

        private void Assommer(DeplacementWow froggy)
        {
            Regles.Assommer(Cle(froggy));
            var m = froggy.GetComponent<Modificateurs>();
            if (m == null) m = froggy.gameObject.AddComponent<Modificateurs>();
            m.Poser(this, 0f, 0f);   // ni course ni saut
            m.Entraver(this);        // ni torgnole, ni objet, ni dash
            // les petites sphères d'avant, seulement sans l'impact du dash (ses étoiles qui tournent les remplacent)
            if (!etoiles.ContainsKey(froggy))
                etoiles[froggy] = reglages.visuelProvisoire && !VersionDash.Impact ? Etoiles(froggy) : null;
            // pas encore de geste « assommé » : le coup reçu en tient lieu (GestesFroggy, s'il est là)
            froggy.SendMessage("FaireGeste", "Touche", SendMessageOptions.DontRequireReceiver);
        }

        private void Relever(DeplacementWow froggy)
        {
            if (etoiles.TryGetValue(froggy, out var e) && e != null) Destroy(e.gameObject);
            etoiles.Remove(froggy);
            if (froggy == null) return;
            var m = froggy.GetComponent<Modificateurs>();
            if (m == null) return;
            m.Retirer(this);
            m.Desentraver(this);
        }

        /// <summary>PROVISOIRE : trois petites étoiles qui tournent au-dessus de la tête, en attendant l'animation (P7).</summary>
        private static Transform Etoiles(DeplacementWow froggy)
        {
            var centre = new GameObject("Assommée (provisoire)").transform;
            centre.SetParent(froggy.transform, false);
            centre.localPosition = Vector3.up * 1.4f;
            for (int i = 0; i < 3; i++)
            {
                var etoile = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                DestroyImmediate(etoile.GetComponent<Collider>());   // jamais un obstacle
                etoile.name = "Étoile";
                etoile.transform.SetParent(centre, false);
                float angle = i * 120f * Mathf.Deg2Rad;
                etoile.transform.localPosition = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.35f;
                etoile.transform.localScale = Vector3.one * 0.14f;
                if (matiereEtoile == null)
                {
                    var shader = Shader.Find("Sprites/Default");
                    if (shader != null) matiereEtoile = new Material(shader) { color = new Color(1f, 0.86f, 0.25f, 1f) };
                }
                if (matiereEtoile != null) etoile.GetComponent<Renderer>().sharedMaterial = matiereEtoile;
            }
            return centre;
        }
    }
}
