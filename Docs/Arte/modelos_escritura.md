---
tags: [arte, modelos, wha]
---
# Modelos de escritura, accesorios, libros y W1-W5 (PC2, 2026-12-07)

Prioridades #4 (kit de escritura) y #9 (libros, cuadernos y lienzos) de [MODELOS_PRIORIDADES](../MODELOS_PRIORIDADES.md), más lo que
pidió Tamara al ver el kit («faltan el cinturón, los lentes, los sellos, los lienzos y cuadernos») y W1-W5 de [WHA_MODELOS](../WHA_MODELOS.md).
Todo aprobado por Tamara con renders, por familias.

- **Script:** [`Tools/Blender/WHA/escritura.py`](../../Tools/Blender/WHA/escritura.py), un solo archivo con utilidades propias. Lo corre
  Blender 5.3 sin interfaz:
  `blender -b -P Tools/Blender/WHA/escritura.py -- <raíz del repo> [--familia kit|accesorios|libros|todo|wha] [--sin-render]`.
  `--familia wha --antes <carpeta>` no exporta nada: solo hace los renders antes/después de W2-W5 a partir de FBX viejos.
- **FBX:** `Assets/_Project/Art/Models/WHA/Escritura/` (31 archivos). W1-W5 siguen en `Assets/_Project/Art/Models/WHA/` y salen de
  [`Tools/Blender/wha_props.py`](../../Tools/Blender/wha_props.py), que ahora acepta `--solo A,B` para reexportar solo esos archivos.
- **Renders:** `Docs/Referencias/WHA/render/escritura/`.
- **De dónde salen los «antes».** Los de los kits, accesorios y libros son réplicas, en Blender, de la malla que arma hoy el código
  constructor: `ToolModels.cs`, `MapBelt.cs`, `MapLab.Lenses`, `MapDetails.Stamps`, `MapStructures.Book` y `CanvasDesigns.Dress`.
  Los de W2-W5 son los FBX del último commit, del 2026-12-07, posteriores al rework. No se usó ninguna captura anterior al 2026-12-06.

## Convenciones de todos los FBX

- **Escala y ejes.** Están en metros. Se exportan con `axis_forward -Z`, `axis_up Y` y `bake_space_transform`. En Blender, Z es la Y de
  Unity y −Y es la +Z de Unity.
- **Estructura.** Raíz `SM_<Prop>`, con un material por parte, un color por material y el mismo color en el color de vértice «Col»,
  para StylizedLit. Hijos:
  - `SM_<Prop>_Tinta`: casco invertido del contorno, con material `WHA_Tinta` (0,118; 0,141; 0,2) y sin sombra.
  - `InkIndicator` (solo herramientas): la parte que `ToolModels` tiñe con el nivel de tinta.
- **Calcos sin contorno.** Las manchas, estrellas, pespuntes, agujeros, tachuelas y brillos son calcos dentro de la malla raíz. Quedan
  fuera del casco, para no tener borde negro.
- **Nombres de material.** Los materiales usan las palabras de `WhaProps.DetailFor`: Wood, Brass, Metal, Stone, Paper, Cloth, Leather.
  **Ninguno lleva «Glass»**, porque `WhaProps` lo tomaría por vidrio de linterna. Por eso la esfera de la varita pasó de `WHA_InkGlass`
  a `WHA_InkOrb`, y la luna del espejo de `WHA_MirrorGlass` a `WHA_MirrorPane`.
- **Sin metalicidad.** Nada es metálico: en URP sin sondas se ve gris.
- **Lectura por WhaProps.** `WhaProps.Load` toma el primer MeshFilter (`GetComponentInChildren`), que es la raíz, así que los hijos no
  molestan.

## Medidas, pivotes y tris

Las medidas están en espacio Unity y se verificaron reimportando cada FBX. «Tinta» es el casco del contorno.

### Kit de escritura (#4)

Las herramientas van a lo largo de Y con la punta en −Y. El origen es el mismo de `ToolModels`: el del PhysicalTool, no la punta.
Así colliders y `RaycastTool` no cambian.

