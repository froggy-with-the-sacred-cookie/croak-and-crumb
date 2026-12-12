"""Monte les sons de la météo (12 décembre 2026) : prises ElevenLabs -> OGG du jeu, dans Assets/Froggy/Audio/Ambiances/.

    python3 Tools/sons/sons_meteo.py              # écrit ce qui manque
    python3 Tools/sons/sons_meteo.py --remplacer  # refait les OGG (les .meta et leurs GUID restent)

Les prises (prompts_sons.py, « meteo_… ») sortent très faibles (-47 à -25 LUFS) : chacune est remontée à une sonie visée, un
limiteur retenant les crêtes. Une boucle garde son nombre d'échantillons exact, et sa couture est mesurée : le saut entre le
dernier et le premier échantillon, comparé aux sauts ordinaires du son. CHOIX dit quelle prise sert à quoi : pour en changer,
modifier la ligne et relancer avec --remplacer. Le dosage en jeu est dans ReglagesSonMeteo, pas ici.
"""
import array
import re
import subprocess
import sys
import tempfile
import uuid
from pathlib import Path

RACINE = Path(__file__).resolve().parents[2]
PRISES = Path.home() / "GameAssets" / "sfx" / "elevenlabs"
SORTIE = RACINE / "Assets" / "Froggy" / "Audio" / "Ambiances"
FREQ = 48000

# nom dans le jeu : (dossier, prise, sonie visée en LUFS, boucle)
CHOIX = {
    "amb_meteo_pluie": ("meteo_pluie", 2, -24, True),
    "amb_meteo_gouttes": ("meteo_pluie_gouttes", 1, -27, True),
    "amb_meteo_neige": ("meteo_neige", 2, -26, True),
    # la prise 2 de l'annonce de pluie n'a pas de grave : des gouttes, pas d'orage. Les 1 et 3 grondent : le tonnerre.
    "sfx_meteo_annonce_pluie": ("meteo_pluie_annonce", 2, -20, False),
    "sfx_meteo_tonnerre_01": ("meteo_pluie_annonce", 1, -17, False),
    "sfx_meteo_tonnerre_02": ("meteo_pluie_annonce", 3, -17, False),
    "sfx_meteo_annonce_neige": ("meteo_neige_annonce", 1, -21, False),
    "sfx_meteo_annonce_verglas": ("meteo_neige_annonce", 3, -20, False),
}

META = """fileFormatVersion: 2
guid: {guid}
AudioImporter:
  externalObjects: {{}}
  serializedVersion: 8
  defaultSettings:
    serializedVersion: 2
    loadType: {charge}
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 1
    quality: 0.7
    conversionMode: 0
    preloadAudioData: 1
  platformSettingOverrides: {{}}
  forceToMono: 0
  normalize: 0
  loadInBackground: 0
  ambisonic: 0
  3D: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""


def sonie(f):
    r = subprocess.run(["ffmpeg", "-hide_banner", "-nostats", "-i", str(f), "-af", "ebur128=peak=true", "-f", "null", "-"],
                       capture_output=True, text=True).stderr
    bilan = r[r.rindex("Summary:"):]
    return float(re.search(r"I:\s+(-?[\d.]+)", bilan)[1]), float(re.search(r"Peak:\s+(-?[\d.]+|-inf)", bilan)[1])


def lire(f):
    brut = subprocess.run(["ffmpeg", "-v", "error", "-i", str(f), "-ac", "1", "-f", "f32le", "-"], capture_output=True, check=True).stdout
    return array.array("f", brut)


def couture(x):
    """Le saut à la couture, en multiples du saut moyen entre deux échantillons voisins (plus de 8 : un clic possible)."""
    sauts = [abs(x[i + 1] - x[i]) for i in range(0, len(x) - 1, 37)]
    return abs(x[0] - x[-1]) / (sum(sauts) / len(sauts) or 1)


def monter(nom, dossier, prise, vise, boucle, temp):
    source = PRISES / dossier / f"{dossier}_{prise:02d}.wav"
    avant, _ = sonie(source)
    wav = Path(temp) / f"{nom}.wav"
    gain = vise - avant
    for _ in range(3):   # le limiteur mange un peu de sonie : on vise deux ou trois fois
        filtres = f"volume={gain:.2f}dB,alimiter=limit=0.75:attack=2:release=60:level=false:latency=true"
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", str(source), "-af", filtres, "-ar", str(FREQ), "-c:a", "pcm_s16le", str(wav)], check=True)
        obtenu, crete = sonie(wav)
        if abs(obtenu - vise) < 0.5:
            break
        gain += vise - obtenu
    ogg = SORTIE / f"{nom}.ogg"
    subprocess.run(["oggenc", "-Q", "-q", "6", "-o", str(ogg), str(wav)], check=True)
    n, m, p = len(lire(source)), len(lire(wav)), len(lire(ogg))
    texte = f"{nom:28s} prise {prise} : {avant:6.1f} -> {obtenu:6.1f} LUFS, crête {crete:5.1f} dB, {p / FREQ:5.2f} s"
    if boucle:
        assert n == m == p, f"{nom} : {n} échantillons, {m} montés, {p} dans l'OGG"
        texte += f", couture x{couture(lire(ogg)):.1f}"
    print(texte)
    meta = ogg.with_suffix(".ogg.meta")
    if not meta.exists():
        meta.write_text(META.format(guid=uuid.uuid4().hex, charge=1 if boucle else 0))


def main():
    remplacer = "--remplacer" in sys.argv
    SORTIE.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as temp:
        for nom, choix in CHOIX.items():
            if (SORTIE / f"{nom}.ogg").exists() and not remplacer:
                print(f"{nom} : déjà là")
                continue
            monter(nom, *choix, temp)


if __name__ == "__main__":
    main()
