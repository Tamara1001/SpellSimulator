# Auditoría de red (multijugador) — SpellSimulator

PC2, 2026-12-08. **Solo lectura:** no se tocó el proyecto, no se abrió Unity y no se midió nada en ejecución. Los números salen del código
(`Scripts/Net/**`, `Resources/Net/NetPlayer.prefab`, `Packages/manifest.json` y el código fuente de Netcode/UTP en `Library/PackageCache`).
Son **estimaciones**: la sección «Cómo probarlo» explica cómo confirmarlas en la PC1.

Base: `main` en `e49387a0` (ya incluye multiplayer4 y multiplayer5: `NetBodyPose`, `NetBuddyPose`, `NetContact`, `PlayerRoster`).

---

## 0. Resumen en 6 líneas

1. **Todo va por WebSocket seguro (WSS) sobre TCP, también entre PC y Quest.** Por eso los mensajes «no confiables» llegan igual en orden y con
   reintentos: si se pierde un solo paquete en el wifi, **se frena todo** (avatares, objetos y trazos) unos 200–400 ms hasta que TCP lo
   reenvía. Es la causa más probable de los **tirones ocasionales**, aun con 2 jugadores.
2. El ancho de banda **no** es el problema hoy: con 4 jugadores son ~20–45 KB/s de bajada por cliente. El que sufre es el **anfitrión**: su subida
   crece con N² (130 KB/s con 4 jugadores en un momento caótico, 300–460 KB/s con 8). Si el anfitrión es un Quest en wifi, eso se nota.
3. **El dibujo en red loguea con `Debug.Log` cada 50 ms por lienzo** (al mandar y al recibir) y aloca listas y arreglos en cada tick. Con
   varios dibujando, son decenas de logs por segundo en cada máquina: tirones de CPU y basura (GC), sobre todo en el Quest.
4. En los clientes, **los ~200 cuerpos de la escena** se mueven con `MovePosition` en **cada paso de física (50 Hz)**, aunque estén quietos.
   No depende de cuántos jugadores haya, pero es el costo fijo más grande del cliente (Quest y WebGL).
5. **Los avatares remotos no tienen LOD:** cuerpo con IK, manos con dedos, gusano y sombrero se animan y proyectan sombra a cualquier distancia.
   El gusano remoto además se piela siempre (`updateWhenOffscreen`). Con 8 jugadores el costo es lineal, sin tope.
6. **Al entrar un jugador** hay picos en **todas** las máquinas: cada una instancia su avatar, sus manos y su gusano (con `Resources.Load` y
   `FindFirstObjectByType`). El que entra recibe todo el estado de golpe y **repinta todos los lienzos en un solo cuadro**.

---

## 1. Transporte y frecuencias

### 1.1 Librería y configuración

| Qué | Valor | Dónde |
|---|---|---|
| Netcode | Netcode for GameObjects 2.13.3 + Unity Transport 2.x + Multiplayer Services 2.4.0 (Relay) | `Packages/manifest.json` |
| Topología | Cliente-servidor con anfitrión (host). Todo lo que un cliente manda a otro pasa por el anfitrión | `NetSession` |
| Transporte por internet | Relay con **WSS** (`RelayProtocol.WSS`, `UseWebSockets = true`) para **todos**, para que entre WebGL | `NetSession.WssOptions`, `UseTransport` |
| Transporte local (pruebas) | UDP directo por IP | `StartDirectHost/Client` |
| Tick de Netcode | **30 Hz** (`TickRate = 30`) | `NetSession.CreateNetworkManager` |
| Cola de paquetes | 128 por cuadro (512 en WebGL) | ídem |
| Ventana confiable | 64 paquetes; cola de envío dinámica (cabe ~30 s de tráfico); desconexión por silencio a los **30 s** | `UnityTransport.cs` del paquete |
| Jugadores por sala | **4** (`MaxPlayersCoop = 4`) | `NetSession` |
| Objetos de red | Un solo `NetworkObject` por jugador (`NetPlayer`). Cuerpos, lienzos, fuego, agua, portales y hechizos van con **mensajes propios** (`CustomMessagingManager`) | `NetWorld` y compañía |

> Ojo: hoy **no se puede** jugar con 8. Los números de 8 jugadores de este informe son para decidir si conviene subir el tope.

### 1.2 Qué se manda, cada cuánto y cuánto pesa

Bytes de **contenido**. Netcode suma ~10–15 B por mensaje (tipo, id del objeto, índice del componente, marcas de qué variable cambió) y agrupa
todos los mensajes de un tick en un solo paquete. Cada paquete por WSS paga además unos **~80 B** (WebSocket + TLS + TCP/IP).

**Avatar (`NetPlayer`, lo escribe el dueño; el anfitrión lo reenvía a los demás):**

