using System;
using System.Collections.Generic;
using Froggy.Interface;
using Froggy.Progression;
using NUnit.Framework;

namespace Froggy.Outils.Tests
{
    /// <summary>Les textes de la progression (PROGRESSION.md, section 5) : barre, niveau, quêtes, gains de fin.</summary>
    public class ContenuProgressionTests
    {
        // les gains du 1er d'une partie à 4 sans bots (GainsTests.Premier_A4_SansBots), un niveau passé et une quête finie
        private static GainsPartie Premier()
        {
            var g = new GainsPartie
            {
                Comptee = true, Victoire = true, PremiereVictoireDuJour = true,
                XpPartie = 50, XpPlace = 50, XpPremiereVictoire = 100,
                CookiesGagnes = 8, CookiesPartie = 5, CookiesVictoire = 10, CookiesPremiereVictoire = 50,
                NiveauAvant = 4, NiveauApres = 5,
            };
            g.Quetes.Add(new AvanceeQuete
            {
                Id = "jour_cookies", Texte = "Gagne {n} cookies", Progres = 20, Objectif = 20, Recompense = 50, Finie = true,
            });
            g.CookiesQuetes = 50;
            return g;
        }

        [Test]
        public void LignesGains_PremierAvecTout()
        {
            CollectionAssert.AreEqual(new[]
            {
                "+200 XP", "Niveau 5 atteint !", "+8 cookies", "+5 partie", "+10 victoire", "+50 1re du jour",
                "Gagne 20 cookies : réussie ! +50",
            }, ContenuProgression.LignesGains(Premier()));
        }

        [Test]
        public void LesTextesNUtilisentQueDesSignesDeLaPoliceDuMenu()
        {
            // Nunito (police du menu et du HUD) n'a ni « ✔ », ni « → », ni les lettres en exposant « ʳᵉ » : ils ne
            // s'afficheraient pas (EcranSolo dessine sa coche pour la même raison)
            string tout = string.Join("|", ContenuProgression.LignesGains(Premier()))
                          + ContenuProgression.Calcul + ContenuProgression.HorsLigneFin + ContenuProgression.HorsLigneAccueil
                          + ContenuProgression.DeblocageSansReseau("Ouaouaron");
            foreach (char c in "✔✓→ʳᵉ") StringAssert.DoesNotContain(c.ToString(), tout);
        }

        [Test]
        public void DeblocageSansReseau_NommeLEspeceEtRassureSurLesCookies()
        {
            string t = ContenuProgression.DeblocageSansReseau("Ouaouaron");
            StringAssert.Contains("Ouaouaron", t);
            StringAssert.Contains("réseau", t);
            StringAssert.Contains("cookies", t);
            Assert.AreNotEqual(ContenuProgression.HorsLigneAccueil, t);
        }

        [Test]
        public void LignesGains_NonComptee()
        {
            var g = new GainsPartie { Comptee = false, Refus = "partie trop courte" };
            CollectionAssert.AreEqual(new[] { ContenuProgression.NonComptee }, ContenuProgression.LignesGains(g));
        }

        [Test]
        public void LignesGains_SansBonus_NiVictoireNiPremiereDuJour()
        {
            var g = new GainsPartie { Comptee = true, XpPartie = 50, CookiesGagnes = 0, CookiesPartie = 5, NiveauAvant = 2, NiveauApres = 2 };
            CollectionAssert.AreEqual(new[] { "+50 XP", "+0 cookies", "+5 partie" }, ContenuProgression.LignesGains(g));
        }

        [Test]
        public void LignesGains_QueteEnCours_ProgresSurObjectif()
        {
            var g = new GainsPartie { Comptee = true, XpPartie = 50, CookiesPartie = 5 };
            g.Quetes.Add(new AvanceeQuete { Texte = "Joue {n} parties", Progres = 2, Objectif = 3, Recompense = 50 });
            StringAssert.Contains("Joue 3 parties 2 / 3", string.Join("|", ContenuProgression.LignesGains(g)));
        }

        [Test]
        public void LignesGains_EspeceParSonNomAffiche()
        {
            var g = new GainsPartie { Comptee = true, XpPartie = 50 };
            g.Quetes.Add(new AvanceeQuete { Texte = "Gagne avec {espece}", Espece = "RainetteDuJapon", Progres = 0, Objectif = 1 });
            StringAssert.Contains("Gagne avec Rainette du Japon 0 / 1", string.Join("|", ContenuProgression.LignesGains(g)));
        }

