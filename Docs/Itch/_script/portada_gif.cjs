// Portada animada de itch de Glyph Atelier (630x500): la torre al anochecer; el círculo del logo se dibuja trazo a trazo y,
// al cerrarse, estalla en los cuatro elementos. El primer cuadro es la portada completa (es el que itch deja quieto).
// Uso: node portada_gif.cjs [carpeta para dejar además los cuadros en PNG] [solo estos cuadros, sin GIF: 0,10,20]
const path = require('path'), fs = require('fs'), { gif, sharp } = require('./gif_lib.cjs');
const RAIZ = path.resolve(__dirname, '../../..'), SAL = path.resolve(__dirname, '..'), DBG = process.argv[2], SOLO = process.argv[3] && process.argv[3].split(',').map(Number);
const W = 630, H = 500, N = 42, CX = 315, CY = 258, K = .655, TAU = Math.PI * 2;
const FIN = 36, INI = 18, F0 = 12, F1 = 17;   // cierre del círculo, inicio del trazo, y tramo en que se apaga
const cl = (v, a = 0, b = 1) => v < a ? a : v > b ? b : v, ss = (a, b, v) => { v = cl((v - a) / (b - a)); return v * v * (3 - 2 * v); }, mod = (a, n) => ((a % n) + n) % n;
let q = 7; const az = () => (q = (Math.imul(q, 1103515245) + 12345) & 0x7fffffff) / 0x7fffffff;
const ELEM = [[-1, -1, [1, .42, .10], 'fuego'], [1, -1, [.25, .65, 1], 'agua'], [1, 1, [1, .78, .25], 'tierra'], [-1, 1, [.45, 1, .72], 'viento']], RG = 104 * K / .64;

