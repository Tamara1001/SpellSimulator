// textos24: mide los textos nuevos de la tanda (tiendas, juguetes, campana y carteles en español) con la fuente real (Lora SDF) y el auto-size de TMP.
// Uso (desde la raiz): node Tools/pendiente/textos24/medir24.mjs [raizDelArbolConElParche]. Las funciones de layout son las de textos23/medir.mjs.
import fs from 'node:fs';
import path from 'node:path';

const ROOT = (process.argv[2] || '.').replace(/\\/g, '/');
const rd = (p) => fs.readFileSync(path.join(ROOT, p), 'utf8').replace(/\r/g, '');

// ---------------------------------------------------------------- fuente
const FONT = fs.readFileSync('Assets/_Project/Resources/Fonts/Lora SDF.asset', 'utf8').replace(/\r/g, '');
const num = (re) => parseFloat(FONT.match(re)[1]);
const pointSize = num(/m_PointSize: ([\d.]+)/), lineHeight = num(/m_LineHeight: ([\d.]+)/), boldSpacing = num(/boldSpacing: ([\d.]+)/);
const adv = new Map();
for (const m of FONT.matchAll(/- m_Index: (\d+)\n    m_Metrics:\n(?:      .*\n){4}      m_HorizontalAdvance: ([\d.]+)/g)) adv.set(+m[1], +m[2]);
const charAdv = new Map();
for (const m of FONT.matchAll(/m_Unicode: (\d+)\n    m_GlyphIndex: (\d+)/g)) charAdv.set(+m[1], adv.get(+m[2]) ?? 0);
const missing = new Set();
function advOf(ch) {
  const a = charAdv.get(ch.codePointAt(0));
  if (a === undefined) { missing.add(ch); return pointSize * 0.5; }
  return a;
}

// ---------------------------------------------------------------- layout TMP (TextMeshPro 3D: escala = fontSize / pointSize * 0.1)
// Devuelve renglones de tokens {w (en unidades de fontSize=1), space}
function parse(text) {
  const lines = [[]];
  let bold = 0, size = [1];
  let i = 0, word = { w: 0, sz: 1 };
  const flush = (space) => { const L = lines[lines.length - 1]; if (word.w > 0 || space) L.push({ w: word.w, sz: word.sz, space }); word = { w: 0, sz: 1 }; };
  while (i < text.length) {
    const c = text[i];
    if (c === '<') {
      const end = text.indexOf('>', i);
      const tag = text.slice(i + 1, end).toLowerCase();
      if (tag === 'b') bold++; else if (tag === '/b') bold--;
      else if (tag.startsWith('size=')) size.push(parseFloat(tag.slice(5)) / (tag.endsWith('%') ? 100 : 1));
      else if (tag === '/size') size.pop();
      else if (tag.startsWith('sprite')) { word.w += 0.115 * size[size.length - 1]; /* ~1,15 em (em = 0,1 m a letra 1) */ word.sz = Math.max(word.sz, size[size.length - 1]); }
      i = end + 1; continue;
    }
    if (c === '\n') { flush(false); lines.push([]); i++; continue; }
    const s = size[size.length - 1];
    let w = advOf(c) / pointSize * 0.1 * s;
    if (bold > 0) w += boldSpacing * 0.001 * s;
    if (c === ' ') { flush(false); lines[lines.length - 1].push({ w, sz: s, space: true }); i++; continue; }
    word.w += w; word.sz = Math.max(word.sz, s); i++;
  }
  flush(false);
  return lines;
}

/** Con tamaño fs: renglones finales (con cortes automaticos si wrap), ancho maximo y alto. */
function layout(lines, fs, rectW, wrap) {
  let out = 0, auto = 0, maxW = 0, height = 0, brokenWord = false;
  for (const L of lines) {
    let x = 0, lineSz = 1, count = 1;
    for (const t of L) {
      const w = t.w * fs;
      if (!t.space && wrap && x > 0 && x + w > rectW) { count++; auto++; x = 0; }
      if (t.space && x === 0 && count > 1) continue;
      if (!t.space && w > rectW) brokenWord = true;
      x += w; maxW = Math.max(maxW, x); lineSz = Math.max(lineSz, t.sz);
    }
    out += count; height += count * lineHeight / pointSize * 0.1 * fs * lineSz;
  }
  return { lines: out, auto, maxW, height, brokenWord };
}

