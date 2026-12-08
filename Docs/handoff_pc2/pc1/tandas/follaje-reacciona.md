# follaje-reacciona — las hojas de los árboles reaccionan al viento, al fuego y al agua (tanda 13)

Pedido: prueba de Tamara del 8/12 (`Docs/handoff_pc1/REPARTO_PRUEBA_2026-12-08.md`, PC2 punto 6). Las hojas de los árboles se vuelan con
el viento y la copa se ralea, se queman con el fuego y gotean con el agua; las copas vuelven a crecer solas o con el reinicio.
Extiende `FoliageBurn` y `LeafBurst` de Lucio.

Compilado fuera de Unity contra HEAD e55afe19 (origin/pc2): Runtime, Editor, Tests EditMode y el script de prueba OK.
**Solo código de Runtime: no hace falta regenerar el mapa.** Las copas ya salen del Build con `FoliageBurn` (MapFoliage + FlammableSetup).
Hace falta un Build para verlo en el Quest.

## Qué hace
- **Viento:** cada tick de viento sobre un árbol ralea su copa, a 0,22 por segundo con intensidad 1.
  - Las hojas arrancadas salen volando viento abajo: hojitas verdes del atlas de hojas sueltas, que giran y planean.
  - Con viento solo la copa queda rala, nunca pelada: el tope es 0,85.
  - Con la copa pelada ya no suelta las hojas ambientales de antes.
- **Fuego:** mientras el árbol arde, la copa se ennegrece (como antes) y además se ralea al ritmo del quemado, soltando hojitas negras.
  - Queda pelada al 85 % del quemado, antes de que el tronco termine de arder.
  - Pelada, apaga sus renderers: menos draw calls.
- **Agua:** mojada (humedad ≥ 0,15), la copa gotea rayitas celestes desde su mitad de abajo y se oscurece un poco.
  - Más gotas cuanto más mojada y más hojas tiene.
  - Deja de gotear cuando se seca, con el secado que ya tenía el perfil.
  - Vale también para los arbustos.
- **Rebrote:** 8 s después del último viento o fuego, si no está ardiendo, la copa vuelve a crecer.
  - Una copa pelada entera tarda 120 s, como el rebrote de lo que se rompe.
  - Si el fuego la peló, lo que rebrota sale verde sobre el tronco carbonizado.
  - Con el reinicio del mundo vuelven todas enteras al instante.
- **Arbustos:** siguen como antes (arden enteros y explotan en hojitas negras); solo se agrega que goteen.

## Cómo (presupuesto del Quest)
- **Raleo sin mallas nuevas.** El shader `StylizedFoliage` ya tenía erosión (`_Erode` + `_ErodeTex`, la que eligió el artista: 0,6 en los robles).
  - El raleo la sube por `MaterialPropertyBlock` hasta 1,5.
  - Al 0,97 de raleo la copa apaga sus renderers.
- **Nada por cuadro.** Se quitó el `Update` de cada `FoliageBurn` (antes corría en las ~100 copas en cada cuadro).
  - Ahora `FoliageBurn.TickAll` lo llama `MagicWorld` a 15 Hz, y una copa quieta sale con dos comparaciones.
  - Solo repinta si cambió el quemado, la humedad o el raleo.
  - Mejora de paso: una copa sana ya no tiene `MaterialPropertyBlock` (antes quedaba uno puesto en todas), así vuelve al SRP batcher.
- **Partículas compartidas.**
  - `LeafBurst` (un solo sistema, tope 96 → 128) para las hojas verdes y negras.
  - `FoliageDrips` (nuevo, un solo sistema, tope 64) para las gotas.
  - El material de las gotas sale del de las hojitas (mismo shader, sin textura): sin assets ni variantes de shader nuevos.
  - Todo pasa por `ParticleBudget.Scale`, con `Emit` y `EmitParams`, sin allocations.
- Las cuentas están en `FoliageReactionMath` (lógica pura) y su test.

