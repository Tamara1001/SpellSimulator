# fisica-romper2 — torre destruible, nivel 1 (solo la cáscara)

Aprobado por Tamara (2026-12-08). Va **después de fisica-romper1**. Compilado fuera de Unity contra HEAD 8d017362 (ya trae fisica-suelo2)
+ fisica-romper1: Runtime, Editor (con el smoke de romper1 y romper2) y Tests EditMode OK. **Necesita regenerar el mapa (MapBuilder.Build) y Build.**

## Qué cambia
- **El muro se parte en dos mitades** (en `TowerBuilder`):
  - `TowerWall`: la mitad de adentro. Lleva el revoque, la mitad interior de jambas y dinteles, el talud y una **cara de fondo** de piedra oscura a 6,1 m
    (`MidRadius`), que solo se ve cuando la cáscara pierde sillares. **No se rompe.**
  - `TowerShell`: la mitad de afuera. Lleva la cara de sillares, la mitad exterior de jambas y dinteles y la cara de afuera del parapeto (almenas).
- **Se rompe** con un crush o con un piedrazo desde afuera: un hueco de 0,5 a 1 m que saca sillares y deja ver el fondo.
  Saltan sillares beige del `DebrisPool` compartido. El techo (`TowerRoof`) también puede perder tejas, y saltan tejas.
  Se rearma a los 2 minutos o con el reinicio (mismo `Regrowth` y `MeshBreaker`) y se sincroniza en red igual que los cortes de siempre.
- **Solo se corta lo que se ve** (opción nueva `Breakable.VisualOnly`): la colisión queda en las cajas macizas del muro (`TowerWallSolid_*`, de todo el espesor) y en el collider del techo.
  - **Un golpe no recocina ningún collider:** el costo de recocinado en la torre es 0.
  - **El corte no puede atravesar el muro ni tocar las rampas.** Entre la cara de fondo (6,1 m) y la rampa (5,75 m) queda muro macizo; lo verifica un test.
  - En vez de partir el muro en tramos de 2 m: con el corte visual no hay collider que recocinar, así que los tramos no hacían falta y no suman draw calls.
- **No se tocan:**
  - pisos, rampas, terraza (`TowerTop`) y el muro de adentro, que dejan de llevar `Breakable` (antes el crush los agujereaba de lado a lado);
  - además, `MeshBreaker` los saltea por nombre, así que valen también en una escena sin regenerar;
  - la puerta y el interior, que no se tocan;
  - el cristal de la terraza, que sigue igual;
  - 1,6 m alrededor de libros y portales (igual que antes).
- **Piedrazo desde adentro:** no rompe. La normal tiene que mirar hacia afuera y el punto tiene que estar más allá del radio interior.
  Un crush lanzado adentro, pegado al muro, puede alcanzar la cáscara desde adentro: se ve el hueco afuera, pero el muro sigue entero.
- **Draw calls:**
  - suma 1 (`TowerShell`);
  - `TowerWall`, los 4 pisos, las 3 rampas y `TowerTop` pasan a tener **batching estático** (comparten material), lo que debería bajar varios draw calls;
  - el techo pierde el batching estático, pero tiene su propio material, así que no suma.
- **Con arte-mapa:** cambian las firmas internas `WallMesh(shell)` y `TopMesh(shell)`, el final de `PlaceSolid` (static en vez de Breakable) y el de `BuildRoof`.
  No cambia ninguna medida ni ningún color existente. Si arte-mapa tiene cambios pendientes en `TowerBuilder.cs`, `instalar.cjs` lo detecta y frena.

