# Auditoría de importación de assets (texturas, UI, audio, mallas)

**Fecha:** 2026-12-08 · **PC2**, solo lectura (sin Unity) · `main` tal como está en disco.
**Método:** un script de Node parseó los `.meta` de `Assets/_Project` (123 texturas, 313 audios, 127 modelos importados), las 1727 mallas `.asset`
de `Art/Generated`, las fuentes TMP y las referencias por GUID en todo `Assets/` y `ProjectSettings/`, incluidos los `url()` de USS. También
buscó en el código las cargas por `Resources.Load`.
Las memorias son **estimaciones estáticas**: conviene confirmarlas en la PC1 con el Memory Profiler y el Build Report.

## Resumen en 5 líneas

1. **Las texturas no son el problema.** Las texturas usadas suman unos **19 MB en Quest** (ASTC) y unos **44 MB en PC** (DXT o RGBA32).
   Ninguna supera 2048 px y ninguna tiene Read/Write. Lo más grande es `tex_ground_splat_02`, de 2048².
2. **Lo que pesa son las mallas generadas.** Las 984 mallas de `Art/Generated` que usa `Pradera.unity` suman **67,8 MB de vértices**, y
   **todas tienen Read/Write** (`m_IsReadable: 1`). Eso deja una copia en la RAM de la CPU además de la de GPU, unos **68 MB de más**.
   Su formato de vértice es ancho: 60 a 76 bytes por vértice, todo float32 y sin compartir vértices.
3. **Tirones probables por audio:** los 313 clips tienen **`preloadAudioData: 0`** y `loadInBackground: 0`. El primer `Play()` de cada efecto
   carga y descomprime el Vorbis **en el hilo principal**: el primer cast de cada elemento, el primer pájaro y cada sonido que suena por primera vez.
4. **Tirones probables por fuentes:** la UI Toolkit usa los `.ttf` directamente (`-unity-font-definition: url(...ttf)`), así que rasteriza
   los glifos en el primer uso. En TMP, los caracteres `… — → − ≥ ≡ ‹` (unos 110 usos en el código y los datos) no están en los atlas estáticos
   y caen al fallback dinámico de LiberationSans.
5. **`QuestWeightTrim` nunca se aplicó**: no hay overrides de Android salvo los 3 logos, y la PC1 lo descartó («punto 78: sin recorte»).
   Aunque se aplicara, solo ahorraría unos 3 MB de texturas, porque `Automatic` en Android ya es ASTC 6x6. No toca las mallas. Además, comprimiría
   en ASTC los sprites chicos de la UI, y eso es contraproducente (ver H8).

## Tabla de hallazgos (ordenada por impacto estimado)

