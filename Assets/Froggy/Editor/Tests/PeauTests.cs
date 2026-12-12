using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Froggy.Especes;
using Froggy.Interface;
using Froggy.Progression;
using Froggy.Regles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// L'interface « La peau » (12 décembre 2026) : chaque écran se construit, dit où va le focus et a une sortie, dans le
    /// nouveau style comme dans l'ancien ; la boutique fait ce que son bouton annonce. Aucun appel aux services.
    /// </summary>
    public class PeauTests
    {
        private GameObject parent;
        private Func<string, Task<ReponseProfil>> achatAvant;
        private Espece especeAvant;

        [SetUp]
        public void Preparer()
        {
            parent = new GameObject("Parent", typeof(RectTransform), typeof(Canvas));
            achatAvant = EcranBoutique.Achat;
            especeAvant = ChoixEspece.Locale;
            ThemePeau.Impose = true;
            ProfilJoueur.Reinitialiser();
            ChoixSkin.Reinitialiser();
            ChoixEspece.Locale = Espece.Froggy;
        }

        [TearDown]
        public void Ranger()
        {
            UnityEngine.Object.DestroyImmediate(parent);
            EcranBoutique.Achat = achatAvant;
            ThemePeau.Impose = null;
            ProfilJoueur.Reinitialiser();
            ChoixSkin.Reinitialiser();
            ChoixEspece.Locale = especeAvant;
        }

        private T Creer<T>() where T : EcranMenu => EcranMenu.Creer<T>(typeof(T).Name, parent.transform, null, new FabriqueMenu(null));

        private static ReponseProfil Reponse(int froggycoins, params string[] skins) => new ReponseProfil
        {
            Profil = new Profil { Niveau = 2, Froggycoins = froggycoins, Skins = skins.ToList(), Parties = 3, Victoires = 1 },
            XpParNiveau = new[] { 100, 300, 450 }, PrixEspece = 2000, HeureRemiseUtc = 4, QuetesJourMax = 3,
            MaintenantUtc = new DateTime(2026, 12, 12, 19, 0, 0, DateTimeKind.Utc), Fiches = new FicheQuete[0],
            Skins = ValeursProgression.DepuisRc(File.ReadAllText("Assets/Froggy/Services/Progression.rc")).Skins,
        };

        private static Habit H(string skin)
        {
            Assert.That(ContenuSkins.Trouver(skin, out Habit h), Is.True, skin);
            return h;
        }

        [Test]
        public void ChaqueEcranSeConstruitEtDonneLeFocus([Values(true, false)] bool peau)
        {
            ThemePeau.Impose = peau;
            EcranMenu[] ecrans =
            {
                Creer<EcranSolo>(), Creer<EcranEspeces>(), Creer<EcranQuetes>(), Creer<EcranSalleAttente>(),
            };
            foreach (EcranMenu e in ecrans)
            {
                Assert.That(e.PremierFocus, Is.Not.Null, e.name);
                Assert.That(e.GetComponentsInChildren<Text>(true).Length, Is.GreaterThan(0), e.name);
            }
        }

        [Test]
        public void LAccueilLanceLeDernierMode()
        {
            var e = Creer<EcranAccueil>();
            Assert.That(e.PremierFocus, Is.Not.Null);
            StringAssert.Contains(Modes.Nom(EcranSolo.Prefere), e.TexteMode);
            e.Montrer(Reponse(0));
            Assert.That(e.TexteNiveau, Is.EqualTo("Niveau 2"));
            e.Montrer(null);
            Assert.That(e.TexteMessage, Is.Not.Empty, "sans réponse du serveur, l'accueil dit pourquoi");
        }

        /// <summary>Toutes les quêtes du jeu, avec le nom d'espèce le plus long : sur deux lignes, elles se chevauchaient.</summary>
        [Test]
        public void ChaqueQueteTientSurUneLigneDeLAccueil()
        {
            var e = Creer<EcranAccueil>();
            ReponseProfil r = Reponse(0);
            r.Fiches = ValeursProgression.DepuisRc(File.ReadAllText("Assets/Froggy/Services/Progression.rc")).ToutesLesFiches();
            Assert.That(r.Fiches, Is.Not.Empty);
            foreach (FicheQuete f in r.Fiches)
            {
                r.Profil.Bienvenue = new List<QueteEnCours>();
                r.Profil.Jour = new List<QueteEnCours> { new QueteEnCours { Id = f.Id, Espece = f.Espece == null ? null : "RainetteDuJapon" } };
                e.Montrer(r);
                Assert.That(e.TexteQuete(0), Is.Not.Empty, f.Id);
                Assert.That(e.Debord(0), Is.LessThanOrEqualTo(1f), e.TexteQuete(0));
            }
        }

        [Test]
        public void LeProfilMontreLesChiffresDuServeur()
        {
            var e = Creer<EcranProfil>();
            ReponseProfil r = Reponse(0);
            r.Profil.CookiesRapportes = 27;
            r.Profil.PartiesParEspece = new Dictionary<string, int> { ["Froggy"] = 3 };
            e.Montrer(r);
            Assert.That(new[] { e.TexteNombre(0), e.TexteNombre(1), e.TexteNombre(2) }, Is.EqualTo(new[] { "3", "1", "27" }));
            Assert.That(e.TexteEspece(Espece.Froggy), Is.EqualTo("3 parties"));
            Assert.That(e.TexteEspece(Espece.Dendrobate), Is.EqualTo("À débloquer"));
            e.Montrer(null);
            Assert.That(e.TexteMessage, Is.Not.Empty);
        }

        [Test]
        public void LaBoutiqueDitCeQueFaitSonBouton()
        {
            Habit sakura = H("Froggy_Sakura");
            Assert.That(EcranBoutique.Pour(sakura, null), Is.EqualTo(EcranBoutique.Geste.Fermee), "hors ligne");
            ReponseProfil fermee = Reponse(900);
            fermee.Skins = null;
            Assert.That(EcranBoutique.Pour(sakura, fermee), Is.EqualTo(EcranBoutique.Geste.Fermee), "boutique fermée en production");
            Assert.That(EcranBoutique.Pour(sakura, Reponse(900)), Is.EqualTo(EcranBoutique.Geste.Acheter));
            Assert.That(EcranBoutique.Pour(H("Dendrobate_Corail"), Reponse(900)), Is.EqualTo(EcranBoutique.Geste.Debloquer));

            ReponseProfil aMoi = Reponse(900, "Froggy_Sakura");
            ProfilJoueur.Recevoir(aMoi);
            Assert.That(EcranBoutique.Pour(sakura, aMoi), Is.EqualTo(EcranBoutique.Geste.Porter));
            ChoixSkin.Porter(Espece.Froggy, "Froggy_Sakura");
            Assert.That(EcranBoutique.Pour(sakura, aMoi), Is.EqualTo(EcranBoutique.Geste.Retirer));
            Assert.That(ThemePeau.Habit.Skin, Is.EqualTo("Froggy_Sakura"), "l'interface prend les couleurs du skin porté");
        }

        [Test]
        public void AcheterMontreLaReponseDuServeur()
        {
            ProfilJoueur.Recevoir(Reponse(500));
            var e = Creer<EcranBoutique>();
            e.Regarder(H("Froggy_Indigo"));
            e.Regarder(H("Froggy_Sakura"));
            Assert.That(e.TexteBouton, Is.EqualTo("Acheter"));

            // pas de réponse : rien n'est dépensé, et l'écran le dit
            EcranBoutique.Achat = _ => Task.FromResult<ReponseProfil>(null);
            e.Acheter().GetAwaiter().GetResult();
            StringAssert.Contains("Pas de réseau", e.Message);
            Assert.That(ProfilJoueur.Actuel.Profil.Froggycoins, Is.EqualTo(500));

            string demande = null;
            EcranBoutique.Achat = s =>
            {
                demande = s;
                return Task.FromResult(Reponse(100, "Froggy_Sakura"));
            };
            e.Acheter().GetAwaiter().GetResult();
            Assert.That(demande, Is.EqualTo("Froggy_Sakura"));
            Assert.That(e.Message, Is.EqualTo("Sakura est à toi !"));
            e.Rafraichir();
            Assert.That(e.TexteBouton, Is.EqualTo("Porter"));
        }

        [Test]
        public void UnRefusDuServeurSeLit()
        {
            ProfilJoueur.Recevoir(Reponse(500));
            var e = Creer<EcranBoutique>();
            ReponseProfil refus = Reponse(500);
            refus.Erreur = "pas assez de froggycoins";
            EcranBoutique.Achat = _ => Task.FromResult(refus);
            e.Acheter().GetAwaiter().GetResult();
            Assert.That(e.Message, Is.EqualTo("Achat refusé : pas assez de froggycoins."));
        }

        [Test]
        public void LaFinSeMontreDansLesDeuxStyles([Values(true, false)] bool peau)
        {
            ThemePeau.Impose = peau;
            var vue = VueHud.Creer(parent.transform);
            var e = new EtatHud { PartieConnue = true, Phase = Phase.Finie, Gagnant = 2, Local = 1, RejouerPermis = true };
            for (int j = 1; j <= 4; j++)
                e.Joueurs.Add(new JoueurHud { Joueur = j, Cookies = j == 2 ? 5 : j, Couleur = Color.white, Espece = (Espece)(j - 1) });
            int rejoue = 0;
            vue.Montrer(e, new DonneesVueHud { Rejouer = () => rejoue++ });
            Assert.That(vue.PodiumVisible, Is.EqualTo(3));
            Assert.That(vue.RangLocal, Is.EqualTo("4e"));
            AppuiHud bouton = parent.GetComponentsInChildren<AppuiHud>(true).First(a => a.name == "Rejouer");
            bouton.OnPointerDown(null);
            bouton.OnSubmit(null);   // la manette aussi
            Assert.That(rejoue, Is.EqualTo(2));

            Assert.That(vue.Perimee, Is.False);
            ThemePeau.Impose = !peau;
            Assert.That(vue.Perimee, Is.True, "le style a changé : la vue est à refaire");
        }

        [Test]
        public void UneAnnonceSeLitParDessusLesReperes()
        {
            // vu le 12 décembre 2026 : l'étiquette d'une rivale cachait la fin de « plaques glissantes »
            Transform racine = VueHud.Creer(parent.transform).transform;
            Assert.That(racine.Find("Haut").GetSiblingIndex(),
                Is.GreaterThan(racine.Find("Repère du cookie sacré").GetSiblingIndex()));
        }

        [Test]
        public void LesPilulesEtLesDisquesSontRonds()
        {
            // vu le 12 décembre 2026 : la découpe du sprite dépassait l'arrondi, et un disque gardait quatre côtés plats
            Image disque = DecorPeau.Disque("Disque", parent.transform, Vector2.zero, 120f, Color.white);
            float rayon = disque.sprite.border.x / disque.sprite.pixelsPerUnit * 100f / disque.pixelsPerUnitMultiplier;
            Assert.That(rayon, Is.EqualTo(60f).Within(.5f));
        }

        [Test]
        public void LesGachettesChangentDOnglet()
        {
            foreach (string nom in new[] { "UI/OngletPrecedent", "UI/OngletSuivant" })
            {
                InputAction a = InputSystem.actions.FindAction(nom);
                Assert.That(a, Is.Not.Null, nom);
                Assert.That(a.bindings.Any(b => b.path.StartsWith("<Gamepad>")), Is.True, nom + " à la manette");
                Assert.That(a.bindings.Any(b => b.path.StartsWith("<Keyboard>")), Is.True, nom + " au clavier");
            }
        }
    }
}
