# Modela los props de Witch Hat Atelier (ver Docs/Referencias/WHA) y los exporta a FBX.
# Uso (sin abrir la interfaz):
#   blender.exe -b -P Tools/Blender/wha_props.py -- <raiz_del_repo> [--sin-render]
# Salidas:
#   Tools/Blender/WHA/wha_props.blend           fuente editable
#   Assets/_Project/Art/Models/WHA/*.fbx        modelos para Unity
#   Docs/Referencias/WHA/render/*.png           vistas para revisar
import bpy, bmesh, math, os, random, sys
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ROOT = argv[0] if argv else os.getcwd()
DO_RENDER = "--sin-render" not in argv
OUT_BLEND = os.path.join(ROOT, "Tools", "Blender", "WHA")
OUT_FBX = os.path.join(ROOT, "Assets", "_Project", "Art", "Models", "WHA")
OUT_PNG = os.path.join(ROOT, "Docs", "Referencias", "WHA", "render")
for d in (OUT_BLEND, OUT_FBX, OUT_PNG):
    os.makedirs(d, exist_ok=True)

# ---------------------------------------------------------------- escena limpia
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
random.seed(7)

# ---------------------------------------------------------------- materiales
def mat(name, rgb, rough=0.6, metal=0.0, emit=None, strength=0.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (*rgb, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    if emit:
        b.inputs["Emission Color"].default_value = (*emit, 1)
        b.inputs["Emission Strength"].default_value = strength
    m.diffuse_color = (*rgb, 1)
    return m

M = {
    "stone": mat("WHA_Stone", (0.43, 0.41, 0.37), 0.85, emit=(1.0, 0.72, 0.28), strength=0.0),
    "stone_lit": mat("WHA_Stone_Lit", (0.9, 0.6, 0.2), 0.7, emit=(1.0, 0.6, 0.15), strength=3.5),
    "gold": mat("WHA_Gold", (0.86, 0.64, 0.24), 0.3, 1.0),
    "glass": mat("WHA_LanternGlass", (0.93, 0.91, 0.86), 0.25, emit=(1.0, 0.85, 0.55), strength=0.0),
    "glass_lit": mat("WHA_LanternGlass_Lit", (1.0, 0.85, 0.55), 0.25, emit=(1.0, 0.7, 0.3), strength=5.0),
    "wood": mat("WHA_Wood", (0.42, 0.27, 0.16), 0.8),
    "iron": mat("WHA_Iron", (0.12, 0.12, 0.13), 0.55, 0.8),
    "white": mat("WHA_PenWhite", (0.99, 0.98, 0.96), 0.4),
    "teal": mat("WHA_PenTeal", (0.33, 0.80, 0.84), 0.4),
    "steel": mat("WHA_Steel", (0.78, 0.79, 0.81), 0.25, 1.0),
    "cream": mat("WHA_BuddyCream", (0.99, 0.97, 0.92), 0.95),
    "black": mat("WHA_Black", (0.03, 0.03, 0.035), 0.35),
    "eyewhite": mat("WHA_EyeWhite", (0.97, 0.97, 0.97), 0.3),
}

# ---------------------------------------------------------------- utilidades
def last():
    return bpy.context.active_object

def setmat(o, m):
    o.data.materials.clear()
    o.data.materials.append(m)
    return o

def bake(o):
    """Aplica los modificadores reemplazando la malla por la evaluada."""
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
    o.modifiers.clear()
    old = o.data
    o.data = me
    if old.users == 0:
        bpy.data.meshes.remove(old)
    return o

def join(parts, name):
    for p in parts:
        if p.modifiers:
            bake(p)
    bpy.ops.object.select_all(action='DESELECT')
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    o = last()
    o.name = o.data.name = name
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return o

def smooth(o, angle=40):
    for p in o.data.polygons:
        p.use_smooth = True
    try:
        o.data.set_sharp_from_angle(angle=math.radians(angle))
    except Exception:
        pass
    return o

def set_origin(o, point):
    """Mueve el origen del objeto al punto (coordenadas de mundo)."""
    cur = bpy.context.scene.cursor
    cur.location = point
    bpy.ops.object.select_all(action='DESELECT')
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    o.location = (0, 0, 0)
    cur.location = (0, 0, 0)

def cyl(r, depth, loc, rot=(0, 0, 0), v=12, m=None, r2=None):
    if r2 is None:
        bpy.ops.mesh.primitive_cylinder_add(vertices=v, radius=r, depth=depth, location=loc, rotation=rot)
    else:
        bpy.ops.mesh.primitive_cone_add(vertices=v, radius1=r, radius2=r2, depth=depth, location=loc, rotation=rot)
    return setmat(last(), m) if m else last()

def sphere(r, loc, seg=16, rings=10, m=None, scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=rings, radius=r, location=loc)
    o = last()
    o.scale = scale
    return setmat(o, m) if m else o

def torus(R, r, loc, rot=(0, 0, 0), m=None, major=16, minor=6):
    bpy.ops.mesh.primitive_torus_add(major_radius=R, minor_radius=r, major_segments=major, minor_segments=minor, location=loc, rotation=rot)
    return setmat(last(), m) if m else last()

def bevel(o, w, seg=2):
    md = o.modifiers.new("Bevel", 'BEVEL')
    md.width = w
    md.segments = seg
    md.limit_method = 'ANGLE'
    return o

def mesh_from(name, verts, faces, m):
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.update()
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    return setmat(o, m)

def new_collection(name):
    c = bpy.data.collections.new(name)
    scene.collection.children.link(c)
    lc = bpy.context.view_layer.layer_collection.children[name]
    bpy.context.view_layer.active_layer_collection = lc
    return c

EXPORTS = []  # (objeto, nombre de archivo)

# ================================================================ 1. BALDOSAS
new_collection("Baldosas")
TH = 0.08

def tile_box(name, sx, sy, m):
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, TH / 2))
    o = last()
    o.scale = (sx, sy, TH)
    bpy.ops.object.transform_apply(scale=True)
    setmat(o, m)
    bevel(o, 0.018, 3)
    bake(o)
    o.name = o.data.name = name
    return o

