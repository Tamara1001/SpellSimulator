# Tanda 13 `suavizado13`: normales suavizadas en el Build (punto 7 de la PC2, prueba del 8/12)

**Necesita Build del mapa en la PC1: sí** (las normales se ponen al guardar las mallas del Build). Base: origin/pc2 **e55afe19**. Instalar con
`git apply Logs/tanda/suavizado13/suavizado13.patch`: aplica limpio. No toca post-proceso, sombras, `RPAsset` ni archivos de la PC1.

## Qué hace
1. **Paso de suavizado (`Editor/Map/MeshSmoothing.cs`, nuevo).**
   - Funcionamiento:
     - `MapBuilder.SaveMesh` lo aplica a toda malla cuyo nombre esté en la tabla `MeshSmoothing.Rules`, con un ángulo de corte por tipo.
     - Dos caras que se tocan se ven redondeadas si sus normales difieren menos que ese ángulo, y conservan la arista si difieren más. Las cajas, a 90°, siguen siendo cajas.
     - Es idempotente: sale de las posiciones, no de las normales que ya había.
   - **Lo que no cambia:**
     - La forma, los colores por cara y los colliders.
     - El **contorno de tinta**: usa su propia normal suavizada en el canal tangent, que `LowPolyMesh.Build` calcula antes y sigue igual.
   - **Tabla inicial**, armada con lo que encontré en el código:

     | Malla | Corte | Qué es |
     |---|---|---|
     | `Rock_*` | 65° | rocas sueltas de la pradera (45, octaedro subdividido) |
     | `Struct_Crag_*` | 75° | peñascos (rocas de 7 lados; los bloques quedan con arista) |
     | `Struct_StoneCircle` | 75° | menhires y trilito (las runas, `Struct_StoneCircle_Runas`, no) |
     | `Struct_Shrine` | 75° | rocas del santuario |
     | `Struct_Cave` | 60° | cueva: cumbres y facetas chicas de las masas de roca |
     | `Struct_EarthWorkshop` | 60° | rocas del taller de piedra (la madera son cajas: igual) |
     | `Tut_Earth_CrushRock` | 60° | roca del atril de tierra |

   - **Sumar lo que anote la PC1** en `RESULTADOS_PC1.md` es una línea en `Rules`: el nombre de la malla, con «_» al final si es un prefijo, y el ángulo.
   - **No los incluí**:
     - Las piedras para tirar del jardín de viento (`WindGarden_Rock_*`): son cajas, y suavizadas a más de 90° quedarían como jabones.
     - El cordón lejano (`FarRange`): viene facetado del FBX del equipo.
     - Si la PC1 los anota, se suman.
   - El Build loguea `[Suavizado] N mallas con normales suavizadas`.
2. **Pasto flotante (causa leída en el código, sin captura).**
   - El pasto (`MapDetails.BuildGrass`, y con él las flores de los GrassChunks) se apoyaba en la curva `ValleyShape.Height`. Pero el terreno se dibuja con triángulos planos de 2,5 m.
   - En lo convexo (lomas, la barranca del lago) la curva queda por encima del piso que se ve, así que el pasto **flotaba**. En lo cóncavo se enterraba.
   - Ahora se apoya en el triángulo real: `MapBuilder.Surface`, con `TerrainSurface.Height`, que usa la misma grilla y la misma diagonal alternada que `BuildTerrain`.
   - **Si lo que se ve desde la ventana del tutorial está a más de unos centímetros del piso, es otra cosa.** Los otros candidatos son las motitas de ambiente o las flores de Lucio. Las flores y arbustos de Lucio ya se apoyaban con raycast sobre el terreno. Anotá la posición y me fijo.
3. **Árboles con hojas viejas (sin cambio de código; espero la lista de la PC1).**
   - El Build pasa a las copas de Lucio **todos** los robles low-poly (`Oak_0..2`) y todos los abedules.
   - Quedan con sus hojas propias, a propósito (follaje-lucio):
     - los **árboles CC0 Lite** (`Cc0Tree_0..4`: hasta 18 comunes y 3 retorcidos);
     - los **pinos**, del valle y de la montaña.
   - Si los que anota la PC1 son esos, convertirlos es una decisión de Tamara. Habría que respetar la licencia CC0 y medir el costo en el Quest, porque cada copa de Lucio suma tarjetas.
   - Si es un `Oak_*`, es un bug y lo veo.
4. **Suelo troceado: sin causa encontrada leyendo el código.**
   - El terreno es una sola malla con normales suaves.
   - Espero la captura con el lugar y la distancia. Los candidatos son `SoftGround` y LOD; las sombras son de Damián.

