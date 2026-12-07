# Prototipo de torre y entorno (Docs/MODELOS_PRIORIDADES.md, items 1, 2, 3, 10 y 12) y modulos FBX.
# La PC2 no regenera el mapa: aca se reproduce a escala real lo que arman TowerBuilder y ValleyShape (antes) y la propuesta
# (despues), con el look «taller» (bandas cel, sombra violeta, niebla lineal 60-240 m como MapBuilder.ApplyLighting).
# Lo que hay que cambiar en C# esta en Docs/Arte/spec_torre_entorno.md.
#
# Uso (sin abrir la interfaz):
#   blender.exe -b -P Tools/Blender/WHA/torre_entorno.py -- <raiz_del_repo> [--item montanas|escalera|interior|exterior|rocas|todo]
#                                                         [--sin-render] [--sin-fbx] [--rapido]
# Salidas:
#   Docs/Referencias/WHA/render/entorno/<item>_<vista>_{antes,despues}.png  y  <item>_<vista>_comparar.png
#   Assets/_Project/Art/Models/WHA/Entorno/*.fbx                            modulos (color por material, como WhaProps)
#   Tools/Blender/WHA/torre_entorno.blend                                   fuente editable (ultimo item corrido)
#
# Ejes: Unity (x, y, z) -> Blender (x, z, y). Es una reflexion, asi que las vistas salen igual que en Unity (no espejadas).
# Los helpers de geometria son copia de Tools/Blender/wha_props.py (no se importa: cada script es autonomo).
import bpy, bmesh, math, os, random, sys
import numpy as np
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ROOT = argv[0] if argv and not argv[0].startswith("--") else os.getcwd()
ITEM = argv[argv.index("--item") + 1] if "--item" in argv else "montanas"
DO_RENDER = "--sin-render" not in argv
DO_FBX = "--sin-fbx" not in argv
FAST = "--rapido" in argv
CULL = "--culling" in argv      # caras de un solo lado, como LowPolyMesh en Unity (para revisar huecos)
OUT_BLEND = os.path.join(ROOT, "Tools", "Blender", "WHA")
OUT_FBX = os.path.join(ROOT, "Assets", "_Project", "Art", "Models", "WHA", "Entorno")
OUT_PNG = os.path.join(ROOT, "Docs", "Referencias", "WHA", "render", "entorno")
TEX = os.path.join(ROOT, "Assets", "_Project", "Art", "Textures")
for d in (OUT_BLEND, OUT_FBX, OUT_PNG):
    os.makedirs(d, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
random.seed(7)


def U(x, y, z):
    """Punto de Unity -> Blender."""
    return Vector((x, z, y))


# ================================================================ helpers (copia de wha_props.py)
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


def bevel(o, w, seg=2):
    md = o.modifiers.new("Bevel", 'BEVEL')
    md.width = w
    md.segments = seg
    md.limit_method = 'ANGLE'
    return o


def mesh_from(name, verts, faces, m=None, coll=None):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], faces)
    me.update()
    o = bpy.data.objects.new(name, me)
    (coll or bpy.context.collection).objects.link(o)
    return setmat(o, m) if m else o


def new_collection(name):
    c = bpy.data.collections.new(name)
    scene.collection.children.link(c)
    lc = bpy.context.view_layer.layer_collection.children[name]
    bpy.context.view_layer.active_layer_collection = lc
    return c


def hexc(h, a=1.0):
    c = [int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4)]
    return tuple(x ** 2.2 for x in c) + (a,)          # sRGB -> lineal


def lin(rgb):
    """Color de Unity (espacio gamma, como esta en el C#) -> lineal para Blender."""
    return tuple(max(0.0, c) ** 2.2 for c in rgb[:3]) + (1.0,)


# ================================================================ geometria simple (MeshBuilder ~ LowPolyMesh)
class MB:
    """Acumula caras con un indice de material (como LowPolyMesh con un color por cara)."""

    def __init__(self):
        self.v, self.f, self.mi = [], [], []
        # Orientacion explicita (caras de un solo lado, como en Unity): None = la decide build() con recalc;
        # 'up' / 'down' / ('rad', signo, cx, cy) / ('tan', signo, cx, cy) / ('from', punto) = hacia donde mira la cara.
        self.hint = None
        self.recalc = True

    def facing(self, pts):
        h = self.hint
        if h is None: return pts
        c = sum((Vector(p) for p in pts), Vector()) / len(pts)
        if h == 'up': out = Vector((0, 0, 1))
        elif h == 'down': out = Vector((0, 0, -1))
        elif h[0] == 'from': out = c - Vector(h[1])
        else:
            d = Vector((c.x - h[2], c.y - h[3], 0)).normalized()
            out = d * h[1] if h[0] == 'rad' else Vector((-d.y, d.x, 0)) * h[1]
        nrm = Vector()
        for i in range(len(pts)):
            a, b = Vector(pts[i]), Vector(pts[(i + 1) % len(pts)])
            nrm += Vector(((a.y - b.y) * (a.z + b.z), (a.z - b.z) * (a.x + b.x), (a.x - b.x) * (a.y + b.y)))
        return list(reversed(pts)) if nrm.dot(out) < 0 else pts

    def poly(self, pts, mi):
        pts = self.facing(pts)
        base = len(self.v)
        self.v.extend(pts)
        self.f.append(list(range(base, base + len(pts))))
        self.mi.append(mi)

    def tri(self, a, b, c, mi):
        self.poly([a, b, c], mi)

    def quad(self, a, b, c, d, mi):
        self.poly([a, b, c, d], mi)

    def box(self, center, size, mi, rot_z=0.0, rot=None):
        """Caja en coordenadas de Blender; rot = matriz 3x3 opcional."""
        hx, hy, hz = size[0] / 2, size[1] / 2, size[2] / 2
        c, s = math.cos(rot_z), math.sin(rot_z)
        P = []
        for k in range(8):
            x = hx if k & 1 else -hx
            y = hy if k & 2 else -hy
            z = hz if k & 4 else -hz
            p = Vector((x * c - y * s, x * s + y * c, z))
            if rot is not None:
                p = rot @ Vector((x, y, z))
            P.append(Vector(center) + p)
        old = self.hint
        if old is not None: self.hint = ('from', Vector(center))
        for q in ((0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4), (2, 6, 7, 3), (0, 4, 6, 2), (1, 3, 7, 5)):
            self.poly([P[i] for i in q], mi)
        self.hint = old

    def frustum(self, center, r0, r1, z0, z1, sides, mi, cap0=False, cap1=True, phase=0.0):
        cx, cy = center[0], center[1]
        ring = lambda r, z: [Vector((cx + math.cos(phase + 2 * math.pi * i / sides) * r, cy + math.sin(phase + 2 * math.pi * i / sides) * r, z)) for i in range(sides)]
        a, b = ring(r0, z0), ring(r1, z1)
        old = self.hint
        if old is not None: self.hint = ('rad', 1, cx, cy)
        for i in range(sides):
            j = (i + 1) % sides
            if r1 <= 1e-4:
                self.tri(a[i], a[j], b[i], mi)
            else:
                self.quad(a[i], a[j], b[j], b[i], mi)
        if old is not None: self.hint = 'down'
        if cap0 and r0 > 1e-4:
            self.poly(list(reversed(a)), mi)
        if old is not None: self.hint = 'up'
        if cap1 and r1 > 1e-4:
            self.poly(b, mi)
        self.hint = old

    def build(self, name, mats, coll=None, smooth_angle=None):
        o = mesh_from(name, self.v, self.f, None, coll)
        for m in mats:
            o.data.materials.append(m)
        o.data.polygons.foreach_set("material_index", self.mi)
        me = o.data
        bm = bmesh.new(); bm.from_mesh(me)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
        if self.recalc: bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(me); bm.free()
        if smooth_angle:
            smooth(o, smooth_angle)
        return o


def tris_of(o):
    return sum(len(p.vertices) - 2 for p in o.data.polygons)


# ================================================================ ruido (equivalente a Mathf.PerlinNoise / ValleyShape.Fbm)
# No es el Perlin exacto de Unity (es privado), pero tiene el mismo rango (0..1, media 0,5) y la misma escala: las
# formas son las mismas en carácter; las posiciones exactas de cada pico cambian. Las constantes son las de ValleyShape.
_rng = np.random.RandomState(1337)
_PERM = np.concatenate([_rng.permutation(256)] * 2)
_GX = np.array([1, -1, 1, -1, 1.41, -1.41, 0, 0], dtype=np.float64)
_GZ = np.array([1, 1, -1, -1, 0, 0, 1.41, -1.41], dtype=np.float64)


def _fade(t):
    return t * t * t * (t * (t * 6 - 15) + 10)


def perlin(x, z):
    x = np.asarray(x, dtype=np.float64); z = np.asarray(z, dtype=np.float64)
    xi = np.floor(x).astype(int) & 255; zi = np.floor(z).astype(int) & 255
    xf = x - np.floor(x); zf = z - np.floor(z)
    u, v = _fade(xf), _fade(zf)

    def grad(h, dx, dz):
        h = h & 7
        return _GX[h] * dx + _GZ[h] * dz

    aa = _PERM[_PERM[xi] + zi]; ab = _PERM[_PERM[xi] + zi + 1]
    ba = _PERM[_PERM[xi + 1] + zi]; bb = _PERM[_PERM[xi + 1] + zi + 1]
    x1 = grad(aa, xf, zf) * (1 - u) + grad(ba, xf - 1, zf) * u
    x2 = grad(ab, xf, zf - 1) * (1 - u) + grad(bb, xf - 1, zf - 1) * u
    n = x1 * (1 - v) + x2 * v
    return np.clip(0.5 + n * 0.5, 0.0, 1.0)


def fbm(x, z, octaves):
    s, amp, freq, norm = 0.0, 0.5, 1.0, 0.0
    for i in range(octaves):
        s = s + perlin(np.asarray(x) * freq + 37.1 * i, np.asarray(z) * freq - 13.7 * i) * amp
        norm += amp; amp *= 0.5; freq *= 2.0
    return s / norm


def sm(e0, e1, x):
    t = np.clip((np.asarray(x, dtype=np.float64) - e0) / (e1 - e0), 0.0, 1.0)
    return t * t * (3 - 2 * t)


# ================================================================ valle (copia de ValleyShape)
PLAYABLE, MOUNTAIN_END, HALF = 68.0, 96.0, 104.0
TOWER_C = (0.0, 16.0); HILL_R, HILL_H, HILL_PLATEAU = 20.0, 4.0, 9.0
LAKE_C, LAKE_R, LAKE_DEPTH, WATER = (-34.0, -16.0), (16.0, 11.0), 3.2, -1.3
FALL_TOP, FALL_BASE, RIVER_END, RIVER_HW = (-79.0, -37.5), (-57.0, -27.0), (-46.0, -21.5), 2.2
FIELD_C, FIELD_R = (28.0, -6.0), 11.0
SPAWN = (0.0, -6.0)
ARCHIVE_C, ARCHIVE_FLAT = (0.0, -46.0), 18.0
FIRE_C, WIND_C, ELEM_R = (-18.0, -50.0), (26.0, -34.0), 8.0
TRAIN_C, TRAIN_R = (-6.0, -25.0), 8.0
PATHS = [
    [(0, 5), SPAWN, (0, -13), (4, -19), (5.5, -26), (4, -32), (1, -37)],
    [SPAWN, (-12, -10), (-21, -14)],
    [(-9, -46), (-14, -43), (-19, -41), (-21.5, -38.5)],
    [(-12, -55.5), (-5, -58), (5, -58), (12.5, -56.5)],
    [(9, -46), (10.8, -48.1)],
    [(8.2, -42.2), (18.7, -37.4)],
    [(17.4, -40.9), (18.7, -37.4)],
    [(1, 26), (1, 35), (1, 41.5), (-1.8, 42.8)],
    [(1, 41.5), (4.5, 44)],
    [SPAWN, (8, -7), (14.2, -7.7)],
    [(33.1, -24.6), (37.5, -26.5), (39.4, -31.9)],
    [(37.5, -26.5), (38, -19), (41.7, -14.8)],
    [(53, -0.5), (54.8, 8), (53.5, 20), (46, 32), (41.5, 37.5)],
    [(29.5, 41.5), (29.5, 47), (22, 47.5), (16.5, 47)],
    [(-14.8, 43), (-18, 44), (-23, 46), (-25.5, 44), (-27, 41.3)],
    [(-21.5, 30.5), (-14, 28), (-6, 28.5), (1, 30)],
]
PATH_W = 2.2


def seg_dist(x, z, a, b):
    ax, az = a; bx, bz = b
    abx, abz = bx - ax, bz - az
    t = np.clip(((x - ax) * abx + (z - az) * abz) / max(abx * abx + abz * abz, 1e-6), 0, 1)
    return np.hypot(x - (ax + abx * t), z - (az + abz * t))


