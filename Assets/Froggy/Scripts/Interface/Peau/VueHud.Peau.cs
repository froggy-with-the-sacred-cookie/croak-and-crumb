using System.Collections.Generic;
using Froggy.Especes;
using Froggy.Regles;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Froggy.Interface
{
    /// <summary>
    /// Le HUD dans l'interface « La peau » (12 décembre 2026) : les mêmes informations aux mêmes places, aux couleurs de la
    /// grenouille du joueur, et son propre score sur la couleur de sa peau. L'écran de fin, lui, est refait : tout l'écran
    /// prend sa couleur, le gagnant en grand, une carte par joueur avec sa grenouille et son habit, plus la carte est haute
    /// mieux il est classé (et le rang est écrit). Ce qu'ils montrent et quand est décidé dans VueHud.cs, comme avant.
    /// </summary>
    public partial class VueHud
    {
        // le focus arrive après ce délai : on martèle encore le saut quand la partie finit
        private const float DelaiFocusFin = 1.2f;

        private Habit? habit;   // celui de cette vue ; null : le style d'avant
        private FabriqueMenu fabrique;
        private FormePeau ombreMinuteur;
        private RectTransform finToile, finVentre;
        private readonly Habit?[] habitsFin = new Habit?[4];
        private float finDepuis = -1f;
        private bool finFocus;

        /// <summary>Vrai quand l'habit du joueur ou le style ont changé depuis la construction : la vue est à refaire.</summary>
        public bool Perimee => ThemePeau.Actif != habit.HasValue || habit.HasValue && !ThemePeau.Habit.Meme(habit.Value);

        // les couleurs de la vue, fixées à la construction : le joueur ne change pas d'habit en pleine partie
        private void ChoisirLesCouleurs()
        {
            habit = ThemePeau.Actif ? ThemePeau.Habit : (Habit?)null;
            if (!habit.HasValue) return;
            Habit h = habit.Value;
            fabrique = new FabriqueMenu(null);
            Encre = h.Nuit;
            Creme = h.Ventre;
            FondSombre = new Color(h.Nuit.r, h.Nuit.g, h.Nuit.b, .94f);
            Ruban = h.Nuit;
            Gris = Color.Lerp(h.Ventre, h.Nuit, .3f);
        }

        // les chiffres en lettres de titre ; posés sur une pastille pleine, ils n'ont pas besoin de contour
        private void EnTitre(Text t, int taille)
        {
            if (!habit.HasValue) return;
            t.font = fabrique.PoliceTitre;
            t.fontSize = taille;
        }

        // le temps sur une tache de nuit : lisible sur le ciel comme sur la neige
        private void PoserLaTacheDuMinuteur()
        {
            if (!habit.HasValue) return;
            float y = -Marge - 34f;
            ombreMinuteur = FormePeau.Creer("Tache du minuteur", haut, new Vector2(.5f, 1f), FondSombre,
                new Vector2(128f, y - 4f), new Vector2(112f, y + 40f), new Vector2(40f, y + 56f), new Vector2(-62f, y + 53f),
                new Vector2(-120f, y + 34f), new Vector2(-132f, y - 10f), new Vector2(-104f, y - 46f), new Vector2(-24f, y - 56f),
                new Vector2(76f, y - 52f));
            ombreMinuteur.transform.SetAsFirstSibling();
        }

        // ---------------------------------------------------------------- L'écran de fin

        private void ConstruireFinPeau()
        {
            Habit h = habit.Value;
            FabriqueMenu f = fabrique;
            Vector2 c = DecorPeau.Centre;
            fin = Rect("Fin de partie", racine, c, c, Vector2.zero, Vector2.zero);
            FabriqueMenu.Etirer(fin);
            var fond = new GameObject("Fond", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            fond.transform.SetParent(fin, false);
            FabriqueMenu.Etirer(fond.rectTransform);
            fond.color = h.Fond;

            finToile = FabriqueMenu.Zone("Toile", fin, Vector2.zero, new Vector2(1920f, 1080f));
            finVentre = FabriqueMenu.Zone("Gains", finToile, Vector2.zero, new Vector2(1920f, 1080f));
            DecorPeau.Forme("Ventre", finVentre, c, h.Ventre,
                -1200, 320, 60, 330, 330, 318, 600, 400, 706, 600, 660, 850, 700, 1300, -1200, 1300);

            finTitre = f.Affiche("", finToile, 150, h.Nuit, TextAnchor.MiddleLeft, Vector2.zero, Vector2.zero);
            DecorPeau.Poser(finTitre.rectTransform, c, 60f, 26f, 1800f, 176f);
            finRaison = f.Texte("", finToile, 36, h.Nuit, TextAnchor.MiddleLeft, Vector2.zero, Vector2.zero);
            DecorPeau.Poser(finRaison.rectTransform, c, 66f, 200f, 720f, 60f);

            // la progression, dans le ventre : le niveau, la barre qui monte, puis ce que la partie a rapporté
            finXp = FabriqueMenu.Zone("XP", finVentre, Vector2.zero, new Vector2(1920f, 1080f));
            finNiveau = f.Texte("", finXp, 44, h.Nuit, TextAnchor.MiddleLeft, Vector2.zero, Vector2.zero);
            finNiveau.font = f.PoliceTitre;
            DecorPeau.Poser(finNiveau.rectTransform, c, 66f, 400f, 300f, 66f);
            finXpTexte = f.Texte("", finXp, 28, h.Nuit, TextAnchor.MiddleRight, Vector2.zero, Vector2.zero);
            DecorPeau.Poser(finXpTexte.rectTransform, c, 306f, 404f, 200f, 60f);
            finXpPlein = DecorPeau.Barre(finXp, c, 66f, 476f, LargeurXp, 22f, ThemePeau.Creux(h, .2f), h.Nuit);
            finXp.gameObject.SetActive(false);
            finGains = f.Texte("", finVentre, 28, h.Nuit, TextAnchor.UpperLeft, Vector2.zero, Vector2.zero);
            finGains.lineSpacing = 1.25f;
            DecorPeau.Poser(finGains.rectTransform, c, 66f, 530f, 580f, 300f);

            for (int i = 0; i < 3; i++) podium.Add(new Carte());
            quatrieme = new Carte();

            // « Ton classement », au-delà de quatre joueurs
            tonRang = new Carte { Rect = FabriqueMenu.Zone("Ton classement", finToile, Vector2.zero, Vector2.zero) };
            DecorPeau.Poser(tonRang.Rect, c, 790f, 862f, 1086f, 48f);
            tonRang.Nom = f.Texte("", tonRang.Rect, 30, h.Nuit, TextAnchor.MiddleRight, Vector2.zero, new Vector2(1086f, 48f));

            finMenu = BoutonDeFin("Retour au menu", h.Ventre, h.Nuit, false, () => donnees?.RetourMenu?.Invoke());
            finMenuTexte = finMenu.GetComponentInChildren<Text>(true);
            finBouton = BoutonDeFin("Rejouer", h.Nuit, h.Ventre, true, () => donnees?.Rejouer?.Invoke());
            fin.gameObject.SetActive(false);
        }

        // part dès l'appui de la souris (la caméra peut avaler le relâchement), ou à la validation de la manette
        private RectTransform BoutonDeFin(string nom, Color fond, Color encre, bool titre, System.Action action)
        {
            Button b = fabrique.Plein(nom, finToile, fond, encre, titre, Vector2.zero, new Vector2(400f, 100f), null, habit.Value.Nuit);
            b.name = nom;
            b.gameObject.AddComponent<AppuiHud>().Action = action;
            return (RectTransform)b.transform;
        }

        private void MontrerFinPeau(EtatHud e)
        {
            var (titre, raison) = ContenuHud.Fin(e);
            Texte(finTitre, titre);
            Texte(finRaison, raison);
            finVentre.gameObject.SetActive(donnees != null && donnees.GainsSuivis);
            MontrerGains();

            ContenuHud.Classement(e, classement);
            bool parLeSacre = ContenuHud.GagneParLeSacre(e);
            PodiumVisible = Mathf.Min(3, classement.Count);
            for (int i = 0; i < 4; i++)
            {
                Carte carte = i < 3 ? podium[i] : quatrieme;
                bool la = i < classement.Count;
                if (la) RemplirCarteDeFin(carte, i, e, parLeSacre);
                if (carte.Rect != null) carte.Rect.gameObject.SetActive(la);
            }

            int rangLocal = classement.FindIndex(j => j.Joueur == e.Local);
            RangLocal = rangLocal >= 0 ? ContenuHud.Rang(rangLocal + 1) : "";
            tonRang.Rect.gameObject.SetActive(rangLocal >= 4);
            if (rangLocal >= 4)
                Texte(tonRang.Nom, $"Ton classement : {RangLocal}, {classement[rangLocal].Cookies} cookie{(classement[rangLocal].Cookies > 1 ? "s" : "")}");

            // « Rejouer » (solo seulement : en ligne, le salon relance) et, toujours, la sortie de la partie
            finBouton.gameObject.SetActive(e.RejouerPermis);
            DecorPeau.Poser(finBouton, DecorPeau.Centre, 1476f, 926f, 400f, 100f);
            DecorPeau.Poser(finMenu, DecorPeau.Centre, e.RejouerPermis ? 1048f : 1476f, 926f, 400f, 100f);
            Texte(finMenuTexte, donnees != null ? donnees.LibelleRetour : MenuPause.LibelleQuitter(true));

            // toute la toile tient, quels que soient l'écran et la taille du HUD
            Vector2 dispo = fin.rect.size;
            float tient = dispo.x > 0f && dispo.y > 0f ? Mathf.Min(dispo.x / 1920f, dispo.y / 1080f) : 1f;
            finToile.localScale = new Vector3(tient, tient, 1f);
            AssurerSaisie();
            DonnerLeFocus(e.RejouerPermis);
        }

        private void DonnerLeFocus(bool rejouer)
        {
            if (finDepuis < 0f)
            {
                finDepuis = Temps();
                finFocus = false;
                Button a = finBouton.GetComponent<Button>(), b = finMenu.GetComponent<Button>();
                a.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = b };
                b.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = rejouer ? a : null };
            }
            if (finFocus || Temps() - finDepuis < DelaiFocusFin || EventSystem.current == null || MenuPause.Ouvert) return;
            finFocus = true;
            (rejouer ? finBouton : finMenu).GetComponent<Button>().Select();
        }

        // la carte d'un joueur : son rang, sa grenouille dans son habit, son jeton, son nom et ses cookies
        private void RemplirCarteDeFin(Carte c, int i, EtatHud e, bool parLeSacre)
        {
            JoueurHud j = classement[i];
            Habit h = ContenuSkins.De(j.Espece, j.Skin);
            if (c.Rect == null || !habitsFin[i].HasValue || !habitsFin[i].Value.Meme(h))
            {
                if (c.Rect != null)
                {
                    c.Rect.gameObject.SetActive(false);
                    if (Application.isPlaying) Destroy(c.Rect.gameObject);
                    else DestroyImmediate(c.Rect.gameObject);
                }
                ConstruireCarteDeFin(c, i, h);
                habitsFin[i] = h;
            }
            Texte(c.Rang, ContenuHud.Rang(i + 1));
            c.Jeton.color = j.Couleur;
            Former(c.Jeton, e.ParEquipes && j.Equipe == 2);
            Texte(c.Numero, j.Joueur.ToString());
            Texte(c.Nom, ContenuHud.Nom(e, j.Joueur));
            Texte(c.Score, j.Cookies.ToString());
            c.Cookie.sprite = IconeHud(i == 0 && parLeSacre ? "cookie_sacre" : "cookie");
            float l = c.Score.preferredWidth;
            c.Cookie.rectTransform.anchoredPosition = new Vector2(-l * .5f - 6f, -30f);
            c.Score.rectTransform.anchoredPosition = new Vector2(28f, -30f);
        }

        private void ConstruireCarteDeFin(Carte c, int i, Habit h)
        {
            float largeur = i == 0 ? 330f : 236f, hauteur = i == 0 ? 540f : 540f - i * 60f, x = i == 0 ? 790f : 1136f + (i - 1) * 252f;
            Image racineCarte = DecorPeau.Carte("Carte du " + ContenuHud.Rang(i + 1), finToile, h, new Vector2(largeur, hauteur), 136f, out RectTransform bandeau);
            racineCarte.raycastTarget = false;
            c.Rect = racineCarte.rectTransform;
            c.Rect.SetSiblingIndex(finVentre.GetSiblingIndex() + 1);
            DecorPeau.Poser(c.Rect, DecorPeau.Centre, x, 870f - hauteur, largeur, hauteur);
            // les cartes poussent du sol, du dernier au premier : le gagnant arrive à la fin
            ArriveePeau.Poser(c.Rect, 0f, auReveil: true, delai: i == 0 ? .5f : .12f * (3 - i), duSol: true);

            // le rang et le jeton au-dessus de la carte : ils ne cachent pas les yeux
            c.Rang = fabrique.Puce("", c.Rect, new Vector2(-largeur * .5f + 46f, hauteur * .5f + 36f), new Vector2(92f, 52f), h.Ventre, h.Nuit, 28);
            c.Rang.font = fabrique.PoliceTitre;
            c.Jeton = Jeton(c.Rect, new Vector2(largeur - 28f, 36f), 26f, out c.Numero, 28);
            c.Nom = fabrique.Texte("", bandeau, i == 0 ? 32 : 28, h.Ventre, TextAnchor.MiddleCenter, new Vector2(0f, 32f), new Vector2(largeur - 16f, 48f));
            c.Cookie = Icone("Cookie", bandeau, DecorPeau.Centre, Vector2.zero, 46f);
            c.Score = fabrique.Texte("", bandeau, 42, h.Ventre, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(120f, 60f));
            c.Score.font = fabrique.PoliceTitre;
        }
    }
}
