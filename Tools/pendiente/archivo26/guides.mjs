import fs from 'fs';
const text = fs.readFileSync(process.argv[2], 'utf8');
const docs = text.split(/\n--- !u!/); const byId = {}; const gos = {};
for (const d of docs) { const h = d.match(/^(\d+) &(\d+)/); if (!h) continue; byId[h[2]] = d; if (h[1] === '1') gos[h[2]] = d; }
for (const [id, d] of Object.entries(gos)) {
  const n = d.match(/m_Name: (.*)/)?.[1]; if (!/^TutCanvas_(archive|rune)/.test(n)) continue;
  for (const m of d.matchAll(/component: \{fileID: (\d+)\}/g)) { const c = byId[m[1]]; if (c && /pages:/.test(c) && /signAngle/.test(c)) {
    const pages = [...c.matchAll(/sigil: (\S*)\s+signId: (\S*)\s+signCount: (\d+)\s+signAngle: ([\d.-]+)/g)].map(x => x.slice(1).join('/'));
    console.log(n, '| pages', pages.join(' ; '), '| doneGlow', c.match(/doneGlow: \{fileID: (\d+)/)?.[1], '| hidden', c.match(/hiddenUntilFailures: (\d+)/)?.[1], '| externo', c.match(/doneExternally: (\d)/)?.[1]);
  } }
}
