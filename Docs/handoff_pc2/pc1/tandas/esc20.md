# Tanda 20: esc20. Esc repetido ya no deja la cámara del menú en bucle (PC)

Base: origin/pc2 = main = 2d9a2e7b (fetch hecho).

## Causa
- Abrir la pausa con Esc (`CheckPauseKey` → `ShowMenu` → `TakeCamera(false)`) lleva la cámara desde el jugador hasta la órbita de la torre en 1,6 s.
- Esc con el menú abierto lo cerraba apenas pasaban los 0,05 s de la entrada. `EnterSandbox` → `ReleaseCamera` pega la cámara de golpe al jugador.
- El Esc siguiente volvía a abrir y la animación arrancaba de cero.
- Con Esc repetido se veía la cámara salir, volver de golpe y salir otra vez: el bucle. `ShowMenu` no se llamaba con el menú ya abierto (`CheckPauseKey` solo corre jugando). El problema era cerrar y reabrir al instante.

## Arreglo
- **La transición corre solo al abrir de verdad:**
  - Después de cerrar la pausa, Esc no la reabre durante 0,4 s (`PauseMenuMath.ReopenLockSeconds`, `MainMenu.pauseClosedAt`, que se marca en `EnterSandbox`). Las repeticiones rápidas se ignoran.
  - Pasado ese tiempo, Esc abre normal: es una apertura de verdad y hace el viaje una vez.
- **Con el menú abierto, Esc cierra o vuelve atrás, sin reiniciar nada:**
  - Desde una hoja o desde la pregunta de Sandbox, Esc vuelve atrás, como antes.
  - En la pausa, Esc vuelve al juego solo cuando la cámara ya llegó a la torre (`PauseMenuMath.CanClosePause`). Mientras viaja, Esc se ignora: la transición no se corta ni se reinicia.
- Elegí ignorar las repeticiones y no invertir la animación. Al volver al juego, la cámara sigue pegándose al jugador al instante, como antes, para no robarle el control de la vista al reanudar.
- VR no cambia: allá no hay viaje de cámara y `CheckPauseKey` no corre.

## Verificación
- Compila offline contra 2d9a2e7b con `node Logs/tanda/compilar_menu_estetica.mjs <scratch>`: Runtime OK, Editor OK y Tests.EditMode OK.
- EditMode, 2 casos nuevos en `PauseMenuMathTests`:
  - `EscReopen_IsLockedRightAfterClosing`
  - `EscClose_WaitsForTheCameraToArrive`
- No hubo Play. Prueba en PC:
  - Jugando, Esc abre el menú y la cámara viaja a la torre.
  - Esc durante el viaje no hace nada.
  - Esc con la cámara ya en la torre vuelve al juego.
  - Esc muchas veces seguidas no deja la cámara en bucle: abre, espera al viaje, cierra y no reabre en el mismo golpe.
- No hace falta Build del mapa.

## Pathspec
Solo mis hunks: en el árbol hay cambios de otras sesiones en BrushSpec, PhysicalTool, InkGauge…, que no van.
```
Assets/_Project/Scripts/UI/MainMenu.cs Assets/_Project/Scripts/UI/MainMenu.Settings.cs
Assets/_Project/Scripts/Learning/PauseMenuMath.cs Assets/_Project/Tests/EditMode/PauseMenuMathTests.cs
```

## Mensaje de commit
```
Menú (PC): Esc repetido ya no rehace en bucle el viaje de la cámara a la torre

Cerrar la pausa con Esc y reabrir al instante reiniciaba la transición. Ahora Esc no reabre la pausa durante 0,4 s después de
cerrarla, y mientras la cámara viaja a la torre Esc no la corta (PauseMenuMath.CanOpenPause / CanClosePause, con tests EditMode).

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
