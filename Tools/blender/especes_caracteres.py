"""Le caractère de chaque espèce, joué dans ses gestes (11 décembre 2026 ; Florent : « Essaye de donner une vraie âme à
chaque personnage »). Exécuté par especes_animations.py (exec), après ses outils ; CARACTERE=non le coupe (les gestes
de P adaptés au corps, comme avant).

D'où viennent les caractères : les fiches et les poses des concepts VALIDÉS (Captures/especes/2_concepts/prompt_*.txt),
rien d'autre. Fiche de chaque personnage, et ce qui reste une proposition : Docs/Design/CARACTERES.md.
- Froggy, le héros : joyeux, curieux, « saute d'abord et réfléchit ensuite », un peu maladroit (poing levé, prêt à
  partir ; salue avec un grand sourire ; mains sur les hanches, fier).
- Ouaouaron, le bagarreur au grand cœur : aime bousculer, rit du ventre (bras croisés, menton levé ; épaule en avant ;
  gorge jaune gonflée ; fait craquer ses doigts).
- Rainette du Japon, la discrète : petite filoute à l'air timide, vole les cookies avec un sourire en coin (sur la
  pointe des pieds, un doigt sur la bouche ; se cache derrière ses mains ; salue d'un air malin).
- Dendrobate, la piquante : minuscule, fière, « ne me touche pas », toise qui s'approche (poings sur les hanches ;
  mains levées en avertissement ; tape du pied ; tourne le dos en boudant).

Comment le corps joue un caractère (Docs/Recherches/especes-gestes-2026-12-11.md) : la pose de repos dit qui il est
(Overwatch) ; le poids et le rythme disent le tempérament (lourd : descend bas, la tête traîne ; léger : reste haut,
la tête mène) ; une seule pose forte par geste, tenue assez longtemps pour se lire ; les instants qui comptent pour
le jeu ne bougent pas (coup de la torgnole, son du croassement) ; la lisibilité d'un coup reçu passe avant le
caractère (les 0,16 premières secondes de « Touche » restent celles de P).

Les mains se posent par un solveur : une cible sur le corps (la hanche, la bouche, le bras opposé), mesurée sur le
maillage de l'espèce, et l'angle des bras qui l'atteint sans que l'avant-bras entre dans le torse (distance signée au
maillage posé, rayon de l'avant-bras mesuré).
"""
from mathutils.bvhtree import BVHTree

TORSE = ("Hips", "Spine", "Spine1", "Neck", "Head", "LeftUpLeg", "RightUpLeg")
CORPS_CANAUX = ("bx", "by", "bz", "bp", "br", "bw", "sx", "sy", "sz", "hx", "hy", "hz", "lie")
# tw : le haut du bras tourne sur lui-même (degrés, même sens des deux côtés). Mesuré sur Froggy, bras levé de 60°
# et coude plié à 90° : +40 descend la main de 9 cm vers le ventre (rotation vers l'intérieur), −40 la monte de 9 cm.
if "tw" not in BRAS:
    BRAS = BRAS + ("tw",); CANAUX.extend(["gtw", "dtw"])


# ---------------------------------------------------------------- le corps mesuré
class Mesures:
    """Repères du maillage au repos (modèle de 1 m) : os, largeur et devant du torse par hauteur, nez, haut de tête."""

    def __init__(self, arm, corps):
        b = arm.data.bones
        self.os = {n: b[n].head_local.copy() for n in b.keys()}
        self.bout = {n: b[n].tail_local.copy() for n in b.keys()}
        self.P = np.array([v.co[:] for v in corps.data.vertices])
        noms = {g.index: g.name for g in corps.vertex_groups}
        dom = []
        for v in corps.data.vertices:
            g = max(v.groups, key=lambda g: g.weight, default=None)
            dom.append(noms[g.group] if g else "")
        self.dom = np.array(dom)
        self.torse = np.isin(self.dom, ("Hips", "Spine", "Spine1"))
        tete = np.isin(self.dom, ("Head", "Neck"))
        self.haut = float(self.P[tete, 2].max())
        prof = [(z, self.tete_av(z)) for z in np.arange(self.os["Neck"].z, self.haut, .01)]
        self.nez = min((p for p in prof if p[1] is not None), key=lambda p: p[1])     # (z, y) du bout du museau
        self.croises_z = -.02
        self.faces = [list(p.vertices) for p in corps.data.polygons if np.isin(self.dom[list(p.vertices)], TORSE).all()]
        fa = self.P[self.dom == "LeftForeArm"]
        a, c = np.array(self.os["LeftForeArm"]), np.array(self.os["LeftHand"])
        u = np.clip(((fa - a) @ (c - a)) / ((c - a) @ (c - a)), 0, 1)
        self.rayon = float(np.median(np.linalg.norm(fa - (a + u[:, None] * (c - a)), axis=1)))

    def _tranche(self, z, masque):
        m = masque & (np.abs(self.P[:, 2] - z) < .012)
        return self.P[m] if m.any() else None

    def X(self, z):
        t = self._tranche(z, self.torse); return float(t[:, 0].max()) if t is not None else .1

    def AV(self, z):
        t = self._tranche(z, self.torse); return float(t[:, 1].min()) if t is not None else -.1

    def AR(self, z):
        t = self._tranche(z, self.torse); return float(t[:, 1].max()) if t is not None else .1

    def tete_av(self, z):
        m = (np.abs(self.P[:, 2] - z) < .006) & (np.abs(self.P[:, 0]) < .03)
        return float(self.P[m, 1].min()) if m.any() else None


# ---------------------------------------------------------------- cinématique directe (même composition que poser_espece)
def delta(arm, q, nom):
    """Matrice qui porte un point du repos, attaché à l'os « nom », à sa place dans la pose q."""
    chaine = []
    b = arm.data.bones[nom]
    while b: chaine.append(b.name); b = b.parent
    D = Matrix.Identity(4)
    for n in reversed(chaine):
        h = arm.data.bones[n].head_local
        L = Matrix.Translation(h) @ rot(q.get(n, [])).to_4x4() @ Matrix.Translation(-h)
        if n == "Hips": L = Matrix.Translation(Vector(q.get("_bassin", (0, 0, 0)))) @ L
        D = D @ L
    return D


def _R(axe, deg):
    a = np.radians(np.asarray(deg, dtype=np.float64)); c, s = np.cos(a), np.sin(a)
    z, o = np.zeros_like(a), np.ones_like(a)
    m = {"X": [[o, z, z], [z, c, -s], [z, s, c]], "Y": [[c, z, s], [z, o, z], [-s, z, c]],
         "Z": [[c, -s, z], [s, c, z], [z, z, o]]}[axe]
    return np.moveaxis(np.array(m), (0, 1), (-2, -1))


def poser_libre(arm, q):
    """La pose q sur le squelette, sans clé (pour mesurer le corps posé)."""
    for nom, pb in arm.pose.bones.items():
        repos_ = arm.data.bones[nom].matrix_local.to_3x3()
        pb.rotation_quaternion = (repos_.inverted() @ rot(q.get(nom, [])) @ repos_).to_quaternion()
    arm.pose.bones["Hips"].location = arm.data.bones["Hips"].matrix_local.to_3x3().inverted() @ Vector(
        q.get("_bassin", (0, 0, 0)))
    bpy.context.view_layer.update()


def torse_pose(arm, corps, M, q):
    """Le torse, la tête et le haut des cuisses dans la pose q (sans les bras), pour la distance signée."""
    poser_libre(arm, q)
    dg = bpy.context.evaluated_depsgraph_get(); ev = corps.evaluated_get(dg); me = ev.to_mesh()
    co = [v.co.copy() for v in me.vertices]
    ev.to_mesh_clear()
    return BVHTree.FromPolygons(co, M.faces)


