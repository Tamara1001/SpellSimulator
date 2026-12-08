# Plan: rework de física y destrucción por elemento

> **APROBADO por Tamara (2026-12-05).** Objetivo: que cada hechizo deje una huella física distinta en el mundo y que eso invite a
> probar «¿qué pasa si le tiro X a esto?». PC y Quest 3 en paralelo (en Quest ya corre fluido sin optimizar: no romperlo).

## «Avanzá con la física» — protocolo para quien retome

1. Leé `CLAUDE.md`, este documento y `Docs/HARNESS.md`. `git log --oneline -15`.
2. Tracker de abajo: el primer paso sin tildar es el que sigue. Hacé **solo esa fase** (idealmente una sesión por fase).
3. Verificá: compilación limpia + tests EditMode + `HarnessPlaySmoke` (+1 chequeo por sistema nuevo). Medí en Quest lo que diga la fase.
4. Commit chico en `main`, en español, trailer `Co-Authored-By`. Sin ruido del Editor. Tildá, anotá en «Bitácora», `CHANGELOG.md`.
5. Dudas de diseño o controles: preguntale a Tamara antes.

## Decisiones

| # | Decisión |
|---|---|
| D1 | Niveles: **N1 en todo el mapa** (cada elemento hace algo distinto), **N2 en props héroe** (pre-fracturados), **N3 solo en zonas elegidas** (terreno por bloques). N4 (fractura procedural, fluidos reales) descartado para Quest. |
| D2 | **Escombros sin sincronizar en red.** Por red viaja sólo el evento («mesa X rota por viento», «bloque Y desintegrado»); cada cliente simula sus piezas (cosméticas, no sirven de cobertura). |
| D3 | **Reinicio al 100 %** con el botón de reset: todo lo destruible se suscribe a `MagicWorld.WorldReset` (ya existía). |
| D4 | **Regeneración con el tiempo**, configurable: default en `MaterialProfile` + interruptor en el menú. Propuesta: suelo y paredes se regeneran lento (~2 min), pasto quemado rebrota, muebles sólo con reset. |
| D5 | El significado elemento × material es **data** (`MaterialProfile`), no código. |
| D6 | **Tope de escombros**: pool reutilizable, máx. de piezas físicas activas (arranque 64 en Quest, 128 en PC); una pieza quieta se congela y luego se desvanece. Nunca `Instantiate/Destroy` en caliente. |
| D7 | VR: nunca mover la cámara por impacto (háptica + sonido + viñeta); escombros no atraviesan la cabeza; daño al jugador por velocidad × masa con umbral; ningún hueco > ~1 m antes de la capa indestructible + kill-plane de respaldo. |
| D8 | El marcado de props/zonas lo hacen los **constructores del mapa** (`MapBuilder` regenera la escena); nada a mano en `.unity`. |
| D9 | El terreno es malla: se puede rehacer completo para F3 si hace falta. |

## Tabla material × elemento (objetivo de F1/F2)

| | Fuego | Viento | Tierra/piedra | Agua |
|---|---|---|---|---|
| Madera/muebles | quema por partes, piezas caen | se sueltan uniones, vuelan | se parte en trozos | moja, no arde, vuelca |
| Árbol | hojas arden, tronco negro | caen hojas, se mece | pierde ramas | gotea, brillo |
| Piedra/pared | hollín | polvo | se desintegra en bloques | se oscurece |
| Papel/lienzo | ceniza | sale volando | se rompe | **borra la tinta** |
| Suelo | pasto quemado | levanta polvo/hojas | cráter / hueco (N3) | **barro: el jugador se frena** |

Combos: agua+fuego → vapor; agua+tierra → barro; viento+fuego → aviva; quemado+piedra → polvo.

## Tracker

