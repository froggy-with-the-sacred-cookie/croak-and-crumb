using UnityEngine;

namespace Froggy.Meteo
{
    /// <summary>Ce qu'un événement montre : choisi dans sa fiche (DefinitionEvenement).</summary>
    public enum RenduMeteo { Aucun, Pluie, Neige }

    /// <summary>
    /// Ce qu'on voit de la météo, de 0 à 1, en C# pur (12 décembre 2026). Cosmétique et local : ça suit la phase décidée par
    /// la partie (l'hôte en ligne), ça ne décide de rien.
    /// - À l'annonce, le ciel se couvre et les premières gouttes tombent : on voit venir le changement de vitesse.
    /// - Au début, ça tombe franchement ; le sol se mouille vite et sèche lentement ; la neige se pose puis fond.
    /// - Tout est revenu au calme avant l'événement suivant (30 s de calme au moins dans le jardin).
    /// </summary>
    public struct ReglesAmbiance
    {
        public const float CouvertAnnonce = 0.65f;     // le ciel pendant l'annonce
        public const float GouttesAnnonce = 0.12f;     // les premières gouttes
        public const float MonteeCouvert = 3f, DescenteCouvert = 5f;       // s de 0 à 1, et de 1 à 0
        public const float MonteeChute = 1.5f, DescenteChute = 2.5f;
        public const float Mouiller = 4f, Secher = 14f;
        public const float Enneiger = 9f, Fondre = 9f;
        public const float Givrer = 3.5f, Degivrer = 1.2f;   // une plaque est entière avant de glisser, et part dès qu'elle ne glisse plus

        public float Couvert { get; private set; }
        public float Pluie { get; private set; }
        public float Neige { get; private set; }
        public float Mouille { get; private set; }
        public float NeigeAuSol { get; private set; }

        /// <summary>Le givre des plaques de verglas : il dit où l'on va glisser.</summary>
        public float Givre { get; private set; }

        /// <summary>Plus rien à montrer : le jardin d'avant.</summary>
        public bool Calme => Couvert <= 0f && Pluie <= 0f && Neige <= 0f && Mouille <= 0f && NeigeAuSol <= 0f && Givre <= 0f;

        public void Pas(PhaseMeteo phase, RenduMeteo rendu, float dt, bool verglas = false)
        {
            bool montre = rendu != RenduMeteo.Aucun && phase != PhaseMeteo.Calme;
            bool actif = phase == PhaseMeteo.Actif;
            float chute = montre ? (actif ? 1f : GouttesAnnonce) : 0f;
            Couvert = Vers(Couvert, montre ? (actif ? 1f : CouvertAnnonce) : 0f, MonteeCouvert, DescenteCouvert, dt);
            Pluie = Vers(Pluie, rendu == RenduMeteo.Pluie ? chute : 0f, MonteeChute, DescenteChute, dt);
            Neige = Vers(Neige, rendu == RenduMeteo.Neige ? chute : 0f, MonteeChute, DescenteChute, dt);
            // le sol suit ce qui tombe vraiment, pas la phase
            Mouille = Vers(Mouille, Pluie > 0.3f ? 1f : Pluie * 0.5f, Mouiller, Secher, dt);
            NeigeAuSol = Vers(NeigeAuSol, Neige > 0.3f ? 1f : 0f, Enneiger, Fondre, dt);
            Givre = Vers(Givre, verglas && phase != PhaseMeteo.Calme ? 1f : 0f, Givrer, Degivrer, dt);
        }

        private static float Vers(float valeur, float cible, float montee, float descente, float dt) =>
            Mathf.MoveTowards(valeur, cible, dt / (cible > valeur ? montee : descente));
    }
}
