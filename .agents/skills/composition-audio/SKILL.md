---
name: composition-audio
description: Composer la musique et fabriquer les effets sonores de Froggy (avec Sound Forge ou un autre outil) — thème mémorable qui se fredonne, leitmotiv décliné par arène, forme et stems adaptatifs, grammaire d'un effet sonore (attaque, corps, queue, matière, variantes), équilibre des niveaux, nommage et formats. À charger AVANT d'écrire une partition, un stem, un thème d'arène ou de personnage, un stinger, ou de rendre un effet sonore. Aussi quand quelqu'un dit qu'une musique « manque de quelque chose », « n'est pas mémorable », « tourne en rond », « lasse », ou qu'un son est « générique ». Pour brancher le résultat dans le jeu, charger aussi son-integration.
---

# Composer et fabriquer le son

`son-integration` dit comment un son **entre** dans le jeu ; ce skill dit comment l'**écrire**. Repris d'Eku (direction
audio et composition des thèmes, octobre 2026) et de Glouton (SFX et musiques générés avec Sound Forge). Tout ce qui
sort d'ici est une **proposition à écouter** : l'équipe juge à l'oreille, en jeu.

## 1. Avant de produire

Pour chaque demande : la **fonction** exacte (partie, menu, moment fort, signal de danger, interface, ambiance), la
durée visée ; une **intention** en deux phrases au plus ; trois traits de **signature sonore** (timbre, rythme, espace).
**Ne jamais annoncer un fichier audio si aucun rendu réel n'a été fait.** Pas d'imitation d'une œuvre ou d'un
compositeur identifiable.

## 2. Un thème mémorable

Une boucle d'accompagnement n'est pas un thème. Avant de rendre, vérifier :
1. **Une phrase, pas des notes** : idée de deux mesures, sa reprise variée, une continuation qui fragmente et accélère,
   une cadence (la « phrase » de Schoenberg). Huit mesures.
2. **Un rythme signature**, tiré de la mécanique du jeu (pour Froggy, le saut : appel, envol, réception ?),
   reconnaissable tapé sur une table. Garder le rythme et changer les notes pour développer.
3. **Un contour familier et un détail inattendu** : monter puis redescendre, avec UN intervalle qui surprend
   (Jakubowski 2016).
4. **Un sommet unique**, préparé, une ou deux fois par boucle.
5. **Appel et réponse**, et des **silences** : le thème se tait, puis revient.
6. **Un timbre propre au lieu**, qu'on n'entend que là.
7. **Le test de Kondo** : dix boucles sans lassitude ? Sinon varier (instrumentation, octave, contre-chant), pas
   seulement allonger.

**Un leitmotiv** très simple pour tout le jeu (Larkin : un ou deux thèmes ; Coker : répéter, ressusciter, varier),
décliné par arène avec **son mode, son rythme, son timbre**. Un moment tendu le garde **suspendu** ; une victoire le
**résout**. Un état de la partie peut changer les notes, pas seulement le volume.

## 3. Forme et adaptatif

- Forme A A′ B A″ d'au moins 32 mesures ; une boucle de 16 mesures lasse vite.
- Stems : `ambience` (identité, tonalité), `melody` (avec parcimonie), `tension`, `combat` (énergie). La tension
  ajoute, elle ne remplace pas. Palette de 3 à 5 timbres au plus par morceau ; composer les stems en solo, puis
  ensemble, et vérifier les collisions de fréquences.
- Peu de changements : des déclencheurs aux moments forts, pas à chaque action.

## 4. Grammaire d'un effet sonore

1. **Attaque / corps / queue** : impact immédiat lisible, texture de la matière, décroissance courte si le jeu est rapide.
2. **Matière** : eau, boue, bois, feuille, pierre, sable… La même action sonne différemment sur chaque matière.
3. **Variantes** : au moins 3 pour les gestes fréquents ; pas de transposition extrême.
4. **Télégraphe** : distinctif dans le spectre (aigu contre grave, vérifié au spectrogramme), jamais seul (un signal
   visuel lui répond) ; la préparation ne sonne pas comme l'impact.
5. **Crête par rôle** : impact −1 à −4 dB, interaction −6 à −10 dB.

## 5. Fabriquer dans Sound Forge (pièges appris)

