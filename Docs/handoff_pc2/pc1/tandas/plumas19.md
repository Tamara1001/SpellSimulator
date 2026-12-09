# Tanda 19: plumas19

Pedido de Tamara: los lápices, pinceles y plumas de dibujo son feos. Tienen que ser todos **plumas** y verse mucho más lindos, con el estilo de los talleres de brujas y el plumín de la pluma de Coco.

- **Base:** hice fetch; origin/main está en `64e4ee8c`.
- **Sin Play ni Build.** Hace falta regenerar el mapa (`MapBuilder.Build`, en la PC1) y una Build para el Quest.
- **Antes de aplicar, que Tamara mire los renders:** [`Docs/Referencias/WHA/render/plumas19/`](../../Docs/Referencias/WHA/render/plumas19/). Así se aprobaron los kits anteriores.
  - `plumas_antes_despues.png`
  - `plumas_frente.png` y `plumas_dorso.png`
  - `plumas_plumines.png`
  - `plumas_remates.png` (v2: primer plano de los remates)
  - `plumas_tinta_llena_mitad_vacia.png`

## Plan (5 líneas)

1. Los cinco grosores del catálogo pasan a ser cinco plumas de mojar hechas en Blender, como el kit de escritura. Tienen la **misma punta, largo, origen, collider y RaycastTool** que la herramienta de hoy.
2. Una base común (mango torneado, virola, tubito de tinta, remate de pluma: gota de latón o pluma de ave) con variantes por grosor que se distinguen de lejos.
3. **Tubito de tinta:** la columna (InkIndicator) se escala en Y con la tinta que queda (`PhysicalTool.inkLevel`, `InkGaugeMath`). El color sigue por MaterialPropertyBlock y el material es compartido.
4. Los nombres pasan a ser de plumas (`BrushRules.Catalog`, grimorio, cartel de la tienda). El agarre, la pose en la mano y el cinturón no cambian.
5. Renders para que Tamara apruebe; la PC1 regenera el mapa y prueba en PC y Quest.

## Las cinco plumas

Herramienta de hoy → FBX nuevo:

| Grosor (catálogo) | Antes | Ahora | Plumín | Laca / esmalte | Remate | Tris (+ contorno, + tinta) |
|---|---|---|---|---|---|---|
| 0 · 4 mm | Pluma fina (`Pen`) | **Pluma fina**, `SM_Pluma_Fina` | aguja, como el de Coco | ciruela / azul | gota de latón | 1108 + 1048 + 44 |
| 1 · 8 mm | Lápiz (`Pencil`) | **Pluma media**, `SM_Pluma_Media` | redondo, con bolita | nogal / verde | gota de latón | 1126 + 1066 + 44 |
| 2 · 20 mm | Pincel (`Brush`) | **Pluma gruesa**, `SM_Pluma_Gruesa` | cuchara ancha | verde azulado / rojo | pluma de ave chica | 1512 + 1016 + 44 |
| 3 · 40 mm | Pincel plano (`FlatBrush`) | **Pluma de cincel**, `SM_Pluma_Cincel` | cincel recto, 2 ranuras | azul / ámbar | pluma de ave mediana | 1528 + 996 + 44 |
| 4 · 80 mm | Brocha (`BigBrush`) | **Pluma de cartel**, `SM_Pluma_Cartel` | placa ancha, 3 ranuras | carmín / violeta | pluma de ave grande | 1564 + 996 + 44 |

**Todas tienen:**
- un plumín de acero chato con ranura, agujero de respiro y un grabado dorado;
- una virola de latón moleteada que pasa de chata a redonda;
- un agarre de madera laqueada con cintura para los dedos y un **anillo esmaltado del color del grosor**;
- el **tubito**: dos aros de latón, tres varillas, vidrio claro y la tinta adentro;
- una caña superior con filetes de latón y un collarín con esmalte del color del grosor.

**Remate (v2, devolución de Tamara: la bolita roja se leía como goma de borrar).** Ya no hay bolita:
- **Gruesa, cincel y cartel:** un cono de latón se afina hasta una **virola dorada fina** de la que nace la pluma de ave. La pluma tiene cañón pelado, **raquis de marfil visible**, barbas a los dos lados (una más angosta) con panza y curvadas en cuchara, peinadas hacia la punta, y **la punta cae** hacia atrás con el último quinto más oscuro.
- **Fina y media:** una **gota de latón ornamentada** (collarín, cintura, bulbo con filete y una aguja con perla).

