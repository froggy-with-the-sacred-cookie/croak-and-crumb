using System;
using System.Collections.Generic;
using System.Linq;

namespace Froggy.Progression
{
    /// <summary>
    /// Les quêtes (PROGRESSION.md, section 6).
    /// Bienvenue : données une seule fois, hors des quêtes du jour, ni changées ni échues.
    /// Du jour : un profil neuf en reçoit QuetesJourMax ; ensuite QuetesParJour de plus par jour de jeu passé, sans
    /// dépasser QuetesJourMax (sauter un jour ne fait rien perdre). Un changement par jour.
    /// De la semaine : une, tirée chaque lundi (à l'heure de remise), finie ou non ; finie, elle libère sa place
    /// jusqu'au lundi suivant.
    /// Une quête liée à une espèce ne se tire que parmi les espèces possédées. Le hasard ne passe que par alea.
    /// </summary>
    public static class ReglesQuetes
    {
        public const string ToutesEspeces = "*";

        /// <summary>La fiche d'une quête, cherchée dans les trois réserves ; null si elle n'existe plus.</summary>
        public static FicheQuete Fiche(string id, ValeursProgression v) =>
            id == null ? null : v.ToutesLesFiches().FirstOrDefault(f => f.Id == id);

        /// <summary>Ajoute les quêtes dues au jour et à la semaine de jeu de cet instant (heure du serveur).</summary>
        public static void Echoir(Profil p, ValeursProgression v, DateTime utc, Random alea)
        {
            p.Bienvenue ??= new List<QueteEnCours>();
            p.Jour ??= new List<QueteEnCours>();
            string jour = ReglesCalendrier.Jour(utc, v.HeureRemiseUtc);
            string semaine = ReglesCalendrier.Semaine(utc, v.HeureRemiseUtc);

            if (!p.BienvenueDonnee)
            {
                foreach (var f in v.QuetesBienvenue)
                {
                    if (p.Bienvenue.Any(q => q.Id == f.Id)) continue;
                    var q = Creer(f, p, alea);
                    if (q != null) p.Bienvenue.Add(q);
                }
                p.BienvenueDonnee = true;
            }

            int aTirer;
            if (p.DernierJour == null)
                aTirer = v.QuetesJourMax - p.Jour.Count;
            else
            {
                int jours = Math.Max(0, ReglesCalendrier.JoursEntre(p.DernierJour, jour));
                aTirer = (int)Math.Min((long)jours * Math.Max(0, v.QuetesParJour), v.QuetesJourMax - p.Jour.Count);
            }
            for (int i = 0; i < aTirer; i++)
            {
                var q = Tirer(v.QuetesJour, p, new List<string>(), alea);
                if (q == null) break;
                p.Jour.Add(q);
            }
            if (p.DernierJour == null || string.CompareOrdinal(jour, p.DernierJour) > 0) p.DernierJour = jour;

            if (p.DerniereSemaine != semaine)
            {
                var exclus = p.Semaine != null ? new List<string> { p.Semaine.Id } : new List<string>();
                p.Semaine = null;
                p.Semaine = Tirer(v.QuetesSemaine, p, exclus, alea) ?? Tirer(v.QuetesSemaine, p, new List<string>(), alea);
                p.DerniereSemaine = semaine;
            }
        }

        /// <summary>Ce qu'une partie apporte à une quête : 0 si son filtre de mode ou d'espèce ne correspond pas.</summary>
        public static int Compte(FicheQuete f, QueteEnCours q, ResumePartie r)
        {
            if (f == null || r == null) return 0;
            if (!string.IsNullOrEmpty(f.Mode) && f.Mode != r.Mode) return 0;
            string espece = q?.Espece ?? (f.Espece == ToutesEspeces ? null : f.Espece);
            if (!string.IsNullOrEmpty(espece) && espece != r.Espece) return 0;
            switch (f.Genre)
            {
                case "parties": return 1;
                case "victoires": return r.Victoire ? 1 : 0;
                case "podiums":
                    return ReglesGains.ParEquipesOuDuel(r.Mode) ? (r.Victoire ? 1 : 0) : (r.Place >= 1 && r.Place <= 2 ? 1 : 0);
                case "cookies": return Math.Max(0, r.Score);
                case "sacres": return Math.Max(0, r.Sacres);
                default: return 0;
            }
        }

