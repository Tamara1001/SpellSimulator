# Genera láminas de referencia (SVG) para modelar props inspirados en Witch Hat Atelier.
# Diseños propios, low-poly cartoon. Uso: python laminas.py <carpeta_salida>
import sys, os, math

OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)

BG, INK, TEAL, GOLD, CREAM, WOOD, DIM = "#f6efe0", "#2b3a55", "#3a9ca0", "#d9a441", "#fffaf0", "#9a6a43", "#8a8a8a"
W, H = 1600, 1000

def sheet(name, title, notes, body):
    notes_svg = "".join(
        f'<text x="40" y="{880 + i*26}" font-size="20" fill="{INK}">{n}</text>' for i, n in enumerate(notes))
    svg = f'''<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}" font-family="Segoe UI, Arial">
<rect width="{W}" height="{H}" fill="{BG}"/>
<text x="40" y="60" font-size="36" font-weight="bold" fill="{INK}">{title}</text>
<text x="{W-40}" y="60" font-size="18" fill="{DIM}" text-anchor="end">SpellSimulator · referencia de modelado · diseño propio inspirado en WHA</text>
<line x1="40" y1="80" x2="{W-40}" y2="80" stroke="{INK}" stroke-width="2"/>
{body}
<line x1="40" y1="850" x2="{W-40}" y2="850" stroke="{DIM}" stroke-width="1"/>
{notes_svg}
</svg>'''
    with open(os.path.join(OUT, name + ".svg"), "w", encoding="utf-8") as f:
        f.write(svg)

def label(x, y, t, size=22):
    return f'<text x="{x}" y="{y}" font-size="{size}" fill="{INK}" text-anchor="middle" font-weight="bold">{t}</text>'

def dim_h(x1, x2, y, t):
    return (f'<line x1="{x1}" y1="{y}" x2="{x2}" y2="{y}" stroke="{DIM}" stroke-width="1.5" marker-start="url(#a)" marker-end="url(#a)"/>'
            f'<line x1="{x1}" y1="{y-8}" x2="{x1}" y2="{y+8}" stroke="{DIM}"/><line x1="{x2}" y1="{y-8}" x2="{x2}" y2="{y+8}" stroke="{DIM}"/>'
            f'<text x="{(x1+x2)/2}" y="{y-6}" font-size="17" fill="{DIM}" text-anchor="middle">{t}</text>')

def dim_v(x, y1, y2, t):
    return (f'<line x1="{x}" y1="{y1}" x2="{x}" y2="{y2}" stroke="{DIM}" stroke-width="1.5"/>'
            f'<line x1="{x-8}" y1="{y1}" x2="{x+8}" y2="{y1}" stroke="{DIM}"/><line x1="{x-8}" y1="{y2}" x2="{x+8}" y2="{y2}" stroke="{DIM}"/>'
            f'<text x="{x-10}" y="{(y1+y2)/2}" font-size="17" fill="{DIM}" text-anchor="end">{t}</text>')

def sigil(cx, cy, r, color=INK, w=3, pts=6):
    """Círculo de glifo genérico: dos anillos, estrella y marcas."""
    s = f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="none" stroke="{color}" stroke-width="{w}"/>'
    s += f'<circle cx="{cx}" cy="{cy}" r="{r*0.8}" fill="none" stroke="{color}" stroke-width="{w*0.6}"/>'
    p = []
    for i in range(pts * 2):
        a = -math.pi / 2 + i * math.pi / pts
        rr = r * 0.78 if i % 2 == 0 else r * 0.35
        p.append(f"{cx + rr*math.cos(a):.1f},{cy + rr*math.sin(a):.1f}")
    s += f'<polygon points="{" ".join(p)}" fill="none" stroke="{color}" stroke-width="{w*0.7}"/>'
    for i in range(pts):
        a = i * 2 * math.pi / pts
        s += f'<circle cx="{cx + r*0.9*math.cos(a):.1f}" cy="{cy + r*0.9*math.sin(a):.1f}" r="{r*0.05:.1f}" fill="{color}"/>'
    return s

