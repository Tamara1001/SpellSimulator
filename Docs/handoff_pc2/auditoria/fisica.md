# Auditoría de física — SpellSimulator (2026-12-08, PC2, solo lectura)

Alcance: `ProjectSettings` de física y tiempo, la escena `Pradera.unity` (conteo por texto del YAML), el código de `Assets/_Project/Scripts` que corre en FixedUpdate o en callbacks de colisión, los hechizos que generan cuerpos y la red (`Net/World`). No se abrió Unity ni se midió nada: todo lo que sigue sale de leer el código y los assets. Los números de costo son estimaciones y hay que confirmarlos en la PC1.

Este informe no cambia nada. Cada hallazgo propone un cambio, que necesita aprobación y pasar por el harness.

## Resumen

La base está bien cuidada: no hay `OverlapSphere` ni `RaycastAll` con allocations, hay 39 queries `NonAlloc`, buffers estáticos, `PhysicsProbe` para medir cortes, `DebrisPool` con tope de 128 en PC y 64 en VR, y en red el anfitrión es el que manda. **Los tirones probables no vienen del código de cuadro a cuadro. Vienen de tres picos puntuales** y de **una configuración que los agranda**:

1. **Cocinar un MeshCollider no convexo en el mismo cuadro**, al romper (`Breakable.Cut`).
2. **Ráfagas de spawn en un solo cuadro**: `Shatter` de 64 cubos, `CrystalShards` con 40 ParticleSystem nuevos y réplicas de rocas en los clientes.
3. **`Maximum Allowed Timestep = 0,333`**: después de un pico, Unity corre hasta 16 pasos de física en el cuadro siguiente, y eso hace que el tirón dure más (espiral de muerte).

Con muchos jugadores, el costo que crece de forma lineal está en **`NetBody`**: en los clientes, todos los cuerpos llaman a `MovePosition` en cada paso aunque estén quietos. Le sigue el **`Gather` de `MagicField`**, con 256 hits, máscara `~0` y deduplicación cuadrática por campo activo.

## Datos de partida

**TimeManager**
- `Fixed Timestep` = 0,02, o sea 50 Hz.
- `Maximum Allowed Timestep` = 0,333. En WebGL se sobrescribe a 0,1 (`GraphicsQualityApplier.cs:103`).

**DynamicsManager**
- Solver: 6 iteraciones de posición y 1 de velocidad.
- `SleepThreshold` = 0,005, el valor por defecto.
- `AutoSyncTransforms` = 0 (bien) y `ReuseCollisionCallbacks` = 1 (bien).
- `ContactPairsMode` = 0, el valor por defecto.
- `QueriesHitTriggers` = 1.
- Broadphase SAP. Los mundos van de -250 a 250.
- `DefaultMaxAngularSpeed` = 50.
- **La matriz de colisión por capas está toda en 1**: todas las capas chocan con todas. Hay 10 capas en uso y ninguna dedicada a escombros o a lo estático.

**Pradera.unity** (componentes serializados; no cuenta lo que se agrega en runtime ni lo que vive dentro de los 7 prefabs)

| Componente | Cantidad |
|---|---|
| Rigidbody | 646. 239 dinámicos y 407 kinematic. 162 con Interpolate. 37 con CCD (18 ContinuousDynamic y 19 Speculative). 208 de menos de 0,3 kg |
| MeshCollider | 162. 133 convexos y **29 no convexos** |
| BoxCollider | 1520 |
| CapsuleCollider | 254 |
| Joints | 20 Hinge y 17 Configurable |
| Scripts | `Respawnable` 204, que es lo que replica `NetBody`. `ElementReactive` 438, `Movable` 101, `CollisionAudio` 80, `PhysicalCanvas` 51, `FracturedProp` 35, `WindCatcher` 29, `Breakable` 21, `SealTrigger` 18, `RuneJoin` 17, `FloatingNote` 12 |

---

## Hallazgos (de mayor a menor riesgo de tirón o lag)

### 1. Maximum Allowed Timestep de 0,333: la espiral de muerte agranda cualquier pico — ALTO

