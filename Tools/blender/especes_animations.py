"""Les gestes des quatre espèces (Froggy, ouaouaron, rainette du Japon, dendrobate), faits par script sur leur propre
squelette (11 décembre 2026) : des poses cohérentes d'une espèce à l'autre, et un geste propre à chacune.

Pourquoi : rejoués par le retargeting humanoïde, les gestes de Froggy P (faits pour un corps très large, aux bras de
23 cm) laissaient les bras des espèces, plus minces, écartés comme en pose A, et grossissaient leurs gestes. Ici les
clés des gestes de P sont reprises telles quelles (mêmes poses clés, mêmes instants de jeu) et adaptées à chaque corps.

Faits appliqués (Docs/Recherches/especes-gestes-2026-12-11.md) ; ce sont des grenouilles HUMANOÏDES : du réel, on ne
garde qu'un trait par espèce, et seulement s'il se lit aussi comme un geste humain (consigne de Florent) :
- Zootopie : des animaux qui marchent debout, qui gardent la cadence de leur espèce et un ou deux traits ;
- Overwatch (GDC 2016) : la pose de repos dit la personnalité et la fonction ; on pousse les poses extrêmes ;
- le repos est la position d'où partent tous les gestes et où ils reviennent (J. Maine, Avalanche) ;
- le poids tient au rythme et à la posture : un lourd descend plus bas et sa tête traîne, un léger reste haut et sa
  tête mène (Animation Mentor) ;
- ouaouaron : les mâles territoriaux se tiennent en « posture haute », poumons gonflés, gorge jaune offerte → il
  bombe le torse ;
- rainette du Japon : au repos, les rainettes se ramassent, pattes serrées contre le corps → elle se fait petite
  (fondu) ;
- dendrobate : elle tapote des orteils arrière, de 50 à 166 tapes par minute, jusqu'à 255 sur des feuilles (Parrish &
  Fischer 2024) → elle tape du pied, 150 par minute (2,5 par seconde), quatre fois de suite.

Adaptation à chaque corps :
- bras : l'angle qui les ramène de la pose A du modèle le long du corps (avant-bras et main à 2,5 cm du ventre, des
  hanches et des cuisses) est MESURÉ sur le maillage ; il s'applique en entier aux bras le long du corps et s'efface
  quand un geste les lève (rien à l'horizontale), pour qu'un bras levé ait le même angle chez toutes ; les bras levés
  de côté et tenus (saut, croassement, gel) sont réduits, sinon ils faisaient une pose en T sur ces bras longs ;
- descentes, pas et sauts : multipliés par la longueur de jambe de l'espèce rapportée à celle de P (0,135 m) ;
- tempérament : profondeur des descentes, posture du dos et de la tête, largeur des appuis, ressort de la tête,
  roulis et rebond de la marche ;
- gorge : une forme « Gorge » gonfle la gorge du modèle lui-même (sa couleur, le jaune du ouaouaron), à la place du sac
  vocal de P ; les yeux des espèces sont peints, sans clignement ni expressions.

Lancer depuis la racine du projet (une espèce, ou toutes sans ESPECE ; CLIPS=Repos,Torgnole pour quelques clips) :
    FROGGY_ROOT=$PWD ESPECE=Froggy /Applications/Blender.app/Contents/MacOS/Blender -b -P Tools/blender/especes_animations.py
Entrées (hors git) : Captures/especes/5_rig/<Espece>/<espece>_rig.blend (especes_squelette.py).
Sorties (hors git) : Captures/especes/6_gestes/<Espece>/Froggy_<Espece>_<Clip>.fbx (le maillage dans Repos et dans
les clips qui font gonfler la gorge, le squelette seul ailleurs ; MAILLAGE=tous pour le mettre partout) et les rendus
de contrôle (rendus/<Clip>/<vue>_<k>.png, planche.json), que especes_planche.py assemble.
"""
import bpy, bmesh, copy, json, math, os
import numpy as np
from math import pi
from mathutils import Vector, Matrix

R = os.environ.get("FROGGY_ROOT", os.getcwd())
FPS = 30
JAMBE_P = 0.135                 # Froggy P : de la hanche (0,17 m) à la cheville (0,035 m)
SORTIES = os.environ.get("SORTIE_GESTES") or os.path.join(R, "Captures", "especes", "6_gestes")


def lier(ob):
    bpy.context.scene.collection.objects.link(ob)
    return ob


def _morceau(chemin, debut, fin):
    texte = open(chemin, encoding="utf-8").read()
    return texte[texte.index(debut):texte.index(fin)]


# Les gestes de P, repris tels quels : les cinq clips de base (froggy_p.py, de rot() à cibles_ik()) et les gestes de
# jeu (froggy_p_animations.py, canaux et clés). Rien n'est recopié : un geste retouché chez P l'est ici aussi.
exec(_morceau(os.path.join(R, "Tools", "blender", "froggy_p.py"), "def rot(axes):", "def animer(arm, cibles, nom"))
exec(open(os.path.join(R, "Tools", "blender", "froggy_p_animations.py"), encoding="utf-8").read())


