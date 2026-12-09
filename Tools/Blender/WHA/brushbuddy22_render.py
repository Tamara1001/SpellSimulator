# Render de revisión de la tanda brushbuddy22: Brushbuddy «parado» antes y después, y el «no» parado (después).
# Reproduce los ángulos de BrushbuddyRig (LiftProfile antes/después, HeadCounterPitch, ShakeYaw) sobre el FBX del juego.
# El sombrero es un sustituto (cono con ala) apoyado como BrushbuddyHatMath: el de verdad sale del avatar del jugador.
# Uso: blender.exe -b -P Tools/Blender/WHA/brushbuddy22_render.py -- <raiz_del_repo>
import bpy, math, os, sys
from mathutils import Vector, Quaternion, Matrix

ROOT = sys.argv[sys.argv.index("--") + 1]
FBX = os.path.join(ROOT, "Assets", "_Project", "Resources", "WHA", "WHA_Brushbuddy.fbx")
OUT = os.path.join(ROOT, "Docs", "Referencias", "WHA", "render", "brushbuddy22")
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

def mat(name, rgb):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (*rgb, 1); b.inputs["Roughness"].default_value = 0.8
    return m
HAT = mat("HatProxy", (0.20, 0.16, 0.42)); BAND = mat("HatBand", (0.85, 0.65, 0.25)); FLOOR = mat("Floor", (0.55, 0.62, 0.45))

LIFT_OLD = (0, 0, 0, 0, 4, 13, 18, 11)
LIFT_NEW = (0, 0, 0, 0, 4, 13, 18, 0)
HEAD_LEVEL, HAT_FWD, HAT_TILT = 0.75, 0.015, 10.0
HEAD_TOP_UP, HEAD_FWD, SINK = 0.079, 0.05, 0.025
CHAIN = ["Spine_0", "Spine_1", "Spine_2", "Spine_3", "Spine_4", "Spine_5", "Spine_6", "Head"]

def load(x):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=FBX)
    objs = [o for o in bpy.data.objects if o not in before]
    arm = next(o for o in objs if o.type == 'ARMATURE')
    tops = [o for o in objs if o.parent is None]
    for o in tops: o.location.x += x
    return arm, objs

def bone(arm, n):
    for b in arm.pose.bones:
        if b.name == n or b.name.endswith(n): return b
    raise KeyError(n)

def pose(arm, pitches, yaws=None, head_pitch_first=False):
    """pitches/yaws: grados por hueso (arriba positivo / giro a la izquierda positivo), sobre ejes del armature (como spineRight/spineUp)."""
    bpy.context.view_layer.update()
    # eje lateral y vertical del bicho en el espacio del armature: de la cola a la cabeza es el frente
    h0 = bone(arm, "Spine_0").bone.head_local; h7 = bone(arm, "Head").bone.tail_local
    fwd = (h7 - h0).normalized()
    up = Vector((0, 0, 1)) if abs(fwd.z) < 0.9 else Vector((0, 1, 0))
    up = (up - fwd * up.dot(fwd)).normalized()
    side = fwd.cross(up).normalized()   # rotar +θ sobre side lleva fwd hacia up (cabeza arriba)
    for i, n in enumerate(CHAIN):
        pb = bone(arm, n); pb.rotation_mode = 'QUATERNION'
        rest = pb.bone.matrix_local.to_quaternion()
        P = Quaternion(rest.inverted() @ side, math.radians(pitches[i]))
        Y = Quaternion(rest.inverted() @ up, math.radians(yaws[i] if yaws else 0.0))
        pb.rotation_quaternion = (P @ Y) if (head_pitch_first and i == len(CHAIN) - 1) else (Y @ P)
    bpy.context.view_layer.update()
    return fwd, up, side

def hat(arm, fwd, up, side, stand_offset):
    hb = bone(arm, "Head")
    base_local = hb.bone.head_local + up * (HEAD_TOP_UP - SINK) + fwd * HEAD_FWD
    pieces = []
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=0.068, depth=0.006); pieces.append(bpy.context.object)
    bpy.ops.mesh.primitive_cone_add(vertices=20, radius1=0.042, radius2=0.004, depth=0.10, location=(0, 0, 0.053)); pieces.append(bpy.context.object)
    bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=0.0425, depth=0.012, location=(0, 0, 0.009)); pieces.append(bpy.context.object)
    for p, m in zip(pieces, (HAT, HAT, BAND)): p.data.materials.append(m)
    with bpy.context.temp_override(active_object=pieces[0], selected_editable_objects=pieces):
        bpy.ops.object.join()
    h = pieces[0]
    # orientación de reposo: Z del sombrero = up del bicho; después del parado: corrido a la cara e inclinado adelante
    basis = Matrix((side, fwd, up)).transposed().to_4x4()
    tilt = Matrix.Rotation(math.radians(HAT_TILT * stand_offset), 4, side)
    loc = base_local + fwd * (HAT_FWD * stand_offset)
    rest_m = Matrix.Translation(loc) @ tilt @ basis
    # pegarlo a la cabeza: matriz en reposo relativa al hueso en reposo, aplicada al hueso posado
    rel = hb.bone.matrix_local.inverted() @ rest_m
    h.matrix_world = arm.matrix_world @ hb.matrix @ rel
    return h