def lake_factor(x, z):
    dx, dz = x - LAKE_C[0], z - LAKE_C[1]
    return np.sqrt(dx * dx / LAKE_R[0] ** 2 + dz * dz / LAKE_R[1] ** 2)


def river_dist(x, z):
    return np.minimum(seg_dist(x, z, FALL_BASE, RIVER_END), seg_dist(x, z, FALL_TOP, FALL_BASE))


def path_dist(x, z):
    best = np.full(np.shape(x), 1e9)
    for p in PATHS:
        for i in range(len(p) - 1):
            best = np.minimum(best, seg_dist(x, z, p[i], p[i + 1]))
    return best


def flat(h, c, radius, x, z, level=0.0):
    k = 1 - sm(radius * 0.7, radius, np.hypot(x - c[0], z - c[1]))
    return h + (level - h) * k


def valley_floor(x, z):
    """ValleyShape.Height sin el anillo de montañas."""
    h = (fbm(x * 0.035, z * 0.035, 3) - 0.5) * 1.8
    hill = 1 - sm(HILL_PLATEAU, HILL_R, np.hypot(x - TOWER_C[0], z - TOWER_C[1]))
    h = h + (HILL_H - h) * hill
    for c, r in ((FIELD_C, FIELD_R), (TRAIN_C, TRAIN_R), (FIRE_C, ELEM_R), (WIND_C, ELEM_R), (ARCHIVE_C, ARCHIVE_FLAT)):
        h = flat(h, c, r, x, z)
    h = h - LAKE_DEPTH * sm(1.15, 0.45, lake_factor(x, z))
    river = 1 - sm(RIVER_HW, RIVER_HW + 2.5, seg_dist(x, z, FALL_BASE, RIVER_END))
    h = h + (WATER - 1.2 - h) * river
    return h


def mountain_before(x, z):
    r = np.hypot(x, z)
    m = sm(PLAYABLE - 4, MOUNTAIN_END, r)
    ridge = 34 + fbm(x * 0.02 + 11, z * 0.02 - 7, 4) * 26
    return m * m * ridge


# ---- propuesta (#1): mismas constantes de arriba + aristas, canaletas y picos. Se copia tal cual a ValleyShape (spec §1.1).
SPUR_RADIUS, SPUR_HEIGHT = 4.5, 26.0                  # aristas radiales (~28 en la vuelta) que bajan de la cresta
GULLY_RADIUS, GULLY_DEPTH = 9.0, 9.0                  # ~57 canaletas en la vuelta, hasta 9 m de hondo
PEAK_FREQ, PEAK_HEIGHT, PEAK_FROM = 0.028, 38.0, 80.0  # picos sobre la cresta (onda ~36 m)
MAIN_FROM = PLAYABLE + 8                               # la ladera de roca empieza a 76 m
CAVITY_GAIN, CAVITY_BLUR = 0.30, 2                                      # concavidad (m) -> tono: 4 m de canaleta = negro de cavidad
FOOT_R, FOOT_W, FOOT_H = 75.0, 4.5, 11.0                # lomas del pie: centro, ancho y alto medio
SNOW_LINE, FOOT_TOP = 40.0, 34.0                    # nieve desde ~44 m (+-10); pradera alpina hasta 34 m


def mountain_after(x, z):
    r = np.hypot(x, z)
    m = sm(PLAYABLE - 4, MOUNTAIN_END, r)
    before = mountain_before(x, z)
    # La roca arranca mas afuera (MAIN_FROM en vez de PlayableRadius - 4): deja lugar a las lomas del pie y a un collado.
    m2 = sm(MAIN_FROM, MOUNTAIN_END + 2, r)
    main = m2 * m2 * (34 + fbm(x * 0.02 + 11, z * 0.02 - 7, 4) * 26)
    th = np.arctan2(z, x)
    c, s_ = np.cos(th), np.sin(th)
    # Aristas grandes (contrafuertes) que bajan de la cresta.
    spur = 1 - np.abs(2 * fbm(c * SPUR_RADIUS + r * 0.012 + 9, s_ * SPUR_RADIUS - r * 0.012, 2) - 1)
    mtn = main + (spur ** 2.5 - 0.28) * SPUR_HEIGHT * m2
    # Canaletas: ruido estirado a lo largo de la pendiente (fino alrededor, largo hacia abajo) -> surcos verticales.
    gully = 1 - np.abs(2 * fbm(c * GULLY_RADIUS + r * 0.03, s_ * GULLY_RADIUS - r * 0.03 + 4, 3) - 1)
    mtn = mtn + (gully ** 2 - 0.4) * GULLY_DEPTH * m * sm(PLAYABLE + 2, PLAYABLE + 14, r)         * sm(RIVER_HW + 4, RIVER_HW + 12, river_dist(x, z))
    # Lomas del pie (primer plano, con bosque): un cordon bajo y redondeado delante de la roca, cortado por el arroyo.
    foot = np.exp(-((r - FOOT_R) / FOOT_W) ** 2) * FOOT_H * (0.55 + 0.9 * fbm(x * 0.05 - 20, z * 0.05 + 6, 2))
    mtn = mtn + foot * sm(RIVER_HW + 3, RIVER_HW + 10, river_dist(x, z))
    crest = 1 - np.abs(2 * fbm(x * PEAK_FREQ + 3, z * PEAK_FREQ - 5, 2) - 1)      # «ridged»: 1 en la arista
    mtn = mtn + crest ** 2.5 * PEAK_HEIGHT * sm(PEAK_FROM, MOUNTAIN_END + 4, r)
    # Piso cerca del borde: los tests del valle (cierre > 25 m a 94 m, cascada > 15 m) siguen valiendo.
    return np.maximum(mtn, before * 0.85 * sm(84, 90, r))


def height(x, z, after):
    return valley_floor(x, z) + (mountain_after(x, z) if after else mountain_before(x, z))


def ground_weights(x, z, h, slope):
    """ValleyShape.GroundWeights: (arena, tierra, roca, tono)."""
    tone = fbm(x * 0.08, z * 0.08, 2)
    grass, sand, dirt = np.ones_like(x), np.zeros_like(x), np.zeros_like(x)

    def over(layer, t, o1, o2):
        return (1 - t) + layer * t, o1 * t, o2 * t
    lk = lake_factor(x, z)
    t = np.where(lk < 1.25, sm(1.0, 1.25, lk), 1.0); sand, grass, dirt = over(sand, t, grass, dirt)
    bank = seg_dist(x, z, FALL_BASE, RIVER_END)
    t = np.where(bank < RIVER_HW + 3, sm(RIVER_HW, RIVER_HW + 3, bank), 1.0); sand, grass, dirt = over(sand, t, grass, dirt)
    pd = path_dist(x, z)
    t = np.where(pd < PATH_W, sm(PATH_W * 0.5, PATH_W, pd), 1.0); dirt, grass, sand = over(dirt, t, grass, sand)
    rock = np.maximum(sm(0.45, 0.7, slope), sm(12, 22, h))
    keep = 1 - rock
    return np.stack([sand * keep, dirt * keep, rock, tone], -1)


def can_plant_tree(x, z):
    p = math.hypot(x, z)
    if p > MOUNTAIN_END - 18: return False
    if math.hypot(x - TOWER_C[0], z - TOWER_C[1]) < HILL_R - 2: return False
    if lake_factor(x, z) < 1.3: return False
    if river_dist(x, z) < RIVER_HW + 4: return False
    if math.hypot(x - FIELD_C[0], z - FIELD_C[1]) < FIELD_R + 2: return False
    if math.hypot(x - SPAWN[0], z - SPAWN[1]) < 8: return False
    return float(path_dist(np.array(x), np.array(z))) > PATH_W + 2


# ================================================================ materiales «taller» con niebla
FOG_COLOR = (0.66, 0.86, 0.94)          # MapBuilder.SkyHorizon
FOG_START, FOG_END = 60.0, 240.0
SHADOW_TINT = hexc("A89ECB")
IMAGES = {}


def img(rel, color=True):
    if rel not in IMAGES:
        im = bpy.data.images.load(os.path.join(TEX, rel))
        im.colorspace_settings.name = "sRGB" if color else "Non-Color"
        IMAGES[rel] = im
    return IMAGES[rel]


def sock(sockets, name, kind=None):
    for s in sockets:
        if s.name == name and (kind is None or s.type == kind):
            return s
    raise KeyError(name)


def mixc(nt, blend, a, b, fac=1.0):
    m = nt.nodes.new("ShaderNodeMix"); m.data_type = 'RGBA'; m.blend_type = blend
    if isinstance(fac, (int, float)): m.inputs[0].default_value = fac
    else: nt.links.new(fac, m.inputs[0])
    for nm, val in (("A", a), ("B", b)):
        s = sock(m.inputs, nm, 'RGBA')
        if isinstance(val, tuple): s.default_value = val if len(val) == 4 else (*val, 1)
        else: nt.links.new(val, s)
    return sock(m.outputs, "Result", 'RGBA')


def math_node(nt, op, a, b=None, clamp=False):
    n = nt.nodes.new("ShaderNodeMath"); n.operation = op; n.use_clamp = clamp
    for i, v in enumerate((a, b)):
        if v is None: continue
        if isinstance(v, (int, float)): n.inputs[i].default_value = v
        else: nt.links.new(v, n.inputs[i])
    return n.outputs[0]


def world_pos(nt):
    """Posicion de mundo en ejes de Unity: (x, y, z) = Blender (x, z, y)."""
    geo = nt.nodes.new("ShaderNodeNewGeometry")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ"); nt.links.new(geo.outputs["Position"], sep.inputs[0])
    return sep.outputs[0], sep.outputs[2], sep.outputs[1], geo


def finish(m, nt, albedo, emit=0.0, bands=True, soft=False):
    """albedo -> difuso -> 2 bandas (sombra violeta) -> niebla lineal -> emision."""
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    if bands:
        diff = nt.nodes.new("ShaderNodeBsdfDiffuse")
        s2r = nt.nodes.new("ShaderNodeShaderToRGB"); nt.links.new(diff.outputs[0], s2r.inputs[0])
        bw = nt.nodes.new("ShaderNodeRGBToBW"); nt.links.new(s2r.outputs[0], bw.inputs[0])
        # Tres niveles como StylizedLit con _Bands = 2 (sombra, medio tono, luz), borde suave chico (_Softness 0,06).
        ramp = nt.nodes.new("ShaderNodeValToRGB"); ramp.color_ramp.interpolation = 'LINEAR'
        e = ramp.color_ramp.elements
        e[0].position = 0.18; e[0].color = (0, 0, 0, 1)
        e[1].position = 0.60; e[1].color = (1, 1, 1, 1)
        if soft:      # suelo: transiciones anchas (pintado), sin escalon duro entre sombra, medio tono y luz
            e[0].position = 0.10; e[1].position = 0.75
            el = e.new(0.40); el.color = (0.55, 0.55, 0.55, 1)
        else:
            for pos, v in ((0.24, 0.55), (0.54, 0.55)):
                el = e.new(pos); el.color = (v, v, v, 1)
        nt.links.new(bw.outputs[0], ramp.inputs[0])
        shadow = mixc(nt, 'MULTIPLY', albedo, SHADOW_TINT, 1.0)
        litc = mixc(nt, 'MULTIPLY', albedo, (1.12, 1.0, 0.82, 1), 1.0)
        col = mixc(nt, 'MIX', shadow, litc, ramp.outputs[0])
    else:
        col = albedo
    if emit:
        col = mixc(nt, 'ADD', col, albedo, emit)
    cam = nt.nodes.new("ShaderNodeCameraData")
    f = math_node(nt, 'DIVIDE', math_node(nt, 'SUBTRACT', cam.outputs["View Distance"], FOG_START), FOG_END - FOG_START)
    f = math_node(nt, 'MINIMUM', math_node(nt, 'MAXIMUM', f, 0.0), 1.0)
    col = mixc(nt, 'MIX', col, FOG_COLOR, f)
    em = nt.nodes.new("ShaderNodeEmission"); nt.links.new(col, em.inputs["Color"])
    nt.links.new(em.outputs[0], out.inputs["Surface"])
    return m


MATS = {}


def toon(name, rgb, detail=None, scale=1.0, strength=0.6, emit=0.0, bands=True, unity_rgb=True):
    """Color plano (opcional: detalle triplanar en grises como StylizedLit/_DETAIL_TRIPLANAR)."""
    key = (name, tuple(rgb), detail, scale, emit)
    if key in MATS: return MATS[key]
    m = bpy.data.materials.new(name); m.use_nodes = True; m.use_backface_culling = CULL
    nt = m.node_tree; nt.nodes.clear()
    base = lin(rgb) if unity_rgb else (*rgb, 1)
    m.diffuse_color = base
    rgbn = nt.nodes.new("ShaderNodeRGB"); rgbn.outputs[0].default_value = base
    col = rgbn.outputs[0]
    if detail:
        geo = nt.nodes.new("ShaderNodeNewGeometry")
        mp = nt.nodes.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (1 / scale,) * 3
        nt.links.new(geo.outputs["Position"], mp.inputs["Vector"])
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = img(f"Detail/tex_detail_{detail}.png", False)
        t.projection = 'BOX'; t.projection_blend = 0.3
        nt.links.new(mp.outputs["Vector"], t.inputs["Vector"])
        col = mixc(nt, 'MULTIPLY', col, t.outputs["Color"], strength)
    finish(m, nt, col, emit, bands)
    MATS[key] = m
    return m


