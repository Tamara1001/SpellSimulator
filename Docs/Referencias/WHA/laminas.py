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

# ---------- 1. Baldosas que se iluminan (sin sello visible) ----------
def tile(x, y, w, h, rx, lit):
    f = "#ffe8a3" if lit else STONE
    s = ""
    if lit:
        s += f'<rect x="{x-14}" y="{y-14}" width="{w+28}" height="{h+28}" rx="{rx+14}" fill="{GOLD}" opacity="0.35"/>'
    s += f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{rx}" fill="{f}" stroke="{INK}" stroke-width="4"/>'
    s += f'<rect x="{x+8}" y="{y+8}" width="{w-16}" height="{h-16}" rx="{max(rx-6, 2)}" fill="none" stroke="{"#e0a830" if lit else STONE_D}" stroke-width="2"/>'
    return s
b = label(200, 130, "A · CUADRADA")
b += tile(90, 170, 220, 220, 16, False) + dim_h(90, 310, 420, "0.50 m")
b += label(480, 130, "B · RECTANGULAR")
b += tile(380, 205, 200, 130, 14, False) + dim_h(380, 580, 420, "0.50 × 0.30 m")
b += label(760, 130, "C · ADOQUÍN")
b += f'<path d="M680 230 Q700 175 770 180 Q850 185 850 250 Q855 330 780 345 Q690 350 680 290 Z" fill="{STONE}" stroke="{INK}" stroke-width="4"/>'
b += f'<text x="765" y="400" font-size="16" fill="{DIM}" text-anchor="middle">~0.40 m, borde irregular</text>'
b += label(1180, 130, "ENCENDIDAS (al pisar)")
b += tile(960, 180, 180, 180, 16, True) + tile(1170, 215, 170, 110, 14, True)
b += f'<circle cx="1435" cy="265" r="95" fill="{GOLD}" opacity="0.35"/>'
b += f'<path d="M1370 245 Q1385 200 1440 205 Q1500 210 1500 260 Q1505 320 1445 330 Q1375 335 1370 285 Z" fill="#ffe8a3" stroke="{INK}" stroke-width="4"/>'
b += f'<text x="1230" y="400" font-size="16" fill="{INK}" text-anchor="middle">toda la cara superior emite dorado cálido; las juntas brillan un poco</text>'
b += f'<text x="1230" y="425" font-size="16" fill="{INK}" text-anchor="middle">al levantar el pie: se apaga en ~1.5 s</text>'
b += label(800, 480, "CAMINOS (esquema)")
paths = [((220, 640), (620, 560), "Torre → Archivo"), ((620, 560), (1050, 650), "Archivo → Laboratorio del lago"), ((220, 640), (560, 780), "Torre → Taller de piedra")]
for (a, c, t) in paths:
    n = 9
    for i in range(n + 1):
        px = a[0] + (c[0] - a[0]) * i / n
        py = a[1] + (c[1] - a[1]) * i / n
        b += f'<rect x="{px-11}" y="{py-11}" width="22" height="22" rx="4" fill="{GOLD if i in (3, 4) else STONE}" stroke="{INK}" stroke-width="1.5"/>'
    b += f'<text x="{(a[0]+c[0])/2}" y="{(a[1]+c[1])/2 - 45}" font-size="16" fill="{INK}" text-anchor="middle">{t}</text>'
for (p, t) in [((220, 640), "TORRE"), ((620, 560), "ARCHIVO"), ((1050, 650), "LAB. LAGO"), ((560, 780), "TALLER")]:
    b += f'<circle cx="{p[0]}" cy="{p[1]}" r="26" fill="{INK}"/><text x="{p[0]}" y="{p[1]+48}" font-size="16" font-weight="bold" fill="{INK}" text-anchor="middle">{t}</text>'
