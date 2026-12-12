# Le mouvement et les sons des menus (12 décembre 2026)

Pourquoi : Florent demande d'améliorer « tous les clics, les animations (hover, focus, etc.), tout ce qui rend l'UI plus
vivante, plus jolie, et un son quand on survole un bouton ». Tout ce qui suit est une proposition, à juger en jeu.

## Faits

- **Durées.** Une réponse à un geste tient sous 100 à 150 ms pour l'appui, 150 à 200 ms pour le relâché, environ 100 ms
  pour un survol ; au-delà de 300 ms, l'interface paraît lente. Jamais de mouvement linéaire ([SAP Fiori][1],
  [Emil Kowalski][2], [NN/g][3]).
- **Amplitude.** Un bouton appuyé descend vers 0,95 à 0,98 de sa taille ([Emil Kowalski][2]).
- **Sons.** Courts, plus bas que le jeu, plusieurs variantes pour les plus fréquents ; le survol est le plus discret de
  tous ; un son ne remplace jamais ce qui se voit ([Bugnet][4], [Material][5], [Audiokinetic][6], [Game Juice][7]).
- **Confort.** Les fonds animés derrière un texte gênent une partie des joueurs : il faut pouvoir les couper
  ([XAG 117][8]).
- Pas trouvé : une description fiable des menus de Splatoon 3 ou de Fall Guys. Rien n'en est repris.

## Ce que Froggy en fait

**Une seule idée : le saut d'une grenouille.** Elle gonfle la gorge (survol), s'écrase (appui), s'envole et se reçoit
(relâché). Les chiffres sont dans `ReglesMouvement`.

| Geste du joueur | Ce qui se voit | Ce qui s'entend |
|---|---|---|
| Survol, flèches, stick | le bouton gonfle de 2 à 6 % avec un sursaut ; les grenouilles des cartes se redressent | une goutte d'eau, 4 variantes |
| Focus | un anneau qui se resserre puis respire ; un seul à l'écran | rien de plus |
| Appui | il s'écrase en un dixième de seconde ; une onde part du point touché | bouton de caoutchouc |
| Retour, Annuler, Quitter | pareil | un pop descendant |
| Bouton qui ne peut pas | il tourne la tête, « non », en 0,42 s | un boing sourd |
| Onglet | la tache file vers lui en s'étirant ; les cartes arrivent depuis l'onglet | un souffle et une goutte |
| Changer de grenouille ou d'habit | la nouvelle couleur recouvre l'écran depuis le bouton, en 0,45 s | un plouf |
| Achat | le solde défile, une gerbe aux couleurs du skin, un geste de victoire | pièces et marimba |
| Toucher la grenouille | elle saute et coasse ; sinon elle suit des yeux la souris ou le bouton choisi | un croassement |
| Fin de partie | les cartes poussent du sol, du dernier au premier | rien de plus |

**Règles retenues**
1. Rien ne fait attendre : un bouton se clique pendant qu'il arrive, et les arrivées sont finies en moins d'une demi-seconde.
2. Un clic ne se perd jamais parce qu'un bouton bouge : écrasé, sa zone de clic s'élargit d'autant (`Rattrapage`).
3. Le survol ne sonne que si le joueur a bougé, jamais quand un écran s'ouvre sous une souris immobile.
4. Tout se dose : Paramètres ▸ Confort ▸ Menus animés. À 0 %, rien ne bouge, mais l'anneau, la taille au survol et les
   couleurs restent.

## Mesuré

- Survol de « Jouer » : posé en 0,11 s environ.
- Coût sur l'accueil, dans l'éditeur : 0,04 à 0,15 ms par image de plus qu'à 0 % (trois mesures de 600 images).
- Sons : survol vers −24 dB, clic vers −18 dB, musique du menu vers −19. Estimations faites sur les fichiers.

## Ce qui reste ouvert

- Le ressenti et le dosage des sons se jugent à la main et à l'oreille.
- Pas essayé : une vraie manette, un build, deux fenêtres en ligne.

[1]: https://www.sap.com/design-system/fiori-design-web/v1-145/foundations/interaction/timing
[2]: https://emilkowal.ski/ui/7-practical-animation-tips
[3]: https://nngroup.com/articles/animation-duration
[4]: https://bugnet.io/blog/ui-sound-design-for-indie-games
[5]: https://m2.material.io/design/sound/applying-sound-to-ui.html
[6]: https://www.audiokinetic.com/en/approaching-ui-audio-ui-design-perspective-2
[7]: https://gamejuice.pages.dev/articles/ui-audio-silent-interfaces
[8]: https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/117
