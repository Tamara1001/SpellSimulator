# Tanda «info7»: pellizco, «lo que flota» y sacudir la mano (manos6, manos7 y manos8) en «Controles y ayuda» y en GAME_DESIGN · **no necesita Build**

Los textos los pasó el coordinador el 2026-12-08, de parte de vr-manos. Esta tanda va **junto con manos6, manos7 y manos8**. info5 e info6 ya están en pc2, y el parche está regenerado sobre el HEAD de hoy.

## Qué cambia

- **`GrimoireTexts.cs`:** en Controles y ayuda → «Realidad virtual» → «Con las manos», debajo de «Cerrar la mano», se suman tres filas:
  - «Pellizco»: «lápiz, pluma o pincel (también del cinturón)»;
  - «Lo que flota»: «empujalo con la palma: lo lanza; tirá: lo trae»;
  - «Sacudir la mano»: «abierta sobre la hoja: borra el trazo más cercano; lejos: limpia la tinta del dedo» (manos8, G9). Es más larga y ocupa 2 renglones; en el chequeo hay que ver que corte bien.

  Todas usan el mismo sangrado (44 %).
- **`Docs/GAME_DESIGN.md`**, párrafo «Manos sin mandos»:
  - «El pellizco ya no agarra» pasa a «…salvo las herramientas de dibujo: los lápices, plumas y pinceles también se agarran con un pellizco, y en el cinturón vale el pellizco (manos6)»;
  - «Las plumas se agarran (cerrando la mano o con un pellizco)…»;
  - frase nueva de manos8: «Sacudir la mano abierta sobre la hoja borra el trazo más cercano; lejos de la hoja, limpia la tinta del dedo. Deshacer sigue en el dorso de la muñeca izquierda»;
  - frase nueva: «Lo que flota (un ave soltada, algo levitado) se empuja con la palma abierta para lanzarlo, o se tira hacia uno para traerlo (manos7)».
- El cartel de manos (`VrControlsPanel`) ya lo tiene manos7.

## Archivos

`git apply Tools/pendiente/info7/info7.patch`. El `--check` da OK sobre el HEAD de hoy.

Compilé fuera de Unity con `node Tools/pendiente/info-t3fix/compilar_t3fix.mjs <scratch> Tools/pendiente/info7/info7.patch`: Runtime, Editor y Tests dan OK.

## Chequeo (uno solo)

Menú (Esc) → **Controles y ayuda** → pestaña **VR**: «Pellizco», «Lo que flota» y «Sacudir la mano» se ven debajo de «Cerrar la mano», y «Sacudir la mano» corta bien en 2 renglones.

Captura: `Docs/Capturas/informacion/controles_vr_manos7.png`.

## Pathspec

`Assets/_Project/Scripts/Learning/GrimoireTexts.cs Docs/GAME_DESIGN.md Docs/Capturas/informacion/controles_vr_manos7.png`

## Mensaje

```
Información: pellizco, «lo que flota» y sacudir la mano en los controles de manos (manos6, manos7, manos8)

Con las manos, las herramientas de dibujo también se agarran con un pellizco (también del cinturón);
lo que flota se empuja con la palma abierta para lanzarlo o se tira hacia uno para traerlo; sacudir la
mano abierta sobre la hoja borra el trazo más cercano y lejos limpia el dedo. Filas nuevas en «Controles y
ayuda» y GAME_DESIGN. Solo textos.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
