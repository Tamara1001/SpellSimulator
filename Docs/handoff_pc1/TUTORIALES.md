# Traspaso TUTORIALES (PC1, 2026-12-07)

Plan aprobado por Tamara: [Docs/TUTORIALES_PLAN.md](../TUTORIALES_PLAN.md). Decisiones: en las zonas, la plantilla aparece como ayuda
después de 2 lanzamientos fallidos; se sacan «levitar» (tierra) y el aro (viento) si no llegan al 80 %; la lámpara del Archivo se
prende con luz (componente propio, fuera de Reactions).

## Hecho (en la rama `wip/bazar-sur-y-estaciones-tutorial`, fce3f29; SIN medir ni regenerar)
- `TutorialChallenges`: 21 ejercicios exactos (un tipo de signo repartido parejo = lo que dibuja la plantilla). Son 8 del Archivo y
  13 de las zonas. `Recipe` = receta de `Data/Spells` con el mismo sello. Los ejercicios que comparten lienzo son **páginas** de una
  estación (`StationOf`/`StationPages`/`CanvasName`).
- `HarnessTutorials`: objetivos `LampLit`, `FireOut`, `RockThrown`; papel «anclado» (las variantes de pose mueven al jugador, no
  el papel); cajas livianas (0,5 kg); caja apoyada sobre el lienzo acostado; si el lienzo real de la estación existe, mide sobre ese.
- Juego: `TutorialPaperGuide` con páginas (plantilla visible en el Archivo, oculta hasta 2 fallos en las zonas, farolito de hecho al
  lanzar el sello pedido, `TutorialSealMatch`), `TutorialPageButton`, `SealPlaque` (sello dibujado junto al lienzo de zona),
  `LightCatchLamp` + `LightCatchRules`.
- `MapTutorialStations` (Editor): un atril fijo por estación, apuntado igual que mide el harness, colgado de su `Struct_*`; arma
  también `Archive_CrushBlock` (Breakable) para «aplastar» en el Archivo. Llamado en `MapBuilder` tras `MovablesSetup`, pero
  **apagado** (`MapTutorialStations.Enabled = false`).
- Tests EditMode nuevos en `TutorialChallengesTests` (receta idéntica, estaciones, sello pedido, cono de luz). Compiló limpio el
  2026-12-07 02:0x en PC1 (antes del traslado a la rama); los tests no se corrieron.

## Falta, en orden (con candado `Logs/unity.lock`)
1. Mergear la rama en main, compilar y correr EditMode (`HarnessTestRunner.RunEditMode()`).
2. `HarnessTutorials.Run("archive", false)` y luego `""`. Leer `Logs/harness-tutorials.txt` hasta `DONE` (~25 min). Con < 80 %:
   ajustar `CanvasAt`/`Aim`/sello en el catálogo (no los umbrales del clasificador). Levitar de tierra ya no está; si `wind.ring`
   no llega, sacarlo del catálogo y del cartel `Sign_WindField_3`.
3. `MapTutorialStations.Enabled = true`, `MapBuilder.Build()`, commit de la escena enseguida. Repetir HarnessTutorials (ahora
   sobre los lienzos reales) y `HarnessPlaySmoke` (+1 chequeo: cada estación tiene lienzo, guía con páginas y, si aplica, lámpara).
4. Capturas de cada atril (`HarnessCapture`), textos de carteles (Archivo: «Calcá la plantilla y lanzá»; quitar «levitar»),
   CHANGELOG, KI-150, HARNESS, STRUCTURE.

## Riesgos
- Nada medido: posiciones del Archivo calculadas desde la escena del 2026-12-06; el bazar sur de MAPA puede tapar algún atril.
- Masas: el builder baja a 0,5 kg las cajas que usan los ejercicios (también las del campo de viento).
- `SealPlaque`: el espejado de X no se vio todavía; si el sello sale invertido, quitar el `0.5f - x`.
- Fuego con temblor se lee como viento (KI-124): puede tirar abajo `fire.*` sin ser culpa del atril.
- Muro del taller: según FÍSICAS, aplastar ya le abre huecos; medirlo antes de tocarlo.
