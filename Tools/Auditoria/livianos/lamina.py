# Lámina antes/después de faroles, plumas y tintero (Cycles por CPU). La corre lamina.sh.
# Args: <raiz_del_repo> <antes.json> <despues.json> <salida.png> <cerca|lejos>
# «lejos» muestra cada objeto con el tamaño en píxeles que tiene en el juego (60° de alto a 1080p); el contorno de tinta es un casco aproximado.
import bpy, json, math, os, sys
from mathutils import Vector, Matrix, Euler
ROOT, BEFORE, AFTER, OUT, MODE = sys.argv[sys.argv.index("--") + 1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
KIT = os.path.join(ROOT, "Assets/_Project/Art/Models/WHA/Escritura/")

def material(name, build):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial"); nt.links.new(build(nt), out.inputs[0]); return m
def paint(nt, culled=True):
    c = nt.nodes.new("ShaderNodeVertexColor"); c.layer_name = "Col"
    g = nt.nodes.new("ShaderNodeGamma"); g.inputs[1].default_value = 2.2
    b = nt.nodes.new("ShaderNodeBsdfDiffuse"); nt.links.new(c.outputs[0], g.inputs[0]); nt.links.new(g.outputs[0], b.inputs[0])
    return cull(nt, b.outputs[0]) if culled else b.outputs[0]
def paint_both(nt):
    return paint(nt, False)
def cull(nt, shader, front=True):
    """Como en Unity: las caras de atrás no se dibujan (así se nota una cara dada vuelta)."""
    geo = nt.nodes.new("ShaderNodeNewGeometry"); t = nt.nodes.new("ShaderNodeBsdfTransparent"); mix = nt.nodes.new("ShaderNodeMixShader")
    nt.links.new(geo.outputs["Backfacing"], mix.inputs[0]); nt.links.new(shader, mix.inputs[1]); nt.links.new(t.outputs[0], mix.inputs[2])
    return mix.outputs[0]
def flat(rgb):
    def f(nt):
        e = nt.nodes.new("ShaderNodeEmission"); e.inputs[0].default_value = (*rgb, 1); return cull(nt, e.outputs[0])
    return f
def glass(nt):
    w = nt.nodes.new("ShaderNodeLayerWeight"); w.inputs[0].default_value = 0.4
    r = nt.nodes.new("ShaderNodeValToRGB"); r.color_ramp.elements[0].color = (1.0, 0.72, 0.30, 1); r.color_ramp.elements[1].color = (0.72, 0.42, 0.16, 1)
    e = nt.nodes.new("ShaderNodeEmission"); nt.links.new(w.outputs["Facing"], r.inputs[0]); nt.links.new(r.outputs[0], e.inputs[0])
    return cull(nt, e.outputs[0])
PAINT, GLASS, INK, TEXT = material("p", paint), material("g", glass), material("i", flat((0.013, 0.018, 0.033))), material("t", flat((0.02, 0.02, 0.02)))
PAINT2 = material("p2", paint_both)
TINT = material("tinta", flat((0.015, 0.012, 0.05)))

def link(name, me):
    o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); return o
def hull(o, w):
    """Contorno: copia soldada, inflada por la normal y dada vuelta."""
    import bmesh
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bm.normal_update()
    for v in bm.verts: v.co += v.normal * w
    bmesh.ops.reverse_faces(bm, faces=bm.faces)
    me = bpy.data.meshes.new("hull"); bm.to_mesh(me); bm.free(); me.materials.clear(); me.materials.append(INK)
    for p in me.polygons: p.material_index = 0
    h = link("hull", me); h.matrix_world = o.matrix_world; h.visible_shadow = False; return h
