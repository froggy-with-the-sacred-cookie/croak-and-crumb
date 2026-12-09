using Froggy.Regles;
using UnityEditor;
using UnityEngine;

namespace Froggy.Outils
{
    /// <summary>
    /// Bascule les règles de la partie complète et de la partie en ligne entre le jeu actuel (règle V1 de Notion) et les
    /// deux propositions d'équilibrage mesurées par la simulation (Docs/Equilibrage/EQUILIBRAGE.md), pour les essayer
    /// entre humains. Écrit dans les trois réglages que lisent Partie_JardinJaponais et PartieReseau ; « Jeu actuel »
    /// remet les valeurs d'avant. Ce sont des PROPOSITIONS : le choix revient à l'équipe.
    /// </summary>
    public static class ReglesEnJeu
    {
        public const string CheminPartie = "Assets/Froggy/Postes/3_ReglesBots/ReglagesPartie.asset";
        public const string CheminCookies = "Assets/Froggy/Postes/3_ReglesBots/ReglagesCookies.asset";
        public const string CheminTorgnole = "Assets/Froggy/Postes/4_ObjetsCapacites/ReglagesTorgnole.asset";

        /// <summary>Une version des règles : ce que vaut le cookie sacré, les cookies en jeu, où tombe un cookie frappé.</summary>
        public readonly struct Version
        {
            public readonly string nom;
            public readonly int valeurSacre, cookiesEnJeu;
            public readonly bool lacherVersFrappeur;

            public Version(string nom, int valeurSacre, int cookiesEnJeu, bool lacherVersFrappeur)
            {
                this.nom = nom;
                this.valeurSacre = valeurSacre;
                this.cookiesEnJeu = cookiesEnJeu;
                this.lacherVersFrappeur = lacherVersFrappeur;
            }
        }

        /// <summary>Le jeu tel qu'il est : le porteur du cookie sacré gagne d'office (Notion, V1).</summary>
        public static readonly Version Actuel = new Version("Jeu actuel (règle V1 de Notion)", 0, 6, false);

        /// <summary>Proposition A : le cookie sacré vaut 5 cookies.</summary>
        public static readonly Version A = new Version("Proposition A : le cookie sacré vaut 5", 5, 6, false);

        /// <summary>Proposition B : le cookie sacré vaut 6, 10 cookies en jeu, le cookie frappé tombe vers le frappeur.</summary>
        public static readonly Version B = new Version("Proposition B : sacré 6, 10 cookies, vol à la torgnole", 6, 10, true);

        private const string Menu = "Froggy/Équilibrage/Règles en jeu : ";
        private const string MenuActuel = Menu + "jeu actuel (Notion V1)";
        private const string MenuA = Menu + "proposition A (sacré = 5)";
        private const string MenuB = Menu + "proposition B (sacré = 6, 10 cookies, vol)";

        [MenuItem(MenuActuel, false, 30)] private static void ChoisirActuel() => Choisir(Actuel);
        [MenuItem(MenuA, false, 31)] private static void ChoisirA() => Choisir(A);
        [MenuItem(MenuB, false, 32)] private static void ChoisirB() => Choisir(B);

        [MenuItem(MenuActuel, true)] private static bool CocherActuel() => Cocher(MenuActuel, Actuel);
        [MenuItem(MenuA, true)] private static bool CocherA() => Cocher(MenuA, A);
        [MenuItem(MenuB, true)] private static bool CocherB() => Cocher(MenuB, B);

        private static bool Cocher(string menu, Version v)
        {
            UnityEditor.Menu.SetChecked(menu, Est(v));
            return !EditorApplication.isPlayingOrWillChangePlaymode;   // on ne change pas les règles d'une partie en cours
        }

        private static void Choisir(Version v)
        {
            if (!Appliquer(v)) return;
            Debug.Log($"Règles en jeu : {v.nom}. Le salon et Solo jouent avec elles ; « jeu actuel » remet les règles d'avant.");
        }

        /// <summary>Écrit cette version dans les trois réglages. Rend faux s'il en manque un (rien n'est écrit alors).</summary>
        public static bool Appliquer(Version v)
        {
            var partie = AssetDatabase.LoadAssetAtPath<ReglagesPartie>(CheminPartie);
            var cookies = AssetDatabase.LoadAssetAtPath<ReglagesCookies>(CheminCookies);
            var torgnole = AssetDatabase.LoadAssetAtPath<ReglagesTorgnole>(CheminTorgnole);
            if (partie == null || cookies == null || torgnole == null)
            {
                Debug.LogError("Règles en jeu : un réglage manque (" + CheminPartie + ", " + CheminCookies + ", " + CheminTorgnole + ").");
                return false;
            }
            Ecrire(partie, "valeurCookieSacre", s => s.intValue = v.valeurSacre);
            Ecrire(cookies, "cookiesEnJeu", s => s.intValue = v.cookiesEnJeu);
            Ecrire(torgnole, "lacherVersFrappeur", s => s.boolValue = v.lacherVersFrappeur);
            return true;
        }

        /// <summary>Les réglages sont-ils sur cette version ?</summary>
        public static bool Est(Version v)
        {
            var partie = AssetDatabase.LoadAssetAtPath<ReglagesPartie>(CheminPartie);
            var cookies = AssetDatabase.LoadAssetAtPath<ReglagesCookies>(CheminCookies);
            var torgnole = AssetDatabase.LoadAssetAtPath<ReglagesTorgnole>(CheminTorgnole);
            return partie != null && cookies != null && torgnole != null
                && partie.valeurCookieSacre == v.valeurSacre
                && cookies.cookiesEnJeu == v.cookiesEnJeu
                && torgnole.lacherVersFrappeur == v.lacherVersFrappeur;
        }

        // par SerializedObject puis SaveAssetIfDirty : une affectation directe peut rester en mémoire (skill unity-mcp)
        private static void Ecrire(Object reglage, string champ, System.Action<SerializedProperty> poser)
        {
            var so = new SerializedObject(reglage);
            var p = so.FindProperty(champ);
            poser(p);
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(reglage);
        }
    }
}