# ---------------------------------------------------------------- le solveur de bras
BORNES = {"ay": (-30, 170), "ax": (-160, 90), "az": (-110, 110), "tw": (-100, 100), "fx": (-150, 10)}
NOMS_BRAS = ("ay", "ax", "az", "tw", "fx")


def _Raxe(axe, deg):
    """Rotations (n, 3, 3) d'angles « deg » autour d'un même axe (Rodrigues)."""
    a = np.radians(np.asarray(deg, dtype=np.float64))[:, None, None]
    k = np.array(axe, dtype=np.float64); k = k / np.linalg.norm(k)
    K = np.array([[0, -k[2], k[1]], [k[2], 0, -k[0]], [-k[1], k[0], 0]])
    return np.eye(3)[None] + np.sin(a) * K[None] + (1 - np.cos(a)) * (K @ K)[None]


def resoudre(arm, M, E, q, s, cible, coude=None, poids_coude=.4, mx=0.0, bvh=None, bornes=None):
    """Les canaux (ay, ax, az, tw, fx) d'un bras (s = 1 gauche, −1 droite) qui posent le bout de la main sur « cible »
    (point du monde) et, si donné, le coude près de « coude », sans entrer dans le torse. Même composition que
    adapter() : abaissement de l'espèce, rotation du bras sur lui-même, coude de repos, rotations du monde au repos
    enchaînées le long des os. « bornes » resserre les angles permis d'une pose."""
    B = {**BORNES, **(bornes or {})}
    c = "Left" if s > 0 else "Right"
    Dsh = delta(arm, q, c + "Shoulder")
    Rsh = np.array(Dsh.to_3x3()); tsh = np.array(Dsh.translation)
    hA, hF, hH, tH = (np.array(M.os[c + "Arm"]), np.array(M.os[c + "ForeArm"]), np.array(M.os[c + "Hand"]),
                      np.array(M.bout[c + "Hand"]))
    axe = np.array(E["axe"][c]); charniere = np.array(E["charniere"][c])
    Rh = _R("X", mx)
    T = np.array(cible); Ec = np.array(coude) if coude is not None else None

    def rot_bras(ay, ax, az, tw):
        ab = E["bras"] * np.clip(1 - ay / 90, 0, 1)
        return _R("Z", s * az) @ _R("X", ax) @ _R("Y", s * (ab - ay)) @ _Raxe(axe, s * tw)

    def bras_monde(ay, ax, az, tw, fx):
        ay, ax, az, tw, fx = (np.atleast_1d(np.asarray(v, dtype=np.float64)) for v in (ay, ax, az, tw, fx))
        Ra = rot_bras(ay, ax, az, tw); Rf = _Raxe(charniere, fx + E["coude"])
        coude_ = hA + Ra @ (hF - hA)
        poignet = coude_ + (Ra @ Rf) @ (hH - hF)
        bout = poignet + (Ra @ Rf @ Rh) @ (tH - hH)
        pts = [hA + Ra @ (t * (hF - hA)) for t in (.5, .75)] + [coude_] + \
              [coude_ + (Ra @ Rf) @ (t * (hH - hF)) for t in (.33, .66)] + \
              [poignet, poignet + (Ra @ Rf @ Rh) @ (.5 * (tH - hH))]
        monde = lambda p: p @ Rsh.T + tsh
        return monde(bout), monde(coude_), [monde(p) for p in pts]

    def regul(ax, az, tw, fx):
        return 3e-8 * (ax * ax + az * az + .5 * tw * tw + fx * fx)

    def cout(x):
        bout, cd, pts = bras_monde(*x)
        k = float(((bout - T) ** 2).sum()) + regul(x[1], x[2], x[3], x[4])
        if Ec is not None: k += poids_coude * float(((cd - Ec) ** 2).sum())
        if bvh is not None:
            r = M.rayon + .006
            for i, p in enumerate(pts):
                loc, nor, _, _ = bvh.find_nearest(Vector(p[0]))
                if loc is None: continue
                sd = (Vector(p[0]) - loc).dot(nor)
                rr = r * (.8 if i >= len(pts) - 2 else 1.0)          # la main est plus fine que l'avant-bras
                if sd < rr: k += 40 * (rr - sd) ** 2
        return k

    # grille grossière (10°), vectorisée : (bras, torsion, coude)
    grille = lambda k, pas=10: np.arange(B[k][0], B[k][1] + 1, pas).astype(float)
    AY, AX, AZ = (g.ravel() for g in np.meshgrid(grille("ay"), grille("ax"), grille("az"), indexing="ij"))
    TW, FX = grille("tw"), grille("fx")
    ab = E["bras"] * np.clip(1 - AY / 90, 0, 1)
    Rb = (_R("Z", s * AZ) @ _R("X", AX) @ _R("Y", s * (ab - AY))).astype(np.float32)        # (N, 3, 3)
    Rt = _Raxe(axe, s * TW)                                                                     # (T, 3, 3)
    Rf = _Raxe(charniere, FX + E["coude"])                                                      # (F, 3, 3)
    u = (hF - hA)[None] + np.einsum("fij,j->fi", Rf, (hH - hF) + Rh @ (tH - hH))                # (F, 3)
    v = np.einsum("tij,fj->tfi", Rt, u)                                                         # (T, F, 3)
    bouts = np.einsum("nij,tfj->ntfi", Rb, v.astype(np.float32))                                # (N, T, F, 3)
    bouts = (hA + bouts) @ Rsh.T.astype(np.float32) + tsh.astype(np.float32)
    k = ((bouts - T.astype(np.float32)) ** 2).sum(-1)
    del bouts
    if Ec is not None:
        cds = np.einsum("nij,tj->nti", Rb, (Rt @ (hF - hA)).astype(np.float32))
        cds = (hA + cds) @ Rsh.T.astype(np.float32) + tsh.astype(np.float32)
        k = k + poids_coude * ((cds - Ec.astype(np.float32)) ** 2).sum(-1)[:, :, None]
    k = k + 3e-8 * ((AX * AX + AZ * AZ)[:, None, None] + .5 * (TW * TW)[None, :, None] + (FX * FX)[None, None, :])
    plat = k.ravel(); meilleurs = np.argpartition(plat, 400)[:400]
    cands = []
    for i in meilleurs:
        n, r_ = divmod(int(i), len(TW) * len(FX)); ti, fi = divmod(r_, len(FX))
        x = [AY[n], AX[n], AZ[n], TW[ti], FX[fi]]; cands.append((cout(x), x))
    best_k, best = min(cands, key=lambda c_: c_[0])
    for pas in (5, 2, 1):                                     # affinage, coordonnée par coordonnée
        amelioré = True
        while amelioré:
            amelioré = False
            for j in range(5):
                for d in (-pas, pas):
                    x = list(best); x[j] += d
                    lo, hi = B[NOMS_BRAS[j]]
                    if not lo <= x[j] <= hi: continue
                    kk = cout(x)
                    if kk < best_k - 1e-9: best_k, best, amelioré = kk, x, True
    bout, cd, pts = bras_monde(*best)
    enfonce = 0.0
    if bvh is not None:
        for p in pts:
            loc, nor, _, _ = bvh.find_nearest(Vector(p[0]))
            if loc is not None: enfonce = max(enfonce, M.rayon - (Vector(p[0]) - loc).dot(nor))
    return {**{k_: float(x_) for k_, x_ in zip(NOMS_BRAS, best)}, "mx": mx}, \
        {"ecart_main": round(float(np.linalg.norm(bout[0] - T)), 3), "enfonce": round(float(enfonce), 3)}


