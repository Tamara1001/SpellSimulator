# Spec: torre y entorno (montañas, escalera, interior, exterior, rocas)

Spec cerrada para aplicar en **PC1** (la que regenera el mapa con `MapBuilder.Build()` y commitea `Pradera.unity`).
El prototipo está en Blender: `Tools/Blender/WHA/torre_entorno.py`. Para cada ítem hay renders antes/después en
`Docs/Referencias/WHA/render/entorno/` y, si hace falta, FBX en `Assets/_Project/Art/Models/WHA/Entorno/`.
El script es la referencia numérica: las constantes de esta spec son las mismas que usa.

```
blender.exe -b --factory-startup -P Tools/Blender/WHA/torre_entorno.py -- <raiz del repo> --item montanas
```

Reglas para todos los ítems:
- No cambian los radios de la torre, las alturas de piso, el recorrido ni el collider de la rampa, las aberturas, ni la
  forma del valle dentro del área jugable (r < 64 m queda idéntico). `ValleyShapeTests` tiene que seguir en verde.
- Presupuesto Quest: escena completa por debajo de 400k tris y 180 draw calls. Sin texturas nuevas: el color sale de la
  altura y la pendiente en el shader.
- No toca lo de `Docs/handoff_pc1/PORTALES.md` (StudyPortal en (6.3,−10.4), `MapStructures.StepCode`,
  `MapWhaTiles`/`WhaTilePath`).

---

## §1 Montañas (aprobado por Tamara el 2026-12-07)

Renders: `montanas_{exterior_lejos,plaza,borde,terraza}_{antes,despues,comparar}.png` (en `comparar`, arriba está el antes).

Qué cambia: la montaña deja de ser una pared lisa de arenisca y pasa a tener aristas que bajan de la cresta, canaletas,
picos con nieve, lomas al pie con bosque de pinos y roca que se enfría con la altura. Las transiciones de color son
degradés suaves, sin bandas horizontales ni facetas. Todo pasa fuera de r = 64 m.

### §1.1 `ValleyShape.Height`: forma

Reemplazar el bloque final «Montañas» (las 4 líneas desde `float r = p.magnitude;`) por el port de `mountain_after`
del script. Constantes nuevas (públicas en `ValleyShape`, con este comentario de origen):

```csharp
// Montañas con aristas, canaletas y picos (Docs/Arte/spec_torre_entorno.md §1.1; prototipo torre_entorno.py).
public const float SpurRadius = 4.5f, SpurHeight = 26f;        // aristas radiales que bajan de la cresta
public const float GullyRadius = 9f, GullyDepth = 9f;          // canaletas a lo largo de la pendiente
public const float PeakFreq = 0.028f, PeakHeight = 38f, PeakFrom = 80f;
public const float MountainMainFrom = PlayableRadius + 8f;     // la ladera de roca empieza a 76 m
public const float FootRadius = 75f, FootWidth = 4.5f, FootHeight = 11f;   // lomas del pie
```

```csharp
// Montañas: anillo que sube fuerte despues del area jugable.
float r = p.magnitude;
float m = Smooth(PlayableRadius - 4f, MountainEnd, r);
float before = m * m * (34f + Fbm(x * 0.02f + 11f, z * 0.02f - 7f, 4) * 26f);   // la montaña de antes (piso de seguridad)
float m2 = Smooth(MountainMainFrom, MountainEnd + 2f, r);
float mtn = m2 * m2 * (34f + Fbm(x * 0.02f + 11f, z * 0.02f - 7f, 4) * 26f);
float th = Mathf.Atan2(z, x), c = Mathf.Cos(th), s = Mathf.Sin(th);
float riverD = RiverDistance(x, z);
float spur = 1f - Mathf.Abs(2f * Fbm(c * SpurRadius + r * 0.012f + 9f, s * SpurRadius - r * 0.012f, 2) - 1f);
mtn += (Mathf.Pow(spur, 2.5f) - 0.28f) * SpurHeight * m2;
float gully = 1f - Mathf.Abs(2f * Fbm(c * GullyRadius + r * 0.03f, s * GullyRadius - r * 0.03f + 4f, 3) - 1f);
mtn += (gully * gully - 0.4f) * GullyDepth * m * Smooth(PlayableRadius + 2f, PlayableRadius + 14f, r)
     * Smooth(RiverHalfWidth + 4f, RiverHalfWidth + 12f, riverD);
float foot = Mathf.Exp(-Sq((r - FootRadius) / FootWidth)) * FootHeight * (0.55f + 0.9f * Fbm(x * 0.05f - 20f, z * 0.05f + 6f, 2));
mtn += foot * Smooth(RiverHalfWidth + 3f, RiverHalfWidth + 10f, riverD);
float crest = 1f - Mathf.Abs(2f * Fbm(x * PeakFreq + 3f, z * PeakFreq - 5f, 2) - 1f);
mtn += Mathf.Pow(crest, 2.5f) * PeakHeight * Smooth(PeakFrom, MountainEnd + 4f, r);
// Piso cerca del borde: el cierre del valle (> 25 m a 94 m) y la cascada (> 15 m) siguen garantizados.
h += Mathf.Max(mtn, before * 0.85f * Smooth(84f, 90f, r));
return h;
```

