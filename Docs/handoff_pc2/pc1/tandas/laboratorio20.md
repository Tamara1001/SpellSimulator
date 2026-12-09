# Tanda 20 «laboratorio20»: laboratorio intuitivo (PLAN, esperando aprobación de Tamara)

Base: main 2d9a2e7b (v7 = E3 1327e34d + B8 + flechas Nunito e5465139). Se mantienen la mecánica, las variables, el campo y la pista. Cambian la disposición y la lectura.

## Qué falla hoy y por qué (medido en MapLab.V7.cs)
- **Paneles a la espalda:** el avanzado y el del entorno están en z = −1,15 m, detrás del jugador. Al tocarlos no ve el campo.
- **Brillo sobre el lienzo:** hay un foco `LabLight_Screen` (intensidad 2,4) que apunta justo a la vista previa y la lava. Además, el lienzo de dibujo está en otro mueble (atril a la derecha, x = 1,4 m), así que lo que dibujás y lo que vas a lanzar quedan separados.
- **◀ ▶, selección, texto y LANZAR:**
  - ◀ ▶ no dicen qué cambian;
  - lo elegido se marca con un aro fino;
  - el texto mide ~1 cm y es fino;
  - LANZAR es un hongo de ~7 cm del color del mueble.

## Propuesta
1. **Todo en un arco al frente, nada atrás.** Semicírculo de radio ~0,85 m (se alcanza en VR sin caminar y se ve entero en PC):
   - de izquierda a derecha: atril con grimorio, Sello (glifos y cantidad), **lienzo central**, Campo (objetos y efectos), Entorno;
   - lo avanzado va plegado en el mismo arco, detrás de un botón «Avanzado ▾» (cerrado de entrada: menos cosas para quien empieza);
   - el campo de prueba queda detrás del arco, siempre a la vista.
2. **Un solo lienzo grande al centro** (~0,7 m, a 1,25 m de alto, poco inclinado), donde se dibuja:
   - debajo, una franja con el hechizo en palabras simples: «Fuego · cono · 2 signos → empuja», que se actualiza con cada cambio;
   - se saca el foco que lo encandila: luz ambiente pareja y pergamino mate.
3. **Controles legibles:**
   - **− / +** con íconos grandes y una barra que se llena, con el valor y la unidad («Viento: 3 m/s»);
   - un rótulo en palabras arriba de cada control;
   - Nunito Black, oscuro sobre crema, letra mínima ~2,2 cm (se lee a 0,8 m en el Quest).
4. **Un solo lenguaje de «elegido»:**
   - elegido = relleno de color + la tecla queda hundida + ✓;
   - no elegido = solo contorno;
   - cantidad 0-4 = fichas numeradas, la activa encendida.
5. **LANZAR grande:** botón redondo de ~14 cm, rojo y dorado, al centro bajo el lienzo. Late suave cuando el sello está listo y queda apagado, con el motivo escrito, cuando falta algo.
6. **Vista previa inmediata:**
   - cada cambio dibuja un «fantasma» en el campo: contorno del papel, flecha del viento, zona del fuego;
   - la franja del hechizo se actualiza en el momento, sin lanzar.
7. **Guía de 3 pasos:** «① Elegí glifos → ② Dibujá o ajustá → ③ Lanzá», con números grandes sobre cada zona. Se enciende el paso en el que estás.
8. **Atril con el grimorio:** se usa el mismo grimorio del jugador, no una copia. Al acercarse al atril, el libro se apoya ahí abierto en «Glifos».
   - Opcional: un botón «Probar» en cada página de glifo, que lo elige en el laboratorio.

**PC y VR:** todo es tocable con el dedo (LabPokeButton) y con clic. El arco cabe en la vista sin girar la cabeza más de ±60°.

**Quest:**
- una luz de tiempo real menos (se va el foco);
- menos TMP (se juntan rótulos);
- los muebles reutilizan los FBX de E2, solo cambiados de lugar.

## Etapas (cada una: compilación offline en la PC2; Build, un smoke y capturas en la PC1)
- **L20a:**
  - el arco, el lienzo central único y sin foco;
  - los paneles pasan adelante, con «Avanzado» plegado;
  - el smoke «laboratorio v7» pasa a «laboratorio v20»: nada detrás del jugador y todos los controles a menos de ±60° y menos de 1 m.