# ---------------------------------------------------------------- les poses de bras, en cibles mesurées
def cible_bras(M, nom, s):
    """(os porteur, point du bout de la main, point du coude ou None, poids du coude, main mx) pour le côté s, en
    coordonnées du repos : le point suit l'os porteur dans la pose."""
    o = M.os; xA, yA, zA = o["LeftArm"]; zS1, zS, zH = o["Spine1"].z, o["Spine"].z, o["Hips"].z
    Lu = (o["LeftForeArm"] - o["LeftArm"]).length; Lf = (o["LeftHand"] - o["LeftForeArm"]).length
    nz, ny = M.nez
    if nom == "hanches":                                       # poings sur les hanches, coudes en dehors
        z = (zS + zH) / 2 + .03; m = (M.AV(z) + M.AR(z)) / 2
        return ("Spine", (s * (M.X(z) + .015), m + .02, z), (s * (M.X(z) + .16), m + .07, z + .13), .5, 0,
                {"fx": (-150, -40)})
    if nom == "croises":                                       # bras croisés, le gauche devant (le ouaouaron, haut
        z = zS1 + M.croises_z; dev = .025 if s > 0 else 0    # sur la poitrine : sous, son ventre l'en empêche)
        return ("Spine1", (-s * .5 * M.X(z), M.AV(z) - .05 - dev, z + (.015 if s > 0 else -.02)),
                (s * .85 * M.X(z), M.AV(z) - .01 - dev, z - .06), .5, 0)
    if nom == "bouche":                                        # la main devant la bouche (chut, petit rire)
        return "Head", (-s * .015, ny - .035, nz - .045), (s * .10, M.AV(zS1) - .07, zS1 + .03), .3, 0
    if nom == "yeux":                                          # les mains devant les yeux
        z = nz + .06; av = M.tete_av(z) or ny
        return "Head", (s * .065, av - .035, z), (s * .17, M.AV(zS1) - .08, zS1 + .06), .3, 0
    if nom == "poing_haut":                                    # poing levé à côté de la tête
        return "Spine1", (s * (xA + .14), yA - .04, M.haut - .03), (s * (xA + .17), yA, zA + .1), .4, 0
    if nom == "biceps":                                        # bras en équerre, poing à hauteur de tête
        return ("Spine1", (s * (xA + .8 * Lu), yA - .03, zA + .95 * Lf + .05),
                (s * (xA + .95 * Lu), yA + .02, zA + .02), 1.0, 0)
    if nom == "avant":                                         # mains levées devant soi : « pas touche ! »
        av = min(M.AV(z) for z in (zS1 - .04, zS1, zS1 + .04))
        return ("Spine1", (s * .13, av - .17, zA + .03), (s * .22, av - .03, zA - .12), .4, 0)
    if nom == "pousse":                                        # bras tendus devant, mains jointes (craquer ses doigts)
        av = min(M.AV(z) for z in (zS1 - .04, zS1, zS1 + .04))
        return ("Spine1", (s * .035, av - .26, zA - .04), (s * .17, av - .10, zA - .08), .3, 0)
    if nom == "pattes":                                        # mains jointes devant la poitrine (la filoute)
        z = zS1 + .04
        return ("Spine1", (s * .03, M.AV(z) - .07, z + .03), (s * (M.X(z) + .01), M.AV(z) + .03, z - .1), .5, 0)
    if nom == "epaule":                                        # la main sur l'épaule opposée (s'épousseter)
        z = zS1 + .05
        return ("Spine1", (-s * .55 * M.X(z), M.AV(z) - .04, z + .03), (s * .05, M.AV(z) - .14, z - .1), .3, 0)
    if nom == "ventre":                                        # les mains sur le ventre (rire)
        z = zS + .03; m = (M.AV(z) + M.AR(z)) / 2
        return "Spine", (s * .11, M.AV(z) - .03, z), (s * (M.X(z) + .06), m, z + .06), .4, 0
    if nom == "pile":                                          # la main sur la pile de cookies
        return "Head", (s * .10, o["Head"].y, M.haut - .02), (s * (xA + .15), yA, zA + .15), .2, 0
    if nom == "salut":                                         # avant-bras dressé, pour saluer
        return ("Spine1", (s * (xA + .2), yA - .06, zA + .9 * (Lf + .05)), (s * (xA + .9 * Lu), yA - .01, zA + .03),
                .8, 0)
    raise KeyError(nom)


def bras_pose(arm, corps, M, E, posture, gauche=None, droite=None, journal=None):
    """Les canaux d'une pose : la posture du corps (canaux) et, de chaque côté, une pose de bras nommée (ou None)."""
    v = {k: 0.0 for k in CANAUX}; v.update({k: float(x) for k, x in deplier(posture).items()})
    q = adapter(pose_de_canaux(v), E)
    bvh = torse_pose(arm, corps, M, q) if (gauche or droite) else None
    out = dict(posture)
    for s, nom, p in ((1, gauche, "g"), (-1, droite, "d")):
        if not nom: continue
        os_, cible, coude, w, mx, *bornes = cible_bras(M, nom, s)
        D = delta(arm, q, os_)
        ok, info = resoudre(arm, M, E, q, s, D @ Vector(cible), (D @ Vector(coude)) if coude else None, w, mx, bvh,
                            bornes[0] if bornes else None)
        for k, x in ok.items(): out[p + k] = x
        if journal is not None: journal[f"{nom}_{p}"] = {**{k: round(x, 1) for k, x in ok.items()}, **info}
    return out


# ---------------------------------------------------------------- les clips de caractère
def fusion(*dicts):
    out = {}
    for d in dicts: out.update(d)
    return out


def echelle(ch, k, garder=("tenir", "_repos")):
    """Une clé de P dont les amplitudes sont multipliées par k (un coup encaissé sans broncher, ou en paniquant)."""
    return {n: (x * k if n not in garder and isinstance(x, (int, float)) else x) for n, x in ch.items()}


def bras_dans_pose(p, v, cotes=("Left", "Right")):
    """Les bras d'une pose de canaux (v) posés dans une pose par os (p, celle d'allure()), à la place des siens."""
    for c, s, k in COTES:
        if c not in cotes: continue
        p[c + "Shoulder"] = [("Y", -s * v.get(k + "c", 0.0))]
        p[c + "Arm"] = [("TW", v.get(k + "tw", 0.0)), ("Y", -s * v.get(k + "ay", 0.0)), ("X", v.get(k + "ax", 0.0)),
                        ("Z", s * v.get(k + "az", 0.0))]
        p[c + "ForeArm"] = [("X", v.get(k + "fx", 0.0))]
        p[c + "Hand"] = [("X", v.get(k + "mx", 0.0))]
    return p


def ajouter(p, os_, *axes):
    p[os_] = p.get(os_, []) + list(axes)


def onde(t, t0, t1, freq, phase=0.0):
    """Une oscillation enveloppée entre t0 et t1 (0 ailleurs)."""
    if not t0 <= t <= t1: return 0.0
    return math.sin(pi * (t - t0) / (t1 - t0)) * math.sin(2 * pi * freq * (t - t0) + phase)


def pieds_tournes(M, E, theta):
    """Canaux des pieds pour un corps tourné de theta degrés (lacet du bassin) : chaque pied pivote autour du bassin."""
    c0 = Vector((0, M.os["Hips"].y, 0)); R_ = Matrix.Rotation(math.radians(theta), 3, "Z")
    out = {}
    for c, s, k in COTES:
        p = M.os[c + "Foot"].copy(); p.z = 0
        d = (R_ @ (p - c0) + c0) - p
        out.update({k + "px": s * d.x / E["kj"], k + "py": d.y / E["kj"], k + "pw": s * theta})
    return out


def entre(a, b, u):
    return {k: a.get(k, 0.0) + (b.get(k, 0.0) - a.get(k, 0.0)) * u for k in set(a) | set(b)}


