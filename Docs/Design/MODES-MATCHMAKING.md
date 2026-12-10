# Modes de jeu, groupes et matchmaking

Conception écrite par Claude le 9 décembre 2026, à la demande de Florent (« ajoute les différents modes de jeu, le
matchmaking, avec toute l'interface qui va avec »). Elle part de `Docs/Design/RETENTION.md` (sections 3 et 5).
**Rien n'est encore codé.** Chaque point porte son statut :

- **Décidé** : tranché par Florent (date) ;
- **Proposé** : choix de Claude, que l'équipe peut corriger ;
- **À vérifier** : hypothèse technique pas encore confirmée.

## 1. Pourquoi

Le jeu sera gratuit, en bêta fermée dès janvier 2027 (`RETENTION.md`, section 2). Aujourd'hui, on ne joue en ligne qu'à
plusieurs amis qui s'échangent un code. Pour qu'un joueur seul trouve une partie, et pour que des amis jouent ensemble
contre d'autres, il faut des modes, une file d'attente et des groupes.

## 2. Ce qui est décidé

| Quoi | Statut |
|---|---|
| Accueil façon Overwatch : NORMAL ou CLASSÉ, puis 2v2, 3 joueurs ou 4 joueurs | Décidé (9 déc., `RETENTION.md`) |
| CLASSÉ affiché grisé et indisponible jusqu'en juin 2027, niveau 10 requis | Décidé (9 déc.) |
| 1v1 seulement en partie privée, jamais dans une file | Décidé (9 déc.) |
| Quand la file ne se remplit pas : **on attend qu'elle soit pleine**, avec un bouton « Jouer contre des bots en attendant » (pas de bots en ligne) | Décidé (9 déc., choix C) |
| Les groupes d'amis entrent dans la file ensemble, **dès maintenant** | Décidé (9 déc.) |
| La file passe par **Unity Matchmaker** (files et règles dans Unity Cloud), pas par une recherche maison sur Lobby | Décidé (9 déc., choix 2) |
| Le groupe et le salon privé ne font qu'un | Proposé (9 déc., pas d'objection de Florent) |
| Le CLASSÉ, en juin, se joue sans bots | Décidé (9 déc.) |

## 3. Buts, non-buts, anti-buts

**Buts**

- Choisir un mode et entrer dans une file NORMAL, seul ou en groupe (2v2, 3 joueurs, 4 joueurs).
- Former un groupe par code (il n'y a pas encore de liste d'amis), puis lancer une recherche ou une partie privée
  (1v1, 2v2, 3 ou 4 joueurs).
- Jouer contre des bots pendant l'attente, et rejoindre la partie trouvée sans rien faire.
- Le 2v2 en jeu : équipes, score d'équipe, pas de coups entre coéquipiers, couleurs d'équipe.
- Tout l'écran qui va avec, dans le style des menus de Julien (`FabriqueMenu`), à la souris comme à la manette.

**Non-buts (pour plus tard)**

- Le CLASSÉ jouable (note, ligues, saisons) : seulement son bouton grisé.
- Niveau de compte, XP, pseudos, liste d'amis Steam : les joueurs restent « Joueur 1 » à « Joueur 4 », comme dans le
  HUD aujourd'hui.
- La passe de cookie à la langue en 2v2 : la langue n'existe pas encore.
- Les bots en ligne, le remplacement d'un joueur qui part (Notion V1 : « un joueur qui part n'est pas remplacé »).
- Le choix d'une espèce de grenouille sur l'écran Jouer (`RETENTION.md`, section 4).

**Anti-buts (ce qui serait un échec même si ça marche)**

- Un joueur qui ne sait pas où il en est : en recherche, en partie contre des bots, connecté ou non.
- Une partie trouvée qui attend qu'un joueur clique « Accepter » : trois personnes attendraient la quatrième.
- Des tests qui touchent les vrais profils ou la vraie file de production (garde-fou 4 d'`AGENTS.md`).
- Un parcours qu'on ne peut tester qu'avec quatre machines : il faut pouvoir tout voir seul, avec une file simulée.

## 4. Le parcours du joueur

### Accueil

La maquette de Julien a trois boutons. « Rejoindre un salon » devient **« Jouer »**. « Paramètres » et « Solo » restent.
Le groupe se gère depuis l'écran Jouer (proposé : pas de quatrième bouton sur l'étang de Julien).

### Écran Jouer

