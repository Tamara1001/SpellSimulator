# PC1: lo que falta después de mergear main (tandas 5, 6, 7 y 8a de la PC2; arriba, las builds intermedias)

> ## **TANDA MODELOS31 (2026-12-25): modelos más livianos. NECESITA REGENERAR EL MAPA**
>
> Abrir el Editor (importa los FBX nuevos), correr `MapBuilder.Build`, EditMode y el smoke de Play, y commitear `Pradera.unity` y `Art/Generated`. Hasta entonces el mapa sigue
> con los modelos de antes. En la PC2 solo se compiló sin Unity y se miraron renders de Blender.
>
> - **Faroles y plumas:** agarrar y soltar plumas en PC, visor y con otro jugador (cambian la malla y el contorno); icono de la barra y cinturón; un farol apagado y encendido de cerca. EditMode: `ModelosLivianosTests`, `WhaPropsTests`.
> - **Props:** mesa de herramientas del laboratorio; textos de carteles y flechas sobre el tablero nuevo; libro y papel apoyados en sus atriles; plumas en sus portaplumas; pesa sobre placas y balanzas; caminar alrededor de la cueva y los peñascos (los colliders son los de antes: que no se atraviese ni se choque con aire).
> - **Mapa de la torre y laboratorio:** al regenerar aparece `Stylized_MapaValle.mat`: commitearlo con su `.meta`. Mirar en PC y Quest que la leyenda se lea, que apuntar una fila o un marcador la encienda y que los sugeridos latan; en el laboratorio, la placa encendida, la marca de la opción elegida y los botones − y +. Los chequeos `mapa31`, `lab31` y el del ícono + de `HarnessPlaySmoke` fallan con la escena vieja: valen para la regenerada. Tests: `MapBoardPaintedTests`, `MeshPiecesTests`, `TowerMapTests`.
> - **Avatar (no necesita regenerar el mapa):** cambiar ropa, piel, cara y pelo en el vestidor; verse en el espejo; ver a otro jugador caminar y agarrar en PC y VR; sombrerito del Brushbuddy. Correr `AvatarPaletteTests` y `AvatarLightModelTests`.
> - **Manos nuevas (no necesita regenerar el mapa):** en PC y visor, abrir y cerrar la mano, agarrar pluma, cuaderno, libro y caja, y girar la muñeca: la piel no tiene que salirse de la manga ni verse el corte; ver las manos de otro jugador y las del espejo; probar con mandos y con manos rastreadas. EditMode: `SleeveFitMathTests`, `VrFloatingHandsTests`, `VrGripBakeTests`, `VrGripPoseTests`.

> ## **TANDA FISICA31 + MANOS31 (2026-12-25): jugadores que se pegan y se agarran, manos de PC con manga**
>
> En la PC2: compilado sin Unity y tests puros en verde. **Nada se jugó todavía.** Las dos máquinas tienen que tener la misma build.
>
> 1. Abrir el Editor (crea los `.meta` de los scripts nuevos si faltan) y correr EditMode: `KnockMathTests`, `PlayerContactMathTests`, `PcArmsMathTests`,
>    `NetRateLimiterTests`, `VrFloatingHandsTests`, `MovementMathTests`. Smoke de Play (cambió «manos con el cuerpo»: mirando abajo se ve 1 mano).
> 2. **Un jugador, PC:** caminar, correr, saltar y rampas igual que antes. Manos vacías: no se ve ninguna, tampoco mirando abajo. Con pluma, cuaderno,
>    caja arrastrada: solo esa mano, con manga y sin corte a la vista (mirar abajo, girar rápido, pegarse a una pared). Viento fuerte de frente: se lo lleva.
> 3. **Dos jugadores, PC + PC, en los dos sentidos (anfitrión y cliente):** clic mirando al otro de cerca (parado y corriendo); tirarle un libro, una caja y
>    una piedra, de lejos y a quemarropa; E para agarrarle el brazo, caminar y tirar de él, soltar con E, zafarse saltando, alejarse, abrir el menú, desconectarse
>    con el brazo agarrado. El brazo se tiene que ver moverse en las dos pantallas.
> 4. **PC + visor y visor + visor:** manotazo (flojo, medio, fuerte), agarrar el antebrazo y la mano con el Gatillo de abajo, darse la mano, tirar fuerte.
>    Mareo al recibir un empujón: si molesta, bajar `KnockMath.MaxFlatVr` (4,5) y `ArmGrabMath.TowMaxVr` (2,2).
> 5. **Textos:** el cartel de la palanca de saltear el tutorial y la tarjeta nueva encima de LANZAR (que no tape ni atraviese nada), en PC y visor. En el visor,
>    si se lee «44° (preparado)»: es la letra más chica. EditMode: `TextFitMathTests`.
> 6. En el log: `[Contacto] manotazo…`, `objeto contra…`, `agarra del brazo a…`.

