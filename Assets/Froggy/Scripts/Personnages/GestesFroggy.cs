using System.Collections.Generic;
using Froggy.Deplacement;
using Froggy.Regles;
using UnityEngine;

namespace Froggy.Personnages
{
    /// <summary>
    /// Les gestes de partie d'une Froggy (P7-04, P7-08), par-dessus FroggyApparence qui l'anime d'après sa vitesse.
    /// GestesPartie le pose seul sur chaque Froggy (joueur, bots, Froggy en ligne) et lui dit ce qui arrive ; lui :
    /// - empile sur sa tête un cookie par cookie porté (5 au plus, ReglesGestes.PileMax), qui ballottent quand elle
    ///   accélère, et lève les bras pour les tenir (couche « haut du corps » du contrôleur, effacée dans l'eau et pendant
    ///   un geste). La pile s'appelle « Cookies portés » : le camouflage la laisse visible, comme un cookie porté ;
    /// - nage, plonge et sort de l'eau : NageFroggy chez qui la pilote, la zone d'eau sous son centre chez les autres ;
    /// - tient la pose du gel et celles de la fin de partie jusqu'à nouvel ordre ;
    /// - joue son geste d'attente (« Attente », le caractère de son espèce) après quelques secondes immobile, les bras
    ///   libres ; bouger le coupe (le contrôleur rend la main au déplacement). Un effet local, sans réseau ;
    /// - joue un geste plus tard (FaireDans : « touché » au contact de la main d'une torgnole, ReglesImpact) ;
    /// - fait tomber de sa tête le cookie qu'elle lâche (LacherDeLaTete, 11 décembre 2026) : il reste sur la pile
    ///   jusqu'au contact, puis s'envole du sommet de la pile jusqu'à son point de chute (CookieEnVol).
    /// Sans modèle animé (forme provisoire, ou un test), il retient seulement le dernier geste demandé.
    /// </summary>
    [DisallowMultipleComponent]
    public class GestesFroggy : MonoBehaviour
    {
        public const string NomPile = "Cookies portés";

        /// <summary>Diamètre d'un cookie porté, en fraction de la hauteur du modèle. PROVISOIRE.</summary>
        public const float TailleCookie = 0.34f;

        // ballottement de la pile : un ressort amorti par axe, poussé par l'accélération. PROVISOIRE, à juger en jeu.
        private const float FrequencePile = 2.2f, AmortiPile = 0.3f, GainPile = 1.4f, PenteMax = 14f;
        // pas d'intégration de ce ressort, au plus (comme Nenuphar) : calculé d'un bloc, un à-coup d'image de 0,2 s ou plus
        // l'emballait et la pile se retrouvait sur la tranche (12 décembre 2026)
        private const float PasRessort = 1f / 120f;
        private const float DureeApparition = 0.22f;
        private const float DoublonGeste = 0.2f;   // un même geste redemandé dans ce délai n'est pas relancé (coup + lâcher)

        /// <summary>Le préfabriqué du cookie (celui de PartieCookies) : GestesPartie le donne. Vide : un disque provisoire.</summary>
        public static GameObject ModeleDeCookie { get; set; }

        /// <summary>Le dernier geste demandé (un test le lit).</summary>
        public string DernierGeste { get; private set; }

        /// <summary>Gelé : seuls la fin du gel, un coup (la glace se brise) et la fin de partie le font bouger.</summary>
        public bool EstGele { get; private set; }

        /// <summary>Dans une pose de fin de partie, tenue jusqu'à la partie suivante.</summary>
        public bool EnPoseDeFin { get; private set; }

        /// <summary>Les cookies empilés sur la tête en ce moment (un test le lit).</summary>
        public int CookiesEmpiles => cookies.Count;

        /// <summary>Les cookies lâchés gardés sur la pile jusqu'à leur départ (un test le lit).</summary>
        public int CookiesRetenus => retenus;

        /// <summary>Les cookies partis de la tête depuis le début (un test le lit).</summary>
        public int CookiesEnvoles { get; private set; }

        public bool DansLEau { get; private set; }

