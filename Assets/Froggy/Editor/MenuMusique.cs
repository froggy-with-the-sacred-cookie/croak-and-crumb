using Froggy.Audio;
using UnityEditor;

namespace Froggy.Outils
{
    /// <summary>
    /// Menu Froggy ▸ Musique : coché, la musique (P6-08) joue dans l'éditeur ; décoché, elle se tait (pour travailler
    /// sur un poste au calme). Le choix vaut pour cet éditeur, d'une session à l'autre, et marche aussi en pleine partie.
    /// Un build joue toujours la musique ; le joueur la règle dans Paramètres ▸ Musique.
    /// Menu Froggy ▸ Sons d'avant (Sound Forge) : cocher « Effets » ou « Musique » rappelle la version d'avant les sons
    /// ElevenLabs (décembre 2026), pour comparer (VersionSons). Même portée : cet éditeur, tout de suite.
    /// </summary>
    public static class MenuMusique
    {
        private const string Chemin = "Froggy/Musique";
        private const string CheminEffetsAvant = "Froggy/Sons d'avant (Sound Forge)/Effets";
        private const string CheminMusiqueAvant = "Froggy/Sons d'avant (Sound Forge)/Musique";

        [MenuItem(Chemin, priority = 42)]
        private static void Basculer() => MusiqueJeu.Active = !MusiqueJeu.Active;

        [MenuItem(Chemin, true)]
        private static bool Cocher()
        {
            Menu.SetChecked(Chemin, MusiqueJeu.Active);
            return true;
        }

        [MenuItem(CheminEffetsAvant, priority = 43)]
        private static void BasculerEffets() => VersionSons.EffetsAvant = !VersionSons.EffetsAvant;

        [MenuItem(CheminEffetsAvant, true)]
        private static bool CocherEffets()
        {
            Menu.SetChecked(CheminEffetsAvant, VersionSons.EffetsAvant);
            return true;
        }

        [MenuItem(CheminMusiqueAvant, priority = 44)]
        private static void BasculerMusique() => VersionSons.MusiqueAvant = !VersionSons.MusiqueAvant;

        [MenuItem(CheminMusiqueAvant, true)]
        private static bool CocherMusique()
        {
            Menu.SetChecked(CheminMusiqueAvant, VersionSons.MusiqueAvant);
            return true;
        }
    }
}
