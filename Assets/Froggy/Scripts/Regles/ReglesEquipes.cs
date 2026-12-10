using System.Collections.Generic;
using UnityEngine;

namespace Froggy.Regles
{
    /// <summary>
    /// Qui est allié de qui (Docs/Design/MODES-MATCHMAKING.md, étape 1). En chacun pour soi, on n'est allié que de soi ;
    /// en 2v2, deux équipes (1 et 2). Les joueurs sont désignés par leur numéro de partie (PorteurCookies.Joueur), le
    /// même sur toutes les machines. Du C# pur : l'hôte, le simulateur et les tests s'en servent tels quels.
    ///
    /// <see cref="Actuelles"/> sont les équipes de la partie en cours : la torgnole, le gel, le croassement, le dash, les
    /// bots, le HUD et la musique les consultent avant de toucher un joueur ou de dire qui a gagné.
    /// </summary>
    public sealed class ReglesEquipes
    {
        /// <summary>Pas d'équipe : chacun pour soi, ou un joueur inconnu (numéro 0 d'un mannequin d'essai).</summary>
        public const int Aucune = 0;

        private readonly Dictionary<int, int> equipeDe = new Dictionary<int, int>();
        private readonly List<(int joueur, int equipe)> paires = new List<(int joueur, int equipe)>();

        /// <summary>Personne n'est l'allié de personne.</summary>
        public static ReglesEquipes ChacunPourSoi { get; } = new ReglesEquipes(new (int, int)[0]);

        private static ReglesEquipes actuelles = ChacunPourSoi;

        /// <summary>Les équipes de la partie en cours ; jamais null (null remet chacun pour soi).</summary>
        public static ReglesEquipes Actuelles
        {
            get => actuelles;
            set => actuelles = value ?? ChacunPourSoi;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reinitialiser() => actuelles = ChacunPourSoi;

        /// <summary>Des équipes données joueur par joueur (l'hôte en ligne, ou une copie reçue de lui).</summary>
        public ReglesEquipes(IEnumerable<(int joueur, int equipe)> donnees)
        {
            foreach (var (joueur, equipe) in donnees)
                if (equipe != Aucune) equipeDe[joueur] = equipe;
            foreach (var kv in equipeDe) paires.Add((kv.Key, kv.Value));
            paires.Sort((a, b) => a.joueur.CompareTo(b.joueur));
        }

        /// <summary>
        /// Les équipes d'un mode hors ligne, par numéro : en 2v2, les joueurs 1 et 2 contre les joueurs 3 et 4. Hors
        /// ligne, les numéros suivent la position de départ (PartieCookies.Demarrer) : deux coéquipiers partent du même
        /// côté. Les autres modes : chacun pour soi.
        /// </summary>
        public static ReglesEquipes Former(ModeDeJeu mode) =>
            Modes.ParEquipes(mode) ? new ReglesEquipes(new[] { (1, 1), (2, 1), (3, 2), (4, 2) }) : ChacunPourSoi;

        /// <summary>Vrai en 2v2, faux en chacun pour soi.</summary>
        public bool ParEquipes => equipeDe.Count > 0;

        /// <summary>L'équipe de ce joueur, ou Aucune (chacun pour soi, ou joueur inconnu).</summary>
        public int Equipe(int joueur) => equipeDe.TryGetValue(joueur, out int e) ? e : Aucune;

        /// <summary>Soi-même, ou un joueur de la même équipe. Un joueur sans équipe n'est l'allié que de lui-même.</summary>
        public bool Allies(int a, int b)
        {
            if (a == b) return true;
            int equipe = Equipe(a);
            return equipe != Aucune && equipe == Equipe(b);
        }

        /// <summary>Les joueurs et leur équipe, triés par joueur : ce que l'hôte envoie aux autres.</summary>
        public IReadOnlyList<(int joueur, int equipe)> Paires => paires;

        /// <summary>Les mêmes joueurs dans les mêmes équipes (pour ne pas tout refaire à chaque copie reçue).</summary>
        public bool MemesQue(ReglesEquipes autre)
        {
            if (autre == null || autre.paires.Count != paires.Count) return false;
            for (int i = 0; i < paires.Count; i++)
                if (paires[i] != autre.paires[i]) return false;
            return true;
        }
    }
}
