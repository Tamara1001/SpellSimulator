# Tanda 11 `espejo11`: el espejo da Off a 1 m en el chequeo de la PC1

**Necesita Build en PC1: no** (solo código: `PlanarMirror` y `MirrorPortalMath`; el mapa no cambia). Base: HEAD cb5f607d. Instalar con `git apply Logs/tanda/espejo11/espejo11.patch`; aplica limpio.

**Dueño:**
- La calidad por distancia (ec2ce4a9) es de la tanda `espejo`.
- La luna de cuerpo entero es mía (arte-mapa6), y el choque entre las dos también, así que lo arreglé acá.
- No toqué nada de otra sesión.

## Qué pasó: dos cosas distintas

### 1. El Off de la PC1 viene del script de chequeo, no del espejo
El script viejo (`espejo__Espejo.RunCommand.cs`) ponía al jugador frente al espejo **a la altura donde estaba antes** (`p.y = homePos.y`), no en el piso de la planta baja.
- La torre está sobre una loma de ~4 m, así que el jugador quedaba metido en el terreno o volando, y la física lo corría a cualquier lado.
- **Las capturas de la PC1 lo muestran:**
  - En `espejo_cerca.png` el espejo **ni entra en la vista**: se ve otra pared con ventana y un atril. `PlanarMirror` no dibuja lo que no está en la vista, así que Off es lo correcto.
  - `espejo_costado.png` es un primer plano de un alféizar.
  - Las capturas salen movidas, señal de que el cuerpo se movía.
- La textura de 311×720 (la del nivel Near de PC) es de antes: el jugador pasa junto al espejo al entrar por la puerta.
- **Tampoco enderezaba la mirada:** el script giraba el cuerpo pero dejaba la cámara con la inclinación que traía.

### 2. Un problema real del espejo con la luna de cuerpo entero (en VR)
`PlanarMirror` elegía el nivel con la distancia de los ojos al **centro** de la luna.
- La luna nueva mide 1,76 m y tiene el centro a 1,03 m. Con los ojos a 1,75 m y a 1 m de la luna, al centro hay **1,23 m**.
- En VR el nivel Near va hasta 1,3 m, pero entrando desde Mid hay que bajar de **1,15 m** (margen para no saltar de nivel). Así que **en el Quest, a 1 m del espejo, quedaba en Mid**: una sola cámara, sin reflejo por ojo.
- En PC no se notaba, porque ahí Near llega a 2 m.

**Arreglo:** la distancia se mide al **punto de la luna más cercano** a los ojos (`MirrorPortalMath.NearestPointOnPane`).
- Parado delante de la luna da la distancia perpendicular: a 1 m es 1 m, o sea Near en VR y en PC.
- Lo mismo vale para el corte de distancia máxima (`ShouldRender`).
- Fuera de la luna (más alto o a un costado) mide hasta el borde.
- El costo no cambia: son dos productos punto por cuadro, sin allocations.

## Archivos
`Logs/tanda/espejo11/espejo11.patch`:
- `Assets/_Project/Scripts/World/MirrorPortalMath.cs`: `NearestPointOnPane`.
- `Assets/_Project/Scripts/World/PlanarMirror.cs`: los ejes de la luna se calculan antes, y `ShouldRender` y `Tier` usan el punto más cercano.
- `Assets/_Project/Tests/EditMode/MirrorPortalMathTests.cs`: +1 test. Con la luna de cuerpo entero y los ojos a 1,75 m, a 1 m entrando desde Mid: al centro da Mid y al punto más cercano da Near; fuera de la luna, el punto se recorta al borde.

`Logs/tanda/espejo11/Espejo11.RunCommand.cs` (no se instala): el chequeo rehecho, que reemplaza al viejo.
- Pone al jugador en el piso del espejo (`pie + SpawnRules.BodyLift`).
- Endereza la mirada con `PlayerLook.ResetPitch()`.
- Además del nivel, anota **por qué**: si la luna está en la vista, la distancia al centro, cuánto está delante, a qué altura quedó la cámara y dónde quedó el cuerpo.
- Sin `System.Reflection` y con rutas relativas.

Compilación offline contra HEAD cb5f607d con el parche: **Runtime, Editor y Tests EditMode, 0 errores**. El script de chequeo compila con el stub.

## Para la PC1 (un chequeo, 1 captura)
1. Aplicar el parche y esperar la compilación. Tests EditMode: `MirrorPortalMathTests` en verde.
2. Play y después correr `Logs/tanda/espejo11/Espejo11.RunCommand.cs` (Unity_RunCommand, ~4 s; el resultado sale en la consola como `[Espejo11]`).
   - **Esperado:** `cerca=Near(311x720) [vista True, … cámara ~1,6–1,8 m sobre el piso …]`, `lejos=Mid`, `costado=Near` o `Mid`, `espaldas=False`.
   - Si `cerca` da otra cosa, el corchete dice por qué (vista False, cuerpo en otra altura…): copiarlo entero en RESULTADOS.
3. **1 captura:** `Docs/Capturas/espejo11_cerca.png` (la saca el script): la luna llena la vista, con el reflejo.
4. **En el Quest**, cuando haya build: a un paso del espejo tiene que verse con profundidad, un reflejo por ojo. No hace falta medirlo aparte.

## Commit (propuesto)
```
Espejo: el nivel de calidad se mide al punto más cercano de la luna (con la de cuerpo entero, a 1 m quedaba en Mid en VR)

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
Pathspec: `Assets/_Project/Scripts/World/MirrorPortalMath.cs Assets/_Project/Scripts/World/PlanarMirror.cs Assets/_Project/Tests/EditMode/MirrorPortalMathTests.cs Docs/Capturas/espejo11_cerca.png`.

**Docs:**
- CHANGELOG: «Espejo: la calidad por distancia se mide al punto más cercano de la luna, no a su centro; con la luna de cuerpo entero, en VR a 1 m ya da reflejo por ojo (espejo11). El chequeo de la PC1 pone al jugador en el piso de la torre y endereza la mirada (el Off a 1 m era del script).»
- `handoff_pc2/pc1/scripts/espejo__Espejo.RunCommand.cs`: reemplazar por `Espejo11.RunCommand.cs`.
