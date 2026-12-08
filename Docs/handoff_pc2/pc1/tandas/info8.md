# Tanda «info8»: romper en el Taller de piedra (roca que se pulveriza y murito que se perfora) · **necesita Build**

Pedido de Tamara (2026-12-08): ejercicios de destrucción en la zona de tierra.

## Qué hay en la data (revisado antes de armar nada)

- **El único glifo de romper es el signo `crush`** (`Data/Dictionary/signs/05-crush.json`). Es igual al de la referencia `wha-spell-simulator`.
  - Su nota de fuente: rompe las cosas y, con tierra, las deshace en polvo o arena fina.
  - En el juego, con tierra es «Wall Breaker», que abre un hueco en estructuras. Con los demás elementos rompe lo frágil.
- **No existen** perforar, pulverizar, desintegrar ni hundir: ni en el proyecto ni en la referencia. **No hay nada que sincronizar.**
- Por eso los ejercicios usan todos el mismo sello y lo que cambia es el blanco.
- **Receta nueva `earth_crush` («Rompepiedras»):** tierra + crush abajo (270°). La enseña el libro de hechizos de tierra. Ya la preveía `TUTORIALES_PLAN` y no inventa significados, porque solo combina glifos que existen.

## Qué cambia

- **Dos ejercicios en el Taller de piedra.** Cada uno tiene su atril parado, que como zona no es guiado: hojita de info4 en ocre de tierra y guía en la hoja después de 2 fallos.

  | Id | Blanco | Papel | Meta del harness |
  |---|---|---|---|
  | `earth.pulverize` (nuevo) | `Tut_Earth_CrushRock`: roca suelta de 0,6 m, a la izquierda del patio (−2,5; 4,0) | parado en (−2,5; 1,3; 2,6), a 1,4 m | `TargetsBroken` (nueva): `ElementReactive.State.Broken` o la roca desaparece |
  | `earth.crush` (se reactiva) | `Tut_Earth_CrushWall`: murito de pirca de 1,2 × 1,1 × 0,3 m, a la derecha (2,7; 4,2) | parado en (2,7; 1,3; 2,8), a 1,4 m | `WallBroken`, ahora con blanco |

- **Blancos.** Los arma `MapTutorialStations` (`EnsureEarthCrushRock` y `EnsureEarthCrushWall`) con los componentes que pasó física:
  - **roca:** Rigidbody de 60 kg, collider convexo, `ElementReactive` con el perfil Piedra (fracturable, fuerza 3) y `Respawnable`. Hoy se parte en cubitos; con fisica-suelo2 se deshace en trozos chicos con polvo;
  - **murito:** MeshCollider + `Breakable`, sin batching estático. Está aparte, 1,2 m delante del muro del fondo, para no cortar el edificio (lo pidió física).

  HarnessTutorials también los crea en Play si el Build no los trajo, como hace con el bloque del Archivo.

  **Física revisó esto el 2026-12-08:**
  - el armado es el mismo que el de sus helpers;
  - 1,4 m alcanza, porque el crush llega a ~1,7 m de frente y el atril mira al blanco;
  - `MeshBreaker` no corta a menos de 1,6 m de un `Indestructible`. El libro de tierra del taller (`StandBook`, en (2,6; −1,8)) queda a 6 m del murito, y no hay portales cerca.
- **`WallBroken` con blanco** cuenta solo el blanco. Antes cualquier corte cercano daba OK, aunque fuera la pared del edificio. Esto vale también para `archive.crush`, cuyo blanco es el bloque.
- **Cartel `Sign_EarthShop_4`** «4 · Romper»: «Tierra + crush apuntado: la roca se hace polvo y el murito queda con un hueco (no rompe libros ni portales). Backspace lo reconstruye.»
- **`Lore/glifos.json`:** el texto de crush decía «su efecto propio llegará más adelante». Ahora dice lo que hace. Además, `earth_crush` entra en el libro `spells-earth`.
- **Tests:**
  - **`EarthCrushLessonTests`** (nuevo, 2 tests): los dos ejercicios, la receta, que cada uno tenga atril propio, el blanco a ≤ 1,8 m del papel, ≥ 0,75 m de la pared del taller y que no toquen las cajas ni los otros atriles.
  - **`LearnedSealPlanTests`:** se suman `earth_crush`, `earth.pulverize` y `earth.crush` a las tablas, los tres con «Burst», como `archive.crush`.

## Archivos

- `git apply Tools/pendiente/info8/info8.patch`. El `--check` da OK sobre el HEAD de hoy. Toca:
  - `Scripts/World/Map/TutorialChallenges.cs`;
  - `Editor/Map/MapTutorialStations.cs`;
  - `Editor/HarnessTutorials.cs`;
  - `Editor/Map/MapStructures.cs` (solo el cartel);
  - `Data/Lore/glifos.json`;
  - `Tests/EditMode/LearnedSealPlanTests.cs`.
