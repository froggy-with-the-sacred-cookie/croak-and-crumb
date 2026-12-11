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
    /// et basculer vers la version d'avant (Froggy P teinte), sans contour, ou l'ancienne Froggy (P) pour l'espèce Froggy,
    /// pour comparer (VersionEspeces). Depuis le 11 décembre 2026, Froggy a aussi son modèle (refaite dans le style des
    /// autres espèces), et chaque espèce ses propres gestes (son caractère, Docs/Design/CARACTERES.md) : les FBX de
    /// Tools/blender/especes_animations.py rangés dans Personnages/&lt;Espèce&gt;/Gestes/, dont Brancher fait le contrôleur
    /// Personnages/&lt;Espèce&gt;/&lt;Espèce&gt;.controller ; les gestes de P reviennent par Froggy ▸ Espèces ▸ Gestes de Froggy P.
    /// </summary>
    public static class MenuEspeces
    {
        public const string Fiche = "Assets/Froggy/Personnages/Resources/ModelesEspeces.asset";
        public const string ControleurP = "Assets/Froggy/Personnages/FroggyP/FroggyP.controller";
        private const string MenuP = "Froggy/Espèces/Froggy P teinte (version provisoire)";
        private const string MenuContour = "Froggy/Espèces/Sans contour";
        private const string MenuFroggyP = "Froggy/Espèces/Froggy P (ancienne Froggy)";
        private const string MenuGestesP = "Froggy/Espèces/Gestes de Froggy P";

        /// <summary>Le FBX attendu d'une espèce (rangé par Tools/blender/especes_squelette.py, puis copié ici).</summary>
        public static string CheminModele(Espece e) => $"{ImportPersonnagesFroggy.Dossier}{e}/Froggy_{e}_Modele.fbx";

        /// <summary>Le dossier des gestes propres d'une espèce (Froggy_&lt;Espèce&gt;_&lt;Clip&gt;.fbx).</summary>
        public static string CheminGestes(Espece e) => $"{ImportPersonnagesFroggy.Dossier}{e}/Gestes";

        /// <summary>Le contrôleur de ses gestes propres.</summary>
        public static string CheminControleur(Espece e) => $"{ImportPersonnagesFroggy.Dossier}{e}/{e}.controller";

        /// <summary>
        /// Refait la fiche : un modèle par espèce qui a son FBX, avec ses propres gestes s'il en a (son contrôleur est
        /// refait, le modèle affiché devient celui de son repos, qui porte la forme « Gorge »), sinon ceux de Froggy P.
        /// </summary>
        [MenuItem("Froggy/Espèces/Brancher les modèles")]
        public static string Brancher()
        {
            var controleur = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControleurP);
            var trouves = new List<(Espece, GameObject, RuntimeAnimatorController)>();
            var manquants = new List<string>();
            var avecGestes = new List<string>();
            foreach (var f in ContenuEspeces.Toutes)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(CheminModele(f.Espece));
                RuntimeAnimatorController propres = null;
                if (AssetDatabase.IsValidFolder(CheminGestes(f.Espece)))
                {
                    var clips = PersonnagesFroggy.Clips(CheminGestes(f.Espece), out GameObject repos);
                    if (repos != null && clips.ContainsKey("Repos"))
                    {
                        propres = PersonnagesFroggy.Controleur(CheminControleur(f.Espece), clips);
                        go = repos;
                        avecGestes.Add($"{f.Nom} ({clips.Count} gestes)");
                    }
                }
                if (go != null) trouves.Add((f.Espece, go, propres != null ? propres : controleur));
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
                el.FindPropertyRelative("animateur").objectReferenceValue = trouves[i].Item3;
                el.FindPropertyRelative("gestesP").objectReferenceValue = controleur;
                el.FindPropertyRelative("lacet").floatValue = 0f;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(fiche);
            string rapport = $"[Espèces] {trouves.Count} modèles branchés ({string.Join(", ", trouves.Select(t => t.Item1))})"
                             + (avecGestes.Count > 0 ? " ; gestes propres : " + string.Join(", ", avecGestes) : "")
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

        [MenuItem(MenuFroggyP)]
        private static void BasculerFroggyP() => VersionEspeces.FroggyP = !VersionEspeces.FroggyP;

        [MenuItem(MenuFroggyP, true)]
        private static bool CocherFroggyP()
        {
            Menu.SetChecked(MenuFroggyP, VersionEspeces.FroggyP);
            return true;
        }

        [MenuItem(MenuGestesP)]
        private static void BasculerGestesP() => VersionEspeces.GestesP = !VersionEspeces.GestesP;

        [MenuItem(MenuGestesP, true)]
        private static bool CocherGestesP()
        {
            Menu.SetChecked(MenuGestesP, VersionEspeces.GestesP);
            return true;
        }
    }
}
