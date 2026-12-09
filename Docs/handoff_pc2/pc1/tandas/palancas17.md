# Tanda 17: palancas17 (en VR las palancas se agarran y se bajan hasta el tope)

Sale de la prueba de Tamara en la build 15. Nada está instalado en `Assets/`: todo está en `Logs/tanda/palancas17/`.
**Compilado offline contra origin/pc2 limpio** (dcd78441, sacado con `git archive`, sin el trabajo sin commitear de otras sesiones): Runtime, Editor y Tests EditMode **sin errores**.
No se corrió Build, Play ni tests en Unity.
Orden: **1) instalar → 2) compilar + EditMode → 3) Build del mapa → 4) smoke → 5) commit**. **Necesita Build: sí** (el mango de la palanca de saltear pasa a ser un objeto aparte y las dos palancas suman `PullLever`).

## Qué cambia
**Palancas del juego** (revisadas todas: son dos; `Art/Generated/Lab_Lever.asset` es una malla huérfana que ningún código usa):
1. **Saltear el tutorial** (terraza de la torre, `TutorialSkipLever`).
2. **Sin daño** (laboratorio, `NoDamageLever`).

**Cómo se usan ahora**
- **VR:** se apunta o se acerca la mano, se mantiene el **grip** y se **tira hacia abajo siguiendo el arco** de la perilla. Lo que la mano avanza sobre la tangente del arco, dividido el largo del arco, es recorrido.
  - Al llegar al **tope** suena un clic (`ui_confirm`), da un pulso fuerte en ese mando y se acciona.
  - Al soltarla vuelve sola a su reposo.
  - Tocarla o apuntar con grip o gatillo **ya no la acciona**: `Press()` no hace nada en VR.
- **PC:** **E** sigue igual. Además, **clic y arrastrar el mouse hacia abajo** la baja hasta el tope; 240 px recorren toda la palanca.
- **Saltear:** el brazo baja 45° hacia quien llega (de −22° a −67° de la vertical). Al tope te lleva al Nexo y la palanca vuelve arriba. Con E en PC baja de golpe y vuelve.
- **Sin daño:** es un interruptor de dos topes.
  - **Abajo** (hacia quien llega, +28°) = sin daño; **arriba** (−28°) = con daño.
  - Queda donde la dejás: su reposo sigue a `NoDamageSetting.On`.
  - En un mismo agarre se puede bajar y volver a subir.

**Código**
- **Nuevo** `Scripts/World/PullLever.cs`: `PullLever : IManipulable`, más la interfaz `ILeverTarget { LeverRestsDown; LeverThrown(bool down) }`.
  - Usa la captura de perillas que ya existe en `PlayerInteractor.Manipulate`: grip mantenido en VR, clic mantenido en PC.
  - No toca `PlayerInteractor` ni `PlayerInputReader` (este es de Damián).
  - No aloca por frame.
  - El mando del pulso sale de `PlayerInteractor.VrRayRight`, que se lee una vez al agarrar.
- **Nuevo** `Scripts/World/PullLeverMath.cs`: matemática pura (recorrido por mano o mouse, tope que cuenta una sola vez al llegar y solo el contrario al de partida, vuelta sola, ángulo).
- **Nuevo** `Tests/EditMode/PullLeverMathTests.cs`: 4 tests.
- `TutorialSkipLever` y `NoDamageLever` implementan `ILeverTarget`.
  - Su `Press()` (E) solo actúa en PC.
  - `TutorialSkipLever.Skip()` queda público para el harness.
  - `NoDamageLever` ya no gira el mango si hay `PullLever`; sin Build se comporta como antes.
- `Editor/Map/MapTutorial.cs` (`SkipLever`):
  - La pieza `P_Palanca` del FBX `SM_Palanca_Salteo` (verifiqué que el FBX tiene `P_Base`, `P_Palanca` y `P_Texto_*`) se hornea aparte, en un hijo **«Handle»** con el pivote en el eje (0, 0,985, 0). El pie queda con el resto.
  - Suma `PullLever` (0° → −45°, perilla a 0,44 m).
  - Con el modelo de cajas de respaldo pasa lo mismo.
- `Editor/Map/MapLab.cs` (`NoDamageLever`):
  - Suma `PullLever` sobre el «Handle» que ya existía (−28° → +28°, perilla a 0,44 m).
  - El cartel pasa de «E: prender o apagar» a «Bajala: sin daño · subila: con daño».
- `Scripts/World/VrTutorialTexts.cs`: `Note_Tutorial_Skip` pasa a «[Agarre] y bajá la palanca · Saltear tutorial / Tirá hasta el tope (clic): vas al Nexo».
- `Editor/HarnessPlaySmoke.cs`: el salteo del tutorial y «sin daño» se prueban **arrastrando la palanca** (clic de PC capturado) en lugar de `Press()`. Hay un helper nuevo, `DragLever`.

## 1. Instalar
| Origen | Destino |
|---|---|
| `Logs/tanda/palancas17/PullLever.cs` | `Assets/_Project/Scripts/World/PullLever.cs` (nuevo; Unity crea el `.meta`) |
| `Logs/tanda/palancas17/PullLeverMath.cs` | `Assets/_Project/Scripts/World/PullLeverMath.cs` (nuevo) |
| `Logs/tanda/palancas17/PullLeverMathTests.cs` | `Assets/_Project/Tests/EditMode/PullLeverMathTests.cs` (nuevo) |
| `git apply Logs/tanda/palancas17/palancas17.patch` | `TutorialSkipLever.cs`, `NoDamageLever.cs`, `VrTutorialTexts.cs`, `MapTutorial.cs`, `MapLab.cs`, `HarnessPlaySmoke.cs` |