| Dato | Frecuencia real | Contenido | Cuantizado | Notas |
|---|---|---|---|---|
| Raíz: posición + giro Y (`ClientNetworkTransform`) | hasta 30 Hz si se mueve (umbral 1 mm / 0,01°) | ~16 B | **No**: float completo, sin media precisión ni compresión de cuaternión, deltas confiables | `NetPlayer.prefab`: `UseHalfFloatPrecision: 0`, `UseUnreliableDeltas: 0` |
| `headPos` (Vector3) + `headRot` (Quaternion) | **30 Hz** (se escriben en cada `LateUpdate`) | 12 + 16 B | **No** | En VR cambian en todos los cuadros: siempre se mandan |
| `mainHandPos`, `secondaryHandPos` | 30 Hz | 12 + 12 B | **No** | Se mandan también en VR, aunque ahí hay manos de verdad (`*HandPose`) |
| `leftHandPose`, `rightHandPose` (`NetHandPose`) | 20 Hz | 20 + 20 B | Sí: mm en `short`, cuaternión 4×`short`, dedos en `byte` | Solo VR; en PC quedan en 0 y no se mandan |
| `bodyPose` (`NetBodyPose`: cadera, columna, pecho) | 20 Hz | 31 B | Sí (igual que las manos) | En PC también, cuando camina |
| `buddyPose` (`NetBuddyPose`) | 10 Hz | 26 B | Parcial: la **posición va en float** (12 B) | |
| `avatarLook`, `playerName`, `status` | solo al cambiar | 8 / 32 / 2 B | Sí | |

**Por avatar en VR caminando ≈ 4,7 KB/s de contenido** (2,0 KB/s cabeza y esferas + 1,5 KB/s manos y cuerpo + 0,9 KB/s raíz + 0,3 KB/s gusano).
En PC, ≈ 3 KB/s.

**Mundo (`NetWorld` y sincronizadores; lo manda el anfitrión):**

| Canal | Frecuencia | Por elemento | Entrega | Notas |
|---|---|---|---|---|
| `sw.snap`: poses de cuerpos sueltos | 15 Hz, solo los que se movieron (≥ 3 mm o ≥ 0,25°) + 12 cuerpos de refresco cada 0,5 s | **23 B** (id 2 + posición float 12 + cuaternión 4×short 8 + activo 1) | No confiable secuenciado (pero por WSS llega igual por TCP) | Paquetes de hasta 40 poses (~920 B) |
| `sw.hold`: lo que sostiene un cliente | 20 Hz por cuerpo sostenido | 23 B | No confiable | Cliente → anfitrión; el anfitrión lo reenvía en `sw.snap` |
| `sw.spawn/remove/held/rel/jump` | por evento | 6–60 B | Confiable | Rocas y clones, con tope de 40 (`WorldObjectBudget`) |
| `sc.ops`: trazos | cada 50 ms por lienzo que cambió | ~30–50 B por tramo (delta de 1–2 B por punto, `StrokeCodec`) | Confiable, fragmentado | El anfitrión lo reenvía tal cual a los otros clientes |
| `rx.states`: fuego, humedad, rotura de objetos | 4 Hz, solo los que cambiaron | 6 B | Confiable | Un objeto que arde cambia en casi todos los ticks |
| `rx.grass`: pasto en llamas | 2 Hz mientras cambia | **1225 B fijos** (70×70 celdas × 2 bits, entero, sin delta) | Confiable | ~2,4 KB/s mientras haya fuego |
| `fx.pud`: charcos | 4 Hz, los que cambiaron | 19 B | Confiable | Posición y litros en float |
| `fx.*`: hielo, tierra, cráteres | por evento | ~54 B por pieza | Confiable | |
| `sc.cast` / `sc.fx`: hechizos | por lanzamiento (tope 5/s por cliente) | `SpellIR` compacto | Confiable | Cada máquina arma el efecto visual; cuerpos y fuerzas, solo el anfitrión |
| `pt.*`: portales | por evento | ~16 B | Confiable | |
| `du.state`: duelo | 10 Hz, solo a los 2 duelistas | chico | No confiable | |
| `pc.hit/apply`: contacto | por golpe (tope 8/s) | 32 B | Confiable | |

### 1.3 Ancho de banda estimado

Supuestos: todos en VR caminando; **«tranquilo»** = ~5 cuerpos moviéndose, poco fuego y la mitad dibujando; **«caótico»** = viento o agua
moviendo 40 cuerpos, pasto ardiendo, charcos y todos dibujando. Incluye ~3 KB/s de encabezados por conexión (30 paquetes/s × ~80 B de WSS/TLS/TCP).

| Jugadores | Bajada de cada cliente: tranquilo / caótico | Subida de cada cliente | **Subida del anfitrión**: tranquilo / caótico | Bajada del anfitrión |
|---|---|---|---|---|
| 2 | 12 / 32 KB/s | ~8 KB/s | 12 / 32 KB/s | ~8 KB/s |
| 4 | 22 / 43 KB/s | ~8 KB/s | **66 / 130 KB/s** (0,5–1 Mbit/s) | ~24 KB/s |
| 8 (hoy no se puede) | 43 / 66 KB/s | ~8 KB/s | **300 / 460 KB/s** (2,4–3,7 Mbit/s) | ~56 KB/s |

