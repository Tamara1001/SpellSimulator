# Handoff FÍSICAS (para la otra PC)

Estado al 2026-12-07 (tarde). Plan completo: `Docs/FISICAS_PLAN.md` (tracker, Plan W del agua y Plan F3). Sin push de mi parte.

## Tracker
- **F0** hecha (escombros con tope, `RegrowthClock`). Falta medir el pico de `Breakable.Cut` en Quest.
- **F1** hecha: viento (torque, hojas), impacto/háptica, agua borra tinta, barro, quemado en shader, combos.
  `HarnessPlaySmoke` PASS (6ccfed7, caad1be). **Falta probarla a mano** (PC y Quest): prueba ordenada en [FISICAS_PRUEBA](../FISICAS_PRUEBA.md).
- **F2** hecha (c2384eb, e6c4ed0, 64176d9): `FracturedProp` (piezas pre-armadas por `FracturedPropSetup`, que llama `FlammableSetup`).
  Se rompen en piezas, se queman por partes, y el viento fuerte desarma los livianos. Tope global 64 PC / 32 Quest.
- **Fuego** (8dd2295, a424f0c): el pasto solo se prende donde el hechizo lo toca (`FireGroundMath`, `GrassFire`).
- **Agua**: (a) empuje `WaterPower` 2,6 y gotas x1,6 + (b) tubo continuo `WaterJetTube`, ambos en 0b11fdb.
  Smoke y Play OK (chequeo `water_jet`; capturas `fisicas_agua_chorro_*`). Falta mirarlo en Quest (es transparente).
- **(c) masa de agua que flota**: activada el 2026-12-07 con el sí directo de Tamara (`WaterOrb`, chequeo de smoke `water_orb`). Falta medirla en Quest.
- **F3** (terreno por bloques): primera zona hecha (ver FISICAS_PLAN, «Plan F3»); el resto queda para después.
- **Smoke de física**: barro, quemado, bocanadas, agua apaga lo que arde con vapor, props F2, viento que desarma, tope de escombros,
  reinicio, bloques F3, chorro, masa de agua y corte con collider cocinado en un job.

## Medir en Quest
Pasos para Tamara y prueba manual F1/F2: [FISICAS_PRUEBA](../FISICAS_PRUEBA.md). `PhysicsProbe` loguea
`[Fisica] BreakableCut|FracturedBreak|Shatter|BlockDig|ColliderAssign: X ms (...)` y, al reiniciar el mundo, `[Fisica] resumen ...`:
```
adb logcat -s Unity | findstr Fisica
```
En el editor de PC `Breakable.Cut` picaba 7-9 ms (antes cocinaba el collider dos veces en el primer corte; ya no). Si en Quest pasa de ~10 ms,
poner `Breakable.DeferColliderBake = true` (cocina el collider en un job; ya probado por el smoke) y medir otra vez.

## Pendiente de TUTORIALES
Estacas del arenero del Archivo (ejercicio C2): pasarlas a `MeshBreaker`/`Breakable`. TUTORIALES manda los nombres; no tocar antes.
El muro del taller de tierra ya es rompible (`Finish()` en `MapStructures.cs` pone `Breakable` a la estructura): no hay que hacer nada.

## Trampas
- Unity siempre abierto; compilar con `AssetDatabase.Refresh()`. Candado `mkdir Logs/unity.lock`; soltar con `papelera.mjs` (el hook bloquea `rmdir`).
- Commits con pathspec (`git commit -m ... -- <rutas>`); archivos nuevos primero con `git add -N`. El índice es compartido.
- `HarnessPlaySmoke.cs` es compartido: antes de commitear mirar `git diff` y no llevarse hunks ajenos.
- Los `.cs` son CRLF. Si una edición falla por «no se encuentra el texto», casi siempre es el final de línea.
- Las piezas de F2 salen de las islas de las mallas `LowPolyMesh`: al regenerar el mapa (`MapBuilder.Build()`) se rehacen solas.
  Si un prop tiene más de 24 partes queda con los cubos de `Shatter`.
- Los props con Rigidbody propio (cajas) no se queman por partes ni los desarma el viento a piezas: ya los empuja entero.
- El smoke puede dar FAIL por chequeos de otras sesiones (mapa, baldosas): mirar cuáles fallan antes de culpar a física.

## Archivos clave
`Scripts/Reactions/`: `ElementPhysics(Math)`, `FracturedProp`, `FractureMath`, `FireGroundMath`, `GrassFire`, `GroundReactions`,
`MudPatches`, `Puffs`, `PhysicsProbe`, `DebrisPool`, `MagicWorld.Handle`. `Scripts/Output/Bodies/WaterSpell.cs` y `WaterJetTube.cs`,
`Scripts/Output/MagicField.cs` (`WaterPower`). `Editor/FracturedPropSetup.cs`, `Editor/PhysicsProfileSetup.cs`.
Tests: `FractureMathTests`, `FireGroundMathTests`, `PhysicsProbeTests`, `WaterJetTubeTests`, `ElementPhysicsMathTests`.
