# Tanda puente18: el puente del arroyo aparece tirado en el agua

Pedido: prueba de Tamara. Es el puente colgante `RopeBridge_Arroyo`, sobre el arroyo que baja de la cascada al lago.
**Entrega como parche:** `Logs/tanda/puente18/puente18.patch`, contra origin/pc2 4853a7fa. Va en LF, como los archivos. `git apply --check` OK. Compila sin Unity: Runtime, Editor y Tests OK (`node Logs/tanda/puente18_compilar.mjs <scratch>`).
**No necesita regenerar el mapa:** es runtime puro (`RopeBridge` arma las tablas en Play).

## Qué revisé (sin poder jugar)
- **No es un `Rigidbody` ni un `Breakable` de la escena.** En la escena, `RopeBridge_Arroyo` solo tiene el componente y los postes y escalones estáticos. Las tablas con física las arma `RopeBridge` en `OnEnable`.
- **No es la flotación nueva:** las tablas no llevan `PinnedBody` ni `Respawnable`, así que flotar-fisico y `NetWorld` no las tocan.
- **No es `TutStation_toy_bridge`:** es el atril del juguete «Ráfaga al puente» (`toy.bridge`, en `TutorialChallenges`), a 5,6 m, en la orilla. No toca el puente y no dispara nada solo.
- **No es la altura del agua:** el arroyo está en y = −1,3 (`RiverVolume`, con el borde de arriba en la superficie). El tablero va en y = −0,64 en las puntas y ~−0,99 en el medio: 0,3 m sobre el agua. El cauce de `ValleyShape` baja lejos del tablero.
- **El smoke de la PC1 pasaba** (KI-205: «asentado», 0 cortes). La diferencia está en el juego real (build o Quest): algo corta las juntas por fuerza al armarse.
  - Las juntas tienen `breakForce` 4500 N y la tensión de reposo es ~1800 N.
  - Si al armarse una tabla queda encimada con algo y el solver la empuja fuerte, PhysX corta la junta y la cadena cae entera al agua. Eso explica que pase «siempre».
- **No encontré con qué se enciman en el build:** puede ser un collider combinado del mapa regenerado (piedras o manchas en sectores, que no figuran como objetos sueltos en la escena) o un pico del solver en el primer cuadro.
- **Defecto aparte que también puede romperlo:** al reiniciar el mundo, las tablas viejas seguían activas hasta el fin del cuadro. Las nuevas nacían en el mismo lugar y se empujaban con las viejas.

## Arreglo (`RopeBridge`, `RopeBridgePlank`, `RopeMath`)
- **Si el puente se rompe solo, queda fijo y se camina.** Cuenta como «solo»:
  - una junta que corta PhysX por fuerza: `OnJointBreak`, que el corte por roca pesada no dispara porque esa junta se borra con `Destroy`;
  - una tabla que cae más de 1,2 m de su lugar sin que nadie la haya cortado.

  En esos casos, el puente se rearma con las tablas **cinemáticas**: la misma forma colgante, caminable en PC y VR, como cuando se pasa el tope de eslabones. Queda así hasta salir del juego, aunque se reinicie el mundo.
- **Diagnóstico para la PC1:** en ese caso sale un `[Puente] … queda fijo` en el log, con:
  - qué junta se cortó, con qué fuerza y a cuántos segundos de armarse;
  - **lo primero que tocó cada tabla en su primer segundo**, fuera de las piezas del puente (nombre del collider y velocidad).

  Con esa línea se encuentra la causa de fondo y se corrige en el Build.
- **Sin cambios cuando el puente anda bien:** se hamaca con la Ráfaga del juguete y lo corta una roca pesada (≥ 600 kg·m/s), que lo tira de verdad. El reinicio lo rearma.
- **Al reiniciar el mundo,** las tablas viejas se apagan antes de destruirse.
- **Costo:** la revisión de caída corre cada 0,5 s, recorre unas 15 tablas y no asigna memoria. El texto del diagnóstico se arma solo en el primer segundo y solo si hay contactos.

## Archivos
- `Assets/_Project/Scripts/World/RopeBridge.cs`: `FixedFallback`, `JointBrokeByForce`, `FallBackToFixed`, `Update` y `Clear`.
- `Assets/_Project/Scripts/World/RopeBridgePlank.cs`: `OnJointBreak`.
- `Assets/_Project/Scripts/World/RopeMath.cs`: `FallenDrop` y `BrokeOnItsOwn`.
- `Assets/_Project/Tests/EditMode/RopeBridgeFallbackTests.cs` (nuevo, 2 tests).

## Pruebas (PC1; un chequeo por cosa)
- EditMode: filtro `RopeBridgeFallbackTests|RopeCutTests|RopeMathTests`.
- En el build o el Quest, una vez: ir al puente y caminarlo de punta a punta. Tiene que estar colgado, no en el agua.
  - Si en el log aparece `[Puente] … queda fijo`, mandar esa línea entera: dice con qué choca al armarse y lo corrijo en el Build (tanda aparte).
  - Si no aparece, el puente quedó con física y se puede probar la Ráfaga del atril.
- El smoke KI-205 tiene que seguir verde: sin cortes al asentarse, y con 400 kg se corta.

## Commit
`git apply Logs/tanda/puente18/puente18.patch`. Unity crea el .meta del test nuevo.
Pathspec: `Assets/_Project/Scripts/World/RopeBridge.cs Assets/_Project/Scripts/World/RopeBridgePlank.cs Assets/_Project/Scripts/World/RopeMath.cs Assets/_Project/Tests/EditMode/RopeBridgeFallbackTests.cs Assets/_Project/Tests/EditMode/RopeBridgeFallbackTests.cs.meta`
```
Puente del arroyo: si se rompe solo queda fijo y caminable, con la causa en el log

Una junta que PhysX corta por fuerza (sin el golpe pesado) o una tabla que cae
sin que nadie la corte rearman el puente con tablas fijas. El log dice qué tocó
cada tabla al armarse. El reinicio apaga las tablas viejas antes de crear las nuevas.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
CHANGELOG: «Puente colgante del arroyo: si se rompe solo (no por una roca pesada) se rearma fijo y se puede caminar. Antes aparecía tirado en el agua. El log dice con qué chocó al armarse.» KNOWN_ISSUES: «puente18: falta la causa de fondo del corte al armarse en el build; la da el log `[Puente]` de la próxima prueba.»