JOURNAL_BRAS = {}


def caractere(e, E, arm, corps):
    """Les clips où l'espèce joue son caractère : {nom: (genre, clip)}, qui remplacent ceux de P adaptés au corps, plus
    « Attente » (un temps mort joué de loin en loin quand elle ne bouge pas : proposition, pas encore dans le jeu)."""
    M = Mesures(arm, corps)
    if e == "Ouaouaron": M.croises_z = .06
    jb = JOURNAL_BRAS.setdefault(e, {})
    P = lambda posture, g=None, d=None: bras_pose(arm, corps, M, E, posture, g, d, jb)
    PJ = {c["nom"]: c for c in CLIPS_JEU}
    out = {}

    def saut(en_l_air):
        """Le saut de P (mêmes instants : tassé, détente, en l'air) avec la pose en l'air de l'espèce, tenue jusqu'au
        sol : de dos, c'est la pose qu'on voit le plus longtemps."""
        jeu("Saut", .8, [
            (0, NEUTRE), (.10, {"bz": -.05, "sx": 12, "hx": -6, "ax": 30, "fx": -10}, "inout"),
            (.22, {"bz": .03, "sx": -4, "hx": -8, "ax": -70, "ay": 25, "fx": -20, "pz": .02, "pp": 35}, "out"),
            (.45, {"bz": .04, "pz": .09, "py": -.02, "pp": -10, **en_l_air}, "inout"), (.80, {"tenir": True})],
            ressorts={"hx": (4.5, .5), "ay": (6, .5)})

    def jeu(nom, duree, cles, boucle=False, **kw):
        out[nom] = ("jeu", {"nom": nom, "duree": duree, "boucle": boucle, "cles": cles, "caractere": True, **kw})

    def base(nom, duree, boucle, f):
        out[nom] = ("base", (nom, duree, boucle, f))

    def copie_p(nom, **kw):
        """Un geste de P repris tel quel (ses bras levés de côté réduits comme ailleurs, AMPLEUR_BRAS), à compléter."""
        c = copy.deepcopy(PJ[nom]); c["caractere"] = True; c.update(kw)
        k = AMPLEUR_BRAS.get(nom, 1.0)
        c["cles"] = [(cl[0], {n: (x * k if n in ("ay", "gay", "day") else x) for n, x in cl[1].items()}, *cl[2:])
                     for cl in c["cles"]]
        return c

    # ------------------------------------------------------------ Froggy : le héros, joyeux, curieux, un peu maladroit
    if e == "Froggy":
        PRET = {"bz": -.01, "sx": 1, "hx": -2, "ax": -5, "ay": 2, "fx": -10}            # bras un peu en avant : prêt
        R0 = {"_repos": True, **PRET}

        def extra_repos(t, v):
            v["hy"] += 5 * math.sin(2 * pi * t / 3)                                  # penche la tête, curieux
            b_ = bosse(t, 2.0, .12, .05, .18)                                          # se hisse sur la pointe des pieds
            v["bz"] += .012 * b_
            v["gpz"] += .010 * b_; v["dpz"] += .010 * b_; v["gpp"] += 14 * b_; v["dpp"] += 14 * b_
        jeu("Repos", 3.0, [(0, R0), (1.5, {"bz": -.016, "sx": 2.5, "hx": -4}, "inout"), (3.0, R0, "inout")],
            boucle=True, extra=extra_repos, ressorts={"hx": (4, .5)})

        SALUT = P({"hx": -6, "sx": -3}, None, "salut")

        def extra_attente(t, v):
            v["day"] += 13 * onde(t, 2.35, 3.2, 3.2); v["dmx"] += 20 * onde(t, 2.35, 3.2, 3.2, .8)
        jeu("Attente", 4.0, [
            (0, R0), (.40, {"hz": 32, "sz": 8, "hy": -4, "sx": -2}, "out"), (.95, {"tenir": True}),
            (1.30, {"hz": -32, "sz": -8, "hy": 4}, "inout"), (1.85, {"tenir": True}),
            (2.20, {**SALUT, "hz": 0, "sz": 0, "hy": 6, "bz": -.005}, "out"), (3.20, {"tenir": True}),
            (3.35, {"_repos": True, **PRET, "bz": -.035, "sx": 8, "hx": 2}, "inout"),
            (3.52, {"bz": .045, "pz": .045, "pp": 25, "sx": -4, "hx": -6, "ay": 40, "ax": -20}, "out"),
            (3.70, {"bz": -.025, "pz": 0, "pp": 0, "sx": 5, "ay": 10}, "in"),
            (4.0, R0, "inout")], extra=extra_attente, ressorts={"hx": (4, .45), "hz": (4.5, .5)})
        saut({"sx": 2, "hx": -10, "ax": -85, "ay": 25, "fx": -20})                     # tend les bras vers l'avant
        TIENT = P({"bz": -.012, "sx": 3, "hx": -3}, "pile", "pile")                    # la pile tenue, coudes en dehors

        def extra_porter(t, v):                                                          # en équilibre (celui de P)
            w = 2 * pi * t / 1.2
            v["gay"] += 5 * math.sin(w); v["day"] -= 5 * math.sin(w)
            v["sy"] -= 1.6 * math.sin(w + .4); v["hy"] += 2.2 * math.sin(w + 1.1)
        jeu("Porter", 1.2, [(0, TIENT)], boucle=True, extra=extra_porter, accessoire="tete")
        base("Marche", .8, True, lambda t: allure(t, .8, .6, .065, .045, .009, 6, 6, 5, 24, -14, -2))
        if COURSE_AVANT:
            base("Course", 16 / FPS, True, lambda t: allure(t, 16 / FPS, .38, .085, .085, .018, 4, 8, 14, 50, -50, -12))
        else: base("Course", T_COURSE, True, lambda t: foulee(t, E))                                    # à fond, les genoux hauts
        FIER = P({"bz": -.012, "sx": -4, "hx": -8}, "hanches", "poing_haut")       # poing levé, l'autre main sur la hanche

        def extra_victoire(t, v):
            for t0 in (1.05, 1.35, 1.65):                                              # trois coups de poing en l'air
                b_ = bosse(t, t0, .07, .02, .14)
                v["dfx"] -= 25 * b_; v["day"] -= 8 * b_; v["bz"] -= .008 * b_; v["hx"] += 3 * b_
        jeu("Victoire", 2.0, [
            (0, R0), (.15, {"bz": -.05, "sx": 10, "ax": 20, "hx": -2}, "inout"),
            (.30, {"bz": .10, "pz": .10, "sx": -6, "hx": -10, "ay": 80, "ax": -10, "fx": -25, "pp": 30}, "out"),
            (.45, {"bz": -.05, "pz": 0, "pp": 0, "sx": 8, "ay": 50, "hx": -4}, "in"),
            (.60, {"bz": .09, "pz": .09, "sx": -6, "hx": -10, "ay": 85, "ax": -10, "fx": -25, "pp": 30}, "out"),
            (.76, {"bz": -.04, "pz": 0, "pp": 0, "sx": 5, "ay": 65, "hx": -6}, "in"),
            (.98, FIER, "inout"), (1.85, {"tenir": True}), (2.0, {"tenir": True, "bz": -.01})],
            extra=extra_victoire, ressorts={"hx": (4, .45)})

    # ------------------------------------------------------------ Ouaouaron : le bagarreur au grand cœur
    if e == "Ouaouaron":
        FIER = {"bz": -.012, "sx": -4, "hx": -6, "c": 4}
        CROISE = P(FIER, "croises", "croises")
        R0 = {"_repos": True, **CROISE}

        def extra_repos(t, v):                                                         # se balance d'un pied sur l'autre
            w = 2 * pi * t / 3.6
            v["br"] += 2 * math.sin(w); v["bx"] += .006 * math.sin(w); v["hy"] -= 2.5 * math.sin(w - .5)
            v["sx"] -= 2 * (.5 - .5 * math.cos(w)); v["hx"] -= 1.5 * (.5 - .5 * math.cos(w))   # le torse gonfle
        jeu("Repos", 3.6, [(0, R0), (3.6, R0)], boucle=True, extra=extra_repos)

        POINGS = P(fusion(FIER, {"sx": 6, "hx": 4, "c": 8}), "pousse", "pousse")        # bras tendus, doigts mêlés
        BICEPS = P({"bz": 0, "sx": -12, "hx": -14, "c": 10}, "biceps", "biceps")
        VENTRE = P({"bz": -.02, "sx": -8, "hx": -20}, "ventre", "ventre")

        def extra_attente(t, v):
            for t0 in (.85, 1.15, 1.45):                                                 # fait craquer ses doigts
                b_ = bosse(t, t0, .04, .02, .12)
                v["gc"] += 7 * b_; v["dc"] += 7 * b_; v["sx"] += 3 * b_; v["bz"] -= .006 * b_
                v["gfx"] -= 10 * b_; v["dfx"] -= 10 * b_
            for t0, cote in ((3.15, "g"), (3.45, "d")):                                  # roule des épaules
                v[cote + "c"] += 12 * bosse(t, t0, .12, .05, .18)
        jeu("Attente", 5.0, [
            (0, R0), (.55, POINGS, "inout"), (1.65, {"tenir": True}),
            (1.95, {"hz": 26, "hy": 12, "hx": -2}, "inout"), (2.35, {"hz": 0, "hy": 0, "hx": 8}, "inout"),
            (2.75, {"hz": -26, "hy": -12, "hx": -2}, "inout"), (3.05, {"hz": 0, "hy": 0, "hx": -6}, "inout"),
            (3.8, {"tenir": True}), (4.3, CROISE, "inout"), (4.55, {"hx": 2}, "inout"), (5.0, R0, "inout")],
            extra=extra_attente, ressorts={"hx": (3.2, .5), "hz": (3.2, .5)})

        def marche(t):                                                                  # se dandine, les bras écartés
            p = allure(t, .8, .6, .065, .045, .005, 9, 9, -2, 26, -18, -5)
            w = 2 * pi * (t / .8)
            for c, s in (("Left", 1), ("Right", -1)): ajouter(p, c + "Arm", ("Y", -s * 9))
            ajouter(p, "Spine1", ("Z", 6 * math.sin(w))); ajouter(p, "Spine", ("X", -2))
            return p
        base("Marche", .8, True, marche)
        saut({**P({"sx": 12, "hx": 6}, "pattes", "pattes"), "pz": .11, "py": -.035})       # en boulet, poings serrés

        def course(t):                                                                  # charge, tête baissée
            p = allure(t, 16 / FPS, .38, .085, .085, .016, 6, 10, 18, 42, -42, 6)
            for c, s in (("Left", 1), ("Right", -1)): ajouter(p, c + "Arm", ("Y", -s * 12))
            return p

        def charge(t):                                                                  # lourd : penché, il roule et cogne
            p = foulee(t, E, appui=.28, talon=.065, genou=.070, bond=.026, bas=.012, roulis=8, lacet=15, penche=46,
                       balancier=48, coude=-75, tete=-28)
            for c, s in (("Left", 1), ("Right", -1)): ajouter(p, c + "Arm", ("Y", -s * 12))
            return p
        base("Course", 16 / FPS if COURSE_AVANT else T_COURSE, True, course if COURSE_AVANT else charge)

        def extra_victoire(t, v):
            for t0 in (.62, .92):                                                         # gonfle les biceps
                b_ = bosse(t, t0, .06, .06, .14)
                v["gc"] += 8 * b_; v["dc"] += 8 * b_; v["sx"] -= 3 * b_; v["gfx"] -= 12 * b_; v["dfx"] -= 12 * b_
            r = onde(t, 1.15, 1.9, 5.5)                                                   # rit du ventre
            v["bz"] += .008 * r; v["sx"] += 3 * r; v["hx"] += 4 * onde(t, 1.15, 1.9, 5.5, .6)
            v["gorge"] += .35 * max(0.0, onde(t, 1.15, 1.9, 2.75))
        jeu("Victoire", 2.0, [
            (0, R0), (.22, fusion(POINGS, {"bz": -.04, "sx": 10, "hx": 6}), "inout"),
            (.45, BICEPS, "in"), (1.0, {"tenir": True}), (1.15, VENTRE, "out"), (1.9, {"tenir": True}),
            (2.0, {"tenir": True})], extra=extra_victoire, ressorts={"hx": (3.5, .5)})

        T = PJ["Touche"]["cles"]

        def extra_touche(t, v):                                                          # secoue la tête : même pas mal
            v["hz"] += 14 * onde(t, .30, .64, 5.5)
        jeu("Touche", .85, [
            (0, NEUTRE), (.06, {**echelle(T[1][1], .6), "ay": 35}, "out"),                # les bras bougent à peine
            (.16, {**echelle(T[2][1], .6), "ay": 38}, "out"),
            (.30, {"by": .005, "bz": -.02, "bp": 1, "sx": 3, "sz": 0, "bw": 0, "hx": 4, "hy": 0, "hz": 0, "ay": 30,
                   "ax": -6, "fx": -18, "c": 0, "gpz": 0, "gpy": 0, "gpp": 0}, "inout"),
            (.64, {"by": 0, "bz": -.012, "bp": 0, "sx": -4, "hx": -6, "c": 8}, "inout"),
            (.85, NEUTRE, "inout")], extra=extra_touche,
            ressorts={"hx": (3.5, .4), "hy": (3.5, .4), "ay": (5, .45)})

        BOUDE = P({"bz": -.11, "by": .045, "sx": 4, "bp": -10, "hx": 14, "hz": -22}, "croises", "croises")

        def extra_decue(t, v):
            for t0 in (1.95, 2.35):                                                       # soupire, vexé
                b_ = bosse(t, t0, .15, .0, .25); v["sx"] -= 5 * b_; v["hx"] -= 4 * b_
        jeu("DefaiteDecue", 2.6, [
            (0, NEUTRE), (.40, {"c": -12, "sx": 10, "hx": 12, "bz": -.02, "ay": -4}, "inout"),
            (.90, {"bz": -.11, "by": .045, "sx": 6, "bp": -10, "hx": 4, "py": -.075, "pp": -35, "px": .03}, "in"),
            (1.0, {"bz": -.10}, "out"), (1.45, fusion(BOUDE, {"py": -.075, "pp": -35, "px": .03}), "inout"),
            (2.6, {"tenir": True})], extra=extra_decue, sol=[(.95, 2.6, "contact")])

        RIRE = P({"bp": -90, "sx": -6, "hx": -6, "by": .10, "lie": 1}, "ventre", "ventre")
        com = copie_p("DefaiteComique")

        def extra_comique(t, v):                                                         # rit, couché sur le dos
            r = onde(t, 1.05, 2.45, 5)
            v["bz"] += .006 * r; v["hx"] += 5 * r; v["sx"] += 3 * onde(t, 1.05, 2.45, 5, .7)
            v["gpz"] += .02 * onde(t, 1.05, 2.45, 2.5); v["dpz"] += .02 * onde(t, 1.05, 2.45, 2.5, 1.6)
        com["cles"] = [c for c in com["cles"] if c[0] <= .85] + [
            (1.05, {k: RIRE[k] for k in RIRE if k[:1] in "gd" and k[1:] in BRAS}, "inout"), (2.5, {"tenir": True})]
        com["extra"] = extra_comique; out["DefaiteComique"] = ("jeu", com)

        PORTE = P({"bz": -.012, "sx": 1, "hx": -4}, "hanches", "pile")                 # une main sur la pile, l'autre au poing

        def extra_porter(t, v):
            w = 2 * pi * t / 1.2
            v["day"] -= 4 * math.sin(w); v["hy"] += 2 * math.sin(w + 1.1); v["sy"] -= 1.2 * math.sin(w + .4)
        jeu("Porter", 1.2, [(0, PORTE)], boucle=True, extra=extra_porter, accessoire="tete")

    # ------------------------------------------------------------ Rainette du Japon : la filoute
    if e == "RainetteDuJapon":
        POINTE = {"pz": .012, "pp": 16}                                                   # sur la pointe des pieds
        FILOU = {"bz": -.02, "sx": 8, "hx": 5, "hy": 6, "c": 6, **POINTE}
        PATTES = P(FILOU, "pattes", "pattes")
        R0 = {"_repos": True, **PATTES}

        def extra_repos(t, v):
            g = bosse(t, .55, .10, .55, .18)                                             # un coup d'œil de côté
            v["hz"] += 26 * g; v["hy"] -= 5 * g; v["sz"] += 6 * bosse(t, .62, .14, .45, .2)
            f = onde(t, 1.7, 2.5, 4.5)                                                   # se frotte les mains
            v["gfx"] += 7 * f; v["dfx"] -= 7 * f; v["gaz"] += 4 * f; v["daz"] -= 4 * f
            v["bz"] += .004 * math.sin(2 * pi * t / 1.5)                                  # sautille sur ses pointes
        jeu("Repos", 3.0, [(0, R0), (3.0, R0)], boucle=True, extra=extra_repos, ressorts={"hz": (5, .5)})

        CHUT = P(fusion(FILOU, {"hy": 10, "sx": 4, "hz": 0}), "pattes", "bouche")

        def extra_attente(t, v):
            r = onde(t, 2.5, 2.95, 7)                                                    # petit rire étouffé
            v["gc"] += 4 * r; v["dc"] += 4 * r; v["hx"] += 2 * r
            v["gpz"] += .03 * bosse(t, 3.25, .1, .0, .12); v["dpz"] += .03 * bosse(t, 3.55, .1, .0, .12)
        jeu("Attente", 4.5, [
            (0, R0), (.35, {"hz": 36, "sz": 8, "bz": -.035}, "out"), (.9, {"tenir": True}),
            (1.15, {"hz": -36, "sz": -8}, "inout"), (1.7, {"tenir": True}),
            (2.0, CHUT, "inout"), (2.95, {"tenir": True}), (3.2, R0, "inout"), (4.5, R0)],
            extra=extra_attente, ressorts={"hz": (5, .5), "hx": (4.5, .5)})
        BAS = P({"bz": -.02, "sx": 10, "hx": 4}, "pattes", "pattes")

        def marche(t):                                                                  # à pas de loup, mains jointes
            p = allure(t, .8, .6, .06, .06, .008, 3, 4, 10, 0, 0, 6)
            w = 2 * pi * (t / .8)
            bras_dans_pose(p, BAS)
            for c, s in (("Left", 1), ("Right", -1)):
                d, axes = p["_pied" + c]; p["_pied" + c] = ((d[0], d[1], d[2] + .008), axes + [("X", 12)])
                ajouter(p, c + "Arm", ("X", 4 * s * math.cos(w)))
            ajouter(p, "Head", ("Z", 9 * math.sin(w)))
            x, y, z = p["_bassin"]; p["_bassin"] = (x, y, z - .012)
            return p
        base("Marche", .8, True, marche)
        saut({"sx": -4, "hx": -8, "ay": 75, "ax": -25, "fx": -70, "pz": .10, "px": .03})   # s'étoile, comme en vrai

        def course(t):                                                                  # file, ramassée, bras en arrière
            p = allure(t, 16 / FPS, .38, .085, .09, .012, 3, 6, 22, 0, 0, 8)
            for c, s in (("Left", 1), ("Right", -1)):
                p[c + "Arm"] = [("Y", -s * 14), ("X", 55 + 6 * s * math.cos(2 * pi * t / (16 / FPS)))]
                p[c + "ForeArm"] = [("X", -10)]
            x, y, z = p["_bassin"]; p["_bassin"] = (x, y, z - .015)
            return p

        def file(t):                                                                    # penchée à fond, les bras derrière
            p = foulee(t, E, appui=.24, derriere=.07, bond=.016, bas=-.004, roulis=3, lacet=8, penche=34, tete=-28)
            for c, s in (("Left", 1), ("Right", -1)):
                p[c + "Arm"] = [("Y", -s * 14), ("X", 60 + 8 * s * math.cos(2 * pi * t / T_COURSE))]
                p[c + "ForeArm"] = [("X", -10)]
            return p
        base("Course", 16 / FPS if COURSE_AVANT else T_COURSE, True, course if COURSE_AVANT else file)

        RIT = P(fusion(FILOU, {"hy": 12, "c": 9, "sx": 6}), "pattes", "bouche")
        COQUIN = P({"bz": -.01, "br": 6, "hy": -10, "hx": -2}, "hanches", "salut")

        def extra_victoire(t, v):
            r = onde(t, .62, 1.2, 7)
            v["gc"] += 5 * r; v["dc"] += 5 * r; v["hx"] += 3 * r; v["bz"] += .004 * r
            v["day"] += 14 * onde(t, 1.38, 1.9, 3.2); v["dmx"] += 18 * onde(t, 1.38, 1.9, 3.2, .8)
        jeu("Victoire", 2.0, [
            (0, R0), (.18, {"bz": -.035, "sx": 10}, "inout"),
            (.33, {"bz": .05, "pz": .05, "pp": 20, "sx": -2}, "out"), (.48, {"bz": -.02, "pz": .012, "pp": 16}, "in"),
            (.62, RIT, "inout"), (1.2, {"tenir": True}), (1.38, COQUIN, "inout"), (1.9, {"tenir": True}),
            (2.0, {"tenir": True})], extra=extra_victoire, ressorts={"hx": (4.5, .5)})

        T = PJ["Touche"]["cles"]
        CACHE = P({"bz": -.05, "sx": 16, "hx": 10, "c": 10}, "yeux", "yeux")
        PIQUE = P({"bz": -.03, "sx": 10, "hx": 2, "hz": 12}, "pattes", "pattes")
        jeu("Touche", .85, [
            (0, NEUTRE), (.06, echelle(T[1][1], 1.15), "out"), (.16, echelle(T[2][1], 1.15), "out"),
            (.30, fusion(CACHE, {"by": .01, "bp": 3, "sz": 0, "bw": 0, "hy": 0, "hz": 0, "gpz": 0, "gpy": 0,
                                 "gpp": 0}), "inout"),
            (.55, {"tenir": True}), (.70, PIQUE, "inout"), (.85, NEUTRE, "inout")],
            ressorts={"hx": (3.5, .35), "hy": (3.5, .35), "hz": (4, .4)})
        ACCROUPIE = P({"bz": -.08, "sx": 22, "hx": 14, "c": 8}, "yeux", "yeux")

        def extra_decue(t, v):                                                          # regarde entre ses doigts
            b_ = bosse(t, 1.6, .15, .35, .2)
            v["gay"] += 10 * b_; v["day"] += 10 * b_; v["hz"] += 10 * b_; v["hx"] -= 6 * b_
        jeu("DefaiteDecue", 2.6, [
            (0, NEUTRE), (.40, {"c": -10, "sx": 10, "hx": 12, "bz": -.02}, "inout"),
            (.95, ACCROUPIE, "inout"), (2.6, {"tenir": True})], extra=extra_decue)
        COUCHE = P({"bp": -90, "sx": -6, "hx": -6, "by": .10, "lie": 1}, "yeux", "yeux")
        com = copie_p("DefaiteComique")
        com["cles"] = [c for c in com["cles"] if c[0] <= .85] + [
            (1.1, {k: COUCHE[k] for k in COUCHE if k[:1] in "gd" and k[1:] in BRAS}, "inout"), (2.5, {"tenir": True})]
        out["DefaiteComique"] = ("jeu", com)
        SERRE = P({"bz": -.02, "sx": 6, "hx": 6, "c": 8}, "pile", "pile")

        def extra_porter(t, v):                                                          # serre son butin, l'œil aux aguets
            w = 2 * pi * t / 1.2
            v["hz"] += 9 * math.sin(w); v["sz"] += 3 * math.sin(w - .4)
        jeu("Porter", 1.2, [(0, SERRE)], boucle=True, extra=extra_porter, accessoire="tete")

    # ------------------------------------------------------------ Dendrobate : la piquante
    if e == "Dendrobate":
        FIERE = {"bz": -.012, "sx": -5, "hx": -8, "bx": .008, "br": -3}
        HANCHES = P(FIERE, "hanches", "hanches")
        R0 = {"_repos": True, **HANCHES}

        def extra_repos(t, v):
            tape = .5 - .5 * math.cos(2 * pi * 2.5 * (t - 1.1)) if 1.1 <= t <= 1.1 + 4 / 2.5 else 0.0
            v["dpp"] -= 16 * tape                                                         # tape du pied, impatiente
            v["hz"] += 14 * bosse(t, 2.75, .12, .02, .2)                                  # « pff », détourne la tête
        jeu("Repos", 3.0, [(0, R0), (3.0, R0)], boucle=True, extra=extra_repos, ressorts={"hz": (5, .5)})
        AVERTIT = P({"bz": -.01, "by": .01, "sx": -6, "hx": -4}, "avant", "avant")

        def extra_attente(t, v):
            p_ = bosse(t, 1.12, .05, .03, .12); v["gax"] -= 14 * p_; v["dax"] -= 14 * p_; v["sx"] -= 3 * p_
            v["hz"] += 14 * onde(t, 1.6, 2.1, 4)                                          # non, non
            st = bosse(t, 2.7, .1, .0, .1); v["dpz"] += .05 * st; v["dpp"] -= 10 * st     # tape du pied
            v["bz"] -= .012 * bosse(t, 2.85, .03, .0, .1)
        jeu("Attente", 4.0, [
            (0, R0), (.30, {"hx": 6, "sx": 4, "by": -.01}, "out"), (.80, {"tenir": True}),
            (1.0, AVERTIT, "out"), (1.6, {"tenir": True}), (2.15, fusion(HANCHES, {"hx": -12, "hz": 30}), "inout"),
            (3.4, {"tenir": True}), (3.7, fusion(HANCHES, {"hz": 0}), "inout"), (4.0, R0)],
            extra=extra_attente, ressorts={"hz": (4.5, .5), "hx": (4.5, .5)})

        def marche(t):                                                                  # défile, menton haut, pieds sur une ligne
            p = allure(t, .8, .6, .06, .04, .007, 7, 9, -4, 12, -8, -8)
            for c, s in (("Left", 1), ("Right", -1)):
                d, axes = p["_pied" + c]; p["_pied" + c] = ((d[0] - s * .008, d[1], d[2]), axes)
            return p
        base("Marche", .8, True, marche)
        if COURSE_AVANT:
            base("Course", 16 / FPS, True, lambda t: allure(t, 16 / FPS, .38, .085, .085, .014, 4, 8, 10, 50, -70, -4))
        else: base("Course", T_COURSE, True, lambda t: foulee(t, E, penche=40, balancier=65, coude=-100, tete=-30))  # les poings
        saut({"sx": -4, "hx": -12, "ay": 4, "ax": 8, "fx": -12, "pz": .08})            # bras serrés, menton haut
        EPAULE = P(fusion(FIERE, {"hx": -14, "hz": 32}), "hanches", "epaule")

        def extra_victoire(t, v):
            v["dax"] += 12 * onde(t, 1.25, 1.75, 4); v["dfx"] += 8 * onde(t, 1.25, 1.75, 4, .5)   # s'époussette
        jeu("Victoire", 2.0, [
            (0, R0), (.25, fusion(HANCHES, {"hx": -16, "sx": -8, "bz": .02, "pz": .02, "pp": 15}), "out"),
            (.70, {"tenir": True}), (.90, {"hz": 34, "bz": -.015, "pz": 0, "pp": 0}, "inout"),
            (1.2, EPAULE, "inout"), (1.75, {"tenir": True}), (1.95, fusion(HANCHES, {"hx": -12, "hz": 0}), "inout"),
            (2.0, {"tenir": True})], extra=extra_victoire, ressorts={"hz": (4.5, .5)})
        T = PJ["Touche"]["cles"]
        jeu("Touche", .85, [
            (0, NEUTRE), (.06, T[1][1], "out"), (.16, T[2][1], "out"),
            (.32, {"by": .01, "bz": -.03, "bp": 2, "sx": 6, "sz": 0, "bw": 0, "hx": 6, "hy": 0, "hz": 0, "ay": 30,
                   "gpz": 0, "gpy": 0, "gpp": 0, "dpz": .045, "dpp": -10}, "inout"),           # lève le pied…
            (.42, {"dpz": 0, "dpp": 0, "bz": -.025}, "in"),                                   # …et le tape, vexée
            (.62, fusion(HANCHES, {"hx": -10, "bz": -.01}), "inout"), (.85, NEUTRE, "inout")],
            ressorts={"hx": (3.5, .35), "hy": (3.5, .35), "ay": (5, .45)})
        th = 140
        DOS = pieds_tournes(M, E, th); MI = pieds_tournes(M, E, th / 2)
        BOUDEUSE = P({"bz": -.012, "bw": th, "sx": -4, "sz": -25, "hz": -60, "hx": -8}, "croises", "croises")
        cote = lambda d, k: {n: x for n, x in d.items() if n.startswith(k)}

        def extra_dos(t, v):
            for t0 in (1.6, 2.2): v["hx"] -= 6 * bosse(t, t0, .06, .02, .15)            # « hmpf »
        jeu("DefaiteDecue", 2.6, [
            (0, NEUTRE), (.20, {"hx": -6, "sx": -3}, "inout"),
            (.32, {"bw": 50, **cote(MI, "g"), "gpz": .035, "dpw": -25}, "inout"),
            (.45, {"bw": 85, **cote(DOS, "g"), "gpz": 0}, "inout"),
            (.58, {"bw": 110, **cote(MI, "d"), "dpz": .035}, "inout"),
            (.72, {"bw": th, **cote(DOS, "d"), "dpz": 0}, "inout"),
            (1.05, BOUDEUSE, "inout"), (2.6, {"tenir": True})], extra=extra_dos, ressorts={"hz": (4, .5)})
        COUCHEE = P({"bp": -90, "sx": -6, "hx": -6, "by": .10, "lie": 1}, "croises", "croises")
        com = copie_p("DefaiteComique")

        def extra_colere(t, v):                                                         # trépigne, puis boude
            v["gpz"] += .04 * max(0, onde(t, .95, 1.75, 6)); v["dpz"] += .04 * max(0, onde(t, .95, 1.75, 6, pi))
            v["gay"] += 20 * onde(t, .95, 1.75, 6); v["day"] -= 20 * onde(t, .95, 1.75, 6)
        com["cles"] = [c for c in com["cles"] if c[0] <= .85] + [
            (1.9, {k: COUCHEE[k] for k in COUCHEE if k[:1] in "gd" and k[1:] in BRAS}, "inout"),
            (2.5, {"tenir": True})]
        com["extra"] = extra_colere; out["DefaiteComique"] = ("jeu", com)
        COURONNE = P({"bz": -.012, "sx": -3, "hx": -8}, "pile", "pile")

        def extra_porter(t, v):
            v["hx"] -= 1.5 * math.sin(2 * pi * t / .6)                                     # porte sa pile comme une couronne
        jeu("Porter", 1.2, [(0, COURONNE)], boucle=True, extra=extra_porter, accessoire="tete")

    if os.environ.get("TORGNOLE") != "avant":       # TORGNOLE=avant : celle de P adaptée au corps (avant le 11 déc.)
        torgnole(e, jeu, P)
    return out


