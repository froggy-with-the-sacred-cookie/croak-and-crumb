using System;

namespace Froggy.Progression
{
    /// <summary>
    /// Ce que rapporte une partie finie (PROGRESSION.md, section 6), d'où que vienne son résumé (le jeu aujourd'hui,
    /// notre serveur de partie demain).
    /// XP : la partie finie, un bonus de place (en 2v2 et en 1v1 : celui du 1er pour une victoire, sinon rien), la
    /// première victoire du jour. Cookies : le score de fin un pour un, la partie finie, la victoire, la première
    /// victoire du jour. Contre des bots, tout est multiplié par GainsContreBots (arrondi au plus proche, ½ vers le haut).
    /// </summary>
    public static class ReglesGains
    {
        public static bool ParEquipesOuDuel(string mode) => mode == "DeuxContreDeux" || mode == "UnContreUn";

        /// <summary>Calcule les gains d'un résumé, sans rien modifier.</summary>
        public static GainsPartie Calculer(ResumePartie r, Profil p, ValeursProgression v, string jour)
        {
            bool premiere = r.Victoire && p.PremiereVictoire != jour;
            int bonusPlace = ParEquipesOuDuel(r.Mode)
                ? (r.Victoire ? Case(v.XpBonusPlace, 0) : 0)
                : Case(v.XpBonusPlace, r.Place - 1);

            float m = r.Bots > 0 ? v.GainsContreBots : 1f;
            var xp = Multiplier(m, v.XpPartieFinie, bonusPlace, premiere ? v.XpPremiereVictoire : 0);
            var cookies = Multiplier(m, Math.Max(r.Score, 0) * v.CookiesParCookieGagne, v.CookiesPartieFinie,
                r.Victoire ? v.CookiesVictoire : 0, premiere ? v.CookiesPremiereVictoire : 0);

            return new GainsPartie
            {
                Comptee = true,
                Victoire = r.Victoire,
                PremiereVictoireDuJour = premiere,
                XpPartie = xp[0],
                XpPlace = xp[1],
                XpPremiereVictoire = xp[2],
                CookiesGagnes = cookies[0],
                CookiesPartie = cookies[1],
                CookiesVictoire = cookies[2],
                CookiesPremiereVictoire = cookies[3],
                NiveauAvant = p.Niveau,
                NiveauApres = p.Niveau,
            };
        }

        /// <summary>
        /// Porte les gains au profil : XP et niveau, cookies (sans ceux des quêtes, que ReglesQuetes.Avancer verse
        /// lui-même), première victoire du jour, nombre de parties et de victoires.
        /// </summary>
        public static void Appliquer(GainsPartie g, Profil p, string jour, ValeursProgression v)
        {
            g.NiveauAvant = p.Niveau;
            g.XpDansNiveauAvant = p.XpDansNiveau;
            (p.Niveau, p.XpDansNiveau) = ReglesNiveaux.Ajouter(p.Niveau, p.XpDansNiveau, g.XpTotal, v.XpParNiveau);
            g.NiveauApres = p.Niveau;
            p.Cookies += g.CookiesTotal - g.CookiesQuetes;
            p.Parties++;
            if (g.Victoire) p.Victoires++;
            if (g.PremiereVictoireDuJour) p.PremiereVictoire = jour;
        }

        private static int Case(int[] t, int i) => t != null && i >= 0 && i < t.Length ? t[i] : 0;

        /// <summary>
        /// Multiplie chaque part et l'arrondit de sorte que leur somme soit l'arrondi du total (arrondi des sommes
        /// cumulées) : l'écran de fin additionne les lignes, il doit tomber juste.
        /// </summary>
        private static int[] Multiplier(float m, params int[] parts)
        {
            var r = new int[parts.Length];
            long cumul = 0;
            int arrondiAvant = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                cumul += parts[i];
                int arrondi = (int)Math.Floor(cumul * (double)m + 0.5);
                r[i] = arrondi - arrondiAvant;
                arrondiAvant = arrondi;
            }
            return r;
        }
    }
}
