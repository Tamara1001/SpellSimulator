# Tanda 14 `piedras-flores14`: piedras marrones y mates, flores viejas a sprites y flores que se queman

**Necesita Build del mapa en la PC1.**
- **Base:** origin/pc2 **e55afe19 + `suavizado13` + `follaje-todos`**. webgl-marcos ya está en e55afe19.
- **Instalar en orden:**
  1. `Logs/tanda/suavizado13/suavizado13.patch`
  2. `Logs/tanda/follaje-todos/follaje-todos.patch`
  3. `Logs/tanda/piedras-flores14/piedras-flores14.patch`

  Los tres aplican limpio en ese orden.
- No toca post-proceso, sombras ni `RPAsset`, y tampoco el código de física: `FoliageBurn`, `FlammableSetup` y `GrassFire` quedan igual.

## 1. Piedras: material y forma
- **Por qué brillaban:** `StylizedLit` **no tiene smoothness ni specular**. El brillo de la roca era:
  - el borde de luz recortado (rim, 0,28, corte duro);
  - la textura de piedra gris clara a pleno sol, con dos bandas de luz duras.
- **Material** (`StylizedRock.mat`, lo pone el Build en `ApplyCelLook` → `ApplyRockLook`; nada a mano):
  - **La misma textura de piedra con su mapa de normales** (`tex_stone_01_albedo` / `_normal`), teñida de **marrón** con la propiedad nueva `_RockTint` (0,74; 0,60; 0,47): queda un poco más oscura.
  - **Menos brillo:**
    - rim de 0,28 a 0,10, y sharpness de 1 a 0,35 (suave, sin el filo blanco);
    - bandas de luz menos duras (softness de 0,06 a 0,14).
  - Las grietas del mapa de normales, un poco más marcadas (strength de 0,7 a 0,9): con las normales suaves, las caras ya no hacen el relieve.
  - El tinte vale para todo lo que usa el material de roca: rocas sueltas, peñascos, menhires y santuario. El musgo queda verde.
- **Forma:**
  - **Rocas sueltas de la pradera** (`Rock_0..3`, 45 rocas): pasan de 32 a **128 caras** (octaedro subdividido dos veces). Con las normales suaves de suavizado13 se ven redondeadas. Siguen entrando en el collider convexo (menos de 256 caras): +96 tris por malla, unos +4,3k en el mapa.
  - Menos variación de tono por cara (12 % → 5 %): las caras ya no se leen como baldosas.
  - **Piedras para tirar del jardín de viento** (`WindGarden_Rock_0..5`): eran dos cajas encimadas; ahora son una roca de verdad (32 caras) con el material de roca. Entran en el mismo `BoxCollider`, y el `Movable`, el peso y el respawn no cambian.
- **Suavizado** (sumado a `MeshSmoothing.Rules`): `WindGarden_Rock_` a 65° y `Struct_FireField` a 60° (piedras del círculo de la fogata).

## 2. Flores viejas → sprites de Lucio
Las flores con el modelo viejo (un conito o un cubito de color) estaban en tres lugares:
- **Torre:** las macetas de los pisos (`TowerDecor.Plant`, 3 flores cada una).
- **Terraza:** los macetones (`TowerDecor.Planter`, 9 cada uno).
- **Cabañas:** la jardinera bajo la ventana de cada una (`MapStructures.Cabin`, 7 flores).

Ahora:
- **Tallos y hojas:** siguen en la malla.
- **Cabezas:** son tarjetas del atlas de flores de Lucio, del mismo grupo de color que la flor vieja (rosa → rosas/rojas, amarilla → blancas, violeta → azules). Usan el material de las flores del pasto.
- **Dónde quedan:**
  - torre: una pieza (`TowerDecor/TowerDecor_FlowerHeads`);
  - cabañas: una por cabaña (`Struct_Cabin_N/FlowerHeads`), sin sombra.
- Lo arma `FlowerSprites` (nuevo).
- Las flores pintadas del tapiz de la torre (`Disc`) no son flores 3D: quedan como están.

