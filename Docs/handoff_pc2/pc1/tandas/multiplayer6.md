# Tanda 18 — `multiplayer6` (PC2): el cuerpo acompaña a la cabeza y el código de sala sale del HUD

Sale de la prueba de Tamara.

**Estado:**
- **Base:** origin/main `4853a7fa` (fetch hecho; HEAD = origin/main). Ninguno de los 9 archivos que toco tenía cambios locales.
- Compila fuera de Unity: Runtime, Editor y Tests.EditMode OK (`node Logs/tanda/compilar_multiplayer6.mjs <dir>`).
- **Instalación:** copiar los 10 `.cs` de `Logs/tanda/multiplayer6/` sobre `Assets/_Project/` (misma ruta). Los 2 nuevos traen `.meta` al importar.
- No se corrió nada en Unity (ni tests, ni Play, ni build). Nada commiteado.
- Toca `LocalBodyPose.cs` y `PlayerAvatar.cs` (de vr-manos); ya les avisé (ver «Coordinación»).

## 1. El cuerpo acompaña a la cabeza (local y remoto)

**Por qué solo giraba con el stick:** el cuerpo local se armaba en el marco de la raíz del jugador. En VR la raíz gira solo con el stick; la
cabeza (el visor) gira libre adentro. Así que el cuerpo nunca seguía a la cabeza, ni en el espejo ni en los demás, que reciben la pose del
cuerpo tal cual.

**Regla nueva (`Player/BodyTurnMath`, pura, con 6 tests):**
- La cabeza gira libre hasta **50°** respecto del cuerpo. Pasado eso, el cuerpo gira lo que haga falta en el mismo cuadro (con el stick o con la
  cabeza real).
- Si la cabeza se queda **2 s** mirando hacia un mismo lado (moviéndose menos de 15°), el cuerpo se va girando hacia ahí, suave (≈ 1 s), hasta
  quedar a menos de 8°. Mirar de un lado a otro reinicia la cuenta.
- Caminando, el cuerpo se alinea con la cabeza enseguida.
- En PC no cambia nada: la cámara gira con la raíz, así que la cabeza nunca se tuerce respecto de ella.

**Local (lo que se ve en el espejo):** `PlayerAvatar` arma el cuerpo debajo de un pivote nuevo, «CuerpoGiro», hijo de la raíz, que gira en Y
con esa regla.
- Toda la pose usa el marco del pivote: piernas y pasos, brazos, torso, cadera y hacia dónde apunta la cabeza. Al girar, los pies quedan
  plantados y el cuerpo da pasitos para acomodarse, con el mismo sistema de pasos de siempre.
- Hacia la red no cambia el marco: la pose se sigue escribiendo relativa a la raíz.

**Red:**
- `BodyPose` suma `BodyYaw` (el giro del cuerpo respecto de la raíz). `NetBodyPose` lo manda en centésimas de grado: pasa de 31 a 33 bytes, a 20 Hz.
- El remoto gira el pivote de las piernas con ese valor (suavizado como el resto) y pone cadera, columna y pecho tal cual llegan. Así se ve
  igual que en el espejo del dueño. Antes deducía el giro de la cadera, que se tuerce al caminar.
- Si no hay pose de cuerpo, el remoto aplica la misma regla a la cabeza que le llega (antes era otra: se alineaba siempre, de a poco).

## 2. El código de sala ya no está fijo en el HUD

- Saqué el cartel de arriba a la derecha («Sala ABC123 · N jugadores · J: lista»).
- **Al entrar a una sala** aparece una vez un aviso de 6 s con el código y dónde verlo: en PC, «J: jugadores y código de la sala»; en VR,
  «grimorio, Jugadores».
- **Lista con J (PC):** arriba de todo dice «Sala ABC123 · 2 jugadores» y después un renglón por jugador. Quedó arriba a la derecha, donde
  estaba el cartel.
