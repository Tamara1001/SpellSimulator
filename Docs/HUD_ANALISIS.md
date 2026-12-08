---
tags: [doc, ui, hud, analisis]
---
# Análisis de la UI del HUD (PC, VR y Lentes del laboratorio): 2026-12-07

Sesión `hud-ui` (PC2). **Solo análisis y plan:** no se tocó código. Fuente: lectura del código en `pc2` (`ddb2c472`) y las capturas
`Docs/Capturas/ki164_despues.png` y `lentes_despues.png`. Ninguna medida de VR está tomada en el visor: los tamaños angulares salen
de las constantes del código (ver «Cómo se calculó»). Las capturas que faltan están pedidas en `Logs/tanda/hud-ui.md`.

Dueñas para no pisarse: el **menú** y `SpellUI.uss` son de vr-menu-ui; el **brillo de interacción** (`InteractHint`, E7) y los
**textos con tokens** de controles (`ControlGlyphs`, E2/E5 de [INFORMACION_PLAN](INFORMACION_PLAN.md)) son de info-tutoriales; el
**resaltado de agarre** es de vr-agarre. Este documento solo señala; cada arreglo va a su dueña.

<!-- PC -->
## 1. PC: inventario

Un solo `UIDocument` (`Assets/_Project/UI/Hud.uxml` + `SpellUI.uss`, `SpellPanelSettings`: *Scale With Screen Size* 1920×1080,
match 0,5). Lo maneja `UI/HudController.cs` (+ `.Health.cs`). La mira es aparte: un `Image` de uGUI en la escena.

| Elemento | Qué muestra | Código | Dónde en pantalla | Tamaño |
|---|---|---|---|---|
| Mira | punto blanco fijo (uGUI `Image` del objeto `Crosshair` de la escena) | escena; `CrosshairSwap.cs` existe pero **no está en ninguna escena ni prefab** | centro | — |
| Pistas junto a la mira (`hover-key`) | keycaps «E Agarrar · Tab Vista completa · R Recargar», o la ayuda de la perilla | `HudController.UpdateHover` (:513), texto de `PlayerInteractor.Hints.cs` (`HoverHintTable`) | 22 px a la derecha y 10 px abajo del centro | 16 px, crema con contorno negro |
| Panel de contexto, fila principal | nombre de lo equipado, puntos de grosor, gota + barra + «Tinta 73 %» y clase, pistas de teclas | `RefreshInventory` (:602), `UpdateInk` (:524), `BuildWidths` | abajo al centro, sobre la barra | 16 px; barra de tinta 96×7 px |
| Panel de contexto, fila secundaria | lo agarrado con la otra mano, página «3/8», hasta 7 pistas | `HudText.SecondaryHints` | debajo de la principal | 16 px |
| Barra (hotbar) | distintivo de cinturón, grimorio [T], mano secundaria [E], mano principal [1-3], cartuchos de tinta [V] | `Bind` (:235), `FillSlot`, `RefreshCartridges` (:165) | abajo, 18 px del borde | slots 64 px, nombre 16 px recortado a 84 px |
| Vida | corazón + barra 300×16 + «%» | `HudController.Health.cs` | arriba al centro (26 px) | 18 px; aparece al recibir daño (`VitalityRules.BarHold`) |
| Desmayo | pantalla oscura 92 % + título | `.Health.cs:51` | pantalla completa | 40/22 px; **solo PC** |
| Avisos | tarjetas de pergamino con ícono (pluma, advertencia, estrella) | `RefreshNotices` (:791), modelo `Player/HudModel.cs` (`Hud`, máx. 6) | arriba a la derecha (56 px, 32 px), 340 px de ancho | 16 px tinta oscura |
| Lector de libros | modal de dos páginas | `UI/BookReaderUI.cs`, `.reader` en USS (Lora) | centro | — |

Se oculta todo (salvo avisos) con el grimorio a pantalla completa, el lector o el menú (`UpdateHidden`, :497).