        private FroggyApparence apparence;
        private PorteurCookies porteur;
        private NageFroggy nage;
        private Rigidbody corps;
        private Collider forme;
        private readonly Collider[] tampon = new Collider[8];
        private float tempsGeste = -10f;

        private Animator animateurConnu;
        private Transform tete;
        private Vector3 sommetTete;       // de l'os de la tête au sommet de la tête, dans le repère du lacet de Froggy, en m
        private float hauteurModele = 1f;
        private int couche = -1;          // la couche « haut du corps », -1 si le contrôleur n'en a pas
        private float poids;

        private Transform pile;
        private readonly List<(Transform cookie, float age)> cookies = new List<(Transform, float)>();
        private int graineDePosition;

        // le numéro du joueur s'il en a un (stable d'une partie à l'autre), sinon sa place au départ
        private int Graine => porteur != null && porteur.Joueur != 0 ? porteur.Joueur * 7919 : graineDePosition;
        private Vector3 vitessePrecedente, acceleration, pente, vitessePente;
        private Vector3 positionPrecedente;
        private bool plongeait;
        private float immobile;           // secondes au repos, pour le geste d'attente
        private int attentes;             // gestes d'attente déjà joués (le délai suivant en dépend)
        private Vector3 positionAttente;

        // le temps de ce composant (un test l'avance hors jeu), les gestes à jouer plus tard et les cookies à lâcher
        private float horloge;
        private readonly List<(float quand, string geste)> gestesPrevus = new List<(float, string)>();
        private readonly List<(float quand, Vector3 chute, float vol)> lachers = new List<(float, Vector3, float)>();
        private int retenus;

        private bool pret;

        private void Awake() => Preparer();

        // hors jeu (un test), Unity n'appelle pas Awake : chaque entrée publique s'en charge
        private void Preparer()
        {
            if (pret) return;
            pret = true;
            apparence = GetComponent<FroggyApparence>();
            porteur = GetComponent<PorteurCookies>();
            corps = GetComponent<Rigidbody>();
            forme = GetComponent<Collider>();
            // une graine stable par Froggy (pas d'identifiant d'instance : il change d'une partie à l'autre)
            Vector3 p = transform.position;
            graineDePosition = Mathf.RoundToInt(p.x * 73f) ^ Mathf.RoundToInt(p.z * 151f);
            positionPrecedente = positionAttente = p;
        }

        /// <summary>Joue un geste du modèle (l'état du même nom). Rend faux s'il est ignoré (gelé, ou doublon).</summary>
        public bool Faire(string geste)
        {
            Preparer();
            if (string.IsNullOrEmpty(geste)) return false;
            if (EstGele && geste != ReglesGestes.Touche && geste != ReglesGestes.Deplacement && geste != ReglesGestes.Gele)
                return false;
            if (EnPoseDeFin && geste != ReglesGestes.Deplacement && geste != ReglesGestes.Victoire && !ReglesGestes.EstTenue(geste))
                return false;
            if (geste == DernierGeste && Time.time - tempsGeste < DoublonGeste) return false;
            DernierGeste = geste;
            tempsGeste = Time.time;
            if (apparence != null) apparence.Jouer(geste);
            return true;
        }

        /// <summary>Joue un geste dans « delai » secondes (0 : tout de suite), par Faire.</summary>
        public void FaireDans(string geste, float delai)
        {
            Preparer();
            if (delai <= 0f) { Faire(geste); return; }
            gestesPrevus.Add((horloge + delai, geste));
        }

        /// <summary>Ce geste est-il prévu plus tard ?</summary>
        public bool Prevu(string geste)
        {
            foreach (var (_, g) in gestesPrevus) if (g == geste) return true;
            return false;
        }

        /// <summary>
        /// Elle vient de lâcher un cookie qui tombe en « chute » : il reste sur sa pile « avant » secondes (jusqu'au
        /// contact de la main qui la frappe), puis vole du sommet de la pile jusque-là en « vol » secondes. Rend faux
        /// sans vol (« vol » nul : le cookie apparaît au sol, comme avant).
        /// </summary>
        public bool LacherDeLaTete(Vector3 chute, float avant, float vol)
        {
            Preparer();
            if (vol <= 0f) return false;
            retenus++;
            lachers.Add((horloge + Mathf.Max(0f, avant), chute, vol));
            return true;
        }

