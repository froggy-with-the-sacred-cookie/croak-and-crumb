"""Les trois espèces de l'accès anticipé (ouaouaron, rainette du Japon, dendrobate) : le squelette de Froggy P posé par
script sur leurs modèles Meshy (9 décembre 2026), pour qu'elles rejouent les gestes de P (design : RETENTION.md § 4,
« toutes partagent le squelette et les gestes de Froggy P »). Le 11 décembre 2026, Froggy elle-même, refaite dans le
même style (Meshy, Captures/especes/), rejoint la liste.

Même méthode que le kappa (kappa_squelette.py) : modèle ramené à 1 m, pieds au sol, centré, regard vers -Y ; os aux noms
Mixamo de P (Hips, Spine, Spine1, Neck, Head, Shoulder, Arm, ForeArm, Hand, UpLeg, Leg, Foot, ToeBase), que Unity
reconnaît seul en humanoïde : les clips de P s'y rejouent par le retargeting humanoïde. Repères mesurés le 9 décembre sur
une copie en voxels de 5 mm (tranches de 2 cm) et sur des vues de face et de profil quadrillées ; les orteils sont
cherchés sur le maillage (le point le plus en avant près du sol, de chaque côté).
Poids : chaleur des os calculée sur une copie étanche en voxels (le maillage Meshy a des surfaces qui se croisent),
reprise par chaque sommet, cuisses sans influence au-dessus de la hanche (comme froggy_p.rendre_au_bassin), lissage.
Contour : coque retournée comme celle de P (matériau Froggy_Contour), sur un objet à part, « Contour », qu'on peut couper.

Lancer depuis la racine du projet (une espèce, ou toutes sans ESPECE) :
    FROGGY_ROOT=$PWD ESPECE=Ouaouaron /Applications/Blender.app/Contents/MacOS/Blender -b -P Tools/blender/especes_squelette.py
Entrées : Captures/especes/4_meshy/*.glb (hors git). Sorties hors git : Captures/especes/5_rig/<Espece>/
(Froggy_<Espece>_Modele.fbx, Textures/<Espece>_Peau.png, <espece>_rig.blend, rendus de contrôle). Le FBX et sa texture
se copient ensuite dans Assets/Froggy/Personnages/<Espece>/.
"""
import bpy, bmesh, math, os
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
from mathutils.geometry import barycentric_transform

R = os.environ.get("FROGGY_ROOT", os.getcwd())
HAUTEUR = 1.0
CONTOUR_EP = 0.009      # P : 1,1 cm pour 0,95 m ; un peu moins, les doigts de la rainette sont fins

