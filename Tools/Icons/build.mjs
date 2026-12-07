// Íconos de información (Docs/INFORMACION_PLAN.md §5): tinta sobre pergamino.
// Uso: node Tools/Icons/build.mjs
//   → Tools/Icons/svg/*.svg (fuente), Tools/Icons/sheet.html (hoja de revisión con nombres)
//   → Tools/Icons/atlas.html + Assets/_Project/Art/Icons/InfoIcons.json (grilla del atlas; el PNG lo saca Chrome, ver README.md).
// Los glifos NO se dibujan a mano: salen de strokeTemplate del diccionario (Assets/_Project/Data/Dictionary).
// Las manos están calcadas de Tabler Icons (MIT, ver LICENCIAS.md).
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const here = path.dirname(fileURLToPath(import.meta.url));
const root = path.resolve(here, '..', '..');
const dict = path.join(root, 'Assets', '_Project', 'Data', 'Dictionary');
const atlasDir = path.join(root, 'Assets', '_Project', 'Art', 'Icons');

// Paleta (UI_ESTETICA.md)
const INK = '#3B2A1E', PAPER = '#F2E6C4', CAP = '#E6CF9C', CAP_DARK = '#BF9A5E', RED = '#B83D47',
  BRASS = '#DBA83F', BLUE = '#3D66B3', WATER = '#5B93D1', EARTH = '#8F6138', FIRE = '#E07A2E',
  FIRE_IN = '#F4C04E', ROOF = '#7A5BA6', WOOD = '#8F6138', WOOD_L = '#C2925B', WIND = '#8DBF6A',
  STONE = '#A39A8E', INKBLUE = '#2F3550';

// Filtros: «w» bordes de acuarela irregulares, «i» temblor leve de pluma.
const DEFS = `<defs>
<filter id="w" x="-15%" y="-15%" width="130%" height="130%"><feTurbulence type="fractalNoise" baseFrequency="0.09" numOctaves="2" seed="4" result="n"/><feDisplacementMap in="SourceGraphic" in2="n" scale="2.6"/></filter>
<filter id="i" x="-10%" y="-10%" width="120%" height="120%"><feTurbulence type="fractalNoise" baseFrequency="0.05" numOctaves="1" seed="9" result="n"/><feDisplacementMap in="SourceGraphic" in2="n" scale="1.1"/></filter>
</defs>`;

const wash = (s) => `<g filter="url(#w)" opacity="0.9">${s}</g>`;
const ink = (s) => `<g filter="url(#i)" fill="none" stroke="${INK}" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round">${s}</g>`;
const accent = (d, color = BRASS, w = 2.4) => `<path d="${d}" fill="none" stroke="${color}" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round"/>`;
const letter = (x, y, t, size) =>
  `<text x="${x}" y="${y}" font-family="Lora, Georgia, serif" font-weight="700" font-size="${size}" text-anchor="middle" fill="${INK}">${t}</text>`;

// ---------- PC ----------
const key = (x, y, w, h, t, size) =>
  wash(`<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${Math.min(w, h) * 0.2}" fill="${CAP}"/><rect x="${x}" y="${y + h * 0.72}" width="${w}" height="${h * 0.28}" rx="${h * 0.14}" fill="${CAP_DARK}" opacity="0.6"/>`) +
  ink(`<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${Math.min(w, h) * 0.2}"/><path d="M${x + 4} ${y + h * 0.75} Q${x + w / 2} ${y + h * 0.82} ${x + w - 4} ${y + h * 0.75}" stroke-width="1.6"/>`) +
  letter(x + w / 2, y + h * 0.62, t, size);
const bigKey = (t) => key(12, 12, 40, 40, t, 24);
const wideKey = (t, size = 13) => key(3, 16, 58, 32, t, size);

const MOUSE = 'M32 9 C21 9 17 18 17 28 V41 C17 52 24 58 32 58 C40 58 47 52 47 41 V28 C47 18 43 9 32 9Z';
const mouse = (part) => {
  const fills = {
    left: `<path d="M32 9 C21 9 17 18 17 28 H32 Z" fill="${RED}"/>`,
    right: `<path d="M32 9 C43 9 47 18 47 28 H32 Z" fill="${RED}"/>`,
    wheel: `<rect x="29.5" y="13" width="5" height="10" rx="2.5" fill="${RED}"/>`,
    move: '',
  }[part];
  const extra = {
    wheel: accent('M38 6 l3 -3 l3 3 M38 26 l3 3 l3 -3'),
    move: accent('M8 33 h-5 M3 33 l3 -3 M3 33 l3 3 M56 33 h5 M61 33 l-3 -3 M61 33 l-3 3 M32 62 v0'),
    left: '', right: '',
  }[part];
  return wash(`<path d="${MOUSE}" fill="${CAP}"/>${fills}`) +
    ink(`<path d="${MOUSE}"/><path d="M17 28 H47"/><path d="M32 9 V28"/><rect x="29.5" y="13" width="5" height="10" rx="2.5" stroke-width="1.8"/><path d="M32 9 C32 5 36 3 40 3" stroke-width="1.8"/>`) + extra;
};