**Escenario.** Cualquier cuadro de más de 40 ms, por ejemplo un corte, un spawn, un GC o la carga de un asset. En ese cuadro, Unity recupera hasta 0,333 s de física, o sea **16 pasos de FixedUpdate**. Con 200 cuerpos despiertos, cada paso cuesta más y el cuadro siguiente también se pasa. En Quest, a 72 o 90 Hz con física a 50 Hz, ya hay cuadros que corren 0 pasos y otros que corren 2, aunque ningún cuadro se pase.

**Cambio.**
- Bajar `Maximum Allowed Timestep` a **0,1** en PC y VR, como ya se hace en WebGL. Pierde a lo sumo 5 pasos.
- Opcional: en Quest, poner `Fixed Timestep` = 1/72 o un divisor del refresco (1/45 con 90 Hz). Se hace con `Time.fixedDeltaTime` desde `GraphicsQualityApplier` cuando `IsVR`.

**Riesgo en la sensación.**
- Bajo. En un pico grande, el mundo «pierde» un poco de tiempo en vez de ponerse al día.
- Cambiar el timestep sí cambia el tuning: resortes de `Movable`, `FloatingNote`, aceleraciones de `MagicField` y la flotación. Esos usan `ForceMode.Acceleration` y dependen poco del paso, pero hay que verificarlo con el smoke.

**Cómo medir.**
- Profiler en la PC1, CPU: el contador de `FixedUpdate.PhysicsFixedUpdate` por cuadro, o sea cuántas llamadas a `Physics.Simulate` hay en el cuadro posterior a un corte.
- Comparar el tiempo de los 5 cuadros siguientes con 0,333 y con 0,1, durante un crush sobre una pared.

### 2. `Breakable.Cut` cocina el MeshCollider no convexo en el mismo cuadro — ALTO

**Evidencia.** `World/Breakable.cs:25` tiene `DeferColliderBake = false` por defecto. En la línea 106, `ApplyColliderMesh()` reasigna `sharedMesh` en el mismo cuadro. Además, cada corte asigna `vertices` y `GetTriangles` (líneas 83 y 90). El job de cocinado ya existe (líneas 120-134) pero está apagado. Hay 21 `Breakable` en el mapa. La cáscara de la torre ya es `visualOnly` y no cocina, pero las paredes y estructuras sí.

**Escenario.** Un crush o un impacto contra una pared grande, o 2 a 4 jugadores rompiendo la misma estructura: un pico por corte, que encima dispara el punto 1.

**Cambio.**
- `DeferColliderBake = true` por defecto en todas las plataformas. Durante 1 o 2 cuadros, el hueco todavía no deja pasar.
- Encolar cortes: como máximo un cocinado por cuadro, con un cooldown de unos 0,3 s por `Breakable`.

**Riesgo en la sensación.** Bajo. Durante unos 30 ms una piedra puede rebotar contra un hueco que ya se ve abierto.

**Cómo medir.** `PhysicsProbe` ya loguea `[Fisica] BreakableCut` y `ColliderAssign` (umbral de 2 ms) y hace un resumen al reiniciar. Correr el bloque de romper del smoke y comparar `MaxMs` con el flag apagado y prendido.

### 3. Ráfagas de spawn en un solo cuadro — ALTO o MEDIO

- **`Shatter` hasta n³ = 64 cubos** en un cuadro, con `AddExplosionForce` en cada uno (`Reactions/Shatter.cs:20,29-36`). En VR eso es el pool entero (64), así que **recicla piezas que todavía vuelan** y aparecen piezas teletransportadas. Además, 64 cubos dinámicos nuevos tocándose entre sí disparan los contact pairs en los pasos siguientes.
- **`CrystalShards.Burst`** crea un GameObject con un **ParticleSystem nuevo por cuerpo** cuando termina la cristalización (`World/CrystalShards.cs:12-35` y `Crystallized.cs:135`). Si un cast cristalizó 40 cuerpos con la misma duración, vencen todos en el mismo cuadro: 40 `AddComponent<ParticleSystem>` más GC.
- **`Crystallized.Begin`** asigna `new MaterialPropertyBlock` ×(1+n), arrays y `GetComponentsInChildren` por cuerpo (`Crystallized.cs:72-88`).
- **Réplicas de rocas en los clientes.** `NetSpawn.cs:121` hace `FindFirstObjectByType<SpellOutputController>()` por cada roca, y las líneas 123 y 128 construyen la malla. Con 4 jugadores tirando piedra, son N×3 construcciones en el mismo cuadro.

