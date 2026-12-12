# Froggy : règles pour les IA du projet

Ce fichier est la source commune pour toutes les IA de l'équipe (Claude Code le charge par `CLAUDE.md`, Codex le lit
directement). Tout se passe en français : les échanges, les documents, les messages de commit.

## Le jeu

Froggy et la recherche du cookie sacré : un jeu **exclusivement multijoueur** de type *Capture The Flag*, de 2 à 4
joueurs, où chacun incarne Froggy, une grenouille humanoïde. Lacs et nénuphars qui demandent des sauts précis, terrain
étroit, météo qui change la partie (la pluie accélère les grenouilles), caméra qui passe de la première à la troisième
personne en cours de partie.

**La V1 se joue dans un seul environnement : le jardin japonais**, sur une arène faite pour 4 joueurs et jouable aussi
à 3 et à 2, en troisième personne. Les autres environnements et la bascule en première personne viennent dans les
versions suivantes. Le périmètre exact est la page Notion « V1 »
(https://app.notion.com/p/4077e94430ba80d4b2fbed4ba5d9f6ee).

**La référence du design est la page Notion « Froggy – Présentation du projet »**
(https://app.notion.com/p/4077e94430ba80caac00da616ba0e73c). Le concept est en cours d'écriture : tout ce qui n'y est
pas écrit est une **proposition**, jamais une décision. Une contradiction avec Notion se signale, elle ne se tranche pas.

## La technique

- Unity **6000.6.7f1** (tout le monde exactement la même ; en changer se décide en équipe, par une PR), URP, Input
  System (`Assets/InputSystem_Actions.inputactions`).
- Réseau : **FishNet 4.7.4** (épinglé sur un commit, pas sur le tag : voir `Docs/Reseau/GUIDE.md`) et Multiplayer
  Play Mode pour tester à plusieurs. Vérifier le code de la version installée avant d'écrire du code réseau : ne
  jamais écrire une API FishNet de mémoire. Test hôte-client et règles d'un script réseau : `Docs/Reseau/GUIDE.md`.
- Gestion de projet : le [tableau GitHub Projects](https://github.com/orgs/froggy-with-the-sacred-cookie/projects/1),
  voir « Les tâches ».
- Dépôt : https://github.com/froggy-with-the-sacred-cookie/croak-and-crumb
- Habiller une arène : menu **Froggy ▸ Bâtisseur d'arène**, rangé en cinq étapes (① Terrain, ② Jeu, ③ Équilibre,
  ④ Décor, ⑤ Tester) avec la jauge « Prête pour un test », et **F5** pour jouer au point visé ; mode d'emploi
  `Docs/Outils/BATISSEUR.md` (commencer par « Premiers pas »). Toute nouvelle fonction de construction d'arène y
  va, pas dans une fenêtre de plus.
- Socle commun (`Assets/Froggy/Scripts/Socle/`) : `Modificateurs` (vitesse et saut de Froggy : chaque poste pose le
  sien, ils se multiplient) et `EvenementsPartie` (cookie ramassé, lâché, objet utilisé, cookie sacré : un poste émet,
  les autres écoutent). Passer par eux plutôt que d'appeler le code d'un autre poste.
- Scènes de test : une par poste dans `Assets/Froggy/Postes/`, presque vide, qui charge par-dessus l'arène du jardin
  (`DecorDeTest`, l'arène choisie par `ChoixArene`). À deux sur le même poste : menu **Froggy ▸ Scènes de test ▸ Nouvelle scène perso** (ignorée par
  Git). Ce qui se partage vit dans un préfabriqué, pas dans une scène.
- Où ranger un asset : ce qui est à nous vit sous `Assets/Froggy/`, un pack externe sous `Assets/ThirdParty/<pack>/`,
  rien d'autre à la racine d'`Assets/`. La base de la Froggy (`PlayerTemplate`) est dans `Assets/Froggy/Joueur/`
  (son `LISEZMOI`). `Personnages/<Modèle>/` ne reçoit que des Froggy : tout FBX y est importé en humanoïde (le gobelin
  a son dossier `Gobelin/`). Les réglages et essais d'un poste vont dans `Postes/<n>_<poste>/`. Un fichier déplacé part
  avec son `.meta`, et les chemins `"Assets/…"` écrits dans le code se cherchent et se corrigent dans le même commit.
- Cookies (`Assets/Froggy/Scripts/Regles/`) : `ReglesCookies` porte les règles en C# pur (sans scène ni réseau, c'est
  ce que l'hôte fera tourner) ; `PartieCookies` les fait vivre dans une scène à partir des repères « Apparition de
  cookies » du Bâtisseur ; `PorteurCookies` donne le score d'une Froggy. Les valeurs sont dans `ReglagesCookies`.
  Faire lâcher un cookie à un joueur (un coup, un malus) : `PartieCookies.FaireLacher(porteur, direction)`.
  Voir les cookies de loin : `BalisesCookies` s'installe seul en jeu (colonne de lumière dorée au-dessus de chaque
  cookie, icône à l'écran au-delà de 16 m ; chiffres dans `ReglesBalises`) et lit les enfants actifs de
  `PartieCookies` : un cookie y reste un enfant direct. Comparer : menu **Froggy ▸ Balises des cookies**. Un
  `LineRenderer` en URP : plus de 2 points (le dégradé ne se lit qu'aux points) ; Sprites/Default s'y affiche et il est
  inclus au build (mesuré le 9 décembre 2026, contrairement à ce qu'on avait cru).
- Déroulement d'une partie (même dossier) : `ReglesPartie` (compte à rebours, durée, gagnant, prolongation, en C# pur)
  et `DeroulementPartie` dans la scène. Le porteur du cookie sacré se donne par `PorteurCookieSacre` ; le début et la
  fin partent en événements du socle (`PartieCommencee`, `PartieFinie`). En fin de partie, « Rejouer » (bouton ou R,
  provisoire en attendant le salon) appelle `DeroulementPartie.Rejouer()` ; à côté, « Retour au menu » (« Quitter la
  partie » en ligne) fait comme celui de la pause (`MenuPause.RetourAuMenu`).
- Modes et équipes (`Scripts/Regles/ModeDeJeu.cs` et `ReglesEquipes.cs`, 9 décembre 2026, design
  `Docs/Design/MODES-MATCHMAKING.md`) : 1v1, 2v2, 3 joueurs, 4 joueurs. « Solo » ouvre `EcranSolo` (le mode, puis
  l'espèce) ; `Modes.Choisi` garde le mode (null : la partie d'avant, avec le `nombreDeBots` de `BotsPartie`), et
  `BotsPartie.BotsVoulus` en tire le nombre de bots. `DeroulementPartie` forme les équipes au lancement
  (`ReglesEquipes.Former` ; 2v2 : places 1 et 2 contre 3 et 4) et les pose dans `ReglesEquipes.Actuelles` ; les
  cookies d'une équipe s'additionnent (`ReglesPartie.EnTete`). **Un coup, un effet ou un bot nouveau demande
  `PorteurCookies.Allies(a, b)` (ou `ReglesEquipes.Actuelles.Allies`) avant de toucher un joueur**, comme la
  torgnole, le gel, l'onde, le dash et les bots. HUD : équipe Nénuphar (bleu, jeton rond) et Lotus (orange, jeton en
  losange), score des équipes ; l'allié camouflé reste à moitié visible. En ligne, `PartieReseau.Commencer(joueurs,
  equipes)` envoie les équipes (`ScoreReseau.Equipe`), mais le salon ne choisit pas encore de mode (étape 3 du
  design). Simulateur : levier `deuxContreDeux`, série « equipes ».
- Objets (`Assets/Froggy/Scripts/Objets/`) : `ReglesObjets` porte les règles en C# pur (boîtes, tirage, recharge) ;
  `PartieObjets` les fait vivre dans une scène à partir des repères « Boîte à objets » du Bâtisseur ; `PorteurObjet`
  donne l'emplacement d'objet d'une Froggy. Un objet = une `FicheObjet`, listée dans `ReglagesObjets`. L'effet d'un
  objet écoute `PorteurObjet.Utilise`, ou l'événement `ObjetUtilise` du socle. Premier effet : `EffetSuperCroassement`
  (élan, puis onde qui repousse les joueurs au sol ; son événement `Onde` sert au camouflage pour révéler les
  camouflés), réglé par `Postes/4_ObjetsCapacites/ReglagesSuperCroassement.asset`. **Boîtes mystère** (Florent, 9
  décembre 2026), en normal comme en classé : l'objet se tire au ramassage, au hasard. Le menu de debug (touche
  au-dessus de Tab) remet les objets visibles du 8 décembre et allume le **coup de pouce aux derniers** (poids « en
  tête » / « dernier » des fiches, retard en cookies portés, celui de l'équipe en 2v2), à essayer, pas décidé ; les réglages du dépôt restent
  sur boîtes mystère sans coup de pouce, un test échoue sinon.
- Réapparition (même dossier) : `ReglesReapparition` (chute, délai, point le plus loin des autres, en C# pur) et
  `ApparitionJoueurs` dans la scène, qui pose les Froggy sur les repères « Apparition d'un joueur » du Bâtisseur.
  Avant de frapper un joueur, lire `PorteurCookies.Intouchable` (tombé ou tout juste réapparu) ; `FaireLacher` le
  refuse déjà. Le retour part en événement du socle (`JoueurReapparu`).
- Torgnole (même dossier) : `ReglesTorgnole` (cône, portée, 5 s de recharge, en C# pur) et `PartieTorgnoles` dans la
  scène (touche V ou bouton ouest). Un bot ou l'hôte frappe par `PartieTorgnoles.Frapper(porteur)` ; le coup part en
  événement du socle (`CoupDonne`). Réglages : `Postes/4_ObjetsCapacites/ReglagesTorgnole.asset`.
  **Raté de près** (décision de Florent, 11 décembre 2026 ; 2 s et 3 m provisoires) : un coup qui ne touche personne
  alors qu'une rivale était à moins de 3 m ne recharge que 2 s (`ReglesTorgnole.RechargeApres`) ; la jauge du HUD lit
  `DureeRechargeDe`. Distance à 0 : comme avant. Mesure : `Docs/Equilibrage/EQUILIBRAGE.md`, série « torgnole ».
  **Impact au contact de la main** (11 décembre 2026, proposition, `Docs/Recherches/torgnole-impact-2026-12-11.md`) :
  le coup se décide à l'appui, mais ce qui se voit et s'entend sur la cible attend le contact du geste
  (`ReglesImpact.ContactTorgnole`, 0,2 s, égal à `CONTACT_TORGNOLE` du script Blender ; un test échoue sinon) :
  « touché », éclair, éclat et gel (`RetourCoup`, posé seul par `GestesPartie`), son, puis le recul après le gel, et le
  cookie lâché qui tombe de la tête (`GestesFroggy.LacherDeLaTete`, `CookieEnVol`, caché au sol par
  `PartieCookies.RetenirAuSol`). **Secousse et vibration passent par `Froggy.Socle.Ressenti.Coup`, le seul chemin**
  (dosé par les réglages du joueur, seulement pour le joueur de cette machine) ; jamais la caméra ou la manette en
  direct. L'ancienne torgnole revient par **Froggy ▸ Personnages ▸ Torgnole (avant)** (`VersionGestes`).
  **Éléments cartoon** (11 décembre 2026, proposition) : étoile d'impact à la place de l'anneau, étoiles qui tournent
  au-dessus de la tête, traits de vitesse sur le bras, poussière au recul, « PAF ! » (coupé par défaut) ; `CartoonCoup`
  (posé seul par `GestesPartie`), chiffres dans `ReglesImpact`, chacun se coupe dans **Froggy ▸ Personnages ▸ Torgnole
  cartoon** (`VersionCartoon`). Ce qui flashe suit « Flashs » ; un camouflé ne se trahit pas plus que son corps.
- Repérage des autres joueurs (11 décembre 2026, choix de Florent, TODOLIST § 4) : `ReperageJoueurs` s'installe seul
  et pose sur chaque Froggy qui n'est pas celle de ce joueur un double de son contour (objet « Repérage », dans le
  modèle) : contour à la couleur du joueur (`Froggy/ContourJoueur`, largeur constante à l'écran) et silhouette en
  hachures derrière le décor (`Froggy/SilhouetteJoueur`, lit la profondeur de la caméra). Au HUD, étiquettes jusqu'à
  90 m et, en haut à droite, une **minimap** (décision de l'équipe, à la place des flèches au bord de l'écran) :
  l'arène photographiée d'en haut au chargement (`PhotoMinimap`, emprise du sol « Vitrine_Sol… » : **le jardin arrive en
  différé, après le HUD**, la photo attend donc son sol ; prise trop tôt, elle restait vide), nord en haut, les
  jetons des joueurs, les cookies au sol (`DonneesVueHud.CookiesAuSol`) et le cookie sacré (`VueHud.Minimap.cs`,
  `ReglesMinimap`). Rien de tout ça sur une rivale camouflée
  (`ReglesReperage.Marquer`, `Etiqueter`) : **un nouvel effet qui cache une Froggy le dit à ces deux règles**. La
  couleur vient de `HudPartie.CouleurJoueur` (celle du jeton, ou de l'équipe en 2v2). L'avant revient par **Froggy ▸
  Repérage des joueurs** (`VersionReperage`).
- Météo et événements (`Assets/Froggy/Scripts/Meteo/`) : `ReglesMeteo` (tirage pondéré, annonce, durée, en C# pur),
  `GestionnaireMeteo` dans la scène, une fiche `ReglagesMeteo` par arène (événements et poids) et une
  `DefinitionEvenement` par événement (durée, vitesse, saut, posés par les `Modificateurs`). Le rendu et le son d'un
  événement écoutent `Annonce`, `Debut` et `Fin` du gestionnaire ; il démarre et s'arrête avec la partie.
  **La météo à l'écran** (12 décembre 2026, proposition, `Docs/Recherches/meteo-visuelle-2026-12-12.md`) : `AmbianceMeteo`
  s'installe seul en jeu et lit la phase du gestionnaire, hors ligne comme en ligne : ciel couvert dès l'annonce, soleil et
  brume, vent renforcé (`VentJardin.Renfort`), et les globales de `Shaders/Meteo.hlsl` (pluie, mouillé, neige, couvert) que
  lisent le décor, l'étang et le ciel ; `VueMeteo` fait tomber pluie, neige et éclaboussures ; durées dans
  `ReglesAmbiance`. **Un événement nouveau choisit son `rendu` dans sa fiche** (`RenduMeteo`) ; un test échoue si un
  événement du jardin n'en a pas. Essayer en partie : **Froggy ▸ Météo ▸ Faire pleuvoir / neiger maintenant** ; couper un
  morceau : **Froggy ▸ Météo ▸ Rendu** (`VersionMeteo`).
  **Orage et verglas** (12 décembre 2026, demandés par Florent, propositions : Notion V1 ne cite que pluie et neige) : deux
  fiches de plus dans le jardin, quatre poids égaux. L'orage a les règles de la pluie ; sa foudre (`ReglesOrage`, `VueOrage`)
  est un décor au loin qui ne touche personne, dosé par « Flashs », jamais deux éclairs en moins de 2,5 s. Le verglas est une
  neige avec des plaques (`ReglesVerglas`, `PlacesVerglas` : sol plat, sans obstacle, loin de l'eau et des départs), visibles
  dès l'annonce : dessus, `Modificateurs.Adherence` (6 %) réduit l'accélération au sol, ni la vitesse de pointe ni le saut.
  En ligne, l'hôte tire graine et plaques (`MeteoReseau`), chacun fait glisser sa Froggy. **Un événement nouveau** : sa fiche,
  son icône de HUD, son annonce dans `ReglagesSonMeteo`, et `revelePar` du camouflage si c'est une pluie ; un test échoue sinon.
  **Sons de la météo** : `AmbianceSonore` s'installe seul et suit ce qui tombe (`AmbianceMeteo.Etat`) ; volume Paramètres ▸
  Ambiance, dosage `Postes/6_InterfaceSon/Resources/ReglagesSonMeteo`, montage des prises `Tools/sons/sons_meteo.py`.
- Cookie sacré et gobelin (dossier `Regles/`) : `ReglesCookieSacre` (le gobelin arrive dans la dernière minute,
  capture, lâcher, ramassage, en C# pur) et `PartieCookieSacre` dans la scène, qui fait fuir le gobelin (`FuiteGobelin`,
  préfabriqué `Assets/Froggy/Gobelin/Gobelin_Kappa`, menu **Froggy ▸ Gobelin**) depuis le repère « Départ du gobelin »
  et tient `PorteurCookieSacre` à jour. Une torgnole (`CoupDonne`) ou un cookie lâché le font tomber ; un autre coup
  passe par `PartieCookieSacre.FaireLacher(porteur, direction)`. Réglages :
  `Postes/5_MeteoEvenements/ReglagesCookieSacre.asset`. En réseau, `CookieSacreReseau` envoie l'état de l'hôte ; chez
  un joueur qui n'est pas l'hôte (« Miroir »), il ne décide rien et le montre (`Refleter`).
- HUD de partie (`Assets/Froggy/Scripts/Interface/`) : `ContenuHud` écrit les textes (scores, minuteur, objet,
  torgnole, cookie sacré, météo, fin, en C# pur) et `HudPartie` photographie la partie (`EtatHud`). Il s'installe
  seul en jeu, ne lit que ce que la scène a, et éteint les affichages provisoires des postes (menu **Froggy ▸ HUD de
  partie** pour les retrouver). Un poste qui ajoute un affichage provisoire lui donne une propriété
  `AffichageProvisoire` et le branche dans `HudPartie.PrendreLaPlace` ; une nouvelle information de jeu s'ajoute au
  HUD, pas dans un `OnGUI` de plus. Le dessin habillé (#63, refonte du 19/11/2026) est `VueHud`, sur un Canvas :
  jetons de couleur numérotés, icônes peintes dans `Interface/Resources/Hud/Icones/`, annonces en étiquette penchée,
  score des autres au-dessus de leur tête ; l'ancien dessin revient par **Froggy ▸ HUD de partie habillé**. **Un
  objet ou une météo nouveaux ont une icône** : `FicheObjet.icone`, ou `Hud/Icones/<clé>.png` avec
  `<clé> = ContenuHud.CleIcone(nom)` (« Gel éclair » → `gel_eclair`) ; un test échoue sinon. Recherche et maquette :
  `Docs/Recherches/hud-party-games-2026-11-19.md`.
- Nage (`Assets/Froggy/Scripts/Deplacement/`) : une `ZoneEau` (boîte déclencheur dont le dessus est la surface) sur
  chaque plan d'eau assez profond pour nager ; dedans, `DeplacementWow` passe la main à `NageFroggy` (flotte, nage à
  60 % de la course, plonge avec C ou le bouton est, ressort en sautant). Réglages : `ReglagesNage`. L'éclaboussure et
  le son écoutent `NageFroggy.Entree` et `Sortie`. Bassin d'essai : `Postes/1_MouvementCamera/BassinEssai.prefab`.
- Bots (`Assets/Froggy/Scripts/Bots/`, hors réseau) : `ReglesBot` (les décisions, en C# pur), `CerveauBot` sur la
  Froggy (il « appuie » sur les mêmes commandes qu'un humain : `DeplacementWow.Imposer`, `PartieTorgnoles.Frapper`,
  `PartieObjets.Utiliser`) et `BotsPartie` dans la scène (réglage « nombre de bots » : il copie la Froggy du joueur,
  construit la NavMesh au lancement et coupe les mannequins d'essai). Un repère « Apparition d'un joueur » par joueur,
  bots compris. Réglages : `Postes/3_ReglesBots/ReglagesBot.asset`. Un nouvel objet marche chez les bots sans rien
  changer : ils utilisent celui qu'ils portent quand un rival est proche. Un bot garde un `PlayerInput` **éteint**
  (exigé par `FroggyApparence`) : le joueur de cette machine se reconnaît à un `PlayerInput` **allumé**.
- Équilibrage simulé (`Assets/Froggy/Editor/Equilibrage/`, 8 décembre 2026) : `SimulationPartie` fait jouer une
  partie de bots sans scène ni affichage, avec les vraies règles et `ReglesBot`, sur une grille tirée de l'arène
  (`CarteSimulee`) ; `SeriesEquilibrage` liste les variantes à comparer (`VarianteEquilibrage` : tous les chiffres,
  ceux du jeu par défaut). Menu **Froggy ▸ Équilibrage**, ou sans Unity `Tools/equilibrage` (`dotnet run`). Un
  chiffre de règle se mesure là **avant** d'être changé ; une règle nouvelle aussi (y ajouter son levier). Mode
  d'emploi, constats et propositions : `Docs/Equilibrage/EQUILIBRAGE.md`. Pour essayer une proposition entre humains :
  **Froggy ▸ Équilibrage ▸ Règles en jeu** (`ReglesEnJeu` : valeur du cookie sacré dans `ReglagesPartie`, cookies en
  jeu, lâcher vers le frappeur dans `ReglagesTorgnole`). Le dépôt reste sur « jeu actuel » (règle V1 de Notion) tant
  que l'équipe n'a pas tranché ; un test échoue sinon.
- **Interface « La peau »** (12 décembre 2026, demandée par Florent, « quelque chose de neuf » ; à juger par l'équipe) :
  les menus, le HUD et l'écran de fin prennent les trois couleurs de la grenouille portée (`ContenuSkins` : `Fond`,
  `Nuit` pour le texte, `Ventre` pour les panneaux) et se repeignent quand elle change. Code dans
  `Scripts/Interface/Peau/` : `ThemePeau` (la bascule et l'habit), `DecorPeau` et `FormePeau` (formes), `FocusPeau`
  (l'anneau), `BarreNavigation` (onglets, LB et RB ou Page préc. et suiv.), `EcranAccueil`, `EcranBoutique`,
  `EcranProfil`, et un `<Écran>.Peau.cs` pour chaque écran d'avant. **Un écran nouveau prend ses couleurs dans
  `ThemePeau.Habit`, jamais en dur**, titres en Dela Gothic One (`FabriqueMenu.PoliceTitre`) ; un test vérifie le contraste.
  L'interface d'avant, décrite plus bas (maquettes de Julien), revient par **Froggy ▸ Menus ▸ Interface « La peau »**,
  même en jeu : un écran modifié se regarde dans les deux styles. Recherche :
  `Docs/Recherches/menus-boutique-profil-2026-12-12.md`.
  **Mouvement et sons des menus** (12 décembre 2026, demandés par Florent, à juger en jeu,
  `Docs/Recherches/menus-mouvement-2026-12-12.md`) : chiffres dans `ReglesMouvement`. **Un bouton nouveau passe par
  `FocusPeau.Poser`** (les boutons de `FabriqueMenu` le font déjà) : il y gagne survol, anneau, écrasement, onde, « non »
  (`Refuser`) et sons ; un test échoue sinon. Un panneau qui arrive : `ArriveePeau.Poser`, jamais sur un objet qui a un
  `FocusPeau` ; une couleur qui change : `FonduPeau.Vers` ; un nombre : `CompteurPeau.Montrer`. Un son de menu part par
  `SonsMenu.Jouer(IdSon.Menu…)` (gouttes, caoutchouc, plouf, montés par `Tools/sons/sons_menu.py` depuis les effets du jeu,
  sans crédit). Le joueur dose tout par Paramètres ▸ Confort ▸ Menus animés ; **lire `MouvementPeau.Dose`, 0 doit tout
  poser d'un coup**. L'interface figée et muette revient par **Froggy ▸ Menus ▸ Interface animée**.
- **Skins** (12 décembre 2026, `Docs/Design/PROGRESSION.md` § 6 bis) : huit, deux par espèce, achetés en froggycoins et
  sans effet sur le jeu. `ReglesSkins` (C# pur, dans le module) décide ; `ContenuSkins` porte noms et couleurs,
  `ChoixSkin` ce que le joueur porte, `PeauSkin` pose la texture. La boutique est fermée en `production`. **Un skin
  nouveau s'ajoute à la fin de `ReglesSkins.Catalogue`** (son rang part sur le réseau), avec sa texture, son portrait et
  son prix : `Docs/Services/PROGRESSION.md` § 5 bis ; un test échoue sinon. Essayer sans les services : **Froggy ▸
  Progression ▸ Serveur d'essai local**, avant Play.
- Menus (`Assets/Froggy/Scripts/Interface/`) : la scène `Assets/Froggy/Scenes/Menu.unity`, première du build, porte le
  salon (P2-03) ; `MenuPrincipal` s'y installe seul et montre un écran à la fois (accueil de Julien, Paramètres,
  Rejoindre un salon, Salle d'attente), à la souris comme à la manette. La partie se charge par-dessus et le menu se
  cache jusqu'au retour. Les écrans ne passent que par `Salon.Local` ; leurs textes sont dans `ContenuSalle` (C# pur).
  **Un seul EventSystem pour tous les écrans** (menu, pause, fin de partie) : `SaisieInterface.Assurer()`, jamais un
  EventSystem rangé sous le canevas d'un écran qui se cache (il partait avec lui, et plus aucun bouton du menu ne
  répondait) ; un test échoue sinon.
  Les réglages du joueur (volumes, secousses, flashs, vibrations, de 0 à 1 ; champ de vision en degrés ; touches) :
  `ReglagesJoueur.Actuels`, à lire au moment où l'effet part ; les tests écrivent dans un fichier de test, jamais dans
  le vrai. Paramètres (`PanneauReglages`) s'ouvre aussi depuis la pause ; « Taille du HUD » (75 à 150 %) agrandit le
  HUD de partie. Le style suit les maquettes de Julien (page Notion P6-03, copies dans `Captures/menus/julien/`) :
  `FabriqueMenu` (double bordure, titres à traits verts, curseurs à nénuphar), accueil en variante A (boutons à gauche,
  peinture de la carte à droite), et `EcranChargement` entre le menu et la partie (peinture de la carte, astuce de
  `ContenuChargement`, barre ; il s'efface au compte à rebours). Au lancement du jeu, il couvre aussi l'accueil jusqu'à
  la première réponse de la progression, 15 s au plus (`EcranChargement.Attendre`). Les peintures des cartes vont dans
  `Interface/Resources/Cartes/`. Comparer avec les versions d'avant : menu **Froggy ▸ Menus**.
- Commandes (P6-05, `Scripts/Interface/Commandes.cs`) : **toute touche du jeu est une action de la carte « Player »
  d'`InputSystem_Actions`**, avec une liaison clavier et une manette ; le joueur la change dans Paramètres ▸ Commandes.
  Un poste prend sa copie par `Commandes.Creer("NomAction")` (rendue par `Commandes.Liberer`), ou appelle
  `Commandes.Suivre(playerInput.actions)` ; jamais de `new InputAction` avec une touche écrite en dur. Une nouvelle
  commande s'ajoute aussi à `Commandes.Lignes`. Une touche affichée se lit sur l'action : son icône par
  `IconesTouches.Pour(action, index)` (manette branchée, toutes les touches du clavier du pack), sinon son nom
  (`GetBindingDisplayString`). Icônes **provisoires, à faire valider** : pack « Input Prompts » 1.5a de Kenney (CC0)
  dans `Interface/Resources/Touches`, importées en sprites par `ImportIconesTouches` ; `IconesTouches.Actives = false`
  remet le texte.
- Partie complète : `Assets/Froggy/Scenes/Partie_JardinJaponais.unity`, lancée par « Solo » (avec 3 bots).
  Play sur cette scène démarre au menu, comme le jeu (`DemarrerAuMenu`, à décocher dans **Froggy ▸ Partie complète :
  démarrer au menu**) ; **F5** la joue directement. Le build ne contient que Menu, cette scène et l'arène ; les
  scènes d'avant (petite vitrine, vitrines agrandies, ancien test réseau) sont dans `Scenes/Archives/`. Comme une
  scène de test, elle charge le jardin par-dessus (`DecorDeTest`) et assemble tous les systèmes avec leurs vrais
  réglages (3 min, météo du jardin). **Un nouveau système de jeu s'y ajoute aussi**, pas seulement dans la scène de test
  de son poste, sans ses outils `Essai…`. Ses repères sont provisoires : à placer au Bâtisseur. En ligne, le salon charge
  le jardin puis cette scène : ses repères servent, ses systèmes locaux restent éteints (`SystemesHorsLigne`) et
  `PartieReseau` apporte ceux de l'hôte. Un système ajouté ici va aussi dans `PartieReseau` s'il doit jouer en ligne. `PartieJardinTests`
  vérifie que chaque système y est une fois, et **échoue si un système d'une scène de test de poste y manque**. En
  partie, Échap ou Start ouvre la pause (`MenuPause` : reprendre, rejouer, retour au menu ; le solo se fige). **Un
  script de jeu qui lit la souris la laisse aux menus** (`MenuPause.SourisAuxMenus`, pause ou menu de debug) : sinon,
  au clic, la caméra verrouille le curseur et le bouton ne reçoit rien ; un test échoue sinon.
- Froggy en ligne (`Assets/Froggy/Scripts/Reseau/FroggyReseau.cs`, P2-02, première version sans prédiction) : le salon
  fait apparaître `Prefabs/Reseau/FroggyReseau` pour chaque joueur, un objet réseau invisible (NetworkTransform, client
  autoritaire) plus une copie de la Froggy du jardin (`PlayerTemplate`), faite sur chaque machine comme les bots.
  Chez son propriétaire, elle garde contrôleur, caméra et touches ; chez les autres, elle suit la position reçue, corps
  cinématique, animée par `FroggyApparence.VitesseExterne` / `AuSolExterne`. Elle porte les cookies sous le numéro du
  joueur dans le salon. Revenir aux capsules de test : `prefabJoueur` du `Salon.prefab` sur `CapsuleReseau`.
- Espèces (`Assets/Froggy/Scripts/Especes/`, 9 décembre 2026, design `Docs/Design/RETENTION.md` § 4) : Froggy,
  Ouaouaron, Rainette du Japon, Dendrobate. `Espece` part sur le réseau (une valeur nouvelle s'ajoute **à la fin**),
  `ContenuEspeces` porte les fiches en C# pur (nom, rôle, don, geste, défaut, taille, teintes), `ChoixEspece.Locale`
  le choix du joueur (pour la session, pas encore enregistré). L'écran « Choisis ta grenouille » (`EcranEspeces`,
  `Ecran.Especes`) vient après « Solo » et s'ouvre aussi depuis la salle d'attente (« Changer d'espèce ») ; en salon,
  le choix part à l'hôte (`Salon.ChoisirEspece`, `MembreSalon.Espece`, doublons permis) et `FroggyReseau` l'applique ;
  les bots tirent la leur au hasard. `FroggyApparence.Espece` habille la Froggy avec le modèle de son espèce
  (`ModelesEspeces`, fiche `Personnages/Resources/ModelesEspeces.asset`, remplie par **Froggy ▸ Espèces ▸ Brancher
  les modèles**) : modèles Meshy dans `Personnages/<Espece>/`, armés du squelette de P par
  `Tools/blender/especes_squelette.py` (repères mesurés, poids, contour), importés en humanoïde. Chaque espèce joue
  ses propres gestes (11 décembre 2026, son caractère : `Docs/Design/CARACTERES.md`, proposition) : FBX de
  `Tools/blender/especes_animations.py` dans `Personnages/<Espece>/Gestes/`, contrôleur `<Espece>.controller` refait
  par **Brancher les modèles** ; ses gestes de P reviennent par **Froggy ▸ Espèces ▸ Gestes de Froggy P**. Le geste
  « Attente » part seul après 6 à 10 s immobile (`GestesFroggy`). L'ancienne version (P à la taille de l'espèce et
  reteinte) revient par **Froggy ▸ Espèces ▸ Froggy P teinte** (`VersionEspeces`, pour cet éditeur) ; un build montre
  les modèles et leurs gestes. GLB,
  planches et rendus de contrôle hors dépôt (`Captures/especes/`). Une espèce nouvelle a son portrait
  `Interface/Resources/Especes/<Espece>.png` et son modèle dans la fiche ; un test échoue sinon. Les dons ne sont pas
  encore en jeu.
- Progression (`Assets/Froggy/Scripts/Progression/`, 10 décembre 2026, design `Docs/Design/PROGRESSION.md`, mode
  d'emploi `Docs/Services/PROGRESSION.md`) : XP, niveaux, cookies (la monnaie), quêtes et espèces à débloquer.
  **Le serveur décide** : les règles sont dans `Progression/Regles/`, en C# pur **sans `UnityEngine` ni
  `UnityEditor`** (C# 9, `Newtonsoft.Json` seulement), compilées dans Unity pour les tests et l'affichage, et dans le
  module Cloud Code `Tools/services/ModuleProgression/`, **seul à écrire le profil** (Cloud Save, classe Protected :
  le joueur lit, le serveur écrit). Le jeu appelle le module par `ClientProgression`, garde la réponse dans
  `ProfilJoueur.Actuel` et envoie le résumé de la partie par `SuiviPartie` (score lu comme le HUD). Chiffres et
  quêtes : `Assets/Froggy/Services/Progression.rc` (Remote Config), à ne changer que là (piège du tableau de bord :
  voir le mode d'emploi). Environnements : l'éditeur et les builds de développement visent `development`, les builds
  de sortie `production` (`ServicesFroggy`, une seule connexion pour le relais et la progression) ; **aucun test
  n'appelle les services**. **Un nouveau genre de quête s'ajoute à `ReglesQuetes.Compte` et au design ; une espèce
  nouvelle s'ajoute à `ReglesBoutique.Especes`** ; dans les deux cas, le module se redéploie. Les cadenas de « Choisis
  ta grenouille » se lèvent par **Froggy ▸ Progression ▸ Espèces libres** (éditeur, cochée par défaut) ; outils
  d'essai (cookies, profil à zéro, jour suivant) dans la section « Progression » du menu de debug, en `development`
  seulement. Hors ligne (design § 13) : un certificat signé par le serveur (`MemoireHorsLigne`) garde espèces et
  niveau, et des tickets font compter l'XP des parties solo à la reconnexion ; les clés se tirent par
  `Tools/services/ClesProgression`, **la clé privée n'entre jamais dans le dépôt** (Secret Manager).
- Partie en ligne (`Prefabs/Reseau/PartieReseau`, scripts dans `Scripts/Reseau/Partie/`, #128) : **l'hôte décide,
  les autres montrent** (leurs composants passent en « Miroir »). `PartieReseau` (cookies, temps, gagnant),
  `MeteoReseau`, `CookieSacreReseau`, `TorgnoleReseau` (la touche demande le coup à l'hôte ; le recul part chez le
  propriétaire de la Froggy touchée), `ObjetsReseau` (boîtes, objet tenu, « objet utilisé » envoyé à tous, numéros
  dans l'ordre du salon), `GelReseau` (l'hôte décide qui est gelé), `ReapparitionReseau` (l'hôte décide la chute
  et la réapparition ; la Froggy d'un autre joueur est posée chez son propriétaire ; un repère « Apparition d'un
  joueur » par joueur dans le préfabriqué) et `DashReseau` (chacun lance son dash et l'annonce à l'hôte, qui décide
  du choc et l'envoie à tous). **La Froggy d'un autre joueur a son `DeplacementWow` éteint** : une règle qui
  cherche ses cibles la garde (`gameObject.activeInHierarchy`, pas `isActiveAndEnabled`). Un effet qui ne pousse que les corps non
  cinématiques (super croassement) joue partout et pousse chaque Froggy chez son propriétaire. Une nouvelle mécanique
  de partie s'ajoute à ce préfabriqué avec son script réseau ; la tester à deux fenêtres (skill
  `test-multijoueur-local`, section 7).
- **Pas de marche : Froggy court dès qu'elle bouge** (décision de Florent du 11/12/2026 : « c'est une course donc il
  doit courir »). C'est l'animation qui change, pas la vitesse : `FroggyApparence` donne au contrôleur
  `ReglesGestes.VitesseAnimee` (repos à l'arrêt, course pleine sinon, même en reculant ou ralentie). La marche d'avant
  revient par **Froggy ▸ Personnages ▸ Marche (avant)** (`VersionGestes`, pour cet éditeur).
  **La foulée** (12 décembre 2026, à juger en jeu, `Docs/Recherches/course-2026-12-12.md`) : le clip « Course » des espèces
  était une marche rapide ; il a maintenant un temps en l'air, le talon qui remonte et le buste penché (`foulee` dans
  `Tools/blender/especes_animations.py`, 5 pas par seconde). L'ancien (« CourseAvant ») revient par **Froggy ▸
  Personnages ▸ Course pieds au sol (avant)**. `FouleeTests` mesure le clip et compte les bruits de pas : une cadence
  plus rapide demande de revoir `SonsMouvement.IntervallePas`.
- **Pas de sprint : un dash** (#134, décision de Florent du 18/11/2026). Action « Dash » de l'Input System (Maj gauche,
  R1). Au sol seulement, 4 m en 0,2 s, recharge 3 s (`Postes/1_MouvementCamera/Resources/ReglagesDash.asset`). Le
  geste est dans `DeplacementWow.Dasher` (sauter ou quitter le sol le coupe à la vitesse de course : les portées de
  saut ne changent pas) ; `ReglesDash` (C# pur) tient recharges et assommements ; `PartieDash` s'installe seul en jeu,
  lit la touche du joueur local, bouscule la Froggy percutée et assomme les deux si elles dashaient toutes les deux.
  Un bot ou l'hôte dashe par `PartieDash.Actuel.Dasher(froggy)`. En ligne, l'hôte décide du choc (`DashReseau`, `PartieDash.DashExterne`, `Appliquer`).
  **Effets visuels du dash** (11 décembre 2026, proposition, demandés par Florent) : poussière au départ, images
  rémanentes à la couleur du joueur, traits de vitesse, dérapage à l'arrivée (`VueDash`, chiffres dans
  `ReglesVueDash`) ; le choc passe par le retour de la torgnole (`RetourCoup`, `CartoonCoup`) au poids de
  `ReglesImpact.Bousculade` ou `Assommement` (étoiles qui tournent le temps de l'assommement). Chacun se coupe dans
  **Froggy ▸ Dash ▸ Effets** (`VersionDash`) ; tout décoché rend le dash d'avant. Un nouveau coup choisit son
  `ReglesImpact.PoidsCoup`, sous la torgnole s'il ne fait rien lâcher (un test le vérifie).
- **La course** (11/12/2026, choix de Florent : « on ne rattrape jamais celle qu'on poursuit » ; mesures dans
  `Docs/Equilibrage/EQUILIBRAGE.md`, « La course ») : **l'élan** (`ReglesElan` en C# pur, `PartieElan` s'installe seul
  en jeu, réglages `Postes/1_MouvementCamera/Resources/ReglagesElan.asset`) donne jusqu'à +15 % de course en 2 s sans
  s'arrêter, perdu à l'arrêt, au demi-tour, dans l'eau, et d'un coup quand on est touchée (`CoupDonne`, réapparition,
  `Entrave`) ; **la pile pèse sur le dash** : la recharge s'allonge de 20 % par cookie porté, au plus ×2
  (`ReglesDash.FacteurPile`, `ReglagesDash.rechargeParCookie`) ; le stick court à pleine vitesse au-delà de 0,3
  (`ReglagesWow.coursePleine`). **Un bonus de course qui ne doit pas allonger les sauts se pose « au sol seulement »**
  (`Modificateurs.Poser(…, solSeulement: true)`, lu dans `VitesseAuSol`) : `DeplacementWow` le retire au décollage.
  La course d'avant revient par **Froggy ▸ Course ▸ Course d'avant** (`VersionCourse`) ; un test l'impose par
  `VersionCourse.Imposee`. L'élan se voit (`VueElan`, posé par `PartieElan` : traits de vitesse autour du corps, poussière
  aux pieds au-delà de la moitié ; dosé par le camouflage) ; les deux traits provisoires d'avant reviennent par
  **Froggy ▸ Course ▸ Traits d'élan provisoires**. En ligne, chacun calcule l'élan de sa Froggy et l'envoie
  (`FroggyReseau`, un seizième près, au plus 10 fois par seconde) ; les autres le dessinent
  (`PartieElan.FixerPartExterne`), sans rien décider avec. Écartés par Florent : le poids des cookies sur la vitesse, et la langue (jamais).
- Effets sonores (`Assets/Froggy/Scripts/Audio/`, branchés par #157) : le catalogue `Audio/Froggy_Sons_ElevenLabs.asset`
  (un `IdSon`, ses variantes et réglages ; effets ElevenLabs choisis par Florent en décembre 2026, fabriqués par
  `Tools/sons/integre_sons.py`) et le lecteur `SonsPartie` (préfabriqué `Audio/Resources/Sons_Froggy`), qui écoute
  les événements du socle. `EquipeurSons` s'installe seul en jeu : il pose le lecteur s'il manque, donne
  `SonsMouvement` (pas, saut, atterrissage, plouf, brasses) à chaque Froggy et joue l'ouverture d'une boîte quand
  l'emplacement d'objet se remplit. Rien à poser dans une scène. Un autre son part par
  `SonsPartie.Actif?.Jouer(IdSon.X, position)`. **Un objet nouveau a son son** : un `IdSon` du nom de sa fiche
  (« GelEclair ») avec ses variantes dans les deux catalogues ; un test échoue sinon. Le volume suit Paramètres ▸ Effets.
- Musique (P6-08, `Assets/Froggy/Scripts/Audio/`) : `MusiqueJeu` s'installe seul et joue le thème au menu, puis le
  jardin en partie, puis un jingle de victoire ou de défaite. Version jouée (`ReglagesMusique_ElevenLabs`, décembre
  2026) : des **morceaux** ElevenLabs, chacun une intro puis une boucle en mesures entières, enchaînées à l'échantillon ;
  à la dernière minute, le morceau pressé prend la place de celui de la partie sur une barre de mesure. Fichiers
  `Audio/Musique/*_v02*`, coupés par `Tools/sons/boucles_musique.py` (points de boucle et tempo dans
  `mus_v02_manifeste.json`). `ReglesMusique` (C# pur) décide ce qui joue d'après la partie, en ligne comme en solo
  (il lit `PartieReseau` comme le HUD). Dosage : `Postes/6_InterfaceSon/Resources/`. Volume : « Musique » des
  Paramètres. Menu **Froggy ▸ Musique** pour la couper dans l'éditeur.
- Annonceur (12 décembre 2026, demandé par Florent, `Assets/Froggy/Scripts/Audio/`) : `Annonceur` s'installe seul et lit
  la partie que cette machine montre, en ligne comme en solo. **Le départ** : trois notes sur 3, 2, 1, puis une plus haute
  avec « Partez ! » à l'écran (`ContenuHud.Decompte`) ; la musique attend ce moment (`PhotoMusique.AttendreLeDepart`).
  **Les phrases** : une rainette surexcitée (voix créée pour le jeu, choisie par Florent) annonce la météo, la dernière minute avec le gobelin (une seule phrase :
  ils arrivent ensemble) et la prolongation ; ni victoire ni défaite pour l'instant (choix de Florent). `ReglesAnnonceur`
  (C# pur) : une phrase à la fois, jamais coupée, oubliée après 3 s d'attente. Pendant une phrase, musique et météo
  baissent (`Annonceur.Baisse`). Volumes : Paramètres ▸ Voix, et ▸ Effets pour le départ ; dosage
  `Postes/6_InterfaceSon/Resources/ReglagesAnnonceur`. **Une météo nouvelle a sa phrase** dans cette fiche ; un test
  échoue sinon. Tout ce qu'il dit se lit aussi à l'écran. Le départ muet d'avant : **Froggy ▸ Annonceur**. Fichiers :
  `Tools/sons/genere_voix.py` (payant), puis `voix_annonceur.py` (montage, gratuit).
- **Sons d'avant** (Sound Forge) : menu **Froggy ▸ Sons d'avant (Sound Forge) ▸ Effets / Musique** (`VersionSons`,
  pour cet éditeur, tout de suite) : les effets de Pauline (`Audio/Froggy_Sons.asset`) et la musique en quatre couches
  (`ReglagesMusique.asset`, partition `Tools/musique/froggy_musique.py` ; ses couches gardent la même longueur, sinon
  un test échoue). Un build joue ElevenLabs.

## Les branches

- `main` : versions stables. Ne reçoit que des fusions de `develop`.
- `develop` : intégration, branche par défaut.
- Toutes deux protégées : pull request obligatoire, 1 relecture approuvée (une nouvelle modification annule
  l'approbation), discussions résolues, ni force-push ni suppression, admins compris.
- On travaille sur une branche partie de `develop` : `feature/<sujet>`, `fix/<sujet>`, `art/<sujet>`, puis une pull
  request vers `develop`. La branche s'efface à la fusion.
- `experimental` : la branche d'essai, pour ce qui n'est pas encore décidé (depuis le 10 décembre 2026 : les modes de
  jeu et les espèces). Pull request obligatoire mais sans relecture, ni force-push ni suppression. Un essai part
  d'`experimental` et y revient (`gh pr create --base experimental`) ; ce qui y fait ses preuves passe dans `develop`
  par une pull request ordinaire, avec relecture.
- Les modes et les espèces sont sortis de `develop` par l'annulation `80e256d`. Pour les y remettre, annuler d'abord
  cette annulation (`git revert 80e256d`) : sinon git les croit déjà là et ne ramène rien. Pour recopier `develop`
  dans `experimental`, la première fois, fusionner `develop` puis annuler `80e256d` dans la même pull request : sinon
  les modes et les espèces disparaissent aussi d'`experimental`.
- Une IA ne commite jamais sur `main` ni sur `develop`, et n'ouvre une pull request que sur demande.

## Les tâches

- Chaque tâche est une issue de ce dépôt, sur le tableau, avec un **Domaine** et une **Priorité** (Haute, Moyenne,
  Basse).
- Colonnes : Backlog (à préciser), Prêt (claire, peut être prise), En cours, En revue (pull request prête à relire),
  Terminé.
- Une carte « En cours » ou « En revue » appartient à quelqu'un : ne pas la reprendre sans son accord.
- Une issue se crée par le formulaire **Tâche** ou **Bug** de GitHub. Une IA qui la crée en ligne de commande reprend
  les titres du formulaire en `###`, dans le même ordre : Domaine, Résultat attendu, C'est fini quand…, Références,
  Hors sujet (pour un bug : Domaine, Ce qui se passe, Ce qui devrait se passer, Pour le reproduire, Capture ou vidéo).
- La case Domaine d'une carte se remplit toute seule depuis le formulaire, quand elle est vide : une veille de la
  gestion de projet lance `Tools/tableau_domaine.py`. Une case remplie n'est jamais réécrite ; un bug en « Je ne sais
  pas » se règle à la main, au tri.
- Une tâche floue reste en Backlog, sa question en commentaire.
- Prendre une tâche, commiter, pousser, ouvrir et relire une pull request : skill `livrer`.

## Garde-fous (pour toute IA, toute session)

Chacun a coûté cher sur un projet précédent (Eku, Lovecraft, Glouton). Le détail est dans le skill `session-froggy`.

1. **Jamais de commit ni de push sans demande explicite.** Un push par demande : un accord donné une fois ne vaut pas
   pour la suite. Messages de commit en français, « Sujet : ce qui change ».
2. **D'autres personnes et d'autres IA travaillent en parallèle.** `git status` au départ ; des modifications qui ne
   viennent pas de toi se construisent par-dessus, elles ne se défont jamais. Relire un fichier juste avant de l'éditer.
3. **Ne jamais écrire un script ni recompiler pendant que Unity est en mode Play.** Vérifier l'état de l'éditeur **seul,
   dans un appel à part**, lire la réponse, puis agir (skill `unity-mcp`).
4. **Les vraies sauvegardes et réglages des joueurs sont intouchables** : les tests et captures passent par des
   fichiers de test.
5. **Outils payants (Meshy, Higgsfield, API d'images…)** : jamais sans annoncer la chaîne entière et son coût total, ce
   qui pourrait échouer, et vérifier que les références suffisent. Le gratuit d'abord. Un asset ne part en génération
   payante qu'après validation explicite de sa planche (skill `production-assets`).
6. **Les clés ne se lisent jamais** (`.env`, jetons) : les serveurs MCP les voient déjà.
7. **Garder l'ancienne version** quand on remplace un rendu, un modèle ou une ambiance, avec un moyen de basculer :
   l'équipe compare avant de choisir.
8. **Montrer le résultat** (capture, planche, son à écouter) avant de dire que c'est bon. Ce qui se juge à l'œil ou à
   l'oreille (ressenti, rendu, mixage) se juge en jeu par un humain : le dire dans le compte rendu.
9. **Ne pas inventer** : un fait, un chiffre ou une API qu'on n'a pas vérifiés se marquent comme hypothèses.

## Les skills du projet

Dans `.claude/skills/` (copie pour Codex dans `.agents/skills/`, voir plus bas). Charger celui du domaine **avant**
d'écrire ; plusieurs si besoin.

| Tu touches à… | Skill |
|---|---|
| Début de session, « continue », état des lieux, avant de dire « fini » | `session-froggy` |
| Prendre une tâche du tableau, commit, push, pull request, relecture | `livrer` |
| Piloter ou tester Unity par une IA (MCP), captures, tests, build | `unity-mcp` |
| Réseau, autorité, synchronisation, bots, simulation d'équilibrage, anti-boule-de-neige | `multijoueur-equilibrage` |
| Code FishNet (API de la version installée, prédiction, latence, port, NetworkManager) | `reseau-fishnet` |
| Tester à 2, 3 ou 4 sur une machine (Multiplayer Play Mode), mémoire, fenêtres de joueur | `test-multijoueur-local` |
| Contrôleur de Froggy, saut, nage, vitesse, tolérances | `ressenti-mouvement` |
| Caméra 1re / 3e personne, cadrage, secousse | `camera` |
| Coups, capacités, malus, gel d'image, vibration, lisibilité et équité | `impact-feedback` |
| Effet visuel, particule, animation de décor | `rendu-vivant` |
| Effet qui secoue, flashe ou vibre ; info à l'écran ; menus ; commandes | `accessibilite` |
| Commander, générer ou intégrer un asset ; prompt Gemini ou GPT ; outil payant | `production-assets` |
| Meshy, modèle 3D, personnage riggé, Blender, import dans Unity | `route-3d-meshy` |
| Objet modélisé par script Blender, reconnaissable de loin (cookies, ramassables) | `modele-3d-blender` |
| Direction artistique d'une arène, concept art, palette, juger des tirages | `direction-artistique` |
| Images animées 2D par GPT / Codex (HUD, icônes, flipbooks d'effets) | `animation-gpt` |
| Brancher un son, une musique, le mixage | `son-integration` |
| Composer une musique, fabriquer un effet sonore | `composition-audio` |
| Faune, eau, pluie, végétation, lumière : tout ce qui doit paraître vrai (recherche d'abord) | `recherche-reference` |
| Météo, eau, vent, shaders, rendu stylisé, performances du rendu | `tech-art` |

## Pour les skills

- On modifie **`.claude/skills/`**, puis on lance `python3 Tools/sync_skills.py` pour recopier vers `.agents/skills/`
  (Codex). Ne jamais éditer la copie.
- Un skill garde les leçons **avec leur raison** (ce qui s'est passé, quand). Une leçon nouvelle s'y ajoute ; une règle
  qui ne tient plus se corrige ou s'efface.
- D'où vient chaque skill, et ce qui n'a pas été repris : `Docs/IA/HERITAGE.md`.
