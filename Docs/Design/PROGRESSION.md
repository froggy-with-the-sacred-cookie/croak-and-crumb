# Progression du joueur : XP, niveaux, cookies (monnaie), quêtes, espèces à débloquer

Design écrit par Florent et Claude le 10 décembre 2026, pour la branche `experimental`. **Florent l'a validé le
10 décembre 2026.** Les propositions qu'il contient restent des choix par défaut, à régler pendant la bêta. Il
prolonge `Docs/Design/RETENTION.md` (section 5 et étape 5 de la section 7) et le remplace sur les points où ils
diffèrent (nom de la monnaie, prix des espèces, rythme). Chaque point porte son statut :

- **Décidé** : tranché par Florent ;
- **Proposé** : choix de Claude, à corriger ;
- **À vérifier** : hypothèse technique pas encore confirmée, à vérifier avant d'écrire le code qui en dépend.

Le **compte Froggy** (pseudo, mot de passe, mot de passe oublié, site web, Steam et Epic) est un second projet, conçu
après celui-ci (section 11). Ce document ne le construit pas, mais il le prépare.

### Les deux monnaies (décidé le 10 décembre)

| Monnaie | Gratuite ou payante | Sert à | Dans ce projet |
|---|---|---|---|
| **Cookies** (remplacent les « miettes » de `RETENTION.md`) | gratuite, gagnée en jouant | débloquer les espèces | **oui** |
| **Froggycoins** | payante | les skins et les objets de collection | la boutique de skins, sans argent réel (section 6 bis) ; la vente en juin |

**Les cookies gagnés en partie deviennent la monnaie (décidé par Florent le 10 décembre).** Les cookies qu'on a à la
fin de la partie s'ajoutent un pour un à son solde. Jouer sérieusement rapporte donc directement, et il n'y a plus
deux sortes de cookies à distinguer : la monnaie garde l'icône du cookie de l'arène.

Dans le code, le solde porte quand même un nom à lui (`Monnaie`, `monnaie.cookies`), pour ne pas se mêler aux
cookies d'une partie (`PorteurCookies`, `ReglesCookies`).

## 1. Pourquoi

Donner envie de revenir : chaque partie fait avancer quelque chose qui reste. On gagne de l'XP et des niveaux, on
gagne des cookies (la monnaie) qui débloquent les espèces, et des quêtes poussent à essayer une espèce ou un mode.

La progression doit **survivre à tout** : réinstaller le jeu, changer de machine, revenir trois mois ou trois ans plus
tard. Le joueur retrouve toujours sa progression, sans limite de durée (décidé).

## 2. Ce qu'on fait, ce qu'on ne fait pas

**On fait :**

- l'XP et le niveau de compte ;
- les cookies (monnaie gratuite) ;
- le déblocage des espèces avec les cookies ;
- les quêtes du jour et de la semaine ;
- l'affichage de tout cela : en-tête de l'accueil, écran des quêtes, cadenas dans « Choisis ta grenouille », gains sur
  l'écran de fin.

**On ne fait pas (plus tard, ou autre projet) :**

- le compte Froggy, le site, la connexion Steam et Epic (projet 2) ;
- les exploits, le carnet de la mare, le classé, le passe de saison ;
- la vente de froggycoins contre de l'argent réel et les objets de collection (la boutique de skins, elle, est faite depuis
  le 12 décembre 2026, fermée aux vrais joueurs : section 6 bis) ;
- notre propre serveur de partie (projet 3, section 11) : ce projet-ci s'y prépare seulement ;
- l'espèce gratuite de la semaine (facile à ajouter ensuite : une clé de plus dans les réglages) ;
- le vote à la majorité contre un hôte qui ment (avec le classé, en juin) ;
- l'effacement de la progression entre la bêta et l'accès anticipé.

**Ce qui serait un échec, même si ça marche :**

