using System.Collections.Generic;
using Froggy.Progression;
using UnityEngine;

namespace Froggy.Especes
{
    /// <summary>Le dessin de la peau, repris dans les écrans : jamais la couleur seule (skill accessibilite).</summary>
    public enum MotifPeau { Joues, Rayures, Bande, Taches }

    /// <summary>Une grenouille habillée : son espèce, son skin (null : d'origine) et les couleurs que l'interface lui prend.</summary>
    public readonly struct Habit
    {
        public readonly Espece Espece;
        public readonly string Skin;
        public readonly string Nom;
        /// <summary>Fond : la couleur qui domine. Nuit : la plus sombre (textes). Ventre : la plus claire (panneaux).</summary>
        public readonly Color Fond, Nuit, Ventre;
        public readonly MotifPeau Motif;

        public Habit(Espece espece, string skin, string nom, int fond, int nuit, int ventre, MotifPeau motif)
        {
            Espece = espece;
            Skin = skin;
            Nom = nom;
            Fond = Hexa(fond);
            Nuit = Hexa(nuit);
            Ventre = Hexa(ventre);
            Motif = motif;
        }

        private static Color Hexa(int c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);

        /// <summary>Le portrait pour les cartes (Interface/Resources/Skins/Portraits/).</summary>
        public string Portrait => "Skins/Portraits/" + (Skin ?? Espece.ToString());

        public bool Meme(Habit h) => h.Espece == Espece && h.Skin == Skin;
    }

    /// <summary>
    /// Les habits de chaque espèce : celui d'origine, puis ses skins (ReglesSkins.Catalogue). Un skin ne change que la
    /// texture de la peau (Personnages/Resources/Skins/, faites par Tools/skins_textures.py), jamais le jeu. Ses
    /// trois couleurs habillent aussi toute l'interface (ThemePeau). Skin nouveau : une ligne ici, sa texture, son
    /// portrait (Froggy ▸ Skins ▸ Photographier les portraits) et son prix dans Progression.rc ; un test échoue sinon.
    /// </summary>
    public static class ContenuSkins
    {
        private static readonly Habit[] tous =
        {
            new Habit(Espece.Froggy, null, "D'origine", 0x6fae3c, 0x17301a, 0xf3ead2, MotifPeau.Joues),
            new Habit(Espece.Froggy, "Froggy_Sakura", "Sakura", 0xf58fb2, 0x4a1030, 0xfff6f7, MotifPeau.Joues),
            new Habit(Espece.Froggy, "Froggy_Indigo", "Indigo", 0x8fa0f2, 0x141a4a, 0xeef3ff, MotifPeau.Joues),
            new Habit(Espece.Ouaouaron, null, "D'origine", 0xe0cf3a, 0x2f3213, 0xf6f0dc, MotifPeau.Rayures),
            new Habit(Espece.Ouaouaron, "Ouaouaron_Braise", "Braise", 0xff7a2b, 0x26202a, 0xffe9cb, MotifPeau.Rayures),
            new Habit(Espece.Ouaouaron, "Ouaouaron_Celadon", "Céladon", 0x5fc0ab, 0x17305e, 0xf7f6ea, MotifPeau.Rayures),
            new Habit(Espece.RainetteDuJapon, null, "D'origine", 0xa4d24a, 0x43291a, 0xf7f3e6, MotifPeau.Bande),
            new Habit(Espece.RainetteDuJapon, "RainetteDuJapon_Erable", "Érable", 0xf0673c, 0x3a1414, 0xf6f0dc, MotifPeau.Bande),
            new Habit(Espece.RainetteDuJapon, "RainetteDuJapon_Givre", "Givre", 0x62b8ef, 0x12294f, 0xf4faff, MotifPeau.Bande),
            new Habit(Espece.Dendrobate, null, "D'origine", 0x5b98e6, 0x12141c, 0xfbe98a, MotifPeau.Taches),
            new Habit(Espece.Dendrobate, "Dendrobate_Corail", "Corail", 0xf0503c, 0x1d1620, 0xf6f1e8, MotifPeau.Taches),
            new Habit(Espece.Dendrobate, "Dendrobate_Orchidee", "Orchidée", 0xee6cba, 0x2b1650, 0xe2fbf1, MotifPeau.Taches),
        };

        public static IReadOnlyList<Habit> Tous => tous;

        /// <summary>L'habit d'une espèce avec ce skin ; un skin inconnu, ou d'une autre espèce, donne celui d'origine.</summary>
        public static Habit De(Espece espece, string skin)
        {
            Habit origine = tous[0];
            foreach (Habit h in tous)
            {
                if (h.Espece != espece) continue;
                if (h.Skin == null) origine = h;
                if (h.Skin == skin) return h;
            }
            return origine;
        }

        /// <summary>L'habit qui vend ce skin ; faux s'il n'existe pas.</summary>
        public static bool Trouver(string skin, out Habit habit)
        {
            foreach (Habit h in tous)
                if (h.Skin != null && h.Skin == skin)
                {
                    habit = h;
                    return true;
                }
            habit = default;
            return false;
        }

        public static List<Habit> Pour(Espece espece)
        {
            var l = new List<Habit>();
            foreach (Habit h in tous)
                if (h.Espece == espece) l.Add(h);
            return l;
        }

        /// <summary>Le numéro d'un skin sur le réseau : 0 pour l'origine, puis son rang dans le catalogue.</summary>
        public static byte Numero(string skin) => (byte)(System.Array.IndexOf(ReglesSkins.Catalogue, skin) + 1);

        /// <summary>Le skin d'un numéro reçu ; null (d'origine) s'il est inconnu ou s'il n'est pas à cette espèce.</summary>
        public static string DeNumero(byte numero, Espece espece)
        {
            if (numero == 0 || numero > ReglesSkins.Catalogue.Length) return null;
            string skin = ReglesSkins.Catalogue[numero - 1];
            return ReglesSkins.EspeceDe(skin) == espece.ToString() ? skin : null;
        }
    }
}
