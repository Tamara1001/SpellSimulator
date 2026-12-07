# Kit de escritura (MODELOS_PRIORIDADES #4) y libros/cuadernos/lienzos (#9), modelados por código y exportados a FBX.
# Uso (sin abrir la interfaz):
#   blender.exe -b -P Tools/Blender/WHA/escritura.py -- <raiz_del_repo> [--sin-render] [--familia kit|libros|todo]
# Salidas:
#   Assets/_Project/Art/Models/WHA/Escritura/SM_*.fbx    modelos para Unity
#   Docs/Referencias/WHA/render/escritura/*.png           renders de revisión (antes / después)
# Medidas, pivots, tris y lo que tiene que hacer la PC1: Docs/Arte/modelos_escritura.md.
#
# Convenciones (iguales a Editor/Map/ToolModels.cs para no tocar colliders ni agarres):
# - En Blender la herramienta va a lo largo de +Z (en Unity, +Y). La punta de plumas, lápiz y pinceles queda en -Z, a la MISMA
#   distancia del origen que hoy (el origen del objeto es el del PhysicalTool, no la punta: así el CapsuleCollider y el
#   RaycastTool de ToolModels siguen valiendo). Goma y trapo: la punta (lado que borra) mira a +Z, como hoy.
# - Ejes al exportar (como wha_props.py): Blender Z -> Unity Y, Blender -Y -> Unity +Z, Blender X -> Unity -X.
# - Cada FBX tiene una malla raíz SM_<Prop> (un material por parte, con el color también en el color de vértice «Col» para
#   StylizedLit) y dos hijos: SM_<Prop>_Tinta (casco invertido del contorno, como el Brushbuddy) e InkIndicator (la parte que
#   ToolModels tiñe con la tinta que queda) cuando la herramienta lo usa.
# - Ningún material se llama «Glass»: WhaProps.Bake trata esa palabra como el vidrio encendido de la linterna.
import bpy, bmesh, math, os, random, sys
from mathutils import Vector, Matrix

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ROOT = argv[0] if argv and not argv[0].startswith("--") else os.getcwd()
DO_RENDER = "--sin-render" not in argv
FAMILY = argv[argv.index("--familia") + 1] if "--familia" in argv else "todo"
OUT_FBX = os.path.join(ROOT, "Assets", "_Project", "Art", "Models", "WHA", "Escritura")
OUT_PNG = os.path.join(ROOT, "Docs", "Referencias", "WHA", "render", "escritura")
WHA_FBX = os.path.join(ROOT, "Assets", "_Project", "Art", "Models", "WHA")
for d in (OUT_FBX, OUT_PNG):
    os.makedirs(d, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'

# ---------------------------------------------------------------- materiales
# Colores en el mismo espacio que los Color de ToolModels (sRGB «a ojo»): así WhaProps los lee igual que los de hoy.
def mat(name, rgb):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (*rgb, 1)
    b.inputs["Roughness"].default_value = 0.6
    b.inputs["Metallic"].default_value = 0.0   # nada metálico: en URP sin sondas se ve gris
    m.diffuse_color = (*rgb, 1)
    return m

INK_COLORS = {"Normal": (0.12, 0.14, 0.30), "Powerful": (0.847, 0.106, 0.376), "Resistant": (0.0, 0.659, 0.553)}

M = {
    "brass": mat("WHA_Brass", (0.86, 0.66, 0.26)),
    "brass_dark": mat("WHA_BrassDark", (0.62, 0.44, 0.16)),
    "steel": mat("WHA_SteelMetal", (0.78, 0.80, 0.84)),
    "steel_dark": mat("WHA_SteelMetalDark", (0.40, 0.42, 0.47)),
    "pen_wood": mat("WHA_PenWood", (0.30, 0.14, 0.34)),          # violeta de la pluma de hoy
    "pen_wood_dark": mat("WHA_PenWoodDark", (0.18, 0.08, 0.21)),
    "pencil_paint": mat("WHA_PencilLaca", (0.93, 0.60, 0.18)),
    "pencil_band": mat("WHA_PencilLacaBand", (0.62, 0.20, 0.16)),
    "pencil_wood": mat("WHA_PencilWood", (0.90, 0.74, 0.50)),
    "graphite": mat("WHA_Graphite", (0.20, 0.20, 0.24)),
    "rubber": mat("WHA_Rubber", (0.93, 0.62, 0.66)),
    "rubber_worn": mat("WHA_RubberWorn", (0.86, 0.52, 0.57)),
    "lac_teal": mat("WHA_LacaTeal", (0.16, 0.45, 0.50)),        # pincel fino
    "lac_blue": mat("WHA_LacaBlue", (0.22, 0.36, 0.68)),        # pincel plano
    "lac_red": mat("WHA_LacaRed", (0.74, 0.24, 0.26)),          # brocha
    "lac_red_dark": mat("WHA_LacaRedDark", (0.45, 0.14, 0.16)),
    "hair_dark": mat("WHA_HairDark", (0.52, 0.31, 0.16)),       # pelo de marta (claro: así se lee la punta entintada)
    "hair_light": mat("WHA_HairLight", (0.92, 0.84, 0.62)),     # cerda clara
    "hair_root": mat("WHA_HairRoot", (0.36, 0.26, 0.18)),
    "hair_streak": mat("WHA_HairStreak", (0.78, 0.66, 0.44)),   # vetas de las cerdas claras
    "paper": mat("WHA_EraserPaper", (0.92, 0.89, 0.80)),
    "paper_blue": mat("WHA_EraserPaperBlue", (0.30, 0.40, 0.65)),
    "cloth": mat("WHA_RagCloth", (0.92, 0.87, 0.74)),
    "cloth_light": mat("WHA_RagClothLight", (0.97, 0.94, 0.85)),
    "cloth_stripe": mat("WHA_RagClothStripe", (0.30, 0.45, 0.70)),
    "stone": mat("WHA_Stone", (0.68, 0.64, 0.57)),
    "stone_dark": mat("WHA_StoneDark", (0.48, 0.45, 0.41)),
    "ceramic": mat("WHA_Ceramic", (0.16, 0.13, 0.20)),
    "ceramic_light": mat("WHA_CeramicLight", (0.30, 0.25, 0.38)),
    "cork": mat("WHA_Cork", (0.66, 0.49, 0.31)),
    "leather": mat("WHA_Leather", (0.45, 0.27, 0.15)),
    "leather_dark": mat("WHA_LeatherDark", (0.32, 0.18, 0.10)),
    "feather": mat("WHA_Feather", (0.95, 0.93, 0.86)),
    "feather_shade": mat("WHA_FeatherShade", (0.78, 0.74, 0.68)),
    "indicator": mat("WHA_InkIndicator", (0.12, 0.08, 0.06)),   # lo tiñe ToolModels (InkIndicator.mat)
    "ink_line": mat("WHA_Tinta", (0.118, 0.141, 0.2)),          # = _OutlineColor de StylizedLit
}
M["ink_line"].use_backface_culling = True
for k, c in INK_COLORS.items():
    M["ink_" + k] = mat("WHA_Ink_" + k, c)
    # «vidrio» del frasco: claro, apenas teñido con la tinta (opaco, como hoy: no hay transparencia en el presupuesto)
    g = tuple(0.74 + (c[i] - 0.74) * 0.18 if i == 0 else (0.84, 0.88)[i - 1] + (c[i] - (0.84, 0.88)[i - 1]) * 0.18 for i in range(3))
    M["bottle_" + k] = mat("WHA_InkBottle_" + k, g)
    M["bottle_hi_" + k] = mat("WHA_InkBottleShine_" + k, tuple(min(1.0, x * 0.35 + 0.68) for x in g))
    M["meniscus_" + k] = mat("WHA_InkMeniscus_" + k, tuple(min(1.0, x * 0.55 + 0.35) for x in c))

# ---------------------------------------------------------------- utilidades (copiadas/adaptadas de wha_props.py)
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
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return o

def smooth(o, angle=40):
    for p in o.data.polygons:
        p.use_smooth = True
    try:
        o.data.set_sharp_from_angle(angle=math.radians(angle))
    except Exception:
        pass
    return o

def cyl(r, depth, loc, rot=(0, 0, 0), v=12, m=None, r2=None):
    if r2 is None:
        bpy.ops.mesh.primitive_cylinder_add(vertices=v, radius=r, depth=depth, location=loc, rotation=rot)
    else:
        bpy.ops.mesh.primitive_cone_add(vertices=v, radius1=r, radius2=r2, depth=depth, location=loc, rotation=rot)
    return setmat(last(), m) if m else last()

def sphere(r, loc, seg=12, rings=8, m=None, scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=rings, radius=r, location=loc)
    o = last()
    o.scale = scale
    return setmat(o, m) if m else o

def box(size, loc, m, rot=(0, 0, 0), bev=0.0, seg=1):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=rot)
    o = last()
    o.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    setmat(o, m)
    if bev > 0:
        md = o.modifiers.new("Bevel", 'BEVEL'); md.width = bev; md.segments = seg; md.limit_method = 'ANGLE'
    return o

def mesh_from(name, verts, faces, mats, face_mats=None):
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.update()
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    for m in mats:
        me.materials.append(m)
    if face_mats:
        for p, i in zip(me.polygons, face_mats):
            p.material_index = i
    return o

def loft(name, rings, n=12, cap0=True, cap1=True, phase=0.0, center=(0.0, 0.0)):
    """
    Superficie de revolución generalizada a lo largo de Z. rings: (z, rx, ry, material[, exponente]); el material pinta la
    franja que va de ese anillo al siguiente. Exponente 2 = elipse; 4-6 = rectángulo redondeado. Radio 0 = punta (un vértice).
    """
    verts, faces, fm, mats = [], [], [], []
    def mi(m):
        if m not in mats:
            mats.append(m)
        return mats.index(m)
    idx = []
    for ring in rings:
        z, rx, ry, m = ring[:4]
        e = ring[4] if len(ring) > 4 else 2.0
        if rx < 1e-6 and ry < 1e-6:
            idx.append([len(verts)])
            verts.append((center[0], center[1], z))
            continue
        row = []
        for k in range(n):
            a = 2 * math.pi * (k + phase) / n
            c, s = math.cos(a), math.sin(a)
            x = rx * math.copysign(abs(c) ** (2 / e), c)
            y = ry * math.copysign(abs(s) ** (2 / e), s)
            row.append(len(verts))
            verts.append((center[0] + x, center[1] + y, z))
        idx.append(row)
    for i in range(len(rings) - 1):
        a, b = idx[i], idx[i + 1]
        m = mi(rings[i][3])
        for k in range(n):
            k1 = (k + 1) % n
            if len(a) == 1:
                faces.append((a[0], b[k1], b[k]))
            elif len(b) == 1:
                faces.append((a[k], a[k1], b[0]))
            else:
                faces.append((a[k], a[k1], b[k1], b[k]))
            fm.append(m)
    if cap0 and len(idx[0]) > 1:
        faces.append(tuple(reversed(idx[0]))); fm.append(mi(rings[0][3]))
    if cap1 and len(idx[-1]) > 1:
        faces.append(tuple(idx[-1])); fm.append(mi(rings[-2][3] if len(rings) > 1 else rings[-1][3]))
    return mesh_from(name, verts, faces, mats, fm)

def lathe(name, prof, n=12, **kw):
    """loft circular: prof = (z, r, material)."""
    return loft(name, [(z, r, r, m) for z, r, m in prof], n, **kw)

def recalc(o):
    bm = bmesh.new(); bm.from_mesh(o.data)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(o.data); bm.free()

def paint_vertex_colors(o):
    """Color de vértice = color del material de cada cara (StylizedLit pinta por vértice; alfa 1 = sin detalle)."""
    ca = o.data.color_attributes.get("Col") or o.data.color_attributes.new("Col", 'BYTE_COLOR', 'CORNER')
    for p in o.data.polygons:
        c = o.data.materials[p.material_index].diffuse_color
        for li in p.loop_indices:
            ca.data[li].color = (c[0], c[1], c[2], 1.0)

def paint_sector(o, m, a0, a1, z0, z1):
    """Pinta con el material m las caras cuyo centro cae en el sector de ángulo [a0, a1] (grados, alrededor de Z) y entre z0 y z1:
    brillos del vidrio que siguen la forma del frasco (no hay especular en Quest)."""
    if m not in list(o.data.materials):
        o.data.materials.append(m)
    mi = list(o.data.materials).index(m)
    for p in o.data.polygons:
        c = p.center
        a = math.degrees(math.atan2(c.y, c.x)) % 360
        if a0 <= a <= a1 and z0 <= c.z <= z1 and math.hypot(c.x, c.y) > 0.005:
            p.material_index = mi

def tufts(o, z_below, half_w, n, amp):
    """Mechones en la punta de un pincel chato: n ondas a lo ancho; los vértices debajo de z_below bajan o suben."""
    for v in o.data.vertices:
        if v.co.z < z_below:
            v.co.z -= amp * (0.5 + 0.5 * math.cos(math.pi * n * v.co.x / half_w))

def strands(xs, ry, z0, z1, m, w=0.0007):
    """Vetas del pelo: tiras finas pegadas a las dos caras anchas de las cerdas (van como calcos, sin contorno)."""
    out = []
    for i, x in enumerate(xs):
        for sy in (-1, 1):
            zz0 = z0 + (0.004 if i % 2 else 0.0)
            out.append(box((w, 0.0003, z1 - zz0), (x, sy * (ry + 0.0002), (zz0 + z1) / 2), m))
    return out

def tris(o):
    return sum(len(p.vertices) - 2 for p in o.data.polygons)