Cómo se calcula: bajada de un cliente ≈ (N−1) × 4,7 KB/s de avatares + mundo (3–4 KB/s tranquilo, 22–30 KB/s caótico) + encabezados.
El anfitrión le manda eso **a cada uno** de los N−1 clientes, así que su subida crece con N². Además, Relay retransmite todo, así que la latencia
es la del anfitrión al Relay más la del Relay al cliente.

**Lectura:** con 2–4 jugadores el volumen es chico. Lo que hace daño es **TCP**: con pérdidas de wifi del 1–2 %, cada pérdida frena la
conexión entera. Con 8 jugadores y un Quest de anfitrión, la subida empieza a ser un problema real.

---

## 2. Autoridad e interpolación

- **Cuántos `NetBody`:** todos los `Respawnable` con Rigidbody presentes al cargar la escena. En `Pradera.unity` hay **204** componentes
  `Respawnable` (`Escena.unity`: 32). Se suman las rocas y los clones creados en juego (tope 40 en total, 12 por tipo; según KI-113, el
  presupuesto no cuenta por jugador).
- **Quién manda:**
  - El **anfitrión** simula todo lo suelto.
  - **Quien agarra** un objeto lo mueve con su física y avisa. El anfitrión arbitra los conflictos (`sw.grab` → `sw.deny`) y retoma la
    simulación al soltar (`sw.rel` lleva la velocidad).
  - Cada jugador manda sobre su avatar (`ClientNetworkTransform`, autoridad del dueño).
  - La vida en Libre la decide el dueño; la del duelo, el anfitrión.
- **Hechizos que generan muchos objetos:**
  - El hechizo viaja una sola vez como `SpellIR` (`NetCast`). Cada máquina arma el efecto visual por su cuenta. **Solo el anfitrión** aplica
    fuerzas y crea cuerpos (rocas con `RegisterSpawned`, una por mensaje confiable).
  - El costo de red no está en el hechizo sino en **lo que mueve**: cada cuerpo empujado entra a `sw.snap` a 15 Hz (23 B × 15 = 345 B/s por
    cuerpo y por cliente). Un viento que mueve 40 cajas son ~14 KB/s por cliente y ~95 KB/s de subida del anfitrión con 8 jugadores.
  - No hay tope de cuántos cuerpos entran a un snapshot (se parte en paquetes de 40, pero se mandan todos).
- **Interpolación en el cliente:**
  - **Cuerpos:** `NetBody` en modo Follower hace `MovePosition`/`MoveRotation` en `FixedUpdate` hacia el último objetivo, con suavizado
    exponencial (18/s). No usa un búfer de tiempo.
  - **Lo malo:** no se detiene al llegar. Los ~200 cuerpos quedan en Follower y **cada uno hace `MovePosition` 50 veces por segundo para
    siempre**, aunque esté quieto. Así quedan despiertos en PhysX y se recalculan sus contactos. Estimado: 0,3–1 ms por paso en el Quest y
    más en WebGL (un solo hilo). Ya lo sospechaba multiplayer2 para WebGL.
  - **Avatar:** la raíz usa la interpolación de `NetworkTransform` (búfer de 0,1 s). Cabeza, esferas, manos, cuerpo y gusano usan **solo
    suavizado exponencial** sobre el último valor recibido, sin búfer ni marca de tiempo. Si los paquetes llegan juntos (cosa que pasa con TCP
    después de una pérdida), el remoto da un salto. El costo de CPU es despreciable (unos pocos `Lerp`/`Slerp` por avatar).

---

## 3. CPU por jugador remoto

Por cada remoto, en **cada** máquina:

| Pieza | Qué hace por cuadro | Costo estimado (Quest 3) |
|---|---|---|
| `NetPlayer.FollowNetwork` | 4 `Lerp`/`Slerp`, cartel del nombre mirando a la cámara | < 0,01 ms |
| `RemoteAvatarPose.Tick` | Marcha, giro del cuerpo, IK analítico de 2 huesos en 2 piernas y 2 brazos, cadera, columna y pecho | ~0,02–0,04 ms |
| `VrRemoteHands` | 2 manos × ~15 huesos de dedos (`VrGripPose`) | ~0,02 ms |
| `BrushbuddyPuppet` + `BrushbuddyRig` | Pose suavizada y huesos de columna y patas | ~0,02 ms |
| Pielado (skinning) | Cuerpo del vestidor (varias `SkinnedMeshRenderer`: ropa, pelo, sombrero), manos y gusano. **El gusano remoto tiene `updateWhenOffscreen = true`**: se piela aunque no se vea | GPU/CPU: 0,05–0,2 ms |
| Render | Cuerpo y gusano **proyectan sombra** (solo las manos y el casco de tinta la tienen apagada). Dentro del alcance del espejo (`PlanarMirror`, que ya tiene niveles por distancia) se dibujan otra vez | 6–15 draw calls por remoto, más las de sombra |
| Anfitrión: `NetPlayerContact` | Cápsula trigger por remoto (física) | despreciable |

- **¿Escala lineal?** Sí: no hay nada cuadrático en la CPU de los avatares. Son unos **0,1–0,3 ms por remoto** sumando scripts y pielado,
  más su parte de draw calls: con 7 remotos, ~1–2 ms de los 11 ms que tiene un cuadro del Quest a 90 Hz.
