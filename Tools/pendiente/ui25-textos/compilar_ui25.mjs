// Compila fuera de Unity Runtime, Editor y Tests con los parches de la tanda «ui25-textos» aplicados sobre COPIAS del arbol (no toca Assets/).
// Uso (desde la raiz):  node Tools/pendiente/ui25-textos/compilar_ui25-textos.mjs <dirScratch> [parche...]   (por defecto Logs/tanda/ui25-textos.patch; los archivos salen de origin/main)
import fs from 'node:fs';
import path from 'node:path';
import { execFileSync } from 'node:child_process';

const R = 'C:/Tamara/Unity/SpellSimulator';
const I = R + '/Tools/pendiente/ui25-textos';
const OUT = process.argv[2].replace(/\\/g, '/');
const patches = process.argv.slice(3).length ? process.argv.slice(3) : ['Logs/tanda/ui25-textos.patch'];
const U = 'C:/Program Files/Unity/Hub/Editor/6000.3.14f1/Editor/Data';
const DAG = R + '/Library/Bee/artifacts/1900b0aE.dag';
const TREE = OUT + '/tree';
fs.rmSync(TREE, { recursive: true, force: true });
fs.mkdirSync(TREE, { recursive: true });

// Copia los archivos que tocan los parches y los aplica ahí (prueba además que aplican sobre el árbol de hoy).
const replace = {};
const newFiles = [];   // archivos que crea el parche: no están en el rsp de Bee, se agregan aparte
for (const p of patches) {
  const pp = p.includes('/') ? R + '/' + p : I + '/' + p;
  const text = fs.readFileSync(pp, 'utf8');
  for (const m of text.matchAll(/^\+\+\+ b\/(\S+)/gm)) {
    const rel = m[1];
    if (replace[rel]) continue;
    fs.mkdirSync(path.dirname(TREE + '/' + rel), { recursive: true });
    const created = text.replace(/\r/g, '').includes('--- /dev/null\n+++ b/' + rel + '\n');
    if (!created) fs.writeFileSync(TREE + '/' + rel, execFileSync('git', ['show', (process.env.BASE ?? 'origin/main:') + rel], { cwd: R, maxBuffer: 1 << 26 }));
    else newFiles.push(rel);
    replace[rel] = TREE + '/' + rel;
  }
  execFileSync('git', ['apply', '--whitespace=nowarn', pp], { cwd: TREE, stdio: 'inherit' });
  console.log('parche ' + p + ': aplica');
}
const isTest = (f) => f.startsWith('Assets/_Project/Tests/EditMode/');
const isEditor = (f) => f.startsWith('Assets/_Project/Editor/');
const pick = (pred) => Object.fromEntries(Object.entries(replace).filter(([k]) => pred(k)));
const addOf = (pred) => newFiles.filter(pred).map(f => TREE + '/' + f);
const runtimeAdd = addOf(f => !isTest(f) && !isEditor(f));
const editorAdd = addOf(isEditor);
const testsAdd = addOf(isTest);

function build(asm, repl, add, refSwap) {
  const lines = fs.readFileSync(DAG + '/' + asm + '.rsp', 'utf8').split(/\r?\n/);
  const out = [];
  for (let l of lines) {
    if (!l.trim()) continue;
    if (l.startsWith('-out:')) { out.push('-out:"' + OUT + '/' + asm + '.dll"'); continue; }
    if (l.startsWith('-refout:')) { out.push('-refout:"' + OUT + '/' + asm + '.ref.dll"'); continue; }
    if (l.startsWith('/additionalfile:')) continue;
    for (const [from, to] of Object.entries(refSwap)) if (l.includes(from)) l = '-r:"' + to + '"';
    const m = l.match(/^"(Assets\/[^"]+\.cs)"$/);
    if (m && repl[m[1]]) { out.push('"' + repl[m[1]] + '"'); continue; }
    out.push(l);
  }
  for (const a of add) out.push('"' + a + '"');
  // Archivos nuevos de otras sesiones que el rsp de Bee (de la última compilación de Unity) todavía no lista.
  const dir = { 'SpellSimulator.Runtime': 'Assets/_Project/Scripts', 'SpellSimulator.Editor': 'Assets/_Project/Editor', 'SpellSimulator.Tests.EditMode': 'Assets/_Project/Tests/EditMode' }[asm];
  const listed = new Set(lines.map(l => l.replace(/^"|"$/g, '')));
  const walk = (d) => fs.readdirSync(R + '/' + d, { withFileTypes: true }).flatMap(e =>
    e.isDirectory() ? (asm === 'SpellSimulator.Editor' && e.name === 'Quest' ? [] : walk(d + '/' + e.name)) : e.name.endsWith('.cs') ? [d + '/' + e.name] : []);
  for (const f of walk(dir)) if (!listed.has(f) && !repl[f] && !newFiles.includes(f)) { out.push('"' + f + '"'); console.log('  + ' + f + ' (nuevo, fuera del rsp)'); }
  out.push('-nowarn:CS0618,CS0414,CS0649,CS0169,CS0219,CS0162,CS0067');
  // Archivos que otra sesión borró después de la última compilación de Unity: el rsp de Bee todavía los lista.
  for (let k = out.length - 1; k >= 0; k--) { const m = out[k].match(/^"?([^"]+.cs)"?$/); if (m && !fs.existsSync(path.isAbsolute(m[1]) ? m[1] : R + '/' + m[1])) { console.log('  - ' + m[1] + ' (ya no existe)'); out.splice(k, 1); } }
  const rsp = OUT + '/' + asm + '.rsp';
  fs.writeFileSync(rsp, out.join('\n'));
  try {
    execFileSync(U + '/NetCoreRuntime/dotnet.exe', [U + '/DotNetSdkRoslyn/csc.dll', '/nologo', '@' + rsp], { cwd: R, stdio: 'pipe', maxBuffer: 1 << 26 });
    console.log(asm + ': OK');
  } catch (e) {
    const txt = (e.stdout || '').toString() + (e.stderr || '').toString();
    const errs = txt.split(/\r?\n/).filter(x => / error /.test(x));
    console.log(asm + ': ' + errs.length + ' errores');
    console.log(errs.slice(0, 40).join('\n'));
    process.exitCode = 1;
  }
}
build('SpellSimulator.Runtime', pick(f => !isTest(f) && !isEditor(f)), runtimeAdd, {});
build('SpellSimulator.Editor', pick(isEditor), editorAdd, { 'dag/SpellSimulator.Runtime.ref.dll': OUT + '/SpellSimulator.Runtime.ref.dll' });
build('SpellSimulator.Tests.EditMode', pick(isTest), testsAdd, {
  'dag/SpellSimulator.Runtime.ref.dll': OUT + '/SpellSimulator.Runtime.ref.dll',
  'dag/SpellSimulator.Editor.ref.dll': OUT + '/SpellSimulator.Editor.ref.dll',
});
