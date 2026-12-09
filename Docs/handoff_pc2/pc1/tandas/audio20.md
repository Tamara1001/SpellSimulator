# Tanda 20 `audio20`: música, sliders, prioridad y sonidos nuevos

**Pedido:** Tamara preguntó por la música y los sonidos. Sobre la auditoría del coordinador: arreglar 5 puntos y sumar sonidos con los clips que ya están y nadie usa. Todo por el `AudioDirector`, sin allocations en Update y sin assets de afuera.

- **Base:** origin/main = origin/pc2 10a653ff, después de hacer fetch. El audio está commiteado como archivo normal.
- **Necesita Build del mapa: no.**
- **Necesita, en la PC1:** correr `aplicar-audio.cs` en Edit. Rearma `Data/AudioLibrary.asset` desde `AudioSetup.BuildLibrary`; no se edita el .asset a mano.

## Arreglos

1. **Música = los 3 OST del equipo.**
   - El cue `music` de `AudioSetup` toma `Audio/Music/*.mp3` en orden: `ost_01_intro` suena una vez y después se alternan `ost_02` y `ost_03`, con el fundido cruzado del `MusicPlaylist`, que ya existía.
   - Lo arma `BuildLibrary`, así que **«Setup Current Scene» ya no la pisa**.
   - **`music_pad` sale del build:** ningún cue lo referencia, y un asset que nadie referencia no entra. No borré el .wav; el test de `OptAssetsRules` lo usa como ejemplo de ruta.
   - Los OST ya van en **streaming**, estéreo y sin precarga por `AudioImportRules` (carpeta `Audio/Music`). `aplicar-audio.cs` los reimporta para asegurarlo.
2. **Sliders de Música y Efectos:**
   - **Loops que ya suenan:** el director guarda el cue y la escala de cada loop (fuego, pluma, goma, cascada, emisores), y al mover un slider actualiza su volumen.
   - **`ImpactBreakable` (vidrio) y `BellRinger` (campana):** tienen su propio `AudioSource`; ahora multiplican por `AudioDirector.EffectsScale`.
3. **Prioridad en el pool de 24 voces (`VoicePoolMath`, 3 tests):**
   - Primero busca una voz libre. Si están todas ocupadas, roba la de **menor prioridad y más vieja**, y **nunca** una de prioridad mayor que el sonido nuevo; en ese caso el nuevo no suena.
   - Cada cue tiene `priority`:
     - **High:** lanzamientos, sello, carga, impacto del hechizo, portales, puerta trabada, palanca, daño, libros, interfaz, descubrimiento y tutorial.
     - **Low:** pasos, golpes de cuerpos, trapo, pájaros, salto, aterrizaje y hover del menú.
     - **Normal:** el resto.
   - También fija `AudioSource.priority` de Unity (32 / 128 / 200), y la música y el fondo en 0, para que nunca se virtualicen.
4. **Libros, descubrimiento y reinicio en 2D:** se agrega `AudioDirector.Play2D(id)`, que fuerza el sonido a 2D. Ya no hay un `FindAnyObjectByType<AudioListener>` en cada evento: lo usaban el grimorio, los descubrimientos y el reinicio.
5. **Pausa y foco:**
   - Con el menú abierto en medio del juego (`MainMenu.ActiveChanged(true)`), la música baja al **35 %** con un fundido corto y vuelve al cerrarlo.
   - Al perder el foco (`OnApplicationFocus`/`OnApplicationPause`, que en el Quest es sacarse el visor), la música **se pausa** y retoma donde estaba.

## Sonidos nuevos (cues de `AudioSetup`, clips de Kenney que estaban sin usar)

