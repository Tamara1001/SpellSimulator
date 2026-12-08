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
# PC2 (Blender 5.3):
"/c/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b -P Tools/Blender/wha_props.py -- "C:/Tamara/Unity/SpellSimulator"
# Comparación antes/después del Brushbuddy + medidas de todos los FBX reimportados:
"/c/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b -P Tools/Blender/WHA/brushbuddy_comparar.py -- "C:/Tamara/Unity/SpellSimulator" viejo.fbx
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
| **Brushbuddy** (gusano-pincel, 4 patas, riggeado) | `Resources/WHA/WHA_Brushbuddy.fbx` | 4408 + 3656 (casco) | **Sí** | Mascota (ver §2) |
| Pluma de Coco | `WHA_CocoPen.fbx` | 1376 | No | Reemplazo visual de una pluma (sin cambiar su tipo: la tienda y el inventario dependen de él) |
| Linterna de Coco + poste | `WHA_CocoLantern.fbx`, `WHA_LanternPost.fbx` | 1128 + 220 | **Linterna sí** (A2, `WhaProps`); poste no | Reemplazar los faroles del mapa (fase A2 del plan de arte) |
| Baldosas que se iluminan | `WHA_Tile_A/B/C.fbx` | 188 / 188 / 380 | **Sí** (camino Nexo → laboratorio, `MapWhaTiles`) | Camino que se enciende al pisarlo (Glowstone Path) |
| Varita de tinta | `WHA_InkWand.fbx` | 592 | No | Easter egg (pivot en el mango) |
| Libro ilustrado | `WHA_SpellBook.fbx` | 552 | No | Easter egg, en una casa existente (no modelar casas nuevas) |
| Espejo de pie | `WHA_MirrorFrame.fbx` (pivot en el eje, z=1,12) + `WHA_MirrorStand.fbx` | 784 + 556 | Código listo (`WhaMirror`), sin colocar | Decorado con reflejo real (§2b) |
| Windowway | `WHA_Windowway.fbx`, `WHA_WindowwayView.fbx` | 2320 + 38 | **No, descartado** | Reemplazado por el portal generado en C# (§3). Se pueden borrar (KI-162) |

**Listos para colocar (revisado 2026-12-07, PC2).** Re-exportados con el script; medidas reimportando los FBX en Blender
(en metros; Unity los lee igual con `useFileScale: 1`, `globalScale: 1`). Ejes: Blender −Y (frente) → Unity +Z, Blender X → Unity −X, Blender Z → Unity Y.

| FBX | Tamaño (m) | Pivot | Para colocarlo |
|---|---|---|---|
| `WHA_Tile_A/B/C` | 0,50×0,50 / 0,50×0,30 / 0,41×0,39, alto 0,08 | abajo al centro (**arreglado**: antes a media altura) | apoyar en el camino; el material encendido es `WHA_Stone_Lit` |
| `WHA_LanternPost` | 0,68 × 0,32 × 2,20 | abajo, centro del poste | el gancho queda en Blender (0,48; 0; 1,955) → Unity local ≈ (−0,48; 1,955; 0) (verificar el signo de X en PC1) |
| `WHA_CocoLantern` | 0,19 × 0,19 × 0,49 | arriba, en la anilla | colgarla con el pivot en el gancho; para encenderla, cambiar `WHA_LanternGlass` por un material emisivo (FBX sin emisión) |
| `WHA_CocoPen` | 0,25 de largo | punta del plumín | largo sobre X local, como `Pen` (punta en el pivot) |
| `WHA_InkWand` | 0,30 de largo | agarre | easter egg |
| `WHA_SpellBook` | 0,17 × 0,24 × 0,06 | abajo al centro | easter egg sobre una mesa existente |
| `WHA_MirrorStand` + `WHA_MirrorFrame` | 0,82 × 0,26 × 1,21 + marco 0,69 × 1,42 | pie: abajo; marco: en el eje | marco hijo del pie a 1,12 m de altura; se inclina rotando en X |

El oro ya no es metálico en el FBX (se veía gris en URP Lit); igual conviene pasarlos a `StylizedLit` en la fase A2.
`WHA_Windowway*` sigue exportándose sin uso: se puede borrar cuando Tamara lo confirme (KI-162).