def ground_material(after):
    """StylizedGround (_GROUND_TEX): pasto/arena/tierra desde arriba y roca triplanar por pesos (atributo de cara W).
    Despues (spec §1.2): la roca se tiñe por altura (estratos y roca fria) y lleva nieve por altura y normal."""
    m = bpy.data.materials.new("Ground_" + ("despues" if after else "antes")); m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    ux, uy, uz, geo = world_pos(nt)
    w = nt.nodes.new("ShaderNodeAttribute"); w.attribute_type = 'GEOMETRY'; w.attribute_name = "W"
    wsep = nt.nodes.new("ShaderNodeSeparateColor"); nt.links.new(w.outputs["Color"], wsep.inputs[0])
    sand_w, dirt_w = wsep.outputs[0], wsep.outputs[1]
    rock_w = w.outputs["Alpha"]
    tone = nt.nodes.new("ShaderNodeAttribute"); tone.attribute_type = 'GEOMETRY'; tone.attribute_name = "T"

    def top_tex(rel, tile):
        comb = nt.nodes.new("ShaderNodeCombineXYZ")
        nt.links.new(math_node(nt, 'DIVIDE', ux, tile), comb.inputs[0]); nt.links.new(math_node(nt, 'DIVIDE', uz, tile), comb.inputs[1])
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = img(rel)
        nt.links.new(comb.outputs[0], t.inputs["Vector"])
        return t.outputs["Color"]
    grass = top_tex("Ground/tex_grass_02_albedo.png", 4.0)
    gtone = math_node(nt, 'ADD', math_node(nt, 'MULTIPLY', math_node(nt, 'SUBTRACT', tone.outputs["Fac"], 0.5), 0.6), 1.0)
    grass = mixc(nt, 'MULTIPLY', grass, (1, 1, 1), 0.0)
    gmul = nt.nodes.new("ShaderNodeMix"); gmul.data_type = 'RGBA'; gmul.blend_type = 'MULTIPLY'; gmul.inputs[0].default_value = 1
    nt.links.new(grass, sock(gmul.inputs, "A", 'RGBA'))
    gcomb = nt.nodes.new("ShaderNodeCombineColor")
    for i in range(3): nt.links.new(gtone, gcomb.inputs[i])
    nt.links.new(gcomb.outputs[0], sock(gmul.inputs, "B", 'RGBA'))
    grass = sock(gmul.outputs, "Result", 'RGBA')
    if after:
        # Pasto alpino: mas oscuro y frio al subir la ladera (fondo para los pinos del pie).
        alp = math_node(nt, 'MULTIPLY', math_node(nt, 'DIVIDE', math_node(nt, 'SUBTRACT', uy, 7.0), 14.0, True), 1.0, True)
        grass = mixc(nt, 'MULTIPLY', grass, (0.62, 0.78, 0.66), alp)
    sand = top_tex("Ground/tex_sand_01_albedo.png", 4.0)
    dirt = top_tex("Ground/tex_earth01_albedo.png", 3.0)
    # roca triplanar (caja) con tile 3 m
    mp = nt.nodes.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (1 / 3.0,) * 3
    nt.links.new(geo.outputs["Position"], mp.inputs["Vector"])
    rt = nt.nodes.new("ShaderNodeTexImage"); rt.image = img("Ground/tex_stone_01_albedo.png"); rt.projection = 'BOX'; rt.projection_blend = 0.4
    nt.links.new(mp.outputs[0], rt.inputs["Vector"])
    rock = rt.outputs["Color"]
    if after:
        # Tono por pendiente: frentes empinados mas oscuros, rellanos y pedreros mas claros (sin bandas horizontales).
        nsep0 = nt.nodes.new("ShaderNodeSeparateXYZ"); nt.links.new(geo.outputs["Normal"], nsep0.inputs[0])
        steep = math_node(nt, 'DIVIDE', math_node(nt, 'SUBTRACT', 0.9, nsep0.outputs[2]), 0.7, True)
        rock = mixc(nt, 'MULTIPLY', rock, lin((0.86, 0.84, 0.90)), steep)
        patch = nt.nodes.new("ShaderNodeTexNoise"); patch.inputs["Scale"].default_value = 0.03; patch.inputs["Detail"].default_value = 1.0
        nt.links.new(geo.outputs["Position"], patch.inputs["Vector"])
        rock = mixc(nt, 'MULTIPLY', rock, lin((1.22, 1.12, 0.96)), 1.0)       # arenisca calida y clara (paleta del taller)
        # Curvatura: aristas claras y calidas, canaletas oscuras y frias (tono = concavidad en la montaña).
        cav = nt.nodes.new("ShaderNodeValToRGB"); ce = cav.color_ramp.elements; cav.color_ramp.interpolation = 'EASE' 
        ce[0].position = 0.12; ce[0].color = lin((1.20, 1.12, 0.98))       # arista: calida y clara
        ce[1].position = 0.90; ce[1].color = lin((0.58, 0.58, 0.76))       # canaleta: fria (violeta, como la sombra del taller)
        midc = ce.new(0.5); midc.color = (1, 1, 1, 1)
        nt.links.new(tone.outputs["Fac"], cav.inputs[0])
        rr0 = math_node(nt, 'SQRT', math_node(nt, 'ADD', math_node(nt, 'MULTIPLY', ux, ux), math_node(nt, 'MULTIPLY', uz, uz)))
        ring0 = math_node(nt, 'DIVIDE', math_node(nt, 'SUBTRACT', rr0, PLAYABLE + 2), 4.0, True)
        rock = mixc(nt, 'MULTIPLY', rock, cav.outputs[0], ring0)
        # Roca fria: de calida abajo a gris azulada arriba (lee como montaña alta, no como arena).
        cold = math_node(nt, 'DIVIDE', math_node(nt, 'SUBTRACT', uy, 35.0), 30.0, True)
        rock = mixc(nt, 'MULTIPLY', rock, lin((0.86, 0.88, 1.0)), cold)
        low = math_node(nt, 'SUBTRACT', 1.0, math_node(nt, 'DIVIDE', math_node(nt, 'SUBTRACT', uy, 6.0), 18.0, True))
        rock = mixc(nt, 'MULTIPLY', rock, lin((1.0, 1.0, 1.0)), low)
    albedo = mixc(nt, 'MIX', grass, sand, sand_w)
    albedo = mixc(nt, 'MIX', albedo, dirt, dirt_w)
    albedo = mixc(nt, 'MIX', albedo, rock, rock_w)
    if after:
        # Pie de la montaña: pradera alpina sobre la roca de la mascara (la mascara de Lucio pinta roca todo r > ~72 m).
        # Solo fuera del area jugable, abajo y donde la ladera no es empinada; ahi van los pinos.
        rr = math_node(nt, 'SQRT', math_node(nt, 'ADD', math_node(nt, 'MULTIPLY', ux, ux), math_node(nt, 'MULTIPLY', uz, uz)))
        ring = math_node(nt, 'DIVIDE', math_node(nt, 'SUBTRACT', rr, PLAYABLE - 2), 6.0, True)
        low_k = math_node(nt, 'SUBTRACT', 1.0, math_node(nt, 'DIVIDE', math_node(nt, 'SUBTRACT', uy, FOOT_TOP - 14), 16.0, True))
        nsep1 = nt.nodes.new("ShaderNodeSeparateXYZ"); nt.links.new(geo.outputs["Normal"], nsep1.inputs[0])
        gentle = math_node(nt, 'DIVIDE', math_node(nt, 'SUBTRACT', nsep1.outputs[2], 0.35), 0.4, True)
        foot = math_node(nt, 'MULTIPLY', math_node(nt, 'MULTIPLY', ring, low_k), gentle, True)
        alpine = mixc(nt, 'MULTIPLY', grass, (0.55, 0.70, 0.58), 1.0)
        albedo = mixc(nt, 'MIX', albedo, alpine, foot)
        # Nieve: por altura (con ruido) y solo en caras que miran arriba (cornisas y crestas).
        nz = nt.nodes.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 0.05
        nt.links.new(geo.outputs["Position"], nz.inputs["Vector"])
        line = math_node(nt, 'ADD', SNOW_LINE, math_node(nt, 'MULTIPLY', math_node(nt, 'SUBTRACT', nz.outputs["Fac"], 0.5), 20.0))
        hs = math_node(nt, 'DIVIDE', math_node(nt, 'SUBTRACT', uy, line), 14.0, True)
        nsep = nt.nodes.new("ShaderNodeSeparateXYZ"); nt.links.new(geo.outputs["Normal"], nsep.inputs[0])
        ns = math_node(nt, 'DIVIDE', math_node(nt, 'SUBTRACT', nsep.outputs[2], 0.25), 0.4, True)
        snow = math_node(nt, 'MULTIPLY', hs, ns, True)
        albedo = mixc(nt, 'MIX', albedo, lin((0.95, 0.97, 1.0)), snow)
    return finish(m, nt, albedo, soft=after)


# ================================================================ cielo, luz, camara
def setup_world():
    for eng in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT"):
        try:
            scene.render.engine = eng; break
        except Exception:
            pass
    scene.render.resolution_x, scene.render.resolution_y = (960, 540) if FAST else (1280, 720)
    try: scene.eevee.taa_render_samples = 8 if FAST else 24
    except Exception: pass
    try:
        scene.eevee.use_shadows = True
        scene.eevee.shadow_resolution_scale = 1.0
    except Exception: pass
    scene.view_settings.view_transform = 'Standard'
    world = bpy.data.worlds.new("Cielo"); scene.world = world; world.use_nodes = True
    nt = world.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputWorld"); bg = nt.nodes.new("ShaderNodeBackground")
    tc = nt.nodes.new("ShaderNodeTexCoord"); sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(tc.outputs["Generated"], sep.inputs[0])
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    e = ramp.color_ramp.elements
    e[0].position = 0.0; e[0].color = (*FOG_COLOR, 1)
    e[1].position = 0.45; e[1].color = lin((0.212, 0.573, 0.722))
    nt.links.new(math_node(nt, 'MAXIMUM', sep.outputs[2], 0.0), ramp.inputs[0])
    nt.links.new(ramp.outputs[0], bg.inputs[0]); bg.inputs[1].default_value = 1.0
    nt.links.new(bg.outputs[0], out.inputs[0])
    sun = bpy.data.objects.new("Sol", bpy.data.lights.new("Sol", 'SUN')); scene.collection.objects.link(sun)
    sun.data.energy = 3.0; sun.data.color = hexc("FFE2B8")[:3]; sun.data.angle = math.radians(1.5)
    # Sol del mapa (MapBuilder: Quaternion.Euler(42, -35, 0)): la luz viaja hacia el noroeste y abajo; el sol esta al sureste.
    p_, y_ = math.radians(42), math.radians(-35)
    travel = U(math.sin(y_) * math.cos(p_), -math.sin(p_), math.cos(y_) * math.cos(p_))
    sun.rotation_euler = travel.normalized().to_track_quat('-Z', 'Y').to_euler()
    try:
        sun.data.shadow_cascade_max_distance = 400
    except Exception:
        pass
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); scene.collection.objects.link(cam); scene.camera = cam
    cam.data.sensor_fit = 'VERTICAL'; cam.data.angle = math.radians(60); cam.data.clip_end = 1200; cam.data.clip_start = 0.05
    return cam


def aim(cam, pos, look, fov=60):
    cam.location = pos
    cam.data.angle = math.radians(fov)
    cam.rotation_euler = (Vector(look) - Vector(pos)).to_track_quat('-Z', 'Y').to_euler()


