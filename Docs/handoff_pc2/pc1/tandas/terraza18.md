# Tanda terraza18: terraza de la torre más cómoda al aparecer y agacharse simple

Pedido: dos cosas de la prueba de Tamara.
1. **Terraza:** el lugar donde aparece el jugador queda chico.
2. **Agacharse en PC:** se siente rarísimo.

**Entrega como parche:** `Logs/tanda/terraza18/terraza18.patch`, contra origin/pc2 45ff2f04 (ya trae sprint18 y escalera17).
- `git apply --check` OK.
- Compila sin Unity: Runtime, Editor y Tests OK (`node Logs/tanda/terraza18_compilar.mjs <scratch>`).
- Las copias de los archivos modificados quedan en `Logs/tanda/terraza18/src/`.

**⚠ La parte 1 necesita regenerar el mapa (Build) en la PC1:** el giro está en `MapTutorial` y `TerraceRules`. La parte 2 es solo runtime.
**`MapOverrides.json`:** no tiene nada de la terraza ni del tutorial. Solo tiene `Map/Tower/Stations/WindTable` y objetos de afuera, así que el Build no pisa ningún ajuste manual.

## 1. Terraza: todo el tutorial corrido 36° hacia adelante
**Causa:** el spawn estaba en el balcón del norte (r 6,6 a 90°). Ahí la terraza mide 1,9 m (5,8 a 7,7), porque por dentro va el hueco de la escalera, que ocupa de 61° a 180°. El jugador quedaba entre un poste del techo (72° y 108°), la baranda del hueco y el parapeto. Es la esquina que marcó Tamara en la captura 1.

**Arreglo:** se corre todo el recorrido **−36° (sentido horario, hacia adelante)** con una sola constante, `TerraceRules.TutorialShift`.
- Se eligió −36 porque los postes del techo están cada 36°: cada cartel y cada obstáculo sigue en su mismo poste relativo. Las reglas probadas (carteles clavados en postes, viga y muro de borde a borde) no cambian.
- **El arranque queda donde termina el hueco de la escalera**, con todo el ancho de la terraza (4,1 a 7,7).
- La reja de la bajada (195°) y el hueco no se mueven.
- Después del muro sigue sobrando lugar, pero menos: del muro a la reja hay 94° (antes, 130°).

| Qué | Antes | Ahora |
|---|---|---|
| Spawn (`SpawnRules.TerraceOffset`) | r 6,6 a 90° (balcón) | **r 5,8 a 50°**: a ~1,1 m de la punta de la baranda del hueco y ~1,5 m del poste de 36° |
| Rumbo al aparecer (`TerraceYaw`) | 115 | **160** (mira a la viga) |
| Palanca «Saltear tutorial» | 102° | 66° |
| Cartel de la palanca | poste 108° | poste 72° |
| Valla del balcón (`FenceAngle`) | 115° | 79° (sigue dentro del tramo del hueco: sella el camino al revés) |
| Cartel «WASD» | poste 72° | poste 36° |
| Cartel «C · Agacharse» | poste 36° | poste 0° |
| Viga (`BeamAngle`) | 25° | 349° |
| Cartel «Espacio · Saltar» | poste 0° | poste 324° |
| Muro bajo (`JumpWallAngle`) | 325° | 289° |
| Paso al disco de cristal (`CenterGateAngle`) | 270° | 234° |
| Faroles testigo y barrera del paso al centro | siguen a la viga, al muro y al paso | lo mismo (derivan de las constantes) |
| Reja de la bajada (`GateAngle`) y hueco | 195° y 61-180° | sin cambios |

- **KI-171/189:** se mantienen. La altura de ojos se fija una vez al empezar y el giro es en el lugar; no dependen del ángulo.
  - `HarnessVrTower` usa `SpawnRules.TerraceYaw` y el radio de `TerraceOffset`, así que se adapta solo.
  - KI-190 (vigilar la caída del spawn) tampoco cambia, y ahora hay 1,9 m de piso hacia cada lado.
