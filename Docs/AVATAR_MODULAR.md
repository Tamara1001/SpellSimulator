# Avatar modular

El modelo editable vive en [Avatares.blend](../ArtSource/Avatars/Avatares.blend). El FBX del cuerpo base es [GenericAvatar.fbx](../Assets/_Project/Art/Avatars/GenericAvatar.fbx). Las variantes pueden reutilizar ese cuerpo con otros materiales, expresiones y peinados.

## Pintar una cara

1. En el fotograma **1**, seleccioná `NewFace - Masculine` y abrí **Texture Paint**. La ranura activa del material `Avatar_Face` usa el PNG pintado en el modelo. El UV es el de esta malla.
2. Para hacer una expresión independiente, elegí `Avatar_Face_Blank` en el editor de imágenes o partí de `Avatar_Face.png`. Usá **Image > Save As** con **Save As Copy**, formato **PNG**, color **RGBA** y un nombre nuevo como `Face_Sonrisa.png`. Abrí esa copia en el nodo **Image Texture** del material y seleccioná la ranura correspondiente en Texture Paint.
3. Pintá sobre la malla o sobre la imagen y guardá con **Image > Save**. Usá alfa transparente para las zonas sin expresión y conservá **256 × 256** como tamaño de referencia. La piel se colorea en `HeadShell`.
4. En Unity, asigná a la malla facial un material **URP/Unlit** con **Alpha Clipping** y poné el PNG en **Base Map** (`_BaseMap`). Activá **Alpha Is Transparency** en la importación del PNG. Para cambiar la expresión elegí otra imagen en **Base Map**. El UV del FBX conserva la escala y posición del dibujo.

