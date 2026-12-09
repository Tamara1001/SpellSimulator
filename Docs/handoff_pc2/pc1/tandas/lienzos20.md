# Tanda 20 — lienzos20 (PC2)

Prueba de Tamara: desde que las hojas y libretas van pegadas a la mano (PC, 2026-12-07; VR, KI-176) ya no se pueden alejar ni rotar.
- **Base:** origin/main **2d9a2e7b**.
- **Compilación:** fuera de Unity, contra una copia limpia de origin/main (`git archive`). Runtime, Editor y Tests EditMode: OK.
- **Sin Play ni Build.** Los tests nuevos compilan pero no se corrieron (en la PC2 no se corren).

## Cómo queda

Agarrar una hoja la sigue poniendo **en la mano**, así que dibujar en el aire (KI-176) y Tab mantenida en PC no cambian. Desde la mano se puede **sacar a distancia**, al movedor de antes (`ObjectMover`), y volver:

| | PC | VR (mandos) |
|---|---|---|
| Sacarla de la mano | Rueda hacia adelante, o clic derecho (rotar) | Stick derecho hacia adelante (más de la mitad) |
| A distancia | Lo de antes: rueda = distancia, clic derecho + mouse = rotar, Shift + rueda = inclinar | Sigue al rayo de esa mano, tomada del punto donde estaba la mano; el stick acerca o aleja y la muñeca la gira |
| Soltarla | E (toque: cae) | Soltar el gatillo (cae; con envión, sale arrojada) o B |
| Dejarla fija en un lugar | E mantenida 0,4 s o clic de la rueda: queda flotando ahí | B mantenido 0,4 s: queda flotando ahí |
| Volver a la mano | Rueda hacia atrás estando en la distancia mínima | Stick hacia atrás hasta la distancia mínima (30 cm) |

- **El pase no suelta la hoja.** No cae, no se acopla a un atril cercano y quien la sostiene (`Holdable`, lo único que mira la red) sigue siendo el jugador. Para eso hay `ObjectMover.Transfer()`, que deja de moverla sin `OnRemoteRelease`. En la ida se usa `OnRemoteGrab` del movedor, igual que un agarre a distancia.
- **Al volver**, en VR queda como tabla, con la mano en el borde de abajo (`PlaceSheetInHand`). En PC vuelve a la mano libre. Vibra al salir y al volver.
- **No se activa** con manos rastreadas, con el menú o el grimorio abiertos, con Tab mantenida (PC), ni mientras se hojea o se lee el libro en la mano (VR).
- **Lienzos de atril:** siguen a distancia como siempre, porque `PrefersRemote` los deja fuera.

### Lo que cambia de otros controles

- **VR:** con una hoja en la mano, el stick derecho vertical ya no agacha ni salta. Es lo mismo que ya pasaba al arrastrar algo a distancia (`VrStickVerticalBusy`). El stick a los lados sigue girando, y con un cuaderno pasa la página.
- **PC:** con una hoja en la mano, la rueda es de la hoja. Antes, si además tenías la goma, la rueda cambiaba su tamaño. GAME_DESIGN ya decía «Rueda del mouse (sin nada agarrado)» para la goma, y es igual a como era al arrastrar.

### KI-176 (dibujar en el aire con la hoja en la mano)

No se toca el agarre en la mano: el pase solo ocurre con el stick hacia adelante (VR) o con la rueda o el clic derecho (PC). Al volver a la mano se reaplican `OnInteract`, `PlaceSheetInHand` y `HeldBodySafety.BeginHold`, que es lo que hace un agarre normal: es trigger, no choca con el cuerpo y está en pose de tabla. `PhysicalCanvas.OnInteract` ahora además apaga `remoteHeld` por si viene del movedor. El chequeo del smoke `HarnessVrHeld` no pasa por este código.

## Código

