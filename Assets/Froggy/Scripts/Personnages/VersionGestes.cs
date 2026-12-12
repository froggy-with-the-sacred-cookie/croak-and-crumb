namespace Froggy.Personnages
{
    /// <summary>
    /// Les versions des gestes à comparer (garde-fou 7). Le choix vaut pour cet éditeur (EditorPrefs, gardé d'une session
    /// à l'autre) ; un build joue la version par défaut.
    /// - La défaite jouée en fin de partie (P7-08) : deux gestes de Froggy P, faits le 18 novembre 2026 et pas encore
    ///   choisis par l'équipe. Par défaut la comique (tombe à la renverse, pattes en l'air) ; cochée dans le menu
    ///   Froggy ▸ Personnages ▸ Défaite déçue, la déçue (s'assoit, tête basse). Sert à la prochaine fin de partie.
    /// - La marche : par défaut, Froggy court dès qu'elle bouge (décision de Florent du 11 décembre 2026) ; cochée dans
    ///   Froggy ▸ Personnages ▸ Marche (avant), elle marche de nouveau aux petites vitesses. Tout de suite.
    /// - La course : par défaut, la vraie foulée du 12 décembre 2026 (un temps en l'air, talon qui remonte, genou haut,
    ///   buste penché) ; cochée dans Froggy ▸ Personnages ▸ Course pieds au sol (avant), l'ancien clip (« CourseAvant »),
    ///   qui ressemblait à une marche rapide. Tout de suite.
    /// - La torgnole : par défaut, celle de tout le corps (bassin, épaules, bras, 11 décembre 2026) avec son impact au
    ///   contact de la main (ReglesImpact : éclair, éclat, gel, secousse, cookie qui tombe de la tête) ; cochée dans
    ///   Froggy ▸ Personnages ▸ Torgnole (avant), le geste d'avant (clip « TorgnoleAvant ») et tout à l'appui, comme
    ///   avant. Dès le coup suivant.
    /// </summary>
    public static class VersionGestes
    {
        private const string CleDefaite = "Froggy.Gestes.defaiteDecue";
        private const string CleMarche = "Froggy.Gestes.marche";
        private const string CleCourse = "Froggy.Gestes.courseAvant";
        private const string CleTorgnole = "Froggy.Gestes.torgnoleAvant";

        /// <summary>Vrai : la torgnole d'avant (geste de la main, tout au moment de l'appui, sans impact).</summary>
        public static bool TorgnoleAvant
        {
            get
            {
#if UNITY_EDITOR
                return UnityEditor.EditorPrefs.GetBool(CleTorgnole, false);
#else
                return false;
#endif
            }
            set
            {
#if UNITY_EDITOR
                UnityEditor.EditorPrefs.SetBool(CleTorgnole, value);
#endif
            }
        }

        /// <summary>Vrai : la marche d'avant (mélange repos, marche, course par la vitesse), au lieu de toujours courir.</summary>
        public static bool Marche
        {
            get
            {
#if UNITY_EDITOR
                return UnityEditor.EditorPrefs.GetBool(CleMarche, false);
#else
                return false;
#endif
            }
            set
            {
#if UNITY_EDITOR
                UnityEditor.EditorPrefs.SetBool(CleMarche, value);
#endif
            }
        }

        /// <summary>Vrai : le clip de course d'avant le 12 décembre 2026 (les pieds ne quittaient pas le sol).</summary>
        public static bool CourseAvant
        {
            get
            {
#if UNITY_EDITOR
                return UnityEditor.EditorPrefs.GetBool(CleCourse, false);
#else
                return false;
#endif
            }
            set
            {
#if UNITY_EDITOR
                UnityEditor.EditorPrefs.SetBool(CleCourse, value);
#endif
            }
        }

        /// <summary>Vrai : la défaite déçue au lieu de la comique.</summary>
        public static bool DefaiteDecue
        {
            get
            {
#if UNITY_EDITOR
                return UnityEditor.EditorPrefs.GetBool(CleDefaite, false);
#else
                return false;
#endif
            }
            set
            {
#if UNITY_EDITOR
                UnityEditor.EditorPrefs.SetBool(CleDefaite, value);
#endif
            }
        }
    }
}
