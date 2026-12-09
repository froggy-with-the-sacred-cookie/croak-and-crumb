using UnityEditor;
using UnityEditor.SceneManagement;

namespace Froggy.Outils
{
    /// <summary>
    /// Play sur la partie complète (Partie_JardinJaponais) démarre au menu, comme le jeu : accueil, puis « Solo » ou un
    /// salon. Ailleurs (scènes de test des postes, vitrines), Play lance la scène ouverte, comme avant. « Jouer ici » (F5)
    /// lance toujours la scène ouverte. Se coupe par le menu Froggy ▸ Partie complète : démarrer au menu (réglage de
    /// cette machine, EditorPrefs). Passe par EditorSceneManager.playModeStartScene.
    /// </summary>
    [InitializeOnLoad]
    public static class DemarrerAuMenu
    {
        public const string Chemin = "Froggy/Partie complète : démarrer au menu";
        public const string SceneMenu = "Assets/Froggy/Scenes/Menu.unity";
        public const string ScenePartie = "Assets/Froggy/Scenes/Partie_JardinJaponais.unity";
        private const string Cle = "Froggy.demarrerAuMenu";

        public static bool Actif
        {
            get => EditorPrefs.GetBool(Cle, true);
            set { EditorPrefs.SetBool(Cle, value); Appliquer(); }
        }

        static DemarrerAuMenu()
        {
            EditorSceneManager.activeSceneChangedInEditMode += (_, __) => Appliquer();
            EditorSceneManager.sceneOpened += (_, __) => Appliquer();
            EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.EnteredEditMode) Appliquer(); };
            EditorApplication.delayCall += Appliquer;
        }

        /// <summary>Vrai : Play sur cette scène active démarre au menu.</summary>
        public static bool AuMenu(string sceneActive, bool actif) => actif && sceneActive == ScenePartie;

        /// <summary>Remet la scène de départ de Play d'après la scène active et le réglage.</summary>
        public static void Appliquer()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            EditorSceneManager.playModeStartScene = AuMenu(EditorSceneManager.GetActiveScene().path, Actif)
                ? AssetDatabase.LoadAssetAtPath<SceneAsset>(SceneMenu) : null;
        }

        /// <summary>Pour la prochaine partie seulement : jouer la scène ouverte (Jouer ici). Remis au retour à l'éditeur.</summary>
        public static void Suspendre() => EditorSceneManager.playModeStartScene = null;

        [MenuItem(Chemin, false, 2)]
        private static void Basculer() => Actif = !Actif;

        [MenuItem(Chemin, true)]
        private static bool Cocher()
        {
            Menu.SetChecked(Chemin, Actif);
            return true;
        }
    }
}
