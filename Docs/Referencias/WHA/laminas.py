# Genera láminas de referencia (SVG) para modelar props basados en Witch Hat Atelier (rasgos tomados de imágenes de la serie, redibujados).
# Low-poly cartoon. Uso: python laminas.py <carpeta_salida>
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
<text x="{W-40}" y="60" font-size="18" fill="{DIM}" text-anchor="end">SpellSimulator · referencia de modelado · basado en Witch Hat Atelier</text>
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

def floatglow_seal(cx, cy, r, color=INK, w=3):
    """Sello del camino de piedras / farol flotante (Floatglow Lamp, de Olruggio):
    sigilo de luz al centro (cuadrado con rombo y cruz), columnas (T) en los
    4 puntos cardinales y signos de flotar (ondas dobles) entre ellas."""
    s = f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="none" stroke="{color}" stroke-width="{w}"/>'
    q = r * 0.16
    s += f'<rect x="{cx-q}" y="{cy-q}" width="{2*q}" height="{2*q}" fill="none" stroke="{color}" stroke-width="{w}"/>'
    s += f'<polygon points="{cx},{cy-q*1.5} {cx+q*1.5},{cy} {cx},{cy+q*1.5} {cx-q*1.5},{cy}" fill="none" stroke="{color}" stroke-width="{w}"/>'
    s += f'<line x1="{cx-q*2.3}" y1="{cy}" x2="{cx+q*2.3}" y2="{cy}" stroke="{color}" stroke-width="{w}"/>'
    s += f'<line x1="{cx}" y1="{cy-q*2.3}" x2="{cx}" y2="{cy+q*2.3}" stroke="{color}" stroke-width="{w}"/>'
    for i in range(4):  # columnas (T) apuntando al centro
        a = i * math.pi / 2
        ox, oy = cx + r * 0.72 * math.cos(a), cy + r * 0.72 * math.sin(a)
        ix, iy = cx + r * 0.55 * math.cos(a), cy + r * 0.55 * math.sin(a)
        px, py = -math.sin(a) * r * 0.1, math.cos(a) * r * 0.1
        s += f'<line x1="{ox:.1f}" y1="{oy:.1f}" x2="{ix:.1f}" y2="{iy:.1f}" stroke="{color}" stroke-width="{w}"/>'
        s += f'<line x1="{ox-px:.1f}" y1="{oy-py:.1f}" x2="{ox+px:.1f}" y2="{oy+py:.1f}" stroke="{color}" stroke-width="{w}"/>'
    for i in range(4):  # flotar: dos ondas
        a = math.pi / 4 + i * math.pi / 2
        for k in (-1, 1):
            bx = cx + r * 0.65 * math.cos(a) + k * r * 0.05 * math.sin(a)
            by = cy + r * 0.65 * math.sin(a) - k * r * 0.05 * math.cos(a)
            dx, dy = math.cos(a) * r * 0.12, math.sin(a) * r * 0.12
            nx, ny = -math.sin(a) * r * 0.05, math.cos(a) * r * 0.05
            s += (f'<path d="M{bx-dx:.1f} {by-dy:.1f} q{dx/2+nx:.1f} {dy/2+ny:.1f} {dx:.1f} {dy:.1f} '
                  f't{dx:.1f} {dy:.1f}" fill="none" stroke="{color}" stroke-width="{w*0.8}"/>')
    return s

def braid_ring(cx, cy, r, band, color=INK, n=48):
    """Anillo trenzado del Windowway: dos círculos y chevrones entre ellos."""
    s = f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="none" stroke="{color}" stroke-width="3"/>'
    s += f'<circle cx="{cx}" cy="{cy}" r="{r-band}" fill="none" stroke="{color}" stroke-width="3"/>'
    for i in range(n):
        a0, a1 = i * 2 * math.pi / n, (i + 0.5) * 2 * math.pi / n
        r0, r1 = r - band * 0.15, r - band * 0.85
        s += (f'<polyline points="{cx+r0*math.cos(a0):.1f},{cy+r0*math.sin(a0):.1f} '
              f'{cx+(r0+r1)/2*math.cos(a1):.1f},{cy+(r0+r1)/2*math.sin(a1):.1f} '
              f'{cx+r1*math.cos(a0):.1f},{cy+r1*math.sin(a0):.1f}" fill="none" stroke="{color}" stroke-width="2.5"/>')
    return s

