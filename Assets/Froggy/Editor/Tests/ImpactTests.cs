using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Froggy.Arene;
using Froggy.Audio;
using Froggy.Interface;
using Froggy.Personnages;
using Froggy.Regles;
using Froggy.Socle;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// La torgnole qui touche (11 décembre 2026) : le contact du clip et celui du jeu, l'échelle de poids, les doses des
    /// réglages du joueur (0 coupe, une valeur moyenne dose), la secousse (dans le sens du coup, amortie, la plus forte
    /// l'emporte, seulement pour le joueur de cette machine), l'éclair, le vol du cookie et le cookie gardé caché au sol,
    /// le moment des sons, et la cadence des gestes des espèces.
    /// </summary>
    public class ImpactTests
    {
        private readonly List<Object> aDetruire = new List<Object>();
        private Scene scene;
        private bool torgnoleAvant;

        [SetUp]
        public void Preparer()
        {
            torgnoleAvant = VersionGestes.TorgnoleAvant;
            VersionGestes.TorgnoleAvant = false;
            Ressenti.Oublier();
            Impacts.Oublier();
        }

        [TearDown]
        public void Ranger()
        {
            VersionGestes.TorgnoleAvant = torgnoleAvant;
            Ressenti.Oublier();
            Impacts.Oublier();
            foreach (var vol in Object.FindObjectsByType<CookieEnVol>()) aDetruire.Add(vol.gameObject);
            foreach (var o in aDetruire) if (o != null) Object.DestroyImmediate(o);
            aDetruire.Clear();
            if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
        }

        private GameObject Objet(string nom)
        {
            var go = new GameObject(nom);
            aDetruire.Add(go);
            return go;
        }

        // ── le temps du coup ──

        [Test]
        public void LeContactDuJeuEstCeluiDuClip()
        {
            // Tools/blender/especes_caracteres.py pose le contact de la main à CONTACT_TORGNOLE = 6 / 30
            string chemin = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Tools", "blender", "especes_caracteres.py");
            var m = Regex.Match(File.ReadAllText(chemin), @"CONTACT_TORGNOLE\s*=\s*(\d+)\s*/\s*(\d+)");
            Assert.That(m.Success, Is.True, "CONTACT_TORGNOLE introuvable dans " + chemin);
            float clip = float.Parse(m.Groups[1].Value) / float.Parse(m.Groups[2].Value);
            Assert.That(ReglesImpact.ContactTorgnole, Is.EqualTo(clip).Within(1e-5f), "le jeu et le clip au même instant");
        }

        [Test]
        public void LesGestesDesEspecesSontATrenteImagesParSeconde()
        {
            // 11 décembre 2026 : exportés à 24 images/s, ils jouaient 25 % trop lentement (le contact arrivait à 0,25 s)
            int vus = 0;
            foreach (var chemin in Directory.GetFiles(Path.Combine(Application.dataPath, "Froggy", "Personnages"), "*.fbx", SearchOption.AllDirectories))
            {
                string relatif = "Assets" + chemin.Substring(Application.dataPath.Length).Replace('\\', '/');
                if (!relatif.Contains("/Gestes/")) continue;
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(relatif))
                    if (o is AnimationClip c && !c.name.StartsWith("__preview"))
                    {
                        Assert.That(c.frameRate, Is.EqualTo(30f), relatif);
                        vus++;
                    }
            }
            Assert.That(vus, Is.GreaterThan(0));
        }

        [Test]
        public void LaTorgnoleDesEspecesToucheAvantSaFin()
        {
            foreach (var espece in new[] { "Froggy", "Ouaouaron", "RainetteDuJapon", "Dendrobate" })
                foreach (var nom in new[] { "Torgnole", "TorgnoleAvant" })
                {
                    string chemin = $"Assets/Froggy/Personnages/{espece}/Gestes/Froggy_{espece}_{nom}.fbx";
                    AnimationClip clip = null;
                    foreach (var o in AssetDatabase.LoadAllAssetsAtPath(chemin))
                        if (o is AnimationClip c && !c.name.StartsWith("__preview")) clip = c;
                    Assert.That(clip, Is.Not.Null, chemin);
                    Assert.That(clip.name, Is.EqualTo(nom), "le nom de l'état du contrôleur");
                    Assert.That(clip.isHumanMotion, Is.True, chemin);
                    Assert.That(clip.length, Is.GreaterThan(ReglesImpact.ContactTorgnole + ReglesImpact.GelTorgnole), chemin);
                }
        }

        [Test]
        public void LaTorgnoleDAvantFaitToutTouteDeSuite()
        {
            Assert.That(ReglesImpact.Contact(true), Is.EqualTo(0f));
            Assert.That(ReglesImpact.Recul(true), Is.EqualTo(0f));
            Assert.That(ReglesImpact.Vol(true), Is.EqualTo(0f));
            Assert.That(ReglesImpact.Contact(false), Is.EqualTo(ReglesImpact.ContactTorgnole));
            Assert.That(ReglesImpact.Recul(false), Is.GreaterThan(ReglesImpact.Contact(false)), "le recul attend la fin du gel");
        }

        [Test]
        public void LEchelleDePoidsEstRespectee()
        {
            // skill impact-feedback § 1 : un coup appuyé gèle 0,06 à 0,07 s, sous le coup qui élimine (0,09) ; le coup reçu
            // secoue plus que le coup donné, et moins qu'un grand moment (0,30)
            Assert.That(ReglesImpact.GelTorgnole, Is.InRange(0.05f, 0.09f));
            Assert.That(ReglesImpact.SecousseDonnee, Is.LessThan(ReglesImpact.SecousseRecue));
            Assert.That(ReglesImpact.SecousseRecue, Is.LessThanOrEqualTo(0.3f));
            Assert.That(ReglesImpact.VibrationDonnee, Is.LessThan(ReglesImpact.VibrationRecue));
            Assert.That(ReglesImpact.VibrationRecue, Is.LessThanOrEqualTo(1f));
        }

        // ── les doses du joueur ──

        [Test]
        public void LesReglagesDuJoueurDosentSecousseVibrationEtEclair()
        {
            var coupe = new ReglagesJoueur { secousses = 0f, vibrations = 0f, flashs = 0f };
            var moitie = new ReglagesJoueur { secousses = 0.5f, vibrations = 0.5f, flashs = 0.5f };
            Assert.That(Ressenti.Doses(0.18f, 0.8f, coupe), Is.EqualTo((0f, 0f)));
            var (s, v) = Ressenti.Doses(0.18f, 0.8f, moitie);
            Assert.That(s, Is.EqualTo(0.09f).Within(1e-6f));
            Assert.That(v, Is.EqualTo(0.4f).Within(1e-6f));
            Assert.That(ReglesImpact.Dose(ReglesImpact.FlashMax, 0f), Is.EqualTo(0f));
            Assert.That(ReglesImpact.Dose(ReglesImpact.FlashMax, 0.5f), Is.EqualTo(ReglesImpact.FlashMax * 0.5f).Within(1e-6f));

            // l'éclair sur la cible : coupé à 0, à moitié à 0,5
            var cible = Objet("Cible").AddComponent<RetourCoup>();
            cible.Encaisser(0f, Vector3.forward, null, coupe);
            Assert.That(cible.Eclair, Is.EqualTo(0f));
            Assert.That(cible.Eclats, Is.EqualTo(0), "sans modèle animé, pas d'éclat");
            var autre = Objet("Autre").AddComponent<RetourCoup>();
            autre.Encaisser(0f, Vector3.forward, null, moitie);
            Assert.That(autre.Eclair, Is.EqualTo(ReglesImpact.FlashMax * 0.5f).Within(1e-5f));
            autre.Avancer(ReglesImpact.DureeFlash * 0.5f);
            Assert.That(autre.Eclair, Is.InRange(0.01f, ReglesImpact.FlashMax * 0.5f - 0.01f), "il s'éteint en douceur");
            autre.Avancer(ReglesImpact.DureeFlash);
            Assert.That(autre.Eclair, Is.EqualTo(0f));
        }

        [Test]
        public void LEclairAttendLeContact()
        {
            var cible = Objet("Cible").AddComponent<RetourCoup>();
            var r = new ReglagesJoueur();
            cible.Encaisser(ReglesImpact.ContactTorgnole, Vector3.forward, null, r);
            Assert.That(cible.Eclair, Is.EqualTo(0f), "la main n'a pas touché");
            cible.Avancer(ReglesImpact.ContactTorgnole - 0.02f);
            Assert.That(cible.Eclair, Is.EqualTo(0f));
            cible.Avancer(0.03f);
            Assert.That(cible.Eclair, Is.GreaterThan(0.5f), "au contact");
        }

        // ── la secousse ──

        [Test]
        public void LaSecoussePartDansLeSensDuCoupPuisSAmortit()
        {
            Assert.That(Ressenti.Secousse(0f, 0.3f, 14f), Is.EqualTo(1f), "posée tout de suite, en entier");
            Assert.That(Ressenti.Secousse(0.3f, 0.3f, 14f), Is.EqualTo(0f));
            Assert.That(Ressenti.Secousse(-0.1f, 0.3f, 14f), Is.EqualTo(0f));
            float pic = 0f;
            for (float t = 0.15f; t < 0.3f; t += 0.005f) pic = Mathf.Max(pic, Mathf.Abs(Ressenti.Secousse(t, 0.3f, 14f)));
            Assert.That(pic, Is.LessThanOrEqualTo(0.25f + 1e-4f), "à mi-course, au plus un quart");

            Assert.That(Ressenti.Secouer(Vector3.right, 0.18f, 0.3f, 14f, 100f), Is.True);
            Vector3 d = Ressenti.DecalageA(100f);
            Assert.That(d.magnitude, Is.EqualTo(0.18f).Within(1e-5f));
            Assert.That(d.x, Is.GreaterThan(0f), "dans le sens du coup");
            Assert.That(Ressenti.DecalageA(100.31f), Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void LaPlusForteSecousseLEmporte()
        {
            Assert.That(Ressenti.Secouer(Vector3.right, 0.18f, 0.3f, 14f, 100f), Is.True);
            Assert.That(Ressenti.Secouer(Vector3.left, 0.07f, 0.3f, 14f, 100.02f), Is.False, "plus faible : ignorée");
            Assert.That(Ressenti.DecalageA(100.02f).magnitude, Is.GreaterThan(0f), "la première continue");
            Assert.That(Ressenti.Secouer(Vector3.left, 0.07f, 0.3f, 14f, 100.25f), Is.True, "la première est presque éteinte");
        }

        [Test]
        public void SeulLeJoueurDeCetteMachineSentLeCoup()
        {
            var r = new ReglagesJoueur { secousses = 1f, vibrations = 0f };
            var bot = Objet("Bot");
            var entreeBot = bot.AddComponent<PlayerInput>();
            entreeBot.enabled = false;   // un bot garde un PlayerInput éteint
            Assert.That(Ressenti.Coup(bot, Vector3.right, 0.18f, 0.8f, 0.3f, 14f, 0.18f, r), Is.False);
            Assert.That(Ressenti.Coup(Objet("Capsule"), Vector3.right, 0.18f, 0.8f, 0.3f, 14f, 0.18f, r), Is.False);
            Assert.That(Ressenti.DecalageA(Time.time), Is.EqualTo(Vector3.zero));

            var moi = Objet("Moi");
            moi.AddComponent<PlayerInput>();
            Assert.That(Ressenti.Coup(moi, Vector3.right, 0.18f, 0.8f, 0.3f, 14f, 0.18f, new ReglagesJoueur { secousses = 0f, vibrations = 0f }),
                Is.False, "tout coupé dans les réglages");
            Assert.That(Ressenti.Coup(moi, Vector3.right, 0.18f, 0.8f, 0.3f, 14f, 0.18f, new ReglagesJoueur { secousses = 0.5f, vibrations = 0f }),
                Is.True);
            Assert.That(Ressenti.DecalageA(Time.time).magnitude, Is.EqualTo(0.09f).Within(1e-4f), "dosée à moitié");
        }

        // ── le cookie qui tombe de la tête ──

        [Test]
        public void LeVolVaDuSommetDeLaPileAuSolEnCloche()
        {
            Vector3 a = new Vector3(0f, 1.2f, 0f), b = new Vector3(1.5f, 0.3f, 0f);
            Assert.That(ReglesImpact.PointDuVol(a, b, 0f, 0.5f), Is.EqualTo(a));
            Assert.That(ReglesImpact.PointDuVol(a, b, 1f, 0.5f), Is.EqualTo(b));
            Vector3 milieu = ReglesImpact.PointDuVol(a, b, 0.5f, 0.5f);
            Assert.That(milieu.y, Is.EqualTo((a.y + b.y) / 2f + 0.5f).Within(1e-5f), "la bosse au milieu");
            Assert.That(milieu.x, Is.EqualTo(0.75f).Within(1e-5f), "avance régulière");
        }

        [Test]
        public void UnCookieEnVolArriveEtDisparait()
        {
            var gabarit = GestesFroggy.Gabarit(null, out float epaisseur);
            var vol = CookieEnVol.Lancer(gabarit, epaisseur, new Vector3(0f, 1.2f, 0f), Quaternion.identity, 0.3f,
                new Vector3(1.5f, 0.3f, 0f), 0.6f, ReglesImpact.VolCookie, ReglesImpact.ToursCookie);
            aDetruire.Add(vol.gameObject);
            Assert.That(vol.transform.localScale.x, Is.EqualTo(0.3f).Within(1e-4f), "à la taille du cookie porté");
            vol.Avancer(ReglesImpact.VolCookie * 0.5f);
            Assert.That(vol.transform.position.y, Is.GreaterThan(0.75f + 0.4f), "il monte un peu avant de retomber");
            vol.Avancer(ReglesImpact.VolCookie);
            Assert.That(vol == null, Is.True, "arrivé : il disparaît (le cookie au sol prend sa place)");
        }

        [Test]
        public void LeCookieAuSolResteCacheLeTempsDuVol()
        {
            var reglagesCookies = ScriptableObject.CreateInstance<ReglagesCookies>();
            aDetruire.Add(reglagesCookies);
            scene = EditorSceneManager.NewPreviewScene();
            GameObject Dans(string nom, Vector3 ou)
            {
                var go = new GameObject(nom);
                SceneManager.MoveGameObjectToScene(go, scene);
                go.transform.position = ou;
                return go;
            }
            var froggy = Dans("Froggy", new Vector3(0f, 0.5f, 0f));
            var cookies = Dans("Cookies", Vector3.zero).AddComponent<PartieCookies>();
            cookies.Regler(reglagesCookies);
            var repere = Dans("Cookie", new Vector3(0f, 0f, 0f)).AddComponent<RepereArene>();
            repere.sorte = RepereArene.Sorte.Cookie;
            cookies.Demarrer(new[] { repere }, new[] { froggy });
            var porteur = froggy.GetComponent<PorteurCookies>();
            cookies.Pas(0.02f);
            Assert.That(porteur.Nombre, Is.EqualTo(1));

            Vector3 chute = default;
            System.Action<EvenementPartie> ecoute = e => { if (e.Type == TypeEvenement.CookieLache) chute = e.Position; };
            EvenementsPartie.Emis += ecoute;
            try { Assert.That(cookies.FaireLacher(porteur, Vector3.right), Is.True); }
            finally { EvenementsPartie.Emis -= ecoute; }
            Assert.That(cookies.Retenu(chute), Is.False, "sans vol, il est là tout de suite (comme avant)");

            cookies.RetenirAuSol(chute, 0.5f);
            Assert.That(cookies.Retenu(chute), Is.True, "caché le temps du vol");
            cookies.Avancer(0.4f);
            Assert.That(cookies.Retenu(chute), Is.True);
            cookies.Avancer(0.15f);
            Assert.That(cookies.Retenu(chute), Is.False, "arrivé : il apparaît");
        }

        // ── les gestes au contact ──

        [Test]
        public void LeCookieLacheParUnCoupPartAuContactDuSommetDeLaPile()
        {
            var frappeur = Objet("Frappeur");
            frappeur.AddComponent<PorteurCookies>().Numeroter(1);
            var cibleGo = Objet("Cible");
            var porteur = cibleGo.AddComponent<PorteurCookies>();
            porteur.Numeroter(2);
            var cible = cibleGo.AddComponent<GestesFroggy>();
            var partie = Objet("Gestes (test)").AddComponent<GestesPartie>();
            porteur.Fixer(3, 1f);
            cible.Empiler(0.02f);
            Assert.That(cible.CookiesEmpiles, Is.EqualTo(3));

            partie.Reagir(new EvenementPartie(TypeEvenement.CoupDonne, frappeur, cibleGo, cibleGo.transform.position));
            porteur.Fixer(2, 1f);   // la règle : un cookie lâché, à l'appui
            partie.Reagir(new EvenementPartie(TypeEvenement.CookieLache, cibleGo, null, new Vector3(1.5f, 0.3f, 0f)));
            cible.Empiler(0.02f);
            Assert.That(cible.CookiesEmpiles, Is.EqualTo(3), "il reste sur la tête jusqu'au contact");
            Assert.That(cible.CookiesRetenus, Is.EqualTo(1));
            Assert.That(cible.DernierGeste, Is.Null, "pas de « touché » avant la main");

            cible.Avancer(ReglesImpact.ContactTorgnole - 0.02f);
            Assert.That(cible.CookiesEnvoles, Is.EqualTo(0));
            cible.Avancer(0.03f);
            Assert.That(cible.CookiesEnvoles, Is.EqualTo(1), "au contact, il s'envole");
            Assert.That(cible.DernierGeste, Is.EqualTo(ReglesGestes.Touche));
            cible.Empiler(0.02f);
            Assert.That(cible.CookiesEmpiles, Is.EqualTo(2));
            Assert.That(Object.FindObjectsByType<CookieEnVol>().Length, Is.EqualTo(1));
        }

        [Test]
        public void AvecLaTorgnoleDAvantToutArriveALAppui()
        {
            VersionGestes.TorgnoleAvant = true;
            var cibleGo = Objet("Cible");
            var porteur = cibleGo.AddComponent<PorteurCookies>();
            porteur.Numeroter(2);
            var cible = cibleGo.AddComponent<GestesFroggy>();
            var partie = Objet("Gestes (test)").AddComponent<GestesPartie>();
            porteur.Fixer(1, 1f);
            cible.Empiler(0.02f);
            partie.Reagir(new EvenementPartie(TypeEvenement.CoupDonne, null, cibleGo, Vector3.zero));
            Assert.That(cible.DernierGeste, Is.EqualTo(ReglesGestes.Touche));
            porteur.Fixer(0, 1f);
            partie.Reagir(new EvenementPartie(TypeEvenement.CookieLache, cibleGo, null, Vector3.right));
            Assert.That(cible.CookiesRetenus, Is.EqualTo(0), "pas de vol : il apparaît au sol");
            cible.Empiler(0.02f);
            Assert.That(cible.CookiesEmpiles, Is.EqualTo(0));
        }

        // ── les sons ──

        [Test]
        public void LImpactSonneAuContactEtLeResteToutDeSuite()
        {
            var frappeur = Objet("Frappeur");
            var capsule = Objet("Capsule");
            var coup = new EvenementPartie(TypeEvenement.CoupDonne, frappeur, capsule, Vector3.zero);
            Assert.That(SonsPartie.Delai(coup, IdSon.TorgnoleImpact, false), Is.EqualTo(ReglesImpact.ContactTorgnole));
            Assert.That(SonsPartie.Delai(coup, IdSon.TorgnoleElan, false), Is.EqualTo(0f), "l'élan part avec le geste");
            Assert.That(SonsPartie.Delai(coup, IdSon.TorgnoleImpact, true), Is.EqualTo(0f), "torgnole d'avant");
            var lache = new EvenementPartie(TypeEvenement.CookieLache, capsule, null, Vector3.right);
            Assert.That(SonsPartie.Delai(lache, IdSon.CookieLache, false), Is.EqualTo(0f), "une capsule n'a pas de cookie qui vole");
        }
    }
}
