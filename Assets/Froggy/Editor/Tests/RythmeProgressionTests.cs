using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Froggy.Progression;
using NUnit.Framework;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Le rythme de la progression (PROGRESSION.md, section 9), avec les valeurs du dépôt et un joueur moyen qui passe
    /// par le vrai service (faux stockage, fausse horloge) : 20 parties par heure, une heure par jour, quatre parties sur
    /// cinq à 4 joueurs (places 1, 2, 3, 4 à tour de rôle, 8, 5, 3 et 2 cookies), la cinquième en 2v2 (gagnée une fois
    /// sur deux), un cookie sacré toutes les 4 parties, sans bots.
    /// Un échec ici, le code étant juste, met en cause les valeurs du .rc : le dire à Florent avant de changer un chiffre.
    /// </summary>
    public class RythmeProgressionTests
    {
        private const int PartiesParHeure = 20;
        private static readonly int[] ScoreParPlace = { 8, 5, 3, 2 };

        /// <summary>Le joueur moyen. Il débloque une espèce dès qu'il a les cookies, et la joue quand une quête la demande.</summary>
        private sealed class JoueurMoyen
        {
            private readonly ServiceProgressionTests.FauxStockage stockage = new ServiceProgressionTests.FauxStockage();
            private readonly ServiceProgression service;
            private readonly Queue<string> aDebloquer = new Queue<string>(new[] { "Ouaouaron", "RainetteDuJapon", "Dendrobate" });
            private DateTime maintenant;
            private int a4, en2v2;

            public int Parties;
            public Profil Profil;
            public readonly List<int> Deblocages = new List<int>(); // nombre de parties jouées à chaque déblocage

            public JoueurMoyen(ValeursProgression v)
            {
                var debut = new DateTime(2026, 12, 7, 20, 0, 0, DateTimeKind.Utc); // un lundi soir
                maintenant = debut;
                service = new ServiceProgression(stockage, v, () => maintenant, "development", new Random(11));
            }

            public void JouerJusqua(Func<JoueurMoyen, bool> fin, int max = 3000)
            {
                while (!fin(this))
                {
                    Assert.Less(Parties, max, "le joueur moyen n'y arrive jamais");
                    UnePartie();
                }
            }

            private void UnePartie()
            {
                if (Parties % PartiesParHeure == 0)
                {
                    // Une heure de jeu par jour, le soir : chaque jour commence par l'ouverture du jeu.
                    maintenant = new DateTime(2026, 12, 7, 20, 0, 0, DateTimeKind.Utc).AddDays(Parties / PartiesParHeure);
                    Profil = service.Profil().GetAwaiter().GetResult().Profil;
                }

                ResumePartie r;
                if (Parties % 5 == 4)
                {
                    bool gagne = en2v2++ % 2 == 0;
                    r = new ResumePartie { Mode = "DeuxContreDeux", Place = gagne ? 1 : 2, Victoire = gagne, Score = gagne ? 5 : 4 };
                }
                else
                {
                    int place = a4++ % 4 + 1;
                    r = new ResumePartie { Mode = "QuatreJoueurs", Place = place, Victoire = place == 1, Score = ScoreParPlace[place - 1] };
                }
                r.Joueurs = 4;
                r.Bots = 0;
                r.Sacres = Parties % 4 == 3 ? 1 : 0;
                r.Espece = EspeceDemandee();

                r.Numero = service.CommencerPartie().GetAwaiter().GetResult();
                maintenant = maintenant.AddMinutes(60.0 / PartiesParHeure);
                var g = service.FinirPartie(r).GetAwaiter().GetResult();
                Assert.IsTrue(g.Comptee, g.Refus);
                Profil = g.Profil;
                Parties++;

                if (aDebloquer.Count > 0 && Profil.Cookies >= 2000)
                {
                    var rep = service.DebloquerEspece(aDebloquer.Dequeue()).GetAwaiter().GetResult();
                    Assert.IsNull(rep.Erreur);
                    Profil = rep.Profil;
                    Deblocages.Add(Parties);
                }
            }

            /// <summary>L'espèce qu'une quête du jour demande (et qu'il possède), sinon Froggy.</summary>
            private string EspeceDemandee() =>
                Profil?.Jour.Select(q => q.Espece).FirstOrDefault(e => e != null && Profil.Especes.Contains(e)) ?? "Froggy";
        }

        private ValeursProgression v;

        [SetUp]
        public void Preparer() => v = ValeursProgression.DepuisRc(File.ReadAllText("Assets/Froggy/Services/Progression.rc"));

        private static double Heures(int parties) => parties / (double)PartiesParHeure;

        [Test]
        public void JoueurMoyen_Niveau10_Entre90Et110Parties()
        {
            var j = new JoueurMoyen(v);
            j.JouerJusqua(x => x.Profil != null && x.Profil.Niveau >= 10);
            Console.WriteLine($"Niveau 10 après {j.Parties} parties");
            Assert.That(j.Parties, Is.InRange(90, 110));
        }

        [Test]
        public void JoueurMoyen_PremiereEspece_Entre45Et75Minutes()
        {
            var j = new JoueurMoyen(v);
            j.JouerJusqua(x => x.Deblocages.Count >= 1);
            double minutes = Heures(j.Deblocages[0]) * 60;
            Console.WriteLine($"1re espèce après {j.Deblocages[0]} parties, {minutes:0} min");
            Assert.That(minutes, Is.InRange(45.0, 75.0));
        }

        [Test]
        public void JoueurMoyen_EspecesSuivantes_Entre4Et6Heures()
        {
            var j = new JoueurMoyen(v);
            j.JouerJusqua(x => x.Deblocages.Count >= 3);
            for (int k = 1; k < 3; k++)
            {
                double heures = Heures(j.Deblocages[k] - j.Deblocages[k - 1]);
                Console.WriteLine($"Espèce {k + 1} : {heures:0.0} h de plus");
                Assert.That(heures, Is.InRange(4.0, 6.0), $"espèce {k + 1}");
            }
        }
    }
}
