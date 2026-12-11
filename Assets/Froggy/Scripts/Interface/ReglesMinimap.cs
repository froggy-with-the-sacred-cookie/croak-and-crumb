using UnityEngine;

namespace Froggy.Interface
{
    /// <summary>
    /// La minimap du HUD (11 décembre 2026, décision de l'équipe : elle remplace les flèches au bord de l'écran), en C#
    /// pur : où se pose une chose du monde sur la carte, et sa taille. La carte est tournée vers le nord de l'arène (+Z en
    /// haut, +X à droite) : elle ne tourne pas avec la caméra ; une pointe sur le jeton du joueur dit où il regarde.
    /// </summary>
    public static class ReglesMinimap
    {
        /// <summary>Largeur de la minimap, en pixels pour un écran de 1080 de haut (la hauteur suit les proportions de l'arène).</summary>
        public const float Largeur = 280f;

        /// <summary>
        /// Combien de secondes la minimap attend le sol de l'arène avant de se rabattre sur les repères (11/12/2026 : prise
        /// trop tôt, avant le jardin chargé en différé, elle restait vide et ses jetons collés aux bords).
        /// </summary>
        public const float AttenteSol = 6f;

        /// <summary>Vrai si, sans sol trouvé depuis ce temps (secondes), la minimap se contente des repères.</summary>
        public static bool SeRabattre(float attendu) => attendu >= AttenteSol;

        /// <summary>La hauteur ne dépasse pas ça, pour une arène plus haute que large.</summary>
        public const float HauteurMax = 280f;

        /// <summary>
        /// Une position du monde sur la carte, de 0 à 1 (x vers la droite, y vers le haut), bornée au bord : une chose
        /// hors de l'emprise (une Froggy qui tombe) reste au bord, dans sa direction.
        /// </summary>
        public static Vector2 VersCarte(Vector3 monde, Rect emprise)
        {
            float u = emprise.width > 0f ? (monde.x - emprise.xMin) / emprise.width : .5f;
            float v = emprise.height > 0f ? (monde.z - emprise.yMin) / emprise.height : .5f;
            return new Vector2(Mathf.Clamp01(u), Mathf.Clamp01(v));
        }

        /// <summary>La taille de la carte à l'écran pour une emprise (x, z en mètres) : la largeur fixe, la hauteur aux proportions.</summary>
        public static Vector2 Taille(Rect emprise)
        {
            if (emprise.width <= 0f || emprise.height <= 0f) return new Vector2(Largeur, Largeur);
            float h = Largeur * emprise.height / emprise.width;
            if (h <= HauteurMax) return new Vector2(Largeur, h);
            return new Vector2(HauteurMax * emprise.width / emprise.height, HauteurMax);
        }

        /// <summary>L'angle de la pointe du regard sur la carte (degrés, 0 = vers la droite, 90 = vers le haut) pour un cap de caméra.</summary>
        public static float AngleRegard(float capDegres) => 90f - capDegres;
    }
}
