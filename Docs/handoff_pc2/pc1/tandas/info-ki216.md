# Tanda «info-ki216»: la tabla de planes de los retos suma `rune.paper` y los juguetes · **no necesita Build**

En la PC1 falla `LearnedSealPlanTests.EveryOfferedChallenge_KeepsItsPlan` porque hay retos ofrecidos que no están en la tabla `ChallengePrimitives`.

- **Causa:** son ejercicios que sumé yo y en su momento no los anoté en la tabla:
  - `rune.paper`, de info2 (`0b5b16da`);
  - los 6 juguetes `toy.*`, de la tanda info (`ccc44c62`).
- **Los hunks sin commitear:** en el árbol de trabajo ya hay 7 entradas en `LearnedSealPlanTests.cs`, escritas a mano el 2026-12-08 a las 16:07, y no son de ninguna tanda mía. Las revisé contra el HEAD y son exactamente las que faltan, con los valores correctos, así que **esta tanda es commitear esos hunks**.

## Por qué esos valores

La tabla del HEAD tiene 14 retos y hay 21 ofrecidos: faltan estos 7. Cada uno tiene el mismo sello que otro reto o receta que ya está en la tabla:

| Reto | Sello | Igual que |
|---|---|---|
| `rune.paper` | tierra sola | `earth.rock` → «Burst» |
| `toy.bridge`, `toy.boats`, `toy.ring`, `toy.windmill` | viento + columna ×2 (0°) | `wind.gust` → «Burst, Jet» |
| `toy.chute` | tierra + columna ×2 (0°) | `earth.wall` → «Burst, Jet» |
| `toy.campfire` | fuego + columna ×1 | receta `small_flame` → «Burst, Jet» |

## Archivos

- Ya está en el árbol de trabajo: no hay que aplicar nada. Por las dudas, el mismo cambio está en `Tools/pendiente/info-ki216/info-ki216.patch`: `git apply -R --check` confirma que coincide con el árbol.
- Compilé fuera de Unity con `node Tools/pendiente/info-ki216/compilar_ki216.mjs <scratch>`, que toma los archivos de HEAD y les aplica el parche: Runtime, Editor y Tests dan OK.

## Chequeo (uno)

EditMode con el filtro `LearnedSealPlanTests.EveryOfferedChallenge_KeepsItsPlan`.
- Si falla por las primitivas de un reto (por ejemplo «toy.campfire: primitivas»), pasame la línea: el valor real sale del mensaje y lo corrijo.
- Si dice «reto nuevo, sumarlo a la tabla», es un reto que entró después de este HEAD (`8d017362`).

## Pathspec

`Assets/_Project/Tests/EditMode/LearnedSealPlanTests.cs` (solo estas 7 líneas)

## Mensaje

```
Información: la tabla de planes de los retos suma rune.paper y los juguetes (KI-216)

EveryOfferedChallenge_KeepsItsPlan fallaba porque los retos ofrecidos de info y info2 (rune.paper y los
seis toy.*) no estaban en ChallengePrimitives. Mismo plan que sus sellos equivalentes: tierra sola =
Burst; columna ×2 o ×1 = Burst, Jet.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
