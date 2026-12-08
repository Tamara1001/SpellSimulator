# Tanda: menu-estetica (plan estético del menú, puntos 5 a 8) — PC2, 2026-12-08

Pedido del coordinador, aprobado por Tamara: logo más chico con pulso y parallax, motas y volumen URP solo para el menú, transición de
tinta al jugar y sonidos de la interfaz. El archivo `MENU_plan_estetico.md` no está en el repo ni en las notas: seguí las cuatro líneas de
`Docs/handoff_pc2/MENU.md` §3.

## ⚠ Antes de pushear
El commit local **1ae6e5d4** («PC: la mira de Lucio pasa al HUD…», de otra sesión) incluyó mis cambios de `MainMenu.cs`: llama a
`BindFx`, `ShowFx`, `TickFx`, `PlaceWorldMotes`, `ReleaseFx`, `BackSound`, `HoverSound` e `InkCovering`. Esas funciones están en archivos
nuevos de esta tanda. **HEAD solo no compila hasta que se commitee esta tanda.** `MainMenu.cs` ya no va en el pathspec porque está commiteado.

## Qué hace
| Punto | Qué se ve | Dónde |
|---|---|---|
| 5. Logo | Más chico (860×671 → 620×484 px del panel). Late suave (±1,8 %, cada 3,2 s). En PC sigue al mouse con parallax: el logo hasta 16 px y las motas de la interfaz 7 px. **En VR no hay parallax** y el pulso va a 30 Hz, al ritmo del círculo, para no repintar el panel de más. | `MainMenu.Logo.cs` (`TickLogoFx`), regla `.mm--fx .mm-logo-art` en `MainMenu.uss` |
| 6. Motas | Chispas doradas y violetas en el mundo, delante de la cámara, solo con el menú en pantalla. Son un ParticleSystem con el arte `Resources/VFX/LightOrb` y se prenden y apagan solas según el estado del menú. PC: 70 motas de 5 a 12 cm en una esfera de 4,5 m. Quest: 36 motas de 1 a 3 cm en una esfera de 1,4 m alrededor de la cabeza. | `MainMenu.Fx.cs` |
| 6. Volumen | **Solo PC.** Volumen global con prioridad 50 y fundido de 0,6 s. Vinieta violeta (0,34), color cálido (saturación +8, contraste +6) y desenfoque gaussiano del fondo lejano (40 a 140 m): la torre de la órbita, a 34 m, queda nítida. Se apaga solo al jugar y en Información. **En Quest no se crea.** | `MainMenu.Fx.cs` |
| 7. Tinta | Al elegir jugar (Sandbox con el tutorial ya elegido, «Hacer el tutorial» o «Saltear»), las manchas crecen desde la columna y tapan la pantalla en 0,42 s. Recién ahí se entra al juego, y la tinta se retira en 0,55 s mientras el menú se funde. Mientras tapa no se puede apuntar ni apretar otro botón: la mancha toma el puntero (mouse y VR) y las teclas se ignoran. **`EnterSandbox()` y `ChooseTutorial()` siguen siendo inmediatos** para el harness, la red y Esc en la pausa. En VR la tinta tapa el panel. | `InkWipe.cs` (Painter2D, sin texturas), `MenuFxMath.cs`, `MainMenu.Fx.cs`, `MainMenu.Tutorial.cs` |
| 8. Sonidos | Kenney Interface, por `AudioDirector`, en 2D. Pasar por un botón con mouse, puntero VR o flechas: `ui_hover` (tick). Apretar: `ui_select`. Confirmar jugar: `ui_confirm`. Volver de créditos, multijugador, ajustes, ayuda o la pregunta del tutorial: `ui_back`. Recién abierto el menú no suena nada, y Sandbox no suena dos veces. Si la biblioteca no tiene los cues nuevos, usa `ui_select`. | `MainMenu.Fx.cs`, `Editor/AudioSetup.cs` (+2 cues) |

`MainMenu.FxEnabled = false` apaga todo junto y devuelve el logo grande: sirve para las capturas de antes y después en la misma sesión de Play.

