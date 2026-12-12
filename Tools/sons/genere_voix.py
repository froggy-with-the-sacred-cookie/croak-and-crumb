"""Crée la voix du commentateur de Froggy avec ElevenLabs (Voice Design), sans rien écraser.

    python3 Tools/sons/genere_voix.py --devis     # coût, aucun appel payant
    python3 Tools/sons/genere_voix.py --creer voix_rainette     # trois candidates, chacune dit toutes les annonces (PAYANT)
    python3 Tools/sons/genere_voix.py --garder voix_rainette 2  # enregistre la candidate 2 sur le compte, pour la suite

Une voix à nous (demande de Florent, 12 décembre 2026), pas une voix de catalogue. Le texte d'essai de la création
contient toutes les annonces : chaque extrait est à la fois une voix candidate et le jeu complet de phrases, rien d'autre à
payer. voix_annonceur.py les découpe. Prises dans ~/GameAssets/sfx/elevenlabs/<personnage>/, hors du dépôt, notées dans
journal.jsonl. Même clé et mêmes garde-fous que genere_sons.py : aucun nouvel essai après une erreur.
"""
import base64
import json
import sys
import time
import wave

from genere_sons import SORTIE, appel, cle, prochain_numero, solde

MODELE = "eleven_ttv_v3"
VOIX_GARDEE = "eQV9q4t7sktcsmMu5sM3"   # « Froggy voix_rainette » sur le compte (voix_rainette_01), choisie par Florent
# « Crapaud commentateur » (voix_crapaud_01, premier essai) : ONUCmCe90U1vNNTAv6hr
FIN = " Perfect studio audio quality, close microphone, no background noise, no music."

# Les personnages essayés. Le crapaud (premier essai) n'a pas plu : « pas hyper fan », « plus fun » (Florent).
PERSONNAGES = {
    "voix_crapaud": (
        "Native French speaker, Parisian accent. An old toad who lives in a garden pond and commentates cartoon tournaments "
        "like a showman. Gravelly, croaky, throaty male voice with a wet vocal fry, deep but bouncy, as if his throat pouch "
        "swelled before each sentence. Very expressive, mischievous and theatrical, funny, punchy delivery, warm, never scary. "
        "Excited sports commentator energy." + FIN),
    # une première description (« tiny », « cute », « giggling ») a été bloquée par le filtre d'ElevenLabs
    "voix_rainette": (
        "Native French speaker. An adult male comedian, in his forties, performing a zany cartoon frog in falsetto. Bouncy, "
        "rubbery, goofy delivery with big swoops up and down, his voice cracks with excitement, he croaks between words. "
        "Wildly enthusiastic slapstick sports commentator, cheeky and hilarious, animated comedy sidekick." + FIN),
    "voix_animateur": (
        "Native French speaker. A big goofy cartoon bullfrog hosting an over-the-top TV game show. Nasal, rubbery, wobbly "
        "comedic male voice, hugely exaggerated showman delivery, stretches his vowels, rolls his words, bursts of belly "
        "laughter, silly and lovable, full of energy, playful party game announcer, slapstick cartoon acting." + FIN),
}

# Dans l'ordre du texte. Le gobelin arrive au début de la dernière minute (ReglagesCookieSacre.moment = 60) : une seule
# phrase pour les deux. Le premier essai (voix_crapaud) disait un texte plus sage, gardé dans journal.jsonl.
PHRASES = [
    ("pluie", "Il pleut, il mouille ! C'est la fête à la grenouille !"),
    ("neige", "Brrr ! Il neige ! Mes palmes !"),
    ("orage", "Oh là là ! Un orage !"),
    ("verglas", "Attention, ça gliiisse !"),
    ("gobelin", "Dernière minute ! Attrapez le gobelin !"),
    ("prolongation", "Égalité ? Croa ! On continue !"),
]
TEXTE = "\n\n".join(t for _, t in PHRASES)
EXTRAITS = 3   # ce que rend d'habitude une création ; la documentation ne dit pas si chacun est facturé


def main(args):
    if not args or (args[0] != "--devis" and (len(args) < 2 or args[1] not in PERSONNAGES)):
        sys.exit(__doc__)
    nom_voix = args[1] if len(args) > 1 else None
    if args[0] == "--garder":
        lignes = [json.loads(l) for l in (SORTIE / "journal.jsonl").read_text(encoding="utf-8").splitlines() if l.strip()]
        j = next(x for x in lignes if x["nom"] == nom_voix and x["fichier"].endswith(f"_{int(args[2]):02d}.wav"))
        try:
            r = json.loads(appel("/text-to-voice", cle(), {
                "voice_name": f"Froggy {nom_voix}", "voice_description": PERSONNAGES[nom_voix], "generated_voice_id": j["voix"]}))
        except Exception as e:
            sys.exit(f"ÉCHEC : {e} {e.read().decode(errors='replace')[:400] if hasattr(e, 'read') else ''}")
        print(f"voix enregistrée : {r['voice_id']}")
        return
    print(f"{len(TEXTE)} caractères : {len(TEXTE)} crédits, ou {len(TEXTE) * EXTRAITS} si chaque extrait est facturé")
    if args[0] != "--creer":
        return
    k = cle()
    avant, limite = solde(k)
    print(f"solde avant : {limite - avant}")
    try:
        r = json.loads(appel("/text-to-voice/design?output_format=pcm_48000", k, {
            "voice_description": PERSONNAGES[nom_voix], "model_id": MODELE, "text": TEXTE, "guidance_scale": 5}))
    except Exception as e:
        detail = e.read().decode(errors="replace")[:400] if hasattr(e, "read") else ""
        sys.exit(f"ÉCHEC : {e} {detail}\n(arrêt : rien n'est relancé tout seul)")
    dossier = SORTIE / nom_voix
    dossier.mkdir(parents=True, exist_ok=True)
    for extrait in r["previews"]:
        fichier = dossier / f"{nom_voix}_{prochain_numero(dossier, nom_voix):02d}.wav"
        audio = base64.b64decode(extrait["audio_base_64"])
        with wave.open(str(fichier), "wb") as w:
            w.setnchannels(1)
            w.setsampwidth(2)
            w.setframerate(48000)
            w.writeframes(audio)
        with (SORTIE / "journal.jsonl").open("a", encoding="utf-8") as j:
            j.write(json.dumps({"date": time.strftime("%Y-%m-%dT%H:%M:%S"), "nom": nom_voix, "fichier": str(fichier),
                                "texte": TEXTE, "modele": MODELE, "voix": extrait["generated_voice_id"],
                                "description": PERSONNAGES[nom_voix], "format": "pcm_48000"}, ensure_ascii=False) + "\n")
        print(f"ok {fichier.name} : {len(audio) / 96000:.1f} s, {extrait.get('media_type')}")
    print(f"solde après (peut tarder) : {limite - solde(k)[0]}")


if __name__ == "__main__":
    main(sys.argv[1:])
