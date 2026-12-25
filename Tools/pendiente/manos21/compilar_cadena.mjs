// manos21 sobre origin/main + controles21 (git archive, sin los cambios sin commitear de otras sesiones del árbol).
// Uso (desde la raíz del proyecto): node Tools/pendiente/manos21/compilar_cadena.mjs <dirScratch>
// Compila fuera de Unity (Roslyn del Editor + rsp de Bee) Runtime, Editor y Tests con la tanda en COPIAS. No toca Assets/ ni Library/.
import fs from 'node:fs';
import path from 'node:path';
import { execFileSync } from 'node:child_process';

const R = 'C:/Tamara/Unity/SpellSimulator';
const P = R + '/Assets/_Project';
const T = R + '/Logs/tanda';
const OUT = process.argv[2].replace(/\\/g, '/');
const U = 'C:/Program Files/Unity/Hub/Editor/6000.3.14f1/Editor/Data';
const DAG = R + '/Library/Bee/artifacts/1900b0aE.dag';
fs.mkdirSync(OUT + '/src', { recursive: true });
const BASE = OUT + '/base';
fs.rmSync(BASE, { recursive: true, force: true });
fs.mkdirSync(BASE, { recursive: true });
execFileSync('bash', ['-c', 'git -C "' + R + '" archive origin/main Assets/_Project | tar -x -C "' + BASE + '"'], { stdio: 'inherit' });
// manos21 va DESPUÉS de controles21 (vr-agarre): la base es origin/main + controles21-codigo.patch.
execFileSync('bash', ['-c', 'cd "' + BASE + '" && git apply -p1 "' + T + '/controles21/controles21-codigo.patch"'], { stdio: 'inherit' });

function applyPairs(pairFile, src) {
  const py = fs.readFileSync(pairFile, 'utf8');
  const re = /rep\('''([\s\S]*?)''', '''([\s\S]*?)'''\)/g;
  let s = fs.readFileSync(src, 'utf8').replace(/\r\n/g, '\n');
  let m;
  while ((m = re.exec(py))) {
    const c = s.split(m[1]).length - 1;
    if (c !== 1) throw new Error('parche ' + pairFile + ' FALLA (' + c + '): ' + m[1].slice(0, 80));
    s = s.replace(m[1], () => m[2]);
  }
  return s;
}
let n = 0;
function stage(name, content) { const p = OUT + '/src/' + (n++) + '_' + name; fs.writeFileSync(p, content); return p; }

const TP = R + "/Tools/pendiente";
const runtimeReplace = {};
for (const f of ["Player/VrControlsPanel", "Player/VrHandButtons", "Player/VrHandInput", "Player/PlayerInteractor.Vr", "World/PhysicalTool", "Player/PlayerMovement", "Player/MovementMath", "Player/VrHandFeedback", "Player/ObjectMover"]) runtimeReplace["Assets/_Project/Scripts/" + f + ".cs"] = TP + "/manos21/" + f.split("/")[1] + ".cs";
const runtimeAdd = [TP + "/manos21/HandReleaseMath.cs", TP + "/manos21/VrHandHints.cs", TP + "/manos21/PlayerInteractor.HandReach.cs"];
const editorReplace = {};
const editorAdd = [];
const testsReplace = {};
const testsAdd = [TP + "/manos21/HandReleaseTests.cs"];

