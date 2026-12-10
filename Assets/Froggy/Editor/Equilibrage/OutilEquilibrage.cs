using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Froggy.Arene;
using Froggy.Bots;
using Froggy.Deplacement;
using Froggy.Socle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Froggy.Equilibrage
{
    /// <summary>
    /// Menu Froggy ▸ Équilibrage : fait jouer des centaines de parties de bots sans affichage (SimulationPartie) sur
    /// l'arène de la partie, et écrit le tableau qui compare les variantes. Mode d'emploi :
    /// Docs/Equilibrage/EQUILIBRAGE.md. Sans Unity, le même calcul tourne par Tools/equilibrage (dotnet).
    /// </summary>
    public static class OutilEquilibrage
    {
        public const string Fiche = "Tools/equilibrage/arene_jardin.json";
        public const string DossierRapports = "Captures/equilibrage";
        public const string ReglagesBotChemin = "Assets/Froggy/Postes/3_ReglesBots/ReglagesBot.asset";

        [MenuItem("Froggy/Équilibrage/Exporter la carte de l'arène (pour Tools)", false, 40)]
        private static void MenuExporter() => Debug.Log(Exporter());

        /// <summary>Écrit la carte de l'arène de la partie dans Tools/equilibrage, pour le programme sans Unity ; rend un résumé.</summary>
        public static string Exporter()
        {
            string json = Lire(ChoixArene.Scene, out var carte);
            File.WriteAllText(Fiche, json);
            return $"Équilibrage : carte de {ChoixArene.NomScene} écrite dans {Fiche} ({Resume(carte)}).";
        }

        [MenuItem("Froggy/Équilibrage/Simuler : diagnostic du jeu actuel", false, 51)] private static void MenuDiagnostic() => Simuler("diagnostic", 400);
        [MenuItem("Froggy/Équilibrage/Simuler : valeur du cookie sacré", false, 52)] private static void MenuSacre() => Simuler("sacre", 400);
        [MenuItem("Froggy/Équilibrage/Simuler : un levier à la fois", false, 53)] private static void MenuLeviers() => Simuler("leviers", 400);
        [MenuItem("Froggy/Équilibrage/Simuler : combinaisons", false, 54)] private static void MenuCombos() => Simuler("combos", 400);
        [MenuItem("Froggy/Équilibrage/Simuler : 2v2", false, 55)] private static void MenuEquipes() => Simuler("equipes", 400);

        /// <summary>Joue une série sur l'arène de la partie et écrit son rapport ; rend le chemin du rapport.</summary>
        public static string Simuler(string serie, int parties)
        {
            Lire(ChoixArene.Scene, out var carte);
            var modele = AssetDatabase.LoadAssetAtPath<ReglagesBot>(ReglagesBotChemin);
            var bot = modele != null ? Object.Instantiate(modele) : ScriptableObject.CreateInstance<ReglagesBot>();
            var adroit = Object.Instantiate(bot);
            VarianteEquilibrage.RendreAdroit(adroit);
            try
            {
                var chrono = System.Diagnostics.Stopwatch.StartNew();
                // une copie de la carte par fil : la recherche de chemin garde ses tampons
                var bilans = CampagneEquilibrage.Jouer(SeriesEquilibrage.Serie(serie), () => carte.Dupliquer(), bot, adroit, parties);
                string date = System.DateTime.Now.ToString("d MMMM yyyy", new CultureInfo("fr-FR"));
                string rapport = CampagneEquilibrage.Rapport(serie, bilans, parties, ChoixArene.NomScene, date);
                Directory.CreateDirectory(DossierRapports);
                string chemin = $"{DossierRapports}/{serie}_{System.DateTime.Now:yyyy-MM-dd_HHmm}.md";
                File.WriteAllText(chemin, rapport);
                Debug.Log($"Équilibrage : série « {serie} », {parties} parties par colonne en {chrono.Elapsed.TotalSeconds:0} s. Rapport : {chemin}\n{rapport}");
                return chemin;
            }
            finally
            {
                Object.DestroyImmediate(bot);
                Object.DestroyImmediate(adroit);
            }
        }

        private static string Resume(CarteSimulee c) =>
            $"{c.nx} × {c.nz} cases : sol {c.Compter(CarteSimulee.Case.Sol)}, eau {c.Compter(CarteSimulee.Case.Eau)}, " +
            $"nénuphars {c.Compter(CarteSimulee.Case.Nenuphar)}, poches isolées {c.CasesIsolees} ; " +
            $"{c.cookies.Count} cookies, {c.boites.Count} boîtes, {c.joueurs.Count} joueurs";

        /// <summary>
        /// La carte simulée d'une scène d'arène (ouverte par-dessus, puis refermée si elle ne l'était pas), et son texte
        /// JSON pour Tools/equilibrage. La grille passe par la vraie physique, case par case (1 m) :
        /// le sol est le plus haut point touché sous 0,6 m (on passe sous les branches) ; une case est bloquée si quelque
        /// chose occupe le corps d'une Froggy au-dessus de 0,45 m (plus bas, on l'enjambe, comme la NavMesh des bots) ;
        /// l'eau est le fond d'une mare (sous -0,15 m) ou une ZoneEau ; un nénuphar est un nénuphar.
        /// </summary>
        public static string Lire(string scenePath, out CarteSimulee carte)
        {
            var deja = SceneManager.GetSceneByPath(scenePath);
            bool ouverte = deja.IsValid() && deja.isLoaded;
            var scene = ouverte ? deja : EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            try
            {
                Physics.SyncTransforms();
                var reperes = new List<RepereArene>();
                var eaux = new List<ZoneEau>();
                foreach (var r in scene.GetRootGameObjects())
                {
                    reperes.AddRange(r.GetComponentsInChildren<RepereArene>(true));
                    eaux.AddRange(r.GetComponentsInChildren<ZoneEau>(true));
                }
                bool deLArene = reperes.Exists(r => r.deLArene);
                reperes.RemoveAll(r => deLArene && !r.deLArene);

                // l'étendue : les murs de l'arène s'il y en a, sinon les repères et une marge
                var bornes = new Bounds();
                bool premier = true;
                foreach (var r in reperes)
                {
                    if (premier) { bornes = new Bounds(r.transform.position, Vector3.zero); premier = false; }
                    else bornes.Encapsulate(r.transform.position);
                }
                bornes.Expand(new Vector3(8f, 0f, 8f));   // 4 m de chaque côté
                float minX = Mathf.Floor(bornes.min.x), minZ = Mathf.Floor(bornes.min.z);
                int nx = Mathf.CeilToInt(bornes.max.x - minX), nz = Mathf.CeilToInt(bornes.max.z - minZ);

                var codes = new StringBuilder(nx * nz);
                for (int k = 0; k < nz; k++)
                    for (int i = 0; i < nx; i++)
                        codes.Append(Case(minX + i + 0.5f, minZ + k + 0.5f, eaux));
                carte = new CarteSimulee(minX, minZ, 1f, nx, nz, codes.ToString());

                var inv = CultureInfo.InvariantCulture;
                var json = new StringBuilder("{\"reperes\":[");
                for (int n = 0; n < reperes.Count; n++)
                {
                    var r = reperes[n];
                    var p = r.transform.position;
                    switch (r.sorte)
                    {
                        case RepereArene.Sorte.Cookie: carte.cookies.Add(p); break;
                        case RepereArene.Sorte.Boite: carte.boites.Add(p); break;
                        case RepereArene.Sorte.Joueur: carte.joueurs[r.joueur] = p; break;
                        case RepereArene.Sorte.Gobelin: carte.gobelin = p; break;
                        case RepereArene.Sorte.Centre: carte.centre = p; break;
                    }
                    if (n > 0) json.Append(',');
                    json.Append("{\"sorte\":\"").Append(r.sorte).Append("\",\"joueur\":").Append(r.joueur)
                        .Append(",\"x\":").Append(p.x.ToString("0.###", inv)).Append(",\"z\":").Append(p.z.ToString("0.###", inv)).Append('}');
                }
                json.Append("],\"grille\":{\"minx\":").Append(minX.ToString(inv)).Append(",\"minz\":").Append(minZ.ToString(inv))
                    .Append(",\"pas\":1,\"nx\":").Append(nx).Append(",\"nz\":").Append(nz)
                    .Append(",\"cases\":\"").Append(codes).Append("\"}}");
                return json.ToString();
            }
            finally
            {
                if (!ouverte) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static char Case(float x, float z, List<ZoneEau> eaux)
        {
            var touches = Physics.RaycastAll(new Vector3(x, 12f, z), Vector3.down, 30f, ~0, QueryTriggerInteraction.Ignore);
            RaycastHit sol = default;
            bool trouve = false;
            foreach (var t in touches)
                if (t.point.y < 0.6f && (!trouve || t.point.y > sol.point.y)) { sol = t; trouve = true; }
            if (!trouve) return '0';
            float h = sol.point.y;
            var gene = Physics.OverlapCapsule(new Vector3(x, h + 0.8f, z), new Vector3(x, h + 1.2f, z), 0.35f, ~0, QueryTriggerInteraction.Ignore);
            foreach (var c in gene)
                if (c != sol.collider && !c.name.StartsWith("Vitrine_Sol") && !c.name.StartsWith("Nenuphar")) return '0';
            if (sol.collider.name.StartsWith("Nenuphar")) return '3';
            foreach (var e in eaux)
            {
                var b = e.GetComponent<BoxCollider>();
                if (b != null && b.bounds.Contains(new Vector3(x, Mathf.Min(h + 0.1f, b.bounds.max.y - 0.01f), z))) return '2';
            }
            return sol.collider.name.StartsWith("Vitrine_Sol") && h < -0.15f ? '2' : '1';
        }
    }
}
