---
tags: [handoff, rendimiento, auditoria]
---
# Auditoría de diseño para optimizar (patrones, SOLID, ciclo de vida) — 2026-12-17

> PC2, solo lectura: no se tocó código, no se abrió Unity, no se midió nada. Base `95bd5540` (rama `pc2`).
> Alcance: `Assets/_Project/Scripts/**` (~100 mil líneas) y `Assets/_Project/Editor/Map/**` (lo que el generador deja en la escena).
> Método: seis lectores en paralelo, uno por carpeta, más un conteo de componentes en `Scenes/Pradera.unity` (GUID de cada script
> en los `m_Script`). Las líneas citadas se volvieron a leer. **Las cifras de ms son estimaciones**: confirmarlas en la PC1.
> No se repite lo que ya está en [OPTIMIZACION_2026-12-08](../OPTIMIZACION_2026-12-08.md), [cpu](cpu.md), [render](render.md),
> [fisica](fisica.md), [red](red.md), [texturas](texturas.md), [OPTIMIZACION_BUILD](../../OPTIMIZACION_BUILD.md) ni en
> `Logs/tanda/bugs-cpu.md`. El shader liviano del visor (`quest-shader`) y los impostores lejanos (`impostores`) son de otras
> sesiones de hoy: acá solo se los nombra cuando algo depende de ellos.

## Resumen para Tamara

1. El código está bien cuidado: casi no hay basura por cuadro, las búsquedas caras ya se limitaron y lo grave de las auditorías del 8 (doble lectura del sello, pool de efectos, `MagicWorld`, precalentado de shaders, red por UDP) ya se arregló.
2. Lo que queda no son errores grandes sino **costumbres de diseño** que, multiplicadas por cientos de objetos, suman.
3. **Lo que más pesa en el visor sigue siendo la placa de video** (cada píxel). Ahí hay tres cosas de código fáciles: el brillo (bloom) está forzado en el visor en todos los niveles y vale ~5 cuadros; el HUD de VR es una imagen de pantalla completa pegada delante de los ojos que nunca se esconde; y el papel de los lienzos usa el material «realista» de Unity, el más caro.
4. **Muchos objetos trabajan aunque no hagan nada.** En la pradera hay 1416 componentes que Unity despierta cada cuadro o cada paso de física; la mayoría solo pregunta «¿me toca?» y se vuelve. Conviene apagarlos y prenderlos cuando hace falta, y para los muy numerosos usar un único «encargado» que los recorra.
5. **Cada lienzo reserva su textura apenas aparece, aunque esté en blanco:** ~127 MB solo en la pradera. Basta con reservarla al primer trazo.
6. Al arrancar, los exhibidores y puntos de reposición crean ~80 objetos en uno o dos cuadros (con su textura cada uno): eso alarga la carga y da un tirón. Se puede repartir en varios cuadros.
7. El generador del mapa deja ~1000 piezas quietas sin marcar como «quietas» (Unity no puede juntarlas en un solo dibujo; el banco del laboratorio solo son ~400), y todos los objetos sueltos usan la detección de choques más cara, también las cajas grandes que no la necesitan.
8. En los incendios cada objeto que arde arma sus propias llamas, sin un tope de cuántos a la vez: es lo que más llena la pantalla de transparencias.
9. Hay unos doce arreglos que una sesión puede hacer en un día (marcados ⚡ en la tabla); ninguno cambia cómo se juega, salvo el brillo y el papel, que son decisiones tuyas.
10. Nada de esto está medido todavía: cada fila dice cómo comprobarlo en la PC1 antes y después.

---

## 1. Qué está bien y qué ya se hizo (para no volver a proponerlo)

- **Ya resuelto desde el 8:** lectura del sello única y en segundo plano (`SpellCaster.CachedRead`, `PumpBackgroundRead`); `VfxPool` para partículas y luces; `RefreshLook` sale temprano y `MagicWorld` reparte los cambios (`SpreadLooks`); `ShaderPrewarm` con `GraphicsStateCollection`; `recordSeals`/`publishDebugImage` detrás de `DevOutputs.Enabled`; stack trace en None; goma con una sola malla; `ItemIcons` por aspecto; DTLS en el visor; `NetBody` que deja de moverse al llegar; tope de 40 cuerpos por envío; `FarFreeze`; MSAA por nivel y pase de contorno apagado con grosor 0; `StylizedLit` con `ShadowCaster` propio (ya entra en el SRP Batcher).
- **Sin hallazgos:** no hay LINQ ni `new` en caminos calientes; todas las consultas de física son `NonAlloc`; no hay `SendMessage` ni `UnityEvent` (los buses son `Action` estáticos, que es lo barato); `Recognition`, `Parsing`, `Compiler`, `Core`, `Glyphs` e `Input` no tienen callbacks de ciclo; el reconocimiento corre solo al cerrar el anillo; los escombros pasan todos por `DebrisPool`; `Camera.main` está cacheado en Unity 6.
- **No hace falta un «update manager» genérico para todo el proyecto.** Hace falta en las poblaciones grandes (más de ~50 instancias), y en el resto alcanza con `enabled = false` mientras el componente no trabaja (ver §3.1).

---

## 2. Tabla priorizada

Impacto = efecto estimado en el visor (GPU por píxel, CPU por cuadro, memoria o carga). ⚡ = quick win: una sesión lo hace en un día
con compilación offline y tests, sin decisión de diseño pendiente. 🎨 = cambia algo visible: lo decide Tamara.
Los esbozos de código están en §4 con el mismo número.

