# Tanda 14 — `multiplayer5` (PC2): morir en red, lista de jugadores y trazos separados por jugador

Pedidos de Tamara (vía coordinador), 8/12.

**Estado:**
- **Base:** e55afe19 + manos13 + portales-objetos + **multiplayer4** (que todavía no entró). Esta tanda parte de las versiones de
  multiplayer4 de `NetPlayer.cs`; el resto, de `Assets/` actual.
- Compila fuera de Unity: Runtime, Editor y Tests.EditMode OK (`node Logs/tanda/compilar_multiplayer5.mjs <dir>`, que suma la base,
  multiplayer4 y esta tanda).
  - Ojo: hoy el árbol de trabajo tiene `World/Companion/BrushbuddyHat.cs` (sombrero de modelos-2) que usa `PlayerAvatar.ModelAsset`. Esa
    propiedad está en el `PlayerAvatar.cs` de `Assets/`, pero **no** en el de manos13. Sobre la base da 1 error que no es de esta tanda
    (también sale con `--base`). Compilé agregándole esa línea al PlayerAvatar de manos13 en una copia aparte: así compila todo. Es el choque
    que ya avisé a modelos-2: su línea tiene que ir sobre el archivo de manos13.
- **Instalación:** copiar los 12 `.cs` de `Logs/tanda/multiplayer5/` sobre `Assets/_Project/` (misma ruta), **después** de multiplayer4.
- No se corrió nada en Unity (ni tests, ni Play, ni build). Nada commiteado. Los 3 `.cs` nuevos traen `.meta` al importar.
- No toqué `PlayerInputReader`, `MainMenu*`, `GraphicsQuality*`, `HudController`, escenas, prefabs ni assets.

## 1. Morir en multijugador

**Por qué no se moría:** `PlayerVitality` tomaba «existe `NetDuel.Active`» como «estoy en duelo». Pero `NetDuel` se crea en **toda** partida en
red. Entonces, conectado, `OnDied` salía sin hacer nada y la regeneración no corría: el jugador quedaba en 0 de vida para siempre, y como
`Health.Damage` no hace nada con un muerto, ni siquiera se volvía a golpear.

**Ahora:**
- Cuenta como duelo solo si hay una pelea en curso **y** el jugador local la pelea (`InDuel && !IsSpectator`). En Libre en red y como espectador
  se desmaya como en solo: cartel, vuelve al Nexo con la vida llena y apagado si ardía.
- **Autoridad:** la vida del jugador vive en su máquina (ahí le llega todo el daño de Libre: hechizos, fuego, golpes, manotazos de
  multiplayer4). Por eso el desmayo y la reaparición los decide el dueño. La red solo lo cuenta:
  - la posición nueva viaja como teletransporte (multiplayer4: salto > 3 m);
  - `NetPlayer` manda en 16 bits la vida (%), si está en VR y cuántas veces se desmayó (`status`, solo cuando cambia);
  - a los demás les sale «Ana se desmayó y volvió al Nexo».
- En duelo no cambia nada: la vida del duelo sigue siendo la del anfitrión (`NetDuel`).

## 2. Lista de jugadores

- **PC:** la tecla **J** abre y cierra un cuadro debajo del cartel de la sala, que ahora dice «… · J: lista». Muestra un renglón por jugador:
  «Ana (anfitrión, vos) · VR · vida 80 % · 2 desmayos». Se rearma cada medio segundo y al instante si alguien entra o sale.
  - No responde mientras se escribe el nombre de un hechizo en el grimorio.
  - `J` se lee directo del teclado, como el Esc del HUD: no toqué `PlayerInputReader` (de Damián). La agregué a la tabla de controles del
    grimorio (`GrimoireTexts`). **Falta sumarla a `Docs/GAME_DESIGN.md`** al commitear.
- **VR (y PC):** en partida en red, el índice del grimorio suma **«VI Jugadores (N)»**. La página muestra la misma lista; se actualiza al
  volver a entrar. Sin partida, el renglón no aparece. No lo puse en el reloj: el grimorio ya se abre igual en VR.
- El HUD y el grimorio leen la lista de `Core/PlayerRoster` (la llena `NetPlayer`), sin depender del módulo de red. El formato y el empaquetado
  son lógica pura (`Core/PlayerListMath`) con test.
- No hizo falta hud-ui: el cuadro vive en `NetHud`, que ya es de red.

## 3. Dos jugadores en el mismo lienzo

**Por qué se unían:** en la red los trazos ya iban separados por (dueño, id). El problema estaba en el lienzo:
- `DrawingCanvas.DrawAt(uv, false)` interpola desde **el último punto que pintó el lienzo**, sea de quien sea. Con dos jugadores a la vez, cada
  punto de uno se unía con el último del otro con una línea de tinta. Hasta un Redraw (goma, deshacer), que pinta bien porque va trazo por trazo.
- Además, la red solo miraba si había crecido **el último trazo** de la lista. Si el trazo del otro llegaba después del mío, mis puntos nuevos
  no se mandaban hasta que cambiara otra cosa: mi trazo llegaba a los saltos.

