using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Froggy.Progression;
using NUnit.Framework;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Les appels au serveur partent un à un, dans l'ordre, et un appel identique à un appel encore en attente n'est pas
    /// envoyé deux fois. Avant, deux appels en même temps se disputaient le verrou d'écriture du profil (Cloud Save) :
    /// le second échouait et le jeu se croyait hors ligne. Rien ici n'appelle les services de Unity : le transport du
    /// client est remplacé par un faux.
    /// </summary>
    public class FileAppelsTests
    {
        private Func<string, Dictionary<string, object>, Task<string>> transportAvant;
        private SynchronizationContext contexteAvant;

        [SetUp]
        public void Preparer()
        {
            transportAvant = ClientProgression.Transport;
            // sans contexte, une réponse arrivée poursuit l'appel tout de suite : le test voit l'ordre sans attendre une image
            contexteAvant = SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(null);
        }

        [TearDown]
        public void Ranger()
        {
            ClientProgression.Transport = transportAvant;
            ClientProgression.Reinitialiser();
            SynchronizationContext.SetSynchronizationContext(contexteAvant);
        }

        [Test]
        public void DeuxAppelsDifferents_LeSecondAttendLaFinDuPremier()
        {
            var file = new FileAppels();
            var premier = new TaskCompletionSource<string>();
            int seconds = 0;
            var a = file.Ajouter("a", () => premier.Task);
            var b = file.Ajouter("b", () => { seconds++; return Task.FromResult("b"); });
            Assert.AreEqual(0, seconds, "le second ne part pas avant la réponse au premier");

            premier.SetResult("a");
            Assert.AreEqual(1, seconds);
            Assert.AreEqual("a", a.Result);
            Assert.AreEqual("b", b.Result);
        }

        [Test]
        public void UnDoublonEnAttente_NePartPasEtRecoitLaMemeReponse()
        {
            var file = new FileAppels();
            var reponse = new TaskCompletionSource<string>();
            int envois = 0;
            Func<Task<string>> appel = () => { envois++; return reponse.Task; };
            var a = file.Ajouter("FinirPartie|x", appel);
            var b = file.Ajouter("FinirPartie|x", appel);
            Assert.AreSame(a, b);

            reponse.SetResult("ok");
            Assert.AreEqual(1, envois);
            Assert.AreEqual("ok", b.Result);
        }

        [Test]
        public void UnDoublonDUnAppelEncoreEnFile_NePartPasNonPlus()
        {
            var file = new FileAppels();
            var premier = new TaskCompletionSource<string>();
            int envois = 0;
            file.Ajouter("a", () => premier.Task);
            var b1 = file.Ajouter("b", () => { envois++; return Task.FromResult("b"); });
            var b2 = file.Ajouter("b", () => { envois++; return Task.FromResult("b"); });
            Assert.AreSame(b1, b2);

            premier.SetResult("a");
            Assert.AreEqual(1, envois);
        }

        [Test]
        public void LeMemeAppelApresLaReponse_RepartBien()
        {
            var file = new FileAppels();
            int envois = 0;
            file.Ajouter("Profil|", () => { envois++; return Task.FromResult("p"); });
            file.Ajouter("Profil|", () => { envois++; return Task.FromResult("p"); });
            Assert.AreEqual(2, envois, "un rafraîchissement plus tard n'est pas un doublon");
            Assert.AreEqual(0, file.EnAttente);
        }

        [Test]
        public void UnAppelQuiEchoue_NeBloquePasLaFile()
        {
            var file = new FileAppels();
            var premier = new TaskCompletionSource<string>();
            var a = file.Ajouter("a", () => premier.Task);
            var b = file.Ajouter("b", () => Task.FromResult("b"));

            premier.SetException(new InvalidOperationException("panne"));
            Assert.IsTrue(a.IsFaulted);
            Assert.AreEqual("b", b.Result);
            Assert.AreEqual(0, file.EnAttente);
        }

        [Test]
        public void Cle_MemeContenu_MemeCle()
        {
            var r1 = new Dictionary<string, object> { ["action"] = "cookies", ["valeur"] = 2000 };
            var r2 = new Dictionary<string, object> { ["valeur"] = 2000, ["action"] = "cookies" };
            var r3 = new Dictionary<string, object> { ["action"] = "cookies", ["valeur"] = 1 };
            Assert.AreEqual(FileAppels.Cle("OutilsDev", r1), FileAppels.Cle("OutilsDev", r2), "l'ordre des arguments ne compte pas");
            Assert.AreNotEqual(FileAppels.Cle("OutilsDev", r1), FileAppels.Cle("OutilsDev", r3));
            Assert.AreNotEqual(FileAppels.Cle("Profil", null), FileAppels.Cle("CommencerPartie", null));
        }

        [Test]
        public void Client_DeuxFoisLaMemeFin_UnSeulEnvoi_EtLeProfilAttendSonTour()
        {
            var envois = new List<string>();
            var reponse = new TaskCompletionSource<string>();
            ClientProgression.Transport = (f, args) =>
            {
                envois.Add(f);
                return f == "FinirPartie" ? reponse.Task : Task.FromResult("{}");
            };

            var a = ClientProgression.FinirPartie(new ResumePartie { Numero = "n1", Joueurs = 4, Place = 1, Score = 8 });
            var b = ClientProgression.FinirPartie(new ResumePartie { Numero = "n1", Joueurs = 4, Place = 1, Score = 8 });
            var profil = ClientProgression.Profil();
            CollectionAssert.AreEqual(new[] { "FinirPartie" }, envois, "le doublon ne part pas, le profil attend");

            reponse.SetResult(ProgressionJson.Ecrire(new GainsPartie { Comptee = true }));
            CollectionAssert.AreEqual(new[] { "FinirPartie", "Profil" }, envois);
            Assert.AreSame(a, b);
            Assert.IsTrue(a.Result.Comptee);
            Assert.IsNotNull(profil.Result);
        }

        [Test]
        public void Client_UneFinDifferente_PartAussi()
        {
            var envois = new List<string>();
            ClientProgression.Transport = (f, args) => { envois.Add((string)args["resume"]); return Task.FromResult("{}"); };
            ClientProgression.FinirPartie(new ResumePartie { Numero = "n1", Score = 8 });
            ClientProgression.FinirPartie(new ResumePartie { Numero = "n2", Score = 3 });
            Assert.AreEqual(2, envois.Count, "deux parties différentes : deux envois (le serveur refuse un numéro déjà servi)");
        }

        [Test]
        public void Client_SansReponseDuTransport_RendNull()
        {
            ClientProgression.Transport = (f, args) => Task.FromResult<string>(null);
            Assert.IsNull(ClientProgression.Profil().Result);
        }
    }
}
