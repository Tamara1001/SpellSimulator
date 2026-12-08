# Tanda: modelos4 (KI-191, FBX reworkeados sin usar)

Atriles de zona, caballetes de la torre, mesa de dibujo, las 7 cajas y baúles de la torre y los easter eggs de WHA, con sus FBX. **Necesita Build del mapa.**

**Compilado fuera de Unity** con `node Logs/tanda/modelos4_compilar.mjs <scratch>`: Runtime, Editor, Tests y los 4 scripts de captura dan OK. Se probó de dos formas:
- **Sobre el árbol actual:** con el caballete de KI-198, que todavía no está commiteado.
- **Con `--head`:** sobre HEAD, sin el caballete (StationEasel no está en HEAD), más la palanca de modelos3.

Con esto **no queda ningún FBX reworkeado sin usar**, salvo:
- el laboratorio (lo tiene laboratorio-rework);
- `SM_BookOpen`: el libro del atril de la torre es un libro real que se lee;
- `SM_Notebook_Round`: no hay hojas redondas;
- `SM_Mesa_160x60`: no hay mesa de esa medida;
- el Windowway, descartado;
- `WHA_CocoPen`: es la pluma de Coco anterior, con los mismos 1376 tris; se usa la del kit de escritura, `SM_ToolPen_Coco`, que tiene el pivote de las plumas.

## Qué cambia
1. **Cajas de la torre** (`TowerProps.Crate`).
   - Clonaba `Crate_0` del campo de práctica, que se quitó en 8381190b, y no armaba nada. Faltaban:
     - `Chest_Library_A` y `Crate_Library_A/B` (biblioteca);
     - `Chest_Tower2_A/B` y `Crate_Tower2_A/B` (piso 2).
   - Ahora usan `SM_Caja_Unidad` y `SM_Baul_Chico`, escalados al tamaño de siempre, con collider, masa por volumen, Movable y Respawnable.
   - **No reciben sombra**, por las caras negras del Quest (como el arreglo de ambiente 5).
2. **Atriles** (`CanvasDesigns.Easel`).
   - El FBX se modeló a la medida del armado por código: los slots del lienzo y del botón coinciden al milímetro.
   - Solo cambia la malla; las colisiones, el lienzo, el slot y el botón quedan iguales. El medallón `BTN_Invertir` reemplaza al ícono plano.
   - Qué FBX lleva cada atril:

     | Lienzo | FBX | Atril |
     |---|---|---|
     | 1 × 1,4 | `SM_Atril_Taller_100x140` | `Easel_Field` |
     | 1 × 1,4 | `SM_Atril_Pradera_100x140` | los demás |
     | 1,4 × 1,6 | `SM_Atril_Pradera_140x160` | `Easel_*_Big` |
     | 1 × 1 | `SM_Atril_Lab_100x100` | `Easel_WaterLab` |
     | 3 × 2,2 | `SM_Caballete_Gigante_300x220` | lienzo gigante |
     | 0,9 × 1,2 | `SM_Caballete_Torre_90x120` | `Easel_Door`, el caballete de la puerta de la torre |

   - Pendiente: el FBX trae los acentos de los dos lados (`ACC_Frente_`/`ACC_Atras_`) y se ven los dos juegos.
3. **Caballete del atril de la tierra** (`MapTutorial.StationEasel`, KI-198). Decisión de Tamara: el FBX `SM_Caballete_Torre`, respetando lo de VR.
   - El papel **no se mueve** (1,30 m, de cara a quien dibuja). `TowerEaselModel` busca esa altura sobre el plano del lienzo del FBX y acomoda el caballete detrás. La cuenta reproduce exactamente el `SLOT_Lienzo` del FBX (1,156; 0,099).
   - Las colisiones salen de las `COL_` del FBX (4 patas y el tablero, por fuera del papel) y se llaman `Col_Post`, como las de KI-198: `HarnessTutorials` las sigue salteando al apuntar.
   - El caballete de la puerta (punto 2) también queda con el lienzo donde estaba: centro a 1,16 m y alto de 0,56 a 1,76 m, que ya cubre la franja de 1,08 a 1,53 m de KI-198. Si Tamara lo quiere centrado a 1,30, hay que subir el lienzo, y eso mueve la puntería: avisarme.
4. **Mesa de dibujo** (`CanvasDesigns.DraftingTable`): `SM_MesaDibujo`. El tablero sigue a 20°, con el mismo collider, y el lienzo va donde marca su `SLOT_Lienzo`.
5. **Easter eggs** (`MapEasterEggs`, desde `MapStructures.Cabin`). Decisión de Tamara: en la Cabaña del norte, la que no tiene libro.
   - Sobre la mesa, entre el tintero y la bandeja: `EasterEgg_CocoPen` (`SM_ToolPen_Coco`), `EasterEgg_InkWand` (`WHA_InkWand`) y `EasterEgg_SpellBook` (`WHA_SpellBook`).
   - Se pueden agarrar: Movable, Respawnable, collider de su caja y perfil de madera.
   - `EasterEgg_Lamp`: linterna de Coco de 20 cm con el vidrio tenue, sin luz real (Quest).
   - **Colocación sin verificar:** cada objeto se apoya en la mesa según su malla y se acuesta si el FBX viene parado. Revisar en la captura que no se encimen.

