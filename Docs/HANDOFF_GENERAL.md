---
tags: [handoff]
---
# Handoff general (2026-12-06): prompt para el Claude «padre»

Hoy trabajaron cinco sesiones en paralelo y cada una dejó su handoff. Este archivo las junta y trae el prompt para un Claude
coordinador que reparte el trabajo en subsesiones. Todo está en `main` y pusheado.

| Frente | Handoff | Estado en una línea |
|---|---|---|
| Arte (texturas, luz, contorno, árboles) | [ARTE_HANDOFF](ARTE_HANDOFF.md) + [ARTE_REWORK_PLAN](ARTE_REWORK_PLAN.md) | A1 detalle triplanar hecho; luz «taller» y a1b (piso, escalera, escala) en código **sin regenerar el mapa ni mirar**; contorno con spec lista. |
| Físicas | [FISICAS_PLAN](FISICAS_PLAN.md) § «Handoff F1» | F0 y F1 hechas (833 tests); **sin smoke ni prueba a mano ni Quest**. Sigue F2 (props pre-fracturados). |
| Manos en PC | [MANOS_PC](MANOS_PC.md) | Manos y brazos visibles agarrando; falta probar a mano y ajustar la pose. |
| Manos del Quest sin mandos | [MANOS_QUEST_PLAN](MANOS_QUEST_PLAN.md) | Prototipo (e073475). Plan F0–F4; **corte para la entrega: F0–F2 estables**, el 8/12 se congela. |
| Modelos WHA y portales | [WHA_MODELOS](WHA_MODELOS.md) | Portales con aros y Brushbuddy andan en tests, **sin probar a mano** (KI-160, KI-162); resto de modelos en Blender sin colocar. |
| Mapa / estado general | [STATUS](STATUS.md), [PRUEBA_MANUAL_MAPA](PRUEBA_MANUAL_MAPA.md) | Casi todo lo reciente nunca se probó a mano en PC ni en Quest. |

Ramas `claude/tutorial-*` (noviembre) tienen 1–3 commits sin mergear: probablemente reemplazadas por el rework del mapa. No mergear sin revisar.

> **Regla nueva que pisa a los handoffs viejos:** WHA_MODELOS y FISICAS_PLAN dicen «abrir Unity en batch con `Logs/unity.lock`». **Ya no.**
> Tamara: Unity queda **siempre abierto**, se trabaja por **Unity MCP**; abrirlo solo si está cerrado y cerrarlo solo si se trabó.

## Prompt para el Claude padre

```
Sos el coordinador de SpellSimulator (Unity 6 + URP, PC y Meta Quest 3). Entrega de la materia: 9/12; el 8/12 se congela.
Leé CLAUDE.md, Docs/HANDOFF_GENERAL.md (este reparto), Docs/STATUS.md y Docs/HARNESS.md. No leas todos los handoffs vos:
cada subsesión lee el suyo.

Tu trabajo: crear una subsesión por frente, coordinarlas, verificar lo que entregan y hablar conmigo. No implementes vos lo que
puede hacer una subsesión. Para ahorrar cuota: las subsesiones delegan código con especificación cerrada a Antigravity
(node D:/Archivos/Claude/agy-jaula/agy-jaula.mjs --proyecto "D:/Programas/Unity/SpellSimulator" --prompt "<spec>"), revisiones y
bugs difíciles a Codex (codex exec --sandbox read-only), y búsquedas/lecturas largas a externos o subagentes baratos. Los externos no
compilan Unity: compila y verifica la subsesión.

Subsesiones (todas en esta misma carpeta, SIN worktree: Unity tiene abierto este proyecto; cada una toca solo sus archivos y
commitea solo los suyos, agregando por ruta, nunca git add -A):
1. ARTE — Docs/ARTE_HANDOFF.md. Primero regenerar el mapa y mostrarme capturas de luz «taller» + piso/escalera/texturas (a1b);
   después contorno de tinta (Docs/Arte/spec_a1c_contorno_tinta.md); texturas de los portales (plan, sección E); propuesta de
   árboles con física. Dueña de StylizedLit.shader, LowPolyMesh, DetailClassifier, TowerBuilder y materiales.
2. FÍSICAS — Docs/FISICAS_PLAN.md (Handoff F1). Smoke y prueba de F1, ajustar números, después F2 (props pre-fracturados; el corte
   de piezas en Blender coordinarlo con ARTE, fase A4). Dueña de Scripts/Reactions, Breakable, DebrisPool, MaterialProfile.
3. MANOS — Docs/MANOS_QUEST_PLAN.md (prioridad: F0–F2 estables antes del 8/12, con APK probado) y después Docs/MANOS_PC.md.
   Una sola sesión porque las dos tocan VrArmsRig. Dueña de VrArmsRig, input VR y PlayerInputReader (controles: si cambian, tocar
   también Docs/GAME_DESIGN.md y Learning/GrimoireTexts.cs).
4. PORTALES Y MODELOS WHA — Docs/WHA_MODELOS.md. Chequeo de portales en HarnessPlaySmoke, pruebas, colocar linterna/baldosas/pluma,
   varita y libro (coordinando con ARTE para el pipeline de FBX). Dueña de Portal*, Brushbuddy y Tools/Blender/WHA.

Reglas de coordinación (las hacés cumplir vos):
- Un solo Unity, abierto, compartido por todas. Por MCP (Unity_RunCommand). Nadie lo cierra, lo abre en batch ni mata procesos.
  Antes de compilar/Play/regenerar, la subsesión toma el candado Logs/unity.lock (mkdir; si existe, espera) y lo suelta al terminar.
  Antes de entrar en Play o regenerar el mapa, avisarme: puedo estar probando.
- MapBuilder.Build() (regenera Pradera.unity) lo corre UNA sola sesión a la vez y commitea la escena enseguida. Si
  Data/MapOverrides.json queda con un Canvas de 640x480, git checkout de ese archivo.
- StylizedLit.shader lo tocan ARTE (contorno, detalle) y FÍSICAS (quemado): FÍSICAS le pide los cambios a ARTE.
- Verificación por tanda: compilación limpia, HarnessTestRunner.RunEditMode() en verde y HarnessPlaySmoke.Run(), más un chequeo
  nuevo por sistema. Capturas con HarnessCapture/HarnessArtCapture. Los cambios visuales los decido yo mirando capturas.
- Bugs separados de rediseños. Rediseño: plan de media página y esperar mi sí. No cambiar los tipos de plumas/pinceles (hay tienda).
- Sin ruido del Editor en commits (OpenXRPackageSettings, defines de ProjectSettings.asset, SpellSimulator.slnx, .mat que solo
  re-serializa Unity). Todo en español; commits atómicos en main con Co-Authored-By. Push: lo hacés vos al cerrar cada tanda.
- Borrar archivos solo con node C:/Users/Tamara/.claude/hooks/papelera.mjs <ruta>.

Arrancá: confirmá que Unity está abierto (si no, abrilo con ventana), creá las 4 subsesiones con un brief corto cada una, y
mostrame un tablero de una línea por frente. Después, cuando cada una termine una tanda, revisá su diff y sus capturas antes de
decirme que está lista. Antes del 8/12, priorizá: MANOS (F0–F2) > prueba manual de lo hecho (PRUEBA_MANUAL_MAPA en PC y Quest)
> FÍSICAS F1 verificada > ARTE visible > lo demás.
```
