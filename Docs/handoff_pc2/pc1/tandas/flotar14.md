# Tanda «flotar14»: la caja de ejemplo de «Dejar flotando» arranca apoyada · **necesita regenerar el mapa (`MapBuilder.Build()`) y Build**

Pedido de Tamara: en el tutorial de flotar, la caja de ejemplo siempre está flotando. Tiene que arrancar apoyada, y que sea el jugador el que la deje flotando.

## Causa

La estación 1 del piso 2 de la torre («Dejá algo flotando en el cubo») tiene alrededor cuatro objetos con `StartsFloating`: caja, libro, vela y maceta.
- Ese componente los fija en el aire con `PinnedBody` al empezar y después de cada reinicio del mundo. Por eso la caja «siempre flota», aunque la suelten y caiga: el reinicio la vuelve a dejar en el aire.
- Los cuatro venían del pedido anterior de Tamara: «objetos flotando que puedas agarrar y hacer que dejen de flotar».

## Qué cambia

- **`MapTutorial.Exercises`:** la caja de ejemplo `FloatProp_Box_A` (constante nueva `MapTutorial.ExampleBoxName`) se arma **apoyada en el piso**, en el mismo lugar del anillo (r 2,6 m, 10°), sin `StartsFloating`.
  - Se agarra con E y, mantenida dentro del cubo, queda flotando y prende el farolito.
  - El reinicio del mundo (`Respawnable`) la devuelve al piso, apoyada.
- **Libro, vela y maceta siguen arrancando flotando,** como en el pedido anterior: el pedido nuevo habla solo de la caja. Si Tamara quiere que todos arranquen apoyados, es borrar la lista `floaters` del mismo método.
- **La meta sigue midiendo bien** (la revisé). `TutorialPinStation.Step` solo cuenta un `Movable` **cinemático con `PinnedBody`** y con el centro de masa adentro del cubo.
  - La caja apoyada en el piso no cuenta: es dinámica y está 1,4 m abajo del cubo.
  - La caja agarrada y dejada flotando adentro del cubo, sí.
  - Los tres que arrancan flotando están a más de 1 m del cubo, así que no lo completan solos.
- **`HarnessPlaySmoke` (torre 2, piso 2):**
  - ahora espera 3 flotantes fijados, no 4;
  - nuevo `boxRests`: la caja de ejemplo existe, no tiene `StartsFloating` ni `PinnedBody`, es dinámica con gravedad, y está más de 1 m abajo del centro del cubo (apoyada, no flotando a 1,25 m);
  - las pruebas de «en el cubo sin fijar no cuenta» y «flotando sí» se mantienen.

## Archivos

- `git apply Tools/pendiente/flotar14/flotar14.patch`. El `--check` da OK. Toca:
  - `Editor/Map/MapTutorial.cs`;
  - `Editor/HarnessPlaySmoke.cs`.
- Compilé fuera de Unity con `node Tools/pendiente/flotar14/compilar_flotar14.mjs <scratch>`: Runtime, Editor y Tests dan OK.
  - Los dos archivos tocados salen de `origin/pc2` (`e55afe19`) con el parche aplicado. El resto se compila desde el árbol de trabajo de la PC2, que coincide con `origin/pc2` salvo cambios sin commitear de otras sesiones.
  - Todo lo que usa el parche (`StartsFloating`, `PinnedBody`, `MovablesSetup.Prop`, `TutorialPinStation`) lo leí en `origin/pc2`.

## Chequeo (PC1, uno)

`MapBuilder.Build()` y después `HarnessPlaySmoke`. Se espera la línea «torre 2, piso 2: flotantes 3/3 fijados (3), caja de ejemplo apoyada True, en el cubo sin fijar no cuenta True y flotando si True, …».

## Docs (pegar)

- **`Docs/CHANGELOG.md`:** «- Torre, piso 2 (flotar14): la caja de ejemplo de «Dejar flotando» arranca apoyada en el piso; la deja flotando quien practica. Libro, vela y maceta siguen arrancando flotando.»
- **`Docs/GAME_DESIGN.md`**, si describe la estación 1 del piso 2: «la caja de ejemplo arranca apoyada; alrededor, un libro, una vela y una maceta arrancan flotando».

## Pathspec

```
Assets/_Project/Editor/Map/MapTutorial.cs Assets/_Project/Editor/HarnessPlaySmoke.cs Docs/CHANGELOG.md Docs/GAME_DESIGN.md Assets/_Project/Scenes/Pradera.unity
```

La escena va solo si el Build es de esta tanda.

## Mensaje

```
Información: la caja de ejemplo de «Dejar flotando» arranca apoyada en el piso (flotar14)

Tamara: la caja siempre estaba flotando; tiene que arrancar apoyada y el jugador la deja flotando. Sale
de los StartsFloating y se arma en el piso; libro, vela y maceta siguen flotando. La meta del cubo no
cambia (solo cuenta lo fijado con PinnedBody adentro). El smoke espera 3 flotantes y la caja apoyada.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