# Repères à 1 m, côté gauche (+X ; ils regardent vers -Y, leur gauche est en +X), en m : (x, y, z).
ESPECES = {
    "Ouaouaron": dict(
        glb="Ouaouaron_Meshy.glb",
        colonne=[(0.01, 0.20), (0.01, 0.30), (0.015, 0.45), (0.0, 0.66), (-0.02, 0.74), (-0.04, 1.0)],
        clavicule=(0.05, 0.01, 0.60), epaule=(0.27, 0.0, 0.61), coude=(0.43, -0.02, 0.47),
        poignet=(0.53, -0.06, 0.33), main=(0.585, -0.10, 0.24),
        hanche=(0.17, 0.02, 0.20), genou=(0.185, -0.01, 0.11), cheville=(0.19, 0.03, 0.045)),
    "RainetteDuJapon": dict(
        glb="Rainette_Meshy.glb",
        colonne=[(0.08, 0.45), (0.075, 0.52), (0.07, 0.61), (0.065, 0.73), (0.04, 0.81), (-0.02, 1.0)],
        clavicule=(0.04, 0.06, 0.72), epaule=(0.14, 0.04, 0.73), coude=(0.27, 0.01, 0.58),
        poignet=(0.335, 0.0, 0.49), main=(0.41, -0.04, 0.39),
        hanche=(0.08, 0.09, 0.43), genou=(0.08, 0.065, 0.27), cheville=(0.082, 0.10, 0.055)),
    "Dendrobate": dict(
        glb="Dendrobate_Meshy_jambes_courtes.glb",     # jambes raccourcies (meshy_raccourcir_jambes.py, K = 0,5)
        colonne=[(0.06, 0.31), (0.07, 0.40), (0.08, 0.52), (0.07, 0.68), (0.03, 0.78), (-0.04, 1.0)],
        clavicule=(0.05, 0.07, 0.66), epaule=(0.23, 0.07, 0.65), coude=(0.365, 0.08, 0.515),
        poignet=(0.48, 0.08, 0.385), main=(0.56, 0.085, 0.31),
        hanche=(0.14, 0.06, 0.30), genou=(0.15, 0.04, 0.17), cheville=(0.15, 0.07, 0.05)),
    # Froggy refaite dans le style des espèces (11 décembre 2026, version 1 retenue par Florent) ; repères mesurés sur
    # des vues quadrillées à 5 cm et des tranches de 2 cm. Genou 2,5 cm en avant de la ligne hanche-cheville, coude
    # 1 cm en arrière de la ligne épaule-poignet : Unity en tire le sens des plis.
    "Froggy": dict(
        glb="Froggy_Meshy.glb",
        colonne=[(0.04, 0.32), (0.05, 0.43), (0.06, 0.55), (0.05, 0.69), (0.02, 0.77), (-0.04, 1.0)],
        clavicule=(0.04, 0.05, 0.665), epaule=(0.165, 0.045, 0.675), coude=(0.268, 0.045, 0.557),
        poignet=(0.36, 0.02, 0.445), main=(0.42, 0.0, 0.36),
        hanche=(0.115, 0.03, 0.32), genou=(0.12, 0.015, 0.19), cheville=(0.118, 0.06, 0.055)),
}
NOMS_COLONNE = ["Hips", "Spine", "Spine1", "Neck", "Head"]


def charger(chemin):
    for ob in list(bpy.data.objects): bpy.data.objects.remove(ob, do_unlink=True)
    for coll in (bpy.data.meshes, bpy.data.materials, bpy.data.images, bpy.data.armatures):
        for x in list(coll): coll.remove(x)
    bpy.ops.import_scene.gltf(filepath=chemin)
    corps = next(o for o in bpy.context.scene.objects if o.type == "MESH")
    for o in list(bpy.context.scene.objects):
        if o != corps: bpy.data.objects.remove(o, do_unlink=True)
    corps.parent = None
    P = np.array([corps.matrix_world @ v.co for v in corps.data.vertices])
    k = HAUTEUR / (P[:, 2].max() - P[:, 2].min())
    dec = Vector(((P[:, 0].max() + P[:, 0].min()) / 2, (P[:, 1].max() + P[:, 1].min()) / 2, P[:, 2].min()))
    corps.data.transform(Matrix.Scale(k, 4) @ Matrix.Translation(-dec) @ corps.matrix_world)
    corps.matrix_world = Matrix()
    return corps


def os_de(r, P):
    """La liste (nom, tête, queue, parent) des os, d'après les repères et les orteils trouvés sur le maillage."""
    col = r["colonne"]
    OS = [(NOMS_COLONNE[i], (0, col[i][0], col[i][1]), (0, col[i + 1][0], col[i + 1][1]),
           NOMS_COLONNE[i - 1] if i else None) for i in range(5)]
    for cote, s in (("Left", 1), ("Right", -1)):
        def m(p): return (s * p[0], p[1], p[2])
        bas = P[(P[:, 2] < 0.03) & (P[:, 0] * s > 0.02)]
        bout = bas[bas[:, 1].argmin()]                       # orteil le plus en avant
        cx, cy, _ = m(r["cheville"])
        base = ((cx + bout[0]) / 2, (cy + bout[1]) / 2, 0.022)   # racine des orteils, entre cheville et bout
        OS += [
            (f"{cote}Shoulder", m(r["clavicule"]), m(r["epaule"]), "Spine1"),
            (f"{cote}Arm", m(r["epaule"]), m(r["coude"]), f"{cote}Shoulder"),
            (f"{cote}ForeArm", m(r["coude"]), m(r["poignet"]), f"{cote}Arm"),
            (f"{cote}Hand", m(r["poignet"]), m(r["main"]), f"{cote}ForeArm"),
            (f"{cote}UpLeg", m(r["hanche"]), m(r["genou"]), "Hips"),
            (f"{cote}Leg", m(r["genou"]), m(r["cheville"]), f"{cote}UpLeg"),
            (f"{cote}Foot", m(r["cheville"]), base, f"{cote}Leg"),
            (f"{cote}ToeBase", base, (float(bout[0]), float(bout[1]), 0.015), f"{cote}Foot"),
        ]
    return OS


