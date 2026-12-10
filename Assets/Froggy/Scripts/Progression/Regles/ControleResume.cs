using System;

namespace Froggy.Progression
{
    /// <summary>
    /// Ce que le serveur refuse d'un résumé de partie (PROGRESSION.md, section 6, anti-triche de base). Il ne voit pas
    /// la partie : il croit le résumé, mais il le borne. Le numéro doit être celui de la partie ouverte (un numéro ne
    /// sert qu'une fois), la partie doit avoir duré au moins DureeMinPartieS et au plus AgeMaxPartieS, et les chiffres
    /// doivent être plausibles.
    /// </summary>
    public static class ControleResume
    {
        public const int AgeMaxPartieS = 600;

        /// <summary>null si le résumé est accepté ; sinon la raison du refus.</summary>
        public static string Refus(ResumePartie r, PartieOuverte ouverte, DateTime utc, ValeursProgression v)
        {
            if (r == null) return "résumé absent";
            if (string.IsNullOrEmpty(r.Numero) || ouverte == null || ouverte.Numero != r.Numero) return "numéro de partie inconnu";
            double duree = (utc - ouverte.DebutUtc).TotalSeconds;
            if (duree < v.DureeMinPartieS) return "partie trop courte";
            if (duree > AgeMaxPartieS) return "partie trop ancienne";
            return RefusChiffres(r, v);
        }

        /// <summary>Les chiffres du résumé seuls (joueurs, bots, place, score, sacrés) : null s'ils sont plausibles.</summary>
        public static string RefusChiffres(ResumePartie r, ValeursProgression v)
        {
            if (r.Joueurs < 2 || r.Joueurs > 4) return "nombre de joueurs impossible";
            if (r.Bots < 0 || r.Bots > r.Joueurs - 1) return "nombre de bots impossible";
            if (r.Place < 1 || r.Place > r.Joueurs) return "place impossible";
            if (r.Score < 0 || r.Score > v.CookiesMaxParPartie) return "score impossible";
            if (r.Sacres < 0 || r.Sacres > v.SacresMaxParPartie) return "cookies sacrés impossibles";
            return null;
        }

        /// <summary>Une copie du résumé où une espèce non possédée devient Froggy (la partie compte en Froggy).</summary>
        public static ResumePartie Normaliser(ResumePartie r, Profil p)
        {
            bool possedee = r.Espece == "Froggy" || (r.Espece != null && (p.Especes?.Contains(r.Espece) ?? false));
            return new ResumePartie
            {
                Numero = r.Numero, Mode = r.Mode, Espece = possedee ? r.Espece : "Froggy", Joueurs = r.Joueurs,
                Bots = r.Bots, Place = r.Place, Score = r.Score, Sacres = r.Sacres, Victoire = r.Victoire,
            };
        }
    }
}