## 2. PC: problemas

**Legibilidad**
- **P1. Todo a 16 px.** Pistas, nombres, tinta, avisos y nombres de slot comparten 16 px (`SpellUI.uss` :47, :189, :218, :422, :591, :970).
  A 1080p está bien; en una notebook a 1366×768 el escalado (match 0,5) lo deja en ~12 px. No hay jerarquía: el nombre de lo equipado
  pesa lo mismo que «Tinta 73 %» y que siete pistas seguidas.
- **P2. Nombres de slot recortados.** «Grimorio» se ve «Grimor» (captura `ki164_despues.png`): `.slot-name` mide 84 px, la negrita
  de Nunito no entra y la elipsis no se dibuja. Bug chico de USS (dueña: vr-menu-ui).
- **P3. Pistas junto a la mira sin fondo.** Texto crema de 16 px con contorno de 1 px sobre lo que se mire: sobre el pergamino del
  grimorio o el pasto al sol se lee mal (captura `ki164_despues.png`, «E Agarrar»). El resto del HUD tiene fondo.
- **KI-164 ya está arreglado** (`075505c5`: `:root` y `.reader` con `-unity-font-definition`), pero `KNOWN_ISSUES.md` lo sigue
  marcando «abierto». Falta cerrarlo y revisar a mano el desborde (UI_ESTETICA, «Pendiente»).

**Lo que tapa la vista**
- **P4. Las manos de PC se pisan con la barra.** Los brazos (`BrazosPC`) ocupan el tercio de abajo, justo donde está la barra; la
  barra se dibuja encima de las manos (`ki164_despues.png`). Falta ver con captura qué pasa con el panel de contexto cuando se sostiene
  una hoja o la libreta delante (Tab).
- **P5. Las etiquetas de los Lentes salen debajo de la mira** (ver §6): la placa del objeto mirado queda en el centro de la vista,
  entre la mira y lo que se quiere ver.

**Información redundante o que falta**
- **P6. La tinta se muestra tres veces:** gota + barra + «Tinta 73 %» en el contexto, una barrita en el slot y el cartucho con contador
  y 5 rayitas. Más el aviso «Tinta Normal 73 %» al apretar R (`PlayerInteractor.cs:407`).
- **P7. La mira nunca cambia al apuntar algo.** `CrosshairSwap` (sprite «idle» / «selected» según `HoverInteractable`) está escrito
  pero ningún objeto lo tiene: la mira de la escena es un `Image` suelto. Lo único que avisa que algo se puede agarrar es la pista de
  texto junto a la mira. Arreglo: agregar el componente al objeto `Crosshair` desde el setup del mapa (necesita Build) o borrar el
  script. Tampoco distingue *agarrable* de *se aprieta*; con el brillo de E7 (info-tutoriales) puede alcanzar.
- **P8. Avisos con teclas de PC escritas a mano.** «recargá con R junto a un tintero» (`PhysicalTool.cs:425`), «apuntalo y apretá R»
  (`PlayerInteractor.cs:236`), «V cambia la activa» (:251), «(T)» (`Grimoire.cs:285`), «(Esc)» (:950). Las pistas sí se traducen al
  control en uso (`ControlScheme`), los avisos no: con gamepad o en VR dicen teclas que no existen. Lo resuelve E5 de info-tutoriales
  (tokens `{recargar}`); hasta entonces es un bug visible en VR.
- **P9. Acentos y voseo desparejos en avisos:** «Necesitas el cinturon», «Pagina», «Ya estas», «recarga / apoya / apunta», «estacion»,
  «todavia», «volvio», «Sin lugar para mas» (`grep Hud.Notify`). Va con E5 de info-tutoriales (guía de estilo §4).
- **P10. Dos estilos para «Descubriste».** El de glifos usa el id `disc` (tarjeta con estrella, `HudController.cs:911`); el de
  hechizos usa `discovery` (`Discovery.cs:106`) y sale con la pluma común. Bug de una palabra.