| # | Hallazgo | Impacto estimado | Cambio propuesto | Riesgo | ¿Script de Editor? |
|---|---|---|---|---|---|
| H1 | **Mallas generadas con Read/Write**: 984 mallas usadas, 67,8 MB de vértices, todas `m_IsReadable: 1` (también las 743 sin uso). | **~68 MB de RAM** en todas las plataformas: la copia de CPU sobra en las mallas que nadie lee. En Quest es lo que más pesa del lado de assets. | Desactivar Read/Write con **lista blanca**: dejarlo solo en las mallas que se leen en runtime (ver «Quién lee mallas»). Al resto, `UploadMeshData(true)` / `isReadable=false` al guardarlas en `MapBuilder`/`LowPolyMesh`. | **Medio-alto.** `Breakable`, `StructureBreak`, `SoftGround`, `BlockTerrainZone`, `Inscribable` y `BurnEffect` (forma de partículas por malla) leen la malla. Sin Read/Write se degradan en silencio: no se rompe, no hay suelo blando y el fuego sale de una caja. | **Sí, obligatorio.** Que el generador decida con `MapBuilder.Build()` según los componentes del GameObject destino. No a mano: son 1727 assets. |
| H2 | **Formato de vértice ancho**: stride de 60 bytes (1273 mallas), 72 y 76. Lleva posición, normal y tangente float32 (la tangente guarda la normal suavizada del contorno de tinta), color y UV2 float4 (veta de detalle). `StripUnusedMeshComponents: 0`; la compresión de vértices del Player no cubre TexCoord2. | ~30 % de los 68 MB: **~20 MB de GPU** (y de CPU mientras sean legibles). También achica el APK y la descarga de WebGL. | En `LowPolyMesh` (y `TowerBuilder`, `FoliageAllTrees`, `ClothSlicer`, `AmbientMeshes`), usar `SetVertexBufferParams` con normal y tangente en **Float16x4** y UV2 en **Float16x4**, o UNorm8 si la veta cabe en 0..1. La posición queda en float32. Stride: 60 → ~40. | **Medio.** Si la veta usa coordenadas de mundo grandes, la UV2 en half pierde precisión (paso de 0,125 m a 128-256 m). Probar el contorno de tinta y la veta en la torre y el terreno. | Sí, en el generador: se regenera con `MapBuilder.Build()`. |
| H3 | **Audio sin precarga**: `preloadAudioData: 0` y `loadInBackground: 0` en los 313 clips. Los 134 usados son Decompress On Load (~12 MB de PCM una vez cargados) o Compressed In Memory. | **Tirones** de algunos ms (más en Quest) la primera vez que suena cada efecto: cast por elemento, `reset_chime`, `seal_prepared`, pájaros, Kenney. | En `AudioImportRules` (el postprocesador que ya existe), poner `settings.preloadAudioData = true` en los efectos cortos (no en `music`/`loop`). Alternativa sin reimportar: precalentar con `clip.LoadAudioData()` al cargar `AudioLibrary`. | **Bajo.** Suma ~12 MB y algo de tiempo a la carga de escena, que hoy se paga igual durante el juego. | Sí: se cambia una línea en `AudioImportRules.cs` y se reimporta `Audio/`. No a mano. |
| H4 | **Glifos dinámicos**: la UI Toolkit (menú y HUD) usa `Nunito-Regular.ttf` y `Lora-Regular.ttf` directo, y genera FontAssets dinámicos. Los TMP estáticos (Nunito/Lora/Caveat SDF, 1024², 120 glifos) no incluyen `… — → − ≥ ≡ ‹ ›`, que caen a `LiberationSans SDF - Fallback` (dinámico). | **Tirones** cortos la primera vez que aparece cada carácter o texto nuevo: HUD, «Conectando…», folios «— 3 —», panel de controles VR «≡». | (a) Agregar `… — → − ≥ ≡ ‹ › ×` al juego de caracteres de los 3 SDF de TMP. (b) Para la UI Toolkit, crear FontAssets estáticos (o dinámicos pre-poblados con el mismo set) y apuntar `-unity-font-definition` al `.asset`, no al `.ttf`. | **Bajo.** Hay que regenerar los atlas con el Font Asset Creator y verificar que no se corten acentos. | Font Asset Creator (Editor), o un script que llame `TryAddCharacters` y guarde. |
| H5 | **`tex_ground_splat_02` 2048²** (splat del suelo, la textura más grande en uso). | Quest 2,4 → 0,6 MB; PC 5,3 → 1,3 MB. | 2048 → 1024 en Android (y probar en PC). ASTC 6x6 en Android. | **Medio-bajo**: los bordes entre materiales del suelo pueden verse más borrosos de cerca. | Sí (`QuestWeightTrim` ya lo haría en Android: regla suelo/follaje). |
| H6 | **Logos sin comprimir** en PC y WebGL: `logo_circle`, `logo_circle_mask`, `logo_title` (935×730) y `logo_circle_mask2` (977×298, también RGBA32 en Quest porque no tiene override). NPOT y sin múltiplo de 4, por eso DXT no los acepta. | ~9 MB de RAM en PC/WebGL mientras está el menú; ~1,1 MB en Quest. | Reexportar a múltiplo de 4 (p. ej. 936×732 y 976×300) y usar DXT5/BC7 en PC/WebGL. `logo_circle_mask2`: ASTC 6x6 (o R8 si es solo máscara) en Android. | **Bajo** (es arte del menú; revisar el borde del círculo). | Script para los importadores; el reexport del PNG, a mano en el editor de imágenes. |
| H7 | **`Resources/UI/logo_circle_mask.png` sin uso** pero dentro de `Resources/`, así que **entra al build**. El código carga `logo_circle_mask2`; mi primera búsqueda lo confundía por substring. | 2,6 MB en PC/WebGL, 0,65 MB en Quest, más el peso en el APK y en `data` de WebGL. | Moverlo fuera de `Resources/` (p. ej. `ArtSource/`) o borrarlo con su `.meta`. | **Muy bajo** (confirmado: ningún `.cs`/`.uss` lo nombra; solo `logo_circle` y `logo_circle_mask2`). | Mover con su `.meta` (o `AssetDatabase.MoveAsset`). |
| H8 | **Riesgo en `QuestWeightTrim`**: su regla `type == Sprite → ASTC 6x6, 2048` comprimiría los 33 sprites de `UI/Sprites` (18×18 a 128×128, 9-slice, hoy RGBA32 sin mips). | Ahorro despreciable (<0,2 MB), pero sacaría los sprites del **atlas dinámico** de la UI Toolkit (solo acepta texturas sin comprimir). Eso suma draw calls al HUD y ensucia los bordes del 9-slice con bloques 6x6. También baja los logos de ASTC 4x4 a 6x6 y lleva 3 VFX de 1024 a 512 (flipbooks y círculo mágico). | Si se aplica, excluir `UI/Sprites/` y los logos de la regla, y dejar `vfx_magic_circle` en 1024. | — (es un cambio en el script, no en assets). | Editar `RuleFor` en `QuestWeightTrim.cs`. |
| H9 | **Música importada mal si se llega a usar**: `ost_01_intro/02/03.mp3` no tienen «music» en el nombre, así que `AudioImportRules` las deja en **Decompress On Load**, mono y q 0,7. Hoy no están referenciadas y no entran al build. | Latente: `ost_01_intro` (~2,3 MB) descomprimido son ~12 MB de PCM y un tirón al cargarlo. | En `AudioImportRules`, tratar también `Audio/Music/` como música (Streaming, q 0,5) y no forzar mono en la música estéreo. | Bajo. | Sí (el mismo postprocesador). |
| H10 | **TMP SDF con Read/Write**: los 3 atlas estáticos (1024² Alpha8) tienen `m_IsReadable: 1`. | ~3 MB de RAM (la copia de CPU). | Desactivar «Readable» en el atlas de cada FontAsset estático. No pasarlos a dinámicos. | Bajo, pero si después se agrega un carácter con `TryAddCharacters` hay que volver a prenderlo. | Script (la propiedad está en el sub-asset Texture2D del FontAsset). |
| H11 | **Orfandad en disco** (no entra al build y no gasta memoria): 743 mallas de `Art/Generated` sin referencia (27,9 MB), 13 texturas sin referencia (~2,5 MB; ver lista), 176 sonidos de Kenney y 3 temas de `Music` sin usar (~7 MB), y 115 FBX fuente de WHA/Trees con Read/Write (se hornean en el Editor; lo necesitan). | Tiempo de importación, de apertura del proyecto y peso del repo. Sin efecto en tirones. | Opcional: un script «listar huérfanos de `Art/Generated` después de `Build()`» y borrar con commit propio. Las texturas y el audio sin uso, a `ArtSource/`. | Bajo si se hace después de un `Build()` y con git como respaldo. `MapBuilder` mantiene GUIDs estables, así que puede reutilizar nombres. | Sí, script. |
| H12 | **`Art/Generated` pesa 171 MB en disco** (178 MB con los `.meta`): 1727 mallas en YAML con los buffers en hexadecimal. Las más grandes: `Struct_Archive` 6,7 MB, `Terrain` 6,6 MB, `Terrace_Lanterns` 5,4 MB. `Pradera.unity` mide 12,3 MB. | Disco, git e importación. En el build cuenta el contenido de vértices (H1/H2), no el texto. | Lo que reduce esto es H2, que achica los buffers a la mitad, y H11. El modo de serialización del proyecto es texto: no conviene cambiarlo por esto. | — | — |

