# Auditoría de render — SpellSimulator (solo lectura, PC2, 2026-12-08)

Esta auditoría se hizo leyendo el código y los assets, sin abrir Unity. **Ningún número de ms está medido.** Son estimaciones por orden de magnitud y la PC1 tiene que confirmarlas con las mediciones de cada hallazgo. No se modificó nada del proyecto.

## Qué corre hoy en cada plataforma (leído del código)

| | Quest (VR, «Media» por defecto) | PC («Alta» por defecto) | WebGL («Media» por defecto) |
|---|---|---|---|
| RP asset / renderer | `Mobile_RPAsset` / `Mobile_Renderer` (Forward) | `PC_RPAsset` / `PC_Renderer` (Forward+) | **`Mobile_RPAsset`** (`QualitySettings`: WebGL → nivel 0 «Mobile») |
| Escala de render | 1,0 (`VrScales[2]`, pisa el 0,8 del asset) + foveated 0,7 | 1,0 | tope 1080p |
| MSAA | 4x | 4x | 1x |
| HDR | apagado (HDR = bloom) | prendido | apagado |
| Post-proceso | apagado (`VrPostProcess` no actúa con Post = No) | bloom, tonemapping, color, viñeta, grano, motion blur de cámara | Bajo (tonemap + color) |
| Sombras | 20 m, 1 cascada, 1024, duras | 60 m, 4 cascadas, 2048, suaves (calidad alta) | 20 m, 1 cascada |
| Contorno de pantalla (`OutlineRendererFeature`) | apagado (strength 0) | **prendido con normales** (prepase DepthNormals) | apagado |
| Contorno de malla (pase `InkOutline`) | ancho 0,5 | ancho 1,0 | ancho 0,5 |
| SSAO | no | sí, a resolución completa | no |
| Follaje (`GraphicsQualityFoliage`) | hasta 80 m | todo | hasta 80 m |

Escena `Pradera.unity`, contada en el YAML:
- **2760 MeshRenderers**, de los que **2152 proyectan sombra**.
- **0 LODGroup**.
- 22 luces puntuales o spot, todas realtime y sin sombra.
- Solo **558 de 3685 GameObjects son estáticos**.
- El material `Stylized` (StylizedLit) está en **1637 renderers**, y 1519 de ellos proyectan sombra.
- Hay unos 300 textos TextMeshPro en el mundo.

---

## Hallazgos por impacto (Quest primero)

### 1. StylizedLit no es compatible con el SRP Batcher — CPU de render, las tres plataformas
- **Qué pasa:**
  - `UsePass "Universal Render Pipeline/Lit/ShadowCaster"` (`Materials/StylizedLit.shader:690`) mete un pase con el `UnityPerMaterial` de URP Lit, que es distinto del de StylizedLit.
  - Unity marca el shader entero como «not compatible» («UnityPerMaterial CBuffer inconsistent size»).
  - Por eso los 1637 renderers de `Stylized` (y el resto de los materiales StylizedLit: rocas, techo, la tienda) se dibujan como draws sueltos, cada uno con su propio set-up de material.
  - Casi nada es estático, así que el batching estático tampoco los junta.
  - De paso, la sombra del pasto y de las telas no sigue el viento (el comentario del shader lo admite).
- **Agravante:** `ElementReactive.RefreshLook` (`Scripts/Reactions/ElementReactive.cs:157-173`) **siempre** le pone un MaterialPropertyBlock con el tinte a su renderer, aunque no esté quemado. Un renderer con MPB sale del SRP Batcher aunque el shader sea compatible.
- **Cambio:**
  1. Escribir un pase `ShadowCaster` propio dentro de StylizedLit. Que use `HLSLINCLUDE` con el mismo CBUFFER, `ApplyClothOS`/`ApplyAmbientSway`, `ApplyShadowBias` y `_CASTING_PUNCTUAL_LIGHT_SHADOW`, como ya lo hace `StylizedFoliage.shader:290`.
  2. En `ElementReactive`, si el tinte es el base y no hay quemado, `SetPropertyBlock(null)` (como hace `FoliageBurn.cs:211`).
- **Impacto estimado:**
  - Quest: −2 a −5 ms de hilo de render en la pradera, por los miles de draws × pases.
  - PC: −2 a −4 ms de CPU de render.
  - **WebGL: lo más grande de toda la lista**, porque tiene un solo hilo y los draws los paga el hilo principal.