        /// <summary>Le temps avance (un test l'appelle hors jeu) : les gestes prévus partent, les cookies retenus s'envolent.</summary>
        public void Avancer(float dt)
        {
            Preparer();
            horloge += dt;
            for (int i = 0; i < gestesPrevus.Count; i++)
            {
                if (gestesPrevus[i].quand > horloge) continue;
                string geste = gestesPrevus[i].geste;
                gestesPrevus.RemoveAt(i--);
                Faire(geste);
            }
            for (int i = 0; i < lachers.Count; i++)
            {
                if (lachers[i].quand > horloge) continue;
                var (_, chute, vol) = lachers[i];
                lachers.RemoveAt(i--);
                retenus = Mathf.Max(0, retenus - 1);
                Envoler(chute, vol);
            }
        }

        // le cookie du haut de la pile part (la pile le retire ensuite, dans Empiler) ; sans pile, du haut de la tête
        private void Envoler(Vector3 chute, float vol)
        {
            var gabaritCookie = Gabarit(ModeleDeCookie, out float epaisseur);
            Transform haut = cookies.Count > 0 ? cookies[cookies.Count - 1].cookie : null;
            Vector3 depart;
            Quaternion orientation;
            float taille;
            if (haut != null)
            {
                depart = haut.position;
                orientation = haut.rotation;
                taille = haut.lossyScale.x;
            }
            else
            {
                Transform modele = animateurConnu != null ? animateurConnu.transform : transform;
                depart = tete != null ? tete.position + Lacet(modele) * sommetTete : modele.position + Vector3.up * hauteurModele;
                orientation = Lacet(modele);
                taille = Diametre;
            }
            CookieEnVol.Lancer(gabaritCookie, epaisseur, depart, orientation, taille, chute, DiametreAuSol, vol,
                ReglesImpact.ToursCookie);
            CookiesEnvoles++;
        }

        /// <summary>
        /// Pour une mécanique qui ne connaît pas ce composant : SendMessage("FaireGeste", "Repousse") sur la Froggy (le
        /// dash). Passe par Faire, donc respecte le gel et les poses de fin.
        /// </summary>
        public void FaireGeste(string geste) => Faire(geste);

        /// <summary>Le gel éclair l'a touchée : le sursaut, puis la pose tenue.</summary>
        public void Geler()
        {
            Faire(ReglesGestes.Gele);
            EstGele = true;
        }

        /// <summary>La glace fond ou se brise : retour au déplacement, sauf si un coup a déjà lancé « touché ».</summary>
        public void Liberer()
        {
            if (!EstGele) return;
            EstGele = false;
            // une torgnole a brisé la glace : la pose tient jusqu'au contact de la main, qui lance « touché »
            if (DernierGeste == ReglesGestes.Gele && !Prevu(ReglesGestes.Touche)) Faire(ReglesGestes.Deplacement);
        }

        /// <summary>La fin de partie : victoire ou défaite, tenue jusqu'à la partie suivante.</summary>
        public void PoseDeFin(string geste)
        {
            if (string.IsNullOrEmpty(geste)) return;
            EstGele = false;
            EnPoseDeFin = false;
            Faire(geste);
            EnPoseDeFin = true;
        }

        /// <summary>Une partie recommence : sortie des poses tenues.</summary>
        public void Reprendre()
        {
            bool tenue = EnPoseDeFin || EstGele;
            EnPoseDeFin = false;
            EstGele = false;
            if (tenue) Faire(ReglesGestes.Deplacement);
        }

        private void Update()
        {
            Avancer(Time.deltaTime);
            Connaitre();
            SuivreLEau();
            Porter(Time.deltaTime);
            Attendre(Time.deltaTime);
        }

        // la vitesse se lit au déplacement de la Froggy (son corps suit le réseau chez les autres joueurs)
        private void Attendre(float dt)
        {
            if (apparence == null || dt <= 0f) return;
            Vector3 p = transform.position, d = p - positionAttente;
            positionAttente = p;
            d.y = 0f;
            if (!ReglesGestes.AuRepos(apparence.Etat, d.magnitude / dt, DansLEau, EstGele, EnPoseDeFin, cookies.Count))
            {
                immobile = 0f;
                return;
            }
            immobile += dt;
            if (immobile < ReglesGestes.DelaiAttente(Graine, attentes)) return;
            immobile = 0f;
            attentes++;
            foreach (string g in apparence.Gestes)
                if (g == ReglesGestes.Attente) { Faire(g); return; }
        }

