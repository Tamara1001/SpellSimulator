# Tanda 12 `webgl-marcos`: «marcos de las ventanas de la terraza» violeta brillante en WebGL

**Necesita Build del mapa: no.** Son un shader y un script de runtime, así que alcanza con que Unity recompile y con un **build WebGL** para probar. Base: HEAD 17ffb1c1. Instalar con `git apply Logs/tanda/webgl-marcos/webgl-marcos.patch`; aplica limpio. No toca `GraphicsQualityApplier.cs` ni `MainMenu*.cs`.

## Causa (leída en el código; sin captura de WebGL para confirmar)
Lo más probable es que esos «marcos» sean las **rejas de luz de la barrera del tutorial** (`MapTutorial.Barrier`, malla `Tutorial_BarrierCage`).
- Son 60 barrotes finos con dos travesaños alrededor de la terraza, encima de las almenas y hasta 3,3 m: entre los postes del techo, desde adentro, parecen marcos de ventana.
- Su color de vértice es **HDR**: `Magic = (1,5; 0,7; 2,6)`.
- **En el Editor (PC: HDR + post-proceso con tonemapping Neutral)** ese color baja a un lavanda suave que brilla. Por eso «en el Editor se ven bien».
- **En WebGL en Media no hay HDR** (perfil liviano de la tanda 10), y en WebGL y en el visor el post-proceso lo decide el perfil. Sin tonemapping nadie baja el color: se recorta a (1; 0,7; 1), un **violeta saturado, plano y brillante**. Se ve como un relleno porque recortado no queda luz ni sombra.
- **En el Quest pasaría lo mismo:** el visor va siempre sin HDR ni post-proceso.

**Descartado:**
- **El contorno `InkOutline`:** pinta siempre `_OutlineColor` (oscuro), nunca el color de vértice. No da violeta.
- **El magenta de shader roto:** en ese caso se vería rosa en toda la torre, no solo en los marcos.
- **`DetailSample`:** solo multiplica por un gris de 0 a 1, así que no puede dar violeta. Igual lo arreglé (abajo), por el aviso del build.

## Arreglo
1. **`Rendering/LdrGlow.cs` (nuevo):** antes de dibujar cada cámara, pone la global `_GlowLdr`.
   - Vale 1 si esa cámara **no** hace tonemapping (sin HDR del pipeline, sin HDR de la cámara o sin post-proceso) y 0 si lo hace.
   - Lee lo que dejó puesto la calidad gráfica; no la cambia ni toca el applier de la PC1.
   - La lógica pura está en `LdrGlowMath`, con tests. Hace un `SetGlobalFloat` por cámara, sin allocations.
2. **`StylizedLit.shader`, pase principal:** solo en los píxeles de **brillo** (color de vértice por encima de 1, con una rampa suave) y solo con `_GlowLdr = 1`, comprime el color con `1 − e^(−x)`.
   - El violeta de las rejas queda **lavanda (0,78; 0,50; 0,93)**, el mismo tono que con tonemapping.
   - El resto de los píxeles no cambia, y en PC con post-proceso no cambia nada.
   - Sirve igual para las runas de los menhires y los brillos de los estandartes.
3. **`StylizedLit.shader`, `DetailSample` (rama móvil, la de WebGL y el Quest):**
   - Antes tenía tres `return`, que daban el aviso «potentially uninitialized variable (DetailSample)» de GLES. Ahora elige el plano sin ramas y hace una sola muestra con una sola salida.
   - El resultado es el mismo.
- **Sin cambiar:**
  - Precisión: el color de vértice va como `half4`, que llega a 65 504, así que el 2,6 no se recorta en el interpolador.
  - Keywords: `_DETAIL_TRIPLANAR` es `shader_feature_local_fragment`, y los materiales del mapa lo tienen prendido, así que la variante va al build.

