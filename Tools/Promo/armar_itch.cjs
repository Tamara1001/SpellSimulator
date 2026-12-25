// Imágenes de la página de itch de Glyph Atelier: portada fija, banner, hero, social, logo, favicon, fondos y capturas.
// Uso (desde la raíz del repo; la primera vez, `npm ci` en Docs/Itch/_script): node Tools/Promo/armar_itch.cjs [solo: hero banner social embed logo favicon fondo capturas portada]
// Todo en CPU con sharp. Sale de los logos de Assets/_Project y de Docs/Capturas; escribe en Docs/Itch.
const path = require('path'), fs = require('fs');
const RAIZ = path.resolve(__dirname, '../..'), SAL = path.join(RAIZ, 'Docs/Itch'), ART = path.join(RAIZ, 'Assets/_Project');
let sharp;
try { sharp = require(path.join(SAL, '_script/node_modules/sharp')); }
catch { console.error('Falta sharp: corré `npm ci` en Docs/Itch/_script'); process.exit(1); }

// Foto de base de hero, banner, social y fondo del embed. Si se cambia, corregir TORRE y LUCES (píxeles de la foto).
const FOTO = path.join(RAIZ, 'Docs/Capturas/arte_mapa2/arboles_general_despues.png');
const TORRE = [636, 262];   // centro de la torre
const LUCES = [[618, 372, 9], [647, 373, 9], [633, 379, 5], [619, 340, 5], [646, 340, 5], [647, 304, 5], [606, 303, 4], [672, 302, 4], [671, 337, 4], [597, 334, 4], [634, 266, 13]]; // x, y, radio
const LAGO = { x: 272, y: 517, rx: 160, ry: 50 };   // el agua de esta foto tiene una trama de puntos: se suaviza ahí
// Capturas del juego, en el orden en que van en itch. Se copian tal cual, sin retoque.
const CAPTURAS = {
  '1_torre': 'luz26/plaza_actual.png',
  '2_biblioteca': 'luz26/torre_pb_actual.png',
  '3_laboratorio': 'luz26/lab_actual.png',
  '4_mesa_de_trabajo': 'cajas_torre_despues_biblioteca.png',
  '5_terraza_de_cristal': 'arte_mapa4/terraza_cristal_despues.png',
  '6_pradera': 'luz26/pradera_actual.png',
};
const ELEM = [[-1, -1, [1, .42, .10]], [1, -1, [.25, .65, 1]], [1, 1, [1, .78, .25]], [-1, 1, [.45, 1, .72]]]; // fuego, agua, tierra, viento
const cl = (v, a = 0, b = 1) => v < a ? a : v > b ? b : v;
let q = 7; const az = () => (q = (Math.imul(q, 1103515245) + 12345) & 0x7fffffff) / 0x7fffffff;

/** Alfa de un PNG del logo, a escala K y centrado en (cx, cy) de un lienzo W×H (0..1). */
async function capa(archivo, W, H, cx, cy, K) {
  const f = path.join(ART, archivo), m = await sharp(f).metadata();
  const { data, info } = await sharp(f).resize(Math.round(m.width * K), Math.round(m.height * K)).ensureAlpha().raw().toBuffer({ resolveWithObject: true });
  const a = new Float32Array(W * H), x0 = Math.round(cx - info.width / 2), y0 = Math.round(cy - info.height / 2);
  for (let y = 0; y < info.height; y++) for (let x = 0; x < info.width; x++) { const X = x + x0, Y = y + y0; if (X >= 0 && Y >= 0 && X < W && Y < H) a[Y * W + X] = data[(y * info.width + x) * 4 + 3] / 255; }
  return a;
}
/** Desenfoque de caja en 3 pasadas (float, sin perder los brillos débiles). */
function blur(a, W, H, r) {
  r = Math.max(1, Math.round(r)); const n = 2 * r + 1; let s = a;
  for (let p = 0; p < 3; p++) {
    const t = new Float32Array(W * H), u = new Float32Array(W * H);
    for (let y = 0; y < H; y++) { let c = 0; const o = y * W; for (let x = -r; x < W; x++) { if (x + r < W) c += s[o + x + r]; if (x - r - 1 >= 0) c -= s[o + x - r - 1]; if (x >= 0) t[o + x] = c / n; } }
    for (let x = 0; x < W; x++) { let c = 0; for (let y = -r; y < H; y++) { if (y + r < H) c += t[(y + r) * W + x]; if (y - r - 1 >= 0) c -= t[(y - r - 1) * W + x]; if (y >= 0) u[y * W + x] = c / n; } }
    s = u;
  }
  return s;
}
/** Círculo (sin lo que tapa el título), título y color de cada píxel del círculo. */
async function logo(W, H, cx, cy, K) {
  const c = await capa('Resources/UI/logo_circle.png', W, H, cx, cy, K), m = await capa('Resources/UI/logo_circle_mask2.png', W, H, cx, cy, K), t = await capa('UI/Sprites/Logo/logo_title.png', W, H, cx, cy, K);
  for (let i = 0; i < c.length; i++) c[i] *= 1 - m[i];
  const color = (x, y, base) => { let sw = 0; const e = [0, 0, 0]; for (const [sx, sy, col] of ELEM) { const d = Math.hypot(x - cx - sx * 162.5 * K, y - cy - sy * 162.5 * K), w = Math.exp(-((d / (72 * K)) ** 4)); sw += w; for (let k = 0; k < 3; k++) e[k] += col[k] * w; } const z = cl(sw) * .95; return [z, base.map((b, k) => b * (1 - z) + e[k] / Math.max(sw, 1) * z)]; };
  return { c, t, color };
}