// ---------- Mandos (Quest 3, Touch Plus sin aro, de costado, el frente a la izquierda) ----------
const CTRL = 'M14 19 C14 15 18 13 24 13 L44 11 C49 11 51 15 49 20 C47 26 44 32 43 40 L42 55 C42 59 38 61 34 60 C30 59 28 56 28 52 L28 36 C28 31 24 28 18 27 C15 26 14 23 14 19 Z';
const controller = (hi, marks) => {
  const trig = 'M19 27 C16 31 17 38 21 40 C24 41 27 38 28 35 C27 31 24 28 19 27 Z';
  const grip = 'M31 39 C30 45 30 50 32 55 C36 53 38 46 37 39 Z';
  const col = (k) => (hi === k ? RED : CAP_DARK);
  return wash(`<path d="${CTRL}" fill="${CAP}"/><path d="${trig}" fill="${col('trigger')}"/><path d="${grip}" fill="${col('grip')}"/><rect x="20" y="3" width="12" height="5" rx="2.5" fill="${col('stick')}"/>`) +
    ink(`<path d="M26 8 V13" stroke-width="3"/><rect x="20" y="3" width="12" height="5" rx="2.5" stroke-width="2"/><path d="${CTRL}"/><path d="${trig}"/><path d="${grip}" stroke-width="2"/><path d="M35 12 C35 9 40 9 40 11.5" stroke-width="1.8"/>`) +
    accent(marks);
};
const button = (t) =>
  wash(`<circle cx="32" cy="32" r="22" fill="${CAP}"/><path d="M14 40 A22 22 0 0 0 50 40 Z" fill="${CAP_DARK}" opacity="0.5"/>`) +
  ink(`<circle cx="32" cy="32" r="22"/>`) + letter(32, 41, t, 26);

// ---------- Manos (Tabler Icons, MIT; grilla 24 → 64) ----------
const T = (v) => +(v * 2.4 + 3.2).toFixed(1);
const PALM_STOP = 'M17 7.5a1.5 1.5 0 0 1 3 0v8.5a6 6 0 0 1 -6 6h-2h.208a6 6 0 0 1 -5.012 -2.7a69.74 69.74 0 0 1 -.196 -.3c-.312 -.479 -1.407 -2.388 -3.286 -5.728a1.5 1.5 0 0 1 .536 -2.022a1.867 1.867 0 0 1 2.28 .28l1.47 1.47';
const PALM_GRAB = 'M17 9.5a1.5 1.5 0 0 1 3 0v4.5a6 6 0 0 1 -6 6h-2h.208a6 6 0 0 1 -5.012 -2.7l-.196 -.3c-.312 -.479 -1.407 -2.388 -3.286 -5.728a1.5 1.5 0 0 1 .536 -2.022a1.867 1.867 0 0 1 2.28 .28l1.47 1.47';
const PALM_POINT = 'M17 11.5a1.5 1.5 0 0 1 3 0v4.5a6 6 0 0 1 -6 6h-2h.208a6 6 0 0 1 -5.012 -2.7a69.74 69.74 0 0 1 -.196 -.3c-.312 -.479 -1.407 -2.388 -3.286 -5.728a1.5 1.5 0 0 1 .536 -2.022a1.867 1.867 0 0 1 2.28 .28l1.47 1.47';
const tabler = (paths) => `<g filter="url(#i)" fill="none" stroke="${INK}" stroke-linecap="round" stroke-linejoin="round"><g transform="translate(3.2 3.2) scale(2.4)" stroke-width="1.15">${paths.map((d) => `<path d="${d}"/>`).join('')}</g></g>`;
const OPEN = ['M8 13v-7.5a1.5 1.5 0 0 1 3 0v6.5', 'M11 5.5v-2a1.5 1.5 0 1 1 3 0v8.5', 'M14 5.5a1.5 1.5 0 0 1 3 0v6.5', PALM_STOP];
const FIST = ['M8 11v-3.5a1.5 1.5 0 0 1 3 0v2.5', 'M11 9.5v-3a1.5 1.5 0 0 1 3 0v3.5', 'M14 7.5a1.5 1.5 0 0 1 3 0v2.5', PALM_GRAB];
const POINT = ['M8 13v-8.5a1.5 1.5 0 0 1 3 0v7.5', 'M11 11.5v-2a1.5 1.5 0 1 1 3 0v2.5', 'M14 10.5a1.5 1.5 0 0 1 3 0v1.5', PALM_POINT];
// Pellizco índice-pulgar: el índice se dobla hasta la yema del pulgar.
const PINCH = ['M11 12v-3.2c0 -2 -1.6 -3.3 -3.3 -2.8c-1.9 .6 -2.9 2.6 -2.6 4.6', 'M11 5.5v-2a1.5 1.5 0 1 1 3 0v8.5', 'M14 5.5a1.5 1.5 0 0 1 3 0v6.5', PALM_STOP];
// Pellizco del dedo mayor: índice estirado, el mayor doblado hasta el pulgar.
const PINCH_MIDDLE = ['M8 13v-7.5a1.5 1.5 0 0 1 3 0v6.5', 'M14 12v-3.5c0 -2.4 -2.4 -3.6 -4.6 -2.4c-2 1.1 -3.6 3 -4.1 4.9', 'M14 5.5a1.5 1.5 0 0 1 3 0v6.5', PALM_STOP];
const pinchRing = (cx = 5.2, cy = 11.2) => `<circle cx="${T(cx)}" cy="${T(cy)}" r="4" fill="none" stroke="${BRASS}" stroke-width="2.2"/>`;
const WAVES = accent('M54 10 C58 14 58 20 54 24 M58 6 C64 12 64 22 58 28', BRASS, 2.2);
const ARROWS = {
  all: 'M52 4 v16 M44 12 h16 M52 4 l-2.5 3 M52 4 l2.5 3 M52 20 l-2.5 -3 M52 20 l2.5 -3 M44 12 l3 -2.5 M44 12 l3 2.5 M60 12 l-3 -2.5 M60 12 l-3 2.5',
  side: 'M42 8 h18 M42 8 l3 -3 M42 8 l3 3 M60 8 l-3 -3 M60 8 l-3 3',
  up: 'M54 20 v-16 M54 4 l-3.5 4 M54 4 l3.5 4',
  down: 'M54 4 v16 M54 20 l-3.5 -4 M54 20 l3.5 -4',
};

