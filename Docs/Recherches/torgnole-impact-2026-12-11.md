# La torgnole : un coup de tout le corps, et un impact qui se lit (11 décembre 2026)

Demande de Florent : « qu'il frappe pas seulement avec la main mais avec tout le bras et l'épaule, limite un mouvement
du bassin ; améliorer l'animation lorsqu'on frappe, avec un effet sur l'adversaire pour comprendre que le coup a
fonctionné, et voir le cookie tomber de sa tête (actuellement il se téléporte de sa tête au sol) ».

Tout ce qui suit est une **proposition** : les valeurs sont PROVISOIRES et se jugent en jeu. Le menu **Froggy ▸
Personnages ▸ Torgnole (avant)** remet l'ancienne version pour comparer.

## 1. Le réel : un coup de poing mesuré

Source lue en entier : R. A. Stull et J. N. Barham, *An analysis of movement patterns utilized by different styles in
the karate reverse punch in front stance*, ISBS (University of Northern Colorado),
<https://ojs.ub.uni-konstanz.de/cpa/article/view/1805>.

- Le coup suit la **chaîne cinétique** (du centre vers le bout) et l'**effet « serape »** : le bassin, puis l'épaule,
  puis le poignet atteignent leur vitesse maximale l'un après l'autre.
- Pics de vitesse, en part du mouvement : **bassin 35 à 75 %**, **épaule 53 à 84 %**, **poignet 80 à 95 %**.
- Durée du mouvement mesurée : **environ 0,19 s** du départ à l'impact.
- Le poids est réparti à peu près **60 % sur le pied avant, 40 % sur le pied arrière**, en garde avant.
- Le poignet accélère nettement dès les 0,05 premières secondes chez l'un des styles.

Non lu : Piorkowski et al. 2011, *punch kinematics* (UCLan) ; le site a refusé la lecture automatique.

## 2. L'art : ce qui fait sentir un coup dans un jeu

Source lue en entier : Z. Lin, H. Duan, Z. A. Wen et W. Cai, *What Features Influence Impact Feel? A Study of Impact
Feedback in Action Games*, 2022, arXiv 2208.06155, <https://faculty.washington.edu/zkwen/articles/lin22features.pdf>.
L'article étudie 96 jeux de combat et de *beat 'em up* et les avis de leurs joueurs.

- **Gel d'image** (*hit stop*) : l'animation se fige au moment de l'impact. Presque tous les jeux l'emploient. Sans
  lui, les coups semblent « mous » et on distingue mal un coup raté d'un coup réussi. Exemple : *Guilty Gear Xrd*
  fige 7 images pour un coup léger et environ 10 pour un coup lourd.
- **Cohérence du son** : un décalage entre ce qu'on voit et le son du coup « casse » l'impression et l'immersion.
- **Secousse** : une secousse dans le sens du coup, avec une courbe d'amorti choisie, en dit plus qu'une secousse au
  hasard.
- **Éclat au point d'impact** (*on-hit effect*) : il montre où le coup a porté. Pour un poing ou un objet contondant,
  c'est un éclat ponctuel ; une arme tranchante y ajoute une direction.
- **Éclair sur le personnage touché** : c'est la façon la plus répandue de signaler un coup reçu.
- **Retours distincts** pour un coup léger et un coup lourd.

Règles de Froggy déjà écrites dans les skills `impact-feedback`, `camera`, `rendu-vivant` et `accessibilite` :

- l'échelle de poids d'Eku : coup appuyé, gel de 0,06 à 0,07 s ; coup reçu, secousse de 0,18 ;
- **un seul chemin** pour la secousse et la vibration, dosées par le joueur ;
- un gel en cours ignore le suivant, et la secousse la plus forte l'emporte ;
- le gel ne ralentit jamais la simulation de l'autorité, et seuls le frappeur et le frappé ressentent le coup ;
- l'éclat varie **à l'intérieur** du corps touché, ancré sur la cause.

## 3. Ce qu'on en a fait

### Le geste (Blender, `Tools/blender/especes_caracteres.py`, fonction `torgnole`)

Les instants sont posés sur des images entières, à 30 images par seconde.

