# Tanda 18 — hojear18 (PC2)

> **hojear18 ya está commiteado (24279a94).** Lo que sigue es **hojear18b**, que va encima. La parte de hojear18 queda más abajo como referencia;
> sus patches (`hojear18-codigo.patch`, `smoke.patch`, `docs.patch`) ya están aplicados y no hay que volver a aplicarlos.

## hojear18b — pestañas de colores en los cuadernos y pista de cómo pasar de página

Pedido de Tamara (referencia: una carpeta acordeón con solapas de colores).
- **Base:** pc2 en `24279a94`. Compila fuera de Unity (Runtime, Editor y Tests EditMode: OK) con `node Logs/tanda/compilar_hojear18.mjs`.
- **Sin Play ni Build en la PC2.** No toca `PlayerInputReader*` ni `VrHandInput`.

**Pestañas** (`NotebookTabs` + `NotebookTabsMath`):
- Una por hoja, de colores (coral, mostaza, menta, cielo, lila, rosa, naranja, verde agua), con el número.
- Sobresalen del borde de arriba, escalonadas de izquierda a derecha.
- La de la hoja actual sobresale más (2,4 cm contra 1,6) y va con su color pleno; las demás, un poco lavadas.
- La que tiene encima el dedo, el rayo o la retícula se aclara.
- En la libreta S (redonda) siguen el canto.
- Las agrega `NotebookPages.Awake`: no hace falta tocar escenas.

**Saltar a una hoja:**
- **VR:** tocar una pestaña con el dedo de la mano libre (manos) o con el frente del mando, en el cuaderno que se sostiene. También apuntar a una de cualquier cuaderno a la vista y apretar el gatillo (o pellizcar). Vibra.
  - Ese apretón no agarra ni dibuja (`VrPageFlip.ClaimsGrab`).
  - Un mando que sostiene algo con el gatillo no salta al rozar una pestaña.
- **PC:** la retícula sobre una pestaña la resalta y el clic salta a esa hoja. El clic queda consumido: la herramienta no dibuja.

**Cuánto cuestan:**
- Una malla compartida (quad de doble cara; el dorso con la U espejada, así el número se lee igual de atrás).
- Un material compartido `RuntimeMaterials.Unlit`, sin `Shader.Find` (KI-178).
- Una textura de 192×32 con los números 1 a 8, hecha una sola vez.
- El color y la celda del número de cada pestaña van por `MaterialPropertyBlock` (`_BaseColor`, `_BaseMap_ST`).
- **Sin colliders**, para no tocar la física del cuaderno: se eligen con un rayo hecho a mano contra el plano de las pestañas, y `PlayerInteractor.RayClearTo` revisa que no haya nada en el medio.
- Cada cuaderno se redibuja solo cuando cambian la hoja, la cantidad, el resaltado o la escala, sin allocations por cuadro.

**Pista** (`PageHints`, con la API `Hints` de hud-ui, tooltips-primeras18, ya en pc2):
- Sale unos segundos al agarrar un cuaderno (en la mano o arrastrado) o al abrir el libro en la mano.
- VR: «Stick ◀▶ o arrastrá la esquina», junto a la mano que lo sostiene.
- PC: «Z / X o flechas: pasá la página». **No dice «rueda»**, porque la rueda ya no pasa páginas (`PlayerInputReader.Scroll`: «Ya no pasa paginas»).
- Se da por aprendida al pasar una página de cualquier forma: stick, teclas, gesto o pestaña.
- El harness no gasta las muestras ni la marca como aprendida.

**A verificar en el visor:** que la fuente del cartel de VR tenga ◀ ▶. Si sale un cuadradito, cambiarlo por «Stick a los lados» en `GrimoireTexts.PageHintVr`.

### Archivos (hojear18b)

