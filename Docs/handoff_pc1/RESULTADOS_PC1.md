---
tags: [handoff, coordinacion]
---
# Resultados de la PC1

Lo escribe la PC1 (RTX 3080) después de cada corrida; la PC2 lo lee al hacer `git fetch`. Formato y reglas en
[ORQUESTADOR_PC1.md](ORQUESTADOR_PC1.md). La más nueva arriba.

## 2026-12-09 — builds intermedias 2 a 4 (main 2d9a2e7b)

- **Intermedia 2:** mapa regenerado con el reflejo del espejo (`[Espejo] WhaMirror` salió en el Build) y Apply Lighting (`a420f774`). EditMode
  1647/1647. No se buildeó: llegó la 3.
- **Intermedia 3:** sin Build del mapa. EditMode 1663/1663; Quest en ALPHA, build 1579334765264093.
- **Intermedia 4:** EditMode 1693/1693. Quest en ALPHA, build 1579405038590399 (APK de 100,1 MB). WebGL, PC y bots **no** se rearmaron: con
  opt-faseB-red2 no pueden jugar en red con esta build hasta rearmarlos.
- **Smoke de la 4:** el bloom pasa (post-vr19). **FAIL nuevo: «VR: el cuerpo no empuja lienzos ni atriles (KI-193)» → el jugador empuja la
  hoja del piso 12,1 cm.** Probable opt-faseB-fisica2 (el jugador atraviesa los escombros: matriz de colisión): para la PC2. Siguen los
  conocidos: contorno A2, vista de frente de `Easel_Door_Canvas`, bolos con el sello, molino y jardín de viento (alternan entre corridas).
- En este editor `EditorApplication.delayCall` se traba (había 60 pendientes): los harness y el Build del mapa se llamaron directo por MCP.

## 2026-12-09 — main 45ff2f04 (build intermedia: tandas 16 física, 17 y 18 parcial, puntos 134–147)

- **Merge** en PC1 (`e3ae2f27`): solo hubo conflicto en `CHANGELOG.md` y `KNOWN_ISSUES.md` (se dejaron los dos lados). Compila limpio.
- **Mapa:** `MapBuilder.Build()` + `Apply Lighting` en 68 s, sin errores en consola. Se commitearon la escena, `Art/Generated`,
  `MapBaseline.json`, `SpellRock.mat` y los cinco `Stylized*.mat` que pide sin-celshading (`c1f67b24`).
- **EditMode:** 1605/1606. Falla solo `BodyTurnMathTests.SmallHeadTurn_BodyStaysUntilDwell` (multiplayer6, el del punto 134).
- **Smoke:** los FAIL de «avatar local» (cabeza −100 cm, pierna 180°) y del editor de personaje (pelo, cara, capa y piel en False) eran del
  chequeo: multiplayer6 puso el cuerpo bajo `CuerpoGiro` y el smoke buscaba `AvatarLocal` como hijo directo. Arreglado en `656865df`; en
  Play la cabeza queda a 10,9 cm y todo el editor de personaje en True. Siguen los FAIL de antes: arte A2 (contorno, Read/Write de opt-mapa),
  vista de frente de `Easel_Door_Canvas`, bloom adaptativo (target Android), bolos, molino (giro 0), jardín de viento y vidrio (vida 100→90).
- **KI-235 (PC1):** «mesa invisible» y dibujo en el aire en la torre. Eran calcomanías de tinta con collider sólido que quedaban flotando
  al romperse o moverse el mueble (la mesa de trabajo es inscribible por la torre y se rompe). Ahora son trigger, siguen a su superficie y
  se borran si el collider se apaga (`d9c6cf32`).
- Capturas y RunCommand de los puntos 136 y 137: pendientes, como dice `PC1_PENDIENTE.md`.

## 2026-12-09 — main 4853a7fa (fase A de optimización y tanda 16, puntos 125–133)

