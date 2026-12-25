# Props que seguían siendo cajas por código (modelos31, Docs/AUDITORIA_MODELOS.md): libro, maceta, vela, pesa, atril de libro,
# portaplumas, carteles, flechas, sellos, peñascos y la cueva por fuera.
# Uso (sin abrir la interfaz, no renderiza):
#   blender.exe -b -P Tools/Blender/WHA/props31.py -- <raiz_del_repo> [--solo=SM_Pesa,SM_Vela]
# Salida: Assets/_Project/Art/Models/WHA/Muebles/SM_*.fbx y Docs/Referencias/WHA/render/muebles/medidas_props31.txt
# Usa las piezas, la paleta y el exportador de muebles.py (mismas convenciones: coordenadas de Unity, color de vértice «Col», un objeto
# P_ por pieza, el juego las funde en una malla con un solo material). Sin cascos _Tinta: el contorno lo da el pase InkOutline.
# Las láminas antes/después las hace props31_laminas.py.
#
# Modelos «kit»: SM_Atril_Libro, SM_Flecha y los SM_Penasco_* no se usan enteros; el código pone cada pieza con su matriz (medidas variables).
import importlib.util, math, os, random, sys
from mathutils import Vector
import bpy, bmesh

_argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ROOT = _argv[0] if _argv and not _argv[0].startswith("--") else os.getcwd()
SOLO = [n for a in _argv if a.startswith("--solo=") for n in a.split("=", 1)[1].split(",") if n]

# muebles.py lee sus argumentos al cargarse: sin familias ni render solo deja las herramientas.
_old = sys.argv
sys.argv = ["blender", "--", ROOT, "--familia=", "--sin-render"]
_spec = importlib.util.spec_from_file_location("muebles", os.path.join(os.path.dirname(os.path.abspath(__file__)), "muebles.py"))
mb = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(mb)
sys.argv = _old
UV3, U, Model, pal, srgb = mb.UV3, mb.U, mb.Model, mb.pal, mb.srgb
X, Y, Z = UV3(1, 0, 0), UV3(0, 1, 0), UV3(0, 0, 1)

# ---------------------------------------------------------------- paleta que faltaba (nombres con Wood/Stone/Iron...: WhaProps.DetailFor)
pal("tapa", "WHA_BookCover", "FFFFFF", mb.D_CLOTH)                 # blanco: el código lo tiñe con el color del libro
pal("lomo", "WHA_BookCoverSpine", "B8B8B8", mb.D_CLOTH)
pal("hojas", "WHA_BookPaper", "F2E6C7", mb.D_PAPER)
pal("barro", "WHA_StoneBarro", "B5613E", mb.D_STONE)
pal("barro_claro", "WHA_StoneBarroClaro", "CB7A52", mb.D_STONE)
pal("tierra", "WHA_StoneTierra", "4A3423", mb.D_STONE)
pal("hoja", "WHA_Hoja", "4C8C40", mb.D_NONE)
pal("hoja_clara", "WHA_HojaClara", "6BA94F", mb.D_NONE)
pal("flor", "WHA_ClothFlor", "E2A13C", mb.D_CLOTH)
pal("cera", "WHA_PaperCera", "F4ECD2", mb.D_PAPER)
pal("cera_sombra", "WHA_PaperCeraSombra", "E3D5AF", mb.D_PAPER)
pal("mecha", "WHA_IronMecha", "2A2420", mb.D_METAL)
pal("brass_dark", "WHA_BrassDark", "A87A2A", mb.D_METAL)
pal("piedra", "WHA_StonePesa", "7E7B80", mb.D_STONE)
pal("piedra_clara", "WHA_StonePesaClara", "9C9A9F", mb.D_STONE)
pal("cartel", "WHA_WoodCartel", "B89161", mb.D_WOOD)               # CanvasDesigns.SignBoard
pal("cartel_veta", "WHA_WoodCartelVeta", "9A764C", mb.D_WOOD)
pal("poste", "WHA_WoodPoste", "4D301F", mb.D_WOOD)                 # CanvasDesigns.SignPost
pal("poste_claro", "WHA_WoodPosteClaro", "6B4730", mb.D_WOOD)
pal("flecha", "WHA_WoodFlecha", "FFFFFF", mb.D_WOOD)               # blanco: el código lo tiñe con el color del destino
pal("flecha_canto", "WHA_WoodFlechaCanto", "C4C4C4", mb.D_WOOD)
pal("goma", "WHA_ClothGoma", "523073", mb.D_CLOTH)
pal("goma_osc", "WHA_ClothGomaOscura", "381F4D", mb.D_CLOTH)
# roca: los mismos Rock y Moss de MapStructures; el pie más oscuro y el estrato más claro como en su Boulder
def _tono(h, k):
    return "".join("%02X" % min(255, int(int(h[i:i + 2], 16) * k)) for i in (0, 2, 4))
ROCK, MOSS = "948C85", "5C8C45"
for _n, _k in (("roca", 1.0), ("roca_pie", 0.84), ("roca_clara", 1.05), ("roca_osc", 0.92)):
    pal(_n, "WHA_Stone_" + _n, _tono(ROCK, _k), mb.D_STONE)
pal("musgo", "WHA_Musgo", MOSS, mb.D_NONE)
pal("musgo_osc", "WHA_MusgoOscuro", _tono(MOSS, 0.86), mb.D_NONE)


# ---------------------------------------------------------------- formas baratas
def bar(p, c, size, key, axes=(X, Y, Z), ch=0.008, along=0):
    """Listón con las cuatro aristas largas chaflanadas (28 triángulos, contra 44 de la caja biselada). along: 0 = x, 1 = y, 2 = z."""
    a = [i for i in range(3) if i != along]
    hu, hv = size[a[0]] / 2, size[a[1]] / 2
    ch = min(ch, hu * 0.6, hv * 0.6)
    prof = [(-hu + ch, -hv), (hu - ch, -hv), (hu, -hv + ch), (hu, hv - ch), (hu - ch, hv), (-hu + ch, hv), (-hu, hv - ch), (-hu, -hv + ch)]
    p.prism(c, axes[a[0]], axes[a[1]], axes[along], prof, size[along], key)