- **Riesgo visual:** ninguno. La sombra del pasto pasa a moverse con el viento, que es una mejora.
- **Cómo medirlo:**
  - Inspector del shader: «SRP Batcher: not compatible» antes y «compatible» después (10 s).
  - Frame Debugger: los «SRP Batch» reemplazan a los «Draw Mesh» sueltos.
  - Profiler: el hilo de render (`RenderLoop.DrawSRPBatcher` frente a `RenderLoop.Draw`).
  - OVR Metrics: «CPU Level» y el tiempo de CPU de la app, parado en el Nexo mirando la pradera.

### 2. El pase `InkOutline` se dibuja siempre, aunque el contorno esté apagado o desvanecido — GPU (vértices) y CPU
- **Qué pasa:**
  - Cada objeto StylizedLit tiene un segundo pase (`SRPDefaultUnlit`, `Cull Front`) que vuelve a transformar toda la malla (`StylizedLit.shader:~777`).
  - Con `_InkOutlineOff = 1` (Contornos = No) o más allá de `_OutlineFadeDist.y` (40 m), el ancho queda en 0, pero el pase **igual se emite**: vértices, rasterizado de las caras traseras, test de profundidad y un draw más.
  - Las mallas son flat-shaded con vértices sin compartir: unos 161k triángulos ≈ 480k vértices, que este pase duplica.
- **Cambio:**
  1. Contorno apagado: `material.SetShaderPassEnabled("SRPDefaultUnlit", false)` sobre los materiales StylizedLit desde el aplicador de calidad. **`GraphicsQualityApplier` es de la PC1: es una propuesta.**
  2. Lo que siempre queda a más de 40 m: darle un material sin el pase, por ejemplo `Stylized_SinTinta` con el pase deshabilitado en el asset. Eso es FarRange, MountainPines, las montañas y el cordón lejano, y los sectores de terreno lejanos.
  3. Alternativa: un `shader_feature_local _INK_OUTLINE` no sirve para sacar un pase. Lo correcto es `SetShaderPassEnabled` o un material aparte.
- **Impacto estimado:**
  - Quest: −1 a −3 ms (entre 30 y 45 % menos de vértices opacos, más unos 1600 draws menos si el n.º 1 no está hecho).
  - PC: −0,5 a −1,5 ms.
  - WebGL: notable en CPU.
- **Riesgo visual:** ninguno donde el ancho ya es 0. El contorno de cerca no cambia.
- **Cómo medirlo:**
  - Frame Debugger: contar los draws «InkOutline» con Contornos = No (hoy debería haber cientos).
  - Ver la cantidad de vértices en las Stats.
  - En el Quest, OVR Metrics «GPU Time» y las métricas de `ovrgpuprofiler` (vertex shading).

### 3. Los pinos de la ladera entran enteros en el mapa de sombras y no se recortan por vista — GPU, sobre todo en Quest
- **Qué pasa:**
  - Unos 500 pinos combinados en **4 mallas de cuadrante** (`MapBuilder.cs:662-666`; las copas de tarjetas, en `FoliageAllTrees.cs:186-209`).
  - El helper `Part` les pone `ShadowCastingMode.On` (`FoliageAllTrees.cs:255`).
  - El bounds de cada pieza abarca medio mapa, así que **siempre** corta el frustum de la cascada. Todas las copas, con alpha test, se rasterizan en el mapa de sombras cada cuadro.
  - Todo eso, aunque estén a más de 66 m y la distancia de sombra sea 20 m: no pueden sombrear nada jugable.
  - En la vista pasa lo mismo: mirando cualquier cuadrante se dibujan todos sus pinos, también los de atrás de la cámara dentro del cuadrante.
- **Cambio:**
  1. Copas y troncos de `MountainPines_*` con `ShadowCastingMode.Off` y `receiveShadows = false`, como ya tiene `FarRange`.
  2. Partir en 16 a 32 sectores en vez de 4.
  3. Material sin `InkOutline` (ver n.º 2).
  4. Lo mismo vale para el terreno de montaña, si es una sola malla.
- **Impacto estimado:**
  - Quest: −1 a −3 ms de GPU (el alpha test en un pase de solo profundidad es caro en GPU por mosaicos).
  - PC: −0,5 a −2 ms, porque hoy los pinos pueden entrar en hasta 4 cascadas.
