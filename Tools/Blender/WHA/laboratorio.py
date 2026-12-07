# Laboratorio v7, etapa E2: renders de M1-M5 en dos variantes para que Tamara elija (Docs/LABORATORIO_V7_PLAN.md §5 y §7).
#   M1 escritorio de taller · M2 botón de toque · M3 ficha de glifo · M4 atril alto de dibujo · M5 atril bajo de vista previa + LANZAR
# Juego A = «pupitre torneado» (patas torneadas, tablero inclinado con marco de latón, abierto abajo).
# Juego B = «boticario» (mueble cerrado con cajoncitos pintados de salvia, tablero con baranda).
# Uso (sin abrir la interfaz):
#   blender.exe -b -P Tools/Blender/WHA/laboratorio.py -- <raiz_del_repo> [--export [--out=<carpeta>]]
# Reusa piezas, materiales, contorno y luz de muebles.py (se carga sin correr sus familias). Sin --export solo hace renders.
# Con --export (elección de Tamara del 2026-12-07: escritorio B, atril alto B, vista previa A; botones y fichas como el
# escritorio, B) escribe solo los FBX de lo elegido, sin renders, en Assets/_Project/Art/Models/WHA/Laboratorio o en --out.
# Salidas: Docs/Referencias/WHA/render/laboratorio/*.png y medidas_laboratorio.txt.
# Marco de cada modelo (Unity): el jugador está del lado -z (frente), +y arriba. Medidas en metros.
import math, os, random, sys

_argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
_ROOT = _argv[0] if _argv and not _argv[0].startswith("--") else os.getcwd()
_EXPORT = "--export" in _argv
_OUT = next((a[6:] for a in _argv if a.startswith("--out=")), None)
SAMPLE = not _EXPORT            # trazos de muestra (rótulos, sello del pergamino): en el juego los pone el código
sys.argv = [sys.argv[0], "--", _ROOT, "--familia=ninguna"]
exec(open(os.path.join(_ROOT, "Tools", "Blender", "WHA", "muebles.py"), encoding="utf-8").read())

OUT_PNG = os.path.join(ROOT, "Docs", "Referencias", "WHA", "render", "laboratorio")
OUT_FBX = _OUT or os.path.join(ROOT, "Assets", "_Project", "Art", "Models", "WHA", "Laboratorio")
os.makedirs(OUT_PNG, exist_ok=True)
if _EXPORT:
    os.makedirs(OUT_FBX, exist_ok=True)

pal("teja_btn", "WHA_PaintTejaBoton", "C9483F", D_WOOD, "wood", 0.6, 0.3)
pal("salvia_dark", "WHA_PaintSalviaOscuro", "56704C", D_WOOD, "wood", 0.6, 0.5)

X, Y, Z = UV3(1, 0, 0), UV3(0, 1, 0), UV3(0, 0, 1)
TILT = 18.0                     # inclinación del tablero de los escritorios (°), mirando al jugador


def tilt_axes(deg):
    """Ejes de un tablero inclinado que mira al frente (-z): x, normal, fondo (sube hacia atrás)."""
    a = math.radians(deg)
    n = UV3(0, math.cos(a), -math.sin(a))
    az = UV3(0, math.sin(a), math.cos(a))
    return X, n, az


def on_top(c, n, az, u, v, lift=0.0):
    return c + X * u + az * v + n * lift


def strokes(p, c, ax, n, az, pts, closed, t, key="ink_paint", lift=0.003):
    """Trazo de tinta sobre una superficie: poligonal en (u, v) del plano (ax, az)."""
    seq = pts + ([pts[0]] if closed else [])
    for (u0, v0), (u1, v1) in zip(seq, seq[1:]):
        a = c + ax * u0 + az * v0 + n * lift
        b = c + ax * u1 + az * v1 + n * lift
        p.beam(a, b, t, key, face=n, bevel=0, t2=0.002)


def circle(r, k=10, start=0.0):
    return [(r * math.cos(start + 2 * math.pi * i / k), r * math.sin(start + 2 * math.pi * i / k)) for i in range(k)]


# ---------------------------------------------------------------- M2 botón y M3 ficha (se arman sobre una superficie)
def button(m, name, variant, c, n, az, r=0.035, cap_key="salvia"):
    """M2. A = bisel de latón redondo + tapa de madera abombada; B = tecla cuadrada de madera con marco de latón.
    El marco (name) y la tapa (name_Tapa, la que se hunde con el toque: LabPokeButton.cap) son piezas aparte."""
    p = m.piece(name)
    cap = m.piece(name + "_Tapa")
    if variant == "A":
        p.cyl(c, c + n * 0.012, r * 1.25, "brass", r * 1.15, seg=12)
        cap.cyl(c + n * 0.012, c + n * 0.03, r, cap_key, r * 0.85, seg=12)
        cap.cyl(c + n * 0.03, c + n * 0.036, r * 0.85, cap_key, r * 0.55, seg=12)
    else:
        s = r * 2.0
        p.box(c + n * 0.006, (s * 1.15, 0.012, s * 1.15), "brass", (X, n, az), bevel=0.003)
        cap.box(c + n * 0.022, (s, 0.022, s), cap_key, (X, n, az), bevel=0.006, taper=(0.9, 0.9))
    return p


