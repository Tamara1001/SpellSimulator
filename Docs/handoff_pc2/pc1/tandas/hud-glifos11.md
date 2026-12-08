# Tanda hud-glifos11 — glifos que faltan en Nunito SDF («…» y ◀ ▶)

Origen: `Docs/handoff_pc1/RESULTADOS_PC1.md` (origin/main), «Consola» y punto 6 de «Para la PC2».

## Qué pasaba

- **◀ ▶ (U+25C0 / U+25B6):** el texto de ayuda («Help») de los dos tableros de pie del laboratorio v7 (`MapLab.V7.cs`, «Sello avanzado» y
  «Objeto elegido y entorno») los usaba. No están en ninguna de las fuentes del proyecto: ni en Nunito, ni en Lora, ni en Liberation Sans
  (miré la tabla cmap de los .ttf). Por eso la fuente de respaldo que Nunito SDF ya tiene (Liberation Sans) tampoco los encuentra y salen como □.
  Sumar otra fuente de respaldo no sirve, porque ninguna de las que hay los tiene.
- **Elipsis:** el único lugar que pide `TextOverflowModes.Ellipsis` es `MapLab.Text` (los rótulos del laboratorio, también los de V7; en
  Pradera hay 89 textos así). Cuando un rótulo no entra, TMP busca «…», no lo encuentra para Nunito SDF, avisa en consola y pasa por su
  cuenta a `Truncate`. La tabla de caracteres del asset sí tiene U+2026 (glifo 865), así que la causa exacta no quedó a la vista sin Unity.
  Igual, quitar la elipsis saca el aviso sin importar la causa, y el resultado se ve igual que hoy.

## Arreglo (sin tocar el .asset de la fuente)

| Archivo | Cambio | Parche |
|---|---|---|
| `Assets/_Project/Editor/Map/MapLab.V7.cs` | «Tocá ◀ ▶ para…» → «Tocá las flechas para…»; «movelo con ◀ ▶» → «movelo con las flechas». | `hud-glifos11/parche_maplab_v7.txt` |
| `Assets/_Project/Editor/Map/MapLab.cs` | `Text(...)`: `Ellipsis` → `Truncate`, con el comentario de por qué. | `hud-glifos11/parche_maplab_text.txt` |

Los pares van en formato `rep('''viejo''', '''nuevo''')`, sobre el árbol actual. Son 2 + 2 pares, todos en código de Editor que genera el mapa.

- **Compilación offline:** `node Logs/tanda/hud-glifos11/compilar_glifos11.mjs <scratch>` (el disco + esta tanda) da
  Runtime, Editor, Tests.EditMode y `GlifosTmp.RunCommand.cs` OK.
- **Orden:** no depende de otras tandas. lab-b8 toca `MapLab.cs` en otras líneas (`AddComponent<LabOverlay>` y un comentario), así que no
  choca; si laboratorio-rework cambia esos dos textos de ayuda antes, rehacer el par de V7 sobre su versión.
- **Build:** **sí** hace falta (los textos y el modo de overflow los escribe `MapBuilder` en la escena).

## Mensaje de commit

```
UI: sin glifos que faltan en Nunito (flechas del laboratorio y elipsis)

Los textos de ayuda de los tableros de pie del laboratorio decían «◀ ▶», que no está en ninguna fuente del proyecto y salía como un
cuadrado; ahora dicen «las flechas». Los rótulos del laboratorio recortan con Truncate en vez de Ellipsis: TMP avisaba en consola que
no encontraba «…» en Nunito SDF y recortaba igual.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## PC1: chequeo y capturas (después del Build, en Edit, sin Play)

Correr `Logs/tanda/hud-glifos11/GlifosTmp.RunCommand.cs` con Pradera abierta. No usa reflexión y las rutas son relativas.

- **Chequeo:** recorre todos los textos TMP de la escena (también los inactivos). Tiene que loguear
  `[GlifosTmp] textos=N elipsis=0 faltan=0`. Si algo falla, sale como error y nombra el objeto y los caracteres (hasta 10).
- **Capturas:**
  - `Docs/Capturas/hud/glifos11_panel_avanzado.png`
  - `Docs/Capturas/hud/glifos11_panel_entorno.png`

  Cada una encuadra uno de los dos tableros de frente. En el texto de ayuda tiene que leerse «las flechas» y no tiene que haber □.
- **En Play, a ojo:** la consola no tiene que mostrar los avisos de TMP de «Ellipsis» ni de «◀ / ▶».

## Visto de paso (no lo toqué)

El chequeo de la PC1 mostrará estos casos si salen en la escena:
- **`≡` (U+2261):** «Botón Menú (≡)» en `VrControlsPanel.cs` y `VrUiPanel.cs`. Es UI Toolkit con `Nunito-Regular.ttf`, que no tiene ese
  carácter, así que puede salir como □ en VR. `VrControlsPanel` lo reemplaza manos7 (vr-manos).
- **`‹ ›`** en el grimorio (selector de avatar, Lora SDF), **`²`**, **`±`** y **`→`**: no están en el atlas, pero sí en la cadena de respaldo
  (Liberation Sans y su respaldo dinámico), así que se ven y no avisan.
