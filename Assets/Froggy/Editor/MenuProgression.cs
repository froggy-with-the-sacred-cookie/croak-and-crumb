using Froggy.Progression;
using UnityEditor;

namespace Froggy.Outils
{
    /// <summary>
    /// Menu Froggy ▸ Progression ▸ Espèces libres : toutes les espèces se choisissent sans les débloquer (cochée par
    /// défaut dans l'éditeur) ; décochée, l'écran des espèces montre les cadenas comme un build (VersionProgression).
    /// </summary>
    public static class MenuProgression
    {
        private const string MenuLibres = "Froggy/Progression/Espèces libres";

        [MenuItem(MenuLibres)]
        private static void Basculer() => VersionProgression.EspecesLibres = !VersionProgression.EspecesLibres;

        [MenuItem(MenuLibres, true)]
        private static bool Cocher()
        {
            Menu.SetChecked(MenuLibres, VersionProgression.EspecesLibres);
            return true;
        }
    }
}