- `git apply --check` pasa contra el árbol de trabajo actual, que tiene 4 líneas sin commitear de otra sesión en `HarnessPlaySmoke.cs`. Si algo cambió, usar `--3way`.
- **Fase A:** si toca alguno de estos 6 archivos, aplicar con `--3way` después de ella.
- Para recompilar offline: `node Logs/tanda/palancas17/compilar.mjs <scratch> <árbol de origin/pc2 sacado con git archive>`.

## 2. Chequeos
- EditMode: `PullLeverMathTests`, 4 tests nuevos:
  - `Mano_SiguiendoElArco_BajaHastaElTopeYNoSePasa`
  - `Mouse_HaciaAbajoBaja_HaciaArribaSube`
  - `Tope_CuentaUnaSolaVezAlLlegar_YSoloElContrario`
  - `AlSoltar_VuelveSolaAlReposo`
- Smoke, **después del Build**:
  - «tutorial: la barrera encierra la torre y la palanca saltea (…, bajada hasta el tope True)»
  - «palancas17: la palanca de saltear tiene mango que se baja (PullLever True, llego al tope True)»
  - «palancas17: la palanca sin daño se baja hasta el tope (enciende True) y se sube (apaga True); PullLever True»
  - Siguen en verde «vida en Libre…» y las barras.
  - Sin Build fallan las dos líneas de palancas17 (no hay `PullLever` en la escena); el resto anda como antes.
- **A mano en el Quest (lo que pidió Tamara):**
  - En la terraza, agarrar la palanca con el grip y bajarla: tiene que seguir la mano, hacer clic con pulso al llegar abajo y llevar al Nexo.
  - Solo tocarla o apretar el grip sin mover la mano no hace nada.
  - En el laboratorio, bajarla prende «sin daño» y subirla lo apaga.
  - Si el arco se siente corto o largo, se ajustan los topes en `MapTutorial.SkipLeverDownAngle` y en `NoDamageLever.OnAngle`/`OffAngle`.

## 3. Commit
Pathspec:
```
Assets/_Project/Scripts/World/PullLever.cs Assets/_Project/Scripts/World/PullLever.cs.meta Assets/_Project/Scripts/World/PullLeverMath.cs Assets/_Project/Scripts/World/PullLeverMath.cs.meta Assets/_Project/Tests/EditMode/PullLeverMathTests.cs Assets/_Project/Tests/EditMode/PullLeverMathTests.cs.meta Assets/_Project/Scripts/World/TutorialSkipLever.cs Assets/_Project/Scripts/World/NoDamageLever.cs Assets/_Project/Scripts/World/VrTutorialTexts.cs Assets/_Project/Editor/Map/MapTutorial.cs Assets/_Project/Editor/Map/MapLab.cs Assets/_Project/Editor/HarnessPlaySmoke.cs Docs/CHANGELOG.md Docs/GAME_DESIGN.md
```
Más la escena y las mallas generadas (`Art/Generated/Tutorial_SkipLever*.asset`) si van con el Build.

Mensaje:
```
Palancas: en VR se agarran y se bajan siguiendo el arco hasta el tope, con clic

Pedido de Tamara (build 15). PullLever (IManipulable) usa la captura de perillas:
en VR grip mantenido y la mano empuja la perilla por su arco; al tope suena un
clic con pulso y se acciona, y al soltarla vuelve sola. Tocarla o apuntarle ya no
la acciona. En PC sigue E y ademas clic y arrastrar hacia abajo. La palanca de
saltear el tutorial separa su brazo (P_Palanca) en un mango con pivote en el eje;
la de «sin daño» es un interruptor de dos topes (abajo sin daño). Tests
PullLeverMathTests y smoke arrastrando las dos palancas.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

`Docs/CHANGELOG.md`, arriba de todo:
```
## 2026-12-08 — Palancas que se bajan con la mano en VR (palancas17)

- Pedido de Tamara (build 15). Las dos palancas del juego (saltear el tutorial en la terraza y «sin daño» en el laboratorio) usan `PullLever`: en VR se agarran con el grip y se tiran hacia abajo siguiendo el arco; al llegar al tope hay clic (`ui_confirm`) y pulso en el mando, y se accionan. Al soltarlas vuelven solas a su reposo. Tocarlas o apuntarles ya no alcanza. En PC sigue E y también clic y arrastrar hacia abajo. La de saltear tiene ahora el brazo como mango aparte (pieza `P_Palanca`, pivote en el eje) y baja 45°. La de «sin daño» es un interruptor de dos topes: abajo, sin daño; arriba, con daño. `PullLeverMath` con 4 tests EditMode y smoke que arrastra las dos palancas. Necesita Build.
```

`Docs/GAME_DESIGN.md`: en la línea de la palanca «Sin daño» (Modo Libre) y en la tabla de controles de VR, si nombra palancas, agregar «las palancas se agarran con el grip y se bajan hasta el tope (clic); en PC, E o clic y arrastrar».

## 4. Fuera de esta tanda
- El cartel de PC de la terraza («**E** · Saltear tutorial») no cambia: E sigue andando.
- Con manos rastreadas (sin mandos), el grip es el pellizco que ya usan las perillas. No lo probé.
