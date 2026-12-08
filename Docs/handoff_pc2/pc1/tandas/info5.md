# Tanda «info5»: controles VR nuevos (manos3) en «Controles y ayuda» y en GAME_DESIGN · **no necesita Build**

vr-manos avisó el 2026-12-07 que Tamara aprobó los controles VR nuevos de su tanda manos3. Esta tanda solo cambia textos; las asignaciones de botones vienen en manos3. Conviene que entren juntas, o esta después.

## Qué cambia

- **`GrimoireTexts.cs`** (Controles y ayuda → «Realidad virtual»):
  - «A / X»: «A: recarga (mantener: cambia la tinta); X: deshace»;
  - «Stick der.»: «lados: gira/página; abajo: agacharse; arriba: salta»;
  - «Clic stick»: «izq. (mantener): controles; der.: lienzo de frente»;
  - «Y / Menú»: «Y: grimorio (mantener: reinicia); Menú: pausa»;
  - texto del grimorio: en VR lo abre la **Y** (se saca «o Menú»).
- **`Docs/GAME_DESIGN.md`** (la fuente única de controles):
  - **Saltar** en VR: stick derecho arriba (si está agachado, primero se levanta). Ya no es A;
  - **Agacharse:** «arriba: levantarse» (se saca «o A»);
  - **Tamaño de la goma** en VR: ya no se cambia, porque cada herramienta tiene el suyo;
  - **Recargar** en VR: A (toque) carga un cartucho de la tinta activa, o la del tintero fijo que apuntás. Siguen valiendo mojar la punta y tocar la tinta en la muñeca;
  - **Cambiar la tinta activa:** A mantenida 0,6 s (o tocar la tinta en la muñeca);
  - **Manos:** el botón de la muñeca «goma» pasa a «recargar»;
  - **Menú / pausa** en VR: botón Menú (≡) del control izquierdo. Antes era el clic del stick derecho. Con manos, sigue siendo palma izquierda a la cara + pellizco;
  - **Fila nueva:** vista de frente del lienzo apuntado = clic del stick derecho;
  - **Grimorio** en VR: solo Y (toque). Se saca «o botón de menú izquierdo».

## Archivos

- `git apply Tools/pendiente/info5/info5.patch`.
  - Está generado sobre el árbol de hoy, que tiene sin commitear el rework del grimorio en `GAME_DESIGN.md` y en `GrimoireTexts.cs` (fila de Esc): el `--check` da OK.
  - Sobre HEAD, el hunk de `GAME_DESIGN.md` no aplica, porque su contexto toca la fila del menú que cambió grimorio-rework. Si el grimorio todavía no entró, usar `git apply --3way` o aplicarlo después.
- **Actualización (2026-12-08):** sobre el HEAD de hoy, el parche aplica directo, sin `--3way`. Lo probé junto con info6 e info7.
- Solo son strings: no cambia la compilación.

## Chequeos

1. Abrir el menú (Esc) → **Controles y ayuda**, sección «Realidad virtual»: las dos filas nuevas entran en el ancho (44) sin cortarse feo. Captura: `Docs/Capturas/informacion/controles_vr_manos3.png`.
2. Revisar que la fila «Y / Menú» no corte feo, porque es la más larga.
3. Si algo no entra en una línea, avisame el largo y lo acorto.

## Pathspec

`Assets/_Project/Scripts/Learning/GrimoireTexts.cs Docs/GAME_DESIGN.md Docs/Capturas/informacion/controles_vr_manos3.png`

En los dos archivos van solo mis hunks: las filas de VR. Los del rework del grimorio van en su propia tanda.

## Mensaje

```
Información: controles VR nuevos en «Controles y ayuda» y en GAME_DESIGN (manos3)

Saltar = stick derecho arriba; A recarga (cartucho de la tinta activa o el tintero apuntado) y
mantenida cambia la tinta; Menú (≡) = pausa, Y = grimorio, clic del
stick derecho = lienzo de frente; la goma ya no cambia de tamaño en VR; con manos, «recargar» reemplaza a
«goma» en la muñeca. Solo textos; los controles vienen en la tanda manos3.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
