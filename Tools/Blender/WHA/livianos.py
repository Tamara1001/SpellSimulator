# Versiones livianas de las plumas en reposo y de los tinteros fijos (auditoría de modelos, 2026-12-25).
# - SM_Pluma_*_Reposo: lo que se ve cuando nadie tiene la pluma en la mano (World/RestingModel la cambia por la de siempre al agarrarla).
#   Misma punta, mismo tope, mismos radios, mismas franjas de color; sin tubito de tinta: InkIndicator sale del FBX completo.
# - SM_InkwellFixed*_Liviano: el tintero fijo (mobiliario, no se agarra): reemplaza al completo.
# Las medidas y los colores salen de plumas19.py y escritura.py (se ejecutan sin exportar), así no hay dos fuentes.
# Uso (sin interfaz ni render, desde la raíz del repo):
#   blender.exe -b -P Tools/Blender/WHA/livianos.py -- <raiz_del_repo>
import os, sys, math
_argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
_ROOT = _argv[0] if _argv and not _argv[0].startswith("--") else os.getcwd()
_src = os.path.join(_ROOT, "Tools", "Blender", "WHA", "plumas19.py")
sys.argv = [sys.argv[0], "--", _ROOT, "--sin-render"]
# De plumas19.py, solo las definiciones (materiales, TIERS, nib_rings): se corta antes de que arme y exporte sus plumas.
exec(compile(open(_src, encoding="utf-8").read().split('\nnew_collection("Plumas19")')[0], _src, "exec"))
OUT_FBX = ESCR_FBX
EXPORTS.clear(); INFO.clear()

PEN_SIDES = 6
WELL_SIDES = 10

def feather_loft(name, rings, m_right, m_left):
    """Pluma de ave de una pieza y cerrada: cada anillo es un rombo (raquis adelante, borde derecho, raquis atrás, borde izquierdo).
    Al estar cerrada, el contorno de tinta la bordea como a las demás. rings: (centro, derecha, izquierda, espesor), en Vector."""
    verts, faces, fm = [], [], []
    for c, right, left, thick in rings:
        verts += [tuple(c + thick), tuple(c + right), tuple(c - thick), tuple(c + left)]
    for i in range(len(rings) - 1):
        a, b_ = i * 4, i * 4 + 4
        # Las diagonales van todas del borde al raquis: si adelante y atrás no coinciden, en la curva las dos caras se cruzan.
        for tri in ((a, a + 1, b_), (a + 1, b_ + 1, b_), (a + 1, a + 2, b_ + 2), (a + 1, b_ + 2, b_ + 1),
                    (a + 2, a + 3, b_ + 2), (a + 3, b_ + 3, b_ + 2), (a + 3, a, b_), (a + 3, b_, b_ + 3)):
            faces.append(tri); fm.append(0 if len(fm) % 8 < 4 else 1)
    last_ = (len(rings) - 1) * 4
    faces.append((last_, last_ + 1, last_ + 2, last_ + 3)); fm.append(0)
    return mesh_from(name, verts, faces, [m_right, m_left], fm)

def light_feather(L, W, z0, bare=0.14, droop=1.15):
    """La pluma de ave de plumas19.feather (misma curva y mismo contorno) con seis tramos."""
    steps = 48
    pts, tans, x = [], [], Vector((0.0, 0.0, z0))
    for k in range(steps + 1):
        t = k / steps
        ang = 0.20 + droop * t ** 1.8
        d = Vector((0.0, math.sin(ang), math.cos(ang)))
        pts.append(x.copy()); tans.append(d); x = x + d * (L / steps)
    X = Vector((1.0, 0.0, 0.0))
    rings = []
    for t in (0.0, bare, 0.24, 0.42, 0.64, 0.84, 1.0):
        c, tg = pts[round(t * steps)], tans[round(t * steps)]
        u = max(0.0, (t - bare) / (1.0 - bare))
        w = W * math.sin(math.pi * min(1.0, u * 0.98) ** 0.68) * (0.30 + 0.70 * min(1.0, u * 3.0) ** 0.5)
        r = 0.0019 * (1 - 0.75 * t)
        rings.append((c, X * max(w, r) + tg * 0.55 * w, -X * max(0.6 * w, r) + tg * 0.33 * w, X.cross(tg) * r))
    return feather_loft("Feather", rings, M["feather"], M["feather"])

