using System.Collections.Generic;
using Froggy.Regles;
using NUnit.Framework;
using UnityEngine;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Balises des cookies (8 décembre 2026) : la colonne est discrète de près et pleine au loin, ne devient jamais un
    /// fil, respire dans ses bornes à une phase propre à chaque cookie ; l'icône ne vient qu'au loin ; une balise suit
    /// son cookie, s'efface quand il est ramassé, revient s'il réapparaît ; « Aucune » ne montre rien.
    /// </summary>
    public class BalisesCookiesTests
    {
        private readonly List<Object> aDetruire = new List<Object>();

        [TearDown]
        public void Ranger()
        {
            foreach (var o in aDetruire) if (o != null) Object.DestroyImmediate(o);
            aDetruire.Clear();
        }

        private static readonly ReglagesBalises R = new ReglagesBalises();

        [Test]
        public void LaColonneEstDiscreteDePresEtPleineAuLoin()
        {
            Assert.That(ReglesBalises.Opacite(R, 0f), Is.EqualTo(R.opaciteProche).Within(1e-4f));
            Assert.That(ReglesBalises.Opacite(R, R.procheDebut), Is.EqualTo(R.opaciteProche).Within(1e-4f));
            Assert.That(ReglesBalises.Opacite(R, R.procheFin), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(ReglesBalises.Opacite(R, 200f), Is.EqualTo(1f).Within(1e-4f));
            float avant = 0f;
            for (float d = 0f; d <= 30f; d += .5f)
            {
                float o = ReglesBalises.Opacite(R, d);
                Assert.That(o, Is.GreaterThanOrEqualTo(avant - 1e-5f), $"l'opacité baisse à {d} m");
                avant = o;
            }
        }

        [Test]
        public void LaColonneNeDevientJamaisUnFil()
        {
            Assert.That(ReglesBalises.Largeur(R, 1f), Is.EqualTo(R.largeur).Within(1e-4f));
            foreach (float d in new[] { 10f, 40f, 80f, 150f })
            {
                float largeur = ReglesBalises.Largeur(R, d);
                Assert.That(largeur, Is.GreaterThanOrEqualTo(R.largeur));
                Assert.That(largeur / d, Is.GreaterThanOrEqualTo(R.largeurAngulaire - 1e-5f), $"trop fine vue de {d} m");
            }
        }

        [Test]
        public void LIconeNeVientQuAuLoin()
        {
            Assert.That(ReglesBalises.OpaciteIcone(R, 5f), Is.EqualTo(0f));
            Assert.That(ReglesBalises.OpaciteIcone(R, R.iconeDebut), Is.EqualTo(0f).Within(1e-4f));
            Assert.That(ReglesBalises.OpaciteIcone(R, R.iconeFin), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(ReglesBalises.OpaciteIcone(R, 70f), Is.EqualTo(1f));
        }

        [Test]
        public void ChaqueCookieRespireASaPhaseDansSesBornes()
        {
            var a = new Vector3(3.2f, .6f, -7.5f);
            var b = new Vector3(-12f, .6f, 20.4f);
            Assert.That(ReglesBalises.Phase(a), Is.EqualTo(ReglesBalises.Phase(a)), "la phase doit être stable");
            Assert.That(ReglesBalises.Phase(a), Is.Not.EqualTo(ReglesBalises.Phase(b)).Within(1e-3f), "deux cookies en phase");
            Assert.That(ReglesBalises.Phase(a), Is.InRange(0f, Mathf.PI * 2f));
            for (float t = 0f; t < 5f; t += .05f)
                Assert.That(ReglesBalises.Souffle(R, t, ReglesBalises.Phase(a)), Is.InRange(1f - R.respiration - 1e-5f, 1f + R.respiration + 1e-5f));
        }

        [Test]
        public void EntreeEtSortieSontAmorties()
        {
            Assert.That(ReglesBalises.Amorti(0f, .5f), Is.EqualTo(0f));
            Assert.That(ReglesBalises.Amorti(.25f, .5f), Is.InRange(.3f, .7f));
            Assert.That(ReglesBalises.Amorti(.5f, .5f), Is.EqualTo(1f));
            Assert.That(ReglesBalises.Amorti(0f, 0f), Is.EqualTo(1f));
        }

        [Test]
        public void LIconeVaPresDeLHorizonMaisPasSousLeHud()
        {
            Assert.That(BalisesCookies.DansLaZone(new Vector3(.5f, .81f, 40f)), Is.True, "l'horizon, en troisième personne");
            Assert.That(BalisesCookies.DansLaZone(new Vector3(.5f, .93f, 40f)), Is.False, "sous les scores et le minuteur");
            Assert.That(BalisesCookies.DansLaZone(new Vector3(.9f, .1f, 40f)), Is.False, "sous les capacités");
            Assert.That(BalisesCookies.DansLaZone(new Vector3(.5f, .5f, -10f)), Is.False, "derrière la caméra");
        }

        // ---------------------------------------------------------------- Dans une scène

        private (BalisesCookies balises, Camera cam) Monter(BalisesCookies.Mode mode)
        {
            var go = new GameObject("Balises (test)");
            aDetruire.Add(go);
            var balises = go.AddComponent<BalisesCookies>();
            balises.ModeImpose = mode;
            var cam = new GameObject("Caméra (test)").AddComponent<Camera>();
            aDetruire.Add(cam.gameObject);
            cam.transform.SetPositionAndRotation(new Vector3(0f, 2f, -40f), Quaternion.identity);
            return (balises, cam);
        }

        private Transform Cookie(Vector3 position)
        {
            var go = new GameObject("Cookie");
            aDetruire.Add(go);
            go.transform.position = position;
            return go.transform;
        }

        [Test]
        public void UneBaliseSuitSonCookieEtSEffaceQuandIlEstRamasse()
        {
            var (balises, cam) = Monter(BalisesCookies.Mode.ColonneEtIcone);
            var cookie = Cookie(new Vector3(0f, .6f, 0f));
            var liste = new List<Transform> { cookie };

            balises.Mettre(cam, liste, 0f);
            balises.Mettre(cam, liste, 2f);
            LineRenderer colonne = balises.ColonneDe(cookie);
            Assert.That(colonne, Is.Not.Null);
            Assert.That(colonne.enabled, Is.True);
            Assert.That(colonne.positionCount, Is.GreaterThan(4), "à 2 points, le dégradé ne se lit qu'aux bouts, transparents");
            Assert.That(colonne.GetPosition(colonne.positionCount - 1).y - colonne.GetPosition(0).y, Is.EqualTo(balises.Reglages.hauteur).Within(.01f));
            // au point du milieu, le dégradé n'est pas transparent
            float milieu = (float)(colonne.positionCount / 2) / (colonne.positionCount - 1);
            Assert.That(colonne.colorGradient.Evaluate(milieu).a, Is.GreaterThan(.2f));
            Assert.That(colonne.GetPosition(0).y, Is.GreaterThan(cookie.position.y), "la colonne part au-dessus du cookie");
            Assert.That(cookie.childCount, Is.EqualTo(0), "les balises n'ajoutent rien au cookie");

            // à 40 m : l'icône est là, au-dessus du cookie, dans l'écran
            RectTransform icone = balises.IconeDe(cookie);
            Assert.That(icone, Is.Not.Null);
            Assert.That(icone.gameObject.activeSelf, Is.True);
            Assert.That(icone.anchorMin.x, Is.EqualTo(.5f).Within(.02f));

            // ramassé : la balise s'efface, puis disparaît
            liste.Clear();
            balises.Mettre(cam, liste, 2.1f);
            Assert.That(balises.Nombre, Is.EqualTo(1), "elle s'efface d'abord");
            balises.Mettre(cam, liste, 2.1f + balises.Reglages.disparition + .01f);
            Assert.That(balises.Nombre, Is.EqualTo(0));
            Assert.That(colonne == null, Is.True, "la colonne est détruite");

            // le cookie revient au même point : sa balise aussi
            liste.Add(cookie);
            balises.Mettre(cam, liste, 5f);
            Assert.That(balises.Nombre, Is.EqualTo(1));
        }

        [Test]
        public void DePresLaColonneSeFaitDiscreteEtLIconeSEfface()
        {
            var (balises, cam) = Monter(BalisesCookies.Mode.ColonneEtIcone);
            var loin = Cookie(new Vector3(0f, .6f, 20f));
            var pres = Cookie(new Vector3(0f, .6f, -37f));
            var liste = new List<Transform> { loin, pres };
            balises.Mettre(cam, liste, 0f);
            balises.Mettre(cam, liste, 2f);
            Assert.That(balises.ColonneDe(pres).widthMultiplier, Is.LessThan(balises.ColonneDe(loin).widthMultiplier));
            var bloc = new MaterialPropertyBlock();
            balises.ColonneDe(pres).GetPropertyBlock(bloc);
            float alphaPres = bloc.GetColor("_BaseColor").a;
            balises.ColonneDe(loin).GetPropertyBlock(bloc);
            Assert.That(alphaPres, Is.LessThan(bloc.GetColor("_BaseColor").a));
            RectTransform iconePres = balises.IconeDe(pres);
            Assert.That(iconePres == null || !iconePres.gameObject.activeSelf, Is.True, "pas d'icône à 3 m");
        }

        [Test]
        public void LaColonneAUnMateriauQuiSAfficheEnUrp()
        {
            // Sprites/Default ne rend rien sur un LineRenderer en URP : le matériau est un asset URP, gardé par le build
            var m = Resources.Load<Material>(BalisesCookies.CheminMatiere);
            Assert.That(m, Is.Not.Null, "Resources/" + BalisesCookies.CheminMatiere + " manque");
            StringAssert.StartsWith("Universal Render Pipeline/", m.shader.name);

            var (balises, cam) = Monter(BalisesCookies.Mode.Colonne);
            var cookie = Cookie(new Vector3(0f, .6f, 0f));
            balises.Mettre(cam, new List<Transform> { cookie }, 0f);
            StringAssert.StartsWith("Universal Render Pipeline/", balises.ColonneDe(cookie).sharedMaterial.shader.name);
        }

        [Test]
        public void AucuneNeMontreRienEtColonneSeulePasDIcone()
        {
            var (aucune, cam) = Monter(BalisesCookies.Mode.Aucune);
            var cookie = Cookie(new Vector3(0f, .6f, 0f));
            var liste = new List<Transform> { cookie };
            aucune.Mettre(cam, liste, 0f);
            aucune.Mettre(cam, liste, 2f);
            Assert.That(aucune.ColonneDe(cookie) == null || !aucune.ColonneDe(cookie).enabled, Is.True);
            Assert.That(aucune.IconeDe(cookie) == null || !aucune.IconeDe(cookie).gameObject.activeSelf, Is.True);

            aucune.ModeImpose = BalisesCookies.Mode.Colonne;
            aucune.Mettre(cam, liste, 3f);
            Assert.That(aucune.ColonneDe(cookie).enabled, Is.True);
            Assert.That(aucune.IconeDe(cookie) == null || !aucune.IconeDe(cookie).gameObject.activeSelf, Is.True);
        }
    }
}
