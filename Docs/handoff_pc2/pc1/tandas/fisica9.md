# Tanda: fisica9 — parte 1, jardín de viento (KI-204) · **necesita Build** · va **después de fisica5 y fisica6**

Tamara (2026-12-07), en el campo de aire: «NADA DE LO QUE HAY ACÁ REACCIONA AL AIRE!!! Está todo tieso!». Pide que todo sea súper
responsivo, con muñecos y con joints de distintos tipos, y que se pueda jugar con viento y tirándoles cosas.
La parte 2 (bolos en la zona de tierra) está más abajo; se instala aparte y no depende de la parte 1.

## Por qué el viento no les llegaba (verificado en código y escena)
- **No es la masa, ni el kinematic, ni la capa.** En `Pradera.unity`, `WindField_Vane_*`, `WindField_Sock_*(_Tela)`, `WindField_Laundry_*`,
  las hojas y las cajas son dinámicas (`m_IsKinematic: 0`), de capa 0, sin flags estáticos y livianas (0,003 a 0,5 kg), con bisagras.
- **Es la geometría del chorro.** `MagicField` empuja solo lo que está dentro del chorro (`Gather` + `JetRadiusAt`). El radio es
  `Scale × 0,9 / Focus`, unos 0,2-0,4 m; se abre a lo sumo 2,5 veces con la dispersión y llega 1-6 m (`ConeLength`) desde el lienzo. El lienzo de
  la estación está a ~1,3 m de altura y apunta a la línea de las cajas (x ≈ 0). Lo que había quedaba afuera:
  - veletas a 1,6-1,9 m del eje y a 2,3 m de altura;
  - mangas a 4,4-4,8 m del eje y a 3,3 m;
  - ropa a 2,2-6,6 m a la izquierda y a ~1,5-2 m;
  - molino de fisica5 a 10 m y aro a 9 m, más allá del largo.
- Además, `WindDrag` empuja en el centro de masa: lo que gira sobre un eje que pasa cerca de su centro (un molinete) casi no recibe giro.

## Qué hace
- **`WindCatcher`** (componente nuevo, sin tocar `MagicField`): cada juguete toma el viento de los hechizos de Viento vivos
  (`MagicField.Active`) en cada una de sus **velas** y lo aplica ahí (`AddForceAtPosition`). Así giran los molinetes y las veletas,
  se inflan las mangas y flamean las telas.
  - Alcance generoso (`WindCatcherMath.JetCatch`): 3 veces el radio del chorro, nunca menos de 1,5 m, que crece con la distancia, y hasta 1,5 veces el largo.
  - Placas con cara (empujan por su normal: un aspa inclinada gira) o bultos.
  - Ganancia ×3 y tope de 45 m/s², como `MagicField`.
  - **Brisa suave con ráfagas** (2,2 m/s en promedio, la dirección vaga ±33°), así nada está tieso sin hechizos.
  - Lejos del jugador (> 35 m) no hace nada. Sin allocations.
- **`MapWindGarden`** (constructor nuevo, corre después de `MapWindToys`): le pone `WindCatcher` a lo que ya había (3 veletas, 2 mangas,
  5 prendas y las palas del molino de fisica5) y suma un juguete por tipo de articulación. Deja libre la línea de las cajas de los
  tutoriales (x de -1 a 1).

  | Juguete | Articulación | Dónde (local de WindField) |
  |---|---|---|
  | 2 muñecos de paja con blanco rojo | resorte en la base (`slerpDrive`, tentetieso) | (2,7; 3,4) y (-2,5; 8,4) |
  | 3 molinetes de papel | bisagra | (1,0; 3,7), (0,75; 4,7) al costado del chorro del atril; (2,2; 5,1) |
  | carillón de 5 tubos con badajo y vela | esférica limitada + `BellRinger` (vidrio liviano de Kenney) | (3,6; 3,2) |
  | péndulo: cadena de 4 eslabones y bola de 3 kg | cadena de esféricas | pórtico entre (2,7; 7,6) y (4,3; 7,6) |
  | aro colgante de 0,45 m con cintas | esférica con giro | mismo pórtico |
  | banderín de tela en 4 tramos | cadena de bisagras | (-1,9; 3,4) |
  | puerta de tablas | bisagra con resorte | (-2,3; 7,0) |
  | 6 piedras para tirar (0,8-2 kg) | — (`Movable`, `Respawnable`) | (1,3; 0,1), al lado de donde se para quien dibuja |
  | cartel «Jardín de viento» | — | (1,8; -0,2) |
