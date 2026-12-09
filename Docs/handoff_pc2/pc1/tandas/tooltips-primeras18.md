# Tanda tooltips-primeras18 — pistas de primeras veces

Pedido: la mayoría de las pistas tienen que salir solo las primeras veces que hacés algo, o al agarrar o abrir ciertos objetos, y después irse.
Base: origin/pc2 **4853a7fa**. **Va después de tooltips18**: tocan los mismos archivos (`PlayerInteractor.Hints.cs`, `ControlHintMath.cs` y su test).

## Qué queda de primeras veces y qué queda siempre

Cada pista se muestra hasta N veces o hasta que el jugador hace la acción M veces, lo que pase primero. Se guarda entre partidas.

| Pista | Dónde | Se va tras |
|---|---|---|
| «Agarrar» al apuntar algo agarrable | PC (junto a la mira) y VR (junto al objeto) | 3 agarres o 10 muestras |
| «Tab: Vista completa» | PC y VR | 2 vistas completas u 8 muestras |
| «R: Recargar tinta» (tintero fijo y fuente) | PC y VR | 2 recargas o 10 muestras |
| «E: Abrir», «E: Bajar la palanca»… (lo que se aprieta con E) | PC y VR | 3 usos o 10 muestras |
| «E: Guardar tintero» (tintero portátil) | PC y VR | 2 usos o 6 muestras |
| R, Q y V en el panel de contexto de PC | PC | 2 usos (como ya pasaba con Clic, Clic der. y Rueda) |
| Pistas contextuales con `Hints.Show` (p. ej. «hojear» de libros-3d-vr) | PC (aviso de la HUD) y VR (cartel junto a la mano) | 1 éxito o 3 muestras (configurable) |

Una «muestra» cuenta cuando la pista aparece (después de frenarse a mirar, tooltips13), no en cada cuadro.

**Quedan siempre:**
- la ayuda de cada perilla y deslizador del laboratorio, porque es distinta en cada control;
- «Clic: Resaltar» del mapa;
- la tarjeta de la palma en VR (`VrHandHelp`), porque sale a pedido;
- los avisos de error («Sin herramienta»…);
- las notas flotantes y el resplandor del tutorial;
- «Tab» en el panel de contexto de PC.

La chuleta de cada mano en VR ya era de primeras veces (`ControlHintProgress`, 2 usos) y no cambia.

## Cómo funciona

- **`HintMemoryMath`** (nuevo, lógica pura + `HintMemoryMathTests`, 5 tests):
  - `Pending(cuenta, maxMuestras, maxÉxitos)`; un tope de 0 no limita.
  - Formato de guardado `tema=muestras/éxitos;…` y limpieza de temas.
  - Tope de 20 por contador: una acción frecuente, como dibujar, deja de guardarse enseguida.
- **`HintMemory`** (nuevo): la memoria de temas, guardada en PlayerPrefs `"hintMemory.v1"`.
  - `ControlHintProgress.Record` (lo que ya llaman `ActionFeedback.Done` y `ControlHintTracker`) también suma un éxito al tema `accion.<Acción>`.
  - Así «Recargar» se apaga con las recargas reales, sin tocar `PlayerInteractor.cs`.
- **`Hints`** (nuevo, la API para otras tandas):
  ```csharp
  Hints.Show("hojear", "Stick: pasar de página", 6f, HandType.Left);  // al agarrar o abrir, una vez por ocasión (no por frame)
  Hints.Done("hojear");                                               // cuando el jugador lo hizo: deja de salir
  Hints.Pending("hojear");                                            // si todavía saldría
  ```
  - Parámetros opcionales: `maxShows` (3) y `maxDones` (1). Devuelve true si la pista salió.
  - En PC sale con `Hud.Notify`; en VR, con el cartel de pergamino junto a la mano (`VrActionToast`), que ahora acepta una duración.
- **`HintTopics`**: los temas de las pistas de apuntado con sus topes. Se cuentan los éxitos en `PlayerInteractor.Hints.cs`
  (`TrackHintSuccess`):
  - agarrar lo que se apuntaba el cuadro anterior (queda en la mano o arrastrado);
  - apretar con E lo que se aprieta, o guardar un tintero portátil;
  - la vista completa, contada una vez por vista en `ClearHover`.
  - Sin allocations por cuadro: temas constantes, struct de contexto, búsqueda en un diccionario.
- **«Volver a mostrar ayudas»:**
  - Botón chico en el Índice del grimorio, abajo a la derecha. Sale solo si hay algo aprendido u oculto; avisa «Las ayudas se vuelven a mostrar».
  - `ControlHintProgress.ResetAll` y `AnyLearned` cubren también `HintMemory`. Así la fila «Ayudas de controles» de Ajustes (MainMenu, de
    la PC1) ya limpia las dos memorias, sin tocar `MainMenu*`.

## Archivos

