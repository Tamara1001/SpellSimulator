# Matriz de agarre (PC · VR mandos · VR manos)

Corrida del 2026-12-07 con `HarnessGripMatrix` (menú *SpellSimulator/Harness/Run Grip Matrix*, commit 6ac95e7a).
Datos crudos: `Logs/agarre/grip.txt`. Capturas: [Capturas/agarre/](Capturas/agarre/) (`<modo>-<item>-jugador.png` y `-costado.png`).

> **Los datos de VR de esta corrida (2026-12-07 19:55) NO VALEN**: los rompió el banco, no el juego (diagnóstico confirmado por vr-manos). Se repite con el banco corregido (tanda `Logs/tanda/agarre.md`, corrida 2).

**Resumen honesto.** Solo la columna **PC** es una medición válida. La columna **VR mandos** salió inválida por una falla del
banco, no del juego: el banco pasa a VR *después* de que `PlayerInteractor.Start` ya armó el jugador de PC. Por eso queda sin
`InitVr`, con los puntos de agarre de PC y sin el `VrHandInput`. La columna **VR manos** no corrió por la misma causa. Las
dos columnas de VR hay que repetirlas con el banco corregido (ver «Qué falta»). Dibujar con la herramienta en la mano no
se prueba en este banco: para PC está `HarnessRealInput` / *Canvas Matrix*.

## Los 5 problemas más graves

| # | Problema | ¿Bug real o banco? | Causa probable |
|---|---|---|---|
| 1 | **PC: el lápiz, la pluma y el pincel no se sostienen como un lápiz.** Asoman de costado entre el índice y el mayor, como un cigarrillo, horizontales y con la punta 18° de la mirada. Los dedos no los rodean. ([lápiz](Capturas/agarre/pc-lapiz-costado.png), [pincel](Capturas/agarre/pc-pincel-costado.png)) | **Real** (es la queja de Tamara). vr-manos ya tiene el arreglo en la tanda `manos-manitos`, sin compilar: una pinza para escribir (KI-163). La punta queda 50° hacia abajo, el agarre a 3,5 cm de la punta, y el punto entre el pulgar y el índice va a ese agarre, con la palma para escribir. En la corrida 2 lo esperable es pulgar e índice sobre la herramienta, no el puño cerrado. | Ángulo fijo de −72° para todas las herramientas: `Scripts/World/PhysicalTool.cs:103` (`PcHoldPitch`) y `:243` (`Quaternion.Euler(PcHoldPitch,0,0)`). El centro del puño va al punto de agarre con una palma estimada: `VrArmsRig.UpdatePcArm` (`handForward`/`palmNormal`). No existe una pose de «agarre de lápiz» (pinza pulgar–índice–mayor). |
| 2 | **Los dedos no se cierran sobre la herramienta en la mano** (puño medio abierto en todas las capturas de PC). | **Descartado: el collider apagado no es la causa** (lo revisó vr-manos) | `VrGripPose` junta los colliders con `GetComponentsInChildren(false, …)`, que incluye los componentes apagados, y `VrGripShape` está hecho para eso: si el collider está apagado, usa la caja de la malla. El puño medio abierto en PC viene de la orientación del punto 1, y se arregla con la pinza para escribir del punto 1 (tanda `manos-manitos`). |
| 3 | **VR mandos: no hay agarre por cercanía.** Con el mando encima del objeto y en pose natural, el rayo no encontró **ninguno** de los 11 objetos (`rayo pose natural: NO` en todas las filas). | **Real** (por diseño actual, pero explica «no puedo agarrar el lápiz») | El agarre con mandos se elige solo por el rayo, y el rayo sale a 90° del eje del mando: `PlayerInteractor.cs:38` (`vrRayPitchOffset = 90`), `HandleHover` en `PlayerInteractor.Hints.cs` (~173) y `VrPointerRay` en `PlayerInteractor.Vr.cs:188-194`. Sin una esfera de cercanía, algo que está debajo de la mano no se puede agarrar. Ojo: este dato vale aunque el resto de la columna VR sea inválido, porque el rayo usa `vrRayPitchOffset` y el transform del mando, y no depende de `InitVr`. Aun así, se confirma en la corrida 2. |
| 4 | **VR: la herramienta apunta a lo largo del rayo (90° del mando)**, no como sale de un puño. La brocha quedó a 144° de la mirada. | **A propósito, falta ver cómo queda** (`PhysicalTool.cs:236`: punta y rayo tienen que llegar juntos al lienzo). Con las manitos flotantes (KI-186) puede verse rara: se mira en la corrida 2. | `PhysicalTool.cs:234-241` orienta la punta con `PlayerInteractor.VrRayPitch`. Leyendo el código, la herramienta queda perpendicular al mango del mando. Que eso se sienta bien depende de cómo Tamara sostiene el mando. |
| 5 | **PC: el lienzo, la libreta y el tintero flotan delante de la cara**, lejos de las manos ([lienzo](Capturas/agarre/pc-lienzo-jugador.png)). Las manos quedan abiertas debajo. | **A decidir** (puede ser a propósito: el lienzo de PC se sostiene «flotando» para dibujar) | `PlayerInteractor.GrabSecondary` / `PlaceSheetInHand` (KI-176). Si se quiere que en PC se vea en la mano, la pose está en `VrArmsRig.UpdatePcArm`. |

