using System.Collections.Generic;
using UnityEngine;

namespace Froggy.Meteo
{
    /// <summary>
    /// La foudre de l'orage (12 décembre 2026, proposition demandée par Florent), en C# pur. Un décor : elle tombe au loin, hors
    /// de l'arène, et ne touche personne. Les instants viennent de la graine de l'événement : le même coup de tonnerre chez tous.
    /// Accessibilité (WCAG 2.3.1 : jamais plus de trois flashs par seconde) : un éclair est UNE lueur, sans clignotement,
    /// qui monte en deux images et retombe doucement, et le suivant attend au moins EcartMin. Dosée par « Flashs ».
    /// </summary>
    public static class ReglesOrage
    {
        public const float Premier = 1.2f;                    // s après le début : il pleut déjà franchement
        public const float EcartMin = 2.5f, EcartMax = 5f;    // s entre deux éclairs
        public const float DureeLueur = 0.7f;                 // s
        public const float RetardPres = 0.35f, RetardLoin = 1.6f;   // s entre l'éclair et son tonnerre : il dit la distance
        public const float Pres = 95f, Loin = 135f;           // m de la caméra : toujours hors de l'arène (76 × 56 m)
        public const float DevantSoi = 35f, Partout = 180f;   // degrés de part et d'autre du regard

        public struct Eclair
        {
            public float instant;      // s depuis le début de l'orage
            public float eloignement;  // 0 (près) à 1 (loin)
            public float ecart;        // degrés par rapport au regard de chacun
            public int forme;          // graine de son dessin

            public float Distance => Mathf.Lerp(Pres, Loin, eloignement);
            public float RetardTonnerre => Mathf.Lerp(RetardPres, RetardLoin, eloignement);
            public float Force => Mathf.Lerp(1f, 0.55f, eloignement);
        }

        /// <summary>Tous les éclairs de cet orage, dans l'ordre. Deux sur trois tombent devant le joueur, le reste n'importe où.</summary>
        public static List<Eclair> Tirer(int graine, float duree)
        {
            var alea = new System.Random(graine);
            var l = new List<Eclair>();
            for (float t = Premier; t < duree - DureeLueur; t += EcartMin + (float)alea.NextDouble() * (EcartMax - EcartMin))
            {
                float angle = alea.NextDouble() < 0.67 ? DevantSoi : Partout;
                l.Add(new Eclair
                {
                    instant = t, eloignement = (float)alea.NextDouble(),
                    ecart = ((float)alea.NextDouble() * 2f - 1f) * angle, forme = alea.Next(),
                });
            }
            return l;
        }

        /// <summary>La lueur d'un éclair, de 0 à 1, à cet âge : une seule bosse.</summary>
        public static float Lueur(float age)
        {
            if (age < 0f || age >= DureeLueur) return 0f;
            float monte = Mathf.Clamp01(age / 0.05f), t = age / DureeLueur;
            return monte * Mathf.Pow(1f - t, 2.5f);
        }
    }
}
