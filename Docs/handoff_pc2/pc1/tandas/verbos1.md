# Tanda: verbos 1 — R-27 crush invertido re-forma, y efectos de signos por red (KI-212)

**Todavía NO está aplicada al working tree**: toca archivos de reconocimiento3 (fase 3), que entra en la tanda 3. Cuando
reconocimiento3 esté commiteado:
```
node Logs/tanda/verbos1_apply.cjs
node Logs/tanda/verbos1_docs.cjs
```
Probado en seco sobre copias del working tree de hoy (con la fase 3) y compilado fuera de Unity con esas copias: Runtime,
Editor y Tests OK. No necesita Build del mapa.

## Qué hace
- **R-27** (`plan/verbs.ts`, `cast/score/tracks/verbs.ts` de la referencia): crush con convergencia negativa (dibujado hacia
  afuera, una «M» en vez de una «W») va a `SpellPlan.Reform` en vez de `Crush`. Con tierra, `MeshBreaker.Reform` cierra los
  cortes del registro que tocan la esfera: las estructuras vuelven enteras y se recortan solo con los cortes de afuera, con
  polvo como la regeneración. Al terminar el cuerpo del hechizo el anfitrión los vuelve a cortar (los clientes los reciben
  por `fx.cut`). Partículas `Sign_Reform` (granos que vuelven) y `Sign_Reform_Lump` (terrón que se sostiene).
- **KI-212**: el codec no mandaba `Crush`, `Billow`, `Collection`, etc. y la fusión los perdía. `PlanResolver.ResolveVerbs`
  los rearma desde las lecturas de signos (que sí viajan) al decodificar y al fusionar. El formato no cambia.

## Archivos
`Scripts/Compiler/SpellPlan.cs`, `Scripts/Compiler/PlanResolver.cs`, `Scripts/Net/World/SpellIRCodec.cs`,
`Scripts/Casting/SpellFusion.cs`, `Scripts/World/MeshBreaker.cs`, `Scripts/Output/MagicField.cs`,
`Scripts/Output/SpellManifestation.cs`, `Scripts/Output/PlanFormLook.cs`, `Tests/EditMode/SignEffectsTests.cs`,
`Tests/EditMode/SpellIRCodecTests.cs`, `Tests/EditMode/SpellFusionTests.cs`, **nuevo** `Tests/EditMode/LearnedSealPlanTests.cs`
(el apply lo copia de `Logs/tanda/`; su `.meta` la crea Unity al importarlo); docs `CHANGELOG`, `REFERENCE`,
`KNOWN_ISSUES` (KI-212: si ya lo usó otra sesión, renumerar en `verbos1_docs.cjs` y en el CHANGELOG), `GAME_DESIGN`.
Un archivo nuevo (con su `.meta`).

## Chequeos
1. Compilación limpia.
2. EditMode completo. Nuevos: `SignEffectsTests` (`CrushHaciaAdentro_Rompe`, `CrushHaciaAfuera_ReForma_R27`,
   `CrushDeCostado_NoMiraParaNingunLado_YRompe`, `CrushInvertido_SiguePagandoPotencia`, `ReForma_CierraSoloLosCortesQueToca`),
   `SpellIRCodecTests.RoundTrip_RebuildsSignEffectsFromTheReadings`, `SpellFusionTests.Merge_KeepsTheSignEffectsOfBothSeals`,
   `LearnedSealPlanTests` (3: los hechizos aprendidos y los retos ofrecidos no cambian de plan; el crush del archivo rompe).
   Fuera de Unity ya comparé los 47 planes antes y después de verbos 1 y 2: idénticos.
3. **Torre: la piedra de la puerta se sigue rompiendo** (`HarnessTutorials` `tower.stone` y/o `HarnessSpellTest` «piedra+crush»).
   Es el riesgo de esta tanda: si el modelo leyera el crush dibujado normal como dado vuelta, sería re-forma y no rompería.
4. Smoke: sin FAIL nuevos.
5. Si se puede, en Play: tierra + crush rompe una pared; tierra + crush dibujado al revés (M) cerca del hueco lo cierra con
   polvo, el terrón se sostiene y al soltar la pared se vuelve a romper.

## Commit
```
node Logs/tanda/verbos1_stage.mjs
git diff --cached --stat        # 17 archivos (15 + el test nuevo y su .meta; abrir Unity antes para que cree la .meta)
git commit -F Logs/tanda/verbos1_commit.txt
```
(El stage arma cada archivo como HEAD + mis scripts y avisa si el disco no coincide; aborta si el índice tiene cosas.)