def ink_shell(src, name, t):
    """Casco del contorno: copia inflada t metros por la normal (suavizada) y con las caras dadas vuelta."""
    o = src.copy(); o.data = src.data.copy(); bpy.context.collection.objects.link(o)
    o.name = o.data.name = name
    bm = bmesh.new(); bm.from_mesh(o.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bm.normal_update()
    for v in bm.verts:
        v.co += v.normal * t
    bmesh.ops.reverse_faces(bm, faces=bm.faces)
    bm.to_mesh(o.data); bm.free()
    o.data.materials.clear(); o.data.materials.append(M["ink_line"])
    for p in o.data.polygons:
        p.material_index = 0
        p.use_smooth = True
    o.visible_shadow = False
    return o

def parent_keep(child, parent):
    child.parent = parent
    child.matrix_parent_inverse = parent.matrix_world.inverted()

EXPORTS = []    # (raíz, [hijos], archivo)
INFO = {}       # nombre -> dict con medidas de referencia para el doc

def finish(parts, name, ink=0.001, indicator=None, smooth_angle=40, extra_children=(), decals=()):
    """
    Une las partes en SM_<name>, agrega color de vértice, casco de tinta e indicador, y lo anota para exportar.
    decals: calcos chatos pegados a la superficie (manchas, estrellas, vetas): van en la malla pero NO en el casco del
    contorno (si no, cada mancha queda con un borde negro).
    """
    o = join(parts, name)
    recalc(o)
    smooth(o, smooth_angle)
    kids = []
    shell = ink_shell(o, name + "_Tinta", ink)
    paint_vertex_colors(shell)
    kids.append(shell)
    if decals:
        d = join(list(decals), name + "_Calcos")
        recalc(d)
        bpy.ops.object.select_all(action='DESELECT')
        o.select_set(True); d.select_set(True)
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.join()
        o.name = o.data.name = name
        smooth(o, smooth_angle)
    paint_vertex_colors(o)
    if indicator is not None:
        ind = join(indicator if isinstance(indicator, list) else [indicator], "InkIndicator")
        recalc(ind)
        smooth(ind, smooth_angle)
        for p in ind.data.polygons:
            p.material_index = 0
        ind.data.materials.clear(); ind.data.materials.append(M["indicator"])
        paint_vertex_colors(ind)
        kids.append(ind)
    for k in extra_children:
        kids.append(k)
    for k in kids:
        parent_keep(k, o)
    EXPORTS.append((o, kids, name))
    return o

def new_collection(name):
    c = bpy.data.collections.new(name)
    scene.collection.children.link(c)
    lc = bpy.context.view_layer.layer_collection.children[name]
    bpy.context.view_layer.active_layer_collection = lc
    return c

# ================================================================ «ANTES»: réplica de ToolModels.cs (para comparar)
# Se porta LowPolyMesh.Frustum/Box en espacio de Unity y se convierte (x, y, z)_Unity -> (-x, -z, y)_Blender.
def _u2b(p):
    return (-p[0], -p[2], p[1])

def ueuler(x=0.0, y=0.0, z=0.0):
    rx = Matrix.Rotation(math.radians(x), 4, 'X')
    ry = Matrix.Rotation(math.radians(y), 4, 'Y')
    rz = Matrix.Rotation(math.radians(z), 4, 'Z')
    return ry @ rx @ rz      # Quaternion.Euler de Unity: Z, después X, después Y

def utrs(t=(0, 0, 0), e=(0, 0, 0)):
    return Matrix.Translation(Vector(t)) @ ueuler(*e)

class OldMesh:
    """LowPolyMesh mínima: acumula caras con color (material) en espacio de Unity."""
    def __init__(self):
        self.v, self.f, self.fm, self.mats = [], [], [], []

    def _m(self, rgb):
        rgb = tuple(round(c, 3) for c in rgb)
        if rgb not in self.mats:
            self.mats.append(rgb)
        return self.mats.index(rgb)

    def poly(self, pts, rgb):
        base = len(self.v)
        for p in pts:
            self.v.append(_u2b(p))
        self.f.append(tuple(range(base, base + len(pts))))
        self.fm.append(self._m(rgb))

    def frustum(self, m, r0, r1, y0, y1, sides, rgb, cap_top=True, cap_bottom=False):
        P = lambda x, y, z: tuple(m @ Vector((x, y, z)))
        for i in range(sides):
            a0, a1 = i * 2 * math.pi / sides, (i + 1) * 2 * math.pi / sides
            b0 = P(math.cos(a0) * r0, y0, math.sin(a0) * r0); b1 = P(math.cos(a1) * r0, y0, math.sin(a1) * r0)
            t0 = P(math.cos(a0) * r1, y1, math.sin(a0) * r1); t1 = P(math.cos(a1) * r1, y1, math.sin(a1) * r1)
            if r1 > 1e-4:
                self.poly([b0, t0, t1, b1], rgb)
            else:
                self.poly([b0, t0, b1], rgb)
            if cap_top and r1 > 1e-4:
                self.poly([P(0, y1, 0), t1, t0], rgb)
            if cap_bottom:
                self.poly([P(0, y0, 0), b0, b1], rgb)

    def box(self, m, size, rgb):
        h = Vector(size) * 0.5
        P = lambda x, y, z: tuple(m @ Vector((x * h.x, y * h.y, z * h.z)))
        q = [((-1, 1, -1), (-1, 1, 1), (1, 1, 1), (1, 1, -1)), ((-1, -1, 1), (-1, -1, -1), (1, -1, -1), (1, -1, 1)),
             ((-1, -1, -1), (-1, 1, -1), (1, 1, -1), (1, -1, -1)), ((1, -1, 1), (1, 1, 1), (-1, 1, 1), (-1, -1, 1)),
             ((-1, -1, 1), (-1, 1, 1), (-1, 1, -1), (-1, -1, -1)), ((1, -1, -1), (1, 1, -1), (1, 1, 1), (1, -1, 1))]
        for quad in q:
            self.poly([P(*c) for c in quad], rgb)

    def build(self, name):
        mats = [mat(f"Old_{name}_{i}", c) for i, c in enumerate(self.mats)]
        o = mesh_from(name, self.v, self.f, mats, self.fm)
        bm = bmesh.new(); bm.from_mesh(o.data)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
        bm.to_mesh(o.data); bm.free()
        recalc(o)
        return o

I = Matrix.Identity(4)
GOLD_OLD, SILVER_OLD = (0.9, 0.72, 0.3), (0.75, 0.77, 0.82)

def old_pen():
    b = OldMesh(); wood = (0.27, 0.13, 0.32)
    b.frustum(I, 0.0012, 0.0055, -0.1, -0.078, 6, SILVER_OLD, False)
    b.frustum(I, 0.0068, 0.0068, -0.078, -0.056, 8, GOLD_OLD, False)
    b.frustum(I, 0.0065, 0.0088, -0.056, 0.088, 8, wood, False)
    for y in (-0.056, 0.01, 0.07):
        b.frustum(I, 0.0092, 0.0092, y, y + 0.004, 8, GOLD_OLD, False)
    b.frustum(I, 0.0088, 0.0035, 0.088, 0.102, 8, GOLD_OLD, True)
    b.frustum(I, 0.0098, 0.0098, -0.03, 0.02, 8, (0.12, 0.14, 0.30), False)   # ventana teñida (tinta normal)
    return b.build("Old_Pen")

def old_pencil():
    b = OldMesh(); paint = (0.93, 0.6, 0.18)
    b.frustum(I, 0.0007, 0.0028, -0.118, -0.106, 6, (0.2, 0.2, 0.24), False)
    b.frustum(I, 0.0028, 0.0074, -0.106, -0.082, 6, (0.88, 0.7, 0.46), False)
    b.frustum(I, 0.0074, 0.0074, -0.082, 0.07, 6, paint, False)
    for y in (-0.082, 0.05):
        b.frustum(I, 0.0079, 0.0079, y, y + 0.006, 6, (0.62, 0.2, 0.16), False)
    b.frustum(I, 0.0078, 0.0078, 0.07, 0.09, 8, SILVER_OLD, False)
    b.frustum(I, 0.008, 0.008, 0.076, 0.0795, 8, (0.55, 0.57, 0.62), False)
    b.frustum(I, 0.0068, 0.0064, 0.09, 0.106, 8, (0.93, 0.62, 0.66), True)
    b.frustum(I, 0.0081, 0.0081, -0.03, 0.02, 6, (0.12, 0.14, 0.30), False)
    return b.build("Old_Pencil")

def old_brush():
    b = OldMesh(); lac = (0.16, 0.45, 0.5); hair = (0.22, 0.09, 0.08)
    b.frustum(I, 0.0004, 0.0092, -0.14, -0.09, 8, hair, False)
    b.frustum(I, 0.0092, 0.0078, -0.09, -0.068, 8, hair, False)
    b.frustum(I, 0.0078, 0.0074, -0.068, -0.03, 8, SILVER_OLD, False)
    b.frustum(I, 0.0066, 0.0056, -0.03, 0.12, 8, lac, False)
    b.frustum(I, 0.0068, 0.0068, 0.0, 0.007, 8, GOLD_OLD, False)
    b.frustum(I, 0.0058, 0.0036, 0.12, 0.132, 8, GOLD_OLD, True)
    b.frustum(I, 0.0094, 0.0094, -0.125, -0.075, 8, (0.12, 0.14, 0.30), False)
    return b.build("Old_Brush")

def old_flat_brush():
    b = OldMesh(); lac = (0.22, 0.36, 0.68); bristle = (0.9, 0.82, 0.62)
    b.box(utrs((0, -0.112, 0)), (0.036, 0.044, 0.009), bristle)
    b.box(utrs((0, -0.139, 0)), (0.032, 0.01, 0.006), (0.3, 0.2, 0.16))
    b.box(utrs((0, -0.072, 0)), (0.04, 0.034, 0.014), SILVER_OLD)
    b.frustum(I, 0.0105, 0.0085, -0.056, -0.04, 8, SILVER_OLD, False)
    b.frustum(I, 0.0085, 0.0068, -0.04, 0.15, 8, lac, False)
    b.frustum(I, 0.0088, 0.0088, 0.04, 0.048, 8, GOLD_OLD, False)
    b.frustum(I, 0.007, 0.004, 0.15, 0.162, 8, GOLD_OLD, True)
    b.box(utrs((0, -0.112, 0)), (0.038, 0.034, 0.011), (0.12, 0.14, 0.30))
    return b.build("Old_FlatBrush")

def old_big_brush():
    b = OldMesh(); lac = (0.74, 0.24, 0.26); bristle = (0.92, 0.84, 0.62)
    b.box(utrs((0, -0.108, 0)), (0.078, 0.058, 0.018), bristle)
    b.box(utrs((0, -0.14, 0)), (0.07, 0.01, 0.014), (0.35, 0.26, 0.18))
    b.box(utrs((0, -0.05, 0)), (0.084, 0.046, 0.024), SILVER_OLD)
    for x in (-0.03, 0.03):
        b.frustum(utrs((x, -0.05, -0.0125), (-90, 0, 0)), 0.0045, 0.0045, 0, 0.003, 6, GOLD_OLD, True)
    b.frustum(I, 0.016, 0.0125, -0.03, -0.005, 8, SILVER_OLD, False)
    b.frustum(I, 0.0125, 0.0095, -0.005, 0.18, 8, lac, False)
    b.frustum(I, 0.0132, 0.0132, 0.06, 0.07, 8, GOLD_OLD, False)
    b.frustum(I, 0.0098, 0.0098, 0.18, 0.196, 8, (0.45, 0.14, 0.16), True)
    b.box(utrs((0, -0.108, 0)), (0.08, 0.046, 0.02), (0.12, 0.14, 0.30))
    return b.build("Old_BigBrush")

def old_eraser():
    b = OldMesh(); pink = (0.93, 0.62, 0.66)
    b.frustum(I, 0.02, 0.02, -0.04, 0.03, 8, pink, False, True)
    b.frustum(I, 0.0212, 0.0212, -0.04, 0.0, 8, (0.9, 0.88, 0.8), False)
    b.frustum(I, 0.0214, 0.0214, -0.025, -0.017, 8, (0.3, 0.4, 0.65), False)
    b.frustum(I, 0.02, 0.015, 0.03, 0.042, 8, pink, True)
    return b.build("Old_Eraser")

def old_rag():
    b = OldMesh(); cloth = (0.92, 0.87, 0.74); light = tuple(c + (1 - c) * 0.2 for c in cloth)
    b.box(utrs((0, 0.01, 0)), (0.11, 0.02, 0.09), cloth)
    b.box(utrs((0, 0.026, 0), (0, 22, 0)), (0.1, 0.02, 0.08), light)
    b.box(utrs((0, 0.04, 0), (0, -14, 0)), (0.08, 0.018, 0.07), cloth)
    b.box(utrs((0, 0.0105, 0.046)), (0.11, 0.012, 0.004), (0.3, 0.45, 0.7))
    return b.build("Old_Rag")

def old_portable(kind):
    b = OldMesh(); ink = INK_COLORS[kind]
    glass = tuple(g + (i - g) * 0.18 for g, i in zip((0.74, 0.84, 0.88), ink))
    cork, leather, leather_d = (0.66, 0.49, 0.31), (0.45, 0.27, 0.15), (0.32, 0.18, 0.1)
    b.frustum(I, 0.026, 0.034, 0, 0.008, 10, ink, False, True)
    b.frustum(I, 0.034, 0.036, 0.008, 0.04, 10, ink, False)
    b.frustum(I, 0.036, 0.031, 0.04, 0.054, 10, glass, False)
    b.frustum(I, 0.031, 0.015, 0.054, 0.064, 10, glass, False)
    b.frustum(I, 0.013, 0.013, 0.064, 0.075, 8, glass, False)
    b.frustum(I, 0.0165, 0.0165, 0.073, 0.078, 8, glass, True)
    b.frustum(I, 0.0145, 0.0128, 0.078, 0.097, 8, cork, True)
    b.frustum(I, 0.0142, 0.0142, 0.066, 0.069, 8, leather_d, False)
    tag = utrs((0.039, 0.046, 0), (0, 0, 6))
    b.box(utrs((0.026, 0.063, 0), (0, 0, -52)), (0.0025, 0.02, 0.0025), leather_d)
    b.box(tag, (0.004, 0.026, 0.02), leather)
    if kind == "Powerful":
        b.frustum(I, 0.0168, 0.0168, 0.0705, 0.0735, 8, GOLD_OLD, False)
        b.box(tag @ utrs((0.0025, 0, 0), (45, 0, 0)), (0.002, 0.012, 0.004), GOLD_OLD)
        b.box(tag @ utrs((0.0025, 0, 0), (-45, 0, 0)), (0.002, 0.012, 0.004), GOLD_OLD)
        c = tuple(x + (1 - x) * 0.25 for x in ink)
        b.frustum(I, 0.0372, 0.0372, 0.03, 0.036, 10, c, False)
        b.frustum(I, 0.0372, 0.0372, 0.012, 0.0155, 10, c, False)
    elif kind == "Resistant":
        wave = tuple(x + (1 - x) * 0.6 for x in ink)
        b.frustum(I, 0.0368, 0.0368, 0.017, 0.0195, 10, wave, False)
        b.frustum(I, 0.0368, 0.0368, 0.027, 0.0295, 10, wave, False)
        b.frustum(I, 0.006, 0.0075, 0.097, 0.101, 6, ink, False)
        b.frustum(I, 0.0075, 0, 0.101, 0.115, 6, ink, False)
        b.frustum(tag @ Matrix.Translation((0.0028, -0.004, 0)), 0.0045, 0, 0, 0.01, 5, wave, False, True)
    return b.build("Old_Portable" + kind)

def old_fixed(kind):
    b = OldMesh(); ink = INK_COLORS[kind]
    stone_l, stone_d, brass, glaze, quill = (0.68, 0.64, 0.57), (0.48, 0.45, 0.41), (0.78, 0.6, 0.28), (0.16, 0.13, 0.2), (0.95, 0.93, 0.86)
    b.frustum(I, 0.1, 0.096, 0, 0.026, 8, stone_d, True, True)
    b.frustum(I, 0.0975, 0.0975, 0.016, 0.021, 8, brass, False)
    b.frustum(I, 0.084, 0.078, 0.026, 0.042, 8, stone_l, True)
    b.frustum(I, 0.056, 0.066, 0.042, 0.074, 8, glaze, False)
    b.frustum(I, 0.066, 0.05, 0.074, 0.09, 8, glaze, False)
    b.frustum(I, 0.054, 0.054, 0.09, 0.098, 8, brass, True)
    b.frustum(I, 0.043, 0.043, 0.098, 0.1, 8, ink, True)
    for i in range(4):
        a = math.radians(i * 90 + 22.5)
        b.box(utrs((math.cos(a) * 0.099, 0.008, math.sin(a) * 0.099), (0, -i * 90 - 22.5, 0)), (0.006, 0.008, 0.012), brass)
    q = utrs((0.012, 0.094, 0.004), (8, 0, -18))
    b.frustum(q, 0.0028, 0.0018, 0, 0.17, 5, quill, True)
    b.box(q @ utrs((0.008, 0.12, 0), (0, 0, -4)), (0.016, 0.1, 0.0025), quill)
    b.box(q @ utrs((-0.005, 0.13, 0), (0, 0, 3)), (0.01, 0.08, 0.0022), tuple(a + (s - a) * 0.35 for a, s in zip(quill, stone_l)))
    return b.build("Old_Fixed" + kind)

OLD = {}   # nombre del tipo -> objeto «antes»

# ================================================================ 4. KIT DE ESCRITURA (nuevo)
# Cada herramienta: pocas piezas torneadas (loft) de 12-16 lados, sombreado suave con aristas duras donde cambia el material.
TINTA_MANO = 0.0010    # casco de tinta de las herramientas de mano: 1 mm (la pluma tiene 1,6 cm de grosor)

def kit():
    new_collection("Kit")
    B, BD, S = M["brass"], M["brass_dark"], M["steel"]

    # ------------------------------------------------ PLUMÍN CLÁSICO (Pen, pluma fina) — punta en z = -0.100, tope 0.102
    # Plumín de inmersión: plumín de acero con hombros, ranura y agujero; virola de latón moleteada; mango de madera violeta
    # torneado con cintura para los dedos, ventana de tinta engarzada entre dos anillos y remate de latón con una perla.
    wood, wood_d = M["pen_wood"], M["pen_wood_dark"]
    p = []
    nib = loft("Nib", [(-0.100, 0.0, 0.0, S), (-0.0975, 0.0012, 0.0006, S), (-0.091, 0.0032, 0.0014, S), (-0.0865, 0.0044, 0.0020, S),
                       (-0.083, 0.0040, 0.0024, S), (-0.078, 0.0052, 0.0034, S), (-0.075, 0.0054, 0.0042, S)], n=12)
    # el plumín es una teja: dorso convexo hacia -Y y panza casi plana (los vértices de +Y se aplastan); hombros en z = -0.0865
    for v in nib.data.vertices:
        if v.co.y > 0:
            v.co.y *= 0.25
    p.append(nib)
    p.append(box((0.0003, 0.0006, 0.0125), (0, -0.0011, -0.0935), M["steel_dark"]))          # ranura
    p.append(sphere(0.0008, (0, -0.0019, -0.0868), seg=8, rings=4, m=M["steel_dark"], scale=(1, 0.5, 1)))  # agujero de respiro
    p.append(lathe("Ferrule", [(-0.077, 0.0058, B), (-0.075, 0.0068, B), (-0.071, 0.0068, BD), (-0.0705, 0.0066, B),
                               (-0.066, 0.0066, BD), (-0.0655, 0.0068, B), (-0.058, 0.0070, B), (-0.056, 0.0072, B)], n=16))
    grip = [(-0.056, 0.0066, wood), (-0.050, 0.0061, wood), (-0.042, 0.0058, wood), (-0.034, 0.0063, wood),
            (-0.031, 0.0072, B), (-0.028, 0.0072, B), (-0.0275, 0.0070, wood), (0.0175, 0.0080, B),
            (0.018, 0.0084, B), (0.021, 0.0084, wood), (0.040, 0.0088, wood), (0.062, 0.0086, wood), (0.070, 0.0082, wood_d),
            (0.074, 0.0080, B), (0.078, 0.0082, B), (0.080, 0.0078, B), (0.090, 0.0060, B), (0.094, 0.0040, B), (0.095, 0.0, B)]
    p.append(lathe("Barrel", grip, n=16))
    p.append(sphere(0.0034, (0, 0, 0.0975), seg=10, rings=6, m=M["ink_Powerful"]))       # perla del remate
    for z in (0.045, 0.056):                                                             # dos filetes de latón
        p.append(lathe("Fillet", [(z, 0.0089, B), (z + 0.0025, 0.0089, B)], n=16, cap0=False, cap1=False))
    ind = lathe("Window", [(-0.0275, 0.0074, None), (-0.025, 0.0078, None), (0.015, 0.0082, None), (0.0175, 0.0079, None)], n=16)
    finish(p, "SM_ToolDipPen", TINTA_MANO, indicator=ind)
    INFO["SM_ToolDipPen"] = dict(tipo="Pen (alternativa)", punta=(0, -0.100, 0))

    # ------------------------------------------------ LÁPIZ (Pencil) — punta -0.118, tope 0.106
    # Hexágono de verdad (12 vértices: 6 aristas + 6 caras), borde de la pintura festoneado donde lo cortó el sacapuntas,
    # madera afilada, mina, bandas, marca dorada, virola con dos surcos y goma gastada.
    paint, band, pw = M["pencil_paint"], M["pencil_band"], M["pencil_wood"]
    R, RF = 0.0074, 0.0074 * math.cos(math.radians(30))
    def hexring(z, mat_, r=R, rf=RF, dz_corner=0.0):
        return [(z + (dz_corner if k % 2 == 0 else 0.0), (r if k % 2 == 0 else rf), mat_) for k in range(12)]
    # loft con anillos no planos: se arma a mano
    verts, faces, fm = [], [], []
    mats_ = [M["graphite"], pw, paint, band, M["brass"]]
    rows = []
    def add_row(spec):
        row = []
        for k, (z, r, _) in enumerate(spec):
            a = 2 * math.pi * k / 12
            row.append(len(verts)); verts.append((r * math.cos(a), r * math.sin(a), z))
        rows.append((row, spec[0][2]))
    tip_i = len(verts); verts.append((0, 0, -0.118))
    add_row([(-0.1125, 0.0016, M["graphite"])] * 12)
    add_row([(-0.107, 0.0029, pw)] * 12)
    add_row([(-0.088 if k % 2 == 0 else -0.084, 0.0058 if k % 2 == 0 else 0.0052, pw) for k in range(12)])
    add_row([(-0.0855 if k % 2 == 0 else -0.0815, R if k % 2 == 0 else RF, band) for k in range(12)])   # festón
    add_row(hexring(-0.0775, paint))
    for z, mm in ((-0.006, M["brass"]), (-0.003, paint), (0.046, band), (0.052, paint), (0.0695, paint)):
        add_row(hexring(z, mm))
    # franja dorada con la marca: un tramo corto
    for k in range(12):
        faces.append((tip_i, rows[0][0][(k + 1) % 12], rows[0][0][k])); fm.append(0)
    for i in range(len(rows) - 1):
        a, b_ = rows[i][0], rows[i + 1][0]
        m_i = mats_.index(rows[i][1]) if i > 0 else 0
        if i == 0:
            m_i = 0
        for k in range(12):
            faces.append((a[k], a[(k + 1) % 12], b_[(k + 1) % 12], b_[k])); fm.append(m_i)
    faces.append(tuple(rows[-1][0])); fm.append(mats_.index(paint))
    pencil_body = mesh_from("PencilBody", verts, faces, mats_, fm)
    p = [pencil_body]
    p.append(lathe("PFerrule", [(0.0695, 0.0080, S), (0.0745, 0.0080, S), (0.0750, 0.0076, M["steel_dark"]), (0.0770, 0.0076, S),
                                (0.0775, 0.0080, S), (0.0815, 0.0080, S), (0.0820, 0.0076, M["steel_dark"]), (0.0840, 0.0076, S),
                                (0.0845, 0.0080, S), (0.0900, 0.0080, S)], n=16))
    p.append(lathe("PEraser", [(0.0900, 0.0070, M["rubber"]), (0.1000, 0.0069, M["rubber"]), (0.1040, 0.0058, M["rubber_worn"]),
                               (0.1060, 0.0030, M["rubber_worn"]), (0.1062, 0.0, M["rubber_worn"])], n=16))
    # letras doradas: tres rayitas en una cara
    for j, z in enumerate((0.012, 0.020, 0.026)):
        p.append(box((0.0002, 0.0026, 0.004 if j != 1 else 0.006), (RF + 0.0001, 0, z), M["brass"]))
    ind = loft("PWindow", [(-0.012, 0.0079, 0.0079, None, 2.0), (0.012, 0.0079, 0.0079, None, 2.0)], n=6, phase=0.0)   # angosta: en el lápiz es una etiqueta
    finish(p, "SM_ToolPencil", TINTA_MANO, indicator=ind, smooth_angle=25)
    INFO["SM_ToolPencil"] = dict(tipo="Pencil", punta=(0, -0.118, 0))

    # ------------------------------------------------ PINCEL REDONDO (Brush) — punta -0.140, tope 0.132
    hair, root = M["hair_dark"], M["hair_root"]
    lac = M["lac_teal"]
    p = []
    p.append(lathe("Hair", [(-0.140, 0.0, hair), (-0.137, 0.0018, hair), (-0.128, 0.0050, hair), (-0.115, 0.0080, hair),
                            (-0.100, 0.0094, hair), (-0.088, 0.0090, hair), (-0.076, 0.0078, root), (-0.070, 0.0074, root)], n=14))
    p.append(lathe("BFerrule", [(-0.071, 0.0076, S), (-0.068, 0.0079, S), (-0.056, 0.0077, S), (-0.0555, 0.0072, M["steel_dark"]),
                                (-0.053, 0.0072, S), (-0.0525, 0.0076, S), (-0.040, 0.0073, S), (-0.0395, 0.0068, M["steel_dark"]),
                                (-0.0375, 0.0068, S), (-0.037, 0.0071, S), (-0.030, 0.0068, S)], n=16))
    p.append(lathe("BHandle", [(-0.030, 0.0062, lac), (-0.012, 0.0067, lac), (0.000, 0.0068, B), (0.007, 0.0068, lac),
                               (0.030, 0.0064, lac), (0.070, 0.0054, lac), (0.105, 0.0044, lac), (0.118, 0.0040, B),
                               (0.126, 0.0034, B), (0.131, 0.0018, B), (0.132, 0.0, B)], n=14))
    ind = lathe("BTip", [(-0.1405, 0.0, None), (-0.137, 0.0023, None), (-0.128, 0.0055, None), (-0.118, 0.0083, None),
                         (-0.112, 0.0090, None)], n=14, cap1=True)
    finish(p, "SM_ToolBrush", TINTA_MANO, indicator=ind)
    INFO["SM_ToolBrush"] = dict(tipo="Brush", punta=(0, -0.140, 0))

    # ------------------------------------------------ PINCEL PLANO (FlatBrush) — punta -0.144, tope 0.162
    # Cerdas claras en abanico con filo de cincel; virola que pasa de chata a redonda con el pliegue marcado; mango azul.
    hl = M["hair_light"]
    lac = M["lac_blue"]
    p = []
    fh = loft("FHair", [(-0.144, 0.0170, 0.0008, hl, 6), (-0.140, 0.0178, 0.0022, hl, 5), (-0.128, 0.0182, 0.0042, hl, 4),
                            (-0.110, 0.0180, 0.0050, hl, 4), (-0.096, 0.0172, 0.0050, root, 4), (-0.090, 0.0168, 0.0048, root, 4)], n=16)
    tufts(fh, -0.139, 0.0182, 4, 0.0016)
    p.append(fh)
    fdec = strands((-0.011, -0.004, 0.004, 0.011), 0.0050, -0.126, -0.098, M["hair_streak"], 0.0005)
    p.append(loft("FFerrule", [(-0.091, 0.0190, 0.0060, S, 5), (-0.088, 0.0200, 0.0068, S, 5), (-0.074, 0.0198, 0.0068, S, 5),
                               (-0.0735, 0.0192, 0.0064, M["steel_dark"], 5), (-0.071, 0.0192, 0.0064, S, 5),
                               (-0.0705, 0.0196, 0.0067, S, 5), (-0.060, 0.0150, 0.0080, S, 3), (-0.050, 0.0102, 0.0094, S, 2.2),
                               (-0.040, 0.0090, 0.0090, S, 2)], n=16))
    p.append(lathe("FHandle", [(-0.040, 0.0084, lac), (-0.010, 0.0088, lac), (0.040, 0.0086, B), (0.048, 0.0086, lac),
                               (0.090, 0.0078, lac), (0.140, 0.0068, lac), (0.150, 0.0066, B), (0.158, 0.0056, B),
                               (0.1615, 0.0030, B), (0.162, 0.0, B)], n=14))
    ind = loft("FTip", [(-0.1445, 0.0174, 0.0011, None, 6), (-0.140, 0.0182, 0.0025, None, 5), (-0.128, 0.0186, 0.0045, None, 4),
                        (-0.118, 0.0185, 0.0052, None, 4)], n=16)
    tufts(ind, -0.139, 0.0182, 4, 0.0016)
    finish(p, "SM_ToolFlatBrush", TINTA_MANO, indicator=ind, decals=fdec)
    INFO["SM_ToolFlatBrush"] = dict(tipo="FlatBrush", punta=(0, -0.144, 0))

    # ------------------------------------------------ BROCHA (BigBrush) — punta -0.145, tope 0.196
    # Cabeza ancha de cerda con mechones en la punta, virola chata con dos remaches y el canto doblado, cuello torneado
    # y mango rojo de pala con agujero para colgarla.
    lac, lacd = M["lac_red"], M["lac_red_dark"]
    p = []
    bh = loft("BigHair", [(-0.145, 0.0350, 0.0030, hl, 6), (-0.141, 0.0372, 0.0058, hl, 5), (-0.128, 0.0382, 0.0084, hl, 4),
                          (-0.105, 0.0380, 0.0094, hl, 4), (-0.088, 0.0372, 0.0092, root, 4), (-0.080, 0.0368, 0.0090, root, 4)], n=20)
    # mechones: la punta ondula un poco (3 ondas a lo ancho)
    for v in bh.data.vertices:
        if v.co.z < -0.139:
            pass
    tufts(bh, -0.139, 0.0382, 6, 0.0030)
    p.append(bh)
    bdec = strands((-0.030, -0.021, -0.012, -0.004, 0.004, 0.012, 0.021, 0.030), 0.0094, -0.128, -0.090, M["hair_streak"], 0.0007)
    p.append(loft("BigFerrule", [(-0.081, 0.0405, 0.0108, S, 6), (-0.078, 0.0420, 0.0120, S, 6), (-0.074, 0.0420, 0.0120, M["steel_dark"], 6),
                                 (-0.072, 0.0418, 0.0119, S, 6), (-0.040, 0.0410, 0.0118, S, 6), (-0.032, 0.0330, 0.0130, S, 4),
                                 (-0.024, 0.0180, 0.0140, S, 2.4), (-0.018, 0.0150, 0.0140, S, 2)], n=20))
    for x in (-0.026, 0.026):
        for sy in (-1, 1):
            p.append(sphere(0.0034, (x, sy * 0.0118, -0.058), seg=8, rings=4, m=B, scale=(1, 0.45, 1)))
    hp = [(-0.018, 0.0140, 0.0135, lac, 2), (-0.004, 0.0130, 0.0120, lac, 2), (0.010, 0.0130, 0.0120, B, 2), (0.018, 0.0130, 0.0120, lac, 2),
          (0.060, 0.0118, 0.0100, lac, 2.2), (0.120, 0.0130, 0.0085, lac, 2.6), (0.170, 0.0150, 0.0080, lacd, 3), (0.188, 0.0140, 0.0078, lacd, 3),
          (0.194, 0.0100, 0.0070, lacd, 2.4), (0.196, 0.0, 0.0, lacd)]
    handle = loft("BigHandle", hp, n=16)
    p.append(handle)
    # agujero para colgarla: anillo de latón pasante (no se perfora la malla: sale más barato)
    for sy in (-1, 1):
        p.append(cyl(0.0044, 0.0012, (0, sy * 0.0081, 0.176), rot=(math.pi / 2, 0, 0), v=12, m=M["brass"]))
        p.append(cyl(0.0028, 0.0013, (0, sy * 0.0083, 0.176), rot=(math.pi / 2, 0, 0), v=12, m=M["lac_red_dark"]))
    ind = loft("BigTip", [(-0.1455, 0.0354, 0.0034, None, 6), (-0.141, 0.0376, 0.0062, None, 5), (-0.128, 0.0386, 0.0088, None, 4),
                          (-0.118, 0.0386, 0.0096, None, 4)], n=20)
    for v in ind.data.vertices:
        if v.co.z < -0.139:
            pass
    tufts(ind, -0.139, 0.0382, 6, 0.0030)
    finish(p, "SM_ToolBigBrush", TINTA_MANO, indicator=ind, decals=bdec)
    INFO["SM_ToolBigBrush"] = dict(tipo="BigBrush", punta=(0, -0.145, 0))

    # ------------------------------------------------ GOMA (Eraser) — de -0.040 a 0.042, el lado que borra mira a +Z
    # Goma de miga en un estuche de papel con banda azul y estrella; el extremo usado está gastado y redondeado, con una
    # mancha de tinta.
    rb, rbw = M["rubber"], M["rubber_worn"]
    pa, pb = M["paper"], M["paper_blue"]
    p = []
    p.append(loft("Rubber", [(-0.040, 0.0190, 0.0190, rb, 4), (-0.0005, 0.0196, 0.0196, rb, 4), (0.026, 0.0196, 0.0196, rb, 4),
                             (0.034, 0.0185, 0.0185, rbw, 3.4), (0.039, 0.0160, 0.0160, rbw, 2.8), (0.0418, 0.0100, 0.0100, rbw, 2.4),
                             (0.0425, 0.0, 0.0, rbw)], n=16, phase=0.5))
    p.append(loft("Sleeve", [(-0.0405, 0.0204, 0.0204, pa, 4), (-0.026, 0.0206, 0.0206, pb, 4), (-0.0175, 0.0206, 0.0206, pa, 4),
                             (0.0005, 0.0204, 0.0204, pa, 4)], n=16, phase=0.5, cap0=False, cap1=False))
    # solapa del papel (la tapa de abajo, doblada) y estrella en una cara
    p.append(box((0.034, 0.034, 0.0012), (0, 0, -0.0408), pa, bev=0.003))
    star = [(0.0, 0.0)]
    for i in range(10):
        r_ = 0.0055 if i % 2 == 0 else 0.0023
        a = math.pi / 2 + i * math.pi / 5
        star.append((r_ * math.cos(a), r_ * math.sin(a)))
    sv = [(x, -0.0208, -0.008 + y) for x, y in star]
    dec = [mesh_from("EStar", sv, [(0, 1 + (i + 1) % 10, 1 + i) for i in range(10)], [M["brass"]]),
           sphere(0.0042, (0.007, 0.0, 0.0405), seg=8, rings=4, m=M["ink_Normal"], scale=(1.4, 1, 0.25))]   # estrella y mancha
    finish(p, "SM_ToolEraser", TINTA_MANO, smooth_angle=35, decals=dec)
    INFO["SM_ToolEraser"] = dict(tipo="Eraser", punta=(0, 0.044, 0))

    # ------------------------------------------------ TRAPO (Rag) — base en z = 0, alto ~0.047, punta (+Z) en 0.05
    # Un solo paño doblado en tres (en zeta, como un repasador): los pliegues son curvas de verdad, la guarda azul corre por
    # los dos bordes, la última capa queda corrida y con la punta caída, y lleva manchas de tinta.
    cl, cll, cs = M["cloth"], M["cloth_light"], M["cloth_stripe"]
    rnd = random.Random(5)
    TH, RF = 0.009, 0.009          # grosor del paño y radio de los pliegues
    path = []
    def flat(x0, x1, z, n):
        for i in range(n):
            path.append((x0 + (x1 - x0) * i / n, z))
    def arc(cx, cz, side, n):
        for i in range(n):
            a = -math.pi / 2 + math.pi * i / n
            path.append((cx + side * RF * math.cos(a), cz + RF * math.sin(a)))
    z1 = TH / 2 + 0.0005
    flat(0.054, -0.048, z1, 10); arc(-0.048, z1 + RF, -1, 6)
    flat(-0.048, 0.050, z1 + 2 * RF, 10); arc(0.050, z1 + 3 * RF, 1, 6)
    flat(0.050, -0.030, z1 + 4 * RF, 8)
    for i in range(4):                                          # punta que cae
        t = (i + 1) / 4
        path.append((-0.030 - 0.022 * t, z1 + 4 * RF - 0.010 * t * t))
    NY, SY = 8, 0.088
    vs, fs, fm = [], [], []
    for i, (x, z) in enumerate(path):
        layer_shift = 0.004 * math.sin(i * 0.21)                # las capas no quedan alineadas
        for j in range(NY + 1):
            y = -SY / 2 + SY * j / NY + layer_shift
            wob = 0.0013 * math.sin(x * 140 + y * 60 + i) + rnd.uniform(-0.0006, 0.0006)
            if j in (0, NY):                                    # borde ondulado
                y += rnd.uniform(-0.0015, 0.0015)
            vs.append((x, y, z + wob))
    for i in range(len(path) - 1):
        for j in range(NY):
            a = i * (NY + 1) + j
            fs.append((a, a + NY + 1, a + NY + 2, a + 1))
            fm.append(2 if j in (0, NY - 1) else (1 if 16 <= i < 34 else 0))
    rag = mesh_from("RagSheet", vs, fs, [cl, cll, cs], fm)
    sd = rag.modifiers.new("Grosor", 'SOLIDIFY'); sd.thickness = TH; sd.offset = 0; sd.use_rim = True
    bake(rag)
    p = [rag]
    ztop = z1 + 4 * RF + TH / 2
    dec = []
    for (x, y, r_) in ((0.020, -0.010, 0.0075), (-0.006, 0.018, 0.0045), (0.036, 0.020, 0.004)):
        dec.append(sphere(r_, (x, y, ztop + 0.0004), seg=8, rings=4, m=M["ink_Normal"], scale=(1.3, 1, 0.10)))
    finish(p, "SM_ToolRag", 0.0012, smooth_angle=60, decals=dec)
    INFO["SM_ToolRag"] = dict(tipo="Rag", punta=(0, 0.05, 0))

    # ------------------------------------------------ TINTEROS PORTÁTILES (3 clases, silueta distinta)
    # Base en z = 0, radio <= 0.037, alto <= 0.1 (CapsuleCollider de hoy). La mitad de abajo del frasco es la tinta (pintada,
    # no hay transparencia), con una línea más clara de menisco. Normal = frasco redondo; Poderosa = frasco facetado alto
    # con banda dorada y estrella; Resistente = calabaza con ondas grabadas y gota sobre el corcho.
    for kind in ("Normal", "Powerful", "Resistant"):
        ink_m, bot, hi, men = M["ink_" + kind], M["bottle_" + kind], M["bottle_hi_" + kind], M["meniscus_" + kind]
        cork, lea, lead = M["cork"], M["leather"], M["leather_dark"]
        p = []
        if kind == "Normal":
            prof = [(0.0, 0.026, ink_m), (0.003, 0.031, ink_m), (0.010, 0.0355, ink_m), (0.022, 0.0365, ink_m), (0.034, 0.0360, men),
                    (0.0365, 0.0358, bot), (0.046, 0.0335, bot), (0.054, 0.0280, bot), (0.060, 0.0190, bot), (0.0635, 0.0135, bot),
                    (0.073, 0.0130, bot), (0.0735, 0.0160, bot), (0.0775, 0.0162, bot), (0.078, 0.0128, bot)]
            body = lathe("Bottle", prof, n=16)
            neck_r = 0.0128
        elif kind == "Powerful":
            prof = [(0.0, 0.028, 0.028, ink_m, 2), (0.004, 0.0335, 0.0335, ink_m, 2), (0.040, 0.0335, 0.0335, men, 2),
                    (0.043, 0.0335, 0.0335, bot, 2), (0.058, 0.0330, 0.0330, bot, 2), (0.066, 0.0200, 0.0200, bot, 2),
                    (0.069, 0.0128, 0.0128, bot, 2), (0.0755, 0.0128, 0.0128, bot, 2), (0.0760, 0.0158, 0.0158, bot, 2),
                    (0.0800, 0.0158, 0.0158, bot, 2), (0.0805, 0.0125, 0.0125, bot, 2)]
            body = loft("Bottle", prof, n=8, phase=0.5)    # octógono: facetado
            neck_r = 0.0125
        else:
            prof = [(0.0, 0.024, ink_m), (0.003, 0.030, ink_m), (0.012, 0.0345, ink_m), (0.022, 0.0335, men), (0.0245, 0.0325, bot),
                    (0.032, 0.0260, bot), (0.038, 0.0240, bot), (0.046, 0.0262, bot), (0.054, 0.0240, bot), (0.062, 0.0160, bot),
                    (0.066, 0.0128, bot), (0.075, 0.0128, bot), (0.0755, 0.0156, bot), (0.0795, 0.0158, bot), (0.080, 0.0126, bot)]
            body = lathe("Bottle", prof, n=16)
            neck_r = 0.0126
        p.append(body)
        # brillo del vidrio: dos tiras claras verticales en el hombro (pintadas: no hay especular en Quest)
        top_z = 0.0778 if kind == "Normal" else 0.0803 if kind == "Powerful" else 0.0798
        p.append(lathe("Cork", [(top_z - 0.002, neck_r - 0.0006, cork), (top_z + 0.010, neck_r + 0.0002, cork),
                                (top_z + 0.016, neck_r + 0.0012, cork), (top_z + 0.0185, neck_r + 0.0004, cork),
                                (top_z + 0.0195, 0.0, cork)], n=12))
        p.append(lathe("Cord", [(0.0655, neck_r + 0.0016, lead), (0.0685, neck_r + 0.0016, lead)], n=12, cap0=False, cap1=False))
        # etiqueta de cuero colgada (al costado +X de Unity = -X de Blender)
        p.append(box((0.0025, 0.0025, 0.020), (-0.022, 0, 0.060), lead, rot=(0, math.radians(-38), 0)))
        tag = box((0.004, 0.020, 0.026), (-0.0385 if kind != "Resistant" else -0.0365, 0, 0.044), lea, rot=(0, math.radians(-6), 0), bev=0.0015)
        p.append(tag)
        sh = []
        if kind == "Normal":
            paint_sector(body, hi, 228, 252, 0.036, 0.058)
        elif kind == "Powerful":
            p.append(lathe("GoldBand", [(0.0700, 0.0140, B), (0.0735, 0.0140, B)], n=12, cap0=False, cap1=False))
            p.append(lathe("GoldFoot", [(0.0035, 0.0342, B), (0.0075, 0.0342, B)], n=8, cap0=False, cap1=False))
            sv = []
            for i in range(8):
                r_ = 0.0085 if i % 2 == 0 else 0.0030
                a = math.pi / 2 + i * math.pi / 4
                sv.append((-0.0408, r_ * math.cos(a), 0.044 + r_ * math.sin(a)))
            star_o = mesh_from("TagStar", sv + [(-0.0408, 0, 0.044)], [(8, (i + 1) % 8, i) for i in range(8)], [B])
            p.append(star_o)
            paint_sector(body, hi, 220, 230, 0.042, 0.064)
        else:
            wave_m = M["meniscus_" + kind]
            for z in (0.0105, 0.0165):
                p.append(lathe("Wave", [(z, 0.0350, wave_m), (z + 0.0022, 0.0350, wave_m)], n=16, cap0=False, cap1=False))
            p.append(lathe("Drop", [(top_z + 0.019, 0.0060, ink_m), (top_z + 0.0215, 0.0070, ink_m), (top_z + 0.0245, 0.0055, ink_m),
                                    (top_z + 0.0335, 0.0, ink_m)], n=8))
            dv = [(-0.0388, 0.0, 0.040), (-0.0388, 0.004, 0.044), (-0.0388, 0.0, 0.053), (-0.0388, -0.004, 0.044)]
            p.append(mesh_from("TagDrop", dv, [(0, 3, 2, 1)], [wave_m]))
            paint_sector(body, hi, 228, 252, 0.025, 0.060)
        # brillo pintado en el vidrio (paint_sector, arriba)
        finish(p, "SM_InkwellPortable" + kind, TINTA_MANO, smooth_angle=30 if kind == "Powerful" else 45)
        INFO["SM_InkwellPortable" + kind] = dict(tipo=f"Inkwell portátil {kind}", punta=None)

    # ------------------------------------------------ TINTEROS FIJOS (3 clases: solo cambia la tinta)
    # Pedestal octogonal de piedra en dos escalones con fleje y remaches de latón, tintero de cerámica esmaltada con
    # boca de latón y tinta a ras, portaplumas de latón al costado y una pluma de ganso clavada (raquis curvo y barbas
    # en tiras). Base en z = 0, radio 0.1, alto del cuerpo 0.1 (como el collider de hoy).
    for kind in ("Normal", "Powerful", "Resistant"):
        st, sd_, cer, cerl = M["stone"], M["stone_dark"], M["ceramic"], M["ceramic_light"]
        p = []
        p.append(loft("Plinth", [(0.0, 0.1000, 0.1000, sd_, 2), (0.003, 0.1000, 0.1000, sd_, 2), (0.016, 0.0985, 0.0985, sd_, 2),
                                 (0.021, 0.0985, 0.0985, sd_, 2), (0.026, 0.0950, 0.0950, sd_, 2)], n=8, phase=0.5))
        p.append(loft("Strap", [(0.0155, 0.1003, 0.1003, B, 2), (0.0215, 0.1003, 0.1003, B, 2)], n=8, phase=0.5, cap0=False, cap1=False))
        p.append(loft("Step", [(0.026, 0.0860, 0.0860, st, 2), (0.029, 0.0860, 0.0860, st, 2), (0.040, 0.0800, 0.0800, st, 2),
                               (0.0425, 0.0780, 0.0780, st, 2)], n=8, phase=0.5))
        for i in range(8):
            a = 2 * math.pi * (i + 0.5) / 8 * 1.0
            a = 2 * math.pi * i / 8 + math.pi / 8 * 0 + 2 * math.pi * 0.5 / 8
            ap = a
            rr = 0.1003 * math.cos(math.pi / 8)
            p.append(sphere(0.0028, (rr * math.cos(ap + math.pi / 8), rr * math.sin(ap + math.pi / 8), 0.0185), seg=8, rings=4, m=BD, scale=(1, 1, 1)))
        p.append(lathe("Pot", [(0.042, 0.056, cer), (0.050, 0.064, cer), (0.062, 0.067, cer), (0.072, 0.064, cerl),
                               (0.080, 0.058, cer), (0.088, 0.052, cer), (0.090, 0.0505, cer)], n=16))
        p.append(lathe("Mouth", [(0.0895, 0.0530, B), (0.0920, 0.0555, B), (0.0975, 0.0555, B), (0.0985, 0.0520, B),
                                 (0.0975, 0.0440, B), (0.0965, 0.0435, M["ink_" + kind]), (0.0965, 0.0, M["ink_" + kind])], n=16, cap1=False))
        # portaplumas: tubito de latón al costado del pedestal
        p.append(lathe("Holder", [(0.0425, 0.0090, B), (0.070, 0.0085, B), (0.071, 0.0100, B), (0.0745, 0.0100, B),
                                  (0.0745, 0.0068, BD), (0.050, 0.0068, BD)], n=12))
        p[-1].location = (0.0, 0.066, 0.0)
        bake(p[-1])
        # pluma de ganso: raquis curvo + barbas en dos tiras por lado (con muescas) que se afinan
        q_parts = []
        rachis = []
        for i in range(10):
            t = i / 9
            rachis.append((0.0, 0.016 * t * t, 0.170 * t))
        def along(t):
            i = min(8, int(t * 9)); f = t * 9 - i
            a, b_ = Vector(rachis[i]), Vector(rachis[i + 1])
            return a.lerp(b_, f)
        rv, rf = [], []
        for i, c in enumerate(rachis):
            r_ = 0.0026 * (1 - 0.6 * i / 9)
            for k in range(6):
                a = 2 * math.pi * k / 6
                rv.append((c[0] + r_ * math.cos(a), c[1] + r_ * math.sin(a), c[2]))
        for i in range(9):
            for k in range(6):
                k1 = (k + 1) % 6
                rf.append((i * 6 + k, i * 6 + k1, (i + 1) * 6 + k1, (i + 1) * 6 + k))
        rf.append(tuple(range(5, -1, -1))); rv.append((0, rachis[-1][1] + 0.002, 0.176))
        tip_i = len(rv) - 1
        for k in range(6):
            rf.append((54 + k, 54 + (k + 1) % 6, tip_i))
        q_parts.append(mesh_from("Rachis", rv, rf, [M["feather"]]))
        def vane(side, t0, t1, wmax, m_, notches=(), cup=0.0025, sweep=0.010):
            """Barbas de un lado: tres filas (raquis, medio abombado, borde) que se curvan hacia la punta; las muescas son
            entradas en V que separan mechones, como en la pluma de ave de verdad."""
            vs, fs = [], []
            N = 12
            for i in range(N + 1):
                u = i / N
                t = t0 + (t1 - t0) * u
                c = along(t)
                w = wmax * (math.sin(math.pi * min(1.0, u * 1.08)) ** 0.55) * (1 - 0.65 * u ** 3)
                if any(abs(u - n_) < 0.5 / N for n_ in notches):
                    w *= 0.45
                lift = sweep * (0.4 + u)                         # las barbas apuntan hacia la punta
                vs.append((c.x, c.y, c.z))
                vs.append((c.x + side * w * 0.5, c.y + cup, c.z + lift * 0.5))
                vs.append((c.x + side * w, c.y + cup * 0.3, c.z + lift))
            for i in range(N):
                a = i * 3
                for k in range(2):
                    q = (a + k, a + 3 + k, a + 4 + k, a + 1 + k)
                    fs.append(q if side > 0 else tuple(reversed(q)))
            o = mesh_from("Vane", vs, fs, [m_])
            sd = o.modifiers.new("G", 'SOLIDIFY'); sd.thickness = 0.0010; sd.offset = 0
            return o
        q_parts.append(vane(1, 0.24, 1.0, 0.030, M["feather"], notches=(0.42, 0.70)))
        q_parts.append(vane(-1, 0.28, 1.0, 0.018, M["feather_shade"], notches=(0.55,)))
        q_parts.append(vane(1, 0.14, 0.27, 0.010, M["feather_shade"], cup=0.001, sweep=0.006))   # plumón de abajo
        q_parts.append(vane(-1, 0.16, 0.30, 0.008, M["feather_shade"], cup=0.001, sweep=0.006))
        quill = join(q_parts, "Quill")
        quill.rotation_euler = (math.radians(-10), math.radians(16), math.radians(30))
        quill.location = (-0.010, -0.004, 0.090)
        bpy.ops.object.select_all(action='DESELECT'); quill.select_set(True); bpy.context.view_layer.objects.active = quill
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        p.append(quill)
        finish(p, "SM_InkwellFixed" + kind, 0.0015, smooth_angle=30)
        INFO["SM_InkwellFixed" + kind] = dict(tipo=f"Inkwell fijo {kind}", punta=None)

    # ------------------------------------------------ PLUMA DE COCO como herramienta (Pen) — W1
    # Se importa WHA_CocoPen.fbx (fuente: wha_props.py, ya en «latón pintado») y se lleva a las medidas de Pen: largo 0,202 m
    # (punta en z = -0.100, tope 0.102), a lo largo de +Z. Las caras decoradas quedan mirando a ±X. El indicador de tinta es
    # una gema de cristal en el rombo hueco del lóbulo chico, de los dos lados.
    path = os.path.join(WHA_FBX, "WHA_CocoPen.fbx")
    if os.path.exists(path):
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=path, bake_space_transform=True)
        imported = [o for o in bpy.data.objects if o not in before]
        src = next(o for o in imported if o.type == 'MESH' and not o.name.endswith("_Tinta"))
        for o in imported:
            if o is not src:
                bpy.data.objects.remove(o, do_unlink=True)
        src.parent = None
        bpy.ops.object.select_all(action='DESELECT'); src.select_set(True); bpy.context.view_layer.objects.active = src
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        xs = [v.co.x for v in src.data.vertices]
        L0 = max(xs) - min(xs)                         # 0,25 m, punta en x = 0, cuerpo hacia -X
        k = 0.202 / L0
        src.data.transform(Matrix.Translation((0, 0, -0.100)) @ Matrix.Rotation(math.radians(90), 4, 'Y') @ Matrix.Scale(k, 4))
        # materiales del FBX -> los mismos objetos (sus colores ya vienen de wha_props)
        for m in src.data.materials:
            m.diffuse_color = tuple(m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value) if m.use_nodes else m.diffuse_color
        t48 = -0.100 + k * (L0 - 0.48 * L0)            # centro del rombo (t = 48 de 100)
        zk = 0.42 * 9.1 * 0.0025 * k                   # media cara del lóbulo chico (perfil de wha_props: ZK * medio ancho)
        gems = [sphere(0.0042 * k / 0.808, (side * (zk + 0.0002), 0, t48), seg=10, rings=6, scale=(0.35, 1, 1)) for side in (1, -1)]
        finish([src], "SM_ToolPen_Coco", TINTA_MANO, indicator=gems, smooth_angle=35)
        INFO["SM_ToolPen_Coco"] = dict(tipo="Pen", punta=(0, -0.100, 0))

    # ------------------------------------------------ «antes»
    for name, fn in (("SM_ToolDipPen", old_pen), ("SM_ToolPencil", old_pencil), ("SM_ToolBrush", old_brush),
                     ("SM_ToolFlatBrush", old_flat_brush), ("SM_ToolBigBrush", old_big_brush), ("SM_ToolEraser", old_eraser),
                     ("SM_ToolRag", old_rag)):
        OLD[name] = fn()
    for kind in ("Normal", "Powerful", "Resistant"):
        OLD["SM_InkwellPortable" + kind] = old_portable(kind)
        OLD["SM_InkwellFixed" + kind] = old_fixed(kind)
    for o in OLD.values():
        sh = ink_shell(o, o.name + "_Tinta", TINTA_MANO if "Fixed" not in o.name else 0.0015)
        parent_keep(sh, o)