- **L20b:** − / + con barra, «elegido» claro, texto grande y LANZAR nuevo.
- **L20c:** fantasmas en el campo, franja del hechizo en vivo y guía de 3 pasos.
- **L20d:** atril con el grimorio (+ «Probar», si Tamara lo quiere).

## Para que decida Tamara
1. ¿Dibujar en el lienzo central (el atril de la derecha desaparece) o mantener los dos? Propongo uno solo.
2. ¿«Avanzado» plegado de entrada? Propongo que sí.
3. ¿El botón «Probar» en el grimorio, sí o no?

---

# Aprobado (2026-12-09): respuestas de Tamara
1. Se **mantiene el atril alto**, en el arco al frente. Lo que se dibuja ahí se ve también en el centro (franja del hechizo o lienzo central, L20c).
2. «Avanzado» **siempre visible**, sin plegar, dentro del arco y legible.
3. **Sí** al botón «Probar» en el grimorio (L20d).

# L20a: lista para instalar (con Build)
Todo está fuera de Assets, en `Logs/tanda/laboratorio20/`.
Compila fuera de Unity contra HEAD 2d9a2e7b: `node Logs/tanda/laboratorio20/compilar.mjs <scratch> --head` → Runtime, Editor y Tests **OK**.

## Qué cambia
- **Arco al frente, nada detrás** (`LabArcLayout`, lógica pura con test). Rumbo 0° = adelante, + a la derecha, medido desde el punto de pie:
  - vista previa con LANZAR a 0° y 0,75 m (frente a 0,54 m: LANZAR se alcanza sin dar un paso);
  - escritorio del sello a −39° y del campo a +39°, a 1,3 m (frente a 1,0 m: un paso);
  - **tableros de variables alzados detrás de cada escritorio**: «Sello avanzado» sobre el del sello y «Objeto elegido y entorno» sobre el del campo. Están a 1,7 m, con el centro a 1,65 m de alto (el borde de abajo pasa por encima del respaldo del escritorio), siempre visibles. Antes estaban a la espalda, en z = −1,15;
  - atril alto a +84,5° y 1,35 m; lugar reservado para el atril del grimorio a −79,5° (L20d);
  - faroles a ±62° (antes, detrás).
- Los tableros dejan libre la vista del campo: ninguno entra en ±22° del frente (el test exige ±20°).
- Los ángulos salen de buscar el arco más cerrado en que las huellas de los FBX no se pisan con 5 cm de margen (`Logs/tanda/laboratorio20/arco.mjs`).
- **Sin el foco `LabLight_Screen`**, que lavaba el pergamino «Vas a lanzar» (`MapLab.cs`, Lights). Queda una luz de tiempo real menos.
- **No cambia:** las funciones, los nombres de los objetos ni los botones. La repisa de lentes sigue en la entrada (se agarran al llegar).

## Archivos
| Archivo | Cómo se instala |
|---|---|
| `Assets/_Project/Scripts/Lab/LabArcLayout.cs` (nuevo) | `cp Logs/tanda/laboratorio20/LabArcLayout.cs Assets/_Project/Scripts/Lab/` |
| `Assets/_Project/Tests/EditMode/LabArcLayoutTests.cs` (nuevo) | `cp Logs/tanda/laboratorio20/LabArcLayoutTests.cs Assets/_Project/Tests/EditMode/` |
| `Assets/_Project/Editor/Map/MapLab.V7.cs` | `cp Logs/tanda/laboratorio20/MapLab.V7.cs Assets/_Project/Editor/Map/` (la copia salió de HEAD 2d9a2e7b; si en Assets cambió desde entonces, avisame) |
| `Assets/_Project/Editor/Map/MapLab.cs` | `git apply Logs/tanda/laboratorio20/maplab_sin_foco.patch` |
| `Assets/_Project/Editor/HarnessPlaySmoke.cs` | `git apply Logs/tanda/laboratorio20/smoke_l20a.patch` |

Los `.meta` de los dos archivos nuevos los crea Unity al importar. Si un `git apply` falla, no forzar: avisame y regenero el parche.

