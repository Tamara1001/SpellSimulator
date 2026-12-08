# Tanda «info-tutoriales11»: `earth.pulverize` y `earth.crush` apuntan al blanco; el piso que se hunde pasa al lado izquierdo · **necesita regenerar el mapa (`MapBuilder.Build()`) y Build**

Resultados de la PC1: `earth.pulverize` 0/2 (emisión a 37° del blanco), `earth.crush` 1/2 (la ideal a 27°) y `wind.gust` 1/2.

## Causa (la misma en los dos de romper)

`MapTutorialStations.BuildStation` calculaba la mira del atril (`AimOf`) **antes** de crear la roca y el murito: esos blancos recién se armaban al final del método.
- Sin blanco encontrado, `AimOf` caía en `Aim = forward`, o sea derecho y horizontal desde 1,3 m de alto.
- Las cuentas cierran con lo que midió la PC1:
  - roca a 1,4 m de frente y ~1,05 m más abajo: atan(1,05 / 1,4) = **37°**;
  - murito, centro 0,73 m más abajo: atan(0,73 / 1,4) = **27°**.
- La esfera del crush (radio ~1,2–1,9 m, centro a 0,7 radios delante) pasaba por encima de la roca: «vel. max 0,0». El murito, que es más alto, a veces sí entraba.

## Qué cambia

- **`MapTutorialStations`:** los blancos que arma el Build (bloque del Archivo, roca y murito) se crean **antes** de calcular la mira (`EnsureTargets`). Sirve para cualquier atril con blancos propios.
- **`TutorialChallenges`**, además mira explícita, para no depender del orden del Build:
  - `earth.pulverize`: papel en (-2,5; 1,3; **3,0**), a 1 m de la roca; `Aim = (0; -1,05; 1)`, al centro de la roca; quien dibuja en (-2,5; 0; 2,2).
  - `earth.crush`: papel en (2,7; 1,3; **2,4**), a 1 m del murito (que física movió a z 3,4); `Aim = (0; -0,73; 1)`, al centro; quien dibuja en (2,7; 0; 1,6).
- **`earth.sink` pasa al lado izquierdo:** papel en (**-7,0**; 0,03; 2,0), quien dibuja en (-5,8; 0; 2,0), y el cráter cae hacia -x.
  - Del lado derecho, el cráter (centro a 0,7–2,6 m adelante) quedaba a 1,7 m de la rampa de los bolos (z 3,7–5,1) y pegado al cartel `Sign_Bowling` (6,0; 2,5).
  - Del lado izquierdo no encontré nada fijo en el código del taller (el toldo llega a x -4,1). Árboles y caminos del mapa no los puedo ver desde acá: los dice el `CanDig` del harness.
- **El nombre del atril:** es `TutStation_earth_sink` (con guion bajo). Corregí la única referencia mal escrita, que estaba en `Logs/tanda/info8-suelo.md`; el código usa `StationPrefix + station.Replace('.', '_')` y estaba bien.
- **Tests (`EarthCrushLessonTests`):**
  - `Romper_BlancosAlAlcance…`: la mira de los dos pasa a menos de 5° del centro del blanco, y el blanco queda a menos de 1,6 m del papel;
  - `HundirElPiso…`: el cráter cae hacia afuera de su lado, y también queda lejos de la rampa, del cartel de los bolos y del papel de arriba.
- **`wind.gust` no lo toqué:** la ideal sale y falla solo la torpe, a 55°, que es la variante desviada a propósito. «Difícil» es lo esperado.

## Archivos

- `git apply Tools/pendiente/info-tutoriales11/info-tutoriales11.patch`. El `--check` da OK sobre `cb5f607d`. Toca:
  - `Scripts/World/Map/TutorialChallenges.cs`;
  - `Editor/Map/MapTutorialStations.cs`;
  - `Tests/EditMode/EarthCrushLessonTests.cs`.
- Compilé fuera de Unity con `node Tools/pendiente/info-tutoriales11/compilar_t11.mjs <scratch>`: Runtime, Editor y Tests dan OK. El script lo uso yo en la PC2; la PC1 no lo necesita.

## Chequeos (PC1, uno por cosa)

1. **EditMode**, filtro `EarthCrushLessonTests` (3 tests).
2. **`MapBuilder.Build()`**, después **HarnessTutorials** con filtro, una corrida rápida por ejercicio:
   - `HarnessTutorials.Run("earth.pulverize", true)`: se espera 2/2, la ideal con la emisión a menos de 10° de la roca y «roto».
   - `HarnessTutorials.Run("earth.crush", true)`: se espera 2/2.
   - `HarnessTutorials.Run("earth.sink", true)`: se espera «CanDig a 1,5 m si». Si dice **NO**, pasame la línea: hay un árbol o un camino de ese lado y lo muevo.
3. **Captura** de `earth.pulverize` (la misma de antes, `Logs/tutorials/earth.pulverize.png`): el haz baja hacia la roca.

## Pathspec

```
Assets/_Project/Scripts/World/Map/TutorialChallenges.cs Assets/_Project/Editor/Map/MapTutorialStations.cs
Assets/_Project/Tests/EditMode/EarthCrushLessonTests.cs Logs/tanda/info8-suelo.md Assets/_Project/Scenes/Pradera.unity
```

La escena va solo si el Build es de esta tanda.

## Mensaje

```
Información: los atriles de romper apuntan a su blanco y el piso que se hunde pasa al lado izquierdo

earth.pulverize salía 0/2 con la emisión a 37°: el Build calculaba la mira antes de crear la roca y el
murito, y el atril quedaba apuntando derecho. Los blancos propios se arman antes de la mira, y los dos
retos tienen mira explícita al centro del blanco con el papel a 1 m. earth.sink se muda a la izquierda
del taller: a la derecha el cráter tocaba la rampa y el cartel de los bolos. Tests.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
