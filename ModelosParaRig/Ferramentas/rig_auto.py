"""
Rig automático para personagens em pose T sem esqueleto (alternativa ao Mixamo).
Monta um esqueleto com os nomes do Mixamo (o importador da Unity reconhece como Humanoid) a partir das
medidas do próprio modelo e distribui os pesos por região do corpo (braço, perna, tronco, cabeça).

Uso (na pasta ModelosParaRig/Ferramentas):
  blender -b --factory-startup --python rig_auto.py -- <origem.fbx> <saida.fbx> [altura_m]
Depois, na Unity: "Beyond The Mirror/Ato 3/5. Importar personagens".

Se o time rigar o mesmo modelo no Mixamo, basta salvar o arquivo do Mixamo por cima do <saida.fbx>.
"""
import sys, math
import bpy, mathutils
from mathutils import Vector, Matrix

argv = sys.argv[sys.argv.index("--") + 1:]
SRC, OUT = argv[0], argv[1]
H = float(argv[2]) if len(argv) > 2 else 1.80

# ------------------------------------------------------------------ carregar e normalizar
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=SRC)
meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
for o in meshes:
    mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
for o in list(bpy.context.scene.objects):
    if o.type != 'MESH':
        bpy.data.objects.remove(o, do_unlink=True)
# Malhas perdidas longe do corpo (sobras do Maya) estragariam a escala: ficam fora.
def _center_size(o):
    pts = [o.matrix_world @ v.co for v in o.data.vertices]
    if not pts: return None, 0.0
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return (lo + hi) / 2, (hi - lo).length
_main = max(meshes, key=lambda o: len(o.data.vertices))
_mc, _ms = _center_size(_main)
for o in list(meshes):
    _c, _ = _center_size(o)
    if _c is None or (_c - _mc).length > max(_ms, 1e-6) * 3:
        print("DESCARTADA (longe do corpo)", o.name)
        meshes.remove(o); bpy.data.objects.remove(o, do_unlink=True)
bpy.ops.object.select_all(action='DESELECT')
for o in meshes: o.select_set(True)
bpy.context.view_layer.objects.active = meshes[0]
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

def all_verts(objs=None):
    for o in (objs or meshes):
        for v in o.data.vertices:
            yield o.matrix_world @ v.co

def bounds(points):
    mn = Vector((1e9,) * 3); mx = -mn
    for w in points:
        mn = Vector(map(min, mn, w)); mx = Vector(map(max, mx, w))
    return mn, mx

mn, mx = bounds(all_verts())
s = H / (mx.z - mn.z)
offset = Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z))
T = Matrix.Scale(s, 4) @ Matrix.Translation(-offset)
for o in meshes:
    o.data.transform(T); o.data.update()

# Frente para -Y (padrão do Blender, vira +Z na Unity): os olhos têm de estar na frente da cabeça.
eyes = [o for o in meshes if "eye" in o.name.lower() and "brow" not in o.name.lower()]
head_pts = [w for w in all_verts() if w.z > 0.9 * H]
if eyes and head_pts:
    ey = sum((w.y for w in all_verts(eyes)), 0.0) / max(1, sum(len(o.data.vertices) for o in eyes))
    hy = sum(w.y for w in head_pts) / len(head_pts)
    if ey > hy:
        R = Matrix.Rotation(math.pi, 4, 'Z')
        for o in meshes:
            o.data.transform(R); o.data.update()
        print("GIRADO 180 (olhava para +Y)")

P = list(all_verts())
def centroid(pts):
    pts = list(pts)
    c = Vector((0, 0, 0))
    for p in pts: c += p
    return c / max(1, len(pts))