def arrow_button(m, name, variant, c, n, az, left):
    p = button(m, name, variant, c, n, az, 0.03, "wood_light")
    s = -1 if left else 1
    tip = c + X * (0.013 * s) + n * 0.04
    strokes(m.piece(name + "_Tapa_Trazo", ink=False), c + n * (0.037 if variant == "A" else 0.034), X, n, az, [(-0.012 * s, 0.012), (0.012 * s, 0.0), (-0.012 * s, -0.012)],
            False, 0.005, "ink_paint", 0.0)
    return p


GLYPHS = [  # dibujitos simples para las fichas (u, v en m sobre la ficha), cerrado
    ([(0, 0.02), (0.017, -0.012), (-0.017, -0.012)], True),                    # triángulo (fuego)
    ([(-0.018, 0.0), (-0.006, 0.012), (0.006, -0.012), (0.018, 0.0)], False),   # onda (agua)
    ([(-0.015, -0.015), (0.0, 0.018), (0.015, -0.015)], False),                 # pico (tierra)
    ([(-0.018, 0.008), (0.018, 0.008), (0.0, -0.016)], True),                    # triángulo invertido
]


def tile(m, name, variant, c, n, az, glyph, chosen=False):
    """M3. A = plaquita de madera redondeada con borde salvia; B = hexágono con canto de latón.
    glyph None = sin dibujo (el juego pone el glifo); chosen None = sin marca, True/False = marca encendida o no en el render."""
    p = m.piece(name)
    if variant == "A":
        p.box(c + n * 0.006, (0.075, 0.012, 0.075), "salvia", (X, n, az), bevel=0.008)
        p.box(c + n * 0.014, (0.062, 0.006, 0.062), "cream", (X, n, az), bevel=0.004)
        top = c + n * 0.017
    else:
        p.cyl(c, c + n * 0.012, 0.043, "brass", 0.043, seg=6)
        p.cyl(c + n * 0.012, c + n * 0.016, 0.038, "cream", 0.036, seg=6)
        top = c + n * 0.016
    if glyph is not None:
        pts, closed = GLYPHS[glyph % len(GLYPHS)]
        strokes(m.piece(name + "_Trazo", ink=False), top, X, n, az, pts, closed, 0.0045)
        if variant == "A":
            strokes(m.piece(name + "_Trazo", ink=False), top, X, n, az, circle(0.026, 12), True, 0.0025)
    if chosen is None or chosen:
        g = m.piece(name + "_Elegida", ink=False)
        if variant == "A":
            g.box(c + n * 0.004, (0.09, 0.006, 0.09), "brass", (X, n, az), bevel=0.004)
        else:
            g.cyl(c, c + n * 0.007, 0.054, "brass", 0.054, seg=6)       # aro hexagonal que asoma alrededor
    return p


def plaque(m, name, c, n, az, w, h=0.03):
    p = m.piece(name)
    p.box(c + n * 0.003, (w, 0.006, h), "cream", (X, n, az), bevel=0.002)
    if SAMPLE:
        strokes(m.piece(name + "_Trazo", ink=False), c + n * 0.006, X, n, az, [(-w * 0.35, 0), (w * 0.35, 0)], False, 0.004)
    return p


def dress_desk(m, variant, top_c, n, az, W, D, kind):
    """Botones y fichas de muestra sobre el tablero (lo que tendrá en el juego) para que el render se entienda."""
    if kind == "sello":
        plaque(m, "P_Rotulo_Sigilo", on_top(top_c, n, az, -W * 0.3, D * 0.38), n, az, 0.14)
        for i in range(4):
            tile(m, f"P_Ficha_{i}", variant, on_top(top_c, n, az, -W * 0.36 + i * 0.1, D * 0.2), n, az, i, chosen=(i == 0))
        plaque(m, "P_Rotulo_Signos", on_top(top_c, n, az, -W * 0.3, D * 0.02), n, az, 0.14)
        for i in range(5):
            button(m, f"P_Cantidad_{i}", variant, on_top(top_c, n, az, -W * 0.38 + i * 0.085, -D * 0.12), n, az, 0.028,
                   "salvia" if i == 2 else "wood_light")
        plaque(m, "P_Rotulo_Tinta", on_top(top_c, n, az, W * 0.25, D * 0.38), n, az, 0.12)
        for i, key in enumerate(("ink_paint", "azul", "teja")):
            button(m, f"P_Tinta_{i}", variant, on_top(top_c, n, az, W * 0.14 + i * 0.1, D * 0.2), n, az, 0.03, key)
        arrow_button(m, "P_Flecha_Izq", variant, on_top(top_c, n, az, W * 0.14, -D * 0.12), n, az, True)
        plaque(m, "P_Lectura", on_top(top_c, n, az, W * 0.24, -D * 0.12), n, az, 0.1, 0.045)
        arrow_button(m, "P_Flecha_Der", variant, on_top(top_c, n, az, W * 0.36, -D * 0.12), n, az, False)
    else:
        plaque(m, "P_Rotulo_Escenarios", on_top(top_c, n, az, 0, D * 0.38), n, az, 0.2)
        for i in range(4):
            button(m, f"P_Escenario_{i}", variant, on_top(top_c, n, az, -W * 0.33 + i * 0.22, D * 0.18), n, az, 0.04,
                   "salvia" if i == 0 else "wood_light")
        for i, key in enumerate(("wood_light", "azul", "teja", "ocre")):
            button(m, f"P_Entorno_{i}", variant, on_top(top_c, n, az, -W * 0.33 + i * 0.22, -D * 0.1), n, az, 0.032, key)


