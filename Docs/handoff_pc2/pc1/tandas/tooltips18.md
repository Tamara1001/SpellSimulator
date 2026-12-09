# Tanda tooltips18 — ninguna pista de «Agarrar» mientras se dibuja

Origen: la prueba de Tamara. Mientras dibuja sigue saliendo «AGARRAR», aun con tooltips14 y apuntado17.
Base: origin/pc2 **4853a7fa** (ya trae tooltips13 y tooltips14).

## Por dónde se escapaba (tres caminos)

1. **VR, la pista junto a lo apuntado:** tooltips14 dejó a VR afuera a propósito, porque en el visor la otra mano agarra la hoja con el rayo.
   Pero el rayo pasa a la mano que apretó el gatillo o el Agarre por última vez (`PlayerInteractor.Vr`, `rayRight`).
   - Al dibujar a distancia con el Agarre (agarre17) o con el gatillo, el rayo sale de la mano de la pluma y apunta al lienzo.
   - Como el lienzo es agarrable, salía el gatillo con «Agarrar».
2. **VR, la tarjeta de la mano principal:** `ControlHintMath.BuildRows` siempre agregaba el renglón «[gatillo] Agarrar» en la mano principal,
   aunque llevara la herramienta. Con la pluma en la mano, el gatillo la sostiene (agarre17) o dibuja (antes): nunca agarra otra cosa. Ese
   renglón queda en la tarjeta hasta usar el agarre dos veces, así que se ve todo el rato mientras se dibuja.
   - Es lo más probable para el «AGARRAR» de Tamara en el Quest: está pegado a la mano que dibuja.
3. **PC, dibujando sobre algo agarrable que no es un lienzo:** un sello en una caja o en una pesa (`Inscribable`). tooltips14 solo sacaba
   «Agarrar» sobre lienzos, así que con la caja apuntada salía «E: Agarrar» en pleno trazo.

## Arreglo

- **`HoverHintMath`:** dos datos nuevos en el contexto.
  - `Stroking`: hay un trazo en curso. Saca «Agarrar» siempre, en PC y en VR, apunte lo que apunte.
  - `AimFromToolHand`: apunta la mano de la herramienta. En PC siempre (la mira); en VR, si el rayo sale de la mano que la lleva.
  - La regla del lienzo pasa a ser: herramienta + lienzo + apunta la mano de la herramienta → sin «Agarrar». Vale en PC y en VR. Con el
    rayo de la mano libre en VR sigue saliendo, porque agarrar la hoja con esa mano tiene sentido.
- **`PlayerInteractor.Hints.cs` (`HintContext`):**
  - `Stroking = wasUsingTool || ToolUseTracker.Active`. Cubre el clic en PC; el gatillo, o el Agarre con la pluma sostenida por el gatillo
    (agarre17), en VR; y el trazo por contacto de la punta.
  - `AimFromToolHand = !IsVR || rayRight == vrMainRight`.
- **`ToolUseTracker` (nuevo):** sabe qué herramienta está dibujando, borrando o limpiando, con el evento que ya existía
  `PhysicalTool.UseChanged`. No toca `PhysicalTool`, que lo cambia agarre17.
- **`ControlHintMath`:** el renglón «Agarrar» de la mano principal sale solo si esa mano no tiene herramienta.
- **Tests:** `HoverHintMathTests` (+2: rayo de la mano de la pluma, trazo en curso) y `ControlHintMathTests` (la mano con herramienta ya
  no lista Agarrar).

Sin allocations por frame: un struct, un campo estático y dos comparaciones. No toca `MainMenu*`, `GraphicsQuality*`,
`PlayerInputReader` ni los textos de controles.

## Archivos

| Archivo | Fuente |
|---|---|
| `Assets/_Project/Scripts/Player/ToolUseTracker.cs` (nuevo, sin `.meta`: lo crea Unity) | `tooltips18/src/ToolUseTracker.cs` |
| `Assets/_Project/Scripts/Player/HoverHintMath.cs` | `tooltips18/parche_hovermath.txt` (3 pares) |
| `Assets/_Project/Scripts/Player/PlayerInteractor.Hints.cs` | `tooltips18/parche_hints.txt` (1 par) |
| `Assets/_Project/Scripts/Player/ControlHintMath.cs` | `tooltips18/parche_controlhint.txt` (1 par) |
| `Assets/_Project/Tests/EditMode/HoverHintMathTests.cs` | `tooltips18/parche_hovertests.txt` (2 pares) |
| `Assets/_Project/Tests/EditMode/ControlHintMathTests.cs` | `tooltips18/parche_controltests.txt` (1 par) |

- **Compilación offline:** `git fetch` y `node Logs/tanda/tooltips18/compilar_tooltips18.mjs <scratch>`. Contra origin/pc2 4853a7fa da Runtime, Editor y
  Tests.EditMode OK. Con `--agarre17` (los `.cs` de `agarre17/archivos` encima) también OK: conviven en cualquier orden. No comparten
  archivos con agarre17 ni con apuntado17.
- **Build:** no hace falta.

## Mensaje de commit

```
Pistas: ningún «Agarrar» mientras se dibuja, en PC y VR

Se escapaba por tres lados: en VR la pista junto a lo apuntado (al dibujar a distancia el rayo pasa a la mano de la pluma y
tooltips14 no filtraba VR), el renglón «[gatillo] Agarrar» de la tarjeta de la mano principal aunque llevara la herramienta, y en
PC al dibujar un sello sobre algo agarrable que no es un lienzo. Ahora no sale con un trazo en curso (ToolUseTracker + el botón de
usar) ni con la herramienta apuntando a un lienzo desde su mano; con el rayo de la mano libre en VR la hoja se sigue agarrando.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## PC1: chequeo y pruebas a mano

- **Tests EditMode:** `HoverHintMathTests` (8) y `ControlHintMathTests` en verde.
- **Quest, a mano:**
  1. Con la pluma en la mano, la tarjeta de esa mano no muestra «Agarrar» (sí «Dibujar» mientras no se aprendió).
  2. Dibujar a distancia con el Agarre sobre una hoja, y después apoyando la punta: ninguna pista de agarrar junto a la hoja.
  3. Con la pluma en una mano, apuntar la hoja con el rayo de la otra (apretando su gatillo una vez para pasarle el rayo): ahí sí sale
     el gatillo con «Agarrar».
- **PC, a mano:** con la pluma, dibujar un sello sobre una caja manteniendo el clic: no sale «E: Agarrar». Soltar el clic y quedarse
  mirando la caja: vuelve «E: Agarrar».
- **Capturas:** no hacen falta. Si se quiere evidencia, una captura del visor con la pluma en la mano y la tarjeta de esa mano.

## Para agarre17 (no lo toqué)

Con agarre17, el renglón «[gatillo] Dibujar» de la tarjeta (`ControlHintMath.RowDraw`) queda con el ícono equivocado cuando la pluma
la sostiene el gatillo: se dibuja con la punta o con el Agarre. Habría que mostrar `vr_grip` en ese caso. Necesita un dato más en
`SheetContext` (herramienta sostenida por el gatillo), que es de agarre17.
