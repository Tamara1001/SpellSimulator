---
tags: [doc, arte, referencias]
---
# Referencias Witch Hat Atelier: props a modelar

Homenaje a la serie dentro del modo Libre. Los rasgos de cada prop (formas, colores, sellos) salen de imágenes de la serie y de la wiki de fans; las láminas están **redibujadas** por nosotros, sin copiar arte oficial al repo.
Las láminas (`01_…07_*.png`) salen de `laminas.py` (`python laminas.py .` regenera los SVG; los PNG se convierten con `magick -density 96 x.svg x.png`).

## ¿Bajar o modelar? (búsqueda del 2026-12-06)

Lo que hay de la serie son casi todos **STL para impresión 3D**: pagos, con licencias restringidas y de alta poligonización.
No sirven para un juego low-poly en Quest. En Sketchfab no aparece nada de WHA gratis y listo para juego, y no encontré nada hecho con Meshy o Tripo.

| Prop | Qué existe | Decisión |
|---|---|---|
| Baldosa (Glowstone Path) | nada específico | **Modelar** (trivial, ~150 tris) |
| Farol (Floatglow Lamp) | STL «Witch Hat Lantern» en Etsy (impresión, pago) | **Modelar** (~400 tris); se puede tomar como base un farol CC0 genérico (Kenney, Quaternius, KayKit) |
| Gusano pincel (Brushbuddy) | STL pagos (Cults3D, 3DGO) y un señalador (MakerWorld) | **Modelar** (forma muy simple): los STL son esculturas de alta poligonización con licencia de uso personal |
| Pluma-varita | «Coco's Ink Wand» (Thangs, licencia restringida) y «Ink Wand» (Cults3D) | **Modelar** (~600 tris): la licencia no permite usarlo y es para cosplay |
| Libro ilustrado | nada | **Modelar** (caja + textura pintada) |
| Portal ventana | nada | **Modelar** el marco; lo difícil es la cámara y la RenderTexture |
| Espejo | muchos espejos genéricos CC0 | **Modelar** o adaptar uno CC0; comparte código con el portal |
| Sombreros de aprendiz (perchero) | sombreros de bruja genéricos gratis (CGTrader «Blue Magic Witch Hat», itch.io «Stylized Witch's Hat») | **Bajar uno genérico** si la licencia lo permite, y variar la forma en Blender |
| Muebles del taller (mesas, estantes, frascos) | packs CC0 | **Bajar** packs CC0 (Kenney Furniture Kit, Quaternius, KayKit) |

Regla: antes de bajar algo, anotar acá la licencia y el autor. Solo CC0 o CC-BY (con crédito en los créditos del juego).

## Láminas (qué rasgo de la serie toma cada una)

1. `01_baldosa_sello` — **Glowstone Path** (Olruggio): dos capas de piedra, el peso las junta y se enciende dorado. Sello Floatglow: luz al centro, 4 columnas (T) y 4 signos de flotar.
2. `02_farol_papel` — **Floatglow Lamp**: disco de sello claro con tapa de madera con bisagra, apoyado en un platito con asa; la luz flota encima. Es el mismo sello que la baldosa.
3. `03_gusano_pincel` — **Brushbuddy**: un solo tubo crema, cabeza erguida, ojos negros redondos con brillo, sin boca, la cola enroscada en anillo.
4. `04_pluma_varita` — **Pluma de Coco**: remate dorado, mango verde azulado con rombos dorados, cuerpo blanco en forma de huso con estrella dorada de 4 puntas y plumín de acero.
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
