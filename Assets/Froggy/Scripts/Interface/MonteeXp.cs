using System;
using System.Collections.Generic;
using Froggy.Progression;

namespace Froggy.Interface
{
    /// <summary>Ce que la barre d'XP de l'écran de fin annonce au son : elle part, elle passe un niveau, elle s'arrête.</summary>
    public enum EvenementXp
    {
        Debut,
        Niveau,
        Fin,
    }

    /// <summary>Un morceau de la montée : un niveau, de De à A XP, sur un palier de Palier XP.</summary>
    public readonly struct EtapeXp
    {
        public readonly int Niveau, De, A, Palier;

        public EtapeXp(int niveau, int de, int a, int palier)
        {
            Niveau = niveau;
            De = de;
            A = a;
            Palier = palier;
        }
    }

    /// <summary>
    /// La montée de la barre d'XP sur l'écran de fin (PROGRESSION.md, section 5) : de l'XP d'avant la partie à celle
    /// d'après, niveau par niveau (la barre se vide et repart à chaque niveau gagné). Elle attend que le panneau soit
    /// là, monte vite puis ralentit, et dure plus longtemps quand elle passe des niveaux, sans dépasser DureeMax. Le
    /// temps lui est donné (Aller) : C# pur, testé seul. Rien ici ne décide de l'XP : tout vient du serveur.
    /// </summary>
    public sealed class MonteeXp
    {
        /// <summary>Le temps, en s, entre l'arrivée des gains et le départ de la barre (PROPOSITION).</summary>
        public const float Attente = .4f;
        /// <summary>La durée de la montée sans niveau gagné, et ce qu'ajoute chaque niveau, en s (PROPOSITIONS).</summary>
        public const float DureeBase = .9f, ParNiveau = .5f;
        public const float DureeMax = 3f;

        private readonly List<EtapeXp> etapes;
        private readonly int total;
        private int etape;
        private bool parti, finie;

        public IReadOnlyList<EtapeXp> LesEtapes => etapes;
        /// <summary>La durée de la montée, attente non comprise, en s.</summary>
        public float Duree { get; }
        public int Niveau => etapes[etape].Niveau;
        public int Palier => etapes[etape].Palier;
        public int Xp { get; private set; }
        public float Remplissage => Palier > 0 ? Math.Min(1f, Math.Max(0f, Xp / (float)Palier)) : 0f;
        public bool Finie => finie;
        /// <summary>Partie et pas encore arrêtée : sa boucle sonore joue.</summary>
        public bool EnCours => parti && !finie;

        public MonteeXp(int niveauAvant, int xpAvant, int niveauApres, int xpApres, int[] paliers)
        {
            etapes = Etapes(niveauAvant, xpAvant, niveauApres, xpApres, paliers);
            if (etapes.Count == 0) etapes.Add(new EtapeXp(niveauApres, xpApres, xpApres, 1));
            foreach (var e in etapes) total += Math.Max(0, e.A - e.De);
            Duree = Math.Min(DureeMax, DureeBase + ParNiveau * (etapes.Count - 1));
            Xp = etapes[0].De;
        }

        /// <summary>La montée d'une partie comptée, si le serveur a envoyé les paliers ; null sinon (pas de barre).</summary>
        public static MonteeXp Depuis(GainsPartie g)
        {
            if (g == null || !g.Comptee || g.Profil == null || g.XpParNiveau == null || g.XpParNiveau.Length == 0) return null;
            return new MonteeXp(g.NiveauAvant, g.XpDansNiveauAvant, g.NiveauApres, g.Profil.XpDansNiveau, g.XpParNiveau);
        }

        /// <summary>Une étape par niveau traversé ; aucune sans paliers.</summary>
        public static List<EtapeXp> Etapes(int niveauAvant, int xpAvant, int niveauApres, int xpApres, int[] paliers)
        {
            var etapes = new List<EtapeXp>();
            if (paliers == null || paliers.Length == 0) return etapes;
            niveauAvant = Math.Max(1, niveauAvant);
            if (niveauApres < niveauAvant)
            {
                etapes.Add(new EtapeXp(niveauApres, xpApres, xpApres, ReglesNiveaux.Palier(niveauApres, paliers)));
                return etapes;
            }
            for (int n = niveauAvant; n <= niveauApres; n++)
            {
                int palier = ReglesNiveaux.Palier(n, paliers);
                int de = n == niveauAvant ? xpAvant : 0;
                int a = n == niveauApres ? xpApres : palier;
                etapes.Add(new EtapeXp(n, de, Math.Max(de, a), palier));
            }
            return etapes;
        }

        /// <summary>
        /// Place la barre au temps t (en s depuis l'arrivée des gains, attente comprise) et ajoute à evenements ce qui
        /// s'est passé depuis l'appel d'avant : le départ, chaque niveau franchi, l'arrêt.
        /// </summary>
        public void Aller(float t, List<EvenementXp> evenements)
        {
            if (finie) return;
            float p = Duree > 0f ? (t - Attente) / Duree : 1f;
            if (p < 0f) return;
            if (!parti)
            {
                parti = true;
                if (total > 0) evenements?.Add(EvenementXp.Debut);
            }
            p = Math.Min(1f, p);
            float lisse = 1f - (1f - p) * (1f - p) * (1f - p);   // vite au départ, puis ralentit
            double cible = total * (double)lisse;

            int k = 0;
            double avant = 0d;
            while (k < etapes.Count - 1 && cible >= avant + (etapes[k].A - etapes[k].De))
            {
                avant += etapes[k].A - etapes[k].De;
                k++;
            }
            for (int i = etape; i < k; i++) evenements?.Add(EvenementXp.Niveau);
            etape = Math.Max(etape, k);
            int xp = etapes[etape].De + (int)Math.Round(cible - avant);
            Xp = Math.Min(etapes[etape].A, Math.Max(etapes[etape].De, xp));

            if (p >= 1f)
            {
                Xp = etapes[etapes.Count - 1].A;
                finie = true;
                if (total > 0) evenements?.Add(EvenementXp.Fin);
            }
        }
    }
}
