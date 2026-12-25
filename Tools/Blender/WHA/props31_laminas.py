# Láminas antes/después de los props de props31.py (misma luz, misma escala por par). Cycles por CPU, sin abrir la interfaz.
#   blender.exe -b -P Tools/Blender/WHA/props31_laminas.py -- <raiz_del_repo> <antes.json> <carpeta_de_salida> [--solo=grupo2,cueva] [--muestras=24]
# antes.json: mallas horneadas que hay en Art/Generated, volcadas con Tools/Auditoria/volcar_generadas.mjs.
# «Después» arma cada prop con los FBX como lo hace el código del editor (mismas matrices, colores de vértice, suavizado y contorno).
import bpy, json, math, os, sys
from mathutils import Matrix, Vector

A = sys.argv[sys.argv.index("--") + 1:]
ROOT, ANTES, OUT = A[0], A[1], A[2]
SOLO = [n for a in A if a.startswith("--solo=") for n in a.split("=", 1)[1].split(",")]
PX = int(next((a.split("=")[1] for a in A if a.startswith("--px=")), 420))
SPP = int(next((a.split("=")[1] for a in A if a.startswith("--muestras=")), 24))
FBX = os.path.join(ROOT, "Assets", "_Project", "Art", "Models", "WHA", "Muebles")
ESCR = os.path.join(ROOT, "Assets", "_Project", "Art", "Models", "WHA", "Escritura")
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
GEN = {d["n"]: d for d in json.load(open(ANTES, encoding="utf-8"))}
CACHE = {}
I = Matrix.Identity(4)
T = lambda x, y, z: Matrix.Translation((x, y, z))
S = lambda x, y, z: Matrix.Diagonal((x, y, z, 1))


def RY(deg):        # Quaternion.Euler(0, deg, 0) de Unity (mano izquierda)
    a = math.radians(deg); c, s = math.cos(a), math.sin(a)
    return Matrix(((c, 0, s, 0), (0, 1, 0, 0), (-s, 0, c, 0), (0, 0, 0, 1)))


def RX(deg):
    a = math.radians(deg); c, s = math.cos(a), math.sin(a)
    return Matrix(((1, 0, 0, 0), (0, c, -s, 0), (0, s, c, 0), (0, 0, 0, 1)))


def srgb(c):
    return tuple(12.92 * x if x <= 0.0031308 else 1.055 * x ** (1 / 2.4) - 0.055 for x in (max(0, min(1, v)) for v in c[:3]))


def gen(name, keep=None):
    """Triángulos [(p0, p1, p2, color sRGB)] en coordenadas de Unity de una malla horneada."""
    d = GEN[name]; P, C, Tr = d["P"], d["C"], d["T"]
    out = []
    for i in range(0, len(Tr), 3):
        a = Tr[i:i + 3]
        t = tuple(Vector(P[3 * k:3 * k + 3]) for k in a) + (tuple(min(1, x) for x in C[3 * a[0]:3 * a[0] + 3]),)
        if keep is None or keep(t):
            out.append(t)
    return out


def fbx(model, folder=None):
    """{pieza: [(p0, p1, p2, color, material)]} de un FBX, en coordenadas de Unity."""
    if model in CACHE:
        return CACHE[model]
    before = set(bpy.data.objects)
    bpy.ops.wm.fbx_import(filepath=os.path.join(folder or FBX, model + ".fbx"))
    new = [o for o in bpy.data.objects if o not in before]
    bpy.context.view_layer.update()
    res = {}
    for o in new:
        if o.type != 'MESH' or o.name.startswith(("COL_", "F_", "SLOT_")) or "_Tinta" in o.name:
            continue
        me = o.data; me.calc_loop_triangles(); mw = o.matrix_world
        col = me.color_attributes.get("Col")
        tris = []
        for lt in me.loop_triangles:
            ps = [mw @ me.vertices[v].co for v in lt.vertices]
            ps = [Vector((-p.x, p.z, -p.y)) for p in ps]          # inversa de muebles.U (espeja: se da vuelta el orden)
            m = me.materials[lt.material_index] if me.materials else None
            c = col.data[lt.loops[0] if col.domain == 'CORNER' else lt.vertices[0]].color if col else m.diffuse_color
            tris.append((ps[0], ps[2], ps[1], srgb(c), m.name.split(".")[0] if m else ""))
        res[o.name.split(".")[0]] = tris
    for o in new:
        bpy.data.objects.remove(o, do_unlink=True)
    CACHE[model] = res
    return res