STONE, STONE_D, SILVER, LEATHER = "#b9b2a3", "#8d8676", "#c9ccd1", "#7a3b2e"

# ---------- 1. Glowstone Path (baldosa que se ilumina) ----------
b = label(300, 130, "SUPERIOR")
b += f'<rect x="120" y="160" width="360" height="360" rx="18" fill="{STONE}" stroke="{INK}" stroke-width="4"/>'
b += f'<circle cx="300" cy="340" r="140" fill="{STONE_D}" stroke="{INK}" stroke-width="3"/>'
b += f'<circle cx="300" cy="340" r="128" fill="#d9d3c4" stroke="{INK}" stroke-width="3"/>'
b += floatglow_seal(300, 340, 110, "#6f6656", 3)
b += dim_h(120, 480, 560, "0.60 m") + f'<text x="300" y="600" font-size="17" fill="{DIM}" text-anchor="middle">disco Ø 0.46 m</text>'
b += label(800, 130, "CORTE LATERAL (dos capas)")
b += f'<path d="M620 360 L620 420 L980 420 L980 360 L940 360 L940 340 L660 340 L660 360 Z" fill="{STONE}" stroke="{INK}" stroke-width="4"/>'
b += f'<rect x="672" y="318" width="256" height="34" rx="6" fill="#d9d3c4" stroke="{INK}" stroke-width="4"/>'
b += f'<text x="800" y="300" font-size="17" fill="{INK}" text-anchor="middle">disco superior (lleva el sello)</text>'
b += f'<text x="800" y="455" font-size="17" fill="{INK}" text-anchor="middle">base cuadrada con hueco redondo</text>'
b += f'<text x="800" y="395" font-size="16" fill="{GOLD}" text-anchor="middle">al pisar, el disco baja ~1 cm</text>'
b += f'<text x="800" y="500" font-size="16" fill="{DIM}" text-anchor="middle">En la serie: dos capas de piedra; el peso las junta</text>'
b += f'<text x="800" y="522" font-size="16" fill="{DIM}" text-anchor="middle">y eso activa el sello que ilumina la piedra.</text>'
b += label(1320, 130, "PISADA (encendida)")
b += f'<rect x="1140" y="160" width="360" height="360" rx="18" fill="#c9b98f" stroke="{INK}" stroke-width="4"/>'
b += f'<circle cx="1320" cy="340" r="175" fill="{GOLD}" opacity="0.35"/>'
b += f'<circle cx="1320" cy="340" r="128" fill="#ffe8a3" stroke="{INK}" stroke-width="3"/>'
b += floatglow_seal(1320, 340, 110, "#c07a10", 4)
for (sx, sy) in [(1180, 200), (1460, 230), (1200, 480), (1470, 470), (1320, 175)]:
    b += f'<circle cx="{sx}" cy="{sy}" r="5" fill="{GOLD}"/>'
b += f'<text x="1320" y="580" font-size="17" fill="{INK}" text-anchor="middle">luz dorada cálida + chispas; fade 1.5 s</text>'
sheet("01_baldosa_sello", "Camino de piedras luminosas (Glowstone Path)", [
    "~250 tris. Base de piedra gris cálida + disco claro encajado; el sello va hundido en el disco (sub-malla con emisión).",
    "Sello: el de Olruggio (Floatglow Lamp): luz al centro, 4 columnas (T) y 4 signos de flotar (ondas). Mismo sello que el farol.",
    "En el anime el camino es de piedras oscuras que se encienden doradas bajo los pies. Trigger por baldosa; el disco baja con un tween corto."], b)

