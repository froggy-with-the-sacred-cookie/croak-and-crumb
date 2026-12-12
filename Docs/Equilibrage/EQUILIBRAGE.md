# Équilibrage simulé

On fait jouer des milliers de parties de bots, sans affichage, pour voir ce qu'une règle change avant de la coder ou
de la tester à plusieurs. La simulation montre où regarder. Ce qui est amusant, en revanche, se juge en jouant
entre humains.

## Lancer une simulation

**Dans Unity** : menu **Froggy ▸ Équilibrage ▸ Simuler : …**. Cinq séries sont prêtes : le diagnostic du jeu
actuel, la valeur du cookie sacré, un levier à la fois, les combinaisons, et le 2v2 (`equipes`). Chacune joue 400 parties par colonne,
en une dizaine de secondes. Le tableau s'affiche dans la console, et le rapport est écrit dans `Captures/equilibrage/`
(ignoré par Git).

**Sans Unity** (plus rapide, et possible pendant qu'un humain joue) : depuis `Tools/equilibrage/`,

```
dotnet run -c Release -- diagnostic 1000                 # une série, 1 000 parties par colonne
dotnet run -c Release -- combos 1000 arene_jardin.json ../../Docs/Equilibrage/rapports/combos.md
dotnet run -c Release -- journal 1000                    # une partie, l'état des 4 joueurs toutes les 5 s
```

Il faut le SDK .NET 10. Le programme compile les vraies règles du jeu (`Assets/Froggy/Scripts`) contre la DLL de
Unity 6000.6.7f1. Si Unity est installé ailleurs : `-p:UnityManaged="<Unity>/Editor/Data/Managed/UnityEngine"`.
La carte de l'arène (`arene_jardin.json`) se refait après chaque changement de l'arène, par
**Froggy ▸ Équilibrage ▸ Exporter la carte de l'arène**.

**Essayer une idée** : ajouter une ligne dans `Assets/Froggy/Editor/Equilibrage/SeriesEquilibrage.cs`. Tous les
réglages sont dans `VarianteEquilibrage.cs`, avec la valeur actuelle du jeu par défaut. Certains leviers n'existent
pas encore dans le jeu (cookie sacré qui vaut des points, cookie lâché vers le frappeur, nage dans les mares) : la
simulation les essaie avant qu'on les code.

## Ce que fait la simulation

- **Les vraies règles** : `ReglesPartie`, `ReglesCookies`, `ReglesTorgnole`, `ReglesDash`, `ReglesObjets`, le gel,
  le croassement, le camouflage, la météo, le cookie sacré. Leurs chiffres sont ceux des fiches des postes.
- **Le vrai cerveau des bots** (`ReglesBot.Decider`), appelé comme le fait `CerveauBot` : 0,3 s de réaction, tous
  voient tout, et le bot « adroit » réagit en 0,2 s sans jamais rater.
- **La vraie arène**, réduite à une grille de 1 m tirée de la physique de la scène. Le sol est le plus haut point
  sous 0,6 m (on passe sous les branches). Un obstacle est ce qui dépasse 0,45 m. Les mares et les nénuphars sont
  repérés. On ne garde que la zone d'un seul tenant.

**Ce qu'elle simplifie** (et qui se vérifie donc en jeu) :
- les Froggy se déplacent à plat : ni saut, ni chute ;
- leurs corps se repoussent, mais rien de plus ;
- un recul est une glissade qui s'amortit (hypothèse : environ v/8 mètres) ;
- le gobelin fuit comme `FuiteGobelin`, avec un bruit maison à la place de PerlinNoise ;
- le camouflage ne trompe pas les bots, puisque dans le jeu non plus.

**Surtout : ce sont des bots.** Ils foncent sur le leader, ne bluffent pas, et ne s'adaptent pas à une règle
nouvelle (avec un cookie sacré qui vaut des points, ils le poursuivent toujours en priorité). La simulation n'a pas
encore été comparée à des parties réelles de bots dans Unity (voir « La suite »).

## Les mesures, et des cibles proposées

Les cibles ci-dessous sont des **propositions** pour une partie de 3 minutes à 4 joueurs. Elles ne sont pas des
décisions : l'équipe les corrige.

| Mesure | Ce qu'elle dit | Cible proposée |
|---|---|---|
| Le meneur à 2:00 gagne | Le début de partie compte-t-il ? (25 % : pas plus que le hasard) | 55 à 70 % |
| Parties décidées dans les 30 dernières secondes | Y a-t-il un temps fort à la fin ? | 40 à 60 % |
| Changements de tête par partie | Des retournements, sans loterie | 4 à 7 |
| Victoires d'un bot adroit | L'adresse paie-t-elle ? (25 % : non) | au-dessus de 30 % |
| Joueurs finissant à 0 cookie | Personne ne doit rester à vide | moins de 5 % |
| Victoires par place de départ | Équité des apparitions | 25 % ± 3 |
| Cookies d'un joueur en fin de partie (moyenne) | Ce que rapporte une partie en monnaie (Docs/Design/PROGRESSION.md : les cookies de fin s'ajoutent un pour un au solde) | à suivre : le rythme des espèces en dépend |