        private void LateUpdate() => Empiler(Time.deltaTime);

        // le modèle a changé (choix du modèle, espèce) : on retrouve sa tête, sa taille et sa couche « haut du corps »
        private void Connaitre()
        {
            Animator a = apparence != null ? apparence.Animateur : null;
            if (a == animateurConnu) return;
            animateurConnu = a;
            tete = a != null && a.isHuman ? a.GetBoneTransform(HumanBodyBones.Head) : null;
            couche = a != null && a.runtimeAnimatorController != null ? a.GetLayerIndex(ReglesGestes.CoucheHautDuCorps) : -1;
            poids = 0f;
            hauteurModele = 1f;
            sommetTete = Vector3.zero;
            if (a == null) return;
            Bounds b = Bornes(a.transform);
            if (b.size.y > 0.05f) hauteurModele = b.size.y;
            if (tete == null) return;
            // la boîte des rendus dépasse la tête (P : 1,00 m pour un sommet à 0,92 m), et la grosse tête dépasse de 14 cm
            // en avant de son os : on cuit la pose une fois pour trouver le vrai sommet
            if (SommetDe(a.transform, pile, out Vector3 sommet, out float hauteur))
            {
                sommetTete = Quaternion.Inverse(Lacet(a.transform)) * (sommet - tete.position);
                hauteurModele = hauteur;
            }
            else sommetTete = new Vector3(0f, Mathf.Max(0f, b.max.y - 0.08f * b.size.y - tete.position.y), 0f);
        }

        private static Quaternion Lacet(Transform t)
        {
            Vector3 avant = t.forward;
            avant.y = 0f;
            return avant.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(avant) : Quaternion.identity;
        }

        /// <summary>
        /// Le sommet de la tête dans la pose du moment (le centre des sommets du haut, sur 5 % de la hauteur) et la vraie
        /// hauteur du modèle, par une cuisson de chaque maillage animé. Faux si aucune cuisson ne rend de sommets
        /// (HYPOTHÈSE : BakeMesh marche aussi sur un maillage non lisible dans un build ; sinon, le repli sur la boîte).
        /// Cuisson avec l'échelle (useScale) : les FBX portent une échelle de 100 sur leur maillage, et une cuisson sans
        /// elle, relue par TransformPoint, posait la pile à 71 m (vu en jeu le 11 décembre 2026).
        /// </summary>
        public static bool SommetDe(Transform racine, Transform exclure, out Vector3 sommet, out float hauteur)
        {
            sommet = default;
            hauteur = 0f;
            var points = new List<Vector3>();
            var cuit = new Mesh();
            try
            {
                foreach (var smr in racine.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (smr.sharedMesh == null || (exclure != null && smr.transform.IsChildOf(exclure))) continue;
                    smr.BakeMesh(cuit, true);
                    var sommets = cuit.vertices;
                    foreach (var v in sommets) points.Add(smr.transform.TransformPoint(v));
                }
            }
            catch (System.Exception) { return false; }
            finally { Detruire(cuit); }
            if (points.Count == 0) return false;
            float haut = float.MinValue, bas = float.MaxValue;
            foreach (var p in points) { haut = Mathf.Max(haut, p.y); bas = Mathf.Min(bas, p.y); }
            hauteur = haut - bas;
            if (hauteur < 0.05f) return false;
            float bande = haut - 0.05f * hauteur;
            Vector3 somme = Vector3.zero;
            int n = 0;
            foreach (var p in points) if (p.y >= bande) { somme += p; n++; }
            sommet = new Vector3(somme.x / n, haut, somme.z / n);
            return true;
        }

        private float Diametre => TailleCookie * hauteurModele;