(`Sq(v) = v * v`, helper privado.) Ojo: `h` ya incluye el arroyo y el lago; el script suma la montaña igual, al final.

Notas:
- El Perlin de Unity no es el del script (mismo rango, picos en otro lugar): la silueta exacta va a variar, el carácter no.
- Con `r < PlayableRadius - 4` (64 m) los términos valen 0: nada cambia en lo jugable. El collado y las lomas del pie
  quedan entre 66 y 84 m, fuera del borde caminable.
- Verificar: `ValleyShapeTests` en verde (en especial `MountainsCloseTheValley`, `Waterfall*` y `PlayableGround_IsWalkable`).
  Mirar la cascada en el render `terraza`: el agua tiene que seguir saliendo de la roca, no de un pozo.

### §1.2 `MapBuilder.BuildTerrain`: cavidad en el tono (UV0.w)

La máscara pintada (`_UseSplat`, `tex_ground_splat_02`) pisa `s.xyz` pero conserva `s.w` (el tono). En la montaña el
tono pasa a llevar la **concavidad** del relieve, suavizada, para que el shader oscurezca las canaletas y aclare las aristas.

Después de `b.Build("Terrain")` y **antes** de `SmoothNormals`, llamar a un método nuevo `ApplyCavityTone(built, cell)`:

1. Grilla de alturas `H[i,j] = ValleyShape.Height(x, z)` en los mismos nodos del terreno (paso 2,5 m, ±HalfSize).
2. Laplaciano con paso de 2 celdas (5 m), con bordes replicados:
   `lap = (H[i-2,j] + H[i+2,j] + H[i,j-2] + H[i,j+2]) / 4 - H[i,j]`.
3. 2 pasadas de caja 3×3 sobre `lap` (bordes replicados).
4. `cav = Clamp01(0.5 + lap * 0.30)` (0 = arista, 1 = canaleta).
5. Para cada vértice de la malla: tomar `cav` del nodo más cercano (`round((x + half) / cell)`), y
   `uv.w = Lerp(uv.w, cav, Smooth(PlayableRadius, PlayableRadius + 6, r))`. Leer y escribir con `mesh.GetUVs(0, List<Vector4>)` /
   `SetUVs(0, ...)`.

Así el tono queda por vértice (degradé entre triángulos) solo en la montaña; adentro del valle sigue el tono por cara de
siempre. No hace falta tocar `LowPolyMesh`.

### §1.3 `StylizedLit.shader`: `PaintedGround`

Todo dentro de `PaintedGround`, controlado por una propiedad nueva `_Mountain` (Toggle, default 0). Con 0 el shader hace
exactamente lo de hoy (los demás materiales no cambian). En `StylizedGround.mat` se pone 1 (desde `MapBuilder.GroundMaterial()`,
con `SetFloat`, porque no se edita el `.mat` a mano). Colores en gamma, como el resto del shader.

Con `r = length(positionWS.xz)`, `y = positionWS.y`, `nz = n.y` (normal suave):

