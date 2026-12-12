using Froggy.Especes;
using Froggy.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace Froggy.Interface
{
    /// <summary>
    /// Le profil du joueur : son niveau et sa grenouille à gauche ; à droite, ses parties, ses victoires, les cookies
    /// rapportés, et les parties jouées avec chaque grenouille. Tout vient du serveur (Profil) ; le jeu n'a pas de pseudo,
    /// l'écran n'en montre donc pas. Hors ligne, il ne reste que le niveau du certificat, et l'écran le dit.
    /// </summary>
    public sealed class EcranProfil : EcranMenu
    {
        private Text niveau, xp, message;
        private RectTransform barre, chiffres;
        private readonly Text[] nombres = new Text[3], legendes = new Text[3];
        private readonly Text[] parEspece = new Text[ContenuEspeces.Nombre];
        private readonly GameObject[] cadenas = new GameObject[ContenuEspeces.Nombre];
        private Text sacres;
        private VitrineFroggy vitrine;
        private Habit habit;
        private bool entree;   // l'écran vient de s'ouvrir : les nombres montent

        public override Selectable PremierFocus => null;   // rien à choisir ici : le focus reste sur l'onglet

        public string TexteNombre(int i) => nombres[i].text;
        public string TexteEspece(Espece e) => parEspece[(int)e].text;
        public string TexteMessage => message.text;

        public override bool Retour()
        {
            Menu.Afficher(Ecran.Accueil);
            return true;
        }

        protected override void Construire()
        {
            FabriqueMenu f = Fabrique;
            habit = ThemePeau.Habit;
            Color n = habit.Nuit, v = habit.Ventre;
            Vector2 c = DecorPeau.Centre;
            DecorPeau.Forme("Ventre", transform, c, v,
                700, 130, 1080, 160, 1500, 140, 1900, 165, 2700, 150, 2700, 1480, 600, 1480, 640, 1150, 690, 900, 640, 620, 690, 350);

            niveau = Ecrire(f.PoliceTitre, 84, n, 60f, 165f, 570f, 130f, TextAnchor.MiddleLeft);
            niveau.resizeTextForBestFit = true;
            niveau.resizeTextMaxSize = 84;
            niveau.resizeTextMinSize = 40;
            barre = DecorPeau.Barre(transform, c, 64f, 312f, 470f, 22f, Color.Lerp(habit.Fond, n, .28f), v);
            xp = Ecrire(f.Police, 30, n, 64f, 344f, 470f, 50f, TextAnchor.MiddleLeft);
            DecorPeau.Tache(transform, c, n, 350f, 1000f, 240f, 38f, .05f);
            vitrine = VitrineFroggy.Creer(transform, c, DecorPeau.P(c, 350f, 1010f), 540f);

            chiffres = DecorPeau.Zone("Chiffres", transform, c, 0f, 0f, 1920f, 1080f);
            string[] noms = { "parties", "victoires", "cookies rapportés" };
            for (int i = 0; i < 3; i++)
            {
                float x = i == 0 ? 760f : i == 1 ? 1080f : 1400f, l = i == 2 ? 460f : 300f;
                nombres[i] = Ecrire(f.PoliceTitre, 120, n, x, 190f, l, 160f, TextAnchor.MiddleLeft, chiffres);
                nombres[i].resizeTextForBestFit = true;
                nombres[i].resizeTextMaxSize = 120;
                nombres[i].resizeTextMinSize = 40;
                legendes[i] = Ecrire(f.Police, 30, n, x + 6f, 350f, l, 50f, TextAnchor.MiddleLeft, chiffres);
                legendes[i].text = noms[i];
            }

            Ecrire(f.PoliceTitre, 38, n, 760f, 456f, 700f, 70f, TextAnchor.MiddleLeft, chiffres).text = "Tes grenouilles";
            for (int i = 0; i < ContenuEspeces.Nombre; i++)
            {
                var e = (Espece)i;
                Habit h = ContenuSkins.De(e, ChoixSkin.Porte(e));
                Image carte = DecorPeau.Carte("Grenouille - " + e, chiffres, h, new Vector2(256f, 360f), 112f, out RectTransform bas);
                DecorPeau.Poser(carte.rectTransform, c, 760f + i * 278f, 545f, 256f, 360f);
                ArriveePeau.Poser(carte, .84f, delai: i * .035f);
                carte.raycastTarget = false;
                f.Affiche(ContenuEspeces.De(e).Nom.Split(' ')[0], bas, 28, h.Ventre, TextAnchor.MiddleCenter, new Vector2(0f, 24f), new Vector2(232f, 44f));
                parEspece[i] = f.Texte("", bas, 27, h.Ventre, TextAnchor.MiddleCenter, new Vector2(0f, -22f), new Vector2(240f, 42f));
                // sur une pastille claire, dans le coin : le cadenas se voit sur toutes les peaux
                Image pastille = DecorPeau.Disque("Verrouillée", carte.transform, new Vector2(94f, 146f), 60f, h.Ventre);
                DecorPeau.Cadenas(pastille.transform, new Vector2(0f, 1f), 34f, h.Nuit, h.Ventre);
                cadenas[i] = pastille.gameObject;
            }
            DecorPeau.Cookie(chiffres, DecorPeau.P(c, 790f, 972f), 62f, "cookie_sacre");
            sacres = Ecrire(f.Police, 31, n, 836f, 946f, 900f, 52f, TextAnchor.MiddleLeft, chiffres);

            message = Ecrire(f.Police, 34, n, 780f, 420f, 1000f, 240f, TextAnchor.MiddleLeft);
            Montrer(ProfilJoueur.Actuel);
        }

        private Text Ecrire(Font police, int taille, Color couleur, float x, float y, float l, float h, TextAnchor al, Transform parent = null)
        {
            Text t = Fabrique.Texte("", parent != null ? parent : transform, taille, couleur, al, Vector2.zero, Vector2.zero);
            t.font = police;
            DecorPeau.Poser(t.rectTransform, DecorPeau.Centre, x, y, l, h);
            return t;
        }

        private void OnEnable()
        {
            ProfilJoueur.Change += Suivre;
            if (vitrine == null) return;
            vitrine.Montrer(habit);
            entree = true;
            Suivre();
            entree = false;
        }

        private void OnDisable() => ProfilJoueur.Change -= Suivre;

        private void Suivre() => Montrer(ProfilJoueur.Actuel);

        /// <summary>Montre ce profil ; null : le niveau du certificat s'il y en a un, et le message hors ligne.</summary>
        public void Montrer(ReponseProfil r)
        {
            bool enLigne = r?.Profil != null;
            if (!enLigne) r = ProfilJoueur.HorsLigne;
            Profil p = r?.Profil;
            chiffres.gameObject.SetActive(enLigne);
            message.text = enLigne ? "" : !ProfilJoueur.Repondu ? ContenuProgression.Connexion
                : "Hors ligne : tes parties et tes victoires reviennent à la reconnexion.";
            barre.parent.gameObject.SetActive(p != null);
            niveau.text = p != null ? ContenuProgression.Niveau(p.Niveau) : "Profil";
            int palier = p != null ? ReglesNiveaux.Palier(p.Niveau, r.XpParNiveau) : 1;
            xp.text = p != null ? ContenuProgression.Barre(p.XpDansNiveau, palier) : "";
            float part = p != null ? p.XpDansNiveau / (float)palier : 0f;
            if (p != null) RemplissagePeau.Vers(barre, part, entree ? 0f : part);
            if (!enLigne) return;

            CompteurPeau.Montrer(nombres[0], p.Parties, entree);
            CompteurPeau.Montrer(nombres[1], p.Victoires, entree);
            CompteurPeau.Montrer(nombres[2], p.CookiesRapportes, entree);
            legendes[0].text = p.Parties > 1 ? "parties" : "partie";
            legendes[1].text = p.Victoires > 1 ? "victoires" : "victoire";
            legendes[2].text = p.CookiesRapportes > 1 ? "cookies rapportés" : "cookie rapporté";
            for (int i = 0; i < parEspece.Length; i++)
            {
                var e = (Espece)i;
                bool verrou = !AccesEspeces.Possede(e, p, false);
                int jouees = 0;
                p.PartiesParEspece?.TryGetValue(e.ToString(), out jouees);
                cadenas[i].SetActive(verrou);
                parEspece[i].text = jouees > 0 ? $"{jouees} partie{(jouees > 1 ? "s" : "")}" : verrou ? "À débloquer" : "Pas encore jouée";
            }
            sacres.text = p.Sacres > 1 ? $"{p.Sacres} cookies sacrés gardés" : p.Sacres == 1 ? "1 cookie sacré gardé" : "Aucun cookie sacré gardé pour l'instant";
        }
    }
}
