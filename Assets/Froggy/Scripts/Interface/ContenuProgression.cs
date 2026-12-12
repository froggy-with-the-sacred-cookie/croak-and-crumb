using System;
using System.Collections.Generic;
using System.Globalization;
using Froggy.Especes;
using Froggy.Progression;

namespace Froggy.Interface
{
    /// <summary>
    /// Les textes de la progression (PROGRESSION.md, section 5) : l'en-tête de l'accueil, les quêtes et ce que la partie
    /// a rapporté sur l'écran de fin. Du C# pur : les écrans ne font que les placer. Ce qui s'y montre vient du serveur
    /// (GainsPartie, ReponseProfil), jamais d'un calcul fait par le jeu.
    /// Seulement des signes de la police du menu (Nunito) : ni « ✔ », ni « → », ni exposants (« 1re », pas « 1ʳᵉ »).
    /// </summary>
    public static class ContenuProgression
    {
        public const string HorsLigneAccueil = "Hors ligne : les parties ne rapportent rien";
        /// <summary>Le serveur n'a pas encore répondu depuis le lancement (démarrage à froid : jusqu'à 15 s).</summary>
        public const string Connexion = "Connexion aux serveurs…";
        public const string HorsLigneFin = "Hors ligne : cette partie ne rapporte rien";
        /// <summary>Hors ligne avec des tickets (PROGRESSION.md, section 13).</summary>
        public const string HorsLigneEnAttente = "Hors ligne : ton XP comptera à la reconnexion";
        public const string HorsLigneNoteeFin = "Hors ligne : ton XP sera comptée à la reconnexion";

        /// <summary>Ce qu'une reconnexion a récupéré des parties hors ligne ; "" si rien n'a été envoyé.</summary>
        public static string Recuperees(ReponseProfil r)
        {
            if (r == null || r.PartiesRecuperees + r.PartiesRefusees == 0) return "";
            string t = $"+{r.XpRecuperee} XP récupérées ({r.PartiesRecuperees} partie{(r.PartiesRecuperees > 1 ? "s" : "")} hors ligne)";
            return r.PartiesRefusees > 0 ? t + $", {r.PartiesRefusees} non comptée{(r.PartiesRefusees > 1 ? "s" : "")}" : t;
        }
        public const string Calcul = "Calcul des gains…";
        public const string NonComptee = "Partie non comptée";

        // entre deux gains d'une même rangée de l'écran de fin
        private const string Ecart = "   ";

        /// <summary>Un déblocage que le réseau n'a pas laissé partir : rien n'est perdu, il se refera.</summary>
        public static string DeblocageSansReseau(string nom) =>
            $"Pas de réseau : {nom} n'est pas débloquée, tes cookies sont intacts. Réessaie une fois connecté.";

        public static string Barre(int xpDansNiveau, int palier) => $"{xpDansNiveau} / {palier} XP";

        public static string Niveau(int niveau) => $"Niveau {niveau}";

        /// <summary>Le texte d'une quête : « {n} » devient l'objectif, « {espece} » le nom affiché de l'espèce tirée.</summary>
        public static string TexteQuete(FicheQuete f, QueteEnCours q)
        {
            if (f == null) return "";
            string espece = q != null && !string.IsNullOrEmpty(q.Espece) ? q.Espece : f.Espece;
            return Remplir(f.Texte, f.Objectif, espece);
        }

        /// <summary>Complète un modèle de texte de quête (fiche ou AvanceeQuete.Texte).</summary>
        public static string Remplir(string modele, int objectif, string espece)
        {
            return (modele ?? "")
                .Replace("{n}", objectif.ToString(CultureInfo.InvariantCulture))
                .Replace("{espece}", NomEspece(espece));
        }

        /// <summary>« RainetteDuJapon » → « Rainette du Japon » ; une espèce inconnue reste telle quelle.</summary>
        public static string NomEspece(string espece)
        {
            if (string.IsNullOrEmpty(espece) || espece == ReglesQuetes.ToutesEspeces) return "ta grenouille";
            if (Enum.TryParse(espece, out Espece e) && Enum.IsDefined(typeof(Espece), e) && ContenuEspeces.Existe(e))
                return ContenuEspeces.De(e).Nom;
            return espece;
        }

        /// <summary>Les quêtes en cours du profil : de bienvenue, du jour et de la semaine.</summary>
        public static int QuetesEnCours(Profil p) =>
            p == null ? 0 : (p.Bienvenue?.Count ?? 0) + (p.Jour?.Count ?? 0) + (p.Semaine != null ? 1 : 0);

        /// <summary>Le bouton de l'en-tête de l'accueil : « Quêtes (3) ».</summary>
        public static string BoutonQuetes(int nombre) => $"Quêtes ({nombre})";

