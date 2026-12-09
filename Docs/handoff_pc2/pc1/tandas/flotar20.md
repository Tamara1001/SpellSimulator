# Tanda 20 `flotar20`: lo que flota responde con más vida

**Pedido de Tamara:** probó flotar-fisico y lo que se deja flotando se siente muy tieso. Pidió:
- un resorte más blando y con algo de inercia;
- que al empujar o tocar algo se corra y vuelva con amortiguación;
- que gire un poco con los golpes y el viento;
- **sin volver al bamboleo.**

- **Base:** origin/main = origin/pc2 2d9a2e7b, después de hacer fetch.
- **Necesita Build del mapa: no.** Es código de runtime.

## Qué cambia

| | flotar-fisico (antes) | flotar20 |
|---|---|---|
| **Altura** | resorte 18 / amortiguación 6 (ω 4,2 rad/s, ζ 0,7): vuelve rígido | **7 / 2,8** (ω 2,6, ζ 0,53): subido 1 m, baja, **se pasa ~13 cm una vez** y se acomoda en ~2,7 s |
| **De costado** | solo freno del aire: quedaba donde lo dejaban | **resorte blando** 3 / 1,8 (ω 1,7, ζ 0,52): **se corre y vuelve a su lugar** |
| **Golpe fuerte** | salía volando y quedaba ahí | igual, gracias a una **correa de 1,5 m**: más lejos, su lugar se arrastra con él, así que queda flotando a lo sumo 1,5 m antes de donde lo dejó el golpe |
| **Giro** | se frenaba (2,5/s) y quedaba girado | **resorte de giro** 4 / 2,2 (ω 2, ζ 0,55): los golpes y el viento lo **inclinan y vuelve** a su orientación |
| **Golpe que lo da vuelta** | — | **correa de 30°**: si lo giran más, queda girado |
| **Empujón de la palma (VR)** | 6 m/s en línea recta | además **se inclina hacia donde va** (1,5 rad/s, unos 22°) y vuelve derecho |
| **Tirón de la palma (VR)** | lo traía y quedaba | igual: lo traído **se queda donde frena** (`PinnedBody.Drift`) |
| **Quieto** | se duerme | se duerme igual, ahora además cerca de su lugar y de su orientación: **sin bamboleo ni costo** |

**Números de la simulación** (los mismos pasos que PhysX, a 0,02 s):
- **Toque suave** (1,5 m/s): se corre 45 cm y vuelve a su lugar en ~4 s.
- **Empujón de la palma** (6 m/s): llega a 1,8 m y vuelve hasta 0,34 m.
- **Golpe fuerte** (15 m/s): llega a 5,6 m y queda en 4,1 m.

**El viento** ya le aplicaba torque (`MagicField`, `ElementPhysicsMath.WindTorque`). Antes el freno de giro lo apagaba enseguida; ahora lo inclina y vuelve. Los papeles del Archivo siguen sin desfijarse con el viento: los empuja y vuelven, de a 1,5 m como mucho.

**Sin cambios:**
- Todo sigue en `ForceMode.Acceleration` (un banco y una hoja responden igual) y con topes: 25 m/s² y 20 rad/s².
- Sin allocations por cuadro.
- Lo kinematic (seguidor de red, mano) no se toca.
- `IsFloating`, `Pin`, `Unpin` y `Release` quedan igual, así que el ejercicio del cubo, los chequeos del smoke y NetWorld no cambian.

**Ojo con el multijugador:** con `HarnessBots` (el anfitrión empuja 30 objetos), lo que flota vuelve más que antes. Las posiciones se siguen sincronizando, porque las manda el que simula.

## Archivos (`Logs/tanda/flotar20/`)

| En la tanda | Va a |
|---|---|
| `FloatSpringMath.cs` | `Assets/_Project/Scripts/World/FloatSpringMath.cs` (reemplazo; resortes, correas, giro) |
| `PinnedBody.cs` | `Assets/_Project/Scripts/World/PinnedBody.cs` (reemplazo; lugar y orientación de reposo, `Drift`) |
| `parche_vrhandpush.txt` | `Scripts/Player/VrHandPush.cs`: el empujón inclina y el tirón deja ahí |
| `FloatSpringMathTests.cs` | `Assets/_Project/Tests/EditMode/FloatSpringMathTests.cs` (reemplazo, 5 tests) |
| `instalar.sh` | Lo instala. Para si `PinnedBody`/`FloatSpringMath` no son los de flotar-fisico. Antes prueba el parche en una copia. |

- **Compilación offline** contra 2d9a2e7b (`--base origin/main`): Runtime, Editor y Tests OK.
- **Instalador:** probado sobre una copia; instala y la segunda vez para.
- **Sin Play.** Los números de los tests los verifiqué con una réplica de la integración.

## Para la PC1 (en orden)

1. `bash Logs/tanda/flotar20/instalar.sh`. Tiene que terminar en `INSTALADO flotar20`.
2. EditMode: **solo** `FloatSpringMathTests` (5), en verde: `-testFilter SpellSimulator.Tests.EditMode.FloatSpringMathTests`.
3. **A mano (PC):**
   - Dejar flotando una caja y un banco y caminarles encima o empujarlos con el cuerpo: se corren, vuelven y se acomodan sin quedar bamboleando.
   - Tirarles otra caja: se inclinan y vuelven derechos.
   - Un hechizo de viento: se van, giran y quedan cerca de donde frenan.
4. **VR:**
   - Empujón con la palma: sale, se inclina, vuelve casi a su lugar.
   - Tirón: lo trae y queda.
5. **Si se siente demasiado blando o demasiado vivo:** se ajusta en las constantes de `FloatSpringMath`, que están comentadas con ω y ζ. Por ejemplo, para menos inercia, subir `Damping` y `SideDamping`.

## CHANGELOG (entrada nueva arriba)

```
## 2026-12-09 — Lo que flota responde con más vida (flotar20)
- `FloatSpringMath`/`PinnedBody`: resortes más blandos con algo de inercia (ζ ≈ 0,5, sin vaivén quieto). Lo que flota vuelve también de costado (correa de 1,5 m: un golpe fuerte lo deja lejos) y de giro (correa de 30°): al empujarlo, tocarlo o con el viento se corre, se inclina y vuelve. El empujón de la palma en VR lo inclina; lo traído con la palma se queda donde frena (`PinnedBody.Drift`). Tests actualizados.
```

## Commit (pathspec)

```
git add Assets/_Project/Scripts/World/FloatSpringMath.cs Assets/_Project/Scripts/World/PinnedBody.cs Assets/_Project/Scripts/Player/VrHandPush.cs Assets/_Project/Tests/EditMode/FloatSpringMathTests.cs Docs/CHANGELOG.md
git commit -m "Lo que flota responde con más vida: resortes blandos con inercia, vuelve de costado y de giro (flotar20)" -m "FloatSpringMath: resorte vertical 7/2,8, de costado 3/1,8 con correa de 1,5 m y de giro 4/2,2 con correa de 30°; PinnedBody guarda lugar y orientación de reposo y Drift para lo traído con la palma; VrHandPush inclina con el empujón. Tests actualizados." -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```
