namespace Froggy.Especes
{
    /// <summary>
    /// L'habit des espèces (garde-fou 7 : l'ancienne version reste commutable pour comparer). Par défaut, les modèles
    /// Meshy armés (ModelesEspeces), avec leur contour et leurs propres gestes. Cochés dans le menu Froggy ▸ Espèces :
    /// Froggy P teinte à la couleur de l'espèce (la version provisoire du 9 décembre 2026), les modèles sans contour, ou
    /// les gestes de Froggy P au lieu des leurs. Le choix vaut pour
    /// cet éditeur (EditorPrefs, gardé d'une session à l'autre) et s'applique tout de suite, même en pleine partie.
    /// Un build joue les modèles Meshy avec contour.
    /// </summary>
    public static class VersionEspeces
    {
        private const string CleP = "Froggy.Especes.pTeinte";
        private const string CleContour = "Froggy.Especes.sansContour";
        private const string CleFroggyP = "Froggy.Especes.froggyP";
        private const string CleGestesP = "Froggy.Especes.gestesP";

        /// <summary>Levé quand une bascule change : les Froggy affichées se rhabillent.</summary>
        public static event System.Action Change;

        /// <summary>Vrai : Froggy P teinte à la couleur de l'espèce, au lieu de son modèle.</summary>
        public static bool PTeinte
        {
            get => Lire(CleP);
            set { Ecrire(CleP, value); Change?.Invoke(); }
        }

        /// <summary>Vrai : les modèles des espèces sans leur contour.</summary>
        public static bool SansContour
        {
            get => Lire(CleContour);
            set { Ecrire(CleContour, value); Change?.Invoke(); }
        }

        /// <summary>
        /// Vrai : l'espèce Froggy garde Froggy P (ou le modèle du menu de debug), au lieu de la Froggy refaite dans le
        /// style des autres espèces (11 décembre 2026).
        /// </summary>
        public static bool FroggyP
        {
            get => Lire(CleFroggyP);
            set { Ecrire(CleFroggyP, value); Change?.Invoke(); }
        }

        /// <summary>
        /// Vrai : les espèces jouent les gestes de Froggy P (rejoués sur leur corps), au lieu des leurs (leur caractère,
        /// 11 décembre 2026).
        /// </summary>
        public static bool GestesP
        {
            get => Lire(CleGestesP);
            set { Ecrire(CleGestesP, value); Change?.Invoke(); }
        }

        private static bool Lire(string cle)
        {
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
