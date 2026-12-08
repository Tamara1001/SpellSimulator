# Palanca de «Saltear tutorial» de la terraza de la torre (pedido de Tamara, 2026-12-07; MapTutorial.SkipLever).
# Uso (sin abrir la interfaz):
#   blender.exe -b -P Tools/Blender/WHA/palanca.py -- <raiz_del_repo> [--out=<carpeta relativa para el FBX>] [--sin-render]
# Salidas:
#   Assets/_Project/Art/Models/WHA/Muebles/SM_Palanca_Salteo.fbx   (o la carpeta de --out)
#   Docs/Referencias/WHA/render/palanca/*.png y medidas_palanca.txt
# Las utilidades (piezas, color de vértice «Col» con id de detalle, casco de contorno, export y verificación) son una copia de
# Tools/Blender/WHA/muebles.py (misma convención: coordenadas de Unity con U(), materiales sin metalicidad).
import bpy, bmesh, math, os, random, sys, zlib
from mathutils import Vector, Matrix

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ROOT = argv[0] if argv and not argv[0].startswith("--") else os.getcwd()
DO_RENDER = "--sin-render" not in argv
OUT_FBX = os.path.join(ROOT, "Assets", "_Project", "Art", "Models", "WHA", "Muebles")
for a in argv:
    if a.startswith("--out="):
        OUT_FBX = os.path.join(ROOT, a.split("=", 1)[1])
OUT_PNG = os.path.join(ROOT, "Docs", "Referencias", "WHA", "render", "palanca")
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
pal("wicker", "WHA_ClothWicker", "C49A5C", D_CLOTH, "cloth", 0.12)
pal("leather", "WHA_ClothLeather", "6B3E2A", D_CLOTH, "cloth", 0.25)
pal("wicker_dark", "WHA_ClothWickerDark", "8E6A3E", D_CLOTH, "cloth", 0.12)
pal("shop_sage", "WHA_ClothSalviaShop", "758F6E", D_CLOTH, "cloth", 0.25)
pal("shop_terra", "WHA_ClothTerra", "BD7352", D_CLOTH, "cloth", 0.25)
pal("shop_navy", "WHA_ClothNavy", "47618C", D_CLOTH, "cloth", 0.25)
pal("shop_ochre", "WHA_ClothOcreShop", "CC9E4D", D_CLOTH, "cloth", 0.25)
pal("shop_slate", "WHA_ClothSlate", "738099", D_CLOTH, "cloth", 0.25)
pal("shop_cream", "WHA_ClothCreamShop", "F2E8CC", D_CLOTH, "cloth", 0.25)
pal("stall_red", "WHA_ClothRojo", "BF3329", D_CLOTH, "cloth", 0.25)
pal("board", "WHA_PaintPizarra", "29423A", D_NONE, None)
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
        # modelos5b (como muebles.py): si recalc_face_normals deja la caja del revés (volumen con signo negativo), se da vuelta.
        vol = sum(f.verts[0].co.dot(f.verts[i].co.cross(f.verts[i + 1].co)) for f in tmp.faces for i in range(1, len(f.verts) - 1))
        if vol < 0:
            bmesh.ops.reverse_faces(tmp, faces=tmp.faces[:])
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
    # Jerarquía PLANA en el FBX: todo cuelga directo de la raíz. El exportador de FBX con bake_space_transform gira 90° los
    # nietos (un hijo de una pieza salía acostado al reimportar), así que un hijo de pieza (acento, botón, casco) va a la raíz
    # y dice de quién es con la propiedad «pieza» (sale como user property del FBX; el importador de PC1 lo re-emparenta).
    owner = None
    if parent is not None and parent.parent is not None:
        owner, parent = parent, parent.parent
    o.location = c
    o.parent = parent
    if owner is not None:
        o["pieza"] = owner.name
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
        ink.location = o.location.copy()
        ink.parent = parent
        ink["pieza"] = p.name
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
        cp["ex_pieza"] = 1
        out.append(cp)
        bpy.context.view_layer.update()
        inv = o.matrix_world.inverted()
        def owned(src):
            base = src.name.split("~")[0]
            direct = [x for x in model.root.children if x.get("pieza") == base]
            return direct + [y for x in direct for y in owned(x)]
        for ch in owned(o):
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
                             colors_type='SRGB', add_leaf_bones=False, use_tspace=False, use_custom_props=True)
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
    # control: cada casco _Tinta y cada hijo con «pieza» tiene que caer sobre su pieza (el bug de los nietos girados)
    def center(o):
        ps = [o.matrix_world @ v.co for v in o.data.vertices]
        return sum(ps, Vector()) / max(1, len(ps))
    byn = {o.name.split(".")[0]: o for o in new if o.type == 'MESH'}
    worst = 0.0
    for n, o in byn.items():
        if n.endswith("_Tinta") and n[:-6] in byn:
            worst = max(worst, (center(o) - center(byn[n[:-6]])).length)
    model.hull_dev = worst
    assert worst < 0.01, f"{model.name}: un casco quedó corrido {worst:.3f} m del cuerpo al reimportar"
    for o in new:
        bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.scenes.remove(tmp)
    return size, umin, umax, names