```
                                   JOUER
   [ NORMAL ]      [ CLASSÉ ]  🔒 « Ouvre en juin 2027 · niveau 10 »
   ( 2v2 )   ( 3 joueurs )   ( 4 joueurs )   ( 1v1 · partie privée )

   ┌ Ton groupe ──────────────────────────── code  KRBF7Q ┐
   │  ★ Joueur 1 (toi, chef)   Joueur 2   · libre   · libre │
   │  [ Inviter : montrer le code ]  [ Rejoindre un groupe ]  [ Quitter ] │
   └──────────────────────────────────────────────────┘

   [ RECHERCHER ]                       [ PARTIE PRIVÉE ]
```

- Seul le chef choisit le mode et lance. Les autres voient ses choix en direct.
- **Rechercher** : grisé en 1v1, et en 2v2 pour un groupe de 3 (un groupe joue dans la même équipe). Le texte dit pourquoi.
- **Partie privée** : active quand le nombre de joueurs du groupe est celui du mode. En 2v2 privé, les équipes suivent
  l'ordre du groupe, et le chef peut les échanger (proposé).
- Sans groupe, on est seul : pas besoin de créer quoi que ce soit pour chercher. Le groupe se crée au premier
  « Inviter ».
- Le CLASSÉ prend le focus de la manette (pour qu'on lise pourquoi il est fermé), mais ne s'ouvre pas.

### Recherche

```
   Recherche d'une partie · 4 joueurs · NORMAL
   0:37
   [ Jouer contre des bots en attendant ]
   [ Annuler ]   (le chef seulement ; un membre peut quitter le groupe)
```

- Unity Matchmaker ne dit pas combien de joueurs attendent : **l'écran ne montre pas « 2/4 »**, seulement le temps
  écoulé (le même chez tous les membres du groupe).
- L'attente n'a pas de fin : quand Unity abandonne un ticket (délai de la file), le jeu en recrée un tout seul, sans
  rien montrer au joueur.

### Pendant la partie contre des bots

- Elle se joue dans le mode cherché : en 2v2, toi et un bot contre deux bots ; à 3 ou 4 joueurs, chacun pour soi.
- Un bandeau en haut du HUD : « Recherche · 4 joueurs · 1:12 ». Chaque membre d'un groupe joue sa propre partie.
- Partie trouvée : « Partie trouvée ! Départ dans 5 », puis on quitte la partie de bots et on rejoint les autres. Pas de
  bouton « Accepter ».

### Partie trouvée

- Un écran de 3 s montre les joueurs et, en 2v2, les deux équipes (couleur et forme), puis l'écran de chargement
  existant (`EcranChargement`).
- Pas de « Prêt » en NORMAL : la partie démarre quand tout le monde est connecté.
- Si quelqu'un n'arrive pas dans les 30 s (proposé), ceux qui sont là repartent dans la file tout seuls, avec un
  message (« Un joueur n'a pas pu se connecter : on recherche à nouveau »).

### Fin de partie

- L'écran de fin garde « Rejouer » et « Retour au menu ».
- Après une partie trouvée, « Rejouer » relance une recherche dans le même mode, avec le même groupe (le chef ou un
  joueur seul ; un membre revient à l'écran Jouer et attend son chef). Les inconnus de la partie ne sont pas gardés.
- Après une partie privée, tout le groupe revient à l'écran Jouer, et le chef peut relancer.
- Si l'hôte quitte en pleine partie, elle s'arrête pour tous (« L'hôte a quitté la partie »), comme aujourd'hui : c'est
  la limite du pair à pair.

## 5. Les modes en jeu

| Mode | Joueurs | Où | Bots en Solo |
|---|---|---|---|
| 1v1 | 2 | Partie privée seulement | 1 bot |
| 2v2 | 4, en deux équipes | File et partie privée | 1 allié, 2 adversaires |
| 3 joueurs | 3, chacun pour soi | File et partie privée | 2 bots |
| 4 joueurs | 4, chacun pour soi | File et partie privée | 3 bots (le Solo d'aujourd'hui) |

**Solo.** Le bouton « Solo » de l'accueil ouvre un petit choix de mode (proposé), puis lance la partie complète avec les
bots du tableau. C'est aussi ce qui permet de tester le 2v2 seul, et par les agents.

**Le 2v2 (proposé, sauf les équipes elles-mêmes) :**

- **Score d'équipe** : la somme des cookies des deux coéquipiers. L'équipe qui en a le plus gagne. En cas d'égalité, la
  prolongation existante continue jusqu'à ce qu'une équipe mène.
- **Cookie sacré** : la règle en vigueur s'applique à l'équipe du porteur (aujourd'hui, Notion V1 : le porteur à la fin
  gagne ; si `RETENTION.md` la remplace, les cookies tirés vont au score de l'équipe).
- **Aucun coup entre coéquipiers** : la torgnole, le gel éclair, l'onde du super croassement et la bousculade du dash
  ignorent l'allié. Un coéquipier camouflé reste visible (contour) pour son allié.
- **Couleurs d'équipe** : deux couleurs, chacune doublée d'une forme (skill `accessibilite` : jamais la couleur seule).
  Les jetons du HUD, le score au-dessus des têtes et l'écran de fin passent aux équipes (« Ton équipe a gagné ! »).
- **Bots** : un bot ne vise jamais son allié et ne lui court pas après pour le cookie sacré.
- **Simulateur d'équilibrage** : le 2v2 s'y ajoute comme levier (`VarianteEquilibrage`), comme toute règle nouvelle
  (`AGENTS.md`).

## 6. La file : Unity Matchmaker

### Les files

Une file par mode, décrite dans des fichiers de configuration rangés dans le dépôt et envoyés vers Unity Cloud depuis
l'éditeur (fenêtre Deployment ; le paquet installé lit les fichiers `.mmq`, vu le 9 déc. dans
`com.unity.services.multiplayer` 2.4.1, dossier `Editor/Matchmaker/Authoring`).

| File | Équipes (règles) | Joueurs par ticket | Hébergement |
|---|---|---|---|
| `normal-2v2` | 2 équipes de 2 | 1 ou 2 | Match ID (pair à pair) |
| `normal-3j` | 1 groupe de 3 | 1 à 3 | Match ID |
| `normal-4j` | 1 groupe de 4 | 1 à 4 | Match ID |
| `essai-2j` | 1 groupe de 2 | 1 ou 2 | Match ID, **environnement de développement seulement** |

- La file `essai-2j` sert à tester à deux fenêtres (quatre fenêtres de Unity sur une machine, c'est trop de mémoire :
  skill `test-multijoueur-local`).
- Le jeu lancé dans l'éditeur, ou dans un build de développement, se connecte à l'environnement **development** de
  Unity ; seul un build de sortie va en **production** (garde-fou 4).
- **À vérifier :** Unity garde les joueurs d'un même ticket dans la même équipe ; la durée maximale d'un ticket dans une
  file (le jeu en recrée un de toute façon) ; la limite de fréquence des demandes d'état d'un ticket.

### Un ticket par groupe

- Le chef (ou le joueur seul) crée **un seul ticket avec tous les joueurs du groupe**. L'API de session installée ne met
  qu'un joueur par ticket (`MatchmakerManager.StartAsync`) : on passe donc par `MatchmakerService.Instance`
  (`CreateTicketAsync(List<Player>, CreateTicketOptions)`, `GetTicketAsync`, `DeleteTicketAsync`), public dans le même
  paquet (vu le 9 déc.).
- Le chef interroge l'état du ticket (toutes les 2 s, proposé) et l'écrit dans le groupe : en recherche (avec l'heure de
  départ), trouvée (avec l'identifiant de la partie), échouée.
- Ticket abandonné par Unity (délai de la file) : le chef en recrée un, et l'heure de départ affichée ne change pas.
- Annuler : le chef supprime le ticket. Un membre qui quitte le groupe annule la recherche pour tous (son identifiant est
  dans le ticket) ; le chef relance.

### Du match trouvé à la partie FishNet

1. Unity rend un identifiant de partie (affectation « Match ID »). Chaque joueur (le chef le transmet à ses membres par
   le groupe) entre dans la session Unity de cet identifiant : `MultiplayerService.Instance.CreateOrJoinSessionAsync`
   (vu le 9 déc.). Le premier arrivé en devient l'hôte.
2. Chaque joueur y écrit son identifiant de groupe (pour faire les équipes du 2v2).
3. L'hôte ouvre le salon FishNet par Unity Relay, **avec le code existant** (`Salon`, `RelaisSalon`), et écrit le code
   Relay dans la session. Les autres le lisent et rejoignent le salon comme aujourd'hui.
4. L'hôte forme les équipes : deux joueurs d'un même groupe ensemble, les autres dans l'ordre. Chaque joueur se présente
   au salon FishNet avec son identifiant Unity, pour que l'hôte relie connexion et équipe.
5. Quand tous les joueurs attendus sont dans le salon, l'hôte lance la partie, sans « Prêt ».

On n'utilise pas le module réseau des sessions (fait pour Netcode for GameObjects) : la session ne sert qu'à se
retrouver, FishNet et Relay font la partie, comme aujourd'hui.

## 7. Le groupe

- Une session Unity privée de 4 places, qu'on rejoint par son code (`JoinSessionByCodeAsync`, vu le 9 déc.). Elle ne
  porte aucune partie : seulement les membres et l'état partagé (mode choisi, recherche, partie trouvée, code Relay
  d'une partie privée).
- Le chef est l'hôte de la session. S'il part, Unity en désigne un autre (**à vérifier**), qui devient chef.
- Le groupe reste ouvert pendant les parties : c'est lui qu'on retrouve à l'écran Jouer après une partie.
- **Partie privée** : le chef ouvre le salon FishNet par Relay et écrit son code dans le groupe ; les membres le
  rejoignent ; la partie part quand tout le groupe est là.
- L'ancien « Rejoindre un salon » (code Relay et réseau local sans internet) reste accessible dans l'éditeur, par le menu
  **Froggy ▸ Menus ▸ Salon d'avant**, pour tester sans Unity Cloud et pour comparer (garde-fou 7).

## 8. Les façons de faire envisagées

1. **Tout par Lobby** (recherche de sessions filtrées par mode, sans configuration dans Unity Cloud). Rien à déployer, se
   teste tout de suite ; mais pas de niveau de compétence, et une petite course possible entre deux groupes qui visent
   la même place. **Écartée par Florent** au profit de la suivante.
2. **Unity Matchmaker**. Files et règles dans Unity Cloud, tickets de groupe natifs, bonne base pour le CLASSÉ de juin.
   Demande une configuration déployée, et les groupes passent par l'API bas niveau du Matchmaker. **Choisie par Florent
   le 9 décembre.**
3. **Le salon FishNet comme groupe.** Écartée : un membre connecté au chef ne pourrait plus jouer contre des bots
   pendant l'attente (choix C).

## 9. Comment c'est rangé (proposé)

Dossier `Assets/Froggy/Scripts/Reseau/Recherche/` :

| Pièce | Rôle |
|---|---|
| `ModeDeJeu` | Les quatre modes : nombre de joueurs, équipes, file, privé seulement, bots du Solo. C# pur. **Construit dans `Scripts/Regles/ModeDeJeu.cs`** (étape 1, 9 décembre 2026) : les règles de partie et les bots s'en servent sans dépendre du réseau. |
| `ReglesRecherche` | Ce qui est permis (taille du groupe et mode, qui lance), les étapes (repos, recherche, trouvée, connexion, en partie), les délais. C# pur, testé. |
| `ContenuRecherche` | Tous les textes des écrans (« Rechercher est grisé : un groupe de 3 ne joue pas en 2v2 »). C# pur, testé. |
| `IFileAttente` | **La seule porte d'entrée des écrans** : `Rechercher(mode, joueurs)`, `Annuler()`, état, heure de départ, événements « trouvée » et « erreur ». |
| `FileMatchmaker` | La vraie, par Unity Matchmaker. |
| `FileSimulee` | Trouve une partie au bout de quelques secondes et remplit les autres places avec des bots, en local. Pour les tests, les agents, et l'éditeur sans Unity Cloud (menu **Froggy ▸ Matchmaking ▸ File simulée**). |
| `IGroupe`, `GroupeSession`, `GroupeSimule` | Le groupe par session Unity, et sa version simulée. |
| `RecherchePartie` | S'installe seul, survit aux changements de scène (la recherche continue pendant la partie de bots), mène le passage du match trouvé au salon FishNet. |

- Les équipes du jeu : `ReglesEquipes` (C# pur, dossier `Regles/`) : qui est allié de qui, score d'équipe, gagnant.
  `ReglesPartie`, `ReglesTorgnole`, le gel, le super croassement, le dash et `ReglesBot` le consultent. En ligne,
  `PartieReseau` reçoit le mode et les équipes de l'hôte.
- Le salon (`EtatSalon`) apprend le mode (nombre de joueurs attendu au lieu de « 2 à 4 ») et l'équipe de chaque membre.
- Les écrans (`Scripts/Interface/`) : `EcranJouer`, `EcranRecherche`, `EcranPartieTrouvee`, le bandeau de recherche dans
  le HUD (règle d'`AGENTS.md` : une information à l'écran en partie passe par le HUD), et le choix du mode du Solo.
- La connexion aux services de Unity reste à un seul endroit (`RelaisSalon.Connecter`), qui choisit aussi
  l'environnement (development ou production).
- Les fichiers de file : `Assets/Froggy/Reseau/Matchmaker/` (proposé).

## 10. Ce que Florent doit faire dans Unity Cloud

Personne d'autre n'a l'accès au tableau de bord. Sans ces étapes, seule la file simulée marche.

1. Activer **Lobby** et **Matchmaker** pour le projet (Relay l'est déjà), dans l'environnement development d'abord.
2. Envoyer les fichiers de file depuis l'éditeur (fenêtre Deployment), d'abord dans development.
3. **Coût, à vérifier sur la page des prix :** d'après la documentation de Unity, Matchmaker est gratuit quand on
   l'utilise avec Relay ; Lobby et Relay ont des paliers gratuits. Dépasser un palier gratuit bloque tous les services
   de Unity du projet ([prix de Unity Gaming Services](https://unity.com/products/gaming-services/pricing),
   [facturation](https://docs.unity.com/services/pricing-and-billing)).

## 11. Vérifications

- **Tests EditMode** : modes et règles de la recherche, textes, équipes (score, gagnant, prolongation, pas de coups entre
  alliés, bots), salon par mode, écrans menés par la file simulée (accueil → Jouer → recherche → trouvée → partie →
  retour), présence des nouveaux systèmes dans `Partie_JardinJaponais` (`PartieJardinTests`), levier 2v2 du simulateur.
- **Vu seul, en jeu** : un 2v2 contre des bots ; tout le parcours sur la file simulée ; captures de chaque écran.
- **Par un humain** :
  - test à deux fenêtres sur la file `essai-2j` (il faut cocher Player 2 : skill `test-multijoueur-local`) : recherche,
    partie trouvée pendant une partie de bots, partie, retour, groupe de 2 ;
  - un vrai 2v2 à quatre personnes (une machine chacune), comme le prévoit `RETENTION.md`, étape 4.

## 12. Ordre de travail, avec un arrêt pour juger

1. **Les modes en jeu** : `ModeDeJeu`, `ReglesEquipes`, 2v2 en Solo avec bots, choix du mode du Solo, 2v2 en ligne dans
   `PartieReseau`. *Arrêt : Florent joue un 2v2 contre des bots.* Fait le 9 décembre 2026 (constats du simulateur dans
   `Docs/Equilibrage/EQUILIBRAGE.md`).
2. **Les écrans sur la file simulée** : Jouer, groupe, recherche, bandeau en partie, partie trouvée, fin de partie.
   *Arrêt : captures, puis Florent parcourt le tout.*
3. **La vraie file** : fichiers de file, `FileMatchmaker`, groupe par session, passage au salon FishNet.
   *Arrêt : Florent active les services et envoie les fichiers ; test à deux fenêtres sur `essai-2j`.*
4. **La partie privée par le groupe**, et l'ancien salon rangé derrière le menu de l'éditeur. *Arrêt : test à deux.*

## 13. Ce qui change par rapport à Notion

- La page « V1 » dit : « un joueur héberge, les autres rejoignent avec un code (pair à pair) ». Le pair à pair reste,
  mais on se trouve aussi par une file, et le 2v2 s'ajoute au « chacun pour soi ».
- La V1 ne parle ni de modes, ni de matchmaking, ni de groupes.

Notion n'est pas modifié : à mettre à jour quand l'équipe le demande, avec `RETENTION.md`.

## 14. Laissé à celui qui construit

- Les deux couleurs et les deux formes des équipes (avec le skill `accessibilite`), la mise en page exacte des écrans
  (dans le style de `FabriqueMenu`).
- Les noms des propriétés de session, l'intervalle d'interrogation du ticket dans la limite de Unity, les textes
  d'erreur exacts (dans `ContenuRecherche`).
- La façon de quitter proprement une partie de bots quand une partie est trouvée (le chemin de « Retour au menu » de la
  pause existe déjà : `MenuPause.RetourAuMenu`). Attention : « Solo » détruit le salon de la scène Menu
  (`MenuPrincipal.LancerSolo`) ; le passage au salon FishNet se fait donc une fois revenu au menu, avec le salon neuf.
- Ce que voit un joueur quand la partie est trouvée pendant un écran de chargement ou la pause.