1. **Pasto alpino** (antes de mezclar): `grass *= lerp(1, (0.62,0.78,0.66), saturate((y - 7) / 14))`.
2. **Roca** (sobre el resultado de `RockTriplanar`, antes de multiplicar por `s.z`):
   - empinada más fría: `rock *= lerp(1, (0.86,0.84,0.90), saturate((0.9 - nz) / 0.7))`;
   - arenisca cálida y clara: `rock *= (1.22,1.12,0.96)`;
   - cavidad, solo en el anillo: con `t = s.w` (ya con la cavidad de §1.2), rampa suave
     (`smoothstep` por tramos) 0,12 → (1.20,1.12,0.98), 0,5 → (1,1,1), 0,90 → (0.58,0.58,0.76);
     `rock *= lerp(1, rampa(t), saturate((r - 70) / 4))`;
   - fría arriba: `rock *= lerp(1, (0.86,0.88,1.0), saturate((y - 35) / 30))`.
3. **Pie de la montaña** (después de sumar todo el albedo): `alpine = grass * (0.55,0.70,0.58)`;
   `foot = saturate((r - 66) / 6) * (1 - saturate((y - 20) / 16)) * saturate((nz - 0.35) / 0.4)`;
   `albedo = lerp(albedo, alpine, foot)`. Es lo que tapa la roca que la máscara pinta en todo r > ~72 m donde va el bosque.
4. **Nieve**: `line = 40 + (ruido - 0.5) * 20` con un ruido de valor barato sobre `positionWS.xz * 0.05` (hash + interpolación,
   como el de `ApplyBurnFront`, sin textura); `snow = saturate((y - line) / 14) * saturate((nz - 0.25) / 0.4)`;
   `albedo = lerp(albedo, (0.95,0.97,1.0), snow)`.
5. Bandas de luz más suaves en el suelo: `StylizedGround` con `_Softness = 0.2` (setear en `GroundMaterial()`;
   `ApplyCelLook` hoy pone 0,06 al resto, al suelo no).

Costo: unas 20 instrucciones ALU más en el suelo, sin muestreos nuevos.

### §1.4 `MapBuilder.BuildMountainPines`: bosque del pie

Método nuevo, llamado **después** de `BuildRocks` (línea ~49) con su propio `new System.Random(23)`: el `rng` compartido de
árboles y rocas no se mueve, así el resto del mapa queda igual. Port de `place_mountain_pines` del script:

- Grilla de 3,5 m sobre ±100, jitter ±1,4 m. Descartar si `r < PlayableRadius + 1` o `r > MountainEnd - 4`,
  si `RiverDistance < RiverHalfWidth + 6`, si `h > 42` o si la pendiente (diferencia central de 1 m) es > 1,8.
- Densidad: `clump = Fbm(x*0.06+40, z*0.06-9, 2)`; `nearFoot = exp(-((r - FootRadius) / (FootWidth*1.4))²)`;
  `low = max(Smooth(0.3,0.5,clump), nearFoot) * (1 - Smooth(28,38,h))`;
  `high = Smooth(0.55,0.25,gully) * (1 - Smooth(28,40,h)) * 0.8` (gully igual que en §1.1);
  plantar si `rnd.NextDouble() <= max(low, high)`.
- Pino de `TreeBuilder` (los 3 prototipos de siempre), `y = h - 0.3`, rotación Y al azar, escala 1,3–2,0.
- Sin collider (están fuera del área jugable), `isStatic = true`, agrupados bajo `Map/MountainPines`. Si se puede, combinar
  por material (pocos draw calls).

Resultado del prototipo: ~340 pinos, ~17,7k tris.

### §1.5 Cordón lejano

`Assets/_Project/Art/Models/WHA/Entorno/SM_CordonLejano.fbx` (1.152 tris, 4 materiales de color plano: CordonPie,
CordonRoca, CordonAlto, CordonNieve). Es un anillo de cerros azulados entre 165 y 245 m, centrado en el origen del valle.
Colocarlo con `WhaProps.PropMesh` en (0,0,0), sin collider, estático. Con la niebla (60–240 m) se ve poco: suma
profundidad detrás de la cresta, sobre todo desde la terraza. Revisar que el `farClipPlane` de la cámara del jugador
sea ≥ 300 (si es menor, no se ve y se puede omitir el paso).