# ================================================================ PALANCA DE «SALTEAR TUTORIAL» (terraza de la torre)
# Pedido de Tamara (2026-12-07): mismo estilo WHA (madera oscura + latón, mango claro, base con placa y texto legible),
# ~1000-2000 tris, colisión y funcionamiento iguales. Reemplaza las 4 cajas de MapTutorial.SkipLever (pilar de piedra
# 0,3 x 0,9, tapa de hierro, brazo de hierro inclinado -22° y perilla roja). Medidas en coordenadas LOCALES DE UNITY del
# objeto «TutorialSkipLever»: el jugador llega por -Z (el brazo se inclina hacia él), el pivot es el pie.
# Colisión de hoy (no cambia): BoxCollider centro (0, 0.72, -0.04), tamaño (0.42, 1.46, 0.46): todo entra en esa caja.
LEAN = math.radians(22)
KNOB_R = 0.055
AXLE = UV3(0, 0.985, 0.0)
ARM_DIR = UV3(0, math.cos(LEAN), -math.sin(LEAN))   # como el Euler(-22, 0, 0) del brazo de hoy

def lever_model():
    m = Model("SM_Palanca_Salteo", "palanca")
    base = m.piece("P_Base", 1.0)
    # pie: zócalo ancho con moldura, fuste que se afina y capitel
    base.box(UV3(0, 0.04, 0), (0.38, 0.08, 0.38), "wood_dark")    # 0,38 como la tapa de hoy: no se sale de la colisión
    base.box(UV3(0, 0.105, 0), (0.34, 0.05, 0.34), "wood")
    base.box(UV3(0, 0.50, 0), (0.28, 0.74, 0.28), "wood_dark", taper=(0.86, 0.86))
    base.box(UV3(0, 0.895, 0), (0.30, 0.05, 0.30), "wood")
    base.box(UV3(0, 0.935, 0), (0.36, 0.04, 0.36), "wood_dark")
    # fajas de latón (abajo y arriba del fuste)
    base.box(UV3(0, 0.16, 0), (0.29, 0.03, 0.29), "brass", bevel=0.004)
    base.box(UV3(0, 0.83, 0), (0.255, 0.03, 0.255), "brass", bevel=0.004)
    # esquineros de latón en el zócalo
    for sx in (-1, 1):
        for sz in (-1, 1):
            # modelos5b: 1,5 mm por fuera de los lados del zócalo y 1,5 mm sobre el piso (antes al ras: z-fighting)
            base.box(UV3(sx * 0.1715, 0.04575, sz * 0.1715), (0.043, 0.0885, 0.043), "brass", bevel=0.004)
    # guía de la palanca: ranura en arco sobre el capitel (dos mejillas de latón y la tapa con la ranura)
    for sx in (-1, 1):
        base.box(UV3(sx * 0.045, 0.975, 0.0), (0.02, 0.075, 0.13), "brass", bevel=0.003)
        base.cyl(UV3(sx * 0.058, AXLE.y, 0), UV3(sx * 0.072, AXLE.y, 0), 0.026, "brass", seg=10)   # tapas del eje
    base.cyl(UV3(-0.075, AXLE.y, 0), UV3(0.075, AXLE.y, 0), 0.014, "iron", seg=8)                  # eje

    # placa con el texto, en la cara de adelante (-Z) del fuste, apenas inclinada como el fuste. Arriba, justo bajo la faja
    # de latón (pedido de Tamara: más cerca de la vista)
    py = 0.73
    half = 0.14 * (1 + (0.86 - 1) * ((py - 0.13) / 0.74))     # medio fondo del fuste a esa altura (taper)
    lean_face = math.atan2(0.14 * 0.14, 0.74)                  # el fuste se angosta: la cara se inclina hacia atrás
    fz = UV3(0, math.sin(lean_face), -math.cos(lean_face))     # normal de la cara de adelante
    fy = UV3(0, math.cos(lean_face), math.sin(lean_face))
    m.plaque_at = UV3(0, py, -half) + fz * 0.008
    m.plaque_axes = (UV3(1, 0, 0), fy, -fz)
    base.box(UV3(0, py, -half) + fz * 0.004, (0.235, 0.15, 0.012), "brass", axes=m.plaque_axes, bevel=0.003)
    base.box(UV3(0, py, -half) + fz * 0.0085, (0.212, 0.126, 0.004), "cream", axes=m.plaque_axes, bevel=0)

    # brazo: varilla de latón desde el eje, virola, mango de madera clara y perilla teja (la de hoy era roja)
    arm = m.piece("P_Palanca", 1.0)
    a0 = AXLE
    arm.box(a0, (0.05, 0.05, 0.05), "brass", axes=(UV3(1, 0, 0), ARM_DIR, UV3(0, math.sin(LEAN), math.cos(LEAN))), bevel=0.006)
    a1 = a0 + ARM_DIR * 0.235
    arm.cyl(a0, a1, 0.014, "brass", r2=0.012, seg=8)
    arm.cyl(a1, a1 + ARM_DIR * 0.025, 0.02, "brass", seg=10)                                      # virola
    g1 = a1 + ARM_DIR * 0.12
    arm.cyl(a1 + ARM_DIR * 0.02, g1, 0.026, "wood_light", r2=0.03, seg=10)                        # mango claro
    for k in (0.05, 0.085):
        c_ = a1 + ARM_DIR * k
        arm.cyl(c_, c_ + ARM_DIR * 0.008, 0.031, "wood", seg=10)                                    # anillos tallados
    arm.cyl(g1, g1 + ARM_DIR * 0.02, 0.032, "brass", seg=10)
    # perilla: bola teja de 11 cm (antes 7 cm, más chica que la de hoy), en franjas de latitud; arranca dentro del collar
    R = KNOB_R
    kc = g1 + ARM_DIR * (0.012 + R * 0.8)
    m.knob_center = kc
    n = 8
    for i in range(n):
        h0, h1 = -R + 2 * R * i / n, -R + 2 * R * (i + 1) / n
        r0, r1 = math.sqrt(max(R * R - h0 * h0, 1e-6)), math.sqrt(max(R * R - h1 * h1, 1e-6))
        arm.cyl(kc + ARM_DIR * h0, kc + ARM_DIR * h1, max(r0, 0.002), "teja", r2=max(r1, 0.002), seg=12)

    m.col("COL_0", UV3(0, 0.72, -0.04), UV3(0.42, 1.46, 0.46))
    return m


