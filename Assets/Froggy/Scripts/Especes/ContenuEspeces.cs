using UnityEngine;

namespace Froggy.Especes
{
    /// <summary>Ce qu'on sait d'une espèce : ses textes pour l'écran de choix et son apparence provisoire.</summary>
    public readonly struct FicheEspece
    {
        public readonly Espece Espece;
        public readonly string Nom;
        /// <summary>Son rôle en un mot (Bagarreuse, Discrète…).</summary>
        public readonly string Role;
        public readonly string Don;
        public readonly string Geste;
        public readonly string Defaut;
        /// <summary>Ce qui la distingue de loin : forme et couleur (skill accessibilite : jamais la couleur seule).</summary>
        public readonly string SeReconnait;
        /// <summary>Taille par rapport à Froggy (1). PROVISOIRE : apparence de remplacement, en attendant son modèle.</summary>
        public readonly float Taille;
        /// <summary>Vrai si la peau, le ventre et les joues de Froggy P sont reteints (apparence de remplacement).</summary>
        public readonly bool Teinte;
        public readonly Color Peau, Ventre, Joues;
        /// <summary>Couleur de l'espèce dans les menus (pastille, bord de carte).</summary>
        public readonly Color Couleur;

        public FicheEspece(Espece espece, string nom, string role, string don, string geste, string defaut,
            string seReconnait, float taille, Color couleur, bool teinte, Color peau, Color ventre, Color joues)
        {
            Espece = espece;
            Nom = nom;
            Role = role;
            Don = don;
            Geste = geste;
            Defaut = defaut;
            SeReconnait = seReconnait;
            Taille = taille;
            Couleur = couleur;
            Teinte = teinte;
            Peau = peau;
            Ventre = ventre;
            Joues = joues;
        }

        /// <summary>Le nom de son portrait dans Resources (Interface/Resources/Especes/).</summary>
        public string Portrait => "Especes/" + Espece;
    }

    /// <summary>
    /// Les espèces jouables, en C# pur : textes de l'écran de choix (repris du design, RETENTION.md section 4) et
    /// apparence provisoire. <b>Les capacités ne sont pas codées</b> : elles attendent la recherche sur les vraies
    /// espèces et la mesure au simulateur (design) ; en attendant, l'espèce ne change que l'apparence.
    /// Apparence provisoire : Froggy P reteinte et mise à la taille de l'espèce, tant que son modèle (Meshy, décembre
    /// 2026, Captures/especes/) n'a pas son squelette. Testé dans EspecesTests.
    /// </summary>
    public static class ContenuEspeces
    {
        /// <summary>Dit sur l'écran de choix tant que les capacités ne sont pas en jeu.</summary>
        public const string CapacitesAVenir = "Capacités pas encore en jeu : pour l'instant, l'espèce ne change que l'apparence.";

        private static readonly FicheEspece[] fiches =
        {
            new FicheEspece(Espece.Froggy, "Froggy", "Polyvalente",
                "Recharge du dash 20 % plus courte", "Bond chargé : maintenir pour sauter plus haut et plus loin",
                "Rien de marquant", "Le vert tendre de Froggy",
                1f, new Color32(201, 246, 149, 255), false, default, default, default),
            new FicheEspece(Espece.Ouaouaron, "Ouaouaron", "Bagarreuse",
                "Torgnole plus longue ; plus lourde, donc moins repoussée", "Croassement de taureau : une onde qui repousse",
                "Saute moins loin", "Grosse et large, gorge jaune",
                1.15f, new Color32(150, 160, 60, 255), true,
                new Color32(120, 133, 56, 255), new Color32(242, 236, 205, 255), new Color32(250, 214, 40, 255)),
            new FicheEspece(Espece.RainetteDuJapon, "Rainette du Japon", "Discrète",
                "Immobile 1,5 s, elle prend la couleur du décor", "Fondu : quelques secondes de camouflage",
                "Lâche un cookie de plus quand on la frappe", "Fine, vert vif, masque brun sur les yeux",
                1f, new Color32(110, 205, 70, 255), true,
                new Color32(112, 204, 66, 255), new Color32(246, 246, 240, 255), new Color32(110, 76, 46, 255)),
            new FicheEspece(Espece.Dendrobate, "Dendrobate", "Défensive",
                "Qui la frappe est empoisonné : ralenti 1,5 s", "Peau toxique : 3 s où un contact fait lâcher un cookie",
                "Petite et plus lente", "Petite et ronde, noire rayée de jaune, pattes bleues",
                0.85f, new Color32(250, 205, 30, 255), true,
                new Color32(28, 30, 38, 255), new Color32(62, 118, 214, 255), new Color32(250, 205, 30, 255)),
        };

        public static int Nombre => fiches.Length;

        /// <summary>Toutes, dans l'ordre de l'écran de choix.</summary>
        public static FicheEspece[] Toutes => (FicheEspece[])fiches.Clone();

        public static bool Existe(Espece espece) => (int)espece < fiches.Length;

        /// <summary>La fiche d'une espèce ; une valeur inconnue (reçue d'une version plus récente) donne Froggy.</summary>
        public static FicheEspece De(Espece espece) => Existe(espece) ? fiches[(int)espece] : fiches[0];

        /// <summary>L'espèce d'à côté sur l'écran de choix (pas = 1 : la suivante, -1 : la précédente), en boucle.</summary>
        public static Espece Voisine(Espece espece, int pas)
        {
            int n = fiches.Length;
            int i = Existe(espece) ? (int)espece : 0;
            return (Espece)(((i + pas) % n + n) % n);
        }

        /// <summary>Une espèce tirée au hasard (les bots, choix de Florent du 9 décembre 2026).</summary>
        public static Espece AuHasard(System.Random hasard) => (Espece)hasard.Next(fiches.Length);
    }
}