# ================================================================ terreno
def build_terrain(after, coll):
    cell = 2.5
    n = int(math.ceil(HALF * 2 / cell))
    xs = -HALF + np.arange(n + 1) * cell
    X, Z = np.meshgrid(xs, xs, indexing='ij')
    H = height(X, Z, after)
    verts = [U(X[i, j], H[i, j], Z[i, j]) for i in range(n + 1) for j in range(n + 1)]
    idx = lambda i, j: i * (n + 1) + j
    faces, cen = [], []
    for i in range(n):
        for j in range(n):
            a, b, c, d = idx(i, j), idx(i, j + 1), idx(i + 1, j + 1), idx(i + 1, j)
            tris = ((a, b, c), (a, c, d)) if ((i + j) & 1) == 0 else ((a, b, d), (b, c, d))
            for t in tris:
                faces.append(t[::-1])        # la reflexion de ejes invierte el giro
    o = mesh_from("Terreno_" + ("despues" if after else "antes"), verts, faces, ground_material(after), coll)
    # pesos por triangulo (centroide y pendiente), como MapBuilder.Tri
    P = np.array([v[:] for v in verts])
    F = np.array(faces)
    a, b, c = P[F[:, 0]], P[F[:, 1]], P[F[:, 2]]
    nrm = np.cross(b - a, c - a); nrm /= np.linalg.norm(nrm, axis=1, keepdims=True)
    ny = np.abs(nrm[:, 2])
    slope = np.sqrt(np.maximum(0, 1 - ny * ny)) / np.maximum(ny, 0.05)
    ctr = (a + b + c) / 3
    W = ground_weights(ctr[:, 0], ctr[:, 1], ctr[:, 2], slope)
    me = o.data
    att = me.color_attributes.new("W", 'FLOAT_COLOR', 'FACE')
    att.data.foreach_set("color", np.stack([W[:, 0], W[:, 1], np.zeros(len(W)), W[:, 2]], -1).ravel())
    at2 = me.attributes.new("T", 'FLOAT', 'POINT')
    tone = fbm(X * 0.08, Z * 0.08, 2).ravel()          # tono del pasto por vertice (en Unity: por vertice de cada triangulo)
    if after:
        # Curvatura (spec §1.3): en la montaña el canal de tono (UV0.w, que la mascara pintada no pisa) lleva la concavidad:
        # 0 = arista (convexo), 1 = canaleta (concavo). Laplaciano del alto con paso de 2 celdas (5 m).
        Hp = np.pad(H, 2, mode='edge')
        lap = (Hp[:-4, 2:-2] + Hp[4:, 2:-2] + Hp[2:-2, :-4] + Hp[2:-2, 4:]) / 4 - H
        # Desenfoque (3 pasadas de caja 3x3 ~ gaussiana de 2,5 celdas): la luz pasa en degradé, sin manchas por triangulo.
        for _ in range(CAVITY_BLUR):
            lp = np.pad(lap, 1, mode='edge')
            lap = sum(lp[1 + di:lp.shape[0] - 1 + di, 1 + dj:lp.shape[1] - 1 + dj] for di in (-1, 0, 1) for dj in (-1, 0, 1)) / 9
        cav_v = np.clip(0.5 + lap * CAVITY_GAIN, 0, 1).ravel()
        rv = np.hypot(X, Z).ravel()
        k = sm(PLAYABLE, PLAYABLE + 6, rv)
        tone = tone * (1 - k) + cav_v * k
    at2.data.foreach_set("value", tone)
    smooth(o, 180)
    o.visible_shadow = False      # con normales suaves el autosombreado de Eevee deja manchas; en Unity tampoco se nota
    return o


def build_water(coll):
    m = toon("Agua", (0.36, 0.66, 0.86))
    bm = MB()
    pts = [U(LAKE_C[0] + math.cos(a) * LAKE_R[0] * 1.08, WATER, LAKE_C[1] + math.sin(a) * LAKE_R[1] * 1.08) for a in np.linspace(0, 2 * math.pi, 40, endpoint=False)]
    bm.poly(pts[::-1], 0)
    return bm.build("Lago", [m], coll)


# ---------------------------------------------------------------- pinos (TreeBuilder.Pine)
PINE_TRUNK = (0.42, 0.27, 0.18)
PINE_GREENS = [(0.16, 0.42, 0.24), (0.2, 0.5, 0.27), (0.13, 0.36, 0.22)]


def pine_mesh(variant, coll, name=None):
    b = MB()
    b.frustum((0, 0), 0.28, 0.2, 0, 2.6, 6, 0)
    tiers = 3 + variant % 2
    y, radius = 1.6, 2.2 + 0.2 * variant
    for t in range(tiers):
        h = 2.6 - t * 0.25
        b.frustum((0, 0), radius, 0.0, y, y + h, 7, 1 + (t + variant) % 3, cap0=True, cap1=False, phase=math.radians(17 * t + variant * 11))
        y += h * 0.55; radius *= 0.76
    mats = [toon("PinoTronco", PINE_TRUNK, "wood", 0.6)] + [toon(f"PinoVerde{i}", g) for i, g in enumerate(PINE_GREENS)]
    return b.build(name or f"Pino_{variant}", mats, coll)


def place_valley_trees(after, coll, protos):
    """MapBuilder.BuildTrees (solo pinos: en las vistas lejanas los robles y abedules no cambian la lectura)."""
    rnd = random.Random(11)
    n = 0
    for x in np.arange(-90, 90.01, 5.5):
        for z in np.arange(-90, 90.01, 5.5):
            px, pz = x + rnd.uniform(-2, 2), z + rnd.uniform(-2, 2)
            if not can_plant_tree(px, pz): continue
            if any(math.hypot(px - c[0], pz - c[1]) < rr for c, rr in ((WIND_C, 10), (FIRE_C, 10), (ARCHIVE_C, 14), (TRAIN_C, 10))): continue
            r = math.hypot(px, pz)
            dens = (0.12 + (0.75 - 0.12) * float(sm(30, 70, r))) * (0.4 + float(fbm(px * 0.05, pz * 0.05, 2)))
            if rnd.random() > dens: continue
            inst(protos[rnd.randrange(len(protos))], U(px, float(height(np.array(px), np.array(pz), after)) - 0.1, pz), rnd.uniform(0, 6.28), rnd.uniform(0.8, 1.35), coll)
            n += 1
    return n


def place_mountain_pines(coll, protos):
    """Propuesta (#1, spec §1.3): franja de pinos al pie de la ladera, por fuera del area jugable, en manchones.
    Solo visual (sin collider), mallas de pino que ya existen, escala mayor que en el valle."""
    rnd = random.Random(23)
    n = 0
    for x in np.arange(-100, 100.01, 3.5):
        for z in np.arange(-100, 100.01, 3.5):
            px, pz = x + rnd.uniform(-1.4, 1.4), z + rnd.uniform(-1.4, 1.4)
            r = math.hypot(px, pz)
            if r < PLAYABLE + 1 or r > MOUNTAIN_END - 4: continue
            if river_dist(px, pz) < RIVER_HW + 6: continue
            h = float(height(np.array(px), np.array(pz), True))
            if h > 42: continue
            gx = float(height(np.array(px + 1), np.array(pz), True) - height(np.array(px - 1), np.array(pz), True)) / 2
            gz = float(height(np.array(px), np.array(pz + 1), True) - height(np.array(px), np.array(pz - 1), True)) / 2
            if math.hypot(gx, gz) > 1.8: continue
            clump = float(fbm(px * 0.06 + 40, pz * 0.06 - 9, 2))
            th = math.atan2(pz, px)
            gully = 1 - abs(2 * float(fbm(np.array(math.cos(th) * GULLY_RADIUS + r * 0.03), np.array(math.sin(th) * GULLY_RADIUS - r * 0.03 + 4), 3)) - 1)
            # abajo: manchones; arriba: solo por el fondo de las canaletas (gully bajo), como lenguas de bosque
            near_foot = math.exp(-((r - FOOT_R) / (FOOT_W * 1.4)) ** 2)
            low_d = max(float(sm(0.3, 0.5, clump)), near_foot) * (1 - float(sm(28, 38, h)))
            high_d = float(sm(0.55, 0.25, gully)) * (1 - float(sm(28, 40, h))) * 0.8
            dens = max(low_d, high_d)
            if rnd.random() > dens: continue
            inst(protos[rnd.randrange(len(protos))], U(px, h - 0.3, pz), rnd.uniform(0, 6.28), rnd.uniform(1.3, 2.0), coll)
            n += 1
    return n


def inst(proto, loc, rot, scale, coll):
    o = proto.copy()
    o.location = loc; o.rotation_euler = (0, 0, rot); o.scale = (scale,) * 3
    coll.objects.link(o)
    return o


# ---------------------------------------------------------------- cordon lejano (FBX)
def far_range(coll, name="SM_CordonLejano"):
    """Anillo de montañas a 170-240 m (fuera del terreno de 208 m): silueta azulada que se ve por los portillos de la
    cresta y desde la terraza. Color por altura en materiales (como WhaProps: color por material). ~3k tris, 1 draw call."""
    rnd = random.Random(5)
    seg, rings = 96, 6
    R0, R1 = 165.0, 245.0
    mats = [toon("CordonPie", (0.47, 0.56, 0.70)), toon("CordonRoca", (0.56, 0.64, 0.78)),
            toon("CordonAlto", (0.66, 0.72, 0.84)), toon("CordonNieve", (0.90, 0.93, 0.98))]
    b = MB()
    grid = []
    for k in range(rings + 1):
        t = k / rings
        row = []
        for i in range(seg):
            a = 2 * math.pi * i / seg
            r = R0 + (R1 - R0) * t + rnd.uniform(-4, 4)
            x, z = math.cos(a) * r, math.sin(a) * r
            prof = math.sin(math.pi * min(1.0, t * 1.15)) ** 0.8          # sube y baja hacia atras
            crest = 1 - abs(2 * float(fbm(x * 0.012 + 70, z * 0.012 - 30, 3)) - 1)
            h = -6 + prof * (95 + 105 * crest ** 1.8) + rnd.uniform(-3, 3)
            row.append(U(x, h, z))
        grid.append(row)
    for k in range(rings):
        for i in range(seg):
            j = (i + 1) % seg
            q = (grid[k][i], grid[k][j], grid[k + 1][j], grid[k + 1][i])
            for tri in ((q[0], q[1], q[2]), (q[0], q[2], q[3])):
                hz = sum(p.z for p in tri) / 3
                nrm = (tri[1] - tri[0]).cross(tri[2] - tri[0]).normalized()
                mi = 0 if hz < 50 else 1 if hz < 100 else 2
                if hz > 125 and abs(nrm.z) > 0.4: mi = 3
                b.tri(tri[0], tri[2], tri[1], mi)
    o = b.build(name, mats, coll)
    return o


# ================================================================ torre (TowerBuilder): constantes y piezas comunes
OUTER, WALL = 6.4, 0.6
INNER = OUTER - WALL
FLOOR_H, FLOORS = 5.0, 3
TERRACE_Y = FLOOR_H * FLOORS
PARAPET = 1.0
TERRACE_R = 7.7; TERRACE_OUT = TERRACE_R + 0.5
BASE_R, BASE_TOP = 8.2, 1.4
POST_R, POST_H, POSTS = 6.1, 3.8, 10
SIDES = 20
ROW = FLOOR_H / 8
RAMP_IN, RAMP_OUT, RAMP_TURN = 4.1, INNER - 0.05, 180.0
HEADROOM, FLOOR_T = 3.0, 0.3
WINDOWS = [[9, 11, 13, 17], [10, 12, 14, 16, 18], [9, 13, 16, 18]]
SLITS = [2, 4, 6]
DOOR_SEG = 15
WIN_B, WIN_T, SLIT_B, SLIT_T = ROW * 2, ROW * 5, ROW * 5, ROW * 7
C = {  # colores de TowerBuilder (gamma, como en C#)
    "StoneA": (0.76, 0.7, 0.58), "StoneB": (0.66, 0.6, 0.49), "InnerA": (0.82, 0.71, 0.56), "InnerB": (0.73, 0.61, 0.47),
    "WoodFloor": (0.6, 0.41, 0.25), "WoodFloorB": (0.52, 0.34, 0.2), "WoodDark": (0.38, 0.23, 0.14),
    "Roof": (0.66, 0.27, 0.2), "RoofDark": (0.5, 0.19, 0.15), "Gold": (0.95, 0.78, 0.35), "Iron": (0.2, 0.19, 0.2),
    "Cloth": (0.62, 0.17, 0.15), "ClothDark": (0.45, 0.11, 0.1),
}


def tower_origin(after):
    return (TOWER_C[0], float(height(np.array(TOWER_C[0]), np.array(TOWER_C[1]), after)), TOWER_C[1])


def P(o, r, a, y):
    """TowerBuilder.Polar relativo al origen de la torre, en Blender."""
    return U(o[0] + math.cos(math.radians(a)) * r, o[1] + y, o[2] + math.sin(math.radians(a)) * r)


def is_opening(s, row):
    if s == DOOR_SEG and row < 5: return True
    f, loc = row // 8, row % 8
    if f >= FLOORS: return False
    if 2 <= loc < 5 and s in WINDOWS[f]: return True
    return 5 <= loc < 7 and s in SLITS