**Ahora:**
- `DrawingCanvas.DrawSegment(desde, hasta, ancho)` pinta un tramo sin usar el «último punto» compartido. La pluma (`PenTool`, PC y VR) y lo que
  llega de la red (`NetCanvasSync.ApplyExtend`) pintan desde el punto anterior **de su propio trazo**.
- La red detecta cambios por la suma de puntos de todos los trazos, no solo por el último.
- El anfitrión solo acepta que cada jugador alargue **sus** trazos. Si un cliente manda puntos para el trazo de otro, se descarta el
  mensaje (con aviso en el log) y no se reenvía. Agregar trazos con otro dueño sigue permitido (copias al unir lienzos).
- El sello sigue siendo uno solo por lienzo: lo que dibujan los dos se reconoce junto, como antes.

## Archivos (12; rutas bajo `Assets/_Project/`)

| Archivo | Cambio |
|---|---|
| `Scripts/Player/PlayerVitality.cs` | Duelo = pelea en curso y no espectador; `Local`, `Faints` |
| `Scripts/Net/NetPlayer.cs` (sobre el de multiplayer4) | `status` (vida, VR, desmayos), aviso de desmayo, proveedor de la lista |
| `Scripts/Net/NetHud.cs` | Cuadro de jugadores con J, pista en el cartel de la sala |
| `Scripts/Core/PlayerRoster.cs` (nuevo) | Lista de jugadores sin depender de la red |
| `Scripts/Core/PlayerListMath.cs` (nuevo) | Empaquetado del estado, orden y renglones |
| `Scripts/Learning/Grimoire.cs`, `Grimoire.Screens.cs` | Pantalla «Jugadores», `IsTyping` |
| `Scripts/Learning/GrimoireTexts.cs` | Fila «J» en controles |
| `Scripts/Canvas/DrawingCanvas.cs` | `DrawSegment` |
| `Scripts/Input/Tools/PenTool.cs` | Pinta desde el punto anterior de su trazo |
| `Scripts/Net/World/NetCanvasSync.cs` | Tramos por trazo, cambios por puntos totales, solo alargar trazos propios |
| `Tests/EditMode/PlayerListMathTests.cs` (nuevo) | 4 tests |

## Chequeos con dos equipos (PC1)

0. Instalar (después de multiplayer4) y abrir Unity: compilación limpia y `PlayerListMathTests` en verde.
1. **Morir en Libre:** A (anfitrión) y B (cliente). B se mete en el fuego o recibe hechizos de A hasta quedar en 0. B ve «Te desmayaste» y aparece
   en el Nexo con la vida llena y sin arder. En A, B salta al Nexo sin deslizarse y sale «B se desmayó y volvió al Nexo».
2. Igual con A como víctima: a A le pasa lo mismo y B ve el aviso.
3. Tras desmayarse, B se recupera solo después de 6 s sin daño (antes, en red, no se regeneraba).
4. Con la palanca «sin daño» encendida en B, B no recibe daño; A sí.
5. **Duelo:** en un duelo, llegar a 0 sigue terminando la ronda como antes; nadie vuelve al Nexo. Un tercero espectador sí puede desmayarse.
6. **Lista en PC:** con J aparece la lista con los dos (anfitrión primero, «vos» en el propio, PC o VR, vida y desmayos). La vida baja al recibir
   daño (en ≤ 0,5 s). J la cierra. Con un tercero que entra o sale, la lista cambia al instante.
7. Escribiendo el nombre de un hechizo en el grimorio, la J no abre la lista.
8. **Lista en VR:** en el grimorio, el índice tiene «VI Jugadores (2)». La página muestra la lista. Sin partida en red, el renglón no está.
9. **Lienzo compartido:** A y B dibujan a la vez en el mismo atril, trazos largos y cruzados. En las dos máquinas se ven dos trazos separados,
   sin líneas que salten de uno a otro, mientras dibujan y después.
10. Igual con uno en VR (pluma o dedo) y otro en PC (mouse).
11. A dibuja un trazo largo mientras B hace trazos cortos: el trazo de A se ve crecer de forma pareja en B, sin saltos.
12. La goma, deshacer y el trapo siguen funcionando sobre trazos de cualquiera de los dos.

## Límites

- La vida del jugador en Libre la decide su propia máquina: un cliente modificado podría no morirse. Para Libre alcanza; el duelo sigue con
  autoridad del anfitrión.
- La página del grimorio no se actualiza sola: hay que volver al índice y entrar.
- Sin ping en la lista: solo el anfitrión lo mide contra cada cliente.

## Para el commit (coordinador)

Pathspec: los 12 archivos (en `Assets/_Project/`) más los `.meta` de `Core/PlayerRoster.cs`, `Core/PlayerListMath.cs` y
`Tests/EditMode/PlayerListMathTests.cs`. Va después de multiplayer4. Sumar «J — en red: lista de jugadores» a los controles de `Docs/GAME_DESIGN.md`.