def tile_cobble(name, m, seed=3):
    rnd = random.Random(seed)
    n = 14
    ring = []
    for i in range(n):
        a = i * 2 * math.pi / n
        r = 0.2 * (1 + rnd.uniform(-0.12, 0.1))
        ring.append((r * math.cos(a) * 1.05, r * math.sin(a) * 0.95))
    verts = [(x, y, 0) for x, y in ring] + [(x, y, TH) for x, y in ring]
    faces = [list(range(n - 1, -1, -1)), list(range(n, 2 * n))]
    faces += [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)]
    o = mesh_from(name, verts, faces, m)
    bevel(o, 0.02, 3)
    bake(o)
    return o

tA = tile_box("WHA_Tile_A", 0.5, 0.5, M["stone"])
tB = tile_box("WHA_Tile_B", 0.5, 0.3, M["stone"])
tC = tile_cobble("WHA_Tile_C", M["stone"])
for o in (tA, tB, tC):
    smooth(o, 35)
    EXPORTS.append((o, o.name))
tA.location = (-0.6, 0, 0); tC.location = (0.6, 0, 0)

# ================================================================ 2. LINTERNA + SOPORTE
new_collection("Linterna")
G, GL = M["gold"], M["glass"]
p = []
p.append(torus(0.028, 0.006, (0, 0, -0.03), rot=(math.pi / 2, 0, 0), m=G))
p.append(cyl(0.007, 0.024, (0, 0, -0.066), m=G, v=8))
p.append(cyl(0.095, 0.17, (0, 0, -0.16), m=G, v=12, r2=0.005))           # cono
p.append(cyl(0.102, 0.012, (0, 0, -0.248), m=G, v=16))                   # aro
p.append(sphere(0.12, (0, 0, -0.355), seg=20, rings=14, m=GL))          # globo
p.append(cyl(0.065, 0.045, (0, 0, -0.455), m=G, v=16, r2=0.108))        # plato
p.append(cyl(0.016, 0.016, (0, 0, -0.485), m=G, v=10))                   # botón
p.append(torus(0.010, 0.003, (0, 0, -0.503), rot=(math.pi / 2, 0, 0), m=G, major=10, minor=4))
p.append(torus(0.010, 0.003, (0, 0, -0.521), rot=(math.pi / 2, 0, math.pi / 2), m=G, major=10, minor=4))
p.append(cyl(0.022, 0.016, (0, 0, -0.546), m=G, v=8, r2=0.0))           # colgante arriba (punta hacia arriba)
p.append(cyl(0.022, 0.05, (0, 0, -0.57), m=G, v=8, r2=0.0))             # colgante abajo
p[-1].rotation_euler = (math.pi, 0, 0)
p[-1].location = (0, 0, -0.554 - 0.025)
lantern = join(p, "WHA_CocoLantern")
smooth(lantern, 35)
lantern.scale = (0.8, 0.8, 0.8)  # ~0.48 m total
bpy.ops.object.transform_apply(scale=True)
set_origin(lantern, (0, 0, 0))  # pivot en la anilla (para colgar)
EXPORTS.append((lantern, "WHA_CocoLantern"))

