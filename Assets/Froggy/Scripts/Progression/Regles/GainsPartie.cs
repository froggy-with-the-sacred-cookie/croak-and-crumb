using System;
using System.Collections.Generic;

namespace Froggy.Progression
{
    /// <summary>
    /// Une quête qu'une partie a fait avancer, pour l'écran de fin. Texte : le modèle de la fiche ({n}, {espece}),
    /// que le jeu complète (ContenuProgression) avec l'objectif et le nom affiché de l'espèce.
    /// </summary>
    public sealed class AvanceeQuete
    {
        public string Id, Texte, Espece;
        public int Progres, Objectif, Recompense;
        public bool Finie;
    }

    /// <summary>
    /// Ce qu'une partie a rapporté, calculé par le serveur et montré tel quel sur l'écran de fin (le jeu ne calcule
    /// rien de son côté). Comptee faux : la partie n'a rien rapporté, Refus dit pourquoi.
    /// </summary>
    public sealed class GainsPartie
    {
        public bool Comptee;
        public string Refus;

        /// <summary>La partie est gagnée, et c'est la première victoire du jour de jeu (ReglesGains.Calculer).</summary>
        public bool Victoire, PremiereVictoireDuJour;

        public int XpPartie, XpPlace, XpPremiereVictoire;
        public int CookiesGagnes, CookiesPartie, CookiesVictoire, CookiesPremiereVictoire, CookiesQuetes;
        public int NiveauAvant, NiveauApres;

        /// <summary>L'XP dans le niveau avant la partie : la barre de l'écran de fin part de là.</summary>
        public int XpDansNiveauAvant;

        /// <summary>
        /// Les paliers de niveau, comme ReponseProfil.XpParNiveau : la barre de fin en a besoin, et l'en-tête aussi quand
        /// le jeu n'avait pas encore lu le profil (sinon il affiche « x / 2147483647 XP »).
        /// </summary>
        public int[] XpParNiveau;

        public int XpTotal => XpPartie + XpPlace + XpPremiereVictoire;

        public int CookiesTotal =>
            CookiesGagnes + CookiesPartie + CookiesVictoire + CookiesPremiereVictoire + CookiesQuetes;

        public List<AvanceeQuete> Quetes = new List<AvanceeQuete>();

        /// <summary>Le profil après la partie.</summary>
        public Profil Profil;

        /// <summary>Le certificat du profil après la partie (null si le serveur n'a pas de clé) : PROGRESSION.md, section 13.</summary>
        public CertificatSigne Certificat;
    }

    /// <summary>
    /// La réponse du serveur à une lecture ou à une action sur le profil : le profil, ce qu'il faut pour l'afficher
    /// (paliers, prix, heure de remise, toutes les fiches de quêtes) et l'heure du serveur. Erreur : la raison d'un refus.
    /// </summary>
    public sealed class ReponseProfil
    {
        public Profil Profil;
        public int[] XpParNiveau;
        public int PrixEspece, HeureRemiseUtc;
        /// <summary>Le nombre de quêtes du jour au plus (« 3 au plus » sur l'écran des quêtes).</summary>
        public int QuetesJourMax;
        public FicheQuete[] Fiches;

        /// <summary>Les skins en vente et leur prix ; null quand la boutique est fermée.</summary>
        public FicheSkin[] Skins;

        public DateTime MaintenantUtc;
        public string Erreur;

        /// <summary>
        /// Hors ligne (PROGRESSION.md, section 13). Certificat : le profil signé par le serveur, à garder sur la machine
        /// (null si le serveur n'a pas de clé). Tickets : les tickets hors ligne d'avance, rendus seulement par Profil et
        /// RecupererHorsLigne (null ailleurs : garder ceux qu'on a). Les trois nombres : ce que RecupererHorsLigne a compté.
        /// </summary>
        public CertificatSigne Certificat;
        public string[] Tickets;
        public int XpRecuperee, PartiesRecuperees, PartiesRefusees;
    }
}