- **P11. «Sin cartuchos» como `x0`.** Sin cinturón ni tinta se ve un frasco vacío con `x0`: ruido permanente para quien todavía no
  encontró tinta.
- **Falta (PC):** ningún aviso cuando E no agarra nada útil (se apunta a algo no interactuable: la mira simplemente no cambia), ni
  cuando la mano principal está ocupada y se intenta agarrar otra herramienta. Ver R2 en §7.

## 3. VR: inventario

En VR la pantalla de UI Toolkit no llega al visor, así que `Player/VrUiPanel.cs` dibuja **el mismo** documento del HUD en una
RenderTexture de 1920×1080 y la pega en un quad (`VrUiQuad`, `Sprites/Default`, cola 4000). El resto son tarjetas `UI/VrCard.cs`
(UI Toolkit, cada una con su panel) ancladas a la mano o al mundo, objetos 3D y TMP en el mundo.

| Elemento | Qué muestra | Código | Dónde vive | Texto |
|---|---|---|---|---|
| **Panel del HUD** | el HUD de PC sin la barra (`HudController.cs:281`): contexto (herramienta, tinta, pistas), vida, avisos y pistas de la mira | `VrUiPanel.cs:21`, `LateUpdate` :120 | **1,7 × 0,96 m a 1,6 m**, 5 cm bajo los ojos; sigue solo el giro horizontal (zona muerta 22°, lerp); no sigue la inclinación | 16 px = 14 mm a 1,6 m ≈ **0,5°** |
| ↳ pistas de la mira | «Agarre: Agarrar» (traducidas por `ControlScheme`) | `HudController.UpdateHover` | **centro del panel**, no donde apunta el rayo | 0,5° |
| ↳ contexto | herramienta, tinta %, pistas | | ~0,48 m bajo los ojos, **≈ −17°** | 0,5° |
| ↳ vida | barra y % | `.Health.cs` | **≈ +14°** | 18 px |
| ↳ avisos | tarjetas de pergamino | | **≈ 23° a la derecha y 13° arriba**; con la zona muerta pueden quedar a más de 40° | 0,5° |
| Panel del menú y lector | menú principal, lector de libros | `VrUiPanel.cs` | 2,0 m a 1,3 m, quieto; rayo + gatillo o pellizco | 1 px = 1,04 mm |
| Barra de la muñeca izquierda | slots, tintas, leyenda | `VrWristHotbar.cs`, `VrWristMath.cs` | tarjeta de 0,24 m sobre la muñeca; aparece al mirar el dorso (≤ 0,75 m) | nombres 16 px ≈ 6 mm (0,6–0,9°); leyenda 22 px ≈ 8 mm |
| Botones de mano (solo manos rastreadas) | 4 celdas | `VrHandButtons.cs` | bajo la muñeca, mismo gesto | 22 px ≈ 8 mm (~1°) |
| Ayuda de la mano derecha (solo mandos) | qué hace cada botón con lo que tenés | `VrHandHelp.cs`, `UI/VrHandHelpText.cs` | 0,22 m sobre la mano; al mirar la palma 0,45 s; queda quieta en el mundo | 22 px ≈ 10 mm (~1,15°) |
| Cartel de controles | tabla de controles | `VrControlsPanel.cs` | 0,95 m a 1,1 m, fijo; clic largo del stick izq.; se cierra a los 15 s | 20 px ≈ 17 mm (0,9°) |
| Cinturón | slots, grimorio, frascos (3D, sin texto) | `VrInventoryBelt.cs`, `VrBeltMath.cs` | radio 0,27 m a la altura de la cintura, sigue el giro (zona muerta 40°) | — |
| Libro en la mano | páginas del grimorio / libros | `VrHeldBook.cs:28` | página 0,17 × 0,23 m a ~0,4 m | cuerpo 6 mm (0,86°), chico 4,4 mm (**0,63°**) |
| Carteles del tutorial | instrucciones | `World/VrTutorialTexts.cs`, `World/FloatingNote.cs` | en el mundo | autosize 2–14 cm |
| Números de daño, rayo, arco de teletransporte | — | `Combat/DamageNumbers.cs`, `PlayerInteractor.cs:128`, `VrHandTeleport.cs` | mundo | — |