- El molino de fisica5 se acerca de (-4,2; 10,2) a **(-3,8; 4,6)** y baja de 3,1 a **2,3 m**. Revisé las distancias: no toca la manga, la ropa
  ni la veleta 2.

## Instalar
`node Logs/tanda/fisica9/instalar.cjs` (desde la raíz). Revisa todo antes de escribir y, si algo falta, no toca nada:
- copia `WindCatcherMath.cs` y `WindCatcher.cs` → `Scripts/World/`, `WindCatcherMathTests.cs` → `Tests/EditMode/` y `MapWindGarden.cs` →
  `Editor/Map/`;
- agrega `MapWindGarden.Build(map, lit);` debajo de `MapWindToys.Build` en `MapBuilder.cs`;
- cambia la línea de constantes del molino en `MapWindToys.cs`;
- pega `smoke_jardin.cs.txt` en `HarnessPlaySmoke.cs`, antes del bloque `// --- KI-183`.
Exige fisica5 (`MapWindToys.cs`) y fisica6 (`BellRinger.cs`) ya instaladas. Lo probé en una copia: OK.

**Compilación fuera de Unity:** `node Logs/tanda/fisica9/compilar.mjs <scratch>`, con fisica6 agregada. Runtime, Editor (con el smoke pegado) y Tests dan OK.
- Ojo: con el árbol de trabajo de hoy, `HarnessPlaySmoke.cs` (líneas ~1283 y ~1382) usa `GrimoireScreen.Pause`, que ya no existe en
  `GrimoireScreen` (cambio en curso de otra sesión). Para compilar lo mío reemplacé esas dos líneas en una copia; no es de fisica9.

## Chequeos
1. Compilación limpia y EditMode `WindCatcherMathTests` (3).
2. `MapBuilder.Build()`: el log dice «[Viento] jardín de viento armado.» y ningún «falta … queda sin WindCatcher» (salvo que falte el molino).
3. Smoke: «KI-204: jardín de viento: la brisa los mueve, la ráfaga gira el molinete del costado, una piedra hamaca al muñeco y el carillón suena
   (catchers ≥ 25 …)». Corre a ×4, igual que fisica8, y tarda unos 3 s reales.
4. Capturas en Play, en el campo de viento: una sin hechizo (veletas y telas movidas por la brisa) y otra con una ráfaga del atril
   (`viento_jardin_brisa.png`, `viento_jardin_rafaga.png`).
- Si **la brisa no mueve** la veleta (veleta < 5°) ni el molinete: subir `breezeSpeed` (2,2 → 3,5) en `MapWindGarden.Catch`.
- Si **la ráfaga no gira** el molinete (válida True pero pocos rad): pasame el número; se sube la ganancia del molinete (3 → 6).
- Si da «ráfaga valida False», es el reconocimiento o el sentido del atril, no el jardín: avisame.
- Si **el muñeco no vuelve** (queda > 6°): subir `slerpDrive.positionSpring` 160 → 250. Si **ni se mueve** (< 6°): bajarlo a 110.
- Si los molinetes o las veletas **tiemblan o se disparan**: bajar `gain` (3 → 2).

