# espejo18 — espejo falso (PC2, 2026-12-08)

**Patch:** `Logs/tanda/espejo18.patch`, sobre `origin/pc2` 45ff2f04 (ya trae sin-celshading y multiplayer6).
- Comprobado con `git apply --check` sobre un export de ese commit.
- 14 archivos: 6 nuevos, 3 shaders nuevos y 5 modificados. Sin commits.
- No toca `RPAsset`, post-proceso, `GraphicsQuality*`, NetPlayer, RemoteAvatarPose, BodyTurnMath, `.unity`, `.prefab` ni `.mat`.

**Hay que regenerar el mapa** (`Map > Build Pradera`), o como mínimo correr el menú nuevo **`SpellSimulator > Map > Hornear reflejo del espejo`**:
- **El tamaño nuevo de la luna** solo entra con el Build.
- **El cuarto reflejado** sale del Build o del menú.
- Sin ninguno de los dos, el espejo igual funciona sin cámara, pero solo refleja los cuerpos sobre un fondo de niebla.

## Qué cambia
| | Antes (espejo11) | Ahora |
|---|---|---|
| Luna | 0,76 × 1,76 m, borde de abajo a 0,15 m | **0,90 × 1,90 m, desde 0,10 m**. Arriba llega a 2,0 m: entra entero un jugador de 1,75 m con sombrero, de pie a 1–2 m, también en VR |
| Reflejo | 1 o 2 cámaras (una por ojo en VR) que dibujan en RenderTextures | **cero cámaras y cero RenderTextures**. Detrás del vidrio hay una copia reflejada del cuarto y de los cuerpos |
| Cuerpos | los veía la cámara del reflejo (capa LocalAvatar) | **todos los cercanos, el local y los remotos**, con pose, manos, cabeza, pelo, sombrero y ropa |
| Alcance | profundidad de 10 a 30 m | **4 m**. Entre 2,5 y 4 m detrás del vidrio se funde a una niebla del color del ambiente; lo de más lejos no se copia |
| Personalizar | E o gatillo apuntando | igual: `MirrorWardrobe` no cambió |

## Cómo funciona
1. **La luna abre el hueco con stencil.** Con el reflejo prendido, PlanarMirror le cambia a la luna el material pintado por tres materiales compartidos (`MirrorMaterials.Pane`). Todos van en colas opacas, después de la geometría normal:
   - **Marca (2050):** con la profundidad normal, marca el bit 64 donde la luna se ve. Si algo está delante, la luna no se marca ahí.
   - **Borrado (2051):** donde está la marca, pinta la niebla del espejo y lleva la z al fondo. Así, por el hueco no se ve la pared de atrás.
   - **Copias (2060):** se dibujan solo donde está la marca (stencil Equal).
   - **Sello (2070):** vuelve a escribir la z de la luna. Lo que venga después (pasto de afuera en AlphaTest, partículas) no se ve por el hueco. Encima pinta un velo: el color pintado con alfa `1 − fundido` más un brillo leve del vidrio.
2. **Cuarto reflejado** (`WhaMirror.BakeReflection`, en el Build):
   - Toma la geometría StylizedLit que está hasta 4 m delante de la luna, en ±3,5 m de ancho y entre −0,3 y 4,6 m de alto.
   - Deja afuera el espejo y lo que tiene Rigidbody.
   - La refleja en el plano de la luna, recorta lo que cruza el plano (ningún pedazo queda delante del vidrio) e invierte el orden de los vértices.
   - Guarda **una sola malla** con un submesh por material: `Art/Generated/Wha_MirrorReflection_WhaMirror.asset`. Va en el hijo `Reflejo` de la raíz del espejo, que no es estático y queda apagado; lo prende el espejo.
   - **Una copia de material por material de origen**, no por objeto: `Materials/Reflejo/<material>_Reflejo.mat`, con `_MirrorCopy` = 1 y stencil Equal, en la cola 2060, sin sombra propia ni pases de profundidad.
   - Corre antes de `MeshReadability.Apply`, para que las mallas todavía sean legibles. El menú vuelve a prender Read/Write, hornea y lo apaga de nuevo.
