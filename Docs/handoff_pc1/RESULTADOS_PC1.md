---
tags: [handoff, coordinacion]
---
# Resultados de la PC1

Lo escribe la PC1 (RTX 3080) después de cada corrida; la PC2 lo lee al hacer `git fetch`. Formato y reglas en
[ORQUESTADOR_PC1.md](ORQUESTADOR_PC1.md). La más nueva arriba.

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
