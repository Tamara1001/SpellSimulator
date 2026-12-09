# Modela los props de Witch Hat Atelier (ver Docs/Referencias/WHA) y los exporta a FBX.
# Uso (sin abrir la interfaz):
#   blender.exe -b -P Tools/Blender/wha_props.py -- <raiz_del_repo> [--sin-render] [--solo WHA_CocoPen,WHA_InkWand]
# Salidas:
#   Tools/Blender/WHA/wha_props.blend           fuente editable
#   Assets/_Project/Art/Models/WHA/*.fbx        modelos para Unity (baldosas, linterna, pluma, varita, libro, Windowway, espejo)
#   Assets/_Project/Resources/WHA/WHA_Brushbuddy.fbx  mascota riggeada (la carga BrushbuddySpawner)
#   Docs/Referencias/WHA/render/*.png           vistas para revisar
import bpy, bmesh, math, os, random, sys
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ROOT = argv[0] if argv else os.getcwd()
DO_RENDER = "--sin-render" not in argv
# --solo A,B: exporta solo esos FBX (el resto queda como está en git; re-exportar cambia los bytes aunque el modelo sea igual)
ONLY = set(argv[argv.index("--solo") + 1].split(",")) if "--solo" in argv else set()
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
    # Oro sin metalicidad: con metallic 1 el URP Lit importado lo mostraba gris (sin sondas de reflejo). Tono saturado.
    "gold": mat("WHA_Gold", (0.90, 0.66, 0.22), 0.35, 0.0),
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
    set_origin(o, (0, 0, 0))  # pivot abajo al centro (antes quedaba a media altura y se hundía 4 cm)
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
# W5 (2026-12-07): poste octogonal que se afina, zócalo de piedra de dos escalones, virola y capitel con remate dorado, brazo
# redondo con voluta y escuadra. El gancho queda en el mismo lugar (HOOK) y el pie en el origen.
M["iron"] = mat("WHA_Iron", (0.22, 0.22, 0.26), 0.55, 0.0)    # sin metalicidad (URP sin sondas lo ve gris)
RX = (0, math.pi / 2, 0)
s = []
s.append(cyl(0.16, 0.05, (0, 0, 0.025), m=M["stone"], v=8))            # zapata de piedra
s.append(cyl(0.115, 0.045, (0, 0, 0.0725), m=M["stone"], v=8))         # segundo escalón
s.append(cyl(0.068, 0.06, (0, 0, 0.125), m=M["wood"], v=8))            # base del poste
s.append(cyl(0.056, 1.90, (0, 0, 1.10), m=M["wood"], v=8, r2=0.047))   # fuste que se afina
s.append(cyl(0.058, 0.045, (0, 0, 2.05), m=M["iron"], v=8))            # abrazadera del brazo
s.append(cyl(0.068, 0.035, (0, 0, 2.0875), m=M["wood"], v=8))          # capitel
s.append(cyl(0.068, 0.085, (0, 0, 2.1475), m=M["wood"], v=8, r2=0.0))  # techito
s.append(sphere(0.016, (0, 0, 2.195), seg=10, rings=6, m=M["gold"]))   # remate
s.append(cyl(0.012, 0.44, (0.27, 0, 2.05), rot=RX, m=M["iron"], v=8))  # brazo
s.append(sphere(0.016, (0.49, 0, 2.05), seg=8, rings=6, m=M["iron"]))  # bolita de la punta
bpy.ops.mesh.primitive_cube_add(size=1, location=(0.17, 0, 1.92))
brace = last(); brace.scale = (0.36, 0.018, 0.018); brace.rotation_euler = (0, -math.atan2(0.24, 0.255), 0); setmat(brace, M["iron"]); s.append(brace)
s.append(torus(0.035, 0.0055, (0.13, 0, 1.995), rot=(math.pi / 2, 0, 0), m=M["iron"], major=14, minor=4))   # voluta
s.append(cyl(0.006, 0.06, (0.48, 0, 2.01), m=M["iron"], v=8))           # varilla del gancho
s.append(torus(0.018, 0.005, (0.48, 0, 1.975), rot=(math.pi / 2, 0, 0), m=M["iron"], major=12, minor=4))
support = join(s, "WHA_LanternPost")
smooth(support, 30)
set_origin(support, (0, 0, 0))
EXPORTS.append((support, "WHA_LanternPost"))
HOOK = Vector((0.48, 0, 1.955))  # donde cuelga la anilla

# ================================================================ 3. PLUMA DE COCO
new_collection("Pluma")
# W1 (MODELOS_PRIORIDADES): «latón pintado», no metal PBR. Metallic 0 y rugoso: con metallic 1 el URP Lit sin sondas lo deja
# gris, y StylizedLit no tiene especular. El plumín también es acero pintado (gris azulado claro, sin metalicidad).
M["painted_brass"] = mat("WHA_PaintedBrass", (0.86, 0.64, 0.25), 0.7, 0.0)
M["nib"] = mat("WHA_NibSteelMetal", (0.78, 0.80, 0.84), 0.5, 0.0)
G = M["painted_brass"]   # en esta sección, todo lo dorado de la pluma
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
nib = cyl(0.005, X(7.5), (X(96.4), 0, 0), rot=(0, math.pi / 2, 0), m=M["nib"], v=8, r2=0.0002)
nib.scale = (1, 1, 1); pp.append(nib)
pen = join(pp, "WHA_CocoPen")
# aplastar el plumín: se hace por vértices (los de x > 92.6u)
for v in pen.data.vertices:
    if v.co.x > X(92.6):
        v.co.z *= 0.35
