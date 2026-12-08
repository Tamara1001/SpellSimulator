# Tanda arte-mapa6b (para la tanda 7): luz de las montañas que cambia con la mirada en VR, y nubes

**Necesita Build en PC1: no hace falta regenerar el mapa** (es un shader: alcanza con que Unity lo recompile al instalar). Sí hace falta un build del Quest para probarlo.

## 1. Montañas que se aclaran y oscurecen al girar la cabeza (VR)
**Causa (leída en el código):** la niebla del mapa es lineal de 60 a 240 m (`MapBuilder.SetupLighting`), y `StylizedLit.shader` la calculaba con la **profundidad de vista** (`ComputeFogFactor(positionCS.z)`), no con la distancia.
- La profundidad de un punto cambia cuando la cámara gira: es la distancia por el coseno del ángulo al centro de la vista.
- El Quest tiene un campo de unos 100°. Una montaña a 150 m tiene (150 − 60) / 180 = **50 % de niebla** mirándola de frente y, cerca del borde de la vista (50°, profundidad 96 m), **20 %**. Al girar la cabeza se aclara y se oscurece.
- En PC, con unos 60° de campo, el efecto existe pero es chico; por eso se vio en VR.
- Las montañas son justo lo que cae en la rampa de la niebla (70–200 m).

**Descartado:**
- Single-pass instanced: los pases tienen `UNITY_VERTEX_OUTPUT_STEREO` / `INITIALIZE_VERTEX_OUTPUT_STEREO`, y la posición del ojo sale por ojo.
- El rim: usa la dirección a la cámara por píxel, no el giro.
- Las normales: son de la malla, fijas.
- Las sombras: llegan a 50 m con 1 cascada en Quest (`Mobile_RPAsset`); las montañas están más lejos.

**Arreglo:** niebla por **distancia real al ojo**, igual en cualquier dirección: `ComputeFogFactorZ0ToFar(distance(positionWS, GetCameraPositionWS()))`, en el pase principal y en el del contorno de tinta. La función es de URP (`ShaderVariablesFunctions.hlsl`, la del paquete instalado).
- La niebla queda igual en el centro de la vista y un poco más densa en los bordes que antes, que es lo correcto.
- Otros shaders siguen con niebla por profundidad: `StylizedWater`, `Waterfall`, `WaterUnderside` y `MirrorSurface`. Se ven cerca, así que casi no se nota. Si se quiere todo parejo, es el mismo cambio de una línea en cada uno, pero no son míos.
- **Archivo:** `Logs/tanda/arte-mapa6b/niebla_radial.patch` → `Assets/_Project/Materials/StylizedLit.shader` (2 líneas). Aplica limpio sobre HEAD b48c6d20.
- Sin compilación offline: es un shader y csc no lo compila. Revisé que las dos funciones existan en el URP instalado y que `positionWS` esté en los dos vertex.

## 2. Nubes muy altas → arte-mapa6c (abajo)

## Chequeo en PC1 (uno solo)
En el Quest, parado en la pradera, girar la cabeza despacio de izquierda a derecha mirando una montaña: su color y su niebla no tienen que cambiar. Captura: no hace falta (es un efecto de la mirada); si se quiere una, dos fotos del visor con la montaña al centro y en el borde.

