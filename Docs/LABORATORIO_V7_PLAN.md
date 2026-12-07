---
tags: [doc, plan, laboratorio]
---
# Laboratorio v7: taller-pérgola, escritorios por toque y modelos nuevos (plan aprobado por Tamara el 2026-12-07)

Sigue a [LABORATORIO_V6_PLAN](LABORATORIO_V6_PLAN.md). Rework funcional y de modelado 3D pedido por Tamara el 2026-12-07: el laboratorio
quedó desactualizado frente a la torre y el bazar. Decisiones tomadas en una entrevista de 8 rondas (2026-12-07, PC2).
Capturas del «antes»: `Docs/Capturas/lab_v7_antes_*.png` (punto de pie, desde atrás, aérea, desde la torre, ala izquierda, pista).

## 1. Qué está mal hoy (palabras de Tamara)

- **Se ve viejo:** paneles tipo consola violeta, toldo de feria, lajas grises; no combina con la torre ni con el bazar.
- **Tapa la vista:** las alas y el atril quedan entre el jugador y la pista.
- **Demasiadas perillas** (22 a la vez) y **difíciles de usar** en PC y en VR (KI-175: hay que mover la mano ~2 m).
- **No enseña:** el cartel «Vas a lanzar» no se entiende; los nombres de sigilos y signos no se leen y no se sabe qué hace cada uno.
- **Los presets del papel y de los objetos son sosos** (9 atajos + 5 perillas de posición).

## 2. Decisiones

| Tema | Decisión |
|---|---|
| Propósito | **Las dos cosas por igual:** taller donde el jugador prueba sus dibujos **y** estación «científica» (variables + mediciones + CSV) para la consigna de *Simuladores*. |
| Momento | Después de la torre (Nexo → entrenamiento y laboratorio → Archivo). Se tiene que entender sabiendo pocos glifos. |
| Estaciones | Las de hoy, mejor hechas: mesa de dibujo libre, banco de variables, pista con blancos y muñecos, rincón de entorno (viento, fuego, cajas). |
| Distribución | **Dos escritorios a los costados**, cerca, con lugar para el jugador en el medio. Lo alto (paneles, pizarra) atrás o al costado, **nunca adelante**. **Lienzo alto a la derecha** (cómodo para dibujar parado en VR). Al frente, una **vista previa baja apoyada en la mesa** que no tapa la pista. |
| Variables | **Básico + avanzado.** Escritorio izquierdo: 7 básicas. Panel alto de atrás a la izquierda: **todas las demás** del v6 (ver §2b y §4); ninguna se pierde ni queda en otra página. |
| PC | **Clic en opciones visibles:** botones grandes con las opciones a la vista y flechas ◀ ▶. Un clic = un cambio. Nada de arrastrar. |
| VR | **Tocar con el dedo** (mandos y hand tracking por igual), todo al alcance del brazo; el rayo queda de respaldo para lo lejano. |
| Glifos | **Tarjeta al elegir:** pergamino grande con el dibujo, el nombre y una línea de qué hace (texto del grimorio). |
| Vista previa | **Sello + resumen:** el sello que se va a lanzar (de los botones o dibujado a mano) en grande y 3 datos fáciles: elemento, signos, qué va a pasar («fuego en cono, alcance medio»). |
| Papel en la pista | **Los 9 atajos de hoy, con nombre y dibujito** («Al blanco», «Al cielo», «Al piso», «Contra las cajas»…) **+ los ajustes finos del objeto elegido** (lado, distancia, giro, altura, inclinación) **+ a mano:** el papel, las cajas, el viento y el fuego se agarran y se mueven. |
| Registro | El CSV sigue igual y se suma una **pizarra de resultados** en el mundo con los últimos 5 lanzamientos. |
| Lentes | **Opcionales, para el detalle:** la vista previa y la pizarra dicen lo básico; los lentes suman calidad y mediciones sobre cada objeto. |
| Medir | Alcance, empuje (según masa), daño a muñecos, área y duración. |
| Edificio | **Mezcla de taller abierto y pérgola de jardín:** vigas y techo de tejas como la torre sobre la zona de escritorios; atrás y a los costados, estantes y medias paredes; hacia la pista, abierto, con pérgola, enredaderas y faroles. |
| Detalles | Frascos de tinta (estante de tintas mágicas, W8), pergaminos y libros (láminas de glifos en la pared, pilas de libros). |
| Acento | **Verde salvia.** |
| Luz | **Cálida de taller:** linternas de Coco y velas emisivas con bloom; como mucho 1 luz real. |
| Lugar | **Mismo sitio y tamaño:** plataforma r ≈ 5 m y pista 10 × 12 m en (20, −8), mirando a +X. |
| «Sin daño» | Se queda, rehecha con el estilo nuevo en un lugar visible (pared del fondo). |
| Modelos | Blender → FBX para lo que se ve de cerca; estructura por código (§5). **Dos variantes renderizadas** por modelo importante para que Tamara elija. |
| Quest | Presupuesto fijo para toda la zona: ≤ 25 k triángulos, ≤ 1 luz real, ≤ 20 textos TMP vivos, materiales compartidos; se mide con el Profiler antes de cerrar. |
| Fecha | La del 8-9/12 era estimativa: se avanza con todo, por etapas. |
| KI-175 | **Se pausa** el arreglo de perillas: los botones por toque las reemplazan (aviso enviado a la sesión «vr-tutoriales-perillas»). |

