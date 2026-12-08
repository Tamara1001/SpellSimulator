# Tanda portales-objetos: los portales teletransportan objetos, no solo al jugador

Pedido: prueba de Tamara del 8/12 (`Docs/handoff_pc1/REPARTO_PRUEBA_2026-12-08.md`, punto 5 de la PC2).
**Entrega como parche:** `Logs/tanda/portales-objetos/portales-objetos.patch`, contra origin/pc2 e55afe19, en CRLF como los archivos del árbol (los avisos de «trailing whitespace» de los archivos nuevos son los CR). `git apply --check` OK.
**No necesita Build:** es runtime puro. Los portales del mapa ya tienen `CrossTrigger` (BoxCollider trigger de 1,5 × 1,9 × 0,25 m) y `Arrival`.

## Qué hace
- **Cuándo viaja un objeto:** cuando el **centro de masa** de un Rigidbody suelto cruza el plano del disco de un portal abierto (`Open`, con el destino también `Open`). `PortalGate` suma `OnTriggerStay`. En cada paso de física, `Portal.OnBodyStay` compara de qué lado del disco estaba el centro antes del paso (posición − velocidad · dt) y de qué lado está ahora. No hay estado por objeto y no hay allocations.
- **Cómo sale** (`PortalTransitMath`, lógica pura):
  - Lo que entra por el frente (el lado de la llegada) sale por el frente del destino, como atravesando una puerta: girado 180° sobre la vertical del portal. Lo que entra por detrás también sale por el frente, sin girar, así nada aparece detrás del destino, contra la pared o la escalera.
  - **Conserva la velocidad y la orientación relativas al portal**, y también la velocidad angular. Sale a la misma altura y del mismo lado del disco (recortado al disco del destino).
  - Queda corrido hacia afuera para no tocar el volumen de cruce del destino.
  - Si llegaba casi paralelo al disco, a la velocidad se le saca la parte que lo haría volver a entrar.
- **Enfriamiento por cuerpo** de 0,5 s (`PortalBodyCooldowns`, búfer fijo de 32, sin allocations) para que no rebote.
- **Qué NO viaja:**
  - **Lo agarrado:** `Holdable` marcado, el cuerpo del movedor a distancia (`PlayerHeld.IsHeldByMover`) o lo que cuelga de un jugador (`IsAttachedToAnyPlayer`). Así no se separa de la mano: si el jugador cruza con algo en la mano, viaja él y lo agarrado lo sigue como hoy.
  - **Los cuerpos cinemáticos:** las piezas de los exhibidores (`DisplayStock` las deja cinemáticas en el hueco), lo fijado (`PinnedBody`) y los anillos del portal. Una pieza que alguien sacó del exhibidor y tiró por el portal sí viaja.
  - **Los jugadores:** siguen por `OnCross` como hasta ahora.
  - **Los cuerpos con un `Joint`** (cadenas, bisagras) y **los colliders trigger**.
- **Red, gancho para multiplayer4:**
  - Solo decide quien manda (anfitrión o juego sin red). En un cliente, `OnBodyStay` no hace nada.
  - Evento nuevo **`Portal.BodyTraveled(origen, destino, Rigidbody)`**: se dispara después de mover el cuerpo, con la posición, la rotación y las velocidades nuevas ya puestas.
  - Ahí multiplayer4 puede mandar el salto a los clientes para que `NetBody` no interpole el camino entre los dos portales. Hoy `NetBody` lo seguiría con su suavizado normal: se vería «volar» un instante.
  - `ResetStatics` limpia el evento y el enfriamiento.

## Límites conocidos
- Si un objeto va a más de ~12 m/s (0,25 m de espesor del volumen ÷ 0,02 s), puede atravesar el volumen entre dos pasos sin que se lo vea adentro, y no viaja.
- La distancia para no tocar el volumen al salir se mide con el collider que tocó el volumen (en un cuerpo de varios colliders es aproximada, con un tope de 1,5 m).

## Archivos
- `Assets/_Project/Scripts/World/Portal.cs`: `BodyTraveled`, `OnBodyStay`, `CanTravel` y `TryFrame`. Las líneas que suma no cambian nada del viaje del jugador.
- `Assets/_Project/Scripts/World/PortalGate.cs`: `OnTriggerStay`.
- `Assets/_Project/Scripts/World/PortalTransitMath.cs` (nuevo): `PortalFrame`, `PortalTransitMath` y `PortalBodyCooldowns`.
- `Assets/_Project/Tests/EditMode/PortalTransitMathTests.cs` (nuevo, 5 tests): cruce, salida por el frente con la misma rapidez y la orientación girada, entrada por detrás, velocidad paralela y enfriamiento.

## Compilación (sin Unity)
`node Logs/tanda/portales-objetos_compilar.mjs <scratch>`. Lee las copias con el parche aplicado desde la carpeta de `KW`; para recompilar, aplicar el parche en copias de esos archivos y ajustar `KW`. Se compiló contra el árbol en e55afe19, sin cambios .cs ajenos. Resultado: **Runtime, Editor y Tests OK**.

## Pruebas (PC1; un chequeo por cosa)
- EditMode: filtro `PortalTransitMathTests`.
- En Play, una vez: abrir una ruta y tirar una caja por el disco. Tiene que salir por el frente del destino con su velocidad. Una pieza en un exhibidor no tiene que viajar, y un objeto agarrado tiene que seguir en la mano al cruzar. No sumé un chequeo nuevo al smoke porque no puedo correrlo acá. Si lo quieren, lo armo copiando el patrón del chequeo de portales de `HarnessCanvasMatrix`.

## Commit
`git apply Logs/tanda/portales-objetos/portales-objetos.patch`. Unity crea los .meta de los 2 archivos nuevos: commitearlos junto con el resto.
Pathspec: `Assets/_Project/Scripts/World/Portal.cs Assets/_Project/Scripts/World/PortalGate.cs Assets/_Project/Scripts/World/PortalTransitMath.cs Assets/_Project/Scripts/World/PortalTransitMath.cs.meta Assets/_Project/Tests/EditMode/PortalTransitMathTests.cs Assets/_Project/Tests/EditMode/PortalTransitMathTests.cs.meta`
```
Portales: también viajan los objetos sueltos, con su velocidad y orientación

Un Rigidbody suelto cuyo centro cruza el disco abierto sale por el frente del
destino conservando la velocidad y la orientación relativas al portal. No viaja
lo agarrado, lo cinemático (exhibidores, fijados) ni lo unido con un Joint.
Evento Portal.BodyTraveled para la sincronización por red.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
CHANGELOG: «Portales: los objetos sueltos también viajan (lo que se tira por un portal abierto sale por el destino con su velocidad y orientación). Lo agarrado y las piezas de los exhibidores no viajan solos. Evento `Portal.BodyTraveled` para la red (multiplayer4).»
