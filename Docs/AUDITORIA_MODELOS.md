---
tags: [doc, arte, rendimiento]
---
# Auditoría de modelos 3D (2026-12-25)

Medido sobre la escena commiteada con `Tools/Auditoria/`. El estilo se mantiene; el objetivo es Quest 3 y, si se puede, Quest 2.
Total del mapa: 2.391 renderers y 623 mil triángulos.

## Pendiente, por impacto
- [ ] **Faroles:** suman ~58 mil triángulos. Versión liviana de ~300, manteniendo el submesh del vidrio.
- [ ] **Mapa de la torre (`TowerMap`):** 132 objetos y 43,8 mil triángulos para algo plano. Pasarlo a textura: menos de 12 renderers y 600 triángulos.
- [ ] **Plumas en reposo:** 43 copias, 47,6 mil triángulos. Versión liviana para las que nadie tiene en la mano.
- [ ] **Laboratorio:** 355 renderers, 152 son botones y sus marcos. Unir los marcos: menos de 180.
- [ ] **`SM_Mesa_120x50.fbx` no existe:** la mesa de herramientas del laboratorio cae en la caja vieja (`MapLab.V7.cs`, `LabToolTable`).
- [ ] **Props viejos que desentonan:** libro, olla, vela, pesa, atriles, postes de plumas, carteles, sellos, cueva y peñascos.
- [ ] **Manos y avatar:** avatar en 3 mallas (eran 15) y pelos 7 y 9 rehechos: listos, falta verlos en Unity. Manos con el estilo del juego: propuesta en `Resources/VR/FPS_Arms_VR_Cartoon.fbx`, falta que Tamara la apruebe (láminas en `Docs/Capturas/modelos31/`).

## Limpieza
- [ ] Mallas generadas repetidas: 155 grupos, 457 copias idénticas, 14 MB.
- [ ] Mallas generadas sin uso: 765, 33 MB.
- [ ] 15 árboles están dos veces: `Assets/_Project/Art/Models/Trees` y `Tools/Blender/Trees`.
- [ ] Soldar vértices y usar media precisión al guardar mallas (`LowPolyMesh`, `MapBuilder.SaveMesh`, `MeshReadability`).
- [x] Créditos de modelos, árboles y texturas en `NOTICE.md`.
