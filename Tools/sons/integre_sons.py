"""Met les effets ElevenLabs choisis dans le jeu : WAV mono + .meta, et le catalogue Froggy_Sons_ElevenLabs.

    python3 Tools/sons/integre_sons.py            # écrit ce qui manque, n'écrase rien
    python3 Tools/sons/integre_sons.py --remplacer  # réécrit les WAV (les .meta et leurs GUID restent)

La sélection est ~/GameAssets/sfx/elevenlabs/selection_florent.json (choix de Florent, 6 et 8 décembre 2026). Pour
les pas, une prise entière a été choisie : on garde 5 de ses pas découpés (coupes/), les plus proches de la durée et
de la crête médianes, en écartant les bouts trop courts (queues, fragments).

Chaque son : mono (ils sont spatialisés), 48 kHz, 16 bits ; silence du début et de la fin retiré, petits fondus ;
crête à −1 dB. Le niveau en jeu ne dépend pas de la crête du fichier : comme les sons de Pauline, ils sont importés
avec « normalize » et dosés par le catalogue, dont les réglages (volume, hauteur, spatialisation, priorité, voix)
sont recopiés de Froggy_Sons. Le catalogue d'avant reste en place, commutable (menu Froggy ▸ Sons d'avant).
"""
import array
import json
import re
import subprocess
import sys
import uuid
import wave
from pathlib import Path

RACINE = Path(__file__).resolve().parents[2]
PRISES = Path.home() / "GameAssets" / "sfx" / "elevenlabs"
SELECTION = PRISES / "selection_florent.json"
AUDIO = RACINE / "Assets" / "Froggy" / "Audio"
SORTIE = AUDIO / "SonsElevenLabs"
CATALOGUE_AVANT = AUDIO / "Froggy_Sons.asset"
CATALOGUE = AUDIO / "Froggy_Sons_ElevenLabs.asset"
META_MODELE = AUDIO / "Sons" / "sfx_froggy_saut_01.wav.meta"

FREQ = 48000
PAS_A_GARDER = 5
# l'ordre de l'énumération IdSon (Scripts/Audio/CatalogueSons.cs)
IDSON = ["froggy_pas_herbe", "froggy_pas_gravier", "froggy_pas_pierre", "froggy_pas_bois", "froggy_pas_nenuphar",
         "froggy_saut", "froggy_atterrissage", "froggy_plouf", "froggy_nage",
         "torgnole_elan", "torgnole_impact", "cookie_ramasse", "cookie_lache",
         "boite_mystere_ouverture", "objet_gel_eclair", "objet_super_croassement", "objet_camouflage_cameleon",
         "gobelin_arrivee", "cookie_sacre_ramasse"]   # la suite (Menu…) : sons_menu.py


def lire(f):
    brut = subprocess.run(["ffmpeg", "-v", "error", "-i", str(f), "-ac", "1", "-ar", str(FREQ), "-f", "f32le", "-"],
                          capture_output=True, check=True).stdout
    return array.array("f", brut)


def crete(x):
    return max((abs(v) for v in x), default=0.0)


def nettoyer(x):
    """Retire le silence autour (seuils relatifs à la crête), fondus de 3 ms et 15 ms, crête à −1 dB."""
    haut = crete(x) or 1.0
    debut = next(i for i, v in enumerate(x) if abs(v) >= haut * 0.01)            # −40 dB
    fin = len(x) - next(i for i, v in enumerate(reversed(x)) if abs(v) >= haut * 0.003)   # −50 dB
    debut = max(0, debut - int(0.005 * FREQ))
    fin = min(len(x), fin + int(0.020 * FREQ))
    y = array.array("f", x[debut:fin])
    entree, sortie = int(0.003 * FREQ), int(0.015 * FREQ)
    if debut > 0:
        for i in range(min(entree, len(y))):
            y[i] *= i / entree
    for i in range(min(sortie, len(y))):
        y[len(y) - 1 - i] *= i / sortie
    gain = 10 ** (-1 / 20) / haut
    return array.array("f", (v * gain for v in y))


