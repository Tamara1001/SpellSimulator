# Muebles y props de madera del rework de arte (Docs/MODELOS_PRIORIDADES.md #5-#8, ARTE_REWORK_PLAN §4 y parte B).
# Uso (sin abrir la interfaz):
#   blender.exe -b -P Tools/Blender/WHA/muebles.py -- <raiz_del_repo> [--familia=atriles,mesas,estantes,cajas,tiendas] [--sin-render]
# Salidas:
#   Assets/_Project/Art/Models/WHA/Muebles/SM_*.fbx         un FBX por mueble (jerarquía de abajo)
#   Docs/Referencias/WHA/render/muebles/<familia>_*.png      renders de revisión (antes/después, detalle, piezas)
#   Docs/Referencias/WHA/render/muebles/medidas_<familia>.txt medidas, pivots, triángulos y piezas (los relee del FBX)
#
# Jerarquía de cada FBX (convención de ARTE_REWORK_PLAN §4):
#   SM_<Mueble>            vacío raíz = pivot del mueble (el mismo que usa hoy el constructor en C#)
#     P_<pieza>            pieza separable (modo «Separar» de FISICAS F2); su origen está en el centro de su caja
#       P_<pieza>_Tinta    casco invertido de contorno (material WHA_Ink): apagarlo si se usa el pase InkOutline de StylizedLit
#     F_<tabla>_<n>        trozos pre-fracturados de la tabla principal (modo «Partir»): ocultos al importar
#     COL_<n>              cajas de colisión: las MISMAS medidas que los BoxCollider de hoy (sin render)
#     SLOT_<n>             vacíos de referencia (lienzo, botón, apoyo de objetos), sin malla
#
# Coordenadas: la geometría se escribe en coordenadas LOCALES DE UNITY (x derecha, y arriba, z adelante) y se convierte con U()
# a Blender (Unity x,y,z -> Blender -x,-z,y). Con el export (forward -Z, up Y) y el cambio de mano del importador de Unity, cada
# punto vuelve a sus coordenadas de Unity: así las medidas se copian tal cual de TowerBuilder, CanvasDesigns, MovablesSetup, etc.
# Color: atributo «Col» por esquina (sRGB) = color de la cara; alfa = id de detalle (DetailClassifier.Encode: madera 1, metal 5...).
# Materiales sin metalicidad (el latón metálico se veía gris en URP sin sondas). Los nombres llevan Wood/Brass/Iron/Cloth/Paper
# para que WhaProps.DetailFor elija el detalle correcto si se hornean al LowPolyMesh.
import bpy, bmesh, math, os, random, sys
from mathutils import Vector, Matrix

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ROOT = argv[0] if argv and not argv[0].startswith("--") else os.getcwd()
DO_RENDER = "--sin-render" not in argv
FAMILIAS = ["atriles", "mesas", "estantes", "cajas", "tiendas"]
for a in argv:
    if a.startswith("--familia="):
        FAMILIAS = [f for f in a.split("=", 1)[1].split(",") if f]
OUT_FBX = os.path.join(ROOT, "Assets", "_Project", "Art", "Models", "WHA", "Muebles")
OUT_PNG = os.path.join(ROOT, "Docs", "Referencias", "WHA", "render", "muebles")
TEX = os.path.join(ROOT, "Assets", "_Project", "Art", "Textures", "Detail")
for d in (OUT_FBX, OUT_PNG):
    os.makedirs(d, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'

INK = 0.007          # grosor del casco de contorno (m): ~2 px a 3 m en 1080p, un poco más que el Brushbuddy (0,006) por el tamaño
BEV = 0.008          # bisel de las maderas (un segmento: el rim y el contorno «agarran» los bordes)

# ---------------------------------------------------------------- color y materiales
def srgb(h):
    return tuple(int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4))

def lin(c):
    return tuple(x ** 2.2 for x in c)

# id de detalle de DetailClassifier
D_NONE, D_WOOD, D_PLASTER, D_STONE, D_CLOTH, D_METAL, D_PAPER = 0, 1, 2, 3, 4, 5, 6

def enc(i):
    return (i + 0.5) / 16.0

PAL = {}       # clave -> (nombre de material, color sRGB, id de detalle, textura de detalle para el render, escala, fuerza)

def pal(key, name, hexcol, detail, tex=None, scale=0.6, strength=1.0):
    PAL[key] = (name, srgb(hexcol), detail, tex, scale, strength)

# madera: la paleta de UI_ESTETICA (#8F6138 cálida, #5C3B24 oscura, #AD804D clara) y la cruda de la cara interna de los trozos
pal("wood", "WHA_Wood", "8F6138", D_WOOD, "wood", 0.6)
pal("wood_dark", "WHA_WoodDark", "5C3B24", D_WOOD, "wood", 0.6)
pal("wood_light", "WHA_WoodLight", "AD804D", D_WOOD, "wood", 0.5)
pal("wood_raw", "WHA_WoodRaw", "D8B98A", D_WOOD, "rawwood", 0.4)
pal("brass", "WHA_Brass", "DBA83F", D_METAL, "metal", 0.3, 0.6)
pal("iron", "WHA_Iron", "4A4744", D_METAL, "metal", 0.4)
pal("cream", "WHA_PaintCream", "F2E6C4", D_PLASTER, None)
pal("paper", "WHA_Paper", "FBF7EE", D_PAPER, "paper", 0.3)
# acentos por zona (UI_ESTETICA: un acento por zona) como pintura sobre madera
pal("teja", "WHA_PaintTeja", "B83D47", D_WOOD, "wood", 0.6, 0.5)
pal("azul", "WHA_PaintAzul", "3D66B3", D_WOOD, "wood", 0.6, 0.5)
pal("salvia", "WHA_PaintSalvia", "7E9C6E", D_WOOD, "wood", 0.6, 0.5)
pal("violeta", "WHA_PaintVioleta", "6E5A9E", D_WOOD, "wood", 0.6, 0.5)
pal("ocre", "WHA_PaintOcre", "C98A3A", D_WOOD, "wood", 0.6, 0.5)
# tela (toldos, cordel, lomos de libro)
pal("cloth_teja", "WHA_ClothTeja", "B83D47", D_CLOTH, "cloth", 0.25)
pal("cloth_cream", "WHA_ClothCream", "F2E6C4", D_CLOTH, "cloth", 0.25)
pal("cloth_azul", "WHA_ClothAzul", "3D66B3", D_CLOTH, "cloth", 0.25)
pal("cloth_salvia", "WHA_ClothSalvia", "6E8E5E", D_CLOTH, "cloth", 0.25)
pal("cloth_ocre", "WHA_ClothOcre", "C98A3A", D_CLOTH, "cloth", 0.25)
pal("cloth_violeta", "WHA_ClothVioleta", "6E5A9E", D_CLOTH, "cloth", 0.25)
pal("twine", "WHA_ClothTwine", "C8B48A", D_CLOTH, "cloth", 0.25)
pal("wicker", "WHA_WoodWicker", "C49A5C", D_WOOD, "wood", 0.3)
pal("glass", "WHA_Glass", "9EDBF2", D_NONE, None)
pal("ink", "WHA_Ink", "1E2433", D_NONE, None)
pal("ink_paint", "WHA_PaintInk", "2A1F33", D_NONE, None)     # fondo del medallón del botón (el violeta oscuro del ícono de hoy)

MATS = {}
def material(key):
    if key in MATS:
        return MATS[key]
    name, c, det, *_ = PAL[key]
    m = bpy.data.materials.new(name)
    try:
        m.use_nodes = True
    except Exception:
        pass
    b = m.node_tree.nodes.get("Principled BSDF")
    if b:
        b.inputs["Base Color"].default_value = (*c, 1)     # sRGB tal cual, como wha_props.py (Unity lo lee como color del material)
        b.inputs["Roughness"].default_value = 0.8 if key != "brass" else 0.45
        b.inputs["Metallic"].default_value = 0.0            # latón NO metálico
    m.diffuse_color = (*c, 1)
    if key == "ink":
        m.use_backface_culling = True
    MATS[key] = m
    return m

# ---------------------------------------------------------------- Unity -> Blender
def U(x, y=None, z=None):
    if y is None:
        x, y, z = x
    return Vector((-x, -z, y))

def UV3(x, y, z):
    return Vector((x, y, z))

def lerp(a, b, t):
    return a + (b - a) * t

