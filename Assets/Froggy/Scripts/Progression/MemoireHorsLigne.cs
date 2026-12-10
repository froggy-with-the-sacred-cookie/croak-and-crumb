using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Froggy.Progression
{
    /// <summary>
    /// Ce que le jeu garde sur la machine pour jouer hors ligne (PROGRESSION.md, section 13) : le dernier certificat du
    /// profil signé par le serveur (espèces et niveau), les tickets hors ligne pas encore pris, et les parties notées
    /// hors ligne en attente d'envoi. Un certificat n'est gardé que s'il se vérifie avec la clé publique du jeu. Le
    /// fichier n'a rien de secret : le modifier casse la signature, et le serveur revérifie chaque partie.
    /// C# pur, sans Unity. chemin null : rien sur le disque (tests, éditeur hors jeu).
    /// </summary>
    public sealed class MemoireHorsLigne
    {
        public sealed class Contenu
        {
            public CertificatSigne Certificat;
            public List<string> Tickets = new List<string>();
            public List<PartieHorsLigne> Parties = new List<PartieHorsLigne>();
        }

        private readonly string chemin, environnement;

        /// <summary>Vrai si elle lit et écrit un fichier (en jeu seulement).</summary>
        public bool SurDisque => chemin != null;
        private readonly Func<CleRsa> cle;
        private readonly Func<string> joueur;
        private Contenu c;
        private string verifieDe;
        private ContenuCertificat verifie;

        public MemoireHorsLigne(string chemin, Func<CleRsa> cle, string environnement, Func<string> joueur)
        {
            this.chemin = chemin;
            this.cle = cle;
            this.environnement = environnement;
            this.joueur = joueur;
        }

        /// <summary>Un certificat reçu ne s'est pas vérifié (clé du jeu différente de celle du serveur ?).</summary>
        public bool CertificatRefuse { get; private set; }

        public IReadOnlyList<string> Tickets => C.Tickets;
        public IReadOnlyList<PartieHorsLigne> Parties => C.Parties;

        /// <summary>Le contenu du certificat gardé s'il se vérifie (clé, environnement, joueur) ; null sinon.</summary>
        public ContenuCertificat Certifie
        {
            get
            {
                var s = C.Certificat;
                if (s == null) return null;
                string j = joueur?.Invoke();
                string de = s.Signature + "|" + j;
                if (de != verifieDe)
                {
                    verifieDe = de;
                    verifie = Certificats.Verifier(s, cle?.Invoke(), environnement, j);
                }
                return verifie;
            }
        }

        /// <summary>
        /// Une réponse du serveur : garde le certificat s'il se vérifie, et les tickets s'il en donne (sans ceux déjà pris
        /// par une partie en attente : le serveur ne les consomme qu'à leur envoi). null : rien à changer.
        /// </summary>
        public void Recevoir(CertificatSigne certificat, string[] tickets)
        {
            bool change = false;
            if (certificat != null && certificat.Signature != C.Certificat?.Signature)
            {
                CertificatRefuse = Certificats.Verifier(certificat, cle?.Invoke(), environnement, joueur?.Invoke()) == null;
                if (!CertificatRefuse)
                {
                    C.Certificat = certificat;
                    change = true;
                }
            }
            if (tickets != null)
            {
                var pris = new HashSet<string>(C.Parties.Select(p => p.Ticket));
                var libres = tickets.Where(t => t != null && !pris.Contains(t)).ToList();
                if (!libres.SequenceEqual(C.Tickets))
                {
                    C.Tickets = libres;
                    change = true;
                }
            }
            if (change) Ecrire();
        }

        /// <summary>Note une partie jouée hors ligne avec un ticket ; faux s'il n'en reste pas.</summary>
        public bool Noter(ResumePartie r, int dureeS)
        {
            if (r == null || C.Tickets.Count == 0) return false;
            string t = C.Tickets[0];
            C.Tickets.RemoveAt(0);
            C.Parties.Add(new PartieHorsLigne { Ticket = t, DureeS = dureeS, Resume = r });
            Ecrire();
            return true;
        }

        /// <summary>Retire les parties envoyées au serveur (acceptées ou refusées, elles ne repartent pas).</summary>
        public void Retirer(IEnumerable<PartieHorsLigne> envoyees)
        {
            var tickets = new HashSet<string>(envoyees.Select(p => p.Ticket));
            if (C.Parties.RemoveAll(p => tickets.Contains(p.Ticket)) > 0) Ecrire();
        }

        /// <summary>Une ligne pour le menu de debug.</summary>
        public string Etat()
        {
            var k = Certifie;
            string certificat = k != null
                ? $"certificat valide (niveau {k.Niveau}, {k.Especes?.Length ?? 0} espèces, émis le {k.EmisUtc:dd/MM HH:mm} UTC)"
                : C.Certificat != null || CertificatRefuse ? "certificat refusé (clé du jeu et du serveur différentes ?)"
                : "pas de certificat";
            return $"Hors ligne : {certificat} · {C.Tickets.Count} tickets · {C.Parties.Count} parties en attente";
        }

        private Contenu C => c ??= Lire();

        private Contenu Lire()
        {
            try
            {
                if (chemin != null && File.Exists(chemin))
                {
                    var lu = ProgressionJson.Lire<Contenu>(File.ReadAllText(chemin));
                    if (lu != null)
                    {
                        lu.Tickets ??= new List<string>();
                        lu.Parties ??= new List<PartieHorsLigne>();
                        return lu;
                    }
                }
            }
            catch (Exception)
            {
                // illisible : on repart de rien (le serveur redonne certificat et tickets à la prochaine connexion)
            }
            return new Contenu();
        }

        private void Ecrire()
        {
            if (chemin == null) return;
            try
            {
                string dossier = Path.GetDirectoryName(chemin);
                if (!string.IsNullOrEmpty(dossier)) Directory.CreateDirectory(dossier);
                File.WriteAllText(chemin, ProgressionJson.Ecrire(C));
            }
            catch (Exception)
            {
                // disque plein ou refusé : la mémoire reste en mémoire pour cette session
            }
        }
    }
}
