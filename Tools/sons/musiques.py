"""Plans des musiques de Froggy pour ElevenLabs Music (POST /v1/music, plan de composition par sections).

Demande de Florent du 06/12/2026 : refaire aussi les musiques avec ElevenLabs. On garde l'identité du thème A
choisi le 19/11 (« Jardin malicieux » : ré pentatonique, flûte, koto, pizzicati, marimba, bois ; le rythme du saut :
appel, envol, réception) et on la pousse vers le cartoon, comme les effets. Le jardin ne vient plus en 4 couches
synchronisées (ElevenLabs ne les fait pas) mais en deux morceaux : la partie, puis une version pressée pour la
dernière minute (comme Glouton), enchaînée sur la mesure.

Leçons de drawn-by-code (skill sound, novembre 2026) : un plan par sections tient le tempo, pas l'emplacement exact
des sections (mesurer) ; une section de moins de 3 s est refusée (422) ; décrire le son seulement (genre,
instruments, tempo, production), pas d'histoire ; nommer les instruments, et ce qu'on ne veut pas.

Chaque entrée : prises, et la requête envoyée telle quelle (composition_plan + respect_sections_durations).
"""

_STYLES = ["whimsical cartoon platformer game music", "playful and bouncy", "Japanese garden colour",
           "koto", "shakuhachi flute", "pizzicato strings", "marimba", "woodblocks", "D major pentatonic",
           "instrumental", "bright clean mix"]
_SANS = ["vocals", "singing", "choir", "EDM", "trap", "dubstep", "distorted guitar", "heavy drum kit",
         "epic trailer", "dark", "sad", "lo-fi hiss"]


def _section(nom, secondes, styles, sans=()):
    return {"section_name": nom, "duration_ms": int(secondes * 1000), "positive_local_styles": list(styles),
            "negative_local_styles": list(sans), "lines": []}


def _plan(globaux, sans, sections):
    return {"composition_plan": {"positive_global_styles": _STYLES + globaux, "negative_global_styles": _SANS + sans,
                                 "sections": sections},
            "respect_sections_durations": True}


MUSIQUES = {
    # 28 mesures à 100 BPM = 67,2 s ; boucle : ni fondu ni accord final.
    "mus_menu": {
        "role": "Menu principal et salon, en boucle",
        "prises": 2,
        "requete": _plan(["100 bpm", "relaxed and inviting", "light and airy"], ["fade out", "final chord"], [
            _section("intro", 9.6, ["koto arpeggio and soft marimba", "gentle start"]),
            _section("theme", 19.2, ["bouncy shakuhachi melody", "pizzicato bass", "light woodblocks"]),
            _section("answer", 19.2, ["marimba answers the flute", "playful call and response", "a little busier"]),
            _section("theme again", 19.2, ["the melody returns", "warm koto chords", "ends mid-phrase ready to loop"],
                     ["ending", "slowing down"]),
        ]),
    },
    # 40 mesures à 112 BPM = 85,7 s ; A A' B A'' pour ne pas lasser en 3 minutes.
    "mus_jardin_partie": {
        "role": "Partie dans le jardin, en boucle jusqu'à la dernière minute",
        "prises": 2,
        "requete": _plan(["112 bpm", "energetic and mischievous", "springy hopping rhythm"],
                         ["fade out", "final chord", "slow"], [
            _section("A", 21.4, ["catchy shakuhachi and marimba theme", "bouncy pizzicato bass", "woodblock groove"]),
            _section("A variation", 21.4, ["same theme an octave higher", "koto counter-melody", "small taiko accents"]),
            _section("B", 21.4, ["new section", "playful staccato strings", "marimba runs", "cheeky and sneaky"]),
            _section("A return", 21.5, ["the theme returns, full", "ends mid-phrase ready to loop"],
                     ["ending", "slowing down"]),
        ]),
    },
    # Version pressée : même tonalité, plus rapide ; 32 mesures à 132 BPM = 58,2 s.
    "mus_jardin_derniere_minute": {
        "role": "Dernière minute de la partie (le gobelin arrive), en boucle",
        "prises": 2,
        "requete": _plan(["132 bpm", "urgent and exciting", "racing against time", "driving rhythm"],
                         ["fade out", "final chord", "calm"], [
            _section("rush", 14.5, ["fast driving taiko and woodblocks", "staccato pizzicato ostinato"]),
            _section("theme in a hurry", 14.5, ["the shakuhachi theme played fast", "marimba sixteenths"]),
            _section("climb", 14.6, ["rising tension", "koto tremolo", "taiko rolls"]),
            _section("rush again", 14.6, ["full energy", "ends mid-phrase ready to loop"], ["ending"]),
        ]),
    },
    "mus_victoire": {
        "role": "Jingle de victoire, une fois",
        "prises": 3,
        "requete": _plan(["triumphant short jingle", "cartoon fanfare"], ["loop", "fade in"], [
            _section("fanfare", 4.0, ["koto glissando up", "shakuhachi trill", "one taiko hit",
                                     "bright resolving D major chord that rings"]),
        ]),
    },
    "mus_defaite": {
        "role": "Jingle de défaite, une fois",
        "prises": 3,
        "requete": _plan(["short comical jingle", "gentle cartoon disappointment"], ["loop", "fade in", "tragic"], [
            _section("womp", 4.0, ["descending plucked koto notes", "a bending shakuhachi sigh",
                                  "ends on a soft funny unresolved chord"]),
        ]),
    },
}
