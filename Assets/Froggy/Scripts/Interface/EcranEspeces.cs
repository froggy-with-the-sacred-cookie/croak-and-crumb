using Froggy.Especes;
using Froggy.Reseau;
using UnityEngine;
using UnityEngine.UI;

namespace Froggy.Interface
{
    /// <summary>
    /// « Choisis ta grenouille » : l'espèce du joueur, avant la partie (design : Docs/Design/RETENTION.md, section 4).
    /// En solo, « Solo » y mène et « Jouer » lance la partie ; dans un salon, la salle d'attente l'ouvre (« Changer
    /// d'espèce ») et chaque choix part tout de suite à l'hôte, « Valider » ramène à la salle. Une carte par espèce :
    /// portrait, nom, rôle (couleur de l'espèce doublée d'un mot, skill accessibilite), don, geste et défaut.
    /// Les capacités ne sont pas encore en jeu : l'écran le dit. Plusieurs joueurs peuvent prendre la même espèce
    /// (choix de Florent du 9 décembre 2026). Textes : ContenuEspeces.
    /// </summary>
    public sealed class EcranEspeces : EcranMenu
    {
        private sealed class Carte
        {
            public Espece Espece;
            public Button Bouton;
            public Image Fond;
            public Image Choisie;
            public Text TexteChoisie;
        }

        private static readonly Color FondCarte = FabriqueMenu.NuitProfonde;
        private static readonly Color FondCarteChoisie = new Color32(34, 86, 112, 250);

        private readonly Carte[] cartes = new Carte[ContenuEspeces.Nombre];
        private Button principal;
        private bool ouvertDansUnSalon;

        public override Selectable PremierFocus => cartes[(int)ChoixEspece.Locale].Bouton;

        /// <summary>Vrai quand le joueur est dans la salle d'attente d'un salon (sinon : le solo).</summary>
        private static bool DansUnSalon
        {
            get
            {
                Salon s = Salon.Local;
                return s != null && s.Connecte && s.Moi.HasValue;
            }
        }

        public override bool Retour()
        {
            Revenir();
            return true;
        }

        protected override void Construire()
        {
            FabriqueMenu f = Fabrique;
            f.Titre("Choisis ta grenouille", transform, new Vector2(0f, 440f));
            RectTransform panneau = FabriqueMenu.Panneau("Panneau", transform, new Vector2(0f, -55f),
                new Vector2(1680f, 830f), FabriqueMenu.Nuit, FabriqueMenu.Turquoise);

            FicheEspece[] fiches = ContenuEspeces.Toutes;
            const float largeur = 380f, ecart = 24f;
            float x0 = -(fiches.Length - 1) * (largeur + ecart) * 0.5f;
            for (int i = 0; i < fiches.Length; i++)
                cartes[i] = ConstruireCarte(f, panneau, fiches[i], new Vector2(x0 + i * (largeur + ecart), 55f),
                    new Vector2(largeur, 580f));

            f.Texte(ContenuEspeces.CapacitesAVenir, panneau, 26, FabriqueMenu.Brume, TextAnchor.MiddleCenter,
                new Vector2(0f, -268f), new Vector2(1500f, 40f));
            f.Pilule("Retour", panneau, new Vector2(-560f, -355f), new Vector2(300f, 80f), Revenir);
            principal = f.Feuille("Jouer", panneau, true, new Vector2(540f, -355f), new Vector2(460f, 112f), Valider);
        }