// ---------- Glifos del diccionario ----------
function glyphSvgBody(file, washColor) {
  const j = JSON.parse(fs.readFileSync(file, 'utf8'));
  const st = j.strokeTemplate;
  if (!st || !st.strokes || st.strokes.length === 0) return null;
  const ar = st.sourceAspectRatio || 1;
  const strokes = st.strokes.map((s) => s.map((p) => [p.x * ar, p.y]));
  const all = strokes.flat();
  const minX = Math.min(...all.map((p) => p[0])), maxX = Math.max(...all.map((p) => p[0]));
  const minY = Math.min(...all.map((p) => p[1])), maxY = Math.max(...all.map((p) => p[1]));
  const span = Math.max(maxX - minX, maxY - minY) || 1;
  const k = 48 / span, ox = 32 - ((minX + maxX) / 2) * k, oy = 32 - ((minY + maxY) / 2) * k;
  const d = strokes.map((s) => 'M' + s.map((p) => `${(p[0] * k + ox).toFixed(1)} ${(p[1] * k + oy).toFixed(1)}`).join(' L')).join(' ');
  return {
    body: `<g filter="url(#w)"><path d="${d}" fill="none" stroke="${washColor}" stroke-width="7" stroke-linecap="round" stroke-linejoin="round" opacity="0.35"/></g>` + ink(`<path d="${d}" stroke-width="3"/>`),
    id: j.id, label: j.displayName || j.id, element: j.element,
  };
}
const LORE = JSON.parse(fs.readFileSync(path.join(root, 'Assets', '_Project', 'Data', 'Lore', 'glifos.json'), 'utf8')).glyphs || {};
const ELEMENT_WASH = { fire: FIRE, water: WATER, wind: WIND, earth: EARTH, light: FIRE_IN, crystal: '#9FC7E0' };

// ---------- Catálogo: [nombre, etiqueta, cuerpo] por grupo ----------
const G = [];
const group = (title, items) => G.push({ title, items: items.filter(Boolean) });

