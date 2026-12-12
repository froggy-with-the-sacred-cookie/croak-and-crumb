using System.Collections.Generic;
using Froggy.Especes;
using Froggy.Progression;
using Froggy.Regles;
using UnityEngine;
using UnityEngine.UI;

namespace Froggy.Interface
{
    /// <summary>
    /// L'accueil de « La peau » : la grenouille du joueur au milieu, devant son nom en géant ; en bas à gauche, dans son
    /// ventre, le niveau et trois quêtes ; en bas à droite, « Jouer », qui lance tout de suite la partie contre des bots
    /// dans le dernier mode choisi. « Changer de mode » et « Jouer avec des amis » mènent aux écrans du solo et des salons.
    /// Ce qui s'affiche de la progression vient du serveur ou du certificat hors ligne, comme l'ancien en-tête.
    /// </summary>
    public sealed class EcranAccueil : EcranMenu
    {
        private const int QuetesMontrees = 3, TailleQuete = 29;

        // la barre d'XP repart de ce que le joueur a vu la dernière fois : après une partie, il la voit monter
        private static float xpVue = -1f;
        private static int niveauVu;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reinitialiser()
        {
            xpVue = -1f;
            niveauVu = 0;
        }

        private Text niveau, xp, message, mode;
        private RectTransform barre;
        private readonly Text[] quetes = new Text[QuetesMontrees], avancees = new Text[QuetesMontrees];
        private Button jouer;
        private VitrineFroggy vitrine;
        private Habit habit;

        public override Selectable PremierFocus => jouer;

        public string TexteNiveau => niveau.gameObject.activeSelf ? niveau.text : "";
        public string TexteMessage => message.text;
        public string TexteMode => mode.text;
        /// <summary>De combien une quête dépasse sa place, en unités de l'écran (tests).</summary>
        public float Debord(int i) => quetes[i].preferredWidth - quetes[i].rectTransform.rect.width;
        public string TexteQuete(int i) => quetes[i].gameObject.activeSelf ? quetes[i].text + " " + avancees[i].text : "";

