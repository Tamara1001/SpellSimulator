# Tanda 13 `follaje-todos`: todos los árboles con las hojas de Lucio (CC0 Lite y pinos incluidos)

Decisión de Tamara del 8/12. **Necesita Build del mapa en la PC1.**
- **Base:** origin/pc2 e55afe19 **con `suavizado13` aplicado antes**: el parche toca `MapBuilder.cs`, igual que esa tanda.
- **Instalar en este orden:** `git apply Logs/tanda/suavizado13/suavizado13.patch`, después `git apply Logs/tanda/follaje-todos/follaje-todos.patch`. Los dos aplican limpio.
- No toca post-proceso, sombras ni `RPAsset`, y tampoco el código de follaje-reacciona.

## Qué hace
Todo sale del Build, dentro del paso de follaje de Lucio (`MapFoliage`, a través de `FoliageRollout.BuildFromData`). Es idempotente y determinista: usa la misma semilla por posición que los robles.
- **Árboles CC0 Lite (`Cc0Tree_*`):**
  - **Forma de la copa:** salen racimos de su propia copa facetada (los vértices de la submalla 1), así respetan la silueta de cada modelo. Son 7 racimos en los comunes y 10 en los retorcidos.
  - **Hojas:** copa de tarjetas más hojas sueltas, como un roble. Usan los mismos materiales y tintes de los robles (30 % con hojas de arbusto).
  - La copa facetada deja de dibujarse, igual que en los robles. El tronco y las ramas del modelo quedan.
- **Pinos del valle (`Pine_*`), «acorde a su forma»:**
  - Los racimos van por pisos, siguiendo la falda del pino de Tamara (`TreeBuilder.PineWha`, los mismos pisos y radios). Por piso hay un anillo de racimos achatados y uno al centro, cada piso más chico, y uno en la punta.
  - Las tarjetas son las hojitas de arbusto de Lucio en tres verdes fríos (`StylizedFoliage_TreePine_0..2`, materiales nuevos del mismo shader). Se mueven menos con el viento que las del roble.
  - Llevan **una sola pieza** (sin hojas sueltas), porque son los árboles más numerosos.
- **Pinos de la ladera (`MountainPines_0..3`, combinados):**
  - Cada cuadrante se recombina sin la copa low-poly, y la copa de tarjetas va en **una pieza por cuadrante** (hijo `Crowns`, malla `MountainPineCrowns_N`), con 2 tarjetas por racimo.
  - Para ubicarlas, `BuildMountainPines` anota los lugares (`MapBuilder.MountainPineInstances`). Consume el mismo azar, así que los pinos no se mueven.
  - **No reaccionan:** están fuera del área jugable y no tienen reactivo, como antes.

**Reacción (viento, fuego y agua):** no hizo falta un componente nuevo. `FlammableSetup.SetupFoliage` le pone el `FoliageBurn` de follaje-reacciona a todo árbol de `Map/Trees` que tenga hijos `LeafCards`/`LeafLoose`, y los CC0 y los pinos ya tienen su `ElementReactive`.
- **Con el raleo y el fuego:** los materiales nuevos tienen `_Erode` (0,5), así que también se ralean con el viento.
- **En los pinos:** `FoliageBurn` trabaja con su única pieza.

## Presupuesto (calculado; medir con el script)
Las tarjetas son 2 tris cada una (sin culling). Los conteos de árboles salen de arte-mapa5 y follaje-lucio: unos 124 pinos del valle, 12 CC0 y ~350 pinos en la ladera. El script da los números reales.

| Qué | Piezas nuevas (renderers) | Tris de tarjetas | Copa low-poly que se deja de dibujar | Neto |
|---|---|---|---|---|
| Pinos del valle (~124) | +124 | 192–232 por pino, ~26k | ~154–178 por pino, ~20,5k | **≈ +5,5k** |
| CC0 Lite (11 comunes + 1 retorcido) | +24 | 154 por común, 220 por retorcido, ~1,9k | la copa facetada (~1,2k aprox.) | **≈ +0,7k** |
| Pinos de la ladera (~350) | +4 | 52–68 por pino, ~21k | 35–45 por pino, ~14k | **≈ +7k** |
| **Total** | **+152** | | | **≈ +13k** |

- El mapa estaba en ~93k con follaje-lucio, así que esto lo deja en **~106k tris**.
- **Draw calls:** +152 renderers antes del SRP Batcher. Comparten materiales: 3 de pino nuevos y los 16 del roble. Todos **proyectan sombra**, así que también entran en la pasada de sombras.
- **Lo que más cuesta en el Quest:** probablemente no los tris, sino el **overdraw del alfa recortado** de las tarjetas, sobre todo en la ladera.
- **Si hay que recortar, de lo más barato a lo más caro:**
  1. Sacarle la sombra al follaje en el Quest.
  2. Bajar `MountainPineShape.CardsPerBlob` de 2 a 1 (la ladera, de ~21k a ~10k tris).
  3. Bajar `PineShape.CardsPerBlob` de 4 a 3 (−25 % en los pinos del valle).

  Las tres perillas están en `Editor/Map/FoliageAllTrees.cs`.

