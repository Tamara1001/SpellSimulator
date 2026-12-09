# opt-vfx — Reserva de efectos para el cuadro del lanzamiento (A12)

> 2026-12-08, PC2. Patch sin commitear: [`Logs/tanda/opt-vfx.patch`](opt-vfx.patch), hecho sobre `origin/main` dcd78441.
> - `git apply --check` pasa sobre el árbol actual.
> - Se compiló fuera de Unity con `compilar_exp7.mjs`: **Runtime, Editor y Tests EditMode OK**.
> - **No se abrió Unity:** ni los tests ni el aspecto se probaron en Play.

## Qué cambia

**1. Reserva de objetos de efecto (`Output/VfxPool.cs`, nuevo, más `VfxPoolRunner.cs`).** Antes, cada hechizo hacía en su cuadro un `new GameObject` + `AddComponent<ParticleSystem>` por cada pista (entre 3 y 30) y otro par para la `Light`. Ahora esos objetos se crean **antes** y el hechizo los toma ya hechos.

- **El aspecto no cambia porque no se reciclan.** La reserva guarda objetos *recién creados*, intactos y con los valores por defecto de Unity, igual que un `AddComponent`. Quien los pide los configura con el mismo código de siempre. Al terminar el hechizo se destruyen como antes. No hay estado residual de un hechizo anterior, que era el riesgo de un pool con reciclado.
- **Relleno:**
  - 1 objeto por cuadro desde el arranque, unos 0,1 ms. El primer hechizo ya encuentra 16.
  - **4 por cuadro mientras un sello carga.** `SpellOutputController` escucha `SpellCaster.SealCharging`, como `SealGlowDirector`, y llama a `VfxPool.Prepare(elemento)`.
- **Por elemento:** cada `SpawnSpellEffect` anota cuántos objetos usó (`VfxPool.Learn`). La próxima carga de ese elemento agranda la reserva a eso más un margen de 4, entre 16 y 48.
- **Si la reserva se vacía**, o fuera de Play (tests EditMode), se crea en el momento como antes (`VfxPool.Missed`).
- Usan la reserva:
  - `ElementVfx.Create`: todas las pistas de `SpellManifestation`, más `LabWindVisual` y `WaterContainer`.
  - `CastFlourish.MakeSystem`: círculo, onda, destello y orbe de luz.
  - La `Light` "Glow" de `SpellManifestation`.
  - `WaterEffects.Create`: el chorro y las gotas del orbe de agua, y también los efectos de `WaterVolume` y `UnderwaterView` al cargar.
- Los objetos de reserva viven apagados en `VfxPool/Reserva` (`DontDestroyOnLoad`): no se ven, no simulan y no corren `Awake` hasta que se entregan. Al entregarse, el orden de prender, posicionar y `Stop` es el mismo que antes.

**2. `CrystalSpell`: ya no crea 2 materiales por cast.** Ahora hay un material `Sprites/Default` blanco compartido, y el color (con el desvanecido de la esfera) va por `MaterialPropertyBlock` (`_Color`) en cada renderer. `CrystalTimedVisual` tiene un `Setup(mode, seconds, renderer, color)` nuevo; el `Setup` con material propio queda igual por compatibilidad. El color final es el mismo: material blanco × `_Color` de antes.

**3. `AudioDirector`:** sin listener, lo busca cada 1 s en lugar de en cada cuadro. El primer cuadro lo busca enseguida, igual que antes.

**4. Test EditMode nuevo (`Tests/EditMode/VfxPoolTests.cs`):**
- Fuera de Play crea como antes: nombre, padre, posición y rotación correctos, y la `Light` también.
- `Prepare` agranda la reserva a lo usado más el margen, con tope.

## Lo que no cambia (queda para otra tanda)

- La **configuración** de módulos de cada pista sigue en el cuadro del cast. Son llamadas nativas baratas, pero son muchas.
- `ElementVfx.AddLayer` sigue clonando la pista con `Instantiate`. Hace falta: la capa copia la pista ya configurada.
- La **destrucción** al final del hechizo sigue igual, pero ya no cae en el cuadro del cast.
- Rocas y piedras con `MeshCollider` (`RockSpell` y `EarthShapes`) siguen igual: el cocinado está en el informe de física.
- No se tocaron `SpellCaster`, `SealReader`, `GlyphClassifier`, `MagicWorld` ni `ElementReactive`.

## Prueba en la PC1

**Antes:** `git apply Logs/tanda/opt-vfx.patch` (con o después de la fase A) y esperar a que Unity compile. Las `.meta` nuevas van en el patch.

1. **Tests:** correr EditMode (incluye `VfxPoolTests`) y `HarnessPlaySmoke`. El harness de materiales salta los `ParticleSystemRenderer`, así que la reserva no lo afecta.
2. **Aspecto, a ojo y con capturas:** lanzar fuego, agua, viento, tierra, luz y cristal, y un sello con signos (por ejemplo, fuego + 2 columnas). Comparar con una captura de `main` sin el patch:
   - las pistas deben verse igual;
   - en la jerarquía, `Spell_*` debe tener los mismos hijos con los mismos nombres (`Charge`, `Burst`, `CastCircle`, `Glow`…);
   - la esfera de cristal se desvanece en medio segundo y la placa se achica al final.
3. **Profiler, en el cuadro del cast, el primer hechizo y el décimo.** Medir en una Development Build de Windows con *Autoconnect Profiler*; para el reparto fino, Deep Profile en el Editor.
   - Ubicar el cuadro del lanzamiento: `SpellCaster.Update` → `Cast` → `SpellOutputController.SpawnSpellEffect`.
   - Anotar el tiempo total y el **GC Alloc** de `SpawnSpellEffect`, y dentro de él `SpellManifestation.Init`, `ElementVfx.Create` y `CastFlourish.Create`.
   - **Primer cast** (unos 2 s después de cargar la escena, para que la reserva tenga sus 16): no debería verse `GameObject..ctor` ni `AddComponent` bajo `ElementVfx.Create`. Debería verse `VfxPool.TakeParticleSystem`, con un costo de µs.
   - **Décimo cast, del mismo elemento que el primero y con signos:** igual que el primero, aunque el sello use más de 16 pistas. La carga anterior ya agrandó la reserva.
   - Comparar con los mismos dos cuadros en `main` sin el patch. Lo esperado: `SpawnSpellEffect` baja en lo que costaban la creación de objetos y los `AddComponent`. **La configuración de módulos y la compilación de shaders del primer uso (A6) siguen pesando**, así que el primer cast de cada elemento puede seguir mostrando `Shader.CreateGPUProgram` en el hilo de render.
   - En la jerarquía, en Play: `DontDestroyOnLoad/VfxPool/Reserva` vuelve a llenarse durante la carga del sello siguiente (de 16 a 48 objetos apagados).
4. **Costo de fondo:** quieto 30 s, `VfxPoolRunner.Update` debería ser ≈0 cuando la reserva está llena, y unos 0,1 ms en los cuadros en que crea un objeto.
5. **Cristal:** en el Frame Debugger o en el Profiler, la esfera y la placa ya no deberían mostrar `Material..ctor` en el cuadro del cast.

## Para el CHANGELOG (al integrar)

`Reserva de efectos (VfxPool): las pistas de partículas, la floritura y la luz de cada hechizo se crean antes, durante la carga del sello, y el cuadro del lanzamiento las toma hechas (mismo aspecto). El cristal usa un material compartido con MaterialPropertyBlock y AudioDirector busca el listener cada 1 s.`