- **Sin cambios:** `HarnessTerraceReach`, `TowerTerrace` y `MapBarrierCurtains`, que leen las constantes. Tampoco los macetones de `TowerDecor` (198, 234, 270 y 306°, contra el parapeto, a r 7,15).
  - El de 234° queda frente al paso al centro, pero del lado de afuera: el pasillo tiene 3 m.
- **Sobre la captura 2:** la baranda junto a la escalera, la punta de la baranda del hueco y el poste no se mueven (son de la torre), pero el spawn ya no queda pegado a ellos.
  - Si la «línea en el piso cerca de la escalera» es otra cosa (por ejemplo, el collider `Tutorial_TerraceRailEnd` en 61°), hay que verla en el Editor después del Build.

## 2. Agacharse: C alterna, sin tumbarse
- **Se sacó tumbarse:** el estado, la altura, la cámara, la velocidad, la acción de la cruceta abajo y el «mantener C 0,35 s».
- **C es un toggle simple:** un toque agacha y otro toque levanta. **Espacio agachado también te para** (no salta en ese toque), como ya pasa en VR.
- **Ctrl sigue siendo mantener para agacharse**, para quien lo prefiera. Así están las dos formas y no hace falta elegir.
- **No te trabás bajo un techo:** si querés pararte y no hay lugar arriba (el mismo SphereCast de siempre), seguís agachado.
  - Sale un aviso una sola vez: en PC por la HUD, «No hay lugar para levantarte: salí de abajo y te parás solo». En VR, el cartelito junto a la mano dice «Sin lugar arriba».
  - Al salir de abajo te parás solo, sin otro toque. Elegí esto en lugar de «volver a apretar», porque con el toggle de VR (el stick, que vive en el lector) no hay forma de devolver el estado.
- **El mando:** el clic del stick derecho pasa de mantener a alternar, igual que la C. La cruceta abajo (tumbarse) queda libre.
- **VR:** ya alternaba con el stick derecho abajo; solo gana el aviso de «sin lugar» y pierde nada (VR nunca usó tumbarse).
- **Lógica pura nueva:** `CrouchRules` (`Toggle`, `StaysLow`, `StandBlocked`), sin allocations. El SphereCast corre solo cuando estás agachado y querés pararte, como antes.

### Para Damián (`PlayerInputReader.cs`, líneas de origin/pc2)
- L38: doc de `IsCrouching`: ahora es solo Ctrl, más el toggle de VR.
- L61-62: `IsTogglingProne` pasa a ser `IsTogglingCrouch`, que alterna con C o con el clic del stick derecho del mando.
- L166 y L172-173: se borran `proneAction`, `ProneHoldSeconds` y `crouchKeyHeldAt`.
- L265-266: se borra la acción «Prone» (cruceta abajo).
- L303: `crouchKeyAction` suma `<Gamepad>/rightStickPress`. L306: se saca de `crouchAction`.
- L356, L394 y L406: se borran el Enable y el Disable de prone y el reset de `crouchKeyHeldAt`.
- L441 y L455-467: el «mantener C» se reemplaza por `IsTogglingCrouch = crouchKeyAction.triggered; IsCrouching = crouchAction.IsPressed();`.
- L645: el reset usa `IsTogglingCrouch`.

## Textos
- `GrimoireTexts`: «C · agacharse; otro toque, pararse» y «Ctrl · agacharse (mantenido)».
- GAME_DESIGN, Controles: fila de correr y agacharse sin tumbarse, con el toggle, Ctrl, Espacio y el techo. Se quitó la columna VR de tumbarse («—»).
- `VrControlsPanel` («Stick abajo: agacharse / levantarse») ya estaba bien; no cambia.
- El cartel de la terraza sigue «**C** · Agacharse / Pasá bajo la viga».

