---
tags: [arte, modelos, wha, muebles]
---
# Muebles y props de madera (PC2, 2026-12-07)

Prioridades #5 (atriles y caballetes), #6 (mesas, sillas, estantes), #7 (cajas y barriles) y #8 (tiendas y puestos) de
[MODELOS_PRIORIDADES](../MODELOS_PRIORIDADES.md). Tamara aprobó las cinco familias, cada una con renders antes/después.
**Nada de esto está en el juego todavía:** son FBX listos para usar. Para que el juego los use hace falta el código de la PC1 que se
lista al final.

- **Script:** [`Tools/Blender/WHA/muebles.py`](../../Tools/Blender/WHA/muebles.py). Es un solo archivo con utilidades propias (no
  importa `wha_props.py`). Lo corre Blender 5.3 sin interfaz:
  `blender -b -P Tools/Blender/WHA/muebles.py -- <raíz del repo> [--familia=atriles,mesas,estantes,cajas,tiendas] [--sin-render]`.
  Es determinista: las semillas salen del nombre del mueble. Blender a veces se cae en el render por un fallo del driver de video
  (`nvoglv64.dll`); hay que volver a correrlo.
- **FBX:** `Assets/_Project/Art/Models/WHA/Muebles/` (38 archivos).
- **Renders y medidas:** `Docs/Referencias/WHA/render/muebles/`. Hay un `medidas_<familia>.txt` por familia. Las medidas, los pivotes,
  los tris, las piezas, los colliders y los slots se releen del FBX después de exportar.
- **De dónde salen los «antes».** Son réplicas, en Blender, de lo que arma hoy cada constructor:
  - `CanvasDesigns.Easel` y `CanvasDesigns.DraftingTable`;
  - `TowerBuilder.Table`, `TowerBuilder.Chair` y `TowerBuilder.Shelf`;
  - `MovablesSetup.Prop`;
  - `MapLab.Shelf`;
  - `MapStructures.Chest`, `MapStructures.SupplyStall` y la canasta de `MapStructures.Archive`;
  - `MapRestocker.Frame`;
  - el cubo de 1 m de `Crate_N` en `Escena.unity`.

  Se renderizan con la veta y el contorno de tinta del juego actual. No se usó ninguna captura anterior al 2026-12-06.

## Convenciones de todos los FBX

- **Ejes y medidas.** La geometría se escribe en coordenadas locales de Unity, así que las medidas son las mismas que en el C#. Se
  exporta con `axis_forward -Z`, `axis_up Y` y `bake_space_transform`, en metros.
- **Jerarquía plana.** Todo cuelga directo de la raíz `SM_<Mueble>`, que es el pivot y es el mismo del constructor de hoy.
  - El exportador gira 90° los nietos: al reimportar, un casco hijo de una pieza salía acostado.
  - Por eso, un objeto que pertenece a una pieza (su casco `_Tinta`, un acento `ACC_` o el botón `BTN_`) va a la raíz y lleva la
    *user property* `pieza` con el nombre de su dueño.
  - Al exportar, el script reimporta cada FBX y comprueba que cada casco caiga sobre su pieza (desvío máximo: 3 mm).
- **Nombres:**
  - `P_<pieza>`: pieza separable (modo «Separar» de FÍSICAS F2), con el origen en el centro de su caja.
  - `<pieza>_Tinta`: casco invertido de contorno, con material `WHA_Ink` y sin sombra.
  - `F_<tabla>_<n>`: trozos prefracturados (modo «Partir»), con corte en zigzag y cara del corte en madera cruda. Se exportan
    visibles: hay que ocultarlos al importar.
  - `COL_<n>`: cajas de colisión con las mismas medidas que los `BoxCollider` de hoy. No se renderizan.
  - `SLOT_<n>`: vacíos de referencia (lienzo, botón, apoyo, farol, textos). Su eje Z es el «frente».
  - `ACC_<n>`: acentos de color (los de los atriles van en dos juegos, `ACC_Frente_*` y `ACC_Atras_*`).
