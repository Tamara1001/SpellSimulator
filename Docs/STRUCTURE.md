---
tags: [doc]
---
# Estructura

```
SpellSimulator/
├── CLAUDE.md / AGENTS.md         # reglas para agentes
├── README.md                     # presentación del proyecto
├── ArtSource/Avatars/           # .blend editable del avatar modular
├── Docs/                         # ← vault de Obsidian (esta documentación)
│   └── Graph/                    #   notas generadas por Graphify (ignorado en git)
├── graphify-out/                 # grafo de código (ignorado en git)
├── Assets/
│   ├── _Project/                 # ★ TODO lo propio vive acá
│   │   ├── Data/                 #   glyph-recognizer.onnx(+.data), glyph-class-to-idx.json,
│   │   │   ├── Dictionary/       #   sigils/*.json, signs/*.json (copiados de la referencia)
│   │   │   ├── Elements/         #   ElementLook: Fire, Water, Wind, Earth, Light
│   │   │   ├── Materials/        #   MaterialProfile: Madera, Papel, Piedra, Tela (+ ReactionTable.asset en Data/)
│   │   │   ├── Tools/            #   ToolDefinition: Lapiz, Pincel, Goma, Trapo
│   │   │   ├── Lore/glifos.json  #   nombres y explicaciones en español, glifos iniciales y libros
│   │   │   ├── PostProcess.asset #   VolumeProfile (bloom, tonemapping, color, viñeta) de Pradera
│   │   │   └── GlyphDictionary.asset
│   │   ├── Editor/               #   SpellSimulator.Editor.asmdef — harness, sync del diccionario, chequeos
│   │   │   └── Map/              #   MapBuilder, TowerBuilder, MapStructures (+ .Archive.cs, .FireField.cs y .WindField.cs: Archivo y campos de elemento), MapDetails, MapLab (mesa del Laboratorio; .Merge.cs y MeshPieces unen lo que no se mueve), MapBoardPaint (pinta la textura de los tableros del mapa), LowPolyMesh (generador del mapa)
│   │   ├── Materials/            #   Canvas, BrushMaterial, Pen, Eraser, Rag, Inkwell, Crate, VRPointer, SpellParticle(.shader) + Additive/Alpha, StylizedWater(.shader) + Water, GroundMark(.shader) + GroundMark, StylizedLit(.shader) + Stylized, Waterfall(.shader) + Waterfall, Sky, Stone, Cloth, Binarize(.shader)
│   │   ├── Prefabs/
│   │   │   ├── Objects/          #   PaperCanvas, Pen, Eraser, Tool
│   │   │   ├── Player/           #   Player (PCRIG + VRRIG)
│   │   │   ├── System/           #   SystemManagers, Canvas (UI), camaras, luz, EventSystem
│   │   │   └── VFX/              #   Fire (+Fire_VFX.vfx), Air, Earth, Light, Water, FireSpell_VFX.vfx
│   │   ├── Scenes/               #   Pradera.unity (mapa del modo Libre, build index 0) y Escena.unity (laboratorio de pruebas)
│   │   ├── Resources/VR/         #   FBX de brazos en primera persona con el clip VR_Grip_Reference
│   │   ├── Audio/                #   Synth/ (generado por Tools/Audio/synth_audio.py), Kenney/{RPG,Impact,Interface} (CC0, con License.txt)
│   │   ├── Art/Avatars/          # GenericAvatar.fbx, textura facial y materiales del avatar
│   │   ├── Art/Generated/        #   mallas generadas por MapBuilder (terreno, pinos, rocas, torre, muebles); no editar a mano
│   │   ├── Art/Models/WHA/       #   FBX de props de Witch Hat Atelier (baldosas, linterna de Coco + poste, pluma de Coco, varita de tinta, libro, marco y vista del Windowway, espejo y su soporte; el Brushbuddy riggeado va en Resources/WHA/); salen de Tools/Blender/wha_props.py
│   │   ├── Scripts/              #   SpellSimulator.Runtime.asmdef
│   │   │   ├── Learning/         #   GlyphLore, DiscoveryState, Discovery, LibraryBook, Grimoire, Grimoire.*.cs (partials por sección), GrimoireProgress (contadores, pistas), GrimoireLayout (diagramación calculada), GrimoireButton, LearningFlow + MapStageHighlighter (etapa sugerida en el tablero), ReadBeacon (faroles y estandartes que se prenden al leer)
│   │   │   ├── Audio/            #   AudioLibrary, AudioDirector, GameAudio, AmbientEmitter, FootstepAudio, CollisionAudio
│   │   │   ├── Canvas/           #   DrawingCanvas
│   │   │   ├── Casting/          #   SpellCaster, SealActivation, SealReader, SealRecord, StampPattern
│   │   │   ├── Combat/           #   Health, DamageTable, DamageModel, ImpactDamage, DamageNumbers
│   │   │   ├── Compiler/         #   GlyphAST, GlyphAstBuilder, SpellCompiler, SemanticRules, SpellQuality, SpellDirection, SpellIR, SpellPlan, PlanResolver
│   │   │   ├── Core/             #   DrawingData (Stroke, DrawingSession), GeometryUtils, StrokeCleaner, InkReservoir
│   │   │   ├── Debug/            #   DiagnosticBus, DiagnosticUIController   (namespace DebugTools)
│   │   │   ├── Glyphs/           #   GlyphDictionary, GlyphEntry, GlyphDictionaryAsset
│   │   │   ├── Input/Tools/      #   IDrawingTool, PenTool, EraserTool, RagTool
│   │   │   ├── Interfaces/       #   IInteractable, IUsable, HandType
│   │   │   ├── Lab/              #   Laboratorio: LabCatalog/LabVariableDef, LabParameterMath, LabCsv, LabMetricsMath, LabOverlayMath, LabSealBenchMath, LabBenchLayout, LabLensVisibility, LabGlyphIcons, LabPalette (puros); LabSealBench, LabField, LabFieldSlot, LabSketchPad (+ LabSketchPreview, puro), LabPageSet, LabPageTab, LabGlyphGrid, LabLensGate, LabBenchDisplay; LabParameters, LabDial, LabStepPlate, LabMaterializeButton, LabResetButton, LabSpawner, LabWindZone, LabMeasurements, LabSessionLog, LabCsvWriter, LabCounters, LabOverlay, InkLenses
│   │   │   ├── Output/           #   SpellOutputController, SpellManifestation, MagicField, ElementLook, SealFrame, SealFeedback; Bodies/EarthShapes (muros, puentes, estacas), RockSpell, RockMath
│   │   │   ├── Parsing/          #   RingDetector, StrokeGrouper, PartitionGrouper (apagado), SymbolCandidate, SealParser
│   │   │   ├── Player/           #   PlatformDetector, PlayerInputReader, PlayerMovement, PlayerLook, PlayerInteractor, ObjectMover, FocusMode, InkSupply, Haptics, VrArmsRig (brazos VR y PC), PcArmsMath
│   │   │   ├── Reactions/        #   ReactionModel, MaterialProfile, ReactionTable, ElementReactive, MagicWorld, BurnEffect, Shatter, FracturedProp, FractureMath, WorldResetter, WaterVolume, WaterEffects, GroundSurface, GroundReactions, GroundMarks, RockRise, MarkFade
│   │   │   ├── Recognition/      #   TensorRasterizer, GlyphClassifier, SentisGlyphClassifier, GlyphPrediction (+ClassificationMath), PoseMath; segunda opinión por plantillas (en PC): ShapeMatcher, TemplateRecognizer, SecondOpinion, DecompositionScorer
│   │   │   └── World/            #   Companion/ (Brushbuddy: cerebro puro, cuerpo, rig y spawner), PhysicalTool, ToolDefinition, PhysicalCanvas, Inkwell, Respawnable, PinnedBody, SealBreaker, TrainingDummy, Stamp, FaceCamera, SealTrigger, Movable, CanvasPile, DisplayStock (exhibidores de los puestos del Archivo), BrushTier, CanvasRestocker, CanvasFactory, Inscribable, InscribedDecal, SplitSealHalf, Breakable/Indestructible, MeshCut, MeshBreaker, Flutter, KeepUpright, Portal/PortalDials/PortalRing (portales con anillos; ver WHA_MODELOS); Map/ValleyShape
│   │   ├── Tests/EditMode/       #   SpellSimulator.Tests.EditMode.asmdef — Parsing, Recognition, Compiler, modelo
│   │   └── Tests/Fixtures/       #   Sellos reales grabados (SealRecord .json) para SealFixtureTests
│   ├── Settings/                 # URP assets (PC_RPAsset, renderers, volume profiles)
│   ├── XR/, XRI/                 # settings de OpenXR / XR Interaction Toolkit (generados)
│   ├── Samples/                  # samples importados (XRI Starter Assets; los usa el prefab Player) — no editar
│   ├── TextMesh Pro/
│   └── InputSystem_Actions.inputactions  # default de Unity, NO usado (input por código)
├── Packages/manifest.json
└── ProjectSettings/
```

