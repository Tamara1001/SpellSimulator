---
tags: [doc, arte, modelos, plan]
---
# Modelos: qué mejorar primero (relevamiento 2026-12-07, PC2)

Pedido de Tamara: revisar muchos modelos y ordenar cuáles mejorar primero según urgencia e impacto, para arrancar a
mejorarlos. Se miraron las capturas de `Docs/Capturas/` (`arte_a1c_*`, `torre_v2_*`, `piso1_*`, `atril_*`, `restocker`, `lab_*`,
`mapa_bazar_sur`), los constructores de `Editor/Map/` y los FBX de `Tools/Blender/wha_props.py`.

> **Ojo con las capturas viejas.** El rework visual es del 2026-12-06 (luz taller y a1b desde `da9fab4`, 13:27; contorno
> a1c desde `d899ec5`). Solo valen las capturas commiteadas desde entonces (`arte_a1b_*`, `arte_a1c_*`, `arte_a2_*`,
> `mapa_bazar_sur`, `mapa_zona_vieja_despues*`, `fisicas_*`, `ki165_*`; la fecha se ve con `git log -1 --format=%ad -- <archivo>`).
> `piso1_mesa`, `atril_nuevo`, `restocker`, `torre_v2_*`, `v3_*` y `w1/w2/w3_*` son anteriores: sirven para ubicar el
> objeto, no para juzgar cómo se ve hoy. Para el «antes» de un render, usá una captura nueva o lo que genera hoy el constructor.

**Cómo se ordenó:** impacto = cuánto se ve (de lejos, de cerca, en la mano en VR) × cuántas veces aparece × qué tan lejos está
del look elegido («taller», ver [ARTE_REWORK_PLAN](ARTE_REWORK_PLAN.md) y `Referencias/WHA/render/estilo/elegido_*.png`). Se
priorizan las mejoras que no cambian jugabilidad (pivots, alturas y colliders iguales; tipos de plumas y pinceles intactos).

> Recordatorio: ~95 % de lo que se ve se genera en C# (`LowPolyMesh`). Para cada cosa se indica si conviene **Blender → FBX**
> (lo puede hacer la PC2 sin tocar el mapa) o **código del constructor** (después necesita `MapBuilder.Build()` en la PC1).

## Prioridad 1: lo que más se ve y peor está

| # | Qué | Dónde está | Problema que se ve | Propuesta | Vía |
|---|---|---|---|---|---|
| 1 | **Bordes del mapa (montañas)** | terreno del valle (`ValleyShape`, `MapBuilder`) | Aparecen en todas las vistas de afuera como paredes lisas color arena, enormes y sin forma ni detalle (`arte_a1c_plaza`, `arte_a1c_exterior_lejos`) | Tres capas de silueta: crestas recortadas con picos y nieve; laderas con estratos de roca y franjas de pinos al pie; cordón lejano azulado por la niebla. Color por altura y pendiente, sin texturas nuevas. | Código (terreno) + crestas lejanas en Blender |
| 2 | **Escalera/rampa de la torre** | `TowerBuilder.RampMesh` | Una cinta lisa sin escalones ni baranda que cruza todos los pisos (`arte_a1b_escalera_cerca`, `arte_a1c_torre_pb`) | Escalones de piedra en espiral (adoquín, ya pedido en A1), canto de madera, baranda torneada y ménsulas contra la pared. La rampa invisible de colisión queda igual. | Código (`TowerBuilder`) |
| 3 | **Interior de la torre**: paredes, piso y techo | `TowerBuilder` (`WallMesh`, `FloorMesh`, `BeamsMesh`) | Paredes como un damero de revoque gris; piso del P1 en «rayos de sol» desde el centro (`piso1_mesa`); techos lisos | Zócalo de piedra + revoque crema con manchas + vigas oscuras (trim); piso de tablas paralelas (feedback A1 pendiente); marcos de ventana con alféizar | Código + texturas de detalle que ya existen |
| 4 | **Kit de escritura en la mano**: plumas, pinceles, tinteros, lápiz, goma, trapo | `ToolModels.cs` | Lo que más se ve en VR, y hoy son primitivas chicas (`v3_p1_mesa`). La pluma de Coco está modelada pero no se usa | Fase A3: pluma de Coco y plumín clásico; pinceles fino/plano/grande con laca por tamaño; tinteros de vidrio con líquido interior. **Mismos tipos, mismo pivot (punta).** | Blender → FBX (PC2) + `PropCatalog` |
| 5 | **Atriles y caballetes** (~30 en el mapa) | `CanvasDesigns.Easel`, `MapTutorial.MakeEasel`, pedestales | Una tabla sobre palos; los pedestales son bloques lisos (`atril_nuevo`, `piso1_mesa`) | 3 atriles y 2 caballetes con tallado simple y latón, uno por zona con su acento de color (decidido en ARTE §7). Misma altura y mismo slot del lienzo. | Blender → FBX + catálogo |

## Prioridad 2: mucho volumen, mejora clara

