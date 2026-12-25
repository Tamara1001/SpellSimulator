// Compila fuera de Unity (Roslyn del Editor + rsp de Bee, como Logs/tanda/compilar_prueba.mjs) los ensamblados Runtime, Editor y Tests
// con los parches y archivos nuevos de la sesión «info» aplicados sobre COPIAS del árbol actual. No toca Assets/ ni Library/.
// Uso (desde la raíz del proyecto):  node Tools/pendiente/info/compilar_info.mjs <dirScratch> [parche...]
import fs from 'node:fs';
import path from 'node:path';
import { execFileSync } from 'node:child_process';

const R = 'C:/Tamara/Unity/SpellSimulator';
const I = R + '/Tools/pendiente/info';
const OUT = process.argv[2].replace(/\\/g, '/');
const patches = process.argv.slice(3).length ? process.argv.slice(3) : ['KI-208-209.patch', 'KI-208-VrHeldBook.patch', 'juguetes.patch'];
const U = 'C:/Program Files/Unity/Hub/Editor/6000.3.14f1/Editor/Data';
const DAG = R + '/Library/Bee/artifacts/1900b0aE.dag';
const TREE = OUT + '/tree';
fs.rmSync(TREE, { recursive: true, force: true });
fs.mkdirSync(TREE, { recursive: true });

// Copia los archivos que tocan los parches y los aplica ahí (prueba además que aplican sobre el árbol de hoy).
const replace = {};
for (const p of patches) {
  const text = fs.readFileSync(I + '/' + p, 'utf8');
  for (const m of text.matchAll(/^\+\+\+ b\/(\S+)/gm)) {
    const rel = m[1];
    if (replace[rel]) continue;
    fs.mkdirSync(path.dirname(TREE + '/' + rel), { recursive: true });
    if (fs.existsSync(R + '/' + rel)) fs.copyFileSync(R + '/' + rel, TREE + '/' + rel);
    replace[rel] = TREE + '/' + rel;
  }
  execFileSync('git', ['apply', '--whitespace=nowarn', I + '/' + p], { cwd: TREE, stdio: 'inherit' });
  console.log('parche ' + p + ': aplica');
}
const isTest = (f) => f.startsWith('Assets/_Project/Tests/EditMode/');
const isEditor = (f) => f.startsWith('Assets/_Project/Editor/');
const pick = (pred) => Object.fromEntries(Object.entries(replace).filter(([k]) => pred(k)));
const runtimeAdd = [I + '/BookSealMath.cs', I + '/InteractHintRules.cs', I + '/InteractHint.cs'];
const testsAdd = [I + '/BookSealMathTests.cs', I + '/InteractHintRulesTests.cs'];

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
  out.push('-nowarn:CS0618,CS0414,CS0649,CS0169,CS0219,CS0162,CS0067');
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
build('SpellSimulator.Editor', pick(isEditor), [], { 'dag/SpellSimulator.Runtime.ref.dll': OUT + '/SpellSimulator.Runtime.ref.dll' });
build('SpellSimulator.Tests.EditMode', pick(isTest), testsAdd, {
  'dag/SpellSimulator.Runtime.ref.dll': OUT + '/SpellSimulator.Runtime.ref.dll',
  'dag/SpellSimulator.Editor.ref.dll': OUT + '/SpellSimulator.Editor.ref.dll',
});
