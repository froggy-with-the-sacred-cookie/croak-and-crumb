using UnityEngine;

namespace Froggy.Regles
{
    /// <summary>
    /// Les modes de jeu (Docs/Design/MODES-MATCHMAKING.md, décidés par Florent le 9 décembre 2026 dans RETENTION.md) :
    /// 1v1 (partie privée seulement), 2v2, 3 joueurs et 4 joueurs en chacun pour soi.
    /// </summary>
    public enum ModeDeJeu
    {
        UnContreUn,
        DeuxContreDeux,
        TroisJoueurs,
        QuatreJoueurs,
    }

    /// <summary>
    /// Ce que chaque mode demande, et le mode choisi pour la prochaine partie (le Solo le pose avant de lancer la partie
    /// complète ; le salon le fera en ligne). Du C# pur : le simulateur d'équilibrage le lit hors de Unity.
    /// </summary>
    public static class Modes
    {
        /// <summary>Tous les modes, dans l'ordre où les écrans les montrent.</summary>
        public static readonly ModeDeJeu[] Tous =
            { ModeDeJeu.UnContreUn, ModeDeJeu.DeuxContreDeux, ModeDeJeu.TroisJoueurs, ModeDeJeu.QuatreJoueurs };

        /// <summary>
        /// Le mode de la partie qui va se jouer, ou null : la scène garde alors ses propres réglages (4 joueurs, chacun
        /// pour soi), comme une scène de test ou un F5 dans l'éditeur.
        /// </summary>
        public static ModeDeJeu? Choisi { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reinitialiser() => Choisi = null;

        /// <summary>Au retour du menu : plus de mode choisi, plus d'équipes (la scène suivante repart de zéro).</summary>
        public static void Oublier()
        {
            Choisi = null;
            ReglesEquipes.Actuelles = null;
        }

        public static int Joueurs(ModeDeJeu mode) => mode switch
        {
            ModeDeJeu.UnContreUn => 2,
            ModeDeJeu.TroisJoueurs => 3,
            _ => 4,
        };

        public static bool ParEquipes(ModeDeJeu mode) => mode == ModeDeJeu.DeuxContreDeux;

        /// <summary>Le 1v1 ne passe jamais par une file : l'arène est faite pour quatre (RETENTION.md).</summary>
        public static bool PriveSeulement(ModeDeJeu mode) => mode == ModeDeJeu.UnContreUn;

        /// <summary>En Solo, toutes les autres places sont des bots.</summary>
        public static int BotsEnSolo(ModeDeJeu mode) => Joueurs(mode) - 1;

        public static string Nom(ModeDeJeu mode) => mode switch
        {
            ModeDeJeu.UnContreUn => "1v1",
            ModeDeJeu.DeuxContreDeux => "2v2",
            ModeDeJeu.TroisJoueurs => "3 joueurs",
            _ => "4 joueurs",
        };

        /// <summary>Ce que le Solo promet, sous le choix du mode. PROPOSITION de l'IA, à reprendre avec l'équipe.</summary>
        public static string DescriptionSolo(ModeDeJeu mode) => mode switch
        {
            ModeDeJeu.UnContreUn => "Toi contre 1 bot",
            ModeDeJeu.DeuxContreDeux => "Toi et 1 bot contre 2 bots",
            ModeDeJeu.TroisJoueurs => "Toi contre 2 bots",
            _ => "Toi contre 3 bots",
        };
    }
}
