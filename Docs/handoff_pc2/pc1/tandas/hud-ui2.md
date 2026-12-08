# Tanda: hud-ui2 (bugs A y B de la build + chuleta de controles aprobada)

Sesión hud-ui (PC2), 2026-12-07. No toca escenas, prefabs ni assets: todo se crea solo en runtime. Sin Build.

## Qué arregla

- **B. Hotbar con nombres de Unity en inglés.** Los objetos guardados en la barra están desactivados (`SetActive(false)` en
  `PlayerInteractor.Grab.cs:254`) y `GetComponentInParent<IHudInfo>()` saltea los inactivos, así que caía a `PrettyName(item.name)`.
  Con `(true)` todos los slots usan el nombre en español (el seleccionado ya andaba porque está activo).
  En PC: `HudController` (este parche). En VR (muñeca y cinturón): se lo pedí a **vr-manos**, que está moviendo esa UI a la palma
  (`VrWristHotbar.cs:202/256`, `VrInventoryBelt.cs:276`). Lo suyo va en manos2, **después** de esta tanda.
- **A. UI de VR «anclada a un panel frente a la cara».** Mockup: `Docs/Capturas/hud/R6_vr_ui_anclada.svg`.
  - **Pista junto a lo apuntado:** en la punta del rayo, un poco hacia los ojos, «[ícono del agarre] Agarrar» con el ícono del botón del
    mando (`vr_grip`, `vr_trigger`, `vr_b`…); crece con la distancia para verse siempre igual. Con las manos rastreadas, solo la acción.
  - **Cartel de cada mano**, al costado de afuera del mando y un poco abajo (el aviso de botón sale arriba): la mano principal dice
    la herramienta (nombre, tinta con su clase, tamaño de la goma); la otra, lo que sostiene. Se ve solo con la mano a la vista (38°);
    mientras dibujás, el de la herramienta se aclara.
  - El panel de la cara deja de dibujar la pista del centro y el panel de contexto (quedan avisos y vida).
- **Chuleta de controles (plan aprobado, `Docs/CONTROLES_ARRANQUE_PLAN.md`, con las decisiones anotadas).** Los renglones pendientes
  de cada mano van debajo de su cartel («[Gatillo] Dibujar», «[X] Deshacer el último trazo»…); solo lo que sirve ahora; cada uno se
  apaga tras **2 usos con éxito**, guardado en `PlayerPrefs` por dispositivo. En **PC** se apagan `Clic`, `Clic der.` y `Rueda` del
  panel de contexto; `R`, `V`, `Q`, `Tab` y las de la mira se quedan. **Ajustes > Juego > «Ayudas de controles: Volver a mostrar»**
  las pone en cero.

## Compila fuera de Unity

`node Logs/tanda/hud-ui2/compilar_hud2.mjs <scratch>` → **Runtime, Editor y Tests.EditMode OK**, script de chequeo OK (última corrida
sobre el árbol del 2026-12-07 a la noche; antes el Editor fallaba por el refactor del grimorio de otra sesión, ya resuelto).
La lógica pura además la corrí con dotnet: OK. `PlayerAction` trae también `InkCycle` y `Jump` (para manos3; sin uso todavía).
Después de manos2 y manos3 va **hud-ui3** (`Logs/tanda/hud-ui3.md`): la chuleta y los íconos con los controles VR nuevos.

## Archivos (origen → destino)

Nuevos (sin `.meta`: Unity los crea; van en el commit):
- `Logs/tanda/hud-ui2/src/ControlHintMath.cs` → `Assets/_Project/Scripts/Player/ControlHintMath.cs` (lógica pura: umbral, filas por mano, pistas de PC)
- `…/src/ControlHintProgress.cs` → `Assets/_Project/Scripts/Player/ControlHintProgress.cs` (contadores + PlayerPrefs + `Changed`)
- `…/src/ControlHintTracker.cs` → `Assets/_Project/Scripts/Player/ControlHintTracker.cs` (cuenta dibujar, agarrar, grimorio, rueda de PC)
- `…/src/VrWorldHudMath.cs` → `Assets/_Project/Scripts/Player/VrWorldHudMath.cs` (lógica pura: íconos, textos, escala)
- `…/src/VrWorldLabel.cs` → `Assets/_Project/Scripts/Player/VrWorldLabel.cs` (cartel TMP + placa)
- `…/src/VrWorldHud.cs` → `Assets/_Project/Scripts/Player/VrWorldHud.cs` (pista y carteles de mano; se crea solo con `RuntimeInitializeOnLoadMethod`)
- `…/src/ControlHintMathTests.cs` → `Assets/_Project/Tests/EditMode/ControlHintMathTests.cs`
- `…/src/VrWorldHudMathTests.cs` → `Assets/_Project/Tests/EditMode/VrWorldHudMathTests.cs`

Reemplazos enteros de archivos míos (ya commiteados en e4eca84a, nadie más los toca):
- `…/src/ActionFeedbackMath.cs` → `Assets/_Project/Scripts/Player/ActionFeedbackMath.cs` (enum + `Draw`, `Grab`)
- `…/src/ActionFeedback.cs` → `Assets/_Project/Scripts/Player/ActionFeedback.cs` (`Done` cuenta para la chuleta, también en PC)

