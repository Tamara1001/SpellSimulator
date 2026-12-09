# Render de revisión de la tanda brushbuddy23: Brushbuddy CAMINANDO, antes (modelo y pose de main) y después (ojos en la cara de la
# panza de la cabeza, sombrerito en la punta, cuello erguido ~90°). Mismos ángulos que BrushbuddyRig; sombrero sustituto.
# Uso: blender.exe -b -P Tools/Blender/WHA/brushbuddy23_render.py -- <raiz> <fbx_antes> <fbx_despues>
import bpy, math, os, sys
from mathutils import Vector, Quaternion, Matrix

A = sys.argv[sys.argv.index("--") + 1:]
ROOT, FBX_OLD, FBX_NEW = A[0], A[1], A[2]
OUT = os.path.join(ROOT, "Docs", "Referencias", "WHA", "render", "brushbuddy23")
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
def mat(name, rgb):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (*rgb, 1); b.inputs["Roughness"].default_value = 0.8
    return m
HAT = mat("HatProxy", (0.20, 0.16, 0.42)); BAND = mat("HatBand", (0.85, 0.65, 0.25)); FLOOR = mat("Floor", (0.55, 0.62, 0.45))
CHAIN = ["Spine_0", "Spine_1", "Spine_2", "Spine_3", "Spine_4", "Spine_5", "Spine_6", "Head"]
# Pose caminando en main (brushbuddy22): lift 0,2, LiftProfile {0,0,0,0,4,13,18,0} y la cabeza deshace el 75 % del cuello.
OLD = [0, 0, 0, 0, 4 * 0.2, 13 * 0.2, 18 * 0.2, 0]; OLD[7] = -0.75 * sum(OLD[:7])
# Pose caminando con brushbuddy23: lift 1, LiftProfile {0,0,0,0,0,0,50,40}: Spine_6 + Head erguidos (90°), sin compensar.
NEW = [0, 0, 0, 0, 0, 0, 50, 40]

def load(path, x):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    objs = [o for o in bpy.data.objects if o not in before]
    arm = next(o for o in objs if o.type == 'ARMATURE')
    arm.location.x += x
    return arm, objs
def bone(arm, n):
    for b in arm.pose.bones:
        if b.name == n or b.name.endswith(n): return b
    raise KeyError(n)
def axes(arm):
    h0 = bone(arm, "Spine_0").bone.head_local; h7 = bone(arm, "Head").bone.tail_local
    fwd = (h7 - h0).normalized()
    up = Vector((0, 0, 1)) if abs(fwd.z) < 0.9 else Vector((0, 1, 0))
    up = (up - fwd * up.dot(fwd)).normalized()
    return fwd, up, fwd.cross(up).normalized()
def pose(arm, pitches):
    fwd, up, side = axes(arm)
    for i, n in enumerate(CHAIN):
        pb = bone(arm, n); pb.rotation_mode = 'QUATERNION'
        rest = pb.bone.matrix_local.to_quaternion()
        pb.rotation_quaternion = Quaternion(rest.inverted() @ side, math.radians(pitches[i]))
    bpy.context.view_layer.update()
def hat(arm, tip):
    """tip=False: montaje de main (coronilla: arriba 0,079 − 0,025, adelante 0,05, eje = arriba). tip=True: brushbuddy23 (punta de la
    cabeza: adelante 0,125 − 0,025 desde el hueso Head, eje = adelante de la cabeza)."""
    fwd, up, side = axes(arm)
    hb = bone(arm, "Head")
    pieces = []
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=0.065, depth=0.006); pieces.append(bpy.context.object)
    bpy.ops.mesh.primitive_cone_add(vertices=20, radius1=0.040, radius2=0.004, depth=0.10, location=(0, 0, 0.053)); pieces.append(bpy.context.object)
    bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=0.0405, depth=0.012, location=(0, 0, 0.009)); pieces.append(bpy.context.object)
    for p, m in zip(pieces, (HAT, HAT, BAND)): p.data.materials.append(m)
    with bpy.context.temp_override(active_object=pieces[0], selected_editable_objects=pieces):
        bpy.ops.object.join()
    h = pieces[0]
    if tip:
        loc = hb.bone.head_local + fwd * (0.125 - 0.025); basis = Matrix((side, -up, fwd)).transposed().to_4x4()
    else:
        loc = hb.bone.head_local + up * (0.079 - 0.025) + fwd * 0.05; basis = Matrix((side, fwd, up)).transposed().to_4x4()
    rel = hb.bone.matrix_local.inverted() @ (Matrix.Translation(loc) @ basis)
    h.matrix_world = arm.matrix_world @ hb.matrix @ rel
    return h

a_old, o_old = load(FBX_OLD, 0.0); pose(a_old, OLD); o_old.append(hat(a_old, False))
a_new, o_new = load(FBX_NEW, 0.6); pose(a_new, NEW); o_new.append(hat(a_new, True))
stat = lambda objs: {o.name.split(".")[0]: len(o.data.vertices) for o in objs if o.type == 'MESH'}
print("VERTS antes", stat(o_old), "después", stat(o_new))

def label(text, loc):
    bpy.ops.object.text_add(location=loc); t = bpy.context.object
    t.data.body = text; t.data.size = 0.06; t.data.align_x = 'CENTER'; t.visible_shadow = False
    t.rotation_euler = (math.radians(80), 0, 0); t.data.materials.append(mat("Lbl", (0.1, 0.1, 0.15)))
    return t
L = [label("antes (main)", (0.0, -0.55, 0.42)), label("después (brushbuddy23)", (0.6, -0.55, 0.42))]
bpy.ops.mesh.primitive_plane_add(size=30, location=(0.3, 0, 0)); bpy.context.object.data.materials.append(FLOOR)
for eng in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT", "BLENDER_WORKBENCH"):
    try: scene.render.engine = eng; break
    except Exception: continue
scene.render.resolution_x, scene.render.resolution_y = 1600, 900
w = bpy.data.worlds.new("W"); scene.world = w; w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.75, 0.78, 0.85, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.7
sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", 'SUN')); sun.data.energy = 3
sun.rotation_euler = (math.radians(50), math.radians(10), math.radians(35)); scene.collection.objects.link(sun)
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); scene.collection.objects.link(cam); scene.camera = cam
def shoot(name, loc, target, lens=50):
    cam.data.lens = lens; cam.location = loc
    cam.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = os.path.join(OUT, name + ".png"); bpy.ops.render.render(write_still=True)
def only(objs):
    for grp in (o_old, o_new):
        for o in grp: o.hide_render = grp is not objs
    for t in L: t.hide_render = True
def all_():
    for grp in (o_old, o_new):
        for o in grp: o.hide_render = False
    for t in L: t.hide_render = False
# el frente del bicho es -Y (la cabeza)
shoot("brushbuddy23_caminando_frente", Vector((0.3, -2.3, 0.55)), Vector((0.3, -0.3, 0.16)))
only(o_old); shoot("brushbuddy23_perfil_antes", Vector((-1.6, -0.25, 0.25)), Vector((0.0, -0.25, 0.14)))
only(o_new); shoot("brushbuddy23_perfil_despues", Vector((-1.0, -0.30, 0.25)), Vector((0.6, -0.30, 0.18)))
only(o_new); shoot("brushbuddy23_cara", Vector((0.6, -1.05, 0.28)), Vector((0.6, -0.4, 0.24)), lens=60)
all_()
print("LISTO")