## Build
**Sí**: `MapBuilder.Build()` (los muebles se mueven).

## Chequeos que corre la PC1 (una vez cada uno)
1. **Compilación limpia.**
2. **EditMode, solo `LabArcLayoutTests`** (4 tests: los muebles no se pisan, nada detrás, LANZAR al alcance y el campo a la vista, punto y rumbo).
3. **Build** y, en el log, `[MapLab] laboratorio en … controles: 21`, sin warnings `[MapLab]` ni `[WhaProps]` nuevos.
4. **Smoke**, una vez. Esperado:
   - nuevo: `laboratorio 20 (L20a): N muebles y botones al frente, 0 detras o fuera del arco (rumbo maximo ~85°), sin foco sobre la vista previa`, con N ≥ 46;
   - siguen verdes `laboratorio v7` y `laboratorio v2: 21/21`.
5. **Capturas** sin Play (RunCommand de abajo). Mandámelas antes de mostrárselas a Tamara.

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
            ("1_jugador",   P(0f, 1.65f, 0f),     P(0f, 1.1f, 1.5f)),
            ("2_arco",      P(0f, 2.2f, -1.6f),   P(0f, 1.0f, 1.0f)),
            ("3_aerea",     P(0f, 5.5f, 0.4f),    P(0f, 0f, 0.6f)),
            ("4_izquierda", P(0f, 1.65f, 0f),     P(-1.1f, 1.3f, 1.2f)),
            ("5_derecha",   P(0f, 1.65f, 0f),     P(1.1f, 1.3f, 1.2f)),
            ("6_atril",     P(0.3f, 1.65f, 0.1f), P(1.35f, 1.4f, 0.13f)),
            ("7_campo",     P(0f, 1.65f, 0f),     P(0f, 0.8f, 8f)),
        };
        foreach (var s in shots)
        {
            string path = SpellSimulator.EditorTools.HarnessCapture.Capture($"Docs/Capturas/lab20a_{s.name}.png", s.pos, s.look, 1280, 720, 70f);
            result.Log(path);
        }
    }
}
```

## Commit
Pathspec. Antes, agregar arriba de `Docs/CHANGELOG.md` la entrada de abajo; el archivo tiene cambios de otras sesiones, así que va por `git add -p` o se agrega solo esa entrada:
```
Assets/_Project/Scripts/Lab/LabArcLayout.cs Assets/_Project/Scripts/Lab/LabArcLayout.cs.meta Assets/_Project/Tests/EditMode/LabArcLayoutTests.cs Assets/_Project/Tests/EditMode/LabArcLayoutTests.cs.meta Assets/_Project/Editor/Map/MapLab.V7.cs Assets/_Project/Editor/Map/MapLab.cs Assets/_Project/Editor/HarnessPlaySmoke.cs Logs/tanda/laboratorio20.md Docs/Capturas/lab20a_*.png
```
La escena y `MapOverrides.json` van con el commit del Build, como siempre.

Entrada del CHANGELOG:
```
## 2026-12-09 — Laboratorio 20 (L20a): todo en un arco al frente, nada a la espalda

- Tamara no entendía el laboratorio: los tableros de variables le quedaban detrás y un foco lavaba la vista previa. Ahora todo está en un arco frente al jugador (`LabArcLayout`, con test): vista previa y LANZAR al frente (al alcance), escritorios a ±39°, los tableros «Sello avanzado» y «Objeto elegido y entorno» alzados detrás de cada escritorio (siempre visibles, sin tapar el campo), atril alto a la derecha y lugar para el grimorio a la izquierda.
- Se saca el foco `LabLight_Screen`. Mismas funciones y nombres; smoke «laboratorio 20 (L20a)». Plan completo en `Logs/tanda/laboratorio20.md` (L20b-L20d en camino).
```

Mensaje:
```
Laboratorio 20 (L20a): todo en un arco al frente, nada a la espalda

Tamara no entendía el laboratorio: los tableros de variables le quedaban
detrás y un foco lavaba la vista previa. LabArcLayout (lógica pura con
test) pone todo en un arco frente al jugador: vista previa con LANZAR al
frente (al alcance), escritorios a ±39°, los tableros avanzado y del
entorno alzados detrás de cada escritorio (sin tapar el campo), el atril
alto a la derecha y lugar para el atril del grimorio a la izquierda. Se
saca el foco LabLight_Screen. Mismas funciones y nombres. Smoke: nuevo
chequeo «laboratorio 20 (L20a)», nada detrás ni fuera del arco.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
Sin push.