**Costo en Quest (estimado, no medido):**
- Motas: 36 billboards aditivos chicos en un solo draw call, sin sombras. Menos de 0,1 ms de GPU y una simulación de CPU despreciable. Solo existen con el menú abierto.
- Volumen: no va. El post-proceso está apagado en Quest (`GraphicsQualityApplier`) y una pasada a pantalla completa por ojo costaría 1 a 2 ms.
- Pulso del logo: repinta el panel a 30 Hz, igual que el círculo que ya giraba. Tinta: repinta solo durante el segundo de la transición.

## Archivos (pathspec)
```
Assets/_Project/Scripts/UI/MainMenu.Fx.cs Assets/_Project/Scripts/UI/MainMenu.Fx.cs.meta
Assets/_Project/Scripts/UI/MenuFxMath.cs Assets/_Project/Scripts/UI/MenuFxMath.cs.meta
Assets/_Project/Scripts/UI/InkWipe.cs Assets/_Project/Scripts/UI/InkWipe.cs.meta
Assets/_Project/Tests/EditMode/MenuFxMathTests.cs Assets/_Project/Tests/EditMode/MenuFxMathTests.cs.meta
Assets/_Project/Scripts/UI/MainMenu.Logo.cs Assets/_Project/Scripts/UI/MainMenu.Tutorial.cs Assets/_Project/Scripts/UI/MainMenu.Net.cs
Assets/_Project/Scripts/UI/MainMenu.Settings.cs Assets/_Project/UI/MainMenu.uss
Assets/_Project/Editor/AudioSetup.cs Assets/_Project/Editor/HarnessPlaySmoke.cs Assets/_Project/Data/AudioLibrary.asset
Docs/Capturas/menu_estetica_antes_pc.png Docs/Capturas/menu_estetica_despues_pc.png Docs/Capturas/menu_estetica_tinta_pc.png
```
- Los `.meta` de los 4 archivos nuevos los crea Unity al importar.
- `AudioLibrary.asset` cambia al correr `AudioSetup.BuildLibrary()`. Ese paso no toca la escena.
- `MainMenu.Settings.cs` y `MainMenu.Net.cs` solo suman una línea `BackSound();` en `CloseSettings`, `CloseHelp` y `CloseNet`.
- En `HarnessPlaySmoke.cs` mi hunk es solo `CheckMenuAesthetics`: la llamada y la función, 37 líneas. Hoy el diff de ese archivo es solo eso.
- **No hace falta Build del mapa.**

## Pasos en Unity (una vez)
1. Importar y compilar. Offline ya da Runtime OK, Editor OK y Tests.EditMode OK: `node Logs/tanda/compilar_menu_estetica.mjs <scratch>`. Este script suma solo los .cs que el rsp de Bee no conoce.
2. `SpellSimulator.EditorTools.AudioSetup.BuildLibrary();` agrega los cues `ui_hover` y `ui_back` a `Data/AudioLibrary.asset`.
3. EditMode: `MenuFxMathTests`, 10 casos. Pulso, parallax (apagado en VR), seguimiento, avance de la tinta, radio, borde y que la tinta tape toda la pantalla en 16:9, 4:3 y 21:9.
4. Smoke (`HarnessPlaySmoke.Run()`): 4 líneas nuevas, una por punto. No esperan cuadros: corren junto a los chequeos KI-167.
   - `estetica 5: logo mas chico (620 px) con pulso; parallax con el mouse`
   - `estetica 6: motas en el mundo si; volumen del menu peso …` (en PC, peso > 0)
   - `estetica 7: la tinta tapa y bloquea los botones antes de entrar (tapa True, bloquea True, entra al completar True)`
   - `estetica 8: sonidos de la interfaz (cues ui_hover/ui_back si, ultimo ui_back)`. Falla si no se corrió el paso 2.
