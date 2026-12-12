namespace Froggy.Audio
{
    /// <summary>
    /// L'annonceur (12 décembre 2026, proposition), morceau par morceau, pour comparer en jeu (garde-fou 7). Le choix vaut pour
    /// cet éditeur (EditorPrefs) ; un build joue tout. Menu Froggy ▸ Annonceur. Tout décocher rend le départ d'avant : muet,
    /// la musique déjà lancée, et personne ne parle.
    /// </summary>
    public static class VersionAnnonceur
    {
        /// <summary>Les notes du compte à rebours et du départ ; la musique attend le départ.</summary>
        public static bool Depart { get => Lire("depart"); set => Ecrire("depart", value); }

        /// <summary>Les phrases du commentateur.</summary>
        public static bool Voix { get => Lire("voix"); set => Ecrire("voix", value); }

        private static bool Lire(string cle)
        {
#if UNITY_EDITOR
            return UnityEditor.EditorPrefs.GetBool("Froggy.Annonceur." + cle, true);
#else
            return true;
#endif
        }

        private static void Ecrire(string cle, bool valeur)
        {
#if UNITY_EDITOR
            UnityEditor.EditorPrefs.SetBool("Froggy.Annonceur." + cle, valeur);
#endif
        }
    }
}
