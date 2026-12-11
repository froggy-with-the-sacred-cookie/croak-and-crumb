---
name: impact-feedback
description: Règles du poids et de la lisibilité des actions de Froggy (gel d'image, secousse, vibration, échelle de poids, télégraphes, équité, capacités et malus lisibles) en multijoueur. À charger AVANT d'écrire ou de modifier un coup, une capacité, un malus, une capture de cookie, des dégâts, un télégraphe, un gel d'image, une secousse ou une vibration. Aussi quand quelqu'un dit qu'une action « manque de poids », qu'une capacité est « injuste », « illisible », « arrive sans prévenir », ou qu'un affrontement est « fouillis ». Charger aussi rendu-vivant pour la partie visuelle.
---

# Poids et lisibilité des actions

Leçons du combat d'Eku (références : Sakurai pour le gel d'image, Vlambeer et « Juice it or lose it » pour les
retours, Doom 2016 pour les jetons d'attaque, Hollow Knight pour le recul), et du « juice » de Glouton.

## 1. Le poids d'une action

Ce qui compte plus s'arrête plus longtemps et secoue plus. Échelle d'Eku, comme point de départ :

| Action | Gel (s) | Secousse (unités) |
|---|---|---|
| Petit coup rapide | 0,05 | aucune |
| Coup appuyé | 0,06 à 0,07 | 0,07 à 0,08 |
| Coup qui élimine | 0,09 | 0,12 |
| Grand moment (capture, victoire) | 0,30 | 0,30 |
| Coup reçu | — | 0,18 |

Règles :
1. **Proportionner** : un nouveau geste se place dans l'échelle, il ne l'écrase pas.
2. **Réserver** la secousse aux actions qui comptent : une suite rapide qui secoue à chaque fois devient du bruit.
3. **Un seul chemin** : une fonction unique fait secousse ET vibration, dosées par les options du joueur. Jamais un
   appel direct à la vibration ou à la caméra ailleurs.
   Dans Froggy : `Froggy.Socle.Ressenti.Coup(joueur, sens, secousse, vibration, …)` (11 décembre 2026) ; la caméra
   lit `Ressenti.Decalage`.
4. **Direction** : la secousse part dans le sens du coup, pas au hasard.
5. **Jamais cumulé** : un gel en cours ignore le suivant ; la secousse la plus forte l'emporte.
6. Le gel d'image arrête le temps : un minuteur qui doit le traverser (son, effet) suit le temps réel.
7. Les valeurs vivent dans un réglage, marquées PROVISOIRE, jamais en dur.

## 2. En multijoueur

- **Le gel d'image est un effet local d'affichage** : il ne ralentit jamais la simulation de l'autorité ni les autres
  joueurs. Chacun ressent ce qui lui arrive (le frappeur et le frappé), pas les coups lointains.
- Le résultat (touché, cookie lâché) vient de l'autorité ; l'effet peut partir tout de suite chez le joueur qui agit
  (prédiction), mais ne promet rien que l'autorité pourrait refuser.

## 3. Lisible et juste

- **Télégraphe visuel ET sonore** avant toute action majeure d'un adversaire ou d'un piège, **constant** d'une fois sur
  l'autre : c'est sa constance qui l'apprend. Il se lit **en niveaux de gris** (aucune information par la seule
  couleur ; en multijoueur, la couleur d'équipe ne suffit pas non plus).
- **Récupération lisible** après chaque action forte : une fenêtre pour répondre.
- **Aucune perte sans avertissement** : un malus (le cookie qui devient donut, idée Notion) s'annonce avant ou se voit
  clairement au moment où il frappe, avec sa cause.
- **Jetons d'attaque** (Doom 2016) si des bots peuvent attaquer à plusieurs : chacun prend un jeton avant d'attaquer.
- Garder le **recul** de ce qui est frappé : il décale la cible par rapport au décor et dit « touché ».
- Les dégâts de contact sont la première source de frustration « injuste » : n'en ajouter qu'en le signalant.

## 4. Le « juice » de Glouton

Popups de score, son avec variation de hauteur, particules, caméra qui recule quand on grossit, bannière de palier,
tremblement sur les grosses prises, ralenti de fin de partie. Chaque retour dit quelque chose au joueur ; aucun ne
cache l'action.

## 5. Le coup arrive au contact, pas à l'appui (Froggy, 11 décembre 2026, torgnole)

- La règle peut décider à l'appui, mais **ce qui se voit et s'entend sur la cible attend le contact du geste** (la
  main au plus loin) : un son ou un éclat qui part avant la main casse l'impact (Lin et al. 2022, la cohérence
  image-son). L'instant du contact vit à deux endroits, le script Blender et le code : un test les compare.
- **Vérifier la cadence du clip dans Unity** (`clip.frameRate`) : exportés à 24 images/s au lieu de 30, les gestes des
  espèces jouaient 25 % trop lentement, et le contact serait arrivé à 0,25 s au lieu de 0,2 s.
- L'éclair sur le corps touché : une **coque** (copie du maillage animé, matériau blanc transparent), pas un changement
  des matériaux du modèle, que d'autres effets échangent déjà (le camouflage).
- Le recul part à la fin du gel : la cible reste collée à la main le temps du gel, puis elle est chassée.
- **Éléments cartoon** (même jour, `CartoonCoup`) : une étoile **dessinée** (contour sombre, cœur crème) se lit sur
  l'herbe et en niveaux de gris, là où l'anneau blanc se perdait. Née dans le buste, elle était cachée par le corps
  qu'elle désigne : la pousser vers la caméra (0,2 de la hauteur). Ce qui flashe suit « Flashs » ; ce qui ne flashe pas
  (étoiles qui tournent, poussière, mot) suit l'opacité du camouflage. Un mot à l'écran (« PAF ! ») va **dans le
  monde**, tourné vers la caméra, pas sur un canevas d'écran : il suit la Froggy, et toute caméra le montre.
- **La racine d'une Froggy est au centre de sa capsule, 0,5 m au-dessus du sol** : un rayon « au sol ? » de 0,5 m
  depuis la racine ne touchait jamais rien (la poussière ne sortait pas). Partir des pieds du modèle
  (`Animator.transform`) et ignorer ses propres collisions.

## 6. Avant de dire « c'est fait »

Un test vérifie l'échelle de poids (aucun geste au-dessus d'un plus important) et le respect des options (0 coupe).
Le poids se juge en jeu par un humain : le dire.