# soporte: poste de madera + escuadra de hierro con gancho
s = []
bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, 1.1))
post = last(); post.scale = (0.09, 0.09, 2.2); setmat(post, M["wood"]); bevel(post, 0.01, 1); s.append(post)
bpy.ops.mesh.primitive_cube_add(size=1, location=(0.27, 0, 2.05))
arm = last(); arm.scale = (0.5, 0.025, 0.025); setmat(arm, M["iron"]); s.append(arm)
bpy.ops.mesh.primitive_cube_add(size=1, location=(0.17, 0, 1.92))
brace = last(); brace.scale = (0.36, 0.02, 0.02); brace.rotation_euler = (0, -math.atan2(0.24, 0.255), 0); setmat(brace, M["iron"]); s.append(brace)
s.append(cyl(0.006, 0.06, (0.48, 0, 2.01), m=M["iron"], v=8))           # varilla del gancho
s.append(torus(0.018, 0.005, (0.48, 0, 1.975), rot=(math.pi / 2, 0, 0), m=M["iron"], major=12, minor=4))
s.append(cyl(0.16, 0.05, (0, 0, 0.025), m=M["stone"], v=8))            # zapata de piedra
support = join(s, "WHA_LanternPost")
smooth(support, 30)
set_origin(support, (0, 0, 0))
EXPORTS.append((support, "WHA_LanternPost"))
HOOK = Vector((0.48, 0, 1.955))  # donde cuelga la anilla

# ================================================================ 3. PLUMA DE COCO
new_collection("Pluma")
L = 0.25
u = L / 100.0
def X(t):
    return t * u

pp = []
# remate trasero tipo bala + anillo
pp.append(cyl(0.0001, X(5), (X(2.5), 0, 0), rot=(0, math.pi / 2, 0), m=G, v=12, r2=0.0052))
pp.append(cyl(0.0052, X(2), (X(6), 0, 0), rot=(0, math.pi / 2, 0), m=G, v=12))
pp.append(cyl(0.0064, X(2.5), (X(8.25), 0, 0), rot=(0, math.pi / 2, 0), m=G, v=12))
# mango turquesa (cono truncado) + rombos dorados arriba y abajo
pp.append(cyl(0.0058, X(23.5), (X(21.25), 0, 0), rot=(0, math.pi / 2, 0), m=M["teal"], v=12, r2=0.0092))
def grip_r(t):
    return 0.0058 + (0.0092 - 0.0058) * (t - 9.5) / 23.5
for t in (14, 19, 24, 29):
    for side in (1, -1):
        bpy.ops.mesh.primitive_cube_add(size=1, location=(X(t), 0, side * (grip_r(t) + 0.0002)))
        d = last(); d.scale = (0.0032, 0.0032, 0.0014); d.rotation_euler = (0, 0, math.radians(45)); setmat(d, G); pp.append(d)