# ---------------------------------------------------------------- les espèces
# bras : degrés pour ramener les bras le long du corps, mesurés le 11 décembre 2026 : l'avant-bras et la main
# s'arrêtent à 2,5 cm du ventre, des hanches et des cuisses. La main passe alors, depuis l'axe du corps, de 0,42 à
# 0,34 m pour Froggy, de 0,59 à 0,41 pour le ouaouaron, de 0,41 à 0,13 pour la rainette, de 0,56 à 0,31 pour la
# dendrobate. Le gros ventre rond de Froggy arrête son coude tôt.
# coude : avant-bras un peu plié vers l'avant ; descente : × les descentes du bassin ; posture : degrés ajoutés à tout
# (− : dos redressé, poitrine en avant ; tête − : menton levé) ; ecart : appuis élargis (m, chaque pied) ;
# tete : × la fréquence du ressort de la tête (< 1 : elle traîne, > 1 : elle mène) ; roulis, rebond : × ceux de la
# marche et de la course ; souffle : durée du repos (s).
ESPECES = {
    "Froggy": dict(bras=13, coude=-10, descente=1.0, posture={"Spine": -2, "Spine1": -1, "Head": -2}, ecart=0.0,
                   tete=1.0, roulis=1.0, rebond=1.0, souffle=3.0, geste="BondCharge"),
    "Ouaouaron": dict(bras=24, coude=-14, descente=1.3, posture={"Spine": -5, "Spine1": -3, "Head": -5}, ecart=.015,
                      tete=.8, roulis=1.5, rebond=.8, souffle=3.6, geste="CroassementTaureau"),
    "RainetteDuJapon": dict(bras=40, coude=-12, descente=.8, posture={"Spine": 3, "Head": 3}, ecart=-.004,
                            tete=1.25, roulis=.6, rebond=1.3, souffle=2.4, geste="Fondu"),
    "Dendrobate": dict(bras=35, coude=-10, descente=1.0, posture={"Spine": -3, "Head": -2}, ecart=.008,
                       tete=1.1, roulis=1.0, rebond=1.0, souffle=3.0, geste="PeauToxique"),
}
# Gonflement (m), demi-hauteur, demi-largeur de la gorge. À 4-5 cm, le gonflement ne se voyait pas sous ces gros ventres
# (planche du 11 décembre 2026) : doublé.
GORGE = {"Froggy": (.085, .075, .12), "Ouaouaron": (.11, .09, .17), "RainetteDuJapon": (.07, .065, .10),
         "Dendrobate": (.085, .075, .12)}
CLIPS_GORGE = {"Croassement", "CroassementTaureau"}
# Bras levés de côté et tenus : à l'horizontale sur les bras longs des espèces, ils faisaient une pose en T (planche
# du 11 décembre 2026 ; chez P, les bras courts restaient sous la tête). La levée de côté (ay) est réduite d'autant.
AMPLEUR_BRAS = {"Saut": .55, "Atterrissage": .55, "Croassement": .55, "Gele": .55, "DefaiteComique": .7}


def bosse(t, t0, monte, tenue, descend):
    """0 → 1 → 0 : monte en « monte » s, tient « tenue » s, redescend en « descend » s (lissé)."""
    if t < t0 or t > t0 + monte + tenue + descend: return 0.0
    if t < t0 + monte: u = (t - t0) / monte
    elif t < t0 + monte + tenue: return 1.0
    else: u = 1 - (t - t0 - monte - tenue) / descend
    return u * u * (3 - 2 * u)


def repos_espece(e, E):
    T = E["souffle"]

    def f(t):
        p = repos(t, T)
        s = .5 - .5 * math.cos(2 * pi * t / T)
        if e == "Ouaouaron":                                  # le torse gonfle à chaque souffle
            p["Spine1"] = p.get("Spine1", []) + [("X", -2.5 * s)]
            p["Head"] = p.get("Head", []) + [("X", -1.5 * s)]
        elif e == "RainetteDuJapon":                          # un coup d'œil de côté, la tête d'abord
            g = bosse(t, .55, .10, .55, .18)
            p["Head"] = p.get("Head", []) + [("Z", 24 * g), ("Y", -5 * g)]
            p["Spine1"] = p.get("Spine1", []) + [("Z", 6 * bosse(t, .62, .14, .45, .2))]
        elif e == "Dendrobate":                               # tape du pied droit : 4 tapes à 2,5 par seconde
            tape = .5 - .5 * math.cos(2 * pi * 2.5 * (t - 1.1)) if 1.1 <= t <= 1.1 + 4 / 2.5 else 0.0
            p["_piedRight"] = ((0, 0, 0), [("X", -16 * tape)])
            p["Head"] = p.get("Head", []) + [("Y", 4 * bosse(t, 1.0, .2, 1.4, .3))]
        return p
    return f


def bras_reduits(v, k):
    v = dict(v); v["ay"] *= k
    return v


def bras_sur_la_tete(arm, corps, E):
    """Porter : la levée du bras (ay, ax) et le pli du coude (fx) qui posent la main au sommet de la tête, à 10 cm de
    l'axe, là où tient la pile de cookies. Chez P, ay 72 suffisait (bras de 23 cm sous une tête de 84 cm de large) ;
    les bras des espèces sont plus longs. Recherche sur une grille, en cinématique directe du côté gauche."""
    b = arm.data.bones
    S, C, T = b["LeftArm"].head_local, b["LeftForeArm"].head_local, b["LeftHand"].tail_local
    gi = corps.vertex_groups["Head"].index
    haut = max(v.co.z for v in corps.data.vertices if any(g.group == gi and g.weight > .5 for g in v.groups))
    cible = Vector((.10, 0, haut - .02))
    meilleur = None
    for ay in range(60, 181, 4):
        for ax in range(-40, 21, 5):
            R1 = rot([("Y", abaissement(E, ay)), ("Y", -ay), ("X", ax)])
            for fx in range(-140, 1, 4):
                R2 = rot([(E["charniere"]["Left"], E["coude"] + fx)])
                d = (S + R1 @ (C - S) + R1 @ R2 @ (T - C) - cible).length
                if meilleur is None or d < meilleur[0]: meilleur = (d, ay, ax, fx)
    return meilleur


