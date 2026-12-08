# Tanda: manos3 (controles VR aprobados por Tamara el 2026-12-07: stick arriba = saltar, A = recargar / cambiar tinta, Menú = pausa, clic der. = vista de frente)

**Va DESPUÉS de `hud-ui2.md` y `manos2.md`** (pisa 3 archivos de manos2 con su versión final). Actualizada con la opción 1 (Menú / clic der.). Sin Build del mapa ni escenas.
**Compilada fuera de Unity:** `node Tools/pendiente/manos3/manos3_compilar.mjs <scratch>` (árbol + hud-ui2 + manos2 + manos3) →
**Runtime OK, Editor OK, Tests.EditMode OK, ManosPalma OK** (última compilación, con el parche aplicado sobre el árbol de hoy). Los tests
no los corrí.

**Vista de frente:** esta tanda solo cablea el clic del stick derecho a `IsTogglingFocus` (un cuadro, como la Tab de PC). Lo que hace
la vista de frente en VR lo arma **vr-agarre** en su tanda; hasta que entre, el clic no hace nada en VR (`ToggleFocus` vuelve si `IsVR`).

## Qué cambia

| Control | Antes | Ahora |
|---|---|---|
| Stick der. arriba (golpe) | levantarse / **tamaño de la goma** | **saltar** (agachado: levantarse; arrastrando algo: lo aleja). No salta con el grimorio abierto, leyendo un libro en la mano, con algo con páginas ni manipulando una perilla (los bloqueos del giro) |
| A toque (al soltar) | saltar | **recargar**: cartucho de la tinta activa (`TryReloadFromCartridge`, con aviso «Tinta cargada» / «Sin cartuchos» / «Ya está llena» / «Sin pluma»); si apunta a un tintero fijo, la clase del tintero |
| A mantener 0,6 s | — | **cambiar la tinta activa** a la siguiente clase con cartuchos (aviso «Tinta: Fuego», o «Sin cartuchos» / «No hay otra tinta») |
| Libro abierto en la mano der. | reclamaba la A | igual: con el libro, la A no recarga |
| Goma en VR | cambiaba de tamaño con el stick | queda con su tamaño, como los lápices (cada herramienta tiene el suyo). En PC la rueda sigue igual |
| Muñeca en modo manos | botón «Goma» | botón **«Recargar»** (lo mismo que la A) |
| Modo manos: pellizco del mayor + golpe arriba | saltar | igual (ahora comparte código con los mandos y respeta los mismos bloqueos) |
| Menú (≡, izquierdo) | grimorio | **menú del juego / pausa** (abre y cierra; `PlayerInputReader.VrMenuButton`, binding del Input System + lectura clásica del XR como respaldo del Quest). No lo borra la compuerta, así cierra el menú abierto |
| Y toque | grimorio | igual (ahora es el único botón del grimorio) |
| Clic del stick derecho | menú del juego (`VrUiPanel`) | **vista de frente del lienzo** (`IsTogglingFocus`; el comportamiento, de agarre) |
| Modo manos: palma izquierda a la cara + pellizco | menú del juego | igual |

El aviso de cambiar de tinta usa `PlayerAction.InkCycle` (está en hud-ui2). Detalles: `VrWidthDelta` se borró (nadie más lo usaba; ningún test ni harness lo lee). `VrHandCommand.Width` pasó a `Reload`.
`PlayerInteractor.HandleInkCycle` ya no es «solo PC» y ahora avisa junto a la mano. El aviso de recargar usa
`PlayerAction.Reload`.

## 1. Archivos

**a) Parche sobre el árbol** (los archivos de otros, o los que no pasan por manos2): desde la raíz,
```
git apply --check Tools/pendiente/manos3/manos3_head.patch && git apply Tools/pendiente/manos3/manos3_head.patch
```
`--check` pasa sobre el árbol de hoy (HEAD 7abaed86, que ya trae KI-167 de a0b99956, más lo sin commitear de agarre en
`PlayerInteractor.cs`). Toca tres archivos:
- `PlayerInputReader.cs`:
  - la A recarga o, mantenida, cambia la tinta;
  - `VrJumpBlocked` nuevo y `VrWidthDelta` borrado;
  - `VrMenuButton` (Menú ≡) nuevo, y el clic del stick derecho pone `IsTogglingFocus`;
  - el Menú ya no abre el grimorio.
- `PlayerInteractor.cs` (de **agarre**): `HandleWheel` de VR sin grosor y con `VrJumpBlocked`; `Reload` en VR con aviso;
  `HandleInkCycle` con aviso (`PlayerAction.InkCycle`). La línea de `ToggleFocus` para la vista de frente la trae agarre en su parche
  vr5 (otra función: el orden da igual).
- `VrUiPanel.cs` (de **vr-menu-ui**): sin su acción del clic del stick derecho; abre y cierra el menú con
  `input.VrMenuButton || input.VrMenuGesture`; el aviso dice «Botón Menú (≡): menú». Es igual a la mezcla de tres vías que dejó
  vr-menu-ui en las notas (`VrUiPanel.menu_manos3.cs`).

