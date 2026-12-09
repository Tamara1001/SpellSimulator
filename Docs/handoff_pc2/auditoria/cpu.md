# Auditoría de CPU y GC — SpellSimulator

> 2026-12-08, PC2. Solo lectura: el código no se tocó, no se abrió Unity y no se midió nada en vivo.
> Alcance: `Assets/_Project/Scripts/` (573 archivos .cs, unos 83.600 líneas) y los valores de `SystemManagers.prefab` y `ProjectSettings.asset`.
> Método: un script recorrió el cuerpo de cada `Update`, `LateUpdate`, `FixedUpdate`, `*Stay` y corrutina, y se leyó a mano el pipeline del cast y los sistemas que corren siempre.
> Los números en ms salen de `Docs/QUEST_RECONOCIMIENTO.md` (banco de PC del 2026-12-07); las demás cifras son **estimaciones** que hay que confirmar con el Profiler.

## Resumen en tres líneas

1. **Los tironcitos vienen del cast, no del GC por cuadro.** Leer un sello cuesta **74 ms** sin segunda opinión y **148 ms** con ella; en PC está encendida por defecto, y el peor caso llega a **418 ms**. Todo corre en el hilo principal y, con el retardo de carga encendido, **se lee dos veces por hechizo**: al cerrar el anillo y al lanzar.
2. En el cuadro del lanzamiento se suma armar el VFX desde cero: un GameObject, entre 3 y 10 `ParticleSystem` configurados por código, una `Light` y los cuerpos de tierra o agua. También se guarda un JSON en disco, se crea una `Texture2D` de debug por cada inferencia y salen 2 o 3 `Debug.Log` con stack trace.
3. **El costo constante está bien cuidado:** casi no hay allocations por cuadro. Lo que más pesa en el fondo es `MagicWorld`: a 15 Hz recorre los 438 `ElementReactive` de Pradera y les hace `SetPropertyBlock` aunque no cambien, todo en un solo cuadro de cada 4 o 5. El otro caso es `DrawingCanvas.Redraw()`, que mientras se borra hace miles de `Graphics.DrawTexture` por cuadro.

---

## A. Picos puntuales (los tironcitos)

### A1. La lectura del sello corre dos veces y en el hilo principal — CRÍTICO

**Dónde:**
- `Casting/SpellCaster.cs:259-310` `Reevaluate`: al terminar el trazo hace `Clean` y `RingDetector`. Si el anillo cerró, llama a `TryStartCharge`.
- `Casting/SpellCaster.cs:148-180` `TryStartCharge`: hace `TryAnalyzeNested` y después **`SealReader.Read`** (línea 166), que es la lectura completa con la red. Solo la usa para saber el elemento, el sigilo y el radio del brillo de carga.
- `Casting/SpellCaster.cs:103-122` `Update`: cuando vence la carga (entre 0,5 y 2 s, `SealCharge.cs:8-9`) llama a `Cast`. Ese método, en `Casting/SpellCaster.cs:384-386`, vuelve a hacer `TryAnalyzeNested` y **`Analyze`, que repite `SealReader.Read`** (línea 545).
- `Casting/SealReader.cs:129-202` `ReadCore`: una lectura puede llamar a `classifier.Classify` entre **1 y 5 veces** (afinidad con fusión, pelado, radial y partición arbitrada). **Los sellos que fallan son los más caros** porque prueban todas las hipótesis.
- `Casting/SealReader.cs:81-85`: en PC, `SecondOpinion = Reference` y `Partition = Arbitrate`. Es el modo de 148 ms; en VR los dos están apagados.

**Costo:** 74-148 ms típicos y hasta 418 ms, **dos veces por hechizo**. El primer tirón llega al cerrar el anillo y el segundo al lanzar, sumado al VFX (A3). En un sello compuesto, `NestedSealReader.TryRead` (`Casting/NestedSealReader.cs:187-202`) hace un `SealReader.Read` por cada círculo interior.

**Arreglo concreto:**
1. **Sin cambiar el comportamiento:** guardar la lectura de `TryStartCharge` en el `ActiveCharge`, con `SealReading` o `NestedReading`, `boost` y `pivot`, y reutilizarla en `Update` en lugar de llamar a `Cast` desde cero. Hace falta un `CastFromReading(canvas, reading)` que haga lo mismo que `Cast` desde `LastSpell` en adelante. Cualquier edición del lienzo ya cancela la carga (`Reevaluate`, que llama a `CancelCharge` en la línea 264), así que la lectura no puede quedar vieja. Solo cambiaría el `time` que se pasa a `SpellCompiler.Compile`, que pasa a ser el del inicio de la carga; hay que revisar si `Compile` usa `time` para algo visible. **Esto saca un tirón entero.**
2. Dejar de recalcular `Clean(canvas)` 2 o 3 veces en el mismo cuadro: `Reevaluate`, `TryAnalyzeNested` y `Analyze` limpian la misma sesión. Calcularla una vez y pasarla.
3. **Rediseño, con el comportamiento casi igual:** mover la lectura fuera del cuadro. El retardo de carga de 0,5 a 2 s ya esconde la latencia.
   - Parseo, rasterizado, `TemplateRecognizer` y `ShapeMatcher` son C# puro (solo usan `Vector2` y `Mathf`), así que pueden ir a un `Task` o a jobs de Burst.
   - La inferencia se programa con `worker.Schedule` y se lee con `ReadbackAndCloneAsync` (sin bloquear) en lugar de `DownloadToArray`.
   - El brillo de carga puede arrancar con un elemento provisional, o esperar 1 o 2 cuadros.
