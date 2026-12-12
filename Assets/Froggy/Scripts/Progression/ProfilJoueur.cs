using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Froggy.Reseau;
using UnityEngine;

namespace Froggy.Progression
{
    /// <summary>
    /// Le dernier profil reçu du serveur, en lecture seule pour le jeu (PROGRESSION.md, section 8). Rafraîchi au
    /// lancement du menu et à chaque retour au menu ; reçu aussi après une partie (gains) et après une action (quête
    /// changée, espèce débloquée, outils d'essai). Hors ligne (aucune réponse) : Actuel est null et EnLigne faux ; le
    /// certificat gardé sur la machine (Memoire, section 13) donne alors les espèces et le niveau (HorsLigne, Connu).
    /// </summary>
    public static class ProfilJoueur
    {
        /// <summary>null tant qu'aucune réponse.</summary>
        public static ReponseProfil Actuel { get; private set; }

        public static bool EnLigne { get; private set; }

        /// <summary>La dernière réponse qui a récupéré des parties hors ligne (null : aucune depuis).</summary>
        public static ReponseProfil Recuperation { get; private set; }

        public static event Action Change;

        /// <summary>
        /// Faux depuis le lancement tant que le serveur n'a pas répondu, ni échoué : la connexion est en cours. Un module
        /// Cloud Code sans appel depuis 15 minutes redémarre « à froid » : la première réponse peut prendre 6 à 15 s.
        /// </summary>
        public static bool Repondu { get; private set; }

        private static MemoireHorsLigne memoire;

        /// <summary>
        /// Certificat, tickets et parties hors ligne. En jeu : un fichier par fenêtre de joueur dans persistentDataPath ;
        /// hors jeu (tests, éditeur) : en mémoire seulement, jamais le vrai fichier.
        /// </summary>
        public static MemoireHorsLigne Memoire
        {
            get
            {
                // Sortir du mode Play ne vide pas les statiques : la mémoire de la partie pointait encore sur le fichier
                // du joueur (vu le 10/12/2026). Hors jeu, on la laisse et on repart d'une mémoire sans disque.
                if (memoire != null && memoire.SurDisque && !Application.isPlaying) memoire = null;
                return memoire ??= new MemoireHorsLigne(Application.isPlaying ? CheminReel : null,
                    () => ClesProgression.Pour(ServicesFroggy.Environnement), ServicesFroggy.Environnement,
                    () => ServicesFroggy.JoueurEnCache);
            }
            set => memoire = value;
        }

        public static string CheminReel
        {
            get
            {
                string profil = ServicesFroggy.ProfilDeCetteFenetre();
                return Path.Combine(Application.persistentDataPath,
                    "progression_hors_ligne" + (string.IsNullOrEmpty(profil) ? "" : "_" + profil) + ".json");
            }
        }

        /// <summary>Le profil du certificat, pour l'affichage hors ligne (sans cookies ni quêtes) ; null sans certificat.</summary>
        public static ReponseProfil HorsLigne
        {
            get
            {
                var k = Memoire.Certifie;
                if (k == null) return null;
                return new ReponseProfil
                {
                    Profil = new Profil { Niveau = k.Niveau, XpDansNiveau = k.XpDansNiveau, Especes = (k.Especes ?? new string[0]).ToList() },
                    XpParNiveau = k.XpParNiveau,
                    MaintenantUtc = k.EmisUtc,
                };
            }
        }

        /// <summary>Le profil connu : celui du serveur, sinon celui du certificat (hors ligne), sinon null.</summary>
        public static Profil Connu => Actuel?.Profil ?? HorsLigne?.Profil;

        /// <summary>Remet l'état du lancement du jeu (aussi pour les tests).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reinitialiser()
        {
            Actuel = null;
            EnLigne = false;
            Repondu = false;
            Recuperation = null;
            Change = null;
            memoire = null;
        }

        /// <summary>Relit le profil ; s'il y a des parties hors ligne en attente, les envoie d'abord (la réponse vaut profil).</summary>
        public static async Task Rafraichir()
        {
            var attente = Memoire.Parties.ToList();
            if (attente.Count == 0)
            {
                Recevoir(await ClientProgression.Profil());
                return;
            }
            ReponseProfil r = await ClientProgression.RecupererHorsLigne(attente);
            if (r?.Profil != null) Memoire.Retirer(attente);
            Recevoir(r);
        }

        /// <summary>Note une partie jouée hors ligne (solo) ; faux s'il ne reste pas de ticket.</summary>
        public static bool NoterHorsLigne(ResumePartie r, int dureeS) => Memoire.Noter(r, dureeS);

        /// <summary>Une réponse du serveur ; null : hors ligne. Une réponse sans profil (refus) garde le profil connu.</summary>
        public static void Recevoir(ReponseProfil r)
        {
            Repondu = true;
            if (r == null)
            {
                Actuel = null;
                EnLigne = false;
            }
            else
            {
                EnLigne = true;
                if (r.Profil != null) Actuel = r;
                Recuperation = r.PartiesRecuperees + r.PartiesRefusees > 0 ? r : null;
                Memoire.Recevoir(r.Certificat, r.Tickets);
            }
            Change?.Invoke();
        }

        /// <summary>Le profil rendu avec les gains d'une partie, avec les valeurs d'affichage déjà connues.</summary>
        public static void RecevoirGains(GainsPartie g)
        {
            if (g?.Profil == null) return;
            Recevoir(new ReponseProfil
            {
                Profil = g.Profil,
                XpParNiveau = g.XpParNiveau ?? Actuel?.XpParNiveau,
                PrixEspece = Actuel?.PrixEspece ?? 0,
                HeureRemiseUtc = Actuel?.HeureRemiseUtc ?? 0,
                QuetesJourMax = Actuel?.QuetesJourMax ?? 0,
                Fiches = Actuel?.Fiches,
                Skins = Actuel?.Skins,
                MaintenantUtc = DateTime.UtcNow,
                Certificat = g.Certificat,
            });
        }
    }
}
