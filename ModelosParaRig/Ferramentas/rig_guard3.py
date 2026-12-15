"""
Rig do Guarda 3 (o Mixamo não consegue): esqueleto com nomes do Mixamo + pesos por peça.
Uso (na pasta ModelosParaRig/Ferramentas):
  blender -b --factory-startup --python rig_guard3.py -- ../Rigados/GuardaMuseu3.fbx
Depois, na Unity: "Beyond The Mirror/Ato 3/5. Importar personagens".
"""
import sys, math
import os
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import bpy, mathutils
from mathutils import Vector
from common import load_clean, bounds

argv = sys.argv[sys.argv.index("--") + 1:]
OUT_FBX = argv[0]
OUT_BLEND = argv[1] if len(argv) > 1 else None

meshes = load_clean()
# Sobra do modelo: pedaço de cabelo fora do lugar, escondido dentro do corpo; aparecia ao curvar a coluna.
for o in [o for o in meshes if o.name == "Mesh1"]:
    meshes.remove(o); bpy.data.objects.remove(o, do_unlink=True)
M = {o.name: o for o in meshes}

def verts(objs, f=None):
    out = []
    for o in objs:
        for v in o.data.vertices:
            w = o.matrix_world @ v.co
            if f is None or f(w):
                out.append(w)
    return out

def centroid(points):
    c = Vector((0, 0, 0))
    for p in points: c += p
    return c / max(1, len(points))

# ------------------------------------------------------------------ marcos
arms = [M["BRAS_POSE_LOWPOLY"]]
cuffs = [M["FIN_MANCHE_1_LOWPOLY"]]
head = M["HEAD_LOWPOLY"]
hmn, hmx = bounds([head])

def arm_side(sign):
    side = lambda w: w.x * sign > 0
    cuff_pts = verts(cuffs, side)
    cuff = centroid(cuff_pts)
    # Pulso na borda externa do punho da manga: a manga inteira fica no antebraço e a mão dobra depois dela
    # (com o pulso no meio do punho, a mão dobrando separava a manga do punho).
    wrist_x = max(abs(p.x) for p in cuff_pts)
    root = centroid(verts(arms, lambda w: side(w) and abs(w.x) < 0.42))
    shoulder = Vector((sign * 0.37, root.y, root.z))
    wrist = Vector((sign * wrist_x, cuff.y, cuff.z))
    mid_x = (abs(shoulder.x) + wrist_x) / 2
    elbow_pts = verts(arms, lambda w: side(w) and abs(abs(w.x) - mid_x) < 0.03)
    elbow = centroid(elbow_pts); elbow.x = sign * mid_x
    tip_pts = verts(arms, lambda w: side(w) and abs(w.x) > wrist_x + 0.12)
    tip = centroid(tip_pts) if tip_pts else wrist + Vector((sign * 0.15, 0, -0.05))
    clav = Vector((sign * 0.07, root.y, root.z - 0.02))
    return clav, shoulder, elbow, wrist, tip

def leg_side(sign):
    leg = M["JAMBE_1_LOWPOLY"] if sign > 0 else M["JAMBE_2_LOWPOLY"]
    shoe = M["CHAUSSURE_1_LOWPOLY"] if sign > 0 else M["CHAUSSURE_2_LOWPOLY"]
    lmn, lmx = bounds([leg]); smn, smx = bounds([shoe])
    x = (lmn.x + lmx.x) / 2
    top = centroid(verts([leg], lambda w: w.z > lmx.z - 0.03))
    hip = Vector((x, top.y, 0.57))
    # joelho: ponto mais à frente da perna, no meio da altura (as pernas são dobradas)
    knee_pts = verts([leg], lambda w: abs(w.z - 0.27) < 0.03)
    knee = centroid(knee_pts); knee.x = x
    ankle = centroid(verts([leg], lambda w: w.z < lmn.z + 0.03)); ankle.x = x; ankle.z = max(ankle.z, 0.085)
    toe = Vector((x, smn.y + 0.07, 0.035))
    toe_end = Vector((x, smn.y, 0.035))
    return hip, knee, ankle, toe, toe_end

L = {"arm": arm_side(+1), "leg": leg_side(+1)}
R = {"arm": arm_side(-1), "leg": leg_side(-1)}

hips = Vector((0, 0.02, 0.62))
spine = Vector((0, 0.02, 0.78))
spine1 = Vector((0, 0.02, 0.98))
spine2 = Vector((0, 0.02, 1.16))
neck = Vector((0, (hmn.y + hmx.y) / 2 + 0.06, hmn.z + 0.02))
head_base = Vector((0, (hmn.y + hmx.y) / 2, hmn.z + 0.12))
head_top = Vector((0, (hmn.y + hmx.y) / 2, 1.80))

