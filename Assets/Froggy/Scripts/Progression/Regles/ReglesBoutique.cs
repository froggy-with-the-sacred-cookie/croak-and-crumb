using System;
using System.Collections.Generic;
using System.Linq;

namespace Froggy.Progression
{
    /// <summary>
    /// Le déblocage des espèces (PROGRESSION.md, section 6) : tout le monde a Froggy, les autres coûtent PrixEspece
    /// cookies chacune, dans l'ordre que le joueur veut. Une espèce ajoutée à l'énum Espece s'ajoute aussi ici (un test
    /// compare les deux).
    /// </summary>
    public static class ReglesBoutique
    {
        public static readonly string[] Especes = { "Froggy", "Ouaouaron", "RainetteDuJapon", "Dendrobate" };

        /// <summary>null si le déblocage est permis ; sinon « inconnue », « déjà possédée » ou « pas assez de cookies ».</summary>
        public static string Refus(Profil p, string espece, ValeursProgression v)
        {
            if (string.IsNullOrEmpty(espece) || !Especes.Contains(espece)) return "inconnue";
            if (espece == "Froggy" || (p.Especes?.Contains(espece) ?? false)) return "déjà possédée";
            if (p.Cookies < v.PrixEspece) return "pas assez de cookies";
            return null;
        }

        /// <summary>Retire le prix et ajoute l'espèce. Refuse (exception) ce que Refus refuserait.</summary>
        public static void Debloquer(Profil p, string espece, ValeursProgression v)
        {
            var refus = Refus(p, espece, v);
            if (refus != null) throw new InvalidOperationException("Déblocage refusé : " + refus);
            p.Cookies -= v.PrixEspece;
            p.Especes ??= new List<string> { "Froggy" };
            p.Especes.Add(espece);
        }
    }
}
