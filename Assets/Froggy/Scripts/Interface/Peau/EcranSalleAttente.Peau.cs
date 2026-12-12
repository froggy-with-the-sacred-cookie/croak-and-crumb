using Froggy.Especes;
using Froggy.Reseau;
using UnityEngine;
using UnityEngine.UI;

namespace Froggy.Interface
{
    /// <summary>
    /// La salle d'attente dans l'interface « La peau » : le code du salon en géant, à dicter à ses amis, puis une carte par
    /// place avec la grenouille de chacun, dans son habit. Prêt ou pas : un mot sur une étiquette pleine ou creuse. Les
    /// boutons et les règles sont ceux d'EcranSalleAttente.
    /// </summary>
    public sealed partial class EcranSalleAttente
    {
        private sealed class CarteDePlace
        {
            public GameObject Libre;
            public Image Carte, Jeton, FondEtat;
            public Text Numero, Nom, Etat;
            public Habit? Habit;
        }

        private CarteDePlace[] cartesPeau;

        private void ConstruirePeau(FabriqueMenu f)
        {
            Habit h = ThemePeau.Habit;
            Vector2 c = DecorPeau.Centre;
            Text titre = Ecrire(f, "Code du salon", 32, h.Nuit, TextAnchor.MiddleLeft, 64f, 36f, 500f, 50f);
            titre.name = "Titre";
            code = f.Affiche("", transform, 112, h.Nuit, TextAnchor.MiddleLeft, Vector2.zero, Vector2.zero);
            DecorPeau.Poser(code.rectTransform, c, 60f, 76f, 800f, 130f);
            copier = f.Plein("Copier", transform, h.Ventre, h.Nuit, false, Vector2.zero, new Vector2(230f, 76f), Copier);
            DecorPeau.Poser((RectTransform)copier.transform, c, 890f, 104f, 230f, 76f);
            compte = Ecrire(f, "", 38, h.Nuit, TextAnchor.MiddleRight, 1360f, 112f, 500f, 60f);

            cartesPeau = new CarteDePlace[lignes.Length];
            for (int i = 0; i < cartesPeau.Length; i++)
            {
                var p = cartesPeau[i] = new CarteDePlace();
                Image vide = FabriqueMenu.Arrondi("Place libre " + (i + 1), transform, true, Color.Lerp(h.Fond, h.Nuit, .16f), .68f);
                DecorPeau.Poser(vide.rectTransform, c, 60f + i * 455f, 240f, 435f, 500f);
                f.Texte("Place libre", vide.transform, 32, h.Ventre, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(400f, 60f)).color =
                    FabriqueMenu.Lisible(vide.color);
                p.Libre = vide.gameObject;
            }

            aide = Ecrire(f, "", 34, h.Nuit, TextAnchor.MiddleLeft, 60f, 776f, 1800f, 56f);
            quitter = Bouton(f, "Quitter le salon", 60f, 340f, Quitter);
            couleur = Bouton(f, "Changer de couleur", 420f, 390f, () => abonne?.CouleurSuivante());
            espece = Bouton(f, "Changer de grenouille", 830f, 440f, () => Menu.Afficher(Ecran.Especes));
            principal = f.Plein("Se mettre prêt", transform, h.Nuit, h.Ventre, true, Vector2.zero, new Vector2(550f, 120f), Principal);
            DecorPeau.Poser((RectTransform)principal.transform, c, 1310f, 884f, 550f, 120f);
        }

        private Button Bouton(FabriqueMenu f, string texte, float x, float l, UnityEngine.Events.UnityAction action)
        {
            Button b = f.Plein(texte, transform, ThemePeau.Habit.Ventre, ThemePeau.Habit.Nuit, false, Vector2.zero, new Vector2(l, 84f), action);
            DecorPeau.Poser((RectTransform)b.transform, DecorPeau.Centre, x, 902f, l, 84f);
            return b;
        }

        private Text Ecrire(FabriqueMenu f, string texte, int taille, Color couleurTexte, TextAnchor al, float x, float y, float l, float h)
        {
            Text t = f.Texte(texte, transform, taille, couleurTexte, al, Vector2.zero, Vector2.zero);
            DecorPeau.Poser(t.rectTransform, DecorPeau.Centre, x, y, l, h);
            return t;
        }

        /// <summary>Une place : libre, ou la grenouille du joueur avec son jeton, son nom et son état.</summary>
        private void DessinerPeau(int i, PlaceSalle p, byte skin, Color teinte)
        {
            CarteDePlace c = cartesPeau[i];
            bool libre = p.Etat == EtatPlace.Libre;
            c.Libre.SetActive(libre);
            if (c.Carte != null) c.Carte.gameObject.SetActive(!libre);
            if (libre) return;

            Habit h = ContenuSkins.De(p.Espece, ContenuSkins.DeNumero(skin, p.Espece));
            if (c.Carte == null || !c.Habit.HasValue || !c.Habit.Value.Meme(h))
            {
                if (c.Carte != null)
                {
                    c.Carte.gameObject.SetActive(false);
                    if (Application.isPlaying) Destroy(c.Carte.gameObject);
                    else DestroyImmediate(c.Carte.gameObject);
                }
                ConstruireCarte(c, i, h);
            }
            c.Jeton.color = teinte;
            c.Numero.text = p.Numero.ToString();
            c.Numero.color = ThemePeau.Contraste(teinte, Color.white) > ThemePeau.Contraste(teinte, Color.black) ? Color.white : Color.black;
            c.Nom.text = p.Nom;
            c.Etat.text = p.TexteEtat;
            // pleine : prêt, ou l'hôte ; creuse : on l'attend
            bool attendu = p.Etat != EtatPlace.Pret && p.Etat != EtatPlace.Hote;
            c.FondEtat.color = attendu ? Color.clear : h.Ventre;
            c.Etat.color = attendu ? h.Ventre : h.Nuit;
        }

        private void ConstruireCarte(CarteDePlace c, int i, Habit h)
        {
            FabriqueMenu f = Fabrique;
            c.Habit = h;
            var taille = new Vector2(435f, 500f);
            c.Carte = DecorPeau.Carte("Place " + (i + 1), transform, h, taille, 138f, out RectTransform bas);
            c.Carte.raycastTarget = false;
            DecorPeau.Poser(c.Carte.rectTransform, DecorPeau.Centre, 60f + i * 455f, 240f, taille.x, taille.y);
            ArriveePeau.Poser(c.Carte, .8f, auReveil: true);   // quelqu'un arrive
            DecorPeau.Disque("Bord", c.Carte.transform, new Vector2(-taille.x * .5f + 48f, taille.y * .5f - 48f), 66f, h.Nuit);
            c.Jeton = DecorPeau.Disque("Couleur", c.Carte.transform, new Vector2(-taille.x * .5f + 48f, taille.y * .5f - 48f), 56f, Color.white);
            c.Numero = f.Texte("", c.Jeton.transform, 32, Color.black, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(56f, 56f));
            c.Nom = f.Texte("", bas, 34, h.Ventre, TextAnchor.MiddleCenter, new Vector2(0f, 32f), new Vector2(410f, 50f));
            c.Etat = f.Puce("", bas, new Vector2(0f, -28f), new Vector2(240f, 50f), h.Ventre, h.Nuit, 28);
            c.FondEtat = c.Etat.transform.parent.GetComponent<Image>();
        }
    }
}