Dudas que quedaron (sin evidencia suficiente para llamarlas bug):
- **Soltar en PC:** las herramientas caen con hasta 6 m/s y se desplazan unos 1,7 m. La mayor parte de eso es la caída libre
  desde la mano hasta el piso (≈1,2 m da ≈4,9 m/s). El exceso podría venir de que `PhysicalTool.OnDrop` (`PhysicalTool.cs:250-260`)
  vuelve a prender el collider dentro de la cápsula del jugador. El banco marcó «cuerpo SI» en las 4 herramientas, pero su
  chequeo de cuerpo usa cualquier `CapsuleCollider` hijo del jugador, así que puede ser falso positivo. Para medirlo bien
  hay que soltar sobre el pedestal.
- Hay un objeto oscuro en el hombro izquierdo del avatar en las capturas de costado (¿herramienta guardada?). Revisar.

## Matriz

✅ funciona · ⚠️ agarra pero mal · ❌ no agarra · — no medido / inválido

| Ítem | PC | VR mandos (inválido, ver arriba) | VR manos | Capturas |
|---|---|---|---|---|
| Lápiz | ⚠️ agarra; de costado entre los dedos, punta 18° de la mirada | — rayo natural NO / apuntando sí | — no corrió | [pc](Capturas/agarre/pc-lapiz-jugador.png) · [costado](Capturas/agarre/pc-lapiz-costado.png) · [vr](Capturas/agarre/vr-mandos-lapiz-jugador.png) |
| Pluma fina | ⚠️ igual que el lápiz | — rayo NO / NO | — | [pc](Capturas/agarre/pc-pluma-jugador.png) · [costado](Capturas/agarre/pc-pluma-costado.png) · [vr](Capturas/agarre/vr-mandos-pluma-jugador.png) |
| Pincel | ⚠️ igual que el lápiz | — rayo NO / NO | — | [pc](Capturas/agarre/pc-pincel-jugador.png) · [costado](Capturas/agarre/pc-pincel-costado.png) · [vr](Capturas/agarre/vr-mandos-pincel-jugador.png) |
| Brocha | ⚠️ igual; mano a 3 cm del punto | — rayo NO / sí | — | [pc](Capturas/agarre/pc-brocha-jugador.png) · [costado](Capturas/agarre/pc-brocha-costado.png) · [vr](Capturas/agarre/vr-mandos-brocha-jugador.png) |
| Lienzo fino | ⚠️ agarra; flota delante, lejos de las manos | — rayo NO / sí | — | [pc](Capturas/agarre/pc-lienzo-jugador.png) · [costado](Capturas/agarre/pc-lienzo-costado.png) · [vr](Capturas/agarre/vr-mandos-lienzo-jugador.png) |
| Libreta | ⚠️ igual que el lienzo | — rayo NO / sí | — | [pc](Capturas/agarre/pc-libreta-jugador.png) · [costado](Capturas/agarre/pc-libreta-costado.png) · [vr](Capturas/agarre/vr-mandos-libreta-jugador.png) |
| Tintero | ⚠️ igual que el lienzo | — rayo NO / sí | — | [pc](Capturas/agarre/pc-tintero-jugador.png) · [costado](Capturas/agarre/pc-tintero-costado.png) · [vr](Capturas/agarre/vr-mandos-tintero-jugador.png) |
| Sello | ✅ agarra; mano a 3 cm | — rayo NO / sí | — | [pc](Capturas/agarre/pc-sello-jugador.png) · [costado](Capturas/agarre/pc-sello-costado.png) · [vr](Capturas/agarre/vr-mandos-sello-jugador.png) |
| Libro | — **banco:** tomó un cartel de pared (`Note_Tutorial_Book`), no un libro | — rayo NO / NO | — | [pc](Capturas/agarre/pc-libro-jugador.png) · [vr](Capturas/agarre/vr-mandos-libro-jugador.png) |
| Caja | ✅ agarra | — rayo NO / NO | — | [pc](Capturas/agarre/pc-caja-jugador.png) · [costado](Capturas/agarre/pc-caja-costado.png) · [vr](Capturas/agarre/vr-mandos-caja-jugador.png) |
| Roca | — **banco:** no encontró una roca levantable por nombre | — | — | — |
| Caja lejana (a distancia) | ✅ agarra a 3 m | — rayo NO / sí | — | [pc](Capturas/agarre/pc-lejos-jugador.png) · [costado](Capturas/agarre/pc-lejos-costado.png) · [vr](Capturas/agarre/vr-mandos-lejos-jugador.png) |

