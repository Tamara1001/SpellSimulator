// Codificador GIF propio: una sola paleta para toda la animación, tramado ordenado fijo (lo quieto no titila)
// y cada cuadro guarda solo los píxeles que cambiaron. frames: Uint8Array RGB; delays en centésimas de segundo.
const fs = require('fs'), sharp = require('sharp');
const B8 = [0,32,8,40,2,34,10,42,48,16,56,24,50,18,58,26,12,44,4,36,14,46,6,38,60,28,52,20,62,30,54,22,3,35,11,43,1,33,9,41,51,19,59,27,49,17,57,25,15,47,7,39,13,45,5,37,63,31,55,23,61,29,53,21];
function lzw(px, min) {
  const out = []; let cur = 0, nb = 0, size = min + 1; const clr = 1 << min, end = clr + 1; let next = end + 1, dic = new Map();
  const put = c => { cur |= c << nb; nb += size; while (nb >= 8) { out.push(cur & 255); cur >>>= 8; nb -= 8; } };
  put(clr); let p = px[0];
  for (let i = 1; i < px.length; i++) { const k = px[i], key = p * 256 + k, v = dic.get(key); if (v !== undefined) { p = v; continue; } put(p); if (next < 4096) { dic.set(key, next++); if (next - 1 === (1 << size) && size < 12) size++; } else { put(clr); dic = new Map(); next = end + 1; size = min + 1; } p = k; }
  put(p); put(end); if (nb) out.push(cur & 255); return out;
}
async function gif(path, frames, w, h, delays, { tramado = 9, quieto = 4, colores = 255 } = {}) {
  // lo que cambia menos de «quieto» se deja como estaba
  for (let f = 1; f < frames.length; f++) { const a = frames[f - 1], b = frames[f]; for (let i = 0; i < b.length; i += 3) if (Math.abs(a[i] - b[i]) <= quieto && Math.abs(a[i + 1] - b[i + 1]) <= quieto && Math.abs(a[i + 2] - b[i + 2]) <= quieto) { b[i] = a[i]; b[i + 1] = a[i + 1]; b[i + 2] = a[i + 2]; } }
  const mu = frames.filter((_, i) => i % 4 === 0), { data } = await sharp(await sharp(Buffer.concat(mu.map(m => Buffer.from(m))), { raw: { width: w, height: h * mu.length, channels: 3 } }).png({ palette: true, colours: colores, dither: 0, effort: 8 }).toBuffer()).removeAlpha().raw().toBuffer({ resolveWithObject: true });
  const set = new Map(); for (let i = 0; i < data.length; i += 3) set.set(data[i] << 16 | data[i + 1] << 8 | data[i + 2], 1);
  const pal = [...set.keys()].slice(0, 255).map(v => [v >> 16, v >> 8 & 255, v & 255]), T = 255, lut = new Int16Array(1 << 18).fill(-1);
  const cerca = (r, g, b) => { const k = (r >> 2) << 12 | (g >> 2) << 6 | b >> 2; if (lut[k] >= 0) return lut[k]; let m = 1e9, q = 0; for (let i = 0; i < pal.length; i++) { const p = pal[i], a = p[0] - r, c = p[1] - g, d = p[2] - b, e = a * a * 3 + c * c * 5 + d * d * 2; if (e < m) { m = e; q = i; } } return lut[k] = q; };
  const o = [Buffer.from('GIF89a')], u16 = v => [v & 255, v >> 8], cl = v => v < 0 ? 0 : v > 255 ? 255 : v | 0;
  o.push(Buffer.from([...u16(w), ...u16(h), 0xF7, 0, 0])); const pb = Buffer.alloc(768); pal.forEach((p, i) => pb.set(p, i * 3)); o.push(pb, Buffer.from([0x21, 0xFF, 11, ...Buffer.from('NETSCAPE2.0'), 3, 1, 0, 0, 0]));
  let prev = null;
  for (let f = 0; f < frames.length; f++) {
    const s = frames[f], ix = new Uint8Array(w * h); for (let y = 0, i = 0; y < h; y++) for (let x = 0; x < w; x++, i++) { const d = (B8[(y & 7) * 8 + (x & 7)] / 63 - .5) * tramado; ix[i] = cerca(cl(s[i * 3] + d), cl(s[i * 3 + 1] + d), cl(s[i * 3 + 2] + d)); }
    let x0 = 0, y0 = 0, x1 = w - 1, y1 = h - 1, px = ix;
    if (prev) { x0 = w; y0 = h; x1 = y1 = 0; for (let y = 0, i = 0; y < h; y++) for (let x = 0; x < w; x++, i++) if (ix[i] !== prev[i]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; } if (x1 < x0) x0 = y0 = x1 = y1 = 0; px = new Uint8Array((x1 - x0 + 1) * (y1 - y0 + 1)); let k = 0; for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) { const i = y * w + x; px[k++] = ix[i] === prev[i] ? T : ix[i]; } }
    o.push(Buffer.from([0x21, 0xF9, 4, 1 << 2 | 1, ...u16(delays[f]), T, 0, 0x2C, ...u16(x0), ...u16(y0), ...u16(x1 - x0 + 1), ...u16(y1 - y0 + 1), 0, 8]));
    const z = lzw(px, 8); for (let i = 0; i < z.length; i += 255) { const t = z.slice(i, i + 255); o.push(Buffer.from([t.length, ...t])); } o.push(Buffer.from([0])); prev = ix;
  }
  o.push(Buffer.from([0x3B])); fs.writeFileSync(path, Buffer.concat(o)); return fs.statSync(path).size;
}
module.exports = { gif, sharp };
