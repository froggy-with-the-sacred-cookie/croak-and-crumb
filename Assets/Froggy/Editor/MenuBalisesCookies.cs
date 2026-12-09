using Froggy.Regles;
using UnityEditor;

namespace Froggy.Outils
{
    /// <summary>
    /// Menu Froggy ▸ Balises des cookies : ce qui signale les cookies de loin (BalisesCookies, 8 décembre 2026).
    /// « Aucune » est l'état d'avant, gardé pour comparer (garde-fou 7). Le choix vaut pour cet éditeur, d'une session à
    /// l'autre, et marche aussi en pleine partie. Un build montre la colonne et l'icône.
    /// </summary>
    public static class MenuBalisesCookies
    {
        private const string Racine = "Froggy/Balises des cookies/";
        private const string Aucune = Racine + "Aucune (avant)";
        private const string Colonne = Racine + "Colonne de lumière";
        private const string ColonneEtIcone = Racine + "Colonne et icône au loin";

        [MenuItem(Aucune, priority = 45)]
        private static void ChoisirAucune() => BalisesCookies.Choix = BalisesCookies.Mode.Aucune;

        [MenuItem(Colonne, priority = 46)]
        private static void ChoisirColonne() => BalisesCookies.Choix = BalisesCookies.Mode.Colonne;

        [MenuItem(ColonneEtIcone, priority = 47)]
        private static void ChoisirColonneEtIcone() => BalisesCookies.Choix = BalisesCookies.Mode.ColonneEtIcone;

        [MenuItem(Aucune, true)]
        private static bool CocherAucune() => Cocher();

        [MenuItem(Colonne, true)]
        private static bool CocherColonne() => Cocher();

        [MenuItem(ColonneEtIcone, true)]
        private static bool CocherColonneEtIcone() => Cocher();

        private static bool Cocher()
        {
            var choix = BalisesCookies.Choix;
            Menu.SetChecked(Aucune, choix == BalisesCookies.Mode.Aucune);
            Menu.SetChecked(Colonne, choix == BalisesCookies.Mode.Colonne);
            Menu.SetChecked(ColonneEtIcone, choix == BalisesCookies.Mode.ColonneEtIcone);
            return true;
        }
    }
}
