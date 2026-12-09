# opt-batcher (fase A: A6 + A11) — PC2, 2026-12-08

**Patch:** `Logs/tanda/opt-batcher.patch`, sobre `origin/main` dcd78441.
- Comprobado con `git apply --check` contra el árbol de trabajo.
- Toca 6 archivos y no tiene commits.
- No toca `RPAsset`, post-proceso ni `GraphicsQuality*`.

## Qué cambia

### A6: StylizedLit entra al SRP Batcher (`Materials/StylizedLit.shader`)
- Saqué `UsePass "Universal Render Pipeline/Lit/ShadowCaster"`. Ese pase traía el `UnityPerMaterial` de URP Lit y dejaba fuera del batcher a todo el shader.
- En su lugar hay un pase `ShadowCaster` propio que copia el de URP:
  - el mismo sesgo (`ApplyShadowBias` con `_LightDirection`/`_LightPosition`);
  - el mismo recorte de z;
  - `_CASTING_PUNCTUAL_LIGHT_SHADOW` como `multi_compile_vertex`, igual que URP Lit y StylizedFoliage;
  - instancing.
- No agrega ninguna keyword. Hay menos variantes de sombra que antes, porque ya no están las de Lit: `_ALPHATEST_ON`, `LOD_FADE_CROSSFADE` y DOTS.
- **Culling:** el pase de Lit usaba `Cull [_Cull]`, y ninguno de los 7 materiales StylizedLit (ni los que se crean por código) tiene `_Cull`, así que valía 0 = Off. Agregué la propiedad `_ShadowCull` (Enum CullMode, default 0 = Off) y el pase usa `Cull [_ShadowCull]`. Si en la comparación las sombras cambian, el arreglo es poner `_ShadowCull` en 2 (Back).
- **El aspecto no cambia:**
  - La sombra del vaivén sigue quieta, como antes. Dejé anotado dónde pasarla por `ApplyAmbientSway` si Tamara lo quiere.
  - No toqué el pase forward, `InkOutline`, `LdrGlow`, `_GRASS_BURN`, el quemado, DepthOnly ni DepthNormals.
- Revisé que todas las propiedades del material que usa el HLSL estén en el único `CBUFFER` (script de chequeo): no queda ninguna afuera.

### A6: MaterialPropertyBlock solo cuando hace falta (`Scripts/Reactions/ElementReactive.cs`)
- `RefreshLook` calcula el tinte y el frente de quemado y **compara con lo último que escribió**.
  - Si el aspecto es el del material (sin carbón, sin humedad, sin frente), no pone bloque. Si había uno, lo saca con `SetPropertyBlock(null)`, igual que ya hace `FoliageBurn`. Así el renderer queda en el SRP Batcher.
  - Si no cambió (tolerancia: color 0,0015, por debajo de un escalón de 8 bits; frente 0,0005; alcance 5 mm), no hace nada.
  - Si cambió, escribe lo mismo que antes.
- Al descristalizar, si `Crystallized` devolvió un bloque vacío, se limpia, para que no quede un bloque vacío colgado.

### A11: salir temprano y repartir el refresco (`ElementReactive.cs`, `MagicWorld.cs`, `ReactionModel.cs`)
- **`ReactionModel.IsAtRest`** (puro, con tests) dice si un estado no cambia con `Step`: roto, o sin arder, seco, frío y sin poder encenderse solo. Si está quieto y no recibió exposición, `ElementReactive.Tick` sale de entrada: sin `Step` y sin repintar. Es el caso de casi todos los 438 de Pradera casi siempre.
- **Repintado repartido:**
  - `Tick` ya no repinta en el acto, sino que encola. `MagicWorld` calcula, después de su tick, un presupuesto (lo encolado dividido por los cuadros que hay hasta el próximo tick, de 1 a 6, con un mínimo de 8) y repinta esa cantidad en cada cuadro.
  - El estado, los eventos, las llamas y el daño siguen en el mismo cuadro que antes. Solo el color llega unos cuadros después, siempre menos de 1/15 s.
  - `ResetState`, `NetApply`, `SetProfile` y la descristalización siguen repintando en el acto.
- `Awake` encola un repintado, para que un estado inicial no fresco se pinte aunque nunca salga del reposo.
- `HarnessPlaySmoke` (quemado progresivo) llama a `ElementReactive.FlushAllLooks()` después de sus `Tick` manuales, porque lee el bloque en el acto. Es la única línea que cambia en el Editor.

