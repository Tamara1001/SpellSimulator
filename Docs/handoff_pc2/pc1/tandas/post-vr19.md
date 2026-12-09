# post-vr19: post-proceso en VR (AO y bloom de PC) y sombras que dependen de la vista

Patch: `Logs/tanda/post-vr19.patch`, sobre **origin/main 64e4ee8c**. Se aplica limpio sobre main y sobre pc2. Toca 10 archivos y no incluye `.meta` ni assets editados a mano.
Está compilado fuera de Unity (Runtime, Editor y Tests OK). Los tests puros de gráficos dan 30/30: `VrPostProcessTests` (5 nuevos), `GraphicsOptionsTests` y `GraphicsQualityTests`. Los de `AdaptiveBloomTests` son `[TestCase]` y el mini-runner no los corre; además no toqué su lógica.
**Sin Play ni Build** (PC2). Lo visual y los costos son estimados: los tiene que medir la PC1 con los pasos de abajo.

## 1. Por qué en VR «solo cambia el color»

- Por defecto el visor tenía **Brillo: No y Post-proceso: No** (`GraphicsOptions.Default`), y los presets de VR tenían `Hdr = false`.
- Con «Post» prendido a mano y «Brillo» apagado, `Resolve` deja `Hdr = bloom = false`. `VrPostProcess` ponía el umbral del bloom en **1,15–1,3**, pero sin HDR ningún píxel pasa de 1, así que el bloom no hacía nada. Quedaban solo `ColorAdjustments` (exposición, contraste y saturación): «solo cambia el color».
- En PC, en cambio, hay HDR, tonemapping ACES (perfil `Data/PostProcess.asset`) y el umbral adaptativo 0,2 / 0,5 / 2 de `PcAdaptiveBloom`.

## 2. Qué cambia (post-proceso del visor)

| | Bajo | Medio (default en Quest) | Alto |
|---|---|---|---|
| HDR + post-proceso | sí | sí | sí |
| Color, tonemapping, intensidad y dispersión del bloom | los de la escena (= PC) | ídem | ídem |
| Umbral del bloom | adaptativo con `PcAdaptiveBloom` (= PC) | ídem | ídem |
| Bloom: resolución / iteraciones | ¼ / 3 | ¼ / 4 | ¼ / 5 (mismo radio que PC: 6 desde ½) |
| SSAO («SSAO VR») | **apagada** (no da) | sí | sí |
| Viñeta | no | sí (la deja `PostProcessPolicy`) | sí |
| Grano | no | no | sí |
| Motion blur, DOF, aberración, distorsión | no | no | no (como antes, marean) |

- **`GraphicsOptions` / `GraphicsQuality`**: el visor arranca con Brillo: Sí y Post = nivel + 1, y los presets de VR pasan a `Hdr = true` y `PostProcess = true`. Si el jugador ya había elegido otra cosa en Ajustes → Video, se respeta lo que eligió.
- **`VrPostProcess`** (reescrito):
  - Ya no pisa ni el color ni el umbral; solo baja el costo del bloom (¼ de resolución, sin filtrado HQ, iteraciones por nivel).
  - Prende o apaga la feature «SSAO VR» según `VrPostPolicy.AmbientOcclusion`.
  - En WebGL, que comparte Mobile_Renderer, la apaga siempre.
  - En el Editor restaura el estado de la feature al salir de Play.
  - Mira `GraphicsQuality.Platform` en vez de `IsVR`, para que el harness pueda emular el visor en el Editor. En el juego da lo mismo.
- **Bloom adaptativo en el visor** (`AdaptiveBloomGate` en `AdaptiveBloom.cs`):
  - Antes estaba atado a `PcVisuals` (`!IsVR`). Ahora corre en PC con la propuesta visual y en el visor. En WebGL no corre: no hay `AsyncGPUReadback`.
  - El píxel de medición es `xrReady`: en single-pass instanced es un arreglo de 2 capas y se lee el ojo izquierdo (capa 0). En PC no cambia nada.
- **`PostVrSetup`** (Editor, menú *SpellSimulator > Visuales PC > Post VR: AO, bloom adaptativo y sombras (post-vr19)*, o `PostVrSetup.Apply()` por MCP). Hay que correrlo **una vez** después de aplicar el patch; es idempotente:
  - Agrega al **Mobile_Renderer** la SSAO «SSAO VR» con estos valores: Source = Depth (sin prepase de normales), media resolución, Interleaved Gradient, 4 muestras, Kawase y *After Opaque*. StylizedLit no lee la textura de AO; por eso se compone sobre los opacos, como en PC_Renderer. Copia de PC la intensidad, el radio y la caída (0,4 / 0,3 / 30).
  - La deja **activa en el asset**: si quedara inactiva, URP saca sus variantes del build (`ShaderBuildPreprocessor`). El runtime la apaga donde no va.
  - Agrega al Mobile_Renderer la **misma** `AdaptiveBloomRendererFeature`, con el shader y el `PcAdaptiveBloom` de PC_Renderer.
  - En **Mobile_RPAsset** cambia el bias de las sombras de 1/1 a 0,5/0,5 (ver §4).
  - Hay que commitear los cambios de `Mobile_Renderer.asset` y `Mobile_RPAsset.asset` que hace este menú. No son ruido del Editor.

