# Tanda 15 `vidrio-terraza`: los «marcos violeta» de la terraza en el Quest y en WebGL

**Necesita Build del mapa: no.** Es un cambio de shader (más una función pura y su test): alcanza con que Unity recompile, más un build de Quest o WebGL para verlo en el dispositivo.
- **Base:** origin/pc2 a2e7fe3a.
- **No toca:** post-proceso, `RPAsset`, `GraphicsQualityApplier` ni el código del mapa.

## Causa: no es `TerraceGlass`

Mirando `flores_flotando_terraza_quest.webp`, los «marcos» violeta son los barrotes y travesaños de la **barrera del tutorial**: `BarrierCage`, de `MapTutorial.Barrier`.
- Son 60 barrotes sobre las almenas, hasta 3,3 m, con 2 travesaños.
- Vistos entre las almenas desde la terraza parecen el marco de una ventana.
- Su color de vértice es `Magic = (1,5; 0,7; 2,6)`.

**`TerraceGlass` no es:**
- **El 1,35 que listó la PC1** es el **grabado dorado** del disco de cristal del piso, que es la submalla 1 del mismo renderer.
- **Esa submalla se dibuja con el material del mapa (`StylizedLit`)**, así que `LdrGlow` ya la comprime. Queda dorada, no violeta.
- **El script vio «URP Lit»** porque leyó solo `sharedMaterial`, que es la submalla 0 (el vidrio transparente). Ese vidrio no tiene brillo HDR: es celeste con alfa 0,24.

**`Terrace_Lanterns` (2,40) y `Terrace_Chandelier` (3,20)** usan `StylizedLit`, así que también se comprimen. En la misma captura el farol de arriba a la derecha se ve dorado y bien.

**`LdrGlow` sí estaba en ese build del Quest:** `0b56c5ed` es ancestro de `d7af3dc1`.
- Los barrotes de la captura miden más o menos (0,7; 0,4; 0,95). Es el lavanda comprimido (0,78; 0,50; 0,93), sombreado: no es el recorte a (1; 0,7; 1).
- **Lo que falla es cómo se ve.** Sin bloom, un brillo que solo se comprime queda como pintura plana y saturada: palos violetas. En PC ese mismo color tiene tonemapping y bloom, que le dan un núcleo claro y un halo.

## Arreglo: núcleo caliente

En `StylizedLit`, en el mismo lugar de webgl-marcos (solo píxeles de brillo y solo con `_GlowLdr = 1`), después de comprimir se aclara cada brillo hacia blanco según su pico:

`squeezed = lerp(squeezed, pico, 0,45 · pico)`

- **Rejas de la barrera:** pasan de lavanda saturado (0,78; 0,50; 0,93) a **lavanda claro (0,84; 0,68; 0,93)**. La saturación baja de 0,46 a 0,27, el tono sigue siendo lavanda y el pico no cambia, así que no se quema a blanco. Se lee como luz.
- **Llamas de la araña:** (0,96; 0,86; 0,50) → (0,96; 0,91; 0,70). Siguen cálidas.
- **Grabado dorado:** un poco más pálido, y sigue dorado.
- **En PC con HDR y post-proceso no cambia nada.** Tampoco cambia ningún píxel que no sea de brillo.
- La cuenta está duplicada en `LdrGlowMath.Ldr` (constante `CoreWhite = 0,45`), con un test nuevo.

**Con barreras14** (ya commiteada en HEAD local, `ba3a363b`), esas mismas rejas tienen además la cortina con runas y el brillo al pie. Las dos cosas juntas reemplazan al bloom que el visor no tiene.

## Archivos (`Logs/tanda/vidrio-terraza/`)

| Parche | Archivo |
|---|---|
| `parche_stylizedlit.txt` | `Assets/_Project/Materials/StylizedLit.shader`: núcleo caliente en la compresión de brillos (5 líneas). |
| `parche_ldrglow.txt` | `Assets/_Project/Scripts/Rendering/LdrGlow.cs`: `LdrGlowMath.CoreWhite` y `LdrGlowMath.Ldr`. |
| `parche_ldrglowtests.txt` | `Assets/_Project/Tests/EditMode/LdrGlowTests.cs`: test `NucleoCaliente_AclaraLasRejas_SinCambiarElTono`. |
| `instalar.sh` | Lo instala todo. Antes prueba los parches en copias. |

- **Ojo:** otra sesión tiene `StylizedLit.shader` modificado sin commitear (`_RockTint`). El parche toca otras líneas, así que aplica igual sobre origin/pc2 que sobre el archivo con ese cambio; lo probé en los dos.
- **Compilación offline** contra **origin/pc2 a2e7fe3a**: Runtime, Editor y Tests OK.
- **El shader no se puede compilar offline:** lo compila Unity al instalar.

## Para la PC1 (en orden)

1. `bash Logs/tanda/vidrio-terraza/instalar.sh`. Tiene que terminar en `INSTALADO vidrio-terraza`.
2. Esperar la compilación: sin errores de `StylizedLit.shader` en la consola.
   - EditMode: **solo** `LdrGlowTests` (3), en verde: `-testFilter SpellSimulator.Tests.LdrGlowTests`.
3. **Capturas:** usar `Logs/tanda/barreras14/capturas.cs` (fuera de Play, con las cortinas de barreras14 ya armadas por el Build).
   - Su `quest_terraza.png` es esta misma vista sin post-proceso y con `_GlowLdr = 1`.
   - **Esperado:** barrotes lavanda claro con núcleo luminoso, no palos violetas. Copiar esa captura como `Docs/Capturas/vidrio_terraza_quest.png`.
   - En `pc_terraza.png` no cambia nada.
4. **Quest** (cuando haya build), en la terraza durante el tutorial: las rejas tienen que verse lavanda claro, no violeta saturado.

## CHANGELOG (entrada nueva arriba)

```
## 2026-12-08 — Brillos sin tonemapping con núcleo caliente (vidrio-terraza)
- Quest y WebGL en Media: las rejas de luz de la barrera del tutorial, sobre las almenas de la terraza, se veían como «marcos violeta». Ya se comprimían con `LdrGlow`, pero sin bloom quedaban lavanda saturado y plano. Ahora `StylizedLit` además aclara cada brillo hacia blanco según su pico (`LdrGlowMath.CoreWhite = 0,45`), sin quemarlo ni cambiar el tono. En PC con post-proceso no cambia. No era `TerraceGlass`: su brillo de 1,35 es el grabado dorado, que ya se dibuja con `StylizedLit`.
```

## Commit (pathspec)

```
git add Assets/_Project/Materials/StylizedLit.shader Assets/_Project/Scripts/Rendering/LdrGlow.cs Assets/_Project/Tests/EditMode/LdrGlowTests.cs Docs/CHANGELOG.md
git commit -m "Quest y WebGL: los brillos sin tonemapping se aclaran hacia blanco (núcleo caliente) y las rejas de la terraza dejan de verse como marcos violeta" -m "Ya se comprimían con LdrGlow, pero sin bloom quedaban lavanda saturado y plano. StylizedLit aclara cada brillo según su pico (LdrGlowMath.CoreWhite 0,45), sin quemar ni cambiar el tono; en PC no cambia. TerraceGlass no era: su 1,35 es el grabado dorado, ya en StylizedLit." -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

Si `StylizedLit.shader` todavía tiene el `_RockTint` de la otra sesión sin commitear, agregar solo mis líneas (`git add -p`) o esperar a que esa sesión lo commitee.
