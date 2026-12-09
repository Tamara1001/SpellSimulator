# Tanda 17 — agarre17 (PC2)

Origen: la prueba de Tamara de la build de la tanda 15.
- **Base:** origin/pc2 **4853a7fa** (ya trae smoke16-rayo y la fase A) con **menu-manos17** encima. menu-manos17 se instala primero.
  Todavía no está commiteado: está en la copia de trabajo de la PC2 y copiado en `agarre17/menu-manos17-base.patch`.
- **Compilación:** fuera de Unity, contra una copia limpia de origin/pc2 (`git archive`) + menu-manos17 + agarre17. Runtime, Editor y Tests EditMode: OK.
- **Choque con menu-manos17, resuelto:**
  - `GetVrGripVisual` queda como lo dejó menu-manos17: `VrGripRaw || VrTriggerHolding`. La mano se cierra con el grip crudo y al sostener algo con el gatillo; agarre17 ya no toca esa línea. Con la mano vacía el gatillo no cierra el puño: es la pregunta que menu-manos17 deja abierta para Tamara.
  - En `PlayerInputReader.ReadVr` quedan las líneas `vrGripRaw…` y se quita solo la de `IsInteracting`.
- **Sin Play ni Build.**

## 1. Rayo VR: pose de apuntado del mando

**Antes.** El rayo era el eje de la *grip pose* (la que escribe el `TrackedPoseDriver` en `ManoIzquierdaVR` / `ManoDerechaVR`) girado
90° a mano (`vrRayPitchOffset`). Ese número se ajustó a ojo y en el Quest sale en una dirección rara.

**Ahora.** La mano libre usa la **aim pose de OpenXR**: el control `pointer` del perfil Oculus Touch, que es el que está activo en
Android. Por qué es lo estándar:
- Es lo que usan el rayo del sistema de Meta y el XR Interaction Toolkit: «Aim Position/Rotation» = `{Hand}/pointerPosition` / `pointerRotation`.
- La define el runtime para cada modelo de mando. Sale del frente del mando, a la altura del índice, y apunta hacia donde apunta el mando.
- No hay ángulo inventado que haya que ajustar por modelo.
- La opción «palma con la dirección del índice» es la *palm pose*. Es para manos y no es lo habitual con mandos.

**Cómo se lee.**
- `VrAimPose` (nuevo) lee `pointerPosition/Rotation` y `devicePosition/Rotation` del Input System.
- Guarda la aim pose **relativa a la grip pose**. Es rígida, porque depende solo del modelo de mando.
- Se aplica al transform del mando. Así no importa el orden de actualización entre el Input System y el TrackedPoseDriver.

**Sin mando real** (editor, harness) no hay pose y queda el rayo de antes. Los harness no cambian.

**Lo que no cambia:**
- Las herramientas y estampas en la mano siguen apuntando con su eje. `PhysicalTool.PlaceInHand` las orienta con `VrRayPitch`, y el rayo visible tiene que coincidir con la pluma.
- El agarre de cerca sigue midiendo desde la palma.
- Las manos rastreadas siguen con `vrHands.AimRay` (vr-manos).

## 2. Agarre: gatillo único

| Qué | Antes | Ahora |
|---|---|---|
| Objetos del mundo (cerca o lejos) | Gatillo (Damián). El grip apretaba botones | **Gatillo**. Se sostiene mientras se lo mantiene |
| Herramientas del cinturón, frascos, grimorio | **Grip** | **Gatillo** |
| Soltar el gatillo, con una herramienta | Vuelve al cinturón | Igual |
| Soltar el gatillo, con un objeto | Se soltaba quieto: lo que se iba a tirar caía a los pies | Cae. Con envión sale arrojado, con la velocidad de la mano (agarre-vr4) |
| Libro de la biblioteca | Gatillo | Gatillo, con la misma histéresis |
| Grip | Agarraba en el cinturón y apretaba botones | No agarra ni aprieta. Con la herramienta sostenida por el gatillo, **dibuja a distancia** |
| Toque corto «pegado» | Con grip | Ya no existe con mandos. Sigue con manos rastreadas |

**Bugs de la combinación agarre13 + smoke16-rayo + Damián (la «sensación con bugs»):**
1. **Soltaba y volvía a agarrar solo.** El gatillo agarraba al pasar 0,5 y soltaba al bajar de 0,5. Apoyado justo ahí, la herramienta volvía y volvía a salir del cinturón. Ahora agarra al pasar 0,5 y suelta debajo de 0,25 (`VrGrabInput`, con test).
2. **La pluma dibujaba sola.** Sostener la pluma con el gatillo también era «usar» (`IsUsingTool` = gatillo > 0,1). Desde el cuadro del agarre arrancaba un trazo, y dibujaba a distancia en cualquier lienzo apuntado.
3. **Dos botones distintos.** El cinturón y el grimorio iban con grip y el mundo con gatillo. La herramienta sacada del cinturón no volvía al soltar.
4. **Soltar no arrojaba**, como dice la tabla de arriba.
5. **Lo elegido de cerca saltaba de objeto.** Al mantener lo elegido de cerca, se miraba solo el grip; smoke16-rayo ya lo había corregido. Ahora `FindVrNear` y `FindVrAssist` usan el mismo `VrGrabInput`.