- **¿Hay LOD?** **No.** No hay distancia de corte para el IK, ni frecuencia reducida para los lejanos, ni sombra apagada lejos, ni pausa del
  gusano fuera de vista.
  - `bodyRenderers` y la expansión de los bounds (0,45 m) no hacen de LOD.
  - Lo único con niveles es el espejo.
- **Lo que sí es cuadrático: la red del anfitrión.** Recibe N−1 avatares y reenvía cada uno a N−2 clientes. Con su serialización por
  `NetworkVariable` son (N−1)² mensajes por tick. Con 8 jugadores, ~49 deltas × 30 Hz; manejable en PC y notable en un Quest anfitrión.

---

## 4. Picos

### 4.1 Cuando entra un jugador

**En el anfitrión** (`NetWorld.OnClientConnected`), en el mismo cuadro:
- `SendFull` del mundo: 204 × 23 B ≈ 4,7 KB, más los datos de rocas y clones.
- `NetCanvasSync.SendFull`: **todos los lienzos con tinta**, cada uno con `EncodeSession`. Crece con lo dibujado: unos 20 lienzos usados
  pueden ser **20–60 KB**.
- Reactivos (~0,8 KB), pasto (1,2 KB), efectos (piezas de tierra: 54 B cada una) y el estado de cada portal.
- Todo en mensajes confiables y fragmentados. Con una ventana de 64 paquetes, 60 KB son ~45 paquetes de golpe. Sumado al tráfico normal, en
  WebGL a pocos cuadros por segundo se llena la cola (ver §5).

**En el que entra** (`OnFull` de cada sincronizador):
- `CreateReplica` instancia cada roca y clon.
- `ApplyPose` con salto para 204 cuerpos (todos pasan a cinemáticos de golpe).
- **`DrawingCanvas.Redraw()` de cada lienzo con tinta en el mismo cuadro:** estampa cada punto de cada trazo con la GPU. Un mundo muy
  dibujado son miles de estampados en un cuadro: el **pico más grande** al entrar.

**En todas las demás máquinas** (`NetPlayer.OnNetworkSpawn` y `ShowLook` del nuevo):
- `VrRemoteHands.Mount` (instancia las manos).
- `FindFirstObjectByType<PlayerAvatar>(Include)`: busca en toda la escena.
- `PlayerAvatar.CreateRemote`: `Instantiate` del modelo, `MapRig` con `GetComponentsInChildren` y ajuste de bounds.
- Al llegar el primer `buddyPose`: `BrushbuddySpawner.SpawnPuppet` hace `Resources.Load` + `Instantiate` y arma el rig.
- **Cada entrada provoca un tirón en todos.** Con mucho entrar y salir (churn) se repite.

Además, al empezar la sesión, `NetWorld.BuildRegistry` arma y loguea un solo string con las ~200 claves (una vez) y busca con
`FindObjectsByType` en `NetWorld`, `NetCanvasSync` y `NetReactiveSync`. Es un pico único al conectar.

### 4.2 Dos dibujando a la vez en el mismo lienzo

- Cada máquina revisa **todos** los lienzos registrados cada 50 ms (`Tick` → `LooksChanged`, que recorre los trazos para sumar puntos). Son
  ~100–130 lienzos: barato si hay pocos trazos.
- Cuando cambia uno:
  - `SendLocalChanges` compara la lista conocida con los trazos en ambos sentidos (O(trazos²)) y aloca `removed`, `ops`, un `Stroke` de copia
    y un `byte[]` por operación. Además hace **`Debug.Log` con interpolación de string**.
  - **Lo que se manda:** por cada dibujante, un `sc.ops` cada 50 ms con un solo alargue de su trazo: ~4 B de encabezado + ~9 B de operación
    + ~8 B de encabezado del trazo + 1–2 B por punto nuevo. Son **~30–50 B, unos 0,6–1 KB/s por dibujante**. Con dos dibujando hay dos
    flujos chicos, **no** el doble de puntos: cada uno manda solo sus puntos (multiplayer5 lo hizo bien).
  - El anfitrión reenvía cada mensaje a los otros N−2 clientes (aloca `new byte[]` y `new List<ulong>` por mensaje).
- **Lo caro no es la red sino el costo lateral:**
  1. **`Debug.Log`:** uno al mandar, uno en el anfitrión al recibir y uno en cada cliente al recibir. Con 2 dibujando y 4 jugadores, ~40 a
     80 logs por segundo en cada máquina. En los builds de Quest cada `Debug.Log` cuesta entre 0,1 y 0,5 ms (stack trace y logcat).
  2. **Pintar lo remoto:** `ApplyExtend` pinta cada punto con `DrawSegment` (y `ApplyAdd` con `DrawAt`), cada uno con su
     `BeginDraw`/`EndDraw`, o sea un cambio de RenderTexture por punto. En la GPU por tiles del Quest, cada cambio de destino cuesta.
     Conviene un `BeginDraw` por mensaje.
  3. **Diff de más:** al recibir un alargue remoto no se actualiza `lastTotalPoints`. En el tick siguiente el receptor corre el diff
     completo, no encuentra nada que mandar y vuelve a tomar la instantánea. Con dos dibujando, cada máquina diffea cada 50 ms sin necesidad.
  4. Si se pierde un alargue (`st.Points.Count != from`), el comentario dice «la próxima instantánea lo arregla», pero **no hay
     instantánea periódica de lienzos**. Ese trazo queda trunco en esa máquina hasta un borrado o deshacer. Por TCP casi no pasa; pasaría
     con transporte UDP (ver H1).

