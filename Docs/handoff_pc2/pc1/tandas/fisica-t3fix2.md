# Tanda: fisica-t3fix2 (los 4 de física que fallan en la tanda 4) · **necesita Build** (solo por los faroles; el resto no)

Diagnóstico leyendo el código, sin repetir pruebas. Nada está en `Assets/`. Va sobre fisica-t3fix (f4d36ab2), que ya entró.

## Diagnóstico y arreglo
| Fallo | Por qué | Arreglo |
|---|---|---|
| Barquitos: «inclinación > 30° después del empujón» | `WaterVolume` empuja en el **centro de masa**, sin par. Bajar el centro de masa no endereza nada: el barco flota inclinado como quede. | `BoatKeel` (runtime): resorte angular hacia arriba mientras el barco está en el agua (pivote a ≤ 0,3 m sobre el nivel del lago). Fuerza 40, freno 6 (ζ ≈ 0,5): un golpe de 6 rad/s llega a ~45° y queda derecho en < 3 s. Dado vuelta usa el eje de la quilla, así no se traba boca abajo. En la mano, en tierra o kinemático no actúa. |
| Aro: «pasadas 0, sonda 7,9 m» | La sonda cruzó y los eventos del trigger no contaron. No dependo más de ellos. | `RingCounter` (runtime): cada paso de física consulta una caja del tamaño del hueco y 0,8 m de hondo (`OverlapBoxNonAlloc`, sin allocations). Anota de qué lado entró cada cuerpo (hasta 8) y cuenta cuando sale del otro. A 6 m/s la sonda queda adentro ~6 pasos. |
| Molino: «giro 0,8 rad/s, balde 0» | El par es chico: el balde sube solo con giro > ~1,04 rad/s. | `Windmill` (runtime): par por metro **400 → 4000**. El campo se renombra a `spinTorquePerMeter` para que el valor viejo guardado en la escena no lo pise (sin Build). Seguro: Unity limita el rotor a 7 rad/s (`maxAngularVelocity`), así que no se dispara; con el empuje del smoke llega al tope y el balde sube ~0,8 m/s. |
| Farol: «se hamaca 0,00 m, vuelve False» | Con el arrastre nuevo no se movía y después quedaba corrido. No lo pude asegurar leyendo. | **Apagado**: `MapTowerJoints` ya no convierte los faroles en péndulo; quedan fijos como antes de fisica6. La campana sigue. Para volver: descomentar una línea. *Necesita Build.* |

## Qué cambia
- `Scripts/World/BoatKeel.cs`, `RingCounter.cs`, `Windmill.cs` (runtime; sirven sin Build).
- `Editor/Map/MapTowerJoints.cs` (faroles fijos; con Build).
- Smoke (`smoke_edits.cjs`): el bloque del farol pasa a «la campana suena al hamacarla y los faroles colgados quedan fijos» (sin Rigidbody). Barquitos, aro y molino no cambian.

## Instalar
`node Logs/tanda/fisica-t3fix2/instalar.cjs` (desde la raíz).
- Primero edita el smoke (falla sin escribir; la segunda corrida no hace nada), después copia los 4 archivos.
- Después: **Build del mapa** (si no, la escena todavía tiene los faroles-péndulo y el chequeo del farol da «fijos False»).

## Chequeos
1. Compilación: Runtime, Editor (con el smoke editado) y Tests compilan bien fuera de Unity sobre HEAD c3732994 (`node Logs/tanda/fisica-t3fix2/compilar.mjs <scratch> --head`, con `HPS=<copia editada>`).
2. EditMode: los de antes (no hay lógica pura nueva: la de pasar por el aro ya estaba en `WindToysMath.PassedThrough`, con test).
3. Smoke esperado:
   - barquitos «altura ≈ -1,38, … vuelve True» y se enderezan (< 30°);
   - aro «pasadas 1, cero True, sonda ~6-8 m»;
   - molino «giro > 1 (hasta 7), balde > 0,3»;
   - torre «la campana suena (True) y los faroles quedan fijos (True)».

## Si algo sigue fallando
- **Barquitos** todavía inclinados: subir `rightingStrength` a 80 en `BoatKeel`. No rompen nada.
- **Aro** con pasadas 0: apagar la cuenta sacando el componente es tocar escena; mejor avisame. No rompe nada.
- **Molino** con giro < 1: avisame el número. Quieto no rompe nada.

## Docs
- `Docs/CHANGELOG.md`: «- fisica-t3fix2: los barquitos se enderezan solos en el agua; el aro cuenta las pasadas sin depender de los eventos del trigger; el molino gira con más fuerza (el balde sube); los faroles colgados de la torre vuelven a ser fijos (la campana sigue).»
- `Docs/KNOWN_ISSUES.md`: sumar a la nota de `WaterVolume`: «además empuja en el centro de masa, sin par: lo que flota no se endereza solo (barquitos: resorte en `BoatKeel`).»

## Mensaje de commit
```
Física: arreglos de la tanda 4 (barquitos, aro, molino y faroles)

Barquitos: un resorte angular los endereza mientras flotan (WaterVolume empuja en el centro
de masa y no daba par). Aro: cuenta con OverlapBox en cada paso de fisica, sin depender de los
eventos del trigger. Molino: par por metro 400 -> 4000 (campo renombrado para que no lo pise la
escena; Unity limita el rotor a 7 rad/s). Faroles colgados: pendulo apagado, quedan fijos; la
campana sigue. Smoke: el chequeo de la torre mira la campana y que los faroles queden fijos.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
