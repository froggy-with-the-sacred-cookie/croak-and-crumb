using System;
using System.Collections.Generic;
using UnityEngine;

namespace Froggy.Meteo
{
    /// <summary>
    /// Les plaques de verglas (12 décembre 2026, proposition demandée par Florent), en C# pur : où elles se posent, et ce
    /// qu'elles changent. Une plaque est un disque : xyz son centre au sol, w son rayon. Dessus, Froggy garde son allure et sa
    /// vitesse de pointe, mais elle met longtemps à partir, à tourner et à s'arrêter (« adhérence » : la part de
    /// l'accélération au sol qui reste). Hors d'une plaque, rien ne change. Un saut part comme d'habitude.
    /// En ligne, l'hôte tire les places et les envoie (MeteoReseau) : le sol n'est sondé qu'une fois, chez lui.
    /// </summary>
    public static class ReglesVerglas
    {
        /// <summary>Autant que le shader en sait dessiner (Meteo.hlsl, FROGGY_PLAQUES).</summary>
        public const int Max = 16;

        /// <summary>Le bord dessiné ondule : on ne glisse qu'un peu plus loin que lui, jamais avant.</summary>
        public const float Marge = 0.2f;

        /// <summary>Entre deux plaques, toujours de quoi passer à pied sec, en m.</summary>
        public const float Passage = 1.6f;

        /// <summary>Au-dessus ou en dessous d'une plaque (un pont), on ne glisse pas, en m.</summary>
        public const float Hauteur = 1.2f;

        /// <summary>
        /// Tire jusqu'à « nombre » plaques dans l'emprise. « sol(x, z, rayon) » rend la hauteur du sol si la plaque tient là
        /// (plat, sans obstacle, loin de l'eau et des départs), sinon NaN. Même graine et même sol : mêmes plaques.
        /// </summary>
        public static void Placer(int graine, int nombre, float rayonMin, float rayonMax, Rect emprise,
            Func<float, float, float, float> sol, List<Vector4> plaques)
        {
            plaques.Clear();
            nombre = Mathf.Min(nombre, Max);
            var alea = new System.Random(graine);
            for (int essai = 0; essai < nombre * 60 && plaques.Count < nombre; essai++)
            {
                float r = rayonMin + (float)alea.NextDouble() * (rayonMax - rayonMin);
                float x = emprise.xMin + (float)alea.NextDouble() * emprise.width;
                float z = emprise.yMin + (float)alea.NextDouble() * emprise.height;
                bool libre = true;
                foreach (var p in plaques)
                {
                    float dx = p.x - x, dz = p.z - z, ecart = p.w + r + Passage;
                    if (dx * dx + dz * dz < ecart * ecart) { libre = false; break; }
                }
                if (!libre) continue;
                float y = sol(x, z, r);
                if (float.IsNaN(y)) continue;
                plaques.Add(new Vector4(x, y, z, r));
            }
        }

        /// <summary>Ce point est-il sur une plaque ?</summary>
        public static bool Dessus(Vector3 point, IReadOnlyList<Vector4> plaques)
        {
            for (int i = 0; i < plaques.Count; i++)
            {
                Vector4 p = plaques[i];
                float dx = p.x - point.x, dz = p.z - point.z, r = p.w - Marge;
                if (Mathf.Abs(p.y - point.y) <= Hauteur && dx * dx + dz * dz <= r * r) return true;
            }
            return false;
        }
    }
}
