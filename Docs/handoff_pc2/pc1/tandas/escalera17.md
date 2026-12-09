# Tanda escalera17: al bajar la escalera de la torre el jugador empieza a bajar solo

Pedido: prueba de Tamara de la build 15.
**Entrega como parche:** `Logs/tanda/escalera17/escalera17.patch`, contra origin/pc2 dcd78441. También aplica sobre el HEAD local 2e2e5d0d, porque `PlayerMovement.cs` es igual en los dos. `git apply --check` OK. Compila sin Unity: Runtime, Editor y Tests OK. `PlayerMovement` va en CRLF; los dos archivos nuevos van en LF, como `MovementMath`.
**No necesita Build:** es runtime puro, PC y VR.

## Qué encontré
- **La rampa invisible ya existe.** Lo que se pisa en la torre es `TowerRamp_N` con el collider `RampMesh`: una rampa lisa de ~18° en el medio y ~21° en el borde de adentro, con 54 tramos por piso. Los escalones son solo visuales (`StairMesh`, sin collider). Así que el problema no son los escalones ni el step offset. `TryStep` no salta en una pendiente de 21°: corta en 50°.
- **Por qué subirle la fricción a la escalera no alcanza:** en VR, `PlayerMovement` le pone a la cápsula un `PhysicsMaterial` con fricción 0 y `frictionCombine = Minimum`, para no pegarse a las paredes. Con Minimum gana el 0, así que cualquier fricción que se le ponga a la rampa no cuenta. En PC la cápsula usa el material por defecto (0,6) y casi siempre se sostiene. Por eso pasa sobre todo en VR.
- **La causa en `PlayerMovement`:** sin fricción, lo único que sostiene al jugador quieto en la rampa es el código.
  1. **La frenada sin input era solo horizontal** (`-flatVel`). En una rampa, la parte de la velocidad que baja no se frenaba: quedaba un deslizamiento lento rampa abajo.
  2. **La gravedad contra la pendiente era solo con `isGrounded` de ese cuadro.** Si el suelo se perdía un instante (la costura entre la rampa y el piso, un borde, un empujón), la gravedad volvía a tirar derecho hacia abajo. Sobre 21° y sin fricción, son ~4,8 m/s² rampa abajo contra una frenada de 6,3·v: el jugador arrancaba a bajar solo a ~0,8 m/s.
  3. **Un stick con deriva por debajo de 0,1 empujaba:** en PC, `moveDir` se normalizaba a fuerza plena aunque no hubiera input. La deriva normal la corta la zona muerta del Input System, pero es un error igual.
- **El empuje de Brushbuddy:** con la cápsula sin fricción, Brushbuddy viene detrás (cuesta arriba) y puede empujar al jugador rampa abajo. Lo resuelve modelos-2 en la tanda modelos17, solo en `Brushbuddy.cs`, y ya lo confirmó:
  - Brushbuddy pasa a la capa «Ignore Raycast». Así los rayos de suelo y de escalón de `PlayerMovement` no lo toman como piso ni como escalón: si no, el jugador podía «subirse» a Brushbuddy o tomar su normal.
  - Se usa `Physics.IgnoreCollision` entre Brushbuddy y los colliders del jugador local, renovado cada 2 s.
  - Las dos tandas son independientes: escalera17 no depende de que Brushbuddy choque con el jugador.
  - Detalle en `Logs/tanda/modelos17.md` (se aplica con `node Logs/tanda/modelos17_apply.js`; el orden con escalera17 da igual). En la PC1, su chequeo imprime «colliders del jugador ignorados N/N».

## Arreglo (solo `PlayerMovement`, con la lógica en `GroundHoldMath`)
- **Sin input, con suelo ahora o hace menos de 0,15 s, sin acabar de saltar y sobre una pendiente caminable:**
  - la frenada va **sobre el plano del suelo**, no solo en horizontal;
  - lo que se desliza a menos de 0,35 m/s **se para entero** (`StopIfSlow`), así se queda quieto en la rampa;
  - la gravedad empuja contra la **última pendiente caminable** también en ese instante sin suelo.
- Con input no cambia nada: camina igual, con la bajada, la frenada al girar y el salto de manos13. En el aire de verdad (más de 0,15 s) y en los 0,3 s después de saltar, todo funciona como antes.
- Con `!hasInput`, `moveDir` queda en cero.
- En terreno plano no cambia nada: la normal es vertical, así que la frenada sobre el plano es la horizontal de antes.

## Archivos
- `Assets/_Project/Scripts/Player/PlayerMovement.cs`: frenada y gravedad sin input, `lastGroundNormal`, `moveDir` en cero sin input.
- `Assets/_Project/Scripts/Player/GroundHoldMath.cs` (nuevo): `ShouldHold`, `Slide`, `IdleBrake` y `StopIfSlow`.
- `Assets/_Project/Tests/EditMode/GroundHoldMathTests.cs` (nuevo, 3 tests): lo lento se para y lo rápido no, la frenada también frena la bajada, y cuándo se sostiene.

## Pruebas (PC1; un chequeo por cosa)
- EditMode: filtro `GroundHoldMathTests|MovementMathTests`.
- En VR, una vez: bajar la escalera de la torre, soltar el stick a mitad de camino y quedarse quieto 5 s. No tiene que bajar. Hacerlo también con Brushbuddy detrás. Si con Brushbuddy pegado sigue corriéndolo, falta la parte de modelos-2.

## Commit
`git apply Logs/tanda/escalera17/escalera17.patch`. Unity crea los .meta de los 2 archivos nuevos: commitearlos con el resto.
Pathspec: `Assets/_Project/Scripts/Player/PlayerMovement.cs Assets/_Project/Scripts/Player/GroundHoldMath.cs Assets/_Project/Scripts/Player/GroundHoldMath.cs.meta Assets/_Project/Tests/EditMode/GroundHoldMathTests.cs Assets/_Project/Tests/EditMode/GroundHoldMathTests.cs.meta`
```
Jugador: quieto en la rampa de la torre, sin bajar solo

Sin input, la frenada va sobre la pendiente y lo lento se para entero; un instante
sin suelo sigue sosteniendo contra la última pendiente. En VR el cuerpo no tiene
fricción (combine Minimum), así que antes se deslizaba rampa abajo.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
CHANGELOG: «Torre: el jugador ya no baja solo por la escalera (rampa) al soltar el stick. La frenada sin input ahora va sobre la pendiente y, si el suelo se pierde un instante, se sigue sosteniendo. Más fricción en la rampa no servía: en VR el cuerpo no tiene fricción para no pegarse a las paredes.»