**Mesuré le 10 décembre 2026** (série « diagnostic », 600 parties par colonne, jeu actuel) : un joueur garde en moyenne
**6,7 cookies** en fin de partie à 4 (8,5 sans gobelin, 7,9 à 3, 8,9 à 2), le gagnant 7,8. Le design de la progression
supposait 4,5 : l'écart dépasse 1, le rythme des espèces se recalcule (Florent décide d'un éventuel changement de chiffre).
Avec 6,75 de moyenne, le joueur moyen du test de rythme débloque chaque espèce suivante en 4,0 à 4,4 h au lieu de 4,4 à
5,1 h (dans la fourchette du design, 4 à 6 h, mais tout en bas).

## Ce qu'on a trouvé (8 décembre 2026)

Les tableaux complets (1 000 parties par colonne) sont dans `rapports/`. En bref, pour le jeu actuel à 4 :

1. **Le cookie sacré décide 98 % des parties.** Dans deux tiers d'entre elles, son porteur n'avait pas le plus de
   cookies. Le meneur à 2:00 ne gagne que 26 % du temps, autant qu'au hasard. **Les deux premières minutes ne
   comptent pas.** La page Notion « V1 » le craignait déjà (« si le début de partie paraît inutile, il faudra revoir
   la règle »).
2. **On se bat beaucoup.** Les bots donnent environ 4 torgnoles par minute chacun, et 83 % touchent. Les cookies
   changent sans cesse de main (13 lâchés par minute pour 22 ramassés). Ma première impression, « on ne se croise
   pas assez », est fausse avec ces bots. Elle reste à vérifier entre humains, qui chassent moins le leader.
3. **Les objets ne pèsent rien.** Les retirer ne change aucun chiffre. Les bots en utilisent un toutes les
   2 minutes et demie : ils ne vont à une boîte que si elle est à moins de 8 m et qu'aucun cookie n'est en vue.
4. **Le dash fait l'intensité.** Sans lui, il faut 38 s au lieu de 8 pour attraper le gobelin, et il y a deux fois
   moins de rencontres.
5. **La place 2 (en haut à droite) est un peu désavantagée** quand le gobelin ne décide plus tout : 18 à 22 % de
   victoires. C'est la plus loin des cookies (2 repères à moins de 20 m, contre 3 ou 4 pour les autres).
6. **L'adresse paie peu** : le bot adroit gagne 30 à 33 % des parties (au lieu de 25 %), quelle que soit la règle.
   L'écart entre les deux bots est petit, donc cette mesure est peu sensible.

## Propositions (à décider par l'équipe)

