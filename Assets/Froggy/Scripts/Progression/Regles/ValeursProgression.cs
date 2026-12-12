using System;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Froggy.Progression
{
    /// <summary>
    /// Les chiffres de la progression (Docs/Design/PROGRESSION.md, section 7). Le fichier du dépôt
    /// (Assets/Froggy/Services/Progression.rc) les donne ; Remote Config peut les changer sans nouvelle version. Une clé
    /// absente ou mal écrite dans le tableau de bord reprend la valeur de repli (celle du dépôt) : ni plantage, ni zéro.
    /// </summary>
    public sealed class ValeursProgression
    {
        public int[] XpParNiveau, XpBonusPlace;

        public int XpPartieFinie, XpPremiereVictoire, CookiesParCookieGagne, CookiesPartieFinie, CookiesVictoire,
            CookiesPremiereVictoire, PrixEspece, QuetesParJour, QuetesJourMax, HeureRemiseUtc, DureeMinPartieS,
            CookiesMaxParPartie, SacresMaxParPartie;

        /// <summary>Les tickets hors ligne d'avance (PROGRESSION.md, section 13) : une partie hors ligne par ticket.</summary>
        public int TicketsHorsLigne;

        public float GainsContreBots;
        public FicheQuete[] QuetesBienvenue, QuetesJour, QuetesSemaine;

        /// <summary>Les skins en vente et leur prix en froggycoins (ReglesSkins).</summary>
        public FicheSkin[] Skins;

        /// <summary>Lit les entrées de Remote Config ; chaque clé absente ou mal écrite prend la valeur de repli.</summary>
        public static ValeursProgression Lire(JObject entrees, ValeursProgression repli = null)
        {
            entrees ??= new JObject();
            var v = new ValeursProgression
            {
                XpParNiveau = Paliers(entrees["xp_par_niveau"], strictementPositifs: true) ?? repli?.XpParNiveau ?? new int[0],
                XpBonusPlace = Paliers(entrees["xp_bonus_place"], strictementPositifs: false) ?? repli?.XpBonusPlace ?? new int[0],
                XpPartieFinie = Entier(entrees["xp_partie_finie"]) ?? repli?.XpPartieFinie ?? 0,
                XpPremiereVictoire = Entier(entrees["xp_premiere_victoire"]) ?? repli?.XpPremiereVictoire ?? 0,
                CookiesParCookieGagne = Entier(entrees["cookies_par_cookie_gagne"]) ?? repli?.CookiesParCookieGagne ?? 0,
                CookiesPartieFinie = Entier(entrees["cookies_partie_finie"]) ?? repli?.CookiesPartieFinie ?? 0,
                CookiesVictoire = Entier(entrees["cookies_victoire"]) ?? repli?.CookiesVictoire ?? 0,
                CookiesPremiereVictoire = Entier(entrees["cookies_premiere_victoire"]) ?? repli?.CookiesPremiereVictoire ?? 0,
                PrixEspece = Entier(entrees["prix_espece"]) ?? repli?.PrixEspece ?? 0,
                GainsContreBots = Reel(entrees["gains_contre_bots"]) ?? repli?.GainsContreBots ?? 1f,
                QuetesParJour = Entier(entrees["quetes_par_jour"]) ?? repli?.QuetesParJour ?? 0,
                QuetesJourMax = Entier(entrees["quetes_jour_max"]) ?? repli?.QuetesJourMax ?? 0,
                HeureRemiseUtc = Heure(entrees["heure_remise_utc"]) ?? repli?.HeureRemiseUtc ?? 0,
                DureeMinPartieS = Entier(entrees["duree_min_partie_s"]) ?? repli?.DureeMinPartieS ?? 0,
                CookiesMaxParPartie = Entier(entrees["cookies_max_par_partie"]) ?? repli?.CookiesMaxParPartie ?? 0,
                SacresMaxParPartie = Entier(entrees["sacres_max_par_partie"]) ?? repli?.SacresMaxParPartie ?? 0,
                TicketsHorsLigne = Entier(entrees["tickets_hors_ligne"]) ?? repli?.TicketsHorsLigne ?? 0,
                QuetesBienvenue = Fiches(entrees["quetes_bienvenue"]) ?? repli?.QuetesBienvenue ?? new FicheQuete[0],
                QuetesJour = Fiches(entrees["quetes_jour"]) ?? repli?.QuetesJour ?? new FicheQuete[0],
                QuetesSemaine = Fiches(entrees["quetes_semaine"]) ?? repli?.QuetesSemaine ?? new FicheQuete[0],
                Skins = LireSkins(entrees["skins"]) ?? repli?.Skins ?? new FicheSkin[0],
            };
            return v;
        }

        /// <summary>Lit l'objet « entries » d'un fichier .rc (le format écrit par le paquet Remote Config).</summary>
        public static ValeursProgression DepuisRc(string texteRc)
        {
            var racine = JObject.Parse(texteRc);
            return Lire(racine["entries"] as JObject);
        }

        /// <summary>Toutes les fiches, des trois réserves.</summary>
        public FicheQuete[] ToutesLesFiches() =>
            (QuetesBienvenue ?? new FicheQuete[0]).Concat(QuetesJour ?? new FicheQuete[0])
            .Concat(QuetesSemaine ?? new FicheQuete[0]).ToArray();

        // Une valeur JSON peut arriver telle quelle ou sous forme de texte : le tableau de bord rend parfois le texte.
        private static JToken Deplier(JToken t)
        {
            if (t == null || t.Type == JTokenType.Null) return null;
            if (t.Type != JTokenType.String) return t;
            var s = ((string)t).Trim();
            if (s.Length == 0) return null;
            try
            {
                return JToken.Parse(s);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static int? Entier(JToken t)
        {
            t = Deplier(t);
            if (t == null) return null;
            if (t.Type == JTokenType.Integer) return (int)t;
            if (t.Type == JTokenType.Float)
            {
                var d = (double)t;
                return Math.Abs(d - Math.Round(d)) < 1e-9 ? (int)Math.Round(d) : (int?)null;
            }
            return null;
        }

        private static int? Heure(JToken t)
        {
            var h = Entier(t);
            return h is >= 0 and <= 23 ? h : null;
        }

        private static float? Reel(JToken t)
        {
            t = Deplier(t);
            if (t == null) return null;
            if (t.Type == JTokenType.Integer || t.Type == JTokenType.Float) return (float)(double)t;
            return null;
        }

        private static int[] Paliers(JToken t, bool strictementPositifs)
        {
            if (!(Deplier(t) is JArray a) || a.Count == 0) return null;
            var r = new int[a.Count];
            for (int i = 0; i < a.Count; i++)
            {
                var n = Entier(a[i]);
                if (n == null || n < 0 || (strictementPositifs && n == 0)) return null;
                r[i] = n.Value;
            }
            return r;
        }

        // tout ou rien, comme les quêtes : une fiche mal écrite fait reprendre la liste du dépôt
        private static FicheSkin[] LireSkins(JToken t)
        {
            if (!(Deplier(t) is JArray a)) return null;
            try
            {
                var fiches = a.ToObject<FicheSkin[]>();
                return fiches == null || fiches.Any(f => f == null || ReglesSkins.EspeceDe(f.Id) == null || f.Prix <= 0)
                    ? null : fiches;
            }
            catch (Exception e) when (e is JsonException || e is ArgumentException)
            {
                return null;
            }
        }

        private static FicheQuete[] Fiches(JToken t)
        {
            if (!(Deplier(t) is JArray a)) return null;
            try
            {
                var fiches = a.ToObject<FicheQuete[]>();
                if (fiches == null) return null;
                foreach (var f in fiches)
                    if (f == null || string.IsNullOrEmpty(f.Id) || string.IsNullOrEmpty(f.Genre) || f.Objectif <= 0)
                        return null;
                return fiches;
            }
            catch (JsonException)
            {
                return null;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }
}
