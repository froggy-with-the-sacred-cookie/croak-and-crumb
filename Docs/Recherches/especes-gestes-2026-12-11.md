# Les gestes des quatre espèces (Froggy, ouaouaron, rainette du Japon, dendrobate)

Date : 11 décembre 2026. Sert au script `Tools/blender/especes_animations.py` : des poses cohérentes et tous les gestes,
propres à chaque espèce. Le design des espèces est dans `Docs/Design/RETENTION.md` § 4.

**Garde-fou de Florent (11 décembre) : ce sont des grenouilles humanoïdes.** La recherche sur les vraies grenouilles
est risquée : un saut de grenouille ou une nage de grenouille rejoués tels quels sur un squelette humain font faux.
D'où l'ordre suivi ici : d'abord comment on anime des animaux debout (cinéma, jeux), ensuite seulement un ou deux traits
réels par espèce, **gardés seulement s'ils se lisent aussi comme un geste humain**.

## 1. Animer des animaux debout

| Fait | Source |
|---|---|
| Zootopie : 8 mois d'étude des vrais animaux, mais des personnages qui marchent debout. Les animateurs gardent « l'esprit » du mouvement et sa cadence, et un ou deux traits par espèce (Judy tourne les oreilles vers un bruit, remue le nez quand elle stresse, tape du pied comme un lapin). « Un personnage peut sembler être son animal sans lui ressembler, par la cadence. » | [SIGGRAPH](https://blog.siggraph.org/?p=3159), [Animation Magazine](https://animationmagazine.net/2016/02/animal-nation-building), [FSM, entretien avec R. dos Anjos et C. Sellers](https://www.fsm-media.com/interview-renato-dos-anjos-chad-sellers/) (résumés) |
| Overwatch (D. Gibson, GDC 2016) : la pose de repos dit la personnalité et la fonction du héros. Les héros « super-héros » ont « les épaules en arrière, la poitrine en avant » ; Mei, timide, est « un peu déséquilibrée ». La course est faite « dans le style du personnage » ; on exagère les poses extrêmes et on les tient un peu plus longtemps. | [80.lv](https://80.lv/articles/david-gibson-animating-mei-in-overwatch) (lu en entier, sans chiffres), [Kotaku](https://kotaku.com/a-look-at-some-of-the-animation-behind-overwatch-1780681596) |
| La pose de repos est la position commune d'où partent tous les mouvements et où ils reviennent (J. Maine, Avalanche). | [GamesRadar](https://gamesradar.com/deceptively-complex-art-doing-nothing-standing-around) |
| Le poids tient au rythme et à la posture : un personnage lourd descend plus bas et reste plus longtemps en bas, se balance davantage d'un côté à l'autre, sa tête traîne ; un léger s'éloigne du sol, ses gestes sont plus libres, sa tête mène. | [Animation Mentor](https://www.animationmentor.com/?p=39151), [Cursa](https://cursa.app/en/page/character-animation-starter-kit-adding-weight-and-personality-to-walks) (conseils d'animateurs) |

Non trouvé : une conférence sur un casting de personnages qui partagent un squelette (Fall Guys, Party Animals) ; le
résumé de la conférence d'Overwatch (le site babel.speldesign.uu.se est fermé).

## 2. Un trait réel par espèce, qui se lit aussi en humain

| Espèce | Fait réel | Source | Lecture humaine retenue |
|---|---|---|---|
| Ouaouaron | Les mâles qui tiennent un territoire flottent « en posture haute », poumons gonflés, gorge jaune offerte ; les dominés et les femelles restent en posture basse, la tête seule hors de l'eau. La posture sert à établir le rang et à menacer. | [animalia.bio](https://animalia.bio/american-bullfrog) (cite une étude du New Jersey, non lue), [Virginia DWR](https://dwr.virginia.gov/blog/frog-friday-american-bullfrog/) | **Bomber le torse** : dos droit, poitrine en avant, menton levé, appuis larges. |
| Rainette du Japon | Elle change de couleur pour se fondre au fond, surtout en clarté, en **moins d'une heure** (Kang, Kim & Jang 2016, *Sci. Rep.* 6:22601, lu en entier). Au repos, les rainettes se ramassent : pattes serrées contre ou sous le corps, ventre caché, yeux fermés (posture d'économie d'eau). | [PMC4773871](https://pmc.ncbi.nlm.nih.gov/articles/PMC4773871/), [ScienceDaily (Phyllomedusa)](https://www.sciencedaily.com/releases/2006/10/061017084659.htm), [PEEC (rainette des canyons)](https://peecnature.org/canyon-treefrogs/) | **Se faire toute petite** : accroupie, bras serrés, tête rentrée. |
| Dendrobate | Elle tapote vite des orteils arrière : en moyenne 50 tapes par minute sans proie, 166 avec des mouches libres, jusqu'à 255 sur des feuilles ; davantage quand d'autres grenouilles sont proches (Parrish & Fischer 2024, *Ethology*, doi:10.1111/eth.13465). | [ScienceDaily](https://www.sciencedaily.com/releases/2024/05/240528134238.htm) (lu en entier ; l'article de Schulte & König 2023 est payant) | **Taper du pied**, l'impatience : « je t'attends ». |
| Froggy | — (polyvalente, « rien de marquant ») | — | La pose du héros d'Overwatch : épaules en arrière, poitrine un peu en avant, bien d'aplomb. |

Le changement de couleur de la rainette prend **1,5 s** en jeu (règle du design, pas le réel) : c'est voulu.

## 3. Règles retenues

1. **Les mêmes poses clés pour toutes** (contact, descente, passage, montée ; élan, frappe, récupération ; mêmes instants
   de jeu). Les angles du dos, de la tête et des bras sont ceux des gestes de P ; les déplacements (descente du bassin,
   pas, hauteur des pieds) suivent la longueur de jambe de chaque espèce.
2. **Les bras au repos le long du corps, mesurés sur chaque modèle** : la main à environ 2 cm de la hanche. C'était
   l'incohérence vue en jeu : les gestes de P, faits pour un corps très large, laissaient les bras des espèces, plus
   minces, écartés comme en pose A.
3. **Chaque geste part du repos de l'espèce et y revient.**
4. **Le tempérament par le poids, pas par le rythme du jeu** :
   - le ouaouaron descend plus bas, se pose plus large, et sa tête traîne ;
   - la rainette reste plus haute, et sa tête mène ;
   - la dendrobate et Froggy sont entre les deux.

   Les instants de jeu restent les mêmes pour toutes : le son du croassement à 0,30 s, la frappe de la torgnole, le
   lâcher du lancer.
5. **Un seul trait par espèce**, dans son repos et dans son geste (§ 2), jamais un mouvement de vraie grenouille sur le
   squelette humain.

## 4. Dans Unity

`PersonnagesFroggy` construit déjà un contrôleur par dossier de `Personnages/` à partir de ses clips
(`Froggy_<Espèce>_<Clip>.fbx`). Les temps de sortie y sont relatifs à la durée du clip, comme le demande la
documentation de l'Animator Override Controller ([manuel Unity](https://docs.unity.com/en-us/engine/current/manual/animation-section/animation-mecanim/animator-override-controller)).
Chaque espèce a donc son contrôleur, avec la même machine à états, sans code nouveau.

## 5. Ce qui reste ouvert

- **Les yeux.** Ceux des espèces sont peints dans la texture : pas de clignement, ni d'yeux heureux ou plissés comme
  chez P. Le visage ne porte donc pas l'émotion ; le corps la porte seul.
- **La gorge.** Le sac vocal de P est une bulle à part. Pour les espèces, on propose plutôt une forme « Gorge » qui
  gonfle leur propre gorge, peinte dans leur texture (le jaune du ouaouaron). C'est une hypothèse, à juger sur la
  planche.
- **Les gestes d'espèce** (bond chargé, croassement de taureau, fondu, peau toxique) n'ont pas encore de mécanique en
  jeu : leurs clips attendent les dons.

## 6. Le caractère (11 décembre, suite)

Florent : « Essaye de donner une vraie âme à chaque personnage ». Chaque espèce a maintenant son repos, son attente,
sa marche, sa course, son saut, sa victoire et sa façon de porter la pile ; les trois nouvelles ont aussi leur coup
reçu et leurs défaites. Les caractères viennent des concepts validés ; le détail, par espèce, est dans
`Docs/Design/CARACTERES.md` (proposition). Script : `Tools/blender/especes_caracteres.py`.

Deux leçons techniques, mesurées sur les rendus :

- **Le coude de P plie autour de l'axe X du monde.** Sur un bras en pose A, cet axe est à environ 50° de l'avant-bras :
  en pliant, l'avant-bras tournait en cône et les bras s'écartaient du corps (repos et marche de Froggy, course de la
  dendrobate, bras à l'horizontale). Le coude plie maintenant autour de sa vraie charnière, perpendiculaire au bras et
  à l'avant-bras de chaque modèle. `CARACTERE=non` garde l'ancien axe.
- **Sans rotation du bras sur lui-même, une main ne se pose pas sur la hanche** : l'avant-bras ne peut pas revenir vers
  le corps (le solveur trouvait des coudes tordus à −175°). Un canal de plus, `tw` (la torsion du haut du bras), l'a
  réglé. Mesuré sur Froggy, bras levé de 60°, coude à 90° : +40° descend la main de 9 cm vers le ventre, −40° la monte.

Le solveur des mains (dans le script) cherche les angles du bras qui portent la main sur un point du corps, mesuré sur
le maillage de l'espèce (la hanche, la bouche, le bras opposé, la pile), sans que l'avant-bras entre dans le torse,
la tête ou les cuisses (distance signée au maillage posé). Ce qu'il n'atteint pas est écrit dans
`6_gestes/<Espece>/bilan.json` (clé « bras ») : les bras croisés du ouaouaron (main à 10-12 cm de la cible) et de la
dendrobate (15 cm), trop courts pour leur torse.
