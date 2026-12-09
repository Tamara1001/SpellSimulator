# bolos16 — el ejercicio 2 de los bolos va al camino real de la roca

Pedido: Tamara aprobó la opción 1 del plan de smoke16-fisica:

> mover los B, el muro y su papel al camino real de la roca, del lado donde no está la caja del taller

Es un patch aparte, encima de smoke16-fisica, que ya está en main (`df28d5da`).

- **Toca:** un archivo, `Editor/Map/MapToys.cs`, y agrega un test.
- **Smoke:** el chequeo no cambia. Lee `MapToys.WallCenter` y `WallNormal`, así que la caja de prueba va sola al lugar nuevo.
- **Necesita regenerar el mapa** (`MapBuilder.Build`): el muro, el papel y los bolos B se arman ahí.
- **Compilación** fuera de Unity contra origin/main `45ff2f04`: Runtime, Editor y Tests.EditMode dan OK.
- **Sin Play ni Build.**

## Qué cambia (local del taller de piedra; +X hacia la rampa, la roca baja hacia −X por z = 4,4)

| | Antes (lado +Z) | Ahora (lado −Z) |
|---|---|---|
| Centro del muro | (4,2; 4,4) | (4,2; 4,4), igual |
| Normal del muro | (0,79; 0,61) | (0,79; −0,61), espejada |
| Papel del ejercicio 2 | (4,91; 4,95) | (4,91; 3,85) |
| Donde se para quien dibuja | (5,54; 5,44) | (5,55; 3,36) |
| Bolos B, punta y dirección | (4,65; 6,14) hacia el «rebote en espejo» (0,25; 0,97) | (4,45; 2,50) hacia −Z |

- El papel y la parada ya no se escriben a mano. Salen de la normal del muro con `OnWallAxis`:
  - el papel a 0,9 m del muro (`WallFromCanvas`);
  - la parada 0,8 m más atrás (`StandFromCanvas`).
- Así el muro de verdad nace donde el smoke pone su caja. `EarthShapes.Wall` lo levanta en `origen + adelante · 0,9`, y el adelante del papel acostado va de la parada hacia el papel.
- El cartel «2 · Abajo: un muro que la desvíe hacia los otros bolos» sigue valiendo.
- **Cómo se ve y se juega:**
  - el papel y el muro pasan al otro lado de la rampa;
  - quien dibuja queda entre la rampa y el papel de la canaleta;
  - los B quedan delante del cartel del taller.

## Por qué ahí (simulación sin Play)

La física se midió en una **escena de previsualización** (`EditorSceneManager.NewPreviewScene`):

- tiene su propia física, se simula a mano en pasos de 0,02 s y no entra en Play;
- Pradera quedó igual: la escena no quedó marcada como modificada, antes y después de cada corrida;
- el script está en `Logs/tanda/bolos16/simular-bolos.cs` y se pega en `Unity_RunCommand`.

Qué copia la simulación:

- los colliders del mapa alrededor del taller: terreno, rampa, barandas, carteles, caja, murito de crush y atriles;
- los bolos con su collider convexo, 1,5 kg;
- la caja de prueba del smoke, de 1,6 × 1,4 × 0,42;
- la roca del smoke: esfera de radio 0,28 y 120 kg, sobre el papel de arriba;
- el empujón del `RampKicker`.

**Calibración contra lo que vio la PC1:**

- **Recta:** voltea los 6 A.
- **Muro y B de antes:** la roca resbala por la cara del muro hacia +Z y se queda contra la caja del taller. Da 0 de 6 B, igual que el «1/6» de la corrida.

**Hallazgo:** con el material por defecto (rebote 0) la roca nunca sale en espejo.

- En el lado −Z resbala por la cara y baja casi derecho hacia −Z, por x ≈ 4,3–4,6.
- Ahí no hay nada en el camino: el cartel del taller queda a la izquierda y el papel de la canaleta a la derecha.

**Resultado con el muro elegido**, girado de −6° a +6° para cubrir la diferencia con el muro de piedras de verdad:

| Giro del muro | −6° | −3° | 0° | +3° | +6° |
|---|---|---|---|---|---|
| B volteados (de 6), a los 8 s | 6 | 4 | 4 | 5 | 5 |
| Primer B caído | 3,6 s | 3,8 s | 4,0 s | 4,2 s | 5,6 s |

