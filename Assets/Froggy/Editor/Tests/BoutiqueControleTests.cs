using System;
using System.Collections.Generic;
using System.IO;
using Froggy.Especes;
using Froggy.Progression;
using NUnit.Framework;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Progression (PROGRESSION.md, section 6) : le déblocage des espèces (prix fixe, cookies insuffisants, déjà
    /// possédée) et les bornes que le serveur impose au résumé d'une partie avant de le croire.
    /// </summary>
    public class BoutiqueControleTests
    {
        private static readonly DateTime Debut = new DateTime(2026, 12, 10, 20, 0, 0, DateTimeKind.Utc);
        private ValeursProgression v;

        [SetUp]
        public void Preparer() => v = ValeursProgression.DepuisRc(File.ReadAllText("Assets/Froggy/Services/Progression.rc"));

        [Test]
        public void Debloquer_2000_RetireEtAjoute()
        {
            var p = new Profil { Cookies = 2500 };
            Assert.IsNull(ReglesBoutique.Refus(p, "Ouaouaron", v));
            ReglesBoutique.Debloquer(p, "Ouaouaron", v);
            Assert.AreEqual(500, p.Cookies);
            CollectionAssert.AreEquivalent(new[] { "Froggy", "Ouaouaron" }, p.Especes);
        }

        [Test]
        public void PasAssezDeCookies()
        {
            var p = new Profil { Cookies = 1999 };
            Assert.AreEqual("pas assez de cookies", ReglesBoutique.Refus(p, "Dendrobate", v));
            Assert.Throws<InvalidOperationException>(() => ReglesBoutique.Debloquer(p, "Dendrobate", v));
            Assert.AreEqual(1999, p.Cookies);
        }

        [Test]
        public void DejaPossedee()
        {
            var p = new Profil { Cookies = 5000, Especes = new List<string> { "Froggy", "Ouaouaron" } };
            Assert.AreEqual("déjà possédée", ReglesBoutique.Refus(p, "Ouaouaron", v));
            Assert.AreEqual("déjà possédée", ReglesBoutique.Refus(p, "Froggy", v));
        }

        [Test]
        public void EspeceInconnue()
        {
            Assert.AreEqual("inconnue", ReglesBoutique.Refus(new Profil { Cookies = 5000 }, "Crapaud", v));
            Assert.AreEqual("inconnue", ReglesBoutique.Refus(new Profil { Cookies = 5000 }, null, v));
        }

        [Test]
        public void EspecesDeLaBoutique_SuiventLEnum()
        {
            CollectionAssert.AreEqual(Enum.GetNames(typeof(Espece)), ReglesBoutique.Especes,
                "une espèce ajoutée à l'énum Espece s'ajoute aussi à ReglesBoutique.Especes");
        }

        private static ResumePartie Correct() => new ResumePartie
        {
            Numero = "abc", Mode = "QuatreJoueurs", Espece = "Froggy", Joueurs = 4, Bots = 3, Place = 2, Score = 6,
            Sacres = 1,
        };

        private static PartieOuverte Ouverte() => new PartieOuverte { Numero = "abc", DebutUtc = Debut };

        private string Refus(ResumePartie r, int secondes = 180, PartieOuverte ouverte = null) =>
            ControleResume.Refus(r, ouverte ?? Ouverte(), Debut.AddSeconds(secondes), v);

        [Test]
        public void ResumeCorrect_Accepte() => Assert.IsNull(Refus(Correct()));

        [Test]
        public void SansPartieOuverte_Refuse() =>
            Assert.IsNotNull(ControleResume.Refus(Correct(), null, Debut.AddSeconds(180), v));

        [Test]
        public void NumeroAbsent_Refuse()
        {
            var r = Correct();
            r.Numero = null;
            Assert.IsNotNull(Refus(r));
        }

        [Test]
        public void NumeroDifferent_Refuse()
        {
            var r = Correct();
            r.Numero = "autre";
            Assert.IsNotNull(Refus(r));
        }

        [Test]
        public void PartieTropCourte_Refusee() => Assert.IsNotNull(Refus(Correct(), secondes: 89));

        [Test]
        public void PartieAuMinimum_Acceptee() => Assert.IsNull(Refus(Correct(), secondes: 90));

        [Test]
        public void PartieTropAncienne_Refusee() => Assert.IsNotNull(Refus(Correct(), secondes: 601));

        [TestCase(1)]
        [TestCase(5)]
        public void JoueursHorsBornes_Refuse(int joueurs)
        {
            var r = Correct();
            r.Joueurs = joueurs;
            r.Bots = 0;
            r.Place = 1;
            Assert.IsNotNull(Refus(r));
        }

        [TestCase(-1)]
        [TestCase(4)]
        public void BotsHorsBornes_Refuse(int bots)
        {
            var r = Correct();
            r.Bots = bots;
            Assert.IsNotNull(Refus(r));
        }

        [TestCase(0)]
        [TestCase(5)]
        public void PlaceHorsBornes_Refuse(int place)
        {
            var r = Correct();
            r.Place = place;
            Assert.IsNotNull(Refus(r));
        }

        [TestCase(-1)]
        [TestCase(41)]
        public void ScoreHorsBornes_Refuse(int score)
        {
            var r = Correct();
            r.Score = score;
            Assert.IsNotNull(Refus(r));
        }

        [TestCase(-1)]
        [TestCase(7)]
        public void SacresHorsBornes_Refuse(int sacres)
        {
            var r = Correct();
            r.Sacres = sacres;
            Assert.IsNotNull(Refus(r));
        }

        [Test]
        public void BornesHautes_Acceptees()
        {
            var r = Correct();
            r.Score = 40;
            r.Sacres = 6;
            r.Place = 4;
            Assert.IsNull(Refus(r));
        }

        [Test]
        public void EspeceNonPossedee_DevientFroggy()
        {
            var r = Correct();
            r.Espece = "Dendrobate";
            var n = ControleResume.Normaliser(r, new Profil());
            Assert.AreEqual("Froggy", n.Espece);
            Assert.AreEqual("Dendrobate", r.Espece, "le résumé reçu n'est pas modifié");
            var p = new Profil { Especes = new List<string> { "Froggy", "Dendrobate" } };
            Assert.AreEqual("Dendrobate", ControleResume.Normaliser(r, p).Espece);
        }
    }
}
