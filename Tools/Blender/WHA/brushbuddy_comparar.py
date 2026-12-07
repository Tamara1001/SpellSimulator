# Render de revisión del rework del Brushbuddy (KI-160): el modelo viejo y el nuevo, lado a lado, junto a un jugador
# de 1,75 m y vistos desde la altura de los ojos. Además reimporta los FBX de los props WHA y lista medidas y pivots,
# para comprobar que llegan en metros (lo mismo que verá Unity con useFileScale = 1).
# Uso:
#   blender.exe -b -P Tools/Blender/WHA/brushbuddy_comparar.py -- <raiz_del_repo> [<fbx_viejo>=<rótulo> ...]
# El FBX viejo se saca de git:  git cat-file blob <commit>:Assets/_Project/Resources/WHA/WHA_Brushbuddy.fbx > viejo.fbx
import bpy, math, os, sys
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ROOT = argv[0]
OLDS = [a.split('=', 1) if '=' in a else (a, 'antes') for a in argv[1:]]
NEW = os.path.join(ROOT, "Assets", "_Project", "Resources", "WHA", "WHA_Brushbuddy.fbx")
MODELS = os.path.join(ROOT, "Assets", "_Project", "Art", "Models", "WHA")
OUT = os.path.join(ROOT, "Docs", "Referencias", "WHA", "render")

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

def mat(name, rgb):
    m = bpy.data.materials.new(name); m.use_nodes = True
    m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*rgb, 1)
    m.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.9
    return m

def import_fbx(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    return [o for o in bpy.data.objects if o not in before]

def bounds(objs):
    pts = [o.matrix_world @ Vector(c) for o in objs if o.type == 'MESH' for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return lo, hi

# ---------------------------------------------------------------- 1. medidas de los FBX (metros y pivots)
report = []
for f in sorted(os.listdir(MODELS)):
    if not f.endswith(".fbx"):
        continue
    objs = import_fbx(os.path.join(MODELS, f))
    lo, hi = bounds(objs)
    d = hi - lo
    report.append(f"{f:28s} tamaño {d.x:.3f} x {d.y:.3f} x {d.z:.3f} m   min {lo.x:+.3f} {lo.y:+.3f} {lo.z:+.3f}   max {hi.x:+.3f} {hi.y:+.3f} {hi.z:+.3f}")
    for o in objs:
        bpy.data.objects.remove(o, do_unlink=True)
print("MEDIDAS\n" + "\n".join(report))

# ---------------------------------------------------------------- 2. escena de comparación
def place(path, x, label):
    objs = import_fbx(path)
    for o in objs:
        if o.type == 'MESH':
            for m in o.data.materials:
                if m and "Ink" in m.name:
                    m.use_backface_culling = True   # el casco de tinta, igual que en Unity (Cull Back)
                    o.visible_shadow = False        # y sin sombra (ver wha_props.py)
    tops = [o for o in objs if o.parent is None]
    lo, hi = bounds(objs)
    for o in tops:
        o.location.x += x - (lo.x + hi.x) / 2
        o.location.y += -(lo.y + hi.y) / 2
        o.location.z += -lo.z
        o.rotation_euler.z += math.radians(-35)
    bpy.ops.object.text_add(location=(x - 0.3, -0.6, 0.002))
    t = bpy.context.active_object
    t.data.body = label; t.data.size = 0.09; t.data.extrude = 0.002
    t.data.materials.append(mat("Txt_" + label, (0.1, 0.1, 0.12)))
    d = hi - lo
    print(f"COMPARA {label}: {max(d.x, d.y):.3f} m de largo, {d.z:.3f} m de alto")
    return objs

xs = [-1.2 + 1.0 * i for i in range(len(OLDS) + 1)]
for (path, label), x in zip(OLDS, xs):
    place(path, x, label)
place(NEW, xs[len(OLDS)], "ahora")

bpy.ops.mesh.primitive_plane_add(size=60)
bpy.context.active_object.data.materials.append(mat("Pasto", (0.24, 0.40, 0.16)))
# jugador de referencia (1,75 m), parado al lado
bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=0.2, depth=1.75, location=(1.75, 0.6, 0.875))
bpy.context.active_object.data.materials.append(mat("Jugador", (0.33, 0.36, 0.48)))

scene.render.engine = 'BLENDER_EEVEE'
scene.render.resolution_x, scene.render.resolution_y = 1600, 1000
try:
    scene.view_settings.view_transform = 'Standard'
except Exception:
    pass
w = bpy.data.worlds.new("W"); scene.world = w; w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.75, 0.80, 0.88, 1)
w.node_tree.nodes["Background"].inputs[1].default_value = 0.7
sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", 'SUN'))
sun.data.energy = 2.5; sun.rotation_euler = (math.radians(45), 0, math.radians(30)); scene.collection.objects.link(sun)
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); scene.collection.objects.link(cam); scene.camera = cam

def shot(name, loc, target, lens):
    cam.location = loc; cam.data.lens = lens
    cam.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = os.path.join(OUT, name + ".png")
    bpy.ops.render.render(write_still=True)

shot("brushbuddy_antes_despues", (0.0, -3.2, 1.4), (-0.1, 0, 0.1), 30)
shot("brushbuddy_ojos_jugador", (0.6, -3.2, 1.6), (0.0, 0, 0.1), 26)   # desde los ojos de un jugador parado a ~3 m
print("LISTO")
