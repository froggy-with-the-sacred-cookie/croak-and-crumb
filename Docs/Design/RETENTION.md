# Ce qui fait revenir les joueurs : espèces, gobelins, progression, matchmaking

Design discuté par Florent et Claude le 9 décembre 2026. **Rien n'est encore codé.** Chaque point porte son statut :

- **Décidé** : tranché par Florent ;
- **Proposé** : idée de Claude, à valider par l'équipe ;
- **À vérifier** : hypothèse technique pas encore confirmée.

Ce document **change des règles écrites dans Notion** (voir la section 8). La page Notion « V1 » reste la référence
tant qu'elle n'a pas été mise à jour.

## 1. Pourquoi

Le but est que les joueurs aient envie d'en refaire une, ce soir et demain. Le simulateur d'équilibrage (8 décembre,
`Docs/Equilibrage/EQUILIBRAGE.md`) montre que ce n'est pas encore le cas :

- le cookie sacré décide 98 % des parties ;
- le joueur qui mène à 2:00 ne gagne qu'une partie sur quatre, autant qu'au hasard ;
- les objets ne changent aucun chiffre.

Les deux premières minutes ne comptent donc pas. La rétention se joue d'abord **dans la partie**, et seulement ensuite
**autour** (quêtes, monnaie, classé).

## 2. Cadre (décidé)

| | |
|---|---|
| Bêta fermée | Janvier 2027, avec **tout le contenu de l'accès anticipé**, pour tout tester et corriger dans la foulée. **Le contenu prime sur la date** : la bêta peut glisser. |
| Accès anticipé | Fin février 2027 |
| Sortie | Juin 2027, sur Steam et Epic Games |
| Modèle | **Gratuit** (free-to-play), financé par la monnaie payante |
| Public | Les amateurs de jeux compétitifs, au style cartoon et d'équipe. **12 ans minimum.** |

## 3. La partie

**Durée (décidé) :** 2 min à 2 min 30, au lieu de 3 min. « Rejouer » relance une partie en moins de 15 s.

**Les gobelins (décidé) :**

- Chaque gobelin porte **un cookie sacré**.
- Celui qui l'attrape gagne tout de suite **2, 3 ou 4 cookies, tirés au hasard**.
- Les gobelins apparaissent plus souvent et sont plus difficiles à atteindre.
- Le cookie sacré **ne fait plus gagner d'office**.

**Les gobelins (proposé) :**

- Un gobelin toutes les 30 s environ, annoncé 3 s avant par un son et une icône, deux au plus en même temps. Une
  partie en voit 4 ou 5.
- Il fuit vers les nénuphars, les îlots et l'eau. On l'attrape en sautant de nénuphar en nénuphar, en nageant, ou avec
  la langue depuis le bord (environ 4 m).
- Au moment de la capture, le tirage s'affiche en grand (« +3 ! ») chez tous les joueurs.

**À mesurer au simulateur avant de coder :** la fréquence des gobelins, la distance de fuite et la durée de la
partie. Pour chaque réglage, on ajoute un levier dans `VarianteEquilibrage`, et on vise les cibles
d'`EQUILIBRAGE.md` (meneur à 2:00 gagnant dans 55 à 70 % des parties, de 4 à 7 changements de tête).

**Modes (décidé) :**

- **2v2.** *Proposé :* même arène, score d'équipe, pas de torgnole entre coéquipiers, **passe de cookie à la
  langue**, roue de croassements pour se parler sans micro (« ici ! », « au voleur ! », déjà dans Notion).
- **3 joueurs et 4 joueurs**, en chacun pour soi.
- **1v1 seulement en salon privé**, par code. Pas de file en matchmaking : l'arène de 76 × 56 m est faite pour quatre,
  et l'arène 1v1 est prévue pour la V2.

## 4. Les espèces de grenouilles

**Décidé :** on choisit un **personnage grenouille**, avec des capacités fixes, comme les classes de Hearthstone ou
les personnages de Mario Kart. Il n'y a pas de build libre : c'est moins risqué à équilibrer. Tout le monde commence
avec **Froggy**. Les autres espèces se débloquent avec les miettes ou s'achètent avec la monnaie payante, comme les
personnages de LoL ou de Valorant.

**Le casting de l'accès anticipé (validé ; les chiffres sont des points de départ à mesurer) :**

