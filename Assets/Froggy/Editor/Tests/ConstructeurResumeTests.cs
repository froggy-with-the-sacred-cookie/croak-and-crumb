using System.Collections.Generic;
using Froggy.Especes;
using Froggy.Progression;
using Froggy.Regles;
using NUnit.Framework;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Progression (PROGRESSION.md, sections 6 et 8) : le résumé qu'une machine envoie pour son joueur à la fin d'une
    /// partie. Place par les points en chacun pour soi (ex aequo : la meilleure place), victoire ou défaite de l'équipe
    /// en 2v2 et en 1v1, score du joueur local.
    /// </summary>
    public class ConstructeurResumeTests
    {
        private static readonly List<(int joueur, int points)> Scores = new List<(int, int)> { (1, 8), (2, 5), (3, 5), (4, 2) };

        [Test]
        public void ChacunPourSoi_PlaceParPoints()
        {
            var r = ConstructeurResume.Construire("n", ModeDeJeu.QuatreJoueurs, Scores, 3, false, 3, Espece.Froggy, 0);
            Assert.AreEqual(2, r.Place, "ex aequo avec le 2 : la meilleure place");
            Assert.AreEqual(4, r.Joueurs);
            Assert.AreEqual(1, ConstructeurResume.Construire("n", ModeDeJeu.QuatreJoueurs, Scores, 1, true, 0, Espece.Froggy, 0).Place);
            Assert.AreEqual(4, ConstructeurResume.Construire("n", ModeDeJeu.QuatreJoueurs, Scores, 4, false, 0, Espece.Froggy, 0).Place);
        }

        [Test]
        public void DeuxContreDeux_Victoire_Place1()
        {
            var r = ConstructeurResume.Construire("n", ModeDeJeu.DeuxContreDeux, Scores, 4, true, 3, Espece.Froggy, 0);
            Assert.AreEqual(1, r.Place, "en 2v2, la place est celle de l'équipe");
            Assert.IsTrue(r.Victoire);
            Assert.AreEqual(2, ConstructeurResume.Construire("n", ModeDeJeu.DeuxContreDeux, Scores, 1, false, 3, Espece.Froggy, 0).Place);
        }

        [Test]
        public void Duel_VictoireOuDefaite()
        {
            var duel = new List<(int, int)> { (1, 3), (2, 6) };
            Assert.AreEqual(1, ConstructeurResume.Construire("n", ModeDeJeu.UnContreUn, duel, 1, true, 1, Espece.Froggy, 0).Place,
                "le cookie sacré peut faire gagner celui qui a moins de points");
            Assert.AreEqual(2, ConstructeurResume.Construire("n", ModeDeJeu.UnContreUn, duel, 2, false, 1, Espece.Froggy, 0).Place);
        }

        [Test]
        public void ScoreDuLocal()
        {
            var r = ConstructeurResume.Construire("abc", ModeDeJeu.QuatreJoueurs, Scores, 2, false, 3, Espece.RainetteDuJapon, 1);
            Assert.AreEqual(5, r.Score);
            Assert.AreEqual("abc", r.Numero);
            Assert.AreEqual("QuatreJoueurs", r.Mode);
            Assert.AreEqual("RainetteDuJapon", r.Espece);
            Assert.AreEqual(3, r.Bots);
            Assert.AreEqual(1, r.Sacres);
        }

        [Test]
        public void JoueurLocalAbsent_ScoreZeroEtDernier()
        {
            var r = ConstructeurResume.Construire("n", ModeDeJeu.QuatreJoueurs, Scores, 9, false, 0, Espece.Froggy, 0);
            Assert.AreEqual(0, r.Score);
            Assert.AreEqual(4, r.Place);
        }
    }
}