| Evento | Cue | Clips | De dónde sale |
|---|---|---|---|
| Carga del sello | `seal_charge` | `maximize_` + `seal_prepared` | `SpellCaster.SealCharging` |
| Carga cancelada | `seal_cancel` | `minimize_` | `SealChargeEnded(false)` |
| Impacto del hechizo | `spell_impact` | `thud` + `impactPunch_heavy` | `SoftGround.Cratered` (volumen según el radio) |
| Portal que se abre | `portal_open` | `cast_light` + `glass_` | `Portal.RouteOpened`, suena en los dos extremos |
| Viajar por un portal | `portal_travel` (2D) | `maximize_` + `cast_wind` | `Portal.Traveled` |
| Objeto que cruza un portal | `portal_body` | `glass_` | `Portal.BodyTraveled` |
| Abrir y cerrar la puerta | `door_open` / `door_close` | `doorOpen_` + `creak` / `doorClose_` | `TowerDoor.SetOpen`, al girar |
| **Puerta trabada** (piso-dibujo20) | `door_locked` | `metalLatch` + `metalClick` | `TowerDoor.Press` con `Locked`: suena a pestillo que golpea |
| Se destraba (el viento) | `door_unlock` | `metalClick` | `TowerDoor.Unlock` |
| Palancas | `lever` | `metalClick` + `impactMetal_light` | `PullLever` (antes `ui_confirm`) |
| Romper estructuras, por material | `crack_wood` / `crack_stone` / `crack_tile` | `crack_tile` = `impactPlate_heavy` + `impactPlate_medium` | `MeshBreaker.Broke` + `MeshBreaker.LastDebris` (madera, piedra o sillar, tejas) |
| Agarrar y soltar | `grab` / `drop_item` | `handleSmallLeather` + `cloth` / `dropLeather` + `drop_` | `Holdable.AnyHeldChanged`: PC, VR, mano y barra |
| Salto y aterrizaje | `jump` / `land` | `cloth` / `impactSoft_medium` + `footstep_snow` | `FootstepAudio`: deja el piso subiendo, o vuelve cayendo a más de 2,5 m/s (más fuerte cuanto más rápido) |
| Daño | `hurt` | `impactPunch_medium` + `impactPunch_heavy` | `Health.AnyDamaged`, con tope de 0,3 s (el fuego daña de a poco) |
| Brushbuddy | `buddy_happy` / `buddy_startle` | `pluck_` / `glitch_` | aparece (`BrushbuddySpawner.Spawned`), se alegra al aterrizar y se asusta |
| Nivel y tutorial superados | `level_passed` / `tutorial_complete` (2D) | `bong_` / `bong_` + `reset_chime` | `TowerTutorial.LevelPassed` / `Completed` |
| Tinta agotada | `ink_empty` | `error_` | `PhysicalTool.InkRanOut`, con tope de 2 s |
| Descubrir un glifo | `discover` (2D) | `confirmation_` + `glass_` | `Discovery.Discovered` (antes `ui_confirm`) |
| Libro en la mano en VR | `book_open` / `book_close` / `book_flip` (2D) | los de siempre | `VrHeldBook.OpenChanged` / `PageTurned` |
| Golpes de vidrio | `impact_glass` | `impactGlass_light` | `CollisionAudio` en los cuerpos de perfil «Vidrio». Papel y Trapo ahora usan `impact_soft`. |

- **Las herramientas no suenan doble:** agarrar una pluma, goma o trapo sigue con su `pickup`, sin el `grab`.
- **El empujón de la palma** marca y suelta el objeto en el mismo cuadro, así que no suena a «soltar»: hace falta haberlo tenido más de 0,15 s.
- **Ojo: los clips nuevos los elegí por nombre, no los escuché.** Los más dudosos son `glitch_` para el susto del Brushbuddy y `cloth` para el salto. Cambiarlos es cambiar una línea de `AudioSetup` y volver a correr `aplicar-audio.cs`.

## No hice (propuestas)

