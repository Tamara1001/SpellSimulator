# Tanda 18 `cueva-tierra18`: interior de la cueva y peso de los hechizos de piedra

**Necesita Build del mapa en la PC1** (la cueva). Las rocas de tierra no lo necesitan: es código de juego.
- **Base:** origin/pc2 **4853a7fa** (fetch de hoy, ya trae opt-mapa) **+ torre17**, que todavía no entró.
- **Parche:** `Logs/tanda/cueva-tierra18/cueva-tierra18.patch`. **Se aplica después de `torre17.patch`**, porque toca las mismas rocas. Probado: los dos aplican limpio en orden sobre 4853a7fa.
- No toca post-proceso, sombras ni `RPAsset`, ni `.unity`, `.prefab`, `.asset` o `.meta` a mano.
- Los cristales de la cueva quedan como están (los hace ambiente-vivo). Solo dejo el piso plano y sin piedras alrededor de los 4 racimos actuales.

## 1. Interior de la cueva (`MapStructures.Cave` + `CaveInterior.cs`, nuevo)
**Por qué se veía feo:**
- Adentro, lo que se veía eran las mismas cajas de los colliders: paredes, techos y losa con un gris plano (`CaveWall`).
- Usaba el material liso de las estructuras, sin la textura de piedra.
- Tenía una sola luz, que no llegaba a los rincones.

**Qué cambia:**
- **Las cajas siguen chocando, pero no se ven.** Paredes y techos pasan de `Solid` a `Col`, así que la colisión es exactamente la misma.
  - Solo se sigue dibujando la losa del piso, porque sus costados asoman bajo la boca.
- **Paredes con forma de roca.** `CaveInterior.Shell` arma un tubo que sigue el hueco de las cajas:
  - la sección es una superelipse, casi rectangular con las esquinas redondeadas;
  - la cámara mide 3,2 m de medio ancho y 3,3 m de alto, y el pasillo 1,2 m y 2,7 m;
  - el fondo es cóncavo.
  - **Abollado:** ruido fractal casi siempre hacia afuera, de -8 cm a +32 cm. La roca visible queda sobre el collider o detrás, así que no se puede caminar «adentro» de la pared (a lo sumo se mete 8 cm). En el pie nunca entra.
  - Son caras planas (low poly) y el suavizado de `MeshSmoothing` (60° para `Struct_Cave`) las redondea.
- **Material de las piedras del mapa.** `Struct_Cave` pasa a `StylizedRock`:
  - las caras grises toman la piedra marrón con normales;
  - las verdes toman el musgo;
  - la linterna y los cristales, de color saturado, quedan igual.
  - Por fuera (boca, monte de rocas) es lo mismo que ya usan los peñascos.
- **Luz cálida sin luces nuevas.**
  - Los vértices cerca de la linterna se pintan más claros y apenas tibios, y los rincones lejanos más oscuros. La boca queda un poco más clara, por la luz de afuera.
  - La saturación queda bajo 0,12 para que el shader siga poniendo piedra.
  - La `CaveLight` sigue siendo una sola luz sin sombras: alcance de 7 a 8,5 m, intensidad de 1,1 a 1,25.
- **Suelo irregular:**
  - malla de 0,55 × 0,6 m con ondas de 1,5 a 6,5 cm y escombro de hasta 10 cm más junto a las paredes;
  - musgo en la boca;
  - plano alrededor del portal, el cofre, el tintero y los cristales.
  - El collider del piso sigue plano: los pies se hunden unos cm, que no se notan.
- **Piedras:**
  - 9 peñascos, con la misma forma de roca de los hechizos (`RockSpell.BuildRock`) y semi-enterrados al pie de las paredes; los de la boca tienen musgo arriba;
  - 18 piedritas (octaedros chatos).
  - Todo lejos del portal, el cofre, el tintero y los cristales.
- **Estalactitas:** nacen dentro de la roca del techo (antes habrían quedado colgando del techo nuevo, que se abolla hacia arriba).
- **Pedestal del tintero:** un bloque de roca tallada (`Chunk`) en lugar de la caja. El collider es el mismo.
- **Costo para el Quest:** ~1,5 mil triángulos más (estimado: cáscara ~560, piso ~300, peñascos ~500, piedritas ~140) en una sola malla con material compartido (la cueva sigue siendo un draw call). Las cajas interiores que se dibujaban eran ~100 triángulos. Sin luces, texturas ni materiales nuevos.

**Física:** la colisión de la cueva **no cambia** (las mismas cajas). Cambia la malla visual de `Struct_Cave`, que es `Breakable`: el Crush la sigue pudiendo romper, y la malla queda legible por la lista blanca de opt-mapa.

## 2. Hechizos de piedra (sobre torre17)
- **Polvo** (`Puffs.Emit(Dust)`: el sistema de bocanadas compartido, con tope de 48 y sin objetos nuevos):
  - al nacer la roca: 3 bocanadas, también en las copias de red que recién empiezan;
  - al soltarse de la formación: 2 más chicas;
  - **al pegar contra el suelo o algo fijo**, a más de 1,6 m/s: de 2 a 7 según la velocidad y el tamaño, con pausa de 0,5 s entre una y otra (`HeavyRock`, nuevo);
  - las piezas de `EarthShapes` (muro, puente, estacas) levantan polvo donde rompen el suelo, una de cada dos.
