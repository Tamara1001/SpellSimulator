# Tanda 17 `flotar-fisico`: lo que flota tiene física

**Pedido** (prueba de Tamara de la build 15): las cosas flotantes quedaban ancladas en el aire. Tienen que poder salir volando si les pegás, las empujás o les tirás un hechizo, y después seguir flotando.

Tamara aprobó el plan: **sin vaivén**, y el viento **empuja** los papeles del Archivo sin desfijarlos.

**Necesita Build del mapa: no.** Es código de runtime: los componentes ya están en la escena (`PinnedBody` se agrega en juego; `StartsFloating` y `WindUnpins` ya están).
- **Base:** origin/pc2 dcd78441, la última después de hacer fetch.
- **No toca:** post-proceso, `RPAsset`, escenas ni assets.

## Cómo flota ahora

`PinnedBody` deja de ser kinematic y anclado. Ahora el cuerpo queda **dinámico y sin gravedad**, y `FloatSpringMath` (lógica pura, con tests) le aplica fuerzas en `ForceMode.Acceleration`, así que un banco y una hoja vuelven igual de rápido:
- **Resorte vertical amortiguado** hacia la altura donde lo dejaron (ω ≈ 4,2 rad/s, ζ ≈ 0,7). Vuelve en unos 1,5 s y se pasa menos de 5 cm. Tiene un tope de 25 m/s², así que un hechizo que lo sube 10 m no lo devuelve como una catapulta.
- **Freno del aire de costado** (1,4/s). Un empujón de la mano a 6 m/s lo lleva unos 4 m y queda quieto en unos 3 s.
- **Freno del giro** (2,5/s).
- **Sigue flotando donde quedó.** No vuelve a su punto original: eso lo hace el reinicio del mundo, como antes.

**Quieto, duerme.** A menos de 2 cm de su altura, con menos de 5 cm/s y casi sin girar durante 10 pasos, deja de aplicar fuerzas y llama a `Sleep()`:
- no gasta física;
- no manda poses por red, porque el servidor solo envía cambios;
- cualquier choque, fuerza de hechizo (`MagicField` ahora lo empuja, porque ya no es kinematic) o mano lo despierta, y eso lo hace PhysX solo.

Al dejarlo flotando ya arranca dormido.

**Interpolación:** mientras flota, el cuerpo usa `Interpolate` para no temblar entre pasos de física. Al soltarlo se restaura la original.

**Se perdió el vaivén de 3 cm.** Lo flotante se sigue reconociendo por el anillo y las motas de `FloatVisual`, que no cambian.

## Casos que pidió cuidar

- **Meta del ejercicio de flotar del piso 2** (`TutorialPinStation`): «flotando» pasa a ser `PinnedBody.IsFloating(body)`. Lo dejado flotando en el cubo duerme ahí y cuenta igual. Lo que está apoyado o cayendo no cuenta. El bloque del smoke de la estación (Unpin → en el cubo no cuenta → Pin → cuenta) sigue valiendo sin cambios.
- **Smoke y harness:** los tres chequeos que pedían «kinematic y con `PinnedBody`» ahora piden `IsFloating` y sin gravedad:
  - `HarnessPlaySmoke`: «un objeto genérico fijado en el aire se puede desfijar»;
  - `HarnessCanvasMatrix`: «fijado en el aire»;
  - `HarnessAmbientCheck`: los papeles del Archivo.
  - Los chequeos de lienzos (`rb.isKinematic` al fijar con V) no cambian, porque el flotado de `PhysicalCanvas` es aparte.
- **Red:**
  - El servidor simula lo que flota.
  - Los clientes siguen como antes: `NetBody.DropLocalDrivers` saca `PinnedBody` y el cuerpo queda kinematic, siguiendo las poses.
  - En `NetWorld.ServerFinishHold`, al soltar **flotando** ya no se aplica la velocidad de la mano. Antes daba igual porque el cuerpo quedaba kinematic; ahora lo haría salir disparado. Queda quieto, como al soltar en local.
  - El protocolo no cambia.
- **Auditoría de física (cuerpos despiertos):** lo que flota quieto duerme, así que no suma al «nunca duermen» del punto 9. Solo está despierto mientras se mueve.
- **Mano en VR (`VrHandPush`):** el empujón y el tirón ya no desfijan. Le dan velocidad, el cuerpo vuela, frena y sigue flotando.
- **Papeles del Archivo (`WindUnpins`):** quedan como un componente vacío, para no tocar la escena. El viento del hechizo los empuja con sus fuerzas de siempre y siguen flotando.
- **No cambian:** los lienzos (`PhysicalCanvas`) y los papeles y libros de decorado (`AmbientFloaters`, sin Rigidbody).
- **Script viejo:** `ambiente6__capturas-viento-papeles.cs` va a describir los papeles flotantes como «suelto». Solo cambia el texto del log.

## Archivos (`Logs/tanda/flotar-fisico/`)