- **Color:** atributo `Col` por esquina, en sRGB. El alfa es el id de detalle (`DetailClassifier.Encode`: madera 1, revoque 2, tela 4,
  metal 5, papel 6). Los nombres de material llevan Wood, Brass, Iron, Cloth o Paper. El latón no es metálico. El mimbre es
  `WHA_ClothWicker` y usa detalle de tela, así que se lee tejido.
- **Tris:** cuerpo y casco tienen la misma cantidad. En la tabla, «visibles» suma el cuerpo, el botón y un solo juego de acentos.

## Qué hay (y qué reemplaza)

| Familia | FBX | Reemplaza a | Pivot / frente | Tris (visibles) |
|---|---|---|---|---|
| Atriles | `SM_Atril_Taller_100x140`, `SM_Atril_Pradera_100x140`, `SM_Atril_Pradera_140x160`, `SM_Atril_Lab_100x100` | `CanvasDesigns.Easel` (atril de cada zona, con su acento) | Base; el lienzo va en `SLOT_Lienzo` y el botón en `SLOT_Boton` | 836–904 |
| Caballetes | `SM_Caballete_Torre_90x120`, `SM_Caballete_Gigante_300x220` | `MapTutorial.MakeEasel` y el atril gigante | Ídem | 808–824 |
| Mesas | `SM_Mesa_<ancho>x<fondo>`: 160x70, 200x70, 180x90, 130x80, 200x100, 150x80, 140x70, 160x60, 240x80, 140x50, 220x100 y 130x55 | `TowerBuilder.Table`; cada `medidas_mesas.txt` dice quién la usa | Base; cubierta a 0,82; cajón del lado −z | 744–832 |
| | `SM_Mesa_Movil_120x70` | `MovablesSetup.Table` | Base; cubierta a 0,795; collider 1,2 × 0,8 × 0,7 | 744 |
| | `SM_Silla`, `SM_Taburete`, `SM_Banco` | `TowerBuilder.Chair` / `MovablesSetup` | Base; respaldo hacia −z | 560 / 260 / 412 |
| | `SM_MesaDibujo` | `CanvasDesigns.DraftingTable` | Base; lienzo en `SLOT_Lienzo` | 480 |
| Estantes | `SM_Estante_4niveles`, `SM_Estante_3niveles` | `TowerBuilder.Shelf` | Base; frente −z; 55 y 39 libros sueltos `P_Libro_<estante>_<n>` | 1720 / 1372 |
| | `SM_Repisa_Lab` | `MapLab.Shelf` | Base; frascos en `SLOT_Frascos` y lentes en `SLOT_Lentes` | 484 |
| Cajas | `SM_Caja_40`, `SM_Caja_80` | `MovablesSetup` SmallBox / BigBox | Base | 536 / 632 |
| | `SM_Caja_Unidad` | `Crate_N` (cubo de 1 m escalado) y `TowerProps.Crate` | **Centro** | 632 |
| | `SM_Barril` | `MovablesSetup.Barrel` | Base; 12 duelas y 4 aros | 660 |
| | `SM_Baul_Grande`, `SM_Baul_Chico` | `MapStructures.Chest` | Base; cerradura del lado +z; `SLOT_Encima` | 608 |
| | `SM_Canasta` | La canasta-blanco del Archivo | Fondo; los cinco `COL_` son los `RotCol` del Archivo | 456 |
| Tiendas | `SM_Tienda_Plumas`, `SM_Tienda_Tintas`, `SM_Tienda_Runas` (2,8 m) y `SM_Tienda_Lienzos` (6,5 m), `SM_Tienda_Sellos` (6,4 m) | `MapRestocker.Frame` | El del puesto; frente −z; `SLOT_Farol`, `SLOT_Texto`, `SLOT_TextoCartel` | 1688 / ~2380 |
| | `SM_Puesto_Suministros` | Postes y toldo de `MapStructures.SupplyStall` | Piso (`min`); frente +z | 632 |

## Necesita en PC1 (código y Build; nada de esto se hizo acá)