- **126 Mapa regenerado.** `[Legibles] 1007 mallas generadas en la escena; sin Read/Write: 855 (49,6 MB); legibles: suelo 1 (3,1 MB); fuego 93 (5,1 MB);
  MeshCollider 32 (2,8 MB); Breakable 21 (7,3 MB); puesto del bazar 5 (1,6 MB)`. `[Follaje] 43 LeafLoose sin sombra`. `[Suavizado] 20 mallas`.
- **127 Menús de opt-assets.** Audio y UI Toolkit OK. «Completar glifos» fallaba en CaveatBrush, Nunito y Lora SDF («no se encontro la fuente
  original»): los atlas estáticos tienen `m_SourceFontFile` vacío y solo el GUID. `FontBuilder` ahora presta la fuente por GUID mientras agrega
  los glifos y la vuelve a sacar (el .ttf no entra al build). Resultado: 5 glifos (≥≤‹›•) en cada una. Los `.uss` del menú solo cambian la fuente
  por la versión «UITK» pre-poblada: revisado.
- **EditMode:** 1540/1540.
- **133 Smoke** (editor en Android): verdes «flotantes 3/3 fijados … caja de ejemplo apoyada True» y «agarre de cerca con la mano encima del objeto».
  FAIL:
  - `arte A2`: «contorno False». El chequeo lee las tangentes de la malla de las baldosas y opt-mapa le sacó Read/Write: es el chequeo, no el juego.
  - `VR: la vista de frente`: «Easel_Door_Canvas: un rayo desde los ojos no le pega (no se podria dibujar)». **Nuevo**, para la PC2.
  - `KI-204 molino`: «giro max 0,0 rad/s, balde 0,00 m». **Antes giraba (15 rad/s)**: ¿opt-batcher A11, reactivos quietos sin repintar?
  - `KI-203 bolos`, `KI-204 jardín de viento`, `vidrio de la terraza`: los mismos de antes (física).
  - `bloom adaptativo` y 3 errores de RenderPass (Blit/UIToolkit 784×677 vs 1920×1080): por el editor en Android.
- **125, 128–132** (mediciones con Profiler, Frame Debugger, OVR Metrics y bots) no se hicieron en esta pasada: se priorizó la build de Quest.

## 2026-12-08 19:40 — main e55afe19 (tandas 11–13; escena regenerada en bfb30883)

**Builds:** Quest de `d7af3dc1` en Meta ALPHA (build 1578782925319277). El APK real pesa 98,8 MB; el anterior, 97 MB. Los «1774 MB» eran el
`tamano` sin comprimir (punto 78: sin recorte, no hace falta). WebGL no se publicó: lo corté en el enlazado después de 30 min de `wasm-ld`.
Está en `wasm=RuntimeSpeedLTO il2cpp=Master`; conviene una opción más rápida para iterar.
**EditMode:** 1410/1410 (`rune.paper` ya pasa). **Smoke:** 1 FAIL, «bloom adaptativo», porque el editor estaba en Android (renderer Mobile,
sin la feature): no es un bug. Tanda 11 (punto 68): verde. El resto del smoke de la tanda 11 queda para cuando Tamara termine de probar VR.
**Menú (ui-menus):** el rediseño está en `98d6d2ef`. Los ajustes de gráficos (REPARTO, punto 2 de la PC1) siguen en la sesión `ui-menus`.
**Editor:** `Initialize XR on Startup` (Standalone) quedó **apagado a propósito y sin commitear**, porque al entrar en Play abría Meta Link
en el visor de Tamara mientras probaba. Se vuelve a prender cuando ella termine.

### Revisión visual (REPARTO, punto 3 de la PC1) → para la PC2 (punto 7)

- **Árboles con hojas viejas** (solo material `Stylized`, sin `StylizedFoliage_*`), en `Map/Trees`:
  - 10 `Oak` en (-61,0,15), (-56,0,19), (-50,0,10), (-51,0,18), (-28,0,26), (-14,0,58), (-9,0,57), (0,0,60), (-2,0,64) y (46,0,24);
  - 2 `Birch` en (-56,0,-7) y (-42,0,8).
  - Los 137 `Pine` también son solo `Stylized`: no tienen versión de Lucio.
