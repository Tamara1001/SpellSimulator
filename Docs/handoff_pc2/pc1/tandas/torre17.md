# Tanda 17 `torre17`: pastitos flotando en la torre, flores viejas de la torre y piedras de los hechizos de tierra

**Necesita Build del mapa en la PC1** (pasto y macetas de la torre). Además, la roca se ve recién cuando el Build reescribe `SpellRock.mat`.
- **Base:** origin/pc2 **dcd78441** (fetch de hoy).
- **Parche:** `Logs/tanda/torre17/torre17.patch`.
  - Aplica limpio sobre esa base y sobre el árbol de trabajo de la PC2.
  - También aplica limpio **encima de opt-mapa**, que todavía no entró. Se pueden aplicar en cualquier orden.
- No toca post-proceso, sombras ni `RPAsset`. Ni `.unity`, `.prefab`, `.asset` ni `.meta` a mano.

## 1. Pastitos flotando en la torre
Encontré dos causas, y arreglé las dos.

- **Hojas del ambiente (la causa principal).**
  - `World/AmbientLeaves` suelta cada 5–12 s una ráfaga de hojas verdes y amarillas de 14–24 cm, a ~9 m viento arriba del jugador y a 1,5–4 m de altura.
  - No miraba si el jugador estaba en la torre. Las hojas son partículas sin colisión: atraviesan muros y pisos y cruzan las salas del tutorial. Desde adentro se ven como pastitos flotando.
  - El polen y los pétalos (`AmbientMotes`) ya se apagaban dentro de la torre; las hojas no.
  - **Arreglo:** `AmbientLeavesMath.NearTower`. A menos de 12 m del centro de la torre, a cualquier altura, no hay ráfaga:
    - la base llega a 8,2 m;
    - la ráfaga nace a ~9 m;
    - con 12 m no entra ninguna desde afuera.
  - `Shed` (las hojas que suelta un árbol golpeado por el viento) y `Gust` del harness siguen igual.
- **Pasto bajo el talud de la base.**
  - `MapDetails.GrassAllowed` dejaba sin pasto solo 6,5 m alrededor de la torre. El talud de piedra de la base se abre hasta `TowerBuilder.BaseRadius` = 8,2 m.
  - Las matas entre 6,5 y 8,2 m asomaban por la piedra inclinada y por el zaguán de la puerta. Desde las ventanas de la planta baja se veían pinchando la base.
  - **Arreglo:** `MapDetails.TowerGrassClearRadius` = BaseRadius + 0,6 = 8,8 m. Se ve en el próximo Build. Las flores del pasto usan los mismos puntos.
- **Lo que no es:** por el piso no se ve pasto. Adentro de la torre (< 6,4 m) nunca hubo pasto y el piso es macizo. Si después de esto sigue habiendo algo flotando, hace falta una captura con el objeto seleccionado.

## 2. Flores viejas en la torre
- **Lo que dejó piedras-flores14:** cambió las **cabezas** de flor de macetas y macetones por sprites de Lucio (`TowerDecor_FlowerHeads`). El **follaje** seguía siendo de láminas de color de `LowPolyMesh`:
  - 9 hojas-caja por maceta (`TowerDecor.Plant`), en planta baja, piso 1 y piso 2;
  - 9 tallos-caja por macetón de la terraza (`TowerDecor.Planter`).

  Era lo que se veía «low poly».
- **Arreglo:** el follaje de las macetas usa las tarjetas del atlas de hojas de los arbustos de Lucio, con el material compartido `StylizedFoliage_BushLeaf`, el de los arbustos del mapa.
  - Maceta: un racimo central y dos chicos corridos.
  - Macetón: tres racimos bajos a lo largo.
  - Todo va en una sola malla, `TowerDecor_Leaves`, con `FlowerSprites.PlaceLeaves` y la forma `FlowerSprites.PotLeaves`: 12 tarjetas por racimo, sin sombras ni collider.
  - Las macetas conservan su `BoxCollider`. Las cabezas de flor no cambian.
- **Revisado y sin flores 3D:** `TowerBuilder`, `TowerTerrace` (el «florón» es el adorno de bronce del techo) y `TowerProps`.
- **Queda a propósito:** los cuadros de la pared (`TowerDecor`, caso `default`) tienen flores dibujadas. Es una pintura plana, no una flor del mapa.