def tower_exterior_before(o, coll, plaster=False):
    """WallMesh (cara exterior), talud, TopMesh y RoofMesh tal como estan hoy. plaster = cara interior de revoque crema (#3)."""
    step = 360 / SIDES
    rows = round(TERRACE_Y / ROW)
    sa, sb = toon("StoneA", C["StoneA"]), toon("StoneB", C["StoneB"])
    ia, ib = toon("InnerA", C["InnerA"]), toon("InnerB", C["InnerB"])
    if plaster:
        ia, ib = toon("Revoque", PLASTER, "plaster", 4.0, 0.5), toon("RevoqueB", tuple(c * 0.985 for c in PLASTER), "plaster", 4.0, 0.5)
    b = MB()
    for s in range(SIDES):
        for r in range(rows):
            if is_opening(s, r): continue
            a0 = s * step - step / 2; a1 = a0 + step
            y0, y1 = r * ROW, r * ROW + ROW
            b.quad(P(o, OUTER, a0, y0), P(o, OUTER, a0, y1), P(o, OUTER, a1, y1), P(o, OUTER, a1, y0), 1 if (s + r) % 3 == 0 else 0)
            b.quad(P(o, INNER, a1, y0), P(o, INNER, a1, y1), P(o, INNER, a0, y1), P(o, INNER, a0, y0), 3 if (s * 2 + r) % 3 == 0 else 2)
            for cond, aa in ((is_opening((s - 1) % SIDES, r), a0), (is_opening((s + 1) % SIDES, r), a1)):
                if cond: b.quad(P(o, INNER, aa, y0), P(o, INNER, aa, y1), P(o, OUTER, aa, y1), P(o, OUTER, aa, y0), 1)
            if r > 0 and is_opening(s, r - 1): b.quad(P(o, OUTER, a0, y0), P(o, OUTER, a1, y0), P(o, INNER, a1, y0), P(o, INNER, a0, y0), 1)
            if r + 1 < rows and is_opening(s, r + 1): b.quad(P(o, INNER, a0, y1), P(o, INNER, a1, y1), P(o, OUTER, a1, y1), P(o, OUTER, a0, y1), 1)
    lip = OUTER + 0.3
    for s in range(SIDES):
        if s == DOOR_SEG: continue
        a0 = s * step - step / 2; a1 = a0 + step
        b.quad(P(o, BASE_R, a0, -1.5), P(o, lip, a0, BASE_TOP - 0.25), P(o, lip, a1, BASE_TOP - 0.25), P(o, BASE_R, a1, -1.5), 1)
        b.quad(P(o, lip, a0, BASE_TOP - 0.25), P(o, lip, a0, BASE_TOP), P(o, lip, a1, BASE_TOP), P(o, lip, a1, BASE_TOP - 0.25), 0)
        b.quad(P(o, lip, a0, BASE_TOP), P(o, OUTER, a0, BASE_TOP), P(o, OUTER, a1, BASE_TOP), P(o, lip, a1, BASE_TOP), 0)
    b.build("TorreMuro_antes", [sa, sb, ia, ib], coll)
    tower_top(o, coll, False)
    tower_roof(o, coll)


def tower_top(o, coll, after):
    step = 360 / SIDES
    y0, y1 = TERRACE_Y, TERRACE_Y + PARAPET
    sa, sb, ib, wd = toon("StoneA", C["StoneA"]), toon("StoneB", C["StoneB"]), toon("InnerB", C["InnerB"]), toon("WoodDark", C["WoodDark"], "wood", 0.6)
    b = MB()
    for s in range(SIDES):
        a0 = s * step - step / 2; a1 = a0 + step
        b.quad(P(o, INNER, a0, y0), P(o, INNER, a1, y0), P(o, TERRACE_OUT, a1, y0), P(o, TERRACE_OUT, a0, y0), 0)
        if not after:
            b.quad(P(o, OUTER, a0, y0 - 2.2), P(o, TERRACE_OUT - 0.5, a0, y0 - 0.6), P(o, TERRACE_OUT - 0.5, a1, y0 - 0.6), P(o, OUTER, a1, y0 - 2.2), 1)
        b.quad(P(o, TERRACE_OUT - 0.5, a0, y0 - 0.6), P(o, TERRACE_OUT, a0, y0 - 0.35), P(o, TERRACE_OUT, a1, y0 - 0.35), P(o, TERRACE_OUT - 0.5, a1, y0 - 0.6), 1)
        top = y1 + 0.9 if s % 2 == 0 else y1
        b.quad(P(o, TERRACE_OUT, a0, y0 - 0.35), P(o, TERRACE_OUT, a0, top), P(o, TERRACE_OUT, a1, top), P(o, TERRACE_OUT, a1, y0 - 0.35), 0)
        b.quad(P(o, TERRACE_R, a1, y0), P(o, TERRACE_R, a1, top), P(o, TERRACE_R, a0, top), P(o, TERRACE_R, a0, y0), 2)
        b.quad(P(o, TERRACE_R, a0, top), P(o, TERRACE_R, a1, top), P(o, TERRACE_OUT, a1, top), P(o, TERRACE_OUT, a0, top), 0)
        if s % 2 == 0:
            b.quad(P(o, TERRACE_R, a0, y1), P(o, TERRACE_R, a0, top), P(o, TERRACE_OUT, a0, top), P(o, TERRACE_OUT, a0, y1), 1)
            b.quad(P(o, TERRACE_OUT, a1, y1), P(o, TERRACE_OUT, a1, top), P(o, TERRACE_R, a1, top), P(o, TERRACE_R, a1, y1), 1)
    for p in range(POSTS):
        c = P(o, POST_R, p * 360 / POSTS, TERRACE_Y)
        b.frustum((c.x, c.y), 0.16, 0.16, c.z, c.z + POST_H, 6, 3)
    b.build("TorreTerraza_" + ("despues" if after else "antes"), [sa, sb, ib, wd], coll)


def tower_roof(o, coll):
    """RoofMesh (el techo de tejas de Lucio queda igual: aca solo color)."""
    y = TERRACE_Y + POST_H
    k = POST_R / 5.2
    mats = [toon("Gold", C["Gold"]), toon("RoofDark", C["RoofDark"]), toon("Roof", C["Roof"])]
    b = MB()
    c = (o[0], o[2])
    oy = o[1]
    b.frustum(c, 5.0 * k, 5.5 * k, oy + y - 0.4, oy + y, 12, 0, True, True)
    b.frustum(c, TERRACE_OUT + 0.6, 4.6 * k, oy + y, oy + y + 2.2, 24, 1, True, True)
    for i, (r0, r1, a, bb) in enumerate(((4.6, 3.3, 2.2, 5), (3.3, 2.1, 5, 8), (2.1, 1.0, 8, 11), (1.0, 0.0, 11, 14))):
        b.frustum(c, r0 * k, r1 * k, oy + y + a, oy + y + bb, 24, 2 if i % 2 == 0 else 1, False, False)
    b.frustum(c, 0.12, 0.0, oy + y + 13.6, oy + y + 16.2, 6, 0, False, False)
    b.build("TorreTecho", mats, coll)


# ================================================================ interior: pisos, vigas, luces (TowerBuilder tal como esta hoy)
def ramp_y(f, a):
    """TowerBuilder.RampY relativo a la torre (RampStart = 0 en los tres pisos)."""
    return f * FLOOR_H + FLOOR_H * (a % 360) / RAMP_TURN


def floor_hole(f, a):
    if f == 0: return False
    d = a % 360
    return RAMP_TURN * (1 - (HEADROOM + FLOOR_T) / FLOOR_H) <= d <= RAMP_TURN


def arc_box(b, o, r0, r1, a0, a1, y0, y1, mi, skip_outer=False):
    """Caja curva (sector de anillo) entre dos radios, dos angulos y dos alturas."""
    q = lambda r, a, y: P(o, r, a, y)
    old = b.hint
    if old is not None: b.hint = ('from', P(o, (r0 + r1) / 2, (a0 + a1) / 2, (y0 + y1) / 2))
    b.quad(q(r0, a0, y1), q(r0, a1, y1), q(r1, a1, y1), q(r1, a0, y1), mi)
    b.quad(q(r0, a0, y0), q(r1, a0, y0), q(r1, a1, y0), q(r0, a1, y0), mi)
    b.quad(q(r0, a0, y0), q(r0, a0, y1), q(r1, a0, y1), q(r1, a0, y0), mi)
    b.quad(q(r0, a1, y0), q(r1, a1, y0), q(r1, a1, y1), q(r0, a1, y1), mi)
    b.quad(q(r0, a0, y0), q(r0, a1, y0), q(r0, a1, y1), q(r0, a0, y1), mi)
    if not skip_outer:
        b.quad(q(r1, a0, y0), q(r1, a0, y1), q(r1, a1, y1), q(r1, a1, y0), mi)
    b.hint = old


def interior_floors(o, coll):
    """FloorMesh(0..3): tablones de color parejo con hueco donde llega la rampa; la terraza de piedra."""
    mats = [toon("WoodFloor_Planks", C["WoodFloor"], "planks", 2.4), toon("WoodDark", C["WoodDark"], "wood", 1.6),
            toon("StoneA_Stone", C["StoneA"], "stone", 3.0)]
    b = MB()
    n = 36
    for f in range(FLOORS + 1):
        y = f * FLOOR_H + (0.05 if f == 0 else 0)
        top = 2 if f == FLOORS else 0
        for i in range(n):
            a0, a1 = i * 360 / n, (i + 1) * 360 / n
            b.tri(P(o, 0, 0, y), P(o, RAMP_IN, a1, y), P(o, RAMP_IN, a0, y), top)
            if f > 0: b.tri(P(o, 0, 0, y - FLOOR_T), P(o, RAMP_IN, a0, y - FLOOR_T), P(o, RAMP_IN, a1, y - FLOOR_T), 1)
            if floor_hole(f, (a0 + a1) / 2):
                b.quad(P(o, RAMP_IN, a0, y - FLOOR_T), P(o, RAMP_IN, a0, y), P(o, RAMP_IN, a1, y), P(o, RAMP_IN, a1, y - FLOOR_T), 1)
                continue
            b.quad(P(o, RAMP_IN, a0, y), P(o, RAMP_IN, a1, y), P(o, INNER + 0.05, a1, y), P(o, INNER + 0.05, a0, y), top)
            if f > 0: b.quad(P(o, RAMP_IN, a1, y - FLOOR_T), P(o, RAMP_IN, a0, y - FLOOR_T), P(o, INNER + 0.05, a0, y - FLOOR_T), P(o, INNER + 0.05, a1, y - FLOOR_T), 1)
    return b.build("TorrePisos", mats, coll)


def look_box(b, o, a, dist, y, size, mi):
    """Box(TRS(dir * dist + up * y, LookRotation(dir))) de TowerBuilder: el largo (z local) va en la direccion a."""
    d = Vector((math.cos(math.radians(a)), math.sin(math.radians(a)), 0))
    up = Vector((0, 0, 1))
    m = np.array([up.cross(d), up, d]).T
    from mathutils import Matrix
    b.box(P(o, dist, a, y), size, mi, rot=Matrix(m.tolist()))


def interior_beams(o, coll):
    """BeamsMesh (bajo el piso del estudio)."""
    mats = [toon("WoodDark", C["WoodDark"], "wood", 1.6), toon("WoodFloorB", C["WoodFloorB"], "wood", 1.6)]
    b = MB()
    y = FLOOR_H - FLOOR_T - 0.09
    hole_from = RAMP_TURN * (1 - (HEADROOM + FLOOR_T) / FLOOR_H)
    for i in range(6):
        a = 30 + i * 60
        outer = RAMP_IN - 0.08 if hole_from - 10 <= a <= RAMP_TURN + 10 else INNER - 0.05
        look_box(b, o, a, (outer + 0.3) * 0.5, y, (0.18, 0.18, outer - 0.3), 0)
    for i in range(12):
        a = i * 30 + 15
        d = Vector((math.cos(math.radians(a)), math.sin(math.radians(a)), 0)) * (RAMP_IN - 0.16)
        look_box(b, (o[0] + d.x, o[1], o[2] + d.y), a + 90, 0, y - 0.02, (0.14, 0.14, 2 * (RAMP_IN - 0.16) * math.sin(math.radians(15)) + 0.1), 1)
    return b.build("TorreVigas", mats, coll)


def interior_lights(o, coll):
    """Lights(): las tres luces calidas de TowerBuilder (sin sombras), con energia equivalente a ojo."""
    for name, y, col, energy in (("Biblioteca", 3.2, (1, 0.72, 0.42), 260), ("Estudio", FLOOR_H + 3.2, (1, 0.72, 0.42), 230),
                                 ("Alquimia", FLOOR_H * 2 + 2.6, (1, 0.8, 0.5), 170)):
        ld = bpy.data.lights.new(name, 'POINT'); ld.energy = energy; ld.color = col; ld.shadow_soft_size = 0.4
        try: ld.use_shadow = False
        except Exception: pass
        lo = bpy.data.objects.new(name, ld); coll.objects.link(lo)
        lo.location = P(o, 0, 0, y)