if FAMILY in ("kit", "todo"):
    kit()

# ================================================================ utilidades de las familias 2 y 3
def ub(x, y, z):
    """Punto de Unity -> Blender (x, y, z) -> (-x, -z, y)."""
    return Vector((-x, -z, y))

def sweep(name, pts, sec, seg_mats, cap0=True, cap1=True, scale=None):
    """
    Barre una sección a lo largo de un camino horizontal-ish. pts: Vector (Blender); sec: (u, v) con u hacia afuera
    (horizontal, a la derecha del avance) y v hacia arriba; seg_mats: material por tramo (lista o uno solo).
    scale: factor por punto (u, v) para afinar puntas.
    """
    n = len(sec)
    verts, faces, fm, mats = [], [], [], []
    def mi(m):
        if m not in mats:
            mats.append(m)
        return mats.index(m)
    for i, p in enumerate(pts):
        t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        side = t.cross(Vector((0, 0, 1)))
        side = side.normalized() if side.length > 1e-6 else Vector((1, 0, 0))
        up = side.cross(t).normalized()
        su, sv = scale[i] if scale else (1.0, 1.0)
        for u, v in sec:
            verts.append(tuple(p + side * u * su + up * v * sv))
    for i in range(len(pts) - 1):
        m = mi(seg_mats[i] if isinstance(seg_mats, list) else seg_mats)
        for k in range(n):
            a, b = i * n + k, i * n + (k + 1) % n
            faces.append((a, b, b + n, a + n)); fm.append(m)
    first = seg_mats[0] if isinstance(seg_mats, list) else seg_mats
    lastm = seg_mats[-1] if isinstance(seg_mats, list) else seg_mats
    if cap0:
        faces.append(tuple(reversed(range(n)))); fm.append(mi(first))
    if cap1:
        base = (len(pts) - 1) * n
        faces.append(tuple(base + k for k in range(n))); fm.append(mi(lastm))
    o = mesh_from(name, verts, faces, mats, fm)
    recalc(o)
    return o

