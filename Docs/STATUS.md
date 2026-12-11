---
tags: [doc, estado]
---
# Estado actual (leer primero)

> Una pagina para retomar rapido. Actualizar al cerrar cada hito; el detalle va en CHANGELOG y KNOWN_ISSUES.

## ▶ Cierre del 2026-12-07 (PC2): mundo regenerado en `main`

- **Publicado el 2026-12-08 (`3dd01bd6`):** Meta ALPHA build `1577210045476565` e itch.io `2026-12-08-3dd01bd6`, con las tandas 2B, 3 y 4 de PC2. El Play smoke falla 7 chequeos (KI-214). Sin probar a mano ni en el visor. El Play smoke se corre en modo PC: si el Quest está conectado por Link, apagar «Initialize XR on Startup» de Standalone solo para esa corrida.
- **Publicado el 2026-12-07 12:36 (`75e8480f`):** itch.io `2026-12-07-75e8480f` y Meta ALPHA (build `1576005112263725`, APK 88,8 MB), con todo lo de abajo. Sin probar a mano. Para compilar Quest desde el Editor abierto: plataforma activa **y seleccionada** en Android (si no, `NullReferenceException` en la validación de OpenXR); ver [BUILD_QUEST](BUILD_QUEST.md).
- **PC1, 2026-12-07 mediodía:** integrado `MODELO-PERSONAJES` (avatar local, Damián; en VR falta su tanda, ver [AVATAR_MODULAR](AVATAR_MODULAR.md)). EditMode 965/965 y smoke PASS en Windows. Builds sin actualizar.
- **En `main`** (EditMode 950/950 y smoke PASS): bazar sur, 9 atriles de tutorial encendidos, Brushbuddy ajustado, tiendas y accesorios con modelos nuevos, montañas, escalera de caracol e interior de la torre. itch.io y Quest **no** incluyen esto.
- **Mirar en Play** (nada probado a mano ni en VR): los atriles con trazo torpe (la variante «combinada» falla a menudo en `HarnessTutorials`), tamaño del Brushbuddy, tiendas (veta en postes, costura del cinturón, patillas de los lentes, puesto de suministros en pendiente), montañas y cascada, subir la torre (también tras romper un escalón).
- **Sin colocar:** muebles (mesas, sillas, estantes, cajas, barril, caballetes, mesa de dibujo, canasta, estante del laboratorio), kit de escritura (plumas, pinceles, tinteros, goma, trapo), libretas y bastidores, libro abierto, `SM_Tienda_Sellos` (6,4 m), los dos libros de la torre (arden y se fracturan), varita y espejo.
- **Masa de agua flotante:** solo como parche (`handoff_pc2/FISICAS_masa_agua.patch`); no se activa sin un sí de Tamara.

## ▶ Plan vigente 2026-12-07

- **Leer [PLAN_2026-12-07](PLAN_2026-12-07.md):** resultado de la prueba manual de Tamara (portales OK; Brushbuddy, manos en PC, iluminación a pocos metros y peso de la build Quest 1700 MB por mejorar) y orden de trabajo. **Primer frente: optimizar la build** (KI-166), luego iluminación (KI-165), Brushbuddy (KI-160) y manos en PC (KI-163).

## ▶ Handoffs 2026-12-06 (rama `main`)

- **Traspaso de la última tanda (agua, tutoriales, rama WIP):** [TRASPASO_2026-12-06](TRASPASO_2026-12-06.md).
- **Estado de `main` (2026-12-06 noche, `9c62963`):** integra `pc2` y el bloom de PC; **verificado el 2026-12-07** (compila, EditMode 905/905, smoke PASS; el smoke debe correrse con el Editor en **Windows**, no en Android). itch.io actualizado (`2026-12-07-82dc69e`); Quest ALPHA sigue con la build **anterior** a esos merges. Pendiente en rama `wip/bazar-sur-y-estaciones-tutorial` (bazar al sur + estaciones del tutorial). Tarjetas al día en el Trello.
- **`main` al 2026-12-07 ~04:00:** integra `pc2` y lo pendiente de ARTE/TUTORIALES; mapa regenerado con el bazar sur; EditMode 927/927 y smoke PASS. Estaciones del tutorial apagadas ([handoff_pc1/TUTORIALES](handoff_pc1/TUTORIALES.md)). itch.io y Quest **no** incluyen esto.