# ---------- 1. Baldosa con sello ----------
b = label(300, 130, "SUPERIOR")
b += f'<rect x="120" y="160" width="360" height="360" rx="14" fill="#cfc4ad" stroke="{INK}" stroke-width="4"/>'
b += f'<rect x="140" y="180" width="320" height="320" rx="8" fill="none" stroke="#a89a7d" stroke-width="3"/>'
b += sigil(300, 340, 120, "#6f6656", 4)
b += dim_h(120, 480, 560, "0.60 m")
b += label(800, 130, "LATERAL")
b += f'<path d="M620 330 L980 330 L970 370 L630 370 Z" fill="#cfc4ad" stroke="{INK}" stroke-width="4"/>'
b += f'<line x1="700" y1="330" x2="900" y2="330" stroke="#6f6656" stroke-width="6"/>'
b += dim_v(1000, 330, 370, "") + f'<text x="1010" y="356" font-size="17" fill="{DIM}">0.08 m (bisel 1 cm)</text>'
b += f'<text x="800" y="420" font-size="18" fill="{INK}" text-anchor="middle">el sello va hundido 5 mm (surco = sub-malla aparte)</text>'
b += label(1320, 130, "PISADA (emisivo)")
b += f'<rect x="1140" y="160" width="360" height="360" rx="14" fill="#d8ccb2" stroke="{INK}" stroke-width="4"/>'
b += f'<circle cx="1320" cy="340" r="150" fill="{GOLD}" opacity="0.25"/>'
b += sigil(1320, 340, 120, GOLD, 6)
b += f'<text x="1320" y="580" font-size="18" fill="{INK}" text-anchor="middle">surco emite dorado; fade-out 1.5 s</text>'
sheet("01_baldosa_sello", "Baldosa con sello (se ilumina al pisar)", [
    "Polígonos: ~150 tris. Material 1: piedra (vertex color o textura 64 px). Material 2: surco del sello con emisión controlada por script.",
    "Variantes: 3 sellos distintos (estrella 6, estrella 5, espiral) para no repetir. Pivot: centro de la cara superior.",
    "Uso: camino de la pradera a la torre; trigger por baldosa, sin Update (corrutina de fade al salir)."], b)

# ---------- 2. Farol de papel ----------
def lantern(cx, top, w, side=False):
    s = f'<path d="M{cx-12} {top} q12 -40 24 0" fill="none" stroke="{INK}" stroke-width="5"/>'  # gancho
    s += f'<polygon points="{cx-w*0.35},{top+10} {cx+w*0.35},{top+10} {cx+w*0.55},{top+50} {cx-w*0.55},{top+50}" fill="{INK}"/>'  # techo
    s += f'<rect x="{cx-w*0.5}" y="{top+50}" width="{w}" height="200" fill="#fff4c9" stroke="{INK}" stroke-width="5"/>'
    s += f'<line x1="{cx}" y1="{top+50}" x2="{cx}" y2="{top+250}" stroke="{INK}" stroke-width="4"/>' if not side else ""
    s += f'<rect x="{cx-w*0.58}" y="{top+250}" width="{w*1.16}" height="22" fill="{INK}"/>'
    s += f'<rect x="{cx-w*0.3}" y="{top+272}" width="{w*0.6}" height="14" fill="{INK}"/>'
    return s