# ---------------------------------------------------------------- la foulée de course
# Avant le 12 décembre 2026, « Course » sortait de allure(), comme la marche, avec des chiffres à peine plus grands :
# pieds à 8 cm du sol, buste presque droit, 38 % d'appui. Florent : « j'ai toujours pas ma grenouille qui court ».
# Ce qui fait une course (Docs/Recherches/course-2026-12-12.md) : un temps en l'air entre deux appuis (un sprinteur ne
# touche le sol que 21 % de la foulée, à 4,5 pas par seconde), le talon qui remonte derrière, le genou lancé devant, le
# buste penché, les coudes pliés. COURSE=avant rend l'ancienne (le clip « CourseAvant » d'Unity).
COURSE_AVANT = os.environ.get("COURSE") == "avant"
T_COURSE = 12 / FPS             # 5 pas par seconde : des jambes courtes tournent plus vite


def par_cycle(cles, ph):
    """Interpole en douceur (Catmull-Rom, sans raccord visible) des clés périodiques [(phase, (valeurs…))…]."""
    n = len(cles); ph %= 1
    i = max((k for k in range(n) if cles[k][0] <= ph), default=-1)
    def cle(k): return cles[k % n][0] + k // n, np.array(cles[k % n][1], float)
    (t0, p0), (t1, p1), (t2, p2), (t3, p3) = (cle(k) for k in range(i - 1, i + 3))
    u = (ph - t1) / (t2 - t1); d = t2 - t1
    m1, m2 = (p2 - p0) / (t2 - t0) * d, (p3 - p1) / (t3 - t1) * d
    return (2*u**3 - 3*u**2 + 1) * p1 + (u**3 - 2*u**2 + u) * m1 + (-2*u**3 + 3*u**2) * p2 + (u**3 - u**2) * m2


def foulee(t, E, appui=.26, devant=.075, derriere=.080, talon=.034, genou=.054, bond=.020, bas=.002, roulis=5, lacet=12,
           penche=44, balancier=55, coude=-85, tete=-30):
    """Une course, sur place. Distances à la taille de P (multipliées par kj), angles en degrés. talon : de combien
    les orteils quittent le sol quand il remonte derrière ; genou : pareil quand la jambe est lancée devant ; bond : ± du bassin, au
    plus bas au milieu de l'appui, au plus haut en l'air. La poussée se fait sur la pointe : la cheville monte de ce que
    le pied (E["pied"], mesuré) demande, sinon ces longs orteils s'enfonçaient de 5 cm."""
    phi = (t / T_COURSE) % 1; w = 2 * pi * phi
    vol = 1 - appui
    cles = [(0, (-devant, 0, -8)), (appui * .5, (.5 * (derriere - devant), 0, 2)), (appui, (derriere, 0, 38)),
            (appui + .22 * vol, (derriere * 1.15, talon, 62)), (appui + .45 * vol, (.012, talon * .8, 46)),
            (appui + .72 * vol, (-devant * 1.2, genou, 8)), (appui + .90 * vol, (-devant * 1.25, .020, -10))]
    longueur, cheville, arriere = E["pied"]
    p = {}
    for cote, dec in (("Left", 0), ("Right", .5)):
        y, z, incl = par_cycle(cles, phi + dec)
        a = math.radians(float(incl))                          # cheville levée : les orteils (ou le talon) posés au sol
        pointe = ((longueur if a > 0 else arriere) * abs(math.sin(a)) - cheville * (1 - math.cos(a))) / E["kj"]
        p["_pied" + cote] = ((0, float(y), max(float(z), 0.0) + max(pointe, 0.0)), [("X", float(incl))])
    g = math.cos(w - pi * appui)                               # +1 au milieu de l'appui gauche, −1 du droit
    hop = -math.cos(2 * (w - pi * appui))                      # −1 au milieu d'un appui, +1 en l'air
    elan = math.cos(w)                                         # +1 pied gauche devant
    p["_bassin"] = (.008 * g, -.010, bas + bond * hop)
    p["Hips"] = [("X", .35 * penche), ("Y", roulis * g), ("Z", -lacet * elan)]   # la hanche suit la jambe lancée
    p["Spine"] = [("X", .45 * penche - 3 * hop), ("Y", -.7 * roulis * g), ("Z", 1.3 * lacet * elan)]
    p["Spine1"] = [("X", .2 * penche), ("Y", -.3 * roulis * g), ("Z", .6 * lacet * elan)]
    retard = -math.cos(2 * (w - pi * appui) - .7)              # la tête suit avec un temps de retard, le regard devant
    p["Head"] = [("X", tete + 3 * retard), ("Z", -.9 * lacet * elan)]
    bras(p, balancier * elan - 5, 8, coude - 18 * elan, ("Left", 1))    # bras et jambe opposés
    bras(p, -balancier * elan - 5, 8, coude + 18 * elan, ("Right", -1))
    return p