4. Bajar el costo de cada lectura (ver A2).

**Cómo confirmarlo en la PC1:**
- Arrancar con `-recon-medir` o usar una Development Build: ya escribe `[Reconocimiento] lectura N ms` en cada lectura (`SealReader.cs:120-126`). **Cerrar un anillo debería dar dos líneas por hechizo**, la del cierre y la del lanzamiento.
- En el Profiler (CPU Usage, Timeline), dibujar un sello y buscar dos picos separados por el tiempo de carga.
  - El primero cuelga de `PhysicalTool.Update`, que llama a `SpellCaster.OnStrokeFinished` y este a `SealReader.Read`.
  - El segundo cuelga de `SpellCaster.Update`, que llama a `Cast`.
  - Con Deep Profile se ve el reparto entre `GlyphClassifier.Run`, `TemplateRecognizer` y `SealParser`.
- Repetir con `-recon-segunda off` para separar el costo de la segunda opinión.

### A2. Cada `Classify` asigna MB y espera a la GPU — ALTO

**Dónde:** `Recognition/GlyphClassifier.cs:86-123`, `Recognition/SentisGlyphClassifier.cs:44-69` y `Recognition/TensorRasterizer.cs:36-95`.

- **TTA ×8:** el batch es de *candidatos × 8* imágenes de 96×96. Con 6 candidatos son 48 imágenes y 442.000 floats, unos 1,8 MB.
- **`inputBuffer` se vuelve a crear cada vez que cambia el tamaño del batch** (línea 95). Dentro de una misma lectura el batch cambia entre hipótesis: con fusión es *N+1*, sin fusión es *N* y en la partición es *M*. En la práctica son varios arrays de 1 a 2 MB por lectura.
- `new Tensor<float>(shape, inputBuffer)` (línea 104) **copia el array entero**, como dice el comentario de la línea 94.
- `DownloadToArray()` (líneas 107-108) **bloquea hasta que la GPU termina** y crea arrays nuevos. En PC el backend del prefab es `256` (GPUCompute), así que el hilo principal espera la ida y vuelta a la GPU. En Quest va por CPU.
- `poseOutputs[c] = new float[...]` (línea 114) y `new GlyphPrediction[]` (línea 90) son allocations menores.
- `TensorRasterizer.Rasterize` corre 48 veces por `Classify` en el hilo principal. Cada vez recorre la caja de cada segmento sobre un lienzo de 192×192 y después promedia de a 2×2. Son unos millones de operaciones en C# sin Burst, varios ms en Quest según estimación.
- **Warmup incompleto:** `SentisGlyphClassifier.cs:46` calienta con una sola sesión vacía, es decir con un batch de 8. Los batches de otros tamaños pueden pagar la primera vez la reasignación de buffers y la planificación de Sentis. `CalibratePose` en `Start` usa un batch grande, así que eso ayuda en parte.

**Arreglo concreto, todo sin cambiar el comportamiento:**
- Crear `inputBuffer` una vez con el máximo (por ejemplo 16 candidatos × 8) y armar el tensor con un `TensorShape` del batch real. Hay dos caminos: reutilizar un `Tensor<float>` del tamaño máximo con `Reshape` o `Upload` de un `NativeArray` slice, o usar `ComputeTensorData` y `CPUTensorData` según el backend. Así no se crean arrays ni se copian de más.
- **Juntar todas las hipótesis de una lectura en un solo `Classify`.** Las sesiones de afinidad, fusión, radial y pelado se conocen antes de inferir: es un batch más grande pero **una sola ida a la red y un solo readback**. Requiere reordenar `SealReader`, que es lógica pura con tests.
- Para leer, usar `ReadbackAndCloneAsync` y, si la llamada tiene que seguir siendo sincrónica, al menos un buffer reutilizado con `DownloadToArray` sobre un array propio.
- Rasterizar con un `IJobParallelFor` de Burst, un job por candidato y rotación. Cada rotación es independiente.
- Calentar con 1, 2, 4 y 8 candidatos.

**Cómo confirmarlo:** en el Profiler, con la columna *GC Alloc* en el cuadro del cast, `GlyphClassifier.Run` debería mostrar MB. En la vista Timeline, en PC, buscar `Gfx.WaitForGfxCommandsFromMainThread` o la espera de `DownloadToArray` dentro de `Classify`.

### A3. El cuadro del lanzamiento: VFX armado desde cero, sin pool — ALTO