- un joueur peut se donner des cookies ou de l'XP en modifiant un fichier ou une requête ;
- un test, une capture ou un essai d'un développeur écrit dans le profil d'un vrai joueur (garde-fou n° 4 d'`AGENTS.md`) ;
- une quête pousse à jouer contre la victoire, par exemple « donne 20 torgnoles » (décidé, `RETENTION.md`) ;
- changer un chiffre oblige à refaire une version du jeu ;
- un joueur perd un niveau déjà atteint parce qu'un réglage a changé.

## 3. Contraintes

- Base en ligne : **Unity Gaming Services** (décidé le 9 décembre). Le projet est relié à Unity Cloud
  (`cloudProjectId` 64268eee-…, organisation studioflow, choisie par Florent le 10 décembre ; avant : 81a96fcf-…).
  La connexion anonyme existe déjà, mais seulement pour le relais
  (`Scripts/Reseau/Salon/RelaisSalon.cs`).
- Paquets installés : `com.unity.services.authentication` 3.8.0, `core` 1.18.0, `multiplayer` 2.4.1, `deployment`.
  **Non installés :** Cloud Save, Cloud Code, Remote Config, et l'outillage pour l'Access Control (Services Tooling).
- La progression s'appuie sur les **espèces** et les **modes de jeu**, qui n'existent que sur `experimental` : le
  travail part donc d'`experimental` et y revient.
- **Les clés ne se lisent jamais.** Le déploiement vers Unity (fenêtre *Services ▸ Deployment* de l'éditeur, ou
  `ugs deploy`) se fait par un humain connecté au projet, ou par l'éditeur déjà connecté, avec son accord.
- Les règles en C# pur se compilent **hors de Unity**, comme le simulateur (`Tools/equilibrage`). Ici elles tourneront
  aussi **chez Unity**, dans le module Cloud Code : elles ne doivent donc rien utiliser de `UnityEngine`, pas même
  `Mathf`.

## 4. Façons de faire (choix de Florent : la 1)

1. **Les serveurs de Unity décident (choisie).** À la fin d'une partie, le jeu envoie un résumé à un module C# hébergé
   chez Unity (Cloud Code). Le module calcule l'XP, les cookies et les quêtes avec les chiffres de Remote Config, puis
   écrit le profil (Cloud Save). Le jeu ne peut **que lire** son profil. Rien ne se triche en modifiant un fichier, et
   c'est prêt pour la monnaie payante de juin. Le prix à payer : un module à déployer chez Unity.
2. **Le jeu décide, Unity ne fait que garder le profil.** C'est le plus rapide, mais n'importe quel outil de triche
   donne 10 000 cookies, et tout serait à refaire avant juin.
3. **Comme la 1, avec Unity Economy pour les cookies et les espèces.** On aurait les outils de Unity pour les monnaies,
   mais un service de plus et un profil en deux morceaux. L'achat Steam ou Epic de juin ne passerait sans doute pas
   par Economy (à vérifier). On pourra y passer en juin si ça sert.

## 5. Ce que voit le joueur

### Accueil : un en-tête

```
 Niveau 4  [██████░░░░] 320 / 600 XP        (cookie) 545        [ Quêtes (3) ]
```

- Au lancement du jeu, l'écran de chargement couvre l'accueil jusqu'à la première réponse du serveur, 15 s au plus
  (la limite d'une fonction Cloud Code ; idée de Florent, 10 décembre). Tant qu'elle n'est pas arrivée, l'en-tête dit
  « Connexion aux serveurs… ». Raison : un module sans appel depuis 15 minutes redémarre à froid, et le premier
  lancement a montré un accueil « prêt » dont le niveau n'arrivait que 20 s plus tard.
- Hors ligne (le serveur n'a pas répondu), l'en-tête dit « Hors ligne : les parties ne rapportent rien », au lieu du
  niveau et des cookies ; avec un certificat (section 13), il montre le niveau et dit que l'XP comptera à la
  reconnexion.
- Le nombre entre parenthèses compte les quêtes en cours.
- Style : `FabriqueMenu`, à faire valider par Julien.
- Depuis le 12 décembre 2026, avec l'interface « La peau », la barre de navigation montre les deux monnaies, et le ventre
  de l'accueil le niveau et les quêtes du jour.

### Écran « Quêtes » (nouvel `Ecran.Quetes`)

```
┌──────────────────────── Quêtes ────────────────────────┐
│ Bienvenue dans la mare  (tant qu'il en reste)           │
│   Joue 5 parties                 3 / 5   +300           │
│   Attrape un cookie sacré        0 / 1   +300           │
│ Du jour                                                 │
│   Joue 2 parties en 2v2          1 / 2    +50  [Changer] │
│   Gagne une partie               0 / 1    +75  [Changer] │
│   Gagne 20 cookies              12 / 20   +50  [Changer] │
│   Nouvelle quête dans 9 h (3 au plus)                   │
│ De la semaine                                           │
│   Attrape 5 cookies sacrés       2 / 5   +300  (4 j)    │
└─────────────────────────────────────────────────────────┘
```

« Changer » n'est actif que si le changement du jour n'a pas encore servi. Après usage, les trois boutons
s'éteignent jusqu'au lendemain.

### « Choisis ta grenouille » : des cadenas

```
 [ Froggy ✔ ]   [ Ouaouaron 🔒  2 000 cookies · Débloquer ]   [ Rainette 🔒 … ]   [ Dendrobate 🔒 … ]
```

- Une espèce verrouillée se regarde (fiche, rôle, don), mais ne se choisit pas.
- « Débloquer » demande une confirmation, puis appelle le serveur.
- Le cadenas est une **forme** en plus d'une couleur (skill `accessibilite`).
- Les bots gardent toutes les espèces.

### Écran de fin : ce que la partie a rapporté

```
┌──────────────────────── Fin de partie ─────────────────────┐
│  Tu finis 1ᵉʳ avec 8 cookies !                              │
│  +100 XP  [██████████░░░░]   Niveau 4 → 5 !                 │
│  (cookie) +8 gagnés  +5 partie  +10 victoire  +50 1ʳᵉ du jour │
│  Quêtes :  Joue 3 parties          2 / 3                    │
│            Gagne 20 cookies        ✔  (cookie) +50          │
│  [ REJOUER ]        [ Retour au menu ]                      │
└─────────────────────────────────────────────────────────────┘
```

- Le panneau s'ajoute à l'écran de fin actuel (`VueHud.MontrerFin`), sans le remplacer. « Rejouer » reste mis en
  avant (`RETENTION.md` : écran « encore une »).
- Tant que le serveur n'a pas répondu, une ligne dit « Calcul des gains… ».
- Si le serveur ne répond pas, ou si le jeu est hors ligne, le panneau dit « Hors ligne : cette partie ne rapporte
  rien ».
- Ce qui se montre est **la réponse du serveur**, jamais un calcul fait de son côté par le jeu.
- **La barre d'XP monte sous les yeux du joueur** (demandé par Florent le 10 décembre ; durées proposées) : au-dessus
  des gains, « Niveau 4 », la barre, « 650 / 700 XP ». Elle part de l'XP d'avant la partie (le serveur l'envoie :
  `GainsPartie.XpDansNiveauAvant`, avec les paliers `XpParNiveau`). Elle attend 0,4 s, puis monte vite et ralentit,
  en 0,9 s, plus 0,5 s par niveau passé, et jamais plus de 3 s (`MonteeXp`). À chaque niveau, elle se vide et
  repart, et le niveau grossit puis reste en or. Sa place est gardée pendant le calcul : « Rejouer » ne bouge pas.
- **Le son de la montée** : `VueHud.Xp` prévient quand la barre part, à chaque niveau et quand elle s'arrête (ou
  quand l'écran se ferme avant). `MusiqueJeu` joue alors `monteeXp` en boucle et `niveauGagne` à chaque niveau, deux
  clips de `ReglagesMusique` **vides pour l'instant** (muets) : ils sont à fabriquer (proposition à valider, payante).

## 6. Les règles

### XP et niveaux

- Chaque partie **finie** rapporte de l'XP (décidé). Une partie quittée avant la fin ne rapporte rien (proposé).
- **Proposé :** 50 XP pour une partie finie, plus un bonus de place : 1ᵉʳ +50, 2ᵉ +25, 3ᵉ +10, 4ᵉ 0.
  - En 2v2, l'équipe gagnante prend le bonus du 1ᵉʳ, l'autre rien.
  - En 1v1, le gagnant prend le bonus du 1ᵉʳ.
  - En moyenne, à 4 joueurs : 71 XP par partie.
- La première victoire du jour rapporte en plus 100 XP (proposé).
- **Le tableau des paliers** se règle à distance (décidé, section 7) : c'est l'XP pour passer **de** chaque niveau
  **au** suivant. Proposé, pour atteindre le niveau 10 en une centaine de parties (`RETENTION.md`) :

  | Pour passer au niveau | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 |
  |---|---|---|---|---|---|---|---|---|---|
  | XP | 300 | 450 | 600 | 700 | 800 | 900 | 1 000 | 1 100 | 1 150 |

  Le total jusqu'au niveau 10 fait 7 000 XP, soit environ 98 parties à 4 joueurs. Au-delà de la dernière case, le
  dernier palier se répète. Il n'y a pas de niveau maximal (proposé).
- **Un niveau atteint ne se perd jamais** (proposé). Le profil garde le niveau et l'XP *dans* ce niveau, pas un total.
  Si on change un palier, cela ne joue que sur les niveaux à venir. Si le nouveau palier est plus bas que l'XP déjà
  acquise dans le niveau, le joueur monte à sa prochaine partie.
- **Un niveau gagné ne rapporte pas de cookies** (décidé).
- Le niveau 10 ouvrira le classé (décidé). Le classé n'existe pas encore : on expose seulement le niveau.

### Cookies (la monnaie)

- **Les cookies qu'on a à la fin de la partie, un pour un (décidé).**
  - C'est le score de fin du joueur, celui que montre le HUD, cookie sacré compris.
  - En 2v2, c'est le score du joueur, pas celui de l'équipe : chacun gagne ce qu'il a ramené.
  - Florent sait que c'est plus difficile à équilibrer, mais ça donne un vrai intérêt à jouer sérieusement.
- **En plus (proposé) :** 5 cookies par partie finie, 10 en cas de victoire, et 50 pour la première victoire du jour.
  Le gagnant d'une partie à 4 repart avec environ 23 cookies (7,8 gagnés en moyenne au simulateur, plus 5 et 10).
  Un joueur fini à zéro en a 5. L'écart pousse à bien jouer, sans laisser personne les mains vides.
- **À mesurer au simulateur avant de régler :** combien de cookies un joueur moyen garde à la fin. Il faut ajouter
  cette colonne à `Tools/equilibrage`. On sait seulement que le gagnant en a 7,8 et que 6 % des joueurs finissent à
  zéro (`EQUILIBRAGE.md`). Je suppose environ 4,5 en moyenne, une hypothèse à vérifier.
- Les parties contre des bots rapportent comme les autres (décidé, le 10 décembre), multipliées par un réglage
  `gains_contre_bots` (1 au départ).
- Les cookies **ne servent qu'à débloquer des espèces** (décidé, `RETENTION.md`).

### Espèces à débloquer

- Tout le monde a **Froggy** (décidé). Les autres se débloquent avec des cookies (décidé).
- **Prix fixe : 2 000 cookies par espèce** (décidé). Le joueur choisit librement par laquelle commencer.
- **Rythme (décidé le 10 décembre : le cadeau de bienvenue).** Il remplace celui de `RETENTION.md` (1 h, puis +3 h,
  puis +5 h), qui ne tient plus avec un prix fixe.
  - **La 1ʳᵉ espèce dès la première soirée, vers 1 h de jeu**, grâce aux quêtes de bienvenue (section suivante), qui
    rapportent environ 1 500 cookies.
  - **Les suivantes demandent environ 5 h de jeu chacune**, avec les gains ci-dessus.

  Repère de calcul : une heure, c'est environ 20 parties. Une partie rapporte en moyenne environ 12 cookies (4,5
  gagnés, 5 pour la partie finie, et 10 une fois sur quatre). Une heure rapporte donc environ 240 cookies, plus la
  première victoire du jour (50) et les quêtes du jour (150 à 200). Une heure de jeu par jour fait environ 450
  cookies, plus la quête de la semaine, soit 4 à 5 h de jeu par espèce. Ce rythme se recalcule quand la moyenne
  mesurée sera connue.

### Quêtes

- **De bienvenue (décidé : le cadeau de bienvenue).**
  - Elles sont données **une seule fois**, à la création du profil.
  - Elles ne prennent pas de place parmi les 3 quêtes du jour, ne se changent pas et n'expirent pas.
  - Elles font découvrir le jeu tout en offrant la première espèce. Proposé : 5 quêtes de 300 cookies.
    - joue ta première partie ;
    - joue 5 parties ;
    - gagne une partie ;
    - attrape un cookie sacré ;
    - joue une partie en 2v2.
  - Un profil créé avant leur arrivée (bêta) les reçoit aussi une fois (proposé). Le profil note qu'elles ont été
    données.
- **Du jour (décidé : comme le Hearthstone d'origine, pour l'instant) :**
  - un nouveau profil reçoit 3 quêtes ;
  - ensuite, **une** quête s'ajoute à chaque nouveau jour, tant qu'on en a moins de 3 ;
  - on ne perd rien en sautant un ou deux jours.

  Florent pourra changer de modèle plus tard. Les deux nombres se règlent donc à distance : `quetes_par_jour` (1) et
  `quetes_jour_max` (3). Passer à 3 nouvelles quêtes par jour ne demande aucune nouvelle version.
- **Un changement par jour (décidé) :** il remplace une quête du jour par une autre, tirée parmi celles qu'on n'a pas.
- **Une quête de la semaine (décidé).** Proposé : elle est remplacée chaque lundi, finie ou non.
- **Le jour et la semaine se comptent à l'heure du serveur**, jamais à celle de la machine. Proposé : la journée change
  à `heure_remise_utc` (4 h UTC, soit 5 h à Paris en hiver), pour qu'une soirée ne soit pas coupée en deux. La semaine
  change le lundi à la même heure.
- **Une quête est un « genre » plus des paramètres**, définis dans les réglages à distance. On peut donc ajouter une
  quête sans nouvelle version, tant que son genre existe dans le code. Genres de départ :

  | Genre | Compte | Filtres possibles |
  |---|---|---|
  | `parties` | les parties finies | mode, espèce |
  | `victoires` | les parties gagnées (en 2v2 : l'équipe) | mode, espèce |
  | `podiums` | les parties finies 1ᵉʳ ou 2ᵉ (en 2v2 : l'équipe gagnante) | mode |
  | `cookies` | les cookies gagnés : le score de fin de chaque partie, additionné | mode |
  | `sacres` | les cookies sacrés attrapés par le joueur | |

  Il n'y a pas de genre « torgnoles » : une quête de coups pousserait à jouer contre la victoire (décidé).
- **Une quête liée à une espèce ne se tire que parmi les espèces que le joueur possède** (proposé).
- **Réserve de départ (proposé, récompenses en cookies) :**
  - Du jour :
    - joue 3 parties (50) ;
    - gagne une partie (75) ;
    - finis 3 fois dans les deux premiers (60) ;
    - gagne 20 cookies (50) ;
    - attrape un cookie sacré (60) ;
    - joue 2 parties en 2v2 (50) ;
    - gagne une partie en 2v2 (75) ;
    - joue 2 parties en *espèce possédée* (50) ;
    - gagne une partie en *espèce possédée* (75).
  - De la semaine :
    - gagne 7 parties (300) ;
    - attrape 5 cookies sacrés (300) ;
    - joue 15 parties (300).
- Une partie peut faire avancer plusieurs quêtes. Une quête finie rapporte sa récompense tout de suite (montrée sur
  l'écran de fin) et libère sa place.

### Ce que le serveur refuse (anti-triche de base, proposé)

Le serveur ne voit pas la partie : il croit le résumé qu'on lui envoie, mais il le borne.

- **Une partie s'ouvre au serveur quand elle commence.** À l'événement `PartieCommencee`, le jeu demande un numéro de
  partie. Le résumé de fin doit porter ce numéro.
- Un numéro ne sert qu'une fois. Il est refusé s'il date de plus de 10 min, ou de moins de `duree_min_partie_s`
  (90 s).
- Le résumé doit être plausible :
  - de 2 à 4 joueurs ;
  - une place comprise entre 1 et le nombre de joueurs ;
  - un score de fin d'au plus `cookies_max_par_partie` cookies (40). Cette borne compte davantage maintenant que le
    score devient de la monnaie ;
  - pas plus de `sacres_max_par_partie` cookies sacrés (6) ;
  - une espèce jouée que le joueur possède (sinon, la partie compte comme jouée en Froggy).
- **Ex aequo :** les joueurs à égalité prennent la meilleure des places en jeu (proposé).
- **Limite assumée :** le nombre de bots est déclaré par le jeu. Un tricheur peut donc échapper au multiplicateur
  `gains_contre_bots`. C'est sans effet tant que ce multiplicateur vaut 1, et le serveur de partie (projet 3) le
  fermera pour les parties en ligne.
- Un résumé refusé ne rapporte rien. Le serveur note le refus dans son journal et répond au jeu « partie non
  comptée ».
- Si le jeu est hors ligne au début de la partie, la partie ne rapporte rien (décidé : pas de file d'attente qu'on
  pourrait trafiquer). **Changé le 10 décembre** par Florent : l'XP des parties solo jouées hors ligne se récupère à
  la reconnexion, avec des tickets qui bornent la triche (section 13).

**Avec notre propre serveur de partie (projet 3, voulu par Florent pour limiter la triche) :**

- C'est le serveur de partie qui enverra les résultats de **tous** les joueurs, avec ses propres identifiants de
  serveur. Pour une partie en ligne, le résumé envoyé par un joueur ne sera plus accepté.
- Les parties contre des bots, jouées seul sur sa machine, resteront déclarées par le jeu, avec les bornes ci-dessus.
- Pour que ce changement ne touche que l'entrée du module, le calcul des gains prend un résumé, **d'où qu'il vienne**.
  Seul change le contrôle de celui qui l'envoie.
- À vérifier : comment un serveur appelle un module Cloud Code (compte de service, appel de serveur à serveur).

## 6 bis. La boutique de skins (12 décembre 2026)

Demandée par Florent le 12 décembre 2026 (« ajoute une boutique de skin in-game »). Les choix ci-dessous sont
**proposés**.

- **Un skin ne change que l'apparence**, et la boutique l'écrit. Chaque skin appartient à une espèce ; on n'achète pas
  celui d'une espèce pas encore débloquée.
- **Il se paie en froggycoins, jamais en cookies** : les cookies ne servent qu'aux espèces (décidé, section 6).
- **Huit skins au départ, deux par espèce** : Sakura et Indigo (Froggy), Braise et Céladon (Ouaouaron), Érable et Givre
  (Rainette du Japon), Corail et Orchidée (Dendrobate). 400 froggycoins, ou 600 pour Braise, Corail et Orchidée. Ces prix
  ne reposent sur aucune mesure.
- **Fermée aux vrais joueurs** tant que l'argent réel n'est pas branché : en `production`, le serveur n'envoie aucun prix
  et refuse l'achat, et l'onglet est caché. Aucune partie ne donne de froggycoins ; en `development`, le menu de debug
  en ajoute 1 000.
- **Un achat se confirme**, prix et solde sous les yeux. Pas de compte à rebours, pas de boîte au hasard.
- **Le serveur refuse, sans rien prendre** : un skin inconnu ou déjà acheté, une espèce pas débloquée, un solde trop
  court.
- **Porter un skin** est gratuit et gardé sur la machine (`tenue*.json`). Hors ligne, le certificat (section 13) ne porte
  pas les skins : la grenouille reprend son habit d'origine jusqu'à la reconnexion.
- **En ligne**, le salon envoie le numéro du skin (un octet, son rang dans `ReglesSkins.Catalogue`). L'hôte ne vérifie pas
  que le joueur le possède : un tricheur peut se montrer avec un skin qu'il n'a pas acheté. À reprendre avant la vente.

Avant de vendre des froggycoins : le droit applicable aux mineurs et l'affichage du prix en euros
(`Docs/Recherches/menus-boutique-profil-2026-12-12.md`).

## 7. Les réglages à distance (« variables d'environnement »)

**Décidé :** les paliers d'XP, et tous les chiffres de la section 6 (proposé), se changent **sans nouvelle version du
jeu**, dans **Remote Config** de Unity. Unity range ces réglages par **environnement** :

| Environnement | Pour qui | Qui s'y connecte |
|---|---|---|
| `development` | l'équipe, les essais, les tests | l'éditeur et les builds de développement |
| `production` | les vrais joueurs | les builds de sortie |

Le jeu choisit son environnement au démarrage (`InitializationOptions.SetEnvironmentName`, à vérifier). Un test vérifie
qu'un build de sortie vise `production` et que l'éditeur ne la vise jamais.

**Clés proposées :**

| Clé | Valeur de départ |
|---|---|
| `xp_par_niveau` | `[300, 450, 600, 700, 800, 900, 1000, 1100, 1150]` |
| `xp_partie_finie` | 50 |
| `xp_bonus_place` | `[50, 25, 10, 0]` |
| `xp_premiere_victoire` | 100 |
| `cookies_par_cookie_gagne` | 1 (un pour un, décidé) |
| `cookies_partie_finie` / `cookies_victoire` / `cookies_premiere_victoire` | 5 / 10 / 50 |
| `prix_espece` | 2000 (le même pour toutes, décidé) |
| `gains_contre_bots` | 1.0 |
| `quetes_par_jour` / `quetes_jour_max` | 1 / 3 (comme Hearthstone, décidé) |
| `quetes_bienvenue` / `quetes_jour` / `quetes_semaine` | les quêtes de la section 6, en JSON |
| `skins` | les huit skins et leur prix en froggycoins, en JSON (section 6 bis) |
| `heure_remise_utc` | 4 |
| `duree_min_partie_s` / `cookies_max_par_partie` / `sacres_max_par_partie` | 90 / 40 / 6 |

**D'où viennent les valeurs :**

- Le **dépôt garde les valeurs de départ** dans un fichier de Remote Config (`.rc`), sous `Assets/Froggy/Services/`.
  C'est la seule source : le jeu s'en sert hors ligne et dans les tests, et la fenêtre *Deployment* l'envoie chez
  Unity.
- **Piège :** une valeur changée dans le tableau de bord de Unity est écrasée au prochain déploiement du fichier. On
  recopie donc tout changement fait dans le tableau de bord dans le `.rc` du dépôt, ou on ne change que le `.rc`
  (à écrire dans le guide, section 10).
- **Le serveur lit Remote Config à chaque appel**, donc un changement compte tout de suite pour les gains. Le jeu, lui,
  ne lit ces valeurs que pour l'affichage (prix, paliers) : il les relit au lancement et à chaque retour au menu.

## 8. Comment c'est construit

### Le profil, chez Unity (Cloud Save)

Un objet JSON par joueur, sous la clé `profil`. Le joueur **le lit mais ne l'écrit pas** : la classe d'accès
« Protected » de Cloud Save (lecture par le joueur, écriture par le serveur) fait exactement cela. À vérifier : la
version du paquet doit permettre de lire des données « Protected » ; sinon, on passe par une règle d'Access Control
qui interdit au joueur d'écrire.

```json
{
  "version": 1,
  "niveau": 4, "xpDansNiveau": 320,
  "monnaie": { "cookies": 545, "froggycoins": 0 },
  "especes": ["Froggy", "Ouaouaron"],
  "skins": ["Froggy_Sakura"],
  "quetes": {
    "bienvenueDonnee": true,
    "bienvenue": [ { "id": "bienvenue_sacre", "progres": 0 } ],
    "jour": [ { "id": "jour_parties_2v2", "progres": 1 } ],
    "semaine": { "id": "semaine_sacres", "progres": 2 },
    "dernierJour": "2026-12-10", "derniereSemaine": "2026-12-07", "changementDuJour": "2026-12-10"
  },
  "premiereVictoire": "2026-12-09",
  "parties": 37, "victoires": 9,
  "compteurs": { "cookies": 612, "sacres": 5, "especes": { "Froggy": 12, "Ouaouaron": 19 } }
}
```

- `version` permet de faire évoluer le format sans rien perdre. Un profil d'une version plus ancienne se convertit à
  la lecture, et un test le vérifie (décidé : retrouver sa progression, même des années après).
- `compteurs` nourrit l'écran « Profil ». Il est compté depuis le 12 décembre 2026 : un profil plus ancien part de zéro,
  alors que `parties` et `victoires` gardent leur total.
- `monnaie` porte les froggycoins depuis le 12 décembre 2026. À vérifier avant de les vendre : une monnaie achetée en argent
  réel aura peut-être sa place ailleurs, par exemple chez Steam, Epic ou dans Economy.
- La partie en cours (numéro, heure de début) va dans les données **Private** du joueur, que seul le serveur voit.

### Le module Cloud Code (C#)

Un projet .NET hors d'`Assets` (`Tools/services/ModuleProgression/`), pour que Unity ne compile pas ses fichiers. Comme
le simulateur, il **inclut les fichiers de règles du jeu** au lieu de les recopier. Ses points d'entrée :

| Point d'entrée | Rôle |
|---|---|
| `Profil()` | Crée le profil s'il n'existe pas, ajoute les quêtes dues (jour et semaine), puis le rend. Appelé au lancement et au retour au menu. |
| `CommencerPartie()` | Ouvre une partie et rend son numéro. |
| `FinirPartie(resume)` | Vérifie le résumé, calcule les gains, avance les quêtes, écrit le profil, puis rend le détail des gains pour l'écran de fin. |
| `ChangerQuete(index)` | Utilise le changement du jour. |
| `DebloquerEspece(espece)` | Vérifie le prix et les cookies, puis débloque l'espèce. |
| `AcheterSkin(skin)` | Vérifie le prix, l'espèce et les froggycoins, puis ajoute le skin. Refuse tout en `production` (section 6 bis). |

Le **résumé de partie**, envoyé par le jeu, contient :

- le numéro de partie ;
- le mode ;
- le nombre de joueurs et le nombre de bots ;
- l'espèce jouée ;
- la place (en 2v2 : victoire ou défaite de l'équipe) ;
- le score de fin de ce joueur, cookie sacré compris ;
- les cookies sacrés qu'il a attrapés.

À vérifier : la version de .NET acceptée aujourd'hui par Cloud Code (7, 8 et 9 en septembre 2024), l'API du module pour
lire Remote Config et écrire Cloud Save (`IGameApiClient`), et la référence de module (`.ccmr`) pour le déployer depuis
l'éditeur.

### Les règles en C# pur (`Assets/Froggy/Scripts/Progression/`)

Sans `UnityEngine`, testées dans Unity (EditMode) et compilées dans le module :

- `ValeursProgression` : les chiffres de la section 7, lus depuis le JSON de Remote Config ;
- `ReglesNiveaux` : les gains d'XP, le passage de niveau et la barre ;
- `ReglesGains` : ce que rapporte un résumé de partie (XP, cookies, première victoire, multiplicateur contre les bots) ;
- `ReglesQuetes` : le tirage, l'avancement, le changement du jour, les quêtes dues selon le jour et la semaine ;
- `ReglesBoutique` : le prix d'une espèce et le droit de la débloquer ;
- `ControleResume` : les bornes de la section 6 ;
- `Profil`, `ResumePartie` et `GainsPartie` : les données, avec la conversion entre versions du profil.

### Côté jeu (`Assets/Froggy/Scripts/Progression/` et `Interface/`)

- **Une seule connexion aux services pour tout le jeu.** `RelaisSalon.Connecter` et la progression passent par le même
  point d'entrée, qui choisit l'environnement et le profil de fenêtre (Multiplayer Play Mode : chaque fenêtre de joueur
  est un joueur différent, comme aujourd'hui).
- `ProfilJoueur.Actuel` garde le dernier profil reçu du serveur, en lecture seule, avec un événement `Change`.
- `SuiviPartie` écoute `EvenementsPartie` pendant une partie et construit le résumé du joueur de cette machine. C'est
  celui dont le `PlayerInput` est allumé (`AGENTS.md`, Bots). Il demande le numéro de partie à `PartieCommencee` et
  envoie le résumé à `PartieFinie`. « Rejouer » ouvre une nouvelle partie.
- **Le score de fin se lit là où le HUD le lit** (`HudPartie`, `EtatHud.Joueurs`), en solo comme en ligne, puisque
  `PartieReseau` envoie déjà les scores à tous.
- **À vérifier en ligne :** chez un joueur qui n'est pas l'hôte (« Miroir »), on ne sait pas si l'événement
  `CookieSacre` arrive pour sa Froggy. S'il n'arrive pas, on compte à partir de ce que `CookieSacreReseau` envoie.
- **Écrans :**
  - l'en-tête de l'accueil (`MenuPrincipal`) ;
  - `EcranQuetes` (nouvel `Ecran.Quetes`) ;
  - les cadenas dans `EcranEspeces` ;
  - le panneau des gains dans `VueHud` ;
  - les textes dans une classe de contenu en C# pur, comme `ContenuSalle`.
- **Espèces en salon :** on ne peut choisir qu'une espèce possédée. Le contrôle est fait par le jeu, l'hôte ne vérifie
  pas (risque accepté jusqu'au classé).
- **L'ancienne version reste commutable** (garde-fou n° 7) :
  - menu **Froggy ▸ Progression ▸ Espèces libres** : toutes les espèces sans cadenas, comme avant. Ce réglage vaut
    pour l'éditeur, il est allumé par défaut dans l'éditeur et éteint dans un build ;
  - la même bascule dans le menu de debug, pour la session ;
  - ni l'un ni l'autre n'écrit dans le profil.

### Outils d'essai, seulement dans `development` (proposé)

Pour essayer le déblocage d'une espèce sans jouer 5 h, le module expose `OutilsDev` : ajouter des cookies, remettre
le profil à zéro, faire comme si un nouveau jour ou une nouvelle semaine commençait.

- Ces outils **refusent de s'exécuter dans l'environnement `production`**, et un test du module le vérifie.
- Côté jeu, ils sont dans la section « Progression » du menu de debug.

### Règles d'accès (Access Control)

Un fichier `.ac` dans le dépôt interdit au joueur d'écrire dans Cloud Save, sauf si la classe « Protected » suffit
(section 8). Seul le module écrit.

## 9. Vérifications

- **Tests EditMode, sans réseau :**
  - XP, niveaux et paliers modifiés (aucun niveau perdu) ;
  - gains d'un résumé (places, 2v2, 1v1, contre des bots, première victoire) ;
  - quêtes : accumulation jusqu'à 3 (et un autre modèle par les réglages), changement du jour, semaine, filtres
    d'espèce limités aux espèces possédées ;
  - prix fixe, cookies insuffisants, espèce déjà possédée ;
  - bornes du résumé ;
  - conversion d'un profil de version 1 ;
  - le fichier `.rc` du dépôt se lit et donne les valeurs attendues.
- **Test de rythme :** avec les valeurs du dépôt et un joueur moyen (20 parties par heure, une victoire sur quatre,
  quêtes faites, une heure de jeu par jour) :
  - le niveau 10 tombe entre 90 et 110 parties ;
  - la 1ʳᵉ espèce, entre 45 et 75 min de jeu ;
  - chacune des suivantes, entre 4 et 6 h de jeu.
- **Garde-fou n° 4 :**
  - aucun test n'appelle Unity ;
  - les essais en ligne se font dans l'environnement `development` ;
  - un test vérifie qu'un build de sortie vise `production` et que l'éditeur ne la vise jamais.
- **Le module se teste avec `dotnet test`** hors de Unity, avec un faux client des services.
- **Vu par un humain :**
  - en jeu, une partie solo jusqu'à l'écran de fin, puis l'en-tête et les quêtes ;
  - débloquer une espèce ;
  - fermer le jeu, le rouvrir et retrouver sa progression ;
  - deux fenêtres (skill `test-multijoueur-local`) pour vérifier que chaque joueur reçoit ses propres gains.

## 10. Ce qui reste à celui qui construit

- **Ce qu'un humain fait chez Unity, avant le premier essai en ligne** (quelqu'un qui a accès au projet Unity Cloud) :
  - créer l'environnement `development` ;
  - activer Cloud Save, Cloud Code et Remote Config ;
  - déployer depuis la fenêtre *Deployment*.

  Tout le reste (règles, tests, écrans) avance sans attendre.
- Les versions des paquets Cloud Save, Cloud Code, Remote Config et Services Tooling compatibles avec Unity 6000.6.7f1
  et `core` 1.18, à lire dans la documentation de la version installée avant d'écrire leur code (`AGENTS.md`).
- **À vérifier avant la bêta :**
  - que Unity garde un compte et ses données sans limite de durée, même sans connexion. Florent le dit ; je ne l'ai
    pas trouvé écrit dans la documentation. C'est l'exigence qui compte : le joueur retrouve sa progression, même
    des années après ;
  - le coût au-delà de l'offre gratuite pour Cloud Code et Cloud Save.
- L'ordre des étapes et le découpage en commits.
- Un mode d'emploi `Docs/Services/PROGRESSION.md` : déployer, changer un chiffre, ajouter une quête, et le piège du
  `.rc` (section 7).
- Le détail visuel des écrans, dans le style de Julien (`FabriqueMenu`), à faire valider.

## 11. La suite : le compte Froggy (projet 2, à concevoir)

Décidé par Florent le 10 décembre 2026 :

- un **compte Froggy** propre au jeu, avec pseudo, mot de passe et **mot de passe oublié (obligatoire)** ;
- une **page web pour gérer son compte**, comme chez Blizzard ;
- un même compte sur Steam et sur Epic ;
- le site est hébergé **en Docker sur le NAS de l'équipe** ;
- Unity reconnaît ce compte par OpenID Connect.

Unity ne propose pas de « mot de passe oublié » pour la connexion par pseudo et mot de passe : vérifié dans le paquet
3.8.0, qui ne permet que de changer le mot de passe en donnant l'ancien. D'où un service d'identité à nous.

**Ce que ce projet-ci prépare :** la progression s'attache à l'identifiant de joueur Unity, qui existe dès la connexion
anonyme. Quand le joueur crée son compte Froggy, on **relie** ce compte au joueur déjà connecté (et non une nouvelle
connexion). L'identifiant ne change pas, et la progression suit.

Proposé, pour le projet 2 : sur Steam, la connexion reste automatique, et le compte Froggy n'est demandé que pour
jouer sur une autre boutique ou gérer son compte. Exemple qui a coûté cher : en mai 2024, Sony a imposé un compte PSN
aux joueurs Steam de Helldivers 2.

## 12. Plus tard : notre propre serveur de partie (projet 3, à concevoir)

**Le souhait de Florent (10 décembre 2026) :** ne plus faire tourner la partie chez un des joueurs (l'hôte), mais sur
un serveur à nous, pour limiter la triche.

Ce que ce projet-ci en tient compte :

- une fois ce serveur en place, c'est lui qui déclare les résultats des parties en ligne (section 6) ;
- **proposé :** le profil reste chez Unity (Cloud Save), même quand les parties tourneront chez nous. Unity garde les
  données et les sauvegarde ; un NAS demanderait des sauvegardes hors site pour tenir la promesse « jamais perdu » ;
- **proposé :** si le site du compte est en panne, un joueur Steam se connecte quand même, puisque sa connexion Steam
  va directement chez Unity.

## 13. Décidé (10 décembre) : jouer hors ligne sans rien perdre

**La demande de Florent :** hors ligne, garder les espèces achetées, et à la reconnexion, que le serveur récupère l'XP
des parties jouées hors ligne et mette le niveau à jour, « de façon sécurisée ». **Validé par Florent le 10 décembre
(option B ci-dessous), codé le même jour.** Il envisage de retirer plus tard tout le mode hors ligne.

**Ce qui ne se perd déjà pas :** les achats et l'XP sont chez Unity (Cloud Save), pas sur la machine. Effacer le jeu,
changer d'ordinateur : tout revient à la connexion. Le fichier local proposé ici ne sert qu'**hors ligne**.

**Le principe :** le fichier local ne doit pas pouvoir être modifié par le joueur. Le chiffrer avec une clé cachée dans
le jeu ne protège rien : la clé est dans le programme, on peut l'en sortir, et alors tout se fabrique (même chose
pour une signature HMAC). Il faut une **signature à deux clés** : le serveur signe avec une clé privée que lui seul
connaît, et le jeu vérifie avec la clé publique, qui ne permet pas de signer.

### Les espèces hors ligne : un certificat signé par le serveur

- À chaque réponse qui touche au profil (lecture, déblocage, fin de partie), le module renvoie aussi un
  **certificat** : identifiant du joueur, espèces, niveau, XP, paliers, heure du serveur, signés en RSA-2048 (SHA-256).
- La clé privée est rangée dans le **Secret Manager** de Unity (jamais dans le dépôt), que le module lit
  (secret `PROGRESSION_CLE_PRIVEE`, lu par `IGameApiClient.SecretManager` de `Unity.Services.CloudCode.Apis`
  0.0.29). La clé publique est écrite dans le jeu (`ClesProgression.cs`). Les deux se tirent par
  `Tools/services/ClesProgression` ; ranger la clé : `Docs/Services/GUIDE-UNITY-CLOUD.md`, étape 5 bis.
- Le jeu enregistre le certificat dans `persistentDataPath` (les tests : un fichier de test, garde-fou 4).
- Hors ligne au lancement, le jeu relit le certificat et le vérifie : signature juste **et** même identifiant de joueur
  que celui que Unity Authentication garde en cache. Si tout va bien, « Choisis ta grenouille » ouvre ses espèces, et
  l'en-tête montre son niveau, marqué « hors ligne ». Fichier modifié, copié d'un autre joueur ou absent : seulement
  Froggy, comme aujourd'hui.
- **Limite :** un jeu modifié (programme recompilé) peut sauter la vérification. Il ne trompe alors que lui-même, hors
  ligne : le serveur garde la vérité.
- **Bonus possible :** en ligne, l'hôte ne vérifie pas aujourd'hui l'espèce choisie par un joueur, qui peut donc en
  prendre une qu'il n'a pas débloquée. Avec le certificat, l'hôte (et plus tard notre serveur de partie) pourrait la
  vérifier sans appeler Unity.

### L'XP hors ligne : des tickets à usage unique

Une partie hors ligne contre des bots ne peut être contrôlée par personne : le résumé qu'en garde le jeu peut être
réécrit. On ne peut donc pas empêcher la triche, seulement la **plafonner** :

1. En ligne, le serveur donne au joueur **10 tickets** (proposé, réglable : `tickets_hors_ligne`), des numéros tirés au
   hasard, notés dans les données Private du joueur avec leur heure d'émission. Le joueur ne peut pas en fabriquer.
2. Chaque partie hors ligne finie consomme un ticket. Le jeu note dans un journal local le ticket et le résumé de la
   partie (pas de ticket restant : la partie ne rapporte rien, comme aujourd'hui).
3. À la reconnexion, le jeu envoie le journal. Le serveur n'accepte que les tickets qu'il a émis et qui n'ont pas
   servi. Il vérifie aussi que le temps passé depuis leur émission permet ces parties (au moins 90 s par partie,
   `duree_min_partie_s`, sur **son** horloge, que le joueur ne peut pas avancer). Puis il ajoute l'XP, met le niveau à
   jour et redonne des tickets jusqu'à 10.
4. L'écran de fin hors ligne dit « Hors ligne : ton XP sera comptée à la reconnexion ». À la reconnexion, l'accueil
   dit combien d'XP a été récupérée (« +160 XP récupérées (2 parties hors ligne) »).

**Choisi : B, l'XP du résumé** (partie finie et place), avec les mêmes bornes qu'en ligne, comme une partie contre des
bots (le serveur le décide, quoi que dise le résumé). **Sans la première victoire du jour** : elle donne aussi 50
cookies, on la garde pour une partie en ligne. Une partie hors ligne rapporte donc au plus 100 XP : la triche est
plafonnée à 10 × 100 = 1 000 XP par connexion, et à 100 XP par 90 s de temps réel. (L'option A, écartée, donnait une
XP fixe de 50 par partie.)

**Ni cookies ni quêtes** hors ligne : les cookies achètent les espèces, c'est l'économie du jeu. L'XP, elle, ne
rapporte pas de cookies (section 6), ce qui rend un petit plafond acceptable. Mais le niveau 10 ouvrira le classé : un
tricheur y arriverait plus vite (7 000 XP en tout). Si le classé doit rester à l'abri, il pourra compter les parties
en ligne plutôt que le niveau.

**Limites connues** (acceptées) :

- Seule une partie **solo hors ligne dès son début** est notée. Une partie commencée en ligne dont la fin n'arrive
  pas au serveur n'est pas notée : elle pourrait avoir été comptée sans que la réponse revienne.
- Le contrôle du temps vaut **par envoi** : des envois rapprochés peuvent compter un peu plus de parties que le temps
  écoulé ne le permet (au plus le double).
- Un ticket d'une partie refusée n'est pas consommé ; le jeu, lui, oublie la partie envoyée.

### Ce qui reste à vérifier

- **Hypothèse :** la vérification RSA (`System.Security.Cryptography.RSA`, `ImportParameters`, `VerifyData`) marche
  dans un build IL2CPP, sur macOS et Windows. Pas de module IL2CPP sur le Mac de Florent : le menu de debug montre
  l'état du certificat (« certificat valide… » ou « refusé ») pour que le premier build de l'équipe le prouve.
- **Hypothèse :** Unity Authentication rend l'identifiant du joueur en cache sans réseau
  (`ServicesFroggy.JoueurEnCache`). Sinon, le certificat se vérifie sans comparer le joueur.
- Effacer le jeu efface le journal : les parties hors ligne pas encore envoyées sont perdues, le reste est chez Unity.