smooth(pen, 35)
set_origin(pen, (X(100), 0, 0))  # pivot en la punta del plumín, como Pen
EXPORTS.append((pen, "WHA_CocoPen"))

# ================================================================ 4. BRUSHBUDDY (riggeado)
# Rework 2026-12-07 (KI-160), segunda vuelta. Tamara: más grande y llamativo, con contorno y peludito; después, sobre la
# primera versión: «muchos pinchos, le falta largo, la cola rosa está mal». Referencias del manga/anime (enlaces en
# Docs/WHA_MODELOS.md §2): gusano MUY largo y parejo (≈9 veces más largo que grueso), todo crema, pelo corto y suave de
# borde ondulado, cola del mismo color y grosor, cabeza redonda con ojos chicos y garritas diminutas. Tercera vuelta: «la cola
# parece un tumor; siempre el mismo grosor, peludito y tierno, patitas más cerca de la cabeza, menos bizco».
# Mira hacia -Y (en Unity, +Z).
# Esqueleto (NO cambiar nombres: BrushbuddyRig los busca): Root, Spine_0 (cola) ... Spine_6, Head, Leg_FL/FR/BL/BR.
# El movimiento (gatear, levantar la cabeza, huir, volar) lo hace BrushbuddyRig en Unity.
#
# Pelaje: ondulación suave de GEOMETRÍA OPACA en la misma malla del cuerpo (no tarjetas con alfa ni shells). Cada vértice
# se infla según un ruido suave (copos redondeados de ~1,7 cm, peinados apenas hacia la cola) con grano por vértice.
# Costo: 0 triángulos extra respecto de un tubo liso de la misma densidad, sin alpha test (en el GPU por tiles del Quest el
# alpha test rompe el early-Z y hace overdraw), sin shader propio, y el contorno de tinta sigue el borde ondulado sin grietas.
#
# Contorno: casco invertido propio, objeto aparte «WHA_Brushbuddy_Tinta» (cuerpo + blancos de los ojos inflados INK metros
# por la normal y con las caras dadas vuelta, material de tinta). Con cualquier material URP de cara frontal (Cull Back) se
# ve como línea alrededor de la silueta, así funciona sin tocar código. Si el juego pasa el Brushbuddy a StylizedLit (pase
# InkOutline), basta con apagar ese renderer. Ver Docs/WHA_MODELOS.md §2.
new_collection("Brushbuddy")
M["buddy"] = mat("WHA_BuddyCream", (0.98, 0.93, 0.80), 0.95)     # crema cálido de las ilustraciones a color
M["claw"] = mat("WHA_BuddyClaw", (0.22, 0.14, 0.10), 0.6)        # garritas marrón oscuro
M["buddy_ink"] = mat("WHA_BuddyInk", (0.118, 0.141, 0.2), 1.0)   # mismo color que _OutlineColor de StylizedLit
M["buddy_ink"].use_backface_culling = True                       # en EEVEE el casco se ve como en Unity
B_LEN = 1.00                 # largo total, punta a punta (v1: 0,41; primera vuelta: 0,64)
R_BODY = 0.060               # radio del cuerpo sin pelo (parejo de punta a punta)
R_TAILB = R_BODY             # la cola tiene el mismo grosor que el resto (Tamara: «siempre el mismo grosor»)
B_Z = 0.085                  # altura del eje
FUR = 0.013                  # alto de la ondulación del pelo (suave, sin puntas)
INK = 0.006                  # grosor del contorno (≈2 px a 3 m en 1080p)
NRING, NSIDE = 72, 24        # anillos interiores y lados del tubo (más finos: borde de pelo más menudo)
CHAIN = ["Spine_0", "Spine_1", "Spine_2", "Spine_3", "Spine_4", "Spine_5", "Spine_6", "Head"]
y_tail, y_head = B_LEN / 2, -B_LEN / 2
R_HEAD = R_BODY * 1.05
HEAD_C = Vector((0, y_head + R_HEAD, B_Z))   # centro de la «esfera» de la cabeza
rnd_b = random.Random(11)
WAVES = [(Vector((rnd_b.uniform(-1, 1), rnd_b.uniform(-1, 1), rnd_b.uniform(-1, 1))).normalized() * rnd_b.uniform(330, 420),
          rnd_b.uniform(0, 2 * math.pi)) for _ in range(6)]

def smoothstep(e0, e1, x):
    t = max(0.0, min(1.0, (x - e0) / (e1 - e0)))
    return t * t * (3 - 2 * t)

def soft_noise(p):
    """Ruido suave en [0, 1] (suma de ondas en direcciones al azar): copos redondeados de ~1,7 cm."""
    v = sum(math.sin(k.dot(p) + ph) for k, ph in WAVES) / len(WAVES)
    return 0.5 + 0.5 * max(-1.0, min(1.0, v * 1.8))

