using Froggy.Deplacement;
using Froggy.Template;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// La montée de marche de DeplacementWow (9 décembre 2026). Avant elle, une pierre de gué qui dépassait du sol de 5 cm
    /// arrêtait Froggy net, et parfois dès 2 cm (mesuré : vitesse 0 contre la pierre). Une vraie pierre du kit,
    /// dans une scène physique à part, à 30, 60 et 144 pas par seconde : franchie en marchant, sans saut et sans perdre de
    /// vitesse ; un rebord trop haut, un mur et le réglage à 0 arrêtent toujours ; le sol plat ne fait pas sautiller.
    /// Les pierres de gué ont un collider convexe : en maillage, la boîte accrochait ses arêtes internes et restait
    /// coincée sur le dessus (mesuré : 22 à 34 passages sur 42, contre 42 sur 42 en convexe).
    /// </summary>
    public class MarcheTests
    {
        private const string Pierre = "Assets/Froggy/Prefabs/JardinJaponais/PierreGue_1.prefab";
        private const float HauteurPierre = 0.152f;   // le dessus du modèle, pivot au sol

        private TemplateMovementSettings course;
        private ReglagesWow wow;
        private Scene scene;

        [SetUp]
        public void Preparer()
        {
            course = ScriptableObject.CreateInstance<TemplateMovementSettings>();
            wow = ScriptableObject.CreateInstance<ReglagesWow>();
        }

        [TearDown]
        public void Ranger()
        {
            if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
            Object.DestroyImmediate(course);
            Object.DestroyImmediate(wow);
        }

        [TestCase(30, 0.15f)]
        [TestCase(60, 0.15f)]
        [TestCase(144, 0.15f)]
        [TestCase(60, 0.10f)]
        [TestCase(60, 0.05f)]
        [TestCase(60, 0.02f)]
        public void UnePierreDeGueSeFranchitEnMarchant(int pasParSeconde, float depasse)
        {
            var physique = Terrain();
            PoserPierre(depasse, 0f);
            var froggy = Froggy(physique);
            float t = Marcher(froggy, physique, 1f / pasParSeconde, 3.5f, 3f);
            float libre = 3.5f / course.moveSpeed;
            Assert.That(froggy.transform.position.z, Is.GreaterThanOrEqualTo(3.5f), $"bloquée à {froggy.transform.position}");
            Assert.That(t, Is.LessThan(libre * 1.35f), "la pierre ne doit presque pas ralentir");
        }

        [TestCase(0f, 144)]
        [TestCase(30f, 30)]
        [TestCase(30f, 144)]
        [TestCase(45f, 144)]
        [TestCase(90f, 60)]
        [TestCase(130f, 30)]
        [TestCase(290f, 60)]
        public void LaPierreSeFranchitDansTousLesSens(float rotation, int pasParSeconde)
        {
            var physique = Terrain();
            PoserPierre(HauteurPierre, rotation);
            var froggy = Froggy(physique);
            Marcher(froggy, physique, 1f / pasParSeconde, 3.5f, 3f);
            Assert.That(froggy.transform.position.z, Is.GreaterThanOrEqualTo(3.5f), $"bloquée à {froggy.transform.position}");
        }

        [Test]
        public void SansMonteeDeMarcheLaPierreArrete()
        {
            wow.hauteurMarche = 0f;   // le comportement d'avant
            var physique = Terrain();
            PoserPierre(HauteurPierre, 0f);
            var froggy = Froggy(physique);
            Marcher(froggy, physique, 1f / 60f, 3.5f, 2f);
            Assert.That(froggy.transform.position.z, Is.LessThan(2f));
        }

        [TestCase(30)]
        [TestCase(144)]
        public void UnRebordTropHautArrete(int pasParSeconde)
        {
            var physique = Terrain();
            Bloc(new Vector3(0f, 0.15f, 2.5f), new Vector3(2f, 0.3f, 1f));   // 30 cm : au-dessus des 20 de la marche
            var froggy = Froggy(physique);
            Marcher(froggy, physique, 1f / pasParSeconde, 3.5f, 2f);
            Assert.That(froggy.transform.position.z, Is.LessThan(2f));
            Assert.That(froggy.transform.position.y, Is.LessThan(0.55f), "elle ne doit pas être montée dessus");
        }

        [Test]
        public void UnMurArrete()
        {
            var physique = Terrain();
            Bloc(new Vector3(0f, 1f, 2.5f), new Vector3(4f, 2f, 0.4f));
            var froggy = Froggy(physique);
            Marcher(froggy, physique, 1f / 60f, 3.5f, 2f);
            Assert.That(froggy.transform.position.z, Is.LessThan(2.3f));
            Assert.That(froggy.transform.position.y, Is.LessThan(0.55f));
        }

        [Test]
        public void SurSolPlatFroggyNeSautillePas()
        {
            var physique = Terrain();
            var froggy = Froggy(physique);
            float bas = float.MaxValue, haut = float.MinValue;
            froggy.Imposer(new DeplacementWow.Entrees { deplacement = new Vector2(0.6f, 1f) });
            for (int i = 0; i < 120; i++)
            {
                froggy.Pas(1f / 60f);
                physique.Simulate(1f / 60f);
                if (i < 10) continue;   // le temps de se poser
                bas = Mathf.Min(bas, froggy.transform.position.y);
                haut = Mathf.Max(haut, froggy.transform.position.y);
            }
            Assert.That(haut - bas, Is.LessThan(0.002f));
        }

        [TestCase("PierreGue_1")]
        [TestCase("PierreGue_2")]
        [TestCase("PierreGue_3")]
        public void LesPierresDeGueOntUnColliderConvexe(string nom)
        {
            var modele = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Froggy/Prefabs/JardinJaponais/{nom}.prefab");
            Assert.That(modele, Is.Not.Null, nom);
            foreach (var mc in modele.GetComponentsInChildren<MeshCollider>(true))
                Assert.That(mc.convex, Is.True, $"{nom} : en maillage, Froggy reste coincée sur la pierre");
        }

        // ---------------------------------------------------------------- Outils

        private PhysicsScene Terrain()
        {
            scene = EditorSceneManager.NewPreviewScene();
            Bloc(new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 60f)).name = "Sol";
            return scene.GetPhysicsScene();
        }

        private GameObject Bloc(Vector3 centre, Vector3 taille)
        {
            var go = new GameObject("Bloc");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<BoxCollider>().size = taille;
            go.transform.position = centre;
            return go;
        }

        private void PoserPierre(float depasse, float rotation)
        {
            var modele = AssetDatabase.LoadAssetAtPath<GameObject>(Pierre);
            Assert.That(modele, Is.Not.Null, Pierre);
            var pierre = Object.Instantiate(modele);
            SceneManager.MoveGameObjectToScene(pierre, scene);
            // la racine du préfabriqué porte déjà 90° (l'axe de Blender) : la garder, sinon la pierre se dresse en mur
            pierre.transform.SetPositionAndRotation(new Vector3(0f, depasse - HauteurPierre, 2f),
                Quaternion.Euler(0f, rotation, 0f) * modele.transform.rotation);
        }

        private DeplacementWow Froggy(PhysicsScene physique)
        {
            var go = new GameObject("Froggy");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = new Vector3(0f, 0.52f, 0f);
            // la boîte du PlayerTemplate : 1 × 1 × 1 m, sans friction (avec, elle restait accrochée au flanc d'une pierre)
            var guid = AssetDatabase.FindAssets("TemplateNoFriction t:PhysicsMaterial");
            Assert.That(guid, Is.Not.Empty, "TemplateNoFriction");
            go.AddComponent<BoxCollider>().sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(AssetDatabase.GUIDToAssetPath(guid[0]));
            var corps = go.AddComponent<Rigidbody>();
            corps.freezeRotation = true;
            var joueur = go.AddComponent<DeplacementWow>();
            joueur.Regler(course, wow);
            joueur.Imposer(new DeplacementWow.Entrees());
            return joueur;
        }

        /// <summary>Tout droit vers +z jusqu'à « arrivee » ou « limite » secondes ; rend le temps mis.</summary>
        private static float Marcher(DeplacementWow froggy, PhysicsScene physique, float dt, float arrivee, float limite)
        {
            froggy.Imposer(new DeplacementWow.Entrees { deplacement = new Vector2(0f, 1f) });
            float t = 0f;
            while (t < limite && froggy.transform.position.z < arrivee)
            {
                froggy.Pas(dt);
                physique.Simulate(dt);
                t += dt;
            }
            return t;
        }
    }
}
