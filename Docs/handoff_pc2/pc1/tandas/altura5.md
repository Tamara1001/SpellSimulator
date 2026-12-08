# Tanda altura5: paso al centro de cristal que se libera al agacharse y saltar, y salto con el stick hacia arriba

> **ENTREGA COMO PARCHE (2026-12-08): `Logs/tanda/altura5/altura5.patch`.** Es un `git diff` contra HEAD 6218ba99 con `arte-mapa4b.patch` ya aplicado. Incluye altura4: carteles en postes, `git rm` de `TutorialBypassZone.cs` y su .meta, y `TerraceCardTests.cs`. Además trae altura5 completa: barrera del centro, `TerraceCenterBarrier.cs`, `TerraceCenterTests.cs` y los 2 chequeos de `HarnessVrTower`. En CRLF, como los otros parches; los avisos de «trailing whitespace» son los CR.
> Orden, verificado en una copia de los archivos de HEAD: `git apply Logs/tanda/arte-mapa4b/arte-mapa4b.patch` → `git apply --check Logs/tanda/altura5/altura5.patch` (OK) → `git apply Logs/tanda/altura5/altura5.patch` → `git apply Logs/tanda/arte-mapa4/baranda_mapbuilder.patch`. El resultado es idéntico byte a byte a las copias de `altura5/`. HEAD + 4b + altura5 compila OK fuera de Unity (Runtime, Editor y Tests). Unity crea los .meta de los 3 .cs nuevos. **No copiar archivos enteros:** usar el parche.

**Necesita Build del mapa: sí** (la barrera y el hueco de la baranda los arma `MapTutorial`).
Base: HEAD 7abaed86. Va **después de altura2 y altura4, o junto con ellas**: las copias de altura5 de `MapTutorial`, `TowerTutorial`, `VrTutorialTexts` y `HarnessVrTower` ya las incluyen.
**El texto del salto** («[Stick der.] arriba · Saltar») tiene que entrar **junto con la tanda manos3 de vr-manos (aprobada) o después**; ahí la A pasa a recargar tinta. Si su código no está en la tanda, dejar ese cartel en «[A] · Saltar» (una línea de `VrTutorialTexts.cs`).

> **Actualizado (2026-12-08):** las copias se rearmaron sobre **HEAD c3732994 + `arte-mapa4b.patch`** (sin contrapeso ni piedra de la puerta). Los cambios de altura4 y altura5 se volvieron a aplicar como reemplazos exactos, y el diff contra HEAD de cada archivo tiene solo hunks míos: `MapTutorial`, `TowerTutorial` (sin pasillo de VR, barrera del centro), `VrTutorialTexts` (2 líneas), `HarnessVrTower` (2 chequeos al final) y `TerraceRules`. **Orden: aplicar primero arte-mapa4b y después copiar altura5** (la copia de `MapTutorial` ya trae lo de 4b). Después va `arte-mapa4/baranda_mapbuilder.patch`, que aplica limpio sobre la copia nueva. Compila OK (Runtime, Editor y Tests) con HEAD + 4b + altura5. **altura4 queda reemplazada por altura5:** de altura4 solo se usan `TerraceCardTests.cs` y el `git rm` de `TutorialBypassZone`.

## Qué y por qué
Tamara aprobó el piso de cristal de la terraza (lo arma arte-mapa), con la aparición donde está hoy. Su idea: el acceso al disco central de cristal **se libera cuando el jugador terminó agacharse y saltar**.
- **Hueco:** la baranda interior (`Tutorial_TerraceRailIn`) deja un paso en **270° ± 9°** (r 4,1, ~1,29 m). Está después del muro (325°) y antes de la reja (195°), sobre el camino. Constantes `TerraceRules.CenterGateAngle` y `CenterGateHalfArc`.
- **Barrera** (`TerraceCenterGate`, bajo TutorialActive): 9 barrotes de luz (color Magic, sin luces reales) y un BoxCollider de 2,2 m. Componente `World/TerraceCenterBarrier`.
  - Al abrirse, el collider se apaga en el acto.
  - Los barrotes se hunden en el piso (escala Y) y un aro de luz sube 2,2 m y se agranda. Dura 1,1 s, con curva `TerraceRules.CenterOpenEase`, sin allocations.
  - Cerrar es instantáneo.
- **Lógica** (`TerraceRules.CenterOpen`): fuera del tutorial siempre está abierta (TutorialActive está apagado). Durante el tutorial se abre cuando se agachó y saltó en esa vuelta, o en una anterior.
  - Queda guardado en PlayerPrefs (`TowerTutorial.TerraceLearnedKey = "tutorial.terrace"`), que se escribe una sola vez al completar las dos acciones.
  - Al rearmar el tutorial (`Begin`), la reja de la rampa vuelve, pero el paso al centro queda abierto si ya lo aprendió, sin repetir el efecto.
- **Salto VR:** el cartel `Note_Tutorial_Jump` dice «[Stick der.] arriba · Saltar / Pasá sobre el muro».
- Coordinado con **arte-mapa**: el hueco, la zona libre en la entrada (270°, r 3,5-4,6), el cristal caminable y los nombres de las mallas de la barrera («Bars», «Ring»), por si las embellece.

