# Tanda: hud-ui4 (chuleta del modo manos con los gestos de manos4)

Sesión hud-ui (PC2), 2026-12-07. **Orden: hud-ui2 → manos2 → manos3 → hud-ui3 → manos4 → hud-ui4.** Solo parches chicos sobre los
archivos de hud-ui2/3. No toca escenas ni assets. Sin Build.

## Qué cambia

Hasta ahora, con las manos rastreadas la chuleta no mostraba renglones. Con los gestos de manos4 (se toca con el índice de la otra
mano, del lado del dorso), cada renglón va en la mano que se toca:
- **Mano izquierda:** «[tocar] Tocá esta muñeca: deshacer» (después del primer trazo, con herramienta) y «[palma] Juntá y separá las
  palmas: grimorio».
- **Mano derecha:** «[tocar] Tocá esta muñeca: recargar · mantener: cambiar tinta» (cuando la pluma se queda sin tinta, primero) y
  «[tocar] Tocá este dorso: otro objeto · mantener: arrojar».
- Se apagan igual, con 2 usos con éxito, contados aparte para el modo manos. Los gestos disparan las mismas entradas que los botones,
  así que los avisos de acción y el contador salen solos.
- No incluye dibujar, agarrar ni la vista de frente con el marco de los dedos: no tengo confirmado cómo se cuentan en modo manos.

## Compila fuera de Unity

`node Logs/tanda/hud-ui4/compilar_hud4.mjs <scratch>` (árbol actual + hud-ui2 + hud-ui3 + hud-ui4) → **Runtime, Editor y
Tests.EditMode OK** (última corrida). Las filas del modo manos además corridas con dotnet: OK.

## Parches (pares `rep`)

- `parche_hintmath.txt` → `Assets/_Project/Scripts/Player/ControlHintMath.cs` (textos y `BuildHandRows`)
- `parche_worldhud.txt` → `Assets/_Project/Scripts/Player/VrWorldHud.cs` (usa `BuildHandRows` con las manos rastreadas)
- `parche_tests_hint.txt` → `Assets/_Project/Tests/EditMode/ControlHintMathTests.cs` (+1 test)

## Chequeos

- EditMode: `ControlHintMathTests` (7) + la corrida completa.
- Quest con las manos: mirar la mano izquierda → «Juntá y separá las palmas: grimorio»; hacerlo 2 veces → se va.

## Línea para `Docs/CHANGELOG.md`

«**VR manos: chuleta con gestos.** Con las manos rastreadas, el cartel de cada mano dice qué tocar (muñeca, dorso, palmas) para deshacer,
recargar, cambiar de objeto y abrir el grimorio; se apaga con 2 usos.»

## Commit

Pathspec: mis hunks de los 3 archivos de arriba.

```
VR manos: la chuleta muestra los gestos (tocar muñeca o dorso, juntar las palmas)

Con las manos rastreadas, cada mano dice qué tocar para deshacer, recargar, cambiar de objeto y abrir el grimorio (gestos de manos4);
se apagan con 2 usos, contados aparte del modo mandos.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