def put(model, m=I, pieces=None, recolor=None, folder=None):
    out = []
    for name, tris in fbx(model, folder).items():
        if pieces and name not in pieces:
            continue
        for a, b, c, col, mat in tris:
            out.append((m @ a, m @ b, m @ c, recolor(mat, col) if recolor else col))
    return out


# ---------------------------------------------------------------- armados: las mismas cuentas que el C#
TILT = 65.0

def book_stand(cy, tilt, board, paper=0.0, along=-1.0):
    """CanvasDesigns.BookStand con el kit SM_Atril_Libro (pie en el origen, cara hacia -z)."""
    R = RX(tilt)
    n, up = R @ Vector((0, 0, -1)), R @ Vector((0, 1, 0))
    ctr = Vector((0, cy, 0))
    head = lambda at, sc=(1, 1, 1): Matrix.Translation(at) @ R @ S(*sc)
    hw, hh, thick = board[0] / 2, board[1] / 2, 0.04
    k = "SM_Atril_Libro"
    out = []
    if paper <= 0:
        out += put(k, head(ctr, (board[0] / 0.52, board[1] / 0.42, 1)), ["P_Tabla"])
    else:
        inner = paper / 2 - 0.03
        bx, by = hw - inner, hh - inner
        for s in (-1, 1):
            out += put(k, head(ctr + up * (s * (inner + by / 2)), (board[0], by / 0.08, 1)), ["P_Liston"])
            out += put(k, Matrix.Translation(ctr + Vector((s * (inner + bx / 2), 0, 0))) @ R @ Matrix.Rotation(math.radians(90), 4, 'Z') @ S(inner * 2, bx / 0.08, 1), ["P_Liston"])
    low = ctr - up * ((paper / 2 if paper > 0 else hh) + 0.011)
    out += put(k, head(low, (board[0] / 0.52, 1, 1)), ["P_Repisa"])
    hold = ctr - n * (thick + 0.002) + up * (hh * along)
    top = hold.y - 0.005
    xh, zb, zf = min(0.2, hw), min(0.2, hh), min(0.25, hh)
    out += put(k, T(hold.x, 0, hold.z + (zb - zf) / 2) @ S(xh / 0.2, 1, (zb + zf) / 0.4), ["P_Base"])
    out += put(k, T(hold.x, 0, hold.z), ["P_Zocalo"])
    out += put(k, T(hold.x, 0.115, hold.z) @ S(1, top - 0.115 - 0.1, 1), ["P_Fuste"])
    out += put(k, T(hold.x, top, hold.z), ["P_Cabezal"])
    return out


def lectern(tris_books=True):
    R = Matrix.Translation((0, 1.2, 0))
    return book_stand(1.2, TILT, (0.52, 0.42), 0, 0)


def signpost(colors, yaws):
    out = put("SM_Flecha", I, ["P_PosteFlechas"])
    for i, (c, y) in enumerate(zip(colors, yaws)):
        out += put("SM_Flecha", T(0, 2.2 - 0.32 * i, 0) @ RY(y), ["P_Flecha"], lambda m, col, c=c: tuple(a * b for a, b in zip(col, c)))
    return out


# colores de Signposts.All (Nexo): Torre, Laboratorio, Archivo, Lago
NEXO = [tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)) for h in ("8E6B4A", "4F7FC4", "C9B27A", "2F7FB0")]

def giros(d):
    """Hacia dónde apunta cada flecha de la malla de antes: el vértice más lejano a la altura de cada tabla."""
    P = d["P"]; pts = [Vector(P[i:i + 3]) for i in range(0, len(P), 3)]
    return [math.degrees(math.atan2(q.x, q.z)) for y in (2.2, 1.88, 1.56, 1.24) for q in [max((p for p in pts if abs(p.y - y) < 0.01), key=lambda p: p.x ** 2 + p.z ** 2)]]


def stamp(r):
    return put("SM_Sello", S(r, 1, r), ["P_SelloBase"]) + put("SM_Sello", I, ["P_SelloMango"])