### Por qué la columna VR mandos no sirve (y la de manos no corrió)

`PlatformDetector.SimulateVrForHarness()` solo prende el rig de VR. Pero `PlayerInteractor.Start` (`PlayerInteractor.cs:115-126`)
ya corrió en modo PC: hizo `VrArmsRig.MountPc` y salió sin llamar a `InitVr`. En consecuencia:
- Los puntos de agarre siguen siendo los de PC. La herramienta queda colgada de un punto apagado, a 1,2 m del mando:
  `mano_cm` da 117–433 y las capturas de VR muestran las manos vacías.
- No se crea `VrHandInput` (`PlayerInteractor.Vr.cs:89`), y por eso «VR manos: no hay VrHandInput en el rig».
- Además, sin grip simulado, `HandleVrRelease` (`PlayerInteractor.Vr.cs:247`, la rama `lost`) suelta lo de la mano
  secundaria en el cuadro siguiente. Eso pasa en el banco, no en el visor.

Respuesta a la pregunta del coordinador: el rayo simulado **sí apunta**. Apuntándolo a mano encontró 7 de 11 objetos, y los
4 que no encontró se pueden explicar por el radio o la máscara del rayo, a revisar. Que «no agarra» en VR es culpa del banco. Lo que sí es
real, y no depende del banco, es el punto 3: con la mano encima, sin apuntar, no se agarra nada.

## Qué falta (corrida 2)

1. Corregir el banco para que el jugador arranque en VR antes de `Start`: llamar a `InitVr` por reflexión después de simular,
   con los puntos de agarre de los mandos. Mejor todavía: un gancho del Harness en `PlatformDetector` que se pueda prender
   antes de entrar en Play.
2. Simular el grip apretado mientras se sostiene (hoy no hay forma: la entrada es `<XRController>{RightHand}/grip`).
3. Elegir bien el libro (un `GrimoireGrab` o un tomo de la mesa) y la roca del tutorial.
4. Soltar sobre el pedestal para separar la caída libre de un posible empujón al soltar.
5. Hand tracking: simularlo es posible (`VrHandInput.Feed` con el componente apagado, como ya hace el banco). Falta el punto 1.
