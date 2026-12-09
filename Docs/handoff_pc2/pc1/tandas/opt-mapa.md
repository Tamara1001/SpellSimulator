# `opt-mapa` (optimización, fase A): A7 pinos de la ladera y LeafLoose sin sombra, A8 Read/Write solo donde se lee

**Necesita Build del mapa** (PC1 o coordinador, el que llegue primero).
- **Base:** origin/main **dcd78441**.
- **Parche:** `Logs/tanda/opt-mapa/opt-mapa.patch`. Aplica limpio en el repo y no se pisa con `arbustos-fijos`.
- No toca post-proceso, sombras globales, `RPAsset`, `GraphicsQualityApplier` ni código de runtime: todo pasa en el Build.

## A7: pinos de la ladera y hojas sueltas (auditoría de render, n.º 2 y n.º 3)
- **Pinos de la ladera** (`MapBuilder.BuildMountainPines` y `FoliageAllTrees.MountainCrowns`):
  - Pasan de 4 piezas a **24 sectores por ángulo** (`MountainPineSectors`), de unos 20 m cada uno. La cámara descarta los de atrás.
  - Troncos y copas de tarjetas: **sin sombra, ni proyectada ni recibida** (`MapBuilder.NoShadows`). Están a más de 66 m, y la sombra llega a 20 m en Quest y a 60 m en PC.
- **Sin tinta lo lejano:**
  - Material nuevo **`Stylized_SinTinta.mat`**: es una copia de `Stylized.mat` con el pase `InkOutline` (LightMode `SRPDefaultUnlit`) deshabilitado. El Build lo copia y lo actualiza (`FarMaterial`, y entra al look cel de `SetupLighting`).
  - Lo usan los troncos de los pinos de la ladera y el cordón lejano (`FarRange`).
  - Visualmente no cambia nada: a esa distancia el ancho de la tinta ya era 0 (`_OutlineFadeDist` 12–40 m), pero el pase se dibujaba igual.
  - Las copas de tarjetas usan `StylizedFoliage`, que nunca tuvo tinta.
- **`LeafLoose` sin sombra**, en todos los árboles (`FoliageAllTrees.LooseWithoutShadows`, después de `MapFoliage.Build`). `LeafCards` sigue proyectando, así que la copa sigue haciendo su sombra.
- **Nombres:** las piezas siguen siendo `MountainPines_N` (ahora N = 0..23, solo las que tienen pinos) con su hijo `Crowns`. Ningún código de runtime ni test usaba los nombres de 4 cuadrantes. `GraphicsQualityFoliage` no los maneja.

## A8: Read/Write apagado en las mallas generadas que nadie lee (auditoría de texturas, H1)
**Dónde se decide:** no en `MapBuilder.SaveMesh`. Ahí todavía no se sabe a qué objeto va la malla ni qué componentes va a tener, porque `FlammableSetup`, `InteractionSetup` y `MovablesSetup` los agregan después, y hay un segundo `SaveMesh` en `FoliagePrototype`. Por eso es una clase nueva, **`MeshReadability`**, con dos pasos:
1. **Al empezar el Build:** `RestoreAll()` vuelve a prender Read/Write en todo `Art/Generated`. Varios pasos releen mallas ya guardadas, así el Build sigue siendo repetible.
2. **Al final, antes de guardar la escena:** `Apply(scene)` recorre la escena y decide malla por malla.
   - Las de la lista blanca quedan legibles; el resto de las mallas de `Art/Generated` que usa la escena pasan a `m_IsReadable: 0`.
   - Se cambia por `SerializedObject`: los vértices quedan en el asset, sin reflexión.
   - No toca mallas fuera de `Art/Generated` ni las que la escena no usa.

El log del Build dice cuántas y cuántos MB quedan de cada lado (`[Legibles] …`). Hay dos menús:
- `SpellSimulator/Map/Estimar mallas legibles`: solo cuenta, sobre la escena abierta.
- `SpellSimulator/Map/Mallas generadas legibles (todas)`: vuelve atrás hasta el próximo Build.

