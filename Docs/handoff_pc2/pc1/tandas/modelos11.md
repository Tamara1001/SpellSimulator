# Tanda: modelos11 (resultados de la PC1 de la tanda 11: linterna de los easter eggs y cajas del piso 2)

**Necesita Build en la PC1** para ver la linterna. Lo de las cajas es solo una corrección del chequeo y de los docs.

**Compilado fuera de Unity** con `node Logs/tanda/modelos11_compilar.mjs <scratch>`, con y sin `--head`: Runtime, Editor, Tests, `modelos11/chequeo.cs` y `modelos4/captura_cajas.cs` dan OK. En la PC2 no hubo Build ni Play.

## 1. `EasterEgg_Lamp` sin Movable ni Respawnable
- **Causa:** `MapEasterEggs.Place` armaba la linterna fija, solo con collider. Así lo había decidido yo en modelos4, pero el chequeo de esa tanda pedía «los 4 con Movable/Respawnable True» y se contradecía.
- **Arreglo:** ahora se agarra como los otros tres, con `MovablesSetup.MakeMovable(lamp, 0,3 kg, "linterna de Coco", null)`.
  - Va **sin perfil de madera**, así no arde: es latón y vidrio.
  - Tiene su BoxCollider y Respawnable.

## 2. `Chest_Tower2_A/B` y `Crate_Tower2_A/B` no están: es a propósito
- Las 4 se arman en `TowerProps.Alchemy`, el taller de alquimia del piso 2. `TowerProps.Build` dejó de llamar a `Alchemy` en **42b393e6** («Torre v2 rehecha», 2026-11-18). El comentario de `Build` dice que las estaciones y el taller «ya no se arman en la torre».
- Hoy el piso 2 es el tutorial de mover objetos (`MapTutorial`), con su pila de cajas y su barril.
- No se renombraron: en el código no hay otras cajas con esos nombres. El cinturón, que vivía en la mesa de alquimia, ya está en la mesa del estudio (`MapBelt`).
- **El error fue de modelos4**, que contó 7 leyendo las llamadas a `Crate`. Las que volvieron son las 3 de la biblioteca, y la PC1 las ve: 3 de 3.
- Correcciones:
  - el chequeo `modelos4/captura_cajas.cs` ahora busca 3 y no saca la foto del piso 2;
  - el comentario de `TowerProps.Crate`;
  - el CHANGELOG (entrada nueva) y KI-191 («las 7 cajas» pasa a «las 3 de la biblioteca»).
- No las devolví: el piso 2 ya tiene sus cajas del tutorial.

## Pasos (PC2)
1. `node Logs/tanda/modelos11_apply.js`: toca `MapEasterEggs.cs` (la linterna) y `TowerProps.cs` (solo un comentario). Son reemplazos exactos: si el código cambió, falla sin tocar nada.
2. `node Logs/tanda/modelos11_stage.js`: CHANGELOG y KI-191. Stagea solo eso; los dos docs tienen cambios ajenos en el árbol.
3. Commit:
```
node Logs/tanda/modelos11_stage.js --stage-only
git add -- Assets/_Project/Editor/Map/MapEasterEggs.cs Assets/_Project/Editor/Map/TowerProps.cs
git commit -m "Easter eggs: la linterna también se agarra; las cajas de la torre son 3 (modelos11)" -m "La PC1 encontró EasterEgg_Lamp sin Movable ni Respawnable: ahora se agarra como la pluma, la varita y el libro (sin perfil de madera, no arde). Chest_Tower2_*/Crate_Tower2_* no faltan: son de TowerProps.Alchemy, que no se arma desde la Torre v2 (42b393e6); modelos4 contó 7 por error. Corregidos el comentario de TowerProps.Crate y KI-191." -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```
`Logs/tanda/` no se commitea; los scripts quedan para la PC1 por el handoff.

## Para la PC1 (después del Build con este commit)
- **Un solo chequeo:** `Unity_RunCommand` con `Logs/tanda/modelos11/chequeo.cs`, en modo edición, sin Play.
  - No usa reflexión ni escribe archivos.
  - Tiene que terminar en `[modelos11] OK: 4 easter eggs agarrables y 3 cajas de la biblioteca; sin las del piso 2 (a propósito)`.
- **Opcional:** si se quiere la foto de las cajas, `Logs/tanda/modelos4/captura_cajas.cs`, ya corregido. Guarda en `Docs/Capturas/cajas_torre_despues_biblioteca.png`, con ruta relativa.