**Terminado** = (0) hace todo lo que hacía el v6 (lista de §2b); (1) en PC se entiende y se lanza un experimento sin explicación; (2) en VR se usa con manos y con mandos, todo al
alcance y probado con APK; (3) se ve como la torre y el bazar (capturas comparadas); (4) sirve para el examen: variables, mediciones,
pizarra y CSV.

## 2b. Mismas funciones que el v6 (aclaración de Tamara, 2026-12-07)

> «Tiene que tener más o menos las mismas funciones que el laboratorio que ya existía. Se pueden poner todos los sigilos y todos los
> símbolos modificadores, y todo se mueve libremente para que cada jugador lo acomode a su gusto. Lo que cambia es que sea más
> estético y más cómodo, y que nada tape la vista.» **No es un rediseño de la mecánica**: cambia cómo se ve y cómo se toca, no qué se puede hacer.

Lista de paridad (cada línea tiene que seguir existiendo en el v7; se revisa en E3 y en E6):

| v6 | v7 |
|---|---|
| Grillas con **todos** los sigilos y **todos** los signos | Fichas de **todos** (las listas de `LabSealBench.SigilIds`/`SignIds`, hoy 9 + 12), no una selección |
| Las 18 variables del sello: receta, sigilo, tamaño del sigilo, signo, cantidad, ángulo base, hacia adentro/afuera, largo, distancia, asimetría, tamaño del papel, llenado, hueco, prolijidad, tinta, sentido del disparo, inclinación, grosor de pluma | 6 en el escritorio izquierdo (con «Anillo cerrado / preparado») + las otras 12 en el panel avanzado, siempre a la vista |
| Casillas P / 1–4, aro del elegido, «Borrar elegido» | Iguales, en el escritorio derecho |
| Objeto elegido: lado, distancia, giro, altura, inclinación (cajas: lado, distancia, giro) y los 9 atajos del papel | Panel del entorno (atrás derecha) con ◀ ▶; atajos con nombre y dibujito en el escritorio derecho |
| «+ Caja» (hasta 4), «+ Viento», «+ Fuego», «Borrar todo», «Reiniciar entorno» | Iguales, en el escritorio derecho |
| Masa de la caja, viento (dirección, velocidad), fuego (radio de semilla, debilitamiento, generaciones) | Panel del entorno con ◀ ▶ |
| Atril de dibujo, «Borrar dibujo», LANZAR, «Reiniciar sello», vista previa en vivo | Lienzo alto, vista previa al frente, LANZAR y «Reiniciar sello» al lado |
| Lentes de tinta, CSV, palanca «Sin daño», cartel de entrada | Iguales (lentes y «Sin daño» en la pared del fondo) |
| Doble clic = valor inicial | Se mantiene en PC; en VR, botón «↺» por panel |

