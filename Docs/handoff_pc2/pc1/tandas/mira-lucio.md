# Tanda: mira-lucio (la mira de Lucio en el HUD por código; afuera el Canvas viejo)

Sesión hud-ui (PC2), 2026-12-08. **Independiente de hud-ui2/3/4**: compila sobre el árbol actual solo (`SOLO=1`) y encima de las tres.
Si se aplica después de ellas, el único archivo compartido con alguna es `HarnessPlaySmoke.cs` (hud-ui3 cambia otra línea) y
`HudController.cs` (hud-ui2 lo parchea en otros lugares: las anclas de esta tanda no se tocan). Orden recomendado:
**hud-ui2 → manos2 → manos3 → hud-ui3 → manos4 → hud-ui4 → mira-lucio** (pero entra en cualquier punto). **Con Build** (para que
UISetup borre el Canvas viejo de Pradera).

## Qué mira se ve hoy en PC y de dónde sale

La del **Canvas viejo** (`Assets/_Project/Prefabs/System/Canvas.prefab`, instancia en Pradera): la escena le agregó un hijo
`Canvas/HUD/Crosshair`, un `Image` de uGUI con el sprite **integrado de Unity «Knob»** (círculo, 100×100 en un canvas de referencia
800×600). **No** está oculto en el juego: `MainMenu.SetCanvases(false)` lo apaga al entrar al menú y `SetCanvases(true)` lo prende en
`EnterSandbox`. El `CrosshairSwap` de Lucio (commit f494fe4c) **no está puesto en ninguna escena ni prefab** (la regeneración del mapa no
lo arma), así que sus sprites hoy no se ven.

## Qué hace

- **Mira de Lucio en el HUD UI Toolkit** (`Hud.uxml` + `SpellUI.uss` + `HudController`): elemento `crosshair` centrado, con
  `crosshair2_idle.png` / `crosshair2_selected.png` de fondo, a 0,65× del sprite (11,7 px / 14,3 px). Mismo criterio que `CrosshairSwap`:
  `HoverInteractable || HoveredObject != null` → selected. Solo PC (en VR y en la vista completa del lienzo se oculta). Cambia la clase
  solo cuando cambia el estado: sin GC por frame. Como está en el uxml, sobrevive a cualquier Build.
- **UISetup** (lo llama `MapBuilder.Build`): `RemoveOldHud` pasa a `RemoveOldCanvas`, que **borra la instancia entera del Canvas viejo**
  (busca la raíz de prefab que sale de `Prefabs/System/Canvas.prefab`, o un «Canvas» con hijos HUD y DEBUG). Se va el bloque que llenaba
  `hiddenCanvases`.
- **MainMenu:** se van `hiddenCanvases` y `SetCanvases` (no quedan usuarios).
- **Panel de depuración F3** (`DiagnosticUIController`): **era lo único que leía Text-Compiler, Text-Predictions y RawImage** (y está
  documentado: `GAME_DESIGN.md` «Panel de depuración | F3 / Retroceso», `GrimoireTexts.cs`). Para no perderlo al borrar el Canvas, ahora
  **se arma solo**: si la escena no trae uno, se crea un `DebugPanel` al cargar la escena, con su propio canvas uGUI y el mismo layout
  (texto de compilación a la izquierda, tensor y predicciones a la derecha). Arranca oculto, F3 lo muestra, igual que antes. Si una
  escena trae las referencias puestas (Escena.unity todavía tiene el Canvas.prefab), usa esas.
- Nada más lee Text-Compiler / Text-Predictions / RawImage (buscado en todo `Assets/`).

## Compila fuera de Unity

`SOLO=1 node Logs/tanda/mira-lucio/compilar_mira.mjs <scratch>` (árbol actual + mira-lucio) → **Runtime, Editor, Tests.EditMode y
el script de capturas OK** (2026-12-08, con hud-ui2 ya en HEAD). Sin `SOLO` compila además encima de hud-ui3/4 (antes de que se
instalaran también daba OK). Los pares del uxml y el uss entran una sola vez cada uno.

## Archivos (pares `rep`, salvo el reemplazo entero)

- `mira-lucio/parche_uxml.txt` → `Assets/_Project/UI/Hud.uxml`
- `mira-lucio/parche_uss.txt` → `Assets/_Project/UI/SpellUI.uss`
- `mira-lucio/parche_hud.txt` → `Assets/_Project/Scripts/UI/HudController.cs`
- `mira-lucio/parche_mainmenu.txt` → `Assets/_Project/Scripts/UI/MainMenu.cs`
- `mira-lucio/parche_uisetup.txt` → `Assets/_Project/Editor/UISetup.cs`
- `mira-lucio/parche_smoke.txt` → `Assets/_Project/Editor/HarnessPlaySmoke.cs` (si hud-ui3 ya entró, va encima sin problema)
- `mira-lucio/src/DiagnosticUIController.cs` → reemplaza `Assets/_Project/Scripts/Debug/DiagnosticUIController.cs` (mismo .meta/GUID)
- Opcional, decidilo vos: `git rm Assets/_Project/Scripts/UI/CrosshairSwap.cs` (+ .meta). No lo usa ninguna escena ni prefab y la mira
  nueva lo reemplaza; sus sprites se quedan (los usa el uss).

## Orden en Unity

1. Capturas «antes» (Play, PC, modo Libre): `CapturasMira.RunCommand.cs` → `Docs/Capturas/hud/mira_antes_{idle,caja}.png`.
2. Aplicar los pares y el reemplazo; compilar.
3. **Build** (borra el Canvas de Pradera; mirar el mensaje de UISetup: «Canvas uGUI viejo quitado=1»).
4. EditMode completa + `HarnessPlaySmoke`: chequeos nuevos «la mira de Lucio tiene su sprite (crosshair2_idle)», «la mira de Lucio
   cambia a selected al apuntar algo agarrable» (pone una caja `Movable` delante de la cámara y recalcula el hover en el acto) y «la mira
   de Lucio vuelve a idle al dejar de apuntar».
5. Capturas «después»: el mismo script (elige el nombre solo) → `mira_despues_{idle,caja}.png`; el log `[CapturasMira]` tiene que decir
   `estadoIdle=1` y `estadoCaja=2`.
6. A mano: F3 en Pradera → aparece el panel de depuración; dibujar un glifo → se llenan tensor y textos.

## Línea para `Docs/CHANGELOG.md`

«**PC: mira de Lucio en el HUD.** La mira cambia de idle a selected al apuntar algo agarrable, ahora armada en el HUD (sobrevive al
Build). Se fue el Canvas uGUI viejo (y su mira «Knob»); el panel de depuración F3 se arma solo por código.»

## Commit

Pathspec: los 7 archivos de arriba (+ `CrosshairSwap.cs`/.meta si se borra) + `Assets/_Project/Scenes/Pradera.unity` (lo cambia el Build:
sin el Canvas) + las 4 capturas de `Docs/Capturas/hud/mira_*.png`.

```
PC: la mira de Lucio pasa al HUD; afuera el Canvas uGUI viejo

La mira (crosshair2 idle/selected, mismo criterio que CrosshairSwap) se arma en el HUD UI Toolkit y sobrevive al Build; solo PC.
UISetup borra la instancia del Canvas viejo; MainMenu ya no lo oculta. El panel de depuracion F3 se arma solo por codigo.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