| Espèce | Rôle | Don (toujours actif) | Geste (une touche, environ 12 s de recharge) | Défaut | Se reconnaît à |
|---|---|---|---|---|---|
| **Froggy** | Polyvalente, de départ | Recharge du dash 20 % plus courte | Bond chargé : maintenir pour sauter plus haut et plus loin | Rien de marquant | Le vert de Froggy |
| **Ouaouaron** (grenouille-taureau) | Bagarreuse | Torgnole plus longue ; plus lourde, donc moins repoussée | Croassement de taureau : une petite onde qui repousse | Saute moins loin | Grosse, gorge jaune |
| **Rainette du Japon** | Discrète | Immobile 1,5 s, elle prend la couleur du décor | Fondu : quelques secondes de camouflage | Lâche un cookie de plus quand on la frappe | Fine, vert vif ou gris |
| **Dendrobate** | Défensive | Qui la frappe est empoisonné : ralenti pendant 1,5 s | Peau toxique : 3 s pendant lesquelles un contact fait lâcher un cookie | Petite et plus lente | Couleurs fluo |

- **Le triangle qui fait la méta :** le ouaouaron chasse la rainette du Japon, qui est fragile ; la rainette du Japon
  vole la dendrobate, qui est lente ; la dendrobate punit le ouaouaron, qui vit de ses coups.
- **Ce que toutes les espèces font :** courir, sauter, nager, le dash, la torgnole, la langue et les objets des boîtes.
- **Lisibilité :** chaque espèce a une silhouette et une couleur propres, la couleur toujours doublée d'une forme
  (skill `accessibilite`).
- **Ce que les espèces réutilisent du code existant :**
  - `EffetSuperCroassement` (croassement de taureau) ;
  - `EffetCamouflage` (rainette du Japon) ;
  - `Modificateurs` (vitesse, saut) ;
  - l'événement `CoupDonne` (dendrobate) ;
  - `ReglesTorgnole` (ouaouaron).

  Seul le bond chargé de Froggy est un geste neuf pour le contrôleur.
- **En 3D :** toutes partagent le squelette de Froggy P ; chacune a ses proportions, sa texture et, depuis le
  11 décembre 2026, ses propres gestes, qui jouent son caractère (proposition : `Docs/Design/CARACTERES.md`). Les
  gestes de P restent commutables pour comparer (Froggy ▸ Espèces ▸ Gestes de Froggy P).
- **Avant d'écrire le détail :** une recherche sur les vraies espèces (skill `recherche-reference`), puis une mesure
  de chacune au simulateur. Cible : aucune espèce au-dessus de 30 % de victoires à 4.
- **En juin :** la grenouille volante (elle plane au-dessus des mares), puis d'autres espèces.

## 5. Autour de la partie

### Accueil (décidé)

Sur le modèle d'Overwatch : on choisit **NORMAL** ou **CLASSÉ**, puis **2v2**, **3 joueurs** ou **4 joueurs**.
Le CLASSÉ est affiché **grisé et indisponible** jusqu'à son ouverture en juin. Commencer par le seul NORMAL réduit le
nombre de joueurs nécessaire au matchmaking.

```
┌──────────────────────────────────────────────┐
│   [ NORMAL ]        [ CLASSÉ ] (grisé)       │
│                                              │
│   ( 2v2 )   ( 3 joueurs )   ( 4 joueurs )    │
│                                              │
│   Espèce : Froggy ▾          [ JOUER ]       │
└──────────────────────────────────────────────┘
```

### Matchmaking NORMAL

- *Proposé :* des bots complètent la partie après 20 s d'attente (ils existent déjà : `BotsPartie`, `ReglesBot`).
- *Proposé :* un groupe d'amis entre dans la file ensemble.
- Le CLASSÉ, en juin, se jouera **sans bots**.

### XP et niveau de compte (décidé)

Chaque partie donne de l'XP. Le **niveau 10** est nécessaire pour jouer en CLASSÉ : on connaît le jeu avant de s'y
lancer. *Proposé :* environ 5 h de jeu, soit une centaine de parties.

### Miettes : la monnaie gratuite

- *Proposé :* elles se gagnent à chaque partie (un peu plus en cas de victoire), avec les quêtes et avec la première
  victoire du jour.
- **Rythme validé :**
  - 1ʳᵉ espèce en environ 1 h de jeu (dès la première soirée) ;
  - 2ᵉ espèce environ 3 h plus tard ;
  - 3ᵉ espèce environ 5 h plus tard.

  Les chiffres exacts se règlent pendant la bêta. Repère : une partie et son écran de fin prennent environ 3 min, soit
  à peu près 20 parties par heure.