group('PC: teclas', [
  ...['E', 'Q', 'R', 'V', 'F', 'T', 'G', 'C', 'Z', 'X', '1', '2', '3'].map((k) => [`key_${k.toLowerCase()}`, k, bigKey(k)]),
  ['key_tab', 'Tab', wideKey('Tab', 16)], ['key_esc', 'Esc', wideKey('Esc', 16)], ['key_shift', 'Shift', wideKey('Shift', 15)],
  ['key_space', 'Espacio', wideKey('Espacio', 13)], ['key_backspace', 'Retroceso', wideKey('Retroceso', 11)], ['key_f3', 'F3', bigKey('F3')],
  ['keys_wasd', 'WASD', key(23, 6, 18, 18, 'W', 11) + key(4, 28, 18, 18, 'A', 11) + key(23, 28, 18, 18, 'S', 11) + key(42, 28, 18, 18, 'D', 11)],
  ['keys_arrows', 'Flechas', key(6, 18, 24, 26, '←', 16) + key(34, 18, 24, 26, '→', 16)],
]);
group('PC: mouse', [
  ['mouse_left', 'Clic izquierdo', mouse('left')], ['mouse_right', 'Clic derecho', mouse('right')],
  ['mouse_wheel', 'Rueda', mouse('wheel')], ['mouse_move', 'Mover el mouse', mouse('move')],
]);
group('Mandos (Quest 3)', [
  ['vr_trigger', 'Gatillo', controller('trigger', 'M9 32 h5 M10 40 l4 -2 M10 24 l4 2')],
  ['vr_grip', 'Agarre', controller('grip', 'M47 45 h6 M47 52 l5 2 M47 38 l5 -2')],
  ['vr_stick_move', 'Stick: moverse', controller('stick', 'M14 6 h-5 M9 6 l2.5 -2.5 M9 6 l2.5 2.5 M38 6 h5 M43 6 l-2.5 -2.5 M43 6 l-2.5 2.5 M54 2 v10 M54 2 l-2.5 3 M54 2 l2.5 3 M54 12 l-2.5 -3 M54 12 l2.5 -3')],
  ['vr_stick_turn', 'Stick: girar', controller('stick', 'M15 6 l-4 0 M15 6 l2 -2.5 M15 6 l2 2.5 M37 6 l4 0 M37 6 l-2 -2.5 M37 6 l-2 2.5')],
  ['vr_stick_updown', 'Stick: arriba o abajo', controller('stick', 'M54 1 v14 M54 1 l-3 3.5 M54 1 l3 3.5 M54 15 l-3 -3.5 M54 15 l3 -3.5')],
  ['vr_stick_click', 'Clic del stick', controller('stick', 'M42 1 l-5 4 M44 7 h-6 M12 1 l5 4 M10 7 h6')],
  ['vr_a', 'A', button('A')], ['vr_b', 'B', button('B')], ['vr_x', 'X', button('X')], ['vr_y', 'Y', button('Y')],
  ['vr_menu', 'Botón de menú', wash(`<circle cx="32" cy="32" r="22" fill="${CAP}"/>`) + ink(`<circle cx="32" cy="32" r="22"/><path d="M22 24 H42 M22 32 H42 M22 40 H42"/>`)],
]);
group('Manos', [
  ['hand_pinch', 'Pellizcar (usar)', tabler(PINCH) + pinchRing()],
  ['hand_pinch_move', 'Pellizcar y arrastrar (moverse)', tabler(PINCH) + pinchRing() + accent(ARROWS.all)],
  ['hand_pinch_middle', 'Pellizco con el dedo mayor', tabler(PINCH_MIDDLE) + pinchRing(5.4, 11)],
  ['hand_turn', 'Girar', tabler(PINCH_MIDDLE) + pinchRing(5.4, 11) + accent(ARROWS.side)],
  ['hand_jump', 'Saltar', tabler(PINCH_MIDDLE) + pinchRing(5.4, 11) + accent(ARROWS.up)],
  ['hand_crouch', 'Agacharse', tabler(PINCH_MIDDLE) + pinchRing(5.4, 11) + accent(ARROWS.down)],
  ['hand_fist', 'Cerrar la mano (agarrar)', tabler(FIST)],
  ['hand_open', 'Abrir la mano (soltar)', tabler(OPEN) + accent('M24 4 l-2 -3 M34 3 v-3 M44 4 l2 -3')],
  ['hand_throw', 'Abrir moviendo (arrojar)', tabler(OPEN) + accent('M2 30 h8 M4 38 h8 M2 46 h8')],
  ['hand_point', 'Señalar', tabler(POINT)],
  ['hand_teleport', 'Señalar y tocar el mayor (teletransporte)', tabler(POINT) + accent('M30 9 C40 0 54 4 57 20', BRASS, 2.2) + `<ellipse cx="57" cy="24" rx="5" ry="2.2" fill="none" stroke="${BRASS}" stroke-width="2.2"/>`],
  ['hand_draw', 'Dibujar con el índice', tabler(POINT) + accent('M4 14 C8 8 11 16 15 10 C17 7 20 8 22 11', RED, 2.4)],
  ['hand_dip', 'Mojar el índice en tinta', tabler(POINT) + `<path d="M26 0.5 C24 3.5 22.5 5.5 22.5 7 a3.5 3.5 0 0 0 7 0 C29.5 5.5 28 3.5 26 0.5Z" fill="${INKBLUE}"/>`],
  ['hand_touch', 'Tocar con el índice', tabler(POINT) + `<rect x="18" y="2" width="16" height="13" rx="2.5" fill="none" stroke="${BRASS}" stroke-width="2.2"/>`],
  ['hand_palm', 'Palma a la cara', tabler(OPEN) + WAVES],
  ['hand_menu', 'Palma a la cara y pellizco (menú)', tabler(PINCH) + pinchRing() + WAVES],
]);
group('Objetos', [
  ['obj_quill', 'Pluma',
    wash(`<path d="M52 8 C40 11 29 23 22 42 C34 38 46 27 52 8 Z" fill="${PAPER}"/><path d="M52 8 C46 18 38 26 30 32 C40 26 48 18 52 8Z" fill="${BRASS}" opacity="0.55"/><path d="M15 53 L10 60 L18 56 Z" fill="${INK}"/>`) +
    ink(`<path d="M52 8 C40 11 29 23 22 42 C34 38 46 27 52 8 Z"/><path d="M52 8 L15 53"/><path d="M15 53 L10 60 L18 56" stroke-width="2"/><path d="M42 16 L36 18 M38 22 L31 25 M35 28 L28 31 M46 20 L44 25 M40 27 L38 32" stroke-width="1.4"/>`)],
  ['obj_inkwell', 'Tintero',
    wash(`<path d="M17 31 C17 25 21 23 26 23 H38 C43 23 47 25 47 31 V52 C47 56 43 58 38 58 H26 C21 58 17 56 17 52 Z" fill="${PAPER}"/><path d="M19 40 H45 V52 C45 55 42 56 38 56 H26 C22 56 19 55 19 52 Z" fill="${INKBLUE}"/><rect x="25" y="14" width="14" height="9" rx="2" fill="${WOOD}"/>`) +
    ink(`<path d="M17 31 C17 25 21 23 26 23 H38 C43 23 47 25 47 31 V52 C47 56 43 58 38 58 H26 C21 58 17 56 17 52 Z"/><rect x="25" y="14" width="14" height="9" rx="2"/><path d="M19 40 C26 38 38 42 45 40" stroke-width="1.6"/><path d="M22 30 C22 27 24 26 26 26" stroke-width="1.6"/>`)],
  ['obj_bottle', 'Frasco de tinta',
    wash(`<path d="M26 12 H38 V18 C38 21 46 24 46 34 V52 C46 56 43 58 39 58 H25 C21 58 18 56 18 52 V34 C18 24 26 21 26 18 Z" fill="${PAPER}"/><path d="M19 40 H45 V52 C45 55 42 57 39 57 H25 C22 57 19 55 19 52 Z" fill="${ROOF}"/><rect x="25" y="5" width="14" height="8" rx="2" fill="${WOOD}"/>`) +
    ink(`<path d="M26 12 H38 V18 C38 21 46 24 46 34 V52 C46 56 43 58 39 58 H25 C21 58 18 56 18 52 V34 C18 24 26 21 26 18 Z"/><rect x="25" y="5" width="14" height="8" rx="2"/><path d="M19 40 C27 38 37 42 45 40" stroke-width="1.6"/>`)],
  ['obj_sheet', 'Lienzo',
    wash(`<path d="M12 8 H44 L52 16 V56 H12 Z" fill="${PAPER}"/>`) +
    ink(`<path d="M12 8 H44 L52 16 V56 H12 Z"/><path d="M44 8 V16 H52" stroke-width="2"/>`) + `<circle cx="32" cy="34" r="12" fill="none" stroke="${RED}" stroke-width="2" filter="url(#i)"/>`],
  ['obj_notebook', 'Libreta',
    wash(`<rect x="16" y="7" width="36" height="50" rx="3" fill="${EARTH}"/><rect x="24" y="16" width="22" height="10" rx="1.5" fill="${PAPER}"/>`) +
    ink(`<rect x="16" y="7" width="36" height="50" rx="3"/><rect x="24" y="16" width="22" height="10" rx="1.5" stroke-width="1.8"/><path d="M12 13 h8 M12 21 h8 M12 29 h8 M12 37 h8 M12 45 h8 M12 53 h8" stroke-width="2"/>`)],
  ['obj_easel', 'Caballete',
    wash(`<rect x="15" y="12" width="34" height="30" rx="1.5" fill="${PAPER}"/>`) +
    ink(`<path d="M31 6 L18 60 M33 6 L46 60 M32 6 V60"/><rect x="15" y="12" width="34" height="30" rx="1.5"/><path d="M12 43 H52"/>`) +
    `<circle cx="32" cy="27" r="9" fill="none" stroke="${RED}" stroke-width="1.8" filter="url(#i)"/>`],
  ['obj_book', 'Libro',
    wash(`<path d="M6 50 C14 47 24 47 32 52 C40 47 50 47 58 50 V54 C50 51 40 51 32 56 C24 51 14 51 6 54 Z" fill="${EARTH}"/><path d="M32 18 C24 13 14 13 8 17 V48 C14 45 24 45 32 49 Z" fill="${PAPER}"/><path d="M32 18 C40 13 50 13 56 17 V48 C50 45 40 45 32 49 Z" fill="${PAPER}"/>`) +
    ink(`<path d="M32 18 C24 13 14 13 8 17 V48 C14 45 24 45 32 49 Z"/><path d="M32 18 C40 13 50 13 56 17 V48 C50 45 40 45 32 49 Z"/><path d="M6 50 V54 C14 51 24 51 32 56 C40 51 50 51 58 54 V50"/><path d="M13 23 C18 21 23 21 27 23 M13 29 C18 27 23 27 27 29 M13 35 C18 33 23 33 27 35" stroke-width="1.4"/>`) +
    `<circle cx="44" cy="30" r="7" fill="none" stroke="${RED}" stroke-width="1.6" filter="url(#i)"/>`],
  ['obj_grimoire', 'Grimorio',
    wash(`<path d="M14 9 H46 C49 9 51 11 51 14 V54 C51 57 49 59 46 59 H14 Z" fill="#7A2E36"/><path d="M46 12 H50 V56 H46" fill="${PAPER}"/><path d="M32 20 L35 29 L44 29 L37 35 L40 44 L32 38 L24 44 L27 35 L20 29 L29 29 Z" fill="${BRASS}"/>`) +
    ink(`<path d="M14 9 H46 C49 9 51 11 51 14 V54 C51 57 49 59 46 59 H14 Z"/><path d="M14 9 V59" stroke-width="3.2"/><path d="M32 20 L35 29 L44 29 L37 35 L40 44 L32 38 L24 44 L27 35 L20 29 L29 29 Z" stroke-width="1.8"/><path d="M51 30 H56 V38 H51" stroke-width="2"/>`)],
  ['obj_box', 'Caja',
    wash(`<rect x="10" y="16" width="44" height="38" rx="2" fill="${WOOD_L}"/>`) +
    ink(`<rect x="10" y="16" width="44" height="38" rx="2"/><path d="M10 28.5 H54 M10 41.5 H54" stroke-width="1.8"/><path d="M14 50 L50 20" stroke-width="2.2"/>`)],
  ['obj_stamp', 'Sello',
    wash(`<circle cx="32" cy="12" r="7" fill="${WOOD_L}"/><path d="M28 18 H36 L38 36 H26 Z" fill="${WOOD_L}"/><rect x="14" y="36" width="36" height="10" rx="2" fill="${WOOD}"/><path d="M16 50 H48" fill="none"/>`) +
    ink(`<circle cx="32" cy="12" r="7"/><path d="M28 18 L26 36 M36 18 L38 36"/><rect x="14" y="36" width="36" height="10" rx="2"/>`) +
    `<ellipse cx="32" cy="55" rx="15" ry="4.5" fill="none" stroke="${RED}" stroke-width="2"/>`],
  ['obj_lenses', 'Lentes',
    wash(`<circle cx="19" cy="34" r="11" fill="#BFD6EA"/><circle cx="45" cy="34" r="11" fill="#BFD6EA"/>`) +
    ink(`<circle cx="19" cy="34" r="11"/><circle cx="45" cy="34" r="11"/><path d="M30 33 C31 30 33 30 34 33"/><path d="M8 32 L2 26 M56 32 L62 26"/><path d="M14 30 C15 28 17 27 19 27" stroke-width="1.6"/>`)],
  ['obj_lever', 'Palanca',
    wash(`<path d="M12 54 C12 42 52 42 52 54 Z" fill="${STONE}"/><circle cx="44" cy="12" r="6" fill="${RED}"/>`) +
    ink(`<path d="M12 54 C12 42 52 42 52 54 Z"/><path d="M32 47 L43 15" stroke-width="3.2"/><circle cx="44" cy="12" r="6"/><path d="M8 54 H56"/>`)],
  ['obj_door', 'Puerta',
    wash(`<path d="M16 58 V26 C16 13 48 13 48 26 V58 Z" fill="${WOOD_L}"/>`) +
    ink(`<path d="M16 58 V26 C16 13 48 13 48 26 V58 Z"/><path d="M27 17 V58 M37 17 V58" stroke-width="1.6"/><path d="M10 58 H54"/><circle cx="42" cy="40" r="2.2" fill="${INK}"/>`)],
  ['obj_target', 'Diana',
    wash(`<circle cx="32" cy="32" r="24" fill="${PAPER}"/><circle cx="32" cy="32" r="16" fill="${RED}" opacity="0.8"/><circle cx="32" cy="32" r="8" fill="${PAPER}"/>`) +
    ink(`<circle cx="32" cy="32" r="24"/><circle cx="32" cy="32" r="16" stroke-width="2"/><circle cx="32" cy="32" r="8" stroke-width="2"/><circle cx="32" cy="32" r="1.5" fill="${INK}"/>`)],
  ['obj_rock', 'Roca',
    wash(`<path d="M8 50 L14 30 L26 18 L42 20 L54 34 L56 50 Z" fill="${STONE}"/>`) +
    ink(`<path d="M8 50 L14 30 L26 18 L42 20 L54 34 L56 50 Z"/><path d="M26 18 L30 34 L14 30 M30 34 L42 20 M30 34 L44 50" stroke-width="1.6"/>`)],
  ['obj_cloth', 'Tela',
    wash(`<path d="M12 12 H52 C50 26 54 40 50 56 C42 52 36 58 28 54 C22 51 18 56 12 54 C16 40 10 26 12 12 Z" fill="#C8605F"/>`) +
    ink(`<path d="M6 12 H58" stroke-width="3"/><path d="M12 12 C10 26 16 40 12 54 C18 56 22 51 28 54 C36 58 42 52 50 56 C54 40 50 26 52 12"/><path d="M24 14 C22 28 26 40 24 52 M38 14 C40 28 36 40 38 54" stroke-width="1.5"/>`)],
  ['obj_eraser', 'Goma',
    wash(`<path d="M10 40 L34 16 L54 36 L30 60 Z" fill="#E7A3A3"/><path d="M10 40 L22 28 L42 48 L30 60 Z" fill="${PAPER}"/>`) +
    ink(`<path d="M10 40 L34 16 L54 36 L30 60 Z"/><path d="M22 28 L42 48"/>`)],
  ['obj_belt', 'Cinturón',
    wash(`<path d="M4 26 C20 34 44 34 60 26 V36 C44 44 20 44 4 36 Z" fill="${EARTH}"/><rect x="40" y="38" width="14" height="16" rx="3" fill="${WOOD_L}"/>`) +
    ink(`<path d="M4 26 C20 34 44 34 60 26 M4 36 C20 44 44 44 60 36"/><rect x="24" y="28" width="14" height="14" rx="2" stroke="${BRASS}" stroke-width="2.6"/><path d="M31 30 V40" stroke="${BRASS}"/><rect x="40" y="38" width="14" height="16" rx="3"/>`)],
]);
group('Destinos', [
  ['dest_tower', 'Torre',
    wash(`<path d="M22 26 H42 V58 H22 Z" fill="#CDBB9A"/><path d="M17 27 L32 4 L47 27 Z" fill="${ROOF}"/><path d="M28 58 V49 C28 45 36 45 36 49 V58 Z" fill="${WOOD}"/>`) +
    ink(`<path d="M22 27 V58 H42 V27"/><path d="M17 27 L32 4 L47 27 Z"/><path d="M28 58 V49 C28 45 36 45 36 49 V58"/><rect x="29" y="33" width="6" height="8" rx="3" stroke-width="1.8"/><path d="M14 58 H50" stroke-width="2"/>`)],
  ['dest_nexus', 'Nexo',
    wash(`<circle cx="32" cy="32" r="24" fill="${PAPER}"/><path d="M32 8 L37 27 L56 32 L37 37 L32 56 L27 37 L8 32 L27 27 Z" fill="${BRASS}"/>`) +
    ink(`<circle cx="32" cy="32" r="24"/><path d="M32 8 L37 27 L56 32 L37 37 L32 56 L27 37 L8 32 L27 27 Z"/><circle cx="32" cy="32" r="3" fill="${INK}"/>`)],
  ['dest_lab', 'Laboratorio',
    wash(`<path d="M26 8 H38 V24 L52 52 C54 56 51 59 47 59 H17 C13 59 10 56 12 52 L26 24 Z" fill="${PAPER}"/><path d="M19 40 H45 L51 52 C53 56 50 58 47 58 H17 C14 58 11 56 13 52 Z" fill="${WATER}"/>`) +
    ink(`<path d="M26 8 H38 M27 8 V24 L12 52 C10 56 13 59 17 59 H47 C51 59 54 56 52 52 L37 24 V8"/><circle cx="28" cy="48" r="2.5" stroke-width="1.6"/><circle cx="36" cy="44" r="1.8" stroke-width="1.4"/>`)],
  ['dest_archive', 'Archivo',
    wash(`<path d="M8 24 C14 10 50 10 56 24 Z" fill="${ROOF}" opacity="0.7"/><rect x="8" y="50" width="48" height="8" fill="${STONE}"/>`) +
    ink(`<path d="M8 24 C14 10 50 10 56 24 Z"/><path d="M6 24 H58 M6 50 H58 M6 58 H58"/><path d="M14 26 V50 M26 26 V50 M38 26 V50 M50 26 V50" stroke-width="3"/>`)],
  ['dest_water', 'Agua',
    wash(`<path d="M32 7 C24 21 16 31 16 42 C16 52 24 58 32 58 C40 58 48 52 48 42 C48 31 40 21 32 7 Z" fill="${WATER}"/>`) +
    ink(`<path d="M32 7 C24 21 16 31 16 42 C16 52 24 58 32 58 C40 58 48 52 48 42 C48 31 40 21 32 7 Z"/><path d="M23 42 C23 48 27 51 31 52" stroke="${PAPER}" stroke-width="2.4"/>`)],
  ['dest_earth', 'Tierra',
    wash(`<path d="M6 54 L14 30 L28 16 L44 20 L58 38 L58 54 Z" fill="${EARTH}"/><path d="M8 46 C22 42 40 46 58 44 V54 H6 Z" fill="#6E4A2A"/>`) +
    ink(`<path d="M6 54 L14 30 L28 16 L44 20 L58 38 L58 54 Z"/><path d="M11 40 C24 36 40 40 57 38 M8 47 C22 43 40 47 58 45" stroke-width="1.6"/>`)],
  ['dest_fire', 'Fuego',
    wash(`<path d="M32 5 C37 17 48 24 46 40 C45 52 38 58 32 58 C24 58 18 52 18 42 C18 32 26 28 26 17 C30 23 30 27 32 30 C34 22 34 13 32 5 Z" fill="${FIRE}"/><path d="M32 30 C36 37 40 41 39 48 C38 53 35 56 32 56 C28 56 25 53 25 48 C25 43 29 40 29 35 C31 38 31 40 32 41 Z" fill="${FIRE_IN}"/>`) +
    ink(`<path d="M32 5 C37 17 48 24 46 40 C45 52 38 58 32 58 C24 58 18 52 18 42 C18 32 26 28 26 17 C30 23 30 27 32 30 C34 22 34 13 32 5 Z"/>`)],
  ['dest_wind', 'Viento',
    wash(`<circle cx="32" cy="32" r="24" fill="${WIND}" opacity="0.55"/>`) +
    ink(`<path d="M6 24 H38 C46 24 48 14 41 12 C36 11 34 16 36 18"/><path d="M4 34 H50 C58 34 59 46 51 47 C46 48 44 43 46 41"/><path d="M10 44 H30 C36 44 37 52 32 53"/>`)],
  ['dest_shops', 'Tiendas',
    wash(`<path d="M8 22 L14 10 H50 L56 22 Z" fill="${PAPER}"/><path d="M14 10 L12 22 H20 L22 10 Z M30 10 L28 22 H36 L34 10 Z M46 10 L44 22 H52 L50 10 Z" fill="${RED}"/><rect x="12" y="38" width="40" height="18" fill="${WOOD_L}"/>`) +
    ink(`<path d="M8 22 L14 10 H50 L56 22 Z"/><path d="M8 22 C10 27 14 27 16 22 C18 27 22 27 24 22 C26 27 30 27 32 22 C34 27 38 27 40 22 C42 27 46 27 48 22 C50 27 54 27 56 22" stroke-width="1.8"/><path d="M12 26 V56 M52 26 V56"/><rect x="12" y="38" width="40" height="18"/>`)],
  ['dest_portal', 'Portal',
    wash(`<circle cx="32" cy="32" r="24" fill="${ROOF}" opacity="0.35"/><circle cx="32" cy="32" r="14" fill="#C9B6E6" opacity="0.8"/>`) +
    ink(`<circle cx="32" cy="32" r="24"/><circle cx="32" cy="32" r="18" stroke-width="1.6"/>`) +
    `<g fill="${BRASS}"><circle cx="32" cy="11" r="3"/><circle cx="50" cy="42" r="3"/><circle cx="14" cy="42" r="3"/></g>`],
]);

