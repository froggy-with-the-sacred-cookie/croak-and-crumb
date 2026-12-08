namespace Froggy.Audio
{
    /// <summary>
    /// La version des sons qui joue (garde-fou 7 : l'ancienne reste commutable pour comparer). Par défaut, les effets
    /// et la musique ElevenLabs choisis par Florent les 6 et 8 décembre 2026 ; cochés dans le menu
    /// Froggy ▸ Sons d'avant (Sound Forge), les effets de Pauline (Froggy_Sons) ou la musique en couches du thème A
    /// (ReglagesMusique). Le choix vaut pour cet éditeur (EditorPrefs, gardé d'une session à l'autre) et s'applique
    /// tout de suite, même en pleine partie. Un build joue la version ElevenLabs.
    /// </summary>
    public static class VersionSons
    {
        private const string CleEffets = "Froggy.Sons.effetsAvant";
        private const string CleMusique = "Froggy.Sons.musiqueAvant";

        /// <summary>Vrai : les effets de Pauline (Sound Forge) au lieu des effets ElevenLabs.</summary>
        public static bool EffetsAvant
        {
            get => Lire(CleEffets);
            set
            {
                Ecrire(CleEffets, value);
                if (SonsPartie.Actif != null) SonsPartie.Actif.Recharger();
            }
        }

        /// <summary>Vrai : la musique en couches (Sound Forge) au lieu des morceaux ElevenLabs.</summary>
        public static bool MusiqueAvant
        {
            get => Lire(CleMusique);
            set
            {
                Ecrire(CleMusique, value);
                if (MusiqueJeu.Actuelle != null) MusiqueJeu.Actuelle.ChangerDeVersion();
            }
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
