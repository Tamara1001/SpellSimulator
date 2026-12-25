---
tags: [doc, bugs]
---
# Known Issues y Deuda Técnica

Formato: `KI-NNN` · severidad (🔴 alta, 🟠 media, 🟢 baja) · estado (`abierto` / `resuelto <fecha>`).
Al resolver uno, no lo borres: marcalo resuelto y explicá cómo.

## Abiertos

### KI-253
🔴 `abierto 2026-12-14 (red31)` — **El Quest 3 no llega a 72 cuadros y marea.** Medido con `-gfxbench`, placa al 98 %, nexo / pradera: Alto 23 / 19, Medio 34 / 27, Bajo 41 / 32, Medio sin post-proceso 43 / 30, Medio al 70 % de resolución 46 / 33, todo al mínimo 53 / sin medir. No es solo el post-proceso: pesa la escena. Desde la pradera hay ~1600 renderers y 374 mil triángulos en vista, y `InkOutline` los vuelve a dibujar aunque el contorno esté en 0. Falta la segunda medición, por partes (casco de tinta, MSAA, luces, follaje, objetos chicos, shader simple). La primera se cortó: visor a 48 °C y 23 % de batería.

**Avance (2026-12-14, 2.ª tanda):** lo que pesa es el shader principal por píxel, no la geometría: con un shader simple en todo el Quest llega a 72. Medido (promedio de 3 lugares): MSAA 4x → 1x suma ~15 cuadros, el pase de contorno 7–8 (con el contorno en «No» se dibujaba igual: ahora se apaga el pase), el post-proceso ~5; sombras, luces extra, follaje y ocultar objetos chicos lejanos casi nada (~1). Cambios: MSAA del visor por nivel (Baja 1x, Media 2x, Alta 4x) y pase de contorno apagado cuando el grosor es 0. Medido antes de esos cambios: Baja + MSAA 1x = 72, Medio sin contorno + MSAA 1x = 66, Medio sin contorno + MSAA 2x = 57. **Falta** confirmar en el visor la build final y decidir con Tamara cuánto contorno/MSAA se sacrifica (un shader de píxel más liviano para el visor sería lo siguiente).

### KI-255
🟡 `arreglado en código 2026-12-25 (fisica31, PC2), falta probarlo con dos jugadores` — **Pegarle, tirarle cosas o agarrar a otro jugador no hacía nada, ni en VR ni en PC** (Tamara). Causas: (1) el golpe llegaba, pero `PlayerMovement` lo frenaba en 0,1 s: por cálculo, el manotazo más fuerte corría al otro 34 cm y un libro de 1 kg a 10 m/s, 0 (daba 0,14 m/s y lo que va a menos de 0,35 se para en el acto); (2) en VR se medía la muñeca y no el puño, así que casi nunca «entraba» al cuerpo; (3) lo tirado a quemarropa no avisaba (entraba a la cápsula todavía agarrado); (4) en PC no había golpe y agarrar del brazo no existía. Ahora: `KnockMath` + `PlayerMovement.Knock/Blown/Tow`, `NetContact.TryPunch`, `NetArmGrab` + `ArmReach`. Prueba: PC1_PENDIENTE, tanda FISICA31.

### KI-254
🟡 `abierto 2026-12-14 (red31)` — **Magenta en el editor con la plataforma en Android.** Una variante de `StylizedLit` da un error interno del compilador D3D11 (X8000, línea 300). En el visor se ve bien. Para renderizar el trailer, probar con la plataforma en PC o WebGL.

### KI-252
🟡 `investigado 2026-12-10 (torre24), sin cambio de código` — **Las sogas de los tutoriales de la torre «desaparecen de la nada».** Medido en Play: no las toca `FarFreeze` (solo congela `Rigidbody` de `Movable`; las sogas son mallas sin cuerpo ni LOD), nada las destruye y se quedan quietas con la torre activa (`Begin()`, jugador en la planta baja y en el piso 1, 8 s). Lo único que las apaga es `TutorialFloorGuide.Refresh`: cada soga `i` cae al cumplirse la estación `i` (por diseño) y **todas** caen si `TowerTutorial.IsActive` es falso (tutorial salteado, terminado o sin `Begin()`, como al arrancar con el tutorial ya visto). Sospechosas de caer «solas»: estaciones que se cumplen sin querer (el libro `basics` ya leído en una partida anterior cumple la 2; agarrar cualquiera de los objetos de la estación 1). Falta reproducirlo con Tamara para ver qué paso la dejó sin soga.

### KI-251
🟢 `arreglado 2026-12-10 (dibujar30), falta probarlo a mano en PC y VR` — **No se podía dibujar en muchas partes del terreno, en las mesas ni en el espejo; en el suelo el trazo se cortaba** (Tamara). Causas medidas con `HarnessDrawSurfaces` (menú *Run Draw Surfaces*, `Logs/harness-drawsurfaces.txt`): (1) solo se dibujaba en lo marcado a mano con `Inscribable` (piso, torre, plataforma, movibles): 75 de 1741 puntos del mapa estaban tapados por pinos, rocas, estructuras, puentes y barandas, 10 de 23 mesas (`WorkshopTable`, `CabinTable`, `LabTable`…) y el espejo no dejaban empezar un trazo; (2) en el suelo la calcomanía es un cuadro plano de 5 m: al llegar al borde (o en una cuesta, donde el rayo ya no toca el cuadro) el trazo dejaba de seguirse; 40 de 40 líneas de 12 m se cortaban, a 0,25–4,5 m; (3) el espejo es un botón (`MirrorWardrobe`, `IPressable`) y los botones tapan lo de atrás, y su caja de colisión queda detrás de la luna (la tinta habría quedado invisible). **Arreglo:** `Inscribable.FindFor` (cualquier sólido estático o cinemático fijo sin dueño usa la config del piso; la calcomanía se achica a la cara, `FitSize`), el punto del trazo es la superficie bajo el puntero proyectada al plano de la calcomanía (`GetUVFromWorldPosition`) y el trazo en curso sigue sobre la misma superficie aunque el rayo salga del cuadro (se apoya en el borde en vez de cortarse), el espejo deja dibujar (`PhysicalTool.IsBlockingButton`) con la tinta a 6 mm sobre el vidrio y adentro de sus bordes (`MirrorInkMath`, tests). **Después:** empezar un trazo 1469/1741 (los 272 restantes son puntos de monte donde el ojo simulado queda detrás de la loma; antes 1406), 23/23 mesas menos los escritorios del laboratorio (son lienzos propios) y la mesa de herramientas (la tapa la goma), espejo sí, líneas cortadas 15/40 (antes 40/40; las que quedan están en la montaña por oclusión del ojo simulado o por árboles). Chequeos `dibujar30` en el smoke. Pendiente: el trazo no pasa de una calcomanía a otra (un sello > 5 m se apoya en el borde); el ropero del espejo (apretar) y dibujar sobre él comparten el mismo collider.

### KI-247
🟢 `hecho 2026-12-10 (fisica30)` — **Física general del mundo (reporte de Tamara).** (1) *El viento afecta poco a todo menos al jugador*: el jugador pesa 1 kg y una caja de 5 kg con la fórmula de arrastre pura (`WindMath.Drag`) apenas superaba el roce. Ahora `MagicField.WindDrag` usa `WindMath.EffectiveMass` (masa^`WindMassExponent`=0,5 por encima de 1 kg): lo de 1 kg o menos queda igual. (2) *El viento no afecta al puente*: las tablas son cinemáticas; `RopeBridge` ahora lee el viento de costado (`MagicField.WindVelocityAt`) y hamaca el tablero hasta `BridgeSwayMath.MaxWindSway` (0,28 m, giro máx. 14°, con ráfagas). (3) *Cerca de la cascada el agua debe empujar*: `WaterCurrentMath` (camino pie de la cascada → desembocadura → punta del lago, 3,4 m/s al pie y 20 % al final) aplicada en `WaterVolume.FixedUpdate` a lo sumergido (jugador y objetos que flotan). (4) *El lago no reacciona al agua*: `WaterVolume` agita olas y anillos (propiedades del bloque, sin tocar el material), sube la malla hasta 16 cm mientras cae el chorro y arrastra lo que flota; en reposo cuesta cero. Chequeos: `HarnessPhysicsWorld` (smoke) y `PhysicsWorld30Tests`. Medido en Play (`HarnessPhysicsWorld.RunStandalone()` → `Logs/harness-physics30.txt`, caja sin gravedad en el chorro de la receta gust, 0,8 s, antes→después): 0,5 kg 6,90→6,91 m; 2 kg 4,83→5,36; 5 kg 3,31→4,42; 20 kg 1,32→2,92. Puente: viento de costado 9,1 m/s → vaivén 0,28 m (antes solo 0,014 m de fondo). Corriente: en 2 s el jugador avanza 1,3 m y una caja que flota 3,3 m. Lago: agitación 1,0, nivel +16 cm y vuelve a 0 en 4 s. Pendiente: probar a mano que el jugador cruza el puente con viento y `toy.windmill` (su torque sale del desplazamiento del rotor; no medido).

### tutoext30 (2026-12-10)
- 🟢 **Fase B medida:** ejercicios nuevos y laboratorio del lago en la orilla (2/2 en el harness). Pendiente menor: `HarnessTutorials` no repone las cajas entre ejercicios (`toy.wall` empuja la C y `toy.ring` falla si corre después).
- 🟢 **Arreglado:** hojita espejada y gruesa, tablita de pista tapada por el parante, fogata/aro/piedrita de los tutoriales externos (ver CHANGELOG).
- 🟡 **Abierto:** `toy.bridge` (0,01 m) y `toy.windmill` (el balde no sube) no reaccionan a la ráfaga ideal: dependen de la fuerza del viento (fisica30). `earth.crush` contra el murito y los ejercicios con papel parado «torpe» fallan en el harness porque el sello torpe compila como viento (pre-existente).
- 🟡 **Diseño:** un signo suelto (columna, dispersión) desvía el chorro 55° hacia el borde de arriba del papel; los demás ejercicios de un solo signo del Archivo/zonas tendrán el mismo problema si se ofrecen (`AimLift`).

### manos-pc (2026-12-10)
🟠 `hecho 2026-12-10 (manos-pc), falta probar a mano con mouse` — **Manos de PC «duras, como un png pegado en el HUD» y pluma mal agarrada** (Tamara). (1) Las manos y lo agarrado colgaban de la cámara: ahora cuelgan de un marco del cuerpo (`VrArmsRig.FollowPc`): siguen el giro con inercia (resorte de 0,09 s, tope 18°) y solo el 35 % de la inclinación de la mirada (tope 12° arriba, 28° abajo), así que mirando arriba no se ven y mirando abajo se ven más. Encima van el balanceo al caminar de siempre (también lo agarrado), respiración (~4 mm) y dedos que se relajan de a poco (`HandToolPoseMath`). (2) La pose de la pluma dejó de ser ángulos en código (`PenGripMath.PcDownDegrees/PcInwardDegrees` borrados): es data, `ToolGripPose` (`Data/Tools/Agarres/Pluma.asset`, asignado a `Lapiz` y `Pincel`): herramienta respecto de la palma, cierre de cada dedo y dónde va la muñeca en PC; la izquierda usa el espejo. Se ajusta con **SpellSimulator/Manos/Posar herramienta** (ver HARNESS). VR no cambia (`VrGripPose` solo suma `Drive`). Pendiente: con mouse real, ver si la inercia marea o se siente bien; el modelo de brazos FPS no tiene caras de atrás (desde afuera se ve hueco: normal en primera persona). Smoke: `PC: manos con el cuerpo`, `la pose de la pluma sale del asset`. Capturas `Docs/Capturas/manos-pc/`.

### KI-246
🟢 `hecho 2026-12-10 (buddy-escalera)`: **«Brushbuddy no puede bajar escaleras».** Causa medida en Play (`HarnessBuddyStairs`, rampa de la torre, él arriba y el jugador 2 m más abajo): se quedaba arriba con velocidad 0 y alternaba Follow/Airborne (bajó 0,18 de 1,99 m en 14 s, 23 s «en el aire»). La cápsula es horizontal (1 m) y no rota, así que en una pendiente apoya solo la punta de atrás y el vientre queda a más de 0,15 m del piso: el rayo de `GroundProbe` decía «en el aire», sin impulso (`wanted = flat`) y el cerebro lo pasaba a Airborne. Ahora `Brushbuddy.IsGrounded` también cuenta el contacto con una superficie caminable (`OnCollisionStay`, normal.y > 0,5, 0,12 s de gracia). Con el arreglo baja la rampa caminando y se detiene a ~1,2 m del jugador. Chequeo nuevo en el smoke («Brushbuddy baja la escalera de la torre»).

### KI-243
🟢 `hecho 2026-12-10 (tanda29, smoke29)`: fallas viejas del `HarnessPlaySmoke`, medidas una por una. **Del juego:** `UISetup.EnsurePanelSettings` volvía `SpellPanelSettings.match` a 0,5 (barras25 lo había dejado en 1); `LabSealBenchMath.ResetVars` dejaba el atajo del papel en «Personalizada» al restablecer X/distancia/giro/altura/inclinación (lab25, + test EditMode); la pluma de `TutStation_toy_chute` quedaba sobre la rampa del juguete a 2,7 m del lienzo (`MapTutorialStations` prueba otros lugares, ahora a 18,7 m de x, sin tocar los bolos). **De la prueba:** linterna de Coco (el farol son 2 submallas, 954 tris, el umbral de 1000 era de antes de luz24); cartel `Note_Tutorial_Refill` va en postes por diseño (pisos24); cabeza del avatar en PC se compara con `VrHeadHeight.StandEye` y no con la cámara (altura25b); papel del piso 2 se desprende de `TutorialProps` al agarrarlo (se cuenta por nombre); cuerdas del piso 1 bajan fuera del tutorial (el smoke lo arma con `Begin()`); ejercicios 5+7=12 (no 9); VR vista de frente y plumas26 tomaban copias de `HarnessNearGrab` (escena aparte que se descarga después).

### KI-244
🟢 `hecho 2026-12-10 (puente30)`: **puente25, el jugador no cruzaba el puente del arroyo.** Causa medida en Play: `RopeBridge.Build` hacía `AddComponent<BoxCollider>()` sobre una tabla que ya tenía la malla, y Unity ajusta el collider nuevo a la malla (que incluye los parantes de la baranda): el centro del tablero sólido quedaba 0,42 m arriba, a la altura de la rodilla, y frenaba al jugador contra la tabla 0 (a 0,3 m del anclaje A, por el radio de 0,3 m de la cápsula). Ahora `deck.center = Vector3.zero`. El smoke ya no falla en `puente25`.

### KI-245
🟢 `hecho 2026-12-10 (bolos30)`: **KI-203 bolos con la roca del sello.** La pelota (tierra + Orbe, 255 kg) llega al pie de la rampa a ~1,8 m/s y un muro le quitaba toda la energía (con el ángulo que fuera, y las estacas de `SpawnRocks` también le estorbaban en el carril), así que nunca llegaba a los B. Tamara eligió simplificar el ejercicio 2: sin muro ni rebote, los bolos B van en línea recta detrás de los A (`MapToys.PinsBApex`), sin atril propio; el smoke usa la roca real y da A 6/6 y B 3/6.

### KI-240
🟢 `hecho 2026-12-10 (tanda28, PC1)`: en una sala `DisplayStock.Spawn` volvía sin llenar ningún hueco (8869382e: «en red no se saca nada»), así que la tienda quedaba vacía para todos. Ahora llena los huecos también en una sala, con piezas locales a cada jugador. En modo Libre el smoke da 22/22. Lo de abajo es el análisis de mapa28: — **«En la tienda de PLUMAS desaparecieron todas las que había».** Por lectura no se encontró la causa: la escena commiteada tiene la plantilla `PenTemplate` (malla `ToolPen`, activa=0, `PhysicalTool`), los 5 `Cup*` con su `DisplayStock` apuntando a ella y sus huecos; `DisplayStock`, `CanvasRestocker` y `MapRestocker` no cambiaron desde plumas26/optim27a, y `PenRests` (plumas26) clona la pluma de la mesa sin tocar la plantilla. Las plumas de los lapiceros se clonan en Play (`DisplayStock.Spawn`), así que no hay nada en la escena que se pueda ver vacío: hay que mirar en Play. El smoke trae el chequeo «mapa28: la tienda de plumas tiene una pluma en cada hueco de los lapiceros (n/m; …sala …)»: si falla, el texto dice cuántos huecos quedaron vacíos y si `NetSession.InRoom` estaba activo (`Spawn` no hace nada en una sala).

### KI-241
🟢 `hecho 2026-12-10 (mapa28)` — **Pizarra de hechizos recientes del laboratorio.** No es una regresión de un commit: la «pizarra de resultados» (`LabResultsBoard`, últimos 5 lanzamientos) estaba en `LABORATORIO_V7_PLAN` pero nunca llegó a existir como código (`git log -S` solo la encuentra en el plan; la pizarra «Mediciones» de v5 se sacó a propósito en v6 y la banda de resultado en 12b40e6a). Ahora existe: `Scripts/Lab/LabResultsBoard.cs` + `MapLab.ResultsBoard` (a −72°, 2,4 m del banco, de pie, mirando al jugador).

### KI-242
🟢 `hecho 2026-12-10 (mapa28)` — **`MapLayout` guardaba overrides falsos de `Label`.** Los textos de carteles («Label», «LabelBack») los corrige un paso posterior al snapshot de la línea base (x 0,185 en la base, 0 en la escena), así que cada Build veía «54 objetos distintos» y guardaba 8 overrides con z −0,019. Ahora `MapLayout.Tracked` no rastrea los `TMP_Text` llamados `Label*` y `ApplyAndRecord` ignora overrides viejos con ese camino.

### KI-239
🟢 `hecho 2026-12-09 (trailer)` — **Cuerpos remotos que giran y se encorvan:** sin pose de cuerpo (`BodyPose.Valid` falso), `RemoteAvatarPose.Tick` giraba la columna a partir de su rotación del cuadro anterior; el giro y el cabeceo se acumulaban y el cuerpo terminaba dando vueltas sobre su eje y doblado. Se vio en los actores del trailer; también le pasaba a un remoto online sin pose de cuerpo. Ahora la columna vuelve a su reposo cada cuadro, como el pecho. Falta mirarlo con dos equipos (lo toca también KI-237).

