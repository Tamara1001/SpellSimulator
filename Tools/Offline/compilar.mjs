// Compila el proyecto SIN abrir Unity (Roslyn del Editor + los .rsp que Unity deja en Library/Bee). Sirve para saber si el C# compila
// con Unity cerrado u ocupado. Hace falta haber abierto el proyecto en Unity al menos una vez en esta PC (crea Library).
// Uso, desde la raíz del proyecto:
//   node Tools/Offline/compilar.mjs <carpeta de salida>            la carpeta de trabajo tal como está
//   node Tools/Offline/compilar.mjs <carpeta de salida> <commit>   una copia limpia de ese commit
import fs from 'node:fs';
import path from 'node:path';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const R = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..').replaceAll('\\', '/');
if (!process.argv[2]) { console.error('Falta la carpeta de salida'); process.exit(2); }
const OUT = path.resolve(process.argv[2]).replaceAll('\\', '/'), REF = process.argv[3];
const version = /m_EditorVersion: (\S+)/.exec(fs.readFileSync(R + '/ProjectSettings/ProjectVersion.txt', 'utf8'))[1];
const U = process.env.UNITY_DATA || `C:/Program Files/Unity/Hub/Editor/${version}/Editor/Data`;
const BEE = R + '/Library/Bee/artifacts';
const dag = fs.readdirSync(BEE).filter(d => fs.existsSync(`${BEE}/${d}/SpellSimulator.Tests.EditMode.rsp`))
  .sort((a, b) => fs.statSync(`${BEE}/${b}`).mtimeMs - fs.statSync(`${BEE}/${a}`).mtimeMs)[0];
if (!dag) { console.error('No hay .rsp del Editor en Library/Bee: abrí el proyecto en Unity una vez.'); process.exit(2); }
const DAG = BEE + '/' + dag;
fs.mkdirSync(OUT, { recursive: true });
let TREE = R;
if (REF) {
  TREE = OUT + '/tree';
  fs.rmSync(TREE, { recursive: true, force: true });
  fs.mkdirSync(TREE, { recursive: true });
  execFileSync('git', ['archive', '-o', OUT + '/tree.tar', REF, 'Assets/_Project/Scripts', 'Assets/_Project/Editor', 'Assets/_Project/Tests'], { cwd: R });
  execFileSync('tar', ['-xf', '../tree.tar'], { cwd: TREE });
}
// El tráiler usa Unity Recorder: si los .rsp de esta PC no lo referencian, se saltea con un sustituto mínimo.
const recorder = fs.readFileSync(`${DAG}/SpellSimulator.Editor.rsp`, 'utf8').includes('Unity.Recorder');
const stub = OUT + '/_StubTrailer.cs';
fs.writeFileSync(stub, 'namespace SpellSimulator.EditorTools.Trailer { internal static class HarnessTrailer { public static System.Collections.IEnumerator Run(System.Action<bool, string> check) { yield break; } public static System.Collections.IEnumerator RunVr(System.Action<bool, string> check) { yield break; } } }');
const P = 'Assets/_Project/';
const FOLDERS = {
  'SpellSimulator.Runtime': { dir: P + 'Scripts', skip: [] },
  'SpellSimulator.Editor': { dir: P + 'Editor', skip: [P + 'Editor/Quest/', ...(recorder ? [] : [P + 'Editor/Trailer/'])], extra: recorder ? [] : [stub] },
  'SpellSimulator.Tests.EditMode': { dir: P + 'Tests/EditMode', skip: recorder ? [] : [P + 'Tests/EditMode/TrailerMathTests.cs'] },
};
function listCs(dir, skip) {
  const out = [];
  const walk = d => {
    for (const e of fs.readdirSync(TREE + '/' + d, { withFileTypes: true })) {
      const p = d + '/' + e.name;
      if (skip.some(x => (p + '/').startsWith(x))) continue;
      if (e.isDirectory()) walk(p); else if (e.name.endsWith('.cs')) out.push(p);
    }
  };
  walk(dir);
  return out;
}
function build(asm, swaps) {
  const lines = [];
  for (let l of fs.readFileSync(`${DAG}/${asm}.rsp`, 'utf8').split(/\r?\n/)) {
    if (!l.trim() || l.startsWith('/additionalfile:') || /^"Assets\/_Project\/[^"]+\.cs"$/.test(l)) continue;
    if (l.startsWith('-out:')) l = `-out:"${OUT}/${asm}.dll"`;
    else if (l.startsWith('-refout:')) l = `-refout:"${OUT}/${asm}.ref.dll"`;
    for (const s of swaps) if (l.includes(`${dag}/${s}.ref.dll`)) l = `-r:"${OUT}/${s}.ref.dll"`;
    lines.push(l);
  }
  const f = FOLDERS[asm];
  for (const c of listCs(f.dir, f.skip)) lines.push(`"${TREE}/${c}"`);
  for (const c of f.extra || []) lines.push(`"${c}"`);
  lines.push('-nowarn:CS0618,CS0414,CS0649,CS0169,CS0219,CS0162,CS0067');
  const rsp = `${OUT}/${asm}.rsp`;
  fs.writeFileSync(rsp, lines.join('\n'));
  for (const x of ['.dll', '.ref.dll']) fs.rmSync(`${OUT}/${asm}${x}`, { force: true });
  try {
    execFileSync(U + '/NetCoreRuntime/dotnet.exe', [U + '/DotNetSdkRoslyn/csc.dll', '/nologo', '@' + rsp], { cwd: R, stdio: 'pipe', maxBuffer: 1 << 26 });
    console.log(asm + ': OK');
    return true;
  } catch (e) {
    const errs = [...new Set(((e.stdout || '') + (e.stderr || '')).split(/\r?\n/).filter(x => / error /.test(x)))];
    console.log(`${asm}: ${errs.length} errores\n${errs.slice(0, 40).join('\n') || e.message}`);
    process.exitCode = 1;
    return false;
  }
}
if (build('SpellSimulator.Runtime', []) && build('SpellSimulator.Editor', ['SpellSimulator.Runtime']))
  build('SpellSimulator.Tests.EditMode', ['SpellSimulator.Runtime', 'SpellSimulator.Editor']);
