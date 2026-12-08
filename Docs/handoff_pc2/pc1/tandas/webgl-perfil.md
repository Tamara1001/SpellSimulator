# Tanda 10: webgl-perfil (perfil liviano de WebGL + ajustes de video sueltos)

**Sin Build del mapa, sin escenas, prefabs, .uxml ni .uss.** Todo es código. No toqué `Assets/`.
**Compila fuera de Unity contra HEAD 686b5ebd:** `node Logs/tanda/compilar_webgl-perfil.mjs <scratch>` da Runtime OK, Editor OK y Tests.EditMode OK
(árbol en disco + estos 10 archivos).

## Qué hace

Es lo aprobado por Tamara: la parte B de `webgl-rendimiento.md`, con sus dos cambios.

**1. Ajustes sueltos en Ajustes → Video**, en PC, WebGL y el visor. Es la hoja del menú principal, que en el rework E2 reemplazó a «Opciones del grimorio».
- La **Calidad** (Baja/Media/Alta) pone los valores por defecto. Elegirla descarta los ajustes sueltos.
- Debajo hay 5 filas, que se cambian sueltas y se guardan en PlayerPrefs:

| Fila | Opciones |
|---|---|
| Resolución 3D | PC: 50/70/85/100 %. Visor: 70/85/100/115 %. **WebGL: tope de píxeles 720p/1080p/1440p/Nativa** |
| Sombras | No / Cerca / Media / Lejos |
| Brillo (bloom) | No / Sí. Apaga el HDR y el bloom; en el visor y en WebGL Baja, «Sí» también prende el post-proceso |
| Contornos | No / Finos (solo tinta a 0,5) / Completos (pantalla + tinta) |
| Partículas | Pocas / Normales / Muchas (0,5 / 0,75 / 1; en el visor, topes de 2.000 / 3.000 / 4.000) |

- **Hoja:** Sonido pasa a la columna izquierda, debajo de Juego, para dejarle lugar a Video. Las filas se arman por código con el mismo
  `ValueRow` de siempre. Tocar el valor pasa al siguiente, «−»/«+» también, y con teclado o cruceta funcionan izquierda/derecha.
- **PC y visor:** sus valores por defecto **no cambian**. Lo prueba un test que compara cada nivel con los presets de siempre.

**2. Perfil liviano de WebGL (por defecto, Media):**

| | Baja | **Media** | Alta |
|---|---|---|---|
| Tope de píxeles 3D | 1280×720 | **1920×1080** | 2560×1440 |
| MSAA | no | **no** | 2x |
| HDR + bloom | no | **no** | sí |
| Post-proceso (viñeta, tonemapping, color) | no | **sí** | sí |
| Sombras | 12 m, 1 cascada | **20 m, 1 cascada** | 30 m, 2 cascadas |
| Contornos | No | **Finos** | Completos |
| Partículas | Pocas | **Pocas** | Normales |

Además, solo en WebGL:
- **Resolución:** la escala de render se calcula para no pasar el tope y se recalcula si cambia el tamaño del lienzo (ventana, pantalla
  completa). Esto compensa el `devicePixelRatio` de la plantilla Default. La interfaz no se escala.
- **Espejo:** usa las calidades del visor (textura chica, sin sombras).
- **Menú:** sin el Depth of Field del fondo.
- **Física:** `Time.maximumDeltaTime` = 0,1 s.

**Cómo funciona:** WebGL se detecta con `PlatformDetector.IsWebGL`, una constante de compilación. En el Editor es siempre false, así que el
perfil de WebGL solo se ve en el build. Para apagar el bloom se usa un Volume global de prioridad 1000 con la intensidad en 0, sin tocar el
Volume de la escena ni el bloom adaptativo de PC. «Sombras: No» pone la distancia en 0 y además apaga las sombras del sol. El sol se recuerda
como estaba y vuelve al prender las sombras.

## 1. Archivos

**Preferida:** `git apply Logs/tanda/webgl-perfil.patch` (8 archivos, `git apply --check` limpio contra 686b5ebd) y copiar los 2 nuevos.
Si no aplica: copiar `Logs/tanda/webgl-perfil/<ruta>` → `Assets/_Project/<ruta>` y revisar el diff.

Nuevos (copiar; Unity crea las `.meta`):
- `Logs/tanda/webgl-perfil/Scripts/Rendering/GraphicsOptions.cs` → `Assets/_Project/Scripts/Rendering/GraphicsOptions.cs`: tablas puras
  (opciones, valores por defecto por plataforma y calidad, perfil final, escala con tope).
- `Logs/tanda/webgl-perfil/Tests/EditMode/GraphicsOptionsTests.cs` → `Assets/_Project/Tests/EditMode/GraphicsOptionsTests.cs`

Modificados (en el patch; la copia completa está en `Logs/tanda/webgl-perfil/<misma ruta>`):
- `Scripts/Rendering/GraphicsQuality.cs`:
  - ajustes sueltos: `Choice`, `Option`, `OptionLabel`, `StepOption`;
  - `Profile`, que se calcula solo al cambiar algo;
  - `ParticleLevel`;
  - `ParticleBudget.Scale`/`MaxAlive` salen del perfil.
  - `Get()` y los presets no cambian.