# ================================================================ item 3: interior
# Propuesta (#3, spec §3): constantes que se copian a TowerBuilder.
PLASTER = (0.93, 0.87, 0.74)                 # revoque crema (antes InnerA/InnerB ocre en damero)
SKIRT_H, SKIRT_D = 0.45, 0.07                # zocalo de piedra: alto y vuelo
SKIRT_CAP_H, SKIRT_CAP_D = 0.04, 0.10        # moldura de arriba del zocalo
BOARD_W, BOARD_L = 0.4, 2.4                  # tablas: ancho (juntas en x local) y largo (juntas en z, trabadas)
PLATE_H, PLATE_D = 0.22, 0.14                # solera de madera contra el muro bajo cada techo
CORBEL = (0.22, 0.42, 0.5)                     # canecillo bajo cada viga radial: ancho, alto, vuelo
SILL_H, SILL_D, SILL_OVER = 0.08, 0.14, 0.14  # alfeizar de piedra: alto, fondo (0,10 en el vano + 0,04 adentro) y lo que sobresale a cada lado
LINTEL_H, LINTEL_D = 0.18, 0.04              # dintel de madera sobre la ventana (adentro)
# Todo el marco queda a menos de 0,04 m de la cara del muro: las cortinas (barral, remates y paños) arrancan a 0,045 m.
FRAME_CLEAR = 0.04
WINDOW_B, WINDOW_T, SLIT_B, SLIT_T = ROW * 2, ROW * 5, ROW * 5, ROW * 7


def face_box(b, o, a, dist, local, size, mi):
    """Box(FaceFrame(a, dist) * Translate(local), size): +Z local hacia afuera, +X tangente (como TowerBuilder.FaceFrame)."""
    from mathutils import Matrix
    ra = math.radians(a)
    out_b = Vector((math.cos(ra), math.sin(ra), 0)); x_b = Vector((math.sin(ra), -math.cos(ra), 0)); up = Vector((0, 0, 1))
    c = Vector(P(o, dist, a, local[1])) + x_b * local[0] + out_b * local[2]
    b.box(c, size, mi, rot=Matrix([[x_b.x, up.x, out_b.x], [x_b.y, up.y, out_b.y], [x_b.z, up.z, out_b.z]]))


def ramp_clear(a_from, a_to, y_low, y_high):
    a = a_from
    while a <= a_to + 0.01:
        for r in range(FLOORS):
            d = a % 360
            if d <= RAMP_TURN:
                y = r * FLOOR_H + FLOOR_H * d / RAMP_TURN
                if y + 1.2 > y_low and y - 0.35 < y_high: return False
        a += 1
    return True


def interior_common(o, coll):
    """Lo que no cambia en #3: cortinas de las ventanas y marco interior de la puerta (TrimMesh)."""
    mats = [toon("Iron", C["Iron"]), toon("Gold", C["Gold"]), toon("Cloth", C["Cloth"], "cloth", 1.2),
            toon("ClothDark", C["ClothDark"], "cloth", 1.2), toon("WoodDark", C["WoodDark"], "wood", 1.6)]
    b = MB()
    step = 360 / SIDES
    half = INNER * math.sin(math.radians(step / 2)); face = INNER * math.cos(math.radians(step / 2))
    for f in range(FLOORS):
        for sg in WINDOWS[f]:
            c = sg * step
            y0, y1 = f * FLOOR_H + WINDOW_B, f * FLOOR_H + WINDOW_T
            if not ramp_clear(c - 12, c + 12, y0 - 0.3, y1 + 0.25): continue
            d = face - 0.06
            face_box(b, o, c, d, (0, y1 + 0.16, -0.02), (half * 2 + 0.3, 0.035, 0.035), 0)
            for side in (-1, 1):
                face_box(b, o, c, d, (side * (half + 0.17), y1 + 0.16, -0.02), (0.07, 0.07, 0.07), 1)
                x = side * (half - 0.12); tie = y0 + (y1 - y0) * 0.45
                face_box(b, o, c, d, (x, (tie + y1 + 0.14) / 2, -0.05), (0.4, y1 + 0.14 - tie, 0.05), 2)
                face_box(b, o, c, d, (x + side * 0.04, tie, -0.06), (0.24, 0.07, 0.07), 1)
                face_box(b, o, c, d, (x + side * 0.06, (tie + y0 - 0.25) / 2, -0.05), (0.28, tie - y0 + 0.25, 0.05), 3)
    door = DOOR_SEG * step; bar = 0.12; dd = face - 0.12; top = ROW * 5
    face_box(b, o, door, dd, (-half - bar * 0.3, top / 2, 0.04), (bar, top + bar, 0.1), 4)
    face_box(b, o, door, dd, (half + bar * 0.3, top / 2, 0.04), (bar, top + bar, 0.1), 4)
    face_box(b, o, door, dd, (0, top + bar * 0.4, 0.04), (half * 2 + bar * 2, bar, 0.1), 4)
    return b.build("TorreCortinas", mats, coll)


def clip(poly, axis, v, keep_ge):
    """Sutherland-Hodgman de un poligono 2D (x, z) contra la recta coord[axis] = v."""
    out = []
    for i in range(len(poly)):
        p, q = poly[i], poly[(i + 1) % len(poly)]
        pin, qin = (p[axis] >= v) == keep_ge, (q[axis] >= v) == keep_ge
        if pin: out.append(p)
        if pin != qin:
            t = (v - p[axis]) / (q[axis] - p[axis])
            out.append((p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t))
    return out


def interior_floors_after(o, coll):
    """FloorMesh con tablas paralelas: cada gajo se corta en tablas de BOARD_W (juntas en x) y largos de BOARD_L
    trabados (juntas en z corridas por tabla); cada pedazo toma uno de tres tonos de WoodFloor."""
    tones = [toon("Tabla_A", C["WoodFloor"], "planks", 2.4), toon("Tabla_B", tuple(c * 0.92 for c in C["WoodFloor"]), "planks", 2.4),
             toon("Tabla_C", tuple(min(1, c * 1.07) for c in C["WoodFloor"]), "planks", 2.4),
             toon("WoodDark", C["WoodDark"], "wood", 1.6), toon("StoneA_Stone", C["StoneA"], "stone", 3.0)]
    b = MB(); b.recalc = False
    n = 36
    rmax = INNER + 0.05
    for f in range(FLOORS + 1):
        y = f * FLOOR_H + (0.05 if f == 0 else 0)
        for i in range(n):
            a0, a1 = i * 360 / n, (i + 1) * 360 / n
            pol = lambda r, a: (math.cos(math.radians(a)) * r, math.sin(math.radians(a)) * r)
            hole = floor_hole(f, (a0 + a1) / 2)
            # cara de arriba (el gajo entero, o solo hasta RampInner si es el hueco): poligono convexo
            top = [(0.0, 0.0), pol(RAMP_IN if hole else rmax, a1), pol(RAMP_IN if hole else rmax, a0)] if hole else \
                  [(0.0, 0.0), pol(RAMP_IN, a1), pol(rmax, a1), pol(rmax, a0), pol(RAMP_IN, a0)]
            if f == FLOORS:
                b.hint = 'up'; b.poly([P(o, 0, 0, y) + Vector((q[0], q[1], 0)) for q in top], 4)
            else:
                xs = [q[0] for q in top]
                for kx in range(math.floor(min(xs) / BOARD_W), math.ceil(max(xs) / BOARD_W)):
                    strip = clip(clip(top, 0, kx * BOARD_W, True), 0, (kx + 1) * BOARD_W, False)
                    if len(strip) < 3: continue
                    off = (kx * 0.83) % BOARD_L          # juntas trabadas: cada tabla corre sus cortes
                    zs = [q[1] for q in strip]
                    for kz in range(math.floor((min(zs) - off) / BOARD_L), math.ceil((max(zs) - off) / BOARD_L)):
                        piece = clip(clip(strip, 1, off + kz * BOARD_L, True), 1, off + (kz + 1) * BOARD_L, False)
                        if len(piece) < 3: continue
                        tone = (kx * 7 + kz * 3) % 3
                        b.hint = 'up'; b.poly([P(o, 0, 0, y) + Vector((q[0], q[1], 0)) for q in piece], tone)
            b.hint = 'down'
            if f > 0:
                b.tri(P(o, 0, 0, y - FLOOR_T), P(o, RAMP_IN, a0, y - FLOOR_T), P(o, RAMP_IN, a1, y - FLOOR_T), 3)
                if not hole:
                    b.quad(P(o, RAMP_IN, a1, y - FLOOR_T), P(o, RAMP_IN, a0, y - FLOOR_T), P(o, rmax, a0, y - FLOOR_T), P(o, rmax, a1, y - FLOOR_T), 3)
            if hole:
                b.hint = ('rad', 1, o[0], o[2])
                b.quad(P(o, RAMP_IN, a0, y - FLOOR_T), P(o, RAMP_IN, a0, y), P(o, RAMP_IN, a1, y), P(o, RAMP_IN, a1, y - FLOOR_T), 3)
    return b.build("TorrePisos_despues", tones, coll)


def interior_trim_after(o, coll):
    """#3: zocalo de piedra, solera y canecillos de madera, vigas bajo los tres techos, marcos y alfeizares de las ventanas."""
    mats = [toon("StoneB_Stone", C["StoneB"], "stone", 3.0), toon("StoneA_Stone", C["StoneA"], "stone", 3.0),
            toon("WoodDark", C["WoodDark"], "wood", 1.6), toon("WoodFloorB", C["WoodFloorB"], "wood", 1.6)]
    b = MB()
    b.hint = 'up'          # activa la orientacion por caja (face_box y look_box usan 'from' su centro)
    step = 360 / SIDES
    half = INNER * math.sin(math.radians(step / 2)); face = INNER * math.cos(math.radians(step / 2))
    hole_from = RAMP_TURN * (1 - (HEADROOM + FLOOR_T) / FLOOR_H)
    over_hole = lambda a: hole_from - 10 <= a % 360 <= RAMP_TURN + 10
    for f in range(FLOORS):
        y = f * FLOOR_H + (0.05 if f == 0 else 0)
        for sg in range(SIDES):
            c = sg * step
            if f == 0 and sg == DOOR_SEG: continue
            if f > 0 and over_hole(c): continue           # sobre el hueco de la escalera no hay piso donde apoyar
            # Zocalo + moldura (de esquina a esquina de la cara del poligono).
            face_box(b, o, c, face, (0, y + SKIRT_H / 2, -SKIRT_D / 2), (half * 2, SKIRT_H, SKIRT_D), 0)
            face_box(b, o, c, face, (0, y + SKIRT_H + SKIRT_CAP_H / 2, -SKIRT_CAP_D / 2), (half * 2, SKIRT_CAP_H, SKIRT_CAP_D), 1)
    for f in range(1, FLOORS + 1):
        yc = f * FLOOR_H - FLOOR_T          # cielorraso del piso de abajo
        # Solera: viga contra el muro, cara por cara (no sobre el hueco del piso de arriba).
        for sg in range(SIDES):
            c = sg * step
            if over_hole(c): continue
            face_box(b, o, c, face, (0, yc - PLATE_H / 2, -PLATE_D / 2), (half * 2, PLATE_H, PLATE_D), 3)
        # Vigas radiales (como BeamsMesh) con canecillo de piedra... de madera donde llegan al muro.
        for i in range(6):
            a = 30 + i * 60
            outer = RAMP_IN - 0.08 if over_hole(a) else INNER - 0.05
            look_box(b, o, a, (outer + 0.3) * 0.5, yc - 0.09, (0.18, 0.18, outer - 0.3), 2)
            if not over_hole(a):
                look_box(b, o, a, INNER - 0.05 - CORBEL[2] / 2, yc - 0.18 - CORBEL[1] / 2, (CORBEL[0], CORBEL[1], CORBEL[2]), 2)
                look_box(b, o, a, INNER - 0.05 - CORBEL[2] * 0.3, yc - 0.18 - CORBEL[1] - 0.06, (CORBEL[0] * 0.9, 0.12, CORBEL[2] * 0.6), 2)
        for i in range(12):
            a = i * 30 + 15
            d = Vector((math.cos(math.radians(a)), math.sin(math.radians(a)), 0)) * (RAMP_IN - 0.16)
            look_box(b, (o[0] + d.x, o[1], o[2] + d.y), a + 90, 0, yc - 0.11, (0.14, 0.14, 2 * (RAMP_IN - 0.16) * math.sin(math.radians(15)) + 0.1), 3)
    # Ventanas: alfeizar de piedra saliente, jambas y dintel de madera (adentro).
    for f in range(FLOORS):
        for pass_, segs in ((0, WINDOWS[f]), (1, SLITS)):
            for sg in segs:
                c = sg * step
                y0 = f * FLOOR_H + (WINDOW_B if pass_ == 0 else SLIT_B)
                y1 = f * FLOOR_H + (WINDOW_T if pass_ == 0 else SLIT_T)
                if not ramp_clear(c - 12, c + 12, y0 - 0.3, y1 + 0.25): continue
                face_box(b, o, c, face, (0, y0 - SILL_H / 2 + 0.01, -FRAME_CLEAR + SILL_D / 2), (half * 2 + SILL_OVER * 2, SILL_H, SILL_D), 1)
                face_box(b, o, c, face, (0, y1 + LINTEL_H / 2, -LINTEL_D / 2), (half * 2 + 0.4, LINTEL_H, LINTEL_D), 2)
                for side in (-1, 1):
                    face_box(b, o, c, face, (side * (half + 0.05), (y0 + y1) / 2, -FRAME_CLEAR / 2), (0.1, y1 - y0, FRAME_CLEAR), 2)
    return b.build("TorreRemates_despues", mats, coll)