def b_profile(s):
    """s: 0 en la punta de la cola, 1 en la punta de la cabeza. Devuelve (y, radio, radio_base)."""
    y = y_tail + (y_head - y_tail) * s
    tail_w = 1 - smoothstep(0.02, 0.22, s)                       # la cola se ensancha en el último 20 %
    rb = R_BODY + (R_TAILB - R_BODY) * tail_w
    d_t, d_h = s * B_LEN, (1 - s) * B_LEN
    # brushbuddy23b: la cabeza se ensancha de a poco hasta R_HEAD (antes saltaba 3 mm justo donde empieza: con el cuello erguido
    # se veía un anillo, como una gorra, debajo de la cara).
    r = rb + (R_HEAD - rb) * smoothstep(R_HEAD * 2.5, R_HEAD * 0.8, d_h)
    if d_t < rb:
        r = rb * math.sqrt(max(0.0, 1 - (1 - d_t / rb) ** 2))
    if d_h < R_HEAD:
        r *= math.sqrt(max(0.0, 1 - (1 - d_h / R_HEAD) ** 2))
    return y, r, rb

NAPE_SMOOTH = float(os.environ.get("BB_NAPE", "0.8"))   # brushbuddy23b: cuánto se alisa el pelo de la nuca (0 a 1)
def fur_amount(p, nrm, s, r, rb):
    """Cuánto pelo lleva un vértice: lisa la cara y la panza, más esponjosa la cola."""
    m = min(1.0, r / (0.4 * rb))                        # se apaga en las puntas
    m *= smoothstep(-0.9, -0.45, nrm.z)                 # panza casi lisa (no atraviesa el piso)
    m *= 1.0 + 0.35 * (1 - smoothstep(0.02, 0.10, s))   # punta de la cola apenas más mechuda (sin cambiar el grosor)
    # brushbuddy23b: la nuca (el lado de arriba del cuello, que se pliega al erguirse) casi lisa: los copos de pelo apretados en el
    # pliegue hacían escalones. Se apaga en el pliegue (base de la cabeza), solo arriba.
    u = (y_tail - p.y) / (B_LEN / 8)
    nape = smoothstep(5.6, 6.3, u) * (1 - smoothstep(7.85, 8.3, u)) * smoothstep(0.0, 0.5, nrm.z)   # 23b: el pliegue ahora es la base de la cabeza
    m *= 1.0 - NAPE_SMOOTH * nape
    # brushbuddy23b: el pelo se afina de a poco hacia la punta de la cabeza (antes se cortaba en la cabeza: con el cuello erguido quedaba un
    # anillo, «la gorra», justo debajo de la cara). La cara (panza de la cabeza) ya es lisa por la regla de la panza.
    m *= 0.3 + 0.7 * smoothstep(0.02, 0.22, p.y - y_head)
    return m

bm = bmesh.new()
col_t = bm.verts.new((0, y_tail, B_Z))
rings = []
for i in range(1, NRING + 1):
    t = i / (NRING + 1)
    s = 0.7 * t + 0.3 * (0.5 - 0.5 * math.cos(math.pi * t))     # más anillos en las puntas
    y, r, rb = b_profile(s)
    off = 0.5 * (i % 2)                                         # anillos escalonados: rejilla de triángulos
    ring = []
    for k in range(NSIDE):
        a = 2 * math.pi * (k + off) / NSIDE
        nrm = Vector((math.cos(a), 0, math.sin(a)))
        p = Vector((r * nrm.x, y, B_Z + r * nrm.z))
        amt = fur_amount(p, nrm, s, r, rb)
        n_ = soft_noise(p)
        # inflado suave por el ruido (+ un poquito de grano por vértice) y peinado leve hacia la cola (+Y)
        h = FUR * amt * (0.45 + 0.55 * n_ + rnd_b.uniform(-0.2, 0.2))   # grano por vértice: borde «peludito»
        p += nrm * h + Vector((0, 0.5 * h, 0))
        ring.append(bm.verts.new(tuple(p)))
    rings.append(ring)
col_h = bm.verts.new((0, y_head, B_Z))
col_t.co.y += FUR * 1.2                                         # punta de la cola, un poco más redonda
def tri(a, b, c):
    try:
        return bm.faces.new((a, b, c))
    except ValueError:
        return None
for k in range(NSIDE):                                          # polos
    tri(col_t, rings[0][(k + 1) % NSIDE], rings[0][k])
    tri(col_h, rings[-1][k], rings[-1][(k + 1) % NSIDE])
for i in range(len(rings) - 1):
    A, B_ = rings[i], rings[i + 1]
    for k in range(NSIDE):
        k1 = (k + 1) % NSIDE
        if (i + 1) % 2 == 0:   # A sin desfase y B corrido medio lado (o al revés, en el else)
            tri(A[k], A[k1], B_[k]); tri(A[k1], B_[k1], B_[k])
        else:
            tri(A[k], B_[k1], B_[k]); tri(A[k], A[k1], B_[k1])
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
me = bpy.data.meshes.new("BuddyBody"); bm.to_mesh(me); bm.free()
bodyb = bpy.data.objects.new("BuddyBody", me); bpy.context.collection.objects.link(bodyb)
setmat(bodyb, M["buddy"])
seg_len = B_LEN / len(CHAIN)
centers = [y_tail - (i + 0.5) * seg_len for i in range(len(CHAIN))]
bg = {n: bodyb.vertex_groups.new(name=n) for n in CHAIN}
# brushbuddy23b (Tamara: «tiene mal la nuca»): con el cuello erguido (Spine_6 50° + Head 40°) el reparto lineal entre dos huesos
# pellizcaba el lado de adentro de la curva (la nuca). Ahora cada vértice reparte con una campana suave (B-spline cúbica sobre la
# posición a lo largo de la cadena, hasta 4 huesos): el giro de cada articulación se reparte en ~2 huesos y la nuca queda redonda.
WEIGHT_K = os.environ.get("BB_WEIGHT", "cubic")
def bspline(x):
    x = abs(x)
    if WEIGHT_K == "linear":
        return max(0.0, 1.0 - x)
    if WEIGHT_K == "quad":
        return 0.75 - x * x if x < 0.5 else (0.5 * (1.5 - x) ** 2 if x < 1.5 else 0.0)
    return (4 - 6 * x * x + 3 * x ** 3) / 6 if x < 1 else ((2 - x) ** 3 / 6 if x < 2 else 0.0)
