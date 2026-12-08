# Tanda 11 `follaje-lucio`: el follaje de Lucio sale del Build (va después de espejo11)

**Necesita Build en PC1: sí, uno.** Base: HEAD a021bac2 (pc2, con el merge de Lucio 9865ded2). Instalar con `git apply Logs/tanda/follaje-lucio/follaje-lucio.patch`; aplica limpio.

## Qué pasaba
El follaje de Lucio eran menús que se corrían a mano sobre una escena ya armada, y cada `MapBuilder.Build` lo borraba.
- **FoliageRollout** necesitaba los robles modelo «Oak 1/2/3» ajustados a mano en la escena de Lucio. Además, al terminar los renombraba a «Oak», así que no se podía volver a correr.
- **FoliagePrototype** traía los arbustos, las flores y las cabezas de flor del pasto, y además reimportaba el arte desde `E:/…` (la carpeta del artista).

## Qué cambia
1. **Los robles modelo pasan a datos** (`FoliageRollout.ModelOaks`), sacados de la escena de Lucio en bdf1c3c7 (el último commit donde todavía se llamaban `Oak 1/2/3`).
   - La copa de cada modelo es la receta de Lucio (`FusionCrown`, forma 0/1/2). Lo que él ajustó a mano es la bajada y la escala de las dos partes:

   | Modelo | Tronco | Copa (`LeafCards`) | Hojas sueltas (`LeafLoose`) |
   |---|---|---|---|
   | Oak 1 | 0 | sin cambios | bajadas 0,71 m |
   | Oak 2 | 1 | bajada 0,34 m | bajadas 0,34 m |
   | Oak 3 | 1 | (−0,064; +0,393; +0,032) m, ×0,764 | (−0,153; +0,137; −0,004) m, ×0,751 |

   - **Tintes:** son los 4 de Lucio (neutro, cálido, frío y oscuro), sobre hojas de roble o de arbusto (30 %), en los 16 materiales de `Materials/Foliage/`. Ya estaban en código.
   - **Mallas:** usa `Art/Generated/Foliage/OakCards_F0/1/2` y `OakLoose_F*`, que están en el repo. Si faltan, las genera con la misma receta.
   - **«Oak 2 (1)»** es un roble que Lucio agregó a mano: un duplicado del Oak 2, más alto que ancho, en (−11,49; −18,69). El Build lo planta como `Oak_Lucio`, salvo que ahí haya otro árbol a menos de 3 m o algo con colisión; en ese caso lo avisa en el log.
2. **`MapBuilder.Build()` arma el follaje** con `MapFoliage.Build(map)`. Va después de todo lo que tiene colisión y antes de `InteractionSetup` y `FlammableSetup`. Cada paso rehace lo suyo, así que se puede repetir:
   1. **Materiales StylizedFoliage:** usa las texturas que ya están en el proyecto, sin pasar por la carpeta del artista.
   2. **Robles:** pasan a copa de hojas con la misma semilla por posición que el menú, así que salen igual que en la escena de Lucio. Después se planta el roble extra, el abedul de prueba (tinte cálido) y los demás abedules.
   3. **Arbustos y flores:** 8 de muestra junto al lago, 14 grupos por el mapa, ~70 manchones de flores y cabezas de flor de sprite en los `GrassChunks` (`FoliagePrototype.BushesAndFlowers`).
   4. **Inflamable:** lo pone `FlammableSetup.Apply()`, que ya llama a `SetupFoliage`, con los arbustos que arden y las copas que se ennegrecen.
3. **Robles CC0 Lite (arte-mapa5) y pinos:** no se tocan. Antes el filtro era `StartsWith("Oak_")` + `int.Parse`, que con otra malla habría reventado. Ahora `FoliageRollout.TryVariant` acepta solo `Oak_N` y `Birch_N`. Los CC0 se llaman `Cc0Tree_N`.
4. **Los menús de Lucio siguen andando:**
   - *Foliage Rollout* con modelos de la escena, si el artista vuelve a ajustar alguno a mano.
   - *Foliage Prototype* para reimportar el arte desde su carpeta.
   - *Todos los abedules*.

**Diferencias con la escena de Lucio:**
- Él había movido a mano el Oak 1. `MapLayout` no sigue a los árboles, así que esa posición no se conserva: el roble queda donde lo pone el Build.
- Los tres robles que eran modelo ahora pasan por la conversión como los demás, con modelo y tinte según su posición. Antes conservaban el material sin tinte.

## Presupuesto (Quest): medido en la escena final de Lucio (1f5e7518), para comparar
| Parte | Renderers | Tris |
|---|---|---|
| Copas de robles (`OakCards` + `OakLoose`) | 30 + 30 | 5 388 + 4 960 |
| Copas de abedules (`BirchCards` + `BirchLoose`) | 13 + 13 | 2 652 + 2 184 |
| Arbustos: cuerpo, tarjetas, sueltas y flores | 73 + 73 + 73 + 17 | 16 352 + 2 628 + 884 + 482 |
| Manchones de flores | 3 | 2 564 |
| Cabezas de flor del pasto (sprites) | 30 | 842 |
| **Total nuevo** | **~355** | **~39 000** |

