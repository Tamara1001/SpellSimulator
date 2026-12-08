---
tags: [multijugador, prueba, quest]
---
# Multijugador: errores probables antes de la prueba en VR (2026-12-07)

Revisión de lectura del código de red (`Scripts/Net/**`, `NetPlayer`, `NetSession`, `NetWorld`, `NetCast`, `NetCanvasSync`) contra lo que cambió
desde el F6 (manos VR, agarre cercano, cinturón, grimorio y vestidor, menú VR, aparición KI-190, mapa regenerado). Sin Unity: nada de esto se midió;
la prueba a mano está en [handoff_pc2/PRUEBA_QUEST_SIGUIENTE.md](handoff_pc2/PRUEBA_QUEST_SIGUIENTE.md) (bloque «Multijugador»).
Los arreglos van en la tanda `Logs/tanda/multiplayer.md`. El Duelo queda afuera (se apaga para la entrega).

**Cómo está armado (para leer la tabla):** el único `NetworkObject` es el avatar (`Resources/Net/NetPlayer`); todo lo demás viaja con mensajes propios
(`NetWorld`: cuerpos de la escena por id de jerarquía + huella; `NetCanvasSync`: trazos; `NetCast`: el hechizo compilado lo ejecuta el anfitrión;
`NetReactiveSync`/`NetEffectsSync`: fuego, humedad, agua). Por eso «NetworkPrefabs faltantes» casi no aplica, pero sí «huella distinta» y
«objetos creados en juego que cada máquina simula por su cuenta».

Gravedad: **ALTA** = rompe la prueba o le cambia el mundo a otro jugador; **MEDIA** = se nota y confunde; **BAJA** = detalle.

## Arreglados en la tanda `multiplayer` (compilan sin Unity)

| # | Gravedad | Dónde | Qué pasaba | Arreglo |
|---|---|---|---|---|
| M1 | **ALTA** | `UI/MainMenu.Net.cs:166`, `Net/NetSession.cs` | En el Quest el campo del código de sala no tiene teclado (no hay teclado virtual en el menú VR): **el Quest no podía unirse**, solo crear la sala. | «Unirse» con el código vacío entra a la sala abierta más nueva (`NetSession.JoinNewestAsync`, regla pura `NetRoomPick` + test). Con código sigue igual. |
| M2 | **ALTA** | `Net/World/NetWorld.cs:953` (`InterceptReset`) + `UI/MainMenu.Net.cs:192` | Al volver al menú (o «Salir de la sala») un CLIENTE llama `ResetWorldAfterNet` mientras la sesión todavía está viva: el reinicio se le **pide al anfitrión y le reinicia el mundo a todos**. | Mientras se sale (`NetSession.IsLeaving`, `ShutdownInProgress` o sin escuchar) el reinicio es local. |
| M3 | **ALTA** | `Net/World/NetWorld.cs:251` (`FixedUpdate` → `NetCanvasSync.Tick`) | Ese mismo reinicio local deja los lienzos en blanco y el siguiente tick de dibujo lo mandaba como «borrar todo» (los lienzos del anfitrión podían quedar borrados). | Saliendo de la sala no se mandan ticks (dibujo, fuego, agua, agarres). |
| M4 | MEDIA | `Net/World/NetWorld.cs:203` (`End`) | Al cerrar la sesión Netcode ya borró el rol (`IsServer` es false en `OnClientStopped`, verificado en `NetworkManager.ShutdownInternal`): el ANFITRIÓN destruía sus propios objetos creados en juego (rocas, lienzos de suministro, reciclados) como si fueran copias. | El rol se guarda en `Begin` (`sessionIsServer`). |
| M5 | MEDIA | `Net/NetSession.cs:46` (`Exists`) usado en 12 archivos de `Lab/`, `World/CanvasRestocker.cs`, `World/DisplayStock.cs:69` | `NetSession.Exists` es true para siempre una vez que se tocó «Crear sala»/«Unirse», aunque falle o se salga: después **el laboratorio queda bloqueado («solo en modo Libre»), el restocker no saca nada y los exhibidores no se reponen** hasta reiniciar el juego. | `NetSession.InRoom` (conectando, anfitrión o cliente) en esos chequeos. `Exists` queda para el menú (reconectar). |

## Pendientes (no arreglados: dueño de otra sesión, riesgo o falta medir)

