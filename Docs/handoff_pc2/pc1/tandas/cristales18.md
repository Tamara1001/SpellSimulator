# Tanda 18 `cristales18`: hechizos de cristal celestes, hermosos y que iluminan un poco

**Pedido de Tamara:** que los hechizos de cristal se vean celestes y hermosos, que iluminen un poquito y que se lean bien sin HDR.

**Necesita Build del mapa: no.** Son shaders y código de runtime. El shader nuevo va en `Resources`, así que entra a la build sin tocar escenas ni settings.
- **Base:** origin/pc2 4853a7fa, la última después de hacer fetch.
- **No toca:** post-proceso, `RPAsset` ni `LdrGlow.cs`.

## Qué era

`CrystalSpell` dibujaba la esfera de alcance y la placa de piso con **`Sprites/Default`**: un celeste plano, sin luz, sin borde y sin volumen. Lo cristalizado solo se teñía de celeste. El `_EmissionColor` que le ponía no lo lee `StylizedLit`, así que no brillaba.

## Qué cambia

1. **Shader nuevo `SpellSimulator/CrystalGlow`**, en `Assets/_Project/Resources/`, para la placa y la esfera:
   - **Translúcido celeste con facetas.** La normal plana de cada cara sale de derivadas, así que cada cara tiene su propio brillo y titila despacio, como un cristal tallado.
   - **Borde por fresnel** blanco celeste.
   - **Brillo interno** hacia el centro.
   - **Destello del sol** en las caras.
   - **Premultiplicado** (`Blend One OneMinusSrcAlpha`): el cuerpo es transparente y el brillo suma luz.
   - **Sin tonemapping** comprime el brillo con `_GlowLdr` y núcleo caliente, igual que `StylizedLit`. No toca `LdrGlow`, solo lee su global.
   - Sin `half` (KI-104, WebGL), con stereo instancing (Quest) y `Cull Off`, porque el jugador suele estar adentro de la esfera.
2. **opt-vfx intacto:** sigue siendo **un solo material compartido**. `SharedMaterial()` busca `CrystalGlow` (si faltara, vuelve a `Sprites/Default`) y el color y el desvanecido siguen yendo por `MaterialPropertyBlock` desde `CrystalTimedVisual`. Ningún material por cast.
   - Colores un poco más celestes: esfera alfa 0,45, placa alfa 0,85. La placa no proyecta sombra opaca.
3. **Una sola luz con tope (`CrystalLight` + `CrystalGlowMath`):**
   - Una luz puntual celeste **para todo el mundo**. Cada cristal nuevo la mueve a su sello; con dos cristales a la vez, ilumina el último.
   - Sin sombras. Destella al lanzar (1,8 durante 0,5 s), queda suave (0,7) mientras dura el cristal y se apaga en el último segundo.
   - **Rango con tope:** 6 m en PC y **4 m en VR**. En VR la intensidad también baja, a ×0,7.
   - Se apaga sola y con el reinicio del mundo. Sin allocations por cuadro.
4. **Lo cristalizado brilla helado:** `Crystallized` pone por `MaterialPropertyBlock` un `_CrystalGlow` nuevo de `StylizedLit`, que agrega un borde celeste por fresnel y un poco de luz propia.
   - Es 1 propiedad nueva en el CBUFFER y 1 línea en el pase principal. Sin MPB vale 0, así que el resto del mapa no cambia.
   - Al descristalizar se restaura el MPB original, como antes.
5. **No toqué:**
   - **`CrystalShards`:** el pedido dice que opt-romper pasa las esquirlas a un sistema global, pero eso **todavía no está en origin/pc2**: `CrystalShards.Burst` sigue creando su `ParticleSystem`. No lo toqué para no pisar opt-romper.
   - **`VfxPool`:** la luz del cristal no sale de la reserva, porque es una sola y persistente.

## Archivos (`Logs/tanda/cristales18/`)

| En la tanda | Va a |
|---|---|
| `CrystalGlow.shader` | `Assets/_Project/Resources/CrystalGlow.shader` (nuevo) |
| `CrystalGlowMath.cs` | `Assets/_Project/Scripts/Output/CrystalGlowMath.cs` (nuevo; curva y tope de la luz) |
| `CrystalLight.cs` | `Assets/_Project/Scripts/Output/CrystalLight.cs` (nuevo; la luz única) |
| `CrystalGlowMathTests.cs` | `Assets/_Project/Tests/EditMode/CrystalGlowMathTests.cs` (nuevo, 2 tests) |
| `parche_crystalspell.txt` | `Scripts/Output/Bodies/CrystalSpell.cs`: shader de cristal en el material compartido, luz, colores |
| `parche_crystallized.txt` | `Scripts/World/Crystallized.cs`: `_CrystalGlow` por MPB |
| `parche_stylizedlit.txt` | `Materials/StylizedLit.shader`: propiedad, CBUFFER y 1 línea en el pase principal |
| `capturas.cs` | RunCommand en Play, no se instala |
| `instalar.sh` | Lo instala todo. Antes prueba los 3 parches en copias. |

