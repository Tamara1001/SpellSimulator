# espejo20: el vestidor del espejo se cierra (E, Esc, B, alejándose)

Patch: `Logs/tanda/espejo20.patch`, sobre **origin/main 2d9a2e7b**. Se aplica limpio sobre main y sobre el pc2 local (que está en 2d9a2e7b). Toca 6 archivos.
Compilado fuera de Unity (Runtime, Editor y Tests OK). Tests: `MirrorWardrobeMathTests` 3/3, más VrPostProcess y GraphicsOptions de control, 21/21 en total. **Sin Play:** falta probarlo en PC y en el Quest.

## Causa

- **E:** el interactor llama a `MirrorWardrobe.Press()`, que siempre llamaba a `Grimoire.OpenCharacter()`. Esa función empieza con `if (IsOpen) Close();` y después vuelve a abrir el libro. Resultado: E sobre el espejo cerraba y reabría el libro en el mismo cuadro, y nunca quedaba cerrado.
- **Esc:** en el código ya cerraba el grimorio (`Grimoire.Update`, «Esc con el libro abierto lo cierra», y `MainMenu.CheckPauseKey` no abre la pausa si el libro está abierto). No encontré nada que lo bloquee en la página Personalizar. Si en la PC1 Esc tampoco cierra, el motivo no se ve leyendo el código: pasar el log.
- **B (VR):** el grimorio no lo escuchaba. B es «soltar / dejar flotando» del `PlayerInteractor`, así que con la herramienta en la mano la soltaba.
- **Alejarse:** solo cerraba el retorno al inventario del propio grimorio, a 3,5 m **del libro** y después de unos segundos. El libro queda flotando junto al jugador, así que al alejarse no pasaba casi nunca.

## Arreglo

- **`MirrorWardrobe`:**
  - `Press()` alterna: si el vestidor está abierto desde ese espejo (libro abierto en Personalizar), lo cierra; si no, lo abre como antes. El cartel cambia a «Cerrar apariencia» mientras está abierto. Vale para E en PC y para el gatillo apuntando en VR.
  - El componente solo corre (`enabled`) mientras el vestidor está abierto desde ese espejo. Cada cuadro:
    - si el libro se cerró por otra vía («Listo», Esc, Tab) o cambió de página, se apaga;
    - **B en VR** (`VrBackPressed`) lo cierra;
    - **alejarse** lo cierra: la distancia horizontal de los ojos a la superficie del espejo pasa de máx(distancia al abrir + 1,5 m, 3 m). La regla está en `MirrorWardrobeMath.WalkedAway`, con tests. Cuenta desde donde se abrió porque en VR se abre apuntando desde hasta 8 m.
- **`PlayerInputReader`** sigue el patrón de `VrPrimaryClaimed*` de VrHeldBook:
  - `VrReleaseClaimed` (lo prende el vestidor al abrir y lo apaga al cerrarse o al deshabilitarse). Mientras está prendido, B (y el dorso de la mano derecha con hand tracking) no da `VrReleasePressed` ni `VrReleaseHeld`, así que **no suelta la herramienta**.
  - El pulso llega igual en `VrBackPressed`.
  - Fuera del vestidor no cambia nada.
- **Esc:** sin cambios, sigue en el grimorio.
- **Docs:** GAME_DESIGN (Vestidor: cómo se cierra) y CHANGELOG.

## Para probar (PC1)

1. **PC:**
   - E en el espejo abre; E otra vez apuntando al espejo cierra.
   - Abrir y cerrar con Esc: no tiene que aparecer la pausa.
   - Abrir y caminar unos 2 m hacia atrás: se cierra solo.
2. **Quest:**
   - Gatillo apuntando al espejo abre; gatillo otra vez cierra.
   - Abrir con la herramienta en la mano y apretar B: se cierra y la herramienta **sigue en la mano**.
   - Con el vestidor cerrado, B vuelve a soltar como siempre.
   - Abrir desde lejos (5–8 m) y quedarse ahí: no se cierra. Retroceder 1,5 m: se cierra.

## Archivos

- `Scripts/Learning/MirrorWardrobe.cs` (+`MirrorWardrobeMath`)
- `Scripts/Player/PlayerInputReader.cs`
- `Scripts/Player/PlayerInputReader.Hands.cs`
- `Tests/EditMode/MirrorWardrobeMathTests.cs` (nuevo, sin `.meta`: Unity lo genera)
- `Docs/GAME_DESIGN.md`
- `Docs/CHANGELOG.md`