def clips_base(e, E):
    r, b = E["roulis"], E["rebond"]
    return [
        ("Repos", E["souffle"], True, repos_espece(e, E)),
        ("Marche", .8, True, lambda t: allure(t, .8, .6, .065, .045, .006 * b, 6 * r, 5, 4, 20, -12, 0)),
        ("Course", 16 / FPS, True,
         lambda t: allure(t, 16 / FPS, .38, .085, .085, .014 * b, 4 * r, 8, 12, 45, -45, -10)),
        ("Saut", .8, False, lambda t: depuis_params(bras_reduits(par_cles(SAUT, t), AMPLEUR_BRAS["Saut"]))),
        ("Victoire", 2.0, False, victoire),
    ]


# ---------------------------------------------------------------- les gestes d'espèce (en canaux, comme CLIPS_JEU)
def extra_charge(t, v):
    tremble(t, v, .32, .72, {"sz": .5, "hx": .6, "gay": 1, "day": -1}, 12, 1.4)    # la détente se charge


def extra_taureau(t, v):
    tremble(t, v, .40, .80, {"hx": 1, "sz": .6, "sx": .6}, 9, 1.8)                 # le chant, plus grave


def extra_toxique(t, v):
    tremble(t, v, .30, .64, {"sz": 1, "hy": .5, "gay": 2, "day": -2}, 13, 2.0)      # la peau « transpire » son poison


GESTES_ESPECE = {
    # Froggy : bond chargé (maintenir pour sauter plus haut). Ramassée, bras en arrière, la détente se charge, puis
    # bras lancés vers le haut et pattes repliées en l'air.
    "BondCharge": {"nom": "BondCharge", "duree": 1.2, "boucle": False, "extra": extra_charge,
                   "ressorts": {"hx": (4.5, .5), "ay": (6, .5)},
                   "cles": [(0, NEUTRE),
                            (.30, {"bz": -.075, "sx": 22, "bp": 6, "hx": 2, "ax": 50, "ay": 20, "fx": -20, "c": 6},
                             "out"),
                            (.72, {"tenir": True, "bz": -.085, "sx": 25}),
                            (.84, {"bz": .06, "by": -.02, "sx": -8, "bp": -4, "hx": -14, "ax": -150, "ay": 30,
                                   "fx": -10, "c": 15, "pz": .03, "pp": 40}, "in"),
                            (1.02, {"bz": .07, "sx": -2, "hx": -8, "ax": -60, "ay": 70, "fx": -30, "c": 6,
                                    "pz": .10, "py": -.02, "pp": -10}, "out"),
                            (1.2, {"tenir": True})]},
    # Ouaouaron : croassement de taureau. Il tape du pied, puis bombe le torse, bras pliés écartés, menton levé :
    # la gorge jaune gonfle. Le son part à 0,30 s, comme le croassement de toutes.
    "CroassementTaureau": {"nom": "CroassementTaureau", "duree": 1.3, "boucle": False, "extra": extra_taureau,
                           "ressorts": {"hx": (4, .5), "ay": (5, .55)},
                           "cles": [(0, NEUTRE),
                                    (.18, {"bz": -.03, "sx": 10, "hx": 8, "ax": 10, "ay": 25, "fx": -30, "c": 4,
                                           "gpz": .05, "gpy": -.01, "gpp": 10}, "inout"),
                                    (.27, {"gpz": 0, "gpy": 0, "gpp": 0, "bz": -.045}, "in"),
                                    (.30, {"tenir": True, "gorge": 0}),
                                    (.40, {"bz": .02, "sx": -16, "bp": -4, "hx": -24, "ay": 55, "fx": -75, "ax": 10,
                                           "az": -10, "c": 16}, "in"),
                                    (.52, {"gorge": 1}, "out"),
                                    (.66, {"gorge": 1}),
                                    (.70, {"tenir": True, "sx": -18}),
                                    (.80, {"gorge": 0}, "in"),
                                    (.90, {"bz": -.02, "sx": 6, "hx": 6, "ay": 25, "fx": -20, "az": 0, "c": 0}, "out"),
                                    (1.1, {"_repos": True, "bz": -.012}, "inout"),
                                    (1.3, NEUTRE, "inout")]},
    # Rainette du Japon : fondu (le camouflage). Un coup d'œil, puis elle se fait toute petite : accroupie, avant-bras
    # repliés devant elle, tête rentrée. Pose tenue tant que dure le camouflage.
    "Fondu": {"nom": "Fondu", "duree": .6, "boucle": False, "ressorts": {"hx": (5, .5), "hz": (5, .5)},
              "cles": [(0, NEUTRE),
                       (.10, {"bz": .01, "sx": -4, "hx": -6, "hz": 25}, "out"),
                       (.34, {"bz": -.10, "sx": 30, "bp": 8, "hx": 25, "hz": 0, "ax": -35, "ay": -4, "az": -30,
                              "fx": -95, "c": 10}, "inout"),
                       (.6, {"tenir": True, "bz": -.105, "sx": 32})]},
    # Dendrobate : peau toxique. Elle ouvre grand les bras, poitrine en avant (« regarde mes couleurs »), la peau
    # frissonne, puis elle revient au repos.
    "PeauToxique": {"nom": "PeauToxique", "duree": 1.0, "boucle": False, "extra": extra_toxique,
                    "ressorts": {"hx": (4.5, .5), "ay": (6, .5)},
                    "cles": [(0, NEUTRE),
                             (.12, {"bz": -.04, "sx": 12, "hx": 6, "ay": 10, "ax": 15, "fx": -20}, "out"),
                             (.30, {"bz": .02, "sx": -10, "bp": -3, "hx": -12, "ay": 95, "ax": -10, "fx": -15,
                                    "c": 12}, "in"),
                             (.64, {"tenir": True}),
                             (.82, {"_repos": True, "bz": -.01, "sx": 2}, "inout"),
                             (1.0, NEUTRE, "inout")]},
}