**Dónde:**
- `Output/SpellOutputController.cs:66-76`: `new GameObject`, `AddComponent<SpellManifestation>`, `AddComponent<MagicField>` y `SpellBodies.Spawn`.
- `Output/SpellManifestation.cs:42-257` `Init`: crea una pista por primitiva con `Track(...)`, unas 41 llamadas posibles, y `ApplySignTracks`, `ApplyRegion`, `ApplyLevitation`, `ApplyWaterproof` y `ApplyStability`.
- `Output/ElementVfx.cs:105-175`: cada pista es `new GameObject`, `AddComponent<ParticleSystem>` y unos 15 módulos configurados por código (main, emission, color, size, noise, renderer, flipbook, trails y vertex streams). `AddLayer` (línea 233) usa `Instantiate` para clonar la pista.
- `Output/SpellManifestation.cs:221-232`: una `Light` puntual nueva por hechizo.
- `Output/CastFlourish.cs:33-40, 161`: entre 3 y 4 `ParticleSystem` más (círculo, onda y destello).
  - **La primera vez** hace `Resources.Load` de 3 materiales en el mismo cuadro del cast.
  - Esa primera vez también **compila las variantes de shader** de las partículas, porque no hay warmup activo (ver A6).
- `Output/SpellManifestation.cs:291`: `Destroy(gameObject)` al terminar. `SpellOutputController.Track` (línea 80) destruye el más viejo si pasa `maxActive`.
- Cuerpos:
  - `Output/Bodies/RockSpell.cs:51-69, 115-128` y `EarthShapes.cs:191-203` crean `new GameObject`, `Rigidbody` y **`MeshCollider`**. El cocinado de la malla corre en el cuadro del cast.
  - `CrystalSpell.cs:63-66, 78, 105` crea **2 `new Material` por cast**; `CrystalTimedVisual` los recibe, así que hay que verificar que los destruya.
  - `CrystalSpell.cs:72` usa `CreatePrimitive`.
  - `WaterOrb` y `WaterJetTube` comparten malla y material (bien).
- `World/FloatVisual.cs:86-118`: en cada objeto que se levita por primera vez hace `AddComponent` y crea un `LineRenderer` y `MoteCount` esferas con `CreatePrimitive` (con `Destroy` del collider).

**Costo estimado:** de 2 a 8 ms en PC y bastante más en Quest. Es apilable con A1, porque cae en el mismo cuadro que la segunda lectura.

**Arreglo concreto:**
- **Pool de `SpellManifestation`** en `SpellOutputController`: una pila de raíces con N pistas ya creadas. Al hacer `Init`, solo se reconfiguran los módulos necesarios. `ElementVfx.Apply` ya separa "crear" de "aplicar look", así que la base existe. Al terminar se desactiva en vez de destruirse. Una alternativa más barata es un **prefab por elemento** con las pistas ya armadas en el editor, instanciado con `Instantiate` y después en pool.
  - El comportamiento visual no cambia si se reinician bien las partículas (`Clear`, `emission.rateOverTime`, bursts y semillas).
  - Riesgo: estado residual de módulos que una pista activa y otra no. Hay que resetear explícitamente los módulos opcionales: `velocityOverLifetime`, `trails`, `noise` y `rotationOverLifetime`.
- **Pool de rocas y piedras:** un `MeshCollider` con la malla ya cocinada se reutiliza sin volver a cocinar si la malla es la misma. `RockSpell` ya tiene `meshes[Variants]`.
- `CastFlourish`: cargar los materiales al arrancar (`SpellOutputController.Awake`), no en el primer cast.
- `CrystalSpell`: dos materiales estáticos compartidos, con el color en un `MaterialPropertyBlock`.

**Cómo confirmarlo:** en el Timeline, en el cuadro del segundo pico, mirar bajo `SpellCaster.Update` → `SpellOutputController.SpawnSpellEffect` cuánto pesan `SpellManifestation.Init`, `ElementVfx.Create` y `SpellBodies.Spawn`. En el **primer** cast de cada elemento, buscar `Shader.CreateGPUProgram` o `ShaderVariant compile` en el hilo de render.

### A4. Basura que corre en cada cast y también en las builds — MEDIO (arreglo trivial)

- **`recordSeals: 1` en `Prefabs/System/SystemManagers.prefab:70`** (default de `SpellCaster.cs:39`). En cada cast, `Record` (`SpellCaster.cs:566-576`):
  - copia la sesión;
  - corre un `Regex.Replace`;
  - serializa a JSON con Newtonsoft;
  - hace **`File.WriteAllText` sincrónico** en `persistentDataPath/Sellos` (`SealRecord.cs:78-85`).

  En Quest escribir en flash puede tardar varios ms y la carpeta crece sin límite.