pp.append(cyl(0.0102, X(2.2), (X(34.1), 0, 0), rot=(0, math.pi / 2, 0), m=G, v=16))
# cuerpo blanco: loft de elipses (ancho en Y, chato en Z)
prof = [(35.2, 4.6), (38, 5.3), (42, 6.7), (46, 8.7), (50, 9.5), (54, 9.4), (57, 8.8), (60, 8.5),
        (63, 9.8), (67, 11.6), (71, 12.0), (75, 11.6), (79, 10.0), (83, 7.6), (86, 5.0), (88.5, 3.2), (90.3, 2.3)]
ZK = 0.42
NS = 16
bm = bmesh.new()
rings = []
for t, w in prof:
    hw = w * u
    ring = [bm.verts.new((X(t), hw * math.cos(2 * math.pi * k / NS), ZK * hw * math.sin(2 * math.pi * k / NS))) for k in range(NS)]
    rings.append(ring)
for a, b in zip(rings, rings[1:]):
    for k in range(NS):
        bm.faces.new((a[k], a[(k + 1) % NS], b[(k + 1) % NS], b[k]))
bm.faces.new(list(reversed(rings[0])))
bm.faces.new(rings[-1])
bm.normal_update()
me = bpy.data.meshes.new("PenBody"); bm.to_mesh(me); bm.free()
body = bpy.data.objects.new("PenBody", me); bpy.context.collection.objects.link(body); setmat(body, M["white"]); pp.append(body)

def half_w(t):
    for (t0, w0), (t1, w1) in zip(prof, prof[1:]):
        if t0 <= t <= t1:
            return (w0 + (w1 - w0) * (t - t0) / (t1 - t0)) * u
    return prof[-1][1] * u

def surf_z(t):
    return ZK * half_w(t) + 0.0003

def flat(name, pts2d, faces, t_center, side):
    z = side * surf_z(t_center)
    vs = [(X(t_center) + x, y, z) for x, y in pts2d]
    fs = faces if side > 0 else [list(reversed(f)) for f in faces]
    return mesh_from(name, vs, fs, G)

# estrella de 8 puntas en el lóbulo grande (cara de arriba y de abajo)
star = [(0.0, 0.0)]
for i in range(16):
    a = i * math.pi / 8
    r = 6 * u if i % 2 == 0 else 2.6 * u
    star.append((r * math.cos(a), r * math.sin(a)))
star_f = [[0, 1 + i, 1 + (i + 1) % 16] for i in range(16)]
# rombo hueco en el lóbulo chico
ro, ri = 3.2 * u, 2.2 * u
dia = [(ro, 0), (0, ro), (-ro, 0), (0, -ro), (ri, 0), (0, ri), (-ri, 0), (0, -ri)]
dia_f = [[i, (i + 1) % 4, 4 + (i + 1) % 4, 4 + i] for i in range(4)]
for side in (1, -1):
    pp.append(flat("Star", star, star_f, 71, side))
    pp.append(flat("Diamond", dia, dia_f, 48, side))
    for t, dy in ((41, -3), (41, 3), (56, 0), (85, 0)):
        pp.append(sphere(0.0011, (X(t), dy * u, side * (surf_z(t) - 0.0002)), seg=8, rings=4, m=G, scale=(1, 1, 0.5)))
# virola y plumín
pp.append(cyl(0.0056, X(2.5), (X(91.4), 0, 0), rot=(0, math.pi / 2, 0), m=G, v=12))
nib = cyl(0.005, X(7.5), (X(96.4), 0, 0), rot=(0, math.pi / 2, 0), m=M["steel"], v=8, r2=0.0002)
nib.scale = (1, 1, 1); pp.append(nib)
pen = join(pp, "WHA_CocoPen")
# aplastar el plumín: se hace por vértices (los de x > 92.6u)
for v in pen.data.vertices:
    if v.co.x > X(92.6):
        v.co.z *= 0.35
