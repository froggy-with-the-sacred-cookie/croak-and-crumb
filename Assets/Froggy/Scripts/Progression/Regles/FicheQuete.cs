namespace Froggy.Progression
{
    /// <summary>
    /// Une quête telle que Remote Config la décrit (Docs/Design/PROGRESSION.md, section 6) : un genre que le code sait
    /// compter, plus ses paramètres. Une quête nouvelle d'un genre connu s'ajoute dans le .rc, sans nouvelle version.
    /// </summary>
    public sealed class FicheQuete
    {
        /// <summary>Identifiant stable, préfixé « bienvenue_ », « jour_ » ou « semaine_ ».</summary>
        public string Id;

        /// <summary>« parties », « victoires », « podiums », « cookies » ou « sacres » (ReglesQuetes.Compte).</summary>
        public string Genre;

        /// <summary>Le texte à afficher, avec {n} (l'objectif) et {espece}.</summary>
        public string Texte;

        /// <summary>Filtre de mode (nom de l'énum ModeDeJeu), ou null.</summary>
        public string Mode;

        /// <summary>Filtre d'espèce : null, un nom de l'énum Espece, ou « * » (une espèce possédée, tirée au sort).</summary>
        public string Espece;

        public int Objectif;

        /// <summary>En cookies (la monnaie).</summary>
        public int Recompense;
    }
}
