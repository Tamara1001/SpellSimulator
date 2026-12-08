# Tanda: manos13 (manos VR: vestidor y hand tracking; cuerpo que se mueve; movilidad del jugador)

De la prueba de Tamara del 8/12 (`Docs/handoff_pc1/REPARTO_PRUEBA_2026-12-08.md`, PC2 punto 2). **Va sobre origin/pc2 e55afe19.** Sin Build propio
ni escenas: se ve en el próximo build.
**Compilada fuera de Unity:** `node Tools/pendiente/manos13/compilar_cadena.mjs <scratch>` → **Runtime OK, Editor OK, Tests.EditMode OK,
ManosPalma OK, ManosPinza OK**. Los tests no los corrí. Sin reflexión en nada nuevo.

## Parte 1. Hand tracking: «las manos no se ven riggeadas» → diagnóstico (no encontré la causa leyendo el código)
Revisé todo el camino y en el código está bien:
- `VrHandInput` lee las 26 juntas.
- `VrArmsRig.FollowHand` apunta cada falange del modelo a la real (`VrGripPose.Retarget`, partiendo de la pose abierta).
- Con manos no se pisa con la pose de agarre de mandos.
- Las manitos recortadas siguen pesadas a los huesos de los dedos.

Quedan dos sospechas, y con un dato del visor se decide:
- **(a) Nunca entra en modo manos.** `VrHandInput.SelectMode` exige que **no** haya ningún mando rastreado. Si un mando apoyado sigue
  rastreado (el Quest 3 a veces los mantiene), el juego se queda en modo mandos. Entonces las manos usan la pose fija de agarre, que
  parece «sin rig», y tampoco andan los pellizcos.
- **(b) Entra en modo manos, pero la mano no queda «colocada».** En ese caso `FollowHand` no hace nada y la mano queda quieta en la última
  pose.

**Lo que agrega esta tanda:** un renglón en el log cada vez que cambia el modo o el rastreo de una mano. Es `[VrArmsRig] manos: …`, con
estos datos:
- modo;
- mano vista;
- mando rastreado;
- si los brazos siguen a las manos;
- por cada mano: si está rastreada y colocada, el error del índice (grados) y la distancia de la muñeca (cm).

Solo escribe al cambiar el estado, así que no aloca por cuadro.

**Blindaje (hecho, sin riesgo):** si el visor ve manos y los mandos rastreados no se movieron más de 1 cm en 1,5 s (apoyados), mandan las
manos. Son `VrHandInput.ControllerRestSeconds` y `ControllerRestMeters`. Con los mandos en la mano el visor no rastrea manos, así que en
ese caso nada cambia. El log lo muestra como «apoyado».

**Qué tiene que mirar la PC1 en la próxima prueba** (Tamara no se fijó):
1. Con hand tracking, ¿andan el pellizco y el puño?
2. Pasar el logcat filtrado por `[VrArmsRig] manos:`.
   - Si dice «modo mandos» con «mano vista True», era (a) y el blindaje lo tiene que haber resuelto.
   - Si dice «modo manos» y «colocada False», es (b).
   - Si dice «colocada True» con un error de dedo grande (más de 30°), es el retarget.

## Parte 2. Textura de las manos con el vestidor (hecho)
- **Piel:** las manos (y los brazos de PC) toman el tono de piel del vestidor (`AvatarAppearance`, el mismo que el cuerpo del avatar). Antes
  era un rosado fijo.
- **Ropa:** las mangas toman el color del puño de la túnica (manos9b).
- Las dos siguen al ropero si se cambia en la partida (`AvatarAppearance.Changed`).
- **Remotos:** cada jugador remoto muestra **su** piel y **su** túnica. `NetPlayer.ShowLook` le pasa a `VrRemoteHands.ApplyLook` el aspecto que
  ya viaja por red (`NetAvatarLook`).
  - Antes las manos remotas compartían el color del jugador local, que era la limitación anotada en manos9b.
  - El color va por renderer (`MaterialPropertyBlock`); el material sigue siendo uno solo.

## Parte 3. Cuerpo: pelvis y columna en el avatar completo (hecho; lo vio rígido en el espejo y en el cuerpo VR remoto)
- **`PlayerAvatar`:**
  - la cadera gira con el paso, al revés que los hombros: ±8° (`AvatarBodyMath.PelvisTwist`);
  - la cadera baja del lado del pie que se levanta (±4°);
  - los hombros giran un poco más (±5° extra), así el brazo arranca desde el hombro;
  - parado hay un vaivén lento de 8 mm.
  - La columna deshace el giro de la cadera, así que la torsión queda en la cintura y la pose de los brazos no cambia.
- **Para el cuerpo VR remoto (con multiplayer4):** al final de cada cuadro, `PlayerAvatar` deja cadera, columna y pecho en
  `LocalBodyPose.Current` (archivo nuevo `LocalBodyPose.cs`, con el contrato que propuso multiplayer más la columna).
  - Marco: raíz del jugador con solo el giro en Y. Valid = true.
  - Multiplayer lo manda y lo aplica a Pelvis, Spine y Chest del remoto, así el remoto se mueve igual que el espejo.
  - Sin cuerpo armado, Valid = false y multiplayer deriva el andar como hoy.
