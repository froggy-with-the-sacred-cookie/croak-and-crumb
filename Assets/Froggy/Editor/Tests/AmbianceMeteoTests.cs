using Froggy.Meteo;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Ce qui se voit de la météo (12 décembre 2026) : chaque événement du jardin a un rendu, il s'annonce, il tombe, et tout
    /// revient au calme avant le suivant.
    /// </summary>
    public class AmbianceMeteoTests
    {
        private const string CheminJardin = "Assets/Froggy/Postes/5_MeteoEvenements/ReglagesMeteo_Jardin.asset";

        private static void Passer(ref ReglesAmbiance r, PhaseMeteo phase, RenduMeteo rendu, float secondes)
        {
            for (int i = 0; i < Mathf.RoundToInt(secondes * 50f); i++) r.Pas(phase, rendu, 0.02f);
        }

        [Test]
        public void ChaqueEvenementDuJardinSeVoit()
        {
            var jardin = AssetDatabase.LoadAssetAtPath<ReglagesMeteo>(CheminJardin);
            foreach (var t in jardin.evenements)
                Assert.That(t.evenement.rendu, Is.Not.EqualTo(RenduMeteo.Aucun), $"« {t.evenement.nom} » change la partie sans rien montrer");
        }

        [Test]
        public void LAnnonceSeVoitAvantLeDebut()
        {
            var r = new ReglesAmbiance();
            Passer(ref r, PhaseMeteo.Annonce, RenduMeteo.Pluie, 4f);
            Assert.That(r.Couvert, Is.EqualTo(ReglesAmbiance.CouvertAnnonce).Within(1e-3f), "le ciel se couvre");
            Assert.That(r.Pluie, Is.EqualTo(ReglesAmbiance.GouttesAnnonce).Within(1e-3f), "les premières gouttes");
            Passer(ref r, PhaseMeteo.Actif, RenduMeteo.Pluie, 1.5f);
            Assert.That(r.Pluie, Is.EqualTo(1f).Within(1e-3f), "il pleut franchement 1,5 s après le début");
            Assert.That(r.Neige, Is.Zero);
            Assert.That(r.NeigeAuSol, Is.Zero);
        }

        [Test]
        public void LaNeigeSePoseSansMouiller()
        {
            var r = new ReglesAmbiance();
            Passer(ref r, PhaseMeteo.Actif, RenduMeteo.Neige, 12f);
            Assert.That(r.NeigeAuSol, Is.EqualTo(1f).Within(1e-3f));
            Assert.That(r.Mouille, Is.Zero);
            Assert.That(r.Pluie, Is.Zero);
        }

        [TestCase(RenduMeteo.Pluie)]
        [TestCase(RenduMeteo.Neige)]
        public void ToutRevientAvantLEvenementSuivant(RenduMeteo rendu)
        {
            var jardin = AssetDatabase.LoadAssetAtPath<ReglagesMeteo>(CheminJardin);
            var r = new ReglesAmbiance();
            Passer(ref r, PhaseMeteo.Annonce, rendu, jardin.annonce);
            Passer(ref r, PhaseMeteo.Actif, rendu, 20f);
            Assert.That(r.Calme, Is.False);
            Passer(ref r, PhaseMeteo.Calme, RenduMeteo.Aucun, jardin.pauseMin);
            Assert.That(r.Calme, Is.True, "le jardin d'avant, sans reste de neige ni d'eau");
        }

        [Test]
        public void UnEvenementSansRenduNeMontreRien()
        {
            var r = new ReglesAmbiance();
            Passer(ref r, PhaseMeteo.Actif, RenduMeteo.Aucun, 5f);
            Assert.That(r.Calme, Is.True);
        }

        [Test]
        public void LeShaderDesPrecipitationsEstGardeAuBuild()
        {
            var m = Resources.Load<Material>("Precipitation");
            Assert.That(m, Is.Not.Null, "le matériau Resources/Precipitation");
            Assert.That(m.shader.name, Is.EqualTo("Froggy/Precipitation"));
            Assert.That(ShaderUtil.ShaderHasError(m.shader), Is.False);
            foreach (string nom in new[] { "Froggy/CouleurSommet", "Froggy/Eau", "Froggy/Ciel" })
                Assert.That(ShaderUtil.ShaderHasError(Shader.Find(nom)), Is.False, nom);
        }

        [Test]
        public void LeMaillageDesGouttesTientSesPlaces()
        {
            var m = VueMeteo.Gouttes("Gouttes (test)", 50, 3);
            Assert.That(m.vertexCount, Is.EqualTo(200));
            Assert.That(m.bounds.size.x, Is.GreaterThan(1000f), "jamais écarté par la caméra");
            Object.DestroyImmediate(m);
        }
    }
}
