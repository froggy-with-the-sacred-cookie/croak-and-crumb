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

### Les trois pistes (aucune choisie ; recommandée : A)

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

- [ ] Pleine vitesse dès que le stick dépasse un petit seuil : aujourd'hui, un stick à moitié penché avance à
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