## Docs (con la instalación)
- `Docs/KNOWN_ISSUES.md`, en `### KI-204`: «Hecho: el viento no llegaba a nada del campo de aire (el chorro mide 0,2-0,4 m de radio y los juguetes estaban a 1,6-6,6 m
  y a 2-3,3 m de alto). `WindCatcher` le da a cada juguete un alcance generoso, fuerza en sus velas y una brisa con ráfagas; jardín de viento con
  muñecos de resorte, molinetes, carillón, péndulo con cadena, aro colgante, banderín articulado, puerta con resorte y piedras para tirar.»
- `Docs/CHANGELOG.md`: «## 2026-12-07 — FÍSICAS (PC2): el campo de aire reacciona al viento (KI-204)» + «- `WindCatcher`: los juguetes toman el viento
  de los hechizos con alcance generoso, en cada vela, más una brisa suave. `MapWindGarden`: jardín de viento con un juguete por tipo de articulación
  y piedras para tirar; el molino se acerca. Tests `WindCatcherMathTests` y un chequeo de smoke. Necesita Build.»
- `Docs/GAME_DESIGN.md`, en el campo de viento: una línea con el jardín (si la sección lista los objetos).

## Mensaje de commit
```
Física: el campo de aire reacciona al viento (jardín de viento, KI-204)

Tamara: «nada de lo que hay acá reacciona al aire». El chorro de viento mide 0,2-0,4 m de
radio y veletas, mangas, ropa y molino quedaban afuera (a 1,6-10 m del eje y a 2-3,3 m de alto).
WindCatcher le da a cada juguete un alcance generoso, aplica la fuerza en sus velas (giran los
molinetes y las veletas) y suma una brisa suave con rafagas. MapWindGarden se lo pone a lo que
ya habia y agrega muñecos con resorte, molinetes, carillon, pendulo con cadena, aro colgante,
banderin articulado, puerta con resorte y piedras para tirar; el molino se acerca. Tests de
las cuentas y un chequeo de smoke. Necesita MapBuilder.Build().

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

---

# Parte 2 — bolos en el taller de piedra (KI-203) · **necesita Build** · va **con o después de info4**; no depende de la parte 1

Tamara (2026-12-07): se saca la rampa de troncos automática («unos cilindros que no se entiende para qué»). En su lugar, bolos con **dos ejercicios**:
1. **Bolos:** crear una piedra redonda con un hechizo de tierra y tirarla por la rampa para voltear los bolos.
2. **Desviar:** lo mismo, pero con una pared de tierra que desvía la piedra hacia otros bolos, fuera de la línea recta de la rampa.

## Sello de la «piedra redonda»
Ya existe: el **sigilo de tierra solo** (el ejercicio earth.rock, cartel «1 · Roca»). `RockSpell` arma un icosaedro subdividido apenas achatado,
de unas 80 caras, con un radio de 1,4 veces el anillo (~0,28 m y ~120 kg con el papel de siempre). Es casi redonda y se puede agarrar (E) y tirar.
Para que arranque sola sobre una plataforma plana, la cabecera de la rampa tiene un empujón suave (`RampKicker`). No hace falta un sello nuevo.

## Qué hace
- **`MapToys`** (reemplazo): `LogChute` pasa a `Bowling` (`Toy_Bowling`) y desaparece la rampa de troncos automática.
  - Misma rampa en el mismo lugar (local del taller: x 5,2 → 8,6, z 4,4).
  - Arriba: plataforma **plana** de 1,4 m con barandas a los costados y **escalera atrás**. Ahí va el papel del ejercicio 1.
  - Trigger `RampKicker` en la mitad de adelante de la plataforma: empuja hacia la rampa lo que pesa ≥ 5 kg y está quieto (3 m/s²). No empuja al jugador.
  - **Bolos A** (6, en triángulo) al pie de la rampa, en la línea recta: punta en (3,65; 4,4).
  - **Bolos B** (6) a donde rebota la roca en el muro del ejercicio 2, fuera de la línea recta: punta a 1,8 m del muro, hacia (≈4,7; 6,1).
  - **Un atril de papel acostado por ejercicio**, armado con `MapTutorialStations.BuildCustom(lit, estación, páginas, doneExternally: true)` de info4. Es el mismo sistema que los atriles del catálogo, pero sin entrar a `TutorialChallenges`, como pidió info-tutoriales:
    - tabla baja, guía ocre del sigilo tierra (oculta hasta 2 fallos), hojita en el parante, farolito y placa;
    - las páginas son `TutorialChallenge` armados en `MapToys`: `Site = "Toy_Bowling"`, `PaperFlat`, `Guided = false`, posiciones en el marco de la rampa. La Y va sobre el piso real, que para el 1 es la plataforma.
    - Ejercicio 1: estación `earth.bowl` (`TutStation_earth_bowl`, `TutCanvas_earth_bowl`), sobre la plataforma, con el sigilo de tierra solo.
    - Ejercicio 2: estación `earth.deflect` (`TutStation_earth_deflect`, `TutCanvas_earth_deflect`), en el piso al pie de la rampa, con tierra + dos columnas a 0° (`stone_wall`).
  - **El farolito de «hecho» de cada atril lo prenden los bolos**: `BowlingPins` guarda la guía y llama a `MarkDone(true)` al caer la mitad, y a `MarkDone(false)` con el reinicio del mundo. El sello correcto no prende nada ni cuenta como fallo.
  - Se arman dentro de `MapToys.Build`: a esa altura ya existen el sitio (`Toy_Bowling`, con sus colliders) y la plantilla `PaperCanvas`, y `MapTutorialStations.Build` no borra atriles ajenos.
  - Cartel «Bolos» en (6,0; 2,5) con una línea por ejercicio y sin dibujos. Reemplaza al de la rampa de troncos.
  - Constantes públicas para info-tutoriales: `BowlCanvasAt`/`BowlStandAt`, `DeflectCanvasAt`/`DeflectStandAt`, `WallCenter`/`WallNormal`, `PinsA`/`PinsB`.
- **`BowlingPins`:** un bolo cuenta como caído con más de 40° de inclinación o más de 0,35 m de corrimiento. Con la mitad caídos (3 de 6) se prende el farolito, que queda prendido hasta el reinicio del mundo.
  A los **6 s** del primer caído los bolos se vuelven a parar solos; el reinicio también los para y apaga el farolito. Revisa cada 0,2 s, sin allocations.
- **Geometría del ejercicio 2:** el muro de `stone_wall` en el piso nace 0,9 m adelante del papel, a lo ancho (`EarthShapes.Wall`, como mínimo 1,4 × 1,2 m).
  - Papel en el piso en (4,91; 4,95), mirando desde (5,54; 5,44): el muro queda en (4,2; 4,4), cruzado a 37,5°.
  - La roca que baja por -X rebota hacia +Z (apenas hacia +X) y pasa a 0,3 m de la piedra grande del costado, en (3,4; 5,6).
- `RollingFeeder`, `RollingFeederMath` y sus tests quedan en el código sin usar. Se pueden borrar después (con sus `.meta`).

## Coordinación con info-tutoriales
Usan `BuildCustom` y `TutorialPaperGuide.MarkDone`, que **llegan con info4 (la versión de hoy, con BuildCustom)**. Por eso la parte 2 va en el mismo turno que info4 o después;
`instalar.cjs` se niega a instalar si falta `BuildCustom`. Los ejercicios no van al catálogo `TutorialChallenges` y `HarnessTutorials` no los mide:
el 2 necesita dos lanzamientos, así que los verifica mi smoke.

## Instalar
`node Logs/tanda/fisica9/parte2/instalar.cjs` (desde la raíz). Revisa todo antes de escribir:
- copia `BowlingPinsMath.cs`, `BowlingPins.cs` y `RampKicker.cs` → `Scripts/World/`, y `BowlingPinsMathTests.cs` → `Tests/EditMode/`;
- **reemplaza** `Editor/Map/MapToys.cs` (la fogata no cambia);
- cambia en `HarnessPlaySmoke.cs` el bloque «KI-203: rampa de troncos» por el de bolos (`smoke_edits.cjs`).

Lo probé en una copia. `INFO4=<copias con info4.patch aplicado> node Logs/tanda/fisica9/compilar.mjs <scratch>` (parte 1 + parte 2 + fisica6 + info4) da OK
en Runtime, Editor (con los dos smokes) y Tests.

## Chequeos
1. Compilación limpia y EditMode `BowlingPinsMathTests` (2).
2. `MapBuilder.Build()`: existen `Map/Toys/Toy_Bowling`, `EarthPins_A` y `EarthPins_B`, y ya no está `Toy_LogChute`.
3. Smoke, tres líneas (corre a ×4):
   - «KI-203: atriles de los bolos (info4): guía ocre de tierra y placa en los dos (True), el farolito lo prenden los bolos (True) y el reinicio lo apaga (True)».
   - «KI-203: bolos: la roca rueda por la rampa y voltea los A (hecho True, ≥3/6, B quietos True), se paran solos (True) y con el muro va a los B (hecho True, ≥3/6)».
     Usa una esfera de 120 kg y una caja fija en lugar del muro: prueba la geometría.
   - «KI-203: bolos con el sello de verdad: … (True/True); … (True/True)». Dibuja tierra en el papel de arriba; después el muro abajo y otra roca.
     Si esta falla y la primera no, el problema es la roca facetada o el muro de verdad. Pasame la línea.
4. A mano, con el sello de verdad: subir, dibujar tierra en el papel de arriba y ver que la roca baja y voltea los A. Hacer el muro abajo y ver que la roca va a los B.
   Capturas: `bolos_rampa.png` y `bolos_muro.png`.
- Si la roca **no arranca** de la plataforma: subir `RampKicker.push` (3 → 6).
- Si el papel de arriba **no tiene hojita** o está gris: falta info4.
- Si con el muro **no llega a los B** (los pasa por el costado): pasame `bDown` y dónde quedó la roca; se ajusta `WallNormal` o la punta de los B.
- Si la roca de verdad **se traba en la rampa** (caras planas): avisame; se puede inclinar la plataforma o dar más empujón.

## Docs (con la instalación)
- `Docs/KNOWN_ISSUES.md`, en `### KI-203`: cambiar «rampa de troncos» por «bolos con dos ejercicios (roca por la rampa; muro de tierra que la desvía)».
- `Docs/CHANGELOG.md`: «## 2026-12-07 — FÍSICAS (PC2): bolos en el taller de piedra (KI-203)» + «- Se saca la rampa de troncos automática. Bolos: una roca de
  tierra rueda por la rampa y voltea seis bolos; con un muro de tierra se desvía hacia otros seis. Farolito de «hecho» por grupo; se paran solos a los 6 s
  o con el reinicio. `BowlingPins`, `RampKicker`, tests `BowlingPinsMathTests` y chequeo de smoke. Necesita Build.»

## Mensaje de commit
```
Física: bolos en el taller de piedra en lugar de la rampa de troncos (KI-203)

Tamara: que se entienda para qué está. Dos ejercicios: una roca de tierra (el sigilo solo)
rueda por la rampa y voltea seis bolos; un muro de tierra al pie la desvia hacia otros seis.
La plataforma de arriba es plana, con escalera y un empujon suave hacia la rampa (RampKicker).
BowlingPins cuenta los caidos, prende el farolito de «hecho» y los vuelve a parar a los 6 s o
con el reinicio. Se va la rampa de troncos automatica. Tests y chequeo de smoke. Necesita
MapBuilder.Build().

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
