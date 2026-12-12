using System;
using System.Collections.Generic;
using System.Linq;
using Froggy.Audio;
using Froggy.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Le mouvement et les sons des menus (12 décembre 2026) : le ressort se pose à toutes les fréquences d'image, un clic
    /// ne se perd jamais parce qu'un bouton bouge, le réglage du joueur coupe tout, et un son ne part que si le joueur a agi.
    /// </summary>
    public class MouvementPeauTests
    {
        private GameObject parent;
        private readonly List<IdSon> sons = new List<IdSon>();

        [SetUp]
        public void Preparer()
        {
            parent = new GameObject("Parent", typeof(RectTransform), typeof(Canvas));
            ThemePeau.Impose = true;
            MouvementPeau.Impose = true;
            sons.Clear();
            SonsMenu.Demande += Noter;
        }

        [TearDown]
        public void Ranger()
        {
            SonsMenu.Demande -= Noter;
            ThemePeau.Impose = null;
            MouvementPeau.Impose = null;
            UnityEngine.Object.DestroyImmediate(parent);
        }

        private void Noter(IdSon son) => sons.Add(son);

        private Button Bouton(out FocusPeau focus, float largeur = 400f)
        {
            var o = new GameObject("Bouton", typeof(RectTransform), typeof(Image), typeof(Button));
            o.transform.SetParent(parent.transform, false);
            ((RectTransform)o.transform).sizeDelta = new Vector2(largeur, 80f);
            var b = o.GetComponent<Button>();
            focus = FocusPeau.Poser(b, Color.black, .5f);
            return b;
        }

        // ---------------------------------------------------------------- Les règles

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(240)]
        public void LeRessortDepassePuisSePoseATouteFrequence(int images)
        {
            var r = new Ressort(1f);
            float haut = 0f, pose = -1f;
            for (int i = 0; i < images * 2; i++)
            {
                r.Avancer(1.04f, 5.5f, .5f, 1f / images);
                haut = Mathf.Max(haut, r.Valeur);
                if (!r.Pose(1.04f)) pose = -1f;
                else if (pose < 0f) pose = (i + 1f) / images;
            }
            Assert.That(haut, Is.InRange(1.042f, 1.052f), "il dépasse un peu, sans partir au loin");
            Assert.That(pose, Is.InRange(0f, .6f), "il se pose");
        }

        [Test]
        public void UnLongGelNeFaitPasExploserLeRessort()
        {
            var r = new Ressort(0f);
            for (int i = 0; i < 60; i++)
            {
                r.Avancer(1f, 9f, .35f, 5f);
                Assert.That(r.Valeur, Is.InRange(-.1f, 2f));
            }
            Assert.That(r.Pose(1f), Is.True);
        }

        [TestCase(1200f, 300f)]
        [TestCase(400f, 80f)]
        [TestCase(60f, 60f)]
        public void LAppuiResteDansLaFourchetteEtRepondVite(float l, float h)
        {
            var cote = new Vector2(l, h);
            Assert.That(1f - ReglesMouvement.Enfonce(cote), Is.InRange(.95f, .98f));
            Assert.That(1f + ReglesMouvement.Gonfle(cote), Is.InRange(1.02f, 1.06f));
            var r = new Ressort(1f + ReglesMouvement.Gonfle(cote));
            float but = 1f - ReglesMouvement.Enfonce(cote), depart = r.Valeur;
            for (float t = 0f; t < .1f; t += 1f / 60f) r.Avancer(but, 9f, .9f, 1f / 60f);
            Assert.That((depart - r.Valeur) / (depart - but), Is.GreaterThan(.9f), "enfoncé en un dixième de seconde");
        }

        [TestCase(400f, .95f)]
        [TestCase(60f, .9f)]
        public void LeBordDUnBoutonEcraseResteCliquable(float cote, float echelle)
        {
            float bord = (cote * .5f + ReglesMouvement.Rattrapage(cote, echelle)) * echelle;
            Assert.That(bord, Is.EqualTo(cote * .5f).Within(.01f));
            Assert.That(ReglesMouvement.Rattrapage(cote, 1.05f), Is.Zero, "gonflé, il n'a rien à rattraper");
        }

        [Test]
        public void UnEcranArriveSansFaireAttendre()
        {
            Assert.That(ReglesMouvement.Cascade(0f), Is.Zero);
            Assert.That(ReglesMouvement.Cascade(-50f), Is.Zero);
            Assert.That(ReglesMouvement.Cascade(600f), Is.GreaterThan(ReglesMouvement.Cascade(200f)), "ce qui est près du clic arrive d'abord");
            Assert.That(ReglesMouvement.Cascade(99999f), Is.EqualTo(ReglesMouvement.CascadeMax));
            Assert.That(ReglesMouvement.CascadeMax, Is.LessThanOrEqualTo(.2f));
        }

        [Test]
        public void LeNonEtLeSautFinissentOuIlsOntCommence()
        {
            Assert.That(ReglesMouvement.Non(0f, 400f), Is.Zero.Within(1e-4f));
            Assert.That(ReglesMouvement.Non(ReglesMouvement.DureeNon, 400f), Is.Zero);
            float bas = 0f, haut = 0f, sommet = 0f;
            for (float t = 0f; t < ReglesMouvement.DureeNon; t += .005f)
            {
                bas = Mathf.Min(bas, ReglesMouvement.Non(t, 400f));
                haut = Mathf.Max(haut, ReglesMouvement.Non(t, 400f));
            }
            Assert.That(bas, Is.InRange(-6f, -1.5f), "il tourne la tête des deux côtés");
            Assert.That(haut, Is.InRange(1.5f, 6f));

            foreach (float t in new[] { -1f, 0f, ReglesMouvement.DureeSaut, 9f })
            {
                ReglesMouvement.Saut(t, out float h, out float e);
                Assert.That(h, Is.Zero);
                Assert.That(e, Is.Zero);
            }
            for (float t = 0f; t <= ReglesMouvement.DureeSaut; t += .01f)
            {
                ReglesMouvement.Saut(t, out float h, out float e);
                sommet = Mathf.Max(sommet, h);
                Assert.That(h, Is.InRange(0f, 1f));
                Assert.That(Mathf.Abs(e), Is.LessThanOrEqualTo(.111f));
            }
            Assert.That(sommet, Is.GreaterThan(.98f));
        }

        // ---------------------------------------------------------------- Le réglage du joueur

        [Test]
        public void LeReglageDoseLeMouvementEtLeCoupe()
        {
            Assert.That(MouvementPeau.Doser(true, true, 0f), Is.Zero, "« Menus animés » à zéro");
            Assert.That(MouvementPeau.Doser(true, true, .5f), Is.EqualTo(.5f));
            Assert.That(MouvementPeau.Doser(true, true, 1f), Is.EqualTo(1f));
            Assert.That(MouvementPeau.Doser(false, true, 1f), Is.Zero, "bascule de l'éditeur");
            Assert.That(MouvementPeau.Doser(true, false, 1f), Is.Zero, "hors du jeu");
            Assert.That(MouvementPeau.Amorti(.4f, 0f), Is.EqualTo(1f), "sans mouvement, aucun rebond");
            Assert.That(MouvementPeau.Amorti(.4f, 1f), Is.EqualTo(.4f));

            var r = new ReglagesJoueur { animationsMenus = 7f };
            r.Borner();
            Assert.That(r.animationsMenus, Is.EqualTo(1f));
            r.animationsMenus = -1f;
            r.Borner();
            Assert.That(r.animationsMenus, Is.Zero);
            Assert.That(new ReglagesJoueur().animationsMenus, Is.EqualTo(1f));
        }

        [Test]
        public void SansMouvementLeSurvolEtLAppuiSeVoientQuandMeme()
        {
            Button b = Bouton(out FocusPeau f);
            f.OnSelect(new BaseEventData(null));
            float focus = b.transform.localScale.x;
            Assert.That(focus, Is.GreaterThan(1.005f));
            f.OnPointerEnter(new PointerEventData(null));
            Assert.That(b.transform.localScale.x, Is.EqualTo(1f + ReglesMouvement.Gonfle(new Vector2(400f, 80f))).Within(1e-4f));
            Assert.That(b.transform.localScale.x, Is.GreaterThan(focus + .005f), "la souris se voit même sur le bouton qui a déjà le focus");
            f.OnPointerDown(new PointerEventData(null));
            Assert.That(b.transform.localScale.x, Is.LessThan(1f));
            f.OnPointerUp(new PointerEventData(null));
            f.OnPointerExit(new PointerEventData(null));
            f.OnDeselect(new BaseEventData(null));
            Assert.That(b.transform.localScale.x, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(b.transform.localEulerAngles.z, Is.Zero);
        }

        // ---------------------------------------------------------------- Les sons

        [Test]
        public void LeSurvolNeSonneQueSiLeJoueurABouge()
        {
            Bouton(out FocusPeau f);
            f.OnPointerEnter(new PointerEventData(null));   // un écran s'ouvre sous une souris immobile
            f.OnSelect(new BaseEventData(null));            // l'écran donne lui-même le focus
            Assert.That(sons, Is.Empty);
            f.OnPointerEnter(new PointerEventData(null) { delta = new Vector2(3f, 0f) });
            f.OnSelect(new AxisEventData(null));            // flèches, croix ou stick
            Assert.That(sons, Is.EqualTo(new[] { IdSon.MenuSurvol, IdSon.MenuSurvol }));
        }

        [Test]
        public void LeClicSonneUneFoisEtUnBoutonGriseDitNon()
        {
            Button b = Bouton(out FocusPeau f);
            f.OnPointerDown(new PointerEventData(null));
            f.OnPointerUp(new PointerEventData(null));
            f.OnSubmit(new BaseEventData(null));
            Assert.That(sons, Is.EqualTo(new[] { IdSon.MenuClic, IdSon.MenuClic }), "souris, puis Entrée");

            sons.Clear();
            f.Son = null;   // un onglet : la barre a son propre son
            f.OnPointerDown(new PointerEventData(null));
            f.OnPointerUp(new PointerEventData(null));
            Assert.That(sons, Is.Empty);

            b.interactable = false;
            f.OnPointerEnter(new PointerEventData(null) { delta = Vector2.right });
            Assert.That(sons, Is.Empty, "grisé, il ne promet rien");
            f.OnPointerDown(new PointerEventData(null));
            Assert.That(sons, Is.EqualTo(new[] { IdSon.MenuRefus }));
            f.OnPointerDown(new PointerEventData(null) { button = PointerEventData.InputButton.Right });
            Assert.That(sons.Count, Is.EqualTo(1), "le clic droit ne fait rien");
        }

        [Test]
        public void LaBasculeEtLAncienStyleSontMuets()
        {
            Bouton(out FocusPeau f);
            MouvementPeau.Impose = false;
            f.OnPointerDown(new PointerEventData(null));
            MouvementPeau.Impose = true;
            ThemePeau.Impose = false;
            f.OnPointerDown(new PointerEventData(null));
            Assert.That(sons, Is.Empty);
        }

        [TestCase("Retour à l'accueil", IdSon.MenuRetour)]
        [TestCase("Annuler", IdSon.MenuRetour)]
        [TestCase("Quitter la partie", IdSon.MenuRetour)]
        [TestCase("Jouer", IdSon.MenuClic)]
        [TestCase(null, IdSon.MenuClic)]
        public void CeQuiRameneEnArriereDescend(string texte, IdSon attendu) => Assert.That(SonsMenu.DuBouton(texte), Is.EqualTo(attendu));

        /// <summary>
        /// Un bouton nouveau, dans n'importe quel écran, passe par FocusPeau : sinon il est muet et immobile. Seule
        /// exception, le code d'un salon, qui montre son focus case par case et a ses sons à lui.
        /// </summary>
        [Test]
        public void ChaqueBoutonDesEcransAUnFocus()
        {
            var oublies = new List<string>();
            foreach (Type t in typeof(EcranMenu).Assembly.GetTypes().Where(t => !t.IsAbstract && typeof(EcranMenu).IsAssignableFrom(t)))
            {
                var ecran = (EcranMenu)typeof(EcranMenu).GetMethod("Creer").MakeGenericMethod(t)
                    .Invoke(null, new object[] { t.Name, parent.transform, null, new FabriqueMenu(null) });
                foreach (Selectable s in ecran.GetComponentsInChildren<Selectable>(true))
                    if (!(s is SaisieCode) && !s.TryGetComponent(out FocusPeau _)) oublies.Add(t.Name + " : " + s.name);
            }
            Assert.That(oublies, Is.Empty);
        }

        [Test]
        public void ChaqueSonDeMenuEstPartoutPareil()
        {
            foreach (string banque in new[] { "Froggy_Sons", "Froggy_Sons_ElevenLabs" })
            {
                var catalogue = UnityEditor.AssetDatabase.LoadAssetAtPath<CatalogueSons>("Assets/Froggy/Audio/" + banque + ".asset");
                foreach (IdSon id in Enum.GetValues(typeof(IdSon)))
                {
                    if (!id.ToString().StartsWith("Menu")) continue;
                    var son = catalogue.Evenements.Single(s => s.id == id);
                    Assert.That(son.spatialisation, Is.Zero, banque + " " + id);
                    Assert.That(son.volume, Is.InRange(.05f, 1f), banque + " " + id);
                }
            }
        }
    }
}