- **Variación de tamaño:** cada roca sale entre 0,82 y 1,22 del radio que pide el anillo. El radio ya viaja en `RockData`, así que en red es el mismo. Además hay **6 formas en vez de 4** (`RockSpell.Variants`).
- **Peso:**
  - `HeavyRock` suma 0,6 g **solo mientras cae**, no subiendo, así que una roca lanzada llega igual de alto. Tampoco rige si está agarrada o cinemática. Baja rápido y pega seco.
  - Material físico compartido `RocaPesada` (`RockSpell.HeavyMaterial`, uno para todas): rebote 0,02 y fricción 0,7/0,85.
  - Freno de giro 0,8: rueda poco y se asienta.
- **Física (avisar):**
  - las rocas del hechizo caen más rápido;
  - ya casi no rebotan ni ruedan;
  - el alcance de una roca **lanzada** (Region) baja un poco en la parte de bajada.
  - `GroundImpact` (cráteres) sigue igual. Con la caída más rápida, los golpes llegan con algo más de impulso.

## Archivos
- `Assets/_Project/Editor/Map/CaveInterior.cs` (nuevo): `Build`, la cáscara, el piso, los peñascos, `WallOffset`, `FloorBump`, `Lit`, `HalfWidth` y `Ceiling`.
- `Assets/_Project/Editor/Map/MapStructures.cs` (`Cave`): cajas interiores solo collider, `CaveInterior.Build`, estalactitas, pedestal, material de roca y luz.
- `Assets/_Project/Scripts/Output/Bodies/HeavyRock.cs` (nuevo).
- `Assets/_Project/Scripts/Output/Bodies/RockMath.cs`: `SizeJitter`, `ExtraGravity`, `AngularDamping`, `LandingMinSpeed`, `DustCooldown`, `DustSize`, `LandingDustCount` y `PullsDown`.
- `Assets/_Project/Scripts/Output/Bodies/RockSpell.cs`: 6 variantes, tamaño variable, `HeavyMaterial`, freno de giro y `HeavyRock`.
- `Assets/_Project/Scripts/Output/Bodies/RockForming.cs`: polvo al nacer y al soltarse.
- `Assets/_Project/Scripts/Output/Bodies/EarthShapes.cs`: polvo de las piezas.
- `Assets/_Project/Tests/EditMode/CuevaTierra18Tests.cs` (nuevo), 4 tests:
  - la pared no entra más de 8 cm y coincide con las cajas;
  - el piso tiene pocos cm y es plano junto a los objetos;
  - la luz pintada no satura la piedra y aclara junto a la linterna;
  - tamaño, polvo y peso de las rocas.

**Compilación offline** contra origin/pc2 4853a7fa + torre17 + este parche: **Runtime, Editor y Tests EditMode, 0 errores**.

## Commit
```
Cueva con interior de roca (paredes, piso irregular, piedras y luz cálida pintada) y rocas de tierra con polvo, tamaño variable y peso

- CaveInterior: cáscara de roca sobre los colliders de la cueva, piso con relieve, peñascos y piedritas; luz de la linterna pintada en los vértices.
- MapStructures.Cave: cajas interiores solo collider, material de piedra del mapa, estalactitas y pedestal de roca.
- Rocas de tierra: polvo al nacer, al soltarse y al pegar (Puffs), tamaño 0,82–1,22, 6 formas, gravedad extra cayendo, sin rebote.
- CuevaTierra18Tests (4).

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
Pathspec: `Assets/_Project/Editor/Map/CaveInterior.cs Assets/_Project/Editor/Map/MapStructures.cs Assets/_Project/Scripts/Output/Bodies/HeavyRock.cs Assets/_Project/Scripts/Output/Bodies/RockMath.cs Assets/_Project/Scripts/Output/Bodies/RockSpell.cs Assets/_Project/Scripts/Output/Bodies/RockForming.cs Assets/_Project/Scripts/Output/Bodies/EarthShapes.cs Assets/_Project/Tests/EditMode/CuevaTierra18Tests.cs`. Sumar los `.meta` de los 3 archivos nuevos (los crea Unity al importar) y, después del Build, la escena.

## Para la PC1 (en orden)
1. Aplicar `torre17.patch` y después `cueva-tierra18.patch`. Esperar la compilación y correr `CuevaTierra18Tests` (4) y `Torre17Tests` (4).
2. **Build del mapa.**
3. **Cueva:** entrar caminando y recorrer la cámara. Tocar las paredes, el portal, el cofre y el tintero.
   - Esperado: paredes de roca marrón irregular, sin cajas; piso con relieve y piedras; más claro y tibio junto a la linterna.
   - Esperado: no se atraviesa ninguna pared ni se queda trabado.
   - 2 capturas: `Docs/Capturas/cueva18/camara.png` (desde la boca hacia el portal) y `Docs/Capturas/cueva18/pasillo.png`.
4. **Rocas de tierra:** varias rocas simples seguidas, una lanzada, un muro y estacas.
   - Esperado: tamaños distintos, polvo al nacer y al caer, caída rápida que pega seco y casi no rueda; polvo donde salen las piezas.
   - 1 captura con polvo: `Docs/Capturas/cueva18/rocas_polvo.png`.

## KNOWN_ISSUES / CHANGELOG
- **CHANGELOG:**
  - La cueva tiene interior de roca: paredes irregulares con la piedra del mapa, piso con relieve, peñascos y piedritas, y luz cálida pintada.
  - Las rocas de tierra levantan polvo al nacer y al caer, salen de tamaños distintos (6 formas) y caen pesadas, sin rebote.
- **KNOWN_ISSUES:**
  - El polvo al pegar sale solo en el anfitrión: las copias de red son cinemáticas y no chocan. Si hace falta, se puede mandar por NetEffectsSync.
  - El piso de la cueva se ve con relieve, pero su collider sigue plano (diferencia de hasta 6 cm en el medio y 16 cm junto a las paredes).
