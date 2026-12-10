using System.Collections.Generic;
using System.Text;
using Froggy.Bots;
using Froggy.Equilibrage;
using Froggy.Regles;
using NUnit.Framework;
using UnityEngine;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// La simulation d'équilibrage (Froggy ▸ Équilibrage). Sur une petite arène écrite ici (20 × 20 m, un mur au milieu,
    /// une poche fermée) : le chemin contourne le mur, la poche est bouchée, deux corps ne se superposent pas, une partie
    /// va au bout avec un gagnant, la même graine rejoue la même partie, le cookie sacré à 5 cookies ne fait plus gagner
    /// d'office, et le bot adroit prend bien sa place.
    /// </summary>
    public class EquilibrageTests
    {
        private readonly List<Object> aDetruire = new List<Object>();

        [TearDown]
        public void Ranger()
        {
            foreach (var o in aDetruire) if (o != null) Object.DestroyImmediate(o);
            aDetruire.Clear();
        }

        /// <summary>20 × 20 cases de 1 m, de -10 à 10 ; un mur en x = 0 de z = -10 à 5 ; une poche fermée en haut à gauche.</summary>
        private static CarteSimulee Arene()
        {
            var sb = new StringBuilder();
            for (int k = 0; k < 20; k++)
                for (int i = 0; i < 20; i++)
                {
                    bool mur = i == 10 && k < 15;
                    bool pocheBord = (i == 1 || i == 3) && k >= 16 && k <= 18 || (k == 16 || k == 18) && i >= 1 && i <= 3;
                    bool bord = i == 0 || k == 0 || i == 19 || k == 19;
                    sb.Append(mur || pocheBord || bord ? '0' : '1');
                }
            var c = new CarteSimulee(-10f, -10f, 1f, 20, 20, sb.ToString());
            c.centre = new Vector3(0f, 0f, 7f);
            c.gobelin = new Vector3(0f, 0f, 7f);
            c.joueurs[1] = new Vector3(-7f, 0f, -7f);
            c.joueurs[2] = new Vector3(7f, 0f, -7f);
            c.joueurs[3] = new Vector3(7f, 0f, 7f);
            c.joueurs[4] = new Vector3(-7f, 0f, 2f);
            foreach (var p in new[] { new Vector3(-5f, 0f, -5f), new Vector3(5f, 0f, -5f), new Vector3(5f, 0f, 5f), new Vector3(-5f, 0f, 5f),
                         new Vector3(-2f, 0f, 0f), new Vector3(2f, 0f, 0f), new Vector3(0f, 0f, 8f), new Vector3(-8f, 0f, -2f) })
                c.cookies.Add(p);
            c.boites.Add(new Vector3(-3f, 0f, -8f));
            c.boites.Add(new Vector3(3f, 0f, 8f));
            return c;
        }

        private ReglagesBot Bot(bool adroit)
        {
            var r = ScriptableObject.CreateInstance<ReglagesBot>();
            aDetruire.Add(r);
            if (adroit) VarianteEquilibrage.RendreAdroit(r);
            return r;
        }

        private static VarianteEquilibrage Courte() => new VarianteEquilibrage { duree = 60f, cookiesEnJeu = 4, sacreMoment = 20f, ecartJoueurs = 3f };

        [Test]
        public void LeCheminContourneLeMur()
        {
            var carte = Arene();
            var chemin = new List<Vector3>();
            Assert.IsTrue(carte.Chemin(new Vector3(-5f, 0f, -5f), new Vector3(5f, 0f, -5f), 1f, chemin));
            Vector3 ici = new Vector3(-5f, 0f, -5f);
            foreach (var p in chemin)
            {
                Assert.IsTrue(carte.Ligne(ici, p), $"le chemin traverse le mur entre {ici} et {p}");
                ici = p;
            }
            Assert.Greater(chemin.Exists(p => p.z > 4.5f) ? 1 : 0, 0, "le chemin passe par le haut du mur");
        }

        [Test]
        public void UnePocheFermeeEstBouchee()
        {
            var carte = Arene();
            Assert.AreEqual(1, carte.CasesIsolees, "la case au centre de la poche (x = -8, z = 7) est coupée du reste");
            Assert.IsFalse(carte.Libre(new Vector3(-7.5f, 0f, 7.5f)));
        }

        [Test]
        public void UnePartieVaAuBoutAvecUnGagnant()
        {
            var r = new SimulationPartie(Arene(), Courte(), Bot(false), null, 1234).Jouer();
            Assert.AreNotEqual(ReglesPartie.Personne, r.gagnant);
            Assert.Less(r.duree, 60f + 120f, "pas de prolongation sans fin");
            Assert.Greater(r.cookiesRamasses, 4, "les bots ramassent");
            Assert.Greater(r.torgnoles, 0, "les bots se frappent");
        }

        [Test]
        public void LaMemeGraineRejoueLaMemePartie()
        {
            var a = new SimulationPartie(Arene(), Courte(), Bot(false), null, 99).Jouer();
            var b = new SimulationPartie(Arene(), Courte(), Bot(false), null, 99).Jouer();
            Assert.AreEqual(a.gagnant, b.gagnant);
            CollectionAssert.AreEqual(a.scores, b.scores);
            Assert.AreEqual(a.torgnoles, b.torgnoles);
        }

        [Test]
        public void LeCookieSacreACinqNeFaitPlusGagnerDOffice()
        {
            var v = Courte();
            v.sacre = RegleSacre.Bonus;
            v.valeurSacre = 5;
            var rendus = new List<CompteRendu>();
            for (int i = 0; i < 10; i++) rendus.Add(new SimulationPartie(Arene(), v, Bot(false), null, CampagneEquilibrage.Graine(i)).Jouer());
            var bilan = new BilanParties("S5", rendus);
            Assert.AreEqual(0f, bilan["sacre"], "aucune partie gagnée d'office par le cookie sacré");
            // Progression (PROGRESSION.md, section 6) : la monnaie d'un joueur moyen, entre 0 et ce que garde le gagnant.
            Assert.That(bilan["moyen"], Is.InRange(0f, bilan["scoreG"]), "cookies d'un joueur en fin de partie (moyenne)");
        }

        [Test]
        public void LeBotAdroitPrendSaPlace()
        {
            // un ScriptableObject fait hors de Unity se dit « null » : la simulation compare par référence (bug du 8 décembre)
            var v = Courte();
            v.joueurFort = 1;
            var sim = new SimulationPartie(Arene(), v, Bot(false), Bot(true), 7);
            var lignes = new List<string>();
            sim.Journal = lignes.Add;
            sim.Jouer();
            Assert.IsTrue(lignes.Exists(l => l.Contains("J1") && l.Contains("r=0,2") || l.Contains("J1") && l.Contains("r=0.2")),
                "le joueur 1 joue avec le bot adroit (0,2 s de réaction)");
        }

        [Test]
        public void DeuxCorpsNeSeSuperposentPas()
        {
            // sans écartement, deux bots collés ne se tournaient plus l'un vers l'autre et ne se frappaient jamais (8 décembre)
            var r = new SimulationPartie(Arene(), Courte(), Bot(false), null, 3).Jouer();
            Assert.Greater(r.rencontres, 0);
            Assert.GreaterOrEqual(r.plusPetitEcart, 0.5f, "deux Froggy ne se superposent pas");
        }

        // ---------------------------------------------------------------- 2v2 (MODES-MATCHMAKING, étape 1)

        [Test]
        public void En2v2PersonneNeFrappeSonAllieEtUneEquipeGagne()
        {
            var v = Courte();
            v.deuxContreDeux = true;
            for (int graine = 1; graine <= 5; graine++)
            {
                CompteRendu bilan = new SimulationPartie(Arene(), v, Bot(false), null, graine).Jouer();
                Assert.That(bilan.joueurs, Is.EqualTo(4), "le 2v2 se joue à 4");
                Assert.That(bilan.coupsEntreAllies, Is.EqualTo(0));
                Assert.That(bilan.equipeGagnante, Is.EqualTo(1).Or.EqualTo(2));
            }
        }

        [Test]
        public void En2v2LeBotAdroitGagneAvecSonEquipe()
        {
            // son coéquipier (joueur 2) est le représentant du camp gagnant : c'est une victoire du bot adroit (joueur 1)
            var r = new CompteRendu
            {
                joueurs = 4, enEquipes = true, gagnant = 2, equipeGagnante = 1, equipeDe = new[] { 1, 1, 2, 2 },
                scores = new int[4], partSansCookie = new float[4], distance = new float[4], duree = 180f,
            };
            var bilan = new BilanParties("2v2", new List<CompteRendu> { r }, joueurFort: 1);
            Assert.That(bilan["fort"], Is.EqualTo(1f));
        }
    }
}
