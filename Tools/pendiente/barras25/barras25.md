# barras25 — auditoría de las barras contextuales de PC y estándar propuesto (para que lo apruebe Tamara)

Base: origin/main **c15b2240**. Sin código.

**Cómo se midió:**
- Las medidas salen del código: `UI/SpellUI.uss`, `UI/Hud.uxml`, `UI/HudController.cs`, los `HudHints` de cada objeto y `SpellPanelSettings.asset`.
- No hay capturas: la PC2 no corre Play ni capturas, así que no se tomó `Logs/unity.lock`.

**Mockups:** antes y después a escala 0,5 de la referencia 1920×1080, en esta carpeta.
- `barras25_pluma.svg`
- `barras25_pluma_hoja.svg`
- `barras25_goma.svg`

Recortes de la zona de abajo, para leerlos sin hacer zoom, en `detalle/`. Los genera `gen_mockups.mjs`: las medidas del «antes» son las del USS.

## 1. Auditoría

**Hay un solo sistema.** En PC todas las barras de objeto son la misma pieza, abajo al centro y en dos capas:
- **Barra de objetos** (abajo): Grimorio | mano izquierda | 3 slots de la mano derecha | Tinta, con el distintivo del cinturón a la izquierda si lo hay.
- **Panel de contexto** (encima): nombre del objeto + lo suyo (barra de tinta en la pluma, grosores en la goma, página en libros y cuadernos), y
  debajo las pistas de teclas. Si la otra mano sostiene algo, se suma un segundo bloque igual.

Comparten piezas, pero el panel cambia mucho de tamaño según el objeto. No hay un estándar de medidas: cada caso cae donde le toca.

### Tamaños (unidades de la referencia 1080p)

| Pieza | Medida |
|---|---|
| Slot | 64 × 64 de marco, 76 de ancho con el nombre; bandeja con padding 18/14/8 |
| Alto de la barra | 112 (marco + nombre de 20 debajo de cada slot) |
| Ancho de la barra | 668 sin cinturón; 812 con cinturón (los 3 cartuchos chicos + el distintivo) |
| Panel de contexto | padding 7/18; nombre 18 negrita; pistas 14 con keycap de 22 |
| Pistas con 2 o más | **dos columnas en un ancho fijo de 600** (`.hud--pc .hints--cols`): el panel salta de ~200 a 636 de ancho apenas hay dos pistas |

### Cuánto alto ocupa abajo

| Objeto en la mano | Pistas (PC) | Alto total del bloque | % de 1080 |
|---|---|---|---|
| Pluma | 4 o 5 (Clic, Ctrl+Z, R, [V], Q) | **258** | **24 %** |
| Goma | 4 + grosores | 232 | 21 % |
| Trapo | 2 | ~206 | 19 % |
| Sello | 2 (nombre largo, «Sello grande: Fuego (3)») | ~206 | 19 % |
| Pluma + hoja en la otra mano | 4 + 6 | **342** | **32 %** |
| Pluma + cuaderno | 4 + 7 (Z/X página) | ~368 | ~34 % |

### Balance

- **La barra carga el peso a la derecha.**
  - El centro de la pantalla cae entre la mano izquierda y los 3 slots de la derecha.
  - Lo más pesado queda a la derecha del centro: la bandeja de 3 slots, el slot activo con brillo y los cartuchos (con cinturón son 3).
  - A la izquierda solo quedan dos bandejas de un slot.
- **El panel carga el peso a la izquierda.**
  - La línea del nombre va centrada (~200 de ancho).
  - Las pistas van en dos columnas alineadas a la izquierda dentro de 600, y cada pista es corta («R tinta», «Q arrojar»).
  - Queda un hueco grande a la derecha de cada columna, el texto se ve desparejo debajo de un título centrado y el bloque parece una tabla.
- **Las dos manos van apiladas en un solo panel** (pluma arriba, hoja abajo), así que no se ve qué pista es de qué mano. El panel crece hacia arriba
  en vez de ocupar el ancho que sobra.
- **Con 2 pistas cortas** (trapo, sello) el panel ya ocupa 636 de ancho, casi vacío.

### Qué tapa

- Con pluma y hoja, el bloque sube hasta y≈738: cubre el tercio de abajo, que es justo donde queda la hoja sostenida y el piso cerca.
- Con la vista de dibujo (Tab), la hoja enfocada queda casi pegada al panel.
- La mira (y=540) y su pista «E» no se tocan.

### Escalado

`SpellPanelSettings` usa Scale With Screen Size, referencia 1920×1080, *match* 0,5 (mitad ancho, mitad alto).

| Pantalla | Escala | Lienzo lógico | Pluma + hoja |
|---|---|---|---|
| 1920×1080 | 1,00 | 1920×1080 | 32 % del alto |
| 2560×1440 | 1,33 | 1920×1080 | 32 %, igual |
| 1920×1200 (16:10) | 1,05 | 1822×1139 | 30 %, entra bien |
| 1280×800 (16:10) | 0,70 | 1822×1139 | 30 %; las pistas de 14 quedan en **~10 px reales**, justas |
| 2560×1080 (21:9) | 1,15 | 2216×935 | **37 %**: el peor caso, porque el ancho agranda la HUD pero el alto no crece |
| 1280×720 | 0,67 | 1920×1080 | 32 %; pistas a ~9 px reales |

