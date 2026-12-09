# Tanda «smoke16-piso2»: «torre 2, piso 2» fallaba por la escena vieja, no por el chequeo · **no necesita Build** (solo la escena regenerada que ya está en main)

## Qué pasó

El chequeo de main ya es el de flotar14. Espera 3 flotantes fijados más la caja de ejemplo apoyada; ya no busca los «7/7». Lo que falló fue **la escena**:

- **Damián corrió en `dce50f32`.** Ese commit ya traía el código de flotar14 (`1883a5be`), pero la escena **no estaba regenerada**:
  - en `Pradera.unity` de `dce50f32` hay **7** `StartsFloating`: los 4 del tutorial, con la caja todavía flotando, y los 3 papeles del Archivo;
  - con el código nuevo eso da 4 flotantes en vez de 3, y la caja sin apoyar: FAIL.
- **En `e49387a0` (main de ahora) la escena ya está regenerada** (`4a96b77a` / `ad2acd32`, «tandas 14 y 15 … flotar»):
  - hay **6** `StartsFloating`: libro, vela y maceta, más los 3 papeles;
  - la caja de ejemplo está, sin `StartsFloating`.
  - Con esa escena el chequeo tendría que pasar.
- **La línea «flotantes 7/7 fijados» de `RESULTADOS_PC1.md` (16:30)** es de una corrida todavía anterior, con el código de antes de KI-216 y de flotar14: contaba también los papeles del Archivo.

No encontré un bug de verdad. La meta del cubo (`TutorialPinStation`) y lo que comprueba el smoke coinciden con el diseño nuevo:
- la caja apoyada no cuenta;
- algo fijado adentro del cubo, sí.

## Qué cambia (para que no vuelva a confundir)

`HarnessPlaySmoke`, línea «torre 2, piso 2»: si encuentra 4 flotantes y la caja de ejemplo sin apoyar, agrega al final «· ESCENA VIEJA: la caja de ejemplo todavia flota (anterior a flotar14), correr MapBuilder.Build()». La condición del chequeo no cambia.

## Archivos

- `git apply Tools/pendiente/smoke16-piso2/smoke16-piso2.patch`. Toca solo `Assets/_Project/Editor/HarnessPlaySmoke.cs` (3 líneas en el mensaje).
- Compilé fuera de Unity con `node Tools/pendiente/smoke16-piso2/compilar_smoke16.mjs <scratch>`: Runtime, Editor y Tests dan OK.
  - El archivo tocado sale de `origin/main` (`e49387a0`) con el parche aplicado, y el parche aplica.
  - El resto de los archivos sale del árbol de la PC2 (rama pc2), no de main: el script compila así.

## Chequeo (PC1, uno)

`HarnessPlaySmoke` sobre main `e49387a0` (con su escena, sin regenerar). Se espera «torre 2, piso 2: flotantes 3/3 fijados (3), caja de ejemplo apoyada True, en el cubo sin fijar no cuenta True y flotando si True, pila de 4 … True y 3 cajitas» en verde.
- Si sale «ESCENA VIEJA», la escena cargada no es la de main.
- Si falla con otro False, pasame la línea.

## Pathspec

`Assets/_Project/Editor/HarnessPlaySmoke.cs`

## Mensaje

```
Harness: el smoke de torre 2 piso 2 avisa cuando la escena es anterior a flotar14 (smoke16)

El FAIL de Damián venía de la escena de dce50f32, sin regenerar después de flotar14 (la caja de ejemplo
todavía flotaba: 4 flotantes). Con la escena de main ya regenerada el chequeo coincide con el diseño; si
vuelve a ver 4 flotantes y la caja sin apoyar, lo dice.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
