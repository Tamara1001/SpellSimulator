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
- [ ] 4 Entrada de PC
- [ ] 5 Entrada de VR
- [x] 6 Montaje (2026-12-09; sin música hasta elegir una libre de derechos)