def light_pen(T):
    tip, top, L, w, r = T["tip"], T["top"], T["nib_len"], T["nib_w"], T["r"]
    lac = mat("WHA_PenLaca_" + T["name"][9:], T["lac"])
    lac_d = mat("WHA_PenLacaDark_" + T["name"][9:], tuple(c * 0.62 for c in T["lac"]))
    gem = mat("WHA_PenGem_" + T["name"][9:], T["gem"])
    enamel = mat("WHA_PenEnamel_" + T["name"][9:], tuple(min(1.0, c * 0.9 + 0.05) for c in T["gem"]))
    length = top - tip
    # Agranda el hexágono para que se vea tan ancho como la caña de doce lados. El tubito (0.64) queda adentro de la tinta (0.72).
    k = 1.0 / math.cos(math.pi / PEN_SIDES) ** 0.5
    p = []
    # Plumín: cuatro de los anillos del original (punta, cuerpo, hombro y base).
    full = nib_rings(T["nib"], tip, L, w)
    nib = loft("Nib", [full[i] for i in (0, 2, 3, len(full) - 1)], n=PEN_SIDES, cap1=False)
    for v in nib.data.vertices:
        if v.co.y > 0:
            v.co.y *= 0.3
    p.append(nib)
    # Caña, de la virola al remate, en un solo torneado (mismas alturas que plumas19.pluma).
    z = tip + L
    top_rx, top_ry = full[-1][1], full[-1][2]
    c0 = max(r * 0.78, top_rx * 1.05)
    grip0, grip = z + 0.0175, 0.30 * length
    vial = grip0 + grip
    v0, v1 = vial + 0.004, vial + 0.18 * length - 0.004
    up = v1 + 0.004
    up_len = top - up - 0.016
    fin = up + up_len
    h = top - fin
    def R(z_, f, m): return (z_, r * f * k, r * f * k, m)
    rows = [(z - 0.0015, c0 * k, max(top_ry * 1.35, 0.0044) * k, B),
            R(z + 0.010, 0.80, B), R(grip0, 0.80, lac), R(grip0 + 0.45 * grip, 0.66, lac),
            R(grip0 + 0.90 * grip, 0.86, enamel), R(grip0 + 0.97 * grip, 0.88, B), R(v0 - 0.0005, 0.92, B),
            R(v0, 0.64, M["vial"]), R(v1, 0.64, BD), R(v1 + 0.0005, 0.92, B), R(up, 0.90, lac),
            R(up + 0.10 * up_len, 0.97, B), R(up + 0.10 * up_len + 0.0022, 0.98, lac),
            R(up + 0.55 * up_len, 0.97, lac_d), R(up + 0.64 * up_len, 0.95, B), R(up + 0.64 * up_len + 0.0022, 0.94, lac), R(fin - 0.003, 0.70, B)]
    if T["feather"]:
        rows += [R(fin + 0.10 * h, 0.76, gem), R(fin + 0.26 * h, 0.66, B), R(fin + 0.66 * h, 0.36, B), R(top, 0.42, BD)]
        fl, fw = T["feather"]
        p.append(light_feather(fl * 1.1, fw * 1.45, top - 0.006))
    else:
        rows += [R(fin + 0.10 * h, 0.76, gem), R(fin + 0.28 * h, 0.46, B), R(fin + 0.54 * h, 0.66, B), R(fin + 0.80 * h, 0.22, B),
                 (top, 0.0, 0.0, B)]
    p.append(loft("Shaft", rows, n=PEN_SIDES, cap0=True, cap1=bool(T["feather"])))
    for i in range(3):      # varillas del tubito, triangulares
        a = math.radians(90 + 120 * i)
        p.append(loft("Strut", [(v0, 0.0009, 0.0009, B), (v1, 0.0009, 0.0009, B)], n=3, cap0=False, cap1=False,
                      center=(math.cos(a) * r * 0.78, math.sin(a) * r * 0.78)))
    return finish_light(p, T["name"] + "_Reposo")

