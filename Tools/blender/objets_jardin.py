"""Les objets de Froggy en 3D (8 décembre 2026, Florent : « un modèle par objet ») : ce qui attend à sa place dans
l'arène, flottant et tournant, à la place des cubes provisoires. Un modèle par objet de la V1, chacun d'après son icône
du HUD (Assets/Froggy/Interface/Resources/Hud/Icones/), pour qu'on le reconnaisse de loin sans lire son nom :
- Objet_GelEclair : un cristal de glace hexagonal, taillé, traversé d'un éclair jaune (visible des deux côtés) ;
- Objet_SuperCroassement : un médaillon crème à anneaux, entre deux paires d'ondes vertes, comme l'icône ;
- Objet_Camouflage : une tête de caméléon ronde, verte et rayée d'un côté, pâle et pointillée de l'autre (l'icône
  coupée en deux), son gros œil en tourelle, une étincelle au-dessus.
Environ 0,7 m de haut, origine au centre (le jeu le fait flotter et tourner autour), couleurs dans les sommets, contour
du kit du jardin. Pas de concept Gemini en amont (étape sautée pour aller vite) : ce sont des PROPOSITIONS d'après
les icônes, à valider en jeu par l'équipe.
    FROGGY_ROOT=$PWD /Applications/Blender.app/Contents/MacOS/Blender -b -P Tools/blender/objets_jardin.py
Écrit Assets/Froggy/Prefabs/Objets/Sources/Objet_*.fbx et des rendus dans Captures/modeles/objets/.
JARDIN_SANS_EXPORT=1 : rendus seulement."""
import os
exec(open(os.environ["FROGGY_ROOT"] + "/Tools/blender/blender_lib.py").read())

DOSSIER = os.path.join(RACINE, "Assets", "Froggy", "Prefabs", "Objets", "Sources")
APERCUS = os.path.join(RENDUS, "objets")
TRAIT = (40, 58, 44)                       # le contour du kit du jardin
EXPORTER = not os.environ.get("JARDIN_SANS_EXPORT")
rnd = random.Random(8)

GLACE = ((214, 240, 252), (156, 206, 234), (98, 150, 190))
GLACE_ARETE = (236, 250, 255)
JAUNE = ((255, 236, 92), (246, 200, 40), (196, 138, 20))
CREME = ((255, 240, 204), (238, 214, 168), (186, 160, 120))
VERT = ((150, 210, 92), (104, 172, 64), (60, 114, 44))
VERT_SOMBRE = ((92, 150, 64), (64, 112, 48), (40, 74, 34))
PALE = ((222, 232, 210), (190, 204, 180), (140, 152, 134))
BLANC = ((255, 255, 250), (232, 236, 232), (190, 196, 190))
NOIR = ((48, 54, 46), (32, 36, 30), (20, 22, 18))


def plein(tons, var=.03):
    return lambda f: ombre(f.normal, *tons, rnd, var)


def piece(bm, tons, ep=.012, var=.03):
    """Peint une pièce d'une couleur et lui donne son contour."""
    peindre(bm, plein(tons, var)); ajouter_contour(bm, ep, TRAIT); return bm