        private Carte ConstruireCarte(FabriqueMenu f, Transform parent, FicheEspece fiche, Vector2 position, Vector2 taille)
        {
            var c = new Carte { Espece = fiche.Espece };
            c.Fond = FabriqueMenu.Arrondi("Carte - " + fiche.Nom, parent, true, FondCarte, 1.5f);
            c.Fond.raycastTarget = true;
            FabriqueMenu.Placer(c.Fond.rectTransform, position, taille);
            Image bord = FabriqueMenu.Arrondi("Bord", c.Fond.transform, false, Color.white, 1.5f);
            FabriqueMenu.Etirer(bord.rectTransform);

            // le bord passe à l'anis au focus (souris ou manette), comme les pilules
            c.Bouton = c.Fond.gameObject.AddComponent<Button>();
            c.Bouton.targetGraphic = bord;
            c.Bouton.transition = Selectable.Transition.ColorTint;
            c.Bouton.colors = new ColorBlock
            {
                normalColor = new Color(1f, 1f, 1f, 0.3f),
                highlightedColor = FabriqueMenu.Anis,
                selectedColor = FabriqueMenu.Anis,
                pressedColor = FabriqueMenu.Turquoise,
                disabledColor = FabriqueMenu.Brume,
                colorMultiplier = 1f,
                fadeDuration = 0.1f
            };
            Espece espece = fiche.Espece;
            c.Bouton.onClick.AddListener(() => Choisir(espece));

            // portrait sur un disque à la couleur de l'espèce ; sans portrait, l'initiale
            Color teinte = fiche.Couleur;
            Image disque = FabriqueMenu.Arrondi("Disque", c.Fond.transform, true,
                new Color(teinte.r, teinte.g, teinte.b, 0.22f), 0.2f);
            FabriqueMenu.Placer(disque.rectTransform, new Vector2(0f, 150f), new Vector2(236f, 236f));
            var portrait = Resources.Load<Texture2D>(fiche.Portrait);
            if (portrait != null)
            {
                var image = new GameObject("Portrait", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                image.transform.SetParent(c.Fond.transform, false);
                image.texture = portrait;
                image.raycastTarget = false;
                FabriqueMenu.Placer(image.rectTransform, new Vector2(0f, 150f), new Vector2(256f, 256f));
            }
            else
            {
                f.Texte(fiche.Nom.Substring(0, 1), disque.transform, 140, FabriqueMenu.Ivoire, TextAnchor.MiddleCenter,
                    Vector2.zero, new Vector2(236f, 236f));
            }

            Text nom = f.Texte(fiche.Nom, c.Fond.transform, 38, FabriqueMenu.Ivoire, TextAnchor.MiddleCenter,
                new Vector2(0f, 2f), new Vector2(taille.x - 30f, 54f));
            nom.resizeTextForBestFit = true;
            nom.resizeTextMaxSize = 38;
            nom.resizeTextMinSize = 24;
            f.Puce(fiche.Role, c.Fond.transform, new Vector2(0f, -48f), new Vector2(210f, 42f), teinte,
                Luminance(teinte) > 0.45f ? FabriqueMenu.Encre : FabriqueMenu.Ivoire, 26);

            const string etiquette = "<color=#B8E854>{0}</color> : {1}";
            string texte = string.Format(etiquette, "Don", fiche.Don) + "\n"
                + string.Format(etiquette, "Geste", fiche.Geste) + "\n"
                + string.Format(etiquette, "Défaut", fiche.Defaut);
            Text details = f.Texte(texte, c.Fond.transform, 21, FabriqueMenu.Ivoire, TextAnchor.UpperLeft,
                new Vector2(0f, -185f), new Vector2(taille.x - 44f, 200f));
            details.supportRichText = true;
            details.lineSpacing = 1.05f;

            // la carte choisie : fond plus clair et étiquette « Choisie » en haut (pas seulement une couleur)
            c.TexteChoisie = f.Puce("Choisie", c.Fond.transform, new Vector2(0f, taille.y * 0.5f - 4f),
                new Vector2(150f, 40f), FabriqueMenu.Anis, FabriqueMenu.Encre, 24);
            c.Choisie = c.TexteChoisie.transform.parent.GetComponent<Image>();
            return c;
        }

        private void OnEnable()
        {
            ouvertDansUnSalon = DansUnSalon;
            ChoixEspece.Change += Rafraichir;
            Rafraichir();
        }

        private void OnDisable() => ChoixEspece.Change -= Rafraichir;

        private void Update()
        {
            // le salon s'est fermé pendant le choix (l'hôte est parti) : retour à la liste des salons
            if (ouvertDansUnSalon && !DansUnSalon) Menu.Afficher(Ecran.Salons);
        }

        private void Choisir(Espece espece)
        {
            ChoixEspece.Locale = espece;
            if (DansUnSalon) Salon.Local.ChoisirEspece(espece);
            Rafraichir();
        }

        private void Valider()
        {
            if (DansUnSalon) Menu.Afficher(Ecran.SalleAttente);
            else MenuPrincipal.LancerSolo();
        }

        private void Revenir() => Menu.Afficher(DansUnSalon ? Ecran.SalleAttente : Ecran.Solo);   // solo : retour au choix du mode

        private void Rafraichir()
        {
            Espece choisie = ChoixEspece.Locale;
            foreach (Carte c in cartes)
            {
                if (c == null) continue;
                bool oui = c.Espece == choisie;
                c.Fond.color = oui ? FondCarteChoisie : FondCarte;
                c.Choisie.gameObject.SetActive(oui);
            }
            FabriqueMenu.Libeller(principal, DansUnSalon ? "Valider" : "Jouer");
        }

        private static float Luminance(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
    }
}
