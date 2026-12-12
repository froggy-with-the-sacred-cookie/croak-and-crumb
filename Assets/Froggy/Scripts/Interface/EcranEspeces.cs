using Froggy.Especes;
using Froggy.Progression;
using Froggy.Reseau;
using UnityEngine;
using UnityEngine.EventSystems;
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
    /// Progression (PROGRESSION.md, section 5) : une espèce verrouillée se regarde mais ne se choisit pas ; sa carte a un
    /// cadenas (une forme, pas seulement une couleur), son prix et « Débloquer », qui demande une confirmation puis
    /// appelle le serveur. Les espèces libres (VersionProgression) n'ont pas de cadenas.
    /// </summary>
    public sealed partial class EcranEspeces : EcranMenu
    {
        private sealed class Carte
        {
            public Espece Espece;
            public Button Bouton;
            public Image Fond;
            public Image Choisie;
            public Text TexteChoisie;
            // verrouillée : un voile sur le portrait, le cadenas, le prix et « Débloquer »
            public GameObject Voile, Verrou, Prix;
            public Text TextePrix;
            public Button Debloquer;
            // « La peau » : le rôle laisse sa place au prix quand elle est verrouillée
            public Text Role;
            public string TexteRole;
        }

        /// <summary>Ce que le joueur peut choisir (un test le remplace) : AccesEspeces.Possede.</summary>
        public static System.Func<Espece, bool> Acces = AccesEspeces.Possede;

        /// <summary>L'appel au serveur qui débloque une espèce (un test le remplace) : ClientProgression.DebloquerEspece.</summary>
        public static System.Func<string, System.Threading.Tasks.Task<ReponseProfil>> Debloquer = ClientProgression.DebloquerEspece;

        private static Color FondCarte => FabriqueMenu.NuitProfonde;
        private static readonly Color FondCarteChoisie = new Color32(34, 86, 112, 250);

        private readonly Carte[] cartes = new Carte[ContenuEspeces.Nombre];
        private Button principal;
        private bool ouvertDansUnSalon;
        private Text solde, message, texteConfirmation;
        private RectTransform confirmation;
        private Button annuler, confirmer;
        private Espece aDebloquer;
        private bool enCours;

        /// <summary>Cette espèce a son cadenas.</summary>
        public bool Verrouillee(Espece e) => !Acces(e);

        public bool ConfirmationOuverte => confirmation != null && confirmation.gameObject.activeSelf;
        public string TexteConfirmation => texteConfirmation != null ? texteConfirmation.text : "";
        public string TexteMessage => message != null ? message.text : "";
        public override bool Modal => ConfirmationOuverte;
        public override string Message { get => TexteMessage; set { if (message != null) message.text = value ?? ""; } }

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
            if (ConfirmationOuverte) Fermer();
            else Revenir();
            return true;
        }

        protected override void Construire()
        {
            FabriqueMenu f = Fabrique;
            if (ThemePeau.Actif)
            {
                ConstruirePeau(f);
                return;
            }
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

            // la progression : les cookies du joueur, et ce que dit le serveur (refus, déblocage réussi)
            solde = f.Texte("", panneau, 28, FabriqueMenu.Ivoire, TextAnchor.MiddleRight, new Vector2(560f, 380f), new Vector2(500f, 44f));
            // deux lignes au plus, entre « Retour » et « Jouer »
            message = f.Texte("", panneau, 24, FabriqueMenu.Corail, TextAnchor.MiddleCenter, new Vector2(0f, -322f), new Vector2(600f, 64f));
            ConstruireConfirmation(f);
        }

        // « Débloquer X pour 2000 cookies ? » par-dessus l'écran, « Annuler » prend le focus (on ne dépense pas par mégarde)
        private void ConstruireConfirmation(FabriqueMenu f)
        {
            var voile = new GameObject("Confirmation", typeof(RectTransform), typeof(Image));
            voile.transform.SetParent(transform, false);
            confirmation = (RectTransform)voile.transform;
            FabriqueMenu.Etirer(confirmation);
            Image fond = voile.GetComponent<Image>();
            fond.color = new Color(.02f, .07f, .11f, .6f);
            fond.raycastTarget = true;   // rien derrière ne reçoit de clic
            RectTransform boite = FabriqueMenu.Panneau("Boîte", confirmation, Vector2.zero, new Vector2(960f, 320f),
                FabriqueMenu.Nuit, FabriqueMenu.Turquoise);
            texteConfirmation = f.Texte("", boite, 32, FabriqueMenu.Ivoire, TextAnchor.MiddleCenter, new Vector2(0f, 60f), new Vector2(880f, 120f));
            annuler = f.Pilule("Annuler", boite, new Vector2(-210f, -90f), new Vector2(320f, 80f), Fermer);
            confirmer = f.Pilule("Débloquer", boite, new Vector2(210f, -90f), new Vector2(320f, 80f), () => _ = Confirmer());
            annuler.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = confirmer };
            confirmer.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = annuler };
            voile.SetActive(false);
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

            // verrouillée : voile sur le portrait, cadenas dessiné, prix, et « Débloquer »
            Image voile = FabriqueMenu.Arrondi("Voile", c.Fond.transform, true, new Color(.05f, .16f, .25f, .62f), 0.2f);
            FabriqueMenu.Placer(voile.rectTransform, new Vector2(0f, 150f), new Vector2(236f, 236f));
            c.Voile = voile.gameObject;
            c.Verrou = Cadenas(c.Fond.transform, new Vector2(0f, 192f), 74f).gameObject;
            c.TextePrix = f.Puce("", c.Fond.transform, new Vector2(0f, 122f), new Vector2(220f, 42f), FabriqueMenu.NuitProfonde,
                FabriqueMenu.Ivoire, 24);
            c.Prix = c.TextePrix.transform.parent.gameObject;
            c.Debloquer = f.Pilule("Débloquer", c.Fond.transform, new Vector2(0f, 66f), new Vector2(220f, 50f), () => Demander(espece));
            return c;
        }

        // un cadenas en trois formes (anse, corps, serrure) : la police du menu n'a pas « 🔒 »
        private static RectTransform Cadenas(Transform parent, Vector2 position, float taille)
        {
            var c = new GameObject("Cadenas", typeof(RectTransform)).GetComponent<RectTransform>();
            c.SetParent(parent, false);
            FabriqueMenu.Placer(c, position, new Vector2(taille, taille));
            Image anse = FabriqueMenu.Arrondi("Anse", c, false, FabriqueMenu.Ivoire, 2.2f);
            FabriqueMenu.Placer(anse.rectTransform, new Vector2(0f, taille * .2f), new Vector2(taille * .56f, taille * .66f));
            Image corps = FabriqueMenu.Arrondi("Corps", c, true, FabriqueMenu.Ivoire, 3f);
            FabriqueMenu.Placer(corps.rectTransform, new Vector2(0f, -taille * .18f), new Vector2(taille * .82f, taille * .58f));
            Image serrure = FabriqueMenu.Arrondi("Serrure", corps.transform, true, FabriqueMenu.Encre, 8f);
            FabriqueMenu.Placer(serrure.rectTransform, Vector2.zero, new Vector2(taille * .14f, taille * .24f));
            return c;
        }

        private void OnEnable()
        {
            ouvertDansUnSalon = DansUnSalon;
            ChoixEspece.Change += Rafraichir;
            ProfilJoueur.Change += Rafraichir;
            VersionProgression.Change += Rafraichir;
            if (message != null) message.text = "";
            if (confirmation != null) confirmation.gameObject.SetActive(false);
            Rafraichir();
        }

        private void OnDisable()
        {
            ChoixEspece.Change -= Rafraichir;
            ProfilJoueur.Change -= Rafraichir;
            VersionProgression.Change -= Rafraichir;
        }

        private void Update()
        {
            // le salon s'est fermé pendant le choix (l'hôte est parti) : retour à la liste des salons
            if (ouvertDansUnSalon && !DansUnSalon) Menu.Afficher(Ecran.Salons);
        }

        /// <summary>Choisit cette espèce ; verrouillée, propose de la débloquer (en ligne) ou dit pourquoi pas.</summary>
        public void Choisir(Espece espece)
        {
            if (!Acces(espece))
            {
                Demander(espece);
                return;
            }
            if (message != null) message.text = "";
            ChoixEspece.Locale = espece;
            if (DansUnSalon) Salon.Local.ChoisirEspece(espece);
            Rafraichir();
        }

        // « Débloquer » : la confirmation, en ligne seulement (le serveur décide et prend les cookies)
        private void Demander(Espece espece)
        {
            ReponseProfil r = ProfilJoueur.Actuel;
            string nom = ContenuEspeces.De(espece).Nom;
            if (r?.Profil == null)
            {
                message.text = $"{nom} est verrouillée : hors ligne, elle ne se débloque pas";
                return;
            }
            aDebloquer = espece;
            int manque = r.PrixEspece - r.Profil.Cookies;
            texteConfirmation.text = $"Débloquer {nom} pour {r.PrixEspece} cookies ?\n"
                + (manque > 0 ? $"Il t'en manque {manque}." : $"Tu en as {r.Profil.Cookies}.");
            confirmation.gameObject.SetActive(true);
            if (peau)
            {
                ConfirmationPeau.AuDessus(confirmation.gameObject);   // par-dessus la barre de navigation
                FonduPeau.Apparaitre(confirmation.GetComponent<Image>());
            }
            FabriqueMenu.Activer(confirmer, manque <= 0 && !enCours);
            if (EventSystem.current != null) annuler.Select();
        }

        private void Fermer()
        {
            confirmation.gameObject.SetActive(false);
            if (EventSystem.current != null) cartes[(int)aDebloquer].Bouton.Select();
        }

        /// <summary>« Débloquer » dans la confirmation : le serveur décide. Sans réponse, le profil connu reste.</summary>
        public async System.Threading.Tasks.Task Confirmer()
        {
            if (enCours) return;
            enCours = true;
            FabriqueMenu.Activer(confirmer, false);
            Espece espece = aDebloquer;
            ReponseProfil r = await Debloquer(espece.ToString());
            enCours = false;
            if (this == null) return;   // l'écran est parti pendant l'attente
            Fermer();
            // un appel raté ne fait pas passer tout le menu hors ligne : le profil connu reste
            if (r == null)
            {
                message.text = ContenuProgression.DeblocageSansReseau(ContenuEspeces.De(espece).Nom);
                SonsMenu.Jouer(Audio.IdSon.MenuRefus);
                return;
            }
            ProfilJoueur.Recevoir(r);
            if (!string.IsNullOrEmpty(r.Erreur))
            {
                message.text = r.Erreur;
                SonsMenu.Jouer(Audio.IdSon.MenuRefus);
            }
            else
            {
                if (peau)
                {
                    SonsMenu.Jouer(Audio.IdSon.MenuAchat);
                    Habit h = ContenuSkins.De(espece, ChoixSkin.Porte(espece));
                    OndesPeau.Gerbe(cartes[(int)espece].Fond.transform.position, h.Fond, h.Nuit);
                }
                Choisir(espece);
                message.text = $"{ContenuEspeces.De(espece).Nom} débloquée !";
            }
        }

        private void Valider()
        {
            if (DansUnSalon) Menu.Afficher(Ecran.SalleAttente);
            else
            {
                if (peau) Regles.Modes.Choisi = EcranSolo.Prefere;   // l'onglet s'ouvre sans passer par le choix du mode
                MenuPrincipal.LancerSolo();
            }
        }

        private void Revenir() => Menu.Afficher(DansUnSalon ? Ecran.SalleAttente : peau ? Ecran.Accueil : Ecran.Solo);   // solo : retour au choix du mode

        /// <summary>
        /// Redessine les cartes (choix, cadenas, prix, solde). En jeu, le choix, le profil et les bascules le déclenchent
        /// d'eux-mêmes ; un test l'appelle (hors jeu, Unity n'appelle pas OnEnable).
        /// </summary>
        public void Rafraichir()
        {
            // l'espèce choisie n'est plus à soi (profil changé, espèces plus libres) : retour à Froggy
            if (!Acces(ChoixEspece.Locale)) ChoixEspece.Locale = Espece.Froggy;
            Espece choisie = ChoixEspece.Locale;
            ReponseProfil r = ProfilJoueur.Actuel;
            bool enLigne = r?.Profil != null;
            if (peau)
            {
                RafraichirPeau(enLigne, r);
                return;
            }
            foreach (Carte c in cartes)
            {
                if (c == null) continue;
                bool oui = c.Espece == choisie;
                c.Fond.color = oui ? FondCarteChoisie : FondCarte;
                c.Choisie.gameObject.SetActive(oui);
                bool verrou = !Acces(c.Espece);
                c.Voile.SetActive(verrou);
                c.Verrou.SetActive(verrou);
                c.Prix.SetActive(verrou);
                c.TextePrix.text = enLigne && r.PrixEspece > 0 ? $"{r.PrixEspece} cookies" : "Verrouillée";
                c.Debloquer.gameObject.SetActive(verrou && enLigne);
            }
            if (solde != null) solde.text = enLigne ? $"{r.Profil.Cookies} cookies" : "";
            FabriqueMenu.Libeller(principal, DansUnSalon ? "Valider" : "Jouer");
        }

        private static float Luminance(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
    }
}