| Temps | Ce qui se passe | Part du mouvement (mesurée) | Stull et Barham |
|---|---|---|---|
| 0 à 0,1 s | L'armée, courte : elle se lit en jeu malgré le fondu d'entrée de l'Animator (0,1 s). | – | – |
| 0,13 s | Pic du bassin. | 58 % | 35 à 75 % |
| 0,17 s | Pic du dos. | 75 % | 53 à 84 % |
| 0,13 à 0,17 s | Pic de la main. | 92 % | 80 à 95 % |
| **0,2 s** | **Contact.** Les épaules font face à la cible, la main est au plus loin. | – | coup de 0,19 s |
| Ensuite | L'accompagnement, puis une pose tenue propre au caractère de l'espèce. | – | – |

Les autres règles du geste :

- l'autre bras se replie au flanc ;
- le pied arrière pivote et le pied avant avance d'un petit pas ;
- la tête reste tournée vers la cible.

L'espèce change l'amplitude, le pas et la pose tenue (`SAVEURS_TORGNOLE`), jamais l'instant du contact.

Mesures de la sonde : la frappe est plus rapide que l'armée (Froggy 10,4 contre 7,7 m/s, ouaouaron 13,0 contre
11,6). La main de la dendrobate reste à 17 cm à droite au contact ; cela reste dans le cône de ±60° de la règle.

### L'impact dans le jeu (`ReglesImpact`, `RetourCoup`, `GestesPartie`, `SonsPartie`)

**Ce qui ne change pas :** le coup se décide toujours à l'appui. `ReglesTorgnole`, le simulateur et la règle sont
intacts. Seul ce qui se voit et s'entend sur la cible attend le **contact de la main (0,2 s)**.

Ce qui part au contact :

- « touché » sur la cible ;
- un **éclair blanc** sur tout son corps, 0,12 s, opacité 0,85, réglage « flashs » ;
- un **éclat** : 7 à 10 traits et un anneau. Il se place dans le buste, du côté de la main du frappeur, avec un petit
  écart tiré au sort ;
- un **gel d'image** de 0,07 s pour les deux Froggy (leur Animator seulement) ;
- le **son d'impact**, programmé à l'échantillon ;
- pour le joueur de cette machine seulement, la **secousse** et la **vibration** : coup reçu 0,18 m et 0,8 ; coup donné
  0,07 m et 0,35 ; amorties en 0,3 s.

Ce qui part ensuite :

- le **recul**, à la fin du gel (0,27 s), décidé par l'autorité. En ligne, l'hôte l'envoie au propriétaire à ce
  moment-là.
- le **cookie lâché**. Il reste sur la pile jusqu'au contact, puis part du sommet de la pile vers son point de chute :
  0,45 s, une cloche de 0,5 m (avance régulière, hauteur en parabole), 1,5 tour sur lui-même, sa taille passe de
  celle de la pile à celle du sol. Le cookie au sol reste caché jusqu'à l'arrivée, puis apparaît d'un petit rebond,
  avec le son « cookie lâché ».

Ce qu'on a simplifié :

- l'éclair est une coque, une copie du maillage avec un matériau blanc. Les matériaux du modèle ne changent pas, car
  le camouflage les échange déjà ;
- un cookie lâché sans coup (un malus) tombe tout de suite, sans attendre de contact.

### Les éléments cartoon (11 décembre 2026, demandés par Florent)

Proposition, valeurs PROVISOIRES dans `ReglesImpact`. Chaque élément se coupe dans **Froggy ▸ Personnages ▸ Torgnole
cartoon** (`VersionCartoon`, pour cet éditeur), pour les essayer un par un. Rien de tout ça avec la Torgnole (avant).

