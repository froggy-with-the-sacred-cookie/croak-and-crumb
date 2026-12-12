"""Monte les sons de l'interface « La peau » (12 décembre 2026) et les range dans les deux catalogues d'effets.

    /usr/bin/python3 Tools/sons/sons_menu.py              # écrit ce qui manque, remet les réglages des catalogues
    /usr/bin/python3 Tools/sons/sons_menu.py --remplacer  # refait aussi les WAV (les .meta et leurs GUID restent)

Rien n'est généré : tout vient de prises déjà payées (la banque drawn-by-code et les effets de Froggy choisis par
Florent). La matière est celle du jeu : une goutte au survol, un pas sur un nénuphar dans un bouton de caoutchouc au clic,
le plouf quand toute l'interface change de peau. MONTAGE dit quel morceau de quelle prise, à quelle hauteur ; CATALOGUE
dit à quel niveau. Pour changer un son : modifier sa ligne et relancer avec --remplacer. Demande numpy et ffmpeg.

Les niveaux : le clic porte la présence, le survol est bien plus bas (on en entend des dizaines par minute) et
le plus bas de tous est le cran d'un curseur. Repère mesuré : la musique du menu joue vers -19 LUFS ; sur 100 ms, le clic
arrive vers -18 dB et le survol vers -24. Les fichiers sont importés avec « normalize », donc seul le volume compte.
"""
import re
import subprocess
import sys
import uuid
import wave
from pathlib import Path

import numpy as np

RACINE = Path(__file__).resolve().parents[2]
AUDIO = RACINE / "Assets" / "Froggy" / "Audio"
SORTIE = AUDIO / "SonsMenu"
META_MODELE = AUDIO / "Sons" / "sfx_froggy_saut_01.wav.meta"
CATALOGUES = [AUDIO / "Froggy_Sons.asset", AUDIO / "Froggy_Sons_ElevenLabs.asset"]
BANQUE = Path.home() / "Dev" / "LOCAL" / "InstagramAnimate" / "drawn-by-code" / "assets" / "sfx"
JEU = AUDIO / "SonsElevenLabs"
FREQ = 48000

goutte, caoutchouc, pop = BANQUE / "water_drops.mp3", BANQUE / "button_click.mp3", BANQUE / "pop.mp3"
souffle, pieces, carillon, boing = (BANQUE / f"{n}.mp3" for n in ("whip_whoosh", "coins", "chime_ok", "boing"))
plouf, croa = JEU / "sfx_froggy_plouf_01.wav", JEU / "sfx_objet_super_croassement_01.wav"


def pas(n):
    return JEU / f"sfx_froggy_pas_nenuphar_0{n}.wav"


def c(prise, debut, duree, hauteur=1.0, gain=0.0, a=0.0, grave=None):
    """Une couche : ce morceau de la prise (s), joué à cette hauteur, ce gain (dB), à cet instant (s), coupé au-dessus de « grave » Hz."""
    return dict(prise=prise, debut=debut, duree=duree, hauteur=hauteur, gain=gain, a=a, grave=grave)


# nom : une liste de variantes, chacune une liste de couches
MONTAGE = {
    # une goutte dans l'eau, ronde et très courte
    "survol": [[c(goutte, .193, .075, .82, grave=4500)], [c(goutte, .656, .075, .80, grave=4500)],
               [c(goutte, 1.993, .07, .78, grave=4500)], [c(goutte, .193, .07, .74, grave=4500)]],
    # un gros bouton de caoutchouc, et dessous le « bloup » d'un pas sur un nénuphar
    "clic": [[c(caoutchouc, .045, .10, h), c(pas(n), 0, .12, .9 * h, -3)] for h, n in ((1, 1), (.95, 3), (1.05, 4), (.98, 5))],
    # le pop qui redescend : on revient
    "retour": [[c(pop, .10, .17, h, grave=5000)] for h in (1, .94, 1.06)],
    # la tache file d'un onglet à l'autre : un souffle, une goutte à l'arrivée
    "onglet": [[c(souffle, 0, .19, h, grave=3800), c(goutte, .656, .08, .82 * h, -4, .085, 5000)] for h in (1, .93, 1.07)],
    # la nouvelle peau recouvre l'écran : le plouf de Froggy
    "habit": [[c(plouf, 0, .62, h)] for h in (1, .94, 1.06)],
    # des pièces, puis deux notes de marimba
    "achat": [[c(pieces, 0, .42, h, -5, grave=9000), c(carillon, 0, .55, h, 0, .10)] for h in (1, .97, 1.03)],
    # un rebond sourd : non
    "refus": [[c(boing, 0, .26, h, grave=1600)] for h in (.85, .80, .90)],
    # un cran de curseur
    "curseur": [[c(goutte, d, .032, h, grave=5000)] for d, h in ((1.997, 1.0), (.197, 1.04), (.659, 1.02))],
    # on a touché la grenouille
    "croa": [[c(croa, .052, .42, 1)], [c(croa, .052, .40, 1.08)], [c(croa, .052, .46, .93)]],
}

