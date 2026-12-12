# Todolist Froggy

> Ouverte le 11/12/2026. Ce qui est ici est une **proposition** tant que l'équipe n'a pas tranché ; une tâche décidée
> part sur le [tableau GitHub Projects](https://github.com/orgs/froggy-with-the-sacred-cookie/projects/1).

## 1. Course et vitesse adaptative

**Le problème** (Florent, 11/12/2026) : toutes les Froggy courent à 6 m/s (`TemplateMovementSettings`) et ont le même
dash (4 m, recharge 3 s). Quand on poursuit quelqu'un, l'écart ne bouge jamais, et la torgnole ne porte qu'à 1,6 m : on
ne la donne que si l'autre se trompe. On veut que celui qui poursuit bien finisse par rattraper, **sans qu'une espèce
devienne trop forte**. Référence : l'aspiration de Mario Kart (rester derrière un joueur donne un boost).

Aujourd'hui, seuls la pluie (×1,2), la neige (×0,8) et le gel changent la vitesse. Le ralentissement par cookie porté
existe (`ReglagesCookies.ralentissementParCookie`) mais vaut 0.

### Choix de Florent (11/12/2026)

- [x] **Retenue : la pile pèse sur le dash.** Plus une Froggy porte de cookies, plus son dash met de temps à se
  recharger (par exemple 3 s à vide, 4,5 s avec 5 cookies). La course ne change pas ; en pourcentage de la recharge
  de chacune, donc neutre pour les espèces.
- [x] **Retenue : l'élan.** On accélère en courant sans s'arrêter (jusqu'à +15 % en 2 s environ), on le perd en
  s'arrêtant, en faisant demi-tour ou en étant touchée. Au sol seulement : les sauts ne s'allongent pas.
- [ ] **En attente : une torgnole qui avance** (petit bond de 1 à 1,5 m dans le coup). À voir si l'animation suit.
- **Écartée : le poids des cookies sur la vitesse** (piste B ci-dessous) : Florent craint qu'elle pénalise trop.
- **Jamais : la langue.** Florent ne veut pas de cette animation en 3D, ni comme geste de base ni comme objet.
- L'aspiration (A) n'est plus la piste principale : dans une arène, celle qui fuit tourne sans cesse et sort du
  sillage. Elle reste mesurable au simulateur.

Ordre : mesurer au simulateur, montrer le tableau, puis brancher en jeu avec une bascule vers l'ancienne version.

**Fait le 11/12/2026 (non commité)** : mesuré au simulateur (série « course », `Docs/Equilibrage/EQUILIBRAGE.md`), puis
branché en jeu : élan +15 % en 2 s, pile +20 % de recharge par cookie (au plus ×2), stick à pleine vitesse au-delà de
0,3 ; bascule **Froggy ▸ Course ▸ Course d'avant** ; 842 tests verts. Reste :

- [ ] **Jouer avec**, à la manette et au clavier, à plusieurs : l'élan se sent-il ? la recharge plus longue se lit-elle
  sur la jauge du dash ? Rien n'a encore été vu en Play.
- [x] **Un vrai effet pour l'élan** (11/12/2026, non commité) : traits de vitesse façon BD autour du corps (six couloirs,
  jamais deux fois le même de suite) et poussière aux pieds quand l'élan dépasse la moitié (`VueElan`). Les deux traits
  provisoires reviennent par **Froggy ▸ Course ▸ Traits d'élan provisoires**. Vu sur une capture (scène d'aperçu,
  `Captures/course/`), **pas encore en Play** : à juger en jeu.
- [ ] **Un son pour l'élan** (un souffle qui monte quand il est plein ?) : pas fait.
- [x] **L'élan des autres en ligne** (11/12/2026, non commité) : le propriétaire envoie sa part (`FroggyReseau`), les
  autres dessinent ses traits. **Pas encore testé à deux fenêtres.**
- [ ] **Dire sur l'écran du dash pourquoi il recharge plus lentement** (la pile), si ça ne se comprend pas en jouant.

### Les trois premières pistes (11/12/2026, avant le choix)

- [ ] **A. L'aspiration.** Rester derrière une rivale (à moins de 6 m environ, dans la même direction) charge en
  1 s environ, puis on va 15 % plus vite tant qu'on reste dans son sillage. Chiffres PROVISOIRES. Ce qui la rend
  juste :
  - elle se voit et s'entend : une traînée derrière celle qu'on suit, un son ; elle sait qu'on la suit ;
  - elle se contre : tourner, sauter de nénuphar en nénuphar ou plonger casse le sillage. Fuir devient de l'adresse ;
  - au sol seulement, comme le dash : les sauts ne s'allongent pas (les écarts des nénuphars sont faits pour 6 m/s) ;
  - jamais entre alliées en 2v2 (`PorteurCookies.Allies`) ;
  - neutre pour les espèces : on va 15 % plus vite que **celle qu'on suit**, quelle que soit sa vitesse ou la sienne.
    Une espèce lente rattrape une rapide au même rythme ; un don de vitesse ne s'y ajoute pas.
