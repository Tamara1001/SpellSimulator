# Tanda arte-mapa4: terraza de cristal (disco rompible, faroles, araña, banderines, baranda torneada)

**Necesita Build del mapa: sí.** Base: HEAD 7abaed86.
**Va junto con fisica10 y altura5, o después de las dos** (instalar fisica10 antes o en la misma tanda: `TowerTerrace` llama a `MapGlass.MakeBreakable`). `TowerTerrace` usa `TerraceRules.CenterGateAngle/CenterGateHalfArc`, y el parche de `MapTutorial` está hecho sobre `Logs/tanda/altura5/MapTutorial.cs`.
**La rotura es de física (fisica10)**, ver §3.

## Qué y por qué
Tamara: «Me encanta el piso de cristal y las decoraciones!». El coordinador aprobó el disco central de cristal con círculo dorado, los faroles en los 10 postes, la arañita, la baranda torneada y los banderines.
- **Losa con agujero** (`TowerBuilder`): la losa de la terraza tiene un agujero de r 3,9 (`TerraceGlassRadius`), cara de arriba y de abajo, con el canto en piedra. Quedan 0,2 m de piedra bajo la baranda interior.
  - Las 6 vigas radiales del cielorraso del piso 2 ahora arrancan en el borde del agujero. Antes cruzaban el centro: se habrían visto a través del cristal, y quien cae las habría atravesado (son visuales, sin collider).
- **Disco de cristal `TerraceGlass`** (bajo `Tower`): prisma de 40 lados, de 8 cm de espesor, con la cara de arriba 1 cm bajo la losa (no hay escalón).
  - Material nuevo `Assets/_Project/Materials/TerraceGlass.mat` (URP Lit transparente, alfa 0,24, liso). Se crea una sola vez desde el código.
  - Collider sólido: MeshCollider convexo de 10 cm.
  - El grabado dorado va en la submalla 1, con el material del mapa: dos aros, 8 marcas y una estrella de 8 puntas, en HDR leve. Al romperse se apaga junto con el cristal.
  - Lo rodea un aro de bronce fino (`TerraceGlass_Frame`) que tapa la junta con la piedra.
- **Rotura:** `MapGlass.MakeBreakable(disco)` de fisica10. Sin pre-fractura: las esquirlas salen del DebrisPool.
- **Baranda interior torneada** (`Terrace_RailTurned`):
  - Balaustres cada 0,24 m, pasamanos con tapa, zócalo y pilares con perilla de bronce en las puntas.
  - Deja libres la boca de la escalera (146–181°) y el paso al centro de altura5 (261–279°).
  - En `MapTutorial`, `Tutorial_TerraceRailIn` queda solo con los colliders: mismos tramos, la misma altura de 2,2 m y el mismo hueco.
- **Faroles** (`Terrace_Lanterns`): una linterna de Coco (modelo WHA) en cada uno de los 10 postes.
  - Cuelga de una ménsula de hierro con tornapunta, voluta y aro, y una cadena corta.
  - El vidrio es HDR y no lleva luz propia: diez luces serían caras en Quest.
  - La base queda a 2,86 m de la terraza, sobre los carteles de altura4 y el salto.
- **Arañita de velas** (`Terrace_Chandelier`) sobre el centro, colgada del cielorraso de la terraza (aro dorado del techo, y + 3,4).
  - Tiene florón, vara, aro de bronce con 8 brazos y velas encendidas, cuenco, perilla y cadenitas. Lo más bajo queda a 2,82 m.
  - Lleva una luz puntual cálida (`Terrace_ChandelierLight`: rango 7, intensidad 1,6, sin sombras). Es la única luz nueva.
- **Banderines** (`Terrace_Pennants`): 10 cuerdas que van del nudo de la araña a la ménsula de cada poste, con panza.
  - Los triangulitos son de dos caras, en rojo, crema, verde agua y mostaza.
  - La punta más baja queda a unos 2,95 m.
- Nada de lo colgado tiene collider ni baja de 2,8 m.
- **Aparición:** queda como hoy (variante A).
- **El paso al centro** lo hizo altura en altura5: hueco en 270° ± 9° y la barrera de luz `TerraceCenterGate`, que se abre al agacharse y saltar. No agregué compuerta propia.

## Archivos
| Origen | Destino |
|---|---|
| `Logs/tanda/arte-mapa4/TowerTerrace.cs` (nuevo; Unity crea el .meta) | `Assets/_Project/Editor/Map/TowerTerrace.cs` |
| `Logs/tanda/arte-mapa4/losa_agujero.patch` | `TowerBuilder.cs`: `TerraceGlassRadius`, agujero en `FloorMesh` y vigas del piso 2 en `BeamsMesh` |
| `Logs/tanda/arte-mapa4/baranda_mapbuilder.patch` | `MapTutorial.cs` (sobre altura5): `Rails(null, …)` en la baranda interior. `MapBuilder.cs`: llama a `TowerTerrace.Build(map.Find("Tower"), lit)` justo después de `TowerBuilder.Build` |
| `Logs/tanda/arte-mapa4/capturas.RunCommand.cs` | (no se instala) capturas y registro |