Sound Forge est un outil local de Florent (MCP `sound-forge`) : sur une autre machine, utiliser un autre outil et
garder ces règles.
- **Écrire la partition en script** (Python, scratchpad) puis la passer à `render_music` : durées exactes, harmonie
  vérifiable, motifs transposés (`patterns` + `play` avec `transpose`). Un motif transposé par accord évite la tierce
  (racine, quinte, octave) sauf si toutes les grilles ont le même mode.
- **Vérifier l'harmonie note à note** avant le rendu : chaque note longue contre l'accord du moment.
- **La normalisation est commune à tous les stems** (`peak_db` vise la crête du mélange) : un stem trop fort fait
  baisser les autres. Repères mesurés (RMS) : mélodie ≈ −22 dB, ambiance ≈ −32 dB, combat ≈ −34 dB.
- Les instruments échantillonnés ont des niveaux très différents : toujours mesurer après rendu (`analyze_sound`).
- `render_music` ne se rejoue pas depuis sa recette : renvoyer la partition entière.
- `render_sound` avec 2 à 5 variantes pour un son fréquent ; `compare_sounds` vérifie qu'un effet ne se fait pas
  masquer par la musique.
- Faire écouter : `open_app` puis `open_sound` ; pour la musique, donner le chemin du mix.

## 5 bis. Fabriquer avec ElevenLabs (effets et musique)

Florent a jugé les variantes de Sound Forge « pas géniales » (synthèse sinus et bruit filtré, 0,08 à 0,4 s) et a
demandé le 6 décembre 2026 de **refaire tous les effets avec ElevenLabs**, en direction « cartoon organique » (vraies
matières du jardin, un peu exagérées), puis, après l'essai (« c'est vraiment mieux »), « un peu plus cartoon, style
Rayman un peu ». Le nom du jeu n'entre pas dans les prompts : on en écrit les traits (springy, rubbery, bouncy,
bloop, boing, plucks qui montent). Outils : `Tools/sons/` (`prompts_sons.py`, `genere_sons.py`, `decoupe_sons.py`,
`page_ecoute.py`, avec cases « garder » et copie de la sélection) ; prises hors du dépôt dans
`~/GameAssets/sfx/elevenlabs/`, chacune notée dans `journal.jsonl`.
- **Coût mesuré** : **10 crédits par seconde** avec `eleven_text_to_sound_v3` (96 crédits pour 9,6 s, puis 1 289 pour
  les 83 prises des 19 sons, 128,9 s). La documentation annonce 40/s. `genere_sons.py --devis` chiffre sans appel ;
  il ne fait que les prises manquantes pour le prompt actuel (une relance ne repaie rien), `--encore N` en ajoute.
  **Le solde (`/v1/user/subscription`) ne bouge qu'après quelques minutes** : relu juste après, il affichait 0, puis
  1 140 au lieu de 1 289.
- Formule Starter de Florent (40 000 crédits par mois, sans hors-forfait) : `wav_48000` passe ; le WAV 44,1 kHz est
  réservé à la formule Pro, le MP3 192 kbit/s à Creator. `eleven_text_to_sound_v2` est retiré le 1ᵉʳ mars 2027.
- **Pas et brasses** : une seule prise de 4 s (« about eight steps, evenly spaced ») coupée par
  `decoupe_sons.py` donne 5 à 10 pas cohérents pour 40 crédits, au lieu de 5 prises de 0,5 s minimum. Les pas dans
  l'herbe sortent très faibles (crête −27 dB) : niveau à refaire à l'intégration. **La nage ne suit pas** « about six
  strokes, evenly spaced » : ElevenLabs rend des salves de clapotis d'environ 1 s séparées de silence ; chaque salve
  est une brasse, coupée par `--duree-max 1.2 --ecart-min 1.0` (3 brasses pour 2 prises de 5 s).
- **Écouter à niveau égal** : `page_ecoute.py` ramène anciens et nouveaux sons à la même crête, sinon le plus fort
  paraît toujours le meilleur.
- Licence de la **musique** ElevenLabs en Starter : « usage individuel », usage commercial sauf « Studio Games »
  (conditions du 9 octobre 2026) ; signalée à Florent, qui a fait générer quand même (6 décembre 2026) : à faire
  trancher avant de sortir le jeu.
