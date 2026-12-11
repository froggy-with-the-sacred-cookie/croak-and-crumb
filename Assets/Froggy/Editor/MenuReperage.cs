using Froggy.Personnages;
using UnityEditor;

namespace Froggy.Outils
{
    /// <summary>
    /// Menu Froggy ▸ Repérage des joueurs : chaque partie du repérage du 11 décembre 2026 (VersionReperage) se coupe pour
    /// comparer avec l'avant, tout de suite, pour cet éditeur. Décochées (par défaut) : le nouveau repérage.
    /// </summary>
    public static class MenuReperage
    {
        private const string Contour = "Froggy/Repérage des joueurs/Contour noir seul (avant)";
        private const string Silhouette = "Froggy/Repérage des joueurs/Sans silhouette derrière le décor";
        private const string Reperes = "Froggy/Repérage des joueurs/Étiquettes d'avant (30 m, sans flèches)";
        private const string Fleches = "Froggy/Repérage des joueurs/Flèches au bord de l'écran (avant la minimap)";
        private const string Minimap = "Froggy/Repérage des joueurs/Sans minimap";

        [MenuItem(Fleches)]
        private static void BasculerFleches() => VersionReperage.FlechesBord = !VersionReperage.FlechesBord;

        [MenuItem(Fleches, true)]
        private static bool CocherFleches()
        {
            Menu.SetChecked(Fleches, VersionReperage.FlechesBord);
            return true;
        }

        [MenuItem(Minimap)]
        private static void BasculerMinimap() => VersionReperage.SansMinimap = !VersionReperage.SansMinimap;

        [MenuItem(Minimap, true)]
        private static bool CocherMinimap()
        {
            Menu.SetChecked(Minimap, VersionReperage.SansMinimap);
            return true;
        }

        [MenuItem(Contour)]
        private static void BasculerContour() => VersionReperage.ContourAvant = !VersionReperage.ContourAvant;

        [MenuItem(Contour, true)]
        private static bool CocherContour()
        {
            Menu.SetChecked(Contour, VersionReperage.ContourAvant);
            return true;
        }

        [MenuItem(Silhouette)]
        private static void BasculerSilhouette() => VersionReperage.SansSilhouette = !VersionReperage.SansSilhouette;

        [MenuItem(Silhouette, true)]
        private static bool CocherSilhouette()
        {
            Menu.SetChecked(Silhouette, VersionReperage.SansSilhouette);
            return true;
        }

        [MenuItem(Reperes)]
        private static void BasculerReperes() => VersionReperage.ReperesAvant = !VersionReperage.ReperesAvant;

        [MenuItem(Reperes, true)]
        private static bool CocherReperes()
        {
            Menu.SetChecked(Reperes, VersionReperage.ReperesAvant);
            return true;
        }
    }
}