## Archivos
| Origen (fuera de Assets) | Destino |
|---|---|
| `Logs/tanda/altura5/TerraceRules.cs` | `Assets/_Project/Scripts/World/Map/TerraceRules.cs` |
| `Logs/tanda/altura5/TerraceCenterBarrier.cs` (nuevo, Unity crea el .meta) | `Assets/_Project/Scripts/World/TerraceCenterBarrier.cs` |
| `Logs/tanda/altura5/TowerTutorial.cs` (incluye altura4) | `Assets/_Project/Scripts/World/TowerTutorial.cs` |
| `Logs/tanda/altura5/VrTutorialTexts.cs` (incluye altura4) | `Assets/_Project/Scripts/World/VrTutorialTexts.cs` |
| `Logs/tanda/altura5/MapTutorial.cs` (incluye altura4) | `Assets/_Project/Editor/Map/MapTutorial.cs` |
| `Logs/tanda/altura5/HarnessVrTower.cs` (incluye altura2 y altura4) | `Assets/_Project/Editor/HarnessVrTower.cs` |
| `Logs/tanda/altura5/TerraceCenterTests.cs` (nuevo) | `Assets/_Project/Tests/EditMode/TerraceCenterTests.cs` |

Si altura4 entra en la misma tanda, copiar directamente las versiones de altura5 de esos cuatro archivos. Lo demás de altura4 (`TerraceCardTests.cs`, el `git rm` de `TutorialBypassZone`) sigue como dice `altura4.md`.
El parche de tutoriales-torre **aplica limpio** encima de `altura5/MapTutorial.cs` y `altura5/VrTutorialTexts.cs` (probado con `git apply --check`).

## Compilación (sin Unity)
`node Logs/tanda/altura5_compilar.mjs <scratch>` (instala altura2, altura4 y altura5). Runtime OK. El Editor da los mismos 2 errores ajenos que en altura4 (`HarnessPlaySmoke` usa `GrimoireScreen.Pause`, que el rework del grimorio sin commitear sacó). Con esa línea salvada en una copia descartable, **Runtime, Editor y Tests compilan OK**.

## Pruebas (después del Build)
- EditMode, filtro `TerraceCenterTests|TerraceRulesTests|TerraceCardTests|TowerWallSolidTests|VrRigMathTests`.
- `HarnessVrTower`, chequeo nuevo «terraza: paso al centro de cristal cerrado al empezar, se abre con efecto al agacharse y saltar y queda abierto al rearmar». Pone `TerraceLearned` en false, rearma, marca agacharse y saltar, espera 1,5 s, vuelve a rearmar y restaura el valor guardado en PlayerPrefs.
- `HarnessTerraceReach`: tiene que seguir en PASS. El centro es un callejón sin salida (la baranda lo cierra en el resto de la vuelta) y la barrera está puesta mientras se inunda.
- Smoke: «tutorial: la barrera encierra la torre y la palanca saltea» sigue verde.
- Captura (opcional): desde (r 6; 285°) mirando a 270°, antes y 0,5 s después de `MarkTerraceDone(true, true)`, para ver el efecto.

## Docs (sumar en esta tanda)
- CHANGELOG, entrada nueva arriba: `## 2026-12-07 — Terraza: el paso al centro de cristal se libera al agacharse y saltar; salto VR con el stick hacia arriba en el cartel`. Texto: «La baranda interior de la terraza tiene un paso en 270° que tapa una barrera de luz mientras dura el tutorial. Al agacharse y saltar, los barrotes se hunden y sube un aro de luz; queda abierta para siempre (PlayerPrefs `tutorial.terrace`). El cartel de saltar de VR dice “[Stick der.] arriba”. Tests `TerraceCenterTests` y chequeo en `HarnessVrTower`.»
- `Docs/Torre/00_resumen.md` (si describe la terraza): sumar el paso al centro de cristal.
- `Docs/GAME_DESIGN.md`, fila de saltar en VR: la cambia vr-manos con su código (es dueña del input).

## Commit
```
Terraza: el paso al centro de cristal se libera al agacharse y saltar

Un hueco en la baranda interior (270°) lo tapa una barrera de luz mientras dura
el tutorial; al agacharse y saltar los barrotes se hunden y sube un aro de luz,
y queda abierto (PlayerPrefs). El cartel de saltar de VR pasa al stick derecho
hacia arriba.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
Pathspec: `Assets/_Project/Scripts/World/Map/TerraceRules.cs Assets/_Project/Scripts/World/TerraceCenterBarrier.cs Assets/_Project/Scripts/World/TerraceCenterBarrier.cs.meta Assets/_Project/Scripts/World/TowerTutorial.cs Assets/_Project/Scripts/World/VrTutorialTexts.cs Assets/_Project/Editor/Map/MapTutorial.cs Assets/_Project/Editor/HarnessVrTower.cs Assets/_Project/Tests/EditMode/TerraceCenterTests.cs Assets/_Project/Tests/EditMode/TerraceCenterTests.cs.meta` + mi hunk de `Docs/CHANGELOG.md` (y la escena si el Build es de esta tanda).
