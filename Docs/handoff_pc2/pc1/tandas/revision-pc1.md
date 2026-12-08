# Tanda 15 `revision-pc1`: hallazgos de la revisión visual de la PC1 (RESULTADOS_PC1, 2026-12-08 19:40)

**Necesita Build del mapa en la PC1.**
- **Base:** origin/pc2 **023c813e**, que ya trae piedras-flores14, suavizado13 y follaje-todos.
- **Parche:** `Logs/tanda/revision-pc1/revision-pc1.patch`. Aplica limpio sobre esa base.
- No toca post-proceso, sombras, `RPAsset` ni código de física. Las mallas de estructuras no cambian.

## 1. Árboles con hojas viejas: ya resuelto, sin cambios
La PC1 los listó sobre e55afe19, antes de follaje-todos. Revisé la escena regenerada en main (`f90293d8`, `Pradera.unity`), mirando los hijos de cada árbol de `Map/Trees`:
- los **30 `Oak`**, el `Oak_Lucio`, los **13 `Birch`** y los **137 `Pine`** tienen copa de Lucio (`LeafCards`/`LeafLoose`);
- no queda ninguno solo con `Stylized`.

Los 10 robles y 2 abedules de la lista eran los CC0 Lite, que follaje-todos pasó a la copa nueva.

## 2. Suelo con manchas grises (el «troceado»)
**Causa: la máscara pintada del equipo** (`tex_ground_splat_02.png`). Entre (15..40, 24..35) tiene manchas **azules = roca**: las leí en el PNG y caen justo donde está la captura, alrededor del grupo de peñascos. Por eso salen igual en edición y en Play: no son cráteres ni charcos.
- **Por qué se ven así:**
  - En el valle, la roca del suelo es la textura de piedra gris, que con la sombra fría queda lavanda.
  - El borde es liso, porque la máscara está pintada a mano con pincel duro.
  - `GrassAllowed` no pone pasto 3D sobre lo pintado. Alrededor hay pasto 3D de 18–40 cm y adentro nada, así que la mancha **parece hundida**.
  - La altura (y≈-0,2) es el ruido normal del terreno (±0,9 m): no hay nada que hunda esas zonas.
- **Arreglo en el shader del suelo** (`StylizedLit`, `PaintedGround`), **solo en el valle** (hasta 58 m, se apaga a 66 m; la montaña queda igual):
  - **Borde ondulado:** la máscara se lee corrida hasta 0,8 m con un ruido suave, así la mancha deja de ser un recorte liso.
  - **Islas de pasto:** donde el ruido es alto, la roca baja al 15 % y vuelve el pasto.
  - **Piedra marrón**, con el mismo tinte que las rocas sueltas de piedras-flores14 (`_RockTint`, que el Build pone en `StylizedGround.mat`). Ya no queda gris lavanda.
- **Pasto 3D coherente:** `GroundSplat` repite en C# las mismas cuentas que el shader (hash sin seno, igual en CPU y GPU). Así el pasto 3D crece en las islas y sigue el borde ondulado. Sale en el próximo Build.
- **No toqué la máscara:** es arte del equipo. Si Tamara prefiere que ahí no haya roca, se borra el azul de esa zona en el PNG.

## 3. Flores flotando vistas desde la altura
- **Qué se ve:** en la captura ampliada, las «coronas» son manchas amarillas dentadas de color plano. Están lejos, en el bosque, y miden varias veces lo que mide una flor.
- **Lo que sí está bien:** las mallas de las cabezas (`GrassFlowerHeads_*`) son tarjetas de 20–26 cm, casi horizontales y a menos de 60 cm del suelo. Lo comprobé en la caja de `GrassFlowerHeads_0`.
  - El shader del follaje no tiene billboard ni escala con la distancia: solo un vaivén de 5 cm y un temblor de 1 cm.
  - Lo que agregué en piedras-flores14 (el quemado) solo recorta.
- **Causa más probable (no medida):**
  - A 30 m o más, una tarjeta de 20 cm ocupa pocos píxeles y usa los mips más chicos del atlas.
  - El atlas importa con `mipMapsPreserveCoverage` y, en Android, con un máximo de 1024. En esos mips el recorte de alfa deja una mancha amarilla dentada que ya no tiene forma de flor.
  - Las de más allá se dibujan sobre las copas de los pinos más lejanos, y desde arriba parecen estar encima de los pinos.
- **Arreglo:** en `StylizedFoliage`, una propiedad nueva `_FarFade`. Solo la usa el material de flores: el Build la pone de 24 a 34 m (`FoliagePrototype.FlowerFadeStart/End`).
  - Con la distancia sube el umbral de recorte y la flor se achica hasta desaparecer. Pasa en todos los pases que dibujan flores (principal, profundidad y normales), así que no queda nada colgando.
  - Además, en el Quest ahorra overdraw.
  - Cerca (y desde la terraza, la loma de la torre) no cambia nada.
