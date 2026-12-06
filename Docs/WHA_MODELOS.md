---
tags: [doc, arte, wha, portales, handoff]
---
# Modelos Witch Hat Atelier y portales con anillos (handoff 2026-12-06)

Homenaje a *Witch Hat Atelier* dentro del modo Libre: props modelados en Blender por código y los portales «Windowway» que
se abren girando anillos, como en la serie. Este documento es para quien siga: qué hay, dónde está, qué se probó y qué falta.

**Estado en una línea:**
- El **Brushbuddy** y los **portales con anillos** ya están en el juego, verificados con tests y Harness.
- **Ninguno de los dos se probó a mano** con teclado/mouse ni en el visor.
- El resto de los modelos está hecho en Blender, pero **todavía no está en el mapa**.

| Commit | Qué |
|---|---|
| `b6aab25` | Primeros modelos WHA en Blender (pluma de Coco, linterna, poste, baldosas) |
| `ae57fa6`, `221f1aa` | Brushbuddy: mascota riggeada que sigue al jugador + tests |
| `8c60bab` | Varita de tinta, libro ilustrado, Windowway (FBX, ya sin uso) y espejo |
| `7b5064f` | Portales con anillos que giran (lógica, builder, textos) |
| `b6cdfb9` | Mapa regenerado + `HarnessPortalDials` (PASS 16/16) |
| `3ed94ba` | Portales sin marco: aros de colores, aro fijo con aguja, pie con escalones |

Issues abiertos: **KI-160** (Brushbuddy) y **KI-162** (portales) en [KNOWN_ISSUES](KNOWN_ISSUES.md). Referencias visuales:
[Referencias/WHA/README](Referencias/WHA/README.md) (láminas `01_…07_*.png` y renders en `Referencias/WHA/render/`).

---

## 1. Modelos de Blender

**Fuente:** todo sale de un único script, `Tools/Blender/wha_props.py` (no hay `.blend` a mano).

```bash
"/d/Programas/Steam/steamapps/common/Blender/blender.exe" -b -P Tools/Blender/wha_props.py -- "D:/Programas/Unity/SpellSimulator"
```

**Qué genera:**
- exporta los FBX a `Assets/_Project/Art/Models/WHA/`;
- exporta el Brushbuddy a `Resources/WHA/`;
- renderiza a `Docs/Referencias/WHA/render/`.

**Reglas del script:**
- Cada sección es un prop.
- `recalc()` corrige normales.
- Escala en metros, low-poly para Quest.
- Materiales PBR lisos de Blender (ver la nota del plan de arte: el oro metálico se ve gris en URP; habrá que pasarlos al atlas o a `StylizedLit`).

| Prop | FBX | Tris | En el juego | Idea de uso |
|---|---|---|---|---|
| **Brushbuddy** (gusano-pincel, 4 patas, riggeado) | `Resources/WHA/WHA_Brushbuddy.fbx` | — | **Sí** | Mascota (ver §2) |
| Pluma de Coco | `WHA_CocoPen.fbx` | — | No | Reemplazo visual de una pluma (sin cambiar su tipo: la tienda y el inventario dependen de él) |
| Linterna de Coco + poste | `WHA_CocoLantern.fbx`, `WHA_LanternPost.fbx` | — | No | Reemplazar los faroles del mapa (fase A2 del plan de arte) |
| Baldosas que se iluminan | `WHA_Tile_A/B/C.fbx` | — | No | Camino que se enciende al pisarlo (Glowstone Path) |
| Varita de tinta | `WHA_InkWand.fbx` | 592 | No | Easter egg (pivot en el mango) |
| Libro ilustrado | `WHA_SpellBook.fbx` | 552 | No | Easter egg, en una casa existente (no modelar casas nuevas) |
| Espejo de pie | `WHA_MirrorFrame.fbx` (pivot en el eje, z=1,12) + `WHA_MirrorStand.fbx` | 784 + 556 | No | Reflejo con cámara a RenderTexture (pendiente) |
| Windowway | `WHA_Windowway.fbx`, `WHA_WindowwayView.fbx` | 2320 + 38 | **No, descartado** | Reemplazado por el portal generado en C# (§3). Se pueden borrar (KI-162) |

**Ideas para más modelos** (propuestas a Tamara; todavía sin aprobar):
- perchero de sombreros;
- estante de tintas mágicas;
- barriles de lavado;
- burbuja de vapor;
- olla que conserva fresco;
- carruaje volador;
- glifo de lluvia;
- grimorio prohibido de los Brimhat;
- pluma de agua de Qifrey en una vitrina.

## 2. Brushbuddy (KI-160)