| FBX | Tipo (ToolModels) | Y mín / máx (hoy) | Ancho X × Z | Tris (+ tinta + indicador) |
|---|---|---|---|---|
| SM_ToolPen_Coco | Easter egg: pluma de Coco (W1), no reemplaza a Pen | −0,100 / 0,102 (−0,100 / 0,102) | 0,020 × 0,048 | 1376 + 1376 + 200 |
| SM_ToolDipPen | **Pen** (pluma clásica de mojar, elegida) | −0,100 / 0,101 | 0,018 × 0,018 | 1192 + 1192 + 124 |
| SM_ToolPencil | Pencil | −0,118 / 0,106 (igual) | 0,016 | 716 + 716 + 20 |
| SM_ToolBrush | Brush | −0,140 / 0,132 (igual) | 0,018 | 820 + 820 + 110 |
| SM_ToolFlatBrush | FlatBrush | −0,146 / 0,162 (−0,144 / 0,162) | 0,040 × 0,018 | 818 + 722 + indicador |
| SM_ToolBigBrush | BigBrush | −0,148 / 0,196 (−0,145 / 0,196) | 0,084 × 0,028 | 1398 + 1206 + indicador |
| SM_ToolEraser | Eraser (punta +Y) | −0,041 / 0,043 (−0,04 / 0,044) | 0,040 | 388 + 388 |
| SM_ToolRag | Rag | −0,001 / 0,047 (0 / 0,05) | 0,124 × 0,099 | 1724 + 1724 |
| SM_InkwellPortable{Normal,Powerful,Resistant} | Tintero portátil | 0 / 0,097 · 0,100 · 0,113 (0 / 0,1) | Ø ≈ 0,072–0,078 | 618 · 394 · 762 (+ igual) |
| SM_InkwellFixed{Normal,Powerful,Resistant} | Tintero fijo | 0 / 0,262 con la pluma (0 / 0,2) | Ø 0,19 | 1812 + 1812 |

- **Pen:** Tamara eligió la pluma clásica de mojar (`SM_ToolDipPen`). La pluma de Coco (`SM_ToolPen_Coco`) queda como easter egg: tiene las mismas medidas y pivote que Pen, así que puede usar la misma lógica de herramienta, pero cómo se consigue es diseño/código de PC1.
- **plumas19 (2026-12-09):** los cinco grosores usan ahora `SM_Pluma_{Fina,Media,Gruesa,Cincel,Cartel}` (`Tools/Blender/WHA/plumas19.py`), con la misma punta (−0,100 / −0,118 / −0,140 / −0,144 / −0,145), largo y collider que `SM_ToolDipPen`, `SM_ToolPencil`, `SM_ToolBrush`, `SM_ToolFlatBrush` y `SM_ToolBigBrush`, que quedan de respaldo. El `InkIndicator` es la columna del tubito, con el pivote abajo: `PhysicalTool.inkLevel` la escala con `InkGaugeMath`. Renders en `Docs/Referencias/WHA/render/plumas19/`.
- **Livianos (2026-12-25):** `SM_Pluma_*_Reposo` (298 a 356 triángulos) es lo que se ve mientras nadie sostiene la pluma; `World/RestingModel` pone la completa al agarrarla. `SM_InkwellFixed*_Liviano` (370, antes 1812) reemplaza al tintero fijo. Los rehace `Tools/Blender/WHA/livianos.py`; si cambian `plumas19.py` o `escritura.py`, hay que volver a correrlo.
- **Ventana de tinta (`InkIndicator`):**
  - Pluma de Coco: las gemas.
  - Pluma clásica: el cuerpo, en y −0,03..0,02.
  - Lápiz: y −0,012..0,012.
  - Pinceles: la punta entintada.
- **Tinteros:**
  - Normal: redondo.
  - Poderoso: octogonal con oro.
  - Resistente: en forma de calabaza.
  - Los fijos llevan zócalo de piedra, fleje, olla esmaltada, boca de latón con tinta, tubo portaplumas y pluma de ganso.

### Accesorios (pedido de Tamara)

| FBX | Reemplaza a | Origen | Caja (Unity) | Tris (+ tinta) |
|---|---|---|---|---|
| SM_Belt | `MapBelt` | centro de la espiral, sobre la mesa | x ±0,16 · y −0,003..0,073 · z −0,154..0,148 | 2834 + 2442 |
| SM_LensStand | soporte de `LabLenses` | piso del soporte (LabLenses) | x ±0,082 · y 0..0,156 · z ±0,062 | 684 + 684 |
| SM_InkLenses | `LensesVisual` | el de `LensesVisual` (0; 0,15; 0 del soporte) | x ±0,081 · y 0..0,071 · z −0,017..0,002 | 1264 + 1152 |
| SM_StampBase | base + cara del sello | centro abajo; **radio 1 en X/Z** | x/z ±1,008 · y −0,0075..0,035 | 740 + 740 |
| SM_StampHandle | mango + pomo (tamaño fijo) | el mismo que la base | x/z ±0,03 · y 0,035..0,173 | 514 + 514 |

