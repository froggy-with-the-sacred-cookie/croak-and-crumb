using Froggy.Regles;
using NUnit.Framework;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Les modes de jeu (MODES-MATCHMAKING.md, étape 1) : nombre de joueurs, équipes, partie privée, bots du Solo, noms,
    /// et le mode choisi pour la prochaine partie, oublié au retour du menu.
    /// </summary>
    public class ModesTests
    {
        [TearDown]
        public void Ranger() => Modes.Oublier();

        [Test]
        public void ChaqueModeSonNombreDeJoueurs()
        {
            Assert.That(Modes.Joueurs(ModeDeJeu.UnContreUn), Is.EqualTo(2));
            Assert.That(Modes.Joueurs(ModeDeJeu.DeuxContreDeux), Is.EqualTo(4));
            Assert.That(Modes.Joueurs(ModeDeJeu.TroisJoueurs), Is.EqualTo(3));
            Assert.That(Modes.Joueurs(ModeDeJeu.QuatreJoueurs), Is.EqualTo(4));
            Assert.That(Modes.BotsEnSolo(ModeDeJeu.DeuxContreDeux), Is.EqualTo(3));
        }

        [Test]
        public void SeulLe2v2EstParEquipesEtSeulLe1v1EstPrive()
        {
            foreach (var m in Modes.Tous)
            {
                Assert.That(Modes.ParEquipes(m), Is.EqualTo(m == ModeDeJeu.DeuxContreDeux), m.ToString());
                Assert.That(Modes.PriveSeulement(m), Is.EqualTo(m == ModeDeJeu.UnContreUn), m.ToString());
            }
        }

        [Test]
        public void LesNomsEtLesDescriptions()
        {
            Assert.That(Modes.Nom(ModeDeJeu.DeuxContreDeux), Is.EqualTo("2v2"));
            Assert.That(Modes.Nom(ModeDeJeu.TroisJoueurs), Is.EqualTo("3 joueurs"));
            Assert.That(Modes.DescriptionSolo(ModeDeJeu.UnContreUn), Is.EqualTo("Toi contre 1 bot"));
            Assert.That(Modes.DescriptionSolo(ModeDeJeu.DeuxContreDeux), Is.EqualTo("Toi et 1 bot contre 2 bots"));
            Assert.That(Modes.DescriptionSolo(ModeDeJeu.QuatreJoueurs), Is.EqualTo("Toi contre 3 bots"));
        }

        [Test]
        public void OublierRemetChacunPourSoi()
        {
            Modes.Choisi = ModeDeJeu.DeuxContreDeux;
            Modes.Oublier();
            Assert.That(Modes.Choisi, Is.Null);
        }
    }
}