def lathe(p, rings, seg, c=(0, 0, 0), phase=0.0, close_bottom=True, close_top=True, squash=(1, 1)):
    """Torno sobre el eje Y de Unity: rings = [(y, radio, material de la cara que sube hasta el próximo anillo)]."""
    pts, faces = [], {}
    for y, r, _ in rings:
        for i in range(seg):
            a = 2 * math.pi * (i + phase) / seg
            pts.append((c[0] + r * math.cos(a) * squash[0], c[1] + y, c[2] + r * math.sin(a) * squash[1]))
    for k in range(len(rings) - 1):
        for i in range(seg):
            j = (i + 1) % seg
            faces.setdefault(rings[k][2], []).append((k * seg + i, k * seg + j, (k + 1) * seg + j, (k + 1) * seg + i))
    if close_bottom:
        faces.setdefault(rings[0][2], []).append(tuple(range(seg)))
    if close_top:
        faces.setdefault(rings[-1][2], []).append(tuple((len(rings) - 1) * seg + i for i in range(seg)))
    solid(p, pts, faces)


def solid(p, pts, faces, outward=True):
    """Malla cerrada con varios materiales (faces: material -> caras). Las normales se orientan sobre la malla entera, no por material."""
    tmp = bmesh.new()
    vs = [tmp.verts.new(U(q)) for q in pts]
    keys = list(faces)
    for ki, k in enumerate(keys):
        for f in faces[k]:
            idx = list(dict.fromkeys(f))
            if len(idx) >= 3:
                tmp.faces.new([vs[i] for i in idx]).material_index = ki
    bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces)
    merge_multi(p, tmp, keys)


def merge_multi(p, tmp, keys):
    if signed_volume(tmp) < 0:
        bmesh.ops.reverse_faces(tmp, faces=tmp.faces[:])
    remap = [p.mi(k) for k in keys]
    for f in tmp.faces:
        f.material_index = remap[f.material_index]
    me = bpy.data.meshes.new("tmp")
    tmp.to_mesh(me)
    tmp.free()
    p.bm.from_mesh(me)
    bpy.data.meshes.remove(me)


def signed_volume(bm):
    return sum(f.verts[0].co.dot(f.verts[i].co.cross(f.verts[i + 1].co)) for f in bm.faces for i in range(1, len(f.verts) - 1))


# ================================================================ 1. LIBRO, MACETA, VELA Y PESA (MovablesSetup.Prop y MapContraptions.Weight)
def libro():
    m = Model("SM_Libro_Movil", "props31")
    m.label, m.zone = "Libro suelto", "MovablesSetup Kind.Book"
    W, H, L, ct = 0.2, 0.05, 0.28, 0.007
    # tapas: chaflán en el canto de afuera, asoman 5 mm sobre las hojas; lomo de media caña del lado -x
    p = m.piece("P_Tapas", tint=1.0, ink=False)
    for y in (ct / 2, H - ct / 2):
        bar(p, UV3(0.006, y, 0), (W - 0.012, ct, L), "tapa", ch=0.0025, along=2)
    prof = [(-W / 2 + 0.018, 0.0008)] + [(-W / 2 + 0.018 - 0.018 * math.sin(a), H / 2 - (H / 2 - 0.0008) * math.cos(a))
                                          for a in (math.radians(d) for d in (36, 72, 108, 144))] + [(-W / 2 + 0.018, H - 0.0008)]
    p.prism(UV3(0, 0, 0), X, Y, Z, prof, L - 0.002, "lomo")
    p = m.piece("P_Hojas", tint=1.0, ink=False)
    p.box(UV3(0.003, H / 2, 0), (W - 0.018, H - 2 * ct + 0.001, L - 0.014), "hojas", bevel=0)
    p = m.piece("P_Herrajes", tint=1.0, ink=False)
    for sz in (-1, 1):          # esquineros y medallón de latón: 1 mm sobre la tapa
        c = UV3(W / 2, H + 0.0002, sz * L / 2)
        p.prism(c, X, Z * sz, Y, [(0.0008, 0.0008), (-0.036, 0.0008), (0.0008, -0.036)], 0.0024, "brass")
    p.prism(UV3(0.012, H + 0.0002, 0), X, Z, Y, [(0, -0.042), (0.03, 0), (0, 0.042), (-0.03, 0)], 0.0024, "brass")
    m.col("COL_Libro", UV3(0, 0.025, 0), (0.2, 0.05, 0.28))
    m.notes.append("lomo a -x; WHA_BookCover* se tiñe con el color del libro")
    return m


def maceta():
    m = Model("SM_Maceta", "props31")
    m.label, m.zone = "Maceta", "MovablesSetup Kind.Pot"
    p = m.piece("P_Maceta", tint=1.0, ink=False)
    lathe(p, [(0.0, 0.112, "barro"), (0.018, 0.12, "barro"), (0.198, 0.15, "barro_claro"), (0.204, 0.17, "barro_claro"),
              (0.268, 0.168, "barro_claro"), (0.268, 0.142, "barro"), (0.242, 0.138, "tierra")], 8, phase=0.5)
    # planta: las hojas nacen todas del mismo punto (una sola isla: al romperse la maceta no se deshoja en veinte pedazos)
    p = m.piece("P_Planta", tint=1.0, ink=False)
    base = UV3(0, 0.236, 0)
    leaves = [(0, 0.185, 52), (62, 0.2, 40), (118, 0.18, 57), (183, 0.2, 44), (240, 0.185, 55), (300, 0.195, 38), (20, 0.17, 80)]
    for i, (az, ln, el) in enumerate(leaves):
        a, e = math.radians(az), math.radians(el)
        d = UV3(math.cos(a) * math.cos(e), math.sin(e), math.sin(a) * math.cos(e))
        s = UV3(-math.sin(a), 0, math.cos(a))
        n = d.cross(s) * (-1 if d.cross(s).y < 0 else 1)
        mid = base + d * ln * 0.55
        tip = base + d * ln - n * ln * 0.18          # la punta cae
        w = ln * 0.24
        pts = [base, mid + s * w, tip, mid - s * w, mid + n * ln * 0.04, mid - n * ln * 0.05]
        k = "hoja_clara" if i % 2 else "hoja"
        solid(p, pts, {k: [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)], "hoja": [(1, 0, 5), (2, 1, 5), (3, 2, 5), (0, 3, 5)]} if k != "hoja"
              else {k: [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4), (1, 0, 5), (2, 1, 5), (3, 2, 5), (0, 3, 5)]})
    for az, el, ln in ((40, 74, 0.172), (215, 70, 0.16)):   # dos flores ocre, como las de las macetas de la torre
        a, e = math.radians(az), math.radians(el)
        d = UV3(math.cos(a) * math.cos(e), math.sin(e), math.sin(a) * math.cos(e))
        t = base + d * ln
        s, q = UV3(-math.sin(a), 0, math.cos(a)), d.cross(UV3(-math.sin(a), 0, math.cos(a)))
        r = 0.03
        solid(p, [base, t + s * r, t + q * r, t - s * r, t - q * r, t + d * 0.018],
              {"hoja": [(0, 1, 2), (0, 2, 3), (0, 3, 4), (0, 4, 1)], "flor": [(5, 2, 1), (5, 3, 2), (5, 4, 3), (5, 1, 4)]})
    m.col("COL_Maceta", UV3(0, 0.15, 0), (0.34, 0.3, 0.34))
    return m


