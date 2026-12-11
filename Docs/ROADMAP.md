---
tags: [doc, roadmap]
---
# Roadmap

Sin fecha fija. **Prioridad: un modo Libre sólido para la evaluación de Simuladores**; el Duelo viene después.
PC y VR avanzan en paralelo en cada hito. Cada hito termina **jugable** y verificado (ver [[HARNESS]]).
Estados: ✅ hecho · 🔄 en curso · ⬜ pendiente. `KI-xxx` → [[KNOWN_ISSUES]]. Diseño: [[GAME_DESIGN]] · [[SYSTEMS_DESIGN]].

## Hecho
- ✅ **M0 — Base técnica**: canvas GPU, herramientas físicas, rig PC/VR, harness, docs.
- ✅ **M1 — Pipeline mágico confiable** (2026-10-07): Parsing/Recognition/Glyphs/Compiler/Casting, port fiel de la
  referencia, modelo GlyphStudent, anillo abierto/cerrado, 44 tests.

---

## 🧙 MODO LIBRE (objetivo de la evaluación)

### M2 — El trazo se siente bien 🔄
*Objetivo: dibujar y lanzar en PC y VR sin fricción.*
- [x] **Auto-activación al cerrar el anillo** (canon). El secundario de las herramientas es deshacer. (2026-10-07)
- [x] Rechazar círculos que forman parte de un glifo como anillo (KI-032).
- [x] Primera prueba manual: sigilo grande partido (resuelto con afinidad + lectura guiada) y dibujo lento (resuelto).
- [x] Fixtures de sesiones reales: `SealRecord` graba cada cast; `SealFixtureTests` los reproduce.
- [ ] Juntar fixtures de pruebas manuales (columnas a mano, signos chicos) y fijar expectativas.
- [x] Hápticos (trazo, cast, sin tinta, recarga).
- [ ] Dibujo por **contacto de la punta** en VR: implementado detrás de un toggle, falta probar en el Quest (KI-034).
- [x] Feedback en el papel: pulso de "preparado", destello al lanzar o fallar (`SealFeedback`).
- [x] Advertencias y glifos reconocidos mostrados en el papel (`SealAnnotations`: nombre, confianza, flecha por signo).
- [x] Trapo (limpiar el lienzo) (KI-021).
- [x] `ToolDefinition` como SO (`Data/Tools`: Lápiz, Pincel, Goma, Trapo); pincel con trazo ancho y más gasto de tinta.
- [x] **Tinta como recurso**: depósito en el lápiz (indicador por color), tinteros físicos, reserva personal, `R` en PC y mojar la punta en VR.

### M3 — El hechizo tiene forma y fuerza
*Objetivo: cada combinación de signos se ve y se comporta distinto.*
- [x] Pose del modelo ⇒ orientación de cada signo (KI-025).
- [x] Port de lectura + plan: columnas, levitación, pull, convergencia, dispersión, spin-up (KI-023 parcial).
- [x] `SpellManifestation`: ráfaga, chorro, abanico, vórtice, orbe y succión, con los tiempos de R‑01.
- [x] Look de los 5 elementos (`ElementLook` + shader de partículas propio, Shuriken en vez de VFX Graph).
- [x] Tamaño físico del sello (radio en metros) ⇒ escala y acople (ley extensiva).
- [x] `MagicField`: física por arrastre al flujo sobre cualquier Rigidbody, incluido el jugador.
- [ ] Region (cercos), weave y orb/vessel (KI-023).
- [ ] Look más estilizado WHA (trazos de tinta, glow, texturas pintadas); sonido por elemento.
- [ ] **Benchmark en Quest** para fijar el límite de hechizos activos (provisorio: 6).

### M4 — El mundo reacciona
*Objetivo: el sandbox que justifica el simulador.*
- [x] `MaterialProfile` + `ReactionTable` (SO). `ElementReactive` + `MagicWorld` (ticks a 15 Hz).
- [x] Fuego: arde, se propaga a vecinos, lo apaga el agua, lo aviva el viento, carboniza y consume (`ReactionModel`).
- [x] Romper el sello: papel empapado o en llamas pierde el dibujo (`SealBreaker`).
- [~] Fractura: versión simple por grilla (`Shatter`, presupuesto de 160 fragmentos). Falta pre-fractura Voronoi para mesas y paredes.
- [x] Agua: estanque estilizado (`StylizedWater`: olas + ondas analíticas), salpicaduras, flotación por material, vapor
      con fuego, lo sumergido se moja y se apaga. Pull de agua tira un chorro del estanque (`WaterVolume`). Falta el lago de M5.
- [x] Suelo: cráteres con rocas que emergen (tierra), quemaduras (fuego) y charcos que se secan (agua) (`GroundReactions`, `GroundMarks`).
- [x] Muñecos de práctica (`TrainingDummy`: tela sobre un poste con resorte, vida, se rompen y reaparecen) + daño (`Combat`).
- [ ] Barriles y estantes destructibles (con la pre-fractura de M5).
- [x] Reinicio del mundo (Backspace / Select / Y izquierdo).

