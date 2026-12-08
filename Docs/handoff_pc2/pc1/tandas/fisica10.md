# Tanda: fisica10 (el disco de vidrio de la terraza se rompe de un piedrazo) · **necesita Build** (junto con la tanda de arte-mapa del disco)

Pedido de Tamara: el disco de cristal nuevo del piso de la terraza tiene que poder romperse de un piedrazo («No te olvides del sistema físico!!!»).
- El disco lo arma arte-mapa (TerraceGlass, r 3,9 m, piso 2 a 5 m abajo).
- Esta tanda trae el componente, el material «Vidrio» y el chequeo del smoke. Nada está en `Assets/`.

## Qué hace
- **`ImpactBreakable`** (runtime, Reactions) va en el objeto de vidrio.
- **Qué lo rompe** (`GlassBreakMath.ShouldBreak`, con test):
  - un objeto que llega a ≥ 5 m/s con impulso ≥ 6 kg·m/s: una piedra tirada (unos 7 m/s);
  - uno muy pesado aunque venga lento, con ≥ 150 kg·m/s: la roca de tierra de unos 120 kg que cae o rueda encima.
- **Qué no lo rompe:**
  - el jugador (caminar, saltar, caer encima);
  - lo que lleva en la mano o con el movedor;
  - soltar una piedra (unos 4 m/s);
  - un pedregullo;
  - una caja apoyada.
- **Al romperse:**
  - Se apagan su malla, la de sus hijos (el grabado) y sus colliders. No se desactiva el objeto.
  - Salen esquirlas planas de `DebrisPool`: 30 en PC y 14 en Quest (tope del pool 128/64; se congelan quietas y se encogen a los 12 s).
  - Las esquirlas llevan el mismo material y color con alfa, repartidas en espiral áurea sobre el disco, y salen hacia afuera del golpe.
  - Suenan dos golpes `impactGlass_heavy` de Kenney.
  - Lo que lo rompió sigue de largo hacia abajo.
- **Jugador encima:**
  - Lo que se busca: jugadores con caja hasta 2,2 m sobre el disco.
  - Quedan con `Health.Invulnerable` hasta 0,8 s después de aterrizar (tope 5 s). Solo se toca si no lo eran ya.
  - Por qué hace falta: la gravedad del jugador es -15, así que 5 m dan unos 12,2 m/s y 15 de daño (umbral 10 m/s).
  - No aparecen esquirlas a menos de 0,7 m de ellos.
- **Reinicio del mundo:** entero, visible y sólido. Las esquirlas las borra el pool.
- **Material «Vidrio»** (`MapGlass.Profile()`, crea `Data/Materials/Vidrio.asset` si falta):
  - no arde, no se moja, se hunde;
  - **no es `fracturable` por exposición**: si lo fuera, `Shatter` lo partiría en losas gigantes de n³ cubos. El golpe lo maneja `ImpactBreakable`.
  - Consecuencia: el signo Crush no lo rompe; una roca de tierra que cae, sí.
- **`MapGlass.MakeBreakable(go)`** (Editor) agrega ElementReactive + Vidrio (con `tintRenderer` apagado: el disco tiene 2 submallas, cristal y grabado dorado, y el tinte del ElementReactive pintaría `_BaseColor` del cristal en las dos), ImpactBreakable y un AudioSource 3D con los clips. Es idempotente. **arte-mapa lo llama** en su armado del disco (ya se lo pasé).
- No se sincroniza en red: el duelo no tiene la torre.

## Instalar (origen → destino)
`node Logs/tanda/fisica10/instalar.cjs` (desde la raíz). Copia 4 archivos nuevos y pega el chequeo del smoke antes del bloque `// --- KI-183`. No pisa lo que ya existe y es idempotente: lo probé dos veces sobre una copia.
- `fisica10/Scripts/Reactions/GlassBreakMath.cs` → `Assets/_Project/Scripts/Reactions/`
- `fisica10/Scripts/Reactions/ImpactBreakable.cs` → `Assets/_Project/Scripts/Reactions/`
- `fisica10/Tests/EditMode/GlassBreakMathTests.cs` → `Assets/_Project/Tests/EditMode/`
- `fisica10/Editor/Map/MapGlass.cs` → `Assets/_Project/Editor/Map/`
- `fisica10/smoke_vidrio.cs.txt` → pegado en `HarnessPlaySmoke.cs`

**Orden:** antes o junto con la tanda de arte-mapa del disco, porque su código llama a `MapGlass`. Después, Build del mapa para que el disco quede con el componente y se cree `Vidrio.asset`.

## Chequeos
1. Compilación: Runtime, Editor y Tests compilan bien fuera de Unity sobre fisica9 + info4 (`node Logs/tanda/fisica10/compilar.mjs <scratch>` con `HPS` e `INFO4` como en fisica9).
2. EditMode: `GlassBreakMathTests`, 4 tests: piedra sí / soltada no / pedregullo no; roca de tierra sí; esquirlas dentro del disco; velocidad de salida.
3. Smoke, a ×4 de tiempo, línea esperada: «vidrio de la terraza: … (encontrado True, pisar/saltar entero True, piedra rompe True, esquirlas > 0, jugadores encima ≥ 1, cayó > 3 m, vida X→X, vuelve True)».
   - Si **encontrado False**: el disco no tiene `ImpactBreakable` (falta la llamada de arte-mapa o el Build).
   - Si **piedra rompe False**: avisame. Puede ser que el collider del disco sea trigger o que la piedra lo atraviese.
   - Si **cayó** < 3 m: el jugador no estaba sobre el agujero. Avisame el número.
4. A mano (Tamara): tirar una piedra al disco desde la terraza con el jugador encima; caminar y saltar sobre el disco.

## Docs
- `Docs/CHANGELOG.md`: «- Vidrio rompible (fisica10): el disco del piso de la terraza se rompe con una piedra tirada o la roca de tierra (no al pisarlo ni saltar), suelta esquirlas del DebrisPool con sonido de vidrio, quien está encima cae al piso 2 sin daño y vuelve con el reinicio. Material Vidrio.»
- `Docs/GAME_DESIGN.md` (objetos del mundo), si hay lista: «Disco de vidrio de la terraza: se rompe de un piedrazo; caés al piso 2 sin daño.»

## Mensaje de commit
```
Física: el disco de vidrio de la terraza se rompe de un piedrazo

ImpactBreakable: lo rompe un objeto rapido con impulso (piedra tirada) o uno muy pesado (roca
de tierra), nunca el jugador ni lo que lleva. Apaga malla y colliders, suelta esquirlas planas del
DebrisPool (30 PC / 14 Quest) con sonido de vidrio, el jugador que estaba encima cae sin daño y
el reinicio del mundo lo deja entero. GlassBreakMath con tests, perfil Vidrio y MapGlass para el
armado del mapa. Chequeo nuevo en el smoke.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