def libro(c):
    return put("SM_Libro_Movil", I, None, lambda m, col: tuple(a * b for a, b in zip(col, c)) if m.startswith("WHA_BookCover") else col)


def crag(index):
    k = 1 + 0.12 * (index % 3)
    out = []
    kinds = "AB"
    for i, (at, size, h, yaw, scale_at, scale_sz, kind, spin) in enumerate((
            ((0, 0), (3.4 * k, 2.8 * k), 2.8 * k, 8, k, 1, kinds[0], 0), ((2 * k, k), (1.6, 1.6), 1.8 * k, -12, 1, 1, kinds[1], 90),
            ((3 * k, 2.1 * k), (1.3, 1.3), 0.9, 20, 1, 1, "C", 180), ((-1.3 * k, -1.7 * k), (1.6, 1.4), 1.4, 30, 1, 1, "C", 0))):
        spin = (spin + 180 * (index % 2)) % 360
        lo, top = -0.4, h
        q = spin % 180 == 90
        sx, sz = (size[1], size[0]) if q else size
        out += put("SM_Penasco_" + kind, T(at[0], (lo + top) / 2, at[1]) @ RY(yaw + spin) @ S(sx, top - lo, sz))
    x0 = -1.9 * k - 0.3
    st = lambda kc, tc: (lambda m, col: tuple(min(1, a) for a in (tc if "Musgo" in m else kc)))
    A_, B_, M_ = (.68, .64, .57), (.52, .49, .44), (.36, .55, .27)
    for i in range(4):
        out += put("SM_Penasco_D", T(x0 - 0.42 - i * 0.82, 0.2, 2) @ RY(3 * i + 180 * (i % 2)) @ S(0.8, 0.8, 0.62), None, st(B_, A_))
    for i in range(3):
        out += put("SM_Penasco_D", T(x0 - 0.83 - i * 0.82, 0.82, 2) @ RY(-4 * i + 180 * (i % 2)) @ S(0.78, 0.45, 0.56), None, st(B_, M_))
    return out


def cueva():
    """Lo de adentro (roca de CaveInterior, piso, escalones, cristales, farol) queda igual: se sacan los bloques Rock/Moss de afuera."""
    f = GEN["Struct_Cave"].get("f", 0.6)
    old = gen("Struct_Cave", lambda t: not exterior(t))
    return old + put("SM_Cueva_Monte", T(0, f, 0))


def exterior(t):
    r, g, b = t[3]
    area = (t[1] - t[0]).cross(t[2] - t[0]).length / 2
    return area > 0.35 and max(r, g, b) > 0.44 and max(abs(p.x) for p in t[:3]) < 9


# ---------------------------------------------------------------- escena
def material():
    m = bpy.data.materials.new("v"); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    b.inputs["Roughness"].default_value = 0.9
    c = nt.nodes.new("ShaderNodeVertexColor"); c.layer_name = "Col"
    g = nt.nodes.new("ShaderNodeGamma"); g.inputs[1].default_value = 2.2
    nt.links.new(c.outputs[0], g.inputs[0]); nt.links.new(g.outputs[0], b.inputs["Base Color"])
    ink = bpy.data.materials.new("tinta"); ink.use_nodes = True; nt = ink.node_tree
    for n in list(nt.nodes):
        nt.nodes.remove(n)
    o = nt.nodes.new("ShaderNodeOutputMaterial"); mix = nt.nodes.new("ShaderNodeMixShader"); geo = nt.nodes.new("ShaderNodeNewGeometry")
    e = nt.nodes.new("ShaderNodeEmission"); e.inputs[0].default_value = (0.02, 0.014, 0.012, 1); tr = nt.nodes.new("ShaderNodeBsdfTransparent")
    nt.links.new(geo.outputs["Backfacing"], mix.inputs[0]); nt.links.new(tr.outputs[0], mix.inputs[1]); nt.links.new(e.outputs[0], mix.inputs[2])
    nt.links.new(mix.outputs[0], o.inputs[0])
    return m, ink


MAT, INK = material()

