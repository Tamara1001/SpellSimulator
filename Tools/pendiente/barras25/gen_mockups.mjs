// Genera los mockups de barras25 (antes / después) en unidades de referencia 1920x1080 (PanelSettings), dibujados a escala 0,5.
import fs from 'node:fs';
const OUT = process.argv[2];
const S = 0.5, W = 1920 * S, H = 1080 * S;
const C = { ink: '#2b1d3a', gold: '#DEAC4E', goldL: '#F2CF7E', cream: '#F6EACE', creamD: '#CDBF9F', panel: '#1d1626', tray: '#3a2a1e', slot: '#5a4632', violet: '#9668D2' };
const esc = s => s.replace(/&/g, '&amp;').replace(/</g, '&lt;');
let o = [];
const r = (x, y, w, h, fill, extra = '') => o.push(`<rect x="${(x * S).toFixed(1)}" y="${(y * S).toFixed(1)}" width="${(w * S).toFixed(1)}" height="${(h * S).toFixed(1)}" fill="${fill}" ${extra}/>`);
const t = (x, y, s, size, fill, extra = '') => o.push(`<text x="${(x * S).toFixed(1)}" y="${(y * S).toFixed(1)}" font-size="${(size * S).toFixed(1)}" fill="${fill}" ${extra}>${esc(s)}</text>`);
const tw = (s, size) => s.length * size * 0.52; // ancho aproximado de Nunito

function hotbar(main) {
  const all = [{ label: 'Pluma', color: '#9668D2' }, { label: 'Goma', color: '#ee9fa8' }, { label: 'Trapo', color: '#ebdfbd' }];
  return all.map(s => s.label === main.slot ? { ...s, active: true } : s);
}
function scene() {
  // mundo: cielo, piso, lienzo enfocado y mira
  r(0, 0, 1920, 1080, '#5f7d8c'); r(0, 640, 1920, 440, '#6b5a42');
  r(760, 300, 400, 300, '#efe3c6', 'stroke="#6b4a2a" stroke-width="4"');
  o.push(`<circle cx="${480}" cy="${270}" r="3" fill="#fff"/>`);
}
function keycap(x, y, k, size = 14) {
  const w = Math.max(22, tw(k, size) + 12);
  r(x, y, w, 22, '#efe2c4', 'rx="3"'); t(x + w / 2, y + 16, k, size, C.ink, 'text-anchor="middle" font-weight="700"');
  return w;
}
function hintChip(x, y, k, a, size = 14) {
  const kw = keycap(x, y, k, size); t(x + kw + 5, y + 16, a, size, C.cream); return kw + 5 + tw(a, size);
}
function slot(x, y, label, active, color) {
  r(x + 6, y, 64, 64, active ? '#7a5a36' : C.slot, `rx="6" stroke="${active ? C.goldL : '#2a1d14'}" stroke-width="${active ? 3 : 2}"`);
  if (color) r(x + 22, y + 16, 32, 32, color, 'rx="16"');
  if (label) t(x + 38, y + 82, label, 16, active ? C.goldL : C.cream, `text-anchor="middle" ${active ? 'font-weight="700"' : ''}`);
}
// bandeja: padding 18/14/8, slot 76 + 3+3
function tray(x, bottomY, items, small = false) {
  const sw = small ? 62 : 82, w = 28 + items.length * sw, h = small ? 18 + 50 + 8 + 14 : 112;
  r(x, bottomY - h, w, h, C.tray, 'rx="10" stroke="#20150d" stroke-width="2"');
  items.forEach((it, i) => small
    ? (r(x + 14 + i * sw + 6, bottomY - h + 18, 50, 50, it.active ? '#7a5a36' : C.slot, `rx="6" stroke="${it.active ? C.goldL : '#2a1d14'}" stroke-width="2"`),
       r(x + 14 + i * sw + 22, bottomY - h + 28, 18, 30, it.color, 'rx="7"'))
    : slot(x + 14 + i * sw + 3, bottomY - h + 18, it.label, it.active, it.color));
  return w;
}
function panelBox(x, y, w, h) { r(x, y, w, h, C.panel, `rx="12" fill-opacity="0.92" stroke="${C.gold}" stroke-opacity="0.35" stroke-width="2"`); }
function inkBar(x, y) { r(x, y + 4, 12, 16, C.violet, 'rx="6"'); r(x + 21, y + 9, 96, 7, '#00000088', `rx="4" stroke="${C.gold}" stroke-opacity="0.55"`); r(x + 22, y + 10, 70, 5, C.violet, 'rx="3"'); return 123; }
function widths(x, y, n) { let w = 8; for (let i = 0; i < n; i++) { const hh = 2 + 12 * i / (n - 1); r(x + w + 3, y + 13 - hh / 2, 8 + 6 * i / (n - 1), hh, i === 2 ? C.goldL : '#f6eace59', 'rx="2"'); w += 20; } t(x + w + 6, y + 18, 'mediana', 16, C.goldL, 'font-style="italic"'); return w + 72; }
function measure(label, y0, y1, x, color = '#ff6a5a') {
  o.push(`<line x1="${x * S}" y1="${y0 * S}" x2="${x * S}" y2="${y1 * S}" stroke="${color}" stroke-width="1.5" stroke-dasharray="3 2"/>`);
  t(x + 8, (y0 + y1) / 2 + 6, label, 22, color, 'font-weight="700"');
}
function title(s, sub) { r(0, 0, 1920, 64, '#000000aa'); t(24, 42, s, 30, '#fff', 'font-weight="700"'); if (sub) t(1896, 42, sub, 22, '#ddd', 'text-anchor="end"'); }