b += f'<text x="1250" y="600" font-size="16" fill="{INK}">mezclar A, B y C al azar</text>'
b += f'<text x="1250" y="625" font-size="16" fill="{INK}">rotadas 0/90/180/270°</text>'
b += f'<text x="1250" y="650" font-size="16" fill="{INK}">separación ~5 cm entre piezas</text>'
sheet("01_baldosa_sello", "Baldosas que se iluminan al pisar", [
    "3 piezas lisas (~60-100 tris cada una), sin sello visible: piedra gris cálida, bordes biselados. Material emisivo con intensidad controlada por script.",
    "Los caminos los arma MapBuilder colocando baldosas sobre una curva entre lugares (Torre → Archivo, Archivo → Lab. del lago, Torre → Taller).",
    "Trigger por baldosa; encendido instantáneo y apagado de 1.5 s. Nada en Update: corrutina que termina al apagarse."], b)

# ---------- 2. Linterna de Coco ----------
def lantern(cx, top, sc, glass="#f4f1ea", lit=False):
    s = ""
    if lit:
        s += f'<circle cx="{cx}" cy="{top+240*sc}" r="{170*sc}" fill="{GOLD}" opacity="0.3"/>'
    s += f'<circle cx="{cx}" cy="{top+20*sc}" r="{20*sc}" fill="none" stroke="{GOLD}" stroke-width="{7*sc}"/>'  # anilla
    s += f'<rect x="{cx-5*sc}" y="{top+38*sc}" width="{10*sc}" height="{14*sc}" fill="{GOLD}" stroke="{INK}" stroke-width="2"/>'
    s += f'<polygon points="{cx},{top+52*sc} {cx+68*sc},{top+175*sc} {cx-68*sc},{top+175*sc}" fill="{GOLD}" stroke="{INK}" stroke-width="3"/>'  # cono
    s += f'<rect x="{cx-74*sc}" y="{top+172*sc}" width="{148*sc}" height="{10*sc}" rx="{4*sc}" fill="{GOLD}" stroke="{INK}" stroke-width="2"/>'
    s += f'<circle cx="{cx}" cy="{top+255*sc}" r="{88*sc}" fill="{"#fff4c9" if lit else glass}" stroke="{INK}" stroke-width="3"/>'  # globo
    s += f'<ellipse cx="{cx-30*sc}" cy="{top+225*sc}" rx="{18*sc}" ry="{30*sc}" fill="#fff" opacity="0.6"/>'
    s += f'<path d="M{cx-78*sc} {top+318*sc} L{cx+78*sc} {top+318*sc} L{cx+52*sc} {top+350*sc} L{cx-52*sc} {top+350*sc} Z" fill="{GOLD}" stroke="{INK}" stroke-width="3"/>'  # base
    s += f'<rect x="{cx-12*sc}" y="{top+350*sc}" width="{24*sc}" height="{12*sc}" fill="{GOLD}" stroke="{INK}" stroke-width="2"/>'
    for k in range(2):  # cadenita
        s += f'<ellipse cx="{cx}" cy="{top+(374+k*20)*sc}" rx="{6*sc}" ry="{10*sc}" fill="none" stroke="{GOLD}" stroke-width="{4*sc}"/>'
    s += f'<polygon points="{cx},{top+410*sc} {cx+16*sc},{top+428*sc} {cx},{top+470*sc} {cx-16*sc},{top+428*sc}" fill="{GOLD}" stroke="{INK}" stroke-width="2"/>'  # colgante
    return s
