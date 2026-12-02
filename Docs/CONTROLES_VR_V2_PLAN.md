---
tags: [doc, plan, controles, vr]
---
# Plan (sin aprobar): rediseño de controles VR — 2026-12-02

Feedback de Tamara (Quest 3): moverse y agacharse/saltar a la vez es difícil (todo en el pulgar izquierdo); muchas acciones deberían ser gestos u objetos del mundo.

## Referencias
- [Blade & Sorcery](https://www.realityremake.com/articles/tag/Blade+and+Sorcery+Controls): stick derecho gira, arriba salta, abajo agacha. [VRChat](https://wiki.vrchat.com/wiki/Controls): izquierdo mueve, derecho gira, A salta.
- Guía de Meta: [paneles de muñeca que quedan quietos al aparecer](https://developers.meta.com/vr/design/hands-best-practices/) y [tolerancias generosas en gestos](https://developers.meta.com/vr/blog/be-generous-vr-design-tips-to-reduce-player-frustration/).

## Reparto: pulgar izquierdo solo camina; el derecho hace el cuerpo
| Acción | Hoy | Propuesta |
|---|---|---|
| Caminar | Stick izq. | Igual |
| Girar | Stick der. a los lados | Igual |
| Saltar | A/X de la mano libre (cambia según la pluma) | **A (derecha), siempre** |
| Agacharse | Clic stick izq. | **Stick der. abajo** (alterna); agacharse de verdad sigue andando |
| Deshacer | A/X de la mano de la herramienta | **B/Y de la mano de la herramienta** (toque) |
| Cartel de controles / altura | Mantener clic izq. 0,8 s / 2,5 s | Clic izq. = cartel; altura: botón en el menú |

## Gestos y objetos en vez de botones
| Acción | Hoy | Propuesta |
|---|---|---|
| Recargar tinta | Mojar en un tintero fijo | Eso, **o tocar la pluma con un frasco/cartucho en la otra mano** |
| Cambiar tinta | Y | Tocar con la punta un frasquito del cinturón |
| Cambiar de herramienta | B (rota slots) | **Fundas**: agarre en cadera/hombro saca o guarda |
| Arrojar la herramienta | Mantener B | Soltarla con envión (como cualquier objeto) |
| Grimorio | Botón Menú | Agarre sobre el hombro izquierdo (Menú queda de respaldo) |
| Tamaño de la goma | Stick der. arriba/abajo | Girar la goma con la otra mano (o dos gomas) |
| Reiniciar el mundo | Mantener Y 1,5 s | Campana/botón físico en el Nexo y opción en el menú |

> Hecho (2026-12-02, pedido de Tamara): A salta, **X** deshace (en vez de B/Y: así no choca con slots ni tinta), agacharse en stick der. abajo y giro suave opcional. El resto sigue sin aprobar.

## Tandas (cada una se prueba en el Quest antes de seguir)
1. **Remapeo** (saltar, agacharse, deshacer, clic izq.): `PlayerInputReader`, GAME_DESIGN, GrimoireTexts, carteles. Chico.
2. **Recarga por contacto y cambio de tinta en el cinturón.**
3. **Fundas de cuerpo** (reemplazan slots) y grimorio al hombro.
4. Goma, reinicio físico y limpieza de botones que queden libres.

PC y gamepad no cambian. Los gestos se escriben como reglas puras con test.