- **Riesgo visual:** nulo. Están fuera del alcance de la sombra.
- **Cómo medirlo:**
  - Frame Debugger, pase `MainLightShadow`: buscar `MountainPines_*/Crowns` y sus triángulos.
  - Quest: OVR Metrics GPU antes y después, mirando hacia la montaña desde la terraza.

### 4. Follaje de tarjetas: alpha test con doble cara y sin LOD — overdraw y sombras
- **Qué pasa:**
  - `StylizedFoliage` usa `clip()` + `Cull Off` + `AlphaToMask` (`StylizedFoliage.shader:179, 236`). En Adreno, `discard` desactiva el rechazo temprano por profundidad (LRZ) de esos draws, y las copas se encimen tarjeta sobre tarjeta.
  - Cada árbol del valle tiene `LeafCards` + `LeafLoose`, y todos proyectan sombra: los >150 renderers que sumó el follaje, contados en la escena: Bush/BushLeaves 128 y TreePine/Oak/Bush unos 220 slots con sombra.
  - `GraphicsQualityFoliage` solo recorta `Grass`, `Bushes`, `Flowers` y `BushGroups` (`GraphicsQualityFoliage.cs:17`): **las copas de los árboles nunca se recortan por distancia**. Tampoco hay `LODGroup`.
  - En Quest el MSAA 4x hace útil el `AlphaToMask`, y conviene dejarlo. En PC Baja (MSAA 1x) no aporta nada.
- **Cambio:**
  1. Agregar a los árboles un `LODGroup`: LOD0 con tarjetas, LOD1 con la copa facetada vieja (ya existe en la malla CC0, submalla 1) a partir de unos 35 m, y recorte a más de 120 m. Sin crossfade en Quest.
  2. `LeafLoose` sin sombra y recortado por distancia (sumarlo a `Roots`).
  3. Bajar en Quest la cantidad de tarjetas por copa (parámetro de `FoliageCards.BuildCrown`).
- **Impacto estimado:**
  - Quest: −1 a −4 ms según hacia dónde se mire (lo peor es la terraza mirando el bosque).
  - PC: −0,5 a −1 ms.
- **Riesgo visual:** bajo y medio. El salto de LOD puede notarse: hay que elegir bien la distancia.
- **Cómo medirlo:**
  - Quest: `ovrgpuprofiler -m` (fragmentos descartados, %LRZ) y OVR Metrics GPU desde la terraza.
  - PC: vista *Overdraw* del Scene View (Rendering Debugger → Overdraw) y Frame Debugger, cola `AlphaTest`.

### 5. Tironcitos por compilar variantes y PSO la primera vez — picos en Quest y WebGL
- **Qué pasa:** hay cambios globales que pasan **todos** los materiales StylizedLit y StylizedFoliage a otra variante de golpe:
  - `_GRASS_BURN`, que la enciende `GrassFire.cs:823` con el primer pasto quemado.
  - `_ADDITIONAL_LIGHTS`, que URP prende cuando aparece la primera luz adicional visible: la del hechizo en `SpellManifestation.cs:224`, la del libro en `LibraryBook.cs:94`, las velas al acercarse.
  - Las sombras al cambiar la calidad.

  La primera vez que se usa cada combinación, Vulkan crea el pipeline y el driver carga el programa: un pico de 30 a 300 ms por combinación. `ShaderWarmup` solo cubre TMP, sprites y partículas de URP, y sin keywords.
- **Cambio:**
  1. Unity 6 tiene **`GraphicsStateCollection`**: grabar una sesión en el Quest en la PC1 (lanzar los cuatro elementos, prender pasto, abrir el grimorio, pasar por el espejo, ir a la cueva), guardar la colección y llamar a `WarmUp` detrás de la pantalla de carga.
  2. Para WebGL, una `ShaderVariantCollection` con las mismas variantes.
- **Impacto estimado:** elimina picos de 1 a 3 cuadros (30 a 300 ms) en el primer hechizo, el primer fuego y la primera vela. Es lo que más se parece a los «tironcitos ocasionales».
- **Riesgo visual:** ninguno.
- **Cómo medirlo:**
  - Development build con *Log Shader Compilation* (Player Settings): imprime cada variante que se compila en el juego.
  - Profiler: picos con `Shader.CreateGPUProgram` o `CreateGraphicsPipeline`.
  - OVR Metrics: cuadros perdidos (*stale frames*) en el primer hechizo de la sesión frente al segundo.