- [x] **F0 — Base**: `DebrisBudget` (lógica pura del tope de escombros) + `DebrisPool`, `RegrowthClock` (regeneración configurable), tests EditMode, chequeo en `HarnessPlaySmoke`. *Pendiente: medir en Quest el pico de `Breakable.Cut` (pasos en [FISICAS_PRUEBA](FISICAS_PRUEBA.md) §A; si pasa de ~10 ms, encender `Breakable.DeferColliderBake`).* El reinicio no necesitó registro nuevo: todo se engancha a `MagicWorld.WorldReset`.
- [x] **F1 — Cada elemento hace algo distinto** *(código y tests listos; pendiente correr `HarnessPlaySmoke` y probar a mano / en Quest)*: respuestas por elemento en `MaterialProfile`; viento (impulso + torque, despierta, hojas); piedra (impacto, daño al jugador, háptica); fuego (quemado progresivo en shader desde el punto, brasas, ceniza); agua (moja, borra tinta del lienzo, barro que frena); combos.
- [x] **F2 — Props pre-fracturados** *(sin Blender: las piezas salen de las islas de las mallas procedurales; 74 props. Falta probar a mano y medir en Quest. El viento fuerte ya desarma los props livianos y lo cubre el smoke)*: componente con modos *Separar* (uniones/hijos), *Partir* (variante fracturada) y *Quemar por partes*. Primeros: mesa, silla, estante, barril, cerca, roca, árbol (corte en Blender: Cell Fracture / separar piezas). Usa `DebrisPool` + `MagicWorld.WorldReset`.
- [x] **F3 — Terreno por bloques** *(2026-12-08: reemplazada por el suelo blando (`SoftGround`, fisica-suelo1): cráteres redondeados en todo el valle; `BlockTerrainZone` queda sin zonas)* — antes: *(primera zona hecha el 2026-12-07 en la PC2, sin Build; falta elegir las zonas definitivas con MAPA, medir en Quest y lo de «Pendiente F3»)*: rehacer la malla del suelo de zonas elegidas en bloques ~1 m con capa indestructible debajo; montañas del borde `Indestructible`; kill-plane que te devuelve al mapa; desintegrar = apagar bloque + escombros (sin re-bake de colliders grandes); regeneración vía `RegrowthClock`.

## Plan W — agua con cuerpo e impacto (a, b y c hechos; falta d: medir en Quest)

> **Estado 2026-12-07 (PC2):** (a) empuje y gotas y (b) tubo continuo, en 0b11fdb, mirados en Play (capturas `fisicas_agua_chorro_*`).
> (c) masa que flota: **activada con el sí directo de Tamara el 2026-12-07** (`Output/Bodies/WaterOrb`, `WaterOrbMath` + tests, chequeo de smoke
> con la receta `water_orb`). Captura `fisicas_agua_masa.png`. (d) medir FPS y overdraw del tubo y la masa en Quest: [FISICAS_PRUEBA](FISICAS_PRUEBA.md) §C.

Pedido de Tamara (2026-12-06, con referencias): el agua pega poco y se ve como gotitas; falta **masa que flota** sobre el sello
y **chorro grueso continuo** tipo manguera. Plan armado con Codex y completado acá.

**Diagnóstico.** El agua es solo partículas: `Data/Elements/Water.asset` tiene gotas de `size` 0,11 (× escala × 1,2-2,4 → 6-13 cm
con un sello normal), `speed` 1,1 y tope 260. `ElementVfx` estira las gotas por velocidad (`StretchPerSpeed` 0,07), pero gotas
chicas y lentas no llegan a verse como manguera. `WaterSpell` trata Jet/Fan/Burst como gotas y no tiene masa para `Hold`.
Empuje: `MagicField` ya multiplica el agua por `WaterPower` 1,7 (× `BaseCoupling` 2,5, tope `MaxAcceleration` 45).

**Propuesta.**
1. **Masa (Hold/orbe):** esfera low-poly (~200 vértices) con temblor por vértices en el shader (seno por altura y tiempo), tamaño
   según tinta, que gotea pocas gotas grandes y al soltarla cae como un globo que revienta (charco + salpicadura). Un solo objeto por hechizo.
2. **Chorro (Jet):** tubo de malla que sigue la dirección y el largo del cono (`ConeLength`), con UV que corre, borde de espuma y punta
   que se abre en salpicadura al chocar (raycast cada 0,1 s). Las gotas quedan solo como salpicadura (menos y más grandes: `size` ~0,2).
3. **Impacto:** subir `WaterPower` a ~2,6 (como el viento) y sumar un golpe inicial al llegar el chorro (impulso único, por masa);
   el agua moja, apaga y ahora también **empuja de verdad**. El viento no cambia.
4. **Reparto:** shader de la masa y del tubo y el arte de la espuma → **ARTE** (vía coordinador; `StylizedLit` no se toca, shader nuevo).
   `WaterSpell`/`ElementVfx` (armar masa y tubo), `MagicField` (empuje) y tests → **FÍSICA**.

**Pasos:** (a) empuje y gotas más grandes, solo números, ~1 h, se ve enseguida; (b) chorro de tubo, ~½ día; (c) masa que flota, ~½ día;
(d) medir en Quest con el APK (FPS, overdraw del tubo transparente: si pesa, tubo opaco con borde claro).
**Riesgos:** transparencias en Quest; que el tubo atraviese paredes (se corta en el raycast); entrega 9/12: solo (a) entra antes del congelamiento sin riesgo.

