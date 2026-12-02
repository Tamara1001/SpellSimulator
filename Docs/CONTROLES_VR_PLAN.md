---
tags: [doc, plan, controles, vr]
---
# Plan: explicar los controles según el dispositivo (feedback Quest 3, 2026-12-02)

Problemas de Tamara: (a) «grip» no se entiende; (b) la hotbar muestra siempre teclas de PC; (c) cuesta recordar cómo rellenar tinta, borrar, etc.

## Decisiones
1. **Un solo vocabulario.** «Grip» → **Agarre** (botón del dedo medio) y «Gatillo» (dedo índice); botones **A B X Y**; **Stick**. Primera mención con aclaración («Agarre = botón del dedo medio»).
2. **Iconos sin arte externo.** HUD (UI Toolkit): keycaps con forma por tipo de tecla: circular y de color para A/B/X/Y, píldora para Gatillo/Agarre, rectangular para teclas (clases USS `keycap--round/--pill` en `SpellUI.uss`). Carteles 3D (TMP): `[Agarre]`, `[A]`... se reemplazan por texto en negrita y color (`ControlScheme.ToRich`). La fuente no tiene flechas: se escribe «Stick arriba/abajo».
3. **Hotbar y pistas junto a la mira según dispositivo.** Los textos de las pistas siguen escritos en teclas de PC (una sola fuente); `ControlScheme.ConvertHints(texto, dispositivo)` los traduce a VR / gamepad al dibujar (cacheado, cero allocations por frame). Teclas sin equivalente (Tab, F) se omiten en VR. Dispositivo: `PlatformDetector.IsVR` → VR; si no, gamepad si fue lo último usado (`ControlDeviceTracker`), si no PC.
4. **Ayuda en la mano (VR).** `VrHandHelp`: al mirar un control (≤ 0,8 m, ±30° de la vista) aparece un cartelito sobre esa mano con lo disponible *ahora*: acciones fijas de esa mano + pistas del objeto equipado (mano principal) o agarrado (secundaria), incluyendo «Mojar la pluma en un tintero = rellenar» y la goma. Se arma al cambiar el estado, no por frame.
5. **Carteles de la torre:** `VrTutorialTexts` usa los tokens nuevos. Un cartel de controles por piso queda **para otra tanda** (hay que tocar `MapTutorial`/la escena); el cartel completo sigue en el clic del stick izquierdo (`VrControlsPanel`, con «Agarre»).

## Archivos
- Nuevo `Scripts/UI/ControlScheme.cs` (lógica pura) + `Tests/EditMode/ControlSchemeTests.cs`.
- Nuevo `Scripts/UI/ControlDeviceTracker.cs` (último dispositivo usado).
- `UI/HudController.cs` (SetHints convierte y asigna forma), `UI/SpellUI.uss`.
- Nuevo `Player/VrHandHelp.cs` + `Player/PlayerInteractor.VrHelp.cs` (accesores a manos); se crea desde `VrControlsPanel.Init`.
- `World/VrTutorialTexts.cs`, `Player/VrControlsPanel.cs`, `Learning/GrimoireTexts.cs` (si menciona grip), `Docs/GAME_DESIGN.md`, `CHANGELOG.md`.
- No se toca: lápiz, agarre, `PhysicalTool`.