        protected override void Construire()
        {
            FabriqueMenu f = Fabrique;
            habit = ThemePeau.Habit;
            Color n = habit.Nuit, v = habit.Ventre;

            // le premier mot suffit : « Rainette », pas « Rainette du Japon »
            string nom = ContenuEspeces.De(habit.Espece).Nom.Split(' ')[0];
            Text geant = f.Affiche(nom, transform, 300, v, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero);
            DecorPeau.Poser(geant.rectTransform, DecorPeau.Centre, 70f, 130f, 1780f, 400f);
            ArriveePeau.Poser(geant, .9f);

            DecorPeau.VentreAccueil(transform, habit);
            ArriveePeau.Poser(DecorPeau.Forme("Nuit", transform, DecorPeau.BasDroite, n,
                1980, 650, 1760, 610, 1500, 655, 1330, 760, 1300, 900, 1370, 1010, 1340, 1140, 1980, 1140), .9f);
            DecorPeau.Tache(transform, DecorPeau.Bas, n, 975f, 975f, 270f, 44f, .05f);
            vitrine = VitrineFroggy.Creer(transform, DecorPeau.Bas, DecorPeau.P(DecorPeau.Bas, 975f, 985f), 700f);

            Transform g = transform;
            niveau = Ecrire(g, f.PoliceTitre, 42, n, TextAnchor.MiddleLeft, 90f, 636f, 270f, 64f);
            xp = Ecrire(g, f.Police, 27, n, TextAnchor.MiddleRight, 340f, 640f, 200f, 60f);
            barre = DecorPeau.Barre(g, DecorPeau.BasGauche, 90f, 708f, 450f, 20f, ThemePeau.Creux(habit, .2f), n);
            for (int i = 0; i < QuetesMontrees; i++)
            {
                quetes[i] = Ecrire(g, f.Police, TailleQuete, n, TextAnchor.MiddleLeft, 90f, 764f + i * 62f, 375f, 52f);
                quetes[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                avancees[i] = Ecrire(g, f.PoliceTitre, 27, n, TextAnchor.MiddleRight, 440f, 764f + i * 62f, 100f, 52f);
            }
            message = Ecrire(g, f.Police, 26, n, TextAnchor.UpperLeft, 90f, 956f, 460f, 80f);

            jouer = Geant("Jouer", g, 1845f, 780f, 132, v);
            mode = Ecrire(g, f.Police, 30, v, TextAnchor.MiddleRight, 1345f, 880f, 500f, 48f);
            mode.rectTransform.anchorMin = mode.rectTransform.anchorMax = DecorPeau.BasDroite;
            mode.rectTransform.anchoredPosition = DecorPeau.P(DecorPeau.BasDroite, 1595f, 904f);
            DecorPeau.Lien(f, "Changer de mode", g, DecorPeau.BasDroite, 1845f, 964f, 30, v, habit.Fond, () => Menu.Afficher(Ecran.Solo));
            DecorPeau.Lien(f, "Jouer avec des amis", g, DecorPeau.BasDroite, 1845f, 1028f, 30, v, habit.Fond, () => Menu.Afficher(Ecran.Salons));
            Suivre();
        }

        private Text Ecrire(Transform parent, Font police, int taille, Color c, TextAnchor al, float x, float y, float l, float h)
        {
            Text t = Fabrique.Texte("", parent, taille, c, al, Vector2.zero, Vector2.zero);
            t.font = police;
            DecorPeau.Poser(t.rectTransform, DecorPeau.BasGauche, x, y, l, h);
            return t;
        }

        // « Jouer » : le mot lui-même est le bouton ; un anneau l'entoure quand il a le focus
        private Button Geant(string texte, Transform parent, float droite, float y, int taille, Color couleur)
        {
            Text t = Fabrique.Texte(texte, parent, taille, couleur, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero);
            t.font = Fabrique.PoliceTitre;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            float l = Mathf.Ceil(t.preferredWidth);
            DecorPeau.Poser(t.rectTransform, DecorPeau.BasDroite, droite - l, y - 64f, l, 136f);
            t.raycastTarget = true;
            var b = t.gameObject.AddComponent<Button>();
            b.name = "Bouton - " + texte;
            b.targetGraphic = t;
            b.colors = FabriqueMenu.TeintesPleines;
            FocusPeau.Poser(b, couleur, .6f, 14f).Ample = 1.8f;
            b.onClick.AddListener(Jouer);
            return b;
        }

        /// <summary>« Jouer » : la partie complète contre des bots, dans le mode montré.</summary>
        private static void Jouer()
        {
            Modes.Choisi = EcranSolo.Prefere;
            MenuPrincipal.LancerSolo();
        }

        private void OnEnable()
        {
            ProfilJoueur.Change += Suivre;
            if (vitrine == null) return;
            vitrine.Montrer(habit);
            Suivre();
        }

        private void OnDisable() => ProfilJoueur.Change -= Suivre;

        private void Suivre()
        {
            mode.text = Modes.Nom(EcranSolo.Prefere) + " : " + Modes.DescriptionSolo(EcranSolo.Prefere).ToLowerInvariant();
            Montrer(ProfilJoueur.Actuel);
        }

        /// <summary>Montre ce profil ; null : le niveau du certificat hors ligne s'il y en a un, et pourquoi.</summary>
        public void Montrer(ReponseProfil r)
        {
            bool enLigne = r?.Profil != null;
            if (!enLigne) r = ProfilJoueur.HorsLigne;
            Profil p = r?.Profil;
            niveau.gameObject.SetActive(p != null);
            xp.gameObject.SetActive(p != null);
            barre.parent.gameObject.SetActive(p != null);
            if (p != null)
            {
                int palier = ReglesNiveaux.Palier(p.Niveau, r.XpParNiveau);
                niveau.text = ContenuProgression.Niveau(p.Niveau);
                xp.text = ContenuProgression.Barre(p.XpDansNiveau, palier);
                float part = p.XpDansNiveau / (float)palier;
                RemplissagePeau.Vers(barre, part, xpVue < 0f ? part : p.Niveau > niveauVu ? 0f : xpVue);
                if (isActiveAndEnabled)
                {
                    xpVue = part;
                    niveauVu = p.Niveau;
                }
            }

            List<QueteEnCours> encours = enLigne ? EnCours(p) : new List<QueteEnCours>();
            for (int i = 0; i < QuetesMontrees; i++)
            {
                bool la = i < encours.Count;
                quetes[i].gameObject.SetActive(la);
                avancees[i].gameObject.SetActive(la);
                if (!la) continue;
                FicheQuete f = Fiche(r, encours[i].Id);
                quetes[i].text = f != null ? ContenuProgression.TexteQuete(f, encours[i]) : encours[i].Id;
                avancees[i].text = f != null ? $"{encours[i].Progres}/{f.Objectif}" : "";
                // une seule ligne, quitte à écrire plus petit : sur deux, deux quêtes longues se chevauchaient
                quetes[i].fontSize = TailleQuete;
                float large = quetes[i].preferredWidth, place = quetes[i].rectTransform.rect.width;
                if (large > place) quetes[i].fontSize = Mathf.Max(20, Mathf.FloorToInt(TailleQuete * place / large));
            }

            message.text = enLigne ? ContenuProgression.Recuperees(ProfilJoueur.Recuperation)
                : !ProfilJoueur.Repondu ? ContenuProgression.Connexion
                : ProfilJoueur.Memoire.Tickets.Count > 0 ? ContenuProgression.HorsLigneEnAttente : ContenuProgression.HorsLigneAccueil;
            // hors ligne, le message prend la place des quêtes
            float y = enLigne ? 956f : p != null ? 764f : 690f;
            DecorPeau.Poser(message.rectTransform, DecorPeau.BasGauche, 90f, y, 460f, 80f);
        }

        private static FicheQuete Fiche(ReponseProfil r, string id)
        {
            if (r.Fiches != null)
                foreach (FicheQuete f in r.Fiches)
                    if (f != null && f.Id == id) return f;
            return null;
        }

        // de bienvenue, du jour, puis de la semaine
        private static List<QueteEnCours> EnCours(Profil p)
        {
            var l = new List<QueteEnCours>();
            if (p.Bienvenue != null) l.AddRange(p.Bienvenue);
            if (p.Jour != null) l.AddRange(p.Jour);
            if (p.Semaine != null) l.Add(p.Semaine);
            return l;
        }
    }
}