**Propuesta para que Tamara elija (2-3, no se modela nada sin su sí):**
1. **Estante de tintas mágicas**: repisa de madera con 6-8 frascos de colores (uno por elemento), ~800 tris. Va en el estudio o el laboratorio y refuerza que la magia «se dibuja con tinta».
2. **Perchero de sombreros**: poste con 3-4 sombreros de bruja puntiagudos (uno de Brimhat con ala ancha), ~700 tris. El símbolo de la serie; easter egg dentro de una casa existente.
3. **Pluma de agua de Qifrey en una vitrina**: reutiliza el armado de la pluma de Coco más una campana de vidrio, ~1500 tris. Coleccionable para la torre.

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
- `BrushbuddyRig` mueve los huesos con las curvas de `BrushbuddyMotion` (lógica pura, `BrushbuddyMotionTests`). Decidido con Tamara (2026-12-07): camina como **oruga** (joroba que viaja de la cola a la cabeza, serpenteo chico); **quieto con vida** (respira, mira alrededor cada ~3 s, levanta la cabeza cuando lo ven); **mirarte** (cabeza y cuello hacia la cara del jugador; mirado a menos de 2,5 m mueve la cola y da un saltito visual). Reacciones (2026-12-08, curvas en `BrushbuddyMotion`, `BrushbuddyReactionsTests`): **susto** (un hechizo que aparece a menos de 1,5 m: agacha la cabeza, tiembla, respingo y recula; también al arrancar a huir del fuego), **festejo** (sello bien lanzado con el jugador a menos de 15 m: dos saltos y la cola), **curiosidad** (jugador quieto más de 3 s: se acerca despacio hasta 0,9 m y ladea la cabeza) y **sacudida** de perro mojado. Todo visual salvo el reculón y la marcha curiosa. El signo del cabeceo es `BrushbuddyRig.UpSign`.
- Reaparece junto al jugador si queda lejos (18 m), en otro piso, perdido en el aire o caído del mundo, solo donde hay piso y sin pared en el medio (KI-160).
- `Brushbuddy` es el `MonoBehaviour` que une todo.

### Rework del modelo (2026-12-07, PC2)
Pedidos de Tamara: primero «más grande, llamativo, con contorno y peludito»; sobre la primera vuelta, «se acerca, pero muchos
pinchos, le falta largo, la cola rosa está mal; buscá referencias». Hecho en Blender, **sin probar en Unity**.

**Referencias** (solo para mirar; las imágenes no están en el repo):
- Ilustración a color de Año Nuevo 2023 (brushbuddies disfrazados de conejo): https://static.wikia.nocookie.net/witch-hat-atelier/images/a/a5/FlWju4NaAAIwPy-.jpg
- Viñeta del manga (cap. 4): https://static.wikia.nocookie.net/witch-hat-atelier/images/1/16/Brushbug_01.png
- Familia de brushbuddies (extra del tomo 4): https://static.wikia.nocookie.net/witch-hat-atelier/images/3/3f/Brushbuddy_family.png
- Ficha del wiki: https://witch-hat-atelier.fandom.com/wiki/Brushbuddy_(Character) · figura de referencia: `Referencias/WHA/fotos/brushbuddy_referencias.jpg`

Lo que se tomó de ahí: un gusano **muy largo y parejo** (≈9 veces más largo que grueso) que levanta el frente como un cuello, todo crema
cálido, pelo corto y suave con el borde ondulado (sin púas), cola esponjosa **del mismo color**, cabeza redonda con ojos chicos y
garritas diminutas.

**Renders:** en `Referencias/WHA/render/`:
- `brushbuddy_antes_despues.png`: original / segunda vuelta / ahora, junto a un jugador de 1,75 m;
- `brushbuddy_ojos_jugador.png`;
- `brushbuddy_{3cuartos,perfil,cara,cabeza_arriba,curva}.png`.

Los de la versión original están en `render/antes/`.

- **Tamaño:** 1,03 m de largo y 0,16 m de alto, **mismo grosor de punta a punta** (radio 6 cm). Antes: original 0,41 × 0,075 m; primera vuelta 0,64 × 0,23 m.
  La segunda vuelta tenía la cola de 8 cm y a Tamara le pareció «un tumor».
  Mismo rig (`Root`, `Spine_0…6`, `Head`, `Leg_*`, ahora con huesos de 12,5 cm) y misma ruta del FBX.
- **Pelaje:** ondulación suave de geometría opaca en la misma malla: cada vértice se infla según un ruido suave (copos de ~2,5 cm, peinados apenas hacia la cola). Lleva grano por vértice para que el borde se sienta «peludito»; la punta de la cola, apenas más mechuda, sin engordar; cara y panza, lisas.
  - Por qué no tarjetas ni *shells*: las dos necesitan alpha test (en el GPU por tiles del Quest rompe el early-Z y suma overdraw) y un shader propio, y el contorno no las sigue.
  - Costo: 0 triángulos extra frente a un tubo liso de la misma densidad. Total del cuerpo con ojos y patas: 4408 tris (tubo de 72 × 24).
