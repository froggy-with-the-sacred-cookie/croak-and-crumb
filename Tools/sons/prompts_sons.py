"""Prompts ElevenLabs des effets sonores de Froggy.

Direction : « cartoon organique » (Florent, 06/12/2026), puis « un peu plus cartoon, style Rayman un peu » après le
lot d'essai. Le nom d'un jeu n'entre jamais dans un prompt (on n'imite pas une œuvre identifiable, et le modèle suit
mieux une description) : on en écrit les traits. Rebondissant, caoutchouteux, élastique (« springy, rubbery,
bouncy »), aigus qui montent, petits « bloop » et « boing », pincements joyeux, gags appuyés, sur les vraies matières
du jardin japonais (bois, pierre, gravier, eau, nénuphar).

Les prompts sont en anglais, en phrases : le son, sa matière, sa forme (attaque, corps, queue), puis « close, dry »
(le jeu ajoute la spatialisation et l'espace), et « no voice, no music » quand le modèle pourrait en ajouter.
Les noms reprennent ceux des sons du jeu sans « sfx_ » (sfx_objet_gel_eclair → objet_gel_eclair).

Chaque entrée :
  texte     le prompt
  duree     secondes par prise (0,5 à 30 ; v3 coûte 10 crédits par seconde, mesuré le 06/12/2026)
  prises    nombre de prises à générer d'un coup (plus que de variantes gardées : on choisit à l'écoute)
  evenement IdSon du jeu qu'il remplacera (Assets/Froggy/Scripts/Audio/CatalogueSons.cs)
  decoupe   True si la prise contient plusieurs sons à couper un par un (pas, brasses)
  boucle    True pour une prise qui se répète sans couture (paramètre loop d'ElevenLabs, géré par v3)
"""

_PAS = ("Cute cartoon footsteps of a little rubbery frog {sol}, evenly spaced, about eight steps, bouncy platformer "
        "style, close, dry, no background, no music")

