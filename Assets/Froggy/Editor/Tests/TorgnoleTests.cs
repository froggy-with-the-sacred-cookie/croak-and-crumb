using System.Collections.Generic;
using Froggy.Arene;
using Froggy.Personnages;
using Froggy.Regles;
using Froggy.Socle;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Torgnole (P4-10). Les règles seules (ReglesTorgnole) : cône et portée, la cible la plus proche, 5 s de recharge, coup
    /// raté compris, 2 s seulement après un raté de près (11 décembre 2026). Puis dans une scène (PartieTorgnoles) : le joueur proche lâche un cookie et recule, on ne refrappe pas
    /// avant 5 s, un joueur intouchable ne lâche rien, et rien ne se passe partie arrêtée.
    /// </summary>
    public class TorgnoleTests
    {
        private const float Dt = 1f / 50f;
        private readonly List<Object> aDetruire = new List<Object>();
        private Scene scene;
        private bool torgnoleAvant;

        // la bascule Froggy ▸ Personnages ▸ Torgnole (avant) de cet éditeur : la nouvelle torgnole le temps du test
        [SetUp]
        public void Preparer()
        {
            torgnoleAvant = VersionGestes.TorgnoleAvant;
            VersionGestes.TorgnoleAvant = false;
        }

        [TearDown]
        public void Ranger()
        {
            VersionGestes.TorgnoleAvant = torgnoleAvant;
            if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
            foreach (var o in aDetruire) if (o != null) Object.DestroyImmediate(o);
            aDetruire.Clear();
            ReglesEquipes.Actuelles = null;
        }

        private static ReglesTorgnole Regles() => new ReglesTorgnole(5f, 1.6f, 60f, 1.2f);

        private static List<(int, Vector3)> Autres(params (int, Vector3)[] a) => new List<(int, Vector3)>(a);

        [Test]
        public void LeCoupToucheDevantEtAPortee()
        {
            var regles = Regles();
            Vector3 avant = Vector3.forward;
            Assert.That(regles.Cible(1, Vector3.zero, avant, Autres((2, new Vector3(0f, 0f, 1.5f)))), Is.EqualTo(2), "devant, à 1,5 m");
            Assert.That(regles.Cible(1, Vector3.zero, avant, Autres((2, new Vector3(0f, 0f, 1.7f)))), Is.EqualTo(ReglesTorgnole.Personne), "trop loin");
            Assert.That(regles.Cible(1, Vector3.zero, avant, Autres((2, new Vector3(0f, 0f, -1f)))), Is.EqualTo(ReglesTorgnole.Personne), "derrière");
            Assert.That(regles.Cible(1, Vector3.zero, avant, Autres((2, new Vector3(1f, 0f, 0.2f)))), Is.EqualTo(ReglesTorgnole.Personne), "trop sur le côté");
            Assert.That(regles.Cible(1, Vector3.zero, avant, Autres((2, new Vector3(0f, 2f, 1f)))), Is.EqualTo(ReglesTorgnole.Personne), "un étage au-dessus");
            Assert.That(regles.Cible(1, Vector3.zero, avant, Autres((2, new Vector3(0.5f, 0f, 1.4f)), (3, new Vector3(0f, 0f, 0.9f)))),
                Is.EqualTo(3), "le plus proche des deux");
        }

        [Test]
        public void CinqSecondesAvantDeRefrapperMemeApresUnCoupRate()
        {
            var regles = Regles();
            var personne = Autres();
            Assert.That(regles.Frapper(1, Vector3.zero, Vector3.forward, personne, out int cible), Is.True, "le premier coup part");
            Assert.That(cible, Is.EqualTo(ReglesTorgnole.Personne), "dans le vide");
            for (int i = 0; i < 249; i++) regles.Pas(Dt);   // 4,98 s
            Assert.That(regles.Frapper(1, Vector3.zero, Vector3.forward, personne, out _), Is.False, "P4-10 : pas avant 5 s");
            Assert.That(regles.Frapper(2, Vector3.zero, Vector3.forward, personne, out _), Is.True, "chacun sa recharge");
            regles.Pas(Dt);
            regles.Pas(Dt);
            Assert.That(regles.Frapper(1, Vector3.zero, Vector3.forward, personne, out _), Is.True, "5 s après : de nouveau");
        }

        [Test]
        public void UnCoupRecuDeLHoteRechargeLeFrappeur()
        {
            var regles = Regles();
            regles.Recharger(2);
            Assert.That(regles.Reste(2), Is.EqualTo(5f), "#128 : la recharge du frappeur commence chez les autres joueurs");
            Assert.That(regles.Prete(1), Is.True, "les autres restent prêts");
            for (int i = 0; i < 249; i++) regles.Pas(Dt);   // 4,98 s
            Assert.That(regles.Prete(2), Is.False, "pas avant 5 s");
            regles.Pas(Dt);
            regles.Pas(Dt);
            Assert.That(regles.Prete(2), Is.True, "5 s après : prête");
        }

        // le raté de près (Florent, 11 décembre 2026) : 2 s au lieu de 5 si une rivale était à moins de 3 m
        private static ReglesTorgnole ReglesRateDePres() => new ReglesTorgnole(5f, 1.6f, 60f, 1.2f, 2f, 3f);

        [Test]
        public void UnCoupRateDePresRechargeEnDeuxSecondes()
        {
            var regles = ReglesRateDePres();
            var rivale = Autres((2, new Vector3(0f, 0f, 2.5f)));   // devant, hors de portée (1,6 m) mais à 2,5 m
            Assert.That(regles.Frapper(1, Vector3.zero, Vector3.forward, rivale, out int cible), Is.True);
            Assert.That(cible, Is.EqualTo(ReglesTorgnole.Personne), "raté");
            Assert.That(regles.Reste(1), Is.EqualTo(2f), "raté de près : 2 s");
            Assert.That(regles.DureeRechargeDe(1), Is.EqualTo(2f), "la jauge du HUD suit");
            for (int i = 0; i < 99; i++) regles.Pas(Dt);   // 1,98 s
            Assert.That(regles.Prete(1), Is.False, "pas avant 2 s");
            regles.Pas(Dt);
            regles.Pas(Dt);
            Assert.That(regles.Prete(1), Is.True, "2 s après : de nouveau");
        }

        [Test]
        public void UnCoupRateDansLeDosDUneRivaleCompteAussi()
        {
            var regles = ReglesRateDePres();
            Assert.That(regles.Frapper(1, Vector3.zero, Vector3.forward, Autres((2, new Vector3(0f, 0f, -1f))), out int cible), Is.True);
            Assert.That(cible, Is.EqualTo(ReglesTorgnole.Personne), "derrière : raté");
            Assert.That(regles.Reste(1), Is.EqualTo(2f), "elle était tout près : 2 s");
        }

        [Test]
        public void UnCoupRateLoinDeToutGardeSesCinqSecondes()
        {
            var regles = ReglesRateDePres();
            regles.Frapper(1, Vector3.zero, Vector3.forward, Autres((2, new Vector3(0f, 0f, 3.5f))), out _);
            Assert.That(regles.Reste(1), Is.EqualTo(5f), "rivale à 3,5 m : pas de près");
            regles.Frapper(2, Vector3.zero, Vector3.forward, Autres((3, new Vector3(1f, 2f, 1f))), out _);
            Assert.That(regles.Reste(2), Is.EqualTo(5f), "un étage au-dessus : pas de près");
            regles.Frapper(3, Vector3.zero, Vector3.forward, Autres(), out _);
            Assert.That(regles.Reste(3), Is.EqualTo(5f), "personne : 5 s");
            Assert.That(regles.DureeRechargeDe(3), Is.EqualTo(5f));
        }

        [Test]
        public void UnCoupQuiToucheGardeSesCinqSecondes()
        {
            var regles = ReglesRateDePres();
            regles.Frapper(1, Vector3.zero, Vector3.forward, Autres((2, new Vector3(0f, 0f, 1f))), out int cible);
            Assert.That(cible, Is.EqualTo(2));
            Assert.That(regles.Reste(1), Is.EqualTo(5f), "touché : la recharge entière");
            Assert.That(regles.DureeRechargeDe(1), Is.EqualTo(5f));
        }

        [Test]
        public void SansDistanceDePresCestCommeAvant()
        {
            var regles = new ReglesTorgnole(5f, 1.6f, 60f, 1.2f, 2f, 0f);
            regles.Frapper(1, Vector3.zero, Vector3.forward, Autres((2, new Vector3(0f, 0f, -1f))), out _);
            Assert.That(regles.Reste(1), Is.EqualTo(5f), "distance 0 : 5 s même raté de près");
            Assert.That(new ReglesTorgnole(5f, 1.6f, 60f, 1.2f, 9f, 3f).DureeRechargeRateDePres, Is.EqualTo(5f),
                "la recharge courte ne dépasse jamais la recharge entière");
        }

        [Test]
        public void LesReglagesDonnentDeuxSecondesAMoinsDeTroisMetres()
        {
            var reglages = ScriptableObject.CreateInstance<ReglagesTorgnole>();
            aDetruire.Add(reglages);
            Assert.That(reglages.rechargeRateDePres, Is.EqualTo(2f));
            Assert.That(reglages.distanceRateDePres, Is.EqualTo(3f));
            var depot = UnityEditor.AssetDatabase.LoadAssetAtPath<ReglagesTorgnole>(
                "Assets/Froggy/Postes/4_ObjetsCapacites/ReglagesTorgnole.asset");
            Assert.That(depot, Is.Not.Null);
            Assert.That(depot.rechargeRateDePres, Is.EqualTo(2f), "les réglages du jeu");
            Assert.That(depot.distanceRateDePres, Is.EqualTo(3f));
        }

        [Test]
        public void DansUneSceneUnAllieDePresNeComptePas()
        {
            ReglesEquipes.Actuelles = ReglesEquipes.Former(ModeDeJeu.DeuxContreDeux);
            var reglagesCookies = ScriptableObject.CreateInstance<ReglagesCookies>();
            var reglages = ScriptableObject.CreateInstance<ReglagesTorgnole>();
            aDetruire.Add(reglagesCookies);
            aDetruire.Add(reglages);
            scene = EditorSceneManager.NewPreviewScene();
            var frappeur = Porteur("Froggy 1", new Vector3(0f, 0.5f, 0f), 1);   // tournée vers +z
            var allie = Porteur("Allié 2", new Vector3(0f, 0.5f, -1f), 2);       // derrière, tout près
            var adversaire = Porteur("Adversaire 3", new Vector3(20f, 0.5f, 0f), 3);
            var cookies = Objet("Cookies", Vector3.zero).AddComponent<PartieCookies>();
            cookies.Regler(reglagesCookies);
            cookies.DemarrerNumerotes(new RepereArene[0], new[] { frappeur, allie, adversaire });
            var torgnoles = Objet("Torgnoles", Vector3.zero).AddComponent<PartieTorgnoles>();
            torgnoles.Regler(reglages, cookies);

            Assert.That(torgnoles.Frapper(frappeur), Is.Null, "raté");
            Assert.That(torgnoles.Regles.Reste(1), Is.EqualTo(5f), "seule l'alliée était près : 5 s");

            for (int i = 0; i < 251; i++) torgnoles.Pas(Dt);
            adversaire.transform.position = new Vector3(2f, 0.5f, 0f);   // la rivale à 2 m, sur le côté
            Assert.That(torgnoles.Frapper(frappeur), Is.Null, "raté");
            Assert.That(torgnoles.Regles.Reste(1), Is.EqualTo(2f), "la rivale était près : 2 s");
        }

        [Test]
        public void EnReseauLeCoupRecuRateDePresRechargeEnDeuxSecondes()
        {
            var reglagesCookies = ScriptableObject.CreateInstance<ReglagesCookies>();
            var reglages = ScriptableObject.CreateInstance<ReglagesTorgnole>();
            aDetruire.Add(reglagesCookies);
            aDetruire.Add(reglages);
            scene = EditorSceneManager.NewPreviewScene();
            var frappeur = Porteur("Froggy 1", new Vector3(0f, 0.5f, 0f), 1);
            var rivale = Porteur("Rivale 2", new Vector3(0f, 0.5f, -1f), 2);
            var cookies = Objet("Cookies", Vector3.zero).AddComponent<PartieCookies>();
            cookies.Regler(reglagesCookies);
            cookies.DemarrerNumerotes(new RepereArene[0], new[] { frappeur, rivale });
            var torgnoles = Objet("Torgnoles", Vector3.zero).AddComponent<PartieTorgnoles>();
            torgnoles.Regler(reglages, cookies);

            torgnoles.RechargerApresCoupRecu(frappeur, false);
            Assert.That(torgnoles.Regles.Reste(1), Is.EqualTo(2f), "#128 : raté de près, chez un joueur qui n'est pas l'hôte");
            torgnoles.RechargerApresCoupRecu(rivale, true);
            Assert.That(torgnoles.Regles.Reste(2), Is.EqualTo(5f), "touché : 5 s");
        }

        [Test]
        public void LaRechargeDesReglagesEstCelleDeLaCarte()
        {
            var reglages = ScriptableObject.CreateInstance<ReglagesTorgnole>();
            aDetruire.Add(reglages);
            Assert.That(reglages.recharge, Is.EqualTo(5f), "P4-10 : 5 s de recharge");
        }

        [Test]
        public void DansUneSceneLeJoueurProcheLacheUnCookie()
        {
            var reglagesCookies = ScriptableObject.CreateInstance<ReglagesCookies>();
            var reglages = ScriptableObject.CreateInstance<ReglagesTorgnole>();
            aDetruire.Add(reglagesCookies);
            aDetruire.Add(reglages);
            scene = EditorSceneManager.NewPreviewScene();

            var cookie = Objet("Cookie", new Vector3(5f, 0f, 1f)).AddComponent<RepereArene>();
            cookie.sorte = RepereArene.Sorte.Cookie;
            var froggy = Objet("Froggy", new Vector3(0f, 0.5f, 0f));   // tournée vers +z
            var cible = Objet("Cible", new Vector3(5f, 0.5f, 1f));     // sur le cookie
            var corps = cible.AddComponent<Rigidbody>();
            var cookies = Objet("Cookies", Vector3.zero).AddComponent<PartieCookies>();
            cookies.Regler(reglagesCookies);
            cookies.Demarrer(new[] { cookie }, new[] { froggy, cible });
            var torgnoles = Objet("Torgnoles", Vector3.zero).AddComponent<PartieTorgnoles>();
            torgnoles.Regler(reglages, cookies);
            var frappeur = froggy.GetComponent<PorteurCookies>();
            var touche = cible.GetComponent<PorteurCookies>();

            cookies.Pas(Dt);
            Assert.That(touche.Nombre, Is.EqualTo(1), "la cible a ramassé le cookie");
            cible.transform.position = new Vector3(0f, 0.5f, 1.2f);   // elle passe devant Froggy

            var recus = new List<EvenementPartie>();
            System.Action<EvenementPartie> ecoute = e => { if (e.Type == TypeEvenement.CoupDonne) recus.Add(e); };
            EvenementsPartie.Emis += ecoute;
            try
            {
                Assert.That(torgnoles.Frapper(frappeur), Is.SameAs(touche));
                Assert.That(touche.Nombre, Is.EqualTo(0), "P4-10 : le joueur touché lâche un cookie (la règle, à l'appui)");
                Assert.That(corps.linearVelocity.sqrMagnitude, Is.LessThan(1e-4f), "la main n'a pas encore touché : pas de recul");
                Assert.That(torgnoles.ReculsEnAttente, Is.EqualTo(1));
                float attente = ReglesImpact.Recul(false);
                int pas = 0;
                for (; pas * Dt < attente - 1e-4f; pas++)
                {
                    Assert.That(corps.linearVelocity.sqrMagnitude, Is.LessThan(1e-4f), $"{pas * Dt:0.00} s : pas avant le contact et le gel");
                    torgnoles.Pas(Dt);
                }
                Assert.That(corps.linearVelocity.z, Is.GreaterThan(1f), "puis il recule, à l'opposé du frappeur");
                Assert.That(torgnoles.ReculsEnAttente, Is.EqualTo(0));
                Assert.That(recus.Count, Is.EqualTo(1));
                Assert.That(recus[0].Auteur, Is.SameAs(froggy));
                Assert.That(recus[0].Objet, Is.SameAs(cible));

                Assert.That(torgnoles.Frapper(frappeur), Is.Null, "pas de second coup tout de suite");
                Assert.That(recus.Count, Is.EqualTo(1));

                for (int i = pas; i < 251; i++) torgnoles.Pas(Dt);   // 5,02 s
                touche.Intouchable = true;
                int avant = cookies.Regles.Portes(touche.Joueur);
                Assert.That(torgnoles.Frapper(frappeur), Is.SameAs(touche), "le coup part");
                Assert.That(cookies.Regles.Portes(touche.Joueur), Is.EqualTo(avant), "intouchable : rien lâché");

                for (int i = 0; i < 251; i++) torgnoles.Pas(Dt);
                cookies.EnPause = true;   // compte à rebours ou partie finie
                Assert.That(torgnoles.Frapper(frappeur), Is.Null, "partie arrêtée : pas de coup");
                Assert.That(recus.Count, Is.EqualTo(2));
            }
            finally { EvenementsPartie.Emis -= ecoute; }
        }

        [Test]
        public void LaTorgnoleDAvantReculeTouteDeSuite()
        {
            VersionGestes.TorgnoleAvant = true;   // Froggy ▸ Personnages ▸ Torgnole (avant) : tout à l'appui, comme avant
            var reglagesCookies = ScriptableObject.CreateInstance<ReglagesCookies>();
            var reglages = ScriptableObject.CreateInstance<ReglagesTorgnole>();
            aDetruire.Add(reglagesCookies);
            aDetruire.Add(reglages);
            scene = EditorSceneManager.NewPreviewScene();
            var froggy = Objet("Froggy", new Vector3(0f, 0.5f, 0f));
            var cible = Objet("Cible", new Vector3(0f, 0.5f, 1.2f));
            var corps = cible.AddComponent<Rigidbody>();
            var cookies = Objet("Cookies", Vector3.zero).AddComponent<PartieCookies>();
            cookies.Regler(reglagesCookies);
            cookies.Demarrer(new RepereArene[0], new[] { froggy, cible });
            var torgnoles = Objet("Torgnoles", Vector3.zero).AddComponent<PartieTorgnoles>();
            torgnoles.Regler(reglages, cookies);
            Assert.That(torgnoles.Frapper(froggy.GetComponent<PorteurCookies>()), Is.SameAs(cible.GetComponent<PorteurCookies>()));
            Assert.That(corps.linearVelocity.z, Is.GreaterThan(1f), "recul tout de suite");
            Assert.That(torgnoles.ReculsEnAttente, Is.EqualTo(0));
        }

        [Test]
        public void UneCibleTombeeEntreLAppuiEtLeContactNeReculePas()
        {
            var reglagesCookies = ScriptableObject.CreateInstance<ReglagesCookies>();
            var reglages = ScriptableObject.CreateInstance<ReglagesTorgnole>();
            aDetruire.Add(reglagesCookies);
            aDetruire.Add(reglages);
            scene = EditorSceneManager.NewPreviewScene();
            var froggy = Objet("Froggy", new Vector3(0f, 0.5f, 0f));
            var cible = Objet("Cible", new Vector3(0f, 0.5f, 1.2f));
            var corps = cible.AddComponent<Rigidbody>();
            var cookies = Objet("Cookies", Vector3.zero).AddComponent<PartieCookies>();
            cookies.Regler(reglagesCookies);
            cookies.Demarrer(new RepereArene[0], new[] { froggy, cible });
            var torgnoles = Objet("Torgnoles", Vector3.zero).AddComponent<PartieTorgnoles>();
            torgnoles.Regler(reglages, cookies);
            var touche = cible.GetComponent<PorteurCookies>();
            Assert.That(torgnoles.Frapper(froggy.GetComponent<PorteurCookies>()), Is.SameAs(touche));
            touche.Intouchable = true;   // tombée à l'eau, réapparue ailleurs
            for (int i = 0; i < 30; i++) torgnoles.Pas(Dt);
            Assert.That(corps.linearVelocity.sqrMagnitude, Is.LessThan(1e-4f));
            Assert.That(torgnoles.ReculsEnAttente, Is.EqualTo(0));
        }

        [Test]
        public void PasDeTorgnoleEntreAllies()
        {
            ReglesEquipes.Actuelles = ReglesEquipes.Former(ModeDeJeu.DeuxContreDeux);
            var reglagesCookies = ScriptableObject.CreateInstance<ReglagesCookies>();
            var reglages = ScriptableObject.CreateInstance<ReglagesTorgnole>();
            aDetruire.Add(reglagesCookies);
            aDetruire.Add(reglages);
            scene = EditorSceneManager.NewPreviewScene();

            var cookie = Objet("Cookie", new Vector3(5f, 0f, 1f)).AddComponent<RepereArene>();
            cookie.sorte = RepereArene.Sorte.Cookie;
            var frappeur = Porteur("Froggy 1", new Vector3(0f, 0.5f, 0f), 1);   // tournée vers +z
            var allie = Porteur("Allié 2", new Vector3(5f, 0.5f, 1f), 2);       // sur le cookie
            var adversaire = Porteur("Adversaire 3", new Vector3(-5f, 0.5f, 0f), 3);
            var cookies = Objet("Cookies", Vector3.zero).AddComponent<PartieCookies>();
            cookies.Regler(reglagesCookies);
            cookies.DemarrerNumerotes(new[] { cookie }, new[] { frappeur, allie, adversaire });
            var torgnoles = Objet("Torgnoles", Vector3.zero).AddComponent<PartieTorgnoles>();
            torgnoles.Regler(reglages, cookies);

            cookies.Pas(Dt);
            Assert.That(allie.Nombre, Is.EqualTo(1), "l'allié a ramassé le cookie");
            allie.transform.position = new Vector3(0f, 0.5f, 0.8f);         // le plus proche, dans le cône
            adversaire.transform.position = new Vector3(0.4f, 0.5f, 1.4f);  // plus loin, à portée

            Assert.That(torgnoles.Frapper(frappeur), Is.SameAs(adversaire), "le coup passe l'allié et touche l'adversaire");
            Assert.That(allie.Nombre, Is.EqualTo(1), "l'allié garde son cookie");
        }

        private PorteurCookies Porteur(string nom, Vector3 position, int numero)
        {
            var p = Objet(nom, position).AddComponent<PorteurCookies>();
            p.Numeroter(numero);
            return p;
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
