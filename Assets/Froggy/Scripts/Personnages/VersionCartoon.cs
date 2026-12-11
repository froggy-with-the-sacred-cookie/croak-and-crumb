namespace Froggy.Personnages
{
    /// <summary>
    /// Les éléments cartoon de la torgnole (11 décembre 2026, demandés par Florent, TODOLIST § 2), un par un, pour les
    /// essayer et les comparer en jeu (garde-fou 7). Le choix vaut pour cet éditeur (EditorPrefs, gardé d'une session à
    /// l'autre) et sert dès le coup suivant ; un build joue les valeurs par défaut. Menu Froggy ▸ Personnages ▸ Torgnole
    /// cartoon. Rien de tout ça avec la Torgnole (avant).
    /// - Étoile d'impact : une étoile dessinée à la place de l'anneau de l'éclat (décochée : l'anneau d'avant) ;
    /// - Étoiles qui tournent : au-dessus de la tête de la cible, une seconde ;
    /// - Traits de vitesse : sur le bras du frappeur, de la fin de l'armée au contact ;
    /// - Poussière : sous les pieds de la cible, quand elle recule ;
    /// - Onomatopée : « PAF ! » qui saute de l'impact, coupée par défaut (« à garder en option »).
    /// </summary>
    public static class VersionCartoon
    {
        public const bool DefautEtoile = true, DefautEtourdi = true, DefautTraits = true, DefautPoussiere = true,
            DefautOnomatopee = false;

        public static bool Etoile { get => Lire("etoile", DefautEtoile); set => Ecrire("etoile", value); }
        public static bool Etourdi { get => Lire("etourdi", DefautEtourdi); set => Ecrire("etourdi", value); }
        public static bool Traits { get => Lire("traits", DefautTraits); set => Ecrire("traits", value); }
        public static bool Poussiere { get => Lire("poussiere", DefautPoussiere); set => Ecrire("poussiere", value); }
        public static bool Onomatopee { get => Lire("onomatopee", DefautOnomatopee); set => Ecrire("onomatopee", value); }

        private static bool Lire(string cle, bool defaut)
        {
#if UNITY_EDITOR
            return UnityEditor.EditorPrefs.GetBool("Froggy.Cartoon." + cle, defaut);
#else
            return defaut;
#endif
        }

        private static void Ecrire(string cle, bool valeur)
        {
#if UNITY_EDITOR
            UnityEditor.EditorPrefs.SetBool("Froggy.Cartoon." + cle, valeur);
#endif
        }
    }
}
