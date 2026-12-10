using System.Collections.Generic;
using System.IO;
using System.Linq;
using Froggy.Arene;
using Froggy.Objets;
using Froggy.Regles;
using Froggy.Socle;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Arène agrandie, cookies et objets au hasard, un modèle 3D par objet (8 décembre 2026). Les règles seules
    /// (ReglesCookies, ReglesObjets en tirage) ; la priorité des repères de l'arène (RepereArene.Actifs) ; la scène de
    /// l'arène et la partie complète qui la charge ; chaque objet a son modèle, et une place montre celui qu'elle donne.
    /// </summary>
    public class ArenePartieTests
    {
        private const float Dt = 1f / 60f;
        private readonly List<Object> aDetruire = new List<Object>();
        private Scene scene;

        [TearDown]
        public void Ranger()
        {
            if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
            foreach (var o in aDetruire) if (o != null) Object.DestroyImmediate(o);
            aDetruire.Clear();
        }

        private static List<Vector3> Ligne(int n, float pas = 10f) => Enumerable.Range(0, n).Select(i => new Vector3(i * pas, 0f, 0f)).ToList();
        private static List<(int, Vector3)> Joueurs(params (int, Vector3)[] j) => new List<(int, Vector3)>(j);
        private static int Presents(ReglesCookies r) => Enumerable.Range(0, r.NombrePoints).Count(r.Present);

        // ---------------------------------------------------------------- Cookies au hasard

        [Test]
        public void EnTirageSeulementQuelquesCookiesEnJeu()
        {
            var r = new ReglesCookies(Ligne(12), 1f, 2f, 0, enJeu: 4, graine: 3);
            Assert.That(r.EnTirage, Is.True);
            Assert.That(Presents(r), Is.EqualTo(4), "quatre cookies en jeu sur douze places");

            var sansTirage = new ReglesCookies(Ligne(3), 1f, 2f, 0, enJeu: 6, graine: 3);
            Assert.That(sansTirage.EnTirage, Is.False, "plus de cookies en jeu que de places : un par place, comme avant");
            Assert.That(Presents(sansTirage), Is.EqualTo(3));
        }

        [Test]
        public void UnCookieRamasseEnFaitApparaitreUnAutreAilleurs()
        {
            var points = Ligne(12);
            var r = new ReglesCookies(points, 1f, 2f, 0, enJeu: 3, graine: 11);
            int pris = Enumerable.Range(0, 12).First(r.Present);
            var prises = new List<ReglesCookies.Prise>();
            r.Pas(Dt, Joueurs((1, points[pris])), prises);
            Assert.That(prises.Count, Is.EqualTo(1));
            Assert.That(Presents(r), Is.EqualTo(2), "le cookie pris disparaît");

            var loin = Joueurs((1, new Vector3(0f, 0f, 500f)));
            for (int i = 0; i < 110; i++) r.Pas(Dt, loin, prises);   // 1,8 s
            Assert.That(Presents(r), Is.EqualTo(2), "pas avant le délai");
            for (int i = 0; i < 20; i++) r.Pas(Dt, loin, prises);    // 2,2 s
            Assert.That(Presents(r), Is.EqualTo(3), "après le délai, un autre est en jeu");
            Assert.That(r.Present(pris), Is.False, "et pas à la place qu'on vient de vider");
        }

        [Test]
        public void UnNouveauCookieApparaitLoinDesJoueurs()
        {
            // deux places libres seulement : une au pied du joueur, une loin ; le cookie va toujours loin
            for (int graine = 1; graine <= 30; graine++)
            {
                var points = new List<Vector3> { Vector3.zero, new Vector3(50f, 0f, 0f), new Vector3(100f, 0f, 0f) };
                var r = new ReglesCookies(points, 1f, 0.1f, 0, enJeu: 1, graine: graine, ecartJoueurs: 10f);
                int pris = Enumerable.Range(0, 3).First(r.Present);
                var prises = new List<ReglesCookies.Prise>();
                r.Pas(Dt, Joueurs((1, points[pris])), prises);
                var libres = Enumerable.Range(0, 3).Where(i => i != pris).ToList();
                // le joueur se tient sur l'une des deux places restantes
                var surPlace = libres[0];
                for (int i = 0; i < 20; i++) r.Pas(Dt, Joueurs((1, points[surPlace] + Vector3.forward * 1.5f)), prises);
                int nouveau = Enumerable.Range(0, 3).First(r.Present);
                Assert.That(nouveau, Is.EqualTo(libres[1]), $"graine {graine} : le cookie apparaît à la place loin du joueur");
            }
        }

        [Test]
        public void LeTirageDesCookiesSuitLaGraine()
        {
            List<bool> Etat(int g) { var r = new ReglesCookies(Ligne(20), 1f, 1f, 0, enJeu: 5, graine: g); return Enumerable.Range(0, 20).Select(r.Present).ToList(); }
            Assert.That(Etat(42), Is.EqualTo(Etat(42)), "même graine : mêmes places, chez l'hôte comme en rejeu");
            Assert.That(Enumerable.Range(1, 10).Select(g => string.Join("", Etat(g))).Distinct().Count(), Is.GreaterThan(1),
                "des graines différentes donnent des places différentes");
        }

        // ---------------------------------------------------------------- Objets au hasard, visibles

        [Test]
        public void UnePlaceMontreLObjetQuOnVaRecevoir()
        {
            var points = Ligne(2);
            var r = new ReglesObjets(points, new[] { 1f, 1f, 1f }, new[] { 0f, 0f, 0f }, 1f, 0.5f, 9);
            for (int essai = 0; essai < 50; essai++)
            {
                int attendu = r.Contenu(0);
                Assert.That(attendu, Is.InRange(0, 2), "une place garnie porte un objet");
                Assert.That(r.Etat(0), Is.EqualTo(attendu));
                r.Pas(Dt, Joueurs((1, points[0])), null);
                Assert.That(r.Objet(1), Is.EqualTo(attendu), "on reçoit l'objet qu'on voyait");
                Assert.That(r.Etat(0), Is.EqualTo(ReglesObjets.Vide));
                r.Utiliser(1);
                for (int i = 0; i < 40; i++) r.Pas(Dt, Joueurs((1, new Vector3(0f, 0f, 99f))), null);
            }
        }

        [Test]
        public void EnTirageSeulementQuelquesPlacesGarnies()
        {
            var points = Ligne(10);
            var r = new ReglesObjets(points, new[] { 1f, 1f }, new[] { 0f, 0f }, 1f, 1f, 4, enJeu: 3);
            int Garnies() => Enumerable.Range(0, 10).Count(r.Present);
            Assert.That(Garnies(), Is.EqualTo(3));
            int prise = Enumerable.Range(0, 10).First(r.Present);
            r.Pas(Dt, Joueurs((1, points[prise])), null);
            Assert.That(Garnies(), Is.EqualTo(2));
            for (int i = 0; i < 70; i++) r.Pas(Dt, Joueurs((2, new Vector3(0f, 0f, 99f))), null);
            Assert.That(Garnies(), Is.EqualTo(3), "une autre place se garnit après le délai");
            Assert.That(r.Present(prise), Is.False, "ailleurs");
        }

        [Test]
        public void DansUneSceneUnePlaceMontreLeModeleDeSonObjet()
        {
            var modeleA = new GameObject("Modèle A"); aDetruire.Add(modeleA);
            var modeleB = new GameObject("Modèle B"); aDetruire.Add(modeleB);
            var a = ScriptableObject.CreateInstance<FicheObjet>(); a.nom = "A"; a.modele = modeleA; aDetruire.Add(a);
            var b = ScriptableObject.CreateInstance<FicheObjet>(); b.nom = "B"; b.modele = modeleB; aDetruire.Add(b);
            var reglages = ScriptableObject.CreateInstance<ReglagesObjets>(); aDetruire.Add(reglages);
            reglages.objets.Add(a); reglages.objets.Add(b);
            reglages.graine = 6;
            reglages.objetsEnJeu = 2;
            reglages.objetsVisibles = true;   // la version du 8 décembre ; le jeu a des boîtes mystère (BoitesMystereTests)
            scene = EditorSceneManager.NewPreviewScene();
            var reperes = Ligne(5).Select(p => Repere(p, RepereArene.Sorte.Boite)).ToList();
            var partie = Objet("Partie", Vector3.zero).AddComponent<PartieObjets>();
            partie.Regler(reglages);
            partie.Demarrer(reperes, new GameObject[0]);

            int garnies = 0;
            for (int i = 0; i < 5; i++)
            {
                var place = partie.transform.GetChild(i);
                int etat = partie.Regles.Etat(i);
                Assert.That(partie.Montre(i), Is.EqualTo(etat));
                Assert.That(place.gameObject.activeSelf, Is.EqualTo(etat != ReglesObjets.Vide));
                if (etat == ReglesObjets.Vide) continue;
                garnies++;
                Assert.That(place.childCount, Is.EqualTo(1));
                Assert.That(place.GetChild(0).name, Is.EqualTo(partie.Fiche(etat).nom), "la place montre le modèle de son objet");
                Assert.That(place.GetComponent<ObjetFlottant>() != null, "et le fait flotter");
            }
            Assert.That(garnies, Is.EqualTo(2), "deux places garnies sur cinq");

            // en ligne, chez un joueur qui n'est pas l'hôte : il montre ce que l'hôte envoie
            partie.MontrerPlaces(new[] { 1, ReglesObjets.Vide, ReglesObjets.Vide, ReglesObjets.Vide, 0 });
            Assert.That(partie.transform.GetChild(0).GetChild(0).name, Is.EqualTo("B"));
            Assert.That(partie.transform.GetChild(1).gameObject.activeSelf, Is.False);
            Assert.That(partie.transform.GetChild(4).GetChild(0).name, Is.EqualTo("A"));
        }

        [Test]
        public void ChaqueObjetDuJeuASonModele3D()
        {
            var reglages = AssetDatabase.LoadAssetAtPath<ReglagesObjets>("Assets/Froggy/Postes/4_ObjetsCapacites/ReglagesObjets.asset");
            Assert.That(reglages != null);
            foreach (var fiche in reglages.objets.Where(f => f != null))
            {
                Assert.That(fiche.modele != null, $"{fiche.nom} n'a pas de modèle 3D (FicheObjet.modele) : Froggy ▸ Arène ▸ Modèles 3D des objets");
                Assert.That(fiche.modele.GetComponentsInChildren<Renderer>().Length, Is.GreaterThan(0), $"{fiche.nom} : un modèle sans rendu");
            }
        }

        // ---------------------------------------------------------------- Repères de l'arène

        [Test]
        public void LesReperesDeLAreneGagnentSorteParSorte()
        {
            // FindObjectsByType ne voit pas une scène d'aperçu : des objets de la scène ouverte
            var provisoireCookie = NouveauRepere(RepereArene.Sorte.Cookie, false);
            var provisoireBoite = NouveauRepere(RepereArene.Sorte.Boite, false);
            var areneCookie = NouveauRepere(RepereArene.Sorte.Cookie, true);
            var actifs = RepereArene.Actifs();
            Assert.That(actifs, Has.Member(areneCookie));
            Assert.That(actifs, Has.No.Member(provisoireCookie), "l'arène apporte ses cookies : le repère provisoire ne sert plus");
            Assert.That(actifs, Has.Member(provisoireBoite), "elle n'apporte pas de boîte : le repère provisoire sert encore");
            Assert.That(RepereArene.Actifs(RepereArene.Sorte.Boite), Has.Member(provisoireBoite));
            Assert.That(RepereArene.Actifs(RepereArene.Sorte.Cookie).All(r => r.deLArene), Is.True);
        }

        private RepereArene NouveauRepere(RepereArene.Sorte sorte, bool deLArene)
        {
            var go = new GameObject("Repère de test");   // détruit au rangement (un objet DontSave échappe à FindObjectsByType)
            aDetruire.Add(go);
            var r = go.AddComponent<RepereArene>();
            r.sorte = sorte;
            r.deLArene = deLArene;
            return r;
        }

        [Test]
        public void LAreneEstPlusGrandeEtApporteSesReperes()
        {
            Assert.That(File.Exists(ChoixArene.Arene), $"{ChoixArene.Arene} manque : Froggy ▸ Vitrine du jardin japonais ▸ Arène de jeu");
            var texte = File.ReadAllText("Assets/Froggy/Vitrine/disposition_jardin_arene.json");
            var bornes = JsonUtility.FromJson<Bornes>(texte).bornes;
            float surface = (bornes[1] - bornes[0]) * (bornes[3] - bornes[2]);
            Assert.That(surface, Is.GreaterThanOrEqualTo(3.5f * 36f * 28f), "au moins 3,5 fois la petite vitrine");

            var arene = File.ReadAllText(ChoixArene.Arene);
            int Compte(string motif) => System.Text.RegularExpressions.Regex.Matches(arene, motif).Count;
            Assert.That(Compte(@"deLArene: 1"), Is.GreaterThanOrEqualTo(30), "l'arène apporte ses repères");
            Assert.That(Compte(@"sorte: 1\s+joueur: \d+\s+parties: \d+\s+deLArene: 1"), Is.GreaterThanOrEqualTo(12), "des places de cookies");
            Assert.That(Compte(@"sorte: 2\s+joueur: \d+\s+parties: \d+\s+deLArene: 1"), Is.GreaterThanOrEqualTo(8), "des places de boîtes");
            for (int j = 1; j <= 4; j++)
                Assert.That(Compte($@"sorte: 0\s+joueur: {j}\s+parties: \d+\s+deLArene: 1"), Is.EqualTo(1), $"une apparition pour le joueur {j}");
        }

        [System.Serializable] private class Bornes { public float[] bornes; }

        // ---------------------------------------------------------------- Vue de la caméra à l'apparition

        [Test]
        public void UnArbreDansLeDosBoucheLaVueDeDepart()
        {
            var pied = new Vector3(20f, 0f, 0f);
            var centre = Vector3.zero;   // la Froggy regarde vers -x : la caméra est derrière, vers +x
            var cam = VueDApparition.Camera(pied, centre);
            Assert.That(cam.x, Is.GreaterThan(pied.x + 5f), "la caméra se pose dans le dos de la Froggy, à l'opposé du centre");
            Assert.That(cam.y, Is.GreaterThan(VueDApparition.Pivot(pied).y), "et au-dessus d'elle");

            var couronne = new Vector3(3f, 3f, 3f);
            Assert.That(VueDApparition.Coupe(new Bounds(new Vector3(24f, 2f, 0f), couronne), pied, centre), Is.True,
                "une couronne d'arbre dans le dos bouche la vue (le pin du joueur 2, 8 décembre 2026)");
            Assert.That(VueDApparition.Coupe(new Bounds(cam, couronne), pied, centre), Is.True, "la caméra dans un arbre aussi");
            Assert.That(VueDApparition.Coupe(new Bounds(new Vector3(14f, 2f, 0f), couronne), pied, centre), Is.False,
                "un arbre devant elle ne gêne pas la caméra (il est dans le paysage)");
            Assert.That(VueDApparition.Coupe(new Bounds(new Vector3(24f, 2f, 5f), couronne), pied, centre), Is.False, "ni un arbre sur le côté");
            Assert.That(VueDApparition.Coupe(new Bounds(new Vector3(23f, .2f, 0f), new Vector3(2f, .4f, 2f)), pied, centre), Is.False,
                "ni une pierre basse : la caméra la survole");
        }

        [Test]
        public void LesApparitionsDeLAreneLaissentVoirLaFroggy()
        {
            Assert.That(File.Exists(ChoixArene.Arene), $"{ChoixArene.Arene} manque");
            scene = EditorSceneManager.OpenPreviewScene(ChoixArene.Arene);
            var racines = scene.GetRootGameObjects();
            var reperes = racines.SelectMany(g => g.GetComponentsInChildren<RepereArene>()).Where(r => r.deLArene).ToList();
            var rendus = racines.SelectMany(g => g.GetComponentsInChildren<Renderer>()).ToList();
            var centre = reperes.First(r => r.sorte == RepereArene.Sorte.Centre).transform.position;
            var apparitions = reperes.Where(r => r.sorte == RepereArene.Sorte.Joueur).ToList();
            Assert.That(apparitions.Count, Is.EqualTo(4));
            foreach (var a in apparitions)
            {
                var gene = VueDApparition.Obstacle(a.transform.position, centre, rendus);
                Assert.That(gene == null, $"Joueur {a.joueur} : au départ, {(gene != null ? gene.name : "")} bouche la vue de la caméra. " +
                    "Reposer les repères (Froggy ▸ Vitrine du jardin japonais ▸ 12. Repères de jeu de l'arène) ou déplacer l'apparition au Bâtisseur");
            }
        }
        [Test]
        public void LaPartieCompleteChargeLArene()
        {
            Assert.That(ChoixArene.PetiteVitrineAvant ? ChoixArene.PetiteVitrine : ChoixArene.Arene, Is.EqualTo(ChoixArene.Scene));
            var partie = File.ReadAllText("Assets/Froggy/Scenes/Partie_JardinJaponais.unity");
            Assert.That(partie, Does.Contain("areneDeLaPartie: 1"), "le DecorDeTest de la partie complète suit le choix d'arène");
            Assert.That(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == ChoixArene.Arene),
                "l'arène dans les Build Settings (le salon en ligne la charge par son nom)");
            Assert.That(ChoixArene.NomScene, Is.EqualTo(Path.GetFileNameWithoutExtension(ChoixArene.Scene)));
        }

        private GameObject Objet(string nom, Vector3 position)
        {
            var go = new GameObject(nom);
            SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = position;
            return go;
        }

        private RepereArene Repere(Vector3 position, RepereArene.Sorte sorte)
        {
            var repere = Objet("Repère", position).AddComponent<RepereArene>();
            repere.sorte = sorte;
            return repere;
        }
    }
}
