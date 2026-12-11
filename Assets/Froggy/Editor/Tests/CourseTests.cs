using Froggy.Deplacement;
using Froggy.Equilibrage;
using Froggy.Regles;
using Froggy.Socle;
using Froggy.Template;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// La course du 11 décembre 2026 (choix de Florent, TODOLIST section 1) : l'élan (ReglesElan, PartieElan), la pile de
    /// cookies qui allonge la recharge du dash (ReglesDash.FacteurPile), le modificateur « au sol seulement » et le stick
    /// qui court à pleine vitesse. Mesures dans une scène physique à part, avec des copies des réglages ; la version
    /// (VersionCourse) est imposée : un test ne dépend jamais de la coche de l'éditeur.
    /// </summary>
    public class CourseTests
    {
        private TemplateMovementSettings course;
        private ReglagesWow wow;
        private ReglagesElan elan;
        private Scene scene;

        [SetUp]
        public void Preparer()
        {
            VersionCourse.Imposee = false;
            course = ScriptableObject.CreateInstance<TemplateMovementSettings>();
            wow = ScriptableObject.CreateInstance<ReglagesWow>();
            elan = ScriptableObject.CreateInstance<ReglagesElan>();
        }

        [TearDown]
        public void Ranger()
        {
            VersionCourse.Imposee = null;
            VersionCourse.TraitsImposes = null;
            VueElan.Graine = 0;
            if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
            Object.DestroyImmediate(course);
            Object.DestroyImmediate(wow);
            Object.DestroyImmediate(elan);
        }

        // ---------- les règles, en C# pur ----------

        [Test]
        public void LElanMonteEnCourantPuisRetombeALArret()
        {
            var r = new ReglesElan(0.15f, 2f, 0.8f, 0.2f);
            for (int i = 0; i < 50; i++) r.Pas(1, 0.02f, 1f, true, false);   // 1 s de course
            Assert.That(r.Part(1), Is.EqualTo(0.5f).Within(1e-3f), "à mi-chemin en 1 s");
            Assert.That(r.Facteur(1), Is.EqualTo(1.075f).Within(1e-3f));
            for (int i = 0; i < 100; i++) r.Pas(1, 0.02f, 1f, true, false);
            Assert.That(r.Plein(1), Is.True, "plein en 2 s");
            Assert.That(r.Facteur(1), Is.EqualTo(1.15f).Within(1e-4f), "jamais plus que le bonus");
            r.Pas(1, 0.1f, 0.5f, true, false);   // demi-tour : sous le seuil
            Assert.That(r.Part(1), Is.EqualTo(0.5f).Within(1e-3f), "la moitié en 0,1 s");
            r.Pas(1, 0.1f, 0f, true, false);
            Assert.That(r.Part(1), Is.Zero, "tout perdu en 0,2 s");
        }

        [Test]
        public void LElanAttendEnLairSePerdDansLEauEtQuandOnEstTouchee()
        {
            var r = new ReglesElan(0.15f, 2f, 0.8f, 0.2f);
            for (int i = 0; i < 100; i++) r.Pas(1, 0.02f, 1f, true, false);
            float avant = r.Part(1);
            r.Pas(1, 0.5f, 0f, false, false);
            Assert.That(r.Part(1), Is.EqualTo(avant), "en l'air, ni gain ni perte");
            r.Pas(1, 0.1f, 1f, false, true);
            Assert.That(r.Part(1), Is.LessThan(avant), "dans l'eau, il se perd");
            for (int i = 0; i < 100; i++) r.Pas(2, 0.02f, 1f, true, false);
            r.Perdre(2);
            Assert.That(r.Facteur(2), Is.EqualTo(1f), "touchée : plus rien");
            r.Pas(3, 1f, 0.79f, true, false);
            Assert.That(r.Part(3), Is.Zero, "sous le seuil (recul, petite vitesse), pas d'élan");
        }

        [Test]
        public void LaPileAllongeLaRechargeDuDash()
        {
            Assert.That(ReglesDash.FacteurPile(0, 0.2f, 2f), Is.EqualTo(1f), "à vide, rien ne change");
            Assert.That(ReglesDash.FacteurPile(3, 0.2f, 2f), Is.EqualTo(1.6f).Within(1e-5f));
            Assert.That(ReglesDash.FacteurPile(9, 0.2f, 2f), Is.EqualTo(2f), "jamais plus que le plafond");
            Assert.That(ReglesDash.FacteurPile(5, 0f, 2f), Is.EqualTo(1f), "0 par cookie : comme avant");

            var r = new ReglesDash(3f, 1.5f);
            Assert.That(r.Dasher(1, 1.6f), Is.True);
            Assert.That(r.Reste(1), Is.EqualTo(4.8f).Within(1e-4f), "3 cookies : 4,8 s");
            Assert.That(r.DureeRechargeDe(1), Is.EqualTo(4.8f).Within(1e-4f), "la jauge du HUD suit");
            Assert.That(r.DureeRechargeDe(2), Is.EqualTo(3f), "qui n'a pas dashé : la recharge réglée");
            r.Rendre(1);
            Assert.That(r.Pret(1) && r.DureeRechargeDe(1) == 3f, Is.True, "un dash refusé ne laisse rien");
        }

        [Test]
        public void PartieDashLitLaPileDeCookies()
        {
            var reglages = ScriptableObject.CreateInstance<ReglagesDash>();
            var go = new GameObject("Froggy (test)");
            var partie = new GameObject("Dash (test)").AddComponent<PartieDash>();
            try
            {
                go.AddComponent<BoxCollider>();
                go.AddComponent<Rigidbody>();
                var froggy = go.AddComponent<DeplacementWow>();
                go.AddComponent<PorteurCookies>().Fixer(3, 1f);
                partie.Regler(reglages, new[] { froggy });
                Assert.That(partie.FacteurRecharge(froggy), Is.EqualTo(1f + 3f * reglages.rechargeParCookie).Within(1e-5f));
                VersionCourse.Imposee = true;
                Assert.That(partie.FacteurRecharge(froggy), Is.EqualTo(1f), "course d'avant : la recharge d'avant");
            }
            finally
            {
                Object.DestroyImmediate(partie.gameObject);
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(reglages);
            }
        }

        [Test]
        public void UnModificateurAuSolSeulementNeToucheNiLAirNiLeSaut()
        {
            var go = new GameObject("Modificateurs (test)");
            try
            {
                var m = go.AddComponent<Modificateurs>();
                int changes = 0;
                m.Change += () => changes++;
                var pluie = new object();
                var elanSource = new object();
                m.Poser(pluie, vitesse: 1.2f);
                m.Poser(elanSource, vitesse: 1.15f, saut: 3f, solSeulement: true);
                Assert.That(m.Vitesse, Is.EqualTo(1.2f).Within(1e-5f), "en l'air et dans l'eau : sans l'élan");
                Assert.That(m.VitesseAuSol, Is.EqualTo(1.38f).Within(1e-5f), "au sol : les deux");
                Assert.That(m.Saut, Is.EqualTo(1f), "un modificateur au sol ne change pas le saut");
                Assert.That(changes, Is.EqualTo(2));
                m.Retirer(elanSource);
                Assert.That(m.VitesseAuSol, Is.EqualTo(1.2f).Within(1e-5f));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void LeStickCourtAPleineVitesseAuDelaDuSeuil()
        {
            Vector2 moitie = DeplacementWow.CoursePleine(new Vector2(0f, 0.5f), 0.3f);
            Assert.That(moitie, Is.EqualTo(new Vector2(0f, 1f)), "à moitié penché : pleine course");
            Vector2 diag = DeplacementWow.CoursePleine(new Vector2(0.3f, 0.3f), 0.3f);
            Assert.That(diag.magnitude, Is.EqualTo(1f).Within(1e-5f), "la direction est gardée, la longueur portée à 1");
            Assert.That(Vector2.Angle(diag, new Vector2(1f, 1f)), Is.LessThan(1e-3f));
            Assert.That(DeplacementWow.CoursePleine(new Vector2(0.2f, 0f), 0.3f), Is.EqualTo(new Vector2(0.2f, 0f)),
                "sous le seuil : petits ajustements");
            Assert.That(DeplacementWow.CoursePleine(Vector2.zero, 0.3f), Is.EqualTo(Vector2.zero));
        }

        // ---------- dans le contrôleur, scène physique à part ----------

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        public void LElanAccelereAuSolSansAllongerLeSaut(int pasParSeconde)
        {
            float sans = Saut(pasParSeconde, 1f, out float vitesseSans);
            float avec = Saut(pasParSeconde, 1.15f, out float vitesseAvec);
            Assert.That(vitesseSans, Is.EqualTo(course.moveSpeed).Within(0.05f), "la course sans élan");
            Assert.That(vitesseAvec, Is.EqualTo(course.moveSpeed * 1.15f).Within(0.05f), "au sol, l'élan accélère");
            Assert.That(avec, Is.EqualTo(sans).Within(0.05f), "le saut garde sa portée (" + sans + " m sans, " + avec + " m avec)");
        }

        [Test]
        public void PartieElanDonneLElanALaFroggyQuiCourtEtLeRetireQuandOnLaTouche()
        {
            float dt = 1f / 60f;
            var (joueur, physique) = Terrain();
            var partie = new GameObject("Élan (test)").AddComponent<PartieElan>();
            try
            {
                partie.Regler(elan, new[] { joueur });
                var m = joueur.GetComponent<Modificateurs>();
                for (int i = 0; i < 30; i++) Avancer(partie, joueur, physique, dt);   // posée, immobile
                Assert.That(m.VitesseAuSol, Is.EqualTo(1f), "immobile : pas d'élan");
                joueur.Imposer(new DeplacementWow.Entrees { deplacement = new Vector2(0f, 1f) });
                for (int i = 0; i < 60 * 3; i++) Avancer(partie, joueur, physique, dt);
                Assert.That(partie.Part(joueur), Is.EqualTo(1f), "3 s de course : élan plein");
                Assert.That(m.VitesseAuSol, Is.EqualTo(1f + elan.bonus).Within(1e-4f));
                Assert.That(m.Vitesse, Is.EqualTo(1f), "en l'air, rien");
                Vector3 v = joueur.GetComponent<Rigidbody>().linearVelocity;
                Assert.That(new Vector2(v.x, v.z).magnitude, Is.EqualTo(course.moveSpeed * (1f + elan.bonus)).Within(0.05f));

                partie.Perdre(joueur);   // ce que fait CoupDonne
                Assert.That(m.VitesseAuSol, Is.EqualTo(1f), "touchée : plus d'élan");

                for (int i = 0; i < 60 * 3; i++) Avancer(partie, joueur, physique, dt);
                VersionCourse.Imposee = true;
                Avancer(partie, joueur, physique, dt);
                Assert.That(m.VitesseAuSol, Is.EqualTo(1f), "course d'avant : pas d'élan");
            }
            finally { Object.DestroyImmediate(partie.gameObject); }
        }

        // ---------- ce qui se voit de l'élan (VueElan), chez soi et chez les autres en ligne ----------

        [Test]
        public void UnTraitDElanNeTombeJamaisDeuxFoisDansLeMemeCouloir()
        {
            var hasard = new System.Random(7);
            int n = VueElan.Couloirs.Length, precedent = -1;
            var vus = new int[n];
            for (int i = 0; i < 3000; i++)
            {
                int c = VueElan.TirerCouloir(hasard, precedent, n);
                Assert.That(c, Is.InRange(0, n - 1));
                Assert.That(c, Is.Not.EqualTo(precedent), "jamais deux fois de suite (skill rendu-vivant)");
                vus[c]++;
                precedent = c;
            }
            foreach (int v in vus) Assert.That(v, Is.GreaterThan(3000 / n / 2), "chaque couloir sert");
        }

        [Test]
        public void LElanPartSurLeReseauArrondiAUnSeizieme()
        {
            Assert.That(Froggy.Reseau.FroggyReseau.ElanEnOctet(0f), Is.EqualTo(0));
            Assert.That(Froggy.Reseau.FroggyReseau.ElanEnOctet(1f), Is.EqualTo(255));
            Assert.That(Froggy.Reseau.FroggyReseau.ElanEnOctet(2f), Is.EqualTo(255));
            var valeurs = new System.Collections.Generic.HashSet<byte>();
            byte avant = 0;
            for (int i = 0; i <= 1000; i++)
            {
                float part = i / 1000f;
                byte o = Froggy.Reseau.FroggyReseau.ElanEnOctet(part);
                Assert.That(o, Is.GreaterThanOrEqualTo(avant));
                Assert.That(o / 255f, Is.EqualTo(part).Within(1f / 30f + 1e-4f), "un trentième d'écart au plus");
                valeurs.Add(o);
                avant = o;
            }
            Assert.That(valeurs.Count, Is.EqualTo(16), "seize marches : un envoi par marche, pas à chaque image");
        }

        [Test]
        public void LElanSeVoitChezSoiEtChezLesAutres()
        {
            float dt = 1f / 60f;
            VueElan.Graine = 5;
            var (joueur, physique) = Terrain();
            var partie = new GameObject("Élan (test)").AddComponent<PartieElan>();
            try
            {
                partie.Regler(elan, new[] { joueur });
                joueur.Imposer(new DeplacementWow.Entrees { deplacement = new Vector2(0f, 1f) });
                for (int i = 0; i < 60 * 3; i++)
                {
                    Avancer(partie, joueur, physique, dt);
                    partie.Dessiner(dt);
                }
                var vue = partie.Vue(joueur);
                Assert.That(vue, Is.Not.Null, "élan plein : l'effet est posé");
                Assert.That(vue.TraitsEmis, Is.GreaterThan(20), "des traits de vitesse");
                Assert.That(vue.BouffeesEmises, Is.GreaterThan(3), "de la poussière aux pieds");
                Assert.That(joueur.transform.Find(VueElan.NomTraits), Is.Not.Null);

                // la copie d'un autre joueur en ligne : cinématique, contrôleur éteint, son élan arrive du réseau
                var autre = new GameObject("Autre joueur");
                SceneManager.MoveGameObjectToScene(autre, scene);
                autre.transform.position = new Vector3(5f, 0.52f, 0f);
                autre.AddComponent<BoxCollider>();
                autre.AddComponent<Rigidbody>().isKinematic = true;
                var copie = autre.AddComponent<DeplacementWow>();
                copie.enabled = false;
                partie.FixerPartExterne(copie, 1f);
                Assert.That(partie.Part(copie), Is.EqualTo(1f));
                for (int i = 0; i <= 60; i++)
                {
                    autre.transform.position = new Vector3(5f, 0.52f, 7f * i * dt);   // il court, vu de loin
                    partie.Dessiner(dt);
                }
                var vueAutre = partie.Vue(copie);
                Assert.That(vueAutre, Is.Not.Null, "l'élan d'un autre se voit");
                Assert.That(vueAutre.TraitsEmis, Is.InRange(10, 24), "≈ 20 traits par seconde à pleine force");

                partie.FixerPartExterne(copie, 0f);
                int avant = vueAutre.TraitsEmis;
                for (int i = 0; i <= 30; i++)
                {
                    autre.transform.position = new Vector3(5f, 0.52f, 7f + 7f * i * dt);
                    partie.Dessiner(dt);
                }
                Assert.That(vueAutre.TraitsEmis, Is.EqualTo(avant), "son élan retombé : plus rien");

                // l'ancien dessin (garde-fou 7) : les deux traits aux épaules, plus de nouvel effet
                VersionCourse.TraitsImposes = true;
                avant = vue.TraitsEmis;
                for (int i = 0; i < 30; i++)
                {
                    Avancer(partie, joueur, physique, dt);
                    partie.Dessiner(dt);
                }
                Assert.That(vue.TraitsEmis, Is.EqualTo(avant));
                Assert.That(joueur.GetComponentsInChildren<TrailRenderer>().Length, Is.EqualTo(2), "les traits provisoires");
            }
            finally { Object.DestroyImmediate(partie.gameObject); }
        }

        [Test]
        public void LesTraitsDElanRestentAutourDuCorpsEtSeTaisentDansLEau()
        {
            float dt = 1f / 60f;
            VueElan.Graine = 3;
            var go = new GameObject("Froggy (vue)");
            try
            {
                go.AddComponent<BoxCollider>().size = new Vector3(0.6f, 1.2f, 0.6f);   // bas du corps à y = 0
                go.transform.position = new Vector3(0f, 0.6f, 0f);
                var vue = go.AddComponent<VueElan>();
                for (int i = 0; i <= 60; i++)
                {
                    go.transform.position = new Vector3(8f * i * dt, 0.6f, 0f);
                    Physics.SyncTransforms();
                    vue.Montrer(1f, false, dt);
                }
                Assert.That(vue.TraitsEmis, Is.InRange(15, 22), "≈ 20 par seconde");
                var ps = go.transform.Find(VueElan.NomTraits).GetComponent<ParticleSystem>();
                var particules = new ParticleSystem.Particle[ps.main.maxParticles];
                int n = ps.GetParticles(particules);
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = particules[i].position;
                    Assert.That(Mathf.Abs(p.z), Is.InRange(0.24f * 1.2f, 0.48f * 1.2f), "sur les côtés du corps");
                    Assert.That(p.y, Is.InRange(0.30f * 1.2f, 0.90f * 1.2f), "de la taille aux épaules");
                    Assert.That(particules[i].velocity.normalized.x, Is.GreaterThan(0.95f), "dans le sens de la course");
                }

                int avant = vue.TraitsEmis;
                for (int i = 61; i <= 120; i++)
                {
                    go.transform.position = new Vector3(8f * i * dt, 0.6f, 0f);
                    vue.Montrer(1f, true, dt);
                }
                Assert.That(vue.TraitsEmis, Is.EqualTo(avant), "dans l'eau : rien");
                for (int i = 121; i <= 180; i++)
                {
                    go.transform.position = new Vector3(8f * 120 * dt + 1f * (i - 120) * dt, 0.6f, 0f);
                    vue.Montrer(1f, false, dt);
                }
                Assert.That(vue.TraitsEmis, Is.LessThanOrEqualTo(avant + 4), "au pas (1 m/s) : rien, une fois la vitesse lissée (≈ 0,16 s)");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void LeSimulateurConnaitLaCourse()
        {
            var carte = Plaine();
            var bot = ScriptableObject.CreateInstance<Froggy.Bots.ReglagesBot>();
            try
            {
                var v = new VarianteEquilibrage { duree = 60f, cookiesEnJeu = 4, sacreMoment = 20f, ecartJoueurs = 3f };
                Assert.That(v.elan && v.dashRechargeParCookie > 0f, Is.True, "par défaut, le simulateur joue la course du jeu");
                var avec = v.Copier("élan + pile");
                v.elan = false;
                v.dashRechargeParCookie = 0f;
                var r = new SimulationPartie(carte, avec, bot, bot, 7).Jouer();
                Assert.That(r.secondesElanPlein, Is.GreaterThan(0f), "les bots prennent de l'élan");
                var sans = new SimulationPartie(carte, v, bot, bot, 7).Jouer();
                Assert.That(sans.secondesElanPlein, Is.Zero, "sans le levier, pas d'élan");
            }
            finally { Object.DestroyImmediate(bot); }
        }

        // une plaine de 30 × 30 m bordée d'un mur, quatre départs, huit cookies
        private static CarteSimulee Plaine()
        {
            var codes = new System.Text.StringBuilder();
            for (int k = 0; k < 30; k++)
                for (int i = 0; i < 30; i++)
                    codes.Append(i == 0 || k == 0 || i == 29 || k == 29 ? '0' : '1');
            var c = new CarteSimulee(-15f, -15f, 1f, 30, 30, codes.ToString());
            c.centre = c.gobelin = Vector3.zero;
            c.joueurs[1] = new Vector3(-10f, 0f, -10f);
            c.joueurs[2] = new Vector3(10f, 0f, -10f);
            c.joueurs[3] = new Vector3(10f, 0f, 10f);
            c.joueurs[4] = new Vector3(-10f, 0f, 10f);
            for (int n = 0; n < 8; n++)
                c.cookies.Add(new Vector3(Mathf.Sin(n * 0.785f) * 9f, 0f, Mathf.Cos(n * 0.785f) * 9f));
            return c;
        }

        // court 1 s tout droit avec « facteurSol » au sol seulement, puis saute : rend la portée du saut, et la vitesse au sol
        private float Saut(int pasParSeconde, float facteurSol, out float vitesseAuSol)
        {
            float dt = 1f / pasParSeconde;
            if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
            var (joueur, physique) = Terrain();
            var corps = joueur.GetComponent<Rigidbody>();
            var m = joueur.GetComponent<Modificateurs>();
            for (int i = 0; i < pasParSeconde / 2; i++) Avancer(null, joueur, physique, dt);
            if (facteurSol != 1f) m.Poser(this, vitesse: facteurSol, solSeulement: true);
            joueur.Imposer(new DeplacementWow.Entrees { deplacement = new Vector2(0f, 1f) });
            for (int i = 0; i < pasParSeconde; i++) Avancer(null, joueur, physique, dt);
            Vector3 v = corps.linearVelocity;
            vitesseAuSol = new Vector2(v.x, v.z).magnitude;
            Vector3 depart = corps.position;
            joueur.Imposer(new DeplacementWow.Entrees { deplacement = new Vector2(0f, 1f), sautAppuye = true, sautTenu = true });
            Avancer(null, joueur, physique, dt);
            joueur.Imposer(new DeplacementWow.Entrees { deplacement = new Vector2(0f, 1f), sautTenu = true });
            float vol = dt;
            for (int i = 0; i < pasParSeconde * 3 && !(joueur.AuSol && vol > 0.1f); i++)
            {
                Avancer(null, joueur, physique, dt);
                vol += dt;
            }
            Assert.That(joueur.AuSol, Is.True, "Froggy n'est pas retombée");
            Vector3 arrivee = corps.position;
            return new Vector2(arrivee.x - depart.x, arrivee.z - depart.z).magnitude;
        }

        private (DeplacementWow, PhysicsScene) Terrain()
        {
            scene = EditorSceneManager.NewPreviewScene();
            var physique = scene.GetPhysicsScene();
            var sol = new GameObject("Sol");
            SceneManager.MoveGameObjectToScene(sol, scene);
            sol.AddComponent<BoxCollider>().size = new Vector3(80f, 1f, 80f);
            sol.transform.position = new Vector3(0f, -0.5f, 0f);
            var go = new GameObject("Joueur");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = new Vector3(0f, 0.52f, -30f);
            // le matériau de la vraie Froggy : sans lui, la boîte frotte au sol et ne tient pas sa course (skill
            // ressenti-mouvement, section 5)
            var guid = UnityEditor.AssetDatabase.FindAssets("TemplateNoFriction t:PhysicsMaterial");
            Assert.That(guid, Is.Not.Empty, "TemplateNoFriction");
            go.AddComponent<BoxCollider>().sharedMaterial =
                UnityEditor.AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid[0]));
            var corps = go.AddComponent<Rigidbody>();
            corps.freezeRotation = true;
            var joueur = go.AddComponent<DeplacementWow>();
            joueur.Regler(course, wow);
            joueur.Imposer(new DeplacementWow.Entrees());
            _ = joueur.DirectionVoulue;   // l'initialise : crée Modificateurs et NageFroggy
            return (joueur, physique);
        }

        private static void Avancer(PartieElan partie, DeplacementWow joueur, PhysicsScene physique, float dt)
        {
            if (partie != null) partie.Pas(dt);
            joueur.Pas(dt);
            physique.Simulate(dt);
        }
    }
}