def item_interior():
    cam = setup_world()
    common = new_collection("Comun_interior")
    build_terrain(False, common)
    build_water(common)
    t = tower_origin(False)
    interior_lights(t, common)
    interior_common(t, common)
    r = INNER
    SHOTS.extend([
        ("pb", U(t[0] + r * 0.7, t[1] + 1.7, t[2] - r * 0.3), U(t[0] - r, t[1] + 1.2, t[2] + r * 0.3), 60),
        ("p1", U(t[0] + r * 0.7, t[1] + FLOOR_H + 1.7, t[2] - r * 0.3), U(t[0] - r, t[1] + FLOOR_H + 1.2, t[2] + r * 0.3), 60),
        # Ventana de la planta baja (segmento 11) de cerca: alfeizar, dintel, zocalo y tablas.
        ("ventana", P(t, 2.4, 150, 1.6), P(t, 5.6, 205, 1.4), 60),
        # Techo de la planta baja: vigas, solera y canecillos.
        ("techo", P(t, 1.2, 80, 1.6), P(t, 5.0, 260, 4.3), 60),
        ("solera", P(t, 2.6, 240, 2.6), P(t, 5.7, 275, 4.5), 60),
        # Cortina y marco de cerca (segmento 11 de la planta baja): que el marco no atraviese barral ni paños.
        ("cortina", P(t, 4.3, 186, 2.2), P(t, 5.8, 202, 2.4), 60),
        # Piso 2 (alquimia).
        ("p2", P(t, 3.2, 320, 2 * FLOOR_H + 1.7), P(t, 5.0, 215, 2 * FLOOR_H + 1.3), 60),
    ])
    results = {}
    for after in (False, True):
        tag = "despues" if after else "antes"
        coll = new_collection("Interior_" + tag)
        tower_exterior_before(t, coll, plaster=after)
        if after:
            interior_floors_after(t, coll)
            interior_trim_after(t, coll)
            objs = [stair_after(t, coll, f) for f in range(FLOORS)]
        else:
            interior_floors(t, coll)
            interior_beams(t, coll)
            objs = [ramp_before(t, coll, f) for f in range(FLOORS)]
        results[tag] = coll
        print("INTERIOR", tag, {o.name: tris_of(o) for o in coll.objects if o.type == 'MESH' and o.name.startswith(("TorreP", "TorreR", "TorreV"))})
    if DO_RENDER:
        for tag in ("antes", "despues"):
            for k, v in results.items():
                set_visible(v, k == tag)
            render(cam, "interior", tag)
        compare("interior")
    for v in results.values():
        set_visible(v, True)


# ================================================================ item 2: escalera
def ramp_before(o, coll, f):
    """RampMesh(f) tal como esta: rampa lisa de adoquin (54 tramos), losa de 0,5 m y baranda maciza de piedra."""
    mats = [toon("StoneA_Cobble", C["StoneA"], "cobble", 2.5), toon("StoneB_Cobble", C["StoneB"], "cobble", 2.5),
            toon("StoneB90", tuple(c * 0.9 for c in C["StoneB"]), "cobble", 2.5), toon("StoneB92", tuple(c * 0.92 for c in C["StoneB"])),
            toon("StoneB85", tuple(c * 0.85 for c in C["StoneB"])), toon("WoodFloor", C["WoodFloor"])]
    b = MB()
    steps, th, rail = 54, 0.5, 0.9
    b.recalc = False          # orden de vertices literal de RampMesh: mismas caras visibles que en Unity
    for i in range(steps):
        t0, t1 = i / steps, (i + 1) / steps
        a0, a1 = RAMP_TURN * t0, RAMP_TURN * t1
        y0, y1 = f * FLOOR_H + FLOOR_H * t0 + 0.02, f * FLOOR_H + FLOOR_H * t1 + 0.02
        b.quad(P(o, RAMP_IN, a0, y0), P(o, RAMP_IN, a1, y1), P(o, RAMP_OUT, a1, y1), P(o, RAMP_OUT, a0, y0), i & 1)
        b.quad(P(o, RAMP_OUT, a0, y0 - th), P(o, RAMP_OUT, a1, y1 - th), P(o, RAMP_IN, a1, y1 - th), P(o, RAMP_IN, a0, y0 - th), 2)
        if t0 < 0.97:
            b.quad(P(o, RAMP_IN, a0, y0 - th), P(o, RAMP_IN, a0, y0 + rail), P(o, RAMP_IN, a1, y1 + rail), P(o, RAMP_IN, a1, y1 - th), 3)
            b.quad(P(o, RAMP_IN - 0.08, a1, y1 - th), P(o, RAMP_IN - 0.08, a1, y1 + rail), P(o, RAMP_IN - 0.08, a0, y0 + rail), P(o, RAMP_IN - 0.08, a0, y0 - th), 4)
            b.quad(P(o, RAMP_IN - 0.1, a0, y0 + rail), P(o, RAMP_IN - 0.1, a1, y1 + rail), P(o, RAMP_IN + 0.02, a1, y1 + rail), P(o, RAMP_IN + 0.02, a0, y0 + rail), 5)
    return b.build(f"Rampa_{f}_antes", mats, coll)


# Propuesta (#2, spec §2): constantes que se copian a TowerBuilder.
STAIR_STEPS = 28                 # escalones por piso: contrahuella 5/28 = 0,179 m, huella ~0,55 m en el medio
STAIR_SOFFIT = 0.5               # losa de abajo: igual que la rampa (0,5 m bajo la linea de la rampa)
RAIL_R, RAIL_H = RAMP_IN - 0.04, 0.9             # baranda en el mismo lugar que la de piedra (4,02..4,10): el collider no cambia
STRINGER_IN, STRINGER_OUT, STRINGER_TOP = RAIL_R - 0.08, RAIL_R + 0.08, 0.16   # zanca helicoidal de piedra bajo la baranda
STAIR_IN = STRINGER_OUT          # los escalones arrancan en la cara de la zanca
NOSE_OUT, NOSE_IN, NOSE_H = 0.035, 0.07, 0.06    # nariz de madera: vuelo, fondo y alto
BALUSTER_EVERY = 1
# Perfil torneado del balaustre: (fraccion de alto, radio m). 6 lados, 6 tramos = 72 tris.
BALUSTER_PROFILE = [(0.0, 0.042), (0.10, 0.026), (0.32, 0.022), (0.42, 0.040), (0.54, 0.022), (0.88, 0.020), (1.0, 0.034)]
BRACKET_EVERY = 4
BRACKET_TIERS = [(0.42, 0.16), (0.30, 0.14), (0.18, 0.14)]   # ménsula de piedra: (vuelo, alto) de cada hilada, de arriba abajo
BRACKET_HALF_W = 0.19


def stair_mats():
    return [toon("StoneA_Stone", C["StoneA"], "stone", 3.0), toon("StoneB_Stone", C["StoneB"], "stone", 3.0),
            toon("StoneB92_Stone", tuple(c * 0.92 for c in C["StoneB"]), "stone", 3.0),
            toon("StoneB85_Stone", tuple(c * 0.85 for c in C["StoneB"]), "stone", 3.0),
            toon("WoodFloor", C["WoodFloor"], "wood", 1.6), toon("WoodFloorB", C["WoodFloorB"], "wood", 1.6),
            toon("WoodDark", C["WoodDark"], "wood", 1.6)]


def turned(b, center, y0, y1, mi, profile=BALUSTER_PROFILE, sides=6):
    """Pieza torneada: anillos del perfil entre y0 e y1 (coordenadas de Blender: center = (x, y), alturas en z)."""
    h = y1 - y0
    for (f0, r0), (f1, r1) in zip(profile, profile[1:]):
        b.frustum(center, r0, r1, y0 + f0 * h, y0 + f1 * h, sides, mi, cap0=False, cap1=False, phase=math.pi / sides)


def stair_after(o, coll, f):
    """Escalera de caracol: escalones de piedra con nariz de madera, losa helicoidal, baranda torneada y ménsulas."""
    b = MB()
    n = STAIR_STEPS
    da = RAMP_TURN / n
    base = f * FLOOR_H

    def soff(a):
        # La losa nunca baja del cielorraso del piso de abajo (en el arranque se pega al piso, sin colgar).
        raw = base + FLOOR_H * a / RAMP_TURN + 0.02 - STAIR_SOFFIT
        return max(raw, base - FLOOR_T) if f > 0 else raw

    def tread(k):
        return base + FLOOR_H * (k + 0.5) / n + 0.02

    rm = (STAIR_IN + RAMP_OUT) / 2
    b.recalc = False          # caras de un solo lado con orientacion explicita (lo que ve Unity)
    ax, az = o[0], o[2]
    for k in range(n):
        a0, a1 = k * da, (k + 1) * da
        y = tread(k)
        lo = tread(k - 1) if k > 0 else soff(a0)
        mi = k & 1
        b.hint = 'up'
        b.quad(P(o, STAIR_IN, a0, y), P(o, STAIR_IN, a1, y), P(o, RAMP_OUT, a1, y), P(o, RAMP_OUT, a0, y), mi)        # huella
        b.hint = ('tan', -1, ax, az)
        b.quad(P(o, STAIR_IN, a0, lo), P(o, RAMP_OUT, a0, lo), P(o, RAMP_OUT, a0, y), P(o, STAIR_IN, a0, y), mi)      # contrahuella
        b.hint = 'down'
        b.quad(P(o, STRINGER_IN, a0, soff(a0)), P(o, RAMP_OUT, a0, soff(a0)), P(o, RAMP_OUT, a1, soff(a1)), P(o, STRINGER_IN, a1, soff(a1)), 3)  # losa
        # Nariz de madera: listón al frente de la huella, con un vuelo chico sobre la contrahuella.
        arc_box(b, o, STAIR_IN, RAMP_OUT - 0.02, a0 - math.degrees(NOSE_OUT / rm), a0 + math.degrees(NOSE_IN / rm),
                y - NOSE_H + 0.012, y + 0.012, 4, skip_outer=True)
        # Ménsulas de piedra contra el muro, bajo la losa.
        if k % BRACKET_EVERY == BRACKET_EVERY // 2:
            ac = (a0 + a1) / 2
            w = math.degrees(BRACKET_HALF_W / RAMP_OUT)
            top = soff(ac) + 0.04
            for depth, h in BRACKET_TIERS:
                arc_box(b, o, RAMP_OUT - depth, RAMP_OUT + 0.04, ac - w, ac + w, top - h, top, 0, skip_outer=True)
                top -= h
                w *= 0.82
    # Zanca: banda helicoidal de piedra (de la losa a 0,16 m sobre la rampa) que tapa el serrucho y lleva los balaustres.
    for i in range(n * 2):
        a0, a1 = i * da / 2, (i + 1) * da / 2
        top_cap = base + FLOOR_H       # la zanca termina al ras del piso de arriba (no asoma por el hueco)
        t0, t1 = min(ramp_y(f, a0) + 0.02 + STRINGER_TOP, top_cap), min(ramp_y(f, a1) + 0.02 + STRINGER_TOP, top_cap)
        tr = tread(int(a0 / da)) - 0.02
        b.hint = 'up'
        b.quad(P(o, STRINGER_IN, a0, t0), P(o, STRINGER_IN, a1, t1), P(o, STRINGER_OUT, a1, t1), P(o, STRINGER_OUT, a0, t0), 2)
        b.hint = ('rad', -1, ax, az)
        b.quad(P(o, STRINGER_IN, a0, soff(a0)), P(o, STRINGER_IN, a1, soff(a1)), P(o, STRINGER_IN, a1, t1), P(o, STRINGER_IN, a0, t0), 3)
        b.hint = ('rad', 1, ax, az)
        b.quad(P(o, STRINGER_OUT, a0, tr), P(o, STRINGER_OUT, a0, t0), P(o, STRINGER_OUT, a1, t1), P(o, STRINGER_OUT, a1, tr), 2)
    b.hint = ('tan', -1, ax, az)
    b.quad(P(o, STRINGER_IN, 0, soff(0)), P(o, STRINGER_IN, 0, base + 0.02 + STRINGER_TOP), P(o, STRINGER_OUT, 0, base + 0.02 + STRINGER_TOP), P(o, STRINGER_OUT, 0, soff(0)), 3)
    # Cierre de la llegada: cara de piedra en 180 grados, de la losa al nivel del piso de arriba. Tapa el hueco que se veia
    # desde abajo entre el final de la rampa y el canto del piso (y el canto abierto de la losa del piso).
    top = base + FLOOR_H
    b.hint = ('tan', 1, ax, az)
    b.quad(P(o, STRINGER_IN, RAMP_TURN, soff(RAMP_TURN)), P(o, RAMP_OUT, RAMP_TURN, soff(RAMP_TURN)),
           P(o, RAMP_OUT, RAMP_TURN, top), P(o, STRINGER_IN, RAMP_TURN, top), 3)
    b.hint = ('rad', -1, ax, az)
    b.quad(P(o, STAIR_IN, (n - 1) * da, tread(n - 1)), P(o, STAIR_IN, RAMP_TURN, tread(n - 1)),
           P(o, STAIR_IN, RAMP_TURN, top), P(o, STAIR_IN, (n - 1) * da, top), 2)
    # Baranda: balaustres torneados en cada escalon, pilares al principio y al final, pasamanos de madera.
    end_a = RAMP_TURN * 0.97
    for k in range(1, n - 1, BALUSTER_EVERY):
        a = (k + 0.5) * da
        if a > end_a - 2: break
        c = P(o, RAIL_R, a, 0)
        turned(b, (c.x, c.y), o[1] + ramp_y(f, a) + 0.02 + STRINGER_TOP, o[1] + ramp_y(f, a) + 0.02 + RAIL_H - 0.06, 5)
    for a, k in ((da * 0.5, 0), (end_a - da * 0.3, n - 1)):
        c = P(o, RAIL_R, a, 0)
        y0 = o[1] + (tread(k) if k else base + (0.05 if f == 0 else 0))
        y1 = o[1] + ramp_y(f, a) + 0.02 + RAIL_H + 0.18
        b.frustum((c.x, c.y), 0.09, 0.09, y0, y1, 4, 6, cap0=False, cap1=False, phase=math.pi / 4)      # pilar cuadrado
        b.frustum((c.x, c.y), 0.12, 0.12, y1, y1 + 0.06, 4, 6, cap0=True, cap1=True, phase=math.pi / 4)   # sombrerete
        turned(b, (c.x, c.y), y1 + 0.06, y1 + 0.24, 4, [(0, 0.03), (0.35, 0.07), (0.7, 0.06), (1.0, 0.0)], 6)  # perilla
    segs = int(end_a / (da / 2))
    for i in range(segs):
        a0, a1 = i * end_a / segs, (i + 1) * end_a / segs
        y0, y1 = ramp_y(f, a0) + 0.02 + RAIL_H, ramp_y(f, a1) + 0.02 + RAIL_H
        r0, r1 = RAIL_R - 0.065, RAIL_R + 0.065
        b.hint = 'up'
        b.quad(P(o, r0, a0, y0 + 0.03), P(o, r0, a1, y1 + 0.03), P(o, r1, a1, y1 + 0.03), P(o, r1, a0, y0 + 0.03), 4)
        b.hint = 'down'
        b.quad(P(o, r0, a0, y0 - 0.07), P(o, r1, a0, y0 - 0.07), P(o, r1, a1, y1 - 0.07), P(o, r0, a1, y1 - 0.07), 4)
        b.hint = ('rad', -1, ax, az)
        b.quad(P(o, r0, a0, y0 - 0.07), P(o, r0, a1, y1 - 0.07), P(o, r0, a1, y1 + 0.03), P(o, r0, a0, y0 + 0.03), 4)
        b.hint = ('rad', 1, ax, az)
        b.quad(P(o, r1, a0, y0 - 0.07), P(o, r1, a0, y0 + 0.03), P(o, r1, a1, y1 + 0.03), P(o, r1, a1, y1 - 0.07), 4)
    return b.build(f"Escalera_{f}_despues", stair_mats(), coll)


