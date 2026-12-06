# Handoff MANOS (2026-12-06) → otra PC

Dueña de: `VrArmsRig`, input VR (`VrHandInput`, `HandGestureMath`, `PlayerInputReader(.Hands)`), `PcArmsMath`. Planes: [MANOS_QUEST_PLAN](../MANOS_QUEST_PLAN.md), [MANOS_PC](../MANOS_PC.md).
No quedan cambios sin commitear (no hay parche).

## Estado
- **Quest (F0–F2):** prototipo `e073475` (5/12). Revisado (Claude + Codex): sin bugs concretos. **Nunca probado en visor** (KI-159). F3/F4 congelados (8/12).
- `03f13fd`: fuente de manos falsa (`VrHandInput.InitProbe/Feed`) + `HarnessVrHands` en el smoke (pellizco, puño, rastreo perdido, joystick virtual, menú).
- **PC:** `d570460` arregla el lápiz que flotaba al lado de la mano (el puño quedaba a ~10 cm; ahora 1–2 cm). El centro del puño va al punto de agarre y los hombros se adelantan si el brazo no llega (`PcArmsMath.ReachShift`, tope `PcMaxShift` 0,22 m). Smoke «PC: la mano sostiene el lapiz» (`VrArmsRig.PcGripError` < 3 cm).
- `aeb361a`: crédito «Modelo de brazos: mrgyarmati (CC BY 4.0)» en el menú (sigue en HEAD).
- Al cerrar: EditMode 868/868. Smoke: mis chequeos PASS; los FAIL eran de ARTE/mapa (escena sin regenerar).

## APK para ALPHA (lo sube Tamara: usa su secreto DPAPI)
- APK: `D:\Programas\Unity\SpellSimulator\.claude\worktrees\epic-mahavira-1c2fb9\Builds\Quest\SpellSimulator.apk` (89,5 MB, desde `e95fcc7`, incluye manos). Solo existe en la PC original.
- Desde la raíz del proyecto: `.\Tools\Quest\publicar-quest.ps1 -SkipBuild -ProjectPath "D:\Programas\Unity\SpellSimulator\.claude\worktrees\epic-mahavira-1c2fb9"`
- Para rearmarlo: ese worktree tiene la Library en Android (`git checkout --detach main` ahí y `Unity.exe -batchmode -quit -projectPath <worktree> -buildTarget Android -executeMethod SpellSimulator.EditorTools.Quest.QuestBuild.BuildBatch`; ~15 min). En otra PC, ver `Docs/BUILD_QUEST.md` (primera importación 30–60 min; LFS, KI-154).

## Qué probar en el Quest
1. Dejar los mandos → pasa solo a manos (aviso en la HUD; log `[VrHandInput]`); tomarlos → vuelve a mandos.
2. Pellizco índice = usar/UI; puño = agarrar; abrir rápido = arrojar; perder rastreo no suelta.
3. Pellizco mayor + arrastrar: izq. camina; der. gira, salta (arriba), se agacha (abajo).
4. Palma izq. a la cara + pellizco = menú (una vez).
5. Mojar el índice en un tintero y pintar un sello; contar reconocidos contra mandos. FPS con el overlay de MQDH.

## Qué falta
- Probar todo lo de arriba y ajustar umbrales en `HandGestureMath` (PinchOn/Off, CurlOn/Off, Stick*).
- PC a mano con teclado y mouse (KI-163): pose de muñeca/palma; capturas en `Logs/pc/arms-*.png` (sonda `HarnessPcArms.Run()`). Constantes al principio de `VrArmsRig` (`PcRest*`, `PcMaxShift`, `PcReach`, `PcCast*`): decide Tamara por cómo se ve.
- Con los hombros adelantados puede asomar el brazo abajo al girar rápido: revisar.
- Limitaciones conocidas KI-159: con manos se ven huesos simples, sin vibración, la HUD nombra botones de mando.

## Trampas
- Índice de git compartido: commitear con pathspec (`git commit -m ... -- <rutas>`); en archivos compartidos (CHANGELOG, HarnessPlaySmoke, MainMenu.uxml) mirar `git diff -- <ruta>` antes: si hay hunks ajenos, no commitear ese archivo.
- Candado `Logs/unity.lock`: `mkdir`/`rmdir` sin archivos adentro (el guard prohíbe `rm`; si no, `papelera.mjs`).
- Si otra sesión edita scripts durante Play, Unity recarga y el smoke queda en RUNNING con NRE de `LabControl`: parar Play y reintentar.
- `HarnessPlaySmoke.Run` llama `SaveOpenScenes()` (guarda la escena con cambios ajenos).
- `cd` a un worktree en Bash cambia el directorio de trabajo de la sesión: usar rutas absolutas.
- `sleep` largo encadenado está bloqueado: usar `until <cond>; do sleep 2; done`.
