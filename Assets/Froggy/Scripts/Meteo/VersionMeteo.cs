namespace Froggy.Meteo
{
    /// <summary>
    /// Ce qui se voit de la météo (12 décembre 2026, proposition), morceau par morceau, pour comparer en jeu (garde-fou 7).
    /// Le choix vaut pour cet éditeur (EditorPrefs) et tout de suite ; un build montre tout. Menu Froggy ▸ Météo ▸ Rendu.
    /// Tout décocher rend la météo d'avant : la vitesse change, rien ne se voit hors du HUD.
    /// </summary>
    public static class VersionMeteo
    {
        /// <summary>Le ciel couvert, le soleil plus faible, la brume.</summary>
        public static bool Ciel { get => Lire("ciel"); set => Ecrire("ciel", value); }

        /// <summary>La pluie et la neige qui tombent, les éclaboussures.</summary>
        public static bool Chute { get => Lire("chute"); set => Ecrire("chute", value); }

        /// <summary>Le sol mouillé et ses flaques, les ronds sur l'étang, la neige posée.</summary>
        public static bool Sol { get => Lire("sol"); set => Ecrire("sol", value); }

        /// <summary>La foudre de l'orage : les éclairs au loin, leur lueur et leur tonnerre.</summary>
        public static bool Foudre { get => Lire("foudre"); set => Ecrire("foudre", value); }

        /// <summary>Les sons de la météo (AmbianceSonore). Les plaques de verglas, elles, ne se coupent pas : elles informent.</summary>
        public static bool Son { get => Lire("son"); set => Ecrire("son", value); }

        private static bool Lire(string cle)
        {
#if UNITY_EDITOR
            return UnityEditor.EditorPrefs.GetBool("Froggy.Meteo." + cle, true);
#else
            return true;
#endif
        }

        private static void Ecrire(string cle, bool valeur)
        {
#if UNITY_EDITOR
            UnityEditor.EditorPrefs.SetBool("Froggy.Meteo." + cle, valeur);
#endif
        }
    }
}