def vela():
    m = Model("SM_Vela", "props31")
    m.label, m.zone = "Vela con palmatoria", "MovablesSetup Kind.Candle"
    p = m.piece("P_Palmatoria", tint=1.0, ink=False)
    lathe(p, [(0.0, 0.056, "brass_dark"), (0.006, 0.062, "brass"), (0.02, 0.088, "brass"), (0.02, 0.08, "brass"), (0.011, 0.056, "brass_dark"),
              (0.013, 0.043, "brass"), (0.034, 0.041, "brass")], 8, phase=0.5)
    # asa: aro chato a un costado, dentro del radio que ya ocupaba el plato
    ring_o = [(0.064 + 0.026 * math.cos(a), 0.03 + 0.021 * math.sin(a)) for a in (math.radians(d) for d in (-70, -10, 50, 110, 170))]
    ring_i = [(0.064 + 0.015 * math.cos(a), 0.03 + 0.011 * math.sin(a)) for a in (math.radians(d) for d in (170, 110, 50, -10, -70))]
    p.prism(UV3(0, 0, 0), X, Y, Z, ring_o + ring_i, 0.012, "brass")
    p = m.piece("P_Cera", tint=1.0, ink=False)
    seg, r = 8, 0.034
    drip = [0.10, 0.125, 0.075, 0.12, 0.13, 0.09, 0.127, 0.115]     # hasta dónde chorreó la cera en cada arista
    top = [0.152, 0.146, 0.155, 0.15, 0.144, 0.153, 0.147, 0.15]
    pts, f = [], {"cera": [], "cera_sombra": []}
    for i in range(seg):
        a = 2 * math.pi * (i + 0.5) / seg
        for rr, y in ((r, 0.03), (r, drip[i]), (r + 0.0065, drip[i] + 0.008), (r + 0.004, top[i]), (r * 0.55, 0.14)):
            pts.append((rr * math.cos(a), y, rr * math.sin(a)))
    for i in range(seg):
        j = (i + 1) % seg
        a, b = i * 5, j * 5
        f["cera_sombra"] += [(a, b, b + 1, a + 1), tuple(k * 5 + 4 for k in range(seg))] if i == 0 else [(a, b, b + 1, a + 1)]
        f["cera"] += [(a + 1, b + 1, b + 2, a + 2), (a + 2, b + 2, b + 3, a + 3), (a + 3, b + 3, b + 4, a + 4)]
    f["cera_sombra"].append(tuple(k * 5 for k in range(seg)))
    solid(p, pts, f)
    p = m.piece("P_Mecha", tint=1.0, ink=False)
    p.beam(UV3(0, 0.138, 0), UV3(0.003, 0.17, 0), 0.006, "mecha", bevel=0)
    m.col("COL_Vela", UV3(0, 0.085, 0), (0.09, 0.17, 0.09))
    return m


def pesa():
    m = Model("SM_Pesa", "props31")
    m.label, m.zone = "Pesa de piedra", "MapContraptions.Weight (pivot al CENTRO, collider cubo de 0,45)"
    h = 0.225
    # cuerpo: base entera (apoya en placas y balanzas), costados que se cierran y hombros a 45°
    p = m.piece("P_Cuerpo", tint=1.0, ink=False)
    def sq(half, ch, y):          # cuadrado con las esquinas cortadas
        q = half - ch
        return [(-q, y, -half), (q, y, -half), (half, y, -q), (half, y, q), (q, y, half), (-q, y, half), (-half, y, q), (-half, y, -q)]
    rows = [sq(h - 0.012, 0.035, -h), sq(h, 0.04, -h + 0.014), sq(0.196, 0.04, 0.09), sq(0.14, 0.03, 0.142)]
    pts = [q for r_ in rows for q in r_]
    f = {"piedra": [tuple(range(8))], "piedra_clara": [tuple(range(24, 32))]}
    for k in range(3):
        for i in range(8):
            j = (i + 1) % 8
            f["piedra_clara" if k == 2 else "piedra"].append((k * 8 + i, k * 8 + j, k * 8 + 8 + j, k * 8 + 8 + i))
    solid(p, pts, f)
    # zuncho de hierro: el contorno del cuerpo a dos alturas, 6 mm hacia afuera
    p = m.piece("P_Zuncho", tint=1.0, ink=False)
    def half_at(y):
        return h + (0.196 - h) * (y - (-h + 0.014)) / (0.09 - (-h + 0.014))
    y0, y1, o = -0.085, -0.03, 0.006
    rr = [sq(half_at(y0) - 0.004, 0.04, y0), sq(half_at(y0) + o, 0.042, y0), sq(half_at(y1) + o, 0.042, y1), sq(half_at(y1) - 0.004, 0.04, y1)]
    solid(p, [q for r_ in rr for q in r_], {"iron": [(k * 8 + i, k * 8 + (i + 1) % 8, ((k + 1) % 4) * 8 + (i + 1) % 8, ((k + 1) % 4) * 8 + i)
                                                    for k in range(4) for i in range(8)]})
    # asa: arco de hierro sobre un cuello de latón, hasta el borde de arriba del cubo
    p = m.piece("P_Asa", tint=1.0, ink=False)
    lathe(p, [(0.138, 0.085, "brass"), (0.156, 0.072, "brass")], 8, phase=0.5, close_bottom=False)
    arc = [(-0.066, 0.15), (-0.066, 0.19), (-0.04, h), (0.04, h), (0.066, 0.19), (0.066, 0.15)]
    inn = [(0.04, 0.15), (0.04, 0.18), (0.024, h - 0.026), (-0.024, h - 0.026), (-0.04, 0.18), (-0.04, 0.15)]
    p.prism(UV3(0, 0, 0), X, Y, Z, arc + inn, 0.034, "iron")
    # rombo de latón al frente y atrás: el mismo motivo del libro
    p = m.piece("P_Marca", tint=1.0, ink=False)
    y = 0.03
    lean = math.atan2(h - 0.196, 0.09 + h - 0.014)
    for s in (-1, 1):
        up = UV3(0, math.cos(lean), -s * math.sin(lean))
        n = UV3(0, math.sin(lean), s * math.cos(lean))
        p.prism(UV3(0, y, s * half_at(y)) + n * 0.002, X, up, n, [(0, -0.036), (0.036, 0), (0, 0.036), (-0.036, 0)], 0.008, "brass")
    m.col("COL_Pesa", UV3(0, 0, 0), (0.45, 0.45, 0.45))
    return m