**Si la PC1 ve otras flores viejas, anotá dónde y qué objeto son.** Las del pasto ya eran sprites desde follaje-lucio.

## 3. Las flores nuevas no se prendían fuego
- **Causa:**
  - El incendio de pasto (`GrassFire`) no prende objetos: pinta un mapa global de quemado (`_GrassBurnTex`, keyword global `_GRASS_BURN`).
  - `StylizedLit` lo lee y por eso el pasto y el suelo se vuelven ceniza.
  - Las flores nuevas usan **`StylizedFoliage`**, que no lo leía, así que quedaban de colores sobre el pasto quemado. Eso incluye las cabezas del pasto, los manchones de flores y ahora las de la torre.
- **Arreglo, solo shader y material:**
  - `StylizedFoliage` (pase principal) compila `_GRASS_BURN` y tiene una propiedad nueva, `_GroundBurn`. Con `_GroundBurn = 1`, donde el pasto se quemó, la flor se tuesta y **se consume**: cada tarjeta a su ritmo, con el mismo borde orgánico que la ceniza del suelo. Solo pasa cerca del piso (menos de 1 m).
  - `BurntGround.hlsl` suma la función `GrassBurnAmount`; `ApplyBurntGround` queda igual.
  - **Solo el material de las flores** lleva `_GroundBurn = 1` (`FoliagePrototype.EnsureMaterials`). Copas y arbustos siguen quemándose con su `FoliageBurn`, así que el pasto quemado no les recorta la parte de abajo.
  - Las flores de los arbustos ya se ennegrecían con su arbusto (`FoliageBurn`): no cambian.
- **Coordinación con física:** no toqué su código. Lo que cambia para ellos:
  - una variante más del shader de follaje (`_GRASS_BURN`, solo en el pase principal);
  - la función nueva en `BurntGround.hlsl`.

  Si querés que además una flor prenda el pasto, eso es de `GrassFire` y no lo toqué.
- **Límite:** las flores consumidas no tienen sombra (las flores no proyectan), así que no queda nada colgando. Con depth priming quedaría su profundidad, pero son de 10–14 cm y no se nota.

## Archivos
`Logs/tanda/piedras-flores14/piedras-flores14.patch`:
- `Assets/_Project/Materials/StylizedLit.shader`: `_RockTint`, que multiplica la piedra.
- `Assets/_Project/Materials/StylizedFoliage.shader`: `_GroundBurn` y `_GRASS_BURN` en el pase principal.
- `Assets/_Project/Materials/BurntGround.hlsl`: `GrassBurnAmount`.
- `Assets/_Project/Editor/Map/MapBuilder.cs`: `RockShape` (subdivisiones y escala) y `ApplyRockLook`.
- `Assets/_Project/Editor/Map/MeshSmoothing.cs`: 2 reglas.
- `Assets/_Project/Editor/Map/MapWindGarden.cs`: las piedras para tirar, con forma de roca y material de roca.
- `Assets/_Project/Editor/Map/TowerDecor.cs`: las flores de macetas y macetones, a sprites.
- `Assets/_Project/Editor/Map/MapStructures.cs`: las flores de la jardinera de las cabañas, a sprites.
- `Assets/_Project/Editor/Map/FoliagePrototype.cs`: `_GroundBurn = 1` en el material de flores.
- `Assets/_Project/Editor/Map/FlowerSprites.cs` (nuevo).
- `Assets/_Project/Tests/EditMode/PiedrasFloresTests.cs` (nuevo), 3 tests:
  - la roca tiene 32 y 128 caras;
  - las reglas nuevas de suavizado;
  - los grupos de color.

**Compilación offline** contra e55afe19 + suavizado13 + follaje-todos + este parche: **Runtime, Editor y Tests EditMode, 0 errores**.
- Los shaders no se pueden compilar offline: los compila Unity al instalar. Revisar la consola.

