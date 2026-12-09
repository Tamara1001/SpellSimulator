# Tanda 16 · smoke16-fisica (PC2, física)

Chequeos de física del Play Smoke que seguían fallando en main (dce50f32, corrida de Damián): bolos ×2, campana, jardín de viento y vidrio de la terraza.
Sin Play ni Build. Diagnóstico leyendo el código de `origin/main` y midiendo la escena abierta en el Editor, solo lectura, con raycasts y overlaps
por RunCommand, sin modificar nada.

- **Compilado fuera de Unity contra `origin/main` e49387a0** (y contra dcd78441, que solo agrega docs): Runtime, Editor y Tests EditMode **OK**.
- **Instalar (sobre main):** `node Logs/tanda/smoke16-fisica/instalar.cjs`. Parchea 4 archivos con texto exacto y agrega `Tests/EditMode/Smoke16FisicaTests.cs`.
- **Después:** compilar, tests EditMode, **regenerar el mapa** (el muñeco A cambia de lugar) y Play Smoke.
- **Compilar de nuevo:** `node Logs/tanda/smoke16-fisica/compilar.mjs <dirScratch> [commit]`. Saca el árbol con `git archive` y no toca el checkout.

## Qué línea del smoke debería pasar

| Línea del smoke | Después de la tanda |
|---|---|
| `KI-205: en la torre la campana suena al hamacarla (True) y los faroles colgados quedan fijos (True)` | **pasa** (el chequeo estaba mal) |
| `KI-204: jardín de viento: … muñeco ≥6° → <6°, carillón True` | **pasa**, con el mapa regenerado (antes «muñeco 4° → 2°») |
| `vidrio de la terraza: … cayó ~5,0 m, vida 100→100, vuelve True` | **debería pasar** (ver la duda abajo) |
| `KI-203: bolos …` y `KI-203: bolos con el sello de verdad …` | **siguen fallando**: el ejercicio 2 está mal ubicado (plan abajo, necesita el OK de Tamara) |

## 1. Campana (KI-205): el chequeo estaba mal

- **Qué hacía:** el smoke tomaba `Object.FindFirstObjectByType<BellRinger>()`. Desde KI-204, el carillón del jardín de viento también tiene un `BellRinger`
  (`MapWindGarden.Chimes`).
- **El problema:** el chequeo podía empujar `Tower_Bell` y contar los toques del carillón, que no se mueve, así que fallaba con la campana sonando bien.
- **Arreglo:** el chequeo usa el badajo de esa campana (`bellGo.GetComponentInChildren<BellRinger>()`). No se toca la campana ni el umbral.

## 2. Muñeco del jardín de viento (KI-204): chocaba con el poste del carillón

- **Medido en la escena:** en (2,7; 3,4) la punta del travesaño de los brazos del muñeco A (0,42 m) quedaba a **0,44 m** del poste del carillón.
- **Calculado con las cajas reales:** con apenas ±3° de giro, el travesaño toca el poste a los **5-6,5°** de inclinación.
  - Eso es exactamente el «muñeco 4° → 2°» de RESULTADOS_PC1. Por eso viento11 (poste más alto) no alcanzó.
- **Arreglo en `MapWindGarden`:** el muñeco A pasa a **(2,35; 3,75)**, unos 0,5 m hacia el centro.
  - Ahí, en un radio de 0,95 m, lo único que hay es el poste, a 0,92 m. No toca nada hasta el tope de la junta.
  - Las posiciones y medidas ahora son constantes con nombre: `DummyA`, `ChimesAt`, `ChimePostX`, `DummyArm*`.
  - Nueva función pública `DummyArmClearance` y un test: más de 0,3 m de lugar libre ahora, y menos de 0,05 m en el lugar viejo.
- **Se ve casi igual:** el muñeco se corre medio metro y el travesaño visible mide lo mismo (0,82).
- **Hace falta regenerar el mapa.** `MapLayout` no lo toma como ajuste manual, porque la línea base se compara al empezar el Build.

## 3. Vidrio de la terraza: la protección vencía antes del golpe