def along_y(o, loc):
    """Lleva una pieza hecha con loft (eje Z, radio X, radio Y) a lo largo de Y: radio X -> Z de Blender, radio Y -> X."""
    o.data.transform(Matrix.Translation(loc) @ Matrix(((0, 1, 0, 0), (0, 0, 1, 0), (1, 0, 0, 0), (0, 0, 0, 1))))
    return o

def rrect(w, h, e=5.0, n=12):
    """Sección de rectángulo redondeado (superelipse), ancho w (u) y alto h (v)."""
    out = []
    for k in range(n):
        a = 2 * math.pi * (k + 0.5) / n
        c, s = math.cos(a), math.sin(a)
        out.append((w / 2 * math.copysign(abs(c) ** (2 / e), c), h / 2 * math.copysign(abs(s) ** (2 / e), s)))
    return out

# ================================================================ ACCESORIOS: cinturón, lentes y sellos
def old_belt():
    b = OldMesh()
    H, T, CI, CO, TURNS, SEG, TAIL = 0.042, 0.009, 0.045, 0.12, 1.75, 16, 0.11
    leather, top, dark, pouch_l, stitch = (0.47, 0.28, 0.15), (0.58, 0.37, 0.21), (0.33, 0.19, 0.1), (0.55, 0.36, 0.2), (0.86, 0.78, 0.6)
    brass, brass_t = (0.84, 0.64, 0.24), (0.96, 0.8, 0.38)
    total = TURNS * 2 * math.pi
    R = lambda a: CI + (CO - CI) * a / total
    P = lambda a, y: Vector((math.cos(a) * R(a), y, math.sin(a) * R(a)))
    def look(d, up=Vector((0, 1, 0))):
        z = d.normalized(); x = up.cross(z).normalized(); y = z.cross(x)
        m = Matrix.Identity(4)
        for r in range(3):
            m[r][0], m[r][1], m[r][2] = x[r], y[r], z[r]
        return m
    def strap(f, t):
        d = t - f
        if d.length < 1e-4:
            return
        b.box(Matrix.Translation((f + t) / 2) @ look(d), (T, H, d.length + 0.004), leather)
    segs = math.ceil(SEG * TURNS); y = H / 2
    prev = P(0, y)
    for i in range(1, segs + 1):
        nxt = P(total * i / segs, y); strap(prev, nxt); prev = nxt
    before = P(total * (segs - 1) / segs, y)
    tdir = (prev - before).normalized(); tend = prev + tdir * TAIL
    strap(prev, tend)
    m = Matrix.Translation(tend + tdir * (0.046 / 2 - 0.004)) @ look(tdir)
    for (yy, zz, s) in ((0.026, 0, (0.016, 0.008, 0.046)), (-0.026, 0, (0.016, 0.008, 0.046)), (0, 0.019, (0.016, 0.06, 0.008)), (0, -0.019, (0.016, 0.06, 0.008))):
        b.box(m @ Matrix.Translation((0, yy, zz)), s, brass)
    for ang in (0.95 * math.pi, 1.55 * math.pi):
        a = min((TURNS - 1) * 2 * math.pi + ang, total - 0.2)
        out = Vector((math.cos(a), 0, math.sin(a)))
        c = out * (R(a) + T / 2 + 0.019) + Vector((0, 0.031, 0))
        mm = Matrix.Translation(c) @ look(out)
        b.box(mm, (0.075, 0.062, 0.038), pouch_l)
        b.box(mm @ Matrix.Translation((0, 0.035, 0.002)), (0.081, 0.008, 0.044), dark)
        b.box(mm @ Matrix.Translation((0, 0.019, 0.023)), (0.081, 0.03, 0.007), dark)
        b.box(mm @ Matrix.Translation((0, 0.007, 0.028)), (0.012, 0.012, 0.006), brass)
    return b.build("Old_Belt")