def squelette(OS):
    data = bpy.data.armatures.new("Squelette"); arm = bpy.data.objects.new("Squelette", data)
    bpy.context.scene.collection.objects.link(arm)
    bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode="EDIT")
    for nom, t, q, parent in OS:
        b = data.edit_bones.new(nom); b.head, b.tail = t, q
        if parent:
            b.parent = data.edit_bones[parent]
            b.use_connect = (Vector(t) - data.edit_bones[parent].tail).length < 1e-6
    bpy.ops.armature.select_all(action="SELECT"); bpy.ops.armature.calculate_roll(type="GLOBAL_POS_Y")
    bpy.ops.object.mode_set(mode="OBJECT")
    return arm


def peser(corps, arm, hanche_z):
    """Chaleur des os sur une copie étanche (voxels), reprise par chaque sommet ; cuisses rendues au bassin ; lissage."""
    proxy = corps.copy(); proxy.data = corps.data.copy(); proxy.name = "Proxy"
    bpy.context.scene.collection.objects.link(proxy)
    vox = proxy.modifiers.new("Voxels", "REMESH"); vox.mode = "VOXEL"; vox.voxel_size = 0.0075
    bpy.context.view_layer.objects.active = proxy; bpy.ops.object.modifier_apply(modifier=vox.name)
    bpy.ops.object.select_all(action="DESELECT")
    proxy.select_set(True); arm.select_set(True); bpy.context.view_layer.objects.active = arm
    bpy.ops.object.parent_set(type="ARMATURE_AUTO")
    pm = proxy.data; pm.calc_loop_triangles()
    QP = [v.co.copy() for v in pm.vertices]; QT = [tuple(t.vertices) for t in pm.loop_triangles]
    noms_p = [g.name for g in proxy.vertex_groups]
    QW = [{noms_p[g.group]: g.weight for g in v.groups} for v in pm.vertices]
    print("PROXY", len(QP), "sommets ; sans poids", sum(1 for w in QW if not w))
    bvh = BVHTree.FromPolygons(QP, QT)
    data = arm.data
    for b in data.bones: corps.vertex_groups.new(name=b.name)
    me = corps.data; V = len(me.vertices); idx = {g.name: g.index for g in corps.vertex_groups}
    W = np.zeros((V, len(corps.vertex_groups)))
    for v in me.vertices:
        loc, _, i, _ = bvh.find_nearest(v.co)
        a_, b_, c_ = QT[i]
        ba = barycentric_transform(loc, QP[a_], QP[b_], QP[c_], Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1)))
        for q, coef in zip((a_, b_, c_), (ba.x, ba.y, ba.z)):
            for n, w in QW[q].items(): W[v.index, idx[n]] += w * max(coef, 0)
    bpy.data.objects.remove(proxy, do_unlink=True)
    P = np.array([v.co[:] for v in me.vertices])
    vides = int((W.sum(1) == 0).sum())
    if vides:   # os le plus proche (distance au segment)
        segs = {b.name: (np.array(b.head_local), np.array(b.tail_local)) for b in data.bones}
        for i in np.nonzero(W.sum(1) == 0)[0]:
            p = P[i]; best, bd = None, 9
            for n, (a, b) in segs.items():
                t = np.clip(np.dot(p - a, b - a) / max(np.dot(b - a, b - a), 1e-9), 0, 1)
                d = np.linalg.norm(p - (a + t * (b - a)))
                if d < bd: best, bd = n, d
            W[i, idx[best]] = 1
    # cuisses sans influence au-dessus de la hanche (transition sur 6 cm) : le ventre ne suit pas la cuisse qui se plie
    k = np.clip((P[:, 2] - (hanche_z - 0.06)) / 0.06, 0, 1)
    for cote in ("Left", "Right"):
        for n in (cote + "UpLeg", cote + "Leg"):
            rendu = W[:, idx[n]] * k; W[:, idx[n]] -= rendu; W[:, idx["Hips"]] += rendu
    # Lissage sur les positions, pas sur les sommets : le GLB de Meshy dédouble chaque sommet d'une couture de texture
    # (40 % des sommets). Lissés à part, les deux moitiés d'une couture prenaient des poids différents (jusqu'à 0,14)
    # et le corps s'ouvrait en fines fêlures quand il pliait (11 décembre 2026, ventre de Froggy et du ouaouaron).
    cle = np.round(P / 1e-5).astype(np.int64)
    _, pos, nb = np.unique(cle, axis=0, return_inverse=True, return_counts=True)
    pos = pos.ravel(); N = len(nb)
    Wp = np.zeros((N, W.shape[1])); np.add.at(Wp, pos, W); Wp /= nb[:, None]
    a = pos[np.array([e.vertices[:] for e in me.edges])]
    a = np.unique(np.sort(a[a[:, 0] != a[:, 1]], axis=1), axis=0)
    deg = np.bincount(a.ravel(), minlength=N)[:, None]
    for _ in range(3):
        S = np.zeros_like(Wp); np.add.at(S, a[:, 0], Wp[a[:, 1]]); np.add.at(S, a[:, 1], Wp[a[:, 0]])
        Wp = 0.5 * Wp + 0.5 * S / np.maximum(deg, 1)
    W = Wp[pos]
    W[W < 0.01] = 0; W /= np.maximum(W.sum(1, keepdims=True), 1e-9)
    for gi, g in enumerate(corps.vertex_groups):
        g.remove(range(V))
        for i in np.nonzero(W[:, gi])[0]: g.add([int(i)], float(W[i, gi]), "REPLACE")
    mod = corps.modifiers.new("Armature", "ARMATURE"); mod.object = arm
    corps.parent = arm
    return vides