b = label(300, 120, "FRENTE (apagada)")
b += lantern(300, 140, 1.4)
b += dim_v(150, 140, 800, "~0.45 m")
b += f'<text x="440" y="250" font-size="16" fill="{INK}">anilla</text><text x="420" y="330" font-size="16" fill="{INK}">cono dorado</text>'
b += f'<text x="440" y="510" font-size="16" fill="{INK}">globo de vidrio lechoso</text><text x="430" y="630" font-size="16" fill="{INK}">plato dorado</text>'
b += f'<text x="360" y="760" font-size="16" fill="{INK}">cadenita + colgante</text>'
b += label(800, 120, "ENCENDIDA")
b += lantern(800, 140, 1.4, lit=True)
b += f'<text x="800" y="835" font-size="16" fill="{INK}" text-anchor="middle">variante: vidrio verde agua (#9fd8c4)</text>'
b += label(1300, 120, "CON SOPORTE (pared o poste)")
b += f'<rect x="1150" y="160" width="20" height="660" fill="{WOOD}" stroke="{INK}" stroke-width="3"/>'
b += f'<path d="M1170 200 L1300 200 L1300 230" fill="none" stroke="{INK}" stroke-width="8"/>'
b += f'<path d="M1170 260 L1250 200" fill="none" stroke="{INK}" stroke-width="5"/>'
b += lantern(1300, 210, 0.95, lit=True)
b += f'<text x="1300" y="720" font-size="16" fill="{INK}" text-anchor="middle">gancho de hierro; la anilla</text>'
b += f'<text x="1300" y="742" font-size="16" fill="{INK}" text-anchor="middle">cuelga del gancho y se puede descolgar</text>'
sheet("02_farol_papel", "Linterna de Coco (colgada de su soporte)", [
    "~600 tris. Anilla (toro) + cono (8-12 lados) + aro + esfera (16×12) + plato + cadenita (2 toros) + colgante (rombo girado). Todo dorado salvo el globo.",
    "Se enciende al meterle un papel con un sello de luz (o al lanzarle el hechizo de luz): Point Light + globo emisivo. Se descuelga y se lleva en la mano.",
    "Soporte: poste de madera con gancho de hierro, o la misma escuadra clavada en una pared. Va junto a los caminos de baldosas."], b)

# ---------- 3. Gusano pincel (Brushbuddy) ----------
b = label(420, 130, "LATERAL")
b += f'<path d="M110 470 C 110 420 150 410 210 410 L 400 410 C 450 410 455 360 455 300 C 455 200 575 200 575 300 L 580 450 C 580 495 550 510 500 510 L 200 510 C 140 510 110 500 110 470 Z" fill="{CREAM}" stroke="{INK}" stroke-width="5"/>'
b += f'<circle cx="555" cy="272" r="20" fill="#fff" stroke="{INK}" stroke-width="2"/><circle cx="560" cy="272" r="14" fill="{INK}"/>'
b += f'<path d="M560 380 l18 12 M560 380 l20 4 M560 380 l16 18" stroke="{INK}" stroke-width="4" stroke-linecap="round"/>'
b += f'<path d="M520 510 l-8 10 M528 510 l0 12 M536 510 l8 10" stroke="{INK}" stroke-width="4" stroke-linecap="round"/>'
b += f'<text x="420" y="570" font-size="16" fill="{INK}" text-anchor="middle">cuerpo erguido + cola larga que se enrosca hacia atrás</text>'
b += dim_v(640, 200, 510, "") + f'<text x="650" y="360" font-size="16" fill="{DIM}">~0.14 m</text>'
b += label(1000, 130, "FRENTE")
b += f'<path d="M920 520 L920 290 C 920 180 1080 180 1080 290 L1080 520 Z" fill="{CREAM}" stroke="{INK}" stroke-width="5"/>'
for ex in (965, 1035):
    b += f'<circle cx="{ex}" cy="275" r="26" fill="#fff" stroke="{INK}" stroke-width="2"/><circle cx="{ex}" cy="275" r="18" fill="{INK}"/>'
for hx in (965, 1035):  # manitos de 3 garras
    b += f'<path d="M{hx} 395 l-10 18 M{hx} 395 l0 20 M{hx} 395 l10 18" stroke="{INK}" stroke-width="5" stroke-linecap="round"/>'
    b += f'<path d="M{hx} 520 l-10 10 M{hx} 520 l0 12 M{hx} 520 l10 10" stroke="{INK}" stroke-width="5" stroke-linecap="round"/>'