# ---------------------------------------------------------------- la torgnole, du corps entier
# Le contact de la main, en secondes depuis le début du geste : le jeu y fait réagir la cible (touché, recul, gel d'image,
# éclat, son du coup, le cookie qui quitte la tête). Le même nombre que ReglesImpact.ContactTorgnole (C#) ; un test
# vérifie qu'ils restent égaux. Changer l'un sans l'autre désynchronise la main et la réaction.
CONTACT_TORGNOLE = 6 / 30      # 0,2 s : la 6e image après le départ, à 30 images par seconde

# Le caractère de chaque espèce dans la torgnole : k (amplitude de la rotation du bassin et du dos), pas (le pied avant
# avance, m), poing (l'autre main : « hanche » sur la hanche, sinon ramenée au flanc), apres (la clé tenue après le coup).
SAVEURS_TORGNOLE = {
    "Froggy": dict(k=1.0, pas=.035, poing=None, apres={"hx": -6, "bz": .006}),               # content de lui
    "Ouaouaron": dict(k=1.2, pas=.045, poing=None, apres={"hx": -10, "c": 10, "sx": 4}),       # roule des épaules
    "RainetteDuJapon": dict(k=.85, pas=.02, poing=None, apres={"hy": 10, "hx": 4, "bz": .01}),  # petit air malin
    "Dendrobate": dict(k=.95, pas=.025, poing="hanches", apres={"hx": -14, "hz": -12}),        # nez en l'air
}