- **Cinturón:** misma espiral que `MapBelt`, 1,75 vueltas de 4,5 a 12 cm, con tira de 4,2 × 0,9 cm. Tiene:
  - tira curva con cantos redondeados y pespunte;
  - agujeros, hebilla con pasador y presilla;
  - dos bolsitas con tapa y botón;
  - tres cartuchos de tinta (Normal, Poderosa, Resistente) en presillas.
  - Supera los 2500 tris de las herramientas de mano, pero no se agarra: es un prop de mesa.
- **Lentes:** los vidrios están en (±0,042; 0,035; 0) y miran a ±Z, como hoy. Tienen aros, puente en arco, plaquetas, patillas
  plegadas y brillos.
- **Sello:**
  - La base es de madera con fleje de latón y una goma violeta con borde y anillo en relieve.
  - El mango es torneado, con virola, pomo dorado y gema.

### Libros, cuadernos y lienzos (#9)

| FBX | Para | Origen | Caja (Unity) | Tris (+ tinta) |
|---|---|---|---|---|
| SM_Book | `Book_<id>` (`MapStructures.Book`, `LibraryBooks`) | abajo al centro; lomo a −X | 0,24 × 0,065 × 0,32 (la cinta asoma 3 cm en +Z) | 940 + 776 |
| SM_BookOpen | libro abierto de los atriles | abajo, en el lomo | 0,48 × 0,046 × 0,32 | 1136 + 456 |
| SM_Notebook_{S,M,L} | `Dressing.Notebook` (0,18 × 0,24 · 0,24 × 0,32 · 0,36 × 0,48) | centro de la hoja; hoja hacia −Z, vestido detrás | hoja + 1,5 cm de tapa; z −0,006..0,016 | 1328 · 1688 · 2288 |
| SM_Notebook_Round | cuaderno redondo (Ø 0,18) | ídem | Ø 0,21 | 1300 |
| SM_CanvasStretcher_{Square,Rect}_{S,M,L} | hojas de `CanvasSpec` (0,35 / 0,55 / 1,0 y 0,3 × 0,4 / 0,5 × 0,7 / 1 × 1,4) | centro de la hoja; bastidor detrás (+Z) | hoja + 2 mm; z 0,001..0,025 | 496 – 1340 |

- **Libro cerrado:**
  - Está basado en el libro ilustrado WHA (W2): tapas que sobresalen, lomo curvo con nervios y hojas con líneas en el canto.
  - Lleva esquineros, placa con círculo y estrella de 8 puntas, y cinta de marcador.
  - La tapa (`WHA_BookCover`) es blanca y el lomo (`WHA_BookCoverSpine`) es gris al 70 %, para que el juego los tiña con el color de
    cada libro.
- **Cuadernos:**
  - Tapa de cuero, canto de hojas y espiral de alambre de anillos cerrados que pasan por la tapa.
  - En el dorso, pespunte, emblema de latón, elástico y esquineros del lado sin espiral.
  - La cinta de marcador asoma 3–4 cm por abajo.
- **Bastidores:**
  - Listones cortados a 45°, cuñas y tela que da vuelta por los cantos, con tachuelas.
  - Si un lado mide más de 0,6 m, lleva travesaño.
- **La hoja no está en el FBX.** La hoja de cuadernos y bastidores es el DrawingCanvas: los renders la agregan solo para mostrar el
  conjunto.

### W1-W5 (wha_props.py)

| FBX | Cambio | Tris (+ tinta) |
|---|---|---|
| WHA_CocoPen (W1) | Latón pintado `WHA_PaintedBrass` y plumín `WHA_NibSteelMetal`, sin metalicidad; color de vértice y contorno | 1376 + 1376 |
| WHA_SpellBook (W2) | Misma forma (es la base de SM_Book); color de vértice y contorno | 552 + igual |
| WHA_InkWand (W3) | Empuñadura de cuero con dos anillos dorados, acero `WHA_WandSteelMetal` sin metalicidad, esfera `WHA_InkOrb`; contorno. Pivote igual (agarre) | 700 + igual |
| WHA_MirrorFrame / WHA_MirrorStand (W4) | Luna `WHA_MirrorPane` celeste sin metalicidad, con dos brillos pintados; luna y fondo con grosor; virolas doradas en el pie. Pivote del marco en el eje, como antes | 1092 / 732 + igual |
| WHA_LanternPost (W5) | Poste octogonal que se afina, zócalo de dos escalones, abrazadera, capitel con techito y remate, brazo redondo con voluta. El gancho (0,48; 1,955) y el pie no cambian. `WHA_Iron` más claro y sin metalicidad | 638 + igual |

