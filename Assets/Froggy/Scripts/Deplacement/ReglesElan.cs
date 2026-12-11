using System.Collections.Generic;
using UnityEngine;

namespace Froggy.Deplacement
{
    /// <summary>
    /// L'élan (11 décembre 2026, choix de Florent : « un jeu dynamique, comme une course »), en C# pur, sans scène ni
    /// réseau : le jeu (PartieElan) et le simulateur d'équilibrage font tourner le même calcul.
    ///
    /// Une Froggy qui court sans s'arrêter prend de l'élan : sa part d'élan monte de 0 à 1 en « montee » secondes, et sa
    /// course gagne jusqu'à « bonus » (0,15 : +15 %). Elle le perd en « chute » secondes dès qu'elle va moins vite que
    /// « seuil » fois sa course (arrêt, demi-tour, recul, obstacle) ou qu'elle nage ; d'un coup quand on la touche
    /// (Perdre). En l'air, l'élan ne monte ni ne descend : il attend l'atterrissage (et il ne s'applique qu'au sol, les
    /// sauts ne s'allongent pas : Modificateurs.Poser(…, solSeulement: true)).
    ///
    /// Neutre pour les espèces : tout se compte en fraction de la course de chacune, jamais en m/s.
    /// </summary>
    public class ReglesElan
    {
        private readonly float bonus, montee, seuil, chute;
        private readonly Dictionary<int, float> parts = new Dictionary<int, float>();

        public ReglesElan(float bonus, float montee, float seuil, float chute)
        {
            this.bonus = Mathf.Max(0f, bonus);
            this.montee = Mathf.Max(1e-3f, montee);
            this.seuil = Mathf.Clamp01(seuil);
            this.chute = Mathf.Max(1e-3f, chute);
        }

        public float Bonus => bonus;

        /// <summary>La part d'élan, de 0 (aucun) à 1 (élan plein).</summary>
        public float Part(int joueur) => parts.TryGetValue(joueur, out float p) ? p : 0f;

        /// <summary>Le facteur de course que donne l'élan : 1 sans élan, 1 + bonus à élan plein.</summary>
        public float Facteur(int joueur) => 1f + bonus * Part(joueur);

        /// <summary>Vrai à élan plein.</summary>
        public bool Plein(int joueur) => Part(joueur) >= 1f;

        /// <summary>
        /// Un pas pour un joueur. « vitesseRelative » : sa vitesse à plat divisée par sa course sans élan (1 : pleine
        /// course ; plus en dash). Rend la nouvelle part.
        /// </summary>
        public float Pas(int joueur, float dt, float vitesseRelative, bool auSol, bool dansLEau)
        {
            float p = Part(joueur);
            if (dansLEau) p -= dt / chute;
            else if (!auSol) { }   // en l'air : ni gain ni perte
            else if (vitesseRelative >= seuil) p += dt / montee;
            else p -= dt / chute;
            p = Mathf.Clamp01(p);
            if (p <= 0f) parts.Remove(joueur); else parts[joueur] = p;
            return p;
        }

        /// <summary>Touchée (torgnole, bousculade, gel, onde), tombée, réapparue : plus d'élan du tout.</summary>
        public void Perdre(int joueur) => parts.Remove(joueur);

        /// <summary>Une partie qui (re)commence.</summary>
        public void Vider() => parts.Clear();
    }
}