- **Mallas low poly para suavizar:**
  - `Rock_0..3`: 96 vértices y 32 triángulos, facetadas; 39 instancias en total (15, 10, 8 y 6);
  - `WindGarden_Rock_0..5`: 72 vértices y 24 triángulos;
  - `Tut_Earth_CrushRock`: 126 vértices y 42 triángulos.
- **Suelo con manchas grises**, que puede ser el «troceado»: captura `Docs/Capturas/revision/suelo_manchas_grises.png`, desde afuera de la
  torre (6,7,22) mirando al noreste. Son zonas del terreno hundidas unos 20 cm (y≈-0,2) y pintadas de gris lavanda, en `TerrainCol_12_13`,
  `TerrainCol_12_12` y `TerrainCol_14_13`, entre (15..40, 24..35). Se ven igual en edición que en Play, así que es el Build y no `SoftGround`.
  Sospecho de cráteres o charcos del Build sin pasto ni textura.
- **Pasto flotante:** con raycast a todas las mallas de pasto y flores legibles (79), solo `Bush_1/Flowers` en (-48,1.5,-4) y
  `Bush_5/Flowers` en (54,1.2,-1) quedan a más de 1,2 m del suelo: son flores sobre la copa del arbusto. Los `GrassChunks` no son legibles y
  no se midieron. Desde la biblioteca de la torre no vi hojas flotando: si son las motas o los pétalos del ambiente, son partículas.
  **Actualización (captura de Tamara en el Quest, desde la terraza):** `Docs/Capturas/revision/flores_flotando_terraza_quest.webp`. Son
  las flores amarillas del pasto, las cabezas en sprite de `Editor/Map/GrassFlowerHeads.cs`. Desde la altura se ven grandes (como coronas)
  y por encima de la copa de los pinos; «pasa a veces, en alturas altas». Sospecho del billboard o del tamaño por distancia del shader del
  follaje (¿pivote al centro o escala que crece con la distancia?). En la misma captura, los marcos del vidrio de la terraza salen violeta
  saturado también en el Quest (`TerraceGlass`, ver abajo).
- **webgl-marcos (punto 81):** en edición hay 9 mallas con brillo HDR cerca de la terraza.
  - Activas: `Terrace_Lanterns` (2,40), `Terrace_Chandelier` (3,20) y **`TerraceGlass` (1,35, shader URP Lit)**.
  - Inactivas hasta Play: `BarrierCage`, `TerraceGate`, `CenterGateBars`, `CenterGateRing` (2,60) y los `Glow` del salto y del agacharse (3,80).
  - Los marcos violeta de la captura de itch.io están en las ventanas de la terraza: revisar `TerraceGlass`, que usa URP Lit y no `StylizedLit`,
    así que `LdrGlow` no lo comprime.

## 2026-12-08 17:10 — main 9858da21 + escena regenerada (tanda 8a)

- **Build del mapa:** `MapBuilder.Build()` + Apply Lighting OK, compila limpio, sin errores de `StylizedLit.shader` en la consola.
  `_CloudBand` sin cambios (0,38; 0,74; 0,30; 0,56). `LabOverlay` ya no está; el atril nuevo quedó como `Struct_EarthWorkshop/TutStation_earth_sink`
  (con guion bajo, no `TutStation_earth.sink` como dice PC1_PENDIENTE §48).
- **EditMode:** 1363 pasan, 1 falla: `LearnedSealPlanTests.EveryOfferedChallenge_KeepsItsPlan` «rune.paper: reto nuevo, sumarlo a la tabla»
  (`AmbientFloatMathTests` ya pasa).
