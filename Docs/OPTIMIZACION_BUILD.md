---
tags: [doc, optimizacion, quest, build]
---
# Optimización de la build de Quest (KI-166)

Estado: **auditoría estática hecha (2026-12-07, PC2); falta medir la build real** en la PC1. Plan general:
[PLAN_2026-12-07](PLAN_2026-12-07.md). Cómo se genera el APK: [BUILD_QUEST](BUILD_QUEST.md).

## Hallazgo principal: los 1700 MB casi seguro no son el APK

- El repo registra APKs de Quest de **76 MB** (2026-12-02, [CHANGELOG](CHANGELOG.md)) y **89,5 MB** (2026-12-06, commit
  `e95fcc7`, [handoff_pc2/MANOS](handoff_pc2/MANOS.md)).
- Desde `e95fcc7` hasta hoy `Assets/` creció ~19 MB (18 MB son mallas generadas); `Packages/manifest.json` y Graphics Settings no
  cambiaron. En `Assets/Settings` solo cambiaron `PC_RPAsset` y `PC_Renderer`, que no entran en Android.
- Nada del contenido actual puede llevar un APK de ~90 MB a 1700 MB.

**Antes de recortar nada hay que saber qué mide 1700 MB** (hipótesis, sin verificar): la carpeta `Builds/` (builds viejas o de PC
con carpetas `*_BackUpThisFolder_ButDontShipItWithYourGame` / `*_BurstDebugInformation_DoNotShip`), la carpeta del proyecto con
`Library/` importada para Android, una build de PC/WebGL, o el espacio que informa el visor. En la PC1:

```powershell
Get-ChildItem Builds -Recurse -File | Sort-Object Length -Descending | Select-Object -First 15 @{n='MB';e={[math]::Round($_.Length/1MB,1)}}, FullName
```

Si el APK actual ronda los 100 MB, KI-166 se cierra como error de medición y los recortes de abajo son opcionales.

## Aplicado (2026-12-07, PC2) — para revisar

| Commit | Cambio | Ganancia | Verificado | Falta | Revertir |
|---|---|---|---|---|---|
| `48dcd27` | `logo_circle`, `logo_circle_mask` y `logo_title` en ASTC 4×4 **solo en Android** | ~5,9 MB (7,8 → 2,0 MB, medido) | PSNR 47-70 dB contra el PNG | Mirar el menú en el visor | `git revert 48dcd27` |
| `1d4334a` | Se quitan `com.unity.visualscripting`, `com.unity.timeline` y `com.unity.ai.navigation` | 1-5 MB (estimado) | Compilación limpia en el Editor (Windows) y EditMode **916/916** | Build de Android; no se corrió `HarnessPlaySmoke` | `git revert 1d4334a` |
| `2b7605a` | Opción `-questTamanoMinimo` en `QuestBuild` (stripping Medium + IL2CPP en tamaño). **Apagada por defecto** | 5-15 MB (estimado) al usarla | Compila; EditMode 919/919 | **Probar en build** (ver abajo) | `git revert 2b7605a` |
| `cc6a030` | `MapBuilder.SaveMesh` guarda el color de vértice en 8 bits (las mallas con brillo quedan en float) | hasta ~6 MB (estimado) | EditMode 919/919, con test nuevo `MeshColorPackTests` | **Necesita Build en PC1**; mirar tonos oscuros y veta | `git revert cc6a030` |

**Por qué esos tres paquetes:** ningún `.cs`, asmdef, escena, prefab ni asset de `Assets/` los referenciaba y ningún otro paquete
dependía de ellos. `visualscripting` es el que más código mete en la build (con el stripping por defecto se compila entero).
`visualeffectgraph` y Netcode **no** se tocaron. Al pullear, Unity recompila varios minutos.

### Para probar en la PC1

1. **Build del mapa** (`MapBuilder.Build()`): recién ahí las mallas se reescriben con el color en 8 bits. Comparar capturas
   (sombras, tejas, veta) antes de commitear `Art/Generated`.