- **`publishDebugImage: 1` en `SystemManagers.prefab:52`.** **En cada `Classify`**, que son entre 1 y 5 por lectura y dos lecturas por hechizo, se arma una `Texture2D` de 96×96, un `Color32[9216]` y un `Apply()` que sube la textura a la GPU (`SentisGlyphClassifier.cs:67-68` y `TensorRasterizer.cs:133-148`). Si no hay UI de diagnóstico, se crea y se destruye enseguida (`DiagnosticUIController.cs:150-165`).
- `PublishDiagnostics` (`SpellCaster.cs:578-620`) arma con `StringBuilder` y `$""` un texto de unas 20 líneas y hace **`Debug.Log(text)`**. `SpellOutputController.cs:74-75` loguea otra vez y, en una Development Build, `SealReader` agrega otra línea por lectura.
- **Los logs en build tienen stack trace:** `ProjectSettings.asset:58` `m_StackTraceTypes: 0100…` pone *ScriptOnly* en los cinco tipos, también en Log y Warning. Cada `Debug.Log` en una build captura y formatea el stack, entre 0,2 y 1 ms con allocations, y escribe al `Player.log` porque `usePlayerLog` es 1. Hay unos 147 `Debug.Log` o `LogWarning` en runtime; casi todos son de eventos, pero varios caen en el cast.
- `Learning/Discovery.cs:162-166`: `File.WriteAllText` sincrónico con Newtonsoft al descubrir un glifo, un libro o un hechizo, en el mismo cuadro del cast que dispara el descubrimiento.

**Arreglo concreto, sin cambios visibles:**
- `recordSeals` y `publishDebugImage` en `false` en las builds que no sean de desarrollo, con `#if DEVELOPMENT_BUILD || UNITY_EDITOR` o en `Awake`.
- Rasterizar la imagen de debug **una vez por lectura**, no por `Classify`, y reutilizar una sola `Texture2D`.
- En Player Settings → Stack Trace, poner Log y Warning en **None** para la build final (Error y Exception pueden quedar). Envolver los logs del cast en un método `[Conditional("DEVELOPMENT_BUILD")]`.
- Guardar `Discovery` y `SealRecord` en un hilo (`Task.Run` con la cadena ya serializada), o diferido al cuadro siguiente.

**Cómo confirmarlo:**
- Las líneas `[Cast] Sello guardado:` en el `Player.log` de la build prueban que se graba.
- En el Profiler, buscar `File.WriteAllText`, `Texture2D.Apply` y `Debug.Log`, con su `StackTraceUtility`, bajo `SpellCaster.Cast`.

### A5. Duelo en red: el anfitrión repite la lectura completa de cada hechizo de los clientes — ALTO en multijugador

`Net/World/NetCast.cs:177-192`: en duelo, por cada propuesta de un cliente, el host corre `caster.CompileAll(canvas, …)`. Es la lectura completa de A1, entre 74 y 418 ms, **en el cuadro del host**. Con dos o más clientes lanzando, el host tironea por cada hechizo ajeno, y como es quien simula la física, el tirón se nota en todos. Además, `NetCanvasSync.Tick` (`NetCanvasSync.cs:181-186`) llama a `OnSealEdited` cuando se calma un lienzo remoto, lo que suma `Clean` y `RingDetector`. Eso es aceptable.

**Arreglo:** el mismo que en A1, sacar la lectura del hilo principal, y aplicarlo con más razón acá. Mientras tanto, también sirve:
- encolar las validaciones y procesar una por cuadro;
- validar solo el sigilo (barato) y aceptar los signos del cliente;
- usar el `ChargedRecently` que ya existe para no leer dos veces el mismo sello.

**Confirmar:** con dos instancias (host y cliente, o un `NetBot`), hacer que el cliente lance y mirar en el Profiler del host el pico bajo `NetCast` → `SpellCaster.CompileAll`.

### A6. `ShaderWarmup` existe pero nadie lo llama — MEDIO (primer cast de cada cosa)

`Rendering/ShaderWarmup.cs:35` `WarmCommon()` no tiene ningún llamador en el proyecto. Las variantes de las partículas (`SpellParticle` con `_FrameBlend` o `_AgeStreams`, `SmokePuff`), del brillo del sello, del agua (`SpellSimulator/Waterfall`), del cristal (`Sprites/Default`) y de TMP compilan **la primera vez que aparecen**. Eso pasa en el primer hechizo de cada elemento, el primer fuego y la primera pantalla de TMP.

**Arreglo:** un `ShaderVariantCollection` como asset, grabado con *Graphics Settings → Save to asset* después de jugar una ronda en el editor, y `WarmUp()` en la carga o en el menú principal. No cambia el comportamiento. Para Vulkan en Quest, mirar además *PSO tracing*: Unity 6 tiene `GraphicsStateCollection`.

**Confirmar:** en una build nueva, el primer fuego contra el segundo fuego. En el Profiler, los marcadores `Shader.CreateGPUProgram` aparecen solo en el primero.

### A7. `ItemIcons`: fotografía de inventario sincrónica — MEDIO-BAJO

`UI/ItemIcons.cs:28-41, 62-115`: la **primera vez que un objeto entra al inventario**, `Get` ejecuta en ese cuadro:
- `Instantiate` del objeto completo;
- `Strip`, que hace `DestroyImmediate` de sus componentes;
- **`Camera.Render()` de URP** sobre una `RenderTexture` nueva con MSAA ×4.

