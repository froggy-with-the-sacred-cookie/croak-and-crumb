using NUnit.Framework;
using UnityEditor;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Play sur la partie complète démarre au menu (8 décembre 2026 : « quand je lance le jeu, ça me fait pop directement
    /// dans une partie ») ; les scènes de test des postes se lancent toujours directement.
    /// </summary>
    public class DemarrerAuMenuTests
    {
        [Test]
        public void LaPartieCompleteDemarreAuMenuEtPasLesScenesDesPostes()
        {
            Assert.That(DemarrerAuMenu.AuMenu(DemarrerAuMenu.ScenePartie, true), Is.True);
            Assert.That(DemarrerAuMenu.AuMenu(DemarrerAuMenu.ScenePartie, false), Is.False, "coupé par le menu Froggy");
            Assert.That(DemarrerAuMenu.AuMenu("Assets/Froggy/Postes/3_ReglesBots/Test_ReglesBots.unity", true), Is.False);
            Assert.That(DemarrerAuMenu.AuMenu(DemarrerAuMenu.SceneMenu, true), Is.False, "le menu se lance déjà lui-même");
        }

        [Test]
        public void LesDeuxScenesExistentEtLeMenuOuvreLeBuild()
        {
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(DemarrerAuMenu.SceneMenu), Is.Not.Null);
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(DemarrerAuMenu.ScenePartie), Is.Not.Null);
            Assert.That(EditorBuildSettings.scenes[0].path, Is.EqualTo(DemarrerAuMenu.SceneMenu));
        }
    }
}