**Física:** cambian `Struct_Cabin_*` (salen los 7 cubitos de las flores; los colliders quedan igual), `Struct_FireField` (solo normales) y las 6 piedras para tirar (`WindGarden_Rock_*`: otra malla, el mismo `BoxCollider` y el mismo `Movable`).

## Para la PC1 (en orden, un chequeo por arreglo)
1. Aplicar los tres parches en orden y esperar a que compilen los shaders: sin errores en la consola. Tests EditMode: `PiedrasFloresTests` (3), `MeshSmoothingTests` (5) y `FoliageAllTreesTests` (3) en verde.
2. **Build del mapa.**
3. **1 captura de piedras:** rocas sueltas y un peñasco al sol, en `Docs/Capturas/piedras14.png`.
   - Esperado: marrones, mates, redondeadas, con las grietas de la textura y sin el filo blanco del borde.
   - Si quedan muy oscuras o muy rojas, se ajusta `_RockTint` en `ApplyRockLook`.
4. **Flores:** mirar una maceta de la torre, un macetón de la terraza y la jardinera de una cabaña: las cabezas tienen que ser sprites, sin cubitos.
5. **Fuego**, en Play: prender el pasto en un manchón de flores (marca de fuego en el suelo). Las flores se tuestan y desaparecen con el pasto, y no quedan de colores sobre la ceniza. **1 captura:** `Docs/Capturas/flores_quemadas.png`.
6. Si aparecen más flores viejas, anotá dónde en `RESULTADOS_PC1.md`.

## KNOWN_ISSUES (líneas para agregar)
- `- KI-2xx (cerrado, piedras-flores14): las piedras se veían muy brillantes (rim recortado y textura gris clara; StylizedLit no tiene specular). Ahora la misma textura con normales va teñida de marrón (_RockTint), con rim bajo y bandas suaves, y las rocas sueltas tienen 128 caras con normales suaves.`
- `- KI-2xx (cerrado, piedras-flores14): las flores nuevas (StylizedFoliage) no se quemaban con el pasto: no leían el mapa de quemado de GrassFire. Con _GroundBurn = 1 (solo el material de flores) se tuestan y se consumen donde se quemó el pasto.`
- `- KI-2xx (cerrado, piedras-flores14): macetas y macetones de la torre y jardineras de las cabañas tenían flores viejas (conitos y cubitos). Ahora son sprites de Lucio (FlowerSprites).`

## Commit (propuesto)
```
Piedras marrones y mates con más caras, flores viejas a sprites y flores que se queman con el pasto

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
Pathspec: `Assets/_Project/Materials/StylizedLit.shader Assets/_Project/Materials/StylizedFoliage.shader Assets/_Project/Materials/BurntGround.hlsl Assets/_Project/Editor/Map/MapBuilder.cs Assets/_Project/Editor/Map/MeshSmoothing.cs Assets/_Project/Editor/Map/MapWindGarden.cs Assets/_Project/Editor/Map/TowerDecor.cs Assets/_Project/Editor/Map/MapStructures.cs Assets/_Project/Editor/Map/FoliagePrototype.cs Assets/_Project/Editor/Map/FlowerSprites.cs Assets/_Project/Editor/Map/FlowerSprites.cs.meta Assets/_Project/Tests/EditMode/PiedrasFloresTests.cs Assets/_Project/Tests/EditMode/PiedrasFloresTests.cs.meta Docs/KNOWN_ISSUES.md Docs/CHANGELOG.md`. `StylizedRock.mat`, `StylizedFoliage_Flowers.mat`, la escena y `Art/Generated` salen del Build y los commitea la PC1.

CHANGELOG: «Piedras marrones y mates (la misma textura con normales teñida con `_RockTint`, rim bajo y bandas suaves) y rocas sueltas de 128 caras con normales suaves; las piedras para tirar del jardín de viento, con forma de roca. Las flores de las macetas de la torre y las jardineras de las cabañas pasan a sprites de Lucio (`FlowerSprites`), y las flores nuevas se tuestan y se consumen con el pasto quemado (`StylizedFoliage` lee el mapa de `GrassFire`) (piedras-flores14).»