b = label(260, 130, "FRENTE")
b += lantern(260, 200, 180)
b += f'<rect x="205" y="232" width="110" height="10" fill="{GOLD}" stroke="{INK}" stroke-width="2"/>'
b += f'<text x="260" y="225" font-size="16" fill="{INK}" text-anchor="middle">ranura</text>'
b += dim_h(170, 350, 540, "0.25 m") + dim_v(140, 200, 486, "0.40 m")
b += label(640, 130, "LATERAL")
b += lantern(640, 200, 180, side=True)
b += f'<rect x="560" y="250" width="14" height="140" fill="{GOLD}" stroke="{INK}" stroke-width="2"/>'
b += f'<text x="640" y="540" font-size="17" fill="{INK}" text-anchor="middle">papel encastrado detrás del vidrio frontal</text>'
b += label(1000, 130, "PAPEL (0.10 × 0.14)")
b += f'<rect x="920" y="170" width="160" height="224" fill="{CREAM}" stroke="{INK}" stroke-width="3"/>'
b += sigil(1000, 282, 60, "#c0392b", 3, 5)
b += f'<text x="1000" y="430" font-size="17" fill="{INK}" text-anchor="middle">el glifo dibujado decide el efecto</text>'
b += label(1340, 130, "ENCENDIDO / EN POSTE")
b += f'<rect x="1335" y="420" width="12" height="400" fill="{WOOD}"/><path d="M1341 420 L1341 360 L1400 360" fill="none" stroke="{INK}" stroke-width="6"/>'
b += f'<circle cx="1400" cy="520" r="120" fill="{GOLD}" opacity="0.25"/>'
b += lantern(1400, 400, 120)
b += f'<text x="1250" y="830" font-size="17" fill="{DIM}">poste 2.2 m (opcional)</text>'
sheet("02_farol_papel", "Farol de papel (se mete un papel con glifo y se prende)", [
    "~400 tris. Marco metálico oscuro + 4 vidrios (material semitransparente cálido). El papel es un quad aparte que se intercambia.",
    "Encendido: Point Light (baked off) + emisivo de los vidrios. Glifo de luz = luz blanca; fuego = naranja con flicker; agua = azul tenue.",
    "Reutiliza el papel dibujado y los sellos que ya existen. Pivot: el gancho, para colgarlo o ponerlo en un poste."], b)

# ---------- 3. Gusano pincel (diseño propio) ----------
def worm_side(x0, y0):
    s = ""
    for i, r in enumerate([34, 40, 44, 44, 40, 34]):
        cx = x0 + i * 62
        s += f'<circle cx="{cx}" cy="{y0 - r}" r="{r}" fill="{CREAM}" stroke="{INK}" stroke-width="4"/>'
        s += f'<rect x="{cx-6}" y="{y0-4}" width="12" height="14" rx="5" fill="{INK}"/>'
    hx = x0 + 6 * 62 + 10
    s += f'<circle cx="{hx}" cy="{y0-50}" r="46" fill="{CREAM}" stroke="{INK}" stroke-width="4"/>'
    s += f'<circle cx="{hx+18}" cy="{y0-58}" r="6" fill="{INK}"/>'
    s += f'<path d="M{hx+10} {y0-92} q30 -60 70 -50 q-20 10 -30 40 q30 -10 45 5 q-30 5 -45 25 Z" fill="{TEAL}" stroke="{INK}" stroke-width="3"/>'
    s += f'<text x="{hx+90}" y="{y0-150}" font-size="16" fill="{INK}">mechón-pincel: toma el color de la tinta</text>'
    return s
b = label(420, 130, "LATERAL")
b += worm_side(140, 420)
b += dim_h(106, 690, 470, "0.25 m (cabeza incluida)")
b += label(1050, 130, "FRENTE")
b += f'<circle cx="1050" cy="330" r="80" fill="{CREAM}" stroke="{INK}" stroke-width="4"/>'
b += f'<circle cx="1022" cy="320" r="8" fill="{INK}"/><circle cx="1078" cy="320" r="8" fill="{INK}"/>'
b += f'<path d="M1040 352 q10 8 20 0" stroke="{INK}" stroke-width="3" fill="none"/>'
b += f'<path d="M1020 255 q30 -90 60 0 Z" fill="{TEAL}" stroke="{INK}" stroke-width="3"/>'
b += label(1400, 130, "SUPERIOR")
for i in range(6):
    b += f'<ellipse cx="1400" cy="{600 - i*55}" rx="{38 + (i in (2,3))*6}" ry="30" fill="{CREAM}" stroke="{INK}" stroke-width="3"/>'