def torgnole(e, jeu, P):
    """La torgnole du corps entier (Florent, 11 décembre 2026 : « qu'il frappe pas seulement avec la main mais avec tout
    le bras et l'épaule, limite un mouvement du bassin »). Faits appliqués (Docs/Recherches/torgnole-impact-2026-12-11.md) :
    - la chaîne cinétique va du proximal au distal : dans un coup de poing mesuré (Stull & Barham, ISBS), le bassin atteint
      sa vitesse maximale à 35-75 % du mouvement, l'épaule à 53-84 %, le poignet à 80-95 %, pour 0,19 à 0,20 s du départ
      à l'impact. Ici 0,2 s, armée comprise, une image par maillon : le bassin tourne le premier (pic vers 0,12 s, 58 %),
      le dos le rattrape (0,15 s, 75 %), la main arrive en dernier (0,18 s, 92 %) ;
    - le « serape » : le bassin tourne déjà vers l'avant pendant que les épaules restent en arrière, ce qui étire le tronc
      avant le coup ; le pied arrière décolle du talon et pivote, le poids passe sur le pied avant, qui avance d'un pas ;
    - le fouet du bras, comme un lancer : le bras s'arme coude haut, avant-bras levé vers l'arrière (le haut du bras
      tourné vers l'extérieur), puis l'épaule tourne vers l'intérieur et le coude se déplie au contact ;
    - au contact, les épaules font face à la cible et la main est au plus loin devant (pas déjà passée) ; c'est
      l'accompagnement qui emporte le bras et le corps au-delà, puis la pose finale est tenue un instant pour se lire ;
    - un coup sans grand élan (le karatéka ne s'arme pas, pour ne pas être lu) : ici une armée courte (0,1 s), assez
      pour se lire en jeu (télégraphe) malgré le fondu d'entrée de l'Animator (0,1 s), puis la frappe d'un trait ;
    - l'autre bras se replie au flanc pendant la frappe (il tire le corps dans l'autre sens), et la tête reste tournée
      vers la cible pendant que le corps tourne sous elle.
    Le caractère de l'espèce change l'amplitude, le pas et la pose tenue (SAVEURS_TORGNOLE), jamais l'instant du contact.
    """
    S = SAVEURS_TORGNOLE[e]
    k = S["k"]
    c0 = CONTACT_TORGNOLE
    autre = (lambda posture: P(posture, S["poing"], None)) if S["poing"] else (lambda posture: posture)
    LIBRE = {"gax": 35, "gay": 18, "gfx": -70, "gaz": 0}                       # l'autre bras ramené au flanc, coude plié
    arme = {"bz": -.03, "bx": -.012, "by": .012, "bw": -16 * k, "sz": -22 * k, "sx": -4, "hz": 18 * k, "hx": -3,
            "day": 38, "daz": 22, "dfx": -55, "dtw": -8, "dc": 8, "dmx": 6,
            "gax": -25, "gay": 20, "gfx": -45}                       # s'arme : le bassin recule, l'épaule se charge
    bassin = {"bw": 4 * k, "sz": -18 * k, "hz": 4 * k, "bz": -.035, "bx": -.002,
              "day": 62, "daz": 36, "dfx": -80, "dtw": -20, "dc": 10, "dmx": 10, **LIBRE,
              "gpz": .03, "gpy": -S["pas"] / 2}               # le bassin part pendant que le bras finit de s'armer (serape)
    epaules = {"bw": 14 * k, "sz": 0, "hz": -6 * k, "sx": 4, "by": -.015, "bx": .008,
               "day": 74, "daz": 28, "dfx": -88, "dtw": -25, "dc": 14,
               "gpz": .01, "gpy": -S["pas"]}                                  # le dos rattrape, le coude passe devant
    contact = {"bw": 18 * k, "sz": 14 * k, "hz": -16 * k, "hx": 2, "sx": 9, "by": -.035, "bx": .02, "bz": -.03,
               "day": 80, "daz": -38, "dfx": -8, "dtw": 5, "dc": 8, "dmx": -15,
               "gpz": 0, "gpy": -S["pas"], "dpz": .022, "dpp": 28}            # la main au plus loin, face à la cible
    suite = {"bw": 30 * k, "sz": 32 * k, "hz": -22 * k, "sx": 11, "by": -.04, "daz": -85, "dfx": -30, "day": 64,
             "dtw": 15, "dc": 0, "dmx": -5, "dpz": .03, "dpp": 34}
    tenue = {**suite, "daz": -100, "day": 58, "dfx": -34, **S["apres"]}
    jeu("Torgnole", .75, [
        (0, NEUTRE),
        (3 / 30, autre(arme), "inout"),                 # s'arme : le bassin recule, l'épaule et le coude se chargent
        (4 / 30, autre(bassin), "in"),                  # le bassin tourne le premier, les épaules restent en arrière
        (5 / 30, autre(epaules), "in"),                 # le dos rattrape le bassin, l'avant-bras traîne encore
        (c0, autre(contact), "in"),                     # contact : le bras se déplie au bout de la chaîne
        (9 / 30, autre(suite), "out"),                  # le bras et le corps continuent leur course
        (13 / 30, autre(tenue), "out"), (15 / 30, {"tenir": True}),
        (.64, {"_repos": True, "bz": -.015, "sx": 3}, "inout"),
        (.75, NEUTRE, "inout")],
        ressorts={"hx": (4.5, .5), "hy": (4.5, .5), "hz": (5, .5), "gax": (6, .5)})