- **Flores sobre `Bush_1` y `Bush_5`:** están bien. Son los arbustos con flores (`FoliagePrototype.Bush` → `BushFlowerHeads`, sobre la copa a propósito). Las de 1,2–1,5 m son arbustos grandes. Con `_FarFade` también se borran de lejos.

**Si en el Quest siguen las coronas a menos de 24 m de la cámara, no es esto.** Hace falta una captura más cerca para ver si son tarjetas o geometría.

## Archivos
`Logs/tanda/revision-pc1/revision-pc1.patch`:
- `Assets/_Project/Materials/StylizedFoliage.shader`: `_FarFade`, `FarFade` y `CutoffAt`. El `uv` de profundidad pasa a float4 (w = fade).
- `Assets/_Project/Materials/StylizedLit.shader`: `SplatHash`, `SplatNoise` y `SplatValley`. En `PaintedGround`, el borde ondulado, las islas de pasto y el tinte de la roca del valle.
- `Assets/_Project/Editor/Map/GroundSplat.cs`: `Warp`, `GrassIsland`, `PaintedWeight`, `Hash` y `Noise`, que repiten las cuentas del shader. `Sample` e `IsPaintedGround` ya las usan.
- `Assets/_Project/Editor/Map/MapBuilder.cs`: `RockBrown` (compartido) y `_RockTint` en el material del suelo (`ApplyMountainLook`).
- `Assets/_Project/Editor/Map/FoliagePrototype.cs`: `FlowerFadeStart/End` y `_FarFade` en el material de flores.
- `Assets/_Project/Tests/EditMode/RevisionPc1Tests.cs` (nuevo), 4 tests:
  - el ruido queda entre 0 y 1 y es determinista;
  - el borde ondulado solo existe en el valle y es de menos de 1 m;
  - las islas solo le restan a la roca (camino y tierra 2 no cambian);
  - las distancias del fade de las flores.

**Compilación offline** contra origin/pc2 023c813e + este parche: **Runtime, Editor y Tests EditMode, 0 errores**.
- Los shaders los compila Unity al instalar: revisar la consola.

**Física:** nada que avisar. No cambian mallas de estructuras ni colliders, y el terreno y su collider son los mismos. Solo cambia dónde va el pasto 3D en las manchas de roca.

## Para la PC1 (en orden, un chequeo por arreglo)
1. Aplicar el parche, esperar a que compilen los shaders (consola sin errores) y correr `RevisionPc1Tests` (4).
2. **Build del mapa.**
3. **1 captura del suelo** desde el mismo lugar (afuera de la torre, (6,7,22), mirando al noreste): `Docs/Capturas/revision/suelo_despues.png`.
   - Esperado: las manchas son piedra marrón con el borde irregular y pasto que se mete, sin el gris lavanda.
4. **Flores**, si se puede en el Quest; si no, en PC: desde la terraza mirando al bosque, sin coronas amarillas, y las flores cerca de la loma siguen. 1 captura: `Docs/Capturas/revision/flores_terraza_despues.png`.

## KNOWN_ISSUES (líneas para agregar)
- `- KI-2xx (cerrado, revision-pc1): manchas grises «hundidas» en la pradera (15..40, 24..35). Eran la roca pintada (azul) de tex_ground_splat_02 con la piedra gris y sin pasto 3D. En el valle ahora tienen el borde ondulado, islas de pasto y piedra marrón; el pasto 3D (GroundSplat) sigue las mismas cuentas.`
- `- KI-2xx (cerrado, revision-pc1): desde la terraza las flores del pasto lejanas se veían como coronas amarillas grandes (mips chicos del atlas con recorte de alfa). Las flores se borran de 24 a 34 m (_FarFade, solo el material de flores).`

## Commit (propuesto)
```
Suelo: manchas de roca del valle con borde ondulado, islas de pasto y piedra marrón; flores que se borran de lejos

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
Pathspec: `Assets/_Project/Materials/StylizedFoliage.shader Assets/_Project/Materials/StylizedLit.shader Assets/_Project/Editor/Map/GroundSplat.cs Assets/_Project/Editor/Map/MapBuilder.cs Assets/_Project/Editor/Map/FoliagePrototype.cs Assets/_Project/Tests/EditMode/RevisionPc1Tests.cs Assets/_Project/Tests/EditMode/RevisionPc1Tests.cs.meta Docs/KNOWN_ISSUES.md Docs/CHANGELOG.md`. `StylizedGround.mat`, `StylizedFoliage_Flowers.mat`, la escena y `Art/Generated` salen del Build y los commitea la PC1.

CHANGELOG: «Las manchas de roca pintadas en la pradera ya no se ven como charcos grises hundidos: en el valle tienen el borde ondulado, islas de pasto (también en el pasto 3D) y piedra marrón como las rocas. Las flores se borran de 24 a 34 m (`_FarFade`), así que desde la terraza ya no aparecen las coronas amarillas lejanas. Los árboles con hojas viejas que listó la PC1 ya tenían la copa de Lucio desde follaje-todos (revision-pc1).»