**Cambio.**
- `Shatter`: n ≤ 3 (27 piezas) en VR. Activar las piezas en 2 o 3 cuadros, por ejemplo 16 por cuadro.
- `CrystalShards`: **un solo ParticleSystem global con `Emit`**, como ya hacen `Puffs` y `LeafBurst`. Mientras tanto, desfasar el fin de cada cuerpo con un `+Random(0…1,5 s)`.
- `Crystallized`: un `MaterialPropertyBlock` estático y listas reutilizadas.
- `NetSpawn`: cachear el `SpellOutputController` (`NetCast` ya lo tiene) y procesar `CreateReplica` en una cola con presupuesto de ms por cuadro.

**Riesgo en la sensación.** Bajo. En VR una roca se rompe en 27 pedazos en vez de 64, y las esquirlas del cristal salen escalonadas.

**Cómo medir.**
- Profiler con el GC Alloc y la línea de tiempo del cuadro del break.
- Agregar al smoke un chequeo de estrés: cristalizar 40 cajas y esperar el fin. Que ningún cuadro pase de 33 ms. `PhysicsProbe` ya tiene `Kind.Shatter`.

### 4. `NetBody`: en los clientes, todos los cuerpos se mueven en cada paso aunque estén quietos — MEDIO-ALTO (con 2 a 4 jugadores)

**Evidencia.** `NetWorld.cs:253-266` agrega `NetBody` a cada `Respawnable` + Rigidbody, unos 204 en el mapa más lo que se crea en juego. En el cliente, `NetBody.cs:166-168` y `181-191` hacen `MovePosition` + `MoveRotation` en **cada** FixedUpdate de cada cuerpo en modo `Follower` con `hasTarget`, aunque ya haya llegado. Ese cuerpo kinematic nunca queda quieto para el broadphase. Además, son unos 200 FixedUpdate managed por cliente.

**Escenario.** Con el cliente en reposo, el costo fijo crece con la cantidad de cuerpos. No aumenta con los hechizos, pero es el piso de CPU de cada cliente. En Quest como cliente es lo que más pesa.

**Cambio.**
- En `MoveToward`, salir sin tocar el Rigidbody si la distancia al objetivo es menor que 1 mm² y el ángulo menor que 0,05°.
- Mejor todavía: apagar el componente con `enabled=false` hasta el próximo `SetTarget`, o moverlo todo a un único bucle en `NetWorld.FixedUpdate` sobre una lista de seguidores *activos*.

**Riesgo en la sensación.** Nulo. Lo quieto sigue quieto.

**Cómo medir.**
- Un anfitrión más un cliente o un bot (`NetBot`), con el Profiler en el cliente: `NetBody.FixedUpdate` y `Physics.Processing` / «Kinematic Body Update», antes y después.
- Physics Profiler: la cantidad de cuerpos kinematic activos.

### 5. `MagicField.Gather`: máscara `~0`, 256 hits y deduplicación cuadrática, por campo y por paso — MEDIO-ALTO (con muchos hechizos a la vez)

**Evidencia.** `Output/MagicField.cs:20,510-524`. Hace `OverlapSphereNonAlloc(..., ~0, Ignore)` sobre **todas** las capas, incluidos los 1520 BoxCollider y los MeshCollider estáticos. Después deduplica con un bucle lineal sobre lo ya visto, que es O(hits × únicos), y llama a `hits[i].bounds` por collider. Cada campo vivo hace un `Gather` por primitiva activa (jet, fan, vortex, hold, intake, orb y los signos) **en cada FixedUpdate**. Por cada cuerpo también llama a `IsPlayerBody` → `GetComponent<PlayerMovement>` (línea 248) y, con viento, a `TryGetComponent<Collider>` + `TryGetComponent<ElementReactive>` (líneas 559 y 568). No asigna memoria, pero es trabajo repetido.

