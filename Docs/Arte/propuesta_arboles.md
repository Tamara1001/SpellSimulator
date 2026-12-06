---
tags: [arte, propuesta]
---
# Propuesta: árboles con variedad que sigan funcionando con la física (A6)

Estado: **propuesta, sin implementar**. Espera el sí de Tamara. Fecha: 2026-12-06 (el 8/12 se congela).

## Cómo están hoy
- `MapBuilder.PineMesh(0..2)`: 3 pinos low-poly (tronco `Frustum` de 6 lados + 3–4 conos), **una malla por árbol** con color de vértice.
- `BuildTrees`: unos cientos de `Pine` hijos de `Trees`, giro y escala al azar (0,8–1,35), `CapsuleCollider` (r 0,35, alto 4), estáticos.
- Física (FISICAS F1): `FlammableSetup` recorre los hijos de `Trees` y les pone `ElementReactive` con el perfil «Árbol»
  (arde 30 s, queda carbonizado en pie, el viento suelta hojas con `AmbientLeaves`). El quemado progresivo va por el shader (`_BurnOrigin`).
- Con lo de hoy ya ganan **veta y contorno de tinta** gratis (tronco = prisma: veta vertical).

## Opciones
| | A. Procedural (recomendada) | B. Pack CC0 (Quaternius / Kenney) | C. Modelos propios en Blender |
|---|---|---|---|
| Variedad | 3 especies × 3 variantes: pino, roble (copa de icosaedros), abedul (tronco claro, copa alta) | mucha | la que se haga |
| Encaje con el estilo | total: mismo `LowPolyMesh`, colores de la paleta, detalle y contorno | hay que pasar textura → color de vértice en Blender y retocar | total, pero lento |
| Riesgo para la física | nulo: mismo GameObject, collider y perfil | medio: escala, pivote y colliders nuevos | medio |
| Costo | 1 tanda | 1–2 tandas + pipeline FBX | 2+ tandas |

## Recomendación: A, y B solo después de la entrega
1. `TreeMesh(especie, variante)` en un archivo nuevo `Editor/Map/TreeBuilder.cs` (sacar `PineMesh` de `MapBuilder`). Tronco y copa
   en **dos submallas** (mismo renderer, dos materiales `lit` o el mismo dos veces): así FÍSICAS puede, más adelante, carbonizar o
   esconder solo la copa («hojas que arden y caen») sin cambiar la jerarquía.
2. `BuildTrees` elige especie por zona: pinos hacia las montañas, robles en claros y orilla, abedules cerca del río.
   Tinte por instancia (±8 % de tono en la copa) con color de vértice por variante, sin materiales nuevos.
3. **No cambia nada de lo que usa la física:** raíz `Trees`, un hijo por árbol, `CapsuleCollider` ajustado al tronco de cada especie
   (radio y alto por especie), `isStatic`, perfil «Árbol». Revisar con FÍSICAS que el quemado (`_BurnOrigin`) llegue a las dos
   submallas (es el mismo renderer, así que debería).
4. Verificación: captura antes/después de la pradera y del bosque, `HarnessPlaySmoke` (el chequeo de fuego en pasto/árbol sigue verde),
   conteo de triángulos ≤ el actual ×1,3 (Quest).

Para B (después del 9/12): Quaternius «Stylized Nature MegaKit» (CC0) → Blender: unir por parte, hornear el color a vértices,
separar tronco/copa, exportar FBX a `Art/Models/Trees/`, y el mismo `BuildTrees` los instancia con su collider por especie.
