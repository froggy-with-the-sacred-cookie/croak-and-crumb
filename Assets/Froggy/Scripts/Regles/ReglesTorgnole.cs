using System.Collections.Generic;
using UnityEngine;

namespace Froggy.Regles
{
    /// <summary>
    /// Les règles de la torgnole (P4-10), en C# pur, sans scène ni réseau : c'est ce que l'hôte fera tourner.
    /// Un coup de poing devant soi : il touche le joueur le plus proche dans un cône de « demiAngle » degrés et à moins de
    /// « portee » mètres, puis il faut attendre « recharge » secondes avant le suivant, coup raté compris.
    /// Raté de près (décision de Florent, 11 décembre 2026) : un coup qui ne touche personne alors qu'une rivale était à
    /// moins de « distanceRateDePres » mètres ne recharge que « rechargeRateDePres » secondes. On a tenté sa chance au
    /// contact, on peut retenter vite ; un coup dans le vide loin de tout garde la recharge entière (pas de moulinet).
    /// PROPOSITION : le cône, la portée, la distance « de près » et la recharge courte sont des chiffres de l'IA, à juger en jeu.
    /// </summary>
    public class ReglesTorgnole
    {
        /// <summary>Pas de cible : le coup est parti dans le vide.</summary>
        public const int Personne = 0;

        private readonly float recharge, portee, demiAngle, hauteur, rechargeRate, distanceRate;
        private readonly Dictionary<int, float> restes = new Dictionary<int, float>();
        private readonly Dictionary<int, float> durees = new Dictionary<int, float>();
        private readonly List<int> cles = new List<int>();

        /// <param name="rechargeRateDePres">La recharge après un coup raté de près, en s (au plus « recharge ») ;
        /// négative : la recharge entière, comme avant le 11 décembre 2026.</param>
        /// <param name="distanceRateDePres">À moins de cette distance à plat d'une rivale, un coup raté est « de près » ;
        /// 0 : jamais (comme avant).</param>
        public ReglesTorgnole(float recharge, float portee, float demiAngle, float hauteur,
            float rechargeRateDePres = -1f, float distanceRateDePres = 0f)
        {
            this.recharge = Mathf.Max(0f, recharge);
            this.portee = Mathf.Max(0f, portee);
            this.demiAngle = Mathf.Clamp(demiAngle, 0f, 180f);
            this.hauteur = Mathf.Max(0f, hauteur);
            rechargeRate = rechargeRateDePres < 0f ? this.recharge : Mathf.Min(rechargeRateDePres, this.recharge);
            distanceRate = Mathf.Max(0f, distanceRateDePres);
        }

        /// <summary>La recharge entière après un coup, en s.</summary>
        public float DureeRecharge => recharge;

        /// <summary>La recharge après un coup raté de près, en s.</summary>
        public float DureeRechargeRateDePres => rechargeRate;

        /// <summary>La recharge que le dernier coup de ce joueur a lancée, en s (la jauge du HUD, P6-02) : courte après
        /// un raté de près, entière sinon.</summary>
        public float DureeRechargeDe(int joueur) => durees.TryGetValue(joueur, out float d) ? d : recharge;

        /// <summary>Le temps avant de pouvoir refrapper ; 0 : prête.</summary>
        public float Reste(int joueur) => restes.TryGetValue(joueur, out float r) ? Mathf.Max(0f, r) : 0f;

        public bool Prete(int joueur) => Reste(joueur) <= 0f;

        /// <summary>
        /// La recharge commence sans coup donné ici : en réseau, chez un joueur qui n'est pas l'hôte, le coup vient
        /// d'arriver de l'hôte (#128). Elle finit un peu après celle de l'hôte (le temps du message) : jamais « prête »
        /// alors que l'hôte refuserait encore.
        /// </summary>
        public void Recharger(int joueur) => Recharger(joueur, recharge);

        /// <summary>La recharge commence avec cette durée (en réseau : courte si le coup reçu de l'hôte était raté de près).</summary>
        public void Recharger(int joueur, float duree)
        {
            duree = Mathf.Max(0f, duree);
            restes[joueur] = duree;
            durees[joueur] = duree;
        }

        /// <summary>
        /// La recharge que mérite un coup donné depuis « position » : courte s'il n'a touché personne (« cible » vaut
        /// Personne) alors qu'une rivale était de près, entière sinon.
        /// </summary>
        public float RechargeApres(int joueur, Vector3 position, IList<(int joueur, Vector3 position)> autres, int cible)
            => cible == Personne && RivaleDePres(joueur, position, autres) ? rechargeRate : recharge;

        /// <summary>Une rivale à moins de « distanceRateDePres » à plat, et pas un étage plus haut ou plus bas.</summary>
        public bool RivaleDePres(int joueur, Vector3 position, IList<(int joueur, Vector3 position)> autres)
        {
            if (distanceRate <= 0f) return false;
            foreach (var (autre, ou) in autres)
            {
                if (autre == joueur) continue;
                Vector3 ecart = ou - position;
                if (Mathf.Abs(ecart.y) > hauteur) continue;
                ecart.y = 0f;
                if (ecart.sqrMagnitude <= distanceRate * distanceRate) return true;
            }
            return false;
        }

        /// <summary>Un pas : les recharges avancent.</summary>
        public void Pas(float dt)
        {
            cles.Clear();
            cles.AddRange(restes.Keys);
            foreach (int j in cles) restes[j] = Mathf.Max(0f, restes[j] - dt);
        }

        /// <summary>
        /// Le joueur frappe depuis « position », tourné vers « avant ». Rend false s'il recharge encore (aucun coup) ;
        /// sinon le coup part, la recharge commence (courte après un raté de près), et « cible » est le joueur touché ou
        /// Personne.
        /// </summary>
        public bool Frapper(int joueur, Vector3 position, Vector3 avant, IList<(int joueur, Vector3 position)> autres, out int cible)
        {
            cible = Personne;
            if (!Prete(joueur)) return false;
            cible = Cible(joueur, position, avant, autres);
            Recharger(joueur, RechargeApres(joueur, position, autres, cible));
            return true;
        }

        /// <summary>Qui le coup toucherait, sans le donner : le plus proche dans le cône et à portée, ou Personne.</summary>
        public int Cible(int joueur, Vector3 position, Vector3 avant, IList<(int joueur, Vector3 position)> autres)
        {
            avant.y = 0f;
            int cible = Personne;
            float meilleure = float.MaxValue;
            foreach (var (autre, ou) in autres)
            {
                if (autre == joueur) continue;
                Vector3 ecart = ou - position;
                if (Mathf.Abs(ecart.y) > hauteur) continue;
                ecart.y = 0f;
                float distance = ecart.magnitude;
                if (distance > portee || distance >= meilleure) continue;
                // collé à lui, l'angle ne veut plus rien dire : on le touche
                if (distance > 0.05f && avant.sqrMagnitude > 1e-4f && Vector3.Angle(avant, ecart) > demiAngle) continue;
                meilleure = distance;
                cible = autre;
            }
            return cible;
        }
    }
}
