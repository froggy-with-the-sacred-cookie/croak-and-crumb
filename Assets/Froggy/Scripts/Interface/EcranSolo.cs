using Froggy.Regles;
using UnityEngine;
using UnityEngine.UI;

namespace Froggy.Interface
{
    /// <summary>
    /// « Solo » : le mode de la partie contre les bots, avant « Choisis ta grenouille » (Docs/Design/MODES-MATCHMAKING.md,
    /// étape 1). Dans le style de la maquette de Julien « Choisir une carte » : la carte du jardin (la seule de la V1),
    /// une pilule par mode (1v1, 2v2, 3 joueurs, 4 joueurs), ce que le mode veut dire en solo (« Toi et 1 bot contre
    /// 2 bots »), « Retour » et « Suivant ». Le mode choisi se lit à la couleur anis ET à une coche (skill accessibilite),
    /// dessinée en deux traits : la police du menu (Nunito) n'a pas le caractère « ✓ ».
    /// À la manette : le focus part sur le mode choisi, « Suivant » est en dessous. Textes : Modes (PROPOSITIONS).
    /// </summary>
    public sealed partial class EcranSolo : EcranMenu
    {
        /// <summary>
        /// Ce que fait « Suivant » une fois le mode posé (un test le remplace). Vide : ouvre « Choisis ta grenouille »,
        /// dont « Jouer » lance la partie (MenuPrincipal.LancerSolo).
        /// </summary>
        public static System.Action Lanceur;

        // le dernier mode joué en Solo, pour la session : Modes.Choisi, lui, est oublié au retour du menu
        private static ModeDeJeu? dernier;

        /// <summary>Le mode que « Jouer » lance : le dernier choisi en Solo, sinon 4 joueurs.</summary>
        public static ModeDeJeu Prefere => dernier ?? ModeDeJeu.QuatreJoueurs;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reinitialiser() => dernier = null;

        private readonly Button[] pilules = new Button[Modes.Tous.Length];
        private readonly RectTransform[] coches = new RectTransform[Modes.Tous.Length];
        private Text description;
        private Button retour, suivant;

        /// <summary>Le mode choisi sur l'écran : au départ, le dernier joué en Solo, sinon 4 joueurs.</summary>
        public ModeDeJeu Selection { get; private set; } = ModeDeJeu.QuatreJoueurs;

        public override Selectable PremierFocus => pilules[Index(Selection)];

        public override bool Retour()
        {
            Revenir();
            return true;
        }

        protected override void Construire()
        {
            Selection = dernier ?? ModeDeJeu.QuatreJoueurs;
            FabriqueMenu f = Fabrique;
            if (ThemePeau.Actif)
            {
                ConstruirePeau(f);
                return;
            }
            f.Titre("Solo", transform, new Vector2(0f, 440f));
            RectTransform panneau = FabriqueMenu.Panneau("Panneau", transform, new Vector2(0f, -55f),
                new Vector2(1500f, 830f), FabriqueMenu.Nuit, FabriqueMenu.Turquoise);

            ConstruireCarte(f, panneau, new Vector2(0f, 190f), new Vector2(560f, 330f));

            f.Texte("Mode de jeu", panneau, 30, FabriqueMenu.Brume, TextAnchor.MiddleCenter,
                new Vector2(0f, -22f), new Vector2(600f, 40f));
            const float largeur = 300f, ecart = 30f;
            float x0 = -(Modes.Tous.Length - 1) * (largeur + ecart) * 0.5f;
            for (int i = 0; i < Modes.Tous.Length; i++)
            {
                ModeDeJeu mode = Modes.Tous[i];
                pilules[i] = f.Pilule(Modes.Nom(mode), panneau, new Vector2(x0 + i * (largeur + ecart), -92f),
                    new Vector2(largeur, 90f), () => Choisir(mode));
                coches[i] = Coche(pilules[i].transform, new Vector2(-largeur * 0.5f + 46f, 0f), 40f, FabriqueMenu.Encre);
            }
            description = f.Texte("", panneau, 34, FabriqueMenu.Ivoire, TextAnchor.MiddleCenter,
                new Vector2(0f, -190f), new Vector2(1300f, 50f));

            retour = f.Pilule("Retour", panneau, new Vector2(-520f, -340f), new Vector2(300f, 80f), Revenir);
            suivant = f.Feuille("Suivant", panneau, true, new Vector2(500f, -340f), new Vector2(460f, 112f), Jouer);
            Rafraichir();
        }

