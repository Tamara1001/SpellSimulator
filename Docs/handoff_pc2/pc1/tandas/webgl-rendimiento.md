# Tanda 9: webgl-rendimiento (la build de WebGL va muy lenta)

Diagnóstico leído en el código y la configuración, **sin medir**. No corrí Build ni Play. Hay dos partes:
- **A. Hecho, invisible:** el build release de WebGL sale con el código más rápido. Compila fuera de Unity contra HEAD bc26fd12.
- **B. Perfil liviano para WebGL:** cambia cosas visibles, así que **es un plan y espera el sí** antes de codearlo. No toca PC ni Quest.

## Cómo se ve hoy WebGL (lo que corre)

Unity usa el nivel de Quality **Mobile** en WebGL: `Mobile_RPAsset` + `Mobile_Renderer`, Forward, con la feature Outline. Encima,
`GraphicsQualityApplier` aplica la calidad del grimorio, que en WebGL arranca en **Media** con los valores **de PC**:
- render scale 0,85, MSAA 2x;
- sombras a 30 m con 2 cascadas;
- HDR prendido, post-proceso prendido;
- contorno de pantalla y contorno de tinta completos;
- partículas a 0,75 (tope 4.500).

WebGL corre todo en **un solo hilo**: física, scripts, culling y partículas, sin jobs en paralelo.

## Causas probables, por orden

1. **Resolución × `devicePixelRatio` (lo más probable).**
   - **Qué pasa:** el build usa la plantilla Default de Unity 6000.3. Ahí `config.devicePixelRatio = 1` está comentado (lo confirmé en el
     `index.html` del Editor), así que el canvas se dibuja a la densidad real de la pantalla. En una notebook con escala de Windows al 150 % o
     en una Mac Retina son 2,25–4 veces los píxeles. El render scale de 0,85 apenas compensa.
   - **Qué lo agrava:** a esa resolución corren varios pases de pantalla completa. Son la textura intermedia HDR, el resuelto del MSAA 2x, la
     copia de profundidad y el pase del contorno de pantalla (`OutlineRendererFeature`), el bloom del Volume `PostProcess` y el pase final.
   - **Qué más se paga por píxel:** el agua (`StylizedWater`, con bucles de ondas) y el doble pase de tinta de `StylizedLit`.
2. **Que el build medido haya sido el de diagnóstico.** `SpellSimulator/Build/WebGL (diagnostico)` es Development con wasm optimizado para
   tiempo de compilación, y corre bastante más lento. Hay que confirmar con qué menú salió el build que probó Tamara (ver A).
3. **CPU en un hilo.**
   - **Física:** `Maximum Allowed Timestep` = 0,333 s con paso fijo de 0,02 s. Si un cuadro tarda, el cuadro siguiente corre hasta 16 pasos de
     física, tarda más todavía y se entra en una espiral.
   - **Draw calls:** el static batching está **apagado para WebGL** (en Standalone está prendido). Además el contorno de tinta (pase
     `InkOutline`, casco invertido) duplica los draw calls de cada malla `StylizedLit`. Con `InkWidth` 0 se sigue dibujando, solo que con grosor cero.
   - **Partículas:** se simulan en la CPU, al 0,75 del presupuesto de PC.
4. **Menú principal:** `MainMenu.Fx` prende un Depth of Field **Gaussian** de pantalla completa, más viñeta y color, detrás del menú. Es lo
   primero que se ve en WebGL.
5. **Espejo (torre):** fuera de VR usa las calidades de PC. Hasta 720 px de alto, una segunda pasada de la escena **con sombras**, cuando el
   jugador está a menos de 4 m mirándolo. Pesa solo en esa zona.
6. **Reconocimiento:** corre en CPU con TTA x8 (KI-103). Es un tirón en cada cast, no una lentitud constante.

**Descartado, o poco probable como causa constante:**
- **Logs por cuadro:** no hay. Recorrí con un script todo `Update`/`LateUpdate`/`FixedUpdate` y los `Debug.Log` que aparecen son de eventos
  (tutorial, reaparición, transporte).
- **Búsquedas por cuadro:** `FindFirstObjectByType` está espaciado.
- **Lienzos y exhibidores (KI-141):** cada lienzo tiene su `RenderTexture`, pero solo se redibuja al estampar. Cuestan memoria, no tiempo por
  cuadro. Si el profiler los muestra, se aplica lo que ya dice KI-141 (activarlos por distancia).
- **Agua:** la CPU de `WaterVolume` es liviana (el sondeo de hechizos es espaciado). Lo que pesa es el shader por píxel, que entra en la causa 1.
- **Sombras de luces adicionales:** `Mobile_RPAsset` no las tiene.

## A. Hecho (invisible): build release más rápido

- Archivo: `Logs/tanda/webgl-rendimiento/Editor/WebGLBuild.cs` → `Assets/_Project/Editor/WebGLBuild.cs`.
  - **Preferida:** `git apply Logs/tanda/webgl-rendimiento.patch` (`git apply --check` limpio contra bc26fd12).
- Qué cambia en el release:
  - wasm `RuntimeSpeedLTO` (antes `RuntimeSpeed`) e IL2CPP `Master`. El build tarda más.
  - `Logs/build-webgl.txt` ahora dice `tipo=release` o `tipo=diagnostico`, junto con la optimización del wasm y de IL2CPP.