def old_lenses():
    b = OldMesh(); wood, brass, lens = (0.42, 0.28, 0.18), (0.84, 0.64, 0.24), (0.25, 0.55, 0.75)
    b.box(utrs((0, 0.01, 0)), (0.16, 0.02, 0.12), wood)
    b.box(utrs((0, 0.08, 0)), (0.03, 0.12, 0.03), wood)
    b.box(utrs((0, 0.145, 0)), (0.15, 0.015, 0.03), brass)
    for s in (-0.042, 0.042):
        b.frustum(utrs((s, 0.185, 0), (90, 0, 0)), 0.036, 0.036, -0.004, 0.004, 12, brass, True, True)
        b.frustum(utrs((s, 0.185, -0.001), (90, 0, 0)), 0.03, 0.03, -0.005, 0.005, 12, lens, True, True)
    b.box(utrs((0, 0.195, 0)), (0.02, 0.008, 0.008), brass)
    return b.build("Old_Lenses")

def old_stamp(r, tag):
    b = OldMesh()
    b.frustum(I, r, r, 0, 0.035, 12, (0.36, 0.22, 0.15), True, True)
    b.frustum(I, r * 0.92, r * 0.92, -0.006, 0, 12, (0.32, 0.18, 0.42), False, True)
    b.frustum(utrs((0, 0.035, 0)), 0.025, 0.02, 0, 0.1, 8, (0.45, 0.3, 0.2))
    b.frustum(utrs((0, 0.135, 0)), 0.035, 0, 0, 0.03, 8, (0.95, 0.78, 0.35), False, True)
    return b.build("Old_Stamp" + tag)

def accesorios():
    new_collection("Accesorios")
    B, BD = M["brass"], M["brass_dark"]
    lea = mat("WHA_BeltLeather", (0.47, 0.28, 0.15))
    lea_t = mat("WHA_BeltLeatherTop", (0.58, 0.37, 0.21))
    lea_d = mat("WHA_BeltLeatherDark", (0.33, 0.19, 0.10))
    pouch_m = mat("WHA_PouchLeather", (0.55, 0.36, 0.20))
    stitch = mat("WHA_LeatherStitch", (0.90, 0.82, 0.62))

    # ------------------------------------------------ CINTURÓN (Belt) — origen en el centro de la espiral, sobre la mesa
    # Misma espiral que MapBelt (1,75 vueltas de 4,5 a 12 cm, tira de 4,2 × 0,9 cm, punta de 11 cm con hebilla), pero la tira
    # es curva y con cantos redondeados, con pespunte claro en los dos bordes, agujeros, pasador y presilla. Lleva las dos
    # bolsitas y, nuevo, tres cartuchos de tinta (Normal, Poderosa, Resistente) en presillas: es lo que el cinturón permite llevar.
    H, T, CI, CO, TURNS, TAIL = 0.042, 0.009, 0.045, 0.12, 1.75, 0.11
    total = TURNS * 2 * math.pi
    R = lambda a: CI + (CO - CI) * a / total
    def cp(a, y=H / 2, dr=0.0):      # punto de la espiral (Unity) -> Blender
        r = R(a) + dr
        return ub(math.cos(a) * r, y, math.sin(a) * r)
    NS = 42
    pts = [cp(total * i / NS) for i in range(NS + 1)]
    tdir = (pts[-1] - pts[-2]).normalized()
    tail_pts = [pts[-1] + tdir * (TAIL * k / 6) for k in range(1, 7)]
    tip = [pts[-1] + tdir * (TAIL + 0.008), pts[-1] + tdir * (TAIL + 0.013)]
    allp = pts + tail_pts + tip
    scale = [(1, 1)] * (len(pts) + len(tail_pts)) + [(1, 0.7), (1, 0.25)]
    strap = sweep("Strap", allp, rrect(T, H, 5, 10), lea, scale=scale)
    p = [strap]
    dec = []
    # pespunte: cintas finas apenas afuera de la cara exterior, en los dos bordes; tramos alternados = puntadas
    for vv in (H / 2 - 0.006, -H / 2 + 0.006):
        sp = [q + Vector((0, 0, vv)) for q in allp[:-3]]
        mats_ = [stitch if i % 2 == 0 else lea for i in range(len(sp) - 1)]
        ribbon_v, ribbon_f, fm_ = [], [], []
        for i, q in enumerate(sp):
            t = (sp[min(i + 1, len(sp) - 1)] - sp[max(i - 1, 0)]).normalized()
            out = t.cross(Vector((0, 0, 1))).normalized() * (T / 2 + 0.0004)
            if out.length == 0:
                continue
            ribbon_v += [tuple(q + out + Vector((0, 0, 0.0009))), tuple(q + out - Vector((0, 0, 0.0009)))]
        for i in range(len(sp) - 1):
            a = 2 * i
            ribbon_f.append((a, a + 2, a + 3, a + 1)); fm_.append(0 if i % 2 == 0 else 1)
        dec.append(mesh_from("Stitch", ribbon_v, ribbon_f, [stitch, lea_t], fm_))
    # agujeros de la hebilla (en la punta, cara exterior)
    out_t = tdir.cross(Vector((0, 0, 1))).normalized()
    for k in range(3):
        c = pts[-1] + tdir * (0.03 + k * 0.022) + out_t * (T / 2 + 0.0003)
        h_ = cyl(0.0028, 0.0006, tuple(c), v=8, m=lea_d)
        h_.rotation_euler = out_t.to_track_quat('Z', 'Y').to_euler()
        dec.append(h_)
    # hebilla: marco de latón redondeado, parado al final de la punta, con pasador; presilla de cuero
    bc = tip[-1] + tdir * 0.019
    frame_pts = []
    L_, Hh = 0.040, 0.056
    for k in range(16):
        a = 2 * math.pi * k / 16
        c, s = math.cos(a), math.sin(a)
        frame_pts.append(bc + tdir * (L_ / 2 * math.copysign(abs(c) ** 0.4, c)) + Vector((0, 0, H / 2 + Hh / 2 * math.copysign(abs(s) ** 0.4, s))))
    frame_pts.append(frame_pts[0])
    p.append(sweep("Buckle", frame_pts, [(0.0035 * math.cos(2 * math.pi * k / 6), 0.0035 * math.sin(2 * math.pi * k / 6)) for k in range(6)], B, cap0=False, cap1=False))
    prong = cyl(0.0022, 0.040, tuple(bc + Vector((0, 0, H / 2))), v=6, m=BD)
    prong.rotation_euler = tdir.to_track_quat('Z', 'Y').to_euler(); p.append(prong)
    keeper_c = pts[-1] + tdir * 0.095
    kp = sweep("Keeper", [keeper_c - tdir * 0.006, keeper_c + tdir * 0.006], rrect(T + 0.006, H + 0.006, 5, 12), lea_d)
    p.append(kp)
    # bolsitas sobre la vuelta exterior
    def on_outer(ang, depth, height):
        a = min((TURNS - 1) * 2 * math.pi + ang, total - 0.2)
        r = R(a) + T / 2 + depth / 2
        c = ub(math.cos(a) * r, height / 2, math.sin(a) * r)
        outw = ub(math.cos(a), 0, math.sin(a)).normalized()
        return c, outw
    for k, ang in enumerate((0.95 * math.pi, 1.55 * math.pi)):
        W_, Hh_, D_ = 0.075, 0.062, 0.036
        c, outw = on_outer(ang, D_, Hh_)
        rot = outw.to_track_quat('Y', 'Z').to_euler()      # +Y local mira hacia afuera
        body = box((W_, D_, Hh_), (0, 0, 0), pouch_m, bev=0.008, seg=2)
        flap = box((W_ + 0.004, D_ + 0.006, 0.006), (0, 0.001, Hh_ / 2 + 0.002), lea_d, bev=0.003, seg=2)
        flap2 = box((W_ + 0.004, 0.006, 0.030), (0, D_ / 2 + 0.003, Hh_ / 2 - 0.013), lea_d, bev=0.003, seg=2)
        btn = cyl(0.0065, 0.004, (0, D_ / 2 + 0.0065, Hh_ / 2 - 0.022), rot=(math.pi / 2, 0, 0), v=10, m=B)
        part = join([body, flap, flap2, btn], "Pouch")
        part.rotation_euler = rot; part.location = c
        p.append(part)
        sd = box((W_ - 0.014, 0.0006, 0.0016), (0, D_ / 2 + 0.0004, -Hh_ / 2 + 0.008), stitch)
        sd.rotation_euler = rot; sd.location = c + outw * 0.0 + Vector((0, 0, 0))
        sd.location = c
        dec.append(sd)
    # tres cartuchos de tinta en presillas (vuelta exterior)
    for k, (ang, kind) in enumerate(((0.12 * math.pi, "Normal"), (0.32 * math.pi, "Powerful"), (0.52 * math.pi, "Resistant"))):
        c, outw = on_outer(ang, 0.020, 0.054)
        rot = outw.to_track_quat('Y', 'Z').to_euler()
        vial = lathe("Vial", [(-0.027, 0.0080, M["ink_" + kind]), (-0.004, 0.0085, M["ink_" + kind]), (0.000, 0.0085, M["bottle_" + kind]),
                              (0.014, 0.0080, M["bottle_" + kind]), (0.018, 0.0045, M["bottle_" + kind]), (0.021, 0.0045, M["cork"]),
                              (0.029, 0.0042, M["cork"]), (0.030, 0.0, M["cork"])], n=10)
        loop = box((0.024, 0.020, 0.014), (0, -0.002, -0.010), lea_d, bev=0.003, seg=1)
        part = join([vial, loop], "Cartridge")
        part.rotation_euler = rot; part.location = c + Vector((0, 0, 0.000))
        p.append(part)
    finish(p, "SM_Belt", 0.0012, smooth_angle=40, decals=dec)
    INFO["SM_Belt"] = dict(tipo="Belt (MapBelt)", punta=None)
    OLD["SM_Belt"] = old_belt()

    # ------------------------------------------------ LENTES DE TINTA (InkLenses) — dos FBX como hoy: soporte y lentes
    # SM_LensStand: origen = LabLenses (piso del soporte). SM_InkLenses: origen = LensesVisual (0; 0,15; 0 del soporte),
    # vidrios en (±0,042; 0,035; 0) mirando a ±Z de Unity, como hoy, así InkLenses y el collider quedan iguales.
    lens_m = mat("WHA_LensTint", (0.25, 0.55, 0.75))
    lens_hi = mat("WHA_LensTintShine", (0.72, 0.88, 0.96))
    wood = mat("WHA_StandWood", (0.42, 0.28, 0.18))
    wood_d = mat("WHA_StandWoodDark", (0.30, 0.19, 0.12))
    p = []
    for s in (-0.042, 0.042):
        c = ub(s, 0.035, 0)
        rim = bpy.ops.mesh.primitive_torus_add(major_radius=0.0335, minor_radius=0.0028, major_segments=24, minor_segments=6,
                                               location=tuple(c), rotation=(math.pi / 2, 0, 0))
        p.append(setmat(last(), B))
        lens = cyl(0.0318, 0.0026, tuple(c), rot=(math.pi / 2, 0, 0), v=24, m=lens_m)
        p.append(lens)
    # puente en arco y plaquetas
    br = []
    for k in range(9):
        t = k / 8
        x = -0.0085 + 0.017 * t
        br.append(ub(x, 0.050 + 0.007 * math.sin(math.pi * t), 0))
    p.append(sweep("Bridge", br, [(0.0022 * math.cos(2 * math.pi * k / 6), 0.0022 * math.sin(2 * math.pi * k / 6)) for k in range(6)], B))
    for s in (-1, 1):
        p.append(sphere(0.0035, tuple(ub(s * 0.013, 0.022, -0.006)), seg=8, rings=4, m=lens_hi, scale=(0.6, 1, 1)))
    # patillas plegadas detrás de los vidrios, con la punta curva
    for s in (-1, 1):
        tp = [ub(s * 0.077, 0.040, 0.0), ub(s * 0.080, 0.040, -0.008), ub(s * 0.060, 0.039, -0.012), ub(-s * 0.040, 0.038, -0.013),
              ub(-s * 0.052, 0.030, -0.014), ub(-s * 0.050, 0.022, -0.015)]
        p.append(sweep("Temple", tp, [(0.0018 * math.cos(2 * math.pi * k / 6), 0.0018 * math.sin(2 * math.pi * k / 6)) for k in range(6)], B))
        p.append(cyl(0.0035, 0.008, tuple(ub(s * 0.0765, 0.040, -0.002)), v=8, m=BD))   # bisagra
    dec = []
    for s in (-0.042, 0.042):     # brillo en los vidrios (cara de -Z de Unity = +Y de Blender, y la otra)
        for face in (1, -1):
            g = cyl(0.009, 0.0004, tuple(ub(s - 0.010, 0.046, face * 0.0015)), rot=(math.pi / 2, 0, 0), v=8, m=lens_hi)
            g.scale = (1, 0.45, 1); dec.append(g)
    finish(p, "SM_InkLenses", 0.0008, smooth_angle=35, decals=dec)
    INFO["SM_InkLenses"] = dict(tipo="LensesVisual (InkLenses)", punta=None)
    # soporte: base tallada, poste torneado y travesaño de latón con dos ganchitos; misma altura (apoyo a 0,1525)
    p = []
    p.append(loft("Base", [(0.0, 0.080, 0.060, wood_d, 4), (0.004, 0.082, 0.062, wood_d, 4), (0.012, 0.078, 0.058, wood, 4),
                           (0.018, 0.068, 0.050, wood, 4), (0.021, 0.060, 0.044, wood, 4)], n=24))
    p.append(lathe("Post", [(0.020, 0.018, wood), (0.030, 0.012, wood), (0.045, 0.015, wood_d), (0.052, 0.010, wood),
                            (0.110, 0.0085, wood), (0.125, 0.012, wood_d), (0.132, 0.009, wood), (0.140, 0.010, B), (0.146, 0.010, B)], n=12))
    bar = sweep("Bar", [ub(-0.075, 0.147, 0), ub(0.075, 0.147, 0)], rrect(0.012, 0.010, 4, 10), B)
    p.append(bar)
    for s in (-1, 1):
        p.append(sphere(0.0055, tuple(ub(s * 0.077, 0.150, 0)), seg=10, rings=6, m=B))
    finish(p, "SM_LensStand", 0.0012, smooth_angle=35)
    INFO["SM_LensStand"] = dict(tipo="Stand de LabLenses", punta=None)
    OLD["SM_InkLenses"] = old_lenses()

    # ------------------------------------------------ SELLOS (Stamp) — dos piezas para que sirvan todos los tamaños
    # SM_StampBase: la base con la cara que estampa, de RADIO 1 en el plano (X/Z de Unity) y alto real en metros: el código la
    # escala en X y Z por r = max(diámetro/2; 0,04), igual que hoy. Madera con canto moldurado, fleje de latón y goma violeta
    # con el borde en relieve. SM_StampHandle: el mango, de tamaño fijo (como hoy), desde y = 0,035: torneado, virola y pomo.
    rub = mat("WHA_StampRubber", (0.32, 0.18, 0.42))
    rub_d = mat("WHA_StampRubberDark", (0.22, 0.12, 0.30))
    swood = mat("WHA_StampWood", (0.50, 0.31, 0.19))
    swood_l = mat("WHA_StampWoodLight", (0.62, 0.41, 0.25))
    hwood = mat("WHA_StampHandleWood", (0.56, 0.37, 0.23))
    knob = mat("WHA_StampKnobBrass", (0.95, 0.78, 0.35))
    # La base se modela con radio 0,1 (sello M) para el render y se normaliza a radio 1 al final (solo X/Y de Blender).
    RB = 0.1
    base = []
    base.append(lathe("Wood", [(0.000, RB * 0.985, swood), (0.004, RB, swood), (0.012, RB, BD), (0.0125, RB * 1.008, B),
                               (0.0185, RB * 1.008, B), (0.019, RB, swood), (0.028, RB, swood_l), (0.033, RB * 0.97, swood_l),
                               (0.035, RB * 0.90, swood_l), (0.035, 0.0, swood_l)], n=24))
    base.append(lathe("Rubber", [(-0.006, RB * 0.92, rub), (-0.0005, RB * 0.92, rub), (0.0, RB * 0.92, rub)], n=24, cap1=False))
    # borde en relieve y anillo interior de la cara (lo que deja la marca del círculo)
    base.append(lathe("Rim", [(-0.0075, RB * 0.90, rub_d), (-0.0075, RB * 0.86, rub_d), (-0.006, RB * 0.86, rub_d)], n=24, cap0=False, cap1=False))
    base.append(lathe("Ring", [(-0.0070, RB * 0.55, rub_d), (-0.0070, RB * 0.50, rub_d), (-0.006, RB * 0.50, rub_d)], n=24, cap0=False, cap1=False))
    sb = finish(base, "SM_StampBase", 0.0012, smooth_angle=35)
    for o in [sb] + list(sb.children):                  # radio 1 en el plano: el código lo escala por r
        o.data.transform(Matrix.Diagonal((1 / RB, 1 / RB, 1, 1)))
    # mango
    h = []
    h.append(lathe("Handle", [(0.035, 0.030, hwood), (0.040, 0.026, hwood), (0.050, 0.020, hwood), (0.075, 0.016, hwood),
                              (0.100, 0.019, hwood), (0.112, 0.021, hwood), (0.118, 0.020, B), (0.126, 0.020, B), (0.128, 0.017, hwood),
                              (0.134, 0.014, hwood)], n=14))
    h.append(lathe("Knob", [(0.133, 0.016, knob), (0.140, 0.026, knob), (0.150, 0.030, knob), (0.158, 0.026, knob), (0.164, 0.014, knob),
                            (0.166, 0.0, knob)], n=14))
    h.append(sphere(0.0055, (0, 0, 0.1675), seg=10, rings=6, m=M["ink_Powerful"]))   # gema del pomo
    finish(h, "SM_StampHandle", 0.0012, smooth_angle=35)
    INFO["SM_StampBase"] = dict(tipo="Stamp (base, radio 1)", punta=None)
    INFO["SM_StampHandle"] = dict(tipo="Stamp (mango)", punta=None)
    OLD["SM_StampM"] = old_stamp(0.1, "M")
    OLD["SM_StampS"] = old_stamp(0.04, "S")