> ## **TANDA AUDITORÍA-LOOK (auditoría de diseño #7, #13, #17 y M3; aprobadas por Tamara el 2026-12-17)**
>
> Detalle, antes/después estimado y riesgos en `Logs/tanda/auditoria-look.md`. En la PC2: C# compilado offline (Runtime, Editor y Tests
> OK) y `FlameCapMathTests` 7/7 + `SimpleLitRulesTests` 4/5 corridos offline (el `[TestCase]` parametrizado necesita Unity). Sin Unity,
> sin GPU: ningún material ni malla se tocó todavía (no se editan `.mat` a mano).
>
> 1. **Capturas ANTES** (antes de mergear; PC, Editor en Play o build, misma hora del día y Calidad Media): **A** un lienzo de cerca
>    (0,5 m, de frente y a 45°) con un trazo de tinta; **B** el bazar de frente (puesto de plumas con los lapiceros, puesto de lienzos con
>    las pilas y rollos, cartel «SELLOS»); **C** un portal dormido y uno cargado (grabados dorados); **D** una pluma en la mano (ventanita de
>    tinta) y un tintero; **E** un hechizo de fuego/agua lanzado con la cámara pegada al papel; **F** un incendio grande (pasto + varios
>    arbustos y cajas ardiendo, la toma «pasto en llamas» de `OPTIMIZACION_2026-12-08`). Guardarlas en `Docs/Capturas/auditoria-look/antes_*`.
> 2. Mergear y abrir el Editor: sin errores. EditMode: `FlameCapMathTests`, `SimpleLitRulesTests`, `DetailClassifierTests`.
> 3. **`MapBuilder.Build()`**. En la consola: `[SimpleLit] 5 materiales pasados a Simple Lit (…)` (Canvas, InkIndicator, PortalGlyph,
>    RuneGlowGold, InkwellGlow: mismo asset, mismo GUID, cambia el shader). En `Art/Generated` aparecen mallas `Painted_Cube_*` y
>    `Painted_Cylinder_*` (una por primitiva y color de los puestos). Commitear los 5 `.mat`, las mallas nuevas y `Pradera.unity`.
>    `Escena.unity` y el prefab `PaperCanvas` usan `Canvas.mat` y no necesitan nada más. Si hace falta solo el material sin Build:
>    menú **SpellSimulator › Map › Materiales a Simple Lit (auditoría #7 y M3)**.
> 4. **Capturas DESPUÉS** (`despues_*`, mismos encuadres) y mirar:
>    - **A (#7):** el papel sin brillo blanco en ángulo; la tinta igual de negra y nítida; el color crema del papel casi igual (puede
>      quedar un pelo más claro: sin el 4 % de reflejo del PBR). Página del grimorio, iconos del laboratorio (`LabGlyphGrid`) y
>      calcomanías también usan `Canvas.mat`: que se vean bien.
>    - **B (M3):** las piezas de los puestos con contorno de tinta, sombra violeta y la textura de detalle según el color (madera en lo
>      oscuro), como el resto del mapa. Los colores pueden verse **más claros** que antes (el mapa pone el color del material directo en
>      el vértice, sin pasarlo a lineal, como `WhaProps`): si alguno desentona, decirle a Tamara cuál. Los cilindros tienen 12 lados (antes 20).
>      Piezas muy finas (borde y boca de los lapiceros, la banda de los rollos, el inlay del mostrador): que el contorno no las ensucie.
>    - **C y D (M3):** grabados dorados con brillo y la carga que los enciende; ventanita de tinta que cambia de color con la carga.
>    - **E (#17):** en el visor ninguna partícula llega a tapar más de un cuarto de la vista (en PC no cambia).
>    - **F (#13):** con más de 8 (visor) / 16 (PC) objetos ardiendo, solo los más cercanos tienen llamas y humo; los demás se ven con el
>      carbón y las brasas del shader y prenden llamas al acercarse (sin parpadeo al caminar entre dos).
> 5. **Medir** (Quest, OVR Metrics «GPU %» + `-gfxbench` como siempre; A/B en el mismo build con los argumentos nuevos):
>    - #13: toma F con `-e unity "-sintopellamas"` y sin él: GPU ms y partículas vivas (`FrameBudget.LastAlive`); en PC, Profiler.
>      `ElementReactive.VisibleFlameCount` / `BurningCount` dicen cuántas se ven de cuántas arden.
>    - #17: lanzar con el papel a 0,5 m con `-e unity "-sintopeparticulas"` y sin él: GPU ms en el cuadro del lanzamiento.
>    - #7 y M3: build anterior vs. nuevo; dibujando de cerca (#7) y frente a los puestos (M3): GPU ms; en el Editor, Frame Debugger:
>      SetPass calls frente a los puestos (debería bajar: las piezas entran al SRP Batcher con el resto del mapa).

> ## **TANDA SPACEWARP (KI-253: Application SpaceWarp, el visor dibuja a 36 y muestra 72)**
>
> Detalle, decisiones por shader y riesgos en `Logs/tanda/spacewarp.md`. En la PC2: C# compilado offline (Runtime, XrFeatures, Editor,
> Tests OK); los pases `XRMotionVectors` compilados con el D3DCompiler del Editor (normal, instancing y estéreo). Sin Unity, sin GPU.
> La feature viene en el paquete OpenXR que ya está (1.16.1): **no hace falta instalar nada de Meta**.
>
> 1. **Settings (no los toca la PC2; commitear SOLO estas líneas, el `OpenXRPackageSettings.asset` tiene ruido del Editor):**
>    - Project Settings › XR Plug-in Management › OpenXR › pestaña **Android** › All Features: tildar **«Application SpaceWarp»** (Unity).
>      En su engranaje, **«Use Right Handed NDC» destildado** (Quest = izquierda; derecha es Android XR). En el asset: el bloque
>      `SpaceWarpFeature Android` pasa a `m_enabled: 1`.
>    - Meta Quest Support (mismo lugar, engranaje): «Space Warp motion vector texture format» en **RGBA16f** (por defecto). RG16f si falta memoria.
>    - Player › Android › Other: Graphics APIs **solo Vulkan** (hoy ya está así: `m_APIs: 15000000`). Render Graph prendido (ya: compat. apagado).
> 2. Abrir el Editor en **Android**: que `StylizedLit`, `StylizedFoliage`, `Impostor`, `GrimoirePage` y `MirrorSurface` compilen sin
>    errores. EditMode: `AppSpaceWarpTests` + `PerformancePresetsTests` + `GraphicsOptionsTests` (la fila nueva cambia `SettingCount` a 20).
>    Foveated: si se pasa a SRP Foveation (quest-shader), hacerlo y medirlo **antes** de SpaceWarp (`spacewarp.md` §3b); SpaceWarp no lo requiere.
> 3. **Build del Quest** (2 y 3). Ajustes › Rendimiento › Imagen: tiene que aparecer la fila **«SpaceWarp»** (Sí en Bajo y Medio, No en Alto).
>    Si no aparece: la feature no quedó prendida o el runtime no dio `XR_FB_space_warp` (logcat: `[Rendimiento] … SpaceWarp`).
> 4. **Medir** (Pradera desde el nexo y mirando la torre; misma escena con y sin):
>    - **OVR Metrics Tool**: con SpaceWarp, «FPS» ≈ 36 y «ASW FPS» ≈ 72, «ASW TYPE» ≠ 0; sin SpaceWarp, FPS como hoy. Anotar GPU %.
>      `adb logcat -s VrApi` también lo dice (ASW=72, Type=App).
>    - **`-gfxbench`** (`adb shell am start -n com.spellsimulator.quest/com.unity3d.player.UnityPlayerGameActivity -e unity "-gfxbench"`):
>      casos nuevos `medio-sin-asw`, `medio-asw`, `bajo-asw`, `alto-asw`, `medio-lite-asw` (los de antes corren sin SpaceWarp para
>      comparar). Con SpaceWarp «fps» es el del juego (36 = bien); lo que importa es que la placa quede **< 27 ms** y no caiga a 24/18.
>    - Comparar a ojo contra 36 sin SpaceWarp: `adb shell setprop debug.oculus.sysPropDebug 1` + `setprop debug.oculus.swapInterval 2`.
> 5. **Buscar estelas** (lo que decide si queda prendido). Vectores visibles: `adb shell setprop debug.oculus.spaceWarpDebug 1`,
>    `setprop debug.oculus.MVOverlay 4` (1-4), `setprop debug.oculus.MVOverlay.Alpha 0.8`, botón de encendido dos veces; apagar con
>    `spaceWarpDebug 0`. Mirar:
>    - **Tinta y contorno**: mover rápido la pluma, la mano con herramienta y algo agarrado delante de un fondo claro; Brushbuddy corriendo.
>      La línea negra no debe quedar atrás ni duplicarse (el pase de movimiento ensancha la malla igual que el casco: ver `spacewarp.md` §2).
>    - **Manos** (con mandos y con manos rastreadas) y el **grimorio** en la mano, hojeando.
>    - **Teletransportes**: portal, reaparecer en el nexo, duelo, sacar la pluma del cinturón, agarrar algo de cerca: sin un cuadro estirado.
>    - Pasto, copas y banderas con viento; agua y cascada; partículas de hechizos; el espejo; **el HUD y los menús** (texto pegado a la
>      cara: si tiembla, avisar: hay `AppSpaceWarp.Suspend` para apagarlo con el menú abierto).
>    - Locomoción con el stick y giro: si el mundo «nada» o deja bordes en los cuadros inventados, probar `-e unity "-aswcamara"`
>      (pasa la pose de la cámara en vez de la del rig, como el ejemplo de Unity) y anotar cuál va mejor.
> 6. Con las cifras y lo visto, **Tamara decide** por nivel (propuesta: Sí en Bajo/Medio, No en Alto; en Quest 2 quizás también en Alto).

> ## **QUEST-SHADER (ce1adbc3): StylizedLit liviano, KI-254, corte de tinta**
>
> 1. Abrir el Editor con plataforma **Android**: sin magenta (KI-254) y sin errores del shader en consola (ver si acepta el `multi_compile` dentro de `#if SHADER_API_MOBILE`). EditMode (`GraphicsQualityTests`).
> 2. Build del Quest y `-gfxbench`: `medio-completo` vs `medio-lite`, `bajo-completo` vs `bajo-lite`, `alto-lite`, y los cortes de tinta `medio-lite-tinta-corte/25/15`. Pasos en `Logs/tanda/quest-shader.md` §5.
> 3. **Prioridad 1:** con OVR Metrics, ver si el foveated actúa de verdad (OpenXR está en **Legacy** y el visor dibuja a una intermedia HDR). Si no actúa, pasar a SRP Foveation en el asset de XR y volver a medir.
>
> ## **TANDA IMPOSTORES (KI-253: lo lejano como fotos con la tinta ya pintada)**
>
> Detalle en `Logs/tanda/impostores.md`. En la PC2: compilado offline (Runtime, Editor y Tests OK) y `ImpostorMathTests` 11/13 corridos
> offline (los 2 que usan `Quaternion.Euler/LookRotation` necesitan Unity). Sin Unity, sin GPU, sin shaders compilados.
>
> 1. Abrir el Editor: que `SpellSimulator/Impostor` y `Hidden/SpellSimulator/ImpostorBakeNormals` compilen sin errores (también con la
>    plataforma en Android). Test Runner › EditMode › `ImpostorMathTests` (13/13).
> 2. **`MapBuilder.Build()`**: en la consola, `[Impostores] sin atlas horneado…` (la primera vez es normal).
> 3. Menú **SpellSimulator › Map › Impostores › Probar con 1 malla (PC1, no toca la escena)**. Mirar `Logs/impostor_prueba_color.png`
>    y `Logs/impostor_prueba_normales.png` (6×6 vistas de un pino): color sin luz ni niebla, fondo transparente, la tinta en el alfa de
>    las normales (abrir en Photoshop/GIMP y ver el canal alfa). Si el color sale oscuro o con sombra violeta, avisar (falló el «sin luz»).
> 4. Menú **SpellSimulator › Map › Impostores › Hornear y aplicar (PC1, GPU)**. Log: `[Impostores] atlas 3840×3840 con 16 lugares. 205
>    objetos con impostor…`. Commitear `Assets/_Project/Art/Generated/Impostors/` (2 PNG, `.mat`, `.json`, mallas) y `Pradera.unity`.
> 5. **Play en el Editor** (PC): desde el nexo y la pradera, mirar los árboles de 55 m en adelante (PC Medio): que no salten al cambiar,
>    que la tinta esté, que no queden árboles «dobles» ni huecos. Ajustes › Contornos en «No» y «Finos»: la tinta del impostor se va / afina.
> 6. **Quest 3, build de Android**: `-gfxbench` como en KI-253 (nexo / pradera, Baja, Media, Alta) antes y después; OVR Metrics.
>    **Capturas** (a `Docs/Capturas/impostores/`): desde el nexo y la pradera en Media, mirando el bosque del norte y el lago; una caminando
>    en círculo alrededor de un pino a ~35 m (salto de vista cada 18°); una desde lo alto de la torre mirando abajo; Contornos en «No».
> 7. Si se ve bien: el coordinador suma a `StylizedLit` el global `_InkFadeOverride` (ver `impostores.md`, «Tinta real») para que la
>    tinta real termine donde arranca el impostor.

> ## **TANDA 2026-12-17 (buddy-cuello, bugs-cpu), commit f2b5dc5a — sin Build del mapa**
>
> 1. EditMode completo (incluye `MirarArriba_ElCuelloNoSePliega_NiLaCabezaSeVaParaAtras`, que offline no corrió) y `HarnessPlaySmoke`.
> 2. Play/visor, Brushbuddy: quedarse quieto al lado y mirarlo, en 4 y en 2 patas, de costado y de atrás; dar la vuelta para que gire la cabeza. La nuca no se tiene que plegar ni la cabeza irse para atrás. Pasos en `Logs/tanda/buddy-cuello.md`.
> 3. bugs-cpu: filas 3, 4, 7, 11 y 12 de la tabla de `Logs/tanda/bugs-cpu.md` (teclas, libro en la mano, agua, grimorio, tomas) y **volver a correr `-gfxbench`** en el Quest: las cifras anteriores de KI-253 tenían el MSAA fijo del primer caso.
>
> ## **TANDA 27 (inicio27, goma, quest2_27, optim27a/b), commit más nuevo de main**
>
> 1. Abrir el Editor: `PhysicsSettingsSetup` prende «Prebake Collision Meshes». Commitear `ProjectSettings/ProjectSettings.asset` (`bakeCollisionMeshes: 1`).
> 2. **`MapBuilder.Build()`** (optim27a: el suelo blando sale horneado en trozos) + Generate Lighting, guardar y commitear. Smoke con sus 3 chequeos nuevos.
> 3. Builds del mismo commit. Probar: borrar con la goma (que no se lleve toda la tinta), entrar a una sala después de jugar en Libre
>    (arranca limpio, pluma y tintero en el inventario), Crear sala › Más opciones (Jugadores, Mundo vivo en Calmo: el fuego no se contagia),
>    objetos lejanos que se congelan y despiertan, y en un **Quest 2** que arranque en Bajo. Ver los `.md` de cada tanda en `Logs/tanda`.
>
> ## **RENDIMIENTO (rendimiento26a/b), encima de la tanda 26**
>
> 1. **Prender la feature OpenXR** (Project Settings › XR Plug-in Management › OpenXR › Android › Features › «SpellSimulator: frecuencia del visor»)
>    y commitear ese cambio de `OpenXRPackageSettings.asset`. Sin eso no aparece la fila «Frecuencia» (el visor queda en 72 Hz).
> 2. **C7:** Player Settings › Other › Stack Trace: Log y Warning en **None** para las builds (Error/Exception sin cambio).
> 3. Probar Ajustes › Rendimiento en PC, Web y Quest (presets, «Personalizado», grupos, páginas en VR) y la goma (que borre igual).
>    Quest: OVR Metrics en Pradera, Medio contra Alto. Ver `Logs/tanda/rendimiento26a.md` y `rendimiento26b.md`.
>
> ## **BUILD TANDA 26 (la que pidió Tamara), commit más nuevo de main**
>
> Encima de la de prueba multijugador. Cada arreglo tiene su `Logs/tanda/<tanda>.md`. En la PC2: compilado, shaders sin errores
> en Unity y EditMode completo **2079/2079**. Sin Play ni Build.
>
> Qué entra:
> - **ctrlz25:** Ctrl solo agacha si se mantiene 0,2 s solo; Ctrl+Z/Y y Tab no agachan ni mueven brazos.
> - **altura25b:** los gigantes. En PC la altura se medía de la cámara del menú (~2×); ahora todos 1,75 m y se ignoran alturas raras por red.
>   **Para decidir con Tamara:** la cámara de PC sigue a ~2,0 m de los pies (`CameraRootPC`) contra ojos del avatar a 1,75 m.
> - **red25b:** WebGL con `ExplicitlyThrownExceptionsOnly` (lo que tiraba «Uncaught»), un `.jspre` filtra «not granted», Quest con la cola
>   de 512 como WebGL, detector de congelamientos.
> - **salas26:** salas privadas con código. **tiro26:** tiro cargado con Q (PC/WEB). **lentes26:** las lentes leen lienzos sin lanzar.
> - **contorno26:** el contorno no tapa la tinta en papeles y atriles. **archivo26:** la lámpara se enciende 150 s; `archive.region` se completa.
> - **brushbuddy26:** se rota agarrado y rueda recto. **plumas26:** portaplumas junto a cada lienzo de tutorial y tintero (necesita Build).
> - **rendimiento25a:** Quest Media sin SSAO, follaje de Quest/Web más cerca, sello más barato al dibujar.
> - **Luz (luz26a/b/c):** niebla desde 40 m y menos sombras chicas; la lejanía con luz horneada en vértices (`StylizedFar`); **APV**: el GI
>   se hornea solo a probes (sin lightmaps), sol en Mixed › Baked Indirect, luces fijas horneadas, las que prende un script siguen realtime.
>   Los RPAsset PC y Mobile pasan a APV **por código** en el Build (tabla para Damián en `luz26c.md`; ese ruido del RPAsset sí va en el commit).
>
> Pasos:
> 1. `git fetch` y llevar la copia a `origin/main`.
> 2. **`MapBuilder.Build()`**: en el log, `[Luz] GI horneado solo a probes (APV, luz26c)…` y el horneado lejano de luz26b. Revisar la consola:
>    **ningún shader magenta** (StylizedLit, StylizedFoliage, StylizedFar, OutlineHighlight).
> 3. **Lighting › Generate Lighting** (crea el Baking Set la primera vez; valores por defecto). Anotar el tamaño APV (esperado 2–6 MB) y que
>    no haya lightmaps. Mirar interiores de torre, lab y bosque (más oscuros y cálidos) y que runas, portales y faroles se sigan prendiendo.
>    Si queda muy oscuro o hay fugas: ver «Riesgos» de `luz26c.md`. Guardar escena y commitear escena, `Art/Generated`, RPAssets y datos APV.
> 4. EditMode, Play Smoke (líneas «plumas26» y las anteriores) y builds de **Quest, PC, WebGL y bots del mismo commit**.
> 5. **WebGL a itch:** subirla y recargar con **Ctrl+F5**. Si el Quest se sigue cortando: `adb logcat -d -s Unity > quest_log.txt` (ver `red25b.md`).
> 6. Probar: Ctrl+Z dibujando, altura de jugadores en red y espejo, mano con objeto vista por otro, salas privadas, tiro con Q,
>    lentes en el lab, lámpara del Archivo, contorno sobre lienzos de la torre, Brushbuddy rotar/rodar, plumas cerca de cada lienzo.
>
> ## **BUILD PRUEBA MULTIJUGADOR (hoy), commit más nuevo de main (con mpbarrido25)**
>
> **Sumado después:** mpbarrido25a, b y c (ver sus `.md` en `Logs/tanda`): cada jugador en su lugar del nexo, el desmayo suelta lo
> de la mano, Backspace ya no reinicia la sala, al entrar por red no se ofrece el tutorial (y en PC aparece en el nexo), puertas de piedra
> y de la torre abiertas en sala, el puente no corta tablas, la estación de borrar la arma el anfitrión, soltar y reagarrar rápido no
> congela el objeto, el reinicio resincroniza manos e inventario del cliente y lo guardado por quien se va vuelve a su lugar. EditMode **2004/2004**.
> **mpbarrido25d:** en el cliente el lienzo acoplado lo mueve el anfitrión; diana, papel flotando o parado, fijar y borrar se completan en el
> cliente (NetTutorial). Ver `mpbarrido25d.md`. EditMode **2008/2008**.
> **bake25 (iluminación):** el `MapBuilder.Build()` ya deja el GI horneado apagado y nada que se mueva marcado static (revisar la lista
> «sin estático» del log). Smoke: «bake25: nada que se mueva en el static batching». Opcional: **Map › Hornear oclusión (bake25, PC1)**,
> midiendo draw calls antes y después (torre, lab, pradera; PC y Quest) según `Logs/tanda/bake25.md`. EditMode **2029/2029**.
>
> Incluye las intermedias 10 y 11 (si no se hicieron, alcanza con esta). Sobre la 11 se suman: banderas25 (`23a1884d`), altura25 (`aca899cd`),
> **red25** (`12b51897`) y **labred25** (`6ff0bd63`). En la PC2: EditMode completo **2003/2003**. Sin Play ni Build.
>
> 1. Los pasos 1-3 de la intermedia 11 (Setup Luz si falta, `MapBuilder.Build()` + Apply Lighting, tests, smoke).
> 2. **Todas las builds del mismo commit** (Quest, PC, WebGL, bots): altura25 y red25 cambian lo que viaja por red. Ahora una build de otra
>    versión es rechazada con el motivo en el menú.
> 3. Para la prueba: **la PC de anfitrión** y el Quest de cliente.
> 4. Qué probar:
>    - **Conexión (red25):** dos jugadores 10+ minutos sin cortarse; salir y volver a entrar a la misma sala; cerrar el anfitrión y que la sala
>      desaparezca del buscador en ~15 s. Si se corta o no deja entrar: anotar la hora y el mensaje del menú y juntar los logs (Quest:
>      `adb logcat -d -s Unity > quest_log.txt`; PC: `%USERPROFILE%\AppData\LocalLow\DefaultCompany\SpellSimulator\Player.log`). Ver `red25.md`.
>    - **Laboratorio en red (labred25):** el cliente elige sigilo, signo, columnas y controles y el anfitrión lo ve (y al revés); mover el papel;
>      LANZAR desde cualquiera de los dos sale una sola vez en ambos; reiniciar sello y entorno; un cliente que entra tarde ve el estado actual.
>      Cajas y viento del lab siguen apagados en red. Ver `labred25.md`.
>    - **Altura (altura25):** frente a otro jugador en VR, sus ojos a la altura de los tuyos; el propio avatar en el espejo con los ojos en la cámara.
>    - **Banderines (banderas25):** al flamear no entran en la piedra.
>
> ## **BUILD INTERMEDIA 11 (arreglos de Tamara), `7d357c15` o más nuevo**
>
> Incluye todo lo de la intermedia 10 (si no se hizo, hacer solo esta). Cinco arreglos nuevos, cada uno con su `Logs/tanda/<tanda>.md`.
> En la PC2: compilado fuera de Unity y EditMode completo **1983/1983**. Sin Play ni Build.
>
> 1. `git fetch` y llevar la copia a `origin/main`. Si no se hizo la 10: menú `SpellSimulator/VFX/Setup Luz (motas cálidas)`.
> 2. **`MapBuilder.Build()` + Apply Lighting** (el puente y el papel del laboratorio lo necesitan) y guardar `Pradera.unity`. Commitear
>    escena, `Art/Generated` y `Data/MapBaseline.json`.
> 3. EditMode, Play Smoke (líneas «puente25» y «lab25»), smoke de espectador y builds de **Quest, PC, WebGL y bots del mismo commit**.
>    Resultados en `RESULTADOS_PC1.md`.
> 4. Qué probar:
>    - **Espejo de planta baja (espejo25):** al apuntarlo con el rayo, solo se contornea el marco y el pie; el reflejo y el jugador se siguen viendo.
>    - **Brazos y manos en VR (brazos25):** frente al espejo, brazos estirados con las palmas arriba: el antebrazo llega a la mano sin hueco,
>      el brazo extendido y el codo abajo y afuera; manos arriba, el codo al costado; girar la muñeca y la manga acompaña. Las manos del
>      avatar (en el espejo y vistas por otro jugador) del tamaño del cuerpo. Ver `brazos25.md`.
>    - **Puente del arroyo (puente25):** nunca toca el agua, se mece poco y suave, y se cruza caminando normal en PC y en VR.
>    - **Brushbuddy (brushbuddy23):** caminando en 4 y en 2 patas y la transición, quieto mirándote (se para), el «no», agarrado (se apoya en el
>      piso). Las patitas delanteras pegadas al cuerpo siempre; parado en 2 patas no atraviesa nada.
>    - **Laboratorio (lab25):** el papel de prueba arranca acostado en el piso, cara al cielo, de 0,55 m. Mirar si el fueguito lanzado desde el
>      papel en el piso prende el pasto.
>
> ## **BUILD INTERMEDIA 10 (tandas 23 a 25), `f4de5682` o más nuevo**
>
> La PC2 llevó a `main` todo lo de las tandas 24 y 25 desde el último Build de la PC1 (`2a36d5e5`, tanda 23):
> cinturon24 + paneles24, tooltips/libros24/atriles24/luz24, atriles24b, pisos24 + textos24, estandares24-mapa, avisos25, ui25-grimorio,
> ui25-vr, ui25-textos, atriles25 + atriles25b (catálogo de atriles estándar) y barras25 (barra de herramientas de PC).
> En la PC2: compilado fuera de Unity y EditMode completo **1953/1953** después de cada commit. Sin Play ni Build.
> Faltan y van en una intermedia 11: el ajuste final de **Brushbuddy** (brushbuddy23), el **espejo** de planta baja (espejo25) y los
> **brazos y manos del avatar** en VR (brazos25).
>
> 1. `git fetch` y llevar la copia a `origin/main`.
> 2. Menú **`SpellSimulator/VFX/Setup Luz (motas cálidas)`** (luz24; escribe `Light.asset` y los materiales de las motas).
> 3. **`MapBuilder.Build()` y `SpellSimulator > Map > Apply Lighting`**, y guardar `Pradera.unity`. Commitear la escena, `Art/Generated`,
>    `Materials/LanternGlass.mat` y `Data/MapBaseline.json`.
> 4. **EditMode completo**, **Play Smoke** y **smoke de espectador**. Después, las builds de **Quest, PC, WebGL y bots, todas del mismo commit**.
> 5. **Anotar los resultados en `RESULTADOS_PC1.md`** (faltan desde las builds 2-4): tests, smoke, qué se probó y qué falló.
> 6. Qué probar (el detalle, en cada `Logs/tanda/<tanda>.md`):
>    - **Atriles (atriles25):** el catálogo estándar en todo el mapa (`atriles25_catalogo.png`): caballetes de la familia en 5 colores, el
>      exterior de tutorial, el atril de libro más alto y sin palo, el ancho y el gigante. Todos se mueven salvo los de tutorial y los de libro.
>      La **hoja L solo entra en el ancho y en el gigante**. Smoke: líneas «atriles25», «atriles inclinados», «lienzos A».
>    - **Barra de herramientas de PC (barras25):** con dos manos ocupadas, una sola tarjeta con las dos lado a lado. La barra centrada en
>      la mano derecha. En 21:9 la interfaz no crece (escala por alto).
>    - **Interfaces VR (ui25-vr, ui25-grimorio, ui25-textos, avisos25):** el stick pasa hojas del grimorio y del lector; botones del grimorio
>      por toque; renombrar hechizos en VR; fundido al desmayarse; avisos de arriba a la derecha legibles en Quest (negrita); textos sin
>      teclas de PC dentro de VR; con manos rastreadas, un solo juego de gestos (el del reloj).
>    - **Torre (pisos24, luz24, cinturon24, paneles24, libros24):** pisos despejados, sogas en círculo, faroles de cristal que no se apagan y
>      se llenan de luz, plantilla de Tierra, puerta trabada que se abre de un piedrazo, motas de luz, soltar cerca de una funda libre guarda
>      la herramienta, menús delante de la pared, tooltips VR que cubren su texto, hojear con el Gatillo de arriba.
>    - **Manos espejadas en PC:** comprobar que no salen invertidas.
>
> ## **BUILD INTERMEDIA 9 (tanda 22)**
>
> La PC2 llevó a `main`, además de lo de la tanda 22 que ya estaba (espejo22 `5ef8c877`, farol22 `f3cd3057`, banderas22 `bb5dc135`,
> destruible22 `565d2743`, casitas22 `52878289` + `2e79e15e`, multiplayer22 `e629e340`), cinco commits nuevos, uno por tanda: controles22
> (`8b2bce5b`), cinturon22 (`174e02ab`), cinturon22-recuperar (`49bcad8c`), laboratorio22 L22a (`877d19cc`) y pisos22 piso 1 (`f066a42e`).
> La L22b (rediseño de botones) no entró: espera el sí. En la PC2: índice exportado y compilado fuera de Unity después de cada commit
> (Runtime, Editor y Tests.EditMode OK), Refresh sin errores y EditMode completo **1803/1803**. Sin Play ni Build.
> La intermedia 8 ya se construyó (`d9610dab`); lo que no se probó de ella sigue en el punto 216.
>
> 1. `git fetch` y llevar la copia a `origin/main`.
> 2. **Primero `MapBuilder.Build()` y `SpellSimulator > Map > Apply Lighting`**, y guardar `Pradera.unity`: los necesitan el piso 1 nuevo
>    (pisos22), los botones del laboratorio (L22a), el farol de la terraza (farol22), las casitas (casitas22) y el espejo. Commitear la escena,
>    `Art/Generated` y `Data/MapBaseline.json`.
> 3. Después: **EditMode completo**, **Play Smoke** y las builds de **Quest, PC, WebGL y bots, todas del mismo commit**.
> 4. Qué probar:
>    - **Herramientas pegadas al grip (controles22):** la pluma, la goma o el pincel tomados con el Agarre quedan en la mano sin mantenerlo;
>      **otro toque la suelta**: junto a la cintura vuelve a su funda; lejos cae **lenta** (~1 m/s), deja motas doradas y, quieta, late 6 s
>      con un **brillo** que se ve a través de lo que la tape. Al volver a agarrarla el brillo se apaga. Con manos rastreadas, como antes.
>    - **Cinturón (cinturon22 y -recuperar):** cada funda llena muestra el **modelo 3D** del objeto acostado sobre la etiqueta; el de la mano,
>      la miniatura apagada. Con la mano libre, un agarre en una **funda vacía recupera** la última herramienta soltada (aviso «La herramienta
>      que soltaste volvió a su funda»). Capturas: menú «Capturas del cinturón VR (cinturon22)».
>    - **Botones del laboratorio (L22a):** levantados sobre la madera (marco dorado a la vista), sin titilar, el número **legible** también
>      apretado o elegido, y la marca de «elegido» visible. Smoke «laboratorio 22 (L22a)». Capturas `lab22a_*` (ver `Logs/tanda/laboratorio22.md`).
>    - **Piso 1 nuevo (pisos22):** la **estación 1 frente a la escalera**, las 7 estaciones por la baranda, las **cuerdas** bajas que caen al
>      terminar cada estación, el **farol prendido en la siguiente** (aviso «Te salteaste el paso N» si te adelantás) y la **cortina de salida**
>      que se abre al lanzar el hechizo 7. Sin candado, sin carteles Ink/Book/Cloth ni tomo de la tierra.
>    - **Lo demás de la tanda 22:** el **farol de la terraza eliminado** (brilla el marco del cartel), el **espejo** a la altura nueva, las
>      **casitas** detrás de la torre (captura), las **banderas** (la sombra sigue la tela), **«Mundo destruible»** en Ajustes y al crear la sala,
>      y el **multijugador**: tinta en superficies compartida y el avatar con torso y brazos. Procedimiento con bots en `Logs/tanda/multiplayer22.md`.
>    - **Piso 2 nuevo y estación 1 frente a la escalera (pisos22 v2, `26491736`):** el piso 2 sobre la baranda, en el orden del camino, y la
>      estación 1 de los dos pisos frente al pie de la escalera. Entra en el `MapBuilder.Build()` del paso 2.
>    - **Lentes de tinta (lentes22, `e4aafd92`):** con las lentes puestas, una **placa al costado de cada lienzo leído** (estado del sello,
>      sigilo y %, elemento, signos, forma, potencia y «→ qué sale») y otra **encima del objeto mirado** (masa, si arde, mojado, se puede
>      escribir, tintero…). La etiqueta del atril se apaga y la de cada caja suma su masa. Sacarse las lentes: no queda ninguna placa.
>      Profiler sin GC Alloc por cuadro. Capturas `Docs/Capturas/lab/lentes22_lienzo.png` y `lentes22_objeto.png` (ver `Logs/tanda/lentes22.md`).
>    - **Brushbuddy (brushbuddy22, `5f4e8ad7`):** el **«no» sale desde las patitas** (al alegrarse solo se menea la cola; mojado dice que no
>      con la cabecita); **parado mira al frente** con el **sombrero en la punta** de la cabeza; **agarrado, al bajar la mano se apoya en el
>      piso** (se dobla y acuesta la cola) sin atravesarlo. Si se dobla para el lado feo, invertir `flat` en `FoldOnFloor`; si parado mira
>      abajo, ajustar `BrushbuddyPoseMath.HeadLevel` (KI-160).

> ## **BUILD INTERMEDIA 7** (sigue pendiente si no se hizo; el Build de la 8 lo incluye)
>
> Suma **laboratorio20 L20d** (`46f57140`) a lo de la 6, que sigue igual abajo: un atril a la izquierda del arco con el botón «Grimorio»,
> que acopla el grimorio del jugador abierto en Glifos, y «Probar» en la página de cada glifo, que lo pone en el sello del banco. En la PC2:
> export de HEAD compilado fuera de Unity (Runtime, Editor y Tests.EditMode OK), Refresh sin errores y EditMode `LabL20dTests`,
> `LabL20cTests` y `Grimoire*`: **31/31**. Sin Play ni Build. Detalle en el punto 215 y en `pc1/tandas/laboratorio20.md` (sección L20d).
>
> La PC2 instaló en `pc2` y llevó a `main` 11 dueños, un commit cada uno: esc20 (`9bf8dea1`, más `0875ed53`, que le da margen de float a su
> test), espejo20 (`d58d96c9`), flotar20 (`1ba5e301`), brushbuddy-no20 (`bb7a6f7f`), lienzos20 (`51a62594`), laboratorio20 L20a
> (`94bbd6e4`), mapa-nexo20 (`026a4237`), laboratorio20 L20b (`9ca9bd8e`), audio20 (`01f8a90a`, con `AudioLibrary.asset` rearmado por
> `aplicar-audio.cs` en la PC2: 64 cues, 0 sin clips), piso-dibujo20 (`c31d6c91`) y laboratorio20 L20c (`7b0e1021`). Ninguno se saltó ni se
> revirtió. En la PC2: export de HEAD compilado fuera de Unity (Runtime, Editor y Tests.EditMode OK), Refresh sin errores en consola y
> EditMode filtrado a las clases de las tandas: **83/83**. Sin Play ni Build. Detalle en «Build intermedia 6», puntos 196 a 214, y en
> `pc1/tandas/*20.md`.
>
> 1. `git fetch` y llevar la copia a `origin/main`.
> 2. **`MapBuilder.Build()`** y guardar `Pradera.unity`, si todavía no se corrió: lo pide plumas19 (intermedia 5) y ahora también
>    laboratorio20 (L20a, L20b, L20c y L20d), mapa-nexo20 y piso-dibujo20. Después `SpellSimulator > Map > Apply Lighting` y guardar. Commitear lo
>    regenerado, incluido `Data/MapBaseline.json` (mapa-nexo20 suma 3 tableros).
> 3. **Build de Quest y de PC** (y WebGL y Bot si se usan), **todas del mismo commit**.
> 4. Qué probar:
>    - **Esc repetido** (PC): abre la pausa, la cámara viaja a la torre una sola vez; Esc durante el viaje no hace nada; muchos Esc seguidos
>      no dejan la cámara en bucle.
>    - **El menú del espejo se cierra:** E otra vez sobre el espejo, Esc, B en VR (la herramienta sigue en la mano) y alejarse unos 2 m.
>    - **Lo que flota, más vivo:** empujarlo, tirarle una caja o soplarlo: se corre, se inclina y vuelve, sin quedar bamboleando.
>    - **El «no» de Brushbuddy** al mojarlo: giran el cuello y la cabeza, la cola y el lomo quedan quietos.
>    - **Lienzos:** en PC una hoja en la mano se aleja (rueda) y rota (clic derecho + mouse); en VR se aleja con el stick y queda fija en el
>      lugar (B mantenido). Volver a la mano acercándola del todo.
>    - **Audio:** desde `10a653ff` los sonidos ya no son punteros LFS: confirmar en una copia limpia (clon nuevo) que el juego suena. Con
>      audio20: suenan los 3 OST en playlist (intro y después 2 y 3), la música baja en la pausa, los sliders cambian también los loops que
>      ya suenan (fuego, cascada) y suenan los sonidos nuevos: puertas (abrir, cerrar, trabada), portales, romper, salto y aterrizaje,
>      daño, Brushbuddy, palancas, tinta agotada. **Los clips se eligieron por nombre: hay que escucharlos.**
>    - **Laboratorio:** todo en un arco al frente, nada a la espalda y sin el foco que encandilaba (L20a); los − / + con su barra, la
>      selección clara (tecla hundida, marco y tilde), los textos grandes y el LANZAR rojo que late con su leyenda (L20b); el tablero «Así
>      queda tu sello» con la guía ①②③ y, en el campo, la flecha del viento y el aro del fuego (L20c). Capturas `lab20a_*`, `lab20b_*` y
>      `lab20c_*` (RunCommand en `pc1/tandas/laboratorio20.md`): mirar que ningún texto quede cortado.
>    - **Laboratorio L20d:** el atril a la izquierda del arco con el grimorio acoplado (botón «Grimorio»): que el libro apoye en el
>      tablero sin atravesarlo y que **se lea bien desde el puesto, a 1,25 m**; el botón «Probar» en la página de un glifo (no pisa
>      «Índice») pone ese glifo en el sello. Capturas `lab20d_*`, una con el grimorio acoplado (`LabGrimoireLectern.Current.OpenBook()`).
>    - **Mapa:** el mapa ilustrado con los sigilos de los portales y los 3 tableros nuevos (salida de la torre, lago y Archivo), cada uno con
>      su «Estás aquí». Capturas con `pc1/scripts/mapa-nexo20__MapaNexo.RunCommand.cs`.
>    - **Piso de dibujo:** la mesa larga frente a la escalera, los atriles a 45° con sus carteles en orden (1 a 6), la piedra que cae al
>      pedestal, la puerta trabada con candado que solo abre la piedra tirada (Q) y el cartel de la planta baja.
>    - Lo de las **intermedias 4 y 5** (abajo) sigue pendiente si no se probó.

> ## **BUILD INTERMEDIA 5** (sigue pendiente si no se hizo)
>
> La PC2 instaló en `pc2` y llevó a `main` **plumas19** (`4b2ec91b`, pedido de Tamara con los renders v2 aprobados): los cinco grosores
> (pluma fina, lápiz, pincel, pincel plano y brocha) pasan a ser cinco plumas de mojar (`SM_Pluma_Fina`, `_Media`, `_Gruesa`,
> `_Cincel`, `_Cartel`) con un tubito de tinta que se vacía. Cambia `ToolModels` y una línea de `MapRestocker`, así que **hace falta
> regenerar el mapa**. En la PC2: export de HEAD compilado fuera de Unity (Runtime, Editor y Tests.EditMode OK), Refresh sin errores en
> consola y EditMode `BrushRulesTests` + `InkGaugeMathTests`: **10/10**. Sin Play ni Build. Detalle en «Build intermedia 5», puntos 190 a 195,
> y en `pc1/tandas/plumas19.md`.
>
> 1. `git fetch` y llevar la copia a `origin/main`.
> 2. **`MapBuilder.Build()`** y guardar `Pradera.unity`: las plumas cambian los modelos de las herramientas y las plantillas del Restocker.
> 3. `SpellSimulator > Map > Apply Lighting` y guardar. Commitear lo regenerado (punto 190).
> 4. **Build de Quest y de PC** (y WebGL y Bot si se usan), **todas del mismo commit** (sigue valiendo el aviso de red de la intermedia 4).
> 5. Qué probar (puntos 191 a 195):
>    - **En la mano:** las cinco plumas se ven bien y se distinguen; la pose y el agarre no cambian.
>    - **En el cinturón:** entran igual y la pluma de ave de las gruesas no molesta.
>    - **El tubito de tinta:** dibujar hasta gastar: la columna baja y, al recargar (R), vuelve a subir con el color de la tinta cargada.
>    - **La punta, el rayo y el trazo:** el trazo sale de la punta del plumín y el rayo sale por la punta como antes, en PC y en VR.
>    - Lo de la **intermedia 4** (abajo) sigue pendiente si no se probó.

> ## **BUILD INTERMEDIA 4** (sigue pendiente si no se hizo)
>
> La PC2 instaló en `pc2` y llevó a `main` 4 dueños, un commit cada uno: post-vr19 (`515f0ca3`, con los cambios de `Mobile_Renderer` y
> `Mobile_RPAsset` que hace su menú *Post VR*, corrido una vez por MCP), opt-faseB-cpu (`e5fe5073`), opt-faseB-red2 (`375f13c3`) y
> opt-faseB-fisica2 (`fe873039`, con la matriz de `DynamicsManager.asset` que guarda «Aplicar ajustes de física», corrido una vez por
> MCP). Ninguno se saltó ni se revirtió. Detalle y chequeos en «Build intermedia 4», puntos 173 a 189. En la PC2: export de HEAD compilado fuera
> de Unity (Runtime, Editor y Tests.EditMode OK) después de cada dueño, Refresh sin errores en consola (31 shaders, ninguno con error) y
> EditMode filtrado a las clases de las tandas más reconocimiento (SealFixture, UserCase, Stamp, SealReadStamp, Pose, ModelTemplate,
> BackgroundSealRead, NetPoses): **108/108**; con opt-faseB-fisica2, `OptFisicaTests` y una segunda pasada: **26/26**.
>
> **⚠️ TODAS LAS BUILDS (PC, Quest, WebGL y Bot) TIENEN QUE SALIR DEL MISMO COMMIT.** opt-faseB-red2 cambia los `NetworkVariable` de
> `NetPlayer`: una build con este main y una vieja no pueden jugar juntas (Netcode falla al conectar). Rearmar también `Builds/Bot` antes de
> `HarnessBots` (KI-238).
>
> 1. `git fetch` y llevar la copia a `origin/main`.
> 2. **El Build y el Apply Lighting de la intermedia 2 ya están en main** (`a420f774`, de la PC1): no hace falta repetirlos. Si en una
>    copia vieja no estuvieran, `MapBuilder.Build()` y después `SpellSimulator > Map > Apply Lighting` (punto 149). Las tandas de las
>    intermedias 3 y 4 **no piden Build del mapa**. Si no se hizo lo de opt-faseB-fisica de la intermedia 3 (`PhysicsSettingsSetup` en
>    `ProjectSettings`), commitearlo. No hace falta volver a correr *Post VR*: es idempotente y su resultado ya está commiteado.
> 3. **Build de Quest y de PC** (y WebGL y Bot si se usan) **del mismo commit**.
> 4. Qué probar:
>    - **Post-proceso en VR** (post-vr19): en el Quest, en Medio y Alto hay AO (contacto oscuro en esquinas y bajo los objetos, sin halo en
>      los bordes de las manos); en Bajo no. El bloom se ve igual que en PC (mismo umbral adaptativo y tonemapping), no solo un cambio de
>      color. Mirar que la UI en el mundo no brille de más en zonas oscuras.
>    - **Sombras que no dependen de hacia dónde se mira** (post-vr19, bias 0,5/0,5 en Quest y WebGL): patas, postes y piernas con sombra
>      de contacto de espaldas al sol igual que de frente; mirar que no aparezca acné en las laderas.
>    - **Reconocer un sello no traba el cuadro** (opt-faseB-cpu): cerrar un anillo (fuego, compuesto y uno chico); en el Profiler, sin el
>      pico de `SealReader` (antes 74–418 ms) y con el log `[Reconocimiento] lectura en segundo plano: …`.
>    - **Menos tirones con muchos efectos** (opt-faseB-cpu): incendio grande en Pradera, lluvia de hechizos; en VR no más de 4 activos; el
>      primer hechizo de cada elemento sin tirón (precalentado de shaders).
>    - **Remotos** (opt-faseB-red2, dos equipos): cabeza, manos y cuerpo del otro fluidos y alineados al caminar; ver el punto 183.
>    - **Escombros** (opt-faseB-fisica2): romper una mesa o un muro y caminar entre los escombros sin trabarse ni ser empujado; el agua
>      (charcos, rayos, lluvia) y las partículas de los hechizos siguen tocando y rebotando en el jugador.
>    - **GPU con OVR Metrics** en el Quest, en Bajo, Medio y Alto (72 Hz = 13,9 ms). Si Medio no llega en Quest 2:
>      `VrPostPolicy.AmbientOcclusionMinPost = PostHigh` (AO solo en Alto).
>    - **Si no se probaron las intermedias 2 y 3:** puntos 154 a 159 y 164 a 171.


> **Respuesta a `PARA_PC2.md` §1 (física del smoke), 2026-12-08:** ya está arreglado en la **tanda 9** (commits `15f9fcc8`, `1f50cf90` y `6826f660`,
> en main desde `989aebd7`). El smoke de `RESULTADOS_PC1.md` corrió sobre `9858da21`, que es anterior a la tanda 9.
> - **Bolos:** el murito de crush estaba sobre los bolos A y en la línea de la roca.
> - **Molino:** el reinicio no devolvía el rotor a su lugar.
> - **Vidrio:** `PlayerVitality` pisaba la protección en plena caída; ahora es un escudo aparte.
> - **Torre 2, piso 2:** el chequeo contaba también los 3 papeles flotantes del Archivo.
> - **`rune.paper`:** las 7 filas que faltaban entraron en `ChallengePrimitives`.
>
> Hay que regenerar el mapa sobre el main actual y re-correr el smoke y `LearnedSealPlanTests` (puntos 56 a 61 y 68 a 77).
> §2 (peso del APK) y §3 (marcos violeta en WebGL) están en curso en la PC2 (tanda 12).

Escrito el 2026-12-08 por la tanda 6 de la PC2. Desde ese día la PC2 (GTX 1060) **no corre `MapBuilder.Build()`, no entra en Play y no commitea
`Pradera.unity` ni `Art/Generated`**: todo eso queda acá. En la PC2 solo se instaló código, se compiló fuera de Unity y se corrió EditMode.

**Scripts:** `Logs/` no está en git. Los RunCommand que piden las tandas están copiados en `Docs/handoff_pc2/pc1/scripts/` con el nombre
`<tanda>__<archivo>` (por ejemplo, `Logs/tanda/arte-mapa5/capturas.RunCommand.cs` → `pc1/scripts/arte-mapa5__capturas.RunCommand.cs`).
Los .md de cada tanda, con el detalle, están en `Docs/handoff_pc2/pc1/tandas/`. Se pegan como `Code` de `Unity_RunCommand`.

Estado al salir de la PC2 (pc2 = `HEAD` del push de la tanda 6): compila limpio fuera de Unity (export de HEAD) y EditMode 1341/1343. Uno de los
dos fallos ya se arregló (`PieceOverlapTests`: modelos5 dejó las cajas sin piezas encimadas, se ajustó el test). Sigue fallando
**`AmbientFloatMathTests.Step_IgualConCuadrosLargos_YConTope`** (espera 2,056 ± 0,02, da 2,005). Es de ambiente6, y la tanda 6 no lo toca: pasárselo a ambiente.

## 1. Regenerar el mapa (una vez)

1. `MapBuilder.Build()` y guardar `Pradera.unity`.
2. `SpellSimulator > Map > Apply Lighting` y guardar (lo piden ambiente4 y arte-mapa6 para `_CloudBand`; `Build()` ya llama a `SetupLighting`,
   pero arte-mapa6 lo pide explícito).
3. `AudioSetup.BuildLibrary()`: ya está hecho (`cd0566c8` trae `AudioLibrary.asset` con `ui_hover`/`ui_back`). Correrlo solo si falla
   «estetica 8» del smoke.

Del log del Build, anotar:
- «[Viento] jardín de viento armado.», sin «queda sin WindCatcher» (fisica9);
- los tris de árboles y cuántos CC0 (arte-mapa5).

## 2. Harness general (una vez)

1. `HarnessTestRunner.RunEditMode()`: tiene que dar todo verde salvo, quizás, el de ambiente6 de arriba.
2. `HarnessPlaySmoke.Run()`. Líneas nuevas que tienen que salir en verde:
   - controles VR (manos3, hud-ui3);
   - la mira de Lucio (sprite `crosshair2_idle`; mira-lucio);
   - `CheckMirror` (espejo);
   - «ambiente vivo», con telas y papeles 2 + 3 del Archivo (ambiente5/6);
   - traza unificada: N lienzos con el color de su sigilo y M hojitas, ninguno «sin color de la paleta» (info4);
   - estetica 5 a 8 (menu-estetica);
   - KI-204 jardín de viento (catchers ≥ 25) y los bolos (fisica9);
   - vidrio de la terraza: encontrado, piedra rompe, cayó > 3 m, vuelve (fisica10);
   - barquitos, aro, molino, campana y faroles fijos (fisica-t3fix2);
   - tutorial: la barrera encierra la torre y la palanca saltea (altura5);
   - laboratorio v7 (N botones por toque, ▶ sube el viento), laboratorio v2 21/21 y laboratorio (B8) sin el overlay v5 (laboratorio_e3, lab-b8);
   - HUD de PC (R4): jerarquía, pistas de la mira en pergamino y sin frasco «x0» sin cartuchos (hud-r4);
   - suelo blando: el golpe hunde un cráter (baja > 0,4 m), camino y torre no se hunden y el reinicio aplana (fisica-suelo1).

## 3. Chequeos puntuales y capturas, por tanda

Una corrida de cada cosa. «(ed.)» = en edición, sin Play. «(Play)» = en Play, en la Pradera, modo Libre.

### Tanda 5 (commits `c3732994..cd0566c8`)

1. **hud-ui2:** (Play) `hud-ui2__HudChuleta.RunCommand.cs`, Title «HUD chuleta». Log `[HudChuleta] … listo` con `tracker=True`, `contador=OK`,
   etiquetas de la barra en español y `pistasDespues` sin `Clic`.
2. **manos2:** (ed.) `manos2__ManosPalma.RunCommand.cs`. De frente: palma < 10° y nudillos < 20° en las dos manos; palma a la cara: barra = SÍ.
   Capturas `Docs/Capturas/manos/manos2_mandos_de_frente.png` y `manos2_palma_a_la_cara.png`. Smoke `HarnessVrHands` sin FAIL nuevo.
3. **manos3, hud-ui3, manos4, hud-ui4:** solo EditMode y smoke (arriba). El resto es en el visor (ver «Qué probar» de cada .md).
4. **manos5:** (ed.) `manos5__ManosPinza.RunCommand.cs`, Title «manos5 pinza»: pinza < 0,5 cm, «dedos en pinza: OK». Capturas
   `Docs/Capturas/manos/manos5_pinza_mandos_costado.png` y `manos5_pinza_mandos_jugador.png`.
5. **mira-lucio:** (Play) `mira-lucio__CapturasMira.RunCommand.cs` → `Docs/Capturas/hud/mira_despues_{idle,caja}.png` (el «antes» ya no se
   puede sacar).
6. **espejo:** (Play, después del smoke) `espejo__Espejo.RunCommand.cs` (~4 s). Log `[Espejo] cerca=Near(…) lejos=Mid(…) costado=Near(…)
   espaldas=False`. Capturas `Docs/Capturas/espejo_{cerca,lejos,costado}.png`.
7. **ambiente5:** (Play) `ambiente5__capturas-telas.cs` → `Logs/ambiente5/telas/despues_*`: de costado, el emblema y las franjas pegados a la
   tela. Las cajas con sombra (pasos 6 del .md) solo si Tamara da el OK.
8. **ambiente6:** (Play) `ambiente6__capturas-viento-papeles.cs` tres veces → `despues_*`: el del bazar se corre y vuelve; el del Archivo se
   suelta («(suelto, v …)»). A mano: agarrar un papel del Archivo, soltarlo y reiniciar (vuelve a flotar).
9. **ambiente7:** (ed.) `ambiente7__capturas.cs` → `Logs/ambiente7/despues_*`: cajas sin parches oscuros, estandarte pegado a la tela, log
   `Tower/TowerBanner_0`.
10. **info3:** (Play) piso 1 de la torre: brillan tintero y pluma del pedestal 1 → los 3 calcos → el papel de borrar. Piso 2: `Exercise_Pin_Frame`
    y las tres `Throw_Box_*`.
11. **info4:** (ed.) leer el `clearColor` del `DrawingCanvas` de `PaperCanvas` y compararlo con `TraceGuidePalette.Paper` (paso 2 del .md).
    Después del Build: cada `TutStation_*` de zona con `SealPlaque` a la izquierda del caballete. (Play) Capturas en `Docs/Capturas/informacion/`:
    `traza_archivo`, `traza_zona_hojita`, `traza_zona_cerca`, `traza_torre_calco`, `traza_torre_puerta`, `traza_tinta_encima` y `traza_puntitos`.
12. **info5 / info6:** (Play) Esc → Controles y ayuda → VR: las filas nuevas sin cortes feos y el bloque «Con las manos» con scroll.
    Capturas `Docs/Capturas/informacion/controles_vr_manos3.png` y `controles_vr_manos4.png`.
13. **menu-estetica:** (Play, con el menú) el snippet del paso 5 del .md → `Docs/Capturas/menu_estetica_{antes,despues,tinta}_pc.png`.
14. **fisica9:** (Play) capturas en el campo de viento: `viento_jardin_brisa.png` (sin hechizo) y `viento_jardin_rafaga.png` (ráfaga del atril).
    Parte 2 (bolos): los chequeos de su sección en el .md.
15. **verbos1:** `HarnessTutorials.Run("tower.stone", true)` o `HarnessSpellTest` «piedra+crush»: la piedra de la puerta se sigue rompiendo.
    Si arte-mapa4b la sacó, alcanza con «tierra + crush rompe una pared» en Play.
16. **verbos2:** (Play, opcional) agua + dos columnas enfrentadas + billowing → chorro con una nube que llueve.
17. **fisica10:** la línea del smoke de arriba. A mano: tirar una piedra al disco desde la terraza con el jugador encima; caminar y saltar no
    lo rompe.
18. **arte-mapa4:** (ed.) `arte-mapa4__capturas.RunCommand.cs` con `Sufijo = "despues"` → `Docs/Capturas/arte_mapa4/`. Faroles, araña y
    banderines ≥ 2,8 m sobre la terraza. `HarnessTerraceReach` y el chequeo de altura5 en `HarnessVrTower` en PASS.
19. **arte-mapa4b:** (ed.) `arte-mapa4b__capturas.RunCommand.cs`: «piedra de la puerta: no está (OK)» y «vértices delante de la luna: 0».
    Capturas `Docs/Capturas/arte_mapa4b/espejo_frente.png` y `muro_234_sin_piedra.png`.
20. **arte-mapa5:** (ed.) `arte-mapa5__capturas.RunCommand.cs` → 5 capturas en `Docs/Capturas/arte_mapa5/` (atalaya, menhires_runas,
    santuario_columna, arbol_cc0_comun, arbol_cc0_retorcido). Las copas CC0 tienen que salir verdes, no marrones.
21. **arte-mapa6:** (ed.) `arte-mapa6__capturas.RunCommand.cs`: luna ~0,76 × 1,76 m con el borde a ~0,15 m, lugar libre ≥ 2 m → captura
    `Docs/Capturas/arte_mapa6/espejo_cuerpo_entero.png`. Después de Apply Lighting: `Sky.mat` `_CloudBand` ≈ (0,38; 0,74; 0,30; 0,56) y 1 captura
    desde el punto de aparición mirando al norte a 1,7 m (copas de nubes sobre las crestas). En el Quest: girar la cabeza mirando una montaña,
    sin que cambie el color ni la niebla.
22. **altura5:** EditMode `TerraceCenterTests|TerraceRulesTests|TerraceCardTests|TowerWallSolidTests|VrRigMathTests`; `HarnessVrTower` «terraza:
    paso al centro de cristal cerrado al empezar, se abre al agacharse y saltar»; `HarnessTerraceReach` en PASS. Captura opcional desde (r 6; 285°).
23. **laboratorio_e3:** (ed.) el RunCommand de capturas que está escrito en el paso 4 de su .md.
24. **modelos4:** (ed.) `modelos4__captura_cajas.cs` y `modelos4__captura_atriles.cs` con `cual = "despues"`, y `modelos4__captura_huevos.cs`
    → `Docs/Capturas/easter_eggs_cabana_norte.png` (4 con Movable/Respawnable True).
25. **fisica-t3fix2:** la línea del smoke de arriba (barquitos < 30°, aro «pasadas 1», molino > 1, faroles fijos).

### Tanda 6 (esta)

26. **manos6 / manos7 / manos8:** solo EditMode (`HandGraspTuningTests`, `HandPushTests`, `HandShakeTests`, ya en verde en la PC2). El resto
    es en el visor, modo manos (ver «Qué probar» de cada .md): pellizcar el lápiz, agarrar de la mesa a medio cerrar, pellizcar en el cinturón,
    empujar/traer lo que flota y sacudir sobre la hoja.
27. **info7:** (Play) Esc → Controles y ayuda → VR: «Pellizco», «Lo que flota» y «Sacudir la mano» debajo de «Cerrar la mano»; «Sacudir la mano»
    corta bien en 2 renglones. Captura `Docs/Capturas/informacion/controles_vr_manos7.png`.
28. **brushbuddy2:** (Play, ~3 s) `brushbuddy2__captura_chequeo.cs` y leer la consola a los ~2,5 s: `[brushbuddy2] OK: festejo alegría … susto …
    reculó … m, escucha SpellCompiled True …`. Capturas `Docs/Capturas/brushbuddy_festejo.png` y `brushbuddy_susto.png`.
29. **modelos5 / modelos5b:** EditMode `PieceOverlapTests` (verde en la PC2). Opcional: foto de cerca de `Crate_Tower2_A` y
    `modelos4__captura_atriles.cs` como «después».
30. **info8:** después del Build, en `Struct_EarthWorkshop`: `Tut_Earth_CrushRock` apoyada en el piso, `Tut_Earth_CrushWall` entre la caja C y
    el cartel 4, y los atriles `TutStation_earth.pulverize` y `TutStation_earth.crush` con su hojita. Capturas en `Docs/Capturas/informacion/`:
    `romper_roca_{antes,despues}.png`, `romper_murito_{antes,despues}.png` y `romper_cartel.png`.
31. **hud-r4:** (Play) `hud-r4__CapturasR4.RunCommand.cs` → `Docs/Capturas/hud/r4_despues_{vacio,pluma}.png` (el «antes» ya no se puede sacar).
32. **lab-b8:** solo la línea del smoke (el Build saca el objeto «LabOverlay» de la escena). Sin capturas.
33. **fisica-suelo1:** (Play) `fisica-suelo1__capturas-play.cs` → `Docs/Capturas/fisicas_suelo1_{cerca,lejos}.png` (deja 2 cráteres y aplana).
    Si el smoke da «hunde False» en el pasto abierto, avisar a física: algo del mapa quedó a menos de 1,4 m de (29,75; −42,75).

### Tanda 7 (bugs de la prueba en Quest del 8/12; commits `36c11e99..478e70d5`)

En la PC2: export limpio de HEAD compilado fuera de Unity (Runtime, Editor y Tests.EditMode OK) y EditMode filtrado a los tests de la tanda
36/36 en verde (`StampAimMathTests`, `VrSleeveTests`, `VrFloatingHandsTests`, `VrPanelStyleTests`, `SkyLayoutMathTests`, `AmbientTileMathTests`,
`NetAvatarLookTests`, `NetRoomPickTests`, `QuestKeyboardManifestTests`, `NetBodyMathTests`, `NetSpawnTests`). Los .md están en `pc1/tandas/`.

34. **Builds del mismo commit:** el APK, la build de PC y la de WebGL tienen que salir **del mismo commit** (multiplayer2 cambia la variable de
    red del avatar y el manifest del teclado solo está en el APK). Si no, Netcode rechaza la conexión.
35. **Apply Lighting (arte-mapa6c):** `SpellSimulator > Map > Apply Lighting` (o el Build, que lo llama) para reescribir `_CloudBand` en
    `Assets/_Project/Materials/Sky.mat`; tiene que dar ≈ (0,38; 0,74; 0,30; 0,56) si las montañas no cambiaron. **Commitear `Sky.mat`** (en la
    PC2 se commiteó solo el código). Captura desde el punto de aparición mirando al norte a 1,7 m (copas de nubes asomando sobre las crestas) y, si
    sobra tiempo, desde la terraza de la torre.
36. **Espejo de cuerpo entero (arte-mapa6, `22055ffb`):** necesita el Build. Después, `arte-mapa6__capturas.RunCommand.cs`: luna ~0,76 × 1,76 m
    con el borde de abajo a ~0,15 m, lugar libre delante ≥ 2 m a 0,3/1,0/1,6 m, y la captura `Docs/Capturas/arte_mapa6/espejo_cuerpo_entero.png`.
37. **sellos-vr:** smoke sin fallos nuevos (en PC el sello no cambia). En el Quest: cargar un sello desde el botón de la página y con el
    secundario apuntando al libro; estampar con el gatillo sobre un papel (donde toca el rayo) y sobre una pared o caja (calcomanía); con manos,
    estampar con el pellizco.
38. **manos9b:** en el visor, mirar las muñecas: manga de tela clara que se abre hacia el codo, con el borde enrollado; ya no un cilindro azul.
39. **hud-ui5:** (Play de PC, modo Libre) `hud-ui5__CapturasHud5.RunCommand.cs` → `Docs/Capturas/hud/hud5_despues_carteles_vr.png` (el
    «antes» ya no se puede sacar: el código está instalado). En el Quest: X sin herramienta → cartelito en pergamino de aviso.
40. **arte-mapa6b:** en el Quest, en la pradera, girar la cabeza despacio mirando una montaña: su color y su niebla no cambian.
41. **multiplayer2:** teclado (APK: apuntar al campo «Tu nombre» abre el teclado del Quest; opcional `aapt dump badging <apk> | findstr
    overlay_keyboard`; el log del build dice `[Quest] Manifest: teclado del sistema habilitado`); buscador (PC crea la sala, el otro equipo la ve
    como «Sala de <nombre> · 1/4» y entra tocándola; con el código vacío «Unirse» no entra a nada; captura de la hoja con una sala listada);
    avatar (cada uno ve al otro con su aspecto del vestidor y lo ve cambiar; captura del avatar remoto); WebGL con F12 abierto: copiar
    `[Net] desconexión ...`, `Receive queue is full` y errores, más `adb logcat -s Unity` del Quest anfitrión. Checklist en
    `PRUEBA_QUEST_SIGUIENTE.md` (bloque Multijugador).
42. **Pendiente de revisar:** `AmbientFloatMathTests.Step_IgualConCuadrosLargos_YConTope` sigue fallando (espera 2,056, da 2,005; de
    ambiente6). La tanda 7 no lo toca.

### Tanda 8a (commits `33cf2b26..b176e82d`; .md en `pc1/tandas/`)

43. **ambiente8:** EditMode `AmbientFloatMathTests`: 5 verdes (cierra el punto 42: el test comparaba 1 s contra 0,6 s; ahora son 10 cuadros
    de 0,1 s). En la PC2 ya dio verde.
44. **lab-smoke8 (KI-214 del laboratorio):** después del Build, en `HarnessPlaySmoke`: «laboratorio v7: … N botones por toque (N ≥ 40) y ▶ por
    toque sube el viento (True)», «laboratorio v2: 21/21 controles enlazados» y «laboratorio (B8): sin el overlay v5 en la escena» en verde. No
    tiene que aparecer ninguna línea «laboratorio v6» ni «perilla con la muñeca» (si aparecen, se está corriendo un commit sin 1327e34d).
45. **fisica-suelo2, consola del shader:** al abrir el proyecto, mirar la consola por errores de `StylizedLit.shader` (la PC2 no lo compila
    fuera de Unity; en el Editor de la PC2 importó con 0 mensajes, pero las variantes de Quest no se probaron). Si todo se ve rosa: volver
    solo el shader (`git checkout <commit anterior> -- Assets/_Project/Materials/StylizedLit.shader`) y pasarle el error a física.
46. **fisica-suelo2, chequeos:** EditMode `SoftGroundMathTests` (11). En el smoke: «suelo blando» sin cambios y el nuevo «suelo blando 2:
    encuentra el suelo (True), la re-forma levanta un montículo (True, 0,00 m tras el reinicio), el pasto tiene la textura del suelo (True) y en
    un camino queda un calco (True)». A ojo (o `Logs/tanda/fisica-suelo1/capturas-play.cs`): los cráteres sin pasto flotando.
47. **Smoke completo sobre este main (una corrida):** tienen que pasar los 4 de física de KI-214 (fisica-smoke8: barquitos «se enderezan» True; aro «pasadas 1»; molino
    «giro > 1, balde > 0,3»; torre «la campana suena y los faroles colgados quedan fijos»; fallaban por correr sobre 3dd01bd6, sin fisica-t3fix2)
    y los 3 del laboratorio de KI-214 (v7, v2 21/21 y que no aparezca la perilla). El de B8 («sin el overlay v5») pasa recién
    después del `MapBuilder.Build()` del punto 1: antes del Build la escena todavía tiene `LabOverlay`.
48. **info8-suelo, el piso que se hunde:** EditMode `EarthCrushLessonTests` (3) y `LearnedSealPlanTests`. Después del Build,
    `TutStation_earth.sink` acostado en el pasto a la derecha del Taller de piedra, con su hojita. En HarnessTutorials:
    `HarnessTutorials.Run("earth.sink", true)`; se espera «el suelo bajó 0,6… m a X m delante del papel, CanDig a 1,5 m si». Si da «CanDig no»
    (camino o algo fijo cerca), pasarle la línea a info; si «CanDig si» pero no baja, falta fisica-suelo2. Capturas desde el `StandAt`:
    `Docs/Capturas/informacion/romper_suelo_antes.png` y `romper_suelo_despues.png`.
49. **multiplayer3, avatar remoto caminando (dos equipos, builds del mismo commit):** EditMode `RemoteGaitMathTests|NetAvatarLookTests|AvatarPoseMathTests`.
    Uno camina y corre en línea recta, de costado y hacia atrás; el otro ve pasos (más largos al correr), sin patinar mucho, y el cuerpo parado al
    frenar; por un portal no da un paso gigante. Brazos: en VR siguen las manitos (codos fuera del torso, sin mano doble); en PC van a las
    esferas. Capturas: el remoto caminando de perfil y el remoto en VR con un brazo arriba. Checklist en `PRUEBA_QUEST_SIGUIENTE.md`.

### Tanda 8b (destrucción de estructuras y torre; commits `bc26fd12..84d7586b`; .md en `pc1/tandas/`)

50. **Regenerar el mapa:** la torre cambia (`TowerBuilder`: `TowerWall` + `TowerShell`, batching estático en pisos, rampas, muro y terraza).
    Antes de regenerar, anotar los draw calls / batches de la torre (Stats o Frame Debugger, vista fija desde afuera, en PC y en Quest);
    después, `MapBuilder.Build()`, guardar la escena y repetir la medición. Esperado: igual o menos (+1 por la cáscara).
    Sin regenerar, fallan los chequeos de corte de la torre en el smoke (lo avisan).
51. **fisica-romper1, chequeos:** EditMode `StructureBreakMathTests` (7 tras romper2). En `HarnessPlaySmoke`, «estructuras» en verde: hueco en
    `Struct_Cabin_1`, por el piso no, otra rompible no, exhibidor entero, reinicio rearma. Si dice «puesto sin Breakable», la malla del puesto no
    es legible o tiene batching estático: anotarlo (la tienda igual anda). A mano (PC): roca de tierra contra una cabaña y contra un puesto del
    bazar → hueco y tablas; contra la torre por dentro → nada. Agarrar algo de un exhibidor después del golpe: repone igual.
52. **Puestos del bazar (limitación conocida):** el hueco se ve, pero los colliders primitivos hermanos de `Frame` siguen (se puede seguir
    chocando con el mostrador). No es un fallo; no se toca la tienda.
53. **fisica-romper2, chequeos:** EditMode `TowerShellTests` (4), `StructureBreakMathTests` (7) y `TowerWallSolidTests` (sin cambios).
    Después de regenerar, en el smoke: «torre nivel 1» (0 piezas protegidas rompibles, cajas del muro enteras, rampas con collider, piedrazo desde
    adentro no y desde afuera sí, reinicio), «Wall Breaker abre un hueco en la pared de la torre», «corte repartido en frames» (ahora con la cabaña)
    y «estructuras». `HarnessVrTower`: muro macizo y techo con colisión. A mano: roca contra la torre desde afuera → hueco con fondo oscuro y
    sillares; contra el techo → faltan tejas; crush en piso o rampa → nada; el hueco no deja ver el interior; a los 2 minutos se cierra.
    Si en Quest aparecen caras negras o parpadeo en pisos y rampas, anotarlo (se vuelve atrás solo el flag static de `PlaceSolid`).
54. **Mediciones en el Quest (y PC):** `PhysicsProbe` `[Fisica] BreakableCut` por golpe en una cabaña y en un puesto (objetivo Quest < 8 ms; si
    pasa de 10 ms, activar `DeferColliderBake` en `Breakable` y volver a medir) y contra la cáscara y el techo de la torre (objetivo < 3 ms,
    sin `ColliderAssign`). `DebrisPool.ActiveCount` máximo tras 5 golpes seguidos: en el tope (32 Quest / 64 PC). Draw calls de la torre antes
    y después: ver el punto 50.
55. **Capturas:** `Docs/Capturas/fisica/romper_cabana.png` (una cabaña rota), `romper_puesto.png` (un puesto del bazar roto) y
    `romper_torre.png` (la torre rota desde afuera, con el fondo oscuro).

### Tanda 9 (fallos de KI-216 y WebGL; commits `15f9fcc8..686b5ebd`; .md en `pc1/tandas/`)

56. **mapa-baseline, ANTES del Build:** apartar `Logs/MapBaseline.json` (moverlo a `Logs/MapBaseline.viejo.json`; ya no se usa). Si Tamara movió algo
    a mano desde el último Build y lo quiere conservar, abrir `Pradera.unity` y comprobar que `Data/MapOverrides.json` tenga esas entradas
    (este primer Build no las detecta). Después `MapBuilder.Build()`: en la consola sale «no hay linea base … al terminar la escribe» y al
    terminar existe `Assets/_Project/Data/MapBaseline.json`. **Commitear juntos** `Pradera.unity`, `Assets/_Project/Data/MapBaseline.json` y su
    `.meta` (la PC2 no lo genera). Desde ahí, cada Build commitea siempre la escena y la línea base juntas. EditMode `MapLayoutTests` (2).
    Chequeo: en la otra PC, `pull` y un Build tiene que dar «ajustes manuales detectados: 0» (o los pocos reales), nunca cientos.
57. **info-ki216:** EditMode `LearnedSealPlanTests` (3; en la PC2 dan verde). Si `EveryOfferedChallenge_KeepsItsPlan` falla por las primitivas de
    un reto, pasar la línea; si dice «reto nuevo, sumarlo a la tabla», es un reto que entró después.
58. **altura-ki216:** EditMode `HealthShieldTests|VitalityRulesTests`. En el smoke: «torre 2, piso 2: flotantes 4/4 fijados…» y «vidrio de la
    terraza: … vida 100→100, vuelve True» (después del reinicio no queda protegido). Si el piso 2 sigue fallando, pasar la línea con pila,
    cajitas y diana.
59. **fisica-ki216 (necesita el Build del punto 56):** EditMode `BowlingLaneClearTests` y `EarthCrushLessonTests`. En el smoke, los 3 chequeos
    KI-203 (bolos, sello de verdad, atriles) y «KI-204: el molino… el reinicio lo baja». `HarnessTutorials.Run("earth.crush", true)`: rompe el
    murito desde su atril nuevo. A mano: el murito (2,7; 3,4) y su atril no quedan encima de otra cosa del taller. Si la roca de los bolos rueda
    hasta la de pulverizar (−2,5; 4,0), avisar (se corre a z ≤ 3,6).
60. **Smoke completo sobre este main (una corrida, después del Build):** bolos, molino, vidrio de la terraza y torre 2 piso 2 en verde, más
    `LearnedSealPlanTests` en EditMode. Pasar las líneas que fallen con sus valores.
61. **webgl-rendimiento (solo la parte A; la B espera el sí):** build release `SpellSimulator/Build/WebGL (itch.io)`; `Logs/build-webgl.txt`
    tiene que decir `tipo=release wasm=RuntimeSpeedLTO il2cpp=Master` (el cambio de IL2CPP en `ProjectSettings.asset` es esperado). Medición,
    § «Qué mide la PC1» de `pc1/tandas/webgl-rendimiento.md`: Chrome, servidor local con gzip, ventana maximizada; anotar `devicePixelRatio` y
    GPU; F12 → Rendering → Frame Rendering Stats, fps promedio de 10 s en: menú quieto, pradera mirando el lago, torre frente al espejo a 2 m,
    Archivo con exhibidores, cast de fuego grande en el pico de partículas y 10 s caminando. Builds: (0) el que probó Tamara si era el de
    diagnóstico, (1) release de HEAD anterior, (2) release con la tanda A, (3) el (2) con la ventana a la mitad, (4) el (2) con calidad Baja.
    Opcional: F12 → Performance, 5 s en la pradera con el (2): GPU domina = píxeles; hilo principal lleno de wasm = CPU. Pasar la tabla
    escena × build, el `devicePixelRatio`, la GPU y si el build lento era el de diagnóstico.

### Tanda 10 (perfil de WebGL y ajustes de video; commit `18cbf571`; .md en `pc1/tandas/webgl-perfil.md`)

Sin Build del mapa: todo es código. En la PC2 compila (export limpio) y EditMode da verde (27/27).

62. **EditMode** con filtro `GraphicsOptionsTests|GraphicsQualityTests|AmbientWindMathTests`: todo verde (7 + 9 + 11).
63. **Hoja de Ajustes en PC, WebGL y VR, con capturas** (`Docs/Capturas/ajustes_video_pc.png`, `_webgl.png`, `_vr.png`): a la izquierda Juego y
    Sonido; a la derecha Control y Video con 6 filas (Calidad, Resolución 3D, Sombras, Brillo, Contornos, Partículas). Las dos columnas entran
    en la hoja sin desbordar. Si desborda, avisar: Video pasa a una hoja propia. Tocar el valor, «−»/«+» e izquierda/derecha (teclado o
    cruceta) cambian la fila.
64. **Ajustes sueltos (Play en PC):** «Sombras: No» saca las sombras y «Lejos» las trae; «Brillo: No» saca el bloom; «Contornos: No» saca el
    contorno y «Finos» deja solo la tinta fina; cambiar «Calidad» devuelve las 5 filas a los valores de esa calidad; después de reiniciar el
    juego, los ajustes siguen como se dejaron.
65. **PC sin cambios:** calidad Alta sin tocar nada, la imagen es la misma que antes (mirada rápida; los valores ya los cubre el test).
66. **Quest (si sale APK):** los valores por defecto se ven igual que antes. «Brillo: Sí» prende el bloom en el visor; probar y volver a «No».
67. **WebGL, fps antes y después:** build release (`SpellSimulator/Build/WebGL (itch.io)`, `Logs/build-webgl.txt` con `tipo=release`) y el
    **mismo protocolo del punto 61**: Chrome, servidor local con gzip, ventana maximizada, F12 → Rendering → Frame Rendering Stats, fps promedio
    de 10 s en las 6 escenas (menú quieto, pradera mirando el lago, torre frente al espejo a 2 m, Archivo con exhibidores, cast de fuego grande,
    10 s caminando). Builds: (a) el release de la tanda 9 (el (2) del punto 61, antes), (b) este build en **Media** (por defecto), (c) este build
    en **Baja**, (d) este build con **Resolución 3D: Nativa**. Anotar fps, `devicePixelRatio` y GPU; pasar la tabla escena × build.
    **Captura** de la pradera en Media (`Docs/Capturas/webgl_perfil_media.png`): se ven las sombras cerca, la tinta fina y la interfaz nítida.

### Tanda 11 (resultados de la PC1 de las 17:10 + follaje de Lucio; commits `73b469ba..9f59cc0d`; .md en `pc1/tandas/`)

**Hay que regenerar el mapa** (`MapBuilder.Build()`, punto 1): lo piden fisica-viento11, info-tutoriales11, hud-glifos11, modelos11 (la
linterna) y follaje-lucio. Un solo Build después de mergear, con todo. En la PC2 compila (export limpio de HEAD) y EditMode filtrado da 31/31
(`WindGardenDummyTests` 2, `EarthCrushLessonTests` 3, `MirrorPortalMathTests` 8, `FoliageRolloutTests` 2, `FoliageCardsTests` + `FoliageBurnTests` 16).

68. **EditMode** con filtro `WindGardenDummyTests|EarthCrushLessonTests|MirrorPortalMathTests|FoliageRolloutTests|FoliageCardsTests|FoliageBurnTests`:
    todo verde.
69. **fisica-viento11 (después del Build):** en `HarnessPlaySmoke`, «KI-204: jardín de viento» en verde: el muñeco pasa de ~15–25° con la piedra a
    menos de 6° al volver. Opcional: `pc1/scripts/fisica-viento11__diagnostico-muneco.cs` (ed. o Play) tiene que decir «no toca nada fijo».
70. **ambiente11 (Play):** `pc1/scripts/ambiente6__capturas-viento-papeles.cs` tal como dice su encabezado: ~8 s después de entrar, tres veces
    seguidas (~0,5 s entre la 1ª y la 2ª, ~4 s entre la 2ª y la 3ª). Ya no tiene que decir «bazar False». Capturas en `Logs/ambiente6/papeles/`.
    Los scripts de ambiente5/6/7 ya no tienen rutas absolutas ni reflexión.
71. **modelos11 (ed., después del Build):** `pc1/scripts/modelos11__chequeo.cs` tiene que terminar en
    `[modelos11] OK: 4 easter eggs agarrables y 3 cajas de la biblioteca; sin las del piso 2 (a propósito)`. Opcional: la foto con
    `pc1/scripts/modelos4__captura_cajas.cs` (corregido: busca 3) → `Docs/Capturas/cajas_torre_despues_biblioteca.png`.
72. **info-tutoriales11 (después del Build):** re-correr HarnessTutorials, una corrida por ejercicio:
    - `HarnessTutorials.Run("earth.pulverize", true)`: 2/2, la ideal con la emisión a menos de 10° de la roca y «roto»;
    - `HarnessTutorials.Run("earth.crush", true)`: 2/2;
    - `HarnessTutorials.Run("earth.sink", true)`: «CanDig a 1,5 m si». Si dice **NO**, pasar la línea (hay un árbol o camino del lado izquierdo).
    - Captura `Logs/tutorials/earth.pulverize.png`: el haz baja hacia la roca.
73. **espejo11 (Play; no necesita Build):** `pc1/scripts/espejo__Espejo.RunCommand.cs` (reemplazado por el de espejo11, ~4 s, consola
    `[Espejo11]`). Esperado: `cerca=Near(311x720) [vista True, … cámara ~1,6–1,8 m sobre el piso …]`, `lejos=Mid`, `costado=Near` o `Mid`,
    `espaldas=False`. Si `cerca` da otra cosa, copiar el corchete entero. Captura `Docs/Capturas/espejo11_cerca.png` (la saca el script).
    En el Quest: a un paso del espejo, reflejo con profundidad (uno por ojo).
74. **hud-glifos11 (ed., después del Build, Pradera abierta):** `pc1/scripts/hud-glifos11__GlifosTmp.RunCommand.cs` tiene que loguear
    `[GlifosTmp] textos=N elipsis=0 faltan=0`. Capturas `Docs/Capturas/hud/glifos11_panel_avanzado.png` y `glifos11_panel_entorno.png`: el texto
    de ayuda dice «las flechas», sin □. En Play, la consola no muestra los avisos de TMP de «Ellipsis» ni de «◀ / ▶».
75. **follaje-lucio (después del Build):** en la consola, `[Follaje] Robles convertidos: N (…) Roble extra… Abedul de prueba… Abedules
    convertidos… Arbustos: 8 … Grupos de arbustos: 14 … Flores: … GrassChunks: … cabezas`. Si sale «faltan texturas del follaje», avisar.
    Después `pc1/scripts/follaje-lucio__Follaje.RunCommand.cs` (ed.): (1) robles y abedules low-poly con copa, «CC0 con LeafCards: 0» y el roble
    extra plantado (o la razón); (2) ~73 arbustos y 30/30 chunks; (3) ~355 renderers y ~39k tris, **anotar los números exactos**; (4) ~43
    inflamables y todos los arbustos con FoliageBurn. Capturas `Docs/Capturas/follaje_lucio/robles_lago.png` y `pradera.png`.
    Commitear con la escena `Art/Generated/Foliage/` (mallas del Build), `Materials/Foliage/` y `Materials/StylizedFoliage_*.mat` si cambiaron.
76. **Medir en el Quest el follaje de Lucio:** el mapa pasaría de ~54k a ~93k tris y suma ~355 renderers con sombra (copas y arbustos entran
    también en la pasada de sombras). Fps, CPU y GPU (OVR Metrics o el Profiler) en la pradera mirando al lago, con y sin el follaje. Si no llega
    a 72 fps, anotarlo con los números del punto 75 para la PC2: se recorta empezando por la sombra del follaje en el Quest y después los
    grupos de arbustos.
77. **Smoke completo (una corrida, después del Build):** `HarnessPlaySmoke.Run()` entero, y repetir los chequeos de espejo (punto 73),
    modelos4 (cajas y huevos: `pc1/scripts/modelos4__captura_cajas.cs`, `modelos4__captura_huevos.cs`) y ambiente6 (punto 70). Pasar las
    líneas que fallen con sus valores.

### Tanda 12 (respuesta a PARA_PC2 §2 y §3; commits `0b56c5ed..18a7c39f`; .md en `pc1/tandas/`)

**No hace falta regenerar el mapa.** En la PC2 compila (export limpio de HEAD: Runtime, Editor y Tests.EditMode OK; `SpellSimulator.Editor.Quest`
lo compiló Unity sin errores), `StylizedLit` importó sin errores ni avisos y EditMode filtrado da 2/2 (`LdrGlowTests`).

**§2 — Peso del APK de Quest (quest-peso, `pc1/tandas/quest-peso.md`).** Los 1774 MB casi seguro **no son el APK**: son el `tamano=` de
`Logs/build-quest.txt`, que sale de `BuildReport.summary.totalSize` (datos sin comprimir). Ya pasó el 7/12 (KI-166): `tamano=1721 MB` con un APK
de 86,6 MB. Estimación estática de la PC2: unos 200–260 MB sin comprimir, APK de unos 90–130 MB. Desde ahora `QuestBuild` escribe también `apk=`
con el peso real del archivo.

78. **Medir el APK real** (el build que ya tenés): `(Get-Item Builds/Quest/SpellSimulator.apk).Length / 1MB` en PowerShell, y pasar
    `Logs/build-size.txt` (lo escribe `BuildSizeReport` en cada build de Quest: archivos más grandes, peso por tipo y los 80 assets más pesados).
    Si de verdad pesa más de 1 GB, mandar ese archivo: algo que no se ve en el repo estaría entrando (carpeta, archivo o `.obb`).
79. **Recorte (opcional si pesa menos de 600 MB, que es lo esperado):** menú `SpellSimulator/Quest/Recortar peso (solo estimar)` → mirar
    `Logs/quest-peso.txt`. Si conviene (también ayuda a la memoria del visor), `SpellSimulator/Quest/Recortar peso`: reimporta ~120 texturas y
    ~300 audios **solo para Android** (suelo y follaje a 1024, VFX y avatares a 512, música larga en Streaming); tarda. Después, Build de Quest y
    comparar `apk=` antes y después; mirar en el visor el suelo y el follaje.
80. **Commitear los `.meta` que cambie el menú:** son importaciones de Android hechas por el Editor. `git add -- "Assets/_Project/**/*.meta"`,
    revisando con `git diff` que solo cambien bloques `buildTarget: Android`. Commit «Quest: recorte de importación de Android (KI-166)».

**§3 — Marcos violeta en WebGL (webgl-marcos, `pc1/tandas/webgl-marcos.md`).** Causa leída en el código (sin captura): serían las rejas de luz
de la barrera del tutorial (`Tutorial_BarrierCage`), con color de vértice HDR (1,5; 0,7; 2,6). Sin HDR ni post-proceso (WebGL en Media, visor)
no hay tonemapping y se recortan a violeta saturado. `Rendering/LdrGlow` pone `_GlowLdr` por cámara y `StylizedLit` comprime solo los brillos;
`DetailSample` queda con una sola salida (se va el aviso de GLES). No toca `GraphicsQualityApplier.cs` ni `MainMenu*.cs`.

81. **Confirmar la causa en el Editor (sin build):** correr `pc1/scripts/webgl-marcos__BrillosTerraza.RunCommand.cs` en edición: tiene que listar
    `Tutorial_BarrierCage` con color hasta 2,60. En Play, en la terraza, desmarcar **Post Processing** en la cámara principal (no se guarda): las
    rejas tienen que verse lavanda, no violeta saturado.
82. **Build WebGL en Media** (por defecto), probarlo en el navegador con el servidor local con `Content-Encoding: gzip`, subir a la terraza y sacar
    **1 captura**: `Docs/Capturas/webgl_marcos_terraza.png`. Esperado: marcos y rejas lavanda. **Si siguen violeta:** anotar qué objeto es (el
    script del punto 81 lista los que tienen brillo) y pasarlo con la captura.
83. **KNOWN_ISSUES:** la PC2 ya agregó **KI-217** (arreglado, falta build WebGL y captura). Con la captura buena, cambiar su estado a
    `resuelto 2026-12-xx (PC1, captura webgl_marcos_terraza.png)` y commitear la captura con esa línea. En el Quest (cuando haya build), las
    mismas rejas tienen que verse lavanda.

### Tanda 13 (prueba del 8/12, parte de la PC2; commits `2a2a3991..ddfb6a07`; .md en `pc1/tandas/`, scripts en `pc1/scripts/`)

**Hay que regenerar el mapa** (`MapBuilder.Build`): suavizado13 (normales de las rocas y pasto apoyado en el terreno) y follaje-todos (CC0 Lite y
pinos con tarjetas de Lucio) salen del Build. Lo demás es código y se ve en el próximo build (PC y Quest). En la PC2: export limpio de HEAD
compilado (Runtime, Editor y Tests.EditMode OK) y EditMode filtrado a los tests de las 9 tandas: **79/79 en verde** (incluye `VrHandLookTests` y
`MovementMathTests` de manos13, que nunca se habían corrido). Sin Play, sin smoke y sin Build.

**Tests y smoke (una vez para toda la tanda)**

84. EditMode completo. Tienen que estar en verde, entre otros: `GrabAnchorMathTests` (8), `HeldPoseMathTests`, `VrAimAssistTests`, `VrCanvasViewTests`,
    `VrHandLookTests` (1), `VrSleeveTests`, `VrFloatingHandsTests`, `MovementMathTests` (2), `PortalTransitMathTests` (5), `PlayerContactMathTests`,
    `NetPosesTests`, `RemoteBodyYawTests` (14 entre los tres), `BrushbuddyHatMathTests` (6), `FoliageReactionMathTests` (6), `FoliageBurnTests`,
    `MeshSmoothingTests` (5), `FoliageAllTreesTests` (3) y `HintDwellMathTests` (5).
85. `HarnessPlaySmoke` completo, mirando en especial la «Matriz de agarre», `HarnessNearGrab`, `HarnessVrHeld` y la vista de frente (agarre13).

**Mapa (suavizado13 y follaje-todos)**

86. Regenerar el mapa. En la consola: `[Suavizado] N mallas con normales suavizadas` con N ≥ 7, y la línea `[Follaje]` con «CC0 con copa de
    tarjetas: N. Pinos con copa de tarjetas: M.» y «Pinos de la ladera con copa de tarjetas: K».
87. **1 captura** de un peñasco o del círculo de piedras con luz de costado: `Docs/Capturas/suavizado13_piedras.png` (la luz pasa redondeada, las
    aristas de los bloques siguen marcadas y el contorno de tinta no cambia).
88. **Pasto flotante:** desde la ventana del tutorial de la torre (y desde la terraza, donde el Quest mostró flores flotando), mirar si siguen las
    hojitas o flores en el aire. **Captura** `Docs/Capturas/suavizado13_pasto.png`; si siguen, anotar la posición (x, z) y qué objeto es en la
    jerarquía (`GrassChunk`, `FoliagePrototype` o ambiente).
89. **Suelo troceado:** no se encontró la causa leyendo el código. **Captura** `Docs/Capturas/suelo_troceado.png` con el lugar y la distancia desde
    donde se ve, y anotar en `RESULTADOS_PC1.md` las mallas que falten suavizar y los árboles que sigan con hojas viejas (`Cc0Tree_*`, `Pine_*`, `Oak_*`).
90. Correr `pc1/scripts/follaje-todos__PresupuestoFollaje.RunCommand.cs` y anotar sus números en `RESULTADOS_PC1.md`: pinos y CC0 tienen que salir
    con `FoliageBurn` igual a sus piezas de copa. **1 captura** con pinos y un CC0 adelante y la ladera atrás: `Docs/Capturas/follaje_todos.png`
    (pinos con falda por pisos, ningún árbol con copa facetada).
91. **Medir en el Quest el follaje completo:** el cálculo da ~106k tris en el mapa (+13k) y **+152 renderers que proyectan sombra**. FPS y ms de GPU
    frente al bosque y mirando la ladera, antes y después. Si no da, las tres perillas de `Editor/Map/FoliageAllTrees.cs`, de la más barata a la
    más cara: (1) sacarle la sombra al follaje en el Quest; (2) `MountainPineShape.CardsPerBlob` de 2 a 1 (ladera ~21k → ~10k tris); (3)
    `PineShape.CardsPerBlob` de 4 a 3 (−25 % en los pinos del valle). Regenerar el mapa después de cada una.

**Agarre VR (agarre13, Quest con mandos)**

92. Agarrar una libreta y una hoja apuntando a una **esquina**: queda tomada de esa esquina, con la tinta hacia los ojos y derecha, en cualquier
    posición de la muñeca. Dibujar en la libreta con la pluma en la otra mano. Grimorio y lienzo de atril agarrados de atrás: giran de frente.
    Una caja y una roca con el rayo: tomadas del punto apuntado y, con el stick derecho hacia atrás, se traen hasta ~30 cm. Apuntar a un frasco
    a 3–4 m: el punto no tiembla; con la estampa o la pluma en la mano el rayo coincide con la punta. Con manos rastreadas, agarrar una libreta
    por la esquina con el pellizco.

**Manos, cuerpo y movilidad (manos13)**

93. **Logcat del hand tracking:** soltar los mandos, mover los dedos y pasar `adb logcat -s Unity | findstr "VrArmsRig"` (renglones
    `[VrArmsRig] manos: …`, uno por cambio de estado). Decir si andan el pellizco y el puño. Lectura: «modo mandos» con «mano vista True» = los
    mandos apoyados seguían rastreados (el blindaje de 1,5 s tiene que resolverlo; el log dice «apoyado»); «modo manos» con «colocada False» =
    la mano no queda colocada; «colocada True» con error de dedo > 30° = el retarget.
94. **Ropero:** cambiar el tono de piel y la túnica; las manos y las mangas cambian al instante, en VR y en los brazos de PC.
95. **Cuerpo:** caminar frente al espejo: la cadera gira con el paso, al revés que los hombros, y parado se mece apenas.
96. **Movilidad** (PC y Quest): pradera, torre y una rampa; saltar desde un borde justo al salir; girar en seco. No se patina ni da saltitos
    cuesta abajo.

**Portales con objetos (portales-objetos)**

97. En Play: abrir una ruta y tirar una caja por el disco: sale por el frente del destino con su velocidad. Una pieza de un exhibidor no viaja
    y un objeto agarrado sigue en la mano al cruzar.

**Multijugador con dos equipos (multiplayer4; A = anfitrión, B = cliente, builds del mismo commit)**

98. **Portales:** B abre con los anillos el código de otro portal: se abre en las dos máquinas, los anillos del origen muestran el código marcado
    y los del destino el del origen, y los discos toman el color del otro extremo (log de A: `apertura pedida por 1 autorizada`). Lo mismo desde
    A. B cruza y A lo ve aparecer en el destino sin deslizarse. B a más de 8 m no puede abrir. Entrar tarde con un portal abierto: lo ve
    abierto. A (y B) tiran una caja por un portal abierto: aparece del otro lado al instante, sin volver al origen.
99. **Cuerpo VR remoto (B con Quest):** B gira la cabeza sin moverse: el cuerpo acompaña pasados ~50°, nunca la cabeza al revés. B camina
    mirando a un costado: el cuerpo se alinea. B mira abajo: el pecho se inclina. Manos y dedos como antes. B camina frente a A: la cadera gira
    con el paso como en su espejo (también con B en PC).
100. **Brushbuddy** (pradera): cada uno ve el gusano del otro siguiendo a SU jugador (se para a mirarlo, gatea, mueve la cola). Fuego, viento y
     agua cerca del de B se ven en A; un sello bien lanzado por B lo hace festejar en A. B sale de la sala: en A desaparece su gusano sin errores.
     **Sombrero** (brushbuddy-sombrero): el gusano de B, visto en A, lleva el sombrero con el color de la capa de B y cambia si B se cambia en el
     vestidor. En una sola máquina: `pc1/scripts/brushbuddy-sombrero__chequeo.cs` en Play tiene que dar `[brushbuddy-sombrero] OK` y dejar
     `Docs/Capturas/brushbuddy_sombrero.png` (si está torcido o hundido, ajustar `BrushbuddyHatMath`).
101. **Golpes** (Libre, «sin daño» apagado): B (Quest) da un manotazo rápido a A: empujón y algo de vida (log de A: `manotazo de 1 a 0`); un toque
     lento no hace nada. Al revés, también con B en PC. Con «sin daño» encendido empuja pero no lastima. A le tira una caja fuerte a B: empujón
     y daño **una sola vez**; la caja que B tira hacia adelante no lo golpea a él. B cae encima de una caja compartida: duele como caer al piso.
     Duelo: solo baja la vida del duelo durante la ronda. Agarrar desde A un objeto detrás del avatar de B: la cápsula no lo impide.

**Follaje que reacciona (follaje-reacciona) y pistas (tooltips13)**

102. Contra un roble y un pino (Build, PC y Quest): viento → hojas verdes viento abajo y copa más rala, sin pelarse; fuego → se ennegrece, suelta
     hojitas negras y queda pelada; agua → gotea y se oscurece; ~2 min o reinicio → vuelve. FPS en el Quest con viento sobre varios árboles.
     Opcional en Play: `pc1/scripts/follaje-reacciona__prueba-follaje.cs` (raleo ~0,66, después 0,85 y 0 tras el reinicio).
103. Pistas: recorrer la pradera girando la vista: no saltan pistas y la mira igual cambia a «selected»; quieto sobre una caja ~1 s sale
     «E: Agarrar»; una perilla del laboratorio la muestra enseguida. En el Quest, con el temblor normal de la mano, sale a ~1 s (si no sale
     nunca, subir `HintDwellMath.CalmDegreesPerSecond`).

### Tanda 14 (segunda lista del 8/12, parte de la PC2; commits `cca39b56..deec5e32`; .md en `pc1/tandas/`, scripts en `pc1/scripts/`)

**Hay que regenerar el mapa** (`MapBuilder.Build`): piedras-flores14 (rocas, piedras para tirar, flores de macetas y cabañas), bolos14 (malla y
collider de los bolos), flotar14 (caja de ejemplo apoyada) y barreras14 (cortinas de las rejas de luz) salen del Build. atriles14, multiplayer5 y
tooltips14 son solo código. En la PC2: export limpio de HEAD compilado (Runtime, Editor y Tests.EditMode OK), shaders `StylizedLit`,
`StylizedFoliage` y `MagicBarrier` sin errores en la consola, y EditMode filtrado a los tests de las 7 tandas: **37/37 en verde**. Sin Play, sin
smoke y sin Build. **No instalado (era de Damián):** la fila «J — en red: lista de jugadores» de los controles en `GrimoireTexts` y en
`GAME_DESIGN.md` (diff en `Logs/tanda/multiplayer5-GrimoireTexts-para-Damian.diff`, en la PC2).

**Tests (una vez para toda la tanda)**

104. EditMode: `PiedrasFloresTests` (3), `MeshSmoothingTests` (5), `FoliageAllTreesTests` (3), `BowlingPinMeshTests` (3), `BowlingPinsMathTests`,
     `MagicCurtainMeshTests` (4), `SpellOriginMathTests` (2), `PlayerListMathTests` (4), `HoverHintMathTests` (6) y `HintDwellMathTests` en verde.
105. **Build del mapa** con todo instalado. En la consola, sin errores de los shaders `StylizedLit`, `StylizedFoliage` y `SpellSimulator/MagicBarrier`,
     y sin `[Mapa] cortinas: no hay …`. Crea `MagicBarrier.mat`, `Tutorial_BarrierCurtain_*.asset` y cambia `Toy_BowlingPin.asset`: van en el commit del mapa.
106. `HarnessPlaySmoke`: «torre 2, piso 2: flotantes 3/3 fijados (3), caja de ejemplo apoyada True, en el cubo sin fijar no cuenta True y flotando
     si True» (flotar14) y «KI-183: un chorro de agua desde el atril del campo no lo mueve» sigue en verde (atriles14).

**Piedras y flores (piedras-flores14)**

107. **Captura** `Docs/Capturas/piedras14.png`: rocas sueltas y un peñasco al sol. Marrones, mates, redondeadas, con las grietas de la textura y sin
     el filo blanco del borde (si quedan muy oscuras o rojas, ajustar `_RockTint` en `MapBuilder.ApplyRockLook`).
108. Flores: una maceta de la torre, un macetón de la terraza y la jardinera de una cabaña tienen cabezas de sprite, sin cubitos ni conitos. Si
     aparecen otras flores viejas, anotar dónde y qué objeto en `RESULTADOS_PC1.md`.
109. Fuego (Play): prender el pasto en un manchón de flores. Las flores se tuestan y desaparecen con el pasto, sin quedar de colores sobre la
     ceniza. **Captura** `Docs/Capturas/flores_quemadas.png`.

**Bolos (bolos14)**

110. Play en Pradera y `pc1/scripts/bolos14__chequeo.cs`: a los 3 s `[bolos14] OK` (12 bolos, 12 colliders convexos, 0 cápsulas, 12 mallas con base,
     ninguno caído solo). **Captura** de un bolo volteado: abajo la tapa blanca con el contorno de tinta cerrado (`Docs/Capturas/bolos14.png`).
     Parados no se tambalean ni flotan, y la roca por la rampa sigue volteando la mitad.

**Caja de flotar (flotar14)**

111. Torre, piso 2, estación 1: la caja de ejemplo arranca apoyada en el piso; agarrada con E y mantenida en el cubo queda flotando y prende el
     farolito. Libro, vela y maceta siguen flotando. El reinicio del mundo la devuelve al piso.

**Barreras mágicas (barreras14)**

112. Fuera de Play, después del Build: `pc1/scripts/barreras14__capturas.cs`. El log tiene que decir 4 cortinas y deja 6 capturas en
     `Logs/barreras14/` (`pc_`/`quest_` de terraza, puerta y centro). En `quest_` el velo lavanda y las runas blanco lavanda, sin violeta
     saturado ni blanco quemado. Subir `Docs/Capturas/barreras14_{pc,quest}_terraza.png`. Si se ve muy fuerte o tenue: `_Intensity`, `_Veil`,
     `_RuneAmount`, `_Sparks` en `MagicBarrier.mat`.
113. En Play (o Scene view con «Always Refresh») las runas suben y las ondas corren. En el Quest, la terraza del tutorial sin bajón de cuadros.

**Atriles (atriles14): los hechizos no tiran su atril**

114. En el Build, desde un **caballete de tutorial** y desde un **atril con slot**: viento (cono, ráfaga y hacia arriba), agua (chorro), fuego y
     fuego con crush, tierra (roca, estacas, muro) y cristal. El atril no se mueve, no se prende, no se rompe ni queda cristalizado, y lo de
     enfrente sí recibe el hechizo; el chorro no corta en la madera; la roca cae delante sin volcarlo y después tirarle la roca con la mano sí lo
     golpea. Con un lienzo **en la mano**, el propio viento hacia abajo sigue impulsando al jugador. Opcional: `pc1/scripts/atriles14__diagnostico-atriles.cs`
     (ningún sostén es un edificio).

**Multijugador con dos equipos (multiplayer5; A = anfitrión, B = cliente)**

115. **Morir y reaparecer** en Libre: B se mete en el fuego o recibe hechizos de A hasta 0: ve «Te desmayaste», aparece en el Nexo con la vida
     llena y sin arder; en A, B salta al Nexo sin deslizarse y sale «B se desmayó y volvió al Nexo». Al revés con A. B se regenera solo tras 6 s
     sin daño. Con «sin daño» en B, B no recibe daño. En duelo, llegar a 0 termina la ronda y nadie vuelve al Nexo; un espectador sí se desmaya.
116. **Lista de jugadores:** en PC, J abre la lista con los dos (anfitrión primero, «vos», PC o VR, vida y desmayos); la vida baja en ≤ 0,5 s al
     recibir daño; J la cierra; un tercero que entra o sale cambia la lista al instante; escribiendo el nombre de un hechizo, J no la abre. En VR,
     el índice del grimorio tiene «VI Jugadores (2)» con la misma lista; sin partida en red no aparece.
117. **Dos jugadores en el mismo lienzo:** A y B dibujan a la vez en el mismo atril trazos largos y cruzados: en las dos máquinas, dos trazos
     separados, sin líneas que salten de uno a otro (también uno en VR y otro en PC). A traza largo mientras B hace trazos cortos: el de A crece
     parejo en B. Goma, deshacer y trapo siguen andando sobre trazos de los dos.

**Pistas según la mano (tooltips14)**

118. PC, quieto ~1 s en cada caso: con la **pluma sobre un lienzo** (hoja, caballete o grimorio abierto) solo «Tab: Vista completa», sin «E:
     Agarrar»; con la mano libre vuelve «E: Agarrar». Con una caja agarrada, apuntando a una puerta u otra caja: ninguna pista de E. Con la goma
     sobre el tintero fijo: nada; con la pluma: «Tintero fijo (…) · R: Recargar tinta». Quest: con la pluma en una mano, el rayo de la otra sobre
     una hoja sigue mostrando agarrar. Capturas opcionales: `Docs/Capturas/hud/tooltips14_{pluma,mano_libre}_lienzo.png`.

### Tanda 15 (revisión de la PC1 y vidrio de la terraza; commits `6cb507c2..ad2acd32`; .md en `pc1/tandas/`, scripts en `pc1/scripts/`)

**El mapa ya está regenerado en la PC2** (excepción autorizada por Tamara el 8/12): commit `ad2acd32` «Mapa regenerado en la PC2 (tandas 14 y 15…)»,
con `Pradera.unity`, `Art/Generated`, `MapBaseline.json`, `MagicBarrier.mat` y los materiales que toca el Build (`_RockTint`, `_FarFade`). Trae
todo lo de las tandas 14 y 15 que sale del Build. **La PC1 no regenera el mapa**; solo `SpellSimulator > Map > Apply Lighting` (y guardar) si al
mirar el valle hace falta, porque en la PC2 no se hizo bake de luces. Log del Build en la PC2: 160930 triángulos, 216 árboles, «[Suavizado] 20 mallas»,
follaje con 137 pinos y 400 de la ladera con copa de tarjetas, 1257 flores en 70 manchones, «[Viento] jardín de viento armado.», sin errores ni
`[Mapa] cortinas: no hay …`. En la PC2: export limpio de HEAD compilado (Runtime, Editor y Tests.EditMode OK), shaders `StylizedLit` y
`StylizedFoliage` sin errores y EditMode filtrado `RevisionPc1Tests` + `LdrGlowTests`: **7/7 en verde**. Sin Play, sin capturas y sin builds.

**Tests**

119. EditMode: `RevisionPc1Tests` (4) y `LdrGlowTests` (3) en verde (`-testFilter SpellSimulator.Tests.RevisionPc1Tests` y `…LdrGlowTests`).
     Consola sin errores de `StylizedLit.shader` ni `StylizedFoliage.shader`.

**Suelo del valle (revision-pc1)**

120. **Captura de las manchas del valle**, fuera de Play, desde afuera de la torre (6, 7, 22) mirando al noreste:
     `Docs/Capturas/revision/suelo_despues.png`. Esperado: las manchas de roca de (15..40, 24..35) son piedra marrón con borde irregular y pasto
     (también 3D) que se mete; ya no hay gris lavanda «hundido». La montaña queda igual.

**Flores lejanas (revision-pc1)**

121. **Flores desde la terraza, en el Quest** (si no se puede, en PC): mirando al bosque no aparecen las coronas amarillas lejanas; las flores
     cerca de la loma de la torre siguen (se borran de 24 a 34 m). Captura: `Docs/Capturas/revision/flores_terraza_despues.png`. Si en el Quest
     siguen las coronas a menos de 24 m, no es esto: mandar una captura más cerca.

**Rejas de la terraza (vidrio-terraza)**

122. **Rejas en WebGL y en el Quest**, en la terraza durante el tutorial: los barrotes de la barrera se ven lavanda claro con núcleo luminoso,
     no «marcos violeta» saturados. En PC con post-proceso no cambia nada. Para la vista sin post-proceso, `pc1/scripts/barreras14__capturas.cs`
     (fuera de Play): copiar su `quest_terraza.png` como `Docs/Capturas/vidrio_terraza_quest.png`.

**Lo de antes**

123. Los puntos **84–118** (tandas 13 y 14) siguen pendientes, salvo regenerar el mapa (punto 105 y el Build de la tanda 13), que ya hizo la PC2.
124. Para iterar en WebGL existe **`SpellSimulator > Build > WebGL (rapido para probar)`** (`023c813e`: sin LTO, IL2CPP Release), aparte del
     build de itch.io.

### Fase A de optimización y tanda 16 (opt-sello, opt-red, opt-batcher, opt-vfx, opt-mapa, opt-assets, smoke16-piso2, smoke16-rayo; .md en `pc1/tandas/`)

En la PC2: export limpio de HEAD compilado (Runtime, Editor y Tests.EditMode OK), `StylizedLit.shader` compilado en el Refresh sin errores y
EditMode filtrado (ClassifierReuseTests, SealReadStampTests, DevOutputsTests, SealFixtureTests, UserCaseTests, StampTests, PoseTests,
ModelTemplateTests, NetBodySettleTests, NetBodyMathTests, ReactionTests, VfxPoolTests, OptMapaTests, OptAssetsRulesTests, VrNearGrabTests): **92/92 en verde**. **Sin Build del mapa, sin Play, sin capturas, sin builds y sin correr los menús de
opt-assets.** Física (smoke16-fisica) no entra en esta tanda. Detalle y riesgos de cada parte en su `.md`.

**Antes de medir**

125. **Captura base antes de instalar nada nuevo** (o con un build de `main` anterior a esta fase, `dcd78441`): las tomas de
     [OPTIMIZACION_2026-12-08.md](OPTIMIZACION_2026-12-08.md#pc1-cómo-medir) (Nexo mirando la pradera, terraza mirando el bosque, espejo,
     pasto en llamas, 20 crush seguidos, dos jugadores en el mismo atril), con Profiler (GC Alloc) y, en el Quest, OVR Metrics. Después,
     la misma toma con esta fase.

**Mapa y assets (los hace la PC1)**

126. **Regenerar el mapa** (`MapBuilder.Build`, opt-mapa: pinos de la ladera en 24 sectores, sin sombra ni tinta, `Stylized_SinTinta.mat`,
     `LeafLoose` sin sombra y Read/Write por lista blanca). Anotar en RESULTADOS la línea **`[Legibles] N mallas … sin Read/Write: … MB;
     legibles: …`**, además de `[Follaje] … LeafLoose sin sombra` y «Pinos de la ladera … en N piezas, sin sombra». Commitear escena,
     `Art/Generated`, `MapBaseline.json` y `Stylized_SinTinta.mat`. EditMode `OptMapaTests` (2).
127. **Los 3 menús de opt-assets**, en orden: `SpellSimulator/Optimizacion/Reimportar audio` (K = 4 en streaming),
     `SpellSimulator/Fuentes/Completar glifos (sin regenerar)` y `SpellSimulator/Fuentes/UI Toolkit: fuentes pre-pobladas`. El último cambia
     `MainMenu.uss`, `SpellUI.uss` y `Resources/UI/MainMenuSettings.uss` (archivos `MainMenu*` de la PC1: revisalo vos). Mirar menú principal y
     HUD. Commitear `.meta` de audio, SDF de TMP, `Symbols SDF.asset`, `UI/Fonts/*.asset` y los `.uss`. EditMode `OptAssetsRulesTests`.

**Render (opt-batcher)**

128. Inspector de `Materials/StylizedLit.shader`: **«SRP Batcher: compatible»**. Frame Debugger en Pradera: los StylizedLit como «SRP Batch»
     en `DrawOpaqueObjects` y `MainLightShadow`. Sombras iguales desde un punto fijo con sol rasante (si cambian, `_ShadowCull` = 2).
     `ReactionTests` (con los 4 `AtRest_*`).

**Cuadro del cast (opt-sello y opt-vfx)**

129. **Profiler en el cuadro del cast, primer hechizo y décimo** (Development Build de Windows o Editor): una sola `SealReader.Read` por
     hechizo (antes dos), `GlyphClassifier.Run` en KB de GC Alloc (antes 1-2 MB por `Classify`), y bajo `SpawnSpellEffect` aparece
     `VfxPool.TakeParticleSystem` en vez de `GameObject..ctor`/`AddComponent`. En una build no Development, sin `[Cast] Sello guardado:`.
130. **El reconocimiento anda en PC con GPU (GPUCompute):** reconocer varios sellos en Play; si aparece `Tensor.Reshape ... fits in the number
     of elements allocated`, es el `ComputeTensorData.Pin` + `Reshape` de opt-sello (los tests corren en CPU).

**Red (opt-red)**

131. `SpellSimulator/Harness/Run Bots Draw (local)` dibujando también vos en el mismo atril: sin `[NetCanvas] envio …`/`llegan …` en la consola
     y `NetCanvasSync.Tick` con 0 B de GC Alloc sin dibujo nuevo. `Run Bots World (local)`: ya no aparecen ~200 `NetBody.FixedUpdate`, y en
     Physics bajan los cuerpos despiertos del cliente. `Run Bots Effects` y `Run Bots Grab` siguen pasando.

**Mallas legibles en build (opt-mapa)**

132. **Una pasada en una build de PC**, después del punto 126: romper el cristal de la terraza y un puesto del bazar, prender fuego un arbusto o
     una caja (las llamas salen de la forma), un golpe de tierra en el pasto (suelo blando) y dibujar en un papel y unir dos lienzos. En el
     `Player.log` no tiene que haber ningún «Not allowed to access … on mesh» (KI-229).

**Smoke (tanda 16)**

133. **`HarnessPlaySmoke` completo con la escena regenerada:** «torre 2, piso 2: flotantes 3/3 fijados … caja de ejemplo apoyada True» en verde
     (si dice «ESCENA VIEJA», la escena no es la regenerada) y «VR mandos: agarre de cerca con la mano encima del objeto», que nombra un lienzo
     suelto y uno de atril, también en verde. EditMode `VrNearGrabTests` (+2).

### Tandas 16 (física), 17 y 18 (parcial) (build intermedia; .md en `pc1/tandas/`, RunCommand en `pc1/scripts/`)

Instaladas en este orden, un commit por dueño: smoke16-fisica, opt-romper, menu-manos17, agarre17, palancas17, tutorial17, torre17,
cueva-tierra18, flotar-fisico, modelos17, escalera17, sprint18, apuntado17, multiplayer6, brushbuddy-agarrar, sin-celshading, cristales18,
manos18, dibujo-vr18, puente18 y tooltips18. Ninguno se saltó ni se revirtió. En la PC2 no hubo Build del mapa, Play, capturas, builds ni bake.
KI nuevos: KI-230 a KI-234.

**Ajustes de la PC2 al instalar** (choques de texto, sin cambiar la lógica de nadie):
- sprint18: `VrControlsPanel` y la fila de correr de `GAME_DESIGN` se portaron a mano encima de agarre17 (solo cambia el texto de correr).
- apuntado17: un par de `AimOutline` se rebasó sobre `isPartOfStaticBatch` (KI-227, PC1, `b4613aa2`), que se conserva.
- sin-celshading: en `ElementVfxSetup` se sacó también el `_Bands` del respaldo de la roca de torre17.
- manos18: `VrControlsPanel` se mezcló a tres vías (base 4853a7fa): quedan los textos de agarre17 y sprint18 y los de manos de manos18.
- dibujo-vr18, palancas17, tutorial17, torre17, cueva-tierra18, sprint18, apuntado17, multiplayer6, puente18 y tooltips18: la entrada del
  CHANGELOG la escribió la PC2 con el texto de cada .md.

**Tests y mapa**

134. EditMode, filtro con las clases de las tandas: `Smoke16FisicaTests`, `OptRomperTests`, `VrGrabInputTests`, `VrNearGrabTests`,
     `PullLeverMathTests`, `Torre17Tests`, `CuevaTierra18Tests`, `FloatSpringMathTests`, `EaselBackingTests`, `BrushbuddyHatMathTests`,
     `GroundHoldMathTests`, `MovementMathTests`, `SprintLatchTests`, `BodyTurnMathTests`, `NetPosesTests`, `RemoteBodyYawTests`,
     `BrushbuddyGrabMathTests`, `CrystalGlowMathTests`, `HandAimTests`, `HandGestureTests`, `HandMobilityTests`, `StrokeExitTests`,
     `TipContactTests`, `RopeBridgeFallbackTests`, `RopeCutTests`, `RopeMathTests`, `HoverHintMathTests` y `ControlHintMathTests`.
     En la PC2 dio **127/128**. Falla `BodyTurnMathTests.SmallHeadTurn_BodyStaysUntilDwell` (espera > 25°, da 22,45°): el código se detiene
     a 8° de la cabeza (`DeadZone`, como dice multiplayer6.md) y el test pide 25° de 30°. Es el test, no el juego: pasárselo a multiplayer.
     Correr también el EditMode completo después del Build.
135. **Build del mapa** (bloque de arriba). Lo necesitan smoke16-fisica (muñeco A del jardín de viento), palancas17 (mango de la palanca de
     saltear y `PullLever`), tutorial17 (carteles de la torre y sin el farol del piso 2), torre17 (pasto del talud, macetas y `SpellRock.mat`),
     cueva-tierra18 (interior de la cueva) y modelos17 (respaldo y repisa de los atriles). sin-celshading pide además **Apply Lighting**.
     En la consola, sin errores de `StylizedLit`, `StylizedFoliage`, `CrystalGlow`, `MagicBarrier` ni `OutlineHighlight`; Inspector de
     `StylizedLit` con «SRP Batcher: compatible».

**Smoke y RunCommand**

136. `HarnessPlaySmoke` con la escena regenerada. Tienen que pasar:
     - smoke16-fisica: «KI-205 … campana suena (True)», «KI-204 jardín de viento … muñeco ≥6° → <6°» y «vidrio de la terraza … vida 100→100».
       Los dos de **bolos (KI-203) siguen fallando**: el ejercicio 2 necesita el OK de Tamara para el plan (mover los B, recomendado, o dar
       rebote al muro). Si el vidrio vuelve a dar daño, anotar «jugadores encima» y cuándo llega el golpe.
     - palancas17: «la palanca de saltear tiene mango que se baja (PullLever True, llego al tope True)» y «la palanca sin daño se baja hasta el
       tope (enciende True) y se sube (apaga True)», más el salteo del tutorial «bajada hasta el tope True».
     - apuntado17: «contorno de lo apuntado: tapa el contorno fijo y lo devuelve como estaba» (y el viejo «marca con cascaras propias…»).
     - flotar-fisico: la estación FLOTAR del piso 2, «un objeto genérico fijado en el aire se puede desfijar» y los papeles del Archivo.
     - opt-romper: «corte repartido en frames» (pocos frames), «el reinicio rehace lo roto», crush y paredes de la torre.
     - puente18: KI-205 sin cortes al asentarse y con 400 kg se corta. manos18: `CheckVrHands` con el pulgar arriba nuevo.
137. RunCommand de `pc1/scripts/` (en Play salvo que se diga): `modelos17__chequeo.cs` (`[modelos17] OK` y 2 capturas del atril de tierra),
     `brushbuddy-agarrar__chequeo.cs` (Paso = 1, esperar 1 s, Paso = 2; `paso 1 OK`, `paso 2 OK` y `brushbuddy_agarrado.png`),
     `cristales18__capturas.cs` (dos corridas; «luces de cristal 1») y `apuntado17__CapturasApuntado17.RunCommand.cs` (en Edit, `Phase =
     "despues"`; la toma «antes» ya no se puede sin volver a un commit viejo). sin-celshading: `HarnessSoftLightCapture.Run("despues")`
     (la «antes» igual: con un checkout de `7b0319c3`). Capturas sueltas: `informacion/torre_carteles.png` (tutorial17),
     `torre17/{torre_interior,macetas,rocas_tierra}.png` y `cueva18/{camara,pasillo,rocas_polvo}.png`.

**A mano (PC y Quest; el detalle de cada prueba está en su .md)**

138. agarre17 (10 pruebas del visor) y dibujo-vr18 (9): rayo de la aim pose, gatillo único con histéresis, cinturón, pluma que no dibuja sola,
     corte del trazo al levantar y punterito. Si el rayo sigue igual que antes, `pointerPosition/Rotation` no llegan: avisar a la PC2.
139. palancas17 (terraza y laboratorio), escalera17 (quieto 5 s en la rampa, con y sin Brushbuddy), sprint18 (PC: toque de Shift; VR: toque de
     L3), flotar-fisico (caja flotando: golpe, viento, agarrar y soltar; Physics Profiler quieta) y menu-manos17 (con el menú abierto, el grip
     cierra el puño).
140. torre17 y tutorial17 (torre sin hojas flotando, macetas, rocas de tierra marrones que no resbalan la textura, carteles de madera),
     cueva-tierra18 (paredes, piso, rocas con polvo y peso), cristales18 (placa celeste con facetas; lo cristalizado con borde helado),
     modelos17 (sombrerito más chico, Brushbuddy en la escalera), brushbuddy-agarrar (agarrarlo, soltarlo y tirarlo) y apuntado17 (palanca,
     botón, perilla y atril con el borde crema; caja girada 45° en el Quest).
141. multiplayer6 (VR frente al espejo y con dos equipos; código de sala al entrar, en J y en el grimorio), manos18 (sin mandos: rayo,
     caminar, girar, teletransporte, anillo de pellizco; `[VrHandTeleport]` en logcat), tooltips18 (ningún «Agarrar» mientras se dibuja) y
     opt-romper (pared con crush y piedra por el hueco; cristalizar varias cajas y verlas terminar en onda; romper una mesa en VR).
142. puente18: caminar el puente del arroyo de punta a punta. Si aparece **«[Puente] … queda fijo»** en el log, mandar esa línea entera a la
     PC2 (dice con qué choca al armarse). Si no aparece, probar la Ráfaga del atril del juguete.

**Para la PC1** (antes «Para Damián»; a Damián ya no se le delega nada)

143. **Líneas de `PlayerInputReader` que se tocaron** (Tamara lo permitió; avisarle):
     - menu-manos17 (`e81efb0a`): `PlayerInputReader.cs`, nuevo `VrGripRaw(bool right)` con los campos `vrGripRawLeft/Right` (junto a
       `VrGripHeld`, ~L139-144) y, en `ReadVr`, las dos líneas que copian `VrGripHeld*` a `vrGripRaw*` (~L498-499).
       `PlayerInputReader.Hands.cs` L31-32: `vrGripRaw* = left/right.Grip`.
     - agarre17 (`937c3099`): nueva propiedad `VrToolHeldByTrigger` (~L89-93); en `ReadVr` se quitó
       `if (VrGripDownLeft || VrGripDownRight) IsInteracting = true;` (~L505) y la línea de `IsUsingTool` pasa a
       `aimUse = VrToolHeldByTrigger ? VrGripHeld(VrMainRight) : VrTrigger(VrMainRight) > 0.1f` (~L513-515).
     - sprint18 (`914d576d`): nuevos `SprintCancelled` y `StopSprint()` (~L117-120); en `ReadVr` se borró
       `if (!moving) vrSprintLatched = false;` y el toque del stick prende o apaga el pestillo (~L572-580).
144. **Textos de controles** (antes los tenía Damián; ahora los revisa la PC1: que digan esto):
     - agarre17: el gatillo es el único botón de agarrar (mundo, cinturón, frascos, grimorio, anillo del portal, soporte de la repisa); el
       Agarre, con la herramienta sostenida por el gatillo, dibuja a distancia; el rayo sale de la aim pose. Tocó `GAME_DESIGN`, `GrimoireTexts`
       (filas Gatillo, Dibujar, Anillo, Cintura y Libro), `VrControlsPanel` y las pistas de VR de `PhysicalTool`.
     - sprint18: «Shift (un toque o mantenida: sigue corriendo hasta que te quedás quieto)»; en VR «toque del stick izquierdo mientras
       caminás (sigue corriendo hasta que te quedás quieto, aunque centres el stick; otro toque vuelve a caminar)»; `GrimoireTexts`: «correr
       (sigue hasta parar)»; `VrControlsPanel`: «toque en marcha = correr hasta parar».
     - palancas17: «las palancas se agarran con el grip y se bajan hasta el tope (clic); en PC, E o clic y arrastrar» (en `GAME_DESIGN`,
       palanca «Sin daño»). Ojo: `VrControlsPanel` dice que el Agarre solo dibuja a distancia, pero palancas y perillas se toman con el grip.
     - manos18 (no tocó `GAME_DESIGN` ni `GrimoireTexts`): caminar = mano izquierda, pellizco en el aire y arrastrar (aro visible; más allá
       corre); girar = mano derecha, pulgar arriba y golpe al costado (arriba salta, abajo agacha); teletransporte opcional = señalar con el
       índice izquierdo y pellizcar; el rayo sale de la mano; deshacer, soltar y recargar se enseñan como botones del reloj (los toques en el
       dorso siguen pero no se enseñan).
     - tooltips18: con agarre17, el renglón «[gatillo] Dibujar» de la tarjeta (`ControlHintMath.RowDraw`) debería mostrar `vr_grip` cuando el
       gatillo sostiene la pluma (falta el dato en `SheetContext`).
145. **Pendiente (antes de Damián, ya no se le delega):** el post-proceso de VR con AO y con bloom igual al de PC, adaptativo.

**Para la PC1**

146. **Menú Sandbox (`MainMenu*`):** no deja cerrar el submenú Tutorial/Nexo para volver.
147. **FOV:** +5 o configurable en Ajustes.

### Build intermedia 2 (multiplayer6b, tooltips-primeras18, bolos16, hojear18 + hojear18b, follaje18, terraza18 y espejo18; .md en `pc1/tandas/`)

Instaladas en este orden, un commit por dueño: multiplayer6b (`feb727c2`), tooltips-primeras18 (`4bc96aa5`), bolos16 (`e7502f9b`),
hojear18 (`24279a94`), follaje18 (`147008a8`), terraza18 (`6ec84c55`), hojear18b (`817aa88b`) y espejo18 (`7d4a17c9`), más
`a66d0a0d` con las `.meta` que creó Unity. Ninguno se saltó ni se revirtió. hojear18b quedó después de terraza18 (aplicó limpio encima).
En la PC2 no hubo Build del mapa, Play, capturas, builds ni bake. No hay KI nuevos (el último sigue siendo KI-234).

**Ajustes de la PC2 al instalar:** ninguno de código. La entrada del CHANGELOG de terraza18 y espejo18 la escribió la PC2 con el texto de
su .md. De `Logs/tanda/hojear18/archivos/` no se instaló `VrControlsPanel.cs` de `Tools/pendiente/manos18` (es viejo y deshace agarre17):
se aplicaron los patches sobre el de pc2.

**Tests y mapa**

148. EditMode, filtro con las clases de las tandas: `BodyTurnMathTests`, `HintMemoryMathTests`, `ControlHintMathTests`, `Bolos16Tests`,
     `PageFlipMathTests`, `HeldBookMathTests`, `NotebookTabsMathTests`, `Follaje18Tests`, `FoliageReactionMathTests`, `CrouchRulesTests`,
     `TerraceLayoutTests`, `TerraceRulesTests`, `TerraceCenterTests`, `TerraceCardTests`, `SpawnRulesTests`, `FakeMirrorMathTests` y
     `MirrorPortalMathTests`. En la PC2 dio **92/94**. `BodyTurnMathTests` ya pasa (multiplayer6b). Fallan dos tests mal planteados:
     - `HintMemoryMathTests.TopeCeroNoLimita` (tooltips-primeras18): la segunda línea pide `Pending({Shows 0, Dones 50}, 3, 0) == false`,
       pero con 0 muestras de 3 y sin tope de éxitos la pista sigue pendiente, como dice el código. Pasárselo a tooltips (el caso
       debería tener 3 muestras o más).
     - `SpawnRulesTests.Tutorial_StartsOnTheNorthBalconyLookingEastSoutheast`: espera el rumbo viejo 115; terraza18 lo pasó a 160 a
       propósito (`TerraceLayoutTests` cubre el spawn nuevo). Pasárselo a terraza para actualizar o borrar el test viejo.
     Correr también el EditMode completo después del Build.
149. **Build del mapa** (bloque de arriba): bolos16, terraza18 y espejo18. En el log: `[Espejo] WhaMirror: N objetos, M triangulos aprox.,
     K materiales` (si dice muchos «sin Read/Write» o «sin StylizedLit», avisar a la PC2). Inspector de `StylizedLit` con «SRP Batcher:
     compatible»; compilan `MirrorPane`, `MirrorClear` y `MirrorAvatar` (en la PC2 compilaron sin errores).

**Smoke y harness**

150. bolos16: `HarnessPlaySmoke` con la escena regenerada; tienen que pasar las tres líneas KI-203: «bolos: … B quietos True … con el muro
     va a los B (hecho True)», «bolos con el sello de verdad: … (True/True); … (True/True)» y «atriles de los bolos». Si «con el sello» da
     `realB` False, anotar cuántos B cayeron y dónde quedó la roca. La simulación está en `pc1/scripts/bolos16__simular-bolos.cs`.
151. hojear18/18b: «VR libro en la mano» (ahora también arrastra la hoja) y el nuevo «VR hojear un cuaderno»; si falla, el log
     `[PlaySmoke] hojear (VR): …` dice qué pasó.
152. espejo18: el chequeo del espejo pide «refleja de frente **sin cámaras**» (si la escena es vieja avisa que falta el cuarto reflejado).
153. terraza18: `HarnessTerraceReach` sigue OK (con agacharse y saltar se llega a la bajada) y `HarnessVrTower` aparece en la terraza con
     el radio y la altura bien. follaje18: sin chequeos propios, solo que no aparezca nada nuevo en rojo.

**A mano (PC y Quest; el detalle está en cada .md)**

154. tooltips-primeras18 (PC, antes borrar `hintMemory.v1` o usar el botón): caja → «E: Agarrar» se va tras 3 agarres; puerta → «E: Abrir»
     tras 3 usos; 2 recargas apagan «R: Recargar tinta» en la mira y en el panel; botón «Volver a mostrar ayudas» del Índice; Ajustes →
     «Ayudas de controles» también reinicia estas pistas. Quest: «Agarrar» se va tras 3 agarres con el gatillo. Capturas
     `hud/primeras18_indice_boton.png` y `hud/primeras18_sin_agarrar.png`.
155. bolos16: el papel del ejercicio 2 y su atril quedan junto al pie de la rampa, del lado de la canaleta, sin quedar debajo; los B delante
     del cartel del taller.
156. hojear18/18b (visor): cuaderno con mandos (borde derecho → siguiente; espiral → anterior; esquina → doblez en diagonal), con las manos
     (pellizco en el borde, sin caminar), libro de la biblioteca (stick, esquina, «Aprender» y A/X siguen andando), que no moleste al
     dibujar cerca del borde, pestañas (tocar / apuntar + gatillo; en PC clic) y los glifos ◀▶ del cartel.
157. terraza18 (PC): aparecer con lugar, mirando a la viga, WASD a la izquierda y palanca detrás a la izquierda; C bajo la viga → aviso y
     pararse solo al salir; saltar el muro, entrar al disco por el paso de 234° y bajar por la reja. VR: stick abajo bajo la viga y después
     arriba → «Sin lugar arriba».
158. follaje18 (build): quemar un árbol entero y esperar ~5 min (tronco limpio ~1,5 min, hojas después de 2 min, ya verdes); repetir con un
     árbol apagado a medias. Ojo: un árbol recuperado puede volver a prender.
159. espejo18: en PC a 1–2 m cuerpo entero con sombrero; caminar de costado sin deslizarse; al fondo niebla, no la pared; a más de 4 m o de
     espaldas queda la luna pintada con fundido; desde la puerta no aparece el cuarto copiado afuera. Multijugador (2 clientes o
     `HarnessBots`): el remoto se refleja con su ropa y pose, también a tu espalda, y desaparece sin errores al irse. Quest: las dos vistas
     parejas; **medir OVR Metrics** con el espejo en vista contra el build anterior. E o gatillo sobre el espejo abre Personalizar y el
     reflejo se actualiza.

**Para la PC1** (antes «Para Damián»; a Damián ya no se le delega nada)

160. **Líneas de `PlayerInputReader.cs` que tocó terraza18** (líneas de origin/pc2 45ff2f04; avisarle):
     - L38: doc de `IsCrouching` (ahora solo Ctrl, más el toggle de VR).
     - L61-62: `IsTogglingProne` pasa a `IsTogglingCrouch` (C o clic del stick derecho del mando).
     - L166 y L172-173: se borran `proneAction`, `ProneHoldSeconds` y `crouchKeyHeldAt`; L265-266: se borra la acción «Prone» (cruceta abajo).
     - L303: `crouchKeyAction` suma `<Gamepad>/rightStickPress`; L306: se saca de `crouchAction`.
     - L356, L394 y L406: se borran Enable/Disable de prone y el reset de `crouchKeyHeldAt`.
     - L441 y L455-467: el «mantener C» pasa a `IsTogglingCrouch = crouchKeyAction.triggered; IsCrouching = crouchAction.IsPressed();`.
     - L645: el reset usa `IsTogglingCrouch`.
     Textos de controles que cambiaron (antes de Damián; ahora los revisa la PC1): terraza18 (`GrimoireTexts` «C · agacharse; otro toque, pararse» y «Ctrl ·
     agacharse (mantenido)»; `GAME_DESIGN` sin tumbarse), hojear18/18b (`GAME_DESIGN` cuaderno y libro; `GrimoireTexts` filas «Libro»,
     «Hojear», `BookHintTurn`, `PageHintVr`; `VrControlsPanel` líneas «Hojear»). hojear18 no tocó `PlayerInputReader`.

### Build intermedia 3 (cristales18b, puno19, menu19, glifos19 y opt-faseB-red; .md en `pc1/tandas/`)

Instaladas en este orden, un commit por dueño: cristales18b (`c709fdde`), puno19 (`68f2c6ec`), menu19 (`ce3f09cb`), glifos19
(`83738665`) y opt-faseB-red (`ba1714d9`). Las `.meta` de los archivos nuevos las generó Unity con Refresh y van en el commit de cada
dueño. Ninguno se saltó ni se revirtió. Ninguna pide Build del mapa. En la PC2 no hubo Build, Play, capturas, builds ni bake. KI nuevo:
KI-236 (LOD de remotos sin probar con dos equipos).

**Ajustes de la PC2 al instalar:**
- menu19: `FieldOfViewTests.StepFov_MovesByFive_AndClamps` esperaba 100 para `StepFov(65, 7)`, pero el código (y su doc) toma solo el
  signo de `dir`: un paso, 70. Se corrigió el test. La entrada del CHANGELOG y la línea de `GAME_DESIGN` («B = volver en el menú de VR»,
  «Campo de visión en Ajustes → Video») las escribió la PC2 con el texto del .md.
- glifos19 y opt-faseB-red: entradas del CHANGELOG (y KI-236) escritas por la PC2 con el texto de su .md. De opt-faseB-red solo se
  instaló el LOD; el plan de red por DTLS queda en el .md, esperando el sí.

**Tests**

161. EditMode, filtro: `CrystalShardsMathTests`, `VrGrabInputTests`, `FieldOfViewTests`, `RemoteLodMathTests`, `HintMemoryMathTests` y
     `SpawnRulesTests`. En la PC2 dio **26/26**. Correr también el EditMode completo.
162. cristales18b, captura en Play (PC): `pc1/scripts/cristales18b__capturas.cs`. Tira 3 ráfagas delante de la cámara y saca
     `pc_esquirlas.png` y `quest_esquirlas.png` en `Logs/cristales18b/`. El log tiene que mostrar ~36 esquirlas vivas y ~12 destellos
     vivos. Si los destellos dan `-1`, el aspecto no tiene capa aditiva: avisar a la PC2.
163. opt-faseB-red: `HarnessNetSmoke` y `Run Bots (local)` como siempre; no tiene que cambiar ningún resultado.

**A mano (PC y Quest; el detalle está en cada .md)**

164. cristales18b: cristalizar cajas y esperar el descristalizado. Esquirlas celestes de dos tonos, que giran, con borde claro, destellos
     blanco celeste y en onda (la de opt-romper). En `quest_` y en el visor, sin blanco quemado.
165. puno19 (Quest, mandos): gatillo despacio con la mano vacía → cierre analógico; soltarlo → se abre; con el dedo apoyado sin apretar
     queda abierta. Agarrar de cerca (los dedos se cierran y al pasar la mitad lo toma), a distancia, el grip (mano entera), la pluma del
     cinturón (pinza) y los botones del menú siguen igual; al hacer clic con el gatillo la mano se cierra (decidir si a Tamara le gusta).
     Con dos Quest, el otro ve el puño. Con manos rastreadas, sin cambios.
166. menu19 (PC): Modo Sandbox → pregunta; Esc, «Volver» o un clic en Multijugador a través del fondo la cierran (el último además abre
     Multijugador). Flechas y Enter recorren hacer, saltear y volver. Ajustes → Video → «Campo de visión»: cambia la vista en vivo y queda
     guardado al reiniciar; el zoom con X baja desde ese valor y vuelve a él.
167. menu19 (VR): la pregunta se cierra con B o con «Volver»; B vuelve atrás en créditos, red, ajustes y ayuda, y en la pausa vuelve al
     juego. En Ajustes no aparece «Campo de visión».
168. glifos19 (Quest): agarrar un cuaderno; el cartel dice «Stick ← → o arrastrá la esquina», sin □. Captura
     `Docs/Capturas/hud/glifos19_hojear_vr.png`.
169. glifos19 (PC): Play en Pradera; ver si la consola sigue avisando «Ellipsis… [Nunito SDF]» o «◀ / ▶ was not found» y, si avisa, de
     qué objeto.
170. glifos19: Menú → Jugar en red; el botón de salas dice «Actualizar», sin □, y entra en su fila.
171. opt-faseB-red (A anfitrión, B cliente, mejor B en Quest): hasta 12 m igual que antes; entre 14 y 30 m sin sombra de cuerpo ni de
     gusano y caminando parejo; más de 32 m, dedos quietos; volver → todo cerca sin saltos. Parado a 12–14 m, la sombra no parpadea. A deja
     de mirar a B (a 20 m) y vuelve: B en su pose actual. Espejo: B detrás de A, cerca, se ve en el espejo moviéndose. B cambia de ropa
     lejos y se acerca: ropa nueva y sombra bien. Profiler en el Quest (B y un bot a 5 m y a 40 m): lejos baja a ~¼.

**Para la PC1** (antes «Para Damián»; a Damián ya no se le delega nada)

172. puno19 cambia `GAME_DESIGN` (Controles, párrafo de las manos: el gatillo con la mano vacía cierra el puño) y menu19 suma la línea del
     menú (B = volver en VR; campo de visión en Ajustes de PC). glifos19 cambia `GrimoireTexts.PageHintVr` (← → en vez de ◀▶). Ninguna
     tocó `PlayerInputReader`.

### Build intermedia 4 (post-vr19, opt-faseB-cpu, opt-faseB-red2 y opt-faseB-fisica2; .md en `pc1/tandas/`, scripts en `pc1/scripts/`)

Instaladas en este orden, un commit por dueño: post-vr19 (`515f0ca3`), opt-faseB-cpu (`e5fe5073`), opt-faseB-red2 (`375f13c3`) y
opt-faseB-fisica2 (`fe873039`). Las
`.meta` de los `.cs` nuevos de post-vr19 y opt-faseB-red2 las generó Unity con Refresh; las de opt-faseB-cpu venían en el patch. Ninguno
se saltó ni se revirtió. Ninguna pide Build del mapa. En la PC2 no hubo Build, Play, capturas, builds ni bake. KI nuevos: KI-237 (búfer
de remotos sin probar con dos equipos) y KI-238 (builds del mismo commit).

**Excepción de ProjectSettings (opt-faseB-fisica2):** la PC2 corrió una vez *SpellSimulator/Optimización/Aplicar ajustes de física* y
`AssetDatabase.SaveAssets()`. `DynamicsManager.asset` cambió solo en `m_LayerCollisionMatrix` (par Player↔Debris apagado) y va en el
commit de opt-faseB-fisica2.

**Excepción de RPAsset (post-vr19):** la PC2 corrió una vez *SpellSimulator > Visuales PC > Post VR: AO, bloom adaptativo y sombras
(post-vr19)* (`PostVrSetup.Apply()`). El diff fue exactamente el que describe el .md y va en el commit de post-vr19:
- `Mobile_Renderer.asset`: feature «SSAO VR» (Interleaved Gradient, media resolución, After Opaque, Source = Depth, 4 muestras, Kawase,
  intensidad 0,4, radio 0,3, caída 30, activa) y «Adaptive Bloom» (`AdaptiveBloomRendererFeature`, mismo shader y `PcAdaptiveBloom` que
  PC_Renderer).
- `Mobile_RPAsset.asset`: bias de sombras de 1/1 a 0,5/0,5.
- `ProjectSettings` no cambió.

**Ajustes de la PC2 al instalar:** las entradas del CHANGELOG de opt-faseB-cpu y opt-faseB-red2 y los KI-237/238 los escribió la PC2 con
el texto de su .md. opt-faseB-red2 se instaló con su `.patch` (idéntico a los 5 `.cs` de la carpeta).

**Tests**

173. EditMode completo. Ya pasaron en la PC2: `VrPostProcessTests`, `GraphicsOptionsTests`, `GraphicsQualityTests`, `AdaptiveBloomTests`,
     `FrameBudgetMathTests`, `ShaderPrewarmPlanTests`, `BackgroundSealReadTests`, `VfxPoolTests`, `PoseBufferTests`, `NetPosesTests` y los
     de reconocimiento. Mirar que en la 3080 `BackgroundSealReadTests` (necesita el ONNX) siga en verde.
174. `HarnessCanvasMatrix` (ahora espera la lectura de fondo) y `HarnessPlaySmoke`.
175. **Builds del mismo commit** (PC, APK, WebGL y `Builds/Bot`); después `HarnessNetSmoke` y `Run Bots (local)`: lo mismo que antes (el
     chequeo de la cabeza de Bot2 anda con 100 ms de retraso).

**post-vr19**

176. Capturas antes y después con el harness (`pc1/scripts/post-vr19__capturas_post-vr19.ps1`, o menú *SpellSimulator > Harness >
     Capturas post-vr19*). Para «antes» hace falta un commit anterior a `515f0ca3` con solo `HarnessPostVrCapture.cs` (ver §5 del .md);
     si no da el tiempo, alcanza con «despues». Mirar `resumen.csv`: `min_sobre_max` cerca de 1 en plaza, pradera, lago y torre. Las
     variantes `sin_adapt`, `sombra_x2`, `bias_pc` y `mapa_2048` dicen si la diferencia que quede es del bloom, de la distancia o del bias.
177. Quest, Medio y Alto: AO visible y sin halo en los bordes de las manos; bloom como en PC. Bajo: sin AO. `AdaptiveBloom.TargetLevel`
     tiene que moverse entre zonas (si queda siempre en Indoor, la lectura XR del 1×1×2 no anda: avisar).
178. OVR Metrics (Quest 2 y Quest 3) en Bajo, Medio y Alto. Estimado: Quest 2 ≈3–4 / 6–8 / 6–8 ms; Quest 3 ≈1,5–2 / 3–4 / 3,5–4,5 ms.
179. Lienzos y menús en el mundo en zonas oscuras: si el blanco brilla de más, avisar (la salida es un piso de umbral solo en el visor).

**opt-faseB-cpu**

180. Sello en segundo plano (build de desarrollo con Profiler): cerrar un anillo de fuego, uno compuesto y uno chico; sin pico de
     `SealReader` en el cuadro del cierre, con el log `[Reconocimiento] lectura en segundo plano: …`. Repetir con `-lectura-sincronica` y
     comparar.
181. Presupuestos (Pradera): incendio grande, ningún cuadro crea más de 2 llamas con capas (`BurnEffect.Create`); `FrameBudget.LastAlive`
     no pasa de `MaxAlive` más de una muestra; en VR no más de 4 hechizos activos.
182. Shaders: build de PC en DX12 o Vulkan con `-shaders-grabar`, jugar 5 min con todos los elementos y salir; importar con *SpellSimulator ▸
     Shaders ▸ Importar estados grabados* (comprobar que Unity lo importa como `GraphicsStateCollection`), otro build y ver el log
     `[Shaders] Precalentando: estados sí …`; comparar el primer hechizo de cada elemento con `-shaders-sin-precalentar`.

**opt-faseB-red2**

183. Dos equipos (A anfitrión, B cliente en Quest): B mueve cabeza y manos y en A se ve fluido, todo junto con el desplazamiento; B quieto
     5 s y mueve la cabeza de golpe: arranca enseguida, sin cámara lenta; B con una sola mano seguida: la otra vuelve a la esfera sin
     saltos; B en PC: cabeza y esferas como siempre; manotazo de B a A empuja igual.
184. Build de desarrollo con `NetSession.SimulatedLatencyMs` = 100 y jitter (clumsy, 30 ms): parejo, como mucho un salto chico tras un
     tirón largo.
185. Network Stats Monitor en el anfitrión con B en VR caminando: `NetPlayer` baja ~25–30 % de bytes por segundo; con B quieto, casi cero.

**opt-faseB-fisica2**

186. EditMode `OptFisicaTests` (8, ya en verde en la PC2) y smoke: «el jugador esta en la capa Player (Player) y atraviesa los
     escombros (True)»; piso, escalones, agacharse y terraza como antes.
187. A mano en PC y en VR: romper una mesa y caminar entre las piezas sin trabarse ni ser empujado; caminar, saltar, subir la escalera de
     la torre y entrar al agua igual que antes; agarrar herramientas, papeles y libros igual; el reflejo del espejo sigue apareciendo;
     **el agua y las partículas siguen tocando al jugador** (fuego y agua contra el propio cuerpo, lluvia: chispas y gotas rebotan).
188. En red, con dos PC: los escombros de un crush atraviesan al cliente y el anfitrión no le saca vida por escombros.

**Para la PC1** (antes «Para Damián»; a Damián ya no se le delega nada)

189. opt-faseB-red2 cambia los `NetworkVariable` de `NetPlayer` (saca `headPos`, `headRot`, `mainHandPos`, `secondaryHandPos`; agrega
     `headPose`). Si el brazo del modelo va un poco atrás de la manito de VR, sacar el suavizado de muñecas de `RemoteAvatarPose`.

### Build intermedia 5 (plumas19; .md en `pc1/tandas/plumas19.md`)

Instalada en un commit: plumas19 (`4b2ec91b`). Pide Build del mapa.

190. `MapBuilder.Build()`, Apply Lighting, y commitear lo que regenere: las mallas `ToolPen`, `ToolPencil`, `ToolBrush`, `ToolFlatBrush`,
     `ToolBigBrush` y sus `*Ink`, las plantillas del restocker y `Pradera.unity`. Builds de Quest y PC del mismo commit.
191. EditMode `InkGaugeMathTests` (5) y `BrushRulesTests` en verde (ya lo están en la PC2). El harness de agarre (`HarnessGripMatrix`,
     `HarnessNearGrab`, `HarnessToolDrop`) tiene que dar igual que antes: collider y punta no cambian.
192. **En la mano** (PC y Quest): las cinco plumas se ven y se distinguen (plumín, laca, esmalte y la pluma de ave en las gruesas); misma pose
     y agarre. Tienda «PLUMAS»: las cinco a la vista.
193. **En el cinturón:** entran y salen igual; la pluma de ave de la gruesa, la de cincel y la de cartel no molesta ni atraviesa el cuerpo.
194. **Tubito de tinta:** dibujar hasta gastar: la columna baja (con poca tinta queda un fondito); recargar (R) y vuelve a subir con el color
     de la tinta cargada (normal, poderosa, resistente).
195. **Punta, rayo y trazo:** el trazo sale de la punta del plumín en los cinco grosores; en VR el rayo sigue saliendo por la punta y el
     grosor del trazo es el de siempre.

### Build intermedia 6 (tanda 20; .md en `pc1/tandas/`)

Instalada en 12 commits (11 dueños; esc20 lleva un segundo commit con el arreglo de su test). Piden Build del mapa: laboratorio20 (L20a, L20b,
L20c), mapa-nexo20 y piso-dibujo20.

196. `MapBuilder.Build()`, Apply Lighting y commitear lo regenerado (con `Data/MapBaseline.json`). Builds de Quest y PC del mismo commit.
197. EditMode de la tanda (83/83 en la PC2): `PauseMenuMathTests`, `MirrorWardrobeMathTests`, `FloatSpringMathTests`,
     `BrushbuddyReactionsTests`, `CanvasReachTests`, `LabArcLayoutTests`, `LabL20bTests`, `LabL20cTests`, `MapBoardSitesTests`,
     `TowerMapTests`, `VoicePoolMathTests`, `AudioTests`, `InteractHintRulesTests`, `ClothRulesTests` y `TutorialLecternRulesTests`.
198. **esc20 (PC):** Esc abre la pausa y la cámara viaja a la torre; Esc durante el viaje no hace nada; Esc con la cámara llegada vuelve al
     juego; Esc muchas veces seguidas no deja la cámara en bucle.
199. **espejo20:** PC: E abre y E otra vez cierra; Esc cierra sin abrir la pausa; caminar 2 m hacia atrás lo cierra. Quest: gatillo abre y
     cierra; con la herramienta en la mano, B cierra y la herramienta sigue en la mano; con el vestidor cerrado B suelta como siempre; abierto
     desde 5-8 m no se cierra solo, retroceder 1,5 m sí.
200. **flotar20:** caja y banco flotando: empujarlos, tirarles otra caja y un hechizo de viento: se corren, se inclinan y vuelven, sin
     bamboleo. VR: empujón de palma (sale, se inclina y vuelve casi a su lugar) y tirón (lo trae y queda). Ajustes en `FloatSpringMath`.
201. **brushbuddy-no20:** mojar a Brushbuddy (PC y Quest): cola y lomo quietos, cuello y cabeza dicen que no. Ajustes: `ShakeAngle`, `ShakeSpeed`.
202. **lienzos20 (PC):** hoja con E a la mano; rueda adelante la saca a ~0,9 m y la aleja; clic derecho + mouse la rota; E mantenida o clic
     de la rueda la deja flotando; rueda atrás en el mínimo la devuelve a la mano. Un lienzo de atril sigue a distancia como antes.
203. **lienzos20 (VR):** stick derecho adelante la aleja siguiendo el rayo (vibra), B mantenido la deja fija en el lugar, stick atrás hasta el
     mínimo la devuelve a la mano como tabla. Dibujar en el aire (KI-176) igual que antes. En red, el otro la ve en el mismo lugar.
204. **Audio en copia limpia:** clonar de cero y abrir: los sonidos y la música suenan (desde `10a653ff` ya no son punteros LFS).
205. **audio20:** arranca la intro del OST y después alternan el 2 y el 3; Esc baja la música y cambiar de ventana la pausa; el slider de
     Efectos cambia al instante un fuego que ya suena; un paso no corta un lanzamiento. Escuchar los sonidos nuevos (elegidos por nombre):
     puerta (abrir, cerrar, trabada, destrabada), portales (abrir, viajar, objeto que cruza), romper madera, piedra y tejas, agarrar y soltar,
     salto y aterrizaje, daño, Brushbuddy (alegría y susto), palancas, tinta agotada, nivel y tutorial superados. Los dudosos: `glitch_` del
     susto y `cloth` del salto (se cambian en `AudioSetup` y se vuelve a correr `pc1/scripts/audio20__aplicar-audio.cs`).
206. **L20a:** log del Build `[MapLab] laboratorio en … controles: 21` sin warnings `[MapLab]`/`[WhaProps]` nuevos; smoke «laboratorio 20
     (L20a)» con N ≥ 46 y 0 detrás. A mano: todo en un arco al frente, nada a la espalda y sin el foco que lavaba la vista previa.
207. **L20b:** smoke «laboratorio 20 (L20b)» (N ≥ 24 barras). A mano: los − / + con su barra, la tecla elegida hundida con marco y tilde,
     textos grandes y el LANZAR rojo que late con su leyenda.
208. **L20c:** smoke «laboratorio 20 (L20c)»; sin los warnings `el atril alto no tiene lienzo` ni `sin fantasmas`. A mano: el tablero «Así
     queda tu sello» (no espejado ni girado) con la guía ①②③, la flecha del viento y el aro del fuego en el campo.
209. **Capturas del laboratorio:** `lab20a_*`, `lab20b_*` y `lab20c_*` con el RunCommand de `pc1/tandas/laboratorio20.md` (cambiando el
     prefijo). Mandarlas a la PC2: hay que revisar que ningún texto quede cortado y que el tablero central no tape la pista.
210. **mapa-nexo20:** smoke «tableros del mapa 4/4» y «sin ayuda en reposo y títulos en Lora». A mano: el mapa ilustrado con los sigilos de
     los portales y los 3 tableros nuevos (salida de la torre, lago y Archivo), cada uno con su «Estás aquí»; ninguno choca con puestos o
     faroles. Capturas con `pc1/scripts/mapa-nexo20__MapaNexo.RunCommand.cs` (`Docs/Capturas/mapa_*.png`).
211. **piso-dibujo20:** la mesa larga frente a la escalera, los atriles a 45° con sus carteles en orden (1 a 6) legibles desde 1,6 m, la piedra
     del atril 6 que cae al pedestal con borde, la puerta trabada con candado que cede un poco al empujarla y solo abre con la piedra tirada
     (Q; si no alcanza el impulso 6, bajar `ClothRules.OpenImpulse` solo para la traba) y el cartel corregido de la planta baja.
212. **piso-dibujo20 (smoke y VR):** el smoke comprueba el orden del camino, los 5 papeles a 45°, los 6 carteles y la puerta trabada; en
     `HarnessSpellTest` («puerta+tierra») `thrown_rock` debería seguir abriéndola. En VR, los textos nuevos de los carteles 1, 5 y 6.
213. **Audio y piso-dibujo20 juntos:** la puerta trabada del piso de dibujo suena a pestillo al empujarla.
214. Si algo falla, pasar el log a la PC2 con el nombre del dueño (los .md de cada uno están en `pc1/tandas/`).
215. **laboratorio20 L20d (intermedia 7, `46f57140`):** pide Build (atril y botón nuevos; entra en el Build del punto 196). EditMode
     `LabL20dTests` (31/31 con `LabL20cTests` y `Grimoire*` en la PC2). Smoke: «laboratorio 20 (L20d): grimorio acoplado en el atril en
     Glifos (True), Probar pone el sigilo en el sello (True)», con L20a (rumbo del botón nuevo ≈ −68°), L20b y L20c verdes. A mano: el
     atril con el grimorio acoplado, el botón «Probar» y si el libro se lee bien a 1,25 m (si queda chico, avisar a la PC2). Capturas
     `lab20d_*` con el RunCommand de `pc1/tandas/laboratorio20.md`, más una con el grimorio acoplado.
216. **Tanda 21 (intermedia 8, controles nuevos):** pide Build y Apply Lighting (farol21, espejo21, carteles21, piso-agarre21, fisica21b
     por el muñeco y bolos21 por el atril y el cartel; entra en el Build del bloque de arriba). Commits: controles21 `05907dad`, farol21
     `bdd5ec25`, smoke21 `6f8239a1`, espejo21 `0d630e4d`, carteles21 `cdf2d758`, piso-agarre21 `93bb7345`, fisica21 `27e5019f`, manos21
     `f70fa499`, cinturon21 `6e7cf3be`, munecas21 `9e9a0ae4`, cinturon21-munecas `9329153c`, gamepad21 `a2f5e4e9`, fisica21b `9d2bb1be` y
     bolos21 `a3539508` y bolos21b `2ba85f18`. EditMode nuevos: `Controles21Tests`, `Farol21Tests`, `MirrorSizeTests`, `GrabFloorRulesTests`, `HandReleaseTests`,
     `VrInventoryMathTests` (casos del cinturón), `VrWristWatchMathTests`, `GamepadMapTests`, `Fisica21bTests`, `Bolos21Tests` y `Bolos21bTests`; ajustados
     `VrNearGrabTests`, `ControlSchemeTests`, `VrWorldHudMathTests` y `RemoteLodMathTests`. Smoke: smoke21 (vista de frente y contorno A2),
     fisica21 (KI-193), fisica21b (molino: giro > 1 y balde > 0,3; muñeco del jardín quieto a los 3 s; diagnóstico del vidrio), piso 2,
     cinturón (piezas nuevas) y «bolos con el sello de verdad» con tierra + Orbe (A y B) y bolos21b (pista del Orbe en el ejercicio 1). A mano: lo del bloque de arriba, más **en el sello
     de los bolos, tierra + Orbe saca una pelota de piedra que voltea los bolos A y B**, y en la captura de los bolos el cartel y la plaquita
     nuevos. Calibrar el gesto de las muñecas con `VrWristGesture.LogPoses` (bloque de arriba). Capturas del cinturón en la PC2:
     `Docs/Capturas/cinturon21/` (sin commitear; menú «SpellSimulator/Harness/Capturas del cinturón VR (cinturon21)»).

217. **Tanda 22 (intermedia 9):** pide Build y Apply Lighting (pisos22 por el piso 1, L22a por los botones, farol22, casitas22 y espejo22;
     entra en el Build del bloque de arriba). Commits nuevos: controles22 `8b2bce5b`, cinturon22 `174e02ab`, cinturon22-recuperar `49bcad8c`,
     laboratorio22 L22a `877d19cc` y pisos22 `f066a42e`; antes en main: espejo22 `5ef8c877`, farol22 `f3cd3057`, banderas22 `bb5dc135`,
     destruible22 `565d2743`, casitas22 `52878289`/`2e79e15e` y multiplayer22 `e629e340`. EditMode en la PC2: **1803/1803**. Nuevos:
     `Controles22Tests`, `FloorGuideRulesTests` y el caso de la maqueta en `VrInventoryMathTests`; ajustados `TutorialLecternRulesTests` y
     `LearningFlowTests`. Smoke nuevos: «cinturón VR: el objeto guardado se ve en su funda (maqueta 3D, cinturon22)», «laboratorio 22
     (L22a)» (N ≥ 40 botones, 0 al ras) y el del piso 1 (7 estaciones en orden, 7 carteles, cortina por guion sin candado, atril 7 sin
     plantilla, guía con 6 cuerdas y 7 faroles, sin carteles viejos ni tomo de la tierra). A mano: lo del bloque de arriba. Multijugador con
     bots según `Logs/tanda/multiplayer22.md`. Si algo falla, pasar el log a la PC2 con el nombre de la tanda.
218. **Tanda 22, segunda parte (intermedia 9):** pisos22 v2 `26491736` (piso 2 y estación 1 frente a la escalera; pide el Build del mapa),
     lentes22 `e4aafd92` y brushbuddy22 `5f4e8ad7` (solo código, entran en las builds del bloque de arriba). EditMode en la PC2:
     **1824/1824**. Nuevos: `InkLensTextTests` (11) y `BrushbuddyPoseMathTests` (8); confirmar también `BrushbuddyReactionsTests`,
     `BrushbuddyMotionTests` y `BrushbuddyGrabMathTests`. A mano: lo del bloque de arriba (lentes y Brushbuddy en PC y Quest).

## 4. HarnessTutorials, solo los ejercicios nuevos

- `HarnessTutorials.Run("earth.pulverize", true)` y `HarnessTutorials.Run("earth.crush", true)` (info8). Se espera «N blanco(s) roto(s)» y
  «rompio el blanco». Si da «rompio otra cosa, no el blanco» o «sigue entero», pasarle a info el número o la distancia.
- «Trazá este hechizo» (info4): una corrida de un ejercicio de zona y uno del Archivo, por ejemplo `HarnessTutorials.Run("wind.gust", true)` y
  `HarnessTutorials.Run("archive.levitate", true)`, para ver que la guía con color de sigilo no rompe la medición.

## 5. Commit en main

`git add -- Assets/_Project/Scenes/Pradera.unity Assets/_Project/Art/Generated` más las capturas de arriba, y commit
**«Mapa regenerado en la PC1»** (con el trailer `Co-Authored-By`). Sin ruido del Editor: `OpenXRPackageSettings`, `ProjectSettings`, `.slnx`,
`*RPAsset*`, los `.mat` re-serializados, `Arbol.asset` y los `.wav`/`.ogg`.