# ---------- 2. Floatglow Lamp (farol con sello) ----------
b = label(300, 130, "SELLO CON TAPA (frente)")
b += f'<circle cx="300" cy="330" r="130" fill="#ece6d8" stroke="{INK}" stroke-width="5"/>'
b += floatglow_seal(300, 330, 105, "#6f6656", 3)
b += f'<rect x="420" y="320" width="26" height="20" rx="4" fill="{WOOD}" stroke="{INK}" stroke-width="3"/>'
b += dim_h(170, 430, 500, "Ø 0.12 m")
b += label(700, 130, "TAPA ABIERTA (lateral)")
b += f'<rect x="580" y="320" width="240" height="22" rx="8" fill="#ece6d8" stroke="{INK}" stroke-width="4"/>'
b += f'<g transform="rotate(-60 820 331)"><rect x="820" y="320" width="240" height="22" rx="8" fill="{WOOD}" stroke="{INK}" stroke-width="4"/></g>'
b += f'<circle cx="820" cy="331" r="8" fill="{GOLD}" stroke="{INK}" stroke-width="2"/>'
b += f'<text x="700" y="380" font-size="17" fill="{INK}" text-anchor="middle">disco de cerámica clara · tapa de madera con bisagra</text>'
b += f'<text x="700" y="405" font-size="17" fill="{INK}" text-anchor="middle">tapa cerrada = apagado · abierta = se enciende</text>'
b += label(1250, 130, "EN SU SOPORTE (encendido)")
b += f'<circle cx="1250" cy="330" r="110" fill="{GOLD}" opacity="0.3"/>'
b += f'<circle cx="1250" cy="330" r="45" fill="#fff4c9" stroke="{GOLD}" stroke-width="4"/>'
b += f'<text x="1250" y="250" font-size="16" fill="{INK}" text-anchor="middle">luz que flota sobre el sello</text>'
b += f'<ellipse cx="1250" cy="560" rx="110" ry="22" fill="{GOLD}" stroke="{INK}" stroke-width="4"/>'
b += f'<ellipse cx="1250" cy="552" rx="70" ry="12" fill="#ece6d8" stroke="{INK}" stroke-width="3"/>'
b += f'<path d="M1240 582 L1240 640 L1210 660 L1290 660 L1260 640 L1260 582 Z" fill="{GOLD}" stroke="{INK}" stroke-width="3"/>'
b += f'<path d="M1360 560 q60 0 50 -50 q-5 -25 -25 -20" fill="none" stroke="{INK}" stroke-width="8"/>'
b += f'<text x="1250" y="700" font-size="17" fill="{INK}" text-anchor="middle">platito con asa (tipo palmatoria) de bronce</text>'
b += f'<text x="1250" y="725" font-size="17" fill="{INK}" text-anchor="middle">el sello se apoya en el plato</text>'
sheet("02_farol_papel", "Farol flotante (Floatglow Lamp)", [
    "Sello ~120 tris + tapa ~60 + soporte ~300. El sello es un disco suelto: se agarra, se abre la tapa y se apoya en el soporte.",
    "En el juego: el jugador puede dibujar su propio sello de luz en papel y meterlo en el soporte (reutiliza papel dibujado y sellos).",
    "Luz: Point Light + esfera emisiva que flota y sube/baja despacio. Variante colgante: el mismo sello dentro de un globo de vidrio."], b)