# ---------------------------------------------------------------- M1 escritorio
def desk_A(kind, dress=True):
    """Pupitre torneado: patas torneadas, faldón con dos cajones, tablero inclinado con marco de latón y repisita atrás."""
    W, D, Hf = 0.9, 0.55, 0.86
    m = Model(f"SM_Lab_Escritorio_A_{kind}", "laboratorio")
    ax, n, az = tilt_axes(TILT)
    th = 0.045
    rise = D * math.tan(math.radians(TILT))
    top_c = UV3(0, Hf + rise / 2, 0)
    p = m.piece("P_Tablero")
    p.box(top_c, (W, th, D / math.cos(math.radians(TILT))), "wood_light", (ax, n, az), bevel=0.008)
    surf = top_c + n * (th / 2)
    Dl = D / math.cos(math.radians(TILT))
    rim = m.piece("P_Marco")
    for v in (-Dl / 2, Dl / 2):
        rim.beam(on_top(surf, n, az, -W / 2, v, 0.006), on_top(surf, n, az, W / 2, v, 0.006), 0.014, "brass", face=n)
    for u in (-W / 2, W / 2):
        rim.beam(on_top(surf, n, az, u, -Dl / 2, 0.006), on_top(surf, n, az, u, Dl / 2, 0.006), 0.014, "brass", face=n)
    # tope delantero para que nada resbale
    rim.beam(on_top(surf, n, az, -W / 2, -Dl / 2 - 0.01, 0.015), on_top(surf, n, az, W / 2, -Dl / 2 - 0.01, 0.015), 0.022, "wood_dark")
    lx, lz = W / 2 - 0.06, D / 2 - 0.06
    for i, (sx, sz) in enumerate(((-1, -1), (1, -1), (-1, 1), (1, 1))):
        h = Hf - 0.11 + (rise * (sz + 1) / 2)
        pl = m.piece(f"P_Pata_{i + 1}")
        turned_leg(pl, sx * lx, sz * lz, 0.0, h)
    ay = Hf - 0.17
    fr = m.piece("P_Faldon")
    fr.box(UV3(0, ay, lz), (2 * lx, 0.12, 0.03), "salvia", bevel=0.004)
    for sx in (-1, 1):
        fr.box(UV3(sx * lx, ay + 0.02, 0), (0.03, 0.16, 2 * lz), "salvia", bevel=0.004)
    for i, sx in enumerate((-1, 1)):
        dr = m.piece(f"P_Cajon_{i + 1}")
        dr.box(UV3(sx * lx / 2, ay, -lz - 0.005), (lx - 0.03, 0.1, 0.03), "wood_dark", bevel=0.005)
        dr.cyl(UV3(sx * lx / 2, ay, -lz - 0.02), UV3(sx * lx / 2, ay, -lz - 0.04), 0.014, "brass", 0.02, seg=6)
    st = m.piece("P_Travesano")
    st.beam(UV3(-lx, 0.16, 0), UV3(lx, 0.16, 0), 0.04, "wood_dark")
    # repisita de atrás con frascos de tinta (personalidad de taller)
    back = on_top(surf, n, az, 0, Dl / 2, 0)
    sh = m.piece("P_Repisa")
    sh.box(back + Y * 0.08 + Z * 0.03, (W * 0.9, 0.025, 0.09), "wood", bevel=0.005)
    for sx in (-1, 1):
        sh.box(back + Y * 0.04 + Z * 0.03 + X * (sx * W * 0.43), (0.025, 0.09, 0.09), "wood", bevel=0.004)
    for i, key in enumerate(("teja", "azul", "salvia_dark", "ocre", "violeta")):
        j = m.piece(f"P_Frasco_{i + 1}")
        b0 = back + Y * 0.093 + Z * 0.03 + X * (-0.3 + i * 0.15)
        j.cyl(b0, b0 + Y * 0.06, 0.022, "glass", 0.022, seg=8)
        j.cyl(b0 + Y * 0.005, b0 + Y * 0.04, 0.019, key, 0.019, seg=8)
        j.cyl(b0 + Y * 0.06, b0 + Y * 0.075, 0.01, "wood_dark", 0.01, seg=6)
    if dress:
        dress_desk(m, "A", surf, n, az, W, Dl, kind)
    m.col("COL_Escritorio", UV3(0, (Hf + rise) / 2, 0), (W, Hf + rise, D))
    m.slot("SLOT_Tablero", surf, n, az)
    m.notes.append(f"tablero {W} x {D} m inclinado {TILT}°: frente a {Hf} m, fondo a {Hf + rise:.3f} m")
    return m, W, D


