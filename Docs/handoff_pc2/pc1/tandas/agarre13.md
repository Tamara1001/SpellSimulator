---
tags: [tanda, vr, agarre]
---
# Tanda agarre13: agarre VR de la prueba del 2026-12-08 (PC2, punto 1)

Base: `origin/pc2` = **e55afe19**. Hecho en la PC2 sin Unity: **nada tocado en `Assets/`**. Todo está en `Logs/tanda/agarre13/`.
Compilado fuera de Unity (Runtime, Editor y Tests EditMode: OK) con `node Logs/tanda/compilar_agarre13.mjs <espejo>`. **Sin Play ni tests corridos.**

## Qué pasaba y qué cambia

| Punto de Tamara | Causa | Arreglo |
|---|---|---|
| 1. Libros y cuadernos al revés | En la mano, `PlaceSheetInHand` elegía la cara que miraba a la cabeza **después** de pegar la hoja a la mano (con la rotación del mando): según el mando, la libreta quedaba con la tapa adelante. A distancia, el grimorio y los lienzos de atril conservaban la rotación del mundo: agarrados de atrás, quedaban al revés. | En la mano, la cara de la tinta siempre mira a la cabeza, derecha. A distancia (VR), al agarrar el grimorio o un lienzo, su cara gira hacia los ojos (`ObjectMover.TryReadableFace`); después sigue la muñeca como siempre. |
| 2. Anclaje donde apuntó el rayo | En la mano iba al borde de abajo (hojas) o al centro (lo demás); a distancia, el centro saltaba a la punta del rayo. | El punto que tocó el rayo (`hoverHit`, leído antes de `OnInteract`) queda en la mano (la hoja 2 cm delante) o en la punta del rayo (`ObjectMover`, `anchorOffset`). Agarrado de una esquina, queda de la esquina. Sin ese punto (bots, harness), como antes. |
| 3. Más precisión | El rayo era la dirección cruda del mando: el temblor de la mano, a varios metros, mueve el punto varios centímetros. | Filtro «one euro» de la dirección del rayo de cada mando (`VrRayFilter`), en el espacio de seguimiento (el giro del jugador no se suaviza): con la mano quieta, el temblor baja ~3 veces; girando a 180°/s se atrasa ~1,5°. Con herramienta o estampa en esa mano, el rayo sigue crudo (apuntan con su transform). La ayuda de puntería usa el mismo rayo. Manos rastreadas: sin cambios (es de vr-manos). |
| 4. Rango del rayo (no se acerca) | Distancia mínima de lo sostenido = radio × 1,5 + 0,7 m: una caja de 0,4 m de radio no bajaba de 1,3 m. | En VR, mínimo 0,3 m de la mano al punto agarrado (el cuerpo no choca con lo sostenido). La distancia inicial es la real del rayo (ya no se sube a 0,9 m). PC sin cambios (`GrabAnchorMath.MinHoldDistance`). |

## Archivos

- `agarre13/agarre13-codigo.patch` (verificado con `git apply --check` sobre e55afe19):
  - `Scripts/Player/ObjectMover.cs`: ancla, mínimo de VR, cara hacia los ojos, `TryBegin(rb, distance, hasPoint, grabPoint)`.
  - `Scripts/Player/PlayerInteractor.Grab.cs`: `TryGrabPoint`, `secondaryAnchored` / `secondaryAnchorLocal`.
  - `Scripts/Player/PlayerInteractor.Vr.cs`: `PlaceHeldInHandVr` / `PlaceSheetInHand` (sobrecarga con ancla; la de 3 parámetros del harness sigue igual), `VrRayFilter` por mando, `VrFarDirection`.
  - `Scripts/Player/HeldPoseMath.cs`: `HandBehind`, `AnchorAt`.
  - Nuevos: `Scripts/Player/GrabAnchorMath.cs` (con `VrRayFilter`) y `Tests/EditMode/GrabAnchorMathTests.cs` (8 tests).
- `agarre13/CHANGELOG.patch`: entrada nueva arriba (también aplica sobre el CHANGELOG con cambios sin commitear de hoy).
- `compilar_agarre13.mjs`: compilación fuera de Unity (rutas relativas a la raíz del repo, sin reflexión).

