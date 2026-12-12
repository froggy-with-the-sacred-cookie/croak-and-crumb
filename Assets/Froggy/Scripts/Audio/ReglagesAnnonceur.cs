using System;
using System.Collections.Generic;
using Froggy.Meteo;
using UnityEngine;

namespace Froggy.Audio
{
    /// <summary>
    /// Les sons de l'annonceur et leur dosage (12 décembre 2026) : le signal de départ et les phrases du commentateur. Dans
    /// Resources : Annonceur les charge seul. Montage des fichiers : Tools/sons/voix_annonceur.py. Les volumes sont
    /// PROVISOIRES, à régler à l'oreille, en jeu.
    /// </summary>
    [CreateAssetMenu(fileName = "ReglagesAnnonceur", menuName = "Froggy/Sons/Annonceur")]
    public class ReglagesAnnonceur : ScriptableObject
    {
        public const string Chemin = "ReglagesAnnonceur";

        [Serializable]
        public class PhraseMeteo
        {
            public DefinitionEvenement evenement;
            public AudioClip clip;
        }

        [Header("Départ (volume : Paramètres ▸ Effets)")]
        [Tooltip("La note de 3, 2 et 1.")]
        public AudioClip note;
        [Tooltip("La note du départ, plus haute et plus longue.")]
        public AudioClip partez;
        [Range(0f, 1f)] public float volumeDepart = 0.8f;

        [Header("Phrases (volume : Paramètres ▸ Voix)")]
        public List<PhraseMeteo> meteo = new List<PhraseMeteo>();
        [Tooltip("La dernière minute et l'arrivée du gobelin : le même instant, une seule phrase.")]
        public AudioClip gobelin;
        public AudioClip prolongation;
        [Range(0f, 1f)] public float volumeVoix = 0.9f;

        [Header("Pendant une phrase")]
        [Tooltip("Ce qui reste de la musique et de la météo (0,35 : environ -9 dB).")]
        [Range(0f, 1f)] public float baisse = 0.35f;
        [Min(0f)] public float dureeBaisse = 0.15f, dureeRetour = 0.6f;

        /// <summary>La phrase d'un événement météo, ou null.</summary>
        public AudioClip Meteo(DefinitionEvenement e)
        {
            var p = meteo.Find(x => x != null && x.evenement == e);
            return p != null && p.clip != null ? p.clip : null;
        }
    }
}