| En la tanda | Va a |
|---|---|
| `PinnedBody.cs` | `Assets/_Project/Scripts/World/PinnedBody.cs` (reemplazo) |
| `FloatSpringMath.cs` | `Assets/_Project/Scripts/World/FloatSpringMath.cs` (nuevo) |
| `WindUnpins.cs` | `Assets/_Project/Scripts/World/WindUnpins.cs` (reemplazo: queda vacío, como marca) |
| `FloatSpringMathTests.cs` | `Assets/_Project/Tests/EditMode/FloatSpringMathTests.cs` (nuevo, 4 tests) |
| `parche_pinstation.txt` | `Scripts/World/TutorialPinStation.cs` |
| `parche_vrhandpush.txt` | `Scripts/Player/VrHandPush.cs` |
| `parche_networld.txt` | `Scripts/Net/World/NetWorld.cs` (1 línea) |
| `parche_smoke.txt` | `Editor/HarnessPlaySmoke.cs` (1 línea) |
| `parche_canvasmatrix.txt` | `Editor/HarnessCanvasMatrix.cs` (1 línea) |
| `parche_ambientcheck.txt` | `Editor/HarnessAmbientCheck.cs` |
| `parche_archivepapers.txt` | `Editor/Map/MapArchivePapers.cs` (solo el comentario) |
| `instalar.sh` | Lo instala todo. Antes prueba los 7 parches en copias. |

- **Los parches aplican igual** sobre origin/pc2 que sobre los archivos del disco. `HarnessPlaySmoke.cs` lo tiene modificado otra sesión, sin commitear, y el parche aplica igual.
- **Compilación offline** contra **origin/pc2 dcd78441** (`--base origin/pc2`): Runtime, Editor y Tests OK; los scripts de RunCommand de la lista, OK.

## Para la PC1 (en orden)

1. `bash Logs/tanda/flotar-fisico/instalar.sh`. Tiene que terminar en `INSTALADO flotar-fisico`.
2. Esperar la compilación limpia. EditMode: **solo** `FloatSpringMathTests` (4), en verde: `-testFilter SpellSimulator.Tests.EditMode.FloatSpringMathTests`.
3. **Smoke** (`HarnessPlaySmoke`). Tienen que seguir en verde:
   - la estación FLOTAR del piso 2;
   - «un objeto genérico fijado en el aire se puede desfijar»;
   - los papeles del Archivo (ambiente).
4. **Una prueba a mano en PC** (no hace falta captura): dejar una caja flotando con la tecla de flotar.
   - **Quieta:** queda en el aire, con anillo y motas.
   - **Golpe:** pegarle con otra caja o tirarle viento. Sale despedida, frena y queda flotando más allá, a la misma altura.
   - **Agarrar y soltar:** cae normal.
   - **Physics Profiler:** con la caja quieta, no suma a «Active Dynamic Bodies».
5. **VR** (cuando haya build): mantener el agarre deja flotando; el empujón con la palma la lanza y sigue flotando.

## CHANGELOG (entrada nueva arriba)

```
## 2026-12-08 — Lo que flota tiene física (flotar-fisico)
- Lo que deja flotando el jugador y los props que flotan (piso 2, papeles del Archivo) ya no quedan anclados: `PinnedBody` los deja dinámicos y sin gravedad, con un resorte amortiguado a su altura y freno de aire y de giro (`FloatSpringMath`, tests `FloatSpringMathTests`). Si les pegás, los empujás o les tirás un hechizo, salen volando, frenan y siguen flotando donde quedan. Quietos, duermen: sin costo de física ni poses por red. Se sacó el vaivén de 3 cm. El empujón de la palma en VR y el viento sobre los papeles del Archivo ya no los desfijan. La meta del ejercicio de flotar, el smoke y la red (`ServerFinishHold`) cuentan «flotando» con `PinnedBody.IsFloating`.
```

## Commit (pathspec)

```
git add Assets/_Project/Scripts/World/PinnedBody.cs Assets/_Project/Scripts/World/FloatSpringMath.cs Assets/_Project/Scripts/World/FloatSpringMath.cs.meta Assets/_Project/Scripts/World/WindUnpins.cs Assets/_Project/Scripts/World/TutorialPinStation.cs Assets/_Project/Scripts/Player/VrHandPush.cs Assets/_Project/Scripts/Net/World/NetWorld.cs Assets/_Project/Editor/HarnessPlaySmoke.cs Assets/_Project/Editor/HarnessCanvasMatrix.cs Assets/_Project/Editor/HarnessAmbientCheck.cs Assets/_Project/Editor/Map/MapArchivePapers.cs Assets/_Project/Tests/EditMode/FloatSpringMathTests.cs Assets/_Project/Tests/EditMode/FloatSpringMathTests.cs.meta Docs/CHANGELOG.md
git commit -m "Flotar con física: lo que flota se puede empujar y sale volando, frena y sigue flotando" -m "PinnedBody deja el cuerpo dinámico sin gravedad, con resorte amortiguado a su altura y freno de aire y de giro (FloatSpringMath, tests); quieto, duerme. Sin vaivén. VrHandPush y el viento de los papeles del Archivo ya no desfijan. TutorialPinStation, el smoke y NetWorld.ServerFinishHold usan PinnedBody.IsFloating." -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

Si `HarnessPlaySmoke.cs` todavía tiene cambios de otra sesión sin commitear, agregar solo la línea de esta tanda (`git add -p`).