---

## 5. WebGL: ¿sigue el riesgo de la caída a los 2 s?

**Sí, sigue sin confirmar.** Lo que hay hoy:
- Cola de 512 paquetes por cuadro en WebGL (`WebGlPacketQueue`).
- Log del motivo de desconexión, con cuánto tiempo pasó desde que conectó (`NetSession.OnDisconnected`).
- Log de falla del transporte.

Lo que no cambió:
- **El estado completo al entrar sigue llegando de una vez.** El de los lienzos creció desde multiplayer2: trazos por jugador y más lienzos.
- WebGL corre en un solo hilo. Como cliente le suma los ~200 `MovePosition` a 50 Hz (H4) y el `Redraw` de todos los lienzos al entrar
  (H6), justo en los primeros segundos.
- Descartado por el código: **no es un timeout**. La desconexión por silencio es a los 30 s, y la cola de envío del anfitrión es dinámica
  (cabe ~30 s de tráfico), así que «Couldn't add payload … Closing connection» es poco probable con estos volúmenes.
- Las causas más probables siguen siendo las de multiplayer2:
  1. builds de commits distintos (configuración de Netcode distinta → rechazo al validar);
  2. una excepción al armar el mundo en WebGL (corta el manejo de mensajes);
  3. «Receive queue is full» en el navegador.
- **Riesgo nuevo:** los `NetworkVariable` de `NetPlayer` cambiaron con multiplayer4/5 (`bodyPose`, `buddyPose`, `status`). Un WebGL viejo
  contra APKs nuevos falla justo al conectar. Hay que sacar **todos** los builds del mismo commit.

**Prueba (PC1):** WebGL de desarrollo + anfitrión PC del mismo commit, con 10+ lienzos dibujados antes de que entre el WebGL. Mirar la
consola del navegador («Receive queue is full», excepciones en rojo) y el log del anfitrión (`[Net] desconexión del cliente N: <motivo> …
X s desde que conecté`).

---

## 6. Hallazgos, ordenados por riesgo de lag

### H1 🔴 Todo por WSS/TCP: una pérdida de paquete frena todo (tirones)
- **Dónde:** `NetSession.UseTransport` y `WssOptions`.
- **Qué pasa:** Relay con WSS obliga a TCP también a PC y Quest. Los canales `UnreliableSequenced` (poses de cuerpos) y `Unreliable` (duelo)
  pierden su sentido: TCP los reenvía y bloquea a los que vienen detrás (head-of-line blocking). En wifi doméstico, con 0,5–2 % de pérdida,
  da frenadas de 200–400 ms cada algunos segundos, y después todo llega junto (salto).
- **Cambio:**
  - Usar **DTLS (UDP)** cuando la sala no tenga WebGL: una opción «sala con navegador» al crear, o DTLS por defecto y WSS solo si el anfitrión
    la marca.
  - Antes de decidir, verificar en la documentación de Relay si un host DTLS acepta clientes WSS en la misma asignación. Si no se pueden
    mezclar, que lo elija quien crea la sala.
  - Las pruebas locales por IP ya van por UDP.
- **Cómo probarlo:** dos PCs por Relay (WSS hoy) con `clumsy` en Windows, 1 % de pérdida en la PC cliente, caminando y moviendo cajas: ver
  si hay saltos. Repetir con DTLS. También `HarnessBots` en modo Relay contra local para comparar.

### H2 🔴 `Debug.Log` y allocations en el dibujo en red, 20 veces por segundo
- **Dónde:** `NetCanvasSync.SendOps` («envio N operaciones»), `ProcessOps` («llegan N operaciones»), `SendLocalChanges` (listas nuevas) y
  `OnOps`/`Relay` (`new byte[]`, `new List<ulong>`).
- **Qué pasa:** con varios dibujando hay decenas de logs por segundo en cada máquina, más basura. Rompe la regla de CLAUDE.md de cero
  allocations por cuadro y da tirones de GC y CPU en el Quest.
- **Cambio:**
  - Sacar esos dos logs, o dejarlos detrás de `#if NET_VERBOSE` o de una bandera estática apagada.
  - Reutilizar las listas `removed`/`ops` y la de targets (campos del objeto).
  - Codificar el alargue directo en el `FastBufferWriter` (sin `new Stroke` ni `byte[]` intermedio).
  - Tomar el `raw` del anfitrión de un pool.
  - Igual en `NetReactiveSync.SendObjects` (`new List<int>` cada 0,25 s) y `NetEffectsSync.SendPuddles`.