Lo mismo pasa con `MagicWorld.Gather`, que usa `~0` con triggers incluidos (`Reactions/MagicWorld.cs:226`), aunque corre a 15 Hz. También con `Campfire` (`OverlapCapsule ~0` en cada paso más `GetComponentInParent<ElementReactive>` por collider, `Campfire.cs`) y con `SoftGround` (líneas 430 y 526).

**Escenario.** 4 jugadores con hechizos de 6 s de cuerpo cerca de la torre, el Archivo o un montón de escombros:
- unos 4 a 8 campos × 2 o 3 primitivas × 50 Hz ≈ 400 a 1200 overlaps por segundo;
- cada uno puede llenar los 256 lugares con colliders estáticos.

Problema extra de correctitud: **si el buffer se llena con colliders estáticos, quedan cuerpos dinámicos afuera sin aviso**, y el hechizo «no mueve» cosas que están dentro de su radio.

**Cambio.**
- Una capa **`Static`/`Environment`** para el terreno y la arquitectura, que el `MapBuilder` asigne al generar. Las queries de hechizos usan una máscara sin esa capa. Si no se quiere una capa nueva, otra opción es una capa `Dynamic` para todo lo que tiene Rigidbody no kinematic.
- Un `Gather` por campo y paso, cacheado en un campo, que reutilicen todas las primitivas del mismo campo.
- Deduplicar con un `HashSet<Rigidbody>` preasignado o con un sello por cuadro.
- Cachear por cuerpo (en un diccionario o en el propio `ElementReactive`) el «es jugador», el collider y el perfil.
- Bajar `MaxHits` a 128 cuando la máscara ya no traiga lo estático.

**Riesgo en la sensación.** Bajo, siempre que la máscara no deje afuera algo que hoy se mueve: lienzos en la capa `Canvas` y herramientas en `Interactable`. **Ojo:** el viento y el crush también miran lo estático (`MeshBreaker`, `SoftGround`) por otros caminos, y esos no se tocan.

**Cómo medir.**
- Profiler en Deep Profile o con un marcador `ProfilerMarker` en `MagicField.FixedUpdate`.
- Un escenario del smoke con 4 sellos de viento simultáneos junto a la torre: el tiempo de `MagicField.FixedUpdate` y cuántas veces `count == MaxHits`. Conviene agregar un contador de saturación para verlo.

### 6. Placas de cristal sin tope y Material nuevo por cast — MEDIO

**Evidencia.** `Output/Bodies/CrystalSpell.cs:59-66,100-110`. Cada cast crea un GameObject con un MeshCollider convexo estático y uno o dos `new Material`, y vive de 8 a 25 s. No hay tope global. Los colliders estáticos convexos chicos son baratos para la física. El costo real está en la **inserción y el cocinado en runtime**, en el GC y en las variantes de material, que le interesan a la auditoría de render.

**Escenario.** 4 jugadores tirando cristal sin parar: de 16 a 50 placas vivas.

**Cambio.** Una lista global con tope de 12 en PC y 6 en VR, que saque la más vieja con el mismo encogido. Un Material compartido y la animación por `MaterialPropertyBlock`.

**Riesgo en la sensación.** Bajo. Solo se nota si alguien hace spam de cristal.

**Cómo medir.** El Physics Profiler (Static Colliders) y el GC Alloc por cast en el Profiler.

### 7. Escombros y piezas que no se retiran, y topes que no se suman entre sí — MEDIO

Cada spawner tiene su propio tope y ninguno conoce a los demás:

| Spawner | Tope |
|---|---|
| `DebrisPool` | 128 / 64 |
| `FracturedProp` | Capacity/2: 64 / 32 |
| Rocas | 10 |
| `EarthShapes` | 48 temporales + 24 permanentes |
| `GroundMarks` | 30 estacas |
| `Crystallized` | 40 |
| Cristal | Sin tope |

Peor caso en PC: **unos 200 dinámicos y entre 300 y 400 colliders extra activos**. En VR, unos 120 dinámicos. Además:

- Las piezas congeladas de **`FracturedProp` quedan kinematic y con collider para siempre**, hasta el `WorldReset` (`FracturedProp.cs:196-202`). No tienen fade y se acumulan en una sesión larga.
- `FracturedProp.CopyLook()` hace `Get`/`SetPropertyBlock` de todas las piezas **en cada cuadro** mientras el prop está «swapped» (línea 260).
- `EarthShapes` aplica el tope al insertar. Las piezas expulsadas siguen con collider 2 s mientras se encogen (líneas 226-230), así que con varios jugadores el tope se pasa en unas 25 piezas.
- En `DebrisPool`, la pieza quieta pasa a kinematic, pero conserva el BoxCollider hasta el final de sus 12 s.

**Cambio.**
- Un **presupuesto global de cuerpos de hechizo y escombros**: un contador compartido que consulten `DebrisPool`, `FracturedProp`, `EarthShapes`, rocas y cristal. Por ejemplo, 160 en PC y 80 en VR. Al pasarse, el que pide recicla lo más viejo.
- Las piezas congeladas de `FracturedProp` pasan al fade de `DebrisPool` después de unos 20 s.
- `CopyLook` solo cuando cambia el `BurnProgress`.
- `EarthShapes`: apagar el collider apenas empieza el encogido.

**Riesgo en la sensación.** Medio. Los escombros duran menos en el suelo cuando hay mucha destrucción. Los permanentes de `EarthShapes`, los muros con Focus, son una decisión de diseño de Tamara.

**Cómo medir.**
- Physics Profiler (Active Dynamic / Kinematic Bodies, Contacts) durante 30 s de crush y tierra repetidos.
- Agregar al smoke un bloque de «estrés de escombros» que lance 20 crush con `HarnessSpellTest` y registre el máximo de cuerpos activos y el peor cuadro.

### 8. La matriz de colisión está toda en 1 y no hay capa de escombros — MEDIO

**Escenario.** 128 cubos de `DebrisPool` más 64 de `FracturedProp` amontonados: casi todos los pares son escombro contra escombro. Además, los escombros chocan con lienzos (`Canvas`), con herramientas (`Interactable`) y con todo lo demás. Mientras vuelan, también los «ven» todas las queries de `~0`.

**Cambio.**
- Una capa **`Debris`**. Las colisiones Debris↔Debris se pueden apagar, porque las piezas siguen chocando con el piso y las paredes, o dejarse prendidas solo en PC. Debris↔Canvas/Interactable/Player se apagan para que el jugador no se trabe con las piezas.
- Excluir `Debris` de las queries de agarre y de los hechizos de daño.
- Revisar si `LocalAvatar` y `FirstPersonArms` tienen colliders. Si los tienen, apagar sus pares con todo salvo con lo que haga falta.

**Riesgo en la sensación.** Medio y visible: las pilas de escombros se atraviesan si se apaga Debris↔Debris. Un término medio es dejarlo prendido y apagar solo Debris↔Canvas/Player/Interactable.

**Cómo medir.** El Physics Profiler (Contacts, Narrowphase) con un montón de escombros, antes y después.

### 9. Cuerpos que nunca duermen — MEDIO-BAJO

- **`WindCatcher` ×29**, del jardín de viento: con el jugador a menos de **35 m** (`wakeDistance`), la brisa de 2,2 m/s empuja cada vela en cada paso y llama a `WakeUp()` (`WindCatcher.cs:58-89`). Los 29 cuerpos, más sus joints, quedan siempre despiertos. **En red**, además, generan poses constantes: unos 29 × 384 B/s ≈ 11 KB/s por cliente, solo por la brisa. El `viewer` es la `Camera.main` del anfitrión, así que en red la distancia mide solo al anfitrión.
- **`FloatingNote` ×12**: un resorte en cada paso (`FloatingNote.cs`). No duermen nunca. Son 12 y es poco.
- **`PinnedBody`** mueve un kinematic por `transform.SetPositionAndRotation` en `Update` (`PinnedBody.cs:67-75`). Eso es un teletransporte en cada cuadro, sincronizado en el próximo `Simulate`, sin interpolación y empujando con masa infinita a lo que tenga al lado. Conviene `rb.MovePosition`/`MoveRotation` en FixedUpdate. El cambio es chico; los que se fijan vienen de `StartsFloating`, del agarre y de `NetWorld`.
- **`NetBody` en el cliente**: ver el punto 4.