# nom : (IdSon, volume, variation de hauteur, priorité, intervalle minimal en s, voix) ; l'ordre de CatalogueSons.cs
CATALOGUE = {
    "survol": (19, .32, .05, 200, .045, 2),
    "clic": (20, .75, .03, 150, .03, 3),
    "retour": (21, .28, .03, 150, .05, 2),
    "onglet": (22, .36, .03, 160, .06, 2),
    "habit": (23, .50, .02, 140, .2, 1),
    "achat": (24, .70, .01, 120, .3, 1),
    "refus": (25, .42, .03, 140, .15, 1),
    "curseur": (26, .16, .04, 210, .05, 1),
    "croa": (27, .60, .04, 150, .25, 1),
}


def lire(f):
    brut = subprocess.run(["ffmpeg", "-v", "error", "-i", str(f), "-ac", "1", "-ar", str(FREQ), "-f", "f32le", "-"],
                          capture_output=True, check=True).stdout
    return np.frombuffer(brut, dtype=np.float32).astype(np.float64)


def couche(k, prises):
    x = prises[k["prise"]]
    x = x[int(k["debut"] * FREQ):int((k["debut"] + k["duree"]) * FREQ)]
    n = int(len(x) / k["hauteur"])   # plus lent, donc plus grave
    x = np.interp(np.arange(n) * k["hauteur"], np.arange(len(x)), x)
    if k["grave"]:   # passe-bas doux, sans oscillation : un cosinus sur une demi-octave
        s, f = np.fft.rfft(x), np.fft.rfftfreq(n, 1 / FREQ)
        x = np.fft.irfft(s * np.clip(.5 + .5 * np.cos(np.pi * np.clip(np.log2(np.maximum(f, 1) / k["grave"]) * 2, 0, 1)), 0, 1), n)
    entree, sortie = int(.0015 * FREQ), int(min(.6 * n, .05 * FREQ))
    x[:entree] *= np.linspace(0, 1, entree)
    x[-sortie:] *= np.cos(np.linspace(0, np.pi / 2, sortie)) ** 2
    crete = np.abs(x).max() or 1.0
    return x / crete * 10 ** (k["gain"] / 20)


def monter(couches, prises):
    sons = [(int(k["a"] * FREQ), couche(k, prises)) for k in couches]
    y = np.zeros(max(a + len(x) for a, x in sons))
    for a, x in sons:
        y[a:a + len(x)] += x
    return y / np.abs(y).max() * 10 ** (-1 / 20)


def guid_de(meta):
    return re.search(r"guid: (\w+)", meta.read_text()).group(1)


def ecrire(f, y):
    with wave.open(str(f), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(FREQ)
        w.writeframes((np.clip(y, -1, 1) * 32767).round().astype("<i2").tobytes())


def main(args):
    remplacer = "--remplacer" in args
    SORTIE.mkdir(exist_ok=True)
    dossier = SORTIE.with_name(SORTIE.name + ".meta")
    if not dossier.exists():
        dossier.write_text(f"fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nfolderAsset: yes\nDefaultImporter:\n"
                           "  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
    prises = {k["prise"]: None for v in MONTAGE.values() for couches in v for k in couches}
    for p in prises:
        prises[p] = lire(p)

    blocs = {}
    for nom, variantes in MONTAGE.items():
        guids = []
        for i, couches in enumerate(variantes, 1):
            f = SORTIE / f"sfx_menu_{nom}_{i:02d}.wav"
            if remplacer or not f.exists():
                y = monter(couches, prises)
                ecrire(f, y)
                print(f"  {f.name:32} {len(y) / FREQ * 1000:4.0f} ms")
            meta = f.with_name(f.name + ".meta")
            if not meta.exists():
                meta.write_text(re.sub(r"guid: \w+", f"guid: {uuid.uuid4().hex}", META_MODELE.read_text(), count=1))
            guids.append(guid_de(meta))
        ident, volume, ecart, priorite, intervalle, voix = CATALOGUE[nom]
        blocs[ident] = (f"{ident}\n    variantes:" + "".join(f"\n    - {{fileID: 8300000, guid: {g}, type: 3}}" for g in guids)
                        + f"\n    volume: {volume:g}\n    variationHauteur: {ecart:g}\n    spatialisation: 0\n    priorite: {priorite}"
                          f"\n    intervalleMinimal: {intervalle:g}\n    maxVoix: {voix}\n")

    # les mêmes sons dans les deux catalogues : l'interface ne change pas de voix avec Froggy ▸ Sons d'avant
    for f in CATALOGUES:
        tete, *autres = f.read_text().rstrip("\n").split("\n  - id: ")
        gardes = [b for b in autres if int(b.split("\n", 1)[0]) not in blocs]
        f.write_text("\n  - id: ".join([tete, *gardes, *(b.rstrip("\n") for _, b in sorted(blocs.items()))]) + "\n")
        print(f"{f.relative_to(RACINE)} : {len(gardes)} effets de jeu, {len(blocs)} sons d'interface")


if __name__ == "__main__":
    main(sys.argv[1:])