- Nuevos (Unity crea las .meta):
  - `Tools/pendiente/info8/earth_crush.json` → `Assets/_Project/Data/Spells/earth_crush.json`;
  - `Tools/pendiente/info8/EarthCrushLessonTests.cs` → `Assets/_Project/Tests/EditMode/EarthCrushLessonTests.cs`.
- Compilación fuera de Unity con `node Tools/pendiente/info8/compilar_info8.mjs <scratch>`: Runtime, Editor y Tests dan OK.

## Chequeos (uno por cosa, sin repetir)

1. **EditMode**, filtros `EarthCrushLessonTests`, `LearnedSealPlanTests`, `TutorialChallengesTests` y `SpellTests`.
   - Si falla `SpellTests` o el chequeo de recetas de `TutorialChallengesTests`, seguramente falta copiar `earth_crush.json`.
2. **`MapBuilder.Build()`.** En `Struct_EarthWorkshop` tienen que aparecer:
   - `Tut_Earth_CrushRock` sobre el piso, sin hundirse ni flotar;
   - `Tut_Earth_CrushWall` entre la caja C y el cartel 4;
   - dos atriles nuevos, `TutStation_earth.pulverize` y `TutStation_earth.crush`, con su hojita.
3. **HarnessTutorials**, una corrida rápida por ejercicio (`HarnessTutorials.Run("earth.pulverize", true)` y `HarnessTutorials.Run("earth.crush", true)`).
   - Lo que se espera: «N blanco(s) roto(s)» y «rompio el blanco».
   - Si da «rompio otra cosa, no el blanco», el corte tocó la pared del taller: pasame el número y corro el murito.
   - Si la roca da «sigue entero», pasame la distancia, porque puede que el área del crush no llegue a 1,4 m.
4. **Capturas** en `Docs/Capturas/informacion/`, desde el `StandAt` de cada ejercicio:
   - `romper_roca_antes.png` / `romper_roca_despues.png`;
   - `romper_murito_antes.png` / `romper_murito_despues.png` (con el hueco);
   - `romper_cartel.png`: el cartel 4 entero.

## Docs (pegar)

- **`Docs/CHANGELOG.md`:** «- Romper en el Taller de piedra (info8): receta Rompepiedras (`earth_crush`: tierra + crush abajo, en el libro de tierra); ejercicios `earth.pulverize` (una roca suelta que se deshace) y `earth.crush` (un murito aparte que queda con un hueco), con hojita y guía de las zonas; `TargetsBroken` en el harness y `WallBroken` con blanco cuenta solo el blanco. Texto de crush del libro actualizado.»
- **`Docs/GAME_DESIGN.md`**, «Signos y sus efectos», en el párrafo de tutoriales, después de «Tutoriales: **Taller de piedra** (tierra)»: «(romper: una roca que se pulveriza y un murito que se perfora, con tierra + crush)».

## Pathspec

```
Assets/_Project/Scripts/World/Map/TutorialChallenges.cs Assets/_Project/Editor/Map/MapTutorialStations.cs Assets/_Project/Editor/HarnessTutorials.cs
Assets/_Project/Editor/Map/MapStructures.cs Assets/_Project/Data/Lore/glifos.json Assets/_Project/Tests/EditMode/LearnedSealPlanTests.cs
Assets/_Project/Data/Spells/earth_crush.json Assets/_Project/Data/Spells/earth_crush.json.meta
Assets/_Project/Tests/EditMode/EarthCrushLessonTests.cs Assets/_Project/Tests/EditMode/EarthCrushLessonTests.cs.meta
Docs/CHANGELOG.md Docs/GAME_DESIGN.md Docs/Capturas/informacion/romper_*.png Assets/_Project/Scenes/Pradera.unity
```

De `CHANGELOG.md` y `GAME_DESIGN.md` van solo estos hunks. La escena va solo si el Build es de esta tanda.

## Mensaje

```
Información: romper en el Taller de piedra (roca que se pulveriza y murito que se perfora)

Pedido de Tamara. El único signo de romper del diccionario es crush (igual en la referencia): receta
Rompepiedras (tierra + crush abajo) en el libro de tierra y dos ejercicios con atril, hojita y guía de las
zonas: una roca suelta (ElementReactive Piedra, se deshace) y un murito aparte (Breakable, queda con un
hueco). Harness: TargetsBroken y WallBroken con blanco cuenta solo el blanco. Tests EditMode.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## Lo que falta: el piso que se hunde → tanda «info8-suelo»

Va **después de fisica-suelo2**. Hoy `SoftGround` no existe en el árbol, así que no compila. Física avisa cuando esté y entonces la armo:
- el ejercicio `earth.sink`, con papel acostado **afuera del taller, en el pasto**, a ≥ 2 m de atril, cartel y paredes;
- la meta `GroundSunk` (`SoftGround.Instance.OffsetAt(punto) < -0.3`);
- la validación del lugar con `CanDig(punto, 1.5)`;
- una línea en el cartel.
