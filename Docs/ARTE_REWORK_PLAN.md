---
tags: [plan, arte, blender, shaders]
---
# Plan: rework de arte (modelos, texturas, shaders, luz)

> **APROBADO por Tamara (2026-12-06).** Regla: **no romper jugabilidad** (se puede cambiar el modelo de plumas/pinceles, nunca sus tipos: la tienda de restock y el inventario dependen de ellos). Objetivo: pasar de «low-poly de colores planos» a un look de *atelier ilustrado*
> (Witch Hat Atelier: tinta, papel, madera pintada, luz cálida) **sin subir el costo en Quest 3**, y con arte que aguante
> destrucción (FISICAS F1–F3) y terreno que cambia.

## 1. Diagnóstico (2026-12-06)

| Hallazgo | Consecuencia |
|---|---|
| **~95 % de la geometría del juego se genera en C#** (`Editor/Map/LowPolyMesh.cs`: normales planas, un color por triángulo, casi sin UV) → `Art/Generated/*.asset` (mesas, sillas, estantes, barriles, atriles, caballetes, torre, cabañas, pinos, rocas). | El «mejorar los modelos de Blender» en realidad es **decidir qué sale del generador y pasa a Blender**, y darle material al resto sin UV. |
| Blender (`Tools/Blender/wha_props.py`) tiene 13 FBX WHA (pluma de Coco, linterna, poste, baldosas, varita, libro, Windowway, espejo, Brushbuddy). **En el juego solo se usa Brushbuddy.** | Ya hay buenas formas (la pluma está bien), pero no llegaron al mapa. |
| Los FBX de Blender usan PBR liso (oro metal=1, sombreado suave). El mundo usa `StylizedLit` (bandas cel, rim). | Mezclados, chocan: el oro metálico sin reflejos se ve gris/negro en URP. |
| Texturas: solo suelo (pasto/arena/tierra/piedra + splat pintado), roca, cielo y espuma. Madera, revoque, tela, papel, metal: **color plano**. | La torre por dentro es una caja gris (ver `Docs/Capturas/piso2_estaciones.png`); las mesas parecen cartón. |
| Luz: direccional en tiempo real + ambiente plano; sin AO, sin probes, sin bake. Interior sin luz propia. | Todo tiene el mismo valor; sin profundidad ni «calidez de taller». |
| Ya existe: `Outline.shader`, `InkDecal`, `GroundMark`, `BurntGround.hlsl`, `MeshCut`/`Breakable` (corte esférico), `DebrisPool`, `MaterialProfile`. | Hay base para tinta, marcas y quemado: se aprovecha, no se reescribe. |

## 2. Dirección de arte propuesta: «atelier ilustrado»

1. **Formas low-poly, superficies pintadas.** No subimos mucho los polígonos; subimos la información de la superficie con
   texturas chicas en escala de grises (vetas de madera, trama de piedra, fibra de papel) que tiñe el color de la paleta.
2. **Línea de tinta** como firma WHA: contorno (casco invertido) en props cercanos y de mano; en lo lejano, nada (la niebla hace el resto).
3. **Paleta cálida con un acento por zona** (ya está en `UI_ESTETICA.md`): crema/madera/latón + teja, azul, salvia, violeta.
4. **Luz de taller**: sombras teñidas violeta (ya existe `_ShadowTint`), AO en vértices, cielo/suelo como ambiente, ventanas que «tiran» luz.
5. **Todo en espacio de mundo** donde se pueda (triplanar): así un corte, un cráter o un bloque que se regenera **no muestra costuras de UV**.
   Esta es la decisión clave para destrucción y terreno cambiante.

## 3. Sistema técnico

### 3.1 Texturas (baratas, compartidas)
| Asset | Tamaño | Uso |
|---|---|---|
| `tex_palette_atlas` | 256×256, 32 casillas con degradé | Props de Blender: UV de cada cara a una casilla → **un material para casi todos los props** (SRP Batcher / batching). |
| 6 detalles en grises tileables: **madera, tablón, piedra, revoque, tela, papel** (+ metal martillado opcional) | 512×512, empacados 2 por textura (R/G) | Triplanar en `StylizedLit`, tiñen el color del vértice. Sirven para mallas generadas **sin UV** y para caras nuevas de cortes. |
| `tex_trim_tower` | 512×1024 | Trim sheet: zócalo de piedra, viga, marco de ventana, moldura. Para torre y cabañas. |
| `tex_wood_interior` | 256 | Cara interna de las piezas rotas (madera cruda, fibras). |
| Normales | — | Solo piedra (ya existe). En Quest, nada de normal maps extra. |