3. **StylizedLit**, para que la copia se vea igual que el original:
   - Con `_MirrorCopy` = 1, el fragment refleja posición, normal y vista antes de iluminar. Así usa la misma sombra, las mismas texturas proyectadas en el mundo (suelo, roca, tejas, detalle) y el mismo rim que el original, aunque esté «afuera» de la torre. Al final se funde a la niebla.
   - Es un float del CBUFFER y una rama uniforme: **sin variantes nuevas, sin discard** (no se pierde early-z en el Quest) y el **SRP Batcher queda igual**.
   - El stencil va por propiedad (`_MirrorStencilComp`, con Always por defecto) en ForwardLit e InkOutline. En los demás materiales no cambia nada. El reflejo conserva el contorno de tinta.
4. **Cuerpos** (`MirrorAvatarCopy`, `MirrorSubjects`):
   - PlayerAvatar registra con 2 líneas el cuerpo local (`Start`) y cada cuerpo remoto (`CreateRemote`).
   - Por cada SkinnedMeshRenderer hay un clon que **comparte malla y huesos** con el original: la pose sale sola, sin copiar transforms, así que funcionan la marcha, las manos, la cabeza, el giro del cuerpo de multiplayer6 y la pose de VR.
   - El `rootBone` del clon es un ancla puesta en el lugar reflejado, para que el culling lo vea donde se dibuja. Si no, un remoto que está a tu espalda desaparecería del espejo.
   - El pelo y las mallas sueltas se dibujan con `Graphics.RenderMesh`, con `worldBounds` reflejado.
   - Todo usa `Resources/MirrorAvatar.shader`, una copia por material de avatar. Refleja en el vértice, ilumina en el punto original con la luz principal, su sombra y el ambiente (así no le pega el sol del otro lado de la pared), respeta el recorte de la cara y lee `_BaseMap` y `_BaseColor` como URP Lit.
   - Los property blocks del aspecto (piel, túnica, capa, cara) se copian cada 10 cuadros. Si cambia el peinado, el clon se rearma: lo detecta un chequeo cada 30 cuadros, sin asignaciones.
5. **Cuándo se prende** (`PlanarMirror.Prepare`, en LateUpdate y después de las poses):
   - Las mismas reglas que antes: jugador adelante, a menos de 4 m (3,5 en VR) del punto más cercano de la luna, con la luna en vista, y un fundido de 0,25 s.
   - Los cuerpos solo se reflejan si están a menos de 4 m delante del vidrio y a ±3,5 m de costado.
   - Si no se cumple, la luna queda pintada y se apagan el cuarto y los clones: no se skinnea, no se dibuja y el costo es cero.

## Costo
- **Se ahorra:** las cámaras del reflejo (en VR, 2 pasadas de escena por cuadro a 384 px, con culling y setup de cámara URP) y sus RenderTextures.
- **Se paga, solo con el espejo en vista y cerca:**
  - el cuarto: una malla y tantos draws como materiales, que en el cuarto de la torre deberían ser pocos;
  - un skinning y un draw por parte de cada cuerpo cercano;
  - 3 draws chicos de la luna (stencil).
- **No hay asignaciones por cuadro.** Los materiales del espejo se crean una sola vez y son compartidos.

## Verificado en la PC2
- **Compilación** del C# fuera de Unity (`compilar_exp7.mjs` sobre `git archive origin/pc2` + el patch): Runtime, Editor y Tests.EditMode OK.
- **Tests con el mini-runner (Mono de Unity):** 17/17 OK. Son 9 nuevos de `FakeMirrorMathTests` (plano, reflexión, plano inclinado, caja reflejada, recorte de triángulos, alcance, colas) y los 8 de `MirrorPortalMathTests`.
- **No verificado:**
  - Los 4 shaders no están compilados (los compila Unity).
  - No hay Play, Build ni Quest. Es todo para la PC1.

## Cómo lo prueba la PC1
1. `git apply Logs/tanda/espejo18.patch`.
   - Consola limpia.
   - Inspector de StylizedLit con **«SRP Batcher: compatible»**.
   - Compilan `MirrorPane`, `MirrorClear` y `MirrorAvatar` (Resources).
2. **`Map > Build Pradera`**. En el log tiene que aparecer `[Espejo] WhaMirror: N objetos, M triangulos aprox., K materiales`.
   - Si dice muchos «sin Read/Write» o «sin StylizedLit», avisame.
   - Commitear con el patch: la escena, `Art/Generated/Wha_MirrorReflection_WhaMirror.asset` y `Materials/Reflejo/*.mat`.
