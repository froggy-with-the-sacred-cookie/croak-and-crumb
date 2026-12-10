using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using Froggy.Progression;
using NUnit.Framework;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Le certificat du profil (PROGRESSION.md, section 13) : le serveur le signe avec sa clé privée, le jeu le vérifie
    /// hors ligne avec la clé publique. Un fichier modifié, une autre clé, un autre joueur ou un autre environnement :
    /// refusé, sans exception. Les clés des tests sont tirées ici, jamais celles du jeu.
    /// </summary>
    public class CertificatsTests
    {
        private static CleRsa privee, publique, autrePublique;

        [OneTimeSetUp]
        public void TirerLesCles()
        {
            using (var rsa = new RSACryptoServiceProvider(2048))
            {
                privee = CleRsa.Depuis(rsa.ExportParameters(true), true);
                publique = CleRsa.Depuis(rsa.ExportParameters(false), false);
            }
            using (var rsa = new RSACryptoServiceProvider(2048))
                autrePublique = CleRsa.Depuis(rsa.ExportParameters(false), false);
        }

        private static readonly DateTime Midi = new DateTime(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

        private static Profil UnProfil() => new Profil
        {
            Niveau = 4, XpDansNiveau = 120, Cookies = 999, Especes = new List<string> { "Froggy", "Ouaouaron" },
        };

        private static CertificatSigne Signe(string joueur = "joueur-1", string environnement = "development") =>
            Certificats.Signer(Certificats.Contenu(UnProfil(), new[] { 300, 450, 600 }, joueur, environnement, Midi), privee);

        [Test]
        public void Signe_PuisVerifie_RendLeContenu()
        {
            var c = Certificats.Verifier(Signe(), publique, "development", "joueur-1");
            Assert.IsNotNull(c);
            CollectionAssert.AreEqual(new[] { "Froggy", "Ouaouaron" }, c.Especes);
            Assert.AreEqual((4, 120), (c.Niveau, c.XpDansNiveau));
            CollectionAssert.AreEqual(new[] { 300, 450, 600 }, c.XpParNiveau);
            Assert.AreEqual(Midi, c.EmisUtc);
        }

        [Test]
        public void LeCertificatNePortePasLesCookies()
        {
            StringAssert.DoesNotContain("999", Signe().Contenu, "les cookies ne servent à rien hors ligne");
        }

        [Test]
        public void ContenuModifie_Refuse()
        {
            var s = Signe();
            s.Contenu = s.Contenu.Replace("\"Ouaouaron\"", "\"Ouaouaron\",\"Dendrobate\"");
            StringAssert.Contains("Dendrobate", s.Contenu);
            Assert.IsNull(Certificats.Verifier(s, publique, "development", "joueur-1"));
        }

        [Test]
        public void AutreCle_Refuse()
        {
            Assert.IsNull(Certificats.Verifier(Signe(), autrePublique, "development", "joueur-1"));
        }

        [Test]
        public void AutreJoueur_Refuse_JoueurInconnu_Accepte()
        {
            Assert.IsNull(Certificats.Verifier(Signe("joueur-2"), publique, "development", "joueur-1"),
                "le certificat copié d'un autre joueur");
            Assert.IsNotNull(Certificats.Verifier(Signe("joueur-2"), publique, "development", null),
                "sans identifiant en cache, on ne peut pas comparer (limite écrite dans le design)");
        }

        [Test]
        public void AutreEnvironnement_Refuse()
        {
            Assert.IsNull(Certificats.Verifier(Signe(environnement: "development"), publique, "production", "joueur-1"));
        }

        [Test]
        public void IllisibleOuAbsent_RefuseSansException()
        {
            Assert.IsNull(Certificats.Verifier(null, publique, "development", null));
            Assert.IsNull(Certificats.Verifier(new CertificatSigne { Contenu = "{", Signature = "pas du base64 !" }, publique, "development", null));
            var s = Signe();
            Assert.IsNull(Certificats.Verifier(s, null, "development", null), "sans clé publique");
            s.Signature = null;
            Assert.IsNull(Certificats.Verifier(s, publique, "development", null));
        }

        [Test]
        public void CleRsa_FaitLAllerRetourEnJson()
        {
            var relue = ProgressionJson.Lire<CleRsa>(ProgressionJson.Ecrire(privee));
            var c = Certificats.Signer(Certificats.Contenu(UnProfil(), null, "j", "development", Midi), relue);
            Assert.IsNotNull(Certificats.Verifier(c, publique, "development", "j"));
            Assert.IsNull(publique.D, "la clé publique ne porte pas la partie privée");
        }

        [Test]
        public void Service_SigneChaqueReponse_SiOnLuiDonneLaCle()
        {
            var v = ValeursProgression.DepuisRc(System.IO.File.ReadAllText("Assets/Froggy/Services/Progression.rc"));
            var stockage = new ServiceProgressionTests.FauxStockage();
            var s = new ServiceProgression(stockage, v, () => Midi, "development", new Random(1));
            Assert.IsNull(s.Profil().GetAwaiter().GetResult().Certificat, "sans clé : pas de certificat");

            s = new ServiceProgression(stockage, v, () => Midi, "development", new Random(1)) { Joueur = "joueur-1", ClePrivee = privee };
            var r = s.Profil().GetAwaiter().GetResult();
            var c = Certificats.Verifier(r.Certificat, publique, "development", "joueur-1");
            Assert.IsNotNull(c);
            Assert.AreEqual(r.Profil.Niveau, c.Niveau);
            CollectionAssert.AreEqual(r.Profil.Especes, c.Especes);
            CollectionAssert.AreEqual(v.XpParNiveau, c.XpParNiveau);

            var debloque = s.DebloquerEspece("Ouaouaron").GetAwaiter().GetResult();
            Assert.IsNotNull(debloque.Erreur, "pas assez de cookies");
            Assert.IsNotNull(Certificats.Verifier(debloque.Certificat, publique, "development", "joueur-1"),
                "même un refus rend un certificat à jour");
        }

        [Test]
        public void ClesDuJeu_SontPubliques_EtDevelopmentEnAUne()
        {
            Assert.IsNotNull(ClesProgression.Pour("development"),
                "clé de development : dotnet run --project Tools/services/ClesProgression -- development");
            foreach (var env in new[] { "development", "production" })
            {
                var c = ClesProgression.Pour(env);
                if (c == null) continue;
                Assert.IsNull(c.D ?? c.P ?? c.Q ?? c.DP ?? c.DQ ?? c.InverseQ, env + " : jamais la partie privée dans le jeu");
                Assert.AreEqual(256, Convert.FromBase64String(c.Modulus).Length, env + " : RSA 2048");
            }
            Assert.IsNull(ClesProgression.Pour("inconnu"));
        }

        [Test]
        public void Service_SigneAussiLesGainsDeFin()
        {
            var v = ValeursProgression.DepuisRc(System.IO.File.ReadAllText("Assets/Froggy/Services/Progression.rc"));
            var stockage = new ServiceProgressionTests.FauxStockage();
            var t = Midi;
            var s = new ServiceProgression(stockage, v, () => t, "development", new Random(1)) { Joueur = "joueur-1", ClePrivee = privee };
            string numero = s.CommencerPartie().GetAwaiter().GetResult();
            t = Midi.AddSeconds(180);
            var g = s.FinirPartie(new ResumePartie
            {
                Numero = numero, Mode = "QuatreJoueurs", Espece = "Froggy", Joueurs = 4, Bots = 3, Place = 1, Score = 8,
                Victoire = true,
            }).GetAwaiter().GetResult();
            Assert.IsTrue(g.Comptee, g.Refus);
            var c = Certificats.Verifier(g.Certificat, publique, "development", "joueur-1");
            Assert.IsNotNull(c, "le niveau gagné est certifié dès la fin de la partie");
            Assert.AreEqual((g.Profil.Niveau, g.Profil.XpDansNiveau), (c.Niveau, c.XpDansNiveau));
        }
    }
}
