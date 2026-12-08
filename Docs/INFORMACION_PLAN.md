---
tags: [plan, ui, tutoriales, textos]
---
# Plan: carteles, libros y fuentes de información (PC2)

Pedido de Tamara (2026-12-07): mejorar carteles, libros y todas las fuentes de **información y tutoriales** del juego. Pensar el flujo y
las palabras, y sumar gráficos: símbolos, controles y dibujitos de objetos.
**Estado: APROBADO por Tamara el 2026-12-07.** Se implementa por etapas (E1 → E6, §7), cada una con capturas.

Capturas del estado actual: [Capturas/informacion/](Capturas/informacion/) (más las de [Capturas/tutoriales/](Capturas/tutoriales/) y `Capturas/T1_*`, `T2_*`).
Planes relacionados: [TUTORIALES_PLAN](TUTORIALES_PLAN.md) (atriles), [MAPA_FLUJO_PLAN](MAPA_FLUJO_PLAN.md) §5, §8, §17-18, [UI_ESTETICA](UI_ESTETICA.md)
y [GAME_DESIGN#controles](GAME_DESIGN.md#controles), que sigue siendo la fuente única de los controles.

## 1. Decisiones de Tamara (entrevista del 2026-12-07)

| # | Tema | Decisión |
|---|---|---|
| I1 | Tono | **Voseo cálido**, rioplatense y cercano: «Agarrá la pluma y dibujá un círculo». |
| I2 | Cantidad | **Un dibujo y una línea** por cartel o tutorialcito. Lo largo va a los libros. |
| I3 | Vocabulario | **Mezcla**: canon de WHA para lo mágico (sigilo, signo, glifo, sello, círculo, tinta, pluma) y palabras comunes de juego para lo demás (hechizo, inventario, objeto). Ver el glosario (§4). |
| I4 | Controles | **Ícono y nombre corto**, por ejemplo `[E] Agarrar`. **Cambian solos** según el dispositivo: teclado y mouse, mandos o manos. |
| I5 | Gráficos | **Íconos de controles, glifos dibujados y dibujitos de objetos.** Sin mini-secuencias por ahora. |
| I6 | Estilo | **Tinta sobre pergamino**: línea de pluma marrón oscura y relleno de acuarela suave, como ilustración de libro de WHA. |
| I7 | Producción | **SVG hecho a mano, exportado a PNG** en un atlas. Tamara revisa primero una hoja de muestra. |
| I8 | Orden | **Mismo orden de aprendizaje, mejor explicado.** No se mueve nada del mapa. |
| I9 | Lo largo | **Libros y grimorio.** Los carteles dicen qué hacer en ese lugar, los libros explican el porqué y el lore, y el grimorio sirve de repaso y tiene los controles. |
| I10 | Alcance de la 1.ª tanda | Hoja de íconos SVG, carteles con ícono, textos reescritos, y grimorio y lector. |

## 2. Inventario (qué hay hoy)

| Fuente | Dónde (código) | Cuándo aparece | Formato | Gráficos | Problemas |
|---|---|---|---|---|---|
| Notas del tutorial de la torre (salteo, terraza, pisos 2 y 1, planta baja) | `Editor/Map/MapTutorial.cs:172-813` y `World/VrTutorialTexts.cs` (VR) | Primer minuto, de arriba hacia abajo | TMP 3D (Nunito) sobre una placa de pergamino | Ninguno | Solo teclas de PC. A la versión VR le faltan TraceEarth, Column, Ring y Door, y Cloth no coincide con PC. Letra chica y gris. Mezcla teclas con instrucciones. |
| Carteles de madera (Archivo, campos, laboratorio, estructuras) | `Editor/Map/CanvasDesigns.Practice.cs:222` (`Sign`); textos en `MapStructures*.cs`, `MapLab.cs:1428-1455` | Del Nexo en adelante | TMP 3D (Lora), `<b>título</b>\nhint` | Ninguno; `SealPlaque` aparte | Tienen 3 a 5 líneas («Probá hechizos… 1 Elegí… 2 Mirá… 3 Tocá… 4 Mirá…»). Nombran «E» y «Backspace» sin equivalente VR. No muestran el sello. |
| Postes con flechas | `World/Map/Signposts.cs:47-67`, `Editor/Map/MapSignposts.cs` | Nexo y entrada del Archivo | TMP 3D (Lora) en flechas pintadas | Color por zona | Están bien (una palabra). Falta un ícono por destino. |
| Tablero del mapa | `Editor/Map/MapTowerMap.cs`, `World/Map/TowerMap.cs` | Nexo | Mallas y TMP; ayuda distinta en PC y VR | Números y rombos | La leyenda de 19 entradas en letra diminuta no se lee a 2 m. Hay que apuntar a los números para enterarse. |
| Tiendas | `Editor/Map/MapRestocker.cs` | Bazar del Archivo | TMP (títulos en Lora, notas en Nunito) | Ninguno | Notas con teclas de PC («desde el grimorio (T)»). |
| Libros del mundo | `Data/Lore/glifos.json` (15 libros), `Data/Spells/*.json`, `Learning/LibraryBook.cs` | Torre (Tomo I/II), Archivo, campos y late game | Atril 3D con luz que late; HUD «E: leer» | Farol o estandarte al leer | La pista «E: leer» es fija. |
| Lector de libros | `UI/BookReaderUI.cs`, `UI/Hud.uxml:95-120` | Al leer | UI Toolkit (Lora) | Glifo animado (`GlyphSketch`) | El pie («← → Z X», «Esc cerrar», «Clic en la hoja») sale igual en VR. |
| Grimorio | `Learning/GrimoireTexts.cs`, `Learning/Grimoire.cs` | Siempre (T / Y) | Libro 3D, TMP (Lora) | Glifos y sellos trazados | La página Controles es la misma en PC y VR (lista PC, después «Realidad virtual» con mandos) y **no incluye las manos**. Es mucho texto corrido. |
| HUD: pistas junto a la mira, panel de contexto, avisos | `UI/HudController.cs`, `Player/PlayerInteractor.Hints.cs`, `UI/ControlScheme.cs`, más de 60 `Hud.Notify` | Al apuntar o agarrar algo | UI Toolkit; en VR, cuadro flotante (`VrUiPanel`) | `keycap.png`, miniaturas 3D | `ControlScheme` ya traduce E→Agarre, etc., pero solo a texto. Los avisos no tienen ícono. |
| Controles VR | `Player/VrControlsPanel.cs`, `UI/VrHandHelpText.cs`, `Player/VrWristHotbar.cs` | Clic del stick izquierdo mantenido, palma hacia la cara, muñeca | `VrCard` (UI Toolkit → textura) | Ninguno | Solo texto; hay tres lugares que repiten lo mismo. |
| Menú y diálogo de salteo | `UI/MainMenu.*`, `MainMenu.Tutorial.cs` | Inicio | UI Toolkit | Logo | — |
| Laboratorio (consolas, tira de ayuda, lentes) | `MapLab.cs:621-790`, `Lab/LabHelpStrip.cs`, `Lab/LabGazeTagPresenter.cs` | En el laboratorio | TMP y UI Toolkit | Íconos de malla; grilla de glifos (`LabGlyphIcons`) | Las lentes son de vr-menu-ui; acá solo se revisan las palabras. |
| Atriles de práctica | `World/Map/TutorialChallenges.cs`, `Editor/Map/MapTutorialStations.cs`, `Lab/SealPlaque.cs` | Archivo y campos | Lienzo con plantilla fantasma y plaquita del sello | Sello con LineRenderer | Son de PC1 (TUTORIALES) y de vr-tutoriales-perillas (KI-169). Acá solo van los textos de sus carteles. |

**Gráficos que ya existen:** `UI/Sprites/*.png` (keycap, slot, parchment, seal, quill, star, warn…). No hay íconos de controles ni SVG.
Los glifos se dibujan siempre desde `TemplateStrokes` del diccionario.

## 3. Flujo propuesto (mismo orden, una idea por parada)

La regla en cada parada: **cartel = ícono o dibujo + una línea de qué hacer**. El porqué está en el libro de esa misma zona, y el grimorio
repasa lo que ya se vio.

| Etapa | Parada | Qué aprende | Cartel nuevo (dibujo + línea) |
|---|---|---|---|
| 0 | Salteo | Elegir | 🖐 palanca · «Mové la palanca para ir directo al Nexo.» |
| 1 Terraza | Moverse | Caminar y mirar | `[mover]` + `[mirar]` · «Caminá hasta la viga.» |
| | Agacharse | Agacharse | `[agacharse]` · «Agachate para pasar por abajo.» |
| | Saltar | Saltar | `[saltar]` · «Saltá el muro bajo.» |
| 2 Piso 2 | Agarrar | Agarrar y soltar | `[agarrar]` + dibujo de caja · «Agarrá las cajas y despejá la rampa.» |
| | Dejar flotando | Mover en el aire | `[agarrar]` + lienzo · «Llevá el lienzo hasta el papel fantasma.» |
| | Girar | Rotar | `[girar]` + lienzo · «Girá el lienzo hasta ponerlo de pie.» |
| | Arrojar | Arrojar | `[arrojar]` + diana · «Tirale una caja a la diana.» |
| 3 Piso 1 | Tinta | Pluma y tintero | dibujo de pluma + tintero + `[recargar]` · «Mojá la pluma en el tintero.» |
| | Libro | Leer | dibujo de libro + `[usar]` · «Leé el Tomo II.» |
| | Sigilo | Calcar | **glifo de tierra dibujado** · «Calcá el sigilo de tierra.» |
| | Columna | Signo | **glifo de columna** · «Sumale una columna.» |
| | Círculo | Cerrar | **anillo** · «Cerrá el círculo y lanzá.» |
| | Tela | Primer uso libre | **sello de viento** + tela · «Volá la tela con viento.» |
| 4 Planta baja | Puerta | Resolver solo | **3 sellos chicos** (viento, tierra, agua) · «Abrí la puerta como quieras.» |
| Nexo | Poste | Orientarse | Flechas con **ícono de destino** (torre, matraz, libro, gota…) |
| | Tablero | Mapa | Leyenda con íconos grandes en vez de 19 renglones; la etapa sugerida late (ya existe) |
| Archivo, campos | Carteles de estación | Practicar un hechizo | Nombre + **sello dibujado** + una línea («Lanzá la luz a la lámpara.»). Lo demás, en el libro del atril. |
| Laboratorio | Entrada | Medir | Dibujo de lentes + «Armá un hechizo, lanzalo y miralo con las lentes.» |
| Siempre | HUD y avisos | Lo que tenés a mano | Pistas con **ícono del control** (`[E]`, `[Agarre]`, `🤏`) |
| Siempre | Grimorio, Controles | Repaso | Una página **por dispositivo** (solo el que estás usando) y tabla ícono → acción, agrupada como en GAME_DESIGN. |

## 4. Guía de estilo de textos

**Voz:** voseo con acento correcto (agarrá, dibujá, mirá, soltá, tirá, leé). Imperativo y en segunda persona. Una idea por frase.
**Largo:** cartel ≤ 60 caracteres en una línea (dos como máximo en los de estación). Avisos del HUD ≤ 50. Página de libro: libre, pero
párrafos de ≤ 3 oraciones.
**Formato:** el título va en Lora, solo en carteles de zona. La instrucción va en Nunito. Los controles **nunca se escriben a mano**: se
pone el token (`{agarrar}`) y el juego dibuja el ícono del dispositivo en uso. Se resalta en negrita solo el objeto o glifo clave.
**Números de paso:** solo donde hay secuencia real (piso 3: 1-2-3). No en carteles sueltos.

### Glosario (usar SIEMPRE esta palabra)

| Usar | Significa | No usar |
|---|---|---|
| **sigilo** | el glifo central que da el elemento | runa (es otra cosa: objeto de piedra/metal), símbolo |
| **signo** | glifo modificador alrededor del sigilo | modificador (solo en docs), marca |
| **glifo** | cualquiera de los dos (sigilo o signo) | dibujo, símbolo |
| **círculo** | el anillo que cierra el hechizo | anillo (salvo el de los portales), aro |
| **sello** | sigilo + signos + círculo, el dibujo completo | hechizo dibujado, conjuro |
| **hechizo** | lo que sale al lanzar | spell, magia (como sustantivo contable) |
| **lanzar** | disparar el hechizo | castear, tirar (tirar = arrojar objetos) |
| **lienzo** / **libreta** | superficie para dibujar | papel (salvo «papel fantasma»), hoja suelta |
| **caballete** | el soporte en A | atril (atril = donde está el libro) |
| **atril** | el soporte del libro | — |
| **pluma** | cualquier herramienta de dibujo (lápiz, pincel…) en textos generales | lapicera, birome |
| **tinta**, **tintero**, **frasco** | — | cartucho (solo en el HUD) |
| **grimorio** | tu libro-menú | libro de hechizos, menú |
| **agarrar** / **soltar** / **arrojar** / **dejar flotando** | acciones de objetos | tomar, lanzar (para objetos), coger |
| **inventario** | los 3 lugares de la mano | slot, hotbar |
| **Nexo**, **Archivo**, **campo de…** | nombres de lugares (con mayúscula el Nexo y el Archivo) | spawn, biblioteca 2, zona |
| **Agarre**, **Gatillo**, **Stick**, A/B/X/Y | botones de los mandos | grip, trigger |
| **pellizcar**, **puño**, **palma** | gestos de las manos | pinch, gesto |

**Evitar:** anglicismos (spawn, slot, grip, castear), «presione/oprima», «usted», nombrar teclas en texto fijo, explicar teoría en un
cartel, «etc.», abreviaturas («der.», «izq.»: escribir completo o usar el ícono).

## 5. Gráficos a hacer

Estilo (I6): trazo de pluma marrón `#3B2A1E` de 2-3 px a 64 px, relleno de acuarela suave con la paleta de [UI_ESTETICA](UI_ESTETICA.md) (crema
`#F2E6C4`, latón `#DBA83F`, acento por elemento) y borde un poco irregular. Se dibuja a mano en SVG (viewBox 64×64) y se exporta a PNG de
128 px en un **atlas**. Carpeta: el atlas va a `Assets/_Project/Art/Icons/`; el generador y los SVG fuente, a `Tools/Icons/` (`node Tools/Icons/build.mjs`; la hoja de muestra se rasteriza con Chrome headless). **E1 aprobada el 2026-12-07** ([muestra](Capturas/informacion/E1_muestra_iconos.png)).

| Grupo | Íconos (aprox.) | Cómo se generan |
|---|---|---|
| **PC** | teclas (E, Q, R, V, F, T, Tab, Esc, Shift, Espacio, C, Z, X, 1-3, WASD), mouse (clic izq., clic der., rueda, mover) | SVG a mano: tecla de pergamino con la letra en Lora |
| **Mandos Quest** | Gatillo, Agarre, A, B, X, Y, Stick izq./der. (mover, clic, arriba/abajo, costados), botón de menú | SVG a mano: silueta del mando con la parte que se usa coloreada |
| **Manos** | Esquema aprobado (vr-manos, 2026-12-07): pellizco índice-pulgar y arrastrar con la izquierda (moverse); señalar con el índice izquierdo y tocar el dedo mayor con el pulgar (teletransporte); pellizco del dedo mayor derecho y golpe al costado, arriba o abajo (girar, saltar, agacharse); cerrar la mano (agarrar), abrirla (soltar), abrirla moviéndola (arrojar); índice estirado sobre el lienzo (dibujar); pellizco índice-pulgar derecho (usar herramienta o botón); mojar el índice (tinta); palma izquierda a la cara (barra; con pellizco, menú); tocar una celda con el índice derecho. El pellizco ya **no** agarra. | **Calcadas de Tabler Icons** (MIT, `Tools/Icons/LICENCIAS.md`) y pasadas a tinta, sin relleno, por pedido de Tamara. Solo pueden cambiar los umbrales, no el esquema. Antes de tocar `GAME_DESIGN`/`GrimoireTexts` en esa parte, avisar a vr-manos. |
| **Objetos** | pluma, tintero, frasco, lienzo, libreta, caballete, libro, grimorio, caja, sello, lentes, palanca, puerta, diana, roca, tela | SVG a mano |
| **Destinos** (postes y tablero) | torre, Nexo, laboratorio (matraz), Archivo (libro abierto), agua (gota), tierra (roca), fuego (llama), viento (remolino), tiendas, portal | SVG a mano |
| **Glifos y sellos** | los que nombran carteles y tutoriales | **No se dibujan a mano**: se generan desde `TemplateStrokes` del diccionario (como `GlyphSketch`), con el mismo trazo de tinta. Así nunca difieren de lo que reconoce el juego. |

Exportación de SVG a PNG: con Node (está instalado) y un rasterizador (`@resvg/resvg-js` por `npx`, en una carpeta propia) o con un
canvas en el navegador integrado. Se decide en la etapa E1. El atlas se convierte en un **`TMP_SpriteAsset`** (los carteles y el grimorio
son TMP y usan `<sprite name="key_e">` en línea) y los mismos PNG sirven a UI Toolkit (HUD y lector). El sprite asset se crea por script de
Editor, nunca a mano.

## 6. Cómo se arma (código)

1. **`ControlGlyphs` (lógica pura + test EditMode):** traduce tokens a ícono y nombre según `ControlScheme`. Por ejemplo, `{agarrar}`
   da `<sprite name="key_e"> Agarrar` en PC, `<sprite name="vr_grip"> Agarre` con mandos y `<sprite name="hand_fist"> Puño` con manos.
   La tabla de acciones vive en un solo dato (`Data/Info/controles.json`). Es el primer paso hacia «generar los textos de controles desde
   un solo dato» (pendiente en STATUS); `PlayerInputReader` **no se toca** (es de vr-manos).
2. **`InfoSign` (componente runtime):** reemplaza el texto fijo de un cartel por `id` → texto de `Data/Info/carteles.json` con tokens,
   más un ícono o sello opcional. Se refresca cuando cambia el dispositivo (sin `Update`: evento de `ControlScheme`). Reemplaza a
   `VrTutorialTexts`.
3. **Grimorio:** la página de controles se arma desde `controles.json` filtrada por dispositivo (`GrimoireTexts` deja de repetir la tabla).
4. **Lector y HUD:** el pie del lector y las pistas usan los mismos tokens (`HudHints` → `ControlGlyphs`).
5. **Textos de libros y avisos:** se reescriben en el lugar (`glifos.json`, `Data/Spells`, `Hud.Notify`) con la guía del §4.

## 7. Tareas y reparto

**PC2 (esta sesión), por etapas chicas con capturas antes y después:**
- **E1. Hoja de íconos:** unos 12 SVG de muestra (3 por grupo) y una hoja PNG para que Tamara apruebe el estilo. Después, el set completo
  y el atlas con su `TMP_SpriteAsset`.
- **E2. `ControlGlyphs` + `controles.json`** con test EditMode. Pistas del HUD y pie del lector con íconos (capturas en Play: PC; VR con
  `VrUiPanel`). Coordinar con vr-menu-ui (dueña de la HUD y `SpellUI.uss`).
- **E3. Grimorio:** página de Controles por dispositivo, con íconos y la sección de manos.
- **E4. `InfoSign` + `carteles.json`** con todos los textos reescritos (torre, Archivo, campos, laboratorio, tiendas). El componente y los
  datos se commitean en `pc2`, y hasta el Build se prueba en Play agregándolo por MCP sin guardar la escena. **Necesita `MapBuilder.Build()`**, que desde el 2026-12-07 se corre en la PC2 (ver «Reparto»).
- **E5. Libros y avisos:** reescritura de `glifos.json`, `Data/Spells` (`Description`, `HowTo`, `hint`) y los `Hud.Notify` con el glosario.
  Sin cambiar ids ni el orden de los libros.
- **E7. Resplandores de lo que hay que tocar** (pedido de Tamara del 2026-12-07): en los tutoriales brilla el objeto del paso actual (libro, lienzo, pluma,
  tintero, roca, puerta, caballete…). Se apaga al usarlo y pasa al siguiente. Fuera de los tutoriales también marca objetos clave que todavía no se usaron.
  Es un componente runtime (`InteractHint`) que escucha los pasos del tutorial (`TowerTutorial` y los eventos de agarrar, leer y lanzar) **sin cambiar su
  diseño**: una tabla paso → objetos, en datos. Reusa `Rendering/OutlineHighlight` (el contorno cálido de los libros, con `SetStrength`, sin `Update`
  por objeto: un solo pulso compartido). Se le muestran a Tamara **2 estilos con capturas** para que elija: **A)** contorno de tinta dorada que late;
  **B)** halo suave con destellos de tinta que suben (partículas baratas, presupuesto de Quest). Coordinación: los faroles de los tutorialcitos
  (KI-169) son de vr-tutoriales-perillas, y los cambios de diseño de `TutorialChallenges` necesitan el sí de Tamara; acá solo se resalta, no se cambian pasos ni atriles.
  **Estado (2026-12-07):** Tamara eligió el **estilo A**. Hecho para la torre-tutorial (`InteractHint` + `InteractHintRules`, tanda «info» §5). Usa
  `OutlineHighlight.SetStyle` con un pulso compartido. Pendiente: lo de «fuera de los tutoriales», que por ahora cubre el contorno de `OutlineHighlight.AutoApply`.