- **Cómo probarlo:** Profiler conectado a un build de desarrollo en el Quest (PC1), dos jugadores dibujando 30 s en el mismo atril. Mirar
  GC Alloc por cuadro y los picos de `Debug.Log` / `NetCanvasSync.Tick`. Antes y después.

### H3 🟠 La subida del anfitrión crece con N² y no hay frecuencia adaptativa
- **Dónde:** cabeza y esferas a 30 Hz en float completo, `NetworkTransform` sin cuantizar, `sw.snap` a 15 Hz para todos.
- **Cambio, en este orden de ganancia y facilidad:**
  1. **No mandar las esferas en VR** (`mainHandPos`/`secondaryHandPos` duplican a `*HandPose`) y **bajar cabeza y esferas a 20 Hz**, junto con
     las manos: −35 % del avatar.
  2. **Cuantizar la cabeza** como las manos: mm en `short` y cuaternión en 4×`short` (de 28 B a 14 B). Mejor todavía, un solo struct
     `NetHeadPose` que junte cabeza y esferas (un delta en vez de cuatro). En el `NetworkTransform` del prefab: `UseHalfFloatPrecision`.
  3. **Frecuencia adaptativa por distancia (en el anfitrión):** reenviar a cada cliente los avatares lejanos (> 15 m) a 5–10 Hz. Con
     `NetworkVariable` no se puede elegir destinatario. Haría falta pasar la pose a un mensaje propio `av.pose` que el anfitrión reparte por
     cliente, o usar `NetworkObject.CheckObjectVisibility` / `NetworkShow` para los muy lejanos (por ejemplo a más de 60 m).
  4. **`sw.snap` con interés por distancia:** cuerpos a más de 30 m de un cliente, a 5 Hz para ese cliente (`SendNamedMessage` por cliente
     en vez de `ToAll`).
  5. **Cuantizar la posición de los cuerpos y del gusano** respecto de un origen del mapa (3×`short` a 1 cm cubre ±327 m): de 23 B a 17 B
     por pose; el cuaternión, «smallest three» en 4 B.
- **Cómo probarlo:** Runtime Network Stats Monitor de Netcode (o `NetworkManager.NetworkMetrics`) en el anfitrión con 3 bots
  (`Run Bots World (local)`). Anotar los bytes por segundo enviados antes y después.

### H4 🟠 Los ~200 cuerpos de los clientes se mueven 50 veces por segundo aunque estén quietos
- **Dónde:** `NetBody.FixedUpdate` → `MoveToward` en modo Follower, sin condición de llegada.
- **Cambio:**
  - Cuando la distancia al objetivo sea < 1 mm y el ángulo < 0,1°, poner la pose exacta y `hasTarget = false` (deja de llamar
    `MovePosition` y PhysX puede dormirlo). `SetTarget` lo reactiva.
  - Mejor todavía, un solo `NetWorld.FixedUpdate` que recorra solo los «activos», sin 200 `FixedUpdate` de MonoBehaviour.
- **Cómo probarlo:** Profiler en un cliente (Quest o WebGL) parado en el Nexo sin tocar nada: `Physics.Simulate` y `FixedBehaviourUpdate`,
  antes y después. En WebGL debería subir el FPS.

### H5 🟠 Avatares remotos sin LOD
- **Dónde:** `NetPlayer.FollowNetwork`, `RemoteAvatarPose`, `VrRemoteHands`, `BrushbuddyPuppet`/`Rig`, `BrushbuddySpawner.Build`
  (`updateWhenOffscreen = true` también en la copia) y `PlayerAvatar.CreateRemote` (no apaga la sombra).
- **Cambio:** un `RemoteLod` puro y testeable con 3 niveles por distancia a la cámara local:
  - **Cerca, < 12 m:** todo como hoy.
  - **Medio, 12–30 m:** IK y dedos a 30 Hz (o cada 2 cuadros), gusano sin `updateWhenOffscreen`, sin sombra del cuerpo y del gusano.
  - **Lejos, > 30 m:** sin IK (pose fija caminando o parado), manos sin dedos, gusano apagado. Si está fuera de vista
    (`renderer.isVisible`), saltear la pose por completo.
  - El espejo ya tiene niveles: no hace falta tocarlo.
- **Cómo probarlo:** 3 bots caminando lejos y cerca del anfitrión. Profiler: ms de `NetPlayer.LateUpdate` + `PostLateUpdate.UpdateAllSkinnedMeshes`
  y los draw calls de sombra, a 5 m y a 40 m.

### H6 🟠 Picos al entrar un jugador (en todos y, sobre todo, en el que entra)
- **Dónde:** `NetPlayer.ShowLook`/`ShowBuddy`, `VrRemoteHands.Mount`, `NetCanvasSync.OnFull` (un `Redraw` por lienzo, todos en el mismo
  cuadro) y `NetWorld.OnClientConnected` (todo el estado de una vez).
