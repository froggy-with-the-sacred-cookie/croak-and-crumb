using Froggy.Arene;
using Froggy.Interface;
using Froggy.Personnages;
using Froggy.Regles;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Le repérage des autres joueurs (11 décembre 2026, choix de Florent, TODOLIST section 4) : contour à la couleur du
    /// joueur, silhouette derrière le décor, étiquettes plus lointaines et flèches au bord de l'écran. La version
    /// (VersionReperage) est imposée : un test ne dépend jamais de la coche de l'éditeur.
    /// </summary>
    public class ReperageTests
    {
        private Scene scene;

        [SetUp]
        public void Preparer() => VersionReperage.Imposee = false;

        [TearDown]
        public void Ranger()
        {
            VersionReperage.Imposee = null;
            if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
        }

        [Test]
        public void SeuleLaFroggyDeCeJoueurEtLesCamoufleesEchappentAuMarquage()
        {
            Assert.IsTrue(ReglesReperage.Marquer(false, false, 1f), "une rivale à découvert");
            Assert.IsFalse(ReglesReperage.Marquer(true, false, 1f), "la Froggy de ce joueur");
            Assert.IsFalse(ReglesReperage.Marquer(false, true, 1f), "une camouflée");
            Assert.IsFalse(ReglesReperage.Marquer(false, false, .6f), "un camouflage qui s'efface encore");
        }

        [Test]
        public void UneRivaleCamoufleeNaPasDEtiquetteUneAllieeSi()
        {
            Assert.IsTrue(ReglesReperage.Etiqueter(false, false));
            Assert.IsFalse(ReglesReperage.Etiqueter(true, false));
            Assert.IsTrue(ReglesReperage.Etiqueter(true, true));
        }

        [TestCase(2.2f)]
        [TestCase(10f)]
        [TestCase(40f)]
        public void LeContourGardeLaMemeLargeurALEcran(float profondeur)
        {
            float focale = 1f / Mathf.Tan(25f * Mathf.Deg2Rad);   // champ de 50°, celui de la caméra de partie
            float hauteurEcran = 2f * profondeur / focale;          // en mètres, à cette profondeur
            float pixels = ReglesReperage.Pousse(profondeur, focale) / hauteurEcran * 1080f;
            Assert.That(pixels, Is.EqualTo(ReglesReperage.LargeurContour * 1080f).Within(.05f));
            Assert.That(pixels, Is.GreaterThanOrEqualTo(4f), "assez épais pour se voir sur l'herbe (2,8 px jugés trop fins)");
        }

        [Test]
        public void LeContourNeGrossitPlusTresLoin()
        {
            Assert.That(ReglesReperage.Pousse(500f, 2.14f), Is.EqualTo(ReglesReperage.LargeurMax));
        }

        [Test]
        public void LesEtiquettesPortentPlusLoinQuAvant()
        {
            Assert.That(ReglesReperage.Portee(true), Is.EqualTo(30f));
            Assert.That(ReglesReperage.Portee(false), Is.GreaterThanOrEqualTo(76f), "toute l'arène du jardin (76 × 56 m)");
            Assert.That(ReglesReperage.Echelle(5f), Is.EqualTo(1f));
            Assert.That(ReglesReperage.Echelle(80f), Is.EqualTo(.67f).Within(1e-4f));
        }

        [Test]
        public void LesMateriauxSontDansLeBuildEtLesShadersCompilent()
        {
            foreach (string nom in new[] { "ContourJoueur", "SilhouetteJoueur" })
            {
                var m = Resources.Load<Material>("Reperage/" + nom);
                Assert.IsNotNull(m, nom + " dans Resources/Reperage");
                Assert.AreEqual("Froggy/" + nom, m.shader.name);
                Assert.IsFalse(ShaderUtil.ShaderHasError(m.shader), nom + " compile");
            }
        }

        [Test]
        public void UneRivaleRecoitSonContourASaCouleurPasLaFroggyDeCeJoueur()
        {
            scene = EditorSceneManager.NewPreviewScene();
            var modele = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Froggy/Personnages/Froggy/Froggy_Froggy_Modele.fbx");
            Assert.IsNotNull(modele);

            FroggyApparence rivale = Froggy("Rivale", 2, modele, false);
            FroggyApparence moi = Froggy("Moi", 1, modele, true);
            var objet = new GameObject("Repérage");
            SceneManager.MoveGameObjectToScene(objet, scene);
            var reperage = objet.AddComponent<ReperageJoueurs>();
            try
            {
                Rechercher(reperage, rivale, moi);
                reperage.MettreAJourTout();

                Assert.IsTrue(reperage.Marquee(rivale), "la rivale est marquée");
                Assert.IsFalse(reperage.Marquee(moi), "la Froggy de ce joueur ne l'est pas");
                Transform d = Double(rivale.transform);
                Assert.IsNotNull(d);
                var rendu = d.GetComponent<SkinnedMeshRenderer>();
                Assert.AreEqual(3, rendu.sharedMaterials.Length, "contour, encre et silhouette");
                Color attendue = RepereArene.Couleur(RepereArene.Sorte.Joueur, 2);
                Color posee = rendu.sharedMaterials[0].GetColor("_BaseColor");
                Assert.That(((Vector4)posee - (Vector4)attendue).magnitude, Is.LessThan(1e-3f), "la couleur du joueur 2");
                Assert.AreEqual(-1f, rendu.sharedMaterials[0].GetFloat("_Sens"), "la coque des espèces est retournée");

                VersionReperage.Imposee = true;   // tout comme avant
                reperage.MettreAJourTout();
                Assert.IsFalse(reperage.Marquee(rivale), "les bascules coupent le repérage");
            }
            finally
            {
                Object.DestroyImmediate(objet);
            }
        }

        // une Froggy minimale : son numéro de partie, son PlayerInput (allumé : celle de ce joueur), le modèle des espèces
        private FroggyApparence Froggy(string nom, int joueur, GameObject modele, bool locale)
        {
            var racine = new GameObject(nom);
            SceneManager.MoveGameObjectToScene(racine, scene);
            var apparence = racine.AddComponent<FroggyApparence>();
            racine.GetComponent<PlayerInput>().enabled = locale;
            racine.AddComponent<PorteurCookies>().Numeroter(joueur);
            var habit = (GameObject)Object.Instantiate(modele, racine.transform);
            habit.name = "Froggy";
            return apparence;
        }

        // FindObjectsByType ne voit pas une scène d'aperçu : les Froggy sont données à la main
        private static void Rechercher(ReperageJoueurs reperage, params FroggyApparence[] froggys) => reperage.Suivre(froggys);

        private static Transform Double(Transform racine)
        {
            foreach (var t in racine.GetComponentsInChildren<Transform>(true))
                if (t.name == ReperageJoueurs.NomDouble) return t;
            return null;
        }
    }
}
