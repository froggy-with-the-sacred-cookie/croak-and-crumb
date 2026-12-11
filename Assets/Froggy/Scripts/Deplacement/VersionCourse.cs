namespace Froggy.Deplacement
{
    /// <summary>
    /// La course à comparer (garde-fou 7). Par défaut, celle du 11 décembre 2026 (choix de Florent) : l'élan
    /// (PartieElan), la pile de cookies qui allonge la recharge du dash (ReglagesDash.rechargeParCookie) et le stick qui
    /// court à pleine vitesse (ReglagesWow.coursePleine). Cochée dans Froggy ▸ Course ▸ Course d'avant, tout redevient
    /// comme avant, tout de suite. Le choix vaut pour cet éditeur (EditorPrefs) ; un build joue la version par défaut.
    /// </summary>
    public static class VersionCourse
    {
        private const string Cle = "Froggy.Course.avant";
        private const string CleTraits = "Froggy.Course.traitsProvisoires";

        /// <summary>Pour un test : impose la version (null : le choix de l'éditeur). Un test ne dépend jamais de la coche.</summary>
        public static bool? Imposee;

        /// <summary>Vrai : la course d'avant (sans élan, sans pile sur le dash, stick analogique).</summary>
        public static bool Avant
        {
            get
            {
                if (Imposee.HasValue) return Imposee.Value;
#if UNITY_EDITOR
                return UnityEditor.EditorPrefs.GetBool(Cle, false);
#else
                return false;
#endif
            }
            set
            {
#if UNITY_EDITOR
                UnityEditor.EditorPrefs.SetBool(Cle, value);
#endif
            }
        }

        /// <summary>Pour un test : impose le dessin de l'élan (null : le choix de l'éditeur).</summary>
        public static bool? TraitsImposes;

        /// <summary>
        /// Vrai : l'élan se dessine comme avant (deux traits blancs aux épaules, provisoires) au lieu de VueElan (traits de
        /// vitesse autour du corps et poussière aux pieds). Froggy ▸ Course ▸ Traits d'élan provisoires.
        /// </summary>
        public static bool TraitsProvisoires
        {
            get
            {
                if (TraitsImposes.HasValue) return TraitsImposes.Value;
#if UNITY_EDITOR
                return UnityEditor.EditorPrefs.GetBool(CleTraits, false);
#else
                return false;
#endif
            }
            set
            {
#if UNITY_EDITOR
                UnityEditor.EditorPrefs.SetBool(CleTraits, value);
#endif
            }
        }
    }
}
