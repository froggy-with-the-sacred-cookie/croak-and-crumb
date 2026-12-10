using System.Collections.Generic;

namespace Froggy.Regles
{
    /// <summary>Où en est une partie.</summary>
    public enum Phase
    {
        /// <summary>Pas encore lancée.</summary>
        Attente,
        /// <summary>Compte à rebours de départ : personne ne bouge.</summary>
        Decompte,
        EnJeu,
        /// <summary>Égalité à la fin du temps : on continue jusqu'à ce qu'un seul joueur soit en tête.</summary>
        Prolongation,
        Finie,
    }

    /// <summary>
    /// Le déroulement d'une partie (P3-03), sans réseau ni scène : compte à rebours, temps de jeu, fin, gagnant.
    /// Le gagnant est celui qui porte le cookie sacré, sinon celui qui porte le plus de cookies (règle V1 de Notion). Avec
    /// une « valeur du cookie sacré » (proposition d'équilibrage, Docs/Equilibrage), il compte pour autant de cookies à
    /// la place. À égalité, prolongation : tout le monde continue et la partie s'arrête dès qu'un seul joueur est en tête.
    /// Du C# pur, comme ReglesCookies : l'hôte le fera tourner tel quel (P2-04).
    /// </summary>
    public class ReglesPartie
    {
        /// <summary>Pas de joueur : personne ne porte le cookie sacré, ou pas de gagnant.</summary>
        public const int Personne = int.MinValue;

        private readonly float decompte, duree;

        /// <summary>
        /// « valeurSacre » : 0, le porteur du cookie sacré gagne d'office (Notion, V1) ; sinon, le cookie sacré compte
        /// pour autant de cookies. « equipes » : vide, chacun pour soi ; en 2v2, c'est l'équipe qui gagne (voir EnTete).
        /// </summary>
        public ReglesPartie(float decompte, float duree, int valeurSacre = 0, ReglesEquipes equipes = null)
        {
            this.decompte = decompte < 0f ? 0f : decompte;
            this.duree = duree < 0f ? 0f : duree;
            ValeurSacre = valeurSacre < 0 ? 0 : valeurSacre;
            Equipes = equipes ?? ReglesEquipes.ChacunPourSoi;
        }

        /// <summary>Ce que vaut le cookie sacré à la fin : 0, il fait gagner d'office ; sinon, autant de cookies.</summary>
        public int ValeurSacre { get; }

        /// <summary>Les équipes de la partie (ChacunPourSoi hors 2v2). Jamais vide.</summary>
        public ReglesEquipes Equipes { get; }

        public Phase Phase { get; private set; } = Phase.Attente;

        /// <summary>La durée d'une partie, hors compte à rebours et prolongation, en s (la barre de temps du HUD).</summary>
        public float Duree => duree;

        /// <summary>Le temps qui reste dans la phase en cours, en s (compte à rebours ou partie). 0 en prolongation.</summary>
        public float Reste { get; private set; }

        /// <summary>Le temps passé en prolongation, en s.</summary>
        public float Prolonge { get; private set; }

        /// <summary>Le gagnant, une fois la partie finie. Personne si elle s'est finie sans joueur.</summary>
        public int Gagnant { get; private set; } = Personne;

        /// <summary>Lance la partie : le compte à rebours part. Sans effet si elle est déjà lancée.</summary>
        public void Lancer()
        {
            if (Phase != Phase.Attente) return;
            Phase = Phase.Decompte;
            Reste = decompte;
        }

        /// <summary>
        /// En réseau, chez un joueur qui n'est pas l'hôte (P2-04) : prend l'état décidé par l'hôte, pour l'afficher.
        /// </summary>
        public void Imposer(Phase phase, float reste, float prolonge, int gagnant)
        {
            Phase = phase;
            Reste = reste;
            Prolonge = prolonge;
            Gagnant = gagnant;
        }

        /// <summary>
        /// Un pas de la partie. « scores » donne le nombre de cookies de chaque joueur, « porteurCookieSacre » celui qui
        /// porte le cookie sacré (Personne s'il est au sol ou n'existe pas).
        /// </summary>
        public void Pas(float dt, IReadOnlyList<(int joueur, int cookies)> scores, int porteurCookieSacre = Personne)
        {
            switch (Phase)
            {
                case Phase.Decompte:
                    Reste -= dt;
                    if (Reste > 0f) return;
                    Phase = Phase.EnJeu;
                    Reste += duree;   // le dépassement du compte à rebours n'est pas perdu
                    return;

                case Phase.EnJeu:
                    Reste -= dt;
                    if (Reste > 0f) return;
                    Reste = 0f;
                    Trancher(scores, porteurCookieSacre);
                    return;

                case Phase.Prolongation:
                    Prolonge += dt;
                    Trancher(scores, porteurCookieSacre);
                    return;
            }
        }

        /// <summary>Le temps est écoulé : un gagnant et c'est fini, ou une égalité et on prolonge.</summary>
        private void Trancher(IReadOnlyList<(int joueur, int cookies)> scores, int porteurCookieSacre)
        {
            int gagnant = EnTete(scores, porteurCookieSacre, ValeurSacre, Equipes, out bool egalite);
            if (egalite) { Phase = Phase.Prolongation; return; }
            Gagnant = gagnant;
            Phase = Phase.Finie;
        }

