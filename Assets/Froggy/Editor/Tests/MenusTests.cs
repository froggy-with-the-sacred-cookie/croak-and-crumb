using System;
using System.Collections.Generic;
using System.IO;
using Froggy.Interface;
using Froggy.Progression;
using Froggy.Reseau;
using NUnit.Framework;
using UnityEditor;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Menus (P6-03), sans scène ni réseau : les places et les textes de la salle d'attente, la saisie du code de salon
    /// au clavier et à la manette, les réglages du joueur (dans un fichier de test, jamais le vrai), et la scène Menu
    /// qui porte le salon, en tête du build.
    /// </summary>
    public class MenusTests
    {
        private static MembreSalon Membre(int clientId, int numero, bool hote = false, bool pret = false, int couleur = 0)
            => new MembreSalon { ClientId = clientId, Numero = numero, Hote = hote, Pret = pret, Couleur = couleur };

        // ---------------------------------------------------------------- Salle d'attente

        [Test]
        public void SansJoueurLesQuatrePlacesSontLibres()
        {
            PlaceSalle[] places = ContenuSalle.Places(new List<MembreSalon>(), null);
            Assert.That(places.Length, Is.EqualTo(4));
            foreach (PlaceSalle p in places)
            {
                Assert.That(p.Etat, Is.EqualTo(EtatPlace.Libre));
                Assert.That(p.Nom, Is.EqualTo("Place libre"));
                Assert.That(p.TexteEtat, Is.Empty);
            }
        }

        [Test]
        public void LesPlacesSuiventLesNumerosEtMontrentQuiJeSuis()
        {
            var membres = new List<MembreSalon>
            {
                Membre(7, 3, pret: true, couleur: 2),
                Membre(0, 1, hote: true, couleur: 0),
                Membre(5, 2, couleur: 4)
            };
            PlaceSalle[] places = ContenuSalle.Places(membres, 7);

            Assert.That(places[0].Etat, Is.EqualTo(EtatPlace.Hote));
            Assert.That(places[0].TexteEtat, Is.EqualTo("Hôte"));
            Assert.That(places[1].Etat, Is.EqualTo(EtatPlace.EnAttente));
            Assert.That(places[1].TexteEtat, Is.EqualTo("En attente"));
            Assert.That(places[1].Couleur, Is.EqualTo(4));
            Assert.That(places[2].Etat, Is.EqualTo(EtatPlace.Pret));
            Assert.That(places[2].Nom, Is.EqualTo("Joueur 3 (vous)"));
            Assert.That(places[2].Vous, Is.True);
            Assert.That(places[0].Vous || places[1].Vous || places[3].Vous, Is.False);
            Assert.That(places[3].Etat, Is.EqualTo(EtatPlace.Libre));
        }

        [Test]
        public void LeBoutonPrincipalDependDuRole()
        {
            Assert.That(ContenuSalle.BoutonPrincipal(true, false, PhaseSalon.Salon), Is.EqualTo("Lancer la partie"));
            Assert.That(ContenuSalle.BoutonPrincipal(false, false, PhaseSalon.Salon), Is.EqualTo("Se mettre prêt"));
            Assert.That(ContenuSalle.BoutonPrincipal(false, true, PhaseSalon.Salon), Is.EqualTo("Je ne suis plus prêt"));
            Assert.That(ContenuSalle.BoutonPrincipal(true, false, PhaseSalon.EnPartie), Is.EqualTo("Partie en cours…"));
        }

        [Test]
        public void LAideDitCeQuOnAttend()
        {
            var seul = new List<MembreSalon> { Membre(0, 1, hote: true) };
            Assert.That(ContenuSalle.Aide(seul, true, false, PhaseSalon.Salon), Does.Contain("au moins 2 joueurs"));

            var troisNonPrets = new List<MembreSalon>
                { Membre(0, 1, hote: true), Membre(4, 4), Membre(2, 2), Membre(3, 3, pret: true) };
            Assert.That(ContenuSalle.Aide(troisNonPrets, true, false, PhaseSalon.Salon),
                Is.EqualTo("En attente des joueurs 2 et 4."));

            var unNonPret = new List<MembreSalon> { Membre(0, 1, hote: true), Membre(2, 2) };
            Assert.That(ContenuSalle.Aide(unNonPret, true, false, PhaseSalon.Salon),
                Is.EqualTo("En attente du joueur 2."));

            var tousPrets = new List<MembreSalon> { Membre(0, 1, hote: true), Membre(2, 2, pret: true) };
            Assert.That(ContenuSalle.Aide(tousPrets, true, false, PhaseSalon.Salon), Is.EqualTo("Tout le monde est prêt !"));
            Assert.That(ContenuSalle.Aide(tousPrets, false, false, PhaseSalon.Salon), Does.Contain("Mettez-vous prêt"));
        }

        [Test]
        public void LeCompteDesJoueurs()
        {
            Assert.That(ContenuSalle.Compte(1), Is.EqualTo("1/4 joueur"));
            Assert.That(ContenuSalle.Compte(3), Is.EqualTo("3/4 joueurs"));
        }

        // ---------------------------------------------------------------- Saisie du code

        [Test]
        public void OnTapeLeCodeDansLOrdre()
        {
            var code = new CodeEnSaisie();
            foreach (char c in "krbf") Assert.That(code.Taper(c), Is.True);
            Assert.That(code.Code, Is.EqualTo("KRBF"));
            Assert.That(code.Complet, Is.True);
        }

        [Test]
        public void LesLettresAmbiguesEtLesChiffresNEntrentPas()
        {
            var code = new CodeEnSaisie();
            foreach (char c in "OI1-é ") Assert.That(code.Taper(c), Is.False, $"« {c} » est entré");
            Assert.That(code.Code, Is.Empty);
            Assert.That(code.Complet, Is.False);
        }

        [Test]
        public void RetourArriereEfface()
        {
            var code = new CodeEnSaisie();
            code.Taper('K');
            code.Taper('R');
            code.Effacer();
            Assert.That(code.Code, Is.EqualTo("K"));
            Assert.That(code.Curseur, Is.EqualTo(1));

            code.Coller("KRBF");
            code.Effacer();
            Assert.That(code.Code, Is.EqualTo("KRB"), "sur un code plein, la dernière lettre s'efface");
            code.Effacer();
            Assert.That(code.Code, Is.EqualTo("KR"));
        }

        [Test]
        public void ALaManetteLaLettreDefileEnBoucleSansOniI()
        {
            var code = new CodeEnSaisie();
            code.Defiler(+1);
            Assert.That(code[0], Is.EqualTo('A'));
            code.Defiler(-1);
            Assert.That(code[0], Is.EqualTo('Z'));

            code.Vider();
            code.Taper('H');
            code.Deplacer(-1);
            code.Defiler(+1);
            Assert.That(code[0], Is.EqualTo('J'), "I est sauté");
        }

        [Test]
        public void OnSortDuChampParLesBords()
        {
            var code = new CodeEnSaisie();
            Assert.That(code.Deplacer(-1), Is.False);
            for (int i = 0; i < 3; i++) Assert.That(code.Deplacer(+1), Is.True);
            Assert.That(code.Curseur, Is.EqualTo(3));
            Assert.That(code.Deplacer(+1), Is.False);
        }

        [Test]
        public void ColleUnCodeTapeNImporteComment()
        {
            var code = new CodeEnSaisie();
            code.Coller("kr-bf");
            Assert.That(code.Code, Is.EqualTo("KRBF"));
            code.Coller("k r o b f x");
            Assert.That(code.Code, Is.EqualTo("KRBF"), "O sauté, X en trop ignoré");
        }

        // ---------------------------------------------------------------- Réglages du joueur

        private string fichierTest;

        [SetUp]
        public void PreparerFichierTest()
        {
            fichierTest = Path.Combine(Path.GetTempPath(), "froggy_tests", $"reglages_{System.Guid.NewGuid():N}.json");
            Assert.That(fichierTest, Is.Not.EqualTo(ReglagesJoueur.CheminReel));
        }

        [TearDown]
        public void EffacerFichierTest()
        {
            if (File.Exists(fichierTest)) File.Delete(fichierTest);
        }

        [Test]
        public void SansFichierToutEstA100()
        {
            ReglagesJoueur r = ReglagesJoueur.Lire(fichierTest);
            Assert.That(new[] { r.volumeGeneral, r.volumeMusique, r.volumeEffets, r.volumeAmbiance, r.volumeVoix, r.secousses, r.flashs,
                r.vibrations }, Is.All.EqualTo(1f));
        }

        [Test]
        public void LesReglagesSurviventAuRedemarrage()
        {
            var r = new ReglagesJoueur { volumeMusique = 0.3f, secousses = 0f, vibrations = 0.5f };
            r.Ecrire(fichierTest);
            ReglagesJoueur relu = ReglagesJoueur.Lire(fichierTest);
            Assert.That(relu.volumeMusique, Is.EqualTo(0.3f).Within(1e-5f));
            Assert.That(relu.secousses, Is.EqualTo(0f), "0 coupe l'effet");
            Assert.That(relu.vibrations, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(relu.volumeGeneral, Is.EqualTo(1f));
        }

        [Test]
        public void LesValeursSontBornees()
        {
            var r = new ReglagesJoueur { volumeGeneral = 3f, flashs = -1f, secousses = float.NaN };
            r.Borner();
            Assert.That(r.volumeGeneral, Is.EqualTo(1f));
            Assert.That(r.flashs, Is.EqualTo(0f));
            Assert.That(r.secousses, Is.EqualTo(1f));
        }

        [Test]
        public void UnFichierAbimeDonneLesReglagesParDefaut()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(fichierTest));
            File.WriteAllText(fichierTest, "{ pas du json");
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            ReglagesJoueur r = ReglagesJoueur.Lire(fichierTest);
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
            Assert.That(r.volumeEffets, Is.EqualTo(1f));
        }

        // ---------------------------------------------------------------- Scène Menu

        [Test]
        public void LaSceneMenuEstLaPremiereDuBuild()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            Assert.That(scenes.Length, Is.GreaterThan(0));
            Assert.That(scenes[0].path, Is.EqualTo(MenuPrincipal.SceneMenu));
            Assert.That(scenes[0].enabled, Is.True);
        }

        [Test]
        public void LaSceneMenuPorteLeSalon()
        {
            string guid = AssetDatabase.AssetPathToGUID("Assets/Froggy/Prefabs/Reseau/Salon.prefab");
            Assert.That(guid, Is.Not.Empty);
            Assert.That(File.ReadAllText(MenuPrincipal.SceneMenu), Does.Contain(guid),
                "la scène Menu doit contenir le préfabriqué Salon (P2-03)");
        }

        // ---------------------------------------------------------------- Pause

        /// <summary>
        /// 8 décembre 2026 : « Retour au menu » de la pause ne répondait plus à la souris. Au clic, la caméra orbitale
        /// verrouillait le curseur, le module d'interface mettait le pointeur hors de l'écran, et le bouton ne recevait
        /// jamais le relâchement. Un script de jeu qui lit la souris la laisse aux menus (MenuPause.SourisAuxMenus).
        /// </summary>
        [Test]
        public void LesScriptsDeJeuQuiLisentLaSourisLaLaissentAuxMenus()
        {
            var lecteurs = new List<string>();
            var fautifs = new List<string>();
            foreach (string dossier in new[] { "Assets/Froggy/Scripts", "Assets/Froggy/Joueur/Scripts" })
            foreach (string fichier in Directory.GetFiles(dossier, "*.cs", SearchOption.AllDirectories))
            {
                string chemin = fichier.Replace('\\', '/');
                if (chemin.Contains("/Interface/") || chemin.Contains("/Editor/")) continue;   // les menus eux-mêmes
                string texte = File.ReadAllText(fichier);
                if (!texte.Contains("Mouse.current")) continue;
                lecteurs.Add(chemin);
                if (!texte.Contains(nameof(MenuPause.SourisAuxMenus))) fautifs.Add(chemin);
            }
            Assert.That(lecteurs, Has.Some.EndsWith("CameraOrbitale.cs"), "la recherche ne trouve plus la caméra");
            Assert.That(fautifs, Is.Empty,
                "lisent la souris sans consulter MenuPause.SourisAuxMenus : un clic sur un bouton de la pause se perdrait");
        }

        /// <summary>
        /// 8 décembre 2026 : après une partie finie, aucun bouton du menu ne répondait. Le menu, la pause et le HUD
        /// posaient chacun leur EventSystem sous leur canevas ; le menu gardait celui du HUD, que le HUD emportait en se
        /// cachant. Un seul EventSystem pour tous les écrans : SaisieInterface.
        /// </summary>
        [Test]
        public void SeuleSaisieInterfacePoseUnEventSystem()
        {
            var fautifs = new List<string>();
            foreach (string dossier in new[] { "Assets/Froggy/Scripts", "Assets/Froggy/Joueur/Scripts" })
            foreach (string fichier in Directory.GetFiles(dossier, "*.cs", SearchOption.AllDirectories))
            {
                string chemin = fichier.Replace('\\', '/');
                if (chemin.EndsWith("/" + nameof(SaisieInterface) + ".cs")) continue;
                string texte = File.ReadAllText(fichier);
                if (texte.Contains("typeof(EventSystem)") || texte.Contains("AddComponent<EventSystem>"))
                    fautifs.Add(chemin);
            }
            Assert.That(fautifs, Is.Empty, "posent leur propre EventSystem : passer par SaisieInterface.Assurer()");
        }

        // ---------------------------------------------------------------- Progression : l'en-tête et les quêtes

        // un joueur niveau 4 (320 / 600 XP), 545 cookies, le jeudi 10 décembre 2026 à 19 h UTC (remise à 4 h)
        private static ReponseProfil ReponseQuetes(string changementDuJour = null, bool bienvenue = true)
        {
            var p = new Profil
            {
                Niveau = 4, XpDansNiveau = 320, Cookies = 545, DernierJour = "2026-12-10", DerniereSemaine = "2026-12-07",
                ChangementDuJour = changementDuJour,
            };
            if (bienvenue) p.Bienvenue.Add(new QueteEnCours { Id = "bienvenue_parties", Progres = 3 });
            p.Jour.Add(new QueteEnCours { Id = "jour_parties", Progres = 1 });
            p.Jour.Add(new QueteEnCours { Id = "jour_victoire" });
            p.Semaine = new QueteEnCours { Id = "semaine_sacres", Progres = 2 };
            return new ReponseProfil
            {
                Profil = p, XpParNiveau = new[] { 100, 300, 450, 600 }, PrixEspece = 2000, HeureRemiseUtc = 4, QuetesJourMax = 3,
                MaintenantUtc = new DateTime(2026, 12, 10, 19, 0, 0, DateTimeKind.Utc),
                Fiches = new[]
                {
                    new FicheQuete { Id = "bienvenue_parties", Texte = "Joue {n} parties", Objectif = 5, Recompense = 300 },
                    new FicheQuete { Id = "jour_parties", Texte = "Joue {n} parties", Objectif = 3, Recompense = 50 },
                    new FicheQuete { Id = "jour_victoire", Texte = "Gagne une partie", Objectif = 1, Recompense = 75 },
                    new FicheQuete { Id = "semaine_sacres", Texte = "Attrape {n} cookies sacrés", Objectif = 5, Recompense = 300 },
                },
            };
        }

        [Test]
        public void Ecran_LesValeursGardentLeurNumero()
        {
            // une valeur nouvelle s'ajoute à la fin : les autres gardent leur numéro
            CollectionAssert.AreEqual(new[] { "Accueil", "Parametres", "Salons", "SalleAttente", "Especes", "Solo", "Quetes", "Boutique", "Profil" },
                Enum.GetNames(typeof(Ecran)));
        }

        [Test]
        public void EnTete_ConnexionPuisHorsLigne_AfficheLeMessage()
        {
            var parent = new UnityEngine.GameObject("Parent", typeof(UnityEngine.RectTransform));
            try
            {
                ProfilJoueur.Reinitialiser();   // le jeu vient de se lancer : le serveur n'a pas encore répondu
                Assert.That(ProfilJoueur.Actuel, Is.Null, "hors jeu, personne n'a lu de profil");
                var tete = EnTeteProgression.Creer(parent.transform, new FabriqueMenu(null), null);
                tete.Montrer(ProfilJoueur.Actuel);
                // vu le 10/12/2026 : pendant un démarrage à froid du serveur (20 s), l'en-tête disait « hors ligne »
                Assert.That(tete.TexteHorsLigne, Is.EqualTo(ContenuProgression.Connexion));

                ProfilJoueur.Recevoir(null);   // pas de réponse : hors ligne
                tete.Montrer(ProfilJoueur.Actuel);
                Assert.That(tete.TexteHorsLigne, Is.EqualTo(ContenuProgression.HorsLigneAccueil));
                Assert.That(tete.BoutonQuetes.gameObject.activeSelf, Is.False);

                tete.Montrer(ReponseQuetes());
                Assert.That(tete.TexteHorsLigne, Is.EqualTo(""));
                Assert.That(tete.TexteNiveau, Is.EqualTo("Niveau 4"));
                Assert.That(tete.TexteXp, Is.EqualTo("320 / 600 XP"));
                Assert.That(tete.TexteCookies, Is.EqualTo("545"));
                Assert.That(tete.BoutonQuetes.gameObject.activeSelf, Is.True);
                Assert.That(tete.BoutonQuetes.GetComponentInChildren<UnityEngine.UI.Text>().text, Is.EqualTo("Quêtes (4)"));
            }
            finally
            {
                ProfilJoueur.Reinitialiser();
                UnityEngine.Object.DestroyImmediate(parent);
            }
        }

        [Test]
        public void EcranQuetes_SeConstruit_AvecPremierFocus()
        {
            var parent = new UnityEngine.GameObject("Parent", typeof(UnityEngine.RectTransform));
            try
            {
                var ecran = EcranMenu.Creer<EcranQuetes>("Quêtes", parent.transform, null, new FabriqueMenu(null));
                Assert.That(ecran.PremierFocus, Is.Not.Null, "hors ligne, il reste « Retour »");

                ecran.Montrer(ReponseQuetes());
                Assert.That(ecran.PremierFocus, Is.Not.Null);
                Assert.That(ecran.BienvenueVisible, Is.True);
                Assert.That(ecran.BoutonsChanger.Count, Is.EqualTo(2), "un « Changer » par quête du jour");
                Assert.That(ecran.BoutonsChanger[0].interactable, Is.True);
                Assert.That(ecran.PremierFocus, Is.EqualTo(ecran.BoutonsChanger[0]));
                StringAssert.Contains("Joue 5 parties", ecran.TexteQuetes);
                StringAssert.Contains("Attrape 5 cookies sacrés", ecran.TexteQuetes);
                StringAssert.Contains("(4 j)", ecran.TexteQuetes);
                Assert.That(ecran.TexteProchaine, Is.EqualTo("Nouvelle quête dans 9 h (3 au plus)"));
                Assert.That(ecran.Retour(), Is.True);

                // le changement du jour a servi : les « Changer » s'éteignent ; plus de bienvenue : la section part
                ecran.Montrer(ReponseQuetes("2026-12-10", bienvenue: false));
                Assert.That(ecran.BienvenueVisible, Is.False);
                foreach (var b in ecran.BoutonsChanger) Assert.That(b.interactable, Is.False);
                Assert.That(ecran.PremierFocus, Is.Not.Null);

                ecran.Montrer(null);
                StringAssert.Contains(ContenuProgression.HorsLigneAccueil, ecran.TexteQuetes);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(parent);
            }
        }

        // ---------------------------------------------------------------- Solo : le choix du mode

        [Test]
        public void LEcranSoloChoisitLeModeEtLance()
        {
            var parent = new UnityEngine.GameObject("Parent", typeof(UnityEngine.RectTransform));
            System.Action avant = EcranSolo.Lanceur;
            bool lance = false;
            EcranSolo.Lanceur = () => lance = true;
            try
            {
                var ecran = EcranMenu.Creer<EcranSolo>("Solo", parent.transform, null, new FabriqueMenu(null));
                Assert.That(ecran.PremierFocus, Is.Not.Null);
                ecran.Choisir(Froggy.Regles.ModeDeJeu.DeuxContreDeux);
                Assert.That(ecran.Selection, Is.EqualTo(Froggy.Regles.ModeDeJeu.DeuxContreDeux));
                ecran.Jouer();
                Assert.That(lance, Is.True);
                Assert.That(Froggy.Regles.Modes.Choisi, Is.EqualTo(Froggy.Regles.ModeDeJeu.DeuxContreDeux));
            }
            finally
            {
                EcranSolo.Lanceur = avant;
                Froggy.Regles.Modes.Oublier();
                UnityEngine.Object.DestroyImmediate(parent);
            }
        }
    }
}