SONS = {
    # --- Froggy -------------------------------------------------------------------------------------------------
    "froggy_pas_herbe": {
        "texte": _PAS.format(sol="pattering on soft grass: light squishy springy steps with a tiny grassy swish each"),
        "duree": 4.0, "prises": 2, "evenement": "PasHerbe", "decoupe": True,
    },
    "froggy_pas_gravier": {
        "texte": _PAS.format(sol="pattering on loose gravel: light crunchy pebble steps with a tiny rubbery bounce each"),
        "duree": 4.0, "prises": 2, "evenement": "PasGravier", "decoupe": True,
    },
    "froggy_pas_pierre": {
        "texte": _PAS.format(sol="pattering on smooth flat stone: light tappy steps, a small wet slap of frog feet on "
                                 "stone each"),
        "duree": 4.0, "prises": 2, "evenement": "PasPierre", "decoupe": True,
    },
    "froggy_pas_bois": {
        "texte": _PAS.format(sol="pattering on a wooden bridge: light hollow plucky wooden taps with a tiny rubbery "
                                 "bounce each"),
        "duree": 4.0, "prises": 2, "evenement": "PasBois", "decoupe": True,
    },
    "froggy_pas_nenuphar": {
        "texte": _PAS.format(sol="hopping across floating lily pads: soft wet squishy steps with a gentle wobbly leaf "
                                 "boing and a tiny water slosh each"),
        "duree": 4.0, "prises": 2, "evenement": "PasNenuphar", "decoupe": True,
    },
    "froggy_saut": {
        "texte": "A cartoon frog jumping: a quick rubbery springy boing upward with a short bright rising whoop, "
                 "bouncy platformer jump sound, playful, close, dry, no voice, no music",
        "duree": 0.6, "prises": 6, "evenement": "Saut",
    },
    "froggy_atterrissage": {
        "texte": "A cartoon frog landing on the ground: a soft squishy rubbery plop with a tiny springy wobble, bouncy "
                 "platformer landing, close, dry, no voice, no music",
        "duree": 0.5, "prises": 6, "evenement": "Atterrissage",
    },
    "froggy_plouf": {
        "texte": "A cartoon frog diving into a pond: a bright bubbly bloop followed by a playful water splash and a few "
                 "tiny bubbles, bouncy platformer style, close, dry, no music",
        "duree": 1.2, "prises": 5, "evenement": "Plouf",
    },
    "froggy_nage": {
        "texte": "A cartoon frog swimming in a pond: playful paddling strokes, each a soft bubbly water swish with a "
                 "tiny bloop, evenly spaced, about six strokes, close, dry, no background, no music",
        "duree": 5.0, "prises": 2, "evenement": "Nage", "decoupe": True,
    },
    # --- Torgnole -----------------------------------------------------------------------------------------------
    "torgnole_elan": {
        "texte": "A quick cartoon slap wind-up: a short rubbery stretch followed by a fast swishy whoosh, comical, "
                 "close, dry, no voice, no music",
        "duree": 0.5, "prises": 6, "evenement": "TorgnoleElan",
    },
    "torgnole_impact": {
        "texte": "A big comical cartoon slap: a wet rubbery smack with a springy wobble afterwards, funny and punchy, "
                 "close, dry, no voice, no music",
        "duree": 0.6, "prises": 6, "evenement": "TorgnoleImpact",
    },
    # --- Cookies ------------------------------------------------------------------------------------------------
    "cookie_ramasse": {
        "texte": "Picking up a cookie in a cartoon platformer: a crisp little biscuit crunch followed by a bright "
                 "bouncy two-note pluck rising up, cheerful and rewarding, close, dry, no voice",
        "duree": 0.8, "prises": 6, "evenement": "CookieRamasse",
    },
    "cookie_lache": {
        "texte": "Dropping cookies in a cartoon game: a few biscuits bouncing and tumbling on the ground with little "
                 "crumbly taps, ending in a short falling cartoon pluck, comical, close, dry, no voice",
        "duree": 0.9, "prises": 6, "evenement": "CookieLache",
    },
    "cookie_sacre_ramasse": {
        "texte": "Grabbing a sacred golden cookie in a cartoon platformer: a crisp biscuit crunch followed by a bright "
                 "triumphant magical sparkle fanfare of rising plucks and chimes, joyful, close, dry, no voice",
        "duree": 2.0, "prises": 5, "evenement": "CookieSacreRamasse",
    },
    # --- Objets -------------------------------------------------------------------------------------------------
    "boite_mystere_ouverture": {
        "texte": "Opening a cartoon mystery box: a wooden lid popping open with a springy boing, followed by a quick "
                 "bright magical sparkle swirl, playful surprise, close, dry, no voice, no music",
        "duree": 1.2, "prises": 5, "evenement": "BoiteMystereOuverture",
    },
    "objet_gel_eclair": {
        "texte": "A cartoon ice blast: a quick zappy whoosh that freezes into crackling ice crystals with a glassy "
                 "chime, comical and bright, close, dry, no voice, no music",
        "duree": 1.2, "prises": 5, "evenement": "GelEclair",
    },
    "objet_super_croassement": {
        "texte": "A giant cartoon frog croak: a short rubbery throat inflating sound building up, then a huge booming "
                 "comical ribbit that bursts out like a shockwave, close, dry, no music",
        "duree": 1.8, "prises": 5, "evenement": "SuperCroassement",
    },
    "objet_camouflage_cameleon": {
        "texte": "A cartoon creature turning invisible: a shimmering wobbly swirl that fades away with a soft magical "
                 "sparkle and a tiny pop, playful, close, dry, no voice, no music",
        "duree": 1.2, "prises": 5, "evenement": "CamouflageCameleon",
    },
    # --- Gobelin (kappa) ----------------------------------------------------------------------------------------
    "gobelin_arrivee": {
        "texte": "A mischievous little water goblin bursting out of a pond in a cartoon game: a big bubbly splash, a "
                 "single taiko drum hit, and a short cheeky giggle, playful and a bit sneaky, close, no music",
        "duree": 2.5, "prises": 5, "evenement": "GobelinArrivee",
    },
    # --- Écran de fin : la barre d'XP (Florent, 10/12/2026) ; ce ne sont pas des IdSon, mais deux clips de
    # ReglagesMusique (monteeXp en boucle pendant que la barre monte, niveauGagne à chaque niveau passé) ---------
    "xp_montee": {
        "texte": "Cartoon game reward counter filling up: a quick steady stream of tiny bubbly water bloops and soft "
                 "wooden marimba ticks, bright, cheerful and bouncy, constant energy without a start or an end, "
                 "close, dry, no voice",
        "duree": 2.0, "prises": 3, "evenement": "ReglagesMusique.monteeXp", "boucle": True,
    },
    "xp_niveau_gagne": {
        "texte": "Cartoon game level up: a springy rubbery boing, then a quick rising three-note wooden marimba "
                 "flourish that lands on a sparkly bubble pop, joyful and triumphant, short, close, dry, no voice",
        "duree": 1.5, "prises": 3, "evenement": "ReglagesMusique.niveauGagne",
    },
    # --- Météo (Florent, 12/12/2026) : des ambiances, pas des IdSon. Deux annonces qui ne se confondent pas (grave et
    # humide contre aigu et glacé), une nappe en boucle par événement, et les gouttes proches des premières secondes --
    "meteo_pluie_annonce": {
        "texte": "A tropical shower is about to start in a cartoon garden: a soft round distant rumble of thunder, warm "
                 "and friendly, not scary, then a few fat raindrops plopping on big leaves, no voice, no music",
        "duree": 3.0, "prises": 3, "evenement": "Météo : annonce de la pluie",
    },
    "meteo_pluie_gouttes": {
        "texte": "Fat tropical raindrops landing one by one on big lily pads and in a small pond, close: round rubbery "
                 "plops, bloops and leafy taps, irregular and playful, steady density without a start or an end, no "
                 "thunder, no voice, no music",
        "duree": 12.0, "prises": 2, "evenement": "Météo : gouttes proches", "boucle": True,
    },
    "meteo_pluie": {
        "texte": "Heavy warm tropical rain pouring steadily on a lush garden with a pond, big leaves and grass: a dense, "
                 "soft and round rain bed, lively and not harsh, constant level without a start or an end, no thunder, "
                 "no birds, no voice, no music",
        "duree": 20.0, "prises": 2, "evenement": "Météo : nappe de pluie", "boucle": True,
    },
    "meteo_neige_annonce": {
        "texte": "Snow is about to fall in a cartoon garden: a light airy gust of cold wind with delicate icy glass "
                 "sparkles twinkling downward, soft and magical, no voice, no melody",
        "duree": 2.5, "prises": 3, "evenement": "Météo : annonce de la neige",
    },
    "meteo_neige": {
        "texte": "Quiet snowfall ambience in a winter garden: a soft muffled cold breeze, hushed and cozy, with rare tiny "
                 "icy twinkles, constant level without a start or an end, no howling, no birds, no voice, no music",
        "duree": 20.0, "prises": 2, "evenement": "Météo : nappe de neige", "boucle": True,
    },
    # --- Départ de la partie (12/12/2026) : trois notes sur 3, 2, 1, puis une plus haute et plus longue ---------------
    "depart_note": {
        "texte": "One single short bright note hit on a hollow bamboo tube with a tiny rubbery frog-like bloop, game "
                 "countdown tick, clean pitch, close, dry, no voice, no music",
        "duree": 0.5, "prises": 2, "evenement": "Annonceur (3, 2, 1)",
    },
    "depart_partez": {
        "texte": "One single long bright high note hit on a bamboo chime with a small gong shimmer, joyful game start "
                 "signal, clean high pitch, rings out, close, dry, no voice, no music",
        "duree": 1.4, "prises": 2, "evenement": "Annonceur (Partez !)",
    },
}