La caché usa como clave la **instancia**, así que un objeto que reaparece o se reabastece (`SupplyPoint`, `CanvasRestocker`, `RecyclingStation`) se fotografía de nuevo. En `VrWristHotbar.Refresh` (línea 208) también puede pasar al abrir la muñeca.

**Arreglo:** usar como clave un id de "tipo de objeto" (prefab o `ToolDefinition`) en lugar de la instancia. Precalentar los íconos de los objetos de la escena en la carga, uno por cuadro. Sin cambio visible.

### A8. Romper paredes y suelo blando (ya cubierto por `Logs/auditoria/fisica.md`)

`World/Breakable.cs:25` tiene `DeferColliderBake = false` y cocina el `MeshCollider` en el cuadro del corte, con `cutMesh.vertices` y `GetTriangles(s)` creando arrays (líneas 84 y 91). `Reactions/SoftGround.cs:24` cocina hasta 2 colliders por cuadro mientras rellena. Los arreglos están en el informe de física (hallazgos 2 y 10); los menciono porque **un hechizo de tierra o de crush contra una pared junta A1, A3 y A8 en el mismo cuadro.**

### A9. Primer encendido de cada objeto que arde — BAJO

`Reactions/ElementReactive.cs:149`: la primera vez que algo se prende, `BurnEffect.Create` (`Reactions/BurnEffect.cs:12-…`) arma entre 4 y 5 `ParticleSystem` por código: llamas, humo, brillo y chispas. Después las reutiliza (bien). Cuando el fuego se propaga (`MagicWorld.SpreadFire`), pueden prenderse varios objetos en el mismo tick.

**Arreglo:** un pool global chico de 6 a 8 juegos de llamas que se mueven al objeto que arde, o limitar a una creación por tick. Sin cambio visible si el pool alcanza.

---

## B. Costo constante (corre siempre)

### B1. `MagicWorld`: 438 reactivos, 15 Hz, todo en un cuadro — MEDIO

**Dónde:** `Reactions/MagicWorld.cs:40-75`. Hay `Tick` cada 1/15 s, es decir **un cuadro de cada 4 o 5** a 72 fps.
- Recorre los 438 `ElementReactive` de Pradera (28 en `Escena`) y llama a `ElementReactive.Tick` (`ElementReactive.cs:98-110`). Ese método **llama siempre a `RefreshLook()`**, que hace `GetPropertyBlock`, `SetColor`, cálculo del tinte y **`SetPropertyBlock`** (`ElementReactive.cs:155-175`), aunque el estado no haya cambiado.
- `FoliageBurn.TickAll` (`FoliageBurn.cs:91-99`) recorre todas las copas.
- `DamageHealth` (`MagicWorld.cs:95-110`, línea 104) hace `GetComponent<Crystallized>` y `GetComponentInParent<Crystallized>` por cada `Health` en cada tick.
- `ExposeToSpells`, `ExposeToWater` y `SpreadFire` hacen consultas de física. La máscara `~0` se discute en el informe de física.
- `MagicWorld.cs:57`: `FindFirstObjectByType<SpellCaster>()` **en cada tick** mientras `caster` sea null. En escenas sin lanzador sería una búsqueda en toda la escena 15 veces por segundo.

**Efecto:** un patrón de micro-tirón periódico, con un cuadro más pesado de cada cinco. El costo estimado es de 0,5 a 2 ms por tick en Quest.

**Arreglo, sin cambio de comportamiento:**
- Que `RefreshLook` salga temprano si el estado no cambió: guardar el último `BurnProgress`, `Wetness` y `front` cuantizado y comparar. Casi todos los reactivos están quietos casi siempre.
- **Repartir el tick:** procesar 1/N de la lista por cuadro (round-robin) con el mismo `dt` acumulado, o dejar los reactivos sin exposición ni estado activo en una lista "dormida".
- Cachear `Crystallized` en `Health`, con un flag que se marque al cristalizar.
- Buscar el lanzador con un reintento cada 2 s, como ya hacen `Brushbuddy.cs:118-124` y `SpellDiscoveryTracker.cs:35-37`.

**Confirmar:** en el Profiler, en vista *Hierarchy*, mirar `MagicWorld.Update` en un cuadro de tick y en uno sin tick. Contar en el Timeline la cadencia de los picos. Con Deep Profile, ver qué parte se lleva `ElementReactive.RefreshLook`.

### B2. Borrar repinta todo el lienzo con miles de `DrawTexture` por cuadro — MEDIO (mientras se borra)

**Dónde:** `Input/Tools/EraserTool.cs:44` llama a `canvas.Redraw()` **en cada cuadro en que la goma borra algo**. `Canvas/DrawingCanvas.cs:255-268` repinta toda la sesión, y `StampTo`/`Stamp` (líneas 345-382) hacen un `Graphics.DrawTexture` en modo inmediato **por cada sello**. El espaciado es `min(1/250, 0,2 × pincel)` UV: un anillo de radio 0,3 UV ya da unos 500 sellos, y un sello completo entre 1.000 y 3.000. Además, `StampSizeUV()` recalcula `WorldSize` (con transform) en cada sello.