| Élément | Où | Quand | Réglage du joueur |
|---|---|---|---|
| Étoile d'impact (à la place de l'anneau ; décochée : l'anneau) | point de l'éclat, poussé de 0,2 de la hauteur vers la caméra | contact, 0,18 s | « Flashs » |
| Trois étoiles qui tournent | au-dessus de l'os de la tête, rayon 0,22 | contact, 1 s ; un 2ᵉ coup relance | camouflage |
| Deux traits de vitesse | main droite et avant-bras du frappeur | de 0,1 s (fin de l'armée) au contact + 0,03 s, touché ou raté | camouflage |
| Poussière (5 à 7 bouffées en éventail) | sol sous les pieds, pas dans l'eau | au recul (contact + gel) | camouflage |
| Onomatopée « PAF ! », « BAM ! », « VLAN ! », « TCHAK ! » (**coupée par défaut**) | dans le monde, au-dessus de l'impact, tournée vers la caméra | contact, 0,6 s | camouflage |

Ce qui varie (skill `rendu-vivant`) : deux dessins d'étoile d'impact (8 et 7 branches) qui alternent, sa rotation et
sa taille (±8 %) ; la phase et la pente du tour des étoiles ; l'éventail de la poussière ; le mot, jamais le même deux
fois de suite. Tout est dessiné par code (`DessinsCoup`), sur le matériau des balises de cookies (gardé au build).

Vu en mode Play le même jour (sonde de la torgnole, ouaouaron frappé à 1,2 m, deux caméras de capture) : traits de
0,12 à 0,22 s, étoile et étoiles qui tournent au contact (0,22 s), 6 bouffées à 0,28 s. Planches et GIF avant / après
(ralenti ×3) : `Captures/especes/6_gestes_torgnole/en_jeu/torgnole_cartoon_*` (hors dépôt). Tests : `CartoonTests`.

## 4. Ce qui reste ouvert

- **Le délai de 0,2 s entre l'appui et l'effet.** Le coup se décide à l'appui, donc une cible qui court a pu faire
  1 m avant le contact visible. Résoudre le coup au contact serait plus juste à l'œil, mais la règle changerait : il
  faudrait la mesurer d'abord au simulateur.
- **Le cookie se ramasse pendant son vol.** La règle le pose au sol dès le coup. Retarder le ramassage serait aussi un
  changement de règle.
- **Le cookie sacré, la glace du gel éclair et le dash** réagissent toujours au moment de l'appui : leurs effets sont
  dans d'autres scripts.
- **Les éléments cartoon se jugent en jeu**, à la caméra du joueur et à plusieurs : taille de l'étoile (0,52 de la
  hauteur, elle cache un moment le buste), poussière discrète sur l'herbe claire, « PAF ! » à garder ou non.
- **Les Froggy P, B et kawaii** gardent leur torgnole. Leur contact n'est pas à 0,2 s, l'éclair peut donc arriver un
  peu tôt ou un peu tard.

## 5. Vérification

- Tests : `ImpactTests`, plus les tests mis à jour de `TorgnoleTests` et `GestesPartieTests`. Ils vérifient :
  - le contact du clip et du jeu à la même valeur (`CONTACT_TORGNOLE` égale `ContactTorgnole`) ;
  - la cadence des gestes à 30 images par seconde ;
  - l'échelle de poids ;
  - les doses à 0 et à 0,5 ;
  - la secousse dans le sens du coup, la plus forte qui l'emporte, et seulement pour le joueur local ;
  - le recul après le gel ;
  - le cookie qui attend le contact, vole puis disparaît, et le cookie au sol caché le temps du vol ;
  - le moment des sons ;
  - la version d'avant, où tout arrive à l'appui.
- **Piège trouvé en route.** `especes_animations.py` n'imposait pas la cadence, donc le fichier du rig gardait les
  24 images par seconde de Blender. Tous les gestes des espèces jouaient 25 % trop lentement dans Unity (la
  torgnole durait 0,92 s au lieu de 0,73 s). C'est corrigé, et les 84 gestes ont été réexportés.
- **Vu en mode Play le 11 décembre 2026**, dans `Partie_JardinJaponais`. Le joueur frappe un bot immobile qui porte
  trois cookies, et la scène est filmée image par image (0,02 s par image). Mesures :
  - contact (éclair à 0,85, anneau d'éclat, cookie qui quitte la pile) à 0,22 s, une image après 0,2 s à cause du pas ;
  - l'éclair s'éteint en 0,1 s et le gel tient 4 images ;
  - le recul part à 0,28 s ;
  - la secousse du frappeur vaut 0,07 au contact, puis s'amortit en 0,3 s ;
  - le cookie atterrit à 0,66 s, à environ 2 m, et le cookie au sol apparaît au même endroit ;
  - la version d'avant fait tout à l'appui, sans éclair ni vol.

  Images : `Captures/especes/6_gestes_torgnole/en_jeu/` (hors dépôt).
- **Constat, non corrigé** : le recul ne déplace la cible que de 10 cm, avant comme après ce changement.
  `DeplacementWow` ramène la vitesse imposée vers la vitesse voulue à l'accélération au sol, si bien que les 4 m/s
  du recul s'éteignent en quelques centièmes de seconde. Allonger le recul changerait le jeu (portée des coups,
  chutes dans l'eau) : la question va à l'équipe, et la mesure au simulateur d'abord.
- **À juger en jeu par un humain**, à la manette comme au clavier : le poids du coup, la force de l'éclair et de la
  secousse, la lisibilité de l'éclat sur l'herbe et sur l'eau, et le vol du cookie.