b += f'<text x="1000" y="570" font-size="16" fill="{INK}" text-anchor="middle">ojos grandes: pupila negra + aro blanco</text>'
b += f'<text x="1000" y="592" font-size="16" fill="{INK}" text-anchor="middle">manitos y patitas negras de 3 garras; sin boca</text>'
b += label(1370, 130, "SUPERIOR")
b += f'<path d="M1330 260 C 1250 280 1240 420 1330 440 L 1460 440 C 1520 440 1520 360 1470 350" fill="none" stroke="{INK}" stroke-width="62" stroke-linecap="round"/>'
b += f'<path d="M1330 260 C 1250 280 1240 420 1330 440 L 1460 440 C 1520 440 1520 360 1470 350" fill="none" stroke="{CREAM}" stroke-width="54" stroke-linecap="round"/>'
b += f'<circle cx="1340" cy="250" r="44" fill="{CREAM}" stroke="{INK}" stroke-width="4"/>'
b += f'<text x="1370" y="570" font-size="16" fill="{INK}" text-anchor="middle">la cola hace una «U» detrás del cuerpo</text>'
sheet("03_gusano_pincel", "Gusano pincel (Brushbuddy)", [
    "~900 tris. Tubo (curva + bevel en Blender, convertir a malla), blanco crema con textura grumosa (normal map de ruido o displace suave).",
    "Ojos: esfera negra + aro blanco, un poco salidos. Manitos al frente del pecho y patitas en la base: 3 garras negras cada una.",
    "Esqueleto de 8 huesos en cadena; animación procedural (respira, la cabeza sigue al jugador, la cola ondula). Le atrae la tinta."], b)

# ---------- 4. Pluma de Coco (según fotos de referencia) ----------
def pen_top(x0, y, L):
    """Vista superior (la ancha). x0 = remate trasero; L = largo total en px."""
    u = L / 100.0
    X = lambda t: x0 + t * u
    s = f'<path d="M{X(0)} {y} L{X(5)} {y-5*u/2.2} L{X(7)} {y-5*u/2.2} L{X(7)} {y+5*u/2.2} L{X(5)} {y+5*u/2.2} Z" fill="{GOLD}" stroke="{INK}" stroke-width="3"/>'  # remate bala
    s += f'<rect x="{X(7)}" y="{y-3*u}" width="{2.5*u}" height="{6*u}" fill="{GOLD}" stroke="{INK}" stroke-width="2"/>'
    s += f'<path d="M{X(9.5)} {y-2.6*u} L{X(33)} {y-4.2*u} L{X(33)} {y+4.2*u} L{X(9.5)} {y+2.6*u} Z" fill="#5fd0d8" stroke="{INK}" stroke-width="3"/>'  # mango turquesa
    for t in (14, 19, 24, 29):
        s += f'<polygon points="{X(t)},{y-1.4*u} {X(t)+1.4*u},{y} {X(t)},{y+1.4*u} {X(t)-1.4*u},{y}" fill="{GOLD}" stroke="{INK}" stroke-width="1"/>'
    s += f'<rect x="{X(33)}" y="{y-5*u}" width="{2.2*u}" height="{10*u}" rx="{u/2}" fill="{GOLD}" stroke="{INK}" stroke-width="2"/>'
    # cuerpo blanco ondulado: lóbulo chico, cintura, lóbulo grande, afinado
    top = (f"M{X(35.2)} {y-4.6*u} C {X(42)} {y-6*u} {X(46)} {y-9.5*u} {X(52)} {y-9.5*u} "
           f"C {X(57)} {y-9.5*u} {X(58)} {y-8*u} {X(61)} {y-8.5*u} C {X(66)} {y-12*u} {X(74)} {y-12*u} {X(79)} {y-9*u} "
           f"C {X(85)} {y-6*u} {X(88)} {y-3*u} {X(90)} {y-2.2*u}")
    bot = top.replace("y-", "Y+")
    bot = bot  # se reemplaza abajo
    s += f'<path d="{top} L{X(90)} {y+2.2*u} ' + \
         (f"C {X(88)} {y+3*u} {X(85)} {y+6*u} {X(79)} {y+9*u} C {X(74)} {y+12*u} {X(66)} {y+12*u} {X(61)} {y+8.5*u} "
          f"C {X(58)} {y+8*u} {X(57)} {y+9.5*u} {X(52)} {y+9.5*u} C {X(46)} {y+9.5*u} {X(42)} {y+6*u} {X(35.2)} {y+4.6*u} Z") + \
         f'" fill="#fbfaf6" stroke="{INK}" stroke-width="3"/>'
    s += f'<polygon points="{X(48)},{y-3.2*u} {X(51.2)},{y} {X(48)},{y+3.2*u} {X(44.8)},{y}" fill="none" stroke="{GOLD}" stroke-width="3"/>'  # rombo hueco
    for t, dy in ((41, -3), (41, 3), (56, 0), (85, 0)):
        s += f'<circle cx="{X(t)}" cy="{y+dy*u}" r="{0.8*u}" fill="{GOLD}"/>'
    pts = []
    for i in range(16):  # estrella de 8 puntas
        a = -math.pi / 2 + i * math.pi / 8
        rr = 6 * u if i % 2 == 0 else 2.6 * u
        pts.append(f"{X(71) + rr*math.cos(a):.1f},{y + rr*math.sin(a):.1f}")
    s += f'<polygon points="{" ".join(pts)}" fill="{GOLD}" stroke="{INK}" stroke-width="1.5"/>'
    s += f'<rect x="{X(90)}" y="{y-2.2*u}" width="{2.5*u}" height="{4.4*u}" fill="{GOLD}" stroke="{INK}" stroke-width="2"/>'
    s += f'<path d="M{X(92.5)} {y-2*u} L{X(100)} {y} L{X(92.5)} {y+2*u} Z" fill="{SILVER}" stroke="{INK}" stroke-width="2"/>'  # plumín
    s += f'<line x1="{X(93.5)}" y1="{y}" x2="{X(99)}" y2="{y}" stroke="{INK}" stroke-width="1.5"/><circle cx="{X(94.5)}" cy="{y}" r="{0.6*u}" fill="{INK}"/>'
    return s