## Archivos
`Logs/tanda/suavizado13/suavizado13.patch`:
- `Assets/_Project/Editor/Map/MeshSmoothing.cs` (nuevo): reglas, normales con ángulo de corte y el contador para el log.
- `Assets/_Project/Editor/Map/TerrainSurface.cs` (nuevo): la altura del terreno tal como se dibuja.
- `Assets/_Project/Editor/Map/MapBuilder.cs`:
  - `SaveMesh` llama a `MeshSmoothing.Apply`;
  - `Surface(x, z)`;
  - la celda del terreno sale de `TerrainSurface.Cell`;
  - el log `[Suavizado]`.
- `Assets/_Project/Editor/Map/MapDetails.cs`: el pasto se apoya en `MapBuilder.Surface`.
- `Assets/_Project/Tests/EditMode/MeshSmoothingTests.cs` (nuevo), 5 tests:
  - el prisma de 7 lados se redondea y la tapa conserva la arista;
  - la caja sigue plana;
  - es idempotente;
  - las reglas por prefijo o nombre exacto;
  - el pasto se apoya en el triángulo.

**Compilación offline** contra e55afe19 con el parche: **Runtime, Editor y Tests EditMode, 0 errores**. Los tests no se corrieron (la PC2 no corre Unity).

**Física:** cambian las normales de varias mallas `Struct_*` (Crag, StoneCircle, Shrine, Cave, EarthWorkshop). La geometría, los triángulos y los colliders son los mismos, así que `Breakable` y la fractura no deberían notar nada. Aviso por la regla de siempre.

## Para la PC1 (en orden, un chequeo por arreglo)
1. Aplicar el parche, compilar y correr los tests EditMode: `MeshSmoothingTests` (5) en verde.
2. **Build del mapa.** En la consola tiene que aparecer `[Suavizado] N mallas con normales suavizadas`, con N ≥ 7 (4 rocas + peñascos + círculo + santuario + cueva + taller, y la roca del atril).
3. **1 captura** de un peñasco o del círculo de piedras con luz de costado: `Docs/Capturas/suavizado13_piedras.png`.
   - Esperado: la luz pasa redondeada entre las caras de las rocas, las aristas de los bloques siguen marcadas y el contorno de tinta queda igual que antes.
4. **Pasto:** desde la ventana del tutorial de la torre, mirar dónde se veían las hojitas flotando. Si siguen, anotar la posición (x, z) y qué objeto es (en la jerarquía: `GrassChunk`, `FoliagePrototype` o ambiente).
5. Anotar en `RESULTADOS_PC1.md` las mallas que falten suavizar, los árboles con hojas viejas (nombre de la malla: `Cc0Tree_*`, `Pine_*` u `Oak_*`) y el lugar del suelo troceado.

## KNOWN_ISSUES (líneas para agregar)
- `- KI-2xx (cerrado, suavizado13): piedras, peñascos, menhires y rocas de la cueva y el santuario se veían muy facetados. MapBuilder.SaveMesh suaviza las normales con un ángulo de corte por tipo (Editor/Map/MeshSmoothing.Rules): las aristas de más de ese ángulo siguen marcadas y el contorno de tinta no cambia.`
- `- KI-2xx (cerrado, suavizado13): el pasto se apoyaba en la curva ValleyShape.Height y no en los triángulos de 2,5 m del terreno: flotaba en las lomas y la barranca del lago. Ahora usa MapBuilder.Surface (TerrainSurface).`

## Commit (propuesto)
```
Build: normales suavizadas por tipo en piedras, peñascos y menhires, y pasto apoyado en el terreno que se dibuja

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
Pathspec: `Assets/_Project/Editor/Map/MeshSmoothing.cs Assets/_Project/Editor/Map/MeshSmoothing.cs.meta Assets/_Project/Editor/Map/TerrainSurface.cs Assets/_Project/Editor/Map/TerrainSurface.cs.meta Assets/_Project/Editor/Map/MapBuilder.cs Assets/_Project/Editor/Map/MapDetails.cs Assets/_Project/Tests/EditMode/MeshSmoothingTests.cs Assets/_Project/Tests/EditMode/MeshSmoothingTests.cs.meta Docs/KNOWN_ISSUES.md Docs/CHANGELOG.md`. Después del Build también van la escena y `Art/Generated`, que son de la PC1.

CHANGELOG: «Build: normales suavizadas con ángulo de corte por tipo en las rocas, peñascos, menhires, la cueva, el santuario y el taller de piedra (`MeshSmoothing`, sin cambiar la forma ni el contorno), y el pasto se apoya en los triángulos del terreno en vez de flotar en las lomas (`TerrainSurface`) (suavizado13).»
