# Tanda: hud-ui5 (los carteles emergentes de VR con el estilo de la interfaz)

Sesión hud-ui (PC2), 2026-12-08. Bug de la prueba en el Quest: «Sin herramienta» y los demás cartelitos no respetan el estilo de la UI.
Escrita fuera de `Assets/`; la instala el coordinador (tanda 7). **Independiente** de hud-ui3/4, mira-lucio, hud-r4 y lab-b8: ninguna
toca estos archivos (hud-ui3 toca `ActionFeedbackMath.cs` y `VrWorldHudMath.cs`, pero en otras líneas).

## Relevamiento: qué cartel emergente tenía el problema

| Cartel | Dónde sale | Cómo se veía | Qué hace la tanda |
|---|---|---|---|
| **Cartelito de botón** (`VrActionToast`): «Sin herramienta», «Nada que deshacer», «[X] Deshacer», «Tinta cargada»… | VR, sobre la mano que apretó | placa plana violeta casi negra (un Quad con `Sprites/Default`), texto crema; «no se pudo» en gris | **pergamino del HUD**, texto tinta y Nunito; «no se pudo» con el **pergamino de aviso** (borde ámbar) y texto de aviso |
| **Pista junto a lo apuntado** (`VrWorldLabel`, de `VrWorldHud`): «[agarre] Agarrar» | VR, en la punta del rayo | la misma placa plana oscura | pergamino, tinta, Nunito |
| **Cartel de cada mano** (`VrWorldLabel`): herramienta, tinta y chuleta | VR, junto a cada mano | la misma placa plana oscura; tinta en lila claro | pergamino; la línea de tinta en violeta del HUD (roja si queda poca) |
| Avisos del HUD («Laboratorio: …», «Descubriste…») | PC en pantalla; VR en el panel del HUD | ya con el estilo (pergamino de SpellUI.uss) | nada |
| Ayuda de la mano, controles, barra de la muñeca (`VrCard`) | VR | ya con el estilo (UI Toolkit con SpellUI.uss) | nada |
| Etiquetas de las lentes (`LabGazeTagPresenter`) | laboratorio, con lentes | placa violeta propia | **no se toca**: es del laboratorio (laboratorio-rework, R1 de HUD_ANALISIS) |
| Números de daño, anotaciones del sello, notas del tutorial | mundo | texto de juego o tarjetas físicas, no carteles de interfaz | nada |

En PC no hay cartel emergente fuera del HUD: «no se puede» en PC no muestra cartel (`ActionFeedback` solo actúa en VR) y los avisos
del HUD ya tienen el estilo. Lo que se veía distinto en PC y VR era la placa de los carteles 3D de VR.

## Cómo

- **`VrPanelStyle`** (nuevo, `Scripts/Player`): placa con `SpriteRenderer` en modo «sliced» y **las mismas imágenes** del HUD
  (`parchment.png` y `parchment_warn.png`, con su borde de 18 px estirado en 9 partes, ≈ 8 mm en el mundo). Texto tinta y Nunito
  (`Resources/Fonts/Nunito SDF`). La placa se crea una vez y el material es compartido: cambiar el tamaño o la opacidad no aloca. Si
  faltan las imágenes, la placa queda crema lisa.
- Los sprites del HUD no se cargan por código, así que van **copiados a `Assets/_Project/Resources/UI/`** (dos png de 64×64; Unity crea
  su `.meta` al importar, con la importación por defecto: el borde lo pone el código). Si alguien regenera los sprites con
  `UISpriteGenerator`, conviene volver a copiarlos.
- `VrActionToast` y `VrWorldLabel` usan `VrPanelStyle`. Colores de texto que eran para fondo oscuro: «no se pudo» `#9A9A9A` → `#6E2814`
  (tinta de aviso del HUD); línea de tinta `#C9B4F2`/`#FF8A7A` → `#5C3A7C`/`#D64A34` (violeta y peligro de SpellUI.uss).

## Archivos

- **Nuevo:** `hud-ui5/src/VrPanelStyle.cs` → `Assets/_Project/Scripts/Player/VrPanelStyle.cs`
- **Nuevo:** `hud-ui5/src/VrPanelStyleTests.cs` → `Assets/_Project/Tests/EditMode/VrPanelStyleTests.cs`
- **Nuevo (copia binaria):** `hud-ui5/res/parchment.png` y `hud-ui5/res/parchment_warn.png` → `Assets/_Project/Resources/UI/`
- **Reemplazo entero** (base HEAD, sin cambios ajenos al armar la tanda): `hud-ui5/src/VrActionToast.cs` →
  `Assets/_Project/Scripts/Player/VrActionToast.cs`; `hud-ui5/src/VrWorldLabel.cs` → `Assets/_Project/Scripts/Player/VrWorldLabel.cs`
- **Pares `rep`:** `hud-ui5/parche_colores.txt` → `Assets/_Project/Scripts/Player/ActionFeedbackMath.cs`;
  `hud-ui5/parche_inkline.txt` → `Assets/_Project/Scripts/Player/VrWorldHudMath.cs`

Los `.meta` de los dos `.cs` nuevos, del test y de los png los crea Unity al importar.

## ¿Necesita Build?

**No.** No hay nada en la escena: los carteles se crean por código.

## Compila fuera de Unity

`node Logs/tanda/hud-ui5/compilar_hud5.mjs <scratch>` (el disco tal como está + hud-ui5) → **Runtime, Editor, Tests.EditMode y el script
de capturas OK** (2026-12-08).

## Chequeo puntual (uno)

EditMode `VrPanelStyleTests.PlacaDePergaminoConBordeYNunito`: la placa carga `Resources/UI/parchment` con borde de 18 px, cambia a
`parchment_warn`, nunca queda más chica que sus bordes, y la fuente es Nunito.

## Capturas que tiene que sacar la PC1

`hud-ui5/CapturasHud5.RunCommand.cs`, en Play de PC (modo Libre), **una vez antes de aplicar y otra después** (elige el nombre solo):
`Docs/Capturas/hud/hud5_antes_carteles_vr.png` y `hud5_despues_carteles_vr.png`. Pone los tres carteles de VR delante de la cámara
(pista «Agarrar», cartel de la mano con tinta y cartelito «Sin herramienta»). Además, en el Quest, a mano: apretar X sin herramienta
y ver el cartelito en pergamino de aviso.

## Línea para `Docs/CHANGELOG.md`

«**VR: los carteles emergentes con el estilo de la interfaz.** El cartelito de los botones («Sin herramienta», «[X] Deshacer»), la pista
junto a lo apuntado y los carteles de las manos ahora son pergamino con tinta y Nunito, como los avisos del HUD; «no se pudo» va en el
pergamino de aviso.»

## Mensaje de commit

Pathspec: los archivos de arriba (con los `.meta` que cree Unity) + las 2 capturas.

```
VR: los carteles emergentes con el estilo de la interfaz (pergamino, tinta y Nunito)

El cartelito de los botones, la pista junto a lo apuntado y los carteles de las manos dejan la placa plana oscura y usan el pergamino
de los avisos del HUD (las mismas imagenes, en Resources/UI) con texto tinta en Nunito; «no se pudo» va en el pergamino de aviso.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