def materiaux(corps, espece, dossier_tex):
    """Une texture de couleur (celle de Meshy), mat ; enregistrée à côté du FBX, dans Textures/."""
    m = corps.data.materials[0]
    img = next(n.image for n in m.node_tree.nodes if n.type == "TEX_IMAGE" and n.image)
    os.makedirs(dossier_tex, exist_ok=True)
    chemin = os.path.join(dossier_tex, f"{espece}_Peau.png")
    img.filepath_raw = chemin; img.file_format = "PNG"; img.save()
    img.name = f"{espece}_Peau"
    m.name = f"{espece}_Peau"
    bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Metallic"].default_value = 0.0; bsdf.inputs["Roughness"].default_value = 0.8
    noir = bpy.data.materials.get("Froggy_Contour") or bpy.data.materials.new("Froggy_Contour")
    noir.use_nodes = True; noir.use_backface_culling = True
    b = next((x for x in noir.node_tree.nodes if x.type == "BSDF_PRINCIPLED"), None)
    if b is None:
        b = noir.node_tree.nodes.new("ShaderNodeBsdfPrincipled")
        sortie = next((x for x in noir.node_tree.nodes if x.type == "OUTPUT_MATERIAL"), None) \
            or noir.node_tree.nodes.new("ShaderNodeOutputMaterial")
        noir.node_tree.links.new(b.outputs["BSDF"], sortie.inputs["Surface"])
    b.inputs["Base Color"].default_value = (0, 0, 0, 1); b.inputs["Roughness"].default_value = 1.0
    return noir