## 3. Costo (estimado, sin medir)

Quest a 72 Hz = 13,9 ms por cuadro. Resolución por ojo ≈ 1832×1920 × escala.

| Parte | Quest 2 | Quest 3 | Dónde va |
|---|---|---|---|
| Post-proceso base (textura intermedia HDR R11G11B10, resolve MSAA, pase final con ACES) | 2–3 ms | 1–1,5 ms | todos |
| Bloom ¼, 3–5 iteraciones | 0,6–1 ms | 0,3–0,5 ms | todos |
| Medición del bloom adaptativo (1×1, 57 lecturas, cada 0,2 s) | ≈0 de media; ~0,1 ms en el cuadro que mide | ídem | todos |
| SSAO: copia de profundidad MSAA + AO ½ + Kawase + composición | 3–4 ms | 1,5–2 ms | Medio y Alto |
| **Total Bajo / Medio / Alto** | **≈3–4 / 6–8 / 6–8 ms** | **≈1,5–2 / 3–4 / 3,5–4,5 ms** | |

- **Riesgo principal: Medio en Quest 2.** Si con OVR Metrics no llega a 72 Hz, se arregla con una constante: `VrPostPolicy.AmbientOcclusionMinPost = PostHigh` (AO solo en Alto). Si ni Bajo llega, el jugador baja «Post-proceso» a No y queda como antes.
- **No hay prepase de profundidad.** Mobile_Renderer tiene `CopyDepthMode = AfterOpaques` y la SSAO corre antes de los transparentes, así que URP copia la profundidad en vez de redibujar la escena.

## 4. Sombras que cambian según hacia dónde mirás

Revisé `PC_RPAsset` y `Mobile_RPAsset`, QualitySettings (`shadowProjection: 1` = Stable Fit, aunque URP siempre ajusta por esfera), el sol (`Prefabs/System/Directional Light`: bias 0,05 / 0,4, near 0,2, `m_UseViewFrustumForShadowCasterCull: 1`, override de fuerza 0,85), las pasadas ShadowCaster de StylizedLit y StylizedFoliage (en la sombra no usan `_FarFade`; está bien), `GraphicsQualityFoliage`, y si había renderers con bounds a mano o `RenderMeshInstanced` / proyectores (no hay).
**No encontré un culling que dependa de la orientación.** URP con 1 cascada ajusta la esfera al frustum del ojo, sin importar el yaw. Lo que sí explica «de un lado se ven y del otro no», de más a menos probable:

1. **Quest y WebGL: el bias 1/1 de Mobile_RPAsset borra la sombra de contacto.** Con 1 cascada y un mapa de 1024 que cubre una esfera de ~1,6 × la distancia (el FOV de VR es enorme), un texel mide ~4–7 cm. URP escala el bias por texel, así que normal bias 1 corre la sombra ~10 cm y lo fino (patas, postes, pasto, piernas) pierde la parte que toca el piso. Con el sol de espaldas, la sombra cae detrás del objeto y lo único visible era justamente esa sombra de contacto: desaparece. Mirando hacia el sol, la sombra viene hacia vos y se ve igual. **Arreglo:** bias 0,5/0,5, en proporción a PC (0,1/0,5 con 2048 y 4 cascadas). Riesgo: acné en laderas; la variante `bias_pc` del harness sirve para ver si se puede bajar más.
2. **Distancia y fundido en VR:** Bajo 12 m, Medio 20 m, Alto 30 m, con `m_CascadeBorder 0,2`, así que el fundido empieza al 80 %. Desde la plaza, mirando hacia la torre todo cae cerca y hay sombra; mirando a la pradera, casi todo pasa de 10–16 m y no hay. Depende del lugar, no de un bug. La variante `sombra_x2` lo mide. No subí las distancias: cuesta pases de sombra en el Quest.
3. **PC: el bloom adaptativo.** En zonas que mide «oscuras» el umbral baja a 0,2 (intensidad 0,6, dispersión 0,65). Casi todo brilla y el halo rellena la sombra. Si mirando hacia otro lado mide «claro», el umbral es 2 y la sombra queda nítida. La variante `sin_adapt` lo confirma o lo descarta. No toqué la calibración de `PcAdaptiveBloom`. En VR, ahora que hay adaptación, puede pasar lo mismo.
4. Parte es física: con el sol a 50° y de espaldas, la sombra (0,84 × la altura) queda casi toda tapada por el propio objeto. Con el rim del lado del sol, eso se ve como «sin sombra».

