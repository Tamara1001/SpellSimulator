# Tanda: opt-sello — optimización fase A (A1, A2, A3)

**Aplicada en el working tree de la PC2** sobre `dcd78441` (origin/main). No commiteada. Copia del cambio de código en
`Logs/tanda/opt-sello.patch` (8 archivos); el CHANGELOG lo agrega `opt-sello_docs.cjs` al stagear.
Compilado fuera de Unity contra ese árbol: Runtime, Editor, Editor.Quest y Tests EditMode **OK**
(`node Logs/tanda/opt-sello_compilar.mjs <dirScratch>`). No necesita Build del mapa. No toca prefabs, escenas ni `ProjectSettings`.
No toca `MainMenu*`, `GraphicsQuality*` ni `PlayerInputReader`.

## Qué cambia

**A1: una sola lectura del sello por hechizo** (`Scripts/Casting/SpellCaster.cs`)
- `TryStartCharge` guarda su lectura en la carga (`CachedRead`: la `SealReading` con boost y pivote, o la `NestedReading`)
  junto con una firma del lienzo (`SealReadStamp`: revisión de la sesión, trazos, puntos y espacio isotrópico).
- Cuando vence la carga, `Update` llama a `CastWith(canvas, read)`. Si la firma coincide, lanza con esa lectura sin volver a leer.
  Si el lienzo cambió, lee de nuevo como antes. En la práctica cualquier edición ya cancelaba la carga (`Reevaluate` →
  `CancelCharge`); la firma cubre lo que cambia sin pasar por ahí: trazos que llegan por red, `MarkChanged` o el lienzo que cambia de tamaño.
- Lo barato se recalcula al lanzar con el lienzo de ese momento: tamaño en metros, centro, tinta, amplificación del sello compuesto y
  `activatedAt`. Esa es la hora del lanzamiento, como antes; si no, sería la del inicio de la carga.
- Extra: si la carga lee un sello que no sale (inválido o inactivo), el lanzamiento inmediato del mismo cuadro usa esa lectura.
  Antes leía otra vez, y esos son los sellos más caros (prueban todas las hipótesis).
- `Cast(canvas)` público, `Compile`, `CompileAll`, `ReadSeal` y `Trigger` no cambian: siguen leyendo cada vez.

**A2: salidas de debug solo en el Editor o en una Development Build**
- `DevOutputs.Enabled` (`Scripts/Debug/DiagnosticBus.cs`) = `Application.isEditor || Debug.isDebugBuild`.
- `recordSeals` (SpellCaster) y `publishDebugImage` (SentisGlyphClassifier) se respetan solo si eso es true. El prefab no se tocó,
  y el campo conserva su nombre porque `LabSealBench` lo apaga por reflexión.
- `WebGLBuild` y `BotBuild` (con `BuildLogTraces.WithoutLogTraces`) y `QuestBuild` (copia en línea; su assembly no ve el de Editor)
  ponen Log y Warning en `StackTraceLogType.None` solo mientras corre `BuildPipeline.BuildPlayer`. Error y Exception quedan
  como estaban. Al terminar restauran el valor anterior, así `ProjectSettings.asset` no queda modificado (no es ruido para commitear).

**A3: `Classify` sin MB por llamada** (`Scripts/Recognition/GlyphClassifier.cs`)
- El buffer `float[]`, una copia `NativeArray<float>` persistente y un `Tensor<float>` persistente se crean con capacidad para 8
  candidatos × 8 rotaciones y solo crecen, de a 4 candidatos.
- Cada llamada rasteriza, copia lo que usa, hace `Reshape` a la forma del batch y `Upload` del tramo usado.
- El tensor se fija al backend (`ComputeTensorData.Pin` en GPUCompute) con la forma máxima. Si lo fijara `Schedule` con un batch
  chico, el dato en la GPU mediría ese batch y un `Reshape` más grande después fallaría.
- La calibración de pose (una vez, con todas las plantillas) sigue con su entrada propia, para no dejar reservado ese batch grande.
- Las salidas siguen con `DownloadToArray`: son unos KB (logits y ángulos). Sigue sincrónico; la versión asincrónica es la fase C.

## Chequeos (PC1)

1. Compilación limpia en Unity.
2. **EditMode completo en verde**, sobre todo los de reconocimiento (`SealFixtureTests`, `UserCaseTests`, `StampTests`,
   `PoseTests`, `ModelTemplateTests`, `HarnessTutorials` ≥ 8/10). Nuevos en `RecognitionTests.cs`:
   - `ClassifierReuseTests`: la entrada reutilizada da las mismas probabilidades (±1e-5) que un tensor nuevo, con batches de 3,
     1, 5, 12, 2, 12 y 1. También comprueba que la reserva crece de a pasos y no se achica.
   - `SealReadStampTests`: cualquier edición o un cambio de tamaño cambian la firma.
   - `DevOutputsTests`.
3. Smoke: sin FAIL nuevos.
4. **Riesgo a mirar:** `ComputeTensorData.Pin` + `Reshape` en GPUCompute solo se prueba en PC con GPU. Los tests usan CPU.
   Si en Play en PC aparece `Tensor.Reshape ... fits in the number of elements allocated`, es esto.

## Cómo medir (PC1, Profiler en el cuadro del cast)

Antes y después, misma toma: Nexo, sello de fuego simple (por ejemplo `blaze`), 5 lanzamientos, y uno compuesto si se puede.
- **A1, dos picos → uno.** Development Build o arranque con `-recon-medir`: `SealReader` escribe `[Reconocimiento] lectura N ms`.
  Antes salían **dos líneas por hechizo** (al cerrar el anillo y al lanzar); ahora **una**.
  - En el Profiler (CPU Usage, Timeline) sigue el pico bajo `PhysicalTool.Update` → `SpellCaster.OnStrokeFinished` → `SealReader.Read`.
  - El segundo pico (`SpellCaster.Update` → `Cast` → `SealReader.Read`) desaparece: en ese cuadro queda solo armar el VFX.
- **A2.**
  - En una build **no** Development: el `Player.log` ya no tiene `[Cast] Sello guardado:` y `persistentDataPath/Sellos` no crece.
  - Los `Debug.Log` no traen stack trace.
  - En el Profiler no aparecen `File.WriteAllText` ni `Texture2D.Apply` bajo `SpellCaster.Cast`.
  - En una Development Build y en el Editor se sigue grabando como antes.
- **A3.** Profiler con la columna *GC Alloc* en el cuadro de la lectura: `GlyphClassifier.Run` bajaba entre 1 y 2 MB por
  `Classify` y varios MB por lectura. Ahora deberían quedar unos KB (salidas y predicciones). La primera vez que una lectura pasa los
  8 candidatos hay un único crecimiento.
- Para separar la segunda opinión: `-recon-segunda off`.

## Commit

```
node Logs/tanda/opt-sello_stage.mjs
git diff --cached --stat        # 9 archivos (8 de código + CHANGELOG)
git commit -F Logs/tanda/opt-sello_commit.txt
```
El stage avisa si algún archivo en disco no es HEAD + `opt-sello.patch`, porque otra sesión lo tocó. Aborta si el índice ya tiene cosas.

## Lo que no hice (queda para otras fases)

- Pasar el `Clean` del lienzo de `Reevaluate` a la lectura (audit A1.2): ahorra poco y toca más código.
- Juntar todas las hipótesis de una lectura en un solo `Classify`, readback asincrónico y rasterizado con Burst (A2 de la
  auditoría y fase C).
- Imagen de debug una vez por lectura y no por `Classify`: en las builds finales ya no se arma.
