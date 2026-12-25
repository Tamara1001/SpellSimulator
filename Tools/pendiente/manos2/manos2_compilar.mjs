// Copia de compilar_hud2.mjs para manos2: arbol actual + hud-ui2 (manos2 va despues: usa VrWorldHud.WristOpen) + manos2.
// Uso: node Tools/pendiente/manos2/manos2_compilar.mjs <dirScratch>
// Compila fuera de Unity (Roslyn del Editor + rsp de Bee) los ensamblados Runtime, Editor y Tests con lo de la tanda
// instalado en COPIAS (scratch). No toca Assets/ ni Library/. Uso (desde la raiz del proyecto):
//   node Logs/tanda/compilar_prueba.mjs <dirScratch>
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

// --- Lo que todavia no esta en HEAD (ambiente 1-3 y telas ya entraron en 5863179e): ambiente 4 y KI-207.
// --- Runtime
const H = T + '/hud-ui2';
const runtimeReplace = {
  'Assets/_Project/Scripts/Player/ActionFeedbackMath.cs': H + '/src/ActionFeedbackMath.cs',
  'Assets/_Project/Scripts/Player/ActionFeedback.cs': H + '/src/ActionFeedback.cs',
  'Assets/_Project/Scripts/Player/PlayerInteractor.Hints.cs': stage('PlayerInteractor.Hints.cs', applyPairs(H + '/parche_hints.txt', P + '/Scripts/Player/PlayerInteractor.Hints.cs')),
  'Assets/_Project/Scripts/UI/HudController.cs': stage('HudController.cs', applyPairs(H + '/parche_hud.txt', P + '/Scripts/UI/HudController.cs')),
  'Assets/_Project/Scripts/UI/MainMenu.Settings.cs': stage('MainMenu.Settings.cs', applyPairs(H + '/parche_menu.txt', P + '/Scripts/UI/MainMenu.Settings.cs')),
};
const M = R + "/Tools/pendiente/manos2";
for (const f of ["VrArmsRig","VrArmMath","VrHandButtons","VrWristHotbar","HandGestureMath","VrHandInput","VrHandTeleport","PlayerInputReader.Hands","VrControlsPanel"])
  runtimeReplace["Assets/_Project/Scripts/Player/" + f + ".cs"] = M + "/" + f + ".cs";
runtimeReplace["Assets/_Project/Scripts/Player/VrInventoryBelt.cs"] = stage("VrInventoryBelt.cs", applyPairs(M + "/parche_belt.txt", P + "/Scripts/Player/VrInventoryBelt.cs"));
const runtimeAdd = ['ControlHintMath', 'ControlHintProgress', 'ControlHintTracker', 'VrWorldHudMath', 'VrWorldLabel', 'VrWorldHud'].map(x => H + '/src/' + x + '.cs');
// --- Editor
const editorReplace = {};
const editorAdd = [];
// --- Tests
const testsReplace = {};
const testsAdd = [H + '/src/ControlHintMathTests.cs', H + '/src/VrWorldHudMathTests.cs', M + '/VrControllerPalmTests.cs', M + '/HandMobilityTests.cs'];

// Carpeta de cada asmdef: los .cs se listan del disco (si otra sesion agrego o borro archivos, el rsp de Bee no lo sabe).
const FOLDERS = {
  'SpellSimulator.Runtime': { dir: 'Assets/_Project/Scripts', skip: [] },
  'SpellSimulator.Editor': { dir: 'Assets/_Project/Editor', skip: ['Assets/_Project/Editor/Quest/'] },
  'SpellSimulator.Tests.EditMode': { dir: 'Assets/_Project/Tests/EditMode', skip: [] },
};
function listCs(dir, skip) {
  const out = [];
  const walk = d => {
    for (const e of fs.readdirSync(R + '/' + d, { withFileTypes: true })) {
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
  for (const c of listCs(f.dir, f.skip)) out.push('"' + (replace[c] || c) + '"');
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
const SCRIPTS = ['../../Tools/pendiente/manos2/ManosPalma.RunCommand.cs'];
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