**Detalles técnicos:**
- Las puntas se verificaron en Blender: el vértice más bajo cae exacto en −0,100 / −0,118 / −0,140 / −0,144 / −0,145.
- Las plumas de ave son calcos de doble cara, fuera del casco de contorno; asoman por arriba del collider (solo se ven).
- Hoy la pluma de mojar tiene 1192 + 1192 tris; las nuevas quedan en ese orden.
- La pluma de Coco (easter egg) no cambia.

## Código

- **`ToolModels`:**
  - Carga `SM_Pluma_*` con los mismos parámetros de collider y punta que hoy.
  - Si falta el FBX nuevo, usa el anterior; si falta ese, la malla por código.
  - `AddIndicator(level: true)` pone el pivote de la columna abajo de todo y asigna `PhysicalTool.inkLevel`.
- **`PhysicalTool`:**
  - Campo nuevo `inkLevel`.
  - `RefreshInkVisual`, que ya corre al cambiar la tinta, escala la columna con `InkGaugeMath.Level`: con poca tinta queda un fondito; vacía, casi nada.
  - Con tubito, la tinta conserva su color (normal, poderosa o resistente) y la cantidad la dice el alto. Sin tubito, sigue el apagado de siempre.
  - Sin allocations por cuadro.
- **Nombres:**
  - `BrushRules.Catalog`: Pluma fina, Pluma media, Pluma gruesa, Pluma de cincel y Pluma de cartel. El nombre por defecto pasa a ser «Pluma».
  - Grimorio: «Pluma gruesa — trazo ancho, gasta más» y «Pellizco — cualquier pluma».
  - Cartel de la tienda: «PLUMAS».
  - Los GameObjects (`Pen`, `Pencil`, `Brush`, `FlatBrush`, `BigBrush`) y las plantillas del restocker **no se renombran**, para no romper escenas, harness ni restocker.
- **Tests:** `InkGaugeMathTests` (5) y `BrushRulesTests` (el nombre por defecto).

## Verificación en la PC2

- `node Logs/tanda/plumas19_compilar.mjs <scratch>`: copia limpia de `origin/main` (64e4ee8c) más la tanda. Runtime, Editor y Tests EditMode: **OK**.
- Blender 5.3 sin interfaz: `blender -b -P Logs/tanda/plumas19/plumas19.py -- <raíz>`. Reusa las utilidades de `Tools/Blender/WHA/escritura.py` sin exportar nada de ese script. Los FBX quedan en `Logs/tanda/plumas19/fbx/`.
- **No probado:** los tests no corren fuera de Unity, y no se vio en el juego (mano, cinturón, Quest).

## Archivos

| Fuente | Destino |
|---|---|
| parche (`Logs/tanda/plumas19_apply.js`) | `Editor/Map/ToolModels.cs`, `Editor/Map/MapRestocker.cs` (1 línea), `Scripts/World/PhysicalTool.cs`, `Scripts/Core/BrushSpec.cs`, `Scripts/Learning/GrimoireTexts.cs`, `Tests/EditMode/BrushRulesTests.cs` |
| `Logs/tanda/plumas19/InkGaugeMath.cs` | `Assets/_Project/Scripts/World/InkGaugeMath.cs` (nuevo) |
| `Logs/tanda/plumas19/InkGaugeMathTests.cs` | `Assets/_Project/Tests/EditMode/InkGaugeMathTests.cs` (nuevo) |
| `Logs/tanda/plumas19/fbx/SM_Pluma_{Fina,Media,Gruesa,Cincel,Cartel}.fbx` | `Assets/_Project/Art/Models/WHA/Escritura/` (nuevos; `WhaModelImportRules` los deja legibles) |
| `Logs/tanda/plumas19/plumas19.py` | `Tools/Blender/WHA/plumas19.py` |
| `Docs/Referencias/WHA/render/plumas19/*.png` | ya están en su lugar (5 renders) |

## Pasos (PC2)

