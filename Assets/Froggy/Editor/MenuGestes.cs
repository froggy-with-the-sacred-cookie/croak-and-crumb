using Froggy.Personnages;
using UnityEditor;

namespace Froggy.Outils
{
    /// <summary>
    /// Menu Froggy ▸ Personnages ▸ Défaite déçue : cochée, les perdants s'assoient tête basse à la fin de la partie ;
    /// décochée (par défaut), ils tombent à la renverse, pattes en l'air (VersionGestes, P7-08). Deux propositions à
    /// comparer avant que l'équipe choisisse. Le choix vaut pour cet éditeur et sert dès la prochaine fin de partie.
    /// Menu Froggy ▸ Personnages ▸ Marche (avant) : la marche d'avant, au lieu de toujours courir.
    /// Menu Froggy ▸ Personnages ▸ Course pieds au sol (avant) : l'ancien clip de course (pour comparer).
    /// Menu Froggy ▸ Personnages ▸ Torgnole (avant) : la torgnole d'avant, sans impact (pour comparer).
    /// Menu Froggy ▸ Personnages ▸ Torgnole cartoon ▸ … : chaque élément cartoon de la torgnole, à cocher ou décocher un par
    /// un pour les comparer (VersionCartoon) ; « Étoile d'impact » décochée remet l'anneau.
    /// </summary>
    public static class MenuGestes
    {
        private const string Chemin = "Froggy/Personnages/Défaite déçue";

        [MenuItem(Chemin)]
        private static void Basculer() => VersionGestes.DefaiteDecue = !VersionGestes.DefaiteDecue;

        [MenuItem(Chemin, true)]
        private static bool Cocher()
        {
            Menu.SetChecked(Chemin, VersionGestes.DefaiteDecue);
            return true;
        }

        private const string CheminMarche = "Froggy/Personnages/Marche (avant)";

        // Cochée : Froggy marche de nouveau aux petites vitesses (recul, ralentie), comme avant le 11 décembre 2026 ;
        // décochée (par défaut), elle court dès qu'elle bouge (Florent : « c'est une course donc il doit courir »).
        [MenuItem(CheminMarche)]
        private static void BasculerMarche() => VersionGestes.Marche = !VersionGestes.Marche;

        [MenuItem(CheminMarche, true)]
        private static bool CocherMarche()
        {
            Menu.SetChecked(CheminMarche, VersionGestes.Marche);
            return true;
        }

        private const string CheminCourse = "Froggy/Personnages/Course pieds au sol (avant)";

        // Cochée : l'ancien clip « Course », une marche rapide ; décochée (par défaut) : la vraie foulée (12 décembre 2026,
        // Florent : « j'ai toujours pas ma grenouille qui court »).
        [MenuItem(CheminCourse)]
        private static void BasculerCourse() => VersionGestes.CourseAvant = !VersionGestes.CourseAvant;

        [MenuItem(CheminCourse, true)]
        private static bool CocherCourse()
        {
            Menu.SetChecked(CheminCourse, VersionGestes.CourseAvant);
            return true;
        }

        private const string CheminTorgnole = "Froggy/Personnages/Torgnole (avant)";

        // Cochée : le geste de la main d'avant le 11 décembre 2026, et tout au moment de l'appui (touché, cookie posé au
        // sol, recul, sons). Décochée (par défaut) : la torgnole de tout le corps et son impact au contact de la main.
        [MenuItem(CheminTorgnole)]
        private static void BasculerTorgnole() => VersionGestes.TorgnoleAvant = !VersionGestes.TorgnoleAvant;

        [MenuItem(CheminTorgnole, true)]
        private static bool CocherTorgnole()
        {
            Menu.SetChecked(CheminTorgnole, VersionGestes.TorgnoleAvant);
            return true;
        }

        // ── les éléments cartoon de la torgnole (11 décembre 2026), dès le coup suivant ──

        private const string Cartoon = "Froggy/Personnages/Torgnole cartoon/";
        private const string CheminEtoile = Cartoon + "Étoile d'impact (sinon l'anneau)";
        private const string CheminEtourdi = Cartoon + "Étoiles qui tournent";
        private const string CheminTraits = Cartoon + "Traits de vitesse";
        private const string CheminPoussiere = Cartoon + "Poussière au recul";
        private const string CheminOnomatopee = Cartoon + "Onomatopée (PAF !)";

        [MenuItem(CheminEtoile)] private static void BasculerEtoile() => VersionCartoon.Etoile = !VersionCartoon.Etoile;
        [MenuItem(CheminEtoile, true)] private static bool CocherEtoile() { Menu.SetChecked(CheminEtoile, VersionCartoon.Etoile); return true; }

        [MenuItem(CheminEtourdi)] private static void BasculerEtourdi() => VersionCartoon.Etourdi = !VersionCartoon.Etourdi;
        [MenuItem(CheminEtourdi, true)] private static bool CocherEtourdi() { Menu.SetChecked(CheminEtourdi, VersionCartoon.Etourdi); return true; }

        [MenuItem(CheminTraits)] private static void BasculerTraits() => VersionCartoon.Traits = !VersionCartoon.Traits;
        [MenuItem(CheminTraits, true)] private static bool CocherTraits() { Menu.SetChecked(CheminTraits, VersionCartoon.Traits); return true; }

        [MenuItem(CheminPoussiere)] private static void BasculerPoussiere() => VersionCartoon.Poussiere = !VersionCartoon.Poussiere;
        [MenuItem(CheminPoussiere, true)] private static bool CocherPoussiere() { Menu.SetChecked(CheminPoussiere, VersionCartoon.Poussiere); return true; }

        [MenuItem(CheminOnomatopee)] private static void BasculerOnomatopee() => VersionCartoon.Onomatopee = !VersionCartoon.Onomatopee;
        [MenuItem(CheminOnomatopee, true)] private static bool CocherOnomatopee() { Menu.SetChecked(CheminOnomatopee, VersionCartoon.Onomatopee); return true; }
    }
}
