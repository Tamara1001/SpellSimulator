# Tanda 17: modelos17

Sale de la prueba de Tamara de la build 15. Tiene tres puntos: los sombreros del Brushbuddy, el Brushbuddy en la escalera y los atriles «flotando».

**Base:** hice fetch; origin/pc2 está en `dcd78441`. **Necesita:** regenerar el mapa (`MapBuilder.Build`, PC1) para los atriles, y Build para verlo en Quest. Sin Build ni Play en la PC2.

## 1. Sombrerito del Brushbuddy («les quedan muy grandes»)
`BrushbuddyHatMath`:

| Medida | Antes | Ahora | Por qué |
|---|---|---|---|
| Ancho del ala (`HatWidth`) | 0,2 m | **0,13 m** | La cabeza mide 0,16 m. El alto baja en la misma proporción (≈ 0,16 m). |
| Hundido en la coronilla (`Sink`) | 2 cm | **2,5 cm** | Con el ala más angosta que la cabeza, el borde apoya sin quedar en el aire. |
| Centro, adelante del hueso Head (`HeadCenterForward`) | 6,5 cm | **5 cm** | Un poco más atrás, sin taparle los ojos. |

En el test, «el ala más ancha que la cabeza» pasa a «más angosta que la cabeza y más del 60 % de su ancho».