FONT = os.path.join(ROOT, "Assets", "_Project", "Art", "Fonts", "Lora-Regular.ttf")


def plaque_text(m, lines=("SALTEAR", "TUTORIAL"), size=0.042, width=0.19):
    """Texto en relieve sobre la placa (malla, sin casco de contorno). Lee bien de frente: el jugador llega por -Z."""
    objs = []
    font = bpy.data.fonts.load(FONT, check_existing=True)
    for i, txt in sorted(enumerate(lines), key=lambda e: -len(e[1])):   # la más ancha primero fija el tamaño
        bpy.ops.object.text_add()
        t = bpy.context.active_object
        t.data.body = txt
        t.data.font = font
        t.data.size = size
        bpy.context.view_layer.update()
        if t.dimensions.x > width:
            t.data.size = size * width / t.dimensions.x     # las dos líneas iguales: se ajusta por la más ancha (TUTORIAL)
            size = t.data.size
        t.data.extrude = 0.0          # plano (las paredes del relieve eran ~2/3 de las caras); va 2 mm delante de la placa
        t.data.align_x = 'CENTER'
        t.data.align_y = 'CENTER'
        t.data.resolution_u = 2       # con Lora alcanza para curvas limpias y deja el modelo cerca de 2000 tris
        t.data.fill_mode = 'FRONT'
        ex, ey, ez = m.plaque_axes                      # x derecha, y arriba de la placa, z hacia adentro (Unity)
        c = m.plaque_at + ey * (0.024 - i * 0.049) - ez * 0.0045   # 2 mm delante de la placa crema: sin z-fighting a distancia
        # texto de Blender: lee hacia +X local, arriba +Y local, normal +Z local -> Unity: x, y de la placa y -z (hacia el jugador)
        bx, by, bz = U(ex), U(ey), U(-ez)               # U() espeja: con x de Unity queda terna derecha en Blender (texto sin espejar)
        rot = Matrix((bx, by, bz)).transposed().to_4x4()
        t.matrix_world = Matrix.Translation(U(c)) @ rot
        bpy.ops.object.convert(target='MESH')
        o = bpy.context.active_object
        o.name = o.data.name = f"P_Texto_{i}"
        bm = bmesh.new(); bm.from_mesh(o.data)
        bmesh.ops.triangulate(bm, faces=bm.faces, quad_method='BEAUTY', ngon_method='EAR_CLIP')
        bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-5)
        bm.to_mesh(o.data); bm.free()
        o.data.materials.clear(); o.data.materials.append(material("ink_paint"))
        for p in o.data.polygons:
            p.material_index = 0
        paint(o.data, ["ink_paint"], 1.0)
        for c_ in o.users_collection:
            c_.objects.unlink(o)
        m.coll.objects.link(o)
        mw = o.matrix_world.copy()
        o.parent = m.root
        o.matrix_world = mw
        objs.append(o)
        m.tris += len(o.data.polygons)
        print(f"  texto {o.name}: {len(o.data.polygons)} tris")
    m.text_objs = objs
    return objs


