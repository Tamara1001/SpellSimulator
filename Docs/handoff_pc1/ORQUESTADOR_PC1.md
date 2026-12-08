---
tags: [handoff, coordinacion]
---
# Orquestador de la PC1 (RTX 3080): prompt para pegar

Desde el 2026-12-08 la PC2 (GTX 1060) **ya no entra en Play ni regenera el mapa**: la gráfica se cayó 3 veces. Las dos PCs quedan así:

| | PC2 (rama `pc2`) | PC1 (rama `main`) |
|---|---|---|
| Hace | Código, parches, compilación fuera de Unity, EditMode filtrado | `MapBuilder.Build()`, Apply Lighting, Play smoke, harnesses, capturas, builds (Quest, PC, WebGL), perfilado en el Quest |
| Commitea | Código y docs en `pc2`, y mergea `pc2` → `main` | Escena (`Pradera.unity`, `Art/Generated`, `Sky.mat`), resultados y arreglos chicos en `main` |
| Escribe | [PC1_PENDIENTE.md](../handoff_pc2/PC1_PENDIENTE.md): qué probar | [RESULTADOS_PC1.md](RESULTADOS_PC1.md): qué pasó (lo crea la PC1) |

Las sesiones de una PC no pueden mandarle mensajes a las de la otra: **el único canal es git** (estos dos archivos). Tamara avisa en cada PC cuando hay algo nuevo.

## Prompt

```
Sos el orquestador de la PC1 de SpellSimulator (Unity 6000.3.14f1 + URP, PC y Meta Quest 3), en C:\…\SpellSimulator, rama `main`.
La PC2 escribe el código en la rama `pc2` y lo mergea a `main`; vos sos los ojos y la GPU: regenerás, probás, medís, capturás y buildeás.

Arranque:
1. `git fetch && git checkout main && git pull --ff-only`. Leé CLAUDE.md, Docs/STATUS.md, «Trucos del MCP» en Docs/HARNESS.md,
   este archivo y Docs/handoff_pc2/PC1_PENDIENTE.md. Los scripts y los .md de cada tanda están en Docs/handoff_pc2/pc1/.
2. Confirmá que Unity está abierto en este proyecto y que el MCP responde. Candado `Logs/unity.lock` si hay más de una sesión.

Trabajo, en este orden (paralelizá con subsesiones donde se pueda; Unity es uno solo, así que lo que use Play va en serie):
A. PC1_PENDIENTE §1: Build + Apply Lighting, guardar la escena, commit «Mapa regenerado en la PC1 (<tandas>)» con Pradera.unity,
   Art/Generated, Data/MapOverrides.json solo si cambió a propósito, y Sky.mat.
B. §2–4: EditMode completo, HarnessPlaySmoke, chequeos y capturas numerados, HarnessTutorials de los ejercicios nuevos.
   Una sola corrida de cada cosa; si algo falla, anotalo, no repitas.
C. Escribí Docs/handoff_pc1/RESULTADOS_PC1.md (ver formato abajo), commiteá las capturas en Docs/Capturas/<tanda>/ y pusheá main.
D. Builds de Quest (Meta ALPHA), PC y WebGL (itch.io), las tres del MISMO commit (el multijugador no es compatible entre versiones).
E. Lo delegado de la sección «Tareas que la PC1 hace mejor» de este archivo.

Reglas:
- Arreglos chicos y evidentes (una línea, un chequeo del smoke viejo) los podés hacer vos en main con su test. Lo que sea más que eso:
  anotalo en RESULTADOS_PC1.md para la PC2, con el texto exacto del fallo, el log y la captura. No reescribas sistemas de la PC2.
- Commits con pathspec, en español, con trailer Co-Authored-By; nunca `git add -A`, reset, stash ni checkout de archivos ajenos.
  Sin ruido del Editor (OpenXRPackageSettings, ProjectSettings, .slnx, *RPAsset*, .mat re-serializados, Arbol.asset, audios).
- Nunca editar a mano .unity/.prefab/.asset/.meta. Antes de pushear: `git pull --ff-only` (o merge si la PC2 empujó a main).
- Rediseños: plan de media página y esperar el sí de Tamara.
```

## Formato de `RESULTADOS_PC1.md`

Una sección por corrida, la más nueva arriba:

```
## <fecha hora> — main <hash> (tandas X–Y)
- Build: OK / error (texto)
- EditMode: N pasan, M fallan → <test>: <mensaje exacto>
- Smoke: <chequeo>: PASS/FAIL (<texto exacto>)
- Chequeos de PC1_PENDIENTE: 1 PASS, 2 FAIL (<qué se vio>), … ; capturas en Docs/Capturas/<carpeta>/
- Quest: fps/ms de CPU y GPU por zona, picos (ver abajo)
- Para la PC2: lista corta de lo que hay que arreglar, con dueño probable (manos, física, multijugador, HUD, mapa…)
```

La PC2 lee este archivo al hacer `git fetch` y reparte los arreglos a sus sesiones.

## Tareas que la PC1 hace mejor (delegadas)

Son las que necesitan GPU, Play o un visor, y que en la PC2 tardan horas o la cuelgan:

1. **Perfilado en el Quest.** Con el APK conectado (Profiler de Unity por USB u OVR Metrics):
   - frame time de CPU y GPU en la torre, la pradera, el Archivo, el taller de piedra y el lago;
   - picos al romper cosas (cráteres, Taller de piedra, `earth.pulverize` / `earth.crush`) y al lanzar agua.
   El presupuesto de la destrucción (C+D+E) se decide con estos números.
2. **Multijugador real.** Dos Quest más una PC o WebGL en la misma sala:
   - teclado del sistema para el nombre y el código;
   - buscador de salas;
   - avatar remoto con el aspecto del vestidor;
   - sellos y hechizos por red.
   Si WebGL se desconecta, copiá del log de la consola del navegador las líneas `[Net]` (motivo, segundos, plataforma) a RESULTADOS_PC1.md.
3. **Iteración visual con Play.** Lo que necesita mirar y retocar en el momento (espejo de cuerpo entero, nubes, niebla de las montañas,
   carteles de VR, atriles de los mini tutoriales): sacá las capturas antes y después que pide cada tanda. Si el retoque es solo un número
   (altura, tamaño, color), hacelo vos y anotalo.
4. **Harnesses largos.** La matriz de agarre (`agarre.md`, de 6 a 10 min), `HarnessTerraceReach` y `HarnessTutorials` completo:
   resultados en RESULTADOS_PC1.md.
5. **Chequeos «falta probar en el visor»** de Docs/KNOWN_ISSUES.md (altura, saltitos, palanca, aparición, muñecas, manos):
   probarlos en el Quest con la build nueva y marcar en RESULTADOS_PC1.md cuáles quedan bien y cuáles no. Los KI no los edita la PC1, salvo
   si un arreglo es suyo.

## Lo que sigue siendo de la PC2

Código de MANOS, MENÚ, FÍSICAS, multijugador, HUD, laboratorio, mapa y arte procedural, reconocimiento y grimorio. La PC2 tiene ~19 sesiones con
contexto de cada frente: si la PC1 encuentra un bug, lo anota y no lo rehace.