def contour(corps, arm, noir):
    """Coque poussée le long des normales, faces retournées (le trait de P) ; mêmes poids que la peau."""
    c = corps.copy(); c.data = corps.data.copy(); c.name = "Contour"; bpy.context.scene.collection.objects.link(c)
    bm = bmesh.new(); bm.from_mesh(c.data); bm.normal_update()
    for v in bm.verts: v.co += v.normal * CONTOUR_EP
    bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
    bm.to_mesh(c.data); bm.free()
    c.data.materials.clear(); c.data.materials.append(noir)
    c.parent = arm
    c.modifiers[0].object = arm
    return c


def rendus(arm, dossier):
    """Une pose franche (bras levés, coude plié, cuisse en avant, genou plié, tête tournée), de face, profil, 3/4."""
    pb = arm.pose.bones
    for b in pb: b.rotation_mode = "QUATERNION"

    def tourner_monde(nom, axe, degres):
        b = pb[nom]; Rm = Matrix.Rotation(math.radians(degres), 4, axe)
        t = b.matrix.translation.copy(); mm = Rm @ b.matrix; mm.translation = t; b.matrix = mm
        bpy.context.view_layer.update()

    sc = bpy.context.scene; sc.render.engine = "BLENDER_WORKBENCH"; sh = sc.display.shading
    sh.light = "STUDIO"; sh.color_type = "TEXTURE"; sc.render.resolution_x, sc.render.resolution_y = 600, 700
    sh.show_backface_culling = True     # sinon la coque du contour, retournée, couvre tout le corps
    if sc.world is None: sc.world = bpy.data.worlds.new("Monde")
    sc.world.color = (.35, .35, .35)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = "ORTHO"; cam.data.ortho_scale = 1.45; c = Vector((0, 0, 0.5))
    for etat in ("repos", "pose"):
        if etat == "pose":
            tourner_monde("LeftArm", "Y", -60); tourner_monde("RightArm", "Y", 60)
            tourner_monde("LeftForeArm", "Y", -45)
            tourner_monde("RightUpLeg", "X", -55); tourner_monde("RightLeg", "X", 80)
            tourner_monde("Head", "Z", 30)
        for nom, az, el in (("face", -90, 5), ("profil", 0, 5), ("trois_quarts", -50, 20)):
            aa, e = math.radians(az), math.radians(el)
            cam.location = c + Vector((math.cos(aa) * math.cos(e), math.sin(aa) * math.cos(e), math.sin(e))) * 5
            cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler()
            sc.render.filepath = os.path.join(dossier, f"{etat}_{nom}.png"); bpy.ops.render.render(write_still=True)
    for b in pb: b.matrix_basis = Matrix()
    bpy.context.view_layer.update()


def armer(espece):
    r = ESPECES[espece]
    dossier = os.path.join(R, "Captures", "especes", "5_rig", espece); os.makedirs(dossier, exist_ok=True)
    corps = charger(os.path.join(R, "Captures", "especes", "4_meshy", r["glb"]))
    corps.name = espece
    P = np.array([v.co[:] for v in corps.data.vertices])
    OS = os_de(r, P)
    arm = squelette(OS)
    noir = materiaux(corps, espece, os.path.join(dossier, "Textures"))
    vides = peser(corps, arm, r["hanche"][2])
    c = contour(corps, arm, noir)
    print("ESPECE", espece, "os", len(OS), "sommets", len(corps.data.vertices), "sans poids repris", vides)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(dossier, f"{espece.lower()}_rig.blend"))
    bpy.ops.object.select_all(action="DESELECT")
    for o in (arm, corps, c): o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(dossier, f"Froggy_{espece}_Modele.fbx"), use_selection=True,
                             object_types={"ARMATURE", "MESH"}, add_leaf_bones=False, bake_anim=False,
                             path_mode="RELATIVE", embed_textures=False)
    rendus(arm, dossier)


for e in ([os.environ["ESPECE"]] if os.environ.get("ESPECE") else list(ESPECES)):
    armer(e)
print("OK")
