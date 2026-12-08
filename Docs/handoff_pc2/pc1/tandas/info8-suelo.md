# Tanda «info8-suelo»: el piso que se hunde (tercer ejercicio de romper) · **necesita Build** · va **después de fisica-suelo2**

Sigue a info8, que ya entró (`b6777b47`).
- El cráter del crush con el sello en el piso lo trae **fisica-suelo2**, la tanda de física que todavía no está instalada.
- Esta tanda compila sin ella, porque la API de `SoftGround` ya está desde fisica-suelo1. Pero el ejercicio no hunde nada hasta que entre fisica-suelo2.

## Qué cambia

- **`earth.sink`** (nuevo): mismo sello (`earth_crush`, tierra + crush abajo), con el **papel acostado afuera del taller**, del lado derecho, en el pasto.
  - Posición: (7,0; 0,03; 2,0) en el marco del taller. Quien dibuja se para en (5,8; 0; 2,0), del lado del taller, así que el papel apunta hacia afuera (+x).
  - **El cráter cae delante del papel, no debajo** (corrección de física). Con el sello en el piso, `SealFrame.Outward` es el borde de arriba del dibujo, el más lejos de quien dibuja. El centro queda a 0,7 radios de la esfera del crush, es decir de 0,7 a ~2,6 m hacia afuera del taller, y el papel queda en el borde levantado.
  - Tiene su atril, que no es guiado, y la hojita en ocre de tierra (info4).
  - El cráter, de 1 a 2,2 m de radio, no se hace si hay algo fijo con collider a menos de ~1,15 radios **de su centro**. Esa zona de adelante queda a 2,5 m o más de carteles, pircas y blancos, y la dirección hacia donde apunta el papel queda libre.
  - El atril acostado no frena el cráter: no tiene colliders fijos, y el papel es cinemático, así que `SoftGround.CanDig` lo saltea.
- **Meta nueva `GroundSunk`** en HarnessTutorials:
  - mide `SoftGround.Instance.OffsetAt` en 5 puntos **delante del papel**, a 0,5 / 1 / 1,5 / 2 / 2,5 m sobre la línea del borde de arriba (`canvas.transform.up`), antes y después de lanzar;
  - da OK si alguno bajó 0,3 m o más (`TutorialChallenges.SinkDepth`). Así un cráter que quedó de un intento anterior no cuenta;
  - informa además `CanDig(p, 1,5)` en el punto de 1,5 m adelante, para saber si el pasto de ahí se puede hundir.
- **Cartel `Sign_EarthShop_4`** «4 · Romper»: «Tierra + crush apuntado: la roca se hace polvo y el murito queda con un hueco. Acostado en el pasto de afuera, hunde el suelo. No rompe libros ni portales.»
- **Tests:**
  - `EarthCrushLessonTests` suma `HundirElPiso_AcostadoAfueraEnElPasto_LejosDeLoFijo`. Comprueba que el papel está acostado y afuera del taller, y que apunta hacia afuera. Mira el centro del cráter a 0,7, 1,6 y 2,6 m adelante: tiene que quedar a 1,15 × 2,2 m o más de carteles, pircas y blancos. También que el atril sea propio;
  - `LearnedSealPlanTests` suma `earth.sink` con «Burst».

## Archivos

- `git apply Tools/pendiente/info8-suelo/info8-suelo.patch`. El `--check` da OK sobre el HEAD de hoy. Toca:
  - `Scripts/World/Map/TutorialChallenges.cs`;
  - `Editor/HarnessTutorials.cs`;
  - `Editor/Map/MapStructures.cs` (solo el cartel);
  - `Tests/EditMode/LearnedSealPlanTests.cs`;
  - `Tests/EditMode/EarthCrushLessonTests.cs`.
- Compilación fuera de Unity con `node Tools/pendiente/info8-suelo/compilar_info8-suelo.mjs <scratch>`: Runtime, Editor y Tests dan OK.

## Chequeos (PC1, uno por cosa)

1. **EditMode**, filtros `EarthCrushLessonTests` (3 tests) y `LearnedSealPlanTests`.
2. **`MapBuilder.Build()`:** `TutStation_earth.sink` queda acostado en el pasto, a la derecha del taller, con su hojita en la estaca.
3. **HarnessTutorials**, una corrida rápida: `HarnessTutorials.Run("earth.sink", true)`. Se espera «el suelo bajó 0,6… m a X m delante del papel, CanDig a 1,5 m si».
   - **CanDig NO:** el lugar no es pasto (`SoftGroundMath.Allowed` descarta caminos a menos de 2,2 m + su radio), o algo fijo quedó cerca (un árbol del mapa). Pasame la línea y lo alejo del camino de entrada.
   - **CanDig si, pero el suelo no baja:** falta fisica-suelo2.
4. **Capturas** en `Docs/Capturas/informacion/`, desde el `StandAt`: `romper_suelo_antes.png` y `romper_suelo_despues.png` (con el cráter y el pasto enterrado).

## Docs (pegar)

- **`Docs/CHANGELOG.md`:** «- Hundir el piso (info8-suelo): tercer ejercicio de romper en el Taller de piedra, `earth.sink`: el mismo sello Rompepiedras acostado en el pasto de afuera hunde un cráter (fisica-suelo2); meta `GroundSunk` en el harness.»
- **`Docs/GAME_DESIGN.md`**, la misma línea de info8: «(romper: una roca que se pulveriza, un murito que se perfora y, acostado en el pasto, el suelo que se hunde, con tierra + crush)».

## Pathspec

```
Assets/_Project/Scripts/World/Map/TutorialChallenges.cs Assets/_Project/Editor/HarnessTutorials.cs Assets/_Project/Editor/Map/MapStructures.cs
Assets/_Project/Tests/EditMode/LearnedSealPlanTests.cs Assets/_Project/Tests/EditMode/EarthCrushLessonTests.cs
Docs/CHANGELOG.md Docs/GAME_DESIGN.md Docs/Capturas/informacion/romper_suelo_*.png Assets/_Project/Scenes/Pradera.unity
```

La escena va solo si el Build es de esta tanda.

## Mensaje

```
Información: hundir el piso, tercer ejercicio de romper en el Taller de piedra

El mismo sello Rompepiedras (tierra + crush) acostado en el pasto de afuera del taller hunde un cráter en
el suelo blando (fisica-suelo2). Atril propio a 2,5 m o más de lo fijo, como pidió física; meta GroundSunk
en el harness (cuánto bajó el suelo debajo del papel, y si ahí se puede cavar). Cartel y tests.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