## 2. El Brushbuddy molesta al bajar la escalera
`Brushbuddy.cs`, coordinado con [vr-altura-torre](#local_0b5c7833-1471-467a-90c8-ea45d6a2b4dc). Su tanda `escalera17` ya lo cita y no depende de esta.
- **Capa «Ignore Raycast» (2):**
  - los rayos de piso, techo y escalón de `PlayerMovement` (`groundLayer` = `DefaultRaycastLayers`) ya no lo toman como suelo o escalón;
  - antes el jugador podía «subirse» al gusano o tomar la normal de su cápsula, y se trababa.
- **`Physics.IgnoreCollision`** entre su cápsula y todos los colliders del jugador local:
  - se renueva cada 2 s, por las manos de VR y lo que lleve agarrado;
  - sin asignar memoria por cuadro (lista reutilizada);
  - el jugador lo atraviesa y el gusano no lo empuja.
- **Lo que no cambia:**
  - sus propios rayos (`~0`, todas las capas);
  - que choque con el mundo y con los objetos;
  - el resto de su lógica.
- La copia remota (`BrushbuddyPuppet`) no tiene collider: no hacía falta tocarla.
- **Efecto secundario aceptado:** las partículas de los hechizos (`ElementVfx`, que saltean Ignore Raycast) lo atraviesan. Sus reacciones van por distancia (susto, festejo), así que no se pierden.

## 3. Atriles: «el lienzo parece flotando»
- **Atriles de práctica** (`MapTutorialStations.Easel`, en el taller de tierra y las demás zonas):
  - **Respaldo nuevo** (`PaperBacking`): cuatro listones de 6 cm pegados 2 mm detrás de los bordes del papel. Se meten 3 cm bajo el papel y asoman por fuera hasta el marco de siempre.
  - **El centro queda abierto:** el hechizo sale por detrás, como pedía KI-198.
  - **La repisa con labio sube hasta el borde de abajo del papel**, que ahora se apoya. Antes quedaba 4,6 cm más abajo y el marco iba 2 cm detrás del papel, sin tocarlo.
  - No cambian los parantes, las colisiones (`Col_Post`), la hojita ni el botón.
- **Atril de tierra del piso 1** (`StationEasel` con el caballete FBX `SM_Caballete_Torre_90x120`):
  - **El problema era otro:** el FBX está hecho para un lienzo de 0,9 × 1,2 y el papel (0,35 o 0,55) va parado a 1,30 m. Quedaba suelto entre los montantes, a 21–33 cm de cada uno y unos 45 cm sobre el tablero.
  - **`TowerEaselModel.Bake(…, paperSize)`** agrega el mismo respaldo.
  - **Dos brazos por lado** atan el respaldo a los montantes delanteros: 23 a 34 cm, según el tamaño del papel.
  - **La repisa** va de montante a montante (1,12 m) bajo el borde de abajo del papel.
  - Las cuentas usan las medidas del FBX (las de `CanvasDesigns.Easel` con 0,9 de ancho). Las verifiqué en node con los dos tamaños de papel: los brazos y la repisa llegan a los montantes.
- **El atril de la puerta (planta baja)** es el caballete grande con su lienzo de 0,9 × 1,2 apoyado: no lo toqué.

## Verificación en la PC2
- `node Logs/tanda/modelos17_compilar.mjs <scratch>`:
  - exporta una copia limpia de `origin/pc2` con `git archive` (la copia de la PC2 tiene archivos de otras sesiones sin commitear);
  - le aplica la tanda y compila Runtime, Editor, Tests y `chequeo.cs`;
  - todo da **OK**.
- Los tests no corren fuera de Unity porque usan `Mesh` y `Quaternion`.
- Revisé que las tandas pendientes que tocan `MapTutorial.cs` (palancas17 y tutorial17) no cambian la línea que parcheo.

## Archivos
| Fuente | Destino |
|---|---|
| parche (`Logs/tanda/modelos17_apply.js`) | `Scripts/World/Companion/BrushbuddyHatMath.cs`, `Scripts/World/Companion/Brushbuddy.cs`, `Editor/Map/MapTutorialStations.cs`, `Editor/Map/TowerEaselModel.cs`, `Editor/Map/MapTutorial.cs` (1 línea), `Tests/EditMode/BrushbuddyHatMathTests.cs` |
| `Logs/tanda/modelos17/EaselBackingTests.cs` | `Assets/_Project/Tests/EditMode/EaselBackingTests.cs` (nuevo, 3 tests) |
| `Logs/tanda/modelos17/chequeo.cs` | (no se copia) RunCommand para la PC1 |

## Pasos (PC2)
1. `node Logs/tanda/modelos17_apply.js`. Es un reemplazo exacto: si el código cambió, falla sin tocar nada. Se puede aplicar antes o después de palancas17, tutorial17 y escalera17.
2. `node Logs/tanda/modelos17_stage.js`, para la entrada del CHANGELOG.
3. Commit:
```
node Logs/tanda/modelos17_stage.js --stage-only
git add -- Assets/_Project/Scripts/World/Companion/BrushbuddyHatMath.cs Assets/_Project/Scripts/World/Companion/Brushbuddy.cs Assets/_Project/Editor/Map/MapTutorialStations.cs Assets/_Project/Editor/Map/TowerEaselModel.cs Assets/_Project/Editor/Map/MapTutorial.cs Assets/_Project/Tests/EditMode/BrushbuddyHatMathTests.cs Assets/_Project/Tests/EditMode/EaselBackingTests.cs
git commit -m "Modelos: sombrerito del Brushbuddy más chico, el Brushbuddy no frena al jugador y los papeles de los atriles con respaldo y repisa" -m "Prueba de la build 15. Sombrero: ala de 0,13 m (antes 0,2), más hundido y más atrás. Brushbuddy: capa Ignore Raycast e IgnoreCollision con los colliders del jugador local (no es piso ni obstáculo en la escalera). Atriles: respaldo de listones detrás de los bordes del papel (centro abierto) y repisa bajo el borde de abajo; en el atril de tierra del piso 1 se atan a los montantes del caballete FBX. EaselBackingTests (3). Hace falta regenerar el mapa." -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```
La `.meta` del test nuevo la crea Unity al compilar.

## Para la PC1
1. Tests EditMode:
   - `EaselBackingTests` (3) y `BrushbuddyHatMathTests` (6) en verde;
   - `BowlingPinMeshTests` y los de tutoriales tienen que seguir en verde.
2. Regenerar el mapa con `MapBuilder.Build` y commitear lo que regenere: mallas `Tutorial_*_Support` y de los atriles de práctica, y `Pradera.unity`.
3. Play en Pradera, avisando antes a Tamara. Correr `Logs/tanda/modelos17/chequeo.cs`:
   - Tiene que salir `[modelos17] OK`: sombrero de 0,08 a 0,17 m de ancho, el Brushbuddy en la capa Ignore Raycast y todos los colliders del jugador ignorados.
   - Deja `Docs/Capturas/modelos17_atril_tierra_frente.png` y `_costado.png`. El papel tiene que verse apoyado en la repisa, con el respaldo detrás y atado a las patas.
4. **A ojo:**
   - **Escalera de la torre:** bajarla con el Brushbuddy detrás; no tiene que frenar ni empujar.
   - **Atriles de práctica:** mirar uno de una zona, de frente y de costado.
   - **Disparo:** un sello en un atril tiene que seguir saliendo por detrás sin pegarle a la madera.