// --------------------------------------------------------------- ANTES (lo de main)
function before({ main, hintsMain, sec, hintsSec, widthsN = 0, ink = true }) {
  scene();
  const bottom = 1080 - 18;
  const parts = [110, 26, 110, 26, 274, 12, 110];
  const barW = parts.reduce((a, b) => a + b, 0);
  let x = 960 - barW / 2;
  tray(x, bottom, [{ label: 'Grimorio', color: '#7a4b2a' }]); x += 136;
  tray(x, bottom, [{ label: sec ? sec.slot : '', active: !!sec, color: sec ? '#efe3c6' : null }]); x += 136;
  tray(x, bottom, hotbar(main)); x += 286;
  tray(x, bottom, [{ label: 'Tinta', color: '#1f244d' }]);
  // panel de contexto: hints en 2 columnas de 300 (ancho fijo 600) con 2 pistas o mas
  const rows = n => (n >= 2 ? Math.ceil(n / 2) : n);
  const rowsMain = rows(hintsMain.length), rowsSec = sec ? rows(hintsSec.length) : 0;
  const h = 7 + 26 + rowsMain * 26 + (sec ? 6 + 26 + rowsSec * 26 : 0) + 7;
  const w = 600 + 36, px = 960 - w / 2, py = bottom - 112 - 10 - h;
  panelBox(px, py, w, h);
  // linea 1 centrada
  let lineW = tw(main.name, 18) + 14 + (widthsN ? 8 + widthsN * 20 + 72 + 8 : 0) + (ink ? 123 : 0);
  let lx = 960 - lineW / 2, ly = py + 7;
  t(lx, ly + 19, main.name, 18, C.goldL, 'font-weight="700"'); lx += tw(main.name, 18) + 14;
  if (widthsN) lx += widths(lx, ly, widthsN) + 8;
  if (ink) inkBar(lx, ly);
  let hy = ly + 26;
  hintsMain.forEach((hh, i) => hintChip(px + 18 + (i % 2) * 300, hy + 2 + Math.floor(i / 2) * 26, hh[0], hh[1]));
  if (sec) {
    let sy = hy + rowsMain * 26 + 3;
    o.push(`<line x1="${(px + 18) * S}" y1="${sy * S}" x2="${(px + w - 18) * S}" y2="${sy * S}" stroke="${C.gold}" stroke-opacity="0.25"/>`);
    sy += 3;
    const sw = tw(sec.name, 18) + 14 + (sec.page ? tw(sec.page, 16) : 0);
    t(960 - sw / 2, sy + 19, sec.name, 18, C.creamD, 'font-weight="700"');
    if (sec.page) t(960 - sw / 2 + tw(sec.name, 18) + 14, sy + 19, sec.page, 16, C.gold, 'font-style="italic"');
    hintsSec.forEach((hh, i) => hintChip(px + 18 + (i % 2) * 300, sy + 28 + Math.floor(i / 2) * 26, hh[0], hh[1]));
  }
  measure(`${Math.round((1080 - py) / 10.8)} % del alto (${1080 - py} px)`, py, 1080, px + w + 30);
  return { top: py };
}