### Quién lee mallas en runtime (para la lista blanca de H1)

`Breakable` (corte), `StructureBreak` (salta las que están en static batch), `SoftGround` y `BlockTerrainZone` (`Terrain.asset`), `Inscribable`,
`BurnEffect` (si no puede leer, usa una caja como forma de las partículas), `AmbientMeshes`, `WaterMeshes`, `TutorialExercise`, `LabWindVisual`,
`VrFloatingHands` (`FPS_Arms_VR.fbx`, ya legible a propósito). Los cuerpos de hechizo (`RockSpell`, `CrystalSpell`, `EarthShapes`) crean sus
propias mallas en runtime y no dependen de esto.
**Propuesta concreta:** `MapBuilder` ya sabe a qué GameObject va cada malla. Al guardarla, debe marcarla legible solo si el destino tiene alguno de
esos componentes o es inflamable. Antes de aplicar, conviene un modo «solo estimar», como el de `QuestWeightTrim`, que liste los MB que quedan legibles.

### Lo que ya está bien (no tocar)

- Ninguna textura tiene Read/Write. Las VFX y las texturas de mundo tienen mipmaps; la UI y el cielo no. Los normal maps están marcados como tales.
- El formato por defecto de Android es ASTC (`m_BuildTargetDefaultTextureCompressionFormat: 3`), así que `Automatic` ya da ASTC 6x6 sin overrides.
- Audio: todo es Vorbis mono. Los loops van en Compressed In Memory (q 0,5), `music_pad` (64 s) en Streaming y los efectos cortos en
  Decompress On Load (q 0,7). Lo único que falta es la precarga (H3).
- TMP: los atlas son estáticos (sin rasterizar en runtime para lo que cubren) e incluyen el set del español (`áéíóúüñ¿¡`). 1024² con padding 9
  alcanza para 120 glifos. No están sobredimensionados.
