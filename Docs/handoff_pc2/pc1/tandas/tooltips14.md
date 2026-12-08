# Tanda tooltips14 — las pistas según lo que hay en la mano y la acción probable

Origen: pedido de Tamara. Con un lápiz en la mano, apuntando a un lienzo, salía «E: Agarrar», cuando está claro que quiere dibujar.
**Va después de tooltips13** (se aplica sobre `PlayerInteractor.Hints.cs` con tooltips13 ya puesto).

## Casos revisados

| Mano principal / secundaria | Apuntando a | Antes | Ahora | Por qué |
|---|---|---|---|---|
| Pluma, goma, trapo o sello | Lienzo (hoja, caballete, página del grimorio) | E: Agarrar · Tab: Vista completa | Tab: Vista completa (o nada) | Lo probable es dibujar con clic. La vista completa sigue: sirve para dibujar cómodo. |
| Pluma, goma, trapo o sello | Caja, pesa u otra herramienta | E: Agarrar | igual | Agarrar sigue siendo lo probable; dibujar un sello en una caja es menos común. |
| Mano libre | Lienzo | E: Agarrar · Tab | igual | |
| Algo en la mano secundaria (PC, agarrado o arrastrado) | Cualquier cosa | E: Agarrar / E: Abrir / E: Guardar tintero | sin las pistas de E | Esa E suelta lo que se lleva (`HandleInteraction`): ni agarra ni aprieta. |
| Goma, trapo, sello o mano libre | Tintero fijo | Tintero fijo (clase) · R: Recargar tinta | nada | R no hace nada sin la pluma (solo avisa «Equipá una herramienta con tinta»). |
| Pluma | Tintero fijo | Tintero fijo (clase) · R: Recargar tinta · V… | igual | |
| Cualquiera (sin nada en la secundaria) | Tintero portátil | clase · E: Guardar tintero | igual | Se guarda con cualquier mano. |
| Cualquiera | Perilla, deslizador, botón de clic, marcador del mapa | su ayuda | igual | No dependen de la mano. |

**VR:** el caso del lienzo no cambia. En el visor se dibuja tocando con la punta, y la otra mano agarra la hoja con el rayo, así que «Agarrar»
tiene sentido. Los casos del tintero sí aplican en VR. El de la mano secundaria es solo de PC, porque en VR el agarre de cada mano decide.

## Cómo

- **La regla:** `HoverHintMath` es una clase pura con test EditMode. Toma un `HoverHintContext` (struct) que dice si en la mano hay algo que marca
  (`PhysicalTool` o `Stamp`), si lo apuntado es un lienzo, si la E suelta, si en la mano hay herramienta con tinta y si es VR.
  - `FilterMask` saca los bits que no corresponden de la máscara de pistas que ya existía (1 agarrar, 2 vista completa, 4 recargar).
  - `ShowPressHint` y `ShowInkwellHint` cubren lo que se aprieta con E y los tinteros.
- **`PlayerInteractor.Hints.cs`:**
  - Nuevo `aimCanvas`: lo apuntado tiene un `DrawingCanvas` en sus padres. Cuenta también el grimorio y VR, que `viewCanvas` deja afuera.
  - Nuevo `HintContext()`.
  - `ComputeHoverHints` pasa por esa regla.
  - La tabla de textos y el filtro de tooltips13 (salen solo cuando el jugador se frena) siguen igual.
  - Sin allocations por frame: la máscara filtrada indexa la misma tabla cacheada y el contexto es un struct. Agrega un `GetComponentInParent` por frame,
    solo cuando el rayo pega en algo.

## Archivos

| Archivo | Fuente |
|---|---|
| `Assets/_Project/Scripts/Player/HoverHintMath.cs` (nuevo, sin `.meta`: lo crea Unity) | `tooltips14/src/HoverHintMath.cs` |
| `Assets/_Project/Tests/EditMode/HoverHintMathTests.cs` (nuevo, 6 tests) | `tooltips14/src/HoverHintMathTests.cs` |
| `Assets/_Project/Scripts/Player/PlayerInteractor.Hints.cs` | `tooltips14/parche_hints.txt` (5 pares `rep('''viejo''', '''nuevo''')`, sobre tooltips13) |

- **Compilación offline:** `node Logs/tanda/tooltips14/compilar_tooltips14.mjs <scratch>` (origin/pc2 e55afe19 + tooltips13 + tooltips14) da
  Runtime, Editor y Tests.EditMode OK.
- **Build:** no hace falta.
- No toca `MainMenu*`, `GraphicsQuality*`, `PlayerInputReader` ni los textos de controles.

## Mensaje de commit

```
HUD: las pistas de lo apuntado dependen de la mano y de la acción probable

Con la pluma (o goma, trapo, sello) apuntando a un lienzo ya no sale «E: Agarrar»: lo probable es dibujar; queda la vista
completa. Con algo en la mano secundaria (PC) no salen pistas de E, porque esa E suelta. «R: Recargar tinta» en un tintero
fijo solo sale con la pluma en la mano. En VR el lienzo se sigue agarrando con la otra mano. La regla es HoverHintMath
(lógica pura, con tests EditMode).

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## PC1: chequeo y pruebas a mano

- **Tests EditMode:** `HoverHintMathTests` (6) en verde, junto con `HintDwellMathTests` de tooltips13.
- **PC, en Play, a mano** (en cada caso, quedarse quieto un segundo para que salga la pista, por tooltips13):
  1. Con la pluma, apuntar a una hoja o al caballete: solo «Tab: Vista completa», sin «E: Agarrar». Con la mano libre (tecla del slot vacío): vuelve «E: Agarrar».
  2. Con la pluma, apuntar al grimorio abierto: sin «E: Agarrar».
  3. Agarrar una caja (E) y apuntar a una puerta o a otra caja: ninguna pista de E.
  4. Con la goma, apuntar al tintero fijo: nada. Con la pluma: «Tintero fijo (…) · R: Recargar tinta».
- **Quest, a mano:** con la pluma en una mano, el rayo de la otra sobre una hoja sigue mostrando el botón de agarrar. Con la goma, el tintero fijo no muestra pista.
- **Capturas:** no hacen falta. Si la PC1 quiere evidencia: dos capturas del caso 1, `Docs/Capturas/hud/tooltips14_{pluma,mano_libre}_lienzo.png`.
