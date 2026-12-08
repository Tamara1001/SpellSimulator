# Tanda arte-mapa4b: sin la piedra de la puerta y espejo sin brillos modelados (necesita Build)

Base: HEAD c3732994 (incluye arte-mapa3). Instalar con `git apply Logs/tanda/arte-mapa4b/arte-mapa4b.patch`; aplica limpio sobre HEAD.

## 1. Piedra de la puerta (`TutorialDoorStone`) fuera
Tamara: «es feo». El Build ya no la arma.
- **Qué cambia para el jugador:** la puerta de la torre se destraba solo con el viento (el sensor delante de la hoja, la solución con cartel y caballete) o salteando el tutorial.
  - Antes había un atajo sin cartel: romper la piedra con tierra + Crush. Ese atajo ya no existe.
  - La pista que brillaba sobre la piedra tampoco existe; la del caballete de la planta baja sigue.
- **Archivos:**
  - `MapTutorial.cs`: se van el bloque de la piedra, `DoorStoneName` y `StoneAngle`. `DoorLocks` ya no devuelve la piedra y `ConfigureDoor(…, latches, null)`.
  - `TowerTutorial.cs` no se toca: con `doorStone` nulo, su lógica ya lo ignora.
  - `InteractHint.cs` e `InteractHintRules.cs`: sin `HintKind.DoorStone`, sin su nombre y sin la alternativa en el paso de la planta baja.
  - Harness:
    - `HarnessPlaySmoke`: el chequeo de la planta baja ahora espera «sin piedra True» en vez de «piedra rompe»;
    - `HarnessSpellTest`: sin el escenario «piedra+crush»;
    - `HarnessTutorials`: sin `tower.stone`.
  - `InteractHintRulesTests`: el caso de visibilidad usa `Easel` y se va la comparación del nombre de la piedra.

## 2. Espejo sin los brillos modelados
- `WhaMirror.Bake` ya no hornea en el marco las piezas `WHA_MirrorPaneShine` del FBX, que quedaban delante del reflejo; tampoco la luna pintada, como antes.
- `PaneShape` las sigue leyendo solo para saber qué cara es la de adelante. No cambian el reflejo (`PlanarMirror`), el lugar ni el collider.

## Compilación (offline)
Desde los rsp actuales de Library/Bee, con los archivos parcheados: **Runtime, Editor y Tests EditMode compilan con 0 errores**. Runtime se compiló fresco y Editor y Tests van contra ese dll. El script de capturas compila.

## Chequeo y capturas (después del Build; uno por arreglo)
`Logs/tanda/arte-mapa4b/capturas.RunCommand.cs` (Unity_RunCommand, en edición) registra:
- (1) «piedra de la puerta: no está (OK)»;
- (2) «vértices delante de la luna: 0».

Saca 2 capturas en `Docs/Capturas/arte_mapa4b/`: `espejo_frente.png` y `muro_234_sin_piedra.png`. En Play alcanza con el chequeo de la planta baja del smoke.

## ⚠ Choque con altura5 (no instalada)
`Logs/tanda/altura5/MapTutorial.cs` es una copia entera hecha antes de que se commiteara arte-mapa3 (c9ec6c23): todavía trae el contrapeso (`WeightAngle`, `DoorLatch_Weight`) y la piedra.
- Si se instala tal cual, vuelve el contrapeso y el smoke de la planta baja falla.
- Hay que rearmarla sobre HEAD + arte-mapa4b.
- Después, `arte-mapa4/baranda_mapbuilder.patch` (dos líneas `Rails(null, …)`) hay que volver a chequearlo sobre esa copia nueva.

## Commit (propuesto)
```
Torre: sin la piedra de la puerta y espejo sin los brillos modelados que tapaban el reflejo

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
Pathspec: `Assets/_Project/Editor/Map/MapTutorial.cs Assets/_Project/Editor/Map/WhaMirror.cs Assets/_Project/Editor/HarnessPlaySmoke.cs Assets/_Project/Editor/HarnessSpellTest.cs Assets/_Project/Editor/HarnessTutorials.cs Assets/_Project/Scripts/World/InteractHint.cs Assets/_Project/Scripts/World/InteractHintRules.cs Assets/_Project/Tests/EditMode/InteractHintRulesTests.cs Docs/Capturas/arte_mapa4b/` (y la escena del Build).

CHANGELOG: «Torre: se saca la piedra de la puerta (la puerta se abre con el viento o salteando) y el espejo ya no tiene los brillos modelados delante del reflejo (arte-mapa4b).»