## 5. Capturas antes y después (harness, para la PC1)

`Assets/_Project/Editor/HarnessPostVrCapture.cs`, más `Logs/tanda/capturas_post-vr19.ps1`.

- **Qué captura:** emula PC, visor y WebGL en el Editor (nivel de calidad «PC» o «Mobile» + `GraphicsQuality.PlatformOverride`), en Bajo, Medio y Alto.
  - Puntos: plaza, pradera, lago e interior de la torre.
  - Direcciones: hacia el sol, de espaldas y los dos costados, a la altura de los ojos y mirando 12° hacia abajo.
- **La medida:** cada vista se dibuja dos veces, con y sin sombras del sol. `sombra` = cuánto oscurece la sombra en promedio, y `fraccion_sombra` = qué parte de la imagen está en sombra.
  - `resumen.csv` da, por punto, la sombra en cada dirección y `min_sobre_max`: 1 = igual desde todos lados; cerca de 0 = desaparece de un lado.
  - `capturas.csv` suma por fila el umbral del bloom adaptativo y la luz medida, la distancia, las cascadas, el bias, el mapa, el HDR y el post.
- **Variantes** en PC Alta, visor Media y WebGL Media: `sin_adapt`, `sombra_x2`, `bias_pc` (0,1/0,5) y `mapa_2048`.
- **Antes del patch:** usa solo APIs que ya estaban (lo compilé solo sobre main). Para «antes», aplicar solo ese archivo:
  ```powershell
  git apply --include='Assets/_Project/Editor/HarnessPostVrCapture.cs' Logs/tanda/post-vr19.patch
  .\Logs\tanda\capturas_post-vr19.ps1 antes
  ```
  Para «después»: sacar ese archivo, aplicar el patch completo, correr *Post VR* una vez y después `.\Logs\tanda\capturas_post-vr19.ps1 despues`.
  Con el Editor abierto: menú *SpellSimulator > Harness > Capturas post-vr19 (antes / despues)*.
- **Salida:** `Logs/tanda/capturas_post-vr19/<etiqueta>/`. Son ~21 configuraciones × 16 vistas, unos 25 min.
- **Límites:** el Editor no emula single-pass instanced ni el GPU del Quest. Las imágenes del visor emulado sirven para el look y para la medida de sombras, no para el costo. El costo se mide en el Quest con OVR Metrics, en Bajo, Medio y Alto. Además, el harness borra los ajustes sueltos de Ajustes → Video guardados en el Editor.

## 6. Riesgos y qué mirar en el Quest

- **Lienzos y menús con brillo:** con HDR y el umbral adaptativo en 0,2 (zonas oscuras), el blanco de la UI en el mundo puede brillar. Por eso el visor tenía el bloom apagado. Si molesta, la salida es un piso de umbral solo en el visor (no lo puse, para respetar «mismo rango que PC»).
- **Lectura del bloom adaptativo en XR:** asumo que `RequestAsyncReadback` de un arreglo 1×1×2 devuelve la capa 0 con `GetData(0)`. Si en el Quest el umbral no se mueve (`AdaptiveBloom.TargetLevel` siempre Indoor), queda el 0,5 del perfil: igual que el umbral de PC en luz media.
- **SSAO en XR:** URP la soporta en single-pass. Revisar que no aparezca un halo en los bordes de las manos. El radio de 0,3 m es el de PC.
- **Brillos de color de vértice:** ahora pasan por el tonemapping (lavanda suave, como en PC). `LdrGlow` lo detecta solo: HDR + post = sin compresión.
- Sin cambios en PC salvo el nombre del GameObject («Bloom adaptativo») y la puerta (`AdaptiveBloomGate`). WebGL queda igual: SSAO apagada y sin adaptación. El único cambio para WebGL es el bias.

## Archivos

- **Runtime:** `Scripts/Rendering/VrPostProcess.cs` (+`VrPostPolicy`), `AdaptiveBloom.cs` (+`AdaptiveBloomGate`), `AdaptiveBloomRendererFeature.cs`, `GraphicsOptions.cs`, `GraphicsQuality.cs`.
- **Editor:** `Editor/PostVrSetup.cs` (nuevo) y `Editor/HarnessPostVrCapture.cs` (nuevo). Los `.cs` nuevos van sin `.meta`: Unity los genera al importar.
- **Tests:** `Tests/EditMode/VrPostProcessTests.cs` (nuevo) y `GraphicsQualityTests.cs` (el test de presets de VR pasa a esperar HDR y post).
- **Docs:** `Docs/CHANGELOG.md`.
- **Fuera del patch:** `Logs/tanda/capturas_post-vr19.ps1`.
