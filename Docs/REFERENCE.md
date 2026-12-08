---
tags: [doc, referencia]
---
# Proyecto de referencia: wha-spell-simulator

- Ruta local (convención): carpeta hermana `../wha-spell-simulator` (la ruta se guarda en EditorPrefs al sincronizar) · repo: https://github.com/cosykid/wha-spell-simulator
- Stack: SvelteKit + TypeScript, `onnxruntime-web`, Postgres (muestras), PyTorch (entrenamiento).
- Fan project de *Witch Hat Atelier*; SpellSimulator porta su pipeline a Unity/VR.
- Último pull: **2026-12-07** (`73606bf` → `4487ec5`, 3 commits: PRs #110, #111 y #112). Antes: 2026-10-07 (`9a125ec` → `73606bf`). Para actualizar: `git pull --ff-only` en esa carpeta
  y luego **SpellSimulator > Dictionary > Sync From Reference** en Unity.

## Mapa referencia → Unity

| Referencia (TS) | Unity (C#) | Estado |
|---|---|---|
| `src/lib/parser/rings/` | `Parsing/RingDetector` | Simplificado: ajuste Kasa + cobertura angular (96 bins), sin topología |
| `src/lib/parser/layerMapper.ts`, `coordinateNormalizer.ts` | `Parsing/RingLayers`, `SymbolCandidate` | Fiel (umbrales y métricas iguales) |
| `src/lib/parser/grouping/{affinity,candidates}.ts` | `Parsing/StrokeGrouper` | Simplificado (KI-020): radial + union-find. Es el camino activo |
| `src/lib/parser/grouping/{components,hypotheses,groupValue,partition,decomposition}.ts` | `Parsing/PartitionGrouper` | Portado, medido y **apagado** (`RecognitionOptions.Partition`; la variante propia `Arbitrate` suma 10 sellos pero cuesta 4 veces más) |
| `src/lib/parser/recognition/decompositionScorer.ts` | `Recognition/DecompositionScorer` | Portado (lo usa solo la particion) |
| `src/lib/parser/ml/rendering.ts` | `Recognition/TensorRasterizer` | Fiel |
| `src/lib/parser/ml/predictions.ts` (softmax, TTA) | `Recognition/ClassificationMath`, `SentisGlyphClassifier` | Fiel en clase; pose no usada (KI-025) |
| `src/lib/parser/classifier/shape-matcher/` (`$P`, chamfer) | `Recognition/ShapeMatcher` | Portado |
| `src/lib/parser/recognition/{examples,entries,features,thresholds,scoring,recognizeCandidates}.ts`, `signRotation.ts` | `Recognition/TemplateRecognizer` | Portado |
| `src/lib/parser/ml/acceptance.ts` | `Recognition/SecondOpinion` | Portado, **encendido en PC** (`RecognitionOptions.SecondOpinion`); en VR decide solo el modelo |
| `src/lib/parser/classifier/assembly.ts`, `metrics.ts` | `Compiler/GlyphAstBuilder` | Fiel en lo esencial |
| `src/lib/compiler/spellBuilder.ts` | `Compiler/SpellCompiler` | **Fiel** |
| `src/lib/compiler/semanticRules.ts` | `Compiler/SemanticRules` | **Fiel** |
| `src/lib/compiler/spellQuality.ts`, `spellDirection.ts` | `Compiler/SpellQuality`, `SpellDirection` | **Fiel** |
| `src/lib/compiler/reading/`, `plan/` | — | No portado (KI-023, ROADMAP F4) |
| `src/lib/dictionary/{sigils,signs}/*.json` | `Data/Dictionary/` + `GlyphDictionary.asset` | Copia exacta (sync) |
| `static/models/*` | `Data/glyph-recognizer.onnx*` | Copia exacta (GlyphStudent) |
| `src/lib/cast/` (renderer) | `Output/` + VFX Graph | Reinterpretado en 3D |

## Novedades del pull 2026-12-07 y qué nos sirve

El parser (`src/lib/parser`) y el modelo no cambiaron. Todo lo nuevo es del plan y del render 2D.

| Novedad | Equivalente en Unity | Estado |
|---|---|---|
| `signs/06-float.json`: `manifestation` `levitation` → `float` | `Data/Dictionary`, `Manifestations.Float` | ✅ Aplicado; float sigue en la familia de levitation de `PlanResolver` (mismo comportamiento) |
| `plan/families.ts`: una familia por signo | `PlanResolver.FamilyOf` (5 familias) | 🟡 Equivale en lo que existe |
| `plan/verbs.ts` R-24..R-28: billowing nube, collection lluvia, float suspende, crush rompe y re-forma, repetition rebobina | Los cinco ya tienen física y partículas propias (`MagicField`, `SpellManifestation`). **R-27 ✅** (2026-12-07): crush hacia afuera re-forma (`SpellPlan.Reform`, `MeshBreaker.Reform`). Diferencias que quedan: en la referencia los verbos no pagan potencia (salvo collection) y float es su propio verbo (acá va con levitación) | 🟡 Uno por tanda (Tamara, 2026-12-07) |
| `plan/footprint.ts` R-29: columnas enfrentadas aprietan el chorro en una lámina; parejas lo dejan redondo | `SpellPlan.Footprint`, `SpellManifestation.SqueezeJet` | ✅ Portado (2026-12-07) en el plan y las partículas; falta la hélice (lámina que gira) y la física |
| `plan/spray.ts` R-33: la dispersión tira arcos que caen | `SpellPlan.Spray`, pista `Spray` | ✅ Portado (2026-12-07); el empuje sigue siendo el del abanico. Faltan R-40 (desde la copa) y R-41 (esquirlas) |
| `plan/forms.ts` R-34 aguja (lente + columna que apunta arriba) y R-35 remolino (pull recto) | `PlanResolver.IsLance`/`IsWhirlpool`, `PlanPrimitive.Lance`/`Whirlpool`, `Output/PlanFormLook` | ✅ Portado (2026-12-07); la lente sola sigue sin chorro |
| `plan/forms.ts` R-36..R-43: el resto de las formas de dos familias | **R-36 ✅** (2026-12-07): billowing sobre una columna parada es un nubarrón en su copa que llueve (`PlanPrimitive.Thunderhead`). R-37..R-43 quedan **pendientes para después de la entrega** (congelado el 2026-12-08: nada nuevo que no se pruebe en el visor) | 🟡 R-36 hecha; el resto, después de la entrega |
| `plan/spinUp.ts` R-21 (#112): el vórtice toma la columna entera | Spin-up de `PlanResolver` (puntería en cero) | ✅ Portado (2026-12-07) |
| `src/lib/cast/` (un flujo y un cuerpo por cast, lavado de tinta, residuo) | `Output/` + VFX (3D) | — Render 2D, solo ideas de aspecto |

## Novedades del pull 2026-10-07 y qué nos sirve

| Novedad | ¿Sirve? | Estado |
|---|---|---|
| **GlyphStudent**: modelo destilado 0.9 MB (antes ResNet18 22 MB), misma I/O | Sí, clave para Quest | ✅ Adoptado |
| `src/lib/compiler/CLAUDE.md`, `parser/CLAUDE.md`, `dictionary/CLAUDE.md` | Sí: documentan invariantes (activación = cierre del anillo, etc.) | ✅ Aplicados en el port |
| Diccionario: ajustes en `column` y `weave` | Sí | ✅ Vía sync |
| **Capa Plan** (`compiler/plan/`, `reading/`): reglas canon R‑01…R‑23 (columnas que se inclinan, pulls que forman vórtices, regiones, weave con corrientes) | Sí, es la "física" de cada signo; ideal para el sandbox 3D | ⬜ F4 |
| `docs/animation-spec.md`, `animation-redesign.md`, `ground-truth.md` | Sí: especificación de qué hace cada hechizo en espacio y tiempo | 📖 Leer antes de F4 |
| Agrupado por **búsqueda de particiones** (`grouping/partition.ts`, `hypotheses.ts`) | Probablemente (KI-020) | 🟡 Portado, apagado: no mejora sin romper |
| Cast con sonido generado por física (`cast/sound/`) | Ideas para audio diegético | ⬜ Opcional |
| Entrenamiento: `vector_augment.py`, `run_glyph_eval.py` | Sólo si reentrenamos | — |
| Tutorial del primer hechizo, librería, presets | Ideas de UX (grimorio) | ⬜ F6 |

## Docs útiles de la referencia
- `docs/recognition.md` — pipeline híbrido, entrada/salida del modelo, rotación.
- `docs/spell-ir.md`, `docs/glyph-ast.md` — contratos.
- `docs/play-rules.md` — anillo abierto/cerrado, capas.
- `docs/animation-spec.md` — reglas R‑xx del comportamiento de cada hechizo.
- `src/lib/compiler/CLAUDE.md` — invariantes del compilador.

Al portar algo, citar el archivo de origen en un comentario y actualizar esta tabla.