### M5 — La torre y la pradera
*Objetivo: el escenario final del modo Libre.*
- [x] Blockout del mapa (escena `Pradera`, generada por `MapBuilder`): valle con montañas, lago, pinos, rocas, caminos,
      torre de 3 pisos con rampas (biblioteca, estudio, terraza), campo de práctica, cascada + arroyo, pasto y flores,
      puerta, velas, motas mágicas, atril.
- [~] Arte estilizado: low-poly con sombreado plano (`StylizedLit`: bandas, sombras, luces puntuales, niebla), cielo y
      ambiente, cascada (`Waterfall`), post-proceso (bloom, tonemapping neutral, color, viñeta). Falta medir en Quest
      (~76k triángulos) y decidir qué post-proceso queda en VR (KI-049).
- [x] Papeles fijos (atril del campo, pared exterior de la torre, escritorio) y agarrables S/M/L (mesa de lectura + atril).
- [x] Audio (módulo `Audio`): música ambiental, viento, cascada, pájaros; pluma, goma, trapo, tinta, sello preparado,
      lanzamiento por elemento, fallo, fuego, vapor, salpicaduras, roturas, golpes, pasos por superficie. Sintetizado
      (`Tools/Audio/synth_audio.py`) + Kenney CC0. Falta: mezcla fina, música con más variedad (KI-051).

### M6 — Aprender magia: libro-menú, libros y sellos
*Objetivo: progresión y herramientas avanzadas.*
- [x] Libro-menú diegético (`Grimoire`): flota frente al jugador; portada, una página por glifo descubierto (se dibuja
      solo + nombre y explicación), opciones (reiniciar el mundo, olvidar lo aprendido). Páginas con E / grip.
- [x] 5 libros en la torre (`LibraryBook`) que enseñan glifos; descubrimiento por experimentación (confianza ≥ 0.8);
      guardado local (`descubrimientos.json`). Textos en `Data/Lore/glifos.json`.
- [x] Estampas S/M/L (`Stamp` + `StampPattern`): se cargan del grimorio (secundario apuntando al libro, 5 usos), el
      sigilo se estampa con anillo abierto (preparado, se cierra a mano) y los signos se ajustan al anillo y apuntan adentro.
- [x] Contraptions parciales: `SealTrigger` con `Impact` (piedra arrojada) y `Pressure` (placa con peso); el anillo cerrado deja el sello *armado*.
- [x] Sello permanente (piedra de rayar): `SealTrigger` con usos y enfriamiento; la placa de presión tiene 5 usos y 3 s.
- [x] Contraptions: `SplitJoin` (`SplitSealHalf` + `SplitJoinMath`): dos mitades que se juntan lado a lado fusionan sus trazos y lanzan el hechizo.
- [x] Tanda de la prueba manual: correr y agacharse, objetos movibles (E, rueda, Q), lienzos que flotan o se apoyan, dar vuelta
      la hoja (F), emisión por la cara con tinta, modo de escritorio (V), sellos en el piso/torre/cajas, cuadernos, caballetes
      y demás lienzos, mesas de trabajo con herramientas nuevas, cielo, grimorio movible con flechas y páginas de ayuda, agua.
- [x] Borrado por agua (mojar rompe sellos) y por fuego (quemar el papel) — hecho en M4 (`SealBreaker`).
- [ ] Superficies inscribibles generales (decals en paredes y mesas) y piedra de rayar (sellos permanentes, cooldown y 5 usos).
- [x] Semántica para los 6 glifos sin entrada (f7ee8be3: cool, empower, entwine, focus, gather, orb).

### M6b — Guardar hechizos (ver ADR-034)
*Objetivo: sección HECHIZOS del grimorio; se guardan trazos, se re-lanzan con una estampa-hechizo vía `SpellCaster.Cast`.*
- [x] H1: `SpellRecord` + `SpellLibrary` puros (JSON versionado en `persistentDataPath`, límites, migración) + tests EditMode.
- [x] H2: sección HECHIZOS con prearmados de `Data/Spells/*.json` y vista con re-dibujo animado (hecho de forma simplificada: el JSON guarda la composición y `SpellStrokeBuilder` arma los trazos).
- [x] H3: sello-hechizo (botón «Cargar en el sello» en el detalle del hechizo, `Stamp.LoadSpell`). Falta el chequeo en `HarnessPlaySmoke`.
- [x] H4: libros de hechizos que desbloquean prearmados.
- [x] H5: guardar lo dibujado, renombrar y borrar (PC con teclado; VR con teclado virtual del grimorio) + chequeo en `HarnessPlaySmoke`.