**Todo se mueve libremente.** Además de los objetos del campo (papel, cajas, viento y fuego se agarran y se sueltan donde quieras, como hoy con
los ajustes y ahora también a mano), los **muebles del laboratorio** (los dos escritorios, el lienzo alto, la vista previa y los dos paneles de
atrás) tienen un asa: se agarran y se corren o giran sobre la plataforma para que cada jugador lo acomode a su gusto (altura de los
escritorios y del lienzo ajustable en VR). «Reiniciar posiciones» los vuelve a su lugar. Nada queda fijo que antes se moviera.

## 3. Planta (marco del laboratorio: +Z hacia la pista, +X a la derecha del jugador)

```
                 PISTA 10 × 12 m (blancos, muñecos, cajas, viento, fuego; estacas cada 2 m)
                               ▲
                      [ vista previa baja ]          ← apoyada en la mesa, borde superior ≤ 1,05 m
  [ escritorio IZQ ]       ( jugador )       [ escritorio DER ] [ lienzo alto ]
    sello básico                               entorno, objetos,   dibujo a mano
                                               escenarios          (1,25-1,65 m)
  [ panel alto: avanzado ]  [ pizarra de resultados ]  [ panel alto: entorno ]
     estante de tintas, «Sin daño» y lentes en la pared del fondo, cartel de entrada hacia la torre
  (posiciones de arranque: cada mueble se puede correr y girar con su asa, §2b)
```

- Escritorios a ~0,55 m del punto de pie, tablero inclinado ~20° a 0,85-0,95 m de alto: todo botón a ≤ 0,65 m de la mano (alcance de VR).
- Vista previa: atril bajo de ~0,45 × 0,35 m a 0,5 m adelante; por encima se ve la pista entera desde 1,6 m de ojo.
- Lienzo alto: atril de pie a la derecha, girado ~35° hacia el jugador; centro del lienzo a ~1,45 m (KI-170/171: cómodo parado).
- Paneles avanzado y del entorno: atrás a los costados, a ~1,2 m; pizarra atrás al centro. Se leen girando, nunca tapan la pista.

## 4. Estaciones

| Estación | Qué tiene | Cómo se usa |
|---|---|---|
| **Escritorio izquierdo: sello básico** | 7 variables: **Receta**, **Sigilo**, **Signo**, **Cantidad de signos** (0-4), **Tamaño del papel**, **Tinta**, **Anillo cerrado / preparado**. **Todos** los sigilos y **todos** los signos como fichas grandes con su dibujo y nombre (≥ 2,5 cm de letra). | Tocar o clic en la opción. Al elegir un glifo aparece su **tarjeta** (dibujo, nombre, qué hace) sobre el escritorio. |
| **Panel avanzado** (atrás izq.) | Las otras 12 del sello: tamaño del sigilo, ángulo base, hacia adentro/afuera, largo, distancia, asimetría, llenado, hueco, prolijidad, sentido del disparo, inclinación del papel, grosor de pluma. Botón «↺ Volver al básico». | Flechas ◀ ▶ grandes por variable, valor en una ventanita. |
| **Escritorio derecho: entorno** | Casillas P / 1–4 (aro del elegido), los 9 atajos del papel con nombre y dibujito, «+ Caja» (hasta 4), «+ Viento», «+ Fuego», muñeco/blanco, «Borrar elegido», «Borrar todo», «Reiniciar entorno». | Igual: tocar/clic. Papel, cajas, viento y fuego también se agarran y se mueven a mano. |
| **Panel del entorno** (atrás der.) | Objeto elegido: lado, distancia, giro, altura, inclinación; masa de la caja (1-600 kg); viento: dirección, velocidad; fuego: radio de semilla, debilitamiento, generaciones. | Flechas ◀ ▶ como el panel avanzado. |
| **Lienzo alto** (derecha) | El atril de dibujo actual (lienzo normal, lapicera de siempre, Tab = vista completa). | Dibujar a mano reemplaza la vista previa; «Borrar dibujo» la vuelve. |
| **Vista previa** (frente) | El sello que se va a lanzar y 3 datos (elemento, signos, qué va a pasar). Botón **LANZAR** grande al lado. | Se lee desde el punto de pie; LANZAR por toque o clic. |
| **Pista** | Estacas de alcance, 2 blancos, 2 muñecos con números de daño, cajas, anclas de viento y fuego. | Las mediciones van a la pizarra y al CSV. |
| **Pizarra de resultados** (atrás der.) | Últimos 5 lanzamientos: hechizo, válido, alcance, empuje, daño, área, duración. | Solo lectura. |
| **Pared del fondo** | Lentes de tinta, palanca «Sin daño», estante de tintas, láminas de glifos. | E / grip como hoy. |

