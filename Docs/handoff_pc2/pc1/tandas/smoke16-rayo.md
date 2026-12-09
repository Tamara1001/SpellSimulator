# Tanda 16 — smoke16-rayo (PC2)

Fallo del smoke: «agarre de cerca: el rayo cercano no toca Easel_Lake0_A_Canvas» (`HarnessNearGrab.Run`).
Base: origin/main **e49387a0**. Sin Play ni Build. Compila fuera de Unity (Runtime, Editor y Tests EditMode: OK).

## Diagnóstico

**El chequeo no pasa por el mapeo del mando.** Usa solo `VrNearGrab.Find`, `NearestPoint`, `AimAt` y un raycast. El gatillo de
Damián no lo afecta y agarre13 tampoco. El fallo es de geometría:

1. **Muestra que cambia.** `PickSources` toma un lienzo por clave, en el orden de `FindObjectsByType`, que no es fijo. Recién
   después ordena. Al regenerar el mapa (4a96b77a / e49387a0) entró `Easel_Lake0_A_Canvas`, que está **acoplado a un atril**. Por eso
   «antes pasaba».
2. **El lienzo acoplado es trigger.** `PhysicalCanvas.Dock` lo desparenta y pone `col.isTrigger = true`. `TopPalm` solo miraba
   colliders sólidos. Sin ninguno, ponía el «mando» encima del centro de la caja. El lienzo está inclinado unos 10° y mide 1,4 m,
   así que ese punto queda a unos 13-14 cm del borde real. Eso es más que `VrNearGrab.Radius` (12 cm): `Find` no encontraba nada.
3. **Rayo rozando.** Aunque el mando esté bien puesto encima del borde, el rayo cercano iba **al punto justo del borde**. En una placa
   inclinada eso baja casi paralelo al papel y puede no tocarlo. Esto también pasa en el juego, con la mano sobre el borde de un
   lienzo de atril.

**La combinación agarre13 + Damián** no rompió el agarre de cerca: el gatillo agarra en el mismo cuadro, porque `UpdateVrHands`
cambia `rayRight` antes de `HandleHover` e `HandleInteraction`. Sí quedó un detalle viejo: `FindVrNear` y `FindVrAssist` mantienen lo
elegido «con el grip apretado» y miraban solo el grip. Con el gatillo como botón de agarrar, lo elegido podía saltar a otro objeto
mientras se apretaba.

## Cambios (`smoke16-rayo/smoke16-rayo-codigo.patch`, 4 archivos, +78 −11)

| Archivo | Cambio |
|---|---|
| `Editor/HarnessNearGrab.cs` | La muestra se recorre por nombre y lleva **un lienzo suelto y uno de atril** (`canvas` / `canvas:atril`). `TopPalm` usa el trigger más alto si el objeto no tiene sólidos. El chequeo apunta con `AimPoint`, como el juego. |
| `Scripts/Player/VrNearGrab.cs` | `Inward = 0.015f`. `AimPoint(c, palm)` = punto más cercano corrido 1,5 cm hacia el centro de la caja, sin pasarse (`TowardCenter`). |
| `Scripts/Player/PlayerInteractor.Vr.cs` | `VrPointerRay` usa `AimPoint`. `VrGrabHeld(right)` = grip **o** gatillo > 0,5 (el mismo umbral con que `FollowVrTriggerGrab` suelta), en `FindVrNear` y `FindVrAssist`. |
| `Tests/EditMode/VrNearGrabTests.cs` | +2 tests: `TowardCenter_EntraUnPocoSinPasarseDelCentro` y `LienzoInclinado_ManoSobreElBorde_ElRayoCercanoLoToca` (placa de 2 mm inclinada 10°, mano 6 cm sobre el borde). |

**`PlayerInputReader` no se toca:** alcanza con `VrGripHeld` y `VrTrigger`, que ya existen. Nada para anotarle a Damián.
**PC sin cambios:** todo está detrás de VR (`VrPointerRay` y `FindVr*` solo corren con mandos).

## Instalar (PC1, en la raíz del repo, sobre e49387a0)

```powershell
git apply Logs/tanda/smoke16-rayo/smoke16-rayo-codigo.patch
git apply Logs/tanda/smoke16-rayo/CHANGELOG.patch
```

No hay archivos nuevos, así que tampoco `.meta`. Si `Docs/CHANGELOG.md` tiene cambios propios sin commitear, el patch igual entra:
se probó contra la copia de trabajo de la PC2.

```powershell
git add Assets/_Project/Editor/HarnessNearGrab.cs Assets/_Project/Scripts/Player/VrNearGrab.cs Assets/_Project/Scripts/Player/PlayerInteractor.Vr.cs Assets/_Project/Tests/EditMode/VrNearGrabTests.cs Docs/CHANGELOG.md
```

Mensaje:

```
Agarre de cerca: el rayo entra en el objeto y el chequeo prueba un lienzo de atril

El smoke fallaba con Easel_Lake0_A_Canvas: la muestra dependía del orden de Find y el
lienzo acoplado es trigger, que TopPalm no miraba. El rayo cercano apunta 1,5 cm hacia
el centro (no roza el borde de un lienzo inclinado) y, con el gatillo apretado, lo
elegido de cerca no salta a otro objeto.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

Compilar sin Unity (opcional): `node Logs/tanda/compilar_smoke16.mjs` (usa `Logs/tanda/smoke16-rayo/archivos`, rutas relativas y sin reflexión).

## Qué verificar en la PC1

1. **Tests EditMode:** los 2 nuevos de `VrNearGrabTests` y el resto en verde.
2. **`HarnessPlaySmoke`:** «VR mandos: agarre de cerca con la mano encima del objeto». El reporte ahora tiene que nombrar un
   lienzo suelto **y** uno de atril. También «lo chico apoyado en la mesa» (la muestra cambió de orden).
3. **Quest** (si se hace build): con la mano sobre el borde de arriba de un lienzo de atril, se resalta y el gatillo lo saca. Con el
   gatillo apretado cerca de dos cosas, no salta de una a otra.

**No verificado:** nada corrió en Unity. Lo del trigger y el «mando» a 13-14 cm sale de leer `PhysicalCanvas.Dock`, el
`MeshCollider` convexo (quad) de la escena y su rotación en `MapBaseline.json`, no de una corrida. Si el chequeo sigue fallando,
pasame la línea `[PlaySmoke] agarre de cerca:` completa.
