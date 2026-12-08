# Tanda 14 `barreras14`: barreras mágicas que no parezcan cilindros violetas

**Pedido de Tamara** (reparto del 8/12): las barreras mágicas violetas tienen que verse más mágicas.

**Qué son hoy:** las cuatro rejas de luz del tutorial de `MapTutorial`:
- la de la terraza sobre las almenas (60 barrotes y 2 travesaños);
- la de la puerta;
- la de la rampa de la terraza;
- la del paso al centro de cristal.

Son barrotes finos de 3,5 a 5 cm con color de vértice HDR `(1,5; 0,7; 2,6)` y `StylizedLit`. No tienen nada entre los barrotes, así que se leen como varillas violetas.

**Necesita Build del mapa: sí.** Las cortinas las arma el Build, en el mismo constructor que las rejas: `MapTutorial.Build` llama a `MapBarrierCurtains.AddAll` apenas termina de armar las cuatro rejas. Así se rehacen en cada `MapBuilder.Build()`. No hay script que las agregue a mano.
- **Base:** origin/pc2 e55afe19.
- **No toca:** post-proceso, `RPAsset`, `StylizedLit`, `LdrGlow` ni `GraphicsQualityApplier`.

## Qué cambia

Cada reja lleva, entre sus barrotes, una **cortina**: una tira vertical que es hija de la reja. Por eso se prende y se apaga con ella, y la del paso al centro se hunde con los barrotes al abrirse.

La cortina usa un shader nuevo, **`SpellSimulator/MagicBarrier`**, que está pensado para el Quest:
- un solo pase, aditivo (`Blend One One`), sin `ZWrite` y con `Cull Off`;
- sin texturas, sin luces y sin partículas de CPU: todo es procedural en el fragment.

Las capas del efecto:
- **Runas que suben.** Grilla en metros (1,8 por metro, a 0,32 m/s), con filas alternadas. En el 38 % de las celdas aparece una runa tipo futhark: un palo vertical y hasta cuatro ramas elegidas al azar. Titilan despacio, nacen cerca del pie y se disuelven antes del borde de arriba.
- **Ondas.** Bandas que suben, onduladas a lo largo de la cortina.
- **Chispas suaves.** Puntos que flotan hacia arriba con vaivén y titilan. Son las «partículas», pero sin `ParticleSystem`.
- **Brillo al pie y borde.** Una franja que brilla donde la cortina toca el piso o las almenas. Un fresnel hace brillar la cortina vista de canto, así que el contorno del anillo de la terraza se marca de lejos.
- **Velo.** Fondo violeta tenue que se disuelve hacia arriba, con un pulso lento.

**Sin HDR (Quest, WebGL en Media):** el shader lee la misma global `_GlowLdr` que pone `LdrGlow` por cámara.
- Con 1 comprime con `1 − e^−x`, como los brillos de `StylizedLit`, en vez de recortar a violeta saturado.
- Con HDR y post-proceso deja el color tal cual y lo baja el tonemapping.
- No toqué `LdrGlow`, solo leo su global.

**Costo:**
- Unas 5 llamadas a `Seg`, 3 hashes y 4 senos por píxel, en una sola capa aditiva.
- 4 mallas chicas (el anillo tiene 122 vértices) y 4 draw calls, solo mientras el tutorial está activo: `TutorialActive` está apagado el resto del tiempo.
- Sin sombras, sin sondas de luz y sin allocations.

Los barrotes no cambian: quedan como el marco de la cortina.

## Archivos

| En la tanda (`Logs/tanda/barreras14/`) | Va a |
|---|---|
| `MagicBarrier.shader` | `Assets/_Project/Materials/MagicBarrier.shader` (nuevo) |
| `MagicCurtainMesh.cs` | `Assets/_Project/Scripts/Rendering/MagicCurtainMesh.cs` (nuevo; lógica pura, la malla de la tira) |
| `MapBarrierCurtains.cs` | `Assets/_Project/Editor/Map/MapBarrierCurtains.cs` (nuevo; crea `MagicBarrier.mat` y pone las 4 cortinas) |
| `MagicCurtainMeshTests.cs` | `Assets/_Project/Tests/EditMode/MagicCurtainMeshTests.cs` (nuevo, 4 tests) |
| `parche_maptutorial.txt` | `MapTutorial.Build` llama a `MapBarrierCurtains.AddAll` después de armar las rejas (1 línea) |
| `capturas.cs` | RunCommand, no se instala: 6 capturas (después del Build) |
| `instalar.sh` | lo instala todo |

Lo crea Unity durante el Build; no está escrito a mano:
- `Assets/_Project/Materials/MagicBarrier.mat`;
- `Assets/_Project/Art/Generated/Tutorial_BarrierCurtain_{Terrace,Door,TerraceGate,Center}.asset`;
- los `.meta` de los archivos nuevos.

**Compilación offline** contra **origin/pc2 e55afe19**: Runtime, Editor y Tests OK (con el parche de `MapTutorial`); `capturas.cs` OK como RunCommand.
- Para compilar contra origin/pc2 le agregué la opción `--base <ref>` a `compilar_prueba.mjs`: `node Logs/tanda/compilar_prueba.mjs <scratch> --base origin/pc2`.
- **El shader no se puede compilar offline:** lo compila Unity al instalar. Revisar la consola.
- `instalar.sh` lo probé sobre una copia: aplica limpio.