---

# L20b: lista para instalar (con Build)
Va encima de L20a, ya commiteado (94bbd6e4). Todo está fuera de Assets, en `Logs/tanda/laboratorio20/l20b/`.
Compila fuera de Unity contra HEAD 0875ed53: `node Logs/tanda/laboratorio20/l20b/compilar.mjs <scratch> --head` → Runtime, Editor y Tests **OK**.

## Qué cambia
- **− / + en vez de ◀ ▶.**
  - Ícono − o + grabado en la tapa (se hunde con ella), con la tapa de color: − terracota y + salvia.
  - En los tableros son un 15 % más grandes.
- **Barra de valor bajo cada lectura** (las 21 de los tableros y las 3 del escritorio del sello): canal oscuro con relleno dorado que crece de izquierda a derecha.
  - Sigue al valor aunque cambie arrastrando, con la rueda o al elegir otro objeto (`LabStepperRow.SetFill`, `LabPokeMath.Fill01`).
- **«Elegido» claro** (cantidad 0-4, tintas y atajos del papel):
  - la tecla elegida **queda hundida** (`LabPokeButton.Latched`);
  - un **marco dorado encendido** rodea el botón y lleva una **tilde** en la esquina (antes era una rayita).
  - En las fichas de glifos, el marco del elegido es más grueso.
- **Textos más grandes y en negrita** (Nunito Bold; en el proyecto no hay Nunito Black):
  - rótulos de botones 0,12 → 0,16-0,17;
  - títulos de fila 0,15 → 0,18;
  - lecturas de los tableros 0,2 → 0,24 y sus rótulos 0,16 → 0,19, ubicados entre el − y el + para no meterse bajo las teclas;
  - números en las teclas 0,32 → 0,42;
  - «Vas a lanzar» 0,2 → 0,24 y el hechizo 0,36 → 0,42.
  - Los rótulos al costado de un botón ya no pisan la tecla.
  - Los anchos están calculados con los textos reales (p. ej. «Hacia adentro / afuera», «Resistente», «Boca abajo»). Si alguno se ve cortado en las capturas, avisame.
- **LANZAR grande** (`LabLaunchCue`, `LabLaunchCueMath` con test):
  - hongo rojo de 14 cm con «LANZAR» en la tapa y collar de latón, sobre el aro del FBX;
  - un **aro dorado alrededor late** (cada 1,6 s) cuando se puede lanzar y queda tenue si no;
  - una **leyenda arriba** dice «Lanza tu dibujo del atril», «Lanza el sello armado», «Esperá un momento» (recarga de 0,6 s) o «No funciona en partidas en red».

## Archivos
| Archivo | Cómo se instala |
|---|---|
| `LabPokeButton.cs`, `LabOptionRow.cs`, `LabStepperRow.cs`, `LabBenchButton.cs`, `LabPokeMath.cs` (Scripts/Lab) y `Editor/Map/MapLab.V7.cs` | `git apply Logs/tanda/laboratorio20/l20b/l20b_codigo.patch` |
| `Assets/_Project/Editor/HarnessPlaySmoke.cs` | `git apply Logs/tanda/laboratorio20/l20b/smoke_l20b.patch` |
| `Assets/_Project/Scripts/Lab/LabLaunchCue.cs` y `LabLaunchCueMath.cs` (nuevos) | `cp Logs/tanda/laboratorio20/l20b/work/LabLaunchCue*.cs Assets/_Project/Scripts/Lab/` |
| `Assets/_Project/Tests/EditMode/LabL20bTests.cs` (nuevo) | `cp Logs/tanda/laboratorio20/l20b/work/LabL20bTests.cs Assets/_Project/Tests/EditMode/` |

Los `.meta` nuevos los crea Unity. Si un `git apply` falla, no forzar: avisame y regenero el parche.

## Build
**Sí** (cambian las teclas, las barras, las marcas, los textos y LANZAR).

