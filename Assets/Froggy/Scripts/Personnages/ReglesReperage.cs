using UnityEngine;

namespace Froggy.Personnages
{
    /// <summary>
    /// Les chiffres et les choix du repérage des autres joueurs (11 décembre 2026, choix de Florent : on avait du mal à
    /// voir les rivales), sans scène : qui reçoit un contour de couleur et une silhouette, jusqu'où les étiquettes se
    /// montrent, et la largeur du contour. Les chiffres sont des propositions, à juger en jeu.
    /// </summary>
    public static class ReglesReperage
    {
        /// <summary>
        /// Largeur du contour de couleur, en part de la hauteur d'écran (≈ 4,5 pixels en 1080p ; 2,8 au premier essai,
        /// jugé « pas hyper visible » par Florent le 11/12/2026).
        /// </summary>
        public const float LargeurContour = 0.0042f;

        /// <summary>Le trait d'encre qui cerne le contour de couleur, au-delà de lui (≈ 1,3 pixel en 1080p), comme les jetons du HUD.</summary>
        public const float LargeurEncre = 0.0012f;

        /// <summary>Le contour ne s'élargit pas au-delà (en mètres), même très loin.</summary>
        public const float LargeurMax = 0.3f;

        /// <summary>
        /// La silhouette ne paraît que si quelque chose se tient au moins à cette distance devant la Froggy (en mètres) :
        /// en dessous, c'est elle-même (un bras devant le corps).
        /// </summary>
        public const float EcartSilhouette = 0.35f;

        /// <summary>Opacité de la silhouette (ses hachures claires valent un peu plus de la moitié).</summary>
        public const float OpaciteSilhouette = 0.75f;

        /// <summary>Distance des étiquettes au-dessus des têtes : la nouvelle (l'arène du jardin fait 76 × 56 m) et l'ancienne.</summary>
        public const float DistanceEtiquettes = 90f, DistanceEtiquettesAvant = 30f;

        /// <summary>
        /// Vrai si cette Froggy reçoit le contour de couleur et la silhouette : pas celle de ce joueur (il sait où il est),
        /// jamais une camouflée, ni pendant que son camouflage s'efface (opacité sous 1) : le marquage la trahirait.
        /// </summary>
        public static bool Marquer(bool locale, bool camouflee, float opacite) =>
            !locale && !camouflee && opacite >= 0.99f;

        /// <summary>
        /// Vrai si l'étiquette ou la flèche d'une Froggy se montre au HUD : pas sur une rivale camouflée (une alliée
        /// camouflée reste à moitié visible, son étiquette aussi).
        /// </summary>
        public static bool Etiqueter(bool camouflee, bool alliee) => !camouflee || alliee;

        /// <summary>
        /// De combien (en mètres) le contour sort autour de la coque, à cette profondeur : une largeur constante à l'écran.
        /// « focale » est P[1][1] de la projection (1 / tan(champ / 2)). Le même calcul que le shader Froggy/ContourJoueur.
        /// </summary>
        public static float Pousse(float profondeur, float focale, float largeur = LargeurContour) =>
            Mathf.Min(LargeurMax, largeur * 2f * Mathf.Max(0f, profondeur) / Mathf.Max(1e-4f, focale));

        /// <summary>Distance maximale des étiquettes au-dessus des têtes.</summary>
        public static float Portee(bool avant) => avant ? DistanceEtiquettesAvant : DistanceEtiquettes;

        /// <summary>Taille d'une étiquette : pleine jusqu'à 15 m, puis elle rétrécit jusqu'aux deux tiers à 60 m.</summary>
        public static float Echelle(float distance) => Mathf.Lerp(1f, 0.67f, Mathf.InverseLerp(15f, 60f, distance));
    }
}