/** Escena nocturna: la foto llevada al anochecer, luces de la torre, estrellas, luciérnagas y, si se pide, el logo encendido. */
async function escena(nombre, W, H, { zoom, torre, L, brillo = 1, foto = 0, texto }) {
  q = 7;
  const w = Math.round(1280 * zoom), h = Math.round(720 * zoom), left = Math.round(TORRE[0] * zoom - torre[0]), top = Math.round(TORRE[1] * zoom - torre[1]);
  if (left < 0 || top < 0 || left + W > w || top + H > h) throw new Error(`${nombre}: la foto no cubre el lienzo (${left},${top} de ${w}x${h})`);
  const e = LAGO, mas = Buffer.from(`<svg xmlns="http://www.w3.org/2000/svg" width="1280" height="720"><defs><radialGradient id="r"><stop offset=".88" stop-color="#fff"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></radialGradient></defs><ellipse cx="${e.x}" cy="${e.y}" rx="${e.rx}" ry="${e.ry}" fill="url(#r)"/></svg>`);
  const agua = await sharp(await sharp(FOTO).removeAlpha().blur(7).png().toBuffer()).ensureAlpha().composite([{ input: mas, blend: 'dest-in' }]).png().toBuffer();
  const base = await sharp(FOTO).removeAlpha().composite([{ input: agua }]).png().toBuffer();
  let im = sharp(await sharp(base).resize(w, h, { kernel: 'cubic' }).png().toBuffer()).extract({ left, top, width: W, height: H }).removeAlpha();
  if (foto) im = im.blur(foto);
  const f = await im.raw().toBuffer(), luz = new Float32Array(W * H * 3), P = (x, y, r, col, k) => { const m = Math.ceil(r * 3); for (let j = Math.max(0, Math.floor(y - m)); j <= Math.min(H - 1, y + m); j++) for (let i = Math.max(0, Math.floor(x - m)); i <= Math.min(W - 1, x + m); i++) { const d = ((i - x) ** 2 + (j - y) ** 2) / (r * r), z = k * (Math.exp(-d * 1.6) + .8 * Math.exp(-d * 7)); for (let n = 0; n < 3; n++) luz[(j * W + i) * 3 + n] += col[n] * z; } };
  for (const [x, y, r] of LUCES) { const X = x * zoom - left, Y = y * zoom - top; P(X, Y, r * zoom * .8, [1, .55, .16], .55); P(X, Y, r * zoom * 2.6, [1, .5, .14], .10); }
  const s = Math.sqrt(W * H / 315000);
  for (let i = 0; i < 34 * s; i++) P(az() * W, az() * H * .28, (.7 + az() * .7) * s, [.8, .85, 1], .14 + az() * .3);
  for (let i = 0; i < 30 * s; i++) P(az() * W, H * (.5 + az() * .48), (1 + az()) * s, [1, .85, .35], .2 + az() * .5);
  const g = L && await logo(W, H, L.cx, L.cy, L.K), out = Buffer.alloc(W * H * 3);
  const b1 = g && blur(g.c, W, H, 4.5 * L.K), b2 = g && blur(g.c, W, H, 15 * L.K), t1 = g && blur(g.t, W, H, 6 * L.K), t2 = g && blur(g.t, W, H, 18 * L.K), ts = g && blur(g.t, W, H, 11 * L.K);
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    const i = y * W + x, c = [0, 1, 2].map(k => Math.pow(f[i * 3 + k] / 255, 2.4)), l = c[0] * .3 + c[1] * .55 + c[2] * .15, cie = 1 - cl(y / H / .55), vi = 1 - .5 * cl(Math.hypot((x - W / 2) / W, (y - H / 2) / H) * 1.35) ** 2;
    const r = g ? Math.hypot(x - L.cx, y - L.cy) / (340 * L.K) : 9, halo = Math.exp(-r * r) * .30, [z, gc] = g ? g.color(x, y, [1, .86, .66]) : [0, [0, 0, 0]], som = g ? 1 - .55 * cl(ts[i] * 1.5) : 1, a = g ? cl(g.t[i] * 1.08) : 0, nuc = g ? cl(g.c[i] * 1.15) : 0;
    for (let k = 0; k < 3; k++) {
      const s2 = c[k] * .72 + l * .28; let v = (s2 * [.13 + .05 * cie, .15, .33 + .08 * cie][k] * 1.25 * brillo + c[k] * halo * [1, .82, .72][k]) * vi;
      v = (v + luz[i * 3 + k] * brillo) * som;
      if (g) { v += b2[i] * gc[k] * .45 + b1[i] * gc[k] * .65; v = v * (1 - nuc) + nuc * (.80 - .32 * z + (.2 + .32 * z) * gc[k]); v += (t2[i] * .22 + t1[i] * .30) * [1, .74, .46][k]; v = v * (1 - a) + a * [1, .965, .9][k]; }
      out[i * 3 + k] = Math.round(255 * Math.pow(cl(v), .5));
    }
  }
  let r = sharp(out, { raw: { width: W, height: H, channels: 3 } });
  if (texto) {
    const letra = async (color, alto) => { const { data, info } = await sharp({ text: { text: `<span foreground="${color}">${texto.t}</span>`, font: 'Lora', fontfile: path.join(ART, 'Art/Fonts/Lora-Regular.ttf'), rgba: true, height: alto, width: W } }).png().toBuffer({ resolveWithObject: true }); return { data, info }; };
    const t = await letra('#fff3d6', texto.alto), left2 = Math.round((W - t.info.width) / 2), top2 = Math.round(texto.y - t.info.height / 2);
    const som = await sharp({ create: { width: W, height: H, channels: 4, background: '#0000' } }).composite([{ input: (await letra('#120a20', texto.alto)).data, left: left2, top: top2 }]).png().toBuffer();
    const bl = await sharp(som).blur(5).png().toBuffer();
    r = r.composite([{ input: bl }, { input: bl }, { input: bl }, { input: t.data, left: left2, top: top2 }]);
  }
  await r.png({ compressionLevel: 9 }).toFile(path.join(SAL, nombre));
}