1. **Cargador de FBX con varias piezas.** `WhaProps.Load` lee solo el primer `MeshFilter`, así que no sirve. Hace falta instanciar el
   FBX entero y luego:
   - re-emparentar cada objeto con la user property `pieza` a su dueño, conservando la posición (`worldPositionStays`), en un
     `AssetPostprocessor.OnPostprocessGameObjectWithUserProperties` o al instanciar;
   - convertir cada `COL_` en un `BoxCollider` en la raíz (mismo centro y tamaño) y borrar la malla;
   - ocultar los `F_`.
   Va con el `PropCatalog` que ya se pensó para A2.
2. **FÍSICAS F2.** Separar por objetos `P_` en vez de por islas (`FractureMath.Islands` suelda por posición: con piezas que se tocan,
   todo queda en una isla) y usar los `F_` para «Partir».
3. **Contorno.** Hay que elegir entre los cascos `_Tinta` y el pase `InkOutline` de `StylizedLit`. Si se usa el pase, apagar o borrar
   los `_Tinta` al importar para no dibujar el borde dos veces.
4. **Atriles: el lado del disparo.**
   - `CanvasEasel.SetReversed` tiene que prender `ACC_Frente_*` y apagar `ACC_Atras_*` (o al revés), al arrancar y en `WorldReset`.
     Los acentos que cambian de lado son el inserto del copete, la moldura de abajo y las ranuras de los montantes: solo se ven del lado
     hacia el que sale el hechizo.
   - El botón `BTN_Invertir` (un medallón con flechas) reemplaza al Quad del ícono. El `BoxCollider` de 0,26 × 0,26 × 0,1 queda igual,
     en `SLOT_Boton`.
5. **Caballetes del tutorial.** `MapTutorial.MakeEasel` necesita `CanvasEasel` y `EaselReverseButton` con `startReversed`, y volver al
   estado inicial con `WorldReset`. Lo pidió Tamara: todos los atriles llevan botón.
6. **Constructores que tienen que instanciar el FBX** en vez de armar cajas, con el mismo pivot y los mismos colliders:
   - `TowerBuilder.Table`, `TowerBuilder.Chair` y `TowerBuilder.Shelf`;
   - `MovablesSetup.Prop` (Table, Chair, Stool, Bench, Barrel, SmallBox y BigBox);
   - `CanvasDesigns.Easel` y `CanvasDesigns.DraftingTable`;
   - `MapLab.Shelf`, `MapStructures.Chest` y la canasta del Archivo;
   - `MapRestocker.Frame`: el farol, los textos y la mercadería siguen en código, en los `SLOT_`;
   - los postes y el toldo de `SupplyStall`.
   Para las mesas: `TABLE_SIZES` de `muebles.py` trae los 11 tamaños que usa el mapa; un tamaño nuevo se agrega ahí.
7. **Casos especiales:**
   - `MovablesSetup.Chair` usa un collider de 1,1 de alto y el modelo trae 1,0 (el de `TowerBuilder`). Hay que elegir uno.
   - Las `Crate_N` y sus clones escalan `SM_Caja_Unidad` de forma no uniforme; las tablas se estiran, pero se ven bien.
   - Los postes de `SupplyStall` llegan hasta el terreno; el modelo los baja 0,3 m bajo el piso. En una pendiente fuerte, escalarlos
     en Y.
   - Los postes de las tiendas hoy tienen `CapsuleCollider` de primitiva (r 0,05); acá son `COL_` caja de 0,1.
   - El estante curvo del Archivo (`ArcShelf`) no se modeló: es parte de la malla curva del Archivo.
   - El lomo por libro leído del Archivo puede usar los `SLOT_Estante_n` de los estantes.
8. **Verificar en Unity** (no se pudo acá):
   - Hay que importar con `WhaModelImportRules`, comprobar que cada mueble queda en el lugar del viejo, con su collider, y que los
     cascos y acentos caen sobre su pieza.
   - Después, `HarnessPlaySmoke` (por ejemplo `LabV5Tests` y los chequeos de `Bookshelf`, `Chest_Library_A` y `Crate_Library_A`) y
     capturas.
   - Hay que medir el costo en Quest de las tiendas y de la biblioteca alta (ver «Quest» abajo).

## Quest: qué pesa y cómo cargarlo