- **E6. Smoke:** +1 chequeo en `HarnessPlaySmoke` (cada `InfoSign` resuelve su id y sus tokens en los 3 esquemas), CHANGELOG y UI_ESTETICA.

**Reparto (cambiado el 2026-12-07):** todo el desarrollo pasa a la PC2; la PC1 solo compila builds y prueba. Esta sesión hace también lo que antes era
de PC1, siempre con el candado (con «Build» en `Logs/unity.lock/owner`): compilación limpia, `MapBuilder.Build()`, smoke y commit inmediato de
`Pradera.unity` (y `Data/MapOverrides.json` si cambió) con pathspec. Después, push de `pc2`. Lo que incluye:
- En `Editor/Map/*` (`MapTutorial`, `MapStructures*`, `MapLab`, `MapRestocker`, `MapSignposts`, `MapTowerMap`): poner `InfoSign` con su
  `id` en cada cartel en lugar del string fijo, agregar el ícono de destino en las flechas y la leyenda con íconos del tablero, y después
  `MapBuilder.Build()`.
- `TutorialChallenges` y los carteles de las estaciones (`Sign_*` de atriles): usar los textos nuevos de `carteles.json`. Si el cartel muestra el sello con `SealPlaque`
  o con el ícono generado se decide con Tamara (es diseño de tutoriales).

