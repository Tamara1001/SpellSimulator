// Íconos de información (Docs/INFORMACION_PLAN.md §5): tinta sobre pergamino.
// Uso: node Tools/Icons/build.mjs  → escribe Tools/Icons/svg/*.svg y Tools/Icons/sheet.html (hoja de muestra).
// Los glifos NO se dibujan a mano: salen de strokeTemplate del diccionario (Assets/_Project/Data/Dictionary).
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const here = path.dirname(fileURLToPath(import.meta.url));
const root = path.resolve(here, '..', '..');
const dict = path.join(root, 'Assets', '_Project', 'Data', 'Dictionary');

// Paleta (UI_ESTETICA.md)
const INK = '#3B2A1E', PAPER = '#F2E6C4', CAP = '#E6CF9C', CAP_DARK = '#BF9A5E', RED = '#B83D47',
  BRASS = '#DBA83F', SKIN = '#EBCFA8', BLUE = '#3D66B3', WATER = '#5B93D1', EARTH = '#8F6138',
  FIRE = '#E07A2E', FIRE_IN = '#F4C04E', ROOF = '#7A5BA6', WOOD = '#8F6138';

// Filtros: «w» bordes de acuarela irregulares, «i» temblor leve de pluma.
const DEFS = `<defs>
<filter id="w" x="-15%" y="-15%" width="130%" height="130%"><feTurbulence type="fractalNoise" baseFrequency="0.09" numOctaves="2" seed="4" result="n"/><feDisplacementMap in="SourceGraphic" in2="n" scale="2.6"/></filter>
<filter id="i" x="-10%" y="-10%" width="120%" height="120%"><feTurbulence type="fractalNoise" baseFrequency="0.05" numOctaves="1" seed="9" result="n"/><feDisplacementMap in="SourceGraphic" in2="n" scale="1.1"/></filter>
</defs>`;

const wash = (s) => `<g filter="url(#w)" opacity="0.9">${s}</g>`;
const ink = (s) => `<g filter="url(#i)" fill="none" stroke="${INK}" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round">${s}</g>`;
const letter = (x, y, t, size) =>
  `<text x="${x}" y="${y}" font-family="Lora, Georgia, serif" font-weight="700" font-size="${size}" text-anchor="middle" fill="${INK}">${t}</text>`;
const key = (x, y, w, h, t, size) =>
  wash(`<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${Math.min(w, h) * 0.2}" fill="${CAP}"/><rect x="${x}" y="${y + h * 0.72}" width="${w}" height="${h * 0.28}" rx="${h * 0.14}" fill="${CAP_DARK}" opacity="0.6"/>`) +
  ink(`<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${Math.min(w, h) * 0.2}"/><path d="M${x + 4} ${y + h * 0.75} Q${x + w / 2} ${y + h * 0.82} ${x + w - 4} ${y + h * 0.75}" stroke-width="1.6"/>`) +
  letter(x + w / 2, y + h * 0.62, t, size);

// Mando de Quest visto de costado; «hi» = parte que se usa (trigger | grip).
// Mando de Quest 3 (Touch Plus, sin aro) visto de costado, el frente a la izquierda (como los íconos de entrada de otros juegos).
// «hi» = parte que se usa: trigger | grip | stick.
const controller = (hi) => {
  const body = 'M14 19 C14 15 18 13 24 13 L44 11 C49 11 51 15 49 20 C47 26 44 32 43 40 L42 55 C42 59 38 61 34 60 C30 59 28 56 28 52 L28 36 C28 31 24 28 18 27 C15 26 14 23 14 19 Z';
  const trig = 'M19 27 C16 31 17 38 21 40 C24 41 27 38 28 35 C27 31 24 28 19 27 Z';
  const grip = 'M31 39 C30 45 30 50 32 55 C36 53 38 46 37 39 Z';
  const col = (k) => (hi === k ? RED : CAP_DARK);
  const marks = {
    trigger: 'M9 32 h5 M10 40 l4 -2 M10 24 l4 2',
    grip: 'M47 45 h6 M47 52 l5 2 M47 38 l5 -2',
    stick: 'M15 6 l-4 0 M15 6 l2 -2.5 M15 6 l2 2.5 M37 6 l4 0 M37 6 l-2 -2.5 M37 6 l-2 2.5',
  }[hi];
  return wash(`<path d="${body}" fill="${CAP}"/><path d="${trig}" fill="${col('trigger')}"/><path d="${grip}" fill="${col('grip')}"/><rect x="20" y="3" width="12" height="5" rx="2.5" fill="${col('stick')}"/>`) +
    ink(`<path d="M26 8 V13" stroke-width="3"/><rect x="20" y="3" width="12" height="5" rx="2.5" stroke-width="2"/><path d="${body}"/><path d="${trig}"/><path d="${grip}" stroke-width="2"/><path d="M35 12 C35 9 40 9 40 11.5" stroke-width="1.8"/>`) +
    `<g stroke="${BRASS}" stroke-width="2.4" stroke-linecap="round" fill="none"><path d="${marks}"/></g>`;
};

