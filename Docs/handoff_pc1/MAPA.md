# Traspaso MAPA (PC1, 2026-12-07)

## Hecho y verificado (en main)
- **Zona de entrenamiento vieja quitada** (8002263, eb6c9d1). Lo que solo se conseguía ahí se mudó al sur del Archivo:
  tienda de runas (piedra, metal, oro, con exhibidores que se reponen), sellos XL/XXL en el puesto de sellos y un taller
  (`WorkshopLayout`) con las herramientas de plantilla, el cinturón, el caballete y el lienzo gigante.
- Sin «training» en `WorldZones.json`, en el poste del Nexo ni en `LearningFlow`. En esa tanda: EditMode 880/880 y smoke PASS
  (chequeo «zona de entrenamiento vieja quitada…»). Capturas: `Docs/Capturas/mapa_zona_vieja_{antes,despues}*.png` y `mapa_bazar_sur.png`.
- Plan del bazar sur y caminos (`Docs/MAPA_TIENDAS_PLAN.md` + `Docs/Capturas/mapa_tiendas_plan.svg`): Tamara lo aprobó «tal cual».

## En la rama `wip/bazar-sur-y-estaciones-tutorial` (fce3f29), SIN compilar ni regenerar
- Bazar sur: los 5 puestos y el taller en un arco de r 18,6 m al sur del Archivo, de oeste a este: taller, plumas, lienzos,
  tintas, sellos y runas (`MapRestocker`, `WorkshopLayout`). Sellos XL/XXL en peanas delante del mostrador. Runas sueltas delante
  de su tienda (`RuneDemoRotation`, `MapBuilder` línea de `MapContraptions.Build`). Pórtico «TIENDAS» (`MapRestocker.BazaarGate`).
- Caminos (`ValleyShape.Paths`): agua recto, tramo puerta sur→calle `(0,-55.4)→(0,-58)`, sin enlace tierra→viento.
- Carteles: flecha «Tiendas» en el poste del Archivo y «Tiendas: por el sur» en `Sign_Archive_0`.
- Smoke (`HarnessPlaySmoke`): chequeo «bazar sur…» y postes con 20 palabras.
- Codex revisó el diff sin encontrar bugs; Antigravity escribió el código siguiendo `Logs/mapa_spec_tiendas_sur.md` (no versionado).
- **La rama mezcla esto con las estaciones del tutorial de TUTORIALES** (`MapTutorialStations`, `SealPlaque`, `TutorialChallenges`...).

**Hecho 2026-12-07:** bazar sur en `main` con la escena regenerada y smoke PASS. Quedan solo la captura `mapa_tiendas_despues.png` y mirar los puestos a mano; los pasos de abajo son históricos.

## Pasos para terminar
1. Separar: desde main, `git checkout wip/bazar-sur-y-estaciones-tutorial -- <rutas del bazar>` (MapRestocker, WorkshopLayout(+Tests),
   ValleyShape, Signposts, MapStructures.Archive, la línea de MapBuilder, el bloque «bazar sur» y «words == 20» de HarnessPlaySmoke,
   CHANGELOG, MAPA_TIENDAS_PLAN, `mapa_tiendas_antes.png`). Ojo: en MapRestocker, la linterna de ARTE (c13b938) ya está en main;
   revisar el diff hunk por hunk para no perderla.
2. Tomar el candado y compilar: EditMode verde. Ojo con `ValleyShapeTests` (caminos), `WorkshopLayoutTests` y `SignpostsTests`.
3. `MapBuilder.Build()` con turno y commitear la escena enseguida (con `ShopClothSlate.mat` si aparece). Si `Data/MapOverrides.json`
   queda con un Canvas 640x480, hacer `git checkout` de ese archivo.
4. `HarnessPlaySmoke.Run()`: «bazar sur», «zona vieja quitada», postes 20/20, «arte A2» (baldosas ≥ 6) y GlowTile.
5. Captura cenital `HarnessCapture` desde (−3, 80, −37) mirando abajo → `Docs/Capturas/mapa_tiendas_despues.png`; mirar que los puestos
   no se pisen (lienzos mide 6,5 m) y que el taller no toque el campo de fuego.

## Riesgos
- Arco ajustado (≈87° a r 18,6): si se pisan, abrir el radio o comprimir el taller (lienzo gigante en `WorkshopLayout`).
- Las runas sueltas y el papel gigante quedan cerca de la calle (r ≈ 14): mirar que no la invadan.
- La puerta sur cae en el vano del portal del Archivo (269°): se pasa al costado del portal; probar a mano que nadie lo cruce sin querer.
- Nada de esto se probó a mano (teclado/mouse ni VR).