# ---------------------------------------------------------------- piezas (bmesh) y modelos
class Piece:
    """Una pieza: geometría acumulada en un bmesh, en coordenadas de Blender, con material por cara."""
    def __init__(self, name, tint=1.0, ink=True):
        self.name, self.tint, self.ink = name, tint, ink
        self.bm = bmesh.new()
        self.keys = []

    def mi(self, key):
        if key not in self.keys:
            self.keys.append(key)
        return self.keys.index(key)

    def _merge(self, tmp, key, raw_faces=None):
        idx = self.mi(key)
        raw = self.mi("wood_raw") if raw_faces else None
        for f in tmp.faces:
            f.material_index = idx
        if raw_faces:
            for f in raw_faces:
                f.material_index = raw
        me = bpy.data.meshes.new("tmp")
        tmp.to_mesh(me)
        tmp.free()
        self.bm.from_mesh(me)
        bpy.data.meshes.remove(me)

    # caja con ejes propios: centro y ejes en coordenadas de Unity, tamaño a lo largo de cada eje
    def box(self, c, size, key, axes=None, bevel=BEV, taper=None):
        ax, ay, az = axes or (UV3(1, 0, 0), UV3(0, 1, 0), UV3(0, 0, 1))
        bx, by, bz = -U(ax), U(ay), U(az)            # el espejo en x deja la terna derecha (la caja es simétrica)
        tmp = bmesh.new()
        bmesh.ops.create_cube(tmp, size=1.0)
        for v in tmp.verts:
            x, y, z = v.co
            if taper:                                 # taper = (escala x arriba, escala z arriba): angosta hacia +y local
                k = (y + 0.5)
                x *= 1 + (taper[0] - 1) * k
                z *= 1 + (taper[1] - 1) * k
            v.co = U(c) + bx * (x * size[0]) + by * (y * size[1]) + bz * (z * size[2])
        if bevel and bevel > 0:
            bmesh.ops.bevel(tmp, geom=list(tmp.edges), offset=min(bevel, min(size) * 0.3), segments=1, affect='EDGES',
                            profile=0.5, clamp_overlap=True)
        bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces)
        self._merge(tmp, key)

    # viga entre dos puntos (Unity), sección cuadrada orientada para que una cara mire a «face»
    def beam(self, a, b, t, key, face=UV3(0, 0, 1), bevel=BEV, t2=None, taper=None):
        a, b = Vector(a), Vector(b)
        axis = b - a
        ay = axis.normalized()
        az = (Vector(face) - ay * Vector(face).dot(ay)).normalized()
        ax = ay.cross(az).normalized()
        self.box((a + b) / 2, (t, axis.length, t2 or t), key, (ax, ay, az), bevel, taper)

    # cilindro / cono entre dos puntos (Unity)
    def cyl(self, a, b, r1, key, r2=None, seg=8, cap=True, smooth_ring=False):
        A, B = U(a), U(b)
        tmp = bmesh.new()
        bmesh.ops.create_cone(tmp, cap_ends=cap, cap_tris=False, segments=seg, radius1=r1,
                              radius2=r1 if r2 is None else r2, depth=(B - A).length)
        q = (B - A).normalized().to_track_quat('Z', 'Y')
        M = Matrix.Translation((A + B) / 2) @ q.to_matrix().to_4x4()
        bmesh.ops.transform(tmp, matrix=M, verts=tmp.verts)
        bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces)
        self._merge(tmp, key)

    # anillo (toro chato) alrededor de un eje vertical de Unity
    def ring(self, c, R, r, key, seg=12, minor=4, h=None):
        tmp = bmesh.new()
        verts = []
        for i in range(seg):
            a = 2 * math.pi * i / seg
            row = []
            for j in range(minor):
                b = 2 * math.pi * j / minor + math.pi / minor
                rr = R + r * math.cos(b)
                yy = (h or r) * math.sin(b)
                row.append(tmp.verts.new(U(c[0] + rr * math.cos(a), c[1] + yy, c[2] + rr * math.sin(a))))
            verts.append(row)
        for i in range(seg):
            for j in range(minor):
                tmp.faces.new((verts[i][j], verts[(i + 1) % seg][j], verts[(i + 1) % seg][(j + 1) % minor], verts[i][(j + 1) % minor]))
        bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces)
        self._merge(tmp, key)

    # prisma: perfil 2D (en el plano de dos ejes de Unity) extruido a lo largo de un tercero
    def prism(self, origin, ex, ey, ez, profile, depth, key, bevel=0.0, raw_edges=None):
        o, ex, ey, ez = Vector(origin), Vector(ex), Vector(ey), Vector(ez)
        tmp = bmesh.new()
        n = len(profile)
        front = [tmp.verts.new(U(o + ex * x + ey * y + ez * (depth / 2))) for x, y in profile]
        back = [tmp.verts.new(U(o + ex * x + ey * y - ez * (depth / 2))) for x, y in profile]
        tmp.faces.new(front)
        tmp.faces.new(list(reversed(back)))
        raws = []
        for i in range(n):
            j = (i + 1) % n
            f = tmp.faces.new((front[i], back[i], back[j], front[j]))
            if raw_edges and i in raw_edges:
                raws.append(f)
        bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces)
        if bevel:
            edges = [e for e in tmp.edges if not any(f in raws for f in e.link_faces)]
            bmesh.ops.bevel(tmp, geom=edges, offset=bevel, segments=1, affect='EDGES', profile=0.5, clamp_overlap=True)
            raws = [f for f in tmp.faces if f.is_valid and f in raws]
        self._merge(tmp, key, raws)

    # malla libre (puntos en Unity)
    def poly(self, pts, faces, key):
        tmp = bmesh.new()
        vs = [tmp.verts.new(U(p)) for p in pts]
        for f in faces:
            tmp.faces.new([vs[i] for i in f])
        bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces)
        self._merge(tmp, key)


class Model:
    def __init__(self, name, familia):
        self.name, self.familia = name, familia
        self.pieces, self.frags, self.cols, self.slots, self.subs = [], [], [], [], []
        self.notes = []
        self.objs = []          # objetos de Blender una vez armado
        self.root = None

    def piece(self, name, tint=None, ink=True):
        p = Piece(name, tint if tint is not None else random.uniform(0.95, 1.05), ink)
        self.pieces.append(p)
        return p

    def sub(self, parent, name, ink=False):
        """Objeto hijo de una pieza (se va con ella al romperse): acentos ACC_ y el botón BTN_."""
        p = Piece(name, 1.0, ink)
        p.parent_name = parent
        self.subs.append(p)
        return p

    def frag(self, name):
        p = Piece(name, 1.0, ink=False)
        self.frags.append(p)
        return p

    def col(self, name, c, size, axes=None):
        self.cols.append((name, Vector(c), Vector(size), axes))

    def slot(self, name, c, face=UV3(0, 0, 1), up=UV3(0, 1, 0)):
        self.slots.append((name, Vector(c), Vector(face), Vector(up)))


def box_uv(bm):
    """UV por proyección de caja (1 m = 1 unidad): sirve para un atlas futuro; el detalle del juego es triplanar."""
    uv = bm.loops.layers.uv.verify()
    for f in bm.faces:
        n = f.normal
        a = max(range(3), key=lambda i: abs(n[i]))
        u_, v_ = [(1, 2), (0, 2), (0, 1)][a]
        for l in f.loops:
            l[uv].uv = (l.vert.co[u_], l.vert.co[v_])


def paint(me, keys, tint):
    ca = me.color_attributes.new("Col", 'BYTE_COLOR', 'CORNER')
    for p in me.polygons:
        key = keys[p.material_index]
        _, c, det, *_ = PAL[key]
        k = tint if det == D_WOOD else 1.0
        col = (min(1, c[0] * k), min(1, c[1] * k), min(1, c[2] * k), enc(det))
        for li in p.loop_indices:
            ca.data[li].color_srgb = col


def piece_object(p, parent, coll):
    bmesh.ops.remove_doubles(p.bm, verts=p.bm.verts, dist=1e-5)
    bmesh.ops.triangulate(p.bm, faces=p.bm.faces, quad_method='BEAUTY', ngon_method='EAR_CLIP')
    p.bm.normal_update()
    box_uv(p.bm)
    me = bpy.data.meshes.new(p.name)
    p.bm.to_mesh(me)
    for k in p.keys:
        me.materials.append(material(k))
    paint(me, p.keys, p.tint)
    o = bpy.data.objects.new(p.name, me)
    coll.objects.link(o)
    # origen en el centro de la caja de la pieza
    lo = Vector([min(v.co[i] for v in me.vertices) for i in range(3)])
    hi = Vector([max(v.co[i] for v in me.vertices) for i in range(3)])
    c = (lo + hi) / 2
    me.transform(Matrix.Translation(-c))
    o.location = c - (parent.location if parent is not None and parent.parent is not None else Vector())   # hijos de una pieza: relativo a ella
    o.parent = parent
    tris = len(me.polygons)
    ink = None
    if p.ink:
        bm = bmesh.new()
        bm.from_mesh(me)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
        bm.normal_update()
        for v in bm.verts:
            v.co += v.normal * INK
        bmesh.ops.reverse_faces(bm, faces=bm.faces)
        ime = bpy.data.meshes.new(p.name + "_Tinta")
        bm.to_mesh(ime)
        bm.free()
        ime.materials.clear()
        ime.materials.append(material("ink"))
        for poly in ime.polygons:
            poly.material_index = 0
        paint(ime, ["ink"], 1.0)
        ink = bpy.data.objects.new(p.name + "_Tinta", ime)
        coll.objects.link(ink)
        ink.parent = o
        ink.visible_shadow = False
    p.bm.free()
    return o, ink, tris


def build(model):
    coll = bpy.data.collections.new(model.name)
    scene.collection.children.link(coll)
    root = bpy.data.objects.new(model.name, None)
    root.empty_display_size = 0.2
    coll.objects.link(root)
    model.root, model.coll = root, coll
    model.body, model.inks, model.fobjs, model.colobjs = [], [], [], []
    model.tris = model.ink_tris = 0
    model.piece_tris = {}
    byname = {}
    for p in model.pieces:
        o, ink, t = piece_object(p, root, coll)
        byname[p.name] = o
        model.body.append(o)
        model.tris += t
        model.piece_tris[p.name] = t
        if ink:
            model.inks.append(ink)
            model.ink_tris += t
    model.sub_tris = {}
    for p in model.subs:
        o, ink, t = piece_object(p, byname[p.parent_name], coll)
        model.sub_objs = getattr(model, "sub_objs", []) + [o] + ([ink] if ink else [])
        model.sub_tris[p.name] = t
    model.frag_tris = {}
    for p in model.frags:
        o, _, t = piece_object(p, root, coll)
        o.hide_render = True
        model.fobjs.append(o)
        model.frag_tris[p.name] = t
    for name, c, size, axes in model.cols:
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        ax, ay, az = axes or (UV3(1, 0, 0), UV3(0, 1, 0), UV3(0, 0, 1))
        bx, by, bz = -U(ax), U(ay), U(az)
        for v in bm.verts:
            x, y, z = v.co
            v.co = bx * (x * size[0]) + by * (y * size[1]) + bz * (z * size[2])
        me = bpy.data.meshes.new(name)
        bm.to_mesh(me)
        bm.free()
        o = bpy.data.objects.new(name, me)
        coll.objects.link(o)
        o.location = U(c)
        o.parent = root
        o.hide_render = True
        o.display_type = 'WIRE'
        model.colobjs.append(o)
    for name, c, face, up in model.slots:
        e = bpy.data.objects.new(name, None)
        e.empty_display_type = 'ARROWS'
        e.empty_display_size = 0.08
        coll.objects.link(e)
        z = U(face).normalized()       # el eje z del vacío = frente en Unity
        y = U(up).normalized()
        x = y.cross(z).normalized()
        e.matrix_world = Matrix.Translation(U(c)) @ Matrix((x, y, z)).transposed().to_4x4()
        e.parent = root
    return model


# ---------------------------------------------------------------- «antes»: réplica de las cajas del C# (LowPolyMesh.Box)
class Before:
    """El modelo que genera HOY el constructor (cajas de LowPolyMesh), con lo que ya tiene en el juego desde el rework del
    2026-12-06: veta de madera (detalle triplanar) y contorno de tinta (a1c). No sale de capturas viejas."""
    def __init__(self, name):
        self.p = Piece(name, 1.0, ink=True)
        self.colors = {}

    def key(self, rgb):
        k = "old_%02x%02x%02x" % tuple(int(x * 255) for x in rgb)
        if k not in PAL:
            PAL[k] = ("Old_" + k[4:], tuple(rgb), D_WOOD, "wood", 0.6, 1.0)
        return k

    def box(self, c, size, rgb, axes=None):
        self.p.box(c, size, self.key(rgb), axes, bevel=0)

    def beam(self, a, b, t, rgb):
        # Quaternion.FromToRotation(up, eje): la sección queda como la deja Unity (sin orientar al plano)
        a, b = Vector(a), Vector(b)
        ay = (b - a).normalized()
        up = UV3(0, 1, 0)
        q = up.rotation_difference(ay)
        ax, az = q @ UV3(1, 0, 0), q @ UV3(0, 0, 1)
        self.p.box((a + b) / 2, (t, (b - a).length, t), self.key(rgb), (ax, ay, az), bevel=0)

    def cyl(self, a, b, r1, rgb, r2=None, seg=10):
        self.p.cyl(a, b, r1, self.key(rgb), r2, seg)

    def done(self):
        root = bpy.data.objects.new(self.p.name + "_root", None)
        scene.collection.objects.link(root)
        o, ink, t = piece_object(self.p, root, scene.collection)
        return root, [o] + ([ink] if ink else [])


