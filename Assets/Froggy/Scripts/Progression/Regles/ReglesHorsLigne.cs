using System;
using System.Collections.Generic;
using System.Linq;

namespace Froggy.Progression
{
    /// <summary>Un ticket hors ligne émis par le serveur (données Private du joueur) : son numéro et l'heure de son émission.</summary>
    public sealed class TicketHorsLigne
    {
        public string Id;
        public DateTime EmisUtc;
    }

    /// <summary>Une partie jouée hors ligne, notée par le jeu avec un ticket : sa durée mesurée et son résumé.</summary>
    public sealed class PartieHorsLigne
    {
        public string Ticket;
        public int DureeS;
        public ResumePartie Resume;
    }

    /// <summary>
    /// L'XP des parties hors ligne (PROGRESSION.md, section 13, option B choisie par Florent le 10 décembre). Personne ne
    /// voit une partie hors ligne : son résumé peut être réécrit. On ne peut donc pas empêcher la triche, seulement la
    /// plafonner : un ticket par partie (le serveur en donne TicketsHorsLigne), les bornes d'une partie en ligne, et
    /// assez de temps écoulé depuis l'émission des tickets, sur l'horloge du serveur.
    /// </summary>
    public static class ReglesHorsLigne
    {
        /// <summary>Complète la réserve jusqu'à <paramref name="nombre"/> tickets neufs ; vrai si elle a changé.</summary>
        public static bool Completer(List<TicketHorsLigne> tickets, int nombre, DateTime utc)
        {
            bool change = false;
            while (tickets.Count < nombre)
            {
                tickets.Add(new TicketHorsLigne { Id = Guid.NewGuid().ToString("N"), EmisUtc = utc });
                change = true;
            }
            return change;
        }

        /// <summary>Ce qu'on refuse d'une partie, ticket mis à part : null si elle est plausible.</summary>
        public static string Refus(PartieHorsLigne p, ValeursProgression v)
        {
            if (p?.Resume == null) return "partie illisible";
            if (p.DureeS < v.DureeMinPartieS) return "partie trop courte";
            if (p.DureeS > ControleResume.AgeMaxPartieS) return "partie trop longue";
            return ControleResume.RefusChiffres(p.Resume, v);
        }

        /// <summary>
        /// Les parties qu'on croit : un ticket émis et pas encore servi (une fois par envoi), une partie plausible, et le
        /// temps. Les parties se jouent l'une après l'autre, toutes après l'émission de leur ticket : les tickets les plus
        /// récents d'abord, la somme des durées acceptées doit tenir dans le temps écoulé depuis chaque émission. Les
        /// raisons des refus s'ajoutent à <paramref name="refus"/>.
        /// </summary>
        public static List<PartieHorsLigne> Trier(IEnumerable<PartieHorsLigne> parties, IEnumerable<TicketHorsLigne> tickets,
            DateTime utc, ValeursProgression v, List<string> refus)
        {
            var emis = new Dictionary<string, DateTime>();
            foreach (var t in tickets ?? Enumerable.Empty<TicketHorsLigne>())
                if (t?.Id != null) emis[t.Id] = t.EmisUtc;

            var vus = new HashSet<string>();
            var candidates = new List<PartieHorsLigne>();
            foreach (var p in parties ?? Enumerable.Empty<PartieHorsLigne>())
            {
                string r = p?.Ticket == null || !emis.ContainsKey(p.Ticket) ? "ticket inconnu ou déjà servi"
                    : !vus.Add(p.Ticket) ? "ticket envoyé deux fois"
                    : Refus(p, v);
                if (r != null) refus.Add(r);
                else candidates.Add(p);
            }

            var acceptees = new List<PartieHorsLigne>();
            double cumul = 0d;
            foreach (var p in candidates.OrderByDescending(p => emis[p.Ticket]))
            {
                if (cumul + p.DureeS > (utc - emis[p.Ticket]).TotalSeconds)
                {
                    refus.Add("pas assez de temps depuis le ticket");
                    continue;
                }
                cumul += p.DureeS;
                acceptees.Add(p);
            }
            return acceptees;
        }

        /// <summary>
        /// Ajoute l'XP des parties acceptées, comme une partie en ligne contre des bots (hors ligne, les autres joueurs sont
        /// des bots, quoi qu'en dise le résumé), sans la première victoire du jour : elle rapporte aussi des cookies, on la
        /// garde pour une partie en ligne. Ni cookies, ni quêtes, ni compteurs. Rend l'XP ajoutée.
        /// </summary>
        public static int Appliquer(IEnumerable<PartieHorsLigne> acceptees, Profil p, ValeursProgression v)
        {
            int total = 0;
            foreach (var a in acceptees)
            {
                var r = ControleResume.Normaliser(a.Resume, p);
                r.Bots = Math.Max(1, r.Joueurs - 1);
                // jour = celui de la dernière première victoire : jamais de bonus du jour hors ligne
                var g = ReglesGains.Calculer(r, p, v, p.PremiereVictoire);
                (p.Niveau, p.XpDansNiveau) = ReglesNiveaux.Ajouter(p.Niveau, p.XpDansNiveau, g.XpTotal, v.XpParNiveau);
                total += g.XpTotal;
            }
            return total;
        }
    }
}
