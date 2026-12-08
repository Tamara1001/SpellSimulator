---
tags: [handoff, coordinacion]
---
# Reparto de la prueba de la última build (Tamara, 2026-12-08)

Tamara probó la build de la tanda 11 en PC, WebGL y Quest. Los puntos quedan repartidos entre la **PC1**, **Damián** y la **PC2**.

**Reglas comunes:**
- Cada uno es dueño de sus archivos (tabla de abajo). Si un arreglo necesita tocar archivos de otro, se avisa en este archivo o en
  `RESULTADOS_PC1.md` y no se toca.
- Commits en español con trailer `Co-Authored-By`, siempre con pathspec. Nunca `git add -A`, reset, stash ni `--amend` sobre lo ya pusheado.
- Redesigns: plan de media página y esperar el sí de Tamara.
- La PC2 no entra en Play ni regenera el mapa. Lo que necesita GPU o visor lo hace la PC1 (o Damián en lo suyo).

## Quién es dueño de qué (para no chocar)

| Archivos | Dueño |
|---|---|
| `Scripts/UI/MainMenu*.cs`, `Rendering/GraphicsQuality*.cs`, hoja de Ajustes | **PC1** (sesión `ui-menus`) |
| Volúmenes y perfiles de post-proceso (`Data/PostProcess*.asset`, `AdaptiveBloom`, `Rendering/*PostProcess*`), sombras y luces en los `Assets/Settings/*RPAsset*`, `MapSky`/luz del sol | **Damián** |
| `Player/PlayerInputReader.cs`, `Docs/GAME_DESIGN.md` (sección Controles), `Learning/GrimoireTexts.cs` (textos de controles), navegación del grimorio en VR | **Damián** |
| `VrArmsRig`, `VrFloatingHands`, manos de hand tracking, `Holdable`/agarre, `Net*`, `Brushbuddy*`, portales (`Casting/Portal*`, `World/*Portal*`), `Reactions/*`, follaje que reacciona | **PC2** |
| Escena (`Pradera.unity`, `Art/Generated`, `MapBaseline.json`), builds | **PC1** |

## PC1 (RTX 3080; también hace las builds)

1. **Rework de la UI del menú**, que ya está en curso en `ui-menus`: Multijugador (unirse a partidas, buscador de salas), Ajustes, Controles y Créditos.
2. **Ajustes de gráficos en PC, WEB y Quest** dentro de esa misma hoja de Ajustes. Ya existen los ajustes sueltos de la tanda 10 (`GraphicsOptions`:
   resolución 3D, sombras, bloom/HDR, contornos, partículas). Falta exponerlos bien en las tres plataformas y sumar lo que haga falta: distancia de
   sombras, calidad de post-proceso, densidad de follaje y pasto, y en Quest el render scale.
   - El post-proceso de VR lo hace Damián. Los ajustes leen los valores que él deje.
3. **Revisión visual con Play/visor**, para encontrar la causa y dejarla anotada o arreglarla si es un número:
   - **Suelo troceado:** a veces el suelo se ve partido. Hacé una captura y anotá dónde pasa y a qué distancia; puede ser el chunking de
     `Terrain`, el `SoftGround` de fisica-suelo, o el LOD.
   - **Pasto flotando muy alto:** desde la ventana del tutorial de la torre se ven hojitas flotando. Hacé una captura y anotá la posición. Pueden ser
     `GrassChunks`, las flores de `GrassFlowerHeads` del follaje de Lucio o las motitas de ambiente.
   - **Árboles con hojas low poly:** todavía hay árboles con las hojas viejas en vez de las nuevas de Lucio. Anotá cuáles y dónde (nombre en `Map/Trees`).
   - **Objetos muy low poly que quedarían mejor suavizados en Unity**, como las piedras: anotá la lista de objetos o mallas.
     La PC2 suma el suavizado en el Build (punto 7 de la PC2).
4. **Builds** (Quest, PC y WebGL, del mismo commit) y publicación. Antes de publicar en Meta, medí el APK real (`PC1_PENDIENTE.md`, punto 78).
5. **Chequeos de `PC1_PENDIENTE.md`** (tandas 9–12) y resultados en `RESULTADOS_PC1.md`.

## Damián (buena PC; post-proceso y controles)

Trabajá en tu rama (`damian`, desde `main`). Hacé `git merge origin/main` seguido y pusheá a `origin/damian`. El coordinador de la PC2 la mergea a `main`
cuando le avises (o la mergeás vos, si Tamara te lo pide). No toques los archivos de la PC1 ni los de la PC2 de la tabla.

