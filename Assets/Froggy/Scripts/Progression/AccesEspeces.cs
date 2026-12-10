using Froggy.Especes;

namespace Froggy.Progression
{
    /// <summary>
    /// Les espèces que le joueur de cette machine peut choisir (PROGRESSION.md, section 5) : Froggy toujours, les autres
    /// une fois débloquées au serveur (Profil.Especes) ; toutes quand les espèces sont libres (VersionProgression). Hors
    /// ligne, celles du certificat gardé sur la machine (PROGRESSION.md, section 13), sinon Froggy seule. Les bots ne sont pas concernés : ils tirent parmi les quatre (BotsPartie).
    /// </summary>
    public static class AccesEspeces
    {
        /// <summary>Les espèces sont libres : dans l'éditeur (menu), ou pour la session (menu de debug).</summary>
        public static bool Libres => VersionProgression.EspecesLibres || VersionProgression.EspecesLibresSession;

        public static bool Possede(Espece e, Profil p, bool libres) =>
            libres || e == Espece.Froggy || (p?.Especes != null && p.Especes.Contains(e.ToString()));

        /// <summary>Avec le profil reçu du serveur (ProfilJoueur) et les bascules.</summary>
        public static bool Possede(Espece e) => Possede(e, ProfilJoueur.Connu, Libres);
    }
}