**Código:** `Scripts/World/Companion/`
- `BrushbuddySpawner` lo arma por código desde el FBX de Resources al cargar el modo Libre, sin escena ni prefab. Se apaga con `PlayerPrefs libre.brushbuddy.on = 0`.
- `BrushbuddyBrain` es la lógica pura: seguir al jugador, huir del fuego, volar con el viento, sacudirse si se moja. Tests: `BrushbuddyBrainTests` (15).
- `BrushbuddyRig` mueve los huesos.
- `Brushbuddy` es el `MonoBehaviour` que une todo.

**Probado:**
- tests 15/15;
- aparece en Play sin advertencias;
- a los 21 s estaba a 2,7 m detrás del jugador.

**Falta:**
- el signo de la inclinación de la cabeza (`BrushbuddyRig.LiftProfile`);
- el tamaño (34 cm) junto al jugador;
- que el viento lo levante y que aterrice derecho;
- que huya del pasto en llamas;
- el rendimiento en Quest;
- ~~un chequeo en `HarnessPlaySmoke`~~ (hecho 2026-12-06).

Es solo local: no se sincroniza en red.

## 3. Portales con anillos (Windowway, KI-162)

### Mecánica (aprobada por Tamara)
- Cada portal es **solo un círculo**: 3 aros concéntricos de colores que giran.
  - El de afuera (azul) lleva los **sigilos**.
  - Los dos de adentro (terracota y salvia) llevan los **signos** de todos los portales.
- Un aro fijo exterior lleva la **aguja dorada**: el símbolo que queda bajo la aguja es el elegido en cada aro.
- En reposo muestran el **código propio**.
- Al girarlos hasta el código de **otro** portal (el orden de los signos no importa), se abren **los dos** durante **30 s**, y el destino muestra el código del origen.
- Al cerrarse, o tras 20 s quietos en un código que no lleva a ningún lado, vuelven solos a su código.
- Mientras está abierto, los aros no giran.
- **Controles:**
  - **PC:** apuntar al aro y girar con la rueda (un símbolo por muesca); un clic avanza uno; arrastrar con clic sostenido gira libre.
  - **VR:** agarrar el aro con el grip y arrastrar la mano alrededor del centro, **como una calesita** (pedido explícito de Tamara: no girar la muñeca). El stick derecho ayuda.
- Los controles están en `GAME_DESIGN.md` (sección «Portales: anillos que giran»), en `GrimoireTexts` y en `PlayerInputReader`: si cambian, se tocan los tres.

**Códigos** (en `Data/portals.json`; los signos se ordenan ordinal en `PortalIdentity`):

| Portal | Sigilo | Signos |
|---|---|---|
| tower-study | crystal | collection, region |
| watchtower | aeroform | column, pull |
| field-circle | earth | crush, weave |
| cave | fire | dispersion, column |
| archive | water | float, convergence |

### Código

| Archivo | Rol |
|---|---|
| `Scripts/Casting/PortalDialMath.cs` | **Puro** (tests: `PortalDialMathTests`, 9). `Layout` (símbolos por aro a partir de las identidades; aros = 1 + máx. signos), ángulos (`SlotAngle`, `SelectedSlot`, `AngleFor`, `Snap`, `Nearest`), `DefaultSlots` y `Match` (sigilo igual + signos como multiconjunto) |
| `Scripts/World/PortalRing.cs` | Un aro: `IManipulable` (rueda, clic, arrastre, calesita VR). Gira sobre su Z local; anima con `MoveTowards`; al quedar quieto avisa a `PortalDials.RingSettled`. Vibración por muesca. `SetSlot(slot, instant, asPlayer)` |
| `Scripts/World/PortalDials.cs` | Los aros de un portal: compara el código cuando un jugador termina de girar y llama a `Portal.RequestRoute`. Vuelve al código propio en Cooldown o tras `IdleReturnSeconds`; el destino muestra el código del origen (`Portal.RouteOpened`). `DialTo(id)` para depurar |
| `Scripts/World/Portal.cs` | Sin cambios de lógica de rutas/cruce/red. Se agregaron `Recipes` y `RequestRoute(target)` (abre sin placa). La placa (`PortalPlate`) sigue soportada pero los portales nuevos no la usan |
| `Editor/Map/MapStructures.cs` → `BuildPortal` | Construye todo en C#, detallado abajo |
| `Editor/HarnessPortalDials.cs` | Prueba de Play: menú **SpellSimulator/Harness/Run Portal Dials**, detallado abajo |

**`BuildPortal`** construye en C#:
- **Pie:** losa baja (`FootTop` 0,06 m) y dos escalones adelante y atrás, hasta el borde del hueco, a 0,50 m (0,44 en los compactos).
- **Aros:** 3 aros con `MeshCollider` y glifos en relieve dorado, solo en la cara del frente (`PortalGlyph.mat`).
- **`DialRim`:** el aro fijo con la aguja.
- **Disco:** shader `SpellSimulator/PortalSurface`.
- **`CrossTrigger`.**
- **`Arrival`:** a 0,9 m pasando los escalones.
- **Luz.**

