using System;
using System.Collections.Generic;
using UnityEngine;

namespace Froggy.Socle
{
    /// <summary>
    /// Les modificateurs de vitesse et de saut d'une Froggy (socle commun, T-01). La météo, un objet ou les cookies
    /// portés posent chacun le leur, sans se connaître ; le contrôleur lit le total. Les modificateurs se multiplient
    /// (choix du 18 novembre 2026) : pluie ×1,3 et cookies ×0,8 donnent ×1,04. Aucune valeur de jeu n'est décidée ici.
    ///
    /// Depuis un autre poste :
    ///   froggy.GetComponent&lt;Modificateurs&gt;().Poser(this, vitesse: 1.3f);   // « this » identifie qui l'a posé
    ///   froggy.GetComponent&lt;Modificateurs&gt;().Retirer(this);
    /// Poser une deuxième fois avec la même source remplace le premier, il ne s'ajoute pas.
    ///
    /// Un modificateur « au sol seulement » (11 décembre 2026, l'élan de PartieElan) ne compte que dans VitesseAuSol :
    /// le contrôleur s'en sert au sol, jamais en l'air ni dans l'eau, pour que les sauts ne s'allongent pas.
    /// L'adhérence (12 décembre 2026, le verglas) : la part de l'accélération au sol qui reste ; sous 1, on glisse.
    /// </summary>
    [DisallowMultipleComponent]
    public class Modificateurs : MonoBehaviour
    {
        private struct Pose { public object source; public float vitesse, saut, adherence; public bool solSeulement; }

        // l'ordre de pose est gardé : le produit se calcule pareil chez tous les joueurs
        [NonSerialized] private readonly List<Pose> poses = new List<Pose>();

        /// <summary>Multiplie la vitesse de course (en l'air et dans l'eau ; au sol, VitesseAuSol). 1 : rien ne change.</summary>
        public float Vitesse { get; private set; } = 1f;

        /// <summary>La vitesse au sol : Vitesse, multipliée par les modificateurs « au sol seulement » (l'élan).</summary>
        public float VitesseAuSol { get; private set; } = 1f;

        /// <summary>Multiplie la hauteur du saut (la vitesse de départ en découle). 1 : rien ne change.</summary>
        public float Saut { get; private set; } = 1f;

        /// <summary>Multiplie l'accélération au sol : départ, virage, arrêt. 1 : rien ne change ; 0,06 : du verglas.</summary>
        public float Adherence { get; private set; } = 1f;

        // qui empêche cette Froggy d'agir (gel éclair…) : ni torgnole, ni objet
        [NonSerialized] private readonly List<object> entraves = new List<object>();

        /// <summary>Vrai tant qu'une source l'empêche d'agir : PartieTorgnoles et PartieObjets refusent alors.</summary>
        public bool Entrave => entraves.Count > 0;

        /// <summary>« source » empêche cette Froggy de frapper et d'utiliser son objet, jusqu'à Desentraver(source).</summary>
        public void Entraver(object source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (!entraves.Contains(source)) entraves.Add(source);
        }

        /// <summary>Lève l'entrave de « source ». Sans effet si elle n'en a pas posé.</summary>
        public void Desentraver(object source) => entraves.Remove(source);

        /// <summary>Combien de modificateurs sont posés.</summary>
        public int Nombre => poses.Count;

        /// <summary>Appelé quand le total change (pour un effet, une icône du HUD…).</summary>
        public event Action Change;

        /// <summary>
        /// Pose le modificateur de « source », ou remplace celui qu'elle avait déjà posé. Un facteur négatif vaut 0.
        /// « solSeulement » : la vitesse ne compte qu'au sol (VitesseAuSol), et le saut ne change pas.
        /// </summary>
        public void Poser(object source, float vitesse = 1f, float saut = 1f, bool solSeulement = false, float adherence = 1f)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            var pose = new Pose
            {
                source = source, vitesse = Mathf.Max(0f, vitesse), saut = solSeulement ? 1f : Mathf.Max(0f, saut),
                solSeulement = solSeulement, adherence = Mathf.Clamp01(adherence),
            };
            int i = Indice(source);
            if (i >= 0) poses[i] = pose;
            else poses.Add(pose);
            Recalculer();
        }

        /// <summary>Retire le modificateur de « source ». Sans effet si elle n'en a pas posé.</summary>
        public void Retirer(object source)
        {
            int i = Indice(source);
            if (i < 0) return;
            poses.RemoveAt(i);
            Recalculer();
        }

        /// <summary>Retire tout (réapparition, fin de partie).</summary>
        public void Vider()
        {
            entraves.Clear();
            if (poses.Count == 0) return;
            poses.Clear();
            Recalculer();
        }

        private int Indice(object source)
        {
            for (int i = 0; i < poses.Count; i++)
                if (ReferenceEquals(poses[i].source, source)) return i;
            return -1;
        }

        private void Recalculer()
        {
            float vitesse = 1f, saut = 1f, sol = 1f, adherence = 1f;
            foreach (var p in poses)
            {
                if (p.solSeulement) sol *= p.vitesse;
                else vitesse *= p.vitesse;
                saut *= p.saut;
                adherence *= p.adherence;
            }
            float auSol = vitesse * sol;
            if (Mathf.Approximately(vitesse, Vitesse) && Mathf.Approximately(saut, Saut) && Mathf.Approximately(auSol, VitesseAuSol)
                && Mathf.Approximately(adherence, Adherence)) return;
            Vitesse = vitesse;
            VitesseAuSol = auSol;
            Saut = saut;
            Adherence = adherence;
            Change?.Invoke();
        }
    }
}
