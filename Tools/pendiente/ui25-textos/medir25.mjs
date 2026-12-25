// textos23: mide si cada texto de cartel entra en su tablero con la fuente real (Lora SDF de TMP) y el auto-size de TextMeshPro.
// Uso (desde la raiz): node Tools/pendiente/textos23/medir.mjs [raizDelArbol]   (por defecto, el arbol de trabajo)
// Lee los textos del codigo (MapTutorial, VrTutorialTexts, CanvasDesigns.Sign y sus llamadas) y copia el layout de iconos23 (SignIcons).
// Por cartel informa: tamaño de letra que deja el auto-size, renglones que TMP tuvo que partir solo ("cortes") y si queda chico.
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

// ---------------------------------------------------------------- expresiones de string de C#
function unescape(s) { return s.replace(/\\(.)/g, (_, c) => c === 'n' ? '\n' : c); }
function constsOf(src) {
  const out = {};
  for (const m of src.matchAll(/(?:const string|readonly string) (\w+) = ((?:\$?"(?:[^"\\]|\\.)*"\s*\+?\s*)+);/g)) out[m[1]] = m[2];
  for (const m of src.matchAll(/(?:const string) (\w+) = ("(?:[^"\\]|\\.)*")(?:, (\w+) = ("(?:[^"\\]|\\.)*"))/g)) { out[m[1]] = m[2]; out[m[3]] = m[4]; }
  return out;
}
function evalExpr(expr, consts) {
  expr = expr.trim();
  let out = '';
  const re = /\$?"((?:[^"\\]|\\.)*)"|([A-Za-z_][\w.]*)/g;
  let m;
  while ((m = re.exec(expr))) {
    if (m[1] !== undefined) {
      let s = unescape(m[1]);
      if (m[0].startsWith('$')) s = s.replace(/\{([\w.]+)\}/g, (_, k) => { const v = consts[k.split('.').pop()]; return v ? evalExpr(v, consts) : ''; });
      out += s;
    } else {
      const k = m[2].split('.').pop();
      if (consts[k] !== undefined) out += evalExpr(consts[k], consts);
    }
  }
  return out;
}
function callArgs(src, at) {
  let i = src.indexOf('(', at) + 1, depth = 0, cur = '', args = [], str = false;
  for (; i < src.length; i++) {
    const c = src[i];
    if (str) { cur += c; if (c === '\\') { cur += src[++i]; continue; } if (c === '"') str = false; continue; }
    if (c === '"') { str = true; cur += c; continue; }
    if (c === '(' || c === '[' || c === '{') depth++;
    if (c === ')' || c === ']' || c === '}') { if (depth === 0) { args.push(cur); return args; } depth--; }
    if (c === ',' && depth === 0) { args.push(cur); cur = ''; continue; }
    cur += c;
  }
  return args;
}