// Contorno de la palma y el pulgar de Tabler Icons (hand-stop / hand-grab).
const TABLER_PALM_STOP = 'M17 7.5a1.5 1.5 0 0 1 3 0v8.5a6 6 0 0 1 -6 6h-2h.208a6 6 0 0 1 -5.012 -2.7a69.74 69.74 0 0 1 -.196 -.3c-.312 -.479 -1.407 -2.388 -3.286 -5.728a1.5 1.5 0 0 1 .536 -2.022a1.867 1.867 0 0 1 2.28 .28l1.47 1.47';
const TABLER_PALM_GRAB = 'M17 9.5a1.5 1.5 0 0 1 3 0v4.5a6 6 0 0 1 -6 6h-2h.208a6 6 0 0 1 -5.012 -2.7l-.196 -.3c-.312 -.479 -1.407 -2.388 -3.286 -5.728a1.5 1.5 0 0 1 .536 -2.022a1.867 1.867 0 0 1 2.28 .28l1.47 1.47';
const tabler = (paths) => `<g filter="url(#i)" fill="none" stroke="${INK}" stroke-linecap="round" stroke-linejoin="round"><g transform="translate(3.2 3.2) scale(2.4)" stroke-width="1.15">${paths.map((d) => `<path d="${d}"/>`).join('')}</g></g>`;
const PINCH = 'M50 62 L48 47 C50 38 50 30 45 24 C40 18 31 14 23 16 C17 17 14 21 17 24 C20 26 27 25 32 27 C35 28 36 31 34 34 C30 34 25 31 21 28 C18 26 15 28 17 31 C23 37 30 44 33 52 L34 62 Z';