# ================================================================ 1. ATRILES Y CABALLETES (#5)
# Estructura de CanvasDesigns.Easel, idéntica (las medidas salen del tamaño del lienzo): dos montantes inclinados adelante,
# dos patas atrás (el hechizo sale entre ellas: atrás no se agrega nada a la altura del lienzo), arriostres, travesaño arriba y
# tablero abajo (lleva el botón de invertir). Lo nuevo es solo decoración: copete tallado, remates, herrajes de latón y acento.
EASEL_COLORS = {"Wood": (0.42, 0.28, 0.18), "DarkWood": (0.3, 0.19, 0.12)}

class EaselFrame:
    def __init__(self, W, H):
        self.W, self.H = W, H
        self.canvasBottom = 0.55
        self.legHeight = H + 0.55
        self.legTop = self.legHeight + 0.05
        self.half = W * 0.5 + 0.12
        d = self.legHeight / 1.9
        self.fbz, self.ftz, self.rbz = 0.3 * d, -0.05 * d, -0.95 * d
        lean = math.atan2(self.fbz - self.ftz, self.legHeight)
        self.face = UV3(0, math.sin(lean), math.cos(lean))
        self.top = UV3(0, math.cos(lean), -math.sin(lean))
        self.topX = self.half - 0.07

    def on_plane(self, x, y):
        return UV3(x, y, self.fbz + (self.ftz - self.fbz) * y / self.legHeight)

    def front_leg(self, s, t):
        return lerp(UV3(s * self.half, 0, self.fbz), UV3(s * self.topX, self.legTop, self.ftz), t)

    def rear_leg(self, s, t):
        return lerp(UV3(s * (self.half - 0.06), 0, self.rbz), UV3(s * self.topX, self.legTop - 0.1, self.ftz - 0.04), t)

    def plane_axes(self):
        return (UV3(1, 0, 0), self.top, self.face)

    def slot_center(self):
        return self.on_plane(0, self.canvasBottom + self.H * 0.5) + self.face * 0.035

    def button(self):
        return self.on_plane(0, 0.45) + self.face * 0.03


def easel_before(W, H, name):
    f = EaselFrame(W, H)
    b = Before(name)
    Wd, Dk = EASEL_COLORS["Wood"], EASEL_COLORS["DarkWood"]
    for s in (-1, 1):
        b.beam(f.front_leg(s, 0), f.front_leg(s, 1), 0.07, Wd)
        b.beam(f.rear_leg(s, 0), f.rear_leg(s, 1), 0.07, Dk)
        b.beam(f.front_leg(s, 0.45), f.rear_leg(s, 0.45), 0.04, Dk)
    b.beam(f.rear_leg(-1, 0.3), f.rear_leg(1, 0.3), 0.04, Dk)
    b.box(f.on_plane(0, f.legHeight + 0.01), (f.half * 2, 0.08, 0.08), Dk, f.plane_axes())
    b.box(f.on_plane(0, 0.45), (f.half * 2 - 0.1, 0.22, 0.05), Dk, f.plane_axes())
    return b


# perfiles del copete (x, y) normalizados: x en [-1, 1], y en [0, 1]; se escalan por ancho y alto del copete
def crest_profile(kind, n=10):
    pts = []
    if kind == "arco":            # Taller: arco rebajado con dos volutas a los lados
        pts = [(-1, 0), (-1, 0.25), (-0.86, 0.42), (-0.7, 0.35), (-0.62, 0.5)]
        for i in range(n + 1):
            a = math.pi * (1 - i / n)
            pts.append((0.6 * math.cos(a), 0.5 + 0.5 * math.sin(a)))
        pts += [(0.62, 0.5), (0.7, 0.35), (0.86, 0.42), (1, 0.25), (1, 0)]
    elif kind == "hojas":         # Pradera: tres hojas (brote)
        pts = [(-1, 0), (-0.95, 0.2), (-0.7, 0.42), (-0.42, 0.45), (-0.3, 0.3), (-0.25, 0.62), (-0.1, 0.9), (0, 1),
               (0.1, 0.9), (0.25, 0.62), (0.3, 0.3), (0.42, 0.45), (0.7, 0.42), (0.95, 0.2), (1, 0)]
    elif kind == "sol":           # Laboratorio: medio sol escalonado (lleva el aro de latón)
        pts = [(-1, 0), (-1, 0.18), (-0.8, 0.18), (-0.8, 0.36)]
        for i in range(n + 1):
            a = math.pi * (1 - i / n)
            pts.append((0.62 * math.cos(a), 0.36 + 0.64 * math.sin(a)))
        pts += [(0.8, 0.36), (0.8, 0.18), (1, 0.18), (1, 0)]
    elif kind == "ojiva":         # Torre: arco apuntado (dos arcos de radio 1,6 que se cortan en el eje)
        R = 1.6
        cx = -1 + R                  # centro del arco izquierdo (el borde izquierdo pasa por x = -1)
        a1 = math.acos(-cx / R)      # ángulo donde el arco corta x = 0 (más de 90°: la punta queda en el eje)
        left = []
        for i in range(n + 1):
            a = math.pi - (math.pi - a1) * i / n
            left.append((cx + R * math.cos(a), R * math.sin(a)))
        top_y = left[-1][1]
        left = [(x, y / top_y) for x, y in left]
        pts = left + [(-x, y) for x, y in reversed(left[:-1])]
    elif kind == "fronton":       # Gigante: frontón ancho y bajo con escalón
        pts = [(-1, 0), (-1, 0.3), (-0.9, 0.3), (0, 1), (0.9, 0.3), (1, 0.3), (1, 0)]
    return pts

# inserto de acento (perfil interior, más chico)
def inset_profile(kind, n=8):
    if kind in ("arco", "sol"):
        pts = []
        for i in range(n + 1):
            a = math.pi * (1 - i / n)
            pts.append((0.38 * math.cos(a), 0.12 + 0.6 * math.sin(a)))
        return pts
    if kind == "hojas":
        return [(-0.1, 0.12), (-0.14, 0.5), (0, 0.8), (0.14, 0.5), (0.1, 0.12)]
    if kind == "ojiva":
        return [(-0.35, 0.1), (-0.32, 0.4), (0, 0.78), (0.32, 0.4), (0.35, 0.1)]
    return [(-0.6, 0.12), (0, 0.72), (0.6, 0.12)]

EASEL_VARIANTS = {
    # clave: (rótulo, zona, madera montantes, madera patas, acento, copete, remate, tamaños (ancho, alto del lienzo) a exportar)
    "Taller": ("Atril del taller", "Bazar del Archivo (Easel_Field)", "wood", "wood_dark", "teja", "arco", "bola", [(1.0, 1.4)]),
    "Pradera": ("Atril de la pradera", "Zonas de práctica (Easel_<id>, Easel_<id>_Big)", "wood_light", "wood", "salvia", "hojas",
                "bellota", [(1.0, 1.4), (1.4, 1.6)]),
    "Lab": ("Atril del laboratorio", "Laboratorio de agua (Easel_WaterLab)", "wood_dark", "wood_dark", "azul", "sol", "laton", [(1.0, 1.0)]),
    "Torre": ("Caballete de la torre", "Tutorial de la torre (Easel_Earth, Easel_Door)", "wood", "wood_dark", "violeta", "ojiva", "punta",
              [(0.9, 1.2)]),
    "Gigante": ("Caballete gigante", "Taller del bazar (Easel_GiantCanvas_Field)", "wood", "wood_dark", "ocre", "fronton", "tapa",
                [(3.0, 2.2)]),
}
EASEL_KIND = {"Taller": "Atril", "Pradera": "Atril", "Lab": "Atril", "Torre": "Caballete", "Gigante": "Caballete"}

def finial(p, top, along, kind, accent, wood):
    """Remate sobre el extremo superior de un montante (sobresale del travesaño, lejos del lienzo). Sin color de acento:
    el acento marca solo el lado hacia el que dispara el atril."""
    a = Vector(top)
    d = Vector(along).normalized()
    if kind == "bola":
        p.cyl(a, a + d * 0.07, 0.034, wood, 0.012, seg=6)
    elif kind == "bellota":
        p.cyl(a, a + d * 0.02, 0.026, "brass", 0.036, seg=6)
        p.cyl(a + d * 0.02, a + d * 0.07, 0.036, wood, 0.006, seg=6)
    elif kind == "laton":
        p.cyl(a, a + d * 0.06, 0.036, "brass", 0.01, seg=6)
    elif kind == "punta":
        p.cyl(a, a + d * 0.11, 0.034, "brass", 0.0, seg=6)
    else:  # tapa
        p.cyl(a, a + d * 0.03, 0.042, "brass", 0.042, seg=6)


def reverse_medallion(m, f, parent):
    """Botón de invertir el sentido de disparo: medallón de latón con dos flechas circulares en relieve (como el ícono de hoy,
    EaselReverseIcon), en el lugar exacto del botón (CanvasDesigns.ReverseButton: centro del tablero, face * 0,03)."""
    face, top, X = f.face, f.top, UV3(1, 0, 0)
    c = f.on_plane(0, 0.45)
    p = m.sub(parent, "BTN_Invertir", ink=True)
    p.cyl(c + face * 0.024, c + face * 0.034, 0.085, "brass", seg=10)            # disco de latón (apoya en la cara del tablero)
    p.cyl(c + face * 0.034, c + face * 0.037, 0.07, "ink_paint", seg=10)       # fondo oscuro (violeta tinta, como el ícono)
    r, w = 0.045, 0.014
    for start in (25.0, 205.0):                                                # dos arcos de 120° en sentido antihorario
        n = 3
        outer, inner = [], []
        for i in range(n + 1):
            ang = math.radians(start + 105.0 * i / n)
            outer.append((math.cos(ang) * (r + w / 2), math.sin(ang) * (r + w / 2)))
            inner.append((math.cos(ang) * (r - w / 2), math.sin(ang) * (r - w / 2)))
        p.prism(c + face * 0.039, X, top, face, outer + list(reversed(inner)), 0.004, "brass")
        e = math.radians(start + 105.0)
        tang = (-math.sin(e), math.cos(e))
        rad = (math.cos(e), math.sin(e))
        base_c = (rad[0] * r, rad[1] * r)
        tip = (base_c[0] + tang[0] * 0.026, base_c[1] + tang[1] * 0.026)
        head = [(base_c[0] + rad[0] * 0.018, base_c[1] + rad[1] * 0.018), tip, (base_c[0] - rad[0] * 0.018, base_c[1] - rad[1] * 0.018)]
        p.prism(c + face * 0.039, X, top, face, head, 0.004, "brass")