5. Capturas de PC: con el menú en pantalla en Play, correr esto una sola vez. Toma antes, después y la tinta a mitad de camino; la tinta usa una acción vacía, así que no entra al juego.
```csharp
var m = SpellSimulator.UI.MainMenu.Instance;
double t0 = UnityEditor.EditorApplication.timeSinceStartup; int step = 0;
UnityEditor.EditorApplication.CallbackFunction tick = null;
tick = () => {
    double t = UnityEditor.EditorApplication.timeSinceStartup - t0;
    if (step == 0) { m.FxEnabled = false; step = 1; }
    else if (step == 1 && t > 1.5) { ScreenCapture.CaptureScreenshot("Docs/Capturas/menu_estetica_antes_pc.png"); step = 2; }
    else if (step == 2 && t > 2.0) { m.FxEnabled = true; step = 3; }
    else if (step == 3 && t > 4.0) { ScreenCapture.CaptureScreenshot("Docs/Capturas/menu_estetica_despues_pc.png"); step = 4; }
    else if (step == 4 && t > 4.5) { m.StartInk(() => { }); step = 5; }
    else if (step == 5 && t > 4.78) { ScreenCapture.CaptureScreenshot("Docs/Capturas/menu_estetica_tinta_pc.png"); step = 6; }
    else if (step == 6 && t > 5.6) { UnityEditor.EditorApplication.update -= tick; }
};
UnityEditor.EditorApplication.update += tick;
```
6. **Capturas en VR:** en el Editor sin visor, el menú no pasa al panel de VR: `PlatformDetector.SimulateVrForHarness` llega tarde, porque el menú decide en `Start`. Por eso las capturas de VR van en el visor, en la lista de abajo. El «antes» es el build actual de PC1 y el «después», el build con esta tanda. En el visor se toman con Meta + gatillo.

## Mensaje de commit
```
Menú: logo con pulso y parallax, motas y volumen solo del menú, tinta al jugar y sonidos (plan estético 5-8)

Logo más chico que late suave y sigue al mouse en PC (sin parallax en VR). Motas doradas y violetas en el mundo mientras
el menú está abierto (en Quest menos y más chicas) y un volumen URP solo del menú en PC: vinieta, color cálido y fondo
lejano desenfocado. Al elegir jugar la tinta tapa la pantalla y recién ahí se entra; EnterSandbox sigue inmediato para el
harness. Sonidos Kenney al pasar, apretar, confirmar y volver (cues ui_hover y ui_back). MenuFxMath con tests EditMode y un
chequeo de smoke por punto. FxEnabled apaga todo para comparar.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## Bloque para Docs/CHANGELOG.md
No lo escribí en el CHANGELOG porque tiene hunks sin commitear de otras sesiones. Pegalo arriba de todo:
```
## 2026-12-08 — MENÚ (PC2): plan estético, puntos 5 a 8
- Logo: más chico (620 × 484), late suave y en PC sigue al mouse con parallax (logo 16 px, motas de la interfaz 7 px). En VR sin parallax y a 30 Hz.
- Motas en el mundo mientras el menú está abierto (ParticleSystem con LightOrb; PC 70, Quest 36 más chicas cerca de la cabeza).
- Volumen URP solo del menú en PC (vinieta violeta, color cálido, desenfoque del fondo lejano; fundido 0,6 s). En Quest no se crea.
- Tinta al pasar a jugar (`InkWipe`, Painter2D): tapa en 0,42 s, recién ahí entra, se retira en 0,55 s; bloquea botones mientras tapa.
  `EnterSandbox`/`ChooseTutorial` siguen inmediatos (harness, red, Esc en la pausa).
- Sonidos de la interfaz (Kenney): `ui_hover` (tick), `ui_select`, `ui_confirm`, `ui_back` (cues nuevos en `AudioSetup`).
- `MenuFxMath` + `MenuFxMathTests`; smoke «estetica 5-8». `MainMenu.FxEnabled` apaga todo (capturas antes/después).
- Verificado: <coordinador: compilación, EditMode, smoke, capturas>
```

## Visor (Tamara)
- El logo más chico late despacio y no se mueve con la cabeza (sin parallax).
- Hay chispitas doradas y violetas alrededor mientras el menú está abierto, y desaparecen al jugar. ¿Molestan o se ven bien?
- Al elegir «Hacer el tutorial» o «Saltear», la tinta tapa el panel, después se entra, y no se puede apretar dos veces.
- Suena un tick al pasar el rayo por los botones, un clic al apretar, una confirmación al jugar y un sonido de «volver» al cerrar una hoja.
- Si algo pesa (tirones con el menú abierto), avisar: las motas se pueden apagar solo en Quest.
- Capturas: el menú antes, con el build actual, y después, con el build con esta tanda.