No hay mira en VR (el `Canvas` de la mira no se ve en el visor) ni pantalla de desmayo (solo un aviso).

## 4. VR: problemas

**Panel del HUD (el problema más grande)**
- **V1. Los avisos y la tinta quedan fuera de donde mirás.** El panel es más ancho que la zona cómoda de lectura (56° de ancho; lo cómodo
  es ±15–20°) y solo sigue el giro horizontal. Al dibujar mirás **abajo** (lienzo en la mesa o en la mano) y el panel se queda a la
  altura de los ojos: el contexto (−17°) y los avisos (+13°, 23° a la derecha) quedan a 40–60° de la mirada. Justo los avisos de «no se
  puede» («Sin lienzo», «Sin tinta») salen cuando estás mirando el papel.
- **V2. El panel se esconde detrás de las paredes.** `Sprites/Default` hace prueba de profundidad: cualquier cosa a menos de 1,6 m
  (pared, caballete, estante, la mesa del laboratorio) tapa el panel entero o parte. Es la misma razón por la que se sacó la barra
  («atravesaba objetos y se enterraba», `HudController.cs:279`). Hay que confirmarlo en el visor; en el Editor se ve con la captura V-2.
- **V3. Las pistas de la mira salen en el centro del panel, no donde apuntás.** «Agarre: Agarrar» aparece fijo delante de la cara
  (centro +22 px), aunque el rayo apunte a un objeto a la izquierda y abajo. Tapan el centro de la vista y no dicen *qué* se agarra.
- **V4. Texto a ~0,5°.** 16 px en el panel a 1,6 m es la mitad del mínimo cómodo de VR (~1–1,3°). Para estar en ~1° el HUD necesita
  ~32 px o un panel más cerca. Lo mismo, algo mejor, en la muñeca (nombres de slot de 6 mm ≈ 0,7°) y en el libro en la mano (letra
  chica a 0,63°).
- **V5. Texto de PC en VR.** Los avisos no pasan por `ControlScheme` (`HudController.cs:841` usa el texto tal cual): «recargá con R
  junto a un tintero», «Sin lugar para mas cartuchos», «apretá R». En VR la tinta se recarga mojando la pluma en el frasco. Lo mismo en
  la tira de ayuda del laboratorio (L6) y en carteles del tutorial sin versión VR (`Note_Tutorial_TraceEarth/Column/Ring`,
  `Note_Tutorial_Door`: `Editor/Map/MapTutorial.cs:611-615`, :706).

**Lo que falta**
- **V6. Nada avisa que algo se puede agarrar,** salvo el texto del centro del panel: el rayo no cambia de color, no hay háptico al
  apuntar y no hay mira. El contorno 3D (`Rendering/OutlineHighlight.cs`) existe pero lo usa solo `LibraryBook` (es de vr-agarre / E7).
- **V7. Agarrar algo que no se agarra falla en silencio** (PC y VR). No hay aviso ni háptico corto de «no».
- **V8. Avisos de «no se puede» sin háptico ni sonido** en VR: «Sin lienzo» (`PhysicalTool.cs:307`), «Equipá la pluma…», «Sin
  cartuchos», «ya está llena» (`PlayerInteractor.Vr.cs:155-167`). En VR un aviso que no se ve necesita un pulso que se sienta.
- **V9. Sin ícono de lentes puestas** (L2) y sin aviso de inventario/estado cuando la muñeca está escondida.

- **V10. La A deshace además de saltar** cuando la herramienta está en la mano derecha (`PlayerInputReader.cs:490` + :506; la X ya
  deshace siempre, :511). Explica que «deshacer» le saliera a Tamara de casualidad. Avisado a vr-manos (dueña del reader).