## Plan F3 — terreno por bloques (empezado el 2026-12-07: ya no hay entrega del 9/12 y Tamara pidió avanzar las fases)

**Objetivo:** que la tierra abra huecos de verdad en zonas elegidas (no en todo el mapa), sin re-bakear colliders grandes y sin romper VR.

1. **Zonas:** 2-3 parcelas de ~12×12 m (campo de tierra, cantera junto a los peñascos, borde del lago). El resto del suelo queda como hoy
   (cráter visual de `GroundReactions`). Marcadas por `MapBuilder` con un `BlockTerrainZone` (D8).
2. **Malla:** en cada zona el `BuildTerrain` deja un agujero y la zona se arma con bloques de 1×1×0,5 m en 2 capas + una losa
   `Indestructible` debajo (D7: nunca hueco > 1 m). Cada capa es **una sola malla combinada por chunk de 4×4** con un `BoxCollider`
   por bloque (apagar un collider es barato; nada de `MeshCollider` re-bakeado).
3. **Romper:** `BlockTerrainZone.Dig(centro, radio)` apaga los bloques dentro de la esfera: borra sus triángulos del chunk
   (índices pre-calculados por bloque → `SetTriangles` con lista reusada), apaga su collider y suelta escombros del `DebrisPool`
   (tope común). Lógica pura `BlockGridMath` (qué bloques toca una esfera, vecinos expuestos, capa mínima) + tests EditMode.
4. **Regenerar:** `RegrowthClock` (F0) devuelve bloques de a uno desde abajo, nunca con el jugador encima (chequeo de cápsula).
   `MagicWorld.WorldReset` rearma todo. Por red viaja solo el evento «zona Z, bloques [ids]» (D2).
5. **Bordes y seguridad:** montañas del borde `Indestructible`; kill-plane bajo el mapa que devuelve al último punto de reaparición.
6. **Medir en Quest** con `PhysicsProbe` (ya existe): pico de `Dig` < 2 ms y ≤ 4 chunks re-armados por frame (si no, repartir en frames).

**Hecho (2026-12-07, PC2).** `Reactions/BlockGridMath` (lógica pura, 8 tests: cavar, rehacer de abajo hacia arriba sin el jugador
encima, trozos 4×4, alinear la zona con las celdas de 2,5 m del suelo y la misma altura que su malla) y `Reactions/BlockTerrainZone`.
Diferencias con el plan, para no depender de un Build en la PC1: las zonas son **data** (`BlockTerrainZone.Sites`) y se arman **al cargar la
escena**. La zona apaga el renderer del `Terrain` (puede estar en un lote estático), dibuja una copia de la malla sin las celdas de la zona y
le pasa esa copia al collider: se corta una sola vez. Bloques de 1,25 m (media celda), 2 capas de 0,5 m y losa con paredes de borde
(collider horneado una vez). Arriba usa el material del suelo; costados y fondo usan una copia sin texturas, de tierra lisa por color de
vértice. Un golpe de tierra (`GroundMarks.Mark`) en la zona cava en vez de dejar cráter y estacas: radio 1,4 m, y en el centro también
la capa de abajo. Suelta hasta 6 escombros del `DebrisPool`, el reinicio la cierra y `Regrowth` la rehace a los 120 s sin cortes. Mide
`PhysicsProbe` `BlockDig`. Zona de prueba «CampoTierra» de 7,5 × 7,5 m a 12 m del taller de tierra, buscada en Play: pasto plano, sin nada
encima y lejos de los caminos. Smoke: un golpe saca 4 bloques, el hueco baja 0,5 m, el golpe de tierra cava y el reinicio cierra. Un sello de
tierra real sobre la zona sacó 6 bloques. Capturas: `Capturas/fisicas_f3_{entera,hueco,lejos}.png`.

**Pendiente F3:** (1) MAPA elige las zonas definitivas: el smoke falla si algo del mapa queda apoyado en una zona. (2) Los mechones de pasto
(sin collider) quedan flotando sobre el hueco: desde el 2026-12-07 `MapDetails.GrassAllowed` no los pone en las zonas
(`BlockTerrainZone.Covers`), pero **necesita Build en la PC1** para que el mapa se rearme sin ellos. (3) El contorno de
tinta marca bordes finos entre trozos. (4) Kill-plane y montañas `Indestructible`: no hacen falta mientras el hueco tenga 1 m como máximo.
(5) ~~Red~~: desde el 2026-12-07 el anfitrión manda el estado de la zona en bits (`fx.blk`, D2); falta probarlo con dos jugadores. (6) Medir en Quest el pico de
`BlockDig` (en el editor de PC la zona de 72 bloques rearma 1-4 trozos por golpe).