Elles **changent une règle écrite dans Notion** (V1 : « le froggy qui a le cookie sacré à la fin gagne »). C'est
donc à l'équipe de trancher, après un test à plusieurs.

| | Jeu actuel | A. Le cookie sacré vaut 5 cookies | B. A + 10 cookies en jeu + cookie lâché vers le frappeur, sacré = 6 |
|---|---:|---:|---:|
| Le meneur à 2:00 gagne | 26 % | 60 % | 71 % |
| Décidées dans les 30 dernières secondes | 95 % | 75 % | 64 % |
| Changements de tête | 11,7 | 9,2 | 6,6 |
| Joueurs à 0 cookie | 6 % | 6 % | 3 % |
| Cookies du gagnant | 7,8 | 11,0 | 15,2 |

- **A** ne change qu'une règle : le cookie sacré reste le grand moment de la fin, mais il ne remplace plus la partie.
- **B** donne aussi plus à ramasser, et frapper rapporte enfin au frappeur (92 % des cookies lâchés lui reviennent,
  contre 57 % aujourd'hui). La tête change moins, la partie se lit mieux.
- **Level design** : ajouter un ou deux repères de cookie près de la place 2 (au Bâtisseur), puis relancer la série.
- À éviter d'après la simulation : lâcher 2 cookies par coup (plus de joueurs à zéro, plus de loterie), et le porteur
  du cookie sacré ralenti (le cookie change encore plus de mains).

### Les essayer en jeu

Menu **Froggy ▸ Équilibrage ▸ Règles en jeu** : « jeu actuel (Notion V1) », « proposition A », « proposition B ».
La coche montre la version en place. Le choix s'écrit dans les trois réglages que lisent la partie complète (Solo) et
la partie en ligne (`PartieReseau`) :

| Réglage | Champ | Jeu actuel | A | B |
|---|---|---:|---:|---:|
| `Postes/3_ReglesBots/ReglagesPartie` | `valeurCookieSacre` (0 : gagne d'office) | 0 | 5 | 6 |
| `Postes/3_ReglesBots/ReglagesCookies` | `cookiesEnJeu` | 6 | 6 | 10 |
| `Postes/4_ObjetsCapacites/ReglagesTorgnole` | `lacherVersFrappeur` | non | non | oui |

- Avec un cookie sacré qui vaut des cookies, le HUD les compte : le score de son porteur inclut le bonus, la couronne
  « en tête » suit les points, la bannière dit « (+5) », et l'écran de fin dit « avec 3 cookies et le cookie sacré (+5) ».
- En ligne, l'hôte décide avec **ses** réglages. Les autres ne font que les afficher : ils doivent donc jouer le même
  build ou le même projet.
- Le dépôt reste sur « jeu actuel » : un test (`ReglesEnJeuTests`) échoue sinon. Avant un commit, remettre « jeu
  actuel », sauf si l'équipe a tranché.
- Pas encore suivi : l'astuce de l'écran de chargement « Qui porte le cookie sacré à la fin gagne la partie » reste
  écrite. Cet écran passe avant le chargement des réglages de la partie.
- La simulation tranche avec le même code que le jeu (`ReglesPartie`, valeur du cookie sacré comprise). Les rapports du
  8 décembre se refont à l'identique avec `boitesMystere = false` : ils ont été faits avec les objets visibles, tirés
  quand la place se garnit. Depuis le 9 décembre, le jeu et la simulation tirent l'objet au ramassage (boîtes
  mystère). La suite des tirages change, pas leurs chances.
- **Coup de pouce aux derniers** (9 décembre, levier `coupDePouce`, série « leviers ») : une boîte mystère donne plus
  souvent le gel éclair et le super croassement à qui est derrière, et le camouflage à qui mène (poids « en tête » et
  « dernier » des fiches). Mesuré à 400 parties : aucun effet visible (le meneur à 2:00 gagne 55 % des parties avec
  et sans), puisque les bots n'utilisent qu'un objet toutes les 2 minutes et demie (constat n° 3). À juger entre
  humains : menu de debug, « Boîtes à objets ».

## Le 2v2 (9 décembre 2026, série « equipes »)

Levier `deuxContreDeux` de `VarianteEquilibrage` (mode 2v2 de `Docs/Design/MODES-MATCHMAKING.md`) : 4 joueurs,
1 et 2 contre 3 et 4 (`ReglesEquipes.Former`), pas de torgnole, de gel, d'onde ni de dash entre alliés, les cookies
d'une équipe s'additionnent et le cookie sacré la fait gagner. La tête et le meneur à 1:00 et 2:00 se suivent par
équipe. Mesuré à 1 000 parties par colonne (`dotnet run -c Release -- equipes 1000`) :

| Mesure | 4 joueurs | 2v2 | 4 joueurs, sacré = 5 | 2v2, sacré = 5 |
|---|---:|---:|---:|---:|
| Gagnées en portant le cookie sacré | 97 % | 98 % | 0 % | 0 % |
| Changements de tête par partie | 11,6 | 9,2 | 9,1 | 6,2 |
| Parties décidées dans les 30 dernières secondes | 95 % | 97 % | 76 % | 46 % |
| Le meneur à 2:00 gagne | 26 % | 48 % | 58 % | 80 % |
| Victoires de l'équipe 1 (joueurs 1 et 2) | – | 47 % | – | 56 % |
| Bot adroit en place 1 (en 2v2 : son équipe) | 29 % | 53 % | 30 % | 61 % |
| Coups entre alliés | – | 0 | – | 0 |

Constats (des bots, pas des humains ; rien n'est décidé) :

1. **Avec la règle actuelle, le 2v2 ne change pas le problème n° 1** : le cookie sacré décide 98 % des parties,
   presque toutes dans les 30 dernières secondes.
2. **Avec le sacré à 5 cookies, le 2v2 se plie plus tôt** : l'équipe qui mène à 2:00 gagne 80 % des parties (58 % à
   4 chacun pour soi), et moins d'une partie sur deux se décide à la fin. Deux joueurs qui additionnent leurs
   cookies creusent un écart plus durable. Si l'équipe choisit la proposition A, regarder le 2v2 à part.
3. **L'équipe 1 gagne 56 % des parties avec le sacré à 5** (écart à 50 % : environ 4 fois l'erreur du tirage, à
   1 000 parties) et 47 % avec la règle actuelle. Les places 1 et 2 forment une équipe parce que les repères
   « Apparition d'un joueur » sont dans cet ordre : **quelles places font équipe est une question de level design**,
   à vérifier par les trajets (Bâtisseur, ③ Équilibre) avant d'en tirer une conclusion.