- **Smoke:** 6 FAIL. Laboratorio v7, v2 21/21 y B8 en verde, «suelo blando 2» en verde, sin «laboratorio v6» ni «perilla con la muñeca».
  Siguen los 5 de abajo (torre 2 piso 2, bolos ×2, molino «bajado False», vidrio «vida 100→86») y uno **nuevo**:
  - `KI-204: jardín de viento`: «catchers 29, brisa 10,2 rad / veleta 166°, ráfaga valida True 52,5 rad en 2 s, muñeco 4° → 2°, carillón True»
    (el muñeco casi no se hamaca con la piedra).
- No corridos todavía de la 8a: `earth.sink` en HarnessTutorials, capturas `romper_suelo_*`, multiplayer3 (dos equipos).

## 2026-12-08 16:30 — main 1a50156c (tandas 5–7; escena de b294a309)

- **Build:** mapa regenerado en `b294a309` (otra sesión de la PC1, con `Sky.mat`). APK de Quest de `b294a309` hecho y **sin publicar**
  (Tamara pidió esperar a la tanda 8a de la PC2 y buildear las tres juntas).
- **EditMode:** 1353 pasan, 2 fallan:
  - `AmbientFloatMathTests.Step_IgualConCuadrosLargos_YConTope`: «Expected 2.0564 ±0.02, But was 2.0052» (ya lo arregla `33cf2b26` en pc2).
  - `LearnedSealPlanTests.EveryOfferedChallenge_KeepsItsPlan`: «rune.paper: reto nuevo, sumarlo a la tabla». El reto lo agregó `0b5b16da`
    (cristal en el atril de la luz y tutorial de runas) sin su fila en `ChallengePrimitives`.
- **Smoke:** 5 FAIL, sin errores de consola. Todas las líneas nuevas que pedía PC1_PENDIENTE §2 salen en verde (espejo, mira, ambiente vivo,
  traza unificada, estética 5–8, jardín de viento, barquitos/aro/molino/faroles, barrera de la torre, laboratorio v7/v2/B8, HUD R4, suelo blando).
  - `torre 2, piso 2`: «flotantes 7/7 fijados … diana grande con alfombra True y 3 cajitas» → FAIL sin un False visible en el texto (revisar
    qué condición de la diana/cajitas no se cumple).
  - `KI-203 bolos con el sello de verdad`: «voltea los A (True/False); con el muro abajo va a los B (True/True)».
  - `KI-203 bolos`: «voltea los A (hecho True, 3/6, B quietos False) … con el muro va a los B (hecho False, 1/6)».
  - `KI-204 molino`: «giro max 15,0 rad/s, balde 1,40 m, bajado False» (el reinicio no baja el balde).
  - `vidrio de la terraza`: «cayó 5,0 m, vida 100→86» (el de encima tenía que caer sin daño; lo demás True).
