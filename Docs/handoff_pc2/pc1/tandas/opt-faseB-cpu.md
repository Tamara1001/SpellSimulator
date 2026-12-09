# Tanda 19 · `opt-faseB-cpu` (audit-cpu, PC2)

Mi parte de las fases B y C de `Docs/handoff_pc2/OPTIMIZACION_2026-12-08.md`:

- presupuestos por cuadro (VFX, partículas y reacciones);
- precalentado de shaders;
- lectura del sello en segundo plano.

**Estado:** hecho en la PC2. Sin Unity, sin Play y sin commit. Compilación limpia fuera de Unity de los tres ensamblados (Runtime, Editor y Tests.EditMode), dos veces:

- sobre 64e4ee8c, que era la base pedida;
- sobre **b7d3b6d4**, el main actual, que ya incluye opt-faseB-fisica y opt-faseB-red.

El patch aplica limpio sobre b7d3b6d4 (`git apply --check`) y **no toca ningún archivo de esas dos tandas**.

- **Patch:** `Logs/tanda/opt-faseB-cpu.patch` (41 archivos, +1690 −82; 13 `.cs` nuevos con su `.meta` mínima). Para aplicarlo: `git apply Logs/tanda/opt-faseB-cpu.patch`.
- **Reparto:**
  - A audit-fisica le avisé que me quedaba con VFX y partículas, y que le dejaba los cuerpos, los escombros y el max timestep. Ya está en main (59591c69).
  - Lo de audit-red (LOD de remotos y red) también está en main (ba1714d9).
  - No toqué ProjectSettings, Output/Bodies, DebrisPool, FracturedProp, Breakable ni Net.

## 1. Presupuestos por cuadro (fase B)

**Lógica pura:** `Rendering/FrameBudgetMath.cs`, con sus tests en `FrameBudgetMathTests.cs`.

**Runtime:** `Rendering/FrameBudget.cs`, con el runner en `FrameBudgetRunner.cs`. Lo arranca `SpellOutputController.Awake`.

| Qué | Cómo | PC / VR |
|---|---|---|
| Tope global de partículas vivas (`ParticleBudget.MaxAlive`) | Hasta ahora **no se aplicaba en ningún lado**. Los sistemas de hechizos (todo lo que sale de `VfxPool`) y de reacciones (llamas de objetos y de pasto con sus capas, Puffs, LeafBurst, FoliageDrips) se anotan. Cada 0,25 s se suman sus partículas vivas. Si pasan del tope, se baja el `maxParticles` de cada sistema por un factor (k ≥ 0,2) con histéresis: se recupera por debajo del 80 % del tope, de a 0,1 por muestra. Las partículas vivas no se matan: dejan de nacer. | Los topes de siempre: 2000–4000 en el visor y 2500/4500/8000 en PC |
| Emisiones por cuadro | `Puffs.Emit`, `LeafBurst.Emit/EmitGust`, `FoliageDrips.Emit` y `WaterEffects.Burst/Stream` piden su cuota del cuadro. Lo que no entra no se emite (un incendio o un derrumbe con 30 bocanadas en el mismo cuadro se reparte). | Puffs 48/24, hojas 72/36, gotas 32/16, agua 96/48 |
| Llamas que se prenden juntas | `BurnEffect.Create` arma siempre la llama principal. Las capas extra (chispas, cuerpo, brillo y humo: 3–4 objetos más) se arman en ese cuadro solo si queda cuota. Si no, van a una cola fija de 64 que se termina en los cuadros siguientes; si se apagó, arrancan con `Play` al prenderse. Con la cola llena se arman en el momento, como antes. No toqué `MagicWorld` ni `ElementReactive`. | 2/1 llamas con capas por cuadro |
| Hechizos activos a la vez | `SpellOutputController`: en el visor, como mucho 4 (en PC sigue el `maxActive` del prefab, 6). | 6 / 4 |

- Se apaga solo fuera de Play: tests y herramientas del Editor no se limitan.
- El muestreo no aloca: lista con swap-remove y cola circular fija.
- `ParticleBudget.Scale` no cambia. El recorte es solo por el `maxParticles` de cada sistema anotado.

## 2. Precalentado de shaders (fase B)