def easel_model(variant, W, H):
    label, zone, wood, dark, accent, crest, fin, _ = EASEL_VARIANTS[variant]
    kind = EASEL_KIND[variant]
    name = f"SM_{kind}_{variant}_{int(round(W * 100))}x{int(round(H * 100))}"
    m = Model(name, "atriles")
    m.label, m.zone, m.size = label, zone, (W, H)
    f = EaselFrame(W, H)
    face, top = f.face, f.top
    rnd = random.Random(hash(name) & 0xffff)

    # montantes delanteros: misma sección 0,07 (la cara de adelante sostiene el lienzo), regatón de latón y remate
    for s, side in ((-1, "L"), (1, "R")):
        p = m.piece(f"P_Montante{side}")
        a, b = f.front_leg(s, 0), f.front_leg(s, 1)
        p.beam(a, b, 0.07, wood, face=face)
        axis = (b - a).normalized()
        p.beam(a, a + axis * 0.06, 0.082, "brass", face=face, bevel=0)            # regatón
        finial(p, b, axis, fin, accent, wood)
        # tallado: dos ranuras pintadas con el acento, a la altura del tablero (no tocan el lienzo). Un juego adelante y otro atrás:
        # el código prende solo el del lado hacia el que dispara el atril (ACC_Frente_* / ACC_Atras_*)
        for lado, sg in (("Frente", 1), ("Atras", -1)):
            acc = m.sub(f"P_Montante{side}", f"ACC_{lado}_Montante{side}")
            for t0 in (0.16, 0.2):
                c = lerp(a, b, t0) + face * (0.0345 * sg)
                acc.box(c, (0.05, 0.012, 0.003), accent, (axis.cross(face).normalized() * -1, axis, face), bevel=0)
    # patas traseras
    for s, side in ((-1, "L"), (1, "R")):
        p = m.piece(f"P_Pata{side}")
        a, b = f.rear_leg(s, 0), f.rear_leg(s, 1)
        back = (UV3(0, 0, -1) - (b - a).normalized() * UV3(0, 0, -1).dot((b - a).normalized())).normalized()
        p.beam(a, b, 0.07, dark, face=back)
        axis = (b - a).normalized()
        p.beam(a, a + axis * 0.06, 0.082, "brass", face=back, bevel=0)
    # arriostres laterales con pernos de latón por fuera
    for s, side in ((-1, "L"), (1, "R")):
        p = m.piece(f"P_Arriostre{side}")
        a, b = f.front_leg(s, 0.45), f.rear_leg(s, 0.45)
        p.beam(a, b, 0.04, dark, face=UV3(1, 0, 0), bevel=0)
        for e in (a, b):
            out = e + UV3(s * 0.035, 0, 0)
            p.box(out + UV3(s * 0.005, 0, 0), (0.01, 0.026, 0.026), "brass", bevel=0)
    p = m.piece("P_ArriostreTrasero")
    p.beam(f.rear_leg(-1, 0.3), f.rear_leg(1, 0.3), 0.04, dark, face=UV3(0, 0, -1), bevel=0)

    # travesaño de arriba + copete tallado (arriba del lienzo, retirado 1 cm hacia atrás) + inserto de acento
    p = m.piece("P_Travesano")
    ctr = f.on_plane(0, f.legHeight + 0.01)
    p.box(ctr, (f.half * 2, 0.08, 0.08), dark, f.plane_axes())
    for s in (-1, 1):   # tapas de latón en las puntas
        p.box(ctr + UV3(s * (f.half + 0.004), 0, 0), (0.012, 0.086, 0.086), "brass", f.plane_axes(), bevel=0)
    cw = min(0.32 + W * 0.28, 1.25)            # medio ancho del copete
    ch = min(0.12 + W * 0.06, 0.32)            # alto del copete
    base = f.on_plane(0, f.legHeight + 0.05) - face * 0.012
    prof = [(x * cw, y * ch) for x, y in crest_profile(crest)]
    p.prism(base, UV3(1, 0, 0), top, face, prof, 0.03, wood)
    ins = [(x * cw, y * ch) for x, y in inset_profile(crest)]
    for lado, sg in (("Frente", 1), ("Atras", -1)):
        acc = m.sub("P_Travesano", f"ACC_{lado}_Copete")
        acc.prism(base + face * (0.017 * sg), UV3(1, 0, 0), top, face, ins, 0.006, accent)
    if crest == "sol":       # aro de latón alrededor del inserto
        c0 = base + top * (ch * 0.36) + face * 0.019
        pts, n = [], 8
        for i in range(n + 1):
            a_ = math.pi * i / n
            pts.append((math.cos(a_) * cw * 0.5, math.sin(a_) * ch * 0.62))
        inner = [(x * 0.82, y * 0.82) for x, y in reversed(pts)]
        p.prism(c0, UV3(1, 0, 0), top, face, pts + inner, 0.008, "brass")
    if crest == "fronton":   # tres tachas de latón
        for x in (-0.5, 0, 0.5):
            c0 = base + top * (ch * (0.32 if x else 0.5)) + UV3(x * cw, 0, 0) + face * 0.016
            p.cyl(c0, c0 + face * 0.012, 0.03, "brass", seg=6)

    # tablero de abajo (lleva el botón al centro de la cara de adelante): tabla + moldura de acento arriba + esquineros de latón
    p = m.piece("P_Tablero")
    bw = f.half * 2 - 0.1
    bc = f.on_plane(0, 0.45)
    p.box(bc - top * 0.015, (bw, 0.19, 0.05), dark, f.plane_axes())
    p.box(bc + top * 0.095, (bw + 0.02, 0.03, 0.056), wood, f.plane_axes(), bevel=0.005)
    for s in (-1, 1):
        p.box(bc + UV3(s * (bw / 2 - 0.04), 0, 0) + top * -0.07 + face * 0.027, (0.05, 0.05, 0.004), "brass", f.plane_axes(), bevel=0)
    for lado, sg in (("Frente", 1), ("Atras", -1)):
        acc = m.sub("P_Tablero", f"ACC_{lado}_Moldura")
        acc.box(bc + top * 0.095 + face * (0.03 * sg), (bw + 0.02, 0.024, 0.004), accent, f.plane_axes(), bevel=0)
    reverse_medallion(m, f, "P_Tablero")
    # trozos del tablero (modo «Partir»)
    fracture_slab(m, "F_Tablero", bc, f.plane_axes(), (bw, 0.22, 0.05), max(2, min(4, int(bw / 0.45) + 1)), dark, rnd)

    # colisión: la misma que CanvasDesigns.Easel (cuatro patas y el tablero)
    for s, side in ((-1, "L"), (1, "R")):
        for leg, fn in (("F", f.front_leg), ("R", f.rear_leg)):
            a, b = fn(s, 0), fn(s, 1)
            ay = (b - a).normalized()
            q = UV3(0, 1, 0).rotation_difference(ay)
            m.col(f"COL_Pata{leg}{side}", (a + b) / 2, (0.07, (b - a).length, 0.07), (q @ UV3(1, 0, 0), ay, q @ UV3(0, 0, 1)))
    m.col("COL_Tablero", bc, (bw, 0.22, 0.05), f.plane_axes())
    m.slot("SLOT_Lienzo", f.slot_center(), face, top)
    m.slot("SLOT_Boton", f.button(), face, top)
    m.notes.append(f"lienzo {W:.2f} x {H:.2f} m; centro del slot {tuple(round(v, 3) for v in f.slot_center())}; "
                   f"botón {tuple(round(v, 3) for v in f.button())}; alto total {f.legTop + ch:.2f} m con copete")
    return m


def fracture_slab(m, prefix, c, axes, size, n, key, rnd):
    """Parte una tabla (caja) en n trozos a lo largo de su eje mayor, con cortes en zigzag; las caras del corte son madera cruda."""
    ax, ay, az = [Vector(v) for v in axes]
    sx, sy, sz = size
    # eje largo en el plano: x (ancho) o z (fondo) según cuál sea mayor; el grosor es el menor de los tres
    dims = [(sx, ax), (sy, ay), (sz, az)]
    order = sorted(range(3), key=lambda i: dims[i][0])
    thick_i, cross_i, long_i = order[0], order[1], order[2]
    L, eL = dims[long_i]
    Cw, eC = dims[cross_i]
    T, eT = dims[thick_i]
    cuts = [-L / 2]
    for i in range(1, n):
        cuts.append(-L / 2 + L * i / n + rnd.uniform(-0.08, 0.08) * L / n)
    cuts.append(L / 2)
    lines = []
    for i, u in enumerate(cuts):
        if i in (0, len(cuts) - 1):
            lines.append([(u, -Cw / 2), (u, Cw / 2)])
        else:
            k = 3
            lines.append([(u + (rnd.uniform(-0.05, 0.05) * L / n if 0 < j < k else 0) + (0.025 if j % 2 else -0.025),
                           -Cw / 2 + Cw * j / k) for j in range(k + 1)])
    for i in range(n):
        left, right = lines[i], lines[i + 1]
        prof = list(left) + list(reversed(right))
        # índices de lados del corte (crudos): los de la línea izquierda (si no es borde) y los de la derecha
        nl = len(left)
        raw = set()
        if i > 0:
            raw |= set(range(0, nl - 1))
        if i < n - 1:
            raw |= set(range(nl, nl + len(right) - 1))
        prof_pts = prof
        # perfil en sentido antihorario visto desde +eT
        area = sum(prof_pts[j][0] * prof_pts[(j + 1) % len(prof_pts)][1] - prof_pts[(j + 1) % len(prof_pts)][0] * prof_pts[j][1]
                   for j in range(len(prof_pts)))
        if area < 0:
            pass
        fp = m.frag(f"{prefix}_{i + 1}")
        fp.prism(c, eL, eC, eT, prof_pts, T, key, bevel=0.0, raw_edges=raw)