- **Espejo y HUD:** no les puse sonido. El espejo no tiene eventos de uso, y los avisos del HUD (`Hud.Notify`) llegan muy seguido, así que sonarían todo el tiempo. Si Tamara quiere, se puede poner un `ui_select` suave al cambiar de atuendo en `MirrorWardrobe`.
- **Cues pobres que se pueden mejorar mezclando lo que hay:**
  - **Pasos:** sumar `footstep00-09` (RPG) a `step_grass` y `step_wood` da más variedad.
  - **Alfombras y nieve:** usar `footstep_carpet` y `footstep_snow` si hay nombres de collider para esas superficies (hoy `SurfaceCue` solo distingue torre, rampa, roca y pasto).
  - **Metal:** sumar `impactMetal_medium` para lo metálico, cuando haya un perfil Metal.
  - **`reset_chime`:** es el mismo para el reinicio y para el final del tutorial; se puede dejar `tutorial_complete` solo con `bong_` + `confirmation_`.
- **Smoke:** no agregué chequeo en `HarnessPlaySmoke`. Lo cubren los tests (`AudioTests` exige todos los cues nuevos con clips y la música con los OST).

## Archivos (`Logs/tanda/audio20/`)

| En la tanda | Va a |
|---|---|
| `AudioDirector.cs` | `Scripts/Audio/AudioDirector.cs` (reemplazo: pool con prioridad, loops con volumen, `Play2D`, pausa y foco, `EffectsScale`) |
| `GameAudio.cs` | `Scripts/Audio/GameAudio.cs` (reemplazo: eventos nuevos y 2D) |
| `FootstepAudio.cs` | `Scripts/Audio/FootstepAudio.cs` (reemplazo: salto y aterrizaje) |
| `AudioSetup.cs` | `Editor/AudioSetup.cs` (reemplazo: OST, cues nuevos, prioridades, golpes de vidrio y papel) |
| `VoicePoolMath.cs` | `Scripts/Audio/VoicePoolMath.cs` (nuevo, con `VoicePriority`) |
| `VoicePoolMathTests.cs` | `Tests/EditMode/VoicePoolMathTests.cs` (nuevo, 3 tests) |
| `parche_audiolibrary.txt` | `SoundCue.priority` |
| `parche_holdable.txt` | `Holdable.AnyHeldChanged` (estático) |
| `parche_health.txt` | `Health.AnyDamaged` (estático) |
| `parche_physicaltool.txt` | `PhysicalTool.InkRanOut` |
| `parche_meshbreaker.txt` | `MeshBreaker.LastDebris` |
| `parche_towerdoor.txt` | puerta: abrir, cerrar, trabada, destrabada |
| `parche_pulllever.txt` | la palanca usa `lever` |
| `parche_brushbuddy.txt` | susto y alegría |
| `parche_impactbreakable.txt` / `parche_bellringer.txt` | slider de Efectos |
| `parche_audiotests.txt` | `AudioTests`: cues nuevos y la música con los OST (+1 test) |
| `aplicar-audio.cs` | RunCommand **en Edit**: reimporta los OST y rearma `AudioLibrary.asset`. Dice cuántos cues quedan sin clips (tiene que ser 0). |
| `instalar.sh` | Lo instala. Prueba los 11 parches en copias y para si los 4 archivos que reemplaza cambiaron desde 10a653ff. |

- **Compilación offline** contra 10a653ff (`--base origin/main`, junto con flotar20, que todavía no está en main): Runtime, Editor y Tests OK; `aplicar-audio.cs` OK.
- **Instalador:** probado sobre una copia; instala y la segunda vez para.
- **Los parches aplican igual** sobre main que sobre el disco.
- **Sin Play.**

## Para la PC1 (en orden)

1. `bash Logs/tanda/audio20/instalar.sh`. Tiene que terminar en `INSTALADO audio20`.
2. Esperar la compilación. En Edit, correr `Logs/tanda/audio20/aplicar-audio.cs`. Tiene que decir:
   - `musica: [ost_01_intro, ost_02, ost_03]`;
   - los OST en `Streaming`;
   - `cues sin clips: 0`.
