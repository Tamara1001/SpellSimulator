// Mide, sin Unity, todos los textos TextMeshPro 3D de la escena contra su contenedor (el rectángulo del texto) y lista los que se salen.
// Uso (desde cualquier carpeta): node Tools/medir_textos.mjs [--todo] [--filtro=LabLaunch] [--antes] [ruta/de/otra/escena.unity]
//   Mide como queda en el juego, con el ajuste de runtime.  --todo: lista también los que entran.  --antes: como si no existiera el ajuste de runtime (WorldTextFit).  --filtro: solo esos nombres.
// Además del texto guardado prueba los que se escriben en Play: DeviceText, VrTutorialTexts, avisos de salteo, leyenda de LANZAR, ayudas y
// lecturas del laboratorio (tabla VARIANTES). Letra = fontSize de TMP 3D (1 = 10 cm de em); los avances salen de los SDF de Resources/Fonts.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const args = process.argv.slice(2);
const ALL = args.includes('--todo'), BEFORE = args.includes('--antes');
const FILTER = (args.find(a => a.startsWith('--filtro=')) || '').slice(9);
const SCENE = args.find(a => !a.startsWith('--')) || path.join(ROOT, 'Assets/_Project/Scenes/Pradera.unity');
const rd = p => fs.readFileSync(path.join(ROOT, p), 'utf8').replace(/\r/g, '');
const cs = p => rd('Assets/_Project/Scripts/' + p);

// ---------------------------------------------------------------- fuentes
function loadFont(file) {
  const s = rd(file), num = re => parseFloat(s.match(re)[1]);
  const adv = new Map(), chars = new Map();
  for (const m of s.matchAll(/- m_Index: (\d+)\n    m_Metrics:\n(?:      .*\n){4}      m_HorizontalAdvance: ([\d.]+)/g)) adv.set(+m[1], +m[2]);
  for (const m of s.matchAll(/m_Unicode: (\d+)\n    m_GlyphIndex: (\d+)/g)) chars.set(+m[1], adv.get(+m[2]) ?? 0);
  return { ps: num(/m_PointSize: ([\d.]+)/), lh: num(/m_LineHeight: ([\d.]+)/), asc: num(/m_AscentLine: ([-\d.]+)/), desc: num(/m_DescentLine: ([-\d.]+)/),
    cap: num(/m_CapLine: ([\d.]+)/), bold: num(/boldSpacing: ([\d.]+)/), chars };
}
const FONTS = {}, dir = 'Assets/_Project/Resources/Fonts/';
for (const f of ['Lora', 'Nunito', 'CaveatBrush', 'Symbols'])
  FONTS[rd(`${dir}${f} SDF.asset.meta`).match(/guid: (\w+)/)[1]] = { name: f, ...loadFont(`${dir}${f} SDF.asset`) };
const SYMBOLS = Object.values(FONTS).find(f => f.name === 'Symbols'), NUNITO = Object.values(FONTS).find(f => f.name === 'Nunito');
const missing = new Set();

