using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Froggy.Progression
{
    /// <summary>
    /// Le dernier profil reçu du serveur, en lecture seule pour le jeu (PROGRESSION.md, section 8). Rafraîchi au
    /// lancement du menu et à chaque retour au menu ; reçu aussi après une partie (gains) et après une action (quête
    /// changée, espèce débloquée, outils d'essai). Hors ligne (aucune réponse) : Actuel est null et EnLigne faux.
    /// </summary>
    public static class ProfilJoueur
    {
        /// <summary>null tant qu'aucune réponse.</summary>
        public static ReponseProfil Actuel { get; private set; }

        public static bool EnLigne { get; private set; }

        public static event Action Change;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reinitialiser()
        {
            Actuel = null;
            EnLigne = false;
            Change = null;
        }

        public static async Task Rafraichir() => Recevoir(await ClientProgression.Profil());

        /// <summary>Une réponse du serveur ; null : hors ligne. Une réponse sans profil (refus) garde le profil connu.</summary>
        public static void Recevoir(ReponseProfil r)
        {
            if (r == null)
            {
                Actuel = null;
                EnLigne = false;
            }
            else
            {
                EnLigne = true;
                if (r.Profil != null) Actuel = r;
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
                MaintenantUtc = DateTime.UtcNow,
            });
        }
    }
}