def prisme(contour2d, epaisseur, axe="y"):
    """Extrude un polygone 2D (x, z) sur une épaisseur, centrée sur le plan x-z (axe y) ; faces planes."""
    bm = bmesh.new()
    avant = [bm.verts.new((x, -epaisseur / 2, z)) for x, z in contour2d]
    arriere = [bm.verts.new((x, epaisseur / 2, z)) for x, z in contour2d]
    bm.faces.new(avant[::-1]); bm.faces.new(arriere)
    n = len(contour2d)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((avant[i], avant[j], arriere[j], arriere[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return bm


def anneau(r, section, debut=0.0, fin=360.0, segs=28, secs=6, plan="xz", centre=Vector()):
    """Un tore (ou un arc de tore) de rayon r et de section donnée, dans le plan x-z (debout, face à -y) ou x-y."""
    bm = bmesh.new()
    ouvert = fin - debut < 359.9
    n = segs + (1 if ouvert else 0)
    cercles = []
    for i in range(n):
        a = math.radians(debut + (fin - debut) * i / segs)
        c = Vector((math.cos(a) * r, 0, math.sin(a) * r)) if plan == "xz" else Vector((math.cos(a) * r, math.sin(a) * r, 0))
        radial = c.normalized(); haut = Vector((0, 1, 0)) if plan == "xz" else Vector((0, 0, 1))
        cercles.append([bm.verts.new(centre + c + (radial * math.cos(2 * math.pi * k / secs) + haut * math.sin(2 * math.pi * k / secs)) * section)
                        for k in range(secs)])
    for i in range(n if not ouvert else n - 1):
        a_, b_ = cercles[i], cercles[(i + 1) % n]
        for k in range(secs):
            bm.faces.new((a_[k], a_[(k + 1) % secs], b_[(k + 1) % secs], b_[k]))
    if ouvert:
        bm.faces.new(cercles[0][::-1]); bm.faces.new(cercles[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return bm


def boule(r, sub=2, centre=Vector(), etire=Vector((1, 1, 1))):
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=r)
    for v in bm.verts: v.co = centre + Vector((v.co.x * etire.x, v.co.y * etire.y, v.co.z * etire.z))
    return bm


def cylindre(r, h, segs=24, centre=Vector(), axe="y"):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=segs, radius1=r, radius2=r, depth=h)
    if axe == "y": bmesh.ops.rotate(bm, verts=bm.verts[:], matrix=Matrix.Rotation(math.radians(90), 4, "X"))
    for v in bm.verts: v.co += centre
    return bm


from mathutils import Matrix


def assembler(nom, pieces):
    """Les pièces fusionnées en un seul maillage (une seule couleur de sommets) dans sa collection, centrées."""
    col = collection(nom)
    total = bmesh.new()
    for p in pieces: fusionner(total, p)
    objet(nom, total, col)
    return col


# ---------- gel éclair : cristal de glace + éclair ----------
def cristal():
    """Un prisme hexagonal aux deux pointes, taillé : de grandes facettes, des arêtes plus claires."""
    bm = bmesh.new()
    r, h, pointe = .26, .34, .17
    bas = [bm.verts.new((math.cos(math.radians(60 * i)) * r, math.sin(math.radians(60 * i)) * r, -h / 2)) for i in range(6)]
    haut = [bm.verts.new((math.cos(math.radians(60 * i)) * r * .92, math.sin(math.radians(60 * i)) * r * .92, h / 2)) for i in range(6)]
    pb, ph = bm.verts.new((0, 0, -h / 2 - pointe)), bm.verts.new((.02, -.01, h / 2 + pointe * 1.15))
    for i in range(6):
        j = (i + 1) % 6
        bm.faces.new((bas[i], bas[j], haut[j], haut[i]))
        bm.faces.new((haut[i], haut[j], ph)); bm.faces.new((bas[j], bas[i], pb))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    for v in bm.verts: v.co.y *= .45                 # une gemme plate, comme l'icône : l'éclair la traverse
    arete = bm.faces.layers.int.new("arete")
    res = bmesh.ops.bevel(bm, geom=bm.edges[:], offset=.012, segments=1, affect="EDGES", profile=.5, clamp_overlap=True)
    for f in res["faces"]: f[arete] = 1

    def couleur(f):
        c = ombre(f.normal, *GLACE, rnd, .05)
        return melange(c, GLACE_ARETE, .7) if f[arete] == 1 else c
    peindre(bm, couleur); ajouter_contour(bm, .012, TRAIT)
    return bm


def eclair():
    """L'éclair de l'icône, épais, qui traverse le cristal en biais (on le voit des deux côtés)."""
    pts = [(-.05, .42), (.17, .42), (.06, .12), (.19, .12), (-.12, -.40), (-.02, -.04), (-.14, -.04)]
    bm = prisme([(x * 1.1, z * 1.05) for x, z in pts], .3)   # plus épais que la gemme : il en sort des deux côtés
    bmesh.ops.rotate(bm, verts=bm.verts[:], matrix=Matrix.Rotation(math.radians(-12), 4, "Y"))
    return piece(bm, JAUNE, .014, .02)


# ---------- super croassement : médaillon et ondes ----------
def medaillon():
    pieces = []
    disque = cylindre(.13, .09, 28); pieces.append(piece(disque, CREME))
    for r, sec, tons in ((.075, .016, VERT_SOMBRE), (.13, .02, VERT), (.2, .026, CREME)):
        pieces.append(piece(anneau(r, sec, segs=32), tons, .01))
    bouton = boule(.045, 2, Vector((0, -.05, 0))); pieces.append(piece(bouton, CREME))
    # deux paires d'ondes vertes de chaque côté, comme l'icône
    for cote in (0, 180):
        for r, sec in ((.29, .032), (.37, .036)):
            pieces.append(piece(anneau(r, sec, cote - 38, cote + 38, segs=12), VERT, .012))
    return pieces


# ---------- camouflage caméléon : tête ronde, mi-visible ----------
def tete_cameleon():
    pieces = []
    tete = boule(.25, 3)
    def couleur(f):
        c = f.calc_center_median()
        if c.x > .02:                                         # la moitié qui disparaît : pâle, pointillée au bord
            return ombre(f.normal, *PALE, rnd, .03) if (c.x > .05 or int((c.z + 1) * 22) % 2) else ombre(f.normal, *VERT, rnd, .03)
        bande = math.sin(c.z * 34 + c.y * 10) > .55           # les rayures sombres du caméléon
        return ombre(f.normal, *(VERT_SOMBRE if bande else VERT), rnd, .03)
    peindre(tete, couleur); ajouter_contour(tete, .012, TRAIT); pieces.append(tete)
    crete = prisme([(-.2, .18), (-.06, .34), (.06, .22), (-.04, .14)], .05)
    pieces.append(piece(crete, VERT_SOMBRE))
    # l'œil en tourelle, de face (−y), sur la moitié verte
    oeil = boule(.11, 2, Vector((-.08, -.2, .04)), Vector((1, .8, 1))); pieces.append(piece(oeil, VERT))
    for r, sec, tons in ((.07, .014, VERT_SOMBRE), (.045, .012, VERT_SOMBRE)):
        a_ = anneau(r, sec, segs=20)
        for v in a_.verts: v.co += Vector((-.08, -.285, .04))
        pieces.append(piece(a_, tons, .006))
    blanc = boule(.05, 2, Vector((-.08, -.29, .04)), Vector((1, .5, 1))); pieces.append(piece(blanc, BLANC, .006))
    pupille = boule(.024, 1, Vector((-.08, -.315, .045)), Vector((1, .5, 1))); peindre(pupille, plein(NOIR)); pieces.append(pupille)
    bouche = prisme([(-.24, -.06), (-.02, -.1), (-.02, -.085), (-.23, -.045)], .5); peindre(bouche, plein(VERT_SOMBRE)); pieces.append(bouche)
    # l'étincelle au-dessus, côté pâle
    etoile = prisme([(math.cos(math.radians(45 * i)) * (.08 if i % 2 == 0 else .025),
                      math.sin(math.radians(45 * i)) * (.08 if i % 2 == 0 else .025)) for i in range(8)], .03)
    for v in etoile.verts: v.co += Vector((.2, 0, .3))
    pieces.append(piece(etoile, JAUNE, .008))
    return pieces


modeles = {
    "Objet_GelEclair": [cristal(), eclair()],
    "Objet_SuperCroassement": medaillon(),
    "Objet_Camouflage": tete_cameleon(),
}
for nom, pieces in modeles.items():
    col = assembler(nom, pieces)
    print(f"{nom:24s} {poids(col):6d} faces")
    if EXPORTER: exporter(col, os.path.join(DOSSIER, nom + ".fbx"))

# rendus de contrôle : de face (angle du jeu) et de trois quarts arrière, puis les trois côte à côte
for nom in modeles:
    rendre(f"{nom}_face", az=-90, el=20, cible=Vector((0, 0, 0)), echelle=1.1, seules=[nom], dossier=APERCUS)
    rendre(f"{nom}_dos", az=60, el=25, cible=Vector((0, 0, 0)), echelle=1.1, seules=[nom], dossier=APERCUS)
print("OBJETS FINIS", APERCUS)
