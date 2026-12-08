# Tanda: multiplayer2 (bugs de la prueba de Tamara: 2 Quest + WebGL, build de main 3dd01bd6)

**Sin Build del mapa, sin escenas, prefabs ni .uxml.** Todo es código. No toqué `Assets/`.
**Compila fuera de Unity:** `node Logs/tanda/compilar_multiplayer2.mjs <scratch>` → Runtime OK, Editor OK, Tests.EditMode OK, con todo el árbol
de `Assets/_Project` tal como estaba en disco (8/12) más estos archivos. Con `--base` compila sin la tanda (también OK).

## Qué arregla

1. **Teclado en el Quest (nombre y código).** El paquete OpenXR ya prende el overlay del teclado en la boot config, pero el sistema solo lo muestra
   si el manifest declara `oculus.software.overlay_keyboard`, y nadie lo declaraba. `QuestKeyboardManifest` (Editor) lo agrega al manifest que
   genera Gradle. En el menú, en VR, el PointerDown del puntero sobre el campo abre `TouchScreenKeyboard` y lo escrito se copia al campo (el código, en mayúsculas).
   Si en el visor no aparece igual: el plan B es un teclado propio en la hoja (plan de media página antes; no lo empecé).
2. **Nunca se entra a una sala al azar + buscador.** Se va el «Unirse con el código vacío = sala más nueva» (tanda multiplayer, M1). La hoja de
   Multijugador lista, debajo de «Crear sala», hasta 5 salas abiertas («Sala de Ana · 1/4», la más nueva primero), con «Buscar salas». La lista se
   refresca sola cada 6 s con la hoja abierta. Tocar una sala entra a esa (`JoinByIdAsync`). El código sigue funcionando; con el código vacío,
   «Unirse» pide el código o elegir de la lista. La sala se crea con el nombre «Sala de <nombre>». Botones armados en código: no cambia el .uxml.
3. **Avatar remoto con el cuerpo del vestidor.** `NetPlayer` manda el aspecto (6 opciones, `NetAvatarLook`: un `ulong`) al entrar y cada vez que se
   cambia en el vestidor. En los demás, `PlayerAvatar.CreateRemote` arma una copia del mismo modelo, con los pies del jugador y la cabeza que gira como
   la suya, y `AvatarAppearance.ApplyLook` le pone ese aspecto. Se esconden la cápsula, la cabeza y la nariz. Las manos siguen como hoy: esferas
   en PC, manitos en VR. **Límite:** el cuerpo remoto no camina ni mueve los brazos (quedan al costado). Animarlo es un paso aparte.
4. **WebGL: diagnóstico** (abajo) + dos cambios chicos: se registra el motivo de cada desconexión (`NetworkManager.DisconnectReason`, quién, a los
   cuántos segundos, plataforma) y las fallas del transporte, y en WebGL la cola del transporte pasa de 128 a 512 paquetes por cuadro.

## 1. Archivos

**Preferida:** `git apply Logs/tanda/multiplayer2.patch` (7 archivos; aplica limpio con `git apply --check` contra el árbol del 8/12) y copiar los 4 nuevos.
Si no aplica: copiar los de `Logs/tanda/multiplayer2/<ruta>` → `Assets/_Project/<ruta>` y revisar el diff.

Nuevos (copiar; Unity crea las `.meta`):
- `Logs/tanda/multiplayer2/Scripts/Net/NetAvatarLook.cs` → `Assets/_Project/Scripts/Net/NetAvatarLook.cs`
- `Logs/tanda/multiplayer2/Editor/QuestKeyboardManifest.cs` → `Assets/_Project/Editor/QuestKeyboardManifest.cs`
- `Logs/tanda/multiplayer2/Tests/EditMode/NetAvatarLookTests.cs` → `Assets/_Project/Tests/EditMode/NetAvatarLookTests.cs`
- `Logs/tanda/multiplayer2/Tests/EditMode/QuestKeyboardManifestTests.cs` → `Assets/_Project/Tests/EditMode/QuestKeyboardManifestTests.cs`