## Commit (propuesto)
```
Mapa: la niebla va por distancia real al ojo (las montañas ya no cambian de luz al girar la cabeza en VR)

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
Pathspec: `Assets/_Project/Materials/StylizedLit.shader`.

CHANGELOG: «VR: la niebla del mapa se calcula por distancia real y no por profundidad de vista; las montañas ya no se aclaran ni oscurecen al girar la cabeza (arte-mapa6b).»

---

# Tanda arte-mapa6c (para la tanda 7): nubes más bajas

**Necesita Build en PC1: no hace falta regenerar el mapa.** Alcanza con `SpellSimulator > Map > Apply Lighting`, que vuelve a escribir `_CloudBand` en `Sky.mat`, o con el Build normal, que llama a lo mismo. Después hay que commitear `Assets/_Project/Materials/Sky.mat`.

## Por qué estaban altas
Ambiente 4 (pedido de Tamara del 2026-12-07) ponía las dos franjas de nubes **por encima** de la cresta medida desde el punto de aparición.
- Con las montañas de hoy, esa cresta (percentil 85 por rumbo) da seno 0,66, unos **42° sobre el horizonte**: `Sky.mat` tiene `_CloudBand` = (0,72; 0,95; 0,68; 0,95).
- O sea, nubes de 44° a 72° de altura. En el Quest, mirando al frente, eso queda arriba del borde de la vista.

## Qué cambia (`SkyLayoutMath.CloudBand`)
El cielo se dibuja **detrás** de las montañas, así que una nube puede empezar por debajo de la cresta: la montaña tapa la base y las copas asoman por encima.
- **Franja cercana:** base = cresta − 0,28, con tope 0,40 y piso 0,12; alto 0,36.
- **Franja lejana:** base = cresta − 0,36, con tope 0,30 y piso 0,06; alto 0,26.
- **Con la cresta de hoy:** cercana 0,38–0,74 (**22°–48°**), lejana 0,30–0,56 (**17°–34°**), antes 44°–72°.

Cómo se ve:
- **Desde la pradera:** las copas de la franja cercana asoman sobre las crestas altas. En los rumbos con crestas más bajas (la mitad tiene menos de ~30°) y en el hueco del río y la cascada se ven las nubes enteras, entre 22° y 48°, cómodas a la vista en VR.
- **Desde la torre** (terraza a 15 m, sobre la loma): las crestas se ven más bajas (~30°). Aparece casi toda la franja cercana y asoma la lejana, así que las nubes quedan «a la altura de las montañas».
- Si las montañas cambian, se vuelve a medir solo con Apply Lighting, igual que antes.

## Archivos
`Logs/tanda/arte-mapa6c/nubes_mas_bajas.patch` (aplica limpio sobre HEAD d8300410):
- `Assets/_Project/Scripts/World/Map/SkyLayoutMath.cs`: constantes nuevas y `CloudBand`.
- `Assets/_Project/Editor/Map/MapSky.cs`: solo el comentario.
- `Assets/_Project/Tests/EditMode/AmbientTileMathTests.cs`: el test de la franja ahora pide que la base quede tapada por la cresta, que las copas asomen, que no pase de 0,76 y que respete los pisos.

Compilación offline contra HEAD d8300410 con esos tres archivos: Runtime, Editor y Tests EditMode con **0 errores**. Ojo: el índice de hoy no compila por una tanda a medio instalar (`LabOverlay` sin `LabOverlayMath`); no es de esta.

## Chequeo en PC1 (uno por arreglo)
- Después de Apply Lighting, `Sky.mat` tiene que tener `_CloudBand` ≈ (0,38; 0,74; 0,30; 0,56) si las montañas no cambiaron.
- **1 captura** desde el punto de aparición mirando al norte, a 1,7 m: tienen que verse copas de nubes asomando sobre las crestas, no un cielo vacío con nubes arriba de todo.
- Si sobra tiempo, **1 desde la terraza de la torre**.

## Commit (propuesto)
```
Cielo: las nubes asoman por detrás de las crestas en vez de quedar por encima (más bajas, se ven en VR)

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
Pathspec: `Assets/_Project/Scripts/World/Map/SkyLayoutMath.cs Assets/_Project/Editor/Map/MapSky.cs Assets/_Project/Tests/EditMode/AmbientTileMathTests.cs Assets/_Project/Materials/Sky.mat`.

CHANGELOG: «Cielo: las nubes bajan de 44°–72° a 22°–48°: asoman por detrás de las crestas y se ven en VR; desde la torre quedan a la altura de las montañas (arte-mapa6c).»

---

