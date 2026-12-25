// Muestra (SVG) de carteles con icono para iconos23. Uso: node Tools/pendiente/iconos23/muestra.mjs > Tools/pendiente/iconos23/muestra_carteles.svg
import fs from 'node:fs';
const ICONS = 'Tools/Icons/svg/';
let n = 0;
function icon(name, x, y, size) {
  let s = fs.readFileSync(ICONS + name + '.svg', 'utf8');
  const k = 'k' + (n++);
  s = s.replace(/id="(\w+)"/g, `id="$1${k}"`).replace(/url\(#(\w+)\)/g, `url(#$1${k})`);
  return s.replace(/<svg [^>]*viewBox="0 0 64 64"[^>]*>/, `<svg x="${x}" y="${y}" width="${size}" height="${size}" viewBox="0 0 64 64">`);
}
const BOARD = '#B89161', FRAME = '#4D3020', INK = '#24140A', GOLD = '#DBA83F';
const W = 520, H = 200;   // cartel de la terraza: 1,3 x 0,5 m
function arrow(x, y, up) {
  const d = up ? `M${x} ${y + 60} V${y} M${x} ${y} l-16 18 M${x} ${y} l16 18` : `M${x} ${y} V${y + 60} M${x} ${y + 60} l-16 -18 M${x} ${y + 60} l16 -18`;
  return `<path d="${d}" fill="none" stroke="${GOLD}" stroke-width="9" stroke-linecap="round" stroke-linejoin="round"/>`;
}
function card(x, y, icons, arrowUp, title, sub) {
  const f = 14;
  let g = `<g transform="translate(${x} ${y})">`;
  g += `<rect x="${-f}" y="${-f}" width="${W + 2 * f}" height="${H + 2 * f}" rx="4" fill="${FRAME}"/><rect x="0" y="0" width="${W}" height="${H}" fill="${BOARD}"/>`;
  g += `<rect x="14" y="14" width="${H - 28}" height="${H - 28}" rx="14" fill="#E9D7AE" opacity="0.55"/>`;
  g += icon(icons, 18, 18, H - 36);
  if (arrowUp !== null) g += arrow(H + 22, 70, arrowUp);
  const tx = arrowUp !== null ? H + 62 : H + 24;
  g += `<text x="${tx}" y="92" font-family="Lora, Georgia, serif" font-weight="700" font-size="44" fill="${INK}">${title}</text>`;
  g += `<text x="${tx}" y="140" font-family="Lora, Georgia, serif" font-size="26" fill="${INK}">${sub}</text>`;
  return g + '</g>';
}
const cols = [['PC (teclado y mouse)', 'key_space', 'key_c', null, null], ['VR con mandos', 'vr_stick_updown', 'vr_stick_updown', true, false], ['VR con las manos', 'hand_jump', 'hand_crouch', null, null]];
const PAD = 60, GX = 600, GY = 280;
let out = `<svg xmlns="http://www.w3.org/2000/svg" width="${PAD * 2 + GX * 3}" height="1260" viewBox="0 0 ${PAD * 2 + GX * 3} 1260" style="background:#EFE6D2">`;
out += `<text x="${PAD}" y="48" font-family="Lora, Georgia, serif" font-weight="700" font-size="30" fill="${INK}">iconos23 · muestra: el ícono es lo principal; el texto acompaña. Cambia según el dispositivo en uso.</text>`;
cols.forEach(([label, up, down, a1, a2], i) => {
  const x = PAD + i * GX;
  out += `<text x="${x}" y="110" font-family="Lora, Georgia, serif" font-size="26" fill="${INK}" font-style="italic">${label}</text>`;
  out += card(x, 140, up, a1, 'Saltar', 'Pasá sobre el muro');
  out += card(x, 140 + GY, down, a2, 'Agacharse', 'Pasá bajo la viga');
});
// Otros carteles: de pared (agarrar), de zona (taller de piedra) y del laboratorio
const y2 = 760;
out += `<text x="${PAD}" y="${y2 - 30}" font-family="Lora, Georgia, serif" font-size="26" fill="${INK}" font-style="italic">Otros carteles (mismo esquema; ícono de la acción o del objeto, a la izquierda)</text>`;
out += card(PAD, y2, 'key_e', null, 'Agarrar', 'E otra vez: soltar · mantené: flota');
out += card(PAD + GX, y2, 'vr_grip', null, 'Agarrar', 'Otro toque: soltar · mantené: flota');
out += card(PAD + 2 * GX, y2, 'hand_fist', null, 'Agarrar', 'Abrí la mano: soltar');
out += card(PAD, y2 + GY, 'glyph_earth', null, '1 · Piedra', 'Tierra sola: una roca');
out += card(PAD + GX, y2 + GY, 'obj_book', null, 'Leé el Tomo II', 'En la mesa: la tierra');
out += card(PAD + 2 * GX, y2 + GY, 'dest_lab', null, 'Laboratorio', 'Probá cada perilla');
fs.writeFileSync(1, out + '</svg>\n');
