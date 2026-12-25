// Pinta la textura de los tableros del mapa del valle (Assets/_Project/Art/Textures/Map/tex_mapa_valle.png) SIN abrir Unity, con el mismo
// código que usa el Build (Editor/Map/MapBoardPaint.cs). Las posiciones de las zonas salen de la escena guardada; el Build las vuelve a
// resolver y repinta la textura si algo cambió. Uso, desde la raíz del proyecto:
//   node Tools/Offline/compilar.mjs <salida> [commit]     (una vez, para tener los dll)
//   node Tools/Offline/mapa_textura.mjs <salida> [archivo.png]
import fs from 'node:fs';
import path from 'node:path';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const R = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..').replaceAll('\\', '/'), D = R + '/Assets/_Project/';
if (!process.argv[2]) { console.error('Falta la carpeta de salida de compilar.mjs'); process.exit(2); }
const S = path.resolve(process.argv[2]).replaceAll('\\', '/'), PNG = path.resolve(process.argv[3] || D + 'Art/Textures/Map/tex_mapa_valle.png');
const U = process.env.UNITY_DATA || `C:/Program Files/Unity/Hub/Editor/${/m_EditorVersion: (\S+)/.exec(fs.readFileSync(R + '/ProjectSettings/ProjectVersion.txt', 'utf8'))[1]}/Editor/Data`;
const json = f => JSON.parse(fs.readFileSync(f, 'utf8').replace(/^\uFEFF/, ''));

// Posiciones resueltas: el TowerMap de la escena las tiene por id.
const at = new Map(), scene = fs.readFileSync(D + 'Scenes/Pradera.unity', 'utf8').replace(/\r/g, '');
const board = scene.split(/^--- /m).find(d => /^  zones:\n  - id: /m.test(d) && /^  portals:\n/m.test(d));
if (!board) throw new Error('la escena no tiene un TowerMap con zonas');
let list = '';
for (const m of board.matchAll(/^  (zones|portals):$|^  - id: (.+)\n(?:    .*\n)*?    x: (.+)\n    z: (.+)$/gm)) if (m[1]) list = m[1]; else at.set(list + m[2], [m[3], m[4]]);
const glyphs = new Map();
for (const k of ['sigils', 'signs']) for (const f of fs.readdirSync(D + 'Data/Dictionary/' + k)) if (f.endsWith('.json')) { const g = json(`${D}Data/Dictionary/${k}/${f}`); glyphs.set(g.id, g); }
const recipes = new Map(json(D + 'Data/Portals/portals.json').portals.map(p => [p.id, p.identity])), catalog = json(D + 'Data/WorldZones.json');
const lines = [];
for (const kind of ['zones', 'portals']) for (const z of catalog[kind]) {
  const p = at.get(kind + z.id);
  if (!p) console.warn(`${z.id}: no está en la escena, va con la posición de respaldo`);
  lines.push([kind, z.name, ...(p || [z.x, z.z]), z.color].join('\t'));
  if (kind === 'portals') for (const id of [recipes.get(z.id).sigil, ...recipes.get(z.id).signs])
    // Y del lienzo hacia abajo → hacia arriba, como GlyphDictionary.
    lines.push('glyph\t' + glyphs.get(id).strokeTemplate.strokes.map(s => s.map(q => `${q.x},${1 - q.y}`).join(' ')).join('\t'));
}
const OUT = S + '/mapa_textura', NET = 'C:/Program Files/dotnet/shared/Microsoft.NETCore.App/';
fs.mkdirSync(OUT, { recursive: true });
fs.writeFileSync(OUT + '/entrada.tsv', lines.join('\n'));
const v = fs.readdirSync(NET).filter(x => x.startsWith('10.')).at(-1);
execFileSync(U + '/NetCoreRuntime/dotnet.exe', [U + '/DotNetSdkRoslyn/csc.dll', '-nologo', '-nostdlib', '-optimize', ...['System.Runtime', 'System.Console', 'System.Private.CoreLib', 'netstandard', 'mscorlib', 'System', 'System.Core', 'System.Collections', 'System.Text.RegularExpressions'].map(x => `-r:${NET}${v}/${x}.dll`),
  `-r:${S}/SpellSimulator.Editor.dll`, `-r:${S}/SpellSimulator.Runtime.dll`, `-r:${U}/Managed/UnityEngine/UnityEngine.CoreModule.dll`, `-out:${OUT}/MapaTextura.dll`, R + '/Tools/Offline/MapaTextura.cs'], { stdio: 'inherit' });
fs.writeFileSync(OUT + '/MapaTextura.runtimeconfig.json', JSON.stringify({ runtimeOptions: { tfm: 'net10.0', framework: { name: 'Microsoft.NETCore.App', version: v } } }));
fs.mkdirSync(path.dirname(PNG), { recursive: true });
execFileSync('dotnet', [OUT + '/MapaTextura.dll', OUT + '/entrada.tsv', D + 'Resources/Fonts/Lora SDF.asset', PNG, S, U + '/Managed/UnityEngine', R], { stdio: 'inherit' });
