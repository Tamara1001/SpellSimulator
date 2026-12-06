---
tags: [handoff, arte]
---
# Handoff: rework de arte (estado al 2026-12-06)

Para quien continúe el rework de arte. Plan completo: [ARTE_REWORK_PLAN.md](ARTE_REWORK_PLAN.md). Este documento dice **dónde quedó, qué pidió Tamara y qué sigue**.

## 1. Lo decidido (no re-discutir)

- **Look elegido: v3 «taller»**: texturas de detalle pintadas + contorno de tinta + luz cálida con sombras violetas.
  Referencia visual: `Docs/Referencias/WHA/render/estilo/elegido_rincon.png` y `elegido_mano.png`. La receta de colores y luz está en
  `Tools/Blender/WHA/style_test.py` (función `toon`, `lighting(warm=True)`).
- **No romper jugabilidad.** Se pueden cambiar los *modelos* de plumas y pinceles, **nunca sus tipos** (la tienda de restock y el inventario dependen de ellos).
- **Texturas del equipo (Lucio) mandan**: suelo (`Art/Textures/Ground/*_02`, `tex_earth01/02`), rocas y techo de la torre (`Art/Textures/Tower`, modo `_UV_TEX`). El detalle nuevo es solo para madera, revoque, piedra de muros, tela, papel y metal.
- **Portales (pedido de Tamara)**: darles textura/material a los aros sin cambiar radios, bandas ni `MeshCollider` (detalle en el plan, sección 5.E).
- **Tamara elige las texturas por vista**, así que siempre mostrar capturas antes/después.

## 2. Hecho y en `main`

| Commit | Qué |
|---|---|
| `56f94b2`, `0ee8c93` | Plan, texturas de detalle (`Art/Textures/Detail/`, fotos CC0 de Poly Haven estilizadas + procedurales) y lámina de estilo A0. |
| `13aabac` | Integración de la rama `Lucio` (suelo con dos tierras, techo de tejas, mira y gota nuevas). |
| `e907398` | **A1 (1/2)**: `Rendering/DetailClassifier` (id de material por color de vértice, guardado en el **alfa**), `LowPolyMesh.Build` etiqueta todo, `StylizedLit` con `_DETAIL_TRIPLANAR`, `Editor/Map/DetailTextures`, `HarnessArtCapture` (4 cámaras, detalle apagado/prendido). Mapa regenerado. EditMode 843/843, smoke PASS. Capturas: `Docs/Capturas/arte_a1_*`. |
| *(último commit de este handoff)* | Luz «taller» en código (sol cálido, ambiente lila, `_ShadowTint` violeta, highlights cálidos, luces de la torre más fuertes), clasificador: madera solo con saturación ≥ 0.4, `UISpriteGenerator` ya no pisa la gota de Lucio, **y la spec a1b implementada por Antigravity** (16 ranuras, ids `Planks`/`Cobble`, `LowPolyMesh.SetDetail/ClearDetail`, piso de la torre con tablones, rampa de adoquín, texturas 2–3× más grandes, fade por distancia). Compila y EditMode 846/846. **El mapa NO se regeneró con esto y nadie lo miró**: correr `MapBuilder.Build()` + `HarnessArtCapture.Run()` y revisar con Tamara. |

## 3. Feedback de Tamara sobre A1 (pendiente, en este orden)

1. **Piso de la torre**: es un círculo con tablas que van al centro, pero la textura va recta. Hacerlo **tradicional** (tablas paralelas comunes).
2. **Escalera/rampa de la torre**: se ve rara con el material actual → **otro material y otra textura** (propuesta: escalones de piedra/adoquín).
3. **Texturas muy chicas**: demasiadas repeticiones del patrón; de lejos se ve raro → escalas 2–3× más grandes y que el detalle se atenúe con la distancia.
   → **Hecho y visto por Tamara** (2026-12-06, capturas `Docs/Capturas/arte_a1b_*`). Después pidió que la veta siga al mueble y no al
   mundo: hecho con `DetailGrain` (UV2 por cara; veta por el lado largo de cada pieza). Capturas `arte_veta_*`.
   Revisar que la geometría del piso siga siendo radial: si las tablas paralelas no alcanzan para que se vea «tradicional», rehacer la tapa del piso en `TowerBuilder` (método del piso, línea ~259).