- **Hecho (tanda `hud-ui`, §0):** aviso de botones en VR. Vibración + cartelito «[X] Deshacer» junto a la mano; si no se puede,
  vibración doble y cartel gris tachado. Lo que sigue (aprender los controles al arrancar) es [CONTROLES_ARRANQUE_PLAN](CONTROLES_ARRANQUE_PLAN.md).

**Inconsistencias PC ↔ VR**
- En PC la tinta está en el contexto, en el slot y en el cartucho; en VR, en el contexto del panel y en la muñeca con otro formato
  («Clase N usos»).
- En PC el desmayo oscurece la pantalla; en VR solo hay un aviso de 5 s que puede no verse (V1).
- Las ayudas de VR viven en cuatro lugares distintos (panel, muñeca, palma derecha, cartel de controles), cada una con su tamaño
  (16, 20, 22 px) y su gesto.


## 5. Lentes del laboratorio: inventario

Nada del laboratorio usa UI Toolkit: todo es TMP en el mundo con la fuente por defecto de TMP (Nunito), igual en PC y VR. Lo único de
UI Toolkit es la pista junto a la mira y los avisos «Laboratorio: …».

| Elemento | Qué muestra | Código | Cuándo | Tamaño |
|---|---|---|---|---|
| Lentes (soporte en la repisa) | «Ponerse / Quitarse las lentes de tinta» en la pista de la mira | `Lab/InkLenses.cs:50`, colocado en `Editor/Map/MapLab.cs:1362` | E (PC) o agarre (VR) alterna `LabOverlay.Visible` (estático) | — |
| Etiquetas de mirada (6 en pool: papel, 4 cajas, atril) | papel: «Válido · fuego · calidad 87 %» + alcance, duración, área; caja: «Caja N · a X m»; atril: «Dibujo a mano / Vista previa» | `Lab/LabGazeTagPresenter.cs` (+ `LabGazeTags.cs`) | con lentes, objetivo a ≤ 25° (se va a 32°) y ≤ 4 m, máx. 4, sondeo 10 Hz | placa 0,9 × 0,26 m (papel) o 0,11 m, **0,42 m sobre el objetivo**, texto 0,5 (≈ 5 cm), crema sobre violeta oscuro |
| Pantalla «Vas a lanzar» | hechizo armado y sus filas | `Lab/LabBenchDisplay.cs`, `MapLab.cs:1212` | siempre (sin lentes) | 0,22–0,4 |
| Tira de ayuda | ayuda del control enfocado | `Lab/LabHelpStrip.cs`, `MapLab.cs:563` | al enfocar un control | 0,15 (1,5 cm), 2 renglones en 3,6 cm |
| Rótulos y lecturas de perillas | nombre y valor | `LabControl*.cs`, `LabStepperRow.cs`, `MapLab.cs:868` | siempre | 0,16 / 0,20 |
| Botones del banco | «Borrar dibujo», «Reiniciar sello», etc. | `MapLab.cs:760-769`, `:626` | siempre | **0,12** (1,2 cm) y 0,15 |
| Guía del papel del tutorial | plantilla fantasma y rayo | `Lab/TutorialPaperGuide.cs` | tutorial | — |
| `LabOverlay` v5 (32 TMP + 8 flechas) | — | `Lab/LabOverlay.cs:176-308` | **nunca**: `LateUpdate` vacío (:414) | se crea igual |
| `LabCounters` | — | `Lab/LabCounters.cs` | **nunca**: ningún `.unity`, `.prefab` ni script lo referencia | — |

## 6. Lentes: problemas

- **L1. La placa tapa lo que mide.** 0,9 m de ancho, sale donde mirás (≤ 25°) y a 0,42 m sobre el objetivo. Parado a 0,6–1 m del papel,
  la placa queda a la altura de los ojos y entre vos y el hechizo; en PC queda justo debajo de la mira (`lentes_despues.png`). Las de
  papel y atril están en la misma mesa y pueden pisarse (no hay separación entre placas).