smooth(pen, 35)
set_origin(pen, (X(100), 0, 0))  # pivot en la punta del plumín, como Pen
EXPORTS.append((pen, "WHA_CocoPen"))

# ================================================================ 4. BRUSHBUDDY
new_collection("Brushbuddy")
def tube(name, pts, kind='NURBS'):
    cd = bpy.data.curves.new(name, 'CURVE')
    cd.dimensions = '3D'; cd.bevel_depth = 1.0; cd.bevel_resolution = 4; cd.resolution_u = 8; cd.use_fill_caps = True
    sp = cd.splines.new(kind)
    sp.points.add(len(pts) - 1)
    for i, (x, y, z, r) in enumerate(pts):
        sp.points[i].co = (x, y, z, 1); sp.points[i].radius = r
    if kind == 'NURBS':
        sp.order_u = 3; sp.use_endpoint_u = True
    ob = bpy.data.objects.new(name, cd); bpy.context.collection.objects.link(ob)
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.object.convert(target='MESH')
    return setmat(last(), M["cream"])
HEAD_Z = 0.15
bb = [tube("BuddyColumn", [(0, 0, 0.035, 0.040), (0, 0, 0.09, 0.037), (0, 0, HEAD_Z, 0.034)], 'POLY')]
bb.append(tube("BuddyTail", [(0, -0.005, 0.032, 0.036), (-0.055, -0.04, 0.029, 0.031), (-0.06, -0.11, 0.026, 0.027),
                             (0.0, -0.145, 0.023, 0.024), (0.085, -0.115, 0.021, 0.021), (0.115, -0.045, 0.019, 0.018), (0.112, 0.01, 0.018, 0.016)]))
bb.append(sphere(0.034, (0, 0, HEAD_Z), seg=16, rings=10, m=M["cream"], scale=(1, 1, 1.15)))   # cúpula de la cabeza
bb.append(sphere(0.040, (0, 0, 0.035), seg=16, rings=10, m=M["cream"]))                    # base redondeada
bb.append(sphere(0.016, (0.112, 0.01, 0.018), seg=12, rings=8, m=M["cream"]))              # punta de la cola
for sx in (-1, 1):
    ex, ey, ez = sx * 0.0165, 0.029, HEAD_Z + 0.002
    bb.append(cyl(0.0145, 0.006, (ex, ey, ez), rot=(math.pi / 2, 0, 0), m=M["eyewhite"], v=16))
    bb.append(sphere(0.0108, (ex, ey + 0.004, ez), seg=12, rings=8, m=M["black"], scale=(1, 0.6, 1)))
# manitos (pecho) y patitas (base): 3 garras cada una
def claw(base, direction, m=M["black"]):
    out = []
    for k in (-1, 0, 1):
        d = Vector(direction).normalized()
        side = Vector((k * 0.004, 0, 0))
        c = cyl(0.0022, 0.011, (0, 0, 0), m=m, v=6, r2=0.0004)
        c.rotation_mode = 'QUATERNION'
        c.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(d)
        c.location = Vector(base) + side + d * 0.0045
        out.append(c)
    return out
for sx in (-1, 1):
    bb += claw((sx * 0.016, 0.035, 0.085), (sx * 0.15, 0.6, -0.8))
    bb += claw((sx * 0.018, 0.036, 0.004), (sx * 0.1, 1.0, -0.1))
buddy = join(bb, "WHA_Brushbuddy")
smooth(buddy, 50)
set_origin(buddy, (0, 0, 0))
EXPORTS.append((buddy, "WHA_Brushbuddy"))

# ---------------------------------------------------------------- guardar + exportar
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT_BLEND, "wha_props.blend"))
for o, fname in EXPORTS:
    bpy.ops.object.select_all(action='DESELECT')
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    loc = o.location.copy(); o.location = (0, 0, 0)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT_FBX, fname + ".fbx"), use_selection=True,
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                             mesh_smooth_type='FACE', use_mesh_modifiers=True, bake_space_transform=True)
    o.location = loc