# ================================================================ 2. ATRIL DE LIBRO (CanvasDesigns.BookStand)
# Kit: el código acomoda cada pieza porque cambian el alto, el giro de la tabla y su tamaño (libros, grimorio del laboratorio, papel a 45°).
#   P_Base     placa de 0,4 x 0,4 nominal, y de 0 a 0,04 (el código la escala en x y z)
#   P_Zocalo   taco sobre la placa y arranque de la columna, sin escalar
#   P_Fuste    y de 0 a 1: el código lo estira entre el zócalo y el cabezal
#   P_Cabezal  collar y taco que sostienen la tabla: y = 0 es la punta de la columna
#   P_Tabla    centro de la cara en el origen, cara hacia -z, 0,52 x 0,42
#   P_Repisa   repisa y tope de latón para una tabla de 0,52: origen en el centro de la repisa contra la cara
#   P_Liston   lado del marco abierto del papel: 1 m a lo largo de x, 0,08 de alto nominal, mismo grosor que la tabla
STAND_THICK = 0.04

def atril_libro():
    m = Model("SM_Atril_Libro", "props31")
    m.label, m.zone = "Atril de libro (kit)", "CanvasDesigns.BookStand"
    p = m.piece("P_Base", tint=1.0, ink=False)
    q = 0.05
    def plate(half, y):
        k = half - q
        return [(-k, y, -half), (k, y, -half), (half, y, -k), (half, y, k), (k, y, half), (-k, y, half), (-half, y, k), (-half, y, -k)]
    rows = [plate(0.2, 0.0), plate(0.2, 0.026), plate(0.186, 0.04)]
    f = [tuple(range(8)), tuple(range(16, 24))] + [(k * 8 + i, k * 8 + (i + 1) % 8, k * 8 + 8 + (i + 1) % 8, k * 8 + 8 + i) for k in range(2) for i in range(8)]
    solid(p, [v for r in rows for v in r], {"wood_dark": f})
    p = m.piece("P_Zocalo", tint=1.0, ink=False)
    lathe(p, [(0.036, 0.06, "wood_dark"), (0.055, 0.057, "wood_dark"), (0.105, 0.045, "brass"), (0.125, 0.045, "wood")], 6, phase=0.5, close_bottom=False, close_top=False)
    p = m.piece("P_Fuste", tint=1.0, ink=False)
    lathe(p, [(0.0, 0.034, "wood"), (0.3, 0.043, "wood"), (1.0, 0.03, "wood")], 6, phase=0.5, close_bottom=False, close_top=False)
    p = m.piece("P_Cabezal", tint=1.0, ink=False)
    lathe(p, [(-0.12, 0.03, "brass"), (-0.112, 0.042, "brass"), (-0.096, 0.042, "wood_dark"), (0.0, 0.055, "wood_dark")],
          6, phase=0.5, close_bottom=False)
    p = m.piece("P_Tabla", tint=1.0, ink=False)
    hw, hh, zc = 0.26, 0.21, 0.002 + STAND_THICK / 2
    # copete: el borde de arriba sube 3 cm en arco (silueta de atril y no de tabla); los lados y el borde de abajo, en las medidas de siempre
    prof = [(-hw, -hh), (hw, -hh), (hw, hh - 0.01), (0.12, hh + 0.022), (-0.12, hh + 0.022), (-hw, hh - 0.01)]
    p.prism(UV3(0, 0, zc), X, Y, Z, prof, STAND_THICK, "wood", bevel=0.007)
    p.prism(UV3(0, hh - 0.012, 0.0005), X, Y, Z, [(0, -0.018), (0.026, 0), (0, 0.018), (-0.026, 0)], 0.004, "brass")
    p = m.piece("P_Repisa", tint=1.0, ink=False)
    bar(p, UV3(0, 0, -0.03), (0.52, 0.022, 0.07), "wood_dark", ch=0.005)
    bar(p, UV3(0, 0.017, -0.06), (0.52, 0.035, 0.012), "brass", ch=0.004)
    p = m.piece("P_Liston", tint=1.0, ink=False)
    bar(p, UV3(0, 0, zc), (1.0, 0.08, STAND_THICK), "wood", ch=0.008)
    m.notes.append("kit: el código coloca cada pieza (CanvasDesigns.BookStand); no usar entero")
    return m


# ================================================================ 3. PORTAPLUMAS (PenRests)
PEN_POST = 0.9