### 6. Partículas: sistemas creados en cada hechizo y fuego con láminas encimadas — CPU en el lanzamiento y GPU en los incendios
- **Qué pasa:**
  - `ElementVfx.Create`, `CastFlourish` y `SpellManifestation` hacen `AddComponent<ParticleSystem>` en cada hechizo y destruyen el objeto al final (`SpellManifestation.cs:291`). No hay pool.
  - `BurnEffect` arma hasta 6 sistemas por objeto que arde: cuerpo `FireSheet`, humo, brillo, chispas y nubes de brasas. Esos se crean una vez por objeto y después se reusan (`ElementReactive.SetFlames`), lo cual está bien.
  - `FireSheet` son «láminas anchas encimadas»: el overdraw transparente es caro en Quest.
  - Las capas ricas de fuego ya se apagan en VR (`RichLayersMinScale = 0.75` > `VrScale = 0.5`), lo cual está bien.
  - Los materiales son compartidos (`sharedMaterial`), así que no se duplican.
- **Cambio:**
  1. Pool por elemento: precalentar un juego de pistas por elemento al cargar y reusarlo.
  2. `ParticleSystemRenderer.maxParticleSize` en unos 0,25 en VR, para que una lámina pegada a la cara no cubra media pantalla.
  3. En VR, menos láminas por celda en `CreateGround`.
- **Impacto estimado:**
  - Quest: −1 a −3 ms de GPU con el pasto en llamas, y picos de CPU de unos 2 a 10 ms menos en el cuadro del lanzamiento.
  - PC y WebGL: CPU parecido; la GPU sobra.
- **Riesgo visual:** bajo.
- **Cómo medirlo:**
  - Profiler: *GC Alloc* y `ParticleSystem.*` en el cuadro del hechizo.
  - Frame Debugger: cantidad de draws transparentes durante un incendio.
  - OVR Metrics GPU durante el incendio del pasto.

### 7. El espejo (`World/PlanarMirror.cs`) — por qué laguea y se ve pixelado (para quien lo replantee)
- **Cómo está hecho:**
  - Se dibuja en `Application.onBeforeRender`, con una o dos cámaras extra que URP renderiza completas: culling, opacos con los dos pases de StylizedLit, transparentes y skybox.
  - Usa la máscara de capas de la cámara principal y un frustum fuera de eje por la luna.
  - Dibuja en una `RenderTexture` ARGB32 sin MSAA ni mips.
- **Por qué laguea al pasar por delante:**
  1. **Reasignación de texturas:**
     - El tamaño depende del nivel por distancia (`MirrorPortalMath.cs:93-95`: VR 384/256/160 px, PC 720/480/320 px).
     - Cada cambio de nivel hace `Release` + `Destroy` + `new RenderTexture` + `Create` (`PlanarMirror.cs:160-169`). Al pasar caminando se cruzan los tres niveles a la ida y a la vuelta.
     - En VR, el nivel cercano además crea la segunda textura (estéreo).
     - Cada asignación es un pico en el Quest (memoria de GPU y framebuffers de Vulkan nuevos).
  2. **En PC la cámara del espejo es `CameraType.Game`** (`PlanarMirror.cs:200`), así que le corren todos los renderer features del `PC_Renderer`:
     - el contorno de pantalla con **prepase DepthNormals de toda la escena**;
     - **SSAO a resolución completa**;
     - el tinte bajo el agua.
  3. Además, en los niveles Cerca y Medio de PC lleva `renderShadows = true` (`PlanarMirror.cs:185`): URP **vuelve a dibujar el mapa de sombras con 4 cascadas** para esa cámara.

  Es una segunda escena completa justo cuando el espejo se vuelve visible.
  4. En VR, el estéreo de cerca son **dos cámaras separadas**, sin single-pass: culling y draws dos veces.
- **Por qué se ve pixelado:**
  - La altura de la textura es fija por nivel y no depende de cuánto ocupa la luna en pantalla. La luna es de cuerpo entero: de cerca ocupa media vista y se estiran 384 px (VR) o 720 px (PC) a más de 1000 px del ojo.
  - Sin MSAA, sin mips y con filtrado bilineal.