## Archivos
`Logs/tanda/webgl-marcos/webgl-marcos.patch`:
- `Assets/_Project/Materials/StylizedLit.shader`: la global `_GlowLdr`, la compresión de brillos y `DetailSample` con una sola salida.
- `Assets/_Project/Scripts/Rendering/LdrGlow.cs` (nuevo): `LdrGlowMath` + el gancho por cámara.
- `Assets/_Project/Tests/EditMode/LdrGlowTests.cs` (nuevo): cuándo hay tonemapping, y que el violeta de las rejas queda lavanda sin recortarse.

`Logs/tanda/webgl-marcos/BrillosTerraza.RunCommand.cs` (no se instala): lista las mallas con color de vértice HDR alrededor de la terraza, para confirmar qué son los «marcos». Sin reflexión y sin rutas.

**Compilación offline** contra HEAD 17ffb1c1 con el parche: **Runtime, Editor y Tests EditMode, 0 errores**. El script compila con el stub.
- El shader no se puede compilar offline: lo compila Unity al instalar. Revisar que no salgan errores ni el aviso de `DetailSample` en la consola.

## Para la PC1 (en orden)
1. Aplicar el parche y esperar la compilación del shader: sin errores en la consola. Tests EditMode: `LdrGlowTests` (2) en verde.
2. **Confirmar la causa en el Editor**, sin build:
   - Correr `BrillosTerraza.RunCommand.cs` (en edición). Tiene que listar `Tutorial_BarrierCage` con color hasta 2,60.
   - En Play, en la terraza, desmarcar **Post Processing** en la cámara principal: el cambio en Play no se guarda. Así se reproduce lo de WebGL.
   - **Sin el parche** las rejas se verían violeta saturado; **con el parche** tienen que quedar lavanda, como con el post-proceso prendido.
3. **Build WebGL en Media** (por defecto). Probarlo en el navegador con el servidor local con `Content-Encoding: gzip`, subir a la terraza y sacar **1 captura**: `Docs/Capturas/webgl_marcos_terraza.png`.
   - Esperado: los marcos y rejas lavanda, no violeta saturado.
   - **Si siguen violeta:** anotar qué objeto es (el script del paso 2 dice cuáles tienen brillo) y avisame con la captura.
4. **Quest** (cuando haya build): las mismas rejas tienen que verse lavanda y no violeta.

## KNOWN_ISSUES (línea para agregar, cerrada)
`- KI-2xx (cerrado, webgl-marcos): en WebGL (y en el visor) las rejas de luz de la barrera del tutorial, sobre las almenas de la terraza, se veían violeta saturado y plano: su color de vértice es HDR (1,5; 0,7; 2,6) y sin HDR ni post-proceso no hay tonemapping que lo baje. Rendering/LdrGlow pone _GlowLdr por cámara y StylizedLit comprime solo los brillos (1 − e^−x) cuando la cámara no hace tonemapping. De paso, DetailSample (rama móvil) con una sola salida: se va el aviso «potentially uninitialized variable» de GLES.`

## Commit (propuesto)
```
WebGL y visor: los brillos del mapa (rejas de luz de la terraza) se comprimen sin tonemapping en vez de recortarse a violeta

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
Pathspec: `Assets/_Project/Materials/StylizedLit.shader Assets/_Project/Scripts/Rendering/LdrGlow.cs Assets/_Project/Scripts/Rendering/LdrGlow.cs.meta Assets/_Project/Tests/EditMode/LdrGlowTests.cs Assets/_Project/Tests/EditMode/LdrGlowTests.cs.meta Docs/Capturas/webgl_marcos_terraza.png Docs/KNOWN_ISSUES.md`.

CHANGELOG: «WebGL y visor: sin HDR ni post-proceso los colores de vértice HDR (rejas de luz de la barrera en la terraza, runas, estandartes) se recortaban a violeta saturado; ahora `StylizedLit` los comprime cuando la cámara no hace tonemapping (`Rendering/LdrGlow`) y quedan lavanda como en PC. `DetailSample` sin el aviso de GLES (webgl-marcos).»