def portaplumas():
    m = Model("SM_Portaplumas", "props31")
    m.label, m.zone = "Portaplumas de pie", "PenRests (la bandeja sola va en las mesas)"
    # bandeja: hueco de 0,25 x 0,07 y bordes de 0,025, igual que los colliders; las puntas en ochava
    p = m.piece("P_Bandeja", tint=1.0, ink=False)
    def rr(hx, hz, ch, y):
        return [(-hx + ch, y, -hz), (hx - ch, y, -hz), (hx, y, -hz + ch), (hx, y, hz - ch), (hx - ch, y, hz), (-hx + ch, y, hz), (-hx, y, hz - ch), (-hx, y, -hz + ch)]
    b0 = PEN_POST
    rows = [rr(0.128, 0.038, 0.012, b0), rr(0.14, 0.05, 0.014, b0 + 0.012), rr(0.14, 0.05, 0.014, b0 + 0.04), rr(0.125, 0.035, 0.004, b0 + 0.04), rr(0.125, 0.035, 0.004, b0 + 0.015)]
    def band(k):
        return [(k * 8 + i, k * 8 + (i + 1) % 8, k * 8 + 8 + (i + 1) % 8, k * 8 + 8 + i) for i in range(8)]
    solid(p, [v for r in rows for v in r], {"wood_dark": [tuple(range(8))] + band(0) + [tuple(range(32, 40))], "wood": band(1) + band(2) + band(3)})
    p = m.piece("P_Pie", tint=1.0, ink=False)
    lathe(p, [(0.0, 0.14, "wood_dark"), (0.022, 0.136, "wood_dark"), (0.045, 0.06, "wood_dark"), (0.075, 0.034, "wood"), (0.4, 0.026, "wood"),
              (0.82, 0.022, "brass"), (0.845, 0.03, "wood_dark"), (PEN_POST + 0.004, 0.046, "wood_dark")], 6, phase=0.0, close_top=False)
    m.notes.append("bandeja con el fondo a 0,9 m; en las mesas el código usa solo P_Bandeja, bajada 0,9")
    return m


# ================================================================ 4. CARTELES Y FLECHAS (CanvasDesigns.Sign, MapRestocker.Note y MapSignposts)
def tablero(p, w, h, zf, thick, c, grooves=2, key="cartel"):
    """Tablero de tablas: cara plana en z = zf (ahí va el texto) con ranuras finas en V entre tablas. c = centro (x, y)."""
    prof = [(zf + thick, -h / 2), (zf + thick, h / 2), (zf, h / 2)]          # (z, y): atrás abajo, atrás arriba, adelante arriba
    for i in range(grooves):
        y = h / 2 - h * (i + 1) / (grooves + 1)
        prof += [(zf, y + 0.004), (zf + 0.006, y), (zf, y - 0.004)]
    prof.append((zf, -h / 2))
    p.prism(UV3(c[0], c[1], 0), Z, Y, X, prof, w, key)


def marco(p, w, h, c, zf, zb, t=0.035, out=0.007, key="poste"):
    """Marco ingletado alrededor del tablero (el de los carteles de la torre): centrado en el borde, sobresale de la cara y chaflana afuera."""
    sec = [(-t / 2, zf - out), (t / 2 - 0.008, zf - out), (t / 2, zf - out + 0.008), (t / 2, zb), (-t / 2, zb)]    # (hacia afuera, z)
    pts = []
    for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
        for o, z in sec:
            pts.append((c[0] + sx * (w / 2 + o), c[1] + sy * (h / 2 + o), z))
    n = len(sec)
    solid(p, pts, {key: [(k * n + i, k * n + (i + 1) % n, ((k + 1) % 4) * n + (i + 1) % n, ((k + 1) % 4) * n + i) for k in range(4) for i in range(n)]})


def clavo(p, x, y, z, r=0.011):
    p.poly([(x - r, y, z), (x, y - r, z), (x + r, y, z), (x, y + r, z), (x, y, z - 0.005)], [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4), (3, 2, 1, 0)], "brass")


def cartel():
    m = Model("SM_Cartel", "props31")
    m.label, m.zone = "Cartel con poste", "CanvasDesigns.Sign (42 en el mapa)"
    p = m.piece("P_Tablero", tint=1.0, ink=False)
    tablero(p, 1.0, 0.55, -0.025, 0.045, (0, 1.45))
    marco(p, 1.0, 0.55, (0, 1.45), -0.025, 0.026)
    for sx in (-1, 1):
        for sy in (-1, 1):
            clavo(p, sx * 0.5, 1.45 + sy * 0.275, -0.032)
    p = m.piece("P_Poste", tint=1.0, ink=False)     # detrás del tablero, con punta en pirámide que asoma arriba y pie más ancho
    c = UV3(0, 0, 0.07)
    def sq(hx, hz, y):
        return [(-hx, y, c.z - hz), (hx, y, c.z - hz), (hx, y, c.z + hz), (-hx, y, c.z + hz)]
    rows = [sq(0.068, 0.06, -0.12), sq(0.066, 0.058, 0.1), sq(0.05, 0.045, 0.15), sq(0.046, 0.043, 1.76), sq(0.064, 0.055, 1.775), sq(0.064, 0.055, 1.795)]
    pts = [q for r in rows for q in r] + [(0, 1.85, c.z)]
    f = {"poste": [(3, 2, 1, 0)], "poste_claro": []}
    for k in range(5):
        for i in range(4):
            f["poste"].append((k * 4 + i, k * 4 + (i + 1) % 4, k * 4 + 4 + (i + 1) % 4, k * 4 + 4 + i))
    f["poste_claro"] += [(20 + i, 20 + (i + 1) % 4, 24) for i in range(4)]
    solid(p, pts, f)
    m.col("COL_Cartel", UV3(0, 0.85, 0.04), (1.0, 1.7, 0.18))
    m.notes.append("cara del texto en z = -0,025 (mira a -z), centro a 1,45 m: el ícono y el texto de CanvasDesigns.Sign no se mueven")
    return m


def cartel_tienda():
    m = Model("SM_Cartel_Tienda", "props31")
    m.label, m.zone = "Cartel del fondo del puesto", "MapRestocker.Note (pivot al centro)"
    p = m.piece("P_Tablero", tint=1.0, ink=False)
    tablero(p, 1.6, 0.5, -0.015, 0.03, (0, 0))
    marco(p, 1.6, 0.5, (0, 0), -0.015, 0.0145)
    m.notes.append("cara del texto en z = -0,015, como la caja de antes")
    return m


