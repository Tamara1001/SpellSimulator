# Tanda 8: multiplayer3 (animar el avatar remoto del vestidor)

**Sin Build del mapa, sin escenas, prefabs ni .uxml. Sin red nueva.** Todo es código. No toqué `Assets/`.
**Compila fuera de Unity contra HEAD 130273d6** (posterior a 6a7e951e). Corré `node Logs/tanda/compilar_multiplayer3.mjs <scratch>` y da Runtime OK,
Editor OK y Tests.EditMode OK, con el árbol de `Assets/_Project` en disco más estos 5 archivos. Con `--base` también compila (sin la tanda).

## Qué hace

Antes, el cuerpo del vestidor de los otros jugadores quedaba parado con los brazos al costado. Ahora:
- **Camina según cómo se mueve por red.** La velocidad sale de cuánto se desplaza la raíz del avatar, que ya replica `ClientNetworkTransform`. Se
  suaviza y solo cuenta el movimiento horizontal. Un salto de más de 1 m en un cuadro (portal o reaparición) no cuenta como caminar.
  - La marcha arranca a 0,2 m/s y está completa a 1,2 m/s. El paso se alarga al correr.
  - Los pies alternan en la dirección del movimiento (también hacia atrás o de costado) y se levantan solo mientras avanzan.
  - La pelvis baja apenas cuando los pies se cruzan. Las rodillas salen de la misma IK de piernas que el cuerpo local (`AvatarPoseMath.SolveLeg`).
  - Sin rayos al piso: el remoto pisa a la altura de sus propios pies.
- **Los brazos siguen las manos.** Es una IK de dos huesos (`VrArmMath.Elbow`) con el codo abajo, atrás y hacia afuera.
  - En VR, la muñeca es la de las manos sincronizadas (`leftHandPose`/`rightHandPose`), y la mano del modelo se esconde porque ahí se dibuja la manito.
  - En PC (o con una mano sin seguimiento) va a la esfera de esa mano. La principal y la secundaria se asignan al brazo derecho o al izquierdo por
    su lado respecto del cuerpo, así funciona también con zurdos.
  - Si la mano queda fuera de alcance, el brazo se estira hacia ella.
- **La cabeza** gira como antes, ahora desde la misma clase.

**Costo:** `RemoteAvatarPose.Tick` corre en el `LateUpdate` de cada `NetPlayer` remoto. Usa solo valores (sin allocations por cuadro, sin LINQ,
sin `GetComponent`) y hace unas 6 IK de dos huesos por jugador. No agrega ninguna variable ni mensaje de red: todo se deriva de lo que ya se manda.

## 1. Archivos

**Preferida:** `git apply Logs/tanda/multiplayer3.patch` (2 archivos; `git apply --check` limpio contra 130273d6) y copiar los 3 nuevos.
Si no aplica: copiar `Logs/tanda/multiplayer3/<ruta>` → `Assets/_Project/<ruta>` y revisar el diff.

Nuevos (copiar; Unity crea las `.meta`):
- `Logs/tanda/multiplayer3/Scripts/Player/RemoteGaitMath.cs` → `Assets/_Project/Scripts/Player/RemoteGaitMath.cs`: matemática pura de la marcha.
- `Logs/tanda/multiplayer3/Scripts/Player/RemoteAvatarPose.cs` → `Assets/_Project/Scripts/Player/RemoteAvatarPose.cs`: pose del cuerpo remoto.
- `Logs/tanda/multiplayer3/Tests/EditMode/RemoteGaitMathTests.cs` → `Assets/_Project/Tests/EditMode/RemoteGaitMathTests.cs`

Modificados (en el patch; la copia completa está en `Logs/tanda/multiplayer3/<misma ruta>`):
- `Scripts/Player/PlayerAvatar.cs`:
  - `CreateRemote(parent, out copyRoot, out RemoteAvatarPose pose)` reemplaza la salida `head`/`headRest` y ya no posa los brazos al costado;
  - `AimBone` pasa de `private` a `internal`.
  - El cuerpo local no cambia.
