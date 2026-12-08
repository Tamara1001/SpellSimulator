# Tanda «info6»: modo manos de manos4 en «Controles y ayuda» y en GAME_DESIGN · **no necesita Build**

vr-manos pasó los textos el 2026-12-07. Va **después de info5 y de manos4**: el parche está hecho sobre el árbol de hoy con info5 aplicado.

## Qué cambia

- **`GrimoireTexts.cs`:** en la sección «Realidad virtual» de Controles y ayuda, debajo de las filas de los mandos, se suma un bloque «Con las manos».
  - Línea de ayuda: «la muñeca es A/X; el dorso de la mano, B».
  - Filas: cerrar la mano, muñeca izquierda (deshace), muñeca derecha (recarga; mantener: cambia la tinta), dorso de la mano derecha (herramienta siguiente; mantener: arroja), palmas (grimorio), marco (lienzo de frente) y palma izquierda (barra y botones; + pellizco: menú).
  - Sale en la pestaña VR del menú, porque `MainMenu.Settings` muestra `Controls[1].RightBody`. No hace falta tocar ese archivo, que es de grimorio-rework.
- **`Docs/GAME_DESIGN.md`:** el párrafo «Manos sin mandos» suma «Gestos de tocar (manos4)» con la misma regla.
- El cartel de manos (`VrControlsPanel`) ya lo tiene vr-manos.

## Archivos

- `git apply Tools/pendiente/info6/info6.patch`, después de `info5.patch`. El `--check` da OK sobre hoy + info5.
- El Runtime compila fuera de Unity con info5 + info6.

## Chequeos

1. Menú (Esc) → **Controles y ayuda** → pestaña **VR**: el bloque «Con las manos» se ve después de «Y / Menú», con el mismo sangrado, y la página tiene scroll si no entra.
2. Captura: `Docs/Capturas/informacion/controles_vr_manos4.png`.

## Pathspec

`Assets/_Project/Scripts/Learning/GrimoireTexts.cs Docs/GAME_DESIGN.md Docs/Capturas/informacion/controles_vr_manos4.png`

Si entra en el mismo commit que info5, unir los mensajes.

## Mensaje

```
Información: gestos del modo manos en «Controles y ayuda» y en GAME_DESIGN (manos4)

Tocar con el índice de la otra mano: muñeca izquierda deshace, muñeca derecha recarga (mantener:
cambia la tinta), dorso de la mano derecha pasa de herramienta (mantener: arroja); palmas = grimorio;
marco con los dedos = lienzo de frente. Regla: muñeca = A/X, dorso = B. Solo textos.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
