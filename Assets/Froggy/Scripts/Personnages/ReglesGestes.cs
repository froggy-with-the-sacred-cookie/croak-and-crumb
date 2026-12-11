using System;

namespace Froggy.Personnages
{
    /// <summary>
    /// Les décisions des gestes de partie (P7-04, P7-08), en C# pur : quel geste répond à quoi, combien de cookies
    /// s'empilent sur la tête, quand la couche « haut du corps » (porter) s'efface. GestesPartie et GestesFroggy les font
    /// vivre dans une scène ; un test les vérifie sans scène.
    /// Pile de cookies sur la tête : choix de Florent du 11 décembre 2026 (proposition de Claude ; le 18 novembre,
    /// l'équipe hésitait entre un cookie sur la tête et un cookie serré contre le ventre).
    /// </summary>
    public static class ReglesGestes
    {
        // les états des contrôleurs (PersonnagesFroggy) : le nom du clip
        public const string Deplacement = "Deplacement", Saut = "Saut", Atterrissage = "Atterrissage";
        public const string Touche = "Touche", Repousse = "Repousse", Gele = "Gele", Victoire = "Victoire";
        public const string Nage = "Nage", Plongeon = "Plongeon", SortieEau = "SortieEau";
        public const string DefaiteComique = "DefaiteComique", DefaiteDecue = "DefaiteDecue";

        /// <summary>La couche du contrôleur qui joue « Porter » sur la tête et les bras, par-dessus la course.</summary>
        public const string CoucheHautDuCorps = "HautDuCorps";
        public const string Porter = "Porter";

        /// <summary>Au-delà, la pile ne grandit plus (le HUD dit le nombre exact). PROVISOIRE.</summary>
        public const int PileMax = 5;

        /// <summary>
        /// Le geste qui part après un moment immobile (le caractère de l'espèce, 11 décembre 2026 :
        /// Docs/Design/CARACTERES.md). Une proposition, à juger en jeu.
        /// </summary>
        public const string Attente = "Attente";

        /// <summary>Le seuil de « Course » dans le mélange du déplacement des contrôleurs, en m/s (PersonnagesFroggy).</summary>
        public const float SeuilCourse = 7f;

        /// <summary>En dessous, en m/s, Froggy est au repos (le paramètre « Vitesse » des contrôleurs). PROVISOIRE.</summary>
        public const float BougeAPartir = 0.5f;

        /// <summary>
        /// La vitesse donnée au contrôleur pour une vitesse au sol réelle (m/s). Toujours courir (décision de Florent du
        /// 11 décembre 2026 : « c'est une course donc il doit courir ») : immobile, le repos ; dès qu'elle bouge, la
        /// course pleine, jamais la marche. Avant, la course (6 m/s) restait sous le seuil de « Course » (7) et mélangeait
        /// un quart de marche, et le recul (3,9 m/s) marchait presque. Sans toujoursCourir : la vitesse telle quelle.
        /// </summary>
        public static float VitesseAnimee(float vitesse, bool toujoursCourir)
        {
            if (!toujoursCourir) return vitesse;
            return vitesse < BougeAPartir ? 0f : Math.Max(vitesse, SeuilCourse);
        }

        /// <summary>
        /// Les secondes d'immobilité avant le geste d'attente, la « fois »-ième fois : de 6 à 10 s, tirées d'un hachage
        /// stable, pour que des Froggy immobiles ensemble ne le jouent pas en même temps. PROVISOIRE.
        /// </summary>
        public static float DelaiAttente(int graine, int fois) => 6f + 4f * Hasard(graine, fois, 4);

        /// <summary>
        /// Froggy attend : au déplacement, immobile, ni dans l'eau, ni gelée, ni en fin de partie, et les bras libres
        /// (une pile de cookies sur la tête se tient à deux mains).
        /// </summary>
        public static bool AuRepos(string etat, float vitesse, bool dansLEau, bool gele, bool finDePartie, int cookies) =>
            etat == Deplacement && vitesse < BougeAPartir && !dansLEau && !gele && !finDePartie && cookies == 0;

        /// <summary>Les états du déplacement : ni un geste, ni une pose de fin.</summary>
        public static bool EstDuDeplacement(string etat) => etat == Deplacement || etat == Saut || etat == Atterrissage;

        /// <summary>Les gestes de l'eau : tant que Froggy nage, ils ne laissent pas la place au déplacement.</summary>
        public static bool EstDeLEau(string etat) => etat == Nage || etat == Plongeon || etat == SortieEau;

        /// <summary>Les poses tenues jusqu'à nouvel ordre (le contrôleur ne les quitte pas seul).</summary>
        public static bool EstTenue(string etat) => etat == Gele || etat == DefaiteComique || etat == DefaiteDecue;

        /// <summary>Le nombre de cookies empilés sur la tête pour « nombre » cookies portés.</summary>
        public static int CookiesSurLaTete(int nombre) => Math.Max(0, Math.Min(nombre, PileMax));

        /// <summary>
        /// Le poids voulu de la couche « haut du corps » : 1 quand Froggy porte et que rien d'autre n'occupe ses bras ;
        /// 0 dans l'eau (elle nage avec les bras) et pendant un geste (la torgnole ou le lancer se voient en entier).
        /// </summary>
        public static float PoidsHautDuCorps(bool porte, bool dansLEau, bool enGeste) =>
            porte && !dansLEau && !enGeste ? 1f : 0f;

        /// <summary>
        /// Le geste de fin de partie de cette Froggy : la victoire pour le gagnant et ses alliés (2v2), la défaite choisie
        /// pour les autres, rien sans gagnant.
        /// </summary>
        public static string GesteDeFin(bool ilYAUnGagnant, bool gagnantOuAllie, string defaite)
        {
            if (!ilYAUnGagnant) return null;
            return gagnantOuAllie ? Victoire : defaite;
        }

        /// <summary>
        /// La place du cookie « index » (0 en bas) dans la pile d'une Froggy : un petit décalage et une rotation propres à
        /// chaque cookie (une pile tirée au cordeau ferait machine), tirés d'un hachage stable de la graine et du rang :
        /// la même Froggy garde la même pile d'une image à l'autre. Décalage en fraction du diamètre, rotation en degrés.
        /// </summary>
        public static (float x, float z, float lacet) PlaceDansLaPile(int graine, int index)
        {
            if (index == 0) return (0f, 0f, Hasard(graine, 0, 3) * 360f);   // celui du bas est centré sur la tête
            float x = (Hasard(graine, index, 1) - .5f) * .12f;
            float z = (Hasard(graine, index, 2) - .5f) * .12f;
            return (x, z, Hasard(graine, index, 3) * 360f);
        }

        /// <summary>Un nombre de 0 à 1, toujours le même pour les mêmes entrées (pas de GetHashCode : stable partout).</summary>
        public static float Hasard(int graine, int index, int canal)
        {
            unchecked
            {
                uint h = (uint)graine * 0x9E3779B1u ^ (uint)(index + 1) * 0x85EBCA77u ^ (uint)(canal + 1) * 0xC2B2AE3Du;
                h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; h *= 0x297A2D39u; h ^= h >> 15;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }
    }
}
