# Tanda 18b `cristales18b`: esquirlas de cristal celestes y con brillo

**Pedido:** terminar cristales18 con las esquirlas. Que `CrystalShards` se vea celeste y con brillo, sobre el sistema global de opt-romper.

- **Base:** origin/pc2 64e4ee8c, la última después de hacer fetch. Ya trae opt-romper (82ab8fa5) y cristales18 (bf5737d9).
- **Necesita Build del mapa: no.** Es solo código de runtime.
- **No toca:** materiales, assets, post-proceso, `RPAsset` ni `LdrGlow`.

## Qué era

Las esquirlas que salen al descristalizar usan el material `SpellCrystal` (StylizedLit, celeste muy claro) con color de partícula `(0.75, 0.95, 1)`: casi blancas, sin brillo y todas iguales.

## Qué cambia (`CrystalShards.cs`, sigue siendo el sistema global de opt-romper)

1. **Celestes:** cada esquirla toma un tono al azar entre celeste claro `(0.78, 0.96, 1)` y celeste hielo `(0.45, 0.82, 1)`.
   - El color va por `EmitParams.startColor`, sin HDR, porque el color de partícula es Color32.
2. **Giran:** rotación 3D al azar y giro de hasta 540°/s, así las caras atrapan la luz y titilan mientras caen.
3. **Brillo helado:** el renderer compartido lleva por `MaterialPropertyBlock` el `_CrystalGlow` de StylizedLit que agregó cristales18: borde celeste por fresnel y algo de luz propia.
   - Sin tonemapping se comprime como todo StylizedLit.
   - Es **un solo MPB, puesto una vez** al crear el sistema. Ningún material nuevo.
   - Las esquirlas ya no proyectan sombra.
4. **Destellos:** cada ráfaga suma 4 destellos aditivos (2 en VR, por `ParticleBudget.Scale`). Duran 0,35 s: aparecen, crecen un poco y se apagan, de blanco a celeste.
   - Van en un **segundo sistema global** (`CristalDestellos`), uno por aspecto como las esquirlas, con tope de 64 vivos en PC y 24 en VR.
   - Su material es el aditivo de la primera capa o impacto del mismo aspecto que no tenga malla (para el cristal, `SpellSparks`, el de `CrystalSparkle`/`CrystalGlint`). No se crea ningún material. Si el aspecto no tiene una capa así, no hay destellos y todo lo demás sigue igual.
5. **opt-romper intacto:**
   - Sigue siendo un `Emit` por partícula sobre sistemas creados una sola vez, sin allocations por ráfaga.
   - El tope de esquirlas (192 en PC, 96 en VR), el presupuesto y la onda de `CrystalThawMath` quedan igual.
   - Cantidad, velocidad, caída y vida de las esquirlas no cambian.
6. **Lógica pura nueva:** `CrystalShardsMath` (colores, brillo, cantidad y tope de destellos), con 2 tests EditMode.

## Archivos (`Logs/tanda/cristales18b/`)

| En la tanda | Va a |
|---|---|
| `CrystalShards.cs` | `Assets/_Project/Scripts/World/CrystalShards.cs` (reemplazo) |
| `CrystalShardsMath.cs` | `Assets/_Project/Scripts/World/CrystalShardsMath.cs` (nuevo) |
| `CrystalShardsMathTests.cs` | `Assets/_Project/Tests/EditMode/CrystalShardsMathTests.cs` (nuevo, 2 tests) |
| `capturas.cs` | RunCommand en Play, no se instala |
| `instalar.sh` | Lo instala. Para si no encuentra el `CrystalShards.cs` de opt-romper o si ya está instalado. |

- **Compilación offline** contra origin/pc2 64e4ee8c (`--base origin/pc2`): Runtime, Editor y Tests OK; `capturas.cs` OK.
- **Instalador:** probado sobre una copia; instala y la segunda vez para.
- **Nada probado en Play:** son partículas, las ve la PC1.

## Para la PC1 (en orden)

1. `bash Logs/tanda/cristales18b/instalar.sh`. Tiene que terminar en `INSTALADO cristales18b`.
2. EditMode: **solo** `CrystalShardsMathTests` (2), en verde: `-testFilter SpellSimulator.Tests.EditMode.CrystalShardsMathTests`.
3. **Captura en Play (PC):** correr `Logs/tanda/cristales18b/capturas.cs`.
   - Tira 3 ráfagas 1,2 m delante de la cámara y saca `pc_esquirlas.png` y `quest_esquirlas.png` en `Logs/cristales18b/`.
   - El log tiene que mostrar esquirlas vivas (~36) y destellos vivos (~12). Si los destellos dan `-1`, el aspecto no tiene capa aditiva: avisame.
   - **Esperado:** esquirlas celestes de dos tonos, con borde claro, y unos destellos blanco celeste. En `quest_` sin blanco quemado.
4. **A mano:** cristalizar unas cajas y esperar que se descristalicen. Las esquirlas salen celestes, girando, con destellos y en onda (la de opt-romper).

## CHANGELOG (entrada nueva arriba)

```
## 2026-12-09 — Esquirlas de cristal celestes y con brillo (cristales18b)
- `CrystalShards` (sistema global de opt-romper): cada esquirla toma un celeste entre dos tonos, gira y lleva el brillo helado de StylizedLit (`_CrystalGlow` por MaterialPropertyBlock en el renderer compartido). Cada ráfaga suma unos destellos aditivos en un segundo sistema global, con el material de una capa del mismo aspecto y tope de 64 en PC y 24 en VR. Lógica en `CrystalShardsMath` (tests).
```

## Commit (pathspec)

```
git add Assets/_Project/Scripts/World/CrystalShards.cs Assets/_Project/Scripts/World/CrystalShardsMath.cs Assets/_Project/Scripts/World/CrystalShardsMath.cs.meta Assets/_Project/Tests/EditMode/CrystalShardsMathTests.cs Assets/_Project/Tests/EditMode/CrystalShardsMathTests.cs.meta Docs/CHANGELOG.md
git commit -m "Esquirlas de cristal celestes, que giran, con brillo helado y destellos (cristales18b)" -m "Sobre el sistema global de opt-romper: color celeste por EmitParams, _CrystalGlow de StylizedLit por MPB en el renderer compartido y un segundo sistema global de destellos aditivos con tope (64 PC / 24 VR). CrystalShardsMath con tests." -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```
