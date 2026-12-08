# Tanda 13 — `multiplayer4` (PC2): portales, Brushbuddy, cuerpo VR y contacto en red

Sale de la prueba de Tamara del 8/12 (`Docs/handoff_pc1/REPARTO_PRUEBA_2026-12-08.md`, PC2 puntos 3 y 4).

**Estado:**
- **Base:** `e55afe19` (origin/pc2) **+ manos13 + portales-objetos**, que se instalan antes. Esta tanda parte de sus versiones de `NetPlayer.cs`
  (manos13) y `Portal.cs` (portales-objetos) y usa su `LocalBodyPose.cs` (manos13) y su `Portal.BodyTraveled` (portales-objetos).
- Compila fuera de Unity sobre esa base: Runtime, Editor y Tests.EditMode OK. Para repetirlo: `node Logs/tanda/compilar_multiplayer4.mjs <dir>`
  (la base está copiada en `Logs/tanda/multiplayer4-base/`).
- **Instalación:** copiar los 22 `.cs` de `Logs/tanda/multiplayer4/` sobre `Assets/_Project/` (misma ruta), **después** de manos13 y
  portales-objetos. `Logs/tanda/multiplayer4.patch` es el mismo cambio para revisar (diff sobre la base, sin diferencias de fin de línea):
  22 archivos, +1306 −37.
- No se corrió nada en Unity: ni tests, ni Play, ni build. No hay nada commiteado.
- Los `.cs` nuevos no traen `.meta`: los crea Unity al importar. Commitealos junto con los `.cs`.
- No toqué `PlayerInputReader`, `MainMenu*`, `GraphicsQuality*`, escenas, prefabs ni assets.

## Qué hace

### 1. Portales para todos

**Ya andaba (de antes):**
- El anfitrión abre y cierra los portales y les manda el estado a los clientes (`pt.state`), también a los que entran tarde.
- El cruce de un cliente lo valida el anfitrión (`pt.cross` → `pt.tp`).

**Nuevo:**
- **Apertura desde un cliente.** Antes, cuando un cliente marcaba un código en los anillos, no pasaba nada (`RequestRoute` devolvía false). Ahora le pide la ruta al anfitrión (`pt.open`).
  - El anfitrión la abre si el portal de origen está libre (dormido o enfriándose) y el cliente está a 8 m o menos.
  - El nuevo canal `PortalOpen` limita los pedidos a 2 por segundo.
  - Si el anfitrión rechaza, no hay aviso: los anillos vuelven solos a los 20 s, como siempre.
- **Destino en los clientes.** `Portal.NetApply` ahora dispara `RouteOpened` cuando un portal pasa a Abierto como origen, igual que en el anfitrión. Así, en todas las máquinas:
  - los anillos del destino muestran el código del origen;
  - el tinte del disco es el del otro extremo.

  Antes, en los clientes, el destino abría sin el código del origen en sus anillos y sin cambiar de color.
- **Anillos del origen.** Ahora también muestran el código marcado, así los demás jugadores ven a qué destino se abrió. En la máquina de quien marcó ya estaban así.
- **Objetos que viajan por portales** (portales-objetos): el anfitrión, al dispararse `Portal.BodyTraveled`, manda la pose nueva del objeto
  a los clientes por un mensaje confiable (`sw.jump`) y la ponen de golpe, sin interpolar.
  - Los paquetes de pose viejos (de antes del salto) que lleguen tarde se ignoran 0,4 s, así no lo devuelven al portal de origen.
  - Además, cualquier cambio de más de 6 m entre dos paquetes se aplica de golpe: un objeto ya no cruza el mapa deslizándose.
- **Cruce sin deslizarse.** Si la raíz del jugador salta más de 3 m en un cuadro (portal, reaparición, duelo), el dueño lo manda como teletransporte (`NetworkTransform.Teleport`). Antes, los demás veían el avatar cruzar el mapa deslizándose durante la interpolación.