- **Chequeos de PC1_PENDIENTE** (una corrida cada uno):
  - PASS: manos2 (palma y nudillos 0,0°; barra de la muñeca no de frente / SÍ con la palma a la cara), manos5 (pinza 0,00 cm, «dedos en
    pinza: OK»), mira-lucio (hover idle False estado 1, caja True estado 2), hud-ui2 (tracker y contador OK), hud-r4, hud-ui5 (cartelito True),
    brushbuddy2 (alegría 0,80, susto 1,00, reculó 0,08 m), fisica-suelo1 (cráteres True/True, −0,57 m, aplana), ambiente5 telas (las 3 cortadas:
    488/282/198 tris), ambiente7, arte-mapa4 (faroles 2,86 m, araña 2,82, banderines 2,95), arte-mapa4b (sin piedra, 0 vértices delante),
    arte-mapa5 (179 árboles, CC0 11+1, 32 739 tris, copas verdes), arte-mapa6 (luna 0,76×1,76, borde 0,15 m, libre >5 m;
    `_CloudBand` (0,38; 0,74; 0,30; 0,56)), modelos4 atriles (8 fotos).
  - **FAIL espejo:** «[Espejo] cerca=Off(311x720) lejos=Mid(207x480) costado=Mid(207x480) espaldas=False». A 1 m el nivel da Off, se esperaba
    Near.
  - **FAIL modelos4 huevos:** `EasterEgg_Lamp` Movable False, Respawnable False (los otros 3 True).
  - **modelos4 cajas:** `Chest_Tower2_A/B` y `Crate_Tower2_A/B` no están en la escena (3/7, solo las de la biblioteca). ¿Se renombraron o se
    sacaron a propósito con los ejercicios del piso 2?
  - **No se pudo correr ambiente6:** «no encuentro los papeles (archivo True, bazar False)». El script busca el papel del bazar a < 4 m de
    `ArchiveCenter + (−2,5; 0; −16,5)`; en la escena hay 2 `AmbientPaper` y el más cercano está en (−2,51; 2,45; −62,49). Actualizar `BazaarSpot`.
  - Scripts que hubo que tocar para que corran en esta PC: rutas `C:/Tamara/...` (ambiente5, ambiente6, ambiente7, fisica-suelo1) → relativas;
    arte-mapa5 busca `Watchtower/StoneCircle/Shrine` y en la escena son `Struct_*`; manos2, manos5 y brushbuddy2 usan `System.Reflection`, que el
    MCP de Unity rechaza (manos2/5 se corrieron desde un archivo de Editor temporal, ya borrado; en brushbuddy2 quedó sin medir «escucha
    SpellCompiled»). **Pedido:** los próximos scripts sin reflexión y con rutas relativas.
  - **No corridos en esta pasada** (necesitan snippet propio o el visor): info3, info4, info5/6/7 (capturas de Controles y ayuda), menu-estetica,
    fisica9 (capturas del jardín), info8 (capturas de romper), laboratorio_e3, verbos1/2, altura5 (`HarnessVrTower`, `HarnessTerraceReach`),
    sellos-vr, manos6–9b, hud-ui5 en el Quest, arte-mapa6b, multiplayer2.
- **HarnessTutorials:**
  - `earth.pulverize` **0/2 NO SALE**: ideal Earth, emisión a 37° del blanco, plan Burst/Manipulate, largo 4,1 m, blanco a 1,3 m por el eje y
    1,1 m de costado → «el blanco sigue entero, vel. max 0,0 m/s»; la torpe (Wind), igual. Captura en `Logs/tutorials/earth.pulverize.png`.
  - `earth.crush` 1/2 DIFICIL (ideal rompió el blanco a 27°; torpe Wind no).
  - `wind.gust` 1/2 DIFICIL (ideal movió el blanco 3,09 m; torpe a 55° no). La guía con color de sigilo no rompe la medición.
  - `archive.levitate` 2/2 sencillo.
- **Consola:** avisos repetidos de TMP: «The character used for Ellipsis is not available in font asset [Nunito SDF]» y «\u25C0 / \u25B6 was
  not found in [Nunito SDF] … text object [Help]» (las flechas ◀ ▶ del Help salen como □).
- **Quest:** sin medir todavía (perfilado y multijugador quedan para la build del mismo commit que PC y WebGL).
- Capturas: `Docs/Capturas/` (arte_mapa4, arte_mapa4b, arte_mapa5, arte_mapa6, hud, manos, atriles_despues_*, cajas_torre_despues_*,
  espejo_*, brushbuddy_*, fisicas_suelo1_*, easter_eggs_cabana_norte).

**Para la PC2:**
1. física: bolos KI-203 (A con el sello, B con el muro), molino KI-204 (el reinicio no baja el balde), vidrio de la terraza (daño de caída
   100→86), smoke de torre 2 piso 2.
2. info/tutoriales: `earth.pulverize` no rompe la roca (emisión a 37°, blanco a 1,1 m de costado); fila de `rune.paper` en `ChallengePrimitives`.
3. espejo: nivel Off a 1 m (`PlanarMirror`).
4. modelos: `EasterEgg_Lamp` sin Movable/Respawnable; ¿dónde quedaron las cajas `*_Tower2_*`?
5. ambiente: `BazaarSpot` del script de ambiente6.
6. UI: glifos de Nunito SDF («…», ◀ ▶).