b += f'<circle cx="1400" cy="250" r="40" fill="{CREAM}" stroke="{INK}" stroke-width="3"/><ellipse cx="1400" cy="225" rx="16" ry="30" fill="{TEAL}" stroke="{INK}" stroke-width="2"/>'
b += f'<text x="420" y="600" font-size="18" fill="{INK}" text-anchor="middle">pelaje: cada segmento = esfera low-poly (12×8) con normales suaves</text>'
b += f'<text x="420" y="630" font-size="18" fill="{INK}" text-anchor="middle">o shell-fur simple en el shader; sin pelo real (VR)</text>'
sheet("03_gusano_pincel", "Gusano pincel (criatura mascota, diseño propio)", [
    "~1.2k tris. Esqueleto: 7 huesos en cadena (cabeza + 6 segmentos) para ondular; animación procedural por seno en el script, sin clips.",
    "Mechón-pincel en la cabeza con material propio: su color = tinta que tenga el jugador. Patitas: cápsulas negras, 1 por segmento.",
    "Comportamiento: duerme en una mesa del taller; si te acercás con tinta, te sigue un rato. Evitar copiar la silueta exacta del manga."], b)

# ---------- 4. Pluma-varita de tinta ----------
b = label(800, 130, "LATERAL (escala 1:0.4 aprox.)")
y = 330
b += f'<path d="M200 {y} L300 {y-12} L300 {y+12} Z" fill="#c9c9c9" stroke="{INK}" stroke-width="3"/>'  # plumín
b += f'<line x1="210" y1="{y}" x2="290" y2="{y}" stroke="{INK}" stroke-width="2"/>'
b += f'<rect x="300" y="{y-18}" width="40" height="36" fill="{GOLD}" stroke="{INK}" stroke-width="3"/>'  # virola
b += f'<path d="M340 {y-16} L1100 {y-11} L1100 {y+11} L340 {y+16} Z" fill="{WOOD}" stroke="{INK}" stroke-width="3"/>'  # cuerpo
b += f'<rect x="1100" y="{y-15}" width="30" height="30" fill="{GOLD}" stroke="{INK}" stroke-width="3"/>'
b += f'<circle cx="1200" cy="{y}" r="70" fill="#9fd3e0" fill-opacity="0.6" stroke="{INK}" stroke-width="4"/>'  # esfera
b += f'<circle cx="1200" cy="{y+20}" r="45" fill="{INK}" opacity="0.85"/><circle cx="1175" cy="{y-30}" r="12" fill="#fff"/>'
b += f'<text x="1200" y="{y+120}" font-size="18" fill="{INK}" text-anchor="middle">esfera de vidrio con tinta (líquido = sub-malla)</text>'
b += dim_h(200, 1270, 520, "0.32 m total")
b += f'<text x="250" y="{y+70}" font-size="17" fill="{INK}" text-anchor="middle">plumín metálico</text>'
b += label(400, 640, "SECCIÓN")
b += f'<polygon points="400,690 420,700 425,720 410,735 390,735 375,720 380,700" fill="{WOOD}" stroke="{INK}" stroke-width="3"/>'
b += f'<text x="520" y="720" font-size="17" fill="{INK}">cuerpo octogonal (8 lados), afinado hacia el plumín</text>'
sheet("04_pluma_varita", "Pluma-varita con esfera de tinta (easter egg)", [
    "~600 tris. Encaja como sexta plantilla en ToolModels (mismo pivot y escala que Pen) o como decoración en la casita.",
    "Materiales: madera, metal dorado, vidrio (transparente URP), tinta (color del jugador, opcional). Proporciones propias, no calco del manga.",
    "Sugerencia de trazo: grosor fino, como la pluma fina actual, para que no rompa el balance de BrushRules."], b)

# ---------- 5. Libro ilustrado ----------
b = label(330, 130, "TAPA (cerrado)")
b += f'<rect x="180" y="160" width="300" height="400" rx="8" fill="#5a7fa8" stroke="{INK}" stroke-width="5"/>'
b += f'<rect x="200" y="180" width="260" height="360" rx="4" fill="none" stroke="{GOLD}" stroke-width="3"/>'
b += f'<path d="M330 230 L380 380 L280 380 Z" fill="{GOLD}"/><ellipse cx="330" cy="382" rx="80" ry="14" fill="{GOLD}"/>'
for (sx, sy) in [(250, 260), (410, 250), (270, 460), (400, 470)]:
    b += f'<circle cx="{sx}" cy="{sy}" r="6" fill="{GOLD}"/>'