## Archivos
`Logs/tanda/follaje-todos/follaje-todos.patch`, sobre suavizado13:
- `Assets/_Project/Editor/Map/FoliageAllTrees.cs` (nuevo):
  - `PineBlobs` y `CrownBlobs` (lógica pura);
  - `Trees` (CC0 y pinos de Map/Trees);
  - `MountainCrowns` (ladera);
  - los materiales del pino.
- `Assets/_Project/Editor/Map/FoliageRollout.cs`: `BuildFromData` llama a `FoliageAllTrees.Trees`, y `TintedMaterial` pasa a `internal`.
- `Assets/_Project/Editor/Map/MapFoliage.cs`: llama a `FoliageAllTrees.MountainCrowns`, y el comentario del orden de pasos.
- `Assets/_Project/Editor/Map/MapBuilder.cs`: `MountainPineInstances`, anotado en `BuildMountainPines` sin cambiar el azar.
- `Assets/_Project/Tests/EditMode/FoliageAllTreesTests.cs` (nuevo), 3 tests:
  - el pino tiene racimos unidos que se achican hacia la punta y no pasan los 8 m;
  - el de la ladera tiene menos racimos;
  - los racimos del CC0 cubren la copa sin salirse.

`Logs/tanda/follaje-todos/PresupuestoFollaje.RunCommand.cs` (no se instala, sin reflexión): cuenta piezas y tris de copa por tipo de árbol y en la ladera, la copa low-poly que dejó de dibujarse y cuántos árboles tienen `FoliageBurn`.

**Compilación offline** contra e55afe19 + suavizado13 + este parche: **Runtime, Editor y Tests EditMode, 0 errores**. El script compila con el stub. No se corrieron tests ni Build (la PC2 no corre Unity).

## Para la PC1 (en orden, un chequeo por paso)
1. Aplicar los dos parches y correr los tests EditMode: `FoliageAllTreesTests` (3) y `MeshSmoothingTests` (5) en verde.
2. **Build del mapa.** En la consola, la línea `[Follaje]` tiene que decir «CC0 con copa de tarjetas: N. Pinos con copa de tarjetas: M.» y «Pinos de la ladera con copa de tarjetas: K».
3. Correr `PresupuestoFollaje.RunCommand.cs` y **anotar sus números en `RESULTADOS_PC1.md`** (se miden en el Quest). Pinos y CC0 tienen que salir con `FoliageBurn` igual a sus piezas de copa.
4. **1 captura** con pinos y un CC0 en primer plano y la ladera atrás: `Docs/Capturas/follaje_todos.png`.
   - Esperado: pinos con falda de hojitas por pisos (no bolas) y ningún árbol con copa facetada.
   - Si el pino queda muy ralo o muy tupido, se ajusta `PineShape` (CardScale o CardsPerBlob).
5. **Quest:** FPS y ms de GPU frente al bosque y mirando la ladera, antes y después. Si no da, aplicar las perillas de arriba en ese orden.
6. **Reacción** (con follaje-reacciona instalado), contra un pino: el viento lo ralea y suelta hojitas, el fuego lo ennegrece y lo pela, y el agua lo hace gotear.

## KNOWN_ISSUES (línea para agregar)
`- KI-2xx (cerrado, follaje-todos): los árboles CC0 Lite y los pinos (también los de la ladera) seguían con la copa low-poly. Ahora llevan tarjetas de Lucio (FoliageAllTrees): el CC0 con racimos sacados de su copa, el pino por pisos siguiendo su falda, y la ladera combinada en 4 piezas. Reaccionan con el FoliageBurn de siempre (menos la ladera, fuera del área jugable).`

## Commit (propuesto)
```
Follaje: CC0 Lite y pinos (valle y ladera) con copa de tarjetas de Lucio

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
Pathspec: `Assets/_Project/Editor/Map/FoliageAllTrees.cs Assets/_Project/Editor/Map/FoliageAllTrees.cs.meta Assets/_Project/Editor/Map/FoliageRollout.cs Assets/_Project/Editor/Map/MapFoliage.cs Assets/_Project/Editor/Map/MapBuilder.cs Assets/_Project/Tests/EditMode/FoliageAllTreesTests.cs Assets/_Project/Tests/EditMode/FoliageAllTreesTests.cs.meta Docs/KNOWN_ISSUES.md Docs/CHANGELOG.md`. Los materiales nuevos (`Materials/Foliage/StylizedFoliage_TreePine_*.mat`), las mallas, la escena y `Art/Generated` salen del Build y los commitea la PC1.

CHANGELOG: «Follaje: todos los árboles con hojas de Lucio. Los CC0 Lite llevan racimos sacados de su copa, los pinos van por pisos siguiendo su falda (hojitas de arbusto en verde frío) y los de la ladera, combinados en 4 piezas. Reaccionan con `FoliageBurn` como el resto (follaje-todos).»
