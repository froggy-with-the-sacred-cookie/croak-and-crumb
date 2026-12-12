"""Monte les sons de l'annonceur (12 décembre 2026) : la voix du commentateur et le signal de départ -> OGG du jeu, dans
Assets/Froggy/Audio/Annonceur/. Gratuit : il ne lit que des prises déjà faites (genere_voix.py, genere_sons.py).

    python3 Tools/sons/voix_annonceur.py              # la voix choisie (VOIX), refait les OGG (les .meta restent)
    python3 Tools/sons/voix_annonceur.py --voix rainette_02   # essayer une autre candidate dans le jeu
    python3 Tools/sons/voix_annonceur.py --ecoute     # en plus, une page pour comparer les voix (Captures/annonceur/)

COUPES donne, par candidate, où couper entre deux phrases (au milieu des silences mesurés). Le signal de départ est monté
ici : la même note de bambou trois fois, puis la même à l'octave, tenue par le carillon et une résonance.
"""
import base64
import math
import subprocess
import sys
import tempfile
import uuid
import wave
from array import array
from pathlib import Path

from genere_voix import PHRASES
from sons_meteo import FREQ, META, PRISES, RACINE, lire, sonie

SORTIE = RACINE / "Assets" / "Froggy" / "Audio" / "Annonceur"
ECOUTE = RACINE / "Captures" / "annonceur"
VOIX = "rainette_01"   # la candidate jouée dans le jeu, choisie par Florent (« très cool ») : <personnage>_<prise>
COUPES = {
    "crapaud_01": [0, 2.08, 5.01, 7.98, 10.56, 14.10, None],
    "crapaud_02": [0, 2.25, 5.04, 7.71, 10.47, 13.82, None],
    "crapaud_03": [0, 3.09, 6.48, 9.64, 12.60, 16.53, None],
    "rainette_01": [0, 3.31, 7.21, 9.84, 12.85, 16.60, None],
    "rainette_02": [0, 3.45, 7.05, 9.21, 11.92, 14.84, None],
    "rainette_03": [0, 4.22, 8.52, 10.84, 13.98, 17.81, None],
    "animateur_01": [0, 3.86, 8.11, 10.73, 13.46, 16.70, None],
    "animateur_02": [0, 4.36, 7.99, 10.24, 12.71, 16.31, None],
    "animateur_03": [0, 3.96, 8.11, 10.45, 13.15, 16.58, None],
}
A_ECOUTER = ["rainette_01", "rainette_02", "rainette_03", "animateur_01", "animateur_02", "animateur_03", "crapaud_01"]
SONIE_VOIX, SONIE_NOTE, SONIE_PARTEZ = -16, -18, -15
LA = 330.0        # la hauteur de la note, en Hz ; « Partez ! » est une octave au-dessus


def ecrire_wav(f, x):
    with wave.open(str(f), "wb") as w:
        w.setnchannels(1), w.setsampwidth(2), w.setframerate(FREQ)
        w.writeframes(array("h", (int(max(-1, min(1, v)) * 32767) for v in x)).tobytes())


def rogner(x, seuil=0.008, avant=0.03, apres=0.12):
    """Enlève le silence des deux bouts, avec un petit fondu pour ne pas cliquer."""
    fort = [i for i, v in enumerate(x) if abs(v) > seuil]
    a, b = max(0, fort[0] - int(avant * FREQ)), min(len(x), fort[-1] + int(apres * FREQ))
    x = list(x[a:b])
    n = int(0.008 * FREQ)
    for i in range(min(n, len(x) // 2)):
        x[i] *= i / n
        x[-1 - i] *= i / n
    return x


def hauteur(x, rapport):
    """Joue plus vite (plus aigu, plus court) : lecture à un autre pas, interpolée."""
    n = int((len(x) - 1) / rapport)
    return [x[int(i * rapport)] * (1 - i * rapport % 1) + x[int(i * rapport) + 1] * (i * rapport % 1) for i in range(n)]


def resonance(freq, duree, force, chute):
    """Une lame qu'on frappe : le son fondamental et deux partiels qui s'éteignent plus vite."""
    n = int(duree * FREQ)
    fin = int(0.05 * FREQ)
    return [force * min(1, i / (0.004 * FREQ)) * min(1, (n - i) / fin) * sum(
        a * math.sin(2 * math.pi * freq * m * i / FREQ) * math.exp(-i / FREQ * m ** .7 / chute)
        for m, a in ((1, 1), (2, .35), (3.9, .18))) for i in range(n)]


def melanger(*pistes):
    x = [0.0] * max(len(p) for p in pistes)
    for p in pistes:
        for i, v in enumerate(p):
            x[i] += v
    m = max(abs(v) for v in x)
    return [v * .8 / m for v in x]


def signal_de_depart():
    note = rogner(lire(PRISES / "depart_note" / "depart_note_02.wav"), avant=0, apres=.03)       # 248 Hz
    carillon = rogner(lire(PRISES / "depart_partez" / "depart_partez_01.wav"), avant=0, apres=.1)  # 984 Hz
    cn, cc = max(map(abs, note)), max(map(abs, carillon))
    note, carillon = [v / cn for v in note], [v / cc for v in carillon]
    bip = melanger([.9 * v for v in hauteur(note, LA / 248)], resonance(LA, .32, .5, .09))
    partez = melanger([.8 * v for v in hauteur(note, 2 * LA / 248)], [.45 * v for v in hauteur(carillon, 4 * LA / 984)],
                      resonance(2 * LA, 1.25, .6, .42), resonance(2 * LA * 1.004, 1.25, .3, .5))
    return bip, partez


def encoder(x, vise, nom, temp, dossier=SORTIE):
    brut, wav = Path(temp) / f"{nom}_brut.wav", Path(temp) / f"{nom}.wav"
    ecrire_wav(brut, x)
    # la mesure de sonie demande plus de 0,4 s : les sons courts se mesurent répétés
    court = len(x) < FREQ * 1.5
    mesure = Path(temp) / f"{nom}_mesure.wav"

    def mesurer(source):
        if not court:
            return sonie(source)
        ecrire_wav(mesure, list(lire(source)) * (int(FREQ * 2 / len(x)) + 1))
        return sonie(mesure)

    gain = vise - mesurer(brut)[0]
    for _ in range(4):
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", str(brut), "-af",
                        f"volume={gain:.2f}dB,alimiter=limit=0.84:attack=2:release=60:level=false:latency=true",
                        "-ar", str(FREQ), "-c:a", "pcm_s16le", str(wav)], check=True)
        obtenu, crete = mesurer(wav)
        if abs(obtenu - vise) < .4:
            break
        gain += vise - obtenu
    dossier.mkdir(parents=True, exist_ok=True)
    ogg = dossier / f"{nom}.ogg"
    subprocess.run(["oggenc", "-Q", "-q", "6", "-o", str(ogg), str(wav)], check=True)
    print(f"{nom:28s} {len(x) / FREQ:5.2f} s, {obtenu:6.1f} LUFS, crête {crete:5.1f} dB")
    return ogg


