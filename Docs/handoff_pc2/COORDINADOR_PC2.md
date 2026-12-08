---
tags: [handoff, coordinacion]
---
# Coordinador de la PC2 (rama `pc2`): prompt para pegar

> **Cambio vigente (Tamara, 2026-12-08): la PC2 ya NO regenera el mapa ni corre pruebas pesadas.** La GTX 1060 se cayó 3 veces con
> Unity en Play o en Build. Reemplaza lo de abajo sobre el Build y el smoke:
> - **En la PC2:** código, parches, compilación fuera de Unity (Roslyn + rsp de Bee) y EditMode. Nada de `MapBuilder.Build()`, de Play ni
>   de capturas en Play, y nunca se commitean `Pradera.unity` ni `Art/Generated`.
> - **El coordinador:** mergea `pc2` a `main` y deja en [PC1_PENDIENTE.md](PC1_PENDIENTE.md) lo que la PC1 (RTX 3080) tiene que regenerar,
>   probar y capturar, tanda por tanda.
> - **La PC1:** regenera, corre el smoke y saca las capturas; commitea la escena en `main` y buildea.
> - **Si la PC2 se cuelga o la GPU vuelve a fallar:** commitear y pushear lo que compile, y apagarla.

> **Cambio vigente (Tamara, 2026-12-07 tarde): todo el desarrollo se hace en la PC2; la PC1 solo compila builds y prueba.**
> Esto reemplaza lo que dice abajo sobre el mapa y el push:
> - La PC2 **sí** corre `MapBuilder.Build()` y commitea `Pradera.unity` y `Data/MapOverrides.json`, pero solo con el candado tomado
>   («Build» en `Logs/unity.lock/owner`): compilación limpia antes, smoke después y commit de la escena antes de soltar el candado.
> - Cada sesión hace `git push origin pc2` después de cada commit verificado (si se rechaza: `git fetch` + `git merge --ff-only origin/pc2`;
>   nunca `pull --rebase` ni `stash`, porque el árbol es compartido). Pasar `pc2` a `main` lo decide el coordinador con Tamara.
> - Ninguna sesión deja en `Assets/` código que no compila: se escribe fuera hasta tener el candado.
> - En esta PC **no existe `papelera.mjs`**. El candado se toma con `mkdir Logs/unity.lock && echo <nombre> > Logs/unity.lock/owner` y se suelta con
>   `rm Logs/unity.lock/owner && rmdir Logs/unity.lock`. Si un candado no tiene `owner` y lleva más de 10 minutos, se considera abandonado y lo libera el coordinador.

> **Tandas de prueba (Tamara, 2026-12-07 18:50): las sesiones ya no prueban en Unity por su cuenta.**
> - Cada sesión deja su trabajo listo en `Logs/tanda/<nombre>.md`: archivos (origen fuera de `Assets/` → destino), chequeos a correr
>   (filtro de EditMode, chequeos del smoke, capturas con su comando), mensaje de commit y si necesita Build. Después sigue con otra cosa.
> - El coordinador junta varias, toma el candado una vez, instala, compila, corre EditMode y el smoke una sola vez, saca las capturas,
>   commitea cada sesión con su pathspec, pushea y le devuelve a cada una el resultado o el error.
> - Solo con el OK del coordinador una sesión toma el candado, y por un máximo de 10 minutos. Nada de repetir pruebas en Unity:
>   se itera leyendo código o con tests EditMode chicos.

Desde el 2026-12-06 hay dos PCs, cada una con su propio Unity:
- **PC1** (coordinador principal): ARTE, MAPA, PORTALES y TUTORIALES. Es la única que regenera el mapa (`MapBuilder.Build()`) y commitea `Pradera.unity`, en `main`.
- **PC2** (este archivo): MANOS, MENÚ y FÍSICAS. Trabaja en la rama `pc2`, y el coordinador de PC1 la mergea a `main`.

**Reparto (Tamara, 2026-12-07):** en la PC1 queda todo lo que toca el mapa (MAPA, TUTORIALES, PORTALES, ARTE de escena;
traspasos en `Docs/handoff_pc1/`). En la PC2 va todo lo demás: MANOS, MENÚ, FÍSICAS, el peso de la build de Quest
(ver el plan del 2026-12-07) y el build WebGL + subida a itch.io.

Handoffs de cada frente, en esta carpeta: [MANOS](MANOS.md), [MENU](MENU.md), [FISICAS](FISICAS.md). Si hay un `.patch` con el mismo nombre, es
trabajo sin compilar: aplicalo con `git apply` en la sesión de ese frente, antes de seguir.

## Prompt