2. **Medir** una build normal y anotar el tamaño del APK.
3. **Probar en build** el recorte de código, agregando `-questTamanoMinimo` al comando de [BUILD_QUEST](BUILD_QUEST.md). En el visor:
   arranca, reconoce un sello y el duelo online conecta (Netcode y Services usan reflexión). Si anda, hacerlo el valor por defecto;
   `publicar-quest.ps1` hoy no pasa el argumento, así que lo publicado no cambia.

### Pendiente

| # de abajo | Recorte | Por qué no se aplicó |
|---|---|---|
| 0 | Confirmar qué pesa 1700 MB | Solo se puede en la PC1 |
| 1 | Tangente y UV2 en half; quitar Read/Write donde se pueda | Más invasivo (`Breakable` necesita leer la malla); medir primero el color |
| 2 | *Static batching* en Android | Hay que medir FPS en el visor |
| 4 | Compartir mallas idénticas | Cambia los builders y la rotura; mejor con la medición |
| 7 | Sacar `Escena.unity` | Falta que Tamara confirme que no se usa |
| 8-9 | Variantes de URP y ONNX | No conviene por lo que dan |

## Recortes priorizados

Todos son **hipótesis hasta tener `Logs/build-size.txt`**. Las ganancias son de datos sin comprimir (en el APK pesan menos).

| # | Recorte | Ganancia estimada | Riesgo | Cómo verificarlo |
|---|---|---|---|---|
| 0 | Confirmar qué archivo o carpeta pesa 1700 MB | Define todo lo demás | Nulo | Comando de arriba + `Logs/build-size.txt` |
| 1 | Formato de vértice de las mallas generadas (color en `Color32`, tangente y UV2 en half) — **PC1** | ~14 MB de ~36 MB de vértices | Medio: contorno de tinta, veta, tonos oscuros | `build-size.txt` (tipo `Mesh`), capturas del Harness, `LowPolyMesh*Tests`, `DetailGrain*Tests` |
| 2 | *Static batching* apagado en Android | Hasta ~19 MB (copias de mallas repetidas en la escena) | Medio: más draw calls | Build con y sin; `build-size.txt` (`level0`); FPS en el visor |
| 3 | *Managed Stripping Level* High + *IL2CPP Code Generation* en tamaño | 5-15 MB de `libil2cpp.so` y metadata | Medio: reflexión (Netcode, Services) puede fallar en runtime | Tamaño de `lib/arm64-v8a/`; smoke en visor y duelo online; `link.xml` si falla |
| 4 | Compartir las mallas generadas idénticas — **PC1** | ~7 MB | Bajo-medio: romper o quemar una no debe afectar a las otras | Conteo de objetos `Mesh` en `build-size.txt`; `HarnessPlaySmoke` |
| 5 | Comprimir con ASTC las texturas de UI sin compresión | ~6 MB (casi todo, 3 logos de 935×730) | Bajo: halos en bordes (usar ASTC 4×4) | Tipo `Texture2D` en `build-size.txt`; captura del menú |
| 6 | Sacar paquetes sin uso (`visualscripting`, `timeline`, `ai.navigation`; `visualeffectgraph` a confirmar) | 1-5 MB | Bajo-medio | Compila, EditMode verde, `HarnessPlaySmoke` |
| 7 | Sacar `Escena.unity` de Build Settings si no se usa en Quest | < 1 MB | Bajo (confirmar con Tamara) | Arranca en `Pradera` y el duelo conecta |
| 8 | Variantes de shaders (URP Asset móvil) | < 5 MB | Medio: cambia la iluminación (mezclar con KI-165 confunde) | Conteo de variantes en el log de build |
| 9 | Cuantizar el ONNX | < 0,7 MB | Alto para lo que da | **No hacerlo** |

## Hallazgos por área

### 1. Shaders y URP

Los shaders **no explican** un tamaño grande.

- `Assets/_Project/Materials/StylizedLit.shader:153-159` (ForwardLit): instancing 2 × sombras 4 × soft 2 × luces 3 × cluster 2 ×
  niebla 4 × quemado 2 = **768 combinaciones**; `:163-164` suma las locales (8 posibles, 5 usadas por materiales) = **~3.840 antes
  del stripping**. Con el stripping de URP en Android se estiman **80-160** (cifra no medida).
