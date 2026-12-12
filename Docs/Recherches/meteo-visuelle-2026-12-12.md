# La météo à l'écran : pluie tropicale et neige (12 décembre 2026)

**Le problème** (Florent) : « les évènements (pluie, neige) n'apparaissent pas vraiment visuellement ». Cause : seuls la
vitesse, le HUD et le camouflage réagissaient ; le rendu prévu par P5-02 et P5-05 n'avait jamais été écrit.

Statut : **proposition**, à juger en jeu. Notion (V1) dit seulement « pluie tropicale » et « neige », pas leur aspect.

## Les faits

| Fait | Source |
|---|---|
| Une goutte tombe à 3 m/s (1 mm) et jusqu'à 9 m/s (plus de 4 mm) | Lagarde, *Water drop 2a* (lu en entier) |
| On voit un trait à cause du flou de mouvement ; une goutte est pâle sur fond clair, nette sur fond sombre | Lagarde, *Water drop 1* et *2a* (lus en entier) |
| Les éclaboussures sont partout, les ronds seulement là où l'eau s'accumule | *Water drop 1* |
| Mouillée, une surface est plus foncée en diffus et plus brillante ; un mur parallèle à la pluie ne change presque pas | *Water drop 1* |
| Le séchage est irrégulier ; une flaque peut rester sur un sol sec | *Water drop 1* |
| Sous une forte pluie, l'air se voile | *Water drop 1* |
| Les agrégats de neige tombent à environ 0,4-1,2 m/s ; typiquement 0,5-2 m/s | Résumés de recherche seulement, articles **non lus** |

Pas trouvé : taille et durée des ronds, facteur chiffré du mouillé, durée de séchage, fréquence de flottement d'un flocon.
Ces valeurs-là sont réglées à l'œil.

## Les règles retenues

| Règle | Valeur | Où |
|---|---|---|
| L'annonce se voit : ciel couvert à 65 %, premières gouttes à 12 % | 5 s avant l'effet | `ReglesAmbiance` |
| La chute est pleine après le début | 1,5 s | `ReglesAmbiance` |
| Le sol mouille, puis sèche | 4 s, 14 s | `ReglesAmbiance` |
| La neige se pose, puis fond | 9 s, 9 s | `ReglesAmbiance` |
| Tout est revenu avant l'événement suivant | moins de 30 s | test `ToutRevientAvantLEvenementSuivant` |
| Vitesse des gouttes : 12-13 m/s (exagérée, pluie tropicale) ; flocons : 1,3-1,5 m/s | ± 18 % par goutte | `VueMeteo.Nappes` |
| Flocons de 5 à 10 cm : un vrai serait invisible à l'écran | exagéré | `VueMeteo.Nappes` |
| Le soleil baisse à 40 % (pluie) ou 60 % (neige) ; brume de 18 à 105 m | | `AmbianceMeteo` |

**Lisibilité.** Rien ne tombe à moins de 0,9 m de la caméra. Les balises des cookies restent visibles. Les flaques sont
petites et sombres : dans la première version, grandes et bleues, elles se prenaient pour l'étang. Aucune secousse.

## L'orage et le verglas (même jour, propositions)

| Règle | Valeur (PROVISOIRE) | Où |
|---|---|---|
| L'orage : les règles de la pluie, ciel d'ardoise, soleil à 26 %, vent à 60 % | vitesse ×1,2, 20 s | `OrageTropical.asset`, `AmbianceMeteo` |
| Un éclair toutes les 2,5 à 5 s, une seule lueur de 0,7 s, dosée par « Flashs » (WCAG 2.3.1 : 3 flashs par seconde au plus) | 4 à 8 par orage | `ReglesOrage` |
| Il tombe à 95-135 m, hors de l'arène, et ne touche personne ; le tonnerre suit | 0,35 à 1,6 s | `ReglesOrage` |
| Verglas : 10 plaques de 2,5 à 4,2 m de rayon, 1,6 m au moins entre deux | vitesse ×0,8, 20 s | `Verglas.asset`, `ReglesVerglas` |
| Adhérence 6 % : on s'arrête en 3,2 m au lieu de 0,2 m (mesuré en jeu : 3,14 m) | | `Modificateurs.Adherence` |
| La plaque se voit entière avant de glisser, et disparaît 1,2 s après la fin | 3,5 s pour givrer | `ReglesAmbiance.Givre` |

- La caméra du jeu regarde vers le bas : on voit environ 7° de ciel. Un éclair haut et fin ne se voyait pas ; ce sont le sol,
  les flaques et l'étang qui portent la foudre (`FroggyAmbianteMeteo`, `FroggyCielCouvert`).
- Le verglas se distingue sans la couleur : fêlures, reflets en biais, ourlet de givre. Ni la neige ni l'étang n'en ont.
- Simulateur, série « verglas », 1 000 parties : aucun écart au-delà du bruit (`Docs/Equilibrage/rapports/verglas-2026-12-12.md`).

## Vu, et pas vu

- Vu en Play (solo, éditeur) : annonce, pluie, neige, fonte, retour exact au calme (soleil, brume, globales).
- Coût mesuré dans l'éditeur : environ 90 images/s au calme, 76 sous l'orage, 74 sous le verglas.
- Vu aussi : l'orage et ses éclairs, les plaques, une glissade, les sons qui partent et s'arrêtent (lus, pas écoutés).
- Pas vu : une partie à deux fenêtres, un build, une partie jouée par un humain en mouvement.

## Reste ouvert

- Les sons sont à écouter en jeu ; le tonnerre n'a que deux prises.
- Décisions pour l'équipe : garder ces deux événements, leurs poids ; la foudre doit-elle un jour toucher quelqu'un ?
- Les bots ne voient pas le verglas : ils y glissent sans l'éviter. Froggy glisse avec sa course ou son repos, sans geste à elle.
- La pluie traverse les toits et les ponts (pas d'occultation) ; la neige se pose aussi dessous.
- Les Froggy ne se mouillent pas et ne blanchissent pas. Pas d'empreintes dans la neige.

## Sources

- [Lagarde, Water drop 1 : Observe rainy world](https://seblagarde.wordpress.com/2012/12/10/observe-rainy-world/)
- [Lagarde, Water drop 2a : Dynamic rain and its effects](https://seblagarde.wordpress.com/2012/12/27/water-drop-2a-dynamic-rain-and-its-effects/)
- [Fall speeds and masses of solid precipitation particles](https://www.inscc.utah.edu/~garrett/ewExternalFiles/Fall%20speeds%20and%20masses%20of%20solid%20precipitation%20particles.pdf) (résumé seulement)
- [Étude 2025, Atmospheric Chemistry and Physics](https://acp.copernicus.org/articles/25/16729/2025/) (résumé seulement)
