# Tanda 20 · `mapa-nexo20` — Mapa del valle ilustrado + 3 tableros más

Sesión grimorio (PC2), 2026-12-09. Pedido de Tamara: el mapa del Nexo estaba muy pobre (aclaraciones tontas, estética pobre,
portales con su nombre de código). Plan de 5 líneas aprobado («Excelente») y pedido extra: 2 o 3 mapas más en puntos clave, cada uno
con su cruz roja «Estás aquí».

**Necesita Build** (el tablero lo genera `MapBuilder.Build` → `MapTowerMap.Build`). Sin Play en PC2. Compilado fuera de Unity contra
`origin/main` 44c63f42 (fetch hecho): Runtime, Editor, Tests EditMode y el RunCommand **OK**.

## Qué cambia

**Estilo (cartografía ilustrada sobre pergamino):**
- Pergamino con borde quemado y envejecido, recuadro doble de tinta, doble filete entre el mapa y la columna.
- Valle, loma de la torre, lago y arroyo: lavados de acuarela con contorno de tinta y olitas en el lago.
- Montañas de grabado (ladera sombreada + rayas), bosquecitos donde crecen árboles de verdad, caminos punteados.
- Rosa de los vientos de 8 puntas (el norte en rojo).
- Título «El Valle» en una cinta roja. Todos los textos en **Lora** (`UiFonts.Book`).
- Se conservan el marco de madera, los postes y el alero.

**Zonas:** sello de lacre del color de la zona con el número en Lora. La leyenda usa el mismo sello.

**Portales:** el rombo se va.
- **En el mapa:** medallón oscuro con aro dorado y el **sigilo** del portal en dorado, el mismo glifo grabado en sus anillos y en su escalón. Sale de `portals.json` y de las plantillas del diccionario de glifos.
- **En la leyenda:** su **código completo** (sigilo + signos) en glifos dorados, y el nombre. Ya no aparece el nombre de código.

**Textos que se van:**
- «El mapa no teletransporta», «Código: …», «Portal:» y «Portales (cruzalos para viajar)».
- Los carteles «Apuntá… / Clic… / Tab…».
- En `WorldZones.json`: «El portal está ahí: cruzalo para viajar.» en los 5 portales.

En reposo la columna queda **vacía**. Al apuntar se ve solo el nombre (en su color) y el uso. «Vos estás aquí» pasa a ser una
**cruz roja** con «*Estás aquí*».

**Varios tableros, un solo generador:**
- `MapTowerMap.Build` arma el tablero del Nexo y los de `MapBoardSites.All` con el mismo `BuildBoard`. Todos son iguales salvo la cruz.
- Las mallas (marco + pintura, sellos, sigilos, leyenda) se guardan una vez y se comparten.
- Cada tablero tiene su `TowerMap` (apuntar, leyenda, Tab = vista completa) y su `MapStageHighlighter`.

## Dónde van los tableros (según el flujo del mapa)

| Tablero (objeto) | Pie (x, z) | Se lee desde («Estás aquí») | Por qué ahí |
|---|---|---|---|
| `TowerMap` (Nexo) | (3.6, −2.4) = `SpawnRules.MapBoard` | Spawn (0, −6) | El de siempre, en el cruce de caminos donde arranca todo. Conserva el nombre (smoke, línea base). |
| `TowerMap_TowerExit` | (2.6, 8.0) | (0, 7.2), frente a la puerta | Lo primero al salir de la torre-tutorial (puerta al sur): a la izquierda, a 2 m del muro, antes de bajar al Nexo. |
| `TowerMap_Lake` | (−16.5, −8.0) | (−15.8, −11.6), sobre el camino | Sobre el camino Nexo → orilla este del lago (el ramal oeste): del lado norte, a 3,7 m del camino y a 1,3 radios del lago (en seco). |
| `TowerMap_Archive` | (−2.6, −36.2) | (0.6, −37.4), donde termina la columna | Llegada al Archivo, el segundo centro del valle: junto al arco norte, a 10 m del centro (fuera de la rotonda r 9 y lejos del entrenamiento). |

Cuentas hechas a mano con `ValleyShape.Paths`:
- Todos quedan a ≥ 3,4 m del camino más cercano (pide > 2,0) y a ≤ 4,2 m (así `CanPlantTree` da falso y no crece un árbol encima).
- Están fuera de la torre (el de la salida, a 8,4 m del centro; pide > 7,6) y a ≥ 10 m entre sí.
- El «cruce de caminos» del pedido es el Nexo mismo, que ya tenía tablero.

## Archivos (en `Logs/tanda/mapa-nexo20/`)