// Glifos: todos los del diccionario (sigilos y signos), con el color de su elemento.
for (const [sub, title] of [['sigils', 'Sigilos (del diccionario)'], ['signs', 'Signos (del diccionario)']]) {
  const items = [];
  for (const f of fs.readdirSync(path.join(dict, sub)).filter((n) => n.endsWith('.json')).sort()) {
    const g = glyphSvgBody(path.join(dict, sub, f), BRASS);
    if (!g) continue;
    const wc = ELEMENT_WASH[g.element] || (sub === 'sigils' ? BLUE : BRASS);
    const body = g.body.replace(`stroke="${BRASS}"`, `stroke="${wc}"`);
    items.push([`glyph_${g.id.replace(/[^a-z0-9]+/gi, '_').toLowerCase()}`, (LORE[g.id] && LORE[g.id].name) || g.label, body]);
  }
  group(title, items);
}

// ---------- Salidas ----------
const wrap = (body, px = 64) => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64" width="${px}" height="${px}">${DEFS}${body}</svg>`;
const svgOut = path.join(here, 'svg');
fs.mkdirSync(svgOut, { recursive: true });
for (const f of fs.readdirSync(svgOut)) if (f.endsWith('.svg')) fs.unlinkSync(path.join(svgOut, f));
const all = G.flatMap((g) => g.items);
const seen = new Set();
for (const [name, , body] of all) {
  if (seen.has(name)) throw new Error('nombre repetido: ' + name);
  seen.add(name);
  fs.writeFileSync(path.join(svgOut, name + '.svg'), wrap(body) + '\n');
}

