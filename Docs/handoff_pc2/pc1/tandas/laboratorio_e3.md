# Tanda «laboratorio E3»: commit del código del laboratorio v7 + smoke (la escena ya está, SIN Build)

Plan: Docs/LABORATORIO_V7_PLAN.md (§2b paridad con el v6, §3 planta, §4 estaciones). Elegido por Tamara: escritorio B, atril alto B,
vista previa A; solo los objetos del campo se mueven (los muebles quedan fijos).

## Estado (2026-12-08)
- La tanda 4 hizo el Build con E3 en el árbol: la escena (be33f1b2) ya tiene el laboratorio v7 y las mallas `Art/Generated/Lab7_*`.
- El código de E3 **ya está en Assets** y es exactamente el final: comparado con `Logs/tanda/laboratorio_e3/e3_codigo.patch` y `MapLab.V7.cs` (+ `.meta`), idénticos.
- Falta solo el parche del smoke, que **no** está aplicado (`HarnessPlaySmoke.cs` = HEAD).
- Compila fuera de Unity contra el HEAD de hoy (c3732994) con `node Logs/tanda/laboratorio_e3/compilar.mjs <scratch> --head`: Runtime, Editor y Tests **OK**.

## Qué hace el código
`MapLab` ya no arma la consola v6 (dos alas + atril del medio + pantalla). En su lugar, `MapLab.V7.cs` (nuevo) arma, con los FBX de 9c7d88c0:
- **Escritorio izquierdo** (`LabDesk_Seal`):
  - **todas** las fichas de sigilos y de signos (`LabGlyphGrid`, se eligen tocándolas);
  - receta ◀ ▶, cantidad 0-4, papel ◀ ▶, tinta (3), anillo (hueco) ◀ ▶ y «Reiniciar sello».
- **Escritorio derecho** (`LabDesk_Field`):
  - objetos P / 1-4, «Borrar dibujo» y los 8 atajos;
  - + Caja / + Viento / + Fuego, «Limpiar efectos», «Borrar elegido», «Borrar todo» y «Reiniciar entorno».
- **Atril alto** (`LabEasel`): el lienzo de siempre.
- **Vista previa** (`LabPreview`): «Vas a lanzar» y LANZAR.
- **Paneles de atrás:** `LabPanel_Advanced` (10 variables) y `LabPanel_Environment` (11), con flechas ◀ ▶ por toque.
- **Toque:** todos los botones llevan `LabPokeButton` (dedo en VR, clic en PC).

Se mantienen igual el banco (`LabSealBench`), el campo, el spawner, viento, fuego, mediciones, lentes, el cartel y la pista.
La pérgola, la pizarra de resultados, la tarjeta de glifo y agarrar papel y cajas con la mano van en **E3b**.

## Archivos del commit
- `Assets/_Project/Editor/Map/MapLab.V7.cs` (+ `.meta`): nuevo.
- `Assets/_Project/Editor/Map/MapLab.cs`: `partial`, `Build` llama a `BenchV7`, el foco de luz apunta a la vista previa.
- `Assets/_Project/Editor/Map/WhaProps.cs`: `LoadPieces/BakePieces/PiecesMesh` con filtro de piezas y `WhaProps.Lab`.
- `Assets/_Project/Scripts/Lab/LabControl.cs`: `Nudge(dir)`.
- `Assets/_Project/Scripts/Lab/LabStepperRow.cs`: modo «control» (las flechas mueven un `LabControl`).
- `Assets/_Project/Scripts/Lab/LabGlyphGrid.cs`: `ConfigureLayout(columnas, paso, lado, touch)`; con `touch` cada celda lleva `LabPokeButton`.
- `Assets/_Project/Editor/HarnessPlaySmoke.cs`: `Logs/tanda/laboratorio_e3/laboratorio_e3_smoke.patch` (3 hunks). Reemplaza los 3 chequeos que hoy fallan:
  - «laboratorio v6: alas sin paginas…» pasa a **«laboratorio v7»**, que verifica:
    - que no haya páginas ni placas de lentes;
    - que existan `LabDesk_Seal`, `LabDesk_Field`, `LabEasel` y `LabPreview`;
    - `LabPanel_Advanced` con 10 controles y `LabPanel_Environment` con 11;
    - que haya ≥ 40 `LabPokeButton`;
    - que un toque simulado en `LabCtl_Env_WindSpeed_Plus` suba el viento (después lo devuelve).
  - «laboratorio v2: N/N controles enlazados»: el mínimo pasa de 24 a **21** (10 + 11; lo demás pasó a botones y fichas).
  - «perilla con la muñeca» (`CheckKnobWristTwist`): **se saca la llamada**, porque ya no hay perillas (el método muerto se borra en E6).
- `Docs/LABORATORIO_V7_PLAN.md`: dónde quedó cada variable.

