"""Raccourcit les jambes d'un modèle Meshy debout : écrase en hauteur la tranche entre la cheville et l'entrejambe
(facteur K), remonte les pieds d'autant ; texture et UV intactes.

Fait pour la dendrobate (9 décembre 2026) : sa planche avait des jambes courtes de face et longues de profil, et Meshy
a gardé celles du profil. Corriger ici coûte zéro crédit ; régénérer en coûtait 30, sans garantie. Garder l'original.

    GLB=modele.glb SORTIE=modele_jambes_courtes.glb K=0.5 Blender -b -P Tools/blender/meshy_raccourcir_jambes.py
"""
import bpy, os
from mathutils import Vector
GLB, SORTIE, K = os.environ["GLB"], os.environ["SORTIE"], float(os.environ.get("K", "0.55"))
for ob in list(bpy.data.objects): bpy.data.objects.remove(ob, do_unlink=True)
bpy.ops.import_scene.gltf(filepath=GLB)
ob = [o for o in bpy.data.objects if o.type == "MESH"][0]
me = ob.data; mw = ob.matrix_world; inv = mw.inverted()
pts = [mw @ v.co for v in me.vertices]
zmin = min(p.z for p in pts); zmax = max(p.z for p in pts); H = zmax - zmin
xs = [p.x for p in pts]; xc = (min(xs) + max(xs)) / 2
# entrejambe : le plus bas point du corps sur l'axe (bande centrale étroite)
bande = [p.z for p in pts if abs(p.x - xc) < 0.03 * H and p.z > zmin + 0.1 * H]
entrejambe = min(bande)
cheville = zmin + 0.09 * H
print("MESURE hauteur %.3f entrejambe %.3f (%.0f %%) cheville %.3f" % (H, entrejambe, 100 * (entrejambe - zmin) / H, cheville))
leve = (entrejambe - cheville) * (1 - K)
for v, p in zip(me.vertices, pts):
    if p.z >= entrejambe: continue
    if p.z > cheville: q = Vector((p.x, p.y, entrejambe - (entrejambe - p.z) * K))
    else: q = Vector((p.x, p.y, p.z + leve))
    v.co = inv @ q
me.update()
pts = [mw @ v.co for v in me.vertices]
print("MESURE nouvelle hauteur %.3f" % (max(p.z for p in pts) - min(p.z for p in pts)))
bpy.ops.export_scene.gltf(filepath=SORTIE, export_format="GLB")