for v in bodyb.data.vertices:
    u = (y_tail - v.co.y) / seg_len - 0.5          # en unidades de hueso: el hueso i tiene el centro en u = i
    u = max(0.0, min(len(CHAIN) - 1.0, u))
    ws = [bspline(u - i) for i in range(len(CHAIN))]
    tot = sum(ws)
    for i, w in enumerate(ws):
        if w > 1e-4:
            bg[CHAIN[i]].add([v.index], w / tot, 'REPLACE')

def rigid(o, group):
    o.vertex_groups.new(name=group).add(list(range(len(o.data.vertices))), 1.0, 'REPLACE')
    return o

def aimed(o, d):
    """Orienta el eje Z local del objeto a lo largo de d (para los ojos chatos)."""
    o.rotation_euler = d.to_track_quat('Z', 'Y').to_euler()
    return o

parts = [bodyb]
eye_whites = []
# ojos chicos y redondos (manga: blanco con pupila grande y un brillito). Las pupilas miran las dos al frente (paralelas),
# no según la curva de la cabeza: así no queda bizco. Pupila grande y brillo arriba = mirada tierna.
# brushbuddy23 (Tamara, con la referencia del anime): camina SIEMPRE erguido, con la punta de la cabeza arriba (el rig levanta ~90° el
# cuello). Así que la cara es el lado de la panza de la cabeza: acostado, los ojos mirarían el piso; erguido, miran al frente, y la
# punta (con el sombrerito, BrushbuddyHatMath.TipMount) queda arriba. FACE lleva una dirección «del gusano erguido» (-Y adelante,
# +Z arriba) a la cabeza en reposo (acostada): adelante -> panza, arriba -> punta.
def FACE(v):
    return Vector((v.x, -v.z, v.y))
EYE_FWD = FACE(Vector((0, -1, 0.0))).normalized()
for sx in (-1, 1):
    d = FACE(Vector((sx * 0.40, -0.86, 0.16))).normalized()   # más abajo en la cara que antes (0,40): el ala del gorrito no los tapa
    c = HEAD_C + d * (R_HEAD - 0.004)
    w = aimed(sphere(0.016, c, seg=10, rings=6, m=M["eyewhite"], scale=(1, 1, 0.55)), d)
    p_ = aimed(sphere(0.0128, c + EYE_FWD * 0.0062 + d * 0.001, seg=10, rings=5, m=M["black"], scale=(1, 1, 0.5)), EYE_FWD)
    U = FACE(Vector((0, 0, 1)))
    up = U - d * d.dot(U)
    glint = sphere(0.0034, c + EYE_FWD * 0.0128 + up.normalized() * 0.0045 + Vector((sx * 0.003, 0, 0)), seg=6, rings=3, m=M["eyewhite"])
    parts += [rigid(w, "Head"), rigid(p_, "Head"), rigid(glint, "Head")]
    eye_whites.append(w)
# 4 patitas cortas, todas en el frente (cerca de la cabeza, como bracitos): muñón crema + 3 garritas diminutas
# brushbuddy23b (Tamara, con el peluche y el anime de referencia): las delanteras atrás de los ojos, con un cuello CORTO (la cabeza, que
# se levanta sola 90° caminando en 4 patas); 17,5 cm de la punta (Spine_6). Antes: 10 cm («muy cerca de los ojitos») y 26 cm («demasiado
# cuello»). Las traseras a 22,5 cm de las delanteras (Spine_4), con la cola larga detrás. En 2 patas se para sobre las traseras y endereza
# Spine_5 + Spine_6: las delanteras quedan de bracitos (BrushbuddyPoseMath).
LEGS = {"Leg_FL": (-0.036, y_head + 0.175), "Leg_FR": (0.036, y_head + 0.175),
        "Leg_BL": (-0.036, y_head + 0.40), "Leg_BR": (0.036, y_head + 0.40)}
for name, (lx, ly) in LEGS.items():
    parts.append(rigid(cyl(0.013, 0.06, (lx, ly, 0.038), m=M["buddy"], v=8, r2=0.010), name))   # 23b: 6 cm (antes 4), la punta de arriba dentro del cuerpo
    for j in (-1, 0, 1):
        cl = sphere(0.0045, (lx + j * 0.0065, ly - 0.009 - (0.002 if j == 0 else 0), 0.0035), seg=6, rings=4, m=M["claw"], scale=(0.8, 1.9, 0.75))
        cl.rotation_euler = (0, 0, j * 0.35)
        parts.append(rigid(cl, name))

# casco de tinta: copias del cuerpo y de los blancos de los ojos (antes de unir), infladas y dadas vuelta
ink_parts = []
for src in [bodyb] + eye_whites:
    cpy = src.copy(); cpy.data = src.data.copy(); bpy.context.collection.objects.link(cpy)
    ink_parts.append(cpy)
