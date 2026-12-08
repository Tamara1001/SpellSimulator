# Tanda «info4»: «trazá este hechizo» unificado (color por sigilo y hojita clavada al caballete) · **necesita Build**

Tamara lo aprobó el 2026-12-07: la paleta por sigilo y, en las zonas, la opción (a). Plan y formato de la hojita: `Docs/TRAZA_UNIFICADA_PLAN.md`; mockup: `Docs/Capturas/informacion/traza-unificada-mockup.png`.

## Qué cambia

- **`TraceGuidePalette`** (nuevo, `Scripts/World`), un color por sigilo:
  - tierra ocre, fuego bermellón, agua celeste, viento verde hoja, luz dorado y cristal lila;
  - circulo mágico o sigilo desconocido: neutro.

  Test: cada color es más oscuro que el papel en los tres canales, de tono medio, lejos de las 4 tintas del jugador y distinto de los demás.
- **`TutorialPaperGuide`:**
  - `GuideSigil` sale, en orden, del campo nuevo `sigil`, de la página, del glifo (columna y anillo son de tierra) o de la receta (`LabSealBench.RecipeSigil`);
  - `GuideColor` usa la paleta. El `ghostColor` viejo solo queda de respaldo, si no se sabe el sigilo;
  - el grosor (KI-184) y la capa debajo de la tinta (KI-169) no cambian;
  - la torre toma el color sola: la puerta en verde y el piso 1 en ocre. **`MapTutorial` no se toca**, porque lo cambia tutoriales-torre2.
- **Zonas:** la plaquita en tinta negra que flotaba arriba del caballete pasa a ser una **hojita de papel**.
  - Parado: clavada por fuera del parante izquierdo, a la altura del centro del lienzo, girada -4°, con clavo y grapa. Va del mismo lado que el botón de página; el farolito queda del otro lado.
  - Acostado: sobre una estaca baja delante del lienzo.

  La arma `MapTutorialStations.TutorialSheet`, que es pública para que la use física. `SealPlaque` dibuja con el color y el grosor de la guía del lienzo.
- `MapTutorialStations` ya no tiene `GhostColor`: le pasa el sigilo a la guía.
- **Puntitos de los signos** (la nota de KI-184; tutoriales me pasó el tema):
  - `TutorialTraceRules.WithVisibleDots` convierte todo trazo menor a `DotMinDiameter` (12 mm) en un disco lleno de ese diámetro, en la guía del lienzo y en la hojita;
  - las líneas no cambian, ni `GuideWidth` tampoco: el test `TintaGuia_EscalaConElPapel…` y el smoke `CheckTutorialGuideWidth` siguen igual;
  - la plantilla con que se compara el calco tampoco cambia. Test nuevo: `Puntitos_SeAgrandanAlMinimo_YLasLineasNoCambian`.
- **Para ejercicios de otras sesiones** (física: bolos y desviar en el taller de piedra):
  - `MapTutorialStations.BuildCustom(material, estacion, paginas, doneExternally)` arma un atril igual a los del catálogo, pero sin entrar a `TutorialChallenges`, así que HarnessTutorials no lo mide;
  - `TutorialPaperGuide.MarkDone(bool)` y el campo `doneExternally`: el farolito lo prende el ejercicio (por ejemplo, cuando caen los bolos), no el sello;
  - con `doneExternally`, el sello correcto no cuenta como fallo.

## Archivos

- **Hoy (2026-12-08) juguetes y cristal-runas ya están en pc2: usar `git apply Tools/pendiente/info4/info4.sobre-juguetes.patch`.** Lo verifiqué sobre el HEAD de hoy: aplica y compila, también junto con `info-t3fix/5-marco-atriles.patch`.
- Historial, según qué hubiera entrado antes:
  - si **juguetes no entró**: `git apply Tools/pendiente/info4/info4.patch`. El `--check` da OK sobre hoy, y también antes o después de `info2/cristal-runas.patch`;
  - si **juguetes ya entró** (o entra en el mismo turno): `git apply Tools/pendiente/info4/info4.sobre-juguetes.patch`. Aplica después de juguetes y también después de juguetes + `cristal-runas.sobre-juguetes.patch`. La tablita de pista de los juguetes queda apoyada arriba de la hojita.
  - **Orden recomendado:** juguetes → cristal-runas → info4. Si info4 entra primero, `juguetes.patch` deja de aplicar y lo regenero yo.
  - El parche toca:
    - `Scripts/Lab/TutorialPaperGuide.cs`;
    - `Scripts/Lab/SealPlaque.cs`;
    - `Scripts/Lab/LabSealBench.cs` (solo suma `RecipeSigil`);
    - `Scripts/World/TutorialTraceRules.cs`;
    - `Tests/EditMode/TutorialTraceRulesTests.cs`;
    - `Editor/Map/MapTutorialStations.cs`.