**Cambio.**
- `wakeDistance` de 35 m a unos 15 m. Brisa solo cerca, y en red medida al jugador más cercano o desde el anfitrión con la lista de jugadores.
- Exponer en `NetWorld` una «tasa baja» para cuerpos que solo se mueven por la brisa, o no replicar la brisa: que cada cliente la simule visualmente.

**Riesgo en la sensación.** Bajo. Desde lejos, el jardín se ve quieto.

**Cómo medir.** El Physics Profiler (Active Dynamic Bodies) parado en la torre y en el jardín. En red, los bytes por segundo de `sw.snap` en el Network Profiler de NGO.

### 10. SoftGround: el relleno vuelve a cocinar colliders durante segundos — MEDIO-BAJO

**Evidencia.** `Reactions/SoftGround.cs:587-612`. Cada 0,25 s, `Refresh` actualiza los 12 trozos finos activos: unos 2400 vértices, malla visual y de colisión. Los mete en `pendingBake`, que reasigna 2 MeshCollider no convexos de 800 triángulos por cuadro (líneas 401-413). Además, `pendingBake.Contains` + `RemoveAt(0)` son O(n), con n ≤ 12, y no pesan. `Refine` asigna unos 150 KB por trozo nuevo.

**Escenario.** Después de una pelea con muchos cráteres, cuando arranca la regeneración (120 s después): un costo sostenido de 1 a 3 ms por cuadro mientras se rellena.

**Cambio.**
- `MaxBakesPerFrame = 1` y `RegrowTick = 0,5`.
- Volver a cocinar solo los trozos cuyo desplazamiento máximo cambió más de unos 2 cm desde el último cocinado.
- Un pool de `Fine` para no asignar memoria en `Refine`.

**Riesgo en la sensación.** Muy bajo. El relleno es más escalonado en la colisión, no en lo visual.

**Cómo medir.** `PhysicsProbe` `ColliderAssign` ya mide esa reasignación. Mirar `Count` y `MaxMs` durante un relleno.

### 11. Allocations en red (GC) — MEDIO-BAJO

- `NetReactiveSync.SendObjects` hace `new List<int>(16)` y `Pack()` por objeto cada 0,25 s, y recorre los 438 `ElementReactive` aunque no estén sucios (`NetReactiveSync.cs:131,141-157`).
- `NetCast.Announce/OnPropose/OnEffect` asignan una lista y un `byte[]` por hechizo (líneas 165, 220-223 y 245).
- `NetWorld.ClientTargets()` asigna una lista por spawn o remove (líneas 853-858 y 876-889).
- `NetSpawn` usa `MemoryStream` + `BinaryWriter` por roca.
- `NetCanvasSync.Tick` recorre lienzos × trazos cada 50 ms (líneas 174-176 y 214-223).

**Cambio.** Listas como campos reutilizados (ya existe el patrón `scratch`), un flag de sucio en `ElementReactive` y llevar el total de puntos en `DrawingSession`.

**Riesgo en la sensación.** Nulo.

**Cómo medir.** Profiler con el GC Alloc por cuadro en el anfitrión, con 4 jugadores o bots lanzando.

### 12. Red: tasa y tamaño de las poses — BAJO-MEDIO (Relay con anfitrión casero)

Detalle del sistema actual:
- 16,7 Hz, solo los cuerpos con un cambio mayor a 3 mm o 0,25°, más un keyframe rotativo de 12 cuerpos cada 0,5 s.
- **23 B por pose** sin cuantizar (12 B de posición y 8 B de cuaternión), `UnreliableSequenced`, enviado a todos.
- **Hechizos:** el cliente propone y el anfitrión ejecuta. Los clientes solo reproducen lo visual: **no hay física duplicada ni divergencia**.
- `NetRateLimiter`: 5 casts por segundo con ráfaga de 8 por cliente.

