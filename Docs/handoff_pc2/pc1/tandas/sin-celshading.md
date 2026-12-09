# sin-celshading (tanda 18) — PC2, 2026-12-08

**Patch:** `Logs/tanda/sin-celshading.patch`, sobre `origin/pc2` 4853a7fa (ya incluye la fase A y el opt-batcher).
- Comprobado con `git apply --check` sobre un export de `origin/pc2`.
- Toca 6 archivos (2 shaders y 4 de Editor, uno nuevo) y no tiene commits.
- No toca `RPAsset`, post-proceso, `GraphicsQuality*`, `.mat`, `.unity` ni `.asset`.

## Qué cambia
| Dónde | Antes | Ahora |
|---|---|---|
| `StylizedLit` (mundo, suelo, pasto, techo, roca, cristal y roca de hechizo) | luz en 2 o 3 bandas toon (`_Bands`, `_Softness`) | luz suave `pow(N·L, _LightCurve)`. `_Bands` y `_Softness` salen del shader y del CBUFFER |
| `StylizedLit`, rim con `_RimSharpness` > 0 | corte nítido (transición de 0,06) del lado del sol | borde de luz ancho (transición de 0,4) del lado del sol, con más o menos la misma energía. Se mantiene el arreglo de KI-165 (en el suelo, rim suave) |
| `StylizedFoliage` (copas, arbustos, flores) | 3 bandas toon | `N·L` suave. `_Bands` y `_Softness` salen |
| Editor (`MapBuilder.ApplyCelLook`, `RenderingSetup.ApplyCelLook`, `ElementVfxSetup`) | fijaban `_Bands` y `_Softness` | fijan `_LightCurve = 1,6` (`MapBuilder.SoftLightCurve`) en los materiales que tenían 2 bandas. Las líneas de bandas se van. `Map > Apply Lighting` ahora también pasa por `StylizedRoof` y `StylizedGrass` |

**No cambia:**
- el contorno de tinta (`InkOutline`);
- `LdrGlow` y el núcleo caliente;
- `_GRASS_BURN`, el quemado progresivo y `_FarFade`;
- el ShadowCaster y el SRP Batcher de opt-batcher (el CBUFFER sigue siendo uno solo y compartido);
- las luces adicionales, que ya eran suaves;
- la saturación de la sombra (`_ShadowSaturation`) y el tinte de sombra, que no son cel.

**No agrega variantes:** las bandas eran uniformes, no keywords, así que no había variantes que sacar.

## Por qué hay una curva y no Lambert puro (que el brillo no salte)
El sol de Pradera está a 42° de elevación (rotación del Directional Light de la escena), así que en el suelo plano `N·L` = 0,669.

**Con 2 bandas**, todo lo que tiene `N·L` entre 0,25 y 0,75 recibía 0,5 de luz directa: el suelo, el pasto, los pisos y la mayoría de las paredes.

**Con Lambert puro**, el suelo pasaba a 0,669. Calculado con el ambiente trilight de la escena, el tinte de sombra y el sol de 1,35, eso es **un 11 % más de brillo en el suelo**, que es lo que más pantalla ocupa.

**Con `pow(N·L, 1,6)`**, en los materiales de 2 bandas:

| Superficie (sol de Pradera) | Bandas (antes) | Lambert puro | Curva 1,6 (ahora) |
|---|---|---|---|
| Suelo y pisos planos | 0,50 | 0,67 (+11 % de brillo) | 0,53 (**+2 %**) |
| Paredes verticales (media en las orientaciones iluminadas) | 0,39 | 0,47 (+5 %) | 0,35 (**−2 %**) |
| Laderas lejanas de la montaña | N·L (fundido de 55 a 110 m) | — | N·L, igual que antes (se mantiene el fundido) |

- Los materiales de **3 bandas** (follaje, `SpellCrystal`, `SpellRock`) no necesitan curva: con 3 bandas, una cara a 42° de sol ya recibía 0,667, y la media sobre una esfera es la misma (0,5).
- Lo que cambia en el aspecto es lo que se buscaba: desaparecen los escalones, las caras muy de frente al sol (`N·L` de 0,75 a 0,9) bajan un poco (de 1,0 a entre 0,63 y 0,85) y las de espaldas suben un poco. El brillo medio se mantiene.
- **No hizo falta tocar el ambiente.** Si después de las capturas Tamara quiere el mundo más claro u oscuro, la perilla es `MapBuilder.SoftLightCurve`: con 1,4 el suelo queda a +5 %, y con 1,8, a −1 %.