# ================================================================ LIBROS, CUADERNOS Y LIENZOS (#9)
def old_book(rgb, tag):
    b = OldMesh()
    b.box(utrs((0, 0.03, 0)), (0.24, 0.06, 0.32), rgb)
    b.box(utrs((0.01, 0.03, 0)), (0.23, 0.045, 0.3), (0.95, 0.9, 0.78))
    b.box(utrs((-0.115, 0.03, 0)), (0.015, 0.065, 0.32), tuple(c * 0.7 for c in rgb))
    return b.build("Old_Book" + tag)

def old_notebook(w, h, tag):
    b = OldMesh(); leather, metal = (0.36, 0.2, 0.26), (0.62, 0.62, 0.66)
    b.box(utrs((0, 0, 0.007)), (w + 0.03, h + 0.03, 0.01), leather)
    y = -h / 2 + 0.03
    while y < h / 2 - 0.02:
        b.box(utrs((-w / 2 - 0.004, y, 0)), (0.022, 0.012, 0.016), metal); y += 0.045
    b.box(utrs((0, 0, -0.001)), (w, h, 0.002), (0.97, 0.95, 0.9))          # el lienzo (papel) de adelante
    return b.build("Old_Notebook" + tag)

def old_sheet(w, h, tag):
    b = OldMesh()
    b.box(utrs((0, 0, 0)), (w, h, 0.004), (0.97, 0.95, 0.9))
    return b.build("Old_Sheet" + tag)

BOOK_TINTS = {"wind": (0.3, 0.62, 0.72), "earth": (0.52, 0.36, 0.2), "elements": (0.55, 0.18, 0.16), "rare": (0.42, 0.24, 0.52)}

def libros():
    new_collection("Libros")
    B, BD = M["brass"], M["brass_dark"]
    # La tapa es blanca a propósito: el juego la tiñe con el color de cada libro (glifos.json). El lomo es el 70 %.
    cover = mat("WHA_BookCover", (1.0, 1.0, 1.0))
    spine = mat("WHA_BookCoverSpine", (0.70, 0.70, 0.70))
    paper = mat("WHA_BookPaper", (0.95, 0.90, 0.78))
    paper_l = mat("WHA_BookPaperLines", (0.82, 0.76, 0.64))
    ribbon = mat("WHA_BookRibbon", (0.78, 0.20, 0.22))
    ink_doodle = mat("WHA_BookInk", (0.16, 0.20, 0.40))

    # ------------------------------------------------ LIBRO CERRADO (SM_Book) — 0,24 × 0,06 × 0,32, origen abajo al centro
    # Lomo a -X de Unity (+X de Blender), como hoy. Basado en el libro ilustrado WHA (W2): tapas con canto redondeado que
    # sobresalen, lomo curvo con nervios, bloque de hojas con líneas en el canto, esquineros de latón, placa con el círculo
    # y cinta de marcador que asoma abajo.
    BW, BL, BT, CT = 0.24, 0.32, 0.06, 0.005
    def book_closed(name):
        p, dec = [], []
        for z in (CT / 2, BT - CT / 2):
            p.append(box((BW - 0.008, BL, CT), (-0.004, 0, z), cover, bev=0.0018, seg=2))
        # lomo: medio tubo
        sp = along_y(loft("Spine", [(-BL / 2, BT / 2, 0.012, spine, 2), (BL / 2, BT / 2, 0.012, spine, 2)], n=16), (BW / 2 - 0.012, 0, BT / 2))
        p.append(sp)
        for yy in (-0.10, -0.035, 0.035, 0.10):                       # nervios del lomo
            nv = lathe("Nervio", [(yy - 0.003, BT / 2 + 0.001, spine), (yy + 0.003, BT / 2 + 0.001, spine)], n=16)
            nv.data.transform(Matrix.Scale(0.42, 4, (0, 1, 0)))
            p.append(along_y(nv, (BW / 2 - 0.012, 0, BT / 2)))
        p.append(box((BW - 0.022, BL - 0.010, BT - 2 * CT), (-0.010, 0, BT / 2), paper))
        for k in range(5):                                            # líneas de las hojas en el canto
            zz = CT + (BT - 2 * CT) * (k + 1) / 6
            dec.append(box((0.0006, BL - 0.012, 0.0007), (-BW / 2 + 0.0014, 0, zz), paper_l))
            dec.append(box((BW - 0.026, 0.0006, 0.0007), (-0.010, -BL / 2 + 0.0044, zz), paper_l))
        # esquineros de latón (triángulos que abrazan la esquina, arriba y abajo)
        for sy in (-1, 1):
            for z, sz in ((BT, 1), (0.0, -1)):
                v = [(-BW / 2 + 0.002, sy * (BL / 2), z), (-BW / 2 + 0.030, sy * (BL / 2), z), (-BW / 2 + 0.002, sy * (BL / 2 - 0.028), z)]
                v = v + [(x, y, z + sz * 0.0016) for x, y, _ in v]
                tri_o = mesh_from("Corner", v, [(0, 1, 2), (5, 4, 3), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)], [B]); recalc(tri_o)
                p.append(tri_o)
        # placa con el círculo y la estrella de 8 puntas (como WHA_SpellBook)
        p.append(box((0.070, 0.070, 0.0022), (-0.010, 0, BT + 0.0011), B, bev=0.0012))
        dec.append(box((0.054, 0.054, 0.0006), (-0.010, 0, BT + 0.0025), BD))
        tor = bpy.ops.mesh.primitive_torus_add(major_radius=0.019, minor_radius=0.0018, major_segments=20, minor_segments=4, location=(-0.010, 0, BT + 0.0028))
        p.append(setmat(last(), B))
        st = [(0.0, 0.0)]
        for i in range(16):
            rr = 0.012 if i % 2 == 0 else 0.0045
            a = i * math.pi / 8
            st.append((rr * math.cos(a), rr * math.sin(a)))
        dec.append(mesh_from("Star", [(-0.010 + x, y, BT + 0.0029) for x, y in st], [(0, 1 + i, 1 + (i + 1) % 16) for i in range(16)], [B]))
        # cinta de marcador: sale del lomo por abajo (-Y) y cae
        rb_pts = [Vector((BW / 2 - 0.040, -BL / 2 + 0.004, BT - CT - 0.004)), Vector((BW / 2 - 0.042, -BL / 2 - 0.012, BT - CT - 0.010)),
                  Vector((BW / 2 - 0.046, -BL / 2 - 0.022, 0.012)), Vector((BW / 2 - 0.050, -BL / 2 - 0.026, 0.0008))]
        p.append(sweep("Ribbon", rb_pts, [(-0.005, 0.0004), (0.005, 0.0004), (0.005, -0.0004), (-0.005, -0.0004)], ribbon))
        return finish(p, name, 0.0015, smooth_angle=35, decals=dec)
    book_closed("SM_Book")
    INFO["SM_Book"] = dict(tipo="Book_<id> (MapStructures.Book, MapDetails.LibraryBooks)", punta=None)

    # ------------------------------------------------ LIBRO ABIERTO (SM_BookOpen) — para los atriles; origen abajo, en el lomo
    # Abierto a ~165°: dos bloques de hojas que se curvan hacia el lomo, tapas debajo, cinta sobre la página y garabatos de
    # tinta (glifos) en las páginas. Ocupa 0,48 × 0,32.
    p, dec = [], []
    OW = BW
    for side in (-1, 1):
        # tapa (un poco inclinada hacia arriba en los bordes)
        cv = box((OW, BL, CT), (side * OW / 2, 0, CT / 2), cover, bev=0.0018, seg=2)
        cv.rotation_euler = (0, -side * math.radians(4), 0)
        p.append(cv)
        # bloque de hojas: grilla curvada (más alto cerca del lomo, cae hacia afuera)
        NX, NY = 10, 2
        vs, fs = [], []
        th = 0.020
        for ix in range(NX + 1):
            u = ix / NX
            x = side * (0.006 + (OW - 0.016) * u)
            ztop = CT + 0.004 + th * (1 - u) ** 0.5 * 0.9 + 0.006 * math.sin(math.pi * u) + OW * math.sin(math.radians(4)) * u
            for iy in (0, 1):
                y = -BL / 2 + 0.006 + (BL - 0.012) * iy
                vs.append((x, y, ztop)); vs.append((x, y, CT + OW * math.sin(math.radians(4)) * u * 0.95))
        for ix in range(NX):
            a = ix * 4
            q = [(a, a + 4, a + 6, a + 2), (a + 1, a + 3, a + 7, a + 5), (a, a + 1, a + 5, a + 4), (a + 2, a + 6, a + 7, a + 3)]
            fs += q if side > 0 else [tuple(reversed(f)) for f in q]
        e = NX * 4
        cap = [(e, e + 2, e + 3, e + 1)]
        fs += cap if side > 0 else [tuple(reversed(f)) for f in cap]
        fs += [(0, 2, 3, 1)] if side < 0 else [(1, 3, 2, 0)]
        blk = mesh_from("Pages", vs, fs, [paper]); recalc(blk)
        p.append(blk)
        # garabatos de tinta: renglones y un círculo de glifo en cada página
        for r_i in range(5):
            u0, u1 = 0.25, 0.85 - 0.12 * (r_i % 2)
            yy = 0.09 - r_i * 0.03
            pts_ = []
            for k in range(6):
                u = u0 + (u1 - u0) * k / 5
                x = side * (0.006 + (OW - 0.016) * u)
                zt = CT + 0.004 + th * (1 - u) ** 0.5 * 0.9 + 0.006 * math.sin(math.pi * u) + OW * math.sin(math.radians(4)) * u + 0.0006
                pts_.append(Vector((x, yy, zt)))
            dec.append(sweep("Line", pts_, [(-0.0012, 0.0001), (0.0012, 0.0001), (0.0012, -0.0001), (-0.0012, -0.0001)], ink_doodle))
        u = 0.55
        zc = CT + 0.004 + th * (1 - u) ** 0.5 * 0.9 + 0.006 * math.sin(math.pi * u) + OW * math.sin(math.radians(4)) * u + 0.0007
        gl = bpy.ops.mesh.primitive_torus_add(major_radius=0.026, minor_radius=0.0012, major_segments=20, minor_segments=3,
                                              location=(side * (0.006 + (OW - 0.016) * u), -0.075, zc))
        dec.append(setmat(last(), ink_doodle))
    sp = loft("Spine", [(-BL / 2, 0.012, 0.008, spine, 2), (BL / 2, 0.012, 0.008, spine, 2)], n=12)
    sp.rotation_euler = (math.pi / 2, 0, 0); sp.location = (0, 0, 0.006)
    p.append(sp)
    rb_pts = [Vector((0.002, -0.04, CT + 0.026)), Vector((0.03, -0.10, CT + 0.018)), Vector((0.05, -0.17, CT + 0.012)), Vector((0.055, -0.19, 0.004))]
    p.append(sweep("Ribbon", rb_pts, [(-0.005, 0.0004), (0.005, 0.0004), (0.005, -0.0004), (-0.005, -0.0004)], ribbon))
    finish(p, "SM_BookOpen", 0.0015, smooth_angle=40, decals=dec)
    INFO["SM_BookOpen"] = dict(tipo="Libro abierto (atriles)", punta=None)
    OLD["SM_Book"] = old_book(BOOK_TINTS["wind"], "Wind")

    # ------------------------------------------------ CUADERNOS (Dressing.Notebook) — uno por tamaño de CanvasRules
    # Vestido que va detrás del lienzo (la hoja es el DrawingCanvas, que no se toca). Origen = centro de la hoja; la hoja mira
    # a -Z de Unity (+Y de Blender) y el vestido queda detrás, como hoy. Tapa de cuero con esquineros, canto de hojas,
    # espiral de alambre de verdad (anillos que pasan por la tapa) a la izquierda y cinta de marcador.
    nb_leather = mat("WHA_NotebookLeather", (0.50, 0.28, 0.36))
    nb_stitch = mat("WHA_NotebookStitch", (0.86, 0.74, 0.62))
    nb_band = mat("WHA_NotebookBand", (0.20, 0.12, 0.18))
    nb_leather_d = mat("WHA_NotebookLeatherDark", (0.34, 0.18, 0.25))
    wire = mat("WHA_NotebookWireMetal", (0.62, 0.62, 0.66))
    def notebook(name, w, h, round_=False):
        p, dec = [], []
        cw, ch = w + 0.03, h + 0.03
        if round_:
            cvr = cyl(cw / 2, 0.006, (0, -0.0075, 0), rot=(math.pi / 2, 0, 0), v=28, m=nb_leather)
            pages = cyl(w / 2 + 0.004, 0.0035, (0, -0.0025, 0), rot=(math.pi / 2, 0, 0), v=28, m=paper)
            p += [cvr, pages]
            ring_zs = [cw * 0.5 * math.sin(a) for a in (-0.75, -0.45, -0.15, 0.15, 0.45, 0.75)]
        else:
            p.append(box((cw, 0.006, ch), (0, -0.0075, 0), nb_leather, bev=0.004, seg=2))
            p.append(box((w + 0.008, 0.0035, h + 0.008), (0.002, -0.0025, 0), paper))
            for k in range(3):                                   # canto de las hojas
                dec.append(box((w + 0.006, 0.0004, 0.0006), (0.002, -0.0012 - k * 0.001, -h / 2 - 0.0041), paper_l))
                dec.append(box((0.0006, 0.0004, h + 0.006), (-w / 2 - 0.0021, -0.0012 - k * 0.001, 0), paper_l))
            for sx in (-1, 1):                                   # esquineros (solo los dos de la derecha: a la izquierda va la espiral)
                for sz in (-1, 1):
                    if sx < 0:
                        v = [(sx * cw / 2, -0.0105, sz * ch / 2), (sx * (cw / 2 - 0.026), -0.0105, sz * ch / 2), (sx * cw / 2, -0.0105, sz * (ch / 2 - 0.026))]
                        c_ = mesh_from("Corner", v, [(0, 1, 2) if sx * sz < 0 else (0, 2, 1)], [B])
                        sd = c_.modifiers.new("G", 'SOLIDIFY'); sd.thickness = 0.0016
                        p.append(c_)
            ring_zs = []
            z = -h / 2 + 0.02
            while z < h / 2 - 0.015:
                ring_zs.append(z); z += 0.03
        # espiral: un anillo cerrado por agujero que abraza el borde izquierdo (+X de Blender) y pasa por la tapa y las hojas
        edge_x = (lambda z: math.sqrt(max((cw / 2) ** 2 - z * z, 0.0))) if round_ else (lambda z: cw / 2)
        wire_sec = [(0.0016 * math.cos(2 * math.pi * k / 4 + math.pi / 4), 0.0016 * math.sin(2 * math.pi * k / 4 + math.pi / 4)) for k in range(4)]
        for z in ring_zs:
            cx = edge_x(z) - 0.0055
            pts_ = [Vector((cx + 0.0075 * math.cos(2 * math.pi * k / 10), -0.0040 + 0.0090 * math.sin(2 * math.pi * k / 10), z)) for k in range(11)]
            p.append(sweep("Ring", pts_, wire_sec, wire, cap0=False, cap1=False))
            for yy, ry in ((-0.0006, math.pi / 2), (-0.0107, math.pi / 2)):
                dec.append(cyl(0.0022, 0.0006, (cx - 0.0075, yy, z), rot=(ry, 0, 0), v=6, m=nb_leather_d))
        # dorso: pespunte alrededor, emblema de latón (círculo con estrella, como los libros) y elástico
        yb = -0.0107
        if round_:
            st_ = bpy.ops.mesh.primitive_torus_add(major_radius=cw / 2 - 0.008, minor_radius=0.0007, major_segments=28, minor_segments=3,
                                                   location=(0, yb, 0), rotation=(math.pi / 2, 0, 0))
            dec.append(setmat(last(), nb_stitch))
        else:
            for sz in (-1, 1):
                dec.append(box((cw - 0.016, 0.0006, 0.0012), (0, yb, sz * (ch / 2 - 0.008)), nb_stitch))
            for sx in (-1, 1):
                dec.append(box((0.0012, 0.0006, ch - 0.016), (sx * (cw / 2 - 0.008), yb, 0), nb_stitch))
            bx = -(cw / 2 - 0.030)
            p.append(box((0.010, 0.0014, ch + 0.003), (bx, -0.0113, 0), nb_band))
            for sz in (-1, 1):
                p.append(box((0.010, 0.0090, 0.0014), (bx, -0.0075, sz * (ch / 2 + 0.0008)), nb_band))
        er = min(w, h) * 0.13
        tor = bpy.ops.mesh.primitive_torus_add(major_radius=er, minor_radius=er * 0.09, major_segments=20, minor_segments=4,
                                               location=(0.008 if not round_ else 0, yb - 0.0006, 0), rotation=(math.pi / 2, 0, 0))
        p.append(setmat(last(), B))
        st = [(0.0, 0.0)]
        for i in range(16):
            rr = er * (0.62 if i % 2 == 0 else 0.24)
            a = i * math.pi / 8
            st.append((rr * math.cos(a), rr * math.sin(a)))
        ex = 0.008 if not round_ else 0
        dec.append(mesh_from("Star", [(ex + x, yb - 0.0004, y) for x, y in st], [(0, 1 + (i + 1) % 16, 1 + i) for i in range(16)], [B]))
        # cinta de marcador que asoma por abajo
        rb = [Vector((-w * 0.25, -0.004, -h / 2 + 0.01)), Vector((-w * 0.25 - 0.003, -0.002, -h / 2 - 0.02)), Vector((-w * 0.25 - 0.008, -0.003, -h / 2 - 0.045))]
        p.append(sweep("Ribbon", rb, [(-0.004, 0.0003), (0.004, 0.0003), (0.004, -0.0003), (-0.004, -0.0003)], ribbon))
        finish(p, name, 0.0012, smooth_angle=35, decals=dec)
    NB = {"S": (0.18, 0.24), "M": (0.24, 0.32), "L": (0.36, 0.48)}
    for k, (w, h) in NB.items():
        notebook("SM_Notebook_" + k, w, h)
        INFO["SM_Notebook_" + k] = dict(tipo=f"Dressing Notebook {k} ({w}×{h})", punta=None)
    notebook("SM_Notebook_Round", 0.18, 0.18, round_=True)
    INFO["SM_Notebook_Round"] = dict(tipo="Dressing Notebook redondo (Ø 0,18)", punta=None)
    OLD["SM_Notebook_M"] = old_notebook(0.24, 0.32, "M")

    # ------------------------------------------------ LIENZO CON BASTIDOR (Dressing.Framed) — uno por tamaño de hoja
    # Bastidor de madera clara detrás de la hoja (listones biselados con inglete, cuñas en las esquinas, travesaño en los
    # grandes), la tela que da vuelta por los cantos y tachuelas. Origen = centro de la hoja, que mira a -Z de Unity.
    raw = mat("WHA_StretcherWood", (0.78, 0.62, 0.42))
    raw_d = mat("WHA_StretcherWoodDark", (0.58, 0.43, 0.28))
    cloth = mat("WHA_CanvasCloth", (0.93, 0.90, 0.82))
    tack = mat("WHA_CanvasTackIron", (0.30, 0.30, 0.34))
    def stretcher(name, w, h):
        p, dec = [], []
        bw = 0.045 if max(w, h) > 0.6 else 0.032                  # ancho del listón
        bd = 0.022 if max(w, h) > 0.6 else 0.018                  # profundidad
        y0 = -0.0015                                              # detrás de la hoja
        # tela que envuelve: cantos de la hoja hacia atrás
        p.append(box((w, bd + 0.0015, 0.0015), (0, y0 - bd / 2, h / 2 - 0.0008), cloth))
        p.append(box((w, bd + 0.0015, 0.0015), (0, y0 - bd / 2, -h / 2 + 0.0008), cloth))
        p.append(box((0.0015, bd + 0.0015, h), (w / 2 - 0.0008, y0 - bd / 2, 0), cloth))
        p.append(box((0.0015, bd + 0.0015, h), (-w / 2 + 0.0008, y0 - bd / 2, 0), cloth))
        # listones con inglete (trapecios)
        def lath(quad):
            # quad: 4 esquinas (x, z) del trapecio (dos exteriores y dos interiores, cortes a 45°)
            vs = [(x, y0 - 0.0016, z) for x, z in quad] + [(x, y0 - bd, z) for x, z in quad]
            fs = [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)]
            o = mesh_from("Lath", vs, fs, [raw]); recalc(o)
            md = o.modifiers.new("Bisel", 'BEVEL'); md.width = 0.002; md.segments = 1; md.limit_method = 'ANGLE'
            return o
        hw, hh = w / 2 - 0.0015, h / 2 - 0.0015
        p.append(lath([(-hw, hh), (hw, hh), (hw - bw, hh - bw), (-hw + bw, hh - bw)]))
        p.append(lath([(-hw, -hh), (-hw + bw, -hh + bw), (hw - bw, -hh + bw), (hw, -hh)]))
        p.append(lath([(hw, hh), (hw, -hh), (hw - bw, -hh + bw), (hw - bw, hh - bw)]))
        p.append(lath([(-hw, hh), (-hw + bw, hh - bw), (-hw + bw, -hh + bw), (-hw, -hh)]))
        if max(w, h) > 0.6:                                         # travesaño
            p.append(box((w - 2 * bw, bd * 0.8, bw * 0.8), (0, y0 - bd * 0.5, 0), raw_d, bev=0.002))
        for sx in (-1, 1):                                          # cuñas
            for sz in (-1, 1):
                wg = [(sx * (hw - bw), sz * (hh - bw)), (sx * (hw - bw - 0.018), sz * (hh - bw)), (sx * (hw - bw), sz * (hh - bw - 0.018))]
                vs = [(x, y0 - bd + 0.003, z) for x, z in wg] + [(x, y0 - bd - 0.002, z) for x, z in wg]
                fs = [(0, 1, 2), (5, 4, 3), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)]
                o = mesh_from("Wedge", vs, fs, [raw_d]); recalc(o); p.append(o)
        # tachuelas en los cantos (por la tela)
        nx, nz = max(3, int(w / 0.09)), max(3, int(h / 0.09))
        for i in range(nx):
            x = -hw + w * (i + 0.5) / nx
            for sz in (-1, 1):
                dec.append(cyl(0.0022, 0.0008, (x, y0 - bd * 0.55, sz * (h / 2 + 0.0002)), v=6, m=tack))
        for i in range(nz):
            z = -hh + h * (i + 0.5) / nz
            for sx in (-1, 1):
                dec.append(cyl(0.0022, 0.0008, (sx * (w / 2 + 0.0002), y0 - bd * 0.55, z), rot=(0, math.pi / 2, 0), v=6, m=tack))
        finish(p, name, 0.0015, smooth_angle=30, decals=dec)
    SHEETS = {"Square_S": (0.35, 0.35), "Square_M": (0.55, 0.55), "Square_L": (1.0, 1.0),
              "Rect_S": (0.30, 0.40), "Rect_M": (0.50, 0.70), "Rect_L": (1.0, 1.4)}
    for k, (w, h) in SHEETS.items():
        stretcher("SM_CanvasStretcher_" + k, w, h)
        INFO["SM_CanvasStretcher_" + k] = dict(tipo=f"Dressing Framed / lienzo {k} ({w}×{h})", punta=None)
    OLD["SM_CanvasStretcher_Rect_M"] = old_sheet(0.50, 0.70, "RectM")