- **Cómo era:** `ImpactBreakable` daba por aterrizado al jugador la primera vez que `IsGrounded` daba true después de 0,3 s. La protección vencía 0,8 s después.
- **El síntoma:** «cayó 5,0 m, vida 100→86» es justo el daño de caída sin protección (12 m/s contra estático: (12−10)·7 = 14).
  - KI-216 ya tenía en cuenta que PlayerVitality pisaba `Invulnerable` (dce50f32 ya tiene `AddShield`), y sigue fallando.
  - O sea: el escudo se saca antes del golpe porque «en el piso» da true un instante en plena caída.
- **Arreglo:** el aterrizaje cuenta solo si el jugador está en el piso, cae a menos de 1,5 m/s y quedó al menos 0,3 m más abajo que al romperse.
  - Si vuelve a caer (estaba apoyado en algo que también se iba), se vuelve a esperar.
  - Va como `GlassBreakMath.RiderLanded`, más el cuerpo y la altura de cada jugador en `ImpactBreakable`, con tests.
  - Siguen los topes de siempre: 0,8 s después del aterrizaje real, o 5 s en total.
- **Duda que queda:** no pude ver sin Play sobre qué se apoya el jugador en plena caída. Si el smoke vuelve a dar daño:
  - sirve el valor de «jugadores encima»;
  - y saber si el golpe llega después de 1,5-2 s (sería una esquirla tardía, no la caída).

## 4. Bolos (KI-203): sin arreglo en código; es un plan para Tamara

Medido en la escena (solo lectura):

- **Apoyo de los bolos: está bien.**
  - Hueco con el terreno de −5 a +20 mm y piso plano (0-0,9°).
  - La base plana de bolos14 no los tira solos. Lo que pidió la PC1 («que no queden huecos») es visual, no físico.
- **El muro del ejercicio 2 no puede mandar la roca a los B:**
  - Sin material físico (rebote 0, fricción 0,6), la roca no rebota «en espejo», que es como están ubicados los B.
  - Pierde la componente normal y **se resbala a lo largo de la cara del muro** hacia (−0,61; 0,79), con ~60 % de la velocidad.
  - Desde ese lado del carril, ningún muro la puede mandar hacia los B, que están detrás, en +X.
  - Ese camino, además, choca con una caja de `Struct_EarthWorkshop` (1,3 × 0,9 × 1,39 m, centro local (3,40; 5,60)). Eso explica el «con el muro va a los B: hecho False, 1/6».
- **«B quietos False» en la línea recta:** no lo pude explicar sin Play.
  - Lo que se lee es justo cuando caen los A, así que no es la roca.
  - Hace falta saber cuántos B se movieron (el valor de la corrida de Damián).
- **Bolos con el sello (A False):** la roca del sello nace sobre el papel fijo de arriba.
  - **Hipótesis:** choca con su propio lienzo o atril, que es lo que arregla atriles14 (en pc2, todavía no en main).
  - Volver a correrlo con atriles14 instalada antes de tocar nada.

**Plan para el ejercicio 2 (necesita el OK de Tamara, cambia dónde está y cómo se juega):**

1. **Mover los B al camino real de la roca** después del muro, en el lado sin la caja del taller. Habría que correr también el muro y su papel.
2. **O dejar los B donde están y darle rebote al muro del sello** (material con rebote ~0,6). Es más «bola de pool», pero cambia todos los muros de tierra.

Recomiendo la 1.

## Archivos

- `smoke16-fisica/parches.cjs`: los 4 parches de texto exacto.
  - `GlassBreakMath.cs` y `ImpactBreakable.cs`, en Runtime.
  - `MapWindGarden.cs` y `HarnessPlaySmoke.cs`, en Editor.
- `smoke16-fisica/Tests/EditMode/Smoke16FisicaTests.cs`: 3 tests (aterrizaje ×2, lugar libre del muñeco).
- `smoke16-fisica/instalar.cjs`: no instala nada si algún parche no aplica, ni si hay cambios sin commitear en esos archivos.
- `smoke16-fisica/compilar.mjs`.
