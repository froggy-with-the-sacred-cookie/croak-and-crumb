"""Génère des prises de musique avec ElevenLabs Music (POST /v1/music), sans jamais rien écraser.

    python3 Tools/sons/genere_musique.py --devis                  # durée et coût estimés, aucun appel payant
    python3 Tools/sons/genere_musique.py mus_victoire             # prises manquantes de ce morceau (PAYANT)
    python3 Tools/sons/genere_musique.py mus_menu --encore 1      # une prise de plus (PAYANT)

Les plans sont dans musiques.py. Les prises vont dans ~/GameAssets/sfx/elevenlabs/musique/<nom>/<nom>_01.mp3…,
notées dans musique/journal.jsonl, avec le solde lu avant et après. Après chaque prise : durée, et niveau par
seconde, pour repérer les trous de silence (une prise sur quatre en a, d'après drawn-by-code).
Arrêt sans nouvel essai sur une coupure ou une erreur : la prise a pu être facturée.
"""
import json
import re
import subprocess
import sys
import time
import urllib.error
from pathlib import Path

from genere_sons import appel, cle, solde
from musiques import MUSIQUES

SORTIE = Path.home() / "GameAssets" / "sfx" / "elevenlabs" / "musique"
CREDITS_PAR_MINUTE = 750   # mesuré le 06/12/2026 : 5 578 crédits pour 12 prises, 446 s


def secondes(requete):
    return sum(s["duration_ms"] for s in requete["composition_plan"]["sections"]) / 1000


def niveaux(fichier):
    """Crête par seconde (dB) : une valeur sous −40 au milieu d'un morceau est un trou."""
    sortie = subprocess.run(["ffmpeg", "-hide_banner", "-i", str(fichier), "-af",
                             "asetnsamples=44100,astats=metadata=1:reset=1,ametadata=print:key=lavfi.astats.Overall.Peak_level",
                             "-f", "null", "-"], capture_output=True, text=True).stderr
    return [round(float(v)) if v not in ("-inf", "inf") else -99 for v in re.findall(r"Peak_level=(\S+)", sortie)]


def main(args):
    devis = "--devis" in args
    encore = int(args[args.index("--encore") + 1]) if "--encore" in args else 0
    noms = [a for a in args if not a.startswith("--") and not a.isdigit()] or list(MUSIQUES)
    inconnus = [n for n in noms if n not in MUSIQUES]
    if inconnus:
        sys.exit(f"pas dans musiques.py : {', '.join(inconnus)}")
    journal = SORTIE / "journal.jsonl"
    deja = {}
    if journal.exists():
        for l in journal.read_text(encoding="utf-8").splitlines():
            if l.strip():
                j = json.loads(l)
                if Path(j["fichier"]).exists():
                    deja[j["nom"]] = deja.get(j["nom"], 0) + 1
    a_faire = {n: encore or max(0, MUSIQUES[n]["prises"] - deja.get(n, 0)) for n in noms}
    noms = [n for n in noms if a_faire[n]]
    total = sum(secondes(MUSIQUES[n]["requete"]) * a_faire[n] for n in noms)
    for n in noms:
        print(f"  {n:28} {a_faire[n]} × {secondes(MUSIQUES[n]['requete']):5.1f} s   {MUSIQUES[n]['role']}")
    print(f"{sum(a_faire.values())} prises, {total:.0f} s ({total / 60:.1f} min) ≈ {total / 60 * CREDITS_PAR_MINUTE:.0f} crédits"
          f" ({CREDITS_PAR_MINUTE}/min mesurés)")
    if devis or not noms:
        return

    cle_api = cle()
    avant, limite = solde(cle_api)
    print(f"solde avant : {limite - avant} crédits")
    SORTIE.mkdir(parents=True, exist_ok=True)
    for nom in noms:
        dossier = SORTIE / nom
        dossier.mkdir(exist_ok=True)
        for _ in range(a_faire[nom]):
            try:
                audio = appel("/music?output_format=mp3_44100_128", cle_api, MUSIQUES[nom]["requete"])
            except urllib.error.HTTPError as e:
                sys.exit(f"ÉCHEC {nom} : {e.code} {e.read().decode(errors='replace')[:400]}\n(arrêt : rien n'est relancé)")
            except Exception as e:
                sys.exit(f"ÉCHEC {nom} : {e}\n(arrêt sans nouvel essai : vérifier le solde avant de relancer)")
            k = max([int(f.stem.rsplit("_", 1)[1]) for f in dossier.glob(f"{nom}_*.mp3")], default=0) + 1
            fichier = dossier / f"{nom}_{k:02d}.mp3"
            fichier.write_bytes(audio)
            with journal.open("a", encoding="utf-8") as j:
                j.write(json.dumps({"date": time.strftime("%Y-%m-%dT%H:%M:%S"), "nom": nom, "fichier": str(fichier),
                                    "requete": MUSIQUES[nom]["requete"]}, ensure_ascii=False) + "\n")
            n = niveaux(fichier)
            trous = [i for i, v in enumerate(n[1:-1], 1) if v < -40]
            print(f"ok {fichier.name}  {len(n)} s, crête par seconde : {' '.join(map(str, n))}"
                  + (f"  TROUS aux secondes {trous}" if trous else ""))
    apres, _ = solde(cle_api)
    print(f"\n{apres - avant} crédits comptés pour l'instant (le compteur retarde de quelques minutes) ; reste {limite - apres}")


if __name__ == "__main__":
    sys.path.insert(0, str(Path(__file__).resolve().parent))
    main(sys.argv[1:])