def desk_B(kind, dress=True):
    """Boticario: mueble cerrado con 2 x 3 cajoncitos salvia y pomos de latón, tablero inclinado y baranda atrás con rollos."""
    W, D, Hf = 0.9, 0.55, 0.86
    m = Model(f"SM_Lab_Escritorio_B_{kind}", "laboratorio")
    ax, n, az = tilt_axes(TILT)
    th = 0.04
    rise = D * math.tan(math.radians(TILT))
    Dl = D / math.cos(math.radians(TILT))
    top_c = UV3(0, Hf + rise / 2, 0)
    body = m.piece("P_Mueble")
    body.box(UV3(0, 0.04, 0), (W - 0.02, 0.08, D - 0.02), "wood_dark", bevel=0.006)           # zócalo
    body.box(UV3(0, (Hf - 0.05) / 2 + 0.05, 0.02), (W - 0.06, Hf - 0.12, D - 0.08), "wood", bevel=0.008)
    body.box(UV3(0, Hf - 0.07, 0), (W, 0.04, D), "wood_dark", bevel=0.006)                     # cornisa
    rows, cols = 2, 3
    dh = (Hf - 0.22) / rows
    dw = (W - 0.12) / cols
    for r in range(rows):
        for c in range(cols):
            dr = m.piece(f"P_Cajoncito_{r}{c}")
            cx = -W / 2 + 0.06 + dw / 2 + c * dw
            cy = 0.12 + dh / 2 + r * dh
            dr.box(UV3(cx, cy, -D / 2 + 0.035), (dw - 0.02, dh - 0.02, 0.03), "salvia", bevel=0.006)
            dr.box(UV3(cx, cy, -D / 2 + 0.02), (dw - 0.06, dh - 0.06, 0.004), "salvia_dark", bevel=0)
            dr.cyl(UV3(cx, cy, -D / 2 + 0.018), UV3(cx, cy, -D / 2 - 0.002), 0.012, "brass", 0.016, seg=6)
    p = m.piece("P_Tablero")
    p.box(top_c, (W + 0.02, th, Dl + 0.02), "wood_light", (ax, n, az), bevel=0.01)
    surf = top_c + n * (th / 2)
    edge = m.piece("P_Canto")
    edge.beam(on_top(surf, n, az, -W / 2 - 0.01, -Dl / 2 - 0.012, 0.004), on_top(surf, n, az, W / 2 + 0.01, -Dl / 2 - 0.012, 0.004),
              0.02, "brass", face=n)
    # cuña que rellena el hueco entre la cornisa y el tablero inclinado
    edge.poly([UV3(-W / 2, Hf - 0.05, -D / 2), UV3(W / 2, Hf - 0.05, -D / 2), UV3(W / 2, Hf - 0.05, D / 2), UV3(-W / 2, Hf - 0.05, D / 2),
               UV3(W / 2, Hf - 0.05 + rise, D / 2), UV3(-W / 2, Hf - 0.05 + rise, D / 2)],
              [(0, 1, 2, 3), (3, 2, 4, 5), (0, 3, 5), (1, 4, 2), (0, 5, 4, 1)], "wood_dark")
    # baranda de atrás con rollos de pergamino
    back = on_top(surf, n, az, 0, Dl / 2, 0)
    rail = m.piece("P_Baranda")
    for i in range(7):
        x = -W / 2 + 0.03 + i * (W - 0.06) / 6
        rail.cyl(back + X * x, back + X * x + Y * 0.12, 0.008, "wood_dark", 0.008, seg=6)
    rail.beam(back + X * (-W / 2 + 0.02) + Y * 0.12, back + X * (W / 2 - 0.02) + Y * 0.12, 0.025, "wood", face=Y)
    for i in range(3):
        s = m.piece(f"P_Rollo_{i + 1}")
        b0 = back + Y * 0.145 + X * (-0.25 + i * 0.22) + Z * 0.0
        s.cyl(b0 - X * 0.08, b0 + X * 0.08, 0.018, "paper", 0.018, seg=8)
        s.cyl(b0 - X * 0.01, b0 + X * 0.01, 0.02, "cloth_teja" if i != 1 else "cloth_salvia", 0.02, seg=8)
    if dress:
        dress_desk(m, "B", surf, n, az, W, Dl, kind)
    m.col("COL_Escritorio", UV3(0, (Hf + rise) / 2, 0), (W, Hf + rise, D))
    m.slot("SLOT_Tablero", surf, n, az)
    m.notes.append(f"tablero {W} x {D} m inclinado {TILT}°: frente a {Hf} m, fondo a {Hf + rise:.3f} m")
    return m, W, D


# ---------------------------------------------------------------- M4 atril alto de dibujo
BOARD, BOARD_C, BOARD_TILT = 0.55, 1.45, 15.0


def board_axes():
    a = math.radians(BOARD_TILT)
    n = UV3(0, math.sin(a), -math.cos(a))      # mira al jugador (-z) un poco hacia arriba
    up = UV3(0, math.cos(a), math.sin(a))
    return X, up, n