ink = join(ink_parts, "WHA_Brushbuddy_Tinta")
bm = bmesh.new(); bm.from_mesh(ink.data); bm.normal_update()
for v in bm.verts:
    v.co += v.normal * INK
bmesh.ops.reverse_faces(bm, faces=bm.faces)
bm.to_mesh(ink.data); bm.free()
ink.data.materials.clear(); ink.data.materials.append(M["buddy_ink"])
for p in ink.data.polygons:
    p.material_index = 0
    p.use_smooth = True
set_origin(ink, (0, 0, 0))
ink.visible_shadow = False   # el casco no proyecta sombra (si no, en EEVEE deja todo el cuerpo a la sombra; en Unity: shadowCastingMode Off)

buddy = join(parts, "WHA_Brushbuddy")
smooth(buddy, 75)
set_origin(buddy, (0, 0, 0))

def paint_vertex_colors(o):
    """Color de vértice = color del material de cada cara (para StylizedLit, que pinta por vértice; alfa 1 = sin detalle)."""
    ca = o.data.color_attributes.new("Col", 'BYTE_COLOR', 'CORNER')
    for p in o.data.polygons:
        c = o.data.materials[p.material_index].diffuse_color
        for li in p.loop_indices:
            ca.data[li].color = (c[0], c[1], c[2], 1.0)
for o in (buddy, ink):
    paint_vertex_colors(o)

# --- esqueleto
arm_data = bpy.data.armatures.new("BrushbuddyRig")
rig = bpy.data.objects.new("Brushbuddy", arm_data)
bpy.context.collection.objects.link(rig)
bpy.ops.object.select_all(action='DESELECT')
rig.select_set(True); bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode='EDIT')
eb = arm_data.edit_bones
root = eb.new("Root"); root.head = (0, 0, 0); root.tail = (0, 0, 0.03)
prev = root
for i, n in enumerate(CHAIN):
    bn = eb.new(n)
    bn.head = (0, y_tail - i * seg_len, B_Z)
    bn.tail = (0, y_tail - (i + 1) * seg_len, B_Z)
    bn.parent = prev
    bn.use_connect = i > 0
    prev = bn
def nearest_spine(y):
    i = int(min(len(CHAIN) - 1, max(0, (y_tail - y) / seg_len)))
    return CHAIN[i]
for name, (lx, ly) in LEGS.items():
    bn = eb.new(name)
    bn.head = (lx, ly, 0.055); bn.tail = (lx, ly, 0.0)
    bn.parent = eb[nearest_spine(ly)]
bpy.ops.object.mode_set(mode='OBJECT')

for o in (buddy, ink):
    o.parent = rig
    md = o.modifiers.new("Armature", 'ARMATURE'); md.object = rig
RIGGED = (rig, [buddy, ink], "WHA_Brushbuddy")

# ================================================================ 5. RINCÓN DE COCO: VARITA DE TINTA + LIBRO
new_collection("Rincon")
M["ink"] = mat("WHA_InkOrb", (0.13, 0.08, 0.20), 0.08)   # sin «Glass» en el nombre: WhaProps lo tomaría por vidrio de linterna
M["wandsteel"] = mat("WHA_WandSteelMetal", (0.78, 0.79, 0.81), 0.35, 0.0)
M["wandwood"] = mat("WHA_WandWood", (0.84, 0.69, 0.47), 0.7)
M["leather"] = mat("WHA_Leather", (0.36, 0.13, 0.10), 0.7)
M["leather_dark"] = mat("WHA_LeatherDark", (0.22, 0.08, 0.07), 0.75)
M["paper"] = mat("WHA_OldPaper", (0.93, 0.87, 0.70), 0.9)
ROT_X = (0, math.pi / 2, 0)  # cilindros acostados a lo largo de +X (radius1 queda en -X)
w = []
w.append(sphere(0.025, (0, 0, 0), seg=20, rings=12, m=M["ink"]))                   # esfera de tinta
w.append(cyl(0.009, 0.012, (0.031, 0, 0), rot=ROT_X, m=M["gold"], v=12))            # virola dorada
w.append(cyl(0.0085, 0.2, (0.137, 0, 0), rot=ROT_X, m=M["wandwood"], v=10, r2=0.0045))  # palo que se afina
# W3 (2026-12-07): empuñadura de cuero con dos anillos dorados y punta de acero sin metalicidad.
w.append(cyl(0.0098, 0.05, (0.085, 0, 0), rot=ROT_X, m=M["leather_dark"], v=10, r2=0.0090))  # empuñadura
for x_ in (0.058, 0.112):
    w.append(cyl(0.0102, 0.004, (x_, 0, 0), rot=ROT_X, m=M["gold"], v=10))
w.append(cyl(0.005, 0.012, (0.243, 0, 0), rot=ROT_X, m=M["wandsteel"], v=10))           # casquillo
w.append(cyl(0.005, 0.026, (0.262, 0, 0), rot=ROT_X, m=M["wandsteel"], v=10, r2=0.0006))  # punta
wand = join(w, "WHA_InkWand")
smooth(wand, 35)
set_origin(wand, (0.09, 0, 0))  # pivot en el agarre
EXPORTS.append((wand, "WHA_InkWand"))

BW, BL, BT = 0.17, 0.24, 0.05   # ancho (X), largo (Y), grosor (Z)
b = []
for z in (0.003, BT - 0.003):                                                       # tapas
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, z))
    c = last(); c.scale = (BW, BL, 0.006); setmat(c, M["leather"]); bevel(c, 0.002, 1); b.append(c)
