---
tags: [doc, arte, referencias]
---
# Referencias Witch Hat Atelier: props a modelar

Homenaje a la serie dentro del modo Libre. **Diseños propios**: no se usa arte oficial del manga ni del anime, y no se calcan siluetas.
Las láminas (`01_…07_*.png`) salen de `laminas.py` (`python laminas.py .` regenera los SVG; los PNG se convierten con `magick -density 96 x.svg x.png`).

## ¿Bajar o modelar? (búsqueda del 2026-12-06)

Lo que hay de la serie son casi todos **STL para impresión 3D**: pagos, con licencias restringidas y de alta poligonización.
No sirven para un juego low-poly en Quest. En Sketchfab no aparece nada de WHA gratis y listo para juego, y no encontré nada hecho con Meshy o Tripo.

| Prop | Qué existe | Decisión |
|---|---|---|
| Baldosa con sello | nada específico | **Modelar** (trivial, ~150 tris) |
| Farol de papel | STL «Witch Hat Lantern» en Etsy (impresión, pago) | **Modelar** (~400 tris); se puede tomar como base un farol CC0 genérico (Kenney, Quaternius, KayKit) |
| Gusano pincel | STL pagos (Cults3D, 3DGO) y un señalador (MakerWorld) | **Modelar diseño propio**: los STL son esculturas de alta poligonización con licencia de uso personal |
| Pluma-varita | «Coco's Ink Wand» (Thangs, licencia restringida) y «Ink Wand» (Cults3D) | **Modelar** (~600 tris): la licencia no permite usarlo y es para cosplay |
| Libro ilustrado | nada | **Modelar** (caja + textura pintada) |
| Portal ventana | nada | **Modelar** el marco; lo difícil es la cámara y la RenderTexture |
| Espejo | muchos espejos genéricos CC0 | **Modelar** o adaptar uno CC0; comparte código con el portal |
| Sombreros de aprendiz (perchero) | sombreros de bruja genéricos gratis (CGTrader «Blue Magic Witch Hat», itch.io «Stylized Witch's Hat») | **Bajar uno genérico** si la licencia lo permite, y variar la forma en Blender |
| Muebles del taller (mesas, estantes, frascos) | packs CC0 | **Bajar** packs CC0 (Kenney Furniture Kit, Quaternius, KayKit) |

Regla: antes de bajar algo, anotar acá la licencia y el autor. Solo CC0 o CC-BY (con crédito en los créditos del juego).

## Láminas

1. `01_baldosa_sello` — se ilumina al pisar.
2. `02_farol_papel` — ranura para papel con glifo; el glifo decide luz, fuego o agua.
3. `03_gusano_pincel` — mascota, mechón con el color de la tinta, animación procedural.
4. `04_pluma_varita` — pluma con esfera de tinta (easter egg / sexta herramienta).
5. `05_libro_ilustrado` — libro de la infancia (easter egg) en una casita.
6. `06_portal_ventana` — marco con arco y RenderTexture del destino.
7. `07_espejo` — espejo de pie con reflejo plano (misma clase que el portal).

## Fuentes consultadas

- [Witch Hat Atelier Wiki – Magic](https://witch-hat-atelier.fandom.com/wiki/Magic)
- [Cults3D – Brushbuddy](https://cults3d.com/:4526439) · [3DGO – Brush Buddy](https://3dgo.app/models/printables/1727763) · [MakerWorld – BrushBuddy bookmark](https://www.makerworld.com/en/models/2696697)
- [Thangs – Coco's Ink Wand](https://thangs.com/m/974432) · [Cults3D – Ink Wand](https://cults3d.com/:4693502)
- [CGTrader – Qifrey accessories (STL)](https://www.cgtrader.com/3d-print-models/art/other/witch-hat-atelier-qifrey-accessories)
- [CGTrader – Blue Magic Witch Hat (gratis)](https://cgtrader.com/free-3d-models/character/clothing/blue-magic-witch-hat) · [itch.io – Stylized Witch's Hat](https://multicore-ai.itch.io/stylized-witchs-hat-01)