def suaves(pos, faces, ang):
    """Las normales de MeshSmoothing.Smooth: pesadas por área, con ángulo de corte."""
    V = [Vector(p) for p in pos]
    fn = [(V[b] - V[a]).cross(V[c] - V[a]) for a, b, c in faces]
    un = [n.normalized() for n in fn]
    at = {}
    for i, f in enumerate(faces):
        for v in f:
            at.setdefault(v, []).append(i)
    cosa = math.cos(math.radians(ang)) - 1e-4
    return [sum((fn[u] for u in at[v] if u != i and un[i].dot(un[u]) >= cosa), fn[i].copy()).normalized() for i, f in enumerate(faces) for v in f]


def mesh_obj(tris, smooth, ink_w, name="x"):
    """Malla para mostrar: (x, y, z) de Unity -> (x, z, y), que deja izquierda y derecha como en el juego."""
    pos, idx, faces, cols = [], {}, [], []
    for t in tris:
        f = []
        for p in (t[0], t[2], t[1]):
            k = (round(p.x, 4), round(p.y, 4), round(p.z, 4))
            if k not in idx:
                idx[k] = len(pos); pos.append((p.x, p.z, p.y))
            f.append(idx[k])
        if len(set(f)) == 3:
            faces.append(f); cols.append(t[3])
    me = bpy.data.meshes.new(name); me.from_pydata(pos, [], faces)
    at = me.color_attributes.new("Col", 'FLOAT_COLOR', 'CORNER')
    at.data.foreach_set("color", [x for c in cols for _ in range(3) for x in (c[0], c[1], c[2], 1)])
    if smooth:
        me.shade_smooth(); me.normals_split_custom_set(suaves(pos, faces, smooth))
    me.materials.append(MAT)
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    h = None
    if ink_w:
        hm = bpy.data.meshes.new(name + "_t"); hm.from_pydata(pos, [], faces); hm.shade_smooth(); hm.update()
        nrm = [v.normal.copy() for v in hm.vertices]
        for v, n in zip(hm.vertices, nrm):
            v.co = v.co + n * ink_w
        hm.materials.append(INK)
        h = bpy.data.objects.new(name + "_t", hm); bpy.context.scene.collection.objects.link(h)
        h.visible_shadow = False; h.visible_diffuse = False
    return [o] + ([h] if h else [])