## Archivos (origen → destino)
| Origen (`Logs/tanda/fisica-romper2/`) | Destino (`Assets/_Project/`) |
|---|---|
| `Editor/Map/TowerBuilder.cs` | `Editor/Map/TowerBuilder.cs` |
| `Scripts/World/Breakable.cs` | `Scripts/World/Breakable.cs` (`VisualOnly`) |
| `Scripts/World/MeshBreaker.cs` | `Scripts/World/MeshBreaker.cs` (versión de romper1 + protección de la torre + sillares y tejas) |
| `Scripts/World/StructureBreak.cs` | `Scripts/World/StructureBreak.cs` (versión de romper1 + torre) |
| `Scripts/World/StructureBreakMath.cs` | `Scripts/World/StructureBreakMath.cs` (versión de romper1 + torre) |
| `Tests/EditMode/StructureBreakMathTests.cs` | `Tests/EditMode/StructureBreakMathTests.cs` (7 tests) |
| `Tests/EditMode/TowerShellTests.cs` (nuevo, 4 tests) | `Tests/EditMode/TowerShellTests.cs` |
| `smoke_edits.cjs` | `Editor/HarnessPlaySmoke.cs`: los cambios del smoke están en la lista de abajo |

Cambios del smoke:
- `TowerWallPoint()` apunta a la cáscara;
- el chequeo del corte repartido en frames usa una cabaña (la cáscara no recocina);
- bloque nuevo «Torre destruible nivel 1».

Instalar desde la raíz: `node Logs/tanda/fisica-romper2/instalar.cjs`. Verifica que esté romper1 y que `TowerBuilder.cs` y `Breakable.cs` no hayan cambiado desde 8d017362.
**Después:** regenerar el mapa (MapBuilder.Build), guardar la escena y recién ahí correr el smoke. Sin regenerar, fallan los chequeos de corte de la torre (lo avisan).

Nota: el `compilar.mjs` de romper1 se corrigió porque `GroundImpact` ya está en HEAD; ahora se reemplaza en lugar de sumarse.

## Mensaje de commit
```
Física: torre destruible nivel 1 (la cáscara pierde sillares y el techo tejas; pisos y rampas no se rompen)

El muro se parte en TowerWall (mitad de adentro, no se rompe, con cara de fondo) y TowerShell (mitad de afuera). La
cáscara y el techo se cortan solo en lo visual (Breakable.VisualOnly): sin recocinar colliders y sin poder atravesar
el muro. Pisos, rampas, terraza y muro de adentro sin Breakable y con batching estático. Sillares y tejas del
DebrisPool. Tests (TowerShellTests, StructureBreakMathTests) y chequeo en el smoke (fisica-romper2).

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## Chequeos para la PC1
1. Compila sin errores. Tests EditMode verdes: `TowerShellTests` (4), `StructureBreakMathTests` (7) y `TowerWallSolidTests`, que no cambia.
2. Después de regenerar el mapa, `HarnessPlaySmoke` en verde. Tienen que pasar:
   - «torre nivel 1» con 0 piezas protegidas rompibles, cajas del muro enteras, rampas con collider, piedrazo desde adentro no y desde afuera sí, y reinicio;
   - «Wall Breaker abre un hueco en la pared de la torre»;
   - «corte repartido en frames», que ahora usa la cabaña;
   - «estructuras», de romper1.
   También `HarnessVrTower`: muro macizo y techo con colisión.
3. A mano en PC:
   - tirar una roca de tierra contra la torre desde afuera: hueco con fondo oscuro y sillares;
   - contra el techo: le faltan tejas;
   - un crush en el piso de la torre o en una rampa: no pasa nada;
   - el hueco no deja ver el interior;
   - a los 2 minutos se cierra.
4. **Mediciones (PC y Quest, misma vista desde afuera de la torre):**
   - **Draw calls / batches** (Stats o Frame Debugger) antes y después de instalar y regenerar. Esperado: igual o menos (batching estático de pisos, rampas, muro y terraza; +1 cáscara).
   - **Costo del golpe** (`PhysicsProbe` `[Fisica] BreakableCut`) contra la cáscara y contra el techo. No hay recocinado, así que es solo sacar triángulos. Objetivo en Quest: < 3 ms.
     `ColliderAssign` no tiene que aparecer para la torre.
   - `DebrisPool.ActiveCount` máximo después de 5 golpes seguidos: queda en el tope (32 Quest / 64 PC).
   - Si en Quest aparecen caras negras o parpadeo en pisos y rampas con el batching estático, anotarlo: se vuelve atrás solo ese flag en `PlaceSolid`.