Con 200 cuerpos en movimiento, por ejemplo en un derrumbe, son unos 77 KB/s por cliente y unos 230 KB/s de subida del anfitrión. En LAN está bien. En Relay con conexión doméstica puede saturar.

**Cambio.**
- Cuantizar la posición a 3 shorts relativos al mundo de ±250 m (unos 7,6 mm) y el cuaternión con *smallest-three* en 4 B: unos 13 B por pose, un 43 % menos.
- Interés por distancia: 8 Hz para los cuerpos a más de 20 m de todos los jugadores.

**Riesgo en la sensación.** Bajo. Con la cuantización, un cuerpo apoyado puede temblar unos milímetros si no se usa la zona muerta.

**Cómo medir.** El Network Profiler de NGO o el RuntimeNetStatsMonitor, con los bytes por segundo de `sw.snap` durante un derrumbe.

### 13. Corrección del cliente al soltar (fantasma de 0,35 s, luego Lerp o salto de 3 m) — BAJO

`NetBody.cs:22,176,184-188`: un objeto tirado fuerte por un cliente se ve con un tirón cuando vuelve a seguir al servidor. En modo `RemoteDriven` (`MoveToward(0.6)`), el anfitrión mueve un kinematic con `MovePosition` que empuja con masa infinita a los dinámicos con los que choca.

**Cambio.** Al volver a `Follower`, extrapolar con la velocidad que ya se manda en `SendRelease`. En `RemoteDriven`, limitar la velocidad del `MovePosition`.

**Riesgo en la sensación.** Bajo.

**Cómo medir.** A ojo en dos PC, con un video a 60 fps de un objeto tirado.

### 14. Callbacks de colisión — BAJO

- `SealTrigger` (18) tiene `OnCollisionStay` aunque esté en modo `Impact`. Unity genera mensajes de Stay por cada contacto en cada paso mientras está apoyado y **la mera existencia del método los activa**. `RuneJoin` (17) tiene lo mismo, y además hace `FindByBody` por contacto. Son 35 objetos y el costo es bajo, pero se arregla fácil: separar el modo Pressure en otro componente, o apagar el script cuando no está armado.
- `ImpactBreakable` hace `GetComponentInParent<PlayerMovement>` por choque y `GroundImpact` hace `GetComponentInParent<GroundSurface>`. Son puntuales y están bien.
- `SealTrigger` arma un `Debug.Log` con interpolación cuando `LogHits` está prendido. Verificar que esté apagado en el build.

### 15. Otros puntos revisados, sin riesgo relevante

- **Sin queries con allocations.** Ningún `Physics.OverlapX`/`RaycastAll`/`SphereCastAll` sin `NonAlloc` en runtime.
- **`Physics.SyncTransforms`** solo aparece en teletransportes puntuales: `Portal`, `PlayerSpawn`, `VrCanvasView`, `NetBot`, `NetDuel` y `TutorialCloth`. No hay ninguno por cuadro.
- **`WaterVolume`/`FloodZone`.** El FixedUpdate itera solo los cuerpos que entraron. `WaterVolume.BuoyancyOf` hace `GetComponent<ElementReactive>` por cuerpo sumergido y por paso (`WaterVolume.cs:209`). Se puede cachear al entrar, pero no asigna memoria. Deuda conocida: un collider por cuerpo (KI ya abierto).
- **`MagicWorld`** corre a 15 Hz en `Update`, un tick como máximo por cuadro: es la forma correcta de evitar la espiral. Hay un `GetComponent<Crystallized>` + `GetComponentInParent` + `GetComponent<ElementReactive>` por `Health` en cada tick (líneas 104 y 113): unos pocos `Health`, sin problema. `ElementReactive.Tick` llama a `RefreshLook()` (`Get`/`SetPropertyBlock`) en los **438 objetos en cada tick, aunque nada haya cambiado** (`ElementReactive.cs:108,155-174`). Es CPU de render, unos 6500 llamados por segundo, y se pasa a la auditoría de CPU: llamar solo si el estado cambió.
- **`Respawnable` ×204.** El chequeo de altura corre en cada paso (barato) y `IsLost` corre cada `CheckPeriod`. Está bien.
- **`KeepUpright`.** No hay instancias en la escena.
- **`OriginCollisionGuard`** corre a 4 Hz y **`HeldBodySafety`** se apaga sola. Las dos están bien.
- **`ExpiringBody`/`RockSpell`.** Destroy en vez de pool, pero con tope de 10 rocas. Las rocas usan `ContinuousDynamic` + Interpolate: con 10 es aceptable. En VR conviene `ContinuousSpeculative`.