# ------------------------------------------------------------------ medidas da pose T
# Tronco: largura no peito (abaixo dos braços).
chest = [w for w in P if 0.66 * H < w.z < 0.71 * H]
torso_half = sorted(abs(w.x) for w in chest)[int(len(chest) * 0.98)] if chest else 0.10 * H
torso_half = max(0.07 * H, min(torso_half, 0.095 * H))  # mangas bufantes não alargam o ombro
far = [w for w in P if abs(w.x) > torso_half + 0.12 * H]           # braços esticados
span = max(abs(w.x) for w in P)
arm_z = sorted(w.z for w in far)[len(far) // 2] if far else 0.80 * H
arm_y = sorted(w.y for w in far)[len(far) // 2] if far else 0.0
shoulder_x = torso_half * 0.95
hand_len = 0.105 * H
wrist_x = span - hand_len
elbow_x = (shoulder_x + wrist_x) / 2

def arm_point(x, sign):
    # Centro do "tubo" do braço naquele x (meio entre o mais alto e o mais baixo), não a média dos vértices.
    pts = [w for w in P if abs(w.x - sign * x) < 0.015 * H and abs(w.z - arm_z) < 0.07 * H]
    if not pts:
        return Vector((sign * x, arm_y, arm_z))
    zs = [w.z for w in pts]; ys = [w.y for w in pts]
    return Vector((sign * x, (min(ys) + max(ys)) / 2, (min(zs) + max(zs)) / 2))

hip_z = 0.52 * H
knee_z = 0.28 * H
ankle_z = 0.045 * H
def leg_x(sign):
    # Pelo sapato (a saia longa enganaria a medida na altura do joelho).
    pts = [w for w in P if w.z < 0.04 * H and w.x * sign > 0.005]
    if pts:
        xs = [abs(w.x) for w in pts]
        return sign * max(0.035 * H, min(0.07 * H, (min(xs) + max(xs)) / 2))
    return sign * 0.05 * H

foot_pts = lambda sign: [w for w in P if w.z < 0.05 * H and w.x * sign > 0]
front_y = min((w.y for w in P if w.z < 0.05 * H), default=-0.08 * H)
mid_y = centroid([w for w in P if abs(w.z - hip_z) < 0.03 * H and abs(w.x) < torso_half]).y
head_pts = [w for w in P if w.z > 0.88 * H and abs(w.x) < 0.12 * H]
head_y = centroid(head_pts).y if head_pts else mid_y

# ------------------------------------------------------------------ esqueleto (nomes do Mixamo)
arm_data = bpy.data.armatures.new("Armature")
rig = bpy.data.objects.new("Armature", arm_data)
bpy.context.scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode='EDIT')
eb = arm_data.edit_bones

def bone(name, h, t, parent=None, connect=False):
    b = eb.new("mixamorig:" + name)
    b.head = h; b.tail = t; b.roll = 0.0
    if parent:
        b.parent = eb["mixamorig:" + parent]; b.use_connect = connect
    return b

hips = Vector((0, mid_y, hip_z + 0.02 * H))
spine = Vector((0, mid_y, 0.60 * H))
spine1 = Vector((0, mid_y, 0.68 * H))
spine2 = Vector((0, mid_y, 0.75 * H))
neck = Vector((0, (mid_y + head_y) / 2, 0.835 * H))
head_base = Vector((0, head_y, 0.88 * H))
head_top = Vector((0, head_y, H))
bone("Hips", hips, spine)
bone("Spine", spine, spine1, "Hips", True)
bone("Spine1", spine1, spine2, "Spine", True)
bone("Spine2", spine2, neck, "Spine1", True)
bone("Neck", neck, head_base, "Spine2", True)
bone("Head", head_base, head_top, "Neck", True)
bone("HeadTop_End", head_top, head_top + Vector((0, 0, 0.05 * H)), "Head", True)

landmarks = {}
for side, sign in (("Left", 1), ("Right", -1)):
    # Na Unity o lado esquerdo do personagem fica em +X do Blender quando ele olha para -Y.
    sh = arm_point(shoulder_x, sign); el = arm_point(elbow_x, sign); wr = arm_point(wrist_x, sign)
    tip = Vector((sign * (span - 0.02 * H), wr.y, wr.z))
    clav = Vector((sign * 0.04 * H, sh.y, sh.z - 0.01 * H))
    bone(side + "Shoulder", clav, sh, "Spine2")
    bone(side + "Arm", sh, el, side + "Shoulder", True)
    bone(side + "ForeArm", el, wr, side + "Arm", True)
    bone(side + "Hand", wr, tip, side + "ForeArm", True)
    x = leg_x(sign)
    hip = Vector((x, mid_y, hip_z)); knee = Vector((x, mid_y - 0.01 * H, knee_z))
    fp = foot_pts(sign)
    fy = min((w.y for w in fp), default=front_y)
    ankle = Vector((x, mid_y + 0.01 * H, ankle_z))
    toe = Vector((x, (ankle.y + fy) / 2 - 0.02 * H, 0.02 * H))
    toe_end = Vector((x, fy, 0.02 * H))
    bone(side + "UpLeg", hip, knee, "Hips")
    bone(side + "Leg", knee, ankle, side + "UpLeg", True)
    bone(side + "Foot", ankle, toe, side + "Leg", True)
    bone(side + "ToeBase", toe, toe_end, side + "Foot", True)
    bone(side + "Toe_End", toe_end, toe_end + Vector((0, -0.03 * H, 0)), side + "ToeBase", True)
    landmarks[side] = (sh, el, wr, hip, knee, ankle)
bpy.ops.object.mode_set(mode='OBJECT')
segments = {b.name[len("mixamorig:"):]: (b.head_local.copy(), b.tail_local.copy()) for b in arm_data.bones}

# ------------------------------------------------------------------ pesos por região
def seg_dist(p, a, b, scale):
    ab = b - a
    t = max(0.0, min(1.0, (p - a).dot(ab) / max(1e-9, ab.dot(ab))))
    d = p - (a + ab * t)
    return math.sqrt((d.x * scale.x) ** 2 + (d.y * scale.y) ** 2 + (d.z * scale.z) ** 2)

ONE = Vector((1, 1, 1))
SPINE_SCALE = Vector((0.25, 0.25, 1.0))   # o tronco segue a altura, não puxa pelos lados
# Perna/saia: a profundidade (frente/trás) pesa pouco, para camadas de pano (saia, avental) no mesmo
# ponto terem o mesmo peso e uma não atravessar a outra.
LEG_SCALE = Vector((1.0, 0.25, 1.0))

def candidates(w):
    side = "Left" if w.x > 0 else "Right"
    ax = abs(w.x)
    if ax > shoulder_x * 0.92 and abs(w.z - arm_z) < 0.11 * H:
        return [side + "Shoulder", side + "Arm", side + "ForeArm", side + "Hand"], ONE, 5.0
    if w.z > 0.86 * H:
        return ["Head"], ONE, 1.0
    if w.z > 0.80 * H and ax < shoulder_x:
        return ["Spine2", "Neck", "Head"], SPINE_SCALE, 4.0
    if w.z < hip_z - 0.04 * H:
        # Saia/calça: entre as pernas mistura os dois lados e o quadril (sem rasgar ao andar).
        c = ["LeftUpLeg", "RightUpLeg", "Hips", "LeftLeg", "RightLeg", "LeftFoot", "RightFoot",
             "LeftToeBase", "RightToeBase"]
        return c, LEG_SCALE, 3.0
    return ["Hips", "Spine", "Spine1", "Spine2", "LeftShoulder", "RightShoulder"], SPINE_SCALE, 4.0

for o in meshes:
    groups = {}
    for v in o.data.vertices:
        w = o.matrix_world @ v.co
        names, scale, power = candidates(w)
        if len(names) == 1:
            ws = [(names[0], 1.0)]
        else:
            ds = sorted((seg_dist(w, *segments[n], scale), n) for n in names)[:3 if names[0] == "LeftUpLeg" else 2]
            raw = [(n, 1.0 / max(d, 1e-4) ** power) for d, n in ds]
            tot = sum(x for _, x in raw)
            ws = [(n, x / tot) for n, x in raw if x / tot > 0.02]
            if names[0] == "LeftUpLeg":
                # Saia: quanto mais longe do eixo da perna, mais o pano segue o quadril (não rasga no passo).
                d_leg = min(seg_dist(w, *segments[n], LEG_SCALE) for n in names if "Leg" in n)
                f = max(0.0, min(0.85, (d_leg - 0.065 * H) / (0.08 * H)))
                if f > 0:
                    ws = [(n, x * (1 - f)) for n, x in ws]
                    ws.append(("Hips", f + sum(x for n, x in ws if n == "Hips")))
                    ws = [(n, x) for n, x in ws if n != "Hips"] + [ws[-1]]
        # Queixo comprido (estilo dos modelos do time): fica na altura do pescoço, mas à frente dele.
        # Sem isto o queixo seguia o pescoço e dobrava quando a cabeça mexia (vinco da boca ao queixo).
        if 0.78 * H < w.z <= 0.86 * H and abs(w.x) < shoulder_x:
            ahead = (neck.y - w.y) / H                     # frente é -Y
            f = max(0.0, min(1.0, (ahead - 0.035) / 0.015))
            if f > 0:
                ws = [(n, x * (1 - f)) for n, x in ws if n != "Head"] +                      [("Head", f + (1 - f) * sum(x for n, x in ws if n == "Head"))]
        for n, x in ws:
            g = groups.get(n) or o.vertex_groups.new(name="mixamorig:" + n)
            groups[n] = g
            g.add([v.index], x, 'REPLACE')

# ------------------------------------------------------------------ juntar e ligar ao esqueleto
bpy.ops.object.select_all(action='DESELECT')
for o in meshes: o.select_set(True)
main = max(meshes, key=lambda o: len(o.data.vertices))
bpy.context.view_layer.objects.active = main
bpy.ops.object.join()
body = bpy.context.view_layer.objects.active
body.name = "Corpo"
body.parent = rig
mod = body.modifiers.new("Armature", 'ARMATURE'); mod.object = rig

print("MEDIDAS torso_half=%.3f shoulder_x=%.3f wrist_x=%.3f span=%.3f arm_z=%.3f" % (torso_half, shoulder_x, wrist_x, span, arm_z))
for side, (sh, el, wr, hip, knee, ankle) in landmarks.items():
    print(" ", side, "ombro", tuple(round(v, 2) for v in sh), "pulso", tuple(round(v, 2) for v in wr), "quadril", tuple(round(v, 2) for v in hip))
print("OSSOS", len(arm_data.bones), "GRUPOS", len(body.vertex_groups), "VERTS", len(body.data.vertices))

bpy.ops.object.select_all(action='DESELECT')
rig.select_set(True); body.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.export_scene.fbx(
    filepath=OUT, use_selection=True, object_types={'ARMATURE', 'MESH'},
    apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
    use_armature_deform_only=False, add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X',
    armature_nodetype='NULL', bake_anim=False, path_mode='COPY', embed_textures=True, mesh_smooth_type='FACE')
print("EXPORTADO", OUT)