def easel_A():
    """Caballete de tres patas tallado, copete en arco con medallón salvia, repisa de latón."""
    m = Model("SM_Lab_AtrilAlto_A", "laboratorio")
    ax, up, n = board_axes()
    c = UV3(0, BOARD_C, 0.0)
    b = m.piece("P_Tablero")
    b.box(c - n * 0.015, (BOARD + 0.06, BOARD + 0.06, 0.03), "wood", (ax, up, -n), bevel=0.01)
    b.box(c + n * 0.002, (BOARD, BOARD, 0.006), "paper", (ax, up, -n), bevel=0)
    fr = m.piece("P_Marco")
    for s in (-1, 1):
        fr.beam(c + ax * (s * (BOARD / 2 + 0.03)) - up * (BOARD / 2 + 0.03) + n * 0.005,
                c + ax * (s * (BOARD / 2 + 0.03)) + up * (BOARD / 2 + 0.03) + n * 0.005, 0.03, "wood_dark", face=n)
    top = c + up * (BOARD / 2 + 0.03)
    fr.beam(top - ax * (BOARD / 2 + 0.045) + n * 0.005, top + ax * (BOARD / 2 + 0.045) + n * 0.005, 0.03, "wood_dark", face=n)
    # copete en arco
    cr = m.piece("P_Copete")
    prof = [(math.cos(math.pi * i / 10) * 0.2, math.sin(math.pi * i / 10) * 0.09) for i in range(11)]
    cr.prism(top + up * 0.015, ax, up, -n, prof, 0.03, "wood_dark", bevel=0.004)
    cr.cyl(top + up * 0.055 + n * 0.016, top + up * 0.055 + n * 0.03, 0.035, "salvia", 0.03, seg=12)
    cr.cyl(top + up * 0.055 + n * 0.03, top + up * 0.055 + n * 0.034, 0.02, "brass", 0.016, seg=12)
    # repisa del lienzo
    low = c - up * (BOARD / 2 + 0.03)
    le = m.piece("P_Repisa")
    le.box(low + n * 0.035 - up * 0.01, (BOARD + 0.12, 0.022, 0.07), "brass", (ax, up, -n), bevel=0.004)
    le.box(low + n * 0.065 + up * 0.008, (BOARD + 0.12, 0.03, 0.012), "brass", (ax, up, -n), bevel=0.003)
    # patas: dos delante abiertas y una atrás
    for s in (-1, 1):
        lg = m.piece(f"P_Pata_{'L' if s < 0 else 'R'}")
        lg.beam(UV3(s * 0.36, 0.0, -0.12), top + ax * (s * 0.2) - n * 0.03, 0.045, "wood", face=Z, taper=(0.8, 0.8))
        lg.box(UV3(s * 0.36, 0.015, -0.12), (0.07, 0.03, 0.07), "brass", bevel=0.004)
    bk = m.piece("P_Pata_Atras")
    bk.beam(UV3(0, 0.0, 0.55), top - n * 0.05, 0.04, "wood_dark", face=X, taper=(0.8, 0.8))
    cross = m.piece("P_Travesano")
    cross.beam(UV3(-0.3, 0.45, -0.06), UV3(0.3, 0.45, -0.06), 0.035, "wood_dark", face=Z)
    m.col("COL_Atril", UV3(0, 0.95, 0.15), (0.8, 1.9, 0.75))
    m.slot("SLOT_Lienzo", c + n * 0.006, n, up)
    m.notes.append(f"lienzo {BOARD} m, centro a {BOARD_C} m, inclinado {BOARD_TILT}° hacia atrás")
    return m


def easel_B():
    """Atril de pie de columna: pie en cruz, columna torneada con anillo de latón, cabezal inclinado con alas salvia."""
    m = Model("SM_Lab_AtrilAlto_B", "laboratorio")
    ax, up, n = board_axes()
    c = UV3(0, BOARD_C, 0.0)
    base = m.piece("P_Pie")
    for d in (X, Z):
        base.box(UV3(0, 0.035, 0), (0.62 if d is X else 0.08, 0.07, 0.08 if d is X else 0.62), "wood_dark", bevel=0.01)
    base.cyl(UV3(0, 0.07, 0), UV3(0, 0.12, 0), 0.09, "wood", 0.07, seg=8)
    col = m.piece("P_Columna")
    col.cyl(UV3(0, 0.12, 0), UV3(0, 0.55, 0), 0.045, "wood", 0.035, seg=8)
    col.cyl(UV3(0, 0.55, 0), UV3(0, 0.6, 0), 0.05, "brass", 0.05, seg=8)
    col.cyl(UV3(0, 0.6, 0), UV3(0, 1.05, 0), 0.035, "wood", 0.04, seg=8)
    col.cyl(UV3(0, 1.05, 0), UV3(0, 1.12, 0), 0.06, "wood_dark", 0.05, seg=8)
    hd = m.piece("P_Cabezal")
    hd.box(c - n * 0.02, (BOARD + 0.08, BOARD + 0.08, 0.04), "salvia", (ax, up, -n), bevel=0.012)
    hd.box(c + n * 0.002, (BOARD, BOARD, 0.006), "paper", (ax, up, -n), bevel=0)
    hd.beam(UV3(0, 1.1, 0), c - n * 0.04 - up * 0.1, 0.06, "wood_dark", face=Z)
    for s in (-1, 1):
        hd.box(c + ax * (s * (BOARD / 2 + 0.045)) + n * 0.005, (0.025, BOARD + 0.1, 0.025), "brass", (ax, up, -n), bevel=0.004)
    low = c - up * (BOARD / 2 + 0.04)
    hd.box(low + n * 0.035, (BOARD + 0.1, 0.022, 0.07), "wood_dark", (ax, up, -n), bevel=0.005)
    hd.box(low + n * 0.065 + up * 0.012, (BOARD + 0.1, 0.035, 0.012), "wood_dark", (ax, up, -n), bevel=0.003)
    top = c + up * (BOARD / 2 + 0.04)
    for s in (-1, 1):
        hd.cyl(top + ax * (s * (BOARD / 2 + 0.045)), top + ax * (s * (BOARD / 2 + 0.045)) + up * 0.05, 0.022, "brass", 0.01, seg=8)
    m.col("COL_Atril", UV3(0, 0.95, 0.0), (0.7, 1.9, 0.62))
    m.slot("SLOT_Lienzo", c + n * 0.006, n, up)
    m.notes.append(f"lienzo {BOARD} m, centro a {BOARD_C} m, inclinado {BOARD_TILT}° hacia atrás")
    return m