# ---------------------------------------------------------------- d'une pose de P à une pose de l'espèce
def pose_de_canaux(v):
    """Les canaux de froggy_p_animations (poser2) en pose par os, au format de froggy_p.poser."""
    q = {"Hips": [("X", v["bp"]), ("Y", v["br"]), ("Z", v["bw"])],
         "Spine": [("X", .55 * v["sx"]), ("Y", .55 * v["sy"]), ("Z", .5 * v["sz"])],
         "Spine1": [("X", .45 * v["sx"]), ("Y", .45 * v["sy"]), ("Z", .5 * v["sz"])],
         "Neck": [("X", .3 * v["hx"]), ("Y", .3 * v["hy"]), ("Z", .3 * v["hz"])],
         "Head": [("X", .7 * v["hx"]), ("Y", .7 * v["hy"]), ("Z", .7 * v["hz"])],
         "_bassin": (v["bx"], v["by"], v["bz"]), "_lie": v["lie"], "_formes": {"Gorge": v["gorge"]}}
    for c, s, k in COTES:
        q[c + "Shoulder"] = [("Y", -s * v[k + "c"])]
        q[c + "Arm"] = [("TW", v.get(k + "tw", 0.0)), ("Y", -s * v[k + "ay"]), ("X", v[k + "ax"]),
                      ("Z", s * v[k + "az"])]
        q[c + "ForeArm"] = [("X", v[k + "fx"])]
        q[c + "Hand"] = [("X", v[k + "mx"])]
        q["_pied" + c] = ((s * v[k + "px"], v[k + "py"], v[k + "pz"]), [("X", v[k + "pp"]), ("Z", s * v[k + "pw"])])
    return q


def abaissement(E, ay):
    """Les bras ramenés le long du corps tant qu'ils y sont ; la correction s'efface quand le geste les lève, et
    disparaît à l'horizontale (ay ≥ 90°) : un bras levé (victoire, coup reçu) garde le même angle chez toutes. Sinon
    la rainette et la dendrobate, plus corrigées, levaient la victoire à l'horizontale et Froggy en V (planche du
    11 décembre 2026)."""
    return E["bras"] * max(0.0, min(1.0, 1 - ay / 90))


def adapter(p, E):
    """Une pose de P sur le corps de l'espèce : bras le long du corps, déplacements à la longueur de jambe, posture."""
    q = {k: (list(v) if isinstance(v, list) else v) for k, v in p.items()}
    kj = E["kj"]
    x, y, z = q.get("_bassin", (0, 0, 0))
    if z < 0: z *= E["descente"]
    q["_bassin"] = (x * kj, y * kj, z * kj)
    for c, s in (("Left", 1), ("Right", -1)):
        d, axes = q.get("_pied" + c, ((0, 0, 0), []))
        q["_pied" + c] = (tuple(Vector(d) * kj + Vector((s * E["ecart"], 0, 0))), axes)
        ay = -s * sum(deg for axe, deg in q.get(c + "Arm", []) if axe == "Y")      # la levée de côté du geste
        ab = abaissement(E, ay)
        # « TW » : le haut du bras tourne sur lui-même (sur son axe une fois abaissé) ; le coude plie autour d'un axe
        # fixe du bras, et sans cette rotation la main ne revient pas vers le corps (poings sur les hanches)
        tw = sum(deg for axe, deg in q.get(c + "Arm", []) if axe == "TW")
        reste = [(axe, deg) for axe, deg in q.get(c + "Arm", []) if axe != "TW"]
        torsion = [(rot([("Y", s * ab)]) @ E["axe"][c], s * tw)] if tw else []
        q[c + "Arm"] = [("Y", s * ab)] + torsion + reste
        # le coude plie autour de sa charnière (E["charniere"]) : chez P, autour de l'axe gauche-droite du monde
        ch = E["charniere"][c]
        q[c + "ForeArm"] = [(ch, deg) for axe, deg in [("X", E["coude"])] + q.get(c + "ForeArm", [])
                            if axe == "X"] + [(axe, deg) for axe, deg in q.get(c + "ForeArm", []) if axe != "X"]
    for os_, deg in E["posture"].items():
        q[os_] = q.get(os_, []) + [("X", deg)]
    return q