`BowlingPins.Done` pide 3 de 6, y el smoke espera 8 s con la caja y 10 s con el sello. Con el muro en (4,25; 4,4) también da de 4 a 6 en todos los giros.

**Lugares descartados:**

- **Muro en (4,3; 4,4):** voltea de 4 a 6 B, pero el papel se mete bajo el pie de la rampa.
- **Muro más abajo en Z, en (4,2–4,4; 3,85–4,0)**, buscando dejar el papel lejos de la rampa:
  - el muro pisa el cartel del taller (`Sign_EarthShop_4`);
  - quien dibuja queda sobre el papel de la canaleta;
  - la roca se frena: 0 B.
- **Normal a 53–60°:** la roca se queda trabada contra el muro.

**Holguras medidas** (OverlapBox y raycasts en la escena, solo lectura):

- **Muro:** no pisa nada. Una punta queda a 0,64 m de la caja del taller.
- **Bolos B:** no tocan el cartel ni el papel de la canaleta. Están a 1,9 m de la línea recta, así que **«B quietos»** ya no puede fallar porque la roca o los A los toquen.
- **Papel:** la esquina más cercana a la rampa queda sobre el borde del piso de la rampa, que ahí sobresale 4 cm del terreno. El papel mide 0,19 de alto, así que queda al ras, no debajo.
- **Parada:** a 0,3 m de la baranda baja de la rampa.

## «Bolos con el sello» con atriles14 (ya en main)

Revisado en el código, sin Play:

- **Roca (A):** el sello «tierra» solo, sin dirección, no lanza la roca (`RockSpell.LaunchDirection` se usa solo con `plan.Directed`). La roca nace encima del papel de arriba y la empuja el `RampKicker`.
  - Con atriles14, `OriginCollisionGuard` hace que la roca no choque con el papel ni con su atril mientras siga encimada.
  - Eso era la hipótesis del «A False»: la roca quedaba apoyada en su propio papel o atril.
  - **Debería pasar.** Falta confirmarlo en la PC1.
- **Muro (B):** el muro de verdad está hecho de piezas, no es una caja. `RockMath.WallRocks` da 2 piezas para el muro más chico (1,4 m), cada una de 0,43 m, con un hueco de 0,27 m en el centro y ±10° de giro al azar.
  - La roca (al menos 0,56 m de diámetro) no pasa por el hueco.
  - Toca la pieza del lado +Z, unos 0,2 m del centro, y resbala hacia −Z por encima del hueco.
  - El borde de la segunda pieza puede frenarla o desviarla. La simulación con caja no lo cubre.
  - **Riesgo:** si en la PC1 da «hecho False» solo con el sello, lo siguiente es medir esa corrida. No lo toqué sin datos.

## Archivos

- `bolos16/parches.cjs`: reemplazos exactos en `MapToys.cs`.
  - Constantes nuevas y `OnWallAxis`.
  - Los B por `PinsBApex` y `PinsBAlong`.
  - Fuera el cálculo del rebote en espejo.
- `bolos16/Tests/EditMode/Bolos16Tests.cs`, con 4 tests:
  - el papel y la parada están sobre la normal del muro (0,9 y 0,8 m);
  - el muro queda del lado −Z, lejos de la caja del taller (el de antes falla este test);
  - el papel no se mete bajo la rampa;
  - los B están en el camino de la roca y lejos de la línea recta.
- `bolos16/instalar.cjs`: corta si falta smoke16-fisica o si `MapToys.cs` tiene cambios. Prueba todos los parches antes de escribir.
- `bolos16/compilar.mjs <dirScratch> [commit]`: copia origin/main, aplica smoke16 solo si todavía no está y compila los tres assemblies.
- `bolos16/simular-bolos.cs`: la simulación de arriba.

## PC1

1. `node Logs/tanda/bolos16/instalar.cjs`, compilar y correr los tests EditMode (`Bolos16Tests`).
2. **Regenerar el mapa** (`MapBuilder.Build`).
3. Play Smoke. Tienen que pasar las tres líneas KI-203:
   - «bolos: … B quietos True … con el muro va a los B (hecho True)»;
   - «bolos con el sello de verdad: … (True/True); … (True/True)»;
   - «atriles de los bolos».

   Si «con el sello» da `realB` False, anotar cuántos B cayeron y dónde quedó la roca.
4. A mano: el papel del ejercicio 2 y su atril quedan junto al pie de la rampa, del lado de la canaleta, sin quedar debajo de la rampa. Los B quedan delante del cartel del taller.