**Archivos:** `Rendering/ShaderPrewarm.cs`, `ShaderPrewarmRunner.cs` y `ShaderPrewarmPlan.cs` (lógica pura, con sus tests). El menú está en `Editor/ShaderPrewarmMenu.cs`.

**Cómo arranca.** Arranca solo al cargar la primera escena (`RuntimeInitializeOnLoadMethod`): **no hay que tocar escenas ni prefabs**. El menú principal está en la misma escena del juego y hace de pantalla de carga. Mientras está en pantalla se precalientan 8 variantes por cuadro en PC y 2 en el visor.

**Etapas.** Cada una corre solo si tiene algo:

1. **Estados gráficos grabados** (`GraphicsStateCollection`, solo DX12/Vulkan/Metal). Se buscan en `Resources/Warmup/SpellSimulator_<API>.graphicsstate`. Es lo único que también evita la creación de PSO.
2. **Colección de variantes como asset** en `Resources/Warmup/SpellSimulator.shadervariants`, si Tamara la guarda.
3. **Colección armada en juego.** Toma los materiales de todos los `ElementLook` cargados (material, superficie, cuerpo, base, brillo, brasas y humo), con sus keywords, en los pases de URP. Suma los shaders comunes de `ShaderWarmup`, que ahora expone `AddCommon`. **Siempre corre**, aunque no haya ningún asset nuevo.

**Tope.** 30 s por etapa; un log dice cuánto tardó.

**Argumentos:**

- `-shaders-grabar`: no precalienta. Graba los estados que usa la partida y los guarda al salir en `persistentDataPath/SpellSimulator_<API>.graphicsstate`. Se traen al proyecto con **SpellSimulator ▸ Shaders ▸ Importar estados grabados**.
- `-shaders-sin-precalentar`: no precalienta, para medir sin el precalentado.

**Límite conocido.** La colección armada en juego no cubre keywords globales (niebla, sombras): eso lo cubre la grabación de la etapa 1.

## 3. Lectura del sello en segundo plano (fase C)

**Qué cambia.** Antes, al cerrar el anillo con el retardo de lanzamiento activo, `TryStartCharge` leía el sello en el hilo principal: 74–418 ms según la auditoría. Ahora `Reevaluate` arranca la lectura en un `Task`:

- La lectura completa (`SealReadJob.Run`) corre **fuera del hilo principal**: limpieza con amplificación, compuesto o simple, agrupaciones, rasterizado, plantillas, segunda opinión, partición y compilador.
- La red la sigue agendando el hilo principal, sin bloquear. Lo hace `AsyncGlyphRelay` a través de `SentisGlyphClassifier.Pump`:
  - `GlyphClassifier.BeginInfer` sube la entrada, agenda y pide `ReadbackRequest`;
  - `TryEndInfer` baja las salidas cuando llegaron;
  - se bombea en `Update` y `LateUpdate`.
- Al terminar, `ContinueCast` hace exactamente lo que hacía `Reevaluate`: carga (`ChargeFromRead`) o lanza ya, con la lectura cacheada de A1.

**Mientras dura** (pocos cuadros):

- La fase queda como estaba. `IsReading(canvas)` dice si se está leyendo.
- Editar el lienzo, desactivarlo o desactivar el lanzador cancela la lectura: el hilo deja de esperar enseguida.
- Si la lectura falla, se reintenta en el hilo principal, como antes.

**Qué sigue sincrónico.** `Cast`, `Compile`, `CompileAll`, `ReadSeal`, `Trigger` (runas), la red, el laboratorio y la unión de mitades. También todo cuando:

- no hay retardo de lanzamiento;
- es WebGL (no tiene hilos);
- se arranca con `-lectura-sincronica`;
- se apaga el toggle nuevo `SpellCaster.backgroundRead` (vale `true` por defecto, sin tocar la escena);
- ya hay otra lectura de fondo en curso (va una a la vez).

**Seguridad entre hilos:**

- Los buffers estáticos de `ShapeMatcher` y `TensorRasterizer` pasaron a uno por hilo (`[ThreadStatic]`, tomados una vez por función). El hilo principal puede leer otro lienzo a la vez.
- Lo que depende del hilo principal se resuelve antes de arrancar: la copia de los trazos, `GameClock.Time`, `RecognitionOptions.Default`, `Measure` y el diccionario. `NestedSealReader.TryRead` recibe ahora las opciones.
- Si alguien clasifica de forma sincrónica con una inferencia de fondo en vuelo, la pendiente se termina primero y su resultado se guarda para su ticket.

