using System.Collections.Generic;
using Froggy.Audio;
using Froggy.Objets;
using Froggy.Regles;
using Froggy.Socle;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Froggy.Outils.Tests
{
    /// <summary>Les sons en partie (#157) : quel son pour quel événement, et le lecteur que le jeu pose tout seul.</summary>
    public sealed class SonsEnJeuTests
    {
        private readonly List<Object> crees = new();
        private readonly List<(IdSon son, Vector3 ou)> sons = new();

        [TearDown]
        public void Ranger()
        {
            foreach (var o in crees) if (o != null) Object.DestroyImmediate(o);
            crees.Clear();
            sons.Clear();
        }

        private GameObject Froggy(string nom, Vector3 ou)
        {
            var go = new GameObject(nom);
            go.transform.position = ou;
            go.AddComponent<PorteurCookies>();
            crees.Add(go);
            return go;
        }

        private List<IdSon> Sons(EvenementPartie e, bool miroir = false, params PorteurCookies[] joueurs)
        {
            sons.Clear();
            SonsPartie.SonsDe(e, miroir, joueurs, sons);
            return sons.ConvertAll(s => s.son);
        }

        // ---------------------------------------------------------------- torgnole

        [Test]
        public void UneTorgnoleQuiToucheSonneLElanPuisLeCoup()
        {
            GameObject frappeur = Froggy("frappeur", Vector3.zero), cible = Froggy("cible", Vector3.forward);
            var e = new EvenementPartie(TypeEvenement.CoupDonne, frappeur, cible, cible.transform.position);
            Assert.That(Sons(e), Is.EqualTo(new[] { IdSon.TorgnoleElan, IdSon.TorgnoleImpact }));
            Assert.That(sons[0].ou, Is.EqualTo(frappeur.transform.position), "l'élan part du frappeur");
            Assert.That(sons[1].ou, Is.EqualTo(cible.transform.position), "le coup sonne sur la cible");
        }

        [Test]
        public void UneTorgnoleDansLeVideNeSonneQueLElan()
        {
            GameObject frappeur = Froggy("frappeur", Vector3.zero);
            Froggy("voisin", Vector3.forward);   // chez l'hôte, un voisin non touché ne compte pas
            var e = new EvenementPartie(TypeEvenement.CoupDonne, frappeur, null, Vector3.forward);
            Assert.That(Sons(e), Is.EqualTo(new[] { IdSon.TorgnoleElan }));
        }

        [Test]
        public void UnIntouchableNeSonnePasLeCoup()
        {
            GameObject frappeur = Froggy("frappeur", Vector3.zero), cible = Froggy("cible", Vector3.forward);
            cible.GetComponent<PorteurCookies>().Intouchable = true;
            var e = new EvenementPartie(TypeEvenement.CoupDonne, frappeur, cible, cible.transform.position);
            Assert.That(Sons(e), Is.EqualTo(new[] { IdSon.TorgnoleElan }));
        }

        [Test]
        public void EnLigneLaCibleSeRetrouveALaPositionRecue()
        {
            GameObject frappeur = Froggy("frappeur", Vector3.zero), cible = Froggy("cible", new Vector3(0f, 0f, 1.2f));
            var joueurs = new[] { frappeur.GetComponent<PorteurCookies>(), cible.GetComponent<PorteurCookies>() };
            var touche = new EvenementPartie(TypeEvenement.CoupDonne, frappeur, null, new Vector3(.3f, 0f, 1.5f));
            Assert.That(Sons(touche, miroir: true, joueurs), Is.EqualTo(new[] { IdSon.TorgnoleElan, IdSon.TorgnoleImpact }));
            var rate = new EvenementPartie(TypeEvenement.CoupDonne, frappeur, null, new Vector3(-1f, 0f, 1f));
            Assert.That(Sons(rate, miroir: true, joueurs), Is.EqualTo(new[] { IdSon.TorgnoleElan }), "personne là");
        }

        // ---------------------------------------------------------------- objets

        [Test]
        public void UnObjetUtiliseSonneSaFiche()
        {
            var fiche = ScriptableObject.CreateInstance<FicheObjet>();
            fiche.name = "GelEclair";
            crees.Add(fiche);
            GameObject froggy = Froggy("froggy", Vector3.zero);
            froggy.AddComponent<PorteurObjet>().Signaler(fiche);
            var e = new EvenementPartie(TypeEvenement.ObjetUtilise, froggy, null, Vector3.zero);
            Assert.That(Sons(e), Is.EqualTo(new[] { IdSon.GelEclair }));
        }

        [Test]
        public void UnObjetSansSonDuMemeNomResteMuet()
        {
            var fiche = ScriptableObject.CreateInstance<FicheObjet>();
            fiche.name = "Inconnu";
            crees.Add(fiche);
            Assert.That(SonsPartie.SonDeLObjet(fiche), Is.Null);
            Assert.That(SonsPartie.SonDeLObjet(null), Is.Null);
        }

        [TestCase("Assets/Froggy/Audio/Froggy_Sons.asset")]
        [TestCase("Assets/Froggy/Audio/Froggy_Sons_ElevenLabs.asset")]
        public void ChaqueObjetDuJeuASonSonDansLeCatalogue(string chemin)
        {
            var catalogue = AssetDatabase.LoadAssetAtPath<CatalogueSons>(chemin);
            var presents = new HashSet<IdSon>();
            foreach (var e in catalogue.Evenements) if (e.variantes.Length > 0) presents.Add(e.id);
            string[] fiches = AssetDatabase.FindAssets("t:FicheObjet", new[] { "Assets/Froggy" });
            Assert.That(fiches, Is.Not.Empty);
            foreach (string guid in fiches)
            {
                var fiche = AssetDatabase.LoadAssetAtPath<FicheObjet>(AssetDatabase.GUIDToAssetPath(guid));
                IdSon? son = SonsPartie.SonDeLObjet(fiche);
                Assert.That(son.HasValue, Is.True,
                    $"« {fiche.name} » : ajouter IdSon.{fiche.name} et ses variantes à {catalogue.name} (#157)");
                Assert.That(presents.Contains(son.Value), Is.True, $"{son} n'a pas de variantes dans {catalogue.name}");
            }
        }

        [Test]
        public void UnEmplacementQuiSeRemplitOuvreUneBoite()
        {
            var fiche = ScriptableObject.CreateInstance<FicheObjet>();
            crees.Add(fiche);
            Assert.That(EquipeurSons.OuvreUneBoite(null, fiche), Is.True);
            Assert.That(EquipeurSons.OuvreUneBoite(fiche, null), Is.False, "utilisé");
            Assert.That(EquipeurSons.OuvreUneBoite(null, null), Is.False);
        }

        // ---------------------------------------------------------------- cookie sacré et gobelin

        [Test]
        public void LeGobelinQuiArriveSonneSonArrivee()
        {
            var gobelin = new GameObject("Gobelin");
            crees.Add(gobelin);
            Assert.That(Sons(new EvenementPartie(TypeEvenement.CookieSacre, gobelin, null, Vector3.zero)),
                Is.EqualTo(new[] { IdSon.GobelinArrivee }), "chez l'hôte");
            Assert.That(Sons(new EvenementPartie(TypeEvenement.CookieSacre, null, null, Vector3.zero)),
                Is.EqualTo(new[] { IdSon.GobelinArrivee }), "relayé en ligne : sans auteur");
        }

        [Test]
        public void LeCookieSacreSonneRamasseOuLacheChezLHote()
        {
            GameObject froggy = Froggy("porteur", Vector3.zero);
            var cookie = new GameObject("Cookie sacré");
            crees.Add(cookie);
            cookie.transform.SetParent(froggy.transform, false);
            Assert.That(Sons(new EvenementPartie(TypeEvenement.CookieSacre, froggy, cookie, Vector3.up)),
                Is.EqualTo(new[] { IdSon.CookieSacreRamasse }));
            cookie.transform.SetParent(null, true);
            Assert.That(Sons(new EvenementPartie(TypeEvenement.CookieSacre, froggy, cookie, Vector3.back * 2f)),
                Is.EqualTo(new[] { IdSon.CookieLache }));
        }

        [Test]
        public void LeCookieSacreRelayeSeJugeALaPosition()
        {
            GameObject froggy = Froggy("porteur", new Vector3(3f, 0f, 3f));
            Assert.That(Sons(new EvenementPartie(TypeEvenement.CookieSacre, froggy, null, new Vector3(3.2f, 1.2f, 3f))),
                Is.EqualTo(new[] { IdSon.CookieSacreRamasse }), "au-dessus de lui");
            Assert.That(Sons(new EvenementPartie(TypeEvenement.CookieSacre, froggy, null, new Vector3(3f, 0f, 1f))),
                Is.EqualTo(new[] { IdSon.CookieLache }), "à 2 m derrière lui");
        }

        // ---------------------------------------------------------------- cookies, inchangés

        [Test]
        public void LesCookiesGardentLeursSons()
        {
            Assert.That(Sons(new EvenementPartie(TypeEvenement.CookieRamasse, null, null, Vector3.zero)),
                Is.EqualTo(new[] { IdSon.CookieRamasse }));
            Assert.That(Sons(new EvenementPartie(TypeEvenement.CookieLache, null, null, Vector3.zero)),
                Is.EqualTo(new[] { IdSon.CookieLache }));
            Assert.That(Sons(new EvenementPartie(TypeEvenement.PartieCommencee, null, null, Vector3.zero)), Is.Empty);
        }

        // ---------------------------------------------------------------- le lecteur posé en jeu

        [Test]
        public void LeLecteurDesEffetsSeChargeDepuisResources()
        {
            var modele = Resources.Load<GameObject>(SonsPartie.Chemin);
            Assert.That(modele, Is.Not.Null, "Resources/" + SonsPartie.Chemin);
            var lecteur = modele.GetComponent<SonsPartie>();
            Assert.That(lecteur, Is.Not.Null);
            Assert.That(lecteur.Catalogue, Is.Not.Null);
        }
    }
}