# ================================================================ renders
def toon_material(key, use_detail=True):
    name, c, det, tex, scale, strength = PAL[key]
    m = bpy.data.materials.new("R_" + name + ("" if use_detail else "_flat"))
    try:
        m.use_nodes = True
    except Exception:
        pass
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    if key == "ink":
        e = nt.nodes.new("ShaderNodeEmission")
        e.inputs["Color"].default_value = (*lin(c), 1)
        nt.links.new(e.outputs[0], out.inputs["Surface"])
        m.use_backface_culling = True
        return m
    attr = nt.nodes.new("ShaderNodeVertexColor")
    attr.layer_name = "Col"
    col = attr.outputs["Color"]
    if use_detail and tex:
        img = bpy.data.images.get("tex_detail_" + tex) or bpy.data.images.load(os.path.join(TEX, f"tex_detail_{tex}.png"))
        img.name = "tex_detail_" + tex
        img.colorspace_settings.name = "Non-Color"
        geo = nt.nodes.new("ShaderNodeNewGeometry")
        mp = nt.nodes.new("ShaderNodeMapping")
        mp.inputs["Scale"].default_value = (1 / scale,) * 3
        nt.links.new(geo.outputs["Position"], mp.inputs["Vector"])
        t = nt.nodes.new("ShaderNodeTexImage")
        t.image = img
        t.projection = 'BOX'
        t.projection_blend = 0.3
        nt.links.new(mp.outputs["Vector"], t.inputs["Vector"])
        mx = nt.nodes.new("ShaderNodeMix")
        mx.data_type = 'RGBA'
        mx.blend_type = 'MULTIPLY'
        mx.inputs[0].default_value = strength
        nt.links.new(col, mx.inputs[6])
        nt.links.new(t.outputs["Color"], mx.inputs[7])
        col = mx.outputs[2]
    diff = nt.nodes.new("ShaderNodeBsdfDiffuse")
    s2r = nt.nodes.new("ShaderNodeShaderToRGB")
    nt.links.new(diff.outputs["BSDF"], s2r.inputs["Shader"])
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.interpolation = 'CONSTANT'
    e = ramp.color_ramp.elements
    e[0].position, e[0].color = 0.0, (0, 0, 0, 1)
    e[1].position, e[1].color = 0.30, (1, 1, 1, 1)
    mid = e.new(0.08)
    mid.color = (0.5, 0.5, 0.5, 1)
    nt.links.new(s2r.outputs["Color"], ramp.inputs["Fac"])
    sh = nt.nodes.new("ShaderNodeMix"); sh.data_type = 'RGBA'; sh.blend_type = 'MULTIPLY'; sh.inputs[0].default_value = 1.0
    nt.links.new(col, sh.inputs[6]); sh.inputs[7].default_value = (*lin(srgb("8A7FB0")), 1)
    wm = nt.nodes.new("ShaderNodeMix"); wm.data_type = 'RGBA'; wm.blend_type = 'MULTIPLY'; wm.inputs[0].default_value = 0.55 if use_detail else 0.0
    nt.links.new(col, wm.inputs[6]); nt.links.new(s2r.outputs["Color"], wm.inputs[7])
    band = nt.nodes.new("ShaderNodeMix"); band.data_type = 'RGBA'
    nt.links.new(ramp.outputs["Color"], band.inputs[0])
    nt.links.new(sh.outputs[2], band.inputs[6]); nt.links.new(wm.outputs[2], band.inputs[7])
    em = nt.nodes.new("ShaderNodeEmission")
    nt.links.new(band.outputs[2], em.inputs["Color"])
    nt.links.new(em.outputs[0], out.inputs["Surface"])
    return m

RMATS = {}
def to_render_materials(objs, detail=True):
    for o in objs:
        if o.type != 'MESH':
            continue
        for i, mm in enumerate(o.data.materials):
            key = next((k for k, v in PAL.items() if v[0] == mm.name or ("Old_" + k[4:]) == mm.name), None)
            if key is None:
                continue
            rk = (key, detail)
            if rk not in RMATS:
                RMATS[rk] = toon_material(key, detail)
            o.data.materials[i] = RMATS[rk]


_render_ready = False
def render_setup():
    global _render_ready, cam, sun
    if _render_ready:
        return
    _render_ready = True
    for eng in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT"):
        try:
            scene.render.engine = eng
            break
        except Exception:
            continue
    scene.render.resolution_x, scene.render.resolution_y = 1600, 1000
    try:
        scene.eevee.taa_render_samples = 32
    except Exception:
        pass
    try:
        scene.view_settings.view_transform = 'Standard'
    except Exception:
        pass
    world = bpy.data.worlds.new("W"); scene.world = world
    try:
        world.use_nodes = True
    except Exception:
        pass
    bg = world.node_tree.nodes["Background"]
    bg.inputs[0].default_value = (*lin(srgb("A496B4")), 1); bg.inputs[1].default_value = 0.7
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", 'SUN')); scene.collection.objects.link(sun)
    sun.rotation_euler = (math.radians(50), 0, math.radians(-35)); sun.data.angle = math.radians(3)
    sun.data.color = lin(srgb("FFCC85")); sun.data.energy = 3.8
    # piso de tablones y pared de revoque (el rincón de taller del look elegido)
    fl = Piece("R_Floor", 1.0, ink=False)
    PAL["r_floor"] = ("R_FloorMat", srgb("9C7A55"), D_WOOD, "planks", 2.4, 1.0)
    PAL["r_wall"] = ("R_WallMat", srgb("F2E6C4"), D_PLASTER, "plaster", 2.0, 1.0)
    fl.box(UV3(0, -0.05, 0), (40, 0.1, 40), "r_floor", bevel=0)
    wl = Piece("R_Wall", 1.0, ink=False)
    wl.box(UV3(0, 3, -4.2), (40, 6, 0.2), "r_wall", bevel=0)
    for pc in (fl, wl):
        o, _, _ = piece_object(pc, None, scene.collection)
        to_render_materials([o])
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); scene.collection.objects.link(cam); scene.camera = cam


def label(text, at_u, size=0.2):
    bpy.ops.object.text_add(location=U(at_u))
    t = bpy.context.active_object
    t.data.body = text; t.data.size = size; t.data.extrude = 0.002; t.data.align_x = 'CENTER'
    t.rotation_euler = (0, 0, 0)
    if "r_txt" not in PAL:
        PAL["r_txt"] = ("R_Txt", srgb("1E2433"), D_NONE, None, 1, 0)
    t.data.materials.append(toon_material("ink"))
    return t


def place(objs_root, x, z=0.0, yaw=0.0):
    objs_root.location = U(x, 0, z)
    objs_root.rotation_euler = (0, 0, math.radians(yaw))