3. EditMode: `VoicePoolMathTests` (3) y `AudioTests` (3, porque ahora lee la biblioteca rearmada), en verde.
4. **A mano (PC):**
   - Arranca la intro del OST.
   - Esc en el juego: la música baja. Cambiar de ventana: se pausa.
   - Prender fuego una caja y mover el slider de Efectos: el fuego cambia al instante.
   - Lanzar mientras se camina sobre cajas que caen: el lanzamiento no se corta.
   - La puerta de la torre trabada suena a pestillo, y abre y cierra con su sonido.
   - Palancas, portal, romper una cabaña (madera) y un techo (tejas), agarrar y soltar, saltar desde la rampa, quedarse sin tinta.
5. **Commitear el `AudioLibrary.asset` rearmado** junto con el código (ver abajo).

## CHANGELOG (entrada nueva arriba)

```
## 2026-12-09 — Música con los OST y sonidos nuevos (audio20)
- La música son los 3 OST del equipo (intro una vez, después 2 y 3 alternados); el pad sintetizado sale del build. Los sliders de Música y Efectos actualizan también los loops que ya suenan, el vidrio que se rompe y la campana. El pool de voces tiene prioridad (`VoicePoolMath`): un paso o un golpe no corta un hechizo. Libros, descubrimientos y reinicio suenan en 2D (`Play2D`). La música baja en el menú de pausa y se pausa sin foco.
- Sonidos nuevos con clips de Kenney que estaban sin usar: carga e impacto del hechizo, portales, puerta (abrir, cerrar, trabada, destrabada), palancas, roturas por material, agarrar y soltar, salto y aterrizaje, daño, Brushbuddy, nivel y tutorial superados, tinta agotada, descubrimiento y libro en la mano en VR.
```

## Commit (pathspec)

```
git add Assets/_Project/Scripts/Audio/AudioDirector.cs Assets/_Project/Scripts/Audio/GameAudio.cs Assets/_Project/Scripts/Audio/FootstepAudio.cs Assets/_Project/Scripts/Audio/AudioLibrary.cs Assets/_Project/Scripts/Audio/VoicePoolMath.cs Assets/_Project/Scripts/Audio/VoicePoolMath.cs.meta Assets/_Project/Editor/AudioSetup.cs Assets/_Project/Scripts/World/Holdable.cs Assets/_Project/Scripts/Combat/Health.cs Assets/_Project/Scripts/World/PhysicalTool.cs Assets/_Project/Scripts/World/MeshBreaker.cs Assets/_Project/Scripts/World/TowerDoor.cs Assets/_Project/Scripts/World/PullLever.cs Assets/_Project/Scripts/World/Companion/Brushbuddy.cs Assets/_Project/Scripts/Reactions/ImpactBreakable.cs Assets/_Project/Scripts/World/BellRinger.cs Assets/_Project/Tests/EditMode/AudioTests.cs Assets/_Project/Tests/EditMode/VoicePoolMathTests.cs Assets/_Project/Tests/EditMode/VoicePoolMathTests.cs.meta Assets/_Project/Data/AudioLibrary.asset Docs/CHANGELOG.md
git commit -m "Audio: música con los OST, sliders en los loops, prioridad de voces y sonidos nuevos (audio20)" -m "AudioSetup arma la música con Audio/Music (ost_01_intro una vez y después 2 y 3) y cues nuevos con clips de Kenney sin usar; AudioDirector elige voz por prioridad (VoicePoolMath, tests), refresca los loops con los sliders, Play2D para libros e interfaz, baja la música en pausa y la pausa sin foco. GameAudio: carga e impacto del hechizo, portales, roturas por material, agarrar y soltar, daño, tinta agotada, Brushbuddy, tutorial; FootstepAudio: salto y aterrizaje; TowerDoor y PullLever con su sonido." -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```
