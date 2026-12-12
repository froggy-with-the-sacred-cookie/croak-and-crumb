using System.Collections.Generic;
using Froggy.Deplacement;
using Froggy.Personnages;
using Froggy.Regles;
using Froggy.Template;
using NUnit.Framework;
using UnityEngine;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Les effets visuels du dash (11 décembre 2026) : le poids des chocs dans l'échelle (skill impact-feedback), le temps
    /// des images rémanentes, le déroulé d'un dash (départ, images, traits, dérapage ; un choc coupe le reste), les
    /// bascules (VersionDash), et l'impact du choc qui passe par le retour de la torgnole (étoiles qui tournent le temps
    /// de l'assommement, aucune sur une bousculade). Les préférences de l'éditeur sont remises comme avant.
    /// </summary>
    public class VueDashTests
    {
        private bool depart, remanentes, traits, arrivee, impact, etourdi, poussiere;
        private readonly List<Object> aDetruire = new List<Object>();

        [SetUp]
        public void Preparer()
        {
            depart = VersionDash.Depart;
            remanentes = VersionDash.Remanentes;
            traits = VersionDash.Traits;
            arrivee = VersionDash.Arrivee;
            impact = VersionDash.Impact;
            etourdi = VersionCartoon.Etourdi;
            poussiere = VersionCartoon.Poussiere;
            Tout(true);
            VersionCartoon.Etourdi = VersionCartoon.Poussiere = true;
            VueDash.Graine = 5;
        }

        [TearDown]
        public void Ranger()
        {
            VersionDash.Depart = depart;
            VersionDash.Remanentes = remanentes;
            VersionDash.Traits = traits;
            VersionDash.Arrivee = arrivee;
            VersionDash.Impact = impact;
            VersionCartoon.Etourdi = etourdi;
            VersionCartoon.Poussiere = poussiere;
            VueDash.Graine = 0;
            foreach (var o in aDetruire) if (o != null) Object.DestroyImmediate(o);
            aDetruire.Clear();
        }

        private static void Tout(bool oui) =>
            VersionDash.Depart = VersionDash.Remanentes = VersionDash.Traits = VersionDash.Arrivee = VersionDash.Impact = oui;

        // ---------------------------------------------------------------- Le poids

        [Test]
        public void LesChocsDuDashNePesentPasPlusQueLaTorgnole()
        {
            var t = ReglesImpact.Torgnole;
            var b = ReglesImpact.Bousculade;
            var a = ReglesImpact.Assommement(1.5f);
            Assert.That(b.Gel, Is.LessThan(t.Gel), "la bousculade ne fait rien lâcher : un petit coup");
            Assert.That(b.SecousseRecue, Is.LessThan(t.SecousseRecue));
            Assert.That(b.VibrationRecue, Is.LessThan(t.VibrationRecue));
            Assert.That(a.Gel, Is.LessThanOrEqualTo(t.Gel), "l'assommement non plus : au plus la torgnole");
            Assert.That(a.SecousseRecue, Is.LessThanOrEqualTo(t.SecousseRecue));
            Assert.That(b.SecousseDonnee, Is.LessThan(b.SecousseRecue), "le coup reçu secoue plus que le coup donné");
            Assert.That(b.Etourdi, Is.Zero, "bousculée, pas sonnée : pas d'étoiles");
            Assert.That(a.Etourdi, Is.EqualTo(1.5f), "les étoiles tournent tout l'assommement");
            Assert.That(t.Gel, Is.EqualTo(ReglesImpact.GelTorgnole), "la torgnole ne change pas");
        }

        // ---------------------------------------------------------------- Le temps

        [Test]
        public void UneImageRemanenteSEfface()
        {
            float r = ReglesVueDash.RetardRemanente;
            Assert.That(ReglesVueDash.Remanente(0f), Is.Zero, "posée sur la Froggy, elle ne se montre pas encore");
            Assert.That(ReglesVueDash.Remanente(r), Is.EqualTo(ReglesVueDash.OpaciteRemanente));
            Assert.That(ReglesVueDash.Remanente(r + ReglesVueDash.VieRemanente * 0.5f), Is.LessThan(ReglesVueDash.OpaciteRemanente).And.GreaterThan(0f));
            Assert.That(ReglesVueDash.Remanente(r + ReglesVueDash.VieRemanente), Is.Zero);
            Assert.That(ReglesVueDash.RemanenteFinie(r + ReglesVueDash.VieRemanente), Is.True);
            Assert.That(ReglesVueDash.RemanenteFinie(r * 0.5f), Is.False);
            Assert.That(ReglesVueDash.PartSienne, Is.InRange(0.2f, 1f), "la sienne plus légère, pas effacée");
            Assert.That(ReglesVueDash.RemanentesDues(0f, 0.2f), Is.Zero);
            Assert.That(ReglesVueDash.RemanentesDues(0.2f, 0.2f), Is.EqualTo(ReglesVueDash.MomentsRemanentes.Length));
            var c = ReglesVueDash.CouleurRemanente(Color.red, 0.3f);
            Assert.That(c.a, Is.EqualTo(0.3f));
            Assert.That(c.r, Is.GreaterThan(c.g), "la couleur du joueur reste lisible");
            Assert.That(c.g, Is.GreaterThan(0.2f), "éclaircie vers le crème");
        }

        [Test]
        public void UnDashSeDerouleDuDepartALArrivee()
        {
            var vue = Froggy("Dash").AddComponent<VueDash>();
            vue.Partir(Vector3.forward, 0.2f, 20f);
            Assert.That(vue.Departs, Is.EqualTo(1));
            Assert.That(vue.EnCours, Is.True);
            for (int i = 0; i < 12; i++) vue.Avancer(1f / 50f);   // 0,24 s
            Assert.That(vue.RemanentesPosees, Is.EqualTo(ReglesVueDash.MomentsRemanentes.Length));
            Assert.That(vue.TraitsEmis, Is.EqualTo(ReglesVueDash.TraitsParDash));
            Assert.That(vue.Derapages, Is.EqualTo(1), "il freine à l'arrivée");
            Assert.That(vue.EnCours, Is.False);
            for (int i = 0; i < 60; i++) vue.Avancer(1f / 50f);
            Assert.That(vue.Derapages, Is.EqualTo(1), "un seul dérapage par dash");
        }

        [Test]
        public void UnChocCoupeLeResteDuDash()
        {
            var vue = Froggy("Dash").AddComponent<VueDash>();
            vue.Partir(Vector3.forward, 0.2f, 20f);
            vue.Avancer(0.05f);
            vue.Choc();
            int posees = vue.RemanentesPosees, emis = vue.TraitsEmis;
            for (int i = 0; i < 20; i++) vue.Avancer(1f / 50f);
            Assert.That(vue.RemanentesPosees, Is.EqualTo(posees));
            Assert.That(vue.TraitsEmis, Is.EqualTo(emis));
            Assert.That(vue.Derapages, Is.Zero, "l'impact remplace le dérapage");
        }

        [Test]
        public void ChaqueEffetSeCoupe()
        {
            Tout(false);
            var vue = Froggy("Dash").AddComponent<VueDash>();
            vue.Partir(Vector3.forward, 0.2f, 20f);
            for (int i = 0; i < 15; i++) vue.Avancer(1f / 50f);
            Assert.That(vue.Departs + vue.RemanentesPosees + vue.TraitsEmis + vue.Derapages, Is.Zero);
        }

        // ---------------------------------------------------------------- Le choc

        [Test]
        public void LaBousculadeSecoueSansEtoiles()
        {
            var (dash, a, b) = Partie();
            dash.Appliquer(ChocDash.Bouscule, a, b, Vector3.forward);
            var cible = b.GetComponent<CartoonCoup>();
            Assert.That(cible, Is.Not.Null, "la cible encaisse comme une torgnole");
            Assert.That(cible.Poussieres, Is.EqualTo(1), "poussière au recul");
            Assert.That(cible.Etourdissements, Is.Zero, "pas sonnée");
            Assert.That(a.GetComponent<VueDash>().EnCours, Is.False, "le dash de celle qui percute s'arrête dans ses effets");
        }

        [Test]
        public void DeuxAssommeesVoientLesEtoilesTournerToutLAssommement()
        {
            var (dash, a, b) = Partie();
            dash.Appliquer(ChocDash.DoubleAssomme, a, b, Vector3.forward);
            foreach (var f in new[] { a, b })
            {
                var c = f.GetComponent<CartoonCoup>();
                Assert.That(c.Etourdissements, Is.EqualTo(1), f.name);
                Assert.That(c.DureeEtourdi, Is.EqualTo(dash.Reglages.dureeAssomme), f.name);
            }
            Assert.That(a.transform.Find("Assommée (provisoire)"), Is.Null, "plus les sphères d'avant");
        }

        [Test]
        public void SansImpactLeChocResteCommeAvant()
        {
            VersionDash.Impact = false;
            var (dash, a, b) = Partie();
            dash.Appliquer(ChocDash.Bouscule, a, b, Vector3.forward);
            Assert.That(b.GetComponent<CartoonCoup>(), Is.Null);
            Assert.That(b.GetComponent<RetourCoup>(), Is.Null);
        }

        // ---------------------------------------------------------------- Outils

        private GameObject Froggy(string nom)
        {
            var go = new GameObject(nom);
            aDetruire.Add(go);
            go.AddComponent<BoxCollider>();
            return go;
        }

        private (PartieDash, DeplacementWow, DeplacementWow) Partie()
        {
            var course = ScriptableObject.CreateInstance<TemplateMovementSettings>();
            var wow = ScriptableObject.CreateInstance<ReglagesWow>();
            var reglages = ScriptableObject.CreateInstance<ReglagesDash>();
            reglages.visuelProvisoire = true;   // pour vérifier que l'impact les remplace
            aDetruire.Add(course);
            aDetruire.Add(wow);
            aDetruire.Add(reglages);
            DeplacementWow Une(string nom, Vector3 ou)
            {
                var go = Froggy(nom);
                go.transform.position = ou;
                go.AddComponent<Rigidbody>().isKinematic = true;
                var d = go.AddComponent<DeplacementWow>();
                d.Regler(course, wow);
                return d;
            }
            var a = Une("A", Vector3.zero);
            var b = Une("B", new Vector3(0f, 0f, 1f));
            var go2 = new GameObject("Dash (test)");
            aDetruire.Add(go2);
            var dash = go2.AddComponent<PartieDash>();
            dash.Regler(reglages, new[] { a, b });
            a.gameObject.AddComponent<VueDash>().Partir(Vector3.forward, 0.2f, 20f);
            return (dash, a, b);
        }
    }
}
