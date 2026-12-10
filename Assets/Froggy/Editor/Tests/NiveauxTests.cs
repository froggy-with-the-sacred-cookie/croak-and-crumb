using System;
using Froggy.Progression;
using NUnit.Framework;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Progression (PROGRESSION.md, section 6) : le jour et la semaine de jeu, comptés à l'heure du serveur avec une
    /// heure de remise, et les niveaux (paliers réglables, aucun niveau perdu).
    /// </summary>
    public class NiveauxTests
    {
        private static readonly int[] Paliers = { 300, 450, 600, 700, 800, 900, 1000, 1100, 1150 };

        private static DateTime Utc(int jour, int heure, int minute = 0) =>
            new DateTime(2026, 12, jour, heure, minute, 0, DateTimeKind.Utc);

        [Test]
        public void AvantLaRemise_CEstEncoreLaVeille()
        {
            Assert.AreEqual("2026-12-09", ReglesCalendrier.Jour(Utc(10, 3, 59), 4));
        }

        [Test]
        public void ALaRemise_CEstLeNouveauJour()
        {
            Assert.AreEqual("2026-12-10", ReglesCalendrier.Jour(Utc(10, 4, 0), 4));
        }

        [Test]
        public void DimancheSoir_CEstLaSemaineDuLundiPrecedent()
        {
            // Le 13 décembre 2026 est un dimanche, le 7 un lundi.
            Assert.AreEqual("2026-12-07", ReglesCalendrier.Semaine(Utc(13, 23), 4));
        }

        [Test]
        public void LundiAvantLaRemise_CEstEncoreLaSemaineDAvant()
        {
            Assert.AreEqual("2026-12-07", ReglesCalendrier.Semaine(Utc(14, 3), 4));
            Assert.AreEqual("2026-12-14", ReglesCalendrier.Semaine(Utc(14, 4), 4));
        }

        [Test]
        public void JoursEntre_CompteLesJours()
        {
            Assert.AreEqual(3, ReglesCalendrier.JoursEntre("2026-12-09", "2026-12-12"));
            Assert.AreEqual(0, ReglesCalendrier.JoursEntre("2026-12-09", "2026-12-09"));
            Assert.AreEqual(2, ReglesCalendrier.JoursEntre("2026-12-31", "2027-01-02"));
        }

        [Test]
        public void AvantProchainJour_JusquALaRemise()
        {
            Assert.AreEqual(TimeSpan.FromHours(1), ReglesCalendrier.AvantProchainJour(Utc(10, 3), 4));
            Assert.AreEqual(TimeSpan.FromHours(23), ReglesCalendrier.AvantProchainJour(Utc(10, 5), 4));
            Assert.AreEqual(TimeSpan.FromHours(24), ReglesCalendrier.AvantProchainJour(Utc(10, 4), 4));
        }

        [Test]
        public void Palier_SelonLeNiveau_PuisLeDernierSeRepete()
        {
            Assert.AreEqual(300, ReglesNiveaux.Palier(1, Paliers));
            Assert.AreEqual(1150, ReglesNiveaux.Palier(9, Paliers));
            Assert.AreEqual(1150, ReglesNiveaux.Palier(40, Paliers));
        }

        [Test]
        public void Ajouter_PasseAuNiveauSuivant()
        {
            Assert.AreEqual((2, 50), ReglesNiveaux.Ajouter(1, 250, 100, Paliers));
        }

        [Test]
        public void Ajouter_7000Xp_DuNiveau1AuNiveau10()
        {
            Assert.AreEqual((10, 0), ReglesNiveaux.Ajouter(1, 0, 7000, Paliers));
        }

        [Test]
        public void Ajouter_SansAssez_ResteDansLeNiveau()
        {
            Assert.AreEqual((1, 299), ReglesNiveaux.Ajouter(1, 200, 99, Paliers));
        }

        [Test]
        public void Palier_ChangePlusBas_LeJoueurMonteSansRienPerdre()
        {
            var plusBas = new[] { 300, 450, 400, 700 };
            Assert.AreEqual(400, ReglesNiveaux.Palier(3, plusBas));
            Assert.AreEqual((4, 100), ReglesNiveaux.Ajouter(3, 500, 0, plusBas));
        }

        [Test]
        public void Palier_ChangePlusHaut_AucunNiveauPerdu()
        {
            var plusHaut = new[] { 3000, 4500 };
            Assert.AreEqual((5, 250), ReglesNiveaux.Ajouter(5, 200, 50, plusHaut));
        }
    }
}
