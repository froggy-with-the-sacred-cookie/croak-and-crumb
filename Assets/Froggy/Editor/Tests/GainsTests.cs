using System.IO;
using Froggy.Progression;
using NUnit.Framework;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Progression (PROGRESSION.md, section 6) : ce que rapporte une partie finie, en XP et en cookies (la monnaie),
    /// selon la place, le mode, la première victoire du jour et les bots.
    /// </summary>
    public class GainsTests
    {
        private const string Jour = "2026-12-10";
        private ValeursProgression v;

        [SetUp]
        public void Preparer() => v = ValeursProgression.DepuisRc(File.ReadAllText("Assets/Froggy/Services/Progression.rc"));

        private static ResumePartie AQuatre(int place, int score, bool victoire, int bots = 0) => new ResumePartie
        {
            Numero = "n", Mode = "QuatreJoueurs", Espece = "Froggy", Joueurs = 4, Bots = bots, Place = place,
            Score = score, Victoire = victoire,
        };

        [Test]
        public void Premier_A4_SansBots()
        {
            var g = ReglesGains.Calculer(AQuatre(1, 8, true), new Profil(), v, Jour);
            Assert.AreEqual(50, g.XpPartie);
            Assert.AreEqual(50, g.XpPlace);
            Assert.AreEqual(100, g.XpPremiereVictoire);
            Assert.AreEqual(200, g.XpTotal);
            Assert.AreEqual(8, g.CookiesGagnes);
            Assert.AreEqual(5, g.CookiesPartie);
            Assert.AreEqual(10, g.CookiesVictoire);
            Assert.AreEqual(50, g.CookiesPremiereVictoire);
            Assert.AreEqual(73, g.CookiesTotal);
        }

        [Test]
        public void Quatrieme_A4()
        {
            var g = ReglesGains.Calculer(AQuatre(4, 0, false), new Profil(), v, Jour);
            Assert.AreEqual(50, g.XpTotal);
            Assert.AreEqual(5, g.CookiesTotal);
        }

        [Test]
        public void Deuxieme_A4_BonusDeLaPlace()
        {
            var g = ReglesGains.Calculer(AQuatre(2, 5, false), new Profil(), v, Jour);
            Assert.AreEqual(25, g.XpPlace);
            Assert.AreEqual(10, g.CookiesTotal);
        }

        [Test]
        public void DeuxContreDeux_Perdant()
        {
            var r = new ResumePartie { Numero = "n", Mode = "DeuxContreDeux", Joueurs = 4, Place = 2, Score = 4 };
            var g = ReglesGains.Calculer(r, new Profil(), v, Jour);
            Assert.AreEqual(0, g.XpPlace);
            Assert.AreEqual(50, g.XpTotal);
        }

        [Test]
        public void Duel_Gagnant()
        {
            var r = new ResumePartie { Numero = "n", Mode = "UnContreUn", Joueurs = 2, Place = 1, Score = 6, Victoire = true };
            var g = ReglesGains.Calculer(r, new Profil(), v, Jour);
            Assert.AreEqual(50, g.XpPlace);
        }

        [Test]
        public void ParEquipesOuDuel()
        {
            Assert.IsTrue(ReglesGains.ParEquipesOuDuel("DeuxContreDeux"));
            Assert.IsTrue(ReglesGains.ParEquipesOuDuel("UnContreUn"));
            Assert.IsFalse(ReglesGains.ParEquipesOuDuel("QuatreJoueurs"));
            Assert.IsFalse(ReglesGains.ParEquipesOuDuel(null));
        }

        [Test]
        public void DeuxiemeVictoireDuJour_SansBonus()
        {
            var g = ReglesGains.Calculer(AQuatre(1, 8, true), new Profil { PremiereVictoire = Jour }, v, Jour);
            Assert.AreEqual(0, g.XpPremiereVictoire);
            Assert.AreEqual(0, g.CookiesPremiereVictoire);
            Assert.AreEqual(100, g.XpTotal);
            Assert.AreEqual(23, g.CookiesTotal);
        }

        [Test]
        public void ContreBots_Multiplicateur()
        {
            v.GainsContreBots = 0.5f;
            var g = ReglesGains.Calculer(AQuatre(1, 3, true, bots: 3), new Profil(), v, Jour);
            Assert.AreEqual(100, g.XpTotal, "200 sans bots");
            Assert.AreEqual(34, g.CookiesTotal, "round(0,5 × 68)");
        }

        [Test]
        public void ContreBots_ArrondiAuPlusProche_DemiVersLeHaut()
        {
            v.GainsContreBots = 0.5f;
            // 6 gagnés + 5 pour la partie = 11 cookies sans victoire ; 0,5 × 11 = 5,5 → 6.
            var g = ReglesGains.Calculer(AQuatre(2, 6, false, bots: 3), new Profil(), v, Jour);
            Assert.AreEqual(6, g.CookiesTotal);
        }

        [Test]
        public void Calculer_NeModifieRien()
        {
            var p = new Profil();
            ReglesGains.Calculer(AQuatre(1, 8, true), p, v, Jour);
            Assert.AreEqual(0, p.Cookies);
            Assert.AreEqual(0, p.Parties);
            Assert.IsNull(p.PremiereVictoire);
        }

        [Test]
        public void Appliquer_FaitMonterDeNiveau()
        {
            var p = new Profil { Niveau = 1, XpDansNiveau = 250, Cookies = 40 };
            var g = ReglesGains.Calculer(AQuatre(4, 0, false), p, v, Jour);
            g.XpPartie = 100;
            ReglesGains.Appliquer(g, p, Jour, v);
            Assert.AreEqual(2, p.Niveau);
            Assert.AreEqual(50, p.XpDansNiveau);
            Assert.AreEqual(1, g.NiveauAvant);
            Assert.AreEqual(2, g.NiveauApres);
            Assert.AreEqual(40 + g.CookiesTotal, p.Cookies);
            Assert.AreEqual(1, p.Parties);
            Assert.AreEqual(0, p.Victoires);
        }

        [Test]
        public void Appliquer_Victoire_NoteLaPremiereDuJour()
        {
            var p = new Profil();
            var g = ReglesGains.Calculer(AQuatre(1, 8, true), p, v, Jour);
            ReglesGains.Appliquer(g, p, Jour, v);
            Assert.AreEqual(Jour, p.PremiereVictoire);
            Assert.AreEqual(1, p.Victoires);
            Assert.AreEqual(73, p.Cookies);
            // La suivante du même jour ne rapporte plus le bonus.
            var g2 = ReglesGains.Calculer(AQuatre(1, 8, true), p, v, Jour);
            Assert.AreEqual(0, g2.CookiesPremiereVictoire);
        }
    }
}