## Red (multijugador)
- `Scripts/Net/`: `NetSession` (sala por Relay/IP directa), `NetPlayer` (avatar de red), `NetHud`, `ClientNetworkTransform`.
- `Scripts/Player/AvatarAppearance.cs`, `AvatarPalette.cs` (colores del cuerpo liviano) y `AvatarCatalog.cs` resuelven el perfil y sus variantes. `Scripts/Learning/Grimoire.Avatar.cs` contiene las páginas del personaje y `Resources/Avatar/Catalog.asset` guarda sus referencias de arte; al lado, `AvatarLiviano.fbx` es el cuerpo que se ve. Los scripts que rehacen cuerpo, pelos 7 y 9 y la propuesta de manos están en `Tools/Blender/Avatar/`.
- `Scripts/Net/World/`: `NetWorld` (mundo compartido), `NetBody`, `NetBodyMath`, `NetCanvasSync` (trazos), `NetCast` + `SpellIRCodec` (lanzamiento), `NetSpawn` (cuerpos creados en juego), `NetDuel` + `DuelArena` (Duelo en red y su arena); reglas puras en `Scripts/Combat/DuelMatch.cs`.
- `Scripts/Player/Spectator/`: `SpectatorCamera` (modo espectador para grabar: F8, tomas y director) y `SpectatorMath` (cuentas puras, con tests). En `Scripts/Core/`: `SpectatorState` (la red esconde el avatar propio) y `SpellActivity` (aviso local de hechizos ajenos).
- `Scripts/Trailer/` (trailer regrabable, [TRAILER_PLAN](TRAILER_PLAN.md)): `TrailerActor` (jugador de mentira con cuerpo, lienzo y pluma), `TrailerDirector` (corre una toma), `TrailerShotData` (formato de `Data/Trailer/shots.json`) y `TrailerMath` (cuentas puras, con tests). En `Editor/Trailer/`: `TrailerRecorder` (menús «SpellSimulator → Trailer», Unity Recorder), `TrailerMontage` (borrador con ffmpeg según `Data/Trailer/edit.json`), `TrailerInput` (entrada de PC grabada en `Data/Trailer/Input/`), `HarnessTrailer` (smoke) y `HarnessTrailerInput` (prueba con teclado virtual).
- `Scripts/Net/Bots/`: `BotOptions`, `NetBot` (jugadores automaticos; ver HARNESS).
- `Editor/`: `NetSetup` (avatar de red), `HarnessNetSmoke`, `HarnessBots`, `BotBuild`.