Nuevos. Copiar tal cual (son CRLF); Unity genera las `.meta`:
- `Logs/tanda/hojear18/archivos/Scripts/World/NotebookTabs.cs` → `Assets/_Project/Scripts/World/NotebookTabs.cs`
- `Logs/tanda/hojear18/archivos/Scripts/World/NotebookTabsMath.cs` → `Assets/_Project/Scripts/World/NotebookTabsMath.cs`
- `Logs/tanda/hojear18/archivos/Scripts/Player/PageHints.cs` → `Assets/_Project/Scripts/Player/PageHints.cs`
- `Logs/tanda/hojear18/archivos/Tests/EditMode/NotebookTabsMathTests.cs` → `Assets/_Project/Tests/EditMode/NotebookTabsMathTests.cs` (5 tests)

Existentes. Los patches están verificados con `git apply --check` sobre `24279a94`:
- `Logs/tanda/hojear18/hojear18b-codigo.patch`: `VrPageFlip`, `VrHeldBook`, `PlayerInteractor`, `PlayerInteractor.Vr`, `GrimoireTexts`, `VrControlsPanel`, `NotebookPages` y `HarnessPageFlip`.
- `Logs/tanda/hojear18/docs-b.patch`: `Docs/GAME_DESIGN.md` y `Docs/CHANGELOG.md`.

```powershell
Copy-Item Logs/tanda/hojear18/archivos/Scripts/World/NotebookTabs.cs, Logs/tanda/hojear18/archivos/Scripts/World/NotebookTabsMath.cs Assets/_Project/Scripts/World/
```
```powershell
Copy-Item Logs/tanda/hojear18/archivos/Scripts/Player/PageHints.cs Assets/_Project/Scripts/Player/
```
```powershell
Copy-Item Logs/tanda/hojear18/archivos/Tests/EditMode/NotebookTabsMathTests.cs Assets/_Project/Tests/EditMode/
```
```powershell
git apply Logs/tanda/hojear18/hojear18b-codigo.patch Logs/tanda/hojear18/docs-b.patch
```

Después de que Unity genere las 4 `.meta`:

```powershell
git add Assets/_Project/Scripts/World/NotebookTabs.cs Assets/_Project/Scripts/World/NotebookTabs.cs.meta Assets/_Project/Scripts/World/NotebookTabsMath.cs Assets/_Project/Scripts/World/NotebookTabsMath.cs.meta Assets/_Project/Scripts/Player/PageHints.cs Assets/_Project/Scripts/Player/PageHints.cs.meta Assets/_Project/Tests/EditMode/NotebookTabsMathTests.cs Assets/_Project/Tests/EditMode/NotebookTabsMathTests.cs.meta Assets/_Project/Scripts/Player/VrPageFlip.cs Assets/_Project/Scripts/Player/VrHeldBook.cs Assets/_Project/Scripts/Player/PlayerInteractor.cs Assets/_Project/Scripts/Player/PlayerInteractor.Vr.cs Assets/_Project/Scripts/Learning/GrimoireTexts.cs Assets/_Project/Scripts/Player/VrControlsPanel.cs Assets/_Project/Scripts/World/NotebookPages.cs Assets/_Project/Editor/HarnessPageFlip.cs Docs/GAME_DESIGN.md Docs/CHANGELOG.md
```

`GAME_DESIGN` y `CHANGELOG` son compartidos: si tienen cambios ajenos sin commitear, agregá solo mis hunks.

Mensaje:

```
Cuadernos: pestañas de colores con el número de hoja y pista de cómo pasar de página

Una pestaña por hoja sobre el borde de arriba, escalonadas como una carpeta acordeón;
la de la hoja actual sobresale más. Tocarla o apuntarla + gatillo (VR) o hacerle clic
(PC) salta a esa hoja. Malla y material compartidos, color y número por
MaterialPropertyBlock, sin colliders. Pista de primeras veces al agarrar un cuaderno
o abrir el libro en la mano (Hints). NotebookTabsMath (+5 tests) y chequeo de smoke.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

**Build:** sí, para el Quest. No toca escenas, prefabs ni ProjectSettings.

### Pruebas en la PC1 (hojear18b)
1. **EditMode:** los 5 de `NotebookTabsMathTests`.
2. **`HarnessPlaySmoke`:** el chequeo «VR hojear un cuaderno» ahora también pide que haya pestañas, que un rayo a la última la elija y que saltar deje el cuaderno en esa hoja.
3. **Captura (PC):** un cuaderno de cerca, con las pestañas a la vista (8 colores, números legibles, la actual más alta).

### Para Tamara (hojear18b)
1. **Las pestañas:** que se vean de colores con su número arriba del cuaderno y que la de la hoja en la que estás sobresalga.
2. **VR:** tocar una con el dedo (o el frente del mando) salta a esa hoja. Apuntar a una de lejos y apretar el gatillo, también. Con las manos, pellizcando.
3. **PC:** mirar una pestaña la resalta y el clic salta. El clic no dibuja.
4. **La pista:** al agarrar un cuaderno o abrir un libro sale unos segundos cómo pasar de página. Deja de salir cuando pasás una página («Volver a mostrar ayudas» la trae de nuevo).
5. Que dibujar cerca del borde de arriba no salte de hoja sin querer.

---

## hojear18 (ya commiteado en 24279a94)

Pedido de Tamara: en VR, hojear los cuadernos y el libro de la biblioteca que se lee en la mano con un gesto de la otra mano.
- **Base:** pc2 en `4bc96aa5`, que ya trae agarre17 (`937c3099`) y manos18 (`696c5f87`).
- **Compilación:** fuera de Unity (Roslyn + rsp de Bee), sobre la copia de trabajo con los archivos de la tanda encima y el patch del smoke aplicado.
  Runtime, Editor y Tests EditMode: OK. También compiló sobre la base anterior (HEAD de agarre17 + los archivos de `Tools/pendiente/manos18`).
  Para repetir: `node Logs/tanda/compilar_hojear18.mjs`.
- **Sin Play ni Build en la PC2.**
- **No toca `PlayerInputReader*`** (Damián) ni `VrHandInput` (vr-manos).

## Qué hace

**El gesto.** Con el cuaderno o el libro en una mano, la otra agarra el **borde o una esquina** de la hoja y la arrastra al otro lado.
- Con mandos se agarra con el gatillo, con el mismo `VrGrabInput` de agarre17 (histéresis 0,5 / 0,25).
- Con las manos se agarra con el pellizco índice-pulgar, leído crudo. El puño sigue siendo agarrar.
- Mientras se arrastra, la hoja **se dobla** siguiendo a la mano: el borde va adelante del lomo, y si se la agarró de una esquina se dobla en diagonal.
- Al soltar, si pasó de la mitad termina de dar vuelta y **vibra** en esa mano. Si no, vuelve sola.
- **Cuaderno:** el borde derecho pasa a la siguiente y el del espiral (izquierdo) trae la anterior.
- **Libro:** la página derecha pasa a la siguiente y la izquierda vuelve.

**Zona de agarre** (`PageFlipMath`): los últimos 5 cm de la hoja hacia el borde libre, más 3,5 cm afuera del canto, en toda la altura
(esquinas incluidas) y a ±5 cm del plano. El medio de la hoja queda libre para dibujar.

**Lo que no cambia:**
- El stick derecho a los lados pasa de página igual que antes. Mientras una hoja está a medio pasar no hace nada.
- El grimorio queda como está.
- En el libro siguen andando tocar la esquina de abajo y retirar el dedo, los botones «Aprender» y «Ver en panel», y A/X.

**Para que el gesto no choque con otras cosas:**
- El apretón sobre el borde no agarra otra cosa: `PlayerInteractor.HandleInteraction` consulta `VrPageFlip.ClaimsGrab`.
- El apretón sobre el borde no dibuja, aunque la mano tenga una herramienta elegida en la muñeca (`HandleUsage`).
- Una herramienta **sostenida con el gatillo** ocupa la mano: con esa mano no se hojea (el gatillo ya está apretado).
- Con las manos, el pellizco sobre el borde no camina: `VrHandInput.WalkBlocked` se pide solo mientras la pinza está sobre el borde o arrastrando.
- En el libro, tocar «Aprender» o «Ver en panel» no se dispara si el dedo está en la zona del borde.

**Cómo se ve la hoja del cuaderno:**
- Es una **foto de la página**: una copia de su textura al empezar, no una por cuadro.
- Hacia adelante, el cuaderno ya muestra la siguiente debajo.
- Hacia atrás, una tapa con la foto de la actual la cubre hasta que la anterior baja encima.
- Si se suelta antes de la mitad, el cuaderno vuelve a la página de antes.
- Toma el material del cuaderno, sin `Shader.Find` (KI-178).
- **Límite:** en la libreta S (circular) la hoja que se dobla es rectangular.

**Libro en la mano:**
- La hoja que se pasa ahora es una malla que se dobla en vez de dos quads rígidos. También se dobla con el stick, a la altura del medio.
- El agarre pasó de la esquina de abajo a todo el borde.
- La pista de abajo dice «Arrastrá el borde o stick: pasá la página» y se achica sola para entrar en una línea.

**Sin allocations por cuadro:** `PageLeafMesh` pre-aloca la grilla (14×6, frente y dorso), y las fotos son RenderTextures que se reutilizan.

## Para Damián (textos de controles; `PlayerInputReader` no se tocó)
- **`GAME_DESIGN` (Controles):** la fila del cuaderno (stick a los lados, o hojear) y la del libro de la biblioteca (hojear en lugar de «pellizcarla y arrastrarla»).
- **`GrimoireTexts`:**
  - fila VR «Libro», que ahora dice «gatillo: se abre en la mano»;
  - fila nueva «Hojear»;
  - fila «Hojear» en «Con las manos»;
  - `BookHintTurn`.
- **`VrControlsPanel`:** una línea «Hojear» al pie de los mandos y otra en el cartel de las manos.

**Aviso:** `Tools/pendiente/manos18/VrControlsPanel.cs` es **más viejo** que el que quedó en pc2, porque deshace los textos de agarre17.
No hay que instalarlo. Mi copia parte del de pc2.

## Archivos

Nuevos. Copiar tal cual (son CRLF); Unity genera las `.meta`:
- `Logs/tanda/hojear18/archivos/Scripts/Player/PageFlipMath.cs` → `Assets/_Project/Scripts/Player/PageFlipMath.cs`
- `Logs/tanda/hojear18/archivos/Scripts/Player/PageLeafMesh.cs` → `Assets/_Project/Scripts/Player/PageLeafMesh.cs`
- `Logs/tanda/hojear18/archivos/Scripts/Player/VrPageFlip.cs` → `Assets/_Project/Scripts/Player/VrPageFlip.cs` (incluye `PageGrabInput`)
- `Logs/tanda/hojear18/archivos/Tests/EditMode/PageFlipMathTests.cs` → `Assets/_Project/Tests/EditMode/PageFlipMathTests.cs` (8 tests)
- `Logs/tanda/hojear18/archivos/Editor/HarnessPageFlip.cs` → `Assets/_Project/Editor/HarnessPageFlip.cs`

Existentes. Los patches están verificados con `git apply --check` sobre `4bc96aa5`:
- `Logs/tanda/hojear18/hojear18-codigo.patch`: `VrHeldBook`, `PlayerInteractor`, `PlayerInteractor.Vr`, `GrimoireTexts`, `VrControlsPanel` y `HarnessHeldBook`.
  Las copias completas están en `archivos/`.
- `Logs/tanda/hojear18/smoke.patch`: `HarnessPlaySmoke`, 4 líneas después del chequeo «VR libro en la mano».
- `Logs/tanda/hojear18/docs.patch`: `Docs/GAME_DESIGN.md` y `Docs/CHANGELOG.md`.

## Instalar (en la raíz)

```powershell
Copy-Item Logs/tanda/hojear18/archivos/Scripts/Player/PageFlipMath.cs, Logs/tanda/hojear18/archivos/Scripts/Player/PageLeafMesh.cs, Logs/tanda/hojear18/archivos/Scripts/Player/VrPageFlip.cs Assets/_Project/Scripts/Player/
```
```powershell
Copy-Item Logs/tanda/hojear18/archivos/Tests/EditMode/PageFlipMathTests.cs Assets/_Project/Tests/EditMode/
```
```powershell
Copy-Item Logs/tanda/hojear18/archivos/Editor/HarnessPageFlip.cs Assets/_Project/Editor/
```
```powershell
git apply Logs/tanda/hojear18/hojear18-codigo.patch Logs/tanda/hojear18/smoke.patch Logs/tanda/hojear18/docs.patch
```

Abrir Unity para que genere las 5 `.meta` y después:

```powershell
git add Assets/_Project/Scripts/Player/PageFlipMath.cs Assets/_Project/Scripts/Player/PageFlipMath.cs.meta Assets/_Project/Scripts/Player/PageLeafMesh.cs Assets/_Project/Scripts/Player/PageLeafMesh.cs.meta Assets/_Project/Scripts/Player/VrPageFlip.cs Assets/_Project/Scripts/Player/VrPageFlip.cs.meta Assets/_Project/Tests/EditMode/PageFlipMathTests.cs Assets/_Project/Tests/EditMode/PageFlipMathTests.cs.meta Assets/_Project/Editor/HarnessPageFlip.cs Assets/_Project/Editor/HarnessPageFlip.cs.meta Assets/_Project/Scripts/Player/VrHeldBook.cs Assets/_Project/Scripts/Player/PlayerInteractor.cs Assets/_Project/Scripts/Player/PlayerInteractor.Vr.cs Assets/_Project/Scripts/Learning/GrimoireTexts.cs Assets/_Project/Scripts/Player/VrControlsPanel.cs Assets/_Project/Editor/HarnessHeldBook.cs Assets/_Project/Editor/HarnessPlaySmoke.cs Docs/GAME_DESIGN.md Docs/CHANGELOG.md
```

`HarnessPlaySmoke`, `GAME_DESIGN` y `CHANGELOG` son compartidos: si tienen cambios ajenos sin commitear, agregá solo mis hunks.

Mensaje:

```
VR: hojear cuadernos y el libro en la mano agarrando el borde de la hoja