def lantern(path, key, scale=1.0):
    d = json.load(open(path))[key]; P, C = d["P"], d["C"]; parts = []; n = 0
    for s, T in enumerate(d["T"]):
        me = bpy.data.meshes.new(key); tri = [(T[i], T[i + 2], T[i + 1]) for i in range(0, len(T), 3)]; n += len(tri)
        me.from_pydata([(P[3 * i] * scale, P[3 * i + 2] * scale, P[3 * i + 1] * scale) for i in range(len(P) // 3)], [], tri)
        c = me.color_attributes.new("Col", "FLOAT_COLOR", "POINT"); c.data.foreach_set("color", [x for i in range(len(C) // 3) for x in (*C[3 * i:3 * i + 3], 1)])
        me.materials.append(GLASS if s else PAINT)
        o = link(key, me); parts.append(o)
        if s:   # el shader del vidrio usa la normal suavizada: acá, soldar y suavizar
            import bmesh
            bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bm.to_mesh(me); bm.free()
            for p in me.polygons: p.use_smooth = True
    return parts, n
def kit(model, extra=None):
    parts, n = [], 0
    for name in [model] + ([extra] if extra else []):
        old = set(bpy.data.objects); bpy.ops.wm.fbx_import(filepath=KIT + name + ".fbx")
        for o in [o for o in bpy.data.objects if o not in old]:
            ink = o.name.startswith("InkIndicator")
            if o.type != "MESH" or o.name.endswith("_Tinta") or (name == extra and not ink): o.hide_render = True; continue
            mw = o.matrix_world.copy(); o.parent = None; o.data.transform(mw); o.matrix_world = Matrix()
            if not ink:
                n += sum(len(p.vertices) - 2 for p in o.data.polygons)
                o.data.color_attributes[0].name = "Col"
            for p in o.data.polygons: p.use_smooth = False
            o.data.materials.clear(); o.data.materials.append(TINT if ink else PAINT); parts.append(o)
    return parts, n
# Blender descarta las caras dobles de las plumas de ave al importar: triángulos medidos en las mallas de Unity (ToolBrush, ToolFlatBrush,
# ToolBigBrush) y material sin recorte de caras de atrás, que es como se ven en el juego.
DOUBLE_SIDED = {"SM_Pluma_Gruesa": 1508, "SM_Pluma_Cincel": 1524, "SM_Pluma_Cartel": 1560}
def pen(name, light):
    if light: return kit(name + "_Reposo", name)
    parts, n = kit(name)
    if name in DOUBLE_SIDED:
        n = DOUBLE_SIDED[name]
        for o in parts:
            if o.data.materials[0] == PAINT: o.data.materials[0] = PAINT2
    return parts, n

PENS = ["Fina", "Media", "Gruesa", "Cincel", "Cartel"]
# (rótulo, función(liviano) -> piezas, giro, tamaño del objeto en m, distancia de juego en m)
LYING = (0, math.radians(90), math.radians(12))
ITEMS = [("Farol apoyado", lambda l: lantern(AFTER if l else BEFORE, "apoyado", 1.5), (0, 0, 0.3), 0.32, 2.5),
         ("Farol colgado", lambda l: lantern(AFTER if l else BEFORE, "colgado"), (0, 0, 0.3), 0.44, 2.5)]
ITEMS += [("Pluma " + p.lower(), lambda l, p=p: pen("SM_Pluma_" + p, l), LYING, 0.23 if i < 2 else 0.36, 1.2) for i, p in enumerate(PENS)]
ITEMS += [("Tintero fijo", lambda l: kit("SM_InkwellFixedNormal" + ("_Liviano" if l else "")), (0, 0, math.radians(-40)), 0.28, 1.5)]
near = MODE == "cerca"
COLS = 4 if near else 2
el = math.radians(20)
fwd, right = Vector((0, math.cos(el), -math.sin(el))), Vector((1, 0, 0)); up = right.cross(fwd)
face = Matrix((right, up, -fwd)).transposed().to_4x4()
PX = 330 if near else 300      # píxeles por celda
def text(s, at, size):
    cu = bpy.data.curves.new("l", "FONT"); cu.body = s; cu.size = size; cu.align_x = "CENTER"; cu.materials.append(TEXT)
    link("l", cu).matrix_world = Matrix.Translation(at - fwd * 3) @ face
for i, (label, make, rot, size, dist) in enumerate(ITEMS):
    for light in (False, True):
        parts, n = make(light)
        # lejos: tamaño real en pantalla = alto / (2·d·tan 30°) · 1080
        s = 0.80 / size if near else (1080 / (2 * dist * math.tan(math.radians(30)))) / PX
        at = right * ((i % COLS) * 2 + (0.98 if light else 0.0)) - up * ((i // COLS) * 1.16)
        R = Euler(rot).to_matrix().to_4x4()
        pts = [R @ v.co for o in parts for v in o.data.vertices]
        lo, hi = (Vector(tuple(f(p[k] for p in pts) for k in range(3))) for f in (min, max))
        for o in list(parts):
            o.matrix_world = Matrix.Translation(at) @ Matrix.Scale(s, 4) @ Matrix.Translation(-(lo + hi) / 2) @ R
            if o.data.materials[0] in (PAINT, PAINT2):
                w = 0.0012 if dist < 2 else 0.0025
                h = hull(o, w)      # InkOutline ensancha solo en pantalla: acá, el casco va atrás para que no tape nada
                h.matrix_world = Matrix.Translation(fwd * w * s * 2.5) @ o.matrix_world
        where = "" if near else f" a {dist} m".replace(".", ",")
        text(f"{label}{where}: {'después' if light else 'antes'}, {n}", at - up * 0.53, 0.066 if near else 0.052)
rows = math.ceil(len(ITEMS) / COLS); W, H = COLS * 2 + 0.05, rows * 1.16 + 0.02
cam = link("cam", bpy.data.cameras.new("cam")); cam.data.type = "ORTHO"; cam.data.ortho_scale = max(W, H); cam.data.clip_end = 100
cam.matrix_world = Matrix.Translation(right * ((COLS * 2 - 1) / 2 - 0.01) - up * ((rows - 1) * 0.58 + 0.02) - fwd * 20) @ face; sc.camera = cam
sun = link("sun", bpy.data.lights.new("sun", "SUN")); sun.data.energy = 3; sun.rotation_euler = (math.radians(48), 0, math.radians(-30))
sc.world = bpy.data.worlds.new("w"); sc.world.use_nodes = True
bg = sc.world.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.62, 0.62, 0.60, 1); bg.inputs[1].default_value = 0.8
r = sc.render; r.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = 16; sc.cycles.use_denoising = False; sc.cycles.max_bounces = 1
sc.cycles.transparent_max_bounces = 16; r.threads_mode = "FIXED"; r.threads = 3; sc.view_settings.view_transform = "Standard"
r.resolution_x, r.resolution_y = int(W * PX), int(H * PX); r.filepath = OUT
bpy.ops.render.render(write_still=True)
