---
tags: [doc, arte, referencias]
---
# Referencias Witch Hat Atelier: props a modelar

Homenaje a la serie dentro del modo Libre. Los rasgos de cada prop (formas, colores, sellos) salen de imágenes de la serie y de la wiki de fans; las láminas están **redibujadas** por nosotros. `fotos/` guarda capturas de referencia (de fans y modelos de impresión) solo para uso interno del equipo: no van al juego.
Las láminas (`01_…07_*.png`) salen de `laminas.py` (`python laminas.py .` regenera los SVG; los PNG se convierten con `magick -density 96 x.svg x.png`).

## ¿Bajar o modelar? (búsqueda del 2026-12-06)

Lo que hay de la serie son casi todos **STL para impresión 3D**: pagos, con licencias restringidas y de alta poligonización.
No sirven para un juego low-poly en Quest. En Sketchfab no aparece nada de WHA gratis y listo para juego, y no encontré nada hecho con Meshy o Tripo.

| Prop | Qué existe | Decisión |
|---|---|---|
| Baldosas | nada específico | **Modelar** (3 piezas lisas, ~80 tris c/u) |
| Linterna de Coco | «Linterna de COCO STL» en Cults3D y otros STL de impresión; no encontré uno gratis (Cults3D y Printables bloquean la búsqueda automática) | **Modelar** (~600 tris, son 7 primitivas). Si aparece uno gratis con licencia que lo permita, se puede usar de base |
| Gusano pincel (Brushbuddy) | STL pagos (Cults3D, 3DGO) y un señalador (MakerWorld) | **Modelar** (forma muy simple): los STL son esculturas de alta poligonización con licencia de uso personal |
| Pluma-varita | «Coco's Ink Wand» (Thangs, licencia restringida) y «Ink Wand» (Cults3D) | **Modelar** (~600 tris): la licencia no permite usarlo y es para cosplay |
| Libro ilustrado | nada | **Modelar** (caja + textura pintada) |
| Portal ventana | nada | **Modelar** el marco; lo difícil es la cámara y la RenderTexture |
| Espejo | muchos espejos genéricos CC0 | **Modelar** o adaptar uno CC0; comparte código con el portal |
| Sombreros de aprendiz (perchero) | sombreros de bruja genéricos gratis (CGTrader «Blue Magic Witch Hat», itch.io «Stylized Witch's Hat») | **Bajar uno genérico** si la licencia lo permite, y variar la forma en Blender |
| Muebles del taller (mesas, estantes, frascos) | packs CC0 | **Bajar** packs CC0 (Kenney Furniture Kit, Quaternius, KayKit) |

Regla: antes de bajar algo, anotar acá la licencia y el autor. Solo CC0 o CC-BY (con crédito en los créditos del juego).

## Láminas (qué rasgo de la serie toma cada una)

1. `01_baldosa_sello` — **Baldosas que se iluminan** (como el Glowstone Path): 3 piezas lisas sin sello visible (cuadrada, rectangular, adoquín) que se encienden doradas al pisar. Caminos: Torre → Archivo, Archivo → Lab. del lago, Torre → Taller.
2. `02_farol_papel` — **Linterna de Coco** colgada de su soporte: anilla, cono dorado, globo de vidrio lechoso, plato dorado, cadenita y colgante. Foto en `fotos/linterna_coco_referencias.jpg`.
3. `03_gusano_pincel` — **Brushbuddy**: tubo crema grumoso, cuerpo erguido, ojos grandes (pupila negra con aro blanco), manitos y patitas negras de 3 garras, cola en «U». Foto en `fotos/brushbuddy_referencias.jpg`.
4. `04_pluma_varita` — **Pluma de Coco**: remate dorado en bala, mango turquesa con rombos dorados, cuerpo blanco chato con silueta de dos lóbulos (rombo hueco en el chico, estrella de 8 puntas en el grande) y plumín de acero. Fotos en `fotos/pluma_coco_referencias.jpg`.
5. `05_libro_ilustrado` — **Varita de tinta** (palo de madera afinado con esfera de tinta oscura) y **libro ilustrado** (tapa dura marrón rojiza con placa dorada), que en la serie es un libro de hechizos.
6. `06_portal_ventana` — **Windowway**: anillo con banda trenzada en chevrones; el fijo del taller tiene perillas para elegir el destino.
7. `07_espejo` — no hay uno canónico: diseño propio con el estilo de los muebles del taller.

## Fuentes consultadas

- [Witch Hat Atelier Wiki – Magic](https://witch-hat-atelier.fandom.com/wiki/Magic) · [Floatglow Lamp](https://witch-hat-atelier.fandom.com/wiki/Floatglow_Lamp) · [Windowway](https://witch-hat-atelier.fandom.com/wiki/Windowway) · [Magic Book](https://witch-hat-atelier.fandom.com/wiki/Magic_Book)
- Búsquedas de imágenes en Google (2026-12-06): brushbuddy, Coco's pen, ink wand, glowstone path, floatglow lamp, windowway.
- [Cults3D – Brushbuddy](https://cults3d.com/:4526439) · [3DGO – Brush Buddy](https://3dgo.app/models/printables/1727763) · [MakerWorld – BrushBuddy bookmark](https://www.makerworld.com/en/models/2696697)
- [Thangs – Coco's Ink Wand](https://thangs.com/m/974432) · [Cults3D – Ink Wand](https://cults3d.com/:4693502)
- [CGTrader – Qifrey accessories (STL)](https://www.cgtrader.com/3d-print-models/art/other/witch-hat-atelier-qifrey-accessories)
- [CGTrader – Blue Magic Witch Hat (gratis)](https://cgtrader.com/free-3d-models/character/clothing/blue-magic-witch-hat) · [itch.io – Stylized Witch's Hat](https://multicore-ai.itch.io/stylized-witchs-hat-01)