4. Garde : aucun coup entre alliés sur 2 000 parties en 2v2.
5. **Coup de pouce aux derniers en 2v2** (10 décembre 2026, colonne « 2v2, sacré = 5, + coup de pouce ») : le
   retard se compte **par équipe** (`ReglesObjets.RetardDe(joueur, scores, equipes)`, le même calcul dans le jeu et
   la simulation), pour qu'un joueur sans cookie dont l'équipe mène ne reçoive pas les objets forts. Mesuré à
   400 parties : aucun effet visible (le meneur à 2:00 gagne 82 % des parties avec et sans), pour la même raison
   qu'à 4 : les bots utilisent moins d'un objet toutes les 2 minutes.

Limites : « Cookies du gagnant », « Écart premier - dernier » et « Victoires par place » restent comptés par joueur
(le gagnant est le représentant de l'équipe : le porteur du sacré, sinon celui qui a le plus de cookies).

## La course (11 décembre 2026, série « course »)

Florent : « par moment je cours après un joueur pendant un bon moment sans pouvoir le rattraper », même vitesse et même
dash pour toutes. Retenues par lui : **la pile pèse sur le dash** (recharge allongée de 20 % par cookie porté, au plus
×2 ; `ReglesDash.FacteurPile`) et **l'élan** (+15 % de course en 2 s sans s'arrêter, au sol seulement ;
`ReglesElan`). Écartées : le poids des cookies sur la vitesse (« ça pénalise trop »), la langue. L'aspiration, sa
première idée, est mesurée pour comparer. Le simulateur joue désormais la course du jeu par défaut (élan, pile 20 %) ;
« Avant (11 déc.) » est la course d'avant. Tableau complet : `rapports/course-2026-12-11.md` (1 000 parties par colonne).

