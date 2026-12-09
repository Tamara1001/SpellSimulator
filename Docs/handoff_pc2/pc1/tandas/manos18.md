# Tanda: manos18 (manos sin mandos: rayo estabilizado, caminar más fácil, menos gestos y con feedback)

De la prueba de Tamara (modo manos, sin mandos): moverse cuesta mucho, al dibujar el rayo va para cualquier lado y los gestos cuestan.
El plan lo aprobó Tamara el 2026-12-08 con tres cambios:
- caminar continuo como forma principal y teletransporte como opción;
- los toques en el dorso salen solo del cartel;
- rayo propio imitando el aim de Meta, sin tocar ProjectSettings.

**Base: origin/pc2 4853a7fa** (fetch hecho; incluye agarre17). La compilación usa `git archive origin/pc2`, así que no entran los cambios sin
commitear del árbol, como el `VrGripRaw` de menu-manos17.

**Compilada fuera de Unity:** `node Tools/pendiente/manos18/compilar_cadena.mjs <scratch>` → **Runtime OK, Editor OK, Tests.EditMode OK,
ManosPalma OK, ManosPinza OK.** No corrí los tests ni Play. Nada nuevo usa reflexión.

## 1. Rayo como el «aim pose» de Meta y XRI (`HandAimMath`, nuevo, puro)
- **Origen:** el rayo sale de la mano, al 60 % del camino muñeca → nudillos del índice y del mayor. Esas juntas no se mueven al pellizcar.
  Antes salía del nudillo del índice, que sí se mueve.
- **Dirección:** del hombro estimado a ese punto. El hombro sigue al **torso**, que acompaña a la cabeza solo más allá de 25° y despacio
  (0,5/s) adentro de esa zona: girar la cabeza ya no mueve el rayo. Antes el hombro salía del giro de la cabeza.
- **Filtro One Euro:**
  - corte mínimo 0,8 Hz con la mano quieta (preciso para dibujar), que sube con la velocidad (β = 4, sin retraso al mover);
  - zona muerta de 0,4°: un temblor más chico no mueve el rayo, y uno más grande lo mueve solo lo que sobra.
- **Congelado del clic:** el rayo se queda quieto mientras el pulgar y el índice se acercan (a menos de 5 cm) y hasta 0,12 s después de que
  empieza el pellizco. Sosteniendo el pellizco para dibujar, vuelve a seguir la mano. Si los dedos se acercan sin pellizcar, se suelta a
  los 0,35 s.
- El filtro va en ejes del rig, así que girar o caminar no lo arrastra.
- `RayBack` pasa de 12 a 6 cm, porque el origen ya está más atrás.

## 2. Moverse
- **Caminar (principal):** mano izquierda, pellizco en el aire y arrastrar, como antes, pero con más margen: zona muerta de 3 cm (antes 1,5),
  recorrido de 12 cm (antes 7) y correr a partir de 17 cm (antes 11). Son `HandGestureMath.WalkStick` y `WalkRun`; el joystick de girar
  sigue con sus 7 cm.
- **Aro visible** (`VrHandFeedback`, nuevo): caminando aparece un aro horizontal donde empezó el pellizco:
  - un aro chico, la zona muerta;
  - un aro grande, «a fondo»;
  - una flecha hasta la mano.

  Es blanco quieto, verde caminando y naranja corriendo.
- **Girar:** mano derecha (la principal), **pulgar arriba** y golpe al costado. Arriba salta y abajo agacha, por el mismo camino que el
  stick (`ReadVrStick`, sin tocar el reader).
  - El puño con el pulgar arriba **no agarra**: solo cuenta con la mano libre y sin nada agarrable al lado.
  - El pellizco del dedo mayor sigue andando, pero ya no está en el cartel.
- **Teletransporte (opción):** se señala con el índice izquierdo (sale el arco) y **se pellizca** enseguida (hasta 0,35 s después de ver
  el destino). Ese pellizco no camina. El toque del pulgar al costado del dedo mayor sigue andando, escondido.

## 3. Menos gestos y con feedback
- **Cartel de controles** (`VrControlsPanel`): primero los gestos de base:
  - apuntar;
  - pellizco = usar, botones y pintar de lejos;
  - puño = agarrar;
  - caminar;
  - girar;
  - reloj de la palma izquierda, con herramientas y los botones de deshacer, soltar, recargar, grimorio, ayuda, altura y limpiar dedo.

  Después vienen pintar y tintas, y una sección de **Extras**: teletransporte, palmas = grimorio, marco, empujar o tirar y sacudir.
  **Los toques en el dorso salieron del cartel**, pero siguen andando. El aviso al pasar a manos también cambió.
- **Anillo de la pinza:** con el pulgar y el índice a menos de 7 cm aparece un anillo en la pinza que se achica a medida que se acercan.
  Al pellizcar se llena del color del uso: amarillo usar, verde caminar o teletransporte, azul menú, naranja agarrar.