- **L2. No se sabe si tenés las lentes puestas.** No hay ícono ni marco en el HUD; la única pista es que el soporte está vacío. Y
  `Visible` es estático: si salís del laboratorio con las lentes puestas, siguen «puestas» hasta volver a apretar el soporte o reiniciar
  el mundo (`InkLenses.cs:57`).
- **L3. Unidades y formato desparejos:** «Caja N · a 1.23 m» con formato de TMP (`{1:0.00}`, :142; hay que ver en la captura si sale
  punto, coma o el texto crudo) contra coma en el resto; «m²» en placas y «m2» en el CSV; alcance con 2 decimales; «Válido» en la placa
  y «VÁLIDO» en la pantalla; «fuego» y «Fuego».
- **L4. La placa del papel se trunca:** entran ~34 caracteres por renglón; «alcance 12,35 m · duración 3,20 s» puede pasar a un 4.º
  renglón y `Truncate` se come «área quemada».
- **L5. Texto chico:** botones del banco a 1,2 cm (debajo del mínimo de 1,5 cm de `LabPanelLayout.cs:36` y de los 6 cm a 1,5 m de
  UI_ESTETICA para carteles); tira de ayuda justo en 1,5 cm con 2 renglones. En VR, la etiqueta de 5 cm a 4 m da ~0,7°: en el límite.
- **L6. Texto de PC en VR:** la tira dice «Doble clic… Rueda: un paso.» también en VR (`LabHelpStrip.cs:121`), y la ayuda propia de VR
  de `LabControl` (:108) la pisa `BindingHelp` (`LabHelpStrip.cs:99`).
- **L7. Bugs chicos:** `Shader.Find("Sprites/Default")` sin chequeo de null y 12 materiales sin destruir (presenter, :59 y :68); el
  presenter tiene su propio `TryViewer` e ignora `LabLensGate.ViewerOverride`; la banda de resultado de `LabBenchDisplay` nunca se
  conecta en `MapLab` (:1224-1232), así que esa parte de la pantalla no se ve; `LabHelpStrip` queda con texto viejo si el control
  enfocado se destruye.
- **L8. Costo muerto en Quest:** `LabOverlay` crea y precalienta 32 TMP + 8 flechas y se suscribe a `SpellCompiled` sin dibujar nada.

## 7. Propuestas priorizadas

El 8/12 se congela. Orden sugerido: **bugs chicos ya**, **R1 mínimo** si Tamara lo aprueba (sin él el HUD de VR casi no se lee), y el
resto después de la entrega.

### Bugs (chicos, sin cambio de diseño)