const ICONS = {
  // PC
  key_e: key(12, 12, 40, 40, 'E', 24),
  keys_wasd: key(23, 6, 18, 18, 'W', 11) + key(4, 28, 18, 18, 'A', 11) + key(23, 28, 18, 18, 'S', 11) + key(42, 28, 18, 18, 'D', 11),
  mouse_left:
    wash(`<path d="M32 9 C21 9 17 18 17 28 V41 C17 52 24 58 32 58 C40 58 47 52 47 41 V28 C47 18 43 9 32 9Z" fill="${CAP}"/><path d="M32 9 C21 9 17 18 17 28 H32 Z" fill="${RED}"/>`) +
    ink(`<path d="M32 9 C21 9 17 18 17 28 V41 C17 52 24 58 32 58 C40 58 47 52 47 41 V28 C47 18 43 9 32 9Z"/><path d="M17 28 H47"/><path d="M32 9 V28"/><rect x="30" y="14" width="4" height="8" rx="2" stroke-width="1.8"/><path d="M32 9 C32 5 36 3 40 3" stroke-width="1.8"/>`),
  // Mandos
  vr_trigger: controller('trigger'),
  vr_grip: controller('grip'),
  vr_stick: controller('stick'),
  // Manos
  // Manos: calcadas de Tabler Icons (MIT, ver LICENCIAS.md), en grilla de 24 escalada a 64 y pasadas a tinta.
  hand_palm: tabler([
    'M8 13v-7.5a1.5 1.5 0 0 1 3 0v6.5', 'M11 5.5v-2a1.5 1.5 0 1 1 3 0v8.5', 'M14 5.5a1.5 1.5 0 0 1 3 0v6.5', TABLER_PALM_STOP,
  ]) + `<path d="M54 10 C58 14 58 20 54 24 M58 6 C64 12 64 22 58 28" fill="none" stroke="${BRASS}" stroke-width="2.2" stroke-linecap="round"/>`,
  hand_fist: tabler([
    'M8 11v-3.5a1.5 1.5 0 0 1 3 0v2.5', 'M11 9.5v-3a1.5 1.5 0 0 1 3 0v3.5', 'M14 7.5a1.5 1.5 0 0 1 3 0v2.5', TABLER_PALM_GRAB,
  ]),
  // Pellizco: la mano abierta de Tabler con el índice doblado hasta tocar la yema del pulgar.
  hand_pinch: tabler([
    'M11 12v-3.2c0 -2 -1.6 -3.3 -3.3 -2.8c-1.9 .6 -2.9 2.6 -2.6 4.6', 'M11 5.5v-2a1.5 1.5 0 1 1 3 0v8.5', 'M14 5.5a1.5 1.5 0 0 1 3 0v6.5', TABLER_PALM_STOP,
  ]) + `<circle cx="${(5.2 * 2.4 + 3.2).toFixed(1)}" cy="${(11.2 * 2.4 + 3.2).toFixed(1)}" r="4" fill="none" stroke="${BRASS}" stroke-width="2.2"/>`,
  // Objetos
  obj_quill:
    wash(`<path d="M52 8 C40 11 29 23 22 42 C34 38 46 27 52 8 Z" fill="${PAPER}"/><path d="M52 8 C46 18 38 26 30 32 C40 26 48 18 52 8Z" fill="${BRASS}" opacity="0.55"/><path d="M15 53 L10 60 L18 56 Z" fill="${INK}"/>`) +
    ink(`<path d="M52 8 C40 11 29 23 22 42 C34 38 46 27 52 8 Z"/><path d="M52 8 L15 53"/><path d="M15 53 L10 60 L18 56" stroke-width="2"/><path d="M42 16 L36 18 M38 22 L31 25 M35 28 L28 31 M46 20 L44 25 M40 27 L38 32" stroke-width="1.4"/>`),
  obj_inkwell:
    wash(`<path d="M17 31 C17 25 21 23 26 23 H38 C43 23 47 25 47 31 V52 C47 56 43 58 38 58 H26 C21 58 17 56 17 52 Z" fill="${PAPER}"/><path d="M19 40 H45 V52 C45 55 42 56 38 56 H26 C22 56 19 55 19 52 Z" fill="#2F3550"/><rect x="25" y="14" width="14" height="9" rx="2" fill="${WOOD}"/>`) +
    ink(`<path d="M17 31 C17 25 21 23 26 23 H38 C43 23 47 25 47 31 V52 C47 56 43 58 38 58 H26 C21 58 17 56 17 52 Z"/><rect x="25" y="14" width="14" height="9" rx="2"/><path d="M19 40 C26 38 38 42 45 40" stroke-width="1.6"/><path d="M22 30 C22 27 24 26 26 26" stroke-width="1.6"/>`),
  obj_canvas:
    wash(`<rect x="15" y="12" width="34" height="30" rx="1.5" fill="${PAPER}"/>`) +
    ink(`<path d="M31 6 L18 60 M33 6 L46 60 M32 6 V60"/><rect x="15" y="12" width="34" height="30" rx="1.5"/><path d="M12 43 H52"/>`) +
    `<circle cx="32" cy="27" r="9" fill="none" stroke="${RED}" stroke-width="1.8" filter="url(#i)"/>`,
  obj_book:
    wash(`<path d="M6 50 C14 47 24 47 32 52 C40 47 50 47 58 50 V54 C50 51 40 51 32 56 C24 51 14 51 6 54 Z" fill="${EARTH}"/><path d="M32 18 C24 13 14 13 8 17 V48 C14 45 24 45 32 49 Z" fill="${PAPER}"/><path d="M32 18 C40 13 50 13 56 17 V48 C50 45 40 45 32 49 Z" fill="${PAPER}"/>`) +
    ink(`<path d="M32 18 C24 13 14 13 8 17 V48 C14 45 24 45 32 49 Z"/><path d="M32 18 C40 13 50 13 56 17 V48 C50 45 40 45 32 49 Z"/><path d="M6 50 V54 C14 51 24 51 32 56 C40 51 50 51 58 54 V50"/><path d="M13 23 C18 21 23 21 27 23 M13 29 C18 27 23 27 27 29 M13 35 C18 33 23 33 27 35" stroke-width="1.4"/>`) +
    `<circle cx="44" cy="30" r="7" fill="none" stroke="${RED}" stroke-width="1.6" filter="url(#i)"/>`,
  // Destinos
  dest_tower:
    wash(`<path d="M22 26 H42 V58 H22 Z" fill="#CDBB9A"/><path d="M17 27 L32 4 L47 27 Z" fill="${ROOF}"/><path d="M28 58 V49 C28 45 36 45 36 49 V58 Z" fill="${WOOD}"/>`) +
    ink(`<path d="M22 27 V58 H42 V27"/><path d="M17 27 L32 4 L47 27 Z"/><path d="M28 58 V49 C28 45 36 45 36 49 V58"/><rect x="29" y="33" width="6" height="8" rx="3" stroke-width="1.8"/><path d="M14 58 H50" stroke-width="2"/>`),
  dest_water:
    wash(`<path d="M32 7 C24 21 16 31 16 42 C16 52 24 58 32 58 C40 58 48 52 48 42 C48 31 40 21 32 7 Z" fill="${WATER}"/>`) +
    ink(`<path d="M32 7 C24 21 16 31 16 42 C16 52 24 58 32 58 C40 58 48 52 48 42 C48 31 40 21 32 7 Z"/><path d="M23 42 C23 48 27 51 31 52" stroke="${PAPER}" stroke-width="2.4"/>`),
  dest_fire:
    wash(`<path d="M32 5 C37 17 48 24 46 40 C45 52 38 58 32 58 C24 58 18 52 18 42 C18 32 26 28 26 17 C30 23 30 27 32 30 C34 22 34 13 32 5 Z" fill="${FIRE}"/><path d="M32 30 C36 37 40 41 39 48 C38 53 35 56 32 56 C28 56 25 53 25 48 C25 43 29 40 29 35 C31 38 31 40 32 41 Z" fill="${FIRE_IN}"/>`) +
    ink(`<path d="M32 5 C37 17 48 24 46 40 C45 52 38 58 32 58 C24 58 18 52 18 42 C18 32 26 28 26 17 C30 23 30 27 32 30 C34 22 34 13 32 5 Z"/>`),
};

