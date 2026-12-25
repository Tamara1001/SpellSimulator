---
tags: [doc, arte, rendimiento]
---
# Auditoría de modelos 3D (2026-12-25)

Medido sobre la escena commiteada con `Tools/Auditoria/`. El estilo se mantiene; el objetivo es Quest 3 y, si se puede, Quest 2.
Total del mapa: 2.391 renderers y 623 mil triángulos.

## Pendiente, por impacto
- [x] **Faroles** (hecho, falta regenerar el mapa): suman ~58 mil triángulos. Versión liviana de ~300, manteniendo el submesh del vidrio.
- [x] **Mapa de la torre (`TowerMap`)** (hecho, falta regenerar el mapa): el dibujo va en una textura; de 132 objetos a 3 por escena, más la capa que se mueve.
- [x] **Plumas en reposo** (hecho, falta regenerar el mapa): 43 copias, 47,6 mil triángulos. Versión liviana para las que nadie tiene en la mano.
- [x] **Laboratorio** (hecho, falta regenerar el mapa): marcos, placas, canales y estacas van en la malla de su mueble; cerca de la mitad de objetos.
- [x] **`SM_Mesa_120x50.fbx`:** creada (modelos31); la mesa de herramientas del laboratorio la toma en el próximo Build.
- [x] **Props viejos que desentonan:** rehechos (modelos31, `Tools/Blender/WHA/props31.py`, láminas en `Docs/Capturas/modelos31/`); falta el Build y verlos en Unity.
- [ ] **Manos y avatar:** avatar en 3 mallas (eran 15) y pelos 7 y 9 rehechos: listos, falta verlos en Unity. Manos con el estilo del juego: propuesta en `Resources/VR/FPS_Arms_VR_Cartoon.fbx`, falta que Tamara la apruebe (láminas en `Docs/Capturas/modelos31/`).

## Limpieza
- [ ] Mallas generadas repetidas: 155 grupos, 457 copias idénticas, 14 MB.
- [ ] Mallas generadas sin uso: 765, 33 MB.
- [x] 15 árboles están dos veces: `Assets/_Project/Art/Models/Trees` y `Tools/Blender/Trees`. Se dejan: son idénticos (git los guarda una sola vez), la copia de `Tools` no entra en el build y es la entrada de `arboles_cc0_lite.py`.
- [ ] Soldar vértices y usar media precisión al guardar mallas (`LowPolyMesh`, `MapBuilder.SaveMesh`, `MeshReadability`). Medido el 2026-12-25 sobre `Art/Generated` (detalle por malla: `Tools/Auditoria/soldables.mjs`): unir solo los vértices idénticos baja de 1,40 a 1,17 millones (−17 %, 15 MB) sin cambio visual. Pasa por todas las mallas del mapa: hacerlo donde se pueda regenerar y mirar.
- [x] Créditos de modelos, árboles y texturas en `NOTICE.md`.