| # | Qué | Dónde | Dueña | Costo |
|---|---|---|---|---|
| B1 | «Descubriste» de hechizos con la tarjeta de estrella como el de glifos (P10): id `discovery` → `disc` | `Learning/Discovery.cs:106` | libre (patch en `Logs/tanda/hud-ui.md`) | 1 línea |
| B2 | Nombres de slot recortados («Grimor») (P2): `.slot-name` a `max-width: 92px` y `font-size: 14px` o sin negrita | `SpellUI.uss:589` | vr-menu-ui | 2 líneas + captura |
| B3 | Cerrar KI-164 en KNOWN_ISSUES (ya arreglado en `075505c5`) y revisar desbordes con la captura H-1 | `Docs/KNOWN_ISSUES.md` | vr-menu-ui | doc |
| B4 | La mira no cambia (P7): poner `CrosshairSwap` en `Crosshair` desde el setup del mapa, o borrarlo | setup del mapa (necesita Build) | vr-menu-ui | chico |
| B5 | Avisos de «no se puede» con háptico en VR (V8): un `Haptics.Pulse` corto en «Sin lienzo», «Equipá la pluma», «Sin cartuchos» | `PhysicalTool.cs:307`, `PlayerInteractor.Vr.cs:155-167` | vr-manos (`PhysicalTool.cs` tiene cambios sin commitear de otra sesión) | 3 líneas |
| B6 | Textos de PC en avisos que se ven en VR (V5, P8): mientras llega E5, rama `PlatformDetector.IsVR` en los 3 más vistos («Sin tinta», «Tintero fijo… R», «Sin lugar para mas cartuchos») | `PhysicalTool.cs:425`, `PlayerInteractor.cs:236-239` | info-tutoriales (E5) | chico |
| B7 | Lentes: tira de ayuda con texto de VR (L6); `Shader.Find` con chequeo de null y destruir materiales (L7); distancia de caja con coma (L3) | `LabHelpStrip.cs:99,121`, `LabGazeTagPresenter.cs:59,68,142` | vr-menu-ui | chico |
| B8 | Después de la entrega: borrar `LabOverlay` v5 (L8) y `LabCounters` (huérfano), y conectar o sacar la banda de resultado de `LabBenchDisplay` | `Lab/` + `MapLab.cs` | vr-menu-ui | medio, necesita Build |

### R1. HUD de VR a la vista (rediseño, plan para aprobar)

**Problema:** V1–V4. El panel de 1,7 m a 1,6 m es una pantalla de PC colgada en el aire: muy ancho, muy lejos, no sigue la mirada
hacia abajo y lo tapan las paredes.

**Propuesta** (`VrUiPanel` y USS solo en VR; PC no cambia):
1. **Que no lo tape nada:** material del quad con `ZTest Always` (shader propio de 10 líneas o el de UI de URP), para que se dibuje
   encima del mundo como un HUD.
2. **Que siga la mirada también hacia abajo:** seguir la inclinación con zona muerta (p. ej. 15°), igual que hoy el giro. Al dibujar
   mirando el lienzo, el panel baja con vos.
3. **Letra al doble sin tocar el USS de PC:** en juego (no con el menú), `PanelSettings.scale = 2` mientras se dibuja en la textura. El
   cuadro sigue igual (1,7 m a 1,6 m), pero 16 px pasan a ocupar 32 px: **~1,0° en vez de 0,5°**. (Achicar el cuadro no sirve: la
   letra se achica con él). Con el menú abierto vuelve a 1, porque el menú está diseñado para 1920 px.
4. **Todo cerca del centro:** con la escala 2 la pantalla lógica mide 960 × 540, así que la esquina queda aún más afuera. En VR, una
   clase `.hud--vr` pone los avisos abajo al centro, sobre el contexto, y la vida arriba al centro, todo dentro de ±20° de la mirada.
5. **Pistas en el objeto, no en la cara:** en VR la pista de la mira se saca del panel y se dibuja en una `VrCard` chica junto al punto
   donde pega el rayo (el rayo ya calcula ese punto), con el nombre del objeto: «Agarre: Agarrar pluma».

**Riesgos:** con `ZTest Always` el panel tapa lo que tenga detrás; por eso el contenido queda junto y en el centro de abajo, y lo demás
de la textura es transparente. El `PanelSettings` es compartido: la escala se pone y se saca con el menú, como hoy la textura. Seguir la
inclinación puede marear si es rígido: se usa la misma zona muerta + lerp que ya funciona para el giro.
**Verificación:** test EditMode de la matemática del seguimiento (como `VrUiPointerMathTests`), capturas en el Editor con cámara en
dos poses (mirando al frente y mirando un lienzo en la mesa) y prueba en el Quest. **Dueña:** vr-menu-ui (es su `VrUiPanel`); los puntos
1–4 son una tarde; el 5 es aparte.

### R2. Avisos de acción imposible (rediseño, plan para aprobar)

**Problema:** P8, V7, V8. Cada sistema avisa a su manera: texto en la esquina, a veces háptico, nunca sonido; agarrar algo que no se
agarra no dice nada.