        // la carte du jardin : sa peinture, son nom, et la coche de la maquette (la seule carte de la V1)
        private void ConstruireCarte(FabriqueMenu f, Transform parent, Vector2 position, Vector2 taille)
        {
            Image cadre = FabriqueMenu.Arrondi("Carte - " + EcranChargement.NomJardin, parent, true, FabriqueMenu.Ivoire, 1.5f);
            FabriqueMenu.Placer(cadre.rectTransform, position, taille);
            var peinture = new GameObject("Peinture", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            peinture.transform.SetParent(cadre.transform, false);
            peinture.sprite = Resources.Load<Sprite>(EcranChargement.CarteJardin);
            peinture.color = peinture.sprite != null ? Color.white : FabriqueMenu.Turquoise;
            peinture.preserveAspect = false;
            peinture.raycastTarget = false;
            FabriqueMenu.Placer(peinture.rectTransform, new Vector2(0f, 26f), new Vector2(taille.x - 16f, taille.y - 68f));
            f.Texte(EcranChargement.NomJardin, cadre.transform, 36, FabriqueMenu.Encre, TextAnchor.MiddleCenter,
                new Vector2(0f, -taille.y * 0.5f + 27f), new Vector2(taille.x - 20f, 50f));
            Image pastille = FabriqueMenu.Arrondi("Choisie", cadre.transform, true, FabriqueMenu.Anis, 0.2f);
            FabriqueMenu.Placer(pastille.rectTransform, new Vector2(taille.x * 0.5f - 34f, taille.y * 0.5f - 34f), new Vector2(56f, 56f));
            Coche(pastille.transform, Vector2.zero, 36f, FabriqueMenu.Encre);
        }

        /// <summary>Choisit ce mode (la pilule passe à l'anis, avec une coche, et la description suit).</summary>
        public void Choisir(ModeDeJeu mode)
        {
            Selection = mode;
            Rafraichir();
        }

        /// <summary>« Suivant » : le mode devient celui de la partie (Modes.Choisi), puis Lanceur.</summary>
        public void Jouer()
        {
            Modes.Choisi = Selection;
            dernier = Selection;
            if (Lanceur != null) Lanceur();
            else if (ThemePeau.Actif) MenuPrincipal.LancerSolo();   // la grenouille se choisit dans son onglet
            else Menu.Afficher(Ecran.Especes);
        }

        // retour à l'accueil sans jouer : rien n'est choisi (le salon en ligne ne doit pas lire un mode du Solo)
        private void Revenir()
        {
            Modes.Oublier();
            if (ThemePeau.Actif) dernier = Selection;   // l'accueil montre le mode, et son « Jouer » le lance
            Menu.Afficher(Ecran.Accueil);
        }

        private void Rafraichir()
        {
            if (fondsPeau != null) RafraichirPeau();
            else for (int i = 0; i < pilules.Length; i++)
            {
                Button b = pilules[i];
                if (b == null) continue;
                bool oui = Modes.Tous[i] == Selection;
                b.GetComponent<Image>().color = oui ? FabriqueMenu.Anis : FabriqueMenu.NuitProfonde;
                Text libelle = b.GetComponentInChildren<Text>(true);
                libelle.color = oui ? FabriqueMenu.Encre : FabriqueMenu.Ivoire;
                libelle.rectTransform.anchoredPosition = new Vector2(oui ? 20f : 0f, 0f);   // la place de la coche
                coches[i].gameObject.SetActive(oui);
            }
            if (description != null) description.text = Modes.DescriptionSolo(Selection);
            Relier();
        }

        // la manette : gauche et droite entre les modes, en dessous « Suivant » (et « Retour » à sa gauche)
        private void Relier()
        {
            if (suivant == null || retour == null) return;
            Button choisi = pilules[Index(Selection)];
            for (int i = 0; i < pilules.Length; i++)
            {
                var n = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = i > 0 ? pilules[i - 1] : null,
                    selectOnRight = i < pilules.Length - 1 ? pilules[i + 1] : null,
                    selectOnDown = suivant,
                };
                pilules[i].navigation = n;
            }
            suivant.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit, selectOnUp = choisi, selectOnLeft = retour,
            };
            retour.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit, selectOnUp = choisi, selectOnRight = suivant,
            };
        }

        // une coche en deux traits arrondis, dans un carré de « taille »
        private static RectTransform Coche(Transform parent, Vector2 position, float taille, Color couleur)
        {
            var coche = new GameObject("Coche", typeof(RectTransform)).GetComponent<RectTransform>();
            coche.SetParent(parent, false);
            FabriqueMenu.Placer(coche, position, new Vector2(taille, taille));
            float epaisseur = taille * 0.16f;
            Trait(coche, new Vector2(-0.35f, 0.02f), new Vector2(-0.08f, -0.26f), epaisseur, taille, couleur);
            Trait(coche, new Vector2(-0.08f, -0.26f), new Vector2(0.38f, 0.3f), epaisseur, taille, couleur);
            return coche;
        }

        private static void Trait(RectTransform parent, Vector2 de, Vector2 a, float epaisseur, float taille, Color couleur)
        {
            Image trait = FabriqueMenu.Arrondi("Trait", parent, true, couleur, 3f);
            Vector2 d = (a - de) * taille;
            FabriqueMenu.Placer(trait.rectTransform, (de + a) * 0.5f * taille, new Vector2(d.magnitude + epaisseur, epaisseur));
            trait.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }

        private static int Index(ModeDeJeu mode) => System.Array.IndexOf(Modes.Tous, mode);
    }
}