// ---------------------------------------------------------------- carteles
const signs = [];
const MT = rd('Assets/_Project/Editor/Map/MapTutorial.cs');
const mtConsts = constsOf(MT);
const SIGN_W = 1.05, SIGN_H = 0.62;
function note(name, text, w, h, fontMax, src) {
  const iw = iconWidth(name, w, h);
  const rectW = iw > 0 ? w - iw - 0.04 : w - 0.08;
  signs.push({ name, src, text, w: rectW, h: h - 0.08, fontMax, wrap: false }); // textos23: NoWrap (los saltos van escritos)
}
for (const m of MT.matchAll(/(PostCard|TerraceCard|WallCard|PostSign|GrabSign|Tag)\(parent, material, "(Note_Tutorial_\w+)"/g)) {
  const a = callArgs(MT, m.index);
  const kind = m[1], name = m[2];
  if (kind === "PostCard" || kind === "TerraceCard") note(name, evalExpr(a[6], mtConsts) + '\n' + evalExpr(a[7], mtConsts), 1.3, 0.5, 0.62, 'torre');
  else if (kind === 'WallCard') note(name, evalExpr(a[5], mtConsts) + '\n' + evalExpr(a[6], mtConsts), 1.3, 0.5, 0.62, 'torre');
  else if (kind === 'PostSign') note(name, evalExpr(a[5], mtConsts), SIGN_W, SIGN_H, 0.5, 'torre');
  else if (kind === 'GrabSign') note(name, evalExpr(a[5], mtConsts), SIGN_W, SIGN_H, 0.5, 'torre');
  else note(name, evalExpr(a[5], mtConsts), 0.9, 0.28, 0.5, 'torre');
}
for (const m of MT.matchAll(/(?:Paper|Trace)?(?:Station|Lectern)\([^;]*?"(Note_Tutorial_\w+)", (StationText\.\w+|FloorTwoText\.\w+)/g))
  note(m[1], evalExpr(m[2], mtConsts), SIGN_W, SIGN_H, 0.5, 'torre');
const skip = MT.match(/"Note_Tutorial_Skip_\{station \+ 1\}", at, viewer, "([^"]*)", SignW, ([\d.]+)f, ([\d.]+)f/);
if (skip) note('Note_Tutorial_Skip_1', skip[1], SIGN_W, +skip[2], +skip[3], 'torre');

// VR: mismos tableros, textos de VrTutorialTexts pasados por ControlScheme.ToRich (solo negrita y color: no cambia el ancho mas que la negrita).
const VR = process.argv[3] ? fs.readFileSync(process.argv[3], 'utf8').split(String.fromCharCode(13)).join('') : rd('Assets/_Project/Scripts/World/VrTutorialTexts.cs');
const handsAt = VR.indexOf('HandTexts');
const byName = Object.fromEntries(signs.map(s => [s.name, s]));
for (const m of VR.matchAll(/\{ "(Note_Tutorial_\w+)", ((?:"(?:[^"\\]|\\.)*"\s*\+?\s*)+)\}/g)) {
  const base = byName[m[1]];
  const text = evalExpr(m[2], {});
  if (base) signs.push({ ...base, name: m[1] + (handsAt > 0 && m.index > handsAt ? ' (manos)' : ' (VR)'), src: 'vr', text });
  else signs.push({ name: m[1] + ' (VR, sin cartel)', src: 'vr', text, w: 1, h: 0.4, fontMax: 0.6, wrap: false });
}

// Carteles de madera de afuera (CanvasDesigns.Sign): tablero 1,0 x 0,55, label 0,95 x 0,5, fontMax 0,7, con wrap.
const mapDir = 'Assets/_Project/Editor/Map';
for (const f of fs.readdirSync(path.join(ROOT, mapDir)).filter(f => f.endsWith('.cs'))) {
  const src = rd(mapDir + '/' + f);
  const consts = { ...constsOf(src), ...mtConsts };
  for (const m of src.matchAll(/(?:CanvasDesigns\.)?\bSign\((\w+), (\w+), /g)) {
    if (/static void Sign\(/.test(src.slice(Math.max(0, m.index - 30), m.index + 6))) continue;
    const a = callArgs(src, m.index);
    if (a.length !== 7) continue;
    let name = a[2].trim();
    name = name.startsWith('"') ? evalExpr(name, {}) : name === 'SignName' ? evalExpr(consts.SignName || '""', {}) : name;
    if (name.startsWith('$') || name.includes('+') || name === 'name') {
      if (f.startsWith('CanvasDesigns.Practice')) continue; // zonas: abajo
    }
    const text = '<b>' + evalExpr(a[5], consts) + '</b>\n' + evalExpr(a[6], consts);
    const iw = iconWidth(name, 1.0, 0.55);
    signs.push({ name, src: f.replace('.cs', ''), text, w: iw > 0 ? 1.0 - iw - 0.04 : 0.95, h: 0.5, fontMax: 0.7, wrap: false });
  }
  if (f === 'CanvasDesigns.Practice.cs') {
    let k = 0;
    for (const m of src.matchAll(/\((?:[\d.]+f|\d+, [\d.]+f), ("(?:[^"\\]|\\.)*"), ("(?:[^"\\]|\\.)*")\)/g)) {
      const name = 'Sign_Zona' + (k++);
      const iw = iconWidth('Sign_Lake0', 1.0, 0.55);
      signs.push({ name: name + ' ' + evalExpr(m[1], {}), src: 'zonas', text: '<b>' + evalExpr(m[1], {}) + '</b>\n' + evalExpr(m[2], {}), w: 1.0 - iw - 0.04, h: 0.5, fontMax: 0.7, wrap: false });
    }
  }
}

// ---------------------------------------------------------------- ControlScheme.ToRich (ancho: negrita y el icono de los gatillos)
function rich(text) {
  return text.replace(/\[([^\]]+)\]/g, (_, n) => (/^Gatillo de (abajo|arriba)$/.test(n) ? '<sprite> ' : '') + '<b>' + n + '</b>');
}
for (const sg of signs) sg.text = rich(sg.text);

// ---------------------------------------------------------------- informe
const OK = 0.4, LOW = 0.3;
let bad = 0;
const rows = signs.map(s => {
  const r = autosize(s.text, s.w, s.h, s.fontMax, s.wrap);
  const verdict = r.fs < LOW ? 'CHICO' : r.auto > 0 ? 'CORTA' : r.fs < OK ? 'justo' : 'ok';
  if (verdict === 'CHICO' || verdict === 'CORTA') bad++;
  return { ...s, ...r, verdict };
});
for (const r of rows)
  console.log(`${r.verdict.padEnd(5)} letra ${r.fs.toFixed(2)} (sin cortes ${r.clean.toFixed(2)}, max ${r.fontMax}) cortes ${r.auto}  ${r.src.padEnd(22)} ${r.name.padEnd(34)} | ${r.text.replace(/\n/g, ' ⏎ ').replace(/<[^>]+>/g, '')}`);
console.log(`\n${rows.length} carteles; ${bad} con cortes de TMP o letra < ${LOW}. Letra = fontSize de TMP (1 = 10 cm de em); ok >= ${OK}.`);
if (missing.size) console.log('Caracteres que no están en Lora SDF (salen con la fuente de reemplazo): ' + [...missing].join(' '));
process.exitCode = bad ? 1 : 0;

// Detalle opcional: node medir.mjs <arbol> <nombre> → ancho de cada renglon a letra 1 (m) y el ancho disponible.
if (process.argv[3]) for (const s of signs.filter(x => x.name.startsWith(process.argv[3]))) {
  console.log(`\n${s.name}: ancho ${s.w.toFixed(3)} alto ${s.h.toFixed(3)}`);
  for (const L of parse(s.text)) console.log('  ' + L.reduce((a, t) => a + t.w, 0).toFixed(3));
}
