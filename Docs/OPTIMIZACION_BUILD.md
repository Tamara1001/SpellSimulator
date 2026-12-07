---
tags: [doc, optimizacion, quest, build]
---
# Optimización de la build de Quest (KI-166)

Estado: **análisis estático hecho (2026-12-07); falta medir la build real** en la PC de Tamara. Plan general:
[PLAN_2026-12-07](PLAN_2026-12-07.md). Cómo se genera el APK: [BUILD_QUEST](BUILD_QUEST.md).

## Hallazgo principal

La build de Quest pesa ~1700 MB, pero **lo que hay en `Assets/` pesa ~150 MB** y casi nada de eso son texturas o audio.
Los assets fuente **no explican** el tamaño: la causa está en lo que Unity genera al compilar (variantes de shaders, datos
embebidos en escenas, configuración de la build) o en algo que solo existe en la PC donde se buildea. Por eso no conviene
recortar a ciegas: primero se mide.

## Inventario estático (clon del 2026-12-07, leyendo los `.meta`)

| Categoría | Cantidad | Peso en disco | Notas |
|---|---|---|---|
| Texturas (png/tif/jpg) | 105 | 17,6 MB | Todas con tamaño máximo 2048; ninguna con *Read/Write*; 54 con override de Android y 51 sin él. La mayor pesa 2,1 MB (sample de XRI). |
| Audio (ogg/wav) | 314 | 18,7 MB | 308 clips con *Decompress On Load*: pesa en memoria, no en disco. |
| Modelos (fbx) | 29 | 2,1 MB | Sin compresión de malla; 12 con *Read/Write* activado. |
| Mallas generadas (`Art/Generated`) | — | 82 MB | Archivos `.asset` de `MapBuilder`: `Terrain.asset` 7,6 MB, `Struct_Archive.asset` 6,7 MB. Es lo que más pesa en `Assets/`. |
| Escena `Pradera.unity` | 1 | 9,3 MB | Se serializa por completo en la build. |
| Modelo ONNX (`Data/glyph-recognizer.onnx`) | 1 | 67 MB | Va a la build. En Android corre en CPU. |
| Fuentes (`Resources/Fonts`) | — | 7 MB | Todo `Resources/` entra siempre en la build. |
| Samples de XRI | — | 10 MB | Solo entran si algo los referencia. |

## Medir la build real (hacer en la otra PC)

1. Actualizar el repo (incluye `BuildSizeReport`) y reconstruir los binarios LFS si es un clon nuevo (KI-154).
2. Abrir con Unity 6000.3.14f1 una vez para que genere el `.meta` de `Assets/_Project/Editor/Quest/BuildSizeReport.cs`
   (commitear ese `.meta` junto con el `.cs`).
3. Buildear como siempre (ver [BUILD_QUEST](BUILD_QUEST.md)). `QuestBuild` ahora deja además **`Logs/build-size.txt`**:
   archivos más grandes del paquete, peso por tipo de asset, peso por carpeta de origen y los 80 assets más pesados.
4. Compartir ese archivo (o `Logs/quest-build.log`, que trae el *Build Report* de Unity al final) para decidir los recortes.
5. Si el APK es el que pesa 1700 MB, abrirlo como zip y mirar `lib/arm64-v8a/` (IL2CPP y librerías), `assets/bin/Data/`
   y `assets/` completo: indica si pesan los datos de Unity o las librerías nativas.

## Candidatos a revisar (ordenados por qué tan probable es que expliquen el peso)

Hasta tener el desglose son hipótesis, no recortes aprobados.

1. **Shaders y variantes.** Un solo shader propio con muchos `multi_compile` o los de URP con todas las keywords pueden
   generar cientos de MB. Revisar *Shader Stripping* en Graphics Settings, pasar `multi_compile` a `shader_feature` y
   probar con *Strip Unused Variants*. Es la sospecha principal porque las texturas y mallas son chicas.
2. **Datos de escena y mallas generadas.** `Pradera.unity` más 82 MB de `Art/Generated`: revisar duplicados, mallas
   con atributos que no se usan (tangentes, UV2, colores) y *Mesh Compression* en los FBX. Las mallas de `MapBuilder` se
   regeneran por código: cualquier cambio va por el builder, no editando el `.asset`.
3. **Modelo ONNX (67 MB).** Cuantizar a FP16 (~34 MB) o INT8 (~17 MB) si el reconocimiento aguanta; hay que validar con los
   fixtures (`SealFixtureTests`). El modelo se entrena en el repo de referencia (`wha-spell-simulator`).
4. **Configuración de la build:** ASTC en todas las texturas (las 51 sin override de Android quedan con el default),
   *Managed Stripping Level* Medium/High, *IL2CPP Code Generation* optimizada en tamaño, compresión LZ4HC en release.
5. **Texturas:** bajar a 1024 las que no se miran de cerca, mip streaming desactivado en Quest, atlas.
6. **Audio:** sin cambios de peso en disco (18,7 MB); para memoria, pasar los clips largos a *Streaming*.
7. **Paquetes sin usar** del `manifest.json` (por ejemplo Netcode/Multiplayer si el modo Duelo no sale en Quest): cada
   módulo suma código y a veces plugins nativos.

## Registro de recortes (completar al aplicar)

| Fecha | Cambio | Antes | Después | Verificación |
|---|---|---|---|---|
| — | — | — | — | — |