**Lo que no cubre:**
- Marcar el portal dibujando en la **placa** desde un cliente sigue sin abrir: la placa se evalúa solo en el anfitrión y el sello del cliente no llega como sello armado. Los anillos sí andan.
- Mientras un jugador gira los anillos, los demás no los ven girar. Los ven saltar al código cuando se abre la ruta.
- **Follaje (follaje-reacciona):** el raleo de las copas por viento sigue viéndose solo en el anfitrión. No lo sincronicé: esa tanda no está
  instalada y haría falta mandar el raleo de cada copa (un canal más en `NetReactiveSync`). El fuego y el agua sí los ven todos.

### 2. Brushbuddy: el de cada jugador lo ven todos
- **Qué manda el dueño.** Manda su gusano a 10 Hz en `NetPlayer.buddyPose` (`NetBuddyPose`, 26 bytes):
  - posición y giro;
  - estado del cerebro (quieto, sigue, huye, en el aire, se sacude);
  - rapidez, cuánto lleva quieto su jugador y si lo mira;
  - dos contadores: festejos (sello bien lanzado) y sustos (hechizo cerca).

  Sin gusano (otra escena, o `libre.brushbuddy.on = 0`) no se manda nada y los demás no ven copia.
- **La copia que ven los demás.** Es `BrushbuddyPuppet`, que arma `BrushbuddySpawner.SpawnPuppet()`: el mismo modelo con el mismo `BrushbuddyRig`, pero sin cerebro, física ni colisión.
  - Sigue la pose interpolada.
  - El rig lo anima igual que al local, mirando a SU jugador: gatea, se para a mirarlo, mueve la cola si lo mira, se sacude mojado, patalea en el aire.
  - Cada festejo o susto del dueño se repite en la copia.
- **Para que el rig sirva para las dos versiones:**
  - `BrushbuddyRig` ahora lee `IBuddyMotion`, que implementan `Brushbuddy` y `BrushbuddyPuppet`.
  - El gusano local no cambia de comportamiento: solo suma `DistanceToPlayer` y los dos contadores.
- **Sombrerito: coordinado con modelos-2.** No agrega nada a la red: el color de la ropa sale del aspecto del vestidor, que ya viaja (`avatarLook`).
  - **Contrato que les propuse:** el sombrero se cuelga escuchando `BrushbuddySpawner.Spawned(raíz, esCopia)` y su componente implementa `IBuddyLook.ApplyLook(int[] look)`.
  - En el gusano local, modelos-2 aplica `AvatarAppearance.LocalLook()`.
  - En la copia, `NetPlayer` llama `ApplyLook` con el aspecto del dueño, al armarla y cada vez que el dueño cambia de ropa.
  - Ningún lado necesita al otro para compilar.
  - **modelos-2 lo aceptó** (`BrushbuddyHat`, su tanda brushbuddy-sombrero, se instala después de esta). Su línea en `PlayerAvatar.cs`
    (`ModelAsset`) choca con manos13: les avisé que la pongan sobre el archivo de manos13.

### 3. Cuerpo VR remoto completo
- **Giro del cuerpo.** El modelo remoto cuelga de un pivote (`CuerpoRemoto`) que gira en Y hacia donde mira el cuerpo.
  - **Sin pose de cuerpo:** la cabeza gira libre hasta 50° y el cuerpo la va siguiendo, despacio parado y rápido al caminar (`RemoteGaitMath.FollowYaw`).
  - **Antes,** en VR, el cuerpo quedaba fijo al frente de la raíz y la cabeza podía girar 180° sobre el cuello.
  - **En PC** no cambia nada (la cabeza mira al frente de la raíz).
