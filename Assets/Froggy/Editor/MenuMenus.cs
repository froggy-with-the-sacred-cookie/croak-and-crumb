using Froggy.Interface;
using UnityEditor;

namespace Froggy.Outils
{
    /// <summary>
    /// Menu Froggy ▸ Menus : l'interface « La peau » (12 décembre 2026, cochée par défaut) ; décochée, les menus d'avant.
    /// Elle se change aussi en jeu : le menu et le HUD se refont. « Interface animée » : le mouvement et les sons de « La
    /// peau » ; décochée, elle est figée et muette, comme avant le 12 décembre 2026 au soir. Les deux autres ne valent que pour les menus d'avant :
    /// comparer les écrans refaits d'après les maquettes de Julien (19/11/2026) avec les précédents (garde-fou 7) ; elles se
    /// lisent à la construction des écrans (relancer le jeu). Les choix valent pour cet éditeur ; un build montre toujours
    /// « La peau ».
    /// </summary>
    public static class MenuMenus
    {
        private const string Peau = "Froggy/Menus/Interface « La peau »";
        private const string Mouvement = "Froggy/Menus/Interface animée";
        private const string Tableau = "Froggy/Menus/Accueil avec le tableau du jardin";
        private const string Style = "Froggy/Menus/Style des maquettes de Julien";

        [MenuItem(Peau, priority = 41)]
        private static void BasculerPeau() => ThemePeau.Actif = !ThemePeau.Actif;

        [MenuItem(Peau, true)]
        private static bool CocherPeau()
        {
            Menu.SetChecked(Peau, ThemePeau.Actif);
            return true;
        }

        [MenuItem(Mouvement, priority = 41)]
        private static void BasculerMouvement() => MouvementPeau.Actif = !MouvementPeau.Actif;

        [MenuItem(Mouvement, true)]
        private static bool CocherMouvement()
        {
            Menu.SetChecked(Mouvement, MouvementPeau.Actif);
            return true;
        }

        [MenuItem(Tableau, priority = 42)]
        private static void BasculerTableau() => MenuPrincipal.AccueilTableau = !MenuPrincipal.AccueilTableau;

        [MenuItem(Tableau, true)]
        private static bool CocherTableau()
        {
            Menu.SetChecked(Tableau, MenuPrincipal.AccueilTableau);
            return true;
        }

        [MenuItem(Style, priority = 43)]
        private static void BasculerStyle() => FabriqueMenu.Habille = !FabriqueMenu.Habille;

        [MenuItem(Style, true)]
        private static bool CocherStyle()
        {
            Menu.SetChecked(Style, FabriqueMenu.Habille);
            return true;
        }
    }
}