        /// <summary>
        /// Qui est en tête : le porteur du cookie sacré s'il est de la partie, sinon celui qui porte le plus de cookies.
        /// « egalite » est vrai si plusieurs joueurs partagent la tête. Sans joueur : Personne, sans égalité.
        /// </summary>
        public static int EnTete(IReadOnlyList<(int joueur, int cookies)> scores, int porteurCookieSacre, out bool egalite) =>
            EnTete(scores, porteurCookieSacre, 0, out egalite);

        /// <summary>
        /// Qui est en tête, selon ce que vaut le cookie sacré : 0, son porteur gagne d'office (comme ci-dessus) ; sinon,
        /// ses cookies plus cette valeur (Points).
        /// </summary>
        public static int EnTete(IReadOnlyList<(int joueur, int cookies)> scores, int porteurCookieSacre, int valeurSacre, out bool egalite)
        {
            egalite = false;
            int meneur = Personne, meilleur = int.MinValue;
            foreach (var (joueur, cookies) in scores)
            {
                bool sacre = joueur == porteurCookieSacre && porteurCookieSacre != Personne;
                if (sacre && valeurSacre <= 0) { egalite = false; return joueur; }
                int points = Points(cookies, sacre, valeurSacre);
                if (points > meilleur) { meilleur = points; meneur = joueur; egalite = false; }
                else if (points == meilleur) egalite = true;
            }
            return meneur;
        }

        /// <summary>
        /// Qui est en tête, équipes comprises. Chacun pour soi : comme ci-dessus. En équipes : le porteur du cookie sacré
        /// fait gagner son équipe d'office (valeur 0) ; sinon l'équipe qui a le plus de points (PointsEquipe) gagne, et
        /// « egalite » se juge entre équipes. On rend un joueur de l'équipe en tête : le porteur du cookie sacré s'il en
        /// est, sinon celui qui a le plus de cookies, à égalité le plus petit numéro. Un joueur sans équipe compte seul.
        /// Ceux qui lisent le gagnant jugent la victoire par ReglesEquipes.Allies(local, gagnant).
        /// </summary>
        public static int EnTete(IReadOnlyList<(int joueur, int cookies)> scores, int porteurCookieSacre, int valeurSacre,
            ReglesEquipes equipes, out bool egalite)
        {
            if (equipes == null || !equipes.ParEquipes) return EnTete(scores, porteurCookieSacre, valeurSacre, out egalite);

            egalite = false;
            bool porteurPresent = false;
            foreach (var (joueur, _) in scores)
                if (joueur == porteurCookieSacre && porteurCookieSacre != Personne) porteurPresent = true;
            if (porteurPresent && valeurSacre <= 0) return porteurCookieSacre;

            // Les points de chaque camp : une équipe, ou un joueur seul s'il n'en a pas.
            var totaux = new Dictionary<(int equipe, int seul), int>();
            foreach (var (joueur, cookies) in scores)
            {
                var camp = Camp(equipes, joueur);
                totaux.TryGetValue(camp, out int t);
                totaux[camp] = t + Points(cookies, joueur == porteurCookieSacre && porteurPresent, valeurSacre);
            }

            (int equipe, int seul) enTete = default;
            int meilleur = int.MinValue;
            foreach (var paire in totaux)
            {
                if (paire.Value > meilleur) { meilleur = paire.Value; enTete = paire.Key; egalite = false; }
                else if (paire.Value == meilleur) egalite = true;
            }
            if (totaux.Count == 0) return Personne;

            // Le joueur qui représente le camp en tête.
            int rendu = Personne, plus = int.MinValue;
            foreach (var (joueur, cookies) in scores)
            {
                if (Camp(equipes, joueur) != enTete) continue;
                if (porteurPresent && joueur == porteurCookieSacre) return joueur;
                if (cookies > plus || (cookies == plus && joueur < rendu)) { plus = cookies; rendu = joueur; }
            }
            return rendu;
        }

        /// <summary>Les points d'une équipe à la fin : la somme des Points de ses joueurs.</summary>
        public static int PointsEquipe(IReadOnlyList<(int joueur, int cookies)> scores, int porteurCookieSacre, int valeurSacre,
            ReglesEquipes equipes, int equipe)
        {
            int total = 0;
            if (equipes == null) return total;
            foreach (var (joueur, cookies) in scores)
                if (equipes.Equipe(joueur) == equipe)
                    total += Points(cookies, joueur == porteurCookieSacre && porteurCookieSacre != Personne, valeurSacre);
            return total;
        }

        private static (int equipe, int seul) Camp(ReglesEquipes equipes, int joueur)
        {
            int e = equipes.Equipe(joueur);
            return e != ReglesEquipes.Aucune ? (e, Personne) : (ReglesEquipes.Aucune, joueur);
        }

        /// <summary>
        /// Les points d'un joueur à la fin : ses cookies, plus la valeur du cookie sacré s'il le porte et qu'il en a une
        /// (avec la règle V1, le cookie sacré ne compte pas en points : il fait gagner).
        /// </summary>
        public static int Points(int cookies, bool porteSacre, int valeurSacre) =>
            cookies + (porteSacre && valeurSacre > 0 ? valeurSacre : 0);
    }
}
