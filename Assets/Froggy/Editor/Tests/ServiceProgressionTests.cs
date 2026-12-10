using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Froggy.Progression;
using NUnit.Framework;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Progression (PROGRESSION.md, section 8) : le service qui enchaîne les règles, comme le module Cloud Code le fera
    /// tourner chez Unity, sur un faux stockage en mémoire (aucun test n'appelle Unity Gaming Services). On y vérifie
    /// les cas qui pourraient faire perdre quelque chose à un joueur.
    /// </summary>
    public class ServiceProgressionTests
    {
        /// <summary>Un stockage en mémoire qui garde du JSON (comme Cloud Save) et compte les écritures.</summary>
        public sealed class FauxStockage : IStockageProgression
        {
            public string Profil, Partie, Tickets;
            public int EcrituresProfil, EcrituresTickets;
            public bool Panne;

            public Task<Profil> LireProfil()
            {
                if (Panne) throw new IOException("Cloud Save ne répond pas");
                return Task.FromResult(ProgressionJson.LireProfil(Profil));
            }

            public Task EcrireProfil(Profil p)
            {
                EcrituresProfil++;
                Profil = ProgressionJson.Ecrire(p);
                return Task.CompletedTask;
            }

            public Task<PartieOuverte> LirePartieOuverte() =>
                Task.FromResult(ProgressionJson.Lire<PartieOuverte>(Partie));

            public Task EcrirePartieOuverte(PartieOuverte p)
            {
                Partie = p == null ? null : ProgressionJson.Ecrire(p);
                return Task.CompletedTask;
            }

            public Task<List<TicketHorsLigne>> LireTickets() =>
                Task.FromResult(ProgressionJson.Lire<List<TicketHorsLigne>>(Tickets));

            public Task EcrireTickets(List<TicketHorsLigne> t)
            {
                EcrituresTickets++;
                Tickets = ProgressionJson.Ecrire(t);
                return Task.CompletedTask;
            }
        }

        private ValeursProgression v;
        private FauxStockage stockage;
        private DateTime maintenant;

        [SetUp]
        public void Preparer()
        {
            v = ValeursProgression.DepuisRc(File.ReadAllText("Assets/Froggy/Services/Progression.rc"));
            stockage = new FauxStockage();
            maintenant = new DateTime(2026, 12, 10, 20, 0, 0, DateTimeKind.Utc);
        }

        private ServiceProgression Service(string environnement = "development") =>
            new ServiceProgression(stockage, v, () => maintenant, environnement, new Random(3));

        private static T Attendre<T>(Task<T> t) => t.GetAwaiter().GetResult();

        private static ResumePartie Resume(string numero, int place = 1, bool victoire = true, int score = 8) =>
            new ResumePartie
            {
                Numero = numero, Mode = "QuatreJoueurs", Espece = "Froggy", Joueurs = 4, Bots = 0, Place = place,
                Score = score, Victoire = victoire,
            };

        [Test]
        public void PremierAppel_CreeEtEcritLeProfil()
        {
            var r = Attendre(Service().Profil());
            Assert.AreEqual(1, stockage.EcrituresProfil);
            Assert.IsNotNull(stockage.Profil);
            Assert.AreEqual(1, r.Profil.Niveau);
            Assert.AreEqual(5, r.Profil.Bienvenue.Count);
            Assert.AreEqual(3, r.Profil.Jour.Count);
            Assert.AreEqual(2000, r.PrixEspece);
            Assert.AreEqual(v.XpParNiveau, r.XpParNiveau);
            Assert.AreEqual(4, r.HeureRemiseUtc);
            Assert.AreEqual(v.QuetesJourMax, r.QuetesJourMax);
            Assert.Greater(r.QuetesJourMax, 0);
            Assert.AreEqual(17, r.Fiches.Length, "toutes les fiches, pour écrire les textes des quêtes");
            Assert.AreEqual(maintenant, r.MaintenantUtc);
            Assert.IsNull(r.Erreur);
        }

        [Test]
        public void DeuxiemeAppelDuMemeJour_NEcritRien()
        {
            Attendre(Service().Profil());
            Attendre(Service().Profil());
            Assert.AreEqual(1, stockage.EcrituresProfil);
        }

        [Test]
        public void PanneDeLecture_NeRemplacePasLeProfil()
        {
            Attendre(Service().Profil());
            var avant = stockage.Profil;
            stockage.Panne = true;
            Assert.Throws<IOException>(() => Attendre(Service().Profil()));
            Assert.Throws<IOException>(() => Attendre(Service().FinirPartie(Resume("x"))));
            Assert.AreEqual(1, stockage.EcrituresProfil, "EcrireProfil n'est jamais appelé après une panne");
            Assert.AreEqual(avant, stockage.Profil);
        }

        [Test]
        public void PartieComplete()
        {
            var s = Service();
            Attendre(s.Profil());
            var numero = Attendre(s.CommencerPartie());
            Assert.That(numero, Has.Length.EqualTo(32));
            Assert.IsNotNull(stockage.Partie);
            maintenant = maintenant.AddSeconds(150);
            var g = Attendre(s.FinirPartie(Resume(numero)));
            Assert.IsTrue(g.Comptee, g.Refus);
            Assert.AreEqual(200, g.XpTotal);
            Assert.IsNull(stockage.Partie, "la partie ouverte est effacée");
            var p = ProgressionJson.LireProfil(stockage.Profil);
            Assert.AreEqual(1, p.Parties);
            Assert.AreEqual(1, p.Victoires);
            Assert.AreEqual(g.Profil.Cookies, p.Cookies);
            Assert.That(g.CookiesQuetes, Is.GreaterThanOrEqualTo(600), "joue ta première partie, gagne une partie");
            Assert.AreEqual(g.CookiesTotal, p.Cookies, "le profil neuf partait de zéro");
            Assert.That(g.Quetes.Any(q => q.Id == "bienvenue_premiere_partie" && q.Finie));
        }

        [Test]
        public void Fin_RendLXpDAvantEtLesPaliers_PourLaBarreDeFin()
        {
            stockage.Profil = ProgressionJson.Ecrire(new Profil { Niveau = 1, XpDansNiveau = 250 });
            var s = Service();
            var numero = Attendre(s.CommencerPartie());
            maintenant = maintenant.AddSeconds(150);
            var g = Attendre(s.FinirPartie(Resume(numero)));
            Assert.IsTrue(g.Comptee, g.Refus);
            Assert.AreEqual(1, g.NiveauAvant);
            Assert.AreEqual(250, g.XpDansNiveauAvant);
            Assert.AreEqual(2, g.NiveauApres, "250 + 200 XP passent le palier de 300");
            CollectionAssert.AreEqual(v.XpParNiveau, g.XpParNiveau);

            // refusée : pas de montée, mais les paliers servent à l'en-tête
            var refus = Attendre(s.FinirPartie(Resume("inventé")));
            Assert.IsFalse(refus.Comptee);
            CollectionAssert.AreEqual(v.XpParNiveau, refus.XpParNiveau);
        }

        [Test]
        public void NumeroDejaUtilise_EstRefuse()
        {
            var s = Service();
            var numero = Attendre(s.CommencerPartie());
            maintenant = maintenant.AddSeconds(150);
            Assert.IsTrue(Attendre(s.FinirPartie(Resume(numero))).Comptee);
            var apres = stockage.Profil;
            int ecritures = stockage.EcrituresProfil;
            var deuxieme = Attendre(s.FinirPartie(Resume(numero)));
            Assert.IsFalse(deuxieme.Comptee);
            Assert.IsNotNull(deuxieme.Refus);
            Assert.AreEqual(apres, stockage.Profil, "le profil reste le même");
            Assert.AreEqual(ecritures, stockage.EcrituresProfil);
        }

        [Test]
        public void PartieTropCourte_EstRefusee()
        {
            var s = Service();
            Attendre(s.Profil());
            var numero = Attendre(s.CommencerPartie());
            maintenant = maintenant.AddSeconds(30);
            var g = Attendre(s.FinirPartie(Resume(numero)));
            Assert.IsFalse(g.Comptee);
            Assert.AreEqual(0, ProgressionJson.LireProfil(stockage.Profil).Parties);
        }

        [Test]
        public void SansPartieOuverte_EstRefusee()
        {
            var g = Attendre(Service().FinirPartie(Resume("inventé")));
            Assert.IsFalse(g.Comptee);
            Assert.AreEqual(0, stockage.EcrituresProfil);
        }

        [Test]
        public void FinApresRemise_CompteLeNouveauJour()
        {
            // Seules les deux quêtes de 2v2 sont dans la réserve du jour : une partie à 4 ne les fait pas avancer.
            v.QuetesJour = v.QuetesJour.Where(f => f.Mode == "DeuxContreDeux").ToArray();
            maintenant = new DateTime(2026, 12, 10, 3, 0, 0, DateTimeKind.Utc); // encore le 9 décembre de jeu
            var s = Service();
            Attendre(s.Profil());
            var p = ProgressionJson.LireProfil(stockage.Profil);
            p.Jour.RemoveAt(0);
            p.PremiereVictoire = "2026-12-09";
            stockage.Profil = ProgressionJson.Ecrire(p);

            maintenant = new DateTime(2026, 12, 10, 3, 58, 0, DateTimeKind.Utc);
            var numero = Attendre(s.CommencerPartie());
            maintenant = new DateTime(2026, 12, 10, 4, 1, 0, DateTimeKind.Utc);
            var g = Attendre(s.FinirPartie(Resume(numero)));

            Assert.IsTrue(g.Comptee, g.Refus);
            Assert.AreEqual(100, g.XpPremiereVictoire, "première victoire du nouveau jour");
            Assert.AreEqual(50, g.CookiesPremiereVictoire);
            Assert.AreEqual(2, g.Profil.Jour.Count, "une quête du jour s'est ajoutée");
            Assert.AreEqual("2026-12-10", g.Profil.DernierJour);
            Assert.AreEqual("2026-12-10", g.Profil.PremiereVictoire);
        }

        [Test]
        public void ChangerQuete_UneFoisParJour()
        {
            var s = Service();
            var avant = Attendre(s.Profil()).Profil.Jour[0].Id;
            var r = Attendre(s.ChangerQuete(0));
            Assert.IsNull(r.Erreur);
            Assert.AreNotEqual(avant, r.Profil.Jour[0].Id);
            var encore = Attendre(s.ChangerQuete(1));
            Assert.IsNotNull(encore.Erreur);
        }

        [Test]
        public void Debloquer_SansAssez_Erreur()
        {
            var s = Service();
            Attendre(s.Profil());
            int ecritures = stockage.EcrituresProfil;
            var r = Attendre(s.DebloquerEspece("Ouaouaron"));
            Assert.AreEqual("pas assez de cookies", r.Erreur);
            Assert.AreEqual(ecritures, stockage.EcrituresProfil);
            CollectionAssert.DoesNotContain(r.Profil.Especes, "Ouaouaron");
        }

        [Test]
        public void Debloquer_AvecAssez_Debloque()
        {
            var s = Service();
            Attendre(s.Profil());
            Attendre(s.OutilsDev("cookies", 2500));
            var r = Attendre(s.DebloquerEspece("Ouaouaron"));
            Assert.IsNull(r.Erreur);
            Assert.AreEqual(500, r.Profil.Cookies);
            CollectionAssert.Contains(ProgressionJson.LireProfil(stockage.Profil).Especes, "Ouaouaron");
        }

        [Test]
        public void OutilsDev_EnProduction_Refuse()
        {
            var s = Service(ServiceProgression.Production);
            var r = Attendre(s.OutilsDev("cookies", 2000));
            Assert.IsNotNull(r.Erreur);
            Assert.AreEqual(0, stockage.EcrituresProfil, "rien n'est écrit");
            Assert.IsNull(stockage.Profil);
            Assert.IsNotNull(Attendre(Service(null).OutilsDev("cookies", 2000)).Erreur, "sans environnement, refusé aussi");
        }

        [Test]
        public void OutilsDev_Cookies_EtZero()
        {
            var s = Service();
            Assert.AreEqual(2000, Attendre(s.OutilsDev("cookies", 2000)).Profil.Cookies);
            var zero = Attendre(s.OutilsDev("zero", 0)).Profil;
            Assert.AreEqual(0, zero.Cookies);
            Assert.AreEqual(3, zero.Jour.Count, "un profil neuf, avec ses quêtes");
            Assert.IsNotNull(Attendre(s.OutilsDev("inconnue", 0)).Erreur);
        }

        [Test]
        public void OutilsDev_Jour_AjouteUneQuete()
        {
            var s = Service();
            var p = Attendre(s.Profil()).Profil;
            p.Jour.RemoveAt(0);
            stockage.Profil = ProgressionJson.Ecrire(p);
            var r = Attendre(s.OutilsDev("jour", 0));
            Assert.IsNull(r.Erreur);
            Assert.AreEqual(3, r.Profil.Jour.Count);
        }

        [Test]
        public void OutilsDev_Semaine_TireUneNouvelleQuete()
        {
            var s = Service();
            Attendre(s.Profil());
            var p = ProgressionJson.LireProfil(stockage.Profil);
            p.Semaine = null; // finie
            stockage.Profil = ProgressionJson.Ecrire(p);
            Assert.IsNotNull(Attendre(s.OutilsDev("semaine", 0)).Profil.Semaine);
        }
    }
}
