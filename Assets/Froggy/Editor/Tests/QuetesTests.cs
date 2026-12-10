using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Froggy.Progression;
using NUnit.Framework;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Progression (PROGRESSION.md, section 6) : les quêtes de bienvenue (une fois), du jour (une de plus par jour,
    /// jusqu'à 3, comme le Hearthstone d'origine, réglable), de la semaine (remplacée le lundi), le changement du jour,
    /// les filtres de mode et d'espèce, et ce qu'une partie fait avancer.
    /// </summary>
    public class QuetesTests
    {
        private ValeursProgression v;
        private Random alea;

        [SetUp]
        public void Preparer()
        {
            v = ValeursProgression.DepuisRc(File.ReadAllText("Assets/Froggy/Services/Progression.rc"));
            alea = new Random(7);
        }

        // 2026-12-10 est un jeudi ; la remise est à 4 h UTC.
        private static DateTime Le(int jour, int heure = 12) => new DateTime(2026, 12, jour, heure, 0, 0, DateTimeKind.Utc);

        private static ResumePartie Partie(string mode = "QuatreJoueurs", int place = 3, bool victoire = false,
            int score = 2, int sacres = 0, string espece = "Froggy") => new ResumePartie
        {
            Numero = "n", Mode = mode, Espece = espece, Joueurs = 4, Place = place, Victoire = victoire,
            Score = score, Sacres = sacres,
        };

        [Test]
        public void NouveauProfil_RecoitLaBienvenueTroisQuetesDuJourEtUneDeLaSemaine()
        {
            var p = new Profil();
            ReglesQuetes.Echoir(p, v, Le(10), alea);
            Assert.IsTrue(p.BienvenueDonnee);
            CollectionAssert.AreEqual(v.QuetesBienvenue.Select(f => f.Id), p.Bienvenue.Select(q => q.Id));
            Assert.AreEqual(3, p.Jour.Count);
            Assert.AreEqual(3, p.Jour.Select(q => q.Id).Distinct().Count(), "jamais deux fois la même");
            Assert.IsNotNull(p.Semaine);
            Assert.AreEqual("2026-12-10", p.DernierJour);
            Assert.AreEqual("2026-12-07", p.DerniereSemaine);
        }

        [Test]
        public void Bienvenue_UneSeuleFois()
        {
            var p = new Profil();
            ReglesQuetes.Echoir(p, v, Le(10), alea);
            p.Bienvenue.Clear();
            ReglesQuetes.Echoir(p, v, Le(20), alea);
            Assert.IsEmpty(p.Bienvenue);
        }

        [Test]
        public void UnJourPlusTard_UneQueteDePlus_JusquA3()
        {
            var p = new Profil();
            ReglesQuetes.Echoir(p, v, Le(10), alea);
            p.Jour.RemoveRange(0, 2); // deux quêtes finies
            ReglesQuetes.Echoir(p, v, Le(10, 23), alea);
            Assert.AreEqual(1, p.Jour.Count, "le même jour, rien de plus");
            ReglesQuetes.Echoir(p, v, Le(11), alea);
            Assert.AreEqual(2, p.Jour.Count);
            ReglesQuetes.Echoir(p, v, Le(14), alea);
            Assert.AreEqual(3, p.Jour.Count, "jamais plus de 3");
        }

        [Test]
        public void SauterDesJours_NeFaitRienPerdre()
        {
            var p = new Profil();
            ReglesQuetes.Echoir(p, v, Le(10), alea);
            p.Jour.Clear();
            ReglesQuetes.Echoir(p, v, Le(12), alea);
            Assert.AreEqual(2, p.Jour.Count, "deux jours plus tard, deux quêtes");
        }

        [Test]
        public void ModeleReglable_TroisParJour()
        {
            v.QuetesParJour = 3;
            var p = new Profil();
            ReglesQuetes.Echoir(p, v, Le(10), alea);
            p.Jour.RemoveRange(0, 2);
            ReglesQuetes.Echoir(p, v, Le(11), alea);
            Assert.AreEqual(3, p.Jour.Count);
        }

        [Test]
        public void NouvelleSemaine_RemplaceLaQueteDeLaSemaine()
        {
            var p = new Profil();
            ReglesQuetes.Echoir(p, v, Le(10), alea);
            p.Semaine.Progres = 4;
            var avant = p.Semaine;
            ReglesQuetes.Echoir(p, v, Le(13, 23), alea); // dimanche soir : même semaine
            Assert.AreSame(avant, p.Semaine);
            ReglesQuetes.Echoir(p, v, Le(14, 5), alea); // lundi après la remise
            Assert.AreNotSame(avant, p.Semaine);
            Assert.AreEqual(0, p.Semaine.Progres);
            Assert.AreEqual("2026-12-14", p.DerniereSemaine);
        }

        [Test]
        public void QueteDeLaSemaineFinie_PasDAutreAvantLundi()
        {
            var p = new Profil();
            ReglesQuetes.Echoir(p, v, Le(10), alea);
            p.Semaine = null; // finie, donc retirée par Avancer
            ReglesQuetes.Echoir(p, v, Le(11), alea);
            Assert.IsNull(p.Semaine);
            ReglesQuetes.Echoir(p, v, Le(14, 5), alea);
            Assert.IsNotNull(p.Semaine);
        }

        [Test]
        public void EspeceEtoile_AvecSeulementFroggy_DonneFroggy()
        {
            var fiche = v.QuetesJour.First(f => f.Espece == "*");
            for (int i = 0; i < 20; i++)
            {
                var q = ReglesQuetes.Tirer(new[] { fiche }, new Profil(), new List<string>(), alea);
                Assert.AreEqual("Froggy", q.Espece);
            }
        }

        [Test]
        public void EspeceEtoile_TireParmiLesEspecesPossedees()
        {
            var fiche = v.QuetesJour.First(f => f.Espece == "*");
            var p = new Profil { Especes = new List<string> { "Froggy", "Ouaouaron" } };
            var tirees = Enumerable.Range(0, 200)
                .Select(_ => ReglesQuetes.Tirer(new[] { fiche }, p, new List<string>(), alea).Espece).Distinct().ToList();
            CollectionAssert.AreEquivalent(new[] { "Froggy", "Ouaouaron" }, tirees);
        }

        [Test]
        public void EspeceNonPossedee_JamaisTiree()
        {
            var reserve = new[]
            {
                new FicheQuete { Id = "jour_dendrobate", Genre = "parties", Objectif = 2, Recompense = 50, Espece = "Dendrobate", Texte = "Joue {n} parties en {espece}" },
                new FicheQuete { Id = "jour_parties", Genre = "parties", Objectif = 3, Recompense = 50, Texte = "Joue {n} parties" },
            };
            for (int i = 0; i < 200; i++)
            {
                var q = ReglesQuetes.Tirer(reserve, new Profil(), new List<string>(), alea);
                Assert.AreEqual("jour_parties", q.Id);
            }
            var avec = new Profil { Especes = new List<string> { "Froggy", "Dendrobate" } };
            Assert.That(Enumerable.Range(0, 200).Any(_ => ReglesQuetes.Tirer(reserve, avec, new List<string>(), alea).Id == "jour_dendrobate"));
        }

        [Test]
        public void Tirer_ReserveEpuisee_RendNull()
        {
            var reserve = v.QuetesJour.Take(1).ToArray();
            Assert.IsNull(ReglesQuetes.Tirer(reserve, new Profil(), new List<string> { reserve[0].Id }, alea));
        }

        [Test]
        public void Changer_UneFoisParJour()
        {
            var p = new Profil();
            ReglesQuetes.Echoir(p, v, Le(10), alea);
            var avant = p.Jour.Select(q => q.Id).ToList();
            Assert.IsTrue(ReglesQuetes.Changer(p, 1, v, "2026-12-10", alea));
            Assert.AreNotEqual(avant[1], p.Jour[1].Id);
            CollectionAssert.DoesNotContain(avant, p.Jour[1].Id, "tirée parmi celles qu'on n'a pas");
            Assert.AreEqual("2026-12-10", p.ChangementDuJour);

            var apres = p.Jour[0].Id;
            Assert.IsFalse(ReglesQuetes.Changer(p, 0, v, "2026-12-10", alea));
            Assert.AreEqual(apres, p.Jour[0].Id);
            Assert.IsTrue(ReglesQuetes.Changer(p, 0, v, "2026-12-11", alea), "le lendemain, de nouveau");
        }

        [Test]
        public void Changer_ReserveEpuisee_RendFalse()
        {
            v.QuetesJour = v.QuetesJour.Take(3).ToArray();
            var p = new Profil();
            ReglesQuetes.Echoir(p, v, Le(10), alea);
            Assert.AreEqual(3, p.Jour.Count);
            var avant = p.Jour[0].Id;
            Assert.IsFalse(ReglesQuetes.Changer(p, 0, v, "2026-12-10", alea));
            Assert.AreEqual(avant, p.Jour[0].Id);
            Assert.IsNull(p.ChangementDuJour, "un changement raté ne compte pas");
        }

        [Test]
        public void Changer_IndexHorsDesQuetes_RendFalse()
        {
            var p = new Profil();
            ReglesQuetes.Echoir(p, v, Le(10), alea);
            Assert.IsFalse(ReglesQuetes.Changer(p, 3, v, "2026-12-10", alea));
            Assert.IsFalse(ReglesQuetes.Changer(p, -1, v, "2026-12-10", alea));
        }

        [Test]
        public void Avancer_QueteFinie_RapporteEtLibere()
        {
            var p = new Profil { Cookies = 10 };
            p.Jour.Add(new QueteEnCours { Id = "jour_parties", Progres = 2 });
            var avancees = ReglesQuetes.Avancer(p, Partie(), v);
            Assert.AreEqual(60, p.Cookies);
            Assert.IsEmpty(p.Jour);
            var a = avancees.Single();
            Assert.AreEqual("jour_parties", a.Id);
            Assert.IsTrue(a.Finie);
            Assert.AreEqual(3, a.Progres);
            Assert.AreEqual(3, a.Objectif);
            Assert.AreEqual(50, a.Recompense);
        }

        [Test]
        public void Avancer_QueteEnCours_AvanceSansRapporter()
        {
            var p = new Profil();
            p.Jour.Add(new QueteEnCours { Id = "jour_cookies", Progres = 12 });
            var a = ReglesQuetes.Avancer(p, Partie(score: 5), v).Single();
            Assert.AreEqual(17, p.Jour[0].Progres);
            Assert.IsFalse(a.Finie);
            Assert.AreEqual(0, p.Cookies);
        }

        [Test]
        public void Avancer_UnePartieFaitAvancerPlusieursQuetes()
        {
            var p = new Profil();
            p.Bienvenue.Add(new QueteEnCours { Id = "bienvenue_parties" });
            p.Jour.Add(new QueteEnCours { Id = "jour_parties" });
            p.Semaine = new QueteEnCours { Id = "semaine_parties", Progres = 14 };
            var avancees = ReglesQuetes.Avancer(p, Partie(), v);
            Assert.AreEqual(3, avancees.Count);
            Assert.IsNull(p.Semaine, "la quête de la semaine finie libère sa place");
            Assert.AreEqual(300, p.Cookies);
        }

        [Test]
        public void Avancer_FiltreDeMode()
        {
            var p = new Profil();
            p.Jour.Add(new QueteEnCours { Id = "jour_parties_2v2" });
            Assert.IsEmpty(ReglesQuetes.Avancer(p, Partie(), v));
            Assert.AreEqual(0, p.Jour[0].Progres);
            ReglesQuetes.Avancer(p, Partie(mode: "DeuxContreDeux"), v);
            Assert.AreEqual(1, p.Jour[0].Progres);
        }

        [Test]
        public void Avancer_FiltreDEspece()
        {
            var p = new Profil();
            p.Jour.Add(new QueteEnCours { Id = "jour_parties_espece", Espece = "Ouaouaron" });
            ReglesQuetes.Avancer(p, Partie(), v);
            Assert.AreEqual(0, p.Jour[0].Progres);
            ReglesQuetes.Avancer(p, Partie(espece: "Ouaouaron"), v);
            Assert.AreEqual(1, p.Jour[0].Progres);
        }

        [Test]
        public void Compte_SelonLeGenre()
        {
            FicheQuete F(string genre) => new FicheQuete { Id = "x", Genre = genre, Objectif = 9 };
            var q = new QueteEnCours { Id = "x" };
            Assert.AreEqual(1, ReglesQuetes.Compte(F("parties"), q, Partie()));
            Assert.AreEqual(0, ReglesQuetes.Compte(F("victoires"), q, Partie()));
            Assert.AreEqual(1, ReglesQuetes.Compte(F("victoires"), q, Partie(place: 1, victoire: true)));
            Assert.AreEqual(1, ReglesQuetes.Compte(F("podiums"), q, Partie(place: 2)));
            Assert.AreEqual(0, ReglesQuetes.Compte(F("podiums"), q, Partie(place: 3)));
            Assert.AreEqual(0, ReglesQuetes.Compte(F("podiums"), q, Partie(mode: "DeuxContreDeux", place: 2)),
                "en 2v2, seule l'équipe gagnante fait un podium");
            Assert.AreEqual(1, ReglesQuetes.Compte(F("podiums"), q, Partie(mode: "UnContreUn", place: 1, victoire: true)));
            Assert.AreEqual(0, ReglesQuetes.Compte(F("podiums"), q, Partie(mode: "UnContreUn", place: 2)));
            Assert.AreEqual(7, ReglesQuetes.Compte(F("cookies"), q, Partie(score: 7)));
            Assert.AreEqual(2, ReglesQuetes.Compte(F("sacres"), q, Partie(sacres: 2)));
            Assert.AreEqual(0, ReglesQuetes.Compte(F("torgnoles"), q, Partie()), "un genre inconnu ne compte rien");
        }

        [Test]
        public void Fiche_CherchDansLesTroisReserves()
        {
            Assert.AreEqual("bienvenue_sacre", ReglesQuetes.Fiche("bienvenue_sacre", v).Id);
            Assert.AreEqual("jour_cookies", ReglesQuetes.Fiche("jour_cookies", v).Id);
            Assert.AreEqual("semaine_sacres", ReglesQuetes.Fiche("semaine_sacres", v).Id);
            Assert.IsNull(ReglesQuetes.Fiche("inconnue", v));
        }
    }
}
