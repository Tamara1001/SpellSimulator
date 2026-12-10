---
tags: [doc, plan, trailer]
---
# Trailer regrabable — plan (aprobado por Tamara el 2026-12-09)

Objetivo: un trailer para YouTube que se vuelve a grabar solo con cada update. Las tomas son **datos** y un menú, **«SpellSimulator → Trailer → Grabar todo»**, corre cada toma en Play, la graba con Unity Recorder y deja los clips (más un borrador montado) en `Recordings/Trailer/<commit>/`. Tiene que mostrar gameplay de **PC**, **VR con joystick** y **VR con manos**, y una toma **aérea multijugador** con varios «jugadores» dibujando, lanzando y caminando.

## Base que ya existe

- **Modo espectador** (`Player/Spectator/SpectatorCamera`, F8): tomas de vuelo libre, tercera y primera persona, grupo, aérea y punto guardado, con transiciones suaves y director automático. API: `Enter()`, `SetShot(shot, owner, blend)`, `AddPointForTest(pose)`, `SetDirector(bool)`. Los jugadores los saca de `PlayerRegistry.Players` (los que no son `IsLocal`).
- **Cuerpo de jugador remoto:** `PlayerAvatar.CreateRemote(parent, out copyRoot, out RemoteAvatarPose pose)` (internal, mismo assembly). Devuelve `AvatarAppearance` (`ApplyLook(int[] look)`; ver `NetAvatarLook.Options` y `Pack`/`Unpack`).
- **Animación del cuerpo:** `RemoteAvatarPose.Tick(dt, headLocalRot, leftWristTarget, rightWristTarget, hideLeft, hideRight, BodyPose body, reachLeft, reachRight)`. El paso de caminar sale solo del movimiento del dueño (`RemoteGaitMath`). Las muñecas van en espacio local a la raíz, como en `NetPlayer.FollowNetwork`.
- **Dibujo:** `DrawingCanvas.DrawAt(uv, isNewStroke)` pinta en el acto y `canvas.Session.AddStroke(stroke)` es lo que lee el compilador. Las plantillas de glifos están en `SpellCaster.Glyphs.Get(id).TemplateStrokes`; ver `NetBot.AddTemplate` y `HarnessSeals.Draw`, con el anillo de `HarnessSeals.RingRadius = 0.42`, los signos a `SignRadius = 0.3` y la plantilla rotada en `angle - 270`. La punta de la pluma en el mundo es `canvas.UVToWorld(uv)`.
- **Lanzar:** `SpellCaster.Cast(canvas)` (todo pasa por ahí).
- **Rig de VR simulado:** `Editor/HarnessVrTower` (lo usa el smoke).

## Partes

1. **Grabador** (`Editor/Trailer/TrailerRecorder`): agrega el paquete `com.unity.recorder`, que es solo del Editor. Cada toma se graba con `RecorderController` + `MovieRecorderSettings` a 1920×1080 y 60 fps (opción 4K), con tiempo fijo (`FrameRate` capturado, sin perder cuadros). Menús «Grabar todo» y «Grabar toma…». Los resultados van a `Logs/trailer.txt`, con el estilo de los harness.
2. **Tomas como datos:** `Data/Trailer/shots.json` define por toma su id, duración, lugar y hora, sus actores (con look, posición de inicio y lista de acciones), la cámara (toma del espectador, recorrido entre poses o primera persona de un actor) y, si corresponde, un archivo de entrada grabada.
3. **Actores** (`Scripts/Trailer/TrailerActor`, runtime):
   - el cuerpo se arma con `CreateRemote` y un look propio;
   - se registran en `PlayerRegistry` como no locales, así que el espectador los sigue, los encuadra y el director los elige;
   - las acciones son `WalkTo`, `Face`, `Draw(sigilo, signos, segundos)`, `Cast` e `Idle`;
   - sostienen un lienzo clonado de la escena, con el Rigidbody kinematic y sin collider, y una pluma clonada solo visual;
   - la mano de la pluma sigue la punta mientras dibuja.

   Todo es determinista: la toma sale igual en cada versión.
4. **Entrada grabada de PC:** Tamara juega la toma una vez en el Editor y se guarda la entrada del Input System cuadro a cuadro (`InputEventTrace` o propio), con la pose inicial. Al regrabar se reproduce desde la misma pose. Las tomas son cortas (5–10 s), en zonas que cambian poco.
5. **Entrada grabada de VR (joystick y manos):** por Link en el Editor se guardan las poses de cabeza, mandos o articulaciones de las manos y los botones. Se reproducen sobre el rig simulado y se graba con la cámara estabilizada (cámara aparte que sigue la cabeza suavizada).
6. **Montaje:** `Data/Trailer/edit.json` lista el orden, los cortes y la música; ffmpeg arma `trailer.mp4`. La música tiene que ser libre de derechos.

## Riesgos

- Las entradas grabadas se desarman si se mueve lo que tocan. Por eso conviene hacerlas cortas y en zonas estables; las tomas de actores y de cámara no tienen ese problema.
- Registrar actores en `PlayerRegistry` puede despertar sistemas que buscan jugadores (vida, contacto). Solo se hace en la grabación.
- Las tomas de primera persona en VR marean si no se estabilizan.

## Estado