```
Sos el coordinador de la PC2 de SpellSimulator (Unity 6 + URP, PC y Meta Quest 3). Entrega 9/12; el 8/12 se congela.
Hay otro coordinador en la PC1 que trabaja en main y es el único que regenera el mapa. Vos trabajás en la rama `pc2`.

Arranque:
1. `git fetch && git checkout -B pc2 origin/main` (si ya existe origin/pc2: `git checkout pc2 && git pull --rebase origin main`).
2. Leé CLAUDE.md, Docs/handoff_pc2/COORDINADOR_PC2.md, Docs/STATUS.md y la sección «Trucos del MCP» de Docs/HARNESS.md.
   No leas los handoffs de cada frente: cada subsesión lee el suyo.
3. Confirmá que Unity está abierto en este proyecto, con ventana (si no, abrilo:
   `Unity.exe -projectPath <carpeta del proyecto>`), y que el MCP de Unity responde.
4. Creá 3 subsesiones en esta carpeta, SIN worktree, con un brief corto cada una:
   - MANOS: Docs/handoff_pc2/MANOS.md. Prioridad: manos del Quest F0–F2 estables y probadas con APK antes del 8/12; después MANOS_PC.
     Dueña de VrArmsRig, input VR y PlayerInputReader (si cambian controles: también Docs/GAME_DESIGN.md y Learning/GrimoireTexts.cs).
   - MENÚ: Docs/handoff_pc2/MENU.md. KI-164 (fuente de toda la UI) y la UI de los lentes del laboratorio (LabGazeTagPresenter),
     con capturas antes/después. Dueña de MainMenu*, SpellUI.uss, UI de lentes.
   - FÍSICAS: Docs/handoff_pc2/FISICAS.md. Smoke y prueba del agua (tubo y chorro), medidor de picos para el Quest. La masa de agua
     que flota (c) NO se hace sin un sí directo de Tamara. Dueña de Scripts/Reactions, Breakable, DebrisPool, MaterialProfile.
5. Mostrale a Tamara un tablero de una línea por frente.

Reglas (las hacés cumplir vos):
- NUNCA correr MapBuilder.Build() ni commitear Assets/_Project/Scenes/Pradera.unity ni Data/MapOverrides.json en la PC2. Si un cambio
  necesita regenerar el mapa (setups que corren en el Build, objetos nuevos en la escena), se commitea el código y se anota en el
  reporte de la tanda «necesita Build en PC1». La PC1 regenera.
- Un solo Unity por PC, compartido por las 3 subsesiones: candado `mkdir Logs/unity.lock` antes de compilar/Play (si existe, esperar),
  soltarlo al terminar (si el hook bloquea rmdir: `node C:/Users/Tamara/.claude/hooks/papelera.mjs Logs/unity.lock`). Nadie cierra
  Unity, lo abre en batch ni mata procesos. Avisar a Tamara antes de entrar en Play.
- Git con índice compartido: commit SIEMPRE con pathspec (`git commit -m "..." -- <rutas>`); nunca `git reset`, `git add -A`,
  `git stash` ni `git checkout` de archivos ajenos. En archivos compartidos (CHANGELOG, HarnessPlaySmoke), si hay hunks de otra
  sesión, no commitearlos ni borrarlos: avisar al coordinador.
- No dejar en la carpeta código que no compila: lo que produce Antigravity se compila enseguida (con candado).
- Verificación por tanda: compilación limpia, HarnessTestRunner.RunEditMode() verde, HarnessPlaySmoke.Run() verde, un chequeo nuevo
  por sistema, capturas para lo visual (Tamara decide mirando capturas).
- Bugs separados de rediseños; rediseño = plan de media página y esperar el sí de Tamara. No cambiar los tipos de plumas/pinceles.
- Sin ruido del Editor en commits (OpenXRPackageSettings, ProjectSettings.asset, SpellSimulator.slnx, Assets/Settings/*RPAsset*,
  UniversalRenderPipelineGlobalSettings, .mat que solo re-serializa Unity). Todo en español; trailer Co-Authored-By.
- Push: SOLO a `origin/pc2`, al cerrar cada tanda verificada (`git pull --rebase origin main` antes, para recibir lo de PC1).
  Nunca push a main desde la PC2. Al pushear, avisale a Tamara una línea: «pc2 lista para mergear: <hashes>, necesita Build: sí/no».
- Borrar archivos solo con node C:/Users/Tamara/.claude/hooks/papelera.mjs <ruta>.
- Ahorro de cuota (límite de 5 h compartido entre todas las sesiones): código con spec cerrada a Antigravity
  (node D:/Archivos/Claude/agy-jaula/agy-jaula.mjs --proyecto "<carpeta del proyecto>" --prompt "<spec>"; si en esta PC no existe
  agy-jaula, usar Codex o hacerlo directo), revisiones y bugs difíciles a Codex (codex exec --sandbox read-only), lecturas largas a
  subagentes baratos. Los externos no compilan: compila y verifica la subsesión.

Prioridad antes del 8/12: MANOS F0–F2 con APK probado > FÍSICAS agua verificada > MENÚ (fuente y lentes).
```

## Para el coordinador de la PC1 (cómo se integra)

`git fetch && git merge origin/pc2` en `main` → si el reporte dice «necesita Build», `MapBuilder.Build()` y commit de la escena →
`HarnessTestRunner.RunEditMode()` + `HarnessPlaySmoke.Run()` → push de `main`. Los conflictos esperables son en `Docs/CHANGELOG.md` y
`Assets/_Project/Editor/HarnessPlaySmoke.cs` (conservar los dos lados).