## 3. Piedras de los hechizos de tierra
Son las rocas de `RockSpell` y las piezas de `EarthShapes` (muro, puente, estacas). Usan las 4 mallas de `RockSpell.MeshFor` y el material del look `Earth`, `SpellRock.mat`, **compartido**.

- **Forma** (`RockSpell.BuildRock`; sigue en 80 triángulos para el collider convexo y es determinista por variante, la red manda solo la variante):
  - **Antes:** era un icosaedro con un radio al azar por vértice (un bollo granulado) y caras planas que brillaban una por una.
  - **Lomos:** 3 lomos suaves en direcciones al azar y un achatado (0,7–0,86 en alto). Quedan un poco de grano y 2–3 **cortes planos**, como las caras de una piedra partida.
  - **Normales:** suaves, salvo en las aristas de más de 50°, que quedan marcadas.
  - **Color de vértice:** gris tibio de poca saturación con variación por vértice y por cara, más claro arriba. El shader lo toma como piedra.
- **Material** (`MapBuilder.ApplySpellRockLook`; el Build lo aplica a `SpellRock.mat` al aplicar el look de las piedras, y `ElementVfxSetup` usa lo mismo):
  - copia `StylizedRock.mat`: textura de piedra con su mapa de normales, tinte marrón `RockBrown` y bandas suaves;
  - casi sin filo de luz (rim 0,05; era 0,55, y de ahí venía el brillo);
  - textura pegada al objeto: `_RockObjectSpace`, nuevo en `StylizedLit`.
- **`_RockObjectSpace`:**
  - **Por qué:** las rocas del mapa son estáticas y usan la textura en espacio mundo. Una roca que se agarra, rueda o se arroja la haría «resbalar».
  - **Cómo:** con el toggle, el triplanar trabaja en espacio local escalado a metros (también sirve para las estacas estiradas) y la normal vuelve por la inversa transpuesta.
  - Las rocas del mapa no lo usan (queda en 0) y no cambian.
- **opt-vfx / opt-romper:**
  - Sigue siendo **un solo material para todos los casts**. Nada crea materiales ni usa `renderer.material`: solo se reescribe el asset en el Build.
  - Las mallas siguen cacheadas, 4 en total.
  - Las partículas de tierra que usan el mismo material tienen color saturado. El shader solo pone piedra en las caras grises, así que quedan igual.

## Archivos
- `Assets/_Project/Scripts/World/AmbientLeaves.cs`: `AmbientLeavesMath.TowerClearRadius`, `NearTower`, y el corte en `Update`.
- `Assets/_Project/Editor/Map/MapDetails.cs`: `TowerGrassClearRadius`, usado en `GrassAllowed`.
- `Assets/_Project/Editor/Map/TowerDecor.cs`: `leafBlobs`. `Plant` y `Planter` ya no hacen hojas-caja. `PlaceLeaves` al final del Build.
- `Assets/_Project/Editor/Map/FlowerSprites.cs`: `PotLeaves` y `PlaceLeaves`.
- `Assets/_Project/Scripts/Output/Bodies/RockSpell.cs`: `BuildRock` (ahora `internal`) y `EdgeAngle`. `Low` y `High` pasan a gris tibio.
- `Assets/_Project/Materials/StylizedLit.shader`: `_RockObjectSpace` (propiedad, CBUFFER y `PaintedRock`).
- `Assets/_Project/Editor/Map/MapBuilder.cs`: `SpellRockMaterialPath`, `SpellRockRim` y `ApplySpellRockLook`, llamado desde `ApplyCelLook` al pasar por `StylizedRock.mat`.
- `Assets/_Project/Editor/ElementVfxSetup.cs`: `RockMaterial()` usa `ApplySpellRockLook`. Si falta `StylizedRock.mat`, cae a los valores viejos con rim bajo.
- `Assets/_Project/Tests/EditMode/Torre17Tests.cs` (nuevo), 4 tests:
  - las hojas no nacen en la torre y sí en la pradera;
  - el radio sin pasto es mayor que el talud;
  - la roca tiene 80 triángulos, medidas de roca, color gris y normales hacia afuera;
  - la roca es determinista por variante.

  Simulé la forma en node (3000 semillas): las normales siempre dan hacia afuera y las medidas entran en los rangos del test.

