---
tags: [doc, plan, tutoriales]
---
# Tutorialcitos de los juguetes (aprobado por Tamara, 2026-12-07)

Tamara pidió «tutorialcitos y zonas para experimentar», con juguetes **sin objetivo**. Física armó 7 juguetes (`Logs/tanda/fisica2.md` a `fisica6.md`).
Un tutorialcito corto por juguete. **Aprobado por Tamara el 2026-12-07**, con los lugares que confirmó física. Código: `TutorialChallenges` (entradas `toy.*`, `Toy = true`) y `MapTutorialStations` (atril sin farolito, línea «Probá» y cartelito de la campana).

## Cómo es un tutorialcito de juguete

Es un atril de práctica como los de las zonas (`MapTutorialStations`), con tres diferencias:

1. **Sin «hecho»:** no tiene farolito de logro ni cuenta como ejercicio. La respuesta es el juguete mismo (el molino gira, el barco navega).
2. **Sello a la vista:** el sello va dibujado en el cartel del atril, con ícono y una línea («Probá: …»), igual que en las zonas (I2 del plan de información).
   La plantilla fantasma sobre el papel aparece después de 2 lanzamientos fallidos, como en las zonas.
3. **Papel apuntado al juguete:** el papel ya mira al juguete; si el jugador lo gira, prueba otra cosa. El harness lo mide igual (el sello sale y el juguete
   reacciona) para saber que funciona, pero eso no se le muestra al jugador.

En código: un campo `Toy = true` en `TutorialChallenge`. MapTutorialStations no le pone farolito ni lo suma al progreso. HarnessTutorials lo mide igual.

## Un tutorialcito por juguete

Solo sellos que el jugador ya conoce al llegar: los iniciales (Ráfaga, Chorro de agua) o los del libro de su zona.

| Juguete | Dónde | Sello que propone el cartel | Qué pasa | Otras cosas para probar (segunda línea, opcional) |
|---|---|---|---|---|
| Puente colgante | arroyo de la cascada | **Ráfaga** (viento + 2 columnas), inicial | El puente se hamaca | Una roca (tierra) lo carga; si es pesada, lo corta. El reinicio lo rearma |
| Rampa de troncos | taller de piedra | **Muro de piedra** (tierra + 2 columnas), libro de tierra | El muro frena o desvía el tronco | Una estaca (tierra + 1 columna) lo hace saltar |
| Fogata con farolitos | campo de fuego | **Llama pequeña** (fuego + 1 columna) o solo el sigilo de fuego | La leña prende y los farolitos suben con el aire caliente | Ráfaga la aviva, Chorro de agua la apaga |
| Barquitos | lago, frente al laboratorio | **Ráfaga**, inicial | El viento llena la vela y el barco navega | El Chorro de agua también los empuja; el fuego los quema |
| Aro que cuenta | campo de viento | **Ráfaga** hacia una caja liviana | La caja pasa por el aro y se prende una cuenta | Se puede soplar cualquier cosa liviana |
| Molino | campo de viento | **Ráfaga** hacia las palas | El molino gira y sube el balde | Si dejás de soplar, el balde baja solo |
| Faroles y campana | torre, planta baja | **Sin atril**: un cartelito con ícono de mano + «empujala» y, más chico, «o soplala con Ráfaga» | La campana suena y los faroles se hamacan | La torre es de los tutoriales de la torre (KI-169): no se suma un atril de práctica ahí |

El cartel de la rampa ya lo corrigió física: «muro de piedra (tierra + dos columnas)».

## Lugares (confirmados con física, 2026-12-07)

Locales al marco de cada sitio (+Z = frente), con el papel a 1,3 m (KI-198) salvo que vaya acostado. Puente y barcos, en coordenadas de mundo.

| Juguete | Atril (papel) | Se para el jugador | Apunta a | Cuidado |
|---|---|---|---|---|
| Puente | mundo ≈ (−47,2; −28,2), orilla A, de costado | detrás del papel, lejos del puente | centro del cruce (−50,95; −23,98) | anclaje A en (−49,30; −27,28) + escalón de 0,9 m |
| Rampa | `EarthWorkshop` (5,2; 0,03; 2,6), papel acostado | (5,2; 0; 1,8) | arriba | el tronco ocupa z 3,9..4,9; a medir si el muro le corta el camino (si no, papel parado apuntando a (5,2; 4,4)) |
| Fogata | `FireField` (1,4; 1,3; −0,6) | (1,9; 0; 0,2) | el pozo (0; −2) | aire caliente de 0,8 m de radio; farolitos en x 2,8..3,1, z −2,75..−3,12 |
| Barquitos | mundo ≈ (−24,3; −32,2), en la orilla al costado del laboratorio | detrás del papel | los barcos (desde WaterLab hacia (−0,64; 0,77)) | misma cuenta que `MapBoats` |
| Aro | `WindField` (1,8; 1,3; 7,0) | (2,3; 0; 6,3) | la caja C (0; 6,5) rumbo al aro (0; 9) | no tapar la línea centro → aro; a medir si de costado la caja entra |
| Molino | `WindField` (−5,6; 1,3; 8,6) | (−6,1; 0; 8,0) | el rotor (−4,2; 10,2) | el balde está del lado +x local del poste |
| Torre | cartelito junto a la campana, Polar(4,3 m; 298°), boca a 2,55 m | — | — | faroles en Polar(2,3; 330°) y (2,3; 210°) |

Los lugares marcados «a medir» los decide HarnessTutorials: si el sello no hace reaccionar al juguete desde ahí, se corre el atril antes del Build.

## Fuera de esta propuesta

- Desafíos con premio: no hay ninguno (pedido de Tamara).
- El diseño de `TutorialChallenges` para los ejercicios que ya existen no cambia: solo se suman 6 entradas `Toy`.
- Va en una tanda **después** de fisica2..6 y necesita Build.