- **Los parches aplican igual** sobre origin/pc2 que sobre los archivos del disco.
- **Compilación offline** contra **origin/pc2 4853a7fa** (`--base origin/pc2`, junto con flotar-fisico, que todavía no está en pc2): Runtime, Editor y Tests OK; `capturas.cs` OK.
- **Los shaders no se pueden compilar offline:** los compila Unity al instalar. Revisar la consola.

## Para la PC1 (en orden)

1. `bash Logs/tanda/cristales18/instalar.sh`. Tiene que terminar en `INSTALADO cristales18`.
2. Esperar la compilación: sin errores de `CrystalGlow.shader` ni de `StylizedLit.shader`.
   - EditMode: **solo** `CrystalGlowMathTests` (2), en verde: `-testFilter SpellSimulator.Tests.EditMode.CrystalGlowMathTests`.
3. **Capturas en Play (PC)**, en un lugar abierto con piso, por ejemplo la pradera frente a la torre:
   - Correr `Logs/tanda/cristales18/capturas.cs` una vez: lanza un cristal 2,5 m delante y saca `pc_1_lanzamiento.png`, con la esfera de alcance.
   - Correrlo otra vez a los ~2 s: saca `pc_2_placa.png` y `quest_2_placa.png`.
   - El log tiene que decir `luces de cristal 1 (tiene que ser 1)`, con intensidad de más o menos 0,7 y el rango.
   - **Esperado:** placa celeste translúcida con caras que brillan distinto, borde claro y el piso de alrededor apenas celeste por la luz. En `quest_` el brillo es celeste claro, sin blanco quemado ni manchas planas.
   - **Si se ve muy fuerte o muy tenue:** se ajusta en el código, en `CrystalGlowMath`, o en las propiedades del shader. Avisame con la captura.
4. **Lo cristalizado:** en Play, tirar un cristal sobre unas cajas. Tienen que quedar celestes, con borde helado brillante, y volver a su color al terminar.
5. **Quest** (cuando haya build): una sola luz, sin bajón de cuadros al lanzar.

## CHANGELOG (entrada nueva arriba)

```
## 2026-12-08 — Hechizos de cristal celestes y con brillo (cristales18)
- La placa y la esfera del hechizo de cristal usan el shader nuevo `SpellSimulator/CrystalGlow` (Resources): translúcido celeste con facetas que titilan, borde por fresnel, brillo interno y destello del sol, comprimido sin tonemapping. Sigue siendo un solo material compartido con MaterialPropertyBlock. Una sola luz celeste para todos los cristales (`CrystalLight`), sin sombras y con tope de rango e intensidad, más baja en VR (`CrystalGlowMath`, tests). Lo cristalizado tiene borde helado brillante (`_CrystalGlow` de `StylizedLit` por MPB).
```

## Commit (pathspec)

```
git add Assets/_Project/Resources/CrystalGlow.shader Assets/_Project/Resources/CrystalGlow.shader.meta Assets/_Project/Scripts/Output/CrystalGlowMath.cs Assets/_Project/Scripts/Output/CrystalGlowMath.cs.meta Assets/_Project/Scripts/Output/CrystalLight.cs Assets/_Project/Scripts/Output/CrystalLight.cs.meta Assets/_Project/Scripts/Output/Bodies/CrystalSpell.cs Assets/_Project/Scripts/World/Crystallized.cs Assets/_Project/Materials/StylizedLit.shader Assets/_Project/Tests/EditMode/CrystalGlowMathTests.cs Assets/_Project/Tests/EditMode/CrystalGlowMathTests.cs.meta Docs/CHANGELOG.md
git commit -m "Hechizos de cristal celestes con facetas, fresnel y brillo, una sola luz con tope y brillo helado en lo cristalizado" -m "Shader nuevo SpellSimulator/CrystalGlow (Resources) en el material compartido de CrystalSpell (sigue con MaterialPropertyBlock); CrystalLight: una luz puntual para todos los cristales, sin sombras, con tope (menor en VR; CrystalGlowMath, tests); Crystallized pone _CrystalGlow de StylizedLit por MPB. Sin tonemapping comprime con _GlowLdr y núcleo caliente." -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```
