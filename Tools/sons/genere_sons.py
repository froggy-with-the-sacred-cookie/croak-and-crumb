"""Génère des prises d'effets sonores avec ElevenLabs (POST /v1/sound-generation), sans jamais rien écraser.

    python3 Tools/sons/genere_sons.py --devis froggy_saut cookie_ramasse   # coût estimé, aucun appel payant
    python3 Tools/sons/genere_sons.py froggy_saut cookie_ramasse           # génère les prises manquantes (PAYANT)
    python3 Tools/sons/genere_sons.py froggy_saut --encore 3               # 3 prises de plus (PAYANT)
    python3 Tools/sons/genere_sons.py --solde                              # crédits restants (gratuit)

Les prompts sont dans prompts_sons.py. Les prises vont hors du dépôt, dans ~/GameAssets/sfx/elevenlabs/<nom>/
(<nom>_01.wav, _02…) : une nouvelle prise prend le numéro libre suivant, une prise payée n'est jamais perdue. Chaque
prise est notée dans journal.jsonl (prompt, modèle, format, date), et le solde est lu avant et après : le coût réel
s'affiche à la fin.

La clé vient de ELEVENLABS_API_KEY (environnement, ou .env à la racine du dépôt, ignoré par Git). Elle n'est jamais
affichée. Pas de nouvel essai automatique après une coupure réseau ou une erreur 5xx : la prise a pu être facturée.
"""
import json
import os
import sys
import time
import urllib.error
import urllib.request
from pathlib import Path

ICI = Path(__file__).resolve().parent
RACINE = ICI.parent.parent
SORTIE = Path.home() / "GameAssets" / "sfx" / "elevenlabs"
API = "https://api.elevenlabs.io/v1"
MODELE = "eleven_text_to_sound_v3"     # v2 est retiré le 1er mars 2027 (documentation ElevenLabs, lue le 06/12/2026)
INFLUENCE = 0.45                         # 0 = libre, 1 = colle au prompt (défaut de l'API : 0,3)
FORMATS = ["wav_48000", "mp3_44100_128"]  # le WAV 44,1 kHz demande la formule Pro ; on essaie le 48 kHz, sinon MP3
CREDITS_PAR_SECONDE = 10                 # mesuré avec v3 le 06/12/2026 (96 crédits pour 9,6 s) ; la doc annonce 40

sys.path.insert(0, str(ICI))
from prompts_sons import SONS  # noqa: E402


def cle():
    valeur = os.environ.get("ELEVENLABS_API_KEY", "").strip()
    if not valeur and (RACINE / ".env").exists():
        for ligne in (RACINE / ".env").read_text(encoding="utf-8").splitlines():
            nom, _, reste = ligne.partition("=")
            if nom.strip().removeprefix("export ").strip() == "ELEVENLABS_API_KEY":
                valeur = reste.strip().strip('"').strip("'")
    if not valeur:
        sys.exit("ELEVENLABS_API_KEY introuvable (environnement ou .env à la racine du dépôt)")
    return valeur


def appel(chemin, cle_api, corps=None):
    requete = urllib.request.Request(
        f"{API}{chemin}",
        data=json.dumps(corps).encode() if corps is not None else None,
        headers={"xi-api-key": cle_api, "Content-Type": "application/json", "User-Agent": "froggy-sons/1.0"},
        method="POST" if corps is not None else "GET",
    )
    with urllib.request.urlopen(requete, timeout=120) as reponse:
        return reponse.read()


def solde(cle_api):
    s = json.loads(appel("/user/subscription", cle_api))
    return s["character_count"], s["character_limit"]


def prochain_numero(dossier, nom):
    pris = [int(f.stem.rsplit("_", 1)[1]) for f in dossier.glob(f"{nom}_*.*") if f.stem.rsplit("_", 1)[1].isdigit()]
    return max(pris, default=0) + 1