// Glifos desde el diccionario: los mismos trazos que reconoce el juego.
function glyphSvgBody(file, washColor) {
  const j = JSON.parse(fs.readFileSync(path.join(dict, file), 'utf8'));
  const st = j.strokeTemplate;
  const ar = st.sourceAspectRatio || 1;
  const strokes = st.strokes.map((s) => s.map((p) => [p.x * ar, p.y]));
  const all = strokes.flat();
  const minX = Math.min(...all.map((p) => p[0])), maxX = Math.max(...all.map((p) => p[0]));
  const minY = Math.min(...all.map((p) => p[1])), maxY = Math.max(...all.map((p) => p[1]));
  const span = Math.max(maxX - minX, maxY - minY) || 1;
  const k = 48 / span, ox = 32 - ((minX + maxX) / 2) * k, oy = 32 - ((minY + maxY) / 2) * k;
  const d = strokes.map((s) => 'M' + s.map((p) => `${(p[0] * k + ox).toFixed(1)} ${(p[1] * k + oy).toFixed(1)}`).join(' L')).join(' ');
  return `<g filter="url(#w)"><path d="${d}" fill="none" stroke="${washColor}" stroke-width="7" stroke-linecap="round" stroke-linejoin="round" opacity="0.35"/></g>` +
    ink(`<path d="${d}" stroke-width="3"/>`);
}
ICONS.glyph_earth = glyphSvgBody('sigils/04-earth.json', EARTH);
ICONS.glyph_column = glyphSvgBody('signs/01-column.json', BRASS);
ICONS.glyph_circle = glyphSvgBody('sigils/09-magic-circle.json', BLUE);

