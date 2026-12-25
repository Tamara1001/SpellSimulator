// Mallas de Art/Generated (.asset de texto) a JSON {nombre: {P, C, T: [submallas]}}. Uso: node malla_asset.mjs <salida.json> <nombre=ruta.asset>...
import fs from 'fs';
const half = h => { const s = h & 0x8000 ? -1 : 1, e = (h >> 10) & 31, f = h & 1023; return s * (e ? 2 ** (e - 15) * (1 + f / 1024) : 2 ** -14 * f / 1024); };
const read = [(b, o) => b.readFloatLE(o), (b, o) => half(b.readUInt16LE(o)), (b, o) => b[o] / 255];
const size = [4, 2, 1], out = {};
for (const arg of process.argv.slice(3)) {
  const [name, file] = arg.split('='), t = fs.readFileSync(file, 'utf8');
  const n = +/m_VertexCount: (\d+)/.exec(t)[1], vb = Buffer.from(/_typelessdata: (\w*)/.exec(t)[1], 'hex'), ib = Buffer.from(/m_IndexBuffer: (\w*)/.exec(t)[1], 'hex');
  const ch = [.../m_Channels:([\s\S]*?)m_DataSize/.exec(t)[1].matchAll(/stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)/g)].map(m => m.slice(1, 5).map(Number));
  const stride = vb.length / n;
  if (!Number.isInteger(stride) || ch.some(c => c[3] && c[0] !== 0) || !read[ch[3][2]]) throw new Error(file + ': formato de vértices no previsto');
  const get = ([, o, f], k) => Array.from({ length: n * 3 }, (_, i) => read[f](vb, Math.floor(i / 3) * stride + o + (i % 3) * size[f]));
  const wide = /m_IndexFormat: 1/.test(t), subs = [...t.matchAll(/firstByte: (\d+)\s+indexCount: (\d+)/g)];
  out[name] = { P: get(ch[0]), C: get(ch[3]), T: subs.map(m => Array.from({ length: +m[2] }, (_, i) => wide ? ib.readUInt32LE(+m[1] + i * 4) : ib.readUInt16LE(+m[1] + i * 2))) };
  console.log(name, subs.reduce((a, m) => a + m[2] / 3, 0), 'triángulos');
}
fs.writeFileSync(process.argv[2], JSON.stringify(out));
