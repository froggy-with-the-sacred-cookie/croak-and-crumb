# Le caractère des quatre espèces

**Statut : proposition** (11 décembre 2026), rien de cela n'est dans Notion. Florent a demandé : « Essaye de donner
une vraie âme à chaque personnage ». Les caractères ne sont pas inventés : ils viennent des fiches et des poses des
concepts validés le 9 décembre (`Captures/especes/2_concepts/prompt_*.txt`, hors dépôt). Le rôle de chaque espèce en
jeu (don, geste, défaut) est décidé dans `RETENTION.md` § 4 ; ce document ne dit que comment chacune **bouge**.

Les gestes se fabriquent dans Blender, par `Tools/blender/especes_animations.py` (les gestes de P adaptés au corps de
chaque espèce), puis `Tools/blender/especes_caracteres.py` (ce qui suit). L'ancienne version, les gestes de P sans
caractère, se refait avec `CARACTERE=non`. La recherche est dans `Docs/Recherches/especes-gestes-2026-12-11.md`.

## Les règles

1. **Des animaux debout, pas des grenouilles.** Garde-fou de Florent : ce sont des grenouilles humanoïdes. Tous les
   gestes sont des gestes humains, comme dans Zootopie ou Overwatch. Du réel, on ne garde qu'un trait qui se lit aussi
   en humain (le torse bombé du ouaouaron, le pied qui tape de la dendrobate).
2. **Le repos dit qui il est.** C'est la pose qu'on voit le plus. Chaque geste en part et y revient.
3. **Le poids dit le tempérament.** Le lourd descend bas et sa tête traîne ; le léger reste haut et sa tête mène.
4. **Une pose forte par geste**, tenue assez longtemps pour se lire de loin.
5. **Le jeu passe avant le caractère.** Les instants qui comptent pour la partie ne bougent pas : la frappe de la
   torgnole (vers 0,30 s), le son du croassement (0,30 s), le lâcher du lancer. Un coup reçu se lit d'abord : les
   0,16 premières secondes de « Touche » restent celles de P pour toutes.
6. **Les mains se posent vraiment.** Une main sur la hanche, sur la bouche ou sur la pile de cookies vise un point
   mesuré sur le maillage de l'espèce, et le bras ne traverse pas le corps.

## Les quatre

**En partie, on court toujours** (décision de Florent du 11 décembre 2026 : « c'est une course donc il doit
courir »). Les marches entre parenthèses ne se voient plus en jeu ; elles reviennent par Froggy ▸ Personnages ▸ Marche
(avant). Le caractère passe donc par le repos, l'attente, la course et les gestes.

### Froggy, le héros

**Qui :** joyeuse, curieuse, elle saute d'abord et réfléchit ensuite. Un peu maladroite.

| Moment | Ce qu'elle fait |
|---|---|
| Repos | Prête à partir : penchée en avant, sur la pointe des pieds par moments, la tête qui s'incline, curieuse. |
| Attente (après un temps immobile) | Regarde à gauche, à droite, salue d'un grand geste, sautille. |
| Course (et marche) | À fond : le buste penché, les talons qui remontent, un bond à chaque pas. |
| Saut | Les bras tendus vers l'avant, comme pour attraper quelque chose. |
| Victoire | Les sauts de P, puis la pose du héros : une main sur la hanche, le poing levé, trois coups de poing en l'air. |
| Porter (la pile de cookies) | Les deux mains tiennent la pile au-dessus de la tête, coudes ouverts. |

Le reste (coup reçu, défaites, nage…) reprend les gestes de P adaptés à son corps.

### Ouaouaron, le bagarreur au grand cœur

**Qui :** il aime bousculer et rit du ventre. Il prend de la place.

| Moment | Ce qu'il fait |
|---|---|
| Repos | Bras croisés haut sur la poitrine, menton levé, appuis larges ; il se balance d'un pied sur l'autre. |
| Attente | Tend les bras pour faire craquer ses doigts, roule la nuque et les épaules, recroise les bras. |
| Course | Il charge, le corps en avant, et roule d'un pied sur l'autre. |
| (Marche) | Il roule des épaules, les bras écartés du corps. |
| Saut | En boulet, les poings serrés. |
| Victoire | Double biceps, puis il rit du ventre, les mains dessus, la gorge qui gonfle. |
| Touche | Le coup le fait à peine bouger (bras moins secoués que P), il secoue la tête. Va avec son don : plus lourd, moins repoussé. |
| Défaite déçue | Il s'assied lourdement, bras croisés, et boude. |
| Défaite comique | La chute de P, puis il rit sur le dos. |
| Porter | Une main sur la pile, l'autre poing sur la hanche. |

### Rainette du Japon, la discrète

**Qui :** une petite filoute à l'air timide. Elle vole les cookies avec un sourire en coin.

