using System.Collections.Generic;
using System.IO;
using System.Linq;
using Froggy.Progression;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Progression (Docs/Design/PROGRESSION.md, sections 7 et 8) : les valeurs du dépôt (le fichier Remote Config), la
    /// lecture prudente des clés du tableau de bord, et le format du profil gardé chez Unity.
    /// </summary>
    public class ProgressionValeursTests
    {
        private const string CheminRc = "Assets/Froggy/Services/Progression.rc";

        private static ValeursProgression Depot() => ValeursProgression.DepuisRc(File.ReadAllText(CheminRc));

        [Test]
        public void FichierDuDepot_DonneLesValeursDuDesign()
        {
            var v = Depot();
            Assert.AreEqual(new[] { 300, 450, 600, 700, 800, 900, 1000, 1100, 1150 }, v.XpParNiveau);
            Assert.AreEqual(new[] { 50, 25, 10, 0 }, v.XpBonusPlace);
            Assert.AreEqual(50, v.XpPartieFinie);
            Assert.AreEqual(100, v.XpPremiereVictoire);
            Assert.AreEqual(1, v.CookiesParCookieGagne);
            Assert.AreEqual(5, v.CookiesPartieFinie);
            Assert.AreEqual(10, v.CookiesVictoire);
            Assert.AreEqual(50, v.CookiesPremiereVictoire);
            Assert.AreEqual(2000, v.PrixEspece);
            Assert.AreEqual(1f, v.GainsContreBots);
            Assert.AreEqual(1, v.QuetesParJour);
            Assert.AreEqual(3, v.QuetesJourMax);
            Assert.AreEqual(4, v.HeureRemiseUtc);
            Assert.AreEqual(90, v.DureeMinPartieS);
            Assert.AreEqual(40, v.CookiesMaxParPartie);
            Assert.AreEqual(6, v.SacresMaxParPartie);
            Assert.AreEqual(10, v.TicketsHorsLigne);
            Assert.AreEqual(5, v.QuetesBienvenue.Length);
            Assert.AreEqual(9, v.QuetesJour.Length);
            Assert.AreEqual(3, v.QuetesSemaine.Length);
            Assert.AreEqual(1500, v.QuetesBienvenue.Sum(q => q.Recompense));
        }

        [Test]
        public void FichierDuDepot_QuetesBienFormees()
        {
            var v = Depot();
            var genres = new[] { "parties", "victoires", "podiums", "cookies", "sacres" };
            var toutes = v.QuetesBienvenue.Concat(v.QuetesJour).Concat(v.QuetesSemaine).ToList();
            Assert.AreEqual(toutes.Count, toutes.Select(q => q.Id).Distinct().Count(), "identifiants uniques");
            foreach (var q in v.QuetesBienvenue) StringAssert.StartsWith("bienvenue_", q.Id);
            foreach (var q in v.QuetesJour) StringAssert.StartsWith("jour_", q.Id);
            foreach (var q in v.QuetesSemaine) StringAssert.StartsWith("semaine_", q.Id);
            foreach (var q in toutes)
            {
                CollectionAssert.Contains(genres, q.Genre, q.Id);
                Assert.That(q.Objectif, Is.GreaterThan(0), q.Id);
                Assert.That(q.Recompense, Is.GreaterThan(0), q.Id);
                Assert.That(q.Texte, Is.Not.Empty, q.Id);
            }
            // Le design (section 6) : une quête de 2v2 et une quête d'espèce possédée, au moins.
            Assert.That(v.QuetesJour.Any(q => q.Mode == "DeuxContreDeux"));
            Assert.That(v.QuetesJour.Any(q => q.Espece == "*" && q.Texte.Contains("{espece}")));
        }

        [Test]
        public void CleMalEcrite_ReprendLaValeurDuDepot()
        {
            var repli = Depot();
            var entrees = new JObject
            {
                ["xp_par_niveau"] = "pas du json",
                ["xp_bonus_place"] = new JArray(), // vide : inutilisable
                ["xp_partie_finie"] = 70,
                ["quetes_jour"] = "[{\"id\": ",
                // prix_espece absent
            };
            var v = ValeursProgression.Lire(entrees, repli);
            Assert.AreEqual(repli.XpParNiveau, v.XpParNiveau);
            Assert.AreEqual(repli.XpBonusPlace, v.XpBonusPlace);
            Assert.AreEqual(repli.PrixEspece, v.PrixEspece);
            Assert.AreEqual(repli.QuetesJour.Length, v.QuetesJour.Length);
            Assert.AreEqual(70, v.XpPartieFinie, "une clé bien écrite garde sa valeur");
        }

        [Test]
        public void PalierNulOuNegatif_ReprendLaValeurDuDepot()
        {
            var repli = Depot();
            var v = ValeursProgression.Lire(new JObject { ["xp_par_niveau"] = new JArray(300, 0, 600) }, repli);
            Assert.AreEqual(repli.XpParNiveau, v.XpParNiveau);
        }

        [Test]
        public void ListesEnTexte_SontLues()
        {
            // Le tableau de bord peut rendre une valeur JSON sous forme de texte.
            var v = ValeursProgression.Lire(new JObject { ["xp_par_niveau"] = "[10, 20]" }, Depot());
            Assert.AreEqual(new[] { 10, 20 }, v.XpParNiveau);
        }

        private static Profil ProfilComplet() => new Profil
        {
            Niveau = 4,
            XpDansNiveau = 320,
            Cookies = 545,
            Parties = 37,
            Victoires = 9,
            Especes = new List<string> { "Froggy", "Ouaouaron" },
            BienvenueDonnee = true,
            Bienvenue = new List<QueteEnCours> { new QueteEnCours { Id = "bienvenue_sacre", Progres = 0 } },
            Jour = new List<QueteEnCours>
            {
                new QueteEnCours { Id = "jour_parties_2v2", Progres = 1 },
                new QueteEnCours { Id = "jour_parties_espece", Progres = 1, Espece = "Ouaouaron" },
            },
            Semaine = new QueteEnCours { Id = "semaine_sacres", Progres = 2 },
            DernierJour = "2026-12-10",
            DerniereSemaine = "2026-12-07",
            ChangementDuJour = "2026-12-10",
            PremiereVictoire = "2026-12-09",
        };

        [Test]
        public void Profil_AllerRetour_GardeTout()
        {
            var p = ProfilComplet();
            var lu = ProgressionJson.LireProfil(ProgressionJson.Ecrire(p));
            Assert.AreEqual(Profil.VersionActuelle, lu.Version);
            Assert.AreEqual(4, lu.Niveau);
            Assert.AreEqual(320, lu.XpDansNiveau);
            Assert.AreEqual(545, lu.Cookies);
            Assert.AreEqual(37, lu.Parties);
            Assert.AreEqual(9, lu.Victoires);
            CollectionAssert.AreEqual(p.Especes, lu.Especes);
            Assert.IsTrue(lu.BienvenueDonnee);
            Assert.AreEqual("bienvenue_sacre", lu.Bienvenue.Single().Id);
            Assert.AreEqual(2, lu.Jour.Count);
            Assert.AreEqual("jour_parties_2v2", lu.Jour[0].Id);
            Assert.AreEqual(1, lu.Jour[0].Progres);
            Assert.IsNull(lu.Jour[0].Espece);
            Assert.AreEqual("Ouaouaron", lu.Jour[1].Espece);
            Assert.AreEqual("semaine_sacres", lu.Semaine.Id);
            Assert.AreEqual(2, lu.Semaine.Progres);
            Assert.AreEqual("2026-12-10", lu.DernierJour);
            Assert.AreEqual("2026-12-07", lu.DerniereSemaine);
            Assert.AreEqual("2026-12-10", lu.ChangementDuJour);
            Assert.AreEqual("2026-12-09", lu.PremiereVictoire);
        }

        [Test]
        public void Profil_JsonSuitLeSchemaDuDesign()
        {
            var p = ProfilComplet();
            var o = JObject.Parse(ProgressionJson.Ecrire(p));
            Assert.AreEqual(1, (int)o["version"]);
            Assert.AreEqual(4, (int)o["niveau"]);
            Assert.AreEqual(320, (int)o["xpDansNiveau"]);
            Assert.AreEqual(p.Cookies, (int)o["monnaie"]["cookies"]);
            Assert.AreEqual("Ouaouaron", (string)o["especes"][1]);
            Assert.AreEqual(true, (bool)o["quetes"]["bienvenueDonnee"]);
            Assert.AreEqual("bienvenue_sacre", (string)o["quetes"]["bienvenue"][0]["id"]);
            Assert.AreEqual(1, (int)o["quetes"]["jour"][0]["progres"]);
            Assert.AreEqual(2, (int)o["quetes"]["semaine"]["progres"]);
            Assert.AreEqual("2026-12-10", (string)o["quetes"]["dernierJour"]);
            Assert.AreEqual("2026-12-07", (string)o["quetes"]["derniereSemaine"]);
            Assert.AreEqual("2026-12-10", (string)o["quetes"]["changementDuJour"]);
            Assert.AreEqual("2026-12-09", (string)o["premiereVictoire"]);
            Assert.AreEqual(37, (int)o["parties"]);
            Assert.AreEqual(9, (int)o["victoires"]);
        }

        [Test]
        public void ProfilVide_RendNull()
        {
            Assert.IsNull(ProgressionJson.LireProfil(null));
            Assert.IsNull(ProgressionJson.LireProfil(""));
        }

        [Test]
        public void ProfilDUneVersionAncienne_SeConvertitSansRienPerdre()
        {
            // Un profil sans numéro de version (avant la version 1) et sans Froggy dans ses espèces.
            const string ancien = "{\"niveau\": 3, \"xpDansNiveau\": 120, \"monnaie\": {\"cookies\": 80}, " +
                                  "\"especes\": [\"Dendrobate\"], \"parties\": 12, \"victoires\": 2}";
            var lu = ProgressionJson.LireProfil(ancien);
            Assert.AreEqual(Profil.VersionActuelle, lu.Version);
            Assert.AreEqual(3, lu.Niveau);
            Assert.AreEqual(120, lu.XpDansNiveau);
            Assert.AreEqual(80, lu.Cookies);
            Assert.AreEqual(12, lu.Parties);
            CollectionAssert.AreEquivalent(new[] { "Froggy", "Dendrobate" }, lu.Especes);
            Assert.IsNotNull(lu.Bienvenue);
            Assert.IsNotNull(lu.Jour);
            Assert.IsFalse(lu.BienvenueDonnee, "un profil d'avant les quêtes de bienvenue les reçoit une fois");
        }

        [Test]
        public void ProfilIllisible_LeveUneErreur_JamaisNull()
        {
            // « Absent » et « erreur » ne se confondent pas : un profil abîmé ne doit pas passer pour un profil neuf.
            Assert.Catch<Newtonsoft.Json.JsonException>(() => ProgressionJson.LireProfil("{\"niveau\": "));
        }

        [Test]
        public void ResumeEtGains_AllerRetour()
        {
            var r = new ResumePartie
            {
                Numero = "abc", Mode = "DeuxContreDeux", Espece = "Ouaouaron", Joueurs = 4, Bots = 3, Place = 1,
                Score = 8, Sacres = 1, Victoire = true,
            };
            var lu = ProgressionJson.Lire<ResumePartie>(ProgressionJson.Ecrire(r));
            Assert.AreEqual("abc", lu.Numero);
            Assert.AreEqual("DeuxContreDeux", lu.Mode);
            Assert.AreEqual("Ouaouaron", lu.Espece);
            Assert.AreEqual(3, lu.Bots);
            Assert.AreEqual(8, lu.Score);
            Assert.IsTrue(lu.Victoire);

            var g = new GainsPartie { Comptee = true, XpPartie = 50, CookiesGagnes = 8, NiveauAvant = 1, NiveauApres = 2 };
            g.Quetes.Add(new AvanceeQuete { Id = "jour_cookies", Texte = "Gagne 20 cookies", Progres = 20, Objectif = 20, Recompense = 50, Finie = true });
            g.Profil = ProfilComplet();
            var lg = ProgressionJson.Lire<GainsPartie>(ProgressionJson.Ecrire(g));
            Assert.IsTrue(lg.Comptee);
            Assert.AreEqual(50, lg.XpTotal);
            Assert.AreEqual(2, lg.NiveauApres);
            Assert.IsTrue(lg.Quetes.Single().Finie);
            Assert.AreEqual(545, lg.Profil.Cookies, "le profil garde son schéma dans une réponse");
            Assert.AreEqual("Ouaouaron", lg.Profil.Jour[1].Espece);
        }
    }
}