def poser_espece(arm, cibles, formes, q, f):
    for nom, pb in arm.pose.bones.items():
        repos_ = arm.data.bones[nom].matrix_local.to_3x3()
        qq = (repos_.inverted() @ rot(q.get(nom, [])) @ repos_).to_quaternion()
        if pb.rotation_quaternion.dot(qq) < 0: qq.negate()
        pb.rotation_quaternion = qq; pb.keyframe_insert("rotation_quaternion", frame=f)
    hb = arm.pose.bones["Hips"]; repos_h = arm.data.bones["Hips"].matrix_local
    dep = Vector(q.get("_bassin", (0, 0, 0)))
    hb.location = repos_h.to_3x3().inverted() @ dep; hb.keyframe_insert("location", frame=f)
    W = rot(q.get("Hips", [])); pivot = repos_h.translation
    L = max(0.0, min(1.0, q.get("_lie", 0.0)))
    for c, cible in cibles.items():                       # pieds tenus au sol, ou portés par le bassin (nage, vol)
        d, axes = q.get("_pied" + c, ((0, 0, 0), []))
        repos_ = arm.data.bones[c + "Foot"].matrix_local
        Rp = rot(axes) @ repos_.to_3x3()
        au_sol = repos_.translation + Vector(d)
        porte = pivot + dep + W @ (repos_.translation + Vector(d) - pivot)
        cible.location = au_sol.lerp(porte, L)
        qq = Rp.to_quaternion().slerp((W @ Rp).to_quaternion(), L)
        if cible.rotation_quaternion.dot(qq) < 0: qq.negate()
        cible.rotation_quaternion = qq
        cible.keyframe_insert("location", frame=f); cible.keyframe_insert("rotation_quaternion", frame=f)
    for kb in formes:
        kb.value = max(0.0, min(1.0, q.get("_formes", {}).get(kb.name, 0.0))); kb.keyframe_insert("value", frame=f)


# ---------------------------------------------------------------- la gorge
def gorge(corps, contour, arm, e):
    """Forme « Gorge » sur le corps et sur la coque du contour (mêmes sommets) : la gorge, sous la bouche, devant le
    cou, gonfle le long des normales et un peu vers l'avant. Centre à 2 cm sous la tête de l'os Head (mesuré sur les
    profils le 11 décembre 2026 : la gorge des quatre est entre 0,62 et 0,84 m)."""
    A, hz, hx = GORGE[e]
    zc = arm.data.bones["Head"].head_local.z - .02
    me = corps.data
    P = np.array([v.co[:] for v in me.vertices]); N = np.array([v.normal[:] for v in me.vertices])
    bande = (np.abs(P[:, 2] - zc) < hz) & (np.abs(P[:, 0]) < .05)
    avant = P[bande, 1].min()                              # le devant de la gorge (vers −Y)
    wz = np.clip(1 - ((P[:, 2] - zc) / hz) ** 2, 0, 1)
    wx = np.clip(1 - (P[:, 0] / hx) ** 2, 0, 1)
    wy = np.clip(1 - (P[:, 1] - avant) / .06, 0, 1)        # seulement la peau de devant, sur 6 cm
    wn = np.clip(-N[:, 1] * 1.5, 0, 1)                     # tournée vers l'avant
    w = np.sqrt(wz * wx) * wy * wn                         # une poche ronde plutôt qu'une pointe
    dirs = N * .6 + np.array([0, -.8, -.15])
    dirs /= np.linalg.norm(dirs, axis=1, keepdims=True)
    D = dirs * (A * w)[:, None]
    for ob in (corps, contour):
        if ob.data.shape_keys is None: ob.shape_key_add(name="Basis", from_mix=False)
        k = ob.shape_key_add(name="Gorge", from_mix=False)
        base = np.array([v.co[:] for v in ob.data.vertices])
        co = (base + D).astype(np.float32).ravel()
        k.data.foreach_set("co", co)
    return int((w > .05).sum())


# ---------------------------------------------------------------- animer, exporter, photographier
def animer(arm, cibles, objets_formes, corps, nom, n, poses, sol):
    for o in [arm, *cibles.values()]:
        o.animation_data_create(); o.animation_data.action = bpy.data.actions.new(nom if o is arm else f"{nom}_{o.name}")
    formes = []
    for ob in objets_formes:
        cle = ob.data.shape_keys
        if cle is None: continue
        cle.animation_data_create(); cle.animation_data.action = bpy.data.actions.new(f"{nom}_Formes_{ob.name}")
        formes += list(cle.key_blocks[1:])
    for f, q in enumerate(poses): poser_espece(arm, cibles, formes, q, f + 1)
    sc = bpy.context.scene; sc.frame_start, sc.frame_end = 1, n
    # la cadence écrite dans le FBX : sans elle, le fichier du rig gardait les 24 images/s de Blender et Unity jouait
    # chaque geste 25 % trop lentement (torgnole de 0,73 s lue en 0,92 s, vu le 11 décembre 2026)
    sc.render.fps, sc.render.fps_base = FPS, 1.0
    corr = {}
    for t0, t1, mode in sol:                              # au sol : le corps posé dessus, jamais dessous
        for f in range(n):
            if t0 <= f / FPS <= t1:
                sc.frame_set(f + 1); bas = point_bas(corps)
                corr[f] = -bas if (mode == "contact" or bas < 0) else 0.0
    fs = sorted(corr)
    for i, f in enumerate(fs):
        voisins = [corr[g] for g in fs[max(0, i - 1):i + 2]]
        x, y, z = poses[f]["_bassin"]
        poses[f]["_bassin"] = (x, y, z + sum(voisins) / len(voisins))
        poser_espece(arm, cibles, formes, poses[f], f + 1)