        // NageFroggy chez qui la pilote ; chez les autres (en ligne), la zone d'eau où est son centre
        private void SuivreLEau()
        {
            Vector3 centre = forme != null ? forme.bounds.center : transform.position;
            bool teleporte = (transform.position - positionPrecedente).sqrMagnitude > 9f;   // réapparition : 3 m d'un coup
            positionPrecedente = transform.position;

            bool dedans, plonge;
            if (apparence != null && apparence.VitesseExterne != null)
            {
                var zone = ZoneEau.Trouver(gameObject.scene.GetPhysicsScene(), centre, tampon);
                dedans = zone != null;
                plonge = dedans && centre.y < zone.Surface - 0.5f;   // PROVISOIRE : la profondeur d'une plongée
            }
            else
            {
                if (nage == null) nage = GetComponent<NageFroggy>();   // DeplacementWow l'ajoute dans son Awake
                dedans = nage != null && nage.DansLEau;
                plonge = dedans && nage.Plonge;
            }

            if (dedans != DansLEau)
            {
                DansLEau = dedans;
                if (apparence != null) apparence.DansLEau = dedans;
                if (dedans) Faire(ReglesGestes.Nage);
                else Faire(teleporte ? ReglesGestes.Deplacement : ReglesGestes.SortieEau);
            }
            if (dedans)
            {
                if (plonge && !plongeait) Faire(ReglesGestes.Plongeon);
                // un geste fini (plongeon, torgnole…) rend la main au déplacement : dans l'eau, c'est la nage
                else if (apparence != null && apparence.Etat == ReglesGestes.Deplacement) Faire(ReglesGestes.Nage);
            }
            plongeait = plonge;
        }

        // les bras levés pour tenir la pile, par-dessus la course
        private void Porter(float dt)
        {
            if (animateurConnu == null || couche < 0) return;
            bool enGeste = apparence != null && !ReglesGestes.EstDuDeplacement(apparence.Etat);
            float voulu = ReglesGestes.PoidsHautDuCorps(Portes > 0, DansLEau, enGeste);
            poids = Mathf.MoveTowards(poids, voulu, dt / 0.15f);
            animateurConnu.SetLayerWeight(couche, poids);
        }

        private int Portes => porteur != null ? porteur.Nombre : 0;

        /// <summary>La pile suit le nombre de cookies portés, la tête et l'élan de Froggy.</summary>
        public void Empiler(float dt)
        {
            Preparer();
            // un cookie lâché reste sur la pile jusqu'à son départ (LacherDeLaTete)
            int voulu = Mathf.Min(ReglesGestes.CookiesSurLaTete(Portes) + retenus, ReglesGestes.PileMax);
            if (voulu == 0 && cookies.Count == 0) return;
            if (pile == null)
            {
                pile = new GameObject(NomPile).transform;
                pile.SetParent(transform, false);
            }
            while (cookies.Count > voulu)
            {
                var dernier = cookies[cookies.Count - 1].cookie;
                if (dernier != null) Detruire(dernier.gameObject);
                cookies.RemoveAt(cookies.Count - 1);
            }
            while (cookies.Count < voulu) cookies.Add((NouveauCookie(cookies.Count), 0f));

            Placer(dt);
        }

        private Transform NouveauCookie(int index)
        {
            var c = Instantiate(Gabarit(ModeleDeCookie, out _), pile).transform;
            c.name = "Cookie " + (index + 1);
            var (x, z, lacet) = ReglesGestes.PlaceDansLaPile(Graine, index);
            c.localRotation = Quaternion.Euler(0f, lacet, 0f);
            c.localPosition = new Vector3(x, 0f, z);   // la hauteur se pose dans Placer
            c.gameObject.SetActive(true);
            return c;
        }

