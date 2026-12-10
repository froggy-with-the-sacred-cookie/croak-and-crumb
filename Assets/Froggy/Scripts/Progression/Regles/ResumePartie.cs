namespace Froggy.Progression
{
    /// <summary>
    /// Ce que le jeu déclare d'une partie finie, pour le joueur de cette machine (design, section 8). Le serveur le
    /// borne (ControleResume) avant de le croire. Mode et espèce : les noms des énums ModeDeJeu et Espece.
    /// </summary>
    public sealed class ResumePartie
    {
        public string Numero, Mode, Espece;
        public int Joueurs, Bots;

        /// <summary>De 1 au nombre de joueurs ; en 2v2 et en 1v1 : 1 pour une victoire, sinon 2.</summary>
        public int Place;

        /// <summary>Le score de fin du joueur (ses cookies, cookie sacré compris), celui du HUD.</summary>
        public int Score;

        /// <summary>Les cookies sacrés qu'il a attrapés.</summary>
        public int Sacres;

        public bool Victoire;
    }
}
