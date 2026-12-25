# Auditoría de modelos 3D (sin abrir Unity)

Miden lo que hay en el proyecto y en la escena commiteada. No modifican nada. Desde la raíz del proyecto, con una carpeta de salida (`SALIDA`):

| Script | Qué da | Uso |
|---|---|---|
| `medir_fbx.py` | Triángulos, materiales, escala, pivots y repetidos de cada FBX (`lista.txt`: una ruta por renglón) | `blender -b -P Tools/Auditoria/medir_fbx.py -- SALIDA/fbx.json SALIDA/lista.txt` |
| `laminas.py` | Lámina de miniaturas (Cycles por CPU) | `blender -b -P Tools/Auditoria/laminas.py -- <modo> <fuente> SALIDA/lamina.png <columnas>` |
| `escena.mjs` | Objetos, triángulos y mallas de `Pradera.unity` (va primero) | `node Tools/Auditoria/escena.mjs SALIDA` |
| `volcar_generadas.mjs` | Geometría de las mallas de `Art/Generated` cuyo nombre cumple una regex, para `laminas.py gen` y `props31_laminas.py` | `node Tools/Auditoria/volcar_generadas.mjs SALIDA "<regex>" SALIDA/antes.json` |
| `generadas.mjs` | Mallas de `Art/Generated` repetidas o sin uso | `node Tools/Auditoria/generadas.mjs SALIDA` |
| `livianos/lamina.sh` | Láminas antes/después de faroles, plumas y tintero en `Docs/Capturas/modelos31` | `sh Tools/Auditoria/livianos/lamina.sh SALIDA_DE_COMPILAR blender.exe` |
| `soldables.mjs` | Vértices que se podrían soldar sin cambiar nada | `node Tools/Auditoria/soldables.mjs SALIDA` |

Para compilar el C# y correr tests puros sin Unity: `Tools/Offline/`.
