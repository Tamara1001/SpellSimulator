---
tags: [doc, handoff, portales, wha]
---
# Handoff PORTALES y modelos WHA (2026-12-07)

Detalle completo en [WHA_MODELOS.md](../WHA_MODELOS.md). Esto es solo el estado al cerrar.

## Hecho y verificado (EditMode + HarnessPlaySmoke PASS en su momento)
- Smoke: chequeo de los 5 portales con anillos (cantidad de anillos y símbolos, collider, código propio en reposo) y del Brushbuddy (`e7a5092`).
- Pedido de Tamara tras probar (`fc91990` escena, `06dcd48` código): el portal del estudio está en el pasto del lazo Nexo-laboratorio, `ValleyShape.StudyPortal` (6,3; −10,4), mirando al norte.
- Código propio de cada portal grabado en relieve en el escalón (`MapStructures.StepCode`); el tablero del mapa lo muestra al apuntar un portal (`TowerMap.PortalCodeLine`).
- Capturas: `Docs/Capturas/portal_estudio_*.png`, `portal_escalon_codigo.png`, `portal_mapa_codigo.png`.

## Hecho pero SIN verificar (EditMode 905/905 PASS el 2026-12-07; el smoke de Play no dio resultado)
- Baldosas que se iluminan al pisarlas: `GlowTile`, `GlowTileMath` (3 tests), `MapGlowTiles.Attach` en `MapBuilder` (`98774c4`) y `CheckGlowTiles` en el smoke (`4c22439`). Las baldosas las coloca ARTE (`MapWhaTiles`, `WhaTilePath`). La escena de MAPA ya las referencia, pero `GlowTileMathTests` pasan (EditMode 905/905). El smoke de Play se lanzó dos veces el 2026-12-07 y quedó en RUNNING sin entrar en Play (Logs/harness-playsmoke.txt), así que `CheckGlowTiles` no se vio correr.

## Pendiente: probar las baldosas (con candado `Logs/unity.lock`)
1. Si el mapa no se regeneró desde `c13b938` (baldosas nuevas de ARTE): `MapBuilder.Build()` y commitear la escena enseguida.
2. `HarnessTestRunner.RunEditMode()` → `Logs/harness-editmode.txt` debe dar PASS, con `GlowTileMathTests`.
3. `HarnessPlaySmoke.Run()` → en `Logs/harness-playsmoke.txt` buscar «baldosas WHA: N con trigger; la pisada se ilumina».
4. A mano: caminar por el tramo de baldosas Nexo→laboratorio; cada una debe encenderse ~2,5 s y apagarse sola. Capturar con el contorno de tinta prendido.

## Pendiente de Tamara (a mano, ver KI-160 y KI-162)
- Portales: girar los aros en PC (rueda, clic, arrastre) y en Quest (calesita), abrir una ruta, subir el escalón sin saltar, leer los símbolos (~10 cm) y el nuevo lugar del portal del estudio.
- Brushbuddy: tamaño, inclinación de la cabeza, viento, huida del fuego, rendimiento en Quest.

## Riesgos
- Los nombres del lore salen sin tilde («Recoleccion», «Region»): es data de `glifos.json`, no se tocó.
- El MCP de Unity se cae y vuelve en algunas sesiones; si el smoke queda en RUNNING, relanzarlo cuando el Editor esté quieto.
- `HarnessPlaySmoke.cs`, `CHANGELOG.md` y `MapBuilder.cs` los tocan varias sesiones: commitear siempre con pathspec y revisar `git diff` antes.
- Sin hacer: faroles de Coco (los hace ARTE con `PropCatalog`), varita y libro (easter eggs), pluma de Coco (después de la entrega; no tocar `ToolModels` ni los tipos de plumas).
- Red: el giro de los aros de los portales no se sincroniza y un cliente no puede abrir rutas (KI-162).