Lo mismo pasa en `NetCanvasSync.cs:387, 437, 539` (redibujos remotos), `VrFingerInk.cs:89`, `VrHandShake.cs:95`, `PhysicalTool.cs:386` y `NotebookPages.cs:92`.

**Costo estimado:** varios ms por cuadro mientras se borra, y crece con el tamaño del dibujo. En Quest además se cambia el `RenderTexture.active`.

**Arreglo:**
- Sin cambio visual: juntar los sellos en **una sola malla** de quads, con 4 vértices por sello armados en un `NativeArray` o un `List<Vector3>` reutilizado, y dibujarla con `Graphics.DrawMeshNow`. Otra opción es `CommandBuffer.DrawMeshInstanced` con una matriz por sello. Pasa de miles de draw calls a uno.
- En `Redraw`, calcular `StampSizeUV` una vez por trazo y no por sello.
- Limitar el redibujo de la goma a una vez cada 2 o 3 cuadros (`dirty` + `LateUpdate`). Esto cambia apenas la respuesta visual.

**Confirmar:** en el Profiler, borrar un sello grande y mirar `PhysicalTool.Update` → `EraserTool` → `DrawingCanvas.Redraw`. La cantidad de *Draw Calls* aparece en el módulo Rendering.

### B3. Allocations por cuadro: lista completa de violaciones a "cero GC en Update"

El código está **bien cuidado**: no hay LINQ, ni `new List`, ni `new WaitForSeconds` en loops, ni consultas de física que creen arrays (todas son `NonAlloc`). El HUD solo cambia texto cuando cambia el valor, con tablas `Percents[]` precalculadas (`HudController.cs:586-662`). `DamageNumbers` y `SealGlowDirector` usan pool. Lo que el script y la lectura encontraron:

| Archivo:línea | Método | Qué | ¿Asigna en build? | Arreglo |
|---|---|---|---|---|
| `Audio/AudioDirector.cs:160-163` | Update | `FindAnyObjectByType<AudioListener>()` **en cada cuadro** mientras no haya listener (por ejemplo, durante cambios de rig en VR) | No asigna, pero recorre la escena | Reintento cada 1 s |
| `Reactions/MagicWorld.cs:57` | Tick (15 Hz) | `FindFirstObjectByType<SpellCaster>()` mientras es null | No asigna, pero es caro | Reintento cada 2 s |
| `Reactions/MagicWorld.cs:104` | Tick | `GetComponent` y `GetComponentInParent<Crystallized>` por cada `Health` | No en build (en el Editor el null "falso" **sí** asigna) | Cachear |
| `Reactions/Campfire.cs:61` | FixedUpdate | `GetComponentInParent<ElementReactive>` por collider y por paso físico | No en build | `TryGetComponent` con caché por collider |
| `World/TutorialCloth.cs:126` | OnCollisionStay | `GetComponentInParent<PlayerMovement>` por contacto y por paso | No en build | Comparar con el collider del jugador cacheado |
| `World/RampKicker.cs:21` | OnTriggerStay | `rb.GetComponent<PlayerMovement>()` por paso | No en build | Ídem |
| `World/PhysicalTool.cs:167` | Update | `GetComponentInParent<Inkwell>` por hit al mojar la pluma | No en build | Aceptable |
| `Player/PlayerMovement.cs:121` | Update | `GetComponentInChildren<XROrigin>(true)` | Una sola vez (protegido por `vrTuned`) | OK |
| `Net/NetSession.cs:349, 362` | Update | lambda que captura + concatenación + `GetComponent<NetHud>` | Solo al conectar (protegido por estado) | OK |
| `Player/PlayerMovement.cs:190`, `PlayerSpawn.cs:100`, `World/Companion/Brushbuddy.cs:140`, `World/TowerTutorial.cs:260-265` | Update/LateUpdate | `Debug.Log($"…")` | Solo en eventos (fijar altura, salto del tracking, reaparecer, pasar de nivel) | OK, pero ver A4 (stack trace) |
| `Learning/Grimoire.Spells.cs:120, 199` | (al renombrar) | concatenación de strings por tecla | Por tecla, no por cuadro | OK |
| `Player/VrWristHotbar.cs:226` | Refresh (cuando cambia) | `DisplayName + " " + uses` | Solo con `dirty` | OK |

`Camera.main` aparece en 24 métodos por cuadro (`VrHandInput.cs:187`, `VrInventoryBelt.cs:237`, `VrWorldHud.cs:117`, `VrWristHotbar.cs:275`, `SoftGround.cs:594`, `Regrowth.cs:63`, `GraphicsQualityFoliage.cs:94` y otros). Desde Unity 2020.2 está cacheado y **no asigna**: costo despreciable, no es un hallazgo.

> Al perfilar en el **Editor**, `GetComponent` que devuelve null aparece con unos 0,5 KB de GC Alloc: es el "fake null" del Editor y en build no existe. **Medir GC en una Development Build, no en Play Mode.**