/** Renglones de palabras con su ancho a letra 1 (m). Negrita de TMP: boldSpacing * 0,001 m por carácter a letra 1. */
function parse(text, font, style) {
  const lines = [[]]; lines[0].sz = 0; let bold = style & 1 ? 1 : 0, sizes = [1], word = 0, has = false;
  const caps = style & 32, upper = style & 16;   // SmallCaps / UpperCase
  const flush = () => { if (has) lines.at(-1).push({ w: word, space: false }); word = 0; has = false; };
  for (let i = 0; i < text.length;) {
    const c = String.fromCodePoint(text.codePointAt(i)), sz = sizes.at(-1);
    if (c === '<') {
      const end = text.indexOf('>', i), tag = end < 0 ? '' : text.slice(i + 1, end).toLowerCase();
      if (/^\/?(b|i|u|color|size|sprite|line-height|alpha|mark|sup|sub|nobr|align|font)\b/.test(tag) || tag.startsWith('#')) {
        if (tag === 'b') bold++; else if (tag === '/b') bold = Math.max(style & 1 ? 1 : 0, bold - 1);
        else if (tag.startsWith('size=')) sizes.push(parseFloat(tag.slice(5)) / (tag.endsWith('%') ? 100 : 1));
        else if (tag === '/size') sizes.pop();
        else if (tag.startsWith('sprite')) { word += 0.115 * sz; has = true; }   // ícono de InfoIcons ≈ 1,15 em
        i = end + 1; continue;
      }
    }
    i += c.length;
    if (c === '\n') { flush(); if (!lines.at(-1).sz) lines.at(-1).sz = sz; lines.push([]); lines.at(-1).sz = 0; continue; }
    if (c !== ' ' || !lines.at(-1).sz) lines.at(-1).sz = Math.max(lines.at(-1).sz, sz);   // TMP: el alto lo da el primer carácter y los visibles
    let g = c, k = 1;
    if (upper) g = c.toUpperCase();
    if (caps && c !== c.toUpperCase()) { g = c.toUpperCase(); k = 0.8; }
    let f = font, a = f.chars.get(g.codePointAt(0));
    if (a === undefined) { f = SYMBOLS; a = f.chars.get(g.codePointAt(0)); }
    if (a === undefined) { f = NUNITO; a = f.chars.get(g.codePointAt(0)); }
    if (a === undefined) { missing.add(g); a = f.ps * 0.5; }
    const w = (a / f.ps * 0.1 * k + (bold > 0 ? f.bold * 0.001 : 0)) * sz;
    if (c === ' ') { flush(); lines.at(-1).push({ w, space: true }); } else { word += w; has = true; }
  }
  flush();
  for (const L of lines) L.sz ||= sizes.at(-1);
  return lines;
}

/** Ancho y alto del texto a letra fs (m) en un rectángulo de ancho w; parte por palabras si wrap (igual que TMP). */
function layout(lines, font, fs_, w, wrap) {
  let n = 0, maxW = 0, units = 0;   // units: renglones pesados por su <size>
  for (const L of lines) {
    let x = 0, solid = 0; n++; units += L.sz;
    for (const t of L) {
      const tw = t.w * fs_;
      if (!t.space && wrap && x > 0 && x + tw > w + 1e-4) { n++; units += L.sz; x = 0; }
      if (t.space && x === 0) continue;
      x += tw; if (!t.space) solid = x;
      maxW = Math.max(maxW, solid);
    }
  }
  const em = 0.1 * fs_ / font.ps;
  return { w: maxW, h: ((font.asc - font.desc) + (units - 1) * font.lh) * em, lines: n };
}
/** Auto-size de TMP: busca de a 0,05 (TextMeshPro.cs), entre min y max. */
function autosize(lines, font, min, max, w, h, wrap) {
  const ok = f => { const r = layout(lines, font, f, w, wrap); return r.w <= w + 1e-4 && r.h <= h + 1e-4; };
  let hi = max, lo = min, f = max;
  for (let k = 0; k < 100; k++) {
    if (!ok(f) && f > min) { hi = f; f = Math.max(Math.trunc((f - Math.max((f - lo) / 2, 0.05)) * 20 + 0.5) / 20, min); continue; }
    if (hi - lo > 0.051 && f < max) { lo = f; f = Math.min(Math.trunc((f + Math.max((hi - f) / 2, 0.05)) * 20 + 0.5) / 20, max); continue; }
    break;
  }
  return f;
}

