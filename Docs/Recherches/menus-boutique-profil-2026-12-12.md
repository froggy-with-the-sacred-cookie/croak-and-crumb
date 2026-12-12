# Accueil, boutique et profil dans les jeux multijoueurs (12 décembre 2026)

Pourquoi : Florent demande de refaire toute l'interface et d'y ajouter une boutique de skins. On regarde ce que les
jeux du genre ont résolu avant de dessiner. Le HUD de partie a déjà sa fiche : `hud-party-games-2026-11-19.md`.

## Ce qu'on a regardé

24 captures d'Interface In Game, gardées en local pour étude (`Captures/refonte_ui/references_menus/`, hors dépôt,
jamais jointes à un générateur) : 8 accueils (`pl_A.jpg` : Fall Guys, Brawl Stars, Rocket League, Overwatch 2,
Fortnite, Apex, Valorant, Clash Royale), 8 boutiques et vestiaires (`pl_B.jpg`), 8 profils (`pl_C.jpg`). Les constats
sont faits à l'œil sur des images fixes : ni les animations ni le parcours à la manette n'ont été vus.

Source primaire lue : réseau CPC (autorités européennes de protection des consommateurs), « Key Principles on In-game
Virtual Currencies », 21 mars 2025.

## Faits

**Accueil**
- Le personnage du joueur est en pied, au milieu. Chez nous, l'accueil montre une peinture, jamais la grenouille.
- Les onglets restent en haut sur tous les écrans, souvent avec les gâchettes de la manette de chaque côté.
- Les monnaies sont en haut à droite.
- « Jouer » est l'élément le plus gros, souvent en bas à droite, le mode choisi collé à lui.
- La progression et les quêtes sont souvent à gauche.

**Boutique**
- Une offre mise en avant, puis des cartes à grande image avec le prix en bandeau. Le solde reste visible.
- Fortnite écrit que les objets sont cosmétiques et ne donnent aucun avantage.

**Profil**
- Avatar, nom, niveau et barre d'abord ; puis quelques gros chiffres ; puis les personnages les plus joués ; enfin un
  petit nombre de badges.

**Monnaie payante** (principes du réseau CPC, non contraignants) : prix en argent réel affiché clairement ; pas
d'échanges entre plusieurs monnaies payantes qui cachent le prix ; pas de lots mal ajustés qui obligent à acheter trop ;
information avant l'achat ; rétractation de 14 jours ; termes clairs ; pas d'incitation directe des enfants à acheter.

## Règles proposées pour Froggy (propositions, à valider par l'équipe)

1. **La grenouille du joueur au centre de l'accueil**, avec son espèce et son skin.
2. **Cinq onglets permanents** : Jouer, Grenouilles, Boutique, Quêtes, Profil. Paramètres et soldes en haut à droite.
3. **Un seul gros bouton, « Jouer »**, avec le mode à côté et « Jouer avec des amis » en second.
4. **Le skin se voit porté**, en grand, avant l'achat ; le prix est sur la carte, le solde toujours visible.
5. **La boutique écrit qu'un skin ne change rien au jeu.**
6. **Ni compte à rebours qui presse, ni boîte aléatoire payante.** Un achat se confirme.
7. **Froggycoins pour les skins, cookies pour les espèces**, comme dans `Docs/Design/PROGRESSION.md`. Tant que l'argent
   réel n'est pas branché : pièces d'essai en `development` seulement, boutique cachée en production.
8. **Accessibilité** : texte courant ≥ 26 px à 1080p, état choisi ou possédé jamais dit par la couleur seule, chaque
   écran utilisable à la souris, au clavier et à la manette, avec un bouton de sortie.
9. **L'interface d'avant reste accessible** par le menu **Froggy ▸ Menus**, le temps de choisir.

## Direction

Florent, 12 décembre 2026 : ne pas reprendre le style des menus actuels (celui de Julien), « quelque chose de neuf ».
La piste A, « L'étang », qui le prolongeait, est abandonnée.

- **C, La peau (choisie par Florent le 12 décembre 2026, construite dans Unity)** : l'écran prend les couleurs et le motif de la grenouille choisie (taches de
  la Dendrobate, rayures de l'Ouaouaron, bande de la Rainette, joue de Froggy). Aplats, grandes formes souples, nom de
  l'espèce en géant, police Dela Gothic One (licence OFL). Changer de skin change toute l'interface : la boutique se
  voit partout, et rien n'est lié à une arène.
- **B, Le stand du jardin** : poutre en bois, onglets en rideaux *noren*, « Jouer » en lanterne, quêtes suspendues.
  Reconnaissable, mais liée au jardin japonais alors que d'autres arènes viendront.

Maquettes (hors dépôt) : `Captures/refonte_ui/maquettes_menus/`. Les chiffres, prix et noms y sont des exemples.

## Ouvert

- Le choix de la monnaie des skins (règle 7) : froggycoins par défaut, pas encore tranché.
- Le rendu se juge en jeu par l'équipe : il n'a été vu que sur captures.
- Les menus sont la carte de Julien (P6-03) : le prévenir que ses écrans sont remplacés.
- Rien sur les délais et les mouvements d'écran : les vidéos n'ont pas été regardées.
- Le droit applicable à la vente aux mineurs se vérifie avec un juriste avant de brancher l'argent réel.

## Sources

- Réseau CPC, principes sur les monnaies virtuelles :
  https://esportslegal.news/wp-content/uploads/2025/03/Key-principles-on-in-game-virtual-currencies.pdf
- Analyse du même texte : https://www.reedsmith.com/articles/qas-on-the-eu-consumer-protection-authorities-joint-guidance-paper/
- Interface In Game (captures) : https://interfaceingame.com/
- Fortnite, interface des achats : https://dev.epicgames.com/documentation/fortnite/building-custom-ui-for-in-island-transactions-in-fortnite
- Brawl Stars, critique de l'interface : https://ixd.prattsi.org/2025/02/design-critique-brawl-stars/
- Brawl Stars, notes d'avril 2026 : https://supercell.com/en/games/brawlstars/blog/release-notes/release-notes-april-2026/
- Badges de profil de Clash Royale : https://royaleapi.com/blog/new-achievement-badges-on-player-profile?lang=de
- Profil de Dead by Daylight : https://deadbydaylight.wiki.gg/wiki/Player_Profile