Formato: ASTC 6×6 en Quest, mipmaps sí. Total estimado < 8 MB de VRAM.
**Quién las hace (decidido):** Claude. Mezcla de dos fuentes, todo en `Assets/_Project/Art/Textures/Detail/`:
- Fotos CC0 de Poly Haven (`Tools/Art/source/polyhaven`, ver su `LICENSE.md`) estilizadas con `Tools/Art/stylize_photo_textures.py`: tablones, ladrillo (stone), revoque, lino (cloth), madera rota (rawwood).
- Procedurales con `Tools/Art/gen_detail_textures.py`: veta fina (wood), piedra irregular (cobble), papel, metal martillado y la `tex_palette_atlas`.
- Importar como **lineales (sRGB apagado)**, con mipmaps; ajustar en A1.
- **Texturas del equipo (Lucio) mandan donde existan:** suelo (`Ground/tex_grass_02`, `tex_earth01/02`, `tex_ground_splat_02`), rocas y techo de la torre (`Tower/tex_roof_tiles_01` + normal, modo `_UV_TEX` de `StylizedLit`, material `StylizedRoof`). A1 no las reemplaza: suma el detalle en grises solo a madera, revoque, piedra de muros, tela, papel y metal, y ajusta luz/paleta para que combinen.

### 3.2 Shader `StylizedLit` (extender, no reemplazar)
Keywords nuevas, todas desactivables por material:
- `_DETAIL_TRIPLANAR`: textura de detalle por id de material (canal del vértice) con intensidad y escala.
- **AO por vértice** (canal alfa del color) + **ambiente hemisférico** (color cielo arriba / suelo abajo).
- **Contrato con FISICAS F1** (ya implementado por F1 en `StylizedLit`): `_BurnOrigin`, `_BurnParams` (avance, distancia, ruido), `_CharColor`,
  por `MaterialPropertyBlock` desde `ElementReactive`. Este plan **no cambia esos nombres**; solo suma `_Wet` si F1 no lo agregó.
- `_WIND_SWAY`: vaivén en vértices para pinos, pasto, toldos, banderines (peso en el color del vértice).
- Variante Quest: sin `_SHADOWS_SOFT`, detalle a 1 muestra (no triplanar completo: proyección dominante).

### 3.3 Mallas generadas (`LowPolyMesh`)
- Escribir **id de material** (para el detalle) y **AO aproximado** en el color del vértice (oclusión por altura y por caras vecinas, barato en el build).
- Biselado mínimo en cajas grandes (1 segmento) para que el rim y el contorno «agarren» los bordes.
- Nada cambia en la API: los constructores (`MapStructures`, `TowerBuilder`…) siguen igual.

### 3.4 Luz y postproceso
- **PC:** Volume con tonemapping neutral, LUT cálida, bloom suave (solo emisivos: linternas, sellos, portales), viñeta leve.
- **Quest:** solo LUT/curvas (sin bloom: los emisivos se resuelven con halos falsos `vfx_glow_soft`, como ya hace el juego).
- **Light probes** colocadas por `MapBuilder` (grilla gruesa + interior de torre) para que los props dinámicos y los escombros no queden negros/planos.
- **Torre interior:** haces de ventana falsos (quads aditivos con degradé), 2–3 luces puntuales cálidas como máximo por piso, alfombras y muros con revoque.
- Sin lightmaps: el mapa se regenera y se destruye; un bake se rompería. (Si un día hay zonas 100 % fijas, se evalúa APV.)

### 3.5 Contorno de tinta
- Casco invertido (`Outline.shader`) exportado desde Blender como submalla, solo en: herramientas de mano, muebles, Brushbuddy, libros, linternas.
- Grosor en espacio de pantalla con tope (que no engorde de cerca en VR). Sin detección de bordes en pantalla en Quest.

## 4. Pipeline Blender → Unity

- **Scripts reproducibles** (como hoy), partidos por familia: `Tools/Blender/WHA/common.py` (paleta, UV a casilla, bisel, normales ponderadas, contorno, export),
  `writing.py`, `furniture.py`, `lights.py`, `structures.py`, `nature.py`. Cada uno exporta FBX + render de revisión a `Docs/Referencias/WHA/render/`.
- **Convención de nombres** dentro del FBX:
  `SM_<Prop>` raíz · `P_<parte>` piezas separables · `F_<parte>_<n>` trozos pre-fracturados · `COL_<n>` colliders (cajas/cápsulas) · `OL_` contorno · `LOD1` si hace falta.
- **Importador** (`Editor/Art/WhaModelPostprocessor.cs`): escala, normales, materiales remapeados a `StylizedLit` compartidos, colliders desde `COL_`, malla legible (para `Breakable.Cut`), y genera un prefab con los componentes de F2.
- **`PropCatalog`** (ScriptableObject id → prefab): `MapBuilder` coloca el prefab si existe, si no usa la malla generada. **Migración de a un prop, sin romper el mapa.**

