# Tanda: modelos5 (cajas y baúles sin caras encimadas ni riostras del revés)

Pedido del coordinador, por el aviso de ambiente 7: revisar si las cajas de la torre (`SM_Caja_Unidad`, `TowerProps.UnitCrateMesh` de modelos4) tienen el mismo z-fighting dentro del FBX. Si lo tienen, dos cosas:
- dejar un parche para que pasen por `PieceOverlap`;
- arreglar el FBX.

**Necesita Build** (las cajas de la torre, los baúles y las cajas de MovablesSetup se hornean en el Build).

## Qué encontré (medido en Blender, sin Unity)

`modelos5/medir_encimadas.py` usa el mismo criterio que `PieceOverlap`: bloques por aristas, mismo plano a 0,1 mm, misma normal y encimados. Da los mismos **16** pares que ambiente 7 en `SM_Caja_40`.

| FBX | Pares encimados (antes → ahora) | Bloques del revés (antes → ahora) |
|---|---|---|
| `SM_Caja_Unidad` (las 7 de la torre) | **32 → 0** | 2 → 0 |
| `SM_Caja_40` | 16 → 0 | 2 → 0 |
| `SM_Caja_80` | 32 → 0 | 2 → 0 |
| `SM_Baul_Chico` (baúles de la torre y puestos) | 2 → 0 | 0 |
| `SM_Baul_Grande` | 2 → 0 | 0 |

**Causa principal: la riostra diagonal de `P_Lado_Frente` y `P_Lado_R` sale del revés.**
- `modelos5/medir_al_reves.py` le da volumen con signo negativo: `recalc_face_normals` de Blender no la dio vuelta.
- Con culling se ve su cara de atrás, que cae justo en el plano de las tablas, y pelea con ellas.

Las otras dos causas son caras al ras de verdad:
- las cantoneras de hierro, al ras de las puntas de los esquineros (arriba y abajo);
- el cuerpo del baúl, al ras del piso del zócalo.

**Ojo con lo de ambiente 7 que ya está en HEAD (f05a28c1). Es una deducción de la geometría, sin verlo en Unity.**
- Con los FBX viejos, `PieceOverlap` agranda la riostra, que es la pieza más chica, «hacia afuera de su centro».
- Como está del revés, la cara que se ve es la de atrás. Esa cara se mete 1,5 mm dentro de la tabla y queda tapada.
- Resultado: en `Prop_SmallBox` / `Prop_BigBox` la diagonal de esos dos costados desaparecería, y quedarían solo sus bordes.
- Con los FBX nuevos no pasa: `PieceOverlap` no encuentra pares y no toca nada.
- Por eso incluyo también `SM_Caja_40` / `SM_Caja_80` regenerados.

## Arreglos
1. **Blender** (`Logs/tanda/modelos5/muebles.py` → `Tools/Blender/WHA/muebles.py`; diff de 24 líneas, que incluye lo de [modelos5b](modelos5b.md): regatones de los atriles y mesa de dibujo):
   - `box()` da vuelta las caras si el volumen con signo da negativo;
   - las cantoneras quedan 1,5 mm adentro de la punta del esquinero;
   - el cuerpo del baúl queda 2 mm sobre el piso del zócalo.
   - Lo regeneré con `--familia=cajas --sin-render` en una carpeta aparte: **los mismos triángulos y las mismas medidas** que antes (comparados), solo cambian la orientación de la riostra y esos milímetros.
2. **Unity** (`node Logs/tanda/modelos5_apply.js` → `TowerProps.UnitCrateMesh`): las piezas pasan por `PieceOverlap.Separate` antes de hornear, como las cajas de ambiente 7.
   - Ahora las medidas salen de las piezas, sin la malla de prueba.
   - Con los FBX nuevos no hace nada; queda por si vuelve a pasar al regenerarlos.
   - Reemplazo exacto: si el código cambió, falla sin tocar nada.

**Compilado fuera de Unity** (`node Logs/tanda/modelos5_compilar.mjs <scratch>`, con y sin `--head`): Runtime, Editor y Tests OK.

## Pasos
1. Copiar (las `.meta` no cambian, es el mismo nombre):
   - `Logs/tanda/modelos5/SM_Caja_Unidad.fbx`, `SM_Baul_Chico.fbx`, `SM_Caja_40.fbx`, `SM_Caja_80.fbx` y `SM_Baul_Grande.fbx` → `Assets/_Project/Art/Models/WHA/Muebles/`;
   - `Logs/tanda/modelos5/muebles.py` → `Tools/Blender/WHA/muebles.py` (estaba limpio en HEAD).
2. `node Logs/tanda/modelos5_apply.js` (TowerProps).
3. `node Logs/tanda/modelos5_stage.js` (CHANGELOG).
4. Compilación limpia → **Build del mapa**.
5. **Chequeo puntual (uno solo):** `PieceOverlapTests`, que ya está en HEAD. Si querés ver algo, una foto de cerca de `Crate_Tower2_A` después del Build, en el visor si se puede. La de ambiente 7 (`capturas.cs`) también sirve para las 40/80.

## Commit (pathspec exacto)
```
node Logs/tanda/modelos5_stage.js --stage-only
git add -- Tools/Blender/WHA/muebles.py Assets/_Project/Art/Models/WHA/Muebles/SM_Caja_Unidad.fbx Assets/_Project/Art/Models/WHA/Muebles/SM_Baul_Chico.fbx Assets/_Project/Art/Models/WHA/Muebles/SM_Caja_40.fbx Assets/_Project/Art/Models/WHA/Muebles/SM_Caja_80.fbx Assets/_Project/Art/Models/WHA/Muebles/SM_Baul_Grande.fbx Assets/_Project/Editor/Map/TowerProps.cs
git commit -m "Cajas y baúles sin caras encimadas ni riostras del revés" -m "La riostra diagonal de dos costados de los cajones salía del revés (recalc_face_normals no la daba vuelta) y su cara de atrás peleaba con las tablas; las cantoneras y el cuerpo del baúl estaban al ras. muebles.py da vuelta las cajas con volumen negativo; regenerados SM_Caja_Unidad/40/80 y SM_Baul_Chico/Grande (0 pares encimados, mismos triángulos y medidas). TowerProps.UnitCrateMesh pasa por PieceOverlap como las cajas de ambiente 7." -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```
Las mallas de `Art/Generated` y la escena van con el commit del Build.

## Lo mismo en otros FBX (sin tocar: avisar si se arreglan)
Barrí todos los FBX de `Muebles/` con `medir_al_reves.py`. Con la misma falla de `box()`/`beam()` quedan bloques del revés en:
- **los atriles y caballetes** (`SM_Atril_*`, `SM_Caballete_*`): 3 a 5 cada uno, en las patas y un arriostre;
- `SM_Taburete`: 2 patas;
- `SM_Palanca_Salteo`: 2 bloques de `P_Base`. `palanca.py` tiene su propia copia de `box()`.

`SM_Canasta` da 11, pero puede ser la malla abierta de la cestería: habría que mirarlo. Una pata del revés no pelea con nada, pero se sombrea al revés y el contorno sale raro. Arreglarlo es regenerar esas familias con este `muebles.py` (y lo mismo en `palanca.py`): sería modelos5b.