- Los demás pases: `:492-493` y `:506-507` (4 cada uno), `:527-528` (8). Resto de shaders propios: solo instancing y niebla
  (`StylizedWater.shader:55-56`, `Waterfall.shader:25-26`); `Outline.shader:22` ya es `multi_compile_local_fragment`.
- **No pasar a `shader_feature`** `_GRASS_BURN` (`:159`): es una keyword global que `GrassFire.cs:145` enciende en runtime; se
  eliminaría y el pasto no se vería quemado. Las locales de `:163-164` ya son `shader_feature_local`.
- Sin uso en Quest: `_MAIN_LIGHT_SHADOWS_CASCADE/_SCREEN` (`:154`), `_SHADOWS_SOFT` (`:155`), `_CLUSTER_LIGHT_LOOP` (`:157`, el
  renderer móvil es Forward, `Mobile_Renderer.asset:77`) y `_GBUFFER_NORMALS_OCT` (`:493`, `:507`). URP ya las filtra; no hace falta
  tocar el shader.
- Stripping activado (`UniversalRenderPipelineGlobalSettings.asset:19-24`). PC queda excluido de Android
  (`QualitySettings.asset`, `excludedTargetPlatforms`); solo compila el nivel `Mobile`.
- `Mobile_RPAsset.asset`: SSAO fuera, 1 cascada, sin soft shadows. Siguen encendidos HDR (`:26`), *reflection probe*
  blending/box/atlas (`:54-56`), *mixed lighting* (`:74`), *light cookies* (`:75`) y *light layers* (`:76`): apagarlos reduce
  variantes de URP, pero son cambios visuales.

### 2. Qué entra siempre en la build

- Escenas: `Pradera.unity` (9,3 MB en YAML) y `Escena.unity` (0,3 MB). No se encontró `LoadScene` por nombre a `Escena`.
- `Resources/` suma ~10 MB: 3 fuentes SDF propias (~2,1 MB cada una), LiberationSans SDF de TMP (2,2 MB), brazos VR (0,8 MB),
  logos. En paquetes, `com.unity.ai.inference` aporta ~1 MB de compute shaders.
- Samples de XRI: solo se referencian 5 archivos (~1,3 MB: modelo del mando, materiales, textura AO e input actions).
- `Packages/manifest.json`: sin referencias en código propio `visualscripting`, `timeline` y `ai.navigation`;
  `visualeffectgraph` tiene `Fire_VFX.vfx` referenciado una vez (revisar si esa referencia llega a la escena).
  **Netcode y `services.multiplayer` se usan** (`Scripts/Net`, duelo online). **`ai.assistant` es el MCP del Harness**: no sacarlo
  sin medir (sus asmdef de runtime no excluyen plataformas).
- OpenXR en Android: solo `MetaQuestFeature`, `HandTracking` y `OculusTouchControllerProfile`; las librerías de mock y debugger del
  paquete no deberían entrar.

### 3. Modelo ONNX: pesa 0,9 MB, no 67 MB

- `glyph-recognizer.onnx` son **67 KB** (grafo) y `glyph-recognizer.onnx.data` **876 KB** (pesos). El «67 MB» anterior era un error
  de unidades.
- La exportación de la referencia ya convierte a FP16 y vuelve a FP32 solo si falla la paridad
  (`wha-spell-simulator/models/training/export_onnx.py:209-224`).
- Carga: `GlyphClassifier.cs:34` (`ModelLoader.Load` + `Worker`); en Android corre en CPU (`SentisGlyphClassifier.cs:38`).
- Si igual se quisiera INT8: en una copia, `ModelQuantizer.QuantizeWeights(QuantizationType.Uint8, ref model)`, guardar con
  `ModelWriter.Save(...sentis)`, apuntar `TestAssets.ModelPath` (`RecognitionTests.cs:16`) a la copia y correr EditMode. Riesgo: la
  red de seguridad es chica (2 fixtures en `Tests/Fixtures` y un umbral del 85 % sobre plantillas limpias,
  `RecognitionTests.cs:208`); haría falta comparar el top-1 contra el modelo actual con muchos trazos grabados.