| Archivo | Va a |
|---|---|
| `MapTowerMap.cs` | `Assets/_Project/Editor/Map/MapTowerMap.cs` (reemplaza) |
| `MapStructures.MapGlyphs.cs` | `Assets/_Project/Editor/Map/` (nuevo partial: expone `PortalCodeStrokes`; no toca `MapStructures.cs`) |
| `TowerMap.cs` | `Assets/_Project/Scripts/World/Map/TowerMap.cs` (reemplaza; API pública igual) |
| `MapBoardSites.cs` | `Assets/_Project/Scripts/World/Map/` (nuevo, lógica pura) |
| `tests/MapBoardSitesTests.cs` | `Assets/_Project/Tests/EditMode/` (nuevo) |
| `WorldZones.json` | `Assets/_Project/Data/WorldZones.json` (reemplaza: solo saca la frase de los portales) |
| `smoke.patch` | `git apply Logs/tanda/mapa-nexo20/smoke.patch` (aplica sobre HEAD, origin/main y el disco actual) |
| `MapaNexo.RunCommand.cs` | RunCommand de capturas para PC1 (no se instala) |
| `compilar.mjs` | `node Logs/tanda/mapa-nexo20/compilar.mjs <scratch> --head` (compila todo fuera de Unity) |

Los `.cs` nuevos (`MapStructures.MapGlyphs.cs`, `MapBoardSites.cs`, `MapBoardSitesTests.cs`) no traen `.meta`: los crea Unity al importar.

## Pasos (coordinador)

1. Copiar los archivos de la tabla y aplicar `smoke.patch`.
2. Compilación limpia y tests EditMode: `MapBoardSitesTests` (4) y `TowerMapTests` (sin cambios; siguen valiendo).
3. **Build** (`MapBuilder.Build`). Se reescribe `Data/MapBaseline.json`: aparecen las jerarquías de los 3 tableros nuevos y cambian
   los hijos del del Nexo (sin «Vos estás aquí» ni el título viejo; con `Here`, `YouAreHere`, `North`). Commitearlo con la escena.
   Los ajustes manuales del tablero viejo en `MapOverrides.json` (si los hubiera) siguen por nombre: los del Nexo valen igual.
4. Smoke (PC1). Chequeos nuevos o cambiados:
   - «mapa-nexo20: tableros del mapa 4/4 (en su lugar, completos, con «Estás aquí»)»;
   - «sin ayuda en reposo y títulos en Lora»;
   - el de «no teletransporta» ahora habla de símbolos.
   - El tablero del Nexo se busca por nombre (`TowerMap`), ya no con `FindFirstObjectByType`.
5. Capturas (PC1, después del Build, en Play o en Edit): correr `MapaNexo.RunCommand.cs`.
   - Deja en `Docs/Capturas/` una imagen por tablero, `mapa_<tablero>.png`, más `mapa_nexo_portal.png`, `mapa_nexo_zona.png` y `mapa_nexo_dibujo.png`.
   - Log: `[Mapa] tableros 4/4 … info en reposo='' …`.

## Verificación hecha en PC2

- Compilación fuera de Unity de Runtime + Editor (con el smoke parcheado) + Tests + RunCommand: **OK**.
- Corredor de tests por reflexión, fuera de Unity:
  - pasan `ElPrimero_EsElDelNexo…`, `Outward_…` y la separación entre tableros;
  - lo que llama a código nativo de Unity (alturas del terreno, `LoadResolvedZones`) da «ECall» fuera del Editor: queda para los EditMode de PC1.
- **No verificado** (necesita Build/Play):
  - que ningún tablero choque con algo que arma `MapStructures` (puestos, faroles) cerca del arco norte del Archivo o del camino del lago;
  - la lectura real de los glifos a 1–2 m. Las capturas lo muestran.

## Riesgos

- Si un tablero nuevo choca con algo, se mueve solo su punto en `MapBoardSites.All` (y su test lo vuelve a validar). El generador no cambia.
- Glifos del mapa: trazo de 2,6 mm sobre un medallón de ~4,4 cm. Si en VR se leen finos, subir `GlyphLineMap` en `MapTowerMap`.

## CHANGELOG (propuesta)

> **Mapa del valle ilustrado y tres tableros más (mapa-nexo20).**
> - El mapa del Nexo pasa a ser cartografía sobre pergamino: borde envejecido, tinta, montañas sombreadas, caminos punteados, rosa de los vientos y título en cinta, todo en Lora.
> - Las zonas son sellos de lacre numerados. Los portales muestran su sigilo dorado (el mismo de sus anillos) y, en la leyenda, su código de glifos.
> - Se fueron los textos de ayuda («el mapa no teletransporta», código, «cruzalos para viajar», «Apuntá…»): en reposo no hay texto y al apuntar se ve solo el nombre y el uso.
> - Hay tres tableros más, del mismo generador: salida de la torre, camino del lago y llegada al Archivo. Cada uno tiene su cruz roja «Estás aquí» (`MapBoardSites`).

Commit sugerido: `Mapa del valle ilustrado con glifos de portal y tres tableros más (mapa-nexo20)`