const rel = (p) => path.relative(here, path.join(root, p)).replace(/\\/g, '/');
const fonts = `@font-face{font-family:Lora;src:url(${rel('Assets/_Project/Art/Fonts/Lora-Regular.ttf')})} @font-face{font-family:Nunito;src:url(${rel('Assets/_Project/Art/Fonts/Nunito-Regular.ttf')})}`;

// Hoja de revisión (todos, con nombre para Tamara y el id que usa el juego).
let sheet = `<!doctype html><meta charset="utf-8"><style>${fonts}
body{margin:0;background:#E9DDBB;font-family:Nunito,sans-serif;color:${INK};width:1400px}
.sheet{padding:24px 32px} h1{font-family:Lora;margin:0 0 4px;font-size:28px} .sub{margin:0 0 12px;font-size:14px}
.group{margin:10px 0;padding:8px 12px 4px;background:${PAPER};border:2px solid #CDB584;border-radius:10px}
.gname{font-family:Lora;font-weight:700;font-size:18px;margin-bottom:4px} .row{display:flex;flex-wrap:wrap;gap:6px 4px}
.cell{text-align:center;width:124px;font-size:12px;line-height:1.15;padding-bottom:6px} .id{opacity:.55;font-size:10px}
</style><div class="sheet"><h1>Íconos de información · set completo</h1>
<p class="sub">${all.length} íconos, tinta sobre pergamino. Debajo de cada uno: qué es y su nombre en el atlas. Manos calcadas de Tabler Icons (MIT). Glifos sacados del diccionario.</p>`;
for (const g of G) {
  sheet += `<div class="group"><div class="gname">${g.title}</div><div class="row">`;
  for (const [name, label, body] of g.items) sheet += `<div class="cell">${wrap(body, 72)}<div>${label}</div><div class="id">${name}</div></div>`;
  sheet += `</div></div>`;
}
fs.writeFileSync(path.join(here, 'sheet.html'), sheet + '</div>');