- **W8:** no se hizo; queda para cuando Tamara elija qué modelos.
- **Linterna y baldosas:** quedaron como estaban.

## Necesita en PC1 (código y Build)

Desde PC2 no se toca código, escenas, prefabs ni `.meta`. Todo esto queda para PC1:

1. **ToolModels y PropCatalog:** usar los FBX de `Escritura/` en lugar de las mallas armadas por código, en el mismo orden de tipos.
   **No cambiar los tipos de pluma o pincel**: los usan la tienda y el inventario.
   - El hijo `InkIndicator` reemplaza al que hoy crea `AddIndicator`. Hay que asignarle `InkIndicator.mat`.
   - Pen usa `SM_ToolDipPen` (decisión de Tamara). `SM_ToolPen_Coco` es un easter egg: cómo aparece (y si es otra entrada o una variante visual de Pen) se decide en PC1, sin cambiar los tipos de pluma.
2. **Colliders:** los de hoy siguen sirviendo, salvo dos casos:
   - Los lóbulos de la pluma de Coco llegan a 0,024 en Z, más que el radio de la cápsula (0,011). Conviene una cápsula de r 0,013 o
     dejarla como está, porque solo es visual.
   - La pluma del tintero fijo sube a 0,262, contra el alto de 0,2 de hoy. El collider puede quedar en 0,2.
3. **Contorno:** cada FBX trae su `_Tinta`.
   - Con material URP de cara frontal se ve como línea.
   - Si se pasan a StylizedLit (pase InkOutline), hay que apagar el renderer `_Tinta`.
   - En cualquier caso, `_Tinta` sin sombras (`ShadowCastingMode.Off`).
4. **Libros:** `WhaProps.Bake(..., tint)` hoy multiplica **todas** las partes por el tinte. Para SM_Book y SM_BookOpen hay que teñir
   solo `WHA_BookCover` (y `WHA_BookCoverSpine`) con `info.Color`. Las hojas, el latón y la cinta conservan su color. Collider de
   hoy: 0,3 × 0,12 × 0,38.
5. **Sellos:** instanciar `SM_StampBase` escalado (r, 1, r), con r = max(d/2; 0,04), y `SM_StampHandle` sin escalar encima. Mismo
   origen; collider centro 0,07, tamaño (2r; 0,16; 2r).
   - Nota: el contorno de la base escala con r (0,0012 × r/0,1). Si en XXL se ve grueso, hacer un casco aparte por tamaño.
6. **Cinturón:** en `MapBelt`, reemplazar la malla por `SM_Belt`, con el mismo origen. El BoxCollider sale de los bounds de la malla.
   Los tres cartuchos son solo visuales: muestran lo que el cinturón deja llevar.
7. **Lentes:** `SM_LensStand` en la raíz `LabLenses` y `SM_InkLenses` en `LensesVisual`. Mismos orígenes, así que `InkLenses` y el
   trigger quedan iguales.
8. **Cuadernos y lienzos:** en `CanvasDesigns.Dress`, elegir el FBX según el tamaño y la forma de `CanvasSpec`:
   `SM_Notebook_{S,M,L,Round}` para cuadernos y `SM_CanvasStretcher_*` para hojas con bastidor (hoy `Framed` está sin usar). Va como
   hijo de la hoja, en el origen.
9. **WhaProps:** si en algún momento se hornean la varita o el espejo, los nombres nuevos ya no tienen «Glass».
10. **Build:** hace falta `MapBuilder.Build()` en PC1 para colocar lo que está en el mapa (libros, sellos, cinturón, lentes y poste). El
    poste ya entra por `WhaProps.LanternPost`, así que alcanza con regenerar.

## Renders

En `Docs/Referencias/WHA/render/escritura/`:

| Familia | Renders |
|---|---|
| Kit | `plumas_pinceles_*`, `pinceles_puntas`, `plumas_puntas`, `tinteros_*`, `goma_trapo_*` |
| Accesorios | `cinturon_*`, `lentes_*`, `sellos_*` |
| Libros | `libros_*`, `cuadernos_*`, `lienzos_*` |
| W2-W5 | `w2_w3_libro_varita_antes_despues`, `w4_espejo_antes_despues`, `w5_poste_*` |