b = label(800, 120, "SUPERIOR (cara ancha, con la decoración)")
b += pen_top(160, 300, 1280)
b += dim_h(160, 1440, 520, "~0.25 m")
for (t, txt, dy) in ((3, "remate dorado (bala)", 80), (21, "mango turquesa con rombos dorados", -130), (48, "lóbulo chico: rombo hueco", -140), (71, "lóbulo grande: estrella de 8 puntas", 180), (96, "plumín de acero", -100)):
    b += f'<text x="{160 + t*12.8}" y="{300+dy}" font-size="16" fill="{INK}" text-anchor="middle">{txt}</text>'
b += label(800, 560, "LATERAL (canto: el cuerpo es chato)")
yy = 640
b += f'<rect x="160" y="{yy-8}" width="120" height="16" fill="#5fd0d8" stroke="{INK}" stroke-width="2"/>'
b += f'<path d="M290 {yy-9} C 600 {yy-26} 1100 {yy-26} 1310 {yy-6} L1310 {yy+6} C 1100 {yy+26} 600 {yy+26} 290 {yy+9} Z" fill="#fbfaf6" stroke="{INK}" stroke-width="3"/>'
b += f'<path d="M1310 {yy-5} L1440 {yy} L1310 {yy+5} Z" fill="{SILVER}" stroke="{INK}" stroke-width="2"/>'
b += f'<text x="800" y="{yy+60}" font-size="16" fill="{INK}" text-anchor="middle">grosor del cuerpo ≈ 40 % del ancho; el mango sí es redondo</text>'
b += f'<text x="800" y="{yy+84}" font-size="16" fill="{DIM}" text-anchor="middle">Fotos de referencia en fotos/pluma_coco_referencias.jpg</text>'
sheet("04_pluma_varita", "Pluma de Coco", [
    "~900 tris. Mango: cilindro girado (12 lados). Cuerpo: plano extruido con la silueta ondulada, biselado y escalado en Z al 40 %.",
    "Colores: cuerpo blanco, mango turquesa claro (#5fd0d8), detalles dorados (remate, anillos, rombos, estrella de 8 puntas, puntitos). Plumín de acero.",
    "Pivot en la punta del plumín, como Pen en ToolModels. Variante «madera» (cuerpo marrón y estrella plateada) para otra aprendiz."], b)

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