## Cuánto se ahorra (estimado, sin medir)
- **StylizedLit:** por píxel salen unas 11 instrucciones de ALU (floor, frac, smoothstep y la división por `_Bands`) y entra un `pow` (log2, mul, exp2). Es un neto de unas 8 de ALU menos y 2 de SFU más, sobre unas 200 a 300 de ese fragment shader: **entre 2 y 4 %** del sombreado de los StylizedLit. El rim cuesta lo mismo, porque solo cambian las constantes.
- **StylizedFoliage:** unas 12 instrucciones de ALU menos por píxel, sin `pow`: **entre 5 y 8 %** del sombreado del follaje.
- **CBUFFER:** 4 bytes menos en StylizedLit y 8 en Foliage. No hay variantes que sacar.
- **En ms:** en el Quest, probablemente **menos de 0,1 a 0,2 ms de GPU** a pantalla llena. En PC no se nota.

**Dicho claro:** el beneficio real es que la iluminación queda pareja en todo el mapa (Tamara: «está disparejo»), no el rendimiento. Lo que sí mueve los ms está en el informe de render: InkOutline lejano, pinos sin sombra y LOD del follaje.

## Verificado en la PC2
- **Compilación** del C# fuera de Unity (`compilar_exp7.mjs` sobre `git archive origin/pc2` + el patch): Runtime, Editor y Tests.EditMode OK.
- **Los shaders no se compilaron:** los compila Unity al instalarlos.
- **No pude sacar capturas:** sin Unity en la PC2. Quedan para la PC1 con el harness nuevo, como se explica abajo.

## Cómo lo prueba la PC1 (capturas antes y después)
1. **Capturas «antes»**, con el árbol todavía sin el patch:
   - `git apply --include='*HarnessSoftLightCapture.cs' Logs/tanda/sin-celshading.patch`
   - Desde el MCP o desde un script: `SpellSimulator.EditorTools.HarnessSoftLightCapture.Run("antes")`.
   - Sale `Docs/Capturas/sin_cel_{plaza,pradera,torre_pb,lago,montana}_antes.png`.
2. **Aplicar el resto:** `git apply --exclude='*HarnessSoftLightCapture.cs' Logs/tanda/sin-celshading.patch`
3. **Que compile el shader:**
   - Consola sin errores.
   - Inspector de `StylizedLit` con **«SRP Batcher: compatible»**, que no se tiene que perder.
4. **`SpellSimulator > Map > Apply Lighting`**, o el próximo `MapBuilder.Build()`, que lo llama. **Sin este paso, los materiales quedan en curva 1 (Lambert puro) y el suelo sube un 11 %.**
   - Unity reescribe `Stylized.mat`, `StylizedGround.mat`, `StylizedRock.mat`, `StylizedRoof.mat` y `StylizedGrass.mat` con `_LightCurve` = 1,6. Hay que commitearlos con el patch.
5. **Capturas «después»:** `HarnessSoftLightCapture.Run("despues")`. Comparar de a pares:
   - Sin escalones de luz en las paredes de la torre, las rocas, los troncos ni las copas.
   - El brillo medio del suelo y la pradera parecido (como mucho ±3 %).
   - La montaña igual.
   - El contorno de tinta, los vidrios de la terraza (núcleo caliente) y el pasto quemado sin cambios.
6. **Prueba a mano:**
   - Prender pasto: `_GRASS_BURN` y el quemado progresivo de un atril.
   - Mirar flores lejanas (`_FarFade`).
   - En el Quest, un vistazo desde la terraza.
7. **Medir (opcional):** OVR Metrics GPU antes y después en el mismo punto. La diferencia esperada está dentro del ruido.

## Lo que dejé como está (decisión de Tamara)
Hay dos efectos «toon» en partículas que no son iluminación, sino el dibujo del efecto:
- `SmokePuff`: humo de dos tonos (`_ShadeStep`).
- `SpellParticle` forma 2: la «bocanada toon» del polvo.

No los toqué: cuestan casi nada y cambiarlos cambia el look de los VFX. Si Tamara los quiere suaves también, se ensancha el `smoothstep` de `SmokePuff.shader:111` (±0,06 → ±0,3) y el borde de la forma 2 de `SpellParticle`.

## Para CHANGELOG (al instalar)
`sin-celshading (tanda 18): StylizedLit y StylizedFoliage sin bandas toon (luz suave; StylizedLit con _LightCurve = 1,6 en los materiales que tenían 2 bandas para conservar el brillo del suelo y las paredes); rim del lado del sol sin corte nítido; _Bands/_Softness fuera de los shaders y del Editor. Contorno de tinta, LdrGlow, quemado, _FarFade y SRP Batcher sin cambios.`
