using System.IO;
using System.Linq;
using Froggy.Objets;
using Froggy.Socle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Froggy.Outils
{
    /// <summary>
    /// L'arène de la partie et ses objets (8 décembre 2026, demande de Florent : arène plus grande, cookies et objets au
    /// hasard, un modèle 3D par objet) :
    /// - Froggy ▸ Arène ▸ Petite vitrine (avant) : la bascule de ChoixArene (l'arène de 76 × 56 m par défaut) ;
    /// - Froggy ▸ Arène ▸ Brancher l'arène dans la partie : le décor de la partie complète suit ChoixArene, et l'arène est
    ///   dans les Build Settings (le salon en ligne la charge par son nom) ;
    /// - Froggy ▸ Arène ▸ Modèles 3D des objets : un préfabriqué par FBX de Tools/blender/objets_jardin.py, branché sur
    ///   la fiche de son objet (FicheObjet.modele).
    /// La scène de l'arène se construit par Froggy ▸ Vitrine du jardin japonais ▸ Arène de jeu : tout construire.
    /// </summary>
    public static class ArenePartie
    {
        private const string MenuPetite = "Froggy/Arène/Petite vitrine (avant)";
        private const string ScenePartie = "Assets/Froggy/Scenes/Partie_JardinJaponais.unity";
        private const string Sources = "Assets/Froggy/Prefabs/Objets/Sources";
        private const string Prefabs = "Assets/Froggy/Prefabs/Objets";
        private const string Materiau = "Assets/Froggy/Materials/CouleurSommet.mat";
        private const string Fiches = "Assets/Froggy/Postes/4_ObjetsCapacites/Objets";

        /// <summary>Le FBX de chaque fiche d'objet (nom du fichier de la fiche → modèle).</summary>
        public static readonly (string fiche, string modele)[] Modeles =
        {
            ("GelEclair", "Objet_GelEclair"),
            ("SuperCroassement", "Objet_SuperCroassement"),
            ("CamouflageCameleon", "Objet_Camouflage"),
        };

        [MenuItem(MenuPetite, false, 0)]
        private static void BasculerPetite()
        {
            ChoixArene.PetiteVitrineAvant = !ChoixArene.PetiteVitrineAvant;
            Debug.Log($"[Arène] La partie se joue maintenant dans {ChoixArene.Scene}.");
        }

        [MenuItem(MenuPetite, true)]
        private static bool BasculerPetiteValide()
        {
            Menu.SetChecked(MenuPetite, ChoixArene.PetiteVitrineAvant);
            return true;
        }

        [MenuItem("Froggy/Arène/Brancher l'arène dans la partie", false, 20)]
        public static void Brancher()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Arène] Une partie tourne : rien n'est touché."); return; }
            if (!File.Exists(ChoixArene.Arene)) { Debug.LogError($"[Arène] {ChoixArene.Arene} n'existe pas : la construire d'abord."); return; }

            // dans les Build Settings, juste après la petite vitrine
            var scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(s => s.path == ChoixArene.Arene))
            {
                int i = scenes.FindIndex(s => s.path == ChoixArene.PetiteVitrine);
                scenes.Insert(i >= 0 ? i + 1 : scenes.Count, new EditorBuildSettingsScene(ChoixArene.Arene, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }

            // le décor de la partie complète suit le choix d'arène
            var active = EditorSceneManager.GetActiveScene();
            bool ouverte = active.path == ScenePartie;
            if (!ouverte && active.isDirty) { Debug.LogWarning($"[Arène] {active.path} a des modifications non enregistrées : rien n'est touché."); return; }
            var precedente = active.path;
            var scene = ouverte ? active : EditorSceneManager.OpenScene(ScenePartie, OpenSceneMode.Single);
            try
            {
                var decor = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<DecorDeTest>(true)).FirstOrDefault();
                if (decor == null) { Debug.LogError("[Arène] Pas de DecorDeTest dans la partie complète."); return; }
                var so = new SerializedObject(decor);
                so.FindProperty("areneDeLaPartie").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"[Arène] La partie complète charge l'arène choisie ({ChoixArene.Scene}) ; arène dans les Build Settings.");
            }
            finally
            {
                if (!ouverte && !string.IsNullOrEmpty(precedente)) EditorSceneManager.OpenScene(precedente, OpenSceneMode.Single);
            }
        }

        [MenuItem("Froggy/Arène/Modèles 3D des objets", false, 21)]
        public static void BrancherModeles()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Arène] Une partie tourne : rien n'est touché."); return; }
            var materiau = AssetDatabase.LoadAssetAtPath<Material>(Materiau);
            var faits = new System.Collections.Generic.List<string>();
            foreach (var (nomFiche, nomModele) in Modeles)
            {
                var fbx = $"{Sources}/{nomModele}.fbx";
                var importeur = AssetImporter.GetAtPath(fbx) as ModelImporter;
                if (importeur == null) { Debug.LogError($"[Arène] {fbx} manque : lancer Tools/blender/objets_jardin.py."); continue; }
                if (importeur.materialImportMode != ModelImporterMaterialImportMode.None || importeur.importAnimation)
                {
                    importeur.materialImportMode = ModelImporterMaterialImportMode.None;   // le matériau du kit, posé ci-dessous
                    importeur.importAnimation = false;
                    importeur.SaveAndReimport();
                }
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                var cible = $"{Prefabs}/{nomModele}.prefab";

                // une racine droite, le FBX dessous (il garde la rotation de l'import de Blender) : on le fait tourner
                // autour de l'axe vertical sans le coucher
                var racine = new GameObject(nomModele);
                var modele = (GameObject)PrefabUtility.InstantiatePrefab(source, racine.transform);
                foreach (var r in modele.GetComponentsInChildren<Renderer>())
                {
                    r.sharedMaterials = Enumerable.Repeat(materiau, r.sharedMaterials.Length).ToArray();
                    r.shadowCastingMode = ShadowCastingMode.On;
                }
                var prefab = PrefabUtility.SaveAsPrefabAsset(racine, cible);
                Object.DestroyImmediate(racine);

                var fiche = AssetDatabase.LoadAssetAtPath<FicheObjet>($"{Fiches}/{nomFiche}.asset");
                if (fiche == null) { Debug.LogError($"[Arène] Fiche {nomFiche} introuvable."); continue; }
                var so = new SerializedObject(fiche);
                so.FindProperty("modele").objectReferenceValue = prefab;
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssetIfDirty(fiche);
                faits.Add($"{nomFiche} → {nomModele}");
            }
            Debug.Log($"[Arène] Modèles des objets branchés : {string.Join(", ", faits)}.");
        }
    }
}
