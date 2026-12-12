using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Froggy.Especes;
using Froggy.Progression;
using Froggy.Reseau;
using NUnit.Framework;
using UnityEngine;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// La boutique de skins (PROGRESSION.md, section 6 bis) : l'achat décidé par le serveur, ses refus, ce qui s'enregistre,
    /// et un catalogue dont chaque skin a tout ce qu'il lui faut (prix, texture, portrait, couleurs lisibles).
    /// </summary>
    public class SkinsTests
    {
        private static readonly DateTime Debut = new DateTime(2026, 12, 12, 20, 0, 0, DateTimeKind.Utc);
        private ValeursProgression v;
        private ServiceProgressionTests.FauxStockage stockage;

        [SetUp]
        public void Preparer()
        {
            v = ValeursProgression.DepuisRc(File.ReadAllText("Assets/Froggy/Services/Progression.rc"));
            stockage = new ServiceProgressionTests.FauxStockage();
        }

        private ReponseProfil Acheter(Profil p, string skin, string environnement = "development")
        {
            stockage.Profil = ProgressionJson.Ecrire(p);
            return new ServiceProgression(stockage, v, () => Debut, environnement, new System.Random(1)).AcheterSkin(skin).GetAwaiter().GetResult();
        }

        [Test]
        public void Acheter_PrendLesFroggycoinsEtDonneLeSkin()
        {
            ReponseProfil r = Acheter(new Profil { Froggycoins = 500, Cookies = 900 }, "Froggy_Sakura");
            Assert.That(r.Erreur, Is.Null);
            Assert.That(r.Profil.Froggycoins, Is.EqualTo(100));
            Assert.That(r.Profil.Cookies, Is.EqualTo(900), "un skin ne se paie pas en cookies");
            Profil ecrit = ProgressionJson.LireProfil(stockage.Profil);
            CollectionAssert.AreEqual(new[] { "Froggy_Sakura" }, ecrit.Skins);
            Assert.That(ecrit.Froggycoins, Is.EqualTo(100));
        }

        [Test]
        public void Acheter_RefuseSansRienPrendre()
        {
            void Refuse(Profil p, string skin, string raison, string environnement = "development")
            {
                int avant = p.Froggycoins;
                ReponseProfil r = Acheter(p, skin, environnement);
                Assert.That(r.Erreur, Is.EqualTo(raison));
                Profil ecrit = ProgressionJson.LireProfil(stockage.Profil);
                Assert.That(ecrit.Froggycoins, Is.EqualTo(avant), raison);
                CollectionAssert.AreEqual(p.Skins, ecrit.Skins, raison);
            }
            Refuse(new Profil { Froggycoins = 399 }, "Froggy_Sakura", "pas assez de froggycoins");
            Refuse(new Profil { Froggycoins = 9000, Skins = new List<string> { "Froggy_Sakura" } }, "Froggy_Sakura", "déjà à toi");
            Refuse(new Profil { Froggycoins = 9000 }, "Dendrobate_Corail", "débloque d'abord cette grenouille");
            Refuse(new Profil { Froggycoins = 9000 }, "Froggy_Inconnu", "skin inconnu");
            Refuse(new Profil { Froggycoins = 9000 }, null, "skin inconnu");
            Refuse(new Profil { Froggycoins = 9000 }, "Froggy_Sakura", "la boutique n'est pas encore ouverte", "production");
        }

        [Test]
        public void LaBoutiqueEstFermeeAuxVraisJoueurs()
        {
            stockage.Profil = ProgressionJson.Ecrire(new Profil());
            ReponseProfil Profil(string env) =>
                new ServiceProgression(stockage, v, () => Debut, env, new System.Random(1)).Profil().GetAwaiter().GetResult();
            Assert.That(Profil("production").Skins, Is.Null);
            Assert.That(Profil(null).Skins, Is.Null, "un environnement inconnu ne vend rien");
            Assert.That(Profil("development").Skins, Has.Length.EqualTo(ReglesSkins.Catalogue.Length));
            Assert.That(AccesSkins.BoutiqueVisible(ServicesFroggy.Production, Profil("production")), Is.False);
            Assert.That(AccesSkins.BoutiqueVisible(ServicesFroggy.Production, null), Is.False);
        }

        [Test]
        public void LeProfilGardeSkinsFroggycoinsEtCompteurs()
        {
            var p = new Profil
            {
                Froggycoins = 120, Skins = new List<string> { "Froggy_Indigo" }, CookiesRapportes = 31, Sacres = 2,
                PartiesParEspece = new Dictionary<string, int> { ["Froggy"] = 4 },
            };
            Profil lu = ProgressionJson.LireProfil(ProgressionJson.Ecrire(p));
            Assert.That(lu.Froggycoins, Is.EqualTo(120));
            CollectionAssert.AreEqual(p.Skins, lu.Skins);
            Assert.That(lu.CookiesRapportes, Is.EqualTo(31));
            Assert.That(lu.Sacres, Is.EqualTo(2));
            Assert.That(lu.PartiesParEspece["Froggy"], Is.EqualTo(4));
        }

        [Test]
        public void ChaqueSkinEstComplet()
        {
            // catalogue, prix, habit, texture et portrait : il n'en manque pas un, et rien n'est en trop
            CollectionAssert.AreEquivalent(ReglesSkins.Catalogue, v.Skins.Select(f => f.Id), "Progression.rc, clé « skins »");
            CollectionAssert.AreEquivalent(ReglesSkins.Catalogue, ContenuSkins.Tous.Where(h => h.Skin != null).Select(h => h.Skin));
            foreach (Habit h in ContenuSkins.Tous)
            {
                string qui = h.Skin ?? h.Espece.ToString();
                Assert.That(Resources.Load<Texture2D>(h.Portrait), Is.Not.Null, "portrait de " + qui);
                if (h.Skin == null) continue;
                Assert.That(ReglesSkins.EspeceDe(h.Skin), Is.EqualTo(h.Espece.ToString()), qui);
                Assert.That(Resources.Load<Texture2D>("Skins/" + h.Skin), Is.Not.Null, "texture de " + qui);
            }
        }

        [Test]
        public void LesCouleursDeChaqueHabitSeLisent()
        {
            foreach (Habit h in ContenuSkins.Tous)
            {
                string qui = h.Skin ?? h.Espece.ToString();
                Assert.That(Interface.ThemePeau.Contraste(h.Nuit, h.Fond), Is.GreaterThanOrEqualTo(4.5f), "texte sur la peau : " + qui);
                Assert.That(Interface.ThemePeau.Contraste(h.Nuit, h.Ventre), Is.GreaterThanOrEqualTo(4.5f), "texte sur le ventre : " + qui);
            }
        }

        [Test]
        public void LeNumeroDuSkinFaitLAllerRetour()
        {
            foreach (string s in ReglesSkins.Catalogue)
            {
                ContenuSkins.Trouver(s, out Habit h);
                byte n = ContenuSkins.Numero(s);
                Assert.That(n, Is.GreaterThan(0));
                Assert.That(ContenuSkins.DeNumero(n, h.Espece), Is.EqualTo(s));
                // le skin d'une autre espèce, ou un numéro inconnu venu du réseau : l'habit d'origine
                Espece autre = h.Espece == Espece.Froggy ? Espece.Ouaouaron : Espece.Froggy;
                Assert.That(ContenuSkins.DeNumero(n, autre), Is.Null);
            }
            Assert.That(ContenuSkins.Numero(null), Is.EqualTo(0));
            Assert.That(ContenuSkins.DeNumero(0, Espece.Froggy), Is.Null);
            Assert.That(ContenuSkins.DeNumero(250, Espece.Froggy), Is.Null);
        }

        [Test]
        public void OnNePorteQueCeQuiEstASoi()
        {
            Assert.That(AccesSkins.Possede(null, null, false), Is.True, "l'habit d'origine est à tout le monde");
            Assert.That(AccesSkins.Possede("Froggy_Sakura", new Profil(), false), Is.False);
            Assert.That(AccesSkins.Possede("Froggy_Sakura", new Profil { Skins = new List<string> { "Froggy_Sakura" } }, false), Is.True);
            Assert.That(AccesSkins.Possede("Froggy_Sakura", null, true), Is.True);
        }
    }
}
