using System.Collections.Generic;
using UnityEngine;

namespace Froggy.Especes
{
    /// <summary>
    /// Les modèles 3D des espèces : les modèles Meshy armés du squelette de Froggy P (Tools/blender/especes_squelette.py),
    /// rangés en Assets/Froggy/Personnages/&lt;Espèce&gt;/Froggy_&lt;Espèce&gt;_Modele.fbx et importés en humanoïde. Depuis le
    /// 11 décembre 2026, chacun a ses propres gestes (Tools/blender/especes_animations.py, son caractère :
    /// Docs/Design/CARACTERES.md), rangés dans &lt;Espèce&gt;/Gestes/ ; le modèle affiché est alors celui de son repos, qui porte
    /// la forme « Gorge ». Les gestes de Froggy P restent commutables (VersionEspeces.GestesP). FroggyApparence les affiche. Froggy a
    /// le sien depuis le 11 décembre 2026 (refaite dans le style des espèces) ; Froggy ▸ Espèces ▸ Froggy P (ancienne
    /// Froggy) lui rend le modèle du menu de debug (P par défaut). La fiche se refait par le menu
    /// Froggy ▸ Espèces ▸ Brancher les modèles, et se lit par Resources (Personnages/Resources/ModelesEspeces.asset).
    /// </summary>
    public sealed class ModelesEspeces : ScriptableObject
    {
        [System.Serializable]
        public class Modele
        {
            public Espece espece;
            [Tooltip("Racine du FBX de l'espèce (Personnages/<Espèce>/Froggy_<Espèce>_Modele.fbx), en humanoïde.")]
            public GameObject modele;
            [Tooltip("Ses gestes : les siens (Personnages/<Espèce>/<Espèce>.controller, son caractère), ou ceux de Froggy P " +
                     "s'il n'en a pas.")]
            public RuntimeAnimatorController animateur;
            [Tooltip("Les gestes de Froggy P (FroggyP.controller), pour comparer : Froggy ▸ Espèces ▸ Gestes de Froggy P.")]
            public RuntimeAnimatorController gestesP;
            [Tooltip("Rotation autour de la verticale, en degrés, si l'avant du modèle n'est pas celui du joueur.")]
            public float lacet;
        }

        /// <summary>Chemin de la fiche pour Resources.Load.</summary>
        public const string Chemin = "ModelesEspeces";
        /// <summary>Nom de l'objet qui porte le contour (coque retournée) dans chaque modèle.</summary>
        public const string NomContour = "Contour";

        public List<Modele> modeles = new List<Modele>();

        private static ModelesEspeces charges;
        private static bool cherches;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Oublier()
        {
            charges = null;   // sans rechargement de domaine, une fiche refaite entre deux parties serait ignorée
            cherches = false;
        }

        /// <summary>La fiche du jeu (null si elle manque : chaque espèce garde alors Froggy P teinte).</summary>
        public static ModelesEspeces Actuels
        {
            get
            {
                if (!cherches || charges == null)
                {
                    charges = Resources.Load<ModelesEspeces>(Chemin);
                    cherches = true;
                }
                return charges;
            }
        }

        /// <summary>Le modèle de cette espèce, ou null (Froggy, ou espèce sans modèle).</summary>
        public Modele Pour(Espece espece)
        {
            foreach (var m in modeles)
                if (m != null && m.espece == espece && m.modele != null)
                    return m;
            return null;
        }
    }
}