- **Recomendaciones para el replanteo:**
  1. Asignar **una vez** la textura del tamaño máximo y variar solo el viewport, o usar `RTHandles` con escala dinámica. Nunca reasignar mientras se camina.
  2. Tamaño según la altura proyectada de la luna en píxeles del ojo × 0,5 a 0,75, con tope.
  3. Un **renderer propio para el espejo** en la lista del RP asset (sin features, sin SSAO, sin contorno de pantalla), elegido con `UniversalAdditionalCameraData.SetRenderer(i)`, y `CameraType.Reflection` siempre. Sombras apagadas.
  4. Restringir la máscara de capas a lo que se ve desde el cuarto (interior de la torre, avatar).
  5. MSAA 2x en la textura en PC.
  6. En VR: estéreo real solo en el nivel Cerca, a 36 Hz alternando ojos. En los demás niveles, una *reflection probe* horneada con box projection en vez de una cámara.
- **Impacto estimado:**
  - PC: −2 a −6 ms mientras se ve el espejo, y desaparece el pico al entrar en rango.
  - Quest: −2 a −5 ms de cerca, sin picos por reasignación.
- **Riesgo visual:** sube la nitidez. Con la probe, el reflejo lejano deja de mostrar al jugador.
- **Cómo medirlo:**
  - Frame Debugger: buscar las cámaras `EspejoCamara_0/1` y sus pases (SSAO, DepthNormals, MainLightShadow).
  - Profiler: `Inl_ScriptableRenderer.Execute` por cámara y *GC/Gfx alloc* al cruzar los niveles.
  - Quest: OVR Metrics caminando de 4 m a 1 m frente al espejo.

### 8. Costo de fragmento del terreno (`StylizedGround`, `_GROUND_TEX`) — GPU de Quest, ocupa casi toda la pantalla
- **Qué pasa:** por píxel de terreno (`StylizedLit.shader:470-530`):
  - la máscara pintada, más 2 `SplatNoise` para la deformación y 1 para las islas (12 hashes y 3 interpolaciones de valor);
  - pasto, arena y tierra (3 muestras), más tierra 2 (con branch);
  - roca triplanar: 3 albedo y **3 mapas de normales** (con branch);
  - en la montaña, `GroundNoise` para la nieve.

  En total, hasta unas 11 texturas más el ruido. Además, `Stylized.mat` tiene `_DetailOn = 1`: el detalle triplanar suma 3 muestras donde la malla no trae UV2. Con `_GRASS_BURN` se suma `BurntGround.hlsl`, con 4 fbm de ruido por píxel.

  Todo está en `float`. Desde KI-104 no se usa `half`, por WebGL.
- **Cambio:**
  1. Hornear en una textura de control (RGBA, de 1024 a 2048) la deformación y las islas de la máscara. Si no, `SplatNoise` corre por píxel para siempre. Se puede hacer en el Editor con las mismas cuentas que `GroundSplat.cs`.
  2. En Quest, roca con una sola proyección (el eje dominante), o sin mapa de normales a más de unos 20 m.
  3. Precisión: `half` solo con `SHADER_API_MOBILE` o `SHADER_API_VULKAN`, y `float` en WebGL (respeta KI-104).
  4. La línea de nieve, al color de vértice.
- **Impacto estimado:** Quest −0,5 a −2 ms. PC y WebGL, poco.
- **Riesgo visual:** bajo, si el horneado reproduce el mismo borde.
- **Cómo medirlo:**
  - Quest: `ovrgpuprofiler` (*fragment ALU*, *texture fetch stall*) mirando el suelo desde la terraza.
  - Comparar con un material de prueba sin `_UseSplat`.

### 9. Ajustes de URP — de bajo riesgo
**`Mobile_RPAsset`:**
- Es de Damián: son propuestas.
- `m_SupportsLightLayers: 1`, pero los 2787 renderers usan la capa 1, es decir que no se usan capas de luz. Apagarlo saca la variante `_LIGHT_LAYERS` y el chequeo por luz.
- `m_AdditionalLightsPerObjectLimit: 4` con Forward y 22 luces. Bajarlo a 2 en Mobile reduce el loop de luces por píxel y la lista por objeto en la CPU. Riesgo: velas que se apagan en objetos con muchas cerca.
- `m_SupportsHDR: 1` y `m_RenderScale: 0.8` los pisa el runtime: no hacen daño.