## Archivos (origen → destino)
| Origen (`Logs/tanda/follaje-reacciona/`) | Destino (`Assets/_Project/`) |
|---|---|
| `Scripts/Reactions/FoliageBurn.cs` | `Scripts/Reactions/FoliageBurn.cs` (raleo, gotas, rebrote, `TickAll` en vez de `Update`) |
| `Scripts/Reactions/LeafBurst.cs` | `Scripts/Reactions/LeafBurst.cs` (`EmitGust`, tope 128) |
| `Scripts/Reactions/ElementPhysics.cs` | `Scripts/Reactions/ElementPhysics.cs` (el viento le avisa a la copa; reinicio limpia las gotas) |
| `Scripts/Reactions/MagicWorld.cs` | `Scripts/Reactions/MagicWorld.cs` (una línea: `FoliageBurn.TickAll(dt)` en el tick) |
| `Scripts/Reactions/FoliageReactionMath.cs` (nuevo) | `Scripts/Reactions/FoliageReactionMath.cs` |
| `Scripts/Reactions/FoliageDrips.cs` (nuevo) | `Scripts/Reactions/FoliageDrips.cs` |
| `Tests/EditMode/FoliageReactionMathTests.cs` (nuevo, 6 tests) | `Tests/EditMode/FoliageReactionMathTests.cs` |

Instalar desde la raíz: `node Logs/tanda/follaje-reacciona/instalar.cjs`. El script verifica que los 4 archivos reemplazados no cambiaron desde e55afe19.

## Script RunCommand (opcional, en Play, sin reflexión ni rutas absolutas)
`Logs/tanda/follaje-reacciona/prueba-follaje.cs`:
- cuenta copas y arbustos con `FoliageBurn`;
- toma la copa más cercana a la cámara y le da 3 s de viento fuerte, sin hechizos;
- informa el raleo (se espera ~0,66) y las hojitas vivas;
- sigue con más viento: tiene que quedar en 0,85, sin pelarse y con los renderers prendidos;
- reinicia el mundo y verifica raleo 0.

## Mensaje de commit
```
Física: las copas de los árboles se ralean con el viento, se queman, gotean y rebrotan

FoliageBurn: el viento arranca hojas (salen volando viento abajo, LeafBurst.EmitGust) y ralea la copa subiendo la
erosión del shader StylizedFoliage; el fuego la ralea con el quemado hasta pelarla (apaga los renderers); mojada gotea
(FoliageDrips, un solo sistema). Vuelve a crecer en 120 s o con el reinicio. Sin Update por copa: TickAll a 15 Hz desde
MagicWorld, y la copa sana sin MaterialPropertyBlock. Cuentas en FoliageReactionMath (6 tests).

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## Chequeos para la PC1
1. Compila; tests EditMode verdes: `FoliageReactionMathTests` (6) y los `FoliageBurnTests` de siempre.
2. `HarnessPlaySmoke` como siempre (no se agregó chequeo; el script de arriba hace las veces).
3. A mano en el Build (PC y Quest), contra un roble:
   - viento: salen hojas verdes viento abajo y la copa se ve más rala; con más viento no se pela;
   - fuego: se ennegrece, suelta hojitas negras y queda pelada antes de apagarse;
   - agua: gotea y se oscurece un poco; al secarse deja de gotear;
   - esperar unos 2 minutos: la copa vuelve; o reiniciar el mundo: vuelve enseguida.
4. Mirar el FPS en el Quest con viento sobre varios árboles a la vez (topes: 128 hojitas y 64 gotas en total).

## Riesgos y límites
- **El ritmo del raleo no se vio.** No sé cuánto abre de verdad cada valor de `_Erode`: depende de la máscara del artista. Si a 0,85 la copa se ve casi
  pelada, o casi entera, se ajusta `WindMaxThin` (o `FullErode`) en `FoliageReactionMath`.
- **En red, el raleo por viento solo se ve en el anfitrión**: los clientes no simulan exposición. El fuego y el agua sí se ven en todos, porque llegan con el
  estado del reactivo.
- El abedul y cualquier copa cuyo material no tenga `_Erode` se ennegrece y gotea, pero no se ralea. Pelada por el fuego, igual se apaga.
