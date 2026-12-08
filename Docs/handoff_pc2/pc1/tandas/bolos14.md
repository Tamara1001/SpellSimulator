# Tanda 14: bolos14

Pedido de Tamara: a los bolos de la zona de tierra les falta la cara de abajo. Hay que cerrar la malla y revisar el contorno de tinta y el collider.

**Base:** origin/pc2 `e55afe19`. **Necesita:** regenerar el mapa (`MapBuilder.Build`, PC1), porque los bolos se arman en `Editor/Map/MapToys.cs` y viven en `Art/Generated/Toy_BowlingPin.asset` y en `Pradera.unity`. Después, Build si se quiere ver en Quest. Sin Build ni Play en la PC2.

## Qué estaba mal
1. **Le faltaba la cara de abajo.**
   - El bolo son cinco `Frustum` de 10 lados, y el primero usaba `capBottom` en false (el valor por defecto).
   - La base quedaba abierta: se veía el interior al voltearlo y el contorno de tinta no cerraba abajo.
2. **Tenía tapas internas.**
   - Los cuatro primeros tramos llevaban tapa arriba (`capTop` está en true por defecto), y esas tapas quedaban adentro del bolo.
   - Eran 40 triángulos de más, y 40 aristas compartidas por tres caras.
   - El contorno de tinta usa la normal suavizada: el promedio de las normales de todos los vértices en la misma posición. Esas tapas sumaban «arriba» en cada anillo de unión y torcían la tinta hacia arriba ahí.
3. **El collider era una cápsula** de radio 0,055 m, más ancha que la base del dibujo (0,045 m).
   - El bolo se paraba sobre la punta de la media esfera de abajo, con el centro de masa (0,13 m) por encima del centro de esa esfera (0,055 m).
   - Así quedaba en equilibrio inestable: se tambaleaba solo y se veía flotar sobre el borde de la base.

## Qué cambia (`MapToys.cs`)
- **Nuevo `MapToys.PinMesh()`, malla cerrada:**
  - tapa abajo en el primer tramo;
  - tapa arriba solo en el último;
  - ninguna tapa en las uniones;
  - misma silueta, colores y franja roja.
- **Resultado:** pasa de 150 a 120 triángulos y de 50 aristas abiertas a 0. La base son 10 triángulos que miran hacia abajo.
- **El contorno de tinta** sale solo del `LowPolyMesh.Build` de siempre:
  - en la base, la normal suavizada queda diagonal hacia afuera y abajo, así que la tinta cierra el borde de abajo;
  - en las uniones ya no se tuerce.
- **Collider:** `MeshCollider` convexo con la misma malla, en lugar de la cápsula.
  - La base queda plana, de 10 lados, como el dibujo.
  - La envolvente convexa rellena el cuello: para los choques da igual.
  - Masa (1,5) y centro de masa (0,13 m) sin cambios.
  - `BowlingPins` no depende del tipo de collider.

## Verificación en la PC2
- `node Logs/tanda/bolos14_compilar.mjs <scratch>` aplica el parche sobre HEAD en copias y compila Runtime, Editor, Tests y `chequeo.cs`. Todo da **OK**.
- Los tests usan `Mesh`, que no corre fuera de Unity. Repetí la geometría en node con el mismo armado de `Frustum` y `Quad`:
  - **antes:** 150 triángulos, 50 aristas abiertas, base 0, tapas internas 40;
  - **ahora:** 120 triángulos, 0 aristas abiertas, base 10, tapas internas 0, lados mirando hacia afuera.

## Archivos (fuente → destino)
| Fuente | Destino |
|---|---|
| parche (`Logs/tanda/bolos14_apply.js`) | `Assets/_Project/Editor/Map/MapToys.cs` |
| `Logs/tanda/bolos14/BowlingPinMeshTests.cs` | `Assets/_Project/Tests/EditMode/BowlingPinMeshTests.cs` (nuevo, 3 tests) |
| `Logs/tanda/bolos14/chequeo.cs` | (no se copia) RunCommand para la PC1 |

## Pasos (PC2)
1. `node Logs/tanda/bolos14_apply.js`. Es un reemplazo exacto: si el código cambió, falla sin tocar nada.
2. `node Logs/tanda/bolos14_stage.js`, para la entrada del CHANGELOG.
3. Commit:
```
node Logs/tanda/bolos14_stage.js --stage-only
git add -- Assets/_Project/Editor/Map/MapToys.cs Assets/_Project/Tests/EditMode/BowlingPinMeshTests.cs
git commit -m "Taller de tierra: los bolos tienen la malla cerrada y base plana" -m "MapToys.PinMesh arma el bolo con tapa abajo y sin las tapas internas de las uniones, que torcían el contorno de tinta (150 -> 120 tris, 0 aristas abiertas). Collider convexo de la misma malla en vez de la cápsula, que lo paraba sobre una punta redonda. BowlingPinMeshTests (3). Hace falta regenerar el mapa." -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```
La `.meta` del test nuevo la crea Unity al compilar.

## Para la PC1
1. Correr los tests EditMode `BowlingPinMeshTests`: los 3 tienen que dar verde. `BowlingPinsMathTests` tiene que seguir en verde.
2. Regenerar el mapa con `MapBuilder.Build`. Cambian `Toy_BowlingPin.asset` y los 12 bolos de `Pradera.unity`. Commitear lo que regenere.
3. Play en Pradera, avisando antes a Tamara. Correr `Logs/tanda/bolos14/chequeo.cs`. A los 3 s tiene que salir `[bolos14] OK`:
   - 12 bolos;
   - 12 colliders convexos y 0 cápsulas;
   - 12 mallas con base;
   - ninguno caído solo.
4. **A ojo:**
   - voltear un bolo (con la roca o empujándolo): abajo tiene que verse la tapa blanca con el contorno de tinta cerrado;
   - parados, no se tienen que tambalear ni flotar;
   - el ejercicio (roca por la rampa y muro que la desvía) tiene que seguir volteando la mitad.