- [ ] **B. Le poids des cookies.** Chaque cookie porté ralentit un peu ; la pile sur la tête l'explique. Un chiffre à
  changer (−4 % déjà essayé au simulateur). Limites : ne règle pas une poursuite si la cible ne porte rien, et
  pénalise celui qui joue bien. À décider à part, plus tard.
- [ ] **C. Le dash du chasseur.** La recharge du dash va plus vite quand une rivale est devant soi, proche. Risque : les
  espèces jouent sur le dash (Froggy : recharge −20 %), c'est le déséquilibre qu'on veut éviter.

### Avant de toucher au jeu

- [ ] Choisir la piste (Florent, puis l'équipe).
- [ ] Mesurer au simulateur (`Froggy ▸ Équilibrage`, levier à ajouter dans `VarianteEquilibrage`), avec et sans :
  temps pour rattraper quelqu'un, torgnoles par minute, le meneur à 2:00 gagne, changements de tête, et vérifier que
  tout le monde ne finit pas en file derrière le meneur.
- [ ] En ligne : chaque joueur calcule sa propre aspiration à partir des positions qu'il voit (sa Froggy est à lui).
- [ ] Juger en jeu, à plusieurs humains, à la manette et au clavier.

### Petit correctif « toujours courir »

- [x] Pleine vitesse dès que le stick dépasse un petit seuil (fait le 11/12/2026, seuil 0,3) : aujourd'hui, un stick à moitié penché avance à
  mi-vitesse alors que l'animation court à fond (les pieds glissent). Le recul reste plus lent (65 %).

### Autres pistes de vitesse déjà dans Notion (page « Feature/Idée », non décidées)

- Pluie : plus de vitesse (V1) ; neige : moins ; inondation : plus.
- La peau qui sèche : loin de l'eau trop longtemps, Froggy ralentit un peu.
- Les mouches : en gober une donne un court bonus de vitesse.
- Le nid qui se défend : le voleur qui en sort avec un cookie est ralenti 1 s.
- **À éviter** d'après le simulateur : ralentir le porteur du cookie sacré (le cookie change encore plus de mains).

## 2. Ressenti de la torgnole

Après le premier essai en jeu de la nouvelle torgnole (11/12/2026), Florent a dit : « le gamefeel est déjà un peu
meilleur ». Les idées sont rangées de la plus forte à la plus légère.

- [ ] **Un vrai recul.** La cible ne recule que de 10 cm (mesuré en jeu, avec la nouvelle torgnole comme avec
  l'ancienne). `DeplacementWow` ramène aussitôt la vitesse du recul (4 m/s, `ReglagesTorgnole.recul`) vers la vitesse
  voulue, à l'accélération au sol. L'idée : laisser la cible glisser de 0,6 à 1 m avant que le contrôleur reprenne la
  main.
  - Ça change le jeu, puisqu'on pourra pousser quelqu'un dans l'eau : mesurer d'abord au simulateur
    (**Froggy ▸ Équilibrage**, avec un levier à ajouter).
  - Garder le recul actuel en bascule.
  - Demandé aussi par Florent (11/12/2026). À préciser : le recul de la cible seulement, ou aussi un petit recul du
    frappeur ?
- [ ] **Un coup plus lourd.**
  - Le gel passe de 0,07 à 0,09 s, au rang d'un coup décisif dans l'échelle du skill `impact-feedback`, puisque la
    torgnole fait lâcher un cookie.
  - La cible s'écrase un instant, puis rebondit.
  - Le son d'impact est plus sec.
- [x] **Des éléments cartoon** (demandé par Florent, 11/12/2026). Pistes, à essayer une par une sur une planche en
  jeu. **Faits le 11/12/2026** (`CartoonCoup`, étoile dans `RetourCoup`, valeurs dans `ReglesImpact`), chacun se coupe
  dans **Froggy ▸ Personnages ▸ Torgnole cartoon** ; vus en Play, GIF avant / après dans
  `Captures/especes/6_gestes_torgnole/en_jeu/torgnole_cartoon_*`. **À juger en jeu par Florent**, puis à trancher un
  par un :
  - une étoile d'impact dessinée à la place de l'anneau (`RetourCoup`), plus lisible de loin avec la caméra de jeu ;
  - de petites étoiles qui tournent au-dessus de la tête de la cible, une seconde environ ;
  - des traits de vitesse sur le bras pendant le geste ;
  - un petit nuage de poussière sous les pieds de la cible quand elle recule ;
  - une onomatopée (« PAF ! ») qui saute de l'impact, à garder en option (faite, **coupée par défaut**).

  Ce qui ne change pas :
  - tout reste sur la cible, sans cacher l'action ;
  - tout se lit en niveaux de gris ;
  - ce qui clignote suit le réglage « Flashs » du joueur (skills `rendu-vivant` et `accessibilite`).
- [ ] **Le cookie lâché tombe au hasard dans un rayon de 2 m** autour de celui qui le perd (demandé par Florent,
  11/12/2026). Aujourd'hui, il tombe à 1,5 m (`ReglagesCookies.distanceLacher`) dans le sens du coup, ou vers le
  frappeur avec la proposition B (`ReglagesTorgnole.lacherVersFrappeur`). La chute se raccourcit devant un obstacle et
  le cookie se pose au sol (`PartieCookies.PointDeChute`).
  - **C'est une règle**, puisqu'elle décide qui peut reprendre le cookie. En ligne, l'hôte tire le point et l'envoie :
    les machines ne le tirent jamais chacune de leur côté.
  - **Le point doit être un sol où l'on marche** : ni l'eau profonde, ni un mur, ni hors de l'arène. Sinon, il faut
    retirer un autre point.
  - **Une distance minimale**, 1 m par exemple, pour qu'on voie le cookie partir. C'est une proposition.
  - **Le vol** (`CookieEnVol`) va vers ce point. Sa durée reste la même et l'arc s'adapte à la distance.
  - **Mesurer au simulateur** les trois façons de tomber, au hasard, dans le sens du coup ou vers le frappeur : qui
    récupère le cookie, et combien de fois la tête change. Garder la règle actuelle en bascule.

## 3. Torgnole : ce qui reste et les questions ouvertes

- [ ] **Test à deux fenêtres** (skill `test-multijoueur-local`) : vérifier le recul retardé et les effets chez l'autre
  joueur.
- [ ] **Le coup se décide à l'appui** mais se voit 0,2 s plus tard. Le décider au contact changerait la règle :
  simulateur d'abord.
- [ ] **Un cookie en vol peut être ramassé**, puisque pour les règles il est déjà au sol.
- [ ] **D'autres effets réagissent encore à l'appui**, pas au contact : le cookie sacré, la glace du gel éclair et le
  dash.
- [ ] **Froggy P, B et Kawaii gardent l'ancienne torgnole**, dont le contact n'est peut-être pas à 0,2 s.
- [ ] **La main de la dendrobate** passe à 17 cm du centre de la cible au moment du contact.
- [ ] **La reprise de la course** à 0,45 s du geste est une proposition, à juger en jeu.

Le détail et les mesures sont dans `Docs/Recherches/torgnole-impact-2026-12-11.md`.

## 4. Mieux voir les rivales

**Le problème** (Florent, 11/12/2026) : on a du mal à voir les autres joueurs. Hypothèse, à vérifier sur une capture
en niveaux de gris : des grenouilles vertes dans un jardin vert, avec la caméra fixe. Aujourd'hui, l'étiquette au-dessus
de la tête n'apparaît qu'à l'écran et à moins de 30 m (`VueHud.MontrerReperes`), et le contour des modèles est noir.

Les pistes proposées (rien de décidé). Chacune aurait sa bascule pour comparer en jeu :

- [ ] **Contour à la couleur du joueur** au lieu du noir, peut-être avec un léger liseré de lumière de la même couleur.
  Le moins coûteux. Écartés : le glow blanc (délavé par le bloom, ne dit pas qui est qui) et le contour blanc (se perd
  sur le ciel et l'eau claire).
- [ ] **Anneau au sol** sous chaque Froggy, à la couleur du joueur, rond ou en losange selon l'équipe (jamais la couleur
  seule). Il montre aussi où on va atterrir.
- [ ] **Un accessoire à la couleur du joueur** : bandeau *hachimaki* ou fanion dans le dos (*sashimono*). Lisible de
  loin, dans le thème, et une porte vers les cosmétiques. Demande de la modélisation Blender.
- [ ] **Silhouette à travers le décor** derrière un buisson ou un mur, jamais pour une Froggy camouflée.
- [ ] **Flèches au bord de l'écran** pour les joueurs hors champ (peut-être seulement les porteurs de cookies), et des
  étiquettes au-delà de 30 m.

**Choix de Florent (11/12/2026)** : le contour à la couleur du joueur, la silhouette à travers le décor, et les flèches
au bord de l'écran avec des étiquettes plus lointaines. L'anneau au sol et l'accessoire ne sont pas retenus pour
l'instant.

**Fait le 11/12/2026 (non commité)** : `ReperageJoueurs` (s'installe seul) pose sur chaque autre Froggy un double de son
contour avec deux shaders, `Froggy/ContourJoueur` (couleur du joueur, ≈ 2,8 px en 1080p à toute distance) et
`Froggy/SilhouetteJoueur` (hachures à sa couleur, seulement derrière un obstacle d'au moins 35 cm). Rien sur une
camouflée. Au HUD : étiquettes jusqu'à 90 m (plus petites au loin), flèche numérotée au bord pour une Froggy hors champ,
et plus d'étiquette sur une rivale camouflée (elle la trahissait). Chaque partie se coupe dans **Froggy ▸ Repérage des
joueurs**. 855 tests verts ; vu en Play contre 3 bots, captures avant / après dans `Captures/reperage/`. Reste :

- [x] **Deuxième version** (11/12/2026, Florent : « pas hyper visible encore », capture d'une rivale 3 derrière un
  arbre) : contour de 2,8 à 4,5 px et cerné d'encre comme les jetons du HUD ; silhouette au bord plein et cernée
  d'encre, intérieur éclairci et plus opaque ; flèches au bord plus grandes (jeton de 52 px au lieu de 36).
  Captures `Captures/reperage/v2_*`.
- [x] **Décision de l'équipe (11/12/2026)** : les flèches au bord de l'écran sont remplacées par une **minimap** qui
  montre la position des joueurs et des cookies. Les flèches reviennent par **Froggy ▸ Repérage des joueurs**.
  **Fait le 11/12/2026 (non commité)** : en haut à droite, l'arène vue d'en haut (photographiée au chargement), nord en
  haut, jetons des joueurs (le sien cerclé de blanc, avec une pointe vers où regarde la caméra), cookies au sol et
  cookie sacré ; pas de rivale camouflée. 857 tests verts, vue en Play contre 3 bots (`Captures/reperage/minimap2*`).
- [ ] **Minimap, à juger** : la taille (280 px en 1080p), la carte fixe (nord en haut) ou qui tourne avec la caméra,
  deux joueurs proches dont les jetons se recouvrent, montrer aussi les boîtes à objets et le gobelin ?
- [ ] **Juger en jeu** : la largeur du contour (un seul chiffre, `ReglesReperage.LargeurContour`), la silhouette qui
  peut aussi passer sur sa propre Froggy quand une rivale est juste derrière, les flèches quand plusieurs rivales sont
  du même côté (elles peuvent se chevaucher).
- [ ] **Le joueur 3 est vert-bleu** (palette pour daltoniens) : son contour ressort moins sur l'herbe. À regarder.
- [ ] **Test à deux fenêtres** : la couleur vient du salon, pas vérifié en ligne.

## 5. Revoir le moment fort de la partie

**L'envie** (Florent, 11/12/2026) : à la fin de la partie, pouvoir revoir le moment fort de la game.

- [ ] **Décider ce qu'est un « moment fort »**. Pistes : le cookie sacré pris au gobelin ou volé, une torgnole qui fait
  tomber une grosse pile, le changement de tête dans la dernière minute, le cookie qui donne la victoire.
- [ ] **Enregistrer les dernières secondes** de toutes les Froggy (positions, gestes, cookies, effets) pendant la
  partie, puis rejouer le passage choisi avec une caméra de ralenti avant l'écran de fin.
- [ ] **En ligne** : chaque machine enregistre ce qu'elle voit déjà. L'hôte ne choisit que le moment et l'envoie à tous,
  pour que tout le monde revoie le même passage.
- [ ] **Pouvoir le passer** (touche ou bouton) : il ne doit pas retarder « Rejouer ».

## 6. La prochaine map : le volcan

**L'envie** (Florent, 12/12/2026) : que la prochaine map, après le jardin japonais, soit volcanique. La V1 reste sur le
jardin seul.

Notion a déjà une page [Volcan](https://app.notion.com/p/4077e94430ba81b5a611ef6baeb514ce), au stade de concept : flaques
de lave, petits jets de lave qui touchent au hasard, îlots de roche à la place des nénuphars, pluie cendrée et
inondation de lave. Son kit (décor, effets, sons) est une proposition.

- [ ] **Valider avec l'équipe** que le volcan est la prochaine map, puis le noter dans Notion (la page dit encore
  « à choisir plus tard »).