El original pintado se guarda como [Avatar_Face.png](../Assets/_Project/Art/Avatars/Avatar_Face.png) y también va empaquetado en el `.blend`. [Ranuras de Texture Paint en el manual de Blender](https://docs.blender.org/manual/en/latest/sculpt_paint/texture_paint/tool_settings/texture_slots.html).

## Modelar y exportar un peinado

1. En el fotograma **1**, duplicá `Hair_Short · Masculine` con **Shift+D** y cancelá el desplazamiento. Conservá su origen en `HairMount` y editá la geometría en **Edit Mode**. Podés agregar **Solidify** según el estilo. Revisá el encaje con el sombrero y la cara en el modelo.
2. Para exportar, hacé una copia temporal de tu peinado y elegí **Alt+P > Clear Parent and Keep Transformation**. Usá **Alt+G** para dejar su origen en `(0, 0, 0)` y **Ctrl+A > Rotation & Scale** si cambiaste esas propiedades en Object Mode. Este paso mantiene el origen común y los vértices quedan expresados respecto de él. La orientación de reposo en Blender lleva el frente hacia `−Y` y arriba hacia `+Z`.
3. Exportá la copia sola con **File > Export > FBX**, **Selected Objects**, tipo **Mesh**, escala **1**, **Apply Unit**, **Apply Scalings > FBX Units Scale**, **Forward −Z**, **Up Y**, **Apply Transform** apagado y sin animaciones. Activá **Apply Modifiers** si necesitás hornear Solidify en el FBX. [Opciones de FBX en el manual de Blender](https://docs.blender.org/manual/en/5.2/files/import_export/fbx_legacy.html).
4. En Unity, instanciá un objeto de pelo bajo `HairMount` con posición y rotación locales en cero y escala 1. Asigná al `MeshFilter` la malla del FBX de pelo y al `MeshRenderer` el material de pelo. La versión calva deja `HairMount` vacío.

`HairMount` usa el centro de la cabeza como origen común. `Head` gira en la unión del cuello y `HeadAnchor` sirve de referencia para el visor.

## Rig y orientación

- Blender usa metros, `+Z` arriba, `−Y` al frente y `+X` para el lado izquierdo anatómico. Exportá el cuerpo en el fotograma 1, con `Grip = 0` en ambas manos.
- Las mangas, las piernas y las botas usan pesos rígidos de un solo hueso. Cada mano tiene su propio pivote y un morph `Grip` que cierra el bloque de dedos. La parte baja de la túnica sigue a `Pelvis` y la capa sigue a `Chest`.
- La flexión de codos desde la T-pose apunta hacia el frente en Blender. Usá `−Z` local para el codo izquierdo y `+Z` local para el derecho. Las rodillas doblan sobre `+X` local y el objetivo de polo va al frente. `GripSocket_L/R` siguen las manos y `Sole_L/R` siguen los pies.
- La línea de tiempo incluye T-pose, reposo, caminata, brazo extendido, agarre y agachada. Para Unity, importá como **Generic** y preservá la jerarquía. **Bake Axis Conversion** convierte el modelo a `+Y` arriba y `−Z` al frente. Usá un contenedor con giro de 180° en Y si tu controlador toma `+Z` como frente. [Opciones de importación de modelos en Unity](https://docs.unity.com/en-us/engine/6000.0/manual/assets-and-media/asset-types/models/importing/fbximporter-model).

## Ver el jugador en Play

En **Pradera**, entrá al modo Sandbox y seleccioná `Player > AvatarLocal` en **Hierarchy**. Hacé foco en **Scene View** y pulsá **F** para encuadrar el cuerpo. La capa `LocalAvatar` está excluida de las cámaras del jugador. Scene View oculta la capa `FirstPersonArms` durante Play. Las cámaras de juego del jugador incluyen esa capa. Para un espejo, la cámara del reflejo debe incluir `LocalAvatar` y excluir `FirstPersonArms`. La instancia de prueba del FBX que está suelta en Pradera se puede distinguir por el nombre `GenericAvatar`.

En Quest Link esta vista permite mirar el avatar desde el Editor durante Play. Un reflejo visible en un build necesitará una cámara de espejo que incluya `LocalAvatar`. El mapa tiene arte para el marco del espejo.

## Pose procedural

- `PlayerAvatar` monta `GenericAvatar.fbx` como hijo visual del jugador. Su campo `Visual Scale` vale 1,35 y se aplica antes de medir huesos, offsets de las suelas y postura de referencia. El origen se ubica a partir de los pies del collider. El vector entre `Head` y `HeadAnchor` define el frente del modelo.
- El pecho se inclina según la velocidad y la dirección solicitada por `PlayerMovement.MoveIntent`. Así puede anticipar el impulso durante una inversión. La separación de las pisadas mueve el brazo contrario y acompaña el giro del pecho. En reposo las piernas quedan casi rectas. La pelvis baja con la velocidad y desplaza el peso hacia el apoyo. La respiración se mezcla en `Chest` y la cabeza sigue el yaw y pitch de la cámara, sin roll.
- La marcha prioriza el pie que quedó atrás en la dirección de viaje. El apoyo queda anclado y la otra pierna gana recorrido según el alcance. Al frenar o invertir la marcha, el pie en vuelo puede volver al suelo cerca de su posición actual. Si estaba cruzando el apoyo al invertir, recupera algo de la separación que tenía al despegar. Las huellas se acomodan a reposo tras una pausa sin entrada. Una sonda ajusta altura y normal antes de resolver la IK de dos huesos. Al despegar, reaparecer o girar de golpe se recalculan los apoyos.
- Para la tanda de VR queda ajustar el cuerpo al desplazamiento físico del visor, llevar las muñecas del cuerpo al resultado existente de `VrArmsRig` y medir el pisado en rampas, escalones y plataformas con movimiento. El agarre de cada mano del cuerpo puede usar el morph `Grip` al vincularse a esos objetivos.

## Diseño de la personalización

| Elección | Dato guardado | Aplicación en el avatar |
| --- | --- | --- |
| Pelo | ID de peinado con una opción calva | Malla y material bajo `HairMount` |
| Colores | ID de paleta o color por región | `_BaseColor` por slot de túnica, capa, sombrero, pelo, piel y accesorios |
| Cara | ID de expresión | PNG RGBA en `_BaseMap` del material de `Face` |

Un catálogo del juego resuelve los IDs a meshes, materiales y texturas. La apariencia se aplica al seleccionarla y se guarda localmente. Para multijugador, cada cliente resuelve los mismos IDs con su catálogo y valida que existan. Los cambios de color y expresión se aplican por slot del renderer con un `MaterialPropertyBlock` o un material cacheado por paleta para conservar el material de origen.

El primer paso de UI puede ser una vista del cuerpo con las opciones calvo, paletas y expresiones disponibles. Un espejo de juego usaría una cámara de reflejo y una `RenderTexture` activas al acercarse. En Quest se mide el costo de esa vista antes de fijar resolución y frecuencia.