**Riesgos:** el pasto (`GrassFire`) y las marcas de suelo usan coordenadas del terreno actual: hay que recortarlos en las zonas.
El arte del suelo pintado a mano (ARTE) tiene que aceptar bloques con la misma textura triplanar. Estimado: 2-3 sesiones.

## Riesgos

- Partículas transparentes (humo, vapor, polvo) son lo más caro en Quest: pocas, cortas, opacas donde se pueda.
- El arte de F2 (cortar piezas) es lo más largo; puede ir en paralelo a F1.
- `Breakable.Cut` re-bakea `MeshCollider` en el momento: medir antes de extenderlo; si pica, repartir en frames o pasar a bloques (F3).

## Medir en Quest

`PhysicsProbe` loguea `[Fisica] <medición>: X ms (pico, prom, n, piezas activas)` en cada pico nuevo o si pasa de 2 ms, y al reiniciar el mundo
una línea `[Fisica] resumen <medición>: pico, prom, n` por cada medición con muestras. Mediciones: `BreakableCut`, `FracturedBreak`, `Shatter`,
`BlockDig` y `ColliderAssign` (lo que queda en el hilo principal con `Breakable.DeferColliderBake`). Pasos para el visor: [FISICAS_PRUEBA](FISICAS_PRUEBA.md) §A.

**Corte repartido en frames (preparado, apagado).** `Breakable.DeferColliderBake = true`: el collider del hueco se cocina en un job
(`Physics.BakeMesh`) y se asigna cuando termina (en el editor, 1-2 frames); hasta entonces sigue el collider anterior. El primer corte ya no
cocina el collider dos veces (antes cocinaba la malla entera y después la cortada), con o sin la opción. Lo cubre el smoke.

## Bitácora

- 2026-12-05 — Plan aprobado. F0 implementada (ver CHANGELOG).
- 2026-12-06 — F2: `FractureMath` (islas, partir cajas, umbrales, tope; tests), `FracturedProp` (romper, quemar por partes desde el foco, reinicio,
  tope global 64 PC / 32 Quest con congelado), `FracturedPropSetup` (desde `FlammableSetup`). Smoke: StudyTable 17 piezas. Capturas `Capturas/fisicas_f2_*.png`.
- 2026-12-07 — PC2: F3, primera zona de terreno por bloques (sin Build). EditMode 916/916 y smoke PASS (ver «Hecho» en Plan F3).
- 2026-12-07 — PC2: smoke PASS con F1, F2 y el tubo de agua. El chorro (agua y viento) ahora toca los cuerpos por el borde de sus colliders, no por
  su centro de masa: antes una caja alta golpeada arriba no se movía. Medido en el suelo, con 25 kg vuelca y avanza 1,2-1,5 m y con 600 kg no se mueve.
  KI-165 no tiene que ver con la destructibilidad (es el rim del shader).
- 2026-12-07 — PC2 (tarde): masa de agua activada (Plan W c, sí de Tamara), medidor con resumen al reiniciar, opción `DeferColliderBake`,
  prueba manual corta en [FISICAS_PRUEBA](FISICAS_PRUEBA.md) y 3 chequeos nuevos en el smoke (masa de agua, agua apaga lo que arde con vapor, corte en un job).
- 2026-12-07 — PC2 (noche): cascada que cae a un pozo al pie (necesita Build), vista bajo el agua completa ([AGUA_BAJO_AGUA_PROPUESTA](AGUA_BAJO_AGUA_PROPUESTA.md))
  y KI-183 (el chorro ya no empuja a su propio atril; el agua apenas corre lo de más de 30 kg y no levanta lo de más de 20 kg).
- 2026-12-06 — F1 implementada en un solo commit (viento, impacto/háptica, agua/tinta/barro, quemado en shader, combos). 833 tests verdes. Falta smoke en Play y medir en Quest (Puffs ≤48 partículas, hojas ≤64).

## Handoff F1 → siguiente sesión (2026-12-06)

**Estado:** F1 implementada y commiteada (6ccfed7, sin push). Compila limpio, 833 tests EditMode verdes. **No se corrió `HarnessPlaySmoke` ni se midió en Quest.**