| Moment | Ce qu'elle fait |
|---|---|
| Repos | Accroupie, sur la pointe des pieds, les mains jointes ; elle jette des coups d'œil et se frotte les mains. |
| Attente | Coups d'œil, « chut » (un doigt sur la bouche), petit rire, quelques pas sur la pointe des pieds. |
| Course | Penchée et rapide, les bras en arrière. |
| (Marche) | À pas de loup, sur la pointe des pieds, les mains jointes. |
| Saut | Bras et jambes écartés, en étoile. |
| Victoire | Un bond, un rire caché derrière la main, puis un petit salut malin, l'autre main sur la hanche. |
| Touche | Elle sursaute plus fort que les autres, cache son visage, puis regarde entre ses doigts. Va avec son défaut : fragile. |
| Défaite déçue | Elle se recroqueville, cache son visage, et regarde entre ses doigts. |
| Défaite comique | La chute de P, puis elle se couvre les yeux. |
| Porter | Les deux mains sur la pile ; la tête tourne de tous côtés, l'air de rien. |

### Dendrobate, la piquante

**Qui :** minuscule et fière. « Ne me touche pas » : elle toise qui s'approche.

| Moment | Ce qu'elle fait |
|---|---|
| Repos | Poings sur les hanches, menton levé, une hanche sortie ; elle tape du pied et détourne la tête (« pff »). |
| Attente | Se penche pour toiser, lève les mains en avertissement, fait non de la tête, se détourne (« hmph »), tape du pied. |
| Course | Les poings qui battent l'air. |
| (Marche) | Fière, en se pavanant, les pieds vers l'axe du corps. |
| Saut | Bras serrés, menton haut. |
| Victoire | Elle se redresse, menton levé, tourne la tête et s'époussette l'épaule. |
| Touche | Le sursaut de P, puis elle tape du pied et revient poings sur les hanches. Va avec son don : qui la frappe le paie. |
| Défaite déçue | Elle tourne le dos en deux pas, bras croisés, regarde par-dessus l'épaule : « hmpf ». |
| Défaite comique | La chute de P, une colère par terre, puis bras croisés. |
| Porter | Les deux mains sur la pile, comme une couronne. |

## La torgnole de tout le corps (11 décembre 2026)

Demande de Florent : « qu'il frappe pas seulement avec la main mais avec tout le bras et l'épaule, limite un mouvement
du bassin ». La même torgnole pour les quatre espèces : le bassin part, le dos suit, le bras fouette, et la main touche
à 0,2 s. Le caractère change l'amplitude, le pas et la pose tenue après le coup, jamais l'instant du contact.

| Espèce | Sa torgnole |
|---|---|
| Froggy | Le geste de référence ; après le coup, la tête un peu relevée, contente d'elle. |
| Ouaouaron | Plus ample (× 1,2) et un plus grand pas ; après le coup, il roule des épaules. |
| Rainette du Japon | Plus petite (× 0,85), un petit pas ; après le coup, la tête penchée de côté, un petit air malin. |
| Dendrobate | L'autre poing sur la hanche pendant tout le coup ; après, le nez en l'air, la tête tournée. |

L'impact se voit sur la cible au contact de la main (éclair, éclat, gel d'image, secousse, cookie qui tombe de la tête) :
`Docs/Recherches/torgnole-impact-2026-12-11.md`. L'ancienne version revient par Froggy ▸ Personnages ▸ Torgnole (avant).

## Ce qui reste à décider ou à faire

- **Tout se juge en jeu, par un humain.** Les GIF montrent les gestes seuls ; le ressenti (rythme, lisibilité de loin,
  à quatre) se voit en partie.
- **« Attente » part seul** (proposition, à juger en jeu) : `GestesFroggy` le lance après 6 à 10 s immobile au repos,
  les bras libres (pas avec une pile de cookies sur la tête), et bouger le coupe. Le délai varie d'une Froggy à
  l'autre, pour que deux Froggy immobiles ne le jouent pas ensemble.
- **Dans Unity depuis le 11 décembre** : chaque espèce a son contrôleur (`Personnages/<Espèce>/<Espèce>.controller`),
  et ses gestes de P reviennent par Froggy ▸ Espèces ▸ Gestes de Froggy P.
- **Les yeux sont peints** dans la texture : pas de clignement ni de regard. Le corps porte seul l'émotion.
- **Deux poses de mains restent imparfaites** (écart mesuré par le solveur) : les bras croisés du ouaouaron (bras courts
  pour son torse, la main reste à 10-12 cm du bras opposé) et ceux de la dendrobate (15 cm). À l'œil, on lit bien des
  bras croisés.
- **Les gestes d'espèce** (bond chargé, croassement de taureau, fondu, peau toxique) gardent la version adaptée de P :
  leurs mécaniques ne sont pas encore en jeu.