- *Proposé :* une **espèce gratuite chaque semaine** pour l'essayer avant de l'acheter, comme la rotation de LoL.
- *Proposé :* la progression de la bêta est effacée avant l'accès anticipé ; celle de l'accès anticipé est conservée
  à la sortie.

### Monnaie payante (décidé : en juin)

- Elle sert aux **apparences** : couleurs, chapeaux, croassements, danses de victoire, cookies décorés. Ces
  apparences **ne s'achètent pas en miettes** (décidé) : les miettes servent aux espèces.
- Elle permet aussi d'acheter les **espèces**, au même titre que les miettes : on paie pour aller plus vite, pas pour
  être plus fort.
- **Jamais de boîte au contenu aléatoire payante.** Elles sont interdites en Belgique, encadrées ailleurs, et le jeu
  vise les 12 ans et plus.
- *Proposé :* un **passe de saison** avec les saisons du CLASSÉ (une piste de récompenses gratuite et une payante,
  apparences seulement).

### Quêtes (validé)

- Trois quêtes du jour au plus, qui **s'accumulent** quand on ne se connecte pas, comme dans Hearthstone : rater un
  jour ne fait rien perdre.
- Une quête qu'on peut changer chaque jour, et une quête de la semaine.
- Elles poussent à essayer : « gagne une partie en rainette du Japon », « fais 3 passes à la langue en 2v2 ».
- **Aucune quête ne pousse à jouer contre la victoire.** Une quête comme « donne 20 torgnoles » se remplirait en
  classé au détriment du coéquipier.

### Exploits, carnet de la mare, écran de fin (validé)

- **Exploits** : la liste complète se réfléchit plus tard en équipe (décidé). Pour commencer, quelques exploits de
  base qui s'appuient sur des événements que le jeu émet déjà (`EvenementsPartie`). Chacun se joue en trois paliers
  (bronze, argent, or) et rapporte un bandeau à afficher sur son profil (proposé) :

  | Exploit | Ce qu'il faut faire (paliers) |
  |---|---|
  | Premiers pas | Jouer 1, 10 puis 100 parties |
  | Gourmand | Ramasser 50, 500 puis 5 000 cookies |
  | Chasseur de gobelins | Attraper 10, 50 puis 200 gobelins |
  | Gros lot | Tirer un +4 sur un cookie sacré 1, 10 puis 50 fois |
  | Torgnole d'or | Faire lâcher 25, 250 puis 1 000 cookies avec la torgnole |
  | Ami des grenouilles | Gagner 1, 10 puis 50 parties avec chaque espèce (un exploit par espèce, comme « 100 cookies volés en ouaouaron ») |
  | Coéquipier modèle | Faire 10, 100 puis 500 passes à la langue en 2v2 |
  | Grand retour | Gagner une partie en étant dernier à 1 minute de la fin (1, 5 puis 20 fois) |
- **Carnet de la mare** : la collection des espèces et de leurs apparences.
- **Écran de fin « encore une »** : la place, les miettes gagnées, les quêtes et le niveau qui avancent sous les yeux
  du joueur, et « Rejouer » mis en avant.

### CLASSÉ (décidé : en juin)

- Ligues **Bronze, Silver, Gold, Platine, Diamant, Master, Légendaire**, avec des divisions.
- *Proposé :*
  - la note se calcule sur **la place à l'arrivée** (1ᵉʳ à 4ᵉ), avec une méthode faite pour les parties à plusieurs
    (de la famille TrueSkill ou OpenSkill ; l'Elo n'est fait que pour les duels) ;
  - Légendaire regroupe les N meilleurs ;
  - saisons de 6 à 8 semaines, avec une baisse partielle du rang à chaque nouvelle saison.

## 6. La base en ligne : Unity Gaming Services (décidé)

| Service | État (vérifié le 9 décembre 2026) |
|---|---|
| Compte anonyme, Relay | **En place** (`Scripts/Reseau/Salon/RelaisSalon.cs`) |
| Matchmaking | **Dans le paquet installé** `com.unity.services.multiplayer` 2.4.1 (`MatchmakeSessionAsync`) |
| Connexion Steam | **Dans le paquet installé** `com.unity.services.authentication` 3.8.0 (`SignInWithSteamAsync`) |
| Connexion Epic | **À vérifier** : pas de connexion dédiée, elle passerait par `SignInWithOpenIdConnectAsync` |
| Sauvegarde du profil, classements, monnaies, code côté serveur | Paquets Unity **non installés** |
| Coût au-delà de l'offre gratuite | **À vérifier** |

