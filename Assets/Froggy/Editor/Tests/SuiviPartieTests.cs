using Froggy.Especes;
using Froggy.Interface;
using Froggy.Progression;
using Froggy.Regles;
using NUnit.Framework;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Le suivi d'une partie pour la progression (PROGRESSION.md, section 8) : ce qu'il montre à la fin, les cookies
    /// sacrés qu'il compte, le mode et le résumé qu'il envoie. Rien ici n'appelle les services de Unity.
    /// </summary>
    public class SuiviPartieTests
    {
        private const int Personne = ReglesPartie.Personne;

        [Test]
        public void SansNumero_EtatHorsLigne()
        {
            Assert.AreEqual(EtatGains.HorsLigne, SuiviPartie.EtatFin(null, null));
            Assert.AreEqual(EtatGains.HorsLigne, SuiviPartie.EtatFin("", new GainsPartie { Comptee = true }));
        }

        [Test]
        public void ReponseNulle_EtatHorsLigne()
        {
            Assert.AreEqual(EtatGains.HorsLigne, SuiviPartie.EtatFin("p-1", null));
        }

        [Test]
        public void Reponse_EtatRecus()
        {
            Assert.AreEqual(EtatGains.Recus, SuiviPartie.EtatFin("p-1", new GainsPartie { Comptee = true }));
            Assert.AreEqual(EtatGains.Recus, SuiviPartie.EtatFin("p-1", new GainsPartie { Comptee = false, Refus = "partie trop courte" }));
        }

        [Test]
        public void Prise_QuandLeCookieSacrePasseAuJoueurLocal()
        {
            Assert.AreEqual(1, SuiviPartie.Prise(Personne, 2, 2));   // pris au gobelin ou ramassé au sol
            Assert.AreEqual(1, SuiviPartie.Prise(3, 2, 2));          // repris à un autre
            Assert.AreEqual(0, SuiviPartie.Prise(2, 2, 2));          // il le garde
            Assert.AreEqual(0, SuiviPartie.Prise(2, Personne, 2));   // il le lâche
            Assert.AreEqual(0, SuiviPartie.Prise(Personne, 3, 2));   // un autre le prend
        }

        [Test]
        public void Prise_JoueurLocalInconnu_RienNeCompte()
        {
            Assert.AreEqual(0, SuiviPartie.Prise(3, Personne, Personne));
        }

        [Test]
        public void Mode_EnSolo_LeModeChoisi()
        {
            Assert.AreEqual(ModeDeJeu.UnContreUn, SuiviPartie.ModeDeLaPartie(ModeDeJeu.UnContreUn, false, false, 2));
            Assert.AreEqual(ModeDeJeu.DeuxContreDeux, SuiviPartie.ModeDeLaPartie(ModeDeJeu.DeuxContreDeux, false, true, 4));
        }

        [Test]
        public void Mode_SansChoix_SelonLesJoueurs()
        {
            Assert.AreEqual(ModeDeJeu.QuatreJoueurs, SuiviPartie.ModeDeLaPartie(null, false, false, 4));
            Assert.AreEqual(ModeDeJeu.TroisJoueurs, SuiviPartie.ModeDeLaPartie(null, false, false, 3));
            Assert.AreEqual(ModeDeJeu.UnContreUn, SuiviPartie.ModeDeLaPartie(null, false, false, 2));
            Assert.AreEqual(ModeDeJeu.DeuxContreDeux, SuiviPartie.ModeDeLaPartie(null, false, true, 4));
        }

        [Test]
        public void Mode_EnLigne_LeChoixDuSoloNeComptePas()
        {
            // le dernier Solo a pu laisser « 1v1 » : une partie en ligne à 4 n'en est pas une
            Assert.AreEqual(ModeDeJeu.QuatreJoueurs, SuiviPartie.ModeDeLaPartie(ModeDeJeu.UnContreUn, true, false, 4));
        }

        [Test]
        public void Resume_DepuisLEtatDuHud()
        {
            var e = new EtatHud { Local = 2, Phase = Phase.Finie, Gagnant = 2, PartieConnue = true };
            e.Joueurs.Add(new JoueurHud { Joueur = 1, Cookies = 4 });
            e.Joueurs.Add(new JoueurHud { Joueur = 2, Cookies = 8 });
            e.Joueurs.Add(new JoueurHud { Joueur = 3, Cookies = 1 });
            e.Joueurs.Add(new JoueurHud { Joueur = 4, Cookies = 0 });

            var r = SuiviPartie.Resume(e, "p-7", ModeDeJeu.QuatreJoueurs, 3, Espece.Ouaouaron, 1);

            Assert.AreEqual("p-7", r.Numero);
            Assert.AreEqual("QuatreJoueurs", r.Mode);
            Assert.AreEqual("Ouaouaron", r.Espece);
            Assert.AreEqual(4, r.Joueurs);
            Assert.AreEqual(3, r.Bots);
            Assert.AreEqual(1, r.Place);
            Assert.AreEqual(8, r.Score);
            Assert.AreEqual(1, r.Sacres);
            Assert.IsTrue(r.Victoire);
        }

        [Test]
        public void Resume_Perdu_PlaceParLesPoints()
        {
            var e = new EtatHud { Local = 4, Phase = Phase.Finie, Gagnant = 2, PartieConnue = true };
            e.Joueurs.Add(new JoueurHud { Joueur = 1, Cookies = 4 });
            e.Joueurs.Add(new JoueurHud { Joueur = 2, Cookies = 8 });
            e.Joueurs.Add(new JoueurHud { Joueur = 4, Cookies = 3 });

            var r = SuiviPartie.Resume(e, "p-8", ModeDeJeu.TroisJoueurs, 2, Espece.Froggy, 0);

            Assert.IsFalse(r.Victoire);
            Assert.AreEqual(3, r.Place);
            Assert.AreEqual(3, r.Score);
        }
    }
}