## 5. Modelos 3D

**Blender → FBX** (PC2; dos variantes renderizadas por modelo, Tamara elige; estilo «taller» con contorno, paleta de UI_ESTETICA + salvia):

| # | Modelo | Notas | Tris aprox. |
|---|---|---|---|
| M1 | Escritorio de taller (izq. y der., misma pieza) | Tablón con cajones, tablero inclinado con marco de latón, ranuras para las fichas | 1.500 |
| M2 | Botón de toque (3 tamaños) y flecha ◀ ▶ | Pieza de latón y madera que se hunde al tocarla; tapa intercambiable por color | 150 c/u |
| M3 | Ficha de glifo | Plaquita de madera con borde salvia; el dibujo va en textura del atlas actual (`LabGlyphIcons`) | 60 |
| M4 | Atril alto de dibujo | Atril de pie tallado, misma ranura del lienzo | 900 |
| M5 | Atril bajo de vista previa | Pergamino enmarcado + base para LANZAR | 700 |
| M6 | Panel avanzado / panel del entorno / pizarra de resultados | Tablero de pie con marco tallado y asa (una pieza, tres usos) | 600 |
| M7 | Estante de tintas mágicas (W8) | Repisa con 6-8 frascos, uno por elemento | 800 |
| M8 | Blanco de práctica y muñeco | Blanco de paja con aros pintados; muñeco de trapo sobre poste | 600 / 900 |
| M9 | Palanca «Sin daño» | Palanca de latón en placa de madera | 300 |
| M10 | Pérgola: viga, poste, enredadera, maceta, pila de libros, pergamino enrollado | Kit modular para vestir la estructura | 2.500 total |

**Por código** (`MapLab.cs`, con `MapBuilder.Build()` en la PC2): plataforma de tablas (no lajas), techo de tejas sobre la zona de escritorios
con vigas como la torre, pérgola hacia la pista, medias paredes, colocación de los FBX vía `PropCatalog`/`WhaProps`, luces.

## 6. Código (PC2)

- **Nuevo `IPokeable` + `PokeButton`** (Scripts/Lab o Interfaces): botón que se aprieta por **toque** de la yema (hand tracking:
  `VrHandInput.IndexTip`; mandos: punta virtual delante del mando) con profundidad, histéresis y háptico; en PC sigue siendo `IPressable`
  con clic. Lógica pura `PokeMath` (penetración, rebote, anti-doble-toque) con test EditMode.
- **`LabOptionRow` / `LabStepperRow`** (opciones a la vista; ◀ valor ▶) reemplazan a `LabControl`/`LabHandDrag` en la construcción.
  `LabSealBench`, `LabSealSpec`, `LabSealSynth`, `LabParameters`, `LabSessionLog`, `LabCsv` se **reusan** sin cambios de contrato.
- **`LabGlyphCard`** (tarjeta al elegir; texto de `GrimoireTexts`/diccionario), **`LabPreviewBoard`** (sello + 3 datos; reemplaza
  `LabBenchDisplay` «Vas a lanzar»), **`LabResultsBoard`** (últimos 5, escucha `LabMeasurements.Measured`), **`LabScenario`** (4 escenarios;
  usa `LabSealBenchMath.PaperPose`), papel del campo agarrable (`Holdable`), muñecos y blancos (reusar `Dummy`/blancos del entrenamiento).