- **Anti-triche (proposé) :** en pair à pair, l'hôte est un joueur et il pourrait mentir sur le résultat. Chaque
  joueur envoie donc le résultat de son côté, et le code serveur ne le retient que si la majorité est d'accord.
- **Le paiement en argent réel** passe par la boutique Steam ou Epic (pour juin).
- **Pendant les tests,** on ne touche jamais aux vrais profils : on passe par un environnement de test (garde-fou n° 4
  d'`AGENTS.md`).

## 7. Ce qui sort quand

| Bêta fermée (janvier), puis accès anticipé (fin février) | Sortie (juin) |
|---|---|
| Partie raccourcie, gobelins à cookie sacré | CLASSÉ ouvert : ligues, classement, saisons |
| Froggy et 3 espèces | Passe de saison |
| 2v2, 3 et 4 joueurs ; 1v1 en salon privé | Boutique d'apparences, monnaie payante |
| Accueil NORMAL / CLASSÉ grisé, matchmaking avec bots | Grenouille volante, autres espèces |
| Compte Steam, XP, niveau, miettes, boutique d'espèces | |
| Quêtes, exploits, carnet, écran de fin « encore une » | |

**Ordre de travail proposé, avec un arrêt pour juger avant de continuer :**

1. **Vérifier la base en ligne** : connexion Epic, coût de Unity, distribution des clés de bêta sur Steam (il faut
   une page Steam). Si ça bloque, on rouvre le choix de la base en ligne.
2. **La partie** : durée et gobelins au simulateur, puis entre humains. *Le début de partie compte-t-il enfin ?*
3. **Les espèces** : au simulateur, puis en jeu. *Les reconnaît-on ? Une domine-t-elle ?*
4. **Le 2v2.** *Test à 4 humains.*
5. **Compte, profil, miettes, boutique d'espèces, quêtes, exploits.** *Le profil tient-il entre deux sessions ?*
6. **Accueil et matchmaking NORMAL.** *Temps d'attente mesuré pendant une vraie soirée de bêta.*

Les étapes 2 à 4 (la partie) et 5 et 6 (en ligne) peuvent avancer en parallèle.

**Risques :**

- **Le volume pour janvier :** la base en ligne est le chemin critique, d'où sa vérification en premier.
- **Le hasard du tirage de 2 à 4 cookies en CLASSÉ :** le simulateur dira s'il pèse trop, et le CLASSÉ n'ouvre qu'en
  juin.
- **Pas assez de joueurs dans les files :** bots en NORMAL, CLASSÉ fermé jusqu'en juin, 1v1 en privé.

## 8. Ce qui change par rapport à Notion

- **« Chacun incarne Froggy »** : Froggy devient l'espèce de départ, et d'autres espèces se débloquent.
- **Règle V1 « qui porte le cookie sacré à la fin gagne »** : remplacée par des gobelins réguliers, dont le cookie
  sacré rapporte 2 à 4 cookies. Les propositions A et B d'`EQUILIBRAGE.md` sont donc dépassées.
- **V1 : 3 minutes, chacun pour soi** : la partie passe à 2 min – 2 min 30, et le 2v2 s'ajoute.
- **Notion, « Contexte » :** « public, plates-formes, cadre : à décider » est maintenant tranché (section 2).

Les pages Notion « V1 » et « Contexte » sont à mettre à jour quand l'équipe le demande.

## 9. Communication entre joueurs (décidé)

**Pas de discussion écrite (chat).** On communique avec la roue de croassements et les émojis (tags et émojis de la
V1, P6-10). C'est plus sûr pour un public de 12 ans et plus, et il n'y a rien à modérer.

## 10. Les objets (décidé, 9 décembre 2026)

- **Des boîtes mystère, au hasard, en NORMAL comme en CLASSÉ.** On ne voit pas l'objet avant de le prendre : il est
  tiré au ramassage. C'est fait dans le code ; les objets visibles du 8 décembre restent disponibles dans le menu de
  debug, pour comparer.
- **Le coup de pouce aux derniers** (Notion, « Feature/Idée ») reste un essai : il s'allume dans le menu de debug
  (touche au-dessus de Tab, « Boîtes à objets »). Le joueur qui est derrière reçoit plus souvent le gel éclair et le
  super croassement, et celui qui mène plus souvent le camouflage. Il est éteint dans le jeu.

## 11. Encore à trancher

- La liste complète des exploits (plus tard, en équipe).
- Garder la roue de croassements (repères pour le 2v2) en plus des émojis et des célébrations ?