- Modelos importados: los 10 FBX de avatar están sin Read/Write. El de brazos VR lo tiene a propósito (`VrFloatingHands`). Los FBX fuente de
  WHA/Trees solo se usan para hornear en el Editor y no entran al build.
- `Art/Icons/InfoIcons.png` (2048×896, sprite asset de TMP en `Resources/UI/InfoIcons`) está comprimido y con mips. Podría ir a 1024×448 si los
  iconos se ven chicos, pero ahorraría menos de 1 MB.

### Texturas sin referencia (no entran al build; candidatas a `ArtSource/`)

`Art/Textures/Ground/tex_ground_splat_01.png` (2048², 1,2 MB), `tex_grass_01_albedo`, `Detail/tex_detail_rawwood`, `Detail/tex_palette_atlas`,
`Sky/tex_sky_clouds_01`, `Tower/tex_roof_tiles_02_height`, `Avatars/BaseCara`, `VFX/vfx_fire_mask1`, `vfx_fire_mask2`, `vfx_fire_mask4`,
`vfx_smoke_noise_bubbles`, `vfx_water_stream`, `vfx_wind_swirl_strong`.
Ninguna aparece por GUID en escenas, prefabs, materiales, assets ni USS, y tampoco por nombre en el código. Antes de borrar, confirmar con
**Find References In Scene** o con `AssetDatabase.GetDependencies` sobre las escenas del build.

## Qué cubre hoy `QuestWeightTrim` (y qué no)

- **Cubre:** overrides de Android para las texturas de `_Project`: ASTC con tope por carpeta (suelo y follaje 1024, VFX y avatares 512, UI y
  grimorio 2048, normales en 5x5). También el audio de Android: los loops de más de 8 s pasan a Streaming y los efectos cortos quedan en Vorbis 0,6
  con `OptimizeSampleRate`. Es idempotente y tiene modo «solo estimar».
- **No está aplicado:** no hay overrides de Android en ninguna textura salvo los 3 logos (ASTC 4x4, puestos aparte). La PC1 lo descartó porque
  el APK pesa 98,8 MB.
- **Ahorro real si se aplica:** unos 3 MB de texturas en Quest (`ground_splat_02` y 3 VFX de 1024). El formato no cambia nada, porque `Automatic`
  ya es ASTC 6x6.
- **No cubre:** las mallas generadas (solo las cuenta), que son el grueso de la memoria y probablemente del APK. Tampoco las fuentes, la precarga
  de audio, los huérfanos dentro de `Resources/` ni PC/WebGL.
- **Ojo con H8** antes de aplicarlo.

## Top 10 de mejoras (por relación impacto/riesgo)

1. **H1: Read/Write fuera de las mallas generadas que nadie lee** (lista blanca en `MapBuilder`). **~68 MB menos de RAM** en todas las plataformas.
2. **H3: precargar los efectos de audio** (`preloadAudioData = true` en `AudioImportRules` para lo que no es música ni loop). Saca los tirones del
   primer sonido de cada tipo.
3. **H2: vértices en half** (normal, tangente y UV2 en Float16x4) en `LowPolyMesh` y compañía. ~20 MB menos de GPU y un APK y un WebGL más chicos.
4. **H4: fuentes sin rasterizar en runtime**: agregar `… — → − ≥ ≡ ‹ › ×` a los SDF de TMP y dar a la UI Toolkit FontAssets pre-poblados en vez
   de `.ttf`. Saca tirones al abrir menús y paneles.
5. **H7: sacar `logo_circle_mask.png` de `Resources/`**. Cero riesgo, y pesa 2,6 MB menos en PC/WebGL.
6. **H8: corregir `RuleFor` de `QuestWeightTrim`** (excluir `UI/Sprites` y los logos, dejar `vfx_magic_circle` en 1024) antes de que alguien lo aplique.
7. **H5: `tex_ground_splat_02` a 1024** en Android, probando a ojo el suelo de cerca.
8. **H6: logos a múltiplo de 4 y comprimidos** en PC/WebGL (~9 MB menos mientras está el menú), y `logo_circle_mask2` comprimido en Android.
9. **H9: música en Streaming** desde `AudioImportRules`, para que `Audio/Music/` no entre como Decompress On Load el día que se use.
10. **H10 + H11: limpieza**: atlas TMP sin Readable (~3 MB) y huérfanos de `Art/Generated` y texturas a `ArtSource/`, con un script y un commit propio.

**Medir antes y después (PC1):** Memory Profiler en `Pradera`, mirando Mesh, Texture2D y AudioClip, y Build Report o `Editor.log` de un build de
Quest para ver la parte de Meshes del APK. Con eso se confirma si H1 y H2 son tan grandes como estima esta auditoría estática.
