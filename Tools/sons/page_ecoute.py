"""Page d'écoute : les sons actuels du jeu à côté des prises ElevenLabs, au même niveau, pour choisir.

    python3 Tools/sons/page_ecoute.py                          # tous les sons de prompts_sons.py
    python3 Tools/sons/page_ecoute.py froggy_saut cookie_ramasse

Écrit ~/GameAssets/sfx/elevenlabs/ecoute.html et l'ouvre. Les copies d'écoute (crête ramenée à CRETE_DB, sinon le
plus fort paraît toujours le meilleur) vont dans _ecoute/ ; les prises et les sons du jeu ne sont pas touchés.
Les sons à découper (pas, brasses) ont un bouton « en marche » qui les enchaîne au rythme du jeu.
"""
import html
import json
import re
import subprocess
import sys
from pathlib import Path

ICI = Path(__file__).resolve().parent
RACINE = ICI.parent.parent
SONS_JEU = RACINE / "Assets" / "Froggy" / "Audio" / "Sons"
PRISES = Path.home() / "GameAssets" / "sfx" / "elevenlabs"
ECOUTE = PRISES / "_ecoute"
CRETE_DB = -3.0

sys.path.insert(0, str(ICI))
from prompts_sons import SONS  # noqa: E402


def crete(f):
    sortie = subprocess.run(["ffmpeg", "-hide_banner", "-i", str(f), "-af", "volumedetect", "-f", "null", "-"],
                            capture_output=True, text=True).stderr
    m = re.search(r"max_volume: (-?[\d.]+) dB", sortie)
    return float(m.group(1)) if m else 0.0


def copie_ecoute(f, groupe):
    sortie = ECOUTE / groupe / (f.stem + ".wav")
    if not sortie.exists() or sortie.stat().st_mtime < f.stat().st_mtime:
        sortie.parent.mkdir(parents=True, exist_ok=True)
        gain = CRETE_DB - crete(f)
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", str(f), "-af", f"volume={gain:.2f}dB",
                        "-c:a", "pcm_s16le", str(sortie)], check=True)
    return sortie.relative_to(PRISES).as_posix()


def duree(f):
    r = subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", str(f)],
                       capture_output=True, text=True)
    return float(r.stdout.strip() or 0)


def rangee(titre, fichiers, groupe, marche=False, choix=False):
    if not fichiers:
        return f'<div class="rangee"><span class="titre">{titre}</span><span class="vide">rien</span></div>'

    def bouton(f):
        jouer = (f'<button data-src="{copie_ecoute(f, groupe)}" title="{html.escape(f.name)}">'
                 f'{html.escape(f.stem.split("_")[-1])}<small>{duree(f):.2f} s</small></button>')
        if not choix:
            return jouer
        return f'<span class="prise">{jouer}<label class="garde"><input type="checkbox" data-id="{html.escape(f.stem)}"> garder</label></span>'
    boutons = "".join(bouton(f) for f in fichiers)
    extra = '<button class="marche">en marche</button>' if marche else ""
    return (f'<div class="rangee"><span class="titre">{titre}</span>{boutons}'
            f'<button class="tout">▶ tout</button>{extra}</div>')


def prompts_des_prises():
    """Le prompt de chaque prise, d'après journal.jsonl (une prise sans trace compte pour le prompt actuel)."""
    journal = PRISES / "journal.jsonl"
    if not journal.exists():
        return {}
    lignes = [json.loads(l) for l in journal.read_text(encoding="utf-8").splitlines() if l.strip()]
    return {Path(l["fichier"]).name: l["texte"] for l in lignes}