def flecha():
    """Kit de MapSignposts: P_Flecha (a lo largo de +z, el poste en el origen) y P_PosteFlechas (pie en el origen)."""
    m = Model("SM_Flecha", "props31")
    m.label, m.zone = "Poste de flechas (kit)", "MapSignposts"
    p = m.piece("P_Flecha", tint=1.0, ink=False)
    # contorno en (z, y): cola en V, cuerpo y punta más ancha que la tabla, como la de antes
    hy, z0, z1, tip = 0.105, -0.12, 0.9, 1.1
    out = [(z0, -hy), (z1, -hy), (z1, -hy - 0.04), (tip, 0), (z1, hy + 0.04), (z1, hy), (z0, hy), (z0 + 0.05, 0)]
    def inset(poly, d):
        res, n = [], len(poly)
        for i in range(n):
            a, b, c = Vector(poly[i - 1]), Vector(poly[i]), Vector(poly[(i + 1) % n])
            n1, n2 = (b - a).normalized(), (c - b).normalized()
            n1, n2 = Vector((-n1.y, n1.x)), Vector((-n2.y, n2.x))
            k = (n1 + n2)
            res.append(b + k * (d / max(0.35, 1 + n1.dot(n2))))
        return res
    inn = inset(out, 0.009)
    n, hx = len(out), 0.0225
    pts = [(-hx, y, z) for z, y in inn] + [(-hx + 0.008, y, z) for z, y in out] + [(hx - 0.008, y, z) for z, y in out] + [(hx, y, z) for z, y in inn]
    f = {"flecha": [tuple(range(n)), tuple(range(3 * n, 4 * n))], "flecha_canto": []}
    for k in range(3):
        f["flecha_canto"] += [(k * n + i, k * n + (i + 1) % n, k * n + n + (i + 1) % n, k * n + n + i) for i in range(n)]
    solid(p, pts, f)
    p = m.piece("P_PosteFlechas", tint=1.0, ink=False)
    lathe(p, [(-0.1, 0.12, "poste"), (0.06, 0.115, "poste"), (0.13, 0.082, "poste"), (2.42, 0.07, "brass"), (2.45, 0.088, "brass"),
              (2.48, 0.088, "poste_claro"), (2.5, 0.105, "poste_claro"), (2.66, 0.0, "poste_claro")][:-1] + [(2.66, 0.004, "poste_claro")], 8, phase=0.5)
    m.notes.append("kit: el código repite P_Flecha por destino, teñida con su color; la cara queda a x = ±0,0225 (ArrowThickness / 2)")
    return m


# ================================================================ 5. SELLOS (MapDetails.Stamps)
def sello():
    """P_SelloBase: radio 1 en x y z (el código la escala por el radio del sello, de 0,04 a 0,7 m) y alto real. P_SelloMango: tamaño fijo."""
    m = Model("SM_Sello", "props31")
    m.label, m.zone = "Sello (base de radio 1 + mango)", "MapDetails.Stamps (S a XXL)"
    p = m.piece("P_SelloBase", tint=1.0, ink=False)
    lathe(p, [(-0.0075, 0.9, "goma_osc"), (-0.006, 0.93, "goma"), (0.001, 0.93, "wood_dark"), (0.004, 1.0, "wood"), (0.012, 1.0, "brass"),
              (0.019, 1.008, "wood"), (0.028, 0.99, "wood_light"), (0.035, 0.9, "wood_light")], 16, phase=0.5)
    p = m.piece("P_SelloMango", tint=1.0, ink=False)
    lathe(p, [(0.034, 0.031, "wood"), (0.046, 0.022, "wood"), (0.08, 0.0155, "wood"), (0.112, 0.021, "brass"), (0.122, 0.021, "brass_dark"),
              (0.13, 0.015, "brass"), (0.143, 0.028, "brass"), (0.158, 0.026, "brass"), (0.17, 0.012, "brass")], 8, phase=0.5, close_bottom=False)
    m.notes.append("mismas alturas que SM_StampBase y SM_StampHandle: la etiqueta y el collider no cambian")
    return m


# ================================================================ 6. PEÑASCOS (MapStructures.Crag) Y CUEVA POR FUERA (MapStructures.Cave)
def bloque_bm(size, rnd, cima=0.16, talud=0.1, esquina=0.8, tajos=2, bisel=0.1):
    """
    Bloque de piedra partida: una caja a la que se le cortan esquinas y cantos con planos, con todas las aristas biseladas. Las caras quedan
    planas y grandes y el bisel lleva la luz: con las normales pesadas por área de MeshSmoothing se ve tallado, sin manchas en estrella.
    Convexo y dentro de la caja de tamaño size (centrada, coordenadas de Unity): los colliders de siempre sirven. cima: caída de la tapa.
    """
    half = [s / 2 for s in size]
    tmp = bmesh.new()
    bmesh.ops.create_cube(tmp, size=2.0)
    def cut(n, d):
        n = Vector(n)
        r = bmesh.ops.bisect_plane(tmp, geom=tmp.verts[:] + tmp.edges[:] + tmp.faces[:], dist=1e-5, plane_co=n * (d / n.length_squared), plane_no=n, clear_outer=True)
        edges = [e for e in r["geom_cut"] if isinstance(e, bmesh.types.BMEdge)]
        if edges:
            bmesh.ops.contextual_create(tmp, geom=edges)
    # cantos verticales: cada uno con otro ángulo y otra profundidad; uno queda casi entero
    entero = rnd.randrange(4)
    for k, (cx, cz) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1)) if esquina < 1 else ()):
        t = rnd.uniform(0.6, 1.6)
        cut((cx * t, rnd.uniform(0.0, 0.2), cz / t), (t + 1 / t) * (0.95 if k == entero else rnd.uniform(esquina - 0.06, esquina + 0.05)))
    for nx, nz in ((1, 0), (-1, 0), (0, 1), (0, -1)):         # costados en talud
        cut((nx, rnd.uniform(0.3, 1.0) * talud, nz), 1.0)
    # tapa: un plano caído (se sube y se camina casi parejo) y uno o dos tajos en el borde
    a = rnd.uniform(0, 2 * math.pi)
    cut((math.cos(a) * cima, 1.0, math.sin(a) * cima), 1.0)
    for k in range(tajos):
        b = a + math.pi * (0.75 + 0.6 * k) + rnd.uniform(-0.3, 0.3)
        cut((math.cos(b) * 0.8, 1.0, math.sin(b) * 0.8), rnd.uniform(1.42, 1.52))
    bmesh.ops.remove_doubles(tmp, verts=tmp.verts, dist=0.12)
    bmesh.ops.convex_hull(tmp, input=tmp.verts)
    bmesh.ops.dissolve_limit(tmp, angle_limit=math.radians(4), verts=tmp.verts, edges=tmp.edges)
    lo, hi = min(v.co.y for v in tmp.verts), max(v.co.y for v in tmp.verts)
    for v in tmp.verts:
        v.co = Vector((v.co.x * half[0], ((v.co.y - lo) / (hi - lo) * 2 - 1) * half[1], v.co.z * half[2]))
    # bisel: todas las aristas menos las del apoyo. Donde dos biseles se cruzan la malla se pliega: el casco convexo de los puntos la deja
    # limpia (el bloque es convexo) y las caras del bisel se reconocen porque no son paralelas a ninguna de las caras talladas.
    tmp.normal_update()
    caras = [f.normal.copy() for f in tmp.faces]
    ed = [e for e in tmp.edges if max(v.co.y for v in e.verts) > -half[1] + 1e-3 and len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(28)]
    bmesh.ops.bevel(tmp, geom=ed, offset=bisel * min(half), offset_type='OFFSET', segments=1, profile=0.5, affect='EDGES', clamp_overlap=True)
    puntos = [[max(-h, min(h, q)) for q, h in zip(v.co, half)] for v in tmp.verts]
    tmp.free()
    tmp = bmesh.new()
    for q in puntos:
        tmp.verts.new(q)
    bmesh.ops.remove_doubles(tmp, verts=tmp.verts, dist=0.05 * min(half))
    bmesh.ops.convex_hull(tmp, input=tmp.verts)
    sueltos = [v for v in tmp.verts if not v.link_faces]
    bmesh.ops.delete(tmp, geom=sueltos, context='VERTS')
    bmesh.ops.dissolve_limit(tmp, angle_limit=math.radians(5), verts=tmp.verts, edges=tmp.edges)
    if signed_volume(tmp) < 0:
        bmesh.ops.reverse_faces(tmp, faces=tmp.faces[:])
    tmp.normal_update()
    for f in tmp.faces:
        f.tag = max(f.normal.dot(n) for n in caras) < 0.985
    return tmp


