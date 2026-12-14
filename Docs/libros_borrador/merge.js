// Funde extras.json en Assets/_Project/Data/Lore/glifos.json (no pisa lo que ya tiene `how`/`tip`/`related`/intro del libro).
// Uso (cuando Unity esté libre y no haya build): node Docs/libros_borrador/merge.js
const fs = require('fs');
const path = require('path');
const target = path.join(__dirname, '../../Assets/_Project/Data/Lore/glifos.json');
const raw = fs.readFileSync(target, 'utf8');
const nl = raw.includes('\r\n') ? '\r\n' : '\n';
const lore = JSON.parse(raw);
const extra = JSON.parse(fs.readFileSync(path.join(__dirname, 'extras.json'), 'utf8'));
let n = 0;
for (const [id, e] of Object.entries(extra.glyphs)) {
  const g = lore.glyphs[id];
  if (!g) { console.warn('glifo sin entrada:', id); continue; }
  for (const k of ['how', 'tip', 'related']) if (e[k] !== undefined && g[k] === undefined) { g[k] = e[k]; n++; }
  for (const r of e.related || []) if (!lore.glyphs[r]) console.warn('pariente inexistente:', id, '->', r);
}
for (const b of lore.books) {
  const e = extra.books[b.id];
  if (!e) continue;
  for (const k of ['introHeading', 'introBody', 'outro', 'emblem']) if (e[k] !== undefined && b[k] === undefined) { b[k] = e[k]; n++; }
}
// Formato compacto: una línea por glifo y por libro, como el archivo original.
const out = ['{', `  "_comment": ${JSON.stringify(lore._comment)},`, '  "glyphs": {'];
const gk = Object.keys(lore.glyphs);
gk.forEach((k, i) => out.push(`    ${JSON.stringify(k)}: ${JSON.stringify(lore.glyphs[k])}${i < gk.length - 1 ? ',' : ''}`));
out.push('  },', `  "starting": ${JSON.stringify(lore.starting)},`, '  "books": [');
lore.books.forEach((b, i) => out.push(`    ${JSON.stringify(b)}${i < lore.books.length - 1 ? ',' : ''}`));
out.push('  ]', '}');
JSON.parse(out.join('\n'));
fs.writeFileSync(target, out.join(nl) + nl);
console.log('campos agregados:', n);
