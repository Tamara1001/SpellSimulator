# Tanda 19: menu19. Submenú de Sandbox con «Volver» y campo de visión de PC

Base: origin/pc2 = main = 64e4ee8c (fetch hecho, sin cambios de la PC1 en estos archivos).

## 1. Submenú del Modo Sandbox («¿Saltear el tutorial?»)
- **Botón «Volver»** debajo de «Saltear». Está registrado con `On(...)`, así que el puntero de VR también lo activa (respaldo KI-167). Tiene el mismo estilo que los otros botones (`mm-button--quiet`).
- **Esc, B del mando derecho en VR y el botón Este del gamepad** cierran el submenú.
  - Causa: la pregunta nunca recibía las teclas, porque `Update` llamaba a `HandleKeys` solo en Menu, Credits, Net, Settings y Help. Faltaba `State.Tutorial`. Ahora está, así que también andan las flechas y Enter.
  - **B en VR** es una `InputAction` propia del menú (`<XRController>{RightHand}/secondaryButton`). Hace falta porque la compuerta de entrada borra `VrReleasePressed` mientras el menú está abierto.
  - B vale como «volver» en todo el menú de VR: créditos, multijugador, ajustes, ayuda y la pregunta. En la pausa vuelve al juego, igual que Esc.
- **Clic en el fondo oscuro** (fuera del cuadro): cierra la pregunta. Si el clic cae sobre otra entrada del menú (Multijugador, Información, Ajustes, Créditos, Salir), además la abre.
  - En VR, el clic en el fondo depende del `ClickEvent` sintético, que según el comentario de `VrUiPress` sí llega a los fondos. El botón «Volver» y la B son el camino seguro.
- El teclado y el stick recorren las tres opciones: hacer, saltear y volver.

## 2. Campo de visión (PC)
- **Base: 60 → 65°.** Ahora sale de `PlayerSettings.FieldOfView` (PlayerPrefs `pcFieldOfView`, 65 por defecto, de 60 a 100 de a 5).
  - `PlayerLook` lo aplica a la cámara en `Awake` y lo actualiza en vivo con `PlayerSettings.Changed`. El zoom con X baja desde ese valor y vuelve a él.
  - La cámara de la órbita del menú es la misma, así que el cambio se ve al instante mientras está abierto Ajustes.
- **Ajustes → Video → «Campo de visión»:** muestra el valor con «°». Va con las flechas ‹ › de a 5, en el mismo formato que el resto de las filas de la hoja (Sensibilidad, Volumen…). No es un deslizador libre, por consistencia y para que ande con teclado, stick y puntero de VR. Si Tamara prefiere un deslizador de verdad, se cambia aparte.
- **VR:** la fila no aparece y `PlayerLook` no toca el FOV, porque lo fija el visor.
- No toqué `GraphicsQuality*`: el FOV no es un ajuste de calidad (no cambia con «Calidad»), así que vive en `PlayerSettings`, como la sensibilidad.

## Verificación
- Compila offline contra 64e4ee8c con `node Logs/tanda/compilar_menu_estetica.mjs <scratch>`: Runtime OK, Editor OK y Tests.EditMode OK.
- EditMode: `FieldOfViewTests` (2 casos: valor por defecto 65, y pasos de 5 con tope en 60 y 100).
- No hubo Play. Para quien pruebe:
  - **PC:** en el menú, Modo Sandbox abre la pregunta; Esc, «Volver» o un clic en Multijugador a través del fondo la cierran (el último además abre Multijugador). En Ajustes → Video, «Campo de visión» cambia la vista en vivo y queda guardado al reiniciar.
  - **VR:** la pregunta se cierra con B o con «Volver», y en Ajustes no aparece «Campo de visión».
- No hace falta Build del mapa.

## Pathspec
```
Assets/_Project/Scripts/UI/MainMenu.cs Assets/_Project/Scripts/UI/MainMenu.Tutorial.cs Assets/_Project/Scripts/UI/MainMenu.Settings.cs
Assets/_Project/Scripts/Player/PlayerSettings.cs Assets/_Project/Scripts/Player/PlayerLook.cs
Assets/_Project/Tests/EditMode/FieldOfViewTests.cs Assets/_Project/Tests/EditMode/FieldOfViewTests.cs.meta
```
El `.meta` del test lo crea Unity al importar.

## Pendiente de docs (no lo toqué: archivos compartidos)
Según CLAUDE.md, los controles tienen una sola fuente de verdad, `Docs/GAME_DESIGN.md`: ahí van «B = volver en el menú (VR)» y «Campo de visión en Ajustes → Video (PC)». También va una línea en el CHANGELOG.

## Mensaje de commit
```
Menú: la pregunta de Sandbox se cierra (Volver, Esc, B en VR, clic afuera) y campo de visión en Ajustes de PC

La pregunta del tutorial no recibía teclas (faltaba State.Tutorial en Update) y no tenía salida: botón Volver, Esc / B
(VR) / Este del mando, y un clic en el fondo que además abre la entrada del menú que estaba debajo. FOV de PC: 65 por
defecto (antes 60), fila «Campo de visión» de 60 a 100 en Ajustes → Video, guardada en PlayerSettings y aplicada en vivo
por PlayerLook; oculta en VR. Tests EditMode del paso.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