if FAMILY in ("accesorios", "todo"):
    accesorios()
if FAMILY in ("libros", "todo"):
    libros()

# ================================================================ W2-W5 (wha_props.py): antes / después
# Solo renders: importa los FBX de la carpeta --antes (copias de HEAD, posteriores al rework del 2026-12-06) y los actuales.
WHA = {}
def wha_import(path, tag):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path, bake_space_transform=True)
    new = [o for o in bpy.data.objects if o not in before]
    for o in new:
        o.name = o.name + tag
        if o.type == 'MESH':
            for i, m in enumerate(o.data.materials):
                if m is None:
                    continue
                if m.name.startswith("WHA_Tinta"):
                    o.data.materials[i] = M["ink_line"]
                    continue
                b = m.node_tree.nodes.get("Principled BSDF") if m.use_nodes else None
                if b is not None:
                    m.diffuse_color = b.inputs["Base Color"].default_value[:]
    roots = [o for o in new if o.parent is None]
    for r in roots:
        print("IMPORT", r.name, tuple(round(x, 3) for x in r.rotation_euler), tuple(round(x, 3) for x in r.scale))
        r.location = (0, 0, 0)
    return roots[0] if len(roots) == 1 else roots

if FAMILY == "wha":
    ANTES = argv[argv.index("--antes") + 1]
    WDIR = os.path.join(ROOT, "Assets", "_Project", "Art", "Models", "WHA")
    for nme in ("WHA_SpellBook", "WHA_InkWand", "WHA_MirrorFrame", "WHA_MirrorStand", "WHA_LanternPost"):
        WHA[nme + "_old"] = wha_import(os.path.join(ANTES, nme + ".fbx"), "_antes")
        WHA[nme] = wha_import(os.path.join(WDIR, nme + ".fbx"), "")
    WHA["lant_old"] = wha_import(os.path.join(ANTES, "WHA_CocoLantern.fbx"), "_antes")
    WHA["lant"] = wha_import(os.path.join(ANTES, "WHA_CocoLantern.fbx"), "_b")
for o in OLD.values():                                  # contorno de los «antes» que todavía no lo tienen
    if not any(c.name.endswith("_Tinta") for c in o.children):
        sh = ink_shell(o, o.name + "_Tinta", 0.0012)
        parent_keep(sh, o)

# ---------------------------------------------------------------- exportar
def export(root, kids, fname):
    bpy.ops.object.select_all(action='DESELECT')
    root.select_set(True)
    for k in kids:
        k.select_set(True)
    bpy.context.view_layer.objects.active = root
    # Blender no deja dos objetos con el mismo nombre: el indicador de cada FBX se llama «InkIndicator» solo mientras se exporta.
    renamed = []
    for k in kids:
        if k.name.startswith("InkIndicator") and k.name != "InkIndicator":
            clash = bpy.data.objects.get("InkIndicator")
            if clash is not None:
                clash.name = "InkIndicator_tmp"; renamed.append((clash, "InkIndicator"))
            renamed.append((k, k.name)); k.name = "InkIndicator"
    loc = root.location.copy(); root.location = (0, 0, 0)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT_FBX, fname + ".fbx"), use_selection=True, object_types={'MESH'},
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                             mesh_smooth_type='FACE', use_mesh_modifiers=True, bake_space_transform=True,
                             colors_type='SRGB')
    root.location = loc
    for o, n in reversed(renamed):
        o.name = n

for root, kids, fname in EXPORTS:
    export(root, kids, fname)
    t_main = tris(root)
    t_kids = {k.name: tris(k) for k in kids}
    INFO.setdefault(fname, {})["tris"] = t_main
    INFO[fname]["tris_hijos"] = t_kids
    print("TRIS", fname, t_main, t_kids)


# ---------------------------------------------------------------- copias solo para los renders (antes de pasar a toon)
def dup(o, tag):
    """Copia un FBX (raíz + hijos) con malla propia, para mostrarlo teñido o escalado sin tocar lo exportado."""
    c = o.copy(); c.data = o.data.copy(); c.name = o.name + tag
    scene.collection.objects.link(c)
    for k in o.children:
        kc = k.copy(); kc.data = k.data.copy(); kc.name = k.name + tag
        scene.collection.objects.link(kc)
        kc.parent = c
    return c

REN = {}
if DO_RENDER and (EXPORTS or FAMILY == "wha"):
    NEW0 = {r.name: r for r, _, _ in EXPORTS}
    if "SM_Book" in NEW0:
        # el juego tiñe la tapa con el color de cada libro (glifos.json): acá se simula con materiales teñidos
        for k, rgb in BOOK_TINTS.items():
            for src in ("SM_Book", "SM_BookOpen"):
                c = dup(NEW0[src], "_" + k)
                for o in [c] + list(c.children):
                    for i, m in enumerate(o.data.materials):
                        if m is not None and m.name == "WHA_BookCover":
                            o.data.materials[i] = mat("Render_BookCover_" + k, rgb)
                        elif m is not None and m.name == "WHA_BookCoverSpine":
                            o.data.materials[i] = mat("Render_BookSpine_" + k, tuple(x * 0.7 for x in rgb))
                REN[src + "_" + k] = c
    if "SM_StampBase" in NEW0:
        # el juego escala la base por r en el plano (S 0,04; M 0,1) y pone el mango fijo encima
        for tag, r in (("S", 0.04), ("M", 0.1), ("M2", 0.1)):
            b = dup(NEW0["SM_StampBase"], "_" + tag); b.scale = (r, r, 1)
            hnd = dup(NEW0["SM_StampHandle"], "_" + tag); hnd.parent = b
            hnd.matrix_parent_inverse = Matrix.Diagonal((1 / r, 1 / r, 1, 1))
            REN["Stamp" + tag] = b
    hoja = mat("Render_Hoja", (0.97, 0.95, 0.90))
    for nme in [n for n in NEW0 if n.startswith("SM_Notebook_") or n.startswith("SM_CanvasStretcher_")]:
        # la hoja (DrawingCanvas) no es parte del FBX: en el render se agrega para ver el conjunto
        o = NEW0[nme]
        lo = Vector([min(v.co[i] for v in o.data.vertices) for i in range(3)])
        hi = Vector([max(v.co[i] for v in o.data.vertices) for i in range(3)])
        if nme.startswith("SM_Notebook_"):
            size = {"S": (0.18, 0.24), "M": (0.24, 0.32), "L": (0.36, 0.48), "Round": (0.18, 0.18)}[nme.split("_")[-1]]
        else:
            size = (hi.x - lo.x - 0.002, hi.z - lo.z - 0.002)
        if nme.endswith("Round"):
            sh_ = cyl(size[0] / 2, 0.0015, (0, 0.0006, 0), rot=(math.pi / 2, 0, 0), v=28, m=hoja)
        else:
            sh_ = box((size[0], 0.0015, size[1]), (0, 0.0006, 0), hoja)
        sh_.name = nme + "_HojaRender"; sh_.parent = o
# ---------------------------------------------------------------- renders de revisión (look «taller»)
def hexc(h):
    c = [int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4)]
    return tuple(x ** 2.2 for x in c) + (1.0,)

TOON = {}
def toon_for(m):
    """Versión toon (3 bandas, sombra violeta, luz cálida) de un material: como StylizedLit + luz «taller»."""
    if m.name in TOON:
        return TOON[m.name]
    if m == M["ink_line"]:
        TOON[m.name] = m
        nt = m.node_tree; nt.nodes.clear()
        e = nt.nodes.new("ShaderNodeEmission"); e.inputs["Color"].default_value = hexc("1E2433")
        o = nt.nodes.new("ShaderNodeOutputMaterial"); nt.links.new(e.outputs[0], o.inputs["Surface"])
        return m
    t = bpy.data.materials.new("Toon_" + m.name); t.use_nodes = True
    nt = t.node_tree; nt.nodes.clear()
    src = (0.16, 0.24, 0.58) if m == M["indicator"] else m.diffuse_color[:3]   # en el render, la ventana llena de tinta azul
    base = tuple(c ** 2.2 for c in src) + (1.0,)
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    diff = nt.nodes.new("ShaderNodeBsdfDiffuse"); diff.inputs["Color"].default_value = base
    s2r = nt.nodes.new("ShaderNodeShaderToRGB"); nt.links.new(diff.outputs["BSDF"], s2r.inputs["Shader"])
    bw = nt.nodes.new("ShaderNodeRGBToBW"); nt.links.new(s2r.outputs["Color"], bw.inputs["Color"])
    ramp = nt.nodes.new("ShaderNodeValToRGB"); ramp.color_ramp.interpolation = 'CONSTANT'
    e = ramp.color_ramp.elements
    e[0].position = 0.0; e[0].color = (0, 0, 0, 1)
    e[1].position = 0.28; e[1].color = (1, 1, 1, 1)
    mid = e.new(0.07); mid.color = (0.5, 0.5, 0.5, 1)
    nt.links.new(bw.outputs["Val"], ramp.inputs["Fac"])
    sh = nt.nodes.new("ShaderNodeMix"); sh.data_type = 'RGBA'; sh.blend_type = 'MULTIPLY'; sh.inputs[0].default_value = 1.0
    sh.inputs[6].default_value = base; sh.inputs[7].default_value = hexc("8A7FB0")
    lit = nt.nodes.new("ShaderNodeMix"); lit.data_type = 'RGBA'; lit.blend_type = 'MULTIPLY'; lit.inputs[0].default_value = 0.35
    lit.inputs[6].default_value = base; lit.inputs[7].default_value = hexc("FFE2B8")
    band = nt.nodes.new("ShaderNodeMix"); band.data_type = 'RGBA'; band.blend_type = 'MIX'
    nt.links.new(ramp.outputs["Color"], band.inputs[0])
    nt.links.new(sh.outputs[2], band.inputs[6]); nt.links.new(lit.outputs[2], band.inputs[7])
    em = nt.nodes.new("ShaderNodeEmission"); nt.links.new(band.outputs[2], em.inputs["Color"])
    nt.links.new(em.outputs[0], out.inputs["Surface"])
    TOON[m.name] = t
    return t

def label(text, loc, size=0.018, rot=(math.radians(90), 0, 0)):
    bpy.ops.object.text_add(location=loc, rotation=rot)
    t = last(); t.data.body = text; t.data.size = size; t.data.align_x = 'CENTER'
    t.data.materials.append(M["ink_line"])
    return t