**Qué hay (dónde mirar):**
- `Reactions/ElementPhysicsMath.cs` — cuentas puras (torque del viento, hojas, energía de impacto/háptica, lavado de tinta, barro, alcance del quemado, combos). Tests: `Tests/EditMode/ElementPhysicsMathTests.cs`.
- `Reactions/ElementPhysics.cs` — enganches de `MagicWorld.Tick`: hojas y brasas del viento, `WashCanvases` (agua borra tinta), `OnReacted` (vapor al apagarse, ceniza al consumirse, polvo si lo quemado se rompe).
- `Reactions/MudPatches.cs` (8 parches fijos; se suscribe a `GroundMarks.Marked` y `WorldReset`; lo lee `PlayerMovement`), `Reactions/Puffs.cs` (un ParticleSystem de 48, material de humo del fuego).
- `Output/MagicField.WindDrag` — despierta y aplica torque. `Combat/ImpactDamage` — vibración VR. `World/AmbientLeaves.Shed`.
- Quemado progresivo: `Materials/StylizedLit.shader` (`_BurnOrigin/_BurnParams/_CharColor/_EmberColor`) + `ElementReactive.NoteHeatSource` y MaterialPropertyBlock. Solo materiales con StylizedLit; el papel queda con tinte uniforme.
- Datos: campos nuevos en `MaterialProfile`; `Editor/PhysicsProfileSetup` (menú *SpellSimulator/Fisicas*) los carga en los 5 perfiles (ya aplicado y commiteado).

**Pendiente, en este orden:**
1. Tomar `Logs/unity.lock` (mkdir; si falla, NO abrir Unity: otras sesiones lo usan), abrir Unity y correr `HarnessPlaySmoke.Run()` → `Logs/harness-playsmoke.txt`. Revisar el bloque «Fisica por elemento (F1)»: barro, quemado en shader, hojas/bocanadas.
2. Probar a mano en Play: viento sobre una caja/mesa (rueda y despierta), sobre un árbol (hojas); fuego sobre madera (el carbón avanza desde el punto y quedan brasas); agua sobre un lienzo con tinta (se borra tras ~1 s de exposición plena) y sobre el suelo (barro: velocidad al ~45 %); agua sobre algo que arde (vapor).
3. Medir en Quest: partículas de `Puffs` (≤48) y hojas (≤64), costo del `[branch]` del shader, y el pico de `Breakable.Cut` (pendiente de F0).
4. Ajustar números si se sienten mal (`WashRate`, `MinMudSpeed`, `LeafShedCooldown` en `ElementPhysicsMath`; `MudPatches.DefaultRadius/DefaultLife`).

> La lista de abajo quedó como prueba ordenada para Tamara (PC y Quest) en [FISICAS_PRUEBA](FISICAS_PRUEBA.md) §B-C.

**Verificación F1 (2026-12-06):** compila limpio, EditMode 846/846, `HarnessPlaySmoke` PASS (barro, quemado en shader en `Sign_Lake1`,
bocanadas emiten y el reinicio las limpia). Pasos 1 hechos; 2-4 quedan para Tamara. Probar a mano:

- **PC:** viento sobre una caja/mesa liviana (rueda y se despierta; una de 600 kg casi no se mueve); viento sobre un árbol (caen hojas, no más de una tanda cada ~1,5 s);
  fuego sobre madera (el carbón avanza desde el punto de contacto, quedan brasas); agua sobre un lienzo con tinta (se borra tras ~1 s de chorro pleno, con vapor);
  agua sobre el suelo y caminar encima (barro: ~45 % de velocidad, se seca a los ~25 s o con el reinicio); agua sobre algo que arde (vapor).
- **Quest:** lo mismo, más: vibración del control al recibir un golpe; FPS estable con fuego + vapor + hojas a la vez (≤48 bocanadas, ≤64 hojas);
  que el quemado del shader no baje FPS en la torre.
- Si algo se siente mal, los números están en `ElementPhysicsMath` (`WashRate` 0,9, `MinMudSpeed` 0,45, `LeafShedCooldown` 1,5, `MaxWindTorque` 7)
  y `MudPatches` (`DefaultRadius` 1,4, `DefaultLife` 25).

**Límites conocidos / ideas:**
- El barro no tiene marca visual propia: reusa el charco azul de `GroundMarks` (podría hacerse marrón). Si el hechizo de agua no marca el suelo, no hay barro.
- `WashCanvases` es todo-o-nada (borra al llegar a 1); no hay borrado gradual ni difuminado.
- Los combos viento+fuego son visuales y de contagio; el viento ya aceleraba la quema (`Fan`).
- En red solo el anfitrión simula (como el resto de `MagicWorld`); los puffs de los clientes salen vía `NetHandle` → `Handle`.
- Siguiente fase: **F2** (props pre-fracturados). El arte de cortar piezas puede ir en paralelo.

