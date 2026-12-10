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
    /// L'XP des parties hors ligne (PROGRESSION.md, section 13, option B choisie par Florent le 10 décembre) : le
    /// serveur donne des tickets à usage unique ; à la reconnexion, il croit les parties notées avec un ticket qu'il a
    /// émis, si elles sont plausibles et si le temps écoulé le permet. Il n'ajoute que l'XP de la partie (ni première
    /// victoire du jour, ni cookies, ni quêtes, ni compteurs).
    /// </summary>
    public class HorsLigneTests
    {
        private ValeursProgression v;
        private ServiceProgressionTests.FauxStockage stockage;
        private DateTime maintenant;

        [SetUp]
        public void Preparer()
        {
            v = ValeursProgression.DepuisRc(File.ReadAllText("Assets/Froggy/Services/Progression.rc"));
            stockage = new ServiceProgressionTests.FauxStockage();
            maintenant = new DateTime(2026, 12, 10, 20, 0, 0, DateTimeKind.Utc);
        }

        private ServiceProgression Service() => new ServiceProgression(stockage, v, () => maintenant, "development", new Random(3));

        private static T Attendre<T>(Task<T> t) => t.GetAwaiter().GetResult();

        private static PartieHorsLigne Partie(string ticket, int place = 1, int duree = 180, int score = 8, int bots = 3) =>
            new PartieHorsLigne
            {
                Ticket = ticket, DureeS = duree,
                Resume = new ResumePartie
                {
                    Mode = "QuatreJoueurs", Espece = "Froggy", Joueurs = 4, Bots = bots, Place = place, Score = score,
                    Victoire = place == 1,
                },
            };

        private string[] Tickets() => Attendre(Service().Profil()).Tickets;

        private ReponseProfil Recuperer(params PartieHorsLigne[] parties) =>
            Attendre(Service().RecupererHorsLigne(parties.ToList()));

        private Profil Garde() => ProgressionJson.LireProfil(stockage.Profil);

        [Test]
        public void Profil_DonneLesTickets_EtLesGarde()
        {
            var t = Tickets();
            Assert.AreEqual(v.TicketsHorsLigne, t.Length);
            Assert.AreEqual(10, t.Length);
            Assert.AreEqual(t.Length, t.Distinct().Count());
            Assert.AreEqual(1, stockage.EcrituresTickets);
            CollectionAssert.AreEqual(t, Tickets(), "les mêmes au prochain appel");
            Assert.AreEqual(1, stockage.EcrituresTickets, "rien à réécrire");
        }

        [Test]
        public void Recuperer_AjouteLXpDesParties_EtRienDAutre()
        {
            var t = Tickets();
            var avant = Garde();
            maintenant = maintenant.AddHours(1);
            var r = Recuperer(Partie(t[0], place: 1), Partie(t[1], place: 3));

            // 1re : 50 + 50 ; 3e : 50 + 10 ; pas de première victoire du jour hors ligne (elle donne aussi des cookies)
            Assert.AreEqual(160, r.XpRecuperee);
            Assert.AreEqual((2, 0), (r.PartiesRecuperees, r.PartiesRefusees));
            var p = Garde();
            Assert.AreEqual((1, 160), (p.Niveau, p.XpDansNiveau));
            Assert.AreEqual((avant.Cookies, avant.Parties, avant.Victoires), (p.Cookies, p.Parties, p.Victoires),
                "ni cookies ni compteurs hors ligne");
            Assert.AreEqual(avant.PremiereVictoire, p.PremiereVictoire, "la première victoire du jour reste à gagner en ligne");
            Assert.AreEqual(ProgressionJson.Ecrire(avant.Jour), ProgressionJson.Ecrire(p.Jour), "les quêtes n'avancent pas");
            Assert.AreEqual(ProgressionJson.Ecrire(avant.Bienvenue), ProgressionJson.Ecrire(p.Bienvenue));

            Assert.AreEqual(10, r.Tickets.Length, "la réserve se remplit");
            CollectionAssert.DoesNotContain(r.Tickets, t[0]);
            CollectionAssert.DoesNotContain(r.Tickets, t[1]);
            Assert.AreEqual(r.Profil.XpDansNiveau, 160);
        }

        [Test]
        public void UnTicketNeSertQuUneFois()
        {
            var t = Tickets();
            maintenant = maintenant.AddHours(1);
            var r = Recuperer(Partie(t[0]), Partie(t[0]));
            Assert.AreEqual((1, 1), (r.PartiesRecuperees, r.PartiesRefusees), "deux fois dans le même envoi");
            r = Recuperer(Partie(t[0]));
            Assert.AreEqual((0, 1), (r.PartiesRecuperees, r.PartiesRefusees), "renvoyé plus tard");
            Assert.AreEqual(100, Garde().XpDansNiveau);
        }

        [Test]
        public void TicketInconnu_Refuse()
        {
            Tickets();
            maintenant = maintenant.AddHours(1);
            var r = Recuperer(Partie("invente"), Partie(null));
            Assert.AreEqual((0, 2), (r.PartiesRecuperees, r.PartiesRefusees));
            Assert.AreEqual(0, Garde().XpDansNiveau);
        }

        [Test]
        public void PasAssezDeTempsDepuisLesTickets_LesPartiesEnTropSontRefusees()
        {
            var t = Tickets();
            maintenant = maintenant.AddSeconds(400);
            var r = Recuperer(Partie(t[0]), Partie(t[1]), Partie(t[2]));
            Assert.AreEqual((2, 1), (r.PartiesRecuperees, r.PartiesRefusees), "deux parties de 180 s tiennent en 400 s, pas trois");
        }

        [Test]
        public void PartieImpossible_Refusee()
        {
            var t = Tickets();
            maintenant = maintenant.AddHours(1);
            var r = Recuperer(Partie(t[0], score: 999), Partie(t[1], duree: 30), Partie(t[2], duree: 4000),
                Partie(t[3], place: 7), new PartieHorsLigne { Ticket = t[4] });
            Assert.AreEqual((0, 5), (r.PartiesRecuperees, r.PartiesRefusees));
            CollectionAssert.IsSubsetOf(new[] { t[0], t[1], t[2], t[3], t[4] }, r.Tickets,
                "un ticket refusé pour un résumé impossible n'est pas consommé");
        }

        [Test]
        public void ContreDesBots_MemeSiLeResumeDitLeContraire()
        {
            v.GainsContreBots = .5f;
            var t = Tickets();
            maintenant = maintenant.AddHours(1);
            var r = Recuperer(Partie(t[0], place: 1, bots: 0));
            Assert.AreEqual(50, r.XpRecuperee, "hors ligne, les autres joueurs sont des bots : (50 + 50) × 0,5");
        }

        [Test]
        public void LXpRecupereeFaitPasserLesNiveaux()
        {
            stockage.Profil = ProgressionJson.Ecrire(new Profil { Niveau = 1, XpDansNiveau = 250 });
            var t = Tickets();
            maintenant = maintenant.AddHours(1);
            Recuperer(Partie(t[0], place: 1));
            var p = Garde();
            Assert.AreEqual((2, 50), (p.Niveau, p.XpDansNiveau));
        }

        [Test]
        public void Completer_JusquAuNombreVoulu()
        {
            var tickets = new List<TicketHorsLigne> { new TicketHorsLigne { Id = "a", EmisUtc = maintenant } };
            Assert.IsTrue(ReglesHorsLigne.Completer(tickets, 3, maintenant));
            Assert.AreEqual(3, tickets.Count);
            Assert.AreEqual("a", tickets[0].Id);
            Assert.IsFalse(ReglesHorsLigne.Completer(tickets, 3, maintenant));
            Assert.IsFalse(ReglesHorsLigne.Completer(tickets, 0, maintenant));
        }
    }
}