- **Pecho.** Hace el 35 % del giro y del cabeceo de la cabeza respecto del cuerpo; el cuello hace el resto.
- **Cadera, columna y pecho (contrato con vr-manos, `LocalBodyPose.cs` de manos13).** `PlayerAvatar` escribe `LocalBodyPose.Current` al final de
  cada cuadro, en PC y en VR: posición de la cadera y giros de los huesos `Pelvis`, `Spine` y `Chest`, en el marco de la raíz con solo su giro en Y.
  - `NetPlayer` lo manda a 20 Hz con las manos (`NetBodyPose`, 31 bytes).
  - En el remoto se suaviza y se aplica tal cual: cadera en `raíz + giro · PelvisLocal` y cada hueso con `rotation = giro · rot`, empezando por la
    cadera (mismo modelo y escala). El pivote de las piernas gira con la cadera respecto de su reposo. Brazos y hombros cuelgan del pecho, así
    que arrancan desde más arriba igual que en lo local.
  - Mientras `Valid` sea false (sin cuerpo armado), se usa lo derivado de arriba.
- **El pivote del cuerpo lo arma `NetPlayer`**, no `PlayerAvatar` (que es de manos13): `CreateRemote` recibe el pivote como padre y
  `RemoteAvatarPose.Bind(bones, parent)` sigue con dos argumentos.
- **Manos y cabeza:** ya viajaban (manitos de VR con muñeca, giro y dedos a 20 Hz, y la cabeza), así que no cambian.

### 4. Contacto entre jugadores (autoridad clara, sin golpes duplicados)
- **El anfitrión decide cada golpe una sola vez** (`NetContact`). La víctima aplica el efecto en su propio cuerpo, porque cada uno manda sobre el suyo:
  - **empuje:** cambio de velocidad en su Rigidbody, salvo que esté sostenido;
  - **daño:** en Libre, con sus propias reglas (respeta «sin daño»);
  - **vibración:** en VR.
- **Manotazos (solo VR).**
  - **Quién lo detecta:** el atacante, porque sus manos son exactas en su máquina. Cuenta cuando una mano de VR a ≥ 2,2 m/s entra al cuerpo de otro jugador (una cápsula alrededor de su raíz).
  - **Qué valida el anfitrión:**
    - raíces a ≤ 2,6 m;
    - mano a ≤ 0,7 m del cuerpo en su copia;
    - velocidad ≤ 14 m/s;
    - enfriamiento de 0,45 s por par atacante-víctima;
    - tope de frecuencia por cliente: canal `Contact`, 8 por segundo.
  - **Efecto:** empuje de hasta 3,2 m/s hacia donde iba la mano, y en Libre hasta 6 de daño (un manotazo flojo empuja pero no lastima).
  - **En PC no hay manotazo:** haría falta un botón, y `PlayerInputReader` es de Damián. En PC se golpea tirando objetos. **Pregunta para Tamara:** ¿quiere manotazo en PC? Se lo pediríamos a Damián.
- **Objetos tirados.**
  - **Quién lo detecta:** el anfitrión, que simula lo suelto, con una cápsula trigger en cada avatar remoto (`NetPlayerContact`). Va en la capa Ignore Raycast, así no corta los rayos de agarrar ni de apuntar.
  - **Qué cuenta:** un cuerpo no cinemático a ≥ 2 m/s.
  - **Qué no cuenta:**
    - lo que sostiene la víctima;
    - lo que la víctima soltó hace menos de 0,6 s (su propio tiro);
    - el gusano;
    - el mismo objeto contra el mismo jugador antes de 0,45 s.
  - **Efecto:** empuje proporcional al impulso, de hasta 4,5 m/s. En Libre, la víctima calcula el daño con su `ImpactDamage` (`ApplyRemoteHit`, las mismas reglas de «algo que vuela me pegó»).
- **Sin duplicados en los clientes.** `ImpactDamage` ignora los choques locales contra cuerpos compartidos, porque esos los decide el anfitrión. Caer encima de uno (contacto bajo los pies) sí sigue doliendo, como caer al piso.
- **El anfitrión como víctima:** él simula los objetos, así que se lastima con sus choques reales, como siempre.
- **Duelo.** El daño entre jugadores lo pone el anfitrión en la vida del duelo (`DuelImpactDamage`), solo durante la ronda y solo a los duelistas. A la víctima le llega solo el empuje.
  - Antes, en el anfitrión, el avatar del rival no tenía colisión y los objetos tirados no le hacían daño.