### M7 — Pulido y entrega del modo Libre
- [ ] Build Quest estable, perfilado (inferencia TTA ×8 vs ×1, VFX, física).
- [ ] Tutorial (después de M6): notas en la torre o el primer libro. Enseña a "cerrar el anillo al final".
- [ ] PlayMode tests del cast (KI-026). Documentación final de la evaluación.
- [x] Menú principal (Sandbox, Duelo «próximamente», Información, Créditos, Salir), calidad gráfica Baja/Media/Alta en Opciones y build **WebGL** para itch.io (`SpellSimulator/Build/WebGL (itch.io)`).
- [x] WebGL en equipos ajenos (KI-104): resuelto 2026-10-09.
- [ ] UI en VR: HUD, grimorio, lector de libros y menú son solo PC (KI-095, KI-054); pasar a world-space para Quest.
- [ ] Probar a mano la sexta y séptima tanda (HUD, inventario, grimorio, torre, VFX, sellos, calidad): nada de eso se verificó con teclado y mouse reales.

---

## ⚔️ MODO DUELO (post-evaluación)

### D1 — Arena y reglas
- [ ] Escena de arena con coberturas destructibles y una fuente de agua.
- [ ] `GameMode` Duelo: timer, `Health`/`DamageReceiver`, tabla de daño (SO), victoria y derrota.
- [ ] Tinta limitada con recarga expuesta. Mazo de sellos preparados con cargas.

### D2 — Rival IA
- [ ] `AICaster`: dibuja `SealTemplate` con velocidad y ruido (dificultad) y pasa por el mismo `SpellCaster`.
- [ ] Tácticas: cubrirse, contrarrestar (agua contra sellos rivales), presionar.

### D3 — Online
- [ ] Separar el estado autoritativo de la presentación; sincronizar trazos y eventos de cast (Netcode + Relay).

---

## Limpieza transversal
- [x] Decidir `_Recovery/0.unity` y `DebugCanvasCapture.png` (KI-024): borrados.
- [ ] Aprovechar las cabezas de pose del modelo (KI-025).

---

## Siguiente (backlog priorizado para quien continúe)
> Estado al 2026-10-10: tanda de la prueba manual (13 puntos) hecha y subida; falta probarla a mano (KI-123) y medir el reconocimiento de luz/raros (KI-124).
> Plan vigente de la octava tanda (controles, tinta, hechizos, runas, cinturón, mundo y portales, multijugador): [PLAN_OCTAVA_TANDA](PLAN_OCTAVA_TANDA.md).
000. **Estado al 2026-11-27:** rework del mapa hecho salvo el paso 10 (casitas). Lo siguiente es la prueba manual: [PRUEBA_MANUAL_MAPA](PRUEBA_MANUAL_MAPA.md) (KI-149).
00. ~~**Estado al 2026-11-19 (rama `rework-mapa`):**~~ (histórico) leer [STATUS](STATUS.md#-traspaso-2026-11-19-rama-rework-mapa--leer-esto-primero). Para el Archivo: construir la rotonda (fases 1-4 de [ARCHIVO_PLAN](Archivo/ARCHIVO_PLAN.md)), medir los puestos en Quest (KI-141) y probarlos a mano (KI-143). Mapa: pasos V y 3…12 del tracker de [MAPA_FLUJO_PLAN](MAPA_FLUJO_PLAN.md). Pendiente del lado de arte: repartir más plumas de los tamaños medios por el mundo.
0. **Reorganizar el mapa del modo Libre por flujo de aprendizaje** (aprobado 2026-11-16): seguir [MAPA_FLUJO_PLAN](MAPA_FLUJO_PLAN.md) — el tracker y el protocolo «avanzá con el mapa» están al principio del documento.
1. **Probar a mano** lo hecho (ver M7) y corregir lo que aparezca. Es lo que más valor da ahora.
2. ~~WebGL/itch.io (KI-104)~~ resuelto 2026-10-09.
3. **Reconocimiento agua vs viento** (KI-105): juntar sellos mal leídos como fixtures (`Tests/Fixtures`, ver su README) y, con ~20 casos,
   afinar un desempate por estructura (cantidad de trazos rectos cortos) o reentrenar el modelo en la referencia.
4. **Más hechizos prearmados + descubrirlos todos** y **crear/guardar hechizos propios** (ver `PLAN_OCTAVA_TANDA.md`, «Pendientes agregados»).
4b. **Guardar hechizos** (M6b H1 y H5, ADR-034): `SpellLibrary` en `persistentDataPath`, guardar lo dibujado, renombrar, borrar.
5. **Quest** (M7): build, perfilado, UI en world-space (KI-095, KI-085, KI-049, KI-102).
6. ~~Pendientes menores~~ hechos 2026-12-10: estación de viento medida (`HarnessWindProbe`), fuente serif (KI-093: Lora) y configurar teclas (Ajustes → Teclas).
   Queda el multijugador en el menú («próximamente»).
7. **Modo Duelo** (D1–D3) después del modo Libre.