## Archivos nuevos (copiar a Assets; la `.meta` la crea Unity)
- `Logs/tanda/modelos4/TowerEaselModel.cs` → `Assets/_Project/Editor/Map/TowerEaselModel.cs`
- `Logs/tanda/modelos4/MapEasterEggs.cs` → `Assets/_Project/Editor/Map/MapEasterEggs.cs`

## Pasos
1. **Capturas «antes»** (escena del mapa abierta, sin Play), con `cual = "antes"`:
   - `Logs/tanda/modelos4/captura_cajas.cs`: hoy tiene que decir «0/7».
   - `Logs/tanda/modelos4/captura_atriles.cs`: hasta 8 fotos, incluidos `Easel_Door` y `Easel_Earth`.
2. **Copiar** los dos archivos nuevos.
3. **Builders** (reemplazos exactos; si el código cambió, fallan sin tocar nada):
   - `node Logs/tanda/modelos4_apply.js` → `TowerProps.cs`: `Crate` y `UnitCrateMesh`.
   - `node Logs/tanda/modelos4_canvas.js` → `CanvasDesigns.cs`: `Easel`, `ReverseButton`, `EaselModel`, `Near` y `DraftingTable`.
   - `node Logs/tanda/modelos4_cabin.js` → `MapStructures.cs`: una línea en `Cabin`.
   - `node Logs/tanda/modelos4_tutorial.js` → `MapTutorial.cs`: dos líneas en `StationEasel`. **Va después de la tanda de KI-198** (atriles / altura), que trae `StationEasel`; si falta, el script lo dice y no toca nada.
4. **Docs**: `node Logs/tanda/modelos4_stage.js` escribe mis entradas en CHANGELOG y KI-191 y stagea SOLO esas. Si KI-191 todavía no está (es texto de arte-mapa), lo avisa y no lo toca.
5. Compilación limpia → **Build del mapa**.
6. **Capturas «después»**:
   - `captura_cajas.cs` y `captura_atriles.cs` con `cual = "despues"`.
   - `captura_huevos.cs` (solo después) → `Docs/Capturas/easter_eggs_cabana_norte.png`. Tiene que listar los 4 con Movable/Respawnable True (la linterna no es movible).

## Chequeos
- Compilación limpia. EditMode: los de siempre (no hay nuevos).
- Smoke completo: los movibles y los Respawnable pueden subir en 10 (7 cajas y 3 huevos). Lo del tutorial de la tierra (lienzo, puntería, `Col_Post`) y los atriles (slot, botón) no cambian.
- En Play (opcional): agarrar una caja del piso 2 y la varita de la cabaña, y apretar el botón de un atril.

## Commit (pathspec exacto)
```
node Logs/tanda/modelos4_stage.js --stage-only
git add -- Assets/_Project/Editor/Map/TowerProps.cs Assets/_Project/Editor/Map/CanvasDesigns.cs Assets/_Project/Editor/Map/MapStructures.cs Assets/_Project/Editor/Map/TowerEaselModel.cs Assets/_Project/Editor/Map/TowerEaselModel.cs.meta Assets/_Project/Editor/Map/MapEasterEggs.cs Assets/_Project/Editor/Map/MapEasterEggs.cs.meta "Docs/Capturas/cajas_torre_*.png" "Docs/Capturas/atriles_antes_*.png" "Docs/Capturas/atriles_despues_*.png" Docs/Capturas/easter_eggs_cabana_norte.png
git commit -m "Atriles, caballetes, mesa de dibujo, cajas de la torre y easter eggs con sus FBX (KI-191)" -m "CanvasDesigns.Easel usa los atriles y caballetes de Muebles/ y DraftingTable la mesa de dibujo (colisiones, lienzo y botón iguales). El atril de la tierra de la torre lleva SM_Caballete_Torre detrás del papel, que sigue a 1,30 m. TowerProps.Crate clonaba Crate_0, que ya no existe: vuelven los 7 baúles y cajas de la torre, sin recibir sombra. Pluma de Coco, varita y libro ilustrado en la Cabaña del norte." -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```
- **`MapTutorial.cs`** tiene encima la tanda de KI-198 sin commitear. Si va en otro commit, mis dos líneas de `StationEasel` van con el de KI-198, o con este si ese ya entró.
- **Lo del Build:** las mallas nuevas de `Art/Generated` (`TowerCrate_Unit`, `TowerChest_Unit`, `Easel_*`, `Drafting_*`, `Tutorial_Easel_Earth_Support`, `EasterEgg_*`) y la escena van con el commit del Build.