// ---------------------------------------------------------------- escena
function yamlString(block, key) {
  const m = block.match(new RegExp(`^  ${key}: (.*(?:\\n(?: {4,}.*|))*)`, 'm'));
  if (!m) return '';
  let v = m[1].replace(/\n+$/, '');
  if (v[0] === "'") return v.slice(1, v.lastIndexOf("'")).replace(/''/g, "'").replace(/\n((?: *\n)*) */g, (_, b) => b ? '\n'.repeat(b.split('\n').length - 1) : ' ');
  if (v[0] === '"') {
    v = v.slice(1, v.lastIndexOf('"')).replace(/\\\n */g, '').replace(/\n((?: *\n)*) */g, (_, b) => b ? '\n'.repeat(b.split('\n').length - 1) : ' ');
    return v.replace(/\\(x[0-9A-Fa-f]{2}|u[0-9A-Fa-f]{4}|U[0-9A-Fa-f]{8}|.)/g, (_, e) => e.length > 1 ? String.fromCodePoint(parseInt(e.slice(1), 16)) : { n: '\n', t: '\t' }[e] ?? e);
  }
  return v.replace(/\n */g, ' ');
}
const go = new Map(), tr = new Map(), texts = [], device = new Map();
for (const d of fs.readFileSync(SCENE, 'utf8').replace(/\r/g, '').split(/^--- /m)) {
  const head = d.match(/^!u!(\d+) &(-?\d+)/); if (!head) continue;
  const owner = d.match(/m_GameObject: \{fileID: (-?\d+)\}/)?.[1];
  if (head[1] === '1') go.set(head[2], { name: yamlString(d, 'm_Name'), active: !/m_IsActive: 0/.test(d) });
  else if (head[1] === '4' || head[1] === '224') {
    const v = (k, n) => { const m = d.match(new RegExp(`${k}: \\{([^}]*)\\}`)); return m ? m[1].split(',').map(p => +p.split(':')[1]).slice(0, n) : null; };
    tr.set(owner, { id: head[2], father: d.match(/m_Father: \{fileID: (-?\d+)\}/)?.[1], pos: v('m_LocalPosition', 3), scale: v('m_LocalScale', 3), size: v('m_SizeDelta', 2), anch: v('m_AnchoredPosition', 2), piv: v('m_Pivot', 2), rot: v('m_LocalRotation', 4) });
  } else if (head[1] === '114') {
    if (/m_fontSizeMin:/.test(d)) texts.push({ id: head[2], owner, d });
    else if (/^  controllers: /m.test(d) && /^  hands: /m.test(d))
      device.set(d.match(/label: \{fileID: (-?\d+)\}/)?.[1], ['pc', 'controllers', 'hands'].map(k => yamlString(d, k)).filter(Boolean));
  }
}
const byTr = new Map([...tr].map(([o, t]) => [t.id, o]));
const chain = o => { const out = []; for (let k = 0; o && k < 12; k++) { out.push(o); o = byTr.get(tr.get(o)?.father); } return out; };

