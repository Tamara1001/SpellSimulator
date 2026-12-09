# Tanda plumas19 (pedido de Tamara: «lápices, pinceles y plumas son feos; que sean todas PLUMAS y mucho más lindas»).
# Cinco plumas de mojar, una por grosor de BrushRules.Catalog, con la misma punta, el mismo largo y el mismo origen que la
# herramienta de hoy (ToolModels: el CapsuleCollider y el RaycastTool no cambian). Estilo taller de brujas: mango torneado de
# madera laqueada con latón, plumín corto y chato (el de la pluma de Coco que le gusta a Tamara) con ranura y agujero, un tubito
# de tinta que se vacía (InkIndicator: PhysicalTool lo escala en Y según la tinta) y, en las gruesas, una pluma de ave.
# Se distinguen a simple vista: plumín cada vez más ancho (aguja, redondo, cuchara, cincel, cartel), color del anillo esmaltado
# y de la gema, color de la laca y pluma de ave (ninguna, ninguna, chica, mediana, grande).
# Uso (sin interfaz):
#   blender.exe -b -P Tools/Blender/WHA/plumas19.py -- <raiz_del_repo> [--sin-render]
# Reusa las utilidades de escritura.py (materiales, loft/lathe, casco de tinta, finish/export) sin exportar nada de ese script.
import os, sys, math
_argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
_ROOT = _argv[0] if _argv and not _argv[0].startswith("--") else os.getcwd()
_RENDER = "--sin-render" not in _argv
_src = os.path.join(_ROOT, "Tools", "Blender", "WHA", "escritura.py")
# escritura.py corre con una familia que no existe: define todo y no arma ni exporta nada.
sys.argv = [sys.argv[0], "--", _ROOT, "--sin-render", "--familia", "ninguna"]
exec(compile(open(_src, encoding="utf-8").read(), _src, "exec"))
DO_RENDER = _RENDER
OUT_PNG = os.path.join(ROOT, "Docs", "Referencias", "WHA", "render", "plumas19")
os.makedirs(OUT_PNG, exist_ok=True)
EXPORTS.clear(); INFO.clear()
# Los FBX quedan en la tanda (la PC2 los copia a Assets/_Project/Art/Models/WHA/Escritura/ y Unity los importa).
ESCR_FBX = OUT_FBX
OUT_FBX = os.path.join(ROOT, "Logs", "tanda", "plumas19", "fbx")
os.makedirs(OUT_FBX, exist_ok=True)

B, BD, S, SD = M["brass"], M["brass_dark"], M["steel"], M["steel_dark"]
M["vial"] = mat("WHA_InkVialPale", (0.80, 0.86, 0.88))          # vidrio vacío (opaco, claro): se ve arriba de la tinta
M["vial_hi"] = mat("WHA_InkVialShine", (0.95, 0.97, 0.98))
M["quill_shaft"] = mat("WHA_FeatherShaft", (0.90, 0.86, 0.76))

# Cada pluma: punta y tope como hoy (Docs/Arte/modelos_escritura.md), radio del collider de hoy como tope del ancho.
TIERS = [
    dict(name="SM_Pluma_Fina", tool="Pen", tip=-0.100, top=0.102, nib="aguja", nib_len=0.020, nib_w=0.0042,
         lac=(0.30, 0.14, 0.34), gem=(0.20, 0.36, 0.86), feather=None, r=0.0082),
    dict(name="SM_Pluma_Media", tool="Pencil", tip=-0.118, top=0.106, nib="redondo", nib_len=0.023, nib_w=0.0050,
         lac=(0.44, 0.25, 0.13), gem=(0.16, 0.66, 0.40), feather=None, r=0.0086),
    dict(name="SM_Pluma_Gruesa", tool="Brush", tip=-0.140, top=0.132, nib="cuchara", nib_len=0.030, nib_w=0.0078,
         lac=(0.14, 0.42, 0.48), gem=(0.86, 0.20, 0.26), feather=(0.070, 0.011), r=0.0090),
    dict(name="SM_Pluma_Cincel", tool="FlatBrush", tip=-0.144, top=0.162, nib="cincel", nib_len=0.034, nib_w=0.0130,
         lac=(0.22, 0.30, 0.62), gem=(0.95, 0.62, 0.16), feather=(0.090, 0.014), r=0.0098),
    dict(name="SM_Pluma_Cartel", tool="BigBrush", tip=-0.145, top=0.196, nib="cartel", nib_len=0.040, nib_w=0.0220,
         lac=(0.62, 0.18, 0.22), gem=(0.56, 0.26, 0.80), feather=(0.120, 0.019), r=0.0110),
]