- **Empezá por [HANDOFF_GENERAL](HANDOFF_GENERAL.md)**: junta todos los frentes y trae el prompt para un Claude coordinador. Arte: [ARTE_HANDOFF](ARTE_HANDOFF.md).

- **Modelos WHA, Brushbuddy y portales con anillos:** [WHA_MODELOS](WHA_MODELOS.md). Portales y Brushbuddy andan (tests + Harness), **sin probar a mano** (KI-160, KI-162); el resto de los modelos está en Blender sin colocar en el mapa.
- Manos en PC: [MANOS_PC](MANOS_PC.md). Arte: [ARTE_REWORK_PLAN](ARTE_REWORK_PLAN.md). Físicas: [FISICAS_PLAN](FISICAS_PLAN.md).

## Estado 2026-11-27 (rama `main`)

Rework del mapa casi cerrado ([MAPA_FLUJO_PLAN](MAPA_FLUJO_PLAN.md)): hechos todos los pasos salvo el **10** (casitas, en espera de hechizos
que combinen elementos, D34). Lo último (2026-11-26/27, Ale): portal del Archivo (8b), postes con flechas y latido de la etapa sugerida en
el tablero (9), **vida del jugador en Libre** con palanca «Sin daño» en el laboratorio (V), faroles de libros y estandartes de campo que se
prenden al leer (11) y circuito exterior del late game (11b). EditMode 709 y smoke en verde.
- **Lo primero:** recorrer [PRUEBA_MANUAL_MAPA](PRUEBA_MANUAL_MAPA.md) en PC y después en Quest (KI-149) y anotar lo que falle.
- **Trello:** las tarjetas del mapa (MAP-01..08) están en «Por Revisar». Hay conector de Trello en Claude Code.

## Estado 2026-11-23 (histórico, rama `main`)

`rework-mapa` ya está **mergeada en `main`**; se trabaja en `main`. Ese día: auditoría con Antigravity (`Docs/AUDIT/`: informes 01-05, plan urgente, briefs 01-16; tareas cargadas en el Trello «SpellSimulator») y arreglos:
- **Físicas:** viento acotado y enfriamiento (FIS-01/02), agua con varios colliders, flotabilidad y apuntado (FIS-03/06/07), cristalizados, estado estático de `EarthShapes`, buffers 256, limpiezas.
- **Daño en duelo** (PVP-03), **VFX:** `Binarize` HLSL, presupuesto de partículas por calidad/VR, viñeta y post-proceso off en VR, quemado atenuado en muros, culling de ondas de agua.
- **UI/libros:** menú sin resaltado pegado y hover inmediato; **grimorio sólido y empujable** (cuerpo dinámico), sus páginas con stick en VR, modo fijo con B; **lector de libros en VR** (panel + rayo) y gamepad; texto y contraste de libros y grimorio; CanvasPile con cooldown. En curso al cerrar: HUD y menú (UI2-01/02/03/04/10, brief 17).
- **Trello:** las tarjetas hechas están en «Por Revisar». Pendientes y pospuestos: KI-145 y KI-146 en [KNOWN_ISSUES](KNOWN_ISSUES.md).
- **Lo primero:** probar a mano y en Quest (KI-145). Los tests EditMode estaban en 692 (el último ajuste, `Cerca_NoVuelve`, sin re-ejecutar). Flujo de agentes: [HARNESS](HARNESS.md) y `D:/Archivos/Claude/agy-jaula` (ahora admite corridas concurrentes).

## Traspaso 2026-11-19 (histórico) (rama `rework-mapa`) — leer esto primero

**Dónde estamos.** El trabajo vigente vive en la rama **`rework-mapa`** (no en `main`; ver el protocolo y el tracker de [MAPA_FLUJO_PLAN](MAPA_FLUJO_PLAN.md)). Desde el 2026-11-16 se reorganizó el modo Libre por flujo de aprendizaje: torre-tutorial de tres pisos y terraza, Nexo, campo de entrenamiento, laboratorio en la pradera y **el Archivo** (rotonda al sur de la torre, centro en el mundo `(0, −46)`).

