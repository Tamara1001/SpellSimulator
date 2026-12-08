# Tanda: ambiente 8 — test de los papeles con cuadros largos (sesión ambiente-vivo)

Falla `AmbientFloatMathTests.Step_IgualConCuadrosLargos_YConTope`: espera 2,056 ± 0,02 y da 2,005.

**Está mal el test, no la cuenta.**

- El test compara 60 cuadros de 1/60 s, o sea **1 s**, contra 6 cuadros de 0,1 s, o sea **0,6 s**. Son tiempos distintos.
- `AmbientFloatMath.Step` es un suavizado exponencial exacto: con el mismo tiempo total da lo mismo con cualquier dt. Lo dice su comentario, y la cuenta lo confirma.
- Objetivo: `Target(0,8, right)` = (2; 0,5; 0), de largo 2,0616. Con PushRate 6:
  - en 1 s: 2,0616 · (1 − e^(−6)) = **2,0565**, lo que espera el test;
  - en 0,6 s: 2,0616 · (1 − e^(−3,6)) = **2,005**, lo que da.
- El tope (`MaxOffset`) no tiene nada que ver: ahí el largo está lejos de 3 m.
- El error es mío, de ambiente 6. Ninguna tanda posterior lo tocó.

**Arreglo:** los cuadros largos pasan a ser 10 de 0,1 s, el mismo segundo. Así coarse = fine = 2,0565 (con dt exacto la diferencia es ~0). No cambia nada del juego.

Compilado fuera de Unity contra HEAD 6a7e951e (`node Logs/tanda/compilar_prueba.mjs <scratch> --head`): Runtime, Editor y Tests sin errores.

## Archivos

- `Assets/_Project/Tests/EditMode/AmbientFloatMathTests.cs`: se le aplica `Logs/tanda/ambiente8/parche_test.txt`, que es un solo reemplazo.

## Pasos

1. Aplicar el parche:
   ```
   node Logs/tanda/ambiente/apply_pairs.mjs Logs/tanda/ambiente8/parche_test.txt Assets/_Project/Tests/EditMode/AmbientFloatMathTests.cs
   ```
   Debe decir `ok 1 reemplazos`.
2. Compilación limpia. Correr **solo**:
   - **Test Runner (EditMode):** filtro `AmbientFloatMathTests`. Son 5 tests y tienen que dar verdes.
   - **Por línea de comando:** `-runTests -testPlatform EditMode -testFilter SpellSimulator.Tests.EditMode.AmbientFloatMathTests`.

## Commit (pathspec)

```
git add Assets/_Project/Tests/EditMode/AmbientFloatMathTests.cs
git commit -m "Tests: los cuadros largos del suavizado de los papeles cubren el mismo segundo (AmbientFloatMathTests)" -m "Step_IgualConCuadrosLargos_YConTope comparaba 1 s (60 x 1/60) con 0,6 s (6 x 0,1): daba 2,005 contra 2,056. AmbientFloatMath.Step es exacto con cualquier dt; ahora son 10 cuadros de 0,1 s. Sin cambios en el juego." -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

No hace falta entrada en el CHANGELOG: es solo un test.