## Chequeos que corre la PC1 (una vez cada uno)
1. **Compilación limpia.**
2. **EditMode, solo `LabL20bTests`** (3 tests: barra, estado y leyenda de LANZAR, latido).
3. **Build**: en el log, `controles: 21`, sin warnings `[MapLab]` nuevos.
4. **Smoke**, una vez. Esperado:
   - nuevo: `laboratorio 20 (L20b): N/N barras, K/K opciones elegidas con la tecla hundida, + con icono (True), LANZAR listo (True)`, con N ≥ 24;
   - siguen verdes `laboratorio v7` (▶ por toque sube el viento: ahora es el +), `laboratorio v2: 21/21` y `laboratorio 20 (L20a)`.
5. **Capturas**: el mismo RunCommand de L20a, cambiando el nombre a `lab20b_`. Mandámelas: quiero revisar que ningún texto quede cortado y que LANZAR se vea bien sobre el pedestal.

## Commit
Pathspec:
```
Assets/_Project/Scripts/Lab/LabPokeButton.cs Assets/_Project/Scripts/Lab/LabOptionRow.cs Assets/_Project/Scripts/Lab/LabStepperRow.cs Assets/_Project/Scripts/Lab/LabBenchButton.cs Assets/_Project/Scripts/Lab/LabPokeMath.cs Assets/_Project/Scripts/Lab/LabLaunchCue.cs Assets/_Project/Scripts/Lab/LabLaunchCue.cs.meta Assets/_Project/Scripts/Lab/LabLaunchCueMath.cs Assets/_Project/Scripts/Lab/LabLaunchCueMath.cs.meta Assets/_Project/Tests/EditMode/LabL20bTests.cs Assets/_Project/Tests/EditMode/LabL20bTests.cs.meta Assets/_Project/Editor/Map/MapLab.V7.cs Assets/_Project/Editor/HarnessPlaySmoke.cs Logs/tanda/laboratorio20.md Docs/Capturas/lab20b_*.png
```
Más la entrada del CHANGELOG (solo esa entrada):
```
## 2026-12-09 — Laboratorio 20 (L20b): − / + con barra, «elegido» claro, textos grandes y LANZAR que llama la atención

- Las flechas ◀ ▶ pasan a ser − / + con ícono y tapa de color, con una barra dorada que muestra el valor. La opción elegida queda con la tecla hundida, marco dorado y tilde. Textos más grandes y en negrita.
- LANZAR es un hongo rojo de 14 cm con un aro que late cuando se puede lanzar y una leyenda que dice qué se lanza (dibujo o sello) o por qué no (`LabLaunchCue`). Tests: `LabL20bTests`. Smoke: «laboratorio 20 (L20b)».
```
Mensaje:
```
Laboratorio 20 (L20b): − / + con barra, elegido claro, textos grandes y LANZAR

Para que el laboratorio se entienda sin explicación: las flechas ◀ ▶ son
ahora − / + con ícono y tapa de color, y cada variable tiene una barra
dorada que muestra su valor (LabStepperRow.SetFill, LabPokeMath.Fill01).
La opción elegida queda con la tecla hundida (LabPokeButton.Latched), un
marco dorado y una tilde. Textos más grandes y en negrita. LANZAR es un
hongo rojo de 14 cm con un aro que late cuando se puede lanzar y una
leyenda que dice qué se lanza o por qué no (LabLaunchCue). Tests
LabL20bTests; smoke «laboratorio 20 (L20b)».

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
Sin push.

---

# L20c: lista para instalar (con Build)
Va encima de L20b, ya commiteado (9ca9bd8e). Todo está fuera de Assets, en `Logs/tanda/laboratorio20/l20c/`.
Compila fuera de Unity contra HEAD 9ca9bd8e: `node Logs/tanda/laboratorio20/l20c/compilar.mjs <scratch> --head` → Runtime, Editor y Tests **OK**.

## Qué cambia
- **Tablero central** detrás del pedestal de LANZAR. Es bajo (llega a 1,29 m, inclinado 12°) para no tapar la pista, y mide 0,5 m de ancho para entrar entre los escritorios.
  - **A la izquierda, «Así queda tu sello»**: el espejo del lienzo del atril alto (`LabCanvasMirror`). Lo que dibujás allá, o el sello que arman los controles, se ve acá sin girar la cabeza.
    - Usa la misma instancia de material del lienzo, con su RenderTexture.
    - Cero copias y cero costo por frame (se enlaza una vez y se apaga).
  - **A la derecha, la guía de 3 pasos** (`LabStepGuide`, `LabStepGuideMath`): ① Elegí los glifos → ② Dibujá o ajustá → ③ Tocá LANZAR.
    - Se enciende el disco del paso actual y su texto queda oscuro; los otros quedan apagados.
    - El paso cuenta desde el último lanzamiento: elegir un glifo pasa al 2, y tocar otra variable o el dibujo pasa al 3.
- **Fantasmas del campo** (`LabFieldGhosts`, `LabGhostMath`):
  - una **flecha celeste en el piso** donde aparece el viento, girada con «Viento: dirección» y más larga con más velocidad (0,8-3,2 m);
  - un **aro naranja punteado** donde prende el fuego, del radio de «Fuego: radio de semilla».
  - Se ven antes de agregar viento o fuego, y brillan 1,2 s con cada cambio para que se note qué movió el control.
  - Son solo emisivos: sin sombras ni colliders.

## Archivos
| Archivo | Cómo se instala |
|---|---|
| `Assets/_Project/Editor/Map/MapLab.V7.cs` y `Assets/_Project/Editor/HarnessPlaySmoke.cs` | `git apply Logs/tanda/laboratorio20/l20c/l20c.patch` |
| `Assets/_Project/Scripts/Lab/LabL20cMath.cs`, `LabCanvasMirror.cs`, `LabFieldGhosts.cs`, `LabStepGuide.cs` (nuevos) | `cp Logs/tanda/laboratorio20/l20c/work/{LabL20cMath,LabCanvasMirror,LabFieldGhosts,LabStepGuide}.cs Assets/_Project/Scripts/Lab/` |
| `Assets/_Project/Tests/EditMode/LabL20cTests.cs` (nuevo) | `cp Logs/tanda/laboratorio20/l20c/work/LabL20cTests.cs Assets/_Project/Tests/EditMode/` |

Los `.meta` nuevos los crea Unity. Si `git apply` falla, no forzar: avisame.

## Build
**Sí** (tablero central y fantasmas nuevos en la escena).

## Chequeos que corre la PC1 (una vez cada uno)
1. **Compilación limpia.**
2. **EditMode, solo `LabL20cTests`** (3 tests: largo de la flecha, brillo, paso de la guía).
3. **Build**: sin el warning `[MapLab] el atril alto no tiene lienzo` ni `sin fantasmas`.
4. **Smoke**, una vez. Esperado:
   - nuevo: `laboratorio 20 (L20c): espejo del atril enlazado (True), guia en el paso N, flecha del viento sigue la velocidad (True)`;
   - siguen verdes L20a y L20b. Ojo con L20a: cuenta muebles al frente; el tablero nuevo está al frente, así que no debería cambiar `detras = 0`.
5. **Capturas** `lab20c_*` con el mismo RunCommand. Quiero ver:
   - que el tablero no tape la pista desde la altura de los ojos;
   - que el espejo no salga espejado ni girado respecto del atril;
   - que la flecha y el aro se vean en el campo.

## Commit
Pathspec:
```
Assets/_Project/Editor/Map/MapLab.V7.cs Assets/_Project/Editor/HarnessPlaySmoke.cs Assets/_Project/Scripts/Lab/LabL20cMath.cs Assets/_Project/Scripts/Lab/LabL20cMath.cs.meta Assets/_Project/Scripts/Lab/LabCanvasMirror.cs Assets/_Project/Scripts/Lab/LabCanvasMirror.cs.meta Assets/_Project/Scripts/Lab/LabFieldGhosts.cs Assets/_Project/Scripts/Lab/LabFieldGhosts.cs.meta Assets/_Project/Scripts/Lab/LabStepGuide.cs Assets/_Project/Scripts/Lab/LabStepGuide.cs.meta Assets/_Project/Tests/EditMode/LabL20cTests.cs Assets/_Project/Tests/EditMode/LabL20cTests.cs.meta Logs/tanda/laboratorio20.md Docs/Capturas/lab20c_*.png
```
Más la entrada del CHANGELOG (solo esa entrada):
```
## 2026-12-09 — Laboratorio 20 (L20c): espejo del atril, guía de 3 pasos y fantasmas del campo

