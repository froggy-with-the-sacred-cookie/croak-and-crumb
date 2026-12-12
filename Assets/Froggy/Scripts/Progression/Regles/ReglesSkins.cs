using System;
using System.Collections.Generic;
using System.Linq;

namespace Froggy.Progression
{
    /// <summary>Un skin en vente : son identifiant (« Espèce_Nom ») et son prix en froggycoins.</summary>
    public sealed class FicheSkin
    {
        public string Id;
        public int Prix;
    }

    /// <summary>
    /// La boutique de skins (PROGRESSION.md, section 6 bis) : un skin s'achète en froggycoins, jamais en cookies, et ne
    /// change que l'apparence. Le serveur décide, avec les prix de Remote Config (clé « skins »). On n'achète pas un skin
    /// pour une espèce qu'on n'a pas : il ne servirait à rien. En production, la boutique est fermée tant que l'argent réel
    /// n'est pas branché (ServiceProgression.BoutiqueOuverte).
    /// </summary>
    public static class ReglesSkins
    {
        /// <summary>
        /// Les skins connus. Leur rang voyage sur le réseau (un octet, dans le salon) : un skin nouveau s'ajoute à la fin.
        /// Il s'ajoute aussi à ContenuSkins et à Progression.rc, avec sa texture et son portrait ; un test échoue sinon.
        /// </summary>
        public static readonly string[] Catalogue =
        {
            "Froggy_Sakura", "Froggy_Indigo", "Ouaouaron_Braise", "Ouaouaron_Celadon",
            "RainetteDuJapon_Erable", "RainetteDuJapon_Givre", "Dendrobate_Corail", "Dendrobate_Orchidee",
        };

        /// <summary>L'espèce d'un skin, lue dans son identifiant ; null s'il est mal écrit.</summary>
        public static string EspeceDe(string skin)
        {
            int i = skin?.IndexOf('_') ?? -1;
            return i > 0 ? skin.Substring(0, i) : null;
        }

        /// <summary>Le prix d'un skin, ou null s'il n'est pas en vente.</summary>
        public static int? Prix(string skin, IEnumerable<FicheSkin> fiches)
        {
            if (string.IsNullOrEmpty(skin) || fiches == null) return null;
            var f = fiches.FirstOrDefault(x => x != null && x.Id == skin);
            return f != null && f.Prix > 0 ? f.Prix : (int?)null;
        }

        /// <summary>null si l'achat est permis ; sinon la raison.</summary>
        public static string Refus(Profil p, string skin, ValeursProgression v)
        {
            int? prix = Prix(skin, v.Skins);
            if (prix == null || !Catalogue.Contains(skin)) return "skin inconnu";
            if (p.Skins?.Contains(skin) ?? false) return "déjà à toi";
            string espece = EspeceDe(skin);
            if (espece != "Froggy" && !(p.Especes?.Contains(espece) ?? false)) return "débloque d'abord cette grenouille";
            if (p.Froggycoins < prix) return "pas assez de froggycoins";
            return null;
        }

        /// <summary>Retire le prix et ajoute le skin. Refuse (exception) ce que Refus refuserait.</summary>
        public static void Acheter(Profil p, string skin, ValeursProgression v)
        {
            var refus = Refus(p, skin, v);
            if (refus != null) throw new InvalidOperationException("Achat refusé : " + refus);
            p.Froggycoins -= Prix(skin, v.Skins).Value;
            p.Skins ??= new List<string>();
            p.Skins.Add(skin);
        }
    }
}