// --------------------------------------------------------------- DESPUÉS (estándar propuesto)
// Tokens: celda 64 (bandeja 12/12/6, slot 72), grupos a 20, tarjetas pegadas a su mano (8 sobre la bandeja), pistas en chips de
// una fila (como mucho 2), padding de tarjeta 6/12, ancho al contenido (tope 560 la principal, 440 la secundaria).
function after({ main, hintsMain, sec, hintsSec, widthsN = 0, ink = true }) {
  scene();
  const bottom = 1080 - 16;
  const trayW = n => 24 + n * 72, trayH = 12 + 64 + 2 + 18 + 6;
  const mainW = trayW(3), x0 = 960 - mainW / 2;
  const secX = x0 - 20 - trayW(1), bookX = secX - 8 - trayW(1), inkX = x0 + mainW + 20;
  const traySmall = (x, it) => {
    r(x, bottom - trayH, trayW(it.length), trayH, C.tray, 'rx="10" stroke="#20150d" stroke-width="2"');
    it.forEach((s, i) => slot(x + 12 + i * 72 - 2, bottom - trayH + 12, s.label, s.active, s.color));
  };
  traySmall(bookX, [{ label: 'Grimorio', color: '#7a4b2a' }]);
  traySmall(secX, [{ label: sec ? sec.slot : '', active: !!sec, color: sec ? '#efe3c6' : null }]);
  traySmall(x0, hotbar(main));
  traySmall(inkX, [{ label: 'Tinta', color: '#1f244d' }]);
  const barTop = bottom - trayH;
  // Una sola tarjeta centrada sobre la barra: con las dos manos ocupadas, dos columnas (izq. = mano izquierda, der. = derecha).
  function layout(name, extra, hints, maxW) {
    const chipW = hints.map(h => Math.max(22, tw(h[0], 14) + 12) + 5 + tw(h[1], 14));
    const lines = [[]]; let lw = 0;
    chipW.forEach((cw, i) => { const add = cw + (lines.at(-1).length ? 16 : 0); if (lw + add > maxW && lines.at(-1).length) { lines.push([]); lw = 0; lw += cw; } else lw += add; lines.at(-1).push(i); });
    const rowW = lines.map(l => l.reduce((a, i, k) => a + chipW[i] + (k ? 16 : 0), 0));
    return { name, extra, hints, lines, w: Math.max(tw(name, 16) + 12 + extra.w, ...rowW), h: 24 + lines.length * 26 };
  }
  function drawCol(c, x, y, nameColor) {
    t(x, y + 18, c.name, 16, nameColor, 'font-weight="700"');
    c.extra.draw(x + tw(c.name, 16) + 12, y);
    c.lines.forEach((l, k) => { let cx = x; l.forEach(i => { cx += hintChip(cx, y + 24 + k * 26 + 2, c.hints[i][0], c.hints[i][1]) + 16; }); });
  }
  const extraMain = { w: (widthsN ? widthsN * 20 + 80 : 0) + (ink ? 123 : 0), draw: (x, y) => { let xx = x; if (widthsN) xx += widths(xx - 8, y, widthsN); if (ink) inkBar(xx, y); } };
  const right = layout(main.name, extraMain, hintsMain, sec ? 440 : 560);
  let w, h, x, y;
  if (sec) {
    const extraSec = { w: sec.page ? tw(sec.page, 14) : 0, draw: (xx, yy) => { if (sec.page) t(xx, yy + 18, sec.page, 14, C.gold, 'font-style="italic"'); } };
    const left = layout(sec.name, extraSec, hintsSec, 400);
    h = 12 + Math.max(left.h, right.h); w = 12 + left.w + 25 + right.w + 12;
    x = 960 - w / 2; y = barTop - 10 - h;
    panelBox(x, y, w, h);
    drawCol(left, x + 12, y + 6, C.creamD);
    const dx = x + 12 + left.w + 12;
    o.push(`<line x1="${dx * S}" y1="${(y + 8) * S}" x2="${dx * S}" y2="${(y + h - 8) * S}" stroke="${C.gold}" stroke-opacity="0.3"/>`);
    drawCol(right, dx + 13, y + 6, C.goldL);
  } else {
    h = 12 + right.h; w = 24 + right.w; x = 960 - w / 2; y = barTop - 10 - h;
    panelBox(x, y, w, h);
    drawCol(right, x + 12, y + 6, C.goldL);
  }
  const top = y;
  measure(`${Math.round((1080 - top) / 10.8)} % del alto (${1080 - top} px)`, top, 1080, Math.max(x + w + 30, 1250));
  return { top };
}

