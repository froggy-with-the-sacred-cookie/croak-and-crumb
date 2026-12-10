using System.Collections.Generic;
using System.IO;
using System.Linq;
using Froggy.Especes;
using UnityEditor;
using UnityEngine;

namespace Froggy.Outils
{
    /// <summary>
    /// Menu Froggy ▸ Espèces : brancher les modèles des espèces (fiche ModelesEspeces, lue en jeu par FroggyApparence),
    /// et basculer vers la version d'avant (Froggy P teinte) ou sans contour, pour comparer (VersionEspeces).
    /// </summary>
    public static class MenuEspeces
    {
        public const string Fiche = "Assets/Froggy/Personnages/Resources/ModelesEspeces.asset";
        public const string ControleurP = "Assets/Froggy/Personnages/FroggyP/FroggyP.controller";
        private const string MenuP = "Froggy/Espèces/Froggy P teinte (version provisoire)";
        private const string MenuContour = "Froggy/Espèces/Sans contour";

        /// <summary>Le FBX attendu d'une espèce (rangé par Tools/blender/especes_squelette.py, puis copié ici).</summary>
        public static string CheminModele(Espece e) => $"{ImportPersonnagesFroggy.Dossier}{e}/Froggy_{e}_Modele.fbx";

        /// <summary>Refait la fiche : un modèle par espèce qui a son FBX, avec les gestes de Froggy P.</summary>
        [MenuItem("Froggy/Espèces/Brancher les modèles")]
        public static string Brancher()
        {
            var controleur = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControleurP);
            var trouves = new List<(Espece, GameObject)>();
            var manquants = new List<string>();
            foreach (var f in ContenuEspeces.Toutes)
            {
                if (f.Espece == Espece.Froggy) continue;
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(CheminModele(f.Espece));
                if (go != null) trouves.Add((f.Espece, go));
                else manquants.Add(f.Nom);
            }
            var fiche = AssetDatabase.LoadAssetAtPath<ModelesEspeces>(Fiche);
            if (fiche == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Fiche));
                fiche = ScriptableObject.CreateInstance<ModelesEspeces>();
                AssetDatabase.CreateAsset(fiche, Fiche);
                fiche = AssetDatabase.LoadAssetAtPath<ModelesEspeces>(Fiche);
            }
            var so = new SerializedObject(fiche);
            var liste = so.FindProperty("modeles");
            liste.arraySize = trouves.Count;
            for (int i = 0; i < trouves.Count; i++)
            {
                var el = liste.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("espece").enumValueIndex = (int)trouves[i].Item1;
                el.FindPropertyRelative("modele").objectReferenceValue = trouves[i].Item2;
                el.FindPropertyRelative("animateur").objectReferenceValue = controleur;
                el.FindPropertyRelative("lacet").floatValue = 0f;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(fiche);
            string rapport = $"[Espèces] {trouves.Count} modèles branchés ({string.Join(", ", trouves.Select(t => t.Item1))})"
                             + (controleur == null ? " ; contrôleur de Froggy P introuvable" : "")
                             + (manquants.Count > 0 ? " ; sans modèle : " + string.Join(", ", manquants) : "");
            Debug.Log(rapport);
            return rapport;
        }

        [MenuItem(MenuP)]
        private static void BasculerP() => VersionEspeces.PTeinte = !VersionEspeces.PTeinte;

        [MenuItem(MenuP, true)]
        private static bool CocherP()
        {
            Menu.SetChecked(MenuP, VersionEspeces.PTeinte);
            return true;
        }

        [MenuItem(MenuContour)]
        private static void BasculerContour() => VersionEspeces.SansContour = !VersionEspeces.SansContour;

        [MenuItem(MenuContour, true)]
        private static bool CocherContour()
        {
            Menu.SetChecked(MenuContour, VersionEspeces.SansContour);
            return true;
        }
    }
}