if DO_RENDER and (EXPORTS or FAMILY == "wha"):
    for o in list(bpy.data.objects):
        if o.type == 'MESH':
            for i, m in enumerate(o.data.materials):
                if m is not None:
                    o.data.materials[i] = toon_for(m)
    scene.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE_NEXT'
    scene.render.resolution_x, scene.render.resolution_y = 1600, 1000
    scene.view_settings.view_transform = 'Standard'
    scene.render.film_transparent = False
    world = bpy.data.worlds.new("W"); scene.world = world; world.use_nodes = True
    bg = world.node_tree.nodes["Background"]; bg.inputs[0].default_value = hexc("A496B4"); bg.inputs[1].default_value = 0.7
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", 'SUN')); scene.collection.objects.link(sun)
    sun.data.energy = 3.8; sun.data.color = hexc("FFCC85")[:3]; sun.data.angle = math.radians(3)
    sun.rotation_euler = (math.radians(42), math.radians(8), math.radians(30))
    bpy.ops.mesh.primitive_plane_add(size=40, location=(4, 0, 0))
    table = last(); table.name = "Mesa"; table.data.materials.append(toon_for(mat("Render_Mesa", (0.56, 0.38, 0.22))))
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); scene.collection.objects.link(cam); scene.camera = cam

    ALL = [o for o in bpy.data.objects if o.type in ('MESH', 'FONT') and o.name != "Mesa"]
    def show(objs):
        keep = set()
        for o in objs:
            keep.add(o)
            for c in o.children_recursive:
                keep.add(c)
        for o in ALL:
            o.hide_render = o not in keep

    def aim(loc, target, lens):
        cam.location = Vector(loc); cam.data.lens = lens
        cam.rotation_euler = (Vector(target) - cam.location).to_track_quat('-Z', 'Y').to_euler()

    def render(name):
        scene.render.filepath = os.path.join(OUT_PNG, name + ".png")
        bpy.ops.render.render(write_still=True)
        print("RENDER", name)

    def lay(o, loc, rot):
        o.location = loc; o.rotation_euler = rot

    def fit(objs, azim, elev, lens=50, margin=1.08):
        """Cámara que encuadra todos los objetos (con sus hijos) mirando desde azim/elev (grados; azim 0 = desde -Y)."""
        bpy.context.view_layer.update()
        pts = []
        for o in objs:
            for x in [o] + list(o.children):
                if x.type in ('MESH', 'FONT'):
                    pts += [x.matrix_world @ Vector(c) for c in x.bound_box]
        lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
        hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
        c = (lo + hi) / 2
        e, a = math.radians(elev), math.radians(azim)
        back = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))
        right = (-back).cross(Vector((0, 0, 1))).normalized()
        up = right.cross(-back).normalized()
        cam.data.lens = lens
        aspect = scene.render.resolution_x / scene.render.resolution_y
        th = math.tan(math.atan(18 / lens))
        tv = th / aspect
        d = 0.0
        for p in pts:
            v = p - c
            x, y, z = abs(v.dot(right)), abs(v.dot(up)), v.dot(back)
            d = max(d, x / th + z, y / tv + z)
        cam.location = c + back * d * margin
        cam.rotation_euler = (-back).to_track_quat('-Z', 'Y').to_euler()

    if FAMILY in ("kit", "todo"):
        NEW = {r.name: r for r, _, _ in EXPORTS}
        tools = ["SM_ToolPen_Coco", "SM_ToolDipPen", "SM_ToolPencil", "SM_ToolBrush", "SM_ToolFlatBrush", "SM_ToolBigBrush"]
        tools = [t for t in tools if t in NEW]
        old_of = {"SM_ToolPen_Coco": None}
        cols = []
        for i, nme in enumerate(reversed(tools)):
            y = i * 0.06
            zc = {"SM_ToolBigBrush": 0.0145, "SM_ToolFlatBrush": 0.0105}.get(nme, 0.0105)
            lay(NEW[nme], (0.24, y, zc), (0, math.radians(90), 0)); cols.append(NEW[nme])
            if nme in OLD:
                lay(OLD[nme], (-0.20, y, zc), (0, math.radians(90), 0)); cols.append(OLD[nme])
        ytop = (len(tools) - 1) * 0.06 + 0.055
        labs = [label("antes", (-0.20, ytop, 0.001), 0.024, (0, 0, 0)), label("después", (0.24, ytop, 0.001), 0.024, (0, 0, 0))]
        ALL += labs
        show(cols + labs)
        fit(cols + labs, 0, 62, 50)
        render("plumas_pinceles_antes_despues")
        show([NEW[n] for n in tools])
        fit([NEW[n] for n in tools], -28, 30, 60)
        render("plumas_pinceles_cerca")
        heads = [n for n in ("SM_ToolBrush", "SM_ToolFlatBrush", "SM_ToolBigBrush") if n in NEW]
        show(heads and [NEW[n] for n in heads])
        cam.data.lens = 70
        aim((0.0, -0.13, 0.12), (0.13, 0.06, 0.0), 55)
        render("pinceles_puntas")
        nibs = [n for n in ("SM_ToolPen_Coco", "SM_ToolDipPen", "SM_ToolPencil") if n in NEW]
        show([NEW[n] for n in nibs])
        aim((0.04, 0.05, 0.12), (0.17, 0.24, 0.0), 55)
        render("plumas_puntas")

        # tinteros: atrás antes, adelante después
        wells = ["Normal", "Powerful", "Resistant"]
        objs = []
        for i, kind in enumerate(wells):
            x = i * 0.11
            lay(NEW["SM_InkwellPortable" + kind], (x, -0.02, 0), (0, 0, math.radians(-20)))
            lay(OLD["SM_InkwellPortable" + kind], (x, 0.24, 0), (0, 0, math.radians(-20)))
            objs += [NEW["SM_InkwellPortable" + kind], OLD["SM_InkwellPortable" + kind]]
        lay(NEW["SM_InkwellFixedNormal"], (0.47, -0.02, 0), (0, 0, math.radians(-20)))
        lay(OLD["SM_InkwellFixedNormal"], (0.47, 0.24, 0), (0, 0, math.radians(-20)))
        objs += [NEW["SM_InkwellFixedNormal"], OLD["SM_InkwellFixedNormal"]]
        labs = [label("antes", (-0.13, 0.24, 0.001), 0.03, (0, 0, 0)), label("después", (-0.14, -0.02, 0.001), 0.03, (0, 0, 0))]
        ALL += labs
        show(objs + labs)
        fit(objs + labs, 0, 40, 50)
        render("tinteros_antes_despues")
        show([NEW["SM_InkwellPortable" + k] for k in wells])
        fit([NEW["SM_InkwellPortable" + k] for k in wells], -15, 18, 70)
        render("tinteros_portatiles_cerca")
        for i, k in enumerate(wells):
            lay(NEW["SM_InkwellFixed" + k], (0.47 + i * 0.26, -0.02, 0), (0, 0, math.radians(-20)))
        show([NEW["SM_InkwellFixed" + k] for k in wells])
        fit([NEW["SM_InkwellFixed" + k] for k in wells], -12, 28, 50)
        render("tinteros_fijos")

        # goma y trapo
        lay(NEW["SM_ToolEraser"], (1.40, -0.02, 0.0215), (0, math.radians(90), math.radians(20)))
        lay(OLD["SM_ToolEraser"], (1.40, 0.20, 0.0215), (0, math.radians(90), math.radians(20)))
        lay(NEW["SM_ToolRag"], (1.56, -0.02, 0), (0, 0, math.radians(15)))
        lay(OLD["SM_ToolRag"], (1.56, 0.20, 0), (0, 0, math.radians(15)))
        objs = [NEW["SM_ToolEraser"], OLD["SM_ToolEraser"], NEW["SM_ToolRag"], OLD["SM_ToolRag"]]
        labs = [label("antes", (1.28, 0.20, 0.001), 0.025, (0, 0, 0)), label("después", (1.27, -0.02, 0.001), 0.025, (0, 0, 0))]
        ALL += labs
        show(objs + labs)
        fit(objs + labs, 0, 40, 50)
        render("goma_trapo_antes_despues")
        show([NEW["SM_ToolEraser"], NEW["SM_ToolRag"]])
        fit([NEW["SM_ToolEraser"], NEW["SM_ToolRag"]], -25, 28, 60)
        render("goma_trapo_cerca")


    if FAMILY in ("accesorios", "todo") and "SM_Belt" in NEW0:
        NEW = NEW0
        # cinturón
        lay(OLD["SM_Belt"], (-0.36, 0, 0), (0, 0, 0)); lay(NEW["SM_Belt"], (0.0, 0, 0), (0, 0, 0))
        labs = [label("antes", (-0.36, -0.24, 0.001), 0.03, (0, 0, 0)), label("después", (0.0, -0.24, 0.001), 0.03, (0, 0, 0))]
        ALL += labs
        objs = [OLD["SM_Belt"], NEW["SM_Belt"]]
        show(objs + labs); fit(objs + labs, 0, 55, 50); render("cinturon_antes_despues")
        show([NEW["SM_Belt"]]); fit([NEW["SM_Belt"]], -30, 32, 60); render("cinturon_cerca")
        # lentes y soporte
        lay(OLD["SM_InkLenses"], (0.60, 0, 0), (0, 0, 0))
        lay(NEW["SM_LensStand"], (0.90, 0, 0), (0, 0, 0)); lay(NEW["SM_InkLenses"], (0.90, 0, 0.15), (0, 0, 0))
        labs = [label("antes", (0.60, -0.12, 0.001), 0.025, (0, 0, 0)), label("después", (0.90, -0.12, 0.001), 0.025, (0, 0, 0))]
        ALL += labs
        objs = [OLD["SM_InkLenses"], NEW["SM_LensStand"], NEW["SM_InkLenses"]]
        show(objs + labs); fit(objs + labs, 0, 22, 50); render("lentes_antes_despues")
        show([NEW["SM_LensStand"], NEW["SM_InkLenses"]]); fit([NEW["SM_LensStand"], NEW["SM_InkLenses"]], -28, 18, 70); render("lentes_cerca")
        # sellos S y M (la base escalada por r como en el juego) y uno de canto para ver la cara
        lay(OLD["SM_StampS"], (1.30, 0.25, 0), (0, 0, 0)); lay(OLD["SM_StampM"], (1.52, 0.25, 0), (0, 0, 0))
        lay(REN["StampS"], (1.30, 0.0, 0), (0, 0, 0)); lay(REN["StampM"], (1.52, 0.0, 0), (0, 0, 0))
        labs = [label("antes", (1.13, 0.25, 0.001), 0.03, (0, 0, 0)), label("después", (1.12, 0.0, 0.001), 0.03, (0, 0, 0))]
        ALL += labs
        objs = [OLD["SM_StampS"], OLD["SM_StampM"], REN["StampS"], REN["StampM"]]
        show(objs + labs); fit(objs + labs, 0, 35, 50); render("sellos_antes_despues")
        lay(REN["StampM2"], (1.78, 0.0, 0.1008), (math.radians(-90), 0, math.radians(-25)))
        objs = [REN["StampS"], REN["StampM"], REN["StampM2"]]
        show(objs); fit(objs, -15, 22, 60); render("sellos_cerca")

    if FAMILY in ("libros", "todo") and "SM_Book" in NEW0:
        NEW = NEW0
        BX = 3.0
        # libro cerrado y abierto: antes / después (viento)
        lay(OLD["SM_Book"], (BX, 0.40, 0), (0, 0, 0))
        lay(REN["SM_Book_wind"], (BX, 0.0, 0), (0, 0, 0)); lay(REN["SM_BookOpen_wind"], (BX + 0.45, 0.0, 0), (0, 0, 0))
        labs = [label("antes", (BX - 0.26, 0.40, 0.001), 0.035, (0, 0, 0)), label("después", (BX - 0.27, 0.0, 0.001), 0.035, (0, 0, 0))]
        ALL += labs
        objs = [OLD["SM_Book"], REN["SM_Book_wind"], REN["SM_BookOpen_wind"]]
        show(objs + labs); fit(objs + labs, 0, 50, 50); render("libros_antes_despues")
        # los cuatro colores: pila de tres + uno abierto
        for i, k in enumerate(("earth", "elements", "rare")):
            lay(REN["SM_Book_" + k], (BX + 1.2, 0.0, i * 0.0605), (0, 0, math.radians((-8, 5, -3)[i])))
        lay(REN["SM_BookOpen_rare"], (BX + 1.62, 0.02, 0), (0, 0, math.radians(-10)))
        objs = [REN["SM_Book_" + k] for k in ("earth", "elements", "rare")] + [REN["SM_BookOpen_rare"]]
        show(objs); fit(objs, -25, 32, 60); render("libros_cerca")
        # cuadernos (parados; la hoja mira a +Y de Blender, así que se miran desde atrás de la mesa)
        CX = 5.0
        lay(OLD["SM_Notebook_M"], (CX - 0.30, 0, 0.18), (0, 0, 0))
        lay(NEW["SM_Notebook_M"], (CX + 0.05, 0, 0.18), (0, 0, 0))
        labs = [label("antes", (CX - 0.30, 0.10, 0.001), 0.03, (0, 0, math.pi)), label("después", (CX + 0.05, 0.10, 0.001), 0.03, (0, 0, math.pi))]
        ALL += labs
        objs = [OLD["SM_Notebook_M"], NEW["SM_Notebook_M"]]
        show(objs + labs); fit(objs + labs, 180, 18, 50); render("cuadernos_antes_despues")
        xs = CX + 0.6
        nbs = []
        for k, (w, h) in (("S", (0.18, 0.24)), ("M", (0.24, 0.32)), ("Round", (0.18, 0.18)), ("L", (0.36, 0.48))):
            lay(NEW["SM_Notebook_" + k], (xs + w / 2, 0, h / 2 + 0.016), (0, 0, 0)); xs += w + 0.08
            nbs.append(NEW["SM_Notebook_" + k])
        show(nbs); fit(nbs, 200, 15, 50); render("cuadernos_frente")
        fit(nbs, 25, 15, 50); render("cuadernos_dorso")
        # lienzos con bastidor
        SX = 8.0
        lay(OLD["SM_CanvasStretcher_Rect_M"], (SX - 0.40, 0, 0.35), (0, 0, 0))
        lay(NEW["SM_CanvasStretcher_Rect_M"], (SX + 0.30, 0, 0.35), (0, 0, 0))
        labs = [label("antes", (SX - 0.40, 0.12, 0.001), 0.05, (0, 0, math.pi)), label("después", (SX + 0.30, 0.12, 0.001), 0.05, (0, 0, math.pi))]
        ALL += labs
        objs = [OLD["SM_CanvasStretcher_Rect_M"], NEW["SM_CanvasStretcher_Rect_M"]]
        show(objs + labs); fit(objs + labs, 155, 15, 50); render("lienzos_antes_despues")
        xs = SX + 1.0
        sts = []
        for k in ("Square_S", "Rect_S", "Square_M", "Rect_M", "Square_L", "Rect_L"):
            o = NEW["SM_CanvasStretcher_" + k]
            hx = (max(v.co.x for v in o.data.vertices) - min(v.co.x for v in o.data.vertices)) / 2
            hz = (max(v.co.z for v in o.data.vertices) - min(v.co.z for v in o.data.vertices)) / 2
            lay(o, (xs + hx, 0, hz), (0, 0, 0)); xs += 2 * hx + 0.10
            sts.append(o)
        show(sts); fit(sts, 30, 14, 50); render("lienzos_dorso")
        fit(sts, 200, 14, 50); render("lienzos_frente")

    if FAMILY == "wha":
        W = WHA
        ALLW = []
        # espejo
        lay(W["WHA_MirrorStand_old"], (-0.55, 0, 0), (0, 0, 0)); lay(W["WHA_MirrorFrame_old"], (-0.55, 0, 1.12), (0, 0, 0))
        lay(W["WHA_MirrorStand"], (0.55, 0, 0), (0, 0, 0)); lay(W["WHA_MirrorFrame"], (0.55, 0, 1.12), (0, 0, 0))
        labs = [label("antes", (-0.55, -0.35, 0.001), 0.09, (0, 0, 0)), label("después", (0.55, -0.35, 0.001), 0.09, (0, 0, 0))]
        ALL += labs
        objs = [W["WHA_MirrorStand_old"], W["WHA_MirrorFrame_old"], W["WHA_MirrorStand"], W["WHA_MirrorFrame"]]
        show(objs + labs); fit(objs + labs, -12, 12, 50); render("w4_espejo_antes_despues")
        # poste con la linterna colgada
        lay(W["WHA_LanternPost_old"], (2.2, 0, 0), (0, 0, 0)); lay(W["lant_old"], (2.2 + 0.48, 0, 1.955), (0, 0, 0))
        lay(W["WHA_LanternPost"], (3.4, 0, 0), (0, 0, 0)); lay(W["lant"], (3.4 + 0.48, 0, 1.955), (0, 0, 0))
        labs = [label("antes", (2.4, -0.45, 0.001), 0.12, (0, 0, 0)), label("después", (3.6, -0.45, 0.001), 0.12, (0, 0, 0))]
        ALL += labs
        objs = [W["WHA_LanternPost_old"], W["lant_old"], W["WHA_LanternPost"], W["lant"]]
        show(objs + labs); fit(objs + labs, -15, 10, 50); render("w5_poste_antes_despues")
        objs = [W["WHA_LanternPost"]]
        show(objs + [W["lant"]]); fit([W["WHA_LanternPost"], W["lant"]], -30, 18, 50); render("w5_poste_cerca")
        # varita y libro
        lay(W["WHA_InkWand_old"], (5.0, 0.14, 0.025), (0, 0, 0)); lay(W["WHA_InkWand"], (5.0, -0.06, 0.025), (0, 0, 0))
        lay(W["WHA_SpellBook_old"], (5.45, 0.14, 0), (0, 0, 0)); lay(W["WHA_SpellBook"], (5.45, -0.16, 0), (0, 0, 0))
        labs = [label("antes", (4.82, 0.14, 0.001), 0.03, (0, 0, 0)), label("después", (4.81, -0.08, 0.001), 0.03, (0, 0, 0))]
        ALL += labs
        objs = [W["WHA_InkWand_old"], W["WHA_InkWand"], W["WHA_SpellBook_old"], W["WHA_SpellBook"]]
        show(objs + labs); fit(objs + labs, 0, 45, 50); render("w2_w3_libro_varita_antes_despues")
print("INFO", INFO)
print("LISTO")