# ---------------------------------------------------------------- utilidad para el render «antes» (cajas de color plano)
pal("old_stone", "Old_Stone", "8C857A", D_PLASTER, None)
pal("old_iron", "Old_Iron", "38383D", D_METAL, None)
pal("old_red", "Old_Red", "BF2E24", D_NONE, None)

class Before:
    def __init__(self, name):
        self.p = Piece(name, 1.0, ink=False)

    def box(self, c, size, key, axes=None):
        self.p.box(c, size, key, axes=axes, bevel=0)

    def done(self):
        root = bpy.data.objects.new(self.p.name + "_Raiz", None)
        scene.collection.objects.link(root)
        o, _, _ = piece_object(self.p, root, scene.collection)
        return root, [o]


# ---------------------------------------------------------------- «antes»: las 4 cajas de MapTutorial.SkipLever, tal cual
def lever_before():
    b = Before("Antes_Palanca")
    stone, iron, red = "old_stone", "old_iron", "old_red"
    b.box(UV3(0, 0.45, 0), (0.3, 0.9, 0.3), stone)
    b.box(UV3(0, 0.93, 0), (0.38, 0.06, 0.38), iron)
    ax = (UV3(1, 0, 0), ARM_DIR, UV3(0, math.sin(LEAN), math.cos(LEAN)))
    b.box(UV3(0, 1.14, -0.06), (0.05, 0.42, 0.05), iron, axes=ax)
    b.box(UV3(0, 1.36, -0.14), (0.13, 0.13, 0.13), red)
    return b.done()


# ---------------------------------------------------------------- armar, exportar, verificar, renders
lev = build(lever_model())
plaque_text(lev)
path = export(lev)
size, lo, hi, names = verify(lev, path)
print(f"PALANCA tris cuerpo {lev.tris} (texto incluido), contorno {lev.ink_tris}; tamaño {size[0]:.3f} x {size[1]:.3f} x {size[2]:.3f}")
print(f"  min ({lo[0]:+.3f}, {lo[1]:+.3f}, {lo[2]:+.3f})  max ({hi[0]:+.3f}, {hi[1]:+.3f}, {hi[2]:+.3f})  piezas {names}")
# dentro de la colisión de hoy
cmin, cmax = (-0.21, -0.01, -0.27), (0.21, 1.45, 0.19)
inside = all(lo[i] >= cmin[i] - 1e-3 and hi[i] <= cmax[i] + 1e-3 for i in range(3))
print("  dentro del BoxCollider de hoy:", inside)
with open(os.path.join(OUT_PNG, "medidas_palanca.txt"), "w", encoding="utf-8") as fh:
    fh.write(f"SM_Palanca_Salteo\ntris cuerpo {lev.tris} (texto incluido), contorno {lev.ink_tris}\n"
             f"tamaño {size[0]:.3f} x {size[1]:.3f} x {size[2]:.3f}\nmin {lo}\nmax {hi}\ndentro del BoxCollider de hoy: {inside}\n"
             f"piezas: {names}\n")

if DO_RENDER:
    render_setup()
    before_root, before_objs = lever_before()
    to_render_materials(before_objs)
    to_render_materials(list(lev.body) + lev.inks + lev.text_objs)
    place(before_root, -0.7, 0.0)
    lev.root.location = U(0.7, 0, 0)
    vis = list(lev.body) + lev.inks + lev.text_objs
    t1 = label("antes", (-0.7, 1.62, 0.0), 0.09)
    t2 = label("después", (0.7, 1.62, 0.0), 0.09)
    for t_ in (t1, t2):
        t_.rotation_euler = (math.radians(90), 0, math.radians(180))
    shot("palanca_antes_despues", (0.0, 1.35, -3.2), (0.0, 0.75, 0.0), 50, vis + before_objs + [t1, t2])
    shot("palanca_3cuartos", (0.7 - 1.1, 1.45, -1.25), (0.7, 0.85, 0.0), 50, vis)
    shot("palanca_placa", (0.7, 0.80, -0.62), (0.7, 0.73, -0.12), 50, vis)
print("LISTO")