### §1.6 Verificación en PC1

1. Compilación limpia, `ValleyShapeTests` y el resto de EditMode en verde, `HarnessPlaySmoke`.
2. `HarnessArtCapture`: agregar las vistas del script (Unity, `U(x,y,z)` del script = (x,y,z)); con la torre en
   `t = (0, alto del cerro, 16)`:
   - `exterior_lejos`: cámara `t + (2, 14, -46)`, mira a `t + (0, 11, 0)`, FOV 60;
   - `terraza`: desde la terraza (radio 7,3, ángulo 198°, y = 15 + 1,8) mirando a (-95, 30, -40);
   - `borde`: cámara (26, suelo + 1,9, -34) mirando a (58, 24, -84).
   Comparar con `montanas_*_despues.png` (carácter, no silueta exacta, ver §1.1).
3. Presupuesto: +~19k tris (pinos 17,7k + cordón 1,2k; el terreno sigue en 14.112), +2 a 4 draw calls, 0 texturas nuevas.

---

## §2 Escalera de caracol (TowerBuilder)

Renders: `escalera_{pb,p1,arranque,subiendo,union,union_frente}_{antes,despues,comparar}.png`, hechos con `--culling` (caras de
un solo lado, como en Unity). FBX de referencia en `Art/Models/WHA/Entorno/`: `SM_EscalonCaracol` (14 tris), `SM_Balaustre` (72),
`SM_PilarBaranda` (50) y `SM_MensulaPiedra` (30). Se arma por código en `TowerBuilder` (una malla por piso, un draw call), no con
instancias: los FBX sirven para comparar la forma.

Qué cambia: la rampa lisa de adoquín con baranda maciza pasa a ser una escalera de piedra con nariz de madera, una zanca curva,
balaustres torneados, pilares con perilla en el arranque y la llegada, y ménsulas de piedra contra el muro.
**Lo que se pisa no cambia**: el collider sigue siendo `RampMesh(f)` tal cual (la misma rampa, la misma baranda de piedra).
`RampY` y `RampClear` no cambian.

### §2.1 Collider y malla visual separados

En `Build`, cambiar `Solid(root, $"TowerRamp_{f}", RampMesh(f), material)` por un método nuevo
`SolidWithCollider(root, $"TowerRamp_{f}", StairMesh(f), RampMesh(f), material)`:
el `MeshFilter`/`MeshRenderer` llevan `StairMesh(f)` y el `MeshCollider` lleva `RampMesh(f)` (las dos con `MapBuilder.SaveMesh`).
Mismo `Breakable` y mismos flags estáticos que `Solid`. Devuelve los tris de la malla visual.

`Breakable` corta la malla visual y, al primer corte, pasa a chocar con esa malla cortada («lo que se ve es lo que choca»).
Después de un corte se camina sobre los escalones (contrahuella de 0,18 m): revisar en PlayMode que el jugador los suba.

### §2.2 `StairMesh(int floor)`: geometría

Constantes nuevas (con comentario de origen a esta spec):

```csharp
public const int StairSteps = 28;                    // contrahuella 5/28 = 0,179 m; huella ~0,55 m en el medio
private const float StairSoffit = 0.5f;              // losa: 0,5 m bajo la linea de la rampa, como hoy
private const float RailRadius = RampInner - 0.04f;  // baranda donde estaba la de piedra (4,02..4,10): el collider coincide
private const float RailHeight = 0.9f;
private const float StringerIn = RailRadius - 0.08f, StringerOut = RailRadius + 0.08f, StringerTop = 0.16f;
private const float StairInner = StringerOut;        // los escalones arrancan en la cara de la zanca
private const float NoseOut = 0.035f, NoseIn = 0.07f, NoseHeight = 0.06f;
private const int BracketEvery = 4;                  // ménsula cada 4 escalones (en k % 4 == 2)
private static readonly Vector2[] BracketTiers = { new(0.42f, 0.16f), new(0.30f, 0.14f), new(0.18f, 0.14f) }; // (vuelo, alto)
private const float BracketHalfWidth = 0.19f;
// Perfil torneado (fraccion de alto, radio), 6 lados:
private static readonly Vector2[] BalusterProfile = { new(0f, 0.042f), new(0.10f, 0.026f), new(0.32f, 0.022f), new(0.42f, 0.040f), new(0.54f, 0.022f), new(0.88f, 0.020f), new(1f, 0.034f) };
```

