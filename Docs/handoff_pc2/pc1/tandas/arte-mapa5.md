# Tanda arte-mapa5: lo que faltaba del plan de estructuras y árboles CC0 como variedad (necesita Build)

Base: HEAD 1ae6e5d4 (más lo que está en el índice). Ninguno de los 4 archivos que toca tiene cambios en el índice ni en el árbol de trabajo.

## Qué ya estaba y qué agrega esta tanda
- **#1 y #3–#7 ya están en HEAD**: commit 056dd726 «estructuras #1 y #3-#7». Peñascos facetados, cabañas con tejas, cueva, atalaya con riostras en X y techo de tejas, menhires facetados, santuario con columnas y puestos con el kit de las tiendas.
- Contra la tabla de `arte-mapa/plan_estructuras_arboles.md` faltaban tres cosas, y esta tanda las agrega:
  - **#5 Atalaya:** baranda torneada y banderín.
    - Los 27 balaustres de caja pasan a 23 torneados (6 lados, perfil como el de la escalera de la torre). Las esquinas ya no se duplican.
    - En la punta del remate de latón va un mástil fino con un gallardete rojo de dos caras, con una ondita.
    - Los colliders de la baranda no cambian.
  - **#6 Menhires:** runas grabadas en dorado tenue (HDR leve, `RuneGlow`).
    - Cada uno de los 8 menhires lleva una columna de 2–3 runas tipo futhark en la cara del medio que mira al centro del círculo.
    - Cada trazo se apoya sobre los triángulos reales de la cara y sale 1,2 cm por su normal, así que no se hunde ni flota. Para eso `Boulder` ahora devuelve sus anillos.
    - Van en un objeto aparte, `StoneCircle_Runas`, con el material del mapa (el de la roca no hace HDR), sin sombra ni collider.
  - **#6 Santuario:** grietas y enredadera, solo malla.
    - Grietas oscuras en zigzag en el fuste de la columna entera (con una rama) y en la cara del dintel.
    - Una enredadera baja del dintel, pasa por encima del capitel y sigue por el fuste hasta ~1 m, con hojas alternadas de dos caras.
    - Una guía cuelga de la punta rota del dintel.
- **Árboles CC0 como variedad.** Los pinos que eligió Tamara no se tocan.
  - Algunos lugares de **roble o abedul** pasan a ser árboles del pack CC0 que ya está en el repo (`Art/Models/Trees`, Quaternius):
    - ~22 % de esos lugares, hasta **18 CommonTree**;
    - unos pocos robles lejos del centro, hasta **3 TwistedTree**.
  - La elección es determinista por lugar (`TreeBuilder.Cc0At`) y no usa el rng del mapa: no se mueve ningún otro árbol, roca ni nada.
  - **Por qué no el FBX tal cual:** los originales pesan 3.200–10.100 tris cada uno. Además, sus hojas son tarjetas con textura alfa, y eso no se puede hornear a color de vértice.
  - **Versión liviana** (`Tools/Blender/Trees/arboles_cc0_lite.py`):
    - el tronco y las ramas del original quedan reducidos (Decimate);
    - la copa se arma con bloques facetados (icosaedros deformados) en los racimos de hojas del original;
    - el origen queda en el pie del tronco.
  - Resultado:

    | Árbol | Tris | Alto |
    |---|---|---|
    | CommonTree 1/3/5 | 289 / 249 / 250 | 7,0 / 8,9 / 6,5 m |
    | TwistedTree 1/3 | 480 / 479 | llevado a 10,5 m |

    Mockup: `Docs/Capturas/arte_mapa5/arboles_cc0_mockup.png`.
  - `TreeBuilder.BuildCc0` los hornea igual que los WHA: lee el FBX legible y hace una submalla 0 con tronco y ramas (color de roble) y una submalla 1 con la copa (los tres verdes del roble, por material `Leaves_0/1/2`).
  - El GameObject sigue llamándose como la especie (`Oak`/`Birch`) y lleva una cápsula propia: común 0,35 × 3,2, retorcido 0,6 × 4.