- El *match* 0,5 hace que la HUD crezca con el ancho: en 21:9 ocupa más alto que en 16:9.
- Como todo está pensado para una altura de referencia, *match* = 1 (por alto) la dejaría igual en cualquier relación de aspecto.

### VR

El mismo documento se usa en VR sin `.hud--pc` y queda como está. Las muñecas son otra pieza (munecas21). barras25 toca solo lo que cuelga de `.hud--pc`.

### Objetos sin barra propia

Libros de la biblioteca (solo «E leer» en la mira) y tinteros (pistas en la mira). No hay varita en main.

## 2. Estándar propuesto: «barra contextual»

Una sola regla para todos los objetos, todo centrado sobre el centro de la pantalla:

1. **La barra se centra en la mano derecha.**
   - La bandeja de 3 slots queda en el medio exacto, con el grimorio y la mano izquierda a la izquierda, y la tinta (y el cinturón) a la derecha.
   - Separación entre grupos 20, y 8 dentro de un grupo.
2. **Celda única:**
   - marco 64, bandeja con padding 12/12/6 y slot de 72 (antes 76 y 18/14/8);
   - nombre del slot de 14 en un renglón de 18;
   - alto de la barra **102** (antes 112).
   - Los cartuchos chicos del cinturón mantienen su 78 %.
3. **Una tarjeta, al ancho de su contenido.**
   - Va 10 sobre la barra y centrada en pantalla. Lleva el nombre (16 negrita) y su dato: tinta, grosores o página.
   - Debajo, **las pistas en fila como chips** «tecla + verbo», separadas 16. Bajan de renglón solo si no entran: como mucho 2 filas.
   - Padding 6/12. Ancho máximo 560 con una mano y 440 + 400 con las dos.
   - Se acaban el ancho fijo de 600 y las columnas.
4. **Las dos manos van lado a lado, no apiladas.**
   - Con algo en cada mano, la misma tarjeta tiene dos columnas separadas por una raya fina dorada.
   - A la izquierda va la mano izquierda, sobre su slot; a la derecha, la mano derecha.
   - Cada pista queda del lado de la mano que la usa.
5. **Textos de pista cortos:**
   - Verbo sin artículo y la tecla en el keycap.
   - Lo que hoy es una frase pasa a un chip corto: «E: soltar (mantener: flotar)» queda «E soltar · mant.: flotar».
   - «Clic der.+mouse: girar» queda «Clic der. girar».
   - No se cambia ningún control: solo cómo se escriben las pistas.
6. **Escalado:** `SpellPanelSettings` *match* 0,5 → **1 (por alto)**: el mismo % de pantalla en 16:9, 16:10 y 21:9.
   - Es un `.asset`: se cambia desde el Editor (RunCommand en la PC1), no a mano.
   - Opcional: piso de 16 px reales para las pistas en 720p.

**Resultado en los mockups** (alto del bloque de abajo, 1080p):

| Caso | Antes | Después |
|---|---|---|
| Pluma | 258 (24 %) | **190 (18 %)** |
| Goma | 232 (21 %) | **190 (18 %)** |
| Pluma + hoja | 342 (32 %) | **242 (22 %)** |

En 21:9, con *match* 1, quedan los mismos porcentajes; hoy da 37 %.

## 3. Qué tocaría la implementación (después del sí)

- **`UI/SpellUI.uss`:** solo reglas bajo `.hud--pc`, así VR no cambia:
  - las medidas de slot y bandeja;
  - `.context` al ancho del contenido;
  - las pistas en fila (sin `hints--cols`);
  - la tarjeta de dos columnas.
- **`UI/Hud.uxml`:** `ctx-sec` antes de `ctx-main` dentro de un `context` en fila (dos columnas). La barra queda con espaciadores simétricos.
- **`UI/HudController.cs`:**
  - sacar `hints--cols`;
  - poner la clase de dos columnas cuando hay dos manos;
  - el separador como borde izquierdo de la columna derecha.
- **Textos de pista:**
  - `HudText.SecondaryHints`, `PhysicalTool`, `PhysicalCanvas` y `Stamp`, que son cortos y solo de PC;
  - `GrimoireTexts` y `GAME_DESIGN` no cambian, porque los controles no cambian.
- **PanelSettings:** *match* 1, por RunCommand en la PC1.
- **Harness:** capturas de PC en 1080p, 1440p, 1920×1200 y 2560×1080 con pluma, goma y pluma + hoja, más el chequeo `HudController.PcHierarchy` que ya existe.
- **Build:** sí.

## Preguntas para Tamara

1. ¿Te gustan **las dos manos lado a lado** en una tarjeta, o preferís dos tarjetas separadas, cada una sobre su mano?
2. ¿Cambio el escalado a **«por alto»** (*match* 1)? En 21:9 la HUD queda más chica que hoy, igual que en 16:9.
3. ¿Saco el **nombre debajo de cada slot** y dejo solo el del activo? La barra bajaría 18 más, pero se pierde leer de un vistazo qué hay en cada slot.
