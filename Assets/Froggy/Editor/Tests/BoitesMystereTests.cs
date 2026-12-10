using System.Collections.Generic;
using System.Linq;
using Froggy.Arene;
using Froggy.Objets;
using Froggy.Regles;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Boîtes mystère et coup de pouce aux derniers (9 décembre 2026, Florent : « de base ça devait être des boîtes
    /// mystère et être random », et un coup de pouce à essayer depuis le menu de debug). Les règles seules
    /// (ReglesObjets) : la boîte ne montre rien, l'objet se tire au ramassage, le coup de pouce suit le retard de celui
    /// qui ramasse. Puis dans une scène (PartieObjets) : le jeu montre des boîtes, le debug ne touche pas aux réglages.
    /// </summary>
    public class BoitesMystereTests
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

        private static readonly Vector3[] UnPoint = { Vector3.zero };
        private static readonly Vector3 Loin = new Vector3(0f, 0f, 99f);

        private static List<(int, Vector3)> Joueurs(params (int, Vector3)[] j) => new List<(int, Vector3)>(j);

        private static ReglesObjets TroisObjets(int graine = 5) =>
            new ReglesObjets(UnPoint, new[] { 1f, 1f, 1f }, new[] { 0f, 0f, 0f }, 1f, 0.1f, graine) { BoitesMystere = true };

        /// <summary>Fait prendre la boîte au joueur n fois et compte les objets reçus, par rang.</summary>
        private static int[] Prendre(ReglesObjets r, int joueur, int fois)
        {
            var recus = new int[r.NombreObjets];
            for (int k = 0; k < fois; k++)
            {
                for (int i = 0; i < 20 && !r.Present(0); i++) r.Pas(Dt, Joueurs((joueur, Loin)), null);
                Assert.That(r.Present(0), "la boîte revient");
                r.Pas(Dt, Joueurs((joueur, Vector3.zero)), null);
                int o = r.Utiliser(joueur);
                Assert.That(o, Is.InRange(0, r.NombreObjets - 1), "la boîte a donné un objet");
                recus[o]++;
            }
            return recus;
        }

        // ---------------------------------------------------------------- Les règles

        [Test]
        public void UneBoiteMystereNeMontreRienEtSeTireAuRamassage()
        {
            var r = TroisObjets();
            Assert.That(r.Etat(0), Is.EqualTo(ReglesObjets.Mystere), "on voit une boîte, pas son objet");
            Assert.That(r.Contenu(0), Is.EqualTo(ReglesObjets.Aucun), "rien n'est tiré d'avance");
            r.Pas(Dt, Joueurs((1, Vector3.zero)), null);
            Assert.That(r.Objet(1), Is.InRange(0, 2), "l'objet se tire au ramassage");
            Assert.That(r.Etat(0), Is.EqualTo(ReglesObjets.Vide));
        }

        [Test]
        public void UneBoiteMystereDonneDesObjetsAuHasard()
        {
            var recus = Prendre(TroisObjets(), 1, 300);
            foreach (int n in recus) Assert.That(n, Is.InRange(60, 140), "trois poids égaux : environ 100 chacun sur 300");
        }

        [Test]
        public void PasserDeMystereAVisibleGarnitLesPlaces()
        {
            var r = TroisObjets();
            r.BoitesMystere = false;
            Assert.That(r.Etat(0), Is.InRange(0, 2), "visible : la place montre son objet");
            int vu = r.Contenu(0);
            r.BoitesMystere = true;
            Assert.That(r.Etat(0), Is.EqualTo(ReglesObjets.Mystere), "et redevient une boîte");
            r.BoitesMystere = false;
            r.Pas(Dt, Joueurs((1, Vector3.zero)), null);
            Assert.That(r.Objet(1), Is.InRange(0, 2));
            Assert.That(vu, Is.InRange(0, 2));
        }

        [Test]
        public void LeRetardVaDuPremierAuDernier()
        {
            Assert.That(ReglesObjets.RetardDe(5, 5, 1), Is.EqualTo(0f), "en tête");
            Assert.That(ReglesObjets.RetardDe(1, 5, 1), Is.EqualTo(1f), "dernier");
            Assert.That(ReglesObjets.RetardDe(3, 5, 1), Is.EqualTo(0.5f).Within(1e-6f), "à mi-chemin");
            Assert.That(ReglesObjets.RetardDe(2, 2, 2), Is.EqualTo(0f), "tous à égalité : pas de coup de pouce");
        }

        [Test]
        public void En2v2LeRetardEstCeluiDeLEquipe()
        {
            // 10 décembre 2026 (modes de jeu) : en 2v2, c'est l'équipe qui gagne, ses cookies s'additionnent
            var equipes = ReglesEquipes.Former(ModeDeJeu.DeuxContreDeux);   // 1 et 2 contre 3 et 4
            var scores = new List<(int, int)> { (1, 0), (2, 6), (3, 2), (4, 2) };
            Assert.That(ReglesObjets.RetardDe(1, scores, equipes), Is.EqualTo(0f),
                "0 cookie, mais son équipe mène 6 à 4 : pas de coup de pouce");
            Assert.That(ReglesObjets.RetardDe(3, scores, equipes), Is.EqualTo(1f), "l'équipe qui suit");
            Assert.That(ReglesObjets.RetardDe(9, scores, equipes), Is.EqualTo(0f), "un joueur inconnu : pas de coup de pouce");

            Assert.That(ReglesObjets.RetardDe(2, scores, ReglesEquipes.ChacunPourSoi), Is.EqualTo(0f), "chacun pour soi : 6, en tête");
            Assert.That(ReglesObjets.RetardDe(1, scores, ReglesEquipes.ChacunPourSoi), Is.EqualTo(1f), "chacun pour soi : 0, dernier");
            Assert.That(ReglesObjets.RetardDe(3, scores, null), Is.EqualTo(4f / 6f).Within(1e-6f), "sans équipes : chacun pour soi");
        }

        [Test]
        public void LeCoupDePouceSuitLeRetardDeCeluiQuiRamasse()
        {
            // en tête : seulement l'objet 2 ; dernier : seulement l'objet 0
            var r = TroisObjets();
            r.FixerCoupDePouce(new[] { 0f, 0f, 1f }, new[] { 1f, 0f, 0f });
            r.CoupDePouce = true;
            r.Retard = j => j == 2 ? 1f : 0f;
            Assert.That(Prendre(r, 2, 30)[0], Is.EqualTo(30), "le dernier reçoit l'objet fort");
            Assert.That(Prendre(r, 1, 30)[2], Is.EqualTo(30), "celui qui mène reçoit l'objet de défense");

            // à mi-chemin : les deux, à parts à peu près égales
            r.Retard = j => 0.5f;
            var recus = Prendre(r, 3, 200);
            Assert.That(recus[1], Is.EqualTo(0));
            Assert.That(recus[0], Is.InRange(70, 130));
            Assert.That(recus[2], Is.InRange(70, 130));
        }

        [Test]
        public void SansCoupDePouceLeTirageResteCeluiDeBase()
        {
            var r = TroisObjets();
            r.FixerCoupDePouce(new[] { 0f, 0f, 1f }, new[] { 1f, 0f, 0f });
            r.Retard = j => 1f;
            var recus = Prendre(r, 1, 300);   // CoupDePouce éteint (le jeu)
            foreach (int n in recus) Assert.That(n, Is.InRange(60, 140));
        }

        [Test]
        public void UnObjetQuiNeSortJamaisNeSortPasAvecLeCoupDePouce()
        {
            var r = new ReglesObjets(UnPoint, new[] { 1f, 0f }, new[] { 0f, 0f }, 1f, 0.1f, 3) { BoitesMystere = true };
            r.FixerCoupDePouce(new[] { 1f, 5f }, new[] { 1f, 5f });
            r.CoupDePouce = true;
            r.Retard = j => 1f;
            Assert.That(Prendre(r, 1, 50)[1], Is.EqualTo(0), "poids 0 : jamais, même pour le dernier");
        }

        // ---------------------------------------------------------------- Dans une scène

        [Test]
        public void LeJeuMontreDesBoitesMystere()
        {
            var partie = Partie(out var reglages, out _);
            Assert.That(partie.BoitesMystere, "le jeu : des boîtes mystère (9 décembre 2026)");
            Assert.That(partie.Regles.Etat(0), Is.EqualTo(ReglesObjets.Mystere));
            Assert.That(partie.transform.GetChild(0).GetChild(0).name, Is.EqualTo("Boîte mystère"));

            partie.BoitesMystere = false;   // le menu de debug : la version du 8 décembre
            Assert.That(partie.transform.GetChild(0).GetChild(0).name, Is.EqualTo("A"), "l'objet visible, son modèle");
            Assert.That(reglages.objetsVisibles, Is.False, "le debug ne touche pas aux réglages");
        }

        [Test]
        public void LeCoupDePouceDeLaSceneLitLesCookiesPortes()
        {
            var partie = Partie(out var reglages, out var froggys);
            froggys[0].AddComponent<PorteurCookies>().Fixer(6, 1f);
            froggys[1].AddComponent<PorteurCookies>().Fixer(1, 1f);
            Assert.That(partie.Retard(1), Is.EqualTo(0f), "6 cookies : en tête");
            Assert.That(partie.Retard(2), Is.EqualTo(1f), "1 cookie : dernier");

            Assert.That(partie.CoupDePouce, Is.False, "éteint dans le jeu");
            partie.CoupDePouce = true;
            Assert.That(partie.Regles.CoupDePouce);
            Assert.That(reglages.coupDePouce, Is.False, "le debug ne touche pas aux réglages");
        }

        [Test]
        public void LeCoupDePouceDeLaSceneSuitLesEquipes()
        {
            var partie = Partie(out _, out var froggys);
            froggys[0].AddComponent<PorteurCookies>().Fixer(6, 1f);
            froggys[1].AddComponent<PorteurCookies>().Fixer(1, 1f);
            var avant = ReglesEquipes.Actuelles;
            try
            {
                ReglesEquipes.Actuelles = new ReglesEquipes(new[] { (1, 1), (2, 1) });
                Assert.That(partie.Retard(2), Is.EqualTo(0f), "son allié porte 6 cookies : pas de coup de pouce entre alliés");
            }
            finally { ReglesEquipes.Actuelles = avant; }
        }

        [Test]
        public void LesReglagesDuJeuOntDesBoitesMystereSansCoupDePouce()
        {
            var reglages = AssetDatabase.LoadAssetAtPath<ReglagesObjets>("Assets/Froggy/Postes/4_ObjetsCapacites/ReglagesObjets.asset");
            Assert.That(reglages != null);
            Assert.That(reglages.objetsVisibles, Is.False, "boîtes mystère (Florent, 9 décembre 2026)");
            Assert.That(reglages.coupDePouce, Is.False, "le coup de pouce s'essaie par le menu de debug, il n'est pas décidé");
        }

        [Test]
        public void LaPartieCompleteEtLaPartieEnLigneMontrentLaVraieBoite()
        {
            const string Boite = "Assets/Froggy/Prefabs/Objets/Boite_Mystere.prefab";
            var boite = AssetDatabase.LoadAssetAtPath<GameObject>(Boite);
            Assert.That(boite != null, Boite);

            // la partie en ligne (#128)
            var reseau = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Froggy/Prefabs/Reseau/PartieReseau.prefab");
            var objets = reseau.GetComponentInChildren<PartieObjets>(true);
            Assert.That(objets != null, "PartieReseau porte un PartieObjets");
            Assert.That(new SerializedObject(objets).FindProperty("visuel").objectReferenceValue, Is.EqualTo(boite),
                "PartieReseau : la boîte mystère du jeu, pas le cube provisoire");

            // la partie complète, lue dans son fichier (sans ouvrir la scène)
            string guid = AssetDatabase.AssetPathToGUID(Boite);
            string texte = System.IO.File.ReadAllText("Assets/Froggy/Scenes/Partie_JardinJaponais.unity");
            int composant = texte.IndexOf("Froggy.Objets.PartieObjets", System.StringComparison.Ordinal);
            Assert.That(composant, Is.GreaterThan(0));
            int ligne = texte.IndexOf("visuel:", composant, System.StringComparison.Ordinal);
            string visuel = texte.Substring(ligne, texte.IndexOf('\n', ligne) - ligne);
            Assert.That(visuel, Does.Contain(guid), "Partie_JardinJaponais : la boîte mystère du jeu, pas le cube provisoire");
        }

        /// <summary>Une partie d'objets dans une scène d'aperçu : un repère, deux Froggy, deux objets A et B.</summary>
        private PartieObjets Partie(out ReglagesObjets reglages, out GameObject[] froggys)
        {
            var modele = new GameObject("Modèle"); aDetruire.Add(modele);
            var a = ScriptableObject.CreateInstance<FicheObjet>(); a.nom = "A"; a.modele = modele; aDetruire.Add(a);
            var b = ScriptableObject.CreateInstance<FicheObjet>(); b.nom = "B"; b.modele = modele; b.poids = 0f; aDetruire.Add(b);
            reglages = ScriptableObject.CreateInstance<ReglagesObjets>(); aDetruire.Add(reglages);
            reglages.objets.Add(a); reglages.objets.Add(b);
            reglages.graine = 4;
            scene = EditorSceneManager.NewPreviewScene();
            var repere = Nouveau("Repère", Vector3.zero).AddComponent<RepereArene>();
            repere.sorte = RepereArene.Sorte.Boite;
            froggys = new[] { Nouveau("Froggy 1", new Vector3(50f, 0f, 0f)), Nouveau("Froggy 2", new Vector3(60f, 0f, 0f)) };
            var partie = Nouveau("Partie", Vector3.zero).AddComponent<PartieObjets>();
            partie.Regler(reglages);
            partie.Demarrer(new[] { repere }, froggys, garderOrdre: true);
            return partie;
        }

        private GameObject Nouveau(string nom, Vector3 position)
        {
            var go = new GameObject(nom);
            SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = position;
            return go;
        }
    }
}
