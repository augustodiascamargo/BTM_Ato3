"""Funções comuns aos scripts de rig do Blender (carregar e normalizar o Guarda 3)."""
import bpy, mathutils
import os
# Modelo original sem esqueleto (ModelosParaRig/GuardaMuseu3.fbx), relativo a esta pasta.
SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "GuardaMuseu3.fbx")
TARGET_HEIGHT = 1.80

def load_clean():
    """Importa o Guarda 3, aplica todas as transformações e deixa 1,80 m, pés em z=0, centrado em x/y."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=SRC)
    meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    for o in meshes:
        mw = o.matrix_world.copy()
        o.parent = None
        o.matrix_world = mw
    for o in list(bpy.context.scene.objects):
        if o.type != 'MESH':
            bpy.data.objects.remove(o, do_unlink=True)
    bpy.ops.object.select_all(action='DESELECT')
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    mn, mx = bounds(meshes)
    s = TARGET_HEIGHT / (mx.z - mn.z)
    offset = mathutils.Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z))
    for o in meshes:
        o.data.transform(mathutils.Matrix.Scale(s, 4) @ mathutils.Matrix.Translation(-offset))
        o.data.update()
    return meshes

def bounds(objs, verts_filter=None):
    mn = mathutils.Vector((1e9,) * 3); mx = -mn
    for o in objs:
        for v in o.data.vertices:
            w = o.matrix_world @ v.co
            if verts_filter and not verts_filter(w): continue
            mn = mathutils.Vector(map(min, mn, w)); mx = mathutils.Vector(map(max, mx, w))
    return mn, mx

def by_name(meshes, *keys):
    return [o for o in meshes if any(k.lower() in (o.name + " " + " ".join(m.name for m in o.data.materials if m)).lower() for k in keys)]