1. **Post-proceso en VR:** quedó muy leve comparado con PC. Hay que recuperar el look (color, viñeta, bloom, lo que se pueda) dentro de lo que
   aguanta el Quest 3. Medí con el Quest conectado (OVR Metrics o el Profiler) y anotá los ms de GPU antes y después. Dejá los valores en un perfil
   o tabla que la hoja de Ajustes de la PC1 pueda leer (calidad baja, media y alta).
2. **Rango de la iluminación y las sombras:** al alejarse de las montañas, su iluminación se ve en bloques grandes y rotos. Puede ser la distancia y las
   cascadas de sombras de los `RPAsset`, el bias, la resolución del shadowmap o la niebla. Arreglalo en PC, WEB y Quest sin pasarte del
   presupuesto del Quest.
3. **Controles VR:**
   - **Sprint en VR:** por ejemplo, con un toque extra en L3 (clic del stick izquierdo) mientras caminás.
   - **Soltar y dejar flotando en VR:** en VR no se pueden dejar cosas flotando. Sacá la opción de «intercambiar entre las herramientas del
     inventario» y poné un botón directo para soltar, que respete «mantener para dejar flotando» como en PC.
   - **Grimorio:** con el grimorio abierto no se puede saltar. Quitalo. El grimorio se navega clickeando con el joystick (puntero) o con la mano, no
     con los botones de saltar y agacharse.
   - Si cambian controles, actualizá también `Docs/GAME_DESIGN.md` y `Learning/GrimoireTexts.cs` (fuente única de controles, ver CLAUDE.md).

4. **Nota de la PC2 (agarre13, tanda 13):** el agarre VR cambió y la sección Controles de `Docs/GAME_DESIGN.md` es tuya, así que no la toqué.
   Texto propuesto para el párrafo VR de Controles (también está en `Docs/handoff_pc2/pc1/tandas/agarre13.md`); integralo vos, y si hace
   falta también en `Learning/GrimoireTexts.cs`:
   - cambiar «(la mano en el borde de abajo, la cara hacia la cabeza)» por «(tomados del punto que apuntó el rayo, la cara de la tinta hacia la
     cabeza)»;
   - agregar: «Lo que se sostiene a distancia queda tomado del punto apuntado y se puede traer con el stick derecho hasta ~30 cm de la mano;
     el grimorio y los lienzos giran para quedar de frente.»

## PC2 (código, sin Play)

1. **Agarre VR (vr-agarre):**
   - **Libros y cuadernos:** en VR se agarran al revés.
   - **Punto de anclaje:** que sea donde apuntó el rayo. Si agarrás un libro de una esquina, queda tomado de ahí.
   - **Más precisión** al agarrar objetos.
   - **Rango del rayo:** se pueden alejar las cosas pero no acercarlas lo suficiente (una caja queda muy lejos). Tiene que dejar traerlas
     cerca del cuerpo.
2. **Manos y cuerpo (vr-manos):**
   - **Hand tracking:** las manos sin joystick no se ven riggeadas.
   - **Textura de las manos:** que siga el color de piel y la ropa del vestidor.
   - **Cuerpo:** mover la pelvis y la columna según el movimiento, y que los brazos se muevan desde más arriba (hombro).
   - **Movilidad y física del jugador:** mejorarlas, sin tocar `PlayerInputReader`, que es de Damián.
3. **Multijugador (multiplayer):**
   - **Sincronizar portales y Brushbuddy.**
   - **Cuerpo VR remoto:** sincronizar el movimiento completo, con el giro de la cabeza, las manos y el cuerpo.
   - **Contacto entre jugadores:** que se puedan pegar con las manos o tirarse objetos, y que eso los afecte.
4. **Brushbuddy (modelos + multiplayer):** el gusano pincel de cada jugador lo ven todos. Lleva un sombrerito igual al del jugador, con el color de
   su ropa.
5. **Portales:** que teletransporten objetos, no solo al jugador.
6. **Follaje que reacciona (física):** las hojas de los árboles desaparecen con viento y con fuego, y gotean con agua. Hay que extender
   `FoliageBurn`/`LeafBurst` de Lucio.
7. **Suavizado en el Build (arte-mapa):** objetos con normales suavizadas en Unity, como las piedras, sobre la lista que deje la PC1 (punto 3 de la PC1).
   Cuando la PC1 anote árboles con hojas viejas, el pasto flotante o el suelo troceado, la PC2 corrige la causa en el código del Build.
8. **Tooltips (hud-ui):** salen demasiado. Que aparezcan menos, solo cuando parezca que el jugador se frenó (quieto o mirando algo un rato).