**No toqué** `PlayerInputReader`, `MainMenu*`, `GraphicsQuality*` ni `Docs/GAME_DESIGN.md` (la sección Controles es de Damián).
Texto propuesto para él, en el párrafo VR de Controles: cambiar «(la mano en el borde de abajo, la cara hacia la cabeza)» por
«(tomados del punto que apuntó el rayo, la cara de la tinta hacia la cabeza)», y agregar: «Lo que se sostiene a distancia queda tomado
del punto apuntado y se puede traer con el stick derecho hasta ~30 cm de la mano; el grimorio y los lienzos giran para quedar de frente.»

## Instalación (PC1, desde la raíz del repo)

```powershell
git apply Logs/tanda/agarre13/agarre13-codigo.patch
git apply Logs/tanda/agarre13/CHANGELOG.patch
```

Después, enfocar Unity para que genere las `.meta` de `GrabAnchorMath.cs` y `GrabAnchorMathTests.cs`, y commitear con pathspec:

```powershell
git add Assets/_Project/Scripts/Player/ObjectMover.cs Assets/_Project/Scripts/Player/PlayerInteractor.Grab.cs Assets/_Project/Scripts/Player/PlayerInteractor.Vr.cs Assets/_Project/Scripts/Player/HeldPoseMath.cs Assets/_Project/Scripts/Player/GrabAnchorMath.cs Assets/_Project/Scripts/Player/GrabAnchorMath.cs.meta Assets/_Project/Tests/EditMode/GrabAnchorMathTests.cs Assets/_Project/Tests/EditMode/GrabAnchorMathTests.cs.meta
```

El CHANGELOG tiene cambios ajenos sin commitear: sumá solo este hunk (`git apply --cached Logs/tanda/agarre13/CHANGELOG.patch`).

Mensaje de commit:

```
Agarre VR: libros y cuadernos al derecho, tomados del punto apuntado, rayo más preciso y traer cerca

Prueba de Tamara del 8/12 (reparto PC2, punto 1). En la mano, la cara de la tinta siempre mira a la
cabeza (antes dependía de la rotación del mando y la libreta quedaba con la tapa adelante); el grimorio
y los lienzos sostenidos a distancia giran hacia los ojos al agarrarlos. El punto que tocó el rayo queda
en la mano o en la punta del rayo (agarrado de una esquina, queda de la esquina). Filtro one euro del
rayo de cada mando (VrRayFilter) para apuntar con precisión. En VR lo sostenido a distancia se puede
traer hasta 0,3 m de la mano (antes una caja no bajaba de 1,3 m). GrabAnchorMath + 8 tests EditMode.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## Build

**Sí, para el Quest** (todo es VR). PC: solo cambia la firma interna de `ObjectMover.Begin`; el comportamiento de PC no cambia.

## Chequeos para la PC1

1. Compilación limpia y EditMode completo: `GrabAnchorMathTests` (8) en verde, y `HeldPoseMathTests` / `VrAimAssistTests` / `VrCanvasViewTests` siguen verdes.
2. `HarnessPlaySmoke` completo: en especial «Matriz de agarre», el agarre cercano (`HarnessNearGrab`), `HarnessVrHeld` (hoja en la mano,
   camino sin ancla) y la vista de frente.
3. En el Quest, con mandos:
   - Agarrar una **libreta** y una **hoja** desde la mesa, apuntando a una **esquina**: queda tomada de esa esquina, con las hojas
     (no la tapa) hacia los ojos y derecha. Probar con el mando en distintas posiciones de muñeca: nunca debe quedar la tapa adelante.
   - Dibujar en la libreta con la pluma en la otra mano (la mano que la sostiene queda detrás, no tapa la hoja).
   - **Grimorio** con el rayo, agarrado de atrás: gira y queda de frente. **Lienzo de atril**: igual.
   - **Caja** con el rayo: queda tomada del punto apuntado; con el stick derecho hacia atrás se trae hasta ~30 cm de la mano.
     Una **roca** también (no debe empujar al jugador).
   - Precisión: apuntar a un frasco o una pluma a 3–4 m con la mano quieta; el punto del rayo no debe temblar. Girar rápido la
     muñeca: el rayo no se atrasa a la vista.
   - Con la **estampa** y la **pluma** en la mano, el rayo coincide con la estampa/la punta (sin filtro).
4. Con manos rastreadas: agarrar una libreta por una esquina con el pellizco (el ancla también aplica; el rayo de las manos no se filtra).

Si algo de esto falla, mandame la línea del smoke o la descripción de lo que se vio y lo ajusto en otra tanda chica.
