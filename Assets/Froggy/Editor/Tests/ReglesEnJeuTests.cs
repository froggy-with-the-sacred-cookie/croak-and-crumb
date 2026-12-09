using System.Collections.Generic;
using Froggy.Arene;
using Froggy.Interface;
using Froggy.Regles;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Les propositions d'équilibrage branchées dans le jeu (Docs/Equilibrage), à essayer entre humains : le cookie sacré
    /// qui vaut des cookies au lieu de faire gagner d'office (ReglesPartie, HUD), et le cookie frappé qui tombe vers le
    /// frappeur (PartieTorgnoles). Par défaut, le jeu garde la règle V1 de Notion.
    /// </summary>
    public class ReglesEnJeuTests
    {
        private const int P = ReglesPartie.Personne;
        private readonly List<Object> aDetruire = new List<Object>();
        private Scene scene;

        [TearDown]
        public void Ranger()
        {
            if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
            foreach (var o in aDetruire) if (o != null) Object.DestroyImmediate(o);
            aDetruire.Clear();
        }

        private static List<(int, int)> Scores(params (int, int)[] s) => new List<(int, int)>(s);

        [Test]
        public void AvecLaRegleV1LePorteurDuSacreGagneToujours()
        {
            Assert.That(ReglesPartie.EnTete(Scores((1, 9), (2, 0)), 2, 0, out bool egalite), Is.EqualTo(2));
            Assert.That(egalite, Is.False);
            Assert.That(new ReglesPartie(3f, 180f).ValeurSacre, Is.EqualTo(0), "par défaut : la règle de Notion");
        }

        [Test]
        public void UnSacreACinqCompteCinqCookies()
        {
            Assert.That(ReglesPartie.EnTete(Scores((1, 6), (2, 0)), 2, 5, out bool egalite), Is.EqualTo(1), "6 cookies battent le sacré seul");
            Assert.That(egalite, Is.False);
            Assert.That(ReglesPartie.EnTete(Scores((1, 4), (2, 0)), 2, 5, out egalite), Is.EqualTo(2), "le sacré bat 4 cookies");
            ReglesPartie.EnTete(Scores((1, 5), (2, 0)), 2, 5, out egalite);
            Assert.That(egalite, Is.True, "5 contre le sacré seul : égalité, donc prolongation");
            Assert.That(ReglesPartie.Points(3, true, 5), Is.EqualTo(8));
            Assert.That(ReglesPartie.Points(3, true, 0), Is.EqualTo(3), "règle V1 : le sacré ne compte pas en points");
        }

        [Test]
        public void LaPartieSeTrancheAuxPoints()
        {
            var regles = new ReglesPartie(0f, 10f, 5);
            regles.Lancer();
            regles.Pas(0.01f, Scores((1, 6), (2, 2)), 2);
            regles.Pas(10f, Scores((1, 6), (2, 2)), 2);
            Assert.That(regles.Phase, Is.EqualTo(Phase.Finie));
            Assert.That(regles.Gagnant, Is.EqualTo(2), "2 cookies + le sacré (5) = 7 points, contre 6");

            regles = new ReglesPartie(0f, 10f, 5);
            regles.Lancer();
            regles.Pas(0.01f, Scores((1, 8), (2, 2)), 2);
            regles.Pas(10f, Scores((1, 8), (2, 2)), 2);
            Assert.That(regles.Gagnant, Is.EqualTo(1), "8 cookies battent 2 + le sacré");
        }

        [Test]
        public void LeHudCompteLeSacreQuandIlVautDesCookies()
        {
            var e = new EtatHud { Local = 1, Phase = Phase.EnJeu, Reste = 30f, Sacre = EtatCookieSacre.Porte, PorteurSacre = 2, ValeurSacre = 5 };
            e.Joueurs.Add(new JoueurHud { Joueur = 1, Cookies = 4 });
            e.Joueurs.Add(new JoueurHud { Joueur = 2, Cookies = 1 });
            Assert.That(ContenuHud.EnTete(e), Is.EqualTo(2), "1 + 5 = 6 points, contre 4");
            Assert.That(ContenuHud.Points(e, 2), Is.EqualTo(6));
            Assert.That(ContenuHud.Points(e, 1), Is.EqualTo(4));
            StringAssert.Contains("(+5)", ContenuHud.CookieSacre(e));

            e.Phase = Phase.Finie;
            e.Gagnant = 2;
            Assert.That(ContenuHud.GagneParLeSacre(e), Is.True);
            Assert.That(ContenuHud.Fin(e).raison, Is.EqualTo("avec 1 cookie et le cookie sacré (+5)"));

            e.ValeurSacre = 0;
            Assert.That(ContenuHud.Fin(e).raison, Is.EqualTo("avec le cookie sacré"), "règle V1 : la phrase d'avant");
            Assert.That(ContenuHud.Points(e, 2), Is.EqualTo(1), "règle V1 : le score affiché reste les cookies");
        }

        [Test]
        public void LeCookieFrappeTombeVersLeFrappeurSiOnLeVeut()
        {
            Assert.That(ChuteApresUnCoup(versFrappeur: false).z, Is.GreaterThan(2f), "comme avant : derrière la cible");
            Assert.That(ChuteApresUnCoup(versFrappeur: true).z, Is.LessThan(0.5f), "proposition B : du côté du frappeur");
        }

        [Test]
        public void LeJeuEstLivreAvecLaRegleDeNotion()
        {
            Assert.That(ReglesEnJeu.Est(ReglesEnJeu.Actuel), Is.True,
                "Les réglages de la partie complète doivent rester sur la règle V1 tant que l'équipe n'a pas tranché " +
                "(menu Froggy ▸ Équilibrage ▸ Règles en jeu : jeu actuel). Si elle a choisi, corriger ce test.");
        }

        // un joueur ramasse un cookie, passe devant Froggy, prend une torgnole : où tombe le cookie ?
        private Vector3 ChuteApresUnCoup(bool versFrappeur)
        {
            var reglagesCookies = ScriptableObject.CreateInstance<ReglagesCookies>();
            var reglages = ScriptableObject.CreateInstance<ReglagesTorgnole>();
            reglages.lacherVersFrappeur = versFrappeur;
            aDetruire.Add(reglagesCookies);
            aDetruire.Add(reglages);
            if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
            scene = EditorSceneManager.NewPreviewScene();

            var cookie = Objet("Cookie", new Vector3(5f, 0f, 1f)).AddComponent<RepereArene>();
            cookie.sorte = RepereArene.Sorte.Cookie;
            var froggy = Objet("Froggy", new Vector3(0f, 0.5f, 0f));   // tournée vers +z
            var cible = Objet("Cible", new Vector3(5f, 0.5f, 1f));     // sur le cookie
            cible.AddComponent<Rigidbody>();
            var cookies = Objet("Cookies", Vector3.zero).AddComponent<PartieCookies>();
            cookies.Regler(reglagesCookies);
            cookies.Demarrer(new[] { cookie }, new[] { froggy, cible });
            var torgnoles = Objet("Torgnoles", Vector3.zero).AddComponent<PartieTorgnoles>();
            torgnoles.Regler(reglages, cookies);

            cookies.Pas(1f / 50f);
            Assert.That(cible.GetComponent<PorteurCookies>().Nombre, Is.EqualTo(1), "la cible a ramassé le cookie");
            cible.transform.position = new Vector3(0f, 0.5f, 1.2f);   // elle passe devant Froggy
            Assert.That(torgnoles.Frapper(froggy.GetComponent<PorteurCookies>()), Is.Not.Null, "le coup touche");
            Assert.That(cookies.Regles.NombreAuSol, Is.EqualTo(1), "un cookie lâché");
            return cookies.Regles.CookieAuSol(0).position;
        }

        private GameObject Objet(string nom, Vector3 position)
        {
            var go = new GameObject(nom);
            SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = position;
            return go;
        }
    }
}