def neck_sum(prof, k): return sum(prof[i] * k for i in range(7))

panels = []
k = 1.0   # parado del todo (lift 1, sin «te vio»)
# 1) antes: perfil viejo, la cabeza suma su propio levantamiento
a1, o1 = load(0.0)
f, u, s = pose(a1, [LIFT_OLD[i] * k for i in range(8)])
o1.append(hat(a1, f, u, s, 0.0))
# 2) después: el cuello sube igual, la cabeza deshace el 75 %; sombrero a la punta
a2, o2 = load(0.0); a2.location += Vector((0.45, 0, 0))
p2 = [LIFT_NEW[i] * k for i in range(8)]; p2[7] += -HEAD_LEVEL * neck_sum(LIFT_NEW, k)
f, u, s = pose(a2, p2, head_pitch_first=True)
o2.append(hat(a2, f, u, s, 1.0))
# 3) después: parado y diciendo «no» (pico del giro: Spine_6 22°, Head 17,6°)
a3, o3 = load(0.0); a3.location += Vector((0.90, 0, 0))
y3 = [0, 0, 0, 0, 0, 0, 22.0, 17.6]
f, u, s = pose(a3, p2, y3, head_pitch_first=True)
o3.append(hat(a3, f, u, s, 1.0))

def label(text, loc):
    bpy.ops.object.text_add(location=loc); t = bpy.context.object
    t.data.body = text; t.data.size = 0.055; t.data.align_x = 'CENTER'
    t.rotation_euler = (math.radians(70), 0, 0); t.data.materials.append(mat("Lbl", (0.1, 0.1, 0.15))); t.visible_shadow = False
    return t
L = [label("antes", (0.0, -0.55, 0.37)), label("después", (0.45, -0.55, 0.37)), label("después: «no»", (0.90, -0.55, 0.37))]

bpy.ops.mesh.primitive_plane_add(size=6, location=(0.45, 0, 0)); bpy.context.object.data.materials.append(FLOOR)
for eng in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT", "BLENDER_WORKBENCH"):
    try: scene.render.engine = eng; break
    except Exception: continue
scene.render.resolution_x, scene.render.resolution_y = 1600, 900
w = bpy.data.worlds.new("W"); scene.world = w; w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.75, 0.78, 0.85, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.7
sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", 'SUN')); sun.data.energy = 3
sun.rotation_euler = (math.radians(50), math.radians(10), math.radians(35)); scene.collection.objects.link(sun)
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); scene.collection.objects.link(cam); scene.camera = cam
cam.data.lens = 50

def shoot(name, loc, target):
    cam.location = loc
    cam.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = os.path.join(OUT, name + ".png"); bpy.ops.render.render(write_still=True)

# el frente del bicho: ver hacia dónde quedó la cabeza (para encuadrar de costado-frente)
hd = (a1.matrix_world @ bone(a1, "Head").bone.head_local)
tl = (a1.matrix_world @ bone(a1, "Spine_0").bone.head_local)
front = (hd - tl); front.z = 0; front.normalize()
mid = Vector((0.45, 0, 0)) + front * 0.25 + Vector((0, 0, 0.12))
sidev = Vector((front.y, -front.x, 0))
def only(objs, name, x):
    for grp in (o1, o2, o3):
        for o in grp: o.hide_render = grp is not objs
    for t in L: t.hide_render = True
    c = Vector((x, 0, 0)) + front * 0.30 + Vector((0, 0, 0.12))
    shoot(name, c + sidev * 1.25 + Vector((0, 0, 0.05)), c)
    for grp in (o1, o2, o3):
        for o in grp: o.hide_render = False
    for t in L: t.hide_render = False
only(o1, "brushbuddy22_perfil_antes", 0.0)
only(o2, "brushbuddy22_perfil_despues", 0.45)
shoot("brushbuddy22_parado_frente", mid + front * 1.9 + sidev * 0.9 + Vector((0, 0, 0.35)), mid)
print("LISTO", "frente", tuple(round(c, 3) for c in front))