def stair_modules(coll):
    """FBX de referencia (origen en el piso, +Z de Unity hacia afuera): un escalon con nariz, el balaustre, el pilar y la ménsula."""
    o0 = (0.0, 0.0, 0.0)
    out = []
    da = RAMP_TURN / STAIR_STEPS
    rm = (STAIR_IN + RAMP_OUT) / 2
    # escalon centrado en angulo 90 (sobre +Z de Unity), huella a 0,179 m
    b = MB(); y = FLOOR_H / STAIR_STEPS
    a0, a1 = 90 - da / 2, 90 + da / 2
    b.quad(P(o0, STAIR_IN, a0, y), P(o0, STAIR_IN, a1, y), P(o0, RAMP_OUT, a1, y), P(o0, RAMP_OUT, a0, y), 0)
    b.quad(P(o0, STAIR_IN, a0, 0), P(o0, RAMP_OUT, a0, 0), P(o0, RAMP_OUT, a0, y), P(o0, STAIR_IN, a0, y), 0)
    arc_box(b, o0, STAIR_IN, RAMP_OUT - 0.02, a0 - math.degrees(NOSE_OUT / rm), a0 + math.degrees(NOSE_IN / rm), y - NOSE_H + 0.012, y + 0.012, 4, True)
    out.append(b.build("SM_EscalonCaracol", stair_mats(), coll))
    b = MB(); turned(b, (0, 0), 0, RAIL_H - 0.06 - STRINGER_TOP, 5); out.append(b.build("SM_Balaustre", stair_mats(), coll))
    b = MB()
    b.frustum((0, 0), 0.09, 0.09, 0, 1.1, 4, 6, False, False, math.pi / 4)
    b.frustum((0, 0), 0.12, 0.12, 1.1, 1.16, 4, 6, True, True, math.pi / 4)
    turned(b, (0, 0), 1.16, 1.34, 4, [(0, 0.03), (0.35, 0.07), (0.7, 0.06), (1.0, 0.0)], 6)
    out.append(b.build("SM_PilarBaranda", stair_mats(), coll))
    b = MB(); top, w = 0.0, math.degrees(BRACKET_HALF_W / RAMP_OUT)
    for depth, h in BRACKET_TIERS:
        arc_box(b, (0.0, 0.0, -RAMP_OUT), RAMP_OUT - depth, RAMP_OUT + 0.04, 90 - w, 90 + w, top - h, top, 0, True)
        top -= h; w *= 0.82
    out.append(b.build("SM_MensulaPiedra", stair_mats(), coll))
    return out


def item_escalera():
    cam = setup_world()
    common = new_collection("Comun_escalera")
    build_terrain(False, common)
    build_water(common)
    t = tower_origin(False)
    tower_exterior_before(t, common)
    interior_floors(t, common)
    interior_beams(t, common)
    interior_lights(t, common)
    r = INNER
    SHOTS.extend([
        # HarnessArtCapture «torre_pb» y «torre_p1».
        ("pb", U(t[0] + r * 0.7, t[1] + 1.7, t[2] - r * 0.3), U(t[0] - r, t[1] + 1.2, t[2] + r * 0.3), 60),
        ("p1", U(t[0] + r * 0.7, t[1] + FLOOR_H + 1.7, t[2] - r * 0.3), U(t[0] - r, t[1] + FLOOR_H + 1.2, t[2] + r * 0.3), 60),
        # Desde el centro de la planta baja mirando el arranque de la escalera.
        ("arranque", P(t, 1.6, 250, 1.6), P(t, 4.9, 60, 1.6), 60),
        # Subiendo, a la altura de los ojos: huellas, narices y baranda.
        ("subiendo", P(t, 4.95, 35, ramp_y(0, 35) + 1.7), P(t, 4.6, 100, ramp_y(0, 100) + 1.1), 60),
        # Union con el piso de arriba vista desde abajo (antes se veia un hueco).
        ("union", P(t, 2.2, 125, 1.5), P(t, 5.0, 178, 4.7), 60),
        ("union_frente", P(t, 2.0, 215, 1.5), P(t, 5.0, 178, 4.6), 60),
    ])
    results = {}
    for after in (False, True):
        tag = "despues" if after else "antes"
        coll = new_collection("Escalera_" + tag)
        objs = [(stair_after if after else ramp_before)(t, coll, f) for f in range(FLOORS)]
        results[tag] = (coll, objs)
        print("ESCALERA", tag, sum(tris_of(x) for x in objs), "tris (3 pisos)")
    if DO_RENDER:
        for tag in ("antes", "despues"):
            for k, v in results.items():
                set_visible(v[0], k == tag)
            render(cam, "escalera", tag)
        compare("escalera")
    for k, v in results.items():
        set_visible(v[0], True)
    mods_coll = new_collection("Modulos_escalera")
    mods = stair_modules(mods_coll)
    for m in mods:
        print("MODULO", m.name, tris_of(m), "tris")
        export_fbx([m], m.name)
    set_visible(mods_coll, False)


# ================================================================ render y comparacion
SHOTS = []      # (nombre, cam_pos, look, fov)


def render(cam, prefix, tag):
    for name, pos, look, fov in SHOTS:
        aim(cam, pos, look, fov)
        scene.render.filepath = os.path.join(OUT_PNG, f"{prefix}_{name}_{tag}.png")
        bpy.ops.render.render(write_still=True)
        print("RENDER", scene.render.filepath)


def compare(prefix):
    """Arma <prefix>_<vista>_comparar.png: antes arriba, despues abajo (con Blender, sin PIL)."""
    for name, *_ in SHOTS:
        a = os.path.join(OUT_PNG, f"{prefix}_{name}_antes.png")
        d = os.path.join(OUT_PNG, f"{prefix}_{name}_despues.png")
        if not (os.path.exists(a) and os.path.exists(d)): continue
        ia, idd = bpy.data.images.load(a), bpy.data.images.load(d)
        w, h = ia.size
        pa = np.array(ia.pixels[:]).reshape(h, w, 4)
        pd = np.array(idd.pixels[:]).reshape(h, w, 4)
        gap = np.ones((8, w, 4))
        out = np.concatenate([pd, gap, pa], 0)          # filas de abajo hacia arriba: antes queda arriba
        oi = bpy.data.images.new(f"cmp_{name}", w, out.shape[0])
        oi.pixels = out.ravel()
        oi.filepath_raw = os.path.join(OUT_PNG, f"{prefix}_{name}_comparar.png"); oi.file_format = 'PNG'
        oi.save()
        print("COMPARAR", oi.filepath_raw)


def export_fbx(objs, fname):
    if not DO_FBX: return
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.hide_set(False); o.hide_render = False
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT_FBX, fname + ".fbx"), use_selection=True, object_types={'MESH'},
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE',
                             bake_space_transform=True)
    print("FBX", fname, sum(tris_of(o) for o in objs), "tris")


def set_visible(coll, on):
    coll.hide_render = not on
    coll.hide_viewport = not on


# ================================================================ item 1: montañas
def item_montanas():
    cam = setup_world()
    to_b = tower_origin(False)
    t = to_b
    SHOTS.extend([
        # Como arte_a1c_exterior_lejos: desde el sur, alto, mirando la torre y la cresta del norte.
        ("exterior_lejos", U(t[0] + 2, t[1] + 14, t[2] - 46), U(t[0], t[1] + 11, t[2]), 60),
        # HarnessArtCapture «plaza».
        ("plaza", U(t[0] + 14, t[1] + 3, t[2] - 14), U(t[0], t[1] + 4, t[2]), 60),
        # Borde a escala real: del campo de viento hacia la ladera sureste.
        ("borde", U(26, 1.9 + float(height(np.array(26.0), np.array(-34.0), False)), -34), U(58, 24, -84), 60),
        # Desde la terraza de la torre hacia el oeste (cascada y cordon lejano).
        ("terraza", P(t, 7.3, 198, TERRACE_Y + 1.8), U(-95, 30, -40), 60),
    ])
    common = new_collection("Comun")
    build_water(common)
    protos_coll = new_collection("Prototipos")
    protos = [pine_mesh(v, protos_coll) for v in range(3)]
    set_visible(protos_coll, False)

    results = {}
    for after in (False, True):
        tag = "despues" if after else "antes"
        coll = new_collection("Valle_" + tag)
        terr = build_terrain(after, coll)
        nv = place_valley_trees(after, coll, protos)
        nm = place_mountain_pines(coll, protos) if after else 0
        to = tower_origin(after)
        tower_exterior_before(to, coll)
        extra = []
        if after:
            cord = far_range(coll)
            extra.append(cord)
        results[tag] = (coll, terr, nv, nm, extra)
        print("TERRENO", tag, tris_of(terr), "tris; pinos del valle", nv, "pinos de montaña", nm)

    if DO_RENDER:
        for tag in ("antes", "despues"):
            for k, v in results.items():
                set_visible(v[0], k == tag)
            render(cam, "montanas", tag)
        compare("montanas")

    for k, v in results.items():
        set_visible(v[0], True)
    pine_tris = tris_of(protos[0])
    a = results["despues"]
    print("PRESUPUESTO montañas: terreno", tris_of(a[1]), "| pinos de montaña", a[3], "x ~", pine_tris, "=", a[3] * pine_tris,
          "| cordon", tris_of(a[4][0]))
    # FBX: cordon lejano (centrado en el origen del valle, como lo coloca MapBuilder).
    export_fbx(a[4], "SM_CordonLejano")


ITEMS = {"montanas": item_montanas, "escalera": item_escalera, "interior": item_interior}

if __name__ == "__main__":
    todo = list(ITEMS) if ITEM == "todo" else [ITEM]
    for it in todo:
        ITEMS[it]()
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT_BLEND, "torre_entorno.blend"))
    print("LISTO")
