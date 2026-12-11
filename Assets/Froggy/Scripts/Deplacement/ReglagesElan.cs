using UnityEngine;

namespace Froggy.Deplacement
{
    /// <summary>
    /// Réglages de l'élan (ReglesElan, PartieElan ; 11 décembre 2026, choix de Florent). Chiffres mesurés au simulateur
    /// d'équilibrage (série « course », Docs/Equilibrage/EQUILIBRAGE.md), tous PROVISOIRES : le ressenti se juge en jeu.
    /// Chargés de Resources/ReglagesElan (Postes/1_MouvementCamera/Resources).
    /// </summary>
    [CreateAssetMenu(menuName = "Froggy/Réglages de l'élan", fileName = "ReglagesElan")]
    public class ReglagesElan : ScriptableObject
    {
        [Tooltip("L'élan joue. Décoché : comme avant (la bascule de l'éditeur est Froggy ▸ Course ▸ Course d'avant).")]
        public bool actif = true;

        [Tooltip("Course en plus à élan plein (0,15 : +15 %). Au sol seulement. PROVISOIRE (mesuré au simulateur).")]
        [Range(0f, 0.5f)] public float bonus = 0.15f;

        [Tooltip("Secondes de course sans s'arrêter pour prendre tout l'élan. PROVISOIRE.")]
        [Min(0.1f)] public float montee = 2f;

        [Tooltip("En dessous de cette part de sa course (arrêt, demi-tour, recul, obstacle), Froggy perd son élan. PROVISOIRE.")]
        [Range(0.1f, 1f)] public float seuil = 0.8f;

        [Tooltip("Secondes pour perdre tout l'élan sous le seuil ou dans l'eau. Touchée, elle le perd d'un coup. PROVISOIRE.")]
        [Min(0.05f)] public float chute = 0.2f;

        [Tooltip("Deux traits de vitesse aux épaules, d'autant plus nets que l'élan est grand. PROVISOIRE (en attendant un " +
                 "vrai effet et un son).")]
        public bool visuel = true;
    }
}