- El diagnóstico queda igual: compila rápido.
- Ojo, como ya pasaba con este script: `SetIl2CppCompilerConfiguration` queda guardado en `ProjectSettings.asset`. Es un cambio esperado del
  build, no ruido.
- **Necesita Build:** no necesita `MapBuilder`; sí un build WebGL nuevo (`WebGL (itch.io)`).
- **Commit** (pathspec `Assets/_Project/Editor/WebGLBuild.cs Logs/tanda/compilar_webgl-rendimiento.mjs`):

```
WebGL: build release con IL2CPP Master y wasm LTO

El build de itch.io sale con el codigo mas rapido (RuntimeSpeedLTO + Master; tarda mas en compilar) y Logs/build-webgl.txt dice si fue
release o diagnostico, para no medir rendimiento con el de diagnostico.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## B. Plan del perfil liviano para WebGL (espera el sí: cambia lo que se ve)

Va solo en WebGL, sin tocar `.asset` ni escenas. Se agrega `PlatformDetector.IsWebGL` (una línea; hoy `NetSession` y `GraphicsQuality`
miran `Application.platform` sueltos). `GraphicsQuality.Get(level, isVr, isWebGl)` devuelve presets propios para WebGL, en una tabla pura con
tests como los de VR. PC y Quest siguen con sus tablas, que no cambian.

| | Baja | **Media (default)** | Alta |
|---|---|---|---|
| Tope de píxeles 3D (compensa el `devicePixelRatio`; la UI sigue nítida) | 960×540 | **1280×720** | 1600×900 |
| MSAA | no | **no** | 2x |
| HDR | no | **no** | sí |
| Bloom | no | **no** | sí |
| Viñeta, tonemapping y color (un solo pase) | no | **sí** | sí |
| Sombras | 12 m, 1 cascada | **20 m, 1 cascada** | 30 m, 2 cascadas |
| Contorno de pantalla | no | **no** | sí |
| Contorno de tinta (casco) | no | **0,5** | 1 |
| Partículas | 0,5 / 2.500 | **0,5 / 2.500** | 0,75 / 4.500 |

Además, solo en WebGL:
- **Resolución:** el render scale se calcula para no pasar el tope de píxeles. Hoy queda 0,85 fijo aunque la pantalla tenga 4 veces los píxeles.
  Es una función pura con test.
- **Menú:** sin el Depth of Field del fondo (quedan la viñeta y el color).
- **Espejo:** usa las calidades de VR: hasta 384 px, sin sombras, y de lejos cada 2 cuadros.
- **Física:** `Time.maximumDeltaTime` baja de 0,333 a 0,1. Por debajo de 10 fps el juego se pone en cámara lenta en vez de entrar en la
  espiral de pasos de física.
- **Bloom en Media/Baja:** se apaga con un Volume global de prioridad alta (como `AdaptiveBloom`), sin tocar el perfil de la escena.

**Queda para medir antes de decidir** (no entra en el plan):
- Static batching para WebGL (`PlayerSettings.SetStaticBatchingForPlatform` en `WebGLBuild`). Baja draw calls, pero sube la memoria y la descarga.
- `useRotationTta = false` en WebGL (KI-103): el tirón al lanzar baja unas 8 veces, pero puede bajar la precisión.
- Que el pase `InkOutline` no se dibuje con grosor 0 (keyword en `StylizedLit`).

Costo de la tanda B: unos 4 archivos (`GraphicsQuality`, `GraphicsQualityApplier`, `PlatformDetector`, `PlanarMirror`), una línea en
`MainMenu.Fx` y tests en `GraphicsQualityTests`. No necesita Build del mapa; sí un build WebGL.

## Qué mide la PC1 en el navegador (fps antes y después)

Para medir, el build tiene que ser **release** (`SpellSimulator/Build/WebGL (itch.io)`); con el de diagnóstico no sirve. El navegador es
Chrome, con el servidor local con gzip de siempre y la ventana maximizada. Hay que anotar el `devicePixelRatio`, que se escribe en la consola F12
como `devicePixelRatio`, y la GPU.

- **Contador:** F12 → ⋮ → More tools → Rendering → **Frame Rendering Stats** (fps en pantalla). Se anotan los fps promedio de 10 s en cada escena.
- **Escenas** (las mismas en cada build):
  1. menú principal quieto;
  2. pradera mirando el lago;
  3. dentro de la torre, frente al espejo a 2 m;
  4. el Archivo con los exhibidores;
  5. un cast de fuego grande, con las partículas en el pico;
  6. caminar 10 s por la pradera.
- **Builds a comparar:**
  - **(0)** el build que probó Tamara, si es el de diagnóstico;
  - **(1)** release de HEAD;
  - **(2)** release con la tanda A;
  - **(3)** el (2) con la ventana a la mitad del tamaño. Si los fps suben mucho, se confirma que el cuello es por píxeles (causa 1).
  - **(4)** el (2) con la calidad en **Baja** desde Opciones del grimorio. Dice cuánto aporta el perfil antes de codear B.
- **Opcional, para saber CPU vs GPU:** con el build (2), F12 → Performance → grabar 5 s en la pradera. Si el «GPU» domina, es la causa 1. Si el
  hilo principal está lleno de wasm (`PhysicsManager`, `ParticleSystem`, `Culling`), es la causa 3.
- **Para mí:** los fps de cada escena × build, el `devicePixelRatio` y la GPU, y si la causa fue el build de diagnóstico.