- La cápsula del anfitrión es **trigger**: los objetos atraviesan el avatar remoto en la copia del anfitrión, no rebotan en él. En la máquina de la víctima el objeto choca con su cuerpo real (como antes).

## Archivos

| Archivo | Qué |
|---|---|
| `Net/NetPlayer.cs` (sobre el de manos13) | `bodyPose`, `buddyPose`, teletransporte, pivote del cuerpo, copia del gusano, cápsula de contacto en el anfitrión |
| `Net/NetBodyPose.cs`, `Net/NetBuddyPose.cs` (nuevos) | Estructuras de red |
| `Net/NetPlayerContact.cs` (nuevo) | Cápsula trigger del anfitrión en cada avatar remoto |
| `Net/World/NetContact.cs`, `Net/World/PlayerContactMath.cs` (nuevos) | Contacto: autoridad, mensajes `pc.hit` y `pc.apply`, cálculo puro |
| `Net/World/NetWorld.cs` | `pt.open`, `sw.jump` (objetos por portales), saltos sin interpolar, crea `NetContact`, `IsClientSharedBody`, quién soltó por última vez |
| `Net/World/NetBody.cs` | `LastHolder`, `ReleasedAt` y `JumpGuardUntil` |
| `Net/World/NetRateLimiter.cs` | Canales `Contact` y `PortalOpen`; la clave pasa a cliente×16 (con 9 canales, ×8 pisaba al cliente siguiente) |
| `Combat/ImpactDamage.cs` | Ignora los golpes de cuerpos compartidos en clientes; `ApplyRemoteHit` |
| `World/Portal.cs` (sobre el de portales-objetos), `World/PortalDials.cs` | Apertura desde clientes, `RouteOpened` en clientes, anillos del origen |
| `World/Companion/Brushbuddy*.cs`, `IBuddyMotion.cs`, `BrushbuddyPuppet.cs` (nuevos) | Copia de red del gusano y contrato del sombrero |
| `Player/RemoteAvatarPose.cs`, `RemoteGaitMath.cs` | Giro del cuerpo y del pecho, pose de cadera, columna y pecho |
| `Tests/EditMode/PlayerContactMathTests.cs`, `NetPosesTests.cs`, `RemoteBodyYawTests.cs` (nuevos) | 14 tests |

## Para la PC1

1. **Instalar e importar:** con manos13 y portales-objetos ya instalados, copiar `Logs/tanda/multiplayer4/` sobre `Assets/_Project/` y abrir
   Unity, que crea los `.meta`. La compilación tiene que salir limpia.
2. **Tests EditMode:** todos verdes, incluidos `PlayerContactMathTests`, `NetPosesTests` y `RemoteBodyYawTests`.
3. **Build:** no hace falta `MapBuilder`. Builds del mismo commit para las dos máquinas: PC + PC (o PC + Quest) para lo general, y Quest + Quest o Quest + PC para el cuerpo y los manotazos.

## Chequeos con dos equipos (A = anfitrión, B = cliente)

**Portales**
1. B marca en los anillos de un portal el código de otro.
   - Se abre en las dos máquinas.
   - Los anillos del origen muestran el código marcado y los del destino el del origen.
   - Los dos discos toman el color del otro extremo.
   - Log de A: `apertura pedida por 1 autorizada`.
2. Lo mismo desde A: B ve abrirse los dos portales con el código y el color correctos (antes el destino no cambiaba en B).
3. B cruza: A lo ve desaparecer en el origen y aparecer en el destino **sin deslizarse** por el mapa. Lo mismo al revés.
4. B, lejos (a más de 8 m), no puede abrir el portal girando los anillos de otro. Para probarlo, que se acerque y se aleje durante el giro.
5. Entrar tarde: con un portal abierto, B se une. Lo ve abierto, con el código en los anillos.
5b. A tira una caja por un portal abierto: en B aparece del otro lado al instante, sin deslizarse ni volver al origen. Lo mismo si la tira B
    (el viaje lo decide el anfitrión cuando la caja ya está suelta).

