namespace Froggy.Personnages
{
    /// <summary>
    /// Les effets visuels du dash (11 décembre 2026, demandés par Florent), un par un, pour les essayer et les comparer
    /// en jeu (garde-fou 7). Le choix vaut pour cet éditeur (EditorPrefs, gardé d'une session à l'autre) et sert dès le
    /// dash suivant ; un build joue les valeurs par défaut. Menu Froggy ▸ Dash ▸ Effets.
    /// - Poussière au départ, images rémanentes, traits de vitesse, dérapage à l'arrivée (VueDash) ;
    /// - Impact au choc : le retour de la torgnole (gel, éclair, étoile, secousse, poussière) et, pour deux Froggy
    ///   assommées, les étoiles qui tournent au-dessus de leur tête (décoché : le choc d'avant, sans effet, avec les
    ///   petites sphères jaunes provisoires).
    /// Tout décocher rend le dash d'avant. L'étoile, la poussière et les étoiles qui tournent du choc suivent aussi
    /// Froggy ▸ Personnages ▸ Torgnole cartoon.
    /// </summary>
    public static class VersionDash
    {
        public const bool DefautDepart = true, DefautRemanentes = true, DefautTraits = true, DefautArrivee = true,
            DefautImpact = true;

        public static bool Depart { get => Lire("depart", DefautDepart); set => Ecrire("depart", value); }
        public static bool Remanentes { get => Lire("remanentes", DefautRemanentes); set => Ecrire("remanentes", value); }
        public static bool Traits { get => Lire("traits", DefautTraits); set => Ecrire("traits", value); }
        public static bool Arrivee { get => Lire("arrivee", DefautArrivee); set => Ecrire("arrivee", value); }
        public static bool Impact { get => Lire("impact", DefautImpact); set => Ecrire("impact", value); }

        private static bool Lire(string cle, bool defaut)
        {
#if UNITY_EDITOR
            return UnityEditor.EditorPrefs.GetBool("Froggy.Dash." + cle, defaut);
#else
            return defaut;
#endif
        }

        private static void Ecrire(string cle, bool valeur)
        {
#if UNITY_EDITOR
            UnityEditor.EditorPrefs.SetBool("Froggy.Dash." + cle, valeur);
#endif
        }
    }
}