bpy.ops.mesh.primitive_cube_add(size=1, location=(-BW / 2 + 0.004, 0, BT / 2))      # lomo redondeado
c = last(); c.scale = (0.014, BL, BT); setmat(c, M["leather_dark"]); bevel(c, 0.006, 3); b.append(c)
bpy.ops.mesh.primitive_cube_add(size=1, location=(0.003, 0, BT / 2))                # bloque de páginas
c = last(); c.scale = (BW - 0.014, BL - 0.012, BT - 0.012); setmat(c, M["paper"]); b.append(c)
bpy.ops.mesh.primitive_cube_add(size=1, location=(0.005, 0, BT + 0.0015))           # placa dorada
c = last(); c.scale = (0.062, 0.062, 0.003); setmat(c, M["gold"]); bevel(c, 0.003, 1); b.append(c)
bpy.ops.mesh.primitive_cube_add(size=1, location=(0.005, 0, BT + 0.0035))           # marco interior
c = last(); c.scale = (0.048, 0.048, 0.0015); setmat(c, M["gold"]); b.append(c)
b.append(torus(0.017, 0.0022, (0.005, 0, BT + 0.0045), m=M["gold"], major=20, minor=4))  # círculo
for sx in (-1, 1):                                                                  # esquineros en rombo
    for sy in (-1, 1):
        bpy.ops.mesh.primitive_cube_add(size=1, location=(sx * (BW / 2 - 0.016) + 0.004, sy * (BL / 2 - 0.016), BT + 0.001))
        c = last(); c.scale = (0.014, 0.014, 0.003); c.rotation_euler = (0, 0, math.pi / 4); setmat(c, M["gold"]); b.append(c)
book = join(b, "WHA_SpellBook")
smooth(book, 30)
set_origin(book, (0, 0, 0))  # pivot abajo al centro
EXPORTS.append((book, "WHA_SpellBook"))

# ================================================================ 6. WINDOWWAY (portal con marco de piedra)
new_collection("Portal")
M["ringstone"] = mat("WHA_RingStone", (0.55, 0.52, 0.46), 0.8)
M["rune"] = mat("WHA_RuneCream", (0.93, 0.89, 0.75), 0.6, emit=(0.65, 0.85, 1.0), strength=0.0)
M["view"] = mat("WHA_PortalView", (0.45, 0.68, 0.90), 0.5, emit=(0.45, 0.68, 0.90), strength=0.15)
M["panelwood"] = mat("WHA_PanelWood", (0.60, 0.40, 0.24), 0.8)
PW, PH, PT = 2.5, 2.5, 0.08
RC = Vector((-0.1, 0.0, 1.35))   # centro del anillo
RR, RT = 0.96, 0.075             # radio y grosor del anillo
q = []
bpy.ops.mesh.primitive_cube_add(size=1, location=(0, PT / 2, PH / 2))
panel = last(); panel.scale = (PW, PT, PH); setmat(panel, M["panelwood"])
hole = cyl(RR - 0.02, 1.0, tuple(RC), rot=(math.pi / 2, 0, 0), v=40)
bm_ = panel.modifiers.new("Hueco", 'BOOLEAN'); bm_.operation = 'DIFFERENCE'; bm_.object = hole
bake(panel); bpy.data.objects.remove(hole)
bevel(panel, 0.012, 1); q.append(panel)
q.append(torus(RR, RT, tuple(RC), rot=(math.pi / 2, 0, 0), m=M["ringstone"], major=48, minor=8))
N_CH, ARM = 40, 0.05
for i in range(N_CH):                                                               # banda trenzada en chevrones
    a = 2 * math.pi * i / N_CH
    th_t = -(a + math.pi / 2)
    tdir = Vector((-math.sin(a), 0, math.cos(a)))
    apex = RC + Vector((RR * math.cos(a), -RT + 0.004, RR * math.sin(a))) + tdir * 0.02
    for s_ in (-1, 1):
        th = th_t + s_ * 0.65
        d = Vector((math.cos(th), 0, -math.sin(th)))
        bpy.ops.mesh.primitive_cube_add(size=1, location=tuple(apex - d * ARM / 2))
        c = last(); c.scale = (ARM, 0.012, 0.012); c.rotation_euler = (0, th, 0); setmat(c, M["rune"]); q.append(c)
for k, z in enumerate((0.25, 0.45, 0.65)):                                          # perillas de bronce
    q.append(cyl(0.065, 0.05, (1.0, -0.025, z), rot=(math.pi / 2, 0, 0), m=M["gold"], v=16))
    bpy.ops.mesh.primitive_cube_add(size=1, location=(1.0, -0.055, z))
    c = last(); c.scale = (0.1, 0.02, 0.022); c.rotation_euler = (0, -0.4 * k, 0); setmat(c, M["gold"]); q.append(c)
portal = join(q, "WHA_Windowway")
smooth(portal, 30)
set_origin(portal, (0, 0, 0))   # pivot al pie del panel, cara delantera mirando a -Y
EXPORTS.append((portal, "WHA_Windowway"))
bpy.ops.mesh.primitive_circle_add(vertices=40, radius=RR - 0.02, fill_type='NGON', location=tuple(RC), rotation=(math.pi / 2, 0, 0))
view = last(); view.name = view.data.name = "WHA_WindowwayView"; setmat(view, M["view"])
set_origin(view, tuple(RC))     # pivot en el centro del círculo (ahí va la RenderTexture)
EXPORTS.append((view, "WHA_WindowwayView"))
VIEW_AT = RC.copy()