def exporter(arm, objets, chemin):
    bpy.ops.object.select_all(action="DESELECT")
    for o in [arm, *objets]: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=chemin, use_selection=True,
                             object_types={"ARMATURE", "MESH"} if objets else {"ARMATURE"},
                             add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=False,
                             bake_anim_use_nla_strips=False, bake_anim_use_all_bones=True,
                             bake_anim_simplify_factor=0, bake_anim_force_startend_keying=True,
                             path_mode="RELATIVE", embed_textures=False)


def scene_rendu():
    sc = bpy.context.scene; sc.render.engine = "BLENDER_WORKBENCH"; sh = sc.display.shading
    sh.light = "STUDIO"; sh.color_type = "TEXTURE"; sh.show_backface_culling = True
    sc.render.resolution_x, sc.render.resolution_y = 240, 280
    if sc.world is None: sc.world = bpy.data.worlds.new("Monde")
    sc.world.color = (.35, .35, .35)
    cam = bpy.data.objects.get("CamGestes") or lier(bpy.data.objects.new("CamGestes", bpy.data.cameras.new("CamGestes")))
    sc.camera = cam; cam.data.type = "ORTHO"
    return cam


VUES_GESTES = {"face": (-90, 6), "dos": (90, 14), "profil": (0, 6)}
EAU = {"Nage", "Plongeon", "SortieEau"}


def photographier(cam, dossier, nom, n, boucle):
    sc = bpy.context.scene
    d = os.path.join(dossier, "rendus", nom); os.makedirs(d, exist_ok=True)
    vues = ("profil", "dos") if nom in EAU or nom == "Course" else (("face", "profil", "dos") if nom in CLIPS_GORGE else ("face", "dos"))
    ortho, c = (2.1, Vector((0, -.35, .45))) if nom in EAU else (1.6, Vector((0, 0, .55)))
    k_max = 5
    temps = []
    for k in range(k_max):
        f = 1 + round((n - 1) * (k / k_max if boucle else k / (k_max - 1)))
        temps.append(round((f - 1) / FPS, 3))
        sc.frame_set(f)
        for vue in vues:
            az, el = VUES_GESTES[vue]; aa, ee = math.radians(az), math.radians(el)
            cam.location = c + Vector((math.cos(aa) * math.cos(ee), math.sin(aa) * math.cos(ee), math.sin(ee))) * 6
            cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler()
            cam.data.ortho_scale = ortho
            sc.render.filepath = os.path.join(d, f"{vue}_{k}.png"); bpy.ops.render.render(write_still=True)
    if nom in CLIPS_GORGE:                                # gros plan de trois quarts : la gorge au repos, puis gonflée
        sc.render.resolution_x = sc.render.resolution_y = 420
        for k, t in enumerate((0.0, .60)):
            sc.frame_set(1 + round(t * FPS))
            aa, ee = math.radians(-35), math.radians(-4); c2 = Vector((0, -.1, .74))
            cam.location = c2 + Vector((math.cos(aa) * math.cos(ee), math.sin(aa) * math.cos(ee), math.sin(ee))) * 6
            cam.rotation_euler = (c2 - cam.location).to_track_quat("-Z", "Y").to_euler()
            cam.data.ortho_scale = .62
            sc.render.filepath = os.path.join(d, f"gorge_{k}.png"); bpy.ops.render.render(write_still=True)
        sc.render.resolution_x, sc.render.resolution_y = 240, 280
    json.dump({"vues": list(vues), "temps": temps}, open(os.path.join(d, "planche.json"), "w"))


def preparer(e):
    """Ouvre le squelette de l'espèce et mesure ce que ses gestes demandent (longueur de jambe, axe des bras)."""
    E = dict(ESPECES[e])
    bpy.ops.wm.open_mainfile(filepath=os.path.join(R, "Captures", "especes", "5_rig", e, e.lower() + "_rig.blend"))
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    corps = bpy.data.objects[e]; contour = bpy.data.objects["Contour"]
    for pb in arm.pose.bones: pb.rotation_mode = "QUATERNION"
    b = arm.data.bones
    jambe = (b["LeftUpLeg"].head_local - b["LeftFoot"].head_local).length
    E["kj"] = jambe / JAMBE_P
    noms = {g.index: g.name for g in corps.vertex_groups}                  # le pied : devant de la cheville, sa hauteur
    pied_ = [v.co for v in corps.data.vertices
             if v.groups and noms[max(v.groups, key=lambda g: g.weight).group] in ("LeftFoot", "LeftToeBase")]
    chev = b["LeftFoot"].head_local
    E["pied"] = (chev.y - min(c.y for c in pied_), chev.z - min(c.z for c in pied_), max(c.y for c in pied_) - chev.y)
    E["axe"] = {c: (b[c + "ForeArm"].head_local - b[c + "Arm"].head_local).normalized() for c in ("Left", "Right")}
    # La charnière du coude. Chez P, l'avant-bras plie autour de l'axe gauche-droite du monde (« X ») ; sur les bras en
    # biais des espèces (pose A), cet axe fait 50° avec l'avant-bras, qui tourne alors en cône et part sur le côté au
    # lieu de l'avant (marche aux bras en anse, course aux bras à l'horizontale : planche du 11 décembre 2026). La vraie
    # charnière est perpendiculaire à l'avant-bras et à l'avant (−Y) ; CARACTERE=non garde l'axe de P.
    avant = Vector((0, -1, 0))
    E["charniere"] = {c: (avant.cross(b[c + "Hand"].head_local - b[c + "ForeArm"].head_local).normalized()
                          if os.environ.get("CARACTERE") != "non" else Vector((1, 0, 0))) for c in ("Left", "Right")}
    return E, arm, corps, contour, jambe