# ---------- 3. Gusano pincel (Brushbuddy) ----------
b = label(420, 130, "LATERAL")
b += f'<path d="M130 455 C 130 410 170 395 220 395 L 430 395 C 470 395 470 330 470 280 C 470 200 560 200 565 280 L 570 430 C 570 480 540 500 480 500 L 220 500 C 170 500 130 490 130 455 Z" fill="{CREAM}" stroke="{INK}" stroke-width="5"/>'
b += f'<circle cx="540" cy="255" r="11" fill="{INK}"/><circle cx="544" cy="251" r="3.5" fill="#fff"/>'
b += f'<text x="420" y="560" font-size="17" fill="{INK}" text-anchor="middle">un solo tubo: cabeza-cuello erguido + cola larga apoyada</text>'
b += dim_v(620, 210, 500, "") + f'<text x="630" y="360" font-size="17" fill="{DIM}">~0.12 m</text>'
b += label(1000, 130, "FRENTE")
b += f'<path d="M940 500 L940 280 C 940 190 1060 190 1060 280 L1060 500 Z" fill="{CREAM}" stroke="{INK}" stroke-width="5"/>'
b += f'<circle cx="975" cy="270" r="13" fill="{INK}"/><circle cx="979" cy="265" r="4" fill="#fff"/>'
b += f'<circle cx="1025" cy="270" r="13" fill="{INK}"/><circle cx="1029" cy="265" r="4" fill="#fff"/>'
b += f'<text x="1000" y="560" font-size="17" fill="{INK}" text-anchor="middle">ojos negros redondos, juntos y altos; sin boca</text>'
b += label(1370, 130, "SUPERIOR (cola en anillo)")
b += f'<circle cx="1370" cy="360" r="140" fill="none" stroke="{INK}" stroke-width="62"/>'
b += f'<circle cx="1370" cy="360" r="140" fill="none" stroke="{CREAM}" stroke-width="54"/>'
b += f'<circle cx="1370" cy="220" r="40" fill="{CREAM}" stroke="{INK}" stroke-width="4"/>'
b += f'<text x="1370" y="560" font-size="17" fill="{INK}" text-anchor="middle">la cola rodea el cuerpo (pose de reposo)</text>'
b += dim_h(1230, 1510, 600, "~0.30 m de diámetro")
sheet("03_gusano_pincel", "Gusano pincel (Brushbuddy)", [
    "~800 tris. Un solo tubo (curva + bevel en Blender, luego convertir a malla), más grueso en la cabeza y afinado en la cola. Blanco crema, apenas peludo.",
    "Esqueleto de 8 huesos en cadena; animación procedural (ondulación por seno, la cabeza mira al jugador). Le atrae el olor de la tinta.",
    "Poses: enroscado durmiendo en una mesa del taller, y erguido mirando. Pelaje: shader con ruido suave, nada de pelo real (VR)."], b)

# ---------- 4. Pluma de Coco ----------
y = 330
b = label(800, 130, "LATERAL (escala aprox. 1:0.45)")
b += f'<path d="M170 {y} L215 {y-10} L215 {y+10} Z" fill="{GOLD}" stroke="{INK}" stroke-width="3"/>'  # punta trasera
b += f'<rect x="215" y="{y-13}" width="18" height="26" fill="{GOLD}" stroke="{INK}" stroke-width="3"/>'
b += f'<path d="M233 {y-12} L560 {y-15} L560 {y+15} L233 {y+12} Z" fill="{TEAL}" stroke="{INK}" stroke-width="3"/>'  # mango
for dx in (290, 360, 430, 500):
    b += f'<polygon points="{dx},{y-9} {dx+9},{y} {dx},{y+9} {dx-9},{y}" fill="{GOLD}" stroke="{INK}" stroke-width="1.5"/>'
b += f'<rect x="560" y="{y-19}" width="24" height="38" fill="{GOLD}" stroke="{INK}" stroke-width="3"/>'
b += f'<path d="M584 {y} C 700 {y-75} 950 {y-70} 1140 {y} C 950 {y+70} 700 {y+75} 584 {y} Z" fill="{CREAM}" stroke="{INK}" stroke-width="4"/>'  # huso blanco
b += f'<path d="M600 {y} C 710 {y-55} 940 {y-52} 1120 {y}" fill="none" stroke="{TEAL}" stroke-width="2"/>'
b += f'<path d="M600 {y} C 710 {y+55} 940 {y+52} 1120 {y}" fill="none" stroke="{TEAL}" stroke-width="2"/>'
s4 = []
for i in range(8):
    a = -math.pi/2 + i*math.pi/4
    rr = 38 if i % 2 == 0 else 12
    s4.append(f"{830 + rr*math.cos(a):.1f},{y + rr*math.sin(a):.1f}")
b += f'<polygon points="{" ".join(s4)}" fill="{GOLD}" stroke="{INK}" stroke-width="2"/>'
b += f'<polygon points="960,{y-12} 972,{y} 960,{y+12} 948,{y}" fill="{GOLD}" stroke="{INK}" stroke-width="2"/>'
b += f'<path d="M1140 {y} L1180 {y-10} L1180 {y+10} Z" fill="{GOLD}" stroke="{INK}" stroke-width="3"/>'
b += f'<path d="M1180 {y-9} L1290 {y} L1180 {y+9} Z" fill="{SILVER}" stroke="{INK}" stroke-width="3"/>'  # plumín
b += f'<line x1="1185" y1="{y}" x2="1270" y2="{y}" stroke="{INK}" stroke-width="1.5"/>'
b += dim_h(170, 1290, 470, "~0.30 m")
for (tx, t) in [(190, "remate dorado"), (400, "mango verde azulado con rombos dorados"), (860, "cuerpo blanco en huso, estrella dorada de 4 puntas"), (1235, "plumín de acero")]:
    b += f'<text x="{tx}" y="{y-95 if tx in (400, 1235) else y+105}" font-size="16" fill="{INK}" text-anchor="middle">{t}</text>'