## Tris (Quest)
- Árboles: tope de 18 × ~265 + 3 × ~480 ≈ 6,2k, menos los ~21 robles o abedules que reemplazan (~150 cada uno, ≈ 3,2k). Son **≈ +3k (de ~51k a ~54k)**. El log del Build da el número real: `[Mapa] … del pack CC0 N comunes y M retorcidos), T tris`.
- Atalaya: +0,8k (balaustres torneados). Runas: ~0,35k. Santuario: ~0,15k.

## Archivos
| Origen | Destino |
|---|---|
| `Logs/tanda/arte-mapa5/arte-mapa5.patch` | `git apply`: `MapStructures.cs`, `TreeBuilder.cs`, `MapBuilder.cs` (`BuildTrees`) y `Tests/EditMode/TreeBuilderTests.cs` (+1 test: los CC0 nunca caen en pinos y los retorcidos son pocos) |
| `Logs/tanda/arte-mapa5/Trees/Lite/*.fbx` (5) | `Assets/_Project/Art/Models/Trees/Lite/` (Unity crea las .meta; `WhaModelImportRules` ya cubre `Trees/` y los deja legibles) |
| `Logs/tanda/arte-mapa5/arboles_cc0_lite.py` | `Tools/Blender/Trees/arboles_cc0_lite.py` (regenera los FBX: `blender -b -P arboles_cc0_lite.py -- Tools/Blender/Trees Assets/_Project/Art/Models/Trees/Lite`) |
| `Logs/tanda/arte-mapa5/capturas.RunCommand.cs` | (no se instala) chequeo y capturas |

**Orden:** primero copiar los FBX (y dejar que Unity los importe), después aplicar el parche y hacer el Build. `BuildCc0` tira un error claro si no encuentra los FBX.

**Choques:** ninguno.
- Probé en un repo temporal `arte-mapa5.patch` y después `arte-mapa4/losa_agujero.patch` + `baranda_mapbuilder.patch` (sobre la copia de `altura5/MapTutorial.cs`): aplican juntos.
- arte-mapa4b no toca estos archivos.
- No toqué `WhaProps.cs`, que tiene cambios sin commitear de otra sesión: el árbol CC0 se lee en `TreeBuilder`.

## Compilación (offline)
Compilé contra una foto del índice (`git checkout-index`) con los 4 archivos parcheados encima, con los rsp de Library/Bee y referencias cruzadas a los dll recién compilados: **Runtime, Editor y Tests EditMode, 0 errores**. El script de capturas compila con el stub.
- Ojo: el árbol de trabajo hoy no compila por cosas a medio hacer de otras sesiones (`MapWindGarden` → `WindCatcher`, tests de manos y de la chuleta). Contra el índice sí compila.

## Chequeo y capturas (después del Build; uno por arreglo)
`capturas.RunCommand.cs` (Unity_RunCommand, en edición) registra:
- (1) árboles, cuántos CC0 y los tris de Trees;
- (2) tris de la atalaya;
- (3) las runas;
- (4) los tris del santuario.

Saca 5 capturas en `Docs/Capturas/arte_mapa5/`: `atalaya`, `menhires_runas`, `santuario_columna`, `arbol_cc0_comun` y `arbol_cc0_retorcido`.
- **Qué mirar:** que la copa de los CC0 salga verde. Si sale marrón, Unity nombró distinto los materiales del FBX (se esperan `Bark` y `Leaves_0/1/2`); avisame y lo ajusto.

## Commit (propuesto)
```
Mapa: baranda torneada y banderín en la atalaya, runas en los menhires, grietas y enredadera en el santuario, y árboles CC0 livianos entre robles y abedules

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
Pathspec: `Assets/_Project/Editor/Map/MapStructures.cs Assets/_Project/Editor/Map/TreeBuilder.cs Assets/_Project/Editor/Map/MapBuilder.cs Assets/_Project/Tests/EditMode/TreeBuilderTests.cs Assets/_Project/Art/Models/Trees/Lite Assets/_Project/Art/Models/Trees/Lite.meta Tools/Blender/Trees/arboles_cc0_lite.py Docs/Capturas/arte_mapa5/` (más la escena y las mallas del Build).

CHANGELOG: «Mapa: la atalaya tiene baranda torneada y banderín, los menhires runas doradas, el santuario grietas y enredadera; entre robles y abedules aparecen árboles CC0 (Quaternius) en versión liviana, hasta 18 comunes y 3 retorcidos, ≈ +3k tris (arte-mapa5).»
