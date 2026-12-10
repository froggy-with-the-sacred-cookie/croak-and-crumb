using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Froggy.Progression.Cles
{
    /// <summary>
    /// Les clés du certificat hors ligne (PROGRESSION.md, section 13), une paire par environnement de Unity Cloud.
    /// La clé privée va dans un fichier hors du dépôt (lisible par son seul propriétaire), puis dans le Secret Manager
    /// de l'environnement ; elle ne s'affiche jamais. La clé publique est écrite dans le jeu (ClesProgression.cs).
    /// </summary>
    public static class Program
    {
        private const string CheminJeu = "Assets/Froggy/Scripts/Progression/ClesProgression.cs";

        public static int Main(string[] args)
        {
            try
            {
                if (args.Length == 2 && args[0] == "copier") return Copier(args[1]);
                if (args.Length >= 1 && !args[0].StartsWith("-"))
                    return Tirer(args[0], args.Contains("--remplacer"));
            }
            catch (Exception e)
            {
                Console.Error.WriteLine("Échec : " + e.Message);
                return 1;
            }
            Console.Error.WriteLine(
                "Usage :\n" +
                "  dotnet run --project Tools/services/ClesProgression -- <environnement> [--remplacer]\n" +
                "      tire une paire de clés : la privée hors du dépôt, la publique dans " + CheminJeu + "\n" +
                "  dotnet run --project Tools/services/ClesProgression -- copier <environnement>\n" +
                "      copie la clé privée dans le presse-papiers, pour le Secret Manager (sans l'afficher)\n" +
                "Dossier des clés : $FROGGY_CLES, sinon ~/Dev/_cles/froggy");
            return 2;
        }

        private static int Tirer(string environnement, bool remplacer)
        {
            if (!Regex.IsMatch(environnement, "^[a-z0-9-]+$"))
                throw new ArgumentException("environnement mal écrit : « " + environnement + " »");
            string fichier = FichierPrive(environnement);
            if (File.Exists(fichier) && !remplacer)
            {
                Console.Error.WriteLine("Une clé existe déjà pour « " + environnement + " » : " + fichier + "\n" +
                    "En tirer une autre rend caducs les certificats déjà donnés aux joueurs (ils en reçoivent un neuf à " +
                    "leur prochaine connexion). Pour le faire quand même : --remplacer");
                return 1;
            }

            CleRsa privee, publique;
            using (var rsa = RSA.Create(2048))
            {
                privee = CleRsa.Depuis(rsa.ExportParameters(true), true);
                publique = CleRsa.Depuis(rsa.ExportParameters(false), false);
            }
            Verifier(privee, publique, environnement);

            Directory.CreateDirectory(Path.GetDirectoryName(fichier));
            File.WriteAllText(fichier, ProgressionJson.Ecrire(privee), new UTF8Encoding(false));
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(fichier, UnixFileMode.UserRead | UnixFileMode.UserWrite);

            string jeu = Path.Combine(Racine(), CheminJeu);
            var cles = File.Exists(jeu) ? LireClesDuJeu(File.ReadAllText(jeu)) : new SortedDictionary<string, CleRsa>();
            cles[environnement] = publique;
            File.WriteAllText(jeu, EcrireClesDuJeu(cles), new UTF8Encoding(false));

            Console.WriteLine("Clé privée : " + fichier + " (hors du dépôt, jamais à commiter ni à afficher)");
            Console.WriteLine("Clé publique : " + CheminJeu + " (à commiter)");
            Console.WriteLine("Signature vérifiée avec la paire neuve.");
            Console.WriteLine("Ensuite : « copier " + environnement + " », puis la coller dans le Secret Manager de " +
                "l'environnement, sous le nom PROGRESSION_CLE_PRIVEE (Docs/Services/GUIDE-UNITY-CLOUD.md).");
            return 0;
        }

        private static int Copier(string environnement)
        {
            string fichier = FichierPrive(environnement);
            if (!File.Exists(fichier)) throw new FileNotFoundException("pas de clé pour « " + environnement + " » : " + fichier);
            string texte = File.ReadAllText(fichier);
            var (commande, arguments) = OperatingSystem.IsWindows() ? ("clip", "") : OperatingSystem.IsMacOS() ? ("pbcopy", "")
                : ("xclip", "-selection clipboard");
            var info = new ProcessStartInfo(commande, arguments) { RedirectStandardInput = true, UseShellExecute = false };
            using (var p = Process.Start(info))
            {
                p.StandardInput.Write(texte);
                p.StandardInput.Close();
                p.WaitForExit();
                if (p.ExitCode != 0) throw new InvalidOperationException(commande + " a échoué");
            }
            Console.WriteLine("Clé privée de « " + environnement + " » copiée dans le presse-papiers (" + texte.Length +
                " caractères). La coller dans le Secret Manager, puis copier autre chose pour l'effacer du presse-papiers.");
            return 0;
        }

        /// <summary>Signe un certificat d'essai avec la clé privée et le vérifie avec la publique, comme le jeu.</summary>
        private static void Verifier(CleRsa privee, CleRsa publique, string environnement)
        {
            var contenu = Certificats.Contenu(new Profil(), new[] { 1 }, "essai", environnement, DateTime.UtcNow);
            var relue = ProgressionJson.Lire<CleRsa>(ProgressionJson.Ecrire(privee));
            if (Certificats.Verifier(Certificats.Signer(contenu, relue), publique, environnement, "essai") == null)
                throw new CryptographicException("la paire neuve ne vérifie pas sa propre signature");
        }

        private static string FichierPrive(string environnement)
        {
            string dossier = Environment.GetEnvironmentVariable("FROGGY_CLES");
            if (string.IsNullOrEmpty(dossier))
                dossier = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Dev", "_cles", "froggy");
            return Path.Combine(dossier, "progression_" + environnement + ".json");
        }

        /// <summary>La racine du dépôt : le premier dossier parent qui contient Assets/Froggy.</summary>
        private static string Racine()
        {
            for (var d = new DirectoryInfo(Directory.GetCurrentDirectory()); d != null; d = d.Parent)
                if (Directory.Exists(Path.Combine(d.FullName, "Assets", "Froggy"))) return d.FullName;
            throw new DirectoryNotFoundException("lancer depuis le dépôt de Froggy");
        }

        private static readonly Regex Ligne = new Regex(
            "case \"(?<env>[a-z0-9-]+)\": return new CleRsa \\{ Modulus = \"(?<m>[A-Za-z0-9+/=]+)\", Exponent = \"(?<e>[A-Za-z0-9+/=]+)\" \\};");

        public static SortedDictionary<string, CleRsa> LireClesDuJeu(string texte)
        {
            var cles = new SortedDictionary<string, CleRsa>();
            foreach (Match m in Ligne.Matches(texte))
                cles[m.Groups["env"].Value] = new CleRsa { Modulus = m.Groups["m"].Value, Exponent = m.Groups["e"].Value };
            return cles;
        }

        public static string EcrireClesDuJeu(IDictionary<string, CleRsa> cles)
        {
            var s = new StringBuilder();
            s.Append("// Écrit par Tools/services/ClesProgression (dotnet run -- <environnement>) : ne pas modifier à la main.\n");
            s.Append("namespace Froggy.Progression\n{\n");
            s.Append("    /// <summary>\n");
            s.Append("    /// Les clés publiques qui vérifient le certificat du profil hors ligne (PROGRESSION.md, section 13), une par\n");
            s.Append("    /// environnement de Unity Cloud. Elles ne servent qu'à vérifier : les clés privées, qui signent, vivent hors du\n");
            s.Append("    /// dépôt et dans le Secret Manager de chaque environnement.\n");
            s.Append("    /// </summary>\n");
            s.Append("    public static class ClesProgression\n    {\n");
            s.Append("        /// <summary>La clé publique de l'environnement ; null s'il n'en a pas (aucun certificat n'y est accepté).</summary>\n");
            s.Append("        public static CleRsa Pour(string environnement)\n        {\n");
            s.Append("            switch (environnement)\n            {\n");
            foreach (var c in cles)
                s.Append("                case \"" + c.Key + "\": return new CleRsa { Modulus = \"" + c.Value.Modulus +
                         "\", Exponent = \"" + c.Value.Exponent + "\" };\n");
            s.Append("                default: return null;\n");
            s.Append("            }\n        }\n    }\n}\n");
            return s.ToString();
        }
    }
}