        /// <summary>Les jours qui restent à la quête de la semaine, aujourd'hui compris (jusqu'au lundi suivant) : « (4 j) ».</summary>
        public static string ResteSemaine(string semaine, string jour)
        {
            if (string.IsNullOrEmpty(semaine) || string.IsNullOrEmpty(jour)) return "";
            try
            {
                int reste = 7 - ReglesCalendrier.JoursEntre(semaine, jour);
                return reste > 0 ? $"({reste} j)" : "";
            }
            catch (FormatException)
            {
                return "";
            }
        }

        /// <summary>
        /// Quand arrive la prochaine quête du jour : en heures arrondies au-dessus, en minutes sous l'heure. Rien quand le
        /// joueur en a déjà le maximum (elles ne s'accumulent pas au-delà).
        /// </summary>
        public static string ProchaineQuete(TimeSpan avant, int nombre, int max)
        {
            if (nombre >= max) return "";
            string dans = avant.TotalMinutes <= 59
                ? $"{Math.Max(1, (int)Math.Ceiling(avant.TotalMinutes))} min"
                : $"{(int)Math.Ceiling(avant.TotalHours)} h";
            return $"Nouvelle quête dans {dans} ({max} au plus)";
        }

        /// <summary>
        /// Ce que la partie a rapporté, ligne à ligne, dans l'ordre du design : l'XP, le niveau passé, les cookies (gagnés,
        /// partie, victoire, 1re victoire du jour), puis les quêtes avancées, les finies d'abord. Vide sans réponse.
        /// </summary>
        public static List<string> LignesGains(GainsPartie g)
        {
            var lignes = new List<string>();
            if (g == null) return lignes;
            if (!g.Comptee)
            {
                lignes.Add(NonComptee);
                return lignes;
            }
            lignes.AddRange(Xp(g));
            lignes.AddRange(Cookies(g));
            foreach (var q in QuetesDansLOrdre(g)) lignes.Add(Quete(q));
            return lignes;
        }

        /// <summary>
        /// Les mêmes gains regroupés en rangées pour l'écran de fin : l'XP et le niveau, puis les cookies, puis une quête
        /// par rangée. Au-delà de <paramref name="max"/> rangées, la dernière dit combien de quêtes restent.
        /// </summary>
        public static List<string> RangeesGains(GainsPartie g, int max)
        {
            var rangees = new List<string>();
            if (g == null) return rangees;
            if (!g.Comptee)
            {
                rangees.Add(NonComptee);
                return rangees;
            }
            rangees.Add(string.Join(Ecart, Xp(g)));
            rangees.Add(string.Join(Ecart, Cookies(g)));

            var quetes = QuetesDansLOrdre(g);
            int place = Math.Max(0, max - rangees.Count);
            if (quetes.Count <= place)
                foreach (var q in quetes) rangees.Add(Quete(q));
            else if (place > 0)
            {
                for (int i = 0; i < place - 1; i++) rangees.Add(Quete(quetes[i]));
                rangees.Add($"… et {quetes.Count - (place - 1)} autres quêtes");
            }
            return rangees;
        }

        private static List<string> Xp(GainsPartie g)
        {
            var l = new List<string> { $"+{g.XpTotal} XP" };
            if (g.NiveauApres > g.NiveauAvant) l.Add($"Niveau {g.NiveauApres} atteint !");
            return l;
        }

        private static List<string> Cookies(GainsPartie g)
        {
            var l = new List<string> { $"+{g.CookiesGagnes} cookies" };
            if (g.CookiesPartie > 0) l.Add($"+{g.CookiesPartie} partie");
            if (g.CookiesVictoire > 0) l.Add($"+{g.CookiesVictoire} victoire");
            if (g.CookiesPremiereVictoire > 0) l.Add($"+{g.CookiesPremiereVictoire} 1re du jour");
            return l;
        }

        private static string Quete(AvanceeQuete q)
        {
            string texte = Remplir(q.Texte, q.Objectif, q.Espece);
            return q.Finie ? $"{texte} : réussie ! +{q.Recompense}" : $"{texte} {q.Progres} / {q.Objectif}";
        }

        // les quêtes finies d'abord (elles rapportent), dans l'ordre reçu sinon
        private static List<AvanceeQuete> QuetesDansLOrdre(GainsPartie g)
        {
            var finies = new List<AvanceeQuete>();
            var autres = new List<AvanceeQuete>();
            if (g.Quetes != null)
                foreach (var q in g.Quetes)
                    if (q != null) (q.Finie ? finies : autres).Add(q);
            finies.AddRange(autres);
            return finies;
        }
    }
}
