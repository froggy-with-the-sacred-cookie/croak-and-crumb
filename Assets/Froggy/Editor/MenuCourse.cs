using Froggy.Deplacement;
using UnityEditor;

namespace Froggy.Outils
{
    /// <summary>
    /// Menu Froggy ▸ Course ▸ Course d'avant : cochée, plus d'élan, plus de pile de cookies sur la recharge du dash, et le
    /// stick suit de nouveau son inclinaison (VersionCourse). Décochée (par défaut) : la course du 11 décembre 2026. Pour
    /// comparer en jouant ; le choix vaut pour cet éditeur, tout de suite.
    /// </summary>
    public static class MenuCourse
    {
        private const string Chemin = "Froggy/Course/Course d'avant (sans élan ni pile sur le dash)";

        [MenuItem(Chemin)]
        private static void Basculer() => VersionCourse.Avant = !VersionCourse.Avant;

        [MenuItem(Chemin, true)]
        private static bool Cocher()
        {
            Menu.SetChecked(Chemin, VersionCourse.Avant);
            return true;
        }

        private const string CheminTraits = "Froggy/Course/Traits d'élan provisoires (avant l'effet)";

        // l'effet de l'élan du 11 décembre (VueElan) ou les deux traits blancs aux épaules d'avant
        [MenuItem(CheminTraits)]
        private static void BasculerTraits() => VersionCourse.TraitsProvisoires = !VersionCourse.TraitsProvisoires;

        [MenuItem(CheminTraits, true)]
        private static bool CocherTraits()
        {
            Menu.SetChecked(CheminTraits, VersionCourse.TraitsProvisoires);
            return true;
        }
    }
}