**OpenXR (Android):**
- `m_symmetricProjection: 0` y `m_optimizeMultiviewRenderRegions: 0`. En Quest 3 con Vulkan, prender las dos ahorra GPU (las regiones de multiview recortan lo que el lente no ve).
- El foveated ya está prendido (feature de Android en 1, nivel 0,7).

**Escala de render en VR Media = 1,0:**
- Con MSAA 4x y foveated está bien si hay margen.
- Si no lo hay, 0,9 es el ajuste más barato (−15 a −20 % de fragmentos).
- Adaptive Performance solo está como módulo, sin proveedor para Quest: no hace nada.

**Impacto:** Quest −0,5 a −1,5 ms en conjunto.

**Cómo medirlo:** OVR Metrics GPU, alternando de a un cambio en la misma posición.

### 10. Contorno de pantalla, SSAO y sombras en PC Alta — GPU y CPU de PC
- **Qué pasa:** en PC Alta corren **dos sistemas de contorno a la vez**: `InkOutline` de malla con ancho 1 y `OutlineRendererFeature` con normales.
  - El de pantalla pide el prepase DepthNormals (todos los StylizedLit otra vez) y `requiresIntermediateTexture`.
  - SSAO completo: `Downsample: 0`, `BlurQuality` alto.
  - Sombras de 4 cascadas a 60 m con suaves de calidad alta y 2152 renderers que proyectan sombra.
  - Cada StylizedLit puede llegar a 7 pases: DepthNormals, forward, tinta y hasta 4 cascadas.
- **Cambio:**
  - En Alta, elegir un solo contorno: el de pantalla sin normales (solo profundidad, 5 lecturas) más la tinta, o solo la tinta.
  - SSAO con `Downsample` en Media, o fuente Depth.
  - 3 cascadas en Alta.
  - `Camera.layerCullDistances` (afecta también a las sombras) para una capa de props chicos a unos 25 m.
  - Son de Damián (renderer) y de la PC1 (`GraphicsOptions`): son propuestas.
- **Impacto estimado:** PC −1 a −3 ms de GPU y −1 a −2 ms de CPU de render.
- **Riesgo visual:** medio. El contorno por normales marca aristas interiores que la tinta no marca: hay que compararlo con Tamara.
- **Cómo medirlo:** Profiler GPU (*GPU Usage*): los pases `DepthNormalPrepass`, `SSAO`, `MainLightShadow` y `Outline`. Frame Debugger.

### Otros (menores)
- **Post-proceso de PC:**
  - Motion blur de cámara de calidad baja con intensidad 0,08: unos 0,2 a 0,4 ms a 1080p. Ya está apagado en WebGL y VR.
  - El bloom adaptativo mide luminancia a 5 Hz con lectura asíncrona de 1 píxel: despreciable.
  - El bloom, a media resolución con 6 iteraciones y sin HQ: razonable. En Media, `downscale = Quarter`.
- **`VrPostProcess` (de Damián):**
  - Solo actúa si Post-proceso ≥ Bajo en VR, y por defecto está apagado.
  - Si alguien lo prende, son un bloom a un cuarto de resolución y un uber pass con color: unos 1,5 a 3 ms en Quest, más el paso a textura intermedia.
  - Conviene que la hoja de Ajustes avise del costo.
- **`PortalTransition` y `Underwater`:** se cortan solos cuando están inactivos (`strength <= 0` o fuera del agua). Cuando actúan, piden textura intermedia: solo durante la transición.
- **Contorno de pantalla en WebGL Alta:** con Contornos = Completos se prende el pase de profundidad + textura intermedia sobre `Mobile_Renderer`. Es caro para WebGL: dejar Finos como tope en WebGL.
- **Agua:** de 4 a 16 ondas analíticas según la distancia, 2 lecturas de ruido y sin textura de profundidad: bien.
- **MagicBarrier:** aditivo procedural, un pase, 4 cortinas: bien en Quest salvo de muy cerca (overdraw de pantalla completa si se mete la cabeza en la cortina).
- **Unos 300 textos TMP en el mundo:**
  - No son SRP Batcher y cada uno es un draw.
  - Recortar por distancia (como el follaje) los carteles lejanos.
  - Muchos están en el Archivo, donde también pesan los lienzos con `RenderTexture` (KI-141).
