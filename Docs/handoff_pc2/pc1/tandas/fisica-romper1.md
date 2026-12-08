# fisica-romper1 — estructuras que se rompen de un golpe (destrucción D)

Tamara aprobó el plan (`fisica-romper1-plan.md`) y sumó **los puestos del bazar y el santuario**. Compilado fuera de Unity contra HEAD 506964d5
(posterior a 6a7e951e) + fisica-suelo2: Runtime, Editor (con el smoke editado) y Tests EditMode OK. **No necesita Build. Va después de fisica-suelo2.**

## Qué hace
- Una **roca del hechizo de tierra** o una **piedra suelta de 30 kg o más** (perfil `Piedra`) que pega con impulso ≥ 600 contra una estructura blanco
  abre un hueco de 0,5 a 1 m en el punto del golpe (el mismo corte `MeshBreaker` del crush: red, rearmado a los 120 s y reinicio sin cambios).
- **Blancos:** `Struct_Cabin_*`, `Struct_Crag_*`, `Struct_StoneCircle`, `Struct_Shrine` y la malla `Frame` de cada puesto del bazar (`Restocker/<puesto>/Frame`;
  al cargar la escena se le agrega `Breakable`, sin tocar `MapRestocker` ni la escena).
- **Escombros** del `DebrisPool` (tope de siempre): tablas y revoque en cabañas y puestos, piedras color roca en peñascos, menhires y santuario,
  más polvo (`Puffs`).
- **Protecciones:** nunca la torre, tutoriales, altar de reciclaje, Archivo, campos ni otras estructuras (si una rompible que no es blanco
  queda dentro del hueco, no se rompe nada); nunca una cara de piso o techo plano (normal |y| > 0,7); nada a menos de radio + 1,2 m (en planta)
  del jugador; nada a menos de radio + 0,45 m de un hueco de `DisplayStock` (vale también para el crush, en `MeshBreaker.Break`);
  1,6 m alrededor de libros y portales como siempre. En red decide el anfitrión.
- Limitación conocida: en los puestos los colliders son primitivas hermanas de `Frame`; el hueco se ve pero esos colliders siguen
  (se puede seguir chocando con el mostrador). No se toca la tienda.

## Archivos (origen → destino)
| Origen (`Logs/tanda/fisica-romper1/`) | Destino (`Assets/_Project/`) |
|---|---|
| `Scripts/World/StructureBreakMath.cs` (nuevo) | `Scripts/World/StructureBreakMath.cs` |
| `Scripts/World/StructureBreak.cs` (nuevo) | `Scripts/World/StructureBreak.cs` |
| `Scripts/World/MeshBreaker.cs` | `Scripts/World/MeshBreaker.cs` (estilo de escombros + exhibidores) |
| `Scripts/World/DisplayStock.cs` | `Scripts/World/DisplayStock.cs` (`Slots` de solo lectura) |
| `Scripts/Reactions/GroundImpact.cs` | `Scripts/Reactions/GroundImpact.cs` (reemplaza el de suelo2: también rompe estructuras) |
| `Tests/EditMode/StructureBreakMathTests.cs` (nuevo, 5 tests) | `Tests/EditMode/StructureBreakMathTests.cs` |
| `smoke_edits.cjs` | inserta en `Editor/HarnessPlaySmoke.cs` el bloque «Estructuras que se rompen de un golpe» antes de «Grimorio» |

Instalar desde la raíz: `node Logs/tanda/fisica-romper1/instalar.cjs` (verifica que suelo2 esté y que nada cambió desde 6a7e951e).

## Mensaje de commit
```
Física: estructuras que se rompen de un golpe (cabañas, peñascos, menhires, santuario y puestos del bazar)

Una roca de tierra o una piedra de 30 kg o más que pega fuerte abre un hueco con MeshBreaker y suelta tablas o
piedras del DebrisPool. Nunca torre, tutoriales, altar, pisos, cerca del jugador ni de los exhibidores de las
tiendas. StructureBreakMath + tests y chequeo en el smoke (fisica-romper1).

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## Chequeos para la PC1
1. Compila sin errores; tests EditMode verdes (`StructureBreakMathTests`, 5).
2. `HarnessPlaySmoke`: el chequeo «estructuras» en verde: hueco en `Struct_Cabin_1`, por el piso no, otra rompible no, exhibidor entero, reinicio rearma.
   Si dice «puesto sin Breakable», la malla del puesto no es legible o tiene batching estático: anotarlo (la tienda igual anda).
3. A mano (PC): tirar una roca de tierra contra una cabaña y contra un puesto del bazar → hueco y tablas; contra la torre → nada.
   Agarrar algo de un exhibidor después del golpe: repone igual.
4. **Mediciones (PhysicsProbe, en PC y en Quest):** `BreakableCut` (corte + cocinado del collider) por golpe en una cabaña y en un puesto.
   Objetivo Quest: < 8 ms por golpe. Si pasa de 10 ms, activar `DeferColliderBake` en `Breakable` (job) y volver a medir.
   Anotar también `DebrisPool.ActiveCount` máximo tras 5 golpes seguidos (debe quedar en el tope, 32 Quest / 64 PC).
