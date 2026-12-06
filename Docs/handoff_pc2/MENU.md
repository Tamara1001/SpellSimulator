# Traspaso MENÚ → PC2 (2026-12-06)

## Ya en `main`
- `d168fab`: el menú tiene el título «Glyph Atelier» en la cabecera y los botones sin subtítulo (Lora). El jugador aparece sin cartuchos de tinta (`InkCartridgeStock` arranca vacío, `InkSupply.Awake` hace `Clear()`), con chequeo en el smoke.
- `37173e9`: puntos 1-3 del plan estético. Columna con degradé (`menu_column`) y filigrana (`menu_filigree`, con `UISpriteGenerator.GenerateMenuColumn()`). Nunito y Lora en el menú. Pie sin «próximamente». La versión sale de `Application.version`.
- `35fbe82`: créditos con el equipo y sus roles (lo commiteó otra sesión a partir de mis cambios).
- Plan estético y capturas: `Docs/Capturas/menu_{antes,despues,estetica,creditos}.png`.

## Falta
1. **Lentes del laboratorio:** el parche `Docs/handoff_pc2/MENU.patch` está SIN compilar ni probar.
   - Diagnóstico de `Scripts/Lab/LabGazeTagPresenter.cs`:
     - (a) Las etiquetas miraban al revés: el texto salía espejado, el borde dorado tapaba la cara oscura y el texto quedaba detrás de la placa.
     - (b) El texto (`fontSize` 3,4 ≈ 34 cm) no entraba en la placa de 0,62 × 0,2 m.
   - Qué cambia el parche:
     - `LabGazeTags.FacingRotation`: +Z en contra del ojo, sin inclinación, con test EditMode.
     - Placas de 0,9 m de ancho: 0,26 m de alto en la del papel, 0,11 m en las de cajas y atril.
     - Texto de 0,5 (≈ 5 cm) con `Truncate`; la cara oscura y el texto quedan hacia el ojo (z negativa).
     - Las mediciones pasan a 2 líneas.
   - `LabOverlay` (las etiquetas viejas) ya no dibuja nada, porque su `LateUpdate` está vacío, y los `LabLensGate` están retirados. Con los lentes puestos solo aparecen estas etiquetas.
   - Aplicar con `git apply Docs/handoff_pc2/MENU.patch`. Después: compilar, correr EditMode, ponerse los lentes en el banco del laboratorio y capturar en PC.
   - En VR lo mismo (es world-space). Revisar que `m²` exista en el atlas de la fuente de TMP: si no, poner `m2`.
2. **KI-164, la fuente de toda la UI:** en `SpellUI.uss`, `:root` usa `-unity-font` (Nunito) y `.reader` usa Lora. El tema de runtime define `-unity-font-definition`, que tiene prioridad, así que el HUD, el grimorio y el lector se ven en la fuente por defecto, «NotInter».
   - Arreglo: cambiar las dos reglas a `-unity-font-definition: url("project:///Assets/_Project/Art/Fonts/...ttf")`. Es lo mismo que ya funciona en `.mm` de `MainMenu.uss`.
   - Antes de cambiar, capturar el HUD, el grimorio y el lector con `ScreenCapture` en Play. Después, capturar de nuevo y buscar textos desbordados: Nunito tiene otro ancho, y en el menú los recuadros de teclas quedaron más angostos.
3. **Plan estético, puntos 5 a 8 (para después de la entrega):** están en `MENU_plan_estetico.md` de las notas de sesión.
   - Logo más chico, con pulso y parallax (sin parallax en VR).
   - Motes y un volumen URP solo para el menú (medir el costo en Quest).
   - Transición de tinta al jugar.
   - Sonidos de la interfaz.

## Archivos
`UI/MainMenu.uxml`, `UI/MainMenu.uss`, `UI/SpellUI.uss`, `Scripts/UI/MainMenu*.cs`, `Editor/UISpriteGenerator.cs`, `Scripts/Lab/LabGazeTagPresenter.cs`, `Scripts/Lab/LabGazeTags.cs`, `Tests/EditMode/LabGazeTagsTests.cs`.

## Verificar
Compilación limpia, `HarnessTestRunner.RunEditMode()` en verde, `HarnessPlaySmoke.Run()` PASS. Capturas antes y después con `ScreenCapture.CaptureScreenshot` en Play.