### B4. Otros sistemas que siempre corren (revisados, livianos)

- **Ambiente vivo** (`World/Ambient/*`): `AmbientWind.Update` es un `SetGlobalVector`. `AmbientMotes`, `AmbientTileMotes` y `AmbientFloaters` son loops chicos sin allocations y con distancia al jugador. `AmbientFloaters.cs:138-150` alterna `SetActive` y `FloatVisual.Attach` al cruzar un radio, y el primer `Attach` crea esferas (ver A3). OK.
- **Brushbuddy** (`World/Companion/*`): sensado cada `SenseInterval` y rig con pura matemática. El lanzador se busca cada 2 s. OK.
- **Follaje** (`FoliageBurn`): dentro del tick de `MagicWorld`, ver B1.
- **`GrassFire`** (`Reactions/GrassFire.cs:281-302, 832-865`): 4.900 celdas por paso lógico y `SetPixelData` + `Apply` de 70×70 RGBAHalf **solo mientras algo arde o quedan brasas**. Aceptable. Si se nota, subir el mapa cada 2 pasos.
- **`SoftGround`** (`SoftGround.cs:578-585`): `Apply` solo con `softDirty`. OK.
- **`DiagnosticBus`**: son `Action` estáticos que solo se disparan en eventos (cast, sello preparado). El costo está en A4.
- **HUD** (`UI/HudController.cs:487-526`): limpio. Las pistas cambian solo cuando cambia la cadena (`ref` compare).
- **`NetHud`** (`Net/NetHud.cs:47-90`): rearma el texto solo si cambia el número de jugadores o el código. OK.
- **`NetReactiveSync`**: crea una lista cada 0,25 s y recorre los 438 reactivos. Está en el informe de física, hallazgo 11.

---

## C. El pipeline del cast, cuadro por cuadro (PC, sello simple, retardo encendido)

| Momento | Qué corre en el hilo principal | Costo |
|---|---|---|
| Fin del trazo que cierra el anillo | `Reevaluate`: `Clean` (Douglas-Peucker + Catmull-Rom con listas nuevas) + `RingDetector` → `TryStartCharge`: `TryAnalyzeNested` (otro `Clean` + detección de anillos interiores) + **`SealReader.Read` completo** (1 a 5 `Classify` × TTA 8, segunda opinión, partición) + 1 a 5 texturas de debug | **74-148 ms (hasta 418)** |
| Carga, entre 0,5 y 2 s | `SealGlowDirector` (con pool) | despreciable |
| Fin de la carga | `Cast`: `TryAnalyzeNested` + **`SealReader.Read` otra vez** + `PublishDiagnostics` (strings + `Debug.Log` con stack) + `Record` (JSON + escritura a disco) + eventos (`Discovery` puede escribir a disco) + `SpawnSpellEffect` (GameObject, entre 3 y 15 `ParticleSystem`, `Light`, cuerpos con `MeshCollider`) + `Debug.Log` | **80-160 ms + VFX** |

**Qué se puede mover:**
- La **segunda lectura se elimina** (A1.1) sin cambiar nada visible.
- La primera lectura se puede pasar a un worker: parseo y plantillas en un `Task` o en Burst, inferencia con readback asincrónico. Así el cuadro del cierre queda casi libre, porque la carga da de 0,5 a 2 s de margen.
- El guardado a disco (A4) se va a un hilo o se apaga.
- El VFX se arma con un pool o un prefab por elemento (A3), y también se puede **armar durante la carga**: ya se sabe el elemento y el plan, y se activa al lanzar.
- Sin retardo (`castDelayEnabled = false`, en runas o disparadores), todo cae en un solo cuadro. Ahí ayuda sobre todo A2.

---

## D. Cómo medir en la PC1 (RTX 3080)

1. **Build de desarrollo para Windows** con *Development Build* + *Autoconnect Profiler*, y opcionalmente *Deep Profiling Support*. Medir en build y no en Play Mode, porque el Editor infla las allocations (B3).
2. **Lectura:** arrancar con `-recon-medir` (o el `recon-args.txt` de `Docs/QUEST_RECONOCIMIENTO.md`). Por cada hechizo deberían salir **dos** líneas `[Reconocimiento] lectura`; eso confirma A1. Repetir con `-recon-segunda off`.
3. **Profiler → CPU Usage → Timeline:** dibujar 10 sellos (los mismos que en QUEST_RECONOCIMIENTO) y ubicar los dos picos por hechizo.
   - Primer pico: `PhysicalTool.Update` → `SpellCaster.OnStrokeFinished`.
   - Segundo pico: `SpellCaster.Update` → `Cast` → `SpellOutputController.SpawnSpellEffect`.