Revisión del 2026-12-07. Los tris no son el problema: el mueble más pesado, la tienda grande, tiene 2312 de cuerpo (antes 2944), y el mapa
entero de muebles queda muy lejos del presupuesto de la Quest. **El riesgo son las llamadas de dibujo.** Cada `P_` es un objeto con
su casco y con hasta cinco materiales: la biblioteca alta tiene 68 piezas (55 libros) y una tienda, 11–13.

Lo que ya se recortó en el script:
- **Toldos:** la caída va en 3 tramos y el festón, en 5 puntos. El toldo de 6,5 m baja de 1216 tris a 704. Las tiendas chicas quedan en 1616, la biblioteca alta en 1684, la baja en 1336, la repisa
  en 412 y el puesto de suministros en 632.
- **Tiendas:** cajoncitos de 0,42 en vez de 0,32 (menos tiradores).
- **Estantes:** laterales sin bisel, tanto en las bibliotecas como en la repisa del laboratorio.

Lo que tiene que hacer el cargador de PC1 (punto 1):
- **Mientras el mueble está entero**, todas sus `P_` van fundidas en **una sola malla con un solo material** `StylizedLit`. El color va
  en el vértice, así que no hacen falta los materiales por parte: alcanza con hornearlas como hace `WhaProps` con el `LowPolyMesh`.
  Solo al romperse (F2) se cambia por las piezas sueltas. Así una biblioteca es 1 objeto, no 136.
- **Contorno:** usar el pase `InkOutline` y descartar los `_Tinta`, que duplican los tris. Si se dejan los cascos, fundirlos también
  en una malla.
- **Estáticos:** los muebles que no se mueven (tiendas, estantes, mesas de la torre) van `isStatic`, para que Unity los agrupe.

## modelos31: props sueltos, carteles y rocas (2026-12-25)

Lo que seguía siendo cajas y conos por código. Script: `Tools/Blender/WHA/props31.py` (usa las piezas y la paleta de `muebles.py`):
`blender -b -P Tools/Blender/WHA/props31.py -- <raíz del repo> [--solo=SM_Vela,...]`. Láminas antes/después: `Docs/Capturas/modelos31/`,
con `props31_laminas.py` (Cycles por CPU). Mismo pivot, medidas y colliders que antes; si falta un FBX, el código usa la malla de antes.

| FBX | Quién lo usa | Tris antes → después |
|---|---|---|
| `SM_Mesa_120x50` (`muebles.py --familia=mesas --solo=SM_Mesa_120x50`) | `MapLab` LabToolTable | 120 → 744 |
| `SM_Libro_Movil`, `SM_Maceta`, `SM_Vela` | `MovablesSetup.Prop` | 24 → 116, 42 → 180, 36 → 232 |
| `SM_Pesa` (pivot al centro) | `MapContraptions.Weight` | 12 → 214 |
| `SM_Atril_Libro` (kit) | `CanvasDesigns.BookStand` | 60 → 280 (con papel 312) |
| `SM_Portaplumas` | `PenRests` | 108 → 164; en mesa 60 → 76 |
| `SM_Cartel`, `SM_Cartel_Tienda` | `CanvasDesigns.Sign`, `MapRestocker.Note` | 24 → 146, 12 → 76 |
| `SM_Flecha` (kit) | `MapSignposts` | 104 → 364 (4 flechas) |
| `SM_Sello` (base de radio 1 y mango) | `MapDetails.Stamps` | 1254 → 386 |
| `SM_Penasco_A..D` (caja unidad) | `MapStructures.Crag` | 322 → 799 el conjunto |
| `SM_Cueva_Monte` (solo lo de afuera) | `MapStructures.Cave` | 2767 → 3649 con el interior |

- **Kit:** el FBX trae piezas sueltas y el código las coloca y estira; no poner el modelo entero en la escena.
- **Rocas:** bloques convexos con caras planas y bisel, porque `MeshSmoothing` pesa las normales por área: así se ven talladas. Se quitan
  los triángulos que no se ven desde afuera. La cueva baja 3 m bajo su piso; si el terreno cambia y no alcanza, el Build avisa.
- **Se dejaron como estaban** (ya tienen el estilo): `Rock_*`, el círculo de piedras, `SM_Book`, los carteles con marco del tutorial, los
  caballetes y el interior de la cueva.
