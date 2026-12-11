using System.Collections.Generic;
using UnityEngine;

namespace Froggy.Personnages
{
    /// <summary>
    /// Les coups qui vont arriver (11 décembre 2026) : la torgnole se décide à l'appui, mais sa main n'atteint la cible
    /// qu'au contact (ReglesImpact). Le cookie lâché du même coup ne quitte la tête qu'à ce moment, et son son ne part
    /// qu'à l'atterrissage : GestesPartie note la cible à « coup donné », puis le vol du cookie et SonsPartie demandent
    /// ici combien de temps il reste avant le contact. Sur chaque machine, à partir de l'arrivée de l'événement.
    /// </summary>
    public static class Impacts
    {
        private static readonly Dictionary<GameObject, float> contacts = new Dictionary<GameObject, float>();
        private static readonly List<GameObject> passes = new List<GameObject>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Oublier() => contacts.Clear();

        /// <summary>« cible » sera touchée dans « dans » secondes (0 : tout de suite, rien à noter).</summary>
        public static void Noter(GameObject cible, float dans) => Noter(cible, dans, Time.time);

        public static void Noter(GameObject cible, float dans, float maintenant)
        {
            passes.Clear();
            foreach (var paire in contacts)
                if (paire.Key == null || paire.Value <= maintenant) passes.Add(paire.Key);
            foreach (var p in passes) contacts.Remove(p);
            if (cible == null || dans <= 0f) return;
            contacts[cible] = maintenant + dans;
        }

        /// <summary>Le temps qui reste avant que la main touche ce joueur, en s (0 s'il n'attend aucun coup).</summary>
        public static float AvantCoup(GameObject joueur) => AvantCoup(joueur, Time.time);

        public static float AvantCoup(GameObject joueur, float maintenant) =>
            joueur != null && contacts.TryGetValue(joueur, out float t) ? Mathf.Max(0f, t - maintenant) : 0f;
    }
}