- `Scripts/Rendering/GraphicsQualityApplier.cs`: aplica el perfil (tope de píxeles, sombras del sol, Volume del bloom, post en VR/WebGL,
  `maximumDeltaTime` en WebGL) y sigue el tamaño del lienzo.
- `Scripts/Player/PlatformDetector.cs`: `IsWebGL`.
- `Scripts/World/PlanarMirror.cs`: calidades del visor en WebGL.
- `Scripts/UI/MainMenu.Fx.cs`: sin Depth of Field en WebGL.
- `Scripts/UI/MainMenu.Settings.cs`: filas de Video; Sonido pasa a la columna izquierda.
- `Scripts/World/Ambient/AmbientMotes.cs` y `AmbientTileMotes.cs`: los topes del ambiente siguen el ajuste de partículas, no la calidad.

Si da `error CS`: `git apply -R Logs/tanda/webgl-perfil.patch`, borrar los 2 nuevos y pasarme el error.

## 2. ¿Necesita Build?

**No** necesita `MapBuilder.Build`. Hace falta un **build WebGL release** para ver el perfil liviano. Los ajustes sueltos se ven en PC, en el
Editor y en el APK. No hay red ni datos compartidos, así que los builds no tienen que salir del mismo commit.

## 3. Chequeos de la PC1 (una verificación por arreglo)

- **EditMode**, filtro `GraphicsOptionsTests|GraphicsQualityTests|AmbientWindMathTests`: todo verde.
- **Hoja de Ajustes (Play en PC):** abrir Ajustes. Las dos columnas entran en la hoja sin desbordar: a la izquierda Juego y Sonido; a la
  derecha Control y Video con 6 filas.
  - **Captura de la hoja.** Si desborda, avisame: va en una hoja propia de Video.
- **Ajustes sueltos (Play en PC):**
  - «Sombras: No» saca las sombras; volver a «Lejos» las trae.
  - «Brillo: No» saca el bloom.
  - «Contornos: No» saca el contorno; «Finos» deja solo la tinta fina.
  - Cambiar «Calidad» devuelve las 5 filas a los valores de esa calidad.
  - Después de reiniciar el juego, los ajustes siguen como se dejaron.
- **PC sin cambios:** con calidad Alta y sin tocar nada, la imagen es la misma que antes. El test ya lo cubre en los valores; es una mirada rápida.
- **WebGL (build release):** las mismas 6 escenas y el mismo contador de `webgl-rendimiento.md` (Frame Rendering Stats de Chrome), comparando:
  - el release de la tanda 9;
  - este build en **Media**;
  - este build en **Baja**;
  - este build con **Resolución 3D: Nativa**.
  
  Anotar fps, `devicePixelRatio` y GPU. **Captura** de la pradera en Media. Que se vean las sombras cerca, la tinta fina y la interfaz nítida.
- **Quest (si sale APK):** los valores por defecto se ven igual que antes. «Brillo: Sí» prende el bloom en el visor; es una prueba rápida y volver a «No».

## 4. Commit

Pathspec:
`Assets/_Project/Scripts/Rendering/GraphicsOptions.cs Assets/_Project/Scripts/Rendering/GraphicsOptions.cs.meta Assets/_Project/Tests/EditMode/GraphicsOptionsTests.cs Assets/_Project/Tests/EditMode/GraphicsOptionsTests.cs.meta Assets/_Project/Scripts/Rendering/GraphicsQuality.cs Assets/_Project/Scripts/Rendering/GraphicsQualityApplier.cs Assets/_Project/Scripts/Player/PlatformDetector.cs Assets/_Project/Scripts/World/PlanarMirror.cs Assets/_Project/Scripts/UI/MainMenu.Fx.cs Assets/_Project/Scripts/UI/MainMenu.Settings.cs Assets/_Project/Scripts/World/Ambient/AmbientMotes.cs Assets/_Project/Scripts/World/Ambient/AmbientTileMotes.cs Logs/tanda/compilar_webgl-perfil.mjs`

```
Video: perfil liviano de WebGL y ajustes sueltos en Ajustes

En el navegador, la calidad Media dibuja el 3D con tope de 1920x1080 (compensa el devicePixelRatio), sin HDR, bloom ni MSAA, sombras a 20 m,
contorno de tinta fino y menos particulas; el espejo usa las calidades del visor, el menu va sin Depth of Field y la fisica no corre mas de
5 pasos por cuadro. En PC, WebGL y el visor, Ajustes > Video permite cambiar sueltos la resolucion 3D, las sombras, el brillo, los contornos
y las particulas; la calidad pone los valores por defecto (los de PC y del visor no cambian). GraphicsOptions (tablas puras con tests).

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

Docs para tu cierre:
- `Docs/CHANGELOG.md`: «2026-12-08 — Video (PC2): perfil liviano de WebGL (tope 1080p en Media, sin HDR/bloom/MSAA, sombras cortas) y
  ajustes de video sueltos en Ajustes (resolución 3D, sombras, brillo, contornos, partículas).»
- `Docs/GAME_DESIGN.md` (si lista las opciones de Ajustes): sumar las 5 filas de Video.
