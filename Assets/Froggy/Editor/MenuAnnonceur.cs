using Froggy.Audio;
using UnityEditor;

namespace Froggy.Outils
{
    /// <summary>Menu Froggy ▸ Annonceur : couper le signal de départ ou les phrases, pour comparer (VersionAnnonceur).</summary>
    public static class MenuAnnonceur
    {
        private const string CheminDepart = "Froggy/Annonceur/Signal de départ (3, 2, 1, Partez !)", CheminVoix = "Froggy/Annonceur/Voix du commentateur";

        [MenuItem(CheminDepart)] private static void BasculerDepart() => VersionAnnonceur.Depart = !VersionAnnonceur.Depart;
        [MenuItem(CheminDepart, true)] private static bool CocherDepart() { Menu.SetChecked(CheminDepart, VersionAnnonceur.Depart); return true; }

        [MenuItem(CheminVoix)] private static void BasculerVoix() => VersionAnnonceur.Voix = !VersionAnnonceur.Voix;
        [MenuItem(CheminVoix, true)] private static bool CocherVoix() { Menu.SetChecked(CheminVoix, VersionAnnonceur.Voix); return true; }
    }
}
