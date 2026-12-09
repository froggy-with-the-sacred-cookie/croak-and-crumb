"""La pose des trois contours de l'arène (VITRINE=arene, 76 × 56 m) : muraille simple, muraille artisanale, bordure de
bambous. Les modules existent déjà (muraille_jardin.py, muraille_artisanale.py, bordure_bambous.py) : seule leur place
change, alors ce script n'a pas besoin de Blender. Il refait la pose de muraille_jardin.py (même tirage, graine 77 ;
la porte au milieu du sud) sur les bornes de disposition_jardin_arene.json, puis la renomme pour les deux autres
contours, comme le font muraille_artisanale.py et bordure_bambous.py. À lancer après vitrine_jardin.py (VITRINE=arene) :
    python3 Tools/blender/muraille_pose_arene.py
Écrit muraille_jardin_arene.json, muraille_jardin_arene_artisan.json et muraille_jardin_arene_bambous.json."""
import json, os, random

RACINE = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
VITRINE = os.path.join(RACINE, "Assets", "Froggy", "Vitrine")
L, W_SOCLE = 4.0, .6          # longueur d'un module, demi-épaisseur du soubassement (muraille_jardin.py)

X0, X1, Y0, Y1 = json.load(open(os.path.join(VITRINE, "disposition_jardin_arene.json")))["bornes"]
for v, cote in ((X1 - X0, "x"), (Y1 - Y0, "y")):
    assert abs(v / L - round(v / L)) < 1e-6, f"le côté {cote} ({v} m) n'est pas un multiple de {L} m"
assert round((X1 - X0) / L) % 2 == 1, "un nombre impair de modules au sud : sinon la porte n'est pas au milieu"

pose = []
rnd = random.Random(77)
for y, sens in ((Y0 - W_SOCLE, 0), (Y1 + W_SOCLE, 180)):
    for k in range(round((X1 - X0) / L)):
        nom = rnd.choice(("Muraille_Mur_1", "Muraille_Mur_2")); rot = sens + rnd.choice((0, 180))
        if sens == 0 and k == round((X1 - X0) / L) // 2: nom = "Muraille_Porte"
        pose.append((nom, X0 + L * (k + .5), y, rot))
for x, sens in ((X0 - W_SOCLE, 90), (X1 + W_SOCLE, 270)):
    for k in range(round((Y1 - Y0) / L)):
        pose.append((rnd.choice(("Muraille_Mur_1", "Muraille_Mur_2")), x, Y0 + L * (k + .5), sens + rnd.choice((0, 180))))
for x in (X0 - W_SOCLE, X1 + W_SOCLE):
    for y in (Y0 - W_SOCLE, Y1 + W_SOCLE): pose.append(("Muraille_Angle", x, y, 0))

pieces = [dict(nom=n, pos=[round(x, 3), 0.0, round(y, 3)], lacet=round(-r % 360, 2)) for n, x, y, r in pose]
artisan = [dict(p, nom=p["nom"].replace("Muraille_", "Muraille_Artisan_")) for p in pieces]
bambous_noms = {"Muraille_Mur_1": "Bordure_Bambous_1", "Muraille_Mur_2": "Bordure_Bambous_2",
                "Muraille_Porte": "Bordure_Bambous_1", "Muraille_Angle": "Bordure_Bambous_Angle"}
bambous = [dict(p, nom=bambous_noms[p["nom"]]) for p in pieces]
for suffixe, liste in (("", pieces), ("_artisan", artisan), ("_bambous", bambous)):
    with open(os.path.join(VITRINE, f"muraille_jardin_arene{suffixe}.json"), "w") as fh:
        json.dump(dict(pieces=liste), fh, indent=1, ensure_ascii=False)
print(f"muraille de l'arène : {len(pieces)} pièces, contour de {2 * (X1 - X0 + Y1 - Y0):.0f} m")