        private void Placer(float dt)
        {
            Transform modele = animateurConnu != null ? animateurConnu.transform : transform;
            Quaternion lacet = Lacet(modele);
            Vector3 base_ = tete != null
                ? tete.position + lacet * sommetTete
                : modele.position + Vector3.up * hauteurModele;

            // l'élan : la pile penche à l'opposé de l'accélération, puis ballotte (ressort amorti), et respire un peu
            Vector3 v = apparence != null && apparence.VitesseExterne != null ? apparence.VitesseExterne()
                : corps != null ? corps.linearVelocity : Vector3.zero;
            v.y = 0f;
            if (dt > 1e-5f)
            {
                Vector3 a = (v - vitessePrecedente) / dt;
                acceleration = Vector3.Lerp(acceleration, a, 1f - Mathf.Exp(-dt / 0.08f));
            }
            vitessePrecedente = v;
            Vector3 locale = Quaternion.Inverse(lacet) * acceleration;
            Vector3 cible = new Vector3(Mathf.Clamp(-locale.z * GainPile, -PenteMax, PenteMax), 0f,
                                        Mathf.Clamp(locale.x * GainPile, -PenteMax, PenteMax));
            float w = 2f * Mathf.PI * FrequencePile;
            int pas = Mathf.Max(1, Mathf.CeilToInt(dt / PasRessort));
            float h = dt / pas;
            for (int i = 0; i < pas; i++)
            {
                vitessePente += (w * w * (cible - pente) - 2f * AmortiPile * w * vitessePente) * h;
                pente += vitessePente * h;
            }
            float t = Time.time + ReglesGestes.Hasard(Graine, 0, 7) * 10f;
            float ampleur = 1f + 0.25f * (cookies.Count - 1);
            Vector3 souffle = new Vector3(0.8f * Mathf.Sin(t * 2.7f), 0f, 1.2f * Mathf.Sin(t * 3.3f + 1.3f)) * ampleur;
            Vector3 angles = pente + souffle;

            pile.SetPositionAndRotation(base_, lacet * Quaternion.Euler(angles.x, 0f, angles.z));
            Gabarit(ModeleDeCookie, out float epaisseur);
            float d = Diametre;
            for (int i = 0; i < cookies.Count; i++)
            {
                var (c, age) = cookies[i];
                if (c == null) continue;
                age += dt;
                cookies[i] = (c, age);
                var (x, z, _) = ReglesGestes.PlaceDansLaPile(Graine, i);
                c.localPosition = new Vector3(x * d, i * epaisseur * d * 0.92f, z * d);
                c.localScale = Vector3.one * d * Apparition(age / DureeApparition);
            }
        }

        // un cookie qui arrive sur la pile gonfle un peu au-delà de sa taille, puis s'y pose (pas d'apparition sèche)
        private static float Apparition(float t)
        {
            if (t >= 1f) return 1f;
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float u = t - 1f;
            return Mathf.Lerp(0.5f, 1f, 1f + c3 * u * u * u + c1 * u * u);
        }