Con `base = floor * FloorHeight`, `da = RampTurn / StairSteps`, `rampY(a) = base + FloorHeight * a / RampTurn` (a relativo a
`RampStart[floor]`), `tread(k) = base + FloorHeight * (k + 0.5) / StairSteps + 0.02` y
`soffit(a) = rampY(a) + 0.02 - StairSoffit`, con piso `base - FloorThickness` si `floor > 0` (en el arranque la losa se pega al
cielorraso de abajo y no cuelga). Todas las caras son de un solo lado: entre paréntesis, hacia dónde miran.

1. **Escalones** `k = 0..27` (de `a0 = k*da` a `a1 = a0 + da`), `SetDetail(Stone)`, color `StoneA`/`StoneB` alternado por
   escalón (`Jitter` 0,05 como hoy):
   - huella en `tread(k)`, de `StairInner` a `RampOuter` (arriba);
   - contrahuella en `a0`, de `tread(k-1)` (o `soffit(a0)` si k = 0) a `tread(k)` (hacia atrás, ángulo decreciente);
   - losa de `StringerIn` a `RampOuter` siguiendo `soffit` (abajo), color `StoneB * 0.85`.
2. **Nariz de madera** por escalón: caja curva de `StairInner` a `RampOuter - 0.02`, de `a0 - NoseOut/rm` a `a0 + NoseIn/rm` (rad,
   `rm` = radio medio), alto `tread(k) - NoseHeight + 0.012` a `tread(k) + 0.012`; `ClearDetail()`, color `WoodFloor`. Sin la cara
   contra el muro.
3. **Zanca** en 56 tramos (de a medio escalón): tapa de `StringerIn` a `StringerOut` en `min(rampY + 0.02 + StringerTop, base + FloorHeight)`
   (arriba; no asoma por el hueco del piso de arriba), cara interior en `StringerIn` de `soffit` a la tapa (hacia el centro,
   `StoneB * 0.85`) y cara exterior en `StringerOut` de la huella a la tapa (hacia afuera, `StoneB * 0.92`). `SetDetail(Stone)`.
   Tapa del arranque en ángulo 0 (hacia atrás).
4. **Cierre de la llegada** (el hueco de hoy): cara en `RampTurn` de `soffit(RampTurn)` a `base + FloorHeight`, de `StringerIn` a
   `RampOuter` (hacia adelante, ángulo creciente), `StoneB * 0.85`. Y una tira en `StairInner` entre el último escalón y el piso
   (hacia el centro). Hoy desde abajo se ve el cielo por ahí (`escalera_union_*`): la cara de abajo de `RampMesh` mira para
   arriba y no hay tapa al final. El collider no cambia: el arreglo es visual.
5. **Ménsulas** en `k % 4 == 2`, centradas en el escalón: 3 hiladas apiladas desde `soffit(ac) + 0.04` hacia abajo; cada una es
   una caja curva de `RampOuter - vuelo` a `RampOuter + 0.04`, media apertura `BracketHalfWidth / RampOuter` rad (×0,82 en cada
   hilada). `StoneA`, `SetDetail(Stone)`, sin cara contra el muro.
6. **Balaustres**, uno por escalón para `k = 1..26` mientras `a < 0,97 * RampTurn - 2°`: en `Polar(RailRadius, (k + 0.5) * da)`,
   torneados con `BalusterProfile` (6 lados, sin tapas) de `rampY + 0.02 + StringerTop` a `rampY + 0.02 + RailHeight - 0.06`.
   `WoodFloorB`, `ClearDetail()`.
7. **Pilares** en `0,5 * da` (desde el piso) y en `0,97 * RampTurn - 0,3 * da` (desde `tread(27)`): prisma cuadrado de 0,18 m
   hasta `rampY + 0.02 + RailHeight + 0.18`, sombrerete de 0,24 × 0,06 m y perilla torneada (perfil (0, 0,03) (0,35, 0,07)
   (0,7, 0,06) (1, 0)) de 0,18 m. `WoodDark`.
