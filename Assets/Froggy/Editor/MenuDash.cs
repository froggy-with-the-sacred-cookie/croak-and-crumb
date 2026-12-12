using Froggy.Personnages;
using UnityEditor;

namespace Froggy.Outils
{
    /// <summary>
    /// Menu Froggy ▸ Dash ▸ Effets ▸ … : chaque effet visuel du dash (11 décembre 2026, VersionDash), à cocher ou décocher
    /// un par un pour comparer, dès le dash suivant. Tout décoché : le dash d'avant (sans effet, petites sphères jaunes
    /// au-dessus des assommées).
    /// </summary>
    public static class MenuDash
    {
        private const string Effets = "Froggy/Dash/Effets/";
        private const string CheminDepart = Effets + "Poussière au départ";
        private const string CheminRemanentes = Effets + "Images rémanentes";
        private const string CheminTraits = Effets + "Traits de vitesse";
        private const string CheminArrivee = Effets + "Dérapage à l'arrivée";
        private const string CheminImpact = Effets + "Impact au choc (comme la torgnole)";

        [MenuItem(CheminDepart)] private static void BasculerDepart() => VersionDash.Depart = !VersionDash.Depart;
        [MenuItem(CheminDepart, true)] private static bool CocherDepart() { Menu.SetChecked(CheminDepart, VersionDash.Depart); return true; }

        [MenuItem(CheminRemanentes)] private static void BasculerRemanentes() => VersionDash.Remanentes = !VersionDash.Remanentes;
        [MenuItem(CheminRemanentes, true)] private static bool CocherRemanentes() { Menu.SetChecked(CheminRemanentes, VersionDash.Remanentes); return true; }

        [MenuItem(CheminTraits)] private static void BasculerTraits() => VersionDash.Traits = !VersionDash.Traits;
        [MenuItem(CheminTraits, true)] private static bool CocherTraits() { Menu.SetChecked(CheminTraits, VersionDash.Traits); return true; }

        [MenuItem(CheminArrivee)] private static void BasculerArrivee() => VersionDash.Arrivee = !VersionDash.Arrivee;
        [MenuItem(CheminArrivee, true)] private static bool CocherArrivee() { Menu.SetChecked(CheminArrivee, VersionDash.Arrivee); return true; }

        [MenuItem(CheminImpact)] private static void BasculerImpact() => VersionDash.Impact = !VersionDash.Impact;
        [MenuItem(CheminImpact, true)] private static bool CocherImpact() { Menu.SetChecked(CheminImpact, VersionDash.Impact); return true; }
    }
}
