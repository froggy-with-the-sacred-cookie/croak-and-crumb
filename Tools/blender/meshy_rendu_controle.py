"""Rend un modèle Meshy (GLB) ou un FBX sous 4 angles (face, profil droit, dos, trois quarts), Eevee, lumière douce,
fond gris, pour le comparer à sa planche ; ou un portrait de trois quarts sur fond transparent (cartes de l'écran des
espèces, `Assets/Froggy/Interface/Resources/Especes/`).

    GLB=modele.glb SORTIE=dossier/ Blender -b -P Tools/blender/meshy_rendu_controle.py
    FBX=modele.fbx SORTIE=dossier/ PORTRAIT=portrait.png Blender -b -P Tools/blender/meshy_rendu_controle.py
"""
import bpy, math, os
from mathutils import Vector
GLB = os.environ.get("GLB")
FBX = os.environ.get("FBX")
PORTRAIT = os.environ.get("PORTRAIT"); SORTIE = os.environ["SORTIE"]
os.makedirs(SORTIE, exist_ok=True)
for ob in list(bpy.data.objects): bpy.data.objects.remove(ob, do_unlink=True)
bpy.ops.import_scene.gltf(filepath=GLB) if GLB else bpy.ops.import_scene.fbx(filepath=FBX)
maillages = [o for o in bpy.data.objects if o.type == "MESH"]
faces = sum(len(o.data.polygons) for o in maillages)
pts = [o.matrix_world @ Vector(c) for o in maillages for c in o.bound_box]
lo = Vector([min(p[i] for p in pts) for i in range(3)]); hi = Vector([max(p[i] for p in pts) for i in range(3)])
centre = (lo + hi) / 2; dim = hi - lo
print("MESURE faces", faces, "dimensions", tuple(round(v, 3) for v in dim), "objets", [o.name for o in maillages])
sc = bpy.context.scene
sc.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items] else "BLENDER_EEVEE"
sc.render.resolution_x = sc.render.resolution_y = 640
sc.render.image_settings.file_format = "PNG"
w = bpy.data.worlds.new("fond"); sc.world = w; w.color = (0.42, 0.42, 0.42)
for n in (w.node_tree.nodes if w.node_tree else []):
    if n.type == "BACKGROUND": n.inputs[0].default_value = (0.42, 0.42, 0.42, 1)
soleil = bpy.data.objects.new("soleil", bpy.data.lights.new("soleil", "SUN")); sc.collection.objects.link(soleil)
soleil.data.energy = 2.5; soleil.rotation_euler = (math.radians(50), 0, math.radians(-30))
appoint = bpy.data.objects.new("appoint", bpy.data.lights.new("appoint", "SUN")); sc.collection.objects.link(appoint)
appoint.data.energy = 1.2; appoint.rotation_euler = (math.radians(60), 0, math.radians(160))
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = "ORTHO"; cam.data.ortho_scale = max(dim) * 1.15
# glTF : l'avant du modèle Meshy regarde vers -Y dans Blender (à vérifier sur la vue de face)
VUES = [("face", 0, 0), ("profil", 90, 0), ("dos", 180, 0), ("trois_quarts", 40, 20)]
if PORTRAIT:
    VUES = [("portrait", 30, 12)]
    sc.render.film_transparent = True
    sc.render.resolution_x = sc.render.resolution_y = 512
    cam.data.ortho_scale = max(dim.x * 0.92, dim.z) * 1.06
    for m in bpy.data.materials:
        if 'Contour' in m.name: m.use_backface_culling = True
for nom, lacet, site in VUES:
    a, s = math.radians(lacet), math.radians(site)
    d = Vector((math.sin(a) * math.cos(s), -math.cos(a) * math.cos(s), math.sin(s)))
    cam.location = centre + d * max(dim) * 3
    cam.rotation_euler = (centre - cam.location).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = PORTRAIT if PORTRAIT else os.path.join(SORTIE, f"rendu_{nom}.png")
    bpy.ops.render.render(write_still=True)