# ---------------------------------------------------------------- M5 atril bajo de vista previa + LANZAR
def preview_A():
    """Pedestal bajo con pergamino enmarcado inclinado 35° y botón LANZAR de hongo rojo teja a la derecha."""
    m = Model("SM_Lab_VistaPrevia_A", "laboratorio")
    H = 0.78
    ped = m.piece("P_Pedestal")
    ped.box(UV3(0, 0.03, 0), (0.62, 0.06, 0.4), "wood_dark", bevel=0.008)
    for s in (-1, 1):
        turned_leg(ped, s * 0.24, 0.0, 0.06, H - 0.04, "wood", 0.06, 0.028)
    ped.box(UV3(0, H - 0.02, 0), (0.66, 0.04, 0.42), "wood_light", bevel=0.008)
    ped.box(UV3(0, H - 0.1, 0), (0.5, 0.1, 0.03), "salvia", bevel=0.004)
    a = math.radians(35)
    n = UV3(0, math.cos(a), -math.sin(a))
    up = UV3(0, math.sin(a), math.cos(a))
    c = UV3(-0.07, H + 0.13, 0.03)
    fr = m.piece("P_Marco")
    fr.box(c, (0.46, 0.03, 0.34), "wood_dark", (X, n, up), bevel=0.01)
    fr.box(c + n * 0.016, (0.4, 0.004, 0.28), "paper", (X, n, up), bevel=0)
    for su in (-1, 1):
        for sv in (-1, 1):
            fr.box(c + X * (su * 0.21) + up * (sv * 0.15) + n * 0.017, (0.04, 0.006, 0.04), "brass", (X, n, up), bevel=0.003)
    fr.beam(c - up * 0.17 - n * 0.02, UV3(c.x, H, c.z + 0.1), 0.03, "wood_dark", face=Z)
    # sello de muestra dibujado en el pergamino
    sc = c + n * 0.02 + up * 0.035
    if SAMPLE:
        strokes(m.piece("P_Trazo", ink=False), sc, X, n, up, circle(0.075, 16), True, 0.005, lift=0.0)
        strokes(m.piece("P_Trazo", ink=False), sc, X, n, up, [(0, 0.04), (0.03, -0.02), (-0.03, -0.02)], True, 0.005, lift=0.0)
    for i in range(3 if SAMPLE else 0):
        strokes(m.piece("P_Trazo", ink=False), c + n * 0.02 - up * (0.075 + i * 0.022), X, n, up, [(-0.15, 0), (0.15 - i * 0.05, 0)], False, 0.004, lift=0.0)
    # LANZAR
    bc = UV3(0.24, H, -0.05)
    btn = m.piece("P_Lanzar")
    btn.cyl(bc, bc + Y * 0.03, 0.07, "brass", 0.065, seg=12)
    btn = m.piece("P_Lanzar_Tapa")              # la que se hunde con el toque
    btn.cyl(bc + Y * 0.03, bc + Y * 0.06, 0.055, "teja_btn", 0.05, seg=12)
    btn.cyl(bc + Y * 0.06, bc + Y * 0.075, 0.05, "teja_btn", 0.03, seg=12)
    plaque(m, "P_Rotulo_Lanzar", UV3(0.24, H, 0.1), Y, Z, 0.12)
    m.col("COL_VistaPrevia", UV3(0, (H + 0.3) / 2, 0), (0.66, H + 0.3, 0.42))
    m.slot("SLOT_Pergamino", c + n * 0.02, n, up)
    m.slot("SLOT_Lanzar", bc + Y * 0.075, Y, Z)
    m.notes.append(f"borde superior del pergamino a {c.y + math.sin(a) * 0.17 + 0.02:.3f} m (no tapa la pista desde 1,6 m de ojo)")
    return m


