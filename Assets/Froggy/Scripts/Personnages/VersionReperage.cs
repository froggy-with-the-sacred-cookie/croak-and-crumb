namespace Froggy.Personnages
{
    /// <summary>
    /// Le repérage des autres joueurs à comparer (garde-fou 7). Par défaut, celui du 11 décembre 2026 (choix de Florent) :
    /// contour à la couleur du joueur, silhouette à travers le décor, étiquettes plus lointaines, et la minimap qui a
    /// remplacé les flèches au bord de l'écran (décision de l'équipe, le même jour). Imposee = true : tout comme avant
    /// (ni minimap ni flèches). Chaque partie se coupe dans Froggy ▸ Repérage des joueurs, tout de suite. Le choix vaut pour cet
    /// éditeur (EditorPrefs) ; un build joue la version par défaut.
    /// </summary>
    public static class VersionReperage
    {
        private const string CleContour = "Froggy.Reperage.contourAvant";
        private const string CleSilhouette = "Froggy.Reperage.sansSilhouette";
        private const string CleReperes = "Froggy.Reperage.reperesAvant";
        private const string CleFleches = "Froggy.Reperage.flechesBord";
        private const string CleMinimap = "Froggy.Reperage.sansMinimap";

        /// <summary>Pour un test : impose les trois réglages (null : le choix de l'éditeur).</summary>
        public static bool? Imposee;

        /// <summary>Vrai : le contour noir seul, comme avant.</summary>
        public static bool ContourAvant { get => Lire(CleContour); set => Ecrire(CleContour, value); }

        /// <summary>Vrai : pas de silhouette derrière le décor.</summary>
        public static bool SansSilhouette { get => Lire(CleSilhouette); set => Ecrire(CleSilhouette, value); }

        /// <summary>Vrai : les étiquettes au-dessus des têtes à moins de 30 m seulement, sans flèche au bord de l'écran.</summary>
        public static bool ReperesAvant { get => Lire(CleReperes); set => Ecrire(CleReperes, value); }

        /// <summary>
        /// Vrai : les flèches au bord de l'écran pour une Froggy hors champ (la première version du 11 décembre 2026),
        /// remplacées le même jour par la minimap, décision de l'équipe.
        /// </summary>
        public static bool FlechesBord { get => Lire(CleFleches); set => Ecrire(CleFleches, value); }

        /// <summary>Vrai : pas de minimap.</summary>
        public static bool SansMinimap { get => Lire(CleMinimap); set => Ecrire(CleMinimap, value); }

        private static bool Lire(string cle)
        {
            if (Imposee.HasValue) return Imposee.Value;
#if UNITY_EDITOR
            return UnityEditor.EditorPrefs.GetBool(cle, false);
#else
            return false;
#endif
        }

        private static void Ecrire(string cle, bool valeur)
        {
#if UNITY_EDITOR
            UnityEditor.EditorPrefs.SetBool(cle, valeur);
#endif
        }
    }
}