def nib_rings(kind, z0, L, w):
    """Plumín: (z, rx, ry, mat, exp). Teja de acero chata (ry chico), con hombros; z0 = punta."""
    if kind == "aguja":       # punta fina, hombros marcados (como el de Coco, más estilizado)
        prof = [(0.0, 0.0, 0.0), (0.08, 0.0011, 0.0004), (0.35, 0.0030, 0.0010), (0.58, 0.0042, 0.0015), (0.66, 0.0038, 0.0017),
                (0.80, 0.0044, 0.0024), (1.0, 0.0046, 0.0032)]
        return [(z0 + t * L, rx * w / 0.0042, ry, S, 2.0) for t, rx, ry in prof]
    if kind == "redondo":     # punta con bolita (trazo parejo)
        prof = [(0.0, 0.0008, 0.0005), (0.06, 0.0016, 0.0008), (0.35, 0.0034, 0.0012), (0.60, 0.0050, 0.0017), (0.68, 0.0045, 0.0019),
                (0.82, 0.0050, 0.0026), (1.0, 0.0052, 0.0034)]
        return [(z0 + t * L, rx * w / 0.0050, ry, S, 2.0) for t, rx, ry in prof]
    if kind == "cuchara":     # ancha y redonda, como una cuchara
        prof = [(0.0, 0.0022, 0.0006, 3.0), (0.05, 0.0045, 0.0009, 2.6), (0.22, 0.0072, 0.0014, 2.2), (0.45, 0.0078, 0.0018, 2.0),
                (0.66, 0.0060, 0.0021, 2.0), (0.80, 0.0062, 0.0028, 2.0), (1.0, 0.0060, 0.0036, 2.0)]
        return [(z0 + t * L, rx * w / 0.0078, ry, S, e) for t, rx, ry, e in prof]
    if kind == "cincel":      # filo recto, placa rectangular que se angosta
        prof = [(0.0, 1.00, 0.0007, 8.0), (0.04, 1.00, 0.0012, 7.0), (0.40, 0.92, 0.0018, 5.0), (0.62, 0.70, 0.0024, 4.0),
                (0.78, 0.55, 0.0030, 3.0), (1.0, 0.48, 0.0040, 2.4)]
        return [(z0 + t * L, f * w, ry, S, e) for t, f, ry, e in prof]
    # cartel: placa ancha doblada (dos chapas) con filo recto
    prof = [(0.0, 1.00, 0.0009, 10.0), (0.04, 1.00, 0.0016, 9.0), (0.45, 0.94, 0.0024, 6.0), (0.66, 0.62, 0.0032, 4.0),
            (0.82, 0.40, 0.0042, 3.0), (1.0, 0.33, 0.0055, 2.4)]
    return [(z0 + t * L, f * w, ry, S, e) for t, f, ry, e in prof]

def nib_ry(rings, z):
    for a, b in zip(rings, rings[1:]):
        if a[0] <= z <= b[0]:
            t = (z - a[0]) / max(1e-9, b[0] - a[0])
            return a[2] + (b[2] - a[2]) * t, a[1] + (b[1] - a[1]) * t
    return rings[-1][2], rings[-1][1]

