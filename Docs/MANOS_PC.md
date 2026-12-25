---
tags: [doc, manos, pc, handoff]
---
# Manos y brazos en PC (handoff 2026-12-06)

Estado: **hecho el mínimo viable**, verificado solo con tests, smoke y capturas del Harness. **No se probó a mano con teclado y mouse reales** (KI-163).
Commits: `f453059` (manos), `849b51a` (piel rosada). Relacionado: [MANOS_QUEST_PLAN](MANOS_QUEST_PLAN.md) (manos rastreadas del Quest), KI-157 y KI-159.

> **manos31 (2026-12-25):** las manos vacías ya no se ven. Cada una sube cuando agarra algo y se guarda al soltar (`PcArmsMath.StepShown`), cortada en la
> muñeca y con la misma manga que en VR (`VrFloatingHands`), así no se ve el corte del brazo contra la cámara. Lo de abajo sobre la mano vacía vale para el espejo.

## Qué hay

- **Mismo modelo que VR:** `Resources/VR/FPS_Arms_VR_Cartoon.fbx` (manos32, elegidas por Tamara): malla propia con el estilo del juego sobre el esqueleto, la pose y el clip `VR_Grip_Reference` de `FPS_Arms_VR.fbx` (mrgyarmati, CC-BY).
  Se rehace con `Tools/Blender/Avatar/manos_cartoon.py`; láminas en `Docs/Capturas/modelos31/manos_cartoon*.png` (`lamina_manos.py`). Para volver a las de antes, `VrArmsRig.ModelResource` = `VR/FPS_Arms_VR`.
- **Manga a medida:** `SleeveFitMath` calcula el óvalo que encierra toda la piel que queda adentro; sirve para cualquier modelo de manos.
- `VrArmsRig.MountPc(interactor, cámara, manoIzq, manoDer)` se llama desde `PlayerInteractor.Start` cuando `PlatformDetector.IsVR` es falso. Instancia `BrazosPC` colgado del padre de la cámara. No es un componente nuevo: es el mismo `VrArmsRig` con `pc = true`.
- **Cada frame (`FollowPc`, en `LateUpdate`):** el hombro cuelga de la cámara con un retraso al girar (`sway`, slerp) y un balanceo al caminar (`PcArmsMath.Bob`). Cada muñeca va a:
  1. `rightHoldPoint`/`leftHoldPoint` si la mano lleva algo de modo que el **centro del puño** (falanges medias, medido con la mano cerrada) caiga en el punto de agarre; como esos puntos quedan más lejos que el brazo del modelo, los hombros se adelantan lo que falte (`PcArmsMath.ReachShift`, tope `PcMaxShift` 0,22 m);
  2. el objeto arrastrado por `ObjectMover` (solo la mano izquierda, con alcance recortado a `PcReach` = 97 % del brazo);
  3. una pose de reposo (`PcRestRight/Left`) si está vacía.
- **Dedos:** `VrGripPose.Update(..., restGrip)` cierra cada dedo hasta tocar el collider del objeto (igual que VR). Vacía = semicerrada (`PcRestGrip` 0,3); arrastrando = `RemoteGrip`.
- **Qué lleva cada mano:** `PlayerInteractor.GetPcGripVisual` (archivo `PlayerInteractor.PcArms.cs`): principal según `MainHandRight` lleva `HeldMain`; la izquierda lleva `HandSecondary` o el arrastre.
- **Paredes:** `WallRetraction` lanza un spherecast desde la cámara (0,85 m, radio 0,12) y `PcArmsMath.Retraction` recoge los brazos hacia el cuerpo (`PcRetracted`). Sin segunda cámara. Ignora cuerpos dinámicos y al propio jugador.
- **Piel:** `VrArmsRig.SkinMaterial` crea en runtime un URP/Lit rosado liso (`SkinTint`) y lo asigna a la malla: reemplaza la textura del FBX (opaca, con uñas). Vale también para VR. Sin sombras propias.

## Lógica pura y pruebas

- `PcArmsMath` (estática): `Retraction`, `Smoothing`, `Bob`, `ClampReach`. Tests en `PcArmsMathTests` (6).
- Smoke: `HarnessPlaySmoke.CheckVrArms` exige `BrazosPC` con malla en PC.
- Sonda: menú **SpellSimulator/Harness/Run PC Arms Probe** (`HarnessPcArms`): abre Pradera, entra a Sandbox y deja en `Logs/pc/` tres capturas (`arms-vacias`, `arms-lapiz`, `arms-cuaderno`) y `arms.txt` (DONE). Necesita Editor con ventana y que ya haya compilado (si no, usa código viejo).
- Resultado al cerrar: EditMode 833/833, smoke PASS.

## Pendiente (en este orden)

1. **Probar a mano** con teclado y mouse: agarrar lápiz, cuaderno, piedras, cajas; arrastrar con el movedor; acercarse a paredes; girar rápido. Ajustar constantes al principio de `VrArmsRig` (`PcRest*`, `PcMaxShift`, `PcReach`, `PcCast*`).
2. **Pose de palma y muñeca** estimadas (`handForward`, `palmNormal` en `UpdatePcArm`): en capturas la mano principal con lápiz se ve razonable, pero la muñeca puede torcerse. Mismo pendiente que en VR.
3. ~~**Lápiz flotando al lado de la mano**~~ (arreglado 2026-12-06: el puño quedaba a ~10 cm, ahora a 1–2 cm; smoke «PC: la mano sostiene el lapiz»). Falta confirmar que el lápiz equipado aparece en la mano al instante en la captura individual (en la del cuaderno sí).
4. **Dibujar/tirar:** no hay animación propia (solo sostener). Si se quiere, empezar por un offset de mano al dibujar y un gesto de lanzar.
5. ~~**Crédito CC-BY** del modelo~~ (en Créditos desde 2026-12-06) y textura estilizada propia si se quiere algo más que color liso.
6. Opcional: shader con sombreado tipo toon (`StylizedLit` usa color de vértice, el modelo no lo tiene: haría falta pintarlo o usar otro shader).
7. Una opción de ajustes para ocultar las manos en PC (no existe).

## Gotchas

- `LocalPlayerContext` lee `rightHoldPoint`/`leftHoldPoint` por reflexión: no renombrar.
- El arrastre y `HandSecondary` usan siempre la mano izquierda en PC, aunque `MainHandRight` sea falso (la principal también sería la izquierda: se solapan).
- No se tocó ningún `.unity`/`.prefab`/`.asset`; todo el montaje es por código en Play.
- Coordinar Unity con `Logs/unity.lock` (ver [HARNESS](HARNESS.md)).
