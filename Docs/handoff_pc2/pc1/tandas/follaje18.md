# follaje18 — el árbol quemado vuelve a su color y después rebrotan las hojas

Tamara probó follaje-reacciona en la build y vio dos cosas:

- las hojas rebrotan demasiado rápido;
- el árbol queda negro después de quemarse, y con las hojas nuevas se ve raro.

**Orden pedido:** primero se va el negro y el tronco y las ramas vuelven a su color de a poco; bastante después vuelven las hojas.

- **Archivos:** 3 de runtime y 1 test nuevo.
- **No hace falta regenerar el mapa.**
- **Compilación** fuera de Unity contra origin/main `45ff2f04` (con fetch antes): Runtime, Editor y Tests.EditMode dan OK.
- **Sin Play ni Build.**

## Causa

- **El negro no se iba nunca.** El carbón del tronco es el `BurnProgress` del `ElementReactive` del árbol: el shader pinta el frente de quemado desde ahí. Ese valor solo sube, y vuelve a 0 únicamente al reiniciar el mundo. Las hojas nuevas salían verdes por la marca `fresh` de `FoliageBurn`, pero el tronco seguía negro.
- **El rebrote arrancaba enseguida.** Empezaba a los 8 s sin daño y llenaba la copa en 120 s. Además, mientras el árbol seguía ardiendo con la copa ya pelada, ese tiempo ya contaba.

## Qué cambia

Constantes con nombre en `FoliageReactionMath`:

| Constante | Antes | Ahora | Qué es |
|---|---|---|---|
| `CharFadeDelay` | — | 10 s | Espera desde que se apaga el fuego hasta que el carbón empieza a irse |
| `CharFadeSeconds` | — | 75 s | Un árbol negro entero vuelve a su color (dentro de los 60–90 s pedidos) |
| `CharClearAt` | — | 0,02 | Quemado por debajo del cual el tronco cuenta como limpio |
| `RegrowDelay` | 8 s | 30 s | Espera de las hojas, contada **desde que el tronco quedó limpio** |
| `RegrowSeconds` | 120 s | 180 s | Una copa pelada vuelve a crecer entera |

**Línea de tiempo** de un árbol quemado entero, desde que se apaga:

| Momento | Qué pasa |
|---|---|
| 10 s | Empieza a aclarar |
| 85 s | Tronco limpio. Con el quemado progresivo, el carbón se achica hacia donde empezó el fuego |
| ~114 s | Empiezan a crecer las hojas |
| ~2 min | Primeras hojas a la vista |
| ~4 min 54 s | Copa entera (dentro de los 3–5 min pedidos) |

Una copa raleada por el viento, sin carbón, espera 30 s y crece en 180 s.

**Código:**

- `FoliageReactionMath.CharFade(...)` y `LeavesWait(...)`: lógica pura.
- `ElementReactive.FadeChar(amount)`: baja el quemado si el árbol no arde ni está roto, y lo repinta.
- `FoliageBurn.Step`:
  - lleva el tiempo desde que se apagó el fuego;
  - en las copas de árbol, baja el carbón con `CharFade`;
  - el rebrote no cuenta mientras quede carbón a la vista;
  - se quitó la marca `fresh`: las hojas que quedaron aclaran junto con el tronco y las nuevas ya salen con el tronco limpio.
- **En red** lo baja solo el anfitrión. `NetReactiveSync` ya manda el quemado cuando cambia, así que los clientes lo ven aclarar sin tocar nada.
- **Solo árboles.** Los arbustos siguen igual: arden enteros y explotan en hojitas.

**Efecto de juego a tener en cuenta:** un árbol que ya se recuperó puede volver a prender, porque su quemado bajó de 1. Antes, uno quemado del todo ya no ardía hasta reiniciar el mundo.

## Archivos

- `follaje18/parches.cjs`: reemplazos exactos en `FoliageReactionMath.cs`, `ElementReactive.cs` y `FoliageBurn.cs`.
- `follaje18/Tests/EditMode/Follaje18Tests.cs`, con 4 tests:
  - el carbón no se va mientras arde ni antes del retardo;
  - los tiempos están dentro de lo pedido;
  - una simulación del árbol quemado: tronco limpio a los 85 s, hojas recién después (más de 20 s después) y copa entera entre 3 y 5 min;
  - una copa raleada por el viento no espera al tronco.

  Los tests viejos de `FoliageReactionMathTests` usan las constantes, así que siguen valiendo.
- `follaje18/instalar.cjs`: corta si algún archivo tiene cambios o si un parche no aplica. Prueba todo antes de escribir.
- `follaje18/compilar.mjs <dirScratch> [commit]`: compila una copia de origin/main con los parches aplicados.

## PC1

1. `node Logs/tanda/follaje18/instalar.cjs`, compilar y correr los tests EditMode (`Follaje18Tests` y `FoliageReactionMathTests`).
2. Play Smoke: no hay chequeos del follaje, solo confirmar que no aparece nada nuevo en rojo.
3. **A mano en la build:** quemar un árbol entero y esperar unos 5 min.
   - El tronco aclara de a poco desde los 10 s y queda limpio cerca del minuto y medio.
   - Las hojas no aparecen hasta pasados los 2 min, y entonces ya son verdes.
   - Repetir con un árbol al que se le apagó el fuego a medias: las hojas que quedaron aclaran junto con el tronco.