        private Bounds Bornes(Transform racine)
        {
            Bounds b = default;
            bool premier = true;
            foreach (var r in racine.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
                if (pile != null && r.transform.IsChildOf(pile)) continue;
                if (premier) { b = r.bounds; premier = false; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }

        // ── le gabarit des cookies portés : les seuls maillages du préfabriqué, à plat, 1 m de diamètre ──

        private static GameObject gabarit, sourceDuGabarit;
        private static float epaisseurGabarit = 0.1f;

        /// <summary>Le diamètre du cookie posé au sol (le préfabriqué à sa taille ; le disque provisoire fait 0,6 m), en m.</summary>
        public static float DiametreAuSol { get; private set; } = 0.6f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Oublier()
        {
            gabarit = null;
            sourceDuGabarit = null;
            ModeleDeCookie = null;
        }

        /// <summary>
        /// Une copie inerte du cookie (ni script, ni collision, ni animation), couchée à plat, posée sur son dessous et
        /// ramenée à 1 m de diamètre ; « epaisseur » est sa hauteur à cette taille. Faite une fois par préfabriqué.
        /// </summary>
        public static GameObject Gabarit(GameObject prefab, out float epaisseur)
        {
            if (gabarit != null && sourceDuGabarit == prefab)
            {
                epaisseur = epaisseurGabarit;
                return gabarit;
            }
            if (gabarit != null) Detruire(gabarit.transform.parent != null ? gabarit.transform.parent.gameObject : gabarit);

            var support = new GameObject("Gabarit des cookies portés") { hideFlags = HideFlags.HideAndDontSave };
            support.SetActive(false);   // rien ne s'éveille dessous
            if (Application.isPlaying) DontDestroyOnLoad(support);
            var racine = new GameObject("Cookie porté");
            racine.transform.SetParent(support.transform, false);
            var tourne = new GameObject("Forme").transform;
            tourne.SetParent(racine.transform, false);

            var parts = new List<(Mesh mesh, Material[] mats, Matrix4x4 m)>();
            if (prefab != null)
            {
                var copie = Instantiate(prefab, support.transform);
                Matrix4x4 versRacine = copie.transform.worldToLocalMatrix;
                foreach (var mf in copie.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mr = mf.GetComponent<MeshRenderer>();
                    if (mf.sharedMesh == null || mr == null) continue;
                    parts.Add((mf.sharedMesh, mr.sharedMaterials, versRacine * mf.transform.localToWorldMatrix));
                }
                Detruire(copie);
            }
            if (parts.Count == 0)
            {
                // le disque provisoire de PartieCookies, sans sa collision
                var mesh = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
                var lit = Shader.Find("Universal Render Pipeline/Lit");
                var mat = new Material(lit != null ? lit : Shader.Find("Standard")) { name = "Cookie porté (provisoire)" };
                mat.color = new Color(.86f, .58f, .28f);
                parts.Add((mesh, new[] { mat }, Matrix4x4.Scale(new Vector3(1f, 0.06f, 1f))));
            }

            // couché à plat : l'axe le plus fin de la pâte (la plus grosse pièce) passe à la verticale, sa face du dessus en
            // haut. Le cookie du jeu est penché de 66° dans son préfabriqué : un quart de tour ne suffirait pas.
            int pate = 0;
            for (int i = 1; i < parts.Count; i++)
                if (Volume(parts[i]) > Volume(parts[pate])) pate = i;
            Vector3 e = parts[pate].mesh.bounds.extents;
            Vector3 fin = e.x <= e.y && e.x <= e.z ? Vector3.right : e.y <= e.z ? Vector3.up : Vector3.forward;
            Vector3 normale = parts[pate].m.MultiplyVector(fin).normalized;
            if (normale.y < 0f) normale = -normale;
            Quaternion couche = Quaternion.FromToRotation(normale, Vector3.up);

            // la boîte de tous les maillages une fois couchés, pour le poser sur son dessous et le ramener à 1 m
            Bounds bc = default;
            bool premier = true;
            foreach (var (mesh, _, m) in parts)
                foreach (var coin in Coins(mesh.bounds))
                {
                    Vector3 p = couche * m.MultiplyPoint3x4(coin);
                    if (premier) { bc = new Bounds(p, Vector3.zero); premier = false; }
                    else bc.Encapsulate(p);
                }
            float diametre = Mathf.Max(bc.size.x, bc.size.z, 1e-4f);
            float k = 1f / diametre;
            DiametreAuSol = prefab != null ? diametre * Mathf.Abs(prefab.transform.localScale.x) : 0.6f;
            tourne.localRotation = couche;
            tourne.localScale = Vector3.one * k;
            tourne.localPosition = -k * bc.center + Vector3.up * (k * bc.extents.y);
            for (int i = 0; i < parts.Count; i++)
            {
                var (mesh, mats, m) = parts[i];
                var go = new GameObject("Cookie " + mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(tourne, false);
                go.transform.localPosition = m.GetColumn(3);
                go.transform.localRotation = m.rotation;
                go.transform.localScale = m.lossyScale;
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                go.GetComponent<MeshRenderer>().sharedMaterials = mats;
            }

            gabarit = racine;
            sourceDuGabarit = prefab;
            epaisseurGabarit = epaisseur = Mathf.Max(k * bc.size.y, 0.02f);
            return gabarit;
        }

        private static float Volume((Mesh mesh, Material[] mats, Matrix4x4 m) part)
        {
            Vector3 t = part.mesh.bounds.size;
            Vector3 s = part.m.lossyScale;
            return Mathf.Abs(t.x * s.x * t.y * s.y * t.z * s.z);
        }

        private static IEnumerable<Vector3> Coins(Bounds b)
        {
            for (int i = 0; i < 8; i++)
                yield return b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
        }

        private static void Detruire(Object o)
        {
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }
    }
}