def shot(name, loc_u, target_u, lens, visible):
    for o in bpy.data.objects:
        if o.type in ('MESH', 'FONT') and not o.name.startswith("R_"):
            o.hide_render = o not in visible
    cam.location = U(loc_u); cam.data.lens = lens
    cam.rotation_euler = (U(target_u) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = os.path.join(OUT_PNG, name + ".png")
    bpy.ops.render.render(write_still=True)
    print("RENDER", name)


def visible_of(model, inks=True, frags=False, lado="Frente"):
    """Lo que se ve: cuerpo, cascos y los hijos (botón y acentos del lado activo: Frente = dispara hacia quien dibuja)."""
    otro = "Atras" if lado == "Frente" else "Frente"
    subs = [o for o in getattr(model, "sub_objs", []) if not o.name.startswith(f"ACC_{otro}")]
    v = list(model.body) + (model.inks if inks else []) + (model.fobjs if frags else []) + subs
    return v


def exploded(model, k=0.35, use_frags=True, frag_piece="P_Tablero"):
    """Copia separada de las piezas (para el render de piezas): cada una se aleja del centro del mueble."""
    out = []
    c = sum((o.matrix_world.translation for o in model.body), Vector()) / max(1, len(model.body))
    for o in model.body + (model.fobjs if use_frags else []):
        if use_frags and o.name.split("~")[0].split(".")[0] == frag_piece:
            continue
        cp = o.copy(); cp.data = o.data.copy(); scene.collection.objects.link(cp)
        cp.parent = None
        cp.matrix_world = o.matrix_world.copy()
        d = o.matrix_world.translation - c
        if o in model.fobjs:
            d = d * 0.6 + Vector((0, 0, -0.15))
        cp.location = o.matrix_world.translation + d * k
        cp.hide_render = False
        out.append(cp)
        bpy.context.view_layer.update()
        inv = o.matrix_world.inverted()
        for ch in o.children_recursive:
            if ch.name.startswith("ACC_Atras"):
                continue
            ci = ch.copy(); ci.data = ch.data; scene.collection.objects.link(ci)
            ci.parent = None
            ci.matrix_world = cp.matrix_world @ (inv @ ch.matrix_world)
            out.append(ci)
    return out


# ================================================================ export + verificación
def set_aside(model):
    """Después de exportar, los objetos del mueble se renombran (nombre~mueble) para que el próximo FBX lleve los nombres limpios
    (en Blender los nombres son globales: si no, el segundo atril saldría con «P_MontanteL.001»)."""
    for o in [model.root] + list(model.root.children_recursive):
        o.name = o.name + "~" + model.name


def export(model):
    bpy.ops.object.select_all(action='DESELECT')
    objs = [model.root] + [o for o in model.root.children_recursive]
    for o in objs:
        o.hide_set(False)
        o.select_set(True)
    bpy.context.view_layer.objects.active = model.root
    path = os.path.join(OUT_FBX, model.name + ".fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'EMPTY', 'MESH'},
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                             mesh_smooth_type='FACE', use_mesh_modifiers=True, bake_space_transform=True,
                             colors_type='SRGB', add_leaf_bones=False, use_tspace=False)
    return path


def verify(model, path):
    """Reimporta el FBX en una escena aparte y mide (lo mismo que verá Unity con escala de archivo 1)."""
    tmp = bpy.data.scenes.new("verif")
    win_scene = bpy.context.window.scene if bpy.context.window else None
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    meshes = [o for o in new if o.type == 'MESH' and not o.name.startswith("COL_") and "_Tinta" not in o.name and not o.name.startswith("F_")]
    pts = [o.matrix_world @ v.co for o in meshes for v in o.data.vertices]
    lo = Vector([min(p[i] for p in pts) for i in range(3)])
    hi = Vector([max(p[i] for p in pts) for i in range(3)])
    # de vuelta a Unity: x = -bx, y = bz, z = -by
    size = (hi.x - lo.x, hi.z - lo.z, hi.y - lo.y)
    umin = (-hi.x, lo.z, -hi.y)
    umax = (-lo.x, hi.z, -lo.y)
    names = sorted(o.name.split(".")[0] for o in new)
    for o in new:
        bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.scenes.remove(tmp)
    return size, umin, umax, names


def report(models, familia):
    lines = [f"# Medidas de la familia «{familia}» (releídas del FBX; coordenadas de Unity, metros; pivot = origen del FBX)", ""]
    for m in models:
        size, lo, hi, names = m.verif
        lines.append(f"## {m.name}" + (f" — {m.label}" if getattr(m, 'label', None) else ""))
        lines.append(f"tamaño {size[0]:.3f} x {size[1]:.3f} x {size[2]:.3f}  min ({lo[0]:+.3f}, {lo[1]:+.3f}, {lo[2]:+.3f})  "
                     f"max ({hi[0]:+.3f}, {hi[1]:+.3f}, {hi[2]:+.3f})")
        lines.append(f"triángulos: cuerpo {m.tris}, contorno {m.ink_tris}; piezas P_ {len(m.pieces)}, trozos F_ {len(m.frags)} "
                     f"(máx. {max(m.frag_tris.values()) if m.frag_tris else 0} tris), COL_ {len(m.cols)}")
        lines.append("piezas: " + ", ".join(f"{k} {v}" for k, v in m.piece_tris.items()))
        if m.sub_tris:
            vis = m.tris + sum(v for k, v in m.sub_tris.items() if not k.startswith("ACC_Atras"))
            lines.append(f"hijos (ACC_/BTN_): " + ", ".join(f"{k} {v}" for k, v in m.sub_tris.items()) +
                         f"; visibles a la vez (cuerpo + botón + un juego de acentos): {vis}")
        for name, c, s, axes in m.cols:
            lines.append(f"  {name}: centro ({c.x:+.3f}, {c.y:+.3f}, {c.z:+.3f}) tamaño ({s.x:.3f}, {s.y:.3f}, {s.z:.3f})" +
                         (" (girado)" if axes else ""))
        for name, c, face, up in m.slots:
            lines.append(f"  {name}: ({c.x:+.3f}, {c.y:+.3f}, {c.z:+.3f})")
        for n in m.notes:
            lines.append("  " + n)
        lines.append("")
    with open(os.path.join(OUT_PNG, f"medidas_{familia}.txt"), "w", encoding="utf-8") as fh:
        fh.write("\n".join(lines))
    print("\n".join(lines))


# ================================================================ familias
def familia_atriles():
    models = []
    for v, spec in EASEL_VARIANTS.items():
        for W, H in spec[7]:
            m = build(easel_model(v, W, H))
            m.verif = verify(m, export(m))
            set_aside(m)
            models.append(m)
    report(models, "atriles")
    if not DO_RENDER:
        return
    render_setup()
    for m in models:
        to_render_materials(m.body + m.inks + m.fobjs + getattr(m, "sub_objs", []))
    # antes / después: el caballete de hoy (1,0 x 1,4) y los cinco nuevos, de 3/4 desde la altura de los ojos
    old_root, old = easel_before(1.0, 1.4, "Antes_Easel").done()
    to_render_materials(old)
    row = [m for m in models if m.name in ("SM_Atril_Taller_100x140", "SM_Atril_Pradera_100x140", "SM_Atril_Lab_100x100",
                                            "SM_Caballete_Torre_90x120")]
    xs = [3.0, 1.5, 0.0, -1.5, -3.0]      # x de Unity: +x queda a la izquierda de la imagen (vista de frente)
    def canvas(root, W, H):
        f = EaselFrame(W, H)
        pc = Piece("Vista_Lienzo", 1.0, ink=False)
        pc.box(f.slot_center(), (W, H, 0.012), "paper", f.plane_axes(), bevel=0)
        o, _, _ = piece_object(pc, root, scene.collection)
        to_render_materials([o])
        return o
    place(old_root, xs[0], 0, 0)
    vis = list(old) + [canvas(old_root, 1.0, 1.4)]
    labels = [label("antes", UV3(xs[0], 0.02, 1.0))]
    for m, x in zip(row, xs[1:]):
        place(m.root, x, 0, 0)
        vis += visible_of(m) + [canvas(m.root, *m.size)]
        labels.append(label(m.label.replace("Atril del ", "").replace("Atril de la ", "").replace("Caballete de la ", ""),
                            UV3(x, 0.02, 1.0)))
    shot("atriles_antes_despues", UV3(-2.2, 1.65, 6.6), UV3(0.0, 1.05, 0), 30, vis + labels)
    for t in labels:
        t.hide_render = True
    # gigante al lado de uno normal y de un jugador de 1,75 m
    g = next(m for m in models if "Gigante" in m.name)
    big = next(m for m in models if m.name == "SM_Atril_Pradera_140x160")
    place(g.root, 0.6, 0, 0); place(big.root, -2.3, 0, 0)
    pl = Piece("Vista_Jugador", 1.0, ink=False); PAL["r_player"] = ("R_Player", srgb("545C7A"), D_NONE, None, 1, 0)
    pl.cyl(UV3(-3.6, 0, 0.3), UV3(-3.6, 1.75, 0.3), 0.2, "r_player", seg=16)
    po, _, _ = piece_object(pl, None, scene.collection); to_render_materials([po], False)
    shot("atriles_gigante_y_grande", UV3(-2.5, 1.7, 8.2), UV3(-0.6, 1.3, 0), 30, visible_of(g) + visible_of(big) + [po])
    po.hide_render = True
    # detalle: copete, remates y tablero de dos atriles
    for m in row:
        place(m.root, 50, 0, 0)
    a, b = row[0], row[2]
    place(a.root, -0.75, 0, 0); place(b.root, 0.75, 0, 0)
    shot("atriles_detalle_copete", UV3(-0.2, 2.05, 2.2), UV3(0, 1.85, 0), 40, visible_of(a) + visible_of(b))
    shot("atriles_detalle_tablero", UV3(0.5, 0.95, 1.8), UV3(0, 0.55, 0.2), 38, visible_of(a) + visible_of(b))
    # sentido de disparo: el mismo atril normal (dispara hacia quien dibuja: acento adelante) e invertido (acento atrás),
    # con una flecha que marca por dónde sale el hechizo; vistos de adelante y de atrás
    place(a.root, 50, 0, 0); place(b.root, 50, 0, 0)
    inv = build(easel_model("Taller", 1.0, 1.4))
    to_render_materials(inv.body + inv.inks + inv.sub_objs)
    place(a.root, 0.85, 0, 0); place(inv.root, -0.85, 0, 0)
    PAL["r_arrow"] = ("R_Arrow", srgb("F2C14E"), D_NONE, None, 1, 0)
    arrows = []
    for x, sg in ((0.85, 1), (-0.85, -1)):
        # flecha en el piso, del lado por el que sale el hechizo (adelante = hacia quien dibuja)
        ap = Piece("Vista_Flecha", 1.0, ink=False)
        z0 = 0.45 if sg > 0 else -1.05
        st, en = UV3(x, 0.03, z0), UV3(x, 0.03, z0 + 0.55 * sg)
        ap.box((st + en) / 2, (0.07, 0.02, 0.55), "r_arrow", bevel=0)
        ap.poly([en + UV3(-0.14, 0, 0), en + UV3(0.14, 0, 0), en + UV3(0, 0, 0.22 * sg),
                 en + UV3(-0.14, 0.02, 0), en + UV3(0.14, 0.02, 0), en + UV3(0, 0.02, 0.22 * sg)],
                [(0, 1, 2), (3, 5, 4), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)], "r_arrow")
        ao, _, _ = piece_object(ap, None, scene.collection); to_render_materials([ao], False)
        arrows.append(ao)
    cvs = [canvas(a.root, 1.0, 1.4), canvas(inv.root, 1.0, 1.4)]
    lab = [label("normal", UV3(0.85, 0.02, 1.55)), label("invertido", UV3(-0.85, 0.02, 1.55))]
    both = visible_of(a) + visible_of(inv, lado="Atras") + cvs + arrows
    shot("atriles_sentido_frente", UV3(-1.6, 1.7, 4.6), UV3(0, 1.0, 0), 32, both + lab)
    for t in lab:
        t.rotation_euler = (0, 0, math.radians(180))
    wall = bpy.data.objects.get("R_Wall")
    wall.hide_render = True
    shot("atriles_sentido_atras", UV3(1.8, 1.8, -4.6), UV3(0, 0.9, -0.3), 32, both)
    wall.hide_render = False
    for o in arrows + lab + cvs:
        o.hide_render = True
    place(inv.root, 50, 0, 0)
    shot("atriles_boton", UV3(0.35, 0.75, 1.0), UV3(0.85, 0.47, 0.25), 45, visible_of(a))
    # piezas separadas (Separar) y tablero partido (Partir)
    place(a.root, 0, 0, 0); place(b.root, 50, 0, 0)
    bpy.context.view_layer.update()
    ex = exploded(a, 0.3)
    to_render_materials(ex)
    for o in ex:
        o.location.x += 1.2     # a la derecha del armado
    a.root.location.x += 1.2 * 0 - 0.9
    bpy.context.view_layer.update()
    shot("atriles_piezas", UV3(-0.3, 1.6, 5.0), UV3(0.4, 0.95, 0), 32, visible_of(a) + ex)
    for o in ex:
        bpy.data.objects.remove(o, do_unlink=True)

# ================================================================ 2. MESAS, SILLAS, TABURETE Y BANCO (#6)
# Medidas de TowerBuilder.Table (cubierta arriba a 0,82 m, patas a 0,1 m de cada borde, BoxCollider w x 0,82 x d), TowerBuilder.Chair
# (asiento a 0,45 m, respaldo en z -0,2), MovablesSetup (mesa móvil 1,2 x 0,7 a 0,795 m, taburete, banco) y CanvasDesigns.DraftingTable.
TABLE_SIZES = [  # (ancho, fondo, quién la usa)
    (1.6, 0.7, "ToolTable, CabinTable, WorkshopTable, LabTable, FireFieldTable"),
    (2.0, 0.7, "Workbench_Library"), (1.8, 0.9, "LibraryDesk"), (1.3, 0.8, "ReadingTable"), (2.0, 1.0, "StudyTable"),
    (1.5, 0.8, "NotebookTable"), (1.4, 0.7, "WindFieldTable"), (1.6, 0.6, "Archive_AlchemyTable"), (2.4, 0.8, "StallCounter"),
]
TB_COLORS = {"WoodFloor": (0.6, 0.41, 0.25), "WoodFloorB": (0.52, 0.34, 0.2), "WoodDark": (0.38, 0.23, 0.14)}
MV_A, MV_B = (0.45, 0.3, 0.19), (0.33, 0.21, 0.13)


def turned_leg(p, x, z, y0, y1, key="wood_dark", block=0.08, r=0.034):
    """Pata torneada: taco de pie, fuste octogonal que se afina, collar y taco cuadrado arriba (donde se encastran los faldones)."""
    top_block = 0.11
    p.box(UV3(x, y0 + 0.03, z), (block + 0.02, 0.06, block + 0.02), key, bevel=0)
    p.cyl(UV3(x, y0 + 0.06, z), UV3(x, y1 - top_block, z), r * 0.8, key, r, seg=6)
    p.box(UV3(x, y1 - top_block / 2, z), (block, top_block, block), key, bevel=0.005)