def sheet(name, rows, cols=2, title=None, az=32, el=20, cell=(1.0, 1.0), px=None, smooth=0):
    """rows = [(etiqueta, tris_antes, tris_despues[, opciones])]; cada par en dos celdas vecinas y a la misma escala."""
    sc = bpy.context.scene
    for o in list(sc.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    a, e = math.radians(az), math.radians(el)
    fwd = Vector((math.sin(a) * math.cos(e), math.cos(a) * math.cos(e), -math.sin(e))); right = Vector((math.cos(a), -math.sin(a), 0)); up = right.cross(fwd)
    tm = bpy.data.materials.new("t"); tm.use_nodes = True; nt = tm.node_tree; em = nt.nodes.new("ShaderNodeEmission"); em.inputs[0].default_value = (0.03, 0.02, 0.02, 1)
    nt.links.new(em.outputs[0], nt.nodes["Material Output"].inputs[0])
    R = Matrix((right, up, -fwd)).transposed().to_4x4()
    cw, ch = cell
    def text(s, at, size):
        cu = bpy.data.curves.new("l", "FONT"); cu.body = s; cu.size = size; cu.align_x = 'CENTER'; cu.materials.append(tm)
        l = bpy.data.objects.new("l", cu); sc.collection.objects.link(l); l.matrix_world = Matrix.Translation(at - fwd * 3) @ R
    ncol = cols * 2
    for i, row in enumerate(rows):
        lab, before, after = row[:3]; opt = row[3] if len(row) > 3 else {}
        sm = opt.get("smooth", smooth)
        disp = lambda p: Vector((p.x, p.z, p.y))
        def ext(tris):
            ps = [disp(p) for t in tris for p in t[:3]]
            r, u = [p.dot(right) for p in ps], [p.dot(up) for p in ps]
            return min(r), max(r), min(u), max(u), sum(p.dot(fwd) for p in ps) / len(ps)
        E = [ext(t) for t in (before, after) if t]
        s = min(0.88 * cw / max(x[1] - x[0] for x in E), 0.8 * ch / max(x[3] - x[2] for x in E))
        for j, tris in enumerate((before, after)):
            n_tri = len(tris)
            c0 = (i % cols) * 2 + j; r0 = i // cols
            t = right * (c0 * cw) - up * (r0 * ch)
            if tris:
                x = ext(tris)
                ctr = right * (x[0] + x[1]) / 2 + up * (x[2] + x[3]) / 2 + fwd * x[4]
                M = Matrix.Translation(t + up * 0.03) @ Matrix.Scale(s, 4) @ Matrix.Translation(-ctr)
                if "suelo" in opt:          # el terreno, a la altura a la que tapa el pie
                    r_, y_ = opt["suelo"]
                    disc = [Vector((r_ * math.cos(math.radians(q)), y_, r_ * math.sin(math.radians(q)) - 3)) for q in range(0, 360, 10)]
                    tris = tris + [(Vector((0, y_, -3)), disc[(k + 1) % 36], disc[k], (0.45, 0.62, 0.33)) for k in range(36)]
                for o in mesh_obj(tris, sm, 0.0042 / s):
                    o.matrix_world = M
            text(f"{lab} — {'antes' if j == 0 else 'después'}: {n_tri} tri" if tris else f"{lab} — no existía", t - up * (ch * 0.47), 0.043)
    nrow = math.ceil(len(rows) / cols)
    W, H = ncol * cw, nrow * ch + (0.12 if title else 0)
    if title:
        text(title, right * ((ncol - 1) * cw / 2) + up * (ch * 0.5 + 0.02), 0.07)
    cam = bpy.data.cameras.new("c"); cam.type = 'ORTHO'; cam.ortho_scale = max(W, H); cam.clip_end = 200
    co = bpy.data.objects.new("c", cam); sc.collection.objects.link(co); sc.camera = co
    co.matrix_world = Matrix.Translation(right * ((ncol - 1) * cw / 2) - up * ((nrow - 1) * ch / 2 - (0.06 if title else 0)) - fwd * 60) @ R
    su = bpy.data.lights.new("s", "SUN"); su.energy = 3; su.angle = 0.05; so = bpy.data.objects.new("s", su); sc.collection.objects.link(so)
    so.rotation_euler = (math.radians(48), 0, math.radians(-az - 38 + 90 - 90))
    wd = bpy.data.worlds.new("w"); wd.use_nodes = True; bg = wd.node_tree.nodes["Background"]; bg.inputs[0].default_value = (.75, .76, .8, 1); bg.inputs[1].default_value = .8; sc.world = wd
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = SPP; sc.cycles.use_denoising = False
    sc.cycles.max_bounces = 6; sc.cycles.diffuse_bounces = 1; sc.cycles.transparent_max_bounces = 8
    sc.render.threads_mode = 'FIXED'; sc.render.threads = 3
    sc.render.resolution_x, sc.render.resolution_y = int(W * (px or PX)), int(H * (px or PX)); sc.view_settings.view_transform = 'Standard'
    sc.render.image_settings.file_format = 'JPEG' if name.endswith(".jpg") else 'PNG'; sc.render.image_settings.quality = 88
    sc.render.filepath = os.path.join(OUT, name); bpy.ops.render.render(write_still=True)
    print("LAMINA", name, [(r[0], len(r[1] or []), len(r[2])) for r in rows])


if __name__ == "__main__":
    q = lambda n: not SOLO or n in SOLO
    if q("grupo2"):
        sheet("1_mesa_libro_maceta_vela_pesa.jpg", [
            ("Mesa de herramientas", gen("Table_LabToolTable"), put("SM_Mesa_120x50")),
            ("Libro", gen("Prop_Book"), libro((0.25, 0.46, 0.55))),
            ("Maceta", gen("Prop_Pot"), put("SM_Maceta")),
            ("Vela", gen("Prop_Candle"), put("SM_Vela")),
            ("Pesa", gen("Weight"), put("SM_Pesa")),
            ("Libro del viento (atril)", gen("Book_wind-primer"), put("SM_Book", folder=ESCR, recolor=lambda m, c: (0.36, 0.6, 0.5) if m == "WHA_BookCover" else (0.25, 0.42, 0.35) if m == "WHA_BookCoverSpine" else c)),
        ], title="modelos31: mesa y objetos sueltos")
    if q("grupo3"):
        sheet("2_atriles_portaplumas_carteles_sellos.jpg", [
            ("Atril de libro", gen("Lab20_GrimoireLectern"), book_stand(1.17, 50, (0.5, 0.45), 0, 0)),
            ("Atril con papel", gen("Tutorial_Trace_Ring_Lectern_Support"), book_stand(1.2, 45, (0.65, 0.65), 0.55)),
            ("Portaplumas de pie", gen("PenRest_Post"), put("SM_Portaplumas")),
            ("Portaplumas de mesa", gen("PenRest_Desk"), put("SM_Portaplumas", T(0, -0.9, 0), ["P_Bandeja"])),
            ("Cartel", gen("Sign_Sign_Struct_Cave"), put("SM_Cartel")),
            ("Flechas", gen("Signpost_Nexus"), signpost(NEXO, giros(GEN["Signpost_Nexus"]))),
            ("Cartel de tienda", gen("Shop_NoteBoard"), put("SM_Cartel_Tienda")),
            ("Sello M", gen("Stamp_M"), stamp(0.1)),
        ], title="modelos31: atriles, portaplumas, carteles y sellos")
    if q("rocas"):
        sheet("3_penascos.jpg", [("Peñasco 1", gen("Struct_Crag_1"), crag(1)), ("Peñasco 2", gen("Struct_Crag_2"), crag(2))], cols=1, title="modelos31: peñascos", smooth=75, cell=(1.6, 1.1), az=-25)
    if q("cueva"):
        new = cueva()
        sheet("4_cueva.jpg", [("Cueva, frente", gen("Struct_Cave"), new, {"suelo": (11, -0.1)})], cols=1, title="modelos31: cueva", smooth=60, cell=(1.6, 1.25), az=200, el=14)
    if "chequeo" in SOLO:
        # desde el pasillo y la cámara (a la altura de los ojos) nada de lo nuevo puede verse, salvo por la boca; desde afuera, sin agujeros
        from mathutils.bvhtree import BVHTree
        f0 = GEN["Struct_Cave"].get("f", 0.6)
        adentro = gen("Struct_Cave", lambda t: not exterior(t)); nuevo = put("SM_Cueva_Monte", T(0, f0, 0))
        tr = lambda L: BVHTree.FromPolygons([p for t in L for p in t[:3]], [(i, i + 1, i + 2) for i in range(0, 3 * len(L), 3)])
        bi, bn, bv = tr(adentro), tr(nuevo), tr(gen("Struct_Cave", exterior))
        for z in (-5, -3, -1, 0.5, 1.8, 2.8, 3.4):
            o = Vector((0, f0 + 1.6, z)); mal, cerca, viejo = 0, 99.0, 0
            for i in range(2000):
                y = 1 - 2 * (i + 0.5) / 2000; k = math.sqrt(1 - y * y); d = Vector((k * math.cos(i * 2.399963), y, k * math.sin(i * 2.399963)))
                h, g = bn.ray_cast(o, d), bi.ray_cast(o, d)
                if h[0] is not None and (g[0] is None or h[3] < g[3] - 0.01) and h[0].z < 2.9:
                    mal += 1; cerca = min(cerca, h[3])
                h = bv.ray_cast(o, d)
                viejo += h[0] is not None and (g[0] is None or h[3] < g[3] - 0.01) and h[0].z < 2.9
            print(f"CHEQUEO z={z}: rayos que chocan primero con la roca nueva antes de la boca: {mal} (más cerca: {cerca:.2f} m); con los bloques de antes: {viejo}")
        libre = min((abs(p.x) for t in nuevo for p in t[:3] if f0 < p.y < f0 + 2.6 and p.z > 2), default=9)
        techo = min((p.y - f0 for t in nuevo for p in t[:3] if abs(p.x) < 1.1 and p.z > 2 and p.y > f0 + 1), default=9)
        print(f"CHEQUEO boca: media luz {libre:.2f} m, alto {techo:.2f} m")
    if q("cueva_lados"):
        new = cueva()
        for i, az in enumerate((150, 250, 20)):
            sheet(f"cueva_{az}.jpg", [("Cueva", gen("Struct_Cave"), new, {"suelo": (11, -0.1)})], cols=1, smooth=60, cell=(1.6, 1.1), az=az, el=28)
