# Tanda: quest-peso (KI-166, pedido de la PC1: «el APK de Quest pesa 1774 MB»)

**Lo primero: 1774 MB casi seguro no es el APK.**
- Ese número es el `tamano=` de `Logs/build-quest.txt`. `QuestBuild.cs:217` lo escribe desde `report.summary.totalSize` del BuildReport, que mide los datos sin comprimir, no el archivo.
- Ya pasó el 7/12 (KI-166): con `tamano=1721 MB`, la PC1 midió `Builds/Quest/SpellSimulator.apk` y pesaba **86,6 MB**.
- Desde entonces `Assets/` creció poco: hoy pesa 275 MB en disco en total, contando Samples, fuentes y todo lo demás.

**Antes de recortar nada, la PC1 tiene que mirar el archivo:**
```powershell
(Get-Item Builds/Quest/SpellSimulator.apk).Length / 1MB
```
y pasar `Logs/build-size.txt`. `BuildSizeReport` ya lo escribe en cada build de Quest, con los archivos más grandes, el peso por tipo y los 80 assets más pesados.

## Estimación de qué ocupa (estática, sin Build en la PC2)

| Qué | En disco | En el build (Android, sin comprimir) | Notas |
|---|---|---|---|
| Mallas de `Art/Generated` (1575 `.asset`) | 166 MB (YAML con hex) | **~75 MB** (72,6 de vértices + 2,4 de índices) | Lo más pesado. Solo entran las que usa la escena. Las más grandes: `Struct_Archive` y `Terrain` (3,2 MB cada una), `Terrace_Lanterns` (2,6) y `Terrace_RailTurned` (1,7). Tienen 6 canales (colores por vértice y detalle). |
| Texturas de `_Project` (123) | 18,8 MB | **~21 MB** | Android ya está en ASTC (`m_BuildTargetDefaultTextureCompressionFormat` = 3): «Automatic» da ASTC 6x6. Ninguna tiene override de Android. Si fueran RGBA32 serían 220 MB, y no lo son. |
| Texturas de Samples XR y TMP (13) | 6 MB | 0 a ~5 MB | Solo entran si algo las usa; lo dice `build-size.txt`. No las toco (CLAUDE.md). |
| Audio (314) | 18,7 MB | **~5–8 MB** | Ya está todo en Vorbis, a 0,7 (307 clips) y 0,5 (6). `music_pad.wav` (5,4 MB) ya va en Streaming. |
| FBX (`Art/Models`) | 16 MB | ~10 MB | |
| Escena `Pradera.unity` | 10,7 MB (texto) | ~4 MB | |
| `StreamingAssets` | 0 | 0 | El ONNX va en Resources (0,9 MB, KI-166). |
| Motor, IL2CPP (solo ARM64) y shaders URP | — | ~60–100 MB | `stripEngineCode` 1 y `AndroidTargetArchitectures` 2 (solo ARM64). |

**Total sin comprimir: unos 200–260 MB. APK (zip): unos 90–130 MB.** Es coherente con los 86,6 MB del 6/12. Queda lejos del límite de 1 GB de Meta y por debajo de los 600 MB de la meta ideal.

