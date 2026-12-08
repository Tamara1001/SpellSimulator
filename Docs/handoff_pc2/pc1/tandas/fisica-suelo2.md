# Tanda: fisica-suelo2 (destrucción C + E: roca, crush, montículo, calcos y pasto) · **sin Build**

Sigue a fisica-suelo1 (`4b96cb00`, ya en pc2). Estilo pedido por Tamara: «no súper extremo, que se sienta el impacto». Presupuesto fijo y sin allocations por cuadro. Nada está en `Assets/`.

## Qué se ve
- **Roca pesada que pega en el suelo:** la roca del hechizo de tierra que cae o pega con impulso ≥ 600 kg·m/s (el mismo umbral que corta el puente) hunde un cráter chico: 0,8-1,6 m de radio, 0,15-0,5 m de hondo, con terrones y polvo.
  - Rodar o apoyarse no cuenta, y entre golpes hay 0,6 s de pausa.
  - Donde el suelo no se hunde (camino, cerca de objetos fijos), deja un **calco de impacto**: marca oscura con borde, polvo y 2 astillas.
- **Crush con tierra y el sello en el piso** (papel acostado): además de romper estructuras como siempre, hunde un cráter más grande, de 1-2,2 m de radio y 0,6-0,9 m de hondo según la fuerza del signo. Donde no se puede, deja el calco.
  - Con el sello en una pared, el crush no toca el piso: solo rompe, como hoy.
- **Crush invertido (re-forma) con tierra y el sello en el piso:** levanta un **montículo** de 0,9-1,8 m de radio y 0,3-0,6 m de alto. Si había un cráter, primero lo rellena.
  - El montículo, como el cráter, se aplana solo a los 2 min o con el reinicio.
- **El pasto ya no flota** (es el KI-214 de `Docs/KNOWN_ISSUES.md`; vos lo llamaste KI-215): los mechones siguen la forma del suelo y, donde el suelo quedó de tierra (más de ~4 cm corrido), se entierran medio metro. En el borde siguen la curva.
- Todo viaja por red como cráter (`fx.crt`), igual que en fisica-suelo1. Solo el anfitrión decide.

## Cómo
- `SoftGround` sube el corrimiento del suelo a una textura global `_SoftGroundTex`: RHalf de 421×421, un texel por vértice fino, ~350 KB. Se sube a la GPU como mucho una vez por frame y solo cuando cambió: al cavar y cada 0,25 s mientras se rellena.
- El shader `StylizedLit`, en `ApplyAmbientSway`, la lee **solo en los materiales con vaivén**, que son los clones del pasto y de las copas que arma `AmbientWind`. Lo hace con un `if` uniforme, `_SoftGroundOn`, que vale 0 si no hay suelo blando, y sin variantes nuevas.
  - Las copas nunca están sobre un cráter: no se cava cerca de objetos fijos.
- `SoftGround.FindGround` busca el suelo debajo de un punto e ignora lo que se mueve.
- `GroundImpact` es un componente nuevo que se pone en cada roca de `RockSpell`, al crearla en el anfitrión. Usa `OnCollisionEnter` con `GetContact(0)`, sin allocations.
- `GroundMarks.Impact` y `GroundMarks.MarkMaterial`: el material lo pone `GroundReactions` al arrancar.
- `MagicField.ApplyCrush` / `ApplyReform`: el cráter y el montículo (solo con `frame.Normal.y > 0.5`). El tamaño sale de `SoftGroundMath` y es lógica pura con test.
- **Costo en Quest:**
  - cada cráter o montículo rearma 1 a 4 trozos de 800 triángulos (lo mide `[Fisica] BlockDig`) y 2 colliders por frame (`ColliderAssign`);
  - la textura es una subida chica y solo cuando cambia;
  - 1 sample de textura por vértice de pasto;
  - escombros y calcos dentro de los topes de siempre: `DebrisPool` y `GroundMarks.MaxMarks` = 24.