def feather(L, W, z0, bare=0.14, droop=1.15):
    """Pluma de ave con cuerpo (plumas19 v2, devolución de Tamara): cañón pelado que sale de la virola, raquis visible de marfil,
    barbas a los dos lados (una más angosta) con panza, curvadas en cuchara y peinadas hacia la punta, y la punta con caída.
    Va como calco (doble cara, fuera del casco de contorno)."""
    parts = []
    n = 16
    # raquis: arranca casi vertical y se va curvando hacia atrás (+Y) cada vez más: la punta cae
    pts, tans = [], []
    x = Vector((0.0, 0.0, z0))
    steps = 48
    for k in range(steps + 1):
        t = k / steps
        ang = 0.20 + droop * t ** 1.8
        d = Vector((0.0, math.sin(ang), math.cos(ang)))
        pts.append(x.copy()); tans.append(d)
        x = x + d * (L / steps)
    def spine(t):
        f = min(steps, max(0.0, t * steps)); i = min(steps - 1, int(f)); u = f - i
        return pts[i].lerp(pts[i + 1], u), tans[i].lerp(tans[i + 1], u).normalized()
    side_ax = Vector((1.0, 0.0, 0.0))
    verts, faces, fm = [], [], []
    for side in (-1, 1):
        rows = []
        for i in range(n + 1):
            t = bare + (1.0 - bare) * i / n           # las barbas empiezan después del cañón pelado
            u = i / n
            c, tg = spine(t)
            up = tg.cross(side_ax).normalized() * side  # normal del plano de la barba
            # contorno: nace angosto, panza al 45 %, hombro y punta redondeada; un lado al 60 %
            prof = math.sin(math.pi * min(1.0, u * 0.98) ** 0.68) * (0.30 + 0.70 * min(1.0, u * 3.0) ** 0.5)
            w = W * (1.0 if side > 0 else 0.60) * prof
            if (side > 0 and i == 11) or (side < 0 and i == 9):
                w *= 0.88                               # dos o tres barbas separadas (muescas suaves)
            comb = 0.55 * w                             # las barbas se peinan hacia la punta
            base = c + side_ax * side * 0.0009
            mid = c + side_ax * side * (0.5 * w) + tg * (0.5 * comb) + up * side * (0.10 * w)   # cuchara: el medio se levanta
            out = c + side_ax * side * w + tg * comb - up * side * (0.04 * w)
            row = []
            for q in (base, mid, out):
                row.append(len(verts)); verts.append(tuple(q))
            rows.append(row)
        for i in range(n):
            for j in range(2):
                a_, b_, c_, d_ = rows[i][j], rows[i + 1][j], rows[i + 1][j + 1], rows[i][j + 1]
                f = (a_, b_, c_, d_) if side > 0 else (a_, d_, c_, b_)
                faces.append(f); fm.append(0)
                faces.append(tuple(reversed(f))); fm.append(0)     # doble cara (StylizedLit corta las de atrás)
    vane = mesh_from("Vane", verts, faces, [M["feather"]], fm)
    if M["feather_shade"] not in list(vane.data.materials):
        vane.data.materials.append(M["feather_shade"])
    tip_z = spine(0.80)[0]
    for i_, p in enumerate(vane.data.polygons):
        # último quinto de la pluma más oscuro (contra el raquis, la barba sigue clara)
        if (p.center - pts[0]).length > (tip_z - pts[0]).length:
            p.material_index = 1
    parts.append(vane)
    # raquis + cañón: tubo de marfil que se afina, más grueso en el cañón pelado
    seg = 9
    for k in range(seg):
        t0, t1 = k / seg, (k + 1) / seg
        a_, _ = spine(t0); b_, _ = spine(t1)
        r0 = 0.0017 * (1 - 0.85 * t0) ** 1.2; r1 = 0.0017 * (1 - 0.85 * t1) ** 1.2
        d = b_ - a_
        o = cyl(r0, d.length * 1.04, (a_ + b_) / 2, v=6, m=M["quill_shaft"], r2=max(r1, 0.00025))
        o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = d.to_track_quat('Z', 'Y')
        parts.append(o)
    return parts