**Propuesta:** un solo camino `Hud.Deny(id, texto, mano)` en `HudModel.cs` que hace tres cosas: aviso con la tarjeta de advertencia y
corta (2 s), **pulso háptico corto** en la mano que lo intentó (VR) y un **sonido suave de «no»** (`GameAudio`). En PC, además, la mira
se sacude un instante. Se pasan a `Deny` los ~15 avisos de fallo de hoy (lista en `grep Hud.Notify`: «Sin tinta», «Sin lienzo», «Sin
lugar», «El portal no responde», «Esa runa todavía sirve», «Necesitás un sello en la mano»…) y se agrega el que falta: **agarrar algo que
no se agarra** (E o agarre sobre algo sin `IInteractable` a menos de 1 m → «Eso no se puede agarrar», con cooldown de 3 s). Los textos
salen ya con tokens de E5 (info-tutoriales), así que este paso va **después** de E5. **Verificación:** test EditMode de `Deny` (id,
cooldown) y chequeo en el smoke de que un `Deny` produce aviso. **Dueñas:** HUD (vr-menu-ui) + textos (info-tutoriales).

### R3. Lentes que no tapen (rediseño, plan para aprobar)

**Problema:** L1, L2, L4.

**Propuesta:** placa de 0,55 m (no 0,9) y a un costado del objetivo en vez de encima (del lado opuesto al jugador, a la altura del
objetivo); papel y atril con separación mínima entre placas; la placa del papel en dos columnas (resultado | medidas) para no truncar.
Ícono chico de lentes en el HUD (PC: junto a la vida; VR: en la muñeca) mientras están puestas, y se quitan solas al salir del
laboratorio (vuelven al soporte). **Verificación:** test EditMode de la ubicación (como `LabGazeTagsTests`), captura antes/después
`L-1`. **Dueña:** vr-menu-ui.

### R4. Jerarquía del HUD de PC (después de la entrega)

Tres tamaños en vez de uno (nombre 18 px negrita, valores 16, pistas 14 en dos columnas como máximo), la tinta en un solo lugar
(cartucho + barra; sin «Tinta 73 %» repetido), sin `x0` cuando no hay cartuchos (P11), y pistas junto a la mira con fondo de pergamino
(P3). Plan propio cuando se apruebe.

## 8. Preguntas para Tamara

1. **R1 antes del 8/12:** ¿hacemos los puntos 1–4 (HUD de VR encima de todo, que siga la mirada hacia abajo, letra al doble, avisos
   al centro)? Sin eso, en el visor los avisos casi no se ven. Mockup: `Docs/Capturas/hud/R1_vr_hoy_vs_propuesta.svg`.
2. **Pistas en VR:** ¿junto al objeto apuntado (R1.5) o alcanza con el brillo de E7 y sacamos las pistas del centro del panel?
3. **Lentes:** ¿placa al costado del objeto (R3) o preferís que la info se vea en la pantalla «Vas a lanzar» y la placa sea solo un
   número grande? ¿Que se quiten solas al salir del laboratorio?
4. **«No se puede»:** ¿querés sonido además de vibración (R2)? ¿Y el aviso al intentar agarrar algo que no se agarra?
5. **Mira de PC (B4):** ¿la mira que cambia al apuntar algo se usa, o la sacamos y queda solo el brillo de E7?

## Cómo se calculó

Panel del HUD en VR: 1920 px en 1,7 m → 0,885 mm/px; 16 px = 14,2 mm de em a 1,6 m → `atan(0,0142/1,6)` ≈ 0,51°. Posiciones: centro de
la tarjeta de aviso a 758 px del centro → 0,67 m → 23°; contexto a ~540 px abajo → −17°. Mínimo cómodo de lectura en VR: ~1–1,3° de
em (guías de diseño de Meta; a confirmar en el visor). Las medidas de los Lentes y de VR salen de las constantes citadas, no del visor.