- Nuevos (Unity crea las .meta):
  - `Tools/pendiente/info4/TraceGuidePalette.cs` → `Assets/_Project/Scripts/World/TraceGuidePalette.cs`;
  - `Tools/pendiente/info4/TraceGuidePaletteTests.cs` → `Assets/_Project/Tests/EditMode/TraceGuidePaletteTests.cs`.
- Smoke: pegar `Tools/pendiente/info4/smoke_info4.cs.txt` en `Editor/HarnessPlaySmoke.cs`. Es el método `CheckTraceGuideColors()` y su llamada, debajo de la de `CheckTutorialGuideWidth()`.
- Compilación fuera de Unity con `node Tools/pendiente/info4/compilar_info4.mjs <scratch> [parches]`:
  - Runtime: OK.
  - Tests: OK contra el Editor que compiló Unity por última vez.
  - Editor: solo los 2 errores ajenos de hoy (`HarnessPlaySmoke` → `GrimoireScreen.Pause`, de grimorio-rework).

## Chequeos

1. EditMode con los filtros `TraceGuidePaletteTests` (4 tests), `TutorialTraceRulesTests` (incluido el de KI-184), `TutorialChallengesTests` y `LabSealBench`.
2. **El papel real.** `TraceGuidePalette.Paper` está estimado de las capturas. Con RunCommand, leer el `clearColor` del `DrawingCanvas` de `PaperCanvas` (SerializedObject, propiedad `clearColor`). Si algún canal del papel es menor que el de una guía + 0,03, pasame el valor y ajusto la paleta.
3. `MapBuilder.Build()`. Revisar:
   - cada `TutStation_*` de las zonas (no guiado) tiene un `SealPlaque` a la izquierda del caballete, a la altura del lienzo, y nada arriba;
   - si son acostados, tienen además `*_SheetStake`;
   - los del Archivo no tienen hojita.
4. Smoke: `traza unificada: N lienzos con el color de su sigilo, M hojitas en las zonas`, sin lienzos «sin color de la paleta». Si aparece alguno sin sigilo, pasame cuál.
5. Play (PC) y capturas en `Docs/Capturas/informacion/`:
   - `traza_archivo.png`: un atril del Archivo desde su `StandAt` (`archive.levitate`, verde);
   - `traza_zona_hojita.png`: un caballete de zona con la hojita (`wind.gust` o `fire.embers`), desde el `StandAt`;
   - `traza_zona_cerca.png`: la hojita de cerca, para ver el clavo, la grapa y el color;
   - `traza_torre_calco.png`: un calco del piso 1 en ocre;
   - `traza_torre_puerta.png`: el caballete de la puerta en verde;
   - `traza_tinta_encima.png`: un trazo de lápiz cruzando la guía, para ver que la tinta queda encima y se distingue;
   - `traza_puntitos.png`: una página con signos de punto (por ejemplo `archive.levitate`), para ver que los puntos se leen.

## Pathspec

```
Assets/_Project/Scripts/Lab/TutorialPaperGuide.cs Assets/_Project/Scripts/Lab/SealPlaque.cs Assets/_Project/Scripts/Lab/LabSealBench.cs
Assets/_Project/Scripts/World/TutorialTraceRules.cs Assets/_Project/Tests/EditMode/TutorialTraceRulesTests.cs
Assets/_Project/Editor/Map/MapTutorialStations.cs Assets/_Project/Editor/HarnessPlaySmoke.cs
Assets/_Project/Scripts/World/TraceGuidePalette.cs Assets/_Project/Scripts/World/TraceGuidePalette.cs.meta
Assets/_Project/Tests/EditMode/TraceGuidePaletteTests.cs Assets/_Project/Tests/EditMode/TraceGuidePaletteTests.cs.meta
Docs/CHANGELOG.md Docs/TRAZA_UNIFICADA_PLAN.md Docs/Capturas/informacion/traza-unificada-mockup.png Docs/Capturas/informacion/traza-unificada-mockup.svg
Docs/Capturas/informacion/traza_*.png Assets/_Project/Scenes/Pradera.unity
```

Aclaraciones:
- De `HarnessPlaySmoke.cs` y `CHANGELOG.md` van solo mis hunks.
- La escena va solo si el Build es de esta tanda.

## Mensaje

```
Información: «trazá este hechizo» unificado, color por sigilo y hojita clavada al caballete

Pedido de Tamara: todos los tutoriales enseñan el sello igual. Paleta única por sigilo
(TraceGuidePalette, más oscura que el papel y lejos de las tintas del jugador); la guía del lienzo
toma el color sola (página, glifo o receta), con el grosor de KI-184 y debajo de la tinta (KI-169).
En las zonas, la plaquita negra que flotaba sobre el caballete pasa a ser una hojita clavada al
parante con la misma tinta (MapTutorialStations.TutorialSheet). Los puntitos de los signos se ven con
un mínimo de 12 mm. BuildCustom y MarkDone para ejercicios de otras sesiones. Tests EditMode y smoke.
Docs: CHANGELOG, TRAZA_UNIFICADA_PLAN.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