8. **Pasamanos** de 0 a `0,97 * RampTurn` en tramos de medio escalón: sección de `RailRadius ± 0.065` por
   `rampY + 0.02 + RailHeight - 0.07 .. + 0.03` (tapa, fondo, cara interior y exterior). `WoodFloor`.

Prototipo: 3.400 tris por piso, 10.212 los tres (hoy 1.602): +8,6k tris, el mismo draw call por piso, ninguna textura nueva.

### §2.3 Verificación en PC1

1. Compilación limpia y EditMode en verde (no cambia nada que testeen: `RampY`, `RampClear`, `FloorHole` siguen iguales).
2. `HarnessPlaySmoke`. En PlayMode, subir y bajar los tres pisos (se pisa la rampa invisible: los pies pueden quedar hasta 9 cm
   por encima o por debajo de la huella, no se nota en primera persona). Romper un escalón con Wall Breaker y seguir subiendo.
3. `HarnessArtCapture`: `torre_pb` y `torre_p1` contra `escalera_pb_despues.png` / `escalera_p1_despues.png`. Agregar las vistas
   `union` (cámara `Polar(2.2, 125°, 1.5)`, mira a `Polar(5.0, 178°, 4.7)`) y `arranque` (`Polar(1.6, 250°, 1.6)` →
   `Polar(4.9, 60°, 1.6)`), relativas al origen de la torre.

---

## §3 Interior (aprobado por Tamara el 2026-12-07)

Renders: `interior_{pb,p1,ventana,techo,solera,p2}_{antes,despues,comparar}.png` (con `--culling`; el después ya trae la
escalera de §2). Constantes en el bloque «item 3: interior» de `torre_entorno.py`. Resumen para PC1:

1. **Revoque** (`WallMesh`, cara interior): color `(0.93, 0.87, 0.74)` con `Jitter` ≤ 0,015 (sin damero InnerA/InnerB) y
   `SetDetail(Plaster)`. La geometría no cambia.
2. **Zócalo** (nuevo, en `TrimMesh`): por cara del polígono y por piso, caja de 0,45 m de alto y 0,07 m de vuelo (`StoneB`,
   `Stone`) + moldura de 0,04 × 0,10 m (`StoneA`). No en la puerta ni en las caras sobre el hueco (51°..190° en pisos 1 y 2).
3. **Tablas** (`FloorMesh`, pisos 0-2): cada gajo se corta en tablas de 0,40 m (juntas en x local) y largos de 2,4 m con la
   junta corrida 0,83·k por tabla; tres tonos (`WoodFloor` ×1, ×0,92, ×1,07), `Planks`. ~1.100 tris por piso (hoy 144).
4. **Techos** (`BeamsMesh` para los techos de los pisos 0, 1 y 2): las mismas 6 vigas radiales y el anillo de 12, más una solera
   por cara contra el muro (0,22 × 0,14 m, `WoodFloorB`, no sobre el hueco) y un canecillo de dos piezas bajo cada viga que llega al
   muro (0,22 × 0,42 × 0,5 m y 0,20 × 0,12 × 0,3 m, `WoodDark`).
5. **Ventanas** (donde ya van cortinas, `RampClear`): alféizar de piedra (ancho del hueco + 0,14 m por lado, 0,08 m de alto,
   0,14 m de fondo: 0,10 dentro del vano y 0,04 hacia adentro, `StoneA`), dintel de madera adentro (+0,2 m por lado, 0,18 m de
   alto, 0,04 m de vuelo) y jambas de 0,1 × 0,04 m (`WoodDark`). Igual en las saeteras. **Nada del marco sobresale más de 0,04 m
   de la cara del muro**: las cortinas de `Curtains` (barral, remates y paños) arrancan a 0,045 m y no se tocan
   (`interior_cortina_*`).

Costo: +~5,8k tris en total (pisos +2,8k, remates +3k), sin texturas nuevas, sin colliders nuevos (todo `Visual`).