b += f'<rect x="300" y="560" width="14" height="70" fill="#c0392b"/>'
b += dim_h(180, 480, 680, "0.22 m") + dim_v(160, 160, 560, "0.28 m")
b += label(1050, 130, "ABIERTO (lámina interior)")
b += f'<path d="M700 200 Q850 180 1050 210 Q1250 180 1400 200 L1400 560 Q1250 540 1050 570 Q850 540 700 560 Z" fill="{CREAM}" stroke="{INK}" stroke-width="4"/>'
b += f'<line x1="1050" y1="210" x2="1050" y2="570" stroke="{INK}" stroke-width="3"/>'
b += sigil(875, 380, 110, TEAL, 3)
b += f'<path d="M1120 500 Q1200 330 1330 300" stroke="{INK}" stroke-width="3" fill="none"/><path d="M1300 280 l40 15 -35 25" fill="{INK}"/>'
b += f'<text x="1225" y="540" font-size="17" fill="{INK}" text-anchor="middle">ilustración: bruja dibujando (silueta propia)</text>'
b += f'<text x="1050" y="620" font-size="17" fill="{INK}" text-anchor="middle">grosor 0.04 m · canto con "tejido" en la textura</text>'
sheet("05_libro_ilustrado", "Libro de ilustraciones de la infancia (easter egg)", [
    "Cerrado ~100 tris; abierto ~300 (dos tapas + bloque de páginas curvado). Texturas pintadas a mano 256 px: tapa e interior.",
    "Interactivo como los libros actuales del grimorio: al abrirlo muestra una página con un dibujo y una frase propia (sin texto del manga).",
    "Junto con la pluma-varita: mesita de la casita, al lado de una ventana."], b)

# ---------- 6. Portal ventana ----------
def arch_frame(cx, base, w, h, fill_in):
    r = w / 2
    s = f'<path d="M{cx-r-30} {base} L{cx-r-30} {base-h+r} A{r+30} {r+30} 0 0 1 {cx+r+30} {base-h+r} L{cx+r+30} {base} Z" fill="{WOOD}" stroke="{INK}" stroke-width="5"/>'
    s += f'<path d="M{cx-r} {base} L{cx-r} {base-h+r} A{r} {r} 0 0 1 {cx+r} {base-h+r} L{cx+r} {base} Z" fill="{fill_in}" stroke="{INK}" stroke-width="4"/>'
    for i in range(7):
        a = math.pi + i * math.pi / 6
        s += f'<circle cx="{cx + (r+15)*math.cos(a):.1f}" cy="{base-h+r + (r+15)*math.sin(a):.1f}" r="6" fill="{GOLD}"/>'
    return s
