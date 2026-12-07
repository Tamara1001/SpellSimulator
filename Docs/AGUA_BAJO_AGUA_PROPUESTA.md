---
tags: [doc, agua, propuesta]
---
# Propuesta: bajo el agua (aprobada: «todo el set», hecha el 2026-12-07)

> **Estado:** hecho en PC2 (`UnderwaterView`, `UnderwaterMath`, `WaterUnderside.shader`, cáusticas en `UnderwaterTint.shader`). Ver CHANGELOG del 2026-12-07.
> Falta probarlo en el visor.

Pedido de Tamara (2026-12-07): al meterse en el lago, un efecto «underwater» azul con efectos.

**Lo que hay hoy.** Solo en PC: `UnderwaterRendererFeature` + `UnderwaterTint.shader` tiñen lo sumergido cuando la cámara está dentro de un
`WaterVolume`. En VR/Quest no hay nada. La superficie vista desde abajo y el sonido no cambian.

**Cómo lo hacen otros** (resumen de lo que encontré): niebla azul que crece con la distancia y la profundidad, cáusticas (manchas de luz que
se mueven) sobre el fondo, burbujas, una línea de agua cuando la cámara queda a medias, sonido apagado y, en PC, una leve ondulación de pantalla.
En Quest, lo que anda a 72 FPS evita el post-proceso. La niebla va en un quad pegado a la cámara o en la niebla del propio shader.

## Set propuesto

| | PC | Quest (liviano, `PlatformDetector.IsVR`) |
|---|---|---|
| 1. Niebla azul por distancia (verde-azulada cerca del fondo) | sí | sí: niebla de `RenderSettings` (ya la leen los shaders), sin pase extra |
| 2. Color: un poco más oscuro y azul cuanto más hondo | sí (el tinte de hoy) | sí, en la misma niebla |
| 3. Burbujas que suben alrededor de la cabeza (≤ 24 partículas) | sí | sí (12) |
| 4. Sonido apagado (filtro pasa-bajos) + burbujeo suave | sí | sí |
| 5. Cáusticas en el fondo del lago (textura que corre, en el shader del suelo) | sí | no (o solo si medimos que no cuesta) |
| 6. Superficie vista desde abajo, brillante y celeste | sí | sí (cara de atrás del agua) |
| 7. Ondulación leve de pantalla | sí, muy suave | **no** (marea) |
| 8. Línea de agua al estar a medias | más adelante | no |

Se prende al entrar en el agua y se apaga al salir (con 0,3 s de fundido). El smoke prueba las dos cosas.

**Riesgos.** La niebla de Quest es de la PC1 (aspecto de Quest): si hace falta tocar el URP Asset o el renderer de Quest, lo coordino antes.
Las cáusticas tocan `StylizedLit`, que es de ARTE: solo en PC y detrás de un interruptor. Estimado: 1 sesión para 1-4 y 6, y media más para 5 y 7.

Referencias: [Stylized Water 3, extensión bajo el agua](https://80.lv/articles/underwater-rendering-extension-for-stylized-water-3-released),
[agua en Quest 3 sin post-proceso](https://80.lv/articles/artist-showcases-a-realistic-water-shader-running-in-vr-on-meta-quest-3).