## Pasos (un chequeo por cosa)
1. `git apply Logs/tanda/laboratorio_e3/laboratorio_e3_smoke.patch`. Aplica sobre el árbol de hoy; si falla, avisame y lo regenero.
2. Compilación limpia en Unity.
3. **Smoke**, una vez. Esperado:
   - `laboratorio v7: … True, N botones por toque y ▶ por toque sube el viento (True)`;
   - `laboratorio v2: 21/21 controles enlazados`;
   - ya no aparece «perilla con la muñeca».
   Si falla otro chequeo del laboratorio (LANZAR, atajos, atril, objetos del campo, Borrar todo, Limpiar efectos), pasame la línea.
4. **Capturas** del v7, sin Play: el RunCommand de abajo, una sola vez. Mandámelas antes de mostrárselas a Tamara.

```csharp
using UnityEngine;
using UnityEditor;
internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult result)
    {
        var benchGo = GameObject.Find("LabBench");
        if (benchGo == null) { result.LogError("no hay LabBench en la escena"); return; }
        Transform b = benchGo.transform;
        System.Func<float, float, float, Vector3> P = (x, y, z) => b.TransformPoint(new Vector3(x, y, z));
        var shots = new (string name, Vector3 pos, Vector3 look)[]
        {
            ("1_jugador",    P(0f, 1.65f, -0.05f), P(0f, 1.0f, 1.5f)),
            ("2_atras",      P(0f, 2.3f, -2.6f),   P(0f, 0.9f, 0.6f)),
            ("3_aerea",      P(0f, 6f, -1f),       P(0f, 0f, 1.2f)),
            ("4_esc_sello",  P(-0.15f, 1.55f, 0f), P(-0.78f, 0.95f, 0.1f)),
            ("5_esc_campo",  P(0.15f, 1.55f, 0f),  P(0.78f, 0.95f, 0.1f)),
            ("6_atril_alto", P(0.2f, 1.65f, 0f),   P(1.4f, 1.4f, 0.62f)),
            ("7_paneles",    P(0f, 1.6f, 0.3f),    P(0f, 1.2f, -1.15f)),
            ("8_pista",      P(0f, 1.65f, 0f),     P(0f, 0.8f, 8f)),
        };
        foreach (var s in shots)
        {
            string path = SpellSimulator.EditorTools.HarnessCapture.Capture($"Docs/Capturas/lab_v7_e3_{s.name}.png", s.pos, s.look, 1280, 720, 60f);
            result.Log(path);
        }
    }
}
```

## Commit
Pathspec exacto. `HarnessPlaySmoke.cs` hoy es igual a HEAD más mi parche, así que puede ir por pathspec. Si para entonces tiene cambios de otra sesión, en lugar de pathspec: `git apply --cached` del parche.
```bash
git add -- Assets/_Project/Editor/Map/MapLab.V7.cs Assets/_Project/Editor/Map/MapLab.V7.cs.meta Assets/_Project/Editor/Map/MapLab.cs Assets/_Project/Editor/Map/WhaProps.cs Assets/_Project/Scripts/Lab/LabControl.cs Assets/_Project/Scripts/Lab/LabStepperRow.cs Assets/_Project/Scripts/Lab/LabGlyphGrid.cs Assets/_Project/Editor/HarnessPlaySmoke.cs Docs/LABORATORIO_V7_PLAN.md Docs/Capturas/lab_v7_e3_*.png
git diff --cached --stat     # verificar: solo esos archivos (HarnessPlaySmoke.cs con ~40 líneas)
git commit -F <mensaje>
```
La escena y las mallas `Lab7_*` ya entraron en be33f1b2: no van en este commit.

Mensaje:
```
Laboratorio v7 (E3): escritorios, atril alto, vista previa y paneles por toque

Código del laboratorio v7 cuya escena ya se generó en be33f1b2. La consola
v6 (dos alas y atril) se reemplaza por los muebles elegidos por Tamara:
escritorio boticario a cada lado (izquierdo: todos los sigilos y signos,
receta, cantidad, papel, tinta, anillo y reiniciar; derecho: objetos del
campo, los 8 atajos, agregar, borrar y reiniciar), atril alto con el lienzo
de siempre, vista previa al frente con LANZAR y dos paneles de pie atrás
con flechas ◀ ▶. Todos los botones se aprietan con el dedo en VR
(LabPokeButton) y con clic en PC; las mismas funciones que el v6.
LabControl.Nudge, LabStepperRow en modo control, LabGlyphGrid con celdas por
toque y WhaProps con filtro de piezas. Smoke: chequeo del v7 en lugar de
las alas, 21 controles enlazados y sin el chequeo de la perilla.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## Build del mapa
**No** (ya se hizo en la tanda 4). Sin push (lo hace el coordinador).