b = label(380, 130, "FRENTE")
b += arch_frame(380, 760, 240, 560, "url(#sky)")
b += f'<rect x="230" y="760" width="300" height="30" fill="{INK}"/>'
b += f'<path d="M260 700 L330 640 L380 680 L450 620 L500 700 Z" fill="#6fa86a" opacity="0.8"/>'
b += f'<text x="380" y="400" font-size="17" fill="{INK}" text-anchor="middle">RenderTexture del destino</text>'
b += dim_h(230, 530, 820, "1.20 m (exterior)") + dim_v(200, 200, 790, "2.0 m")
b += label(820, 130, "LATERAL")
b += f'<rect x="800" y="200" width="40" height="560" rx="18" fill="{WOOD}" stroke="{INK}" stroke-width="4"/>'
b += f'<rect x="740" y="760" width="160" height="30" fill="{INK}"/>'
b += f'<text x="820" y="830" font-size="17" fill="{INK}" text-anchor="middle">marco 0.12 m · base 0.6 m</text>'
b += label(1260, 130, "DETALLE TALLADO")
b += f'<rect x="1080" y="180" width="360" height="300" fill="{WOOD}" stroke="{INK}" stroke-width="4"/>'
b += sigil(1180, 330, 70, GOLD, 3) + sigil(1340, 330, 70, GOLD, 3, 5)
b += f'<text x="1260" y="520" font-size="17" fill="{INK}" text-anchor="middle">glifos tallados en el marco = emisivo suave</text>'
b += f'<text x="1260" y="548" font-size="17" fill="{INK}" text-anchor="middle">al cruzar: ondas en la superficie (shader)</text>'
sheet("06_portal_ventana", "Portal «ventana» (muestra el otro lado)", [
    "~800 tris. Marco con arco de medio punto, sin parteluces (que se vea limpio el destino). Superficie interior = quad con material de portal.",
    "Técnica: cámara en el destino que copia la pose relativa del jugador → RenderTexture 512 px (VR: 384 px, actualiza solo si está visible).",
    "Reemplaza la malla de los portales actuales; la lógica de teletransporte existente no cambia."], b.replace('url(#sky)', '#bfe3f2'))

# ---------- 7. Espejo ----------
b = label(420, 130, "FRENTE")
b += f'<rect x="300" y="740" width="16" height="80" fill="{WOOD}"/><rect x="524" y="740" width="16" height="80" fill="{WOOD}"/>'
b += f'<rect x="270" y="810" width="300" height="18" fill="{INK}"/>'
b += f'<rect x="300" y="420" width="12" height="320" fill="{WOOD}"/><rect x="528" y="420" width="12" height="320" fill="{WOOD}"/>'
b += f'<ellipse cx="420" cy="460" rx="130" ry="300" fill="{WOOD}" stroke="{INK}" stroke-width="5"/>'
b += f'<ellipse cx="420" cy="460" rx="105" ry="272" fill="#d6ecf2" stroke="{INK}" stroke-width="3"/>'
b += f'<path d="M360 300 L400 260" stroke="#fff" stroke-width="10" stroke-linecap="round"/>'
b += sigil(420, 175, 30, GOLD, 2, 5)
b += dim_h(290, 550, 860, "0.70 m") + dim_v(240, 140, 828, "1.80 m")
b += label(1000, 130, "LATERAL (gira en el eje)")
b += f'<rect x="990" y="420" width="12" height="400" fill="{WOOD}"/><rect x="900" y="810" width="200" height="18" fill="{INK}"/>'
b += f'<ellipse cx="996" cy="460" rx="18" ry="300" fill="{WOOD}" stroke="{INK}" stroke-width="4"/><circle cx="996" cy="460" r="10" fill="{GOLD}" stroke="{INK}"/>'
b += label(1360, 130, "TÉCNICA")
b += f'<text x="1360" y="200" font-size="18" fill="{INK}" text-anchor="middle">cámara reflejada (planar reflection)</text>'
b += f'<text x="1360" y="230" font-size="18" fill="{INK}" text-anchor="middle">→ RenderTexture en el vidrio</text>'
b += f'<text x="1360" y="280" font-size="18" fill="{INK}" text-anchor="middle">misma clase que el portal:</text>'
b += f'<text x="1360" y="310" font-size="18" fill="{INK}" text-anchor="middle">portal = cámara trasladada</text>'
b += f'<text x="1360" y="340" font-size="18" fill="{INK}" text-anchor="middle">espejo = cámara reflejada</text>'
sheet("07_espejo", "Espejo de pie (para ver el modelo del jugador)", [
    "~500 tris. Marco ovalado de madera con un sello pequeño arriba; pivote en el eje para inclinarlo. Vidrio = quad con material de reflejo.",
    "Requiere que el cuerpo del jugador sea visible para la cámara del espejo (capa propia, oculta para la cámara principal en primera persona).",
    "Ubicación sugerida: dormitorio o entrada de la torre. En VR comparte presupuesto con los portales: máximo 1 RenderTexture activa a la vez."], b)

print("ok", len(os.listdir(OUT)))