### KI-238
🟠 `aviso hecho 2026-12-10 (docs29), sin compilar ni probar con dos equipos` — **Builds del mismo commit:** el aviso de versión ya existe: `NetLinkMath.ProtocolVersion` (subir a mano al cambiar `NetworkVariable`, RPC o structs; está en 2) viaja en el `ConnectionData` (con `Application.version`); el anfitrión rechaza en `ConnectionApproval` y el cliente ve «La sala usa otra versión del juego (anfitrión vX, vos vY). Actualicen los dos a la misma build.»; las salas llevan la propiedad pública `proto` y el buscador marca «otra versión» y no deja unirse (una sala sin esa propiedad, de una build vieja, también). Falta: probarlo con dos builds de versión distinta, y **subir `ProtocolVersion` a 3 en la próxima tanda que toque la red** (opt-faseB-red2 ya la subió a 2). Una build vieja sin el saludo no puede ver el aviso: igual se corta. Original: `NetPlayer` cambió sus `NetworkVariable` (saca `headPos`, `headRot`, `mainHandPos` y `secondaryHandPos`; agrega `headPose`). Una build con opt-faseB-red2 y una sin él no pueden jugar juntas: Netcode falla al conectar. PC, Quest (APK), WebGL y `Builds/Bot` tienen que salir del mismo commit; rearmar el de bots antes de `HarnessBots`.

### KI-237
🟠 `hecho 2026-12-09 (PC2, opt-faseB-red2), falta probar con dos equipos y en el Quest` — Búfer de interpolación de remotos (`PoseBufferMath`, 100 ms) sin probar con dos equipos: fluidez, arranque tras 5 s quieto, una sola mano seguida, latencia simulada con jitter y que el manotazo siga empujando igual.

### KI-236
🟠 `hecho 2026-12-09 (PC2, opt-faseB-red), falta probar con dos equipos y en el Quest` — LOD de jugadores remotos (`RemoteLodMath`, `NetPlayer.UpdateLod`): sin probar con dos equipos ni en el Quest. Chequeos: sombra que se va a 14 m sin parpadear, dedos quietos a más de 32 m, remoto fuera de vista que vuelve en su pose actual, reflejo del espejo con un remoto cercano a la espalda, cambio de ropa lejos. Si el pielado de 1 hueso marca codos y rodillas, subir `Far` a 2 en `RemoteLodMath.Quality`.

### KI-235
🟢 `resuelto 2026-12-09 (PC1), falta verlo en el Quest` — «Mesa invisible» y dibujar en el aire en la torre. Al dibujar sobre un mueble queda
una calcomanía de tinta (`InscribedDecal`) con collider sólido; si el mueble se rompía (la mesa de trabajo cambia su collider por piezas) o se
movía siendo cinemático, la calcomanía quedaba flotando: invisible si estaba vacía, frenaba al jugador y se podía dibujar en ella. Ahora el
collider es trigger (el rayo de dibujo lo ve, el cuerpo lo atraviesa), sigue siempre a su superficie y se borra si el collider se apaga.
### KI-234
✅ `cerrado 2026-12-09 (PC2, puente25)` — Puente del arroyo: ya no hay juntas que se corten al armarse. Las tablas son cinemáticas sobre una curva calculada (`BridgeSwayMath`), el tablero quedó arriba de la barranca (≥ 0,8 m sobre el agua con el jugador encima) y se camina normal. Era: «falta la causa de fondo del corte de juntas al armarse en el build».

### KI-232
🟢 `abierto 2026-12-08 (PC2, cueva-tierra18)` — El polvo al pegar de las rocas de tierra sale solo en el anfitrión: las copias de red son cinemáticas y no chocan. Si hace falta, se puede mandar por `NetEffectsSync`.

### KI-233
🟢 `abierto 2026-12-08 (PC2, cueva-tierra18)` — El piso de la cueva se ve con relieve, pero su collider sigue plano (diferencia de hasta 6 cm en el medio y 16 cm junto a las paredes).

### KI-230
🟢 `abierto 2026-12-08 (PC2, torre17)` — Las hojas de ambiente (`AmbientLeaves`) pueden cruzar otras estructuras (cabañas, Archivo) porque son partículas sin colisión. Solo se cortaron cerca de la torre.

### KI-231
🟢 `abierto 2026-12-08 (PC2, torre17)` — Las jardineras de las cabañas (piedras-flores14) tienen cabezas de flor de Lucio, pero no se revisó si su follaje sigue siendo de láminas de color.

### KI-227
🟢 `resuelto 2026-12-09 (PC1), falta verlo en el Quest` — Triángulos amarillos («coronas», pasto o faroles con borde dorado) que aparecían a veces en VR.
Era el resplandor del tutorial copiando la malla combinada del static batching (solo Android). Las cáscaras de contorno saltean
`isPartOfStaticBatch` y la diana y el soporte del caballete salen del batching.

### KI-228
🟢 `resuelto 2026-12-09 (PC1), falta verlo en el Quest` — Ventanas negras en el último piso de la torre: las altas del norte daban
contra el voladizo de la terraza. Se quitaron en ese piso.

### KI-229
🟢 `abierto 2026-12-08 (PC2, opt-mapa)` — Read/Write se apaga por lista blanca (`MeshReadability.ReasonFor`). Si un sistema nuevo lee mallas de la escena en runtime, hay que sumarlo ahí; en la build se nota con «Not allowed to access … on mesh».

### KI-225
🟢 `cerrado 2026-12-08 (PC2, revision-pc1), falta la captura en la PC1` — Manchas grises «hundidas» en la pradera (15..40, 24..35). Eran la roca pintada (azul) de `tex_ground_splat_02` con la piedra gris y sin pasto 3D. En el valle ahora tienen el borde ondulado, islas de pasto y piedra marrón; el pasto 3D (`GroundSplat`) sigue las mismas cuentas.

### KI-226
🟢 `cerrado 2026-12-08 (PC2, revision-pc1), falta verlo en el Quest` — Desde la terraza las flores del pasto lejanas se veían como coronas amarillas grandes (mips chicos del atlas con recorte de alfa). Las flores se borran de 24 a 34 m (`_FarFade`, solo el material de flores).

### Sombras al girar la vista (prueba del 8/12)