        [Test]
        public void LignesGains_SansReponse_Vide()
        {
            Assert.IsEmpty(ContenuProgression.LignesGains(null));
        }

        [Test]
        public void RangeesGains_XpPuisCookiesPuisQuetes()
        {
            CollectionAssert.AreEqual(new[]
            {
                "+200 XP   Niveau 5 atteint !",
                "+8 cookies   +5 partie   +10 victoire   +50 1re du jour",
                "Gagne 20 cookies : réussie ! +50",
            }, ContenuProgression.RangeesGains(Premier(), 4));
        }

        [Test]
        public void RangeesGains_TropDeQuetes_LesFiniesDAbordPuisLeReste()
        {
            var g = Premier();
            g.Quetes.Insert(0, new AvanceeQuete { Texte = "Joue {n} parties", Progres = 1, Objectif = 3 });
            g.Quetes.Add(new AvanceeQuete { Texte = "Gagne {n} parties", Progres = 1, Objectif = 7 });
            g.Quetes.Add(new AvanceeQuete { Texte = "Attrape un cookie sacré", Progres = 0, Objectif = 1 });
            var r = ContenuProgression.RangeesGains(g, 4);
            Assert.AreEqual(4, r.Count);
            Assert.AreEqual("Gagne 20 cookies : réussie ! +50", r[2]);
            Assert.AreEqual("… et 3 autres quêtes", r[3]);
        }

        [Test]
        public void Barre_XpSurPalier()
        {
            Assert.AreEqual("320 / 600 XP", ContenuProgression.Barre(320, 600));
        }

        [Test]
        public void Niveau_SonNumero()
        {
            Assert.AreEqual("Niveau 4", ContenuProgression.Niveau(4));
        }

        [Test]
        public void ProchaineQuete_EnHeuresArrondiesAuDessus()
        {
            Assert.AreEqual("Nouvelle quête dans 9 h (3 au plus)", ContenuProgression.ProchaineQuete(TimeSpan.FromHours(9), 2, 3));
            Assert.AreEqual("Nouvelle quête dans 9 h (3 au plus)",
                ContenuProgression.ProchaineQuete(TimeSpan.FromHours(8) + TimeSpan.FromMinutes(20), 1, 3));
        }

        [Test]
        public void ProchaineQuete_MoinsDUneHeure_EnMinutes()
        {
            Assert.AreEqual("Nouvelle quête dans 40 min (3 au plus)", ContenuProgression.ProchaineQuete(TimeSpan.FromMinutes(40), 2, 3));
        }

        [Test]
        public void ProchaineQuete_DejaAuMaximum_Rien()
        {
            Assert.AreEqual("", ContenuProgression.ProchaineQuete(TimeSpan.FromHours(5), 3, 3));
        }

        [Test]
        public void QuetesEnCours_BienvenueJourEtSemaine()
        {
            var p = new Profil();
            p.Bienvenue.Add(new QueteEnCours { Id = "a" });
            p.Jour.Add(new QueteEnCours { Id = "b" });
            p.Jour.Add(new QueteEnCours { Id = "c" });
            p.Semaine = new QueteEnCours { Id = "d" };
            Assert.AreEqual(4, ContenuProgression.QuetesEnCours(p));
            Assert.AreEqual(0, ContenuProgression.QuetesEnCours(null));
            Assert.AreEqual("Quêtes (4)", ContenuProgression.BoutonQuetes(4));
        }

        [Test]
        public void ResteSemaine_JoursAvantLundi()
        {
            Assert.AreEqual("(4 j)", ContenuProgression.ResteSemaine("2026-12-07", "2026-12-10"));   // jeudi
            Assert.AreEqual("(1 j)", ContenuProgression.ResteSemaine("2026-12-07", "2026-12-13"));   // dimanche
            Assert.AreEqual("", ContenuProgression.ResteSemaine(null, "2026-12-10"));
        }

        [Test]
        public void TexteQuete_ObjectifEtEspeceDeLaQueteTiree()
        {
            var f = new FicheQuete { Id = "jour_parties_espece", Texte = "Joue {n} parties avec {espece}", Objectif = 2, Espece = "*" };
            var q = new QueteEnCours { Id = f.Id, Espece = "Ouaouaron" };
            Assert.AreEqual("Joue 2 parties avec Ouaouaron", ContenuProgression.TexteQuete(f, q));
        }
    }
}