- [x] Investigación de las APIs (esta página)
- [x] 1 Grabador + paquete (2026-12-09)
- [x] 3 Actores + primera toma aérea de prueba (2026-12-09; clip enviado a Tamara)
- [x] 2 Tomas como datos y menú «Grabar todo» (2026-12-09)
- [x] 4 Entrada de PC (2026-12-09; probada con teclado virtual: la reproducción termina en la misma pose)
- [x] 5 Entrada de VR (2026-12-09; probada sin visor con una grabación sintética: camina, pasa a manos, horizonte derecho. Falta grabar una de verdad por Link)
- [x] 6 Montaje (2026-12-09; sin música hasta elegir una libre de derechos)

## Guía para Tamara

### Regrabar todo

1. Con el Editor abierto en Pradera y sin Play: **SpellSimulator → Trailer → Grabar todo** (o «Grabar todo (4K)»). No toques el Editor mientras graba: entra y sale de Play una vez por toma.
2. Al terminar, los clips y el borrador están en `Recordings/Trailer/<commit>/` (`<toma>.mp4` y `trailer.mp4`). El resultado de cada toma queda en `Logs/trailer.txt`.
3. Para cambiar el orden, los cortes o la música: `Data/Trailer/edit.json`, y después **Trailer → Armar borrador** (no regraba). Cada clip tiene `from`/`to` (segundos dentro de la toma; `to` 0 = hasta el final) y, si querés, `fade`: 0,05 es un corte seco (para la parte rápida) y 0,7 un fundido largo (para la tranquila); sin `fade` usa el general. Cada toma chequea que la cámara no pase a menos de 0,6 m de nada (lámparas y cables incluidos): si choca, sale `FAIL` con el objeto y el segundo; corré o subí la toma. La música va en una carpeta fuera de `Assets` (por ejemplo `Trailer/musica.mp3`, con su ruta en `"music"`) y tiene que ser libre de derechos.

### Agregar o cambiar una toma

Cada toma es una entrada de `Data/Trailer/shots.json`: `id`, `seconds`, `anchor`/`offset` (dónde pasa), `actors` (cada uno con `look`, `start`, `yaw` y `actions`: `walk`, `face`, `draw`, `cast`, `idle`) y `camera` (`spectator` con `shot` Aerial/Group/ThirdPerson/FirstPerson y `actor`, `path` con `keys` de posición y giro, `player`, `vr` u `orbit` con `center`, `radius`, `height`, `from`/`to` en grados y `lookHeight`, para recorrer un lugar vacío). `fov` cambia el campo de visión (si falta, 36°: más cinematográfico que el del juego). Con `"buddy": true` el actor tiene un Brushbuddy al lado. Con `"canvasHold": "float"` el actor deja el lienzo flotando delante al empezar a dibujar. En `cast`, `at` es el blanco: el actor gira, levanta el lienzo de frente y lanza; después lo baja y mira alrededor. Para que el hechizo salga derecho, copiá los signos de una receta de `Data/Spells/` (por ejemplo `flame_shot`, `water_jet`, `thrown_rock`, pero con `gap` 0: el `gapDeg` de la receta invalida el sello): una columna sola desvía el chorro hacia donde apunta. Para probar una sola: **Trailer → Grabar toma…**.

### Grabar tu entrada de PC o de VR (5–10 s)

1. En `shots.json`, una toma con `"camera": { "mode": "player" }`, `"playerStart"` y `"playerYaw"` (dónde arrancás, relativo al `offset`) y `"input": "<nombre>"`. Elegí una zona que cambie poco.
2. **Trailer → Grabar entrada (PC o VR)…** y elegí la toma. Entra a Play, te pone en la pose de inicio y, tras el `preroll`, aparece «Grabando entrada»: desde ahí cuenta todo lo que hagas con teclado y mouse durante `seconds` segundos. El juego corre a 60 cuadros fijos.
3. Queda en `Data/Trailer/Input/<nombre>.pcinput.json` (commitealo). Desde ahí, «Grabar todo» la reproduce sola en esa toma, cuadro a cuadro. Si algo del mapa cambia donde jugaste, la toma puede salir distinta: volvé a grabarla.
4. Prueba sin manos: **Trailer → Prueba: entrada de PC** graba la toma `03-pc-prueba` con un teclado virtual; después «Grabar toma… → 03-pc-prueba». En `Logs/trailer.txt` la pose final de «ENTRADA» y la de «OK» tienen que coincidir.

**VR (Quest por Link):**

1. En `shots.json`, una toma igual pero con `"camera": { "mode": "vr", "fov": 70 }` (el `fov` es el de la cámara estabilizada del video) y `"input": "<nombre>"`.
2. Conectá el visor por Link **antes** de darle Play, ponételo y elegí la toma en **Trailer → Grabar entrada (PC o VR)…** (que alguien la elija en la PC, o elegila y ponete el visor durante el `preroll`). Se graban la cabeza, los dos mandos (botones, sticks, gatillos y poses) y las manos si soltás los mandos. El juego va al ritmo del visor, no a 60 fijos.
3. Queda en `Data/Trailer/Input/<nombre>.vrinput.json` (commitealo).
4. Para reproducirla, **desconectá el visor** (o cerrá Link): «Grabar todo» simula el rig de VR, reproduce la entrada por tiempo (no bit a bit: el visor corre a 72–120 Hz y el video a 60) y filma con una cámara que sigue la cabeza suavizada y sin inclinarse. Con el visor conectado la toma se juega en vivo.