- **Color:** crema cálido uniforme (`WHA_BuddyCream` 0,98/0,93/0,80), garritas marrón oscuro. Ojos con pupila negra grande y brillo arriba; las dos pupilas miran al frente, paralelas, para que no quede bizco y la mirada sea tierna. **Sin cola rosa.** Las 4 patitas van adelante, cerca de la cabeza (a 10 y 27 cm de la punta), como bracitos. El color también va como color de vértice `Col` (alfa 1), para `StylizedLit`. El contraste con el pasto lo dan el tamaño, el crema claro y el contorno.
- **Contorno:** casco invertido propio, objeto `WHA_Brushbuddy_Tinta`: cuerpo y blancos de los ojos inflados 6 mm, caras dadas vuelta, material `WHA_BuddyInk` del color de `_OutlineColor`. Lo mueven los mismos huesos; 3656 tris. Con el URP Lit importado se ve sin tocar código.

**Qué tiene que hacer el código del juego** (`Scripts/World/Companion/`, lo hace quien tenga esa carpeta; después, verificar con Build en PC1):
1. `BrushbuddySpawner.Spawn`: el collider está fijo para el modelo original (`radius 0.036`, `height 0.34`, `center.y 0.04`).
   - Pasarlo a ≈ `radius 0.07`, `height 1.0`, `center.y 0.085`, o mejor calcularlo de los bounds del renderer del cuerpo.
   - Ojo: una cápsula recta de 1 m no sigue la curva cuando levanta el frente. Si molesta, usar una cápsula de ~0,6 m centrada atrás y dejar el cuello sin colisión.
2. Para alinear al piso, usar el renderer llamado `WHA_Brushbuddy` y no `GetComponentInChildren<Renderer>()`, que puede devolver el casco (6 mm de diferencia).
3. Renderer `WHA_Brushbuddy_Tinta`: `shadowCastingMode = Off` y `receiveShadows = false`. En Blender, el casco proyectando sombra dejaba todo el cuerpo a la sombra.
4. **Recomendado para Quest:** asignar al cuerpo un único material `StylizedLit` (lee el color de vértice), con `_OutlineWidth` ≈ 2,5, y apagar el renderer `WHA_Brushbuddy_Tinta`.
   - Pasa de 3 submallas más el casco a 1 material más el pase `InkOutline`: menos draw calls y el mismo estilo que el mundo.
   - La línea tiene ancho fijo en píxeles, se apaga lejos y obedece a `SetInkOutline`.
   - El pase extruye por `normalOS`, porque el FBX no trae la normal suavizada en tangent (w = ±2). Alcanza porque el cuerpo es todo suave.
5. `BrushbuddyRig.LiftProfile` (76° en total): con huesos de 12,5 cm el frente se para como en el manga, pero la cara termina mirando al cielo (`brushbuddy_cabeza_arriba.png`). Probar con ~60 % y resolver de paso el signo pendiente.
6. Revisar en Play con el cuerpo 2,5 veces más largo que el original:
   - las distancias de `BrushbuddyBrain` (`FollowStop`, `BehindPlayer`: que no aparezca encima del jugador);
   - el `GroundProbe`;
   - que el viento lo siga levantando (misma masa, más área).

**Probado:**
- tests 15/15;
- aparece en Play sin advertencias;
- a los 21 s estaba a 2,7 m detrás del jugador.

**Falta:**
- el signo de la inclinación de la cabeza (`BrushbuddyRig.LiftProfile`);
- el tamaño nuevo (1 m) junto al jugador, y el contorno, en PC y Quest;
- que el viento lo levante y que aterrice derecho;
- que huya del pasto en llamas;
- el rendimiento en Quest;
- ~~un chequeo en `HarnessPlaySmoke`~~ (hecho 2026-12-06).

Es solo local: no se sincroniza en red.

## 2b. Espejo de pie con reflejo (W4, KI-181)

Decidido con Tamara (2026-12-07): **reflejo real con ahorro en Quest**, **solo decorado** (no se agarra ni se rompe), en la **planta baja de la torre, junto a la puerta y mirando a quien entra** (lo armó Tamara a partir de «cuarto de la torre»).

