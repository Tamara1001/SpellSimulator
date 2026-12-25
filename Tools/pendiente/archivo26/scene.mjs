// Lee Pradera.unity (texto) y da la pose de mundo de objetos por nombre. Uso: node scene.mjs <escena> <nombre>...
import fs from 'fs';
const text = fs.readFileSync(process.argv[2], 'utf8');
const docs = text.split(/\n--- !u!/);
const go = {}, tr = {}, nameToGo = {};
for (const d of docs) {
  const h = d.match(/^(\d+) &(\d+)/); if (!h) continue;
  const [_, type, id] = h;
  if (type === '1') { const n = d.match(/m_Name: (.*)/)?.[1]; go[id] = { name: n, comps: [...d.matchAll(/component: \{fileID: (\d+)\}/g)].map(m => m[1]) }; (nameToGo[n] ||= []).push(id); }
  if (type === '4' || type === '224') {
    const num = (k) => { const m = d.match(new RegExp(k + ': \\{x: ([-\\d.e]+), y: ([-\\d.e]+), z: ([-\\d.e]+)(?:, w: ([-\\d.e]+))?')); return m ? m.slice(1).filter(x => x !== undefined).map(Number) : null; };
    tr[id] = { go: d.match(/m_GameObject: \{fileID: (\d+)\}/)?.[1], p: num('m_LocalPosition'), r: num('m_LocalRotation'), s: num('m_LocalScale'), f: d.match(/m_Father: \{fileID: (\d+)\}/)?.[1] };
  }
}
const qmul = (a, b) => [a[3]*b[0]+a[0]*b[3]+a[1]*b[2]-a[2]*b[1], a[3]*b[1]-a[0]*b[2]+a[1]*b[3]+a[2]*b[0], a[3]*b[2]+a[0]*b[1]-a[1]*b[0]+a[2]*b[3], a[3]*b[3]-a[0]*b[0]-a[1]*b[1]-a[2]*b[2]];
const qrot = (q, v) => { const p = [v[0], v[1], v[2], 0]; const c = [-q[0], -q[1], -q[2], q[3]]; const r = qmul(qmul(q, p), c); return r.slice(0, 3); };
function world(tid) {
  const t = tr[tid]; if (!t) return { p: [0,0,0], r: [0,0,0,1], s: [1,1,1] };
  if (!t.f || t.f === '0') return { p: t.p, r: t.r, s: t.s };
  const w = world(t.f);
  const lp = qrot(w.r, [t.p[0]*w.s[0], t.p[1]*w.s[1], t.p[2]*w.s[2]]);
  return { p: [w.p[0]+lp[0], w.p[1]+lp[1], w.p[2]+lp[2]], r: qmul(w.r, t.r), s: [w.s[0]*t.s[0], w.s[1]*t.s[1], w.s[2]*t.s[2]] };
}
const trOf = (gid) => Object.keys(tr).find(k => tr[k].go === gid);
const out = {};
for (const n of process.argv.slice(3)) {
  for (const gid of nameToGo[n] || []) {
    const w = world(trOf(gid));
    out[n] = { pos: w.p.map(x => +x.toFixed(3)), fwd: qrot(w.r, [0,0,1]).map(x => +x.toFixed(3)), up: qrot(w.r, [0,1,0]).map(x => +x.toFixed(3)) };
  }
}
console.log(JSON.stringify(out, null, 1));