## Archivos (origen `Logs/tanda/fisica-suelo2/` → destino `Assets/_Project/`)
- Reemplazados (salen de pc2 HEAD `6a7e951e`):
  - `Scripts/Reactions/SoftGround.cs`: textura del pasto, `FindGround`;
  - `Scripts/Reactions/SoftGroundMath.cs`: `ImpactCrater`, `CrushCrater`, `Mound`, `GrassShift` y la textura;
  - `Scripts/Reactions/GroundMarks.cs`: `MarkMaterial`, `Impact`;
  - `Scripts/Reactions/GroundReactions.cs`: pone `MarkMaterial`;
  - `Scripts/Output/MagicField.cs`: crush → cráter, re-forma → montículo;
  - `Scripts/Output/Bodies/RockSpell.cs`: le pone `GroundImpact` a la roca;
  - `Materials/StylizedLit.shader`: el pasto sigue el suelo y se entierra;
  - `Tests/EditMode/SoftGroundMathTests.cs`: 3 tests nuevos (11 en total).
- Nuevo: `Scripts/Reactions/GroundImpact.cs`.
- Smoke (`smoke_edits.cjs`): un chequeo nuevo después del de fisica-suelo1.

## Instalar
`node Logs/tanda/fisica-suelo2/instalar.cjs` (desde la raíz). Falla sin escribir si alguno de los reemplazos cambió desde `6a7e951e`, si tiene cambios sin commitear o si no está fisica-suelo1. **No necesita Build:** el pasto toma el shader nuevo al compilar.

## Chequeos para la PC1 (una vez cada uno)
1. **Compilación:** Runtime, Editor (con el smoke editado) y Tests compilan bien fuera de Unity sobre `6a7e951e` (`node Logs/tanda/fisica-suelo2/compilar.mjs <scratch> --head`, con `HPS=<copia editada>`). **El shader no se puede compilar fuera de Unity:** mirar la consola al importar `StylizedLit.shader`. Un error ahí deja todo rosa. El cambio es un bloque de 7 líneas en `ApplyAmbientSway` más 4 globales.
2. **EditMode:** `SoftGroundMathTests`, 11 tests.
3. **Play smoke:**
   - «suelo blando» de fisica-suelo1, sin cambios;
   - nuevo: «suelo blando 2: encuentra el suelo (True), la re-forma levanta un montículo (True, 0,00 m tras el reinicio), el pasto tiene la textura del suelo (True) y en un camino queda un calco (True)».
4. **A ojo o con captura en Play:** correr `Logs/tanda/fisica-suelo1/capturas-play.cs` (RunCommand). Ahora los cráteres de las capturas tienen que verse **sin pasto flotando**.

## Si algo falla
- **Todo rosa:** volver `Materials/StylizedLit.shader` a HEAD (`git checkout -- Assets/_Project/Materials/StylizedLit.shader`) y avisame con el error de la consola. El resto funciona igual; solo vuelve el pasto flotante.
- **«calco False»:** puede faltar `GroundReactions` en la escena del smoke (no hay material de marcas). Avisame.
- **El crush en el piso del ejercicio de info-tutoriales no hunde:** el cráter queda a 0,7 R delante del papel y no se hace si hay un objeto fijo con collider a menos de ~1,15 radios. El papel, el atril o el cartel pueden frenarlo. En ese caso queda el calco.

## Docs
- `Docs/CHANGELOG.md`: «- fisica-suelo2 (destrucción C + E): la roca pesada que pega en el suelo hunde un cráter chico; el crush de tierra con el sello en el piso hunde uno grande y la re-forma levanta un montículo; donde el suelo no se hunde queda un calco de impacto con polvo; el pasto sigue el cráter y se entierra (ya no flota).»
- `Docs/KNOWN_ISSUES.md`, KI-214 (pasto flotante): «arreglado 2026-12-08 (fisica-suelo2): el shader del pasto lee el corrimiento del suelo (`_SoftGroundTex`)».
- `Docs/GAME_DESIGN.md` / `MAGIC_SYSTEM.md`, si se documenta el crush: «con tierra y el sello en el piso, además hunde el suelo; la re-forma levanta un montículo».

## Mensaje de commit
```
Física: cráteres de roca y de crush, montículo y pasto que sigue el suelo (destrucción C + E)

La roca pesada que pega en el suelo (>= 600 kg·m/s) hunde un cráter chico (GroundImpact); el
crush de tierra con el sello en el piso hunde uno grande y la re-forma levanta un montículo.
Donde el suelo no se hunde queda un calco de impacto con polvo y astillas (GroundMarks.Impact).
SoftGround sube el corrimiento a una textura global y el shader del pasto lo sigue y se entierra
en la tierra (ya no flota sobre los cráteres). Tamaños en SoftGroundMath, con tests.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