4. **Deep Profile (en el Editor), un solo cast:** ver el reparto entre `GlyphClassifier.Run` (con `TensorRasterizer.Rasterize` y `DownloadToArray`), `TemplateRecognizer` y `ShapeMatcher` (segunda opinión), `SealParser`, `SpellManifestation.Init` y `ElementVfx.Create`.
5. **GC Alloc:** en la vista Hierarchy, ordenar por GC Alloc en el cuadro del cast; `GlyphClassifier.Run` debería dar MB. Para el costo constante, dejar el juego quieto 30 s en Pradera: **GC Alloc por cuadro debería ser 0 B**. Si no lo es, el culpable aparece arriba de todo.
6. **Patrón de 15 Hz:** en el Timeline, quieto en Pradera, buscar el cuadro más pesado de cada 4 o 5, con `MagicWorld.Update` (B1).
7. **Borrado:** borrar un sello grande con la goma y mirar `DrawingCanvas.Redraw` y los draw calls (B2).
8. **Red:** host + `NetBot` en duelo. El pico del host bajo `NetCast` → `CompileAll` aparece cuando lanza el bot (A5).
9. **Primer uso de shaders:** primer fuego contra segundo fuego en una build nueva, buscando `Shader.CreateGPUProgram` (A6).
10. Opcional y barato, para que la próxima medición sea directa: agregar `ProfilerMarker` en `SealReader.Read`, `GlyphClassifier.Run`, `SpawnSpellEffect` y `MagicWorld.Tick`. Es un cambio de código, así que no se hizo.

---

## Top 10 (por impacto estimado en los tironcitos)

| # | Hallazgo | Dónde | Arreglo | ¿Cambia el comportamiento? |
|---|---|---|---|---|
| 1 | **Doble lectura del sello por hechizo** (carga + lanzamiento), entre 74 y 418 ms cada una | `SpellCaster.cs:166` y `:386/545` | Reutilizar la lectura de `TryStartCharge` | No, salvo el `time` de compilación |
| 2 | **La lectura entera corre en el hilo principal**, con 1 a 5 `Classify` sincrónicos por lectura | `SealReader.cs:129-202`, `GlyphClassifier.cs:104-108` | Un solo batch por lectura; parseo y plantillas en un `Task` o en Burst; readback asincrónico; esconder la latencia en la carga | No con un batch; levemente sí con el asincrónico (1 o 2 cuadros de latencia) |
| 3 | **VFX armado desde cero en cada hechizo**, con varios `ParticleSystem` y una `Light`, sin pool | `SpellOutputController.cs:66-76`, `SpellManifestation.cs:42-257`, `ElementVfx.cs:105-175` | Pool o prefab por elemento; armarlo durante la carga | No |
| 4 | **El host de un duelo repite la lectura de cada hechizo de los clientes** | `NetCast.cs:187` | Encolar una por cuadro y aplicar el arreglo 2 | No |
| 5 | **`Classify` asigna entre 1 y 2 MB por llamada** (buffer que cambia de tamaño + copia del tensor + `DownloadToArray`) | `GlyphClassifier.cs:95, 104, 107-108, 114` | Buffer máximo reutilizado y tensor persistente | No |
| 6 | **`recordSeals` y `publishDebugImage` encendidos en el prefab**: JSON a disco y una `Texture2D` por `Classify` en las builds | `SystemManagers.prefab:52, 70`; `SpellCaster.cs:566-576`; `SentisGlyphClassifier.cs:67-68` | Apagarlos fuera de las builds de desarrollo | No |
| 7 | **Stack trace en `Debug.Log` de las builds** (ScriptOnly en todos los tipos) + logs grandes en cada cast | `ProjectSettings.asset:58`; `SpellCaster.cs:618`; `SpellOutputController.cs:74` | Stack trace en None para Log y Warning; `[Conditional]` | No |
| 8 | **`MagicWorld` a 15 Hz:** 438 `RefreshLook` y `SetPropertyBlock` sin cambios, todo en un cuadro | `MagicWorld.cs:40-75`, `ElementReactive.cs:98-110, 155-175` | Salir temprano si no cambió; repartir en varios cuadros | No |
| 9 | **Shaders sin warmup** (`ShaderWarmup` nunca se llama): tirón en el primer hechizo de cada elemento | `Rendering/ShaderWarmup.cs:35` | `ShaderVariantCollection` grabado + `WarmUp` en la carga | No |
| 10 | **La goma repinta todo el lienzo** con miles de `DrawTexture` por cuadro | `EraserTool.cs:44`, `DrawingCanvas.cs:255-268, 376-382` | Una sola malla de quads por `Redraw` | No |

Siguen en la lista, por si sobra tiempo:
- A7: íconos de inventario por instancia.
- A8: cocinado de colliders al romper, ver el informe de física.
- A9: llamas creadas al prender.
- `CrystalSpell` crea 2 materiales por cast.
- `AudioDirector` busca el listener en cada cuadro mientras no lo encuentra.

**Lo más rentable para empezar:**
1. Los arreglos 1, 6 y 7, que son pocos cambios, no tocan el comportamiento y sacan la mitad del costo del cast más la basura.
2. Después el 5 y el 3.
3. El 2 es el rediseño que deja el cast sin tirón, y conviene medirlo antes con el paso D.4.
