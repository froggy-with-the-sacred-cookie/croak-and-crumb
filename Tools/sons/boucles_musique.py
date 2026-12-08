"""Met les musiques ElevenLabs choisies dans le jeu : intro + boucle en mesures entières, jingles, réglages.

    uv run --with numpy python3 Tools/sons/boucles_musique.py              # analyse, écrit ce qui manque
    uv run --with numpy python3 Tools/sons/boucles_musique.py --remplacer  # réécrit les OGG (GUID gardés)
    uv run --with numpy python3 Tools/sons/boucles_musique.py --analyse    # mesure seulement, n'écrit rien

Pourquoi intro + boucle : les prises d'ElevenLabs finissent toutes par 2 à 4 s qui s'éteignent, malgré « fade out »
et « final chord » en négatif. On coupe donc la boucle avant ce déclin, sur une barre de mesure, et on la fait
repartir à la mesure dont le passage qui la précède ressemble le plus au passage qui précède la coupure (accords et
timbre comparés temps par temps). Ce qui vient avant ce départ est l'intro, jouée une fois. Les deux s'enchaînent à
l'échantillon (PlayScheduled) ; la couture de la boucle a un fondu enchaîné de 30 ms vers ce qui précède son départ.
Aucune oreille n'a validé ces points : le manifeste garde les trois meilleurs candidats pour en essayer un autre.

Le niveau : même sonie intégrée (EBU R128) que la version Sound Forge de chaque morceau, pour que le dosage de
ReglagesMusique (volume 0,6 sous les effets) garde son sens ; la crête ne dépasse pas −1 dB.

La sélection est ~/GameAssets/sfx/elevenlabs/selection_florent.json ; les plans (tempo demandé) sont musiques.py.
"""
import json
import re
import subprocess
import sys
import uuid
import wave
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from musiques import MUSIQUES  # noqa: E402

RACINE = Path(__file__).resolve().parents[2]
PRISES = Path.home() / "GameAssets" / "sfx" / "elevenlabs"
TAMPON = PRISES / "musique" / "_jeu"
MUSIQUE = RACINE / "Assets" / "Froggy" / "Audio" / "Musique"
REGLAGES_AVANT = RACINE / "Assets" / "Froggy" / "Postes" / "6_InterfaceSon" / "Resources" / "ReglagesMusique.asset"
REGLAGES = REGLAGES_AVANT.with_name("ReglagesMusique_ElevenLabs.asset")
META_BOUCLE = MUSIQUE / "mus_jardin_v01_melody.ogg.meta"     # CompressedInMemory : départ à l'échantillon
META_JINGLE = MUSIQUE / "mus_victoire_v01.ogg.meta"

FREQ = 44100
HOP = 256
FONDU_COUTURE = 0.030
AVANT_TEMPS = 0.012          # on coupe un peu avant la barre pour garder l'attaque

# morceau du jeu → (version Sound Forge pour la sonie, nom des fichiers v02)
LONGS = {
    "mus_menu": ([MUSIQUE / "mus_menu_v01.ogg"], "mus_menu_v02"),
    "mus_jardin_partie": ([MUSIQUE / f"mus_jardin_v01_{c}.ogg" for c in ("ambience", "melody", "rythme")],
                          "mus_jardin_v02_partie"),
    "mus_jardin_derniere_minute": ([MUSIQUE / f"mus_jardin_v01_{c}.ogg" for c in ("ambience", "melody", "rythme", "tension")],
                                   "mus_jardin_v02_derniere_minute"),
}
JINGLES = {"mus_victoire": (MUSIQUE / "mus_victoire_v01.ogg", "mus_victoire_v02"),
           "mus_defaite": (MUSIQUE / "mus_defaite_v01.ogg", "mus_defaite_v02")}


# ------------------------------------------------------------------------------------------------ lecture et mesures

def lire(f):
    brut = subprocess.run(["ffmpeg", "-v", "error", "-i", str(f), "-ac", "2", "-ar", str(FREQ), "-f", "f32le", "-"],
                          capture_output=True, check=True).stdout
    return np.frombuffer(brut, dtype=np.float32).reshape(-1, 2).astype(np.float64)


