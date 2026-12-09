"""Prépare la page d'écoute à partager avec l'équipe (artefact claude.ai) : MP3 + index.html.

    python3 Tools/sons/artefact_ecoute.py

Écrit ~/GameAssets/sfx/elevenlabs/_artefact/ : index.html (gabarit ecoute_equipe.html + données) et audio/*.mp3
(copies d'écoute à crête égale, encodées en MP3 128 kbit/s). La page locale ecoute.html n'est pas touchée.
Chaque prise porte sa forme d'onde (24 crêtes de 0 à 9) pour se repérer d'un coup d'œil.
"""
import array
import json
import subprocess
from pathlib import Path

from page_ecoute import ECOUTE, PRISES, SONS, SONS_JEU, copie_ecoute, duree, prompts_des_prises

ICI = Path(__file__).resolve().parent
SORTIE = PRISES / "_artefact"

LIBELLES = {
    "froggy_pas_herbe": "Pas dans l'herbe", "froggy_pas_gravier": "Pas sur le gravier",
    "froggy_pas_pierre": "Pas sur la pierre", "froggy_pas_bois": "Pas sur le bois",
    "froggy_pas_nenuphar": "Pas sur un nénuphar", "froggy_saut": "Saut", "froggy_atterrissage": "Atterrissage",
    "froggy_plouf": "Plouf", "froggy_nage": "Nage", "torgnole_elan": "Torgnole, élan",
    "torgnole_impact": "Torgnole, impact", "cookie_ramasse": "Cookie ramassé", "cookie_lache": "Cookie lâché",
    "cookie_sacre_ramasse": "Cookie sacré ramassé", "boite_mystere_ouverture": "Boîte mystère",
    "objet_gel_eclair": "Gel éclair", "objet_super_croassement": "Super croassement",
    "objet_camouflage_cameleon": "Camouflage caméléon", "gobelin_arrivee": "Arrivée du gobelin",
}
# Variantes à garder : 5 pour les pas, 4 pour un geste fréquent, 3 pour un son rare (skill son-integration).
FREQUENTS = {"froggy_saut", "froggy_atterrissage", "froggy_plouf", "froggy_nage", "torgnole_elan",
             "torgnole_impact", "cookie_ramasse", "cookie_lache"}


def cible(nom):
    return 5 if nom.startswith("froggy_pas_") else 4 if nom in FREQUENTS else 3


def onde(wav, bins=24):
    brut = subprocess.run(["ffmpeg", "-v", "error", "-i", str(wav), "-ac", "1", "-ar", "8000", "-f", "s16le", "-"],
                          capture_output=True, check=True).stdout
    ech = array.array("h", brut)
    if not ech:
        return [0] * bins
    pas = max(1, len(ech) // bins)
    cretes = [max((abs(x) for x in ech[i * pas:(i + 1) * pas]), default=0) for i in range(bins)]
    haut = max(cretes) or 1
    return [round(9 * c / haut) for c in cretes]


def prise(f, groupe, nom):
    rel = copie_ecoute(f, groupe)              # copie à crête égale, dans _ecoute/
    wav = PRISES / rel
    mp3 = SORTIE / "audio" / (f.stem + ".mp3")
    mp3.parent.mkdir(parents=True, exist_ok=True)
    if not mp3.exists() or mp3.stat().st_mtime < wav.stat().st_mtime:
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", str(wav), "-c:a", "libmp3lame", "-b:a", "128k",
                        str(mp3)], check=True)
    court = f.stem.removeprefix("sfx_").removeprefix(nom + "_").replace("_", " ")
    return {"id": f.stem, "n": court, "src": f"audio/{mp3.name}", "d": round(duree(f), 2), "w": onde(wav)}


MUSIQUE_JEU = SONS_JEU.parent / "Musique"
MUSIQUE_EL = PRISES / "musique"
# La version actuelle de chaque morceau (Sound Forge, P6-08). Le jardin est en 4 couches lues ensemble : on les
# mixe pour l'écoute, sans la tension pendant la partie, avec elle pour la dernière minute.
ACTUELLES = {
    "mus_menu": ["mus_menu_v01.ogg"],
    "mus_jardin_partie": ["mus_jardin_v01_ambience.ogg", "mus_jardin_v01_melody.ogg", "mus_jardin_v01_rythme.ogg"],
    "mus_jardin_derniere_minute": ["mus_jardin_v01_ambience.ogg", "mus_jardin_v01_melody.ogg",
                                   "mus_jardin_v01_rythme.ogg", "mus_jardin_v01_tension.ogg"],
    "mus_victoire": ["mus_victoire_v01.ogg"],
    "mus_defaite": ["mus_defaite_v01.ogg"],
}
LIBELLES_MUSIQUE = {"mus_menu": "Menu", "mus_jardin_partie": "Partie dans le jardin",
                    "mus_jardin_derniere_minute": "Dernière minute", "mus_victoire": "Victoire",
                    "mus_defaite": "Défaite"}