**Medición.** Con `-recon-medir` (o en un build de desarrollo) se escribe una línea por lectura: ms de trabajo fuera del cuadro, ms hasta el resultado, cuadros e inferencias.

**Harness.** `HarnessCanvasMatrix` espera a que termine la lectura (`while (caster.IsReading(canvas))`) antes de chequear la carga, en tres lugares: carga simple, cancelación y compuesto.

## Tests

**Corridos en la PC2 (11 de 11 OK).** `FrameBudgetMathTests` (7) y `ShaderPrewarmPlanTests` (4), compilados con .NET 11 y un shim mínimo de NUnit, fuera de Unity.

**Para correr en la PC1 (EditMode):** `BackgroundSealReadTests`, que necesita el ONNX y el `AssetDatabase`:

- `Fondo_DaLoMismoQueElHiloPrincipal`: con cada sello de `Tests/Fixtures`, la lectura en un hilo de fondo, con la red bombeada desde el hilo del test, da lo mismo que en el hilo principal. Compara compuesto, amplificación, pivote, válido, activo, estado, elemento, sigilo, plan, candidatos, clase y confianza.
- `ClasificarSincronicoEnMedio_NoLeRobaElResultadoALaPendiente`.
- `Cancelar_DespiertaAlHiloDeFondo`.
- `Politica_SoloConCargaYUnaALaVez`.

## Prueba en la PC1 (3080)

1. `git apply Logs/tanda/opt-faseB-cpu.patch`. Dejar que Unity compile y correr **todos los EditMode**: los nuevos más `SealFixtureTests`, `GraphicsQualityTests` y `VfxPoolTests`.
2. Correr `HarnessCanvasMatrix` y `HarnessPlaySmoke`.
3. **Sello en segundo plano** (Play en Escena, build de desarrollo con Profiler):
   1. Cerrar un anillo de fuego. En el Profiler, el cuadro de cerrar el anillo **no** debe tener el pico de `SealReader` (antes 74–418 ms). Lo que queda en el hilo principal es la subida y el agendado de la red, unos pocos ms.
   2. Tiene que aparecer el log `[Reconocimiento] lectura en segundo plano: …`.
   3. Repetir con un sello compuesto y con uno chico (amplificado).
   4. Repetir con `-lectura-sincronica` para comparar.
4. **Presupuestos** (en Pradera):
   1. Incendio grande: en el Profiler, ningún cuadro debe crear más de 2 llamas con capas (`BurnEffect.Create`).
   2. Mirar `FrameBudget.LastAlive` / `AliveFactor` (por ejemplo, con un `Debug.Log` temporal o desde el Inspector de depuración): no debe pasar de `MaxAlive` más de una muestra.
   3. En VR: no más de 4 hechizos activos.
5. **Shaders:**
   1. Build de PC en DX12 o Vulkan con `-shaders-grabar`. Jugar 5 minutos con todos los elementos, incendio y agua, y salir.
   2. Importar con el menú. Hacer otro build y comprobar que el log `[Shaders] Precalentando: estados sí …` aparece.
   3. Comparar el primer hechizo de cada elemento con `-shaders-sin-precalentar`: el tirón del primer uso debería desaparecer.
   4. En DX11 o WebGL corre solo la etapa 3.

**Pendiente de comprobar en la PC1.** Que Unity importe el `.graphicsstate` copiado como asset `GraphicsStateCollection`. `Resources.Load<GraphicsStateCollection>` compila, así que el tipo es un `Object`.

## CHANGELOG (una línea para `Docs/CHANGELOG.md`)

- **opt-faseB-cpu:**
  - presupuestos por cuadro: se aplica el tope global de partículas vivas, con cuota de emisiones por cuadro (bocanadas, hojas, gotas, agua) y de llamas que arman sus capas, y como mucho 4 hechizos activos en VR;
  - precalentado de shaders durante el menú (estados grabados con `-shaders-grabar` + colección de los ElementLook);
  - la lectura del sello que arranca la carga corre en un hilo de fondo, sin trabar el cuadro (`-lectura-sincronica` para volver).
