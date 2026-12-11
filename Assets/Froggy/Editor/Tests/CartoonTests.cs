using System.Collections.Generic;
using System.Linq;
using Froggy.Interface;
using Froggy.Personnages;
using Froggy.Regles;
using Froggy.Socle;
using NUnit.Framework;
using UnityEngine;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Les éléments cartoon de la torgnole (11 décembre 2026) : le dessin des étoiles, l'étoile d'impact à la place de
    /// l'anneau et dosée par « flashs », les étoiles qui tournent (autour de la tête, relancées et pas empilées), les traits
    /// de vitesse pendant le geste seulement, l'onomatopée jamais deux fois la même et coupée par défaut, chaque bascule
    /// qui coupe son élément, et rien avec la torgnole d'avant.
    /// </summary>
    public class CartoonTests
    {
        private readonly List<Object> aDetruire = new List<Object>();
        private bool torgnoleAvant, etoile, etourdi, traits, poussiere, onomatopee;

        [SetUp]
        public void Preparer()
        {
            torgnoleAvant = VersionGestes.TorgnoleAvant;
            etoile = VersionCartoon.Etoile;
            etourdi = VersionCartoon.Etourdi;
            traits = VersionCartoon.Traits;
            poussiere = VersionCartoon.Poussiere;
            onomatopee = VersionCartoon.Onomatopee;
            VersionGestes.TorgnoleAvant = false;
            Tout(true);
            Ressenti.Oublier();
            Impacts.Oublier();
        }

        [TearDown]
        public void Ranger()
        {
            VersionGestes.TorgnoleAvant = torgnoleAvant;
            VersionCartoon.Etoile = etoile;
            VersionCartoon.Etourdi = etourdi;
            VersionCartoon.Traits = traits;
            VersionCartoon.Poussiere = poussiere;
            VersionCartoon.Onomatopee = onomatopee;
            Ressenti.Oublier();
            Impacts.Oublier();
            foreach (var o in aDetruire) if (o != null) Object.DestroyImmediate(o);
            aDetruire.Clear();
        }

        private static void Tout(bool oui)
        {
            VersionCartoon.Etoile = VersionCartoon.Etourdi = VersionCartoon.Traits = VersionCartoon.Poussiere = oui;
            VersionCartoon.Onomatopee = oui;
        }

        private GameObject Objet(string nom)
        {
            var go = new GameObject(nom);
            aDetruire.Add(go);
            return go;
        }

        // ── le dessin ──

        [TestCase(8, 0.5f, false)]
        [TestCase(7, 0.44f, false)]
        [TestCase(5, 0.48f, true)]
        public void UneEtoileAAutantDeBranchesQueVoulu(int branches, float creux, bool reguliere)
        {
            // un tour à mi-chemin du creux et du bout : on entre dans une branche autant de fois qu'il y en a
            float r = (creux + 0.86f) * 0.5f;
            int entrees = 0;
            bool avant = ReglesImpact.DansEtoile(r, 0f, branches, creux, reguliere);
            const int pas = 1440;
            for (int i = 1; i <= pas; i++)
            {
                float a = i * 2f * Mathf.PI / pas;
                bool dedans = ReglesImpact.DansEtoile(r * Mathf.Cos(a), r * Mathf.Sin(a), branches, creux, reguliere);
                if (dedans && !avant) entrees++;
                avant = dedans;
            }
            Assert.That(entrees, Is.EqualTo(branches));
            Assert.That(ReglesImpact.DansEtoile(0f, 0f, branches, creux, reguliere), Is.True, "le cœur est plein");
            Assert.That(ReglesImpact.DansEtoile(0.99f, 0.1f, branches, creux, reguliere), Is.False, "rien au-delà du bout");
        }

        [Test]
        public void LesDeuxEtoilesDImpactSontDifferentes()
        {
            Assert.That(ReglesImpact.EtoilesImpact.Length, Is.GreaterThanOrEqualTo(2), "deux dessins, jamais le même de suite");
            Assert.That(ReglesImpact.EtoilesImpact.Select(e => e.branches).Distinct().Count(), Is.EqualTo(ReglesImpact.EtoilesImpact.Length));
        }

        // ── l'étoile d'impact ──

        [Test]
        public void LEtoileRemplaceLAnneauEtSuitLeReglageFlashs()
        {
            Assert.That(ReglesImpact.Eclat(true, 1f), Is.EqualTo((ReglesImpact.FormeEclat.Etoile, 1f)));
            Assert.That(ReglesImpact.Eclat(false, 1f), Is.EqualTo((ReglesImpact.FormeEclat.Anneau, 0.85f)), "l'anneau d'avant, inchangé");
            Assert.That(ReglesImpact.Eclat(true, 0f).forme, Is.EqualTo(ReglesImpact.FormeEclat.Aucune), "« flashs » à 0 coupe");
            Assert.That(ReglesImpact.Eclat(false, 0f).forme, Is.EqualTo(ReglesImpact.FormeEclat.Aucune));
            var (forme, alpha) = ReglesImpact.Eclat(true, 0.5f);
            Assert.That(forme, Is.EqualTo(ReglesImpact.FormeEclat.Etoile));
            Assert.That(alpha, Is.EqualTo(0.5f).Within(1e-6f), "à moitié à 0,5");
        }

        // ── les étoiles qui tournent ──

        [Test]
        public void LesEtoilesTournentAutourDeLaTeteSansSeSuperposer()
        {
            const int n = ReglesImpact.EtoilesEtourdi;
            for (float t = 0f; t < ReglesImpact.DureeEtourdi; t += 0.05f)
            {
                var pos = Enumerable.Range(0, n).Select(i => ReglesImpact.Etourdi(i, n, t, 0.7f)).ToArray();
                foreach (var p in pos)
                {
                    Assert.That(new Vector2(p.x, p.z).magnitude, Is.EqualTo(1f).Within(1e-4f), "sur le cercle");
                    Assert.That(Mathf.Abs(p.y), Is.LessThanOrEqualTo(0.18f + 1e-5f), "une petite houle");
                }
                for (int i = 0; i < n; i++)
                    for (int j = i + 1; j < n; j++)
                        Assert.That(Vector3.Distance(pos[i], pos[j]), Is.GreaterThan(1f), "chacune sa place");
            }
            Assert.That(Vector3.Distance(ReglesImpact.Etourdi(0, n, 0f, 0.7f), ReglesImpact.Etourdi(0, n, 0.1f, 0.7f)), Is.GreaterThan(0.3f),
                "elles tournent");
            Assert.That(Vector3.Distance(ReglesImpact.Etourdi(0, n, 0f, 0.7f), ReglesImpact.Etourdi(0, n, 0f, 2.1f)), Is.GreaterThan(0.3f),
                "la phase tirée au coup les décale d'un coup à l'autre");
        }

        [Test]
        public void LesEtoilesJaillissentPuisDisparaissent()
        {
            Assert.That(ReglesImpact.EchelleEtourdi(0f), Is.EqualTo(0f));
            float max = 0f;
            for (float t = 0f; t <= 0.2f; t += 0.005f) max = Mathf.Max(max, ReglesImpact.EchelleEtourdi(t));
            Assert.That(max, Is.InRange(1f, 1.2f), "elles dépassent un peu avant de se poser");
            Assert.That(ReglesImpact.EchelleEtourdi(0.5f), Is.EqualTo(1f).Within(1e-5f));
            Assert.That(ReglesImpact.EchelleEtourdi(ReglesImpact.DureeEtourdi - 0.1f), Is.InRange(0.01f, 0.99f), "elles rapetissent");
            Assert.That(ReglesImpact.EchelleEtourdi(ReglesImpact.DureeEtourdi), Is.EqualTo(0f));
        }

        [Test]
        public void UnDeuxiemeCoupRelanceLesEtoilesSansLesEmpiler()
        {
            var c = Objet("Cible").AddComponent<CartoonCoup>();
            c.Encaisser(Vector3.up, Vector3.forward, 1f, 0.07f);
            Assert.That(c.Etourdi, Is.True);
            c.Avancer(0.7f);
            c.Encaisser(Vector3.up, Vector3.forward, 1f, 0.07f);
            Assert.That(c.Etourdissements, Is.EqualTo(2));
            Assert.That(c.DepuisEtourdi, Is.EqualTo(0f), "relancées");
            c.Avancer(ReglesImpact.DureeEtourdi - 0.05f);
            Assert.That(c.Etourdi, Is.True, "une seconde après le dernier coup, pas plus");
            c.Avancer(0.1f);
            Assert.That(c.Etourdi, Is.False);
        }

        // ── les traits de vitesse ──

        [Test]
        public void LesTraitsSuiventLeGesteJusquAuContact()
        {
            float contact = ReglesImpact.ContactTorgnole;
            Assert.That(ReglesImpact.Traits(0.05f, contact), Is.False, "pas pendant l'armée");
            Assert.That(ReglesImpact.Traits(0.15f, contact), Is.True, "pendant la frappe");
            Assert.That(ReglesImpact.Traits(contact, contact), Is.True, "au contact");
            Assert.That(ReglesImpact.Traits(contact + 0.1f, contact), Is.False, "plus après");

            var c = Objet("Frappeur").AddComponent<CartoonCoup>();
            c.Elan(contact);
            Assert.That(c.TraitsTraces, Is.False);
            c.Avancer(0.12f);
            Assert.That(c.TraitsTraces, Is.True);
            c.Avancer(0.2f);
            Assert.That(c.TraitsTraces, Is.False);
        }

        [Test]
        public void LeFrappeurTraceSesTraitsQuIlToucheOuNon()
        {
            var partie = Objet("Gestes (test)").AddComponent<GestesPartie>();
            var frappeur = Objet("Frappeur").AddComponent<CartoonCoup>();
            var cible = Objet("Cible");
            cible.AddComponent<PorteurCookies>();
            partie.Reagir(new EvenementPartie(TypeEvenement.CoupDonne, frappeur.gameObject, cible, Vector3.zero));
            partie.Reagir(new EvenementPartie(TypeEvenement.CoupDonne, frappeur.gameObject, null, Vector3.zero));
            Assert.That(frappeur.Elans, Is.EqualTo(2), "touché, puis raté");

            VersionGestes.TorgnoleAvant = true;
            partie.Reagir(new EvenementPartie(TypeEvenement.CoupDonne, frappeur.gameObject, cible, Vector3.zero));
            Assert.That(frappeur.Elans, Is.EqualTo(2), "rien avec la torgnole d'avant");
        }

        // ── l'onomatopée ──

        [Test]
        public void JamaisDeuxFoisLeMemeMot()
        {
            var h = new System.Random(3);
            int precedent = -1;
            var vus = new HashSet<int>();
            for (int i = 0; i < 200; i++)
            {
                int m = ReglesImpact.Mot(precedent, h);
                Assert.That(m, Is.InRange(0, ReglesImpact.Mots.Length - 1));
                Assert.That(m, Is.Not.EqualTo(precedent));
                vus.Add(m);
                precedent = m;
            }
            Assert.That(vus.Count, Is.EqualTo(ReglesImpact.Mots.Length), "tous servent");
            Assert.That(VersionCartoon.DefautOnomatopee, Is.False, "en option, coupée par défaut (TODOLIST)");
        }

        // ── la cible, au contact ──

        [Test]
        public void ToutPartAuContactPasALAppui()
        {
            var go = Objet("Cible");
            var retour = go.AddComponent<RetourCoup>();
            var c = go.AddComponent<CartoonCoup>();
            retour.Encaisser(ReglesImpact.ContactTorgnole, Vector3.forward, null, new ReglagesJoueur());
            Assert.That(c.Etourdissements + c.Poussieres + c.Mots, Is.EqualTo(0), "la main n'a pas touché");
            retour.Avancer(ReglesImpact.ContactTorgnole + 0.01f);
            Assert.That(c.Etourdissements, Is.EqualTo(1));
            Assert.That(c.Poussieres, Is.EqualTo(1));
            Assert.That(c.Mots, Is.EqualTo(1));
            Assert.That(ReglesImpact.Mots, Does.Contain(c.DernierMot));
        }

        [Test]
        public void ChaqueBasculeCoupeSonElement()
        {
            Tout(false);
            var go = Objet("Cible");
            var retour = go.AddComponent<RetourCoup>();
            var c = go.AddComponent<CartoonCoup>();
            retour.Encaisser(0f, Vector3.forward, null, new ReglagesJoueur());
            c.Elan(ReglesImpact.ContactTorgnole);
            Assert.That(c.Etourdissements + c.Poussieres + c.Mots + c.Elans, Is.EqualTo(0));
            Assert.That(ReglesImpact.Eclat(VersionCartoon.Etoile, 1f).forme, Is.EqualTo(ReglesImpact.FormeEclat.Anneau),
                "l'étoile décochée remet l'anneau");

            VersionCartoon.Etourdi = true;
            retour.Encaisser(0f, Vector3.forward, null, new ReglagesJoueur());
            Assert.That(c.Etourdissements, Is.EqualTo(1));
            Assert.That(c.Poussieres + c.Mots, Is.EqualTo(0), "les autres restent coupés");
        }

        [Test]
        public void LaTorgnoleDAvantNaAucunElementCartoon()
        {
            VersionGestes.TorgnoleAvant = true;
            var partie = Objet("Gestes (test)").AddComponent<GestesPartie>();
            var frappeur = Objet("Frappeur");
            var cible = Objet("Cible");
            cible.AddComponent<PorteurCookies>();
            var cf = frappeur.AddComponent<CartoonCoup>();
            var cc = cible.AddComponent<CartoonCoup>();
            cible.AddComponent<RetourCoup>();
            partie.Reagir(new EvenementPartie(TypeEvenement.CoupDonne, frappeur, cible, Vector3.zero));
            cible.GetComponent<RetourCoup>().Avancer(1f);
            Assert.That(cf.Elans + cc.Etourdissements + cc.Poussieres + cc.Mots, Is.EqualTo(0));
        }
    }
}
