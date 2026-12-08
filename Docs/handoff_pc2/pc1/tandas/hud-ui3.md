# Tanda: hud-ui3 (chuleta, íconos y ControlScheme con los controles VR nuevos de manos3)

Sesión hud-ui (PC2), 2026-12-07. **Orden: hud-ui2 → manos2 → manos3 → hud-ui3.** Solo parches chicos sobre archivos que ya existen
después de hud-ui2. No toca escenas ni assets. Sin Build.

Controles VR aprobados por Tamara (los implementa vr-manos en manos3): **A toque = recargar**, **A mantenida 0,6 s = cambiar la tinta
activa**, **stick derecho arriba = saltar** (la A ya no salta), **la goma ya no cambia de tamaño en VR** y (opción 1) **botón Menú
(≡) izquierdo = pausa**, **Y toque = grimorio** (único botón), **clic del stick derecho = vista de frente del lienzo**.

## Qué cambia

- **Chuleta:** el renglón de recargar pasa a la mano derecha, «[A] Recargar · mantener: cambiar tinta» (sale cuando la pluma se queda
  sin tinta, primero de la lista); se suma «[stick] Arriba: saltar» en la mano derecha; se va el renglón de «Tamaño».
- **Aviso de botón:** recargar muestra el ícono `vr_a` y vibra la mano derecha (antes `hand_dip`, mano principal).
- **Cartel de la mano:** ya no muestra «Tamaño N/M» (en VR la goma no cambia de tamaño).
- **`ControlScheme` (VR):** `R` → `A`, `V` → `A mantenida`, `Espacio` → `Stick der. arriba`; `Rueda`, `5-0` y `1-0` sin equivalente
  (se omiten); opción 1: `Tab` → «Stick der. clic: Vista de frente», `Esc` → `Menú` (`T` → `Y` ya estaba). Así las pistas («R: Recargar tinta» del tintero, «V: cambiar tinta») salen con la A, también en la pista junto al objeto.
- **Pistas de VR de las herramientas** (`PhysicalTool.HudHints`, las muestra la ayuda de la palma): pluma «Gatillo o apoyar la punta:
  dibujar | X: deshacer | A: recargar · mantener: cambiar tinta | B: otro objeto · mantener: arrojar | Stick der. clic: vista de frente»;
  goma igual sin recargar; limpiador «Gatillo | B». Saltar y Menú no van ahí (no son de la herramienta).
- `PlayerAction.InkCycle` y `PlayerAction.Jump` **ya vienen en hud-ui2** (para que manos3 los use).

## Compila fuera de Unity

`node Logs/tanda/hud-ui3/compilar_hud3.mjs <scratch>` (árbol actual + hud-ui2 + hud-ui3) → **Runtime, Editor y Tests.EditMode OK**
(última corrida, con la opción 1 y las pistas de la herramienta). No necesita manos3 para compilar. La lógica pura (glifos, filas de la
chuleta, aviso de recarga) corrida aparte con dotnet: OK.

## Parches (pares `rep`, sobre los archivos ya instalados por hud-ui2)

- `parche_math.txt` → `Assets/_Project/Scripts/Player/ActionFeedbackMath.cs`
- `parche_hintmath.txt` → `Assets/_Project/Scripts/Player/ControlHintMath.cs`
- `parche_glyphs.txt` → `Assets/_Project/Scripts/Player/VrWorldHudMath.cs`
- `parche_worldhud.txt` → `Assets/_Project/Scripts/Player/VrWorldHud.cs`
- `parche_physicaltool.txt` → `Assets/_Project/Scripts/World/PhysicalTool.cs` (sin cambios ajenos al armar la tanda)
- `parche_tests_controlscheme.txt` → `Assets/_Project/Tests/EditMode/ControlSchemeTests.cs` (3 aserciones con el mapa nuevo)
- `parche_smoke.txt` → `Assets/_Project/Editor/HarnessPlaySmoke.cs` (chequeo «controles»: la traducción de Tab ahora es «Stick der. clic:
  Vista de frente»). Toca solo la parte `vrHints == …` de la línea que también cambia `manos3_ayuda.patch` (la parte `handHelp`).
  **Aplicar después de manos3:** su parche es un `git diff` que lleva esa línea entera como contexto y falla si este par entró antes.
  Coordinado con vr-manos.
- `parche_controlscheme.txt` → `Assets/_Project/Scripts/UI/ControlScheme.cs` (sin cambios ajenos al armar la tanda)
- `parche_tests_af.txt` → `Assets/_Project/Tests/EditMode/ActionFeedbackMathTests.cs`
- `parche_tests_hint.txt` → `Assets/_Project/Tests/EditMode/ControlHintMathTests.cs`
- `parche_tests_glyphs.txt` → `Assets/_Project/Tests/EditMode/VrWorldHudMathTests.cs`

## Chequeos

- EditMode: `ActionFeedbackMathTests`, `ControlHintMathTests`, `VrWorldHudMathTests` + la corrida completa.
- Quest (con manos3): vaciar la pluma → en el cartel derecho «[A] Recargar…»; A → «[A] Tinta cargada» junto a la mano derecha;
  apuntar a un tintero → «[A] Recargar tinta» junto al tintero.
- Ojo **docs de controles** (regla de CLAUDE.md: `GAME_DESIGN.md`, `GrimoireTexts.cs` y `PlayerInputReader` van juntos): los toca manos3.
  La ayuda de la palma (`VrHandHelpText.Compose`) agrega arriba «Tintero: Mojá la punta…» para la pluma: con la A para recargar es
  redundante y, con 5 renglones como máximo, deja afuera «vista de frente». Si molesta, sacar esa línea (dueña: vr-manos).

## Línea para `Docs/CHANGELOG.md`

«**VR: chuleta y pistas con los controles nuevos.** Recargar con A (mantener: cambiar tinta) y saltar con el stick derecho arriba en la
chuleta, el aviso de botón y las pistas junto al objeto; sin renglón ni cartel de tamaño de la goma.»

## Commit

Pathspec: mis hunks de los 9 archivos de arriba.

```
VR: chuleta, avisos y pistas con los controles nuevos (A recarga, stick arriba salta)

Recargar pasa a la A del mando derecho (mantener: cambiar tinta) y saltar al stick derecho arriba; ControlScheme traduce R/V/Espacio a
esos botones y deja la rueda sin equivalente en VR. Sin renglón ni cartel de tamaño de la goma.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
