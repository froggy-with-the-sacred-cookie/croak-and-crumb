using Froggy.Bots;

namespace Froggy.Equilibrage
{
    /// <summary>Ce que vaut le cookie sacré à la fin de la partie.</summary>
    public enum RegleSacre
    {
        /// <summary>Règle V1 (Notion) : celui qui le porte à la fin gagne, quel que soit son score.</summary>
        GagneDOffice,
        /// <summary>Il vaut « valeurSacre » cookies pour celui qui le porte à la fin.</summary>
        Bonus,
        /// <summary>Pas de gobelin : on ne compte que les cookies.</summary>
        Aucun,
    }

    /// <summary>
    /// Tous les chiffres d'une partie simulée, en un seul endroit. Les valeurs par défaut sont celles du jeu au
    /// 8 décembre 2026 (les fiches de réglages des postes) ; une variante n'en change que quelques-uns. Certains leviers
    /// n'existent pas encore dans le jeu (cookie sacré qui vaut des points, cookie qui tombe vers le frappeur, nage dans
    /// les mares) : la simulation les essaie avant qu'on les code.
    /// </summary>
    public class VarianteEquilibrage
    {
        public string nom = "Jeu actuel";

        // la partie
        public int joueurs = 4;
        /// <summary>2v2 (MODES-MATCHMAKING) : 4 joueurs, 1 et 2 contre 3 et 4 ; pas de coup entre alliés, les cookies
        /// d'une équipe s'additionnent. Impose 4 joueurs.</summary>
        public bool deuxContreDeux = false;
        public float decompte = 3f, duree = 180f;

        // les cookies (ReglagesCookies)
        public int cookiesEnJeu = 6;
        public float delaiCookie = 8f, ecartJoueurs = 10f, rayonRamassage = 1.2f;
        public float distanceLacher = 1.5f, delaiRepriseLacheur = 1f;
        /// <summary>Part de vitesse perdue par cookie porté (0,06 : −6 % par cookie, qui se multiplient).</summary>
        public float ralentissementParCookie = 0f;
        /// <summary>Plafond du ralentissement : on ne descend jamais sous cette part de la vitesse.</summary>
        public float vitesseMinPorteur = 0.6f;
        /// <summary>Seuls les repères de cookie à moins de ce rayon du centre servent (0 : tous).</summary>
        public float rayonCookies = 0f;

        // le déplacement
        public float vitesse = 6f;
        /// <summary>Vitesse dans l'eau (0,6 : la nage de NageFroggy). 1 : les mares de l'arène, sans zone de nage, ne ralentissent pas.</summary>
        public float facteurEau = 1f;
        public bool dash = true;
        public float dashDistance = 4f, dashDuree = 0.2f, dashRecharge = 3f, rayonChoc = 1.1f, reculDash = 9f, dureeAssomme = 1.5f;
        /// <summary>La pile pèse sur le dash (11 décembre 2026) : recharge allongée de cette part par cookie porté
        /// (ReglesDash.FacteurPile), au plus « dashRechargeMax » fois. 0 : comme avant. Le jeu : 0,2 (ReglagesDash).</summary>
        public float dashRechargeParCookie = 0.2f, dashRechargeMax = 2f;
        /// <summary>L'élan (11 décembre 2026, ReglesElan) : jusqu'à « elanBonus » de course en courant sans s'arrêter.</summary>
        public bool elan = true;   // le jeu (ReglagesElan)
        public float elanBonus = 0.15f, elanMontee = 2f, elanSeuil = 0.8f, elanChute = 0.2f;
        /// <summary>L'aspiration (première idée de Florent, pour comparer) : derrière une rivale à moins de
        /// « aspirationDistance » m dans un cône de « aspirationDemiAngle »°, on va « aspirationBonus » plus vite qu'elle
        /// après « aspirationCharge » s.</summary>
        public bool aspiration = false;
        public float aspirationBonus = 0.15f, aspirationDistance = 6f, aspirationDemiAngle = 30f, aspirationCharge = 1f;