stats = {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o, _ in EXPORTS}
print("TRIS", stats)

# ---------------------------------------------------------------- renders de revisión
if DO_RENDER:
    for eng in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT", "BLENDER_WORKBENCH"):
        try:
            scene.render.engine = eng
            break
        except Exception:
            continue
    scene.render.resolution_x = scene.render.resolution_y = 1000
    scene.render.film_transparent = False
    try:
        scene.view_settings.view_transform = 'Standard'
    except Exception:
        pass
    world = bpy.data.worlds.new("W"); scene.world = world; world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.75, 0.78, 0.85, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.6
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", 'SUN'))
    sun.data.energy = 2.2; sun.rotation_euler = (math.radians(50), math.radians(10), math.radians(35))
    scene.collection.objects.link(sun)
    bpy.ops.mesh.primitive_plane_add(size=40, location=(0, 0, 0))
    floor = setmat(last(), mat("WHA_Floor", (0.30, 0.36, 0.24), 0.95)); floor.name = "Floor"
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); scene.collection.objects.link(cam)
    scene.camera = cam

    every = [o for o, _ in EXPORTS]
    def shot(name, objs, target, dist, elev=25, azim=35, lens=50, extra=()):
        for o in bpy.data.objects:
            if o.type == 'MESH' and o.name != "Floor":
                o.hide_render = o not in objs and o not in extra
        cam.data.lens = lens
        e, a = math.radians(elev), math.radians(azim)
        t = Vector(target)
        cam.location = t + Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))) * dist
        cam.rotation_euler = (t - cam.location).to_track_quat('-Z', 'Y').to_euler()
        scene.render.filepath = os.path.join(OUT_PNG, name + ".png")
        bpy.ops.render.render(write_still=True)

    # baldosas: fila apagada + fila encendida
    lit = []
    for o, dx in ((tA, -0.6), (tB, 0.0), (tC, 0.6)):
        o.location = (dx, 0.35, 0)
        c = o.copy(); c.data = o.data.copy(); scene.collection.objects.link(c)
        c.location = (dx, -0.35, 0); c.data.materials[0] = M["stone_lit"]; lit.append(c)
    shot("baldosas", [tA, tB, tC], (0, 0, 0.04), 2.6, elev=40, azim=20, extra=lit)

    # linterna colgada del soporte, encendida
    support.location = (0, 0, 0)
    lant = lantern.copy(); lant.data = lantern.data.copy(); scene.collection.objects.link(lant)
    lant.location = HOOK
    for i, m_ in enumerate(lant.data.materials):
        if m_ == M["glass"]:
            lant.data.materials[i] = M["glass_lit"]
    pl = bpy.data.objects.new("LampLight", bpy.data.lights.new("LampLight", 'POINT'))
    pl.data.energy = 60; pl.data.color = (1, 0.8, 0.5); pl.location = HOOK + Vector((0, 0, -0.29)); scene.collection.objects.link(pl)
    shot("linterna_soporte", [support], (0.3, 0, 1.45), 2.9, elev=8, azim=30, extra=[lant])
    pl.hide_render = True
    # linterna sola, de cerca y apagada
    lantern.location = (0, 0, 0.62)
    shot("linterna_cerca", [lantern], (0, 0, 0.38), 1.25, elev=12, azim=25)

    # pluma: de arriba (cara decorada) y en perspectiva
    pen.location = (0, 0, 0.03)
    shot("pluma_arriba", [pen], (-0.125, 0, 0.03), 0.42, elev=89, azim=0)
    shot("pluma_perspectiva", [pen], (-0.125, 0, 0.03), 0.38, elev=30, azim=25)

    # brushbuddy de frente y 3/4
    buddy.location = (0, 0, 0)
    shot("brushbuddy_frente", [buddy], (0, -0.03, 0.08), 0.6, elev=10, azim=180)
    shot("brushbuddy_3cuartos", [buddy], (0.02, -0.05, 0.07), 0.7, elev=22, azim=140)
print("LISTO")