Parches (pares `rep`, se aplican sobre el archivo **tal como esté**; `compilar_hud2.mjs` ya los aplica a copias):
- `parche_hints.txt` → `Assets/_Project/Scripts/Player/PlayerInteractor.Hints.cs` (+1 propiedad `HoverPoint`)
- `parche_hud.txt` → `Assets/_Project/Scripts/UI/HudController.cs` (bug B ×3, VR esconde pista y contexto, filtro de pistas de PC, suscripción)
- `parche_menu.txt` → `Assets/_Project/Scripts/UI/MainMenu.Settings.cs` (fila «Ayudas de controles»)
Dueñas: `HudController` y el menú son de vr-menu-ui (cambios chicos y aislados; avisale si hace falta). `HudController.cs` y
`PlayerInteractor.Hints.cs` no tenían cambios sin commitear al armar la tanda. **`MainMenu.Settings.cs` está sin trackear** (archivo nuevo
de otra sesión, el menú partido en parciales): `parche_menu.txt` se aplica **después** de que su dueña lo commitee, o entra en su commit.
Si se quiere esta tanda sin esperar, se puede saltear ese parche: lo único que se pierde es el botón «Volver a mostrar».

## Chequeos

- **EditMode:** filtros `ControlHintMathTests` (6), `VrWorldHudMathTests` (6) y `ActionFeedbackMathTests` (6, ya existía: recorre el enum
  con las 2 acciones nuevas) + la corrida completa.
- **Play (PC):** `Logs/tanda/hud-ui2/HudChuleta.RunCommand.cs` como `Code` de `Unity_RunCommand` (Title «HUD chuleta»), en modo Libre sin
  menú, idealmente con la pluma equipada y algo más en la barra. Log `[HudChuleta] … listo`:
  `tracker=True`, `contador=OK`, `etiquetasDeLaBarra=[…]` **todas en español**, `pistasDespues` sin `Clic`. Deja las ayudas en cero.
- **Smoke:** la corrida normal, sin chequeo nuevo (`HudChuleta` cubre lo de esta tanda; en PC `VrWorldHud` no dibuja nada).
- **Quest (lo que importa):** apuntar a una caja → «[agarre] Agarrar» junto a la caja; agarrar la pluma → cartel «Pincel / Tinta N %»
  al costado de la mano, con «[Gatillo] Dibujar»; dibujar 2 veces → ese renglón se va; mirar la mano izquierda → «[Y] Grimorio…»;
  Ajustes > «Volver a mostrar» → vuelven. Con manos2: abrir la barra de la muñeca → el cartel izquierdo desaparece.

## Con vr-manos (resuelto, en su tanda manos2, que va DESPUÉS de esta)

vr-manos compiló árbol + hud-ui2 + manos2: Runtime y Tests OK.
1. Bug B en VR: `GetComponentInParent<IHudInfo>(true)` en las 2 líneas de `VrWristHotbar`. En `VrInventoryBelt` quedó como par `rep`
   (`Tools/pendiente/manos2/parche_belt.txt`) porque vr-cinturon tiene cambios sin commitear ahí.
2. `VrWristHotbar.Init` asigna `VrWorldHud.WristOpen`: con la barra de la muñeca abierta, el cartel izquierdo se esconde (caía debajo del
   borde izquierdo de la barra). La mano derecha no tiene UI de vr-manos.

## Línea para `Docs/CHANGELOG.md` (no la agregué para no pisar hunks ajenos)

«**VR: UI pegada a lo que describe + chuleta de controles.** La pista de lo apuntado sale junto al objeto con el ícono del botón; la
herramienta y lo que sostiene cada mano, en un cartel al costado del mando, con los botones que todavía no usaste (se apagan tras 2
usos). PC: las pistas de Clic / Clic der. / Rueda se apagan igual; «Volver a mostrar» en Ajustes. Barra: todos los slots con el
nombre en español (los guardados caían al nombre de Unity). `VrWorldHud`, `ControlHintProgress`, `ControlHintTracker` (+ tests).»

## Commit

Pathspec: los 8 archivos nuevos y sus `.meta`, `ActionFeedbackMath.cs`, `ActionFeedback.cs`, mis hunks de `PlayerInteractor.Hints.cs`,
`HudController.cs` y `MainMenu.Settings.cs`, más `Docs/CONTROLES_ARRANQUE_PLAN.md` y `Docs/Capturas/hud/R6_vr_ui_anclada.svg`
(si la tanda 3 todavía no llevó `Docs/CONTROLES_ARRANQUE_PLAN.md` y `Docs/Capturas/hud/`, van acá).

```
VR: pista junto a lo apuntado y cartel de herramienta en la mano, chuleta de controles que se apaga sola; hotbar en español

La pista sale en la punta del rayo con el ícono del botón; el cartel de cada mano dice la herramienta (tinta, tamaño) y los botones que
faltan aprender (2 usos los apagan, por dispositivo; en PC, Clic, Clic der. y Rueda). «Volver a mostrar» en Ajustes. Los slots
guardados mostraban el nombre de Unity: GetComponentInParent salteaba los inactivos.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