- **Cambio:**
  - **Precalentar en la entrada a la sala:** cachear `PlayerAvatar` (sin `FindFirstObjectByType` por remoto). Hacer el `Resources.Load` del
    gusano y las manos una vez al empezar la sesión. Opcional: un pool de 3 avatares remotos armados y ocultos.
  - **Repintar en diferido:** encolar los lienzos de `OnFull` y repintar 1–2 por cuadro, primero los más cercanos. Los lejanos e inactivos,
    al acercarse (ya hay `CanDraw`).
  - **Escalonar el envío:** en el anfitrión, mandar el estado completo de los lienzos en un mensaje por lienzo, repartidos en varios ticks
    (por ejemplo 4 lienzos por tick). El de los cuerpos ya es chico.
- **Cómo probarlo:** `Run Bots (churn local)` con 10+ lienzos dibujados en el anfitrión. Profiler del anfitrión (pico al entrar cada bot) y
  log del bot (tiempo hasta recibir `sc.full`). En el Quest: entrar con el Profiler conectado.

### H7 🟡 Interpolación del avatar sin búfer: los remotos saltan cuando los paquetes llegan juntos
- **Dónde:** `NetPlayer.FollowNetwork`/`SmoothBody`, `BrushbuddyPuppet.Update`, `VrRemoteHands`. Solo suavizado exponencial (18/s) sobre el
  último valor.
- **Cambio:**
  - Guardar las últimas 3–4 muestras con su tiempo de llegada (o el tick de Netcode) e interpolar con un retraso fijo de ~100 ms, como hace
    `NetworkTransform`. Netcode trae `BufferedLinearInterpolatorVector3`/`Quaternion`, que se pueden usar directo.
  - Lo mismo para `NetBody` en Follower.
  - Combina con H1: con UDP llegan parejos, pero el búfer igual tapa el jitter del wifi.
- **Cómo probarlo:** `NetSession.SimulatedLatencyMs` (100 ms) + `clumsy` con jitter de 30 ms. Mirar las manos de un remoto en VR.

### H8 🟡 Fuego del pasto entero cada 0,5 s y reactivos confiables que cambian siempre
- **Dónde:** `NetReactiveSync.SendGrass` (1225 B fijos mientras arde) y `SendObjects` (humedad y quemado en progreso: cambian casi todos
  los ticks).
- **Cambio:**
  - Pasto: mandar **solo las celdas que cambiaron** (índice `ushort` + 2 bits) y el entero solo al entrar alguien o cada 5 s.
  - Reactivos: mandar el progreso (wet, burn) **a 1–2 Hz o con umbral** (cambio ≥ 8/255) y los flags (arde, roto) al instante.
- **Cómo probarlo:** `Run Bots Effects (local)`, pasto ardiendo 30 s: bytes por segundo de `rx.*` en las métricas de Netcode.

### H9 🟡 Pintar lo remoto cambia de RenderTexture por cada punto
- **Dónde:** `NetCanvasSync.ApplyExtend` (`DrawSegment` por punto) y `ApplyAdd` (`DrawAt` por punto con su `BeginDraw`/`EndDraw`).
- **Cambio:** un `BeginDraw` por mensaje y estampar todos los puntos adentro (como ya hace `Redraw`). Sumar `DrawSegments(list)` en
  `DrawingCanvas`.
- **Cómo probarlo:** Profiler de GPU del Quest con dos dibujando a la vez. Comparar los cambios de destino (`SetRenderTarget`) por cuadro.

### H10 🟡 Sin tope de cuerpos por snapshot ni prioridad
- **Dónde:** `NetWorld.ServerTick` manda todos los que se movieron.
- **Cambio:**
  - Tope de bytes por tick y por cliente: por ejemplo 2 paquetes de 40 poses, priorizados por distancia y velocidad. Los que no entran
    esperan al tick siguiente (el refresco rotativo ya existe).
  - Para lo que vuela muy rápido (rocas lanzadas), mandar también la velocidad (+6 B) y extrapolar en el cliente: alcanza con menos Hz.
- **Cómo probarlo:** `Run Bots World (local)` con un viento sobre la zona de cajas: bytes por tick en el anfitrión y cuánto tarda en
  verse en los clientes.

### H11 🟢 Más chicos (anotar, sin apuro)
- `ApplyExtend`: si se pierde un tramo, el trazo queda trunco (no hay re-sincronización). Importa si se pasa a UDP (H1): pedir
  `sc.full` de ese lienzo cuando `from` no coincide.
- `lastTotalPoints` no se actualiza al aplicar ops remotas: diff inútil cada 50 ms (§4.2).
- `NetPlayer.DriveFromSource` escribe 4 `NetworkVariable` por cuadro: Netcode compara y marca sucio, sin alocar, pero hace 4 compares por
  cuadro. Resuelto si se agrupan en `NetHeadPose` (H3).
- El anfitrión simula los objetos sostenidos por clientes como `RemoteDriven` (`MoveToward(0.6)`) y los reenvía en `sw.snap`: lo que
  sostiene un cliente le llega a un tercero con latencia doble más el suavizado. Aceptable.
- El tope de 4 jugadores está fijo en `MaxPlayersCoop`: para subirlo a 8, hacer antes H1, H3 y H5.

---

## 7. Cómo probar en la PC1