def actuelle(nom):
    couches = [MUSIQUE_JEU / f for f in ACTUELLES[nom]]
    if len(couches) == 1:
        return couches[0]
    mix = MUSIQUE_EL / "_actuelles" / f"{nom}_v01.wav"   # en flottant : la somme des couches peut dépasser 0 dB
    if not mix.exists():
        mix.parent.mkdir(parents=True, exist_ok=True)
        entrees = [a for c in couches for a in ("-i", str(c))]
        subprocess.run(["ffmpeg", "-v", "error", "-y", *entrees, "-filter_complex",
                        f"amix=inputs={len(couches)}:normalize=0", "-c:a", "pcm_f32le", str(mix)], check=True)
    return mix


def musiques():
    from musiques import MUSIQUES
    sortie = []
    for nom, m in MUSIQUES.items():
        prises = sorted((MUSIQUE_EL / nom).glob(f"{nom}_*.mp3"))
        if not prises:
            continue
        plan = m["requete"]["composition_plan"]
        texte = (", ".join(plan["positive_global_styles"]) + " — "
                 + " / ".join(f"{s['section_name']} {s['duration_ms'] / 1000:.0f} s" for s in plan["sections"]))
        sortie.append({"nom": nom, "label": LIBELLES_MUSIQUE[nom], "ev": m["role"], "cible": 1, "musique": True,
                       "texte": texte, "rangees": [
                           {"titre": "Actuelle (Sound Forge)", "actuel": True,
                            "prises": [prise(actuelle(nom), f"actuel/{nom}", nom)]},
                           {"titre": "ElevenLabs", "choix": True,
                            "prises": [prise(p, f"elevenlabs/{nom}", nom) for p in prises]}]})
        print(f"{nom:28} {len(prises)} prises")
    return sortie


def main():
    textes = prompts_des_prises()
    sons = []
    for nom, son in SONS.items():
        decoupe = bool(son.get("decoupe"))
        actuels = sorted(SONS_JEU.glob(f"sfx_{nom}_[0-9]*.wav"))
        dossier = PRISES / nom
        prises = sorted(p for p in dossier.glob(f"{nom}_*.*") if p.suffix in (".wav", ".mp3"))
        rangees = [{"titre": "Actuel (Sound Forge)", "actuel": True, "marche": decoupe,
                    "prises": [prise(f, f"actuel/{nom}", nom) for f in actuels]}]
        par_prompt = {}
        for p in prises:
            par_prompt.setdefault(textes.get(p.name, son["texte"]), []).append(p)
        anciens = [t for t in par_prompt if t != son["texte"]]
        for k, texte in enumerate(anciens + ([son["texte"]] if son["texte"] in par_prompt else [])):
            actuel_prompt = texte == son["texte"]
            titre = "ElevenLabs" if actuel_prompt else f"Essai {k + 1} (moins cartoon)"
            groupe = par_prompt[texte]
            ancien = None if actuel_prompt else texte
            if decoupe:
                coupes = sorted(c for p in groupe for c in (dossier / "coupes").glob(f"{p.stem}_*.wav"))
                rangees.append({"titre": f"{titre}, pas découpés" if nom != "froggy_nage" else f"{titre}, brasses",
                                "marche": True, "choix": True, "ancien": ancien,
                                "prises": [prise(c, f"elevenlabs/{nom}", nom) for c in coupes]})
                rangees.append({"titre": f"{titre}, prises entières", "ancien": None,
                                "prises": [prise(p, f"elevenlabs/{nom}", nom) for p in groupe]})
            else:
                rangees.append({"titre": titre, "choix": True, "ancien": ancien,
                                "prises": [prise(p, f"elevenlabs/{nom}", nom) for p in groupe]})
        sons.append({"nom": nom, "label": LIBELLES.get(nom, nom), "ev": son["evenement"], "cible": cible(nom),
                     "texte": son["texte"], "rangees": rangees})
        print(f"{nom:28} {sum(len(r['prises']) for r in rangees)} sons")

    sons += musiques()
    donnees = json.dumps(sons, ensure_ascii=False, separators=(",", ":")).replace("<", "\\u003c")
    gabarit = (ICI / "ecoute_equipe.html").read_text(encoding="utf-8")
    (SORTIE / "index.html").write_text(gabarit.replace("/*DONNEES*/[]", donnees), encoding="utf-8")
    mp3s = list((SORTIE / "audio").glob("*.mp3"))
    taille = sum(f.stat().st_size for f in mp3s) + (SORTIE / "index.html").stat().st_size
    print(f"\n{SORTIE}/index.html + {len(mp3s)} MP3, {taille / 1e6:.1f} Mo")


if __name__ == "__main__":
    main()
