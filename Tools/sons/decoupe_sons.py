"""Coupe une prise qui contient plusieurs sons (pas, brasses) en un fichier par son.

    python3 Tools/sons/decoupe_sons.py ~/GameAssets/sfx/elevenlabs/froggy_pas_herbe/froggy_pas_herbe_01.wav
    python3 Tools/sons/decoupe_sons.py --duree-max 1.2 --ecart-min 1.0 ~/GameAssets/sfx/elevenlabs/froggy_nage/froggy_nage_01.wav

Les morceaux vont dans coupes/ à côté de la prise (<prise>_a.wav, _b…), jamais par-dessus. Un son commence quand
l'enveloppe (crête par fenêtre de 5 ms) passe au-dessus de la crête de la prise moins SEUIL_DB, au moins
ECART_MIN secondes après le précédent ; il finit au début du suivant ou après DUREE_MAX, sa queue coupée quand elle
tombe sous la crête moins QUEUE_DB, avec un court fondu. Les sons trop faibles pour se lire seuls sont écartés.
"""
import array
import subprocess
import sys
from pathlib import Path

FREQ = 48000
FENETRE = 240            # 5 ms
SEUIL_DB = 16            # début d'un son : crête de la prise − 16 dB
QUEUE_DB = 34            # fin de la queue : crête de la prise − 34 dB
ECART_MIN = 0.25         # deux sons à moins de 0,25 s = le même
AVANCE = 0.008           # on coupe 8 ms avant l'attaque
DUREE_MAX = 0.45
FONDU = 0.03
CRETE_MIN_DB = 10        # un son dont la crête est 10 dB sous la plus forte est écarté


def enveloppe(fichier):
    brut = subprocess.run(["ffmpeg", "-v", "error", "-i", str(fichier), "-ac", "1", "-ar", str(FREQ), "-f", "s16le", "-"],
                          capture_output=True, check=True).stdout
    ech = array.array("h", brut)
    return [max((abs(x) for x in ech[i:i + FENETRE]), default=0) for i in range(0, len(ech), FENETRE)], len(ech) / FREQ


def db(x, ref):
    import math
    return 20 * math.log10(max(x, 1) / ref)


def decoupe(fichier):
    env, duree = enveloppe(fichier)
    crete = max(env)
    pas_t = FENETRE / FREQ
    debuts = []
    for i, v in enumerate(env):
        if db(v, crete) > -SEUIL_DB and (i == 0 or db(env[i - 1], crete) <= -SEUIL_DB):
            t = i * pas_t
            if not debuts or t - debuts[-1] >= ECART_MIN:
                debuts.append(t)
    morceaux = []
    for k, t in enumerate(debuts):
        fin_max = min(t + DUREE_MAX, debuts[k + 1] - 0.01 if k + 1 < len(debuts) else duree)
        i0, i1 = int(t / pas_t), int(fin_max / pas_t)
        fin = fin_max
        for i in range(i1 - 1, i0, -1):  # la queue s'arrête là où elle retombe sous le seuil
            if db(env[i], crete) > -QUEUE_DB:
                fin = min(fin_max, (i + 2) * pas_t)
                break
        crete_morceau = max(env[i0:max(i1, i0 + 1)])
        if db(crete_morceau, crete) < -CRETE_MIN_DB:
            continue
        morceaux.append((max(0.0, t - AVANCE), fin))

    dossier = fichier.parent / "coupes"
    dossier.mkdir(exist_ok=True)
    for k, (a, b) in enumerate(morceaux):
        sortie = dossier / f"{fichier.stem}_{chr(97 + k)}.wav"
        if sortie.exists():
            print(f"existe déjà, gardé : {sortie.name}")
            continue
        subprocess.run(["ffmpeg", "-v", "error", "-n", "-i", str(fichier), "-af",
                        f"atrim={a:.4f}:{b:.4f},asetpts=PTS-STARTPTS,afade=t=out:st={max(0, b - a - FONDU):.4f}:d={FONDU}",
                        "-c:a", "pcm_s16le", str(sortie)], check=True)
        print(f"{sortie.name}  {a:.3f} → {b:.3f} s ({b - a:.2f} s)")
    return morceaux


if __name__ == "__main__":
    args = sys.argv[1:]
    # Une brasse est une salve d'environ 1 s, pas un pas : --duree-max 1.2 --ecart-min 1.0 (nage du 06/12/2026).
    if "--duree-max" in args:
        i = args.index("--duree-max")
        DUREE_MAX = float(args[i + 1])
        del args[i:i + 2]
    if "--ecart-min" in args:
        i = args.index("--ecart-min")
        ECART_MIN = float(args[i + 1])
        del args[i:i + 2]
    for f in args:
        print(f"== {f}")
        decoupe(Path(f).expanduser())
