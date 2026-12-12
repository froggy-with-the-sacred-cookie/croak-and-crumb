using Froggy.Especes;
using Froggy.Regles;
using UnityEngine;
using UnityEngine.UI;

namespace Froggy.Interface
{
    /// <summary>
    /// « Changer de mode » dans l'interface « La peau » : une carte par mode, qui montre combien de grenouilles jouent, et
    /// les deux camps séparés en 2v2. La tienne est en haut à gauche. La carte choisie passe sur fond de nuit, avec une
    /// coche (pas seulement une couleur). Le reste (choix, lancement, manette) est celui d'EcranSolo.
    /// </summary>
    public sealed partial class EcranSolo
    {
        private Image[] fondsPeau;

        private void ConstruirePeau(FabriqueMenu f)
        {
            Habit moi = ThemePeau.Habit;
            Vector2 c = DecorPeau.Centre;
            Text titre = f.Affiche("Contre des bots", transform, 84, moi.Nuit, TextAnchor.MiddleLeft, Vector2.zero, Vector2.zero);
            DecorPeau.Poser(titre.rectTransform, c, 60f, 60f, 1300f, 130f);

            fondsPeau = new Image[pilules.Length];
            for (int i = 0; i < pilules.Length; i++)
            {
                ModeDeJeu mode = Modes.Tous[i];
                Image fond = FabriqueMenu.Arrondi("Mode - " + Modes.Nom(mode), transform, true, moi.Ventre, .6f);
                DecorPeau.Poser(fond.rectTransform, c, 60f + i * 460f, 236f, 420f, 560f);
                fond.raycastTarget = true;
                fondsPeau[i] = fond;
                Grenouilles(fond.transform, mode, moi);

                Text nom = f.Affiche(Modes.Nom(mode), fond.transform, 46, moi.Nuit, TextAnchor.MiddleCenter, new Vector2(0f, -214f), new Vector2(380f, 80f));
                nom.name = "Libellé";
                coches[i] = Coche(fond.transform, new Vector2(-170f, -214f), 38f, moi.Ventre);
                ArriveePeau.Poser(coches[i], .3f, auReveil: true);

                pilules[i] = fond.gameObject.AddComponent<Button>();
                pilules[i].transition = Selectable.Transition.None;
                FocusPeau.Poser(pilules[i], moi.Nuit, .48f, 12f);
                pilules[i].onClick.AddListener(() => Choisir(mode));
            }

            description = f.Texte("", transform, 38, moi.Nuit, TextAnchor.MiddleLeft, Vector2.zero, Vector2.zero);
            DecorPeau.Poser(description.rectTransform, c, 60f, 826f, 1200f, 64f);
            retour = f.Plein("Retour", transform, moi.Ventre, moi.Nuit, false, Vector2.zero, new Vector2(300f, 84f), Revenir);
            DecorPeau.Poser((RectTransform)retour.transform, c, 60f, 934f, 300f, 84f);
            suivant = f.Plein("Jouer", transform, moi.Nuit, moi.Ventre, true, Vector2.zero, new Vector2(460f, 116f), Jouer);
            DecorPeau.Poser((RectTransform)suivant.transform, c, 1400f, 902f, 460f, 116f);
            Rafraichir();
        }

        // une grenouille par joueur dans le haut de la carte (388 × 412) ; en 2v2, un blanc sépare les deux camps
        private static void Grenouilles(Transform carte, ModeDeJeu mode, Habit moi)
        {
            const float l = 388f, h = 412f, e = 8f;
            var qui = new Habit[4];
            qui[0] = moi;
            for (int i = 1, e2 = 0; i < 4; e2++)
                if ((Espece)e2 != moi.Espece) qui[i++] = ContenuSkins.De((Espece)e2, null);

            RectTransform zone = FabriqueMenu.Zone("Grenouilles", carte, new Vector2(0f, 58f), new Vector2(l, h));
            switch (mode)
            {
                case ModeDeJeu.UnContreUn:
                    Case(0, 0f, 0f, (l - e) * .5f, h);
                    Case(1, (l + e) * .5f, 0f, (l - e) * .5f, h);
                    break;
                case ModeDeJeu.TroisJoueurs:
                    for (int i = 0; i < 3; i++) Case(i, i * (l + e) / 3f, 0f, (l + e) / 3f - e, h);
                    break;
                default:
                    float blanc = mode == ModeDeJeu.DeuxContreDeux ? 40f : e;
                    for (int i = 0; i < 4; i++)
                        Case(i, i % 2 * (l + e) * .5f, i / 2 * (h + blanc) * .5f, (l - e) * .5f, (h - blanc) * .5f);
                    break;
            }

            void Case(int i, float x, float y, float largeur, float hauteur)
            {
                RectTransform v = DecorPeau.Vignette("Joueur " + (i + 1), zone, qui[i], new Vector2(largeur, hauteur));
                v.anchoredPosition = new Vector2(x + largeur * .5f - l * .5f, h * .5f - y - hauteur * .5f);
            }
        }

        private void RafraichirPeau()
        {
            Habit moi = ThemePeau.Habit;
            for (int i = 0; i < pilules.Length; i++)
            {
                bool oui = Modes.Tous[i] == Selection;
                FonduPeau.Vers(fondsPeau[i], oui ? moi.Nuit : moi.Ventre);
                Text nom = pilules[i].GetComponentInChildren<Text>(true);
                FonduPeau.Vers(nom, oui ? moi.Ventre : moi.Nuit);
                nom.rectTransform.anchoredPosition = new Vector2(oui ? 22f : 0f, -214f);   // la place de la coche
                coches[i].gameObject.SetActive(oui);
            }
        }
    }
}