# ---------------------------------------------------------------- v2 (build intermedia 8): alegría plantada y agarrado sobre el piso
def anchor_legs(arm):
    """Lo que hace BrushbuddyRig.AnchorAtLegs: Spine_6 y el rumbo de Spine_5 vuelven a donde estarían en reposo (plano del piso)."""
    bpy.context.view_layer.update()
    s5, s6 = bone(arm, "Spine_5"), bone(arm, "Spine_6")
    a0, d0 = s6.bone.head_local.copy(), (s6.bone.head_local - s5.bone.head_local)
    a1, d1 = s6.head.copy(), (s6.head - s5.head)
    ang = math.atan2(d1.y, d1.x) - math.atan2(d0.y, d0.x)
    C = Matrix.Translation((a0.x, a0.y, 0)) @ Matrix.Rotation(-ang, 4, 'Z') @ Matrix.Translation((-a1.x, -a1.y, 0))
    arm.matrix_world = arm.matrix_world @ C
    bpy.context.view_layer.update()

for o in bpy.data.objects:
    if o.type == 'FONT': o.hide_render = True
bpy.ops.mesh.primitive_plane_add(size=30, location=(4.0, 0, -0.001)); bpy.context.object.data.materials.append(FLOOR)
cam.data.lens = 35
WAG = [26.0, 18.2, 10.4, 0, 0, 0, 0, 0]   # BrushbuddyMotion.Wag en el pico (pesos 1; 0,7; 0,4)
g1, w1 = load(3.0); pose(g1, [0] * 8)
g2, w2 = load(3.0); pose(g2, [0] * 8, WAG)                      # antes: barre desde la punta de la cola
g3, w3 = load(3.0); pose(g3, [0] * 8, WAG); anchor_legs(g3)     # después: patitas plantadas, se menea la cola
ghost = mat("Ghost", (0.85, 0.85, 0.9))
for o in w1:
    if o.type == 'MESH': o.data = o.data.copy(); o.data.materials.clear(); o.data.materials.append(ghost)
g1.location.z -= 0.03
def wag_shot(name, show):
    for grp in (w1, w2, w3):
        for o in grp: o.hide_render = not (grp is w1 or grp is show)
    shoot(name, Vector((3.0, 0.0, 2.6)), Vector((3.0, 0.0, 0.0)))
wag_shot("brushbuddy22_alegria_antes", w2)
wag_shot("brushbuddy22_alegria_despues", w3)
for grp in (w1, w2, w3):
    for o in grp: o.hide_render = True

# agarrado de la cabeza con la mano a 0,55 m del piso
HAND = 0.55
def hang(x, fold):
    arm, objs = load(0.0)
    bpy.context.view_layer.update()
    hb = bone(arm, "Head").bone
    seg = (bone(arm, "Head").bone.head_local - bone(arm, "Spine_6").bone.head_local).length
    pitches = [0.0] * 8
    if fold:
        drop = (HAND - 0.08) / math.sin(math.radians(80))
        k = min(7.0, 7 - drop / seg)
        if k > 0:
            j = int(math.floor(k)); f = k - j
            if j + 1 <= 7: pitches[j + 1] += 90 * f
            if j >= 1: pitches[j] += 90 * (1 - f)
    pose(arm, pitches)
    # cuerpo: la cola acostada hacia atrás (si dobló) o colgando a 80°; la cabeza en la mano
    tilt = 0.0 if fold else -80.0
    arm.rotation_euler = (math.radians(tilt), 0, 0)
    bpy.context.view_layer.update()
    head_w = arm.matrix_world @ bone(arm, "Head").head
    arm.location += Vector((5.0, x, HAND)) - head_w
    if fold:   # bajar/subir para que la cola apoye en el piso sin hundirse (como el pliegue del rig)
        bpy.context.view_layer.update()
    return arm, objs
h1, o1h = hang(-0.6, False)
h2, o2h = hang(0.6, True)
for yy in (-0.6, 0.6):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=0.035, location=(5.0, yy, HAND + 0.07))
    bpy.context.object.data.materials.append(bpy.data.materials.get("Hand") or mat("Hand", (0.95, 0.75, 0.6)))
def tag(text, loc):
    bpy.ops.object.text_add(location=loc); t = bpy.context.object
    t.data.body = text; t.data.size = 0.08; t.data.align_x = 'CENTER'; t.visible_shadow = False
    t.rotation_euler = (math.radians(90), 0, math.radians(90)); t.data.materials.append(mat("Lbl2", (0.1, 0.1, 0.15)))
tag("antes: se entierra", (5.0, -0.6, 0.85)); tag("después: se apoya", (5.0, 0.6, 0.85))
shoot("brushbuddy22_agarrado_piso", Vector((7.6, 0.0, 0.55)), Vector((5.0, 0.0, 0.35)))
print("LISTO v2")