- Un tablero bajo detrás de LANZAR muestra «Así queda tu sello» (el lienzo del atril alto, sin girar la cabeza: `LabCanvasMirror`) y la guía ① Elegí los glifos → ② Dibujá o ajustá → ③ Tocá LANZAR, con el paso actual encendido (`LabStepGuide`).
- En el campo, una flecha marca hacia dónde y qué tan fuerte va a soplar el viento, y un aro dónde y qué tan grande prende el fuego. Brillan al cambiar (`LabFieldGhosts`). Tests: `LabL20cTests`. Smoke: «laboratorio 20 (L20c)».
```
Mensaje:
```
Laboratorio 20 (L20c): espejo del atril, guía de 3 pasos y fantasmas del campo

Un tablero bajo detrás de LANZAR refleja el lienzo del atril alto (misma
instancia de material con su RenderTexture, sin copias: LabCanvasMirror)
y muestra la guía de 3 pasos con el paso actual encendido
(LabStepGuide). En el campo, una flecha en el piso sigue la dirección y
la velocidad del viento, y un aro el radio de semilla del fuego. Brillan
1,2 s con cada cambio (LabFieldGhosts). Tests LabL20cTests; smoke
«laboratorio 20 (L20c)».

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
Sin push.

---

# L20d: lista para instalar (con Build)
Va encima de L20c, ya commiteado (7b0e1021). Todo está fuera de Assets, en `Logs/tanda/laboratorio20/l20d/`.
Compila fuera de Unity contra HEAD 94b274f6: `node Logs/tanda/laboratorio20/l20d/compilar.mjs <scratch> --head` → Runtime, Editor y Tests **OK**.