- **Cartel del gesto:** cada vez que cambia el gesto reconocido aparece 0,6 s al lado de la muñeca. Los textos son «Pellizco: usar»,
  «Pellizco: caminar», «Puño: agarrar», «Pulgar arriba: girar», «Señalar: teletransporte», «Índice: pintar», etc.
- **No cambié el color del rayo** (tenue / sólido): ese rayo lo dibuja `PlayerInteractor.Vr.cs`, que es de agarre17. El anillo de la pinza
  cumple esa función.

## Archivos (mover, no copiar)
- De `Tools/pendiente/manos18/` a `Assets/_Project/Scripts/Player/`:
  - reemplazan `VrHandInput.cs`, `HandGestureMath.cs`, `VrHandTeleport.cs` y `VrControlsPanel.cs`;
  - son nuevos `HandAimMath.cs` y `VrHandFeedback.cs`.
- `Tools/pendiente/manos18/HarnessVrHands.cs` → `Assets/_Project/Editor/HarnessVrHands.cs` (reemplaza). El caminar ahora prueba 9 cm, y
  agregué el chequeo del pulgar arriba: gira y no agarra.
- `Tools/pendiente/manos18/HandAimTests.cs` → `Assets/_Project/Tests/EditMode/HandAimTests.cs` (nuevo, 5 tests).
- No toca:
  - `PlayerInputReader*` (Damián / menu-manos17);
  - `PlayerInteractor.Vr.cs` ni `VrNearGrab` (agarre17);
  - ProjectSettings, escenas ni prefabs.

## Chequeos para la PC1 (uno por arreglo)
1. EditMode: `HandAimTests` (5) verdes, y además `HandGestureTests` y `HandMobilityTests`, que no cambian.
2. `HarnessPlaySmoke` → `CheckVrHands` en verde, con el pulgar arriba nuevo.
3. Quest, sin mandos (hand tracking):
   - **rayo:** apuntar a un lienzo de lejos y pellizcar para dibujar. El rayo no salta al pellizcar ni tiembla con la mano quieta, y girar
     la cabeza no lo mueve;
   - **caminar:** pellizco izquierdo y arrastrar. Aparece el aro, no arranca con temblores y se puede correr;
   - **girar:** pulgar arriba derecho y golpe al costado. Gira sin agarrar nada;
   - **teletransporte:** señalar con la izquierda y pellizcar;
   - **feedback:** el anillo se cierra antes del clic y aparece el cartel del gesto.

   Buscar en el logcat `[VrHandTeleport]`.

## Commit
Pathspec:
```
Assets/_Project/Scripts/Player/VrHandInput.cs Assets/_Project/Scripts/Player/HandGestureMath.cs Assets/_Project/Scripts/Player/VrHandTeleport.cs Assets/_Project/Scripts/Player/VrControlsPanel.cs Assets/_Project/Scripts/Player/HandAimMath.cs Assets/_Project/Scripts/Player/HandAimMath.cs.meta Assets/_Project/Scripts/Player/VrHandFeedback.cs Assets/_Project/Scripts/Player/VrHandFeedback.cs.meta Assets/_Project/Editor/HarnessVrHands.cs Assets/_Project/Tests/EditMode/HandAimTests.cs Assets/_Project/Tests/EditMode/HandAimTests.cs.meta Docs/CHANGELOG.md
```
Mensaje:
```
Manos sin mandos: rayo estabilizado como el de Meta, caminar con más margen y menos gestos

El rayo sale de la mano (entre la muñeca y los nudillos) hacia donde apunta desde el hombro, que sigue al torso y no a la cabeza;
filtro One Euro, zona muerta de 0,4° y quieto durante el clic del pellizco. Caminar con el pellizco tiene 3 cm de zona muerta y
12 de recorrido, con un aro visible; girar es pulgar arriba y golpe al costado; el teletransporte se confirma pellizcando. El cartel
enseña cuatro gestos de base y el reloj (los toques en el dorso siguen, escondidos), y la mano muestra un anillo de pellizco y el
gesto reconocido.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

**Build:** no hace falta uno propio; se ve en el próximo build del Quest. Sin escenas.

## Docs
- `Docs/CHANGELOG.md` (lo agrega la PC1 al instalar): «Manos sin mandos: rayo estabilizado como el aim de Meta (One Euro, zona muerta,
  quieto en el clic); caminar con más margen y aro visible; girar con pulgar arriba; teletransporte confirmado con pellizco; cartel con
  gestos de base, anillo de pellizco y gesto reconocido.»
- **Para Damián** (es el dueño de `GAME_DESIGN` Controles y `GrimoireTexts`): los controles de manos cambian así.
  - **Caminar:** mano izquierda, pellizco en el aire y arrastrar (aro visible; más allá del aro corre).
  - **Girar:** mano derecha, pulgar arriba y golpe al costado (arriba salta, abajo agacha).
  - **Teletransporte (opcional):** señalar con el índice izquierdo y pellizcar.
  - **Apuntar:** el rayo sale de la mano.
  - **Reloj:** los atajos de deshacer, soltar y recargar se enseñan como botones del reloj. Los toques en el dorso siguen andando, pero ya no
    se enseñan.