def pluma(T):
    tip, top, L, w, r = T["tip"], T["top"], T["nib_len"], T["nib_w"], T["r"]
    lac = mat("WHA_PenLaca_" + T["name"][9:], T["lac"])
    lac_d = mat("WHA_PenLacaDark_" + T["name"][9:], tuple(c * 0.62 for c in T["lac"]))
    gem = mat("WHA_PenGem_" + T["name"][9:], T["gem"])
    enamel = mat("WHA_PenEnamel_" + T["name"][9:], tuple(min(1.0, c * 0.9 + 0.05) for c in T["gem"]))
    p, decals = [], []
    length = top - tip
    # ---- plumín (punta exacta en z = tip, sobre el eje)
    rings = nib_rings(T["nib"], tip, L, w)
    nib = loft("Nib", rings, n=10)
    for v in nib.data.vertices:                 # dorso convexo hacia -Y, panza casi plana
        if v.co.y > 0:
            v.co.y *= 0.3
    p.append(nib)
    # ranura(s) y agujero de respiro, en el dorso (y < 0); el plumín ancho lleva tres ranuras
    slits = [0.0] if T["nib"] in ("aguja", "redondo", "cuchara") else ([-0.45, 0.0, 0.45] if T["nib"] == "cartel" else [-0.35, 0.35])
    zs0, zs1 = tip + 0.0006, tip + 0.56 * L
    ryh, rxh = nib_ry(rings, tip + 0.6 * L)
    for sx in slits:
        ry, _ = nib_ry(rings, (zs0 + zs1) / 2)
        decals.append(box((0.00035, 0.0004, zs1 - zs0), (sx * w, -ry - 0.0001, (zs0 + zs1) / 2), SD))
        decals.append(sphere(0.00075 if T["nib"] == "aguja" else 0.0009, (sx * w, -ryh - 0.0001, tip + 0.6 * L), seg=6, rings=3, m=SD,
                             scale=(1, 0.35, 1.25)))
    # grabado del plumín: un arquito dorado bajo el agujero (ornamento)
    decals.append(box((min(0.6 * rxh * 2, 0.012), 0.0003, 0.0006), (0, -nib_ry(rings, tip + 0.74 * L)[0] - 0.0001, tip + 0.74 * L), B))
    # ---- virola (latón moleteado): de chata (plumín ancho) a redonda
    z = tip + L
    top_rx, top_ry = rings[-1][1], rings[-1][2]
    c0 = max(r * 0.78, top_rx * 1.05)
    collar = [(z - 0.0015, c0, max(top_ry * 1.3, 0.0040), B, 3.0 if top_rx > r else 2.0),
              (z + 0.004, c0 * 1.02, max(top_ry * 1.4, 0.0046), BD, 2.6 if top_rx > r else 2.0),
              (z + 0.005, c0 * 1.02, max(top_ry * 1.4, 0.0046), B, 2.4 if top_rx > r else 2.0),
              (z + 0.010, r * 0.80, r * 0.80, BD, 2.0), (z + 0.011, r * 0.80, r * 0.80, B, 2.0),
              (z + 0.016, r * 0.84, r * 0.84, B, 2.0), (z + 0.0175, r * 0.78, r * 0.78, B, 2.0)]
    p.append(loft("Collar", collar, n=12))
    z += 0.0175
    # ---- tramo de agarre: madera laqueada con cintura para los dedos y anillo esmaltado del color del grosor
    grip_len = 0.30 * length
    g = [(z, r * 0.78, lac), (z + 0.15 * grip_len, r * 0.70, lac), (z + 0.45 * grip_len, r * 0.66, lac),
         (z + 0.75 * grip_len, r * 0.76, lac), (z + 0.90 * grip_len, r * 0.86, enamel), (z + 0.97 * grip_len, r * 0.86, B),
         (z + grip_len, r * 0.88, B)]
    p.append(lathe("Grip", g, n=12, cap0=False, cap1=False))
    z += grip_len
    # ---- tubito de tinta: dos aros de latón, tres varillas y adentro el vidrio claro; la tinta (InkIndicator) lo tapa desde abajo
    vial_len = 0.18 * length
    p.append(lathe("VialRingLo", [(z, r * 0.92, B), (z + 0.004, r * 0.90, BD)], n=12))
    v0, v1 = z + 0.004, z + vial_len - 0.004
    core = lathe("VialCore", [(v0, r * 0.70, M["vial"]), (v1, r * 0.70, M["vial"])], n=12)
    p.append(core)
    decals.append(box((0.0006, 0.0002, (v1 - v0) * 0.8), (r * 0.30, -r * 0.715, (v0 + v1) / 2), M["vial_hi"]))   # brillo
    for k in range(3):
        a = math.radians(90 + 120 * k)
        st = box((0.0012, 0.0012, v1 - v0), (math.cos(a) * r * 0.78, math.sin(a) * r * 0.78, (v0 + v1) / 2), B)
        st.rotation_euler = (0, 0, a); p.append(st)
    p.append(lathe("VialRingHi", [(v1, r * 0.90, BD), (v1 + 0.004, r * 0.92, B)], n=12))
    ind = lathe("InkColumn", [(v0, r * 0.72, None), (v1, r * 0.72, None)], n=12)
    z = v1 + 0.004
    # ---- caña superior: se ensancha y vuelve a afinarse, con dos filetes de latón y una franja oscura
    up_len = top - z - 0.016
    u = [(z, r * 0.90, lac), (z + 0.25 * up_len, r * 1.00, lac), (z + 0.55 * up_len, r * 0.96, lac_d), (z + 0.60 * up_len, r * 0.94, lac),
         (z + 0.92 * up_len, r * 0.72, lac), (z + up_len, r * 0.66, B)]
    p.append(lathe("Upper", u, n=12, cap0=False, cap1=False))
    for f in (0.10, 0.66):
        zf = z + f * up_len
        rr = r * (0.90 + 0.10 * min(1.0, f / 0.25)) if f <= 0.25 else r * (1.0 - 0.2 * (f - 0.25))
        p.append(lathe("Fillet", [(zf, rr + 0.0004, B), (zf + 0.0022, rr + 0.0004, B)], n=12, cap0=False, cap1=False))
    z += up_len
    # ---- remate (plumas19 v2: nada de bolita, que se leía como goma). Punta exacta en z = top.
    h = top - z
    if T["feather"]:
        # cono de latón que se afina hasta una virola dorada fina de la que nace la pluma de ave
        p.append(lathe("Finial", [(z, r * 0.66, B), (z + 0.16 * h, r * 0.76, gem), (z + 0.26 * h, r * 0.70, BD), (z + 0.36 * h, r * 0.56, B),
                                  (z + 0.66 * h, r * 0.34, B), (z + 0.70 * h, r * 0.40, BD), (z + 0.80 * h, r * 0.40, B),
                                  (z + 0.86 * h, r * 0.36, B), (z + 0.94 * h, r * 0.36, B), (top, r * 0.42, BD)], n=12))
        fl, fw = T["feather"]
        decals += feather(fl * 1.1, fw * 1.45, top - 0.006)
    else:
        # gota de latón ornamentada: collarín con esmalte del grosor, cintura, bulbo con filete y aguja con perla
        p.append(lathe("Finial", [(z, r * 0.66, B), (z + 0.12 * h, r * 0.78, gem), (z + 0.20 * h, r * 0.72, BD), (z + 0.30 * h, r * 0.44, B),
                                  (z + 0.40 * h, r * 0.56, B), (z + 0.52 * h, r * 0.66, BD), (z + 0.56 * h, r * 0.66, B),
                                  (z + 0.68 * h, r * 0.50, B), (z + 0.80 * h, r * 0.22, B), (z + 0.86 * h, r * 0.16, B),
                                  (z + 0.92 * h, r * 0.20, BD), (top - 0.0006, r * 0.10, B), (top, 0.0, B)], n=12))
    o = finish(p, T["name"], TINTA_MANO, indicator=ind, decals=decals)
    INFO[T["name"]] = dict(tipo=T["tool"], punta=(0, tip, 0))
    return o