b += label(330, 620, "SECCIONES")
b += f'<circle cx="250" cy="700" r="15" fill="{TEAL}" stroke="{INK}" stroke-width="3"/><text x="250" y="745" font-size="15" fill="{INK}" text-anchor="middle">mango (8 lados)</text>'
b += f'<ellipse cx="420" cy="700" rx="60" ry="55" fill="{CREAM}" stroke="{INK}" stroke-width="3"/><text x="420" y="780" font-size="15" fill="{INK}" text-anchor="middle">huso (12 lados)</text>'
sheet("04_pluma_varita", "Pluma de Coco (de aprendiz)", [
    "~700 tris. Torno: se modela como un perfil girado (Screw/Spin en Blender) + estrella y rombos como decals o geometría plana.",
    "Colores: blanco crema, verde azulado (#3a9ca0) y dorado. Plumín de acero con la ranura central.",
    "Encaja como plantilla de ToolModels (mismo pivot que Pen: la punta del plumín). Trazo fino, como la pluma fina actual."], b)

# ---------- 5. Rincón de Coco: varita de tinta + libro ilustrado ----------
y = 260
b = label(560, 130, "VARITA DE TINTA (la que le dio la bruja enmascarada)")
b += f'<circle cx="190" cy="{y}" r="48" fill="#3b2a4a" stroke="{INK}" stroke-width="4"/><circle cx="175" cy="{y-18}" r="10" fill="#fff" opacity="0.8"/>'
b += f'<rect x="236" y="{y-16}" width="22" height="32" fill="{GOLD}" stroke="{INK}" stroke-width="3"/>'
b += f'<path d="M258 {y-20} L860 {y-8} L860 {y+8} L258 {y+20} Z" fill="#d6b27c" stroke="{INK}" stroke-width="3"/>'
b += f'<rect x="860" y="{y-10}" width="40" height="20" fill="{SILVER}" stroke="{INK}" stroke-width="3"/>'
b += f'<path d="M900 {y-8} L970 {y} L900 {y+8} Z" fill="{SILVER}" stroke="{INK}" stroke-width="3"/>'
b += dim_h(142, 970, 390, "~0.28 m")
b += f'<text x="190" y="{y+80}" font-size="16" fill="{INK}" text-anchor="middle">esfera de tinta oscura (vidrio)</text>'
b += f'<text x="560" y="{y+45}" font-size="16" fill="{INK}" text-anchor="middle">palo de madera clara que se afina hacia la punta</text>'
b += label(1300, 130, "LIBRO ILUSTRADO (tapa)")
b += f'<rect x="1170" y="160" width="260" height="330" rx="10" fill="{LEATHER}" stroke="{INK}" stroke-width="5"/>'
b += f'<rect x="1170" y="160" width="26" height="330" fill="#5e2c22"/>'
b += f'<rect x="1255" y="270" width="110" height="110" rx="6" fill="{GOLD}" stroke="{INK}" stroke-width="3"/>'
b += f'<rect x="1270" y="285" width="80" height="80" rx="4" fill="none" stroke="#8a5a10" stroke-width="2"/>'
b += f'<circle cx="1310" cy="325" r="24" fill="none" stroke="#8a5a10" stroke-width="2"/>'
for (cx, cy) in [(1190, 180), (1410, 180), (1190, 470), (1410, 470)]:
    b += f'<path d="M{cx-12} {cy} L{cx} {cy-12} L{cx+12} {cy} L{cx} {cy+12} Z" fill="{GOLD}" stroke="{INK}" stroke-width="1.5"/>'
