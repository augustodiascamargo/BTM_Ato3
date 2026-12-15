# Uso: blender -b --factory-startup --python achar_boca.py -- ../Rigados/<Nome>.fbx <Nome>
# Imprime "BOCA {...}"; copie os valores para Act3MouthBuilder.Table (up = boca[2], front = -boca[1], size = tamanhoCabeca).
"""Acha a boca (lábios pintados na textura) de um personagem rigado: centro, largura e altura,
em coordenadas relativas ao osso da cabeça e normalizadas pelo tamanho da cabeça."""
import bpy, sys, json, mathutils, statistics
argv = sys.argv[sys.argv.index("--") + 1:]
src, name = argv[0], argv[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
arm = next(o for o in bpy.context.scene.objects if o.type == 'ARMATURE')
hb = arm.data.bones["mixamorig:Head"]
head = arm.matrix_world @ hb.head_local
top = arm.matrix_world @ hb.tail_local
size = (top - head).length

def image_of(mat):
    if not mat or not mat.node_tree: return None
    for n in mat.node_tree.nodes:
        if n.type == 'TEX_IMAGE' and n.image and n.image.size[0] > 0:
            return n.image
    return None

cache = {}
def pixels(img):
    if img.name not in cache:
        cache[img.name] = (img.size[0], img.size[1], img.pixels[:])
    return cache[img.name]

def sample(img, uv):
    w, h, px = pixels(img)
    x = min(w - 1, max(0, int((uv.x % 1.0) * w)))
    y = min(h - 1, max(0, int((uv.y % 1.0) * h)))
    i = (y * w + x) * 4
    return px[i], px[i + 1], px[i + 2]

eyes = []
cands = []  # (pos, color)
for o in bpy.context.scene.objects:
    if o.type != 'MESH': continue
    me = o.data
    g = o.vertex_groups.get("mixamorig:Head")
    if g is None: continue
    uv = me.uv_layers.active
    wmat = o.matrix_world
    for poly in me.polygons:
        mat = me.materials[poly.material_index] if poly.material_index < len(me.materials) else None
        mname = (mat.name if mat else "").lower()
        img = image_of(mat)
        for li in poly.loop_indices:
            vi = me.loops[li].vertex_index
            v = me.vertices[vi]
            w = 0.0
            for ge in v.groups:
                if ge.group == g.index: w = ge.weight
            if w < 0.6: continue
            p = wmat @ v.co
            if "eye" in mname or "oeil" in mname:
                eyes.append(p); continue
            if img is None or uv is None: continue
            if "hair" in mname or "lash" in mname or "brow" in mname: continue
            cands.append((p, sample(img, uv.data[li].uv)))

eye = sum(eyes, mathutils.Vector()) / len(eyes) if eyes else head + (top - head) * 0.55
front_y = min(p.y for p, c in cands if abs(p.x - head.x) < 0.25 * size and head.z < p.z < eye.z)
face = [(p, c) for p, c in cands
        if abs(p.x - eye.x) < 0.22 * size and head.z - 0.05 * size < p.z < eye.z - 0.12 * size and p.y < front_y + 0.12 * size]
cols = [c for p, c in face]
med = [statistics.median(ch) for ch in zip(*cols)]
scored = sorted(face, key=lambda pc: -sum((a - b) ** 2 for a, b in zip(pc[1], med)))
top_n = scored[:max(6, len(scored) // 14)]
mc = sum((p for p, c in top_n), mathutils.Vector()) / len(top_n)
xs = [p.x for p, c in top_n]
zs = [p.z for p, c in top_n]
width = (max(xs) - min(xs))
res = {
    "nome": name,
    "tamanhoCabeca": size,
    # relativo ao osso da cabeça, normalizado (x = lado, y = frente(-)/trás(+), z = cima)
    "boca": [(mc.x - head.x) / size, (mc.y - head.y) / size, (mc.z - head.z) / size],
    "largura": width / size,
    "olhoZ": (eye.z - head.z) / size,
    "amostras": len(face),
}
print("BOCA " + json.dumps(res))