### Presupuestos (Quest 3)
| Tipo | Triángulos | Materiales |
|---|---|---|
| Herramienta de mano (pluma, pincel, tintero) | 1.000–2.500 | 1 + contorno |
| Mueble | 300–900 | 1 (+ interior de rotura) |
| Trozo pre-fracturado | ≤ 150 | igual que el mueble |
| Estructura (cabaña, puesto) | 2.000–5.000 | 1–2 (atlas + trim) |
| Escena completa | < 400k tris, < 180 draw calls | — |

## 5. Reworks propuestos (por prioridad)

### A. Kit de escritura (lo que el jugador tiene en la mano: lo más visto en VR)
- **Pluma de Coco** (ya modelada) → al juego como herramienta principal; corregir materiales (latón pintado, no metal PBR).
- **Plumín de inmersión** clásico: mango de madera torneada, virola de latón, plumín con ranura; variante con **pluma de ave** (barbas en 2–3 tiras).
- **Pinceles** (fino, plano, grande): mango con laca de color por tamaño, virola, pelo con forma y punta manchada de tinta (vértice color).
- **Tinteros**: vidrio facetado con **líquido interior** (malla aparte con nivel que baja con `InkwellPortable*`), tapa de corcho/latón; los 4 tipos con silueta distinta.
- Goma, trapo (tela con pliegues), lápiz hexagonal, **portaplumas/estuche** para el cinturón (`Belt`).
- Reemplaza `ToolModels.cs` (`ToolPen`, `ToolBrush`, …) vía `PropCatalog`.

### B. Muebles típicos destructibles (alimenta FISICAS F2)
Kit modular: patas, tablas, travesaños, herrajes; cada mueble se arma de **piezas `P_`** (modo *Separar* gratis) y tiene **trozos `F_`** en la tabla principal (modo *Partir*).
- Mesa de trabajo (tablones con clavos, cajón), mesa de dibujo inclinada, mesa de lectura.
- Silla con respaldo de travesaños, taburete de 3 patas, banco.
- Estante/biblioteca (con libros como instancias aparte que caen al romperse).
- Barril (duelas `P_` + aros de hierro: al romperse se abre en duelas), cajón de madera, canasta.
- **Atril** y **caballete** (hay ~30 en el mapa): versión WHA con tallado simple y latón; mantienen el pivote y la altura actual para no mover lógica.
- Cada uno: material madera (detalle vetas), cara interna «madera cruda», vértice con peso de quemado por pieza (que arda por partes).

### C. Luces y detalles de taller
Linterna de Coco + poste (ya modelados) reemplazan `Tutorial_Lamp`/faroles de pie; velas con chorreado; frascos (`Lab_Jars`) con líquido de color; alfombras con borde; papeles sueltos con tinta.

### D. Torre (`TowerBuilder`)
Se mantiene la geometría generada; se cambia la **superficie**: zócalo de piedra + revoque crema con manchas, piso de tablones (detalle tablón), vigas oscuras con trim,
marcos de ventana con vidrio de color, rampa con baranda torneada. Luz interior (3.4). Es el **mayor cambio visible con el menor modelado**.

### E. Estructuras exteriores
Cabañas *timber-frame* (vigas + revoque + techo de tejas por filas), puesto con toldo que se mece, círculo de piedras con musgo (pintura en vértices), atalaya, portales (Windowway ya existe).
**Pedido de Tamara (2026-12-06) — portales Windowway:** la forma ya está (`MapStructures.BuildPortal`: solo el círculo, sin marco;
3 aros que giran, cada uno de un color —azul, terracota, salvia— más un aro fijo exterior con la aguja dorada, y un pie bajo con dos
escalones adelante y atrás). Falta darles **texturas y materiales**: los aros hoy son color de vértice sobre `StylizedLit` (`lit`); los
símbolos usan `Materials/PortalGlyph.mat` (dorado) y el disco `SpellSimulator/PortalSurface`. Ideas: esmalte o madera pintada con
detalle por aro, latón para el aro fijo y la aguja, piedra del pie con la textura de piedra del resto. No cambiar radios ni bandas
(`PortalDialMath` y `PortalRing` dependen de ellos) ni sacar el `MeshCollider` de cada aro (es lo que se agarra para girarlo).
Paredes `Breakable`: la textura en espacio de mundo hace que el hueco del `MeshCut` se vea bien sin trabajo extra; se le agrega un borde de grietas con `InkDecal`.