## Qué cambia
- **Atril del grimorio** a la izquierda del arco (−79,5°, 1,25 m, el lugar que reservó L20a):
  - pie, tablero inclinado (40° sobre la horizontal, centro a 1 m) y un tope de latón abajo;
  - adelante y hacia el frente, un estante a ~0,97 m del puesto con el botón **«Grimorio»** (tapa salvia). El estante queda fuera del escritorio del sello y por debajo de la línea de la vista al libro.
- **«Grimorio»** (`LabBenchAction.OpenGrimoire` → `LabGrimoireLectern.OpenBook`) acopla **el mismo grimorio del jugador**, abierto sobre el atril en el índice de **Glifos** (`Grimoire.OpenDocked`, nuevo: `Grimoire.Dock.cs`).
  - Si estaba abierto (en la mano, a pantalla completa o arrastrado), lo suelta y lo trae.
  - Queda como un libro abierto normal: se puede agarrar, y vuelve al inventario si te alejás.
- **«Probar»** en la página de cada glifo (página izquierda, abajo, al lado de «Índice»).
  - Aparece solo si el jugador está a ≤ 3 m del puesto del laboratorio y el banco tiene ese glifo. El círculo mágico no lo tiene.
  - Elige ese glifo en el sello del banco (`LabLecternMath.Trial`):
    - un sigilo pasa a ser el sigilo del sello;
    - un signo pasa a ser el tipo de signo y, si no había signos, se ponen 4.
  - Avisa por la HUD: «"X" quedó en el sello. Tocá LANZAR.». Si el atril alto tiene un dibujo, avisa que hay que borrarlo para lanzar el sello.
  - El libro no conoce al laboratorio: avisa por evento (`Grimoire.GlyphTryRequested` / `GlyphTryAvailable`). Sin oyente, el botón no aparece.