## Archivos
- `Assets/_Project/Scripts/World/Map/TerraceRules.cs`: `TutorialShift`, `BeamAngle`, `JumpWallAngle` y `CenterGateAngle`.
- `Assets/_Project/Scripts/World/Map/SpawnRules.cs`: `TerraceOffset` y `TerraceYaw`.
- `Assets/_Project/Editor/Map/MapTutorial.cs`: valla, palanca y carteles corridos con `TutorialShift`.
- `Assets/_Project/Scripts/Player/CrouchRules.cs` (nuevo).
- `Assets/_Project/Scripts/Player/PlayerMovement.cs`
- `Assets/_Project/Scripts/Player/PlayerInputReader.cs` (de Damián: ver arriba)
- `Assets/_Project/Scripts/Learning/GrimoireTexts.cs`
- `Docs/GAME_DESIGN.md`
- `Assets/_Project/Tests/EditMode/CrouchRulesTests.cs` (nuevo, 3 tests).
- `Assets/_Project/Tests/EditMode/TerraceLayoutTests.cs` (nuevo, 3 tests). Comprueba que el spawn esté pasado el hueco, lejos de postes, baranda y parapeto, que la valla esté entre el spawn y la bajada, y que el recorrido vaya en orden: viga, muro, paso al centro, reja.
- `Player.prefab` todavía guarda `proneHeight`, `proneCameraDrop` y `proneSpeed`: Unity los ignora y se limpian al próximo guardado. No hace falta tocarlo a mano.

## Pruebas (PC1)
- **Build del mapa** (`MapBuilder.Build`, regenera la torre) y guardar la escena.
- **EditMode:** filtro `CrouchRulesTests|TerraceLayoutTests|TerraceRulesTests|TerraceCenterTests|TerraceCardTests|SpawnRulesTests`.
- **Harness:** `HarnessTerraceReach` tiene que seguir OK: solo con agacharse y saltar se llega a la bajada, y sin reja se llega. `HarnessVrTower` aparece en la terraza con el radio y la altura bien.
- **A mano, una vez en PC:**
  - Aparecer en la terraza: con lugar alrededor, mirando a la viga, con el cartel de WASD a la izquierda y la palanca detrás a la izquierda.
  - Tocar C para agacharse, pasar la viga y tocar C abajo de la viga: tiene que salir el aviso y pararte solo al salir de abajo.
  - Saltar el muro, entrar al disco por el paso de 234° y bajar por la reja.
- **En VR, una vez:** aparecer y probar stick abajo bajo la viga, y después stick arriba: aviso de «Sin lugar arriba».

## Commit
`git apply Logs/tanda/terraza18/terraza18.patch`. Unity crea los .meta de los 3 archivos nuevos.
Pathspec: `Assets/_Project/Scripts/World/Map/TerraceRules.cs Assets/_Project/Scripts/World/Map/SpawnRules.cs Assets/_Project/Editor/Map/MapTutorial.cs Assets/_Project/Scripts/Player/CrouchRules.cs Assets/_Project/Scripts/Player/CrouchRules.cs.meta Assets/_Project/Scripts/Player/PlayerMovement.cs Assets/_Project/Scripts/Player/PlayerInputReader.cs Assets/_Project/Scripts/Learning/GrimoireTexts.cs Docs/GAME_DESIGN.md Assets/_Project/Tests/EditMode/CrouchRulesTests.cs Assets/_Project/Tests/EditMode/CrouchRulesTests.cs.meta Assets/_Project/Tests/EditMode/TerraceLayoutTests.cs Assets/_Project/Tests/EditMode/TerraceLayoutTests.cs.meta` (y la escena regenerada, si se commitea aparte).
```
Terraza con lugar al aparecer y agacharse simple (terraza18)

El tutorial de la terraza se corre 36 grados hacia adelante: se aparece donde
termina el hueco de la escalera, con todo el ancho, y la valla, la palanca, los
carteles, la viga, el muro y el paso al centro siguen en el mismo poste.
Agacharse: C alterna, Espacio te para, Ctrl sigue siendo mantener; se saca
tumbarse. Bajo un techo no te parás: avisa y te parás solo al salir.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
CHANGELOG: «Terraza: se aparece con lugar, donde termina el hueco de la escalera (todo el tutorial corrido 36°). Agacharse: C alterna (un toque agacha, otro te para), Ctrl mantener; ya no hay tumbarse; bajo un techo no te parás y avisa.»