function autosize(text, rectW, rectH, fontMax, wrap, fontMin = 0.2) {
  const lines = parse(text);
  let fs = fontMax, r;
  for (; fs >= fontMin; fs = +(fs - 0.01).toFixed(3)) {
    r = layout(lines, fs, rectW, wrap);
    if (r.height <= rectH && (wrap ? !r.brokenWord : r.maxW <= rectW)) break;
  }
  fs = Math.max(fs, fontMin);
  r = layout(lines, fs, rectW, wrap);
  // Tamaño en que los renglones escritos entran sin que TMP corte ninguno.
  let clean = fontMax;
  for (; clean >= fontMin; clean = +(clean - 0.01).toFixed(3)) {
    const c = layout(lines, clean, rectW, false);
    if (c.maxW <= rectW && c.height <= rectH) break;
  }
  return { fs, auto: r.auto, clean: Math.max(clean, 0), lines: lines.length };
}

// ---------------------------------------------------------------- iconos23 (copia de SignIconMath.IconSize y SignIcons.Add)
const SIM = rd('Assets/_Project/Scripts/World/SignIconMath.cs');
const iconTable = [...SIM.matchAll(/Pair\("([^"]+)", new SignIconSet\(([^)]*)\)\)/g)].map(m => ({ key: m[1], big: /, true$/.test(m[2].trim()), arrow: /SignArrow\.(Up|Down)/.test(m[2]) }));
function iconOf(name) {
  for (const e of iconTable) if (!e.key.endsWith('*') && e.key === name) return e;
  for (const e of iconTable) if (e.key.endsWith('*') && name.startsWith(e.key.slice(0, -1))) return e;
  return null;
}
function iconWidth(name, w, h) {
  const e = iconOf(name);
  if (!e) return 0;
  const max = e.big ? h - 0.05 : Math.min(h - 0.08, 0.32);
  const size = Math.max(0, Math.min(max, w * 0.4));
  if (size < 0.1) return 0;
  let used = 0.05 + size + 0.04;
  if (e.arrow) used += size * 0.32 + 0.04;
  return used;
}

function unescape(s) { return s.replace(/\\(.)/g, (_, c) => c === 'n' ? '\n' : c); }
const rich = (t) => t.replace(/\[([^\]]+)\]/g, '<b>$1</b>');
const rows = [];
function m(where, name, text, w, h, fontMax, fontMin = 0.2, icon = 0) {
  const r = autosize(rich(text), w - icon, h, fontMax, false, fontMin);
  rows.push({ where, name, fs: r.fs, ok: r.clean >= Math.min(fontMax, 0.4) * 0.999 || r.clean >= 0.4, text });
}
const MR = rd('Assets/_Project/Editor/Map/MapRestocker.cs');
// Notas del fondo: tablero 1,6 x 0,5, texto (1,52 - ícono) x 0,42, letra hasta 0,75.
for (const x of MR.matchAll(/Note\((?:penShop|canvasShop|shop), "(Shop_Note_\w+)", "([^"]+)"(?:, "([^"]+)")?\)/g)) {
  const iw = iconWidth(x[1], 1.6, 0.5); const tw = 1.52 - (iw > 0 ? iw - 0.04 : 0);
  m('tienda', x[1], unescape(x[2]), tw, 0.42, 0.75);
  if (x[3]) m('tienda', x[1] + ' (VR)', unescape(x[3]), tw, 0.42, 0.75);
}
// Títulos: cara de 1,34 x 0,2, letra hasta 0,95, en negrita.
for (const x of MR.matchAll(/Frame\(\w+, "\w+", "([^"]+)"/g)) m('título', x[1], '<b>' + x[1] + '</b>', 1.34, 0.2, 0.95);
// Plaquitas: rect (ancho - 0,03) x 0,18, letra hasta 0,65 (dos renglones).
const plaques = [
  ...['Pluma fina\n4 mm', 'Pluma media\n8 mm', 'Pluma gruesa\n20 mm', 'Pluma de cincel\n40 mm', 'Pluma de cartel\n80 mm'].map(t => [t, 0.44]),
  ['Tinta\nla de siempre', 0.7], ['Poderosa\n×2,5 de potencia', 0.7], ['Resistente\nsirve bajo el agua', 0.7],
  ['Sello S\n8 cm', 0.52 - 0.02], ['Sello M\n20 cm', 0.5], ['Sello XXL\n140 cm', 0.6],
  ['Runa de piedra\n26 cm', 0.5], ['Runa de metal\n30 cm', 0.5], ['Runa de oro\n18 cm', 0.5],
  ['Libreta S\n30×40 cm', 0.42], ['Hoja S rect.\n30×40 cm', 0.42], ['Hoja M rect.\n50×70 cm', 0.56], ['Hoja L rect.\n100×140 cm', 0.6],
];
for (const [t, w] of plaques) m('plaquita', t.split('\n')[0], t, w - 0.03, 0.18, 0.65);
// Juguetes: tablita 0,62 x 0,24, texto 0,58 x 0,22, letra 0,12 a 0,42.
const TC = rd('Assets/_Project/Scripts/World/Map/TutorialChallenges.cs');
for (const x of TC.matchAll(/Id = "(toy\.\w+)"[\s\S]*?Hint = "([^"]+)"/g)) m('juguete', x[1], unescape(x[2]), 0.58, 0.22, 0.42, 0.12);
// Campana: tablero 1 x 0,55, texto (0,95 - ícono) x 0,5, letra hasta 0,7.
const TS = rd('Assets/_Project/Editor/Map/MapTutorialStations.cs');
const bell = TS.match(/DeviceText>\(\)\.Setup\(label, "([^"]+)", "([^"]+)"\)/);
const biw = iconWidth('Toy_BellSign', 1.0, 0.55);
m('campana', 'Toy_BellSign (PC)', unescape(bell[1]), 1.0 - biw - 0.04, 0.5, 0.7, 0.2);
m('campana', 'Toy_BellSign (VR)', unescape(bell[2]), 1.0 - biw - 0.04, 0.5, 0.7, 0.2);
// Carteles de afuera que estaban en inglés (CanvasDesigns.Sign: 0,95 x 0,5 menos el ícono, letra hasta 0,7).
const MS = rd('Assets/_Project/Editor/Map/MapStructures.cs');
for (const [name, mark] of [['Sign_EarthShop_4', '"4 · Romper"'], ['Sign_WaterLab_3', '"2 · Dispersión"']]) {
  const at = MS.indexOf(mark); const seg = MS.slice(at, MS.indexOf(');', at));
  const parts = [...seg.matchAll(/"((?:[^"\\]|\\.)*)"/g)].map(p => unescape(p[1]));
  const iw = iconWidth(name, 1.0, 0.55);
  m('afuera', name, '<b>' + parts[0] + '</b>\n' + parts.slice(1).join(''), 1.0 - iw - 0.04, 0.5, 0.7);
}
const iwCab = iconWidth('Sign_Struct_Cabin_1', 1.0, 0.55), iwNd = iconWidth('Sign_NoDamage', 1.0, 0.55);
m('afuera', 'Sign_Struct_Cabin_1', '<b>Cabaña del norte</b>\nMesa con tinta\ny papeles', 1.0 - iwCab - 0.04, 0.5, 0.7);
m('afuera', 'Sign_Struct_Cabin_2', '<b>Cabaña del bosque</b>\nMesa con tinta,\npapeles y un libro', 1.0 - iwCab - 0.04, 0.5, 0.7);
m('afuera', 'Sign_NoDamage', '<b>Sin daño</b>\nBajala: sin daño\nSubila: con daño', 1.0 - iwNd - 0.04, 0.5, 0.7);

const bad = rows.filter(r => !r.ok || r.fs < 0.3);
console.log(rows.length + ' textos; ' + bad.length + ' con letra < 0,3 o sin entrar. Letra = fontSize de TMP (1 = 10 cm de em).');
for (const r of rows) console.log((r.ok && r.fs >= 0.3 ? 'ok   ' : 'MAL  ') + ' letra ' + r.fs.toFixed(2) + '  ' + r.where.padEnd(9) + r.name.padEnd(24) + '| ' + r.text.replace(/\n/g, ' ⏎ ').replace(/<[^>]+>/g, ''));
if (missing.size) console.log('sin glifo en Lora: ' + [...missing].join(' '));
