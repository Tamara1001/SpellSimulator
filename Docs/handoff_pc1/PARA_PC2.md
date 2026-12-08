---
tags: [handoff, coordinacion]
---
# Tareas para la PC2 (2026-12-08, de la PC1)

La PC1 sigue con: bugs del WebGL (manos/avatar/grimorio transparentes, lienzos y editor de personaje invisibles, audio, motion blur),
los chequeos de la tanda 11, las builds y la publicación (itch.io y Meta ALPHA). La sesión `ui-menus` de la PC1 rediseña Multijugador, Ajustes,
Controles y Créditos (`Scripts/UI/MainMenu*.cs`): **no tocar esos archivos** ni `Rendering/GraphicsQualityApplier.cs`.

Trabajá en `pc2`, mergeá a `main` como siempre y dejá los chequeos para la PC1 en `Docs/handoff_pc2/PC1_PENDIENTE.md`.

## 1. Física: fallos del smoke (prioridad alta)

Smoke de la PC1 (main `9858da21` + escena regenerada, ver `RESULTADOS_PC1.md`). Siguen sin arreglo en la tanda 11:

- **KI-203 bolos** (2 líneas): A con el sello y B con el muro.
- **KI-204 molino**: el reinicio no baja el balde («bajado False»).
- **Vidrio de la terraza**: la caída le hace daño (vida 100→86).
- **Torre 2, piso 2**: «flotantes 7/7 fijados… pila de 4 (sin la caja C ni el…)». La línea completa está en `RESULTADOS_PC1.md`.
- **EditMode**: `LearnedSealPlanTests.EveryOfferedChallenge_KeepsItsPlan` (falta la fila de `rune.paper` en `ChallengePrimitives`).

Hecho = las líneas pasan en `HarnessPlaySmoke` y EditMode da verde en la PC2. La PC1 lo re-corre después del Build.

## 2. El APK de Quest pesa 1774 MB (bloquea publicar en Meta)

Build de Quest de la PC1 (main `038780c8` + `cdca40f8`): `tamano=1774 MB`. Meta no acepta APK de más de 1 GB sin OBB, y además pesa mucho
para instalar. Revisar con el Build Report (`Library/LastBuild.buildreport` o el log del build: «Build Report», assets más grandes) qué
ocupa tanto: candidatos son las texturas del follaje de Lucio y del mapa sin override de Android (ASTC, tamaño máximo 1024/2048), audio
sin comprimir, `StreamingAssets` y mallas generadas (`Art/Generated/`). Recortar con overrides de importación para Android (no tocar a mano
los `.meta`: usar el Editor o un script de Editor). Objetivo: APK de menos de 1 GB, idealmente de menos de 600 MB.

Hecho = un número nuevo de tamaño medido en la PC2 (o una estimación del Build Report) y lo que se cambió, en `PC1_PENDIENTE.md`.

## 3. WebGL: marcos de ventana violeta brillante

En el build WebGL (local e itch.io) los marcos de las ventanas de la terraza de la torre se ven violeta saturado y brillante, como un
relleno, no como contorno. En el editor se ven bien. Sospecha: la pasada `InkOutline` de `StylizedLit` (`Materials/StylizedLit.shader`,
global `_InkOutlineOff`, `GraphicsQualityApplier.SetInkWidth`) en GLES3/WebGL2: la extrusión del casco o el color salen mal. Ver también
el aviso del build «use of potentially uninitialized variable (DetailSample)» en `StylizedLit.shader`. Probar el build WebGL en el
navegador (servidor local con `Content-Encoding: gzip`).

Hecho = marcos con su color en WebGL, con captura en `Docs/Capturas/` y una línea en `KNOWN_ISSUES.md`.
