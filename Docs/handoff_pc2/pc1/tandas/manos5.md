# Tanda: manos5 (la mano de VR toma la pluma, el lápiz y el pincel en pinza)

**Va DESPUÉS de `manos4.md`.** Pisa 3 archivos con su versión final: `VrArmsRig.cs` de manos2, y `VrHandInput.cs` y `HandGestureMath.cs` de
manos4. Sin Build del mapa ni escenas.
**Compilada fuera de Unity:** `node Tools/pendiente/manos5/manos5_compilar.mjs <scratch>` (árbol + hud-ui2 + manos2 + manos3 con sus
parches + manos4 + manos5): **Runtime OK, Editor OK, Tests.EditMode OK, ManosPalma OK, ManosPinza OK**. Los tests no los corrí.

## Estado antes de esta tanda
- **PC: hecho**, en c3e7645a (tanda manos-manitos). La palma va para escribir y el punto de pinza de la mano va al de la herramienta.
- **VR con mandos: faltaba.** La mano seguía al mando con el puño en el mando, y agarre (vr3) pone ahí el punto de pinza de la pluma.
  Resultado: la pluma salía de adentro del puño, tomada como un puñal.
- **VR con manos: faltaba.** El mando virtual está en la palma, así que la pluma quedaba atravesando la palma y no en los dedos.

## Qué cambia
- **Mandos** (`VrArmsRig`): si la mano lleva una herramienta de dibujo (`PhysicalTool` tipo Pen), la mano se corre para que su punto de
  pinza (entre las yemas del pulgar y el índice, al 55 %) quede en el mando. Ahí agarre pone el punto de pinza de la pluma, a 3,5 cm de la
  punta. Es la misma cuenta que en PC. La palma sigue la del mando (la mano real). Los dedos se cierran solos hasta tocar la pluma
  (`VrGripPose` con las formas de la herramienta): pulgar, índice y mayor la apoyan, anular y meñique quedan doblados. Sin pluma, nada
  cambia.
- **Manos** (`VrHandInput`): con una herramienta de dibujo en esa mano, el mando virtual va a `HandGestureMath.PenPinch`, entre las
  yemas del pulgar y el índice reales. Con la pinza abierta se acerca al nudillo del índice. La herramienta queda en los dedos y los dedos
  del modelo copian los reales. La rotación no cambia, así que la pluma sigue inclinada como con mandos.
- Harness: `VrArmsRig.ControllerPinchError(isRight, item, curls)`.

## 1. Archivos (mover, no copiar)
- De `Tools/pendiente/manos5/` a `Assets/_Project/Scripts/Player/`, reemplazan: `VrArmsRig.cs` (base manos2; ya trae lo de manos2),
  `VrHandInput.cs` y `HandGestureMath.cs` (base manos4; traen lo de manos2 y manos4).
- `Tools/pendiente/manos5/HandPenPinchTests.cs` → `Assets/_Project/Tests/EditMode/` (nuevo; Unity crea el `.meta`).

Si da `error CS`: volver los 3 a la versión de manos4 o manos2, sacar el test y pasarme el error.

## 2. Chequeos y captura
- EditMode: `HandPenPinchTests` (3), `VrControllerPalmTests`, `HandTwoGestureTests`, `HandMobilityTests`. Smoke sin FAIL nuevo; el
  chequeo de PC «la mano sostiene el lapiz» (`PcGripError`) no cambia.
- **Captura con mandos:** `Tools/pendiente/manos5/ManosPinza.RunCommand.cs` como Code de `Unity_RunCommand` (Title «manos5 pinza»), en
  edición y después de compilar. Loguea la distancia de la pinza (esperado < 0,5 cm) y cuánto cerró cada dedo («dedos en pinza: OK»).
  Deja `Docs/Capturas/manos/manos5_pinza_mandos_costado.png` y `manos5_pinza_mandos_jugador.png`.
- **Con manos:** la matriz de agarre (`SpellSimulator/Harness/Run Grip Matrix`), modo vr-manos, filas lápiz y plumas. Ojo: las capturas
  vr-mandos que hay hoy en `Docs/Capturas/agarre/` no muestran la mano (el lápiz ni se ve), así que no sirven para comparar.

## 3. Commit
Pathspec:
```
Assets/_Project/Scripts/Player/VrArmsRig.cs Assets/_Project/Scripts/Player/VrHandInput.cs Assets/_Project/Scripts/Player/HandGestureMath.cs Assets/_Project/Tests/EditMode/HandPenPinchTests.cs Assets/_Project/Tests/EditMode/HandPenPinchTests.cs.meta Docs/Capturas/manos/manos5_pinza_mandos_costado.png Docs/Capturas/manos/manos5_pinza_mandos_jugador.png
```
```
VR: la mano toma la pluma, el lápiz y el pincel en pinza (mandos y manos)

Con mandos, la mano se corre para que su punto de pinza quede en el de la herramienta (a 3,5 cm de la punta, donde la pone agarre),
como en PC: pulgar, índice y mayor la apoyan, y anular y meñique quedan doblados. Antes la pluma salía del puño, tomada como un puñal.
Con manos rastreadas, la herramienta va entre las yemas del pulgar y el índice reales, no en la palma.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## 4. Docs
`Docs/CHANGELOG.md`: «2026-12-07 — Manos VR (PC2): la pluma, el lápiz y el pincel se toman en pinza también en VR (mandos y manos).»
Si KI-163 sigue abierto en `Docs/KNOWN_ISSUES.md` por la parte de VR, cerrarlo con esta tanda.

## Qué probar en el visor
1. Mandos: agarrar la pluma. Mirar la mano: la pluma sale entre el pulgar y el índice, con el mayor debajo, y no del puño.
2. Dibujar en un lienzo apoyando la punta: la punta toca donde se ve.
3. Manos: equipar la pluma desde la muñeca y pellizcar (usar): la pluma queda entre las yemas, no en la palma.