4. **Contorno de tinta** (parte del v3 que todavía no está en el juego): especificación lista en [Arte/spec_a1c_contorno_tinta.md](Arte/spec_a1c_contorno_tinta.md)
   (casco invertido en un pass de `StylizedLit`; apagable por calidad). **Hecho** (2026-12-06, capturas `arte_a1c_*`). Diferencia con la spec:
   la normal suavizada va en el canal **tangent** (w = 2), no en UV3, porque el static batching rota tangentes pero no UVs.
5. **Árboles**: mejorar modelos y dar variedad, o usar un pack gratuito. Ojo: tienen que seguir reaccionando a la física (FISICAS F1: hojas que arden y caen, tronco que se quema).
   Sugerencia: pack CC0 de estilo low-poly (p. ej. Quaternius o Kenney) con **tronco y copa como mallas separadas** para que el fuego/viento actúen por parte; colliders propios. Es de la fase A6.
   → **Hecho opción A** (2026-12-06, `TreeBuilder`, ver [Arte/propuesta_arboles.md](Arte/propuesta_arboles.md)); el pack CC0 queda para después de la entrega.

Después: A1 restante (SSAO solo PC, light probes, haces de ventana falsos), A3 kit de escritura en Blender, A4 muebles destructibles (con FISICAS F2).

## 4. Cómo trabajar (reglas que costaron caro)

- **Unity queda SIEMPRE abierto.** Tamara prueba en el mismo editor. Trabajar por **Unity MCP** (`Unity_RunCommand`): `AssetDatabase.Refresh()`, `MapBuilder.Build()`,
  `HarnessTestRunner.RunEditMode()`, `HarnessArtCapture.Run()`, `HarnessPlaySmoke.Run()`. **Nunca** lanzar Unity en batch ni matar procesos mientras esté abierto;
  abrirlo solo si está cerrado; cerrarlo solo si se trabó. Avisar antes de entrar en Play.
- **Delegar para ahorrar cuota**: Antigravity con `node D:/Archivos/Claude/agy-jaula/agy-jaula.mjs --proyecto "D:/Programas/Unity/SpellSimulator" --prompt "<spec>"`
  (este repo está permitido; no compila Unity, compilás vos después). Codex (`codex exec --sandbox read-only`) para revisiones. El trabajo de criterio artístico
  (elegir texturas, mirar capturas) conviene hacerlo uno mismo: lo barato sale mecánico.
- **Antes de regenerar el mapa**, coordinar con otras sesiones (conflictos en `Pradera.unity`). Si `Data/MapOverrides.json` queda con un `Canvas` de 640×480, es un override falso: `git checkout` de ese archivo.
- **Commits**: en español, sin ruido del Editor (`OpenXRPackageSettings`, `ProjectSettings.asset`, `SpellSimulator.slnx`, `.mat` que solo re-serializa Unity, `Docs/Capturas/piso1_plantilla.png`).
- Las texturas se regeneran con `python Tools/Art/gen_detail_textures.py <dir>` y `python Tools/Art/stylize_photo_textures.py <dir>` (fuentes CC0 en `Tools/Art/source/polyhaven`).
- La carpeta de Blender es `Tools/Blender/WHA/` (mayúsculas; git en Windows ignora el case).

## 5. Prompt inicial para el que sigue

```
Seguí el rework de arte de SpellSimulator. Leé en orden: CLAUDE.md, Docs/ARTE_HANDOFF.md (estado y reglas), Docs/ARTE_REWORK_PLAN.md
(plan) y Docs/HARNESS.md. Mirá las referencias Docs/Referencias/WHA/render/estilo/elegido_*.png y las capturas Docs/Capturas/arte_a1_*.

Unity está abierto: trabajá por Unity MCP y no lo cierres ni lo abras en batch.

Paso 1: la spec Docs/Arte/spec_a1b_piso_escalera_escala.md (piso tradicional, escalera de piedra, texturas más grandes con fade
por distancia) y la luz «taller» ya están en código pero nunca se vieron. Avisame, regenerá el mapa con MapBuilder.Build() por MCP,
corré HarnessArtCapture.Run() y mostrame la grilla antes/después de las 4 vistas. Corregí lo que se vea mal antes de seguir.
Paso 2: con mi OK, lo mismo con Docs/Arte/spec_a1c_contorno_tinta.md (contorno de tinta).
Paso 3: proponé cómo mejorar los árboles (modelos propios en Blender vs pack CC0) cuidando que sigan funcionando con la física.

No rompas jugabilidad ni cambies los tipos de plumas/pinceles. Commits chicos en español; push solo si te lo pido.
```