def light_inkwell(kind):
    st, sd_, cer, cerl, ink = M["stone"], M["stone_dark"], M["ceramic"], M["ceramic_light"], M["ink_" + kind]
    # Pedestal octogonal con fleje y escalón, de una pieza y sin tapa abajo (siempre va apoyado).
    p = [lathe("Base", [(0.0, 0.1000, sd_), (0.0155, 0.1003, B), (0.0215, 0.1003, sd_), (0.026, 0.0950, sd_), (0.026, 0.0860, st),
                        (0.0425, 0.0780, st), (0.0425, 0.0540, st)], n=8, phase=0.5, cap0=False, cap1=False)]
    # Olla esmaltada, boca de latón y tinta a ras.
    p.append(lathe("Pot", [(0.0425, 0.0565, cer), (0.0600, 0.0675, cer), (0.0720, 0.0645, cerl), (0.0800, 0.0585, cer), (0.0900, 0.0520, B),
                           (0.0915, 0.0560, B), (0.0980, 0.0560, B), (0.0980, 0.0440, B), (0.0965, 0.0435, ink), (0.0965, 0.0, ink)],
                   n=WELL_SIDES, cap0=False, cap1=False))
    holder = lathe("Holder", [(0.0425, 0.0092, B), (0.0745, 0.0100, B), (0.0745, 0.0068, BD), (0.0650, 0.0, BD)], n=6, cap0=False, cap1=False)
    holder.location = (0.0, 0.066, 0.0)
    p.append(holder)
    # Pluma de ganso: la curva y los anchos de escritura.py (con una de sus muescas de cada lado).
    def width(t, t0, t1, wmax):
        u = (t - t0) / (t1 - t0)
        return 0.0 if u <= 0 or u > 1 else wmax * max(0.0, math.sin(math.pi * min(1.0, u * 1.08))) ** 0.55 * (1 - 0.65 * u ** 3)
    rings = []
    for t, cut in ((0.0, 1), (0.16, 1), (0.25, 1), (0.36, 1), (0.52, 1), (0.57, 0.5), (0.63, 1), (0.80, 1), (0.92, 1), (1.02, 1)):
        c = Vector((0.0, 0.016 * t * t, 0.170 * t))
        r_ = 0.0026 * (1 - 0.6 * t)
        right = max(r_, width(t, 0.24, 1.0, 0.030) * cut, width(t, 0.14, 0.27, 0.010))
        left = max(r_, width(t, 0.28, 1.0, 0.018) * cut, width(t, 0.16, 0.30, 0.008))
        sweep = 0.010 * (0.4 + t) if t > 0.14 and t < 1.0 else 0.0
        rings.append((c, Vector((right, 0.0008, sweep)), Vector((-left, 0.0008, sweep)), Vector((0.0, -r_, 0.0))))
    quill = feather_loft("Quill", rings, M["feather"], M["feather_shade"])
    quill.rotation_euler = (math.radians(-10), math.radians(16), math.radians(30))
    quill.location = (-0.010, -0.004, 0.090)
    p.append(quill)
    return finish_light(p, "SM_InkwellFixed" + kind + "_Liviano")

def finish_light(parts, name):
    """Une y pinta como escritura.finish, sin casco _Tinta (Unity no lo usa: el contorno lo da el pase InkOutline)."""
    o = join(parts, name)
    paint_vertex_colors(o)
    EXPORTS.append((o, [], name))
    return o

new_collection("Livianos")
for T in TIERS:
    light_pen(T)
for kind in ("Normal", "Powerful", "Resistant"):
    light_inkwell(kind)
for root, kids, fname in EXPORTS:
    export(root, kids, fname)
    zs = [v.co.z for v in root.data.vertices]
    print("TRIS", fname, tris(root), "z", round(min(zs), 4), round(max(zs), 4))
print("LISTO")