### Mallas que quedan legibles y por qué
Revisé todo `Scripts/` buscando lecturas de malla (`vertices`, `triangles`, `normals`, `colors`, `uv`, `Get*`, `isReadable`, `sharedMesh =` en colliders, forma de partículas, `CombineMeshes`, `Physics.BakeMesh`, `AddComponent<MeshCollider/Breakable/DrawingCanvas>`). Las que leen mallas de la escena son estas:

| Motivo | Qué mallas | Quién lee |
|---|---|---|
| **suelo** | La del objeto con `GroundSurface`/`SoftGround`/`BlockTerrainZone` (`Terrain`) | `SoftGround.Setup`: copia vértices, colores y UV y arma los trozos del collider. `BlockTerrainZone` también. |
| **Breakable** | La `MeshFilter` de cada objeto con `Breakable` (cristal de la terraza y lo que arma el Build) | `Breakable.Cut` lee vértices y triángulos. Sin Read/Write avisa y no rompe. |
| **puesto del bazar** | `Restocker/*/Frame` | `StructureBreak.Setup` le pone `Breakable` en runtime **solo si** la malla es legible. |
| **DrawingCanvas** | La `MeshFilter` de los lienzos de la escena (papeles, cuadernos, plantillas) | `DrawingCanvas.Awake` lee `mesh.normals`. `CanvasJoinSystem` reusa la malla del lienzo de origen. |
| **MeshCollider** | Todas las `sharedMesh` de `MeshCollider` | Con **«Prebake Collision Meshes» apagado** (`bakeCollisionMeshes: 0`), Unity cocina los colliders **al cargar la escena** y necesita la copia de CPU. También los clones de plantillas (sellos, tiers, respawn) y cualquier cambio de escala. |
| **fuego** | La malla del primer `MeshRenderer` de cada `ElementReactive`, el activo y también el primero aunque esté inactivo | `BurnEffect.Create` emite las llamas desde esa malla. Si no es legible, salen de una caja: no se rompe, pero se ve peor. |

**Lo que no hace falta que sea legible:**
- Copias por referencia (`OutlineHighlight`, `AimOutline`, `UnderwaterView`, `BrushbuddyHat`, `RuneVisuals`: solo asignan `sharedMesh` a otra `MeshFilter`) y los `bounds`, que no necesitan Read/Write.
- Mallas que el código arma en runtime: `RockSpell`, `CrystalSpell`, `EarthShapes`, `WaterMeshes`, `Inscribable`, `TutorialExercise`, `LabWindVisual`, `AmbientMeshes`, `GroundMarks`, el grimorio.
- `GrassFire` y `FoliageBurn`: no leen mallas.
- `VrFloatingHands` usa el FBX de brazos, que no es generado.
- Las herramientas del Editor (harness, capturas) no leen vértices de la escena en Play.

### Cuánto se ahorra
- **No se puede medir sin Build.** El ahorro real lo dice la línea `[Legibles]` del log del Build.
- **Lo que más pesa del lado legible:** la regla de `MeshCollider` deja legibles las estructuras con collider de malla (torre, archivo, cabañas, peñascos) y el terreno.
- **Lo que se libera:** pasto, flores, follaje de tarjetas, pinos de la ladera, `FarRange`, decoración de la torre y todo lo que no tiene collider de malla ni reacciona.
- **Propuesta (no la apliqué, es de ProjectSettings):** con «Prebake Collision Meshes» prendido, los colliders estáticos de escala fija dejarían de necesitar Read/Write. Ahí la regla de `MeshCollider` se podría limitar a lo que se clona, se escala o se rompe. Antes hay que medir el tiempo de carga y el tamaño del build.

### Riesgo y cómo se nota si algo quedó afuera
- **En el Editor no se ve:** en el Editor la malla sigue accesible igual. Hay que probar en una build (PC alcanza) o con el «Estimar».
- **Síntomas en la build:**
  - «Not allowed to access vertices/normals on mesh …» en el log del jugador;
  - un objeto que no se rompe («[Romper] … la malla no es legible»);
  - fuego que sale de una caja;
  - suelo blando que no se hunde.
- **Arreglo si pasa:** agregar el caso a `MeshReadability.ReasonFor` y volver a hacer el Build.

