using System.Collections.Generic;
using System.Linq;
using Froggy.Objets;
using Froggy.Personnages;
using Froggy.Regles;
using Froggy.Socle;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Les gestes de partie (P7-04, P7-08) : qui joue quoi à chaque événement, le gel et les poses de fin tenues, la pile
    /// de cookies sur la tête (choix de Florent du 11 décembre 2026), le gabarit du cookie porté, le geste des objets et
    /// la couche « haut du corps » du contrôleur de Froggy P. Sans animateur : on lit le dernier geste demandé.
    /// </summary>
    public class GestesPartieTests
    {
        private readonly List<Object> aDetruire = new List<Object>();
        private bool torgnoleAvant;

        // la bascule Froggy ▸ Personnages ▸ Torgnole (avant) de cet éditeur : la nouvelle torgnole le temps du test
        [SetUp]
        public void Preparer()
        {
            torgnoleAvant = VersionGestes.TorgnoleAvant;
            VersionGestes.TorgnoleAvant = false;
            Impacts.Oublier();
        }

        [TearDown]
        public void Ranger()
        {
            VersionGestes.TorgnoleAvant = torgnoleAvant;
            Impacts.Oublier();
            foreach (var vol in Object.FindObjectsByType<CookieEnVol>()) aDetruire.Add(vol.gameObject);
            foreach (var o in aDetruire) if (o != null) Object.DestroyImmediate(o);
            aDetruire.Clear();
            ReglesEquipes.Actuelles = null;
        }

        private GestesFroggy Froggy(string nom, int joueur = 0)
        {
            var go = new GameObject(nom);
            aDetruire.Add(go);
            var p = go.AddComponent<PorteurCookies>();
            if (joueur != 0) p.Numeroter(joueur);
            return go.AddComponent<GestesFroggy>();
        }

        private GestesPartie Partie()
        {
            var go = new GameObject("Gestes (test)");
            aDetruire.Add(go);
            return go.AddComponent<GestesPartie>();
        }

        // ── les règles ──

        [Test]
        public void ToujoursCourirDesQuElleBouge()
        {
            // décision de Florent du 11 décembre 2026 : « c'est une course donc il doit courir »
            Assert.That(ReglesGestes.VitesseAnimee(0f, true), Is.EqualTo(0f), "immobile : le repos");
            Assert.That(ReglesGestes.VitesseAnimee(0.3f, true), Is.EqualTo(0f), "un glissement n'est pas un pas");
            foreach (float v in new[] { 0.6f, 3.9f, 6f })   // recul (6 × 0,65), course
                Assert.That(ReglesGestes.VitesseAnimee(v, true), Is.EqualTo(ReglesGestes.SeuilCourse), v + " m/s : la course pleine");
            Assert.That(ReglesGestes.VitesseAnimee(9f, true), Is.EqualTo(9f), "plus vite (pluie, dash) : inchangé");
            Assert.That(ReglesGestes.VitesseAnimee(3.9f, false), Is.EqualTo(3.9f), "la marche d'avant : telle quelle");
        }

        [Test]
        public void LeSeuilDeCourseEstAuDessusDeLaCourseDuJeu()
        {
            // sans « toujours courir », Froggy à 6 m/s mélangeait un quart de marche : la raison de la règle
            var reglages = AssetDatabase.LoadAssetAtPath<Froggy.Template.TemplateMovementSettings>(
                "Assets/Froggy/Joueur/Settings/TemplateMovementSettings.asset");
            Assert.That(reglages, Is.Not.Null);
            Assert.That(ReglesGestes.VitesseAnimee(reglages.moveSpeed, true), Is.GreaterThanOrEqualTo(ReglesGestes.SeuilCourse));
        }

        [Test]
        public void LAttenteArriveEntreSixEtDixSecondesSansSynchronisme()
        {
            var delais = new HashSet<float>();
            for (int graine = 0; graine < 20; graine++)
                for (int fois = 0; fois < 3; fois++)
                {
                    float d = ReglesGestes.DelaiAttente(graine * 7919, fois);
                    Assert.That(d, Is.InRange(6f, 10f));
                    Assert.That(ReglesGestes.DelaiAttente(graine * 7919, fois), Is.EqualTo(d), "stable");
                    delais.Add(d);
                }
            Assert.That(delais.Count, Is.GreaterThan(40), "des Froggy immobiles ensemble ne l'ont pas en même temps");
        }

        [Test]
        public void LAttenteNeVientQuAuRepos()
        {
            string dep = ReglesGestes.Deplacement;
            Assert.That(ReglesGestes.AuRepos(dep, 0f, false, false, false, 0), Is.True);
            Assert.That(ReglesGestes.AuRepos(dep, 2f, false, false, false, 0), Is.False, "elle bouge");
            Assert.That(ReglesGestes.AuRepos(ReglesGestes.Touche, 0f, false, false, false, 0), Is.False, "un geste");
            Assert.That(ReglesGestes.AuRepos(dep, 0f, true, false, false, 0), Is.False, "dans l'eau");
            Assert.That(ReglesGestes.AuRepos(dep, 0f, false, true, false, 0), Is.False, "gelée");
            Assert.That(ReglesGestes.AuRepos(dep, 0f, false, false, true, 0), Is.False, "fin de partie");
            Assert.That(ReglesGestes.AuRepos(dep, 0f, false, false, false, 2), Is.False, "les bras tiennent la pile");
            Assert.That(ReglesGestes.AuRepos(null, 0f, false, false, false, 0), Is.False, "sans modèle animé");
        }

        [Test]
        public void LaPileMonteAvecLesCookiesJusquaCinq()
        {
            Assert.That(ReglesGestes.CookiesSurLaTete(0), Is.EqualTo(0));
            Assert.That(ReglesGestes.CookiesSurLaTete(3), Is.EqualTo(3));
            Assert.That(ReglesGestes.CookiesSurLaTete(9), Is.EqualTo(ReglesGestes.PileMax));
            Assert.That(ReglesGestes.CookiesSurLaTete(-2), Is.EqualTo(0));
        }

        [Test]
        public void LesBrasPortentSeulementQuandRienNeLesOccupe()
        {
            Assert.That(ReglesGestes.PoidsHautDuCorps(true, false, false), Is.EqualTo(1f));
            Assert.That(ReglesGestes.PoidsHautDuCorps(false, false, false), Is.EqualTo(0f), "rien à porter");
            Assert.That(ReglesGestes.PoidsHautDuCorps(true, true, false), Is.EqualTo(0f), "elle nage avec les bras");
            Assert.That(ReglesGestes.PoidsHautDuCorps(true, false, true), Is.EqualTo(0f), "la torgnole se voit en entier");
        }

        [Test]
        public void LaPileVarieSansBougerDUneImageALAutre()
        {
            var a = ReglesGestes.PlaceDansLaPile(7, 2);
            Assert.That(ReglesGestes.PlaceDansLaPile(7, 2), Is.EqualTo(a), "même graine, même place");
            Assert.That(ReglesGestes.PlaceDansLaPile(8, 2), Is.Not.EqualTo(a), "une autre Froggy, une autre pile");
            for (int i = 0; i < ReglesGestes.PileMax; i++)
            {
                var (x, z, lacet) = ReglesGestes.PlaceDansLaPile(7, i);
                Assert.That(Mathf.Abs(x) <= .06f && Mathf.Abs(z) <= .06f, Is.True, "décalage borné");
                Assert.That(lacet, Is.InRange(0f, 360f));
            }
            Assert.That(ReglesGestes.PlaceDansLaPile(7, 0).x, Is.EqualTo(0f), "celui du bas est centré");
        }

        [Test]
        public void LaFinDonneVictoireEtDefaite()
        {
            Assert.That(ReglesGestes.GesteDeFin(true, true, "D"), Is.EqualTo(ReglesGestes.Victoire));
            Assert.That(ReglesGestes.GesteDeFin(true, false, "D"), Is.EqualTo("D"));
            Assert.That(ReglesGestes.GesteDeFin(false, false, "D"), Is.Null, "sans gagnant, aucune pose");
        }

        // ── les événements ──

        [Test]
        public void LaCibleDUneTorgnoleJoueTouche()
        {
            var frappeur = Froggy("Frappeur", 1);
            var cible = Froggy("Cible", 2);
            Partie().Reagir(new EvenementPartie(TypeEvenement.CoupDonne, frappeur.gameObject, cible.gameObject, Vector3.zero));
            Assert.That(cible.DernierGeste, Is.Null, "la main n'a pas encore touché (ReglesImpact.ContactTorgnole)");
            cible.Avancer(ReglesImpact.ContactTorgnole + 0.01f);
            Assert.That(cible.DernierGeste, Is.EqualTo(ReglesGestes.Touche), "au contact");
            Assert.That(frappeur.DernierGeste, Is.Null, "le frappeur joue sa torgnole lui-même (PartieTorgnoles)");
        }

        [Test]
        public void UnIntouchableNeJouePasTouche()
        {
            var cible = Froggy("Cible", 2);
            cible.GetComponent<PorteurCookies>().Intouchable = true;
            Partie().Reagir(new EvenementPartie(TypeEvenement.CoupDonne, null, cible.gameObject, Vector3.zero));
            cible.Avancer(1f);
            Assert.That(cible.DernierGeste, Is.Null);
        }

        [Test]
        public void LacherUnCookieJoueTouche()
        {
            var porteur = Froggy("Porteur", 1);
            Partie().Reagir(new EvenementPartie(TypeEvenement.CookieLache, porteur.gameObject, null, Vector3.zero));
            Assert.That(porteur.DernierGeste, Is.EqualTo(ReglesGestes.Touche));
        }

        [Test]
        public void UtiliserUnObjetJoueLeGesteDeSaFiche()
        {
            var froggy = Froggy("Froggy", 1);
            var fiche = ScriptableObject.CreateInstance<FicheObjet>();
            aDetruire.Add(fiche);
            fiche.geste = "Croassement";
            froggy.gameObject.AddComponent<PorteurObjet>().Signaler(fiche);
            Partie().Reagir(new EvenementPartie(TypeEvenement.ObjetUtilise, froggy.gameObject, null, Vector3.zero));
            Assert.That(froggy.DernierGeste, Is.EqualTo("Croassement"));
        }

        [Test]
        public void UnObjetSansGesteNeFaitRien()
        {
            var froggy = Froggy("Froggy", 1);
            var fiche = ScriptableObject.CreateInstance<FicheObjet>();
            aDetruire.Add(fiche);
            froggy.gameObject.AddComponent<PorteurObjet>().Signaler(fiche);
            Partie().Reagir(new EvenementPartie(TypeEvenement.ObjetUtilise, froggy.gameObject, null, Vector3.zero));
            Assert.That(froggy.DernierGeste, Is.Null);
        }

        [Test]
        public void LaFinDePartieFaitGagnerLeGagnantEtSonAllie()
        {
            ReglesEquipes.Actuelles = ReglesEquipes.Former(ModeDeJeu.DeuxContreDeux);   // 1 et 2 contre 3 et 4
            var gagnant = Froggy("Gagnant", 1);
            var allie = Froggy("Allié", 2);
            var perdant = Froggy("Perdant", 3);
            Partie().Reagir(new EvenementPartie(TypeEvenement.PartieFinie, gagnant.gameObject, null, Vector3.zero));
            Assert.That(gagnant.DernierGeste, Is.EqualTo(ReglesGestes.Victoire));
            Assert.That(allie.DernierGeste, Is.EqualTo(ReglesGestes.Victoire), "2v2 : l'équipe gagne ensemble");
            Assert.That(perdant.DernierGeste, Is.EqualTo(GestesPartie.Defaite));
            Assert.That(perdant.EnPoseDeFin, Is.True);

            Assert.That(perdant.Faire(ReglesGestes.Repousse), Is.False, "la pose de fin tient");
            Partie().Reagir(new EvenementPartie(TypeEvenement.PartieCommencee, null, null, Vector3.zero));
            Assert.That(perdant.EnPoseDeFin, Is.False);
            Assert.That(perdant.DernierGeste, Is.EqualTo(ReglesGestes.Deplacement), "la partie suivante la relève");
        }

        // ── le gel ──

        [Test]
        public void GeleLaPoseTientPuisRevient()
        {
            var froggy = Froggy("Froggy", 1);
            var partie = Partie();
            partie.QuandGele(froggy.gameObject);
            Assert.That(froggy.DernierGeste, Is.EqualTo(ReglesGestes.Gele));
            partie.QuandRepousse(froggy.gameObject);
            Assert.That(froggy.DernierGeste, Is.EqualTo(ReglesGestes.Gele), "une onde pousse un gelé sans le dégeler");
            partie.QuandLibere(froggy.gameObject);
            Assert.That(froggy.DernierGeste, Is.EqualTo(ReglesGestes.Deplacement));
            Assert.That(froggy.EstGele, Is.False);
        }

        [Test]
        public void UnCoupBriseLaGlaceEtSeVoit()
        {
            var froggy = Froggy("Froggy", 2);
            var partie = Partie();
            partie.QuandGele(froggy.gameObject);
            // le coup arrive, puis le gel éclair libère le joueur : « touché » reste
            partie.Reagir(new EvenementPartie(TypeEvenement.CoupDonne, null, froggy.gameObject, Vector3.zero));
            partie.QuandLibere(froggy.gameObject);
            Assert.That(froggy.DernierGeste, Is.EqualTo(ReglesGestes.Gele), "la pose tient jusqu'au contact de la main");
            froggy.Avancer(ReglesImpact.ContactTorgnole + 0.01f);
            Assert.That(froggy.DernierGeste, Is.EqualTo(ReglesGestes.Touche));
        }

        /// <summary>Le dash l'appelle par SendMessage("FaireGeste", …) (interdit hors jeu : on vérifie la méthode).</summary>
        [Test]
        public void LeDashPasseParFaireGeste()
        {
            var froggy = Froggy("Froggy", 1);
            var methode = typeof(GestesFroggy).GetMethod("FaireGeste", new[] { typeof(string) });
            Assert.That(methode, Is.Not.Null, "PartieDash envoie « FaireGeste »");
            methode.Invoke(froggy, new object[] { ReglesGestes.Repousse });
            Assert.That(froggy.DernierGeste, Is.EqualTo(ReglesGestes.Repousse));
            froggy.Geler();
            methode.Invoke(froggy, new object[] { ReglesGestes.Repousse });
            Assert.That(froggy.DernierGeste, Is.EqualTo(ReglesGestes.Gele), "bousculée, une Froggy gelée reste figée");
        }

        // ── la pile sur la tête ──

        [Test]
        public void LaPileSuitLesCookiesPortes()
        {
            var froggy = Froggy("Froggy", 1);
            var porteur = froggy.GetComponent<PorteurCookies>();
            porteur.Fixer(3, 1f);
            froggy.Empiler(0.02f);
            Assert.That(froggy.CookiesEmpiles, Is.EqualTo(3));
            var pile = froggy.transform.Find(GestesFroggy.NomPile);
            Assert.That(pile, Is.Not.Null);
            Assert.That(pile.childCount, Is.EqualTo(3));
            StringAssert.Contains("Cookie", pile.name, "le camouflage laisse voir ce qui s'appelle « Cookie »");
            Assert.That(pile.GetChild(1).localPosition.y, Is.GreaterThan(pile.GetChild(0).localPosition.y), "empilés");

            porteur.Fixer(9, 1f);
            froggy.Empiler(0.02f);
            Assert.That(froggy.CookiesEmpiles, Is.EqualTo(ReglesGestes.PileMax));
            porteur.Fixer(1, 1f);
            froggy.Empiler(0.02f);
            Assert.That(froggy.CookiesEmpiles, Is.EqualTo(1), "un cookie lâché quitte la pile");
            Assert.That(pile.GetComponentsInChildren<Collider>(true), Is.Empty, "rien ne se ramasse sur la tête");
        }

        /// <summary>
        /// 12 décembre 2026 : après un à-coup d'image (0,33 s), la pile se retrouvait sur la tranche. Le ressort, calculé
        /// d'un bloc, s'emballait. Elle penche d'au plus 14° (PenteMax), plus le dépassement du ballottement.
        /// </summary>
        [TestCase(0.334f, 0.04f)]
        [TestCase(0.2f, 0.2f)]
        [TestCase(0.1f, 0.1f)]
        [TestCase(1f / 60f, 1f / 60f)]
        public void LaPileResteAPlatMemeApresUnACoup(float premiere, float ensuite)
        {
            var froggy = Froggy("Froggy", 1);
            var corps = froggy.gameObject.AddComponent<Rigidbody>();   // avant le premier appel, qui le cherche
            froggy.GetComponent<PorteurCookies>().Fixer(3, 1f);
            froggy.Empiler(0.02f);
            var pile = froggy.transform.Find(GestesFroggy.NomPile);
            float pire = 0f;
            for (int coup = 0; coup < 3; coup++)   // départ, arrêt net, départ
            {
                corps.linearVelocity = coup == 1 ? Vector3.zero : froggy.transform.forward * 6.5f;
                froggy.Empiler(premiere);
                pire = Mathf.Max(pire, Vector3.Angle(pile.up, Vector3.up));
                for (float t = 0f; t < 0.6f; t += ensuite)
                {
                    froggy.Empiler(ensuite);
                    pire = Mathf.Max(pire, Vector3.Angle(pile.up, Vector3.up));
                }
            }
            Assert.That(pire, Is.LessThan(30f), "la pile bascule");
            Assert.That(pire, Is.GreaterThan(2f), "elle ballotte encore");
        }

        [Test]
        public void LeGabaritDuCookieEstInerteEtAPlat()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Froggy/Prefabs/Objets/Cookie.prefab");
            Assert.That(prefab, Is.Not.Null);
            var g = GestesFroggy.Gabarit(prefab, out float epaisseur);
            Assert.That(g.GetComponentsInChildren<MeshRenderer>(true), Is.Not.Empty, "le cookie se voit");
            Assert.That(g.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(g.GetComponentsInChildren<MonoBehaviour>(true), Is.Empty);
            Assert.That(g.GetComponentsInChildren<Animator>(true), Is.Empty);
            Assert.That(epaisseur, Is.InRange(0.02f, 0.5f), "couché à plat : plus large que haut");
            var b = Bornes(g);
            Assert.That(Mathf.Max(b.size.x, b.size.z), Is.EqualTo(1f).Within(0.02f), "1 m de diamètre");
            Assert.That(b.min.y, Is.EqualTo(0f).Within(0.01f), "posé sur son dessous");
        }

        private static Bounds Bornes(GameObject g)
        {
            Bounds b = default;
            bool premier = true;
            foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true))
                foreach (var v in mf.sharedMesh.vertices)
                {
                    Vector3 p = g.transform.InverseTransformPoint(mf.transform.TransformPoint(v));
                    if (premier) { b = new Bounds(p, Vector3.zero); premier = false; }
                    else b.Encapsulate(p);
                }
            return b;
        }

        // ── les fiches et le contrôleur ──

        [Test]
        public void LeGesteDeChaqueObjetExisteChezFroggyP()
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Froggy/Personnages/FroggyP/FroggyP.controller");
            var etats = ac.layers[0].stateMachine.states.Select(s => s.state.name).ToArray();
            var fiches = AssetDatabase.FindAssets("t:FicheObjet", new[] { "Assets/Froggy" })
                .Select(g => AssetDatabase.LoadAssetAtPath<FicheObjet>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            Assert.That(fiches, Is.Not.Empty);
            foreach (var f in fiches)
                if (!string.IsNullOrEmpty(f.geste))
                    Assert.That(etats, Has.Member(f.geste), $"{f.nom} : pas d'état « {f.geste} » chez Froggy P");
            Assert.That(fiches.Where(f => f.nom.Contains("croassement")).Select(f => f.geste), Has.All.EqualTo("Croassement"));
            Assert.That(fiches.Where(f => f.nom.Contains("Gel")).Select(f => f.geste), Has.All.EqualTo("Lancer"));
        }

        [Test]
        public void LeControleurPorteParDessusLaCourse()
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Froggy/Personnages/FroggyP/FroggyP.controller");
            var haut = ac.layers.FirstOrDefault(l => l.name == ReglesGestes.CoucheHautDuCorps);
            Assert.That(haut, Is.Not.Null, "pas de couche « haut du corps »");
            Assert.That(haut.avatarMask, Is.Not.Null);
            Assert.That(haut.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm), Is.True);
            Assert.That(haut.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.Head), Is.True);
            Assert.That(haut.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftLeg), Is.False, "les jambes courent");
            Assert.That(haut.defaultWeight, Is.EqualTo(0f), "rien sur la tête au départ");
            Assert.That(haut.stateMachine.defaultState.name, Is.EqualTo(ReglesGestes.Porter));
        }

        [Test]
        public void LesPosesTenuesNeRepartentPasSeules()
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Froggy/Personnages/FroggyP/FroggyP.controller");
            var etats = ac.layers[0].stateMachine.states.Select(s => s.state).ToDictionary(s => s.name);
            Assert.That(etats[ReglesGestes.Gele].transitions, Is.Empty, "le gel tient jusqu'à la libération");
            foreach (var nom in new[] { ReglesGestes.DefaiteComique, ReglesGestes.DefaiteDecue })
                Assert.That(etats[nom].transitions.All(t => !t.hasExitTime && t.conditions.Any(c => c.parameter == "Vitesse")),
                    Is.True, nom + " ne doit céder qu'au mouvement");
            Assert.That(etats[ReglesGestes.Touche].transitions.Any(t => t.hasExitTime), Is.True, "un geste revient seul");
        }

        // ── le sommet de la tête (où se pose la pile) ──

        [TestCase("Assets/Froggy/Personnages/FroggyP/Froggy_P_Repos.fbx")]
        [TestCase("Assets/Froggy/Personnages/Froggy/Froggy_Froggy_Modele.fbx")]
        [TestCase("Assets/Froggy/Personnages/Ouaouaron/Froggy_Ouaouaron_Modele.fbx")]
        [TestCase("Assets/Froggy/Personnages/RainetteDuJapon/Froggy_RainetteDuJapon_Modele.fbx")]
        [TestCase("Assets/Froggy/Personnages/Dendrobate/Froggy_Dendrobate_Modele.fbx")]
        [TestCase("Assets/Froggy/Personnages/Froggy/Gestes/Froggy_Froggy_Repos.fbx")]
        [TestCase("Assets/Froggy/Personnages/Ouaouaron/Gestes/Froggy_Ouaouaron_Repos.fbx")]
        [TestCase("Assets/Froggy/Personnages/RainetteDuJapon/Gestes/Froggy_RainetteDuJapon_Repos.fbx")]
        [TestCase("Assets/Froggy/Personnages/Dendrobate/Gestes/Froggy_Dendrobate_Repos.fbx")]
        public void LeSommetDeLaTeteEstDansLaBoiteDuModele(string chemin)
        {
            // 11 décembre 2026 : une cuisson sans l'échelle des FBX (100) posait la pile à 71 m au-dessus de la Froggy
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            Assert.That(fbx, Is.Not.Null, chemin);
            var modele = Object.Instantiate(fbx);
            try
            {
                modele.transform.position = new Vector3(5f, 2f, -3f);
                modele.transform.localScale = Vector3.one * 1.3f;
                Assert.That(GestesFroggy.SommetDe(modele.transform, null, out Vector3 sommet, out float hauteur), Is.True);
                var b = BoiteDesRendus(modele);
                Assert.That(hauteur, Is.InRange(0.7f * b.size.y, 1.01f * b.size.y), "hauteur cuite contre la boîte des rendus");
                Assert.That(sommet.y, Is.InRange(b.max.y - 0.2f * b.size.y, b.max.y + 0.01f), "sommet sous le haut de la boîte");
                Assert.That(sommet.x, Is.InRange(b.min.x, b.max.x));
                Assert.That(sommet.z, Is.InRange(b.min.z, b.max.z));
            }
            finally { Object.DestroyImmediate(modele); }
        }

        private static Bounds BoiteDesRendus(GameObject go)
        {
            var rs = go.GetComponentsInChildren<SkinnedMeshRenderer>();
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