3. **EditMode:** `FakeMirrorMathTests` y el resto en verde.
4. **`HarnessPlaySmoke`:** el chequeo del espejo ahora pide «refleja de frente **sin cámaras**». Si la escena es vieja, avisa que falta el cuarto reflejado.
5. **Play en PC**, en la planta baja de la torre:
   - Pararse a 1–2 m: se tiene que ver el cuerpo entero con sombrero.
   - Caminar de costado: el reflejo acompaña sin deslizarse.
   - Al fondo, niebla suave y no la pared ni el pasto de afuera.
   - Alejarse a más de 4 m o darse vuelta: queda la luna pintada, con fundido.
   - Mirar por la puerta desde delante del espejo: no tiene que aparecer el cuarto copiado afuera (el stencil lo impide).
6. **Multijugador** (2 clientes o `HarnessBots`):
   - El remoto se refleja con su ropa y su pose, también parado a tu espalda.
   - Si se va de la sala, desaparece del espejo sin errores.
7. **Quest:** lo mismo desde VR, con las dos vistas parejas (stereo) y las manos y la cabeza siguiendo al jugador. **Medir:** OVR Metrics con el espejo en vista, contra el build anterior (con la cámara del reflejo). Debería bajar.
8. **E o gatillo sobre el espejo:** se abre Personalizar. Cambiar el pelo y la túnica tiene que actualizar el reflejo (en menos de medio segundo).

## Riesgos y límites (a mirar en la PC1)
- **Clon con huesos compartidos y rootBone ajeno:** Unity lo admite. Si el reflejo de un cuerpo se ve desplazado, el arreglo es poner como `rootBone` el `rootBone` original y fijar el culling con `Renderer.bounds`. Está aislado en `MirrorAvatarCopy.Rebuild`.
- **Luces chicas (faroles, velas) en el reflejo:** con Forward+ (PC) el cluster se busca por el píxel de la copia, así que un farol puede verse distinto en el reflejo. La luz principal y el ambiente son exactos.
- **Lo que se mueve no se refleja:** libros tirados, hechizos, VFX, el Brushbuddy y las manos flotantes de VR de los remotos (`VrRemoteHands`). El cuerpo remoto sí trae sus brazos y manos. Si hace falta, se suma con el mismo `RenderMesh` del pelo.
- **El fondo es niebla, no el cuarto entero:** está pensado para que no se note que no es un calco. Si a Tamara le parece que la niebla queda muy cerca, `FakeMirrorMath.FadeStart` y `FadeEnd` (2,5 y 4 m) y el horneado (`ReflectRange` = 4 m) son las perillas.
- **Depth priming:** el truco de profundidad supone que está apagado. Hoy lo está en los dos renderers (`m_DepthPrimingMode: 0`). Si Damián lo prende, el espejo deja de verse y hay que avisar.

## Otras ideas (no hechas)
- **Calidad del skinning de los clones** a `Bone2` cuando el que mira está a más de 2 m del espejo: casi no se nota y es más barato en el Quest.
- **Reflejar props sueltos cercanos** (libros, el Brushbuddy) con `RenderMesh` y una copia MirrorAvatar del material, solo los que estén a menos de 2 m.
- **Borrar** `MirrorPortalMath` (salvo `NearestPointOnPane`) y lo de RenderTexture de `MirrorMath` y `MirrorSurface.shader`, que quedaron sin uso. Hoy los dejé con sus tests para no mezclar cambios.

## Para CHANGELOG (al instalar)
`espejo18: el espejo de la planta baja pasa a ser un espejo falso, sin cámara ni RenderTexture. Detrás del vidrio va una copia reflejada del cuarto (horneada en el Build, una malla con copias *_Reflejo de los materiales) y de los cuerpos cercanos, el propio y los remotos (clones que comparten malla y huesos, shader MirrorAvatar). La luna abre el hueco con stencil y el fondo se funde a niebla entre 2,5 y 4 m. Luna más grande (0,90 × 1,90 m desde 0,10 m). StylizedLit suma _MirrorCopy (CBUFFER) y stencil por propiedad, sin variantes nuevas. Requiere regenerar el mapa o correr Map > Hornear reflejo del espejo.`