## Archivos
`Logs/tanda/opt-mapa/opt-mapa.patch`:
- `Assets/_Project/Editor/Map/MapBuilder.cs`:
  - `MountainPineSectors`, `MountainPineSector`, `FarMaterial` (`Stylized_SinTinta.mat`) y `NoShadows`;
  - pinos de la ladera y `FarRange` con el material sin tinta y sin sombra;
  - llama a `RestoreAll` al empezar, a `LooseWithoutShadows` y a `MeshReadability.Apply` antes de guardar.
- `Assets/_Project/Editor/Map/FoliageAllTrees.cs`: `MountainCrowns` con N sectores y sin sombra, y `LooseWithoutShadows`.
- `Assets/_Project/Editor/Map/MeshReadability.cs` (nuevo): lista blanca, `RestoreAll`, `Apply` (y su modo estimar), `Bytes` y los dos menús.
- `Assets/_Project/Tests/EditMode/OptMapaTests.cs` (nuevo), 2 tests:
  - sectores entre 16 y 32, todos usados;
  - motivos de la lista blanca.

**Compilación offline** contra origin/main dcd78441 + este parche: **Runtime, Editor y Tests EditMode, 0 errores.**

**Física:** no cambia ningún collider. Las mallas con `MeshCollider` quedan legibles igual que antes. Los pinos de la ladera no tienen collider.

## Para la PC1 o el coordinador (después del Build)
1. Tests EditMode: `OptMapaTests` (2) en verde.
2. Log del Build:
   - `[Legibles] N mallas generadas en la escena; sin Read/Write: … MB; legibles: …`: anotá los MB en RESULTADOS;
   - `[Follaje] … LeafLoose sin sombra`;
   - «Pinos de la ladera … en N piezas, sin sombra».
3. Frame Debugger, pase `MainLightShadow`: no aparecen `MountainPines_*` ni `LeafLoose`. Pase `SRPDefaultUnlit`: no aparecen `MountainPines_*` ni `FarRange`.
4. **En una build de PC**, una pasada corta. Tiene que salir todo sin «Not allowed to access» en el log:
   - romper el cristal de la terraza y un puesto del bazar;
   - prender fuego un arbusto o una caja (las llamas salen de la forma, no de una caja);
   - un golpe de tierra en el pasto (suelo blando);
   - dibujar en un papel y unir dos lienzos.
5. Quest (cuando se mida la fase A): OVR Metrics, GPU parado en el Nexo mirando a la ladera, antes y después.

## KNOWN_ISSUES / CHANGELOG
- CHANGELOG: «Optimización A7/A8 (opt-mapa): los pinos de la ladera van en 24 sectores, sin sombra y sin el pase de tinta (`Stylized_SinTinta.mat`, también el cordón lejano); las hojas sueltas no proyectan sombra. Read/Write queda solo en las mallas generadas que el juego lee (suelo, rompibles, lienzos, colliders de malla y forma del fuego; `MeshReadability`), el resto se apaga al final del Build.»
- KNOWN_ISSUES: `- KI-2xx (abierto, opt-mapa): Read/Write se apaga por lista blanca (MeshReadability.ReasonFor). Si un sistema nuevo lee mallas de la escena en runtime, hay que sumarlo ahí; en la build se nota con «Not allowed to access … on mesh».`

## Commit (propuesto)
```
Optimización del mapa: pinos de la ladera en sectores, sin sombra ni tinta; Read/Write solo en las mallas que se leen

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
Pathspec: `Assets/_Project/Editor/Map/MapBuilder.cs Assets/_Project/Editor/Map/FoliageAllTrees.cs Assets/_Project/Editor/Map/MeshReadability.cs Assets/_Project/Editor/Map/MeshReadability.cs.meta Assets/_Project/Tests/EditMode/OptMapaTests.cs Assets/_Project/Tests/EditMode/OptMapaTests.cs.meta Docs/CHANGELOG.md Docs/KNOWN_ISSUES.md`. `Stylized_SinTinta.mat`, la escena, `Art/Generated` y `MapBaseline.json` salen del Build.