- **`MeshSmoothing.cs`:**
  - Solo corre en el Build: costo cero en el juego.
  - Oportunidad: después de suavizar, **soldar** los vértices con la misma posición, normal, color y UV. Las rocas suavizadas quedan con vértices duplicados innecesarios, que pagan el pase principal, `InkOutline` y la sombra.
  - Hay que conservar la tangente (normal suave del contorno) como parte de la clave.
- **Variantes:**
  - Cada pase forward de StylizedLit y Foliage combina `multi_compile` de sombras ×4, suaves ×2, luces ×3, cluster ×2, niebla ×4 y `_GRASS_BURN` ×2, más `shader_feature_local` ×4 ×2, instancing y estéreo.
  - El stripping de URP saca lo que los assets no usan (cluster en Forward, sombras de pantalla, suaves en Mobile), y los `shader_feature` están bien usados.
  - El costo real no es el tamaño del build sino los picos del n.º 5.

---

## Top 10 (orden propuesto, ganancia frente a riesgo)

| # | Cambio | Quest | PC | WebGL | Riesgo | Dueño |
|---|---|---|---|---|---|---|
| 1 | ShadowCaster propio en StylizedLit (SRP Batcher compatible) + MPB solo si hace falta en `ElementReactive` | −2 a −5 ms CPU | −2 a −4 ms CPU | muy alto (un solo hilo) | ninguno | PC2 (shader, Reactions) |
| 2 | Pinos de la ladera sin sombra, en 16-32 sectores y sin tinta | −1 a −3 ms GPU | −0,5 a −2 ms | medio | nulo | PC2 (Editor/Map) + Build |
| 3 | No emitir `InkOutline` con el contorno apagado ni en la geometría lejana (`SetShaderPassEnabled` o material sin tinta) | −1 a −3 ms | −0,5 a −1,5 ms | alto (CPU) | nulo | PC1 (`GraphicsQualityApplier`) + PC2 (materiales) |
| 4 | `GraphicsStateCollection` (Quest) y `ShaderVariantCollection` (WebGL) grabadas y precalentadas al cargar | picos de 30 a 300 ms → 0 | picos menores | picos → 0 | ninguno | PC1 graba, PC2 integra |
| 5 | Espejo: textura fija, renderer propio sin features ni sombras, `Reflection` siempre, probe para lo lejano | −2 a −5 ms + sin picos | −2 a −6 ms | medio | positivo | equipo del espejo |
| 6 | LOD y recorte por distancia de las copas, `LeafLoose` sin sombra | −1 a −4 ms | −0,5 a −1 ms | medio | bajo y medio | PC2 (Editor/Map, Foliage) |
| 7 | Pool de partículas por elemento + `maxParticleSize` en VR | −1 a −3 ms GPU en incendios, picos de CPU al lanzar | picos de CPU | picos de CPU | bajo | PC2 (Output) |
| 8 | Terreno: hornear la deformación de la máscara, roca de una proyección en Quest, `half` solo en mobile | −0,5 a −2 ms | poco | poco | bajo | PC2 (shader, Editor) |
| 9 | URP Mobile: sin light layers y luces por objeto a 2; OpenXR con proyección simétrica y regiones de multiview | −0,5 a −1,5 ms | — | poco | bajo | Damián (asset), PC1 (XR) |
| 10 | PC Alta: un solo contorno, SSAO con downsample, 3 cascadas, `layerCullDistances` para props chicos | — | −1 a −3 ms GPU | — | medio (estética) | Damián, PC1 |

**Orden de medición sugerido en la PC1:**
1. Captura base: OVR Metrics + Profiler en el Nexo mirando la pradera, en la terraza mirando el bosque, frente al espejo y con el pasto en llamas.
2. Aplicar del n.º 1 al n.º 3, que no tocan el aspecto.
3. Repetir las mismas cuatro tomas.
4. Recién después, del n.º 4 al n.º 10.

**Pendiente de confirmar en la PC1:**
- Que WebGL realmente corre con `Mobile_RPAsset` (lo dice `QualitySettings`, pero los docs suponen el de PC).
- El mensaje exacto del inspector del shader para el n.º 1.
