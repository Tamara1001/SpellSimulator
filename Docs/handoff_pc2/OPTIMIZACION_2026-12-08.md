---
tags: [handoff, rendimiento]
---
# Propuesta de optimización (2026-12-08)

Tamara notó tirones de vez en cuando y le preocupa que se laguee con muchos jugadores o cuando pasan cosas «locas». Se auditaron cinco áreas
sin abrir Unity: los informes completos están en [auditoria/](auditoria/) (`cpu.md`, `render.md`, `fisica.md`, `red.md`, `texturas.md`).
**Los números son estimaciones de una lectura estática:** la PC1 los confirma con el Profiler, OVR Metrics y el Memory Profiler antes y
después de cada paso.

## Causas más probables de los tirones (lo que encontraron varias auditorías)

1. **El cast lee el sello dos veces y en el hilo principal**, entre 74 y 418 ms cada vez (`SpellCaster`, `SealReader`, `GlyphClassifier`).
   Es el pico más grande que hay. Además, `recordSeals` y `publishDebugImage` están prendidos en el prefab y escriben JSON y texturas en las builds.
2. **Variantes de shader que se compilan la primera vez que aparecen:** el primer hechizo de cada elemento, el fuego en el pasto y una luz
   nueva. `ShaderWarmup` existe, pero nunca se llama.
3. **La red va por WebSocket sobre TCP, incluso entre PC y Quest.** Un solo paquete perdido en el wifi frena avatares, objetos y trazos unos
   200 a 400 ms.
4. **Cosas que se crean de cero en cada hechizo, sin pool:** VFX, partículas, luces, placas de cristal con material nuevo y piezas de rotura con
   cocinado de collider.
5. **Basura y logs:** `Debug.Log` del dibujo en red cada 50 ms por lienzo, stack traces en los logs de las builds y `Classify`, que pide de
   1 a 2 MB por llamada.
6. **Costo fijo:**
   - en cada cliente, unos 200 `NetBody` se mueven a 50 Hz aunque estén quietos;
   - `StylizedLit` no entra en el SRP Batcher;
   - los pinos de la ladera proyectan sombra completa;
   - el contorno de tinta se dibuja aunque esté apagado.

## Fase A: arreglos seguros (no cambian cómo se juega; lo hace la PC2)

| # | Cambio | Área | Ataca |
|---|---|---|---|
| A1 | Reutilizar la lectura del sello de la carga en el lanzamiento (una sola lectura por hechizo) | CPU | El pico del cast (la mitad) |
| A2 | Apagar `recordSeals` y `publishDebugImage` fuera de las builds de desarrollo, y stack trace en None para Log y Warning | CPU | Disco, texturas y logs en cada cast |
| A3 | `Classify` con un búfer y un tensor reutilizados (sin los 1–2 MB por llamada) | CPU | GC |
| A4 | Sacar los `Debug.Log` de `NetCanvasSync` y reutilizar sus listas, y también las de `NetReactiveSync` y `NetEffectsSync` | Red | Tirones al dibujar con otros |
| A5 | `NetBody`: que el seguidor que ya llegó deje de moverse | Red y física | ms fijos en cada cliente |
| A6 | `ShadowCaster` propio en `StylizedLit` para que entre en el SRP Batcher | Render | −2 a −5 ms de CPU estimados |
| A7 | Pinos de la ladera sin sombra y en sectores; `LeafLoose` sin sombra | Render (Build) | −1 a −3 ms de GPU en Quest |
| A8 | Read/Write apagado en las mallas generadas que nadie lee (lista blanca en `MapBuilder`) | Memoria | ~68 MB de RAM |
| A9 | Precargar los efectos de audio cortos y completar los glifos que faltan en las fuentes SDF | Assets | Tirón del primer sonido y al abrir menús |
| A10 | `Breakable.DeferColliderBake` en verdadero y un cocinado por cuadro | Física | Pico al romper |
| A11 | `MagicWorld`: salir temprano si nada cambió y repartir `RefreshLook` en varios cuadros | CPU | Pico cada 15 Hz |
| A12 | Pool de VFX y partículas por elemento, armado durante la carga del hechizo | CPU y render | Pico al lanzar |

## Fase B: topes y escala (cambian un poco con mucha destrucción o muchos jugadores; necesita el sí de Tamara)

- **Presupuesto global de cuerpos de hechizo y escombros:** unos 160 en PC y 80 en VR. Las piezas congeladas se desvanecen a los 20 s, el
  cristal tiene un tope de 12 en PC y 6 en VR, y los escombros van a una capa `Debris` que no choca con jugadores ni lienzos. Riesgo: los
  escombros duran menos cuando hay mucha destrucción.
- **LOD de los jugadores remotos:** sin sombra a media distancia, y sin IK ni dedos lejos o fuera de vista. Se agregan una pose de cabeza
  cuantizada y un búfer de interpolación de unos 100 ms.
- **Al entrar un jugador:** precargar avatar, manos y gusano, y repintar los lienzos de a uno o dos por cuadro.
- **Precalentar shaders:** la PC1 graba las variantes (`GraphicsStateCollection` en Quest, `ShaderVariantCollection` en WebGL) y la PC2 las
  carga al inicio.
- **Contorno de tinta:** que no se emita si está apagado ni en la geometría lejana. Es de la PC1 (`GraphicsQualityApplier`) junto con la PC2
  (materiales).
- **Paso máximo de la física de 0,333 a 0,1 s** en `ProjectSettings`. Lo cambia Tamara o el MCP.

## Fase C: rediseños (plan de media página y sí de Tamara antes de codear)

- **Lectura del sello asincrónica:** un solo batch, readback asincrónico y la latencia escondida en la carga. Deja el cast sin tirón, con 1 o 2
  cuadros de latencia.
- **Red por UDP (DTLS)** en las salas sin WebGL, y WSS solo si hay un navegador. Es lo que más ataca los tirones en multijugador real y es
  necesario antes de subir el tope a 8 jugadores.
- **Espejo:** ver abajo.

## Espejo

**Cómo está hecho hoy:** una segunda cámara vuelve a dibujar la escena en una textura de 384 px de alto en VR (720 en PC). Al cambiar de
distancia, la textura se recrea, y eso es el tirón. En PC además corre SSAO, el contorno y las sombras.

**Opciones, de menos a más cambio:**
1. **Mejorar el actual:** textura fija, sin features ni sombras, que dibuje solo lo cercano y con más resolución.
2. **Espejo falso:** una copia espejada del avatar y la habitación detrás del vidrio. Es nítido, anda bien en estéreo y es barato, pero solo
   refleja lo que se copia.
3. **Híbrido:** el fondo sale de una captura fija y se dibuja solo el avatar.

Pendiente: Tamara elige.

## PC1: cómo medir

Una captura base y después una por fase, con las mismas tomas:
- en el Nexo mirando la pradera;
- en la terraza mirando el bosque;
- frente al espejo;
- con el pasto en llamas;
- 20 crush seguidos;
- dos jugadores dibujando en el mismo atril.

Herramientas: OVR Metrics y el Profiler en el Quest, Profiler con GC Alloc en PC y Memory Profiler (Mesh, Texture2D, AudioClip). Para la red:
`SpellSimulator/Harness/Run Bots …` (World, Draw, churn, Relay). Las recetas están en cada informe.
