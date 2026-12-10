using System.IO;
using Froggy.Especes;
using Froggy.Interface;
using Froggy.Progression;
using NUnit.Framework;
using UnityEngine;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Les espèces à débloquer (PROGRESSION.md, section 5) : Froggy toujours, les autres achetées au serveur ; les
    /// « espèces libres » de l'éditeur et du menu de debug ; l'écran « Choisis ta grenouille » avec ses cadenas. Rien ici
    /// n'appelle les services de Unity, ni n'écrit dans les préférences de l'éditeur.
    /// </summary>
    public class AccesEspecesTests
    {
        private Espece choixAvant;
        private System.Func<Espece, bool> accesAvant;
        private GameObject parent;

        [SetUp]
        public void Preparer()
        {
            choixAvant = ChoixEspece.Locale;
            accesAvant = EcranEspeces.Acces;
        }

        [TearDown]
        public void Ranger()
        {
            if (parent != null) Object.DestroyImmediate(parent);
            EcranEspeces.Acces = accesAvant;
            EcranEspeces.Debloquer = ClientProgression.DebloquerEspece;
            VersionProgression.EspecesLibresSession = false;
            ProfilJoueur.Recevoir(null);
            ChoixEspece.Locale = choixAvant;
            if (parent != null) Object.DestroyImmediate(parent);
        }

        [Test]
        public void Froggy_ToujoursPossedee()
        {
            Assert.IsTrue(AccesEspeces.Possede(Espece.Froggy, null, false));
            Assert.IsTrue(AccesEspeces.Possede(Espece.Froggy, new Profil { Especes = new System.Collections.Generic.List<string>() }, false));
        }

        [Test]
        public void EspeceAchetee_Possedee()
        {
            var p = new Profil();
            p.Especes.Add("Ouaouaron");
            Assert.IsTrue(AccesEspeces.Possede(Espece.Ouaouaron, p, false));
            Assert.IsFalse(AccesEspeces.Possede(Espece.Dendrobate, p, false));
        }

        [Test]
        public void Libres_ToutPossede()
        {
            foreach (FicheEspece f in ContenuEspeces.Toutes)
                Assert.IsTrue(AccesEspeces.Possede(f.Espece, null, true), f.Nom);
        }

        [Test]
        public void SansProfil_SeulementFroggy()
        {
            Assert.IsTrue(AccesEspeces.Possede(Espece.Froggy, null, false));
            Assert.IsFalse(AccesEspeces.Possede(Espece.Ouaouaron, null, false));
            Assert.IsFalse(AccesEspeces.Possede(Espece.RainetteDuJapon, null, false));
            Assert.IsFalse(AccesEspeces.Possede(Espece.Dendrobate, null, false));
        }

        [Test]
        public void Bots_NeSontPasConcernes()
        {
            // les bots tirent toujours parmi les quatre espèces : BotsPartie ne demande rien à AccesEspeces
            string source = File.ReadAllText("Assets/Froggy/Scripts/Bots/BotsPartie.cs");
            StringAssert.Contains("ContenuEspeces.AuHasard", source);
            StringAssert.DoesNotContain("AccesEspeces", source);
        }

        [Test]
        public void EspecesLibresSession_PrevientEtLibere()
        {
            int changes = 0;
            System.Action compter = () => changes++;
            VersionProgression.Change += compter;
            try
            {
                VersionProgression.EspecesLibresSession = true;
                Assert.IsTrue(AccesEspeces.Libres);
                Assert.IsTrue(AccesEspeces.Possede(Espece.Dendrobate));
                Assert.AreEqual(1, changes);
            }
            finally
            {
                VersionProgression.Change -= compter;
            }
        }

        private EcranEspeces Ecran()
        {
            parent = new GameObject("Parent", typeof(RectTransform));
            var ecran = EcranMenu.Creer<EcranEspeces>("Espèces", parent.transform, null, new FabriqueMenu(null));
            ecran.gameObject.SetActive(true);
            ecran.Rafraichir();   // hors jeu, Unity n'appelle pas OnEnable
            return ecran;
        }

        [Test]
        public void EcranEspeces_HorsLigne_UneEspeceVerrouilleeNeSeChoisitPas()
        {
            EcranEspeces.Acces = e => e == Espece.Froggy;
            ChoixEspece.Locale = Espece.Froggy;
            var ecran = Ecran();
            Assert.IsTrue(ecran.Verrouillee(Espece.Ouaouaron));
            Assert.IsFalse(ecran.Verrouillee(Espece.Froggy));

            ecran.Choisir(Espece.Ouaouaron);
            Assert.AreEqual(Espece.Froggy, ChoixEspece.Locale, "une espèce verrouillée se regarde, elle ne se choisit pas");
            Assert.IsFalse(ecran.ConfirmationOuverte, "hors ligne, rien à débloquer");
            Assert.IsNotEmpty(ecran.TexteMessage);
        }

        [Test]
        public void EcranEspeces_EnLigne_DebloquerDemandeConfirmation()
        {
            EcranEspeces.Acces = e => e == Espece.Froggy;
            ProfilJoueur.Recevoir(new ReponseProfil { Profil = new Profil { Cookies = 2500 }, PrixEspece = 2000 });
            var ecran = Ecran();

            ecran.Choisir(Espece.Dendrobate);
            Assert.IsTrue(ecran.ConfirmationOuverte);
            StringAssert.Contains("2000 cookies", ecran.TexteConfirmation);
            StringAssert.Contains("Dendrobate", ecran.TexteConfirmation);

            Assert.IsTrue(ecran.Retour(), "Échap ou B ferme la confirmation");
            Assert.IsFalse(ecran.ConfirmationOuverte);
            Assert.AreEqual(Espece.Froggy, ChoixEspece.Locale);
        }

        [Test]
        public void EcranEspeces_DeblocageSansReseau_MessagePropreEtProfilGarde()
        {
            EcranEspeces.Acces = e => e == Espece.Froggy;
            EcranEspeces.Debloquer = espece => System.Threading.Tasks.Task.FromResult<ReponseProfil>(null);
            var connu = new ReponseProfil { Profil = new Profil { Cookies = 2500 }, PrixEspece = 2000 };
            ProfilJoueur.Recevoir(connu);
            var ecran = Ecran();

            ecran.Choisir(Espece.Dendrobate);
            ecran.Confirmer().Wait();

            Assert.AreEqual(ContenuProgression.DeblocageSansReseau("Dendrobate"), ecran.TexteMessage);
            Assert.AreSame(connu, ProfilJoueur.Actuel, "un appel raté ne fait pas passer tout le menu hors ligne");
            Assert.IsFalse(ecran.ConfirmationOuverte);
            Assert.AreEqual(Espece.Froggy, ChoixEspece.Locale);
        }

        [Test]
        public void EcranEspeces_UnChoixDevenuVerrouilleRevientAFroggy()
        {
            EcranEspeces.Acces = e => true;
            ChoixEspece.Locale = Espece.RainetteDuJapon;
            var ecran = Ecran();
            Assert.AreEqual(Espece.RainetteDuJapon, ChoixEspece.Locale);

            EcranEspeces.Acces = e => e == Espece.Froggy;
            ProfilJoueur.Recevoir(null);   // le profil change (ici : hors ligne) : en jeu, l'écran se redessine seul
            ecran.Rafraichir();
            Assert.AreEqual(Espece.Froggy, ChoixEspece.Locale);
            Assert.IsTrue(ecran.Verrouillee(Espece.RainetteDuJapon));
        }

        [Test]
        public void RecevoirGains_SansProfilConnu_PrendLesPaliersDesGains()
        {
            ProfilJoueur.Recevoir(null);
            ProfilJoueur.RecevoirGains(new GainsPartie
            {
                Comptee = true, XpParNiveau = new[] { 300, 450 }, Profil = new Profil { Niveau = 2, XpDansNiveau = 10 },
            });
            CollectionAssert.AreEqual(new[] { 300, 450 }, ProfilJoueur.Actuel.XpParNiveau,
                "l'en-tête n'affiche plus « 10 / 2147483647 XP »");
        }

        [Test]
        public void RecevoirGains_GardeLesValeursDAffichage()
        {
            var fiches = new[] { new FicheQuete { Id = "jour_parties" } };
            ProfilJoueur.Recevoir(new ReponseProfil
            {
                Profil = new Profil(), XpParNiveau = new[] { 100 }, PrixEspece = 2000, HeureRemiseUtc = 4, QuetesJourMax = 3,
                Fiches = fiches,
            });
            ProfilJoueur.RecevoirGains(new GainsPartie { Comptee = true, Profil = new Profil { Cookies = 73 } });

            ReponseProfil r = ProfilJoueur.Actuel;
            Assert.AreEqual(73, r.Profil.Cookies);
            Assert.AreEqual(new[] { 100 }, r.XpParNiveau);
            Assert.AreEqual(2000, r.PrixEspece);
            Assert.AreEqual(4, r.HeureRemiseUtc);
            Assert.AreEqual(3, r.QuetesJourMax);
            Assert.AreSame(fiches, r.Fiches);
        }
    }
}