def ecrire_wav(f, x):
    pcm = array.array("h", (max(-32767, min(32767, round(v * 32767))) for v in x))
    with wave.open(str(f), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(FREQ)
        w.writeframes(pcm.tobytes())


def guid_de(meta):
    return re.search(r"guid: (\w+)", meta.read_text()).group(1)


def ecrire_meta(f):
    meta = f.with_name(f.name + ".meta")
    if meta.exists():
        return guid_de(meta)
    guid = uuid.uuid4().hex
    meta.write_text(re.sub(r"guid: \w+", f"guid: {guid}", META_MODELE.read_text(), count=1))
    return guid


def source(nom, ident):
    for f in [*(PRISES / nom).glob(f"{ident}.*"), *(PRISES / nom / "coupes").glob(f"{ident}.*")]:
        if f.suffix in (".wav", ".mp3"):
            return f
    sys.exit(f"introuvable : {nom}/{ident}")


def pas_choisis(nom, prise):
    """Les 5 pas découpés de la prise les plus proches de la durée et de la crête médianes."""
    coupes = sorted((PRISES / nom / "coupes").glob(f"{prise}_*.wav"))
    mesures = []
    for c in coupes:
        x = lire(c)
        mesures.append((c, len(x) / FREQ, crete(x)))
    durees = sorted(d for _, d, _ in mesures)
    cretes = sorted(p for _, _, p in mesures)
    d_med, p_med = durees[len(durees) // 2], cretes[len(cretes) // 2]
    bons = [(c, d, p) for c, d, p in mesures if d >= 0.6 * d_med and p >= p_med / 2]
    bons.sort(key=lambda m: abs(m[1] - d_med) / d_med + abs(m[2] - p_med) / p_med)
    gardes = sorted(bons[:PAS_A_GARDER], key=lambda m: m[0].name)
    ecartes = [c.stem for c, _, _ in mesures if c not in [g[0] for g in gardes]]
    print(f"  {prise} : {len(coupes)} pas, gardés {' '.join(g[0].stem[-1] for g in gardes)}"
          f" (écartés {' '.join(e[-1] for e in ecartes)})")
    return [g[0] for g in gardes]


def main(args):
    remplacer = "--remplacer" in args
    selection = json.loads(SELECTION.read_text(encoding="utf-8"))["sons"]
    SORTIE.mkdir(exist_ok=True)
    dossier_meta = SORTIE.with_name(SORTIE.name + ".meta")
    if not dossier_meta.exists():
        dossier_meta.write_text(f"fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nfolderAsset: yes\n"
                                "DefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n"
                                "  assetBundleVariant: \n")
    guids = {}
    for nom in IDSON:
        choix = selection[nom]
        sources = pas_choisis(nom, choix["prise"]) if isinstance(choix, dict) else [source(nom, c) for c in choix]
        guids[nom] = []
        for k, s in enumerate(sources, 1):
            f = SORTIE / f"sfx_{nom}_{k:02d}.wav"
            if remplacer or not f.exists():
                ecrire_wav(f, nettoyer(lire(s)))
            guids[nom].append(ecrire_meta(f))
            print(f"  {f.name:42} ← {s.name}")

    # le catalogue : les réglages de Froggy_Sons, les variantes ElevenLabs
    texte = CATALOGUE_AVANT.read_text()
    tete, *blocs = texte.split("\n  - id: ")
    tete = tete.replace("m_Name: Froggy_Sons", "m_Name: Froggy_Sons_ElevenLabs")
    sortie = [tete]
    for b in blocs:
        i = int(b.split("\n", 1)[0])
        if i >= len(IDSON):   # les sons de l'interface (sons_menu.py) : les mêmes fichiers dans les deux catalogues
            sortie.append(b)
            continue
        variantes = "".join(f"\n    - {{fileID: 8300000, guid: {g}, type: 3}}" for g in guids[IDSON[i]])
        b = re.sub(r"\n    variantes:(\n    - \{[^}]*\})+", "\n    variantes:" + variantes, b)
        sortie.append(b)
    CATALOGUE.write_text("\n  - id: ".join(sortie))
    meta = CATALOGUE.with_name(CATALOGUE.name + ".meta")
    if not meta.exists():
        meta.write_text(re.sub(r"guid: \w+", f"guid: {uuid.uuid4().hex}",
                               CATALOGUE_AVANT.with_name(CATALOGUE_AVANT.name + ".meta").read_text(), count=1))
    print(f"\n{CATALOGUE.relative_to(RACINE)} : {sum(map(len, guids.values()))} variantes pour {len(guids)} sons"
          f" (guid {guid_de(meta)})")


if __name__ == "__main__":
    main(sys.argv[1:])