function page(file, label, data) {
  o = [];
  o.push(`<g>`); const b = before(data); o.push(`</g>`);
  title('ANTES · ' + label, 'main c15b2240 · 1920×1080 (referencia)');
  const left = o.join('\n'); o = [];
  after(data);
  title('DESPUÉS · estándar barras25', 'misma escena');
  const right = o.join('\n');
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${W * 2 + 20} ${H}" font-family="Nunito, 'Segoe UI', sans-serif">
<!-- barras25: ${label}. Unidades de la HUD de PC (referencia 1920x1080) dibujadas a escala 0,5. Generado por gen.mjs. -->
<g>${left}</g>
<g transform="translate(${W + 20} 0)">${right}</g>
</svg>`;
  fs.writeFileSync(OUT + '/' + file, svg);
  console.log(file, 'antes', 1080 - b.top);
}

const penHints = [['Clic', 'dibujar'], ['Ctrl+Z', 'deshacer'], ['R', 'tinta'], ['V', 'cambiar tinta'], ['Q', 'arrojar']];
const pen = { name: 'Pluma', slot: 'Pluma', color: '#9668D2' };
page('barras25_pluma.svg', 'pluma en la mano (PC)', { main: pen, hintsMain: penHints });
page('barras25_pluma_hoja.svg', 'pluma + hoja en la otra mano (PC)', {
  main: pen, hintsMain: penHints.filter(h => h[0] !== 'Q'),
  sec: { name: 'Hoja', slot: 'Hoja' },
  hintsSec: [['Rueda', 'distancia'], ['Clic der.+mouse', 'girar'], ['F', 'dar vuelta'], ['Tab', 'dibujar'], ['E', 'soltar · mant.: flotar'], ['Q', 'arrojar']]
});
page('barras25_goma.svg', 'goma en la mano (PC)', {
  main: { name: 'Goma', slot: 'Goma', color: '#ee9fa8' }, ink: false, widthsN: 4,
  hintsMain: [['Clic', 'borrar'], ['Ctrl+Z', 'deshacer'], ['Rueda', 'tamaño'], ['Q', 'arrojar']]
});