**Coordinación:**
- **vr-manos:** esquema final de gestos (pregunta enviada el 2026-12-07). Los íconos de manos y los textos de VR esperan esa respuesta. Si
  cambia un control: `GAME_DESIGN.md`, `GrimoireTexts.cs` y `PlayerInputReader` juntos, con vr-manos.
- **vr-menu-ui:** fuente de la UI (KI-164) y HUD. E2 toca pistas y avisos: hay que acordar quién edita `HudController`/`SpellUI.uss`.
- **vr-tutoriales-perillas:** linternas y tinta guía (KI-169). Acá solo van palabras de sus carteles.
- **limpieza-atriles:** saca atriles y cuadros inútiles. Antes de E4, confirmar qué carteles quedan.

## 8. Riesgos

- **Detección del dispositivo:** si `ControlScheme` se equivoca (por ejemplo, mandos apoyados con las manos), el cartel muestra otro
  control. Mitigación: el aviso de «cambiaste a manos» ya existe; el cartel se refresca con el mismo evento.
- **Legibilidad en Quest:** íconos a 128 px en un cartel a 1,5 m deberían alcanzar (mínimo de UI_ESTETICA: unos 6 cm). Se verifica con
  capturas en el APK.
- **Atlas de TMP:** si se regeneran las fuentes cambian los GUID (UI_ESTETICA). El sprite asset es independiente de la fuente.
- **Muchas sesiones tocan HUD y grimorio:** cada etapa se commitea sola, con pathspec.