def phrases(voix):
    x = lire(PRISES / f"voix_{voix[:-3]}" / f"voix_{voix}.wav")
    c = [int(t * FREQ) if t is not None else len(x) for t in COUPES[voix]]
    return {nom: rogner(x[c[i]:c[i + 1]]) for i, (nom, _) in enumerate(PHRASES)}


def main(args):
    voix = args[args.index("--voix") + 1] if "--voix" in args else VOIX
    with tempfile.TemporaryDirectory() as temp:
        bip, partez = signal_de_depart()
        oggs = [encoder(bip, SONIE_NOTE, "sfx_depart_note", temp), encoder(partez, SONIE_PARTEZ, "sfx_depart_partez", temp)]
        oggs += [encoder(x, SONIE_VOIX, f"voix_{nom}", temp) for nom, x in phrases(voix).items()]
        for ogg in oggs:
            meta = ogg.with_suffix(".ogg.meta")
            if not meta.exists():
                meta.write_text(META.format(guid=uuid.uuid4().hex, charge=0))
        if "--ecoute" in args:
            silence = [0.0] * FREQ
            b = (bip + silence)[:FREQ]
            encoder(b * 3 + partez, -18, "depart_complet", temp, ECOUTE)
            for v in A_ECOUTER:
                for nom, x in phrases(v).items():
                    encoder(x, SONIE_VOIX, f"{v}_{nom}", temp, ECOUTE)
            page(ECOUTE)


def page(d):
    def son(f):
        return f'<audio controls preload="none" src="data:audio/ogg;base64,{base64.b64encode((d / f).read_bytes()).decode()}"></audio>'
    noms = {"rainette": "Rainette", "animateur": "Animateur", "crapaud": "Crapaud"}
    blocs = "".join(f"<section><h2>{noms[v[:-3]]} {int(v[-2:])}</h2>" + "".join(
        f"<p><span>{n.capitalize()}</span>{son(f'{v}_{n}.ogg')}</p>" for n, _ in PHRASES) + "</section>" for v in A_ECOUTER)
    phrases_dites = "".join(f"<li>{n.capitalize()} : « {t} »</li>" for n, t in PHRASES)
    (d / "ecoute.html").write_text(f"""<!DOCTYPE html><html lang="fr"><meta charset="utf-8"><title>Annonceur de Froggy</title>
<style>body{{font:16px system-ui;background:#14261f;color:#f4efdc;padding:24px;max-width:1200px;margin:auto}}
main{{display:grid;grid-template-columns:repeat(auto-fit,minmax(340px,1fr));gap:16px}}section{{background:#1d382d;border-radius:14px;padding:8px 18px}}
p{{display:flex;align-items:center;gap:10px;margin:8px 0}}span{{width:100px}}audio{{width:210px;height:36px}}h2{{color:#b8e34a}}</style>
<h1>La voix de l'annonceur</h1><ul>{phrases_dites}</ul><main>{blocs}</main>
<h1>Le départ : 3, 2, 1, Partez !</h1>{son("depart_complet.ogg")}</html>""", encoding="utf-8")
    print(f"page : {d / 'ecoute.html'}")


if __name__ == "__main__":
    main(sys.argv[1:])
