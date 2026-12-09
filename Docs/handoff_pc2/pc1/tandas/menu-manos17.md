# Tanda 17: menu-manos17. Las manos no se cierran en el menú de VR (prueba de Tamara, build 15)

## Causa
Las manos no se cierran por la compuerta de entrada, no por un componente faltante. Los dedos los anima `VrArmsRig.UpdateGrip`, que corre igual en el menú (por eso las manos se ven y siguen a los mandos). Ese método toma el puño de `PlayerInteractor.GetVrGripVisual`, que leía `inputReader.VrGripHeld(right)`.

Con el menú abierto, `MainMenu` pone `PlayerInputReader.Gate = InputGate.None`. Entonces `ApplyGate()` llama a `ClearVrFrame()`, que deja `VrGripHeldLeft/Right = false` en cada cuadro. Resultado: con el menú abierto el grip nunca llegaba a la pose y la mano quedaba abierta.

Con hand tracking no pasaba: los dedos copian los reales (`FollowTracking`) sin pasar por la compuerta.

## Arreglo (sin tocar `MainMenu*`)
- `PlayerInputReader.cs`: nuevo `VrGripRaw(bool right)`. Es el grip tal cual viene del mando y `ClearVrFrame` no lo borra. Solo sirve para la pose de los dedos.
- `PlayerInputReader.Hands.cs`: el mismo valor crudo, pero con hand tracking (el puño de la mano rastreada).
- `PlayerInteractor.Vr.cs` (`GetVrGripVisual`): la pose usa `VrGripRaw` en lugar de `VrGripHeld`. En juego (`Gate = Full`) los dos valen lo mismo, así que la mano se comporta igual que antes.
- La jugabilidad no cambia: agarrar, soltar y el cinturón siguen leyendo `VrGripHeld` con la compuerta. En el menú no se agarra nada.

**Sobre el gatillo:** en el juego, el gatillo con la mano vacía **no** cierra la mano. Solo la cierra cuando agarra algo con el gatillo (`VrTriggerHolding`), y en el menú no se agarra nada. Con este arreglo, en el menú la mano hace exactamente lo mismo que en el juego: el grip cierra el puño y el gatillo solo hace clic en el panel.
- Si Tamara quiere que el gatillo también cierre la mano, o al menos doble el índice, en el menú y en el juego: es otro cambio, en `VrArmsRig`/`VrGripPose`. Recomiendo preguntárselo antes de hacerlo.

## Verificación
- Compila offline contra origin/pc2 (dcd78441, ya incluido en HEAD): `node Logs/tanda/compilar_menu_estetica.mjs <scratch>` da Runtime OK, Editor OK y Tests.EditMode OK.
- No se agregó un chequeo de smoke porque la pose de los dedos solo existe con el rig de VR. Va en la prueba del visor.
- **Visor:** con el menú abierto, apretar el grip de cada mando tiene que cerrar el puño, y soltarlo lo abre. En el juego tiene que seguir igual: el grip cierra la mano y agarrar y soltar funcionan como antes.
- No hace falta Build del mapa.

## Pathspec
```
Assets/_Project/Scripts/Player/PlayerInputReader.cs Assets/_Project/Scripts/Player/PlayerInputReader.Hands.cs Assets/_Project/Scripts/Player/PlayerInteractor.Vr.cs
```

## Mensaje de commit
```
VR: las manos se cierran con el grip también con el menú abierto (tanda 17)

La compuerta de entrada del menú (Gate = None) borraba VrGripHeld y la pose de los dedos nunca recibía el grip. Nuevo
PlayerInputReader.VrGripRaw (sin compuerta, solo para la pose); GetVrGripVisual lo usa. La jugabilidad sigue con VrGripHeld.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