// Atlas: grilla de celdas de 128 px, fondo transparente; manifiesto con la posición de cada uno (origen arriba a la izquierda).
const CELL = 128, COLS = 16, rows = Math.ceil(all.length / COLS);
let atlas = `<!doctype html><meta charset="utf-8"><style>${fonts}
html,body{margin:0;background:transparent} .g{display:grid;grid-template-columns:repeat(${COLS},${CELL}px);grid-auto-rows:${CELL}px;width:${COLS * CELL}px}
.g svg{display:block}</style><div class="g">`;
const sprites = all.map(([name], i) => ({ name, x: (i % COLS) * CELL, y: Math.floor(i / COLS) * CELL }));
for (const [, , body] of all) atlas += wrap(body, CELL);
fs.writeFileSync(path.join(here, 'atlas.html'), atlas + '</div>');
fs.mkdirSync(atlasDir, { recursive: true });
const labels = Object.fromEntries(all.map(([n, l]) => [n, l]));
fs.writeFileSync(path.join(atlasDir, 'InfoIcons.json'), JSON.stringify({
  cell: CELL, cols: COLS, width: COLS * CELL, height: rows * CELL,
  sprites: sprites.map((s) => ({ ...s, label: labels[s.name] })),
}, null, 1) + '\n');
console.log(`ok ${all.length} íconos · atlas ${COLS * CELL}x${rows * CELL}`);