🟠 **Pendiente de comprobar en WebGL y Quest.** StylizedLit muestreaba el mapa de sombras sin el fundido por distancia de URP y omitía la selección del ojo en el fragmento. Ahora usa el fundido y las coordenadas de sombra de pantalla cuando corresponde. Las laderas lejanas pasan gradualmente a iluminación difusa entre 55 y 110 m. Falta girar mirando el mismo borde de sombra desde un punto fijo en las tres plataformas y medir el postproceso en el Quest 3. [Comparación para PC1](handoff_pc1/REPARTO_PRUEBA_2026-12-08b.md#entrega-de-damián-a-pc1-y-pc2).

### KI-222
🟢 `cerrado 2026-12-08 (PC2, piedras-flores14), mapa regenerado el 2026-12-09 en la PC1; falta verlo en el visor` — Las piedras se veían muy brillantes (rim recortado y textura gris clara; `StylizedLit` no tiene specular). Ahora la misma textura con normales va teñida de marrón (`_RockTint`), con rim bajo y bandas suaves, y las rocas sueltas tienen 128 caras con normales suaves.

### KI-223
🟢 `cerrado 2026-12-08 (PC2, piedras-flores14), mapa regenerado el 2026-12-09 en la PC1; falta verlo en el visor` — Las flores nuevas (`StylizedFoliage`) no se quemaban con el pasto: no leían el mapa de quemado de `GrassFire`. Con `_GroundBurn = 1` (solo el material de flores) se tuestan y se consumen donde se quemó el pasto.

### KI-224
🟢 `cerrado 2026-12-08 (PC2, piedras-flores14), mapa regenerado el 2026-12-09 en la PC1; falta verlo en el visor` — Macetas y macetones de la torre y jardineras de las cabañas tenían flores viejas (conitos y cubitos). Ahora son sprites de Lucio (`FlowerSprites`).

### KI-220
🟢 `cerrado 2026-12-08 (PC2, follaje-todos), mapa regenerado el 2026-12-09 en la PC1; falta medir en el Quest` — Los árboles CC0 Lite y los pinos (también los de la ladera) seguían con la copa low-poly. Ahora llevan tarjetas de Lucio (`FoliageAllTrees`): el CC0 con racimos sacados de su copa, el pino por pisos siguiendo su falda, y la ladera combinada en 4 piezas. Reaccionan con el `FoliageBurn` de siempre (menos la ladera, fuera del área jugable).

### KI-218
🟢 `cerrado 2026-12-08 (PC2, suavizado13), mapa regenerado el 2026-12-09 en la PC1; falta verlo en el visor` — Piedras, peñascos, menhires y rocas de la cueva y el santuario se veían muy facetados. `MapBuilder.SaveMesh` suaviza las normales con un ángulo de corte por tipo (`Editor/Map/MeshSmoothing.Rules`): las aristas de más de ese ángulo siguen marcadas y el contorno de tinta no cambia.

### KI-219
🟢 `cerrado 2026-12-08 (PC2, suavizado13), mapa regenerado el 2026-12-09 en la PC1; falta verlo en el visor` — El pasto se apoyaba en la curva `ValleyShape.Height` y no en los triángulos de 2,5 m del terreno: flotaba en las lomas y la barranca del lago. Ahora usa `MapBuilder.Surface` (`TerrainSurface`).

### KI-221
🟢 `abierto (límites de multiplayer4, 2026-12-08)` — **Lo que la red todavía no cubre:**
- Marcar el portal dibujando en la **placa** desde un cliente no abre (la placa se evalúa solo en el anfitrión); los anillos sí andan.
- Los anillos no se ven girar en vivo en las otras máquinas: saltan al código cuando se abre la ruta.
- ~~No hay manotazo en PC~~ (fisica31, 2026-12-25: clic mirando a otro de cerca; ver KI-255).
- El raleo de las copas por viento (follaje-reacciona) solo se ve en el anfitrión; el fuego y el agua sí los ven todos.

### KI-217
🟢 `arreglado 2026-12-08 (PC2, webgl-marcos), hubo builds WebGL después (tandas 26-28, 964bf195); falta la captura en el navegador` — En WebGL (y en el visor) las rejas de luz de la barrera del tutorial, sobre las almenas de la terraza, se veían violeta saturado y plano: su color de vértice es HDR (1,5; 0,7; 2,6) y sin HDR ni post-proceso no hay tonemapping que lo baje. `Rendering/LdrGlow` pone `_GlowLdr` por cámara y `StylizedLit` comprime solo los brillos (1 − e^−x) cuando la cámara no hace tonemapping. De paso, `DetailSample` (rama móvil) con una sola salida: se va el aviso «potentially uninitialized variable» de GLES.

### KI-216
🟠 `casi todo cerrado; smoke del 2026-12-10 11:25: siguen fallando KI-203 bolos (3 chequeos) y torre 2 piso 2 (papeles 0/1); vidrio, molino, tabla `ChallengePrimitives` y MapLayout/MapBaseline OK (línea base commiteada en 4d69aad7)` — **Fallos al integrar las tandas 5, 6 y 7 (PC1, 2026-12-08, `bacef0ef` + mapa regenerado).** Play smoke: torre 2 piso 2; KI-203 bolos (voltea 3/6, los B se mueven; con el sello de verdad también falla); KI-204 molino (sube el balde pero el reinicio no lo baja); vidrio de la terraza (el que cae pierde vida: 100→87). EditMode (1353/1355): `AmbientFloatMathTests.Step_IgualConCuadrosLargos_YConTope` (ya avisado) y `LearnedSealPlanTests.EveryOfferedChallenge_KeepsItsPlan` (`rune.paper` sin sumar a la tabla).
- **`LearnedSealPlanTests` (arreglado en PC2, 15f9fcc8):** la tabla `ChallengePrimitives` suma `rune.paper` y los 6 `toy.*`.
- **Vidrio de la terraza (arreglado en PC2, sin probar en la PC1):** `PlayerVitality` reescribía `Health.Invulnerable` cada 0,25 s y borraba la protección de la caída; ahora `ImpactBreakable` usa una protección apilable aparte (`Health.AddShield`/`RemoveShield`). Test `HealthShieldTests`.
- **Torre 2, piso 2 (arreglado en PC2, sin probar en la PC1):** el chequeo contaba todos los `StartsFloating` de la escena (los 3 papeles del Archivo también flotan desde Ambiente 6: 7 en vez de 4); ahora cuenta solo los hijos de `TutorialProps`.
- **KI-203 bolos (arreglado en PC2, necesita regenerar el mapa y Build):** el murito de crush (`Tut_Earth_CrushWall`) pisaba los bolos A y la línea de la roca; pasa a (2,7; 3,4) con su atril. Test `BowlingLaneClearTests`.
- **KI-204 molino (arreglado en PC2, sin probar en la PC1):** `Windmill.Stop` dejaba el rotor corrido sobre su eje y volvía a girar después del reinicio; ahora lo frena y lo devuelve a su reposo, y baja el balde en el momento.
- **`MapLayout` y los overrides falsos (arreglado en PC2, falta el primer Build de la PC1):** la línea base pasa a `Assets/_Project/Data/MapBaseline.json`, versionada con la escena; más de 40 cambios no se guardan como ajustes (`MapLayout.MaxManualEdits`). La PC1 hace un Build, que escribe la línea base, y la commitea junto con `Pradera.unity`.

**Ojo con `MapLayout` (hasta que la PC1 haga el primer Build con la tanda 9) al regenerar en una PC que no hizo el último Build:** compara la escena contra `Logs/MapBaseline.json` (local) y toma como ajuste manual todo lo que movió la otra PC (199 entradas falsas esta vez). Antes de `MapBuilder.Build()` hay que apartar esa línea base.

### KI-214
🟢 `cerrado 2026-12-10 (docs29): en la corrida de `Logs/harness-playsmoke.txt` del 2026-12-10 11:25 ninguno de estos 7 figura entre los FAIL (barquitos, aro, molino, farol, laboratorio v2 21/21 y perilla pasan)` — **El Play smoke falla 7 chequeos en `3dd01bd6` (PC1, 2026-12-08, dos corridas iguales).** Barquitos (`altura -1,37, corrido 2,9 m`); KI-204 aro (`pasadas 0`); KI-204 molino (`balde 0,00 m`); KI-205 farol de la torre no vuelve a colgar; laboratorio v6 (14 controles a la izquierda y 13 a la derecha); laboratorio v2 (21/21 controles enlazados); perilla con la muñeca (no hay perilla activa con pieza móvil). Los 3 del laboratorio pueden ser chequeos viejos frente al laboratorio v7: sin investigar.

### KI-215
🟢 `arreglado 2026-12-08 (PC2, fisica-suelo2)` — El pasto en mechones podía quedar flotando sobre un cráter del suelo blando (`SoftGround`). Arreglado: el shader del pasto lee el corrimiento del suelo (`_SoftGroundTex`); los mechones siguen la forma del suelo y donde quedó tierra se entierran.

### KI-212
🟢 `arreglado 2026-12-07 (PC2, verbos tanda 1), falta probar en red` — **Los efectos de los signos no llegaban por red ni a la fusión.**
`SpellIRCodec` manda el plan sin `Crush`, `Billow`, `Collection`, `Repetition`, `Weave`, `Directed`, `Cool`, `Empower`, `Entwine`,
`Target`, `Gather` ni `Orb`, y `SpellFusion.MergePlan` tampoco los copiaba: en un cliente (o en un hechizo fusionado) un sello con
crush no rompía ni se veía. Ahora `PlanResolver.ResolveVerbs` los rearma desde las lecturas de los signos, que sí viajan, al
decodificar y al fusionar. Tests: `SpellIRCodecTests.RoundTrip_RebuildsSignEffectsFromTheReadings`, `SpellFusionTests.Merge_KeepsTheSignEffectsOfBothSeals`.

### KI-213
🟢 `abierto (deuda), barquitos arreglados 2026-12-08 (PC2, fisica-t3fix)` — `WaterVolume` usa un solo collider por cuerpo (el último que entró) para la flotación: un cuerpo con varios colliders puede flotar sobre el equivocado. Barquitos: arreglado dejando un collider (`MapBoats` solo el casco; `BoatKeel` apaga los colliders altos).

### KI-206
🟢 `arreglado 2026-12-07 (PC2, ARTE-MAPA, 056dd726)` — **Más baldosas que brillen al pisarlas** (Tamara). `MapWhaTiles` agrega tramos desde la puerta de la torre al Nexo y del Nexo hacia el Archivo, un arco frente a la torre y las entradas de las 9 zonas: 108 baldosas en un solo `WhaTilePath`, sin encimarse (0,55 m) ni quedar tapadas. Chequeo de smoke de las baldosas WHA (trigger, contorno y `TileAt`).

### KI-191
🟠 `abierto, casi todo arreglado 2026-12-07 (PC2, ARTE-MAPA, 056dd726)` — **Faltan MUCHOS modelos reworkeados en el Quest** (Tamara). No era un problema del Quest: no hay LOD, culling ni `IsVR` que apague props. ~70 FBX reworkeados no estaban enchufados a ningún constructor y el mapa seguía con cajas por código, en PC igual. Enchufados: mesas, sillas, estantes y props movibles (`TowerBuilder.Table/Chair/Shelf`, `MovablesSetup.Prop`), y el kit de escritura (`ToolModels`), cuadernos y bastidores (`CanvasDesigns.Dress`) y la canasta del Archivo. Si falta un FBX, queda la malla de antes y `MapBuilder.Build()` lo avisa con «[Muebles] sin FBX …» (en la tanda arte-mapa2 entra `SM_Mesa_130x55`, la mesa de escritura del Archivo). Quedan: atriles y caballetes (KI-198), el laboratorio, los árboles (Tamara elige entre la comparación de `Docs/Capturas/arte_mapa/arboles_*`) y las piezas de la escalera (se ve bien por código). `WHA_Tile_C` queda afuera a pedido de Tamara. **2026-12-07 (PC2, modelos4):** entran los atriles de zona, el gigante y el del lago (`CanvasDesigns.Easel`), la mesa de dibujo y las 3 cajas y baúles de la biblioteca de la torre, que no aparecían (`TowerProps.Crate` clonaba `Crate_0`, que ya no existe), los dos caballetes de la torre con `SM_Caballete_Torre` (el papel de la tierra sigue a 1,30 m) y los easter eggs de WHA en la Cabaña del norte. Con esto no queda ningún FBX reworkeado sin usar, salvo el laboratorio (laboratorio-rework) y los descartados.

### KI-195
🟢 `arreglado 2026-12-07 (PC2, ARTE-MAPA, 056dd726)` — **Las baldosas WHA brillan muy amarillas** (Tamara). `GlowTile` multiplicaba el color por (2,2; 1,5; 0,7) y la piedra quedaba naranja saturada. Ahora es (1,4; 1,34; 1,1), un amarillo clarito que deja ver la textura; entra en 0,35 s (antes 0,15) y se apaga en 2,5 s. El tinte dejó de ser `[SerializeField]` para que el valor viejo guardado en `Pradera.unity` no gane. Brillo de verdad (emisión) pediría una propiedad nueva en `StylizedLit`.

### KI-187
🟢 `hecho (verificado en builds posteriores: mapa regenerado el 2026-12-07 ddb2c472 y el 2026-12-09; falta ver en el visor que no queden caras parpadeando)` — **Clipping y texturas bugueadas** (Tamara). Escalones de los portales (`MapStructures.BuildPortal`): cajas encimadas con caras compartidas de dos colores; ahora cada escalón ocupa solo su huella. Barandas de la torre (`MapTutorial.Rails`): la del tutorial (r 4,10) se cruzaba con la torneada de la escalera (r 4,06) en la boca de cada piso, y los postes se dibujaban dos veces con la tapa coplanar al pasamanos. El «cubo gris» de la planta baja es el contrapeso del tutorial de la puerta (`DoorLatch_Weight`): pasa a ser una pesa de hierro con aro de latón (mismo collider); la traba de piedra de al lado tenía dos tapas coplanares y ahora la de arriba asoma 6 cm.

### KI-204
🟢 `hecho 2026-12-07 (PC2, FÍSICA), falta probar en el visor` — **Revisar la zona de aire** (Tamara). El aro cuenta las pasadas (cuentas y destello) y hay un molino que el viento hace girar y sube un balde con una soga. Sin premios (pedido de Tamara). Hecho (fisica9): el viento no llegaba a nada del campo de aire (el chorro mide 0,2-0,4 m de radio y los juguetes estaban a 1,6-6,6 m y a 2-3,3 m de alto). `WindCatcher` le da a cada juguete un alcance generoso, fuerza en sus velas y una brisa con ráfagas; jardín de viento con muñecos de resorte, molinetes, carillón, péndulo con cadena, aro colgante, banderín articulado, puerta con resorte y piedras para tirar.

### KI-210
🟠 `hecho (Build hecho: mapa regenerado el 2026-12-09), falta probar en el visor` — **En VR, en la planta baja de la torre a veces se mete adentro de la pared** (Tamara, build de PC1). Causas: el muro choca con un `MeshCollider` de cáscara (un triángulo de espesor), y si algo mete la cápsula hasta la mitad el depenetrado la puede sacar del otro lado; y la cabeza real (roomscale) no tiene collider y entra en la pared al caminar de verdad. Arreglo: `TowerBuilder.WallSolids` suma una caja del espesor del muro por segmento y tramo sin hueco (respeta puerta y ventanas; `Breakable` las apaga al romper el muro); `PlayerSpawn.KeepHeadOutOfWalls` lanza una esfera del cuerpo a la cabeza y, si choca algo fijo, corre el rig para que la cabeza quede de este lado (el cuerpo no se mueve; `VrRigMath.HeadPullBack`). El giro ya no mueve la cápsula (KI-189). Tests `TowerWallSolidTests` y `HeadPullBack_OnlyWhenAWallIsBetweenBodyAndHead`; smoke: muro macizo en la planta baja y cabeza frenada por una pared de prueba.

### KI-211
🟢 `cerrado 2026-12-10 (docs29): puente colgante, fogata y «ambiente vivo» pasan en la corrida de `Logs/harness-playsmoke.txt` del 2026-12-10 11:25` — **El Play smoke falla 3 chequeos en `c8d8a002` (PC1, 2026-12-07, dos corridas iguales).** (1) Ambiente vivo: `Pollen sin FloatVisual`. (2) KI-205: el puente colgante no se corta con 400 kg (`cortes 0`). (3) KI-203: la fogata no prende con calor ni levanta el farolito (`prendio False, sube False`). Sin investigar si falla el juego o el chequeo.

### KI-186
🔴 `arreglado 2026-12-07, falta probar en el visor` (PC2, MANOS) — **Muñecas rotas en VR y brazos «chiquitos»:** la mano giraba desde la muñeca en vez de girar el brazo, y costaba acercarse. Causa medida: el rig (`FPS_Arms_VR`) no tiene hueso de giro del antebrazo, así que todo el giro de la palma lo hacía la muñeca y la piel se retorcía; además el brazo mide 0,51 m de hombro a muñeca y se estiraba para llegar a la mano real. **Arreglo (Tamara eligió A):** manitos flotantes solo en VR (`VrFloatingHands`): malla sin el brazo, el borde del corte se mueve con la mano, y un puño de manga lo tapa. En PC siguen los brazos. Lo de empujar los lienzos al acercarse es KI-193 (agarre). 2026-12-08: manga con forma y color de la túnica (manos9b: se abre hacia el codo, con boca; ya no es un cilindro azul), falta probar en el visor.

### KI-209
🟠 `arreglado 2026-12-07 (PC2, info), falta probar en la tanda` — **En el grimorio, los símbolos se dibujan a velocidades distintas y algunos salen deformados** (Tamara). Causa: cada glifo duraba lo mismo (2,5 s), así que uno largo (Viento bajo los pies, 1,4 m de trazo) iba casi 6 veces más rápido que uno corto (Aplastar, 0,24 m); además el suavizado de 3 puntos les comía las esquinas a los glifos de pocos puntos (Cristal, Aeroforma, Atracción, Mira fija…). Ahora la pluma va a velocidad fija (`GrimoireStrokeMath.DrawMetersPerSecond` 0,3 m/s) y solo se suavizan los trazos densos (`MinPointsToSmooth` 24). Tests: `GrimoireStrokeMathTests`.

### KI-188
🟠 `arreglado 2026-12-07 (PC2, ALTURA), falta probar en el visor` — **En VR hay saltitos bruscos al cambiar de terreno o subir escalones.** Causa: la vista seguía al cuerpo cuadro a cuadro, y al subir un escalón el cuerpo subía a velocidad fija (2,2 m/s) y al llegar seguía de largo unos centímetros (un saltito). Arreglo: la vista sigue la altura del cuerpo suavizada (`VrHeadHeight.SmoothBodyY`: alcanza en ~0,25 s, nunca queda a más de 35 cm, y un teletransporte de más de 1,2 m se copia sin suavizar); la subida del escalón frena al acercarse a la cima y no deja empuje arriba (`VrHeadHeight.StepClimbSpeed`). Solo VR. Tests EditMode `SmoothBodyY_SoftensSteps_ButNeverLagsFarOrOnTeleports` y `StepClimb_ArrivesWithoutOvershoot`.

### KI-189
🟠 `arreglado 2026-12-07 (PC2, ALTURA), falta probar en el visor` — **Al girar con la palanca en VR el personaje a veces salta hacia arriba o se corre unos centímetros, y girando varias veces mientras se camina se atraviesan paredes** (Tamara; los pasos de 45° están bien). Causa: el giro movía la cápsula alrededor de la cabeza sin chequear colisiones (con la cabeza lejos del cuerpo, hasta ~1,6 m de lado) y después la re-apoyaba con un SphereCast que la subía si quedaba dentro de una pendiente. Arreglo (opción a de Tamara: el cuerpo nunca se mueve al girar): el jugador gira sobre su propio pivote y el rig del visor (XR Origin) se corre en el plano para que la cabeza quede donde estaba (`VrRigMath.TurnInPlaceRigShift`, `PlayerLook.TurnInPlace`); se quitó el re-apoyo. Test EditMode `TurnInPlace_KeepsTheHead_AndNeverMovesTheBody`; smoke: cuatro giros de 45° con la cabeza a 80 cm del cuerpo no mueven la cápsula ni la cabeza (< 2 cm).

### KI-190
🟠 `arreglado 2026-12-07 (PC2, ALTURA), falta probar en el visor` — **Al aparecer en VR a veces se aparece CAYENDO al lado de la torre** (Tamara). No se encontró una sola causa leyendo el código (KI-168, arreglado en d0856370, era la principal), así que se cubren las carreras posibles: (1) en el visor el recentrado no siempre avisa con `trackingOriginUpdated`: un salto de la pose local del visor de más de 25 cm en un cuadro se trata como recentrado y se corre el rig para que la cabeza no se mueva (`VrRigMath.IsTrackingJump`); (2) los primeros 4 s del tutorial se vigila la terraza: si los pies quedan más de 1 m bajo el piso, el jugador se cayó del balcón, se lo vuelve a poner una vez y queda en el log una advertencia «[Spawn] KI-190» con cuerpo, velocidad, cabeza y punto (`SpawnRules.FellFromSpawn`). Además, en VR «Jugar» pregunta SIEMPRE por el tutorial antes de ubicar al jugador (`MainMenu.EnterSandbox`: el botón de menú o el gesto entraban directo y, con el tutorial ya visto, se aparecía en el nexo). Tests EditMode `FellFromSpawn_OnlyWhenFeetDropWellBelowTheTerraceFloor` y `TrackingJump_IsARecenter_NotARealHeadMove`. Si vuelve a pasar: mandar el log con la línea «[Spawn] KI-190».

### KI-192
🟠 `arreglado 2026-12-07 (PC2, ALTURA)` — **El salto es bajo** (Tamara). Antes, impulso 5 con gravedad -15 → ≈ 0,83 m. Decisión de Tamara: ~1,0 m (+20 %). `PlayerMovement.JumpHeight = 1` (constante, no campo serializado: el prefab guardaba el impulso viejo) y la velocidad sale de `JumpSpeed(altura, gravedad)`. Vale para PC y VR. Test EditMode `Jump_ReachesOneMeter_TwentyPercentHigherThanBefore`. Anotado en [GAME_DESIGN](GAME_DESIGN.md).

### KI-194
🟢 `hecho (verificado en builds posteriores: mapa regenerado el 2026-12-09, fa843e85 y siguientes; falta probar en el visor)` — **El techo de la torre no tiene colisiones**: hechizos, objetos y el jugador lo atravesaban. El constructor le pone un `MeshCollider` con la malla del techo (`TowerBuilder.BuildRoof`). Chequeo de smoke «techo de la torre con colision (KI-194)», que falla hasta el próximo `MapBuilder.Build()`.

### KI-208
🟠 `arreglado 2026-12-07 (PC2, info), falta probar en la tanda` — **A los libros les faltan símbolos** (Tamara). Revisados los 15 libros: los de glifos ya dibujaban cada glifo (los 27 del diccionario están en algún libro o son iniciales), pero las páginas de los 6 libros de hechizos y de los 2 de caminos eran solo texto. Ahora cada hechizo muestra su sello completo (mismos trazos que el grimorio, `SpellStrokeBuilder`) y cada camino el sello del portal (sigilo al centro y signos repartidos, `BookSealMath`), en el lector y en el libro 3D de VR. Los nombres de 7 glifos ganan sus tildes (Dispersión, Levitación, Atracción, Región, Recolección, Repetición, Frío). Tests: `BookSealMathTests`.

### KI-202
🟢 `hecho (verificado en builds posteriores: mapa regenerado el 2026-12-07 ddb2c472 y el 2026-12-09)` — **El campo de fuego está muy cerca del Archivo: el viento o el fuego pueden llegar a los papeles** (Tamara). Los blancos del campo están del lado del Archivo, que quedaba a 18,4 m de su centro. Arreglo: el campo pasa de (-18, -50) a (-22,5, -47,5), 22,6 m del Archivo, en el mismo rumbo. Más lejos no entra: el test `ElementFields_AreFlatAndDoNotOverlapOtherSites` pide que el campo quede dentro de los 63 m. La calle del bazar arranca en el borde nuevo (`ValleyShape.Paths`), y se actualizaron el estandarte (`MapBeacons`), `WorldZones.json` y los tests `StructureSitesPinTests` y `ValleyShapeTests`. Necesita Build.

### KI-201
🟢 `hecho (verificado en builds posteriores: mapa regenerado el 2026-12-07 ddb2c472 y el 2026-12-09)` — **Los tutoriales del Archivo más cercanos a la tienda quedan amontonados en la salida sur al bazar** (Tamara). Los nichos de movimiento (245°) y de forma (296°) rodeaban el pasillo sur y el poste de flechas. Arreglo (plano `Logs/ki201/plano_archivo.svg`, aprobado por Tamara con un ajuste): los nichos pasan al norte de la rotonda, movimiento a 50° y forma a 115°. Del plano se cambiaron los dos ángulos entre sí, porque la forma a 30° tapaba el paso del camino del viento (18-32°). El cartel de movimiento va a 63,5°, porque a 50° chocaba con la estantería noreste. El poste de flechas va al sureste del centro (r 5,5, 290°), a 1,9 m del pasillo de salida. La estaca queda a 1,8 m del pasillo de la entrada norte. Los papeles, los lugares donde pararse y la puntería en `TutorialChallenges` se rotaron con el mismo ángulo de su nicho (tanda de `vr-altura-torre`). Necesita Build.

### KI-199
🟢 `hecho (verificado en builds posteriores: mapa regenerado el 2026-12-07 ddb2c472 y el 2026-12-09)` — **Sobra el cartel «TIENDAS» del Archivo** (Tamara): el pórtico de dos postes con viga y tabla que estaba sobre el camino sur, 11,4 m al sur del centro. Arreglo: `MapRestocker` ya no arma `BazaarGate`. La flecha «Tiendas» del poste de flechas del Archivo se queda. El smoke del bazar sur ahora pide que el pórtico NO esté. Necesita Build.

### KI-200
🟢 `hecho (verificado en builds posteriores: mapa regenerado el 2026-12-07 ddb2c472 y el 2026-12-09)` — **La mesa del centro del Archivo no aporta; el portal tiene que ir ahí** (Tamara). Arreglo: sale la mesa redonda (`ArcCenter`), y el portal del Archivo pasa del sur (r 6,6) al centro de la rotonda, mirando a la entrada norte (`ValleyShape.ArchivePortal = ArchiveCenter`). El tintero y la bandeja de papeles van a una mesa de escribir contra el anillo, al noroeste (157°, r 7,2), fuera de los pasillos. El smoke del portal ahora pide que esté en el centro y que la llegada quede adentro de la rotonda, sobre el piso. Necesita Build.

### KI-198
🟢 `hecho 2026-12-10 (Tamara aprobó el caballete)` — **Los atriles de los mini tutoriales son feos y muy bajos para dibujar parado en VR** (Tamara). Los papeles parados ya se subieron a 1,1-1,2 m (KI-170), pero el soporte era un palito de 7 cm con una base cuadrada. Arreglo: el papel a 1,30 m al centro (de 1,08 a 1,53 m; dato de `TutorialChallenges`, lo cambió `vr-altura-torre` en su tanda «altura», con la puntería recalculada) y un caballete nuevo (`MapTutorialStations.Easel`): marco abierto alrededor del papel (el hechizo sale por el medio), repisa con labio abajo, dos parantes a los costados con pie y travesaño, y el marco que gira sobre dos perillas si el papel va inclinado. Solo los parantes tienen colisión (`Col_Post`, por fuera del papel). El farolito se corrió por fuera del parante derecho, y el botón de página va en el parante izquierdo. Capturas de antes y después con `Logs/tanda/atriles/ki198_capturas.cs` (sin Build). Necesita Build.

### KI-197
🟢 `hecho (verificado en builds posteriores: mapa regenerado el 2026-12-07 ddb2c472 y el 2026-12-09; el chequeo de la fogata pasa en el smoke del 2026-12-10)` — **En el campo de fuego, la fogata está justo delante del lienzo de `fire.embers`, y su colisión no deja acercarse a escribir** (Tamara). Causa: la fogata estaba en (0; 1,7) del campo, con una colisión de 1,3 m; el lienzo está en (−0,5; 2,2) y quien dibuja se para en z 1,2, encima del fuego. Arreglo: la fogata pasa al fondo del claro, a (0; −2,0) (`MapStructures.FireField`); el lienzo, los blancos y la puntería no cambian. Necesita Build.

### KI-196
🟢 `hecho (verificado en builds posteriores: mapa regenerado el 2026-12-07 ddb2c472 y el 2026-12-09)` — **En la entrada de la cascada hay atriles y carteles en el medio del paso** (Tamara). Causa: con el pie de la cascada nuevo, la zona de práctica `Lake3` (dos atriles, cartel, barril, banquito y caja) se acomodaba sola en la playita del arroyo, a 5-8 m de la base de la cascada. Arreglo: `CanvasDesigns.Practice.IsFirm` descarta los puntos a menos de 11 m del arroyo o de la cascada (`ValleyShape.RiverDistance`), y la zona se arma en otro lugar de la orilla. Necesita Build.

### KI-193
🟠 `arreglado 2026-12-07, falta probar en el visor` (PC2) — **En VR cuesta dibujar: no te podés acercar a los lienzos (de atril o del piso) sin empujarlos con el cuerpo.** Build de PC1 (main 426615b0). Los lienzos sueltos son dinámicos de 1 kg y los atriles son `Movable` dinámicos (17 a 40 kg): la cápsula del jugador los corría al pegarse para dibujar. Medido (`HarnessPassThrough`, caminando a 1,4 m/s): la hoja del piso se corre 20 a 26 cm y el atril de 25 kg no se mueve pero frena al jugador (avanza 1,43 de 2,52 m: no deja acercarse). Arreglo: `PlayerPassThrough` (solo VR) ignora cada 0,2 s la colisión entre los colliders del jugador y los lienzos y atriles a menos de 3 m; siguen chocando con el mundo, la magia y el viento, y se agarran igual. El jugador atraviesa los atriles en vez de chocarlos. Chequeo `HarnessPassThrough` en el smoke (mide sin y con la protección). Los brazos cortos son de MANOS.

### KI-181
🟢 `abierto` (PC2, 2026-12-07) — **Espejo de pie con reflejo real (W4): falta probarlo en Quest y colocarlo.** `PlanarMirror` dibuja el reflejo con una cámara por ojo a RenderTexture (35 % de la resolución del ojo, sin sombras ni contorno, lejanía 18 m) solo cuando el jugador está adelante, a menos de 4 m y mirándolo. Verificado en el Editor (PC): compila, `MirrorMathTests` y el smoke `CheckMirror` (refleja de frente, se apaga de espaldas). Falta: (1) medir el costo en el visor (si pesa, bajar `MirrorMath.VrScale` o `maxDistance`); (2) mirar que cada ojo vea su reflejo bien alineado (stereo); (3) ~~colocarlo~~: desde el 2026-12-07 lo arma el constructor de la torre (planta baja, junto a la puerta y mirando a quien entra, decisión de Tamara; `WhaMirror.PlaceInTower`), **necesita Build**. Capturas `Capturas/espejo_torre_entrada.png` y `espejo_torre_frente.png`. [WHA_MODELOS §2b](WHA_MODELOS.md#2b-espejo-de-pie-con-reflejo-w4-ki-181).

Tanda espejo (2026-12-07): reflejo «portal» (cámara en el ojo reflejado, frustum por la luna, uv de la malla; MirrorPortalMath),
calidad por distancia (VR: estéreo solo de cerca, de lejos 160 px cada 2 cuadros, sin sombras; apagado > 3,5 m). Arregla «se ve de
espaldas» y el lag en Quest (a confirmar en el visor). Falta: probarlo en Quest; arte-mapa lo apoya en una pared.

<!-- KI-167 a KI-175: prueba en Quest 3 del 2026-12-07 (Tamara), build ALPHA 1576005112263725. Asignados a PC2. -->

### KI-205
🟠 `en curso 2026-12-07 (PC2, FÍSICA)` — **Jugar más con joints y anclajes** (Tamara). Hecho: `RopeMath` + `RopeBridge` y el puente colgante del arroyo (rompible; el reinicio lo rearma; tope de eslabones 120 PC / 60 Quest). Hecho también: faroles colgados de la planta baja que se hamacan y una campana con badajo junto a la puerta (`MapTowerJoints`, `BellRinger`; tanda 3: en el smoke el farol se hamaca y la campana suena, pero «vuelve a colgar» da False).

### KI-203
🟠 `en curso 2026-12-07 (PC2, FÍSICA)` — **La zona de tierra está pobre** (Tamara). Hecho: bolos con dos ejercicios (roca por la rampa; muro de tierra que la desvía). Falta el tutorialcito de la zona.

### KI-183
🟠 `arreglado 2026-12-07 (PC2, FÍSICA)` — **Un chorro de agua lanzado desde un atril hace volar al atril** (Tamara). Causa: el campo de fuerza del hechizo (`MagicField`) juntaba todo cuerpo dinámico en su radio, incluido el papel que lo lanzaba y el atril que lo sostenía: el hechizo se empujaba a sí mismo, y el agua además levantaba muebles pesados. Arreglo: el campo ignora el cuerpo del papel fuente y el del atril que lo tiene (`PhysicalCanvas.Easel`); el empuje del agua baja con la masa desde 30 kg (`ElementPhysicsMath.WaterMassScale`: 60 kg → ¼) y no levanta nada de más de 20 kg (solo lo corre por el piso). Los atriles pesan 15–80 kg. Test EditMode `WaterMassScale_LeavesLightBodiesAndDampsHeavyOnes`; smoke: chorro desde el atril del campo durante 2 s, el atril se mueve < 10 cm y gira < 5°.

### KI-185
🟠 `resuelto 2026-12-07 (PC2)` — **En las tiendas de runas y de sellos del bazar sur algunos objetos quedan enterrados en el suelo** (Tamara, build anterior). Medido en la escena: las peanas de los sellos XL y XXL estaban 0,17 y 0,24 m bajo el terreno (se veían como manchas oscuras, y el sello aparecía hundido en ellas) y la placa de presión de la tienda de runas, 0,13 m. Causa: alturas fijas relativas a un solo punto (el pivote del puesto o el origen de la demo de runas) sobre un piso con pendiente. Arreglo en los builders: `MapRestocker.GroundUnder` apoya cada peana sobre el terreno de su huella (arriba, 0,12 m sobre el punto más alto; abajo, bajo el más bajo) y sube su cartel; `MapContraptions.OnGround` mide la altura de las runas sueltas, la placa, la pesa y el pedestal del oro desde el terreno en su propio punto. Regenerado en la PC2 (capturas en `Logs/ki180/post_4_*.png`); escena sin commitear, como KI-180.

### KI-182
🟢 `resuelto 2026-12-07 (PC2)` — **Pinceles sueltos por el mapa** (Tamara: dos entre la torre y el Archivo). Inventario de las 26 `PhysicalTool` de la escena: todas sobre una mesa, salvo `FlatBrush_83_20` y `BigBrush_83_22`, que flotaban a 0,88 m sobre el pasto en (−1,7; −23,8): clones de la mesa del entrenamiento viejo (quitado el 2026-12-06), que ningún builder actual crea. La limpieza de `TowerProps` borraba los clones `Nombre_NN_N` de pluma, pincel, goma, trapo y tintero, pero no de lápiz, pincel plano ni brocha; ahora sí (los de las mesas que siguen existiendo se vuelven a clonar enseguida).

### KI-180
🟠 `resuelto 2026-12-07 (PC2) en el código; escena regenerada en la PC2 pero **sin commitear**` — **Atriles o cuadros que no aportan nada o no se pueden usar** (Tamara: «del lado de afuera de la torre hay un lienzo en la pared sin sentido, solía ser parte de los testeos»). Inventario de la escena: ~95 atriles, caballetes, lienzos fijos y carteles; casi todos se usan (libros, tutoriales, estructuras, laboratorio). Aprobado por Tamara y hecho en los builders: (1) se saca el tablero con papel de la pared exterior de la torre (`MapDetails.Papers` borra `WallPaper` y `PaperBoard`); (2) el papel plantilla `PaperCanvas` ya no flota a 2 m en el taller del bazar: queda acostado en el piso junto a la mesa de herramientas (`MapBuilder.RelocateGameplay`); (3) se saca el atril vacío, sin libro, del centro del Archivo (`MapStructures.ArcCenter`). Quedan como están (decisión de Tamara) las 7 zonas de práctica del lago y los senderos y el caballete gigante del taller. Verificado tras regenerar (capturas en `Logs/ki180/post_*.png`); la escena no se commiteó porque el smoke tenía 3 chequeos ajenos en rojo (menú KI-167, KI-183 y bajo el agua).

### KI-179
🔴 `arreglado 2026-12-07, falta probar en el visor` (PC2, MANOS) — **Con manos (sin mandos) los gestos no son naturales** (Tamara: «agarrar las cosas debe ser literalmente el gesto de agarrar. Dibujar pintar con el dedo. Debe ser fácil cambiar de herramienta»). **Arreglo (esquema aprobado por Tamara):** agarrar = cerrar la mano (el pellizco ya no agarra; `PinchUse.Grab` y `PinchGrabs` fuera de `VrHandInput`), también en el cinturón; pintar = índice apoyado en el lienzo (ver KI-177); cambiar de herramienta = palma izquierda a la cara y tocar una celda con el índice derecho (tocar la que está en la mano la guarda), o puño en el cinturón. Cerca de un lienzo no sale el arco del teletransporte, para poder pintar con la mano libre. Cartel «Controles con las manos» reescrito y abierto solo la primera vez. Soltar flotando (Tamara eligió «soltar un ave»): palma hacia arriba y abrir la mano subiéndola suave, sin velocidad de tiro (`HandGestureMath.IsFloatRelease`), llama a `PlayerInteractor.ReleaseFloating` (de vr-agarre) antes del soltar de siempre; el botón «Soltar» de la muñeca pasa a «Soltar flotando» como respaldo.

### KI-177
🔴 `arreglado 2026-12-07, falta probar en el visor` (PC2, MANOS) — **No funciona dibujar con el dedo con hand tracking.** Causa: el índice empezaba sin tinta (`VrFingerInk`: `InkReservoir(Capacity, 0)`) y había que mojarlo antes en un tintero o frasco, cosa que nada indicaba. **Arreglo:** el dedo tiene siempre tinta común (se rellena sola); las tintas de clase se cargan como antes (mojando o tocando la tinta en la muñeca) y al gastarse vuelve la común. La yema solo se colorea con tinta de clase.

### KI-178
🔴 `arreglado 2026-12-07, falta probar en el visor` (PC2) — **El cinturón de herramientas no funciona en VR: al mirar abajo se ven círculos magenta** (Tamara, Quest 3). Causa: `VrInventoryBelt` arma ranuras, frascos y grimorio con `GameObject.CreatePrimitive` y les cambia el color a `renderer.material`. En el Editor esa primitiva trae el `Lit.mat` de URP (material solo de Editor), pero en la build trae el `Default-Material` con shader `Standard`, que URP no dibuja: magenta. Por eso nunca se vio en el Editor. Arreglo de raíz: `Rendering/RuntimeMaterials` clona plantillas URP/Lit y URP/Unlit de `Resources/Rendering` (entran en la build con su shader); el cinturón las usa. Chequeo: `HarnessRuntimeMaterials` en el smoke (estricto para el cinturón; el resto de la escena se informa en el log) y el menú *SpellSimulator/Harness/Auditar shaders de runtime* (`Logs/harness-shaders.txt`). El agarre de las ranuras no se tocó: Tamara no llegó a probarlo por el magenta. Mismo riesgo, sin arreglar (dueños de otros frentes): ver la lista en el CHANGELOG del 2026-12-07.

### KI-176
🔴 `arreglado 2026-12-07, falta probar en el visor` (PC2) — **En VR lo agarrado queda lejos, como en PC, y las cosas salen volando al acercarse o tocarlas** (Tamara: hay que poder agarrar un lienzo y dibujar en el aire). Causas medidas: (1) todo `PhysicalCanvas` es `IRemoteGrabbable`, así que `ObjectMover.PrefersRemote` mandaba **todas** las hojas al agarre a distancia (≥ 0,6 m sobre el rayo, cuerpo dinámico y sólido conducido a hasta 25 m/s): empujaba lo que encontraba; (2) lo pegado a la mano solo volvía trigger el collider de su raíz: los hijos (la losa de las piedras-lienzo) quedaban sólidos y cinemáticos, movidos a saltos por la mano, y empujaban con masa infinita al jugador y a lo que tocaban; (3) al soltar algo encimado a la cápsula del jugador, la depenetración lo disparaba. Arreglo: hojas y cuadernos (radio ≤ 0,6 m) van a la mano en pose de tabla (mano en el borde de abajo, cara hacia la cabeza; `HeldPoseMath`); los lienzos grandes de atril siguen a distancia (decisión de Tamara). `HeldBodySafety`: mientras se sostiene, todo collider del objeto es trigger y se ignora contra el jugador; al soltar sigue ignorado contra el cuerpo hasta separarse (tope 2 s). En PC no cambia nada. Chequeo `HarnessVrHeld` en el smoke (mide sin y con la protección).

### KI-175
🟢 `resuelto, falta probar en el visor` (PC2, 2026-12-07) — **Las perillas del laboratorio son muy difíciles de usar en VR:** hay que mover la mano unos 2 metros para que giren. Revisar la relación movimiento/giro (probar girar con la muñeca).

**Causa:** en VR el valor salía de cuánto se *trasladaba* la mano (derecha + arriba en el plano de la vista, 0,28 m todo el rango). Girar la muñeca, que es lo natural con una perilla, casi no mueve la mano, y moverla en diagonal o hacia adelante no suma: de ahí los ~2 m. El giro de la muñeca ya llegaba en `ManipulationInput.WristRoll` pero no se usaba. **Arreglo:** perillas y selectores se giran con la muñeca (`LabHandDrag.TwistValue`: giro del mando alrededor del rayo, que apunta a la perilla; unos 150° recorren todo el rango) y la pieza gira hacia el mismo lado que la mano (`VisualSign`, según hacia dónde mira el eje de la pieza). El Stick derecho sigue como ajuste fino; el deslizador y PC (mouse) no cambian. Tests en `LabHandDragTests` y smoke `CheckKnobWristTwist` (40° → 25 % del rango, la pieza gira con la mano en los dos sentidos del eje).

### KI-174
🟠 `abierto` (PC2) — **El reloj-inventario se ve raro en VR**, y **sin joysticks (hand tracking) no hay forma de moverse.**
**Moverse: arreglado 2026-12-07, falta probar en el visor** (PC2, MANOS; Tamara eligió joystick y teletransporte). Mano libre (la que no es la principal): pellizco índice-pulgar en el aire y arrastrar = joystick de caminar (`VrHandInput`, `PinchUse.Walk`; se ve el ancla); señalar (índice estirado, los otros tres doblados) muestra un arco y tocar el costado del dedo mayor con el pulgar teletransporta (`VrHandTeleport`: solo piso con normal ≥ 0,7, que no se mueva y con lugar para la cápsula; mueve el cuerpo como los portales, sin tocar `PlayerMovement`). Girar sigue con el pellizco del mayor de la mano principal. El pellizco del mayor de la mano libre ya no camina. Queda abierta la parte del reloj-inventario (sesión de menú y UI).

### KI-173
🟢 `abierto` (PC2) — **La barra de vida flota siempre en VR.** Solo debe aparecer al recibir daño.

### KI-172
🔴 `arreglado 2026-12-07, falta probar en el visor` (PC2, MANOS) — **Manos en VR:** (a) la mano izquierda se ve torcida; (b) las manos de hand tracking no usan el modelo hecho para el juego y habría que usarlo; (c) con hand tracking no se pudo agarrar nada y los controles no se entienden. En el log del visor, `VrArmsRig.Bind` da 3 errores «Non-Legacy animations cannot be sampled outside the Editor without an Animator» (`clip.SampleAnimation`, `VrArmsRig.cs:134-139`): en la build la pose de mano cerrada seguramente no se captura.
**Arreglo (MANOS):** (a) medido en el Editor: sin la pose cerrada, `CaptureClosed` no ve moverse el índice y no invierte la normal de la palma **derecha** (en el Editor sí), así que en la build una mano quedaba girada 180° respecto de la otra y ningún dedo se cerraba; no se pudo confirmar que sea exactamente lo que se vio como «izquierda torcida»: verlo en el visor. Test nuevo: con mandos en espejo, las dos manos quedan en espejo (`VrGripBakeTests`). Las poses abierta y cerrada van horneadas en `VrGripBakeData.cs` (`VrGripBaker`, menú *SpellSimulator/VR/Hornear pose de agarre de las manos*; `VrGripBake.Apply`), sin `SampleAnimation` en runtime: Editor y Quest usan lo mismo. Test `VrGripBakeTests` avisa si el horneado quedó viejo. (b) Con manos se ven los mismos brazos del juego: la muñeca sigue a la real y cada falange apunta como la real (`VrArmsRig.FollowHand`, `VrGripPose.Retarget`); los huesos simples quedan solo si falta el modelo. (c) Agarre cercano: el rayo salía del nudillo hacia adelante y casi nunca pasaba por lo que tocaba la mano; ahora, con la palma a ≤ 9 cm de algo agarrable, el rayo de esa mano apunta ahí (se resalta, cartel «Cerrá la mano para agarrar») y el puño lo agarra por el camino de siempre. Controles: ver KI-179.

### KI-171
🔴 `resuelto 2026-12-07 (PC2), falta probarlo en Quest` — **La corrección de altura en VR no deja agacharse:** al bajar la cabeza para dibujar en un atril bajo, el juego lo impide. Pedido: fijar la altura una sola vez al empezar a jugar y no seguir corrigiéndola (`PlayerMovement`).
**Arreglo:** `VrHeadHeight` ya no sigue a la cabeza. La referencia se toma una vez al salir del menú (o al primer cuadro con altura del visor; en origen «Dispositivo», al segundo): ahí los ojos quedan a 1,75 m, sentada o parada, y después el movimiento vertical real pasa entero. Agacharse con el botón sigue bajando la altura del personaje; mantener el clic del stick izq. 2,5 s la vuelve a fijar. Chequeo en el smoke (`HarnessVrTower`: agacharse 50 cm baja la vista 50 cm) y tests EditMode.

### KI-170
🟢 `hecho (mapa regenerado el 2026-12-07 y el 2026-12-09; catálogo de atriles en la tanda 25), falta probar en el visor la altura` — **Muchos atriles de tutorial están muy bajos para dibujar en VR.** Toca la escena: `MapBuilder.Build()` solo lo corre la PC1.
**Arreglo (decisión de Tamara: en los datos, para PC y VR):** en `TutorialChallenges` el centro del papel parado sube de 0,8 a 1,15 m (dispersar), de 0,9 a 1,15 m (aplastar y región) y de 0,6 a 1,1 m (ráfaga, y abanico sin ofrecer); la puntería se recalculó para que la línea pase por el mismo blanco. Los lienzos acostados en el piso (levitar, púa, roca/muro, sostener) quedan donde estaban: con KI-171 ya se puede agachar de verdad. Test nuevo: ningún papel parado ofrecido baja de `MinUprightCanvasHeight` (1,05 m). Hasta ese Build la escena sigue con los atriles bajos.

### KI-184
🟠 `resuelto 2026-12-07 (PC2), probar en el visor` — **La tinta guía de los tutoriales es muy gruesa y en los lienzos chicos no se entiende el dibujo** (Tamara). Era un ancho fijo de 10 mm, más grueso que el lápiz del jugador (8 mm), en cualquier papel. Ahora escala con el papel: `TutorialTraceRules.GuideWidth` = 0,75 % del lado menor, entre 2,5 mm (mínimo legible) y 6,5 mm (siempre más fina que el lápiz), así se lee la forma y queda debajo de la tinta (KI-169). En el mapa hay dos tamaños: atriles y calcos de 0,55 m → 4,1 mm; caballetes de 1 × 1,4 m → 6,5 mm. Test EditMode `TintaGuia_EscalaConElPapel_ConMinimoYMasFinaQueElLapiz`; smoke `CheckTutorialGuideWidth` (los 14 lienzos de tutorial). Capturas antes/después con un trazo de lápiz al costado: `Docs/Capturas/KI-184_atril_055m_*.png`, `KI-184_calco_055m_*.png`, `KI-184_caballete_1x1-4m_*.png`. Ojo: los puntitos de los signos quedan chicos (son trazos de un punto); si en el visor no se ven, se les puede dar un mínimo propio. Anda sin Build.

### KI-169
🟢 `resuelto, Build hecho (mapa regenerado el 2026-12-09), falta probar en el visor` (PC2, 2026-12-07) — **Tutorialcitos:** no encienden las linternas, y la tinta guía (la que hay que calcar) tapa la tinta del jugador.

**Tinta guía:** era un juego de `LineRenderer` levantados 6 mm sobre el papel, siempre por encima de la tinta (que vive en la textura del lienzo). Ahora `TutorialPaperGuide` la pinta *en* la textura, debajo de la tinta (`DrawingCanvas.SetUnderlay`: se estampa al limpiar el papel, así sobrevive a borrar y deshacer y no entra a la sesión ni al reconocimiento). Como el pincel mezcla con «gana el más oscuro», la plantilla va oscurecida (×0,62) y la tinta, más oscura, manda donde se pisan. Capturas: `Docs/Capturas/KI-169_tinta_guia_antes.png` y `..._despues.png` (más `_despues_viento.png`). Smoke `CheckTutorialGuideInkAndLamp`: el píxel bajo un trazo propio es exactamente el color de la tinta. Vale también para los calcos del piso 1 de la torre (mismo componente). Anda sin Build.

**Linternas:** Tamara se refería al farolito al costado de cada atril (en el Archivo, el hechizo salía pero no se prendía nada ni sonaba). Medido en Play: con el sello dibujado como la plantilla, los 9 atriles lo prenden (`TutorialSealMatch` y el evento andan). Dos causas probables en el visor: (1) con la plantilla tapando la tinta no se veía lo dibujado y el sello no coincidía con el pedido (el farolito exige sigilo y signo exactos; el hechizo sale igual si el sello es válido); (2) el farolito era un cubito de 10 cm con el material del mapa, beige como el papel y pegado al lienzo: al prenderse casi no se notaba (captura `KI-169_farolito_encendido.png`). Por decisión de Tamara, `MapTutorialStations` ahora pone la **linterna de Coco** (la de las salas de la torre) con su vidrio HDR que se enciende (vista previa en `KI-169_farolito_coco_previa.png`). **Necesita `MapBuilder.Build()` en PC1.** Si en el visor sigue sin prenderse con la tinta visible, falta ver qué sello lee (lentes de tinta del laboratorio o log `[Cast]`).

**Observación del log del visor** (15:10:40 a 15:11:04, gatillo sin lienzo cerca de (-3.5, 1.5, -47.2)): ese punto es la punta de la pluma dentro del Archivo, a ~0,6 m del libro `Book_variants` (-3.88, 1.20, -47.61). El lienzo más cercano es el atril de la luz (`TutCanvas_archive_light`, a 2,5 m). No hay un lienzo ahí: se estaba apuntando al libro o al aire, no es un lienzo que no responde.

### KI-168
🔴 `resuelto 2026-12-07 (PC2), falta probarlo en Quest` — **No se puede hacer el tutorial de la torre en VR:** al entrar se aparece enterrada entre el tejado y el piso más alto, y al moverse se cae fuera de la torre. El log marca los 4 niveles pasados en 18 s (15:05:42 a 15:06:00) y luego «el jugador salio de la torre», probablemente por la caída. Puede estar relacionado con KI-171.
**Causa:** no era KI-171. Para dejar la cabeza en el punto de aparición, `PlayerSpawn.PlaceHead` movía la **cápsula** lo que la cabeza estuviera corrida del centro del área de juego del visor (pasa aunque solo se use el joystick). El balcón de la terraza mide 1,1 m de ancho: con la cabeza a más de ~1 m del centro, la cápsula quedaba sobre el parapeto o del otro lado y caía junto a la torre (por eso «enterrada» entre la terraza y el piso de abajo, y los niveles «pasados» por altura).
**Arreglo:** la cápsula queda en el punto y se corre el XR Origin para que la cabeza quede justo encima (`VrRigMath.RigShiftToHead`); al recentrar el visor jugando también se corre el rig, no el cuerpo. Smoke nuevo `HarnessVrTower`: rig de VR simulado con la cabeza a 1,4 m del centro del área, empieza el tutorial desde el menú, mide ojos sobre la terraza, cápsula en el balcón, cero niveles pasados y 3 s caminando por el balcón sin caer. Sigue pendiente (no es este bug): si se camina de verdad por la habitación, la cabeza se separa de la cápsula.

### KI-167
🔴 `abierto` (PC2) — **El menú principal no se puede usar apuntando en VR:** hubo que seleccionar y confirmar con el joystick. Debe poder usarse de las tres formas: joystick, apuntar y gatillo, y gestos de dedos.

### KI-166
🟢 `cerrado 2026-12-10 (falso positivo, Tamara: el APK pesa ~100 MB)` — **La build de Meta Quest pesa ~1700 MB** (2026-12-07, Tamara). **Auditoría estática (PC2, 2026-12-07): los 1700 MB casi seguro no son el APK**: el repo registra APKs de 76 MB (2026-12-02) y 89,5 MB (2026-12-06), y desde entonces `Assets/` creció ~19 MB. Falta confirmar en la PC1 qué archivo o carpeta mide 1700 MB y compartir `Logs/build-size.txt`. Recortes priorizados (hipótesis) en [OPTIMIZACION_BUILD](OPTIMIZACION_BUILD.md); shaders y ONNX (0,9 MB, no 67) no son la causa. Plan en [PLAN_2026-12-07](PLAN_2026-12-07.md#1-optimizar-el-peso-de-la-build-ki-166--arranca-primero).

**Medido en PC1 (2026-12-07):** `Builds/Quest/SpellSimulator.apk` del 06/12 pesa **86,6 MB**; los 1721 MB son el `tamano` que informa `Logs/build-quest.txt`, no el archivo. No bloquea la build ni la subida. **2026-12-08 (PC2, quest-peso):** volvió a pasar con «1774 MB» (main 038780c8): `QuestBuild` ahora escribe también `apk=` (el archivo) y hay un recorte de importación para Android (`SpellSimulator/Quest/Recortar peso`).

### KI-165
🟢 `resuelto 2026-12-07 (PC2), falta verlo a mano y en Quest` — **Se nota un «área» a pocos metros del jugador donde cambia la iluminación** (2026-12-07, Tamara).
**Arreglo aplicado (opción b, Tamara pidió avanzar):** `StylizedLit` vuelve al rim suave en caras casi horizontales (`smoothstep(0.7, 0.92, n.y)`);
las caras de costado conservan el corte cel. Desde el mismo punto el anillo ya no está ([después](Capturas/ki165_arreglo.png)). No necesita Build.
**Diagnóstico (PC2, 2026-12-07, medido en Play):** es el **borde iluminado «cel» de `StylizedLit` sobre el suelo**. `MapBuilder.ApplyCelLook` le pone a
`Stylized`, `StylizedGround` y `StylizedRock` `_RimSharpness` 1, `_RimCut` 0,66 y `_RimStrength` 0,28. El rim depende del ángulo con que se mira la superficie
(`fresnel = 1 − n·v`), y en un piso plano ese ángulo depende solo de la distancia: con `_RimCut` 0,66 el borde se prende de golpe cuando la vista roza el
suelo a menos de ~20°, o sea a **~2,75 × la altura del ojo** (≈ 4,7 m de pie, ≈ 3,3 m sentado en VR). Más allá, el suelo recibe luz blanca extra y se ve más
pálido; adentro queda el pasto saturado. El disco sigue a la cámara.
Descartado con capturas desde el mismo punto ([antes](Capturas/ki165_antes.png)): sombras y cascadas ([sin sombras](Capturas/ki165_sin_sombras.png): igual),
fundido del detalle (`_DetailFade` 8..35 m), 28 luces adicionales, niebla, renderer features (SSAO, contorno, tinte bajo el agua, bloom adaptativo),
mipmaps de la textura del pasto (`mipMapBias` ±3) y la destructibilidad del mundo (no tiene relación). Con URP/Lit en el terreno el anillo desaparece;
**con `_RimStrength` 0 desaparece** ([captura](Capturas/ki165_sin_rim.png)) y **con `_RimSharpness` 0 también** (degradé suave, [captura](Capturas/ki165_rim_suave.png)).
**Arreglo propuesto (ARTE, PC1, decide Tamara mirando las capturas):** (a) en `ApplyCelLook`, rim suave (`_RimSharpness` 0) o sin rim para `StylizedGround`
(el suelo no tiene siluetas que separar), y aplicarlo al `.mat` desde el Editor (el Build vuelve a correr `ApplyCelLook`: hay que cambiar los dos); o
(b) en el shader, apagar el rim recortado en caras que miran hacia arriba (`n.y` alto), que arregla también mesas y techos planos. Sin cambios de la PC2.

### KI-164
🟢 `abierto` — **La UI Toolkit no usa Nunito: se ve en la fuente del tema por defecto («NotInter»).** `SpellUI.uss` fija la fuente con
`-unity-font`, pero el tema de runtime define `-unity-font-definition`, que tiene prioridad. HUD, menú, grimorio y lector (Lora en
`.reader`) quedan en la fuente del tema. El menú principal ya está bien (Nunito + Lora con `-unity-font-definition`, 2026-12-06). Arreglo:
cambiar `:root` y `.reader` de `SpellUI.uss` a `-unity-font-definition` y revisar con capturas que nada se desborde.

### KI-163
🟠 `abierto, en curso (PC2, agarre)` — **Lápiz de costado (matriz de agarre, 2026-12-07):** pluma, lápiz y pincel iban casi horizontales (18° bajo la mirada) y tomados por el medio, como un cigarrillo, con los dedos sin cerrar (el lápiz los atravesaba). `PenGripMath` + `PhysicalTool.PlaceInHand`: punta 50° abajo y 15° al centro, tomada a 3,5 cm de la punta (chequeo de smoke «lapiz en pose de escritura»). Falta la pinza de la mano en `VrArmsRig` (MANOS). **2026-12-07 (Tamara): probadas, se bugean mucho al agarrar distintos tipos de objetos.** Falta un banco por tipo de objeto antes de afinar (ver [PLAN_2026-12-07](PLAN_2026-12-07.md#4-manos-en-pc-ki-163)). **Manos de PC (2026-12-06):** `VrArmsRig` en modo PC (`BrazosPC`) usa el modelo de VR colgado de la cámara: poses de palma y de agarre estimadas, solo verificadas con capturas del Harness (`HarnessPcArms`). Pendiente: afinar muñeca/pose con teclado y mouse reales, mano al arrastrar con ObjectMover (alcance recortado), retroceso ante paredes (spherecast) y el crédito CC-BY del modelo.

### KI-162
🟠 `abierto` — **2026-12-07: Tamara los probó a mano en PC y funcionan perfecto** (queda pendiente VR/Quest y lo marcado abajo como limitación). **Portales con anillos (2026-12-06):** 2026-12-06: mapa regenerado, EditMode 833/833 y `HarnessPortalDials` PASS 16/16 (3 anillos de 5/9/9 símbolos; al marcar el código de la atalaya se abren los dos, la atalaya muestra el código del estudio y al cerrarse vuelven solos a su código). Falta a mano: apuntar y girar (PC rueda/clic/arrastre; VR agarre tipo calesita), subir el escalón de 0,32 m sin saltar, leer los símbolos (≈10 cm). Desde el 2026-12-06 `HarnessPlaySmoke` revisa que los 5 portales tengan sus anillos (collider y cantidad de símbolos) y marquen su código en reposo; la apertura la cubre `HarnessPortalDials`. En la torre de vigía hay un poste delante del portal que tapa los anillos. 2026-12-06: el portal del estudio se mudó al lazo Nexo-laboratorio y el código propio está grabado en el escalón y figura en el tablero del mapa (falta verlo a mano). Limitaciones: los símbolos solo están grabados en la cara del frente; en red el giro de los anillos no se sincroniza (la apertura sí) y un cliente no puede abrir rutas. Los FBX `WHA_Windowway`/`WHA_WindowwayView` quedan sin uso.

### KI-161
🟢 `resuelto 2026-12-06` — **El Editor se colgaba siempre al salir de Play** («Hold on… Application.ExitPlayMode», CPU en 0, para siempre). La causa es el Editor en **DirectX 12**: con `-force-d3d11` sale bien. No es XR, ni el MCP, ni nuestro código, aunque escala con la cantidad de lienzos o `RenderTexture` vivos. Arreglo: en Player Settings de Windows, APIs manuales **Direct3D11, Direct3D12** (antes automático, que ponía DX12 primero); el Editor y los builds de PC arrancan en DX11. Efectos secundarios del cuelgue: al reabrir Unity sale «Recovering Scene Backups» (responder **No**). `Tools/UnityDialogWatcher.ps1` responde solo ese cartel y «Packages with Errors» (este último es un choque de caché `EEXIST` cuando arrancan dos Unity a la vez).

### KI-160
🟠 `abierto` — **2026-12-17 (PC2, buddy-cuello): el cuello se plegaba al mirar arriba.** Spine_6 llegaba a 98° y la cabeza se echaba 22° para atrás. Ahora Spine_6 dobla como mucho 80° y la cabeza no pasa de 105° del piso (`BrushbuddyPoseMath.LimitNeck`). Medido en Blender, sin probar en Play: falta mirarlo de cerca, quieto, en 4 y en 2 patas, mirando y girando la cabeza. **2026-12-07 (PC2), animaciones (decididas con Tamara):** camina como oruga (una joroba que viaja de la cola a la cabeza, serpenteo chico), quieto respira, mira alrededor y levanta la cabeza cuando lo ven, y gira cabeza y cuello hacia la cara del jugador; si lo miran a menos de 2,5 m mueve la cola y da un saltito (visual). Curvas en `BrushbuddyMotion` (tests `BrushbuddyMotionTests`). Si en Play la cabeza baja en vez de subir, invertir `BrushbuddyRig.UpSign`. Reacciones (susto con fuego, mojado, viento): después, por decisión de Tamara. Además, los pies del jugador se miden con un rayo (la raíz es el centro de la cápsula). **2026-12-07 (PC2, «a veces desaparece»: al alejarse y de golpe):** arreglado en el código, sin probar a mano. Causas: (1) lejos gateaba a 2,4 m/s y el jugador camina a 4,2 (PC) o 2,6 (VR): siempre quedaba atrás y reaparecía detrás de él, fuera de vista; ahora corre hasta 5,2 m/s (`BrushbuddyBrain.DashSpeed`, acelera entre 8 y 14 m) y reaparece desde 18 m (antes 25); (2) la distancia era solo horizontal: si el jugador subía un piso de la torre se quedaba abajo; ahora a más de 2,5 m de altura reaparece junto al jugador (`FloorGap`); (3) en el aire nunca reaparecía: si se trababa o caía por un hueco se perdía; ahora vuelve tras 6 s en el aire o si cae 8 m bajo los pies del jugador, aunque lo estén mirando; (4) al reaparecer «detrás» podía quedar del otro lado de una pared (de espaldas al muro de la torre): ahora prueba detrás, a los lados y más cerca, con piso a la altura de los pies y sin pared en el medio (`RespawnCandidate`); (5) «de golpe»: la caja de culling del FBX es la de reposo y los huesos los mueve el código: `updateWhenOffscreen` en sus mallas. Tests `BrushbuddyBrainTests` y chequeo del smoke. Faltan las animaciones nuevas que pidió Tamara (caminar como gusano, quieto con vida, reacciones, mirarte). **Cierre 2026-12-07 (PC2):** hecho en el juego el colisionador del modelo de 1,03 m, el casco de tinta sin sombras y la cabeza menos levantada. Sin probar a mano; en Quest falta pasarlo a un solo material. **2026-12-07 (PC2): modelo rehecho en Blender, tercera vuelta** (referencias del manga; 1,03 m, mismo grosor de punta a punta, pelo suave menudo, patitas adelante, ojos tiernos, casco de tinta; mismo rig y ruta). La primera vuelta (62 cm, púas, cola magenta) no le gustó a Tamara. Falta del lado del juego, sin probar: collider y ajustes de `BrushbuddySpawner`, apagar la sombra del casco y verlo en Play/Quest ([WHA_MODELOS §2](WHA_MODELOS.md#2-brushbuddy-ki-160)). **2026-12-07 (Tamara): probado, hay que mejorarlo:** más grande y llamativo (se pierde fácil), con outline y más peludito (ver [PLAN_2026-12-07](PLAN_2026-12-07.md#3-brushbuddy-ki-160)). **Brushbuddy (2026-12-06):** 2026-12-06: tests 15/15 (EditMode 809/809), en Play aparece sin advertencias y a los 21 s estaba a 2,7 m detrás del jugador (lo corrió la sesión de físicas). Falta verificar: el signo de la inclinación de la cabeza (`BrushbuddyRig.LiftProfile`), el tamaño (34 cm) junto al jugador, que el viento lo levante y que aterrice derecho, que huya del pasto en llamas, y rendimiento en Quest. Desde el 2026-12-06 `HarnessPlaySmoke` revisa que aparezca con su malla cerca del jugador (2,5 m). Es solo local (no se sincroniza en red).

### KI-159
🟠 `abierto` — **Manos del Quest (prototipo 2026-12-05) sin probar en visor.** Verificar: cambio automático mandos↔manos (supone que con manos los mandos figuran como no rastreados; ver el log `[VrHandInput]`), umbrales de pellizco y puño, orientación de lo agarrado, joystick virtual, reconocimiento de sellos pintados con el dedo y tirar. Limitaciones: las manos se ven como huesos simples (los brazos modelados se ocultan), no hay vibración, el cartel de la HUD sigue nombrando botones de mando, y el trazo del dedo no se verificó en red.

### KI-158
🟢 `abierto` — **Regeneración de paredes (FISICAS_PLAN F0) sin probar a mano.** (1) ~~La pared vuelve de golpe~~: desde 2026-12-07 sale con una nube de polvo (`Puffs`, 8 bocanadas). Sigue sin animación de la malla. (2) ~~`MeshBreaker.Log` no se limpia al regenerar~~: `MeshBreaker.ForgetCuts` saca del registro los cortes de la pared que vuelve (test `MeshBreakerLogTests`). (3) ~~Falta el interruptor~~: grimorio → Opciones → «Se rehace solo: sí/no» (`Regrowth.Toggle`). Vale también para el terreno por bloques. (4) Medir en Quest el pico de `Breakable.Cut`, que vuelve a calcular el `MeshCollider` en el momento. Desde 2026-12-07: el primer corte ya no cocina el collider dos veces, hay resumen `[Fisica] resumen ...` al reiniciar, pasos en [FISICAS_PRUEBA](FISICAS_PRUEBA.md) y una opción apagada (`Breakable.DeferColliderBake`) que cocina el collider en un job si pasa de ~10 ms. (5) ~~Chequeos del smoke sin correr~~: pasan desde el 2026-12-06 (ver KI-161).

### KI-157
🟡 `abierto` — **Calibración de brazos VR pendiente en Quest.** Revisar el desplazamiento entre muñeca y mando, la estimación del hombro al mirar de costado y el contacto de los dedos con lápices, lienzos finos y objetos irregulares. Las mallas no convexas o desactivadas se aproximan por su caja local. La pose depende del punto de sujeción de cada objeto.

### KI-154 — Binarios commiteados como punteros de Git LFS sin regla en `.gitattributes`
🟠 `abierto` (2026-12-02) — 340 archivos (audio de `_Project/Audio`, `TextMesh Pro/Fonts/*.ttf`, samples de XRI) están en git como
punteros LFS, pero `.gitattributes` no tiene reglas `filter=lfs`: un clone/worktree nuevo trae el puntero (≈130 bytes) y Unity falla al
importarlos (build sin sonido). El checkout principal tiene los archivos reales. Arreglo temporal, en el checkout afectado (bash):
`git ls-files -z Assets | while IFS= read -r -d '' p; do head -c 40 "$p" | grep -q '^version https://git-lfs' && git lfs smudge -- "$p" < "$p" > "$p.tmp" && mv "$p.tmp" "$p"; done`.
Arreglo de fondo (decisión de Tamara): agregar las reglas LFS (`*.ogg *.wav *.ttf *.png *.fbx *.tif filter=lfs diff=lfs merge=lfs -text`) o volver a commitearlos como binarios normales.

### KI-153 — Build Quest (APK) sin probar en el visor; rendimiento sin medir
🟠 `abierto` (2026-12-02) — El APK se genera con `QuestBuild` (ver [BUILD_QUEST.md](BUILD_QUEST.md)). **Primera prueba en Quest 3 standalone
(2026-12-02, Tamara):** abre bien, `[PlatformDetector] Modo: VR`, reconocimiento calibrado (CPU), 0 excepciones y **72 fps estables** en el
tutorial de la terraza (~90 s; solo cae al cargar). Falta medir el Archivo, fuego/agua y un duelo.
Riesgos revisados por código: shaders propios con macros de estéreo (ya se usaba Single Pass Instanced por Air Link); ONNX en CPU en
Android; la red (Unity Services/Relay) solo se inicia al entrar a un duelo, así que sin wifi no debería romper el arranque.
Propuestas de rendimiento, a decidir midiendo con el *Performance Overlay* de MQDH (objetivo 72 fps):
(1) `Mobile_RPAsset` tiene **HDR encendido** y `renderScale` 0,8: probar HDR apagado (ahorra ancho de banda; el post-proceso ya está off en VR);
(2) contorno por pantalla (`OutlineRendererFeature`, KI-085) en `Mobile_Renderer`: exige textura de profundidad; si pesa, `_OutlineStrength` = 0 en Quest;
(3) lienzos del Archivo (KI-141): activar por distancia; (4) OpenXR *Latency Optimization* = *Prioritize Input Polling* (aviso de la validación);
(5) evaluar *Foveated Rendering* de Meta (feature de OpenXR, apagada). La validación de OpenXR avisa de SSAO, pero está solo en `PC_Renderer` (Android usa `Mobile`).

### KI-156 — VR: ronda de testeo del 2026-12-02 (tercera), pendiente de prueba en Quest
Ver CHANGELOG 2026-12-02 (tercera ronda). Arreglado por código, sin probar en visor:
- Giro con stick: la causa (cápsula desplazada sin chequear el piso) es una hipótesis leída en el código, no medida.
- Perillas (`LabHandDrag`, 0,28 m = todo el rango): si en el visor giran al revés, invertir el signo de `KnobHalfSweep` en `LabControl.Show`.
- Muñeca (`VrWristMath`): confirmar que +X del control izquierdo es el eje correcto del gesto; celdas de 24 cm cómodas de tocar;
  que el Gatillo que elige una celda no haga trazar a la pluma de la mano derecha.
- Grimorio: no se encontró la causa de que no abriera; se agregó lectura de respaldo del botón de menú (API XR clásica) y Y lo abre/cierra.
- Lápiz: histéresis `TipContactMath` 6/35 mm, tolerancia 0,15 s; ajustar si corta o arrastra de más.
- Menú VR: `VrUiPanel` ubica el menú en el primer frame; si el tracking todavía no es válido puede quedar mal ubicado.

### KI-155 — VR: tirar / punta contra papel / alcance, pendiente de prueba en Quest
Ver CHANGELOG 2026-12-02 (segunda ronda). Reemplaza las tolerancias de lápiz de KI-152. Constantes a ajustar: `VrThrowScale`, `ThrowMath.MaxLever`, `TipContactMath` (contacto 5/14 mm, hundimiento 15 cm), `VrInteractRange` 8 m.

### KI-152 — VR: arrojar y lápiz tolerante, sin verificar en Quest
Arreglados en código (ver CHANGELOG 2026-12-02) pero sin probar en visor: umbrales de lanzamiento (`VrThrowMinSpeed` 1 m/s, `VrPinMaxSpeed` 0,2 m/s, escala 1,3), ventana de `HandMotion` (0,12 s) y tolerancias del lápiz (`ContactStart` 3 cm, `ContactKeep` 4,5 cm). Ajustar con Tamara si siente poca/mucha fuerza. Los objetos grandes (agarre remoto, `ObjectMover`) heredan la velocidad igual, pero con su amortiguación genérica restaurada.


### KI-150
**2026-12-07 (PC2), medido de nuevo con los sellos de plantilla:** salen (≥ 80 %) luz, levitar, dispersar (viento), estaca, aplastar y región del Archivo; roca y muro de tierra; brasas; ráfaga y sostener (viento); y los cuatro de la torre. **No salen:** cristal, atraer, aplastar el muro del taller, lluvia (no apaga), chispa y llama (no prenden), abanico y aro. Quedan en 7/10: lanzar roca y chorro de agua. Esos diez tienen `Offered = false` y no tienen atril. Con el atril real y la variante torpe combinada varios fallan: probar a mano.
🔴 `abierto` — **Ejercicios de los carteles que no salen** (medido con `HarnessTutorials`, 2026-11-28; la variante «anillo con hueco» no cuenta: por canon no se lanza). De 10 variantes:
tierra roca 6, muro 7, lanzar 4, levitar 0, romper muro 0; lago columna 0, dispersión 0; fuego anillo 7, columna 5, dispersión 6; viento (los 5) 0; torre tela 6, pestillo 4, contrapeso 8, piedra 7.
- **Viento no mueve las cajas** (0,0 m/s aun con la caja en el eje a 1,3 m): el arrastre (`MagicField.WindDrag`, `WindMath`) da ~1–3 m/s² a una caja de 6 kg y el rozamiento pide ~6. Las «cajas livianas» del campo de viento pesan 6 kg (`MovablesSetup.Kind.SmallBox`). El aro está a 1,6 m de alto: una caja empujada por el piso no pasa nunca.
- **Lago:** la pizarra es fija y el chorro (12,9 m) pasa a 1,5 m de costado de las cajas; no hay forma de apuntar. El cartel dice «dibujá de espaldas al agua», pero la magia sale hacia el lago solo si se dibuja mirando al lago. Decisión de Ale: caballetes siempre orientables y lienzos movibles/acoplables.
- **Tierra:** «levitación» no deja ninguna roca flotando; «crush» frente al muro del taller no rompe nada (en la puerta de la torre sí).
- **Reconocimiento:** con temblor leve (`tremor` 0,02) tierra sale INVÁLIDO y fuego se lee como **viento** (KI-124); torcer o correr el papel 15°/30 cm ya hace fallar la mitad. Falta comparar el temblor sintético con sellos reales (`Tests/Fixtures`) antes de tocar umbrales.
- **2026-12-07:** la segunda opinión por plantillas (encendida en PC) corrige en el banco sintético casi todos los casos tierra/agua/fuego/viento confundidos por temblor (KI-105, KI-124): carteles 51 → 105 de 154. Falta confirmarlo a mano. En VR sigue igual que antes. KI-042 (columna leída como región) no cambia.
- **Error real:** al romper la piedra de la puerta, `Breakable.Cut` arma una malla de colisión degenerada (`Tutorial_DoorStone_Corte`) y Unity tira error.
- **2026-11-29 (primera tanda):** lago con caballete invertido y cajas en línea → columna sale en la ideal (4/10: fallan temblor→viento, glifos chicos, giro de 15°); meter una caja al lago 3/10; dispersión 1/10 (el abanico casi no empuja). Viento con cajas de 0,5 kg: dos columnas mueven la caja; el sello solo (`Burst`, ~1 m) y la levitación (`Hold`, agarra a ~20 cm del papel) casi no hacen nada; el aro todavía no (la caja C apenas se corre 0,2 m).
- Los arreglos de posiciones/lienzos van en `Editor/Map/*` (coordinar con el agente del mapa).

### KI-145
🟠 `abierto` — **Lote del 2026-11-23 sin probar a mano ni en Quest:** presupuesto de partículas (`ParticleBudget`), viñeta/post-proceso en VR, `Binarize.shader` en HLSL, atenuación del quemado en muros, culling de ondas de agua, menú (hover/foco), grimorio empujable y su control en VR, lector de libros en VR. Además, `VrUiPanel` toma el primer `UIDocument`: confirmar que el lector comparta el `PanelSettings` del menú; si no, no se ve en VR.

### KI-146
🟡 `abierto` — **Pospuestos de la auditoría** (`Docs/AUDIT/`): FIS-04, FIS-09, FIS-15 (viento por material), MAP-08, UI-05/06/07, LIB-02 (libros agarrables), LIB-04/05 (fuente por URL, páginas sin leer), VFX-04 (luces), VFX-06 (salpicadura), `MagicWorld` → `NetDuel` (acoplamiento directo Reactions→Net) y el resto de PVP (PVP-05, 06, 11 y 13 resueltos el 2026-11-28; falta probarlos con dos personas). Ver `TAREAS_TRELLO.md` y los informes 01-05.

### KI-141
🟠 `abierto` — **Costo en Quest de los exhibidores del Archivo.** Los puestos instancian ~20 lienzos reales (con `RenderTexture` propia) más plumas, frascos y sellos que se reponen; no se midió en Quest. Si pesa: exhibir solo lo cercano al jugador (activar/desactivar los `CanvasPile`/`DisplayStock` por distancia) o bajar la resolución de los lienzos de exhibición.

### KI-142
🟢 `abierto` — **Fuentes:** consola con «Ellipsis not available in font asset [Nunito SDF]» (TMP baja el overflow a Truncate); agregar `…` al conjunto de `FontBuilder.Characters` y regenerar. Además, el HUD y el lector de libros con Nunito/Lora solo se revisaron por código, no a ojo.

### KI-143
🟠 `abierto` — **Puestos del Archivo sin probar a mano** (mouse/teclado/VR): agarrar plumas del lapicero (`PhysicalTool` quieto/kinemático en el hueco, collider fino de ~2 cm), guardar frascos con E, tomar sellos y las pilas de lienzos; que la reposición no se dispare por error si el jugador empuja un exhibidor. Al regenerar el mapa apareció «Can't remove Rigidbody because CollisionAudio depends on it» (dos veces; no afecta al resultado, origen sin investigar).

### KI-144
🟢 `abierto` — **Hojas de la libreta circular:** el disco es solo visual; la colisión de dibujo sigue siendo el cuadrado de la plantilla (se puede dibujar en las esquinas, aunque no se vea). Los lienzos de la torre/campo construidos por el editor (`CanvasDesigns`) no usan `CanvasFactory`, así que su libreta S sigue con hoja cuadrada.

### KI-020
🟠 `parcial` — **Agrupado de trazos.** Ahora: afinidad portada de la referencia (tocarse, encerrar, compartir centro) +
lectura guiada por reconocimiento barata (`SealReader`: hipótesis "capa media fusionada al sigilo" en el mismo batch y
modo radial si nada fue válido). Cubre sigilos grandes con partes sueltas (fuego, agua, tierra, luz, viento: test
end-to-end). Si nada es válido, prueba también **el sigilo sin sus partes sueltas** (`SealParser.PeelLooseFromSigil`):
lo que no toca el núcleo pasa a ser signo (fixture `fire_columnas_mal`). La búsqueda de particiones de la referencia ya
está portada (`Parsing/PartitionGrouper`) pero **apagada** (`RecognitionOptions.Partition`): medida el 2026-12-07, como
respaldo no cambia nada y reemplazando el agrupado resuelve los 17 «signo pegado» pero pierde los 5 sigilos grandes
(descarta grupos de más de 0,58 diámetros de anillo, como la referencia). **2026-12-07, partición arbitrada**
(`PartitionMode.Arbitrate`): lee con los dos agrupados y gana la partición si es válida y la simple no, o si las dos dan el mismo
sigilo. Con la segunda opinión: 334 → 344 de 432 sellos, conserva los 5 sigilos grandes y no pierde ninguno, pero la lectura
pasaba de 148 a 632 ms (peor caso 2,7 s). Abaratada: solo corre si algún trazo del sigilo tiene el centro fuera de la zona
del sigilo (`SealParser.HasStrayInk`) y re-particiona solo los trazos del sigilo (`SealParser.RepartitionSigil`). Banco
2026-12-07: 334 → 344 sin perder ninguno, 154 → 167 ms por lectura (peor caso 486 → 654 ms). **Encendida en PC**; en VR
apagada hasta medirla en Quest ([QUEST_RECONOCIMIENTO](QUEST_RECONOCIMIENTO.md)).

### KI-042
🟠 `abierto` — **Columna dibujada con la barra curva o separada del palito se lee como `region`** (fixture
`fire_columnas_bien`: 0.62 region / 0.38 column). Es una confusión del modelo entre dos glifos parecidos. Opciones: tutorial
que muestre la columna canónica (barra recta tocando el palito), o desempate por geometría (la región es un arco sin
palito). Pendiente de más fixtures. 2026-12-07: ni la segunda opinión ni las particiones lo cambian en el banco; el banco no
tiene casos de columna con la barra curva o separada, así que hacen falta sellos reales dibujados así (`Tests/Fixtures`).

### KI-022
🟢 `abierto` — El gate de ambigüedad del sigilo (`PrimarySigilAmbiguityGap = 0.05`) es inalcanzable con softmax puro:
para pasar `≥ 0.62` la alternativa no puede superar 0.38. En la referencia la confianza es un score híbrido
(template matcher + ML). Queda como red de seguridad.

### KI-023
🟠 `parcial` — **Capa Plan portada en parte.** Están: lectura con orientación, columnas (chorro, abanico, vórtice),
levitación (orbe), pull (succión), convergencia (lente), dispersión como fuga, spin-up (R‑21, con la columna entera), las formas
aguja (R‑34) y remolino (R‑35), la huella de las columnas (R‑29, sin hélice) y el rocío de la dispersión (R‑33). Faltan: **region**
(cercos y válvulas, `region.ts` + `chevrons.ts`), **weave**, **orb/vessel** y snapping de simetría. Hoy esos signos aportan
solo potencia y dejan una nota `unmodeled-*`.

### KI-038
🟢 `abierto` — **Partículas sin presupuesto medido en Quest**: cada hechizo puede llegar a ~1000 partículas (chorro 420/s).
El límite de 6 hechizos activos es provisorio. Medir en el dispositivo (M3/M7).

### KI-039
🟢 `abierto` — `SpellManifestation.FastForward` adelanta partículas y tiempos pero no la física. Sirve para capturas y
previews, no para simular resultados.

### KI-024
🟢 `resuelto 2026-10-20` — `Assets/_Recovery/0.unity` (escena de recuperación tras un crash) y `_Project/DebugCanvasCapture.png`
se borraron al preparar el repo para publicarlo.

### KI-007
🟢 `abierto` — El cast aloca (listas, `float[]` por predicción, `StringBuilder` de diagnóstico, `Texture2D` de debug).
Es aceptable porque ocurre sólo al castear, nunca por frame. El buffer de entrada del clasificador sí se reutiliza.

### KI-034
🟢 `abierto` — **Dibujo por contacto en VR sin probar** (`PhysicalTool.vrContactDrawing`, apagado por defecto). Activarlo
en el Inspector del lápiz y probar en el Quest; el `RaycastTool` de la punta debe apuntar hacia el papel.

### KI-151
🟡 `abierto` — **Pendiente VR que requiere Quest o arte nuevo** (2026-12-02). Hecho: PVP-14 (HUD de duelo en UI Toolkit), UI-01, KI-054/095 (en código). Sin hacer, a propósito:
(1) **UI-03** libro 3D legible en VR: depende del tamaño real del texto en el visor; medir y ajustar. (2) **UI-05** elipsis en Nunito SDF: falta el glifo «…» en el asset de fuente (regenerar atlas; no se edita `.asset` a mano). (3) **UI-06** modal del tutorial en VR y **UI-07** polling de tinta en el HUD: revisar con el visor puesto. (4) **MOD-01/02** manos VR y avatar de red low-poly: arte nuevo (modelos), a pedir al equipo de modelado. (5) **MOD-07** ángulo de suelta/reposo de lienzos: se ajusta probando en mano. (6) **KI-034** dibujo por contacto: probar con `PhysicalTool.vrContactDrawing` en el Inspector del lápiz. (7) **KI-110**: no está en este archivo; si se refiere a textos de ayuda invisibles, es KI-054. (8) Panel VR: la HUD del duelo (arriba) usa el mismo panel a 1,7 m; confirmar que no estorba al apuntar.
Qué probar primero en el visor: HUD y menú legibles (clic del stick der.), lector de libros con rayo, un duelo en red (cartel de sala y ronda/vidas arriba), dibujar con rayo y con contacto.

### KI-026
🟢 `abierto` — Sin PlayMode tests. El smoke test de cast en Play Mode se hizo a mano por MCP (ver [[HARNESS]]);
convendría automatizarlo.

### KI-043
🟢 `abierto` — **Fractura simple por grilla**: los fragmentos son cubos (se ve bien en cajas, no en objetos redondos).
Pre-fractura Voronoi pendiente (M5, mesas y paredes).

### KI-044
🟢 `abierto` — Las llamas de un objeto que gira quedan inclinadas (se orientan al crearse). Menor.

### KI-048
🟢 `abierto` — **Agua sin simulación de altura**: las ondas son analíticas (16 a la vez) y el nivel no baja al evaporar
ni al succionar. El vapor usa el look del viento. Suficiente para Quest; revisar si el lago grande de M5 lo pide.

### KI-049
🟠 `abierto` — **Post-proceso en Quest**: bloom + tonemapping + viñeta cuestan en GPU móvil y en VR la viñeta molesta.
Decidir con la medición de M7 (probablemente: solo tonemapping y color en Quest). El pasto es estático (sin viento).

### KI-051
🟢 `abierto` — **Audio sin escuchar por el agente**: los sintetizados se validaron por forma y duración, no de oído.
La música es un pad de 64 s en loop (puede cansar). Ajustar volúmenes y elegir/reemplazar sonidos tras la prueba de
Tamara; con muchas cosas ardiendo suenan muchos loops de fuego a la vez (poner un tope si molesta).

### KI-054
🟢 `resuelto en código` — Los textos de ayuda y avisos van a la HUD UI Toolkit, que `VrUiPanel` muestra en un panel flotante
(mismo `PanelSettings`). Pendiente solo verificar legibilidad en Quest (KI-151).

## Resueltos (2026-10-07, reestructura del pipeline)

| KI | Problema | Resolución |
|---|---|---|
| KI-001 🔴 | Logits usados como probabilidades | `ClassificationMath.Softmax` + promedio TTA. Test de regresión. |
| KI-002 🟠 | Hechizo spawneaba en `SystemManagers` | `SpellOutputController` recibe el lienzo: posición + normal + dirección papel→mundo. |
| KI-003 🟠 | Deltas no coincidían con la referencia; sigilos sin semántica | Diccionario como datos (JSON de la referencia) + port fiel de `semanticRules.ts`/`spellBuilder.ts`. |
| KI-004 🟠 | Anillo sin sigilo → inválido silencioso | `GlyphWarnings` con texto, publicado en la UI de diagnóstico. |
| KI-005 🟠 | `active` siempre true | `RingDetector` mide cobertura: cerrado = activo, abierto = preparado. |
| KI-006 🟢 | Rotación manual de signos al norte | Reemplazada por TTA de 8 rotaciones, como la referencia. |
| KI-008 🟢 | Parser JSON casero, campos muertos | `GlyphDictionary` con Newtonsoft; compilador reescrito. |
| KI-009 🟠 | `FindFirstObjectByType` en cada cast, constantes duplicadas | `SpellCaster` referenciado por `PhysicalTool`; parámetros en un solo lugar. |
| KI-010 🟢 | Cursor bloqueado en `PlayerLook` | Sólo `PlatformDetector`; Escape libera el cursor. |
| KI-011 🟢 | Rotación de 90° hardcodeada; `Shader.Find` en runtime | `vrRayPitchOffset` serializado; material `VRPointer.mat` asignado. |
| KI-012 🟢 | Un solo `IUsable` | Usable por mano; la derecha tiene prioridad. |
| KI-013 🟢 | Radio de goma en UV, `GetComponent` por llamada | Radio en metros; bounds del mesh cacheados. |
| KI-014 🟢 | `MouseInputHandler` legacy | Eliminado junto con los botones del HUD. PC y VR usan las herramientas físicas. |
| KI-015 🟢 | Carpetas VFX duplicadas, editor scripts sin menú | Todo en `Prefabs/VFX/`; `HarnessProjectChecks` reemplaza `CheckURP`/`VFXDiagnostics`. |
| KI-016 🟢 | Sin asmdefs ni tests | 3 asmdefs, 44 tests EditMode. |
| KI-017 🟢 | README desactualizado | Actualizado y apuntando a `Docs/`. |
| KI-018 🟠 | **Nuevo:** trazos en UV ⇒ en lienzos no cuadrados un círculo era una elipse para parser y red | `DrawingCanvas.UvToIsotropic`; el caster trabaja en espacio isotrópico. |
| KI-019 🔴 | **Nuevo:** `RedrawSession` llamaba `ClearCanvas`, que vaciaba la sesión ⇒ **borrar o deshacer un trazo borraba todo** | `Redraw()` (sólo textura) separado de `Clear()`. |
| KI-027 🟠 | **Nuevo:** rasterizado distinto al de entrenamiento (centrado, binario, grosor 2 r) | `TensorRasterizer` replica `renderCandidateTensor`: anclado arriba‑izq., 2× + promedio, línea 2 px. 20/20 plantillas reconocidas. |
| KI-028 🟢 | **Nuevo:** Douglas‑Peucker dividía por cero en trazos que se cruzan; trazos cortos compartidos por referencia | Distancia a punto en segmentos degenerados; copia de trazos. Tests. |
| KI-029 🟢 | **Nuevo:** clustering de signos no transitivo | Union‑find. Test. |
| KI-030 🟢 | **Nuevo:** `renderer.material` instanciado nunca se destruía | `DrawingCanvas.OnDestroy` lo destruye. |
| KI-021 🟠 | No había forma de limpiar el lienzo | Trapo (`RagTool`): frotarlo limpia todo y rearma el sello. |
| KI-032 🟠 | Curvas de un glifo leídas como anillo | `RingDetector.IsGlyphCircle` (colas fuera de la banda, trazos que cruzan), de `glyphCircle.ts`. Tests. |
| KI-033 🔴 | **Nuevo:** `Tensor<float>(shape, array)` copia el array entero, así que un cast con menos candidatos que el anterior lanzaba excepción | El buffer mide exactamente el batch. Lo encontró un test end-to-end. |
| KI-035 🟠 | **Nuevo (prueba manual):** sigilo grande partido en sigilo + signos | Ver KI-020. Test `UserCaseTests`. |
| KI-036 🟢 | **Nuevo (prueba manual):** dibujar se sentía lento | Estabilizador por plataforma (PC 40, VR 14) y sensibilidad al dibujar 0.2 → 0.6. |
| KI-025 🟢 | No se usaban las cabezas de pose del modelo | `GlyphClassifier` lee `angle`, calibra con plantillas y da la rotación de cada glifo (test: error < 25° en 7 poses). |
| KI-040 🔴 | **Nuevo (física):** el campo aplicaba aceleración sin límite, y un cuerpo liviano salía a cientos de m/s | Modelo de arrastre hacia la velocidad del flujo, ráfaga acotada, `Respawnable`. |
| KI-041 🟠 | **Nuevo (plan):** el ruido de pose creaba chorros o giros fantasma en sellos simétricos | Zona muerta hacia las clases canónicas + umbral relativo de primitivas (20%). |
| KI-037 🟢 | La succión (pull) atraía cualquier Rigidbody | Solo atrae `IElementMatter` de su elemento (piedra = tierra, lo que arde = fuego); el pull de agua tira un chorro desde un `WaterVolume`. |
| KI-047 🟢 | **Nuevo (M4):** el estanque se armó a y=0 y el piso real está a 0.5 (cubo) | Estanque subido. Ojo al ubicar props: la cara de arriba del `Floor` es y=0.5. |
| KI-056 🟠 | **Prueba manual:** no se podía entrar a la torre sin saltar (el zócalo subía 60 cm en la puerta) | Zócalo cortado en la puerta y bajado a 25 cm; umbral de 5 cm. |
| KI-057 🟠 | **Prueba manual:** el jugador se trababa con muebles y bordes (cápsula de 1 m de ancho, esfera extra, fricción) | Cápsula de radio 0.3, sin la esfera, material sin fricción, subida automática de escalones (≤ 35 cm) y gravedad contra el piso cuando está quieto (no resbala en rampas). Silla y atril fuera del paso puerta → rampa. |
| KI-118 🟡 diferido | F0 incompleto: `PhysicalTool` no llama a `Session.SetOwnerForNewStrokes` con el jugador local, `Rune`/`Stamp.SetOwner` no se llaman desde el contexto, `Stamp.cs` aun usa `Camera.main`, `Movable.IgnorePlayer` ignora a todos los jugadores, `LocalPlayerContext` lee las manos por reflexion (si se renombran `rightHoldPoint/leftHoldPoint` quedan null en silencio), `Revision` no sube con cambios directos sobre `Strokes` (llamar `MarkChanged()`), `TryGrab` no valida rango ni estado (queda para el servidor) | Cerrar al empezar F1/F2. |
| KI-119 🟡 | F2: un cliente que camina contra una caja la encuentra como una pared (los cuerpos de los clientes son cinematicos), lo creado durante el juego (reposicion, hechizos, reciclaje) no se replica todavia, VR sin probar en red, y el avatar remoto no tiene colision | F3 (hechizos) y F4 (suministros) replican lo creado; empujar por caminata necesita simulacion local con reconciliacion (decidir en F5/Duelo). |
| KI-120 🟡 | F3: la union de mitades y de runas crean lienzos en juego que no se replican (el resto queda en blanco en los demas); la tinta se descuenta en el cliente (el servidor no la valida: hace falta para PvP); los hechizos de otros no muestran el brillo de carga; la cristalizacion de cuerpos la aplica solo el anfitrion (sin tinte en los clientes) | Cuerpos y lienzos creados en juego con el mismo mecanismo de `NetSpawn`; tinta del servidor en F5. |
| KI-121 🟡 parcial | F6: charcos, inundaciones e hielo ya se replican (`NetEffectsSync`); sigue sin replicarse cristalización y rotura de objetos (solo las ve bien el anfitrión); `HarnessNetEconomy` (2 jugadores no agotan los suministros) sin correr; el fuego del pasto se actualiza cada 0,5 s en los clientes | Replicar esos efectos como estado del anfitrión (como `NetReactiveSync`) si molesta al jugar. |
| KI-122 🟡 | F5: el daño por hechizos entre jugadores no se probó a mano (el harness usa daño directo); las coberturas solo se rompen con hechizos (no con impactos de objetos); la tinta coop es opcional y el cliente no ve su saldo; sin IA ni compensación de latencia (ADR-035) | Probar a mano con dos personas, coberturas destructibles, IA (D2), balance con 4–6 partidas. |
| KI-123 🟡 | Tanda de la prueba manual (signos con efecto, tierra, tutoriales nuevos): **sin probar a mano** (solo harness); Wall Breaker no rompe árboles ni el terreno; los elementos visuales de la torre (techo, vigas, adornos) no se cortan con las paredes y pueden quedar flotando; Crush en fuego/agua/viento solo rompe objetos reactivos y suma daño; Repetition rebobina objetos, no el pasto quemado; el barquito aún puede quedar trabado si lo empujan contra el borde con muy poco impulso | Probar a mano y ajustar números (`RockMath`, `MagicField`). |
| KI-124 🟡 | Reconocimiento: el círculo se relajó (ver `RingDetector`) pero la confusión de luz o glifos raros con «viento especial» no se tocó: hay que medir | Jugar y juntar sellos mal leídos (`persistentDataPath/Sellos`) → `Tests/Fixtures` con `expect`. |
| KI-125 🟡 | `GrassFire.cs` (comentario de la clase, línea 14) dice que «desde maxGenerations en adelante ya no propagan», pero el código solo deja de contagiar cuando `g > MaxGenerations` (una celda con `g == MaxGenerations` todavía contagia) | Decidir cuál es el comportamiento buscado y alinear comentario o código (cambiar el código cambia el balance del fuego y los defaults del Laboratorio). |
| KI-126 🟡 | Laboratorio: la zona de viento (`LabWindZone`) no es un `MagicField`: no apaga velas (`WindCone.SnuffExposureAt`) ni la ve el `Flutter` (ADR-038) | Si molesta, una interfaz común `IWindSource` (fuera del plan). |
| KI-127 🟡 | Laboratorio en WebGL: el registro CSV queda solo en memoria (no hay archivo accesible ni botón de exportar) | Exportar con descarga por `.jslib` si hace falta en el build web. |
| KI-128 🟡 | Laboratorio: falta la fase 3 (fuente de agua con caudal y multiplicador de fuerza del próximo cast); el botón/ancla de la fuente existe pero `Materialize(Fountain)` no hace nada. El parche de fuego no se puede borrar (el pasto quemado vuelve solo con el reinicio): un parche nuevo espera a que el anterior se apague | Fase 3 de [[LABORATORIO_PLAN]]. |
| KI-129 🟡 | Laboratorio **sin probar a mano** ni en VR (solo harness): tamaño de los textos y separación de las placas para el rayo del Quest, rendimiento del overlay con 32 etiquetas, ubicación de la mesa y de las anclas (verificada solo contra la geometría del mapa) | Probar en PC y Quest; medir el overlay con el Profiler; ajustar a mano (`MapLayout` conserva lo movido). |
| KI-130 🟡 | Laboratorio v2 **sin probar a mano ni en VR**: sensibilidad de perillas (320 px de mouse, 200° de muñeca = todo el rango), tamaño del texto de 2–3 cm, lag de gafas sin medir con el Profiler, `recordSeals` se apaga por reflexión provisional en `LabSealBench`, los lanzamientos del banco también llegan a Discovery/audio, la RenderTexture del papel no cambia de resolución con el tamaño | Probar en PC y Quest; agregar setter público en `SpellCaster`; `Lab_DialPanel/Lever/PlateMinus/PlatePlus` quedan sin uso. |
| KI-131 🟡 | Laboratorio v3 **sin probar a mano ni en VR**: legibilidad real del texto, pose «Piso» a 2 cm del suelo (el pasto puede taparla), espejo del atril no invertido, pestañas ↺ de 8 cm, `StampArea` y rutas siguen en el campo viejo, el pasto no se limpia en el entrenamiento nuevo, aplanado junto a la cabaña sin revisar a ojo | Probar en PC y Quest; ajustar según lo visto. |
| KI-135 🟡 | Mapa de la torre v2 **sin probar a mano ni en VR**: vista completa con Tab (`SurfaceFocus.ShowPanel`: distancia según el campo de visión real, a 90 % de la vista; clic en los marcadores con el cursor), tamaño real de la leyenda nueva. Desde la v5 el mapa **no** teletransporta (se quitó el viaje) y en VR no tiene vista completa: se lee apuntando con el rayo en la pared. La cabaña 1 y el puesto de suministros se mudaron al norte a sus sitios preferidos: si `MapStructures.Find` los corre por desnivel, `StructureSitesPinTests` falla y hay que fijar lo que reporta «[Estructuras] posiciones». Mover el entrenamiento a (16, −46) puede cambiar el frente elegido del laboratorio (`LaboratoryFront` usa `TrainingKeepOut`): lo fija `LaboratoryFront_IsUnchanged`. Queda huérfana la malla `Art/Generated/TowerMap_Marker_cabin-south.asset` (la cabaña ahora es `cabin-north`). | Probar con teclado/mouse y en Quest; correr los tests EditMode tras `MapBuilder.Build()`. |
| KI-137 🟡 | Laboratorio v4 **sin compilar ni probar a mano ni en VR**: banco en arco (¿se entra por el hueco de atrás? los paneles no tienen colisión sólida), orientación del atril de dibujo y de los iconos de las grillas (Y de `TemplateStrokes`), dibujo en PC con la vista congelada (cursor por delta de mouse, 0,9 mm/px), alcance real de 0,7 m en Quest, legibilidad del copete a 1,8 m, 3 luces reales en Quest, `LabFieldSlot`/aro con MaterialPropertyBlock sobre el material de vértices, cajas movidas por teletransporte (pueden empujar otras), `MinControlPitch` bajó a 0,22 m. Reinicio por grupo sin botón (queda la API). | `MapBuilder.Build()`, tests EditMode y `HarnessPlaySmoke`; capturas del banco; probar en PC y Quest. |
| KI-138 🟡 | Laboratorio v5 **sin compilar ni probar a mano ni en VR** (reemplaza la parte de banco de KI-137): (1) el atril es un lienzo normal y **gasta tinta** de la lapicera como cualquier lienzo (no hay forma de eximir un lienzo sin tocar `PhysicalTool`); (2) en red sus trazos se replican como los de cualquier lienzo (`NetCanvasSync`) aunque el banco no hace nada en red; (3) un anillo cerrado a mano deja el atril en fase «gastado» (compuerta `ISealGate`), «Borrar dibujo» lo vuelve a «dibujando»; (4) `CanvasJoinSystem` podría unir el atril con una hoja que se acerque; (5) con los 0,7 m de alcance y controles de 9 cm el frente no entra en 100°: los laterales giran ±63° y la pestaña de afuera queda a ~87° (al costado, nunca atrás), por eso cada lateral tiene 4 páginas; (6) la pantalla «Vas a lanzar» queda a 0,89 m del ojo (≤ 0,9 m) con un ojo a 1,6 m: más alto, más lejos; (7) las páginas arrancan todas activas un frame (para enlazar los controles y armar las grillas) y la grilla de una página que se muestre después se arma recién al verse; (8) el cartel de la entrada (`Sign_Lab`) mira a `MapBuilder.TowerOrigin()`; como hoy la torre queda adelante a la derecha (del lado de la pista), va junto a la esquina de la pista de ese lado: revisar con captura que se vea al llegar y no choque con estacas ni banderines. | `MapBuilder.Build()`, tests EditMode (`LabV5Tests`) y `HarnessPlaySmoke` (bloque Lab v5); capturas de la consola desde el punto de pie; probar en PC y Quest. |
| KI-140 🟡 | Laboratorio v6 (parte B) **sin compilar ni probar a mano ni en VR**: (1) las alas (0,96 × 1 m, 65°, giradas 30°) están a ~0,92 m del punto de pie y sus esquinas lejanas a hasta 1,5 m: se alcanzan con el rayo/mouse y girando, no con el brazo (el centro sí está a ≤ 0,9 m); (2) 5 columnas por fila obligaron a plaquitas de 15 cm y controles con collider de 12 cm pero **visual de ~9 cm** (no 12 cm); (3) la fogata en (−14,5; 11,5) y su claro de vegetación no se miraron en el mapa (puede caer en agua o pendiente: `CheckFirePit` solo mide distancias); (4) estacas con el número de ~15 cm de cuerpo y 6 mm adelante de la chapa: verificar a 3–8 m sin parpadeo; (5) `LabLensGate`, `LabLensCounters`, `LabPageSet` y `LabPageTab` quedan como código muerto (se borran al cerrar la parte A). | `MapBuilder.Build()`, tests EditMode (`LabV5Tests`, `LabPanelLayoutTests`), `HarnessPlaySmoke` (bloque Lab) y capturas desde el punto de pie en PC y Quest. |
| KI-149 🟡 | Rework del mapa (pasos 8b, 9, V, 11, 11b; 2026-11-26/27) **sin probar a mano ni en VR**: (1) portal del Archivo: si la identidad con agua se lee como viento (KI-105); (2) la flecha «Archivo» del poste del Nexo tapa en parte a «Lago» desde algunos ángulos; (3) vida en Libre sin barra en el HUD (solo avisos) y daño real del fuego al jugador sin medir; (4) dos huecos sin camino en el circuito (atalaya y cueva); (5) rendimiento en Quest de faroles, estandartes y postes. Quien saltea el tutorial ve latir la torre en el tablero hasta leer un tomo | Recorrer [PRUEBA_MANUAL_MAPA](PRUEBA_MANUAL_MAPA.md) y ajustar. |
| KI-148 🟡 | Archivo **sin probar a mano ni en VR**: (1) los arcos no coinciden con el plan porque `ValleyShape.Paths` no tiene camino Archivo→fuego (fuego sale por el camino sur) y el de viento sale por detrás del almacén de lienzos: viento queda como mástil, no como arco; (2) las 4 tiendas forman un arco a ~13 m con la parte de atrás (tablones lisos) hacia afuera: de lejos se ven de espaldas; (3) el vano de entrada queda a 82° y no a 84° (para dejar libre el camino de viento); (4) ~~el portal al Nexo (paso 8b)~~ hecho 2026-11-26; faltan los lomos de los estantes y el libro «Primeros hechizos» faltan; (5) ~3700 triángulos estáticos, medir en Quest; (6) el sentido de las caras (vigas, bordes) se revisó a ojo: buscar caras negras al probar | Probar a mano, ajustar `MapStructures.Archive.cs`; decidir si se agregan caminos a ValleyShape.Paths. |
| KI-147 🟡 | Campos de fuego y viento **sin probar a mano ni en VR**: (1) que las veletas y mangas giren con el viento mágico (flecha de 0,35 kg con `HingeJoint`: puede hacer falta más masa/menos roce, o más empuje); (2) el signo de los límites de la bisagra de las mangas; (3) los blancos de fuego usan el perfil `Arbol` (contagian calor a lo cercano, ignición 2,2: puede costar encenderlos); (4) los blancos de fuego miran a 18 m del Archivo y el fuego dispersado puede llegar al pasto de ese lado; (5) el centro del claro de ceniza queda sin ceniza para poder dibujar en el piso (la tinta queda a 6 mm); (6) los títulos de los carteles usan `<color>` de TMP; (7) los atriles de ambos campos están vacíos hasta el paso 7 | Probar a mano, ajustar números en `MapStructures.FireField.cs` / `.WindField.cs`. |
| KI-117 🟡 diferido | Hechizos nuevos: libros colocados en el mapa y pista visible en el grimorio, pero sin ver en pantalla; el test de validez usa el pipeline sintetico (sin ONNX), no el reconocimiento real de los trazos; layout de la pagina Pausa del grimorio sin ver en pantalla | Colocar libros en `MapStructures`, UI de silueta con pista, captura del grimorio. |
| KI-116 ✅ resuelto 2026-10-09 (verificado por Ale) | Mitades apiladas con hueco (arriba/abajo, 0,04 m): la union ocurre pero el sigilo partido por la prueba queda invalido (solo se verifica apilado pegado); el arco del 55 % puede salirse del papel unos mm | Probar a mano con dibujos reales. |
| KI-115 ✅ resuelto 2026-10-09 (verificado por Ale) | Estructuras: no se probo a mano la rampa de la torre de vigia (30 grados), las zapatas sobre el terreno (malla de 2,5 m) ni el portal del estudio (pegado a las mesas, sin cartel); pasto asomando en el circulo de piedras y el santuario | Probar y ajustar `MapStructures`. |
| KI-114 🟡 diferido | Portales: las identidades se anotan por libros (informativo, ADR-036); sin animacion ni luz al abrir; solo viaja el jugador local; `minConfidence` 0,35 inventado; en un build `portals.json` hay que asignarlo como TextAsset | Aprendizaje por libros y VFX en el bloque siguiente. |
| KI-113 ✅ resuelto 2026-10-09 (verificado por Ale) | Reposicion: `WorldObjectBudget` no cuenta por jugador y protege por la camara principal; `Rune.NotifyExhausted` mantiene su texto viejo (conviven dos avisos); la runa entregada nace con el desgaste de su plantilla | Ajustar al hacer multijugador. |
| KI-112 ✅ resuelto 2026-10-09 (verificado por Ale) | Circulos anidados: cerrar un interior antes de que exista el exterior lo lanza como sello normal; `SealAnnotations` recibe un `SealAnalyzed` por interior (solo se ve el ultimo); un compuesto ocupa N lugares del limite `maxActive` (6); dos runas compuestas que se fusionan solo usan el interior mayor | Probar a mano y decidir. |
| KI-111 ✅ resuelto 2026-10-09 (verificado por Ale) | Pistas «V: cambiar tinta» sin agregar en la pluma y el tintero; etiqueta del slot de tinta activo pegada al borde inferior | Agregar las pistas (PhysicalTool/PlayerInteractor) y revisar la HUD en pantalla. |
| KI-109 🟡 diferido | Agua: una gota que pasa sobre un balde en el aire no lo llena si no entra por la boca; no se pasa agua de un recipiente a otro; el balde viejo conserva el disco de agua fijo hasta regenerar el mapa | Revisar al probar a mano. |
| KI-108 🟡 diferido | Viento: no dispersa vapor ni humo de particulas ajenas; sin coeficiente de arrastre por material (Cd = 1) | Hace falta fuerzas externas en los sistemas o `MaterialProfile.drag`. |
| KI-107 🟡 diferido | Cristal: un objeto con `Health` cristalizado sigue recibiendo dano (solo se protege `ElementReactive`); esfera de alcance es una esfera primitiva (revisar en Quest) | Ligar `Crystallized` a `Health`. |
| KI-106 🟡 diferido | Roca: no rompe sellos por impacto fisico (`SealBreaker` solo reacciona a mojado e incendio); su dano de impacto depende solo de la masa | Agregar rotura por impacto si se quiere. |
| KI-105 🟡 | El modelo confunde a veces agua y viento (centros parecidos). Se probo un desempate por chamfer ponderado: con ruido/rotacion/escala simulados acierta 77-87 % con peso uniforme y **empeora (60-63 %) al pesar los costados**, asi que no se integro. Diferencias reales: agua = 3-4 trazos con dos lazos laterales cerrados; viento = ~9 trazos con barras rectas cortas a los costados | Hace falta datos etiquetados: cuando ocurra, copiar el sello de `persistentDataPath/Sellos` a `Tests/Fixtures` con `expect`; con ~20 casos se puede afinar un desempate por estructura (cantidad de trazos rectos cortos) o reentrenar el modelo en la referencia. |
| KI-104 ✅ | WebGL en itch.io (equipo de la usuaria): no se ven la tinta, los lienzos y partes del grimorio; no se reproduce en el navegador de prueba | Pedir navegador, GPU y consola F12; probar con el build de diagnostico; `half`→`float` aplicado como medida preventiva. **Resuelto 2026-10-09** (confirmado por Ale; el cambio `half`→`float` bastó). |
| KI-103 🟡 | WebGL: el reconocimiento corre en CPU (con TTA x8) y no se midio su latencia; el cursor se captura con un clic y ESC lo libera; sin probar en moviles | Medir en el navegador; si tarda, `useRotationTta=false` en WebGL. |
| KI-102 🟡 | Los VFX nuevos (tierra con mallas y colision, trails de viento) sin medir en Quest | Medir en M7; `ElementLook.maxParticles` y `trails` los limitan. |
| KI-101 🟡 | El menu principal usa la fuente por defecto (sin serif libre); a resoluciones chicas los subtitulos se leen mal; no hay configuracion de teclas ni Duelo | Fuente serif (KI-093) y probar a pantalla grande. |
| KI-100 🟡 | Remolino y Abanico de viento sin probar dibujados (HarnessSeals no tiene giro); agua de cerca parece burbujas | Probar a mano y ajustar. |
| KI-099 🟡 | **Prueba manual:** TAB no es descubrible; textos del grimorio pisados (clic der.+mouse, sticks VR); sigilos del libro de baja calidad y velocidad desigual; 16 de 20 glifos conocidos al inicio; libros sin numerar ni brillo; el libro de elementos no explica Fuego; rueda con doble funcion pincel+cuaderno; HUD con textos cortados/mayusculas; sellos incluyen el circulo | Implementado en la Fase 1 (sin probar a mano); pendiente verificar en Play. |
| KI-098 🟡 | **Prueba manual:** spawn fuera de la torre, puerta no interactuable, pocos objetos movibles/lienzos, torre sin recorrido de experimentos | Fase 2 de `PLAN_SEXTA_TANDA.md`. |
| KI-097 🟡 | **Prueba manual:** sin menu principal; VFX de tierra feo, agua/viento mejorables | Fase 3 de `PLAN_SEXTA_TANDA.md`. |
| KI-095 🟡 | UI Toolkit en pantalla no se ve en VR (KI-054 sigue abierto); el grimorio 3D y el lector de libros son solo PC por ahora | Resuelto en código (HUD, menú, lector y HUD de duelo comparten el `PanelSettings` de `VrUiPanel`); falta verlo en Quest (KI-151). |
| KI-094 🟢 | `AudioDirector` no aplica los volumenes de Musica y Efectos del grimorio (solo el general via `AudioListener.volume`) | `AudioDirector` aplica `GrimoireOptions.MusicVolume`/`EffectsVolume` y refresca musica y viento al cambiarlos. |
| KI-093 🟢 | Las fuentes de la HUD son las por defecto de UI Toolkit (no hay serif redistribuible en el proyecto) | Resuelto (2026-12-10): **Lora** (serif, OFL; `Art/Fonts/Lora-Regular.ttf` + `OFL-Lora.txt`, con acentos, ñ, ¿ ¡ y «») ya se usa en libros, grimorio, carteles y títulos del menú (`Resources/Fonts/Lora SDF` para TMP y `UI/Fonts/Lora UITK` para UI Toolkit, `-unity-font-definition`); Nunito (OFL) en el resto. No hizo falta bajar otra. |
| KI-092 🟢 | **Prueba manual:** HUD enorme y fea, miniaturas invisibles, avisos grandes | Nueva HUD UI Toolkit: barra de 3+1 slots con miniaturas 3D, contexto con teclas, avisos compactos arriba a la derecha. |
| KI-091 🟢 | Agarrar un lienzo lo mandaba al inventario y no se podia rotar | Todo lo agarrado con E se arrastra (`ObjectMover`); el lienzo se rota, se da vuelta, se dibuja y se fija con V. |
| KI-090 🟢 | El grimorio solo se agarraba por abajo y la barra lo tapaba | Se agarra de cualquier parte (trigger tras los botones, cinematico conducido por el movedor); abre mas arriba/lejos. |
| KI-089 🟢 | Libros de la biblioteca "se leian" sin verse | `BookReaderUI`: lector a pantalla con paginas y boton "Aprender este conocimiento". |
| KI-088 🟢 | Luz violeta en la torre, tintero/goma fuera del escritorio, piso 2 vacio, columnas de la terraza en el aire, lienzos flotantes | Luces quitadas, herramientas dentro de cada mesa, taller de alquimia en el piso 2, columnas solo sobre piso firme, sin lienzos flotantes. |
| KI-087 🟢 | Reiniciar el mundo no reponia algunas cajas; herramientas que se perdian bajo el terreno | `EnsureRespawnables`, reinicio suelta lo arrastrado, `Respawnable` revisa objetos bajo el terreno o a mas de 150 m. |
| KI-086 🟢 | Piso quemado con discos en cuadricula y llamas blancas | Ceniza organica por shader global (`_GRASS_BURN` en StylizedLit) y llamas bajas naranjas. |
| KI-085 🟡 | Contorno cartoon por pantalla (`OutlineRendererFeature`) sin probar en Quest | Medir en M7; se apaga con `_OutlineStrength` = 0. |
| KI-084 🟢 | Cuadernos de una sola pagina | `NotebookPages`: 10 paginas, la rueda las pasa. |
| KI-083 🟡 | Mover a distancia (G), zoom (X), grosor 1-4 y tumbarse (Z) no tienen test automatico (solo se verifico la logica en el editor) | PlayMode en M7. |
| KI-082 🟢 | **Prueba manual:** reiniciar el mundo no limpiaba los lienzos ni reponia lienzos flotantes y estampas | `MagicWorld.ResetWorld` borra todos los lienzos; `Respawnable` repone tambien lo flotante; `IResettable` (lienzo, estampa). |
| KI-081 🟢 | **Prueba manual:** un fuego basico quemaba todo el mundo | `GrassFire` con decaimiento por generacion (0,78) y tope de 9, menos probabilidad y calor; arboles mas dificiles de encender y de contagiar. |
| KI-080 🟢 | **Prueba manual:** V ponia el grimorio a pantalla en vez del lienzo | El grimorio usa B; V es solo del lienzo. |
| KI-079 🟢 | **Prueba manual:** sellos muy chicos se leian mal | `SpellCaster.Clean` agranda los dibujos chicos alrededor de su centro (`SpellIR.analysisBoost`); las anotaciones lo deshacen. |
| KI-078 🟢 | **Prueba manual:** el caballete tenia el lienzo mal acomodado | Geometria coherente: el lienzo se apoya en el plano de las patas delanteras con su misma inclinacion. |
| KI-077 🟢 | **Prueba manual:** el aviso "[Clic] Menu" sobraba sobre los botones del grimorio | Los botones de clic no muestran aviso. |
| KI-076 🟢 | **Prueba manual:** el panel de depuracion estaba siempre visible y los avisos del juego iban ahi | Panel oculto por defecto (F3); los avisos salen como toasts (`InteractionPromptUI`). |
| KI-075 🟢 | **Prueba manual:** los botones del grimorio se apretaban con E | Ahora con clic (`IPressable.PressWithClick`); la ayuda dice "[Clic]". |
| KI-074 🟢 | **Prueba manual:** las estampas no funcionaban (cargarlas era confuso y, sobre el piso, el sello no se leia) | Boton "Cargar en la estampa" en cada glifo; la estampa crea su propia calcomania chica (el anillo tiene un radio minimo relativo al lienzo); estampar sobre el entorno; un boton delante ya no deja dibujar detras. |
| KI-072 🟡 | Los pinos arden pero quedan en pie carbonizados; el pasto quemado se dibuja con discos oscuros (no desaparecen las briznas) | Mejorable con una malla de pasto por parcelas que se pueda ocultar. |
| KI-071 🟢 | **Prueba manual:** sellos grandes en el piso se cortaban y no se detectaban | Las calcomanias medían 1,2 m; ahora 3,4 m (piso), 2,6 m (torre) y 2 m (plataforma). |
| KI-070 🟢 | **Prueba manual:** la tinta del piso se veia azul | La calcomania usa la tinta oscura del papel. |
| KI-069 🟢 | **Prueba manual:** estampas, libro y cajas no se podian apuntar con E | La mascara del rayo de interaccion era solo Canvas+Interactable (192): ahora todo salvo Ignore Raycast (`InteractionSetup.FixInteractMask`). |
| KI-068 🟢 | Con una pluma en la mano no se podia agarrar nada que prefiriera esa mano (estampas) | Agarrar siempre intercambia: suelta lo que haya en esa mano. |
| KI-067 🟢 | Los caballetes tenian el lienzo al reves y recto | Orientacion calculada con LookRotation: inclinado ~15 grados hacia atras. |
| KI-066 🟢 | Papeles sueltos y cuadernos quedaban flotando sobre las mesas (sin gravedad) | Gravedad activada en los no flotantes. |
| KI-065 🟢 | **Prueba manual:** el cielo se veía marrón | La cámara de PC tenía el fondo en color liso; ahora `Skybox` (lo fija `MapBuilder`). |
| KI-064 🟢 | **Prueba manual:** no se podía pasar de página en el grimorio | El rayo chocaba con lo que se llevaba en la mano (papel trigger) y con volúmenes; ahora ignora lo llevado y los triggers inútiles y hay flechas / rueda. |
| KI-063 🟢 | **Prueba manual:** los lienzos siempre caían boca abajo | Soltar apoya o flota; arrojar aterriza cara arriba (ADR-028). |
| KI-062 🟢 | Las piedras de impacto y la placa emitían hacia abajo (la cara visible del lienzo es -Z) | Rotación corregida: cara hacia arriba. |
| KI-061 🟡 | Sin test automático de agacharse, correr, arrojar ni del modo de escritorio (solo se verificó la lógica en Play con llamadas directas) | Probar a mano; pasarlo a PlayMode en M7. |
| KI-060 🟡 | Las calcomanías de tinta no tienen anotaciones ni pulso de "preparado" como el papel, y las estampas no estampan sobre ellas | `SealFeedback` y `Stamp` solo buscan lienzos de la capa Canvas con material de papel. |
| KI-059 🟢 | `SplitJoin` (sello partido en dos objetos) | `SplitSealHalf`: al juntarse lado a lado 0,4 s se fusionan los trazos en un lienzo temporal y se lanza con `SpellCaster.Cast`. |
| KI-073 🟡 | Los sellos partidos solo juntan en horizontal (B a la derecha de A, misma cara); no hay unión vertical ni de más de dos piezas | Ampliar `SplitJoinMath` si hace falta. |
| KI-058 🟢 | **Prueba manual:** el dorso de los lienzos no se veía | `Canvas.mat` de doble cara. |
| KI-055 🟢 | **Nuevo (M6):** los textos de ayuda ("Agarrar …") se armaban en cada frame al mirarlos (GC por frame) | Se arman una vez y se guardan. |
| KI-052 🟠 | **Prueba manual:** no se podía subir al segundo piso: la cabeza chocaba con el piso de arriba (2.0 m libres, el jugador mide ~2.1) | Hueco del piso mayor: 3 m libres en toda la rampa (medido con rayos: mínimo 2.98 m). |
| KI-053 🟢 | **Prueba manual:** las hojas soltadas quedaban suspendidas y de pie (gravedad apagada desde el laboratorio) | Al soltar, gravedad + frenado del aire + torque que las acuesta. Papeles fijos (pared, escritorio) ya no se agarran. |
| KI-050 🟢 | **Nuevo (M5):** la cascada quedaba tapada: en laderas empinadas la malla del terreno se aparta varios metros de la altura teórica | La cinta sigue la malla real (raycast contra `Terrain`). |
| KI-045 🟠 | **Nuevo (M4):** el calor de lo que ardía crecía sin tope y el agua se evaporaba antes de apagarlo | Tope de calor (2× ignición) + test `Water_ExtinguishesALongFire_StillUnderFire`. |
| KI-250 🟢 | **Nuevo (espejo30):** en PC el espejo no mostraba la mano del jugador, ni lo agarrado, ni cajas tiradas frente al vidrio | Causa: el espejo falso solo copia cuerpos registrados; lo agarrado/suelto no cuelga del cuerpo y la mano vacía del cuerpo colgaba al costado. Ahora `MirrorSubjects.Held` + barrido de cuerpos físicos y el cuerpo sigue la muñeca de primera persona. Falta ver en el Quest. |
| KI-046 🟢 | **Nuevo (M4):** el reinicio movía cuerpos cinemáticos (herramienta en la mano) | `RespawnAll` ignora cinemáticos. |
| KI-031 🟢 | **Nuevo:** suelo detectaba triggers (lienzo sostenido) | `QueryTriggerInteraction.Ignore`. |