## Para la PC1 (en orden)

1. Con Unity sin Play: `bash Logs/tanda/barreras14/instalar.sh`. Tiene que terminar en `INSTALADO barreras14`.
2. Esperar la compilación. En la consola **no** tiene que haber errores del shader `SpellSimulator/MagicBarrier`.
   - EditMode: **solo** `MagicCurtainMeshTests` (4), en verde: `-testFilter SpellSimulator.Tests.EditMode.MagicCurtainMeshTests`.
3. **Build del mapa** (`MapBuilder.Build()`, como en cada tanda), con barreras14 ya instalada y compilada.
   - En la consola: sin `[Mapa] cortinas: no hay …` ni `falta el shader SpellSimulator/MagicBarrier`.
   - Crea `MagicBarrier.mat` la primera vez y las mallas `Tutorial_BarrierCurtain_*`. En la escena quedan `MagicCurtain_Terrace` y `MagicCurtain_Door` (bajo `BarrierCage`), `MagicCurtain_Gate` (bajo `TerraceGate`) y `MagicCurtain_Center` (bajo `TerraceCenterGate/Bars`).
4. Fuera de Play, después del Build: correr `Logs/tanda/barreras14/capturas.cs`. El log dice cuántas cortinas encontró (tienen que ser 4). Saca 6 capturas en `Logs/barreras14/` y deja las rejas apagadas como estaban:

   | Captura | Qué mirar |
   |---|---|
   | `pc_terraza.png` / `quest_terraza.png` | Desde adentro de la terraza hacia las almenas: velo con runas y chispas subiendo, brillo sobre las almenas y el borde del anillo marcado. |
   | `pc_puerta.png` / `quest_puerta.png` | La reja de la puerta desde afuera: la cortina llena el vano, sin tapar del todo la puerta. |
   | `pc_centro.png` / `quest_centro.png` | La reja del paso al centro de cristal, con el arco de arriba. |

   - `pc_` = cámara con HDR y post-proceso, como el PC. `quest_` = sin post-proceso y `_GlowLdr = 1`, como el visor y WebGL en Media.
   - **Esperado:** en `quest_` el velo es lavanda y las runas son blanco lavanda, sin manchas violeta saturado ni blanco quemado. En `pc_` se ve igual o un poco más brillante.
   - **Si se ve demasiado fuerte o demasiado tenue:** se ajusta en `MagicBarrier.mat` (`_Intensity`, `_Veil`, `_RuneAmount`, `_Sparks`) sin tocar código. Avisame con la captura.
5. **Mover:** las runas suben y las ondas corren. Se ve en Play, o en la Scene view con «Always Refresh». Las capturas son fotos fijas.
6. **Quest** (cuando haya build): en la terraza durante el tutorial tiene que verse igual que `quest_terraza.png` y sin bajón de cuadros.

## CHANGELOG (entrada nueva arriba)

```
## 2026-12-08 — Barreras mágicas con vida (barreras14)
- Las rejas de luz del tutorial (terraza, puerta, rampa y paso al centro de cristal) parecían cilindros violetas: ahora llevan entre los barrotes una cortina con el shader nuevo `SpellSimulator/MagicBarrier`, con runas que suben, ondas, chispas suaves, brillo al pie y borde por fresnel. Es procedural, de un solo pase aditivo y sin texturas ni partículas de CPU (Quest). Sin tonemapping comprime con la `_GlowLdr` de `LdrGlow`. La malla la arma `Rendering/MagicCurtainMesh` (tests `MagicCurtainMeshTests`) y las cortinas `Editor/Map/MapBarrierCurtains`, desde `MapTutorial.Build`.
```

## Commit (pathspec)

```
git add Assets/_Project/Materials/MagicBarrier.shader Assets/_Project/Materials/MagicBarrier.shader.meta Assets/_Project/Materials/MagicBarrier.mat Assets/_Project/Materials/MagicBarrier.mat.meta Assets/_Project/Scripts/Rendering/MagicCurtainMesh.cs Assets/_Project/Scripts/Rendering/MagicCurtainMesh.cs.meta Assets/_Project/Editor/Map/MapBarrierCurtains.cs Assets/_Project/Editor/Map/MapBarrierCurtains.cs.meta Assets/_Project/Editor/Map/MapTutorial.cs Assets/_Project/Tests/EditMode/MagicCurtainMeshTests.cs Assets/_Project/Tests/EditMode/MagicCurtainMeshTests.cs.meta Docs/CHANGELOG.md
git commit -m "Barreras mágicas con vida: cortina con runas que suben, ondas, chispas y fresnel entre las rejas de luz del tutorial" -m "Shader nuevo SpellSimulator/MagicBarrier (procedural, un pase aditivo, sin texturas ni partículas de CPU; comprime con _GlowLdr sin tonemapping). MagicCurtainMesh arma la tira y MapBarrierCurtains pone las cuatro cortinas desde MapTutorial.Build." -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

Las mallas y la escena van con el commit del Build:
- `Assets/_Project/Art/Generated/Tutorial_BarrierCurtain_*.asset` (+ `.meta`);
- `Pradera.unity`, solo los hunks de los `MagicCurtain_*`.

Las capturas, si se suben: `Docs/Capturas/barreras14_{pc,quest}_terraza.png`.
