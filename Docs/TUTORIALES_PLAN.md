# Plan: tutoriales del Archivo y de las zonas de elementos (tanda 1, solo plan)

Pedido de Tamara (2026-12-06): los tutoriales del Archivo y de las zonas tienen buenos conceptos, pero no se pueden hacer: no se entiende
dónde ni qué dibujar, y faltan lienzos. Tienen que parecerse a los calcos de la torre (hoja puesta con el trazado, el jugador dibuja encima y
ve el resultado). En los 4 elementos la guía puede no estar dibujada, pero tiene que haber una **solución exacta, replicable y testeada**.
**Estado: APROBADO por Tamara el 2026-12-07** (zonas: lienzo en blanco + sello en el cartel + plantilla fantasma tras 2 lanzamientos fallidos; «levitar» de tierra y el aro del viento salen del cartel si no llegan al 80 % en el harness; lámpara de luz con componente nuevo en `World/`, sin tocar Reactions). Implementación pendiente: se parte de lo ya hecho en `wip/bazar-sur-y-estaciones-tutorial` (`MapTutorialStations`, `SealPlaque`, `LightCatchLamp`, `TutorialPageButton`, `TutorialSealMatch`). Fuera de alcance: la zona de entrenamiento vieja (la está quitando MAPA), portales, shaders y Reactions.

Capturas del estado actual: [Docs/Capturas/tutoriales/](Capturas/tutoriales/) (`archivo_*.png`, `zona_*.png`, y el cartel que marcó Tamara).
Medición de base: KI-150 (`HarnessTutorials`, 2026-11-28/29).

## Diagnóstico común

1. **No hay lienzo donde se pide dibujar.** En el Archivo hay solo una bandeja de papeles en la mesa central; los nichos no tienen lienzo. En las
   zonas, casi todo es «poné un papel» (`PaperUpright/PaperFlat`): la persona tiene que adivinar dónde, a qué altura y hacia dónde.
2. **No se dice el sello exacto.** Los carteles nombran glifos («luz y cristal», «tierra + región») pero no muestran el sello ni dónde van los
   signos. En el catálogo (`TutorialChallenges`) los signos van «repartidos parejo», que no es ninguna receta de `Data/Spells`.
3. **El blanco no reacciona o no se alcanza.** Lámpara y prisma son decorativos; las cajas del viento pesan 6 kg (no se mueven); la levitación
   de tierra y el «crush» contra el muro del taller dan 0/10; el aro del viento está a 1,6 m.
4. **Torcer el papel 15° ya hace fallar la mitad** (KI-150): con un lienzo fijo y apuntado, esas variantes desaparecen.

## Modelo único (el de la torre)

Cada ejercicio = **un caballete fijo ya apuntado** (`MapTutorial.MakeEasel` → `CanvasDesigns.Easel`, emisión `AwayFromViewer`) o un
**lienzo fijo acostado** (para lo que sale hacia arriba), con `TutorialPaperGuide` en modo **receta** (plantilla fantasma + rayo de apunte),
**un blanco a 1,5–3 m sobre el rayo**, un **farolito de «hecho»** (`TutorialExercise`, como en el piso 1) y un cartel de dos líneas.
- **La solución es data:** cada ejercicio apunta a una receta de `Data/Spells/*.json` (existente o nueva, marcada `"book": "tutorial"` si no
  es para el grimorio). La plantilla fantasma y el harness dibujan **los mismos trazos**: lo que se ve es exactamente lo que se probó.
- **Validación:** `TutorialChallenge` gana `Recipe` y pasa todo a `ChallengeCanvas.Fixed`; `HarnessTutorials` dibuja la receta (ideal + temblor,
  glifos chicos, más lejos; sin girar el papel porque es fijo), lanza con `SpellCaster.Cast` (clasificador real) y mide el objetivo. Criterio:
  sale la ideal y ≥ 80 % (`PassRate`). Test EditMode: cada ejercicio tiene receta existente, sigilo y signos esperados y lienzo con nombre único.
  Objetivos nuevos: `CrystalBody`, `LampLit`, `FireOut`.
- **Al lograrlo:** el efecto en sí (roca, chorro, caja que sube…) + el farolito se enciende + `TutorialLampGlow` (pulso) y el cartel suma «✓».
- PC y VR: el caballete se dibuja igual con mouse o mano; nada depende de `PlatformDetector`.

## Grupo A · Archivo (con plantilla dibujada, como la torre)

| Ejercicio | Hoy | Lienzo (nuevo) y blanco | Solución exacta (receta) | Objetivo medido |
|---|---|---|---|---|
| A1 Cristal | prisma decorativo, sin lienzo | caballete en el rincón en sombra, a 1,6 m del pedestal, apuntando al prisma | `crystal_shard`: cristal + columna a 270° | `CrystalBody` (esquirla nueva) |
| A2 Luz | lámpara apagada «decorativa» | el mismo caballete, segunda página (botón ‹ › que cambia receta y rayo) apuntando a la lámpara | `light_beam` (nueva): luz + columnas a 0° y 180° (forma de `gust`) | `LampLit`: la lámpara se prende (componente nuevo en `World/`, escucha `SpellCaster.SpellCompiled`, elemento luz + cono de apunte) |
| B1 Levitar | caja de 6 kg y plumas, sin lienzo | lienzo acostado embutido en la alfombra, bajo una caja liviana (0,5 kg) | `updraft`: viento + levitación a 270° | `TargetsLifted` |
| B2 Dispersión | «¿llegan a la canasta?» sin cómo | caballete a 1,2 m del cuenco, rayo a las plumas | `wind_breath`: viento + dispersión a 270° | `TargetsMoved` (plumas); la canasta queda como bonus sin garantía |
| B3 Atracción | — | el mismo caballete, página 2, rayo a la caja | `grasping_wind`: viento + 3 pull (90/210/330) | `TargetsMoved` hacia el caballete |
| C1 Columna | arena y estacas, sin lienzo | lienzo acostado en una esquina libre de la arena | `earth_spike`: tierra + columna a 270° | `EarthBody` |
| C2 Aplastar | — | caballete al borde del arenero, rayo a la estaca alta | `earth_crush` (nueva): tierra + aplastar a 270° | `WallBroken` (las estacas pasan a `MeshBreaker`) |
| C3 Región | — | el mismo caballete, página 2 | `thrown_rock` o `earth_region` (nueva), la que dé ≥ 80 % | `TargetsMoved` (estacas/caja) |