- Los `GrassChunks` ya existían y siguen siendo 30. Sin las cabezas 3D (que ahora son sprites) suman 17 772 tris.
- Las copas low-poly que se reemplazan eran ~43 × ~100 tris.
- Hay **unos 22 materiales** de follaje, todos del mismo shader y con instancing.
- **Draw calls:** cerca de 355 renderers más antes del SRP Batcher. Las copas y los arbustos **proyectan sombra**, así que entran también en la pasada de sombras.
- **Para el Quest es mucho:** el mapa estaba en ~54k tris con arte-mapa5 y esto lo lleva a **~93k**, y suma cientos de renderers.
  - Lo más pesado es el cuerpo de los arbustos (224 tris cada uno).
  - Lo más barato de sacar es la sombra del follaje en el Quest, y después los grupos de arbustos.
  - No lo recorté sin medir: lo decide la PC1 con los números de abajo.

## Archivos
`Logs/tanda/follaje-lucio/follaje-lucio.patch`:
- `Editor/Map/FoliagePrototype.cs`: `EnsureMaterials`, `BushesAndFlowers` y `PrototypeNear` salen del `Build` del menú, sin cambiar la lógica ni las semillas.
- `Editor/Map/FoliageRollout.cs`: `ModelOaks`, el roble extra, `TryVariant`, `BuildFromData` y `Convert`, este último compartido con el menú. Los modelos van como plantillas (malla + bajada + escala).
- `Editor/Map/MapFoliage.cs` (nuevo): el paso del Build.
- `Editor/Map/MapBuilder.cs`: 1 línea.
- `Tests/EditMode/FoliageRolloutTests.cs` (nuevo): los datos de los tres modelos, y que `TryVariant` deja afuera a los CC0, a los pinos y a los nombres raros.

`Logs/tanda/follaje-lucio/Follaje.RunCommand.cs` (no se instala): el chequeo para después del Build. Sin `System.Reflection` y con rutas relativas.

Compilación offline contra HEAD a021bac2 con el parche: **Runtime, Editor y Tests EditMode, 0 errores**. El chequeo compila con el stub.

## Para la PC1 (en orden; después de espejo11)
1. `git apply` del parche y esperar la compilación. Tests EditMode: `FoliageRolloutTests` (2) en verde, y los de Lucio (`FoliageCardsTests`, `FoliageBurnTests`) siguen en verde.
2. `MapBuilder.Build`. En la consola tiene que salir `[Follaje] Robles convertidos: N (… copias de modelo, … con la receta del Oak 2, …) Roble extra… Abedul de prueba… Abedules convertidos… Arbustos: 8 … Grupos de arbustos: 14 … Flores: … GrassChunks: … cabezas`. Si sale «faltan texturas del follaje», avisame.
3. Correr `Logs/tanda/follaje-lucio/Follaje.RunCommand.cs` (Unity_RunCommand, en edición). **Esperado:**
   - (1) todos los robles y abedules low-poly con copa, «CC0 con LeafCards: 0» y el roble extra plantado (o la razón);
   - (2) unos 73 arbustos y 30/30 chunks;
   - (3) unos 355 renderers y ~39k tris; **anotar los números exactos**;
   - (4) unos 43 inflamables y todos los arbustos con FoliageBurn.
   - **2 capturas** en `Docs/Capturas/follaje_lucio/`: `robles_lago.png` y `pradera.png`. Compararlas con lo que ve Lucio en su escena.
4. **Quest** (cuando haya build): los fps en la pradera mirando al lago, con y sin el follaje. Si no llega a 72, avisame con los números del paso 3 y recorto, empezando por la sombra del follaje en el Quest.
5. Commit: el parche, la escena, `Art/Generated/Foliage/` (las mallas del Build: `OakCards_G*`, `Bush*`, `FlowerField_*`, `GrassFlowerHeads_*`, `*_NoHeads`, `Birch*`), `Materials/Foliage/` y `Materials/StylizedFoliage_*.mat` si cambiaron, y las capturas.

## Commit (propuesto)
```
Mapa: el follaje de Lucio sale del Build (robles modelo como datos, arbustos, flores y abedules en MapBuilder)

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
Pathspec: `Assets/_Project/Editor/Map/FoliagePrototype.cs Assets/_Project/Editor/Map/FoliageRollout.cs Assets/_Project/Editor/Map/MapFoliage.cs Assets/_Project/Editor/Map/MapFoliage.cs.meta Assets/_Project/Editor/Map/MapBuilder.cs Assets/_Project/Tests/EditMode/FoliageRolloutTests.cs Assets/_Project/Tests/EditMode/FoliageRolloutTests.cs.meta Assets/_Project/Art/Generated/Foliage Assets/_Project/Materials/Foliage Docs/Capturas/follaje_lucio/` (más la escena del Build).

CHANGELOG: «Mapa: el follaje de tarjetas de Lucio sale del Build (`MapFoliage`): robles con copa de hojas desde los datos de sus robles modelo (bajada y escala que ajustó a mano), su roble extra, abedules, arbustos, flores y cabezas de flor del pasto; los CC0 Lite no se tocan. Ya no se pierde al regenerar el mapa (follaje-lucio).»