- **Musique** (`Tools/sons/musiques.py` pour les plans, `genere_musique.py`) : **750 crédits par minute** mesurés
  (5 578 pour 12 prises, 446 s, le 6 décembre 2026). Un plan par sections avec `respect_sections_durations` rend la
  durée **exacte** (67,19 s demandées, 67,19 s rendues) et le tempo (99,9 / 112,1 / 132,2 BPM pour 100 / 112 / 132).
  `tempo.mjs` a lu 89 BPM sur une prise à 132 (il s'accroche aux 2/3 quand la rythmique est en triolets) : en cas
  d'écart, recompter par autocorrélation du flux spectral et regarder les 3 premiers pics, pas le premier seul
  (sonde du 8 décembre 2026). **« Fade out » et « final chord » en négatif ne
  suffisent pas** : toutes les prises longues finissent par 2 à 4 s de déclin ; la boucle se coupe à la dernière
  mesure pleine, à l'intégration. Mesurer chaque prise par `node engine/tempo.mjs` (drawn-by-code) : BPM, premier
  temps, niveau par demi-seconde (les creux sous −30 dB au milieu sont des arrêts ou des trous, à écouter).
- **Dans le jeu** (8 décembre 2026) : `integre_sons.py` (effets choisis → WAV mono 48 kHz, 5 pas triés dans les
  coupes d'une prise, catalogue `Froggy_Sons_ElevenLabs`) et `boucles_musique.py` (intro + boucle, jingles, réglages) ;
  la sélection vit dans `~/GameAssets/sfx/elevenlabs/selection_florent.json`. Branchement : skill `son-integration`.
- **Voix sur mesure** (12 décembre 2026, commentateur de Froggy, `Tools/sons/genere_voix.py`) : la création d'une voix
  (`/v1/text-to-voice/design`, `eleven_ttv_v3`) rend trois candidates qui disent un texte au choix (100 caractères au
  moins). Y mettre **toutes les phrases du jeu**, une par paragraphe : chaque candidate est déjà le jeu complet, découpé
  aux silences par `voix_annonceur.py`. Coût mesuré : 166 crédits pour 166 caractères, les trois candidates comprises. Les
  balises (`[pause]`) se paient au caractère. Garder la voix pour de futures phrases (`--garder N`) demande une place
  libre sur le compte (10 voix créées au plus, « voice_limit_reached » sinon) ; l'enregistrer dès le choix fait.
- **Le filtre d'ElevenLabs** a bloqué (403, « blocked_generation », raison non dite) une grenouille « tiny, cute, squeaky,
  giggling » ; la même idée écrite « an adult male comedian performing a cartoon frog in falsetto » est passée.
- **Vérifier des paroles sans les entendre** : la reconnaissance vocale de macOS 26 (`SpeechTranscriber`, hors ligne, gratuite)
  relit chaque phrase coupée ; « gobelin » entendu « gobelet » désignait la voix la moins claire. Une prise d'effet de 0,5 s
  peut sortir muette (crête −74 dB) : mesurer avant de monter.
- Avant de payer une prise : chercher dans la banque de drawn-by-code (`node assets/bank.mjs find "…"` dans
  `~/Dev/LOCAL/InstagramAnimate/drawn-by-code`), faite avec le même compte.

## 6. Formats et noms

- Travail : WAV 16 bits ; stems stéréo, effets de proximité mono s'ils sont spatialisés. Jeu : musique et ambiances en
  OGG, effets courts en WAV. Garder un master non compressé.
- `mus_<arene>_<etat>_stem_<nom>_v01.wav`, `sfx_<source>_<action>_<matiere>_<variante>.wav`. Une nouvelle version garde
  son suffixe (`_v02`) et ne remplace l'ancienne qu'après écoute.
- Un manifeste par groupe de stems : BPM, tonalité, durée en échantillons, niveaux, déclencheurs, versions.
- **OGG** (Froggy, 19 novembre 2026, musique P6-08) : le `ffmpeg` de Homebrew n'a pas `libvorbis` (« Unknown encoder ») ;
  `oggenc -q 6` le remplace et garde le nombre d'échantillons exact (3 024 000 pour chaque couche du jardin, comme les
  WAV). Le vérifier après encodage : `ffmpeg -i x.ogg -f s16le -ac 1 - | wc -c` divisé par 2. À l'import dans Unity :
  `normalize: 0` (sinon l'équilibre entre stems casse), couches lues ensemble en `CompressedInMemory` (départ à
  l'échantillon par `PlayScheduled`), thème long seul en `Streaming`.
- **Dosage en partie** : le volume de base de la musique sous les effets, la couche de tension et les jingles se
  règlent dans `ReglagesMusique` ; la partition de Froggy est `Tools/musique/froggy_musique.py` (sortie : un JSON par
  morceau, à passer à `render_music`).