def bloque(p, c, size, yaw, rnd, tono="roca", bottom=False, musgo=True, **kw):
    """Agrega un bloque a la pieza p: centro y tamaño en Unity, giro en grados. El musgo va en lo que mira para arriba; el bisel, más claro."""
    tmp = bloque_bm(size, rnd, **kw)
    a = math.radians(yaw)
    ca, sa = math.cos(a), math.sin(a)
    keys = ["roca", "roca_pie", "roca_clara", "roca_osc", "musgo", "musgo_osc"]
    drop = []
    for f in tmp.faces:
        n = f.normal
        if n.y > 0.75 and musgo:
            k = "musgo"
        elif n.y > 0.45 and musgo and f.tag:
            k = "musgo_osc"
        elif f.tag:
            k = "roca_clara" if tono != "roca_pie" else "roca"
        else:
            k = tono if rnd.random() < 0.7 or tono == "roca_pie" else "roca_osc"
        f.material_index = keys.index(k)
        if not bottom and n.y < -0.95:
            drop.append(f)
    if drop:
        bmesh.ops.delete(tmp, geom=drop, context='FACES')
    bmesh.ops.triangulate(tmp, faces=tmp.faces)
    for v in tmp.verts:
        x, y, z = v.co
        v.co = U(UV3(x * ca + z * sa + c[0], y + c[1], -x * sa + z * ca + c[2]))
    bmesh.ops.reverse_faces(tmp, faces=tmp.faces[:])        # U() espeja (Unity es de mano izquierda): sin esto quedan hacia adentro
    remap = [p.mi(k) for k in keys]
    for f in tmp.faces:
        f.material_index = remap[f.material_index]
    me = bpy.data.meshes.new("tmp")
    tmp.to_mesh(me); tmp.free()
    p.bm.from_mesh(me)
    bpy.data.meshes.remove(me)


def solo_lo_visible(p, abajo=-0.25):
    """Saca los triángulos que no se ven desde ningún lado de afuera (los tapan otros bloques): rayos desde siete puntos de cada uno."""
    from mathutils.bvhtree import BVHTree
    bm = p.bm
    bmesh.ops.triangulate(bm, faces=bm.faces)
    bm.normal_update()
    bvh = BVHTree.FromBMesh(bm)
    dirs = []
    for i in range(160):                # espiral de Fibonacci; z es arriba en Blender
        z = abajo + (1 - abajo) * (i + 0.5) / 160
        a, r_ = i * 2.399963, math.sqrt(max(0, 1 - z * z))
        dirs.append(Vector((r_ * math.cos(a), r_ * math.sin(a), z)))
    ocultos = []
    for f in bm.faces:
        q = [v.co for v in f.verts]
        c = (q[0] + q[1] + q[2]) / 3
        pts = [c] + [c.lerp(v, 0.92) for v in q] + [c.lerp((q[i] + q[(i + 1) % 3]) / 2, 0.92) for i in range(3)]
        if not any(d.dot(f.normal) > 0.02 and bvh.ray_cast(o + f.normal * 2e-3, d)[0] is None for d in dirs for o in pts):
            ocultos.append(f)
    # un triángulo finito puede fallar los siete rayos: si dos de sus vecinos se ven, se queda (si no, deja una rendija)
    oc = set(ocultos)
    ocultos = [f for f in ocultos if sum(1 for e in f.edges for g in e.link_faces if g is not f and g not in oc) < 2]
    bmesh.ops.delete(bm, geom=ocultos, context='FACES')
    return len(ocultos)