- **Grimorio, página Jugadores (VR y PC):** el título derecho es «Sala ABC123 · 2 jugadores». La página izquierda empieza con «Código de la
  sala: ABC123 (pasáselo a quien quiera entrar)».
- **Menú de pausa:** no lo toqué porque es de la PC1 (`MainMenu*`). Si lo quieren ahí también, el código se lee con
  `Core.PlayerRoster.RoomCode` (o `NetSession.Instance.JoinCode`).

## Archivos (10; rutas bajo `Assets/_Project/`)

| Archivo | Cambio |
|---|---|
| `Scripts/Player/BodyTurnMath.cs` (nuevo) | Regla del giro del cuerpo |
| `Scripts/Player/PlayerAvatar.cs` | Pivote «CuerpoGiro», pose en su marco, `BodyYaw` en la pose |
| `Scripts/Player/LocalBodyPose.cs` | Campo `BodyYaw` |
| `Scripts/Net/NetBodyPose.cs` | `Yaw` (33 bytes), `PackYaw` |
| `Scripts/Net/NetPlayer.cs` | Suaviza `BodyYaw`; registra el código de sala para la lista |
| `Scripts/Player/RemoteAvatarPose.cs` | Usa `BodyYaw`; sin pose, `BodyTurnMath` |
| `Scripts/Net/NetHud.cs` | Sin cartel de sala; aviso al entrar; encabezado con código en la lista J |
| `Scripts/Core/PlayerRoster.cs` | `RoomCode` y `Header` |
| `Scripts/Learning/Grimoire.Screens.cs` | Código y encabezado en la página Jugadores |
| `Tests/EditMode/BodyTurnMathTests.cs` (nuevo) | 6 tests (regla y transporte de `BodyYaw`) |

## Chequeos (PC1)

0. Instalar y abrir Unity: compilación limpia y `BodyTurnMathTests`, `NetPosesTests` y `RemoteBodyYawTests` en verde.
1. **VR, solo, frente al espejo:**
   - girando la cabeza ~30° el cuerpo no se mueve; quedándose mirando ahí 2 s, el cuerpo se gira hacia ese lado, dando pasitos;
   - girando la cabeza más de 50° (sin stick), el cuerpo gira enseguida para acompañarla;
   - mirando a un lado y al otro seguido, el cuerpo queda quieto;
   - con el stick (giro por pasos o continuo), todo gira como antes;
   - caminando, el cuerpo va hacia donde mira la cabeza.
2. **PC, frente al espejo:** igual que antes. El cuerpo gira con el mouse y no aparecen pasitos raros.
3. **Dos equipos, A en VR y B mirándolo:** lo de los puntos 1 y 2 se ve igual en B que en el espejo de A (tope, giro tras 2 s, stick, caminar). Las
   piernas del remoto no se tuercen al caminar.
4. **Código de sala:**
   - al crear y al unirse, aparece una vez el aviso con el código;
   - arriba a la derecha ya no hay nada fijo;
   - J (PC) muestra «Sala XXXX · N jugadores» arriba de la lista;
   - en el grimorio, en Jugadores, se ven el código y la lista (también en VR).
5. Una vuelta de `Run Bots (local)` para ver que el avatar remoto de los bots sigue bien (PC: pivote en 0).

## Coordinación

- vr-manos confirmó que no chocamos: manos18 no toca `PlayerAvatar.cs` ni `LocalBodyPose.cs`.
- Pendiente para otra tanda, sin apuro: el rayo de las manos de manos18 estima su propio giro del torso (`HandAimMath.StepTorsoYaw`: zona
  muerta de 25°, sigue a la cabeza a 0,5/s). Si `BodyTurnMath` queda como fuente única del giro del cuerpo, se puede alimentar el hombro del
  rayo con ese valor. Hoy no dependen uno del otro.
- Si al instalar `Assets/` ya tiene otra versión de alguno de los 9 archivos modificados, compararla antes de copiar.