**Brushbuddy** (en la pradera)
6. Cada uno ve el gusano del otro siguiendo a SU jugador. Se para a mirarlo, gatea al seguirlo y mueve la cola cuando su jugador lo mira de cerca.
7. Fuego cerca del gusano de B: en A, el de B huye temblando. Viento: patalea en el aire. Agua: se sacude.
8. B lanza bien un sello: en A, el gusano de B festeja con dos saltitos. Un hechizo cerca del gusano de B: en A se asusta.
9. B sale de la sala o vuelve al menú: en A desaparece su gusano (sin errores en la consola).
10. Sombrerito (cuando modelos-2 lo suba): el gusano de B, visto en A, lleva el sombrero con el color de la ropa de B. Si B se cambia en el vestidor, cambia en A.

**Cuerpo VR remoto** (B con Quest)
11. B gira la cabeza sin moverse: en A, la cabeza gira y el cuerpo acompaña después de unos 50°. Nunca queda la cabeza al revés.
12. B camina mirando a un costado: el cuerpo se alinea rápido con la cabeza. B mira hacia abajo: el pecho se inclina un poco.
13. Las manos y los dedos de B se ven como antes (no se rompió lo de multiplayer3).
14. Con manos13 instalado: B camina frente a A y la cadera de B gira con el paso como en su espejo. B se agacha o se inclina y en A el cuerpo
    hace lo mismo. También con B en PC.

**Contacto** (Libre, con «sin daño» apagado)
15. B (Quest) le da un manotazo rápido a A: A recibe un empujón hacia donde iba la mano y pierde un poco de vida. Un toque lento no hace nada.
    - Log de A: `manotazo de 1 a 0`.
16. Al revés (A con Quest le pega a B): el empujón y el daño se ven en B. Probalo con B en PC.
17. Manotazo con «sin daño» encendido en la víctima: empuja pero no lastima.
18. A le tira una caja fuerte a B: B sale empujado y pierde vida una sola vez (no dos). Una caja que B tira hacia adelante no lo golpea a él mismo.
19. B le tira una caja a A: A recibe el golpe con sus reglas de siempre.
20. B cae encima de una caja compartida desde alto: se lastima como si cayera al piso.
21. Duelo: un manotazo o un objeto entre duelistas baja la vida del duelo solo durante la ronda. Los espectadores no reciben daño.
22. Agarrar con el puntero un objeto que está detrás del avatar de B, desde A: la cápsula de contacto no lo impide (va en Ignore Raycast).
    - Si lo impide, la capa colisiona distinto en este proyecto: avisame.

## Commit sugerido (coordinador)

Pathspec: los 22 archivos de `Logs/tanda/multiplayer4/` (en `Assets/_Project/`), más los `.meta` de los 10 `.cs` nuevos (7 de código y 3 tests).
Va después de los commits de manos13 y portales-objetos.

```
Multijugador 4: portales, Brushbuddy, cuerpo VR y contacto en red

- Portales: un cliente abre rutas con los anillos (lo valida el anfitrión), RouteOpened también en clientes, cruce sin deslizarse y objetos que viajan sin interpolar.
- Brushbuddy: cada jugador manda su gusano y los demás ven una copia animada con el mismo rig; contrato IBuddyLook para el sombrero.
- Cuerpo remoto: el cuerpo sigue a la cabeza con un giro máximo y el pecho acompaña; cadera, columna y pecho de LocalBodyPose (manos13) a 20 Hz.
- Contacto: manotazos de VR y objetos tirados; el anfitrión decide cada golpe y la víctima lo aplica (empuje y daño, o vida del duelo).

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

**Docs, cuando se commitee:**
- `CHANGELOG`: lo de arriba.
- `KNOWN_ISSUES`:
  - la placa del portal desde un cliente no abre;
  - los anillos no se ven girar en vivo;
  - no hay manotazo en PC;
  - el raleo de copas por viento solo en el anfitrión.
- `GAME_DESIGN`, sección Multijugador: pegarse con las manos en VR y tirarse objetos afecta al otro.