- Mediciones nuevas en `LabMeasurements`: daño a muñecos (de `DamageNumbers`/`Health`) y empuje por masa (ya existe la distancia de caja).
- Lentes: siguen `LabGazeTags`; su UI ya entró con `MENU.patch` (075505c5); «vr-menu-ui» confirmó que no toca `LabGazeTagPresenter`, `LabGazeTags` ni `LabOverlay`: quedan libres para el v7.
- Código muerto que se borra al final: `LabControl`, `LabHandDrag`, `LabPageSet`, `LabPageTab`, `LabLensGate`, `LabLensCounters`, `LabDial*`. Al borrar `LabControl`, sacar también `CheckKnobWristTwist` de `HarnessPlaySmoke` y los 2 tests de giro de `LabHandDragTests` (KI-175, c60c3d78).
- Tests EditMode de lo puro; bloque Lab de `HarnessPlaySmoke` actualizado (toque de un botón cambia la variable, LANZAR compila
  válido, pizarra recibe una fila, CSV ≥ 4 filas); CHANGELOG, KNOWN_ISSUES, GAME_DESIGN (sección Laboratorio y controles), STRUCTURE.

## 7. Reparto y orden

| Etapa | Qué | Dónde | Termina cuando |
|---|---|---|---|
| **E0** | Este plan aprobado y commiteado | PC2 | Sí de Tamara |
| **E1** | `IPokeable`/`PokeButton` + `PokeMath` + filas de opciones/flechas, probado en una escena de prueba (sin tocar el mapa) | PC2 | Compila, tests verdes, captura de PC y prueba de toque con manos en APK |
| **E2** | Renders de M1-M5 (2 variantes) → Tamara elige → FBX | PC2 (Blender) | FBX en `Art/Models/Lab/` con collider y pivots acordados |
| **E3** | `MapLab` v7: distribución, escritorios, vista previa, lienzo alto, paneles avanzado y del entorno, pizarra, atajos, tarjeta de glifo, muebles con asa («Reiniciar posiciones»), estructura taller-pérgola | PC2 (código + `MapBuilder.Build()` + commit de la escena) | Smoke verde con el mapa regenerado; lista de paridad de §2b completa; capturas desde el punto de pie y desde la torre |
| **E4** | Renders y FBX de M6-M10; muñecos/blancos y mediciones de daño | PC2 | Ídem |
| **E5** | Colocar todo en el mapa (`MapBuilder.Build()`), EditMode + smoke en Windows, capturas | PC2 | Escena commiteada en `pc2` |
| **E6** | Prueba en Quest (APK que compila la PC1), Profiler del presupuesto, ajustes; borrar código muerto | PC2 + PC1 (build) + Tamara | Criterios de «terminado» (§2) |

Coordinación: KI-175 pausado (sesión «vr-tutoriales-perillas»); los lentes (`LabGazeTagPresenter`, `LabGazeTags`, `LabOverlay`) quedan libres:
«vr-menu-ui» no los toca (toca `PlayerInteractor.Hints`, `HarnessPlaySmoke` y la UI de VR). Desde el 2026-12-07 (reglas nuevas de Tamara) todo el desarrollo es de la PC2, incluido `MapBuilder.Build()`: con el candado tomado («Build» en `Logs/unity.lock/owner`), compilación limpia justo antes, smoke justo después y commit inmediato de `Pradera.unity` y `MapOverrides.json` con pathspec antes de soltar el candado. La PC1 solo compila builds y prueba.

## 8. Riesgos

1. **Toque con mandos:** no hay dedo real; la punta virtual tiene que verse (bolita en la punta del mando) o el jugador no sabe con qué toca.
2. **Toques accidentales** al pasar la mano por encima de los escritorios: exigir entrar por la cara del botón (dirección) y 0,25 s entre toques.
3. **El cambio de distribución mueve nombres** de `Map/Lab/*`: `MapOverrides.json` no tiene entradas `Map/Lab*` (verificado en v2); los nombres nuevos se fijan desde el principio.
4. **Rendimiento:** las fichas de glifos son muchas (9 sigilos + 12 signos): una sola malla con atlas y un solo material; textos TMP solo en lo que cambia.
5. **Tarjetas legibles en VR:** letra ≥ 2,5 cm a 0,7 m, ≥ 6 mm sobre la superficie, sin ZTest Always (reglas de v3).
6. **Perder funciones del v6** al reemplazar perillas por botones: la lista de §2b se chequea en el smoke (cada variable del catálogo tiene su fila) y a mano en E6.
7. **Smoke y tests viejos** (`LabV4Tests`, `LabV5Tests`, `LabPanelLayoutTests`) dependen de la consola v6: se reescriben en E3, no se borran antes.
