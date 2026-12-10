using System;
using System.Collections.Generic;

namespace Froggy.Progression
{
    /// <summary>Une quête tenue par le joueur : sa fiche (par l'identifiant), où il en est, et l'espèce tirée.</summary>
    public sealed class QueteEnCours
    {
        public string Id;
        public int Progres;

        /// <summary>L'espèce tirée pour une fiche « * », ou celle de la fiche ; null sinon.</summary>
        public string Espece;
    }

    /// <summary>La partie ouverte au serveur (données Private du joueur) : son numéro et l'heure de son début.</summary>
    public sealed class PartieOuverte
    {
        public string Numero;
        public DateTime DebutUtc;
    }

    /// <summary>
    /// Le profil d'un joueur, gardé chez Unity (Cloud Save, élément Protected « profil ») : le joueur le lit, seul le
    /// module Cloud Code l'écrit. Son JSON suit le schéma du design (section 8), écrit par ProgressionJson.
    /// Le niveau et l'XP dans ce niveau, jamais un total : un palier changé ne fait perdre aucun niveau.
    /// </summary>
    public sealed class Profil
    {
        public const int VersionActuelle = 1;

        public int Version = VersionActuelle;
        public int Niveau = 1;
        public int XpDansNiveau;

        /// <summary>Le solde de la monnaie (monnaie.cookies), à ne pas confondre avec les cookies d'une partie.</summary>
        public int Cookies;

        public int Parties;
        public int Victoires;
        public List<string> Especes = new List<string> { "Froggy" };
        public bool BienvenueDonnee;
        public List<QueteEnCours> Bienvenue = new List<QueteEnCours>();
        public List<QueteEnCours> Jour = new List<QueteEnCours>();
        public QueteEnCours Semaine;

        /// <summary>Jours de jeu (ReglesCalendrier), au format « yyyy-MM-dd ».</summary>
        public string DernierJour, DerniereSemaine, ChangementDuJour, PremiereVictoire;
    }
}