**Lo último que se hizo (todo en CHANGELOG, entradas del 2026-11-18/19):**
- **Archivo, entrada: cuatro puestos de bazar** (`Editor/Map/MapRestocker.cs`, raíz `Restocker` de la escena): *Tienda de plumas* (cinco lapiceros con plumas reales de cinco tamaños), *Almacén de lienzos* (nueve pilas de lienzos/libretas reales, L en bahías laterales), *Puesto de tintas* (frascos portátiles de las tres clases) y *Puesto de sellos* (S/M/L vacíos). Todo lo exhibido es un objeto real que se agarra y se repone solo (`CanvasPile`, `DisplayStock`). Detalle en [Archivo/ARCHIVO_PLAN](Archivo/ARCHIVO_PLAN.md#estado-real-2026-11-19).
- **Cinco modelos de pluma/pincel** (`ToolModels`, `BrushRules.Catalog`): pluma fina, lápiz, pincel, pincel plano y brocha. Plantillas `Pen`/`Pencil`/`Brush`/`FlatBrush`/`BigBrush` (las tres últimas con `BrushTier`); repartidas por las mesas del campo y la torre.
- **Libretas:** siempre 8 hojas; la circular (S) ahora tiene hojas circulares (`CanvasFactory.DiscMesh`).
- **Tipografía/estética de UI** ([UI_ESTETICA](UI_ESTETICA.md)): Nunito (HUD y texto general, fuente por defecto de TMP), Lora (libros, grimorio y carteles). Caveat Brush quedó generada pero sin uso.
- **Tutorial de la torre:** piso 1 de tierra, piso 2 con pedestales, rampas arregladas, caballete en A con botón de invertir (otra sesión; ver CHANGELOG).
- **VFX** de fuego, viento, float y levitation; **VR**: cuatro rondas de pruebas de Tamara aplicadas.

**Qué NO está verificado (hacelo primero):** nada de lo reciente se probó a mano con mouse/teclado ni en VR/Quest: agarrar plumas/frascos/sellos de los puestos, ver el HUD y el lector de libros con las fuentes nuevas, el costo en Quest de ~20 lienzos de exhibición con RenderTexture (KI-141). Los EditMode y `HarnessPlaySmoke` **no se corrieron** después de la tanda de puestos (sí compila limpio y hay capturas en Play).

**Cómo retomar:**
1. `git checkout rework-mapa && git pull`; leé `CLAUDE.md`, este archivo, [ONBOARDING](ONBOARDING.md) y la sección «Traspaso» de [MAPA_FLUJO_PLAN](MAPA_FLUJO_PLAN.md).
2. Abrí Unity 6000.3.14f1, esperá la compilación, corré `HarnessTestRunner` (EditMode) y `HarnessPlaySmoke`; corregí lo que falle antes de tocar nada.
3. Si cambiás algo del mapa: `MapBuilder.Build()` (menú `SpellSimulator/Map/Build Pradera`) regenera la escena; **no editar `.unity` a mano**. Los ajustes manuales viven en `Data/MapOverrides.json`.
4. Seguí el «Siguiente» de [ROADMAP](ROADMAP.md) y el tracker del plan del mapa (pasos V, 3…12 pendientes).

**Ruido del Editor que NO se commitea** (Unity lo regenera; si aparece en `git status`, ignorarlo o `git checkout --`): `Assets/XR/Settings/OpenXRPackageSettings.asset`, `SpellSimulator.slnx`, `ProjectSettings/{ProjectSettings,QualitySettings,EditorBuildSettings}.asset`, `Assets/TextMesh Pro/.../LiberationSans SDF - Fallback.asset`, `Assets/Settings/*_RPAsset.asset`.

**Publicación (itch.io):** el build web se hace con `SpellSimulator/Build/WebGL (itch.io)` y se sube con `butler push Builds/WebGL tamara1001/glyphatelier:html5 --userversion <ver>` (butler en `D:\Programas\butler\`, ya logueado). Ver [ONBOARDING §6](ONBOARDING.md#6-builds).

**Publicación (Meta Horizon Store, Quest):** app «Glyph Atelier» (ID 1560841267113443), canal ALPHA. `.\Tools\Quest\publicar-quest.ps1` hace el build del APK con `QuestBuild` (batchmode, en un checkout cerrado en Unity) y lo sube con `ovr-platform-util` (`D:\Programas\Meta\`); el App Secret está cifrado con DPAPI en `D:\Programas\Unity\SpellSimulator-firma\` (nunca leerlo ni copiarlo). Ver [BUILD_QUEST.md](BUILD_QUEST.md).

---

## Estado histórico (octubre 2026)

**Hito:** modo Libre con el plan de la octava tanda COMPLETO (bloques 1-6) y **F0 del multijugador hecho** (preparacion sin red). **F1 (sesion y conexion) casi completa:** Netcode for GameObjects 2.13 + Relay por WebSocket, menu Multijugador, avatar de red y bots de prueba; Ale y Tami la probaron por Internet. **F2 (mundo compartido: objetos fisicos y agarre) hecha y verificada con bots**, tambien con 150 ms simulados. Falta de F1 lo no importante (avatar mas fino, prueba PC-Quest). **F3 (dibujo compartido y hechizos replicados) hecha y verificada con bots** (trazos, lanzamiento, roca replicada, viento del cliente). **F4 (mundo reactivo, portales y suministros en red) hecha y verificada con bots** (portales, fuego del pasto, objetos reactivos, suministros y papel dibujado; limites en KI-121). **F5 hecha en dos lotes:** Duelo 1 contra 1 al mejor de 3 en red (reglas puras, anfitrion autoritativo, HUD, boton «Modo Duelo», arena propia con coberturas y fuente, tinta del servidor y re-lectura de los hechizos del rival; bots 16/16 y 8/8; limites en KI-122). Siguiente: que Ale pruebe F2-F5 a mano con otra persona; despues arena propia, tinta del servidor e IA.
**Tests (2026-10-10):** 473 EditMode (antes 436) (`HarnessTestRunner`) + smoke de Play (`HarnessPlaySmoke`) + matriz de lienzos (`HarnessCanvasMatrix`, 425 chequeos; modos `Only=` RUNE, FOCUSRAY, CHARGE, SPELLS, RUNEJOIN, HALVES, NESTED, PORTAL) + entrada real (`HarnessRealInput`, 30) + red (`HarnessNetSmoke`: local 15, Relay 7, menu 6, desconexion 13) + bots (`HarnessBots`: local, Relay, churn, agarre con/sin 150 ms, dibujo y lanzamiento; ver [HARNESS](HARNESS.md#bots-de-red)). Todo en verde. Ale probo a mano toda la checklist de PC de [TESTING](TESTING.md): en orden. VR/Quest sigue sin probarse (M7).
**Escenas:** `Pradera.unity` (mapa, indice 0; las posiciones movidas a mano se conservan en `Data/MapOverrides.json`) y `Escena.unity` (laboratorio).

**Hecho en la octava tanda ([PLAN_OCTAVA_TANDA](PLAN_OCTAVA_TANDA.md)):** controles nuevos (E agarra/deja en el aire, T grimorio, Esc pantalla+pausa, Tab vista completa), tinta por metro normalizada + cartuchos + clases de tinta + cinturon (V cambia), retardo de lanzamiento con brillo, hechizos con fisica (roca, cristal, agua, viento), runas por material con desgaste y fusion, mitades de cualquier lienzo, circulos anidados, estructuras y 4 portales circulares con identidad de 3 runas, reposicion y reciclaje, 19 hechizos prearmados con descubrimiento, menu de pausa dentro del grimorio.
**Ultima tanda (2026-10-10, prueba manual de Ale, 13 puntos):** signos con efecto propio (crush, collection, billowing, repetition, weave, region), tierra con impacto (muros, puentes, estacas, lanzamiento, Wall Breaker que recorta mallas sin tocar libros ni portales), tutoriales nuevos (taller de piedra y laboratorio del lago), hojas de viento, caldero/barquito, numeros de viento/agua/fuego, lapiz fino, circulo permisivo, trazos del suelo y agarre de objetos grandes. Detalle en CHANGELOG, ADR-037, KI-123/124. **Nada de esto se probo a mano todavia.**
**Siguiente (para quien continue):** 1) probar a mano esta ultima tanda y F2-F5 con otra persona, y ajustar numeros (`RockMath`, `MagicField`; KI-123); 2) reconocimiento de luz/glifos raros que se leen como «viento especial» (KI-124): juntar sellos reales de `persistentDataPath/Sellos` en `Tests/Fixtures` con `expect`; 3) comprobar `wss` en el build WebGL; 4) Quest (M7), arena/duelo pulidos e IA solo si se pide. Diferido con decision explicita: IA rival, Quest/VR, WebGL `wss`. F0 incompleto: KI-118.

## Mapa mental rapido
- Pipeline: `PlayerInteractor`/`PhysicalTool` -> `DrawingCanvas` -> `SpellCaster.Cast` -> `SpellOutputController` -> `MagicField`/`MagicWorld`.
- Inventario: `PlayerInventory` (estado puro, 3 slots + cartuchos de tinta por clase con cinturon) + `PlayerInteractor` (entrada, partials `.Grab` y `.Hints`) + `ObjectMover`/`Holdable` (ADR-033). HUD en `Scripts/UI`.
- Multijugador (preparacion F0): `Core/PlayerRegistry` (en vez de `Camera.main`), `Core/GameClock` (reloj de reglas), `Stroke.OwnerId/StrokeId` + `StrokeCodec`. Los eventos de `SpellCaster` son de instancia.
- Mundo vivo: `SupplyPoint` + `RecyclingStation` + `WorldObjectBudget`, `Portal` (identidad de 3 runas, rutas de 30 s, cruce por trigger), `MapStructures`.
- Mundo: se genera TODO desde `Editor/Map/MapBuilder.Build()` (no editar la escena a mano). Setups: `InteractionSetup`, `FlammableSetup`, `UISetup`.
- Fuego: `GrassFire` (grilla de pasto) + `ElementReactive` (objetos). Reglas de reaccion: `ReactionTable`, `MagicWorld`.

## Controles
Fuente de verdad: `GAME_DESIGN.md#controles` (E agarra / deja en el aire, Q arroja, T grimorio, Esc pausa a pantalla, Tab vista completa, F da vuelta, R recarga, V cambia tinta). Se repite en el texto del grimorio (`Learning/GrimoireTexts.cs`) y en `PlayerInputReader`:
si cambian, tocar los tres (pendiente: generar los textos desde un solo dato).

## Abierto (resumen; detalle en KNOWN_ISSUES.md)
Diferidos: KI-106..109, 114, 117, 118 | Volumenes de musica/efectos sin cablear (KI-094) | UI y grimorio solo PC, no VR (KI-095, KI-054) | Quest sin medir (KI-049, KI-085) |
efectos de 6 glifos | fuente serif (KI-093).

### Lo que queda abierto de verdad (2026-12-10, tanda 30)
- Smoke completo en PASS y EditMode 2204/2204 tras integrar la tanda 30 (puente, bolos, hechizos propios, teclas, Brushbuddy, manos de PC y pose de la pluma como data, espejo, dibujar en terreno/mesas/espejo, laboratorio con grimorio fijo, torre, tutoriales externos rediseñados, física del viento/lago/cascada, juguetes con joint agarrables).
- Libros: solo «Los cuatro elementos» está rehecho; los otros 14 esperan que Tamara apruebe el libro de prueba (sesión libros30).
- Todo lo de VR/Quest (KI-153, 156, 172-179, 186-193, 210) y lo de dos equipos (KI-236..239, 221) sigue «falta probar en el visor». Nada de la tanda 30 se probó a mano ni en el visor.
- Aviso de versión de red (KI-238): probar con dos builds distintas y subir `NetLinkMath.ProtocolVersion` cuando cambie la red.

## Reglas de trabajo (aprendidas)
1. Un tema por pedido; los rediseños empiezan con un plan de media pagina aprobado.
2. Antes de implementar, correr los tests; despues, `HarnessPlaySmoke`. Un chequeo nuevo por cada sistema nuevo.
3. Delegar tareas a asistentes de IA solo con especificacion cerrada y archivos propios; revisar siempre el resultado con los tests.
4. Docs obligatorios por commit: CHANGELOG y, si aplica, KNOWN_ISSUES. El resto, solo si cambia lo que describe.