def preview_B():
    """Atril de rollo: dos rodillos de madera con el pergamino tendido, sobre una mesita; LANZAR como timbre de latón."""
    m = Model("SM_Lab_VistaPrevia_B", "laboratorio")
    H = 0.76
    tb = m.piece("P_Mesita")
    tb.box(UV3(0, H - 0.02, 0), (0.64, 0.04, 0.4), "wood_light", bevel=0.008)
    for sx in (-1, 1):
        for sz in (-1, 1):
            tb.beam(UV3(sx * 0.27, 0, sz * 0.16), UV3(sx * 0.25, H - 0.04, sz * 0.15), 0.04, "wood_dark", face=Z, taper=(0.75, 0.75))
    tb.box(UV3(0, 0.2, 0), (0.5, 0.02, 0.3), "wood", bevel=0.004)
    a = math.radians(32)
    n = UV3(0, math.cos(a), -math.sin(a))
    up = UV3(0, math.sin(a), math.cos(a))
    c = UV3(-0.06, H + 0.14, 0.04)
    sc = m.piece("P_Rollo")
    for sv in (-1, 1):
        r0 = c + up * (sv * 0.16)
        sc.cyl(r0 - X * 0.25, r0 + X * 0.25, 0.022, "wood_dark", 0.022, seg=8)
        for su in (-1, 1):
            sc.cyl(r0 + X * (su * 0.25), r0 + X * (su * 0.28), 0.03, "brass", 0.02, seg=8)
    sc.box(c, (0.46, 0.004, 0.32), "paper", (X, n, up), bevel=0)
    for su in (-1, 1):
        sc.beam(c + X * (su * 0.2) - up * 0.16 - n * 0.02, UV3(c.x + su * 0.2, H, c.z + 0.06), 0.025, "wood", face=Z)
    s0 = c + n * 0.004 + up * 0.035
    strokes(m.piece("P_Trazo", ink=False), s0, X, n, up, circle(0.075, 16), True, 0.005, lift=0.0)
    strokes(m.piece("P_Trazo", ink=False), s0, X, n, up, [(0, 0.04), (0.03, -0.02), (-0.03, -0.02)], True, 0.005, lift=0.0)
    for i in range(3):
        strokes(m.piece("P_Trazo", ink=False), c + n * 0.004 - up * (0.075 + i * 0.022), X, n, up, [(-0.15, 0), (0.15 - i * 0.05, 0)], False, 0.004, lift=0.0)
    bc = UV3(0.24, H, -0.06)
    bell = m.piece("P_Lanzar")
    bell.cyl(bc, bc + Y * 0.02, 0.075, "wood_dark", 0.07, seg=12)
    bell.cyl(bc + Y * 0.02, bc + Y * 0.07, 0.06, "brass", 0.02, seg=12)
    bell.cyl(bc + Y * 0.07, bc + Y * 0.095, 0.022, "teja_btn", 0.018, seg=8)
    plaque(m, "P_Rotulo_Lanzar", UV3(0.24, H, 0.1), Y, Z, 0.12)
    m.col("COL_VistaPrevia", UV3(0, (H + 0.32) / 2, 0), (0.64, H + 0.32, 0.4))
    m.slot("SLOT_Pergamino", c + n * 0.004, n, up)
    m.slot("SLOT_Lanzar", bc + Y * 0.095, Y, Z)
    return m


# ---------------------------------------------------------------- armado, renders
def add(m, models):
    m = build(m)
    if _EXPORT:
        m.verif = verify(m, export(m))
    models.append(m)
    return m


def tris_line(m):
    return f"{m.name}: cuerpo {m.tris} tris, contorno {m.ink_tris} tris"


def export_models():
    """Lo que eligió Tamara (2026-12-07): escritorio B, atril alto B, vista previa A; botones y fichas siguen al escritorio (B).
    El escritorio sale pelado: botones, fichas y rótulos van sueltos (los pone MapLab), cada uno con la pieza que mueve el
    juego aparte: *_Tapa se hunde con el toque (su *_Tapa_Trazo va con ella), P_Ficha_Elegida es la marca de elegido.
    Botón y rótulo salen a un tamaño (r 0,03 m; 0,14 m de ancho): MapLab los escala."""
    O = UV3(0, 0, 0)
    desk, _, _ = desk_B("solo", dress=False)
    desk.name = "SM_Lab_Escritorio"
    easel = easel_B()
    easel.name = "SM_Lab_AtrilAlto"
    prev = preview_A()
    prev.name = "SM_Lab_VistaPrevia"
    btn = Model("SM_Lab_Boton", "laboratorio")
    button(btn, "P_Boton", "B", O, Y, Z, 0.03, "wood_light")
    btn.slot("SLOT_Cara", O + Y * 0.033, Y, Z)
    arrow = Model("SM_Lab_BotonFlecha", "laboratorio")
    arrow_button(arrow, "P_Boton", "B", O, Y, Z, False)
    arrow.notes.append("flecha hacia +x (▶); la ◀ es la misma girada 180° sobre su normal")
    ficha = Model("SM_Lab_Ficha", "laboratorio")
    tile(ficha, "P_Ficha", "B", O, Y, Z, None, None)
    ficha.slot("SLOT_Glifo", O + Y * 0.017, Y, Z)
    rot = Model("SM_Lab_Rotulo", "laboratorio")
    plaque(rot, "P_Rotulo", O, Y, Z, 0.14)
    rot.slot("SLOT_Texto", O + Y * 0.007, Y, Z)
    return [desk, easel, prev, btn, arrow, ficha, rot]