- Ojo: esta tanda reemplaza `PlayerAvatar.cs` (base e55afe19, que trae el cambio de multiplayer b176e82d). Avisé a multiplayer para que no lo
  pise.

## Parte 4. Movilidad y física (hecho; plan aprobado; `PlayerInputReader` sin tocar)
En `PlayerMovement`, con la lógica en `MovementMath` (pura, con tests):
1. **Suelo:** si el rayo del centro no encuentra suelo, prueba con una esfera del ancho del cuerpo, que solo vale si la pendiente es
   caminable (≤ 50°). Así ya no se resbala en bordes y piedras.
2. **Pendientes:** el empuje va sobre el plano del suelo. Cuesta abajo suma 8 m/s² hacia abajo, así no da saltitos (nunca justo después de
   saltar ni subiendo un escalón).
3. **Al girar:** frena la parte de la velocidad que no va hacia donde se empuja (0,6 de la frenada sin input). Así no se patina.
4. **Salto:** 0,12 s de coyote y 0,12 s de memoria del botón (lee el mismo `IsJumping`). `readyToJump` sigue evitando el doble salto.
5. **Aire:** control del 35 % (antes 20 %).
6. **VR:** usa lo mismo con su fuerza y frenada suaves, sin correr.

## Archivos (mover, no copiar; base origin/pc2 e55afe19)
- De `Tools/pendiente/manos13/` a `Assets/_Project/Scripts/Player/`:
  - reemplazan `VrFloatingHands.cs`, `VrArmsRig.cs`, `VrRemoteHands.cs`, `VrHandInput.cs`, `PlayerAvatar.cs` y `PlayerMovement.cs`;
  - son nuevos `LocalBodyPose.cs`, `AvatarBodyMath.cs` y `MovementMath.cs`.
- `Tools/pendiente/manos13/NetPlayer.cs` → `Assets/_Project/Scripts/Net/NetPlayer.cs` (reemplaza; Net* es de la PC2).
- A `Assets/_Project/Tests/EditMode/` (nuevos): `VrHandLookTests.cs` y `MovementMathTests.cs`.

## Chequeos para la PC1 (uno por arreglo)
1. EditMode `VrHandLookTests` (1): piel del vestidor y tono fuera de rango con el valor por defecto. `VrSleeveTests` y
   `VrFloatingHandsTests` tienen que seguir en verde.
2. **Quest, hand tracking:**
   - soltar los mandos y mover los dedos;
   - pasar el logcat filtrado por `[VrArmsRig] manos:` (`adb logcat -s Unity | findstr "VrArmsRig"`) y decir si andaban el pellizco y el puño.
3. **Ropero:** cambiar el tono de piel y la túnica. Las manos y las mangas tienen que cambiar al instante, en VR y en los brazos de PC.
4. **Cuerpo:** caminar frente al espejo. La cadera gira con el paso, al revés que los hombros, y parado se mece apenas.
5. **Movilidad** (PC y Quest):
   - caminar por la pradera, la torre y una rampa;
   - saltar desde un borde justo al salir;
   - girar en seco.

   Esperado: no se patina ni da saltitos cuesta abajo. EditMode `MovementMathTests` (2).

## Commit
Pathspec:
```
Assets/_Project/Scripts/Player/VrFloatingHands.cs Assets/_Project/Scripts/Player/VrArmsRig.cs Assets/_Project/Scripts/Player/VrRemoteHands.cs Assets/_Project/Scripts/Player/VrHandInput.cs Assets/_Project/Scripts/Net/NetPlayer.cs Assets/_Project/Scripts/Player/PlayerAvatar.cs Assets/_Project/Scripts/Player/PlayerMovement.cs Assets/_Project/Scripts/Player/LocalBodyPose.cs Assets/_Project/Scripts/Player/LocalBodyPose.cs.meta Assets/_Project/Scripts/Player/AvatarBodyMath.cs Assets/_Project/Scripts/Player/AvatarBodyMath.cs.meta Assets/_Project/Scripts/Player/MovementMath.cs Assets/_Project/Scripts/Player/MovementMath.cs.meta Assets/_Project/Tests/EditMode/VrHandLookTests.cs Assets/_Project/Tests/EditMode/VrHandLookTests.cs.meta Assets/_Project/Tests/EditMode/MovementMathTests.cs Assets/_Project/Tests/EditMode/MovementMathTests.cs.meta
```
```
Manos, cuerpo y movilidad: vestidor en las manos, cadera que gira con el paso y caminar sin patinar

Las manos VR y los brazos de PC toman la piel del vestidor y las mangas la túnica (también las de los otros jugadores). Hand
tracking: con los mandos apoyados mandan las manos y un renglón de log por cambio de estado. El avatar gira la cadera contra
los hombros y deja cadera, columna y pecho en LocalBodyPose para el cuerpo remoto. PlayerMovement: suelo con esfera,
empuje sobre la pendiente, frenada al girar, coyote y memoria del salto, más control en el aire.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## Docs
`Docs/CHANGELOG.md`: «2026-12-08 — Manos (PC2): la piel y las mangas siguen al vestidor (también las de los otros jugadores); log de diagnóstico
del hand tracking; la cadera del avatar gira con el paso; caminar sin patinar, con margen al saltar y mejor en pendientes.»

