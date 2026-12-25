import fs from 'fs'; import path from 'path';
const text = fs.readFileSync(process.argv[2], 'utf8');
const docs = text.split(/\n--- !u!/);
const byId = {}; const gos = {};
for (const d of docs) { const h = d.match(/^(\d+) &(\d+)/); if (!h) continue; byId[h[2]] = { type: h[1], d }; if (h[1] === '1') gos[h[2]] = d; }
// guid -> script
const guidName = {};
function walk(dir) { for (const e of fs.readdirSync(dir, { withFileTypes: true })) { const p = path.join(dir, e.name); if (e.isDirectory()) walk(p); else if (e.name.endsWith('.cs.meta')) { const g = fs.readFileSync(p, 'utf8').match(/guid: (\w+)/)?.[1]; if (g) guidName[g] = e.name.replace('.cs.meta', ''); } } }
walk('C:/Tamara/Unity/SpellSimulator/Assets/_Project/Scripts');
const types = { 4: 'Transform', 23: 'MeshRenderer', 33: 'MeshFilter', 54: 'Rigidbody', 65: 'BoxCollider', 64: 'MeshCollider', 135: 'SphereCollider', 136: 'CapsuleCollider', 108: 'Light' };
for (const n of process.argv.slice(3)) {
  for (const [id, d] of Object.entries(gos)) {
    if (d.match(/m_Name: (.*)/)?.[1] !== n) continue;
    const comps = [...d.matchAll(/component: \{fileID: (\d+)\}/g)].map(m => { const c = byId[m[1]]; if (!c) return '?'; if (c.type === '114') { const g = c.d.match(/m_Script: \{fileID: \d+, guid: (\w+)/)?.[1]; return guidName[g] || ('script ' + g); } let s = types[c.type] || ('t' + c.type); if (c.type === '54') s += '(mass ' + c.d.match(/m_Mass: ([\d.]+)/)?.[1] + ', kin ' + c.d.match(/m_IsKinematic: (\d)/)?.[1] + ')'; return s; });
    console.log(n + ' [active ' + d.match(/m_IsActive: (\d)/)?.[1] + ']: ' + comps.join(', '));
  }
}
