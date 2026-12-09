namespace Froggy.Socle
{
    /// <summary>
    /// L'arène où se joue une partie (8 décembre 2026, Florent : « la carte est bien trop petite ») : par défaut l'arène
    /// du jardin, 76 × 56 m (Vitrine_JardinJaponais_Arene, Tools/blender/vitrine_jardin.py VITRINE=arene) ; cochée dans
    /// le menu Froggy ▸ Arène ▸ Petite vitrine (avant), l'ancienne vitrine de 36 × 28 m (garde-fou 7 : l'ancienne reste
    /// commutable pour comparer). Le choix vaut pour cet éditeur (EditorPrefs) et pour la partie suivante ; un build joue
    /// l'arène. En ligne, l'hôte et les joueurs doivent avoir le même choix.
    /// La partie complète, le salon en ligne et les scènes de test des postes suivent ce choix (8 décembre 2026 : la
    /// petite vitrine est rangée dans Scenes/Archives et sort du build ; en ligne, seule l'arène se charge).
    /// </summary>
    public static class ChoixArene
    {
        public const string Arene = "Assets/Froggy/Scenes/Vitrine_JardinJaponais_Arene.unity";
        public const string PetiteVitrine = "Assets/Froggy/Scenes/Archives/Vitrine_JardinJaponais.unity";
        private const string Cle = "Froggy.Arene.petiteVitrine";

        /// <summary>Vrai : la petite vitrine d'avant au lieu de l'arène.</summary>
        public static bool PetiteVitrineAvant
        {
            get
            {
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

        /// <summary>Le chemin de la scène de l'arène choisie.</summary>
        public static string Scene => PetiteVitrineAvant ? PetiteVitrine : Arene;

        /// <summary>Son nom (sans dossier ni extension), pour un chargement par nom (FishNet).</summary>
        public static string NomScene => System.IO.Path.GetFileNameWithoutExtension(Scene);
    }
}