        // la torgnole (ReglagesTorgnole)
        public float torgnoleRecharge = 5f, torgnolePortee = 1.6f, torgnoleDemiAngle = 60f, reculTorgnole = 4f;
        /// <summary>Raté de près (11 décembre 2026, ReglesTorgnole) : un coup qui ne touche personne avec une rivale à moins de
        /// « torgnoleDistanceRate » m ne recharge que « torgnoleRechargeRate » s. Distance 0 : comme avant.</summary>
        public float torgnoleRechargeRate = 2f, torgnoleDistanceRate = 3f;   // le jeu (ReglagesTorgnole)
        /// <summary>Cookies lâchés par coup.</summary>
        public int lacherParCoup = 1;
        /// <summary>Le cookie lâché tombe vers le frappeur (sa récompense) au lieu de derrière la victime.</summary>
        public bool lacherVersFrappeur = false;

        // les objets (ReglagesObjets, fiches)
        public bool objets = true;
        public int boitesEnJeu = 5;
        public float delaiBoite = 10f, rechargeObjet = 2f;
        public float poidsGel = 1f, poidsCroassement = 1f, poidsCamouflage = 1f;
        /// <summary>Boîtes mystère, objet tiré au ramassage (le jeu, 9 décembre 2026). Faux : objets visibles, tirés quand la
        /// place se garnit (les rapports du 8 décembre ont été faits ainsi).</summary>
        public bool boitesMystere = true;
        /// <summary>Coup de pouce aux derniers (à essayer) : le tirage d'une boîte mystère passe des poids « en tête » aux
        /// poids « dernier » selon le retard en cookies de celui qui la prend. Ceux des fiches par défaut.</summary>
        public bool coupDePouce = false;
        public float gelEnTete = 0.5f, gelDernier = 2f, croassementEnTete = 1f, croassementDernier = 1.5f,
            camouflageEnTete = 2f, camouflageDernier = 0.5f;
        public float gelDuree = 5f, gelVitesse = 16f, gelPortee = 15f, gelRayon = 0.3f;
        public float croassementElan = 0.6f, croassementRayon = 4f, croassementPoussee = 9f;
        public float camouflageDuree = 6f;
        /// <summary>Les bots ne voient pas un camouflé à plus de 3 m. Faux : ils voient tout, comme dans le jeu (CerveauBot).</summary>
        public bool camouflageTrompeLesBots = false;

        // la météo (ReglagesMeteo_Jardin)
        public bool meteo = true;
        public float meteoPauseMin = 30f, meteoPauseMax = 50f, meteoAnnonce = 5f;
        public float pluieVitesse = 1.2f, pluieDuree = 20f, neigeVitesse = 0.8f, neigeDuree = 20f;
        /// <summary>L'événement Verglas (12 décembre 2026) : plaques tirées par ReglesVerglas, adhérence dessus, accélération au
        /// sol de Froggy. L'orage a les règles de la pluie. 0 plaque : le même tirage, sans glisser.</summary>
        public int verglasPlaques = 10;
        public float verglasAdherence = 0.06f, verglasRayonMin = 2.5f, verglasRayonMax = 4.2f, accelerationAuSol = 60f;

        // le cookie sacré (ReglagesCookieSacre)
        public RegleSacre sacre = RegleSacre.GagneDOffice;
        public int valeurSacre = 5;
        public float sacreMoment = 60f, sacreRayonCapture = 1f, sacreRayonRamassage = 1.2f, sacreDelaiReprise = 1.5f,
            sacreDistanceLacher = 2f, gobelinVitesse = 5f, gobelinPeur = 9f, gobelinRayonArene = 14f;
        /// <summary>Le porteur du cookie sacré va moins vite (1 : pas de malus).</summary>
        public float facteurPorteurSacre = 1f;

        // les bots : un « fort » peut prendre une place pour mesurer si l'adresse compte
        /// <summary>Joueur joué par un bot plus adroit (réagit en 0,2 s, ne rate jamais), 0 : aucun.</summary>
        public int joueurFort = 0;

        /// <summary>Le bot « adroit » : il réagit en 0,2 s au lieu de 0,3 et ne frappe jamais de trop loin.</summary>
        public static void RendreAdroit(ReglagesBot r)
        {
            r.tempsReaction = 0.2f;
            r.variationReaction = 0.05f;
            r.chanceRater = 0f;
        }

        public VarianteEquilibrage Copier(string nouveauNom)
        {
            var c = (VarianteEquilibrage)MemberwiseClone();
            c.nom = nouveauNom;
            return c;
        }
    }
}