def main(args):
    if args == ["--solde"]:
        utilises, limite = solde(cle())
        print(f"{limite - utilises} crédits restants ({utilises} utilisés sur {limite})")
        return
    devis = "--devis" in args
    noms = [a for a in args if not a.startswith("--") and not a.isdigit()] or list(SONS)
    inconnus = [n for n in noms if n not in SONS]
    if inconnus:
        sys.exit(f"pas dans prompts_sons.py : {', '.join(inconnus)}")

    # Seules les prises qui manquent pour le prompt actuel sont faites (d'après le journal) : une relance après une
    # coupure ne repaie rien. --encore N en ajoute N de plus à chaque son nommé.
    journal = SORTIE / "journal.jsonl"
    deja = {}
    if journal.exists():
        for ligne in journal.read_text(encoding="utf-8").splitlines():
            if ligne.strip():
                j = json.loads(ligne)
                if Path(j["fichier"]).exists():
                    deja[(j["nom"], j["texte"])] = deja.get((j["nom"], j["texte"]), 0) + 1
    encore = int(args[args.index("--encore") + 1]) if "--encore" in args else 0
    a_faire = {n: (encore if encore else max(0, SONS[n]["prises"] - deja.get((n, SONS[n]["texte"]), 0))) for n in noms}
    for n in noms:
        if a_faire[n] < SONS[n]["prises"] and not encore:
            print(f"  {n} : {SONS[n]['prises'] - a_faire[n]} prise(s) déjà faite(s) avec ce prompt, {a_faire[n]} à faire")
    noms = [n for n in noms if a_faire[n]]
    secondes = sum(SONS[n]["duree"] * a_faire[n] for n in noms)
    print(f"{len(noms)} sons, {sum(a_faire[n] for n in noms)} prises, {secondes:.1f} s "
          f"≈ {secondes * CREDITS_PAR_SECONDE:.0f} crédits (à {CREDITS_PAR_SECONDE} crédits/s, tarif mesuré ; ×4 au tarif publié)")
    if devis or not noms:
        return

    cle_api = cle()
    avant, limite = solde(cle_api)
    print(f"solde avant : {limite - avant} crédits")
    formats = list(FORMATS)
    faites = 0
    for nom in noms:
        son = SONS[nom]
        dossier = SORTIE / nom
        dossier.mkdir(parents=True, exist_ok=True)
        for _ in range(a_faire[nom]):
            corps = {"text": son["texte"], "duration_seconds": max(0.5, son["duree"]),
                     "prompt_influence": INFLUENCE, "model_id": MODELE}
            if son.get("boucle"):
                corps["loop"] = True   # se répète sans couture (v3 le gère : documentation lue le 10/12/2026)
            while True:
                fmt = formats[0]
                try:
                    audio = appel(f"/sound-generation?output_format={fmt}", cle_api, corps)
                    break
                except urllib.error.HTTPError as e:
                    message = e.read().decode(errors="replace")[:300]
                    # Un format refusé pour la formule est une erreur 4xx sans génération : on passe au suivant.
                    if 400 <= e.code < 500 and len(formats) > 1 and ("format" in message.lower() or "tier" in message.lower() or "subscription" in message.lower()):
                        print(f"  {fmt} refusé ({e.code}) : {message[:160]} -> {formats[1]}")
                        formats.pop(0)
                        continue
                    sys.exit(f"ÉCHEC {nom} : {e.code} {message}\n(arrêt : rien n'est relancé tout seul)")
                except Exception as e:  # coupure réseau, délai : la prise a pu être facturée
                    sys.exit(f"ÉCHEC {nom} : {e}\n(arrêt sans nouvel essai : vérifier le solde avant de relancer)")
            extension = "wav" if fmt.startswith("wav") else "mp3"
            fichier = dossier / f"{nom}_{prochain_numero(dossier, nom):02d}.{extension}"
            fichier.write_bytes(audio)
            with journal.open("a", encoding="utf-8") as j:
                j.write(json.dumps({"date": time.strftime("%Y-%m-%dT%H:%M:%S"), "nom": nom, "fichier": str(fichier),
                                    "texte": son["texte"], "duree": son["duree"], "modele": MODELE,
                                    "influence": INFLUENCE, "format": fmt, "evenement": son["evenement"],
                                    "boucle": bool(son.get("boucle"))},
                                   ensure_ascii=False) + "\n")
            faites += 1
            print(f"ok {fichier.relative_to(SORTIE)}")

    apres, _ = solde(cle_api)
    depense = apres - avant
    print(f"\n{faites} prises, {secondes:.1f} s demandées ; {depense} crédits dépensés"
          f" ({depense / secondes:.1f} par seconde) ; reste {limite - apres}")


if __name__ == "__main__":
    main(sys.argv[1:])