Orden: fisica10 (`node Logs/tanda/fisica10/instalar.cjs`) y altura5 (sus copias), después `git apply Logs/tanda/arte-mapa4/losa_agujero.patch Logs/tanda/arte-mapa4/baranda_mapbuilder.patch`, después copiar `TowerTerrace.cs`.
- Probado con `git apply` sobre una copia con `altura5/MapTutorial.cs`: aplican juntos.
- El ancla en `MapBuilder` es otra que la de `towerdecor_mapbuilder.patch` (arte-mapa2), así que no chocan. Ese parche ya no aplica: `TowerDecor.Build(lit);` ya está en el árbol de trabajo.

## Compilación (sin Unity)
Probé con el rsp actual de `SpellSimulator.Editor` (Library/Bee). Sustituí `TowerBuilder`, `MapTutorial` (altura5 + parche) y `MapBuilder` parcheados, y agregué `TowerTerrace`, los fuentes de altura5 (`TerraceRules`, `TerraceCenterBarrier`, `TowerTutorial`, `VrTutorialTexts`) y los de fisica10 (`MapGlass`, `ImpactBreakable`, `GlassBreakMath`).
- **Cero errores en mis archivos.**
- Los que quedan son ajenos: el Runtime.dll de Library está viejo frente a otras sesiones (`HarnessPlaySmoke`, `HarnessHeldBook`, `HarnessGripMatrix`…). También `MapBuilder` del árbol nombra `TowerDecor`, `MapBoats`, `MapWindToys` y `MapTowerJoints`, que no están en ese rsp viejo.
- El script de capturas compila con el stub de `IRunCommand`.

## 3. La rotura (fisica10, de física)
`TowerTerrace.Glass` llama a `MapGlass.MakeBreakable(go)` con el disco ya armado (malla + collider sólido en el mismo objeto, grabado en la submalla 1). Eso agrega:
- ElementReactive con el perfil Vidrio: lo crea MapGlass en el Build, no hay .asset a mano;
- ImpactBreakable;
- el sonido de vidrio.

Saqué mis 30 piezas pre-rotas y el FracturedProp para que no haya dos sistemas.
- Lo rompe una piedra tirada (≥ 5 m/s y ≥ 6 kg·m/s) o la roca de tierra (≥ 150 kg·m/s). El jugador y lo que lleva en la mano, no.
- Al romperse se apaga el renderer (cristal y grabado juntos) y salen esquirlas del DebrisPool con el material del cristal.
- Quien está encima cae al piso 2 sin daño y el cristal vuelve con el reinicio.
- El collider es un MeshCollider convexo de 20 lados y 10 cm, no un Box (así no asoma fuera del disco). ImpactBreakable toma cualquier Collider sólido.
- Ojo, para tutoriales: en el piso 2, debajo del cristal, están sus estaciones (r 2,3–3,2). Quien cae puede caer sobre ellas.

## Capturas (después del Build)
`Logs/tanda/arte-mapa4/capturas.RunCommand.cs`, con `Sufijo = "antes"` antes del Build y `"despues"` después, en `Docs/Capturas/arte_mapa4/`.
- Registra lo que encuentra: collider del cristal, si tiene ElementReactive, ImpactBreakable y AudioSource, qué piso pega un rayo en r 0, 2 y 3,6, y la barrera del centro.
- También registra lo más bajo de faroles, araña y banderines sobre la terraza (tiene que dar ≥ 2,8) y sus tris.
- Vistas: spawn (prende TutorialActive un momento para que salga la barrera), el paso del centro, el cristal de cerca, la araña y los faroles, el cristal desde el piso 2 mirando arriba y la torre de afuera desde lo alto.

## Pruebas sugeridas
- `HarnessTerraceReach` y el chequeo de altura5 en `HarnessVrTower` tienen que seguir en PASS: los colliders de la baranda son los mismos.
- El chequeo «vidrio de la terraza» de fisica10 en `HarnessPlaySmoke` tiene que dar encontrado True, piedra rompe True y cayó > 3 m.
- En Play: caminar y saltar sobre el cristal no lo rompe; una piedra tirada sí; se cae al piso 2 sin daño y el reinicio lo deja entero.

## Commit (propuesto)
```
Terraza de cristal: disco rompible con círculo dorado, faroles en los postes, araña, banderines y baranda torneada

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
Pathspec: `Assets/_Project/Editor/Map/TowerTerrace.cs Assets/_Project/Editor/Map/TowerTerrace.cs.meta Assets/_Project/Editor/Map/TowerBuilder.cs Assets/_Project/Editor/Map/MapTutorial.cs Assets/_Project/Editor/Map/MapBuilder.cs Assets/_Project/Materials/TerraceGlass.mat Assets/_Project/Materials/TerraceGlass.mat.meta` (más la escena y las mallas del Build, como siempre).
CHANGELOG (una línea): «Terraza de la torre: disco central de cristal con grabado dorado (se rompe con fisica10), faroles de Coco en los 10 postes, arañita de velas, banderines y baranda interior torneada; losa con agujero y vigas del piso 2 que no lo cruzan (arte-mapa4).»