| # | Qué | Dónde está | Problema | Propuesta | Vía |
|---|---|---|---|---|---|
| 6 | **Muebles**: mesas, sillas, estantes con libros | `TowerBuilder.Table/Chair/Shelf`, `MapStructures`, `MapLab.Shelf` | Cajas con patas, iguales en todo el mapa; los libros son ladrillos de color | Kit modular (A4) con piezas `P_` para que se rompan (FISICAS F2): mesa de tablones con cajón, silla de travesaños, taburete, estante con libros sueltos que caen | Blender → FBX, junto con FISICAS F2 |
| 7 | **Cajas y barriles** | `TowerProps.Crate`, `MapStructures.Chest` | Cubos lisos | Cajón de tablas con esquineros, barril de duelas con aros (se abre en duelas al romperse) | Blender → FBX (A4) |
| 8 | **Tiendas y puestos** | `MapRestocker` (mueble de la tienda, puestos de tinta, sellos y runas), `SupplyStall`, bazar | El mueble del restock es un ropero marrón liso con texto encima (`restocker`); los puestos, tablas con toldo plano | Mueble de boticario con molduras, cajoncitos y frascos; puestos con toldo de tela con caída y mostrador con mercadería (rollos, frascos, sellos) | Código (`MapRestocker`) + piezas en Blender |
| 9 | **Cuadernos, libros y lienzos** | `StandBook`, `Book`, `LibraryBooks`, lienzos/libretas | Bloques con tapa de un color | Tapas con lomo redondeado y esquineros (como `WHA_SpellBook`), libreta con espiral o cordón; lienzo con bastidor visible | Blender (reutiliza el libro WHA) |
| 10 | **Exterior de la torre** | `TowerBuilder` (muro, almenas, techo) | Cilindro liso a franjas; buena silueta pero superficie plana | Piedra en hiladas con zócalo, ménsulas bajo las almenas, ventanas con dintel. El techo de tejas de Lucio queda | Código + trim sheet (A5) |

## Prioridad 3: después

| # | Qué | Nota |
|---|---|---|
| 11 | Árboles | Ya hay 3 especies (`TreeBuilder`, opción A). Faltan variedad de copas y vaivén; el pack CC0 quedó para después. Tienen que seguir ardiendo por partes. |
| 12 | Cabañas, atalaya, círculo de piedras, rocas sueltas (`RockBlock`) | Las rocas son cajas grises (`arte_a1c_exterior_lejos`, a la derecha): conviene hacerlas junto con las montañas (#1). |
| 13 | Portales: materiales de los aros | Pedido anotado en ARTE §5.E (esmalte por aro, latón, piedra del pie). Sin cambiar radios ni colliders. |
| 14 | Paneles del laboratorio | Funcionan bien y se leen; mejorar los marcos y patas solo después de lo demás. |
| 15 | Pasto, flores, plantas | Matas sueltas finitas: más densidad y degradé en A6. |

## Modelos WHA (homenaje a Witch Hat Atelier)

| # | Qué | Estado | Qué falta |
|---|---|---|---|
| W1 | Pluma de Coco (`WHA_CocoPen`) | Modelada, sin usar | Pasarla a material «latón pintado» + contorno y entregarla como modelo de la pluma (con el #4, **sin cambiar el tipo**) |
| W2 | Libro ilustrado (`WHA_SpellBook`) | Modelado, sin usar | Base del kit de libros y cuadernos (#9); variante abierta para atriles |
| W3 | Varita de tinta (`WHA_InkWand`) | Modelada, sin usar | Easter egg en una casa existente (lo coloca la PC1) |
| W4 | Espejo de pie (`WHA_MirrorFrame/Stand`) | Reflejo real hecho (`WhaMirror` + `PlanarMirror`), en el constructor de la torre (planta baja, junto a la puerta; necesita Build) | Medir el costo en Quest (KI-181). [WHA_MODELOS §2b](WHA_MODELOS.md#2b-espejo-de-pie-con-reflejo-w4-ki-181) |
| W5 | Poste de la linterna (`WHA_LanternPost`) | Modelado, sin usar | Reemplazar los faroles de pie del mapa (la linterna ya está) |
| W6 | Brushbuddy | Tercera vuelta aprobada en renders | Código del collider + Build en PC1 (WHA_MODELOS §2) |
| W7 | Windowway viejo (`WHA_Windowway*`) | Descartado | Borrar los FBX cuando Tamara confirme (KI-162) |
| W8 | **Nuevos para elegir**: estante de tintas mágicas, perchero de sombreros, pluma de agua de Qifrey en vitrina (y la lista larga de WHA_MODELOS §1) | Propuestos | Tamara elige 2-3; se modelan solo con su sí |

## WHA hechos: estado real
- **Ya en el juego** (fase A2, por `Editor/Map/WhaProps`): linterna de Coco (torre, laboratorio, Archivo, atriles, tutorial) y
  baldosas WHA en el camino Nexo → laboratorio. La tabla de [WHA_MODELOS](WHA_MODELOS.md) decía «No»; se corrigió.
- **Falta integrar:** pluma de Coco (entra con el #4), libro (con el #9), varita (easter egg), espejo y poste de la linterna.
- **Brushbuddy:** tercera vuelta aprobada en renders; falta el código del collider y el Build (ver WHA_MODELOS §2).

## Orden propuesto para arrancar
1. **#4 kit de escritura y #5 atriles en Blender** (PC2, no toca el mapa). Por cada uno: renders para que Tamara elija; después la PC1 los enchufa por `PropCatalog`.
2. **#1 montañas y #2 escalera** (impacto más grande en pantalla; tocan constructores y terreno, así que se hacen en la PC1 o en una rama, con `MapBuilder.Build()`).
3. **#3 interior de la torre**, aprovechando la escalera.
4. **#6-#7 muebles, cajas y barriles** cuando FISICAS F2 tenga lista la rotura por piezas.
5. **#8 tiendas** y lo demás.
