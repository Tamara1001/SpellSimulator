---
tags: [doc, changelog]
---
# Changelog

Entradas más nuevas arriba. Una por tarea/commit relevante: fecha, qué, por qué, docs tocadas.

## 2026-12-25 — Modelos más livianos (modelos31, PC2)

- **Faroles, plumas y tinteros:** farol de ~930 a ~325 triángulos; plumas de 1.100–1.560 a 298–356 mientras nadie las sostiene (`RestingModel` pone la completa al agarrarlas, también en red); tintero fijo de 1.812 a 370. Calculado para el mapa: unos 117 mil triángulos menos. Se rehacen con `Tools/Blender/WHA/livianos.py`; láminas en `Docs/Capturas/modelos31`. **Necesita regenerar el mapa.**
- **Props viejos rehechos:** mesa de herramientas del laboratorio (`SM_Mesa_120x50`, faltaba), libros, maceta, vela, pesa, atriles de libro, portaplumas, carteles, flechas, sellos, peñascos y la cueva por fuera. Mismos pivots, medidas y colliders; si falta un FBX se usa el de antes. Suman algunos triángulos por pieza. Se rehacen con `Tools/Blender/WHA/props31.py`.
- **Mapa de la torre:** el dibujo y los nombres pasan a una textura (`tex_mapa_valle.png`, la pinta `MapBoardPaint`); de 132 objetos a 3 por escena, más una capa para lo que se mueve. La leyenda entra entera en la hoja clara (la última fila caía sobre el borde) y el arroyo se corta en el recuadro.
- **Laboratorio:** marcos, placas, canales y estacas van en la malla de su mueble; una sola marca de elegido por fila y una sola placa encendida por tablero.
- **Avatar:** el cuerpo pasa de 15 mallas a 3 (cuerpo, cara y pelo) con los mismos huesos y aspecto; ropa y piel salen de una textura de paleta (`AvatarPalette`). Si falta el modelo nuevo se usa el de antes.
- **Manos nuevas (manos32):** `Resources/VR/FPS_Arms_VR_Cartoon.fbx`, con el estilo del juego y la mitad de triángulos, en PC, VR y las de los demás jugadores. Mismos huesos, pose y clip que las de antes; para volver, `VrArmsRig.ModelResource`.
- **Manga (manos32):** la piel ya no asoma. La manga era un círculo con el radio promedio de una muñeca que es ovalada; ahora es el óvalo que encierra toda la piel que queda adentro (`SleeveFitMath`, tests `SleeveFitMathTests` y `VrFloatingHandsTests`). Las manos nuevas tienen la muñeca más fina y sin caras plegadas.

## 2026-12-25 — Los jugadores se pegan, se tiran cosas y se agarran del brazo; manos de PC con manga; itch.io (fisica31, manos31, PC2)

- **Jugadores (KI-255):** los golpes llegaban, pero el freno de `PlayerMovement` los anulaba en 0,1 s. Ahora un golpe deja al jugador tambaleando o en el aire un momento (`KnockMath`, `PlayerMovement.Knock/Blown/Tow`). El manotazo de VR se mide en el puño y respecto del propio cuerpo (caminar no pega). En PC, clic empuja y E agarra del brazo (`PlayerInteractor.Players`). El brazo agarrado se mueve en todas las pantallas (`NetArmGrab`, `ArmReach`, `NetArmReach`); tirar arrastra, saltar zafa. Ráfagas y viento fuertes también se lo llevan.
- **Cambia la red:** todos tienen que jugar con la misma build.
- **Manos de PC:** cada una se ve solo mientras agarra algo, cortada en la muñeca y con manga como en VR.
- **itch.io:** portada, banner, hero, logo, favicon, imagen para redes, fondos, capturas, descripción en español e inglés y pasos para subir, en `Docs/Itch`. Se rehacen con `Tools/Promo/armar_itch.cjs`.
- **Textos que se salían de su cartel o botón:** el cartel de la palanca de saltear el tutorial (y los 7 avisos de paso salteado) ya no pisa su ícono; la leyenda de encima de LANZAR tiene tarjeta propia y va en dos renglones; las lecturas del laboratorio, las estacas y las placas de las lentes ajustan la letra a su lugar (`TextFitMath`, `WorldTextFit`: al cargar la escena y al cambiar el texto). No hace falta regenerar el mapa. `Tools/medir_textos.mjs` mide todos sin abrir Unity: de 31 salidos y 8 sobre su ícono, a 0.
- **Herramientas:** `Tools/Offline` (compilar y probar sin Unity) y `Tools/Auditoria` (medir modelos). Docs: `AUDITORIA_MODELOS`, `PASAR_A_OTRA_PC`. Créditos completos en `NOTICE.md`.
- Tests: `KnockMathTests` y ampliación de `PlayerContactMathTests`. **Sin probar en juego:** pasos en `handoff_pc2/PC1_PENDIENTE.md`, tanda FISICA31.

## 2026-12-17 — Auditoría de diseño: papel mate, puestos en el estilo, partículas y llamas con tope (auditoria-look, KI-253, PC2)

- **#7** El papel de los lienzos (`Canvas.mat`) pasa de URP Lit (PBR, especular y reflejos) a URP Simple Lit mate: misma tinta, sin brillo blanco en ángulo, menos costo con el papel llenando la vista. Lo hace `SimpleLitMaterials` desde el `MapBuilder.Build` (mismo asset y GUID).
- **M3** Las piezas de primitivas de los puestos del bazar con un URP Lit liso pasan a color de vértice sobre `Stylized.mat` (`PaintedPrimitives`: contorno de tinta, detalle y sombras del estilo, SRP Batcher). Los que se tiñen o se encienden en runtime (ventanita de tinta, grabados de portal, brillos de runa y tintero) pasan a Simple Lit.
- **#17** Partículas de hechizo con tope de tamaño en pantalla: un cuarto de la vista en el visor (`ParticleScreenCap`).
- **#13** Tope de llamas visibles: con muchos objetos ardiendo solo los 8 (visor) / 16 (PC) más cercanos muestran llamas y humo (`FlameCapMath`, reparto cada 0,25 s con histéresis); el resto se ve con el carbón y las brasas del shader. Argumentos `-sintopellamas` / `-sintopeparticulas` para medir A/B. Tests: `FlameCapMathTests`, `SimpleLitRulesTests`. Build, capturas y medición en la PC1: `Docs/handoff_pc2/PC1_PENDIENTE.md`; detalle en `Logs/tanda/auditoria-look.md`.

## 2026-12-17 — Rendimiento: quick wins de la auditoría de diseño (auditoria-quickwins, PC2)

- Ticker único para `Respawnable` (ronda de 32 por paso) y el acarreo de `Movable`; herramientas, carteles, faroles y props prefracturados ya no corren `Update` mientras no trabajan; CCD solo en lo chico (especulativo en el visor); botones del laboratorio sin escribir la tapa cada cuadro; papel y plumas vuelven al SRP Batcher (sin MaterialPropertyBlock permanente); cola de spawn con presupuesto para exhibidores, reposición y pilas de lienzos; trazo en lote (vivo, red y grimorio); UI de VR con profundidad memoryless y tarjetas ocultas sin panel activo; sin cámara de espectador en el visor; logs del mundo reactivo y panel de depuración solo en desarrollo.
- Filas #2, #4, #5, #6, #9, #10, #16, #21, #22 de `Docs/handoff_pc2/auditoria/diseno_optimizacion_2026-12-17.md`. Qué medir en la PC1: `Logs/tanda/auditoria-quickwins.md`.

## 2026-12-17 — Application SpaceWarp en el visor (spacewarp, KI-253, PC2)

- Fila **«SpaceWarp»** en Ajustes › Rendimiento › Imagen (solo visor; Sí en Bajo y Medio, No en Alto; se esconde si el visor no lo soporta). `AppSpaceWarp` lo prende con la feature «Application SpaceWarp» del paquete OpenXR (sin SDK de Meta), le pasa la pose del rig cada cuadro y lo apaga dos cuadros en cada corte de cámara (teletransporte, reaparición, portal, duelo, escena nueva). `MotionVectorReset` quita la estela de lo que salta (reaparece, pasa un portal, se pega a la mano, Brushbuddy).
- Pase `XRMotionVectors` (vectores + profundidad) en `StylizedLit` (con el ensanche del contorno de tinta), `StylizedFoliage`, `Impostor`, `GrimoirePage` y `MirrorSurface`; transparentes y partículas sin pase (recomendación de Unity/Meta). Banco `-gfxbench` con casos `*-asw`. Settings y medición en la PC1: `Docs/handoff_pc2/PC1_PENDIENTE.md`; detalle en `Logs/tanda/spacewarp.md`.

## 2026-12-17 — Visor: Baja sin brillo ni post y Media al 90 % (KI-253, decisión de Tamara)

- Visor en Baja: sin brillo (bloom), HDR ni post-proceso (~5 cuadros medidos); los brillos siguen con el camino LDR de `StylizedLit` y URP puede dibujar directo a la imagen del visor. Se puede volver a prender en Ajustes.
- Visor en Media: escala de render 90 % (antes 100 %; ~19 % menos píxeles). La fila «Escala de render» del visor suma la opción 90 % (70/85/90/100/115): un ajuste personalizado guardado de 100 % o 115 % se corre una opción para abajo.
- Tests: `VrPostProcessTests`, `GraphicsOptionsTests`.

## 2026-12-17 — Shader liviano del visor y arreglo del magenta (quest-shader, KI-253/KI-254, PC2)

- `StylizedLit` con keyword `_STYLIZED_LITE` (visor Bajo/Medio, navegador Bajo; PC nunca): una sola muestra del detalle triplanar (antes muestreaba las dos ramas), roca y tejas sin mapa de normales, `pow` de la curva de luz por 2 MAD, ambiente SH por vértice, rim en half y brillo solo si el vértice brilla. El contorno se conserva.
- Pase `InkOutline`: niebla por vértice; global `_InkFadeOverride` (xy corte en m; z = 1 descarta el casco lejano antes de rasterizar). `ImpostorField` lo usa para que la tinta real termine donde arranca el impostor.
- KI-254 (magenta en el Editor con Android): arreglado en el shader. Banco `-gfxbench` con casos lite/completo y cortes de tinta. Detalle y palancas siguientes (foveated en Legacy con Vulkan) en `Logs/tanda/quest-shader.md`.

## 2026-12-17 — Impostores lejanos con la tinta pintada (impostores, KI-253, PC2)

- Idea de Tamara: conservar el contorno. Árboles y rocas lejanos (16 firmas, 205 de 217 objetos) pasan a impostores de hemi-octaedro (36 vistas, 160 px) horneados con su material y el pase `InkOutline` real; cerca sigue el objeto real. Cambio por distancia y calidad (visor 22/30/40 m) con tramado, sin LODGroup (`ImpostorField`, `ImpostorMath`, shader `SpellSimulator/Impostor`).
- Horneado (GPU) solo en la PC1: SpellSimulator › Map › Impostores. Sin hornear todo queda real. Estimado desde el nexo en Quest: 438 renderers de árboles/rocas → 38 reales + impostores. Atlas ASTC ~13 MiB. Diseño y riesgos en `Logs/tanda/impostores.md`.

## 2026-12-17 — Revisión de bugs y CPU (bugs-cpu, PC2)

- **Bugs:** `GraphicsBench` reponía el MSAA del primer caso en todas las pruebas (las cifras de KI-253 por nivel salieron sesgadas: volver a medir); cerrar Ajustes esperando una tecla dejaba la próxima tecla asignada sin aviso; el libro en la mano no se volvía a abrir si la mano se destruía con él abierto; lo cinemático que se soltaba dentro del agua no flotaba; la fuente del duelo se levantaba entera con un chorro; el grimorio destruido a mitad de un renombre dejaba al jugador sin moverse (y `LabCopy` sin limpiar); un guardado cortado de hechizos propios dejaba la biblioteca vacía (ahora se lee el `.tmp`); abrir y cerrar el menú en el mismo segundo pisaba la toma grabada.
- **CPU por cuadro:** sin `GetComponentInParent` en cada golpe del rayo VR, sin `GetComponent` por cuadro en `VrArmsRig`, sin string de `LayerToName` al dibujar, sin `TryGetComponent<NetBody>` por paso de física en clientes, `FarFreeze` sin armar la descripción, `SetInkPass` sin recorrer todos los materiales cargados.
- Detalle, dudosos y pasos para la PC1 en `Logs/tanda/bugs-cpu.md`.

## 2026-12-17 — Brushbuddy: el cuello no se pliega al mirar arriba (buddy-cuello, PC2)

- **Causa** (Tamara: «al mirar hacia arriba se veía bug su cuello»): quieto y mirándote, el cabeceo se sumaba en un solo hueso. Spine_6 llevaba erguido (62°) + parado (18°) + «te vio» (10,8°) + mirarte (7,5°) = 98° en una articulación, y la cabeza solo deshacía una parte. Reproducido en Blender con la malla y los pesos reales: desde 85° la nuca se aplasta (a 98°, 13 triángulos; girando la cabeza, 18) y la cabeza quedaba a 112° del piso, echada 22° para atrás, en 4 y en 2 patas. Los pesos B-spline aguantan bien hasta 80°, así que el FBX no cambia.
- **Arreglo** (`BrushbuddyPoseMath.LimitNeck`): Spine_6 dobla como mucho 80° (`NeckJointMax`) y lo que sobra lo dobla la cabeza (hasta 60°, `HeadJointMax`). La cabeza no pasa de 105° del piso (`HeadWorldMax` = vertical + `LookPitchMax`). Agacharse, el susto y colgar de la mano no cambian. `BrushbuddyRig` arma primero el cabeceo de todos los huesos y después las rotaciones. El eje del giro del cuello usa el cabeceo real (antes solo el de pararse: mirando arriba se torcía hasta 15°).
- Medido después: 0 triángulos aplastados en las 6 poses (4 y 2 patas; quieto, mirando arriba y mirando arriba con la cabeza girada 60°). Antes y después en `Docs/Capturas/bugs/brushbuddy_cuello_antes_despues.png` (Blender Workbench, sin materiales). Tests: `BrushbuddyPoseMathTests` (+4). **Falta verlo en Play y en el Quest** (KI-160).

## 2026-12-14 — Red en el Quest, tomas grabadas en el visor, medición gráfica y aspecto por defecto (red31)

- **Rendimiento del Quest (KI-253):** MSAA del visor por nivel (Baja 1x, Media 2x, Alta 4x; antes 4x fijo, ~15 cuadros) y el pase de contorno del material se apaga con el contorno en «No» (~7 cuadros; en el Editor no se toca para no escribir el .mat). Banco `-gfxbench` con los casos que importan. Se probó ocultar objetos chicos lejanos: ~1 cuadro, descartado.
- **Red:** PC y Quest van por DTLS (UDP) y reintentan una vez por WebSocket si falla; la web sigue por WSS. Las dos conviven en una sala (`NetSession.WithFallbackAsync`, `NetLinkMath`). Antes el Quest entraba y a los ~10 s se rendía. Probado: Quest (cliente) en sala de la PC, 98 s y 200 s sin cortes. Sin probar: dos visores.
- **Web:** con sala abierta y la pestaña oculta, un Worker mantiene el juego (`BackgroundKeepAlive`). **Sin probar en el navegador.** `-botwss` fuerza WSS en el bot.
- **Trailer:** `VrTakeRecorder` graba en el visor cabeza, mandos, manos, posición y agarres (`-grabar` por adb o `grabar.txt`), en `tomas/*.vrtake`. Se bajan a `Recordings/` y la toma usa esa ruta como `input` (con `inputFrom`). Probado con el bot: la repetición terminó en el mismo punto. Sin probar con manos, botones ni agarres.
- **Medición:** `-gfxbench` recorre lugares y ajustes y escribe `[GfxBench]`; `-gfx "preset=1,Bloom=0"` fuerza ajustes sin guardarlos. Resultados en KI-253.
- **Aspecto por defecto:** pelo negro corto, túnica crema, capa y sombrero verde azulado (falta que Tamara confirme los colores).
- Excepción al cerrar el juego en el visor (`VrHandSkeleton.OnDestroy`). EditMode 2210/2210. Smoke sin correr. Docs: KNOWN_ISSUES (KI-253, KI-254).

## 2026-12-14 — Libros: más texto con vida, más dibujitos y sin «Colofón» (libros31)

- Los 15 libros de la biblioteca tienen apertura, texto de la maestra por glifo (`how`), nota al margen cada tanto (`tip`), parientes (`related`), consejo de cierre (`outro`) y emblema (`emblem`) en `Data/Lore/glifos.json` (campos opcionales; el texto corto `text` sigue para el grimorio). Borrador y script de fusión en `Docs/libros_borrador/`.
- Lector de PC (`BookReaderUI`, `SpellUI.uss`, `Hud.uxml`): letra más grande (cuerpo 27 px, título 44 px), emblema del libro junto al rótulo, miniaturas de parientes y «Se usa en» (sellos de hechizos de ejemplo), índice ilustrado, nota de la maestra con sello y color del libro. Páginas de hechizos y portales muestran los glifos que usan; las de hechizos, la pista del hechizo.
- Se quitó el «Colofón / Fin del tratado»: la última hoja es «Lo que aprendiste» con lo del libro dibujado, un consejo y el libro que sigue. La portada dice «LIBRO», no «TRATADO».
- VR: la nota al margen se suma al texto de la hoja; las miniaturas y el tamaño de letra en VR quedan pendientes.
- `LibraryBook.SetBook` limpia el cache del libro (útil para el harness).

## 2026-12-10 — Torre: plumas, cartel de la piedra, sin sellos ni mapa en la salida (torre24)

- Plumas: en el piso de dibujo quedan dos (atril del sigilo y atril de la piedra) y en la planta baja una a cada lado del caballete de la puerta (antes una por atril). Los tutoriales externos conservan su pluma por estación (`MapTutorialStations`). El chequeo `plumas26` del smoke pide dentro de la torre una pluma a < 12 m y en el mismo piso.
- Cartel `Note_Tutorial_Stone` («Tirá la piedra / [Q] arroja lo que tenés en la mano: ¡a la puerta!») sobre la puerta de madera del piso 1, con textos de VR (mandos y manos) y icono `obj_rock`.
- Se sacaron el sello M de la mesa de la planta baja y el tablero del mapa `TowerMap_TowerExit` junto a la torre (el generador borra los viejos).
- Sogas del piso 1: al cumplirse la estación se hunden en el piso en 0,8 s (sin collider desde el primer cuadro) en vez de desaparecer de golpe (`TutorialFloorGuide.SetRope/TickDrops`); ver KI-252. Docs: KNOWN_ISSUES, CHANGELOG.

## 2026-12-10 — Dibujar en el suelo, las mesas y el espejo (dibujar30, KI-251)

- **Cualquier sólido estático se puede dibujar** (`Inscribable.FindFor`, calcomanía achicada a su cara): mesas, rocas, árboles, paredes de estructuras. Antes solo lo marcado a mano.
- **El trazo en el suelo ya no se corta** al salir del cuadro de la calcomanía ni en cuestas: el punto sale de la superficie bajo el puntero y el trazo en curso sigue sobre ella (`PhysicalTool.TryShootRay(..., stroke)`).
- **Espejo:** se puede dibujar; la tinta queda 6 mm sobre el vidrio (`MirrorInkMath`, `Inscribable.TryMirrorDecal`). No se tocó el render del reflejo.
- `HarnessDrawSurfaces` (mide empezar/cortar en una grilla del mapa, mesas y espejo), chequeos `dibujar30` en el smoke, `MirrorInkMathTests`. Docs: `KNOWN_ISSUES.md` (KI-251), `GAME_DESIGN.md`.

## 2026-12-10 — Física general: viento, puente, corriente de la cascada y lago reactivo (fisica30)

- **Viento:** masa efectiva (`WindMath.EffectiveMass`) para que lo mediano se mueva sin que lo pesado vuele; `MagicField.WindVelocityAt` expone el aire de un hechizo en un punto.
- **Puente colgante:** se hamaca con el viento de costado (`BridgeSwayMath.WindSwayTarget`, `MaxWindSway` 0,28 m, giro limitado a 14°).
- **Agua:** `WaterCurrentMath` (corriente de la cascada hacia el fin del lago) y reacción de `WaterVolume` a los hechizos de agua (olas, nivel, arrastre de lo que flota).
- Chequeos: `HarnessPhysicsWorld` en el smoke y `PhysicsWorld30Tests` (EditMode). Medido en Play: caja de 5 kg 3,3→4,4 m y de 20 kg 1,3→2,9 m en 0,8 s; puente 0,28 m de vaivén con 9 m/s; jugador +1,3 m en 2 s con la corriente; lago +16 cm. EditMode: 2202 verdes, 2 fallas ajenas (`EarthCrushLessonTests`). Docs: KNOWN_ISSUES (KI-247).

## 2026-12-10 — Tutoriales externos: fase B de rediseño (tutoext30, aprobada por Tamara)

🟢 `hecho 2026-12-10` (medido: harness 2/2 en wind.pull, toy.whirl, toy.breath, toy.wall, water.jet, toy.downpour, toy.wave y toy.boats; EditMode 2204 verdes; smoke PASS) — **Viento:** la Ráfaga queda en `wind.gust` y el aro; con farolito se suma **Viento que agarra** (`wind.pull`: traer las hojas del pasto, que ahora llevan el perfil «Hoja de viento» porque el pull solo atrae materia del mismo elemento; papel parado encima de ellas) y tres juguetes con su tablita «Probá: …»: **Remolino** (`toy.whirl`, caja B; papel acostado: Vortex/Fan solo actúan a ~1 m del sello), **Aliento de viento** (`toy.breath`, las plumas de la mesita; `AimLift` 55°) y **Muro de viento** (`toy.wall`, caja C, papel acostado). **Agua:** el laboratorio se pega a la orilla (`FindLakeside` arranca en k 1,38 en vez de 1,7); `water.jet` pasa a tener atril con farolito y lleva los barquitos; juguetes **Aguacero** (`toy.downpour`, apaga el fuego del barril) y **Ola** (`toy.wave`, los barquitos); `toy.boats` se define ahora en el marco del laboratorio. Los sellos con signos girados o mezclados (Remolino, Muro, Ola) se dibujan con los trazos de la receta (`TutorialChallenge.DrawFromRecipe` → `SealPage.recipeId` → plaquita, plantilla y harness). Tests: `LearnedSealPlanTests`/`TutorialChallengesTests` al día (11 juguetes); smoke `CheckTutorialPhaseB30`. Arreglo de `EarthCrushLessonTests` por la piedrita acostada. Pin de `WaterLab` en `StructureSitesPinTests` a (-42,271; -1,925). Ojo: el harness no repone las cajas entre ejercicios (el muro deja la C lejos y `toy.ring` falla si corre después; solo, 1/2 con la ideal bien). Fuera: la boya «al otro lado» y «subir el nivel del lago» con el aguacero quedaron fuera (dependen de fisica30).

## 2026-12-10 — Tutoriales externos: fase A de bugs (tutoext30)

- **Hojita del sello (`SealPlaque`):** ya no se espeja en X (se veía el sigilo al revés) y la tinta es proporcional a la hojita (0,7 × el ancho guía de un papel de 26 cm, mín. 1,6 mm) en vez del ancho del lienzo de 55 cm.
- **Tablitas «Probá: …» de los juguetes:** corridas a la izquierda de la hojita; centradas quedaban detrás del parante del caballete y el texto se cortaba.
- **Fogata (`toy.campfire`):** una columna sola desvía el chorro 55° hacia el «arriba» del papel (medido: dir local arriba 0,82 / normal 0,57). Campo nuevo `TutorialChallenge.AimLift`: el papel se baja ese ángulo y el «arriba» se toma adelante; chorro a 1° de la leña, la leña prende.
- **Aro (`toy.ring`):** el papel estaba de costado apuntando al centro del aro (la caja C quedaba 2 m fuera del eje). Ahora detrás de la caja C, en la línea del aro, apuntándole a la caja (`AimOf` con blancos); la caja pasa por el aro (el harness cuenta con `RingCounter`).
- **Piedrita del Taller (`earth.pulverize`):** un aplastar (peso 0,4, golpe de 0,32 s, alcance 1,3 m) no pasaba de integridad 1,00 contra Piedra (resistencia 3). Perfil nuevo `PiedraSuelta.asset` (resistencia 0,3, lo crea `MapTutorialStations.LooseStoneProfile`) y papel acostado a 60 cm: se rompe.
- **Dispersión de fuego al muñeco (`fire.embers`):** verificado, prende `FireTarget_Dummy_FireField`.
- `HarnessTutorials`: informa integridad/perfil, origen y dirección del chorro, quién se prendió y el fin del recorrido de la caja del aro. Smoke: `CheckTutorialExternal30`.
- **Pendiente (otra sesión):** `toy.bridge` y `toy.windmill` no se mueven con la ráfaga (fisica30: fuerza del viento). Los atriles de agua (`water.*`) no se ofrecen (Fase B).

## 2026-12-10 — Manos de PC con el cuerpo y pose de la pluma como data (manos-pc)

- **Manos ancladas al cuerpo:** `VrArmsRig.FollowPc` usa un marco del cuerpo (giro con inercia, 35 % de la inclinación con topes) en vez de la cámara; los puntos de agarre van con él (lo agarrado sigue a la mano). Idle sutil: respiración, vaivén mínimo y dedos que se relajan (`HandToolPoseMath`, `VrGripPose.Drive`). Se mantiene el balanceo al caminar.
- **Pose de agarre como data:** `ToolGripPose` (nuevo ScriptableObject) + campo `ToolDefinition.grip`; `Data/Tools/Agarres/Pluma.asset` para Lapiz y Pincel. `PhysicalTool.PlaceInHand` y el rig de PC la leen; se borraron los ángulos de `PenGripMath` de PC. Ventana **SpellSimulator/Manos/Posar herramienta** (`ToolGripPoser`) para retocarla a ojo; pose acomodada con capturas (pinza de pulgar e índice cerca de la punta, cuerpo en la membrana hacia la muñeca, punta adelante y abajo).
- Harness `HarnessHandsView` (capturas arriba/frente/abajo y pluma), `PlayerLook.SetPitch`, `VrArmsRig.PcHandsInView`. Tests `HandToolPoseMathTests`; smoke: manos con el cuerpo y pose desde el asset. Docs: KNOWN_ISSUES, HARNESS.

## 2026-12-10 — Espejo: se ven la mano y lo agarrado, y las cajas sueltas (espejo30)

- **Causa:** el espejo falso (`PlanarMirror`, sin cámaras) solo copiaba los cuerpos registrados en `MirrorSubjects`. Lo agarrado y los objetos sueltos no cuelgan del cuerpo, así que nunca se reflejaban; y en PC la mano vacía del cuerpo colgaba al costado (solo iba a la mano de primera persona si llevaba algo), por lo que el reflejo no mostraba la mano levantada.
- **Arreglo:** `MirrorSubjects.Held` (lo llena `PlayerAvatar.UpdateReach`, PC y VR) + barrido cada 8 cuadros de cuerpos físicos no cinemáticos en una caja delante del vidrio (máx. 8 copias, se borran 5 s después de dejar de pedirse). Reutilizan `MirrorAvatarCopy` (sin cámaras ni texturas). `MirrorMaterials.Avatar` ignora materiales sin albedo (texto TMP, partículas). En PC el cuerpo sigue siempre la muñeca de los brazos de primera persona (`VrArmsRig.LocalPc/TryGetPcWrist`). La vista normal no cambia (capas intactas).
- Smoke: chequeo `espejo (espejo30)`. Docs: KNOWN_ISSUES.

## 2026-12-10 — Colgantes: dummies, banderines y molinetes se agarran del punto tocado (colgantes30)

- Lo que cuelga de una joint (bisagra, resorte con límites: puertas, dummy, banderín, molinete, veleta, manga, ropa, aro, molino, carillón) ya no se lleva «por el centro» ni se le fuerza el giro. `ObjectMover` detecta `ObjectMover.IsSwing` (cuerpo dinámico con `Joint`) y lo toma **del punto tocado** (PC y VR): tira con una fuerza en ese punto hacia la mira (`SwingPull`, aceleración acotada) y deja que la joint decida; se inclina/gira, vuelve solo al soltarlo y una caja o el viento lo mueven igual. Conserva gravedad y amortiguación, no se deja flotando (clic de la rueda / B no lo fijan) y en VR nunca va a la mano ni sigue al mando con su pose (`PrefersRemote`).
- `MapSwingGrab.Apply` (después de `MapTutorialStations`) le da `Movable` a los cuerpos con joint de `WindGarden_*`, `WindField_*`, `Dummy*`, `Banner*`, `Pinwheel*`, `Hoop*` para tener pista de agarre y reinicio. Si el mapa estaba generado antes, regenerar con `MapBuilder.Build`.
- `HarnessPlaySmoke`: «colgantes30» (dummy y banderín se inclinan al arrastrarlos y vuelven al soltarlos). Docs: `GAME_DESIGN.md`.

## 2026-12-10 — Brushbuddy baja las escaleras (KI-246, buddy-escalera)

- **Causa:** en una rampa/escalera la cápsula horizontal solo apoya la punta de atrás; el rayo de piso (0,15 m desde el vientre) fallaba, el Brushbuddy perdía el impulso y caía en Airborne, quedándose arriba.
- **Arreglo:** `Brushbuddy.IsGrounded` = contacto físico con superficie caminable (`OnCollisionStay/Enter`, gracia 0,12 s) o el rayo de siempre.
- **Prueba:** `HarnessBuddyStairs` (menú `SpellSimulator/Harness/Run Buddy Stairs`, serie en `Logs/harness-buddystairs.txt`) y chequeo en `HarnessPlaySmoke`. Antes: 0,18 de 1,99 m en 14 s; después baja y se detiene junto al jugador. Se calificó `SpellSimulator.Player.Hud` en `Grimoire.LabFixed.cs` (faltaba el `using`, bloqueaba la compilación).

## 2026-12-10 — Laboratorio: grimorio fijo en Hechizos, pizarra con más datos y mesita de herramientas (lab30)

- **Sin «Receta»:** se saca el selector del escritorio del sello (`MapLab.V7.SealDesk`). El botón «Grimorio» del atril y su ménsula también salen.
- **Copia fija del grimorio** (`Grimoire.LabFixed.cs`, campo `labFixed`): mismo libro y misma UI, pero sin `Instance`, sin cerrar, sin agarrar ni volver al inventario; comparte catálogo y biblioteca con el del jugador y se abre sola en Hechizos listando **todo el catálogo** (`RefreshSpells`). «Cargar» por fila y «Cargar en el laboratorio» en la página → evento `Grimoire.LabLoadRequested` → `LabGrimoireLectern.LoadSpell` → `LabSealBench.ApplyRecipe` (nunca lanza). Los propios sin receta avisan. El generador (`MapLab.V7.GrimoireLectern`) la crea copiando los campos del grimorio de la escena (`EditorUtility.CopySerialized`).
- **Pizarra** `LabResultsBoard` 1,4 × 1 m, 4 entradas de 3 renglones (`DescribeSpell`: hora, elemento, estado, forma; potencia, alcance, duración; foco, dispersión, calidad, glifos). Antes mostraba el alcance 0..1 como metros.
- **Mesita** de herramientas (`MapLab.V7.ToolTable`, `TowerProps.ToolsAt`) a la derecha del arco.
- Chequeo `lab30` en `HarnessPlaySmoke` y `LabResultsBoardTests.LaEntradaCompleta…`. Docs: `GAME_DESIGN.md`.

## 2026-12-10 — Pendientes menores: configurar teclas, viento medido y fuente serif (KI-093)

- **Configurar teclas (PC):** Ajustes → pestaña «Teclas» (no en VR). Reasigna 23 teclas (`Core/KeyBindingTable`: caminar, saltar, correr, agacharse, zoom, agarrar, recargar, tinta, arrojar, dar vuelta, vista completa, grimorio y fijarlo, páginas, barra 1-3, reiniciar, depuración). Tocar la fila y apretar la nueva (Esc cancela); una tecla ya usada se intercambia; «Restaurar teclas». Se guarda en `PlayerPrefs` (`SpellSim.KeyBindings`, formato `id=tecla;…`) y se aplica con `ApplyBindingOverride` (`PlayerInputReader.Rebind.cs`). **No se usó `SaveBindingOverridesAsJson`:** las acciones se crean por código y sus ids de binding cambian en cada arranque, así que ese JSON no volvería a coincidir. El grimorio y «Controles y ayuda» muestran la tecla vigente (marcas `{k:id}` en `GrimoireTexts`, `PlayerInputReader.Resolve`). Quedan con la tecla fija en el texto las pistas sueltas (`PageHintPc`, `LecternHintPc`, avisos de la HUD).
- Chequeo «teclas» en `HarnessPlaySmoke` (reasignar, guardar, recargar, intercambiar, compuesto WASD, restaurar, pestaña) y `KeyBindingTableTests`. EditMode 2193/2193.
- **Estación de viento medida:** `HarnessSeals.Draw` ahora dibuja en lienzos no cuadrados (cuadrado central → UV, como `DrawNested`) y `HarnessWindProbe` elige el lienzo por nombre (`EditorPrefs HarnessWindProbe.Canvas`) y mide todo lo suelto a menos de 30 m. La estación vieja (`WindSheet_`, `Feather_`, `Pennant_`) ya no existe tras el rework del mapa. Resultado en Play: el sello de viento se reconoce bien en `Slate_Watchtower` (1×0,7) y `Easel_Field_Canvas` (0,71×1) (válido, elemento Viento, dirección +Z); en 4 s se movieron 7 de 38 cuerpos (tintero portátil 3,1 m, lápiz 1,2 m, pinceles y trapo 0,3–1,1 m); papeles, rocas y plantillas no. Sin nada roto. La pizarra de la torre no tiene nada liviano cerca.
- **KI-093 cerrado:** Lora (OFL) ya estaba integrada en TMP y UI Toolkit; no hizo falta bajar otra fuente.
- Docs: `GAME_DESIGN.md` (Controles), `KNOWN_ISSUES.md`, `ROADMAP.md`.

## 2026-12-10 — puente30: collider del tablero del puente (KI-244) y diagnóstico de los bolos (KI-245)

- **KI-244 🟢:** `RopeBridge.Build` dejaba el collider de cada tabla 0,42 m arriba (Unity lo ajusta a la malla con los parantes); ahora `deck.center = zero`. El jugador cruza el puente en el smoke.
- **KI-245 🟢 (bolos30):** ejercicio 2 de los bolos simplificado: sin muro ni rebote, los bolos B van en línea detrás de los A (`MapToys.PinsBApex`), sin atril propio; cartel «una pelota que voltee los bolos en fila». El smoke usa la roca del sello (255 kg): A 6/6, B 3/6. Se sacó `RubbleFreeZone` y `Bolos16Tests`; mapa regenerado.

## 2026-12-10 — Hechizos propios: M6b H1 y H5 (sesión hechizos-propios)

- Auditoría: `SpellLibrary`, `SpellLibraryStore` (escritura atómica `.tmp`, corrupto → `.bak`), `SpellRecording` y la UI de guardar, renombrar y borrar ya existían (F6); se completó lo que faltaba.
- **Nombre por defecto = resumen** («Fuego · proyectil», con número si se repite): `SpellLibrary.ManifestationLabel` y `Add(..., manifestation)`.
- **Teclado virtual del grimorio** (`VirtualKeyboard`, lógica pura + `VirtualKeyboardTests`): grilla de 6×5 teclas para renombrar en VR o PC sin teclado; reemplaza a la lista de nombres como camino principal (queda como «Sugerir»). Pool de botones del grimorio 20 → 36.
- Botón renombrado a «Guardar el último dibujo». `SpellLibraryStore.PathOverride` para pruebas.
- `HarnessPlaySmoke`: chequeo «hechizos propios» (guardar, recargar, renombrar, borrar en un archivo temporal y teclado virtual).
- Docs: `GAME_DESIGN.md` (hechizos propios), `ROADMAP.md` (H1 y H5 tildados).

## 2026-12-10 — tanda29 (PC1): chorro de agua con arco, fallas viejas del smoke, KI al día y aviso de versión de red

Pedido de Tamara. Se hizo en tres sesiones en paralelo (agua29, smoke29 y docs29) y PC1 integró y verificó.
- **Chorro de agua con arco** (agua29):
  - `JetArcMath` y `JetArc` trazan una parábola, con un rayo por tramo y sin GC.
  - `WaterJetTube` se rehízo: malla de 16 anillos, ondulación y punta que se desvanece.
  - Final según el ángulo: hacia arriba es corto y termina en una corona de gotas; de costado cae y salpica con espuma y charco; hacia abajo hace anillo de salpicadura y niebla.
  - **La física sigue el mismo arco:** empuja, moja y apaga a lo largo del arco y en el impacto. En el impacto el agua corre sobre la superficie en vez de aplastar contra el piso (PC1).
  - Chequeo `agua29` en el smoke y tests EditMode del arco y del tubo. Capturas de los 4 ángulos desde el banco del laboratorio.
- **Fallas viejas del smoke** (smoke29), 9 de 11 cerradas:
  - Pruebas viejas o que medían mal: A2, vista de frente en VR, plumas26, altura del avatar, papeles del piso 2, cuerdas del piso 1, cartel Refill, ejercicios del piso 2.
  - Errores del juego: el atajo del papel de lab25 quedaba en «Personalizada»; `UISetup` volvía `match` a 0,5 (barras25); la pluma de `toy_chute` quedaba sobre la rampa.
  - Siguen abiertos el puente (KI-244) y los bolos (KI-245).
  - PC1: la prueba de las cuerdas deja el tutorial como estaba, porque armado rompía la del vidrio. La toma de punto del espectador espera cuadros de verdad.
- **KNOWN_ISSUES al día** (docs29): 19 entradas de «falta Build» pasan a hecho o a «falta probar en el visor». Resumen de lo abierto en `STATUS.md`.
- **Aviso de versión de red** (docs29): si los dos equipos tienen builds distintas, el anfitrión rechaza la conexión con «La sala usa otra versión del juego…» y la lista marca esas salas como «otra versión».
- EditMode 2184/2184. En el smoke solo fallan el puente y los bolos (KI-244 y KI-245).

## 2026-12-10 — tanda28 (PC1): menús, carteles VR, manos de PC, mapa y limpieza

Pedido de Tamara (una tanda de arreglos antes de las builds). Se hizo en cuatro sesiones en paralelo (menus28, carteles28, manos28 y mapa28) y PC1 integró y verificó.
- **Menús** (menus28): «Más opciones» de Crear sala y el panel de Ajustes ya no enciman textos: filas con alto propio y scroll. En Ajustes está **«Volver al inicio del tutorial»** (`TutorialRestart.Restart()`, el mismo camino que «Hacer el tutorial»); en una sala está deshabilitado.
- **Carteles VR** (carteles28): el fondo 9-slice toma el tamaño real del texto y se recalcula cuando el texto cambia (`TooltipLayoutMath`, `VrWorldLabel`). El chequeo avisos25 pasa.
- **Manos de PC** (manos28): lo agarrado y las herramientas llevan el mismo balanceo que la mano (`VrArmsRig.ApplyHoldBob`). Las esferas de color de las manos de los jugadores remotos no se ven por defecto (`NetPlayer.ShowHandSpheres`).
- **Mapa** (mapa28):
  - Palanca **«Volver al tutorial»** afuera de la puerta de la planta baja (gemela de la de saltear).
  - Pizarra de hechizos recientes en el laboratorio (KI-241).
  - `MapLayout` ya no guarda overrides falsos de los `Label` (KI-242): dos Builds seguidos no cambian `MapOverrides.json`.
- **Tienda de plumas vacía** (KI-240): en una sala `DisplayStock` no llenaba ningún hueco, así que la tienda quedaba vacía. Ahora en una sala cada jugador ve y agarra sus propias piezas, que no se sincronizan.
- **Limpieza APV:** se borraron el `Pradera Baking Set` (51 MB) y el `ProbeVolumePerSceneData` de la escena.
- **Smoke (smoke28):** el orbe de agua, la barra de vida, la toma de grupo del espectador, el lienzo acoplado y la cabeza VR en la pared fallaban por tiempos. Un `yield return null` es un tick del Editor y, con los cuadros limitados, no siempre pasa un cuadro del juego. Ahora esos chequeos esperan cuadros de verdad (`Time.frameCount`).
- EditMode 2173/2173. El smoke queda solo con las fallas conocidas de antes.

## 2026-12-10 — luzfix27 (PC1): la torre vuelve a verse clara y WebGL sin luces negras/blancas

- **APV apagadas** (`ProbeVolumeSetup.Enabled = false`): el ambiente de adentro salía de probes encerradas entre paredes y la torre quedaba casi a oscuras (brillo medio de 6 vistas: 77 con APV, 122 sin APV). En WebGL, sin compute, se veía todo negro o blanco. Los RPAsset vuelven a las light probes de siempre, se borra `APV_Valle` y los shaders usan el SH del cielo, como antes de luz26c.
- **Luces fijas en Mixed y no en Baked** (`BakePolicy.LightModeFor`): sin lightmaps, una luz Baked solo llegaba como rebote por las probes. Ahora la directa vuelve a ser realtime, como antes.
- El smoke chequea que las APV estén apagadas. **Pendiente:** los 51 MB de datos APV (`Scenes/Pradera/Pradera Baking Set*`) siguen en el repo y referenciados por la escena: borrarlos en una limpieza aparte.

## 2026-12-10 — optim27a (PC2): suelo blando horneado, congelar lo lejano y Mundo vivo

- **C1:** los trozos del suelo blando y sus colliders salen del Build del mapa (no se cocinan al cargar) y se prende «Prebake Collision Meshes».
- **F1:** los cuerpos dinámicos dormidos a más de 40 m se congelan (nada agarrado, reactivo activo ni sincronizado se toca) y se despiertan al acercarse.
- **Mundo vivo:** con `RoomRules.LivingWorld` apagado (Calmo) el fuego no salta entre objetos ni al pasto y lo quemado no rebrota.
- EditMode 2169/2169 en la PC2. Necesita Build del mapa en la PC1.
## 2026-12-10 — Quest 2 y opciones de sala (PC2)

- **quest2_27:** se detecta el modelo del visor (Quest 1/2/Pro/3/3S). Un Quest 2 sin ajustes guardados arranca en Bajo, con foveated Alto y 72 Hz; lo guardado no se pisa. La fila de Hz ofrece solo las frecuencias del visor.
- **optim27b:** el anfitrión manda como mucho 40 cuerpos por `sw.snap`, con prioridad por distancia. En Crear sala, «▸ Más opciones» plegado con Jugadores 2–4 y Mundo vivo; `RoomRules.LivingWorld` viaja en el bit 1 de `fx.mundo` y en Ajustes el cliente lo ve como «(anfitrión)». El efecto de Mundo vivo en el fuego y el rebrote llega con optim27a.
- EditMode 2149/2149 en la PC2.
## 2026-12-10 — inicio27 y arreglo de la goma (PC2)

- **inicio27:** antes de entrar a una sala el mundo del modo Libre seguía vivo detrás del menú, y al entrar a otra sala se heredaban posición y estado. Ahora se limpia antes de conectar, en VR se aparece en el nexo de la sala y al salir se limpia con la sesión ya cerrada. En multijugador con el tutorial salteado se empieza con pluma y tintero guardados en el inventario.
- **Goma (rendimiento26b):** el lote de sellos se dibujaba con `Graphics.DrawMeshNow`, que en URP toma la matriz de la última cámara y no la de `GL.LoadPixelMatrix`: según el estado podía no dibujar nada y la goma borraba toda la tinta. Ahora va en modo inmediato (`GL.QUADS`, un solo SetPass); el test de píxeles contra sello por sello pasa.
- EditMode 2108/2108 en la PC2.
## 2026-12-09 — Trailer: grabador de partida y fantasmas que la repiten

- **Grabar partida** (`SpellSimulator/Trailer/Grabar partida`, Docs/TRAILER_GUION.md): en Play, **F10** empieza un acto (o corta y empieza el
  siguiente), **F9** marca, **F12** termina. Por acto guarda en `Recordings/Partida/<fecha>/` el registro `actoN.json` (`TrailerSession`: pose a
  30 por segundo, tinta nueva de cada lienzo a menos de 3,5 m de la cabeza, lanzamientos, borrados y marcas), `actoN_vista.mp4`
  (la ventana Game a 1920x1080 con el sonido del juego) y `actoN_tercera.mp4` (`TrailerFollowCamera`, sobre el hombro, que no atraviesa
  paredes). Mientras graba esconde el HUD y los carteles de pantalla. Guarda cada 20 s.
- **Fantasmas:** `TrailerActorSpec.replay` (+ `replayFrom/To/Turn/Variant`) hace que un actor repita un acto: pose, trazos en su papel y
  lanzamientos a su tiempo, en el mismo lugar o llevado a otro y girado, con la ropa de Tamara en otras paletas
  (`TrailerSessionMath.LookVariant`). Si el lienzo grabado era un atril, el fantasma dibuja en una hoja en sus manos.
- **Autoprueba** `SpellSimulator/Trailer/Probar grabador de partida` (`Logs/partida-prueba.txt`): juega sola 17 s con la pluma real en un
  atril de la planta baja, lanza, y compara dos fantasmas con lo grabado (PASS: 118 puntos, 1 lanzamiento, pose a menos de 8 cm, los dos
  fantasmas lanzan). Tests `TrailerSessionTests`; Trailer EditMode 20/20.
- **F11** (pedido de Tamara) muestra o esconde el HUD durante el acto; el registro lo anota (evento `hud`, `TrailerSession.HudVisibleAt`) para
  montar tomas en primera persona con HUD y sin él. Sin atardecer en el montaje: cierra en la torre con la luz normal. Trailer EditMode 21/21.

## 2026-12-10 — Rendimiento (PC2): menú nuevo de Ajustes › Rendimiento y goma más barata

- **rendimiento26a:** presets Bajo / Medio / Alto / Ultra (Ultra solo en PC) con valores por plataforma; tocar una fila suelta pasa a «Personalizado». 5 grupos plegables (Imagen, Mundo, Efectos, Gente y física, Avanzado), una página por grupo en VR, costo ●/●●/●●● por fila y filas ocultas si la plataforma no las usa. Filas nuevas: FPS 30/60, densidad del pasto, ambiente vivo, espejo (Apagado/Cerca/Normal), foveated, frecuencia del visor (necesita la feature OpenXR «SpellSimulator: frecuencia del visor»), jugadores lejanos, escombros y pausa con la pestaña oculta. Los ajustes guardados se migran. Arregla que el follaje solo se ocultara en BushGroups.
- **rendimiento26b:** la goma redibuja con una sola malla de quads y como mucho cada 2 cuadros (test de píxeles contra sello por sello); `ItemIcons` cachea por aspecto.
- EditMode 2094/2094 en la PC2.
## 2026-12-10 — Trailer: ninguna cámara choca con nada (chequeo en «Grabar todo»)

- **Pedido de Tamara («la cámara choca con una lámpara, fijate de que nada choque con la cámara»):** la toma de la planta baja de la torre
  pasaba por el farol colgante `Lantern_Wind`. Ahora cada toma corre `TrailerClearanceProbe`: mientras se graba, cada 2 cuadros, nada a
  menos de 0,6 m de la cámara (colliders con `OverlapSphere` y la caja de los renderers chicos sin collider: lámparas, cables, telas).
  Ignora lo que arma la toma (actores, lienzos, plumas), al jugador, a los Brushbuddies, los efectos y lo que se mueve con física. Si algo
  choca, la toma sale como `FAIL … la cámara choca con X a T s` y «Grabar todo» termina «con fallas».
- La primera pasada encontró la `08-torre-adentro` rozando un tintero del escritorio: la cámara sube a 2,1 m (barrido verificado sin choques).
- Los cortes secos (`fade` < 0,1 s) ya no fundían la imagen: cada corte tenía un cuadro negro (parpadeo). Ahora solo suavizan el sonido.
- Test EditMode de las reglas puras (`TrailerClearance`). Docs: `TRAILER_PLAN.md`.

## 2026-12-10 — Trailer: agarre a 45°, primera persona sin choques, pisos de la torre y edición rápida/tranquila

- **Agarre (Tamara: «deberían estar 45 grados hacia afuera»):** al dibujar, el actor sostiene el lienzo abierto 45° hacia afuera del cuerpo
  (borde izquierdo adelante) y más al costado; desde adelante se ve la cara del dibujo y no el canto. Bajo, al costado, queda casi derecho
  con el dibujo mirando 45° hacia afuera (antes iba acostado y pegado al cuerpo). `TrailerActor.DrawYaw`, `LoweredYaw`.
- **Primera persona («clippea con la cámara»):** el director marca al actor de la toma (`FirstPersonView`); sostiene el lienzo más bajo y
  lejos, en la mitad de abajo del cuadro, mira menos para abajo y su cuerpo queda solo como sombra (el brazo de cerca tapaba el cuadro).
- **Tomas nuevas:** pisos de la torre por dentro (`08` planta baja, `10` piso 1, `11` piso 2, `12` terraza) y `13-valle` (el valle con la
  torre desde lejos).
- **Edición:** parte rápida con cortes secos (aérea, primera persona, costado, tercera persona, los cuatro pisos, laboratorio, Archivo) y
  parte tranquila con fundidos largos (valle, lago, la torre por afuera); 47 s. El montaje acepta `fade` por clip (`edit.json`).
- Docs: `TRAILER_PLAN.md` (campo `fade` por clip).

## 2026-12-10 — Tanda 26 (PC2): arreglos de la prueba multijugador y pedidos de Tamara

- **ctrlz25:** Ctrl solo agacha si se mantiene 0,2 s sin otra tecla de atajo; Ctrl+Z, Ctrl+Y o Tab no agachan ni mueven los brazos.
- **altura25b (jugadores gigantes):** en PC la altura del cuerpo se medía de la cámara del menú (~2×). Todos los cuerpos usan 1,75 m y se ignoran alturas fuera de 1,2–2,1 m que lleguen por red.
- **rendimiento25a:** Quest Media sin SSAO, follaje de Quest y Web un escalón más cerca, sello calculado una vez por tramo.
- **red25b (desconexiones):** WebGL con `ExplicitlyThrownExceptionsOnly` (antes cualquier excepción de red tiraba «Uncaught» y crasheaba), `.jspre` que filtra el alert «not granted», cola del transporte de 512 también en Quest, detector de congelamientos.
- **salas26:** salas privadas, fuera del buscador, con código de 6 caracteres para dictar (Tu sala y pausa); teclado en VR.
- **tiro26:** tiro cargado con Q en PC/WEB: un toque tira cerca, mantener carga hasta 1 s; barrita bajo la mira.
- **lentes26:** las lentes de tinta leen sin lanzar el lienzo con dibujo más cercano y muestran sigilo y signos con su %.
- **plumas26:** portaplumas con pluma junto a cada lienzo de tutorial y tintero fijo (smoke: pluma a menos de 2 m).
- **contorno26:** el contorno de apuntado no pinta dentro de papeles y atriles; ya no tapa la tinta.
- **archivo26:** la lámpara del Archivo se enciende con el hechizo de luz y alumbra 150 s; `archive.region` se completa.
- **brushbuddy26:** el Brushbuddy agarrado se puede rotar y cae y rueda recto, sin enterrar la cola.
- EditMode 2074/2074 en la PC2. Pendiente en la PC1: Build, Generate Lighting (APV), Play y builds.
## 2026-12-10 — luz26c: Adaptive Probe Volumes y luces fijas horneadas

- **Shaders:** `StylizedLit` y `StylizedFoliage` samplean las APV por píxel (`ProbeAmbient.hlsl`, variantes `PROBE_VOLUMES_L1/L2`). Sin datos
  horneados siguen con el SH del cielo de siempre.
- **`LightingBakeSetup`** (aprobado por Tamara: interiores más oscuros y cálidos):
  - GI horneado solo hacia probes: los renderers estáticos con `receiveGI = LightProbes`, sin lightmaps.
  - El sol en Mixed › Baked Indirect.
  - Las luces fijas en Baked; las que un script guarda (runas, portales, guías, faroles que se prenden) siguen Realtime (`BakePolicy.LightModeFor`).
- **`ProbeVolumeSetup`:** volumen `APV_Valle` sobre la zona jugable, y los RPAsset PC y Mobile pasados a APV por código (SH L1; Mobile con
  memoria baja). Le avisamos a Damián en `Logs/tanda/luz26c.md`.
- **Chequeos:** el smoke ya no exige 0 luces horneadas, solo que no se hornee ninguna que se prenda por script, y suma el chequeo del volumen APV.
- **Pendiente:** el bake (Generate Lighting) lo hace quien tenga Unity.

## 2026-12-10 — luz26b: lejanía con la luz horneada en vértices (StylizedFar)

- Shader nuevo `SpellSimulator/StylizedFar`: color de vértice × tinte + niebla. No tiene luces realtime, sombras, rim ni pase de tinta.
  Trae los pases DepthOnly y DepthNormals.
- `FarLightingBake` (al final de Build, antes de `MeshReadability`; menú «Hornear luz de la lejanía»):
  - Hornea en el color de vértice del cordón `FarRange` y de los `MountainPines_*` la misma luz de StylizedLit: N·L suave, ambiente Trilight, tinte y saturación de la sombra.
  - Suma la sombra de un raycast al sol (antes la lejanía no tenía sombra: quedaba fuera de la distancia de sombras).
  - Les pone `StylizedFar.mat`.
  - Lógica pura en `FarLightingMath`, con `FarLightingTests`.
- Si el tono no calza con lo cercano, se ajusta con `_Tint` del material, sin rehornear.

## 2026-12-10 — luz26a: niebla antes y sombras solo donde aportan

- Niebla lineal desde 40 m (antes 60); el final sigue en 240 m (`MapBuilder.FogStart/FogEnd`). Funde de a poco la lejanía de luz26b/d.
- `LightingBakeSetup.Prepare` saca la sombra proyectada de lo quieto y chico (&lt; 0,35 m) y de los shaders de tarjeta, brillo, vidrio y agua
  (`BakePolicy.CastsShadow`). Lo que se mueve sigue con sombra. Test en `BakePolicyTests`.
- La distancia de sombras ya la acortan los presets de `GraphicsQuality` en runtime (VR 12/20/30 m): no hacía falta tocar los RPAsset.

## 2026-12-09 — bake25: iluminación preparada sin romper lo dinámico

- **Hallazgo:** StylizedLit (casi todo el mundo) no lee lightmaps: no tiene `LIGHTMAP_ON` ni pase Meta, y el ambiente sale de `SampleSH`.
  Hornear lightmaps no cambiaría la imagen y en Quest solo sumaría memoria. No se hornean.
- **`Map/LightingBakeSetup` (al final de `MapBuilder.Build` y en el menú «Preparar luz y oclusión»):**
  - LightingSettings propio (`Settings/PraderaLighting.lighting`) con GI horneado, GI realtime y auto-generate apagados.
  - Todas las luces en Realtime.
  - Sin flags estáticos en lo que se mueve (`BakePolicy.MovingComponents`).
  - Flag de oclusor solo en lo opaco, grande y que no desaparece.
  - El espejo falso queda fuera de la oclusión.
  - Se borran los datos de oclusión viejos.
- **Menús «Hornear oclusión» y «Borrar oclusión»:** el bake lo corre la PC1.
- **Copias del avatar en el espejo:** `allowOcclusionWhenDynamic = false`, porque el reflejo queda detrás del muro.
- **Chequeos:** `CheckStaticDynamics` en el smoke (nada que se mueva en el static batching, sin luces horneadas, sin lightmaps, espejo no ocultable)
  y `StaticOnMoving` en Validate Open Scene.
- **Tests:** `BakePolicyTests`.
## 2026-12-09 — Multijugador: el aviso de «cambio de anfitrión» ya no corta una sala viva (Quest)

- Con la build de red25 dos Quest 3 no podían jugar: el que entraba se veía 1 s y quedaba «El anfitrión dejó de responder».
- `NetSession.OnSessionHostChanged` cortaba la sala ante cualquier aviso de cambio de anfitrión del servicio de salas. Ahora solo corta si ya se conocía un anfitrión y Netcode también perdió la conexión; si no, solo lo anota en [Red].
- El texto de ese caso pasa a «El servicio de salas dio por caído al anfitrión…» para distinguirlo del corte de Netcode.

## 2026-12-09 — PC1: mapas dibujados más limpios (entrega)

- Los tableros del mapa (nexo y demás) usan `Stylized_SinTinta.mat`: ya no se dibuja el contorno de tinta alrededor de cada piecita.
- Un cuarto de los arbolitos del valle y sin aro de tinta en cada copa (`MapTowerMap`).
- Al regenerar, `MapLayout` avisa «54 objetos distintos de la línea base»: son etiquetas que la línea base anota con x=0,185 y la escena centra en 0, no ajustes a mano. No se guardan en los overrides.

## 2026-12-09 — Tanda 25 (PC2): arreglos de Tamara y prueba de multijugador

- **UI (ui25-grimorio, ui25-vr, ui25-textos, avisos25, barras25):** botones del grimorio por toque y sin encimarse, renombrar hechizos en VR,
  el stick pasa hojas, fundido al desmayarse, avisos legibles en Quest; textos por modo (un solo juego de gestos de manos, sin teclas de PC en VR);
  barra de herramientas de PC con una sola tarjeta para las dos manos y escalado por alto (`SpellPanelSettings` match 1). Pergamino VR que se
  vuelve a crear si el sprite cacheado se destruyó (test intermitente).
- **Atriles (atriles25, atriles25b):** catálogo estándar (familia de caballetes en 5 colores, exterior de tutorial, atril de libro sin palo, ancho
  y gigante); la hoja L solo entra en el ancho y el gigante.
- **Mundo (espejo25, puente25, banderas25, lab25, brushbuddy23):** el contorno de apuntado no tapa el reflejo del espejo; puente sobre el agua
  (entrada aparte); banderines que no entran en la piedra; papel de prueba del lab de 0,55 m acostado en el piso; Brushbuddy erguido en 4 o 2 patas.
- **Avatar (brazos25, altura25):** el brazo llega siempre a la muñeca (codo según mano y palma, giro repartido), manos a escala del cuerpo, y el
  cuerpo escalado para que los ojos queden a la altura de ojos del jugador sin mover la cámara (la escala viaja por red).
- **Multijugador (red25, labred25, mpbarrido25a-c):** sin salas ni jugadores fantasma, el anfitrión caído sale del buscador, rechazo con motivo
  por versión distinta y motivos de corte en `DiagnosticBus`; laboratorio compartido (`NetLab`); cada jugador en su lugar del nexo, el desmayo
  suelta lo de la mano, la tecla de reinicio no reinicia la sala, al entrar por red no se ofrece el tutorial, puertas abiertas en sala, agarre
  rápido sin objetos congelados y reinicio/salida que resincronizan lo guardado. Detalle y chequeos en `Logs/tanda/<tanda>.md`.
- EditMode completo 2004/2004 en la PC2. Builds y pruebas en juego: `Docs/handoff_pc2/PC1_PENDIENTE.md`.

## 2026-12-09 — puente25: el puente del arroyo ya no toca el agua y se camina normal

- Causa (Tamara: «llega a tocar el agua, se tambalea raro y no se puede caminar normal»): los anclajes caían en la barranca (suelo −0,8 m): el
  tablero quedaba a 0,66 m del agua y el medio, con 0,35 m de caída y lo que cedía la cadena de juntas, llegaba al agua. La cadena de tablas
  de 5 kg con juntas la empujaba el cuerpo del jugador y el solver la sacudía, con escalones entre tablas.
- `MapRopes`: anclajes a ancho del arroyo + 3 m (arriba de la barranca), caída de reposo 0,15 m y `BridgeSwayMath.DeckHeight` (lo más hundido
  nunca a menos de 0,8 m del agua). Necesita `MapBuilder.Build()`.
- `RopeBridge`: tablas cinemáticas sobre una curva calculada (`BridgeSwayMath`, con test): se hunde suave bajo quien camina, se hamaca un poco
  de costado y la cara de arriba es continua. Una roca pesada sigue cortando una tabla; el reinicio la rearma.
- Smoke: dos chequeos nuevos (altura mínima sobre el agua con el jugador encima y el jugador cruzando). KNOWN_ISSUES: cerrado el de puente18.

## 2026-12-09 — BRUSHBUDDY23 (PC2): el Brushbuddy camina erguido en 4 o en 2 patas, con cuello, la cara al frente, la nuca lisa y el gorrito en la punta

- **Ojos y gorrito** (Tamara: «cuando camina tiene los ojos en la frente y el sombrerito en la nuca»): caminando, el cuello casi no se levantaba y los ojos y el gorrito estaban montados para una cabeza acostada. Ahora la cabeza camina siempre vertical, los ojos van en la cara del lado de la panza de la cabeza (`wha_props.py`, `FACE`) y el gorrito en la punta, a lo largo de ella (`BrushbuddyHatMath.TipMount`/`TipFrame`). Se borró el ajuste por pose de brushbuddy22 (`Stand`, `HatForward`/`HatTilt`/`StandWeight`).
- **Nuca** («tiene mal la nuca»): el pellizco con escalones lo causaban los pesos de skin lineales entre dos huesos. Ahora cada vértice reparte con una B-spline cúbica (hasta 4 huesos) y el pelo del pliegue se alisa. Con el cuello a 90° pasó de 4 inversiones de curvatura a 0.
- **Cuello y patitas** (con el peluche y el anime de referencia): las delanteras a 17,5 cm de la punta de la cabeza (`Spine_6`), con un cuello corto, y las traseras 22,5 cm detrás (`Spine_4`). Mismos huesos. Las 4 patitas van donde va la piel en la que se pegan (mismos pesos que el skin, `SkinWeights`): nunca flotan ni dejan hueco, ni de bracito, ni con el cuello levantado o girado, ni en la transición. En 4 patas se paran derechas (`FrontLegsPlanted`) y `Spine_5` baja un poco para que el cuello no levante la panza de las delanteras. La cabeza se ensancha de a poco (sin anillo debajo de la cara al girar).
- **En 4 o en 2 patas** (`BrushbuddyPoseMath.ErectQuad`/`ErectBiped`): en 4 patas levanta el cuello (`Spine_6` + `Head`); en 2 se para sobre las traseras y las delanteras quedan de bracitos. Se para cuando lo mirás quieto y a ratos (`BipedBout`); huyendo, en el aire o agarrado, va en 4. El rig se planta en las traseras (`RearLegBone`), y el «no», mirar alrededor y ladear giran sobre el eje que queda vertical en las dos posturas (`TwistAxis`/`TiltAxis`).
- Tests: `BrushbuddyPoseMathTests`, `BrushbuddyHatMathTests`. Renders in game (Unity, materiales y sombrero reales) en `Docs/Referencias/WHA/render/brushbuddy23/`.

## 2026-12-09 — Trailer: más cinematográfico, hechizos que se entienden y tomas de lugares (pedido de Tamara)

- FOV más cerrado: 36° por defecto (`TrailerDirector.DefaultFov`) y cada toma puede pedir el suyo; se devuelve al terminar.
- Los actores no quedan tiesos: al lanzar giran hacia el blanco (`cast` con `at`), levantan el lienzo derecho y de frente, lanzan, lo sostienen y lo bajan al costado; quietos miran alrededor despacio (`TrailerMath.IdleLook`, distinto por actor).
- Lienzo del derecho: la cara con tinta mira al actor (antes parecía que dibujaba en el dorso) y su clon emite del lado contrario a quien lanza (`EmissionSide.AwayFromViewer`; el papel de la escena emite por un lado fijo). `"canvasHold": "float"`: el actor suelta el lienzo al empezar a dibujar y queda flotando delante (Cami lo deja ahí y se va).
- Más magia (pedido de Tamara): tinta de los actores de 2 cm (`InkWidth`; el pincel por defecto de 5 cm se veía grueso), la pluma suelta motas de luz al dibujar y `"buddy": true` les da un Brushbuddy (el títere de red `BrushbuddyPuppet`) que camina a su lado, lo mira cuando está quieto y festeja cada hechizo válido (Ana, Cami y Dani).
- Lienzo sostenido más alto y de cara a los ojos (20 cm bajo la mirada, inclinado 24°): en primera persona se ve dibujar (pedido de Tamara).
- Primera persona: toma `09-primera-persona` desde los ojos de Ana (cámara `actor`); la cabeza del actor (`Head`) sigue la mirada, así al dibujar se ve el papel.
- Hechizos con dirección clara: la toma 1 usa los sellos de las recetas `flame_shot`, `water_jet` y `thrown_rock` (una columna sola desvía el chorro: `PlanResolver.Fold` suma su orientación como desvío lateral) y los tres lanzan hacia adelante, lejos del Archivo.
- Cámara `orbit` (`TrailerMath.Orbit`): tomas nuevas de la torre por fuera y por dentro, el lago con la cascada, el Archivo vacío, el laboratorio y una toma de costado de los actores. `edit.json` las monta en orden (≈57 s). El montaje comprime con crf 21 (antes 18: 114 MB por minuto).
## 2026-12-09 — Los caballetes chicos no aceptan la hoja L (atriles25b)

- Un lienzo de 1 × 1,4 no entra en un caballete de tutorial exterior de 0,55: el caballete chico (`CanvasDesigns.FieldEasel`) tiene tope
  `CanvasRules.SmallSlotMaxSide` (0,75 m: entran las hojas S y M). La L se acopla solo en los de la familia y en el grande y ancho.
- `CanvasEasel`: nuevo `maxCanvasSide` (0 = sin tope), `Accepts`, y `TrySnap` saltea los slots donde el lienzo no entra
  (`CanvasRules.FitsSlot` y `NearestSlot` con `fits`). No se agrega girar el lienzo en el marco (Tamara).
- Test nuevo `Atriles25TopeTests` y chequeo en `HarnessPlaySmoke` («atriles25b: la hoja L entra en el caballete ancho y no en el chico»).
- Necesita Build. Docs: este CHANGELOG.

## 2026-12-09 — Catálogo de caballetes y atriles estándar (atriles25; absorbe estandares24-caballetes)

- Tamara: «siempre caballetes/atriles estándar». El atril alto del laboratorio («lindo pero no estándar») sale de todos los atriles de 24 y 24b
  y se borra su generador (`LabLectern`); queda solo como el mueble del laboratorio (`LabEasel`, con `LabPreview`).
- **Catálogo** (`CanvasDesigns.Stands.cs`):
  - **A**: caballete de la familia (`CanvasDesigns.Easel`, FBX de `Muebles/`), del tamaño de su papel (preset de la tienda): 1 × 1,4 y 1 × 1.
  - **B**: el grande y ancho, el mismo caballete con el marco de 1,4 × 1,6 (`SM_Atril_Pradera_140x160`, salvia) para el papel L.
  - **C**: el caballete de los tutoriales exteriores (`MapTutorialStations.Easel`, vuelve el de antes de 24b). Suelto, sin hojita ni farolito
    y con papel M, es `CanvasDesigns.FieldEasel`.
  - **D**: el atril de libro del grimorio (`CanvasDesigns.BookStand`): base, columna, tabla y tope de latón; con papel a 45°, el del piso de dibujo.
  - Los soportes con slot (A, B, C) comparten `MountSlot`: lienzo agarrable, `CanvasEasel`, botón de invertir y `MakeMovable`.
- **Reparto**:
  - los 21 `TutStation_*` vuelven a C, con la hojita y el farolito;
  - los 6 del piso de dibujo, los 11 `Lectern_*`, el de la planta baja, el de la alquimia y el del grimorio van con D. El grimorio no tiene
    más el palo del costado: el botón «Grimorio» pasa a una ménsula en la repisa;
  - en los pares de práctica, `Easel_<id>_A` es C suelto y `_B` sigue en A (1 × 1,4); los Big, el del taller y el del lago de agua siguen en A;
  - el gigante pasa a B, y el de la puerta (estandares24-caballetes) a A de 1 × 1,4.
- Chequeo nuevo en `HarnessPlaySmoke` («atriles25: … caballetes sueltos de tutorial exterior con slot, botón y física; el gigante es el ancho»).
  El test `Estandares24CaballetesTests` viene de arte-mapa.
- Necesita Build. Docs: este CHANGELOG.

## 2026-12-09 — Trailer regrabable: entrada de VR grabada y reproducida (TRAILER_PLAN parte 5)

- `Editor/Trailer/TrailerVrInput`: con el visor por Link graba cada cuadro con su tiempo la cabeza, los dos mandos (botones, ejes y poses de Input System, y la pose de su transform) y las juntas de las manos rastreadas. Al reproducir sin visor, dos `XRController` virtuales (layout `TrailerXRController`, mismos controles que los bindings del juego), cabeza y mandos escritos a mano y manos por `VrHandInput.ReplayOn` (nuevo enganche; `VrHandInput.Controller`). Se reproduce por tiempo (`TrailerMath.FrameAt`), con poses interpoladas.
- Tomas con `"camera": {"mode": "vr"}`: sin visor, `TrailerDirector` simula el rig (`PlayerInteractor.EnsureVrForHarness`, nuevo: arma la interacción de VR si el rig se simuló después de `Start`) y filma `TrailerStableCamera` (sigue la cabeza suavizada y sin rolido, `TrailerMath.Stabilize`). Menú renombrado a «Trailer → Grabar entrada (PC o VR)…».
- Arreglo (visto en el trailer): `RemoteAvatarPose` no devolvía la columna a su reposo sin pose de cuerpo; el giro y el cabeceo se sumaban cuadro a cuadro y los cuerpos remotos terminaban dando vueltas y encorvados. Afectaba también a los jugadores remotos online sin pose de cuerpo.
- Smoke: 4 chequeos de VR del trailer (`HarnessTrailer.RunVr`, al final, después de la torre de VR). EditMode: `FrameAt`, `Stabilize` y JSON de la grabación de VR. Guía de VR en [TRAILER_PLAN](TRAILER_PLAN.md#guía-para-tamara).

## 2026-12-09 — Torre: más lugar en los pisos de agarre y de dibujo, faroles que no se apagan y puerta que se abre con la piedra (pisos24)

- Pedido de Tamara después de probar. **Piso de agarre (piso 2):**
  - Se sacó la silla movible que quedaba en el medio del pasillo, junto con su pila de libros (`TowerDecor`).
  - La caja de ejemplo de la estación 2 (dejar flotando) ahora está apoyada sobre el pedestal del cubo; antes estaba en el piso del pasillo. El cubo fantasma sube a 1,7 m para quedar justo encima.
  - Se sacó el cerco de macetas verdes que rodeaba las alfombras del centro.
  - El estante alto pasa de 224° a 240°, desde r 3,3 hasta el muro: queda lejos de la bajada y de la pila de cajas.
- **Piso de dibujo (piso 1):**
  - Bug: el farol de la mesa se prendía al llegar y se apagaba al cargar la pluma. Ahora los faroles de las estaciones hechas quedan prendidos, además del de la que sigue (`FloorGuideRules.GuideLit`, para los dos pisos).
  - Se sacó lo del centro (cerco de macetas, alfombras y la alfombra vieja del estudio). El borde del pasillo es ahora un círculo chico de sogas bajas (r 1,2 m), en tramos cortos atados a 16 postecitos (`Tutorial_RopeRing_1`). Entre ese círculo y los atriles quedan unos 1,3-1,9 m para caminar.
  - Fase final: la cortina se reemplazó por una puerta de madera (`TutorialStoneDoor`) que se abre usando la piedra del atril 7. Todo es física:
    - `Rigidbody` + `HingeJoint` anclado al muro, más `Movable` para poder agarrarla.
    - Trabada, el joint deja 3° de juego: si el jugador la agarra o la empuja, se mueve un poco y no se abre.
    - La traba es un pasador del lado de atrás. Lo suelta solo un golpe fuerte de la piedra (`OnCollisionEnter`: impulso ≥ 30 N·s, ≥ 2 m/s, ≥ 15 kg, cuerpo no cinemático). El pasador cae al piso con física y la bisagra queda libre (±100°): la abre la piedra o el jugador.
    - `TowerTutorial.Begin` la vuelve a trabar. Fuera del tutorial queda destrabada y abierta (`World.StoneDoor`, `World.Map.StoneDoorRules`).
  - El cartel del atril 7 dice que hay que golpear la puerta con la piedra.
  - El atril 7 (Tierra) no tenía plantilla. Ahora tiene el sello de Tierra dibujado sobre el papel (sigilo + círculo, `TutorialPaperGuide` como en los calcos). El smoke revisa que ninguno de los atriles de dibujo del piso quede sin plantilla: los 3 calcos, el 7 y el de borrar, que trae su dibujo hecho.
- Tests: `StoneDoorRulesTests` (3, nuevo: umbral, límites y la puerta con su rearme). `FloorGuideRulesTests` suma un test (los faroles de las hechas quedan prendidos). `GrabFloorRulesTests`: el test del cerco se reemplazó por uno del estante lejos de la bajada. El pasillo del piso 1 queda de al menos 1,2 m en `TutorialLecternRulesTests`. `TowerArrivalRulesTests` e `InteractHintRulesTests` cambian de nombres.
- Smoke:
  - Chequeos nuevos: en `CheckTowerWalkways`, ninguna silla en el piso 2 y un pasillo libre de 1,2 m por las estaciones de los dos pisos (cápsula a lo largo del recorrido; las cuerdas entre estaciones no cuentan).
  - Chequeos que cambian: la puerta tapa la bajada, un golpe flojo o liviano no la abre, el de la piedra suelta la traba y el rearme la vuelve a trabar. También cambian los de la caja sobre el pedestal, el piso 2 sin cerco y el piso 1 con la puerta y el círculo de sogas.
- Necesita Build (MapBuilder) para ver los cambios.

## 2026-12-09 — Motas de luz con halo y faroles de cristal que se llenan de luz (luz24)
- Tamara: las partículas de luz «son muy simples, parecen las default de Unity». Ahora son motas cálidas y aditivas (`SpellParticle` `_Shape` 8): núcleo casi blanco, halo suave y destello en cruz que gira. Cada mota parpadea a su ritmo, nace chica, se abre y amarillea al apagarse. Las acompañan chispitas estiradas por la velocidad.
  - **Rastro de la herramienta que cae** (`LostToolBeacon` con el `LightMotes` nuevo): en runtime, sin assets; con tamaños variados, hasta 90 motas y 40 chispas.
  - **Hechizos de luz:** `ElementVfxSetup.SetupLight` (menú «Setup Luz (motas cálidas)», que también corre en «Setup Element Looks») rehace `Light.asset` con la mota y una capa `LightSpark`. Topes de Quest: 220 motas y 60 chispas por pista.
- Faroles: «más natural y transparente… un círculo de cristal que se llena de luz adentro». `WhaProps.CocoLanternInto` deja la linterna de Coco del FBX y arma el farol de la referencia (`Docs/Referencias/Faroles`): esfera de vidrio sobre un plato dorado, banda, tapa cónica, collar y aro arriba, y remate en gota si cuelga o pie si se apoya.
  - El vidrio va en una submalla aparte (`LowPolyMesh.BeginGlass`). Al final del Build, `LanternGlassSetup` le pone el material `LanternGlass` (shader nuevo en Resources): transparente, con fresnel verdoso, reflejo y brillo del sol, y la luz del farol llenando el interior como un volumen, sin disco opaco.
  - Al encenderse, la luz de los faroles del tutorial crece desde el centro y se asienta (`TutorialLampGlow.FillScale`). El espejo no copia el vidrio, pero sigue reflejando el resto de la malla.
  - Vale para todos los faroles: torre, terraza, tutoriales, archivo, laboratorio, tienda y casas.
- **Pide «Setup Luz» y Build del mapa en la PC1.** Tests: `LightMoteTests` y `WhaPropsTests` (farol nuevo).

## 2026-12-09 — Todos los atriles con el modelo del atril alto del laboratorio, y los de la torre más altos (atriles24, estandares24 grupo 2)

- Pedido de Tamara: los atriles de la torre eran muy bajos y feos («teníamos un estándar muy lindo, hay unos en el laboratorio»). La auditoría estandares24 (grupo 2, confirmado por Tamara) lo extendió a TODOS los atriles hechos con cajas.
- **Un solo generador**: `MapTutorialStations.LabLectern` arma el atril alto B del laboratorio (`Tools/Blender/WHA/laboratorio.py` easel_B: pie en cruz, columna torneada con anillo de latón y collar, cabezal salvia con listones de latón, repisa con labio y perillas) para cualquier giro de la tabla, porque el FBX la trae fija a 15°. Con papel, el cabezal es un marco abierto (el hechizo sale por detrás, modelos17); sin papel es macizo. `BookLectern` es la variante de libro (columna al centro, tabla a 1,20 m y 25° de la horizontal).
- **Piso de dibujo** (`MapTutorial.Lectern`, 6 atriles, a 45°): el papel sube de 1,05 a 1,20 m (`TutorialLecternRules.PaperCenterY`, mínimo `MinPaperCenterY`). La columna va bajo el borde de abajo: la piedra del atril 7 sigue naciendo libre (`PostCenter`, `PostHalf` 0,06), y el pie no entra en el pedestal.
- **Tutoriales de afuera** (21 `TutStation_*`, `MapTutorialStations.Support`): el caballete de cajas con parantes se reemplaza por el mismo atril, con la columna bajo el borde de abajo del papel (`Col_Post`). El botón de página va en la columna y la hojita del sello cuelga del listón de latón izquierdo. Alturas y puntería sin cambios (datos de `TutorialChallenges`).
- **Libros**: los 11 `Lectern_*` de afuera (`MapStructures.StandBook`), el del viento de la planta baja (`MapDetails.TowerAmbience`, la copia del mismo código), el decorativo de la alquimia (`TowerProps`) y el del grimorio del laboratorio (`MapLab.V7.GrimoireLectern`, tabla de 1,0 a 1,20 m, sigue a 50°). Los libros (y el grimorio acoplado) se apoyan en la cara de la tabla nueva.
- Atriles Lake «Big» (`CanvasDesigns.Practice`): el caballete de 100 × 140, la medida del papel (el de 140 × 160 dejaba 20 cm de aire).
- Borrado: `MapTutorialStations.Easel`, `PaperBacking` y sus constantes, y `TowerEaselModel.cs` (sin uso).
- Test nuevo `TutorialLecternRulesTests.Atril_AlturaParecidaALosTutorialesDeAfuera`. `EaselBackingTests` (respaldo, repisa y centro abierto) sigue valiendo con el modelo nuevo.
- Necesita Build. Docs: este CHANGELOG.

## 2026-12-09 — Hojear con el Gatillo de arriba; el de abajo agarra el libro (libros24)

- Pedido de Tamara: «es difícil pasar de página: sin querer siempre termino agarrando el libro». Con mandos la hoja (libro en la mano, libro de atril y cuadernos) se agarra con el **Gatillo de arriba** y se arrastra; el **Gatillo de abajo** siempre agarra el libro, también sobre el borde de la hoja (en el atril lo levanta). Así se sostiene el libro con una mano y con la otra se pasa la hoja.
- La mano con una herramienta no hojea con el gatillo: dibuja (`VrHandFreeForPage`). Con las manos no cambia nada: el pellizco ya hacía de Gatillo de arriba (agarra la hoja) y cerrar la mano agarra el libro; queda documentado. El barrido sin agarrar de libros23 sigue (no agarra nada). PC sin cambios.
- `Player/LeafGrabRule` (pura): qué agarra cada botón según la distancia al borde de la hoja; la usan `VrHeldBook` y `VrPageFlip`. `PageGrabInput` lee el gatillo de arriba con la histéresis de `GrabTriggerMath`. Tests: `LeafGrabRuleTests` (+5).
- Pistas por modo: «Gatillo de arriba en el borde y arrastrá, o barré la página» (manos: «Pellizcá el borde…»), y al pie del libro en el atril «Gatillo de arriba: la hoja · de abajo: el libro». GrimoireTexts, VrControlsPanel y GAME_DESIGN actualizados.



## 2026-12-10 — VR (PC2): soltar cerca del cinturón guarda la herramienta (cinturon24)

- Tamara (Quest): «intento soltarlas y caen al piso». Ahora, al soltar una herramienta, va a la **funda libre más cercana** si queda a menos de
  24 cm de la mano o de la herramienta (`VrBeltMath.DropSlot`). La propia cuenta como libre y gana el desempate de 3 cm. La herramienta puede cambiar
  de funda (`PlayerInventory.MoveMainTo`, `PlayerInteractor.StowMainToSlot(slot)`).
- Cuentan las dos sueltas: el toque del gatillo de abajo (controles22, la herramienta queda sostenida) y soltarlo después de haberla traído desde
  lejos (`VrBeltMath.Arm`). Sacarla y soltar ahí mismo no la vuelve a guardar. Con manos, el puño.
- Antes de soltar se ve dónde va: la funda se enciende y aparece un fantasma dorado de la herramienta (`VrBeltVisual.ShowGhost`).
- Agarre del cinturón más generoso: `GrabRadius` pasa de 0,17 a 0,20 (junto al cinturón el rayo lejano ya se apaga: gana el cercano).
- Tests: `VrInventoryMathTests`, 3 nuevos (umbral, funda ocupada, desde la herramienta, desempate, armado). Docs: GAME_DESIGN y CHANGELOG.
## 2026-12-09 — Trailer regrabable: entrada de PC grabada y reproducida (TRAILER_PLAN parte 4)

- `Editor/Trailer/TrailerInput`: graba el estado del teclado y del mouse en cada actualización de entrada del juego (también las vacías) y lo reinyecta en la misma actualización sobre un teclado y un mouse nuevos, con los reales apagados. Todo a 60 cuadros fijos (`Time.captureFramerate`), así la reproducción repite la partida: probado con un teclado virtual, la pose final coincide al centímetro. Se descartó `InputEventTrace`: no guarda los cuadros sin eventos y al reproducir «cuadro a cuadro» juntaba el apretar y el soltar.
- Menú «Trailer → Grabar entrada de PC…» y «Prueba: entrada de PC» (`HarnessTrailerInput`). Las tomas con `"camera": {"mode": "player"}` usan la cámara del jugador, sin tutorial y desde `playerStart`/`playerYaw` (`PlayerSpawn.PlaceAt`, nuevo). El log anota dónde terminó el jugador y los segundos reales.
- Toma de prueba `03-pc-prueba` (fuera del montaje). Guía para grabar en [TRAILER_PLAN](TRAILER_PLAN.md#guía-para-tamara).
- Smoke: `HarnessTrailer` suma la reproducción (30 cuadros de W mueven al jugador 2,5 m y vuelven los teclados reales). Falló una vez «KI-204 jardín de viento» (muñeco a 6° en vez de ~3°), que corre antes y no toca nada de esto.

## 2026-12-09 — Trailer regrabable: montaje con ffmpeg (TRAILER_PLAN parte 6)

- `Editor/Trailer/TrailerMontage`: al terminar «Grabar todo» arma `Recordings/Trailer/<commit>/trailer.mp4` con ffmpeg (corre aparte, sin trabar el Editor). `Data/Trailer/edit.json` define el orden, los cortes (`from`/`to`), el fundido a negro de cada clip, el ancho y la música (ruta desde la raíz del proyecto, en bucle y con fundido al final; tiene que ser libre de derechos). Sin lista de clips usa todas las tomas.
- Menú «Trailer → Armar borrador (clips del commit actual)» para rearmar sin regrabar. ffmpeg se busca en `FFMPEG_DIR`, el PATH o la instalación de winget. Deja `montaje-ffmpeg.txt` (comando) y `montaje-ffmpeg.log`; el resultado va a `Logs/trailer.txt` (`MONTAJE OK`/`FAIL`).
- Tests: `TrailerMathTests` (+2: argumentos de ffmpeg y `edit.json`). EditMode 1870/1870. Probado sobre las dos tomas de ejemplo: 20 s a 1080p con sonido.

## 2026-12-09 — Trailer regrabable: grabador, actores y tomas como datos (TRAILER_PLAN partes 1, 2 y 3)

- Pedido de Tamara: un trailer para YouTube que se vuelve a grabar solo con cada update ([TRAILER_PLAN](TRAILER_PLAN.md)).
- **Grabador** (`Editor/Trailer/TrailerRecorder`): paquete `com.unity.recorder` 5.1.8 (solo Editor). Menús «SpellSimulator → Trailer → Grabar todo», «Grabar todo (4K)», «Grabar toma…» y «Cancelar grabación». Cada toma entra a Play, corre y se graba con Unity Recorder a 1920×1080 y 60 fps con tiempo fijo; los clips van a `Recordings/Trailer/<commit>/<id>.mp4` (ignorado por git) y el resultado a `Logs/trailer.txt` (PASS/FAIL en la primera línea).
- **Tomas como datos** (`Data/Trailer/shots.json`, `Trailer/TrailerShotData`): id, duración, preroll, ancla (`player` o `world`) y desplazamiento, actores con aspecto, inicio y acciones, cámara (`spectator` con una toma del espectador, `path` con un recorrido Catmull-Rom entre poses, o `actor`), y `actorsFrom` para ver la misma escena con otra cámara. Dos tomas de ejemplo: aérea multijugador y tercera persona.
- **Actores** (`Trailer/TrailerActor`, `TrailerDirector`): cuerpo del vestidor con aspecto propio (`PlayerAvatar.CreateRemote` + `RemoteAvatarPose`), registrados en `PlayerRegistry` como no locales (el espectador los sigue), con un lienzo y una pluma clonados de la escena sin física ni interacción. Acciones `walk`, `face`, `draw` (sigilo, signos y anillo con las plantillas del diccionario, pluma a velocidad constante), `cast` e `idle`. Se apoyan en el piso con un rayo y no alocan por cuadro salvo al cerrar un trazo.
- `SpellCaster.Cast(canvas, caster)`: lanzar con la cabeza de otro jugador (decide por qué cara sale el hechizo). `SpectatorCamera.Overlay`: el trailer apaga el cartel de ayuda.
- Tests: `TrailerMathTests` (8). Smoke: `HarnessTrailer` (registro, cuerpo, lienzo, sello de 9 trazos, hechizo activo, borrado y salida del espectador). EditMode 1868/1868; el smoke solo falla en los 6 chequeos de VR y tutoriales que ya fallaban (KI-214).

## 2026-12-09 — Modo espectador para grabar el multijugador (PC1)

- Pedido de Tamara para el video de entrega: grabar a 2 o 3 jugadores desde afuera. **F8** (en PC o en el Editor, o `-spectator` al abrir) pasa a una cámara sin cuerpo.
  - Hay 6 tomas: vuelo libre, tercera persona, primera persona (con la cabeza suavizada), grupo (encuadra a todos), aérea y puntos guardados (con un paneo lento).
  - Las transiciones son suaves y hay director automático (G), que prioriza movimiento y hechizos.
  - Controles en GAME_DESIGN (Controles → Modo espectador).
- Sin cambios de protocolo: el avatar propio se estaciona en (0, −400, 0) por el camino del `driver` de las pruebas (`NetPlayer.ApplySpectator`). `NetCast` avisa localmente de los hechizos ajenos (`SpellActivity`). Toma la cámara como el menú (apaga el CinemachineBrain) y cierra la entrada con `InputGate.None`.
- Tests: `SpectatorMathTests` (10). Smoke: `HarnessSpectator` (entrar, punto guardado, grupo sin jugadores → libre, salir y restaurar). Docs: GAME_DESIGN, STRUCTURE.

## 2026-12-09 — controles23: los botones de VR se llaman «Gatillo de abajo» y «Gatillo de arriba»

- Tamara: en vez de «Agarre» y «Gatillo», el nombre dice dónde está el botón: el de abajo (dedo mayor) agarra, el de arriba (índice) usa. Los carteles ya lo decían (textos23); ahora también la HUD, las pistas de las herramientas, la ayuda de la mano, la barra de la muñeca, el cartel de controles, el grimorio, el aviso del cinturón y GAME_DESIGN.
- Las claves internas de `ControlScheme` (mapa de VR, formas, colores) y `VrWorldHudMath.ButtonSprite` pasan a `GripName` / `TriggerName`; los colores en rojo tinta de iconos23 no cambian.
- Tests: `ControlSchemeTests`, `VrHandHelpTests`; smoke de controles en `HarnessPlaySmoke`.

## 2026-12-09 — Libros abiertos en los atriles y pasar la hoja barriendo (libros23)

- Pedido de Tamara: todos los libros de los atriles se ven abiertos en su primera doble página (PC y VR) y se hojean ahí mismo. Cada `LibraryBook` sin Rigidbody arma al despertar un libro 3D abierto con el modelo de `VrHeldBook` (que ahora tiene instancias de atril), acostado sobre la tabla y leído desde el lado bajo; el libro cerrado queda oculto y su collider sigue (agarrarlo lo abre en la mano y el del atril se esconde hasta que vuelve).
- Gesto nuevo para quienes no logran agarrar la hoja: **barrer** la página sin agarrar (mano abierta, índice o mando), de derecha a izquierda = siguiente y al revés = anterior. `PageSwipe` (lógica pura, +6 tests EditMode): cerca de la hoja (8 cm), recorrido de 10 cm o más en menos de 0,6 s, más de 0,35 m/s, horizontal (2:1) y medio segundo de espera después de cada hoja. Anda en el atril (las dos manos) y en el libro en la mano (la otra mano). La esquina ahora pasa la hoja solo si la mano se retira (no si se desliza barriendo).
- Pistas: «Barré la página o arrastrá la esquina» (primeras veces al acercarse a un atril o abrir el libro, y al pie del libro); textos de controles con los botones por posición (gatillo de abajo / de arriba) en las filas de libros y hojear.
- Código: `PageSwipe`, `VrHeldBook` (atril y barrido), `LibraryBook`, `VrPageFlip` (no camina pellizcando el borde de un atril), `GrimoireTexts`, `VrControlsPanel`; chequeo nuevo en `HarnessHeldBook`. Docs: GAME_DESIGN (controles).

## 2026-12-09 — BRUSHBUDDY22 (PC2): Brushbuddy plantado en las patitas (el «no» ya no gira desde la cola), parado mira al frente y agarrado se apoya en el piso

- **El «no» anclado en la punta de la cola** (build intermedia 8): no era la sacudida (brushbuddy-no20 ya la había corregido) sino la **alegría**. Cada vez que lo mirás de cerca, `BrushbuddyMotion.Wag` giraba `Spine_0` 26° (y `Spine_1`/`Spine_2`), y `Spine_0` es la raíz de la cadena de huesos y tiene el pivote en la punta de la cola: todo el cuerpo barría ±50° alrededor de la cola. Lo mismo, más chico, el serpenteo al caminar, el temblor y el vaivén agarrado. No hay Animator (`BrushbuddySpawner` lo apaga) y la copia de red usa el mismo rig.
- Ahora el rig lo **planta en las patitas** (`BrushbuddyRig.AnchorAtLegs`): `Spine_6`, sobre las patitas traseras, y el rumbo de `Spine_5` quedan donde estarían en reposo, en el plano del piso. La cola se menea, serpentea y se sacude detrás, y lo de adelante no se mueve. Agarrado, la cabeza queda en la mano aunque la cola se meza.
- **Agarrado se apoya en el piso** en vez de atravesarlo: si el piso (`Brushbuddy.FloorBelow`) está más cerca que el largo del cuerpo, se dobla donde llega y lo que sigue queda acostado (`BrushbuddyPoseMath.FoldJoint`, 90° repartidos entre dos articulaciones, continuo).
- **Parado mira al frente** (Tamara: «los ojos en la frente y el gorrito en la nuca»): la cabeza deshace el 75 % de lo que sube el cuello (`HeadCounterPitch`, ~9° arriba en vez de 46°), mirarte la levanta 15° como mucho (antes 40°) y el sombrero se corre 1,5 cm a la cara y se inclina 10° adelante (`BrushbuddyHat`, `BrushbuddyRig.Stand`), todo con la transición. Mirar alrededor y mirar al jugador giran desde `Spine_6` como el «no», y la cabeza gira sobre su propio eje vertical. Test: `BrushbuddyPoseMathTests`. Renders en `Docs/Referencias/WHA/render/brushbuddy22/`.

## 2026-12-09 — Lentes de tinta (PC2): placa en cada lienzo leído y en el objeto mirado (lentes22)

- Lentes de tinta: placa en cada lienzo leído (sigilo, confianza, elemento, signos, forma, potencia y qué sale) y en el objeto mirado (masa, si arde, mojado, se puede escribir…). lentes22

## 2026-12-09 — Piso 1 de la torre: ronda de la baranda con 7 estaciones, cuerdas, farol y cortina (pisos22)

- Plano v3c aprobado por Tamara (`Docs/Torre/v3c/piso1.svg`). Siete estaciones del lado de adentro de la baranda, en sentido antihorario: 1 mesa frente a la escalera (340°), 2 libro, 3 sigilo, 4 Columna, 5 círculo, 6 borrar y 7 primer hechizo (`TutorialLecternRules`). Cerco de macetas, alfombras, sendero de llegada y dos cuerdas de atajo (322° y 224°).
- Guía (`TutorialFloorGuide` + `FloorGuideRules`, con test): solo se prende el farol de la estación que sigue; la cuerda baja de cada tramo cae al cumplir la estación; si te salteás un paso sale «Te salteaste el paso N · Volvé a la estación que brilla» y el farol que falta late.
- La puerta trabada pasa a ser una cortina por guion que se abre al lanzar el hechizo 7 (`TutorialCloth.SetScripted`/`ForceOpen`, `TutorialExercise.Kind.Read` y `Cast`). Se quitaron el candado, los carteles sueltos Ink, Book y Cloth, y el tomo de la tierra (`earth-primer`); «Tomo I: el viento» pasa a «El viento».
- PlaySmoke del piso 1 actualizado. **Pide Build del mapa.**

## 2026-12-09 — Laboratorio 22 (L22a): los botones del banco ya no quedan metidos en la madera

- Los botones se armaban «al ras» de un escritorio macizo: la tapa quedaba en el plano de la madera (titilaba) y al apretarla o elegir una opción se metía adentro con su número; el marco dorado y la marca de «elegido» quedaban enterrados. Ahora se apoyan (marco 8 mm a la vista, cara 2,9 cm arriba) y la marca va sobre la madera. Smoke: «laboratorio 22 (L22a)».

## 2026-12-09 — VR (PC2): el cinturón muestra los objetos guardados (cinturon22)

- Bug de la intermedia 8 (Tamara): en las fundas no se veía lo guardado. La etiqueta mostraba solo la miniatura, una foto en RenderTexture de una
  cámara oculta, pegada 0,2 mm sobre el pergamino. Ahora cada funda llena lleva una **maqueta 3D** del objeto, acostada sobre la etiqueta y de
  frente a los ojos (hasta 5,2 cm): son sus propias mallas y materiales, los mismos que ya se ven en el mundo (`VrBeltVisual.SetModel`).
  La miniatura queda para lo que no tiene mallas, y apagada para lo que está en la mano.
- `VrBeltMath.SortAxes` / `FitScale` con test. Smoke: «cinturón VR: el objeto guardado se ve en su funda» (`HarnessRuntimeMaterials.CheckBeltModel`).
- Capturas: menú «Capturas del cinturón VR (cinturon22)» con una varita y un sello de ejemplo. Docs: CHANGELOG.

## 2026-12-09 — controles22: la herramienta queda en la mano y no se pierde (VR)

- Tamara (build intermedia 8): mantener el grip para dibujar cansaba la mano y las herramientas «desaparecían» (volvían solas al cinturón).
- Con mandos, la herramienta tomada con el Agarre queda en la mano; otro toque la suelta: junto a la cintura vuelve a su funda (el cinturón), lejos cae al mundo con la velocidad de la mano y sale del slot (`HandleVrToolRelease`). Con manos rastreadas no cambia.
- Caída lenta: 3 s con arrastre 10 (~1 m/s) y giro amortiguado (`SlowFallMath`). Las herramientas que caen dejan motas y, quietas, su contorno late 6 s con un brillo que se ve a través de lo que las tape (`LostToolBeacon`, shader `Resources/LostGlow.shader`).
- `PlayerInteractor.RecallLostTool()`: la última herramienta soltada vuelve a su funda (para un botón del reloj o del cinturón).
- Tests: `Controles22Tests`. Docs: GAME_DESIGN (Mano principal).

## 2026-12-09 — Espejo de la torre a la altura justa: luna de 0,25 a 2,55 m del piso (espejo22)

- Tamara: «está muy bajo». En main la escena todavía tenía el espejo de espejo18: el Build posterior a espejo21 no se había corrido. La luna iba de 0,05 a 1,95 m sobre las tablas y el marco casi tocaba el piso. Además, la raíz del espejo estaba en la base de la torre, 5 cm por debajo de las tablas de la planta baja.
- Ahora la luna de 1,30 × 2,30 m va de 0,25 a 2,55 m sobre el piso (antes, con espejo21, iba de 0,07 a 2,37 m). El marco queda de 0,17 a 2,79 m y la raíz se apoya sobre las tablas (`WhaMirror.TowerFloorTop`). La caja de colisión mide 2,85 m de alto. Es el único espejo de la torre.
- **Pide Build del mapa.** Test nuevo: `MirrorSizeTests.AlturaDeMontaje`.

## 2026-12-09 — VR (PC2): fundas del cinturón pulidas (cinturon21b)

- `VrBeltMeshes.Pouch` y `VrBeltMeshes.Flap` (con test de medidas y de que las caras miran hacia afuera): la funda deja de ser una caja.
  Se angosta hacia abajo, tiene esquinas y fondo redondeados, y una tapa curva que cae por el frente con dos costuras y un botón de bronce.
- Etiqueta: cuelga de la presilla por una argolla, se apoya en la tapa y mira a los ojos (28°, entre de pie y sentada); asoma sobre el frente.
- Un solo cuero para las tres fundas y su tapa: la vacía se nota por la etiqueta sin miniatura y la resaltada se aclara (antes eran
  tres colores: vacía, con cinturón y sin cinturón).
- Capturas: menú «Capturas del cinturón VR (cinturon21b)» → `Docs/Capturas/cinturon21b/`, con un primer plano de las fundas.
  Docs: CHANGELOG.

## 2026-12-09 — bolos21b: pista del Orbe junto a los bolos

- `GlyphHintSpot` (Learning, con `GlyphHintMath` y test): al acercarse al atril del ejercicio 1 sin saber el Orbe sale una pista de
  primeras veces (`Hints`: HUD en PC, cartelito en VR) con dónde aprenderlo. Se apaga al aprenderlo o tras 3 llegadas; vuelve con «Volver a mostrar ayudas».

## 2026-12-09 — bolos21: tierra + Orbe = pelota de piedra

- El hechizo de tierra con el signo Orbe hace una pelota de piedra redonda que rueda (`RockMath.IsBall`, variante `RockSpell.BallVariant`,
  collider esfera, freno de giro 0,2), en todo el mundo. La roca de cueva-tierra18 se arrastraba y fallaba el ejercicio 1 de los bolos (3/24).
- Bolos: el ejercicio 1 pide tierra + Orbe (plaquita del atril y cartel); el smoke dibuja ese sello. Simulado: la pelota voltea los A 23/24.
- Docs: GAME_DESIGN (tabla de signos), MAGIC_SYSTEM (ley 9), GLYPHS.

## 2026-12-09 — fisica21b: molino con la junta en su eje, resorte del muñeco del jardín y diagnóstico del vidrio

- Molino (KI-204, «giro 0,0 rad/s, balde 0,00 m»): la `ConfigurableJoint` del rotor tenía el ancla 0,9 m arriba del eje (Unity la pone sola y `MapWindToys.Mill` no la corregía); el rotor giraba alrededor de otro punto y las palas se trababan contra el suelo y el poste. `MapWindToys.Mill` pone `anchor = 0` y `Windmill.CenterAxle` (en `Start`) corrige las escenas ya armadas. Ahora gira mucho más con el mismo empuje (50 contra 15 rad/s): si se ve rápido, bajar `spinTorquePerMeter` o subir `angularDamping`.
- Jardín de viento: el muñeco A quedaba subamortiguado y a los 3 s se hamacaba 6–9° (el smoke pide < 6°). `MapWindGarden.DummySpring` 250 y `DummyDamper` 35 (antes 160 y 7): se queda quieto en ~2 s; una ráfaga lo inclina algo menos. Necesita Build del mapa.
- Smoke del vidrio de la terraza: si el jugador pierde vida, el mensaje dice cuánto, a cuántos segundos, la velocidad vertical y si estaba en el piso. Test `Fisica21bTests` (3). Bolos con el sello: sigue pendiente de decisión (plan en `Logs/tanda/fisica21b.md`).

## 2026-12-09 — Mando completo (gamepad21): Start pausa, Select separado y los atajos que faltaban

- Start = Esc; Select toque = vista completa o fijar el grimorio, mantenido 1,5 s = reiniciar (antes hacía las dos cosas a la vez); X mantenida = cambiar de tinta; RB toque = dar vuelta la hoja, mantenido = zoom; B toque = deshacer, B mantenido + stick der. = girar lo sostenido (como en PC desde controles21); cruceta ▲▼ = rueda; ◀▶ = páginas u objeto de la barra (`HotbarMath.Step`). Lógica de toque/mantener en `GamepadTapHold` y `PlayerInputReader.Gamepad`. Ayuda y grimorio con hoja «Mando»; GAME_DESIGN con la tabla. Tests `GamepadMapTests` (5) y `ControlSchemeTests`.

## 2026-12-09 — VR (munecas21): un mini menú en cada muñeca con el gesto de mirar la hora

- Las dos muñecas abren con el mismo gesto: dorso a los ojos, muñeca en la mirada y de costado, mano quieta y sostenido 0,25 s, una por vez (`VrWristWatchMath`, puro, con `VrWristWatchMathTests`; `VrWristGesture`, con `LogPoses` para calibrar en el Quest). Antes se abría mostrando la palma, al revés de un reloj y en el gesto del sistema del Quest con manos.
- Izquierda: la barra de objetos, con una línea de leyenda de primeras veces. Derecha (`VrWristActions`, absorbe y borra `VrHandButtons`): Deshacer, Dejar flotando, Recargar, **Fijar grimorio** (paridad con la B de PC; `Grimoire.ToggleFocus`), Ayuda (abre `VrHandHelp`, que ya no tiene gesto propio), Menú y Cinturón aquí; con manos además Limpiar dedo, Altura y Reiniciar. Los comandos de los botones andan también con mandos (`PlayerInputReader.ApplyHandCommands`). Docs: GAME_DESIGN (Nombres en VR y manos), grimorio y cartel de controles.

## 2026-12-09 — VR (PC2): cinturón nuevo (cinturon21: arreglo, altura sentada o parada, look y notita de gestos)

- **«Las herramientas no vuelven al cinturón»:** al soltar el agarre la herramienta sí se guardaba, pero sin avisar el cambio (`PlayerInteractor.FollowVrTriggerGrab`: `StowMain` sin `RaiseChanged`). El cinturón y la muñeca no se redibujaban y la funda quedaba vacía. Ahora avisa.
- **Altura (Tamara: «sentada no llega»):** postura en Ajustes → Controles → «Cinturón»: De pie (como antes), Sentada (0,47 m bajo los ojos y 31 cm de radio, para no quedar sobre los muslos) o A medida. «Cinturón aquí» (`VrInventoryBelt.BeginCalibration`, botón de la muñeca derecha de hud-ui) espera el próximo agarre con una mano en la cintura real y guarda esa altura y distancia (`PlayerSettings.VrBeltPosture/Drop/Reach`, `VrBeltMath.Calibrate`).
- **Look nuevo** (`VrBeltVisual`, mallas en `VrBeltMeshes`): correa de cuero curva con costura y hebilla de bronce; 3 fundas (a −35°, 0° y +35°, 16 cm entre sí) con la miniatura del objeto en una etiqueta redonda que mira a los ojos (la de la herramienta que está en la mano queda apagada: se ve adónde vuelve); frascos de vidrio con el nivel de tinta de su clase; el grimorio colgado de un aro. Al acercar la mano se enciende un aro dorado, la pieza crece y vibra.
- **Notita de gestos (solo con manos):** papel con lacre metido en la correa (adelante a la izquierda). Con el puño se abre en la mano como tarjeta con los gestos (el resumen de vr-manos, `VrControlsPanel.HandGestureNote`, de manos21; la guía completa es «Controles» en la muñeca) y al abrir la mano vuelve.
- Tests `VrInventoryMathTests` (postura, calibración, nivel del frasco, menú, disposición y mallas). Smoke: «cinturón VR» ahora pide la correa, la hebilla, las fundas, los frascos, el grimorio y la notita. Capturas: menú *SpellSimulator/Harness/Capturas del cinturón VR (cinturon21)* → `Docs/Capturas/cinturon21/`. Necesita Build.

## 2026-12-09 — VR con manos (manos21): guía solo en el tutorial, rayo de la pluma desde la punta, pistas de gestos, paso fino y soltar sin lanzar

- La guía de controles con manos ya no sale en el menú: se abre una vez en el tutorial a los 3 s, se agarra y se mueve, y se reabre con «Controles» del reloj (antes «Ayuda») o desde el cinturón (`VrControlsPanel.Toggle`/`Open`; nota de gestos en `VrControlsPanel.HandGestureNote`).
- Con una pluma en la mano el rayo sale de la punta con el mismo suavizado del trazo (`PhysicalTool.TryGetDrawAim`, mandos y manos) y el punterito también sale con manos. Pistas de primeras veces de los gestos (`VrHandHints`).
- En VR la velocidad sigue a cuánto se empuja (`MovementMath.VrSpeedFraction`, también con mandos) y cerca de lienzos el pellizco camina más lento. Con manos, soltar solo arroja con un gesto claro de tirar (`HandReleaseMath`); si no, cae casi quieto. Con una hoja en la mano, pellizcarla con la otra mano y arrastrar la aleja o la acerca (`PlayerInteractor.HandReach`, también lo sostenido a distancia). Test `HandReleaseTests` (4).
- Pendiente de docs (GAME_DESIGN «Manos sin mandos» y GrimoireTexts): «Controles» en el reloj, paso fino, soltar quieto / gesto de tirar, pellizco de la otra mano para alejar, «Volver» del menú pellizcando, sacar «dorso = fijar el grimorio» y «mantener el dorso = flotar», giro con pulgar arriba.

## 2026-12-09 — Smoke de KI-193 con escenario fijo (fisica21)

- El FAIL «el jugador empuja la hoja del piso 12,1 cm» no venía de la matriz: Player choca con lienzos y atriles igual que Default y la protección de VR (`PlayerPassThrough`) ignora por collider, sin depender de la capa. `HarnessPassThrough` copiaba la primera hoja y el primer atril que daba Unity, y con la escena regenerada podía tocarle la hoja gigante del campo o el atril de 80 kg, que arrancaban tocándose: el atril corría la hoja. Ahora elige siempre la hoja de papel más chica y el atril de ~25 kg, los separa, comprueba que la hoja quedó ignorada y nombra los dos en el reporte. Solo Editor; sin ProjectSettings.

## 2026-12-09 — piso-agarre21: el piso de agarrar y tirar de la torre (piso 2), en el orden del camino

- Las estaciones pasan del disco norte al orden del camino (de la escalera, 0°, en sentido horario hasta la bajada, 198°): agarrar y soltar (libro de cerca, maceta de lejos), dejar flotando, lienzo en el aire, lienzo vertical, diana y la pila al final. Alfombra-sendero azul con chevrones (`Tutorial_Runner_2`). Carteles de madera fijos detrás de cada estación (centro a 1,75 m), el de la diana al costado; fuera los carteles flotantes y la mini pizarra. El rincón de lectura de `TowerDecor` pasa al disco norte. Todo en `GrabFloorRules` (lógica pura).
- Textos VR del piso 2 con el mapeo de controles21 (`VrTutorialTexts`); el cartel 5 del piso 1 dice «Ctrl+Z o G: deshace». Chequeo nuevo en `HarnessPlaySmoke`. Test `GrabFloorRulesTests`. Necesita Build del mapa.

## 2026-12-09 — Carteles (carteles21): los carteles de pared de la torre quedan fijos

- Revisión de todos los carteles de tutorial contra la línea de juego de cada estación: los de las zonas, el Archivo, los juguetes, el piso de dibujo y la terraza no tapan. Los de pared de la torre (`MapTutorial.WallCard`: `Note_Tutorial_Door`, `Ink`, `Book`, `Cloth`, `Practice`, `Pile`) quedan fijos (antes flotaban a 7 cm y se despegaban). Los del piso 2 los reubica piso-agarre21. Necesita Build del mapa.

## 2026-12-09 — Espejo de la torre más grande: luna de 1,30 × 2,30 m y más rango (espejo21)

- Tamara: «sigue siendo chico». La build intermedia 2 (a420f774) sí aplicó la luna de 0,90 × 1,90 m de espejo18 (`Wha_MirrorPane`: semiejes 0,45 × 0,95). Pero es un óvalo: arriba se angosta, y a la altura del sombrero quedaban 27 cm de medio ancho. Además, en VR el reflejo se apagaba a 3,5 m del vidrio.
- Ahora la luna mide 1,30 × 2,30 m y arranca a 0,12 m del piso. El marco queda de 1,49 m de ancho, entre 0,04 y 2,66 m de alto, y entra en la cara de 288° del muro de la torre. La caja de colisión pasa a 1,6 × 2,75 × 0,28 m.
- Rango: el reflejo se prende a 5 m (4,5 en VR; antes 4 y 3,5), copia el cuarto y los cuerpos hasta 4,5 m delante del vidrio (antes 4) y se funde a la niebla entre 3,5 y 4,5 m (antes 2,5–4). Se mantiene dentro del radio «cerca» del LOD de remotos.
- **Pide Build del mapa**: la luna, el marco, el pie y el cuarto reflejado se hornean ahí. Tests `MirrorSizeTests` (5 con los casos: un jugador de 1,75 m con sombrero se ve entero, con 20 cm de aire, con los ojos de PC y de VR); `RemoteLodMathTests` se actualizó.

## 2026-12-09 — smoke21: dos FAIL del smoke de la PC1 (vista de frente y contorno A2)

- Vista de frente: el chequeo raycasteaba todas las capas contando triggers y fallaba si un trigger ajeno quedaba entre los ojos y `Easel_Door_Canvas`; la pluma solo mira la capa de lienzos. Ahora saltea triggers, falla solo con un collider sólido y dice cuál lo tapa (`HarnessVrCanvasView.EyeRayBlocker`).
- Contorno A2: opt-mapa saca Read/Write a las baldosas; sin leer la malla se mira el canal de tangentes y el pass `InkOutline` del material (`HarnessPlaySmoke.CheckWhaProps`). Solo Harness; el juego no cambia.

## 2026-12-09 — farol21: el farol testigo del salto de la terraza cuelga del poste del techo

- Terraza: el farolito `TerraceCheck_Jump` cuelga de un brazo de hierro del poste del techo de al lado (288°), a 2,5 m y a ~1 m de la línea del muro, fuera de la franja del salto. Antes estaba sobre el muro, justo donde se salta y a la altura de la vista. `CheckLamp` suma brazo de largo variable y versión sin poste al piso. Necesita Build del mapa. Test `Farol21Tests` (1).
## 2026-12-09 — audio21: sonidos del equipo (Lucio) en el juego

- 22 audios nuevos en `Audio/Equipo` (5 «.wav» eran MP3 por dentro: se importan con su extensión real; `glass_chime2` era copia de `glass_chime`; el recorte del anime `witch-hat-atelier.mp3` queda fuera a propósito).
- Brushbuddy (solo sonido, sin partículas): gorjeos al alegrarse, susto al sobresaltarse y al huir del fuego (uno solo si llegan juntos), al levantarlo un chillido o gorjeo al azar o nada (25 %), chillido cada 6-12 s mientras te sigue, pasitos al gatear y «cute moves» en el meneo cuando lo mirás de cerca (`BrushbuddySounds`, con test). Al agarrarlo ya no suena el agarre genérico.
- Reemplazos: paso de madera, páginas (3), puerta al abrir (+ crujido viejo), salpicadura, cascada y fuego de lo que arde. Los sintetizados no se borraron: `AudioSetup.UseSynthInsteadOfTeam` los vuelve a poner; los pajaritos sintetizados se prenden en el `AudioDirector` (`syntheticBirds`, apagado).
- Fondo 2D: bosque con pájaros, en estéreo (`AudioImportRules.IsStereoBed`, nombre con «_bed»). 3D: viento entre los árboles en las 3 arboledas más tupidas y el arroyo en 2 puntos del río (`MapAmbience`, lo llama `MapBuilder.Build`; menú SpellSimulator/Audio/Emisores de ambiente).
- Faroles: los del tutorial, la lección de runas y la lámpara de la luz suenan con `lamp_lit` al prenderse (`LampSound`). El carillón del jardín suena con la campanilla del equipo; `BellRinger` ahora varía el pitch al azar en cada toque (antes fijo por clip).
- Pitch al azar: pasos y páginas ±8 %, golpes, salpicaduras y agarrar ±10 %, Brushbuddy ±12 %, loops sin variación. Escena: solo `Map/AmbienceAudio` y el clip del carillón.
- Ajuste tras probarlo (Lucio): bosque de fondo 0,4 → 0,15, viento en los árboles 0,55 → 0,25, cascada 0,9 → 0,6 y faroles 0,8 → 0,5. Fuego medido en Play: al iniciar no suena ninguno; el loop se pega solo al objeto que arde (prueba: la fogata) y se corta al apagarse; al lanzar el hechizo suena solo el `cast_fire` corto.
- **Fuego mientras haya llamas** (Lucio): el hechizo de fuego suena desde el golpe hasta que la llama se achica (`SpellOutputController.ManifestationSpawned`) y el pasto que arde suena con un loop en la llama más cercana al oyente, más fuerte cuanto más pasto arde cerca (`FireAudioMath`, `AudioDirector.SetLoopVolume`); los objetos prendidos ya sonaban. Medido en Play: hechizo, pasto y arbusto suenan juntos; al terminar la llama y apagarse el pasto se cortan (los robles que siguen ardiendo, no). `StopLoop` ahora limpia también el loop de un objeto ya destruido.
- **Sonidos nuevos:** pasos en pasto (4, reemplazan Kenney), piedra que choca o se rompe (`rock_impact` mezclado con Kenney, pitch ±15 %), «plop» para lo liviano que cae al agua (`GameAudio.SplashCue`, fuerza < 0,35), papel al agarrarlo y al chocar (4 variantes; soltar sigue con cuero; 60 papeles de la escena pasan a `impact_paper`), vidrio de la terraza al romperse (`glass_shatter`, pitch al azar, ya no se dobla con un solo clip) y Brushbuddy que se sacude al mojarse (`buddy_shake`).
- Verificado: compila limpio, EditMode 1738/1738 (`AudioTests` nuevos).
- **Mezcla según dónde estás** (Lucio, `AmbienceMix`): con el menú principal abierto la cascada, el arroyo y el viento de los árboles bajan al 15 % (arrancan ya bajos, sin pico al iniciar); dentro de la torre el fondo del bosque (pájaros) baja al 30 %; fundido de 1,2 s. Medido en Play: cascada 0,378 → 0,057 en el menú, pájaros 0,095 → 0,028 en la torre.
- **Brushbuddy se sacude al salir del agua**: antes solo se sacudía con un hechizo de agua; ahora también al salir del lago o del río apenas pisa tierra (ventana de 4 s, `BrushbuddyBrain.DryOffWindow`), con su sonido `buddy_shake`. Medido en Play. EditMode 1739/1739.
- Pasos en pasto más bajos (0,35 → 0,22) y con más variación de tono (±8 % → ±14 %). Smoke: 4 FAIL ajenos al audio (linterna de Coco, `Easel_Door_Canvas`, bolos KI-203 y molino KI-204); el del jardín y dos del mapa de la torre fallan a veces (pasaron en la segunda corrida). Sin probar a mano ni en Quest.

## 2026-12-09 — controles21: el Agarre agarra, el Gatillo usa (VR) y Ctrl+Z / G deshace (PC)

- VR (Tamara): el Agarre (gatillo de abajo) agarra y sostiene todo; el Gatillo (índice) dibuja/borra a distancia y aprieta botones. Mano vacía: el Agarre cierra pulgar, mayor, anular y meñique y el Gatillo el índice (`VrGripPose` por dedo).
- De cerca (15 cm, contorno celeste, sin rayo): queda pegado con su pose; otro toque lo suelta (mantener: flota). De lejos: el rayo sostiene mientras se mantiene el Agarre y al soltar se arroja. Herramientas: se sostienen con el Agarre y vuelven al cinturón.
- B ya no suelta: mantenido deja flotando; deshacer con la mano principal izquierda es un toque de B (X con la derecha).
- Herramientas y lienzos soltados sin envión caen lento 1,5 s (`SlowFall`).
- PC: el clic derecho solo gira; deshacer es Ctrl+Z o G (el clic de la rueda ya deja flotando).
- Paridad docs/código: zoom es Alt izquierdo (no X), «flotar con G» corregido (E mantenida / clic de la rueda), sin «C tumbarse» en el grimorio, fuera las teclas 5-0 de grosor (`WidthPreset`, sin uso). Al soltar una herramienta que vuelve al cinturón se avisa el cambio de inventario (`RaiseChanged`): antes la ranura quedaba dorada y sin ícono.
- Tests: `Controles21Tests`, `VrNearGrabTests`, `ControlSchemeTests`, `VrWorldHudMathTests`. Docs: GAME_DESIGN (controles).

## 2026-12-09 — Laboratorio 20 (L20d): atril del grimorio y «Probar»

- A la izquierda del arco hay un atril: su botón «Grimorio» acopla tu mismo grimorio abierto en Glifos (`Grimoire.OpenDocked`, `LabGrimoireLectern`).
- En el laboratorio, la página de cada glifo tiene «Probar», que lo pone en el sello del banco: un sigilo como sigilo, un signo como tipo de signo (con 4 si no había). El libro avisa por evento (`Grimoire.GlyphTryRequested`). Tests: `LabL20dTests`. Smoke: «laboratorio 20 (L20d)».

## 2026-12-09 — Laboratorio 20 (L20c): espejo del atril, guía de 3 pasos y fantasmas del campo

- Un tablero bajo detrás de LANZAR muestra «Así queda tu sello» (el lienzo del atril alto, sin girar la cabeza: `LabCanvasMirror`) y la guía ① Elegí los glifos → ② Dibujá o ajustá → ③ Tocá LANZAR, con el paso actual encendido (`LabStepGuide`).
- En el campo, una flecha marca hacia dónde y qué tan fuerte va a soplar el viento, y un aro dónde y qué tan grande prende el fuego. Brillan al cambiar (`LabFieldGhosts`). Tests: `LabL20cTests`. Smoke: «laboratorio 20 (L20c)».

## 2026-12-09 — Piso de dibujo de la torre rearmado (piso-dibujo20)

- Diseño de Tamara: al llegar por la escalera, una mesa larga tapa el paso a propósito (plumas, tintero de RECARGAR, el libro básico nuevo «Sigilo, símbolo y círculo», el Tomo II y el cinturón) y el recorrido sigue en sentido horario por atriles a 45° con su cartel numerado del 1 al 6: sigilo, símbolos, círculo, borrar y el atril de la tierra, cuya piedra cae en un pedestal bajo con borde (`TutorialLecternRules`, con test).
- La puerta del piso 1 está trabada con candado: cede ±4° al empujarla y solo la abre un golpe fuerte, la piedra tirada (`ClothRules.ShouldOpenLocked`, `TutorialCloth.SetLocked`). Carteles de pared y de la planta baja corregidos; `glifos.json` admite páginas. Necesita Build.

## 2026-12-09 — Música con los OST y sonidos nuevos (audio20)
- La música son los 3 OST del equipo (intro una vez, después 2 y 3 alternados); el pad sintetizado sale del build. Los sliders de Música y Efectos actualizan también los loops que ya suenan, el vidrio que se rompe y la campana. El pool de voces tiene prioridad (`VoicePoolMath`): un paso o un golpe no corta un hechizo. Libros, descubrimientos y reinicio suenan en 2D (`Play2D`). La música baja en el menú de pausa y se pausa sin foco.
- Sonidos nuevos con clips de Kenney que estaban sin usar: carga e impacto del hechizo, portales, puerta (abrir, cerrar, trabada, destrabada), palancas, roturas por material, agarrar y soltar, salto y aterrizaje, daño, Brushbuddy, nivel y tutorial superados, tinta agotada, descubrimiento y libro en la mano en VR.

## 2026-12-09 — Laboratorio 20 (L20b): − / + con barra, «elegido» claro, textos grandes y LANZAR que llama la atención

- Las flechas ◀ ▶ pasan a ser − / + con ícono y tapa de color, con una barra dorada que muestra el valor. La opción elegida queda con la tecla hundida, marco dorado y tilde. Textos más grandes y en negrita.
- LANZAR es un hongo rojo de 14 cm con un aro que late cuando se puede lanzar y una leyenda que dice qué se lanza (dibujo o sello) o por qué no (`LabLaunchCue`). Tests: `LabL20bTests`. Smoke: «laboratorio 20 (L20b)».

## 2026-12-09 — Mapa del valle ilustrado y tres tableros más (mapa-nexo20)

- El mapa del Nexo pasa a ser cartografía sobre pergamino: borde envejecido, tinta, montañas sombreadas, caminos punteados, rosa de los vientos y título en cinta, todo en Lora.
- Las zonas son sellos de lacre numerados. Los portales muestran su sigilo dorado (el mismo de sus anillos) y, en la leyenda, su código de glifos.
- Se fueron los textos de ayuda («el mapa no teletransporta», código, «cruzalos para viajar», «Apuntá…»): en reposo no hay texto y al apuntar se ve solo el nombre y el uso.
- Hay tres tableros más, del mismo generador: salida de la torre, camino del lago y llegada al Archivo. Cada uno tiene su cruz roja «Estás aquí» (`MapBoardSites`, tests `MapBoardSitesTests`). Necesita Build.

## 2026-12-09 — Laboratorio 20 (L20a): todo en un arco al frente, nada a la espalda

- Tamara no entendía el laboratorio: los tableros de variables le quedaban detrás y un foco lavaba la vista previa. Ahora todo está en un arco frente al jugador (`LabArcLayout`, con test): vista previa y LANZAR al frente (al alcance), escritorios a ±39°, los tableros «Sello avanzado» y «Objeto elegido y entorno» alzados detrás de cada escritorio (siempre visibles, sin tapar el campo), atril alto a la derecha y lugar para el grimorio a la izquierda.
- Se saca el foco `LabLight_Screen`. Mismas funciones y nombres; smoke «laboratorio 20 (L20a)». Plan completo en `Logs/tanda/laboratorio20.md` (L20b-L20d en camino).

## 2026-12-09 — Lienzos: una hoja en la mano se puede alejar, rotar y dejar en un lugar concreto (lienzos20)

- Prueba de Tamara: desde que las hojas y libretas van en la mano (PC, 2026-12-07; VR, KI-176) ya no se podían alejar ni rotar. Ahora
  siguen yendo a la mano al agarrarlas (para dibujar en el aire), pero en PC la rueda hacia adelante o el clic derecho las sacan a
  distancia, al movedor de antes (rueda: distancia; clic derecho + mouse: rotar; Shift + rueda: inclinar; E mantenida o clic de la
  rueda: flotar). En VR, el stick derecho hacia adelante la saca, tomada de donde estaba la mano, y la acerca o aleja; se suelta con
  el gatillo y B mantenido la deja flotando. Acercarla del todo (rueda o stick atrás en la distancia mínima) la devuelve a la mano.
- El pase no suelta la hoja: no cae, no se acopla a un atril y quien la sostiene (`Holdable`, lo que mira la red) sigue siendo el
  jugador. `ObjectMover.Transfer`, `PlayerInteractor.CanvasReach`, lógica en `CanvasReachMath` con `CanvasReachTests`.
- Docs: GAME_DESIGN (Controles), GrimoireTexts y VrControlsPanel.

## 2026-12-09 — BRUSHBUDDY-NO20 (PC2): el «no» de Brushbuddy gira solo de las patitas traseras para adelante

- Tamara: «el no se ve raro, está anclado en la cola». La sacudida de mojado (estado Shake) giraba los 8 huesos y la cola era la que más se movía, así que todo el cuerpo pivotaba desde la punta de la cola.
- Ahora solo giran `Spine_6` (su pivote cae sobre las patitas traseras) y `Head`, con la cabeza un poco atrasada: un «no» con la cabecita. La cola, el lomo y las patitas traseras quedan quietos (`BrushbuddyMotion.ShakeYaw`, `ShakeFirstBone` = 6, 22° por hueso). El rebote y la duración no cambian. Test: `BrushbuddyReactionsTests.Shake_StartsFast_FadesBeforeTheStateEnds_OnlyTheFrontTurns`.

## 2026-12-09 — Lo que flota responde con más vida (flotar20)
- `FloatSpringMath`/`PinnedBody`: resortes más blandos con algo de inercia (ζ ≈ 0,5, sin vaivén quieto). Lo que flota vuelve también de costado (correa de 1,5 m: un golpe fuerte lo deja lejos) y de giro (correa de 30°): al empujarlo, tocarlo o con el viento se corre, se inclina y vuelve. El empujón de la palma en VR lo inclina; lo traído con la palma se queda donde frena (`PinnedBody.Drift`). Tests actualizados.

## 2026-12-09 — Espejo: el vestidor se cierra con E, Esc, B o alejándose (espejo20)

- E sobre el espejo volvía a llamar a `OpenCharacter`, que cierra y reabre el libro, así que el vestidor no se cerraba nunca. Ahora `MirrorWardrobe` alterna: con el vestidor abierto, E (o el gatillo) sobre ese espejo lo cierra, y el cartel dice «Cerrar apariencia». Esc ya lo cerraba el grimorio.
- VR: B lo cierra. Mientras está abierto, B queda reclamado (`PlayerInputReader.VrReleaseClaimed`; el pulso llega en `VrBackPressed`) y no suelta ni deja flotando lo que hay en la mano.
- Alejarse lo cierra: hay que pasar 1,5 m más allá de donde se abrió y estar al menos a 3 m del espejo (`MirrorWardrobeMath`; en VR se abre apuntando desde hasta 8 m). Tests `MirrorWardrobeMathTests` (3). Docs: GAME_DESIGN (Vestidor).

## 2026-12-09 — PLUMAS19 (PC2): lápiz, pinceles y brocha pasan a ser plumas de mojar, una por grosor, con tubito de tinta

- Pedido de Tamara: «son feas; que sean todas plumas y mucho más lindas». Cinco plumas nuevas hechas en Blender (`Tools/Blender/WHA/plumas19.py`, FBX `SM_Pluma_*`): mango torneado laqueado con latón, plumín corto y chato (el de la pluma de Coco) con ranura, agujero y grabado; remate en gota de latón o, en las gruesas, una virola dorada con pluma de ave (raquis visible, punta con caída). Misma punta, largo, collider y RaycastTool que antes.
- **Se distinguen a simple vista:** el plumín se ensancha (aguja, redondo, cuchara, cincel, cartel), cambia el color de la laca, y de los esmaltes, y las tres gruesas llevan una pluma de ave cada vez más grande. Nombres: Pluma fina, media, gruesa, de cincel y de cartel (`BrushRules.Catalog`, grimorio y el cartel de la tienda).
- **Tinta visible en la pluma:** un tubito de vidrio en el mango; la columna de tinta (InkIndicator, pivote abajo) baja con la tinta que queda (`PhysicalTool.inkLevel`, `InkGaugeMath`) y conserva el color de la tinta cargada por MaterialPropertyBlock. ~1100 a 1600 tris por pluma, material compartido.
- Hace falta regenerar el mapa (`ToolModels` arma las herramientas en `MapBuilder.Build`). Renders en `Docs/Referencias/WHA/render/plumas19/`.

## 2026-12-09 — El jugador atraviesa los escombros (opt-faseB-fisica2)

- Pedido de Tamara. El cuerpo del jugador pasa a la capa «Player» (`PlayerLayer`, al despertar `PlayerMovement`), que ya existía y no se usaba, y esa capa no choca con Debris (`DebrisLayer`). En el anfitrión, el contacto de los avatares remotos ignora los escombros. Para lo demás la capa se comporta como Default (piso, agarre, rayos de hechizos y triggers sin cambio). Las máscaras de partículas de `ElementVfx` y `WaterPuddleManager` ya no excluyen Player, así que nada visible cambia. Tests `PlayerLayer_MovesBodyCollidersButNotTriggersOrOwnLayers` y `WaterGroundMask_StillHitsThePlayer`, y chequeo de smoke. «Aplicar ajustes de física» ya se corrió: la matriz va en `DynamicsManager.asset`.

## 2026-12-09 — Cabeza remota cuantizada y búfer de interpolación de 100 ms (opt-faseB-red2)

- `NetHeadPose`: cabeza y esferas de las manos en un solo `NetworkVariable` cuantizado (17 B en VR, 29 B en PC; antes 52 B en cuatro variables), a 20 Hz junto con las manos y el cuerpo y solo si algo cambió; las esferas no viajan si las dos manos de VR tienen seguimiento.
- Búfer de 100 ms (`PoseBufferMath`) con la marca de tiempo del dueño: cabeza, manos de VR y cuerpo remotos se interpolan entre muestras, alineados con la raíz (`NetworkTransform`), sin tirones por paquetes amontonados. `VrRemoteHands.SetSmoothing(false)` en los remotos. Tests `PoseBufferTests` (6).
- **Cambian los `NetworkVariable` de `NetPlayer`: todas las builds (PC, Quest, WebGL y bots) tienen que salir del mismo commit.**

## 2026-12-09 — Presupuestos por cuadro, precalentado de shaders y sello leído en segundo plano (opt-faseB-cpu)

- Presupuestos por cuadro (`FrameBudget`, `FrameBudgetMath`): se aplica por fin el tope global de partículas vivas (`ParticleBudget.MaxAlive`, bajando el `maxParticles` de los sistemas anotados con histéresis), con cuota de emisiones por cuadro (bocanadas, hojas, gotas, agua) y de llamas que arman sus capas (el resto va a una cola), y como mucho 4 hechizos activos en VR.
- Precalentado de shaders durante el menú (`ShaderPrewarm`): estados grabados con `-shaders-grabar` (DX12/Vulkan/Metal), colección de variantes si existe y colección armada con los `ElementLook`; `-shaders-sin-precalentar` para medir sin él.
- La lectura del sello que arranca la carga corre en un hilo de fondo (`SealReadJob`, `AsyncGlyphRelay`); la red la sigue agendando el hilo principal sin bloquear. `-lectura-sincronica` o `SpellCaster.backgroundRead` para volver. Tests `FrameBudgetMathTests` (7), `ShaderPrewarmPlanTests` (4) y `BackgroundSealReadTests` (4, para la PC1).

## 2026-12-09 — VR: post-proceso con AO y bloom de PC; sombras en Quest y WebGL (post-vr19)

- En el visor el post-proceso venía apagado por defecto, y con «Post» prendido y «Brillo» apagado la cámara quedaba sin HDR: el umbral del bloom de VR (1,15–1,3) nunca se alcanzaba y solo se veía el cambio de color. Ahora el visor lleva HDR, brillo y post-proceso Bajo/Medio/Alto según la calidad. Color, tonemapping y rango del bloom son los de la escena, como en PC, y el bloom adaptativo corre también en el visor con el mismo `PcAdaptiveBloom` (`AdaptiveBloomGate`; el píxel de medición es apto para XR). `VrPostProcess` solo baja el costo: bloom a un cuarto de resolución, con 3/4/5 iteraciones.
- Oclusión ambiental en el visor: la feature «SSAO VR» del Mobile_Renderer (solo profundidad, media resolución, 4 muestras, Kawase, después de los opacos; la agrega *SpellSimulator > Visuales PC > Post VR*). Va en Medio y Alto, no en Bajo (`VrPostPolicy`). En WebGL queda apagada.
- Sombras: el bias de Mobile_RPAsset pasa de 1/1 a 0,5/0,5, porque borraba la sombra de contacto de lo fino. Para medir la dependencia de la vista hay un harness nuevo, `HarnessPostVrCapture` (+ `Logs/tanda/capturas_post-vr19.ps1`). Tests `VrPostProcessTests` (5); `GraphicsQualityTests` se actualizó.

## 2026-12-09 — LOD de jugadores remotos (opt-faseB-red)

- Cada máquina anima a los remotos según la distancia y si se ven: cerca todo igual; a media distancia (12–30 m) cada 2 cuadros, sin sombras y con pielado de 2 huesos; lejos cada 4 cuadros, sin dedos y con 1 hueso; fuera de vista cada 8 (`RemoteLodMath`, con histéresis y desfase por jugador). «Cerca» nunca pasa a oculto, por el espejo (espejo18). Manos de VR y Brushbuddy remotos con frecuencia ajustable y tiempo acumulado. Sin cambios de red. Tests `RemoteLodMathTests` (5).

## 2026-12-09 — UI: sin símbolos que faltan en las fuentes (glifos19)

- ◀ ▶ no están en Nunito, Lora ni Liberation Sans y salían como □ en la pista de hojear de VR: ahora «Stick ← → o arrastrá la esquina» (← → están en Symbols SDF, respaldo de Nunito SDF). El botón «↻ Buscar» de salas en red pasa a «Actualizar» (↻ tampoco está en ninguna fuente). «…» sí está en Nunito: el aviso de Ellipsis de la consola era anterior a hud-glifos11.

## 2026-12-09 — Menú: la pregunta de Sandbox se cierra y campo de visión en Ajustes de PC (menu19)

- La pregunta «¿Saltear el tutorial?» no recibía teclas (faltaba `State.Tutorial` en `Update`) y no tenía salida. Ahora tiene botón «Volver» (también con el puntero de VR), se cierra con Esc, B del mando derecho en VR o Este del gamepad, y con un clic en el fondo (que además abre la entrada del menú que quedó debajo). B vale como «volver» en todo el menú de VR.
- PC: campo de visión de 65° por defecto (antes 60), fila «Campo de visión» de 60 a 100 de a 5 en Ajustes → Video, guardada en `PlayerSettings` y aplicada en vivo por `PlayerLook`. En VR no aparece. Tests `FieldOfViewTests`. Docs: GAME_DESIGN.

## 2026-12-09 — VR: el gatillo con la mano vacía cierra el puño (puno19)

- Decisión de Tamara: con mandos y la mano vacía, los dedos siguen al gatillo de forma analógica (`GrabTriggerMath.FistCurl`, de 5 % a 90 % del recorrido) y se abren al soltarlo. Si hay algo para agarrar, el gatillo lo agarra al pasar la mitad y desde ahí los dedos se apoyan en el objeto, como antes. El grip sigue cerrando la mano entera. Con manos rastreadas no cambia nada.
- Multijugador: el cierre de cada dedo ya se mandaba medido de la pose (`VrArmsRig.TryGetHand`), así que el remoto ve el mismo puño sin cambios de red.
- Docs: GAME_DESIGN (Controles). El grimorio y el cartel de controles no cambian: no es una acción nueva.

## 2026-12-09 — Esquirlas de cristal celestes y con brillo (cristales18b)
- `CrystalShards` (sistema global de opt-romper): cada esquirla toma un celeste entre dos tonos, gira y lleva el brillo helado de StylizedLit (`_CrystalGlow` por MaterialPropertyBlock en el renderer compartido). Cada ráfaga suma unos destellos aditivos en un segundo sistema global, con el material de una capa del mismo aspecto y tope de 64 en PC y 24 en VR. Lógica en `CrystalShardsMath` (tests).

## 2026-12-09 — Física con topes para muchos jugadores y mucha destrucción (opt-faseB-fisica)

- Fase B de la optimización (auditoría `fisica.md`), aprobada por Tamara. Lo que ya habían hecho opt-red, opt-romper y flotar-fisico (seguidores de red quietos, collider del corte de a uno por cuadro, esquirlas de cristal en un solo sistema, roca rota escalonada, `PinnedBody` físico) no se toca.
- **Paso máximo de la física a 0,1 s (antes 0,333).** Después de un cuadro lento Unity corre a lo sumo 5 pasos de física, no 16, y el tirón ya no se estira a los cuadros siguientes. Lo deja en `ProjectSettings` el script de Editor `PhysicsSettingsSetup`, que corre solo al abrir el Editor y desde *SpellSimulator/Optimización/Aplicar ajustes de física*. `GraphicsQualityApplier` lo asegura también en ejecución, en todas las plataformas (antes solo en WebGL).
- **Tope global de escombros con física** de 160 en PC y 80 en VR: pool, piezas sueltas de props rotos y rocas (`DebrisPool.TotalWithPhysics`). Con el tope lleno, el pool recicla su pieza más vieja y los props congelan la suya.
- **Piezas sueltas de props rotos:** congeladas 20 s, se encogen y se apagan. Vuelven con el reinicio del mundo.
- **Capa `Debris`:** la crea el mismo script. Escombros del pool y piezas sueltas no chocan con lienzos, herramientas ni el cuerpo visual del jugador. Siguen chocando con el piso, las paredes, el jugador y entre sí.
- **Placas de cristal con tope** de 12 en PC y 6 en VR: la más vieja empieza a achicarse.
- **Piedras de muros, puentes y abanicos de tierra:** la que sale del tope deja de chocar apenas empieza a encogerse.
- **`MagicField`:** si la esfera de un hechizo llena el búfer de colliders (lo estático también cuenta), el búfer se agranda hasta 1024 en vez de dejar cuerpos afuera. Contador `MagicField.SaturatedGathers`.
- **Juguetes de viento:** la brisa los mueve solo con un jugador a menos de 15 m (antes 35 m), medido a cualquier jugador. Lejos, igual responden al viento de un hechizo.
- **Relleno del suelo blando:** recocina un trozo por cuadro y cada 0,5 s, a la misma velocidad.
- Tests: `OptFisicaTests` (6). Smoke: chequeo de tope global y capa en el bloque de escombros. Sin probar en Play: lo mide la PC1 (`Logs/tanda/opt-faseB-fisica.md`).

## 2026-12-09 — Torre: sin «mesas invisibles» ni dibujo en el aire por calcomanías sueltas (PC1)

- KI-235: las calcomanías de tinta (`Inscribable.CreateDecal`) tenían collider sólido y solo seguían a superficies con Rigidbody dinámico. Al
  romper la mesa de trabajo (o mover algo cinemático) quedaban en el aire. Ahora son trigger, siguen siempre a su superficie y se borran
  cuando su collider se apaga. Probado en Play: la de la mesa rota desaparece y la de la maceta flotante la sigue. EditMode 1540/1540, smoke
  sin FAIL nuevos.

## 2026-12-08 — Espejo falso, sin cámara ni RenderTexture (espejo18)

- espejo18: el espejo de la planta baja pasa a ser un espejo falso, sin cámara ni RenderTexture. Detrás del vidrio va una copia reflejada del cuarto (horneada en el Build, una malla con copias *_Reflejo de los materiales) y de los cuerpos cercanos, el propio y los remotos (clones que comparten malla y huesos, shader MirrorAvatar). La luna abre el hueco con stencil y el fondo se funde a niebla entre 2,5 y 4 m. Luna más grande (0,90 × 1,90 m desde 0,10 m). StylizedLit suma _MirrorCopy (CBUFFER) y stencil por propiedad, sin variantes nuevas. Requiere regenerar el mapa o correr Map > Hornear reflejo del espejo.

## 2026-12-08 — Cuadernos: pestañas de colores con el número de hoja y pista de cómo pasar de página (hojear18b)

- Pedido de Tamara (referencia: carpeta acordeón): una pestaña por hoja sobre el borde de arriba, escalonadas, con el número; la de la hoja actual sobresale más y va con su color pleno. Tocarla o apuntarla + gatillo (VR, mandos o manos) o hacerle clic (PC) salta a esa hoja. Una malla compartida, un material compartido con una textura de números hecha una vez y color y número por `MaterialPropertyBlock`; sin colliders (se eligen con un rayo a mano: no tocan la física del cuaderno).
- Pista de primeras veces al agarrar un cuaderno o abrir el libro en la mano, con la API `Hints` de tooltips-primeras18: VR «Stick ◀▶ o arrastrá la esquina», PC «Z / X o flechas: pasá la página». Deja de salir cuando se pasa una página.
- Código: `NotebookTabs` + `NotebookTabsMath` (+5 tests EditMode), `PageHints`; `NotebookPages` las agrega al despertar; `VrPageFlip` (tocar / apuntar), `PlayerInteractor` (clic en PC, pista al agarrar). Chequeo de smoke en `HarnessPageFlip`.
- Docs: GAME_DESIGN (controles), `GrimoireTexts`, `VrControlsPanel`.

## 2026-12-08 — Terraza con lugar al aparecer y agacharse simple (terraza18)

- Terraza: se aparece con lugar, donde termina el hueco de la escalera (todo el tutorial corrido 36°). Agacharse: C alterna (un toque agacha, otro te para), Ctrl mantener; ya no hay tumbarse; bajo un techo no te parás y avisa. Tests `CrouchRulesTests` (3) y `TerraceLayoutTests` (3). Necesita regenerar el mapa (`MapBuilder.Build`).

## 2026-12-08 — VR: hojear cuadernos y el libro en la mano agarrando el borde de la hoja (hojear18)

- Pedido de Tamara: con un cuaderno o el libro de la biblioteca en una mano, la otra agarra el borde o una esquina de la hoja (gatillo con mandos, pellizco con las manos) y la arrastra al otro lado. La hoja se ve doblándose (sigue a la mano, en diagonal si se la agarró de una esquina); si pasa de la mitad da vuelta y vibra, si no vuelve sola. Borde derecho = siguiente; borde del espiral (o la página izquierda del libro) = anterior.
- El stick derecho a los lados sigue pasando de página; el grimorio no cambia. El apretón sobre el borde no agarra otra cosa ni dibuja, y con las manos el pellizco sobre el borde no camina.
- Código: `PageFlipMath` (zona de agarre y doblez, +8 tests EditMode), `PageLeafMesh` (hoja de malla que se dobla, sin allocations por cuadro), `VrPageFlip` (cuadernos: la hoja lleva una foto de la página), `VrHeldBook` (borde entero, doblez y vibración), reclamos en `PlayerInteractor`; chequeos de smoke en `HarnessHeldBook` y `HarnessPageFlip`.
- Docs: GAME_DESIGN (controles VR), textos de controles (`GrimoireTexts`, `VrControlsPanel`).

## 2026-12-08 — Pistas: ningún «Agarrar» mientras se dibuja (tooltips18)

- Prueba de Tamara: mientras dibujaba seguía saliendo «AGARRAR». Ahora no sale con un trazo en curso (`ToolUseTracker` + el botón de usar), ni con la herramienta apuntando a un lienzo desde su mano, ni en el renglón de la tarjeta de la mano que lleva la herramienta (`ControlHintMath`). Con el rayo de la mano libre en VR la hoja se sigue agarrando. Tests `HoverHintMathTests` (+2) y `ControlHintMathTests`.

## 2026-12-08 — Puente del arroyo: si se rompe solo queda fijo y caminable (puente18)

- Puente colgante del arroyo: si se rompe solo (no por una roca pesada) se rearma fijo y se puede caminar. Antes aparecía tirado en el agua. El log dice con qué chocó al armarse (`[Puente] … queda fijo`). Al reiniciar el mundo las tablas viejas se apagan antes de crear las nuevas. `RopeBridgeFallbackTests` (2). No necesita regenerar el mapa.

## 2026-12-09 — VR: el trazo por contacto corta al levantar la pluma y punterito sobre el lienzo (dibujo-vr18)

- Prueba de Tamara con mandos: al dibujar apoyando la pluma la tinta se pasaba varios cm al terminar un sigilo o una columna (margen de salida de 3,5 cm + 0,15 s). Ahora el trazo corta si la punta se aleja rápido del papel (más de 12 cm/s, a más de 1 cm); el margen de 3,5 cm queda para alejarse despacio (círculos largos). Un cuadro suelto fuera no corta (hacen falta 2 seguidos). Vibración suave al levantar. Lógica en `TipContactMath.StrokeExit` con `StrokeExitTests`.
- Con mandos y una herramienta en la mano, un punto blanco chico marca dónde cae el trazo al apuntar a un lienzo (el rayo visible a veces se desvanece antes). Cerca del papel lo reemplaza la marca de la punta.
- Docs: solo este CHANGELOG (los controles no cambian).

## 2026-12-08 — Manos sin mandos: rayo estabilizado, caminar con más margen y menos gestos (manos18)

- Manos sin mandos: rayo estabilizado como el aim de Meta (sale de la mano, hombro que sigue al torso, One Euro, zona muerta de 0,4°, quieto en el clic; `HandAimMath`, 5 tests); caminar con más margen (3 cm de zona muerta, 12 de recorrido) y aro visible; girar con pulgar arriba y golpe al costado; teletransporte confirmado con pellizco; cartel con gestos de base, anillo de pellizco y gesto reconocido (`VrHandFeedback`). Los toques en el dorso siguen andando pero ya no se enseñan.

## 2026-12-08 — Hechizos de cristal celestes y con brillo (cristales18)

- La placa y la esfera del hechizo de cristal usan el shader nuevo `SpellSimulator/CrystalGlow` (Resources): translúcido celeste con facetas que titilan, borde por fresnel, brillo interno y destello del sol, comprimido sin tonemapping. Sigue siendo un solo material compartido con MaterialPropertyBlock. Una sola luz celeste para todos los cristales (`CrystalLight`), sin sombras y con tope de rango e intensidad, más baja en VR (`CrystalGlowMath`, tests). Lo cristalizado tiene borde helado brillante (`_CrystalGlow` de `StylizedLit` por MPB).

## 2026-12-08 — Luz suave: StylizedLit y StylizedFoliage sin bandas toon (sin-celshading)

- sin-celshading (tanda 18): StylizedLit y StylizedFoliage sin bandas toon (luz suave; StylizedLit con `_LightCurve` = 1,6 en los materiales que tenían 2 bandas para conservar el brillo del suelo y las paredes); rim del lado del sol sin corte nítido; `_Bands`/`_Softness` fuera de los shaders y del Editor. Contorno de tinta, LdrGlow, quemado, `_FarFade` y SRP Batcher sin cambios. Pedido de Tamara: la iluminación estaba dispareja. Hace falta `Map > Apply Lighting` (o el Build del mapa) para que los materiales tomen la curva; capturas antes/después con `HarnessSoftLightCapture`.

## 2026-12-08 — BRUSHBUDDY-AGARRAR (PC2): el Brushbuddy se agarra, cuelga de la cabeza y reacciona al caer

- Prueba de Tamara. **Agarrar:** con el gatillo en VR (cerca o con el rayo) y con E/clic en PC, como cualquier objeto (agarre17). Como mide 1 m lo lleva el movedor de objetos en las dos plataformas. Un trigger hijo en la capa Default (`Brushbuddy_Agarre`) es lo que apunta el rayo: desde modelos17 la cápsula está en Ignore Raycast, que el rayo no ve.
- **Agarrado:** no decide nada ni reaparece. La cápsula queda acostada, girada hacia el jugador, y el modelo cuelga de la cabeza con la cola abajo: se hamaca, mueve la cola, patalea tranquilo y dobla el cuello para mirarte (`BrushbuddyGrabMath.DanglePose`). No empuja al jugador.
- **Al soltarlo:** cae dando vueltas (estado Airborne) y al tocar el piso se endereza. Dejado con cuidado (menos de 2,5 m/s al salir de la mano) se alegra con dos saltitos; tirado (Q en PC, envión en VR) se asusta. Después vuelve a seguir al jugador. Vuelve a ignorar los colliders del jugador enseguida: el movedor le devolvía el choque.
- **Multijugador:** cada uno agarra solo el suyo (la copia de red no tiene collider). Los demás ven la copia en el aire, pataleando donde la llevás, y su reacción al caer. `BrushbuddyGrabMathTests` (4 + casos).

## 2026-12-08 — Multijugador 6: el cuerpo acompaña a la cabeza y el código de sala sale del HUD (multiplayer6)

- VR: el cuerpo (en el espejo y en los demás) acompaña a la cabeza. La cabeza gira libre hasta 50°; pasado eso el cuerpo la sigue en el mismo cuadro, y si se queda 2 s mirando a un lado el cuerpo se gira suave hacia ahí, con pasitos. Caminando se alinea enseguida (`BodyTurnMath`, 6 tests). En PC no cambia. `NetBodyPose` suma `BodyYaw` (33 bytes).
- El código de sala ya no está fijo en el HUD: aparece una vez al entrar (6 s), arriba de la lista J y en el grimorio, página Jugadores.

## 2026-12-08 — Contorno de lo apuntado cerrado y en todo lo interactuable (apuntado17)

- Prueba de Tamara (build 15). El casco de `OutlineHighlight` (contorno de apuntado, de libros y herramientas, y resplandor del tutorial) se extruía por la normal plana y en cajas, libros y herramientas quedaba hecho tiras con huecos en las esquinas. Ahora la dirección sale de la posición dentro de la caja local de la malla (`SetHullBounds`, por bloque de propiedades) y el casco queda cerrado, también girado o escalado.
- El contorno de apuntado marca también palancas, botones, perillas, atriles y puertas, saltea el texto 3D y oculta el contorno fijo del objeto mientras lo marca (`SetSuppressed`). Sin materiales nuevos ni pases. Chequeo nuevo en el smoke.

## 2026-12-08 — Correr queda prendido hasta quedarse quieto (sprint18)

- Correr queda prendido hasta que el jugador se queda quieto, en PC (Shift) y en VR (toque del stick izquierdo). Antes lo apagaba soltar Shift o centrar el stick. Se apaga con menos de 0,3 m/s y sin input durante 0,25 s, u otro toque del stick en VR (`SprintLatch`, 4 tests).

## 2026-12-08 — El jugador ya no baja solo por la escalera de la torre (escalera17)

- Torre: el jugador ya no baja solo por la escalera (rampa) al soltar el stick. La frenada sin input ahora va sobre la pendiente y, si el suelo se pierde un instante, se sigue sosteniendo (`GroundHoldMath`, 3 tests). Más fricción en la rampa no servía: en VR el cuerpo no tiene fricción para no pegarse a las paredes.

## 2026-12-08 — MODELOS (PC2): sombrerito del Brushbuddy más chico, el Brushbuddy no frena al jugador y los papeles de los atriles con respaldo y repisa

- Prueba de la build 15 (Tamara). **Sombrerito:** ala de 0,13 m en lugar de 0,2 (más angosta que la cabeza, de 0,16), 2,5 cm hundido en la coronilla y 1,5 cm más atrás, sin tapar los ojos.
- **Brushbuddy en la escalera:** pasa a la capa «Ignore Raycast», así los rayos de piso y de escalón de `PlayerMovement` no lo toman como suelo, e ignora la colisión con todos los colliders del jugador local (renovado cada 2 s). Ya no lo frena ni lo empuja. Coordinado con escalera17.
- **Atriles «flotando»:** los papeles parados tienen respaldo (cuatro listones pegados detrás de los bordes, el centro abierto para el disparo) y la repisa sube hasta el borde de abajo del papel (antes quedaba 4,6 cm más abajo). En el atril de tierra del piso 1, que usa el caballete FBX de 0,9 × 1,2, el respaldo se ata a los montantes con dos brazos por lado y la repisa va de montante a montante. `EaselBackingTests` (3). Hace falta regenerar el mapa.

## 2026-12-08 — Lo que flota tiene física (flotar-fisico)

- Lo que deja flotando el jugador y los props que flotan (piso 2, papeles del Archivo) ya no quedan anclados: `PinnedBody` los deja dinámicos y sin gravedad, con un resorte amortiguado a su altura y freno de aire y de giro (`FloatSpringMath`, tests `FloatSpringMathTests`). Si les pegás, los empujás o les tirás un hechizo, salen volando, frenan y siguen flotando donde quedan. Quietos, duermen: sin costo de física ni poses por red. Se sacó el vaivén de 3 cm. El empujón de la palma en VR y el viento sobre los papeles del Archivo ya no los desfijan. La meta del ejercicio de flotar, el smoke y la red (`ServerFinishHold`) cuentan «flotando» con `PinnedBody.IsFloating`.

## 2026-12-08 — Cueva con interior de roca y rocas de tierra con polvo, tamaño variable y peso (cueva-tierra18)

- La cueva tiene interior de roca: paredes irregulares con la piedra del mapa (`CaveInterior`, sobre los mismos colliders), piso con relieve, peñascos y piedritas, y luz cálida pintada en los vértices. La colisión no cambia. Necesita regenerar el mapa.
- Las rocas de tierra levantan polvo al nacer y al caer (`Puffs`), salen de tamaños distintos (0,82–1,22, 6 formas) y caen pesadas, sin rebote (`HeavyRock`, material `RocaPesada`). `CuevaTierra18Tests` (4).

## 2026-12-08 — Torre sin pastitos flotando, macetas con follaje de Lucio y rocas de tierra de piedra (torre17)

- Torre: las hojas del ambiente ya no cruzan la torre (se veían como pastitos flotando en el tutorial; `AmbientLeavesMath.NearTower`, 12 m) y no crece pasto bajo el talud de la base (`MapDetails.TowerGrassClearRadius`, 8,8 m).
- Las macetas y macetones de la torre tienen follaje de Lucio (tarjetas del atlas de hojas de los arbustos, `TowerDecor_Leaves`).
- Las rocas de los hechizos de tierra tienen forma de piedra partida (lomos, cortes planos, normales suaves; siguen en 80 triángulos) y el material de las piedras del mapa, mate y con la textura pegada a la roca (`_RockObjectSpace` en `StylizedLit`). `Torre17Tests` (4). Necesita regenerar el mapa (reescribe `SpellRock.mat`).

## 2026-12-08 — Carteles del tutorial de la torre con el estilo de afuera (tutorial17)

- Torre (tutorial17): los carteles del tutorial de adentro usan el estilo de los de afuera (tabla de madera, marco oscuro, letras en Lora); pizarritas y placas también en Lora; sin el farol decorativo apoyado en el piso 2 (era estático y parecía agarrable). Necesita regenerar el mapa.

## 2026-12-08 — Palancas que se bajan con la mano en VR (palancas17)

- Pedido de Tamara (build 15). Las dos palancas del juego (saltear el tutorial en la terraza y «sin daño» en el laboratorio) usan `PullLever`: en VR se agarran con el grip y se tiran hacia abajo siguiendo el arco; al llegar al tope hay clic (`ui_confirm`) y pulso en el mando, y se accionan. Al soltarlas vuelven solas a su reposo. Tocarlas o apuntarles ya no alcanza. En PC sigue E y también clic y arrastrar hacia abajo. La de saltear tiene ahora el brazo como mango aparte (pieza `P_Palanca`, pivote en el eje) y baja 45°. La de «sin daño» es un interruptor de dos topes: abajo, sin daño; arriba, con daño. `PullLeverMath` con 4 tests EditMode y smoke que arrastra las dos palancas. Necesita Build.

## 2026-12-09 — VR: rayo desde la pose de apuntado y gatillo único para agarrar (agarre17)

- Prueba de Tamara de la build de la tanda 15. **Rayo:** salía en una dirección rara. Era el eje de la pose de agarre del mando girado 90° a mano (`vrRayPitchOffset`). Ahora la mano libre usa la pose de apuntado de OpenXR, la «aim pose» que usan Meta y el XR Interaction Toolkit: sale del frente del mando, a la altura del índice. `VrAimPose` la lee del Input System (`pointerPosition`/`pointerRotation`) relativa a la pose de agarre, y sin mando real (editor, harness) queda el rayo de antes. Las herramientas siguen apuntando con su propio eje.
- **Gatillo único:** el gatillo agarra todo, también las herramientas del cinturón, los frascos y el grimorio. Mientras se lo mantiene queda en la mano. Al soltarlo, la herramienta vuelve al cinturón y lo demás cae, o sale arrojado si la mano venía con envión; antes caía quieto. El grip ya no agarra ni aprieta. Con manos rastreadas, nada cambia.
- **Sensación:** el gatillo soltaba en el mismo 0,5 con que agarraba, y apoyado ahí soltaba y volvía a agarrar. Ahora agarra al pasar 0,5 y suelta recién debajo de 0,25 (`VrGrabInput`). La pluma sostenida con el gatillo ya no dibuja sola, porque el gatillo también era «dibujar»: se dibuja apoyando la punta o, a distancia, con el Agarre (`PlayerInputReader.VrToolHeldByTrigger`). En VR con mandos se fue el agarre «pegado» del toque corto.
- Textos: `GAME_DESIGN` (Controles), `GrimoireTexts`, `VrControlsPanel` y las pistas de las herramientas. Tests: `VrGrabInputTests` (5).

## 2026-12-09 — Quest: sin «coronas» amarillas de contorno y sin ventanas negras en el último piso de la torre (PC1)

- KI-227: en el Quest aparecían triángulos amarillos sueltos (pasto, faroles, objetos) al mirar ciertos lugares. El static batching
  (prendido en Android, apagado en WebGL) deja en `sharedMesh` la malla combinada del lote, y el resplandor del tutorial (`OutlineHighlight`)
  copiaba esa malla entera para la diana y el soporte del caballete de tierra. Ahora `OutlineHighlight` y `AimOutline` saltean las piezas
  combinadas, y `MapTutorial` saca la diana y el soporte del batching para que conserven el resplandor.
- KI-228: las ventanas altas del norte del último piso daban al voladizo de la terraza (`TowerTop`) y se veía su cara de abajo, azul oscuro.
  `TowerBuilder` ya no las abre en el último piso (test `Slits_NotOnTheLastFloor`). Mapa regenerado.

## 2026-12-08 — Rayo cercano y lienzos de atril (smoke16-rayo)

- El smoke volvió a fallar «agarre de cerca: el rayo cercano no toca Easel_Lake0_A_Canvas». No era el mapeo nuevo del mando: `HarnessNearGrab` no lo usa y el fallo es de geometría. Elegía el primer lienzo según el orden de `FindObjectsByType`, que no es fijo, y tras regenerar el mapa entró uno acoplado a un atril. Ese lienzo es trigger, y `TopPalm` solo miraba colliders sólidos: el «mando» quedaba arriba del centro de la caja, a más de 12 cm del borde inclinado. Ahora la muestra se arma por nombre y siempre lleva un lienzo suelto y uno de atril, y `TopPalm` usa el trigger si el objeto no tiene sólidos.
- `VrNearGrab.AimPoint`: el rayo cercano apunta 1,5 cm hacia el centro del objeto, no al punto justo del borde. Con el mando sobre el borde de arriba de un lienzo inclinado, bajaba paralelo al papel. Lo usan el juego (`VrPointerRay`) y el chequeo.
- Mapeo de Damián (gatillo para agarrar): con el gatillo apretado, lo elegido de cerca o con la ayuda de puntería ya no salta a otro objeto. Antes `FindVrNear` y `FindVrAssist` miraban solo el grip. `PlayerInputReader` no se tocó.
- Tests: `VrNearGrabTests` suma 2 (`TowardCenter` y el lienzo inclinado con la mano sobre el borde).

## 2026-12-08 — Smoke «torre 2, piso 2» y escena vieja (smoke16-piso2)

- El FAIL venía de correr con la escena de `dce50f32`, sin regenerar después de flotar14. El chequeo no cambia; si encuentra 4 flotantes y la caja de ejemplo sin apoyar, agrega «ESCENA VIEJA … correr MapBuilder.Build()».

## 2026-12-08 — Audio precargado y fuentes pre-pobladas (opt-assets, A9a/A9b/H7/H8)

- Solo código y menús; los corre la PC1. `AudioImportRules`: efectos y loops con precarga, la música en Streaming (menú «Optimizacion/Reimportar audio»). `FontBuilder`: «Completar glifos (sin regenerar)» suma `≥ ≤ ‹ › •` y un SDF de símbolos (`→ ← ↑ ↓ ≡`) como primer fallback. `UiToolkitFonts`: fuentes UI Toolkit pre-pobladas y los USS apuntan al `.asset`. `QuestWeightTrim` no toca la UI ni los logos. `logo_circle_mask.png` (sin referencias) pasa a `ArtSource/UI/`. Test `OptAssetsRulesTests`.

## 2026-12-08 — Pinos de la ladera y mallas legibles (opt-mapa, A7/A8)

- Optimización A7/A8 (opt-mapa): los pinos de la ladera van en 24 sectores, sin sombra y sin el pase de tinta (`Stylized_SinTinta.mat`, también el cordón lejano); las hojas sueltas no proyectan sombra. Read/Write queda solo en las mallas generadas que el juego lee (suelo, rompibles, lienzos, colliders de malla y forma del fuego; `MeshReadability`), el resto se apaga al final del Build. Necesita Build (PC1). Test `OptMapaTests`.

## 2026-12-08 — Reserva de efectos para el cuadro del lanzamiento (opt-vfx, A12)

- Reserva de efectos (VfxPool): las pistas de partículas, la floritura y la luz de cada hechizo se crean antes, durante la carga del sello, y el cuadro del lanzamiento las toma hechas (mismo aspecto). El cristal usa un material compartido con MaterialPropertyBlock y AudioDirector busca el listener cada 1 s. Test `VfxPoolTests`.

## 2026-12-08 — SRP Batcher y reactivos quietos (opt-batcher, fase A6/A11)

- StylizedLit con ShadowCaster propio (SRP Batcher compatible, sin UsePass de URP Lit; `_ShadowCull` = Off como antes); ElementReactive solo pone MaterialPropertyBlock si el aspecto difiere del material y solo lo reescribe si cambia; MagicWorld saltea los reactivos quietos (`ReactionModel.IsAtRest`, 4 tests) y reparte el repintado entre ticks. `HarnessPlaySmoke` llama a `ElementReactive.FlushAllLooks()` en el quemado progresivo.

## 2026-12-08 — Optimización de red, fase A (opt-red: A4, A5, H9, H11)

- `NetCanvasSync` ya no escribe un `Debug.Log` por envío y por recepción de trazos (queda detrás de `VerboseLog`, solo Editor o Development Build) y reutiliza listas, tramos y arreglos en cada tick. `NetReactiveSync` y `NetEffectsSync` reutilizan sus listas.
- `NetBody`: el seguidor que llega a su pose (< 0,5 mm y < 0,05°) deja de llamar a `MovePosition`/`MoveRotation` para que PhysX lo duerma; ya no tiene `FixedUpdate`, los recorre `NetWorld` en un solo bucle. `NetBodyMath.Arrived` con test (`NetBodySettleTests`).
- H11: tras aplicar operaciones remotas sin cambios locales pendientes, no se repite el diff entero. H9: lo que llega por red se pinta con `DrawingCanvas.DrawRange` (un cambio de RenderTexture por operación).

## 2026-12-08 — Optimización fase A: una sola lectura del sello por hechizo, sin salidas de debug en las builds (opt-sello)

- **A1** (`Docs/handoff_pc2/auditoria/cpu.md` A1): con el retardo de carga el sello se leía dos veces, al cerrar el anillo y al lanzar (entre 74 y 418 ms cada lectura, en el hilo principal). Ahora la lectura de `TryStartCharge` se guarda en la carga y `Update` lanza con ella. Si el lienzo cambió en el medio (`SealReadStamp`: revisión de la sesión, trazos, puntos y tamaño del lienzo) se vuelve a leer. Lo barato (tamaño en metros, centro, tinta, amplificación del sello compuesto y la hora de activación) se recalcula al lanzar. También se ahorra la segunda lectura cuando la carga lee un sello que no sale (inválido o inactivo) y se lanza en el mismo cuadro.
- **A2**: `recordSeals` (JSON en `persistentDataPath/Sellos`) y `publishDebugImage` (una `Texture2D` por `Classify`) solo funcionan en el Editor y en las Development Build (`DevOutputs.Enabled`), aunque `SystemManagers.prefab` los tenga prendidos. `WebGLBuild`, `QuestBuild` y `BotBuild` buildean con Log y Warning sin stack trace (Error y Exception quedan igual) y después restauran el valor, así `ProjectSettings.asset` no cambia.
- **A3**: `GlyphClassifier` reutiliza la entrada: buffer, copia nativa y un `Tensor<float>` persistente fijado al backend con la capacidad máxima vista, que solo crece de a 4 candidatos (empieza en 8). Antes eran entre 1 y 2 MB nuevos por llamada. La calibración de pose, que corre una vez con todas las plantillas, sigue con su propia entrada para no dejar reservado un batch enorme. Las salidas (`DownloadToArray`, unos KB) quedan como estaban.
- Lo que se reconoce no cambia. Tests EditMode: `ClassifierReuseTests` (la entrada reutilizada da las mismas probabilidades que un tensor nuevo, con batches de 3, 1, 5, 12, 2, 12 y 1), `SealReadStampTests` y `DevOutputsTests`.
- Verificado: compila fuera de Unity (Runtime, Editor, Editor.Quest y Tests). Falta la tanda: EditMode completo y el Profiler en la PC1 (`Logs/tanda/opt-sello.md`). Docs: este CHANGELOG.

## 2026-12-08 — Arbustos fijos al regenerar (arbustos-fijos)

- Al regenerar el mapa en la PC2 (ad2acd32), los grupos de arbustos 8 a 13 cambiaron de lugar: `FoliagePrototype.BushGroups` sacaba todo de una sola secuencia aleatoria y un pie distinto en `BushGroup_5` corría a los demás. Ahora cada grupo usa su propia secuencia (`GroupRng`) y cada pie consume siempre lo mismo. Al aplicarlo, los grupos se mueven una vez y después quedan fijos. Necesita Build. Test en `RevisionPc1Tests`.

## 2026-12-08 — Brillos sin tonemapping con núcleo caliente (vidrio-terraza)

- Quest y WebGL en Media: las rejas de luz de la barrera del tutorial, sobre las almenas de la terraza, se veían como «marcos violeta». Ya se comprimían con `LdrGlow`, pero sin bloom quedaban lavanda saturado y plano. Ahora `StylizedLit` además aclara cada brillo hacia blanco según su pico (`LdrGlowMath.CoreWhite = 0,45`), sin quemarlo ni cambiar el tono. En PC con post-proceso no cambia. No era `TerraceGlass`: su brillo de 1,35 es el grabado dorado, que ya se dibuja con `StylizedLit`.

## 2026-12-08 — Suelo y flores (PC2): manchas de roca del valle y flores lejanas (revision-pc1)

- Las manchas de roca pintadas en la pradera ya no se ven como charcos grises hundidos: en el valle tienen el borde ondulado, islas de pasto (también en el pasto 3D) y piedra marrón como las rocas. Las flores se borran de 24 a 34 m (`_FarFade`), así que desde la terraza ya no aparecen las coronas amarillas lejanas. Los árboles con hojas viejas que listó la PC1 ya tenían la copa de Lucio desde follaje-todos (revision-pc1). Test `RevisionPc1Tests` (4).

## 2026-12-08 — Controles VR, postproceso y sombras (Damián)

- Con mandos, gatillo de la mano libre para agarrar: al soltar, los objetos caen y las herramientas recogidas del mundo vuelven a su ranura. B suelta lo sostenido y, al mantenerlo 0,4 s, lo deja flotando. La mano derecha tiene prioridad cuando las dos llevan algo. El clic corto del stick izquierdo en marcha alterna sprint; su pulsación larga conserva el cartel y la recalibración.
- El grimorio abierto permite saltar cuando el stick está libre. Los botones del libro se usan con el puntero o con la mano. Controles y chuleta actualizados, incluida la lista de jugadores del multijugador y el agarre del punto apuntado.
- Postproceso de VR en Bajo, Medio y Alto: gradación de color y bloom a un cuarto de resolución con menos iteraciones. Se conservan las opciones de activación de Ajustes → Video.
- El shader de Pradera usa el fundido de sombras de URP, selecciona el ojo en estéreo y suaviza las bandas de iluminación de las laderas lejanas. Pendiente comparar en WebGL y medir en Quest. Ver [handoff](handoff_pc1/REPARTO_PRUEBA_2026-12-08b.md#entrega-de-damián-a-pc1-y-pc2).

## 2026-12-08 — HUD (PC2): las pistas de lo apuntado dependen de la mano y de la acción probable

- Con la pluma (o goma, trapo, sello) apuntando a un lienzo ya no sale «E: Agarrar» (queda la vista completa); con algo en la mano secundaria (PC) no salen pistas de E, porque esa E suelta; «R: Recargar tinta» en un tintero fijo solo sale con la pluma. En VR el lienzo se sigue agarrando con la otra mano. `HoverHintMath` (6 tests) (tooltips14).

## 2026-12-08 — Multijugador 5 (PC2): morir en red, lista de jugadores y trazos separados por jugador

- `PlayerVitality`: conectado ya se puede desmayar (antes `NetDuel`, que existe en toda partida en red, contaba como duelo y el jugador quedaba en 0 de vida para siempre). Solo es duelo con una pelea en curso y si el jugador la pelea; el dueño decide el desmayo y `NetPlayer` manda vida, VR y desmayos, con aviso a los demás.
- Lista de jugadores: J en PC (cuadro de `NetHud`) y «VI Jugadores» en el índice del grimorio, leída de `Core/PlayerRoster` (`PlayerListMath`, 4 tests).
- Dos jugadores en el mismo lienzo: `DrawingCanvas.DrawSegment` pinta desde el punto anterior del propio trazo (pluma y red), la red detecta cambios por la suma de puntos y el anfitrión solo deja alargar los trazos propios (multiplayer5).
- La fila «J — en red: lista de jugadores» figura en los controles del grimorio y en GAME_DESIGN.md desde la tanda de Damián.

## 2026-12-08 — Física (PC2): los hechizos no empujan, ni prenden, ni rompen el atril del que salen

- `SpellOrigin` reúne el lienzo emisor, el atril donde está acoplado y su sostén (el caballete de tutorial, con el lienzo anidado y cinemático, no se reconocía; resguardos: mide menos de 4 m y nunca es el jugador). Lo consultan el empuje de `MagicField`, el fuego/crush/impacto de `MagicWorld`, `WindColumn`, `WindUnpins`, el chorro de agua y el cristal; la roca y las piezas de tierra no chocan con el atril mientras sigan encimadas (`OriginCollisionGuard`). Test `SpellOriginMathTests` (2). Solo Runtime: no hace falta regenerar el mapa (atriles14).

## 2026-12-08 — Barreras mágicas con vida (barreras14)

- Las rejas de luz del tutorial (terraza, puerta, rampa y paso al centro de cristal) parecían cilindros violetas: ahora llevan entre los barrotes una cortina con el shader nuevo `SpellSimulator/MagicBarrier`, con runas que suben, ondas, chispas suaves, brillo al pie y borde por fresnel. Es procedural, de un solo pase aditivo y sin texturas ni partículas de CPU (Quest). Sin tonemapping comprime con la `_GlowLdr` de `LdrGlow`. La malla la arma `Rendering/MagicCurtainMesh` (tests `MagicCurtainMeshTests`) y las cortinas `Editor/Map/MapBarrierCurtains`, desde `MapTutorial.Build`. Necesita regenerar el mapa.

## 2026-12-08 — Información (PC2): la caja de ejemplo de «Dejar flotando» arranca apoyada

- Torre, piso 2 (flotar14): la caja de ejemplo de «Dejar flotando» arranca apoyada en el piso; la deja flotando quien practica. Libro, vela y maceta siguen arrancando flotando. La meta del cubo no cambia; `HarnessPlaySmoke` espera 3 flotantes y la caja apoyada. Necesita regenerar el mapa.

## 2026-12-08 — TALLER DE TIERRA (PC2): los bolos tienen la malla cerrada y base plana

- Tamara: «a los bolos les falta la cara de abajo». `MapToys.PinMesh` arma el bolo cerrado: tapa abajo en el primer tramo, tapa arriba solo en el último y ninguna en las cuatro uniones. Esas tapas quedaban adentro, dejaban 40 aristas con tres caras y torcían hacia arriba la normal suavizada del contorno de tinta en cada anillo. Pasa de 150 a 120 triángulos, sin aristas abiertas.
- Collider: un `MeshCollider` convexo de la misma malla en lugar de la cápsula. La cápsula (radio 0,055 contra una base de 0,045) lo paraba sobre la punta de su media esfera y se tambaleaba solo. Test `BowlingPinMeshTests` (3). Hace falta regenerar el mapa.

## 2026-12-08 — Build (PC2): piedras marrones y mates, flores viejas a sprites y flores que se queman con el pasto

- Piedras marrones y mates (la misma textura con normales teñida con `_RockTint`, rim bajo y bandas suaves) y rocas sueltas de 128 caras con normales suaves; las piedras para tirar del jardín de viento, con forma de roca. Las flores de las macetas de la torre y las jardineras de las cabañas pasan a sprites de Lucio (`FlowerSprites`), y las flores nuevas se tuestan y se consumen con el pasto quemado (`StylizedFoliage` lee el mapa de `GrassFire`) (piedras-flores14). 3 tests EditMode (`PiedrasFloresTests`). Necesita regenerar el mapa. KNOWN_ISSUES: KI-222, KI-223, KI-224.

## 2026-12-08 — HUD (PC2): las pistas de lo apuntado salen solo cuando el jugador se frena

- Las pistas junto a la mira (PC) y junto al objeto (VR) salen después de mirar lo mismo 0,9 s con la mira casi quieta (< 35°/s), siguen mientras se mire lo mismo y se ocultan al cambiar de objeto; girando una perilla salen enseguida. `HintDwellMath` (5 tests); `PlayerInteractor.ShownHoverHints` lo leen `HudController` y `VrWorldHud` (tooltips13).

## 2026-12-08 — Follaje (PC2): CC0 Lite y pinos (valle y ladera) con copa de tarjetas de Lucio

- Todos los árboles con hojas de Lucio. Los CC0 Lite llevan racimos sacados de su copa, los pinos van por pisos siguiendo su falda (hojitas de arbusto en verde frío) y los de la ladera, combinados en 4 piezas. Reaccionan con `FoliageBurn` como el resto. Presupuesto calculado: ~106k tris en el mapa y +152 renderers con sombra (medir en el Quest; perillas en `FoliageAllTrees`). 3 tests EditMode. Necesita regenerar el mapa (follaje-todos). KNOWN_ISSUES: KI-220.

## 2026-12-08 — Build (PC2): normales suavizadas por tipo en piedras, peñascos y menhires, y pasto apoyado en el terreno

- Normales suavizadas con ángulo de corte por tipo en las rocas, peñascos, menhires, la cueva, el santuario y el taller de piedra (`MeshSmoothing`, sin cambiar la forma ni el contorno), y el pasto se apoya en los triángulos del terreno en vez de flotar en las lomas (`TerrainSurface`). 5 tests EditMode. Necesita regenerar el mapa (suavizado13). KNOWN_ISSUES: KI-218, KI-219.

## 2026-12-08 — Física (PC2): las copas de los árboles se ralean con el viento, se queman, gotean y rebrotan

- `FoliageBurn`: el viento arranca hojas (salen volando viento abajo, `LeafBurst.EmitGust`) y ralea la copa subiendo la erosión del shader `StylizedFoliage` (tope 0,85, nunca pelada); el fuego la ralea con el quemado hasta pelarla (apaga los renderers); mojada gotea (`FoliageDrips`, un solo sistema). Vuelve a crecer en 120 s o con el reinicio. Sin `Update` por copa: `TickAll` a 15 Hz desde `MagicWorld`, y la copa sana sin `MaterialPropertyBlock`. Cuentas en `FoliageReactionMath` (6 tests) (follaje-reacciona).

## 2026-12-08 — BRUSHBUDDY (PC2): sombrerito igual al del jugador, con el color de su ropa

- El Brushbuddy lleva una copia chica del sombrero del avatar (nodo `Hat` del modelo del vestidor) en la cabeza: ala de 0,2 m, apoyado en la coronilla y colgado del hueso `Head`, así acompaña los giros, saltos y sustos. Lo tiñe el mismo `AvatarAppearance` que al jugador (copa y forro con el color de la capa, la cinta igual) y cambia en vivo con el vestidor.
- Nuevos `BrushbuddyHat` (se arma con `BrushbuddySpawner.Spawned` e implementa `IBuddyLook`, contrato con multiplayer4) y `BrushbuddyHatMath` (lógica pura, 6 tests). `PlayerAvatar` expone `ModelAsset`. El gusano de otro jugador recibe el `avatarLook` que NetPlayer ya sincroniza; no viaja nada nuevo por red.

## 2026-12-08 — Multijugador 4 (PC2): portales, Brushbuddy, cuerpo VR y contacto en red

- Portales: un cliente abre rutas con los anillos (lo valida el anfitrión, `pt.open`), `RouteOpened` también en clientes (código y color del otro extremo), los anillos del origen muestran el código marcado, cruce sin deslizarse (teletransporte de `NetworkTransform`) y objetos que viajan por portales sin interpolar (`sw.jump`).
- Brushbuddy: cada jugador manda su gusano (`NetBuddyPose`, 10 Hz) y los demás ven una copia animada con el mismo rig (`BrushbuddyPuppet`, `IBuddyMotion`); contrato `IBuddyLook` / `BrushbuddySpawner.Spawned` para el sombrero.
- Cuerpo remoto: el cuerpo sigue a la cabeza con un giro máximo de 50° y el pecho acompaña; cadera, columna y pecho de `LocalBodyPose` (manos13) a 20 Hz (`NetBodyPose`).
- Contacto: manotazos de VR y objetos tirados; el anfitrión decide cada golpe una vez (`NetContact`) y la víctima aplica el empuje y el daño (o la vida del duelo). 14 tests EditMode (`PlayerContactMathTests`, `NetPosesTests`, `RemoteBodyYawTests`). Docs: GAME_DESIGN (Portales, Brushbuddy, contacto), KNOWN_ISSUES KI-221.

## 2026-12-08 — Portales (PC2): también viajan los objetos sueltos

- Los objetos sueltos también viajan (lo que se tira por un portal abierto sale por el destino con su velocidad y orientación). Lo agarrado y las piezas de los exhibidores no viajan solos. Evento `Portal.BodyTraveled` para la red (multiplayer4). `PortalTransitMath` con 5 tests (portales-objetos).

## 2026-12-08 — Manos (PC2): vestidor en las manos, cadera que gira con el paso y caminar sin patinar

- La piel y las mangas siguen al vestidor (también las de los otros jugadores); log de diagnóstico del hand tracking; la cadera del avatar gira con el paso; caminar sin patinar, con margen al saltar y mejor en pendientes (manos13).

## 2026-12-08 — Agarre VR (agarre13): libros y cuadernos al derecho, tomados del punto apuntado, rayo más preciso y traer cerca

- Prueba de Tamara en el Quest: los libros y cuadernos se agarraban al revés, el agarre no quedaba en el punto apuntado, faltaba
  precisión y lo que se sostiene a distancia no se podía acercar lo suficiente (una caja quedaba lejos).
- **Al revés:** al llevar una hoja o un cuaderno en la mano, la cara elegida era la que miraba a la cabeza *después* de pegarlo a la
  mano (con la rotación del mando), así que según el mando quedaba la tapa adelante. Ahora la cara de la tinta siempre mira a la
  cabeza, derecha (`PlaceSheetInHand`). Lo que se sostiene a distancia y se lee (el grimorio, los lienzos de atril) también gira al
  agarrarlo para que su cara mire a los ojos: antes conservaba la rotación del mundo y, agarrado de atrás, quedaba al revés.
- **Punto de anclaje:** el punto donde el rayo tocó el objeto queda en la mano (en la mano, la hoja un poco delante) o en la punta del
  rayo (a distancia, `ObjectMover`). Agarrado de una esquina, queda tomado de esa esquina. Sin ese punto (bots, harness) es como antes.
- **Precisión:** el rayo de cada mando pasa por un filtro «one euro» en el espacio de seguimiento (`VrRayFilter`): con la mano casi
  quieta suaviza el temblor; al mover rápido casi no se atrasa. Con la herramienta o la estampa en esa mano, el rayo sigue crudo.
- **Rango:** en VR la distancia mínima de lo sostenido con el rayo baja a 0,3 m del punto agarrado (antes radio × 1,5 + 0,7 m:
  una caja quedaba a más de 1,3 m). PC no cambia.
- `GrabAnchorMath` (lógica pura) y `VrRayFilter`, con 8 tests EditMode (`GrabAnchorMathTests`). Compilado fuera de Unity; sin Play.

## 2026-12-08 — Ajustes → Video (PC1): distancia de sombras, post-proceso, follaje y escala de render del Quest

- Reparto de la prueba del 8/12, punto 2 de la PC1. La página derecha de Ajustes pasa a tener pestañas **Control | Video** (con todo
  no entraba). Video muestra para qué plataforma son los valores (PC, navegador o visor), y cada una tiene su propia tabla.
- Ajustes nuevos en `GraphicsOptions` (lógica pura, 6 tests EditMode nuevos):
  - **Sombras**: ahora es la calidad (No / Baja / Media / Alta = cascadas; en el visor, No / Sí).
  - **Distancia de sombras**: aparte (PC 15–100 m, visor 12–40 m, WebGL 12–45 m). Con los valores por defecto da lo mismo que antes.
  - **Post-proceso**: No / Bajo / Medio / Alto. Bajo deja tonemapping, color y bloom; Medio suma la viñeta; Alto deja todo lo que trae
    el perfil. Un Volume de prioridad alta apaga lo que sobra sin tocar los perfiles de Damián: los valores que quedan son los de su
    perfil. En el visor arranca en No, como antes, y puede subirse; motion blur, profundidad de campo, distorsión y aberración nunca se
    prenden en VR. Para Damián: el nivel está en `GraphicsQuality.Profile.PostQuality` y la regla en
    `PostProcessPolicy.IsActive(efecto, esVr, nivel)`.
  - **Follaje y pasto**: hasta dónde se dibujan el pasto, los arbustos y las flores (Cerca 30 m / Media 50 / Lejos 80 / Todo).
    `GraphicsQualityFoliage` usa `forceRenderingOff`, que no pisa el `enabled` del follaje que arde. El pasto son mallas estáticas, así
    que el ajuste es de alcance y no de densidad. Alta = Todo, como siempre. En Play, a 30 m oculta 152 de 183 mallas.
  - En el visor, «Resolución 3D» se llama **Escala de render** (70–115 %).
- `GraphicsQuality.PlatformOverride` (harness) muestra y aplica la tabla de otra plataforma desde el Editor. Capturas:
  `Docs/Capturas/menu/ajustes_video_{pc,webgl,vr}.png`.
- Verificación: compilación limpia y EditMode 1422/1422. Sin probar en un build real de WebGL ni en el Quest.

## 2026-12-08 — Menú (PC1): Multijugador, Ajustes, Controles y Créditos como libro abierto

- Tamara: el panel de Multijugador «es horripilante» y Ajustes, Controles y Créditos merecían una UI mejor. Los cuatro pasan a ser un libro
  abierto de dos páginas, con la tapa violeta, el pergamino y la cinta del grimorio (`MainMenu.Book.cs`: `MakeBook`, `MakePage`, `PageHead`).
- Multijugador: a la izquierda **Crear sala** (nombre, vista previa «Sala de X», opción «Tinta limitada» explicada y botón grande); a la
  derecha **Unirse**, con tarjetas que muestran la inicial del anfitrión, su nombre y cuántos magos hay («2/4 magos») y un botón «↻ Buscar».
  Ya no se muestra ningún código. Unirse por código sigue existiendo, plegado abajo («¿Tenés un código de sala?»). Dentro de una sala, la
  página izquierda dice «Sos el anfitrión» / «Estás en la sala de X» y ofrece salir. Teclado: ↑/↓ recorre botones, Enter en el nombre crea
  y en el código se une, Esc cierra.
- Ajustes: «Juego» y «Control» en páginas enfrentadas; los valores son píldoras de pergamino y los − / + círculos violeta. Sin cambios en
  `GraphicsQuality` ni en el motion blur.
- Controles y ayuda: «Cómo se juega» a la izquierda y las pestañas PC/VR a la derecha; las dos páginas se desplazan juntas con RePág/AvPág
  y la barra de scroll es fina y dorada. Los textos de controles no cambian.
- Créditos: el equipo a la izquierda y el sello con la ficha del juego a la derecha.
- `MainMenuRoomText` (lógica pura de los textos de sala) con 4 tests EditMode. Capturas antes/después en `Docs/Capturas/menu/`.
- Verificación: compilación limpia, EditMode 1410/1410 y `HarnessNetSmoke` menú PASS (6). **Pendiente:** `HarnessPlaySmoke` (se cortó a
  mitad: entrar en Play inicia OpenXR y le abre Meta Link a Tamara mientras prueba en VR) y ver en Play el color dorado de la barra de scroll
  de Controles (el último ajuste de selectores `unity-base-slider__*` no llegó a capturarse).

## 2026-12-08 — WebGL: sin motion blur, motion blur suave en PC y clics de interfaz que se decodifican

- Tamara, en itch.io: manos, compañero y grimorio «transparentes» con un contorno fino, lienzos y editor de personaje invisibles, motion
  blur altísimo y la alerta «EncodingError: Unable to decode audio data». En el build local se reproduce lo transparente (el grimorio deja
  ver el cartel de atrás).
- `GraphicsQualityApplier.SetMotionBlur`: en WebGL y VR un Volume global de prioridad alta deja el motion blur en 0 (el de cámara deja un
  arrastre fijo en el navegador). En PC queda, pero suave: `Data/PostProcess.asset` intensidad 0,3 → 0,08, tope 0,015, calidad Low.
- 15 clips de `Audio/Kenney/Interface` duraban menos de 60 ms; en WebGL Unity los pasa a AAC y Chrome no decodifica AAC tan cortos.
  Rellenados con silencio a 150 ms (ffmpeg, mismo sonido).
- Sin confirmar hasta probar el build WebGL nuevo. Smoke: el único FAIL (bloom adaptativo) sale porque el editor estaba en Android (renderer
  Mobile, sin la feature). EditMode 1410/1410.

## 2026-12-08 — QUEST (PC2): peso del APK — «tamano» no es el APK, log con el archivo real y recorte de importación (KI-166)

- La PC1 informó «el APK pesa 1774 MB»: es el `tamano` de `Logs/build-quest.txt`, que es `BuildReport.summary.totalSize` (datos sin comprimir), no el archivo. Es la misma confusión de KI-166 del 7/12 (tamano=1721 MB con un APK de 86,6 MB). Auditoría estática: todo `Assets/` pesa 275 MB en disco; en Android las texturas ya salen en ASTC (unos 21 MB las de `_Project`), el audio ya es Vorbis 0,5–0,7 (19 MB de fuentes), `StreamingAssets` está vacío y lo más pesado son las mallas de `Art/Generated` (~75 MB de vértices sin comprimir). Estimación del APK: unos 90–130 MB.
- `QuestBuild` anota `apk=` con el peso real del archivo. Nuevo `QuestWeightTrim` (menú `SpellSimulator/Quest/Recortar peso` y «solo estimar»): overrides de Android idempotentes (ASTC con máximo por uso: suelo y follaje 1024, VFX y avatares 512, UI 2048; música y loops de más de 8 s en Streaming) y `Logs/quest-peso.txt` con antes y después. Texturas ~21 → ~16 MB. Lo corre la PC1 antes de su build.

## 2026-12-08 — WebGL y visor (PC2): los brillos del mapa se comprimen sin tonemapping (webgl-marcos)

- WebGL y visor: sin HDR ni post-proceso los colores de vértice HDR (rejas de luz de la barrera en la terraza, runas, estandartes) se recortaban a violeta saturado; ahora `StylizedLit` los comprime cuando la cámara no hace tonemapping (`Rendering/LdrGlow`) y quedan lavanda como en PC. `DetailSample` sin el aviso de GLES (webgl-marcos). Tests `LdrGlowTests`. Falta el build WebGL y la captura de la PC1.

## 2026-12-08 — Mapa (PC2): el follaje de Lucio sale del Build (follaje-lucio)

- Mapa: el follaje de tarjetas de Lucio sale del Build (`MapFoliage`): robles con copa de hojas desde los datos de sus robles modelo (bajada y escala que ajustó a mano), su roble extra, abedules, arbustos, flores y cabezas de flor del pasto; los CC0 Lite no se tocan. Ya no se pierde al regenerar el mapa (follaje-lucio).

## 2026-12-08 — Espejo (PC2): la calidad se mide al punto más cercano de la luna (espejo11)

- Espejo: la calidad por distancia se mide al punto más cercano de la luna, no a su centro; con la luna de cuerpo entero, en VR a 1 m ya da reflejo por ojo (espejo11). El chequeo de la PC1 pone al jugador en el piso de la torre y endereza la mirada (el Off a 1 m era del script).

## 2026-12-08 — MODELOS (PC2): la linterna de los easter eggs se agarra; las cajas de la torre son 3 (modelos11)

- Resultados de la PC1 (tanda 11): `EasterEgg_Lamp` no tenía Movable ni Respawnable. Ahora se agarra como la pluma, la varita y el libro (`MapEasterEggs`, 0,3 kg, sin perfil de madera: no arde).
- `Chest_Tower2_A/B` y `Crate_Tower2_A/B` no faltan: son de `TowerProps.Alchemy`, el taller de alquimia del piso 2, que no se arma desde la Torre v2 (42b393e6, 2026-11-18; el piso 2 es el tutorial de mover objetos). modelos4 contó 7 por error: las que volvieron son las 3 de la biblioteca. Corregidos el comentario de `TowerProps.Crate`, el chequeo de modelos4 y KI-191.

## 2026-12-08 — Video (PC2): perfil liviano de WebGL y ajustes de video sueltos

- 2026-12-08 — Video (PC2): perfil liviano de WebGL (tope 1080p en Media, sin HDR/bloom/MSAA, sombras cortas) y ajustes de video sueltos en Ajustes (resolución 3D, sombras, brillo, contornos, partículas). En WebGL el espejo usa las calidades del visor, el menú va sin Depth of Field y `Time.maximumDeltaTime` = 0,1 s; en PC y en el visor los valores por defecto no cambian (webgl-rendimiento, parte B; tanda webgl-perfil). `GraphicsOptions` (tablas puras), tests `GraphicsOptionsTests`. Docs: GAME_DESIGN.

## 2026-12-08 — WebGL (PC2): build release con IL2CPP Master y wasm LTO

- WebGL: el build de itch.io sale con el código más rápido (`RuntimeSpeedLTO` + IL2CPP `Master`; tarda más en compilar) y `Logs/build-webgl.txt` dice si fue release o diagnóstico, para no medir rendimiento con el de diagnóstico (webgl-rendimiento, parte A; la parte B, el perfil liviano, espera el sí).

## 2026-12-08 — Mapa (PC2): la línea base del layout se versiona con la escena (KI-216)

- Mapa: la línea base de `MapLayout` se versiona junto con `Pradera.unity` en `Assets/_Project/Data/MapBaseline.json` (antes era `Logs/MapBaseline.json`, local, y en la otra PC generaba overrides falsos, KI-216); si un Build encuentra más de 40 cambios, no los guarda y los deja en `Logs/MapLayout_rechazados.json`. Test `MapLayoutTests`. El json lo crea el próximo Build de la PC1 (se commitea con la escena). Docs: ONBOARDING, KNOWN_ISSUES (KI-216).

## 2026-12-08 — Física (PC2): bolos y molino del smoke (KI-216)

- KI-216 (PC2): el murito de `earth.crush` pisaba los bolos A y la línea de la roca (un bolo nacía adentro): pasa a z 3,4 con su atril. `Windmill.Stop` devuelve el rotor a su reposo sobre el eje (el corrimiento del último empuje lo volvía a hacer girar y subía el balde después del reinicio). Test `BowlingLaneClearTests`. Necesita regenerar el mapa y Build. Docs: KNOWN_ISSUES (KI-216).

## 2026-12-08 — Altura (PC2): el que cae por el vidrio no pierde vida y el chequeo del piso 2 (KI-216)

- KI-216 (PC2): el jugador que cae al romperse el vidrio de la terraza ya no pierde vida (la protección de la caída la borraba `PlayerVitality` cada 0,25 s; ahora es una protección apilable de `Health`). El chequeo “torre 2, piso 2” cuenta solo los flotantes del tutorial (los papeles del Archivo también flotan desde Ambiente 6). Test `HealthShieldTests`. Docs: KNOWN_ISSUES (KI-216).

## 2026-12-08 — Chequeos de la PC1 sobre las tandas 5 a 7

- EditMode (1353/1355), smoke (5 FAIL de física), los scripts de capturas de `PC1_PENDIENTE.md` §3 y 4 ejercicios de `HarnessTutorials`.
  Resultados y lista para la PC2 en `Docs/handoff_pc1/RESULTADOS_PC1.md`; capturas en `Docs/Capturas/`. Sin cambios de código.

## 2026-12-08 — Multijugador (PC2): el avatar remoto camina y mueve los brazos

- El avatar remoto camina según su velocidad por red y los brazos siguen las manos (IK aproximada), sin red extra (multiplayer3, `RemoteAvatarPose`, `RemoteGaitMath`). Tests `RemoteGaitMathTests`. Docs: handoff_pc2/PRUEBA_QUEST_SIGUIENTE.

## 2026-12-08 — Información (PC2): hundir el piso, tercer ejercicio de romper

- Hundir el piso (info8-suelo): tercer ejercicio de romper en el Taller de piedra, `earth.sink`: el mismo sello Rompepiedras acostado en el pasto de afuera hunde un cráter (fisica-suelo2); meta `GroundSunk` en el harness. Necesita Build. Docs: GAME_DESIGN.

## 2026-12-08 — Física (PC2): cráteres de roca y de crush, montículo y pasto que sigue el suelo

- fisica-suelo2 (destrucción C + E): la roca pesada que pega en el suelo hunde un cráter chico; el crush de tierra con el sello en el piso hunde uno grande y la re-forma levanta un montículo; donde el suelo no se hunde queda un calco de impacto con polvo; el pasto sigue el cráter y se entierra (ya no flota). Docs: KNOWN_ISSUES (KI-215), GAME_DESIGN.

## 2026-12-08 — Mapa regenerado en la PC1 con las tandas 5, 6 y 7

- `MapBuilder.Build()` + iluminación. Se agregó la llamada a `MapWindGarden.Build` que faltaba en `MapBuilder` (el jardín de viento no se armaba). Fallos que quedan: KI-216. No se hicieron los chequeos con capturas de `handoff_pc2/PC1_PENDIENTE.md` §3 y §4.
- Build de Quest de `b294a309`: `PASS`, 0 errores, APK de 96,0 MB en `Builds/Quest/`. Sin subir a Meta ni probar en el visor.

## 2026-12-08 — Publicado `3dd01bd6` en Meta ALPHA e itch.io (PC1)

- 1220 tests EditMode en verde, Play smoke con 7 fallos (KI-214). Meta ALPHA: build `1577210045476565` (APK 94,6 MB). itch.io: `2026-12-08-3dd01bd6`; en local carga hasta el menú sin errores. Sin probar a mano.

## 2026-12-08 — Multijugador (PC2): teclado del Quest, buscador de salas y avatar del vestidor en red

- Teclado del Quest (`QuestKeyboardManifest` declara `oculus.software.overlay_keyboard`), buscador de salas (sin unirse al azar: «Unirse» con el código vacío ya no entra a ninguna sala) y avatar del vestidor en red (`NetAvatarLook`); log del motivo de desconexión para WebGL y cola del transporte de 512 en WebGL (multiplayer2). Cambia la forma del avatar de red: APK, PC y WebGL del mismo commit. Tests `NetAvatarLookTests`, `QuestKeyboardManifestTests`, `NetRoomPickTests`.

## 2026-12-08 — Cielo (PC2): nubes más bajas

- Cielo: las nubes bajan de 44°–72° a 22°–48°: asoman por detrás de las crestas y se ven en VR; desde la torre quedan a la altura de las montañas (arte-mapa6c, `SkyLayoutMath.CloudBand`). Solo el código: `Sky.mat` se regenera con Apply Lighting en la PC1.

## 2026-12-08 — Mapa (PC2): niebla por distancia real al ojo

- VR: la niebla del mapa se calcula por distancia real y no por profundidad de vista; las montañas ya no se aclaran ni oscurecen al girar la cabeza (arte-mapa6b, `StylizedLit.shader`).

## 2026-12-08 — HUD (PC2): los carteles emergentes de VR con el estilo de la interfaz

- **VR: los carteles emergentes con el estilo de la interfaz.** El cartelito de los botones («Sin herramienta», «[X] Deshacer»), la pista junto a lo apuntado y los carteles de las manos ahora son pergamino con tinta y Nunito, como los avisos del HUD; «no se pudo» va en el pergamino de aviso (hud-ui5, `VrPanelStyle`; sprites copiados a `Resources/UI/`). Tests `VrPanelStyleTests`.

## 2026-12-08 — Manos (PC2): la manga de las manitos VR deja de ser un cilindro azul

- La manga de las manitos VR deja de ser un cilindro azul: se abre hacia el codo, con boca y del color de la túnica (manos9b, `VrFloatingHands`; sigue al ropero). Tests `VrSleeveTests`. Docs: KNOWN_ISSUES (KI-186).

## 2026-12-08 — Sellos en VR: la estampa apunta por el rayo visible del mando

- **Bug de la prueba de Tamara en el Quest** (build de main 3dd01bd6): en VR no se podía estampar un sello, ni con mandos ni con manos.
- **Por qué:** en VR la estampa se sostenía con rotación identidad y tiraba su rayo por el +Z del mando. El rayo visible del mando sale girado `VrRayPitch` (90°) sobre su X, igual que la punta de la pluma. Así el rayo del sello iba 90° corrido de donde se apuntaba y nunca tocaba el papel; tampoco cargaba apuntando al grimorio.
- **Arreglo:** en VR la base del sello (-Y local) va sobre el rayo visible (`StampAimMath.HeldRotationVr`), y el rayo sale de la base hacia donde mira. Además saltea los colliders del jugador que la lleva (manos, cinturón), salvo el grimorio en la otra mano (`StampAimMath.Nearest`). En PC no cambia nada.
- Tests: `StampAimMathTests`.

## 2026-12-08 — FÍSICA (PC2): suelo blando, el golpe de tierra hunde un cráter

- fisica-suelo1 (destrucción C): el golpe de tierra hunde un cráter redondeado en el pasto del valle (hasta 1 m, con borde, terrones y polvo; no en caminos, agua, montaña, la torre ni junto a objetos fijos); se rellena solo a los 2 min o con el reinicio y viaja por red. Reemplaza la zona de bloques de F3. Tests `SoftGroundMathTests`. Docs: FISICAS_PLAN (F3), KNOWN_ISSUES (KI-215).

## 2026-12-08 — Laboratorio (PC2): limpieza (B8)

- **Laboratorio: limpieza (B8).** Se fueron el overlay v5 de las lentes (32 etiquetas que se creaban sin dibujarse; costo muerto en Quest), `LabCounters` y la banda de resultado de la pantalla del banco, que nunca se armaba. Las lentes siguen igual. Necesita Build (Pradera pierde el objeto «LabOverlay»).

## 2026-12-08 — HUD (PC2): jerarquía del HUD de PC (R4)

- **HUD de PC: jerarquía.** Nombre más grande que los valores y las pistas, pistas en dos columnas, la tinta solo en la barra y el cartucho (sin «Tinta 73 %»), sin el frasco «x0» si todavía no hay cartuchos y las pistas de la mira sobre pergamino.

## 2026-12-08 — INFORMACIÓN (PC2): romper en el Taller de piedra

- Romper en el Taller de piedra (info8): receta Rompepiedras (`earth_crush`: tierra + crush abajo, en el libro de tierra); ejercicios `earth.pulverize` (una roca suelta que se deshace) y `earth.crush` (un murito aparte que queda con un hueco), con hojita y guía de las zonas; `TargetsBroken` en el harness y `WallBroken` con blanco cuenta solo el blanco. Texto de crush del libro actualizado. Necesita Build.

## 2026-12-08 — MODELOS (PC2): atriles, caballetes, mesa de dibujo, taburete y palanca sin piezas del revés ni caras encimadas

- Sigue a modelos5 (la misma falla de `box()` que la riostra de las cajas): las patas y un arriostre de los 6 atriles y caballetes, dos patas del taburete y dos bloques del pie de la palanca salían del revés (se sombreaban al revés y el contorno salía raro). Con `muebles.py` y `palanca.py` corregidos, 0 en todos.
- Caras al ras que quedaban (z-fighting): el regatón de latón y la base de cada pata de los atriles (ahora 1,5 mm más abajo), los listones de las puntas y el tablero de `SM_MesaDibujo` y las patas con su pie de latón (1,5 mm afuera y arriba) y los esquineros de latón del pie de la palanca con los lados del zócalo (1,5 mm afuera). Las familias de atriles y mesas quedan con 0 pares encimados.
- Mismos triángulos; las medidas cambian a lo sumo 3 mm (los listones y los esquineros). Lienzos, slots y colisiones iguales. Necesita Build.

## 2026-12-08 — MODELOS (PC2): cajas y baúles sin caras encimadas ni riostras del revés

- Aviso de ambiente 7: el z-fighting de las cajas estaba dentro del FBX. Medido con el mismo criterio que `PieceOverlap` (da los mismos 16 pares en `SM_Caja_40`): `SM_Caja_Unidad` (las 7 cajas de la torre) tenía 32 pares y `SM_Baul_Chico` 2 (el fondo del cuerpo al ras del zócalo).
- Causa principal: la riostra diagonal de los costados `P_Lado_Frente` y `P_Lado_R` salía **del revés** (volumen negativo: `recalc_face_normals` no la dio vuelta). Con culling se veía su cara de atrás, justo en el plano de las tablas, y peleaba con ellas. Las otras dos: las cantoneras de hierro al ras de las puntas de los esquineros, y el cuerpo del baúl al ras del zócalo.
- `Tools/Blender/WHA/muebles.py`: `box()` da vuelta las caras si el volumen con signo da negativo; las cantoneras quedan 1,5 mm adentro de la punta y el cuerpo del baúl 2 mm sobre el piso del zócalo. Regenerados `SM_Caja_Unidad`, `SM_Caja_40`, `SM_Caja_80`, `SM_Baul_Chico` y `SM_Baul_Grande`: 0 pares encimados y 0 bloques del revés, con los mismos triángulos y medidas.
- `TowerProps.UnitCrateMesh` pasa las piezas por `PieceOverlap.Separate`, como las cajas de ambiente 7 (con estos FBX no encuentra nada). Necesita Build.

## 2026-12-08 — MODELOS (PC2): reacciones del Brushbuddy (KI-160)

- Aprobado por Tamara (WHA_MODELOS §2): un set chico que se lee bien y no cuesta en Quest, curvas puras en `BrushbuddyMotion` (`BrushbuddyReactionsTests`, 9 tests), sin allocations por cuadro, igual en PC y VR.
  - **Susto:** un hechizo que aparece a menos de 1,5 m (de cualquiera) lo hace agachar la cabeza, temblar, dar un respingo y recular ~20 cm (`Brushbuddy.StartleAt`). Al arrancar a huir del fuego también se asusta.
  - **Festejo:** un sello bien lanzado (`SpellCaster.SpellCompiled` válido y activo) con el jugador a menos de 15 m lo hace saltar dos veces y mover la cola, si está tranquilo (quieto o siguiéndote). Si el hechizo cae encima de él, gana el susto.
  - **Curiosidad:** con el jugador quieto más de 3 s, se acerca despacio (0,45 m/s) hasta 0,9 m y ladea la cabeza. La marcha curiosa no lo hace reaparecer.
  - **Sacudida:** mojado, se sacude como un perro (una ola de la cabeza a la cola que arranca fuerte y se apaga en 1,3 s) con un rebote chico.
- Capturas: `Capturas/brushbuddy_festejo.png` y `Capturas/brushbuddy_susto.png`.

## 2026-12-08 — Manos (PC2): sacudir la mano borra el trazo cercano o limpia el dedo (G9)

- Manos (PC2): sacudir la mano abierta sobre la hoja borra el trazo más cercano; lejos de la hoja limpia la tinta del dedo (G9, `VrHandShake`, `StrokePickMath`, `HandShakeTests`). Docs: MANOS_QUEST_PLAN §8.

## 2026-12-08 — Manos (PC2): empujón y tirón con la palma abierta (G7)

- Manos (PC2): empujar con la palma abierta lanza lo que flota; tirar hacia uno lo trae (G7, `VrHandPush`, `HandPushTests`). Docs: MANOS_QUEST_PLAN §8.

## 2026-12-08 — Manos (PC2): el lápiz, la pluma y el pincel se agarran con un pellizco

- Manos (PC2): el lápiz, la pluma y el pincel se agarran con un pellizco; agarrar de la mesa y del cinturón es más fácil (manos6, `HandGraspTuningTests`).

## 2026-12-08 — Torre (PC2): espejo de cuerpo entero

- Torre: el espejo de la planta baja es de cuerpo entero (luna de 0,76 × 1,76 m desde 15 cm del piso, 2° de inclinación); el reflejo toma la medida nueva solo (arte-mapa6).

## 2026-12-08 — FÍSICA (PC2): arreglos de la tanda 4 (barquitos, aro, molino y faroles)

- fisica-t3fix2: los barquitos se enderezan solos en el agua; el aro cuenta las pasadas sin depender de los eventos del trigger; el molino gira con más fuerza (el balde sube); los faroles colgados de la torre vuelven a ser fijos (la campana sigue).

## 2026-12-08 — ARTE DEL MAPA (PC2): atalaya, menhires, santuario y árboles CC0

- Mapa: la atalaya tiene baranda torneada y banderín, los menhires runas doradas, el santuario grietas y enredadera; entre robles y abedules aparecen árboles CC0 (Quaternius) en versión liviana, hasta 18 comunes y 3 retorcidos, ≈ +3k tris (arte-mapa5).

## 2026-12-07 — MODELOS (PC2): atriles, caballetes, mesa de dibujo, cajas de la torre y easter eggs con sus FBX (KI-191)

- Inventario de los 93 FBX WHA contra los constructores: 62 ya estaban en uso, la escalera usa sus 4 FBX solo como referencia (se arma por código con esas formas) y el laboratorio es de laboratorio-rework.
- `CanvasDesigns.Easel`: los atriles usan `SM_Atril_Taller_100x140` (el del taller), `SM_Atril_Pradera_100x140` y `_140x160` (las zonas de práctica), `SM_Atril_Lab_100x100` (el del lago) y `SM_Caballete_Gigante_300x220` (el lienzo gigante). Se modelaron a la medida del armado por código: patas, tablero, colisiones, lienzo y botón quedan iguales, y el medallón del FBX reemplaza al ícono plano. El caballete de la puerta de la torre (0,9 × 1,2) usa `SM_Caballete_Torre_90x120`, con el lienzo donde estaba.
- Caballetes de la torre (decisión de Tamara): el atril de la tierra (`MapTutorial.StationEasel`, KI-198) usa `SM_Caballete_Torre` acomodado detrás del papel, que no se mueve (1,30 m). Sus colisiones salen de las `COL_` del FBX y se llaman `Col_Post`, como antes (`TowerEaselModel`).
- Easter eggs (decisión de Tamara): pluma de Coco, varita de tinta y libro ilustrado sobre la mesa de la Cabaña del norte, con una linterna de Coco chiquita y tenue (sin luz real). Se pueden agarrar: Movable y Respawnable (`MapEasterEggs`).
- `CanvasDesigns.DraftingTable` usa `SM_MesaDibujo` (mismo tablero a 20°, mismo collider y lienzo).
- `TowerProps.Crate` clonaba `Crate_0`, que se quitó en 8381190b, y no armaba nada: faltaban los baúles y cajas movibles de la biblioteca y del piso 2. Vuelven las 7, con `SM_Caja_Unidad` y `SM_Baul_Chico`; no reciben sombra (las caras negras del Quest, como en ambiente 5).
- Sin usar a propósito: `SM_BookOpen` (el libro del atril de la torre es un libro real que se lee), `SM_Notebook_Round` (no hay hojas redondas), `SM_Mesa_160x60` (no hay mesa de esa medida) y el Windowway (descartado). Necesita Build. Capturas: `Capturas/atriles_*`, `Capturas/cajas_torre_*` y `Capturas/easter_eggs_cabana_norte.png`.

## 2026-12-08 — Ambiente 7: cajas sin caras negras y estandartes de la torre en su lugar
- Cajas (`SM_Caja_40`/`80`): la diagonal, el fondo y los zunchos estaban al ras de otras piezas en el mismo plano (16 y 32 pares de triángulos): z-fighting que en el Quest se veía como caras negras a parches. `PieceOverlap` agranda 1,5 mm la pieza más chica de cada par al hornear (`MovablesSetup.Prop`). Test `PieceOverlapTests`. Falta probar en el visor.
- Estandartes de la puerta de la torre: `TowerBuilder` vaciaba la cola de telas antes de armar el adorno (`TrimMesh`) que los encola, y los colgaba el Archivo; ahora el Flush va después. Las telas de la escena quedaron cortadas en filas (el arreglo de ambiente 5 necesitaba mallas nuevas): tela, emblema y franjas flamean juntos.

## 2026-12-08 — ARTE DEL MAPA (PC2): terraza de cristal

- Terraza de la torre: disco central de cristal con grabado dorado (se rompe con fisica10), faroles de Coco en los 10 postes, arañita de velas, banderines y baranda interior torneada; losa con agujero y vigas del piso 2 que no lo cruzan (arte-mapa4).

## 2026-12-08 — FÍSICA (PC2): vidrio rompible en la terraza

- Vidrio rompible (fisica10): el disco del piso de la terraza se rompe con una piedra tirada o la roca de tierra (no al pisarlo ni saltar), suelta esquirlas del DebrisPool con sonido de vidrio, quien está encima cae al piso 2 sin daño y vuelve con el reinicio. Material Vidrio.

## 2026-12-07 — Terraza: el paso al centro de cristal se libera al agacharse y saltar; salto VR con el stick hacia arriba en el cartel

- La baranda interior de la terraza tiene un paso en 270° que tapa una barrera de luz mientras dura el tutorial. Al agacharse y saltar, los barrotes se hunden y sube un aro de luz; queda abierta para siempre (PlayerPrefs `tutorial.terrace`). El cartel de saltar de VR dice “[Stick der.] arriba”. Tests `TerraceCenterTests` y chequeo en `HarnessVrTower`.
- Incluye altura4: carteles de la terraza en postes, `TerraceCardTests` y se borra `TutorialBypassZone` (sin uso).

## 2026-12-08 — Torre (PC2): sin la piedra de la puerta y espejo sin brillos modelados

- Torre: se saca la piedra de la puerta (la puerta se abre con el viento o salteando) y el espejo ya no tiene los brillos modelados delante del reflejo (arte-mapa4b). Necesita Build.

## 2026-12-07 — RECONOCIMIENTO (PC2): billowing sobre una columna es un nubarrón (R-36)

- **R-36** (`plan/forms.ts` isThunderhead, `cast/score/tracks/verbs.ts`): billowing con una columna parada propia (no una aguja, no toda dispersión) es `PlanPrimitive.Thunderhead` (nota `thunderhead`). La nube se para en la copa de la columna (`PlanFormLook.ColumnCrown`, a 1,1 del largo del chorro), es un cuarto más ancha, se alimenta con 0,6 de lo suyo y llueve (`Sign_Thunderhead_Rain`). Antes la nube tapaba la columna (contaba como signo con forma propia); ahora la columna se sigue viendo. La física no cambia.
- No portado: la lluvia de la nube sola (R-24 también llueve en la referencia; acá la nube sola sigue sin lluvia).
- Tests EditMode: 4 en `PlanTests`.
- Verificado: (lo completa la tanda del coordinador). Docs: REFERENCE.

## 2026-12-07 — RECONOCIMIENTO (PC2): crush invertido re-forma (R-27) y los efectos de los signos llegan por red

- **R-27** (`plan/verbs.ts`, `cast/score/tracks/verbs.ts`): crush dibujado hacia afuera (su convergencia negativa) re-forma en vez de romper (`SpellPlan.Reform`, nota `crush-inverted`). Con tierra, las estructuras cortadas dentro de la esfera vuelven enteras «hasta que termina el hechizo» (diccionario) y se vuelven a romper al soltar (`MeshBreaker.Reform`, `MagicField.ApplyReform`/`ReleaseReform`). Se ve como granos que vuelven y un terrón que se sostiene sin romperse (`Sign_Reform`). Crush de costado sigue rompiendo; el invertido sigue pagando potencia.
- **KI-212 arreglado:** el codec de red no manda los efectos de los signos (crush, nube, colección, repetición, weave, etc.) y la fusión los perdía: en los clientes y en los hechizos fusionados no había ninguno. Ahora se rearman desde las lecturas de los signos, que sí viajan (`PlanResolver.ResolveVerbs`), sin cambiar el formato.
- Tests EditMode: 5 en `SignEffectsTests`, 1 en `SpellIRCodecTests`, 1 en `SpellFusionTests` y `LearnedSealPlanTests` (nuevo): el plan de los 26 hechizos de `Data/Spells` y de los 11 retos ofrecidos queda fijo en una tabla (primitivas, sin re-forma ni nubarrón) y el crush del archivo sigue rompiendo. Medido fuera de Unity: los 47 planes (26 hechizos y 21 retos) son idénticos antes y después de verbos 1 y 2.
- Verificado: (lo completa la tanda del coordinador). Docs: REFERENCE, KNOWN_ISSUES (KI-212), GAME_DESIGN.

## 2026-12-07 — FÍSICAS (PC2): bolos en el taller de piedra (KI-203)

- Se saca la rampa de troncos automática. Bolos: una roca de tierra rueda por la rampa y voltea seis bolos; con un muro de tierra se desvía hacia otros seis. Farolito de «hecho» por grupo; se paran solos a los 6 s o con el reinicio. `BowlingPins`, `RampKicker`, tests `BowlingPinsMathTests` y chequeo de smoke. Necesita Build.

## 2026-12-07 — FÍSICAS (PC2): el campo de aire reacciona al viento (KI-204)

- `WindCatcher`: los juguetes toman el viento de los hechizos con alcance generoso, en cada vela, más una brisa suave. `MapWindGarden`: jardín de viento con un juguete por tipo de articulación y piedras para tirar; el molino se acerca. Tests `WindCatcherMathTests` y un chequeo de smoke. Necesita Build.

## 2026-12-08 — MENÚ (PC2): plan estético, puntos 5 a 8
- Logo: más chico (620 × 484), late suave y en PC sigue al mouse con parallax (logo 16 px, motas de la interfaz 7 px). En VR sin parallax y a 30 Hz.
- Motas en el mundo mientras el menú está abierto (ParticleSystem con LightOrb; PC 70, Quest 36 más chicas cerca de la cabeza).
- Volumen URP solo del menú en PC (vinieta violeta, color cálido, desenfoque del fondo lejano; fundido 0,6 s). En Quest no se crea.
- Tinta al pasar a jugar (`InkWipe`, Painter2D): tapa en 0,42 s, recién ahí entra, se retira en 0,55 s; bloquea botones mientras tapa.
  `EnterSandbox`/`ChooseTutorial` siguen inmediatos (harness, red, Esc en la pausa).
- Sonidos de la interfaz (Kenney): `ui_hover` (tick), `ui_select`, `ui_confirm`, `ui_back` (cues nuevos en `AudioSetup`).
- `MenuFxMath` + `MenuFxMathTests`; smoke «estetica 5-8». `MainMenu.FxEnabled` apaga todo (capturas antes/después).
- Verificado: tanda 5 de la PC2 (ver el reporte de la tanda).

## 2026-12-07 — Ambiente 6: el viento se lleva los papeles que flotan, y los del Archivo se agarran
- Papeles del bazar (decorado): un hechizo de viento los corre hasta 2,5 m a lo largo del viento, los hace girar y vuelven solos en ~5 s (sin física: `AmbientFloatMath`); la brisa los mueve un poco más.
- Papeles del Archivo: ahora son hojas reales (`ArchivePaper_*`, `MapArchivePapers`) que arrancan flotando (`StartsFloating`), más bajas para alcanzarlas: se agarran, el viento del hechizo las suelta y se las lleva (`WindUnpins`) y vuelven a flotar con el reinicio del mundo.
- Los libros que orbitan la torre siguen siendo decorado.
- Smoke «ambiente vivo» chequea los papeles del Archivo; test `AmbientFloatMathTests`. Los papeles los arma el Build (tanda 5).

## 2026-12-07 — Ambiente 5: los banderines flamean enteros
- Estandartes y banderines: la tela se movía como una plancha (solo tenía vértices en las esquinas) mientras el emblema y las franjas seguían la onda: parecían flamear a otro ritmo. Ahora la onda es lineal por tramos en filas de 10 cm (`StylizedLit`, `CLOTH_ROW`) y las mallas de tela vienen cortadas en esas filas (`ClothSlicer`, desde `MapCloth`): tela, adornos y Glow se mueven juntos. Sin variantes de shader nuevas.
- Los dos estandartes de la puerta de la torre habían quedado colgados del Archivo (flotando al sur); el Build de la tanda 5 los regenera en la torre.
- Test `ClothSlicerTests`. Las cajas con caras negras en Quest quedan pendientes de las capturas de medición (no entró `parche_movables_cajas`).

## 2026-12-07 — ESPEJO (PC2): reflejo bien orientado y liviano en VR (KI-181)

- Pedido de Tamara (build c8d8a002): el reflejo se veía de espaldas y laguea en VR. PlanarMirror dibuja ahora como un portal: una cámara en
  el ojo reflejado, mirando perpendicular a la luna, con un frustum descentrado justo por la luna (MirrorPortalMath, + tests). El shader lee
  la textura con la uv de la luna. Ya no usa las matrices estéreo del visor, ni la matriz de reflexión, ni el culling invertido.
- Calidad por distancia. VR: un reflejo por ojo solo de cerca; a media distancia, una cámara; de lejos, 160 px (borroso) un cuadro de cada
  dos; nunca sombras; se apaga a más de 3,5 m. PC: 720/480/320 px. La textura cubre solo la luna.
- Verificado: tanda 5 de la PC2 (compila; EditMode y smoke en el reporte de la tanda).

## 2026-12-08 — FÍSICA (PC2): arreglos de la tanda 3 (puente, barquitos, aro, molino y farol)

- fisica-t3fix: el smoke de física espera en tiempo simulado (×4), el molino recibe el viento por tiempo; el puente se corta por el golpe de algo pesado (≥ 600 kg·m/s) y nunca por el jugador; los barquitos flotan (la flotación tomaba el collider de la vela y se hundían); los faroles colgados se calman en ~5 s. Test `RopeCutTests`. Necesita Build (barquitos y farol). Docs: KNOWN_ISSUES (KI-213).

## 2026-12-07 — Agarre (PC2): vista de frente en VR (el lienzo viene delante de los ojos)

- **Pedido de Tamara** (como la Tab de PC). Con el clic del stick derecho (el botón y `IsTogglingFocus` en VR son de vr-manos), el lienzo apuntado, o el del atril apuntado, viene a flotar delante de los ojos: de frente, con el arriba del dibujo arriba, a 45-65 cm según su tamaño y un poco debajo de los ojos. En VR la cámara no se mueve, porque marea; se mueve el lienzo (`VrCanvasView`, `VrCanvasViewMath`, `PlayerInteractor.VrView`).
- **Vuelve exacto:** no cambia de padre (atriles, postes, piso y tutoriales siguen siendo hijos de su soporte) y se guardan su pose local y su cuerpo (cinemático e interpolación). Vuelve con otro clic, solo al lanzarse el sello, al empezar a cargar o al armarse (los eventos de `SpellCaster` corren antes de que salga el efecto, así que el hechizo sale desde su lugar de siempre y el tutorial lo cuenta igual), si el jugador se aleja más de 2,5 m o si se desactiva. Si lo agarra una mano, la vista lo suelta sin moverlo.
- No se traen el grimorio, las paredes dibujables ni lo que ya está en la mano.
- Tests: `VrCanvasViewTests` (distancia, orientación, vuelve exacto con padre, cuerpo e interpolación, agarrado, alejarse, soporte destruido) y smoke `HarnessVrCanvasView` con lienzos reales (tutorial, atril, suelto: de frente, un rayo desde los ojos le pega, vuelve exacto, y el de tutorial vuelve al lanzarse el sello). Docs: GAME_DESIGN.

## 2026-12-07 — Agarre (PC2): tirar cosas en VR acompaña el movimiento de la mano

- **La velocidad de la mano se mide respecto del jugador** (`HandMotion.RecordIn`/`VelocityIn`, en el espacio del padre del mando). Antes se medía en el mundo: caminar se sumaba dos veces al tiro (la mano ya traía la velocidad del cuerpo y después se sumaba `body.linearVelocity`), y el giro por pasos movía la mano unos 40 cm en un cuadro. Ese salto era «el tramo más rápido» y el objeto salía para cualquier lado.
- **Agarrar y tirar en un solo gesto:** un toque corto de grip con la mano rápida ya no deja el objeto «pegado», lo arroja.
- **Mantener no se come el tiro:** con el agarre pegado, si la mano se mueve rápido (≥ 1 m/s) mientras se aprieta el grip, ya no queda flotando a los 0,4 s. Al soltar se arroja, y el anillo de flotar se apaga (`ReleaseHoldMath.Evaluate(…, movedFast)`, `IsThrowMotion`). Con la mano quieta sigue flotando como antes.
- Sin cambios: el multiplicador (1,3), el tope (18 m/s) y la ventana del pico (0,2 s, tramos de 50 ms).
- Tests: `HandMotionTests` (el giro del jugador no cuenta, ejes del jugador girado) y `ReleaseHoldMathTests` (mano rápida nunca flota). Docs: GAME_DESIGN (tabla de controles).

## 2026-12-07 — INFORMACIÓN (PC2): cristal en el atril de la luz y tutorial de runas

- Cristal (pedido de Tamara): `archive.crystal` vuelve como 2.ª página del atril de la luz, con la receta real (`crystal_shard`: sigilo y una columna abajo). Antes no llegaba nunca: medía `EarthBody`, y la esquirla no es un `ExpiringBody` (meta nueva `CrystalBody` en `HarnessTutorials`). El prisma del rincón destella cuando le pasa cerca una esquirla (`PrismFlash`), y el cartel `Sign_Archive_1` explica las dos páginas. Si no llega al 80 % al medirlo, queda solo el cartel corregido.
- Runas (pedido de Tamara): atril `rune.paper` frente a la tienda de runas. La tierra se calca en el papel y al lado hay una mesita con una runa de piedra que se repone, más el cartel «Sellos en runas». En el papel, el sello sale al cerrar el anillo; en la runa queda guardado y sale donde pega. El farolito de la mesita se prende para siempre cuando una runa dispara cerca (`RuneLessonLamp`, marca en el progreso). Tests `RuneAndPrismLessonTests`. Necesita Build.

## 2026-12-07 — MODELOS (PC2): palanca de «Saltear tutorial» con modelo WHA

- Pedido de Tamara: la palanca de la terraza de la torre deja las 4 cajas (pilar de piedra, brazo de hierro, perilla roja) y pasa a `SM_Palanca_Salteo` (`Tools/Blender/WHA/palanca.py`): pie de madera oscura con fajas y esquineros de latón, placa de latón arriba del pie, a la altura de la vista, con «SALTEAR / TUTORIAL» en Lora (la serif de la UI del juego), eje entre mejillas de latón y brazo de latón inclinado −22° con mango de madera clara y una perilla teja grande (bola de 11 cm). 2085 tris (texto incluido). Mismo collider, mismo componente y misma nota; si falta el FBX, `MapTutorial.SkipLever` vuelve a las cajas. Necesita Build. Capturas: `Capturas/palanca_salteo_*.png`. Docs: WHA_MODELOS §2c.

## 2026-12-07 — INFORMACIÓN (PC2): tutorialcitos de los juguetes de física, sin premio

- Seis atriles de práctica nuevos (`TutorialChallenges`, entradas `toy.*` con `Toy = true`): puente colgante, rampa de troncos, fogata, barquitos, aro que cuenta y molino. Sin farolito de «hecho»: la respuesta es el juguete. Cada uno con la plaquita del sello y una línea «Probá: …». El harness los mide igual.
- Cartelito «empujala / soplala» junto a la campana de la torre (`MapTutorialStations.ToyBellSign`). Puente y barcos usan coordenadas de mundo (`TutorialChallenges.WorldSite`). Test `Juguetes_SinPlantilla_ConRecetaYLineaDeAyuda`. Docs: TUTORIALCITOS_JUGUETES. Necesita Build, después de fisica2..6.

## 2026-12-07 — Tutoriales (PC2): dispersar en el Archivo vuelve a salir y TerraceReach mide el salto de 1 m

- archive.disperse daba 0/10: la puntería rehecha en KI-198 pasaba a 14° de las plumas. `Aim` apunta ahora a la pluma del medio (3,80; 0,03; 5,23), calculada con `ArcFrame` de `MapStructures.Archive`. Necesita Build (orienta el lienzo fijo).
- `HarnessTerraceReach` usa `PlayerMovement.JumpHeight` (1 m, KI-192) en vez de 0,85 fijos.

## 2026-12-07 — RECONOCIMIENTO (PC2): huella de las columnas y rocío de la dispersión (R-29, R-33), partición arbitrada en PC

- **R-29 huella** (`plan/footprint.ts`): el plan guarda el segundo momento de las orientaciones de las columnas (`SpellPlan.Footprint`, `PlanResolver.ResolveFootprint`). Dos columnas enfrentadas aprietan el chorro en una lámina a través de su línea; tres o cuatro parejas lo dejan redondo (es un momento, no una cuenta). El chorro de partículas gira y escala su forma (`SpellManifestation.SqueezeJet`, `SqueezeThin` 0,68 y `SqueezeWide` 1,25 de `cast/field/squeeze.ts`). No portado: la hélice (lámina que además gira) y la física, que sigue con el chorro redondo.
- **R-33 rocío** (`plan/spray.ts`): los signos de dispersión tiran arcos que caen (`SpellPlan.Spray`: tinta, parte y altura; `PlanPrimitive.Spray`). Hacia afuera tiran bajo y abierto, hacia adentro alto. Las partículas del abanico se reemplazan por la pista `Spray` (constantes de `cast/score/tracks/spray.ts`); el empuje del abanico en `MagicField` sigue igual. No portado: R-40 (rocío desde la copa de una columna) y R-41 (esquirlas con crush).
- Red: `SpellIRCodec` versión 2 (lleva huella y rocío). `SpellFusion` los combina.
- **Partición arbitrada encendida en PC** (KI-020, `RecognitionOptions.Default`): banco 334 → 344 de 432 sellos sin perder ninguno, 154 → 167 ms por lectura (peor caso 486 → 654 ms). En VR sigue apagada hasta medirla en Quest.
- **Banco de reconocimiento:** corre en el acto con la recarga de scripts bloqueada (el `delayCall` no arrancaba con el Editor en segundo plano). El suavizado del mouse se mide recorriendo cada trazo a velocidad de mano (`HandSpeed` 0,8 UV/s, un punto por frame); antes cada vértice de la plantilla era un frame y los signos de pocos vértices se redondeaban de más.
- Tests EditMode: 9 en `PlanTests` (huella y rocío) y el ida y vuelta de `SpellIRCodecTests`.
- Verificado: (lo completa la tanda del coordinador). Docs: REFERENCE, KNOWN_ISSUES (KI-023).

## 2026-12-07 — Torre: tutoriales de agarre y de tierra más claros (build c8d8a002)

- Pedido de Tamara. **Piso de agarre (piso 2):** fase nueva **1 · dejá algo flotando en el cubo** (E mantenida / Agarre mantenido; `TutorialPinStation`, cuenta solo lo fijado con `PinnedBody`), las demás renumeradas (2 lienzo en el aire, 3 vertical, 4 diana) con «mantené E» en los carteles; la pila de la bajada pasa de 6 a 4 cajas (sin la caja de atrás ni el barril) y salen las cajas de práctica; diana un 25 % más grande con alfombra de tiro a 1,5 m y tres cajas chicas; alfombritas en las estaciones y 4 objetos que arrancan flotando (`StartsFloating`): se agarran y un toque los hace caer. **Piso de tierra (piso 1):** cinco estaciones en el orden de llegada y de aprendizaje: **1** pluma y tinta (pluma vacía + tintero fijo, pizarra «E: la pluma · R: al tintero · clic: dibujá» y una pluma fantasma que se mete en el tintero, `TutorialDipHint`), **2-4** calcos, **5** borrar (`TutorialEraseStation`); RECARGAR completa con `TutorialRefillStation`. Farolitos colgados de un gancho de hierro, pedestales de madera con latón, mini pizarras con el gesto en 1 y 5 y, en los calcos, una placa de una línea al frente del pedestal en lugar del cartel flotante (traza unificada). El atril de la piedra pasa al caballete de KI-198 (papel de 0,45 m a 1,30 m, fijo; antes 0,9 × 1,2 m y movible: la roca salía enorme y se trababa). `TutorialExercise.Kind` suma `Erase`, `Refill` y `Pin`. Tests en `TutorialExerciseRulesTests`; smoke `CheckTowerEraseRefill` y `CheckTowerTutorial2`. Incluye la tanda tutoriales-torre. Necesita Build.
- Tanda 3 (PC2): compila, EditMode 1219/1219, Build; smoke en verde BORRAR/RECARGAR, «torre 2, piso 2» y los 9 ejercicios opcionales; FALLA «torre 2, piso 1: … atril de la tierra KI-198 (lado 0,55 m, centro a 1,30 m, fijo False)».

## 2026-12-07 — ARTE DEL MAPA (PC2): baldosas suaves y más baldosas, sin clipping, estructuras y muebles y escritura con sus FBX (KI-187, KI-191, KI-195, KI-206)

- **KI-195:** el brillo de las baldosas WHA pasa de naranja saturado a un amarillo clarito (tinte (1,4; 1,34; 1,1)); sube en 0,35 s y se apaga en 2,5 s. El tinte deja de estar serializado. **KI-206:** ~100 baldosas brillantes más en la columna torre–Nexo–Archivo, frente a la torre y en las entradas de las zonas (108 en total, sin encimarse ni quedar tapadas).
- **KI-187:** escalones de los portales sin cajas encimadas; barandas de la torre sin cruzarse con la torneada de la escalera ni postes duplicados; el contrapeso de la puerta pasa a ser una pesa de hierro y la traba de piedra deja de parpadear.
- **Estructuras #1 y #3–#7:** peñascos facetados, cabañas con tejas y postigos, cueva con estalactitas y cristales, atalaya con techo de tejas, menhires y columnas del santuario, y puesto, taller de tierra y muelle con el kit de las tiendas.
- **KI-191:** `TowerBuilder.Table/Chair/Shelf` y `MovablesSetup.Prop` usan los FBX de `Muebles/`; herramientas, tinteros, cuadernos, bastidores y la canasta del Archivo, los de `Escritura/` (si falta un FBX, queda la malla por código). Capturas en `Docs/Capturas/arte_mapa/`. Commit `056dd726`; necesita Build.

## 2026-12-07 — Ambiente 4: sol hacia el Archivo, nubes sobre las crestas y motitas en las baldosas
- Sol: viene del nor-noroeste (rumbo 160, antes −35) y pega hacia el Archivo; el lado oscuro de la torre queda del otro lado (`MapSky`).
- Nubes: las franjas de AnimeSky se ponen sobre las crestas que se ven desde el valle, medidas en la escena (`MapSky.CloudBand`, `SkyLayoutMath`); si cambian las montañas se acomodan al volver a aplicar la luz.
- Baldosas brillantes: motitas amarillo clarito que suben, tenues siempre y más al pisarlas; un solo sistema para todas, tope 48/32/24 y 20 en VR (`AmbientTileMotes`).
- Smoke «ambiente vivo»: ya no confunde los sistemas de partículas con papeles flotantes (fallaba por «Pollen sin FloatVisual»); chequea también las motitas de baldosas.
- Tests `AmbientTileMathTests` y `SkyLayoutMathTests`. No necesita Build (Map > Apply Lighting + guardar escena).
- Tanda 3 (PC2): compila, EditMode 1219/1219, smoke «ambiente vivo» en verde (baldosas 108, tope 48). Con las montañas de arte-mapa2 el Build midió las franjas en (0,72; 0,95 / 0,68; 0,95) (cresta p85 sin bajar: 0,691).

## 2026-12-07 — FÍSICAS (PC2): en la torre, faroles que se hamacan y una campana (KI-205)

- Los dos faroles colgados de la planta baja pasan a péndulos y se cuelga una campana con badajo que suena al hamacarse (`MapTowerJoints`, `BellRinger`). Tests `BellMathTests` y chequeo de smoke. Necesita Build.
- Tanda 3 (PC2): compila, EditMode 1219/1219 (BellMathTests en verde); smoke FALLA «KI-205: en la torre el farol colgado se hamaca (1,39 m) y vuelve a colgar (False); la campana suena al hamacarla (True)».

## 2026-12-07 — FÍSICAS (PC2): el aro del campo de viento cuenta y un molino sube un balde (KI-204)

- `RingCounter`: cada cosa que atraviesa el aro prende una cuenta y destella. `Windmill`: el viento corre el rotor sobre su eje (resorte de la junta) y eso lo hace girar; enrolla la soga y sube el balde. Constructor `MapWindToys`. Tests `WindToysMathTests` y 2 chequeos de smoke. Necesita Build.
- Tanda 3 (PC2): compila, EditMode 1219/1219 (WindToysMathTests en verde); smoke FALLA los dos de KI-204: aro «pasadas 0, cero True» y molino «giro max 0,4 rad/s, balde 0,00 m, bajado True». Arreglo trivial en el smoke: la variable `wind` del molino chocaba con otra del mismo método (pasa a `windDir`).

## 2026-12-07 — FÍSICAS (PC2): barquitos en el lago

- Cuatro botes de madera con vela de papel frente al laboratorio del lago (`MapBoats`): flotan, el viento y el chorro de agua los empujan, se enderezan solos (`BoatKeel`), arden con fuego y el reinicio los devuelve. Chequeo de smoke. Necesita Build.
- Tanda 3 (PC2): compila, EditMode 1219/1219; smoke FALLA «barquitos» (altura -1,78 contra ≈ -1,3 esperada: flotan más hundidos; inclinación 0°, corrido 2,4 m y vuelve True).

## 2026-12-07 — VR (PC2): la planta baja de la torre ya no deja meterse en la pared (KI-210)

- `TowerBuilder.WallSolids`: cajas de colisión del espesor del muro (20 segmentos, tramos sin hueco) como hijas de `TowerWall`; la cara interior coincide con la del muro. Necesita Build.
- `PlayerSpawn.KeepHeadOutOfWalls` (VR): SphereCast del cuerpo a la cabeza; si una pared queda en el medio, se corre el rig (`VrRigMath.HeadPullBack`, `HeadRadius` 0,12). Ignora jugador, triggers y cuerpos con Rigidbody.
- Tests EditMode `TowerWallSolidTests` (nuevo) y `HeadPullBack_OnlyWhenAWallIsBetweenBodyAndHead`; smoke `HarnessVrTower`: muro macizo y cabeza en la pared. Docs: KNOWN_ISSUES (KI-210).
- Verificado (tanda 3, PC2): compila limpio, EditMode 1219/1219, smoke «torre: muro macizo en la planta baja (3 de 4 puntos)» y «VR cabeza en la pared (0,29 m del cuerpo)» en verde, con el Build.

## 2026-12-07 — VR (PC2): el cinturón se agarra más fácil (KI-178, tercera parte)

- Tamara (Quest): costaba agarrar del cinturón. Al bajar la vista la cabeza gira sobre el cuello y los ojos bajan y se adelantan; el cinturón, anclado a los ojos, se corría justo al buscarlo. Ahora se ancla al cuello (`VrBeltMath.NeckPivot` y `WaistCenter`): no se mueve al cabecear.
- Radios más generosos: agarrar 0,13 → 0,17 m y guardar 0,17 → 0,22 m (decide la ranura más cercana). Con la herramienta en la mano, un frasco cercano ya no tapa la ranura de al lado al guardar.
- Resaltado según lo que haría el Agarre (la misma cuenta que al apretarlo; `VrBeltMath.HoverSlot`): la ranura a sacar o, al guardar, la de la herramienta. Se agranda (×1,4), se aclara y vibra más fuerte (0,3). Agarre junto a un frasco o al grimorio con la mano ocupada: un cartel dice que va con la mano libre.
- Tests `VrInventoryMathTests`: `WaistCenter_NoSeMueveAlMirarElCinturon`, `Radios_AlcanzanYDecideLaRanuraMasCercana`, `HoverSlot_ResaltaLoQueHariaElAgarre`. Necesita Build para probarlo en Quest.

## 2026-12-07 — GRIMORIO (PC2): vestidor en el espejo de la planta baja

- Decisión de Tamara: la apariencia del personaje se cambia solo en el espejo de la torre (una para todos los modos). E en PC o el
  gatillo apuntando en VR (`MirrorWardrobe`, IPressable que se pega solo a cada `PlanarMirror`; sin Build) abre el grimorio en la página
  Personalizar del editor de Damián (`Grimoire.OpenCharacter()`), corrido al costado para verse en el reflejo. «Listo» lo cierra.
- La entrada provisoria de la portada y el alias `GrimoireScreen.Pause` se van. Al cerrar desde Personalizar, el libro vuelve a abrir en la portada.
- Docs: GAME_DESIGN (nota del vestidor en «Grimorio como menú»).
- Verificado: compila limpio en el Editor (tanda 3 de la PC2), EditMode 1219/1219 y en el smoke los chequeos del grimorio en verde (abrir, botones, editor de personaje, cerrar).

## 2026-12-07 — GRIMORIO (PC2): rework E2, Ajustes, pausa y controles pasan al menú principal

- Plan v2 (Tamara): el grimorio queda solo con el conocimiento. Menú principal: botón «Ajustes» (Juego, Control, Video, VR y Sonido;
  reiniciar el mundo y olvidar lo aprendido con doble toque) y «Controles y ayuda» en lugar de «Información» (pestañas PC / VR con los
  textos de GrimoireTexts). Hojas armadas por código (`MainMenu.Settings`, estilo en `Resources/UI/MainMenuSettings.uss`), con los botones
  registrados para el puntero de VR.
- Esc en el juego abre el menú como pausa («Volver al juego»; Esc otra vez vuelve); ya no sale de la sala de red. Con el grimorio
  abierto, Esc lo cierra (`Grimoire.EscapeConsumedFrame`). El grimorio perdió Controles, Opciones y Pausa (`Grimoire.Settings.cs` borrado);
  el reinicio del mundo se pide con `Grimoire.RequestWorldReset()`.
- Docs: GAME_DESIGN (controles Esc/T/B y nota en «Grimorio como menú»).
- Verificado: compila limpio en el Editor (tanda 3 de la PC2), EditMode 1219/1219 y en el smoke los chequeos del grimorio en verde (abrir, botones, editor de personaje, cerrar).

## 2026-12-07 — GRIMORIO (PC2): rework E1, Grimoire.cs partido en partials + progreso y diagramación puros

- Plan v2 del rework aprobado por Tamara: el grimorio queda solo con lo aprendido y lo que falta aprender; pausa, opciones y controles
  pasan al menú principal y a Ajustes (etapas E2–E8). E1 no cambia nada visible.
- `Grimoire.cs` (1523 líneas) se partió sin tocar lógica en `Grimoire.cs` (campos, ciclo de vida), `.Object` (abrir, agarrar, mano, modo
  fijo), `.Navigation`, `.Screens`, `.Spells`, `.Settings` (se va en E2), `.Pages` (textos, trazo, pools) y `.Build`. El corte lo hace
  `Logs/tanda/grimorio-E1/split.mjs` por anclas de texto.
- Nuevos `GrimoireProgress` (contadores, libro que enseña cada cosa, «Aprendido en», «Aparece en», próximo libro) y `GrimoireLayout`
  (páginas, filas y grilla calculadas), con `GrimoireProgressTests`.
- Verificado: compila limpio en el Editor (tanda 3 de la PC2), EditMode 1219/1219 y en el smoke los chequeos del grimorio en verde (abrir, botones, editor de personaje, cerrar).
## 2026-12-08 — Todos los robles con copa de hojas y abedul de prueba

- `Editor/Map/FoliageRollout` (menú *Foliage Rollout*) pasa los 26 robles low-poly que faltaban a copa de hojas, tomando como modelo los robles que el artista ajustó a mano:
  - tronco tipo 1: copia del Oak 2 o del Oak 3;
  - tronco tipo 0: copia del Oak 1 (40 %) o la receta del Oak 2 hecha para su tronco;
  - tronco tipo 2: la receta del Oak 2 (`FoliagePrototype.FusionCrown`, ahora pública y con semilla), con dos semillas por tronco.
- El resultado: 9 copias de modelo y 17 copas con la receta del Oak 2.
- Las copas generadas bajan 0,34 m, igual que el Oak 2.
- Verdes variados: 16 materiales en `Materials/Foliage/`, que combinan hojas de roble o de arbusto (la mitad de los robles quedó con hojas de arbusto) con un tinte leve (neutro, cálido, frío u oscuro). Las hojas sueltas usan `hojas_desperdigadas1/2` con el mismo tinte.
- Los robles modelo vuelven a llamarse `Oak`.
- Abedul de prueba (el más cercano a la pradera): copa alta y angosta sobre los manchones del abedul (`TreeBuilder.BirchCrown`/`BirchTrunkTop`, extraídos de `Birch` con la misma geometría), racimos chicos pegados, hojas sueltas y hojas claras con tinte cálido, hasta que lleguen las hojas anaranjadas.
  - Segunda versión, más voluminosa: 13 manchones más anchos (radio 1,55 m) y más altos (2,3 m sobre el tronco), más tarjetas por racimo y hojas sueltas más grandes. Se rehace solo con el menú *Foliage Rollout: solo abedul de prueba* (`FoliageRollout.RebuildBirch`).
- Los otros 12 abedules pasan a la copa nueva (menú *Foliage Rollout: todos los abedules*, `FoliageRollout.AllBirches`; salta los que ya tienen copa). Una copa por variante de tronco; tinte cálido en la mayoría y neutro o frío en algunos. 43 copas de hojas inflamables en total.
- `FlammableSetup.SetupFoliage`: 31 copas de hojas se ennegrecen con su árbol.
- Aviso: `MapBuilder.Build` regenera los árboles y esto se pierde; hay que volver a correr *Foliage Rollout*, que necesita los robles modelo.
- EditMode 1162/1162.

## 2026-12-08 — Los arbustos arden: se ennegrecen y explotan en hojitas negras

- `Reactions/FoliageBurn` ennegrece todas las partes de hojas de un reactivo mientras arde: en los arbustos el cuerpo, las tarjetas, las hojas sueltas y las flores; en los árboles, las copas `LeafCards`/`LeafLoose`. Hacía falta porque `ElementReactive` solo pinta su primer renderer. Se oscurece rápido al prender y termina casi en el color de carbón; solo repinta cuando cambia el quemado, sin allocations.
- Arbusto consumido: explota en hojitas negras (`Reactions/LeafBurst`, un único ParticleSystem con tope 96 y recorte de alfa, como `Puffs`) más una bocanada de ceniza, y desaparece. `MagicWorld` no lo parte en cubos. El reinicio del mundo lo devuelve verde y limpia las hojitas.
- `FlammableSetup.SetupFoliage` (también en el menú *Make Foliage Flammable* y dentro de *Make World Flammable*):
  - perfil `Data/Materials/Arbusto` (prende con 1,2 de calor, arde 6 s, se consume y contagia);
  - material `Materials/LeafBurst` (partícula sin luz con el atlas de hojas sueltas claras);
  - 73 arbustos y 4 copas de hojas configurados.
- Los robles de prueba se mantienen como los dejó el artista a mano (Oak 1 movido, Oak 2 duplicado, hojas sueltas bajadas o escaladas): ya no se vuelve a correr *Foliage Prototype*, que los pisaría.
- Probado en Play: el arbusto se ennegrece, contagia a los vecinos y al pasto, y explota en hojitas. EditMode 1161/1161 (`FoliageBurnTests`).
- `HarnessPlaySmoke`: todo verde salvo «ambiente vivo» (`Pollen sin FloatVisual`, chequeo de AmbientFloaters ajeno a este cambio).
- Pendiente: las flores de sprite no arden (quedan sobre el pasto quemado).

## 2026-12-08 — Follaje v3: copa fusión del roble, arbustos con hojas claras y flores del pasto con sprite

- Robles de prueba: copa **fusión**, con el núcleo compacto de la primera prueba sobre el tronco y racimos medianos por los costados. `FoliageCards.ConnectCrown` acerca cada racimo de afuera al núcleo o a otro racimo ya unido hasta que se solapan; `IsConnected` lo verifica (ningún racimo flota). Encima, hojas sueltas (`hojas_desperdigadas1`, hijo `LeafLoose`, `BuildLooseCards`) que cosen los racimos, mirando hacia afuera y hacia arriba.
- Arbustos: cuerpo con `hojas_roble1-patronArusto2`, tarjetas con `hojas_roble2-nuevo` y hojas sueltas con `hojas_desperdigadas2`, todo con materiales propios (`StylizedFoliage_BushLeaves`/`_BushLoose`); el roble no cambia.
- GrassChunks: las flores 3D conservan el tallo y cambian la cabeza por un sprite del atlas de flores del mismo grupo de color (margarita → blancas, amapola → rosas/rojas, campanita → azules). `GrassFlowerHeads` separa las cabezas por color de vértice; mallas `*_NoHeads` + hijo `FlowerHeads`. Son 421 flores en 30 chunks. Los colores de flor de `MapDetails` pasan a `internal`.
- Tests: `ConnectCrown`, la copa fusión unida en todas las variantes, las hojas sueltas y `GrassFlowerHeads`. EditMode 1158/1158.
- Segunda vuelta (los robles de prueba se renombraron a mano `Oak 1/2/3`):
  - Oak 2 (el elegido) lleva 5 hojas sueltas por racimo en vez de 3.
  - Oak 3 pasa a ser el 2 con los racimos de afuera apenas corridos y otras semillas.
  - Oak 1 crece para arriba (copa más alta y angosta). Además, `CoverBranchTips` pone un racimo sobre cada punta de rama descubierta: en la variante 0 una rama terminaba en un hueco y el árbol parecía roto. Las ramas salen de `TreeBuilder.OakBranch`/`OakBranchTips`, con la misma geometría que antes.
  - Se agregaron 14 grupos de 3 a 6 arbustos sobre el pasto del mapa (`BushGroups`), que reusan las mallas de los 8 de prueba. Cada grupo tiene flores de un solo color y ninguno se planta pegado a troncos ni a nada con colisionador.
  - EditMode 1159/1159.

## 2026-12-08 — Prueba de follaje de tarjetas: tres robles, arbustos y flores por color con el arte del equipo

- `Materials/StylizedFoliage.shader`: atlas con recorte de alfa (AlphaToMask), doble cara, luz toon en bandas como StylizedLit, contraluz, vaivén con `AmbientWind` y temblor de hojas; erosión opcional con un polvo pintado 2x2 (`_ErodeTex`/`_Erode`, la celda va en el alfa del color de vértice) que abre huecos naturales. Sombras, DepthOnly y DepthNormals con el mismo recorte.
- `Editor/Map/FoliageCards`: copas de tarjetas sobre racimos (`TreeBuilder.OakCrown`, extraído de `Oak`, o `ScatterCrown` con huecos entre racimos) y normales de esfera; arbusto = esfera achatada con el patrón de hojas + tarjetas que sobresalen + flores opcionales arriba; flores como planos casi horizontales vistos desde arriba, solo con las celdas de su grupo de color. Tests `FoliageCardsTests`.
- `Editor/Map/FoliagePrototype` (menú *Foliage Prototype*): importa `hojas_roble1-nuevo`, `flores1`, `hojas_roble1-patronArusto` y `polvo2` a `Art/Textures/Foliage/` (borra motitas sueltas y rellena el color bajo lo transparente). Cambia la copa de tres robles al norte del lago por tres formas a comparar (A esparcida, B paraguas, C racimos), planta 8 arbustos (4 con flores) y ~1280 flores en 70 manchones de un solo grupo (blancas / rosas y rojas / azules y violetas) sobre pasto, sin caer bajo estructuras. Todo bajo `Map/FoliagePrototype` y `Art/Generated/Foliage/`; si se regenera el mapa la prueba se pierde (MapBuilder sin tocar hasta que el artista elija). `MapDetails.GrassAllowed` pasa a `internal`. EditMode 1154/1154.

## 2026-12-08 — Efecto de pantalla al cruzar un portal y orilla del lago rehorneada

- Portal: `Rendering/PortalTransitionRendererFeature` + `Materials/PortalTransition.shader`, en `PC_Renderer` y `Mobile_Renderer`. Lo dispara `Portal.Traveled` (`Rendering/PortalTransition`, curva pura `PortalTransitionMath` + tests). PC: remolino de bordes, aberración cromática, brillo iridiscente y aro que entra desde afuera (~1,25 s, ruido `vfx_smoke_noise`). VR (`PlatformDetector.IsVR`): solo viñeteado de color, sin deformar la imagen. Solo se encola mientras dura el efecto.
- Lago: la regeneración del mapa en la PC2 rehízo `WaterShore.asset` (433×267) pero `Water.mat` quedó con el `_ShoreRect` viejo, así que la línea de orilla y la espuma se leían corridas. Rehorneado (`SpellSimulator/Map/Bake Water Shore`); al regenerar el mapa hay que commitear también `Water.mat`. EditMode 1146/1146.

## 2026-12-08 — Techo de tejas, mira y máscara del logo después de la integración

- Techo: `TowerBuilder.RoofSurface` compara solo el RGB del color de vértice (`SameRgb`): `DetailClassifier` ahora guarda en el alfa el id de textura de detalle y la comparación exacta dejaba el techo sin ninguna cara de teja. Malla `TowerRoof` rehecha (648 vértices de teja) con `StylizedRoof`.
- Mira: el `Crosshair` de Pradera había vuelto al círculo por defecto al juntar escenas; de nuevo con `CrosshairSwap` (idle/selected, 0,65 ×).
- Logo del menú: máscara nueva `Resources/UI/logo_circle_mask2` (más suave y recortada). `LogoCircle.shader` suma `_MaskScale` y `MainMenu.Logo` la centra sobre el círculo según el tamaño de las imágenes. EditMode 1143/1143.

## 2026-12-07 — Build de Quest con la tanda 2A de PC2 (`c8d8a002`), sin publicar

- Compilado en la PC1: 1054 tests EditMode en verde, Play smoke con 3 fallos (KI-207); build `PASS` con 0 errores, APK de 96,6 MB en `Builds/Quest/`. Subido a Meta ALPHA (build `1576823898848513`) a pedido de Tamara; sin probar en el visor.
## 2026-12-07 — HUD (PC2): aviso de botones en VR

- **VR: aviso de botones.** Al apretar X, B, el stick o mojar la pluma, vibra el mando y aparece junto a la mano «[ícono] acción» (1,3 s); si no se puede, vibración doble y cartel gris tachado con el motivo. `ActionFeedback`, `VrActionToast`, `ActionFeedbackMath` (+ tests).

## 2026-12-07 — RECONOCIMIENTO (PC2): vórtice con la columna entera, aguja y remolino, trazo de mouse suave y partición arbitrada barata (R-21, R-34, R-35, KI-020)

- **R-21 (referencia PR #112):** el spin-up de `PlanResolver` deja la puntería en cero: el vórtice toma la columna entera aunque las columnas estén desparejas.
- **R-34 aguja:** chorro con lente (`Focus > 1`) que apunta hacia arriba (`FlatAim` 0,2, de `plan/columns.ts`) suma `PlanPrimitive.Lance`: chorro más fino, más rápido y con menos abertura (`Output/PlanFormLook`, en `SpellManifestation` y `MagicField`). La lente sola sigue sin chorro (no se porta esa parte).
- **R-35 remolino:** pull recto (giro ≤ `StraightPull` 0,3 de lo que tira, `plan/forms.ts`) suma `PlanPrimitive.Whirlpool`: succión en disco plano que gira, con un mínimo de giro. Las dos marcas viajan por red en `Primitives`.
- **Trazo del mouse (solo PC):** `Input/Tools/MouseStrokeSmoother` (filtro One Euro + curva Catmull-Rom remuestreada cada `PenTool.MinPointSpacing`). Lo que se dibuja y lo que se reconoce son los mismos puntos; el final se lleva al punto real (ya no quedan anillos abiertos por el retraso). Sigue en GPU y sin allocations en Update. Tres niveles (suave, medio, fuerte); por defecto medio hasta que Tamara elija. En VR no cambia nada.
- **KI-020, partición arbitrada barata:** solo se re-particiona si algún trazo del sigilo tiene el centro fuera de la zona del sigilo (`SealParser.HasStrayInk`) y solo sobre los trazos del sigilo (`SealParser.RepartitionSigil`). Sigue apagada hasta medirla.
- Banco: menús `Run Recognition Bench (suavizado mouse)` y `(arbitrada)`, corridas de ≤ 3 min.
- Tests EditMode: 7 en `PlanTests` (spin-up, aguja, remolino), `MouseStrokeSmootherTests` (6) y `HasStrayInk_OnlyWhenASigilStrokeSitsOutsideTheSigilZone`.
- Verificado: (lo completa la tanda del coordinador: compilación, EditMode, smoke, banco). Docs: KNOWN_ISSUES (KI-020, KI-023), REFERENCE, HARNESS, GAME_DESIGN.

## 2026-12-07 — MODELOS (PC2): el Brushbuddy camina como oruga, respira y te mira (KI-160)

- Decidido con Tamara: caminar como oruga (opción A), quieto con vida y mirarte; las reacciones quedan para después. `BrushbuddyMotion` (curvas puras, `BrushbuddyMotionTests`) y `BrushbuddyRig`: una joroba que viaja de la cola a la cabeza con un serpenteo más chico; quieto respira, mira alrededor cada ~3 s y levanta la cabeza de golpe cuando el jugador lo mira; gira cabeza y cuello hacia su cara (también arriba y abajo); mirado a menos de 2,5 m mueve la cola y da un saltito visual (el cuerpo físico no se despega). El signo del cabeceo quedó en una constante (`BrushbuddyRig.UpSign`).
- `Brushbuddy`: expone `PlayerLooking` y mide los pies del jugador con un rayo (la raíz es el centro de la cápsula: el smoke de la tanda 1 dio −0,98 m). Capturas: `Capturas/brushbuddy_*.png`.

## 2026-12-07 — Manos (PC2): Tab sobre un lienzo grande del piso ya deja dibujar

- La vista completa recorta la distancia de la cámara a 3,8 m como máximo (`SurfaceFocus.MaxCanvasDistance`, dentro del alcance de dibujo de 5 m) y se acerca si hay un techo o una mesa en el medio. Tests `SurfaceFocusTests`.

## 2026-12-07 — Manos (PC2): en red, los demás ven las manitos de VR

- En red, los demás ven las manitos de VR (muñeca y dedos, 20 Hz, 20 bytes por mano): `NetHandPose` en `NetPlayer`, `VrRemoteHands` en el avatar remoto, cierre medido con `VrGripPose.MeasuredCurl`. En PC se manda `Valid = 0` y se siguen viendo las esferas. Tests `NetHandsTests`.

## 2026-12-07 — Manos (PC2): manitos flotantes en VR (KI-186) y pinza del lápiz en PC

- Manitos flotantes en VR (KI-186): solo las manos con puño de manga; se acabaron la muñeca retorcida y el brazo estirado. En PC siguen los brazos. `VrFloatingHands` (nuevo, tests `VrFloatingHandsTests`); `FPS_Arms_VR.fbx` con Read/Write para recortar la malla en la build. Capturas: `Capturas/manos/KI186_manitos_*.png`.
- PC (KI-163, con agarre): con pluma, lápiz o pincel la mano va en pinza para escribir (punto de agarre entre las yemas del pulgar y el índice).

## 2026-12-07 — INFORMACIÓN (PC2): la lámpara de la luz del Archivo queda prendida para siempre

- Pedido de Tamara: `LightCatchLamp` ya no se apaga a los 45 s. Al prenderla con la luz deja una marca en el progreso (`DiscoveryState.Mark`, `descubrimientos.json` versión 3 con `"marks"`; las partidas viejas cargan igual) y arranca prendida en las partidas siguientes. «Reiniciar progreso» la apaga. Sin cambio de escena. Test `LampProgressTests`.

## 2026-12-07 — FÍSICAS (PC2): rampa de troncos en el taller de piedra y fogata que arde (KI-203)

- Rampa de troncos (`RollingFeeder`): cada 7 s baja un tronco y un muro de tierra lo frena o desvía. Fogata (`Campfire`): la leña del pozo del campo de fuego prende, se aviva con viento y se apaga con agua; arriba, una columna de aire caliente levanta farolitos de papel y plumas. Constructor `MapToys`. Tests `RollingFeederMathTests` y `CampfireMathTests`, y 2 chequeos de smoke. Necesita Build.

## 2026-12-07 — FÍSICAS (PC2): puente colgante sobre el arroyo (KI-205)

- `RopeBridge` (nuevo) arma en Play una fila de tablas con `ConfigurableJoint` entre dos anclajes: se hamaca con viento, agua o lo que cae, una carga pesada lo corta y el reinicio del mundo lo rearma. Por encima del tope de eslabones (`RopeMath`: 120 PC / 60 Quest), las tablas quedan fijas. El constructor `MapRopes` lo pone sobre el arroyo de la cascada con postes y escalones. Tests `RopeMathTests` y chequeo de smoke. Necesita Build.
- Arreglos tras la tanda 2A: las juntas del puente van a media cuerda de cada tramo (antes la cadena quedaba tirante y caía 0,88 m) y cortan a 4500 N (con 6000 no se cortaba en el smoke); la fogata calienta con la escala de tick de MagicWorld y el smoke la prende cargando calor por tiempo.

## 2026-12-07 — INFORMACIÓN (PC2): resplandor dorado de lo que hay que tocar en la torre-tutorial (E7, estilo A)

- `World/InteractHint` (se engancha solo a la `TowerTutorial` al cargar la escena; no necesita Build): con el tutorial activo, en el piso del jugador late un contorno de tinta dorada sobre lo del paso actual. Piso 1: pluma y tintero → Tomo II → caballete de la tierra y papeles de calcar. Planta baja: caballete del viento y piedra de la puerta. Piso 2: cajas de la pila y ejercicios opcionales. Cada objeto se apaga al usarlo (agarrar, cargar, leer, mover, cumplir, abrir) y, cumplido el paso, brilla el siguiente.
- Reglas en datos y lógica pura (`InteractHintRules`: tabla piso → pasos, latido, ancho según tamaño), un solo pulso compartido sin allocations, reusa `OutlineHighlight`. Tests `InteractHintRulesTests` (6) y un chequeo en `HarnessPlaySmoke`. Estilo A elegido por Tamara. Docs: INFORMACION_PLAN §E7.

## 2026-12-07 — VR (PC2): giro en el lugar, sin saltitos, aparición segura, salto de 1 m, techo con colisión y atriles a 1,3 m (KI-188, 189, 190, 192, 194, 198)

- KI-188: la vista sigue la altura del cuerpo suavizada (`VrHeadHeight.SmoothBodyY`, ~0,25 s, a lo sumo 35 cm de retraso; un teletransporte se copia). La subida de escalones en VR frena al acercarse a la cima y ya no sigue de largo (`VrHeadHeight.StepClimbSpeed`, en `PlayerMovement.TryStepUp` y `TryStep`).
- KI-189: el giro por pasos gira al jugador sobre su pivote y corre el XR Origin para que la cabeza no se mueva (`VrRigMath.TurnInPlaceRigShift`, `PlayerLook.TurnInPlace`). Ya no se mueve la cápsula, así que no salta ni atraviesa paredes; se quitó `LiftAboveGround`.
- KI-190: recentrado sin aviso detectado por el salto de la pose local del visor (`VrRigMath.IsTrackingJump`, en `PlayerSpawn.LateUpdate`); vigilancia de 4 s de la terraza al empezar el tutorial, que lo vuelve a poner si se cae del balcón y deja el diagnóstico en el log (`SpawnRules.FellFromSpawn`, `PlayerSpawn.GuardTerrace`); en VR «Jugar» pregunta siempre por el tutorial (`MainMenu.EnterSandbox`).
- KI-192: salto de ~1 m (+20 %): `PlayerMovement.JumpHeight` y `JumpSpeed` en vez del campo `jumpForce`.
- KI-194: `TowerBuilder.BuildRoof` le pone `MeshCollider` al techo (necesita Build).
- KI-198 (con la sesión de atriles): los papeles parados ofrecidos de los mini tutoriales suben a 1,3 m (`MinUprightCanvasHeight` 1,25) y la puntería explícita se recalculó para el mismo blanco (dispersar, aplastar, región y luz).
- KI-201 (con la sesión de atriles, aprobado por Tamara): los nichos de movimiento y de forma del Archivo se intercambian girando alrededor del centro (movimiento −195°, forma −181°); `TutorialChallenges` gira `CanvasAt`, `StandAt`, `Aim` y `ArchiveCrushBlockAt` de esos desafíos con la misma rotación en XZ (la altura no cambia).
- Tests EditMode: `SmoothBodyY_SoftensSteps_ButNeverLagsFarOrOnTeleports`, `StepClimb_ArrivesWithoutOvershoot`, `TurnInPlace_KeepsTheHead_AndNeverMovesTheBody`, `TrackingJump_IsARecenter_NotARealHeadMove`, `FellFromSpawn_OnlyWhenFeetDropWellBelowTheTerraceFloor`, `Jump_ReachesOneMeter_TwentyPercentHigherThanBefore` (nuevo `PlayerJumpTests`). Smoke (`HarnessVrTower`): giros con la cabeza a 80 cm del cuerpo y techo con colisión.
- Docs: KNOWN_ISSUES (KI-188, 189, 190, 192, 194), GAME_DESIGN (altura de VR fijada una vez, KI-171, giro en el lugar y salto de 1 m).

## 2026-12-07 — Agarre (PC2): agarrar de la mesa en VR y contorno de lo que se puede agarrar

- **VR, lo chico apoyado en la mesa:** con el rayo de lejos rozando una hoja, una pluma o un frasco, el rayo pegaba en la mesa de al lado y no había nada que agarrar. Ahora, si lo primero que toca el rayo no se agarra, busca lo agarrable en un cono de 4° alrededor de ese punto (radio de 5 a 18 cm según la distancia) y el rayo de esa mano apunta al centro del objeto. Gana el de menor ángulo, y lo ya elegido se mantiene para que no parpadee entre dos frascos (`VrAimAssist`). Si el rayo ya toca algo agarrable, o no toca nada, no cambia. La mesa nunca gana: no es agarrable.
- **VR, agarre de cerca:** el radio pasa de 10 a 12 cm (y el que se mantiene con el Agarre apretado, de 16 a 18 cm). Con las hojas planas sobre la mesa, el mando quedaba justo afuera. Sigue ganando lo más cercano a la palma.
- **Contorno de lo apuntado (PC y VR):** lo que se apunta y se puede agarrar o usar (con la retícula en PC; con el rayo o la mano en VR) lleva un contorno crema (blanco cálido) con un latido sutil. Es el mismo lenguaje que el resplandor del tutorial (estilo A de INFORMACIÓN), pero en otro color: el dorado es «lo que sigue en el tutorial» y el crema es «lo que estás apuntando», acordado con INFORMACIÓN (`AimOutline`, `AimOutlineMath`, `PlayerInteractor.AimOutlined`). `AimOutline.Current` dice qué se apunta, para que InteractHint apague su dorado ahí y no se vea un borde doble. Tiene cáscaras propias (no toca el contorno de libros y herramientas ni el del tutorial) que se reciclan de un pool. No se muestra en vista completa, leyendo, ni sobre lo que ya se lleva.
- Tests EditMode `VrAimAssistTests` y `AimOutlineMathTests`. Chequeos de smoke: «VR mandos: lo chico apoyado en la mesa se agarra de cerca y de lejos» (`HarnessNearGrab.RunTable`, copia los objetos reales sobre una mesa) y «contorno de lo apuntado».
- Docs: GAME_DESIGN (agarrar de cerca, ayuda de puntería y contorno).

## 2026-12-07 — Agarre (PC2): agarre de cerca con mandos, lápiz para escribir, soltar sin disparo y hojas en la mano en PC (matriz de agarre)

- **VR mandos, agarre de cerca:** con el mando encima de un objeto, el rayo (a 90° del mando) no encontraba ninguno de los 11 objetos de la matriz. `Player/VrNearGrab` + `PlayerInteractor.FindVrNear`: si hay algo agarrable a menos de 10 cm del mando libre, el rayo de esa mano apunta ahí y el Agarre lo toma por el camino de siempre. Sin nada cerca, el rayo agarra a distancia. Con el grip apretado se mantiene el objeto elegido hasta 16 cm. Con manos rastreadas sigue `VrHandInput` (KI-172).
- **Lápiz en pose de escritura (KI-163):** pluma, lápiz y pincel iban casi horizontales (18° bajo la mirada) y tomados por el medio, como un cigarrillo. `Player/PenGripMath` + `PhysicalTool.PlaceInHand`: en PC la punta baja 50° y va 15° hacia el centro; en VR baja 35° respecto del rayo, como una lapicera en el puño, y el rayo de esa mano sale por la punta. En los dos, la herramienta se toma a 3,5 cm de la punta. Cambiar de mano o sacarla del slot respeta la pose. Falta la pinza de la mano en `VrArmsRig` (MANOS).
- **Soltar sin que salga disparada:** al soltar desde la mano principal, `PhysicalTool.OnDrop` prende el collider adentro de la cápsula del jugador y la depenetración la empujaba. `HeldBodySafety.ReleaseGrace` (lo llama `DropMain` después de `OnDrop`): sin choque con el jugador hasta que se separa del cuerpo (como máximo 2 s), sin volverla trigger. Chequeo de smoke «soltar la herramienta: no sale disparada desde la cápsula» (`HarnessToolDrop`: velocidad de costado sin y con la protección). La corrida 2 de la matriz lo confirma en el juego.
- **PC: hojas y libretas en la mano (decisión de Tamara):** antes flotaban delante de la cara (las arrastraba el movedor) y Tab las fijaba a la pantalla. Ahora van en la mano libre, como en VR (`PcHeldMath`, `PlayerInteractor.PcFreeHold`). Mientras se mantiene **Tab** pasan a la posición de dibujo delante de la cara, y al soltar Tab vuelven a la mano (`PlayerInputReader.IsFocusHeld`, `ApplyHeldFocus`). Vale también para los lienzos grandes que se arrastran. Para paredes y el mapa, Tab sigue alternando la vista completa. Controles actualizados en GAME_DESIGN, GrimoireTexts y las pistas de la HUD. Test `PcHeldMathTests` y chequeo de smoke «PC: cuaderno en la mano; Tab mantenida lo pone a dibujar y al soltarla vuelve».
- Tests EditMode `VrNearGrabTests`, `PenGripMathTests`, `HeldBodySafetyTests` y `PcHeldMathTests`. Smoke: «VR mandos: agarre de cerca con la mano encima del objeto» (`HarnessNearGrab`, escena de física aparte con copias de herramientas, hojas y cajas reales) y «PC: lapiz en pose de escritura».

## 2026-12-07 — INFORMACIÓN (PC2): sellos en los libros y grimorio a velocidad pareja (KI-208, KI-209)

- **KI-208:** las páginas de hechizos y de caminos de los libros muestran el sello (`ReaderPage.Strokes`, `BookSealMath`); lector y libro 3D de VR. Tildes en 7 nombres de glifos (`Data/Lore/glifos.json`).
- **KI-209:** el trazo animado del grimorio va a velocidad fija (0,3 m/s) en vez de durar 2,5 s por glifo, y no suaviza los trazos de pocos puntos (les deformaba las esquinas). Cambio quirúrgico en `Grimoire.cs` (3 líneas): el rework del grimorio va aparte.
- Docs: KNOWN_ISSUES (KI-208, KI-209).

## 2026-12-07 — Archivo (PC2): portal en el centro, sin pórtico de tiendas, tutoriales lejos de la salida al bazar y campo de fuego más lejos (KI-199, KI-200, KI-201, KI-202)

- KI-199: sale el pórtico «TIENDAS» del camino sur (`MapRestocker.BazaarGate`); la flecha «Tiendas» del poste del Archivo se queda. El smoke del bazar sur ahora pide que el pórtico no esté.
- KI-200: sale la mesa del centro del Archivo y el portal pasa ahí, mirando a la entrada norte; el tintero y los papeles van a una mesa de escribir al noroeste. Se ajustó el chequeo del smoke del portal del Archivo.
- KI-201: los nichos de tutoriales de movimiento y de forma pasan de la salida sur al bazar al norte de la rotonda (movimiento a 50°, forma a 115°), fuera de los pasillos y del paso del camino del viento. El cartel de movimiento pasa a 63,5° y el poste de flechas al sureste del centro (`Signposts`). Los datos de los tutoriales (`TutorialChallenges`) los rotó `vr-altura-torre`.
- KI-202: el campo de fuego se aleja 4 m del Archivo, a (-22,5, -47,5); la calle del bazar arranca en su borde nuevo. Tests `StructureSitesPinTests` y `ValleyShapeTests` actualizados.
- Necesita Build. Docs: `KNOWN_ISSUES` (KI-199, KI-200, KI-201, KI-202).

## 2026-12-07 — Mapa (PC2): paso libre en la cascada, fogata fuera del lienzo y atriles nuevos para dibujar parado (KI-196, KI-197, KI-198)

- KI-196: las zonas de práctica no se arman a menos de 11 m del arroyo o de la cascada (`CanvasDesigns.Practice.IsFirm`); `Lake3` sale de la entrada de la cascada.
- KI-197: la fogata del campo de fuego pasa al fondo del claro (z −2,0); ya no tapa el lienzo de `fire.embers` ni el lugar donde se para quien dibuja.
- KI-198: caballete nuevo para los papeles parados de los tutoriales (`MapTutorialStations.Support` y `Easel`): marco abierto, repisa, parantes con pie y colisión solo en los parantes. La altura (1,30 m al centro del papel) la fija `vr-altura-torre` en `TutorialChallenges` (tanda «altura»); Tamara elige el modelo con las capturas de antes y después.
- Necesita Build. Docs: `KNOWN_ISSUES` (KI-196, KI-197, KI-198).
## 2026-12-07 — Build de Quest con la tanda 1 de PC2 (`b5803ddd`), sin publicar

- Compilado en la PC1: 1021 tests EditMode y Play smoke en verde; build `PASS` con 0 errores, APK de 94,8 MB en `Builds/Quest/`. No se subió a Meta ALPHA ni se probó en el visor.

## 2026-12-07 — Render (PC2): sin magenta en Quest para primitivas sin material (KI-178, segunda parte)

- `RuntimeMaterials.SharedLit`: un URP/Lit blanco compartido (se tiñe con `MaterialPropertyBlock`) como plan B cuando el dueño no pasa material. Lo usan `DebrisPool` (escombros), `Grimoire.Primitive`, `GrimoireButton.Piece` y `LabWindVisual.Primitive`, que antes dejaban el material por defecto de `CreatePrimitive` (magenta en la build).
- Auditoría final: todos los `Shader.Find` (también los que usan una constante, como `OutlineHighlight`, `SealGlowDirector` y el logo del menú) apuntan a shaders que entran en la build; los `new Material(...)` restantes copian materiales serializados o esos mismos shaders. Queda solo el plan B `Shader.Find("Standard")` de `DuelArena.cs:133` (si faltara URP/Lit), inofensivo.
- Smoke más estricto: «escena: ningún renderer con un material que salga magenta en la build» (antes era solo un aviso en el log) y «escombros sin material: plan B URP». La auditoría (`HarnessRuntimeMaterials.ShaderFindRisks`) ahora también resuelve `Shader.Find(Constante)`.

## 2026-12-07 — FÍSICAS (PC2): cascada que cae al agua, vista bajo el agua y el atril que volaba (KI-183)

- **Cascada (Tamara: «lo que quede mejor, podemos regenerar mundo»):** la cinta ya no corría plana a 0,56 m sobre el agua para terminar en seco: ahora cae a un pozo cavado al pie (`ValleyShape.FallFoot`, `WaterfallRibbonY`) y el río sale de ahí. Lo usan `MapDetails.BuildWaterfall` y la tira del mapa de la torre. **Necesita `MapBuilder.Build()`** para verse en la escena. Test `ValleyShapeTests.WaterfallFallsIntoWater_PoolAtTheFoot`; smoke «cascada» (avisa sin fallar mientras la escena traiga la cascada vieja).
- **Bajo el agua (Tamara eligió «todo el set», `Docs/AGUA_BAJO_AGUA_PROPUESTA.md`):** `UnderwaterView` (nuevo, se arma solo) al sumergir la vista funde en 0,3 s niebla azul más cerrada con la profundidad, muestra la cara de abajo de la superficie (`WaterUnderside.shader`), suelta burbujas y apaga los agudos del sonido (`AudioLowPassFilter`); al salir devuelve todo como estaba. En PC, el tinte de pantalla suma cáusticas y vaivén (`UnderwaterTint.shader`). Cuentas puras en `UnderwaterMath` (+5 tests); menos burbujas y niebla más corta en Quest. Smoke «bajo el agua».
- **KI-183:** el chorro de agua ya no empuja al papel ni al atril que lo lanzan, y el agua apenas corre los muebles pesados y no los levanta (`MagicField`, `ElementPhysicsMath.WaterMassScale`). Test EditMode y smoke del atril del campo.
- Docs: `KNOWN_ISSUES` (KI-183), `FISICAS_PLAN`, `AGUA_BAJO_AGUA_PROPUESTA`.

## 2026-12-07 — Manos (PC2): mano izquierda, modelo con hand tracking, agarrar, pintar y moverse sin mandos (KI-172, KI-174, KI-177, KI-179)

- **KI-172:** la pose de mano cerrada se hornea en el Editor (`VrGripBaker` → `VrGripBakeData.cs`, `VrGripBake`) en vez de `clip.SampleAnimation`, que en la build fallaba sin Animator: una palma quedaba girada respecto de la otra y los dedos no cerraban. Commit 41c71021 (el gesto «soltar un ave» y el botón «Soltar flotando» van aparte, cuando entre `ReleaseFloating` de vr-agarre). Con manos rastreadas se ven los brazos del juego con los dedos copiando a los reales (`VrArmsRig.FollowHand`, `VrGripPose.Retarget`). Agarre cercano: la palma junto a algo agarrable apunta el rayo ahí (`VrHandInput`).
- **KI-179 (esquema aprobado por Tamara):** agarrar = cerrar la mano (el pellizco ya no agarra); «soltar un ave» (palma arriba, abrir subiendo suave) = dejar flotando, con botón «Soltar flotando» de respaldo en la muñeca (`VrHandButtons`); pellizco = usar (mano principal); cambiar de herramienta desde la barra de la muñeca o el cinturón. Cartel «Controles con las manos» nuevo, se abre solo la primera vez (`VrControlsPanel`).
- **KI-177:** el índice pinta siempre con tinta común; las de clase se cargan mojándolo (`VrFingerInk`).
- **KI-174 (moverse):** mano libre: pellizco en el aire y arrastrar = caminar; señalar + pulgar al costado del mayor = teletransporte (`VrHandTeleport`, nuevo; no toca `PlayerMovement`). Girar: pellizco del mayor de la mano principal.
- Tests EditMode: `VrGripBakeTests` (horneado al día, las dos manos cierran, dedos que apuntan como los reales) y señalar/toque en `HandGestureTests`. Smoke `HarnessVrHands`: joystick de aire, giro, señalar y arco de teletransporte (piso libre, ocupado y pared).
- Docs: `GAME_DESIGN` (manos sin mandos), `KNOWN_ISSUES`.

## 2026-12-07 — VR (PC2): los libros se abren en la mano como libro 3D

- Pedido de Tamara, con la propuesta aprobada: en VR, agarrar un libro de la biblioteca (Agarre o cerrar la mano) lo abre **en esa mano** como modelo 3D: tapas del color del libro, lomo y hojas en V. El libro del atril se oculta y vuelve al soltar. A la izquierda va el glifo trazado, la portada o el título; a la derecha el texto de las mismas páginas del lector de PC, en TMP, partido en más hojas si no entra.
- Pasar hoja: stick derecho (o el de la mano que lo sostiene), tocar la esquina de abajo con el dedo de la otra mano, o pellizcarla y arrastrarla al otro lado (la hoja gira sobre el lomo). «Aprender este conocimiento» se toca o se aprieta con rayo + Gatillo. A / X de esa mano, o el botón «Ver en panel», lo pasa al lector de siempre en la misma página. Opción en el grimorio (Opciones → Libros: en la mano / en panel). En PC no cambia nada.
- Archivos: `Player/VrHeldBook` (nuevo), `Player/HeldBookMath` (+11 tests EditMode), `LibraryBook.Press`, `PlayerSettings.VrBooksInHand`, una fila en las opciones del grimorio, `PlayerInputReader.VrPrimaryClaimedLeft/Right` (A / X no saltan ni deshacen mientras se lee), `PlayerLook` (no gira mientras se lee), `BookReaderUI.Dictionary`. Materiales de `RuntimeMaterials` (KI-178). Sin allocations por cuadro: los textos y la paginación se arman al abrir.
- Letra medida: las mayúsculas del cuerpo ocupan ≥ 0,5° a 40 cm (chequeo del smoke `HarnessHeldBook`: agarrar abre el libro, pasar la hoja cambia el texto, aprender y «Ver en panel»). Capturas en `Docs/Capturas/libro_vr/`. Docs: `GAME_DESIGN` (controles VR). **No necesita Build en PC1.** Sin probar en el visor.

## 2026-12-07 — AMBIENTE (PC2): estandartes y banderines que flamean (necesita Build)

- Decisión de Tamara (opción B): las telas que estaban fundidas en la malla estática de cada estructura ahora son objetos aparte, no estáticos, con el pivote en su borde de arriba y `World/Ambient/AmbientCloth`. `Editor/Map/MapCloth` las encola y las crea después de colocar la estructura: estandartes del Archivo (`ArcBanner`, 4), de la puerta de la torre (`TowerBuilder.Banner`, 2) y de los campos (`MapBeacons.Banner`: tela y `Glow` con el mismo pivote). Los banderines de la torre (`Pennant_i`) ya eran objetos sueltos: suman la marca y siguen con su bisagra.
- `StylizedLit.shader`: `ApplyClothOS` ondula la tela en espacio objeto según la distancia al pivote (ondas que bajan por la tela y empuje viento abajo en las ráfagas), en todos los pases. Sin keywords nuevas: `_ClothFlutter = 0` salvo en los clones que `AmbientWind` pone a lo marcado.
- Quedan quietos: los toldos del bazar, que son parte de los modelos `SM_Tienda`, y el del laboratorio, que está en rework.
- Smoke «ambiente vivo»: si hay telas marcadas, todas tienen el material que flamea.

## 2026-12-07 — AMBIENTE (PC2): luciérnagas tenues en la orilla del lago (etapa 3)

- `AmbientMotes`: capa de luciérnagas verdosas que titilan (se prenden y apagan tres veces en su vida), siempre encendidas pero tenues, a 1 m del suelo en el punto de la orilla del lago más cercano al jugador (`AmbientWindMath.LakeShorePoint`). Se ven a menos de 14 m de la orilla y se apagan a los 26 m. Reparto del tope: polen 47 %, pétalos 22 %, plumas 6 %, polvo 14 %, luciérnagas 11 %. Sin niebla ni nada más en el lago (decisión de Tamara).
- `AmbientWind.ViewerOverride`: punto de vista forzado para que las capturas del harness vean el ambiente de una zona sin mover al jugador.
- Smoke: pide 5 capas. Tests: orilla del lago y reparto entre 5 capas para todos los topes.

## 2026-12-07 — AMBIENTE (PC2): papeles que flotan en el Archivo y el bazar, libros alrededor de la torre y polvo en la luz (etapa 2)

- `World/Ambient/AmbientFloaters`: 3 hojas de papel bajo la pérgola del Archivo y 2 entre los puestos del bazar que giran despacio y se corren con las ráfagas, y 3 libros que orbitan la torre a 6-10,5 m de altura. Son decorado (sin Rigidbody ni collider), con el efecto de «dejado flotando» (`FloatVisual`, de la sesión de agarre) y el mismo vaivén que `PinnedBody`. Se ocultan lejos del jugador (papeles a 40 m del Archivo, libros a 70 m de la torre).
- `World/Ambient/AmbientMeshes`: mallas de la hoja curvada con renglones y del libro cerrado, con color por vértice para `StylizedLit` y la normal suavizada del contorno de tinta.
- `AmbientMotes`: capa nueva de polvo dorado en la luz, bajo la pérgola del Archivo y en la puerta de la torre (la caja de emisión va a la zona más cercana). Reparto del tope: polen 52 %, pétalos 25 %, plumas 7 %, polvo 16 %.
- Smoke «ambiente vivo»: ahora pide 4 capas, 3-5 papeles y 2-4 libros sin física y con `FloatVisual`. Tests de las mallas en `AmbientWindMathTests`.
- Pendiente: estandartes, banderines y toldos que flamean. Están fundidos en la malla estática de cada estructura, así que no se pueden mover en runtime: necesitan separarse en el Build o un vaivén de tela en el shader.

## 2026-12-07 — AMBIENTE (PC2): viento natural, pasto y copas que se mecen, polen y pétalos en la pradera (etapa 1)

- Pedido de Tamara («darle vida al entorno»), propuesta aprobada: pradera, Archivo y bazar, torre y luciérnagas del lago, intensidad media. Esta etapa: viento base y pradera.
- `World/Ambient/AmbientWind`: viento solo visual (no toca `MagicField` ni la física de los hechizos). Dirección que deambula ±25° + ráfagas cada 8-20 s. Publica `_AmbientWind` y una grilla de alturas del suelo (`_AmbientGroundTex`, 192×192 half, de `ValleyShape.Height`). Se arma solo al cargar una escena con pasto o árboles (sin `MapBuilder.Build`): clona en runtime el material del pasto y el de las copas con `_WindSway` prendido.
- `StylizedLit.shader`: vaivén por vértice (`ApplyAmbientSway`) en ForwardLit, DepthNormals, InkOutline y un DepthOnly propio (antes UsePass de URP Lit), para que el contorno y las normales sigan a la malla. Sin keywords nuevas: un `if` uniforme con `_WindSway = 0` en todos los materiales salvo los clones. Las sombras quedan quietas (centímetros).
- `World/Ambient/AmbientMotes`: polen/motas doradas al sol alrededor del jugador (se apaga fuera de la pradera y dentro de la torre) y pétalos y alguna plumita que trae cada ráfaga. Tope de partículas de ambiente por calidad: Alta 300, Media 150, Baja 100, VR 90 (`AmbientWindMath.ParticleCap`). Las hojas de `AmbientLeaves` siguen ahora la dirección y la fuerza del viento natural y salen con cada ráfaga.
- Tests: `AmbientWindMathTests`. Smoke: «ambiente vivo» (`HarnessAmbientCheck`: viento, grilla, vaivén, 3 capas y tope, también el de VR forzado). Capturas en `Logs/ambiente/` (antes, después en editor y en Play).

## 2026-12-07 — MODELOS (PC2): el Brushbuddy ya no desaparece (KI-160)

- Tamara: «a veces desaparece», al alejarse y de golpe. Lejos ahora corre hasta 5,2 m/s (antes 2,4: el jugador camina a 4,2 en PC y 2,6 en VR, y siempre lo dejaba atrás) y reaparece desde 18 m (antes 25). Reaparece también si queda en otro piso de la torre (más de 2,5 m de altura), si pasa 6 s en el aire o si cae 8 m bajo el jugador (antes, en el aire, se perdía para siempre).
- Reaparece detrás del jugador solo si hay piso a la altura de sus pies y ninguna pared en el medio; si no, a los lados o más cerca (`BrushbuddyBrain.RespawnCandidate`). Sus mallas tienen `updateWhenOffscreen` (la caja de culling del FBX no seguía a los huesos movidos por código).
- Tests `BrushbuddyBrainTests` (velocidad lejos, otro piso, en el aire, candidatos) y chequeo del smoke «Brushbuddy (KI-160)». No necesita Build.

## 2026-12-07 — VR (PC2): el cuerpo no empuja lienzos ni atriles al dibujar (KI-193)

- `Player/PlayerPassThrough` (lo monta `PlayerInteractor.InitVr`; en PC no corre): cada 0,2 s, los lienzos (`PhysicalCanvas`) y atriles (`CanvasEasel`) a menos de 3 m dejan de chocar con los colliders del jugador. Se puede pegar la mano y la pluma al lienzo sin correrlo. Siguen chocando con el mundo y reaccionando a la magia y el viento.
- Smoke: `HarnessPassThrough` (escena de física aparte: el jugador camina contra una hoja del piso y un atril real; mide sin y con la protección. Sin protección la hoja se corre 20 a 26 cm y el atril frena al jugador (avanza 1,43 de 2,52 m); con protección no se mueve nada y el jugador pasa. El chequeo falla si la medición sin protección deja de mostrar el bug).

## 2026-12-07 — Reconocimiento (PC2): sync con la referencia (float), partición arbitrada y medición para Quest

- **Referencia al día** (`73606bf` → `4487ec5`, PRs #110 a #112): el parser y el modelo no cambiaron. `signs/06-float.json` pasa de `levitation` a `float`: aplicado, con `Manifestations.Float` dentro de la familia de levitation en `PlanResolver` y en la gravedad de `SpellCompiler`, así el float **se comporta igual que antes** (test `Float_ManifestacionPropia_SigueSosteniendo`). Lo nuevo del plan (verbos R-24..R-28, huella R-29, rocío R-33, formas R-34..R-43, R-21 de #112) queda propuesto en REFERENCE, sin portar: es rediseño.
- **KI-020: partición «arbitrada»** (`PartitionMode.Arbitrate`, apagada): lee con los dos agrupados y se queda con la partición solo si es válida y la simple no, o si las dos son válidas con el mismo sigilo. Banco (432 sellos, completos y entre paréntesis solo el sigilo): `referencia` (lo que corre hoy en PC) **334 (368)**, `referencia+arbitrada` **344 (368)**: gana 10 «signo pegado» y conserva los 5 sigilos grandes, sin perder nada; pero la lectura pasa de **148 a 632 ms** (peor caso 2,7 s) en el hilo principal. **Queda apagada** hasta abaratarla. La línea base sin nada encendido es 257 (282).
- **Segunda opinión en Quest:** `SealReader` acepta `-recon-segunda on|off` y `-recon-medir` por línea de comandos o en `recon-args.txt` (carpeta de datos del juego), y en los builds de desarrollo escribe el tiempo de cada lectura. Pasos para Tamara en [QUEST_RECONOCIMIENTO](QUEST_RECONOCIMIENTO.md). Sin argumentos, el juego lee igual que antes.
- Verificado: compila limpio, EditMode 1018/1018 (y 1024/1024 en la corrida de las 18:28, ya con `recon-args.txt`). Smoke con 3 FAIL de chequeos nuevos de otras sesiones (menú KI-167, chorro KI-183, bajo el agua), ajenos a este cambio. Docs: REFERENCE, GLYPHS, KNOWN_ISSUES (KI-020, KI-042), HARNESS.

## 2026-12-07 — Mapa (PC2): fuera los atriles y cuadros que no aportan, tiendas sin objetos enterrados y sin pinceles sueltos (KI-180, KI-185, KI-182)

- Inventario de atriles, caballetes, lienzos fijos y carteles de la escena; Tamara aprobó tres cambios. Escena regenerada y verificada en la PC2 (capturas `Logs/ki180/post_*.png`) pero **sin commitear**: el smoke tenía 3 chequeos ajenos en rojo (menú KI-167, KI-183, bajo el agua).
- Fuera el tablero con papel de la pared exterior de la torre, que venía de los testeos (`MapDetails.Papers` borra `WallPaper` y `PaperBoard`).
- El papel plantilla `PaperCanvas` deja de flotar a 2 m en el taller del bazar: queda acostado en el piso junto a la mesa de herramientas (`MapBuilder.RelocateGameplay`).
- Fuera el atril vacío (sin libro) del centro del Archivo (`MapStructures.ArcCenter`).
- `HarnessCanvasMatrix`: `WallPaper` sale de la lista de lienzos fijos. Las zonas de práctica y el caballete gigante quedan como están.
- **KI-185:** las peanas de los sellos XL/XXL y la placa de presión estaban enterradas en la pendiente del bazar; ahora se apoyan sobre el terreno de su propio lugar (`MapRestocker.GroundUnder`, `MapContraptions.OnGround`).
- **KI-182:** los dos pinceles que flotaban entre la torre y el Archivo (clones de la mesa del entrenamiento viejo) se borran: la limpieza de `TowerProps` ahora incluye lápiz, pincel plano y brocha.

## 2026-12-07 — MODELOS (PC2): el espejo WHA va a la planta baja de la torre (KI-181)

- Decisión de Tamara: planta baja, junto a la puerta y mirando a quien entra. `TowerProps.Build` llama a `WhaMirror.PlaceInTower`: 292°, a 3,9 m del eje, exento y mirando al pasillo de entrada (no tapa el atril ni el cartel de la entrada, a 1,6 m del contrapeso de la puerta). **Necesita Build.**
- Smoke: si la escena tiene el espejo de la torre, revisa que tenga luna con reflejo y colisión. Verificado con una vista previa en Play: `Capturas/espejo_torre_entrada.png` y `espejo_torre_frente.png`; compila limpio, EditMode 1020/1020 y el chequeo del espejo en verde.

## 2026-12-07 — Prueba en Quest (PC2): altura de VR, entrada a la torre y atriles (KI-171, KI-168, KI-170)

- **KI-171:** la altura de la cabeza en VR se fija una sola vez al empezar a jugar (pedido de Tamara) y después el movimiento vertical real pasa entero: agacharse de verdad para dibujar ya funciona. `VrHeadHeight` / `PlayerMovement`.
- **KI-168:** `PlayerSpawn` dejaba la cabeza en el punto de aparición moviendo la cápsula lo que la cabeza estaba corrida del centro del área de juego; en el balcón de la terraza la cápsula quedaba sobre el parapeto y caía de la torre. Ahora la cápsula queda en el punto y se corre el XR Origin (`VrRigMath.RigShiftToHead`).
- **KI-170:** papeles parados de los atriles a 1,1–1,15 m (antes 0,6–0,9) con la puntería recalculada; los del piso quedan. **Necesita Build** (lo corre la sesión de atriles).
- Harness: `HarnessVrTower` (smoke con el rig de VR simulado, al final de `HarnessPlaySmoke`) y `PlatformDetector.SimulateVrForHarness` (solo Editor; `InternalsVisibleTo` para `SpellSimulator.Editor`). Tests EditMode de altura, rig y atriles.
- Verificación: compila limpio; EditMode 1020/1020; en el smoke pasan los tres chequeos nuevos (fallan menú KI-167, chorro KI-183 y bajo el agua, de otras sesiones). La puntería de los atriles subidos se mide con `HarnessTutorials` después del Build (antes mezcla el lienzo viejo de la escena con la puntería nueva).

## 2026-12-07 — Tinta guía de los tutoriales más fina y proporcional al papel (KI-184)

- La plantilla de calco tenía un ancho fijo de 10 mm (más que el lápiz del jugador) y en los papeles chicos tapaba la forma. `TutorialTraceRules.GuideWidth`: 0,75 % del lado menor del papel, entre 2,5 y 6,5 mm (más fina que el lápiz de 8 mm). `TutorialPaperGuide.GhostWidth` la usa. Atriles y calcos (0,55 m) quedan en 4,1 mm; caballetes (1 × 1,4 m), en 6,5 mm. Test EditMode y chequeo de smoke nuevos. Capturas `Docs/Capturas/KI-184_*`. Docs: KNOWN_ISSUES (KI-184).

## 2026-12-07 — Soltar con E: toque = cae, mantener = flota, con efecto (PC2)

- Pedido de Tamara (umbral, efecto y reglas de VR elegidos por ella): un toque de **E** suelta lo sostenido (cae); **mantener E 0,4 s** lo deja flotando quieto donde está; mientras se mantiene, un anillo se va completando debajo del objeto. El clic de la rueda sigue dejándolo flotando al instante. `Core/ReleaseHoldMath` (+ tests), `PlayerInteractor.HandleReleasePress`, `PlayerInputReader.IsInteractHeld`.
- VR con mandos: abrir el Agarre ya **no** deja flotando por tener la mano quieta (cae, o se arroja si va rápido). Con el agarre pegado (toque corto), otro toque lo suelta y mantener el Agarre 0,4 s lo deja flotando. API para el gesto de manos de vr-manos: `PlayerInteractor.ReleaseFloating(bool right)`.
- Lo que se deja flotando queda hasta volver a agarrarlo o reiniciar el mundo (antes caía solo al minuto): `PinnedBody` sin vencimiento y limpiado por `MagicWorld.WorldReset`; los lienzos soltados así flotan sin límite. Los genéricos que se llevan en la mano en VR también pueden quedar flotando.
- Efecto `World/FloatVisual` (público, sirve sin Rigidbody: `Attach`/`Detach`): anillo de luz tenue que late debajo, 5 motas doradas que suben y un destello corto al aparecer. Un LineRenderer y 5 esferitas sin collider, sin partículas; materiales de `RuntimeMaterials`. Se quita solo al agarrar, caer, acoplarse a un atril o reiniciar.
- Textos: pistas de la HUD, grimorio (`GrimoireTexts`) y `GAME_DESIGN.md`. Smoke: `HarnessReleaseFloat` (mantener carga, toque suelta, mantener deja flotando con efecto, se vuelve a agarrar, `ReleaseFloating`).

## 2026-12-07 — Tutorialcitos y perillas en VR (PC2): tinta guía debajo, linterna de Coco, perillas con la muñeca (KI-169, KI-175)

- **KI-169, tinta guía:** la plantilla de calco ya no son `LineRenderer` encima del papel (tapaban la tinta del jugador): `TutorialPaperGuide` la pinta en la textura del lienzo, debajo de la tinta, con `DrawingCanvas.SetUnderlay`/`ClearUnderlay`/`HasUnderlay` (se estampa al limpiar, sobrevive a borrar/deshacer, no entra a la sesión ni al reconocimiento). Oscurecida ×0,62 porque el pincel mezcla «gana el más oscuro». Sirve igual para los calcos del piso 1 de la torre. Capturas `Docs/Capturas/KI-169_tinta_guia_antes.png` / `_despues.png` / `_despues_viento.png`.
- **KI-169, farolito:** medido en Play, los 9 atriles lo prenden con el sello calcado; en el visor no se notaba (cubito beige de 10 cm junto al lienzo) y, con la tinta tapada, el sello seguramente no coincidía. Por decisión de Tamara, `MapTutorialStations` pone la linterna de Coco con vidrio HDR (como los faroles de la torre). **Necesita Build en PC1.** Vista previa `KI-169_farolito_coco_previa.png`. El punto del log del visor (-3.5, 1.5, -47.2) es junto a `Book_variants`, sin lienzos cerca (anotado en KI-169).
- **KI-175, perillas:** en VR perillas y selectores se giran con la muñeca (`LabHandDrag.TwistValue`, ~150° todo el rango, la pieza gira hacia el mismo lado que la mano con `VisualSign`); antes había que trasladar la mano (0,28 m teóricos, ~2 m en el visor). PC y deslizador sin cambios; ayuda de VR «girá la muñeca». `LabControl` expone `Kind`, `Movable` y `Value01` para el harness.
- Verificado: compila limpio, EditMode 1018/1018, smoke con mis chequeos nuevos en verde (`CheckTutorialGuideInkAndLamp`, `CheckKnobWristTwist`, piso 1 adaptado a la capa); quedan 3 FAIL de otras sesiones (menú KI-167, chorro KI-183, bajo el agua). Docs: KNOWN_ISSUES (KI-169, KI-175), GAME_DESIGN (control de perillas en VR).


## 2026-12-07 — MODELOS (PC2): espejo de pie WHA con reflejo real (W4, KI-181)

- Decidido con Tamara: reflejo real con ahorro en Quest, solo decorado, en el cuarto de la torre. `World/PlanarMirror` + `MirrorMath` (+ `MirrorMathTests`), shader `Resources/MirrorSurface.shader` y material `Materials/MirrorSurface.mat`. Una cámara por ojo en VR (una en PC) a RenderTexture con plano de recorte oblicuo; solo dibuja de frente, a menos de 4 m y con la luna en vista, con fundido. En VR: 35 % de resolución, sin sombras, sin contorno y lejanía 18 m. Se ve el avatar local; no los brazos de primera persona ni la UI.
- `Editor/Map/WhaMirror.Place`: pie y marco horneados como los props WHA, marco inclinado 5°, luna nueva ovalada con el material del espejo y caja de colisión. **Todavía sin colocar** (falta elegir el lugar exacto con Tamara y regenerar el mapa).
- Smoke: `CheckMirror` (refleja de frente y se apaga de espaldas). Verificado: compila limpio, EditMode 1018/1018, chequeo del espejo en verde. Docs: WHA_MODELOS §2b, MODELOS_PRIORIDADES (W4), KNOWN_ISSUES (KI-181).

## 2026-12-07 — Rendimiento y legibilidad en Quest (PC1)

- Prueba en Quest 3: 48-65 FPS de 72 con la GPU al 97 %; se veía pixelado, con contornos gruesos y zonas quemadas.
- Solo en VR (`GraphicsQuality.Get(nivel, true)`): MSAA 4x y render scale 1,0 (antes 2x y 0,85), sin contorno de pantalla, sin HDR ni post-proceso (se va el bloom y la corrección de color), tinta de las mallas a la mitad, sombras 20 m con 1 cascada.
- Foveated rendering activado (feature de OpenXR en Android, API Legacy, nivel 0,7). PC no cambia.
- Medido en Quest 3: de 58 a 70 FPS de promedio (7 % → 88 % del tiempo a 70 o más), GPU de 95 % a 75 %. La segunda prueba fue más corta (2,5 min contra 6,5). APK instalado por USB; **sin publicar en la Store**.
- Bugs de la misma prueba: KI-167 a KI-175 ([traspaso PC2](handoff_pc2/PRUEBA_QUEST_2026-12-07.md)).

## 2026-12-07 — VR (PC2): el cinturón de herramientas ya no se ve magenta en Quest (KI-178)

- Causa: `VrInventoryBelt` creaba ranuras, frascos y grimorio con `GameObject.CreatePrimitive` y les teñía `renderer.material`. En el Editor esa primitiva trae el `Lit.mat` de URP (solo existe en el Editor); en la build trae el `Default-Material` (shader `Standard`), que URP pinta de magenta. En el Editor nunca se veía.
- Arreglo de raíz: `Rendering/RuntimeMaterials` (`Lit(color)`, `Unlit(color)`, `Primitive(tipo, color)`) clona las plantillas `Resources/Rendering/RuntimeLit.mat` y `RuntimeUnlit.mat` (todo lo de Resources entra en la build con su shader). Reglas puras en `RuntimeMaterialRules` (+6 tests EditMode). El cinturón ya las usa; el agarre de las ranuras no cambió (Tamara no llegó a probarlo).
- Harness: `HarnessRuntimeMaterials`. En el smoke, chequeo estricto «cinturón VR: materiales que URP dibuja en la build» (arma un cinturón suelto y revisa sus renderers) y aviso en el log de otros renderers de la escena que saldrían magenta. Menú *SpellSimulator/Harness/Auditar shaders de runtime* → `Logs/harness-shaders.txt` (`Shader.Find` cuyo shader no está garantizado en la build y, en Play, renderers con el material por defecto).
- Auditoría de hoy: de los `Shader.Find` del código, todos están en la build salvo el plan B `Shader.Find("Standard")` de `DuelArena.cs:133` (solo si falta URP/Lit). Con el mismo riesgo del cinturón, sin tocar porque son de otros frentes: primitivas que quedan con el material por defecto si les llega `null` en `DebrisPool.cs:53` (escombros), `Grimoire.cs:1491`, `GrimoireButton.cs:55` y `LabWindVisual.cs:499`. Arreglo: pasarlas a `RuntimeMaterials`.

## 2026-12-07 — VR (PC2): lienzo en la mano para dibujar en el aire, sin cosas que salen volando (KI-176)

- En VR las hojas y cuadernos ya no se sostienen a distancia con física: van a la mano que los agarra, como una tabla de dibujo (mano en el borde de abajo, la cara que se estaba viendo hacia la cabeza). Los lienzos grandes de atril siguen a distancia. `ObjectMover.PrefersRemote`, `PlayerInteractor.PlaceSheetInHand`, `HeldPoseMath` (+ tests EditMode).
- `HeldBodySafety`: lo pegado a la mano no choca con nada (todos sus colliders pasan a trigger, también los hijos) ni con el jugador; al soltarlo contra el cuerpo no sale disparado (ignora la cápsula hasta separarse, tope 2 s). En PC no cambia nada.
- Harness: `HarnessVrHeld` en el smoke (escena de física aparte: hoja paseada por una caja, el cuerpo y la otra mano, y soltada contra el pecho; mide sin y con la protección).

## 2026-12-07 — FÍSICAS (PC2): masa de agua, medidor para Quest y prueba manual

- **Masa de agua que flota (Plan W c), activada con el sí directo de Tamara.** Con agua y signos de esfera (la «Esfera de agua», `water_orb`), una bola de agua tiembla sobre el centro del sello y gotea. Con levitar o flotar aparece en el punto que se sostiene («esfera o levitar», decisión de Tamara). Al apagarse el hechizo cae y revienta en un charco. Archivos: `Output/Bodies/WaterOrb`, `WaterOrbMath` (+ tests) y `MagicField.HasWaterMass/WaterMassPoint`. Captura `Capturas/fisicas_agua_masa.png`. Falta medirla en Quest (es transparente).
- **Medidor de picos:** al reiniciar el mundo, `PhysicsProbe.LogSummary` escribe una línea `[Fisica] resumen ...` por medición (test). Medición nueva: `ColliderAssign`.
- **Corte repartido en frames (preparado, apagado):** con `Breakable.DeferColliderBake` el collider del hueco se cocina en un job (`Physics.BakeMesh`) y se asigna 1-2 frames después. Además, el primer corte ya no cocina el collider dos veces (antes cocinaba la malla entera y después la cortada).
- **Prueba manual corta para Tamara**, en orden, para PC y Quest, con los pasos de `adb logcat` y qué hacer si `BreakableCut` pasa de ~10 ms: [FISICAS_PRUEBA](FISICAS_PRUEBA.md).
- **Smoke, 3 chequeos nuevos:** la masa de agua flota y el reinicio la borra; el agua apaga lo que arde y suelta vapor; el corte con el collider cocinado en un job. Chorro mirado de nuevo en Play: `Capturas/fisicas_agua_chorro_2026-12-07_{lado,atras}.png`.
- Verificación: compila limpio; EditMode 998/999 (falla `RuntimeMaterialTests`, de otra sesión); en el smoke pasan todos los chequeos de física (los FAIL que quedan son de KI-167, KI-175 y KI-178, de otras sesiones). Sin cambios de escena: **no necesita Build en PC1.**

## 2026-12-07 — Cierre (PC2): escalera de caracol e interior de la torre

- Spec [torre y entorno §2 y §3](Arte/spec_torre_entorno.md): escalera con escalones, baranda y ménsulas; piso de tablones, techos con vigas y marcos de ventana. La rampa anterior queda como colisionador (`TowerRamp_N_Collider`), así que se sube igual. Pilares de 0,127 m de lado (no 0,18). Captura: `Capturas/cierre_torre.png`. Falta probar en Play la subida, sobre todo después de romper un escalón.

## 2026-12-07 — Cierre (PC2): montañas nuevas

- Spec [torre y entorno §1](Arte/spec_torre_entorno.md): aristas, canaletas, picos con nieve, bosque de pinos al pie y cordón lejano. Fuera de r = 64 m; el área jugable no cambia. La cascada baja de ~34 a ~23 m. Captura: `Capturas/cierre_montanas.png`. Falta medir en Quest.

## 2026-12-07 — Cierre (PC2): modelos nuevos en el mapa, tiendas y accesorios

- Colocados por `WhaProps.BakePieces` (una malla por objeto, color de vértice, contorno del juego), con los colliders y componentes de antes: las cinco tiendas del bazar, puesto de suministros, baúles, cinturón, lentes, sellos y los libros de `MapStructures.Book`.
- Fuera por ahora: `SM_Tienda_Sellos` (mide 6,4 m; el puesto usa la de runas con toldo ocre), los dos libros de la torre (arden y se fracturan), muebles y cajas destructibles, atriles y el kit de plumas y pinceles. Captura: `Capturas/cierre_tiendas_accesorios.png`.

## 2026-12-07 — Cierre (PC2): atriles de tutorial encendidos, Brushbuddy y mapa regenerado

- **Atriles de práctica** (`MapTutorialStations.Enabled = true`): 9 en el Archivo y los campos de tierra, fuego y viento. Medidos antes con `HarnessTutorials` (11 variantes): los que no llegan al 80 % quedan en el catálogo con `Offered = false` (sin atril ni página) y salieron de los carteles (KI-150). Chequeo nuevo en el smoke. Hoja de capturas: `Capturas/tutoriales/atriles_cierre.png`.
- Arreglos hallados al medir sobre los atriles reales: la lámpara de luz del Archivo quedaba un metro alta y el atril de ráfaga apuntaba a la caja que se usa para levitar.
- `Breakable`: romper del todo una pieza chica ya no deja un error de malla de colisión vacía.
- **Brushbuddy (KI-160):** colisionador del modelo nuevo (radio 7 cm, largo 1 m), casco de tinta sin sombras y cabeza menos levantada. Sin probar a mano.

## 2026-12-07 — Reconocimiento (PC2): segunda opinión por plantillas (encendida en PC) y particiones (apagadas)

- Portados de la referencia el comparador `$P` + chamfer, el reconocedor por plantillas, las reglas de mezcla con el modelo (`Recognition/ShapeMatcher`, `TemplateRecognizer`, `SecondOpinion`) y la búsqueda de particiones (`Parsing/PartitionGrouper`, `Recognition/DecompositionScorer`), con tests EditMode.
- **Segunda opinión (modo «referencia»): encendida en PC**, apagada en VR hasta medirla en Quest. Gana 68 sellos y no pierde ninguno de los que ya salían. **Particiones: apagadas** (como respaldo no cambian nada; reemplazando el agrupado ganan 17 pero pierden los 5 sigilos grandes).
- Banco nuevo (`HarnessRecognitionBench`), sellos completos (entre paréntesis, solo el sigilo bien):

| Familia | Casos | Antes | Rescate | **Referencia** | Part. respaldo | Part. total |
|---|---|---|---|---|---|---|
| carteles | 154 | 51 (53) | 54 (56) | **105 (120)** | 51 (53) | 51 (53) |
| temblor | 90 | 62 | 62 | **74** | 62 | 62 |
| giro | 36 | 32 | 32 | **32** | 32 | 32 |
| signos | 36 | 35 (36) | 36 | **36** | 35 (36) | 35 (36) |
| agrupado | 75 | 58 (68) | 58 (68) | **59 (69)** | 58 (68) | 75 (75) |
| sigilo grande | 5 | 5 | 5 | **5** | 5 | 0 (1) |
| fixtures reales | 3 | 1 (3) | 1 (3) | **1 (3)** | 1 (3) | 1 (3) |
| **Total** | 399 | **244 (259)** | 248 (262) | **312 (339)** | 244 (259) | 256 (262) |
| ms por lectura (sin inferencia) | | 72 (12) | 79 (21) | **147 (87)** | 88 (19) | 198 (144) |
| peor caso, ms | | 341 | 413 | **593** | 649 | 618 |
| KB asignados por lectura | | 580 | 340 | **700** | 356 | 1980 |

- **No medido:** dibujos a medias o garabatos (la segunda opinión podría aceptar algo que antes salía inválido), Quest, y los sellos de prueba son casi todos sintéticos. `HarnessPlaySmoke` no se corrió con este cambio.
- `06-float.json` de la referencia (manifestación `levitation` → `float`) **no se aplicó**: en Unity `float` no es una familia de manifestación, así que `PlanResolver` lo trataría como potencia y `SpellCompiler` dejaría de bajarle la gravedad.

## 2026-12-07 — Modelos (PC2): muebles de madera, cajas, barriles y tiendas (#5-#8)

- Nuevo [`Tools/Blender/WHA/muebles.py`](../Tools/Blender/WHA/muebles.py) con 38 FBX en `Art/Models/WHA/Muebles/`. Tamara aprobó las cinco familias con renders antes/después (los «antes» son réplicas del código constructor actual):
  - Atriles y caballetes con el acento de su zona y el botón de invertir en todos. Los acentos de color solo se ven del lado hacia donde sale el hechizo.
  - Mesas de tablones (los 11 tamaños del mapa y la móvil), silla, taburete, banco y mesa de dibujo.
  - Bibliotecas de 4 y 3 estantes con libros sueltos y la repisa del laboratorio.
  - Cajas de 0,4, 0,8 y 1 m, barril de duelas, baúles y la canasta del Archivo.
  - Las cinco tiendas del restock y el puesto de suministros.
- Mismas medidas, pivotes y colliders que hoy. Piezas `P_` y trozos `F_` para FÍSICAS F2, colliders `COL_` y slots `SLOT_`.
- Jerarquía plana: el exportador giraba los nietos. Cada hijo dice su pieza con la user property `pieza`, y el script verifica al reimportar que cada contorno caiga sobre su pieza.
- **Necesita código y Build en PC1:** cargador de FBX con varias piezas, F2 por objetos, acentos de los atriles según `SetReversed` y los constructores que instancian los FBX. Detalle en [modelos_muebles](Arte/modelos_muebles.md).

## 2026-12-07 — Arte (PC2): montañas, escalera e interior de la torre en Blender

- Nuevo [`Tools/Blender/WHA/torre_entorno.py`](../Tools/Blender/WHA/torre_entorno.py) (`--item montanas|escalera|interior`, `--culling` para ver las caras como Unity). Renders antes/después en `Docs/Referencias/WHA/render/entorno/`.
- **Aprobados por Tamara:** #1 montañas (aristas, canaletas, picos con nieve, lomas con pinos, cavidad suave en el tono; FBX `SM_CordonLejano`) y #2 escalera de caracol (escalones con nariz de madera, zanca, balaustres, ménsulas; collider = `RampMesh` igual; cierra el hueco de la llegada visto desde abajo; FBX de módulos).
- **Aprobado también:** #3 interior (revoque crema, zócalo, tablas paralelas, vigas con solera y canecillos, alféizares). #10 exterior y #12 rocas no se empezaron.
- Todo **necesita código y Build en PC1** según [spec_torre_entorno](Arte/spec_torre_entorno.md) (§1 `ValleyShape`/`MapBuilder`/`StylizedLit`, §2 `TowerBuilder.StairMesh`, §3 `WallMesh`/`TrimMesh`/`FloorMesh`/`BeamsMesh`).

## 2026-12-07 — Modelos (PC2): kit de escritura, accesorios, libros/cuadernos/lienzos y W1-W5

- Nuevo [`Tools/Blender/WHA/escritura.py`](../Tools/Blender/WHA/escritura.py) con 31 FBX en `Art/Models/WHA/Escritura/`. Todo aprobado por Tamara con renders antes/después (los «antes» son réplicas del código constructor actual).
  - Kit #4: pluma de Coco y pluma clásica, lápiz, tres pinceles, goma, trapo y tintero portátil y fijo de cada tinta, con contorno e `InkIndicator`.
  - Accesorios: cinturón con cartuchos, lentes de tinta y su soporte, y sello en dos piezas (base de radio 1 y mango).
  - #9: libro cerrado (tapa teñible) y abierto, cuadernos S/M/L/redondo y 6 lienzos con bastidor.
- W1-W5 en `wha_props.py`: pluma de Coco en latón pintado, libro, varita, espejo y poste con color de vértice y contorno, sin metalicidad y con mejoras de forma. El Brushbuddy no se tocó. Nueva opción `--solo` para reexportar solo algunos FBX.
- Medidas, pivotes, tris y la lista de lo que **necesita código y Build en PC1** (ToolModels, PropCatalog, MapBelt, Lenses, Stamps, CanvasDesigns y el tinte por material de los libros): [modelos_escritura](Arte/modelos_escritura.md). Pen usa la pluma clásica; la de Coco queda como easter egg.
## 2026-12-07 — Paletas y visor del personaje

- Selectores más compactos, doce colores de pelo y seis tonos de piel guardados en el perfil local.
- El visor usa un fondo de pergamino oscuro, una barra de giro de 360° y dos botones para acercar la cara y volver a cuerpo entero. [Avatar modular](AVATAR_MODULAR.md).

## 2026-12-07 — Personalización en el grimorio y postura del avatar

- Pausa muestra un retrato y abre Personalizar. Peinados, caras y tres paletas se actualizan al seleccionar y se guardan en el perfil local.
- El torso se inclina más al ganar velocidad, con flexión distribuida entre columna y pecho. La postura empieza a enderezarse tras medio segundo quieto. [Avatar modular](AVATAR_MODULAR.md).

## 2026-12-07 — Equilibrio lateral y brazos del avatar

- Límite lateral de 7° en el pecho y corrección visual de la pelvis cuando los apoyos quedan lejos hacia un mismo lado. El pie en vuelo recupera separación al volver a pisar de costado.
- Manos algo más altas, apertura de brazos al desplazarse de lado y respuesta amortiguada en los antebrazos. [Avatar modular](AVATAR_MODULAR.md).

## 2026-12-07 — Zancada y cambios de dirección del avatar

- La pelvis queda alta en reposo y baja según la velocidad. Aumentan el recorrido de las pisadas y el balanceo cruzado de brazos.
- El pecho anticipa el cambio de sentido con la entrada de locomoción. Una inversión puede volver a plantar el pie en vuelo cerca de su posición actual y conservar el apoyo que ya está adelantado. [Avatar modular](AVATAR_MODULAR.md).

## 2026-12-07 — Escala y marcha del avatar local

- Escala visual ×1,35 antes de medir el rig. La altura de `HeadAnchor` se verifica contra la cámara de PC en el smoke.
- Pisadas con aterrizaje previsto y duración ajustada al alcance del pie de apoyo. El pecho responde a la dirección de viaje, los brazos acompañan la pierna contraria y la pelvis transfiere peso hacia el apoyo. [Avatar modular](AVATAR_MODULAR.md).

## 2026-12-07 — Integración en main y mapa regenerado (PC1)

- Integrados `pc2` (muebles WHA, terreno por bloques, recortes de peso, banco de reconocimiento, prototipo de montañas) y el trabajo de ARTE y TUTORIALES que quedó sin commitear por límite de uso (pastitos, árboles, ajustes del harness de tutoriales).
- `MapBuilder.Build()`: bazar sur aplicado a la escena. EditMode 927/927, smoke PASS (Editor en Windows).
- Pendiente: estaciones del tutorial (`MapTutorialStations.Enabled = false`), probar a mano lo nuevo y republicar builds.

## 2026-12-07 — Peso de la build Quest (PC2): auditoría y primeros recortes (KI-166)

- Los 1700 MB casi seguro no son el APK (hubo APKs de 76 y 89,5 MB). Logos en ASTC en Android, fuera `visualscripting`, `timeline` y `ai.navigation`, color de vértice en 8 bits al guardar mallas (**necesita Build en PC1**) y opción `-questTamanoMinimo` (**probar en build**). Detalle en [OPTIMIZACION_BUILD](OPTIMIZACION_BUILD.md).

## 2026-12-07 — FÍSICAS (PC2): zona de bloques en red y sin pasto encima

- **Red (D2):** el anfitrión manda el estado de cada zona de bloques (un bit por bloque, 9 bytes) al cavar, rehacer y reiniciar, y también a quien entra tarde (`NetEffectsSync`, mensaje `fx.blk`). Los escombros no viajan. Lógica en `BlockGridMath.Pack/Unpack` (test). Sin probar con dos jugadores.
- **Pasto:** el armado del mapa ya no pone mechones sobre las zonas (`BlockTerrainZone.Covers` en `MapDetails.GrassAllowed`). **Necesita regenerar el mapa (Build).**
- La masa de agua que flota (Plan W c) quedó como parche sin activar en `handoff_pc2/FISICAS_masa_agua.patch`: Tamara la dejó para después.
- EditMode 942/942 y smoke PASS.

## 2026-12-07 — FÍSICAS (PC2): barra de vida, golpes al jugador, regeneración y KI-165

- **Vida del jugador:** barra arriba al centro (`HudController.Health`) que aparece al recibir daño, marca en claro lo que sacó el último golpe, destella, se pone roja con poca vida y se desvanece cuando la regeneración la llena. Al morir, desmayo en PC (pantalla oscura con «Te desmayaste… / Volvés al Nexo») y reaparición en el nexo, apagado si ardía. Reglas puras en `VitalityRules.BarVisible/Chip` (tests).
- **Golpes al jugador:** el jugador no tenía `ImpactDamage`: una piedra de 60 kg no le sacaba vida. `PlayerVitality` se lo agrega con la tabla del mundo. Reglas propias (`DamageModel.PlayerImpactDamage`, test): caídas desde ~5 m (9 m → 43), objetos que vienen a más de 4 m/s (piedra de 60 kg → 21). Saltar, caminar, empujar o lo que lleva en la mano no duele. Probado en Play; fuego del laboratorio → 12.
- **KI-158:** la pared que se regenera sale con polvo, sus cortes salen del registro de red (`MeshBreaker.ForgetCuts`, test) y hay interruptor en Opciones («Se rehace solo»).
- **KI-165 resuelto:** `StylizedLit` usa el rim suave en caras casi horizontales; el anillo del suelo desaparece. Capturas `ki165_arreglo.png`, `vida_*.png`.
- EditMode 941/941 y smoke PASS (chequeo nuevo: barra, desmayo y que se esconda).

## 2026-12-07 — FÍSICAS (PC2): F3, primera zona de terreno por bloques

- Nueva zona «CampoTierra» (6 × 6 columnas de 1,25 m, 2 capas de 0,5 m sobre una losa) al costado del campo de tierra, centrada en (29,75; −42,75). Se arma en runtime (`BlockTerrainZone`): recorta las celdas del suelo que cubre (copia de la malla, sin tocar la escena ni `Pradera.unity`), calza la altura con la malla vecina y usa el material del suelo arriba y tierra en las paredes.
- Un golpe de tierra (`GroundMarks`) cava un cráter (la capa de arriba en 1,4 m y la de abajo en el centro), suelta escombros del pool y levanta polvo. Se rearma solo el trozo de 4 × 4 tocado; `PhysicsProbe` mide `BlockDig`. Vuelve con `WorldReset` o tras 120 s sin cortes (de abajo hacia arriba, nunca bajo el jugador).
- Lógica pura en `BlockGridMath` (8 tests). Smoke con chequeo nuevo; EditMode 916/916 y smoke PASS. Un sello de tierra real sacó 6 bloques. Capturas `Docs/Capturas/fisicas_f3_{entera,hueco,lejos}.png`.
- Pendiente (FISICAS_PLAN F3): zonas definitivas con MAPA, contorno de tinta, red (D2) y medir en Quest. No necesita Build en PC1.

## 2026-12-07 — Relevamiento de modelos y prioridades (PC2)

- Nuevo [MODELOS_PRIORIDADES](MODELOS_PRIORIDADES.md): 15 grupos de modelos ordenados por impacto. Primeros: montañas, escalera de la torre, interior de la torre, kit de escritura y atriles/caballetes. Para cada uno, la vía (Blender → FBX o constructor + Build en PC1). Se corrigió en WHA_MODELOS que la linterna y las baldosas WHA ya están en el juego.

## 2026-12-07 — WHA (PC2): Brushbuddy, tercera vuelta

- Tamara: «la cola parece un tumor; siempre el mismo grosor, peludito y tierno, patitas más cerca de la cabeza, menos bizco». La cola ahora tiene el mismo radio que el cuerpo (6 cm); el pelo es más menudo, con grano por vértice (tubo de 72 × 24). Las 4 patitas pasan adelante (a 10 y 27 cm de la cabeza). Las pupilas son más grandes y miran paralelas al frente, con brillo arriba. 4408 + 3656 (casco) tris. Mismo rig y ruta.
- Collider sugerido: radio 0,07 / alto 1,0 / centro 0,085 (**necesita código y Build en PC1**, ver [WHA_MODELOS §2](WHA_MODELOS.md#2-brushbuddy-ki-160)).

## 2026-12-07 — WHA (PC2): Brushbuddy, segunda vuelta con referencias

- Tamara vio la primera vuelta: «muchos pinchos, le falta largo, la cola rosa está mal». Con referencias del manga y la ilustración de Año Nuevo 2023 (enlaces en [WHA_MODELOS §2](WHA_MODELOS.md#2-brushbuddy-ki-160)): 1,03 m de largo, cuerpo parejo de 6 cm de radio, pelo suave ondulado en vez de púas, cola gruesa y esponjosa crema (sin magenta), ojos chicos, garritas marrones. Mismo rig y ruta. 3512 + 2760 (casco) tris.
- Renders nuevos (`brushbuddy_antes_despues.png` con las tres versiones y `brushbuddy_curva.png`); `brushbuddy_comparar.py` acepta varias versiones viejas.
- **Necesita código y Build en PC1**: collider de `BrushbuddySpawner` ≈ radio 0,065 / alto 1,0 / centro 0,085 (antes 0,036 / 0,34 / 0,04) y el resto de la lista de WHA_MODELOS §2. Sin probar en Unity.

## 2026-12-07 — WHA (PC2): rework del Brushbuddy y props listos para colocar

- Brushbuddy (KI-160) rehecho en `Tools/Blender/wha_props.py`: 62 cm de largo y 23 cm de alto (antes 41 × 7,5 cm), pelaje en mechones de geometría opaca en la misma malla (sin alfa ni shader propio), cara lisa con ojos grandes de botón y brillo, garritas negras, cola teñida de magenta y contorno de tinta como casco invertido (objeto `WHA_Brushbuddy_Tinta`, 7 mm). Mismo rig, nombres de huesos y ruta del FBX. 2720 + 1968 triángulos. Renders en `Docs/Referencias/WHA/render/brushbuddy_*.png` (los viejos, en `render/antes/`) y comparación a escala del jugador con `Tools/Blender/WHA/brushbuddy_comparar.py`.
- Props WHA re-exportados: las baldosas `WHA_Tile_A/B` tenían el pivot a media altura (se hundían 4 cm) y ahora va abajo al centro; el oro (`WHA_Gold`) deja de ser metálico (en URP Lit importado se veía gris). Medidas en metros comprobadas reimportando los FBX.
- **Necesita código y Build en PC1**: agrandar el collider de `BrushbuddySpawner` y lo demás de [WHA_MODELOS §2](WHA_MODELOS.md#2-brushbuddy-ki-160). Sin probar en Unity.

## 2026-12-07 — FÍSICAS (PC2): verificación, chorro que empuja por el borde y causa de KI-165

- Verificación: compila limpio, EditMode 905/905 y `HarnessPlaySmoke` PASS completo (F1: barro, quemado en shader, bocanadas; F2: props pre-fracturados, viento que desarma, tope de escombros, reinicio; agua: tubo visible).
- Agua (Plan W a+b) mirada en Play: el `WaterJetTube` se ve como un tubo celeste continuo (~4,8 m, con salpicadura), sale hacia adelante y no tapa el glifo. Capturas en `Docs/Capturas/fisicas_agua_chorro_{lado,detras}.png`.
- **Arreglo:** `MagicField.ApplyJet` medía la distancia al eje desde el centro de masa: un chorro (agua o viento, radio ~0,3 m) que pegaba arriba de una caja alta apoyada en el suelo se veía chocar pero no la empujaba (0 m con 25 kg). Ahora usa el punto de los colliders más cercano al eje (`ElementPhysicsMath.ClosestOnBoundsToSegment`, 3 tests). Medido: la caja de 25 kg y 1,5 m de alto se vuelca y avanza ~1,2 m con agua y ~1,5 m con viento; la de 600 kg no se mueve. EditMode 908/908.
- KI-165 (iluminación a pocos metros): la causa es el rim «cel» de `StylizedLit` en el suelo (se prende a ~2,75 × la altura del ojo). Descartados sombras, luces, niebla, post-proceso, mipmaps y destructibilidad. Arreglo propuesto para ARTE en la PC1. Capturas `Docs/Capturas/ki165_*.png`.
- No necesita Build en PC1.

## 2026-12-07 — Prueba manual de Tamara y plan de tanda

- Nuevo [PLAN_2026-12-07](PLAN_2026-12-07.md): portales OK; Brushbuddy, manos en PC, iluminación y peso de build por mejorar. Primer frente: optimizar la build Quest (1700 MB).
- KI-165 (iluminación a pocos metros) y KI-166 (peso de la build) nuevos; KI-160, KI-162 y KI-163 actualizados. STATUS enlaza el plan.
- Nuevo `Editor/Quest/BuildSizeReport.cs` (llamado desde `QuestBuild.Build`): escribe `Logs/build-size.txt` con archivos, tipos, carpetas y assets más pesados de cada build. Sin compilar todavía en un Editor (las API existen en 6000.3.14f1); su `.meta` lo genera Unity al abrir el proyecto y hay que commitearlo.
- Nuevo [OPTIMIZACION_BUILD](OPTIMIZACION_BUILD.md): inventario estático (assets fuente ~150 MB, no explican los 1700 MB) y procedimiento para medir en la otra PC.
- Entorno: clon nuevo en `C:\Tamara\Unity\SpellSimulator` (más `wha-spell-simulator` de referencia al lado); binarios LFS reconstruidos (KI-154); Blender 5.3 y Unity 6000.3.14f1 (+ Android) instalados.

## 2026-12-07 — Avatar local de cuerpo completo

- `GenericAvatar.fbx` se monta en el prefab Player. La capa `LocalAvatar` permite ver el cuerpo desde Scene View en Play.
- La pose del cuerpo combina respiración del torso, cabeza guiada por yaw y pitch de la cámara y apoyos alternados con IK de piernas. [Avatar modular](AVATAR_MODULAR.md) explica cómo ver el cuerpo y plantea la personalización futura.
- Verificación en Unity 6 para Windows. EditMode 909/909 y Play Smoke PASS, con chequeos del cuerpo local y de la visibilidad de primera persona y Scene View. Pendiente la prueba con visor.

## 2026-12-06 — Avatar base modular y rig ajustado

- Se conservó la edición del modelo masculino y se corrigieron la simetría, los pesos de las mangas y los pivotes de codos y rodillas. La T-pose deja `Grip` en cero para ambas manos.
- `HairMount` fija un origen compartido para los peinados. El modelo conserva `NewFace - Masculine`, su UV y el PNG pintado. [Avatar modular](AVATAR_MODULAR.md) documenta el flujo de edición y exportación.

## 2026-12-06 — Integración de ramas y WIP guardado

- `main` integra `pc2` (Alejo), `codex/pc-simulacion-graficos` (bloom adaptativo, Damián) y las baldosas WHA/linternas de los puestos. Sin compilar/testear tras el merge (ver [[TRASPASO_2026-12-06]]).
- Bazar al sur y estaciones del tutorial quedaron sin terminar en `wip/bazar-sur-y-estaciones-tutorial`.

## 2026-12-06 — MENÚ (PC2): fuente de la UI (KI-164) y etiquetas de los lentes

- `SpellUI.uss`: `:root` (Nunito) y `.reader` (Lora) pasan a `-unity-font-definition`, que sí le gana al tema de runtime; el HUD, el grimorio y el lector ya no salen en «NotInter». Capturas en `Docs/Capturas/ki164_{antes,despues}.png`: sin desbordes visibles (el rótulo «Grimorio» de la barra rápida se recorta un poco más).
- Lentes del laboratorio: aplicado el parche de `LabGazeTagPresenter`/`LabGazeTags` (etiquetas hacia el ojo, placas de 0,9 m, texto de 5 cm, mediciones en 2 líneas) + test EditMode. Captura: `Docs/Capturas/lentes_despues.png`. EditMode 885/885, smoke PASS. No necesita Build en PC1.

## 2026-12-06 — FÍSICAS (PC2): smoke del agua

- `HarnessPlaySmoke`: chequeo nuevo «agua»: la receta `water_jet` del banco de sellos lanza un chorro y crea un `WaterJetTube` visible. Compila limpio, EditMode 885/885 y smoke PASS. El medidor de picos (`PhysicsProbe`) ya existía; falta medirlo en Quest. Sin cambios de escena (no necesita Build en PC1).

## 2026-12-06 — Mapa: bazar al sur del Archivo y caminos claros (plan aprobado)

- `Docs/MAPA_TIENDAS_PLAN.md` implementado tal cual: los cinco puestos y el taller pasan a un arco de r 18,6 m al sur del Archivo,
  de oeste a este taller, plumas, lienzos, tintas, sellos y runas, cada uno mirando al centro (`MapRestocker`, `WorkshopLayout`).
  Los sellos XL y XXL van en peanas delante del mostrador; las runas sueltas, delante de su tienda.
- Caminos (`ValleyShape.Paths`): agua recto desde el arco oeste, el camino fuego→tierra pasa a ser la calle del bazar, tramo nuevo
  puerta sur→calle con un pórtico «TIENDAS» (`MapRestocker.BazaarGate`), y se quita el enlace tierra→viento.
- Carteles: flecha «Tiendas» en el poste del Archivo; el cartel de bienvenida dice «Tiendas: por el sur».
- No se movieron las zonas de elementos ni el interior del Archivo. Smoke: chequeo nuevo «bazar sur» y postes con 20 palabras.
- Capturas: `Docs/Capturas/mapa_tiendas_antes.png` y `mapa_tiendas_despues.png`.

## 2026-12-06 — Cierre de tanda: agua, créditos, rama de PC y traspaso

- Agua con tubo continuo (`WaterJetTube`), gotas más grandes y `WaterPower` 2,6; créditos del menú con el equipo; integrada `codex/pc-simulacion-graficos`. EditMode 884/884.
- Lo a medias (baldosas WHA, linternas de los puestos, tutoriales viejos) queda en `wip/tutoriales-modelos` y se explica en [[TRASPASO_2026-12-06]].

## 2026-12-06 — Menú: columna en degradé con filigrana, Lora/Nunito y pie sin «próximamente»

- Puntos 1-3 del plan estético del menú, aprobados por Tamara. Columna: degradé horizontal (`menu_column`, de 0,95 a 0,6, empalma con
  `menu_fade`) y borde con filigrana dorada (`menu_filigree`, 9-slice vertical, + gema al medio). Sprites nuevos con
  `UISpriteGenerator.GenerateMenuColumn()` (suelto: no regenera los sprites del equipo).
- Tipografía: todo el menú en Nunito (`.mm`), y Lora en título, botones, título de las hojas y nombres de los créditos
  (`-unity-font-definition`, KI-164).
- Pie: sin «Configuración de teclas: próximamente»; la hoja de créditos toma la versión de `Application.version`, igual que el pie.
- La hoja de créditos se pisaba (nombres en Lora + la línea del modelo de brazos): ahora tiene alto mínimo, no fijo.
- EditMode 883/883, smoke PASS. Capturas: antes `Docs/Capturas/menu_despues.png`, después `menu_estetica.png` y `menu_creditos.png`.

## 2026-12-06 — El fuego solo prende el pasto donde lo toca

- Pedido de Tamara: el fueguito básico (que flota sobre la hoja) y los chorros hacia el frente quemaban el piso de atrás.
  `GrassFire` ahora muestrea el suelo bajo el sello y a lo largo de la dirección (`FireGroundMath`) y prende solo donde
  `MagicField.ExposureAt` ≥ 0,3; las marcas de quemado de `GroundReactions` piden lo mismo. Smoke: `small_flame` deja 0 celdas ardiendo.
- Plan W (agua con masa y chorro continuo) en `FISICAS_PLAN.md`, espera el sí de Tamara.

## 2026-12-06 — Arte A2: modelos WHA en el mapa (linterna de Coco y baldosas)

- `Editor/WhaModelImportRules`: los FBX de `Art/Models/WHA` se importan legibles, sin cámaras, luces ni colliders.
- `Editor/Map/WhaProps` (catálogo): hornea cada FBX a `LowPolyMesh`. Color de vértice por material, detalle por nombre
  (Wood, Gold/Iron → Metal, Stone), vidrio con color propio (HDR = encendido), veta en UV2 y contorno de tinta. Un solo material
  `StylizedLit` y static batching como el resto del mapa.
- La **linterna de Coco** reemplaza a los faroles de la torre (viento, agua, puerta), del laboratorio, de la pérgola del Archivo,
  de los atriles de libros y del tutorial. Conserva nombres, luces y los hijos `Glow` (vidrio encendido inflado), así que
  `ReadBeacon` y `TutorialLampGlow` siguen igual. Queda sin cambiar el farol del puesto de suministros (primitivas).
- **Baldosas WHA** (A, B y C alternadas) en el primer tramo del camino Nexo → laboratorio (`MapWhaTiles`). Raíz `WhaTiles` con
  `World/WhaTilePath`: lista ordenada de renderers + `TileAt(pos)`. Es el enganche de PORTALES (`MapGlowTiles`, se encienden al pisarlas).
- La pluma de Coco no entra (no cambian los tipos de plumas).
- Tests `WhaPropsTests`; chequeo nuevo en el smoke (linterna en `Lantern_Wind`, baldosas con contorno y `TileAt`).

## 2026-12-06 — Mapa: se quita el entrenamiento viejo; tienda de runas, sellos XL/XXL y taller en el bazar del Archivo

- Pedido de Tamara: quitar la primera zona de entrenamiento (−6, −25). Inventario de lo que se conseguía ahí y adónde fue:
  - **Runas** (piedra M/S, metal M, par J1/J2 que se fusiona, oro S en pedestal, placa de presión con pesa): **tienda de runas** nueva
    en el bazar (`MapRestocker.RuneStall`, sur del Archivo, ángulo −70°) con exhibidores que se reponen (piedra, metal, oro); las runas
    con nombre y la placa quedan al costado del puesto (`MapContraptions.Build` recibe posición y giro).
  - **Sellos S/M/L/XL/XXL**: el puesto de sellos ahora vende también **XL (70 cm) y XXL (140 cm)** en peanas de piso; las estampas del
    campo solo sirven de plantilla y se borran al clonarlas.
  - **Plantillas de herramientas** (pluma, lápiz, pinceles, goma, trapo, tintero fijo y portátil), **cinturón**, caballete, lienzo
    gigante con su papel de 3,5 m y el `PaperCanvas` de plantilla: **taller del bazar** (`WorkshopLayout`, ángulo −110°).
  - Se quitan sin reemplazo: blancos, cajas y muñecos del laboratorio (`TestProps`, `Dummy_A/B`), la segunda mesa (pinceles, trapo y
    tintero resistente: se venden), cuadernos y hojas de estudio (se venden), velas, libros, banco y barril decorativos.
  - Sin cambios en tipos de plumas/pinceles. `WorldZones.json` sin «training»; el poste del Nexo pierde «Entrenamiento»;
    `LearningFlow` sugiere solo el Archivo tras la torre.
- Smoke: el chequeo «entrenamiento base reubicado» se reemplaza por «zona vieja quitada + taller + tienda de runas + sellos hasta XXL».
- Plan (sin implementar) para mudar las tiendas al sur y simplificar caminos: `Docs/MAPA_TIENDAS_PLAN.md`.
- Capturas: `Docs/Capturas/mapa_zona_vieja_antes.png`, `mapa_zona_vieja_despues.png`.

## 2026-12-06 — Física F2: props pre-fracturados

- Mesas, sillas, estantes, cajas y demás muebles reactivos se rompen en sus partes reales (patas, cubierta, tablas) en vez de cubos.
  Las piezas se arman en el editor (`FracturedPropSetup`, lo llama `FlammableSetup`) desde las islas de las mallas `LowPolyMesh`;
  las cajas grandes se parten en 2-3 tablas. Sin Blender.
- Al arder se caen por partes, empezando por el foco del fuego (no los que tienen Rigidbody propio). El reinicio los rearma.
- Tope global de piezas con física (64 PC / 32 Quest): las más viejas y las quietas se congelan. Sin Instantiate/Destroy.
- Chequeo nuevo en `HarnessPlaySmoke`; EditMode 866/866. Docs: FISICAS_PLAN, ARCHITECTURE, STRUCTURE.
- El viento fuerte desarma los props livianos (sube el impacto, viaja por red) y las piezas salen viento abajo. `PhysicsProbe` loguea
  `[Fisica]` con el pico de `Breakable.Cut` y de romper props (en el editor de PC, Cut ya pica 7-9 ms). Plan de F3 en FISICAS_PLAN. EditMode 880/880.

## 2026-12-06 — Menú: título «Glyph Atelier», botones sin subtítulo; el jugador aparece sin tinta

- Menú principal (pedido de Tamara): la cabecera dice «Glyph Atelier» (Lora) con «SIMULADOR DE HECHICERÍA» abajo; se sacó la frase
  «Dibujá el sello, nombrá el mundo». Botones sin subtítulo, más bajos, texto en Lora con sombra; al seleccionar se aclara y se corre
  hacia la gema (gema y flechita sin cambios). El subtítulo de Multijugador quedó solo para el estado de la sala (oculto si no hay nada).
- Las fuentes del menú se fijan con `-unity-font-definition`: `-unity-font` lo pisa el tema por defecto (ver KI-164).
- Tinta: `InkCartridgeStock` arranca vacío (antes 2 cartuchos normales) y tiene `Clear()`; `InkSupply.Awake` vacía lo serializado
  (`Player.prefab` guardaba los 2 cartuchos viejos). Tests de cartuchos adaptados (cargan 2 normales a mano) + `DefaultStock_IsEmpty`
  y `Clear_...`. Smoke: chequeo nuevo «el jugador aparece sin cartuchos de tinta». EditMode 866/866 (con los 2 nuevos), smoke PASS.
- Capturas: `Docs/Capturas/menu_antes.png`, `Docs/Capturas/menu_despues.png`.

## 2026-12-06 — PC: la mano agarra el lápiz (no flota al lado)

- Bug de Tamara: en PC el lápiz flotaba al costado de la mano. Medido: el centro del puño quedaba a ~10 cm del lápiz (5 cm al costado y 9 cm atrás) porque la muñeca iba al punto de agarre menos 7 cm y el brazo no alcanzaba (recorte al 97 %).
- `VrArmsRig` (PC): ahora el centro del puño cerrado va al punto de agarre y, si el brazo no llega, los hombros se adelantan (`PcArmsMath.ReachShift`, tope 0,22 m). Queda a 1–2 cm. Se quitó `PcHandBack`.
- Créditos del menú: «Modelo de brazos: mrgyarmati (CC BY 4.0)».
- Tests: `PcArmsMathTests.ReachShift_AdelantaSoloLoQueFalta`; smoke «PC: la mano sostiene el lapiz» (`VrArmsRig.PcGripError` < 3 cm). EditMode 867/867, smoke PASS. Captura: `Logs/pc/arms-lapiz-arreglo.png`.
## 2026-12-06 — Calibración del bloom y la exposición en PC

- El perfil de bloom adaptativo usa umbrales de 0,2, 0,5 y 2 para oscuridad, luz media y luz clara. El corte oscuro queda en 0,19 y el margen entre zonas en 0,10.
- El Volume de Pradera usa un valor final de 0,3 en Post Exposure.

## 2026-12-06 — Panel del bloom adaptativo de PC

- **SpellSimulator → Visuales PC → Bloom adaptativo** permite editar y guardar los umbrales, la medición de luz y las transiciones.
- En Play muestra la luminancia, los niveles medido y objetivo, el umbral aplicado y el tiempo restante de transición.

## 2026-12-06 — Medición y transición del bloom en PC

- La medición da peso a las luces de la imagen HDR y agrega muestras cerca del centro para detectar fuentes pequeñas, como el sol.
- La respuesta conserva brevemente el nivel de luz alto al apartar la vista. El umbral cambia en 0,5 a 5 segundos y alcanza la duración máxima tras 5 segundos en el nivel anterior.

## 2026-12-06 — Bloom adaptativo en PC

- El umbral del bloom sigue la luz de la imagen. Vale 0,25 en penumbra, 0,5 en interiores con luz media y 1 en zonas claras.
- La transición suave dura de 0,5 a 3 segundos según el tiempo en el nivel anterior y alcanza el máximo tras 15 segundos.
- En Play, **Visuales PC → Base (Git)** permite comparar contra el perfil original. El ajuste dinámico se aplica en **Propuesta PC**.

## 2026-12-06 — Main integrado en la rama de PC

- La rama de PC incorpora el arte y los sistemas de `main` hasta `e95fcc7`. En el Volume de Pradera se mantienen los ajustes de PC y se incorpora `ShadowsMidtonesHighlights` con los valores de `main`.
- La regeneración de Pradera agrega los efectos que falten y conserva la configuración de cada componente existente.

## 2026-12-06 — Opaque Texture desactivado en PC

- El perfil URP de PC deja de pedir la copia de color de los opacos. La cámara conserva la textura de profundidad para el agua, la oclusión y el contorno.
- En DirectX 12, Render Graph confirmó que la copia desaparece y que la profundidad sigue disponible. Las tomas A/B de la torre, el lago con partículas, la línea de agua y un portal coincidieron píxel por píxel a 720p.

## 2026-12-05 — Línea de agua y oclusión de PC a resolución completa

- El pase subacuático de PC usa la profundidad ya disponible en URP. Tiñe solo la geometría sumergida, conserva el color por encima de la superficie y se ejecuta únicamente cuando la cámara de juego está dentro de un volumen de agua.
- La propuesta recupera la resolución completa del SSAO, con cuatro muestras, desenfoque bilateral y alcance de 30 m. En el render sincronizado a 900p, con 42 muestras por variante, la torre pasó de 5,93 a 6,13 ms y el lago de 5,32 a 5,14 ms frente a la propuesta anterior. Son medianas de las tomas de prueba.
- La variante de SSAO completo con sombras de 40 m y dos cascadas midió 6,23 ms en la torre y 5,44 ms en el lago. El contorno solo por profundidad midió 7,83 y 5,81 ms. El renderer usa las sombras y el contorno de la propuesta anterior.

## 2026-12-05 — Tinte al entrar al agua y Volume editable

- El tinte subacuático ya se nota junto a la superficie y alcanza su intensidad plena a 30 cm. Conserva la exposición del Volume de la escena.
- La propuesta usa el Volume editado en Pradera. La base de Git queda como perfil independiente del Editor y la regeneración del mapa conserva los ajustes existentes.
- El SSAO de PC calcula la oclusión a media resolución por eje. En la prueba de render sincronizado a 900p, con 64 muestras por variante, la mediana de la torre bajó de 6,26 a 5,61 ms y la del lago de 5,21 a 4,77 ms. Falta reproducir los tirones durante el recorrido real.

## 2026-12-05 — Comparativa visual de PC

- `SpellSimulator > Visuales PC` alterna entre la base de Git y la propuesta durante Play. La propuesta usa oclusión ambiental después de dibujar los opacos, tonemapping ACES y contraste 20.
- El postproceso de PC se superpone al perfil global. Cuando la cámara baja del nivel de un `WaterVolume`, el tinte azul y la reducción de exposición entran según la profundidad de la cámara.

## 2026-12-06 — Manos del Quest: chequeo con fuente falsa en el smoke

- `VrHandInput.InitProbe`/`Feed`: fuente de manos falsa para el harness (sin jugador ni subsistema XR). El procesamiento por mano queda en `Process`, que comparten el visor y la prueba.
- `HarnessVrHands` (llamado desde `HarnessPlaySmoke`): pellizco = gatillo, puño = agarre que no se suelta al perder el rastreo, joystick virtual (zona muerta y adelante), menú con la palma izquierda a la cara + pellizco (una sola vez) y mando virtual en la palma.
- Revisión del prototipo F0–F2 (también con Codex): sin bugs concretos. EditMode 846/846, smoke PASS. Sigue sin probar en visor (KI-159).

## 2026-12-06 — Física F1 verificada en el harness

- `HarnessPlaySmoke` PASS con el bloque F1 (barro, quemado progresivo en el shader, hojas y bocanadas). El chequeo de bocanadas ahora
  mide partículas vivas (`Puffs.AliveCount`) y que el reinicio las limpie; antes era `Check(true)`. EditMode 846/846.
- Números de F1 sin cambios: falta probar a mano (lista en `Docs/FISICAS_PLAN.md`, «Verificación F1»).

## 2026-12-06 — Arte: flechas de los postes y árboles con tres especies

- Bug (captura de Tamara): las puntas de las flechas de los postes se veían como triángulos oscuros. Causa: caras dobles + contorno de
  tinta (pintaba la copia invertida encima). `MapSignposts.Arrow`: prisma cerrado de una cara; `InkOutline`: `Offset 1, 1`.
- `Editor/Map/TreeBuilder` (opción A de `Docs/Arte/propuesta_arboles.md`): pino, roble y abedul, 3 variantes; tronco y copa en dos
  submallas (`LowPolyMesh.NextSubmesh`). Especie por lugar (pinos en la montaña, abedules junto al agua, robles en manchones) sin
  consumir el rng del mapa. Mismo GameObject, `CapsuleCollider` por especie y perfil «Árbol»: la física no cambia.
  Mapa: 139 pinos, 29 robles, 14 abedules. Tests `TreeBuilderTests`. EditMode 865/865, smoke PASS.
- Capturas `Docs/Capturas/arte_flechas_*.png` y `arte_arboles_*.png`.
- Pendiente: la cápsula del abedul bajó a 3,2 m después del Build; la escena la toma en la próxima regeneración.

## 2026-12-06 — Arte: materiales de los portales (plan E)

- `MapStructures.BuildPortal`: los aros que giran llevan detalle de **madera** pintada (veta recta, como un aro recortado de una tabla;
  una veta que siga el arco dejaba costuras entre segmentos) y el aro fijo con la aguja, **metal** (latón). El pie ya salía como piedra.
  Radios, bandas y `MeshCollider` sin tocar. Capturas `Docs/Capturas/arte_portal_*.png`. EditMode 854/854, smoke PASS.

## 2026-12-06 — Arte: contorno de tinta (a1c)

- `StylizedLit`: pass `InkOutline` (casco invertido extruido en pantalla, ~1,6 px a 1080p, se apaga entre 12 y 40 m, con niebla).
  Propiedades `_OutlineColor`, `_OutlineWidth`, `_OutlineFadeDist`; global `_InkOutlineOff` (0 = prendido).
- `LowPolyMesh`: normal suavizada por posición en el canal **tangent** (w = 2). La spec decía UV3, pero el static batching no rota los UV:
  en muebles girados la línea habría salido torcida. `MapBuilder.SaveMesh` copia las tangentes.
- `GraphicsQualityApplier.SetInkOutline` sigue al flag `Outline` de la calidad (el mismo que el contorno por aristas).
- Se descartó el «colapso» de vértices de la spec para apagar la línea: estiraba triángulos sobre toda la pantalla.
- Tests `LowPolyMeshOutlineTests`; chequeo nuevo en `HarnessPlaySmoke`. EditMode 854/854, smoke PASS. Capturas `Docs/Capturas/arte_a1c_*.png`.
- Pendiente: medir el costo en Quest (duplica draw calls de StylizedLit); si pesa, apagarlo en la calidad de VR.

## 2026-12-06 — Arte: la veta sigue al mueble, no al mundo

- Pedido de Tamara: las mesas mostraban la veta en diagonal (seguía el norte del mundo) y los carteles la tenían vertical.
- `Rendering/DetailGrain` (nuevo, con tests): coordenadas de detalle por cara en el espacio de la malla (UV2). La veta va por el lado largo
  de cada caja y por el eje de cada prisma (patas, postes); sin pieza: horizontal en caras verticales y por el lado largo de la malla en tapas.
- `LowPolyMesh` guarda el eje de veta de `Box`/`Frustum`; `StylizedLit` usa el UV2 si existe (si no, triplanar de mundo como antes).
  Sobrevive al static batching porque no depende de la matriz del objeto.
- `MapBuilder.SaveMesh` ahora copia UV2 y UV3 (antes solo UV0: se perdían).
- Capturas: `Docs/Capturas/arte_veta_*.png`. EditMode 851/851, smoke PASS.

## 2026-12-06 — Arte: mapa regenerado con luz «taller» y a1b

- `MapBuilder.Build()` con la luz «taller» y la spec a1b (commit `da9fab4`). Capturas para que Tamara elija: `Docs/Capturas/arte_a1b_*.png`
  (plaza, torre_pb, torre_p1, lago, piso_pb_cenital, piso_p1_rasante, escalera, escalera_cerca, exterior_lejos; comparar con `arte_a1_*_despues.png`).
- EditMode 846/846, `HarnessPlaySmoke` PASS. Pendiente el ok de Tamara antes del contorno de tinta (a1c).

## 2026-12-06 — Portales: el del estudio se mudó y el código se ve en el escalón y en el mapa

- Pedido de Tamara tras probar: `ValleyShape.StudyPortal` pasa de (0, 2) (sobre el camino torre-Nexo) a (6,3; −10,4), en el pasto adentro del lazo de caminos Nexo-laboratorio, mirando al norte. `WorldZones.json` actualizado.
- `MapStructures.StepCode`: cada portal lleva su código propio (sigilo + signos, de izquierda a derecha) en relieve dorado en la contrahuella del escalón de arriba, adelante y atrás.
- `TowerMap`: al apuntar o seleccionar un portal en el tablero se lee «Código: sigilo · signo + signo» (nombres del lore; se arma cuando ya cargaron `portals.json` y el lore).
- Mapa regenerado (fc91990). EditMode 867/867, smoke PASS. Capturas: `Docs/Capturas/portal_estudio_cenital.png`, `portal_estudio_movido.png`, `portal_escalon_codigo.png`, `portal_mapa_codigo.png`.

## 2026-12-06 — Smoke: portales con anillos y Brushbuddy

- `HarnessPlaySmoke`: chequeo de los 5 portales con anillos (cantidad de anillos y símbolos según `portals.json`, `MeshCollider` en cada aro, código propio en reposo, un código desconocido no gira) y del Brushbuddy (aparece con malla cerca del jugador). EditMode 846/846, smoke PASS. KI-160 y KI-162 actualizados.

## 2026-12-06 — Arte: luz «taller» en código y handoff

- `MapBuilder`/`MapDetails`/`TowerBuilder`: sol cálido, ambiente lila, `_ShadowTint` violeta, highlights cálidos y luces de la torre más fuertes (se ve al regenerar el mapa; todavía no se regeneró).
- `DetailClassifier`: madera solo con saturación ≥ 0.4 (los muros interiores de la torre salían con vetas); tests nuevos.
- `UISpriteGenerator`: ya no pisa `drop.png` (la gota de Lucio).
- Spec a1b (hecha con Antigravity): ids `Planks`/`Cobble` (16 ranuras), `LowPolyMesh.SetDetail`, piso de la torre con tablones, rampa de adoquín, texturas más grandes y fade por distancia. EditMode 846/846; mapa sin regenerar.
- `Docs/ARTE_HANDOFF.md` (estado, feedback pendiente de Tamara, reglas y prompt inicial) y specs listas para delegar en `Docs/Arte/`.

## 2026-12-06 — Handoff de modelos WHA y portales

- `Docs/WHA_MODELOS.md`: qué hay (modelos de Blender, Brushbuddy, portales con anillos), dónde está, qué se probó, qué falta y decisiones tomadas. Enlazado desde Home y STATUS.

## 2026-12-06 — Arte A1 (1/2): texturas de detalle en el juego

- `Rendering/DetailClassifier` (lógica pura + `DetailClassifierTests`): clasifica cada color de vértice en madera, revoque, piedra, tela, metal o papel y guarda el id en el **alfa** del color. `LowPolyMesh.Build` etiqueta todas las mallas generadas, sin cambiar su API ni los constructores.
- `StylizedLit`: keyword `_DETAIL_TRIPLANAR` (textura triplanar en espacio de mundo por id; 1 muestra en móvil). No toca el quemado de F1 ni `_UV_TEX`/`_GROUND_TEX`/`_ROCK_TEX`.
- `Editor/Map/DetailTextures` configura los importers (lineales, 512, mipmaps) y las carga en `Stylized.mat` desde `MapBuilder.StylizedMaterial()`. Mapa regenerado.
- `HarnessArtCapture`: 4 cámaras fijas con el detalle apagado/prendido → `Docs/Capturas/arte_a1_*`. EditMode 843/843, `HarnessPlaySmoke` PASS.
- Falta (A1 2/2): luz cálida de la torre, paleta de muros interiores, volumen PC/Quest.

## 2026-12-06 — Manos y brazos visibles en PC

- PC (primera persona): `VrArmsRig.MountPc` reutiliza el modelo de brazos de VR bajo la cámara. Cada muñeca va al punto de agarre (`rightHoldPoint`/`leftHoldPoint`) o a una pose de reposo; los dedos se cierran contra el objeto con `VrGripPose`; la mano principal sigue `MainHandRight`; el arrastre con `ObjectMover` extiende la mano izquierda. Balanceo al girar y al caminar, y brazos recogidos con spherecast ante paredes. Sin segunda cámara.
- `PcArmsMath` (lógica pura: retroceso, suavizado, balanceo, alcance) con `PcArmsMathTests` (6). `PlayerInteractor.PcArms.cs` entrega qué lleva cada mano. `VrGripPose.Update` acepta una mano de reposo semicerrada.
- Harness: `HarnessPlaySmoke.CheckVrArms` ahora exige `BrazosPC` en PC; sonda nueva `SpellSimulator/Harness/Run PC Arms Probe` (`HarnessPcArms`, capturas en `Logs/pc/`). EditMode 833/833 y smoke PASS.
- Piel de las manos: material liso rosado (URP/Lit en runtime, VrArmsRig.SkinMaterial) en vez de la textura del modelo (opaca y con uñas marcadas); vale también para VR.
- Abierto: KI-163 (afinar a mano, crédito CC-BY).

## 2026-12-06 — Mira nueva, gota nueva y suelo con dos tierras

- Mira del jugador (PC): `UI/CrosshairSwap` (nuevo) en el `Crosshair` de la HUD muestra `crosshair2_idle` y cambia a `crosshair2_selected` al apuntar a algo interactuable (lo que `PlayerInteractor` marca como hover: cajas, papeles, botones). Cambia solo al cambiar el estado (sin GC). Tamaño 0,65 × el sprite (~12 px).
- Ícono de gota de la HUD (`UI/Sprites/drop.png`) reemplazado por el del equipo (`drop2`).
- Suelo: máscara `tex_ground_splat_02`; el magenta (rojo + azul a la vez) es una segunda tierra (`_Earth2Tex` = `tex_earth02_albedo`, rojiza con piedras). Pasto `tex_grass_02_albedo` (también en el musgo de `StylizedRock`) y tierra `tex_earth01_albedo`. `GroundSplat` lee la máscara 02 y el pasto 3D se rearmó con ella.
- Techo de la torre con las tejas del equipo (`Art/Textures/Tower/tex_roof_tiles_01_albedo` + `_normal`, intensidad 0,45): `TowerBuilder.BuildRoofMesh` sube los conos a 24 lados con normales suaves y les da UV cilíndrica (10 vueltas, 1,8 m por repetición) solo en las caras de teja (UV0.z = 1; aro, aguja y bandera conservan su color). `StylizedLit` suma el modo `_UV_TEX` (textura y normal por UV, con base tangente por derivadas para que ande con batching estático). Material `StylizedRoof`. También quedó importado `tex_roof_tiles_02_height` (altura convertida a normales) como alternativa.
- `Lucio` actualizada a `main` (integración de Tamara: arte, brazos y manos VR). EditMode 786/786.

## 2026-12-06 — Rework de arte: plan y lámina de estilo (ARTE_REWORK_PLAN A0)

- **Plan:** `Docs/ARTE_REWORK_PLAN.md` (diagnóstico, dirección «atelier ilustrado», fases A0–A6). Aprobado por Tamara.
- **Texturas de detalle** (grises tileables, multiplican la paleta) en `Art/Textures/Detail/`: fotos CC0 de Poly Haven estilizadas (`Tools/Art/stylize_photo_textures.py`) + procedurales (`Tools/Art/gen_detail_textures.py`) + `tex_palette_atlas`. Todavía no las usa ningún material.
- **Lámina de estilo:** `Tools/Blender/WHA/style_test.py` renderiza un rincón de taller en 4 variantes → `Docs/Referencias/WHA/render/estilo/`. Sin cambios de jugabilidad.

## 2026-12-06 — Física por elemento (FISICAS_PLAN F1)

- **Datos:** `MaterialProfile` suma `windTorque`, `windShedsLeaves`, `dustWhenBurntAndHit`, `progressiveBurn`, `emberColor`; `Editor/PhysicsProfileSetup` (menú *Fisicas*) los carga en Madera/Arbol/Papel/Piedra/Tela por SerializedObject.
- **Viento:** `MagicField.WindDrag` despierta lo dormido y aplica torque (`ElementPhysicsMath.WindTorque`); los árboles sueltan hojas (`AmbientLeaves.Shed`, reusa el ParticleSystem existente, tope 64).
- **Piedra/tierra:** `ImpactDamage` en VR vibra ambos controles según velocidad × masa con umbral (nunca mueve la cámara).
- **Agua:** borra la tinta de los lienzos tras un rato de exposición (`ElementPhysics.WashCanvases`, no toca grimorio ni el sello que lanza el hechizo); deja barro (`MudPatches`, 8 parches fijos) que frena al jugador hasta 45 % (`PlayerMovement`).
- **Fuego:** quemado progresivo desde el punto de impacto en `StylizedLit` (`_BurnOrigin/_BurnParams`, MaterialPropertyBlock, borde de brasas, ceniza al final); `ElementReactive.NoteHeatSource`.
- **Combos:** agua+fuego → vapor; agua+tierra → barro mayor; viento+fuego → aviva el contagio y suelta ceniza; quemado+golpe → polvo (`Puffs`, un solo ParticleSystem de 48).
- Tests `ElementPhysicsMathTests` (833 verdes) y chequeo nuevo en `HarnessPlaySmoke`. **Pendiente:** correr el smoke en Play y medir en Quest.

## 2026-12-06 — Brazos VR suavizados

El FBX de brazos (`Resources/VR/FPS_Arms_VR.fbx`) venía con sombreado plano (cada vértice con normales partidas), por eso se veía facetado. Ahora se importa con normales calculadas (ángulo 120°): misma malla (8152 triángulos), mismo rig y clip. EditMode 809/809 y smoke PASS. Pendiente: textura estilizada y crédito CC-BY del modelo original (mrgyarmati).

## 2026-12-06 — Portales sin marco y con aros de colores

- `MapStructures.BuildPortal` deja solo el círculo: se sacan los pilares y el dintel. Cada aro tiene su color (azul, terracota, salvia; `RingColors`), un aro fijo exterior lleva la aguja dorada y el portal apoya en un pie bajo con dos escalones adelante y atrás para cruzar el hueco (borde a 0,50 m). Faltan texturas y materiales: anotado en `ARTE_REWORK_PLAN.md` (E).

## 2026-12-06 — Portales con anillos que giran (Windowway)

- Los portales pasan a funcionar como en Witch Hat Atelier: 3 anillos concéntricos (sigilos afuera, signos adentro) con todos los símbolos de portals.json. Girarlos hasta el código de otro portal abre la ruta mutua 30 s; al cerrarse vuelven solos a su código (y a los 20 s si quedan en un código inválido). El destino muestra el código del origen.
- `Casting/PortalDialMath` (puro, con tests), `World/PortalRing` (un `IManipulable` por anillo: rueda, clic o arrastre en PC; agarre y arrastre tipo calesita en VR) y `World/PortalDials`. `Portal.RequestRoute` abre la ruta sin placa; la lógica de rutas, cruce y red no cambia.
- `MapStructures.BuildPortal`: marco de piedra con escalón de 0,32 m, pilares, dintel con aguja dorada y los anillos; se quitan el atril, la placa y su cartel. Textos del grimorio y de los libros de caminos actualizados.
- Mapa regenerado; EditMode 833/833 y `HarnessPortalDials` (nuevo, menú SpellSimulator/Harness) PASS 16/16. **Falta probar a mano en PC y VR** (KI-162). Docs: GAME_DESIGN (mecánica y controles), KNOWN_ISSUES.

## 2026-12-06 — Modelos WHA: varita, libro, Windowway y espejo

- `wha_props.py` suma la varita de tinta (592 tris), el libro ilustrado de tapa dura con placa dorada (552), el marco del Windowway con banda de chevrones y 3 perillas (2320) más su disco de vista aparte (`WHA_WindowwayView`, donde irá la RenderTexture), y el espejo de pie en dos piezas: marco ovalado con vidrio y sello de estrella (784, pivot en el eje para inclinarlo) y soporte (556).
- FBX en `Art/Models/WHA/` y renders en `Docs/Referencias/WHA/render/`. Todavía sin prefabs ni scripts (portal con cámara, espejo con reflejo, rincón de Coco).

## 2026-12-06 — Brushbuddy: mascota que sigue al jugador

- El Brushbuddy pasa a ser un solo cilindro largo con 4 patitas, riggeado (8 huesos en la columna y 4 en las patas, 1884 tris). Exporta a `Resources/WHA/WHA_Brushbuddy.fbx`.
- `World/Companion/`: `BrushbuddyBrain` (decide, lógica pura con tests), `Brushbuddy` (sentidos 8 veces por segundo, cuerpo físico), `BrushbuddyRig` (anima los huesos por código: ondula al gatear, levanta la cabeza y mira al jugador, tiembla al huir, se sacude mojado y patalea en el aire) y `BrushbuddySpawner` (lo arma por código al cargar Pradera; sin tocar escena ni prefab).
- Sigue al jugador entre 1,6 y 4 m, alcanza más rápido si quedó lejos y reaparece detrás del jugador si se traba o pasa los 25 m sin que lo vean. Huye del pasto en llamas, de lo que arde y de los hechizos de fuego. El viento lo levanta porque es un Rigidbody liviano y `MagicField` lo empuja. El agua lo hace sacudirse.
- Se apaga con `PlayerPrefs libre.brushbuddy.on = 0`. Compila y los tests compilan fuera de Unity; **falta correrlo en el Editor** (KI-160). Docs: STRUCTURE, GAME_DESIGN, KNOWN_ISSUES.

## 2026-12-06 — Primeros modelos WHA en Blender

- `Tools/Blender/wha_props.py` modela por script (Blender 5.3 sin interfaz) las 3 baldosas, la linterna de Coco con su poste, la pluma de Coco y el Brushbuddy. Guarda `Tools/Blender/WHA/wha_props.blend`, exporta FBX a `Assets/_Project/Art/Models/WHA/` y renders de revisión a `Docs/Referencias/WHA/render/`.
- Tris: baldosas 188-380, linterna 1128, poste 220, pluma 1376, Brushbuddy 2656. Pivots: baldosas y poste en la base, linterna en la anilla, pluma en la punta del plumín, Brushbuddy en la base.
- Los materiales de baldosa y vidrio traen emisión en 0 para que un script la suba. **Todavía no se importaron en Unity** (faltan los `.meta`, prefabs y scripts de encendido).

## 2026-12-06 — Referencias de Witch Hat Atelier para modelar

- Busqué modelos ya hechos de la serie. Casi todo son STL de impresión, pagos o con licencia restringida, así que se modela todo en Blender salvo muebles genéricos CC0.
- Láminas para 7 props basadas en imágenes de la serie (Glowstone Path, Floatglow Lamp, Brushbuddy, pluma de Coco, varita de tinta y libro, Windowway; el espejo es diseño propio) en `Docs/Referencias/WHA/`, generadas con `laminas.py`. Sin código ni escena tocados.
- Correcciones de Tamara: pluma de Coco según fotos reales, linterna de Coco colgada de su soporte, baldosas lisas (3 variantes) con caminos Torre → Archivo → Lab. del lago y Torre → Taller, y Brushbuddy con manitos y patitas. Fotos de referencia en `fotos/`.

## 2026-12-05 — VR: manos del Quest sin mandos (prototipo)

- Al dejar los mandos, el juego pasa solo a manos rastreadas (XR Hands). Pellizco = gatillo (sobre un objeto al alcance: agarrar), puño = agarre, pellizco con el dedo mayor y arrastrar = joystick virtual (izq. caminar; der. girar, saltar, agacharse), palma izquierda a la cara + pellizco = menú.
- Botones nuevos bajo la barra de la muñeca (deshacer, soltar, goma, grimorio, ayuda, altura, limpiar dedo, reiniciar) y **tinta en el índice**: se carga en un tintero, un frasco o la muñeca y pinta sobre los lienzos. Las plumas siguen dando otros grosores.
- `HandGestureMath` (puro, con tests), `VrHandInput` (escribe un «mando virtual» en los transforms de los controles), `VrHandSkeleton`, `VrFingerInk`, `VrHandButtons`, `PlayerInputReader.Hands`. Asmdef: referencia a `Unity.XR.Hands`.
- EditMode 794/794 y smoke de Play PASS. **Sin probar en visor** (KI-159). Docs: MANOS_QUEST_PLAN, GAME_DESIGN, DECISIONS (ADR-040), KNOWN_ISSUES.

## 2026-12-06 — El Editor ya no se cuelga al salir de Play (DX11 primero)

- Causa: el Editor en DirectX 12 quedaba esperando para siempre en `Application.ExitPlayMode`. Lo encontré con una búsqueda binaria sobre las raíces de Pradera y probando `-force-d3d11`. Player Settings de Windows: APIs manuales Direct3D11 y Direct3D12, en ese orden (KI-161).
- `Tools/UnityDialogWatcher.ps1`: vigila los carteles modales de Unity y responde «Recovering Scene Backups» → No y «Packages with Errors» → Dismiss, para que las corridas de los agentes no queden trabadas.
- `HarnessPlaySmoke`: el chequeo de regeneración ahora busca un rompible con corte real (antes podía pasar sin probar nada). Smoke PASS (DX11, con XR y sin XR).

## 2026-12-05 — Física y destrucción F0: escombros reutilizables y regeneración

- Plan nuevo y aprobado: [FISICAS_PLAN](FISICAS_PLAN.md). Cada elemento rompe distinto: N1 en todo el mapa, piezas pre-fracturadas en objetos vistosos y terreno por bloques en zonas elegidas.
- `Reactions/DebrisBudget` (lógica pura, testeada) + `DebrisPool`: los escombros se crean una vez y se reutilizan, con tope de 64 en VR y 128 en PC. Una pieza quieta se congela a los 1,5 s, a los 12 s se encoge y vuelve al pool, y el reinicio los vacía. `Shatter` y `MeshBreaker` dejaron de usar `CreatePrimitive` y `Destroy` en caliente (antes: hasta 160 + 120 piezas con física durante 25 y 14 s).
- `World/Regrowth`: los huecos de `Breakable` se rehacen solos 120 s después del último corte, si el jugador no está a menos de 1,5 m. Está encendido por defecto (`PlayerPrefs libre.regrowth.on`). El reinicio sigue restaurando todo. Pendientes en KI-158.
- Tests `DestructionTests` y dos chequeos nuevos en `HarnessPlaySmoke`: tope de escombros y reinicio de lo roto.

## 2026-12-04 — Menú principal con el logo «Glyph Atelier» y música del equipo

- Logo a la derecha del menú: el círculo mágico gira lento (una vuelta por minuto) detrás del título. UI Toolkit no tiene máscaras de imagen: `MainMenu.Logo` dibuja el círculo girado en una RenderTexture con `Resources/UI/LogoCircle.shader` y lo borra donde la máscara del título es opaca (30 Hz, sin GC). Arte: `UI/Sprites/Logo/logo_title`, `Resources/UI/logo_circle` y `logo_circle_mask`.
- Columna: sin el título viejo; «SIMULADOR DE HECHICERÍA» y el subtítulo junto al sello nuevo (`seal2`) con el divisor nuevo (`divider1`).
- Botones: en hover/foco se estiran hacia la derecha (el borde izquierdo y la gema quedan fijos) en vez de correrse; gema `gem1`, que se enciende al presionar (`gem1_active`). Flechita dorada (`selector`) a la derecha del botón con foco: rebota suave, se desliza al cambiar de botón y al presionar brilla y se aprieta contra el botón.
- Música (`AudioDirector` + `MusicPlaylist`, testeada): el cue `music` tiene los 3 OST del equipo (`Audio/Music`, streaming Vorbis); la OST 1 suena una vez al arrancar y después la 2 y la 3 se alternan en bucle con fundido de 2,5 s, igual en el menú y en el juego. EditMode 748/748.

## 2026-12-05 — Integración de las ramas Lucio (arte) y vr-brazos (brazos VR)

- Merge de ambas ramas en `main`. `Pradera.unity` chocaba: quedó la de main y se regeneró con `MapBuilder.Build` sobre el código ya integrado. El cambio de `MapOverrides.json` que dejó el build en modo batch (rect del Canvas a 640×480) se descartó.
- El known issue de calibración de brazos VR pasó de KI-151 (repetido) a KI-157.
- EditMode 776/776 y `HarnessPlaySmoke` PASS (el primer intento del smoke se cerró por un fallo nativo de Mono al arrancar el Editor; el segundo pasó). Sin revisión visual ni prueba en Quest.


## 2026-12-04 — Hojas al viento, cielo #3692B8, pasto fuera del laboratorio y contorno sin borde cercano

- `World/AmbientLeaves` (nuevo, + `AmbientLeavesMath` testeado): cada 5–12 s una ráfaga de 3–8 hojas (`SpellWindLeaf`, colores verdes y otoñales) nace viento arriba del jugador, cruza girando y cae con ruido. Un solo ParticleSystem con `Emit`, sin allocations por frame; escala con `ParticleBudget.Scale` (VR). Lo crea `MapDetails.AmbientLeaves`.
- Cielo: cenit #3692B8 (referencia del equipo) y horizonte celeste claro #A8DBF0; la niebla usa el mismo horizonte. Nubes nuevas del equipo, mas pintadas (`tex_sky_clouds_02`), con borde suave en `AnimeSky` (cobertura 0,04–0,3).
- Pasto: `MapDetails.GrassAllowed` deja limpio un radio de 11 m alrededor del laboratorio (pedido de arte); en la escena se quitaron esos triángulos de las mallas de pasto sin regenerar el resto.
- Contorno (`Outline.shader`): las aristas internas (pasto, caras del terreno) se apagan de 0,6 a 1,8 × `fadeStart` (15–45 m) en vez de 7,5–17,5 m: se notaba un borde a pocos metros donde el suelo pasaba a verse más claro.
- Para pintar el suelo a mano: vista cenital y máscara inicial (`tex_ground_splat_01`: R arena, G tierra, B roca, negro pasto; 2048² sobre 208 m) en la carpeta de capturas. EditMode 746/746.
- Suelo pintado a mano: `StylizedLit` (`_GROUND_TEX`) lee la máscara del equipo (`Art/Textures/Ground/tex_ground_splat_01`, sin sRGB, clamp) cuando `_UseSplat` = 1 y reemplaza los pesos calculados del UV0 (conserva el tono del pasto). `StylizedGround` la usa con `_SplatRect` = (-104, -104, 1/208, 1/208). Los caminos siguen el trazo pintado en vez de los triángulos.
- Terreno suave: `MapBuilder.SmoothNormals` (normales promediadas por posicion, pesadas por area) quita las facetas de luz de los triangulos sin cambiar la forma ni los datos por cara; lo aplica `BuildTerrain`. El pasto 3D lee la mascara pintada (`GroundSplat`, editor): no hay matas donde se pinto camino, arena o roca (sin mascara, siguen los caminos calculados). Pasto rearmado en la escena. EditMode 746/746.

## 2026-12-04 — Luz estilo Genshin, cielo anime con nubes y cascada nueva

- Cielo: shader `AnimeSky` (skybox, apto Quest) con degradé horizonte–cenit, sol con halo y dos franjas de nubes del equipo (`Art/Textures/Sky/tex_sky_clouds_01`) que rodean el cielo por encima de las montañas y se mueven lento. `Sky.mat` pasa a este shader (se pisa el `_SunSize` heredado de Skybox/Procedural). El cielo queda bajo el umbral del bloom; solo el sol lo pasa.
- Luz: `MapBuilder.SetupLighting` es pública (menú *Map > Apply Lighting*): niebla del color del horizonte, ambiente menos azul, sol un poco más cálido. `ApplyCelLook`: dos bandas de luz con borde limpio, sombra fría y saturada (`_ShadowSaturation`, nuevo en `StylizedLit`) y rim cel del lado del sol en `Stylized`, `StylizedGround` y `StylizedRock`.
- Post-proceso (`MapDetails.PostProcess`): más bloom y saturación, contraste suave y `ShadowsMidtonesHighlights` (sombras apenas frías, luces cálidas).
- Cascada (`MapDetails.FallFoot`, reemplaza a FallSplash/FallMist): gotas nuevas (`SpellWaterDrops`), espuma acostada en el agua (`SpellWaterFoam`), vapor con los puffs del humo en blancos (`SpellMist`) y ondas chicas al pie (`WaterfallRipples`: una cada ~0,45 s, usa 4–5 de las 16 ondas del agua). EditMode 744/744; probado en Play sin errores.

## 2026-12-04 — Rocas con textura de piedra y relieve visible con luz en bandas

- Material `StylizedRock` (`StylizedLit` con `_ROCK_TEX`): las caras grises toman `tex_stone_01` (triplanar con normales) y conservan el brillo de su color de vértice, las verdes (musgo) toman el pasto y el resto queda igual. Lo usan las 40 rocas sueltas, los 4 peñascos, el círculo de piedras y el santuario (`MapBuilder.RockMaterial`, `MapStructures.Finish`).
- Roca más chica (3 m en el terreno, 2 m en las rocas) y normal más suave (0,5 y 0,7).
- `StylizedLit`: las bandas de luz salen de la cara y el relieve del mapa de normales suma aparte y sin cuantizar (`_BumpDetail`); antes las grietas chicas solo se veían donde cruzaban una banda, con brillos fuertes. Sin mapa de normales no cambia nada. EditMode 744/744.

## 2026-12-04 — Suelo pintado (pasto, arena, tierra, roca) y lago anime

- Terreno con las texturas del equipo (`Art/Textures/Ground`, `tex_<superficie>_<nº>_<mapa>.png`, importadas sin sRGB como el color de vértice): material `StylizedGround` = `StylizedLit` con `_GROUND_TEX`. La malla no tiene UVs de textura: pasto, arena y tierra se proyectan desde arriba y la roca es triplanar con mapa de normales (`tex_stone_01_normal`).
- `ValleyShape.GroundWeights` (misma mezcla que `GroundColor`): cuánto hay de arena, tierra y roca en cada triángulo, más el tono del pasto. `LowPolyMesh.Tri(..., extra)` lo guarda en UV0 (Vector4), `MapBuilder` lo escribe en el terreno y le pone `StylizedGround`; `SaveMesh` copia UV0 completo. Test `GroundWeightsTests`.
- Lago y arroyo (`StylizedWater`): celeste claro según la profundidad, líneas de espuma pintadas (`tex_water_foam_lines_01`) en dos capas que se mueven y se deforman con ruido (`vfx_smoke_noise`), más espuma cerca de la costa, línea blanca doble en la orilla, destellos del sol y niebla. La profundidad sale de `WaterShore` (nuevo): hornea la altura del terreno bajo el agua en `Art/Generated/WaterShore.asset` (RHalf); no usa la textura de profundidad de la cámara, que Quest no tiene. Se rehace en `MapBuilder.Build` o desde el menú *Map > Bake Water Shore*.
- Descubierto: la fuente Nunito SDF no tiene el carácter «…»; TMP pasa esos textos de Ellipsis a Truncate al cargar Pradera y la deja modificada.

## 2026-12-03 — Agua sin cinta, gotas más suaves y orbe de luz naranja

- Agua: se quita la capa `WaterStream` (cinta continua) de `Water.layers`; queda `WaterFoam`. El código de cinta (`ribbonCount`, `ShapeRibbon`, `_UVSwap`/`_UVScroll`) queda como opción sin uso.
- Gotas menos blancas: gradiente de `Water` (0,72; 0,92; 1) → (0,42; 0,76; 0,95) y `SpellWaterDrops` `_Intensity` 1,2.
- Orbe de luz: naranja con núcleo amarillo (`LightOrb` `_RimColor` amarillo, `CastFlourish.OrbColor`) y se mueve menos y más lento (ruido 0,04, frecuencia 0,25, giro 0,12). EditMode 742/742.

## 2026-12-02 — Arte pintado: lanzamiento (círculo, onda, destello), viento y espuma

- `Output/CastFlourish.cs` (nuevo): al crear cada hechizo, círculo mágico acostado en el sello durante la carga (gira y se deshace con ruido), onda expansiva y destello de impacto (flipbook) en el golpe; teñido con el color del elemento. Materiales como data en `Resources/VFX` (`CastCircle`, `CastShockwave`, `CastFlash`): si falta uno, esa capa no sale. Lo llama `SpellManifestation.Init`.
- `SpellParticle`: `_NoiseErode` (disolución con ruido al envejecer, requiere `_AgeStreams`) y `_LumShade` (el gris del dibujo sombrea). `ElementVfx.ApplyStreams`: los streams que pide el material se aplican también sin flipbook.
- Viento: `WindCurl` → `SpellWindSwirl` (`vfx_wind_swirl`, atlas 2×2 al azar, ondula y se disuelve), `WindLeaf` → `SpellWindLeaf` (`vfx_wind_leaf`), `WindStreak` → `SpellWindTrail` (`vfx_wind_trail`). `vfx_wind_swirl_strong` importada para viento concentrado (sin uso todavía). Agua: `WaterFoam` → `SpellWaterFoam` (`vfx_water_foam`). Humo del hechizo (`FireSmoke`) a grises claros.
- Proyecto actualizado a `origin/main` (fast-forward). EditMode 742/742.
- Fuego azul ("Enfriar"): `SpellManifestation.ApplyCoolTintToAll` pone además un `MaterialPropertyBlock` frío (núcleo, cuerpo, borde y puntas) y `CastFlourish` sale celeste (`cool`).
- Más arte del equipo: `vfx_water_drops` → `SpellWaterDrops` (`Water` y `WaterSpray`), `vfx_spark_atlas` → `SpellSparks` (`FireEmber`, `CrystalSparkle`, `CrystalGlint`), `vfx_earth_dust` [polvo2] → `SpellEarthDust` (`EarthDust`, `EarthDustPuff`).
- Looks (data): hojas más grandes, más y que viven 2 s (`WindLeaf` size 0,18, layerRatio 0,45); más estelas (`WindStreak` 60); viven más humo, brasas, brillos, polvo y espuma (solo visuales). `Water` size 0,11.
- Capas: `ElementVfx.AddLayer` ya no acorta la vida de la capa a la de la pista (las hojas, el humo y las brasas viven lo que pide su look).
- Luz quieta (sin chorro, abanico ni giro): `CastFlourish.CreateLightOrb`, un orbe `vfx_glow_soft` (`Resources/VFX/LightOrb`) que flota sobre el sello todo el hechizo, late y se mece con ruido.
- Agua anime: colores casi blancos con cian claro y más brillo (`SpellWaterDrops` 1,45). Salpicadura: impacto nuevo `WaterSplash` (flipbook `vfx_water_splash_flipbook`, acostado en el piso; campo `ElementLook.impactFlat`) además de las gotitas. Nota: los choques de partículas solo ocurren en tiempo real, no con `FastForward`.
- Ceniza ardiente: `GrassFire` publica `vfx_scorch_decal` (`Resources/VFX`) como `_BurnCracksTex` y `BurntGround.hlsl` hace brillar esas grietas con el calor de cada celda (se apagan solas cuando se enfría).
- Chorro de agua como cinta continua: capa nueva `WaterStream` (Trails en modo Ribbon, `ElementLook.ribbonCount`) con `vfx_water_stream` corriendo por la cinta (`SpellParticle` `_UVSwap` + `_UVScroll`). `ElementVfx.ShapeRibbon`: las partículas de la cinta salen por el centro, sin abanico ni ruido y a velocidad pareja (arco suave, no telaraña), y la cinta es ancha.
- Gotas: el estiramiento sale solo de la velocidad (`lengthScale` 1, `StretchPerSpeed`): quietas son redondas, al caer se estiran. `Water` turbulencia 0,7.
- Límites Quest (VFX-02): con presupuesto < 0,75 (VR y calidad baja) el fuego quieto no crea la base ancha ni el resplandor del piso (`BurnEffect.RichLayers`), y las cenizas escalan con el presupuesto.

## 2026-12-02 — VR: arreglos del testeo en Quest (tercera ronda)

Decisiones de Tamara por cuestionario; implementado con 4 subagentes en paralelo. Sin probar en visor: ver KI-156.
- **Inicio:** en VR el juego arranca con el menú principal (panel VR con rayo) y el jugador quieto en el nexo (`PlayerSpawn.HoldAtNexus`,
  `PlayerMovement.Hold`). Al elegir se recentra el visor y se pone la **cabeza** (no el origen del rig) en el punto de spawn, con corrección
  durante 2,5 s y ante `trackingOriginUpdated` (`VrRigMath`). Arregla aparecer fuera de la torre si el jugador se movió.
- **Giro con stick:** gira solo en XZ alrededor de la cabeza y re-apoya en el piso con un `SphereCast` (nunca baja al jugador).
- **Altura VR:** ojos de pie a 1,75 m (`VrHeadHeight.StandEye`, antes 1,65).
- **Inventario VR:** la barra flotante de la HUD ya no se muestra en VR. Nuevo **cinturón** (`VrInventoryBelt`: 3 ranuras con miniatura,
  frascos de tinta en la cadera derecha, grimorio en la izquierda; Agarre para tomar, soltar junto a la cintura para guardar) y **barra en la
  muñeca izquierda** (`VrWristHotbar`, estilo de la barra de PC, leyenda de controles VR). Lógica en `VrBeltMath`/`VrWristMath`.
- **Grimorio en VR:** Y (toque) o el botón de menú lo abren/cierran; el libro del cinturón se abre en la mano (`Grimoire.HoldInHand`).
- **Tinteros del inventario en VR:** mojar la pluma en el frasco del cinturón o tocar la tinta en la muñeca recarga (gasta un uso, como R).
- **Perillas del Laboratorio en VR:** agarrar y arrastrar la mano (arriba/derecha sube; 0,28 m todo el rango; `LabHandDrag`) + Stick derecho
  para ajuste fino (`IFineAdjustable`). Antes: giro de muñeca, al revés y poco sensible.
- **Lápiz en VR:** histéresis de contacto 6/35 mm y 0,15 s de tolerancia, háptica al apoyar y suave mientras toca, marca de la punta sobre la hoja.
- **Tinta:** el modo Libre gasta la mitad (`InkMath.FreeModeInkFactor` 0,5); el Duelo no cambia.
- **Tutorial:** las plumas de la torre empiezan vacías y los faroles se encienden con una pluma cargada; cartel/texto de recarga en PC y VR
  (incluye el tintero del inventario).
- Tests: `VrRigMathTests`, `VrInventoryMathTests`, `LabHandDragTests`, `TipContactTests` (768 EditMode en verde); PlaySmoke PASS.
- Docs: GAME_DESIGN (controles VR, perillas), KNOWN_ISSUES (KI-156).

## 2026-12-02 — Publicación automática en la Meta Horizon Store (canal ALPHA)

- `Tools/Quest/publicar-quest.ps1`: build del APK con `QuestBuild` en batchmode + subida con `ovr-platform-util` (como butler para itch.io).
  `Tools/Quest/guardar-secreto-meta.ps1` guarda el App Secret cifrado con DPAPI fuera del repo (los agentes no lo leen).
- `QuestBuild`: firma propia (`SpellSimulator-firma/firma.properties`, fuera del repo), `versionCode` creciente, `targetSdk` 34 e
  `installLocation=auto` (lo exige el validador de la Store). Primera subida: build 1561196730411230 en ALPHA de «Glyph Atelier».
- Docs: BUILD_QUEST §2b, STATUS (publicación).

## 2026-12-02 — Build Android (APK) para Meta Quest 3 standalone

- **`Editor/Quest/QuestBuild.cs`** (asmdef `SpellSimulator.Editor.Quest`): configura el grupo Android (IL2CPP ARM64, Vulkan, Linear, ASTC,
  minSdk 32, id `com.spellsimulator.quest`, permiso de Internet), XR Management con OpenXR en Android y OpenXR en Single Pass Instanced con
  Meta Quest Support + Oculus Touch + Hand Tracking. Genera `Builds/Quest/SpellSimulator.apk`. Se corre en batchmode (`-buildTarget Android`)
  para no cambiar la plataforma del editor abierto; también por menú `SpellSimulator/Build/Quest`.
- **Reconocimiento:** `SentisGlyphClassifier` usa CPU también en Android (antes GPUCompute).
- Docs: nueva [BUILD_QUEST.md](BUILD_QUEST.md) (modo desarrollador, instalar con MQDH/adb, Orígenes desconocidos, `adb logcat -s Unity`);
  KI-153 (sin probar en el visor + propuestas de rendimiento), KI-154 (binarios como punteros LFS en checkouts nuevos: build sin sonido).
- Verificado: build `PASS` con 0 errores (APK de 76 MB, ~2 min con Library ya importado; el primero tardó ~45 min), manifiesto con
  `com.oculus.intent.category.VR` y `supportedDevices` que incluye Quest 3 (`eureka`). No se probó en el visor.

## 2026-12-02 — VR, segunda ronda tras prueba de Tamara: tirar, punta que choca y alcance

- **Tirar:** 93 de 116 `Movable` se sostienen a distancia (`ObjectMover`) y la velocidad de la mano no incluía el giro de muñeca. Ahora sale con la velocidad del punto agarrado (`ThrowMath.GrabPointVelocity`: mano + giro con brazo ≤1 m), tomando el tramo más rápido de los últimos 0,2 s; lo pesado sale algo más lento, tope 18 m/s. El toque corto de grip ya no deja «pegados» los `Movable` (sí lienzos y libros), y apretar grip con algo a distancia ya no lo clava en el aire.
- **Lápiz:** la punta choca contra el papel y se desliza (`PhysicalTool.TouchCanvas` + `TipContactMath`): el lado de escritura lo da el cuerpo de la pluma, aguanta hasta 15 cm de hundimiento, margen de 0,06 s antes de cortar y casi sin retraso del estabilizador al apoyar.
- **Alcance VR:** rayo de agarre de 3 a 8 m (PC sin cambios).

## 2026-12-02 — VR: altura de cabeza fija, dos rayos, tutorial sin saltar/agacharse y puerta de viento más fácil (feedback de Quest 3)

- **Altura fija** (decisión de Tamara): `VrHeadHeight` (lógica pura) fija los ojos a 1,65 m (agachado 1,05; tumbado 0,45) sobre los pies, sentado o parado y con origen Suelo o Dispositivo. Del movimiento vertical real pasa el 25 % con tope de ±5 cm, contra una referencia que sigue a la cabeza a 0,2 m/s (sentarse o pararse no salta). `PlayerMovement.LateUpdate` acomoda el pivote del visor. Se quitó la calibración por altura real y el agacharse físico; agacharse es estado del personaje (acción de `PlayerInputReader` o `PlayerMovement.ToggleCrouch/SetCrouch`, `IsCrouched`). Mantener el clic del stick izq. 2,5 s re-centra la referencia. Tests: `VrHeadHeightTests`.
- **Rayos:** en VR se ven los dos rayos blancos siempre. Interactúa solo el de la mano activa (la última que apretó agarre o gatillo); el otro es un raycast visual (`DrawIdleVrRay`), sin hover.
- **Tutorial VR:** además del hueco de la viga, el muro bajo de la terraza tiene un hueco en el medio (`Tutorial_JumpWallBypass`) que da por hecho «saltar». `TutorialBypassZone` marca agacharse o saltar según la zona. Cartel VR de saltar actualizado. PC sin cambios.
- **Puerta de planta baja (viento):** el sensor invisible `DoorLatch_Bar` pasa de 2,5 kg y resorte (8; 2,5) a 1 kg y (5; 1,8): con a = F/m y desplazamiento a/k, abre con ~4× menos fuerza. Se aplica en ejecución (`TowerTutorial.Awake` → `TutorialCloth.Tune`) y el generador usa `TowerTutorial.DoorSensorMass`, sin regenerar la escena.
- Verificado en el checkout principal (parche temporal, revertido): compilación limpia, EditMode 738/738, `HarnessPlaySmoke` PASS. Sin probar en Quest ni medir el hechizo de viento real contra la puerta.

## 2026-12-02 — VR: arrojar objetos y dibujar con el lápiz tolerante (probado en Quest 3 por Tamara)

- **Arrojar:** la velocidad de la mano ya no sale de un solo cuadro suavizado (`vrVel`), sino de `Core/HandMotion` (buffer circular de ~0,12 s, lineal y angular, sin allocations). Soltar: rápido (≥1 m/s) lo arroja; casi inmóvil (≤0,2 m/s) lo deja flotando; en el medio **cae heredando la velocidad** (antes quedaba fijado en el aire con ≤0,8 m/s y no salía con <2 m/s). Un toque corto de grip ya no deja el objeto «pegado» si la mano va rápida. `PlayerInteractor.Throw(owner, v, w)` hereda también la velocidad angular, desfija (`PinnedBody.Unpin`) y despierta el cuerpo (`LaunchBody`). Lógica en `ThrowMath.Decide`.
- **Lápiz por contacto:** dibuja mientras la punta esté a ≤3 cm del plano del papel (≤4,5 cm una vez que empezó: histéresis), de cualquier lado, proyectando el trazo sobre la hoja (`DrawingCanvas.SignedPlaneDistance`). Si la punta atraviesa la hoja (hasta 4,5 cm) `PhysicalTool.LateUpdate` la deja apoyada en la superficie y `TipPressing` sigue activo: el trazo no se corta.
- Tests: `HandMotionTests`. Sin compilar/ejecutar en esta sesión (Unity abierto en otro checkout) ni probar en Quest.


## 2026-12-02 — VR: A salta, X deshace, agacharse en el stick derecho y giro suave opcional

- Bug: el tutorial decía «saltá con A», pero el salto estaba en el botón de la mano libre (con la pluma en la derecha era X, y A deshacía). Ahora **A salta siempre** y **X deshace siempre** (independiente de la mano de la herramienta).
- **Agacharse:** stick derecho abajo (alterna); arriba o A levanta. El clic del stick izquierdo ya no agacha (mantener: cartel / recalibrar). Arrastrando algo a distancia, el stick vertical solo lo acerca o aleja. Tamaño de la goma: stick derecho arriba, en ciclo. No se tocó la lógica de altura del rig.
- **Giro suave** (100°/s) como opción: grimorio → Opciones o Pausa → «Giro»; por defecto, a saltos de 45°. `PlayerSettings.VrSmoothTurn`.
- Textos actualizados: carteles de la torre, cartel de controles, grimorio, GAME_DESIGN. Las pistas «A/X: deshacer» de las herramientas se muestran como «X» (`ControlScheme`).

## 2026-12-02 — VR: la ayuda de la mano y el cartel de controles usan la estética de la HUD

- Feedback de Tamara: los carteles no respetaban la estética, eran grandes y aparecían en mal momento.
- `VrCard` (`UI/`): tarjeta de VR hecha con UI Toolkit y `SpellUI.uss` (pergamino, keycaps, Nunito) sobre una RenderTexture propia. La usan `VrHandHelp` y `VrControlsPanel` (que pasa de 1,7 m oscuro a 0,95 m de pergamino).
- `VrHandHelp`: solo con el gesto de girar la palma a la cara, mirándola de cerca (≤ 0,6 m) durante 0,45 s; nunca con gatillo apretado, caminando, mano en movimiento o menú abierto; mano vacía = sin cartel; máximo 5 filas, 22 cm, y queda quieta al aparecer. Tests: `VrHandHelpTests`.
- Propuesta de rediseño de controles (sin aprobar): [CONTROLES_VR_V2_PLAN](CONTROLES_VR_V2_PLAN.md).

## 2026-12-02 — Controles por dispositivo: iconos, hotbar según PC/VR/gamepad y ayuda en la mano (Quest 3)

- Plan: [CONTROLES_VR_PLAN](CONTROLES_VR_PLAN.md). «Grip» pasa a **Agarre** (botón del dedo medio) y «Gatillo» (índice) en carteles de la torre, cartel de controles (`VrControlsPanel`) y ayuda; se explica en el primer cartel y en el pie del cartel completo.
- `ControlScheme` (lógica pura, `UI/`): traduce las pistas escritas con teclas de PC a VR o gamepad (cacheado, sin allocations por frame; omite teclas sin equivalente como Tab/F) y arma texto enriquecido para carteles 3D (`[Agarre]`, `[A]`...). `ControlDeviceTracker`: VR si hay visor, gamepad si fue lo último usado, si no PC. La HUD (hotbar, mano secundaria y pistas junto a la mira) usa ambos; keycaps redondos de color para A/B/X/Y y en píldora para gatillo/agarre/stick (`SpellUI.uss`). Tests: `ControlSchemeTests`.
- `VrHandHelp` + `VrHandHelpText`: al mirar un control (≤ 0,8 m, ±30°) aparece un cartelito con lo disponible en ese momento: pistas de la herramienta equipada o de lo agarrado (incluye «mojá la punta en un tintero para recargar») y lo fijo de esa mano. Accesores en `PlayerInteractor.VrHelp.cs`. No se tocó agarre, lápiz ni `PhysicalTool`.
- Pendiente: un cartel de controles por piso de la torre (requiere tocar el mapa); probar todo en Quest.

## 2026-12-02 — HUD del duelo y cartel de sala en UI Toolkit: se ven en VR (PVP-14)

- `NetHud` deja IMGUI (`OnGUI`) y arma el cartel de sala y el HUD del duelo (ronda, marcador, vidas, tinta, cuenta atrás, resultado) como elementos UI Toolkit colgados del `UIDocument` de la HUD. Ese documento comparte el `PanelSettings` con `VrUiPanel`, así que en Quest salen en el panel flotante igual que el resto de la HUD. Textos rearmados solo al cambiar; barras actualizadas solo si cambian (sin allocations por frame).
- `NetDuel.DrawHud` pasa a `GetHudState(ref HudState)` (solo datos).
- Revisión VR (sin cambios de código): UI-01 ya está (en VR `FindViewTarget` no marca vista completa, así que no sale «Tab: Vista completa»); KI-054/KI-095 resueltos en código (HUD, menú y lector comparten `PanelSettings` y se muestran en `VrUiPanel`). Lo que falta es medirlo/verlo en Quest: ver KI-151.
- EditMode 718/718; `HarnessPlaySmoke` no llegó a terminar (quedó en RUNNING, sin errores en consola); sin probar a mano ni en VR.

## 2026-12-02 — Brazos articulados en VR

- `VrArmsRig` monta el FBX local en el rig VR, con muñecas rastreadas por los mandos y hombros estimados desde el visor. `VrGripPose` cierra cada dedo hasta el collider del objeto de esa mano. El agarre a distancia tiene una pose propia.
- El visual lee el estado de `PlayerInteractor`, incluidos los agarres por toque corto y las herramientas equipadas. El interactor sigue decidiendo cuándo el objeto se suelta, se arroja o queda flotando.
- Verificación en Unity 6: EditMode 722/722 y `HarnessPlaySmoke` en Pradera, con chequeo del modo PC. La calibración en Quest queda en KI-157.


## 2026-12-01 — Partículas con arte pintado: primer flipbook (fuego)

- `SpellParticle.shader`: opción `_UseTex` + `_MainTex` + `_FlipbookTiles` (columnas, filas). Con textura, la forma sale de la imagen (luminancia × alfa: sirve fondo negro o transparente) y el color sigue saliendo del gradiente del look; lo más claro se calienta hacia `_RimColor`. Sin textura todo queda como antes (formas procedurales).
- `ElementVfx.ConfigureFlipbook(ps, material)`: enciende o apaga el Texture Sheet Animation según el material (una pasada por la grilla en la vida de la partícula). Se llama en `ElementVfx.Apply` y en los tres sistemas de `BurnEffect` (llamas de objetos, fuego del pasto, chispas), que comparten el material de la llama.
- Primer arte: `Art/VFX/vfx_fire_surface_flipbook.png` (4×4, 512 px) es fuego **quieto sobre superficies**: va en el nuevo `SpellFlameSurface.mat`, asignado al campo nuevo `ElementLook.surfaceMaterial` del look Fire (`SurfaceOrMain`). Lo usan las llamas de objetos y del pasto (`BurnEffect.Create`/`CreateGround`); las chispas y el chorro del hechizo siguen con `SpellFlame.mat` procedural hasta tener arte de brasas.
- Con arte pintado, las llamas de objetos se dibujan sin estirar (Billboard, un poco más grandes) y sin encogerse al final: el dibujo ya trae su animación (`ElementVfx.UsesTexture`).
- Fuego v3 (fondo transparente): `SpellParticle` suma `_TexAlpha` (silueta por alfa), `_VerticalTint` (color del material: borde `_EdgeColor` naranja, cuerpo `_BaseColor` amarillo, núcleo `_RimColor` casi blanco y `_TopColor` rojo solo en las puntas de cada cuadro) y `_AlphaCut` (borde nítido). `SpellFlameSurface` pasa a alfa (no aditivo) con `_Intensity` 1,2: sólido y brillante con el bloom.
- `BurnEffect.PlantPaintedFlames`: las llamas pintadas quedan plantadas (sin velocidad, gravedad, ruido ni deriva; espacio local; `VerticalBillboard` con pivote en la base), más grandes, viven ~1 s (recorren el flipbook), respiran de tamaño y se espejan al azar. Menos llamas a la vez (`PaintedRateFactor`).
- Fuego por capas (estilo anime continuo): shader nuevo `FireSheet.shader` (máscara pintada `vfx_fire_mask2` + dos octavas de ruido que suben: ondula, come los bordes desde arriba, base fundida con el suelo, rampa borde→cuerpo→núcleo con puntas rojas; desfase por partícula con Custom Vertex Streams StableRandom/AgePercent). `SpellFireBody.mat`. Campos nuevos del look: `surfaceBodyMaterial` (alfombra de láminas anchas encimadas, `BurnEffect.AddFireBody`) y `surfaceGlowMaterial` (resplandor horizontal en el piso, `AddGlow`, usa `SpellParticleAdditive`). Las lenguas (flipbook v4, fondo negro) quedan encima, más chicas.
- `SpellParticle`: `_FrameBlend` (mezcla entre cuadros vía streams UV2 + AnimBlend, los arma `ElementVfx.ConfigureFlipbook`), `_TexWobble` (ondulación dentro del cuadro) y `_MaskGain` (fondo negro: el gris del relieve queda sólido). Las texturas nuevas son de prueba de arte (512 px).
- Fuego: `vfx_fire_mask3` pasa a ser la máscara del cuerpo (`SpellFireBody`); las láminas toman la proporción de la máscara (`BodyWiden`, menos láminas si es ancha) y `FireSheet` suma `_SideFade` (costados suaves). Cenizas pintadas: campo `surfaceEmberMaterial` + `SpellFireEmbers.mat` (atlas 2×2 `vfx_fire_embers`, celda al azar: `_FlipbookTiles.z = 1` en `ConfigureFlipbook`); `BurnEffect.ConfigureEmberClouds` convierte las chispas en nubecitas de brasas que suben. Máscara 4 importada como prueba (sin uso). Capa base: campo `surfaceBaseMaterial` + `SpellFireBase.mat` (`vfx_fire_mask5`, menos erosión): franja baja y ancha pegada al piso bajo el cuerpo (`AddFireBody(..., "FireBase", sortingFudge 4)`, `GroundBaseRate`).
- Humo pintado: shader nuevo `SmokePuff.shader` (bocanada = celda al azar del atlas `vfx_smoke_puffs` [humo2]; se disuelve en jirones con la edad usando el ruido pintado `vfx_smoke_noise` [humo4]; toon de dos tonos) + `SpellSmokePuff.mat`. Lo usan la capa `FireSmoke` del hechizo (antes `SpellSmoke` procedural, que queda sin uso) y el campo nuevo `surfaceSmokeMaterial` (`BurnEffect.AddSmoke`: bocanadas que suben sobre el fuego quieto). `ElementVfx.ConfigureFlipbook` arma los streams UV + StableRandom + AgePercent cuando el material tiene `_AgeStreams`. `vfx_smoke_noise_bubbles` [humo5] importada como alternativa.
- Por qué: el arte de partículas pasa a ser data (texturas), no código; guía de pedidos para el equipo de arte fuera del repo. EditMode 718/718.

## 2026-12-01 — HUD y menú: lote de la auditoría que había quedado sin subir (UI2-01/02/03/04/10)

- Textos del HUD y avisos a 16 px (la etiqueta de cartucho queda en 14 px); las pistas del HUD reutilizan sus elementos en vez de recrearlos; el menú se navega con el stick izquierdo (gamepad y mando VR) con repetición contenida; las motas se animan a 30 Hz y solo con el menú visible; el hover en VR usa la clase USS `vr-hover`.
- Integrado sobre los 16 commits de Ale (hasta `f2ef97f`). EditMode 718/718; sin `HarnessPlaySmoke` y sin probar a mano ni en VR.

## 2026-11-29 — Lago y viento: que sus ejercicios se puedan hacer (KI-150, primera tanda)

- **Lago:** la pizarra fija pasa a ser el caballete de siempre (movible, con slot y botón), que arranca **invertido** (`CanvasEasel.startReversed`, nuevo parámetro `reversed` de `CanvasDesigns.Easel`): se dibuja mirando al lago y el hechizo sale por detrás. Sin el marco viejo; cajas en la línea de tiro; cartel corregido («de espaldas al agua» estaba al revés).
- **Viento:** las cajas del campo pesan 0,5 kg (antes 6: el viento nunca vencía el rozamiento); el aro queda clavado en el pasto (centro a 0,75 m) y la caja C en su línea, a 2,5 m.
- **Harness:** el jugador gira el caballete hacia el blanco; la cámara del PC se ubica en el puesto (no es hija del cuerpo); «en el agua» cuenta una caja que flota; muestra el plan del campo (Burst/Jet/Hold). Viento + columna se prueba con dos columnas opuestas (como la receta «ráfaga»: con una sola el chorro se tuerce 55°).
- Resultado (ideal): lago columna OK (empuja 5 m), viento + dos columnas OK; siguen sin salir dispersión del agua, soplido y levitación del viento y el aro (detalle en KI-150). EditMode 718/718, smoke PASS.

## 2026-11-28 — Prueba en masa de los ejercicios de tutoriales (`HarnessTutorials`)

- `World/Map/TutorialChallenges.cs` (data pura + `TutorialChallengesTests`): 15 ejercicios de los carteles de tierra, lago, fuego y viento (sello pedido, dónde va el papel o qué lienzo fijo, dónde se para el jugador, objetivo y blancos) y 11 variantes «torpes» (temblor, glifos chicos, anillo abierto, papel girado/inclinado/corrido, más lejos, combinada).
- `Editor/HarnessTutorials.cs`: los juega en Play (más los 4 de la torre), lanza con `SpellCaster.Cast`, mide el entorno y escribe `Logs/harness-tutorials.txt` con % por ejercicio y capturas. Uso en HARNESS.
- Línea de base: ningún ejercicio es «sencillo» todavía; hallazgos en KI-150 (no se tocó el mapa: hay otro agente trabajando ahí). EditMode 718/718.

## 2026-11-28 — Duelo en red: kit en la arena, caída al vacío, pitch y abandono del anfitrión (PVP-05/06/11/13)

- PVP-06: en cada ronda sale una pluma (el pincel común del restocker, `CanvasRestocker.DefaultPenTemplate`, registrada en `NetTemplates`) junto a los tres papeles de cada lado.
- PVP-05: el anfitrión revisa si un duelista quedó 10 m por debajo de la plataforma (`DuelRulesMath.FellOff`); en la ronda la pierde, y siempre reaparece en su lado.
- PVP-13: `PlayerLook.ResetPitch` al teletransportar: se llega mirando al horizonte.
- PVP-11: si el anfitrión se va con el duelo en marcha, el cliente ve «¡ganaste el duelo por abandono!» (`DuelRulesMath.HostLeftMessage`).
- Tests: `DuelRulesMathTests` (712 EditMode); bots de duelo con dos chequeos nuevos (pluma por lado, caída) 18/18; build de bots regenerado. Smoke de Play verde.

## 2026-11-27 — Docs finales del rework del mapa (paso 12, parte de docs)

- `PRUEBA_MANUAL_MAPA.md` nuevo: lista para recorrer en PC y Quest lo hecho en el rework (torre, Nexo, Archivo, campos, vida, circuito).
- `STATUS` (estado 2026-11-27), `ROADMAP` («Siguiente»), `GAME_DESIGN` (recorrido actual del mapa), `KNOWN_ISSUES` (KI-149) y el tracker del plan al día. Falta la prueba manual.

## 2026-11-27 — Circuito exterior del late game (paso 11b del rework del mapa)

- `ValleyShape.Paths` suma 6 tramos (D26): viento → santuario → círculo de piedras → atalaya → puesto → cabaña del norte → cueva → cabaña del bosque → torre, esquivando cada sitio a radio + 3,6 m. Ningún sitio cambió de lugar; los pinos y rocas sobre el trazado desaparecen solos al regenerar.
- Tests: `ValleyShapeTests.Paths_CircuitReachesTheLateGameWithoutCrossingIt`; el punto de árboles del test viejo se corrió a (38, 28). EditMode 709/709, smoke PASS.

## 2026-11-27 — El mundo responde: faroles de libros y estandartes de campo (paso 11 del rework del mapa)

- `ReadBeacon` (Learning): prende un objeto al leer su libro, por eventos (`LibraryBook.BookRead`, `Discovery.Discovered`), sin Update; al prenderse por una lectura suena el aviso de los faroles del tutorial.
- `MapBeacons` (Editor): farolito al costado de cada atril de libro (11) y estandarte del color de cada campo de elemento (4) que brilla al leer su libro de hechizos. Decisión D35 (Ale).
- Play Smoke: 15 faroles/estandartes y su estado coincide con lo leído. EditMode 708/708, smoke PASS.

## 2026-11-26 — Vida del jugador en modo Libre y palanca «sin daño» (paso V del rework del mapa)

- El jugador ahora **recibe daño** en Libre (D28): `PlayerVitality` le pone `Health` (100), se regenera 8/s tras 6 s sin daño, avisa en el HUD con vida baja y al morir **reaparece en el Nexo** con la vida llena. En Duelo no interviene.
- **Palanca «Sin daño»** en el laboratorio (D33, `NoDamageLever` + `NoDamageSetting` en PlayerPrefs): la primera vez lo desbloquea y lo enciende; después alterna. `Health.Invulnerable` y `Health.Heal` nuevos.
- Tests: `VitalityRulesTests` (4); Play Smoke: daño, palanca y reaparición. EditMode 708/708, smoke PASS. `GAME_DESIGN.md` actualizado (antes decía «sin morir»).

## 2026-11-26 — Postes con flechas y etapa sugerida en el tablero (paso 9 del rework del mapa)

- **Postes con flechas** (D31, decisión de Ale): uno en el Nexo (Torre, Laboratorio, Entrenamiento, Archivo, Lago) y otro adentro del Archivo junto a la entrada (Agua, Fuego, Tierra, Viento, Nexo). Una palabra por flecha, del color de su zona en el tablero, legible por las dos caras. Datos en `Scripts/World/Map/Signposts.cs`, malla en `Editor/Map/MapSignposts.cs` (después de `MapStructures`, apoyado sobre el piso real).
- **Tablero del mapa** (D32): los marcadores de la etapa sugerida laten (+18 %, sin allocations). `LearningFlow` (lógica pura) decide la etapa por libros leídos; `MapStageHighlighter` (en el tablero) la recalcula al leer un libro o reiniciar el progreso. `TowerMap.SetSuggested/IsSuggested`.
- Tests: `SignpostsTests` (4) y `LearningFlowTests` (4); Play Smoke chequea los postes (2 y 20 palabras) y el latido. EditMode 704/704, smoke PASS.
- Decisiones D31-D34 anotadas en `MAPA_FLUJO_PLAN.md` (incluye: interruptor «sin daño» en el laboratorio y casitas en espera).

## 2026-11-26 — Portal del Archivo (paso 8b del rework del mapa)

- Portal nuevo `archive` («Portal del Archivo») adentro de la rotonda, al sur (`ValleyShape.ArchivePortal`, (0, −52,6)), compacto y mirando al centro (`MapStructures.Archive.cs`). Identidad en `portals.json`: **agua + flotar + convergencia**. Atajo de ida y vuelta con el portal del estudio (frente a la torre, junto al Nexo), según D17.
- `glifos.json`: «Caminos del valle» (`portals-valley`) anota también `archive`. `WorldZones.json`: rombo del portal en el tablero, corrido a (0, −54) para no tapar el marcador del Archivo. Color propio en `PortalVisualCurve.TintFor`.
- Tests: `PortalRecipeTests` pasa a 5 identidades y revisa que el libro del valle enseñe Archivo y estudio; Play Smoke: 5 portales atravesables y el del Archivo adentro de la rotonda, con la llegada sobre el piso. EditMode 696/696, smoke PASS.

## 2026-11-24 — Libros de hechizos por elemento en sus campos (paso 7 del rework del mapa)

- `glifos.json`: los libros mixtos se parten en uno por elemento: **Hechizos de agua** `spells-water` (light_rain, downpour, wave, water_lance, water_draw, water_orb; absorbe «Aguas y mareas»), **de tierra** `spells-earth` (earth_spike, stone_wall, wall_bend y `thrown_rock`, que sale de asedio), **de fuego** `spells-fire` (small_flame, blaze, pyreball, ring_of_fire, flame_shot) y **de viento** `spells-wind` (wind_fan, whirl, updraft, wind_breath, grasping_wind, wind_wall). «Arte de asedio» queda con `fire_wall`. Se borran `spells-wind-water`, `spells-fire-earth` y `spells-water-deep` (quien los había leído los ve sin leer: aceptado). El campo `book` de los 21 hechizos afectados (`Data/Spells/*.json`) se actualizó.
- Mapa: cada libro en su campo (`StandBook` en `EarthWorkshop`, `WaterLab`, `FireField`, `WindField`; se sacaron los atriles decorativos vacíos). «Arte de asedio» pasa de la atalaya a la **cabaña del bosque**; la **cabaña del norte** queda sin libro hasta que haya libros avanzados (decisión de Ale); el círculo de piedras se queda solo con `portals-valley`.
- Tests: `SpellTests` revisa los 4 libros por elemento; Play Smoke chequea que estén en el mundo y que los mixtos ya no. EditMode 695/695.
- **Pendiente:** libro «Sellos, runas y lienzos» del entrenamiento (requiere páginas de texto en el lector; decisión de Ale: después). **Observado:** el libro `elements` («Los cuatro elementos») no está colocado en ningún lado del mundo (ya pasaba antes de esta tanda; la torre usa los tomos I y II).

## 2026-11-24 — Las tiendas salen de la rotonda y la pérgola se cierra

- **Tiendas de la entrada** (`MapRestocker`): ya no están en el arco norte del Archivo. Forman un arco FUERA de la rotonda (radio ~13,2 m), con el frente hacia el centro: lienzos a 50°, sellos a 103°, tintas a 127° y plumas a 151° (ángulo desde +X; fórmula de guinada 270 − ángulo), dejando libres los caminos de entrada (~75°), de viento (~25°) y de agua (180°). Conservan el rediseño de colores (madera del Archivo, toldos crema con acento apagado). `ValleyShape.ArchiveFlatRadius` sube a 18 y el despeje de árboles a 17 m.
- **Pérgola**: anillo completo con 15 columnas, vano de entrada de 3,2 m integrado al anillo (centrado a 82°), aro de vigas y 10 faroles en todo el contorno; estantes de la memoria a r 8,1 (NE y NO); cartel de bienvenida afuera, a 2,5 m del eje del camino. ~3990 triángulos estáticos (límite 4000; columnas de 6 lados).
- Corrige la nota anterior de esta tanda («tiendas rediseñadas en el lugar»): no alcanzaba, se reubicaron.

## 2026-11-24 — Archivo, campo de tierra y campo de agua (pasos 3, 4 y 5 del rework del mapa)

- **Archivo** (`MapStructures.Archive.cs`, subagente Opus): rotonda abierta de 9 m en (0, −46): piso de losas con mosaico rúnico, 10 columnas en r 8,8 más el pórtico de entrada norte (pérgola en «C» abierta al norte porque los puestos ocupan ese arco), estandartes de los 4 elementos, tres nichos con sus libros **reales** `variants`, `motion` y `shape` y su zona de prueba, altillo con `rare` y mesa de alquimia decorativa, mesa central con atril vacío (`primeros-hechizos`, aún no existe) y estantes vacíos para los lomos de `DiscoveryState`. Esos 4 libros no estaban colocados en ningún lado desde el rework de la torre: ya se pueden leer. Terreno llano a 13 m (`ValleyShape.ArchiveFlatRadius`) y pinos despejados a 14 m.
- **Arcos según los caminos reales** (no según el plan): agua al oeste, fuego al suroeste (por el camino sur), tierra al este y viento por un mástil al noreste (el camino de viento sale por detrás del almacén de lienzos). Ver KI-148.
- **Tiendas de la entrada** (`MapRestocker`): rediseñadas en el lugar para que combinen con el Archivo (decisión: mover tiendas ya armadas no aportaba nada y rompía la lógica de reposición): madera del tono de las columnas y toldos crema con un acento apagado por puesto (verde salvia, terracota, azul tinta, ocre; los tonos de los estandartes). Funcionalidad intacta.
- **Campo de tierra**: `EarthWorkshop` pasa de (40, 30) a (20, −50), de cara al sureste (hacia la montaña: lo que rompe o lanza no apunta al campo de viento ni al Archivo). **Campo de agua**: `WaterLab` de (−44, 1,3) a la orilla sur del lago (−22, −30,3; `FindLakeside` con ángulo 300° y mínimo de distancia al agua relajado a 1,42).
- Play Smoke: chequeo del Archivo (rotonda, los 4 libros, 0 pinos adentro). EditMode 695/695. Pines de sitios actualizados.

## 2026-11-24 — Campos de fuego y viento (paso 6 del rework del mapa)

- **Sitios fijos** `FireField` (−18, −50) y `WindField` (26, −34), r 8, en `MapStructures.Sites()` (antes del santuario y los peñascos). `ValleyShape.Height` aplana ambos discos (plano hasta 5,6 m, suave hasta 8) y `ClearVegetation` los despeja a 10 m sin tocar `CanPlantTree` (el bosque no se reordena). Constantes `ValleyShape.FireFieldCenter/WindFieldCenter/ElementFieldRadius`.
- **Campo de fuego** (`MapStructures.FireField.cs`, subagente Opus): claro de ceniza con anillo de 13 piedras abierto hacia el camino, fogata apagada, 3 blancos inflamables (estacas, muñeco de paja, leñera) con perfil `Arbol` (arden 30 s y quedan carbonizados, no se destruyen: se puede practicar varias veces), abrevadero, mesa con papeles y tintero, atril VACÍO para `spells-fire` y 3 carteles. 546 triángulos estáticos.
- **Campo de viento** (`MapStructures.WindField.cs`, subagente Opus): 3 veletas y 2 mangas con bisagra, soga con 5 telas, aro-diana a 9 m, 10 hojas + 3 plumas livianas (`Flutter`), cajas livianas, mesa con papeles y tintero, atril VACÍO para `spells-wind` y 3 carteles. Frente al norte (el sitio mira a la pradera).
- **Reubicados por el campo de viento**: santuario (34, −36) → (44, −38); peñasco 1 (20, −28) → (28, 17) (a 8,5 m del campo no cabía; revierte la decisión de MAP-08 de esta tanda); por arrastre, peñasco 3 → (47,75, −25,70) y peñasco 4 → (22,75, 31,30). `StructureSitesPinTests` actualizado y con test nuevo (terreno llano y sin pisar otros sitios).
- `WorldZones.json`: zonas `fire-field` y `wind-field` (17 zonas; la fila agrupada «Campos de elemento» sigue en el paso 9).
- Play Smoke: chequeo de ambos campos (estructuras, blanco con `ElementReactive`, veleta con `HingeJoint`, carteles, mesas y 0 pinos a < 8 m). EditMode 695/695.
- **Pendiente:** los atriles están vacíos hasta el paso 7 (`StandBook` con `spells-fire`/`spells-wind`; al usarlo hay que borrar el atril decorativo de cada campo). Ver KI-147.

## 2026-11-24 — Peñasco 1 se queda en (20, −28) (MAP-08)

- Decisión: `Crag_1` no se muda a (40, 30) (sitio del taller de tierra desde la tanda anterior; el camino al viento queda a 9,5 m). Se anotó en `MAPA_FLUJO_PLAN.md` (§ bitácora y tabla v2) y en `MapStructures`; `StructureSitesPinTests` ya fija (20, −28). MAP-07 ya estaba resuelto en `d3b6b9d`.

## 2026-11-24 — Catálogo del mapa de la torre: portal exterior y Archivo (MAP-01, MAP-02 parcial)

- `WorldZones.json`: el portal `tower-study` ahora apunta al origen `StudyPortal` (14 m al sur de la puerta de la torre, nueva constante `ValleyShape.StudyPortal`, que usa también `MapStructures.StudyPortal`); el rombo ya no cae dentro de la torre. Textos de `tower` y `tower-study` al día con el rework (torre-tutorial, portal afuera).
- Zona nueva `archive` (origen `Archive` = `ValleyShape.ArchiveCenter`, antes en `MapRestocker`). El mapa pasa de 14 a 15 zonas y 4 portales. `WorldZoneCatalog.TryResolveShape` resuelve `Archive` y `StudyPortal`.
- Tests: el catálogo exige `archive` y `PortalDelEstudio_EstaAfueraDeLaTorre`. EditMode 694/694.
- **No se agregaron `fire-field` ni `wind-field`**: los campos de fuego y viento todavía no existen en el mundo (pasos 4–6 de `MAPA_FLUJO_PLAN.md`) y un marcador sobre pradera vacía confundiría. Se suman en el paso 9, con el grupo «Campos de elemento» (4 chips en una fila de la leyenda).

## 2026-11-24 — Zonas de práctica fuera de la pista del Laboratorio (MAP-05)

- `CanvasDesigns.PracticeZones`: las zonas junto a los senderos no se arman sobre la plataforma ni la pista del Laboratorio (`InLabKeepOut`, con margen de 3,4 m) y, si el punto cae ahí, se corren hacia la torre (`PathBacktrack`). Test en `TrainingLayoutTests`.
- Mapa regenerado: «Entrada del campo» (`Path9`) pasó de (~28, −2), pegada a la pista, a (~17, 2), a 8 m del centro. «Camino al campo» (`Path8`) ya no se genera: quedaba a 9 m de la anterior y la reemplaza. Hay 2 zonas de sendero en vez de 3.
- `MapOverrides.json`: se quitaron las 10 entradas huérfanas `Practice/*_Path8` y `*_Path9` (posiciones absolutas que ya no corresponden).
- Aviso para quien regenere el mapa: `MapLayout.CaptureManualEdits` compara contra `Logs/MapBaseline.json` (local, no versionado). Tras un `pull` con cambios de mapa ese baseline queda viejo y `Build` guarda como «ajustes manuales» todo lo distinto (+1500 líneas en `MapOverrides.json`). Antes de regenerar: recargar la escena y llamar `MapLayout.SeedBaselineFrom(escena)`.
- El texto del cartel de `Path9` («Aquí empieza el campo de práctica») quedó viejo: el campo de práctica ya no existe (ver tarjeta de `WorldZones.json`).

## 2026-11-24 — Tutorial: radio exterior de la puerta (MAP-04) y arreglo de compilación

- `TutorialRules.InDoorway` ahora tiene cota exterior (`BarrierRadius - 0,3`): caminar por la pradera al sur de la torre ya no cuenta como cruzar el vano. Test sumado en `TutorialRulesTests`.
- MAP-03 (`ArrivalMargin`) **no aplica**: el pivote del jugador va a 1–1,7 m del piso (+0,85 m de salto) y `PassedAt_CountsTheFloorsBelowTheTerrace` ya lo fija; bajar el margen de 2,6 a 1,0 rompería el salto. El hallazgo contaba desde y=15 como si fuera el pivote.
- `VrControlsPanel`: `UiFonts` con nombre completo (`main` no compilaba y el Editor abría en Modo Seguro).

## 2026-11-23 — Texto y contraste de libros (LIB-07, LIB-13, UI2-06, UI2-07, UI2-08)

- Grimorio: autosize mínimo 50 % e interlineado 4 en páginas densas (menos recortes).
- Lector: notas y folios con más contraste, fondo oscuro del lector al 25 % (no suma a `FocusMode`), foco visible (borde dorado) en `.nav`, cierre y «Aprender».
- `VrControlsPanel` usa `UiFonts.Body`. Pospuestos: LIB-04 (fuente por URL en USS), LIB-05 (aviso de páginas sin leer).

## 2026-11-23 — Libros en VR: lector del mundo y grimorio flotante (LIB-01, 03, 06, 08, 09, 10, 11, 12, 14, UI2-05)

- **Auditoría** `Docs/AUDIT/05_libros_ui.md` (24 hallazgos: libros, grimorio y otras UI) y briefs 14-16.
- **Lector de libros** (`BookReaderUI`, `VrUiPanel`, `LibraryBook`): ahora abre también en VR como panel con puntero por rayo; gamepad con cruceta/stick y botón este; un libro ya leído no vuelve a «aprender».
- **Grimorio**: el stick der. en VR pasa páginas y no hace snap-turn con el libro abierto; `ReturnDistance` 12 → 3,5 m y T con el libro lejos (> 2 m) lo trae de nuevo a la vista; rotación X/Z congelada mientras flota (libre al agarrarlo); sujeción desde 0,6 m; modo fijo con **B** en PC (y Select en gamepad) y B Touch en VR con el grimorio abierto; textos de ayuda actualizados (si cambian controles: `GAME_DESIGN.md`, `GrimoireTexts`, `PlayerInputReader`).
- `VrControlsPanel`: sin apertura automática larga (15 s, se cierra al moverse).
- Pendiente de probar en visor: que el lector comparta el `PanelSettings` del menú en VR. Tests 691/692 al correr; el que falló (`Cerca_NoVuelve`, distancia vieja) se ajustó, sin re-ejecutar.

## 2026-11-23 — Grimorio sólido y empujable

- `Grimoire`: el cuerpo pasa de cinemático a dinámico sin gravedad (masa 0,6, amortiguación lineal 2,5 y angular 4) y el collider de agarre deja de ser trigger: el jugador y los hechizos lo empujan y no se atraviesa. `DriveKinematic` ahora es false (el movedor lo sigue por velocidad).
- En modo fijo (B) vuelve a cinemático y sin colliders; al salir restaura la pose y frena. Al abrir (T) se resetean las velocidades.
- Sin probar a mano (jugador empujándolo, VR, atascos contra paredes).

## 2026-11-23 — Menú: resaltado pegado, botones del tutorial y respuesta al hover

- Al sacar el mouse de un botón se quita el foco (`PointerLeaveEvent` → `Blur`); antes quedaba resaltada la última opción.
- Botones «Hacer el tutorial»/«Saltear» (creados en runtime): color crema, negrita y contorno; salían con el texto negro del `Button` por defecto.
- Respuesta: el retardo escalonado de la entrada (hasta 0,6 s) también aplicaba al hover. Ahora se quita al terminar la entrada y `.mm--ready` acorta las transiciones a ~0,14 s.
- Sin probar a mano en el Editor.

## 2026-11-23 — Agua, pilas de lienzos, DisplayStock y UI menores (FIS-06, FIS-07, MAP-06, MAP-07, UI-02, UI-04)

- **FIS-06**: `WaterMath.EffectiveBuoyancy`: sin perfil de material, los cuerpos pesados (> `MaxFloatMass`) se hunden en el lago. **FIS-07**: el hechizo sobre el agua también prueba el punto donde su dirección corta la superficie (`RaycastHorizontalPlane`). Dos tests nuevos.
- **MAP-06** `CanvasPile`: enfriamiento (`refillDelay` 1 s) antes de reponer el lienzo. **MAP-07** `DisplayStock`: sin lambdas ni allocations al limpiar sueltos.
- **UI-02** pista "Clic: Resaltar" en marcadores de zona; **UI-04** `FloatingNote` duplica el texto en el reverso.
- Pospuestos: FIS-04, MAP-08, UI-05/06/07 (requieren escena/asset o rediseño). Tests 692/692; sin probar a mano.

## 2026-11-23 — Shaders: quemado en muros y culling de ondas de agua (VFX-03, VFX-05)

- **VFX-03** `BurntGround.hlsl`: `ApplyBurntGround` recibe la normal y funde el quemado a 0 en superficies verticales (`smoothstep` 0,3-0,6 sobre `abs(normalWS.y)`); sin texturas nuevas. Suelos horizontales idénticos.
- **VFX-05** `StylizedWater.shader`: ondas de impacto por tramos de distancia a la cámara (16 hasta 20 m, 8 hasta 32 m, 4 hasta 45 m, 0 más lejos) con atenuación suave y bucles de cota constante.
- Compilan sin mensajes; sin probar visualmente ni en Quest.

## 2026-11-23 — Presupuesto de partículas, viñeta VR y limpieza de físicas (VFX-02, VFX-07, FIS-05/08/10/11/12/13/14)

- **VFX-02**: `ParticleBudget` en `GraphicsQuality` (escala de emisión y tope de partículas vivas por perfil: VR 0,5x/2000, Baja 0,5x/2500, Media 0,75x/4500, Alta 1x/8000). Los efectos lo leen al instanciarse.
- **VFX-07**: política pura `PostProcessPolicy`: en VR se desactivan viñeta, motion blur, DoF, grain, lens distortion y aberración cromática (Bloom y color quedan); se aplica al iniciar y al cambiar calidad.
- **FIS-05** el daño de `MagicWorld` omite entidades cristalizadas. **FIS-12** `EarthShapes` limpia estado estático al reiniciar. **FIS-13** buffers de 64 a 256. **FIS-08/10/11/14** limpiezas menores (GrassFire, Flutter, LevitationMath, GroundReactions). **FIS-15** pospuesto (`TODO(FIS-15)`).
- Tests EditMode: 690/690. Sin probar en Quest real.

## 2026-11-23 — Auditoría de Antigravity y primeros arreglos urgentes (físicas, daño en duelo, shader)

- **Auditoría** (`Docs/AUDIT/`): 4 informes de solo lectura (mapa+UI, modelado+VFX, físicas, PVP; 60 hallazgos), plan (`PLAN_URGENTE.md`) y briefs cerrados (`briefs/`). Tareas cargadas en el Trello de SpellSimulator.
- **FIS-01 viento (`MagicField.WindDrag`)**: tras multiplicar por `windGain` la aceleración superaba el tope (~10x); ahora `WindMath.ClampAcceleration` la acota a `MaxWindAcceleration` (45 m/s²). Test en `WindMathTests`.
- **FIS-02 enfriamiento (`MagicField.ApplyCool`)**: pasaba `fixedDeltaTime * envelope` como peso a `AddExposure`, y `ReactionModel.Step` ya integra por dt: el frío quedaba ~50x más débil. Ahora pasa `envelope` como el resto de los campos.
- **FIS-03 agua (`WaterVolume`, `FloodZone`)**: cuerpos con varios colliders se daban por salidos cuando salía el primero; ahora se cuentan colliders por cuerpo (`WaterMath`) y se retira al llegar a 0. Test en `WaterMathTests`.
- **PVP-03 daño en duelo**: los duelistas eran inmunes a impactos y fuego (`ImpactDamage` solo dañaba a quien ya lo tenía). `NetDuel` lo agrega en runtime y el daño pasa por `Health.Damage` en el servidor; constantes `DuelImpactFactor`, `DuelMinimumImpactSpeed`, `DuelMaximumImpactDamage`, `DuelBurnDamagePerSecond` en `DamageModel`. Pendiente probar en juego que los colliders del prefab generen colisiones en la raíz.
- **VFX-01 `Binarize.shader`**: reescrito en HLSL/URP con instancing estéreo (mismo nombre y propiedades). Pendiente probar en Quest.
- Verificación: compilación 0 errores, EditMode 687/687. Herramienta: `agy-jaula` ahora admite corridas simultáneas (contador de corridas + candado).

## 2026-11-22 — VR: altura calibrada, pluma que apunta donde apunta el rayo y cartel de controles

- **Altura (`PlayerMovement`)**: al empezar (y al pedirlo) se calibra la altura del visor: con origen en Suelo se confía en la altura real; si el visor queda en Dispositivo (Quest Link) se suma la altura de ojos de PC (1,6 m). Antes la cabeza empezaba a 0 m y agacharse (-0,95 m) enterraba al jugador. Además la caída de la cámara se acota siempre para que la cabeza no baje de 0,5 m del suelo, y al levantarse ya no se aplica un hundido momentáneo.
- **Pluma/goma en VR (`PhysicalTool.OnInteract`)**: la punta quedaba ~70° torcida respecto del rayo del controlador (`vrRayPitchOffset`), así que ni el contacto ni el rayo alcanzaban el lienzo. Ahora la punta se alinea con ese mismo rayo (`PlayerInteractor.VrRayPitch`). Si el gatillo no alcanza ningún lienzo, avisa en la HUD y registra punta/dirección/máscara en el log. **Sin probar en el Quest.**
- **Cartel de controles (`VrControlsPanel`)**: texto 3D flotante con todos los controles; sale solo a los 3 s de empezar (40 s) y se abre/cierra manteniendo 0,8 s el clic del stick izquierdo; seguir hasta 2,5 s recalibra la altura (iguala a la de PC). El clic del stick izquierdo ahora agacha al **soltar** (toque corto).
- Docs: `GAME_DESIGN` (controles VR), `GrimoireTexts` (fila del stick). Captura del cartel: `Docs/Capturas/vr_controles_panel.png`.

## 2026-11-19 — Un solo caballete para todo el mundo: 4 patas, botón con E y los del tutorial ya no se caen

- `CanvasDesigns.Easel` es el único caballete (campo, zonas de práctica, tutorial y el lienzo gigante): A de madera con 2 montantes adelante y **2 patas atrás** (el hechizo sale entre ellas sin tocar la madera), maderas que se tocan en el perfil, travesaños y tablero inferior. Las variantes solo cambian el tamaño (`width` x `height`, masa según el área). Se reemplazaron los soportes `Stand` viejos (gigante y zona «enmarcada»).
- Botón de invertir: ahora se usa con **E** (antes con clic, y no mostraba ningún aviso al apuntarlo); avisa en pantalla el sentido elegido.
- Tutorial: `Easel_Earth`/`Easel_Door` se volcaban porque el lienzo cinemático anidado empujaba a la madera; `EaselCollisionFilter` ignora esas colisiones (medido en Play: quedan de pie y dormidos).
- Tests 684 y smoke PASS. Sin probar a mano en PC/VR.

## 2026-11-19 — Puestos del Archivo: lapiceros con plumas reales, tintas, sellos y libreta circular

- **Cinco modelos de pluma/pincel** (`ToolModels`): pluma fina (la de siempre), lápiz hexagonal, pincel redondo, pincel plano y brocha; crecen de tamaño con el grosor. Plantillas `Pen`, `Pencil`, `Brush`, `FlatBrush`, `BigBrush` (las tres nuevas con `BrushTier`, que aplica ancho y nombre del catálogo). Se repartieron por las mesas de la biblioteca, el piso 1, el escritorio de cuadernos y el campo (sobre todo lápiz, pincel y pincel plano).
- **Tienda de plumas:** cinco lapiceros con 5/5/5/4/3 plumas reales cada uno; se agarran como cualquier pluma (van a la mano y la barra) y el hueco repone otra (`DisplayStock`). Se quitaron los tarros-botón y los tinteros del estante. `CanvasRestocker.DispenseBrush(i, toHand)` usa el modelo de cada tamaño y puede poner la pluma en la mano.
- **Puesto de tintas** y **puesto de sellos** (nuevos, junto a los otros dos): frascos portátiles reales por clase (E los guarda como cartucho) y estampas S/M/L vacías; ambos se reponen con `DisplayStock`.
- **Libreta circular:** sus hojas ahora son un disco (antes un cuadrado sobre la tapa redonda) — `CanvasFactory`.
- Verificado por captura en Play y agarrando una brocha por código (reposición ok); no se probó a mano con mouse/VR ni se corrió el smoke.

## 2026-11-19 — Atril rehecho: caballete en A, botón con flechas circulares y caballetes del tutorial movibles

- Se quitó la base/plinto del atril: ahora es un caballete en A (dos montantes inclinados, pata trasera, travesaños y un tablero abajo), sin herramientas ni bandeja. Colliders por pieza (hijos), objeto físico de 25 kg (`MovablesSetup.MakeMovable`).
- Botón de invertir el sentido: disco oscuro sobre el tablero de abajo con dos flechas circulares doradas (textura `EaselReverseIcon.png`, generada por código en `CanvasDesigns.ReverseIconMaterial`).
- Los caballetes del tutorial (`Easel_Earth`, `Easel_Door`) usan el mismo cuerpo y también son físicos y movibles; su lienzo sigue fijo al caballete y apunta a su blanco.
- Docs: `GAME_DESIGN.md`. Tests 684 y smoke PASS; no se probó a mano en PC ni VR.

## 2026-11-19 — Tutorial: piso 1 de tierra, piso 2 con pedestales y arreglo de las rampas

- **Piso 1 ahora es de tierra.** El caballete (`Easel_Earth`) trae la plantilla fantasma de `thrown_rock` en marrón (`TutorialPaperGuide.ghostColor`), la roca lanzada empuja la puerta (misma `TutorialCloth` con bisagra) y el cartel dice «Calcá la tierra marrón». Libro nuevo `earth-primer` («Tomo II: la tierra») sobre la mesa del piso 1; el `wind-primer` pasó al atril de la planta baja y el de «los cuatro elementos» ya no se coloca (queda en el JSON).
- **Piso 2:** se quitó la mesa de práctica. Tres estaciones juntas en el lado norte del disco (junto a la baranda del hueco, fuera del camino este-oeste): 1) pedestal con una hoja acostada y un papel fantasma semitransparente flotando encima; 2) igual, con el fantasma parado; 3) la diana (colgada de la baranda). `TutorialExercise` ya no usa un trigger: solo cuenta la hoja de SU pedestal, soltada y flotando en el fantasma y con la postura pedida (`TutorialExerciseRules.PaperAtSpot`, +2 tests). Antes la luz de «agarrar» se encendía con cualquier lienzo flotando en la zona. Los dos lienzos flotantes de práctica quedan donde estaban.
- **Escaleras (traba):** el cierre del hueco (`Tutorial_Rail*_End`, collider de 2,2 m a 61°) cortaba la rampa que pasa por encima (a 1,7 m del piso) en los pisos 1 y 2; ahora su collider es de 1 m. Además los colliders de las barandas del hueco se corrieron 10 cm del pasillo de la rampa y miden 4 cm de grosor. Medido con barridos de cápsula (radio 0,3) por 6 carriles de las 3 rampas: 81 choques antes, 0 después.
- Se quitó el cartel «Reja cerrada» de la terraza (`Note_Tutorial_Gate`).
- Pendiente (rediseño de la terraza, a aprobar): carteles en el camino, espacio útil, pared rara y punto de aparición.
- Docs: `HarnessSpellTest` suma el caso roca→puerta del piso 1.

## 2026-11-19 — VFX de fuego y viento: llamas, humo, brasas y rizos de aire

- Shader `SpellParticle`: tres formas procedurales nuevas (sin texturas): `_Shape 5` llama (lengua con ruido que sube y se erosiona al envejecer, núcleo caliente), `6` humo (bocanada irregular) y `7` rizo de aire (arco en C que gira).
- Fuego: cuerpo de llamas aditivas (blanco-amarillo → naranja → rojo) + capas `FireSmoke` (humo oscuro que sube lento) y `FireEmber` (brasas con estela corta). Presupuesto 160+70+50 partículas.
- Viento: capa `WindCurl` (rizos giratorios) como lectura principal, cuerpo de motas más tenue (stretch 3→1) y estelas más curvas (turbulencia 2.2) y menos numerosas. Ojo: `FallMist` y `LabWindVisual` comparten el look Wind.
- `ElementLook.variation`: variación de opacidad por partícula. Todo se genera con `ElementVfxSetup` (menú «Setup Element Looks», ahora incluye fuego).
- Pendiente: agua y luz.
- Docs: este changelog.

## 2026-11-19 — Sin marcos de cara, atriles físicos, puerta de la torre hacia afuera y puerta con bisagra en el piso de viento

- Se quitan los marcos dorado/azul, la flecha y el botón del marco (`CanvasFrame`, `CanvasFaceButton`, `CanvasFrameBuilder`) y `FiringFace`: todo lienzo dispara por la cara donde se escribe (como antes de Bloque A); F da vuelta los sueltos.
- Atril con slot: ahora es un objeto físico pesado (`MovablesSetup.MakeMovable`: Rigidbody 25 kg + `Movable`), con base maciza; el lienzo lo sigue (`CanvasEasel.LateUpdate` + `PhysicalCanvas.FollowEasel`). Botón con flechas circulares (`EaselReverseButton`) invierte el sentido de disparo del atril (`DrawingCanvas.SetReversedByEasel`, regla pura `CanvasRules.EffectiveInkSign`); se apaga al sacar el lienzo. Se elimina el giro de 45° por clic.
- Puerta principal de la torre: cierra en la cara exterior del muro y se abre hacia afuera (90°, contra la mejilla del zaguán).
- Piso 1 (viento): la «tela» pasa a ser una hoja de tablones con `HingeJoint` (eje vertical, pegada a la pared) y resorte flojo: viento, agua o una caja la abren con fisicas (no se teletransporta); una vez abierta queda donde la dejan y deja pasar al jugador; el rearme del tutorial la cierra.
- Docs: `GAME_DESIGN.md`, `LIENZOS_PLAN.md`.

## 2026-11-18 — Almacén con bahías para las hojas L y carteles en Lora
- Las dos hojas L (1 m) estaban fuera del puesto: ahora el almacén mide 6,5 m con mostrador central de 3,9 m y **dos bahías laterales cubiertas por el mismo toldo**, con postes que las separan, donde van las peanas L.
- Los títulos de cartel (tiendas y carteles de práctica) pasan de Caveat Brush a **Lora**; plaquetas y pizarras siguen en Nunito. Caveat Brush queda generada pero sin uso.

## 2026-11-18 — Migración de tipografías (Nunito / Lora / Caveat Brush)
- **Nunito** pasa a ser la fuente por defecto de TMP (`TMP Settings.asset`) y de la UI Toolkit (`:root` de `SpellUI.uss`: HUD y menú). **Lora** va en el grimorio (`GrimoireTexts.MakeText`) y en el lector de libros (`.reader`). **Caveat Brush** queda para títulos de cartel (tiendas y carteles de práctica); pizarras y plaquetas pasan a Nunito.
- Assets TMP movidos a `Resources/Fonts` (`UiFonts` los carga en runtime) con Liberation Sans de respaldo. En Play: Lora 44 textos del grimorio, Nunito 237, Caveat 23.
- El panel F3 de debug (Text-Compiler / Text-Predictions) **no es obsoleto**: lo alimenta `SpellCaster` por `DiagnosticBus` y se muestra con F3 (arranca oculto); se dejó como está, en Liberation Sans.

## 2026-11-18 — Tipografía de carteles (Caveat Brush) y borrador de estética de UI
- Fuente Caveat Brush (OFL) en `Assets/_Project/Art/Fonts/` y generador de assets TMP `Editor/FontBuilder.cs` (menú `SpellSimulator/Fuentes/Generar tipografias`). Los carteles, pizarras y rótulos de los dos puestos del Archivo ya la usan.
- `Docs/UI_ESTETICA.md`: tipografías propuestas (cuerpo pendiente: Nunito o Lora), paleta y reglas. Migrar HUD/grimorio/libros es otra tanda.

## 2026-11-18 — Almacén de lienzos: pilas con lienzos reales (sin botones)
- El selector (Tipo/Tamaño/Forma/Hojas/SACAR) se reemplazó por **9 pilas** con un lienzo real flotando sobre cada una: 3 libretas (S redonda, M, L; **siempre 8 hojas**) y 6 hojas sueltas (S/M/L × cuadrada/rectangular). Las dos L van en peanas de piso a los lados del puesto.
- Nuevo `CanvasPile` (Scripts/World): cuando el jugador agarra el lienzo de exhibición (deja de flotar) la pila repone otro igual; lo llevado cuenta para el tope de 8 sacados de `CanvasRestocker` (`SpawnDisplay`/`Release`). `PhysicalCanvas.PinUntimed()` lo deja flotando sin el límite de 60 s. En red no hay exhibición.
- Verificado en Play: las 9 pilas aparecen y al sacar una se repone (59 → 60 lienzos). Falta probar a mano el agarre con mouse/VR.
- Costo: 9 lienzos de exhibición suman 9 RenderTextures permanentes (vigilar en Quest).

## 2026-11-18 — Restocker rehecho como dos puestos en el Archivo
- `MapRestocker` arma ahora la **Tienda de plumas** (cinco tarros con un pincel cada uno; tocar el tarro saca ese pincel) y el **Almacén de lienzos** (rollos, pilas y un tablero de pedido inclinado con botones redondos y SACAR), con toldo rayado, farol y cartel. Mismo `CanvasRestocker` y mismas acciones: la lógica no cambia.
- Ya no están en la torre: van a la entrada del Archivo, en (±7,5, +5,5) respecto de (0,−46), girados 25° hacia el camino. El plano del Archivo (Antigravity) los ponía en z = +11,5, pero ahí quedaban dentro del entrenamiento y de su línea de tiro; se corrieron.
- Plano y plan del Archivo: `Docs/Archivo/archivo_plano.svg` y `ARCHIVO_PLAN.md` (generados por agente externo; sin revisar por Tamara, las coordenadas de las tiendas están desactualizadas).
- Falta probar a mano (PC/VR) el clic sobre los tarros y botones.

## 2026-11-18 — Restocker: pinceles y selector de lienzo/libreta (Bloque C de LIENZOS_PLAN)

- Mueble `Restocker` (armado por `MapRestocker` con primitivas): 5 pinceles del catalogo (`BrushRules`) y selector de tipo (lienzo/libreta), tamaño S/M/L, forma y hojas (1-8) con boton SACAR. Logica pura en `RestockRules` + `RestockRulesTests`.
- `CanvasFactory` crea en juego el lienzo/libreta desde un `CanvasSpec` (marco de cara, hojas, tapa); `CanvasRestocker` lleva el tope (8 por clase, se borra el mas viejo) y no guarda nada: al recargar desaparece. En red no saca nada.
- Ubicacion provisoria: biblioteca de la torre, junto a la mesa de trabajo (el Archivo de la pradera aun no existe; al construirlo basta mover el objeto).
- Harness: checks «lienzos C» en `HarnessPlaySmoke`. Docs: `LIENZOS_PLAN.md`.

## 2026-11-18 — Float y levitation: fisica propia sobre objetos y VFX distintos

- `MagicField.ApplyLevitationSigns` + `LevitationMath` (con tests): float = zona suelta, lo liviano (<= 40 kg) pierde casi todo el peso, sube despacio hasta una altura y se mece; levitation = agarre firme, la caja queda suspendida a una altura fija y anclada al eje (con viento se desplaza hacia donde apunta el signo). Antes solo funcionaba `Hold` (y float no lo generaba). Float/levitation solos ya no empujan con la rafaga ni la exposicion.
- VFX: float = motas grandes que suben y se mecen; levitation = haz fino + anillos que suben. Sin base generica debajo cuando van solos (con columnas el chorro sigue).
- Harness `HarnessModifierMatrix`: variantes float y levitation con una caja de 1 kg (informa altura); filtros `SessionState` OnlyElements/OnlyVariants. Fuego/agua: float 0.5-0.8 m subiendo, levitation 0.47 m estable. Viento/luz dependen de la escala del sello (viento levantaba a ~4 m, luz casi no despega): revisar a mano.

## 2026-11-18 — VFX: signos con forma propia sin la base generica debajo

- `SpellManifestation`: con crush, orb, billowing, focus, gather, collection, repetition o region ya no se lanza la rafaga/chorro/abanico generico (misma distancia y tamano en todos los hechizos, sobre todo en fuego): el signo es el efecto. La fisica (`MagicField`) sigue leyendo el plan completo. Cool, empower, entwine y weave siguen modificando la base.
- Pendiente (propuesto, sin implementar): float y levitation sin efecto fisico claro sobre objetos apoyados en el papel (`MagicField` solo sostiene con `Hold`, y float no genera `Hold`).

## 2026-11-18 — VFX de signos, segunda pasada: forma propia, region, tinta resistente y estabilidad

- `SpellManifestation` (ahora `partial`): crush = onda de choque plana + escombros en golpes repetidos; billowing = nube opaca y grande que crece; focus = haz largo + punto de mira giratorio; gather = estelas planas hacia el sello; collection = nucleo estable sobre el sello + pulsos desde todos lados; repetition = flujo invertido (lluvia que cae al sello) + anillo-reloj. Base reducida a ~10 % con esos signos.
- `region` (`SpellManifestationExtras.ApplyRegion`): anillo de fuego, cortina de agua, muro de viento, perimetro de luz, domo de cristal y cerco de polvo de tierra.
- `waterproof`: anillo de destellos palidos que repele gotas. `stability` baja: ruido en particulas, chispas (`Sign_Unstable_Crackle`) y parpadeo de luz. Logica pura en `SpellVisualExtrasMath` + `SpellVisualExtrasMathTests`.
- Harness `HarnessModifierMatrix`: encuadre aislado (capa propia, fondo liso y disco de suelo, sin arboles ni postes), cuerpos fisicos del hechizo incluidos y borrados entre capturas, espera en tiempo real para tierra/cristal (anclaje) y 3 extras (region, waterproof, stability_low) fuera del conteo: `DONE n=84 extras=18`.
- Fix: `HarnessPlaySmoke.cs` tenia un `Split('\n')` roto con salto de linea literal (no compilaba).
- Sutiles aun: viento (crush, spread, gravity, waterproof), tierra solida (cool, entwine, spread, gravity: el cuerpo es la roca), waterproof en general. Docs: `MODIFICADORES_AUDITORIA.md` (tandas 2 y 3 hechas, salvo la parte fisica de region/waterproof).

## 2026-11-18 — Lienzos, bloque B: pinceles (BrushSpec) sin deslizador de grosor

- `Core/BrushSpec.cs`: `BrushSpec` (grosor, punta, forma) y `BrushRules` (catálogo de 5 pinceles, ancho de los ToolDefinition viejos, gasto de tinta). `PhysicalTool.ApplyBrush` convierte una pluma en un pincel; el ancho del lápiz y el pincel de siempre no cambia.
- Se quita el grosor elegible de plumas/pinceles (rueda, stick VR y fila de la HUD); la goma conserva su tamaño. Textos del grimorio y `GAME_DESIGN` actualizados.
- Reconocimiento: `TensorRasterizer` usa 2 px fijos, así que el trazo grueso no lo afecta (test `BrushRulesTests`). Punta y forma son datos para el restocker; todavía no cambian cómo se estampa la tinta.

## 2026-11-18 — Lienzos, bloque A: lienzos unificados, cara de disparo y atriles con slot

- `CanvasSpec`/`CanvasRules` (tamaños S/M/L, formas, 8 hojas máx.) con `CanvasRulesTests`; `CanvasDesigns` ajusta todo lienzo del mapa al preset más cercano (`Snap`).
- Marco de cara de disparo (`CanvasFrame`, `CanvasFaceButton`, `CanvasFrameBuilder`): dorado/azul + flecha; el botón de la esquina invierte `InkSign` sin mover el lienzo.
- Atriles con slot (`CanvasEasel`): acople al soltar/dejar flotando cerca, cambio de lienzo, giro de 45° con clic en la base. `PhysicalCanvas` suma `Dock/Eject/Home`. Los caballetes del tutorial siguen fijos.
- `NotebookPages`: máximo 8 hojas. Docs: `GAME_DESIGN.md` (lienzos), `LIENZOS_PLAN.md` (plan y limitaciones).

## 2026-11-18 — Lienzos, bloque 0: laboratorio sin poste y «Limpiar efectos»

- El papel de prueba del campo flota (se quitó `LabPaperStand`); sigue moviéndose y girando con los controles del banco (Lado/Distancia/Altura/Giro/Inclinac./Tam. papel).
- Botón «Limpiar efectos» (`LabBenchAction.ClearEffects`, `Lab/LabEffects.cs`): despawnea manifestaciones, fragmentos, marcas/rocas del suelo y fuego de pasto; no toca cajas, papel ni lienzos. Sin efecto en red.
- Botones del panel derecho: 2 filas de 4 (`LabBenchLayout.ButtonColumns`, paso 0,105 m).
- Plan general: `Docs/LIENZOS_PLAN.md`. HarnessPlaySmoke: chequeo nuevo «lienzos 0» y primer error de consola en el resultado.

## 2026-11-18 — Modificadores VFX: Alto contraste, diferenciación clara de signos y corrección de ancla

- **Diferenciación inconfundible de signos (`SpellManifestation.cs`, `SpellVisualModifierMath.cs`, `ElementVfx.cs`):**
  - **Atenuación base:** con signos dominantes la emisión base (Jet/Burst) baja al 20–25%, evitando opacar las pistas de signo.
  - **Crush:** fragmentos sólidos grandes en 3D (mesh cubes/rock shards vía `ParticleSystemRenderer`) cayendo y estallando con destello de choque.
  - **Orb:** membrana/esfera traslúcida con borde Fresnel del color elemental envolviendo el efecto y columna base al 20%.
  - **Billowing:** nube enorme lenta y esponjosa (partículas ~3.8x, baja velocidad, sin hundimiento).
  - **Cool:** tinte blanco/azul forzado en todas las partículas del hechizo (`colorOverLifetime`/`startColor`) más vaho gélido descendente.
  - **Empower:** efecto 1.6x más grande, destellos brillantes continuos e intensidad de luz x2.6.
  - **Entwine:** espiral estrecha densa de alto contraste alrededor del eje con avance longitudinal.
  - **Focus:** haz fino láser directo hacia delante con base reducida y destello en la boca.
  - **Gather vs Collection:** `gather` con succión centrípeta radial continua; `collection` con pulsos periódicos hacia un punto focal sobre el sello.
  - **Repetition:** reflujo cinemático donde las partículas retornan al sello acompañadas de pulsos de eco.
  - **Weave:** dos hélices gruesas entrelazadas en rotación opuesta.
  - **Spread / Gravity:** `spread_high` amplía notablemente el cono y radio; `gravity_low` genera flotación ascendente visible.
  - **Ancla y gravedad (Tierra y Cristal):** elevación del ancla en superficies y atenuación de gravedad extrema en Shuriken para evitar que el efecto se hunda bajo el terreno.
- **Tests EditMode:** `SpellVisualModifierMathTests.cs` actualizado con validaciones para `GetCollectionParams` y suite completa en verde.

## 2026-11-18 — Saltear tutorial: sin pared invisible en la puerta

- `TowerTutorial.Skip()` apaga los colliders de las trabas de la puerta (el sensor de viento invisible `DoorLatch_Bar` bloqueaba el vano); `ResetTutorial` los reactiva. Sin probar a mano.

## 2026-11-18 — Modificadores VFX: Tanda 1 (signos y parámetros visuales visibles)

- **Tanda 1 de auditoría (`Docs/MODIFICADORES_AUDITORIA.md` 3.5, 3.6, 3.3, 3.4 y 4.3–4.5):** se hicieron visibles en el VFX (`SpellManifestation.cs`) los 10 signos modificadores presentes en `SpellPlan`: `crush` (estallido de fractura/impacto), `orb` (membrana/caja esférica orbital), `billowing` (nubes voluminosas y lentas), `cool` (tinte frío y vaho gélido), `empower` (sobretensión energética y multiplicador de luz), `entwine` (zarcillos constrictores en espiral), `focus` (mira fija/haz guía directo), `gather`/`collection` (succión centrípeta), `repetition` (inversión temporal y pulsos de eco) y `weave` (emisores gemelos en doble hélice desfasada 180°).
- **Diferenciación elemental sextupla:** cada signo cuenta con parámetros visuales únicos (forma, color, tamaño, emisión y dinámica orbital/radial) para Fuego, Agua, Viento, Tierra, Cristal (Tierra cristalina) y Luz mediante `ElementLook`.
- **Apertura de cono (`spell.spread`):** el ángulo y radio del cono ahora combinan la apertura de dispersión con el foco y la convergencia en todos los elementos.
- **Gravedad de partículas (`spell.gravity`):** modula el `gravityModifier` en todos los sistemas Shuriken del hechizo, permitiendo flotación gradual o ingravidez.
- **Rendimiento y arquitectura:** lógica pura en `SpellVisualModifierMath.cs` (sin `MonoBehaviour`), bucles indexados con cero allocations en `Update`, y suite de pruebas EditMode en `SpellVisualModifierMathTests.cs`.

## 2026-11-18 — VR: interfaz de PC en panel flotante, altura, lápiz y objetos grandes

- **Interfaz (`VrUiPanel`):** el HUD y el menú principal de PC (UI Toolkit, el mismo `PanelSettings`) se dibujan en una RenderTexture 1920x1080 mostrada en un cuadro delante de la cabeza (sigue la mirada con retraso; con el menú abierto queda quieto). Se apunta con el rayo de cualquier mano y el gatillo aprieta el botón (`NavigationSubmitEvent`). Clic del stick der. = menú (se quitó ahí el atajo de «dar vuelta la hoja»). El menú ya no se lleva la cámara a la órbita en VR. Se borraron `VrMenu` y `VrWristHud` (los de la 4.ª prueba).
- **Altura:** el origen XR va a los pies del cuerpo (tracking Floor); agacharse con botón baja ~0,95 m (antes 0,5); agacharse de verdad no baja de más. (Antes la cabeza quedaba ~1 m por encima.)
- **Viga del tutorial:** vuelve a ser obligatoria; en VR se abre un pasillo en el medio (zona `TutorialBypassZone`) que da por hecho «agacharse». La reja sigue igual.
- **Lápiz:** en VR se sostiene con la punta hacia adelante (como en PC); apoyar la punta contra un lienzo (≥ 2 mm de presión) dibuja/borra sin gatillo (`PhysicalTool.TipPressing`); el rayo a distancia se suaviza según la velocidad (temblor); ayuda de controles de VR en `HudHints`.
- **Objetos grandes** (cajas, rocas, grimorio): en VR ya no se pegan a la mano; se sostienen a distancia como en PC (`ObjectMover` con el rayo/rotación de la mano; stick der. adelante/atrás acerca/aleja; grip suelta, soltar quieto = flota, con envión = arroja).
- Sin probar en el visor. Riesgos: orientación vertical de la textura del panel, y que el `PanelSettings.targetTexture` se aplique en caliente.

## 2026-11-18 — VR: lápiz con colisión y movimiento más suave

- **Lápiz con colisión (`PhysicalTool.LateUpdate`):** la punta no atraviesa lienzos ni el mundo; se empuja la herramienta a lo largo de la normal de la superficie, recalculado cada cuadro desde la mano (sin estado), así la punta no tiembla y se desliza sobre el papel.
- **Movimiento VR (`PlayerMovement`):** cuerpo sin fricción contra paredes, escalones de hasta 0,5 m que se suben deslizando (no de golpe) y también al avanzar en diagonal, para no quedar trabado en umbrales (laboratorio) ni tener que saltar.
- Sin probar en el visor; los 0,5 m y la velocidad de subida (2,2 m/s) son estimaciones.

## 2026-11-18 — VR, 4.ª prueba: causa raíz (Camera.main nulo), menú VR, dibujo por contacto, perillas

- **Causa raíz:** la cámara del visor no tenía el tag `MainCamera`, así que `Camera.main` era null en VR. Eso rompía: el avance según la mirada (caminaba según el cuerpo, que solo gira con el giro a saltos), la HUD de la muñeca (hotbar), agacharse, el giro y el enderezado de lo agarrado. `PlatformDetector` ahora etiqueta la cámara VR.
- **Menú VR** (`VrMenu`, clic del stick der.): panel flotante con Continuar, Controles (ayuda), mano principal, saltear tutorial, ir al Nexo, salir. Rayo de cualquier mano + gatillo; bloquea la entrada mientras está abierto.
- **Dibujo por contacto:** punta a ≤ 3,5 cm de un lienzo = el trazo cae bajo la punta; más lejos sigue el rayo a distancia (`PhysicalTool.TryContact`).
- **Perillas del laboratorio:** además del giro de muñeca, el stick der. las gira (analógico); con una perilla capturada el stick no gira al jugador.
- **Tutorial VR:** agacharse ya no es obligatorio (la reja pide solo saltar).
- Sin probar en el visor.

## 2026-11-18 — VR, 3.ª prueba: giro con el stick, agacharse real, manos vacías al empezar, carteles con controles VR

- **Giro con stick der.:** el giro a saltos rotaba el transform pero el Rigidbody (con interpolación) lo pisaba; ahora se le pasa la nueva pose (`PlayerLook.HandleSnapTurn`).
- **Agacharse:** además del clic del stick izq. (ahora avisa «Agachado / De pie»), agacharse de verdad (cabeza ≥ 35 cm más baja que la más alta vista) agacha el cuerpo (`PlayerMovement.PhysicalCrouch`).
- **Lápiz al aparecer:** no se halló quién lo equipaba (ningún código lo da); `PlayerSpawn.Begin` ahora vacía las manos (`PlayerInteractor.ClearHands`). Pendiente de confirmar en el visor.
- **Tutorial:** `VrTutorialTexts` cambia al empezar (solo VR) los textos de los carteles `Note_Tutorial_*` por los controles Touch.
- Sin probar en el visor; pendiente: dibujar apoyando el lápiz sobre el papel.

## 2026-11-18 — VR, 2.ª prueba: tinta en los dos ojos, salto/agacharse, HUD en la muñeca, menos mareo

Segunda prueba de Tamara en Quest 3 (tinta solo en el ojo izquierdo, no salta ni se agacha, sin hotbar ni menú, agarrar con la izquierda raro, no deja flotar, no cambia el grosor, mareo, puerta abierta al empezar).

- **Tinta en un solo ojo:** `InkDecal`, `GrimoireInk` y `GrimoirePage` no tenían las macros de estéreo (`UNITY_VERTEX_INPUT_INSTANCE_ID`, `UNITY_SETUP_INSTANCE_ID`, `UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO`, `multi_compile_instancing`): con single pass instanced solo se dibujaban en el ojo izquierdo. Corregido. (Los demás shaders propios ya las tenían.)
- **Menú:** el botón se llamaba `menuButton` en el binding, pero en el layout de los Touch es `menu` (uso `MenuButton`): nunca disparaba. Ahora lee `menu` y `{MenuButton}`.
- **HUD en VR:** la HUD de pantalla no se ve en el visor. Nuevo `VrWristHud`: panel de mundo junto a la mano izquierda con la barra (3 slots, el equipado marcado), tinta, lo agarrado y los avisos; aparece al mirar la mano y 3 s tras cada cambio.
- **Salto / agacharse:** A o X de la mano que no lleva la herramienta salta; el click del stick izquierdo alterna agacharse (baja la cápsula y la cámara; `PlayerMovement.HandleStance` ya no se corta en VR). Ya no se corre en VR. El tutorial de la terraza pedía ambos.
- **Grosor y slots:** stick derecho arriba/abajo cambia el grosor; B (toque) pasa al slot siguiente; B (0,6 s) arroja la herramienta.
- **Agarre:** un toque corto de grip (< 0,35 s) deja el objeto «pegado» (otro apretón lo suelta); mantenerlo funciona como antes. Cuadernos, lienzos y el grimorio se enderezan al agarrarlos (cara hacia la cabeza, derechos), así no salen boca abajo con la mano izquierda. Umbrales: ≥ 2 m/s arroja, ≤ 0,8 m/s deja flotando (antes 1 y 0,35: el pulso de la mano nunca bajaba tanto).
- **Mareo:** el cuerpo ahora se interpola en VR (se movía a 50 Hz con un visor de 72–90 Hz); caminar a 2,6 m/s con fuerza 14 (antes 4,2 m/s y 50), respuesta cuadrática del stick, frenada más rápida y velocidad proporcional al empuje.
- **Puerta final abierta al empezar:** en VR no hay menú de inicio, así que nunca se llamaba a `PlayerSpawn.Begin` y el tutorial no arrancaba (puerta con `startOpen`). `MainMenu.Start` ahora entra directo al tutorial en VR.
- **Verificación:** compila; 626 tests EditMode en PASS. `HarnessPlaySmoke` no es válido con el visor conectado por Link (el Editor arranca en modo VR y el smoke espera el menú de PC): hay que correrlo con Link cerrado. El pánel de muñeca y el resto de VR se construyeron sin errores en un Play con el visor conectado.
- **Pendiente:** dibujar «apoyando el lápiz». `PhysicalTool` ya tiene un modo de contacto (`vrContactDrawing`, alcance 4 cm, apagado) y el rayo sale de `raycastOrigin`; no se tocó porque falta saber qué se siente raro (¿trazo corrido de la punta?, ¿hay que mantener el gatillo?, ¿tiembla con el papel en la mano?).

## 2026-11-18 — VR: manos simétricas, soltar con gestos y modelos de control

Primera prueba de Tamara en Quest 3 (Air Link a Unity): el movimiento andaba, pero todo se agarraba con la derecha y las manos eran dos cubos grises que tapaban el lienzo.

- **Entrada por mano** (`PlayerInputReader`): grip, gatillo y A/X de cada mano por separado. Gatillo y A/X valen para la mano de la herramienta; el grip de cualquiera agarra. Stick derecho: golpe a los costados = giro a saltos de 45° (`PlayerLook`) o página (si la mano lleva un cuaderno); arriba/abajo = slot. Y: toque cambia la tinta, mantener 1,5 s reinicia el mundo (antes un toque reiniciaba).
- **Agarrar y soltar** (`PlayerInteractor.Vr.cs`): se agarra con la mano que aprieta el grip y se lleva mientras se mantenga; al soltar, la velocidad de la mano decide (≥ 1 m/s arroja, ≤ 0,35 m/s deja flotando si es fijable, si no cae). Herramientas y estampas pasan a la mano que las agarró. El rayo sale de la última mano usada, con puntero propio. B arroja la herramienta hacia donde apunta la mano. Corregido: el grip sobre perillas solo valía un frame.
- **Manos:** los cubos fueron reemplazados por los modelos de control de los Starter Assets de XRI (`VrHandVisual`), sin colisionadores y escondidos mientras la mano lleva algo. Los pulsos hápticos van a la mano de la herramienta (`Haptics.MainHand`).
- **Docs:** `GAME_DESIGN.md` (tabla de controles) y `GrimoireTexts.cs` (página «Realidad virtual») actualizados.
- **Sin verificar en el visor:** compila, 626 tests EditMode y `HarnessPlaySmoke` en PASS (PC). Los umbrales de arrojar/flotar y la posición de lienzos en la mano derecha hay que ajustarlos probando en Quest.

## 2026-11-18 — Torre v3: carteles al muro, pisos despejados y más cosas para probar

Segunda crítica de Tamara a la torre (carteles que no se entienden o al revés, cosas en el camino, pisos vacíos o con muebles sin sentido, runa de oro en la torre).

- **Bug de base:** `TowerBuilder.WallRadius` tenía las caras del muro corridas 9° (las caras del polígono están centradas en múltiplos de 18°, no en los vértices): los muebles quedaban hasta 7 cm adentro o afuera del muro. Corregido; todo lo pegado al muro va en el CENTRO de una cara (múltiplo de 18°) y sin ventana.
- **Carteles:** nuevo `WallCard`: pegados al muro, de frente al centro, nunca en diagonal ni sobre el pasillo. Textos más claros: «Agarrar y soltar / Practicá en el centro», «Lienzo en el aire», «Lienzo vertical / Clic der. + mouse: girar» (antes «Ponelo de canto»), «Tirá una caja / Q arrojar a la diana». Los de práctica flotan sobre el marco y se leen de los dos lados.
- **Piso 2:** pasillo del anillo libre salvo la pila; el centro es una zona de práctica llena (mesa con libros/maceta/vela, 2 marcos, diana, cajas, barriles, bancos, silla, banco largo y 2 lienzos flotantes).
- **Piso 1:** sin estante en la llegada (353°) ni atril ni baúles ni pedestal. Todo el estudio en el centro: mesa con pluma, tinteros, libro del viento y cinturón; mesa de cuadernos y hojas; 3 lienzos flotantes. Caballete más cerca de la cortina (215°, r 3,5). Borradas las herramientas viejas que quedaban en el piso (`Pen_933_0`…).
- **Planta baja:** estante a 216° y 144° (centro de cara), cajas solo en 108°/126° (no enterradas); pestillo 252°, contrapeso 288° y piedra 234° alrededor de la puerta (270°); caballete a 240° (la puerta queda libre); atril del libro de elementos a 324°; cartel único a 342°.
- **Runa de oro:** sacada de la torre; ahora sobre un pedestal en el campo de entrenamiento.
- **Harness:** `HarnessPlaySmoke` +1 chequeo (carteles pegados al muro y runa de oro fuera). Reach/floors/spell test igual que antes; 626 tests EditMode verdes.
- **Pendiente:** el menú de inicio no se ve al dar Play en el editor de Tamara (en el harness y en mis capturas sí aparece): hace falta su captura de consola/Game view.

## 2026-11-17 — Torre v2, rehecha completa (proporciones, ventanas, terraza sellada, pisos y muebles)

Tras la crítica de Tamara al paso 1 («terraza se puede pasar caminando, actividades mal acomodadas y mal formuladas, el piso del viento no se puede hacer, sigue el portal, escaleras finitas, muebles despegados, torre ancha y baja, todas las ventanas al sur»):

- **Proporciones:** `OuterRadius` 6,4 (antes 6,8), `FloorHeight` **5** (antes 4,5), terraza 7,7, base 8,2, postes 6,1; rampa de **1,65 m** de ancho (`RampInner` 4,1) con baranda de piedra en vez de madera maciza. `TowerBuilder.WallRadius(ángulo, fondo)` calcula el radio para dejar un mueble **pegado** a la cara interior del muro de 20 lados.
- **Ventanas en los cuatro lados:** bajas (filas 2–4) al sur/este/oeste y ranuras altas (filas 5–6) al norte, sobre la rampa.
- **Terraza sellada:** baranda circular completa en r 4,1 (con collider de 2,2 m: no se salta), viga/muro/reja de la baranda al parapeto. `HarnessTerraceReach`: caminar/agacharse/saltar/ambos → no llega a la bajada; sin la reja sí.
- **Piso 2:** pila (3 cajas grandes + 2 chicas + barril) en el pasillo a 198°; práctica opcional en el disco central (mesa, dos marcos de pie, diana en el muro) con rótulos de una línea. **Piso 1:** mesa de pluma y atril del Tomo I pegados al muro, **caballete inclinado con lienzo fijo**, plantilla fantasma y flecha de apunte siempre visible (`TutorialPaperGuide` sin `PhysicalCanvas`), a ~2,5 m de la cortina. **Planta baja:** atril con `elements`, caballete apuntando al pestillo, trabas pegadas al muro.
- **Carteles:** los 14 de `Docs/Torre/carteles.md` (1,30 × 0,50 m, 2 líneas) y mini-rótulos 0,90 × 0,28.
- **Quitado de la torre:** portal `tower-study` (ahora en la pradera, 14 m al sur de la puerta), mesa de alquimia + sillas (el cinturón va sobre `Workbench_Study`), estaciones de viento/agua, `WallBoard_Library`/`BigCanvas_Library`/`DraftingTable`/`Easel_Study`, velas sueltas, pedestal de la terraza y los libros variants/motion/shape/rare. El pedestal de la runa de oro quedó contra el muro.
- Harness: `HarnessTerraceReach.RunFloors()` (piso 2 y piso 1: sin quitar la pila/tela no se llega a la boca de la rampa; quitándola sí), `HarnessSpellTest` con la geometría nueva, smoke con `Easel_Wind_Canvas`.

## 2026-11-17 — Torre v2, paso 1: geometría más grande y rampas de media vuelta

- `TowerBuilder`: `OuterRadius` 5,5 → 6,8 m, `InnerRadius` 6,2, `RampInner` 4,8 (rampa de 1,35 m pegada al muro), **`RampTurn` 270° → 180°** (sube de 0° a 180° por el norte, se baja de 180° a 0°), hueco del piso de 48° a 180°. Queda libre el disco central (Ø 9,6 m) y el arco sur de cada piso (la plaza).
- Terraza/talud/postes/barrera al nuevo radio (`TerraceRadius` 8,2, `BaseRadius` 8,6, `PostRadius` 6,5, `BarrierRadius` 9,2); techo escalado; puerta de 1,92 m (el ancho del vano); alfombra del pasillo; vigas del cielorraso según el hueco nuevo.
- **Ventanas al arco sur** (las rampas tapan el norte): segmentos 11/13/17, 12/14/16/18 y 13/16/18 por piso.
- Spawn en el balcón norte (`TerraceOffset` (0; 6,8), rumbo 115°), `TerraceRules` (viga 25°, muro 325°, reja 195°, radio 8,2). `MapTutorial`: hueco 48°–180°, valla 115°, pila 198°, tela 195°, trabas 258°/282°/294°; props de la pila, diana (al muro SE, 315°) y trabas movidos a los radios nuevos; `Respawnable.TowerRadius` 9.
- Tests: `TutorialRulesTests` y `SpawnRulesTests` actualizados (media vuelta, hueco, disco de 9,6 m). Smoke +1 chequeo («torre v2»: rampa norte, hueco solo sobre la rampa, plaza sur, disco central). 626 EditMode.
- **Pendiente (pasos 2–5):** los obstáculos de la terraza, los carteles y los ejercicios del piso 2 todavía están en sus posiciones viejas (la viga y el muro cruzan el centro); se rehacen piso por piso.

## 2026-11-17 — Tutoriales v2, R3: piso 1 con plantilla fantasma y rayo de apunte

- Lienzo de práctica agarrable sobre una mesita del piso 1 (`TutorialPaper_Wind`) con `TutorialPaperGuide`: **plantilla fantasma** azul del sello de la receta `gust` (sigilo de viento, dos columnas y anillo; 14 trazos hechos con `LineRenderer`, no son trazos del lienzo ni entran al reconocimiento) y **rayo azul** que sale del papel por `EmissionNormal` mientras se lo sostiene.
- `LabSealBench.RecipeStrokes(id)` (trazos de una receta sin tocar el estado) y `PhysicalCanvas.IsHeld`.
- Cartel de 3 pasos («1 mojá la pluma · 2 calcá el dibujo azul · 3 agarrá el papel y apuntá a la tela») y cartel «apuntá el rayo azul a la tela» junto a la tela.
- Smoke +1 chequeo (14 trazos fantasma, rayo, sin tinta) y captura `piso1_plantilla.png`. 626 EditMode. Revisión de Codex: sin bugs graves; se hizo `Build()` idempotente.
- Pendiente de probar a mano: que el rayo apunte bien con el papel en la mano y que calcar la plantilla suelte la tela.

## 2026-11-17 — Tutoriales v2, R2: ejercicios opcionales en el piso 2

- Tres estaciones **opcionales** (no traban la bajada; la pila sigue siendo lo que se despeja): marco donde dejar un lienzo **flotando** (`E` dos veces), marco donde dejarlo **de canto** (girándolo) y una **diana** para arrojar una caja con `Q`. Cada una enciende un farolito; el rearme del tutorial los apaga.
- Mesita con un lienzo de práctica (copia de `PaperCanvas`) y cartel «Opcional» que explica el gesto.
- Nuevo `TutorialExercise` + `TutorialExerciseRules` (reglas puras, 3 tests EditMode → 626). Smoke: +1 chequeo (3 ejercicios, se cumplen, rearme).
- `Note()` acepta tamaño de letra máximo y reduce el mínimo para que los textos largos no se salgan de la tarjeta.

## 2026-11-17 — Tutoriales v2, R1: la terraza ya no se saltea

- **Bug:** la viga y el muro nacían en el centro de la terraza y se les daba la vuelta por el medio. Ahora cruzan de borde a borde (del parapeto a la baranda del hueco, pasando por el centro): hay que agacharse bajo la viga y saltar el muro.
- **Reja magica** (`TerraceGate`) tapa la rampa entre las barandas y se apaga cuando `TerraceRules` detecta las dos acciones (agachado bajo la viga, en el aire sobre el muro). Dos faroles testigo se encienden al cumplir cada una; `Begin()` la vuelve a poner.
- **Carteles** en orden y antes de lo que explican, mas grandes y con numero de paso («1 · Caminar», «2 · Agacharse», «3 · Saltar», «4 · Bajar»). `Note()` acepta ancho/alto.
- `PlayerMovement.IsLow` / `IsGrounded` publicos; `TerraceRules` (puro) + 5 tests; `HarnessTerraceReach` (inunda la terraza con una capsula de jugador: solo agachado, solo saltando o sin reja la bajada no se alcanza como corresponde). 623 EditMode y smoke en verde (+1 chequeo). Sin probar a mano.

## 2026-11-17 — Prueba con hechizos reales de la tela y las trabas, y notas sin borde violeta

- Nueva herramienta `HarnessSpellTest` (`SpellSimulator/Harness/Run Spell Test (torre)`, resultado en `Logs/harness-spelltest.txt`): pone el papel del banco del laboratorio frente a la tela y a cada traba y lanza recetas reales con `SpellCaster.Cast`.
- Resultado: **gust** suelta tela y pestillo de 0,8 a 1,8 m (~0,5 s); **updraft, water_jet, wind_breath y gust** levantan el contrapeso; **earth_spike / stone_wall / thrown_rock con Crush** rompen la piedra (hasta 2,5 m). **wind_fan y wind_breath no mueven la tela ni el pestillo** (su flujo es más suave).
- Bug corregido: `TutorialCloth.Rearm` movía el transform pero no el cuerpo físico, y la tela rearmada se volvía a soltar sola. Ahora mueve también el `Rigidbody` y sincroniza.
- Ajuste de umbrales: tela 18 kg (abre a 0,3 m o 1,0 m/s), pestillo 2,5 kg.
- Notas flotantes: sin borde violeta; tarjeta crema con marco fino de madera.

## 2026-11-17 — Torre-tutorial T4: la planta baja (abrir la puerta)

- `TowerDoor.Locked/Lock/Unlock`: con el tutorial activo la puerta arranca cerrada y trabada (E no hace nada, «Puerta trabada»). `TowerTutorial.Begin` la traba y rearma las trabas; `Skip` la abre de golpe.
- Tres trabas en el muro al este de la puerta (`MapTutorial.DoorLocks`): **pestillo** (barra con resorte que corre el viento o un golpe), **contrapeso** (bloque colgado que hay que subir 0,7 m: columna de agua o de aire; `TutorialCloth` con `liftOnly`) y **piedra** (`Breakable`: la tierra con Crush la rompe, Wall Breaker). Cualquiera destraba y abre la puerta con su giro.
- Se quitó el estante de 292° de la planta baja (ahí van las trabas). Dos notas: «puerta trabada» y «viento · agua · tierra».
- Smoke nuevo (trabada, E ignorada, cada traba la destraba, rearme, salteo abre). 618 EditMode y smoke en verde. Sin medir con hechizos reales.

## 2026-11-17 — Torre-tutorial T3: el piso 1 (objetos mágicos)

- `TutorialCloth` + `ClothRules` (lógica pura + 5 tests): tela pesada (cuerpo con resorte, 40 kg) que tapa la bajada del piso 1. Se suelta, vuela y desaparece cuando algo que no es el jugador la aparta (viento dibujado en papel, pared o piso; ≥ 0,55 m de su lugar o ≥ 2,2 m/s) o la golpea un objeto lanzado (impulso ≥ 6 N·s). El jugador no la mueve (para él es un muro). `TowerTutorial.Begin` la rearma.
- `MapTutorial.MagicFloor`: misma baranda del hueco que el piso 2 (`HoleRail`, compartida), la tela con su viga y 3 notas flotantes («pluma + tinta», «E leer el libro», «círculo + viento»).
- Libro nuevo `wind-primer` «Tomo I: el viento» (`glifos.json`, primero de la lista: círculo mágico, viento y columna) sobre la mesa central del piso 1. Pluma, tinta, papel (mesa de estudio, mesa de dibujo, caballete) ya estaban.
- `HarnessPlaySmoke`: chequeo nuevo (tela, libro, liberación y rearme). 617 EditMode y smoke en verde. Sin probar a mano: el umbral de apertura por viento real no está medido.

## 2026-11-17 — (EN CURSO, sin commitear) Rampas alineadas y notas flotantes

- Todas las rampas de la torre salen del mismo ángulo (`RampStart 0`): descanso de 90° entre una y otra.
- Los carteles del tutorial pasan a notas flotantes (`FloatingNote`) con 2-3 palabras; reaccionan a empujes y viento.
- Sin compilar ni verificar: ver «Traspaso» en `Docs/MAPA_FLUJO_PLAN.md`.

## 2026-11-17 — Torre-tutorial T2: el piso 2 (mover objetos)

- `MapTutorial`: baranda en el borde del hueco de la rampa del piso 2, pila de dos cajas grandes, dos chicas y un barril que tapa el descanso, y carteles «4 · Mover objetos» y «5 · El paso está tapado». `TowerTutorial.Begin` devuelve la pila a su lugar al rehacer el tutorial.
- `HarnessPlaySmoke`: chequeo nuevo (la pila tapa, hay baranda, se despeja y se rearma). 612 EditMode y smoke en verde.

## 2026-11-17 — Torre nueva (silueta) y torre-tutorial T1: la terraza

- `TowerBuilder`: la torre es más ancha abajo y arriba que en el medio y más alta. Talud de piedra en la base (hasta 7,4 m, con zaguán en la puerta), terraza en voladizo de 7 m sobre ménsulas, 10 postes sobre el muro y techo cónico más alto. El interior no cambia.
- Torre-tutorial, nivel 1: `World/Map/TutorialRules` + `TutorialProgress` (lógica pura, `TutorialRulesTests`), `World/TowerTutorial` y `TutorialSkipLever`, generador `Editor/Map/MapTutorial`. Barrera mágica que encierra la torre mientras el tutorial está activo, palanca «Saltear el tutorial» en la terraza, tres carteles de movilidad, un murete para saltar, una viga para pasar agachado y un farol por nivel.
- `PlayerSpawn.Begin` arranca o corta el tutorial; el punto de inicio de la terraza se movió al norte del pedestal. `HarnessPlaySmoke`: chequeo nuevo de barrera y palanca.
- [GAME_DESIGN.md](GAME_DESIGN.md): «dejar flotando» es **E** (decía T). [MAPA_FLUJO_PLAN.md](MAPA_FLUJO_PLAN.md): D29, D30 y tracker T1-T4.

## 2026-11-16 — Mapa por flujo, paso 2b: caminos completos

- `ValleyShape.Paths`: 10 tramos (antes 3). Columna torre→Nexo→Archivo con curva por detrás del entrenamiento, ramas al borde de los cuatro campos, arco fuego→tierra por el sur y camino torre→norte hacia la cabaña y el puesto. Los árboles ya no crecen sobre esos caminos.
- `MapStructures`: el peñasco 3 se muda de (−6, −40) a (47, −27), el sitio viejo del laboratorio (estaba sobre el futuro Archivo). `StructureSitesPinTests` actualizado.
- `ValleyShapeTests`: 2 tests nuevos de caminos. EditMode y smoke en verde.
- [MAPA_FLUJO_PLAN.md](MAPA_FLUJO_PLAN.md): D28 (el jugador recibe daño en modo Libre, con interruptor desbloqueable) y paso V nuevo.

## 2026-11-16 — Mapa por flujo, paso 2: el entrenamiento se muda al sur del Nexo

- `ValleyShape.TrainingOrigin` pasa de (16, −46) a (−6, −25) y `TrainingForward` a rumbo 225° (suroeste): queda a 20 m del Nexo, con las mesas del lado del camino al Archivo y los tiros hacia el hueco entre los futuros campos de agua y fuego. `WorldZones.json` con la posición nueva; escena regenerada.
- 604 tests EditMode y smoke en verde. Detalle y motivos en la bitácora de [MAPA_FLUJO_PLAN.md](MAPA_FLUJO_PLAN.md).
- El rework del mapa pasa a la rama `rework-mapa` (se pushea después de cada commit); `main` no se toca hasta mergear.

## 2026-11-16 — Mapa por flujo, paso N: Nexo, reaparición y pregunta para saltear el tutorial

- Nuevo `World/Map/SpawnRules` (lógica pura + `SpawnRulesTests`): el tutorial empieza en la terraza de la torre, el salteo y la reaparición llevan al Nexo (0, −6). Nuevo `Player/PlayerSpawn` en el jugador: `Begin(skip)`, `Respawn()` y vuelta al Nexo si se cae del mundo.
- Menú: al tocar «Modo Sandbox» por primera vez en la sesión se pregunta «¿Saltear el tutorial?» (`UI/MainMenu.Tutorial.cs`; teclado, mando y mouse). El harness, la red y VR entran como antes.
- El tablero del mapa sale de la pared de la torre y queda sobre dos postes junto al Nexo; «Vos estás aquí» apunta al Nexo.
- `HarnessPlaySmoke`: 2 chequeos nuevos (terraza/nexo/reaparición y tablero junto al Nexo). 604 tests EditMode en verde.
- [MAPA_FLUJO_PLAN.md](MAPA_FLUJO_PLAN.md): Tamara aprobó la torre-tutorial, el Nexo y el Archivo (D25), el circuito exterior (D26) y los faroles/estandartes que responden al progreso (D27). [GAME_DESIGN.md](GAME_DESIGN.md) pendiente de actualizar al cerrar la torre-tutorial (paso 12).

## 2026-11-16 — Mapa por flujo, paso 1: el laboratorio se muda a la pradera

- `MapStructures`: el laboratorio queda fijo en (20, −8), a 20 m del nexo, con la pista hacia el este (`LaboratorySite`, `LaboratoryFacing`). Se quitaron `LaboratoryFront` y `TrackClear` (elegían el frente; con el sitio fijo ya no hacen falta). `ValleyShape.Paths`: el camino del nexo termina en el borde de la plataforma.
- Tests: `StructureSitesPinTests` (sitio nuevo, pista libre de caminos y estructuras, camino que llega a la plataforma) y `TrainingLayoutTests`. 599 EditMode en verde. `WorldZones.json` con la posición nueva. Escena y mallas regeneradas con `MapBuilder.Build()`.
- [MAPA_FLUJO_PLAN.md](MAPA_FLUJO_PLAN.md) **v3**: correcciones de Tamara (D19-D24): la torre pasa a ser el tutorial, el spawn pasa a ser el Nexo, pregunta para saltear el tutorial, duelos sin prioridad; propuestas §17 (torre-tutorial y Nexo) y §18 (Archivo) pendientes de su sí. Dibujo `Docs/Capturas/mapa_propuesto.svg` actualizado.

## 2026-11-16 — Mapa por flujo, paso 0: posiciones medidas y dibujo del mapa propuesto (solo documentación)

- Medidos en Unity los sitios reales, el desnivel de cada objetivo v2 y los objetos de práctica con posición fija; resultados en la bitácora de [MAPA_FLUJO_PLAN.md](MAPA_FLUJO_PLAN.md). Todos los sitios nuevos son llanos; los pinos son inflamables; dos objetos de `Path9` pisan la pista futura del laboratorio.
- Nuevas capturas: `Docs/Capturas/mapa_antes_aerea.png` y `Docs/Capturas/mapa_propuesto.svg` (vista desde arriba para que Tamara corrija antes de mover nada).
- Sin cambios de código, escenas ni datos.

## 2026-11-16 — Plan de reorganización del mapa por flujo de aprendizaje (solo documentación)

- Nuevo [MAPA_FLUJO_PLAN.md](MAPA_FLUJO_PLAN.md): plan aprobado por Tamara (torre → entrenamiento → Archivo → 4 campos de elemento → late game; laboratorio en la pradera), con tracker de pasos, protocolo «avanzá con el mapa», coordenadas v2, reparto de libros, riesgos y tabla de agentes/modelos. Junto con [MAPA_FLUJO_CRITICA.md](MAPA_FLUJO_CRITICA.md) (revisión externa) y [MAPA_REORGANIZACION.md](MAPA_REORGANIZACION.md) (diagnóstico de distancias).
- Sin cambios de código, escenas ni datos. `ROADMAP.md` («Siguiente») y `CLAUDE.md` apuntan al plan.

## 2026-11-16 — Siete hechizos de la wiki de Witch Hat Atelier

- Nuevos en `Data/Spells/`: `pyreball`, `ring_of_fire`, `flame_shot`, `wall_bend`, `grasping_wind`, `wind_wall` y `water_orb` (este usa el signo orb). Composición tomada de las páginas de la wiki (telepedia); ángulos, dificultad y textos son adaptación propia, y las regiones de `flame_shot` se simplificaron (la wiki muestra grupos de cinco). Sumados a los libros `spells-fire-earth`, `spells-wind-water` y `spells-water-deep` en `Lore/glifos.json`.
- Sin hechizos nuevos con cool, entwine, focus ni gather: la wiki no muestra una composición clara que los use.

## 2026-11-16 — Seis signos sin efecto: cool, empower, entwine, focus, gather, orb

- Entradas JSON nuevas en `Data/Dictionary/signs/13..18` (trazo derivado de los SVG del repo base `wha-spell-simulator`; significado de la wiki de Witch Hat Atelier, *Signs Explained*). `GlyphDictionary.asset` regenerado: las 6 clases del modelo ya se reconocen y cuentan en el plan.
- `Manifestations`/`PlanResolver`/`SpellPlan` suman `Cool, Empower, Entwine, Target (focus), Gather, Orb`; `MagicField` los ejecuta (`ApplyCool/Entwine/Gather/Orb/Target` y Empower como multiplicador de caudal). Los valores numéricos son **interpretación propia**, sin medir a mano.
- Test: `SignEffectsTests.LosSeisSignosDeLaWikiQuedanEnElPlan`.

## 2026-11-16 — Laboratorio v6 (parte B): alas grandes sin paginas, atril invertido, fogata lejos y estacas legibles

- Tamara probó el v5 en VR: paneles chicos, muy bajos, con demasiadas subdivisiones. Plan en `LABORATORIO_V6_PLAN.md` (parte B; la parte A, etiquetas por mirada, es de `Scripts/Lab`). **Sin compilar ni probar** (lo compila el agente principal).
- **Dos alas grandes** (`LabBenchLayout`, `MapLab`): ~0,96 × 1 m, casi verticales (65°), borde de abajo a 0,94 m y de arriba a 1,85 m, a ~0,92 m del punto de pie y giradas 30° hacia adentro; solo un pie fino debajo (poste + base). **Sin páginas ni pestañas** (se dejó de construir `LabPageSet`/`LabPageTab`; los tipos siguen): izquierda el sello (grillas de sigilos y signos lado a lado + tres filas con título: «Hechizo y signo», «Forma y tamaño», «Tinta y disparo»), derecha el campo (casillas P/1–4 + dos filas de tres botones, «Objeto elegido», «Atajo y papel», «Viento y cajas», «Fuego»). 14 + 13 controles, 5 columnas (paso 0,19 m, plaquita 0,15 m), colliders de 12 cm. De más importante arriba a menos abajo.
- **Atril invertido** (inclinado 60°, desde 0,95 m): el lienzo arriba (centro a ~1,43 m), debajo LANZAR / «Borrar dibujo» / «Reiniciar sello» y la pantalla «Vas a lanzar» abajo de todo. Tab sigue abriendo la vista completa.
- **Fuera de la construcción:** la pizarra «Mediciones» (`LabLensCounters`), la banda verde de resultado (`LabLensResult`) y la lectura del atril (`LabLensPad`); `LabBenchDisplay` los tolera nulos.
- **Fogata** (anillo de piedras) a (−14,5; 11,5) del marco del laboratorio: ≥ 8 m del borde de la pista y de la plataforma (se avisa si no); el ancla del fuego queda dentro de la pista sin decorado; la limpieza de vegetación incluye el claro de la fogata.
- **Estacas de distancia** (`Lab_Stake_v6`): chapa crema de 40 × 22 cm con marco, número oscuro de ~15 cm de cuerpo (≥ 10 cm de mayúscula) a 6 mm delante de la chapa, cada estaca girada hacia la zona de pie.
- `LabPanelLayout`: `MinControlPitch` 0,22 → 0,19 y `PlaqueWidth` 0,18 → 0,15. `LabBenchLayout` reescrito (alcance del centro ≤ 0,9 m; de las alas ≤ 1,5 m, porque un ala de 0,96 m a 0,9 m del jugador no cabe en 0,9 m). `LabV5Tests` reescrito para el nuevo diseño; `HarnessPlaySmoke`: el chequeo de páginas pasa a «sin páginas, 14 + 13 controles» y se quitó el de las placas fijas con lentes.
- Docs: `GAME_DESIGN.md` (Laboratorio), `KNOWN_ISSUES.md` (KI-140).

## 2026-11-15 — Mapa de la torre v5: vista completa con Tab y sin viaje

- Tamara probó el v4 en VR. Plan en `LABORATORIO_V5_PLAN.md` (sección B). Se reusa el sistema de vista completa que ya existía en vez de uno propio del mapa.
- **Tab = vista completa, como cualquier superficie.** `TowerMap` pasa a ser un `IFocusPanel` (interfaz nueva en `InteractionInterfaces.cs`); apuntarlo muestra «Tab: Vista completa» y Tab llama a `SurfaceFocus.ShowPanel(centro, normal, ancho, alto)`, que encuadra el cuadro entero de frente (misma cámara fija, mismo `FocusMode.EnterCanvasView`) con `SurfaceFocus.FitDistance` (lógica pura, la usa también el lienzo). Tab, V o Esc cierran. En VR no hay vista completa: se apunta con el rayo en la pared.
- Dentro de esa vista el cursor toca los marcadores: `PlayerInteractor.HandlePanelHover` apunta solo a lo del propio cuadro y `HandleClickPress` deja pasar el clic únicamente en el panel (el modo dibujo sigue bloqueado y ninguna herramienta actúa).
- **Eliminado todo lo de la v4:** tecla M / botón X de VR (`IsTogglingMap`), `FocusMode.PanelView*`, el cuadro que «se rotaba y venía a la cámara» (`TowerMap.OpenView/CloseView`, `MapProjection.Fullscreen*` y `FitScale`), el clic en el cuadro para abrirlo y el manejo especial de Esc.
- **El mapa no teletransporta:** se quitó `TowerMap.Travel` y el evento `TraveledFromMap`. Los rombos de portal siguen como información (resaltan su fila de la leyenda; «Portales (cruzalos para viajar)»). `Portal.TeleportLocalPlayerHere` queda para el cruce normal.
- Tests: `ElMapa_NoTeletransporta`, `ElMapa_EsUnPanelEnfocable_ConElCuadroEntero`, `SurfaceFocus_FitDistance_EncuadraSinSalirse` (reemplaza `FitScale`). `HarnessPlaySmoke`: «presionar los rombos no teletransporta» y «Tab abre la vista completa de frente» reemplazan el chequeo de portales.
- Docs: `GAME_DESIGN.md` (controles), `KNOWN_ISSUES.md` (KI-135), `GrimoireTexts` (Tab en lugar de M/X).

## 2026-11-15 — Laboratorio v5: atril = lienzo normal, vista previa viva, consola frontal y cartel de la entrada

- Tamara probó el v4 en VR. Plan en `LABORATORIO_V5_PLAN.md` (sección A). Regla: reusar lo que ya existe.
- **Atril = lienzo normal** (`LabSketchPad` reescrito): un `DrawingCanvas` (clon de PaperCanvas, collider sólido, sin `PhysicalCanvas`) bajo un `ISealGate` siempre bloqueado. Se dibuja con la lapicera equipada (`PhysicalTool`: mismo input, trazo, estabilizador, deshacer y goma) y Tab abre su vista completa (`SurfaceFocus.ShowCanvas`) como cualquier lienzo. Se borró el dibujo propio (`IManipulable`, `PenTool` y cursor propios). Gasta tinta y se replica en red como cualquier lienzo (KI-138).
- **Vista previa viva**: sin dibujo a mano, el sello de los controles se dibuja en el atril (`LabSketchPad.ShowPreview`, trazos con dueño `LabSketchPreview.PreviewOwner`) y en el papel del campo; el primer trazo a mano saca la vista previa (`LabSketchPreview`, puro) y «Borrar dibujo» la repone. LANZAR lanza lo que haya.
- **Consola frontal baja y abierta** (`LabBenchLayout` reescrito, `MapLab`): tres paneles contiguos a 40°, borde de abajo 0,8 m y de arriba ≤ 1,25 m, gabinete bajo y marco fino de latón; izquierda el sello y derecha campo/entorno, cada uno en 4 páginas con pestañas (`LabPageSet`, `LabPageTab`); centro botones, atril y pantalla. Todo a ≤ 0,7 m y ≤ 90° del frente (los laterales giran ±63°: en 100° no entraban, KI-138).
- **Pantalla «Vas a lanzar»** sobre el atril (pergamino en marco de madera): hechizo grande + 4 datos (`LabSealSummary.ScreenRows`), letra ≥ 2,2 cm a 0,89 m del ojo, texto a 6 mm. Con dibujo a mano dice «Tu dibujo del atril». Banda de resultado, lectura del atril y mediciones (`LabLensCounters`, antes en el pizarrón) siguen solo con lentes.
- **Cartel de la entrada**: el pizarrón verde se cambió por `CanvasDesigns.Sign` (el cartel de madera de todo el mundo) de cara a la torre, con los 4 pasos.
- Tests: `LabV5Tests` (alcance, alturas, contigüidad, pestañas, pantalla legible, vista previa); se quitaron los de banco de `LabV4Tests`. `HarnessPlaySmoke`: atril como lienzo normal (lapicera lo ve, Tab, no se lanza solo), vista previa en atril y campo, el primer trazo la limpia, «Borrar dibujo» la repone, páginas, cartel hacia la torre; controles enlazados contando páginas ocultas.
- **Sin compilar ni probar** (lo hace el agente principal). Docs: `GAME_DESIGN.md`, `STRUCTURE.md`, `KNOWN_ISSUES.md` (KI-138).

## 2026-11-15 — Laboratorio v4: banco al alcance, objetos del campo, atril de dibujo y datos con lentes

- Tamara probó el v3 en VR (12 puntos). Plan y decisiones en `LABORATORIO_V4_PLAN.md`.
- Banco compacto (`LabBenchLayout`): mesa baja adelante y cuatro paneles casi verticales en arco; todo control a ≤ 0,7 m de donde se para el jugador, profundidad útil 0,24 m. `MinControlPitch` 0,30 → 0,22 m.
- Paneles con título y ayuda que dicen qué hacer; lo importante arriba; sigilos y signos como grillas de iconos generados de las plantillas (`LabGlyphGrid`, `LabGlyphIcons`).
- Objetos del campo (`LabField`, `LabFieldSlot`): papel de prueba con posición libre (variables 19–22, inclinación −90..90, atajos «Frente/Piso/Izquierda…»), hasta 4 cajas, aro en el elegido, borrar elegido/todo; viento ajustable en vivo; masa a la caja elegida.
- Atril de dibujo (`LabSketchPad`): se dibuja a mano con el rayo; LANZAR usa el dibujo o, vacío, el sello de los controles (sin tinta ni auto-lanzamiento).
- Cartel «Vas a lanzar» nuevo (pergamino, filas con color de grupo); «↺ Reiniciar sello» / «↺ Reiniciar entorno» con icono y ayuda; 3 luces + faroles.
- Datos de reconocimiento solo con lentes, cerca y mirando (`LabLensVisibility`, `LabLensGate`): banda de resultado, lectura del atril, contadores.
- Tests: `LabV4Tests` (lentes, alcance, iconos), `LabSealBenchTests` (pose libre, atajos, cartel, grupos) y `LabPanelLayoutTests`. `HarnessPlaySmoke`: atajos, pose libre en el piso, dibujo vs. sintético, 4 cajas y mover la elegida, datos con lentes.
- **Sin compilar ni probar todavía** (KI-137). Docs: `GAME_DESIGN.md`, `STRUCTURE.md`, `KNOWN_ISSUES.md`.

## 2026-11-15 — Mapa de la torre: leyenda nueva, pantalla completa, portales y zonas reubicadas

- Pedido de Tamara tras probar el mapa: leyenda poco llamativa, sin pantalla completa, sin portales y el entrenamiento en otro lugar.
- Leyenda rediseñada (`MapTowerMap.BuildLegend`, medidas en `MapProjection.Legend*`): una fila por zona y por portal con chapa del color del marcador (con su número; rombo en los portales), nombre en negrita casi negra ~50 % más grande, título «Portales» y barra dorada con filete rojo en la fila apuntada o marcada. Capas sin texto coplanar (barra 2 mm, chapa 4 mm, texto 6 mm encima), sin sombras.
- Pantalla completa: apuntando el cuadro, **M** (PC) o **X izquierdo** (VR), o clic/gatillo en el cuadro. PC: el cuadro se trae a 0,5 m de la cámara escalado para llenar la vista (`MapProjection.FitScale`); VR: panel vertical a 0,8 m frente a la cabeza. Se cierra con M/X, Esc o alejándose 1,5 m. Tab no se usó: ya es la vista completa del lienzo. Esc no abre el grimorio ni suelta el cursor mientras el mapa está abierto (`FocusMode.PanelView`). El cuadro dejó de ser estático.
- Portales en el mapa (`WorldZones.json` → `portals`, los 4 de `portals.json`): rombo con el color de cada portal, corrido arriba a la derecha del marcador de su estructura. Presionarlo lleva al jugador a la llegada del portal con el mismo teletransporte del cruce (`Portal.TeleportLocalPlayerHere`, refactor de `NetTeleportLocal`); evento `TowerMap.TraveledFromMap`.
- Entrenamiento movido a (16, −46) (`ValleyShape.TrainingOrigin`; aplanado, `ClearVegetation`, `TrackClear` y el catálogo lo siguen solos). La cabaña 1 (ahora «Cabaña del norte», id `cabin-north`) y el puesto de suministros se mudaron al norte: `MapStructures.CabinNorthPreferred` (−8, 46) y `SupplyStallPreferred` (10, 48). El laboratorio no se movió.
- Tests: `TowerMapTests` (portales en `portals.json`, rombos sin tapar marcadores, `SetupPortals`, leyenda dentro del pergamino, texto no coplanar, `FitScale`), `StructureSitesPinTests` (sitios nuevos, al norte y separados de sus vecinos; entrenamiento a > 12 m del laboratorio). `HarnessPlaySmoke`: un rombo por portal con su portal en la escena.
- Docs: `GAME_DESIGN.md` (controles: M / X), `GrimoireTexts` (Controles), `KNOWN_ISSUES.md` (KI-135).

## 2026-11-15 — Laboratorio v3: texto legible, posiciones del papel, entrenamiento reubicado y mapa en la torre

- Tamara probó el v2: textos ilegibles (z-fighting entre rótulo y franja de color), papel solo hacia un lado, confuso de usar, laboratorio pegado al entrenamiento base. Plan en `LABORATORIO_V3_PLAN.md`.
- Texto: nada coplanar (`LabPanelLayout`: texto 6 mm sobre la superficie, plaquita crema + ventanita oscura, tamaños fijos, rótulos ≤ 10 caracteres, 0,30 m entre controles, panel a 35°).
- Papel: variable `PaperPose` con 9 posiciones (atril hacia la pista/el jugador/arriba, piso, pista hacia izquierda/derecha/banco/piso, libre) vía `LabSealBenchMath.PaperPose`; el atril muestra un espejo con flecha cuando el papel está en otro lado.
- Uso: variables en 4 grupos numerados con ayuda en el mundo (`LabHelpStrip`), pizarra «Vas a lanzar» (`LabSealSummary`), banda de resultado, botón LANZAR grande, muescas de rango/default y reinicio por grupo. Se conservan todas las variables.
- Entrenamiento base reubicado junto a la cabaña de enfrente de la puerta de la torre (`ValleyShape.TrainingOrigin` (23, −45), `TrainingLayout`); `MapLayout.DropEntries` descarta la pose vieja del papel gigante.
- Mapa de zonas como cuadro en la pared de la torre (`TowerMap`, `MapZoneMarker`, `MapProjection`, `Data/WorldZones.json`).
- Verificado: compila, 569 tests EditMode y `HarnessPlaySmoke` en PASS (9/9 poses lanzan válido, 14 marcadores = zonas, entrenamiento a más de 12 m del banco). Sin probar a mano ni en VR.

## 2026-11-15 — Laboratorio v2: simulador de sellos, controles agarrables, viento y área nueva

- Tamara probó el v1: gafas con lag, mesa chica y fea, mal ubicada, variables poco útiles, solo −/+ y viento pobre. Plan en `LABORATORIO_V2_PLAN.md`.
- Variables = las que se controlan dibujando: `LabSealSpec` + `LabSealSynth` (trazos sintéticos reproducibles por semilla) + `LabSealBench` (lienzo de prueba, `Launch()` por `SpellCaster.Cast`). 18 variables (receta, sigilo, papel, anillo, hueco, signos, ángulo, largo, asimetría, temblor, tinta, cara, inclinación, pluma). Se conservan masa, viento y fuego como entorno; se quitan caudal de agua y multiplicador de fuerza.
- Controles: `IManipulable` + `LabControl` (perilla, deslizador, selector con muescas) arrastrables con mouse y con muñeca/mano en VR; `LabDial` y `LabStepPlate` eliminados. `LabControlBinding` los enlaza a las variables.
- Lag de gafas: precalentado de etiquetas/líneas y shaders (`ShaderWarmup`), máx. 8 etiquetas nuevas por refresco.
- Viento: `LabWindVisual` + `WindVisualMath` (estelas, hojas, polvo, chevrones, manga con banderines).
- Área nueva en la pradera sureste (~(47, −27)): plataforma, toldo, banco en U con consolas de sello y de entorno, pista con estacas, manga y fogón. `MapStructures` agrega el sitio «Laboratory» al final.
- Verificado: compila, 534 tests EditMode y `HarnessPlaySmoke` en PASS (19/19 recetas compilan con su elemento, 24/24 controles enlazados). Sin probar a mano ni en VR.

## 2026-11-15 — Laboratorio: mesa de variables, lentes de tinta y registro CSV (fases 0, 1, 2a y 2b)

- Módulo nuevo `Scripts/Lab/` (namespace `SpellSimulator.Lab`; nadie depende de él): `LabParameters` (valores de la mesa, `ValueChanged`, «por defecto»), `LabDial` + `LabStepPlate` (perillas con placas −/+ apuntando y con clic o gatillo), `LabMaterializeButton` + `LabSpawner` (caja con la masa elegida, zona de viento `LabWindZone`, parche de fuego), `LabResetButton`, `InkLenses` + `LabOverlay` (las lentes muestran en el mundo masa, velocidad, viento, generación del fuego y parámetros del hechizo), `LabMeasurements` (distancia de la caja, área quemada, alcance y duración del hechizo), `LabSessionLog` + `LabCsvWriter` (registro CSV de la sesión), `LabCounters`; lógica pura `LabVariableDef`/`LabCatalog`, `LabParameterMath`, `LabCsv`, `LabMetricsMath`, `LabOverlayMath` con 4 archivos de test.
- API genérica en módulos existentes: `Movable.All/Mass/Body`, `GrassFire.SetTuning/SampleBurning/IsFireproofAt` y getters, y `PlayerInteractor` ya no «usa» la herramienta de la mano al apretar una placa con clic.
- Generador: `Editor/Map/MapLab.cs` arma la mesa en `Map/Lab` (mesa de estampas + 5,5 m al este, mundo ~(35.5, −16.5)), con nombres estables para `MapLayout`, anclas de caja/viento delante (~(40.5, −15)) y fuego a ~10 m sobre pasto (~(45, −20)). `MapStructures` reserva la zona (`LabArea`, sin mover ningún sitio actual) y `FlammableSetup` excluye lo `Lab*`. **Hay que correr `MapBuilder.Build()`.**
- Harness: bloque «Laboratorio» en `HarnessPlaySmoke` (perilla 10 → 25 kg, cajas de 25 y 600 kg, viento, reinicio que borra y conserva valores, `SetTuning` y «por defecto», ≥ 4 filas en `Logs/harness-lab-registro.csv`, lentes); el smoke ahora corre varios frames.
- Docs: GAME_DESIGN, ARCHITECTURE, STRUCTURE, DECISIONS (ADR-038), KNOWN_ISSUES (KI-125 a KI-129), HARNESS, LABORATORIO_PLAN.


## 2026-10-09 — F1 del multijugador: menú Multijugador

- `MainMenu` (ahora `partial`, con `MainMenu.Net.cs`): botón **Multijugador** y hoja con nombre, **Crear sala** (muestra el código), **Unirse** con código y **Salir de la sala**. Al conectar entra directo al juego. Reemplaza el cartel «Multijugador: próximamente».
- `NetHud`: cartel «Sala CÓDIGO · N jugadores» arriba a la derecha mientras hay conexión (IMGUI, solo PC/WebGL; la versión VR queda con KI-095).
- Harness: `Run Net Menu Probe` (abre la hoja, comprueba botones y campos, captura `Logs/menu_net.png`; 6 chequeos).

## 2026-10-09 — F1 del multijugador: sesión y avatar de red (primera mitad)

- `Scripts/Net/`: `NetSession` (crea o se une a una sala por código de Relay con WebSocket `wss`, o por IP directa para pruebas; arma el `NetworkManager` en tiempo de ejecución, sin tocar la escena), `NetPlayer` (avatar de red: raíz con `ClientNetworkTransform` de autoridad del dueño, cabeza, manos y nombre sincronizados por `NetworkVariable`; los remotos se registran en `PlayerRegistry`) y `ClientNetworkTransform`.
- `PlayerRegistry.LocalOwnerId`: el jugador local usa el id de cliente de Netcode (antes era 0 fijo).
- Editor: menú `SpellSimulator/Net/Crear avatar de red` (genera `Resources/Net/NetPlayer.prefab`) y `HarnessNetSmoke` (`Run Net Smoke (local)`: anfitrión y cliente virtuales por loopback, 15 chequeos; `Run Net Relay Probe`: sala real en Relay por WebSocket, 7 chequeos). Resultado en `Logs/harness-netsmoke.txt`.
- Verificado: Relay y Authentication activos en el proyecto de Unity Cloud; Relay exige `UseWebSockets = true` en el transporte. Pendiente de comprobar en el build WebGL real que la conexión sea `wss` (el transporte informa `UseEncryption=false` en el editor).
- Falta de F1: menú Hospedar/Unirse en `MainMenu`, cuerpo de avatar más fino, reconexión y entrada tardía, prueba PC↔Quest.

## 2026-10-09 — F1 del multijugador: paquetes

- Instalados Netcode for GameObjects 2.13.3 y Multiplayer Services 2.4.0 (trae Unity Transport 2.7.4, con WebSocket y `wss` para Relay: WebGL entra en el alcance). KI-104 (WebGL en equipos ajenos) marcado como resuelto. 409 tests EditMode en verde.

## 2026-10-09 — Cierre de la octava tanda
- Ale probo a mano toda la checklist de PC de `TESTING.md`: en orden. Se marcan como resueltos KI-111, 112, 113, 115 y 116; quedan como **diferidos** (mejoras o contenido futuro, no bugs) KI-106..109, 114, 117 y 118. `STATUS.md` reescrito con el estado real (409 tests, plan 1-6 completo, F0 hecho, siguiente F1). Documentacion al dia para retomar el multijugador.

## 2026-10-09 — F0 del multijugador (preparacion, sin red ni cambios visibles)
- **Contexto de jugador:** `Core/IPlayerContext` + `PlayerRegistry` + `Player/LocalPlayerContext` (lo agrega `PlayerMovement`); la logica de mundo (`WorldObjectBudget`, `Crystallized`, `ExpiringBody`, `MagicWorld`, `CrystalSpell`, `Movable`, `Respawnable`, `Portal`, `GrassFire`, `SpellOutputController` con el lanzador como punto de vista) consulta el registro en vez de `Camera.main`/`FindFirstObjectByType`. Enfriamiento de portales POR jugador; presupuesto de objetos con `ownerId` y tope por dueno (solo con mas de un jugador).
- **Reloj inyectable:** `Core/IGameClock` + `GameClock`: 29 temporizadores de reglas migrados (carga de sellos, enfriamientos, flotado, uniones, suministros, reciclaje, portales); lo visual sigue con `Time`. Contrato `IGameRandom` (aun sin usos: no hay azar de reglas). `FakeGameClock` para pruebas.
- **Trazos con identidad:** `Stroke.OwnerId/StrokeId`, `DrawingSession.Revision`, `Core/StrokeCodec` (UV de 12 bits con deltas, ~2 B/punto, error < 1/2048, tolera datos truncados). `ownerId` en `Rune`, `Stamp`, `RecyclingStation` y `RockSpell`.
- **`PlayerInteractor` partido** (727 -> 420 lineas): `PlayerInventory` (estado puro), `Holdable` (quien lo agarra), pedidos `TryGrab/Release/Throw` (`GrabRequest`), y partials `.Grab`/`.Hints`. API publica intacta.
- Pruebas: 409 EditMode, smoke, entrada real (30), matriz de lienzos completa (425) en verde. Hecho por subagentes (Opus: refactor del interactor; Sonnet: contexto, reloj, ownerId/codec). Pendiente de F0: ver KI-118.

## 2026-10-09 — Plan de multijugador, mas hechizos con descubrimiento y menu de pausa
- **`Docs/MULTIPLAYER_PLAN.md`** (planificacion y auditoria, sin codigo): estaticos y singletons que rompen la red, modelo de autoridad (servidor autoritativo con Netcode for GameObjects + Relay), replicacion de trazos (codificador compacto, ~5 KB contra 4 MB de textura), reconocimiento (el cliente propone y el servidor valida lo barato), economia en red, PvP/Duelo, presupuesto de ancho de banda y fases F0-F6 (70-95 dias; coop jugable F0-F4, 45-60). Incluye 8 preguntas para Ale con recomendacion.
- **19 hechizos prearmados** (12 nuevos en `Data/Spells`) y TRES caminos de descubrimiento: por experimentacion (lanzar una composicion que coincide con el catalogo la descubre: `SpellCatalog.MatchCast`, `SpellDiscoveryTracker`, `Discovery.OnCast`), por libros (3 libros nuevos `spells-water-deep`, `spells-crystal`, `spells-siege` y los 2 existentes ampliados; falta colocarlos en el mapa) y por pistas (`hint` en cada hechizo: «Se dice que...»; falta mostrarlo en la UI del grimorio). Guardado de descubrimientos v2 (migra solo).
- **Menu de pausa dentro del grimorio** (seccion VII «Pausa», se abre directo con Esc): Reanudar, Reiniciar el mundo (confirmacion con segundo clic en 3 s), Controles, Opciones y sonido, Salir al menu; ajustes rapidos de sensibilidad, invertir Y, calidad y mano principal. Pistas «V: cambiar tinta» en la pluma y el tintero fijo (solo con cinturon y 2+ clases de tinta).
- Pruebas: 354 EditMode y smoke en verde. Hecho por subagentes (Opus: plan; Sonnet: hechizos y pausa). Pendiente de ver en pantalla: layout de la pagina Pausa, siluetas de los hechizos nuevos. Docs: PLAN_OCTAVA_TANDA, KNOWN_ISSUES.

## 2026-10-09 — Ajustes tras la prueba a mano: portales v2, mitades, vista completa de runas chicas
- **Bug de Tab con runas (RESUELTO, causa medida con `HarnessRealInput`):** `PhysicalCanvas.SetFocus` buscaba el componente `Camera` en `CameraRootPC` (no esta ahi) y usaba un plano cercano de 0,1 m en vez de 0,3 m: las runas chicas (`ImpactStone_S`, `ImpactGold_S`) quedaban a 0,22-0,25 m, DELANTE del plano cercano (invisibles) y el rayo del puntero (`ScreenPointToRay` arranca en ese plano) las pasaba de largo. Ahora usa la camara real. Nueva sonda con teclado y mouse virtuales (`SpellSimulator/Harness/Run Real Input Probe`, 30 chequeos con 6 lienzos: E, Tab, dibujar con el mouse, Tab, soltar).
- **Portales v2** (rediseno de Ale): cada portal tiene una IDENTIDAD de 3 runas (sigilo + 2 signos; `Data/Portals/portals.json` v2) grabada en su anillo; se escriben en la placa de un portal las runas del DESTINO (tolera 1 signo de mas); la ruta se abre 30 s en ambos sentidos, se cancela si otro abre hacia el mismo destino, y se CRUZA por un trigger (no hay teletransporte por cercania). Portales circulares con disco animado (`PortalSurface.shader`, `PortalVisuals`): oscuro, carga, remolino y aviso de cierre. Identidades: tower-study = crystal+collection+region; watchtower = aeroform+column+pull; field-circle = earth+crush+weave; cave = fire+dispersion+column.
- **Mitades mas faciles:** tolerancias generosas, cierre automatico de la costura y cada mitad debe aportar al menos 25 % del anillo (40-60 % por lado; 80 % total no se une, 90 % si). Log `[Mitades]` con el motivo de cada rechazo.
- **Reiniciar el mundo ya no crashea** (`SealAnnotations` con textos destruidos). Arreglos visuales: marco de puerta de la cabana sur sin solape, barandas de la torre de vigia mas altas y con colision, canilla de la estacion de agua eliminada.
- Pruebas: 334 EditMode, smoke, `PORTAL` (15), `HALVES` (11) y la sonda de entrada real (30) en verde. Hecho por subagentes (Sonnet: logica de mitades y portales; Opus: portales circulares y arreglos).

## 2026-10-09 — Bloque 6 del plan: estructuras, portales, reposicion y reciclaje
- **Estructuras** (`Editor/Map/MapStructures.cs`, raiz `Map/Structs`): torre de vigia sobre una loma (con rampa y portal), 2 cabanas (mesa, tintero fijo, papeles y un libro de hechizos), cueva (portal, runas de metal), 4 afloramientos de roca como cobertura, circulo de piedras con portal, santuario con estacion de reciclaje y puesto de suministro. Se generan desde `MapBuilder.Build()` sobre `ValleyShape`.
- **Portales** (`World/Portal`, `Casting/PortalRecipe`, `Data/Portals/portals.json`): 4 portales en 2 pares (`tower-study`<->`watchtower`, `field-circle`<->`cave`). Cada uno tiene una placa donde se dibuja una receta de glifos (sigilo + 3 o 4 signos; `field-circle` es ANIDADA); si el reconocedor la lee igual, el portal carga 2 s, se abre 10 s y el jugador a menos de 2,5 m viaja al par. Un signo de mas o la receta de otro portal no abren. Aun sin aprendizaje de recetas ni efectos (estados y `Progress01` listos).
- **Reposicion anti-agotamiento:** `SupplyPoint` (clona una plantilla cada X s con limite de vivos por `ownerId`), `RecyclingStation` (1 runa agotada = 1 nueva de su clase; una no agotada cuesta 2; papel = papel limpio; 8 s) y `WorldObjectBudget` (tope 40 sueltos y 12 por tipo; los mas viejos fuera de manos y a mas de 15 m de la camara se achican). Runas de oro solo en un relicario lento (600 s). Aviso al agotarse una runa y «(agotada)» en su nombre.
- Pruebas: 318 EditMode; smoke (+ chequeo de 4 portales, suministros y estacion); `HarnessCanvasMatrix Only=PORTAL` (7 chequeos con el reconocedor real: receta correcta abre, signo de mas / receta de otro no abren, el jugador viaja al par). Capturas revisadas. Hecho por subagentes (Sonnet: reposicion y portales; Opus: estructuras). Pendiente: prueba a mano (alturas de terreno, rampa de 30 grados, portal del estudio junto a mesas), aprendizaje de recetas por libros, efectos de portal. Ver KI-113 a KI-115.

## 2026-10-09 — Circulos magicos anidados
- Un anillo EXTERIOR cerrado que contiene 2 a 4 anillos INTERIORES cerrados (radio <= 60 % del exterior, dentro con margen del 8 %, sin solaparse), cada uno con su glifo, se lee como un sello compuesto: cada interior es un hechizo completo (elemento y signos propios) y todos salen a la vez desde su posicion; el exterior AMPLIFICA (`1 + 0,5 ln(exterior/mayor interior) + 0,5 ln(n)`, tope 2,5x sobre `inkPower` y `strength`). El retardo de lanzamiento es la suma de los de cada interior (maximo 4 s). Maximo 2 niveles. Si no hay interiores cerrados validos, se lee como siempre (`NestedSealReader.TryRead`, `NestedMath`, `SpellCaster.CastNested`, evento `NestedCompiled`).
- Para que el sello compuesto se reconozca hay que ABRIR el exterior primero (un arco) y cerrarlo AL FINAL: si se cierra un interior antes de que exista el exterior se lanza como sello normal (canon: el anillo se cierra al final).
- Pruebas: 287 EditMode; `HarnessCanvasMatrix Only=NESTED` (2 interiores = 2 lanzados, 1 interior = lectura normal, interiores abiertos = sin compuesto, carga y lanzamiento: 5 chequeos) y regresion de CHARGE, SPELLS y smoke en verde. Hecho por un subagente Opus. Pendiente: probar a mano, anotaciones (`SealAnnotations`) con varios `SealAnalyzed`, limite de hechizos activos (`maxActive` 6).

## 2026-10-09 — Tintas por tipo con cinturon y mitades para cualquier lienzo
- **Cinturon = tintas:** la barra vuelve a 3 slots. Sin cinturon se lleva UNA clase de tinta; con cinturon un slot de cartuchos por clase (normal, poderosa, resistente; 4 cartuchos de 5 usos cada una). **V** cambia la tinta activa, **R** recarga con ella (tambien en vista completa). `InkCartridgeStock` reescrito; HUD con slot de cartuchos grande o tres slots chicos con la activa resaltada; las pistas del panel de contexto no saltan de linea.
- **Mitades (canon Sylph Shoes):** cualquier lienzo con el anillo ABIERTO que queda pegado borde con borde (cualquier borde, mismo plano y cara) 0,4 s a otro se funde con el en un solo lienzo y el sello se completa y lanza; ambos se borran (`CanvasJoinMath`, `CanvasJoinSystem`, evento `SpellCaster.CanvasEdited`). Conviven con la fusion de runas armadas.
- Pruebas: 272 EditMode, smoke de Play y `HarnessCanvasMatrix Only=HALVES` (lado a lado, arriba/abajo y separados 0,5 m: PASS). Hecho por subagentes. Docs: PLAN_OCTAVA_TANDA (4b), GAME_DESIGN. Pendiente: circulos anidados (propuesta aprobada en el plan), pistas «V: cambiar tinta» en la pluma y el tintero.

## 2026-10-09 — Correcciones de la prueba a mano (rueda, recarga en vista completa, pistas)
- **Rueda estandarizada:** con cualquier cosa agarrada (tambien un cuaderno) la rueda acerca/aleja; en vista completa vuelve a ser el grosor de la herramienta (`PlayerInteractor.HandleWheel`, `ObjectMover`).
- **Recargar tinta (R) en vista completa** de lo que se mira sin agarrar (`SurfaceFocus`): ahora funciona.
- **Pistas de la HUD:** con algo en la mano secundaria se quitan de la principal «Q: arrojar» y «Rueda: grosor» (`HudText.DropHeldConflicts`), asi no se repiten ni saltan de linea; la secundaria muestra siempre «Rueda: distancia».

## 2026-10-09 — Bloques 4 y 5 del plan: runas por material, fusion, cinturon y grimorio
- **Runas:** todas con la misma logica (`Rune` + `SealTrigger` + `DrawingCanvas`); tipos Piedra (2 usos de por vida), Metal (5, resiste agua y fuego) y Oro (10, enfriamiento corto, brillo y luz propios). Se **agrietan** al gastarse (`RuneVisuals`) y una agotada ya no sirve («hay que reciclarla», bloque 6). Se eliminan las «mitades» (`SplitSealHalf`). Colocadas: 2 piedras de campo + 2 para probar la union + 1 metal (campo) + 1 oro (pedestal del estudio) + la placa de presion.
- **Fusion:** dos runas armadas que se tocan (`RuneJoin`, `SpellFusion`) lanzan UN hechizo: la mas grande manda tamano/origen/direccion y se unen las primitivas del plan; ademas se emite el efecto de la chica en el mismo origen (combos fuego+viento, agua+cristal). Cada una gasta un uso. `SpellCaster` gana `Compile`/`Emit`.
- **Cinturon** (`World/Belt`, `MapBelt`): en la mesa de alquimia (piso 2); al equiparlo suma 2 slots chicos laterales (teclas 4 y 5, `HotbarMath`). **Grimorio:** si queda suelto y te alejas mas de 12 m (2 s) vuelve al inventario (`GrimoireMath`, T lo reabre).
- Pruebas: 256 EditMode; smoke de Play (+chequeos de runas metal/oro y del cinturon); `HarnessCanvasMatrix Only=RUNEJOIN` (fusion y desgaste). Hecho por subagentes (Sonnet: logica; Opus: arte y HUD). Pendiente de probar a mano.

## 2026-10-09 — Bloque 3 del plan: roca, cristal, agua, viento y efectos de la tinta
- **Punto de enganche:** `Output/Bodies/SpellBodies.cs` (llamado desde `SpellOutputController.SpawnSpellEffect`) agrega el cuerpo fisico propio de cada elemento. Modulos: `RockSpell`, `CrystalSpell`, `WaterSpell`, `WindSpell` (+ `*Math` puros con tests: 231 EditMode en total).
- **Roca (tierra):** una roca fisica (radio = anillo, mas grande con tinta poderosa) que se forma flotando y cae; agarrable, arrojable, sirve de muro/escalon/proyectil; maximo 10; desaparece a los 120 s (`ExpiringBody`). **Cosas en el aire:** lo fijado con E se cae solo al minuto (`PinnedBody`, `PhysicalCanvas`).
- **Cristal:** esfera de radio anillo x4 (8-25 s): cristaliza los cuerpos cercanos (rigidos, quietos, indestructibles, celestes), placa de cristal en el piso y congela agua (`IFreezable`).
- **Agua:** gotas que colisionan, charcos que escurren por la pendiente (16), recipientes que se llenan (`WaterContainer`, menu `SpellSimulator/Water/Setup Containers`), zona inundada que hace flotar objetos livianos y hielo sobre lagos/charcos.
- **Viento:** arrastre ~ v^2/masa en un cono (los livianos vuelan mas), columna de aire que hace planear al jugador (`WindColumn`/`PlayerMovement`), el fuego del pasto se propaga segun el viento (`GrassFire.AddWindBias`) y el cono apaga llamas chicas (`MagicWorld.SnuffSmallFlames`).
- **Tinta:** la poderosa ya agranda roca, cristal y caudal de agua/viento (`inkPower`); la resistente impide que el agua rompa el sello (`SealBreaker`: funciona mojado y bajo el agua).
- Verificado: compilacion, 231 tests, smoke de Play y `HarnessCanvasMatrix Only=SPELLS` (lanza tierra, cristal, agua y viento sin errores: 8 chequeos). Hecho por subagentes (Sonnet: roca, cristal, viento; Opus: agua). Pendiente de probar a mano. Pendientes conocidos en KNOWN_ISSUES (KI-106 a KI-109).

## 2026-10-09 — Retardo de lanzamiento con brillo del anillo
- Cerrar el anillo de un sello (sin disparador) ya no lanza al instante: pasa a la fase `Charging` entre 0,5 y 2 s segun el tamano del anillo (`SealCharge.Duration`). Se puede mover el lienzo y apuntar; si se borra o edita durante la carga se cancela, y un trazo nuevo la reinicia. Runas, placas, estampas y `Cast` directo siguen instantaneos. `SpellCaster.castDelayEnabled` lo apaga.
- Brillo (`Output/SealGlowDirector` + `Resources/SealGlow.shader`): el anillo brilla del color del elemento (fuego rojo, agua celeste...), pulsa mas rapido y hace un destello al lanzar. Se crea solo junto al `SpellCaster`.
- Pruebas: `SealChargeTests`, `SealActivationTests` (+5), `SealGlowCurveTests`; harness `Only=CHARGE` (carga, lanzamiento y cancelacion, 5 chequeos). Hecho por subagentes (Sonnet: logica; Opus: brillo). Falta ver el brillo a mano (Bloom, Quest y WebGL: ver el shader en `Resources`).

## 2026-10-09 — Bloque 2 del plan: tinta, cartuchos y tinteros fijos/portatiles
- **Logica** (`Core/InkKind`, `InkMath`, `InkCartridgeStock`; +14 tests, 175 en total): el gasto por metro se normaliza al tamano del lienzo (referencia 0,5 m, tope x8); tintas Normal/Poderosa/Resistente (las especiales gastan x2; poderosa x2,5 de potencia; resistente = `waterproof`). Cada `Stroke` lleva su `Ink` y `SpellCaster` fija `SpellIR.inkPower/waterproof` con la tinta dominante (el efecto real va en el bloque 3).
- **Cartuchos:** `InkSupply.Cartridges` (5 usos cada uno, 2 al empezar, maximo 4). R gasta un uso, llena la pluma y la deja con la clase del cartucho; apuntando a un tintero fijo recarga desde el.
- **Tinteros:** fijos (pedestal de piedra, inagotables, no se levantan) y portatiles (frasco; E lo guarda como cartucho). Torre: 3 fijos + 4 portatiles (Normal x2, Poderosa, Resistente) y 1 portatil en el campo de practica.
- **HUD:** slot de cartuchos (frasco del color de la clase, contador y 5 pips de usos) y medidor de la pluma con el color/nombre de la tinta. Chequeo nuevo en `HarnessPlaySmoke`.
- Hecho por subagentes (Sonnet: logica; Opus: HUD y arte); verificado con compilacion, tests, smoke y captura. Pendiente de probar a mano. Docs tocadas: PLAN_OCTAVA_TANDA, STRUCTURE.

## 2026-10-08 — Cuaderno agarrado + vista completa a veces no dejaba dibujar
- Causa medida (`HarnessCanvasMatrix` con `Only=FOCUSRAY`, 40 chequeos): el rayo del lapiz tomaba el PRIMER collider; si otro objeto (otro papel, un mueble) quedaba entre la camara y el lienzo enfocado, no se dibujaba. Ahora `FocusMode.FocusedCanvas` (lo fijan `PhysicalCanvas.SetFocus` y `SurfaceFocus`) hace que, en vista completa, `PhysicalTool.TryShootRay` solo vea el lienzo enfocado (sin allocations: `RaycastNonAlloc`).
- Diagnostico nuevo: `Respawnable` loguea por que reaparece un objeto (cualquier objeto que reaparece pierde su vista completa). Docs tocadas: PLAN_OCTAVA_TANDA (pendientes: mas hechizos prearmados + descubrirlos, crear/guardar hechizos, menu de pausa), ROADMAP, STATUS, Home.

## 2026-10-08 — Bloque 1 del plan: controles nuevos (PLAN_OCTAVA_TANDA)
- E agarra y, con algo agarrado, lo deja en el aire (PinnedBody/flotar); Q arroja (se elimina «soltar»); T abre el grimorio; Esc lo abre a pantalla completa / lo cierra y reemplaza a B; Tab = vista completa del lienzo (antes V); F da vuelta la hoja y la saca de la vista completa; clic de la rueda sigue fijando; rotar con clic derecho es ~2,4x mas sensible (`RotateDegreesPerUnit` 0.6).
- Textos actualizados (HUD, grimorio, libros, sellos) y tabla de controles de GAME_DESIGN. Nuevo `PLAN_OCTAVA_TANDA.md` con todas las decisiones del plan (bloques 1-7). Pendiente: menu de pausa dentro del grimorio; confirmar a mano rotar mientras se camina.

## 2026-10-08 — Runa: diagnostico de "no sale el hechizo" sin cerrar la vista completa
- En Play, soltar la runa armada sin vista, con V abierta y tras cerrar V dispara el hechizo en los tres casos (`HarnessCanvasMatrix` con `Only=RUNE`, 3 chequeos PASS). Hipotesis mas probable: tras lanzar, la runa queda `Spent` y un circulo nuevo encima no la rearma (regla de `SealActivation`: hay que borrar el sello).
- `SealTrigger` ahora loguea cada golpe >= 1 m/s (velocidad, umbral, fase, usos) y el resultado del disparo, para diagnosticar a mano desde la consola. Docs tocadas: CHANGELOG.

## 2026-10-08 — Matriz de pruebas de lienzos (`HarnessCanvasMatrix`)
- Nuevo harness `SpellSimulator/Harness/Run Canvas Matrix` (Play, ~7 min, `Logs/harness-canvasmatrix.txt`): soltar, V + dibujar + soltar, fijar y desfijar, arrojar fuerte contra el piso, para 11 lienzos agarrables/runas, vista completa de 8 fijos, y caida fuerte/fijado de herramientas, sellos y movibles. Estado actual: PASS (413 chequeos). Filtro opcional: `SessionState "HarnessCanvasMatrix.Only"`.
- Docs nuevas: `Docs/TESTING.md` (tipos de lienzo, casos automaticos y checklist manual PC/VR). Docs tocadas: TESTING.

## 2026-10-08 — Lienzo/runa agarrada y en vista completa (V) quedaba pegada a la pantalla
- Causa (reproducida en Play): `PhysicalCanvas.SetFocus(true)` lo hace hijo de la camara; al soltarlo con E, Q o el clic de la rueda, `OnRemoteRelease` ponia `remoteHeld=false` antes de `SetFocus(false)`, que entonces no lo desparentaba. Quedaba hijo de la camara (congelado en el centro, sin poder agarrarlo ni dibujar). Ahora `OnRemoteRelease` hace `SetParent(null)`.
- Extra: `ObjectMover.FixedUpdate` deja quieto el objeto mientras `SurfaceFocus.IsActive` (antes la camara y el movedor se perseguian y el objeto huia).

## 2026-10-08 — Cuatro bugs de la prueba manual (fijado, flotacion, runa de fuego, atravesar el piso)
- **Fijar/desfijar:** `ObjectMover` dejaba el objeto generico (banco, mesa) como `isKinematic=true` y al volver a agarrarlo guardaba ese estado como "original", asi que nunca se soltaba. Nuevo `PinnedBody` (World): recuerda la fisica original, se quita al agarrar de nuevo (`PinnedBody.Unpin`) y restaura todo.
- **Flotacion:** `PinnedBody` aplica el mismo vaiven que `PhysicalCanvas` (menos cabeceo, para muebles grandes).
- **Crash de la runa de fuego:** `BurnEffect` mezclaba modos en `velocityOverLifetime` (x/z constante, y rango) -> "Particle Velocity curves must all be in the same mode". Ahora los tres ejes son TwoConstants.
- **Atravesar el piso:** los Rigidbody iban en deteccion Discrete. `Respawnable.Awake`, `ObjectMover` y `PhysicalCanvas.Fall` fijan `ContinuousDynamic`. Falta confirmar a mano con lapices lanzados fuertes.
- Test de humo: +1 chequeo (fijar y desfijar un objeto generico). Docs tocadas: STRUCTURE.

## 2026-10-08 — Graphify en Windows
- HARNESS: cómo instalar y correr graphify en Windows (`python -m graphify`, mover `graphify-out` fuera de `Assets/`). Docs tocadas: HARNESS.

## 2026-10-08 — Cristal con look propio (celeste)
- El sigilo `crystal` sigue siendo elemento Tierra (reacciones/fisica/danio intactos) pero usa su propio `ElementLook` (`Data/Elements/Crystal.asset`): esquirlas facetadas celestes (`LowPolyMeshes.Crystal`), motas brillantes, impactos con fragmentos y destellos, y estacas de cristal + escarcha celeste en el suelo (`GroundMarks`, `ElementLook.crystalline`).
- `SpellOutputController.LookFor(element, sigilId)` elige la variante; `MagicField.SigilId`. `ElementVfxSetup` (idempotente, menu VFX/Setup Cristal) crea el look y lo asigna en `SystemManagers.prefab`.

## 2026-10-08 — Traspaso del proyecto
- `Docs/ONBOARDING.md` (instalacion, primer arranque, verificacion con y sin Editor, MCP, builds, trampas), backlog priorizado al final de `ROADMAP.md`, `README`/`CLAUDE.md`/`STATUS`/`Home` actualizados y rutas absolutas quitadas de la documentacion.
- `ProjectSetup.FixBuildScenes`: las escenas del build eran `SampleScene` (inexistente); ahora `Pradera` (0) y `Escena`. Ajustes WebGL de `ProjectSettings.asset` versionados.
- Menu `SpellSimulator/Harness/Run Play Smoke`. Verificado en batch (sin el Editor abierto): compila y pasan los 161 tests EditMode.

## 2026-10-08 — Septima tanda (parte 3): mundo
- **Carteles:** el poste va detras del tablero (antes tapaba el texto del medio).
- **Zonas de practica:** piso casi plano (desnivel < 0,28 m a 2,5 m a la redonda, 8 sondas) y zonas prohibidas (campo de practica, colina de la torre, spawn); bajaron de 57 a 44 piezas. Tus ajustes manuales siguen aplicandose (`MapLayout`).
- **Estacion de agua:** pizarra chica fija en el muro sobre la pila (nada que sumergir); el cartel explica el chorro y que el agua borra la tinta.
- **Estacion de viento:** papeles y plumas mas livianos y con menos freno (masa 0,02/0,01, damping 0,7-0,8) y giran. Sin verificar en Play: la sonda `HarnessWindProbe` no pudo lanzar un hechizo valido sobre la pizarra rectangular (el harness dibuja en UV cuadrado).
- **Reconocimiento agua/viento:** evaluado y descartado el desempate por chamfer (KI-105).

## 2026-10-08 — WebGL: diagnostico y precision de shaders
- `WebGLBuild` con dos modos (menus `WebGL (diagnostico)`: Development + compilacion rapida, y `WebGL (itch.io)`: release Gzip). El diagnostico no mostro errores propios; el libro, los lienzos y el anillo de tinta del grimorio se ven bien en el navegador de prueba (build release tambien).
- Shaders de tinta, libro, calcomanias, marcas de suelo y particulas en `float` en lugar de `half` (GPUs con precision reducida en WebGL/movil). Hipotesis sin confirmar para lo que la usuaria ve invisible en itch.io (KI-104): pedir navegador, GPU y consola F12.

## 2026-10-08 — Septima tanda (parte 2): textos, creditos y tinta
- 'Taller' -> 'Simulador' en el menu; creditos en grilla de roles (Programacion, Arte, Diseño de juego, Diseño de interfaz, Musica y sonido, VFX) con cierre 'Hecho con Unity 6 / v0.1.0 · prototipo'.
- 'Estampa' -> 'Sello' en HUD, hints, grimorio y libros.
- Tinta visible: 'Tinta 72 %' en el contexto, barra fina en los slots con herramienta de tinta y hint del tintero ('Tintero 72 %', `[R] Recargar tinta`; `Inkwell.Infinite`).
- Cristal: VFX celestes propios (ver arriba). Regenerar el mapa conserva los 11 ajustes manuales (`MapLayout`). 161 tests y PlaySmoke en PASS.

## 2026-10-08 — Septima tanda (parte 1): sellos, calidad grafica y libros
- **Hechizos a sello:** boton 'Cargar en el sello' en el detalle de un hechizo (`Stamp.LoadSpell`, `StampPattern.Compound`); sellos con dibujo ~1,8x mas grande (`Stamp.PatternScale`, tope `MaxCanvasFill` 0,9 del lienzo).
- **Calidad grafica Baja/Media/Alta** en Opciones del grimorio (`GraphicsQuality`, `GraphicsQualityApplier`): escala de render, sombras, MSAA, contorno y particulas; default Alta en PC y Media en WebGL/Quest; persiste en PlayerPrefs.
- **Libros:** atril sin libro modelado detras (se veia doble), contorno mas marcado y dorado pulsante si no se leyeron; luz a la mitad.
- 161 tests en PASS. Falta regenerar el mapa para ver los atriles. Pendiente de la tanda: textos/creditos/tinta, mundo (viento, agua, carteles), reconocimiento agua/viento, cristal y WebGL.

## 2026-10-08 — Los ajustes manuales de la escena sobreviven a MapBuilder.Build()
- `Editor/Map/MapLayout.cs`: al empezar un Build compara la escena con la linea base (`Logs/MapBaseline.json`, al terminar el Build anterior); lo movido a mano (posicion/rotacion/escala locales) se guarda en `Data/MapOverrides.json` y se reaplica al terminar el Build (mismo camino jerarquico). Menus `SpellSimulator/Map/Capturar mi layout manual` y `Borrar overrides del layout`. Primera captura: 11 objetos (zonas Path8/Path9, GiantPaper_Field).
- Quedan fuera terreno, vegetacion y agua. Si un objeto movido a mano ya no existe tras un Build, su override se ignora.

## 2026-10-08 — Build de WebGL para itch.io
- `Editor/WebGLBuild.cs` (menu SpellSimulator/Build/WebGL (itch.io) o `WebGLBuild.Run()`): Gzip, sin hilos, memoria 256 MB-1 GB, solo `Pradera`; salida `Builds/WebGL` y resultado en `Logs/build-webgl.txt`. Build de 32 MB (~19 min la primera vez), `Builds/SpellSimulator-WebGL.zip` de 34 MB.
- `SentisGlyphClassifier` usa `BackendType.CPU` en WebGL (no hay compute shaders).
- Probado en el navegador con un servidor local con `Content-Encoding: gzip`: carga, muestra el menu y entra a Sandbox sin errores de consola. Sin probar dibujo/reconocimiento en la web ni rendimiento. Ver KI-103.

## 2026-10-08 — Volumenes de musica y efectos
- `AudioDirector` aplica los volumenes de Opciones del grimorio (KI-094) y refresca la musica y el viento al instante.

## 2026-10-08 — Sexta tanda, Fase 3: menu principal y VFX de elementos
- **Menu principal** (`MainMenu`, UI Toolkit, en Pradera): Sandbox, Duelo (proximamente), Informacion (grimorio a pantalla completa), Creditos (Tamara D'Angelo) y Salir; camara orbitando la torre; en VR se entra directo. `PlayerInputReader.Gate` (Full/BookOnly/None) congela el input mientras esta abierto. Se vuelve desde Opciones del grimorio ("Menu principal").
- **VFX:** tierra rehecha (esquirlas y estacas low-poly que se desmoronan, polvo y fragmentos al impactar), agua (gotas azules translucidas, espuma y spray), viento (estelas curvas y hojas en vez de humo gris), objetos prendidos emiten desde su malla. Costo medido: agua ~520, tierra ~315-370, viento ~210 particulas. `ElementVfx`, `LowPolyMeshes`, `ElementVfxSetup` (menu SpellSimulator/VFX).
- **Harness:** `HarnessTestRunner` y `HarnessPlaySmoke` guardan la escena antes de empezar (evita el cartel de "guardar escena" que colgaba el MCP).
- 154 tests y PlaySmoke en PASS. Sin probar a mano; ver KI-100 a KI-102.

## 2026-10-08 — Sexta tanda, Fase 2: torre, puerta y apartado Hechizos
- **Torre rediseñada** (Opus): piedra y madera calidas, alfombras, vigas, faroles, cortinas, ventanas y banderas; recorrido puerta-atril; **estacion de viento** (tablero, papeles, plumas, banderines) y **estacion de agua** (pila con agua real y barquito) con carteles; sin luz violeta. `SaveMesh` reescribe la malla por la API (la copia dejaba mallas viejas en pantalla).
- **Puerta interactuable** (`TowerDoor`, E abre/cierra, arranca abierta, el reinicio la deja abierta) y el hint de E se actualiza si cambia el texto.
- **Apartado Hechizos** del grimorio (menu I-VI): 7 hechizos como data (`Data/Spells`), 2 iniciales (Rafaga, Chorro de agua) y 2 libros nuevos (`spells-wind-water`, `spells-fire-earth`); `SpellDef/SpellStrokeBuilder/SpellCatalog`. Desvio del ADR-034: el JSON guarda la composicion y los trazos se arman desde el diccionario.
- 151 tests y PlaySmoke (con chequeos de la puerta) en PASS. Sin probar a mano.

## 2026-10-08 — Ajustes tras la prueba: outlines, circulo inicial, zonas de practica y spawn
- **Bug del generador:** la plantilla `PaperCanvas` habia desaparecido de `Pradera.unity` y `CanvasDesigns`, las zonas de practica y los props se omitian en silencio al regenerar; `MapBuilder.EnsureCanvasTemplate` la rehace desde `Paper_S`. Ahora hay 57 piezas en `Practice` y `Props_Field`.
- Outline mas leve en herramientas (1,8 mm) y mas fuerte en libros (7,5 mm). `magic_circle` se conoce desde el inicio (5 glifos iniciales).
- El jugador nace dentro de la torre, y el atril con el libro de los cuatro elementos esta junto a la puerta.

## 2026-10-08 — Sexta tanda: ajustes de la Fase 1 y primera parte de la Fase 2
- **Vista completa:** V sobre lo mirado (`SurfaceFocus`: lienzos enteros, ambiente = zona de 1,2 m, nunca el suelo), ESC la cierra, correccion del desfase en objetos chicos (UV por interseccion con el plano real, centrado en la superficie), hints `E / V / R` junto a la mira.
- **Libros y herramientas:** luz mas tenue (~35 %) y contorno propio `OutlineHighlight` (casco invertido, shader en `Resources/`); "Circulo Magico" primero en Glifos con boton doble.
- **Movibles:** masa realista y esfuerzo segun peso (`Movable`, `MovablesSetup`); sillas de la torre, props nuevos y 10 zonas de practica (lago y senderos, `CanvasDesigns.Practice`).
- **Plan:** ADR-034 (guardar hechizos) y fases H1-H5 en ROADMAP. Pendiente de Fase 2: torre (Opus), spawn, puerta, apartado Hechizos; Fase 3: menu principal y VFX.
- 143 tests y PlaySmoke en PASS. Sin probar a mano.

## 2026-10-08 — Sexta tanda, Fase 1: controles, grimorio, libros y HUD
- **Controles:** la rueda solo cambia grosor (pincel) o distancia; paginas con Z/X; C = agacharse (toque) / tumbarse (mantener); zoom con Alt izq.
- **Grimorio:** TAB visible (4.o slot fijo a la izquierda de la hotbar), ESC lo abre/cierra, ya no oculta la HUD fuera del modo fijo (B); layout de controles arreglado.
- **Sigilos del libro:** textura 1024, trazo fino, remuestreo por arco y 2,5 s fijos (`GrimoireStrokeMath` + 2 tests).
- **Aprendizaje:** se empieza solo con fuego, agua, viento y tierra; `levitation` pasa al libro "motion", `column` y el nuevo `magic_circle` al libro "shape". El libro de elementos explica Fuego.
- **Libros:** luz pulsante, "Libro X de Y" y cuantos faltan. **Sellos:** copian solo el simbolo (sin circulo); glifo "Circulo Magico" (`magic_circle`, solo anillo abierto).
- **HUD:** contexto en dos lineas sin cortes, mayusculas, sin rotulos de mano, mas margen arriba, glow sin recorte.
- 143 tests EditMode y PlaySmoke en PASS. Sin probar a mano.

## 2026-10-08 — Plan de la sexta tanda
- Feedback de la prueba manual desglosado en `Docs/PLAN_SEXTA_TANDA.md`: 3 fases con reparto de agentes (Haiku/Sonnet/Opus) y decisiones por confirmar (teclas Z/X, slot del grimorio). Sin cambios de codigo.

## 2026-10-07 — Quinta prueba manual: UI Toolkit, inventario de dos manos, grimorio nuevo, contornos y torre
- **Inventario (ADR-033):** barra de 3 slots (1-2-3) en la mano principal (derecha/izquierda en Opciones) + mano secundaria que arrastra lo
  agarrado con E (`PlayerInteractor` reescrito, `ObjectMover` con cinematicos conducidos y volteo). Rueda = grosor (pluma/goma) o pagina
  (cuaderno) o distancia. Clic de la rueda deja flotando. Cuadernos de 10 paginas (`NotebookPages`).
- **HUD UI Toolkit** (`Scripts/UI`, `Assets/_Project/UI`): barra con miniaturas 3D, contexto con keycaps, avisos compactos arriba a la derecha,
  [E] junto a la mira, lector de libros literal (`BookReaderUI`) con "Aprender este conocimiento". Se oculta con el grimorio abierto.
- **Grimorio** rehecho: se agarra de cualquier parte, secciones Magia/Glifos/Sellos/Controles/Opciones (mano principal, sensibilidad,
  invertir Y, volumenes), estetica de cuero violeta y pergamino procedural.
- **Render:** contorno cartoon por pantalla (RenderGraph) y rim cel en `StylizedLit`; piso quemado organico; llamas del pasto bajas.
- **Mundo:** torre sin luces violetas ni lienzos flotantes, piso 2 amoblado, columnas sobre piso firme, herramientas dentro de las mesas;
  reinicio repone todo y rescata objetos bajo el terreno.
- Trabajo repartido: 6 agentes (Opus: UI, grimorio, render; Haiku: cuadernos, torre, reinicio). 141 tests. KI-084 a KI-095.
- Pendiente: probar a mano; cablear volumenes de musica/efectos (KI-094); Quest (KI-085, KI-095).

## 2026-10-07 — Cuarta prueba manual: HUD tipo Minecraft, tinta lisa, agarre unificado (SIN VERIFICAR EN PLAY)
- Tinta lisa: shader `InkBrush` (Min/Max) sin circulos apilados (verificado con captura); lienzos a 1024 px/m (tope 2048); 6 grosores en teclas 5-0 (1,6 mm a 8,8 cm).
- HUD (`PlayerHud`, `Hud`, `IHudInfo`, `IWidthSelectable`): barra de 4 slots (1-2 mano derecha, 3-4 izquierda), barra de contexto con teclas
  de uso, fila de grosores y barra de tinta; avisos arriba a la derecha (permanentes para "sin tinta"). Compila; no se vio en Play.
- Interactor con slots por mano, E sostiene a distancia lo movible (ObjectMover.TryBegin/End), clic de la rueda deja flotando, se quito la
  rueda de distancia de las herramientas, estampas se ven chicas en la mano, agacharse mas bajo.
- Pendiente: probar todo en Play, tests 131 (pasaban antes de los ultimos cambios), build, docs de controles (GAME_DESIGN aun dice G/1-4 grosor).

## 2026-10-07 — Tercera prueba manual: mover objetos, controles, fuego contenido y más
- **Mover objetos (G)** estilo Garry's Mod (`ObjectMover`, `IRemoteGrabbable`): rueda, clic derecho + mouse para rotar, Shift + rueda, T para
  dejarlo flotando. Las manos de PC cuelgan de la cámara y las herramientas se sostienen inclinadas (pluma/pincel/goma/trapo/estampa).
- **Zoom (X)**, **grosor de la pluma (1–4)**, **tumbarse (Z)** ya existía; esquema de controles reordenado (ADR-032) y documentado en el
  grimorio. Panel de depuración oculto (F3) y avisos como toasts. V = lienzo, B = grimorio a pantalla.
- **Fuego contenido** (`GrassFire`: decaimiento por generación; árboles más difíciles) y **reinicio total** (lienzos, flotantes, estampas).
- **Sellos chicos** se leen mejor (agrandado alrededor del centro), **estampas XL y XXL**, **lienzos gigantes**, caballete corregido,
  sin avisos sobre los botones del grimorio. KI-076 a KI-083.
- Trabajo repartido con agentes Haiku (GrassFire, ObjectMover/zoom, HUD/depuración); corregí un error de compilación suyo.

## 2026-10-07 — Grimorio con clic y estampas arregladas
- Los botones del grimorio se aprietan con **clic izquierdo** (`IPressable.PressWithClick`, `PlayerInteractor.HandleClickPress`); el aviso dice "[Clic]".
- Estampas: botón **"Cargar en la estampa"** en el detalle de cada glifo (`Stamp.Held`/`Stamp.Load`); estampan también sobre el piso y
  objetos (`AimAtCanvas`), con una calcomanía a su medida (`Inscribable.CreateDecal(.., sizeOverride)`); causa del fallo en el piso: el
  anillo de 10 cm quedaba bajo el radio mínimo relativo (6 %) de una calcomanía de 3,4 m. Calcomanías grandes bajan a 2,4/2/1,8 m.
- Un botón delante ya no permite dibujar o estampar en lo que tiene detrás. KI-074, KI-075.

## 2026-10-07 — M6: sellos partidos (SplitJoin)
- `SplitJoinMath` (puro): `Merge` fusiona dos sesiones UV por el ancho de cada mitad; `IsRightNeighbour` decide si B está pegada a la
  derecha de A (tolerancia 8 cm, misma cara). `SplitSealHalf`: al estar pegadas 0,4 s crea un lienzo temporal del tamaño de las dos,
  lanza con `SpellCaster.Cast` y borra las mitades; sola nunca lanza (`ISealTrigger`).
- Dos mitades de piedra junto a las piedras de impacto (`MapContraptions`). 5 tests nuevos (131). Verificado en Play: fuego válido.
- KI-059 resuelto, KI-073 abierto.

## 2026-10-07 — Segunda prueba manual: interacción, grimorio-menú, tumbarse y fuego en el mundo
- **Causa raíz de varios fallos:** la máscara del rayo de E solo veía las capas Canvas/Interactable; libro, estampas y cajas no
  se podían apuntar (`InteractionSetup.FixInteractMask`). Agarrar ahora intercambia de mano.
- **Lienzos:** soltar = caer (cara arriba); **G** = flotar con vaivén suave (`IPinnable`, `PhysicalCanvas.Pin`); caballetes y mesa de
  dibujo bien orientados; papeles/cuadernos con gravedad (no flotan sobre las mesas).
- **Tumbarse (Z)** además de agacharse (`PlayerMovement`, `stanceT`).
- **Objetos grandes:** `Movable` hasta 600 kg, distancia y resorte según tamaño.
- **Grimorio como menú** (`GrimoireScreen`): índice de glifos, detalle, controles, sellos, opciones; no se cierra al alejarse; V = fijo
  a cámara con clic; los 8 sigilos y 4 signos empiezan descubiertos.
- **Tinta del entorno** oscura y calcomanías más grandes (3,4 m en el piso): ya no se cortan los sellos grandes.
- **Mundo inflamable:** pinos y mobiliario reactivos (`FlammableSetup`, perfil Arbol) y `GrassFire` (grilla de pasto con propagación,
  quemado instanciado y llamas con pool). ADR-030/031, KI-066 a KI-072.
- Trabajo repartido: agente Haiku para PlayerMovement (tumbarse), Movable/Interactor, Grimorio y GrassFire; yo, editor y verificación.

## 2026-10-07 — Prueba manual: movilidad, lienzos, entorno, torre y herramientas
- **Cielo:** la cámara de PC usaba un color liso marrón; ahora Skybox (`MapBuilder.SetupLighting`).
- **Movimiento:** correr (Shift), agacharse (Ctrl/C, con chequeo de altura libre) y saltar; velocidades caminar 4,2 / correr 7,4 / agachado 2.
- **Objetos:** `Movable` (resorte hacia la mano, sin empujar al jugador), rueda para acercar/alejar, Q arrojar (`IThrowable`),
  E ignora lo que llevás y los triggers inútiles (`PickHit`); `Movable` en todo lo reactivo.
- **Lienzos:** `PhysicalCanvas` reescrito: suelta = apoya (mesa/piso/pared) o flota; arrojado aterriza cara arriba; F da vuelta
  la hoja (`IFlippable`); V fija a la cámara con mouse como puntero (`FocusMode`, `IFocusable`). Emisión `InkSide` en todos
  (`DrawingCanvas.NoteInkViewer`/`FaceNormal`). Cuadernos, lienzos grandes con marco, pergaminos flotantes, pizarra, caballetes y
  mesa de dibujo (`CanvasDesigns`). Corregida la orientación de piedras de impacto y placa (emitían hacia abajo).
- **Entorno:** `Inscribable` + `InscribedDecal` + shader `InkDecal`: se dibuja sobre el piso, la torre y las cajas; la calcomanía
  sigue al objeto y se rompe con cráter/quemadura/charco (menos los de su propio hechizo), agua, fuego o fractura.
- **Grimorio:** flechas y rueda pasan página, se puede llevar (agarradera inferior) y queda flotando; páginas de Controles y Sellos.
- **Torre:** mesas de trabajo con herramientas, cajas y baúles; **modelos nuevos** de pluma, pincel, goma, trapo y tintero (`ToolModels`).
- **Audio:** salpicadura, chorro de agua y cascada resintetizados (burbujas con subida de tono, murmullo grave y ruido con variación lenta).
- Docs: ADR-027/028/029, KI-060 a KI-065. 126 tests (sin cambios), build y smoke test OK.

## 2026-10-07 — M6: sellos en objetos (impacto y presión)
- `SealPhase.Armed`: con un `SealTrigger` en el objeto, cerrar el anillo arma el sello en vez de lanzarlo
  (`SealActivation.Evaluate` con `deferred`, `ShouldFire`). `SpellCaster.Trigger(canvas)` lo lanza; `ISealTrigger` evita
  que Casting dependa de World.
- `SealTrigger` (Impact por velocidad relativa, Pressure por masa apoyada) y `PhysicalCanvas.settleFlat`.
- `MapContraptions`: 2 piedras de impacto, placa de presión y pesa junto a la mesa de estampas.
- 3 tests de `SealActivation` (125 en total). Verificado en Play: ambos quedan Armed y se lanzan al golpe y al peso.
- Pendiente: `SplitJoin` (KI-059).
- Sello permanente: `SealTrigger.SetPermanent(usos, enfriamiento)` + `SpellCaster.Rearm` / `SealActivation.Rearm`; la placa
  tiene 5 usos y 3 s. Los usos se reinician si el papel se rompe. 126 tests.

## 2026-10-07 — M6: estampas
- `StampPattern` (puro): sigilo + anillo abierto del diámetro de la estampa; signo del tamaño del anillo existente,
  orientado hacia su centro. `Stamp`: se agarra, se carga del grimorio abierto (`Grimoire.CurrentGlyph`, 5 usos) y
  estampa sobre papeles; etiqueta flotante con el glifo y las cargas (`FaceCamera`). Sonidos de estampar y cargar.
- Estampas S/M/L en una mesa del campo + una M en el escritorio de la biblioteca (`MapDetails.Stamps`).
- 3 tests con el modelo (`StampTests`). Verificado en Play: grimorio → cargar → estampar → sello preparado. 122 tests.
- Harness: el asmdef de Editor necesitaba `Unity.TextMeshPro`; nota sobre errores que no llegan a la consola.

## 2026-10-07 — Arreglos: entrar a la torre, moverse y dorso de los lienzos
- KI-056: zócalo de la torre cortado en la puerta (se entra caminando).
- KI-057: `PlayerMovement` sube escalones bajos y no resbala quieto en rampas; cápsula del jugador más angosta y sin
  fricción; muebles fuera del camino de la puerta a la rampa. Verificado: cápsula pasa por la puerta y llega a la rampa.
- KI-058: lienzos visibles por detrás.

## 2026-10-07 — M6: grimorio, libros y descubrimiento
- Nuevo módulo `Learning`: `GlyphLore` (textos en `Data/Lore/glifos.json`), `DiscoveryState` (puro), `Discovery`
  (guardado local + descubrir por experimentación), `LibraryBook`, `Grimoire` (libro-menú que flota frente al jugador,
  glifo que se dibuja solo, explicación, opciones) y `GrimoireButton`.
- `IPressable` + `PlayerInteractor.HoverPrompt` + `InteractionPromptUI`: acciones instantáneas con la tecla de agarrar
  y texto de ayuda bajo la mira, avisos "Descubriste: …". Tab / Y / menú izquierdo abre el grimorio.
- 5 libros en la torre. Sonidos de libro y de descubrimiento. "Reiniciar el mundo" desde el grimorio.
- Verificado en Play: grimorio abre y dibuja el glifo; leer *Los cuatro elementos* pasa de 3 a 6 glifos. 119 tests.
  ADR-026. KI-055 arreglado (textos de ayuda sin GC).

## 2026-10-07 — Arreglos de la prueba manual de M5
- KI-052: rampas de la torre con 3 m de altura libre (antes 2.0 m: no se podía subir al segundo piso). Estantes del
  estudio reubicados fuera del hueco nuevo.
- KI-053: las hojas soltadas caen y se acuestan (`PhysicalCanvas`: gravedad al soltar, frenado del aire, torque de
  asentado). Los papeles fijos (pared exterior y escritorio) no se pueden agarrar.

## 2026-10-07 — M5: audio
- Nuevo módulo `Audio`: `AudioLibrary` (37 cues como datos), `AudioDirector` (pool de 24 fuentes, loops por objeto,
  música y viento de fondo, pájaros al azar), `GameAudio` (eventos → sonidos), `AmbientEmitter` (cascada),
  `FootstepAudio` (pasto/madera/piedra), `CollisionAudio` (golpes de cajas, piedras y muñecos).
- Eventos nuevos para el audio en `PhysicalTool`, `ElementReactive`, `WaterVolume`, `GroundMarks`, `SealBreaker`,
  `Health` y `MagicWorld` (nadie depende del audio).
- 29 sonidos sintetizados con `Tools/Audio/synth_audio.py` + 281 de Kenney CC0 (RPG Audio, Impact Sounds, Interface
  Sounds; descargados con permiso de Tamara). `AudioImportRules` (Vorbis mono).
- Verificado en Play: música, viento, cascada, lanzamiento y 10 loops de fuego sobre 10 objetos ardiendo. 116 tests.

## 2026-10-07 — M5: cascada, pasto, detalles de la torre, papeles y post-proceso
- Cascada (`Waterfall.shader`: vetas que caen, espuma) que sigue la ladera real + arroyo con `WaterVolume` hasta el
  lago, salpicaduras y bruma al pie. `ValleyShape`: cauce del arroyo (+1 test).
- Pasto y flores agrupados en hasta 36 mallas (sin colliders ni sombras). Puerta de tablones abierta, velas con llama, motas
  mágicas en biblioteca y estudio, atril con libro abierto.
- Papeles: fijo en la pared exterior de la torre (emite hacia el campo), chico y mediano agarrables en la mesa de lectura.
- Post-proceso global (bloom, tonemapping neutral, saturación/contraste, viñeta) y cámaras con post-proceso.
- Verificado en Play: partículas vivas, papeles en su lugar, el papel de la pared lanza hacia el campo. 114 tests.
  Mapa: ~76k triángulos.

## 2026-10-07 — M5: blockout del mapa (Pradera)
- Nueva escena `Pradera.unity` (build index 0) generada por `MapBuilder`: terreno low-poly de 208 m con montañas, lago
  con `WaterVolume`, ~250 pinos, 45 rocas, caminos, campo de práctica con mesa de herramientas, y la **torre**
  (`TowerBuilder`): muro de piedra con puerta y ventanas, 3 pisos con rampas en espiral y barandas, almenas, techo cónico
  violeta con aro dorado, biblioteca y estudio con estantes, libros, mesas, sillas y luces cálidas/violetas.
- Shader `StylizedLit`: color por vértice, luz en bandas, sombras de URP, luces puntuales, niebla. Cielo procedural,
  ambiente trilight y niebla celeste.
- `ValleyShape` (puro) + 5 tests. `Escena.unity` queda como laboratorio. ADR-024. 113 tests.

## 2026-10-07 — M4: suelo y muñecos de práctica
- Suelo (`GroundReactions` + `GroundMarks`): donde un hechizo toca el piso deja cráter con 3-5 rocas que emergen
  (tierra; las rocas son piedra y las atrae el pull de tierra), quemadura (fuego) o charco que se seca en 20 s (agua).
  Shader `GroundMark` (ADR-023). Presupuestos: 24 marcas, 30 rocas. El reinicio las borra.
- Nuevo módulo `Combat`: `Health`, `DamageTable` (valores del Duelo), `DamageModel` (puro, tests), `ImpactDamage`,
  números de daño flotantes. `MagicWorld` aplica el daño de los hechizos y la quemadura.
- `TrainingDummy`: muñeco de tela sobre un poste con resorte (se balancea), arde, se rompe y reaparece a los 4 s.
  Dos en la escena: detrás de los blancos y a la izquierda.
- Verificado en Play Mode: tierra al piso → cráter + 4 rocas; fuego al muñeco → 26 de daño, arde, se consume y
  reaparece con 100. 108 tests.

## 2026-10-07 — M4: agua y pull canónico
- `StylizedWater.shader`: olas suaves por vértice y hasta 16 ondas de impacto calculadas en el fragmento, con espuma
  (sin render textures: apto Quest).
- `WaterVolume`: flotación según el material (`MaterialProfile.buoyancy`: madera flota, piedra se hunde), arrastre,
  salpicaduras al caer, ondas cuando un hechizo toca el agua, **vapor** si es fuego y **chorro de agua** hacia el sello si
  es agua con pull. Lo sumergido se moja y se apaga (`MagicWorld`).
- KI-037: el pull ya no atrae cualquier objeto, solo materia de su elemento (`IElementMatter`: piedra = tierra, lo que
  arde = fuego). `MaterialProfile.element`.
- Escena: estanque de piedra a la derecha del papel (4×4 m) con dos cajitas que flotan y una piedra que se hunde; una
  piedra suelta para probar el pull de tierra. Verificado en Play Mode con capturas.

## 2026-10-07 — M4: el mundo reacciona (núcleo)
- Nuevo módulo `Reactions`: `ReactionModel` (reglas puras), `MaterialProfile` (Madera, Papel, Piedra, Tela),
  `ReactionTable` (elemento × material como datos), `ElementReactive`, `MagicWorld` (ticks a 15 Hz), `BurnEffect`,
  `Shatter` (fractura por grilla), `WorldResetter`.
- El fuego enciende la madera, se propaga a los vecinos, carboniza y la consume hasta romperla; el agua apaga y moja
  (lo mojado no prende hasta secarse); el viento aviva lo que arde y enfría lo que no; la tierra rompe la madera y
  no la piedra. `MagicField.ExposureAt` usa la misma geometría que la física.
- `SealBreaker`: si el papel se empapa o se prende fuego, el sello se pierde (canon). El hechizo no afecta a su propio papel.
- Reinicio del mundo: Backspace / Select / Y izquierdo. Escena: 21 objetos de madera/piedra + papel reactivos.
- Harness: `HarnessSeals` dibuja y lanza sellos de plantilla. Verificado en Play Mode (fuego → 9/9 blancos ardiendo,
  tierra → 7 rotos, reinicio → 22/22 sanos). Arreglados KI-045 y KI-046. 103 tests.
- Docs: ROADMAP, ARCHITECTURE, STRUCTURE, DECISIONS (ADR-022), KNOWN_ISSUES, GAME_DESIGN, MAGIC_SYSTEM, HARNESS.

## 2026-10-07 — M2: pincel y lectura del sello sobre el papel
- `ToolDefinition` (SO) para cada herramienta; `PhysicalTool` lo lee. Assets en `Data/Tools`: Lápiz (4 cm),
  **Pincel** (10 cm, 20 tinta/m, 150 de capacidad) — nuevo objeto `Brush` en la escena —, Goma y Trapo.
- `Stroke.Width` (metros): cada trazo se repinta con su ancho. El espaciado de sellos depende del ancho (antes un trazo
  rápido o ancho quedaba punteado).
- `SealAnnotations`: tras cada lectura escribe sobre el papel el nombre y la confianza de cada glifo (verde sigilo,
  azul signo, naranja ambiguo, rojo desconocido), una flecha por signo y las advertencias debajo. Se borran al tocar
  el lienzo. Nuevo evento `SpellCaster.SealAnalyzed` (AST + hechizo).
- 91 tests. Docs: ROADMAP, STRUCTURE, ARCHITECTURE, SYSTEMS_DESIGN.

## 2026-10-07 — Primeras fixtures reales y sigilo sin partes sueltas
- Dos sellos grabados por Tamara (mismo dibujo, uno prolijo y uno a propósito desprolijo) pasan a `Tests/Fixtures`.
- El desprolijo fallaba porque una columna cercana se fusionaba con el fuego (confianza 0.43). Nueva hipótesis del
  `SealReader`: separar del sigilo las partes que no lo tocan y leerlas como signos. Ahora lanza fuego.
- Descubierto KI-042: columna con barra curva/separada se lee como `region`. Convención aclarada: la columna apunta
  desde la barra corta hacia la punta del palito.
- 90 tests. Docs: KNOWN_ISSUES, HARNESS, ARCHITECTURE.

## 2026-10-07 — Grabación de sellos y lectura de signos en el panel
- La prueba manual de M3 mostró columnas leídas hacia afuera (abanico) y una columna leída como `region`, sin forma de
  saber qué se dibujó. Ahora `SealRecord` guarda cada sello lanzado (trazos crudos + resultado) en
  `persistentDataPath/Sellos` y `SealFixtureTests` los reproduce como tests.
- El panel lista cada signo: lado del anillo, hacia dónde apunta (adentro/afuera/horario/antihorario) y el giro en grados.
- Abanico más fino (partículas 45%, casi sin flotación): ya no tapa la cámara.
- Docs: HARNESS, STRUCTURE, ARCHITECTURE, ROADMAP. 89 tests (1 ignorado sin fixtures). Build actualizada.

## 2026-10-07 — M3: el hechizo tiene forma y fuerza
- **Pose**: el clasificador lee la salida `angle`, se calibra con las plantillas y da la rotación de cada glifo.
- **Plan** (port de `reading/` + `plan/`): ley vectorial de columnas (chorro, abanico, vórtice), levitación (orbe),
  pull (succión), convergencia (lente), dispersión (fuga), spin-up R‑21. Zona muerta + umbral relativo contra el ruido.
- **Manifestación 3D**: `SpellManifestation` con una pista de partículas por primitiva, tiempos R‑01, en el centro del
  anillo y con el radio real del sello. `ElementLook` × 5 y shader `SpellParticle` (Shuriken, apto Quest).
- **Física**: `MagicField` por arrastre al flujo (empuja cajas y al jugador); `Respawnable` para lo que cae del mundo.
- Papeles emiten hacia el lado opuesto a quien mira (ADR-020). Panel de diagnóstico muestra el plan.
- Escena: plataforma con 9 blancos, cajas y una pesada. Harness: `HarnessCapture` + galería de primitivas.
- 86 tests (pose y leyes del plan). Build de Windows actualizada.

## 2026-10-07 — M2: correcciones de la prueba manual, tinta, trapo, feedback y build
- **Prueba manual**: el sigilo de fuego grande se partía en sigilo + 2 signos `region`. Se resolvió con agrupado por
  **afinidad** (de la referencia) + `SealReader` (lectura guiada por reconocimiento, en un batch). 5 sigilos grandes pasan end-to-end.
- **Dibujo lento**: estabilizador por plataforma y sensibilidad al dibujar 0.6.
- KI-032 resuelto (círculos de glifos no son anillos). **KI-033**: bug del buffer de tensores, lo encontró un test.
- `GlyphClassifier` puro (testeable con el modelo) detrás de `SentisGlyphClassifier`.
- **Tinta**: `InkReservoir`, lápiz con depósito e indicador de color, `Inkwell`, `InkSupply`, `R` para recargar, mojar en VR.
- **Trapo** (`RagTool`), **feedback del sello** (`SealFeedback`), **hápticos** (`Haptics`), contacto en VR (toggle).
- Escena: trapo, tintero, `SealFeedback` en el papel, `InkSupply` en el jugador.
- 64 tests. **Build de Windows** en `Build/SpellSimulator.exe` (verificada: arranca en PC sin excepciones).

## 2026-10-07 — M2: auto-activación al cerrar el anillo
- `SealActivation` (lógica pura) + `SpellCaster.OnStrokeFinished` / `OnSealEdited` / `GetPhase` / `SealPhaseChanged`.
- `PhysicalTool`: al soltar un trazo de tinta se evalúa el sello; el secundario es deshacer en ambas herramientas.
- 6 tests nuevos (50 en total). Smoke test en Play Mode: sigilo → anillo abierto (preparado) → cerrar (lanza) →
  trazo extra (no relanza) → deshacer (rearma) → cerrar (lanza).
- Decisiones de diseño: sellos de piedra (cooldown, 5 usos), números del Duelo, audio y tutorial ⇒ [[GAME_DESIGN]].
- Nuevo issue KI-032 (curvas de glifos leídas como anillo).

## 2026-10-07 — Diseño del juego completo
- Investigación del sistema mágico de Witch Hat Atelier (wiki, artículos, `ground-truth.md` de la referencia) ⇒ [[MAGIC_SYSTEM]].
- [[GAME_DESIGN]]: pilares, modos Libre y Duelo, mapa, catálogo de objetos, flujo de un hechizo, controles y preguntas abiertas.
- [[SYSTEMS_DESIGN]]: superficies inscribibles, tinta, estampas, contraptions, manifestaciones 3D, MagicWorld,
  materiales y reacciones, fractura, agua, daño, progresión, IA y presupuestos para Quest.
- [[ROADMAP]] reescrito en hitos jugables M2–M7 (Libre) y D1–D3 (Duelo).
- ADR-012 a ADR-018. PROJECT y Home actualizados.

## 2026-10-07 — Reestructura del pipeline + port fiel de la referencia
- **Pull de wha-spell-simulator** (54 commits). Adoptado: modelo GlyphStudent (0.9 MB), diccionario actualizado,
  invariantes del compilador. Resumen de novedades en [[REFERENCE]].
- **Nuevos módulos**: `Parsing`, `Recognition`, `Glyphs`, `Casting`; `Compiler` reescrito como lógica pura.
  `SpellCaster` es el único punto de entrada para castear.
- **Port fiel** de `spellBuilder`, `semanticRules`, `spellQuality`, `spellDirection`; diccionario como datos (JSON + asset + sync).
- **Reconocimiento**: rasterizado idéntico al de entrenamiento, batch, TTA ×8, softmax.
- **Anillo**: ajuste de círculo + cobertura → cerrado (activo) vs abierto (preparado); anillos de varios trazos.
- **Bugs**: 17 issues previos resueltos + nuevos encontrados y resueltos (KI-018 aspecto, **KI-019 goma/deshacer borraban
  todo**, KI-027 rasterizado, KI-028…031). Ver [[KNOWN_ISSUES]].
- **Eliminado**: `MouseInputHandler`, botones del HUD, `Assets/Editor` (reemplazado por `HarnessProjectChecks`), carpeta `_Project/VFX`.
- **Escena**: `SpellCaster` cableado, lápiz/goma con referencia al caster, `VRPointer.mat`.
- **Tests**: 44 EditMode (todos pasan) + smoke test de cast en Play Mode por MCP.
- Newtonsoft agregado explícitamente al manifest.

## 2026-10-07 — Entorno de trabajo y harness
- Documentación inicial en `Docs/` (vault Obsidian): PROJECT, ARCHITECTURE, STRUCTURE, GLYPHS, ROADMAP,
  CODESTYLE, HARNESS, KNOWN_ISSUES, DECISIONS, REFERENCE.
- `CLAUDE.md` + `AGENTS.md` con reglas para agentes.
- asmdefs: `SpellSimulator.Runtime`, `SpellSimulator.Editor`, `SpellSimulator.Tests.EditMode`.
- Harness: `HarnessTestRunner` (→ `Logs/harness-editmode.txt`) y `HarnessSceneValidator`. Menú `SpellSimulator/Harness`.
- 15 tests EditMode de `RingDetector`, `StrokeGrouper`, `StrokeCleaner`, `GeometryUtils`, `TensorRasterizer` (todos pasan).
- Graphify: `.graphifyignore`, grafo del código y export a Obsidian.
- Análisis: 17 issues registrados en [[KNOWN_ISSUES]] (crítico: KI-001 logits sin softmax).

## Historial previo (de git)
- `a57a0a1` Agarrar items + dibujar en canvas (VR)
- `eda9f70` VR básico (head movement + detección de manos)
- `b49aff3` Physical Tools & Canvas
- `a6a9aab` 3D Controller
- `368fe20` Tools (Pen & Eraser)
- `37a0dc5` VFX Graph Fire · `daeaa95` RingDetector · `d54fafc` StrokeCleaner · `1190100` Debug UI
- `4e92e91` Diccionario completo · `098a05e` Spell Recognition (Sentis) · `5a7579a` Prototipo inicial