function blur(a, r) { // 3 pasadas de caja sobre un canal
  let s = a; for (let p = 0; p < 3; p++) { const t = new Float32Array(W * H), u = new Float32Array(W * H), n = 2 * r + 1;
    for (let y = 0; y < H; y++) { let c = 0; const o = y * W; for (let x = -r; x < W; x++) { if (x + r < W) c += s[o + x + r]; if (x - r - 1 >= 0) c -= s[o + x - r - 1]; if (x >= 0) t[o + x] = c / n; } }
    for (let x = 0; x < W; x++) { let c = 0; for (let y = -r; y < H; y++) { if (y + r < H) c += t[(y + r) * W + x]; if (y - r - 1 >= 0) c -= t[(y - r - 1) * W + x]; if (y >= 0) u[y * W + x] = c / n; } } s = u; } return s;
}
(async () => {
  const R = RAIZ + '/Assets/_Project/', esc = f => sharp(f).metadata().then(m => sharp(f).resize(Math.round(m.width * K), Math.round(m.height * K)).ensureAlpha().raw().toBuffer({ resolveWithObject: true }));
  const cir = await esc(R + 'Resources/UI/logo_circle.png'), tit = await esc(R + 'UI/Sprites/Logo/logo_title.png'), mas = await esc(R + 'Resources/UI/logo_circle_mask2.png');
  const muestra = (im, x, y) => { x += im.info.width / 2 - .5; y += im.info.height / 2 - .5; const a = Math.floor(x), b = Math.floor(y), u = x - a, v = y - b, g = (i, j) => i < 0 || j < 0 || i >= im.info.width || j >= im.info.height ? 0 : im.data[(j * im.info.width + i) * 4 + 3]; return ((g(a, b) * (1 - u) + g(a + 1, b) * u) * (1 - v) + (g(a, b + 1) * (1 - u) + g(a + 1, b + 1) * u) * v) / 255; };
  // fondo: captura del juego llevada al anochecer
  const Z = 1.0, ew = Math.round(1280 * H / 720 * Z), fo = await sharp(RAIZ + '/Docs/Capturas/arte_a1c_exterior_lejos.png').resize(ew, Math.round(H * Z)).extract({ left: Math.round(ew / 2 - CX), top: 0, width: W, height: H }).removeAlpha().raw().toBuffer();
  const dia = new Float32Array(W * H * 3), noche = new Float32Array(W * H * 3), luzV = new Float32Array(W * H), e = H / 720 * Z, wx = x => (x - 640) * e + CX;
  const VENT = [[604, 283, 13], [652, 283, 13], [606, 342, 14], [652, 342, 14], [606, 398, 20], [628, 402, 14]].map(([x, y, r]) => [wx(x), y * e, r * e]);
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x, c = [0, 1, 2].map(k => Math.pow(fo[i * 3 + k] / 255, 2.5)), l = c[0] * .3 + c[1] * .55 + c[2] * .15, cie = 1 - ss(.0, .55, y / H);
    const t = [.085 + .06 * cie, .105, .27 + .10 * cie]; for (let k = 0; k < 3; k++) { const s = c[k] * .7 + l * .3; dia[i * 3 + k] = c[k]; noche[i * 3 + k] = s * t[k]; }
    let v = 0; for (const [a, b, r] of VENT) { const d = Math.hypot(x - a, (y - b) * .9) / r; v += Math.exp(-d * d * 2) * .95 + Math.exp(-d * .9) * .16; } luzV[i] = v; }
  const tA = new Float32Array(W * H), mA = new Float32Array(W * H); for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { tA[y * W + x] = muestra(tit, x - CX, y - CY); mA[y * W + x] = muestra(mas, x - CX, y - CY); }
  const tB = blur(tA, 4), tC = blur(tA, 12), tS = blur(tA, 7);
  // el anillo de adentro se reconoce como mancha conectada: los topes de las «T» quedan casi pegados y no son parte de él
  const cw = cir.info.width, ch = cir.info.height, ani = new Uint8Array(cw * ch), cola = [], rr = i => Math.hypot(i % cw - cw / 2 + .5, Math.floor(i / cw) - ch / 2 + .5) / K;
  for (let i = 0; i < cw * ch; i++) if (cir.data[i * 4 + 3] > 150 && Math.abs(rr(i) - 300) < 4) { ani[i] = 1; cola.push(i); }
  for (let n = 0; n < cola.length; n++) for (const d of [1, -1, cw, -cw]) { const j = cola[n] + d; if (!ani[j] && cir.data[j * 4 + 3] > 120 && rr(j) < 318 && rr(j) > 270) { ani[j] = 1; cola.push(j); } }
  const cerca = new Uint8Array(cw * ch); for (const i of cola) for (let b = -3; b <= 3; b++) for (let a = -3; a <= 3; a++) if (a * a + b * b < 11) cerca[i + b * cw + a] = 1;
  const esAnillo = (u, v) => cerca[Math.round(v + ch / 2 - .5) * cw + Math.round(u + cw / 2 - .5)];
  // orden del trazo: anillo de afuera, anillo de adentro (al revés), glifos y rombo central
  const orden = (r, th, an) => { const a = mod(th + TAU / 4, TAU) / TAU; r /= K; if (r > 318) return a * .5; if (r > 262 && an) return .14 + (1 - a) * .46; if (r > 172) return .36 + a * .42; return .72 + mod(a + .5, 1) * .26; };
  const PUNTAS = [[343, 0, .5, 1, 0], [300, .14, .46, -1, 0], [232, .36, .42, 1, 0], [135, .72, .26, 1, .5]];
  // partículas de los elementos
  const P = []; ELEM.forEach(([sx, sy, col, tipo], n) => { for (let i = 0; i < 30; i++) { const a = az() * TAU, v = 2.5 + az() * 11; P.push({ n, tipo, col, a, v, n0: FIN + (i < 18 ? az() * 2 : 1 + az() * 9), vida: 10 + az() * 11, t: 1.9 + az() * 2.6, g: az() * TAU, dx: sx, dy: sy }); } });
  const chis = []; for (let i = 0; i < 90; i++) chis.push({ p: az(), k: Math.floor(az() * 4), a: az() * TAU, v: .3 + az() * 1.3, vida: 4 + az() * 7, t: .8 + az() });
  const luc = []; for (let i = 0; i < 26; i++) luc.push({ x: az() * W, y: H * (.52 + az() * .46), f: az(), a: 3 + az() * 7, t: 1.1 + az() * 1.1 });
  const est = []; for (let i = 0; i < 26; i++) est.push({ x: az() * W, y: az() * 84, f: az(), t: .7 + az() * .7 });

  const cuadros = [];
  for (let f = 0; f < N; f++) {
    if (SOLO && !SOLO.includes(f)) { cuadros.push(null); continue; }
    const dib = f >= INI, p = dib ? cl((f - INI) / (FIN - INI)) * 1.04 : 1, vis = dib ? 1 : 1 - ss(F0, F1, f), t = mod(f - FIN, N), fl = Math.exp(-t / 2.4), poder = dib && f < FIN ? .35 * p : (.45 + .55 * Math.exp(-t / 9)) * vis;
    const ang = (f > (F1 + INI) / 2 ? f - N : f) * .0105, ca = Math.cos(ang), sa = Math.sin(ang), A = new Float32Array(W * H), fr = new Float32Array(W * H);
    for (let y = 12; y < H; y++) for (let x = 60; x < 570; x++) { const dx = x - CX, dy = y - CY, r = Math.hypot(dx, dy); if (r > 245) continue; const u = ca * dx + sa * dy, v = -sa * dx + ca * dy, a = muestra(cir, u, v); if (a < .004) continue; const th = Math.atan2(v, u), T = orden(r, th, esAnillo(u, v)), m = 1 - mA[y * W + x]; let k = vis; if (dib) { k = cl((p - T) / .02); if (f < FIN) fr[y * W + x] = a * m * k * Math.exp(-(p - T) / .07); } A[y * W + x] = a * m * k; }
    const g1 = blur(A, 3), g2 = blur(A, 10), g3 = blur(fr, 4), L = new Float32Array(W * H * 3);   // L: luz que se suma
    const punto = (x, y, r, c, k, rot = 0, al = 1) => { const m = Math.ceil(r * 3 * Math.max(al, 1)); for (let j = Math.max(0, Math.floor(y - m)); j <= Math.min(H - 1, y + m); j++) for (let i = Math.max(0, Math.floor(x - m)); i <= Math.min(W - 1, x + m); i++) { let a = i - x, b = j - y; if (al !== 1) { const s = Math.sin(rot), co = Math.cos(rot), u = (a * co + b * s) / al; b = -a * s + b * co; a = u; } const d = (a * a + b * b) / (r * r), z = Math.exp(-d * 1.6) * k + Math.exp(-d * 7) * k * .8, o = (j * W + i) * 3; if (z > .004) { L[o] += c[0] * z; L[o + 1] += c[1] * z; L[o + 2] += c[2] * z; } } };
    const estrella = (x, y, r, k, c) => { punto(x, y, r * .5, c, k); punto(x, y, r * .16, c, k, 0, 7); punto(x, y, r * .16, c, k, TAU / 4, 7); };
    const G = ELEM.map(([sx, sy]) => { const a = sx * RG, b = sy * RG; return [CX + ca * a - sa * b, CY + sa * a + ca * b]; });
    for (const s of est) punto(s.x, s.y, s.t, [.8, .85, 1], .12 + .3 * (.5 + .5 * Math.sin((f / N * 2 + s.f) * TAU)));
    for (const s of luc) { const w = (f / N + s.f) * TAU; punto(s.x + Math.cos(w) * s.a, s.y + Math.sin(w * 2) * s.a * .4, s.t, [1, .85, .35], .55 * cl(.35 + .65 * Math.sin(w * 2 + s.f * 9))); }
    for (const s of P) { const d = mod(f - s.n0, N); if (d > s.vida) continue; const h = d / s.vida, k = (1 - h * h) * cl(d + .6) * 1.25; let [x, y] = G[s.n]; const fre = (1 - Math.exp(-d * .22)) / .22, vx = Math.cos(s.a) * s.v + s.dx * 5, vy = Math.sin(s.a) * s.v + s.dy * 1.5;
      if (s.tipo === 'fuego') { x += vx * fre; y += vy * fre - .09 * d * d; punto(x, y, s.t * (2.3 - h * 1.5), [1, .55 - .4 * h, .12 * (1 - h)], k * 1.1, -TAU / 4, 1.5); }
      else if (s.tipo === 'agua') { const vv = vy - 5; x += vx * fre * 1.15; y += vv * fre + .24 * d * d; punto(x, y, s.t * .9, [.25, .65, 1], k * 1.3, Math.atan2(vv * Math.exp(-d * .22) + .48 * d, vx * Math.exp(-d * .22)), 2.1); }
      else if (s.tipo === 'viento') { const a = s.a + d * .2, r = 16 + fre * s.v * 1.5 + d; x += Math.cos(a) * r + s.dx * d * 1.3; y += Math.sin(a) * r * .6; punto(x, y, s.t * .62, s.col, k, Math.atan2(Math.cos(a) * .6, -Math.sin(a)), 5); }
      else { x += vx * fre; y += vy * fre + .05 * d * d; estrella(x, y, s.t * 2.5, k * .9, s.col); } }
    if (dib && f < FIN) for (const [r, a, b, s, d0] of PUNTAS) { const w = (p - a) / b; if (w < 0 || w > 1) continue; const th = -TAU / 4 + (s * w + d0) * TAU + ang, x = CX + Math.cos(th) * r * K, y = CY + Math.sin(th) * r * K, m = 1 - mA[cl(Math.round(y), 0, H - 1) * W + cl(Math.round(x), 0, W - 1)] * .85; estrella(x, y, 15, 1.25 * m, [1, .82, .5]); }
    for (const s of chis) { const [r, a, b, sg, d0] = PUNTAS[s.k], pn = a + b * s.p, d = f - (INI + pn / 1.04 * (FIN - INI)); if (d < 0 || d > s.vida) continue; const th = -TAU / 4 + (sg * s.p + d0) * TAU + ang; punto(CX + Math.cos(th) * r * K + Math.cos(s.a) * s.v * d, CY + Math.sin(th) * r * K + Math.sin(s.a) * s.v * d + .06 * d * d, s.t, [1, .7, .3], (1 - d / s.vida) * .9); }
    const ro = 60 + t * 62, fr3 = new Uint8Array(W * H * 3), onda = t < 7 ? (1 - t / 7) ** 1.5 : 0;
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x, dx = x - CX, dy = y - CY, r = Math.hypot(dx, dy), rad = Math.exp(-((r / 235) ** 2)), am = poder * (.03 + .30 * rad) + fl * (.05 + .30 * rad), vi = 1 - .5 * cl(r / 400) ** 2.2;
      let pe = [1, .86, .66], sw = .0, e3 = [0, 0, 0]; for (let n = 0; n < 4; n++) { const d = Math.hypot(x - G[n][0], y - G[n][1]), w = Math.exp(-((d / 47) ** 4)); sw += w; for (let k = 0; k < 3; k++) e3[k] += ELEM[n][2][k] * w; }
      const mz = cl(sw) * .95, on = onda * Math.exp(-(((r - ro) / 13) ** 2)) * .42, som = 1 - .55 * cl(tS[i] * 1.5), tb = .72 + .28 * poder + .3 * fl;
      for (let k = 0; k < 3; k++) { const gc = pe[k] * (1 - mz) + (sw ? e3[k] / Math.max(sw, 1) : 0) * mz; let v = (noche[i * 3 + k] + dia[i * 3 + k] * am * [1, .82, .72][k]) * vi; v += luzV[i] * [1, .5, .13][k] * .42; v *= som; v += L[i * 3 + k] * (1 - .75 * cl(tS[i] * 1.6)); v += on * [1, .85, .6][k];
        v += g2[i] * gc * (.30 + .30 * fl) + g1[i] * gc * (.50 + .25 * fl) + g3[i] * [1, .55, .15][k] * 2.2; const nuc = cl(A[i] * 1.15); v = v * (1 - nuc) + nuc * (.80 - .32 * mz + (.2 + .32 * mz) * gc);
        v += (tC[i] * .22 + tB[i] * .30) * [1, .74, .46][k] * tb; const a = cl(tA[i] * 1.08); v = v * (1 - a) + a * [1, .965, .9][k]; fr3[i * 3 + k] = Math.round(255 * Math.pow(cl(v), 1 / 2.0)); } }
    cuadros.push(fr3);
  }
  const png = (d, a) => sharp(Buffer.from(d), { raw: { width: W, height: H, channels: 3 } }).png().toFile(a);
  if (DBG) { fs.mkdirSync(DBG, { recursive: true }); await Promise.all(cuadros.map((c, i) => c && png(c, `${DBG}/g${String(i).padStart(2, '0')}.png`))); }
  if (SOLO) return;
  await png(cuadros[0], SAL + '/GlyphAtelier_Portada_630x500.png');
  const del = cuadros.map((_, i) => i === 0 ? 12 : 8), b = await gif(SAL + '/GlyphAtelier_Portada_Animada_630x500.gif', cuadros, W, H, del, { tramado: 7, quieto: 6 });
  console.log('GIF', (b / 1048576).toFixed(2), 'MB', N, 'cuadros');
})();