const GROUPS = [
  ['PC', ['key_e', 'keys_wasd', 'mouse_left']],
  ['Mandos', ['vr_trigger', 'vr_grip', 'vr_stick']],
  ['Manos', ['hand_pinch', 'hand_fist', 'hand_palm']],
  ['Objetos', ['obj_quill', 'obj_inkwell', 'obj_canvas', 'obj_book']],
  ['Destinos', ['dest_tower', 'dest_water', 'dest_fire']],
  ['Glifos (del diccionario)', ['glyph_earth', 'glyph_column', 'glyph_circle']],
];
const LABELS = {
  key_e: 'Agarrar', keys_wasd: 'Caminar', mouse_left: 'Usar / dibujar', vr_trigger: 'Gatillo', vr_grip: 'Agarre', vr_stick: 'Stick',
  hand_pinch: 'Pellizcar', hand_fist: 'Puño', hand_palm: 'Palma a la cara', obj_quill: 'Pluma', obj_inkwell: 'Tintero',
  obj_canvas: 'Caballete y lienzo', obj_book: 'Libro', dest_tower: 'Torre', dest_water: 'Agua', dest_fire: 'Fuego',
  glyph_earth: 'Sigilo de tierra', glyph_column: 'Signo columna', glyph_circle: 'Círculo',
};

const svgOut = path.join(here, 'svg');
fs.mkdirSync(svgOut, { recursive: true });
const wrap = (body) => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64" width="64" height="64">${DEFS}${body}</svg>`;
for (const [name, body] of Object.entries(ICONS)) fs.writeFileSync(path.join(svgOut, name + '.svg'), wrap(body) + '\n');

// Hoja de muestra: íconos grandes, chicos (tamaño real en cartel) y un cartel de ejemplo.
const fontUrl = path.relative(here, path.join(root, 'Assets/_Project/Art/Fonts/Lora-Regular.ttf')).replace(/\\/g, '/');
const nunitoUrl = path.relative(here, path.join(root, 'Assets/_Project/Art/Fonts/Nunito-Regular.ttf')).replace(/\\/g, '/');
const inline = (name, px) => wrap(ICONS[name]).replace('width="64" height="64"', `width="${px}" height="${px}"`);
let html = `<!doctype html><meta charset="utf-8"><style>
@font-face{font-family:Lora;src:url(${fontUrl})} @font-face{font-family:Nunito;src:url(${nunitoUrl})}
body{margin:0;background:#E9DDBB;font-family:Nunito,sans-serif;color:${INK};width:1400px}
.sheet{padding:28px 36px} h1{font-family:Lora;margin:0 0 4px;font-size:30px} .sub{margin:0 0 18px;font-size:15px}
.group{display:flex;align-items:flex-start;gap:18px;margin:10px 0;padding:10px 14px;background:${PAPER};border:2px solid #CDB584;border-radius:10px}
.gname{font-family:Lora;font-weight:700;width:150px;font-size:18px;padding-top:40px}
.cell{text-align:center;width:150px;font-size:14px} .small{opacity:.95;margin-top:2px}
.signs{display:flex;gap:24px;margin-top:16px}
.sign{background:#B98E5E;border:6px solid #5C3B24;border-radius:6px;padding:16px 22px;color:${PAPER};font-size:22px;display:flex;align-items:center;gap:14px;box-shadow:0 4px 0 #3c2716}
.sign .t{font-family:Lora;font-weight:700;color:#3B2A1E;font-size:18px}
.chip{background:${PAPER};border-radius:8px;display:inline-flex;padding:2px}
</style><div class="sheet"><h1>Íconos de información · muestra E1</h1>
<p class="sub">Tinta sobre pergamino. Grande = 128 px (resolución del atlas); chico = 40 px (cómo se ve en un cartel o en la HUD). Los glifos salen del diccionario, no se dibujan a mano.</p>`;
for (const [g, names] of GROUPS) {
  html += `<div class="group"><div class="gname">${g}</div>`;
  for (const n of names) html += `<div class="cell">${inline(n, 128)}<div>${LABELS[n]}</div><div class="small">${inline(n, 40)}</div></div>`;
  html += `</div>`;
}
html += `<div class="signs">
<div class="sign"><span class="chip">${inline('key_e', 56)}</span><div><div class="t">Piso 2 · PC</div>Agarrá las cajas y despejá la rampa.</div></div>
<div class="sign"><span class="chip">${inline('vr_grip', 56)}</span><div><div class="t">Piso 2 · mandos</div>Agarrá las cajas y despejá la rampa.</div></div>
<div class="sign"><span class="chip">${inline('glyph_earth', 56)}</span><div><div class="t">Piso 1</div>Calcá el sigilo de tierra.</div></div>
</div></div>`;
fs.writeFileSync(path.join(here, 'sheet.html'), html);
console.log('ok', Object.keys(ICONS).length, 'íconos');