1. Tamara aprueba los renders, o pide cambios: se ajusta `TIERS` en `plumas19.py` y se vuelve a correr.
2. `node Logs/tanda/plumas19_apply.js`. Copia también los FBX y el script de Blender. Con `--sin-fbx`, solo el código.
3. `node Logs/tanda/plumas19_stage.js`, para la entrada del CHANGELOG.
4. Unity crea las `.meta` de los 5 FBX y de los 2 `.cs` nuevos. Commitearlas con lo demás.
5. Commit:
```
node Logs/tanda/plumas19_stage.js --stage-only
git add -- Assets/_Project/Editor/Map/ToolModels.cs Assets/_Project/Editor/Map/MapRestocker.cs Assets/_Project/Scripts/World/PhysicalTool.cs Assets/_Project/Scripts/Core/BrushSpec.cs Assets/_Project/Scripts/Learning/GrimoireTexts.cs Assets/_Project/Tests/EditMode/BrushRulesTests.cs Assets/_Project/Scripts/World/InkGaugeMath.cs Assets/_Project/Scripts/World/InkGaugeMath.cs.meta Assets/_Project/Tests/EditMode/InkGaugeMathTests.cs Assets/_Project/Tests/EditMode/InkGaugeMathTests.cs.meta Assets/_Project/Art/Models/WHA/Escritura/SM_Pluma_Fina.fbx Assets/_Project/Art/Models/WHA/Escritura/SM_Pluma_Fina.fbx.meta Assets/_Project/Art/Models/WHA/Escritura/SM_Pluma_Media.fbx Assets/_Project/Art/Models/WHA/Escritura/SM_Pluma_Media.fbx.meta Assets/_Project/Art/Models/WHA/Escritura/SM_Pluma_Gruesa.fbx Assets/_Project/Art/Models/WHA/Escritura/SM_Pluma_Gruesa.fbx.meta Assets/_Project/Art/Models/WHA/Escritura/SM_Pluma_Cincel.fbx Assets/_Project/Art/Models/WHA/Escritura/SM_Pluma_Cincel.fbx.meta Assets/_Project/Art/Models/WHA/Escritura/SM_Pluma_Cartel.fbx Assets/_Project/Art/Models/WHA/Escritura/SM_Pluma_Cartel.fbx.meta Tools/Blender/WHA/plumas19.py Docs/Referencias/WHA/render/plumas19
git commit -m "Plumas: lápiz, pinceles y brocha pasan a ser plumas de mojar, una por grosor, con tubito de tinta" -m "Pedido de Tamara. Cinco FBX nuevos (Tools/Blender/WHA/plumas19.py) con la misma punta, largo y collider que antes: mango torneado con latón, plumín chato con ranura y agujero, remate en gota de latón o virola con pluma de ave en las gruesas. Se distinguen por el plumín, la laca, el anillo y la pluma. La columna del tubito (InkIndicator) baja con la tinta (PhysicalTool.inkLevel, InkGaugeMath). Nombres de plumas en el catálogo, el grimorio y la tienda. InkGaugeMathTests. Hace falta regenerar el mapa." -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

## Para la PC1

1. Correr `MapBuilder.Build` y commitear lo que regenere: mallas `ToolPen`, `ToolPencil`, `ToolBrush`, `ToolFlatBrush`, `ToolBigBrush` y sus `*Ink`, plantillas del restocker y `Pradera.unity`.
2. **Tests EditMode:**
   - `InkGaugeMathTests` y `BrushRulesTests` en verde;
   - el harness de agarre (`HarnessGripMatrix`, `HarnessNearGrab`, `HarnessToolDrop`) tiene que seguir igual, porque collider y punta no cambian.
3. **A ojo, en PC y en Quest** (avisando antes a Tamara para entrar en Play):
   - **En la mano:** el trazo sale de la punta del plumín.
   - **En el cinturón:** que la pluma de ave de las gruesas no moleste.
   - **Tienda «PLUMAS»:** se distinguen las cinco.
   - **Tubito:** dibujar hasta gastar tinta. Tiene que bajar y volver a subir al recargar (R) con el color de la tinta cargada.

## Pendiente (no entra acá)

- Busqué «lápiz», «pincel» y «brocha» en los textos de `Scripts/`: los que ve el jugador eran solo el catálogo, el grimorio y la tienda, y ya cambiaron. Siguen en tooltips del inspector, comentarios y etiquetas del harness, que no se ven en el juego.
- `Docs/Arte/modelos_escritura.md` y `GAME_DESIGN.md` todavía no hablan de las plumas nuevas. Conviene sumarlos cuando Tamara apruebe los renders.