// Carpeta de cada asmdef: los .cs se listan del disco (si otra sesion agrego o borro archivos, el rsp de Bee no lo sabe).
const FOLDERS = {
  'SpellSimulator.Runtime': { dir: 'Assets/_Project/Scripts', skip: [] },
  'SpellSimulator.Editor': { dir: 'Assets/_Project/Editor', skip: ['Assets/_Project/Editor/Quest/'] },
  'SpellSimulator.Tests.EditMode': { dir: 'Assets/_Project/Tests/EditMode', skip: [] },
};
function listCs(dir, skip) {
  const out = [];
  const walk = d => {
    for (const e of fs.readdirSync(BASE + '/' + d, { withFileTypes: true })) {
      const p = d + '/' + e.name;
      if (skip.some(x => (p + '/').startsWith(x))) continue;
      if (e.isDirectory()) walk(p); else if (e.name.endsWith('.cs')) out.push(p);
    }
  };
  walk(dir);
  return out;
}
function build(asm, replace, add, refSwap) {
  const lines = fs.readFileSync(DAG + '/' + asm + '.rsp', 'utf8').split(/\r?\n/);
  const out = [];
  for (let l of lines) {
    if (!l.trim()) continue;
    if (l.startsWith('-out:')) { out.push('-out:"' + OUT + '/' + asm + '.dll"'); continue; }
    if (l.startsWith('-refout:')) { out.push('-refout:"' + OUT + '/' + asm + '.ref.dll"'); continue; }
    if (l.startsWith('/additionalfile:')) continue;
    for (const [from, to] of Object.entries(refSwap)) if (l.includes(from)) l = '-r:"' + to + '"';
    if (/^"Assets\/_Project\/[^"]+\.cs"$/.test(l)) continue;   // la lista se arma abajo desde la carpeta (el rsp queda viejo)
    out.push(l);
  }
  const f = FOLDERS[asm];
  for (const c of listCs(f.dir, f.skip)) out.push('"' + (replace[c] || BASE + '/' + c) + '"');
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
build('SpellSimulator.Runtime', runtimeReplace, runtimeAdd, {});
build('SpellSimulator.Editor', editorReplace, editorAdd, { 'dag/SpellSimulator.Runtime.ref.dll': OUT + '/SpellSimulator.Runtime.ref.dll' });
build('SpellSimulator.Tests.EditMode', testsReplace, testsAdd, {
  'dag/SpellSimulator.Runtime.ref.dll': OUT + '/SpellSimulator.Runtime.ref.dll',
  'dag/SpellSimulator.Editor.ref.dll': fs.existsSync(OUT + '/SpellSimulator.Editor.ref.dll') ? OUT + '/SpellSimulator.Editor.ref.dll' : fs.existsSync(DAG + '/SpellSimulator.Editor.ref.dll') ? DAG + '/SpellSimulator.Editor.ref.dll' : R + '/Library/ScriptAssemblies/SpellSimulator.Editor.dll',
});

// --- Scripts de RunCommand (cada uno es su propio ensamblado en Unity): contra el Editor y Runtime recien compilados.
const SCRIPTS = ['../../Tools/pendiente/manos2/ManosPalma.RunCommand.cs', '../../Tools/pendiente/manos5/ManosPinza.RunCommand.cs'];
const NL = String.fromCharCode(10);
const baseRefs = fs.readFileSync(OUT + '/SpellSimulator.Editor.rsp', 'utf8').split(NL)
  .filter(l => (l.startsWith('-r:') && !l.includes('SpellSimulator.Runtime.ref.dll')) || l.startsWith('-define:') || l.startsWith('-langversion') || l.startsWith('-nostdlib') || l.startsWith('-nowarn'));
baseRefs.push('-r:"' + (fs.existsSync(OUT + '/SpellSimulator.Editor.dll') ? OUT + '/SpellSimulator.Editor.dll' : R + '/Library/ScriptAssemblies/SpellSimulator.Editor.dll') + '"', '-r:"' + OUT + '/SpellSimulator.Runtime.dll"',
  '-r:"' + R + '/Library/ScriptAssemblies/Unity.AI.Assistant.Agent.Dynamic.Extension.Editor.dll"', '-target:library');
SCRIPTS.forEach((sc, i) => {
  const tmp = OUT + '/cmd' + i + '.cs';
  fs.writeFileSync(tmp, 'using Unity.AI.Assistant.Agent.Dynamic.Extension.Editor;' + NL + fs.readFileSync(T + '/' + sc, 'utf8'));
  const rsp = OUT + '/cmd' + i + '.rsp';
  fs.writeFileSync(rsp, [...baseRefs, '-out:"' + OUT + '/cmd' + i + '.dll"', '"' + tmp + '"'].join(NL));
  try { execFileSync(U + '/NetCoreRuntime/dotnet.exe', [U + '/DotNetSdkRoslyn/csc.dll', '/nologo', '@' + rsp], { cwd: R, stdio: 'pipe' }); console.log(sc + ': OK'); }
  catch (e) { console.log(sc + ': ERROR'); console.log(((e.stdout || '') + '').split(/\r?\n/).filter(x => / error /.test(x)).slice(0, 10).join(NL)); process.exitCode = 1; }
});