- **Código en el escalón** (`StepCode`): sigilo + signos en relieve en la contrahuella del escalón de arriba, adelante y atrás. El tablero del mapa (`TowerMap`) también muestra el código de cada portal.
- El portal del estudio está en `ValleyShape.StudyPortal` (6,3; −10,4), en el lazo de caminos Nexo-laboratorio.

Constantes: `DialHole 1.02`, `DialBand 0.14` (0,12 compacto), `RingColors`, `StairTread 0.3`. Lo usan `BuildStudyPortal` (compacto), el Archivo (compacto, `MapStructures.Archive.cs`) y los portales de terreno.

**`HarnessPortalDials`** escribe el resultado en `Logs/harness-portaldials.txt` y las capturas en `Logs/portal-*.png`. Por línea de comandos:

```powershell
& "D:\Programas\Unity\Hub\Editor\6000.3.14f1\Editor\Unity.exe" -projectPath D:\Programas\Unity\SpellSimulator -executeMethod SpellSimulator.EditorTools.HarnessPortalDials.Run -harnessQuit -logFile Logs\portal-play.txt
```

- Necesita Editor con ventana.
- Tiene que figurar Pradera en `Library/LastSceneManagerSetup.txt`.
- **Tarda ~13 min** si la ventana queda en segundo plano: el editor sin foco corre a pocos fps; no está colgado.

### Verificado
- EditMode 833/833.
- `MapBuilder` en batch, exit 0.
- `HarnessPortalDials` PASS 16/16:
  - 3 aros de 5/9/9 símbolos;
  - el estudio marca el código de la atalaya y se abren los dos;
  - la atalaya muestra el código del estudio;
  - se cierran y vuelven solos;
  - un código desconocido no gira nada.
- Capturas revisadas: estudio, atalaya y Archivo.

### Falta (en este orden)
1. **Probar a mano en PC:** apuntar a cada aro y comprobar rueda, clic y arrastre (que el sentido del arrastre se sienta natural); subir los escalones y cruzar sin saltar; leer los símbolos (≈10 cm).
2. **Probar en Quest:** agarrar y arrastrar tipo calesita; si cuesta, revisar `PortalRing.PointerDeg` (usa la mano si está a <0,25 m del plano, si no el rayo).
3. ~~Agregar un chequeo de portales en `HarnessPlaySmoke`~~ (hecho 2026-12-06).
4. **Texturas y materiales** de aros, aro fijo y pie: pedido anotado en [ARTE_REWORK_PLAN](ARTE_REWORK_PLAN.md) (sección E). No cambiar radios ni bandas ni sacar los `MeshCollider` de los aros.
5. **«Ver el otro lado»** en el disco: una cámara en el portal destino que renderice a una `RenderTexture` mientras está abierto (ojo con el costo en Quest: una sola activa, resolución baja). La misma técnica sirve para el espejo.
6. **Red:** el giro de los aros no se sincroniza (la apertura sí) y un cliente no puede abrir rutas (solo el host).
7. En la atalaya hay un poste delante del portal: Tamara prefirió dejarlo.
8. Borrar los FBX `WHA_Windowway*` si nadie los va a usar.

### Decisiones (para no rediscutir)
- **No** perillas, **no** atril ni placa: los portales funcionan girando aros, como en el anime. Alternativa descartada: dibujar los 3 símbolos del destino.
- **No** modelar casas nuevas: el libro y la varita van en casas que ya existen en el mapa.
- Se reutilizó el sistema de portales existente (`Portal`, rutas mutuas de 30 s, cruce, red) en vez de hacer uno nuevo.

## 4. Siguientes pasos sugeridos (fuera de los portales)
- Integrar al mapa la linterna (como faroles), las baldosas (camino que se ilumina) y la pluma de Coco, coordinando con la fase A2 del [plan de arte](ARTE_REWORK_PLAN.md), que trae el pipeline de FBX (`PropCatalog`, contorno).
- Colocar la varita y el libro como easter eggs dentro de una casa existente.
- Hacer el espejo con reflejo (RenderTexture) cuando esté el «ver el otro lado» de los portales.

## Cómo trabajar acá (lo que costó aprender)
- **Regenerar el mapa** después de tocar `MapStructures`: `MapBuilder.BuildFromMenu` en batch (`-batchmode -nographics -executeMethod SpellSimulator.EditorTools.Map.MapBuilder.BuildFromMenu -quit`). Commitear `Pradera.unity` y `Art/Generated/` junto con el código.
- **Coordinación con otras sesiones de Unity:** antes de abrir Unity, mirar que no haya otro `Unity.exe -projectPath …SpellSimulator` y crear el candado `Logs/unity.lock`; borrarlo al terminar.
- **Ruido del Editor:** no commitear materiales o settings que cambió el Editor (`Materials/*.mat` con propiedades nuevas de shaders ajenos, `OpenXRPackageSettings`, `ProjectSettings`, `.slnx`). Agregar archivos por ruta, nunca `git add -A`.