**Herramientas que ya existen:**
- `Editor/HarnessBots.cs`: el editor hospeda y lanza **3** bots (`BotCount = 3`) como ejecutables `-batchmode -nographics` desde
  `Builds/Bot`. Menús `SpellSimulator/Harness/Run Bots …`: local, Relay, churn, World, Draw, Grab, Grab 150 ms, Effects, Portal, Cast y
  Duel. Resultado en `Logs/harness-bots.txt` y `Logs/bots/`.
- `-botlatency N` y `NetSession.SimulatedLatencyMs` simulan latencia (solo en builds de desarrollo y en el editor).

**Límites de los bots** (tenerlos en cuenta al leer los resultados):
- Los bots no son VR: no mandan `leftHandPose`, `rightHandPose` ni `bodyPose` con datos. Su tráfico se parece al de un jugador de PC
  (~3 KB/s, no 4,7).
- En modo local van por UDP, no por WSS: **no reproducen H1**. Para eso hay que usar `Run Bots (Relay)`.
- Para probar 4 jugadores alcanza con 3 bots. Para 8 habría que subir `BotCount` y `MaxPlayersCoop` en una rama de prueba.

**Plan sugerido (≈1 h en la PC1, con la 3080):**

| # | Prueba | Cómo | Qué anotar |
|---|---|---|---|
| 1 | Volumen base | `Run Bots World (local)` + Network Stats Monitor (o `NetworkManager.NetworkMetrics`) en el anfitrión | KB/s enviados y recibidos por el anfitrión con 3 bots. Comparar con la tabla de §1.3 |
| 2 | Tirones por TCP (H1) | `Run Bots (Relay)` y después 2 PCs reales por Relay con `clumsy` (1 % de pérdida, 30 ms de jitter) en el cliente | Saltos visibles del avatar remoto y de las cajas; log `[Net]` |
| 3 | Dibujo (H2, H9) | `Run Bots Draw (local)` + vos dibujando en el mismo atril; Profiler en el anfitrión | `Debug.Log` por segundo, GC Alloc por cuadro, ms de `NetCanvasSync.Tick` |
| 4 | Cuerpos en el cliente (H4) | Entrar como cliente (editor o build) a un anfitrión y quedarse quieto; Profiler | `Physics.Simulate` y `FixedUpdate` de `NetBody` |
| 5 | Entrada (H6) | Dibujar 10 lienzos en el anfitrión y después `Run Bots (churn local)` | Pico del anfitrión al entrar cada bot; en un cliente con gráficos, el cuadro de `OnFull` |
| 6 | Avatares (H5) | Quest + PC con un bot o un segundo jugador a 5 m y a 40 m; Profiler en el Quest | ms de `NetPlayer`/skinning/sombras por remoto |
| 7 | WebGL (§5) | WebGL de desarrollo + anfitrión PC del **mismo commit**, con 10+ lienzos ya dibujados | Consola F12 («Receive queue is full», excepciones) y la línea `[Net] desconexión …` |

---

## 8. Top 10 (orden sugerido de ataque)

| # | Cambio | Hallazgo | Esfuerzo | Ganancia |
|---|---|---|---|---|
| 1 | Sacar los `Debug.Log` de `NetCanvasSync` y reutilizar sus listas y búferes (y los de `NetReactiveSync`/`NetEffectsSync`) | H2 | Chico | Tirones de CPU/GC al dibujar con otros |
| 2 | `NetBody` Follower: dejar de mover lo que ya llegó (y un solo bucle en `NetWorld`) | H4 | Chico | ms fijos en cada cliente, sobre todo Quest y WebGL |
| 3 | DTLS (UDP) para salas sin WebGL; WSS solo si hay navegador | H1 | Medio (verificar Relay) | **Los tirones ocasionales** por pérdidas de wifi |
| 4 | Avatar: no mandar las esferas en VR, cabeza a 20 Hz y cuantizada en un `NetHeadPose`, `NetworkTransform` a media precisión | H3 | Chico | −35–45 % del tráfico por avatar |
| 5 | LOD de remotos: sin sombra y sin `updateWhenOffscreen` a media distancia; sin IK ni dedos lejos o fuera de vista | H5 | Medio | Escala de CPU/GPU con 4–8 jugadores |
| 6 | Entrada: cachear `PlayerAvatar` y precargar manos y gusano; repintar los lienzos de `OnFull` de a 1–2 por cuadro | H6 | Medio | Pico al entrar alguien (en todos) |
| 7 | Búfer de interpolación (~100 ms) para cabeza, manos, cuerpo, gusano y cuerpos | H7 | Medio | Remotos parejos con jitter |
| 8 | Pasto en llamas por delta; progreso de los reactivos con umbral y a 1–2 Hz | H8 | Chico | Tráfico en momentos caóticos |
| 9 | Pintar lo remoto con un `BeginDraw` por mensaje | H9 | Chico | GPU del Quest con varios dibujando |
| 10 | Tope y prioridad por distancia en `sw.snap` (+ interés por cliente) y estado de lienzos escalonado al entrar | H10, H6 | Medio | Necesario antes de subir el tope a 8 |

**Antes de subir `MaxPlayersCoop` a 8:** como mínimo 1, 3, 4, 5 y 10.