- `Scripts/Player/CanvasReachMath.cs` (nuevo): `GoOut` y `GoBack`, con umbrales de stick 0,5 y −0,5 y 0,9 m de distancia de salida en PC.
- `Scripts/Player/PlayerInteractor.CanvasReach.cs` (nuevo): `HandleCanvasReach` (un llamado por cuadro, antes de la rueda), `SendCanvasOut` y `ReturnCanvasToHand`.
- `Scripts/Player/ObjectMover.cs`: `HoldDistance`, `MinHoldDistance` y `Transfer()`.
- `Scripts/Player/PlayerInteractor.cs`: llama a `HandleCanvasReach`. Con una hoja en la mano, `VrStickVerticalBusy` queda en true y la rueda no cambia el tamaño de la goma.
- `Scripts/World/PhysicalCanvas.cs`: `OnInteract` apaga `remoteHeld`.
- `Tests/EditMode/CanvasReachTests.cs` (nuevo): 4 tests.
- Textos: `Learning/GrimoireTexts.cs` (Rueda, Clic der., Stick der.) y `Player/VrControlsPanel.cs` (mano derecha).

## Entrega

- `lienzos20/lienzos20-codigo.patch`: 8 archivos, +222 −5. Verificado con `git apply --check` sobre origin/main y sobre la copia de trabajo de la PC2. Las 3 `.meta` nuevas las genera Unity.
- `lienzos20/lienzos20-docs.patch`: GAME_DESIGN (Controles: Mano secundaria) y CHANGELOG.
- `lienzos20/archivos/`: los `.cs` completos, para `node Logs/tanda/compilar_lienzos20.mjs` (`SRC_ROOT=<copia limpia>` si hace falta).

## Instalar (en la raíz, sobre origin/main)

```powershell
git apply Logs/tanda/lienzos20/lienzos20-codigo.patch
```

```powershell
git apply Logs/tanda/lienzos20/lienzos20-docs.patch
```

Abrir Unity para que genere las `.meta`, correr los tests EditMode (`CanvasReachTests`) y el smoke (`HarnessVrHeld`, KI-176), y después:

```powershell
git add Assets/_Project/Scripts/Player/CanvasReachMath.cs Assets/_Project/Scripts/Player/CanvasReachMath.cs.meta Assets/_Project/Scripts/Player/PlayerInteractor.CanvasReach.cs Assets/_Project/Scripts/Player/PlayerInteractor.CanvasReach.cs.meta Assets/_Project/Tests/EditMode/CanvasReachTests.cs Assets/_Project/Tests/EditMode/CanvasReachTests.cs.meta Assets/_Project/Scripts/Player/ObjectMover.cs Assets/_Project/Scripts/Player/PlayerInteractor.cs Assets/_Project/Scripts/World/PhysicalCanvas.cs Assets/_Project/Scripts/Learning/GrimoireTexts.cs Assets/_Project/Scripts/Player/VrControlsPanel.cs Docs/GAME_DESIGN.md Docs/CHANGELOG.md
```

Mensaje sugerido:

```
Lienzos: una hoja en la mano se puede alejar, rotar y dejar flotando en un lugar

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## Pruebas

**PC**
1. Agarrar una hoja con E: va a la mano. Mantener Tab: viene a dibujar; al soltar Tab, vuelve a la mano. Dibujar funciona como antes.
2. Rueda hacia adelante: la hoja sale delante de la cámara a ~0,9 m. Más rueda: se aleja; hacia atrás: se acerca.
3. Con la hoja en la mano, clic derecho + mouse: sale a distancia y gira con el mouse (la vista queda quieta). Shift + rueda la inclina.
4. Mantener E 0,4 s (o clic de la rueda): queda flotando donde está. Volver a agarrarla: va a la mano.
5. Desde lejos, rueda hacia atrás hasta el mínimo y una vez más: vuelve a la mano, sin caer.
6. Un lienzo de atril sigue a distancia como antes.

**VR (mandos)**
7. Agarrar una hoja con el gatillo: va a la mano. Dibujar en el aire con la pluma en la otra mano (KI-176): igual que antes.
8. Stick derecho hacia adelante: la hoja se aleja de la mano siguiendo el rayo y vibra al salir. El stick la acerca y la aleja; girar la muñeca la gira. Mientras tanto no salta ni se agacha.
9. Mantener B 0,4 s: queda flotando en ese lugar. Soltar el gatillo con la hoja lejos: cae; con envión, sale arrojada.
10. Stick hacia atrás hasta acercarla del todo: vuelve a la mano como tabla y vibra.
11. Con un cuaderno en la mano: stick a los lados sigue pasando la página, y hojear con la otra mano no la saca.
12. **Multijugador:** sacar la hoja, moverla y dejarla flotando. El otro jugador la ve en el mismo lugar y no puede agarrarla mientras la tenés.