- **Armado:** `Editor/Map/WhaMirror.Place(nombre, padre, Stylized.mat, posición, yaw)`. Pie y marco se hornean como los demás props WHA (StylizedLit + contorno); el marco va en su eje a 1,12 m, inclinado 5° hacia atrás como en el render. La luna pintada del FBX se reemplaza por un óvalo ("Luna") con el material `Materials/MirrorSurface.mat` (shader `Resources/MirrorSurface.shader`); los brillos pintados quedan por delante. Caja de colisión 0,84 × 1,86 × 0,28 m. La luna mira a +Z local.
- **Reflejo:** `World/PlanarMirror` (cuentas en `MirrorMath`, tests `MirrorMathTests`). Una cámara por ojo en VR (una en PC) dibuja a una RenderTexture con la vista reflejada y un plano de recorte oblicuo; la luna la lee en coordenadas de pantalla. Se ve el avatar local (capa LocalAvatar); no los brazos de primera persona ni la UI.
- **Ahorro:** solo dibuja si el jugador está adelante, a menos de 4 m y la luna entra en la vista (si no, queda el celeste pintado, con fundido de 0,25 s). Resolución: 50 % de la pantalla en PC, 35 % del ojo en VR (tope 1024 px). En VR sin sombras, sin contorno por pantalla (cámara tipo Reflection) y lejanía 18 m.
- **Smoke:** `CheckMirror` en `HarnessPlaySmoke` (dibuja de frente, se apaga de espaldas).
- **Lugar:** `WhaMirror.PlaceInTower` desde `TowerProps.Build`: 292°, a 3,9 m del eje, exento y mirando al pasillo de entrada; no tapa el atril ni el cartel de la entrada (324°) y queda a 1,6 m del contrapeso de la puerta. **Necesita Build.** Capturas: `Capturas/espejo_torre_entrada.png` (desde la puerta) y `espejo_torre_frente.png`.
- **Falta:** medir el costo en Quest (KI-181).

## 2c. Palanca de «Saltear tutorial» (terraza de la torre, 2026-12-07, PC2)

- `Tools/Blender/WHA/palanca.py` → `Muebles/SM_Palanca_Salteo.fbx` (utilidades copiadas de `muebles.py`; `--out=` para escribir el FBX en otra carpeta, `--sin-render`). Renders en `Docs/Referencias/WHA/render/palanca/` (antes/después, 3/4 y la placa) y medidas en `medidas_palanca.txt`.
- Piezas `P_Base` (pie, fajas, placa, mejillas y eje), `P_Palanca` (brazo, mango y perilla) y `P_Texto_0/1` (texto en Lora, `Art/Fonts/Lora-Regular.ttf`, plano y 2 mm delante de la placa crema; tinta violeta, sin casco; ~410 tris por línea con `resolution_u = 2`). 2085 tris + 1262 del contorno (que Unity no usa: lo da InkOutline). Pivot en el pie; el jugador llega por −Z, donde están la placa (centro a 0,73 m, justo bajo la faja de arriba) y la inclinación del brazo (−22°, como antes). La perilla es una bola de 11 cm en franjas; la punta llega a 1,418 m.
- Entra entero en el BoxCollider de siempre (centro (0; 0,72; −0,04), tamaño (0,42; 1,46; 0,46)); el FBX trae `COL_0` igual, solo de referencia. `MapTutorial.SkipLever` hornea el FBX con `WhaProps.BakePieces` y, si no existe, vuelve a las cajas viejas.
- El brazo es parte de la misma malla (no se mueve al usarla: `TutorialSkipLever` solo llama a `PlayerSpawn.Begin(true)`). Si después se quiere que baje, separar `P_Palanca` en su propio objeto con pivot en el eje (0; 0,985; 0).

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
- ~~Hacer el espejo con reflejo~~: hecho (§2b). `PlanarMirror` puede servir de base para el «ver el otro lado» de los portales.

## Cómo trabajar acá (lo que costó aprender)
- **Regenerar el mapa** después de tocar `MapStructures`: `MapBuilder.BuildFromMenu` en batch (`-batchmode -nographics -executeMethod SpellSimulator.EditorTools.Map.MapBuilder.BuildFromMenu -quit`). Commitear `Pradera.unity` y `Art/Generated/` junto con el código.
- **Coordinación con otras sesiones de Unity:** antes de abrir Unity, mirar que no haya otro `Unity.exe -projectPath …SpellSimulator` y crear el candado `Logs/unity.lock`; borrarlo al terminar.
- **Ruido del Editor:** no commitear materiales o settings que cambió el Editor (`Materials/*.mat` con propiedades nuevas de shaders ajenos, `OpenXRPackageSettings`, `ProjectSettings`, `.slnx`). Agregar archivos por ruta, nunca `git add -A`.