# ================================================================ 7. ESPEJO DE PIE
new_collection("Espejo")
# W4 (2026-12-07): luna sin metalicidad (con metallic 1 se ve negra/gris sin sondas) y con brillos pintados; luna y fondo son
# discos con grosor (cerrados) para que el casco del contorno no tape el dorso.
M["mirror"] = mat("WHA_MirrorPane", (0.70, 0.80, 0.88), 0.2, 0.0)
M["mirror_hi"] = mat("WHA_MirrorPaneShine", (0.93, 0.97, 1.0), 0.2, 0.0)
EA, EB, EW, ET = 0.30, 0.62, 0.045, 0.045   # semiejes del vidrio, ancho y grosor del marco
AXLE = 1.12
def ellipse_ring(name, a, b, wdt, t, n, m):
    vs, fs = [], []
    for i in range(n):
        u = 2 * math.pi * i / n
        cu, su = math.cos(u), math.sin(u)
        for (ra, rb) in ((a, b), (a + wdt, b + wdt)):
            for y in (-t / 2, t / 2):
                vs.append((ra * cu, y, AXLE + rb * su))
    for i in range(n):
        j = (i + 1) % n
        A, B = 4 * i, 4 * j   # 0 in-front 1 in-back 2 out-front 3 out-back
        fs += [(A + 0, A + 2, B + 2, B + 0), (A + 3, A + 1, B + 1, B + 3), (A + 2, A + 3, B + 3, B + 2), (A + 1, A + 0, B + 0, B + 1)]
    return mesh_from(name, vs, fs, m)
e = [ellipse_ring("MarcoOval", EA, EB, EW, ET, 48, M["panelwood"])]
for y, d_, m_ in ((-0.006, 0.004, M["mirror"]), (0.012, 0.008, M["panelwood"])):
    c = cyl(1.0, d_, (0, y, AXLE), rot=(math.pi / 2, 0, 0), v=48, m=m_); c.scale = (EA + 0.002, EB + 0.002, 1); e.append(c)
for dx, dz, wd, ln in ((-0.10, 0.20, 0.045, 0.34), (-0.049, 0.232, 0.016, 0.22)):   # brillos: dos franjas paralelas en diagonal
    bpy.ops.mesh.primitive_cube_add(size=1, location=(dx, -0.0085, AXLE + dz))
    c = last(); c.scale = (wd, 0.001, ln); c.rotation_euler = (0, math.radians(-32), 0); setmat(c, M["mirror_hi"]); e.append(c)
top = AXLE + EB + EW
e.append(cyl(0.05, 0.03, (0, 0, top + 0.035), rot=(math.pi / 2, 0, 0), m=M["panelwood"], v=20))   # medallón
e.append(torus(0.042, 0.004, (0, -0.017, top + 0.035), rot=(math.pi / 2, 0, 0), m=M["gold"], major=24, minor=4))
star = []
for i in range(10):
    r_ = 0.034 if i % 2 == 0 else 0.014
    u = math.pi / 2 + i * math.pi / 5
    star.append((r_ * math.cos(u), -0.016, top + 0.035 + r_ * math.sin(u)))
st = mesh_from("Estrella", star + [(0, -0.016, top + 0.035)], [(10, (i + 1) % 10, i) for i in range(10)], M["gold"])
sd = st.modifiers.new("Grosor", 'SOLIDIFY'); sd.thickness = 0.004; e.append(st)
mirror = join(e, "WHA_MirrorFrame")
smooth(mirror, 35)
set_origin(mirror, (0, 0, AXLE))   # pivot en el eje: se inclina rotando en X
EXPORTS.append((mirror, "WHA_MirrorFrame"))

f = []
bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, 0.02))
c = last(); c.scale = (0.78, 0.26, 0.04); setmat(c, M["wood"]); bevel(c, 0.008, 1); f.append(c)
PX = EA + EW + 0.045
for sx in (-1, 1):
    bpy.ops.mesh.primitive_cube_add(size=1, location=(sx * PX, 0, (0.04 + AXLE + 0.05) / 2))
    c = last(); c.scale = (0.035, 0.035, AXLE + 0.05 - 0.04); setmat(c, M["wood"]); bevel(c, 0.005, 1); f.append(c)
    f.append(cyl(0.02, 0.04, (sx * (PX - 0.02), 0, AXLE), rot=ROT_X, m=M["gold"], v=12))   # perno dorado
    f.append(sphere(0.022, (sx * PX, 0, AXLE + 0.07), seg=12, rings=8, m=M["wood"]))       # remate
    f.append(cyl(0.028, 0.022, (sx * PX, 0, 0.051), m=M["gold"], v=12))                     # virola del pie (W4)
    f.append(cyl(0.024, 0.016, (sx * PX, 0, AXLE + 0.042), m=M["gold"], v=12))              # virola bajo el remate
stand = join(f, "WHA_MirrorStand")
smooth(stand, 30)
set_origin(stand, (0, 0, 0))
EXPORTS.append((stand, "WHA_MirrorStand"))

def recalc(o):
    bpy.ops.object.select_all(action='DESELECT')
    o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT')
for o in (wand, book, portal, mirror, stand):
    recalc(o)

