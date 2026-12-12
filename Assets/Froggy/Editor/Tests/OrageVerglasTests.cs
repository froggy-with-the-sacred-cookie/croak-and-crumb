using System.Collections.Generic;
using Froggy.Audio;
using Froggy.Deplacement;
using Froggy.Meteo;
using Froggy.Objets;
using Froggy.Socle;
using Froggy.Template;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// L'orage et le verglas (12 décembre 2026) : la foudre reste un décor sans clignotement et dosé, les plaques laissent
    /// passer et se posent pareil pour une même graine, et dessus Froggy glisse autant à 30, 60 et 144 pas par seconde.
    /// Les sons de la météo : chaque événement du jardin a son annonce, et les nappes suivent ce qui tombe.
    /// </summary>
    public class OrageVerglasTests
    {
        private const string Postes = "Assets/Froggy/Postes/";
        private static ReglagesMeteo Jardin => AssetDatabase.LoadAssetAtPath<ReglagesMeteo>(Postes + "5_MeteoEvenements/ReglagesMeteo_Jardin.asset");
        private static DefinitionEvenement Fiche(string nom) => AssetDatabase.LoadAssetAtPath<DefinitionEvenement>(Postes + $"5_MeteoEvenements/{nom}.asset");

        private readonly List<Object> aDetruire = new List<Object>();
        private Scene scene;

        [TearDown]
        public void Ranger()
        {
            foreach (var o in aDetruire) if (o != null) Object.DestroyImmediate(o);
            aDetruire.Clear();
            if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
        }

        // ---------------------------------------------------------------- La fiche du jardin

        [Test]
        public void LeJardinAQuatreEvenementsEtGardeSonEquilibrePluieNeige()
        {
            float pluie = 0f, neige = 0f;
            foreach (var t in Jardin.evenements)
                if (t.evenement.rendu == RenduMeteo.Pluie) pluie += t.poids; else neige += t.poids;
            Assert.That(Jardin.evenements.Count, Is.EqualTo(4));
            Assert.That(pluie, Is.EqualTo(neige), "autant de temps qui accélère que de temps qui ralentit");
            Assert.That(Fiche("OrageTropical").facteurVitesse, Is.EqualTo(Fiche("PluieTropicale").facteurVitesse));
            Assert.That(Fiche("Verglas").facteurVitesse, Is.EqualTo(Fiche("Neige").facteurVitesse));
        }

        [Test]
        public void LeVerglasSAnnonceEnToutesLettres()
        {
            Assert.That(Fiche("Verglas").Effets, Does.Contain("plaques glissantes"));
            Assert.That(Fiche("Neige").Effets, Does.Not.Contain("glissantes"));
        }

        [Test]
        public void ToutePluieDuJardinReveleLeCamouflage()
        {
            var r = AssetDatabase.LoadAssetAtPath<ReglagesCamouflage>(Postes + "4_ObjetsCapacites/ReglagesCamouflage.asset");
            foreach (var t in Jardin.evenements)
                Assert.That(r.revelePar.Contains(t.evenement), Is.EqualTo(t.evenement.rendu == RenduMeteo.Pluie), t.evenement.nom);
        }

        // ---------------------------------------------------------------- La foudre

        [Test]
        public void LaFoudreNeClignoteJamais()
        {
            for (int graine = 1; graine <= 200; graine++)
            {
                var l = ReglesOrage.Tirer(graine, 20f);
                Assert.That(l.Count, Is.InRange(4, 8), "graine " + graine);
                for (int i = 1; i < l.Count; i++)
                    Assert.That(l[i].instant - l[i - 1].instant, Is.GreaterThanOrEqualTo(ReglesOrage.EcartMin - 1e-3f));
                foreach (var e in l)
                {
                    Assert.That(e.instant + ReglesOrage.DureeLueur, Is.LessThanOrEqualTo(20f));
                    Assert.That(e.Distance, Is.GreaterThan(94f), "plus loin que la diagonale de l'arène (76 × 56 m)");
                }
            }
            // une seule bosse : la lueur monte, puis ne fait que descendre
            float avant = 0f;
            bool descend = false;
            for (float t = 0f; t <= ReglesOrage.DureeLueur; t += 0.005f)
            {
                float v = ReglesOrage.Lueur(t);
                if (v < avant - 1e-5f) descend = true;
                else if (descend) Assert.That(v, Is.LessThanOrEqualTo(avant + 1e-5f), "elle remonte à " + t);
                avant = v;
            }
        }

        [Test]
        public void LaMemeGraineDonneLesMemesEclairs()
        {
            Assert.That(ReglesOrage.Tirer(42, 20f), Is.EqualTo(ReglesOrage.Tirer(42, 20f)));
            Assert.That(ReglesOrage.Tirer(43, 20f), Is.Not.EqualTo(ReglesOrage.Tirer(42, 20f)));
        }

        [TestCase(0f)]
        [TestCase(0.4f)]
        [TestCase(1f)]
        public void LeReglageFlashsDoseLaFoudre(float flashs)
        {
            var go = new GameObject("Orage (test)");
            aDetruire.Add(go);
            var vue = go.AddComponent<VueOrage>();
            int tombes = 0;
            vue.Foudre += _ => tombes++;
            float pleine = 0f;
            for (int i = 0; i < 1000; i++)
            {
                vue.Suivre(7, 20f, i * 0.02f, 0.02f, flashs);
                pleine = Mathf.Max(pleine, vue.Lueur);
            }
            Assert.That(tombes, Is.EqualTo(ReglesOrage.Tirer(7, 20f).Count), "le tonnerre reste, même sans flash");
            if (flashs <= 0f) Assert.That(pleine, Is.Zero, "coupée");
            else Assert.That(pleine, Is.InRange(0.4f * flashs, flashs));
            vue.Eteindre();
            Assert.That(Shader.GetGlobalVector("_FroggyEclair").w, Is.Zero);
        }

        // ---------------------------------------------------------------- Les plaques

        [Test]
        public void LesPlaquesSEcartentEtSeRejouent()
        {
            var f = Fiche("Verglas");
            var a = new List<Vector4>();
            var b = new List<Vector4>();
            var arene = new Rect(-38f, -28f, 76f, 56f);
            ReglesVerglas.Placer(9, f.plaquesDeVerglas, f.rayonPlaqueMin, f.rayonPlaqueMax, arene, (x, z, r) => x > 0f ? 0f : float.NaN, a);
            ReglesVerglas.Placer(9, f.plaquesDeVerglas, f.rayonPlaqueMin, f.rayonPlaqueMax, arene, (x, z, r) => x > 0f ? 0f : float.NaN, b);
            Assert.That(a, Is.EqualTo(b));
            Assert.That(a.Count, Is.EqualTo(f.plaquesDeVerglas));
            for (int i = 0; i < a.Count; i++)
            {
                Assert.That(a[i].x, Is.GreaterThan(0f), "seulement là où le sol le permet");
                for (int k = i + 1; k < a.Count; k++)
                    Assert.That(new Vector2(a[i].x - a[k].x, a[i].z - a[k].z).magnitude,
                        Is.GreaterThanOrEqualTo(a[i].w + a[k].w + ReglesVerglas.Passage - 1e-3f), "on passe entre deux plaques");
            }
        }

        [Test]
        public void UnPontAuDessusDUnePlaqueNeGlissePas()
        {
            var p = new List<Vector4> { new Vector4(0f, 0f, 0f, 3f) };
            Assert.That(ReglesVerglas.Dessus(new Vector3(2f, 0.5f, 0f), p));
            Assert.That(ReglesVerglas.Dessus(new Vector3(3f, 0.5f, 0f), p), Is.False, "le bord est donné au joueur");
            Assert.That(ReglesVerglas.Dessus(new Vector3(0f, 2f, 0f), p), Is.False);
        }

        [Test]
        public void OnNeGlisseQuePendantLEvenementEtChezTous()
        {
            var froggy = new GameObject("Froggy (test)");
            var hote = new GameObject("Météo (test)");
            aDetruire.Add(froggy);
            aDetruire.Add(hote);
            var m = froggy.AddComponent<Modificateurs>();
            var meteo = hote.AddComponent<GestionnaireMeteo>();
            meteo.Regler(Jardin, new[] { m });
            meteo.Miroir = true;   // chez un joueur qui n'est pas l'hôte : les plaques sont celles qu'il reçoit
            meteo.Demarrer();
            int rang = Jardin.evenements.FindIndex(t => t.evenement == Fiche("Verglas"));
            meteo.RefleterTirage(12, new[] { new Vector4(0f, 0f, 0f, 3f) });

            meteo.Refleter(PhaseMeteo.Annonce, rang, 5f);
            meteo.Glisser();
            Assert.That(m.Adherence, Is.EqualTo(1f), "annoncé : la plaque se voit, elle ne glisse pas encore");

            meteo.Refleter(PhaseMeteo.Actif, rang, 20f);
            meteo.Glisser();
            Assert.That(m.Adherence, Is.EqualTo(Fiche("Verglas").adherence).Within(1e-4f));
            Assert.That(m.Vitesse, Is.EqualTo(0.8f).Within(1e-4f), "la neige ralentit toujours");

            froggy.transform.position = new Vector3(4f, 0f, 0f);
            meteo.Glisser();
            Assert.That(m.Adherence, Is.EqualTo(1f), "sortie de la plaque");
            Assert.That(m.Vitesse, Is.EqualTo(0.8f).Within(1e-4f));

            froggy.transform.position = Vector3.zero;
            meteo.Glisser();
            meteo.Refleter(PhaseMeteo.Calme, -1, 30f);
            Assert.That(m.Adherence, Is.EqualTo(1f), "fini");
            Assert.That(m.Vitesse, Is.EqualTo(1f));
        }

        // ---------------------------------------------------------------- La glissade, au contrôleur

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        public void SurLaGlaceOnGlisseAvantDeSArreter(int pasParSeconde)
        {
            var f = Fiche("Verglas");
            float normale = Arret(pasParSeconde, f.facteurVitesse, 1f), glace = Arret(pasParSeconde, f.facteurVitesse, f.adherence);
            float v = 6f * f.facteurVitesse, theorie = v * v / (2f * 60f * f.adherence);   // 3,2 m
            Assert.That(normale, Is.LessThan(0.35f), "hors d'une plaque, l'arrêt ne change pas");
            Assert.That(glace, Is.EqualTo(theorie).Within(0.2f));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        public void LeSautNeChangePasSurLaGlace(int pasParSeconde)
        {
            Assert.That(Saut(pasParSeconde, Fiche("Verglas").adherence), Is.EqualTo(Saut(pasParSeconde, 1f)).Within(0.02f));
        }

        /// <summary>Lancée à pleine course puis stick lâché : les mètres parcourus avant l'arrêt.</summary>
        private float Arret(int pasParSeconde, float vitesse, float adherence)
        {
            var (froggy, physique) = Froggy();
            float dt = 1f / pasParSeconde;
            froggy.GetComponent<Modificateurs>().Poser(this, vitesse: vitesse);
            Avancer(froggy, physique, dt, 1f, new Vector2(0f, 1f));
            froggy.GetComponent<Modificateurs>().Poser(aDetruire, adherence: adherence);
            float z = froggy.transform.position.z;
            Avancer(froggy, physique, dt, 2.5f, Vector2.zero);
            float d = froggy.transform.position.z - z;
            EditorSceneManager.ClosePreviewScene(scene);
            return d;
        }

        private float Saut(int pasParSeconde, float adherence)
        {
            var (froggy, physique) = Froggy();
            float dt = 1f / pasParSeconde, haut = 0f;
            froggy.GetComponent<Modificateurs>().Poser(this, adherence: adherence);
            Avancer(froggy, physique, dt, 0.5f, Vector2.zero);
            float sol = froggy.transform.position.y;
            froggy.Imposer(new DeplacementWow.Entrees { sautAppuye = true, sautTenu = true });
            for (float t = 0f; t < 1.5f; t += dt)
            {
                froggy.Pas(dt);
                physique.Simulate(dt);
                froggy.Imposer(new DeplacementWow.Entrees { sautTenu = true });
                haut = Mathf.Max(haut, froggy.transform.position.y - sol);
            }
            EditorSceneManager.ClosePreviewScene(scene);
            Assert.That(haut, Is.GreaterThan(1f), "elle a bien sauté");
            return haut;
        }

        private static void Avancer(DeplacementWow froggy, PhysicsScene physique, float dt, float secondes, Vector2 stick)
        {
            froggy.Imposer(new DeplacementWow.Entrees { deplacement = stick });
            for (int i = 0; i < Mathf.RoundToInt(secondes / dt); i++)
            {
                froggy.Pas(dt);
                physique.Simulate(dt);
            }
        }

        private (DeplacementWow, PhysicsScene) Froggy()
        {
            scene = EditorSceneManager.NewPreviewScene();
            var sol = new GameObject("Sol");
            SceneManager.MoveGameObjectToScene(sol, scene);
            sol.AddComponent<BoxCollider>().size = new Vector3(60f, 1f, 60f);
            sol.transform.position = new Vector3(0f, -0.5f, 0f);
            var course = ScriptableObject.CreateInstance<TemplateMovementSettings>();
            var wow = ScriptableObject.CreateInstance<ReglagesWow>();
            aDetruire.Add(course);
            aDetruire.Add(wow);
            var go = new GameObject("Froggy");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = new Vector3(0f, 0.52f, 0f);
            var guid = AssetDatabase.FindAssets("TemplateNoFriction t:PhysicsMaterial");
            go.AddComponent<BoxCollider>().sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(AssetDatabase.GUIDToAssetPath(guid[0]));
            go.AddComponent<Rigidbody>().freezeRotation = true;
            var froggy = go.AddComponent<DeplacementWow>();
            froggy.Regler(course, wow);
            froggy.Imposer(new DeplacementWow.Entrees());
            froggy.Pas(1f / 60f);   // il se prépare, et ajoute ses Modificateurs
            return (froggy, scene.GetPhysicsScene());
        }

        // ---------------------------------------------------------------- Les sons

        [Test]
        public void ChaqueEvenementDuJardinAUneAnnonceSonoreALui()
        {
            var r = Resources.Load<ReglagesSonMeteo>(AmbianceSonore.Chemin);
            Assert.That(r, Is.Not.Null);
            Assert.That(r.pluie != null && r.gouttes != null && r.neige != null, "les nappes");
            Assert.That(r.tonnerres.Count, Is.GreaterThanOrEqualTo(2), "deux tonnerres au moins : jamais deux fois le même de suite");
            var clips = new HashSet<AudioClip>();
            foreach (var t in Jardin.evenements)
            {
                var a = r.Annonce(t.evenement);
                Assert.That(a, Is.Not.Null, $"« {t.evenement.nom} » s'annonce sans bruit");
                Assert.That(clips.Add(a.clip), $"« {t.evenement.nom} » s'annonce comme un autre");
            }
        }

        [Test]
        public void LesNappesSuiventCeQuiTombe()
        {
            var a = new ReglesAmbiance();
            Assert.That(ReglesSonMeteo.Pluie(a) + ReglesSonMeteo.Gouttes(a) + ReglesSonMeteo.Neige(a), Is.Zero, "au calme, rien");
            for (int i = 0; i < 200; i++) a.Pas(PhaseMeteo.Annonce, RenduMeteo.Pluie, 0.02f);
            Assert.That(ReglesSonMeteo.Pluie(a), Is.Zero);
            Assert.That(ReglesSonMeteo.Gouttes(a), Is.EqualTo(1f).Within(1e-3f), "les premières gouttes s'entendent");
            for (int i = 0; i < 200; i++) a.Pas(PhaseMeteo.Actif, RenduMeteo.Pluie, 0.02f);
            Assert.That(ReglesSonMeteo.Pluie(a), Is.EqualTo(1f).Within(1e-3f));
            Assert.That(ReglesSonMeteo.Neige(a), Is.Zero);
            for (int i = 0; i < 1500; i++) a.Pas(PhaseMeteo.Calme, RenduMeteo.Aucun, 0.02f);
            Assert.That(ReglesSonMeteo.Pluie(a) + ReglesSonMeteo.Gouttes(a), Is.Zero);
        }

        [Test]
        public void LeGivreEstEntierAvantDeGlisserEtPartAvecLEvenement()
        {
            var a = new ReglesAmbiance();
            for (float t = 0f; t < Jardin.annonce; t += 0.02f) a.Pas(PhaseMeteo.Annonce, RenduMeteo.Neige, 0.02f, true);
            Assert.That(a.Givre, Is.EqualTo(1f), "on voit où l'on va glisser avant de glisser");
            for (float t = 0f; t < 1.3f; t += 0.02f) a.Pas(PhaseMeteo.Calme, RenduMeteo.Aucun, 0.02f);
            Assert.That(a.Givre, Is.Zero, "plus de glace à l'écran quand elle ne glisse plus");
        }

        [Test]
        public void LeShaderDeLEclairEstGardeAuBuild()
        {
            var m = Resources.Load<Material>("Eclair");
            Assert.That(m, Is.Not.Null);
            Assert.That(m.shader.name, Is.EqualTo("Froggy/Eclair"));
            Assert.That(ShaderUtil.ShaderHasError(m.shader), Is.False);
            Assert.That(ReglesVerglas.Max, Is.EqualTo(16), "FROGGY_PLAQUES de Meteo.hlsl");
        }
    }
}