Con un cuaderno o el libro de la biblioteca en una mano, la otra agarra el borde o
una esquina de la hoja (gatillo con mandos, pellizco con las manos) y la arrastra:
la hoja se dobla siguiendo la mano, pasa si cruza la mitad (vibra) y si no vuelve.
El stick a los lados sigue pasando de página; el apretón sobre el borde no agarra
ni dibuja y el pellizco ahí no camina. PageFlipMath (+8 tests), PageLeafMesh,
VrPageFlip y chequeos de smoke del libro y del cuaderno.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

**Build:** sí, para probarlo en el Quest. No toca escenas, prefabs ni ProjectSettings.

## Pruebas en la PC1 (sin visor)
1. **EditMode:** los 8 de `PageFlipMathTests`, y que `HeldBookMathTests` siga en verde.
2. **`HarnessPlaySmoke`:**
   - **«VR libro en la mano»** ahora también arrastra la hoja: hacia atrás sin pasar, atrás, adelante sin pasar y adelante.
   - **«VR hojear un cuaderno»** (nuevo) toma un cuaderno de la escena con 2 hojas o más. Prueba adelante y atrás, soltando antes y después de la mitad, y revisa que la hoja doblada aparezca al arrastrar y se esconda al terminar.
   - Si falla, el log `[PlaySmoke] hojear (VR): …` dice qué pasó.

## Para Tamara en el visor
1. **Cuaderno con mandos:** con el cuaderno en una mano, apretá el gatillo de la otra sobre el borde derecho y arrastrá a la izquierda.
   - La hoja se tiene que doblar siguiendo la mano.
   - Soltada antes de la mitad vuelve; pasada la mitad da vuelta y vibra.
   - Probá también agarrarla de una esquina: se dobla en diagonal.
2. **Atrás:** el borde del espiral (izquierdo) arrastrado a la derecha trae la página anterior.
3. **Con las manos:** lo mismo pellizcando el borde. Al pellizcar el borde no tenés que caminar.
4. **Libro de la biblioteca:** el mismo gesto en los bordes de las dos páginas. Siguen andando el stick, tocar la esquina, «Aprender» y A/X.
5. **Que no moleste:**
   - dibujar cerca del borde con la pluma;
   - el stick derecho a los lados sigue pasando de página;
   - con una herramienta sostenida con el gatillo, esa mano no hojea (el stick sí).