def animation(cam, dossier, nom, n):
    """Une image sur deux (15 par seconde), de trois quarts face (de profil dans l'eau), pour juger le mouvement en
    GIF (especes_planche.py gif) : une planche d'instants ne dit ni le rythme ni le poids."""
    sc = bpy.context.scene
    d = os.path.join(dossier, "rendus", nom, "anim"); os.makedirs(d, exist_ok=True)
    for f in os.listdir(d): os.remove(os.path.join(d, f))
    eau = nom in EAU
    az, el = (0, 6) if eau else (-60, 8)
    c = Vector((0, -.35, .45)) if eau else Vector((0, 0, .55))
    aa, ee = math.radians(az), math.radians(el)
    cam.location = c + Vector((math.cos(aa) * math.cos(ee), math.sin(aa) * math.cos(ee), math.sin(ee))) * 6
    cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler()
    cam.data.ortho_scale = 2.1 if eau else 1.6
    for i, f in enumerate(range(1, n + 1, 2)):
        sc.frame_set(f)
        sc.render.filepath = os.path.join(d, f"{i:03d}.png"); bpy.ops.render.render(write_still=True)


def gestes(e):
    E, arm, corps, contour, jambe = preparer(e)
    n_gorge = gorge(corps, contour, arm, e)
    cibles = cibles_ik(arm)
    dossier = os.path.join(SORTIES, e); os.makedirs(dossier, exist_ok=True)
    cam = scene_rendu()
    voulus = [c for c in os.environ.get("CLIPS", "").split(",") if c]
    tous = [("base", c) for c in clips_base(e, E)] + [("jeu", c) for c in CLIPS_JEU] + \
           [("jeu", GESTES_ESPECE[E["geste"]])]
    if os.environ.get("CARACTERE") != "non":          # le caractère de l'espèce remplace les gestes de P adaptés
        car = caractere(e, E, arm, corps)
        tous = [car.pop(c[0] if g == "base" else c["nom"], (g, c)) for g, c in tous] + list(car.values())
    bilan = {"espece": e, "jambe": round(jambe, 3), "kj": round(E["kj"], 2), "sommets_gorge": n_gorge, "clips": {}}
    for genre, c in tous:
        nom = c[0] if genre == "base" else c["nom"]
        if voulus and nom not in voulus: continue
        if genre == "base":
            _, duree, boucle, fonction = c
            n = round(duree * FPS) + 1
            poses = [adapter(fonction(f / FPS), E) for f in range(n)]
            sol = []
        else:
            clip = copy.deepcopy(c)
            if nom == "Porter" and not clip.get("caractere"):
                d, ay, ax, fx = bras_sur_la_tete(arm, corps, E)
                clip["cles"] = [(0, {"bz": -.012, "sx": 3, "hx": -3, "ay": ay, "ax": ax, "fx": fx, "c": 6})]
                bilan["porter"] = {"ay": ay, "ax": ax, "fx": fx, "ecart_main_m": round(d, 3)}
            clip["ressorts"] = {k: (fr * E["tete"] if k.lstrip("gd") in ("hx", "hy", "hz") else fr, am)
                                for k, (fr, am) in clip.get("ressorts", {}).items()}
            boucle = clip["boucle"]
            seq = echantillons(clip)
            for v in seq:
                for k in ("gay", "day"): v[k] *= 1.0 if clip.get("caractere") else AMPLEUR_BRAS.get(nom, 1.0)
            poses = [adapter(pose_de_canaux(v), E) for v in seq]
            n = len(poses)
            sol = clip.get("sol", [])
        animer(arm, cibles, (corps, contour), corps, nom, n, poses, sol)
        # le maillage voyage avec tout clip qui gonfle la gorge (la forme « Gorge » n'est jouée que s'il est là)
        gonfle = any(abs(p.get("_formes", {}).get("Gorge", 0.0)) > 1e-3 for p in poses)
        maillage = nom == "Repos" or nom in CLIPS_GORGE or gonfle or os.environ.get("MAILLAGE") == "tous"
        exporter(arm, (corps, contour) if maillage else (), os.path.join(dossier, f"Froggy_{e}_{nom}.fbx"))
        photographier(cam, dossier, nom, n, boucle)
        if os.environ.get("ANIM"): animation(cam, dossier, nom, n)
        bilan["clips"][nom] = {"images": n, "boucle": boucle, "maillage": maillage}
        print("GESTE", e, nom, n, "images")
    bilan["bras"] = JOURNAL_BRAS.get(e, {}) if os.environ.get("CARACTERE") != "non" else {}
    json.dump(bilan, open(os.path.join(dossier, "bilan.json"), "w"), indent=1)
    print("ESPECE", e, "jambe", round(jambe, 3), "kj", round(E["kj"], 2), "gorge", n_gorge, "sommets",
          "porter", bilan.get("porter"))


# Le caractère de chaque espèce (sa pose de repos, sa démarche, ses victoires et défaites…), sauf CARACTERE=non.
exec(open(os.path.join(R, "Tools", "blender", "especes_caracteres.py"), encoding="utf-8").read())

if __name__ == "__main__":
    for e in ([os.environ["ESPECE"]] if os.environ.get("ESPECE") else list(ESPECES)):
        gestes(e)
    print("OK")