**Compilación offline** contra origin/pc2 dcd78441 + este parche: **Runtime, Editor y Tests EditMode, 0 errores**. El shader lo compila Unity al instalar: revisar la consola.

**Física:** cambia la **forma de las rocas de tierra** (`RockSpell.MeshFor`, que también usan las piezas de `EarthShapes`). Es el mismo número de triángulos y el mismo tamaño aproximado (radio ~1 por escala), con caras planas de corte y un poco más achatada. El collider convexo sale de esa malla. No cambian mallas de estructuras ni del terreno.

## Commit
```
Torre: sin pastitos flotando (hojas y pasto del talud), macetas con follaje de Lucio y rocas de tierra con forma y material de piedra

- AmbientLeaves: sin ráfagas a menos de 12 m de la torre (las hojas cruzaban muros y pisos del tutorial).
- MapDetails: sin pasto hasta el pie del talud de la base (8,8 m).
- TowerDecor/FlowerSprites: follaje de macetas y macetones con tarjetas de hojas de arbusto de Lucio.
- RockSpell: roca con lomos, cortes planos y normales suaves; gris tibio para la textura de piedra.
- StylizedLit: _RockObjectSpace (piedra pegada al objeto en rocas que se mueven).
- MapBuilder/ElementVfxSetup: SpellRock.mat con el aspecto de StylizedRock, sin brillo (material compartido).
- Torre17Tests (4).

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
Pathspec: `Assets/_Project/Scripts/World/AmbientLeaves.cs Assets/_Project/Editor/Map/MapDetails.cs Assets/_Project/Editor/Map/TowerDecor.cs Assets/_Project/Editor/Map/FlowerSprites.cs Assets/_Project/Scripts/Output/Bodies/RockSpell.cs Assets/_Project/Materials/StylizedLit.shader Assets/_Project/Editor/Map/MapBuilder.cs Assets/_Project/Editor/ElementVfxSetup.cs Assets/_Project/Tests/EditMode/Torre17Tests.cs Assets/_Project/Tests/EditMode/Torre17Tests.cs.meta`. El `.meta` del test nuevo lo crea Unity al importar. Después del Build, sumar también `Assets/_Project/Materials/SpellRock.mat` y la escena.

## Para la PC1 (en orden)
1. Aplicar el parche y esperar a que compile el shader (consola sin errores). Correr `Torre17Tests` (4).
2. **Build del mapa.** Reescribe `SpellRock.mat`, el pasto y `TowerDecor`.
3. **Torre, tutorial:** recorrer las tres salas 1–2 minutos (las ráfagas salen cada 5–12 s).
   - Esperado: ninguna hoja ni pastito flotando adentro, y nada asomando por el talud desde las ventanas de la planta baja.
   - 1 captura: `Docs/Capturas/torre17/torre_interior.png`.
4. **Macetas:** planta baja (bajo las ventanas) y terraza.
   - Esperado: follaje de hojas de Lucio, sin láminas de color.
   - 1 captura: `Docs/Capturas/torre17/macetas.png`.
5. **Rocas de tierra:** lanzar una roca simple, un muro (columna) y estacas. Agarrar y girar una roca.
   - Esperado: marrón con textura de piedra, mate, con forma de roca partida. La textura no resbala al girarla.
   - 1 captura de cerca: `Docs/Capturas/torre17/rocas_tierra.png`.

## KNOWN_ISSUES / CHANGELOG
- **CHANGELOG:**
  - Torre: las hojas del ambiente ya no cruzan la torre (se veían como pastitos flotando en el tutorial) y no crece pasto bajo el talud de la base.
  - Las macetas tienen follaje de Lucio.
  - Las rocas de los hechizos de tierra tienen forma de piedra partida y el material de las piedras del mapa, mate y con la textura pegada a la roca.
- **KNOWN_ISSUES:**
  - Las hojas de ambiente pueden cruzar otras estructuras (cabañas, Archivo) porque son partículas sin colisión. Solo se cortaron en la torre.
  - Las jardineras de las cabañas (piedras-flores14) tienen cabezas de Lucio, pero no revisé si su follaje sigue siendo de láminas.
