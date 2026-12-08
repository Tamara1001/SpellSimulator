# Tanda: hud-r4 (jerarquía del HUD de PC, R4 de HUD_ANALISIS)

Sesión hud-ui (PC2), 2026-12-08. Aprobado por Tamara (vía coordinador): adelantar R4. **Orden: va después de mira-lucio** (sus pares
de `HudController.cs` y `HarnessPlaySmoke.cs` se anclan en líneas que agrega mira-lucio). No depende de hud-ui3/4 (no tocan
`HudController` ni `SpellUI.uss`). **Sin Build** (solo uss y código).

## Qué cambia (solo PC: todo cuelga de la clase `hud--pc`, el panel del HUD en VR queda igual)

- **Tres tamaños:** nombre de lo equipado/agarrado 18 negrita; valores 16 (tinta, grosor, página, slots, contador: ya estaban en 16);
  pistas 14 (texto y teclas, en el panel y junto a la mira).
- **Pistas del panel en dos columnas como máximo:** con 2 pistas o más, cada una ocupa media fila (600 px de ancho) y el texto largo
  baja de renglón en vez de estirar el panel. Con una sola, centrada como antes.
- **La tinta en un solo lugar:** barra del panel + cartucho. Se va el «Tinta 73 %» (queda «Poderosa»/«Resistente» si la tinta es
  especial, que es la clase y no la cantidad) y la barrita del slot activo (repetía la del panel; los otros slots la conservan). El aviso
  de poca tinta sigue: la barra se pone roja y titila.
- **Sin «x0» (P11):** sin cinturón y sin ningún cartucho no se ve el frasco (aparece con el primero). Con cinturón, el frasco vacío de una
  clase va sin número.
- **Pistas junto a la mira en pergamino (P3):** fondo `parchment.png` (el de los avisos) y texto tinta oscura, sin contorno.

## Compila fuera de Unity

`SOLO=1 node Logs/tanda/hud-r4/compilar_r4.mjs <scratch>` (árbol actual + mira-lucio + hud-r4) → **Runtime, Editor, Tests.EditMode
y el script de capturas OK**; los pares del uxml y el uss entran. Sin `SOLO`, además encima de hud-ui3 + hud-ui4 (hoy no corre: el
coordinador está instalando hud-ui3 en el árbol y sus anclas ya no están; con hud-ui3 commiteado, `SOLO=1` es el caso real).

## Parches (pares `rep`, después de los de mira-lucio)

- `hud-r4/parche_uss.txt` → `Assets/_Project/UI/SpellUI.uss` (bloque «R4» antes de «zona inferior»)
- `hud-r4/parche_hud.txt` → `Assets/_Project/Scripts/UI/HudController.cs` (`hud--pc`, `hints--cols`, frasco sin «x0», bandeja oculta;
  `CartridgeTrayShown` y `PcHierarchy` para el harness)
- `hud-r4/parche_smoke.txt` → `Assets/_Project/Editor/HarnessPlaySmoke.cs` (justo después del chequeo de la mira)

## Chequeo puntual (uno)

`HarnessPlaySmoke`: «HUD de PC (R4): jerarquía puesta, pistas de la mira en pergamino y sin frasco «x0» sin cartuchos» (al aparecer el
jugador no tiene cartuchos ni cinturón: la bandeja tiene que estar oculta). El chequeo de cartuchos que ya existía (sumar uno cambia el
contador) sigue igual y además prueba que la bandeja vuelve.

## Capturas (2 por corrida)

`hud-r4/CapturasR4.RunCommand.cs`, en Play, antes y después de aplicar (elige el nombre solo):
`Docs/Capturas/hud/r4_{antes|despues}_vacio.png` (manos vacías, sin cartuchos) y `r4_{antes|despues}_pluma.png` (pluma en la mano y
una caja delante: panel de contexto y pistas de la mira).

## Línea para `Docs/CHANGELOG.md`

«**HUD de PC: jerarquía.** Nombre más grande que los valores y las pistas, pistas en dos columnas, la tinta solo en la barra y el
cartucho (sin «Tinta 73 %»), sin el frasco «x0» si todavía no hay cartuchos y las pistas de la mira sobre pergamino.»

## Commit

Pathspec: `Assets/_Project/UI/SpellUI.uss`, `Assets/_Project/Scripts/UI/HudController.cs`, `Assets/_Project/Editor/HarnessPlaySmoke.cs`
(solo los hunks de R4) + las 4 capturas `Docs/Capturas/hud/r4_*.png`.

```
HUD de PC: tres tamaños, pistas en dos columnas, tinta en un solo lugar y pistas de la mira en pergamino

Nombre 18 negrita, valores 16 y pistas 14 (solo PC, clase hud--pc). Sin «Tinta 73 %» ni la barrita del slot activo; sin el frasco
«x0» hasta tener un cartucho. Las pistas junto a la mira van sobre pergamino.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