**Comportamiento que cambia a propósito:** antes `RefreshLook` reescribía el bloque a 15 Hz aunque nada cambiara. Si otro componente pisara el bloque del mismo renderer, eso lo «arreglaba» solo. Ahora no se reescribe hasta que cambia el aspecto. No encontré quién lo pise: `Crystallized` guarda y devuelve el bloque original, y `FracturedProp` lo copia a las piezas.

## Verificado en la PC2 (sin Unity)
- **Compilación** fuera de Unity (`compilar_exp7.mjs` sobre `git archive dcd78441` + el patch): Runtime, Editor y Tests.EditMode OK.
- **`ReactionTests`:** 15/15 OK corriéndolos con el Mono de Unity (`MonoBleedingEdge`) y un mini-runner. Son los 11 de siempre más 4 nuevos de `IsAtRest`. Quedó afuera `ReactionTable_*`, que necesita ScriptableObject nativo.
- **El shader no se compiló:** lo compila Unity al instalarlo.

## Cómo lo verifica la PC1
1. **Compila el shader:** abrir `Materials/StylizedLit.shader` en el Inspector. Tiene que aparecer **«SRP Batcher: compatible»** (antes decía «not compatible», «UnityPerMaterial CBuffer inconsistent size»), y la consola tiene que quedar sin errores del shader.
2. **Tests y smoke:**
   - Tests EditMode en verde: `ReactionTests`, con los 4 `AtRest_*` nuevos.
   - `HarnessPlaySmoke` en verde, en particular «el quemado progresivo llega al shader … y el reinicio lo limpia» y «agua sobre lo que arde».
3. **Frame Debugger en Pradera (PC):**
   - En `DrawOpaqueObjects` y en `MainLightShadow`, los StylizedLit tienen que salir agrupados como **«SRP Batch»** en vez de cientos de «Draw Mesh» sueltos.
   - Contar los eventos antes y después en el mismo punto (Nexo, mirando la pradera).
   - Un reactivo mojado o quemándose sale aparte (con bloque), y es lo esperado.
4. **Las sombras no cambian:** comparar capturas antes y después desde un punto fijo con sol rasante.
   - Mirar algo de una sola cara (estandarte, tela, techo de tejas) y una roca.
   - Si cambian, `_ShadowCull` = 2 en el material y repetir.
   - Mirar también que la sombra del pasto siga igual (quieta).
5. **ms de CPU:**
   - **Profiler, hilo de render:** `RenderLoop.DrawSRPBatcher` en vez de `RenderLoop.Draw`. Anotar los ms del hilo de render (PC) en el mismo punto.
   - **Quest:** OVR Metrics, tiempo de CPU de la app y «CPU Level», 30 s quieto en el Nexo antes y después.
   - **`MagicWorld.Update`:** Profiler en Hierarchy, en un cuadro de tick y en uno sin tick. Antes, el cuadro de tick tenía el pico de `RefreshLook`/`SetPropertyBlock` de 438 reactivos (0,5 a 2 ms en Quest). Ahora tiene que quedar casi plano, y los cuadros sin tick suman solo `FlushLooks` (vacío si nada cambia).
6. **Prueba a mano del quemado y el mojado:**
   - Prender un atril o un cajón con fuego: el carbón avanza desde el impacto como antes.
   - Mojarlo: se oscurece y se apaga.
   - Esperar que se seque: vuelve al color del material.
   - Reiniciar el mundo: queda limpio.
   - Cristalizar algo mojado y soltarlo: vuelve a su aspecto.

## Para CHANGELOG (al instalar)
`opt-batcher (fase A6/A11): StylizedLit con ShadowCaster propio (SRP Batcher compatible, sin UsePass de URP Lit); ElementReactive solo pone MaterialPropertyBlock si el aspecto difiere del material y solo lo reescribe si cambia; MagicWorld saltea los reactivos quietos (ReactionModel.IsAtRest) y reparte el repintado entre ticks.`

## Fuera de alcance (quedan en la auditoría de CPU, B1)
- `DamageHealth` sigue haciendo `GetComponent<Crystallized>` por `Health` en cada tick.
- `FindFirstObjectByType<SpellCaster>` se reintenta en cada tick mientras no hay lanzador.
