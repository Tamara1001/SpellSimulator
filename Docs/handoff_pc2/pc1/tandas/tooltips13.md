# Tanda tooltips13 — las pistas de lo apuntado salen solo cuando el jugador se frena

Origen: `Docs/handoff_pc1/REPARTO_PRUEBA_2026-12-08.md`, punto 8 de la PC2: «Tooltips (hud-ui): salen demasiado».

## Qué cambia

Las pistas de lo apuntado salen en dos lugares:
- **PC:** junto a la mira («E: Agarrar», «Tab: Vista completa», «R: Recargar tinta», la ayuda de una perilla…).
- **VR:** el cartel junto al objeto apuntado.

Las dos salían apenas el rayo tocaba algo. Ahora salen solo si el jugador mira lo mismo **0,9 s** con la mira casi quieta (menos de
**35°/s**; el margen alcanza para el temblor de la mano en VR). Recorrer el mundo con la vista ya no las hace saltar. Mientras tanto, la mira de PC
igual se pone «selected» enseguida, así que sigue avisando que lo apuntado se puede usar.

- **Ya visibles:** siguen mientras se mire lo mismo, aunque la mira se mueva (por ejemplo, al recorrer un lienzo grande).
- **Si cambia lo mirado:** se ocultan y vuelve a contar el tiempo.
- **Parpadeo del rayo:** si el rayo deja de tocar el objeto menos de 0,15 s, no se reinicia la espera.
- **Usando algo:** si el jugador ya está girando una perilla o un deslizador, la ayuda sale enseguida.
- **Lo mirado** se reconoce por su collider.

La regla está en una clase pura, `HintDwellMath`, con su test EditMode. `PlayerInteractor` expone `ShownHoverHints`, las pistas ya filtradas.
Las dos HUD (`HudController` en PC, `VrWorldHud` en VR) leen ese valor en lugar de `HoverHints`. `HoverHints` sigue como estaba.
No genera basura por frame: es un struct y una cuenta por frame.

No toqué `MainMenu*`, `GraphicsQuality*`, `PlayerInputReader`, los textos de controles ni las pistas de controles de abajo (`ControlHintTracker`).

## Archivos

| Archivo | Qué | Fuente |
|---|---|---|
| `Assets/_Project/Scripts/Player/HintDwellMath.cs` (nuevo) | Regla de «se frenó» (`HintDwellState`, `Step`, constantes). | `tooltips13/src/HintDwellMath.cs` |
| `Assets/_Project/Tests/EditMode/HintDwellMathTests.cs` (nuevo) | 5 tests: sale después de un rato, barrer no las muestra, siguen y se ocultan al cambiar, parpadeo, perilla. | `tooltips13/src/HintDwellMathTests.cs` |
| `Assets/_Project/Scripts/Player/PlayerInteractor.Hints.cs` | `ShownHoverHints`, `UpdateShownHints` (giro de la mira por frame) y reinicio en `ClearHover`. | `tooltips13/parche_hints.txt` (4 pares) |
| `Assets/_Project/Scripts/UI/HudController.cs` | `UpdateHover` lee `ShownHoverHints`. | `tooltips13/parche_hud.txt` (1 par) |
| `Assets/_Project/Scripts/Player/VrWorldHud.cs` | `UpdateHint` lee `ShownHoverHints`. | `tooltips13/parche_vrhud.txt` (1 par) |

Los dos `.cs` nuevos se copian **sin `.meta`**: Unity los crea al importar. Los pares van en formato `rep('''viejo''', '''nuevo''')`.

- **Compilación offline contra origin/pc2 (e55afe19):** `node Logs/tanda/tooltips13/compilar_tooltips13.mjs <scratch>` da Runtime, Editor y
  Tests.EditMode OK. El compilador toma la versión commiteada de cualquier `.cs` modificado en el disco e ignora los no versionados.
- **Orden:** no depende de otras tandas. Si alguien toca antes `UpdateHover` o `UpdateHint`, rehacer ese par.
- **Build:** no hace falta (es código; no cambia la escena).

## Mensaje de commit

```
HUD: las pistas de lo apuntado salen solo cuando el jugador se frena

Las pistas junto a la mira (PC) y junto al objeto (VR) salían apenas el rayo tocaba algo y molestaban al recorrer el mundo
(prueba del 8/12). Ahora salen después de mirar lo mismo 0,9 s con la mira casi quieta, siguen mientras se mire lo mismo y se
ocultan al cambiar de objeto; girando una perilla salen enseguida. La regla es HintDwellMath (lógica pura, con tests EditMode);
PlayerInteractor expone ShownHoverHints y las dos HUD lo leen.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## PC1: chequeo y pruebas a mano

- **Tests EditMode:** `HintDwellMathTests` (5) en verde. El resto no cambia; ningún chequeo del smoke depende del momento en que salen las pistas.
- **PC, en Play, a mano:**
  - Recorrer la pradera girando la vista sobre cajas, libros y puertas: no tienen que saltar pistas, y la mira igual cambia a «selected».
  - Apuntar una caja y quedarse quieto: a un segundo, más o menos, sale «E: Agarrar».
  - Mover un poco la mira sobre la misma caja: sigue. Pasar a otra cosa: se oculta.
  - Agarrar una perilla del laboratorio: la ayuda sale enseguida.
- **Quest, a mano:** lo mismo con el rayo del mando. Apuntar un objeto con la mano normal (con su temblor) tiene que mostrar la pista a
  aproximadamente 1 s. Si no sale nunca, el umbral de 35°/s quedó corto para el temblor: subirlo en `HintDwellMath.CalmDegreesPerSecond`.
- **Capturas:** no hacen falta. Lo que cambia es cuándo salen las pistas, no cómo se ven, y una captura fija no lo muestra. Si la PC1 quiere una
  prueba, que grabe 5 s en PC barriendo la vista y después quieto sobre una caja (`Docs/Capturas/hud/tooltips13_*.mp4`).
- **Si Tamara las quiere más o menos rápidas:** el único número a tocar es `HintDwellMath.DwellSeconds`.