# Tanda arte-mapa6: espejo de cuerpo entero (necesita Build) — ya instalada

Base: HEAD f05a28c1. Toca solo `Assets/_Project/Editor/Map/WhaMirror.cs`, que no tiene cambios en el índice ni en el árbol de trabajo. Instalar con `git apply Logs/tanda/arte-mapa6/espejo_cuerpo_entero.patch`.

## Qué y por qué
Tamara (captura del 2026-12-08): «el espejo es muy chico y el ángulo no favorece; no puedo verme de cuerpo completo». Lo de verse de espaldas lo arregla la tanda `espejo` (cámara portal, del grimorio). Esta tanda cambia el tamaño y la colocación.

| | Antes | Ahora |
|---|---|---|
| Luna | 0,60 × 1,24 m (la del FBX) | **0,76 × 1,76 m** (`PaneWidth`, `PaneHeight`) |
| Alto de la luna | de 0,50 a 1,74 m | de **0,15** a **1,91 m** (`PaneBottom`) |
| Eje del marco | 1,12 m | 1,03 m (`AxleHeight`, calculado) |
| Inclinación | 5° hacia atrás | **2°**: el reflejo baja hasta los pies |
| Collider | 0,84 × 1,86 × 0,28 | 1,06 × 2,12 × 0,28 (mismo fondo: sigue contra el muro de 288°) |

- **Cómo:** se escalan los mismos modelos WHA, así que la moldura, el oro y el contorno son los mismos.
  - El marco se escala ×1,26 a lo ancho y ×1,42 a lo alto: el pedido decía escalarlo en alto si no queda proporcionado. La moldura queda un poco más alta que ancha; no se nota.
  - El pie se escala ×1,26 a lo ancho, para que los parantes sigan afuera del marco, y ×0,92 a lo alto, para que los pernos lleguen al eje nuevo.
  - La escala va **horneada en las mallas**, no en los transforms.
- **Cámara portal:** `PlanarMirror` (también el de la tanda `espejo`) toma la medida de la luna de `sharedMesh.bounds`, así que **lee sola las medidas nuevas, sin cambios**. `Marco/Luna` sigue siendo el mismo objeto, con escala 1.
  - Con la luna más grande, a 2 m entra el cuerpo entero. En VR, a 2 m cae en el escalón medio de la tanda `espejo` (una cámara, 256 px).
- **Lugar delante:** el espejo mira al centro de la planta baja, desde el muro de 288°. El chequeo mide con rayos lo que queda libre delante; tiene que dar ≥ 2 m.
  - Si algo queda a menos de 2 m (una estación del tutorial, por ejemplo), aviso. Lo que se movería es eso, no el espejo.

## Compilación (offline)
Contra la foto del índice con `WhaMirror.cs` parcheado: Runtime, Editor y Tests EditMode compilan con **0 errores**. El script de capturas compila con el stub.

## Chequeo y captura (después del Build; uno solo)
`Logs/tanda/arte-mapa6/capturas.RunCommand.cs` registra:
- (1) la luna: tiene que dar ~0,76 × 1,76 m, con el borde de abajo a ~0,15 m;
- (2) el lugar libre delante, a 0,3, 1,0 y 1,6 m de alto: tiene que dar ≥ 2 m.

Saca 1 captura: `Docs/Capturas/arte_mapa6/espejo_cuerpo_entero.png`, desde 2 m delante a 1,65 m de alto (los ojos).

## Commit (propuesto)
```
Torre: espejo de cuerpo entero (luna de 0,76 × 1,76 m desde 15 cm del piso, menos inclinado)

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
Pathspec: `Assets/_Project/Editor/Map/WhaMirror.cs Docs/Capturas/arte_mapa6/` (más la escena y las mallas del Build).

CHANGELOG: «Torre: el espejo de la planta baja es de cuerpo entero (luna de 0,76 × 1,76 m desde 15 cm del piso, 2° de inclinación); el reflejo toma la medida nueva solo (arte-mapa6).»
