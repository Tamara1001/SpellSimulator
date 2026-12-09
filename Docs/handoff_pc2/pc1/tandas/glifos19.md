# Tanda glifos19 — glifos que faltan («…», ◀ ▶ y otros)

Base: origin/main **64e4ee8c**. Sin Play ni Build en la PC2.

## Qué encontré

- **El aviso de la consola es viejo.** Está en `Docs/handoff_pc1/RESULTADOS_PC1.md` líneas 122-123, escrito el 08/12 a las 16:18. Es anterior a:
  - hud-glifos11 (e5465139, 17:14), que sacó ◀ ▶ del Help de los tableros del laboratorio y cambió `Ellipsis` por `Truncate`;
  - la regeneración del mapa de la PC1 (7b0319c3 y c1f67b24).

  Hoy `Pradera.unity` (301 textos) no tiene ◀ ▶ ni «…» ni ningún texto con `m_overflowMode: 1` (Ellipsis).
- **«…» sí está en Nunito SDF:** carácter U+2026 → glifo 865, que existe en la tabla de glifos. También está en Lora, Caveat y Nunito UITK. Los dos
  `text-overflow: ellipsis` de UI Toolkit (`SpellUI.uss` `.slot-name` y `MainMenu.uss`) usan Nunito UITK, que lo tiene. Ningún código pide
  `TextOverflowModes.Ellipsis`. No queda nada que cambiar: falta que la PC1 confirme que el aviso no vuelve.
- **◀ ▶ vivos:** solo `GrimoireTexts.PageHintVr` de hojear18b («Stick ◀▶ o arrastrá la esquina»). Es el cartel de VR, en TMP con Nunito SDF.
  - ◀ ▶ no están en ninguna fuente del proyecto: revisé el cmap de LiberationSans.ttf, Nunito-Regular.ttf y Lora-Regular.ttf.
  - Un respaldo nuevo de TMP no sirve, porque ninguna fuente que haya los tiene.
- **Escaneo de todos los textos** (`Scripts/`, `Editor/` y `.uxml` de main), comparando cada carácter no ASCII de las cadenas con Nunito SDF y
  su primer respaldo, Symbols SDF:

| Carácter | Dónde | Qué pasa | Qué hago |
|---|---|---|---|
| ◀ ▶ | `GrimoireTexts.PageHintVr` | sale □ | **arreglado:** ← → |
| ▶ | `HarnessPlaySmoke.cs:2749` | es un mensaje de log, no se dibuja | nada |
| ↻ | `UI/MainMenu.uxml:200`, botón «↻ Buscar» de salas en red | **sale □**: no está en ninguna fuente (tampoco en Symbols UITK, el respaldo de Nunito UITK) | **arreglado:** «Actualizar», solo texto (MainMenu ahora es de la PC2) |
| ² | `LabGazeTagPresenter.cs:162` («m²» del área del fuego); el resto son `[Tooltip]` del inspector | se ve, con Liberation SDF (segundo respaldo, estático) | opcional: sumar «²±» a `FontBuilder.ExtraCharacters` (Nunito los tiene) y regenerar |
| ± | `LabVariableDef.cs:206` («±90 a los lados») | se ve, con Liberation SDF | ídem |

## Arreglo

`Assets/_Project/Scripts/Learning/GrimoireTexts.cs`, con pares en `Logs/tanda/glifos19/parche_grimoiretexts.txt` (1 par, una sola coincidencia):

- `PageHintVr`: «Stick ◀▶ o arrastrá la esquina» → **«Stick ← → o arrastrá la esquina»**. ← y → están en Symbols SDF, el primer respaldo de
  Nunito SDF, y `VrPanelStyle.Font` es Nunito SDF.
- Además ordené dos `<summary>` que habían quedado pegados: el de «Pistas al pie del libro» volvió arriba de `BookHintTurn`.

**`Assets/_Project/UI/MainMenu.uxml`**, con pares en `Logs/tanda/glifos19/parche_mainmenu_uxml.txt` (1 par, una sola coincidencia):

- El botón de salas en red pasa de «↻ Buscar» a **«Actualizar»**, solo texto. ↻ no está en Nunito UITK ni en su respaldo, Symbols UITK.
  Ningún código cambia ese texto (`MainMenu.Net.cs` solo lo habilita y lo esconde) y el estilo `.mm-rooms-refresh` se ajusta al ancho.
- Después del cambio, `MainMenu.uxml` no tiene ningún carácter fuera de los que traen las fuentes.

PageHintVr es un texto de pista de hojear18b, no un control: no cambia `GAME_DESIGN` ni `PlayerInputReader`. No toca ningún asset de fuente.

**Compilación offline:** `node Logs/tanda/glifos19/compilar_glifos19.mjs <scratch>` sobre origin/main: Runtime, Editor y Tests.EditMode **OK**.

## Mensaje de commit

```
UI: sin símbolos que faltan en las fuentes (pista de hojear en VR y botón de salas)

◀ ▶ no existen en Nunito, Lora ni Liberation Sans y salían como □ en el cartel de VR: ahora ← →, que están en Symbols SDF,
respaldo de Nunito SDF. El botón «↻ Buscar» de salas en red del menú pasa a «Actualizar» (↻ tampoco está en ninguna
fuente). Tanda glifos19.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## Para la PC1

- **Build:** solo para verlo en el Quest; para la consola de PC alcanza con Play.
- **Prueba:**
  1. En el Quest, agarrar un cuaderno: el cartel dice «Stick ← → o arrastrá la esquina», sin □.
  2. En PC, Play en Pradera: ver si la consola sigue avisando «Ellipsis… [Nunito SDF]» o «◀ / ▶ was not found» y, si avisa, de qué objeto.
  3. Menú → Jugar en red: el botón de salas dice «Actualizar», sin □, y entra en su fila.
- **Captura:** `Docs/Capturas/hud/glifos19_hojear_vr.png`, el cartel de hojear en el Quest.
