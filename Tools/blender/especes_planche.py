"""Planches de contrôle des gestes des espèces (rendus de especes_animations.py) : une image par geste, une ligne par
espèce, cinq instants, de face (de profil pour l'eau) puis de dos, et une planche du repos des quatre côte à côte.

    uv run -q --with pillow python -I Tools/blender/especes_planche.py [racine du projet] [Clip,Clip…]
    uv run -q --with pillow python -I Tools/blender/especes_planche.py <racine> gif [Clip,Clip…]

Le mode « gif » anime chaque geste, les quatre espèces côte à côte, de trois quarts face (images rendues avec ANIM=1) :
le rythme et le poids ne se jugent pas sur des instants figés.

Entrées et sorties hors git : Captures/especes/6_gestes/<Espece>/rendus/<Clip>/ → Captures/especes/6_gestes/planches/.
"""
import json, os, sys
from PIL import Image, ImageDraw, ImageFont

R = sys.argv[1] if len(sys.argv) > 1 else os.getcwd()
GIF = len(sys.argv) > 2 and sys.argv[2] == "gif"
VOULUS = [c for c in (sys.argv[3 if GIF else 2] if len(sys.argv) > (3 if GIF else 2) else "").split(",") if c]
BASE = os.path.join(R, "Captures", "especes", "6_gestes")
ESPECES = ["Froggy", "Ouaouaron", "RainetteDuJapon", "Dendrobate"]
NOMS = {"Froggy": "Froggy", "Ouaouaron": "Ouaouaron", "RainetteDuJapon": "Rainette", "Dendrobate": "Dendrobate"}
SORTIE = os.path.join(BASE, "planches"); os.makedirs(SORTIE, exist_ok=True)


def police(taille):
    for p in ("/System/Library/Fonts/Supplemental/Arial.ttf", "/System/Library/Fonts/Helvetica.ttc"):
        if os.path.exists(p): return ImageFont.truetype(p, taille)
    return ImageFont.load_default()


F, FT = police(20), police(28)


def clips():
    noms = set()
    for e in ESPECES:
        d = os.path.join(BASE, e, "rendus")
        if os.path.isdir(d): noms |= set(os.listdir(d))
    return sorted(n for n in noms if not VOULUS or n in VOULUS)