### F. Terreno cambiante y naturaleza (alimenta FISICAS F3)
- Bloques de ~1 m: tapa con el shader de suelo actual (mundo → sin costuras entre bloques), **laterales con «corte de tierra»** (estratos: pasto con raíces, tierra, piedra) por triplanar, capa indestructible de roca.
- Cráter: decal de tierra removida + escombros del `DebrisPool` con el mismo material.
- Barro (agua + tierra): `_Wet` alto + tinte marrón en el splat; pasto quemado: ya existe `BurntGround`.
- Pinos: 2–3 modelos con copa en pisos irregulares, tronco con detalle, vaivén; pasto en matas con degradé de raíz a punta (instanciado).

## 6. Fases (tracker)

Una fase por sesión. Cada fase cierra con **capturas antes/después desde 4 cámaras fijas** (plaza, torre piso 1, torre piso 2, lago) con `HarnessCapture`,
compilación limpia, tests EditMode, `HarnessPlaySmoke` y FPS en Quest si toca shader o luz.

- [x] **A0 — Lámina de estilo y contrato**: texturas de detalle + paleta; rincón de taller en Blender (`Tools/Blender/WHA/style_test.py`) en 4 variantes (actual / texturas / +tinta / +luz de taller) y 3 tomas (rincón, mano, roto) → `Docs/Referencias/WHA/render/estilo/grid_*.png`. **Elegida: v3 «taller»** (texturas + tinta + luz cálida con sombras violetas) → `estilo/elegido_*.png` es la referencia visual de A1–A6.
- [ ] **A1 — Shader y luz** · *1/2 hecho (2026-12-06): detalle triplanar por id en el alfa del vértice (`DetailClassifier`, en lugar de AO por vértice; el AO irá por SSAO solo en PC). Luz «taller» en código sin regenerar. Feedback de Tamara pendiente (piso tradicional, escalera de piedra, texturas más grandes, contorno): ver [ARTE_HANDOFF.md](ARTE_HANDOFF.md) y specs en `Docs/Arte/`.* (máximo impacto, cero modelos nuevos): triplanar + AO de vértice + ambiente hemisférico en `StylizedLit`; ids/AO en `LowPolyMesh`; Volume PC/Quest; light probes; luz interior de la torre.
- [x] **A2 — Pipeline**: partir `wha_props.py`, importador, `PropCatalog`, contorno. Prueba: linterna de Coco reemplaza a los faroles en todo el mapa. · *Hecho 2026-12-06: `WhaModelImportRules` (FBX legibles) + `Editor/Map/WhaProps` (catálogo: hornea el FBX a `LowPolyMesh`, color por material, detalle, veta y contorno). Linterna de Coco en torre, laboratorio, Archivo, atriles y tutorial; baldosas WHA en el camino Nexo→laboratorio (`MapWhaTiles`, enganche `World/WhaTilePath`). Sin partir `wha_props.py` (los FBX ya existían). Falta: farol del puesto de suministros (primitivas con material propio).*
- [ ] **A3 — Kit de escritura** (B se puede hacer en paralelo).
- [ ] **A4 — Muebles destructibles** (junto con FISICAS F2: este plan entrega los FBX con `P_`/`F_`/`COL_`; F2 el componente).
- [ ] **A5 — Torre y estructuras** (trim sheet, cabañas, puesto).
- [ ] **A6 — Terreno por bloques y naturaleza** (junto con FISICAS F3).

### Paralelo con otras sesiones
- A0, A3 y A4 son casi todo Blender + FBX nuevos: no chocan con nadie.
- A1 toca `StylizedLit.shader` y `LowPolyMesh.cs`: avisar antes; regenerar el mapa (`MapBuilder.Build()`) solo una sesión a la vez (conflictos en `Pradera.unity`, ver memoria «Integrar ramas con la escena»).
- A2/A5 tocan `MapBuilder` y constructores: hacerlo en rama propia y regenerar la escena después de integrar.

## 7. Decisiones de Tamara (2026-12-06)
1. Texturas: las hace Claude (fotos CC0 estilizadas + procedurales).
2. Look elegido: **v3 «taller»** (contorno de tinta en props y muebles, texturas de detalle, luz cálida, sombras violetas). Lección de la prueba: luces puntuales/focos con bandas cel dejan discos duros en paredes → en Unity, alcance corto en velas y haces de ventana falsos (no focos reales).
3. Orden: A0 (pruebas para elegir) → A1 → A3.
4. Variantes de atril/caballete: a criterio de Claude (propuesta: 3 atriles y 2 caballetes, elegidos por zona con su acento de color).

## Bitácora
- 2026-12-06 — Plan aprobado. A0 cerrada: Tamara eligió v3 «taller» (se corrigieron el travesaño bajo de la mesa y los discos de luz en la pared).
- 2026-12-06 — Borrador del plan tras revisar `wha_props.py`, `Art/Generated`, `StylizedLit`, capturas y `FISICAS_PLAN.md`.