- `Scripts/Net/NetPlayer.cs`: `remotePose` reemplaza a `remoteHead`/`remoteHeadRest`, y `PoseRemoteBody()` va al final de `FollowNetwork`.
  No cambian las variables de red.

Ya actualizado, fuera de `Assets/`: el bloque Multijugador de `Docs/handoff_pc2/PRUEBA_QUEST_SIGUIENTE.md`. En el paso 3 están la marcha y los
brazos; en «Esperado» ya no figura el cuerpo quieto.

Si da `error CS`: `git apply -R Logs/tanda/multiplayer3.patch`, borrar los 3 nuevos y pasarme el error.

## 2. ¿Necesita Build?

**No** necesita `MapBuilder.Build`. Hacen falta builds nuevos para verlo en los equipos: la animación es local de cada equipo, así que alcanza con
que el que mira tenga el build nuevo. Como no cambia la forma del avatar de red, un build nuevo se conecta con uno de 478e70d5 o posterior.
Igual conviene sacar los tres (APK, PC y WebGL) del mismo commit.

## 3. Chequeos de la PC1 (una verificación por arreglo)

- **EditMode**, con el filtro `RemoteGaitMathTests|NetAvatarLookTests|AvatarPoseMathTests`: todo verde.
- **Marcha:** con dos equipos, uno camina y después corre en línea recta, de costado y hacia atrás. El otro ve que las piernas dan pasos, más largos al
  correr, sin patinar demasiado, y que el cuerpo queda parado al frenar. Al pasar por un portal o reaparecer, no da un paso gigante.
  - **Captura:** el avatar remoto caminando, de perfil, desde el otro equipo.
- **Brazos:**
  - En VR, levantar y mover las manos: los brazos del cuerpo remoto las siguen, los codos no se meten en el torso y la mano del modelo no se ve
    doble con la manito.
  - En PC, los brazos van hacia las esferas.
  - **Captura:** el remoto en VR con un brazo arriba.
- **Smoke:** los chequeos de red y de menú que haya, sin FAIL nuevo. En solitario nada cambia, porque la pose corre solo en avatares remotos.
- Si los pasos se ven largos o cortos para el tamaño del modelo, se ajustan en `RemoteGaitMath.Stride` (0,42–0,95 m), `RemoteAvatarPose.FootLift`
  (0,09 m) y `BobAmount`.

## 4. Commit

Pathspec:
`Assets/_Project/Scripts/Player/RemoteGaitMath.cs Assets/_Project/Scripts/Player/RemoteGaitMath.cs.meta Assets/_Project/Scripts/Player/RemoteAvatarPose.cs Assets/_Project/Scripts/Player/RemoteAvatarPose.cs.meta Assets/_Project/Tests/EditMode/RemoteGaitMathTests.cs Assets/_Project/Tests/EditMode/RemoteGaitMathTests.cs.meta Assets/_Project/Scripts/Player/PlayerAvatar.cs Assets/_Project/Scripts/Net/NetPlayer.cs Docs/handoff_pc2/PRUEBA_QUEST_SIGUIENTE.md Logs/tanda/compilar_multiplayer3.mjs`

```
Multijugador: el avatar remoto camina y mueve los brazos hacia sus manos

El cuerpo del vestidor de los otros jugadores camina según la velocidad con la que se mueve su raíz por red (ciclo de pasos que avanza con la
distancia, IK de piernas del cuerpo local) y los brazos siguen las manos sincronizadas con una IK de dos huesos: manitos en VR, esferas en PC.
Todo se deriva de lo que ya se manda (sin red nueva) y sin allocations por cuadro. RemoteAvatarPose (pose) y RemoteGaitMath (matemática pura con tests).

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

Docs para tu cierre, en `Docs/CHANGELOG.md`: «2026-12-08 — Multijugador (PC2): el avatar remoto camina según su velocidad por red y los brazos siguen
las manos (IK aproximada), sin red extra.»