def planche(clip):
    lignes = [e for e in ESPECES if os.path.exists(os.path.join(BASE, e, "rendus", clip, "planche.json"))]
    if not lignes: return None
    info = json.load(open(os.path.join(BASE, lignes[0], "rendus", clip, "planche.json")))
    vues, temps = info["vues"], info["temps"]
    w, h = Image.open(os.path.join(BASE, lignes[0], "rendus", clip, f"{vues[0]}_0.png")).size
    marge, tete, ecart = 150, 80, 24
    L = marge + len(vues) * len(temps) * w + (len(vues) - 1) * ecart
    out = Image.new("RGB", (L, tete + len(lignes) * h), (238, 236, 230))
    d = ImageDraw.Draw(out)
    d.text((12, 10), clip, fill=(20, 20, 20), font=FT)
    for i, vue in enumerate(vues):
        x0 = marge + i * (len(temps) * w + ecart)
        d.text((x0 + 6, 12), "de face" if vue == "face" else ("de dos" if vue == "dos" else "de profil"),
               fill=(60, 60, 60), font=F)
        for k, t in enumerate(temps):
            d.text((x0 + k * w + 6, 48), f"{t:.2f} s", fill=(90, 90, 90), font=F)
    for j, e in enumerate(lignes):
        y = tete + j * h
        d.text((10, y + h // 2 - 10), NOMS[e], fill=(20, 20, 20), font=F)
        for i, vue in enumerate(vues):
            x0 = marge + i * (len(temps) * w + ecart)
            for k in range(len(temps)):
                p = os.path.join(BASE, e, "rendus", clip, f"{vue}_{k}.png")
                if os.path.exists(p): out.paste(Image.open(p).convert("RGB"), (x0 + k * w, y))
    chemin = os.path.join(SORTIE, f"{clip}.jpg"); out.save(chemin, quality=88)
    return chemin


def repos_cote_a_cote():
    """Le premier instant du repos des quatre, de face, puis de dos : la cohérence se juge là."""
    ims = []
    for vue in ("face", "dos"):
        for e in ESPECES:
            p = os.path.join(BASE, e, "rendus", "Repos", f"{vue}_0.png")
            if os.path.exists(p): ims.append((vue, e, Image.open(p).convert("RGB")))
    if not ims: return None
    w, h = ims[0][2].size
    n = sum(1 for v, _, _ in ims if v == "face")
    out = Image.new("RGB", (n * w, 2 * h + 40), (238, 236, 230)); d = ImageDraw.Draw(out)
    for i, (vue, e, im) in enumerate(ims):
        col, lig = i % n, i // n
        out.paste(im, (col * w, 40 + lig * h))
        if lig == 0: d.text((col * w + 8, 8), NOMS[e], fill=(20, 20, 20), font=F)
    chemin = os.path.join(SORTIE, "_repos_cote_a_cote.jpg"); out.save(chemin, quality=90)
    return chemin


# L'instant le plus parlant de chaque geste (index des cinq instants rendus), pour l'aperçu d'ensemble.
CLE = {"Repos": 0, "Marche": 1, "Course": 1, "Saut": 3, "Atterrissage": 1, "Victoire": 2, "Torgnole": 2,
       "Lancer": 2, "Touche": 1, "Repousse": 1, "Croassement": 2, "Gele": 3, "Porter": 2, "PorterBras": 2,
       "Nage": 1, "Plongeon": 2, "SortieEau": 4, "DefaiteDecue": 4, "DefaiteComique": 3,
       "BondCharge": 1, "CroassementTaureau": 2, "Fondu": 4, "PeauToxique": 2}
ORDRE = ["Repos", "Marche", "Course", "Saut", "Atterrissage", "Victoire", "Torgnole", "Lancer", "Touche", "Repousse",
         "Croassement", "Gele", "Porter", "PorterBras", "Nage", "Plongeon", "SortieEau", "DefaiteDecue",
         "DefaiteComique"]
GESTE = {"Froggy": "BondCharge", "Ouaouaron": "CroassementTaureau", "RainetteDuJapon": "Fondu",
         "Dendrobate": "PeauToxique"}


def apercu():
    """Tous les gestes d'un coup d'œil : une ligne par espèce, une colonne par geste à son instant le plus parlant
    (de face, de profil pour l'eau), et en dernier le geste propre à l'espèce."""
    cols = ORDRE + ["Geste d'espèce"]
    w, h = 240, 280; marge, tete = 130, 40
    out = Image.new("RGB", (marge + len(cols) * w, tete + len(ESPECES) * h), (238, 236, 230))
    d = ImageDraw.Draw(out)
    for i, c in enumerate(cols): d.text((marge + i * w + 6, 10), c, fill=(20, 20, 20), font=F)
    for j, e in enumerate(ESPECES):
        d.text((10, tete + j * h + h // 2 - 10), NOMS[e], fill=(20, 20, 20), font=F)
        for i, c in enumerate(cols):
            clip = GESTE[e] if c == "Geste d'espèce" else c
            dos = os.path.join(BASE, e, "rendus", clip)
            if not os.path.exists(os.path.join(dos, "planche.json")): continue
            vue = json.load(open(os.path.join(dos, "planche.json")))["vues"][0]
            p = os.path.join(dos, f"{vue}_{CLE.get(clip, 2)}.png")
            if os.path.exists(p): out.paste(Image.open(p).convert("RGB"), (marge + i * w, tete + j * h))
    chemin = os.path.join(SORTIE, "_apercu.jpg"); out.save(chemin, quality=88)
    return chemin


def gif(clip):
    """Le geste des quatre côte à côte, en boucle, 15 images par seconde : un geste qui ne boucle pas reste sur sa
    dernière image jusqu'à la fin du plus long."""
    suites = []
    for e in ESPECES:
        d = os.path.join(BASE, e, "rendus", clip, "anim")
        if not os.path.isdir(d): continue
        ims = [Image.open(os.path.join(d, f)).convert("RGB") for f in sorted(os.listdir(d)) if f.endswith(".png")]
        bilan = os.path.join(BASE, e, "bilan.json")
        boucle = json.load(open(bilan))["clips"].get(clip, {}).get("boucle", False) if os.path.exists(bilan) else False
        if ims: suites.append((e, ims, boucle))
    if not suites: return None
    w, h = suites[0][1][0].size; tete = 34
    n = max(len(ims) for _, ims, _ in suites)
    if all(b for _, _, b in suites): n = max(n, 30)          # des boucles courtes (la course) tournent au moins 2 s
    images = []
    for k in range(n):
        out = Image.new("RGB", (len(suites) * w, tete + h), (238, 236, 230)); d = ImageDraw.Draw(out)
        d.text((8, 6), clip, fill=(20, 20, 20), font=F)
        for i, (e, ims, boucle) in enumerate(suites):
            im = ims[k % len(ims)] if boucle else ims[min(k, len(ims) - 1)]
            out.paste(im, (i * w, tete))
            d.text((i * w + w - 10 - d.textlength(NOMS[e], font=F), 6), NOMS[e], fill=(60, 60, 60), font=F)
        images.append(out.convert("P", palette=Image.ADAPTIVE, colors=128))
    chemin = os.path.join(SORTIE, f"{clip}.gif")
    images[0].save(chemin, save_all=True, append_images=images[1:], duration=67, loop=0, disposal=1)
    return chemin


if GIF:
    for c in clips():
        print(gif(c))
else:
    for c in clips():
        print(planche(c))
    print(repos_cote_a_cote())
    print(apercu())