## Qué cambia
1. **`QuestBuild` escribe `apk=`** con el peso real del archivo en `build-quest.txt`, junto a `tamano=`, y deja un comentario de por qué. Así no vuelve a confundirse.
2. **`QuestWeightTrim`** (nuevo, `Editor/Quest/`), con dos menús:
   - `SpellSimulator/Quest/Recortar peso (solo estimar)`: no cambia nada y escribe `Logs/quest-peso.txt`.
   - `SpellSimulator/Quest/Recortar peso`: aplica los overrides de Android con TextureImporter y AudioImporter, sin tocar `.meta` a mano.
   - Solo toca `Assets/_Project`.
   - Es idempotente: si ya está como pide la regla, no reimporta.
   - **Texturas:**
     - ASTC 6x6 con máximo por uso, sin agrandar nunca;
     - suelo y follaje: 1024 (los splat de 2048 son lo que más baja);
     - VFX y avatares: 512;
     - UI, íconos y grimorio: 2048;
     - normales: ASTC 5x5 a 1024;
     - el resto: 1024.
     - **Solo Android:** en PC y WebGL no cambia nada.
   - **Audio:**
     - Vorbis en todos;
     - más de 8 s (música y loops): Streaming a 0,5;
     - el resto: Decompress On Load a 0,6 como máximo;
     - Optimize Sample Rate.
   - **Mallas:** solo las informa, sin cambiarlas. Comprimirlas cuantiza los colores por vértice del estilo, y no hace falta para el peso.
   - **Ahorro estimado:** texturas de ~21 a ~16 MB y audio unos pocos MB. Es poco porque el build ya es chico. Sirve para que no crezca y para la memoria del visor.
   - No toca `Scripts/UI/MainMenu*.cs` ni `Rendering/GraphicsQualityApplier.cs`.

**Compilado fuera de Unity:** `node Logs/tanda/quest-peso_compilar.mjs <scratch>` aplica el parche en una copia y compila `SpellSimulator.Editor.Quest`. Da OK. Ese ensamblado no lo usa nadie más.

## Pasos (PC2, sin Unity)
1. `node Logs/tanda/quest-peso_apply.js`: copia `QuestWeightTrim.cs` a `Assets/_Project/Editor/Quest/` y agrega la línea `apk=` en `QuestBuild.cs`. Es un reemplazo exacto: si el código cambió, falla sin tocar nada.
2. `node Logs/tanda/quest-peso_stage.js`: escribe en CHANGELOG y KI-166 y stagea solo eso.
3. Commit:
```
node Logs/tanda/quest-peso_stage.js --stage-only
git add -- Assets/_Project/Editor/Quest/QuestBuild.cs Assets/_Project/Editor/Quest/QuestWeightTrim.cs
git commit -m "Quest: el log del build anota el peso real del APK y hay un recorte de importación para Android (KI-166)" -m "El «tamano» de build-quest.txt es BuildReport.totalSize (sin comprimir), no el archivo: con 1721 MB el APK medía 86,6 MB. QuestBuild agrega «apk=». QuestWeightTrim (SpellSimulator/Quest/Recortar peso, y «solo estimar») pone overrides de Android idempotentes: ASTC con máximo por uso y música larga en Streaming; deja Logs/quest-peso.txt con antes y después." -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```
La `.meta` de `QuestWeightTrim.cs` la crea Unity al compilar; va en el commit que la PC1 haga después de abrir el proyecto, o en este si se abre antes.

## Pasos para la PC1
1. Medir el APK que ya tiene: `(Get-Item Builds/Quest/SpellSimulator.apk).Length / 1MB`. Pasar ese número y `Logs/build-size.txt`.
2. **Si el APK pesa menos de 600 MB, que es lo esperado:** no hace falta recortar. El recorte es opcional; se puede correr igual para la memoria del visor:
   - `SpellSimulator/Quest/Recortar peso (solo estimar)` → mirar `Logs/quest-peso.txt`;
   - `SpellSimulator/Quest/Recortar peso` → reimporta unas 120 texturas y 300 audios de Android, que tarda;
   - después, Build de Quest.
3. Comparar `apk=` antes y después, y mirar en el visor el suelo y el follaje: la textura de suelo pasa de 2048 a 1024.
4. Commitear las `.meta` que cambien con el recorte: son importaciones de Android, hechas por el Editor. `git add -- "Assets/_Project/**/*.meta"`, revisando que solo cambien bloques `buildTarget: Android`.
5. **Si de verdad pesa más de 1 GB:** mandar `Logs/build-size.txt`. Algo distinto de lo que se ve en el repo estaría entrando: carpeta, archivo o un `.obb`. Con ese desglose se ataca.
