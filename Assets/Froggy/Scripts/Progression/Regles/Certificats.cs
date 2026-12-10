using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace Froggy.Progression
{
    /// <summary>
    /// Ce que le certificat du profil garantit hors ligne (PROGRESSION.md, section 13) : les espèces du joueur et son
    /// niveau, pour quel joueur et quel environnement, et quand le serveur l'a émis. Pas les cookies : ils ne servent à
    /// rien hors ligne.
    /// </summary>
    public sealed class ContenuCertificat
    {
        public int Version = Certificats.Version;
        public string Joueur, Environnement;
        public string[] Especes;
        public int Niveau, XpDansNiveau;
        public int[] XpParNiveau;
        public DateTime EmisUtc;
    }

    /// <summary>
    /// Le certificat tel qu'il voyage et se garde : le contenu en JSON texte (ce sont ces octets qui sont signés : on
    /// ne le réécrit jamais) et sa signature RSA-SHA256 en base64.
    /// </summary>
    public sealed class CertificatSigne
    {
        public string Contenu, Signature;
    }

    /// <summary>
    /// Une clé RSA en clair, chaque nombre en base64 : un format que le module (.NET 8) et le jeu (Unity) lisent tous
    /// les deux. La clé privée est rangée ainsi dans le Secret Manager de Unity, jamais dans le dépôt ; la clé publique
    /// (Modulus et Exponent seulement) est écrite dans le jeu (ClesProgression).
    /// </summary>
    public sealed class CleRsa
    {
        public string Modulus, Exponent, D, P, Q, DP, DQ, InverseQ;

        public static CleRsa Depuis(RSAParameters p, bool privee) => new CleRsa
        {
            Modulus = Texte(p.Modulus),
            Exponent = Texte(p.Exponent),
            D = privee ? Texte(p.D) : null,
            P = privee ? Texte(p.P) : null,
            Q = privee ? Texte(p.Q) : null,
            DP = privee ? Texte(p.DP) : null,
            DQ = privee ? Texte(p.DQ) : null,
            InverseQ = privee ? Texte(p.InverseQ) : null,
        };

        public RSAParameters Parametres() => new RSAParameters
        {
            Modulus = Octets(Modulus),
            Exponent = Octets(Exponent),
            D = Octets(D),
            P = Octets(P),
            Q = Octets(Q),
            DP = Octets(DP),
            DQ = Octets(DQ),
            InverseQ = Octets(InverseQ),
        };

        private static string Texte(byte[] b) => b == null ? null : Convert.ToBase64String(b);
        private static byte[] Octets(string s) => s == null ? null : Convert.FromBase64String(s);
    }

    /// <summary>
    /// Signer et vérifier le certificat du profil (PROGRESSION.md, section 13). Une signature à deux clés : le serveur
    /// signe avec la clé privée, que lui seul connaît ; le jeu vérifie avec la clé publique, qui ne permet pas de signer.
    /// Une clé cachée dans le jeu (chiffrement, HMAC) ne protégerait rien : elle se sort du programme.
    /// </summary>
    public static class Certificats
    {
        public const int Version = 1;

        public static ContenuCertificat Contenu(Profil p, int[] paliers, string joueur, string environnement, DateTime utc) =>
            new ContenuCertificat
            {
                Joueur = joueur,
                Environnement = environnement,
                Especes = (p.Especes ?? new List<string>()).ToArray(),
                Niveau = p.Niveau,
                XpDansNiveau = p.XpDansNiveau,
                XpParNiveau = paliers,
                EmisUtc = utc,
            };

        public static CertificatSigne Signer(ContenuCertificat c, CleRsa privee)
        {
            string contenu = ProgressionJson.Ecrire(c);
            using var rsa = RSA.Create();
            rsa.ImportParameters(privee.Parametres());
            byte[] signature = rsa.SignData(Encoding.UTF8.GetBytes(contenu), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            return new CertificatSigne { Contenu = contenu, Signature = Convert.ToBase64String(signature) };
        }

        /// <summary>
        /// Le contenu si la signature est juste, la version connue, l'environnement le bon et le joueur celui attendu ;
        /// null sinon, sans exception. joueurAttendu null (identifiant inconnu hors ligne) : le joueur n'est pas comparé.
        /// </summary>
        public static ContenuCertificat Verifier(CertificatSigne c, CleRsa publique, string environnement, string joueurAttendu)
        {
            if (c?.Contenu == null || c.Signature == null || publique?.Modulus == null) return null;
            try
            {
                using var rsa = RSA.Create();
                rsa.ImportParameters(publique.Parametres());
                if (!rsa.VerifyData(Encoding.UTF8.GetBytes(c.Contenu), Convert.FromBase64String(c.Signature),
                        HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
                    return null;
                var contenu = ProgressionJson.Lire<ContenuCertificat>(c.Contenu);
                if (contenu == null || contenu.Version != Version || contenu.Environnement != environnement) return null;
                if (joueurAttendu != null && contenu.Joueur != joueurAttendu) return null;
                return contenu;
            }
            catch (Exception)
            {
                return null;   // signature illisible, contenu illisible, clé mal formée : refusé
            }
        }
    }
}