def main(noms):
    noms = noms or list(SONS)
    textes = prompts_des_prises()
    blocs = []
    for nom in noms:
        son = SONS[nom]
        actuels = sorted(SONS_JEU.glob(f"sfx_{nom}_[0-9]*.wav"))
        dossier = PRISES / nom
        prises = sorted(p for p in dossier.glob(f"{nom}_*.*") if p.suffix in (".wav", ".mp3"))
        lignes = [rangee("Actuel (Sound Forge)", actuels, f"actuel/{nom}", marche=bool(son.get("decoupe")))]
        # Une rangée par prompt essayé, le plus récent (celui de prompts_sons.py) en dernier.
        par_prompt = {}
        for p in prises:
            par_prompt.setdefault(textes.get(p.name, son["texte"]), []).append(p)
        anciens = [t for t in par_prompt if t != son["texte"]]
        for k, texte in enumerate(anciens + ([son["texte"]] if son["texte"] in par_prompt else [])):
            titre = "ElevenLabs" if texte == son["texte"] else f"ElevenLabs, essai {k + 1}"
            groupe = par_prompt[texte]
            if son.get("decoupe"):
                coupes = sorted(c for p in groupe for c in (dossier / "coupes").glob(f"{p.stem}_*.wav"))
                lignes.append(rangee(f"{titre}, découpé", coupes, f"elevenlabs/{nom}", marche=True, choix=True))
            lignes.append(rangee(f"{titre}{', prise entière' if son.get('decoupe') else ''}", groupe, f"elevenlabs/{nom}",
                                 choix=not son.get("decoupe")))
            if texte != son["texte"]:
                lignes.append(f'<p class="prompt ancien">essai {k + 1} : {html.escape(texte)}</p>')
        blocs.append(f'<section><h2>{html.escape(nom)} <span class="ev">{son["evenement"]}</span></h2>'
                     f'<p class="prompt">{html.escape(son["texte"])}</p>{"".join(lignes)}</section>')

    page = f"""<!DOCTYPE html>
<html lang="fr"><head><meta charset="utf-8"><title>Froggy : écoute des sons</title>
<style>
body {{ font: 15px/1.45 -apple-system, system-ui, sans-serif; background: #f4f1e8; color: #23302a; margin: 0; padding: 28px 40px 60px; }}
h1 {{ font-size: 22px; margin: 0 0 4px; }} .sous {{ color: #6b7468; margin: 0 0 26px; max-width: 70ch; }}
section {{ background: #fffdf7; border: 1px solid #d9d3c2; border-radius: 10px; padding: 16px 20px; margin-bottom: 16px; max-width: 980px; }}
h2 {{ font-size: 17px; margin: 0; }} .ev {{ font-weight: 400; color: #6b7468; font-size: 13px; margin-left: 8px; }}
.prompt.ancien {{ margin: 0 0 8px 196px; font-size: 12px; color: #8a9282; }}
.prompt {{ color: #55604f; font-style: italic; margin: 4px 0 12px; font-size: 13px; }}
.rangee {{ display: flex; flex-wrap: wrap; align-items: center; gap: 6px; margin: 6px 0; }}
.titre {{ width: 190px; color: #55604f; font-size: 13px; }} .vide {{ color: #a09a88; font-size: 13px; }}
button {{ font: inherit; border: 1px solid #b9c4a8; background: #eef3e4; color: #23302a; border-radius: 7px; padding: 5px 11px; cursor: pointer; display: inline-flex; flex-direction: column; align-items: center; min-width: 46px; }}
button small {{ font-size: 10px; color: #7b8573; }} button:hover {{ background: #dfe9cf; }}
button.joue {{ background: #3f7d4e; color: #fff; border-color: #3f7d4e; }} button.joue small {{ color: #d8ead9; }}
button.tout, button.marche {{ background: transparent; border-style: dashed; }}
.prise {{ display: inline-flex; flex-direction: column; align-items: center; gap: 2px; }}
.garde {{ font-size: 11px; color: #7b8573; cursor: pointer; user-select: none; }}
.prise:has(input:checked) button {{ outline: 2px solid #d8a42b; outline-offset: 1px; }}
#barre {{ position: fixed; left: 0; right: 0; bottom: 0; background: #23302a; color: #f4f1e8; padding: 10px 40px; display: flex; gap: 16px; align-items: center; font-size: 14px; }}
#barre button {{ background: #d8a42b; border-color: #d8a42b; color: #23302a; flex-direction: row; }}
body {{ padding-bottom: 80px; }}
</style></head><body>
<h1>Froggy : écoute des sons</h1>
<p class="sous">Les sons actuels (Sound Forge) et les prises ElevenLabs, ramenés à la même crête ({CRETE_DB:.0f} dB) pour
que le niveau ne biaise pas l'écoute. « en marche » enchaîne les pas au rythme de la course, dans le désordre.
Au casque, de préférence. Coche « garder » sous les prises qui te plaisent (pour les pas, sous les pas découpés),
puis « Copier ma sélection » et colle-la dans la conversation. Les cases restent cochées si tu recharges la page.</p>
{"".join(blocs)}
<div id="barre"><span id="compte">0 prise gardée</span><button id="copier">Copier ma sélection</button><span id="ok"></span></div>
<script>
const CLE = 'froggy-sons-choix', choix = new Set(JSON.parse(localStorage.getItem(CLE) || '[]'));
const cases = [...document.querySelectorAll('input[data-id]')];
function compte() {{ document.getElementById('compte').textContent = choix.size + (choix.size > 1 ? ' prises gardées' : ' prise gardée'); }}
cases.forEach(c => {{ c.checked = choix.has(c.dataset.id); c.onchange = () => {{ c.checked ? choix.add(c.dataset.id) : choix.delete(c.dataset.id); localStorage.setItem(CLE, JSON.stringify([...choix])); compte(); }}; }});
compte();
document.getElementById('copier').onclick = () => {{
  const parSon = {{}};
  cases.filter(c => c.checked).forEach(c => {{ const sec = c.closest('section').querySelector('h2').firstChild.textContent.trim(); (parSon[sec] ??= []).push(c.dataset.id.replace(sec + '_', '')); }});
  const texte = 'Sélection des sons :\\n' + Object.entries(parSon).map(([s, ids]) => '- ' + s + ' : ' + ids.join(', ')).join('\\n');
  navigator.clipboard.writeText(texte).then(() => {{ document.getElementById('ok').textContent = 'copié'; setTimeout(() => document.getElementById('ok').textContent = '', 1500); }});
}};
let courant = null, minuterie = [];
function stop() {{ minuterie.forEach(clearTimeout); minuterie = []; if (courant) {{ courant.pause(); }} document.querySelectorAll('.joue').forEach(b => b.classList.remove('joue')); }}
function joue(b) {{ const a = new Audio(b.dataset.src); b.classList.add('joue'); a.onended = () => b.classList.remove('joue'); a.play(); courant = a; return a; }}
document.querySelectorAll('button[data-src]').forEach(b => b.onclick = () => {{ stop(); joue(b); }});
document.querySelectorAll('button.tout').forEach(t => t.onclick = () => {{
  stop(); const bs = [...t.parentNode.querySelectorAll('button[data-src]')]; let i = 0;
  const suivant = () => {{ if (i >= bs.length) return; const a = joue(bs[i++]); a.onended = () => {{ bs[i - 1].classList.remove('joue'); minuterie.push(setTimeout(suivant, 350)); }}; }};
  suivant(); }});
document.querySelectorAll('button.marche').forEach(t => t.onclick = () => {{
  stop(); const bs = [...t.parentNode.querySelectorAll('button[data-src]')]; let dernier = -1;
  for (let k = 0; k < 14; k++) minuterie.push(setTimeout(() => {{
    let i; do {{ i = Math.floor(Math.random() * bs.length); }} while (bs.length > 1 && i === dernier); dernier = i;
    const a = new Audio(bs[i].dataset.src); a.playbackRate = 0.97 + Math.random() * 0.06; a.play(); }}, k * 300)); }});
</script></body></html>"""
    sortie = PRISES / "ecoute.html"
    sortie.write_text(page, encoding="utf-8")
    print(sortie)
    if "--sans-ouvrir" not in sys.argv:
        subprocess.run(["open", str(sortie)])


if __name__ == "__main__":
    main([a for a in sys.argv[1:] if not a.startswith("--")])
