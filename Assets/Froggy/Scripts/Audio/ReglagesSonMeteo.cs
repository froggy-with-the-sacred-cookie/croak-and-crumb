using System;
using System.Collections.Generic;
using Froggy.Meteo;
using UnityEngine;

namespace Froggy.Audio
{
    /// <summary>
    /// Les sons de la météo et leur dosage (12 décembre 2026) : nappes en boucle, annonce de chaque événement, tonnerre. Dans
    /// Resources : AmbianceSonore les charge seul. Les volumes sont PROVISOIRES, à régler à l'oreille, en jeu.
    /// </summary>
    [CreateAssetMenu(fileName = "ReglagesSonMeteo", menuName = "Froggy/Sons/Météo")]
    public class ReglagesSonMeteo : ScriptableObject
    {
        [Serializable]
        public class AnnonceSonore
        {
            public DefinitionEvenement evenement;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 0.8f;
        }

        [Header("Nappes (boucles)")]
        public AudioClip pluie;
        [Range(0f, 1f)] public float volumePluie = 0.5f;
        [Tooltip("Les gouttes proches : elles portent l'annonce, puis passent derrière la nappe.")]
        public AudioClip gouttes;
        [Range(0f, 1f)] public float volumeGouttes = 0.5f;
        public AudioClip neige;
        [Range(0f, 1f)] public float volumeNeige = 0.45f;

        [Header("En un coup")]
        public List<AnnonceSonore> annonces = new List<AnnonceSonore>();
        public List<AudioClip> tonnerres = new List<AudioClip>();
        [Range(0f, 1f)] public float volumeTonnerre = 0.9f;

        public AnnonceSonore Annonce(DefinitionEvenement e) => annonces.Find(a => a != null && a.evenement == e && a.clip != null);
    }

    /// <summary>Le dosage des nappes, en C# pur : il suit ce qui tombe à l'écran, pas la phase (une seule source).</summary>
    public static class ReglesSonMeteo
    {
        /// <summary>La nappe de pluie : absente à l'annonce, pleine quand il pleut franchement.</summary>
        public static float Pluie(ReglesAmbiance a) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ReglesAmbiance.GouttesAnnonce, 1f, a.Pluie));

        /// <summary>Les gouttes proches : pleines dès l'annonce, puis à moitié sous l'averse.</summary>
        public static float Gouttes(ReglesAmbiance a) =>
            Mathf.Clamp01(a.Pluie / ReglesAmbiance.GouttesAnnonce) * Mathf.Lerp(1f, 0.5f, Pluie(a));

        /// <summary>La nappe de neige : un vent feutré qui reste un peu tant que le sol est blanc.</summary>
        public static float Neige(ReglesAmbiance a) => Mathf.Clamp01(Mathf.Max(a.Neige, a.NeigeAuSol * 0.35f));

        /// <summary>Le tonnerre : plus faible et plus grave quand il est loin.</summary>
        public static float VolumeTonnerre(float eloignement) => Mathf.Lerp(1f, 0.5f, eloignement);
        public static float HauteurTonnerre(float eloignement, float hasard) => Mathf.Lerp(1f, 0.82f, eloignement) + (hasard - 0.5f) * 0.1f;
    }
}
