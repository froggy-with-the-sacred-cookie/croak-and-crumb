"""Les textures des skins de la boutique (gratuit, sans IA payante).

Chaque pixel de la peau d'origine est rattaché aux couleurs de son espèce (peau, ventre, gorge, taches…), puis déplacé
vers la couleur du skin en gardant ses nuances. Les yeux gardent toujours leurs couleurs : on reconnaît l'espèce.

    python3 Tools/skins_textures.py            (il faut numpy et Pillow)

Écrit Assets/Froggy/Personnages/Resources/Skins/<Id>.png, lues par PeauSkin. Un skin nouveau : une ligne dans SKINS, puis
ReglesSkins.Catalogue, ContenuSkins et Progression.rc, et Froggy ▸ Skins ▸ Photographier les portraits.
"""
import pathlib, sys
import numpy as np
from PIL import Image

RACINE = pathlib.Path(__file__).resolve().parents[1]
PERSONNAGES = RACINE / "Assets/Froggy/Personnages"
SORTIE = pathlib.Path(sys.argv[1]) if len(sys.argv) > 1 else PERSONNAGES / "Resources/Skins"
COTE = 1024

hexa = lambda s: np.array([int(s[i:i + 2], 16) for i in (0, 2, 4)], float)

# les couleurs mesurées sur chaque texture d'origine, par partie du corps
PARTIES = {
    "Froggy": dict(peau=["76934a", "5c8a3c", "86a060", "3f7a30"], ventre=["d8c8a8", "c8b898"], joue=["c07080"],
                   oeil=["a08030", "201808", "f0f0e0"]),
    "Ouaouaron": dict(peau=["6a692e", "5a5a28", "7c7a44"], ventre=["d0c8b4"], gorge=["e8d840", "f0e060"],
                      tache=["48301c", "3a2818"], oeil=["e0d8a0", "101010"]),
    "RainetteDuJapon": dict(peau=["70a038", "84a850", "5c9030"], flanc=["a09070", "8c7c60"], ventre=["e4dcc8", "c8c0a8"],
                            tache=["40302a"], oeil=["e0c070", "101010"]),
    "Dendrobate": dict(noir=["10131a", "080a10"], pattes=["3c6496", "5c8cc0", "8cb4e0"], or_=["f0d840", "d8c040"],
                       oeil=["e8c890"]),
}

# où sont les yeux sur la texture (x0, y0, x1, y1, de 0 à 1) quand leur couleur se confond avec une autre partie : l'œil
# de l'ouaouaron est du jaune pâle de sa gorge, sa pupille du brun de ses taches
YEUX = {"Ouaouaron": [(.748, .668, .798, .722), (.184, .884, .226, .93), (.838, .856, .884, .93), (.938, .914, .984, .978)]}

SKINS = {
    "Froggy_Sakura": dict(peau="f2a3b8", ventre="fff3ea", joue="e0486e"),
    "Froggy_Indigo": dict(peau="3b4a9c", ventre="cfe0f5", joue="ff9fb0"),
    "Ouaouaron_Braise": dict(peau="3a3038", ventre="f0b070", gorge="ff6a28", tache="ff7a30"),
    "Ouaouaron_Celadon": dict(peau="7fb8a8", ventre="f6f4ea", gorge="f6f4ea", tache="1f4e8c"),
    "RainetteDuJapon_Erable": dict(peau="d4472a", flanc="e8913a", ventre="fbe6c4", tache="5a1a1a"),
    "RainetteDuJapon_Givre": dict(peau="7fc4e8", flanc="b8d8e8", ventre="f7fcff", tache="2d5a8a"),
    "Dendrobate_Corail": dict(noir="1c1420", pattes="f4efe6", or_="f0402e"),
    "Dendrobate_Orchidee": dict(noir="2a1650", pattes="d850a8", or_="8cf0c8"),
}


def peindre(nom, cibles):
    espece = nom.split("_")[0]
    parties = PARTIES[espece]
    image = np.asarray(Image.open(PERSONNAGES / espece / "Textures" / f"{espece}_Peau.png").convert("RGB")
                       .resize((COTE, COTE), Image.LANCZOS), float)
    centres = np.array([hexa(c) for l in parties.values() for c in l])
    noms = [n for n, l in parties.items() for _ in l]
    d = ((image[:, :, None, :] - centres) ** 2).sum(-1)
    if espece in YEUX:
        dans = np.zeros((COTE, COTE), bool)
        for x0, y0, x1, y1 in YEUX[espece]:
            dans[int(y0 * COTE):int(y1 * COTE), int(x0 * COTE):int(x1 * COTE)] = True
        for k, n in enumerate(noms):   # hors des yeux, aucune couleur d'œil ; dedans, seulement l'œil et la peau autour
            d[..., k][~dans if n == "oeil" else dans & (n != "peau")] = 1e9
    poids = np.exp(-(d - d.min(-1, keepdims=True)) / (2 * 14 ** 2))
    poids /= poids.sum(-1, keepdims=True)
    moyennes = {n: np.mean([hexa(c) for c in l]) for n, l in parties.items()}
    sortie = np.zeros_like(image)
    for k, n in enumerate(noms):
        couleur = hexa(cibles[n]) + (image.mean(-1) - moyennes[n])[..., None] * .9 if n in cibles else image
        sortie += poids[..., k:k + 1] * couleur
    SORTIE.mkdir(parents=True, exist_ok=True)
    Image.fromarray(sortie.clip(0, 255).astype("uint8")).save(SORTIE / f"{nom}.png", optimize=True)


for nom, cibles in SKINS.items():
    peindre(nom, cibles)
    print(nom)
