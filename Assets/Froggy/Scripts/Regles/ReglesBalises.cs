using UnityEngine;

namespace Froggy.Regles
{
    /// <summary>
    /// Les chiffres des balises des cookies (BalisesCookies). Modifiables en jeu sur l'objet « Balises des cookies »
    /// (DontDestroyOnLoad). Toutes les valeurs sont PROVISOIRES (8 décembre 2026), à juger en jeu.
    /// </summary>
    [System.Serializable]
    public sealed class ReglagesBalises
    {
        [Header("Colonne de lumière")]
        [Tooltip("Hauteur de la colonne au-dessus du cookie, en m : elle dépasse les haies et les murets.")]
        [Min(0f)] public float hauteur = 14f;

        [Tooltip("Largeur de la colonne vue de près, en m.")]
        [Min(0f)] public float largeur = .5f;

        [Tooltip("Largeur apparente minimale, en radians (0,018 ≈ 18 pixels en 1080p) : de loin, la colonne s'élargit pour " +
                 "ne pas devenir un fil (à 0,01, elle se perdait sur le ciel).")]
        [Min(0f)] public float largeurAngulaire = .018f;

        [Tooltip("En deçà de cette distance de la caméra, en m, la colonne est au plus discret (le cookie se voit déjà).")]
        [Min(0f)] public float procheDebut = 5f;

        [Tooltip("Au-delà de cette distance, en m, la colonne est pleine.")]
        [Min(0f)] public float procheFin = 12f;

        [Tooltip("Opacité de la colonne tout près du cookie (0 : effacée).")]
        [Range(0f, 1f)] public float opaciteProche = .2f;

        [Tooltip("Couleur de la colonne : celle du cookie, dorée.")]
        public Color couleur = new Color(1f, .74f, .32f);

        [Tooltip("Intensité de la lueur (au-delà de 1, le bloom la fait rayonner). Plus haut, elle blanchit sur le ciel clair.")]
        [Min(0f)] public float intensite = 1.3f;

        [Tooltip("Respiration de la colonne : écart de largeur et d'éclat (0,08 : ± 8 %).")]
        [Range(0f, .3f)] public float respiration = .08f;

        [Tooltip("Cadence de la respiration, en Hz. Chaque cookie part à sa propre phase.")]
        [Min(0f)] public float frequence = .6f;

        [Header("Icône à l'écran")]
        [Tooltip("Au-delà de cette distance, en m, l'icône du cookie commence à paraître à l'écran (à travers le décor).")]
        [Min(0f)] public float iconeDebut = 16f;

        [Tooltip("Au-delà de cette distance, en m, l'icône est pleine.")]
        [Min(0f)] public float iconeFin = 22f;

        [Tooltip("Taille de l'icône, en pixels d'un écran 1080p (la taille du HUD des Paramètres s'y applique).")]
        [Min(0f)] public float tailleIcone = 34f;

        [Header("Entrée et sortie")]
        [Tooltip("Un cookie qui apparaît : sa balise monte en ce temps, en s.")]
        [Min(0f)] public float apparition = .5f;

        [Tooltip("Un cookie ramassé : sa balise s'efface en ce temps, en s.")]
        [Min(0f)] public float disparition = .35f;
    }

    /// <summary>
    /// Ce que montre la balise d'un cookie selon sa distance à la caméra, en C# pur (sans scène) : opacité et largeur de
    /// la colonne, opacité de l'icône, respiration désynchronisée d'un cookie à l'autre, entrée et sortie amorties.
    /// La balise est un repère de jeu : elle respire mais ne bouge pas et ne change pas de forme (skill rendu-vivant).
    /// </summary>
    public static class ReglesBalises
    {
        /// <summary>Opacité de la colonne : discrète tout près (on voit déjà le cookie), pleine au loin.</summary>
        public static float Opacite(ReglagesBalises r, float distance) =>
            Mathf.Lerp(r.opaciteProche, 1f, Lisse(r.procheDebut, r.procheFin, distance));

        /// <summary>Largeur de la colonne, en m : jamais moins que « largeur », ni qu'un angle de « largeurAngulaire ».</summary>
        public static float Largeur(ReglagesBalises r, float distance) =>
            Mathf.Max(r.largeur, Mathf.Max(0f, distance) * r.largeurAngulaire);

        /// <summary>Opacité de l'icône à l'écran : rien de près, pleine au loin.</summary>
        public static float OpaciteIcone(ReglagesBalises r, float distance) => Lisse(r.iconeDebut, r.iconeFin, distance);

        /// <summary>
        /// La phase de respiration d'un cookie, en radians, tirée de sa position au centimètre (hachage stable : la même
        /// sur toutes les machines et d'une partie à l'autre, jamais GetHashCode).
        /// </summary>
        public static float Phase(Vector3 position)
        {
            unchecked
            {
                int x = Mathf.RoundToInt(position.x * 100f), y = Mathf.RoundToInt(position.y * 100f), z = Mathf.RoundToInt(position.z * 100f);
                uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(z * 83492791);
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                return (h & 0xFFFF) / 65536f * Mathf.PI * 2f;
            }
        }

        /// <summary>Le facteur de respiration au temps t : entre 1 − respiration et 1 + respiration.</summary>
        public static float Souffle(ReglagesBalises r, float t, float phase) =>
            1f + r.respiration * Mathf.Sin(Mathf.PI * 2f * r.frequence * t + phase);

        /// <summary>Entrée (ou sortie, lue à l'envers) amortie : 0 au départ, 1 au bout de « duree », sans à-coup.</summary>
        public static float Amorti(float age, float duree) => duree <= 0f ? 1f : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / duree));

        private static float Lisse(float debut, float fin, float x) =>
            fin <= debut ? (x >= fin ? 1f : 0f) : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((x - debut) / (fin - debut)));
    }
}