        /// <summary>
        /// Fait avancer toutes les quêtes tenues. Une quête finie est retirée et sa récompense ajoutée tout de suite à
        /// p.Cookies. Rend les quêtes qui ont avancé, finies ou non, pour l'écran de fin.
        /// </summary>
        public static List<AvanceeQuete> Avancer(Profil p, ResumePartie r, ValeursProgression v)
        {
            var avancees = new List<AvanceeQuete>();
            AvancerListe(p, p.Bienvenue, r, v, avancees);
            AvancerListe(p, p.Jour, r, v, avancees);
            if (p.Semaine != null)
            {
                var une = new List<QueteEnCours> { p.Semaine };
                AvancerListe(p, une, r, v, avancees);
                if (une.Count == 0) p.Semaine = null;
            }
            return avancees;
        }

        /// <summary>Le changement du jour : remplace une quête du jour par une qu'on n'a pas. Faux s'il a déjà servi.</summary>
        public static bool Changer(Profil p, int index, ValeursProgression v, string jour, Random alea)
        {
            if (p.ChangementDuJour == jour) return false;
            if (p.Jour == null || index < 0 || index >= p.Jour.Count) return false;
            var exclus = p.Jour.Select(q => q.Id).ToList();
            var nouvelle = Tirer(v.QuetesJour, p, exclus, alea);
            if (nouvelle == null) return false;
            p.Jour[index] = nouvelle;
            p.ChangementDuJour = jour;
            return true;
        }

        /// <summary>
        /// Tire une quête de la réserve, ni exclue ni déjà tenue, dont l'espèce est possédée (une fiche « * » reçoit
        /// une espèce possédée au hasard). null si plus rien à tirer.
        /// </summary>
        public static QueteEnCours Tirer(FicheQuete[] reserve, Profil p, ICollection<string> idsExclus, Random alea)
        {
            if (reserve == null) return null;
            var tenues = new HashSet<string>((p.Bienvenue ?? new List<QueteEnCours>()).Concat(p.Jour ?? new List<QueteEnCours>())
                .Select(q => q.Id));
            if (p.Semaine != null) tenues.Add(p.Semaine.Id);
            var candidates = reserve.Where(f => f != null && !tenues.Contains(f.Id)
                                                && (idsExclus == null || !idsExclus.Contains(f.Id))
                                                && EspecePermise(f, p)).ToList();
            if (candidates.Count == 0) return null;
            return Creer(candidates[alea.Next(candidates.Count)], p, alea);
        }

        private static bool EspecePermise(FicheQuete f, Profil p) =>
            string.IsNullOrEmpty(f.Espece) || f.Espece == ToutesEspeces || (p.Especes?.Contains(f.Espece) ?? false);

        private static QueteEnCours Creer(FicheQuete f, Profil p, Random alea)
        {
            if (!EspecePermise(f, p)) return null;
            string espece = f.Espece;
            if (espece == ToutesEspeces)
            {
                var possedees = p.Especes != null && p.Especes.Count > 0 ? p.Especes : new List<string> { "Froggy" };
                espece = possedees[alea.Next(possedees.Count)];
            }
            return new QueteEnCours { Id = f.Id, Progres = 0, Espece = string.IsNullOrEmpty(espece) ? null : espece };
        }

        private static void AvancerListe(Profil p, List<QueteEnCours> liste, ResumePartie r, ValeursProgression v,
            List<AvanceeQuete> avancees)
        {
            if (liste == null) return;
            for (int i = 0; i < liste.Count; i++)
            {
                var q = liste[i];
                var f = Fiche(q.Id, v);
                int n = Compte(f, q, r);
                if (n <= 0) continue;
                q.Progres = (int)Math.Min((long)q.Progres + n, f.Objectif);
                bool finie = q.Progres >= f.Objectif;
                avancees.Add(new AvanceeQuete
                {
                    Id = q.Id, Texte = f.Texte, Espece = q.Espece, Progres = q.Progres, Objectif = f.Objectif,
                    Recompense = f.Recompense, Finie = finie,
                });
                if (!finie) continue;
                p.Cookies += f.Recompense;
                liste.RemoveAt(i);
                i--;
            }
        }
    }
}