Modificados (en el patch; copia completa en `Logs/tanda/multiplayer2/<misma ruta>`):
- `Scripts/Net/NetSession.cs`: `QueryRoomsAsync`, `JoinByIdAsync`, `RoomInfo`, nombre de sala, log de desconexión y de transporte, cola de WebGL.
  Se quita `JoinNewestAsync`.
- `Scripts/Net/NetRoomPick.cs`: `RoomName` y `Label`.
- `Scripts/Net/NetPlayer.cs`: variable de red `avatarLook` y cuerpo del vestidor en los remotos. **Cambia la forma del avatar de red: los tres
  builds (PC, Quest y WebGL) tienen que salir del mismo commit.**
- `Scripts/Player/AvatarAppearance.cs`: `LocalLook()` y `ApplyLook(int[])`. El perfil local se comporta igual.
- `Scripts/Player/PlayerAvatar.cs`: `CreateRemote(...)`. No toca el cuerpo local.
- `Scripts/UI/MainMenu.Net.cs`: buscador, teclado del sistema y «Unirse» sin código ya no entra a ninguna sala.
- `Tests/EditMode/NetRoomPickTests.cs`: dos tests más.

Si da `error CS`: `git apply -R Logs/tanda/multiplayer2.patch`, borrar los 4 nuevos y pasarme el error.

## 2. ¿Necesita Build?

**No** necesita `MapBuilder.Build`. Sí hacen falta **builds nuevos de los TRES** (APK, PC y WebGL) del mismo commit, por la variable de red nueva
del avatar y por el manifest del teclado (este solo aparece en el APK).

## 3. Chequeos de la PC1 (una verificación por arreglo)

- **EditMode**, filtro `NetAvatarLookTests|NetRoomPickTests|QuestKeyboardManifestTests|NetBodyMathTests|NetSpawnTests`: todo verde.
- **Teclado:** en el APK, abrir Multijugador y apuntar con el gatillo al campo «Tu nombre»: aparece el teclado del Quest y lo escrito queda en el
  campo. Opcional, para confirmar el manifest sin visor: `aapt dump badging <apk> | findstr overlay_keyboard`. El log del build dice
  `[Quest] Manifest: teclado del sistema habilitado`.
- **Buscador:** PC crea la sala; en el otro equipo la hoja muestra «Sala de <nombre> · 1/4»; tocarla entra. Con el código vacío, «Unirse» no entra
  a nada. Captura de la hoja de Multijugador en PC con una sala listada (que los 5 botones no desborden la hoja).
- **Avatar:** con dos equipos, cada uno ve al otro con su pelo, cara y colores del vestidor; cambiar la capa en el vestidor y que el otro la vea cambiar.
  Captura del avatar remoto visto desde el otro equipo.
- **WebGL:** con la consola del navegador abierta (F12), entrar a una sala de un Quest y, si se cae, copiar las líneas `[Net] desconexión ...`,
  `Receive queue is full` y cualquier error, más el `adb logcat -s Unity` del Quest anfitrión (ver diagnóstico).
- Smoke: los chequeos de red/menú que haya, sin FAIL nuevo. En solitario nada cambia: la lista solo se pide con la hoja abierta.

## 4. Commit

Pathspec:
`Assets/_Project/Scripts/Net/NetAvatarLook.cs Assets/_Project/Scripts/Net/NetAvatarLook.cs.meta Assets/_Project/Editor/QuestKeyboardManifest.cs Assets/_Project/Editor/QuestKeyboardManifest.cs.meta Assets/_Project/Tests/EditMode/NetAvatarLookTests.cs Assets/_Project/Tests/EditMode/NetAvatarLookTests.cs.meta Assets/_Project/Tests/EditMode/QuestKeyboardManifestTests.cs Assets/_Project/Tests/EditMode/QuestKeyboardManifestTests.cs.meta Assets/_Project/Scripts/Net/NetSession.cs Assets/_Project/Scripts/Net/NetRoomPick.cs Assets/_Project/Scripts/Net/NetPlayer.cs Assets/_Project/Scripts/Player/AvatarAppearance.cs Assets/_Project/Scripts/Player/PlayerAvatar.cs Assets/_Project/Scripts/UI/MainMenu.Net.cs Assets/_Project/Tests/EditMode/NetRoomPickTests.cs Docs/handoff_pc2/PRUEBA_QUEST_SIGUIENTE.md Logs/tanda/compilar_multiplayer2.mjs`