| # | Impacto | Riesgo | Esfuerzo | Dónde | Problema → refactor | Medir en la PC1 (antes/después) |
|---|---|---|---|---|---|---|
| 1 | **Alto** GPU | Bajo | 1 h | `Rendering/GraphicsOptions.cs:296-298`, `:585` | En el visor el brillo (bloom, y con él HDR + post) queda prendido en Baja, Media y Alta, y `:585` impide apagar el post si hay brillo. KI-253 midió ~5 cuadros por el post. → brillo del visor solo en Alta; en Baja/Media se usa el `LdrGlow` que ya existe. ⚡🎨 | `-gfxbench` casos `bajo`/`medio` en nexo y pradera; OVR Metrics «GPU %» |
| 2 | **Alto** GPU (a confirmar) | Medio | 4-5 h | `Player/VrUiPanel.cs:20, 65, 79`; `UI/VrCard.cs:34-45, 78-85` | HUD de VR: RT 1920×1080 + profundidad que UI Toolkit limpia y redibuja cada cuadro, en un quad transparente de 1,7 m a 1,6 m (~15-20 % de cada ojo) que nunca se oculta. Las 5 tarjetas (`VrCard`) tienen su propio panel y RT y, ocultas, solo apagan el quad: el panel sigue dibujando. → profundidad *memoryless*, apagar el `UIDocument` de la tarjeta oculta y el quad del HUD cuando no tiene nada. ⚡ (la parte de memoryless y tarjetas) | Frame Debugger / RenderDoc: contar los pases de UI Toolkit con todo oculto; OVR Metrics con y sin `quad.SetActive(false)` |
| 3 | **Alto** memoria, medio carga | Medio | 5-6 h | `Canvas/DrawingCanvas.cs:142-151, 197-213` | Cada lienzo crea su `RenderTexture` (hasta 2048²) y una instancia de material en `Awake`, aunque esté en blanco: ~127 MB en las 83 de Pradera, más clones y calcomanías. → **recurso perezoso**: la RT y el material propio se crean al primer trazo, al `Redraw` o al llegar trazos por red; mientras tanto, material compartido de papel. | Memory Profiler: `RenderTexture` total al cargar Pradera; tiempo de carga |
| 4 | **Medio-alto** CPU (física) | Medio | 1-2 h | `World/Respawnable.cs:35` | `Awake` pone `ContinuousDynamic` a los 277 cuerpos con `Respawnable` (lienzos, cajas, herramientas). La física serializada decía 18. Cada cuerpo en movimiento paga barridos de CCD: pesa en los picos (un hechizo que empuja 30 cosas, reinicio del mundo). → CCD solo para lo chico; *Speculative* en el visor. ⚡ | Profiler: `Physics.Simulate` con 20 crush seguidos; probar que el lápiz no atraviese el piso |
| 5 | **Medio** CPU constante | Bajo | 3-4 h | `World/Respawnable.cs:40`, `World/Movable.cs:147`, `World/PhysicalTool.cs:175, 513`, `World/SignIcon.cs:41`, `World/TutorialLampGlow.cs:75`, `Reactions/FracturedProp` | **Componentes que corren aunque no trabajan:** 277 + 139 `FixedUpdate` por paso, 87×2 `Update/LateUpdate` de herramientas que salen si no están en la mano, 69 carteles que preguntan el dispositivo cada cuadro, 37 `FracturedProp` y 34 faroles que siguen despiertos. → `enabled` solo mientras trabajan, evento `DeviceChanged` para los carteles y un **ticker central** para `Respawnable` (32 por paso, en ronda). ⚡ | Profiler, marcador `BehaviourUpdate` / `FixedBehaviourUpdate` quieto 30 s en Pradera; cantidad de llamadas |
| 6 | **Medio** CPU (VR) | Bajo | 0,5 h + 3 h | `Lab/LabPokeButton.cs:93-119` (77), `LabStepperRow.cs:72` (23), `LabControl` (21), `TutorialPaperGuide` (32) | El laboratorio corre siempre: los 77 botones del visor escriben `cap.localPosition` cada cuadro aunque no cambie (77 transforms sucios, culling y bounds), y ~175 `Update` más que no aportan lejos del lab. → escribir solo si cambió + `LabProximityGate` que apague el lab a más de 12 m. ⚡ | Profiler en el visor parado en el nexo: `BehaviourUpdate` y `TransformChangedDispatch` |
| 7 | **Medio** GPU | Bajo | 0,5 h | `Materials/Canvas.mat` (URP Lit, `_SpecularHighlights 1`, `_EnvironmentReflections 1`) | El papel de los lienzos usa URP Lit completo (PBR + reflejos). En VR el papel llena buena parte de la vista al dibujar. `quest-shader` no lo cubre (solo `StylizedLit`). → apagar especular y reflejos, o URP Simple Lit / `StylizedLit`. El resto de los URP Lit del mapa está en M3. ⚡🎨 | `-gfxbench` con un caso «dibujando» (cámara a 0,5 m de un lienzo) |
| 8 | **Medio** GPU (siempre) | Bajo | 3-4 h | `Rendering/OutlineHighlight.cs:130, 136-155, 223-230` | Al cargar marca 104 objetos (libros, herramientas, tinteros, sellos) con un casco extra y **un material nuevo por objeto**, siempre visibles y sin recorte por distancia (a 3 m el contorno ya mide <1 px). → material compartido por estilo (flyweight) y un solo `HullCuller` que apaga los cascos lejanos. ⚡ | Frame Debugger: draws de `OutlineHighlight` desde el nexo; GPU ms |
| 9 | **Medio** CPU + SRP Batcher | Bajo | 1 h + 2-3 h | `Output/SealFeedback.cs:75-92` (83), `World/PhysicalTool.cs:471-479` (65+), `World/PortalVisuals.cs:121-140`, `World/NotebookTabs.cs:176`, `Lab/LabLaunchCue.cs:72` | `SealFeedback` hace Get/SetPropertyBlock **cada cuadro** en 83 lienzos aunque nada cambie; varios más dejan un MPB puesto para siempre. Ahora que `StylizedLit` entra en el SRP Batcher, un renderer con MPB queda **fuera** del batcher. → salir si no cambió; poner `null` cuando vuelve al color base; materiales compartidos por estado cuantizado para las herramientas. ⚡ | Frame Debugger: «SRP Batch» vs draws sueltos; Profiler `SealFeedback.Update` |
| 10 | **Medio** carga + tirón al entrar | Bajo-medio | 3-4 h | `World/DisplayStock.cs:43, 107-109` (16), `World/SupplyPoint.cs:153-157` (13), `World/CanvasPile.cs:36` (9) | ~80 `Instantiate` en el primer o segundo cuadro (todos en el Archivo, esté donde esté el jugador), cada clon con lienzo crea RT + material (#3). → **cola de spawn con presupuesto** (3 por cuadro, primero lo cercano). ⚡ | Profiler: primeros 120 cuadros de Pradera; pico de `Instantiate` |
| 11 | **Medio** CPU (VR) | Bajo-medio | 3-4 h | `Player/PlayerInteractor.Vr.cs:389-397`, `Player/VrNearGrab.cs:35, 66`, `Player/VrAimAssist.cs:39, 63`, `Player/PlayerInteractor.Hints.cs:268-274, 354` | Por mano y por cuadro: OverlapSphere `~0` + raycast + otra OverlapSphere + el raycast de `PickHit`, casi siempre con el mismo rayo; `IsGrabbable` hace `GetComponentInParent<IInteractable>` por collider tocado y `HandleHover` 6 más sobre el mismo collider. → **caché por collider** (id → interactable) y reusar el rayo. ⚡ (cachés) | Profiler en el visor con la mano apuntando a la mesa del taller |
| 12 | **Medio** CPU picos | Medio | 4-6 h | `Output/SpellManifestation.cs:289`, `Output/VfxPool.cs:153-156`, `Output/ElementVfx.cs:231` | `VfxPool` entrega pero **no recibe**: al terminar el hechizo se destruyen 16-30 `ParticleSystem` y la luz en un cuadro, y la reserva se rellena creando objetos nuevos. `AddLayer` sigue con `Instantiate`. → `VfxPool.Return` con reinicio explícito de módulos. | Profiler: 10 hechizos de fuego; `Destroy` + `VfxPool.Refill` por segundo; `Missed` |
| 13 | **Medio** GPU en incendios | Medio | 6-10 h (parcial 2-3 h ⚡) | `Reactions/ElementReactive.cs:229`, `Reactions/BurnEffect.cs:100-129, 372` | Cada objeto que arde arma y conserva 4-5 `ParticleSystem` (humo de hasta 3 m) y no hay tope de cuántos muestran llamas a la vez (441 reactivos, 243 de follaje). → **pool de K equipos de fuego** (8 en VR) asignados por cercanía; el resto muestra solo el carbón del shader. Parcial ⚡: humo y brillo solo en los N más cercanos. 🎨 | Toma «pasto en llamas» de OPTIMIZACION_2026-12-08: GPU ms y partículas vivas |
| 14 | **Medio** CPU picos | Medio | 5-8 h (parcial 2 h ⚡) | `Reactions/MagicWorld.cs:72, 156, 183` | Por tick recorre los 441 reactivos tres veces (tick, `SnuffSmallFlames`, `SpreadFire`) y hace un `Gather` (OverlapSphere + dedupe O(n²)) por objeto que arde. → listas **despiertos/ardiendo** que cambian por evento (patrón sleep/wake) y vecinos precalculados para lo estático. Parcial ⚡: solo la lista `Burning`. | Timeline: cuadro de tick de `MagicWorld` con y sin incendio |
| 15 | **Medio** CPU | Bajo-medio | 1-2 h | `World/FarFreeze.cs:142` | `FarFreeze` solo mira `Movable.All` (139 de ~277 cuerpos): nunca congela herramientas, sellos, runas ni clones de exhibidores. → iterar `Respawnable.All` (la lista de #5) con las mismas exclusiones. | `FarFreeze` congelados (smoke) y `Physics.Simulate` en el nexo |
| 16 | **Medio** CPU al dibujar | Bajo | 1-2 h | `Canvas/DrawingCanvas.cs:334, 347, 362, 464`; `Learning/Grimoire.Pages.cs:176-181` | Solo `Redraw` agrupa sellos; el trazo en vivo, el de red y la animación del grimorio hacen un `DrawTexture` y un cambio de RT por punto. → `BeginBatch`/`EndBatch` en `DrawAt`/`DrawSegment`/`DrawRange` y un solo `BeginDraw` por cuadro en la animación. ⚡ | Profiler: `DrawingCanvas` al animar una página del grimorio y con un bot dibujando |
| 17 | **Medio** GPU al lanzar | Bajo | 0,5 h | `Output/ElementVfx.cs` (en `Apply`, ~:153) | Las partículas de hechizo no tienen `maxParticleSize` (render.md #6 lo pidió; no se aplicó): con el papel a 0,5 m de la cara, cada quad puede tapar la pantalla. → `maxParticleSize` 0,25 en VR. ⚡🎨 | `-gfxbench` con lanzamiento, GPU ms en el cuadro del cast |
| 18 | **Medio** carga | Bajo | 4-6 h | `Casting/SpellCaster.cs:157` → `Recognition/GlyphClassifier.cs:111-137`; `Glyphs/GlyphDictionary.cs:55-77` | En `Start`: `JObject.Parse` del diccionario (~300 KB) y `CalibratePose` corre la red sobre todas las plantillas × 8 rotaciones (también en el visor, por CPU). El resultado es fijo. → **hornear** en el Editor (ScriptableObject con el signo y los ángulos, y el diccionario ya parseado). | Tiempo desde `Start` del `SpellCaster` hasta el primer cuadro jugable, en el visor |
| 19 | Bajo-medio memoria | Medio | 4 h | `World/Inscribable.cs:166-187, 210, 225`; `World/InscribedDecal.cs:79, 88` | Cada calcomanía es GO + BoxCollider + `DrawingCanvas` (RT de hasta 1024²) creado y destruido (tope duro 40). → pool de 8-12 en VR, RT de tamaño fijo por escalón; reciclar con `Clear`. | Memory Profiler tras dibujar en 20 paredes |
| 20 | Bajo-medio CPU (VR) | Bajo-medio | 2 h | `Player/PlayerPassThrough.cs:39, 48, 54` | Cada 0,2 s: `GetComponentsInChildren` de todo el rig, OverlapSphere `~0` de 3 m (llena el búfer de 96) y `IgnoreCollision` en masa, también con lo ya ignorado. → máscara de capas + `HashSet` de lo hecho; rearmar la lista del rig cada 2 s. ⚡ | Profiler en el visor caminando por el Archivo |
| 21 | Bajo | Bajo | 15 min | `Player/Spectator/SpectatorCamera.cs:101, 643` | Se crea también en el visor y su `OnGUI` hace correr IMGUI cada cuadro. → no arrancarlo en Android. ⚡ | Profiler: `GUI.Repaint`/`GUIUtility` en el visor |
| 22 | Bajo | Bajo | 0,5 h | `Reactions/MagicWorld.cs:210, 214, 217`; `Reactions/PhysicsProbe.cs:66`; `Debug/DiagnosticUIController.cs:33-49` | Un `Debug.Log` con `.name` por ignición/apagado/rotura (decenas por tick en un incendio) y el panel de depuración vivo en la build final. → `[Conditional("DEVELOPMENT_BUILD")]` y `Boot` detrás de `DevOutputs.Enabled`. ⚡ | `logcat` durante un incendio; GC Alloc del tick |
| 23 | Bajo | Bajo | 2-3 h | `Audio/GameAudio.cs:293`, `Audio/AudioDirector.cs:329` | Un `AudioSource` (con `new GameObject($"Loop_{id}")`) por objeto que arde, sin tope. → 4 voces de fuego que siguen a los focos más cercanos (como `TickGrassFire`). | Profiler Audio: voces activas en un incendio |
| 24 | Bajo | Bajo | 2-3 h | `Lab/LabSealBench.cs:366-384`, `Lab/LabSketchPad.cs:144-150` | Girar una perilla del banco repinta dos lienzos a 10 Hz con listas nuevas. → listas reutilizadas y el papel se repinta al soltar. ⚡ | Profiler girando una perilla |
| 25 | Bajo | Bajo-medio | 2-3 h | `Reactions/GroundMarks.cs:104-113, 135-151, 184` | Estacas (`CreatePrimitive` + Rigidbody + `ElementReactive`) y marcas sin pool. → anillo de 30 estacas y 24 marcas reutilizadas. | Profiler: 10 golpes de tierra |
| 26 | Bajo | Bajo | 0,5-2 h c/u | `World/Portal.cs:241` (busca el lanzador cada cuadro mientras es null, 5 portales); `World/FloatVisual.cs:95-117, 154-189` (5 esferas + LineRenderer por objeto que flota, `TryBounds` cada cuadro); `Output/Bodies/WindColumn.cs:93` (`~0` + dedupe O(n²), como `MagicField`); `Combat/DamageNumbers.cs:58, 84`; `Audio/FootstepAudio.cs:50` (`collider.name` por paso); `UI/GrimoireButton.cs:135-155` (hasta 72 `Update`); `Learning/Grimoire.Build.cs:43, 140, 145` (~60 TMP con autoajuste); `World/SupplyPoint.cs:168` (13 timers del mismo `Enforce` global) | Menores: reintento cada 2 s, malla compartida, máscara y caché, `SetText`, un solo bucle en `Grimoire.Update`, tamaños fijos, un timer estático. ⚡ los de 15-30 min | Profiler de la escena quieta |
| 27 | Bajo (medir antes) | Medio | 2 h | `Player/VrArmsRig.cs:278, 291`; `Player/PlayerAvatar.cs:360, 731` | El seguimiento de brazos e IK corre dos veces por cuadro (`LateUpdate` + `onBeforeRender`); el avatar local hace IK y raycasts de pisada aunque en VR no se vea (alimenta la red y el espejo). → pose final solo en `onBeforeRender`; avatar a 30 Hz sin espejo activo. | Profiler en el visor: `VrArmsRig.FollowTracking` |
| M1 | **Medio-alto** CPU/GPU (draws) | Medio | 6-10 h (parcial 1 h ⚡) | `Editor/Map/MapBuilder.cs:244-253` (`Place`); `Editor/Map/LightingBakeSetup.cs:183-237` (`FixStaticFlags`); `Editor/Map/MapLab.V7.cs:766, 770, 802, 826, 901` | No hay un paso central que marque lo quieto: **1027 renderers opacos quietos sin `BatchingStatic`** (laboratorio 315, estructuras 214, puestos 150, baldosas 131, mapas de la torre 195). `FixStaticFlags` solo saca flags. El peor: el banco del lab, 396 renderers (marcos, tapas, íconos, placas). → registro `MapStatic.Mark(go)` que llenan los builders + pase final con `BakePolicy`; para la decoración de una zona, `CombineMeshes` por zona y material. Parcial ⚡: fundir el `Icon` en la malla del `Cap` (46 draws). | Frame Debugger en el laboratorio y en un puesto; draws y SetPass |
| M2 | **Medio** GPU (sombras) | Bajo | 1 h | `Editor/Map/BakePolicy.cs:120` (`CastsShadow`); `MapWhaTiles.cs:176-178`; `ToolModels.cs:542` | `CastsShadow` solo mira el lado mayor y «lo que se mueve siempre proyecta»: las 131 `WhaTile` (4,5 cm sobre el piso) y las 54 ventanitas `InkIndicator` de las plumas proyectan sombra. → sin sombra lo plano apoyado y lo diminuto. ~190 draws menos en el pase de sombras. ⚡ | Frame Debugger: draws del `MainLightShadow` desde la pradera |
| M3 | **Medio** GPU | Medio | 4-6 h | `Editor/Map/CanvasFrameMaterials.cs:17` (`Solid`), `MapRestocker.cs:77-84`, `ToolModels.cs:542`, `MapStructures.cs:2030`; `Editor/InteractionSetup.cs` | **274 slots con URP Lit (PBR)** fuera del estilo: papel 64, `InkIndicator` 54, ~120 de los puestos, glifos de portal 25. → color de vértice sobre `Stylized.mat` (`MapBuilder.Lit`), como el resto del mapa; el papel en #7. 🎨 | `-gfxbench` frente a los puestos; SetPass en el Frame Debugger |
| M4 | **Medio** CPU/GPU (draws) | Medio | 4-6 h | `Editor/Map/MapTowerMap.cs:256-296` | **475 TMP** en la escena (render.md contaba ~300): laboratorio 120 y los 3 mapas de la torre con 58 cada uno, iguales salvo «Estás aquí». → hornear la leyenda de cada tablero en una textura (~150 draws menos); capa `Detail` + `Camera.layerCullDistances` (hoy nadie lo usa) para los textos chicos. | Frame Debugger frente a un `TowerMap` |
| M5 | Bajo | Medio | 1 h | `Editor/InteractionSetup.cs:103-108` | El Build sube `resolution` a 1024 en **todos** los `DrawingCanvas`, también los de exhibición. Se suma a #3: 1024 solo para los papeles de sello, y un tope de 512 por lado en el visor al crear la RT. | Memory Profiler: `RenderTexture` |

### Para una sesión de un día (⚡, sin decisión pendiente)

Orden sugerido, todo junto cabe en un parche: **4** (CCD), **5** (apagar lo ocioso + ticker de `Respawnable`), **6** (tapa de los
botones del lab; el gate si sobra tiempo), **9** (`SealFeedback` sin MPB por cuadro), **10** (cola de spawn), **16** (trazo en lote),
**21** (espectador fuera del visor), **22** (logs y panel de depuración) y las memoryless de **2**. Con el sí de Tamara se suman **1**,
**7** y **17**, que son de una línea cada uno.

Otra sesión, en `Editor/Map` (requiere `MapBuilder.Build()` en la PC1 para ver el efecto): **M2** (sombras de lo plano), el `Icon`
dentro del `Cap` de **M1** y **M5**. No mezclarla con la de runtime: `DrawingCanvas` (#3) y `InteractionSetup` (M5) se tocan en
pareja, así que M5 va con #3.

---

## 3. Los patrones detrás (por qué pasa y cómo pensarlo)

No son violaciones de SOLID «de libro»: el código separa bien la lógica pura (clases estáticas con tests) de los `MonoBehaviour`. Lo que
cuesta cuadros son cinco costumbres repetidas.

### 3.1 «Cada objeto se pregunta a sí mismo si le toca» (polling por instancia)

En Pradera hay **1416 componentes con callbacks de ciclo, de 90 tipos** (tabla en §6). Unity llama a cada uno cruzando de código
nativo a C#; en el visor eso cuesta del orden de 0,3-1 µs por llamada aunque el método haga `return` en la primera línea. Con ~600
`Update/LateUpdate` por cuadro y ~550 `FixedUpdate` por paso, el «no hacer nada» se estima en **0,3-1 ms por cuadro**.

- **Si la población es chica o el trabajo es raro:** el componente se apaga (`enabled = false`) y lo prende quien dispara el trabajo
  (agarrar, pisar, encenderse). `GlowTile`, `LostToolBeacon`, `SlowFall` y `HeldBodySafety` ya lo hacen bien: es el modelo a copiar.
- **Si la población es grande y el trabajo es periódico:** un solo «ticker» (patrón *update manager*) con una lista estática que se
  arma en `OnEnable`/`OnDisable` y recorre una parte por paso (round-robin). Candidatos: `Respawnable` (277), `DrawingCanvas.LateUpdate`
  (83, solo mira un bool), `SealFeedback` (83), `SignIcon` (69), `GrimoireButton` (hasta 72).
- **Si lo que se pregunta es un estado global:** evento. `SignIcon` pregunta 69 veces por cuadro por el dispositivo; `LabStepperRow`
  pregunta 23 veces por un valor que cambia al girar una perilla.

### 3.2 «Cada instancia con su recurso propio» (falta de flyweight / recurso perezoso)

`DrawingCanvas` (RT + `.material` en `Awake`), `OutlineHighlight` (`new Material` por objeto), las calcomanías, las llamas de
`BurnEffect` y las 5 `VrCard` (un `PanelSettings` y una RT cada una) reservan memoria y draws por instancia, aunque la mayoría esté
igual a las demás o sin usar. La regla: **compartir mientras sea igual, separar recién al cambiar** (material compartido + MPB o
instancia solo para el que cambia; RT recién al primer trazo; K equipos de fuego para N objetos).

### 3.3 MaterialPropertyBlock «para siempre»

El MPB es la herramienta correcta para un cambio *temporal*, pero un renderer con MPB sale del SRP Batcher. Desde que `StylizedLit`
entra en el batcher, cada MPB permanente cuesta un draw suelto. Regla: **poner el MPB solo mientras el aspecto difiere del material y
volver a `null` después** (`GlowTile.cs:60` y `ElementReactive` ya lo hacen); si el estado es duradero y discreto (tinta de la pluma),
material compartido por estado.

### 3.4 Creación en ráfaga en vez de presupuesto

`DisplayStock`, `SupplyPoint`, `CanvasPile`, las llamas de un incendio y el final de un hechizo crean o destruyen decenas de objetos en
un cuadro. El proyecto ya tiene la pieza correcta (`FrameBudget`, `VfxPool.Refill` de a uno, `Shatter.Runner`): falta usarla en todos
los que crean. Patrón: **cola con presupuesto por cuadro** + **pool de ida y vuelta** (entregar *y* recibir).

### 3.5 Clases grandes que no se pueden apagar por partes (SOLID solo donde cuesta)

- `PlayerInteractor` (parcial de 11 archivos, ~4000 líneas, un solo `Update` con ~20 handlers): no tiene costo propio; el costo es
  que la sonda VR, el hover y las pistas comparten estado y no se pueden saltear por separado, y por eso se repiten raycasts (#11).
  Partirla vale la pena **solo** junto con #11, y no es quick win.
- `MagicWorld`: el tick hace tres pasadas completas porque cada subsistema (exposición, apagar llamas, propagación) recorre la lista
  entera por su cuenta. El arreglo de #14 no es partir la clase sino darle **estado compartido** (listas de despiertos y ardiendo).
- `DrawingCanvas` mezcla el modelo (la sesión de trazos), el recurso de GPU (RT y material) y el pintado. Separar el recurso
  (`CanvasSurface`, perezoso) del modelo es lo que habilita #3 y #19 sin tocar a quien lee la sesión.

---

## 4. Esbozos de código

**1. Brillo del visor por nivel** (`GraphicsOptions.DefaultAt`)
```csharp
case GraphicsSetting.Bloom:
    if (pc) return 1;
    return l == 2 ? 1 : 0;          // visor y navegador: brillo solo en Alta; en Baja/Media sin HDR ni pase final (LdrGlow)
// y en Profile: no forzar el post en el visor
int post = bl && pp == PostOff && platform != GraphicsPlatform.Vr ? PostLow : pp;
```

**2. HUD y tarjetas de VR**
```csharp
// VrUiPanel/VrCard: la profundidad solo vive en el tile del GPU del visor
texture = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { memorylessMode = RenderTextureMemoryless.Depth, antiAliasing = 1 };
// VrCard.Visible: sin UIDocument activo no hay pase a la RT
set {
    quad.SetActive(value);
    if (documentObject.activeSelf == value) return;
    documentObject.SetActive(value);
    if (value && Card.parent != document.rootVisualElement) document.rootVisualElement.Add(Card); // por si UI Toolkit rehízo el árbol
}
// VrUiPanel.LateUpdate: el quad del HUD solo si hay algo que mostrar; la guarda de pared a 10 Hz
bool show = menu || HudController.HasVisibleContent;   // API nueva
if (quadRenderer.enabled != show) quadRenderer.enabled = show;
```
Más adelante (riesgo alto, 2-3 días): capa de composición de OpenXR o paneles *World Space* de UI Toolkit, sin RT ni mezcla en el ojo.

**3. RT perezosa del lienzo**
```csharp
private void Awake() { /* bounds y normal */ if (!Session.IsEmpty || HasUnderlay) EnsureTexture(); }
private void EnsureTexture() { if (renderTexture == null) InitializeTexture(); }
private void BeginDraw() { EnsureTexture(); previousActive = RenderTexture.active; /* … */ }
public RenderTexture GetRenderTexture() { EnsureTexture(); return renderTexture; } // red, espejo, íconos
// Sin RT el renderer usa el material compartido de papel (sharedMaterial), sin instancia.
```
Riesgo: quien lea `GetRenderTexture()` o el material antes del primer trazo (red `staleTexture`, espejo, `ItemIcons`).

**4. CCD solo donde hace falta**
```csharp
private void Awake() {
    rb = GetComponent<Rigidbody>();
    if (rb.collisionDetectionMode == CollisionDetectionMode.Discrete && IsSmall(rb))
        rb.collisionDetectionMode = PlatformDetector.IsVR ? CollisionDetectionMode.ContinuousSpeculative
                                                          : CollisionDetectionMode.ContinuousDynamic;
}
static bool IsSmall(Rigidbody b) { var c = b.GetComponentInChildren<Collider>(); return c != null && c.bounds.size.magnitude < 0.35f; }
```

**5. Apagar lo ocioso y ticker central**
```csharp
// PhysicalTool: enabled = held (en OnInteract / OnDrop); su OnDisable ya está protegido por held.
// Movable: no se puede usar enabled (OnDisable descongela) → el acarreo pasa al ticker o a un componente aparte que se agrega al agarrar.
// SignIcon: ControlHintProgress.DeviceChanged += Refresh; sin Update.
// TutorialLampGlow / FracturedProp: enabled = false al terminar o hasta Swap().
public sealed class RespawnTicker : MonoBehaviour {   // uno por escena
    private int cursor;
    private void FixedUpdate() {
        var all = Respawnable.All;                    // alta/baja en OnEnable/OnDisable
        for (int k = 0; k < 32 && all.Count > 0; k++) {
            if (cursor >= all.Count) cursor = 0;
            all[cursor++].Check();                     // killHeight + IsLost (lo que hoy hace FixedUpdate)
        }
    }
}
```
Con 277 cuerpos y 32 por paso, cada uno se revisa cada ~0,18 s: la caída bajo el mapa se detecta igual (hoy `IsLost` ya va a
`CheckPeriod`). Si la altura mínima tiene que ser inmediata, revisar primero los despiertos (`!rb.IsSleeping()`).

**6. Laboratorio**
```csharp
void ApplyCap(float push) {
    float d = Mathf.Max(push, latched ? LatchDepth : 0f);
    if (!hasCap || d == shownDepth) return;
    shownDepth = d; cap.localPosition = capRest - Vector3.up * d;
}
// LabProximityGate (uno, en la raíz del laboratorio), 2 Hz
void Update() {
    if (Time.unscaledTime < next) return; next = Time.unscaledTime + 0.5f;
    bool near = (head.position - center).sqrMagnitude < R * R;
    if (near == on) return; on = near;
    foreach (var b in ticking) b.enabled = near;    // Behaviours con Update, cacheados en Awake
}
```
Ojo: `LabControl.OnDisable` hace `Unfocus`; revisar los que se suscriben en `OnEnable`.

**8. Contornos compartidos y recortados**
```csharp
static readonly Dictionary<(float, Color), Material> Shared = new();
Material GetShared(float w, Color c) {
    if (!Shared.TryGetValue((w, c), out var m)) { m = new Material(shader) { hideFlags = HideFlags.DontSave }; m.SetColor("_Color", c); m.SetFloat("_Width", w); Shared[(w, c)] = m; }
    return m;
}
// HullCuller (uno): 16 marcas por cuadro, bit propio (no pisar el SetSuppressed de AimOutline)
bool near = (hullBounds[i].center - eye).sqrMagnitude < MaxDist * MaxDist;   // ~4 m en VR
if (near != shown[i]) { marks[i].SetDistanceHidden(!near); shown[i] = near; }
```
El libro sin leer, que se anima, conserva su material propio.

**9. `SealFeedback` sin MPB por cuadro**
```csharp
if (tint == lastTint) return;
lastTint = tint;
if (tint == baseColor) { canvasRenderer.SetPropertyBlock(null); return; }   // vuelve al batcher
canvasRenderer.GetPropertyBlock(block); block.SetColor(BaseColorId, tint); canvasRenderer.SetPropertyBlock(block);
```
Mejor aún: como el lienzo ya tiene su instancia (`DrawingCanvas.cs:213`), escribir `_BaseColor` ahí y no usar MPB. Si se hace #3,
coordinar: sin RT tampoco hay instancia. Herramientas (`PhysicalTool.RefreshInkVisual`): `sharedMaterial` de una caché
`(tinta, nivel en 8 pasos) → Material`.

**10. Cola de spawn**
```csharp
public static class SpawnQueue {
    static readonly List<(Vector3 pos, System.Action spawn)> q = new(128);
    public static void Enqueue(Vector3 pos, System.Action a) => q.Add((pos, a));
    internal static void Tick(Vector3 eye, int budget = 3) {   // lo llama un runner único
        while (budget-- > 0 && q.Count > 0) {
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < q.Count; i++) { float d = (q[i].pos - eye).sqrMagnitude; if (d < bd) { bd = d; best = i; } }
            var a = q[best].spawn; q.RemoveAt(best); a();
        }
    }
}
```
(La clausura asigna una vez por spawn, no por cuadro: aceptable. Alternativa: que el MapBuilder deje las piezas iniciales en la escena.)

**11. Caché de interactuables por collider**
```csharp
static readonly Dictionary<int, IInteractable> owner = new(256);       // se vacía al cargar escena
public static IInteractable OwnerOf(Collider c) {
    int id = c.GetInstanceID();
    if (!owner.TryGetValue(id, out var it)) owner[id] = it = c.GetComponentInParent<IInteractable>();
    return it;
}
// HandleHover: si hit.collider == lastHoverCollider, reusar los 6 resultados del cuadro anterior.
// FindVrAssist guarda (ray, firstHit); PickHit lo reusa si el rayo es el mismo.
```
Invalidar si se agrega un `IInteractable` en ejecución (evento, o vaciar cada 1 s).

**12. Pool de ida y vuelta**
```csharp
public static void Return(ParticleSystem ps) {
    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    var v = ps.velocityOverLifetime; v.enabled = false;
    var t = ps.trails; t.enabled = false; var n = ps.noise; n.enabled = false;
    var r = ps.rotationOverLifetime; r.enabled = false; var s = ps.subEmitters; s.enabled = false;
    ps.transform.SetParent(stock, false); ps.gameObject.SetActive(false); particles.Push(ps);
}
// SpellManifestation al terminar: foreach (var ps in owned) VfxPool.Return(ps); VfxPool.Return(glow); Destroy solo la raíz.
```

**13. Equipos de fuego**
```csharp
static class BurnRigPool {
    static readonly BurnRig[] rigs = new BurnRig[8];          // 8 en VR, 16 en PC
    static readonly List<ElementReactive> burning = new(64);   // alta/baja al encender/apagar
    public static void Rebalance(Vector3 eye) {                // 4 Hz
        SortByDistance(burning, eye);
        for (int i = 0; i < rigs.Length; i++) rigs[i].AttachTo(i < burning.Count ? burning[i] : null); // escala, forma, Play/Stop
    }
}
```

**14. `MagicWorld` con listas vivas**
```csharp
// ElementReactive
public void AddExposure(in Exposure e, float s) { if (crystallized) return; pending.Add(e, s); Wake(); }
void Wake() { if (awake) return; awake = true; MagicWorld.Awake.Add(this); }
// MagicWorld.Tick: recorrer Awake (Tick devuelve atRest → sale de la lista) y Burning (Snuff + Spread)
// SpreadFire: foreach (int n in r.StaticNeighbours) …   // int[] armado una vez con un OverlapSphere en Start
```
No perder ningún despertar: `NetApply`, `ResetState`, `FadeChar`.

**16. Trazo en lote**
```csharp
public void DrawQueued(List<(Vector2 uv, float size, float width)> pts, ref int index, ref float budget) {
    BeginDraw(); BeginBatch(brushMaterial);
    while (budget >= 1f && index < pts.Count) { var p = pts[index++]; currentWidth = p.width; StampTo(p.uv, p.size); budget -= 1f; }
    EndBatch(); EndDraw();
}
// DrawAt / DrawSegment / DrawRange: envolver igual con BeginBatch/EndBatch.
```

**17.** En `ElementVfx.Apply`: `renderer.maxParticleSize = PlatformDetector.IsVR ? 0.25f : 0.5f;`

**18. Calibración horneada**
```csharp
[SerializeField] private int bakedPoseSign; [SerializeField] private float[] bakedCanonicalAngles; [SerializeField] private string bakedModelHash;
public void CalibratePose(…) {
    if (bakedCanonicalAngles is { Length: > 0 } && bakedModelHash == ModelHash) { poseSign = bakedPoseSign; canonicalAngles = bakedCanonicalAngles; return; }
    /* cálculo actual (Editor o si cambió el modelo) */
}
```
Lo hornea un menú del Editor; un test EditMode compara horneado contra calculado. Igual para el diccionario (`GlyphEntry[]` serializado).

**19. Calcomanías:** pila de `InscribedDecal` desactivados; `Rent` posiciona, escala y hace `Canvas.ClearAll()`; `Return` desactiva y apila.
Mantener los eventos `DecalCreated`/`DecalRemoved` y la copia por red.

**20. `PlayerPassThrough`**
```csharp
static readonly int Mask = LayerMask.GetMask("Canvas", "Interactable", "Default");
readonly HashSet<int> done = new(64);
if (Time.time > rescanColliders) { /* GetComponentsInChildren del rig */ rescanColliders = Time.time + 2f; done.Clear(); }
int n = physics.OverlapSphere(pos, Radius, nearby, Mask, QueryTriggerInteraction.Ignore);
for (int i = 0; i < n; i++) { var c = nearby[i]; if (!c.enabled || !done.Add(c.GetInstanceID())) continue; /* IgnoreCollision */ }
```
Unity olvida el ignore si un collider se apaga: sacarlo de `done` en ese caso (o vaciar `done` cada 2 s, como arriba).

**21.** `SpectatorCamera.Bootstrap`: `if (Application.platform == RuntimePlatform.Android) return;`

**22.** `[System.Diagnostics.Conditional("DEVELOPMENT_BUILD"), System.Diagnostics.Conditional("UNITY_EDITOR")] static void Log(string s) => Debug.Log(s);`
y en `DiagnosticUIController.Boot`: `if (!DevOutputs.Enabled) return;` (el HUD sigue escuchando `DiagnosticBus`).

---

## 5. Editor/Map: lo que el generador deja en la escena

Relevado del YAML de `Pradera.unity` (2026-12-17): **5012 GameObjects, 3508 MeshRenderer (2866 activos)**; 538 con `BatchingStatic`,
369 que se mueven y **1959 quietos sin estático** (1027 opacos, 475 TMP, 458 de follaje); 1543 proyectan sombra; 13 luces activas, sin
sombra (bien); 0 `LODGroup`; 0 reflection probes; 66 materiales; 95 % en la capa Default; una sola escena.

**Bien hecho:** los builders comparten materiales como assets (no hay `new Material` por objeto en el generador; `Stylized.mat` cubre
1894 slots); Read/Write selectivo, lejanía horneada y pinos de la ladera combinados ya están.

**El problema de diseño:** cada builder decide por su cuenta flags, sombra y material, y no hay un paso final de «optimizar escena»
que aplique una política. `BakePolicy` existe y es el lugar correcto, pero hoy solo **quita** cosas (sombras, static de lo que se
mueve); falta que también **agregue** (static a lo quieto, combinado por zona). Esbozo de M1:

```csharp
// Los builders: MapStatic.Mark(go) en lo que nunca se mueve (en lugar de isStatic a mano).
// LightingBakeSetup.Prepare, después de FixStaticFlags:
foreach (var go in MapStatic.Marked) {
    var names = Chain(go.transform, cache);
    if (BakePolicy.MovesAtRuntime(names) || BakePolicy.CanVanish(names)) continue;   // opt-in: nada que se mueva queda congelado
    GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ContributeGI);
}
```
Esbozo de M2 (`BakePolicy.CastsShadow`):
```csharp
float shortest = Mathf.Min(size.x, Mathf.Min(size.y, size.z)), longest = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
if (shortest < 0.06f && Mathf.Approximately(size.y, shortest)) return false;   // plano apoyado en el piso
if (moves && longest < 0.05f) return false;                                     // piezas diminutas, aunque se muevan
```
Ojo con M1: `OPTIMIZACION_BUILD.md` (recorte 2) evalúa **apagar** el batching estático en Android por ~19 MB de APK. Las dos cosas se
deciden juntas: con `CombineMeshes` por zona en el Editor se gana en draws sin depender del static batching de Unity. Y la sesión
`impostores` toca `MapBuilder.cs`: M1 va después de su parche.

**Dejar como está:** las 371 piezas pre-rotas inactivas (`Editor/FracturedPropSetup.cs:216-236`; pasarlas a pool movería el costo al
tirón de romper); los 38 `MeshCollider` de rocas y los 1233 `BoxCollider` quietos (baratos en PhysX); el follaje del valle sin static
(el viento usa el pivote, `StylizedFoliage.shader:73`). **Dividir la escena** en zonas aditivas bajaría carga y memoria, pero el riesgo
es alto (`MapLayout`, referencias cruzadas, red): no antes de #3, M1 y M2.

---

## 6. Conteo de ciclo de vida en Pradera

Componentes con `Update`, `LateUpdate`, `FixedUpdate`, `OnTriggerStay` u `OnCollisionStay` en `Scenes/Pradera.unity` (componentes
reales por `m_Script`; no incluye lo creado en runtime): **1416 componentes de 90 tipos**. Los de más de 10:

| Script | Callbacks | En Pradera | ¿Trabaja siempre? |
|---|---|---|---|
| `Respawnable` | FixedUpdate | 277 | No: altura mínima + `IsLost` cada `CheckPeriod` → ticker (#5) |
| `Movable` | FixedUpdate | 139 | Solo mientras se lleva (#5) |
| `GlowTile` | Update | 131 | No: se apaga sola (bien) |
| `SealFeedback` | Update | 83 | Escribe el MPB cada cuadro (#9) |
| `DrawingCanvas` | LateUpdate | 83 | Solo mira un bool (§3.1) |
| `LabPokeButton` | Update (VR) | 77 | Escribe la tapa cada cuadro (#6) |
| `SignIcon` | Update | 69 | Pregunta el dispositivo (#5) |
| `PhysicalTool` | Update + LateUpdate | 65 (+~22 clones) | Solo en la mano (#5) |
| `PhysicalCanvas` | Update + FixedUpdate | 44 | Solo al animar o asentar |
| `FracturedProp` | Update | 37 | Solo tras `Swap` (#26 / #5) |
| `TutorialLampGlow` | Update | 34 | Solo durante el pulso (#5) |
| `TutorialPaperGuide` | Update | 32 | `SetPosition` cada cuadro (bugs-cpu) |
| `WindCatcher` | FixedUpdate | 29 | fisica.md #10 |
| `LabStepperRow` / `LabControl` | Update | 23 / 21 | Sondeo (#6) |
| `Breakable` | LateUpdate | 21 | Runner único |
| `Flutter` | FixedUpdate | 19 | Telas |
| `SealTrigger` / `RuneJoin` | Update/FixedUpdate/OnCollisionStay | 18 / 17 | fisica.md #14 |
| `DisplayStock` | Update | 16 | Recorre 45 huecos por cuadro (#10) |
| `PortalRing` | Update | 15 | — |
| `LibraryBook` | Update | 14 | bugs-cpu |
| `SupplyPoint` | Update | 13 | #10, #26 |
| `TutorialExercise` | Update | 12 | — |
| `CanvasEasel` | LateUpdate | 11 | — |

Además, por jugador local: `PlayerInteractor`, `PlayerMovement`, `ObjectMover`, `PlayerAvatar`, `VrArmsRig`, `VrUiPanel`, ~15
scripts `Vr*` de manos y HUD, y `SpectatorCamera` (también en el visor, #21). Y 441 `ElementReactive` + 243 `FoliageBurn` sin
`Update` propio (los recorre `MagicWorld` a 15 Hz, #14).

---

## 7. Coordinación con otras sesiones y decisiones de Tamara

- **`quest-shader`** (StylizedLit liviano): no toca `Canvas.mat` (URP Lit, #7) ni las partículas (#17). #9 rinde más **después** de su
  parche, porque los renderers con MPB quedan fuera del batcher que ese shader aprovecha.
- **`impostores`**: lo lejano pasa a fotos; #8 (cascos de `OutlineHighlight`) y #13 (llamas) siguen igual porque son objetos cercanos
  o efectos.
- **Archivos compartidos:** #1 toca `GraphicsOptions.cs`, que no tocan ni `quest-shader` ni `impostores` (ellos tocan
  `GraphicsQualityApplier.cs`). #3, #9, #16 y #19 tocan `DrawingCanvas`: hacerlos en la misma sesión.
- **Para Tamara (🎨):** brillo del visor solo en Alta (#1); papel sin brillo especular (#7); partículas más chicas en VR (#17); tope de
  llamas visibles en incendios grandes (#13).

## 8. Receta común de medición (PC1)

Igual que en [OPTIMIZACION_2026-12-08](../OPTIMIZACION_2026-12-08.md#pc1-cómo-medir), con dos tomas nuevas: **«quieto 30 s en el nexo»**
(mide el costo fijo de §3.1: `BehaviourUpdate`, `FixedBehaviourUpdate`, `TransformChangedDispatch`) y **«dibujando a 0,5 m»** (papel
llenando la vista: #7, #16, #17). En el visor, OVR Metrics (GPU %, cuadros) + `-gfxbench`; en PC, Development Build con Profiler
(Timeline y GC Alloc) y Memory Profiler (`RenderTexture`, `Material`) para #3, #8 y #19. Medir siempre en build, no en Play Mode.