Nuevos (copiar de `Logs/tanda/tooltips-primeras18/src/`, Unity crea los `.meta` al importar):
- `Assets/_Project/Scripts/Player/HintMemoryMath.cs`
- `Assets/_Project/Scripts/Player/HintMemory.cs`
- `Assets/_Project/Scripts/Player/Hints.cs` (también contiene `HintTopics`)
- `Assets/_Project/Tests/EditMode/HintMemoryMathTests.cs`

Pares `rep('''viejo''', '''nuevo''')`, cada uno con una sola coincidencia, aplicados **después de los de tooltips18**:

| Archivo de pares | Archivo |
|---|---|
| `parche_hints.txt` (9 pares) | `Assets/_Project/Scripts/Player/PlayerInteractor.Hints.cs` |
| `parche_progress.txt` (3) | `Assets/_Project/Scripts/Player/ControlHintProgress.cs` |
| `parche_controlhint.txt` (1) | `Assets/_Project/Scripts/Player/ControlHintMath.cs` |
| `parche_controltests.txt` (1) | `Assets/_Project/Tests/EditMode/ControlHintMathTests.cs` |
| `parche_toast.txt` (4) | `Assets/_Project/Scripts/Player/VrActionToast.cs` |
| `parche_grimoire.txt` (2) | `Assets/_Project/Scripts/Learning/Grimoire.Screens.cs` |

No toca: `PlayerInteractor.cs`, `.Grab` ni `.Vr`; `PhysicalTool`; `PlayerInputReader`; `MainMenu*`; `GrimoireTexts` ni los textos de controles.
Tampoco toca escenas, prefabs ni assets.

**Compilación offline:** `node Logs/tanda/tooltips-primeras18/compilar_primeras18.mjs <scratch> [--agarre17]` aplica tooltips18 + esta tanda
sobre origin/pc2. Resultado contra 4853a7fa: Runtime, Editor y Tests.EditMode **OK**, tanto sola como con agarre17.

## Mensaje de commit

```
Pistas de primeras veces: HintMemory, Hints.Show y «Volver a mostrar ayudas» en el grimorio

Las pistas de lo apuntado (Agarrar, Vista completa, Recargar, E: <acción>, Guardar tintero) y R/Q/V del
panel de PC se muestran hasta unos usos o unas muestras y se van; se guarda entre partidas. Nueva API
Hints.Show(tema, texto, segundos) para pistas contextuales (PC: aviso de la HUD; VR: cartel junto a la
mano, que ahora acepta duración). ControlHintProgress.ResetAll también limpia HintMemory, así la fila
de Ajustes y el nuevo botón del Índice del grimorio vuelven a mostrar todo. Tanda tooltips-primeras18.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## Para la PC1

**Build:** no hace falta para los tests. Para probar en el Quest, sí: un Build con esto y tooltips18.

**Tests EditMode:** `HintMemoryMathTests` (5) y `ControlHintMathTests.PistasDePcQueSeApagan` (cambió: R, Q y V ahora se apagan).

**Pruebas a mano en PC** (antes, borrar la clave `hintMemory.v1` o usar el botón nuevo):
1. Apuntar una caja: sale «E: Agarrar». Agarrarla y soltarla 3 veces: al volver a apuntar ya no sale.
2. Apuntar una puerta: «E: Abrir». Abrir y cerrar 3 veces: ya no sale.
3. Recargar 2 veces en el tintero: «R: Recargar tinta» deja de salir en la mira, y R deja de salir en el panel de contexto.
4. Grimorio → Índice: aparece «Volver a mostrar ayudas». Tocarlo: sale el aviso y las pistas vuelven. El botón desaparece hasta aprender algo.
5. Ajustes → «Ayudas de controles»: con algo aprendido dice «Volver a mostrar», y también reinicia estas pistas.

**En el Quest:**
- «Agarrar» junto al objeto apuntado se va tras 3 agarres con el gatillo.
- El botón del grimorio se puede tocar con el rayo.

**Capturas:**
- `Docs/Capturas/hud/primeras18_indice_boton.png`: Índice del grimorio con el botón.
- `Docs/Capturas/hud/primeras18_sin_agarrar.png`: caja apuntada después de 3 agarres, sin pista.

## Pendiente o a confirmar

- La primera vez puede convenir mostrar «Agarrar» aunque el jugador ya agarró en otro dispositivo, porque `HintMemory` no separa PC de VR.
  Hoy no separa, para no repetir la pista. Si Tamara prefiere separar, el tema se arma con `ControlHintProgress.CurrentDevice`.
- libros-3d-vr ya usa la API: hojear18b (`Logs/tanda/hojear18.md`, `PageHints.cs`) llama `Hints.Show("hojear", …)` al agarrar un
  cuaderno o abrir el libro en la mano, y `Done` al pasar una página. **Instalar esta tanda antes que hojear18b** (si no, no compila).