# ---------------------------------------------------------------- W1-W5: color de vértice + contorno
# Los modelos WHA que entran al juego como herramienta o prop llevan el color también en el color de vértice «Col» (para
# StylizedLit) y un hijo «<nombre>_Tinta»: casco invertido del contorno, como el Brushbuddy. La linterna y las baldosas, que
# ya están en el mapa (WhaProps), quedan como estaban.
M["tinta"] = mat("WHA_Tinta", (0.118, 0.141, 0.2), 1.0)   # = _OutlineColor de StylizedLit
M["tinta"].use_backface_culling = True

def ink_shell(src, t):
    o = src.copy(); o.data = src.data.copy(); bpy.context.collection.objects.link(o)
    o.name = o.data.name = src.name + "_Tinta"
    bm = bmesh.new(); bm.from_mesh(o.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bm.normal_update()
    for v in bm.verts:
        v.co += v.normal * t
    bmesh.ops.reverse_faces(bm, faces=bm.faces)
    bm.to_mesh(o.data); bm.free()
    o.data.materials.clear(); o.data.materials.append(M["tinta"])
    for p in o.data.polygons:
        p.material_index = 0
        p.use_smooth = True
    o.visible_shadow = False
    o.parent = src
    return o

W_TINTA = {pen: 0.001, book: 0.0012, wand: 0.0008, mirror: 0.002, stand: 0.002, support: 0.004}   # objeto -> grosor del casco (m)
for o, t in W_TINTA.items():
    paint_vertex_colors(o)
    paint_vertex_colors(ink_shell(o, t))

def pose_buddy(lift=0.0, wave=0.0):
    """Pose de revisión: levanta la parte delantera y ondula el cuerpo."""
    for i, n in enumerate(CHAIN):
        pb = rig.pose.bones[n]
        pb.rotation_mode = 'XYZ'
        up = lift * math.radians((0, 0, 0, 0, 6, 22, 30, 18)[i])   # reparto de BrushbuddyRig.LiftProfile (76°); en Blender, positivo = arriba
        pb.rotation_euler = (up, 0, wave * math.sin(i * 1.1) * 0.25)

# ---------------------------------------------------------------- guardar + exportar
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT_BLEND, "wha_props.blend"))
for o, fname in EXPORTS:
    if ONLY and fname not in ONLY:
        continue
    bpy.ops.object.select_all(action='DESELECT')
    o.select_set(True)
    for c in o.children:   # casco de tinta (W1-W5)
        c.select_set(True)
    bpy.context.view_layer.objects.active = o
    loc = o.location.copy(); o.location = (0, 0, 0)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT_FBX, fname + ".fbx"), use_selection=True,
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                             mesh_smooth_type='FACE', use_mesh_modifiers=True, bake_space_transform=True)
    o.location = loc

rig_, mesh_, fname_ = RIGGED
bpy.ops.object.select_all(action='DESELECT')
rig_.select_set(True)
for m_ in mesh_:
    m_.select_set(True)
bpy.context.view_layer.objects.active = rig_
OUT_RES = os.path.join(ROOT, "Assets", "_Project", "Resources", "WHA"); os.makedirs(OUT_RES, exist_ok=True)
if not ONLY or fname_ in ONLY:
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT_RES, fname_ + ".fbx"), use_selection=True,
                             object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL',
                             axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', add_leaf_bones=False,
                             primary_bone_axis='Y', secondary_bone_axis='X', bake_anim=False, use_armature_deform_only=True)
stats = {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in [o for o, _ in EXPORTS] + mesh_}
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

    # brushbuddy: tendido, de perfil y con la cabeza levantada
    pose_buddy(0, 0)
    shot("brushbuddy_3cuartos", [buddy, ink], (0, 0, 0.07), 2.1, elev=25, azim=215)
    shot("brushbuddy_perfil", [buddy, ink], (0, 0, 0.07), 1.9, elev=5, azim=90)
    shot("brushbuddy_cara", [buddy, ink], (0, -0.42, 0.09), 0.55, elev=12, azim=-20)
    pose_buddy(1.0, 1.0)
    bpy.context.view_layer.update()
    shot("brushbuddy_cabeza_arriba", [buddy, ink], (0, -0.2, 0.2), 2.0, elev=10, azim=-60)
    pose_buddy(0.6, 1.6)
    bpy.context.view_layer.update()
    shot("brushbuddy_curva", [buddy, ink], (0, -0.05, 0.12), 2.0, elev=35, azim=-25)
    pose_buddy(0, 0)
    bpy.context.view_layer.update()
    # rincón de Coco: libro y varita
    book.location = (0, 0, 0); wand.location = (0.03, -0.19, 0.025); wand.rotation_euler = (0, 0, math.radians(25))
    shot("rincon_varita_libro", [book, wand], (0.06, -0.06, 0.03), 0.66, elev=38, azim=20)
    shot("varita", [wand], (0.03, -0.19, 0.025), 0.33, elev=20, azim=10)
    # Windowway
    portal.location = (0, 0, 0); view.location = VIEW_AT
    shot("windowway", [portal, view], (0, 0, 1.25), 5.2, elev=6, azim=22)
    shot("windowway_detalle", [portal], (0.55, 0, 0.75), 1.5, elev=10, azim=30, extra=[view])
    # espejo de pie, un poco inclinado
    stand.location = (0, 0, 0); mirror.location = (0, 0, AXLE); mirror.rotation_euler = (math.radians(-5), 0, 0)
    shot("espejo", [mirror, stand], (0, 0, 0.95), 3.7, elev=10, azim=28, extra=())
print("LISTO")
