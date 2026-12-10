using System.Collections.Generic;
using Froggy.Interface;
using Froggy.Progression;
using NUnit.Framework;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// La barre d'XP de l'écran de fin : elle part de l'XP d'avant la partie, monte jusqu'à celle d'après en passant les
    /// niveaux un à un, et prévient (pour le son) quand elle part, à chaque niveau franchi, et quand elle s'arrête.
    /// </summary>
    public class MonteeXpTests
    {
        private static readonly int[] Paliers = { 300, 450, 600 };

        private static (int, int, int, int) Lire(EtapeXp e) => (e.Niveau, e.De, e.A, e.Palier);

        [Test]
        public void Etapes_SansNiveauGagne_UneSeule()
        {
            var e = MonteeXp.Etapes(2, 100, 2, 300, Paliers);
            Assert.AreEqual(1, e.Count);
            Assert.AreEqual((2, 100, 300, 450), Lire(e[0]));
        }

        [Test]
        public void Etapes_DeuxNiveauxGagnes_UneParNiveau()
        {
            var e = MonteeXp.Etapes(1, 250, 3, 50, Paliers);
            Assert.AreEqual(3, e.Count);
            Assert.AreEqual((1, 250, 300, 300), Lire(e[0]));
            Assert.AreEqual((2, 0, 450, 450), Lire(e[1]));
            Assert.AreEqual((3, 0, 50, 600), Lire(e[2]));
        }

        [Test]
        public void Etapes_SansPaliers_Aucune()
        {
            Assert.IsEmpty(MonteeXp.Etapes(1, 0, 1, 50, null));
        }

        [Test]
        public void Aller_PartDeLAvant_EtAttendQueLePanneauSoitLa()
        {
            var m = new MonteeXp(1, 250, 3, 50, Paliers);
            var ev = new List<EvenementXp>();
            m.Aller(0f, ev);
            Assert.AreEqual((1, 250, 300), (m.Niveau, m.Xp, m.Palier));
            m.Aller(MonteeXp.Attente * .9f, ev);
            Assert.IsEmpty(ev);
            Assert.AreEqual(250, m.Xp);
            Assert.IsFalse(m.Finie);
        }

        [Test]
        public void Aller_JusquAuBout_ArriveAuNiveauDApres_EtPrevientDeChaqueNiveau()
        {
            var m = new MonteeXp(1, 250, 3, 50, Paliers);
            var ev = new List<EvenementXp>();
            for (float t = 0f; t <= MonteeXp.Attente + m.Duree + .1f; t += 1f / 60f) m.Aller(t, ev);
            CollectionAssert.AreEqual(new[] { EvenementXp.Debut, EvenementXp.Niveau, EvenementXp.Niveau, EvenementXp.Fin }, ev);
            Assert.IsTrue(m.Finie);
            Assert.AreEqual((3, 50, 600), (m.Niveau, m.Xp, m.Palier));
            Assert.That(m.Remplissage, Is.EqualTo(50f / 600f).Within(1e-4));
        }

        [Test]
        public void Aller_UnGrandSautDeTemps_PrevientQuandMemeDeChaqueNiveau()
        {
            var m = new MonteeXp(1, 250, 3, 50, Paliers);
            var ev = new List<EvenementXp>();
            m.Aller(100f, ev);
            CollectionAssert.AreEqual(new[] { EvenementXp.Debut, EvenementXp.Niveau, EvenementXp.Niveau, EvenementXp.Fin }, ev);
            m.Aller(200f, ev);
            Assert.AreEqual(4, ev.Count, "finie, elle ne prévient plus");
        }

        [Test]
        public void Aller_LXpNeReculeJamaisDansUnNiveau()
        {
            var m = new MonteeXp(2, 100, 2, 400, Paliers);
            var ev = new List<EvenementXp>();
            int avant = -1;
            for (float t = 0f; t < 4f; t += .05f)
            {
                m.Aller(t, ev);
                Assert.That(m.Xp, Is.GreaterThanOrEqualTo(avant));
                avant = m.Xp;
            }
            Assert.AreEqual(400, m.Xp);
        }

        [Test]
        public void EnCours_DuDepartALArret()
        {
            var m = new MonteeXp(2, 100, 2, 400, Paliers);
            var ev = new List<EvenementXp>();
            Assert.IsFalse(m.EnCours, "elle attend encore le panneau");
            m.Aller(MonteeXp.Attente + .1f, ev);
            Assert.IsTrue(m.EnCours);
            m.Aller(100f, ev);
            Assert.IsFalse(m.EnCours);
        }

        [Test]
        public void Duree_BorneeMemeAvecBeaucoupDeNiveaux()
        {
            Assert.That(new MonteeXp(1, 0, 9, 0, new[] { 10 }).Duree, Is.LessThanOrEqualTo(MonteeXp.DureeMax));
            Assert.That(new MonteeXp(2, 100, 2, 150, Paliers).Duree, Is.GreaterThan(0f));
        }

        [Test]
        public void Depuis_PartieNonCompteeOuSansPaliers_PasDeBarre()
        {
            Assert.IsNull(MonteeXp.Depuis(null));
            Assert.IsNull(MonteeXp.Depuis(new GainsPartie { Comptee = false, XpParNiveau = Paliers, Profil = new Profil() }));
            Assert.IsNull(MonteeXp.Depuis(new GainsPartie { Comptee = true, Profil = new Profil() }), "un serveur d'avant n'envoie pas les paliers");

            var g = new GainsPartie
            {
                Comptee = true, NiveauAvant = 1, XpDansNiveauAvant = 250, NiveauApres = 2, XpParNiveau = Paliers,
                Profil = new Profil { Niveau = 2, XpDansNiveau = 150 },
            };
            var m = MonteeXp.Depuis(g);
            Assert.AreEqual((1, 250), (m.Niveau, m.Xp));
            m.Aller(100f, new List<EvenementXp>());
            Assert.AreEqual((2, 150), (m.Niveau, m.Xp));
        }
    }
}