def sonie(fichiers):
    """Sonie intégrée (LUFS) d'un fichier, ou de plusieurs lus ensemble (les couches du jardin)."""
    entrees = [a for f in fichiers for a in ("-i", str(f))]
    filtre = (f"amix=inputs={len(fichiers)}:normalize=0," if len(fichiers) > 1 else "") + "ebur128=framelog=quiet"
    err = subprocess.run(["ffmpeg", "-hide_banner", "-nostats", *entrees, "-filter_complex", filtre, "-f", "null", "-"],
                         capture_output=True, text=True).stderr
    return float(re.findall(r"I:\s+(-?[\d.]+) LUFS", err)[-1])


def sonie_tableau(x):
    tmp = TAMPON / "_mesure.wav"
    ecrire_wav(tmp, x)
    return sonie([tmp])


def spectre(mono):
    n = 2048
    fen = np.hanning(n)
    pad = np.concatenate([np.zeros(n // 2), mono, np.zeros(n // 2)])
    trames = np.lib.stride_tricks.sliding_window_view(pad, n)[::HOP] * fen
    return np.abs(np.fft.rfft(trames, axis=1))


def enveloppe(mag):
    lm = np.log1p(100 * mag)
    o = np.maximum(np.diff(lm, axis=0, prepend=lm[:1]), 0).sum(axis=1)
    o -= np.convolve(o, np.ones(32) / 32, mode="same")
    return np.maximum(o, 0)


def tempo_phase(env, bpm0):
    """Tempo et phase qui alignent le mieux une grille de temps sur les attaques (peigne), au centième de BPM."""
    fps = FREQ / HOP
    def meilleur(bpms):
        best = (-1, None, None)
        for bpm in bpms:
            p = 60 * fps / bpm
            k = np.arange(int((len(env) - 1) / p))
            phases = np.arange(0, p, 0.5)
            idx = np.rint(phases[:, None] + k[None, :] * p).astype(int)
            idx = np.clip(idx, 0, len(env) - 1)
            s = env[idx].mean(axis=1)
            i = int(np.argmax(s))
            if s[i] > best[0]:
                best = (s[i], bpm, phases[i] / fps)
        return best
    _, bpm, _ = meilleur(np.arange(bpm0 * 0.97, bpm0 * 1.03, 0.02))
    score, bpm, phase = meilleur(np.arange(bpm - 0.03, bpm + 0.03, 0.002))
    return bpm, phase, score


def par_temps(mag, temps):
    """Pour chaque temps : chroma (12) et énergie de 3 bandes, moyennés sur la durée du temps."""
    fps = FREQ / HOP
    freqs = np.fft.rfftfreq(2048, 1 / FREQ)
    utiles = (freqs > 80) & (freqs < 5000)
    classe = np.round(12 * np.log2(freqs[utiles] / 440.0)).astype(int) % 12
    bandes = [(20, 250), (250, 2000), (2000, 12000)]
    chroma, energie = [], []
    for a, b in zip(temps[:-1], temps[1:]):
        m = mag[int(a * fps):max(int(a * fps) + 1, int(b * fps))]
        spec = m.mean(axis=0)
        c = np.bincount(classe, weights=spec[utiles] ** 2, minlength=12)
        chroma.append(c / (np.linalg.norm(c) + 1e-12))
        energie.append([10 * np.log10((spec[(freqs >= lo) & (freqs < hi)] ** 2).sum() + 1e-12) for lo, hi in bandes])
    return np.array(chroma), np.array(energie)


def distance(chroma, energie, i, j, n):
    """Écart moyen entre les n temps qui précèdent (n < 0 : qui suivent) le temps i et le temps j."""
    if n > 0:
        a, b = slice(i - n, i), slice(j - n, j)
    else:
        a, b = slice(i, i - n), slice(j, j - n)
    ca, cb = chroma[a], chroma[b]
    if len(ca) != len(cb) or len(ca) == 0:
        return None
    d_chroma = 1 - (ca * cb).sum(axis=1).mean()
    d_energie = np.abs(energie[a] - energie[b]).mean() / 10
    return d_chroma + 0.5 * d_energie


def analyser(nom, x, bpm0, sections_s):
    mono = x.mean(axis=1)
    mag = spectre(mono)
    env = enveloppe(mag)
    bpm, phase, _ = tempo_phase(env, bpm0)
    temps_s = 60 / bpm
    mesure = 4 * temps_s

    # niveau par temps : le début (premier temps qui sonne) et la fin utile (avant le déclin)
    n_temps = int((len(mono) / FREQ - phase) / temps_s)
    grille = phase + temps_s * np.arange(n_temps + 1)
    rms = np.array([20 * np.log10(np.sqrt((mono[int(a * FREQ):int(b * FREQ)] ** 2).mean()) + 1e-12)
                    for a, b in zip(grille[:-1], grille[1:])])
    med = np.median(rms)
    premier = int(np.argmax(rms > med - 15))
    sonne = np.where(rms >= med - 6)[0]
    fin_utile = grille[sonne[-1] + 1]
    premier_son = float(np.argmax(np.abs(mono) > np.abs(mono).max() * 0.01) / FREQ)

    # Le premier temps fort : parmi les 4 décalages possibles, celui où le changement d'accords est le plus fort
    # aux frontières des sections demandées (leurs durées sont des mesures entières). Sonde du 8 décembre 2026 :
    # les graves et le changement d'accords pris seuls se contredisaient ; ce critère-ci tranche le plus net.
    chroma_t, _ = par_temps(mag, np.append(grille, grille[-1] + temps_s))
    nouveaute = np.r_[0, 1 - (chroma_t[1:] * chroma_t[:-1]).sum(axis=1)]
    frontieres = np.cumsum([round(s / mesure) for s in sections_s[:-1]])
    force = [np.mean([nouveaute[i] for i in premier + o + 4 * frontieres if i < len(nouveaute)]) for o in range(4)]
    decalage = int(np.argmax(force))
    debut = grille[premier + decalage]
    origine = debut - AVANT_TEMPS
    n_mesures = int((fin_utile - debut) / mesure)

    temps_grille = debut + temps_s * np.arange(4 * n_mesures + 5)
    temps_grille = temps_grille[temps_grille < len(mono) / FREQ]
    chroma, energie = par_temps(mag, temps_grille)

    candidats = []
    for E in range(max(2, n_mesures - 4), n_mesures + 1):
        for S in range(1, E):
            if E - S < max(8, n_mesures // 2):
                continue
            d = distance(chroma, energie, 4 * S, 4 * E, 8)
            if d is None:
                continue
            apres = distance(chroma, energie, 4 * S, 4 * E, -4) if 4 * E + 4 <= len(chroma) else None
            score = d + (0.5 * apres if apres is not None else 0.25) + (0 if (E - S) % 4 == 0 else 0.15) - 0.004 * (E - S)   # une boucle longue lasse moins (test de Kondo)
            candidats.append((round(score, 4), S, E))
    candidats.sort()
    return {"bpm": round(bpm, 3), "premier_son_s": round(premier_son, 4), "premier_temps_fort_s": round(debut, 4),
            "decalage_temps_fort": decalage, "indices_temps_fort": [round(float(f), 3) for f in force],
            "origine_s": round(origine, 4), "fin_utile_s": round(fin_utile, 3), "mesures_utiles": n_mesures,
            "candidats": [{"score": s, "depart_mesure": S, "fin_mesure": E,
                           "intro_s": round(S * mesure, 3), "boucle_s": round((E - S) * mesure, 3)}
                          for s, S, E in candidats[:3]]}


# ------------------------------------------------------------------------------------------------ rendu

def ecrire_wav(f, x):
    pcm = np.clip(np.rint(x * 32767), -32767, 32767).astype("<i2")
    with wave.open(str(f), "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(FREQ)
        w.writeframes(pcm.tobytes())


def en_ogg(x, sortie, meta_modele, remplacer):
    wav = TAMPON / (sortie.stem + ".wav")
    ecrire_wav(wav, x)
    if remplacer or not sortie.exists():
        subprocess.run(["oggenc", "-Q", "-q", "6", "-o", str(sortie), str(wav)], check=True)
    lus = len(subprocess.run(["ffmpeg", "-v", "error", "-i", str(sortie), "-ac", "1", "-f", "s16le", "-"],
                             capture_output=True, check=True).stdout) // 2
    if lus != len(x):
        sys.exit(f"{sortie.name} : {lus} échantillons au lieu de {len(x)} (oggenc)")
    meta = sortie.with_name(sortie.name + ".meta")
    if not meta.exists():
        meta.write_text(re.sub(r"guid: \w+", f"guid: {uuid.uuid4().hex}", meta_modele.read_text(), count=1))
    return re.search(r"guid: (\w+)", meta.read_text()).group(1), len(x)


def gain_pour(x, cible_lufs):
    g_db = cible_lufs - sonie_tableau(x)
    crete = np.abs(x).max() * 10 ** (g_db / 20)
    limite = 10 ** (-1 / 20)
    if crete > limite:
        g_db -= 20 * np.log10(crete / limite)
    return g_db


def couper_longue(x, a, S, E):
    """L'intro part du premier son (rien n'est coupé, même si le temps fort est mal placé) et va jusqu'à la mesure S ;
    la boucle va de la mesure S à la mesure E. Rend aussi la place de la première barre dans l'intro, en s."""
    mesure = 4 * 60 / a["bpm"]
    o = int(round(a["origine_s"] * FREQ))                       # la première barre, un peu avant le temps
    d = max(0, int(round((a["premier_son_s"] - 0.010) * FREQ)))
    d = min(d, o) if o >= 0 else 0
    if o < 0:                                                   # barre avant le début du fichier : silence devant
        x = np.concatenate([np.zeros((-o, 2)), x])
        d, o = 0, 0
    s = o + int(round(S * mesure * FREQ))
    e = o + int(round(E * mesure * FREQ))
    intro = x[d:s].copy()
    boucle = x[s:e].copy()
    n = int(FONDU_COUTURE * FREQ)
    t = np.linspace(0, np.pi / 2, n)[:, None]
    boucle[-n:] = boucle[-n:] * np.cos(t) + x[s - n:s] * np.sin(t)     # la fin glisse vers ce qui précède le départ
    entree = min(len(intro), int(0.005 * FREQ))
    if d > 0:
        intro[:entree] *= np.linspace(0, 1, entree)[:, None]
    return intro, boucle, (o - d) / FREQ


def couper_jingle(x):
    mono = np.abs(x).max(axis=1)
    haut = mono.max()
    debut = max(0, int(np.argmax(mono >= haut * 0.01)) - int(0.002 * FREQ))
    fin = len(mono) - int(np.argmax(mono[::-1] >= haut * 0.001))
    y = x[debut:fin].copy()
    n = min(len(y), int(0.05 * FREQ))
    y[-n:] *= np.linspace(1, 0, n)[:, None]
    return y


def bloc_morceau(nom, intro, boucle, bpm, premiere):
    return (f"  {nom}:\n"
            f"    intro: {{fileID: 8300000, guid: {intro}, type: 3}}\n"
            f"    boucle: {{fileID: 8300000, guid: {boucle}, type: 3}}\n"
            f"    tempo: {bpm}\n"
            f"    tempsParMesure: 4\n"
            f"    premiereMesure: {premiere}\n")


def main(args):
    remplacer = "--remplacer" in args
    analyse_seule = "--analyse" in args
    choix = json.loads((PRISES / "selection_florent.json").read_text(encoding="utf-8"))["musiques"]
    TAMPON.mkdir(parents=True, exist_ok=True)
    manifeste = {"source": "ElevenLabs Music, prises choisies par Florent le 08/12/2026", "morceaux": {}, "jingles": {}}
    guids = {}
    for nom, (reference, sortie) in LONGS.items():
        prise = PRISES / "musique" / nom / f"{choix[nom]}.mp3"
        bpm0 = float(re.search(r"(\d+) bpm", " ".join(MUSIQUES[nom]["requete"]["composition_plan"]
                                                           ["positive_global_styles"])).group(1))
        sections = [s["duration_ms"] / 1000 for s in MUSIQUES[nom]["requete"]["composition_plan"]["sections"]]
        x = lire(prise)
        a = analyser(nom, x, bpm0, sections)
        print(f"{nom}: {a['bpm']} BPM (demandé {bpm0:g}), temps fort à {a['premier_temps_fort_s']} s"
              f" (décalage {a['decalage_temps_fort']}), fin utile {a['fin_utile_s']} s, {a['mesures_utiles']} mesures")
        for c in a["candidats"]:
            print(f"   départ mesure {c['depart_mesure']:2}, fin {c['fin_mesure']:2} : intro {c['intro_s']:6.2f} s,"
                  f" boucle {c['boucle_s']:6.2f} s  (score {c['score']})")
        if analyse_seule:
            continue
        S, E = a["candidats"][0]["depart_mesure"], a["candidats"][0]["fin_mesure"]
        intro, boucle, premiere = couper_longue(x, a, S, E)
        cible = sonie(reference)
        g = gain_pour(np.concatenate([intro, boucle]), cible)
        intro, boucle = intro * 10 ** (g / 20), boucle * 10 ** (g / 20)
        gi, ni = en_ogg(intro, MUSIQUE / f"{sortie}_intro.ogg", META_BOUCLE, remplacer)
        gb, nb = en_ogg(boucle, MUSIQUE / f"{sortie}_boucle.ogg", META_BOUCLE, remplacer)
        guids[nom] = (gi, gb, a["bpm"], round(premiere, 4))
        a.update({"prise": prise.name, "choisi": {"depart_mesure": S, "fin_mesure": E},
                  "intro": {"fichier": f"{sortie}_intro.ogg", "echantillons": ni},
                  "boucle": {"fichier": f"{sortie}_boucle.ogg", "echantillons": nb},
                  "premiere_mesure_dans_intro_s": round(premiere, 4),
                  "sonie_cible_lufs": round(cible, 1), "gain_db": round(g, 2)})
        manifeste["morceaux"][nom] = a
        print(f"   → intro {ni} éch., boucle {nb} éch., gain {g:+.1f} dB vers {cible:.1f} LUFS")

    for nom, (reference, sortie) in JINGLES.items():
        if analyse_seule:
            break
        prise = PRISES / "musique" / nom / f"{choix[nom]}.mp3"
        y = couper_jingle(lire(prise))
        cible = sonie([reference])
        g = gain_pour(y, cible)
        gj, nj = en_ogg(y * 10 ** (g / 20), MUSIQUE / f"{sortie}.ogg", META_JINGLE, remplacer)
        guids[nom] = gj
        manifeste["jingles"][nom] = {"prise": prise.name, "fichier": f"{sortie}.ogg", "echantillons": nj,
                                     "sonie_cible_lufs": round(cible, 1), "gain_db": round(g, 2)}
        print(f"{nom}: {nj / FREQ:.2f} s, gain {g:+.1f} dB vers {cible:.1f} LUFS")
    if analyse_seule:
        return

    (MUSIQUE / "mus_v02_manifeste.json").write_text(json.dumps(manifeste, ensure_ascii=False, indent=1), encoding="utf-8")

    # les réglages : ceux de la version Sound Forge pour le dosage, les morceaux à la place des couches
    texte = REGLAGES_AVANT.read_text()
    texte = texte.replace("m_Name: ReglagesMusique\n", "m_Name: ReglagesMusique_ElevenLabs\n")
    for champ in ("menu", "ambiance", "melodie", "rythme", "tension"):
        texte = re.sub(rf"\n  {champ}: \{{[^}}]*\}}", f"\n  {champ}: {{fileID: 0}}", texte)
    texte = re.sub(r"\n  victoire: \{[^}]*\}", f"\n  victoire: {{fileID: 8300000, guid: {guids['mus_victoire']}, type: 3}}", texte)
    texte = re.sub(r"\n  defaite: \{[^}]*\}", f"\n  defaite: {{fileID: 8300000, guid: {guids['mus_defaite']}, type: 3}}", texte)
    texte = re.sub(r"\n  fonduBascule: [^\n]*", "", texte)
    texte = re.sub(r"\n  morceau\w+:\n(    [^\n]*\n)*", "\n", texte).rstrip("\n") + "\n"
    texte += "  fonduBascule: 0.3\n"
    for champ, nom in (("morceauMenu", "mus_menu"), ("morceauPartie", "mus_jardin_partie"),
                       ("morceauDerniereMinute", "mus_jardin_derniere_minute")):
        texte += bloc_morceau(champ, *guids[nom])
    REGLAGES.write_text(texte)
    meta = REGLAGES.with_name(REGLAGES.name + ".meta")
    if not meta.exists():
        meta.write_text(re.sub(r"guid: \w+", f"guid: {uuid.uuid4().hex}",
                               REGLAGES_AVANT.with_name(REGLAGES_AVANT.name + ".meta").read_text(), count=1))
    print(f"\n{REGLAGES.relative_to(RACINE)} écrit")


if __name__ == "__main__":
    main(sys.argv[1:])
