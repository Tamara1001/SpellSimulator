# Tanda 19 — puno19 (PC2)

Decisión de Tamara: con mandos y la mano vacía, el gatillo cierra el puño.
- **Base:** origin/main **64e4ee8c** (ya trae agarre17 y dibujo-vr18).
- **Compilación:** fuera de Unity, contra una copia limpia de origin/main (`git archive`). Runtime, Editor y Tests EditMode: OK.
- **Sin Play ni Build.** El test EditMode nuevo compila pero no se corrió (en la PC2 no se corren).

## Qué cambia

- **Mano vacía:** los dedos siguen al gatillo de forma analógica. Por debajo del 5 % del recorrido la mano queda abierta, así que apoyar el dedo en el gatillo no la mueve. Entre el 5 % y el 90 % se va cerrando, y del 90 % al fondo es puño cerrado. Al soltar el gatillo se abre: el cierre sigue al gatillo con la velocidad de pose que ya había (unos 80 ms de abierto a cerrado).
- **Con algo para agarrar:** el gatillo lo agarra al pasar la mitad, como desde agarre17. Hasta ese momento los dedos ya se van cerrando con el gatillo, y desde ahí cada dedo se apoya sobre el objeto, como antes.
- **El grip** sigue cerrando la mano entera (menu-manos17). Lo sostenido con el gatillo, también.
- **Manos rastreadas:** no cambia nada, los dedos siguen a los reales.
- **Multijugador:** no hizo falta tocar la red. El cierre de cada dedo ya se mide de la pose del modelo y se manda (`VrArmsRig.TryGetHand` → `VrGripPose.MeasuredCurl` → `VrRemoteHands` → `SetCurl`), así que el remoto ve el mismo puño analógico.

Detalle a mirar en la prueba: apuntar a un botón o una perilla con la mano libre y apretar el gatillo también cierra el puño mientras hace clic. Me pareció natural (se ve como «apretar»). Si Tamara prefiere la mano quieta ahí, es una condición más en `GetVrGripVisual`.

## Código

- `Scripts/Player/VrGrabInput.cs`: `GrabTriggerMath.FistStart` (0,05), `FistFull` (0,9) y `FistCurl(trigger)`.
- `Scripts/Player/PlayerInteractor.Vr.cs`: `GetVrGripVisual` devuelve un cierre `float`: 1 con grip crudo o algo sostenido con el gatillo; si no, con mandos, `FistCurl(VrTrigger)`.
- `Scripts/Player/VrGripPose.cs`: `Update` acepta un cierre `float` para la mano vacía. La versión con `bool` queda y llama a la nueva, así que el harness y los tests que la usan no cambian.
- `Scripts/Player/VrArmsRig.cs`: lee el `float`.
- `Tests/EditMode/VrGrabInputTests.cs`: + `ManoVacia_ElGatilloCierraElPunoDeFormaAnalogica`.
- `PlayerInputReader` no hizo falta tocarlo.

## Docs

- `Docs/GAME_DESIGN.md` (Controles): una oración en el párrafo de las manos.
- `Docs/CHANGELOG.md`.
- El grimorio y `VrControlsPanel` no cambian: es la pose de la mano, no una acción nueva.

## Entrega

- `puno19/puno19-codigo.patch`: 5 archivos, +36 −5, verificado con `git apply --check` sobre origin/main.
- `puno19/puno19-docs.patch`: GAME_DESIGN + CHANGELOG.
- `puno19/archivos/`: los `.cs` completos, para `node Logs/tanda/compilar_puno19.mjs` (`SRC_ROOT=<copia limpia>` si la copia de trabajo tiene cambios ajenos).

## Instalar (en la raíz, sobre origin/main)

```powershell
git apply Logs/tanda/puno19/puno19-codigo.patch
```

```powershell
git apply Logs/tanda/puno19/puno19-docs.patch
```

```powershell
git add Assets/_Project/Scripts/Player/VrGrabInput.cs Assets/_Project/Scripts/Player/PlayerInteractor.Vr.cs Assets/_Project/Scripts/Player/VrGripPose.cs Assets/_Project/Scripts/Player/VrArmsRig.cs Assets/_Project/Tests/EditMode/VrGrabInputTests.cs Docs/GAME_DESIGN.md Docs/CHANGELOG.md
```

Mensaje sugerido:

```
VR: el gatillo con la mano vacía cierra el puño de forma analógica

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## Pruebas en el Quest (mandos)

1. **Puño analógico:** con la mano vacía y sin apuntar a nada, apretar el gatillo despacio. Los dedos se cierran de a poco; a medio gatillo, medio puño; al fondo, puño cerrado.
2. **Abrir:** soltar el gatillo. La mano se abre enseguida. Con el dedo apoyado en el gatillo, sin apretar, queda abierta.
3. **Agarrar:** acercarse a un objeto y apretar el gatillo. Los dedos empiezan a cerrarse, al pasar la mitad lo agarra y se apoyan sobre el objeto (no atraviesan). Al soltar, cae y la mano se abre.
4. **A distancia:** apuntar a un objeto lejano y apretar. Lo trae, como antes.
5. **Grip:** el grip sigue cerrando la mano entera, con o sin gatillo.
6. **Pluma del cinturón:** sacarla con el gatillo. La mano la toma en pinza, como antes.
7. **Botones:** apuntar al menú o a una perilla y hacer clic con el gatillo. Funciona igual; la mano se cierra mientras se aprieta (ver el detalle de arriba).
8. **Multijugador:** con dos Quest, apretar el gatillo con la mano vacía. El otro jugador ve el puño cerrarse y abrirse al mismo ritmo.
9. **Manos rastreadas:** soltar los mandos. Los dedos siguen a los reales, sin cambios.
