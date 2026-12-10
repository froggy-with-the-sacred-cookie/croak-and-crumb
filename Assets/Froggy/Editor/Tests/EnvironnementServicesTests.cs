using Froggy.Reseau;
using NUnit.Framework;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Garde-fou n° 4 (PROGRESSION.md, section 7) : l'éditeur et les builds de développement visent l'environnement
    /// « development » de Unity Gaming Services, seuls les builds de sortie visent « production » (les vrais joueurs).
    /// </summary>
    public class EnvironnementServicesTests
    {
        [Test]
        public void Editeur_ViseDevelopment() =>
            Assert.AreEqual("development", ServicesFroggy.EnvironnementPour(buildDeDeveloppement: true));

        [Test]
        public void BuildDeSortie_ViseProduction() =>
            Assert.AreEqual("production", ServicesFroggy.EnvironnementPour(buildDeDeveloppement: false));

        [Test]
        public void DansLEditeur_JamaisProduction() =>
            Assert.AreNotEqual("production", ServicesFroggy.Environnement);

        [Test]
        public void EnvironnementAbsent_LeMessageLeDit()
        {
            // Vu le 10/12/2026 : Unity répond « invalid environment name provided », et le jeu disait « internet coupé ? ».
            StringAssert.Contains("« development » n'existe pas",
                ServicesFroggy.MessageErreur("64268eee", "development", "invalid environment name provided"));
            StringAssert.Contains("internet coupé", ServicesFroggy.MessageErreur("64268eee", "development", "Network error"));
            StringAssert.Contains("pas relié", ServicesFroggy.MessageErreur("", "development", "invalid environment name provided"));
        }
    }
}
