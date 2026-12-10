using System;
using System.Globalization;

namespace Froggy.Progression
{
    /// <summary>
    /// Le jour et la semaine de jeu (PROGRESSION.md, section 6), toujours à l'heure du serveur : la journée change à
    /// l'heure de remise (UTC), pour qu'une soirée ne soit pas coupée en deux ; la semaine change le lundi à la même
    /// heure. Les jours s'écrivent « yyyy-MM-dd ».
    /// </summary>
    public static class ReglesCalendrier
    {
        public const string Format = "yyyy-MM-dd";

        /// <summary>La date du jour de jeu : avant l'heure de remise, c'est encore la veille.</summary>
        public static string Jour(DateTime utc, int heureRemiseUtc) => Ecrire(DateDuJour(utc, heureRemiseUtc));

        /// <summary>Le lundi de la semaine de ce jour de jeu.</summary>
        public static string Semaine(DateTime utc, int heureRemiseUtc)
        {
            var jour = DateDuJour(utc, heureRemiseUtc);
            int depuisLundi = ((int)jour.DayOfWeek + 6) % 7;
            return Ecrire(jour.AddDays(-depuisLundi));
        }

        public static int JoursEntre(string avant, string apres) => (int)(Lire(apres) - Lire(avant)).TotalDays;

        /// <summary>Le temps qui reste avant que le jour de jeu change.</summary>
        public static TimeSpan AvantProchainJour(DateTime utc, int heureRemiseUtc)
        {
            var prochain = DateDuJour(utc, heureRemiseUtc).AddDays(1).AddHours(heureRemiseUtc);
            return prochain - EnUtc(utc);
        }

        /// <summary>Le jour qui précède (ou suit) un jour de jeu.</summary>
        public static string Decaler(string jour, int jours) => Ecrire(Lire(jour).AddDays(jours));

        public static DateTime Lire(string jour) =>
            DateTime.SpecifyKind(DateTime.ParseExact(jour, Format, CultureInfo.InvariantCulture), DateTimeKind.Utc);

        private static DateTime DateDuJour(DateTime utc, int heureRemiseUtc) =>
            EnUtc(utc).AddHours(-heureRemiseUtc).Date;

        private static DateTime EnUtc(DateTime t) =>
            t.Kind == DateTimeKind.Local ? t.ToUniversalTime() : DateTime.SpecifyKind(t, DateTimeKind.Utc);

        private static string Ecrire(DateTime jour) => jour.ToString(Format, CultureInfo.InvariantCulture);
    }
}
