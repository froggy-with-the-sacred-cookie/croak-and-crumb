using System;
using System.IO;
using System.Security.Cryptography;
using Froggy.Interface;
using Froggy.Progression;
using NUnit.Framework;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// La mémoire hors ligne du jeu (PROGRESSION.md, section 13) : certificat gardé seulement s'il se vérifie, tickets,
    /// parties notées, le tout relu depuis le fichier. Fichier de test dans le dossier temporaire, jamais le vrai.
    /// </summary>
    public class HorsLigneJeuTests
    {
        [Test]
        public void Memoire_GardeLeCertificatValide_LesTickets_EtLesParties()
        {
            string chemin = Path.Combine(Path.GetTempPath(), "froggy_test_hors_ligne_" + Guid.NewGuid().ToString("N") + ".json");
            CleRsa privee, publique, autre;
            using (var rsa = new RSACryptoServiceProvider(2048))
            {
                privee = CleRsa.Depuis(rsa.ExportParameters(true), true);
                publique = CleRsa.Depuis(rsa.ExportParameters(false), false);
            }
            using (var rsa = new RSACryptoServiceProvider(2048)) autre = CleRsa.Depuis(rsa.ExportParameters(true), true);
            var p = new Profil { Niveau = 3, XpDansNiveau = 40 };
            p.Especes.Add("Ouaouaron");
            CertificatSigne Signe(CleRsa cle) =>
                Certificats.Signer(Certificats.Contenu(p, new[] { 300 }, "j", "development", DateTime.UtcNow), cle);
            try
            {
                var m = new MemoireHorsLigne(chemin, () => publique, "development", () => "j");
                m.Recevoir(Signe(autre), new[] { "t1", "t2" });
                Assert.IsTrue(m.CertificatRefuse, "signé par une autre clé");
                Assert.IsNull(m.Certifie);
                m.Recevoir(Signe(privee), null);
                Assert.AreEqual(3, m.Certifie.Niveau);
                Assert.IsTrue(m.Noter(new ResumePartie { Joueurs = 4, Place = 1 }, 180));
                m.Recevoir(null, new[] { "t1", "t2", "t3" });   // le serveur n'a pas encore consommé t1

                var relue = new MemoireHorsLigne(chemin, () => publique, "development", () => "j");
                CollectionAssert.Contains(relue.Certifie.Especes, "Ouaouaron");
                CollectionAssert.AreEqual(new[] { "t2", "t3" }, relue.Tickets);
                Assert.AreEqual("t1", relue.Parties[0].Ticket);
                relue.Retirer(relue.Parties);
                Assert.AreEqual(0, relue.Parties.Count);
                Assert.IsNull(new MemoireHorsLigne(chemin, () => publique, "development", () => "autre").Certifie,
                    "le certificat d'un autre joueur");

                StringAssert.Contains("+160 XP", ContenuProgression.Recuperees(new ReponseProfil
                    { XpRecuperee = 160, PartiesRecuperees = 2 }));
            }
            finally
            {
                File.Delete(chemin);
            }
        }

        [Test]
        public void HorsJeu_ProfilJoueurNEcritJamaisSurLeDisque()
        {
            // Vu le 10/12/2026 : après une partie dans l'éditeur, la mémoire lue en jeu restait en statique et pointait
            // encore sur le vrai fichier du joueur ; un outil ou un test qui reçoit des tickets l'aurait réécrit.
            string chemin = Path.Combine(Path.GetTempPath(), "froggy_test_hors_ligne_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                ProfilJoueur.Memoire = new MemoireHorsLigne(chemin, () => null, "development", () => "j");   // reste d'une partie
                ProfilJoueur.Recevoir(new ReponseProfil { Profil = new Profil(), Tickets = new[] { "t1" } });
                Assert.IsFalse(File.Exists(chemin), "hors jeu, la mémoire reste en mémoire");
            }
            finally
            {
                ProfilJoueur.Recevoir(null);
                ProfilJoueur.Memoire = null;
                if (File.Exists(chemin)) File.Delete(chemin);
            }
        }
    }
}