```
Multijugador: teclado del Quest, buscador de salas y avatar del vestidor en red

En el Quest, apuntar al nombre o al código abre el teclado del sistema (el manifest declara oculus.software.overlay_keyboard). Ya no se entra a
una sala al azar: la hoja lista las salas abiertas para elegir una, además del código. Los demás ven el cuerpo que cada uno eligió en el
vestidor (NetAvatarLook en NetPlayer, copia del modelo con ese aspecto) en vez de la cápsula. Para diagnosticar la caída de WebGL se registra
el motivo de cada desconexión, y en WebGL la cola del transporte pasa a 512 paquetes por cuadro.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

Docs para tu cierre: `Docs/CHANGELOG.md` «2026-12-08 — Multijugador (PC2): teclado del Quest, buscador de salas (sin unirse al azar) y avatar del
vestidor en red; log del motivo de desconexión para WebGL.» La checklist de `PRUEBA_QUEST_SIGUIENTE.md` (bloque Multijugador) ya está actualizada.

## 5. WebGL: lento y se cae a los 2 s (diagnóstico, sin medir)

**Lo lento** es casi seguro el juego, no la red: WebGL corre en un solo hilo (física, URP, agua, VFX y el modelo ONNX del reconocimiento en el
mismo cuadro, sin hilos de trabajo) y, como cliente, además mueve por `MovePosition` todos los cuerpos que sigue del anfitrión. A pocos cuadros
por segundo la red también se atiende pocas veces por segundo, porque el transporte se procesa una vez por cuadro.

**La caída a los 2 s**, causas por orden de probabilidad:
1. **Builds de commits distintos.** Si el WebGL no salió de 3dd01bd6 como los APK, Netcode rechaza la conexión al validar la configuración
   («NetworkConfig mismatch») o falla al leer las variables del avatar, que cambiaron con `manos-red`. Eso pasa justo después de conectar, el
   tiempo que vio Tamara. *Se mide:* el log del anfitrión (`adb logcat -s Unity` en el Quest que creó la sala) dice el motivo, y con esta tanda
   queda la línea `[Net] desconexión del cliente N: <motivo>`.
2. **El estado completo al entrar no le entra a WebGL.** El que entra tarde recibe de golpe todos los cuerpos (`NetWorld.SendFull`), todos los
   lienzos con sus trazos (`NetCanvasSync.SendFull`: crece con lo que los Quest ya habían dibujado) y fuego y agua, más las poses a 15 Hz.
   Con WebGL a pocos cuadros, más de 128 paquetes llegan entre cuadro y cuadro y el transporte los descarta («Receive queue is full» en la consola
   del navegador). Si del lado del anfitrión se llena la cola confiable hacia ese cliente, Netcode lo desconecta a propósito («Couldn't add payload
   … Closing connection N»). *Se mide:* esas dos líneas (navegador y Quest anfitrión). Mitigación en esta tanda: cola de 512 en WebGL. Si sigue,
   lo próximo es partir el estado completo en mensajes por lienzo.
3. **Una excepción al armar el mundo en WebGL** (al crear las copias de rocas o clones, o al leer los trazos): corta el manejo de los mensajes.
   *Se mide:* errores rojos en la consola del navegador justo antes de la caída.
4. **Huella distinta** («El mundo del anfitrion es distinto del tuyo»): no desconecta, pero apaga la réplica. Si aparece, es la causa 1.

**Qué mediría, en orden:** (a) confirmar el commit de cada build (pantalla de créditos o log de arranque); (b) consola del navegador (F12) +
`adb logcat -s Unity` del anfitrión durante la entrada, buscando las líneas de arriba; (c) un build WebGL de *desarrollo* con el Profiler
conectado para ver el ms por cuadro y cuánto se lleva la red (`NetworkManager`/`UnityTransport`), física y render; (d) el Runtime Network Stats
Monitor de Netcode o el ancho de banda por segundo del anfitrión, para ver el tamaño del estado completo al entrar el tercer jugador.