## Visuales de PC

- `Scripts/Rendering/PcVisuals.cs` localiza el volumen sumergido de la cámara. `UnderwaterRendererFeature.cs` y `Materials/UnderwaterTint.shader` tiñen la geometría que queda bajo la superficie. Se sigue editando `Data/PostProcess.asset` desde el Volume de Pradera.
- `Scripts/Rendering/AdaptiveBloomRendererFeature.cs` y `Materials/BloomAdaptationLuminance.shader` miden la luz en la cámara de juego. `AdaptiveBloom.cs` aplica el umbral mediante un Volume temporal y `AdaptiveBloomMath.cs` define las bandas de luz y la transición.
- `Scripts/Rendering/VrPostProcess.cs` aplica los valores de color y bloom de VR para Bajo, Medio y Alto sin editar el perfil de Pradera.
- `Scripts/Rendering/AdaptiveBloomSettings.cs` define los ajustes de `Data/PcAdaptiveBloom.asset`. `Editor/AdaptiveBloomWindow.cs` los edita y muestra las lecturas en Play.
- `Editor/PcVisualBaseline.asset` guarda el perfil de referencia del commit `beec929`.
- `Editor/PcVisualComparison.cs` agrega el menú de comparación en Play.

## Dónde va cada cosa nueva
| Tipo | Lugar |
|---|---|
| Script runtime | `Assets/_Project/Scripts/<Modulo>/` (crear módulo nuevo = carpeta + namespace) |
| Mundo reactivo (materiales, fuego, fractura) | `Scripts/Reactions/` (namespace `SpellSimulator.Reactions`) |
| Herramienta de editor | `Assets/_Project/Editor/` |
| Test | `Assets/_Project/Tests/EditMode/` (o `PlayMode/`) |
| VFX Graph / prefab de efecto | `Assets/_Project/Prefabs/VFX/` |
| Modelos 3D / texturas | `Assets/_Project/Art/{Models,Textures}/` |
| Datos (JSON, ScriptableObjects) | `Assets/_Project/Data/` |