def table_model(W, D, H=0.82, who="", name=None, movable=False):
    name = name or f"SM_Mesa_{int(round(W * 100))}x{int(round(D * 100))}"
    m = Model(name, "mesas")
    m.label, m.zone, m.size = f"Mesa de tablones {W:.1f} x {D:.1f}", who, (W, D)
    rnd = random.Random(hash(name) & 0xffff)
    th = 0.06                                   # tablones (antes la cubierta medía 0,08: la diferencia la toman los listones)
    n = max(3, int(round(D / 0.2)))
    gap = 0.006
    pw = (D - gap * (n - 1)) / n
    for i in range(n):
        z = -D / 2 + pw / 2 + i * (pw + gap)
        p = m.piece(f"P_Tablon_{i + 1}", tint=rnd.uniform(0.93, 1.07))
        p.box(UV3(rnd.uniform(-0.004, 0.004), H - th / 2, z), (W, th, pw), "wood_light", bevel=0.007)
    lx, lz = W / 2 - 0.1, D / 2 - 0.1
    for i, (sx, sz) in enumerate(((-1, -1), (1, -1), (-1, 1), (1, 1))):
        p = m.piece(f"P_Pata_{i + 1}")
        turned_leg(p, sx * lx, sz * lz, 0.0, H - th)
    ay = H - th - 0.055                         # faldones de 0,1 entre las patas (como el faldón de hoy, 0,1 de alto)
    p = m.piece("P_Faldon_Atras"); p.box(UV3(0, ay, lz), (2 * lx - 0.08, 0.1, 0.03), "wood", bevel=0.004)
    for sx, side in ((-1, "L"), (1, "R")):
        p = m.piece(f"P_Faldon{side}"); p.box(UV3(sx * lx, ay, 0), (0.03, 0.1, 2 * lz - 0.08), "wood", bevel=0.004)
    # frente con cajón (lado -z): faldón partido en dos y el cajón en el medio
    dw = min(0.5, W * 0.3)
    p = m.piece("P_Faldon_Frente")
    side_w = (2 * lx - 0.08 - dw) / 2
    for sx in (-1, 1):
        p.box(UV3(sx * (dw / 2 + side_w / 2), ay, -lz), (side_w, 0.1, 0.03), "wood", bevel=0.004)
    p.box(UV3(0, ay + 0.045, -lz), (dw, 0.01, 0.03), "wood", bevel=0)         # travesaño sobre el cajón
    p = m.piece("P_Cajon")
    p.box(UV3(0, ay - 0.006, -lz - 0.004), (dw - 0.01, 0.075, 0.03), "wood_dark", bevel=0.005)
    p.box(UV3(0, ay - 0.006, -lz + 0.12), (dw - 0.04, 0.06, 0.22), "wood", bevel=0)   # caja interior (se ve al caer)
    p.cyl(UV3(0, ay - 0.006, -lz - 0.019), UV3(0, ay - 0.006, -lz - 0.04), 0.016, "brass", 0.02, seg=6)
    fracture_slab(m, "F_Cubierta", UV3(0, H - th / 2, 0), (UV3(1, 0, 0), UV3(0, 1, 0), UV3(0, 0, 1)), (W, th, D),
                  max(2, min(4, int(W / 0.55))), "wood_light", rnd)
    if movable:
        m.col("COL_Mesa", UV3(0, 0.4, 0), (W, 0.8, D))
    else:
        m.col("COL_Mesa", UV3(0, H / 2, 0), (W, H, D))
    m.slot("SLOT_Cubierta", UV3(0, H, 0), UV3(0, 1, 0), UV3(0, 0, 1))
    m.notes.append(f"cubierta arriba a {H:.3f} m (igual que hoy); cajón del lado -z; usada por: {who}")
    return m


def table_before(W, D, H, name, movable=False):
    b = Before(name)
    if movable:
        b.box(UV3(0, 0.76, 0), (1.2, 0.07, 0.7), MV_A)
        for i in range(4):
            b.box(UV3(-0.54 if i & 1 == 0 else 0.54, 0.36, -0.29 if i < 2 else 0.29), (0.07, 0.72, 0.07), MV_B)
        return b
    b.box(UV3(0, H - 0.04, 0), (W, 0.08, D), TB_COLORS["WoodFloor"])
    b.box(UV3(0, H - 0.13, 0), (W - 0.16, 0.1, D - 0.16), TB_COLORS["WoodDark"])
    for i in range(4):
        x = -W / 2 + 0.1 if i & 1 == 0 else W / 2 - 0.1
        z = -D / 2 + 0.1 if i < 2 else D / 2 - 0.1
        b.box(UV3(x, (H - 0.08) / 2, z), (0.08, H - 0.08, 0.08), TB_COLORS["WoodDark"])
        b.box(UV3(x, 0.04, z), (0.11, 0.08, 0.11), TB_COLORS["WoodFloorB"])
    return b


def chair_model():
    m = Model("SM_Silla", "mesas")
    m.label, m.zone = "Silla de travesaños", "TowerBuilder.Chair (torre, cabaña) y MovablesSetup.Chair"
    seat = 0.45
    for sx, side in ((-1, "L"), (1, "R")):
        p = m.piece(f"P_PataDelantera{side}")
        p.box(UV3(sx * 0.18, (seat - 0.03) / 2, 0.18), (0.045, seat - 0.03, 0.045), "wood", bevel=0.005, taper=(0.85, 0.85))
        p = m.piece(f"P_Poste{side}")               # pata trasera que sigue como poste del respaldo, apenas inclinada
        p.beam(UV3(sx * 0.18, 0, -0.17), UV3(sx * 0.19, 1.12, -0.23), 0.045, "wood", face=UV3(0, 0, 1), bevel=0.005)
        p.cyl(UV3(sx * 0.19, 1.12, -0.23), UV3(sx * 0.19, 1.16, -0.235), 0.026, "wood", 0.008, seg=6)
        p = m.piece(f"P_Larguero{side}")            # travesaño bajo lateral
        p.box(UV3(sx * 0.18, 0.16, 0), (0.025, 0.03, 0.34), "wood_dark", bevel=0)
    p = m.piece("P_Asiento")
    for i, z in enumerate((-0.11, 0.0, 0.11)):
        p.box(UV3(0, seat - 0.005, z + 0.015), (0.45, 0.04, 0.105), "wood_light", bevel=0.005)
    p.box(UV3(0, seat - 0.04, 0.2), (0.38, 0.05, 0.025), "wood_dark", bevel=0)
    p = m.piece("P_Almohadon", tint=1.0)            # el asiento rojo de hoy, ahora almohadón de tela teja
    p.box(UV3(0, seat + 0.035, 0.03), (0.39, 0.045, 0.36), "cloth_teja", bevel=0.018)
    for i, y in enumerate((0.66, 0.8, 0.94)):
        p = m.piece(f"P_Travesano_{i + 1}")
        z = -0.17 - 0.06 * (y / 1.12)
        p.box(UV3(0, y, z - 0.01), (0.36, 0.055, 0.022), "wood_light" if i != 1 else "wood", bevel=0.005)
    m.col("COL_Silla", UV3(0, 0.5, 0), (0.45, 1.0, 0.45))
    m.notes.append("asiento arriba a 0,48 m (almohadón 0,51); respaldo hacia -z como hoy; MovablesSetup.Chair usa collider 0,45 x 1,1 x 0,45 (c 0,55)")
    return m


def chair_before():
    b = Before("Antes_Silla")
    b.box(UV3(0, 0.45, 0), (0.45, 0.06, 0.45), (0.65, 0.2, 0.18))
    b.box(UV3(0, 0.8, -0.2), (0.45, 0.65, 0.06), TB_COLORS["WoodDark"])
    for i in range(4):
        b.box(UV3(-0.18 if i & 1 == 0 else 0.18, 0.21, -0.18 if i < 2 else 0.18), (0.05, 0.42, 0.05), TB_COLORS["WoodDark"])
    return b


def stool_model():
    m = Model("SM_Taburete", "mesas")
    m.label, m.zone = "Taburete de tres patas", "MovablesSetup.Stool (zonas de práctica)"
    top = 0.445
    p = m.piece("P_Asiento")
    p.cyl(UV3(0, top - 0.05, 0), UV3(0, top, 0), 0.185, "wood_light", 0.18, seg=10)
    p.cyl(UV3(0, top - 0.07, 0), UV3(0, top - 0.05, 0), 0.09, "wood_dark", 0.11, seg=6)     # taco central
    legs = []
    for i in range(3):
        a = math.radians(90 + 120 * i)
        t_ = UV3(math.cos(a) * 0.1, top - 0.06, math.sin(a) * 0.1)
        b_ = UV3(math.cos(a) * 0.165, 0.0, math.sin(a) * 0.165)
        legs.append((t_, b_))
        p = m.piece(f"P_Pata_{i + 1}")
        p.beam(b_, t_, 0.04, "wood", face=UV3(math.cos(a), 0, math.sin(a)), bevel=0.005, taper=(0.8, 0.8))
        p.box(b_ + UV3(0, 0.02, 0), (0.05, 0.04, 0.05), "brass", bevel=0)
    p = m.piece("P_Aro")                                 # travesaños entre patas a 0,18 m
    for i in range(3):
        a0, a1 = legs[i], legs[(i + 1) % 3]
        k = (0.18 - 0.0) / (top - 0.06)
        pa, pb = lerp(a0[1], a0[0], k), lerp(a1[1], a1[0], k)
        p.beam(pa, pb, 0.022, "wood_dark", face=UV3(0, 1, 0), bevel=0)
    m.col("COL_Taburete", UV3(0, 0.225, 0), (0.38, 0.45, 0.38))
    m.notes.append("asiento redondo arriba a 0,445 m (hoy cuadrado de 0,38 a la misma altura); tres patas abiertas dentro del collider")
    return m


def stool_before():
    b = Before("Antes_Taburete")
    b.box(UV3(0, 0.42, 0), (0.38, 0.05, 0.38), MV_A)
    for i in range(4):
        b.box(UV3(-0.14 if i & 1 == 0 else 0.14, 0.2, -0.14 if i < 2 else 0.14), (0.05, 0.4, 0.05), MV_B)
    return b