const TAREAS = {
  portada: async () => fs.copyFileSync(path.join(SAL, 'GlyphAtelier_Portada_630x500.png'), path.join(SAL, 'portada_630x500.png')), // la rehace _script/portada_gif.cjs
  hero: () => escena('hero_1920x1080.png', 1920, 1080, { zoom: 1.75, torre: [960, 420], L: { cx: 960, cy: 540, K: 1.36 } }),
  banner: () => escena('banner_960.png', 960, 300, { zoom: .92, torre: [480, 128], L: { cx: 480, cy: 150, K: .74 } }),
  social: () => escena('social_1200x630.png', 1200, 630, { zoom: 1.1, torre: [600, 230], L: { cx: 600, cy: 272, K: .74 }, texto: { t: 'La magia se dibuja', alto: 46, y: 577 } }),
  embed: () => escena('fondo_embed.png', 1280, 720, { zoom: 1.06, torre: [640, 262], foto: 1.2, brillo: .85 }),
  async logo() { // transparente: sombra violeta (se lee también sobre fondo claro), brillo de color y trazo
    const W = 1040, H = 800, g = await logo(W, H, W / 2, H / 2, 1), o = Buffer.alloc(W * H * 4), u = g.c.map((v, i) => Math.max(v, g.t[i])), s1 = blur(u, W, H, 5), s2 = blur(u, W, H, 12), gl = blur(g.c, W, H, 4);
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
      const i = y * W + x, [z, gc] = g.color(x, y, [1, .86, .66]); let A = cl(Math.max(s1[i] * 1.9, s2[i] * 1.6)) * .85, C = [.10, .06, .18];
      const pon = (col, a) => { const n = a + A * (1 - a); if (n > 0) C = C.map((v, k) => (col[k] * a + v * A * (1 - a)) / n); A = n; };
      pon(gc, cl(gl[i] * .9) * .8); pon(gc.map(v => .80 - .32 * z + (.2 + .32 * z) * v).map(v => Math.sqrt(cl(v))), cl(g.c[i] * 1.15)); pon([1, .985, .95], cl(g.t[i] * 1.08));
      for (let k = 0; k < 3; k++) o[i * 4 + k] = Math.round(cl(C[k]) * 255); o[i * 4 + 3] = Math.round(cl(A) * 255);
    }
    await sharp(o, { raw: { width: W, height: H, channels: 4 } }).png({ compressionLevel: 9 }).toFile(path.join(SAL, 'logo.png'));
  },
  async favicon() { // el círculo del logo, simplificado para que se lea a 32 px, sobre el violeta y dorado del menú
    const n = [['#ff7a2e', 88, 88], ['#58b4ff', 168, 88], ['#ffd04f', 168, 168], ['#6cf0a8', 88, 168]].map(([c, x, y]) => `<circle cx="${x}" cy="${y}" r="17" fill="${c}"/>`).join('');
    const svg = Buffer.from(`<svg xmlns="http://www.w3.org/2000/svg" width="256" height="256"><defs><linearGradient id="g" x2="0" y2="1"><stop stop-color="#5b3285"/><stop offset="1" stop-color="#2b1744"/></linearGradient></defs><rect x="6" y="6" width="244" height="244" rx="52" fill="url(#g)" stroke="#f0b84a" stroke-width="12"/><circle cx="128" cy="128" r="88" fill="none" stroke="#fff6e4" stroke-width="13"/><path d="M128 84 172 128 128 172 84 128Z" fill="none" stroke="#fff6e4" stroke-width="13" stroke-linejoin="round"/>${n}</svg>`);
    for (const t of [32, 64, 256]) await sharp(svg, { density: 288 }).resize(t, t).png().toFile(path.join(SAL, `favicon_${t}.png`));
  },
  async fondo() { // mosaico de 512: el círculo del logo a tresbolillo, apenas visible
    const N = 512, a = new Float32Array(N * N), K = .46;
    for (const [x, y] of [[256, 256], [0, 0], [N, 0], [0, N], [N, N]]) (await capa('Resources/UI/logo_circle.png', N, N, x, y, K)).forEach((v, i) => { a[i] = Math.max(a[i], v); });
    const o = Buffer.alloc(N * N * 3), b = [27, 18, 48], t = [150, 118, 205];
    for (let i = 0; i < N * N; i++) for (let k = 0; k < 3; k++) o[i * 3 + k] = Math.round(b[k] + (t[k] - b[k]) * a[i] * .17);
    const gemas = [[256, 0], [0, 256], [256, N], [N, 256]].map(([x, y]) => `<path d="M${x} ${y - 7}l7 7-7 7-7-7z" fill="#f0b84a" fill-opacity=".4"/>`).join('');
    await sharp(o, { raw: { width: N, height: N, channels: 3 } }).composite([{ input: Buffer.from(`<svg xmlns="http://www.w3.org/2000/svg" width="${N}" height="${N}">${gemas}</svg>`) }]).png({ compressionLevel: 9 }).toFile(path.join(SAL, 'fondo_pagina.png'));
  },
  async capturas() {
    fs.mkdirSync(path.join(SAL, 'capturas'), { recursive: true });
    for (const [n, f] of Object.entries(CAPTURAS)) fs.copyFileSync(path.join(RAIZ, 'Docs/Capturas', f), path.join(SAL, 'capturas', n + '.png'));
  },
};
(async () => {
  const pedidas = process.argv.slice(2), mal = pedidas.find(p => !TAREAS[p]); if (mal) throw new Error('No existe la pieza «' + mal + '». Hay: ' + Object.keys(TAREAS).join(' '));
  for (const t of pedidas.length ? pedidas : Object.keys(TAREAS)) { await TAREAS[t](); console.log('listo', t); }
})().catch(e => { console.error(e.message); process.exit(1); });