| # | Gravedad | Dónde | Qué puede pasar | Qué hacer |
|---|---|---|---|---|
| P1 | **ALTA** | `Net/World/NetWorld.cs:54` y `:229` (huella de cuerpos) | Si PC y Quest no salen **del mismo commit** (mapa regenerado hoy en la PC2), la huella difiere y el cliente apaga la réplica de objetos: se ven los jugadores pero cada uno tiene su mundo. Error en consola: «El mundo del anfitrion es distinto del tuyo». | Compilar APK y build de PC del mismo commit. Es lo primero que mira la checklist. |
| P2 | MEDIA | `Player/PlayerSpawn.cs:206` (`Place`), `World/Map/SpawnRules.cs` | Todos aparecen en el **mismo punto** (nexo o terraza): el avatar del otro (cápsula sin collider) queda encimado con la cámara. En PC entrar a la sala no mueve al jugador. No hay caídas por esto (los avatares no tienen física). | Desplazar por `PlayerRegistry.LocalOwnerId` al ubicar en el nexo. No lo toqué: `altura2` tiene un `PlayerSpawn.cs` pendiente. |
| P3 | MEDIA | `UI/MainMenu.cs:289`, `Learning/Grimoire.cs:1103` | «Menú principal»/«Salir» del grimorio **sale de la sala sin confirmar**; si lo hace el anfitrión, se cierra la sala para todos. No existe el «Quedarme en la sala» (la pausa no congela el juego, así que no hace falta para la red). | Confirmación «Salir de la sala / Quedarme» en el grimorio (sesión del menú/grimorio). Para hoy: avisarlo en la prueba. |
| P4 | MEDIA | `Net/NetPlayer.cs` + `Logs/tanda/manos-red.md` | Hasta que entre `manos-red`, los demás ven las manos de VR como **esferas** (solo posición, sin giro ni dedos). El avatar del vestidor (`Grimoire.Avatar.cs`) **no viaja**: los demás ven la cápsula teñida y el nombre. | Esperado para la entrega; `manos-red` después de `manos-manitos`. |
| P5 | MEDIA | `UI/MainMenu.cs` (`EnterSandbox` → cartel del tutorial en VR, KI-190) | El que entra en VR ve «Hacer el tutorial / Saltear». El tutorial corre local (puertas, rearmado de objetos) en un mundo que manda el anfitrión: objetos del tutorial que saltan a la pose del anfitrión. | En la prueba elegir **Saltear**. |
| P6 | MEDIA | `World/RopeBridge.cs:79`, `World/Ambient/AmbientFloaters.cs`, `World/Companion/Brushbuddy*.cs`, astillas de `DebrisPool` | Física creada en juego que **no se replica**: cada máquina tiene su puente colgante (romperlo no se ve en la otra), sus papeles flotando y su Brushbuddy. | Aceptable para la entrega; anotarlo si confunde. |
| P7 | BAJA | `Player/VrNearGrab.cs:37` | En un CLIENTE los cuerpos que sigue del anfitrión son cinemáticos: el agarre cercano solo encuentra lo que es `IInteractable`; un cuerpo genérico hay que apuntarlo con el rayo. | Mirar en la prueba (punto 4 de la checklist). |
| P8 | BAJA | `Net/World/NetBody.cs:170` | Lo que un cliente suelta sigue su física 0,35 s y después salta a la pose del anfitrión: un tirón chico al arrojar con latencia alta (Relay). | Esperado. |
| P9 | BAJA | `Net/NetPlayer.cs:109` | La raíz del avatar es el cuerpo del jugador, no la cabeza: si el de VR camina en su cuarto, los demás ven la cabeza separada de la cápsula. | Esperado. |
| P10 | BAJA | `Player/LocalPlayerContext.cs:42` | `FieldInfo.GetValue` por reflexión en cada `LateUpdate` del avatar (dos veces por cuadro): roza la regla de cero allocations. | Cachear los `Transform` cuando no sean null. |
| P11 | BAJA | `UI/MainMenu.uxml` (`net-name`) | El nombre tampoco se puede escribir en el Quest: queda «Mago». Con dos «Mago» se distinguen por el color de la cápsula. | Esperado. |

## Lo que NO es problema (revisado)

- **NetworkPrefabs:** solo hay uno (el avatar, en `Resources`, se registra en `NetSession.CreateNetworkManager`). Nada más usa `NetworkObject`.
- **Agarre cercano, flotar y cinturón:** todo pasa por `PlayerInteractor.TryGrab` → `NetWorld.AllowLocalGrab` y `Holdable`, así que el anfitrión
  valida y retoma lo soltado; «soltar flotando» manda el aviso de fijar (`PinnedBody`/lienzo flotando) en `SendRelease`. Lo guardado en la barra/cinturón
  se apaga y eso viaja en la pose (`active`); el cinturón nuevo no lo leí entero: confirmarlo en la prueba (punto 4).
- **Hechizos:** el cliente propone el hechizo compilado y el anfitrión lo ejecuta y lo reenvía (`NetCast`), así que los ven todos.
- **Permiso de internet en Android:** `ForceInternetPermission: 1` y `cloudProjectId` configurados.
