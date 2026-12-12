using Froggy.Meteo;
using UnityEditor;
using UnityEngine;

namespace Froggy.Outils
{
    /// <summary>
    /// Menu Froggy ▸ Météo : annoncer tout de suite un événement pendant une partie (par le vrai gestionnaire : même
    /// annonce, mêmes effets), et couper un morceau du rendu pour comparer (VersionMeteo). Tout décoché : la météo d'avant.
    /// </summary>
    public static class MenuMeteo
    {
        private const string Racine = "Froggy/Météo/";
        private const string CheminPluie = Racine + "Faire pleuvoir maintenant", CheminNeige = Racine + "Faire neiger maintenant",
            CheminOrage = Racine + "Déclencher l'orage maintenant", CheminVerglas = Racine + "Déclencher le verglas maintenant";
        private const string CheminCiel = Racine + "Rendu/Ciel couvert et brume", CheminChute = Racine + "Rendu/Pluie et neige qui tombent",
            CheminSol = Racine + "Rendu/Sol mouillé, ronds et neige posée", CheminFoudre = Racine + "Rendu/Foudre de l'orage",
            CheminSon = Racine + "Rendu/Sons de la météo";

        [MenuItem(CheminPluie)] private static void Pluie() => Annoncer("PluieTropicale");
        [MenuItem(CheminNeige)] private static void Neige() => Annoncer("Neige");
        [MenuItem(CheminOrage)] private static void Orage() => Annoncer("OrageTropical");
        [MenuItem(CheminVerglas)] private static void Verglas() => Annoncer("Verglas");
        [MenuItem(CheminPluie, true)] private static bool PluiePossible() => Application.isPlaying;
        [MenuItem(CheminNeige, true)] private static bool NeigePossible() => Application.isPlaying;
        [MenuItem(CheminOrage, true)] private static bool OragePossible() => Application.isPlaying;
        [MenuItem(CheminVerglas, true)] private static bool VerglasPossible() => Application.isPlaying;

        [MenuItem(CheminCiel)] private static void BasculerCiel() => VersionMeteo.Ciel = !VersionMeteo.Ciel;
        [MenuItem(CheminCiel, true)] private static bool CocherCiel() { Menu.SetChecked(CheminCiel, VersionMeteo.Ciel); return true; }

        [MenuItem(CheminChute)] private static void BasculerChute() => VersionMeteo.Chute = !VersionMeteo.Chute;
        [MenuItem(CheminChute, true)] private static bool CocherChute() { Menu.SetChecked(CheminChute, VersionMeteo.Chute); return true; }

        [MenuItem(CheminSol)] private static void BasculerSol() => VersionMeteo.Sol = !VersionMeteo.Sol;
        [MenuItem(CheminSol, true)] private static bool CocherSol() { Menu.SetChecked(CheminSol, VersionMeteo.Sol); return true; }

        [MenuItem(CheminFoudre)] private static void BasculerFoudre() => VersionMeteo.Foudre = !VersionMeteo.Foudre;
        [MenuItem(CheminFoudre, true)] private static bool CocherFoudre() { Menu.SetChecked(CheminFoudre, VersionMeteo.Foudre); return true; }

        [MenuItem(CheminSon)] private static void BasculerSon() => VersionMeteo.Son = !VersionMeteo.Son;
        [MenuItem(CheminSon, true)] private static bool CocherSon() { Menu.SetChecked(CheminSon, VersionMeteo.Son); return true; }

        /// <summary>Annonce cet événement (le nom de sa fiche) dans la partie en cours. Faux : pas de partie, déjà un événement, ou pas l'hôte.</summary>
        public static bool Annoncer(string nom)
        {
            var fiche = AssetDatabase.LoadAssetAtPath<DefinitionEvenement>($"Assets/Froggy/Postes/5_MeteoEvenements/{nom}.asset");
            foreach (var m in Object.FindObjectsByType<GestionnaireMeteo>())
                if (m.Annoncer(fiche)) return true;
            Debug.Log("Météo : il faut une partie commencée, au calme, et être l'hôte en ligne.");
            return false;
        }
    }
}
