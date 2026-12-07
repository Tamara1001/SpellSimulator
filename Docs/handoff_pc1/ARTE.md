---
tags: [handoff, arte]
---
# Handoff ARTE (PC1, 2026-12-07)

Plan de referencia: [ARTE_REWORK_PLAN.md](../ARTE_REWORK_PLAN.md) · detalle anterior: [ARTE_HANDOFF.md](../ARTE_HANDOFF.md).

## Hecho y verificado (en `main`, con escena regenerada y smoke del bloque en verde)
- **Veta por pieza** (`DetailGrain`, UV2) y **contorno de tinta** (pass `InkOutline` en `StylizedLit`, normal suavizada en tangent, apagable por calidad).
- **Portales** en madera pintada y latón; **flechas de los postes** sin triángulos oscuros y con más luz (`ArrowStep 0.32`).
- **Árboles**: pino, roble y abedul con 3 variantes (`TreeBuilder`, propuesta opción A), dos submallas tronco/copa y la cápsula por especie.
- **A2**: importador `WhaModelImportRules` + catálogo `WhaProps` (hornea los FBX WHA a `LowPolyMesh`). Linterna de Coco en los faroles de torre,
  laboratorio, Archivo, atriles y tutorial; baldosas WHA en el camino Nexo → laboratorio con enganche `World/WhaTilePath` (lo usa `GlowTile`).
  Escena `8381190`, capturas `Docs/Capturas/arte_a2_*.png`.

## Hecho, compilado y testeado, pero SIN escena regenerada
- `c13b938`: baldosas solo A/B (sin la de medio círculo), 1,5x, tinte gris oscuro y en fila alineada (8 baldosas); linterna de Coco en el
  farol de cada puesto del bazar (`MapRestocker`). EditMode 889/889. Falta `MapBuilder.Build()`: genera `Art/Generated/Wha_Tile_*`,
  `Shop_Lantern` y `Materials/ShopClothSlate.mat` (lo usa el puesto de runas), que entran con la escena.

## Pasos para verificar lo pendiente
1. Candado (`mkdir Logs/unity.lock`), Unity abierto en `Pradera.unity`, compilación limpia.
2. `MapBuilder.Build()` → si `Data/MapOverrides.json` trae un Canvas 960x540 falso: `git checkout` de ese archivo.
3. Commit con pathspec de `Assets/_Project/Scenes/Pradera.unity`, `Assets/_Project/Art/Generated` y `ShopClothSlate.mat(.meta)`.
4. `HarnessPlaySmoke.Run()`: «arte A2» (≥6 baldosas, contorno, `TileAt`) y «baldosas WHA … la pisada se ilumina» en verde.
5. Capturas: camino Nexo → laboratorio desde (3,2; 1,6; −9,6) mirando a (4,2; 0; −6,4), y un puesto del bazar de cerca.

## Pendiente / ideas (no empezadas)
- A3–A6 del plan (kit de escritura, muebles destructibles con FISICAS, torre/estructuras, terreno por bloques).
- Árboles opción B (pack CC0 por Blender): solo después de la entrega, ver [propuesta_arboles.md](../Arte/propuesta_arboles.md).
- `WHA_LanternPost` está en el catálogo pero no se usa en el mapa (podría ir en las puntas del camino de baldosas).

## Esperan el sí de Tamara
- Árboles opción B (arriba) y dónde poner `WHA_LanternPost`. La pluma de Coco **no** entra (no se tocan los tipos de plumas).