| | Avant | Pile 20 % | Élan 15 % | **Élan + pile 20 % (le jeu)** | Aspiration 15 % | Poids −5 %/cookie |
|---|---:|---:|---:|---:|---:|---:|
| Le meneur à 2:00 gagne | 26 % | 23 % | 23 % | 27 % | 27 % | 12 % |
| Changements de tête | 11,6 | 11,5 | 12,5 | 12,2 | 14,5 | 13,2 |
| Rencontres (< 4 m) par minute | 28,0 | 24,9 | 30,0 | 26,9 | 38,7 | 28,8 |
| Bousculades de dash par partie | 31,3 | 30,4 | 34,2 | 32,2 | 47,7 | 30,8 |
| Secondes pour attraper le gobelin | 8,2 | 10,2 | 6,8 | 7,6 | 8,0 | 11,4 |
| Poursuites qui finissent par une torgnole | 22 % | 23 % | 22 % | 22 % | 21 % | 25 % |
| Secondes pour rattraper et toucher | 5,3 | 5,3 | 5,0 | 5,1 | 5,1 | 4,6 |
| Joueurs à 0 cookie | 6 % | 5 % | 6 % | 6 % | 8 % | 6 % |
| Victoires par place | 26/25/24/25 | 24/25/28/22 | 27/24/23/26 | 26/27/25/23 | 24/25/26/24 | 25/26/26/23 |

- **Rien ne casse l'équilibre** avec l'élan et la pile : places à 25 % ± 3, meneur à 2:00 et joueurs à zéro inchangés.
  L'élan fait courir plus (+9 % de distance) et attrape le gobelin plus vite ; la pile fait dasher le porteur moins
  souvent (6,5 dashs par minute au lieu de 7,5).