Segundo parche, también sobre el árbol: `git apply --check Tools/pendiente/manos3/manos3_ayuda.patch && git apply Tools/pendiente/manos3/manos3_ayuda.patch`.
La ayuda de la palma (`VrHandHelpText.Compose`) ya no agrega arriba el renglón «Tintero: Mojá la punta…»: recargar es la A y lo dicen las
pistas, así entran las 5 filas útiles (pedido de hud-ui por la vista de frente). El parche ajusta su test (`VrHandHelpTests`, una prueba
renombrada) y el chequeo «controles» del smoke (`HarnessPlaySmoke`, que hoy tiene cambios sin commitear de otra sesión: el hunk entra igual,
corrido 152 líneas). **Aplicarlo antes de hud-ui3:** su par de `parche_smoke.txt` cambia la misma línea (la parte de `vrHints`); como par
de reemplazo entra después de mi parche, pero si hud-ui3 va primero el `git apply` de este falla por contexto.

(`Tools/pendiente/manos3/ref/` tiene esos 3 archivos ya parcheados, solo de referencia: **no se copian**.)

**b) Reemplazos** (archivos solo míos, sin cambios en HEAD ni sin commitear; van encima de manos2): de `Tools/pendiente/manos3/` a
`Assets/_Project/Scripts/Player/`, mover `PlayerInputReader.Hands.cs`, `VrHandButtons.cs` y `VrControlsPanel.cs` (versión final, con lo de manos2).

Si da `error CS`: `git apply -R` de los parches, volver los 3 de b) a la versión de manos2 y pasarme el error.

## 2. Chequeos
- EditMode completo (no hay tests de estos botones: el cambio es de lectura de entrada; sí `VrHandHelpTests`, ajustado). Smoke sin FAIL nuevo (ningún harness lee la A,
  el salto ni el grosor de VR, lo busqué).
- En el visor: ver «Qué probar».

## 3. Commit

**Ojo con `PlayerInteractor.cs`:** hoy tiene cambios sin commitear de agarre (vr5). Si siguen sin commitear al cerrar manos3,
commiteá vr5 antes, o las dos tandas juntas, para no meter sus hunks en este commit.

**`HarnessPlaySmoke.cs`:** si al commitear todavía tiene hunks de otra sesión, commiteá solo el mío (`git add -p`) o dejalo para el commit
de esa sesión avisándole. Va en el pathspec junto con `VrHandHelpText.cs` y `VrHandHelpTests.cs`.

Pathspec:
```
Assets/_Project/Scripts/UI/VrHandHelpText.cs Assets/_Project/Tests/EditMode/VrHandHelpTests.cs Assets/_Project/Editor/HarnessPlaySmoke.cs Assets/_Project/Scripts/Player/PlayerInputReader.cs Assets/_Project/Scripts/Player/PlayerInputReader.Hands.cs Assets/_Project/Scripts/Player/VrHandButtons.cs Assets/_Project/Scripts/Player/VrControlsPanel.cs Assets/_Project/Scripts/Player/PlayerInteractor.cs Assets/_Project/Scripts/Player/VrUiPanel.cs
```
```
VR: saltar con el stick derecho, la A recarga la tinta y el botón Menú pausa

Controles aprobados por Tamara. El stick derecho arriba salta (agachado se levanta, arrastrando algo lo aleja) con los mismos bloqueos
que el giro. La A recarga la herramienta con un cartucho de la tinta activa o del tintero apuntado, y mantenida 0,6 s cambia la tinta
activa, las dos con aviso junto a la mano. La goma de VR ya no cambia de tamaño (cada herramienta tiene el suyo) y en la muñeca de
modo manos el botón «Goma» pasa a «Recargar». El botón Menú (≡) abre el menú del juego (antes abría el grimorio, que queda en la
Y) y el clic del stick derecho queda para la vista de frente del lienzo. La ayuda de la palma ya no agrega «Tintero» (recargar es la A).

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## 4. Docs (compartidos: los commiteás vos)

`Docs/GAME_DESIGN.md`: **lo hace la tanda `info5.md` de info-tutoriales** (no duplicar). Tiene que llevar: saltar = stick der. arriba;
la goma sin tamaño en VR; A = recargar, A mantenida 0,6 s = cambiar tinta; el botón de la muñeca «goma» → «recargar»; grimorio = Y (sin
«o Menú»); menú del juego / pausa = botón Menú (≡); vista de frente = clic del stick der. (las 3 últimas se las pedí aparte; revisá que estén).
`Docs/CHANGELOG.md`: «2026-12-07 — Controles VR (PC2): saltar con el stick derecho hacia arriba; la A recarga la tinta (mantener: cambia
de tinta); la goma ya no cambia de tamaño en VR; el botón Menú pausa y el clic del stick derecho es la vista de frente.»

Textos de otras sesiones (ya avisadas): `VrTutorialTexts` «Note_Tutorial_Jump» (altura), `ControlScheme` y la chuleta (hud-ui),
`GrimoireTexts` «Controles y ayuda» (info-tutoriales).

## Qué probar en el visor
1. Stick derecho arriba: salta. Agachado (stick abajo): stick arriba se levanta. Con el grimorio abierto o un libro en la mano: no salta.
2. Pluma con poca tinta, A: vibra y «Tinta cargada». Sin cartuchos: «Sin cartuchos». Apuntando a un tintero fijo: toma su tinta.
3. Mantener A: «Tinta: …» y la próxima recarga es de esa tinta.
4. Goma: el stick arriba ya no le cambia el tamaño. Manos: la muñeca dice «Recargar» y recarga.
5. Botón Menú (≡): abre el menú del juego; otra vez: lo cierra. Y: abre el grimorio. Clic del stick derecho: ya no abre el menú.
