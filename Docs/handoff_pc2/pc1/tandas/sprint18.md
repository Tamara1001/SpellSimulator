# Tanda sprint18: correr queda prendido hasta que el jugador se queda quieto

Pedido de Tamara: al activar el sprint, que quede prendido hasta quedarse quieto (con un umbral chico). Hoy lo apaga centrar el stick. Vale para VR (clic de L3) y para PC (Shift).

**Entrega como parche:** `Logs/tanda/sprint18/sprint18.patch`, contra origin/pc2 4853a7fa.
- **Orden:** se armó con `escalera17.patch` aplicado antes, que todavía no entró: las dos tocan `PlayerMovement.cs` en lugares distintos. `git apply --check` da OK con escalera17 y sin escalera17. También da OK sobre el árbol actual, que tiene cambios sin commitear de otra sesión en `PlayerInputReader.cs` y `.Hands.cs` (`VrGripRaw`, tanda 17).
- **Compila sin Unity** sobre el árbol + escalera17 + sprint18: Runtime, Editor y Tests OK (`node Logs/tanda/sprint18_compilar.mjs <scratch>`).
- **Fin de línea:** los .cs que ya existían van en CRLF; los nuevos y `GAME_DESIGN.md`, en LF, como en el repo.
- **No necesita Build.**

## Qué cambia
- **Regla nueva** (`SprintLatch`, lógica pura):
  - **Se prende** al apretar el botón de correr: Shift (o L3 de un gamepad en PC), o el toque del clic del stick izquierdo en VR, que ya pedía estar caminando.
  - **No se apaga** al soltar Shift ni al centrar el stick.
  - **Se apaga cuando el cuerpo queda quieto:** menos de 0,3 m/s en horizontal y sin input durante 0,25 s. Un frenazo para girar o un instante con el stick centrado no lo apagan.
  - Empujando contra una pared con el stick no cuenta como quieto.
  - Después de apagarse, para volver a correr hay que apretar de nuevo.
- **PC: igual que VR** (lo que pidió Tamara si había dudas). Mantener Shift sigue funcionando: mientras está apretado no se apaga.
- **VR:** otro toque del stick mientras corre lo apaga, como antes. Mantenerlo 0,8 s o 2,5 s sigue abriendo el cartel de controles y recalibrando la altura, sin cambios.
- **Manos rastreadas, sin cambios:** se corre mientras el pellizco de caminar está lejos. No era parte del pedido.
- **Sigue igual:**
  - `PlayerInputReader.IsRunning` mantiene su significado. `ObjectMover` (Shift + rueda) y `PlayerInteractor` lo leen y no cambian.
  - Agachado o tumbado se usa la velocidad de esa postura, como antes.
  - `PlayerMovement.IsSprinting` queda público para el HUD o la animación, si hace falta.

## `PlayerInputReader.cs` (de Damián: para avisarle)
Cambios mínimos; las líneas son las del archivo con el parche, sobre origin/pc2:
- **L112-115:** `public bool SprintCancelled` (un cuadro: otro toque del stick apagó correr) y `public void StopSprint()` (PlayerMovement suelta el pestillo de VR cuando el jugador queda quieto).
- **L558-564**, en `ReadVr`: se borró `if (!moving) vrSprintLatched = false;` (centrar el stick apagaba correr). Ahora:
  - un toque con el pestillo prendido lo apaga y marca `SprintCancelled`;
  - un toque caminando lo prende.
- No toqué `runAction` ni las asignaciones de teclas.

## Textos
- `Docs/GAME_DESIGN.md` (Controles): «Shift (un toque o mantenida: sigue corriendo hasta que te quedás quieto)». En VR: «Toque del stick izquierdo mientras caminás (sigue corriendo hasta que te quedás quieto, aunque centres el stick; otro toque vuelve a caminar)».
- `Learning/GrimoireTexts.cs`: `Shift` → «correr (sigue hasta parar)».
- `Player/VrControlsPanel.cs`: «Clic del stick: toque en marcha = correr hasta parar».

## Archivos
`PlayerMovement.cs` (`UpdateSprint`, `Running`, `IsSprinting`), `PlayerInputReader.cs`, `SprintLatch.cs` (nuevo), `SprintLatchTests.cs` (nuevo, 4 tests), `GrimoireTexts.cs`, `VrControlsPanel.cs` y `Docs/GAME_DESIGN.md`.

## Pruebas (PC1; un chequeo por cosa)
- EditMode: filtro `SprintLatchTests`.
- Una vez en cada plataforma:
  - **PC:** un toque de Shift caminando. Tiene que seguir corriendo con Shift suelto y dejar de correr al soltar WASD y frenar.
  - **VR:** toque de L3 caminando. Centrar el stick un instante no tiene que apagarlo; quedarse quieto sí, y otro toque también.

## Commit
`git apply Logs/tanda/escalera17/escalera17.patch` (si no entró) y después `git apply Logs/tanda/sprint18/sprint18.patch`. Unity crea los .meta de los 2 archivos nuevos.
Pathspec: `Assets/_Project/Scripts/Player/PlayerMovement.cs Assets/_Project/Scripts/Player/PlayerInputReader.cs Assets/_Project/Scripts/Player/SprintLatch.cs Assets/_Project/Scripts/Player/SprintLatch.cs.meta Assets/_Project/Tests/EditMode/SprintLatchTests.cs Assets/_Project/Tests/EditMode/SprintLatchTests.cs.meta Assets/_Project/Scripts/Learning/GrimoireTexts.cs Assets/_Project/Scripts/Player/VrControlsPanel.cs Docs/GAME_DESIGN.md`. Ojo: en `PlayerInputReader.cs`, solo mis hunks, porque el árbol tiene `VrGripRaw` de otra sesión.
```
Correr: queda prendido hasta quedarse quieto (PC y VR)

Shift o el toque del stick izquierdo prenden correr y ya no lo apaga soltar Shift
ni centrar el stick: se apaga al quedarse quieto (menos de 0,3 m/s y sin input
0,25 s) u otro toque del stick en VR.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
CHANGELOG: «Correr queda prendido hasta que el jugador se queda quieto, en PC (Shift) y en VR (toque del stick izquierdo). Antes lo apagaba soltar Shift o centrar el stick.»