if _EXPORT:
    models = [add(m, []) for m in export_models()]
    NL = chr(10)
    with open(os.path.join(OUT_FBX, "medidas_export.txt"), "w", encoding="utf-8") as fh:
        fh.write("# Laboratorio v7, FBX elegidos (escritorio B, atril alto B, vista previa A, botones y fichas B)" + NL + NL)
        for m in models:
            fh.write(tris_line(m) + NL)
            size, umin, umax, names = m.verif
            fh.write("  tamaño (Unity) %.3f x %.3f x %.3f m, mín (%.3f, %.3f, %.3f), máx (%.3f, %.3f, %.3f)" % (*size, *umin, *umax) + NL)
            fh.write("  objetos: " + ", ".join(names) + NL)
            for n_ in m.notes:
                fh.write("  " + n_ + NL)
    print("LISTO_EXPORT")

if not _EXPORT:
    models = []
    sets = {}
    for v, desk, easel, prev in (("A", desk_A, easel_A, preview_A), ("B", desk_B, easel_B, preview_B)):
        dl, W, D = desk("sello")
        dr, _, _ = desk("entorno")
        sets[v] = dict(left=add(dl, models), right=add(dr, models), easel=add(easel(), models), prev=add(prev(), models))
    bare = {v: add(f("solo", dress=False)[0], models) for v, f in (("A", desk_A), ("B", desk_B))}

    with open(os.path.join(OUT_PNG, "medidas_laboratorio.txt"), "w", encoding="utf-8") as fh:
        fh.write("# Laboratorio v7, E2: triángulos (sin contorno de tinta si se usa el pase InkOutline)\n\n")
        for m in models:
            fh.write(tris_line(m) + "\n")
            for n_ in m.notes:
                fh.write("  " + n_ + "\n")
        for v in ("A", "B"):
            s = sets[v]
            total = sum(s[k].tris for k in ("left", "right", "easel", "prev"))
            fh.write(f"\nJuego {v} completo (2 escritorios vestidos + atril + vista previa): {total} tris de cuerpo\n")

    render_setup()
    for m in models:
        to_render_materials(m.body + m.inks + m.fobjs + getattr(m, "sub_objs", []))
        place(m.root, 80, 0, 0)
    for o in bpy.data.objects:
        if o.name.startswith("R_Wall"):
            o.hide_render = True


    def vis(*ms):
        out = []
        for m in ms:
            out += visible_of(m)
        return out


    def layout(v):
        s = sets[v]
        place(s["left"].root, -0.78, 0.1, 90)      # frente (-z local) hacia el jugador (+x)
        place(s["right"].root, 0.78, 0.1, -90)
        place(s["easel"].root, 1.35, 0.55, -70)
        place(s["prev"].root, 0.0, 0.75, 0)
        return vis(s["left"], s["right"], s["easel"], s["prev"])


    def clear(v):
        for k in ("left", "right", "easel", "prev"):
            place(sets[v][k].root, 80, 0, 0)


    for v in ("A", "B"):
        allv = layout(v)
        shot(f"lab_{v}_conjunto", UV3(-2.3, 2.5, -2.4), UV3(0.15, 0.95, 0.35), 26, allv)
        shot(f"lab_{v}_jugador", UV3(0.0, 1.6, -0.3), UV3(0.0, 1.05, 1.2), 16, allv)
        shot(f"lab_{v}_escritorio_sello", UV3(0.05, 1.55, -0.05), UV3(-0.78, 0.95, 0.1), 30, allv)
        shot(f"lab_{v}_atril_alto", UV3(-0.2, 1.65, -0.35), UV3(1.3, 1.35, 0.55), 30, allv)
        clear(v)

    # pares por modelo (A a la izquierda, B a la derecha)
    labs = []
    for v, x in (("A", -0.75), ("B", 0.75)):
        place(bare[v].root, x, 0, 0)
        labs.append(label(v, UV3(x, 0.01, -0.75), 0.25))
    shot("par_escritorio", UV3(0.4, 1.8, -3.0), UV3(0, 0.75, 0), 30, vis(bare["A"], bare["B"]) + labs)
    for v in ("A", "B"):
        place(bare[v].root, 80, 0, 0)
    for v, x in (("A", -0.7), ("B", 0.7)):
        place(sets[v]["easel"].root, x, 0, 0)
    shot("par_atril_alto", UV3(0.5, 1.6, -3.6), UV3(0, 1.0, 0), 30, vis(sets["A"]["easel"], sets["B"]["easel"]) + labs)
    for v in ("A", "B"):
        place(sets[v]["easel"].root, 80, 0, 0)
    for v, x in (("A", -0.55), ("B", 0.55)):
        place(sets[v]["prev"].root, x, 0, 0)
    shot("par_vista_previa", UV3(0.3, 1.6, -2.4), UV3(0, 0.75, 0), 30, vis(sets["A"]["prev"], sets["B"]["prev"]) + labs)
    for v in ("A", "B"):
        place(sets[v]["prev"].root, 80, 0, 0)
    # botones y fichas de cerca (sobre el escritorio del sello de cada juego)
    for v in ("A", "B"):
        place(sets[v]["left"].root, 0, 0, 0)
        shot(f"lab_{v}_botones_fichas", UV3(0.25, 1.75, -0.95), UV3(0.0, 0.95, 0.05), 32, visible_of(sets[v]["left"]))
        place(sets[v]["left"].root, 80, 0, 0)
    print("LISTO")