# ------------------------------------------------------------------ esqueleto
arm_data = bpy.data.armatures.new("Armature")
rig = bpy.data.objects.new("Armature", arm_data)
bpy.context.scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode='EDIT')
eb = arm_data.edit_bones

def bone(name, h, t, parent=None, connect=False):
    b = eb.new("mixamorig:" + name)
    b.head = h; b.tail = t
    if parent: b.parent = eb["mixamorig:" + parent]; b.use_connect = connect
    return b

bone("Hips", hips, spine)
bone("Spine", spine, spine1, "Hips", True)
bone("Spine1", spine1, spine2, "Spine", True)
bone("Spine2", spine2, neck, "Spine1", True)
bone("Neck", neck, head_base, "Spine2", True)
bone("Head", head_base, head_top, "Neck", True)
bone("HeadTop_End", head_top, head_top + Vector((0, 0, 0.1)), "Head", True)
for side, d in (("Left", L), ("Right", R)):
    clav, sh, el, wr, tip = d["arm"]
    bone(side + "Shoulder", clav, sh, "Spine2")
    bone(side + "Arm", sh, el, side + "Shoulder", True)
    bone(side + "ForeArm", el, wr, side + "Arm", True)
    bone(side + "Hand", wr, tip, side + "ForeArm", True)
    hip, knee, ankle, toe, toe_end = d["leg"]
    bone(side + "UpLeg", hip, knee, "Hips")
    bone(side + "Leg", knee, ankle, side + "UpLeg", True)
    bone(side + "Foot", ankle, toe, side + "Leg", True)
    bone(side + "ToeBase", toe, toe_end, side + "Foot", True)
    bone(side + "Toe_End", toe_end, toe_end + Vector((0, -0.05, 0)), side + "ToeBase", True)
# rolos consistentes (eixo Z do osso para a frente/cima), como o Mixamo
for b in eb:
    b.roll = 0.0
bpy.ops.object.mode_set(mode='OBJECT')

segments = {b.name: (rig.matrix_world @ b.head_local, rig.matrix_world @ b.tail_local) for b in arm_data.bones}

# ------------------------------------------------------------------ pesos
def seg_dist(p, a, b, scale):
    ab = b - a
    t = max(0.0, min(1.0, (p - a).dot(ab) / max(1e-9, ab.dot(ab))))
    d = p - (a + ab * t)
    return math.sqrt((d.x * scale.x) ** 2 + (d.y * scale.y) ** 2 + (d.z * scale.z) ** 2)

def weigh(obj, bones_for_vertex, power=4.0, top=3, scale=Vector((1, 1, 1))):
    groups = {}
    for v in obj.data.vertices:
        w = obj.matrix_world @ v.co
        names = bones_for_vertex(w)
        if isinstance(names, str):
            names = [names]
        if len(names) == 1:
            ws = [(names[0], 1.0)]
        else:
            ds = sorted(((seg_dist(w, *segments["mixamorig:" + n], scale), n) for n in names))[:top]
            raw = [(n, 1.0 / max(d, 1e-4) ** power) for d, n in ds]
            tot = sum(x for _, x in raw)
            ws = [(n, x / tot) for n, x in raw if x / tot > 0.01]
        for n, x in ws:
            g = groups.get(n) or obj.vertex_groups.new(name="mixamorig:" + n)
            groups[n] = g
            g.add([v.index], x, 'REPLACE')

def side_of(w): return "Left" if w.x > 0 else "Right"

for name, o in M.items():
    if name in ("HEAD_LOWPOLY", "OEIL_GAUCHE_LOWPOLY", "OEIL_DROIT_LOWPOLY", "Mesh", "Mesh2", "Mesh3"):
        weigh(o, lambda w: "Head")
    elif name in ("PANTALON_LOWPOLY", "CEINTURE_LOWPOLY", "BOUCLE_CEINTURE_LOWPOLY"):
        weigh(o, lambda w: "Hips")
    elif name == "BODY_LOWPOLY":
        # o "ovo" acompanha a coluna pela altura (x/y pesam pouco), sem puxar pelos braços
        weigh(o, lambda w: ["Hips", "Spine", "Spine1", "Spine2", "Neck"], power=3.0, top=2,
              scale=Vector((0.15, 0.15, 1.0)))
    elif name.startswith("JAMBE"):
        weigh(o, lambda w: [side_of(w) + "UpLeg", side_of(w) + "Leg", side_of(w) + "Foot"], power=5.0, top=2)
    elif name.startswith("CHAUSSURE"):
        weigh(o, lambda w: [side_of(w) + "Foot", side_of(w) + "ToeBase"], power=5.0, top=2)
    elif name.startswith("BRAS_POSE"):
        weigh(o, lambda w: [side_of(w) + "Arm", side_of(w) + "ForeArm", side_of(w) + "Hand"], power=5.0, top=2)
    elif name.startswith("FIN_MANCHE"):
        weigh(o, lambda w: side_of(w) + "ForeArm")   # fim da manga: preso ao antebraço
    else:
        print("SEM REGRA:", name)
        weigh(o, lambda w: "Hips")