new_collection("Plumas19")
NEW = {T["name"]: pluma(T) for T in TIERS}

for root, kids, fname in EXPORTS:
    export(root, kids, fname)
    INFO.setdefault(fname, {})["tris"] = tris(root)
    INFO[fname]["tris_hijos"] = {k.name: tris(k) for k in kids}
    print("TRIS", fname, tris(root), {k.name: tris(k) for k in kids})
    # comprobación de la punta: el vértice más bajo tiene que estar en tip y sobre el eje
    zmin = min(v.co.z for v in root.data.vertices)
    print("PUNTA", fname, round(zmin, 4), "esperada", INFO[fname]["punta"][1])

# ================================================================ renders de revisión (antes / después, tubito, plumín)
if DO_RENDER:
    OLD_FBX = {"Pen": "SM_ToolDipPen", "Pencil": "SM_ToolPencil", "Brush": "SM_ToolBrush", "FlatBrush": "SM_ToolFlatBrush", "BigBrush": "SM_ToolBigBrush"}
    OLDS = {}
    for T in TIERS:
        path = os.path.join(ESCR_FBX, OLD_FBX[T["tool"]] + ".fbx")
        if not os.path.exists(path):
            continue
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=path, bake_space_transform=True)
        imp = [o for o in bpy.data.objects if o not in before]
        rootold = next((o for o in imp if o.parent is None), imp[0])
        for o in imp:
            if o.type == 'MESH' and o.name.split(".")[0].endswith("_Tinta"):
                o.data.materials.clear(); o.data.materials.append(M["ink_line"]); continue   # casco: con corte de caras de atrás
            if o.type == 'MESH':
                for i, m in enumerate(o.data.materials):
                    if m is not None and m.use_nodes and "Principled BSDF" in m.node_tree.nodes:
                        m.diffuse_color = tuple(m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value)
        OLDS[T["name"]] = rootold
    # medio tubito y tubito vacío (en el juego lo escala PhysicalTool desde abajo)
    halfs = {}
    for tag, f in (("_mitad", 0.5), ("_vacia", 0.0)):
        c = dup(NEW["SM_Pluma_Gruesa"], tag)
        for k in c.children:
            if k.name.startswith("InkIndicator"):
                zs = [v.co.z for v in k.data.vertices]; z0 = min(zs)
                for v in k.data.vertices:
                    v.co.z = z0 + (v.co.z - z0) * max(f, 0.001)
                if f == 0.0:
                    k.hide_render = True
        halfs[tag] = c

    for o in list(bpy.data.objects):
        if o.type == 'MESH':
            for i, m in enumerate(o.data.materials):
                if m is not None:
                    o.data.materials[i] = toon_for(m)
    scene.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE_NEXT'
    scene.render.resolution_x, scene.render.resolution_y = 1600, 1000
    scene.view_settings.view_transform = 'Standard'
    world = bpy.data.worlds.new("W"); scene.world = world; world.use_nodes = True
    bg = world.node_tree.nodes["Background"]; bg.inputs[0].default_value = hexc("A496B4"); bg.inputs[1].default_value = 0.7
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", 'SUN')); scene.collection.objects.link(sun)
    sun.data.energy = 3.8; sun.data.color = hexc("FFCC85")[:3]; sun.data.angle = math.radians(3)
    sun.rotation_euler = (math.radians(42), math.radians(8), math.radians(30))
    bpy.ops.mesh.primitive_plane_add(size=40, location=(0, 0, 0))
    table = last(); table.name = "Mesa"; table.data.materials.append(toon_for(mat("Render_Mesa", (0.56, 0.38, 0.22))))
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); scene.collection.objects.link(cam); scene.camera = cam
    ALL = [o for o in bpy.data.objects if o.type in ('MESH', 'FONT') and o.name != "Mesa"]

    def show(objs):
        keep = set()
        for o in objs:
            keep.add(o); keep.update(o.children_recursive)
        for o in ALL:
            if o.name.startswith("InkIndicator") and o.parent in halfs.values() and o.parent.name.endswith("_vacia"):
                o.hide_render = True; continue
            o.hide_render = o not in keep

    def render(name):
        scene.render.filepath = os.path.join(OUT_PNG, name + ".png")
        bpy.ops.render.render(write_still=True)
        print("RENDER", name)

    def lay(o, loc, rot):
        o.location = loc; o.rotation_euler = rot

    def fit(objs, azim, elev, lens=50, margin=1.08):
        bpy.context.view_layer.update()
        pts = []
        for o in objs:
            for x in [o] + list(o.children_recursive):
                if x.type in ('MESH', 'FONT') and not x.hide_render:
                    pts += [x.matrix_world @ Vector(c) for c in x.bound_box]
        lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
        hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
        c = (lo + hi) / 2
        e, a = math.radians(elev), math.radians(azim)
        back = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))
        right = (-back).cross(Vector((0, 0, 1))).normalized()
        up = right.cross(-back).normalized()
        cam.data.lens = lens
        th = math.tan(math.atan(18 / lens)); tv = th / (scene.render.resolution_x / scene.render.resolution_y)
        d = 0.0
        for p_ in pts:
            v = p_ - c
            d = max(d, abs(v.dot(right)) / th + v.dot(back), abs(v.dot(up)) / tv + v.dot(back))
        cam.location = c + back * d * margin
        cam.rotation_euler = (-back).to_track_quat('-Z', 'Y').to_euler()

    # 1) antes / después, acostadas sobre la mesa (punta a la izquierda), de fina a cartel
    objs = []
    for i, T in enumerate(TIERS):
        x = i * 0.065
        # acostadas a lo largo de X (punta a la izquierda), una debajo de otra; antes a la izquierda, después a la derecha
        y = -i * 0.05
        lay(NEW[T["name"]], (0.36, y, 0.012), (0, math.radians(90), 0)); objs.append(NEW[T["name"]])
        if T["name"] in OLDS:
            lay(OLDS[T["name"]], (0.0, y, 0.012), (0, math.radians(90), 0)); objs.append(OLDS[T["name"]])
    labs = [label("antes", (0.0, 0.05, 0.001), 0.02, (0, 0, 0)), label("después", (0.36, 0.05, 0.001), 0.02, (0, 0, 0))]
    ALL += labs
    show(objs + labs); fit(objs + labs, 0, 75, 50); render("plumas_antes_despues")
    # 2) las cinco paradas, de costado y en perspectiva
    objs = []
    for i, T in enumerate(TIERS):
        lay(NEW[T["name"]], (i * 0.05, 0.0, -T["tip"] + 0.001), (0, 0, math.radians(20))); objs.append(NEW[T["name"]])
    show(objs); fit(objs, -20, 12, 60); render("plumas_frente")
    fit(objs, 160, 18, 60); render("plumas_dorso")
    # 3) plumines de cerca (dorso: ranura, agujero y grabado)
    show(objs); bpy.context.view_layer.update()
    cam.data.lens = 40
    cam.location = (0.10, -0.20, 0.05); cam.rotation_euler = (Vector((0.10, 0.0, 0.02)) - Vector(cam.location)).to_track_quat('-Z', 'Y').to_euler()
    render("plumas_plumines")
    # 3b) remates de cerca (plumas19 v2): virola con pluma de ave y gota de latón
    cam.data.lens = 30
    cam.location = (0.10, -0.36, 0.42); cam.rotation_euler = (Vector((0.10, 0.0, 0.32)) - Vector(cam.location)).to_track_quat('-Z', 'Y').to_euler()
    render("plumas_remates")
    # 4) tubito lleno, a la mitad y vacío
    trio = [NEW["SM_Pluma_Gruesa"], halfs["_mitad"], halfs["_vacia"]]
    for i, o in enumerate(trio):
        lay(o, (0.6 + i * 0.04, 0.0, 0.141), (0, 0, math.radians(15)))
    show(trio); fit(trio, -10, 8, 85); render("plumas_tinta_llena_mitad_vacia")
print("INFO", INFO)
print("LISTO")