**Lienzos nuevos en el Archivo: 5** (3 caballetes con selector de página + 2 acostados). Los carteles nuevos dicen solo «Calcá la plantilla y
mirá el rayo». Quedan solo para leer: aeroform, wind-underfoot, flotar, convergencia y los signos raros (el libro los muestra; si Tamara quiere,
«flotar» entra después como B4 si una receta pasa el 80 %).

## Grupo B · Zonas de elementos (sin plantilla en el lienzo, solución en el cartel)

El lienzo queda **en blanco** (hay que arreglárselas), pero el **cartel muestra el sello dibujado** (los carteles ya pueden pintar glifos:
`MapStructures` ~1086/1164) y el lienzo ya está puesto y apuntado. Propuesta: tras **2 lanzamientos fallidos** en ese lienzo aparece la
plantilla fantasma como ayuda (decisión de Tamara).

| Zona | Ejercicio | Hoy (KI-150, de 10) | Lienzo | Solución exacta | Objetivo |
|---|---|---|---|---|---|
| Tierra (taller) | T1 Roca | 6, papel suelto | acostado fijo, frente al cartel 1 | `earth_rock` (nueva): tierra sola | `EarthBody` |
| | T2 Muro | 7 | el mismo acostado, página 2 | `stone_wall`: tierra + columnas 0°/180° | `EarthBody` |
| | T3 Lanzar | 4 | caballete apuntado a las cajas | `thrown_rock` | `TargetsMoved` |
| | T4 Romper | 0 (el muro no se rompe) | caballete a 1,5 m del muro | `earth_crush` | `WallBroken` (muro del taller → `MeshBreaker`; consultar FÍSICAS) |
| | «Levitar» | 0 | — | se saca del cartel hasta que exista una receta que pase | — |
| Agua (lago) | A1 Chorro | 4 (caballete invertido) | la pizarra actual, ya apuntada (no hace falta girarla) y cajas en el rayo | `water_jet`: agua + columnas 0°/180° | `TargetsMoved` / `TargetsInWater` |
| | A2 Lluvia | 1 (no empuja) | caballete nuevo frente a un brasero encendido | `light_rain`: agua + dispersión 0°/180° | `FireOut` (el agua ya apaga fuego) |
| Fuego (anillo) | F1 Encender | 7, papel suelto | acostado fijo en el centro del anillo | `fire_spark` (nueva): fuego solo | `FireNear` |
| | F2 Llama | 5 | caballete apuntado a la leña | `small_flame`: fuego + columna a 270° | `TargetsBurning` |
| | F3 Brasas | 6 | el mismo, página 2, rayo a estacas/muñeco | `fire_wall`: fuego + dispersión 0°/180° | `TargetsBurning` |
| Viento | V1 Ráfaga | 0 (cajas de 6 kg) | caballete a 1,3 m de una caja de 0,5 kg | `gust` | `TargetsMoved` |
| | V2 Abanico | 0 | el mismo, página 2, rayo a plumas/hojas | `wind_breath` | `TargetsMoved` |
| | V3 Sostener | 0 | acostado fijo bajo una caja liviana | `updraft` | `TargetsLifted` |
| | V4 Aro | 0 (aro a 1,6 m) | caballete detrás de la caja C, aro bajado a 0,6 m | `gust` | `TargetThroughRing`; si no pasa el 80 %, sale del cartel |

**Lienzos nuevos en zonas: 8** (tierra 2, agua 1 + reapuntar la pizarra, fuego 2, viento 2; más el selector de página en 5 de ellos).
Riesgo conocido: con temblor el fuego se lee como viento (KI-124); el lienzo fijo elimina las variantes de pose, pero el temblor se mide igual.

## Orden de implementación (cuando haya sí)

1. Recetas nuevas (`earth_rock`, `earth_crush`, `fire_spark`, `light_beam`) y `Recipe` en `TutorialChallenges` + test EditMode.
2. `HarnessTutorials` dibuja la receta; corrida rápida sobre la escena actual (caballetes puestos a mano en Play) para **elegir recetas que pasen
   antes de tocar el mapa**.
3. Selector de página en `TutorialPaperGuide`, componente de lámpara y objetivos nuevos; luego los lienzos en `Editor/Map/*` **con turno de
   MAPA/coordinador** (posiciones relativas a cada `Struct_*`, así sobreviven a la reubicación).
4. Corrida completa del harness, capturas, `HarnessPlaySmoke` (+1 chequeo: todos los ejercicios tienen lienzo y receta), CHANGELOG y KI-150.

## Decisiones que necesito de Tamara

1. Zonas: ¿lienzo en blanco + sello en el cartel + plantilla de ayuda tras 2 fallos? (alternativa: sin ayuda nunca).
2. ¿Sacar «levitar» de tierra y el aro del viento si no llegan al 80 %, en vez de forzarlos?
3. Luz: ¿vale una lámpara que se enciende con un componente nuevo (fuera de Reactions)?