## Archivos
| Archivo | Cómo se instala |
|---|---|
| `Editor/Map/MapLab.V7.cs`, `Editor/HarnessPlaySmoke.cs`, `Scripts/Learning/Grimoire.Screens.cs`, `Scripts/Lab/LabBenchButton.cs` | `git apply Logs/tanda/laboratorio20/l20d/l20d.patch` |
| `Assets/_Project/Scripts/Learning/Grimoire.Dock.cs` (nuevo) | `cp Logs/tanda/laboratorio20/l20d/work/Grimoire.Dock.cs Assets/_Project/Scripts/Learning/` |
| `Assets/_Project/Scripts/Lab/LabLecternMath.cs` y `LabGrimoireLectern.cs` (nuevos) | `cp Logs/tanda/laboratorio20/l20d/work/{LabLecternMath,LabGrimoireLectern}.cs Assets/_Project/Scripts/Lab/` |
| `Assets/_Project/Tests/EditMode/LabL20dTests.cs` (nuevo) | `cp Logs/tanda/laboratorio20/l20d/work/LabL20dTests.cs Assets/_Project/Tests/EditMode/` |

Los `.meta` nuevos los crea Unity. Si `git apply` falla, no forzar: avisame.

## Build
**Sí** (atril y botón nuevos en la escena).

## Chequeos que corre la PC1 (una vez cada uno)
1. **Compilación limpia.**
2. **EditMode, solo `LabL20dTests`** (1 test: sigilo, signo con y sin signos, glifo desconocido).
3. **Build**: sin warnings `[MapLab]` nuevos.
4. **Smoke**, una vez. Esperado:
   - nuevo: `laboratorio 20 (L20d): grimorio acoplado en el atril en Glifos (True), Probar pone el sigilo en el sello (True)`;
   - siguen verdes L20a, L20b y L20c. L20a debería contar el botón nuevo al frente: rumbo ≈ −68°, dentro de los 85°.
5. **Capturas** `lab20d_*` con el mismo RunCommand, más una con el grimorio acoplado (`LabGrimoireLectern.Current.OpenBook()` antes de capturar). Quiero ver:
   - que el libro apoye bien sobre el tablero, sin atravesarlo;
   - que se lea desde el puesto (está a 1,25 m: si queda chico, en otra tanda lo acerco o lo agrando);
   - que «Probar» no pise «Índice».

## Commit
Pathspec:
```
Assets/_Project/Editor/Map/MapLab.V7.cs Assets/_Project/Editor/HarnessPlaySmoke.cs Assets/_Project/Scripts/Learning/Grimoire.Screens.cs Assets/_Project/Scripts/Learning/Grimoire.Dock.cs Assets/_Project/Scripts/Learning/Grimoire.Dock.cs.meta Assets/_Project/Scripts/Lab/LabBenchButton.cs Assets/_Project/Scripts/Lab/LabLecternMath.cs Assets/_Project/Scripts/Lab/LabLecternMath.cs.meta Assets/_Project/Scripts/Lab/LabGrimoireLectern.cs Assets/_Project/Scripts/Lab/LabGrimoireLectern.cs.meta Assets/_Project/Tests/EditMode/LabL20dTests.cs Assets/_Project/Tests/EditMode/LabL20dTests.cs.meta Logs/tanda/laboratorio20.md Docs/Capturas/lab20d_*.png
```
Más la entrada del CHANGELOG (solo esa entrada):
```
## 2026-12-09 — Laboratorio 20 (L20d): atril del grimorio y «Probar»

- A la izquierda del arco hay un atril: su botón «Grimorio» acopla tu mismo grimorio abierto en Glifos (`Grimoire.OpenDocked`, `LabGrimoireLectern`).
- En el laboratorio, la página de cada glifo tiene «Probar», que lo pone en el sello del banco: un sigilo como sigilo, un signo como tipo de signo (con 4 si no había). El libro avisa por evento (`Grimoire.GlyphTryRequested`). Tests: `LabL20dTests`. Smoke: «laboratorio 20 (L20d)».
```
Mensaje:
```
Laboratorio 20 (L20d): atril del grimorio y «Probar»

A la izquierda del arco, un atril con el botón «Grimorio» acopla el mismo
grimorio del jugador, abierto en el índice de Glifos (Grimoire.OpenDocked,
LabGrimoireLectern). En el puesto del laboratorio, la página de cada glifo
muestra «Probar», que elige ese glifo en el sello del banco
(LabLecternMath.Trial). El libro no conoce al laboratorio: avisa por evento
(Grimoire.GlyphTryRequested / GlyphTryAvailable). Tests LabL20dTests;
smoke «laboratorio 20 (L20d)».

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
Sin push. Con esto se cierra la tanda 20.