def penasco(letra):
    """
    Peña de caja unidad (1 x 1 x 1, centrada): el código la estira a la medida de cada roca. A: la grande, dos estratos corridos con un
    escalón. B: la mediana, con zócalo. C: la chica, un bloque. D: piedra de muro.
    """
    m = Model(f"SM_Penasco_{letra}", "props31")
    m.label, m.zone = f"Peñasco {letra} (caja unidad)", "MapStructures.Crag"
    p = m.piece("P_Roca", tint=1.0, ink=False)
    if letra == "A":
        rnd = random.Random(14)
        bloque(p, (0, -0.19, 0), (1, 0.62, 1), 0, rnd, "roca_pie", cima=0.1, tajos=1, esquina=0.8, bisel=0.12)
        bloque(p, (0.02, 0.17, 0.02), (0.92, 0.66, 0.9), 7, rnd, cima=0.14, tajos=2, esquina=0.78, bisel=0.12)
    elif letra == "B":
        rnd = random.Random(5)
        bloque(p, (0, -0.28, 0), (1, 0.44, 1), 0, rnd, "roca_pie", cima=0.12, tajos=0, esquina=0.8, bisel=0.12)
        bloque(p, (-0.02, 0.03, 0.0), (0.88, 0.94, 0.88), -8, rnd, cima=0.18, tajos=2, esquina=0.78, bisel=0.14)
    elif letra == "C":
        bloque(p, (0, 0, 0), (1, 1, 1), 0, random.Random(9), cima=0.2, tajos=2, esquina=0.78, bisel=0.16)
    else:
        bloque(p, (0, 0, 0), (1, 1, 1), 0, random.Random(3), cima=0.08, talud=0.12, tajos=0, esquina=1, bisel=0.16)
    if letra in "AB":
        solo_lo_visible(p)
    return m


CUEVA_PIE = 3.0       # m bajo el piso de la cueva hasta donde bajan las rocas (el terreno las tapa; hoy hacen falta ~1,3)

def cueva():
    """
    La cueva por fuera: y = 0 es el piso interior (f en MapStructures.Cave), +z la boca. Cada peña cabe en la caja del bloque que
    reemplaza (mismo centro, tamaño y giro que los Chunk), así tapa los mismos colliders y no invade el pasillo ni la cámara.
    """
    m = Model("SM_Cueva_Monte", "props31")
    m.label, m.zone = "Monte de la cueva", "MapStructures.Cave"
    lo = -CUEVA_PIE
    def pila(p, x, z, sx, sz, tops, yaw, seed, **kw):
        """Estratos apilados desde el pie: tops = alturas de cada uno; los de arriba, algo más angostos y girados."""
        rnd = random.Random(seed)
        base = lo
        for i, top in enumerate(tops):
            k = 1.0 - 0.07 * i
            bloque(p, (x, (base + top) / 2, z), (sx * k, top - base, sz * k), yaw + (0, 5, -4)[i % 3], rnd, "roca_pie" if i == 0 and len(tops) > 1 else "roca",
                   **dict(dict(cima=0.12, tajos=2 if i == len(tops) - 1 else 1, bisel=0.1, talud=0.07), **kw))
            base = top - 0.9
    p = m.piece("P_Monte", tint=1.0, ink=False)
    for s in (-1, 1):
        pila(p, s * 2.02, 3.75, 1.62, 1.5, (3.5,), s * 6, 401 if s > 0 else 405, tajos=0, bisel=0.16, esquina=0.86)
        # pedregullo del pie: tapa el costado de la losa del piso, que asomaba negro entre las peñas
        bloque(p, (s * 3.35, (lo + 0.42) / 2, 3.72), (1.7, 0.42 - lo, 1.25), s * -12, random.Random(410 + s), "roca_pie", cima=0.15, tajos=1, bisel=0.14)
    bloque(p, (0, 3.45, 3.72), (5.5, 1.5, 1.75), 0, random.Random(415), cima=0.12, tajos=2, talud=0.1, bisel=0.16, bottom=True, esquina=0.84)
    bloque(p, (0, 4.95, -2.6), (10.5, 2.4, 9.6), 4, random.Random(431), cima=0.18, tajos=2, talud=0.35, bisel=0.16, bottom=True)
    bloque(p, (-1.3, 6.05, -3.9), (6.4, 1.7, 5.6), 20, random.Random(436), cima=0.2, tajos=2, talud=0.35, bisel=0.18)
    bloque(p, (0, 4.1, 1.8), (7.4, 1.9, 3.8), 2, random.Random(443), cima=0.16, tajos=2, talud=0.2, bisel=0.16, bottom=True)
    for s in (-1, 1):
        pila(p, s * 5.7, -2.4, 3.6, 10, (1.9 if s > 0 else 2.4, 4.8), s * 3, 451 if s > 0 else 457)
        pila(p, s * 4.3, 2.2, 2.8, 3.2, (3.1,), s * 10, 461 if s > 0 else 467, cima=0.2)
    pila(p, 0, -8.4, 12.5, 3.6, (2.2, 5.0), -3, 471)
    solo_lo_visible(p)
    m.notes.append(f"y = 0 es el piso de la cueva; las rocas bajan {CUEVA_PIE} m para quedar enterradas")
    return m


MODELOS = {
    "SM_Libro_Movil": libro, "SM_Maceta": maceta, "SM_Vela": vela, "SM_Pesa": pesa,
    "SM_Atril_Libro": atril_libro, "SM_Portaplumas": portaplumas, "SM_Cartel": cartel, "SM_Cartel_Tienda": cartel_tienda,
    "SM_Flecha": flecha, "SM_Sello": sello,
    "SM_Penasco_A": lambda: penasco("A"), "SM_Penasco_B": lambda: penasco("B"), "SM_Penasco_C": lambda: penasco("C"), "SM_Penasco_D": lambda: penasco("D"),
    "SM_Cueva_Monte": cueva,
}

if __name__ == "__main__":
    hechos = []
    for nombre, fn in MODELOS.items():
        if SOLO and nombre not in SOLO:
            continue
        mo = mb.build(fn())
        mo.verif = mb.verify(mo, mb.export(mo))
        mb.set_aside(mo)
        hechos.append(mo)
        s, lo_, hi_ = mo.verif[:3]
        print(f"MODELO {nombre}: {mo.tris} tris  min({lo_[0]:+.3f},{lo_[1]:+.3f},{lo_[2]:+.3f}) max({hi_[0]:+.3f},{hi_[1]:+.3f},{hi_[2]:+.3f})  {mo.piece_tris}")
    if not SOLO:
        mb.report(hechos, "props31")
    print("PROPS31 LISTO")