b += dim_h(1170, 1430, 530, "0.24 m") + f'<text x="1300" y="570" font-size="16" fill="{INK}" text-anchor="middle">grosor 0.05 m · cuero marrón rojizo, placa dorada</text>'
b += label(560, 450, "EN LA CASITA")
b += f'<rect x="250" y="600" width="620" height="24" fill="{WOOD}" stroke="{INK}" stroke-width="3"/>'
b += f'<rect x="420" y="560" width="200" height="40" rx="5" fill="{LEATHER}" stroke="{INK}" stroke-width="3"/>'
b += f'<line x1="640" y1="590" x2="820" y2="565" stroke="#d6b27c" stroke-width="10"/><circle cx="640" cy="590" r="13" fill="#3b2a4a"/>'
b += f'<text x="560" y="670" font-size="16" fill="{INK}" text-anchor="middle">mesita junto a una ventana: libro + varita</text>'
sheet("05_libro_ilustrado", "Rincón de Coco: varita de tinta y libro", [
    "Varita ~300 tris (torno + esfera). Libro cerrado ~150 tris; abierto ~350 (bloque de páginas curvado, papel viejo amarillento).",
    "En la serie el libro parece un cuento ilustrado pero es un libro de hechizos (el de la petrificación). El interior lo pintamos nosotros.",
    "Interacción: al abrirlo, una página con un sello «prohibido» tachado y una frase propia. Sin texto copiado del manga."], b)

# ---------- 6. Windowway (portal) ----------
b = label(420, 130, "FRENTE (Windowway fijo, como el del taller)")
b += f'<rect x="130" y="160" width="580" height="620" fill="{WOOD}" stroke="{INK}" stroke-width="5"/>'
b += f'<circle cx="420" cy="440" r="250" fill="#8c8576" stroke="{INK}" stroke-width="5"/>'
b += f'<circle cx="420" cy="440" r="200" fill="#bfe3f2" stroke="{INK}" stroke-width="4"/>'
b += f'<path d="M230 520 L320 440 L380 490 L470 410 L610 520 Z" fill="#6fa86a" opacity="0.8"/>'
b += braid_ring(420, 440, 245, 40, "#e8dcc0")
b += f'<text x="420" y="380" font-size="17" fill="{INK}" text-anchor="middle">se ve el destino (RenderTexture)</text>'
for i, ky in enumerate((640, 690, 740)):
    b += f'<rect x="640" y="{ky-16}" width="44" height="32" rx="6" fill="{GOLD}" stroke="{INK}" stroke-width="3"/>'
b += f'<text x="700" y="805" font-size="16" fill="{INK}" text-anchor="end">perillas: eligen el destino</text>'
b += dim_h(170, 670, 820, "Ø 2.0 m (anillo)")
b += label(1000, 130, "LATERAL")
b += f'<rect x="980" y="160" width="40" height="620" fill="{WOOD}" stroke="{INK}" stroke-width="4"/>'
b += f'<rect x="965" y="190" width="70" height="500" rx="10" fill="#8c8576" stroke="{INK}" stroke-width="4"/>'
b += f'<text x="1000" y="815" font-size="16" fill="{INK}" text-anchor="middle">anillo de piedra 0.15 m sobre el muro</text>'
b += label(1340, 130, "SELLO DEL ANILLO (detalle)")
b += braid_ring(1340, 400, 200, 50, INK, 40)
b += f'<text x="1340" y="400" font-size="16" fill="{INK}" text-anchor="middle">banda trenzada en chevrones</text>'
b += f'<text x="1340" y="640" font-size="16" fill="{INK}" text-anchor="middle">versión portátil: el mismo anillo dibujado en un</text>'
b += f'<text x="1340" y="662" font-size="16" fill="{INK}" text-anchor="middle">tablero grande sobre un caballete</text>'
sheet("06_portal_ventana", "Portal «Windowway» (muestra el otro lado)", [
    "~900 tris. Anillo de piedra con la banda trenzada en relieve (emisión suave), montado en un panel de madera; 3 perillas de bronce que giran.",
    "Técnica: cámara en el destino que copia la pose relativa del jugador → RenderTexture 512 px (VR 384 px, solo si está visible).",
    "Las perillas pueden cambiar el destino entre los portales existentes (en la serie sirven para eso). La lógica de teletransporte no cambia."], b)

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