`VrGrabInput` es el único lugar que decide «botón de agarrar»: gatillo con mandos, gesto de agarre con manos rastreadas. Lo usan
el interactor, el cinturón (`VrInventoryBelt`) y el libro en mano (`VrHeldBook`). Se calcula una vez por cuadro, la primera vez que
alguien pregunta, así que no depende del orden entre componentes.

### Dibujar a distancia (confirmado por Tamara el 2026-12-09)

Si soltar el gatillo devuelve la herramienta al cinturón, el gatillo no puede ser también «dibujar»: estaría siempre apretado.
Dejé esto:
- se dibuja **apoyando la punta en el papel** (como hasta ahora);
- **a distancia, con el Agarre** de esa mano.

Una herramienta elegida en la muñeca, que no la sostiene el gatillo, sigue dibujando con el gatillo como antes. Tamara confirmó que queda
así.

## Para Damián (archivos suyos que toqué)

**`PlayerInputReader.cs`** (mínimo, 3 cambios):
1. Nueva propiedad `public bool VrToolHeldByTrigger { get; set; }`. La escribe `PlayerInteractor`, como `VrMainRight`.
2. `ReadVr`: se quitó `if (VrGripDownLeft || VrGripDownRight) IsInteracting = true;`. El grip de los mandos ya no interactúa.
   Con manos, `ReadVrHands` no cambia.
3. `ReadVr`: la línea de `IsUsingTool` pasa a:
   ```csharp
   bool aimUse = VrToolHeldByTrigger ? VrGripHeld(VrMainRight) : VrTrigger(VrMainRight) > 0.1f;
   if (aimUse || World.PhysicalTool.TipPressing) IsUsingTool = true;
   ```

**Lógica del gatillo en `PlayerInteractor.Vr` / `PlayerInteractor.cs`:**
- `VrTriggerPressed` y `FollowVrTriggerGrab` usan `VrGrabInput` (con histéresis).
- Lo soltado sale con `VrDropWithHandVelocity`.
- La identidad se sigue comparando antes de soltar.
- Un trigger grab de herramienta marca `VrToolHeldByTrigger`.
- `HandleUsage` no deja que la pluma arranque un trazo en el cuadro del agarre.

**Textos:**
- **`Docs/GAME_DESIGN.md` (Controles):** cintura, guardar, usar, frasco, soltar con envión, grimorio de la cadera, «Nombres en VR», de qué mano sale el rayo (y que sale de la aim pose), y los dedos al soltar el gatillo. También el anillo del portal y el soporte de la repisa (gatillo).
- **`GrimoireTexts`:** filas de VR Gatillo, Dibujar (nueva), Anillo, Cintura y Libro, y «sacalo de la cintura con el gatillo».
- **`VrControlsPanel`:** Gatillo y Agarre en las dos manos, y el pie del cartel.
- **`PhysicalTool`:** las pistas de VR de la pluma, la goma y el limpiador (lo que muestra la tarjeta de la mano).

## Archivos

- **`agarre17/agarre17-codigo.patch`:** 12 archivos, +377 −48. Va sobre origin/pc2 (4853a7fa) + menu-manos17, verificado con `git apply --check` ahí y sobre la copia de trabajo actual de la PC2. Nuevos: `Scripts/Player/VrAimPose.cs`, `Scripts/Player/VrGrabInput.cs` y `Tests/EditMode/VrGrabInputTests.cs`. Las `.meta` las genera Unity.
- **`agarre17/agarre17-docs.patch`:** `Docs/GAME_DESIGN.md` y `Docs/CHANGELOG.md`. Se aplica directo sobre origin/pc2: el CHANGELOG va encima de la entrada de smoke16-rayo.
- **`agarre17/menu-manos17-base.patch`:** menu-manos17 tal como está en la copia de trabajo de la PC2 (3 archivos). Es solo referencia: lo instala su dueño.
- **`agarre17/archivos/`:** los `.cs` completos (incluye `PlayerInputReader.Hands.cs` de menu-manos17), para `node Logs/tanda/compilar_agarre17.mjs`. Usa rutas relativas y no usa reflexión. Si la copia de trabajo tiene cambios ajenos: `SRC_ROOT=<copia limpia>`.

## Instalar (PC1 o coordinador, en la raíz, sobre origin/pc2 con menu-manos17 ya aplicado)