// ---------------------------------------------------------------- textos que cambian en Play
const unq = s => s.replace(/\\(.)/g, (_, c) => c === 'n' ? '\n' : c);
const strings = s => [...s.matchAll(/"((?:[^"\\]|\\.)*)"/g)].map(m => unq(m[1]));
const rich = t => t.replace(/\[([^\]]+)\]/g, (_, n) => (/^Gatillo de (abajo|arriba)$/.test(n) ? '<sprite=0> ' : '') + '<b>' + n + '</b>');
const vr = {};
for (const m of cs('World/VrTutorialTexts.cs').matchAll(/\{ "(Note_Tutorial_\w+)", "((?:[^"\\]|\\.)*)" \}/g)) (vr[m[1]] ??= []).push(rich(unq(m[2])));
const skipText = strings(cs('World/TutorialFloorGuide.cs').match(/skipTexts\[i\] = \$"(?:[^"\\]|\\.)*"/)[0])[0].replace('{i + 1}', '7');
const captions = strings(cs('Lab/LabLaunchCueMath.cs').match(/string Caption\([\s\S]*?\n        \}/)[0]);
const json = p => JSON.parse(rd('Assets/_Project/Data/' + p).replace(/^\uFEFF/, ''));
const files = d => fs.readdirSync(path.join(ROOT, 'Assets/_Project/Data', d)).filter(f => f.endsWith('.json')).map(f => json(d + '/' + f));
const loreAll = [...rd('Assets/_Project/Data/Lore/glifos.json').matchAll(/"([\w-]+)" *: *\{ *"name" *: *"([^"]*)"/g)].map(m => ({ id: m[1], name: m[2] }));
const signIds = new Set(files('Dictionary/signs').map(x => x.id)), lore = loreAll.map(g => g.name);
const signs = loreAll.filter(g => signIds.has(g.id)).map(g => g.name), sigils = loreAll.filter(g => !signIds.has(g.id)).map(g => g.name);
const spells = files('Spells').map(x => x.name), longest = (l, k = 3) => [...l].sort((x, y) => y.length - x.length).slice(0, k);
const row = (label, values) => values.map(v => `<b>${label}</b>   ${v}`);
const zones = json('WorldZones.json');
const catalog = cs('Lab/LabVariableDef.cs'), helpLines = [];
for (const m of catalog.matchAll(/new LabSealVarDef\(LabSealVarId\.(\w+), "([^"]*)"[^\n]*\n\s*"((?:[^"\\]|\\.)*)", (\d)/g))
  helpLines.push({ id: m[1], text: `Papel y tinta · ${m[2]}\n${unq(m[3])}` });
for (const f of fs.readdirSync(path.join(ROOT, 'Assets/_Project/Scripts/Lab')).filter(f => f.endsWith('.cs')))
  for (const m of cs('Lab/' + f).matchAll(/LabHelpStrip\.Line\("([^"]*)"(?: \+ slot)?, "((?:[^"\\]|\\.)*)"\)/g)) helpLines.push({ text: m[1] + '\n' + unq(m[2]) });
helpLines.push({ text: 'Fuego: debilitamiento\nDoble clic: valor por defecto · Rueda: un paso.' });
const entry = '<color=#6b5a3e>23:58:58</color>  viento · sin activar · convergencia\n<size=85%>Potencia 100 % · Alcance 100 % · Duración 88,8 s\nFoco 100 % · Dispersión 100 % · Calidad 100 %\n<color=#6b5a3e>Glifos: wind-directs-air, convergencia, entrelazar, dispersión</color></size>';
/** Textos posibles de cada etiqueta que se escribe en Play (por su camino); el más largo es el que cuenta. */
const VARIANTES = [
  [/Note_Tutorial_Skip_\d\/Label$/, () => [skipText]],
  [/\/LaunchCaption$/, () => captions],
  [/LabScreen\/Spell$/, () => ['Tu dibujo del atril', ...longest(spells)]],
  [/LabScreen\/Row_0$/, () => row('Sigilo', ['los de tu dibujo', ...longest(sigils)])],
  [/LabScreen\/Row_1$/, () => row('Signos', longest(signs).map(n => '4 × ' + n + ', hacia adentro'))],
  [/LabScreen\/Row_2$/, () => row('Tinta', ['Resistente, disparo invertido', 'la de tu lapicera'])],
  [/LabScreen\/Row_3$/, () => row('Se lanza', ['el sello de los controles', 'tu dibujo del atril'])],
  [/\/Title_Sigil$/, () => longest(sigils).map(n => 'Sigilo: ' + n)],
  [/\/Title_Sign$/, () => longest(signs).map(n => 'Signo: ' + n)],
  [/LabStep_PaperSize\/Readout$/, () => ['0,55 m']],
  [/LabStep_RingGap\/Readout$/, () => ['44° (preparado)', '0° (cerrado)']],
  [/LabCtl_Seal_RingFill\/Readout$/, () => ['100 % del papel']],
  [/LabCtl_Seal_TurnDeg\/Readout$/, () => ['hacia adentro']],
  [/LabCtl_Seal_PaperFace\/Readout$/, () => ['invertido']],
  [/LabCtl_Seal_PenWidth\/Readout$/, () => ['normal', 'grueso']],
  [/LabCtl_(Seal|Field|Env)_\w+\/Readout$/, () => ['−180° (x)', '0,085 R']],
  [/LabPanel_\w+\/Face\/Help$/, () => helpLines.map(h => h.text)],
  [/LabResultsBoard\/Text$/, () => ['<b>Hechizos recientes</b>' + ('\n<size=35%> </size>\n' + entry).repeat(4)]],
  [/TowerMap\w*\/Info$/, () => (zones.zones || []).concat(zones.portals || []).map((z, i) => `<b>${i + 1}  ${z.name}</b>\n<size=85%>${z.use}</size>`)],
  [/(Stamp\w+)\/Label$/, () => longest([...lore, ...spells]).map(x => 'XL\n' + x + '\n10')],
];
/** Etiquetas que se crean en Play (no están en la escena): nombre, textos, ancho y alto del texto (m), letra. Todas en Nunito y parten renglones. */
const lens = (signsLine) => `<b>Lectura sin lanzar · no saldría</b>\nSigilo  Viento 100 %\nElemento  viento\nSignos  ${signsLine}\nForma  chorro en remolino · enfoque 1,5\nPotencia  •••••  tinta resistente\n<b>Chorro en remolino de viento, alcance medio</b>`;
const lensSrc = cs('Lab/InkLensCanvasReadout.cs').match(/PlateSize = new Vector2\(([\d.]+)f, ([\d.]+)f\)/);
const CREADAS = [
  ['LabGazeText (papel)', ['Inválido · sin elemento · calidad 100 %\nalcance 12,34 m · duración 12,34 s\nárea quemada 123 m²'], 0.844, 0.232, 0.5, false],
  ['LabGazeText (caja)', ['Caja 4 · 100.0 kg · a 12.34 m'], 0.844, 0.082, 0.5, false],
  ['InkLensText (lienzo)', [lens('2 × Columna (adentro) 88 %'), lens('2 × Convergencia (adentro) 88 % · 2 × Dispersión (afuera) 88 % +2')], +lensSrc[1] - 0.048, (BEFORE ? 0.29 : +lensSrc[2]) - 0.048, 0.28, true],
  ['InkLensText (objeto)', ['<b>Mesa de trabajo</b> · 150 kg\nmadera · ardiendo 100 % · mojado 100 % · se puede escribir'], 0.612, 0.102, 0.26, true],
];
function variants(t) {
  const out = [t.text, ...(device.get(t.id) || []).map(rich)];
  if (/\/Label(Back)?$/.test(t.path) && vr[t.parent]) out.push(...vr[t.parent]);
  for (const [re, f] of VARIANTES) if (re.test(t.full)) out.push(...f());
  return [...new Set(out)];
}

// ---------------------------------------------------------------- ajuste de runtime (las constantes se leen del C#)
const num = (file, name) => parseFloat(cs(file).match(new RegExp(`\\b${name} = (-?[\\d.]+)f`))[1]);
const FIT = 'World/TextFitMath.cs', CARD = 'Lab/LabCaptionCard.cs';
const MARGIN = num(FIT, 'Margin'), MIN = num(FIT, 'MinReadable'), STEP = num(FIT, 'WrapStep'), GAP = num(FIT, 'IconGap'), SLACK = num(FIT, 'HeightSlack');
const card = Object.fromEntries(['Width', 'Height', 'Frame', 'FontSize'].map(k => [k, num(CARD, k)]));
/** WorldTextFit.Fit */
function fit(lines, font, design, w, h, wrap) {
  let r = layout(lines, font, design, w, wrap); const min = Math.min(design, MIN);
  if (!wrap) return r.w > 0 ? Math.min(design, Math.max(min, design * Math.min(w * (1 - MARGIN) / r.w, h * SLACK / r.h))) : design;
  let f = design;
  for (let i = 0; i < 24 && f > min && r.h > h * SLACK; i++) { f = Math.max(min, f * STEP); r = layout(lines, font, f, w, true); }
  return f;
}

// ---------------------------------------------------------------- medición
const n = (d, k) => parseFloat(d.match(new RegExp(`^  ${k}: (-?[\\d.e-]+)`, 'm'))?.[1] ?? 'NaN');
const rows = [], icons = [];
const add = (name, text, font, style, w, h, letter, wrap, fits, auto, over) => {
  if (!text.trim() || /^<sprite[^>]*>$/.test(text.trim())) return;
  const lines = parse(text, font, style);
  const f = auto ? autosize(lines, font, auto[0], auto[1], w, h, wrap) : fits && !BEFORE ? fit(lines, font, letter, w, h, wrap) : letter;
  const r = layout(lines, font, f, w, wrap);
  rows.push({ name, text, f, design: auto ? f : letter, r, w, h, auto, over, font, dx: r.w - w, dy: r.h - h });
};
for (const t of texts) {
  const names = chain(t.owner).map(o => go.get(o)?.name);
  t.parent = names[1]; t.path = names.slice(0, 2).reverse().join('/'); t.full = names.slice().reverse().join('/');
  t.text = yamlString(t.d, 'm_text');
  if (FILTER && !t.full.includes(FILTER)) continue;
  const font = FONTS[t.d.match(/m_fontAsset: \{.*guid: (\w+)/)?.[1]] || NUNITO, box = tr.get(t.owner);
  let [w, h] = box?.size || [0, 0], letter = n(t.d, 'm_fontSize'), wrap = n(t.d, 'm_TextWrappingMode') !== 0;
  const over = n(t.d, 'm_overflowMode'), auto = n(t.d, 'm_enableAutoSizing') === 1 ? [n(t.d, 'm_fontSizeMin'), n(t.d, 'm_fontSizeMax')] : null;
  if (!w || !h || n(t.d, 'm_isOrthographic') === 1) continue;
  if (names[0] === 'LaunchCaption') {
    if (BEFORE) { w = 0.12; h = 0.03; }   // la plaquita P_Rotulo_Lanzar del FBX (Tools/Blender/WHA/laboratorio.py), que era su única tarjeta
    else { w = (card.Width - card.Frame * 2) * (1 - MARGIN); h = card.Height - card.Frame * 2; letter = card.FontSize; wrap = true; }
  }
  for (const text of variants(t)) add(t.path, text, font, n(t.d, 'm_fontStyle'), w, h, letter, wrap, over === 3, auto, over);
  // Cartel con ícono: ¿el rectángulo del texto empieza encima del ícono?
  const icon = names[0] === 'Label' && texts.find(o => o !== t && go.get(o.owner)?.name === 'Icon' && tr.get(o.owner).father === box.father);
  if (icon) {
    const i = tr.get(icon.owner), right = i.anch[0] + i.size[0] / 0.92 / 2;
    let x = box.anch[0]; if (!BEFORE && x - w / 2 < right) x = right + GAP + w / 2;
    if (x - w / 2 < right - 0.0005) icons.push({ name: t.path, over: right - (x - w / 2), x });
  }
}
for (const [name, list, w, h, letter, fits] of CREADAS)
  if (!FILTER || name.includes(FILTER)) for (const text of list) add(name, text, NUNITO, 0, w, h, letter, true, fits, null, 3);

const cm = x => (x * 100).toFixed(1).padStart(5);
const out = r => r.dx > 0.0005 || r.dy > 0.0005;
const bad = rows.filter(out);
for (const r of (ALL ? rows : bad).sort((a, b) => Math.max(b.dx / b.w, b.dy / b.h) - Math.max(a.dx / a.w, a.dy / a.h)))
  console.log(`${out(r) ? 'SALE' : 'ok  '} letra ${r.f.toFixed(3)}${r.auto ? ' auto' : r.f < r.design ? ` (era ${r.design.toFixed(2)})` : ''} ${['sobra', 'elipsis', 'mask', 'corta', 'scroll', 'pag', 'link'][r.over]} texto ${cm(r.r.w)} x ${cm(r.r.h)} en ${cm(r.w)} x ${cm(r.h)} cm (${r.dx > 0 ? '+' + (r.dx / r.w * 100).toFixed(0) : '0'} % ancho, ${r.dy > 0 ? '+' + (r.dy / r.h * 100).toFixed(0) : '0'} % alto) ${r.font.name} ${r.name} | ${r.text.replace(/\n/g, ' ⏎ ').replace(/<[^>]+>/g, '')}`);
for (const i of icons) console.log(`PISA  el ícono ${cm(i.over)} cm  ${i.name}`);
console.log(`\n${texts.length} textos en la escena, ${rows.length} medidos con sus variantes${BEFORE ? ' (sin el ajuste de runtime)' : ''}: ${bad.length} se salen, ${icons.length} pisan su ícono.`);
if (!BEFORE) console.log(`Achicados por el ajuste: ${rows.filter(r => r.f < r.design).length}; letra más chica entre ellos ${Math.min(...rows.filter(r => r.f < r.design).map(r => r.f)).toFixed(3)}.`);
if (missing.size) console.log('Sin métricas (se estimó medio em): ' + [...missing].join(' '));
