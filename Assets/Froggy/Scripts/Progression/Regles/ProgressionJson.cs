using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace Froggy.Progression
{
    /// <summary>
    /// Le JSON de la progression, échangé en texte entre le jeu et le module Cloud Code. Le profil suit exactement le
    /// schéma du design (section 8 : monnaie.cookies, quetes.jour…), où qu'il soit (seul ou dans une réponse) ; un
    /// profil d'une version plus ancienne se convertit à la lecture, sans rien perdre.
    /// </summary>
    public static class ProgressionJson
    {
        private static readonly JsonSerializerSettings Reglages = new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            DateTimeZoneHandling = DateTimeZoneHandling.Utc,
            // Les jours (« 2026-12-10 ») restent du texte : sans cela, Newtonsoft en ferait des dates.
            DateParseHandling = DateParseHandling.None,
            NullValueHandling = NullValueHandling.Ignore,
            Converters = { new ConvertisseurProfil() },
        };

        public static string Ecrire(Profil p) => p == null ? null : EnObjet(p).ToString(Formatting.None);

        /// <summary>null ou vide : pas de profil (null). Un texte illisible lève une JsonException, jamais null.</summary>
        public static Profil LireProfil(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            JToken t;
            using (var lecteur = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None })
                t = JToken.ReadFrom(lecteur);
            if (!(t is JObject o)) throw new JsonSerializationException("Le profil n'est pas un objet JSON.");
            return DepuisObjet(o);
        }

        public static string Ecrire(object o) => JsonConvert.SerializeObject(o, Reglages);

        public static T Lire<T>(string json) =>
            string.IsNullOrWhiteSpace(json) ? default : JsonConvert.DeserializeObject<T>(json, Reglages);

        private static JObject EnObjet(Profil p)
        {
            var quetes = new JObject
            {
                ["bienvenueDonnee"] = p.BienvenueDonnee,
                ["bienvenue"] = new JArray((p.Bienvenue ?? new List<QueteEnCours>()).Select(Quete)),
                ["jour"] = new JArray((p.Jour ?? new List<QueteEnCours>()).Select(Quete)),
            };
            if (p.Semaine != null) quetes["semaine"] = Quete(p.Semaine);
            Texte(quetes, "dernierJour", p.DernierJour);
            Texte(quetes, "derniereSemaine", p.DerniereSemaine);
            Texte(quetes, "changementDuJour", p.ChangementDuJour);

            var o = new JObject
            {
                ["version"] = p.Version,
                ["niveau"] = p.Niveau,
                ["xpDansNiveau"] = p.XpDansNiveau,
                ["monnaie"] = new JObject { ["cookies"] = p.Cookies, ["froggycoins"] = p.Froggycoins },
                ["especes"] = new JArray((p.Especes ?? new List<string>()).Cast<object>().ToArray()),
                ["skins"] = new JArray((p.Skins ?? new List<string>()).Cast<object>().ToArray()),
                ["quetes"] = quetes,
            };
            Texte(o, "premiereVictoire", p.PremiereVictoire);
            o["parties"] = p.Parties;
            o["victoires"] = p.Victoires;
            var especes = new JObject();
            foreach (var kv in p.PartiesParEspece ?? new Dictionary<string, int>()) especes[kv.Key] = kv.Value;
            o["compteurs"] = new JObject { ["cookies"] = p.CookiesRapportes, ["sacres"] = p.Sacres, ["especes"] = especes };
            return o;
        }

        private static JObject Quete(QueteEnCours q)
        {
            var o = new JObject { ["id"] = q.Id, ["progres"] = q.Progres };
            Texte(o, "espece", q.Espece);
            return o;
        }

        private static void Texte(JObject o, string cle, string valeur)
        {
            if (valeur != null) o[cle] = valeur;
        }

        private static Profil DepuisObjet(JObject o)
        {
            var q = o["quetes"] as JObject ?? new JObject();
            var p = new Profil
            {
                Version = (int?)o["version"] ?? 0,
                Niveau = Math.Max(1, (int?)o["niveau"] ?? 1),
                XpDansNiveau = Math.Max(0, (int?)o["xpDansNiveau"] ?? 0),
                Cookies = (int?)o["monnaie"]?["cookies"] ?? 0,
                Parties = (int?)o["parties"] ?? 0,
                Victoires = (int?)o["victoires"] ?? 0,
                Especes = (o["especes"] as JArray)?.Select(e => (string)e).Where(e => !string.IsNullOrEmpty(e))
                    .Distinct().ToList() ?? new List<string>(),
                Froggycoins = Math.Max(0, (int?)o["monnaie"]?["froggycoins"] ?? 0),
                Skins = (o["skins"] as JArray)?.Select(e => (string)e).Where(e => !string.IsNullOrEmpty(e))
                    .Distinct().ToList() ?? new List<string>(),
                CookiesRapportes = (int?)o["compteurs"]?["cookies"] ?? 0,
                Sacres = (int?)o["compteurs"]?["sacres"] ?? 0,
                PartiesParEspece = (o["compteurs"]?["especes"] as JObject)?.Properties()
                    .ToDictionary(e => e.Name, e => (int?)e.Value ?? 0) ?? new Dictionary<string, int>(),
                BienvenueDonnee = (bool?)q["bienvenueDonnee"] ?? false,
                Bienvenue = Quetes(q["bienvenue"]),
                Jour = Quetes(q["jour"]),
                Semaine = q["semaine"] is JObject s ? Quete(s) : null,
                DernierJour = (string)q["dernierJour"],
                DerniereSemaine = (string)q["derniereSemaine"],
                ChangementDuJour = (string)q["changementDuJour"],
                PremiereVictoire = (string)o["premiereVictoire"],
            };
            Convertir(p);
            return p;
        }

        /// <summary>
        /// Amène un profil d'une version plus ancienne à la version actuelle. Version 0 (sans numéro) vers 1 : Froggy
        /// est toujours possédée. Une conversion future s'ajoute ici, à la suite, sans retirer les précédentes.
        /// </summary>
        private static void Convertir(Profil p)
        {
            if (p.Version < 1)
            {
                if (!p.Especes.Contains("Froggy")) p.Especes.Insert(0, "Froggy");
                p.Version = 1;
            }
            if (!p.Especes.Contains("Froggy")) p.Especes.Insert(0, "Froggy");
        }

        private static List<QueteEnCours> Quetes(JToken t) =>
            (t as JArray)?.OfType<JObject>().Select(Quete).ToList() ?? new List<QueteEnCours>();

        private static QueteEnCours Quete(JObject o) =>
            new QueteEnCours { Id = (string)o["id"], Progres = (int?)o["progres"] ?? 0, Espece = (string)o["espece"] };

        /// <summary>Pour qu'un profil garde son schéma quand il voyage dans une réponse ou des gains.</summary>
        private sealed class ConvertisseurProfil : JsonConverter<Profil>
        {
            public override void WriteJson(JsonWriter writer, Profil value, JsonSerializer serializer)
            {
                if (value == null) writer.WriteNull();
                else EnObjet(value).WriteTo(writer);
            }

            public override Profil ReadJson(JsonReader reader, Type objectType, Profil existingValue,
                bool hasExistingValue, JsonSerializer serializer)
            {
                if (reader.TokenType == JsonToken.Null) return null;
                return DepuisObjet(JObject.Load(reader));
            }
        }
    }
}