### 4. Mallas generadas (`Art/Generated`)

- 900 mallas + 1 textura, 77 MB de YAML en disco; en binario son **~36 MB de vértices y 1 MB de índices** (548.000 vértices).
- Atributos (mallas / MB): posición 900 / 6,3; normal 900 / 6,3; color en 4 floats 890 / 8,4; tangente (normal suavizada del
  contorno) 706 / 7,2; UV2 (veta) 706 / 7,2; UV0 10 / 0,7. Ninguno sobra: los usa `StylizedLit`. Lo que sobra es precisión
  (`LowPolyMesh.cs:117`, `:123`, `:131`; `MapBuilder.cs:169-182`). El alfa del color codifica 16 materiales
  (`DetailClassifier.cs:42-45`), que entran bien en 8 bits.
- **Las 900 tienen Read/Write**, lo que además impide la *Vertex Compression* de Unity (`ProjectSettings.asset:195`). Quitarlo solo
  donde no se rompe nada: `Breakable.cs:46-49` necesita leer la malla, `BurnEffect.cs:45` cae a una caja y hay que revisar los
  `MeshCollider`.
- **88 grupos de mallas idénticas (254 copias de más, ~15 MB de YAML)**: faroles de tutorial y laboratorio, anillos de portales,
  carteles `Sign_*`, caballetes.
- **213 mallas sin referencia** desde escenas, prefabs o assets (7,4 MB de YAML; sobre todo `Shelf_*`). No entran en la build
  (no están en `Resources`): limpiarlas solo achica el repo.
- `Pradera` referencia 1.307 mallas generadas: 32 MB de vértices únicos, 51 MB si cada referencia se copiara. De ahí sale el
  máximo del recorte 2 (`ProjectSettings.asset:528`: no hay entrada de batching para Android, así que vale el default; confirmar en
  Player Settings).
- Cualquier cambio va por los builders (PC1), no editando los `.asset`.

### 5. Ajustes de Android

- `QuestBuild.cs:83` IL2CPP, solo ARM64, Vulkan; `:96` subtarget ASTC.
- `ProjectSettings.asset:185` *Strip Engine Code* activado; `:848` y `:850` sin valor propio para IL2CPP Code Generation ni
  Managed Stripping (usa los defaults); `:193` *Optimize Mesh Data* apagado (no encenderlo sin probar contorno y veta).
- `QuestBuild.cs:194` no pide LZ4HC. Cambiarlo ayuda a la carga, **no se espera que achique el APK**.
- Texturas: de 105, **ninguna** tiene override de Android activo (54 tienen el bloque con `overridden: 0`; el dato anterior de
  «54 con override» era incorrecto). Con el subtarget ASTC las comprimidas ya salen en ASTC, así que agregar overrides a las otras
  51 no cambia nada. Sin compresión hay 35 (8,3 MB, casi todo UI).

## Medir la build real (hacer en la PC1)

1. Actualizar el repo (incluye `BuildSizeReport`) y reconstruir los binarios LFS si es un clon nuevo (KI-154).
2. Buildear como siempre (ver [BUILD_QUEST](BUILD_QUEST.md)). `QuestBuild` deja además **`Logs/build-size.txt`**:
   archivos más grandes del paquete, peso por tipo de asset, peso por carpeta de origen y los 80 assets más pesados.
3. Compartir ese archivo, `Logs/build-quest.txt` y el tamaño real de `Builds/Quest/SpellSimulator.apk`.
4. Si el APK es grande, abrirlo como zip y mirar `lib/arm64-v8a/` (IL2CPP y librerías) y `assets/bin/Data/`.

## Registro de mediciones (completar con la build real)

| Fecha | Cambio | Antes | Después | Verificación |
|---|---|---|---|---|
| — | — | — | — | — |
