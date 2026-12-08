# Tanda: verbos 2 — R-36 billowing sobre una columna es un nubarrón

**Todavía NO está aplicada**: va después de verbos1 (usa `plan.Billow` de `ResolveVerbs` y toca los mismos archivos). Cuando
verbos1 esté commiteado:
```
node Logs/tanda/verbos2_apply.cjs
node Logs/tanda/verbos2_docs.cjs
```
Probado en seco sobre copias de hoy (fase 3 + verbos1 + verbos2) y compilado fuera de Unity: Runtime, Editor y Tests OK.
No necesita Build del mapa.

## Qué hace
R-36 (`plan/forms.ts` isThunderhead, `VERB_TUNING.thunderhead` y `COLUMN_CROWN` de la referencia): billowing con una columna
parada propia (no aguja R-34, no toda dispersión R-33) es `PlanPrimitive.Thunderhead` (nota `thunderhead`).
- La nube (`Sign_Billowing`) se para en la copa de la columna, a 1,1 del largo del chorro sobre su eje, un cuarto más ancha y
  con 0,6 de su alimento. Llueve (`Sign_Thunderhead_Rain`, 1,8 × una lluvia base propia, `CloudRainRate`).
- Antes la nube contaba como «signo con forma propia» y apagaba el chorro: con columna + billowing no se veía la columna.
  Ahora, si es nubarrón, la columna se dibuja.
- La física no cambia (la nube sigue aliviando el peso como antes). El flag viaja por red dentro de `Primitives`.

## Archivos
`Scripts/Compiler/SpellPlan.cs`, `Scripts/Compiler/PlanResolver.cs`, `Scripts/Output/PlanFormLook.cs`,
`Scripts/Output/SpellManifestation.cs`, `Tests/EditMode/PlanTests.cs`; docs `CHANGELOG`, `REFERENCE`. Sin archivos nuevos.

## Chequeos
1. Compilación limpia.
2. EditMode: 4 nuevos en `PlanTests` (`BillowingOverAStandingColumn_IsAThunderhead`, `BillowingAlone_IsJustACloud`,
   `BillowingOverALance_IsNoThunderhead`, `ThunderheadStandsOnTheColumnsCrown`).
3. Smoke: sin FAIL nuevos.
4. Captura en Play si se puede: agua con dos columnas enfrentadas + billowing → chorro que sube con una nube arriba que llueve.
   La cantidad de lluvia (`CloudRainRate` 70) es un valor a ojo.

## Commit
```
node Logs/tanda/verbos2_stage.mjs
git diff --cached --stat        # 7 archivos
git commit -F Logs/tanda/verbos2_commit.txt
```