---

## Cómo medir en la PC1 (receta común)

1. **Profiler de física**, con la escena `Pradera` en Play:
   - Physics Processing: Active Dynamic, Active Kinematic, Static Colliders, Contacts, Trigger Overlaps.
   - CPU: `FixedUpdate.PhysicsFixedUpdate` (las llamadas por cuadro muestran la espiral), `Physics.Simulate` y `Physics.Processing`, y GC Alloc.
2. **Sondas existentes**: `[Fisica]` de `PhysicsProbe` (BreakableCut, FracturedBreak, Shatter, BlockDig, ColliderAssign) y su resumen al reiniciar el mundo.
3. **`HarnessPlaySmoke`**: agregar un bloque de estrés (solo medición, sin asserts duros al principio):
   - 20 crush de tierra seguidos sobre una pared, 4 sellos de viento simultáneos junto a la torre y cristalizar 40 cajas hasta que venzan;
   - registrar el peor cuadro, el máximo de cuerpos dinámicos activos y cuántas veces `MagicField` llenó los 256 hits.
4. **Red**: anfitrión más 3 `NetBot` lanzando tierra. Network Profiler de NGO (`sw.snap`, `sw.spawn`, `sc.fx`) y Profiler en un cliente (`NetBody.FixedUpdate`).

---

## Top 10 (impacto sobre el riesgo de cambiar cómo se siente)

| # | Cambio | Ataca | Riesgo en la sensación |
|---|---|---|---|
| 1 | `Maximum Allowed Timestep` de 0,333 a **0,1** (ProjectSettings, lo hace Tamara o el MCP) | Que un pico se convierta en una cadena de picos | Bajo |
| 2 | `Breakable.DeferColliderBake = true` por defecto y un cocinado por cuadro | El pico al romper paredes | Bajo |
| 3 | `NetBody`: no mover al seguidor que ya llegó o apagarlo hasta el próximo `SetTarget` | El costo fijo de cada cliente | Nulo |
| 4 | `CrystalShards` con un ParticleSystem global y fin escalonado en `Crystallized` | El pico de 40 sistemas en un cuadro | Bajo |
| 5 | `Shatter` n ≤ 3 en VR y piezas activadas en 2 o 3 cuadros | El pico al romper y el pool lleno en VR | Bajo |
| 6 | `MagicField`: un `Gather` por campo y paso, una máscara sin lo estático, deduplicación con `HashSet` y caché de componentes | El costo por hechizo simultáneo y los cuerpos perdidos cuando el buffer se llena | Bajo |
| 7 | Un presupuesto global de cuerpos de hechizo y escombros (unos 160 en PC, 80 en VR), con fade de las piezas congeladas de `FracturedProp` | El lag con «cosas locas» y sesiones largas | Medio (los escombros duran menos) |
| 8 | Una capa `Debris` que no choque con Canvas, Interactable ni Player, y opcionalmente tampoco Debris↔Debris en VR | Los contact pairs con montones de escombros | Medio |
| 9 | Tope de 12/6 para las placas de cristal y Material compartido | El crecimiento sin tope y el GC | Bajo |
| 10 | `WindCatcher` con `wakeDistance` de unos 15 m y la brisa sin replicar | 29 cuerpos siempre despiertos y unos 11 KB/s por cliente | Bajo |

**Afuera del top 10, también vale la pena:**
- `PinnedBody` con `MovePosition` en FixedUpdate.
- SoftGround con 1 cocinado por cuadro y cocinar solo lo que cambió.
- Allocations de red reutilizadas.
- Cuantizar las poses.
- `RefreshLook` solo cuando cambia algo (auditoría de CPU).