# ------------------------------------------------------------------ texturas que faltam no FBX original
# BRAS_POSE (braços + mãos) e BOUCLE_CEINTURE (fivela) apontam para arquivos de outro PC e não vêm embutidos.
# Sem eles ficariam brancos (roxos no Blender): manga com a cor média do paletó, mãos com a cor média da
# pele e fivela dourada. Se as texturas aparecerem, basta trocar por elas e rodar o script de novo.
def mean_color(material_name, min_lum=0.12):
    mat = bpy.data.materials.get(material_name)
    img = next((n.image for n in (mat.node_tree.nodes if mat and mat.node_tree else [])
                if n.type == 'TEX_IMAGE' and n.image and n.image.size[0] > 0), None)
    if img is None:
        return None
    px = img.pixels[:]
    r = g = b = n = 0.0
    step = 4 * 97                                   # amostra ~1 a cada 97 pixels
    for i in range(0, len(px) - 3, step):
        lum = 0.3 * px[i] + 0.59 * px[i + 1] + 0.11 * px[i + 2]
        if lum >= min_lum:
            r += px[i]; g += px[i + 1]; b += px[i + 2]; n += 1
    return (r / n, g / n, b / n, 1.0) if n else None

def flat_material(name, color, metallic=0.0, roughness=0.6):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = color
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    mat.diffuse_color = color
    return mat

def missing_texture(mat_name):
    mat = bpy.data.materials.get(mat_name)
    return mat is not None and not any(n.type == 'TEX_IMAGE' and n.image and n.image.size[0] > 0
                                       for n in (mat.node_tree.nodes if mat.node_tree else []))

coat = mean_color("BODY_LOWPOLY") or (0.28, 0.22, 0.14, 1.0)
skin = mean_color("HEAD_LOWPOLY", min_lum=0.35) or (0.72, 0.72, 0.70, 1.0)
arm_obj = M["BRAS_POSE_LOWPOLY"]
if missing_texture("BRAS_POSE_LOWPOLY"):
    sleeve_mat = flat_material("Guarda3_Manga", coat)
    hand_mat = flat_material("Guarda3_Maos", skin)
    arm_obj.data.materials.clear()
    arm_obj.data.materials.append(sleeve_mat)
    arm_obj.data.materials.append(hand_mat)
    wrist_x = min(abs(L["arm"][3].x), abs(R["arm"][3].x)) + 0.02
    for poly in arm_obj.data.polygons:
        c = arm_obj.matrix_world @ poly.center
        poly.material_index = 1 if abs(c.x) > wrist_x else 0
    print("BRACO sem textura: manga", tuple(round(v, 2) for v in coat), "maos", tuple(round(v, 2) for v in skin))
buckle = M["BOUCLE_CEINTURE_LOWPOLY"]
if missing_texture("BOUCLE_CEINTURE_LOWPOLY"):
    buckle.data.materials.clear()
    buckle.data.materials.append(flat_material("Guarda3_Fivela", (0.78, 0.6, 0.24, 1.0), metallic=0.8, roughness=0.35))
    print("FIVELA sem textura: dourada")

# ------------------------------------------------------------------ juntar e ligar ao esqueleto
bpy.ops.object.select_all(action='DESELECT')
for o in meshes: o.select_set(True)
bpy.context.view_layer.objects.active = M["BODY_LOWPOLY"]
bpy.ops.object.join()
body = bpy.context.view_layer.objects.active
body.name = "GuardaMuseu3_Corpo"
body.parent = rig
mod = body.modifiers.new("Armature", 'ARMATURE'); mod.object = rig

print("OSSOS", len(arm_data.bones), "GRUPOS", len(body.vertex_groups), "VERTS", len(body.data.vertices))
for b in arm_data.bones:
    print(f"  {b.name:26} head={tuple(round(v,3) for v in b.head_local)} tail={tuple(round(v,3) for v in b.tail_local)}")

if OUT_BLEND:
    bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)

# ------------------------------------------------------------------ exportar para a Unity
bpy.ops.object.select_all(action='DESELECT')
rig.select_set(True); body.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.export_scene.fbx(
    filepath=OUT_FBX, use_selection=True, object_types={'ARMATURE', 'MESH'},
    apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
    use_armature_deform_only=False, add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X',
    armature_nodetype='NULL', bake_anim=False, path_mode='COPY', embed_textures=True, mesh_smooth_type='FACE')
print("EXPORTADO", OUT_FBX)
