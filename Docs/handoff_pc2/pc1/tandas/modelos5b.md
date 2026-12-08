# Tanda: modelos5b (atriles, caballetes, mesa de dibujo, taburete y palanca sin piezas del revés ni caras encimadas)

Sigue a [modelos5](modelos5.md), con la misma falla de `box()` que la riostra de las cajas. Tamara aprobó hacerla (2026-12-08).

- **Va después de modelos5**, como commit aparte (los dos stage arrancan de HEAD).
- **Necesita Build**: atriles, caballetes, mesa de dibujo, taburete y palanca se hornean en el Build.
- No toca código, solo FBX y generadores.

## Medido en Blender (sin Unity)
Usé `modelos5/medir_al_reves.py` y `modelos5/medir_encimadas.py`.

| FBX | Bloques del revés (antes → ahora) | Pares encimados (antes → ahora) | Dónde |
|---|---|---|---|
| `SM_Atril_Lab_100x100` | 3 → 0 | 4 → 0 | patas, un arriostre; regatones |
| `SM_Atril_Pradera_100x140` | 3 → 0 | 8 → 0 | ídem |
| `SM_Atril_Pradera_140x160` | 3 → 0 | 4 → 0 | ídem |
| `SM_Atril_Taller_100x140` | 3 → 0 | 8 → 0 | ídem |
| `SM_Caballete_Gigante_300x220` | 5 → 0 | 8 → 0 | ídem |
| `SM_Caballete_Torre_90x120` | 3 → 0 | 4 → 0 | ídem (el de la puerta y el de la tierra de la torre) |
| `SM_MesaDibujo` | 0 | 28 → 0 | listones de las puntas al ras del tablero; patas con su pie de latón |
| `SM_Taburete` | 2 → 0 | 0 | dos patas |
| `SM_Palanca_Salteo` | 2 → 0 | 28 → 0 | esquineros de latón al ras de los lados y del piso del zócalo |

- **Del revés:** se sombrea al revés y el contorno sale raro. En las cajas, además, peleaba con las tablas.
- **Encimados:** z-fighting, la pelea de profundidad de dos caras en el mismo plano. En los atriles es la base del regatón contra la de la pata, que apenas se ve. En la mesa de dibujo y la palanca son caras de costado, que se ven.
- **Ojo:** al dar vuelta las patas de los atriles, su base pasó a mirar igual que la del regatón, y ahí la pelea se volvía real. Por eso el regatón baja 1,5 mm.
- Regeneré las familias enteras de atriles y mesas (24 FBX): **todas en 0 encimadas y 0 del revés**. Copio solo las que cambian; mesas, sillas y banco ya estaban en 0.
- **Mismos triángulos.** Cambian solo milímetros:
  - los regatones, 1,5 mm más abajo (0,3 mm atrás en la medida);
  - los listones de la mesa, 3 mm afuera;
  - las patas de la mesa, 1,5 mm sobre el piso;
  - los esquineros de la palanca, 3 mm afuera (siguen dentro de su collider de 0,42).
- Lienzos, `SLOT_`, `COL_` y botones: iguales. `CanvasDesigns`, `TowerEaselModel` y `MapTutorial.SkipLever` no cambian.

## Generadores
- `Logs/tanda/modelos5/muebles.py` → `Tools/Blender/WHA/muebles.py`. Es **el mismo archivo de modelos5**, que ya trae también los cambios de esta tanda: regatones 1,5 mm más abajo, y en `drafting_model` las patas 1,5 mm arriba y los listones 1,5 mm afuera. Va en el commit de modelos5.
- `Logs/tanda/modelos5b/palanca.py` → `Tools/Blender/WHA/palanca.py`:
  - `box()` da vuelta la caja si el volumen con signo da negativo, como en `muebles.py`;
  - los esquineros quedan 1,5 mm afuera y 1,5 mm sobre el piso.

## Pasos
1. Copiar (las `.meta` no cambian):
   - de `Logs/tanda/modelos5b/` a `Assets/_Project/Art/Models/WHA/Muebles/`, los 8 FBX: `SM_Atril_Lab_100x100`, `SM_Atril_Pradera_100x140`, `SM_Atril_Pradera_140x160`, `SM_Atril_Taller_100x140`, `SM_Caballete_Gigante_300x220`, `SM_Caballete_Torre_90x120`, `SM_MesaDibujo`, `SM_Taburete` y `SM_Palanca_Salteo`.
   - `Logs/tanda/modelos5b/palanca.py` → `Tools/Blender/WHA/palanca.py`.
2. `node Logs/tanda/modelos5b_stage.js` (CHANGELOG).
3. Compilación limpia → **Build del mapa** (uno solo para modelos5 y 5b).
4. **Chequeo puntual (uno solo):** las capturas «después» de modelos4 (`modelos4/captura_atriles.cs`), si se quiere ver algo. No hay test nuevo: la verificación es la medición de arriba.

## Commit (pathspec exacto; después del de modelos5)
```
node Logs/tanda/modelos5b_stage.js --stage-only
git add -- Tools/Blender/WHA/palanca.py Assets/_Project/Art/Models/WHA/Muebles/SM_Atril_Lab_100x100.fbx Assets/_Project/Art/Models/WHA/Muebles/SM_Atril_Pradera_100x140.fbx Assets/_Project/Art/Models/WHA/Muebles/SM_Atril_Pradera_140x160.fbx Assets/_Project/Art/Models/WHA/Muebles/SM_Atril_Taller_100x140.fbx Assets/_Project/Art/Models/WHA/Muebles/SM_Caballete_Gigante_300x220.fbx Assets/_Project/Art/Models/WHA/Muebles/SM_Caballete_Torre_90x120.fbx Assets/_Project/Art/Models/WHA/Muebles/SM_MesaDibujo.fbx Assets/_Project/Art/Models/WHA/Muebles/SM_Taburete.fbx Assets/_Project/Art/Models/WHA/Muebles/SM_Palanca_Salteo.fbx
git commit -m "Atriles, caballetes, mesa de dibujo, taburete y palanca sin piezas del revés ni caras encimadas" -m "La misma falla de box() que la riostra de las cajas (modelos5) dejaba del revés patas y arriostres de los atriles y caballetes, patas del taburete y bloques del pie de la palanca. Además quedaban al ras el regatón con la pata, los listones y patas de la mesa de dibujo y los esquineros de la palanca. Regenerados con muebles.py y palanca.py corregidos: 0 bloques del revés y 0 pares encimados, mismos triángulos, lienzos y colisiones." -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

## Queda afuera (otras familias; avisar si se hace modelos5c)
Barrí todo `Muebles/`. Siguen con caras encimadas, aunque sin bloques del revés:
- `SM_Estante_3niveles` (13) y `SM_Estante_4niveles` (16);
- `SM_Repisa_Lab` (13), que es de laboratorio-rework;
- `SM_Puesto_Suministros` (8);
- las 5 tiendas: Lienzos y Sellos 110 cada una, Plumas, Runas y Tintas 74 cada una.

No las miré pieza por pieza. Con el `box()` corregido, el paso siguiente sería regenerar las familias estantes y tiendas y ver qué queda al ras.