def bench_model():
    m = Model("SM_Banco", "mesas")
    m.label, m.zone = "Banco de caballetes", "MovablesSetup.Bench (zonas de práctica)"
    top = 0.46
    for i, z in enumerate((-0.091, 0.091)):
        p = m.piece(f"P_Tablon_{i + 1}")
        p.box(UV3(0, top - 0.03, z), (1.4, 0.06, 0.175), "wood_light", bevel=0.007)
        for sx in (-0.6, 0.6):
            p.box(UV3(sx, top + 0.0005, z), (0.014, 0.003, 0.014), "brass", bevel=0)
    prof = [(-0.15, 0.0), (-0.15, 0.02), (-0.1, 0.03), (-0.1, 0.1), (-0.05, 0.16), (0.05, 0.16), (0.1, 0.1), (0.1, 0.03),
            (0.15, 0.02), (0.15, 0.0), (0.12, 0.0), (0.12, 0.36), (0.14, 0.37), (0.14, 0.4), (-0.14, 0.4), (-0.14, 0.37),
            (-0.12, 0.36), (-0.12, 0.0)]
    # pie de caballete con arco recortado: perfil en (z, y), espesor 0,06 en x
    arch = [(-0.15, 0.0), (-0.15, 0.4), (0.15, 0.4), (0.15, 0.0), (0.08, 0.0), (0.06, 0.1), (0.0, 0.14), (-0.06, 0.1), (-0.08, 0.0)]
    for sx, side in ((-0.6, "L"), (0.6, "R")):
        p = m.piece(f"P_Pie{side}")
        p.prism(UV3(sx, 0, 0), UV3(0, 0, 1), UV3(0, 1, 0), UV3(1, 0, 0), arch, 0.06, "wood", bevel=0.005)
    p = m.piece("P_Travesano")
    p.box(UV3(0, 0.24, 0), (1.32, 0.06, 0.04), "wood_dark", bevel=0.005)
    for sx in (-0.67, 0.67):                         # cuñas que atraviesan los pies
        p.box(UV3(sx, 0.24, 0), (0.02, 0.09, 0.05), "wood_light", bevel=0)
    m.col("COL_Banco", UV3(0, 0.23, 0), (1.4, 0.46, 0.36))
    m.notes.append("asiento arriba a 0,46 m (igual que hoy); pies a x ±0,6 como hoy")
    return m


def bench_before():
    b = Before("Antes_Banco")
    b.box(UV3(0, 0.43, 0), (1.4, 0.06, 0.36), MV_A)
    for sx in (-0.6, 0.6):
        b.box(UV3(sx, 0.2, 0), (0.07, 0.4, 0.3), MV_B)
    return b


def drafting_axes():
    a = math.radians(20)
    return (UV3(1, 0, 0), UV3(0, math.cos(a), -math.sin(a)), UV3(0, math.sin(a), math.cos(a)))


def drafting_model():
    m = Model("SM_MesaDibujo", "mesas")
    m.label, m.zone = "Mesa de dibujo", "CanvasDesigns.DraftingTable (zonas de práctica)"
    ax, ay, az = drafting_axes()
    for i, (sx, sz) in enumerate(((-0.55, -0.3), (0.55, -0.3), (-0.55, 0.3), (0.55, 0.3))):
        p = m.piece(f"P_Pata_{i + 1}")
        p.box(UV3(sx, 0.45, sz), (0.07, 0.9, 0.07), "wood_dark", bevel=0.006, taper=(0.85, 0.85))
        p.box(UV3(sx, 0.03, sz), (0.085, 0.06, 0.085), "brass", bevel=0)
    p = m.piece("P_Bastidor")                       # marco en H abajo y travesaños arriba (sostienen el tablero)
    for sx in (-0.55, 0.55):
        p.box(UV3(sx, 0.16, 0), (0.035, 0.05, 0.53), "wood", bevel=0)
        p.box(UV3(sx, 0.86, 0), (0.04, 0.06, 0.53), "wood", bevel=0)
    p.box(UV3(0, 0.16, 0), (1.03, 0.05, 0.035), "wood", bevel=0)
    c = UV3(0, 0.95, 0)
    p = m.piece("P_Tablero")
    p.box(c, (1.3, 0.05, 0.85), "wood_light", (ax, ay, az), bevel=0.007)
    for sx in (-0.62, 0.62):                        # listones de las puntas (tablero de dibujante)
        p.box(c + ax * sx + ay * 0.004, (0.06, 0.05, 0.85), "wood", (ax, ay, az), bevel=0.005)
    p = m.piece("P_Reborde")                        # reborde para el lápiz con canaleta, del lado de quien dibuja (-z)
    p.box(c + ay * 0.05 - az * 0.4, (1.3, 0.05, 0.04), "wood_dark", (ax, ay, az), bevel=0.005)
    p.box(c + ay * 0.03 - az * 0.445, (1.3, 0.025, 0.05), "wood_dark", (ax, ay, az), bevel=0)
    p = m.piece("P_Escuadra", tint=1.0)              # escuadra de latón sujeta al borde izquierdo
    p.prism(c + ay * 0.028 + ax * -0.5 + az * 0.25, ax, az, ay, [(0, 0), (0.22, 0), (0, 0.3)], 0.006, "brass")
    fracture_slab(m, "F_Tablero", c, (ax, ay, az), (1.3, 0.05, 0.85), 3, "wood_light", random.Random(31))
    m.col("COL_Mesa", UV3(0, 0.5, 0), (1.3, 1.0, 0.8))
    m.slot("SLOT_Lienzo", UV3(0, 0.985, 0) + ay * 0.032, ay, az)
    m.notes.append("tablero inclinado 20° hacia -z (quien dibuja), centro a 0,95 m; el lienzo 1,1 x 0,7 queda donde hoy (SLOT_Lienzo)")
    return m


def drafting_before():
    b = Before("Antes_MesaDibujo")
    ax, ay, az = drafting_axes()
    for sx in (-0.55, 0.55):
        for sz in (-0.3, 0.3):
            b.box(UV3(sx, 0.45, sz), (0.07, 0.9, 0.07), EASEL_COLORS["DarkWood"])
    c = UV3(0, 0.95, 0)
    b.box(c, (1.3, 0.05, 0.85), EASEL_COLORS["Wood"], (ax, ay, az))
    b.box(c + ay * 0.05 - az * 0.4, (1.3, 0.05, 0.04), EASEL_COLORS["DarkWood"], (ax, ay, az))
    return b


def familia_mesas():
    models = []
    def add(m):
        m = build(m)
        m.verif = verify(m, export(m))
        set_aside(m)
        models.append(m)
        return m
    tables = [add(table_model(W, D, 0.82, who)) for W, D, who in TABLE_SIZES]
    mov = add(table_model(1.2, 0.7, 0.795, "MovablesSetup.Table (mesa móvil)", "SM_Mesa_Movil_120x70", movable=True))
    chair, stool, bench, draft = add(chair_model()), add(stool_model()), add(bench_model()), add(drafting_model())
    report(models, "mesas")
    if not DO_RENDER:
        return
    render_setup()
    for m in models:
        to_render_materials(m.body + m.inks + m.fobjs + getattr(m, "sub_objs", []))
    for m in models:
        place(m.root, 80, 0, 0)
    olds = [table_before(1.6, 0.7, 0.82, "Antes_Mesa").done(), chair_before().done(), stool_before().done(),
            bench_before().done(), drafting_before().done()]
    for r, objs in olds:
        to_render_materials(objs)
        r.location = (0, 80, 0)
    t160 = tables[0]
    # antes (atrás) y ahora (adelante): mesa + silla, taburete, banco y mesa de dibujo
    lay = [(olds[0], t160, 1.6, 0), (olds[1], chair, 0.2, 180), (olds[2], stool, -0.75, 0), (olds[3], bench, -2.2, 90),
           (olds[4], draft, 3.3, 180)]
    vis = []
    for (r, objs), new, x, yaw in lay:
        place(r, x, -1.4, yaw); place(new.root, x, 0.4, yaw)
        vis += objs + visible_of(new)
    labs = [label("antes", UV3(4.6, 0.02, -1.4)), label("ahora", UV3(4.6, 0.02, 0.4))]
    shot("mesas_antes_despues", UV3(-1.0, 3.0, 5.6), UV3(0.6, 0.3, -0.5), 28, vis + labs)
    for t in labs:
        t.hide_render = True
    # de cerca: mesa con silla, a la altura de los ojos
    shot("mesas_detalle", UV3(0.2, 1.5, 2.6), UV3(1.2, 0.6, 0.4), 34, visible_of(t160) + visible_of(chair) + visible_of(stool))
    # todas las mesas del mapa, en fila
    for m in models:
        place(m.root, 80, 0, 0)
    for r, _ in olds:
        r.location = (0, 80, 0)
    allv = []
    todas = tables + [mov]
    for fila, grupo in enumerate((todas[:5], todas[5:])):
        ancho = sum(m.size[0] for m in grupo) + 0.35 * (len(grupo) - 1)
        x = ancho / 2
        for m in grupo:
            place(m.root, x - m.size[0] / 2, 1.1 - fila * 2.2, 0)
            x -= m.size[0] + 0.35
            allv += visible_of(m)
    shot("mesas_todas", UV3(0, 7.5, 9.5), UV3(0, 0.2, -0.3), 32, allv)
    for m in models:
        place(m.root, 80, 0, 0)
    # mesa de dibujo de cerca
    place(draft.root, 0, 0, 180)
    shot("mesas_detalle_dibujo", UV3(0.7, 1.95, 1.9), UV3(0, 0.85, 0), 34, visible_of(draft))
    place(draft.root, 80, 0, 0)
    # piezas: armado a la izquierda y separado a la derecha (Separar), con la cubierta partida (Partir)
    def pieces_shot(m, fname, frag_piece, cam, tgt, k=0.5, use_frags=True):
        place(m.root, 0, 0, 0)
        bpy.context.view_layer.update()
        ex = exploded(m, k, use_frags=use_frags, frag_piece=frag_piece)
        ex = [o for o in ex if not (use_frags and o.name.startswith(frag_piece))]
        to_render_materials(ex)
        for o in ex:
            if o.parent is None:
                o.location.x -= 1.0 + m.span
        m.root.location.x += 1.0
        shot(fname, cam, tgt, 32, visible_of(m) + ex)
        for o in ex:
            bpy.data.objects.remove(o, do_unlink=True)
        place(m.root, 80, 0, 0)
    t160.span, chair.span = 0.9, 0.2
    pieces_shot(t160, "mesas_piezas", "P_Tablon", UV3(0.45, 2.7, 5.4), UV3(0.45, 0.45, 0))
    pieces_shot(chair, "mesas_piezas_silla", "", UV3(0.1, 1.7, 3.8), UV3(0.1, 0.55, 0), 0.6, use_frags=False)


FAMILY_FUN = {"atriles": familia_atriles, "mesas": familia_mesas}

random.seed(5)
for fam in FAMILIAS:
    if fam in FAMILY_FUN:
        print("FAMILIA", fam)
        FAMILY_FUN[fam]()
print("LISTO")