- **La poursuite des bots change peu** (22 % abouties partout) : les bots ne fuient pas en ligne droite comme un
  humain, ils vont aux cookies. Le cas de Florent se calcule plutôt : à même vitesse, la poursuivante (à vide) gagne
  sur une fuyarde qui porte 3 cookies 4/3 − 4/4,8 ≈ 0,5 m/s grâce au dash, soit 2,4 m (de 4 m à la portée de la
  torgnole) en 5 s environ ; avec 5 cookies, 0,67 m/s, 3,6 s. Avant : jamais. Contre une fuyarde à vide, rien ne
  change (on la poursuit rarement : elle n'a rien à lâcher).
- **L'aspiration fait une mêlée** : +38 % de rencontres, +52 % de bousculades, le cookie sacré change de mains 11,6 fois
  au lieu de 8,8. Pas retenue.
- **Le poids des cookies sur la vitesse** confirme la crainte de Florent : le meneur à 2:00 ne gagne plus que 12 %
  (le début de partie ne compte plus du tout), et le gagnant finit à 4,4 cookies au lieu de 7,7.
- À juger en jeu, à plusieurs : le ressenti de l'élan (montée en 2 s, perte au demi-tour), la jauge du dash qui
  s'allonge, et si +15 % se sent. Froggy ▸ Course ▸ Course d'avant pour comparer.

## Le raté de près (11 décembre 2026, série « torgnole »)

Florent : « si on est proche d'un joueur et qu'on loupe la torgnole, la torgnole doit se recharger plus vite ». Un coup
qui ne touche personne alors qu'une rivale (pas une alliée) était à moins de 3 m à plat ne recharge que 2 s au lieu
de 5 (`ReglesTorgnole.RechargeApres`, `ReglagesTorgnole.rechargeRateDePres` et `distanceRateDePres`, chiffres
provisoires). Un coup dans le vide loin de tout garde ses 5 s. Distance à 0 : comme avant. Tableau complet :
`rapports/torgnole-2026-12-11.md` (1 000 parties par colonne).

| | Avant (5 s toujours) | Raté à 3 m : 3 s | **Raté à 3 m : 2 s (le jeu)** | Raté à 3 m : 1 s | Raté à 5 m : 2 s | Torgnole 3 s toujours |
|---|---:|---:|---:|---:|---:|---:|
| Torgnoles par joueur et par minute | 4,51 | 4,64 | 4,70 | 4,84 | 4,70 | 5,44 |
| Torgnoles qui touchent | 83 % | 83 % | 82 % | 83 % | 82 % | 82 % |
| Secondes pour rattraper et toucher | 5,1 | 4,9 | 4,7 | 4,5 | 4,7 | 4,2 |
| Le meneur à 2:00 gagne | 27 % | 24 % | 25 % | 25 % | 25 % | 27 % |
| Changements de tête | 12,2 | 12,6 | 12,4 | 12,8 | 12,5 | 13,9 |
| Joueurs à 0 cookie | 6 % | 6 % | 6 % | 6 % | 6 % | 6 % |

- **Rien ne bouge chez les bots** : ils touchent 83 % du temps, donc ratent peu, et la règle ne joue que sur leurs
  ratés. Une poursuite aboutit un peu plus vite (4,7 s au lieu de 5,1). Pas de boule de neige : meneur à 2:00, joueurs
  à zéro et places inchangés.
- **Chez des humains, la règle comptera plus** : ils ratent bien plus souvent qu'un bot (visée, latence). C'est en
  jeu qu'il faut juger 2 s et 3 m, et si l'on « mouline » au contact d'une rivale qui esquive.

## Trouvé en passant (deux défauts du jeu, pas de la simulation)

- **Les mares de l'arène n'ont pas de zone de nage** (`ZoneEau`). Froggy marche au fond de l'eau, à pleine vitesse.
- **La carte des chemins des bots est fausse sur cette arène.** Le sol est un modèle importé sans « Read/Write » :
  `BotsPartie.ConstruireCarte` le remplace par sa boîte, un plateau de 76 × 56 m dont le dessus est à 1,1 m. Les
  mares disparaissent, et chaque arbre devient un bloc qui bouche le sol sous ses branches. Les bots du jeu ne se
  déplacent donc pas comme ceux de la simulation.

## La suite

1. **Tester A et B entre humains** (4 joueurs, 3 parties par règle) et noter : qui menait à 2:00, qui a gagné,
   et l'avis de chacun (« le début comptait-il ? »).
2. **Comparer la simulation à des parties de bots dans Unity**, une fois leur carte des chemins réparée.
3. **Les objets** : les rendre utiles (boîtes sur les chemins, bots qui vont les chercher), puis remesurer.
4. Des séries à 2 et à 3 joueurs pour chaque proposition, puisque l'arène sert aux trois.

## Le verglas (12 décembre 2026, série « verglas »)

Florent : « des zones de verglas où l'on peut glisser ». La météo du simulateur suit maintenant le jardin : pluie, neige, orage
(les règles de la pluie) et verglas (la neige et ses plaques), à poids égaux. Sans plaque, avec 10 ou 16 plaques, avec une
adhérence de 3, 6 ou 12 %, rien ne bouge au-delà du bruit : le verglas ne dérègle pas la partie. Il n'avantage personne non plus ;
ce qu'il apporte (déraper, pousser une rivale dessus) se juge entre humains. Rapport : `rapports/verglas-2026-12-12.md`.