Commiteá menu-manos17 antes. `PlayerInputReader.cs` y `PlayerInteractor.Vr.cs` llevan cambios de las dos tandas, y si no, el
`git add` de abajo mete los dos en el mismo commit.

```powershell
git apply Logs/tanda/agarre17/agarre17-codigo.patch
git apply Logs/tanda/agarre17/agarre17-docs.patch
```

Abrir Unity para que genere las 3 `.meta` y después:

```powershell
git add Assets/_Project/Scripts/Player/VrAimPose.cs Assets/_Project/Scripts/Player/VrAimPose.cs.meta Assets/_Project/Scripts/Player/VrGrabInput.cs Assets/_Project/Scripts/Player/VrGrabInput.cs.meta Assets/_Project/Tests/EditMode/VrGrabInputTests.cs Assets/_Project/Tests/EditMode/VrGrabInputTests.cs.meta Assets/_Project/Scripts/Player/PlayerInteractor.Vr.cs Assets/_Project/Scripts/Player/PlayerInteractor.cs Assets/_Project/Scripts/Player/PlayerInteractor.Grab.cs Assets/_Project/Scripts/Player/PlayerInputReader.cs Assets/_Project/Scripts/Player/VrInventoryBelt.cs Assets/_Project/Scripts/Player/VrHeldBook.cs Assets/_Project/Scripts/Player/VrControlsPanel.cs Assets/_Project/Scripts/Learning/GrimoireTexts.cs Assets/_Project/Scripts/World/PhysicalTool.cs Docs/GAME_DESIGN.md Docs/CHANGELOG.md
```

Mensaje:

```
VR: rayo desde la pose de apuntado del mando y gatillo único para agarrar

El rayo de la mano libre usa la aim pose de OpenXR (la de Meta y el XRI) en vez del
eje del agarre girado 90°. El gatillo agarra todo (mundo, cinturón, frascos, grimorio)
con histéresis; al soltarlo la herramienta vuelve al cinturón y lo demás cae o sale
arrojado. La pluma sostenida con el gatillo dibuja apoyando la punta o con el Agarre.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

**Build:** sí, para el Quest.

## Pruebas en la PC1 (sin visor)

1. **Tests EditMode:** los 5 de `VrGrabInputTests` y el resto en verde.
2. **`HarnessPlaySmoke`:** sin visor no hay aim pose y el rayo es el de antes, así que lo de agarre tiene que dar igual que con smoke16-rayo. Mirar «controles: gatillo de VR para agarrar y dibujar», «soltar con E» y la matriz de agarre.

## Pruebas en el Quest (Tamara)

1. **Rayo:** con la mano libre, el rayo sale del frente del mando, a la altura del índice, y va hacia donde apunta el mando.
   Comparar con el rayo del menú del sistema de Meta: tiene que coincidir. Con la pluma, la goma o una estampa en la mano, el rayo
   sale de la herramienta como antes.
2. **Gatillo en el mundo:** apuntar a una hoja, una caja y un libro de la mesa. Gatillo: se agarra; mantener: queda; soltar: cae.
   Repetir soltando con un envión: sale arrojado. Probar con cada mano.
3. **Cinturón:** acercar la mano a una ranura con herramienta y apretar el gatillo: sale a la mano. Soltar: vuelve a su ranura.
   Lo mismo con un frasco (cadera derecha) y el grimorio (cadera izquierda). El grip no tiene que hacer nada ahí.
4. **Pluma:** sacada con el gatillo y sin apretar el Agarre, **no** dibuja sola al apuntar a un lienzo. Apoyar la punta: dibuja.
   Apuntar de lejos y apretar el Agarre: dibuja. Soltar el gatillo: vuelve al cinturón.
5. **Temblor del gatillo:** con algo agarrado, aflojar el gatillo hasta la mitad sin soltarlo: no se suelta. La herramienta no
   aparece y desaparece.
6. **Agarre de cerca:** con el mando junto a algo y el gatillo apretado, no salta a otro objeto vecino.
7. **B:** con algo en la mano, toque = soltar, mantener 0,4 s = dejar flotando. Después se vuelve a agarrar con el gatillo.
8. **Botones y perillas:** apuntar y apretar el gatillo los aprieta o los gira, como antes.
9. **Manos rastreadas:** dejar los mandos. Agarrar cerrando la mano y soltar abriéndola anda igual que antes, incluido el cinturón.
10. **Cartel de controles** (mantener el clic del stick izquierdo) y **grimorio → Controles:** dicen lo nuevo.

## No verificado

Nada corrió en Unity ni en el Quest:
- **Nombres de los controles.** `pointerPosition` y `pointerRotation` en el perfil Oculus Touch de OpenXR salen de la documentación de Unity/XRI. Si en el Quest el rayo sigue igual que antes, esos controles no llegan y se está usando el respaldo. Avisame y lo leo por `InputDevices`.
