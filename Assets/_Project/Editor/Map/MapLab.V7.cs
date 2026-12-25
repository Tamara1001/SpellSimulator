using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.Lab;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Laboratorio v7, etapa E3 (Docs/LABORATORIO_V7_PLAN.md §2b-§4), dispuesto en arco al frente en L20a (<see cref="LabArcLayout"/>,
    /// Logs/tanda/laboratorio20.md): reemplaza la consola v6 (dos alas y atril) por los muebles
    /// elegidos por Tamara (escritorio B «boticario», atril alto B de columna y vista previa A con LANZAR, FBX de
    /// Tools/Blender/WHA/laboratorio.py) y dos tableros alzados detrás de los escritorios. Mismas funciones que el v6, todo con botones por toque
    /// (<see cref="LabPokeButton"/>: dedo en VR, clic en PC):
    /// - escritorio izquierdo: todos los sigilos y todos los signos (fichas), receta, cantidad de signos, tamaño del papel, tinta,
    ///   anillo (hueco) y «Reiniciar sello»;
    /// - escritorio derecho: objetos del campo (P y 1-4), los 8 atajos del papel, + caja / viento / fuego, «Limpiar efectos»,
    ///   «Borrar elegido», «Borrar todo», «Reiniciar entorno» y «Borrar dibujo»;
    /// - atril alto a la derecha: el lienzo de siempre (<see cref="LabSketchPad"/>, lapicera equipada y Tab);
    /// - vista previa al frente: «Vas a lanzar» (<see cref="LabBenchDisplay"/>) y LANZAR;
    /// - panel avanzado (sobre el escritorio del sello) y panel del objeto elegido y el entorno (sobre el del campo): flechas ◀ ▶ por variable sobre un
    ///   <see cref="LabControl"/> enlazado (<see cref="LabControlBinding"/>), que además se puede arrastrar o girar con la rueda.
    /// Los muebles quedan fijos; papel, cajas, viento y fuego se mueven con los controles (y los objetos con la mano, E3b).
    /// Marco del banco: origen donde se para el jugador, +Z hacia la pista. Los nombres de los botones del v6 que mira el smoke
    /// (<c>LabBench</c>, <c>LabClearEffects</c>, <c>LabLaunch</c>...) se conservan.
    /// </summary>
    public static partial class MapLab
    {
        // ---------------------------------------------------------------- medidas v7 (del banco, en metros)

        private const string DeskModel = "SM_Lab_Escritorio", EaselModel = "SM_Lab_AtrilAlto", PreviewModel = "SM_Lab_VistaPrevia";
        private const string ButtonModel = "SM_Lab_Boton", ArrowModel = "SM_Lab_BotonFlecha", TileModel = "SM_Lab_Ficha", PlateModel = "SM_Lab_Rotulo";

        // Laboratorio 20 (L20a): todo en un arco al frente (LabArcLayout), nada detrás; sin foco sobre la vista previa.
        private static readonly Vector3 DeskLeftLocal = LabArcLayout.Point(-LabArcLayout.DeskDeg, LabArcLayout.DeskRadius);
        private static readonly Vector3 DeskRightLocal = LabArcLayout.Point(LabArcLayout.DeskDeg, LabArcLayout.DeskRadius);
        private static readonly Vector3 EaselLocal = LabArcLayout.Point(LabArcLayout.EaselDeg, LabArcLayout.EaselRadius);
        private static readonly Vector3 PreviewLocal = LabArcLayout.Point(LabArcLayout.PreviewDeg, LabArcLayout.PreviewRadius);
        private static readonly Vector3 AdvancedPanelLocal = LabArcLayout.Point(-LabArcLayout.DeskDeg, LabArcLayout.HutchRadius);
        private static readonly Vector3 EnvironmentPanelLocal = LabArcLayout.Point(LabArcLayout.DeskDeg, LabArcLayout.HutchRadius);

        // Escritorio B (laboratorio.py desk_B): tablero de 0,9 × 0,55 m inclinado 18°, frente a 0,86 m; superficie centrada en
        // (0, 0,968, −0,006) con normal (0, cos 18°, −sin 18°) y «subida» (0, sin 18°, cos 18°); ancho ±0,45 y fondo ±0,289 m.
        private static readonly Vector3 DeskSurface = new Vector3(0f, 0.9683f, -0.0062f);
        private static readonly Vector3 DeskNormal = new Vector3(0f, 0.951057f, -0.309017f), DeskUpSlope = new Vector3(0f, 0.309017f, 0.951057f);
        // Atril alto B: lienzo de 0,55 m centrado a 1,45 m, inclinado 15° hacia atrás.
        private static readonly Vector3 EaselBoard = new Vector3(0f, 1.45f, 0f);
        private static readonly Vector3 EaselNormal = new Vector3(0f, 0.258819f, -0.965926f), EaselUp = new Vector3(0f, 0.965926f, 0.258819f);
        private const float EaselCanvasSize = 0.52f;
        // Vista previa A: pergamino centrado en (−0,07, 0,91, 0,03) inclinado 35° y LANZAR (tapa arriba) en (0,24, 0,855, −0,05);
        // en L20b el LANZAR grande (hongo de 14 cm) va encima del aro del FBX.
        private static readonly Vector3 PreviewParchment = new Vector3(-0.07f, 0.91f, 0.03f);
        private static readonly Vector3 PreviewNormal = new Vector3(0f, 0.819152f, -0.573576f), PreviewUp = new Vector3(0f, 0.573576f, 0.819152f);
        private static readonly Vector3 LaunchFace = new Vector3(0.24f, 0.855f, -0.05f);

        /// <summary>Altura de la cara del botón (tope de la tapa) sobre su base en SM_Lab_Boton / SM_Lab_BotonFlecha.</summary>
        private const float ButtonFaceY = 0.033f;
        /// <summary>
        /// L22: cuánto se entierra la base del marco en la superficie (m). El escritorio y los tableros son macizos (sin huecos): con la
        /// cara al ras, la tapa quedaba en el mismo plano que la madera (z-fighting) y al hundirse se metía adentro con su número; el
        /// marco dorado no se veía. Ahora el botón se apoya: el marco asoma 8 mm y la tapa hundida del todo queda por encima.
        /// </summary>
        private const float FrameSink = 0.004f;
        /// <summary>L22: altura de la cara del botón sobre la superficie (m, a escala 1).</summary>
        private const float ButtonLift = ButtonFaceY - FrameSink;
        /// <summary>Media huella del botón a escala 1 (tecla de 0,069 m con marco de 0,074 m).</summary>
        private const float ButtonHalf = 0.037f;
        private const float ArrowScale = 0.86f;
        // L20b: − / + con ícono (en los tableros más grandes que en los escritorios), barra de valor y textos más grandes.
        private const float StepScaleDesk = 1f, StepScalePanel = 1.15f;
        private static readonly Color MinusCap = new Color(0.88f, 0.64f, 0.54f), PlusCap = new Color(0.64f, 0.8f, 0.56f);
        private static readonly Color BarTrack = new Color(0.36f, 0.27f, 0.18f), BarFill = new Color(1f, 0.74f, 0.3f);
        private const float BarDepth = 0.009f;
        private const float LaunchRadius = 0.07f;
        /// <summary>Texto sobre las superficies del v7: 5 mm arriba (no titila con el tablero).</summary>
        private const float SurfaceTextY = 0.005f;
        private const float GlyphPitch = 0.066f, GlyphSize = 0.058f;

        private static readonly Color Sage = new Color(0.52f, 0.62f, 0.47f);
        private static readonly Color SageDark = new Color(0.34f, 0.44f, 0.3f);
        private static readonly Color CapWood = new Color(0.68f, 0.5f, 0.3f);
        private static readonly Color[] InkCaps = { new Color(0.2f, 0.16f, 0.24f), new Color(0.79f, 0.28f, 0.25f), new Color(0.27f, 0.45f, 0.7f) };

        // ---------------------------------------------------------------- banco v7

        /// <summary>
        /// Banco v7: cuelga de <c>Map/Lab/LabBench</c> (origen = punto de pie). Configura el <see cref="LabSealBench"/> y el
        /// <see cref="LabField"/> igual que el v6 y arma los muebles nuevos con sus botones por toque.
        /// </summary>
        private static LabSealBench BenchV7(Transform root, Material material, float floor, SpellCaster caster, Transform trackOrigin, LabSpawner spawner)
        {
            var benchGo = Child(root, "LabBench", new Vector3(0f, floor, StandZ));
            Transform bench = benchGo.transform;
            var sealBench = benchGo.AddComponent<LabSealBench>();
            var iconMaterial = AssetDatabase.LoadAssetAtPath<Material>(IconMaterialPath);
            if (iconMaterial == null) Debug.LogWarning($"[MapLab] no se encontro {IconMaterialPath}: las fichas de glifos no se veran.");

            // Papel de prueba en el campo. Arranca acostado en el piso («Piso», tanda lab25): lo acuesta el banco en runtime (ApplyPaper).
            // En la escena queda de pie sobre ese punto, sin enterrarse.
            var fieldPaper = Child(root, "LabFieldPaper", Vector3.zero).transform;
            float paperLift = LabSealBenchMath.PaperCenterHeight(LabSealSpec.DefaultPaperHeight, 0f, LabSealSpec.DefaultPaperSize);
            Vector3 paperAt = trackOrigin.TransformPoint(new Vector3(0f, paperLift, TrackStart + LabSealSpec.DefaultPaperDistance));
            DrawingCanvas paper = ClonePaper(fieldPaper, "LabBenchPaper", LabSealSpec.DefaultPaperSize, paperAt, root.rotation, true);
            if (paper == null) Debug.LogWarning("[MapLab] falta PaperCanvas en la escena: el banco no tiene papel de prueba.");
            Vector3 paperGround = GroundAt(root, new Vector3(0f, 0f, TrackStart + LabSealSpec.DefaultPaperDistance));
            var ring = Part("LabFieldRing", root, SelectionRingMesh(), material, Vector3.zero, Quaternion.identity);
            ring.transform.position = paperGround + Vector3.up * 0.03f;
            ring.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            LabSketchPad pad = TallEasel(bench, material, caster);

            var so = new SerializedObject(sealBench);
            so.FindProperty("canvas").objectReferenceValue = paper;
            so.FindProperty("caster").objectReferenceValue = caster;
            so.FindProperty("trackOrigin").objectReferenceValue = trackOrigin;
            so.FindProperty("trackStart").floatValue = TrackStart;
            so.FindProperty("sketchPad").objectReferenceValue = pad;
            var files = so.FindProperty("spellFiles");
            List<TextAsset> spells = SpellFiles();
            files.arraySize = spells.Count;
            for (int i = 0; i < spells.Count; i++) files.GetArrayElementAtIndex(i).objectReferenceValue = spells[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            var field = Child(root, "LabField", Vector3.zero).AddComponent<LabField>();
            Assign(field, "bench", sealBench);
            Assign(field, "spawner", spawner);
            Assign(field, "selectionRing", ring.transform);

            SealDesk(bench, material, sealBench, iconMaterial);
            FieldDesk(bench, material, sealBench);
            PreviewStand(bench, material, sealBench, caster);
            GuideBoard(bench, material, sealBench);
            GrimoireLectern(bench, material, sealBench);
            FieldGhosts(root, material, spawner);
            AdvancedPanel(bench, material, sealBench);
            EnvironmentPanel(bench, material, sealBench);
            LampsV7(bench, material);
            ResultsBoard(bench, material, caster);
            ToolTable(bench, material);
            FoldFixed(bench);   // al final: los muebles ya tienen todas sus piezas quietas
            return sealBench;
        }

        // ---------------------------------------------------------------- muebles

        /// <summary>Mueble FBX del laboratorio (malla horneada con el origen del modelo) con un collider sólido de cuerpo.</summary>
        private static Transform Furniture(Transform bench, Material material, string name, string model, Vector3 local, Quaternion rotation,
            Vector3 colliderCenter, Vector3 colliderSize, System.Func<string, bool> include = null)
        {
            var go = Part(name, bench, LabMesh(model, "Lab7_" + model + (include != null ? "_Body" : ""), include), material, local, rotation);
            var col = go.AddComponent<BoxCollider>();
            col.center = colliderCenter;
            col.size = colliderSize;
            go.isStatic = true;
            return go.transform;
        }

        /// <summary>Malla de un FBX de <c>Laboratorio/</c>, cacheada por nombre; <paramref name="capTint"/> pinta la madera clara (tapas).</summary>
        private static Mesh LabMesh(string model, string meshName, System.Func<string, bool> include = null, Color? capTint = null)
        {
            if (meshes.TryGetValue(meshName, out Mesh mesh)) return mesh;
            System.Func<string, Color, Color> recolor = null;
            if (capTint.HasValue)
            {
                Color tint = capTint.Value;
                recolor = (mat, c) => mat != null && mat.IndexOf("WoodLight", System.StringComparison.OrdinalIgnoreCase) >= 0 ? tint : c;
            }
            mesh = WhaProps.PiecesMesh(WhaProps.Lab + model, meshName, recolor, include);
            meshes[meshName] = mesh;
            return mesh;
        }

        /// <summary>Marco de la superficie inclinada de un escritorio: +X a lo ancho, +Z subiendo hacia el fondo, +Y la normal.</summary>
        private static Transform DeskSurfaceFrame(Transform desk)
        {
            var s = Child(desk, "Surface", DeskSurface).transform;
            s.localRotation = Quaternion.LookRotation(DeskUpSlope, DeskNormal);
            return s;
        }

        /// <summary>Escritorio en el arco: <paramref name="deg"/> = su rumbo (mira al jugador).</summary>
        private static Transform Desk(Transform bench, Material material, string name, Vector3 local, float deg)
            => Furniture(bench, material, name, DeskModel, local, LabArcLayout.Facing(deg), new Vector3(0f, 0.43f, 0f), new Vector3(0.9f, 0.86f, 0.55f));

        /// <summary>
        /// Escritorio izquierdo: el sello básico. Filas (de atrás hacia el jugador): sigilos; signos y receta; cantidad de signos y
        /// tamaño del papel; tinta, anillo y «Reiniciar sello».
        /// </summary>
        private static void SealDesk(Transform bench, Material material, LabSealBench sealBench, Material iconMaterial)
        {
            Transform desk = Desk(bench, material, "LabDesk_Seal", DeskLeftLocal, -LabArcLayout.DeskDeg);
            Transform s = DeskSurfaceFrame(desk);

            var sigilName = RowTitle(s, "Title_Sigil", -0.37f, 0.225f, "Sigilo");
            GlyphGrid(s, material, LabSealVarId.Sigil, new Vector3(0.08f, 0f, 0.225f), 10, 1, sigilName, "Sigilo", sealBench, iconMaterial);
            var signName = RowTitle(s, "Title_Sign", -0.37f, 0.08f, "Signo");
            GlyphGrid(s, material, LabSealVarId.SignType, new Vector3(-0.06f, 0f, 0.08f), 7, 3, signName, "Signo", sealBench, iconMaterial);
            // Tamara (lab30): sin «Receta» en el escritorio; los hechizos se cargan desde la copia del grimorio del atril (LabGrimoireLectern).

            RowTitle(s, "Title_Count", -0.37f, -0.085f, "Cantidad");
            OptionRow(s, material, sealBench, LabSealVarId.SignCount, "LabOpt_SignCount", -0.235f, -0.085f, 0.075f,
                new[] { "0", "1", "2", "3", "4" }, new[] { 0f, 1f, 2f, 3f, 4f }, null, true);
            BenchStepper(s, material, sealBench, LabSealVarId.PaperSize, "Tamaño del papel", 0.315f, -0.085f, 0.09f, 0.1f);

            RowTitle(s, "Title_Ink", -0.37f, -0.215f, "Tinta");
            OptionRow(s, material, sealBench, LabSealVarId.Ink, "LabOpt_Ink", -0.235f, -0.215f, 0.075f,
                LabSealBenchMath.InkNames, new[] { 0f, 1f, 2f }, InkCaps, false);
            BenchStepper(s, material, sealBench, LabSealVarId.RingGap, "Anillo (hueco)", 0.115f, -0.215f, 0.095f, 0.11f);
            var reset = TouchButton(s, material, "LabSealDefault", ButtonModel, new Vector3(0.31f, 0f, -0.215f), 1f, NeutralButton, out Transform resetCap);
            var resetAction = reset.AddComponent<LabBenchButton>();
            resetAction.Configure(LabBenchAction.ResetSeal, sealBench, resetCap.GetComponent<MeshRenderer>());
            Poke(reset, resetCap, 1f, "Reiniciar sello", resetAction);
            ButtonLabel(s, "LabSealDefault_Label", new Vector3(0.31f, 0f, -0.262f), 0.16f, "Reiniciar sello", TextAlignmentOptions.Center, 0.14f);
        }

        /// <summary>
        /// Escritorio derecho: el campo y el entorno. Filas: objetos del campo (P, 1-4) y «Borrar dibujo»; los 8 atajos del papel en
        /// dos filas; agregar y limpiar; borrar y reiniciar.
        /// </summary>
        private static void FieldDesk(Transform bench, Material material, LabSealBench sealBench)
        {
            Transform desk = Desk(bench, material, "LabDesk_Field", DeskRightLocal, LabArcLayout.DeskDeg);
            Transform s = DeskSurfaceFrame(desk);

            RowTitle(s, "Title_Objects", -0.37f, 0.215f, "Objetos");
            for (int i = 0; i < LabField.SlotCount; i++)
            {
                var slot = TouchButton(s, material, "LabFieldSlot_" + i, ButtonModel, new Vector3(-0.235f + i * 0.075f, 0f, 0.215f), 1f,
                    i == 0 ? Color.Lerp(LabPalette.Paper, Color.white, 0.55f) : BoxGroup, out Transform cap);
                var slotComp = slot.AddComponent<LabFieldSlot>();
                slotComp.Configure(i, cap.GetComponent<MeshRenderer>());
                EditorUtility.SetDirty(slotComp);
                Poke(slot, cap, 1f, i == 0 ? "Elegir el papel de prueba" : "Elegir la caja " + i, slotComp);
                CapText(cap, i == 0 ? "P" : i.ToString());
            }
            var clearDrawing = TouchButton(s, material, "LabClearDrawing", ButtonModel, new Vector3(0.2f, 0f, 0.215f), 1f, NeutralButton, out Transform clearCap);
            var clearAction = clearDrawing.AddComponent<LabBenchButton>();
            clearAction.Configure(LabBenchAction.ClearDrawing, sealBench, clearCap.GetComponent<MeshRenderer>());
            Poke(clearDrawing, clearCap, 1f, "Borrar dibujo", clearAction);
            ButtonLabel(s, "LabClearDrawing_Label", new Vector3(0.2f + 0.045f + 0.1f, 0f, 0.215f), 0.2f, "Borrar dibujo", TextAlignmentOptions.Left);

            // Atajos del papel (sin «Personalizada»: esa la pone el banco solo cuando se mueve el papel a mano).
            RowTitle(s, "Title_Poses", -0.37f, 0.06f, "Atajo");
            int poses = Mathf.Min(8, LabSealBenchMath.PaperPoseNames.Length - 1);
            var poseButtons = new LabPokeButton[poses];
            var poseValues = new float[poses];
            for (int i = 0; i < poses; i++)
            {
                float u = -0.22f + (i % 4) * 0.16f, v = i < 4 ? 0.115f : 0.005f;
                var go = TouchButton(s, material, "LabOpt_PaperPose_" + i, ButtonModel, new Vector3(u, 0f, v), 1f, LabPalette.Paper, out Transform cap);
                poseButtons[i] = Poke(go, cap, 1f, "Atajo: " + LabSealBenchMath.PaperPoseNames[i], null);
                poseValues[i] = i;
                ButtonLabel(s, go.name + "_Label", new Vector3(u + 0.04f + 0.0425f, 0f, v), 0.085f, LabSealBenchMath.PaperPoseNames[i], TextAlignmentOptions.Left, 0.13f);
            }
            var poseRow = Child(s, "LabOpt_PaperPose", Vector3.zero).AddComponent<LabOptionRow>();
            poseRow.Configure(sealBench, LabSealVarId.PaperPose, poseButtons, poseValues, null);
            OptionMark(poseRow, poseButtons[0], material);
            EditorUtility.SetDirty(poseRow);

            // Agregar y limpiar.
            MaterializeTouch(s, material, LabSpawnKind.Box, "+ Caja", BoxGroup, -0.4f, -0.115f);
            MaterializeTouch(s, material, LabSpawnKind.Wind, "+ Viento", WindGroup, -0.18f, -0.115f);
            MaterializeTouch(s, material, LabSpawnKind.Fire, "+ Fuego", FireGroup, 0.04f, -0.115f);
            BenchTouch(s, material, sealBench, LabBenchAction.ClearEffects, "LabClearEffects", "Limpiar efectos", NeutralButton, 0.24f, -0.115f);
            // Borrar y reiniciar.
            BenchTouch(s, material, sealBench, LabBenchAction.DeleteSelected, "LabDeleteSelected", "Borrar elegido", DeleteButton, -0.4f, -0.225f);
            BenchTouch(s, material, sealBench, LabBenchAction.DeleteAll, "LabDeleteAll", "Borrar todo", DeleteButton, -0.14f, -0.225f);
            var reset = TouchButton(s, material, "LabReset", ButtonModel, new Vector3(0.12f, 0f, -0.225f), 1f, NeutralButton, out Transform resetCap);
            var resetComp = reset.AddComponent<LabResetButton>();
            Assign(resetComp, "highlight", resetCap.GetComponent<MeshRenderer>());
            Poke(reset, resetCap, 1f, "Reiniciar entorno", resetComp);
            ButtonLabel(s, "LabReset_Label", new Vector3(0.12f + 0.045f + 0.11f, 0f, -0.225f), 0.22f, "Reiniciar entorno", TextAlignmentOptions.Left);
        }

        /// <summary>Atril alto (derecha, girado hacia el jugador) con el lienzo de dibujo de siempre en su tablero.</summary>
        private static LabSketchPad TallEasel(Transform bench, Material material, SpellCaster caster)
        {
            Quaternion facing = Quaternion.LookRotation(Flat(EaselLocal).normalized);
            // Collider solo del pie y la columna: el tablero lo ocupa el collider del lienzo (la lapicera tiene que llegar).
            Transform easel = Furniture(bench, material, "LabEasel", EaselModel, EaselLocal, facing, new Vector3(0f, 0.55f, 0f), new Vector3(0.62f, 1.1f, 0.62f));

            Vector3 centerLocal = EaselBoard + EaselNormal * 0.012f;
            var padGo = Child(easel, "LabSketchPad", centerLocal);
            Vector3 centerWorld = easel.TransformPoint(centerLocal);
            DrawingCanvas canvas = ClonePaper(padGo.transform, "LabSketchCanvas", EaselCanvasSize, centerWorld, Quaternion.identity, false);
            if (canvas != null)
            {
                MeshFilter mf = canvas.GetComponent<MeshFilter>();
                Vector3 surface = SurfaceNormal(mf);
                Quaternion rot = LabSealBenchMath.FaceRotation(surface, easel.TransformDirection(EaselNormal), easel.TransformDirection(EaselUp));
                canvas.transform.rotation = rot;
                Vector3 offset = mf != null && mf.sharedMesh != null ? Vector3.Scale(mf.sharedMesh.bounds.center, canvas.transform.lossyScale) : Vector3.zero;
                canvas.transform.position = centerWorld - rot * offset;
                foreach (var c in canvas.GetComponentsInChildren<Collider>(true))
                {
                    c.enabled = true;
                    c.isTrigger = false;
                }
            }
            else Debug.LogWarning("[MapLab] falta PaperCanvas: el atril alto no tiene lienzo.");

            // Ayuda en el listón de abajo, de cara al jugador.
            Vector3 ledge = EaselBoard - EaselUp * 0.33f + EaselNormal * 0.075f;
            // textos24: la Tab es de PC; en VR la vista de frente es el clic del stick derecho (DeviceText cambia el texto en el juego).
            var padHint = Text(easel, "PadHint", ledge, Quaternion.LookRotation(-EaselNormal, EaselUp), new Vector2(0.62f, 0.035f), 0.19f, TextDark,
                "Dibujá con tu lapicera · [Tab]: vista completa");
            padHint.gameObject.AddComponent<SpellSimulator.World.DeviceText>().Setup(padHint, "Dibujá con tu lapicera · [Tab]: vista completa",
                "Dibujá con tu lapicera · [Stick der.] clic: de frente", "Dibujá con tu lapicera");

            var pad = padGo.AddComponent<LabSketchPad>();
            pad.Configure(canvas, caster);
            EditorUtility.SetDirty(pad);
            return pad;
        }

        /// <summary>Vista previa (frente, baja): «Vas a lanzar» en el pergamino y LANZAR al costado.</summary>
        private static void PreviewStand(Transform bench, Material material, LabSealBench sealBench, SpellCaster caster)
        {
            Transform stand = Furniture(bench, material, "LabPreview", PreviewModel, PreviewLocal, LabArcLayout.Facing(LabArcLayout.PreviewDeg),
                new Vector3(0f, 0.39f, 0f), new Vector3(0.66f, 0.78f, 0.42f), n => !n.StartsWith("P_Lanzar_Tapa", System.StringComparison.Ordinal));

            // L20b: LANZAR grande (hongo rojo de 14 cm con collar dorado) sobre el aro del FBX; la tapa se hunde con el dedo. Un aro
            // dorado alrededor late cuando se puede lanzar y una leyenda arriba dice qué se lanza o por qué no (LabLaunchCue).
            var launch = Child(stand, "LabLaunch", LaunchFace + Vector3.up * 0.012f);
            var launchCol = launch.AddComponent<BoxCollider>();
            launchCol.isTrigger = true;
            launchCol.center = new Vector3(0f, -0.015f, 0f);
            launchCol.size = new Vector3(LaunchRadius * 2f + 0.02f, 0.08f, LaunchRadius * 2f + 0.02f);
            Mesh haloMesh = Cached("Lab20_LaunchHalo", () =>
            {
                var b = new LowPolyMesh();
                b.Frustum(Matrix4x4.identity, LaunchRadius + 0.026f, LaunchRadius + 0.026f, -0.036f, -0.033f, 24, RingGlow);   // aro que late
                return b;
            });
            var halo = Part("Halo", launch.transform, haloMesh, material, Vector3.zero, Quaternion.identity);
            halo.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Mesh collarMesh = Cached("Lab20_LaunchCollar", () =>
            {
                var b = new LowPolyMesh();
                b.Frustum(Matrix4x4.identity, LaunchRadius + 0.01f, LaunchRadius + 0.006f, -0.034f, -0.022f, 24, Brass);
                return b;
            });
            Fixed(Part("Collar", launch.transform, collarMesh, material, Vector3.zero, Quaternion.identity));
            Mesh capMesh = Cached("Lab20_LaunchCap", () =>
            {
                var b = new LowPolyMesh();
                b.Frustum(Matrix4x4.identity, LaunchRadius * 0.62f, LaunchRadius * 0.62f, -0.03f, -0.016f, 16, Brass, false);
                b.Frustum(Matrix4x4.identity, LaunchRadius, LaunchRadius * 0.86f, -0.016f, -0.002f, 24, LaunchColor);
                b.Frustum(Matrix4x4.identity, LaunchRadius * 0.86f, LaunchRadius * 0.55f, -0.002f, 0.006f, 24, LaunchColor);
                return b;
            });
            var cap = Part("Cap", launch.transform, capMesh, material, Vector3.zero, Quaternion.identity);
            var capLabel = Text(cap.transform, "Label", new Vector3(0f, 0.0075f, 0f), Lying, new Vector2(LaunchRadius * 1.6f, 0.04f), 0.235f, TextLight, "LANZAR");
            capLabel.fontStyle = FontStyles.Bold;
            var launchAction = launch.AddComponent<LabBenchButton>();
            launchAction.Configure(LabBenchAction.Launch, sealBench, cap.GetComponent<MeshRenderer>());
            EditorUtility.SetDirty(launchAction);
            launch.AddComponent<LabPokeButton>().Configure(new Vector2(LaunchRadius, LaunchRadius), cap.transform, "LANZAR", launchAction);
            var caption = Text(launch.transform, "LaunchCaption", new Vector3(0f, 0.06f, 0.085f), Quaternion.Euler(25f, 0f, 0f), new Vector2(0.24f, 0.035f), 0.17f,
                TextDark, "Lanza el sello armado");
            caption.fontStyle = FontStyles.Bold;
            LabCaptionCard.Place(caption); // la tarjeta la arma LabLaunchCue al despertar
            var cue = launch.AddComponent<LabLaunchCue>();
            cue.Configure(sealBench, launchAction, halo.GetComponent<MeshRenderer>(), caption);
            EditorUtility.SetDirty(cue);

            // Pergamino: encabezado, hechizo grande y los datos (LabSealSummary.ScreenRows), legibles desde el punto de pie.
            var screen = Child(stand, "LabScreen", PreviewParchment + PreviewNormal * 0.02f).transform;
            screen.localRotation = Quaternion.LookRotation(PreviewUp, PreviewNormal);
            var head = Text(screen, "Title", new Vector3(0f, 0.002f, 0.112f), Lying, new Vector2(0.34f, 0.035f), 0.24f, new Color(0.35f, 0.17f, 0.06f), "Vas a lanzar");
            head.fontStyle = FontStyles.Bold | FontStyles.SmallCaps;
            var spell = Text(screen, "Spell", new Vector3(0f, 0.002f, 0.066f), Lying, new Vector2(0.4f, 0.06f), 0.42f, TextDark, "-");
            spell.fontStyle = FontStyles.Bold;
            int[] screenRows = LabSealSummary.ScreenRows;
            float pitch = Mathf.Min(0.036f, 0.15f / Mathf.Max(1, screenRows.Length));
            var rows = new TextMeshPro[screenRows.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i] = Text(screen, "Row_" + i, new Vector3(0f, 0.002f, 0.02f - i * pitch), Lying, new Vector2(0.38f, 0.03f), 0.21f, TextDark,
                    LabSealSummary.RowLabel(screenRows[i]) + "   -");
                rows[i].alignment = TextAlignmentOptions.Left;
            }
            var display = screen.gameObject.AddComponent<LabBenchDisplay>();
            var so = new SerializedObject(display);
            so.FindProperty("bench").objectReferenceValue = sealBench;
            so.FindProperty("spellText").objectReferenceValue = spell;
            var rowsProp = so.FindProperty("rowTexts");
            rowsProp.arraySize = rows.Length;
            for (int i = 0; i < rows.Length; i++) rowsProp.GetArrayElementAtIndex(i).objectReferenceValue = rows[i];
            so.FindProperty("caster").objectReferenceValue = caster;
            so.ApplyModifiedPropertiesWithoutUndo();

            var arrow = Part("LabPaperArrow", bench.parent, ArrowMesh(), material, Vector3.zero, Quaternion.identity);
            arrow.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Assign(display, "paperArrow", arrow.transform);
            EditorUtility.SetDirty(display);
        }

        // ---------------------------------------------------------------- L20c: tablero central y fantasmas del campo

        private static readonly Color WindGhostGlow = new Color(0.8f, 1.6f, 2.2f), FireGhostGlow = new Color(2.4f, 1.1f, 0.35f);
        private const float MirrorSize = 0.2f;

        /// <summary>
        /// L20c: tablero bajo detrás de la vista previa (no tapa el campo: queda por debajo de la línea de la pista). A la izquierda,
        /// el espejo del lienzo del atril alto (<see cref="LabCanvasMirror"/>: lo que se dibuja o el sello que arman los controles,
        /// sin girar la cabeza); a la derecha, la guía de 3 pasos (<see cref="LabStepGuide"/>).
        /// </summary>
        private static void GuideBoard(Transform bench, Material material, LabSealBench sealBench)
        {
            // 0,5 m de ancho: entra entre las esquinas de adelante de los escritorios (x = ±0,275 a z ≈ 1,07).
            const float width = 0.5f, height = 0.32f, bottom = 0.97f, thickness = 0.025f;
            float centerY = bottom + height * 0.5f;
            Quaternion tilt = Quaternion.Euler(12f, 0f, 0f);
            Vector3 center = new Vector3(0f, centerY, 0f);
            var b = new LowPolyMesh();
            foreach (float sx in new[] { -0.235f, 0.235f })
            {
                b.Box(Matrix4x4.Translate(new Vector3(sx, centerY * 0.5f, 0.03f)), new Vector3(0.03f, centerY, 0.03f), WoodB);
                b.Box(Matrix4x4.Translate(new Vector3(sx, 0.015f, 0.03f)), new Vector3(0.06f, 0.03f, 0.16f), WoodB);
            }
            b.Box(Matrix4x4.TRS(center, tilt, Vector3.one), new Vector3(width, height, thickness), WoodA, Plank);
            b.Box(Matrix4x4.TRS(center + tilt * new Vector3(0f, 0f, -thickness * 0.5f - 0.003f), tilt, Vector3.one), new Vector3(width - 0.02f, height - 0.02f, 0.006f), Sage);
            b.Box(Matrix4x4.TRS(center + tilt * new Vector3(0f, 0f, -thickness * 0.5f - 0.007f), tilt, Vector3.one), new Vector3(width - 0.05f, height - 0.05f, 0.003f), PlaqueCream);
            var board = Part("LabGuideBoard", bench, Save("Lab20_GuideBoard", b), material, PreviewLocal + new Vector3(0f, 0f, 0.28f), LabArcLayout.Facing(0f));   // detrás del pedestal (fondo a z = 0,96)
            board.isStatic = true;

            Vector3 n = tilt * Vector3.back, up = tilt * Vector3.up;
            var face = Child(board.transform, "Face", center + n * (thickness * 0.5f + 0.009f)).transform;
            face.localRotation = Quaternion.LookRotation(up, n);

            // Espejo del lienzo del atril: misma malla y material que el lienzo, orientado como en el atril (LabCanvasMirror le pasa la
            // instancia con la RenderTexture en runtime).
            const float mirrorU = -0.115f, mirrorV = -0.02f;
            DrawingCanvas source = sealBench != null && sealBench.SketchPad != null ? sealBench.SketchPad.Canvas : null;
            MeshFilter sourceMf = source != null ? source.GetComponent<MeshFilter>() : null;
            var sourceRenderer = source != null ? source.GetComponent<MeshRenderer>() : null;
            if (sourceMf != null && sourceMf.sharedMesh != null && sourceRenderer != null)
            {
                var mirror = new GameObject("LabCanvasMirror");
                mirror.transform.SetParent(face, false);
                mirror.AddComponent<MeshFilter>().sharedMesh = sourceMf.sharedMesh;
                var mr = mirror.AddComponent<MeshRenderer>();
                mr.sharedMaterial = sourceRenderer.sharedMaterial;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                float k = MirrorSize / EaselCanvasSize;
                Vector3 world = face.TransformPoint(new Vector3(mirrorU, 0.002f, mirrorV));
                mirror.transform.localScale = Vector3.one;
                Vector3 lossy = source.transform.lossyScale * k;
                Vector3 parentScale = face.lossyScale;
                mirror.transform.localScale = new Vector3(lossy.x / parentScale.x, lossy.y / parentScale.y, lossy.z / parentScale.z);
                Quaternion rot = LabSealBenchMath.FaceRotation(SurfaceNormal(sourceMf), face.up, face.forward);
                mirror.transform.rotation = rot;
                Vector3 offset = Vector3.Scale(sourceMf.sharedMesh.bounds.center, mirror.transform.lossyScale);
                mirror.transform.position = world - rot * offset;
                var link = mirror.AddComponent<LabCanvasMirror>();
                link.Configure(source);
                EditorUtility.SetDirty(link);
            }
            else Debug.LogWarning("[MapLab] el atril alto no tiene lienzo: el tablero central queda sin espejo.");
            Text(face, "MirrorTitle", new Vector3(mirrorU, SurfaceTextY, 0.105f), Lying, new Vector2(0.22f, 0.026f), 0.14f, new Color(0.3f, 0.2f, 0.1f), "Así queda tu sello");

            // Guía de 3 pasos.
            Mesh disk = Cached("Lab20_StepDisk", () =>
            {
                var d = new LowPolyMesh();
                d.Frustum(Matrix4x4.identity, 0.022f, 0.022f, 0f, 0.003f, 16, RingGlow);
                return d;
            });
            var disks = new Renderer[LabStepGuideMath.StepCount];
            var labels = new TextMeshPro[LabStepGuideMath.StepCount];
            for (int i = 0; i < LabStepGuideMath.StepCount; i++)
            {
                float v = 0.08f - i * 0.08f;
                var diskGo = Part("Step" + (i + 1), face, disk, material, new Vector3(0.02f, 0f, v), Quaternion.identity);
                diskGo.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                disks[i] = diskGo.GetComponent<MeshRenderer>();
                var num = Text(diskGo.transform, "Number", new Vector3(0f, 0.004f, 0f), Lying, new Vector2(0.04f, 0.04f), 0.26f, TextDark, (i + 1).ToString());
                num.fontStyle = FontStyles.Bold;
                labels[i] = Text(face, "StepLabel" + (i + 1), new Vector3(0.05f + 0.095f, SurfaceTextY, v), Lying, new Vector2(0.19f, 0.032f), 0.17f, TextDark,
                    LabStepGuideMath.Labels[i]);
                labels[i].alignment = TextAlignmentOptions.Left;
                labels[i].fontStyle = FontStyles.Bold;
            }
            var guide = board.AddComponent<LabStepGuide>();
            guide.Configure(sealBench, disks, labels);
            EditorUtility.SetDirty(guide);
        }

        /// <summary>Inclinación del tablero del atril del grimorio (° desde la vertical, hacia atrás): 40° sobre la horizontal.</summary>
        private const float LecternTilt = 50f;
        /// <summary>Alto del centro del tablero del grimorio: el de los atriles de libro (atriles24; antes 1,0 m).</summary>
        private const float GrimoireBoardY = CanvasDesigns.BookLecternY;
        /// <summary>atriles25 (Tamara: «sin el palo del costado»): el botón «Grimorio» va en una ménsula al extremo derecho (+X) de la repisa
        /// del atril, por fuera de la tabla (el libro no lo tapa) y un poco hacia el jugador. Es la cara de arriba del estante.</summary>
        private static Vector3 GrimoireShelfLocal(Vector2 size, Quaternion tilt)
        {
            Vector3 up = tilt * Vector3.up, normal = tilt * Vector3.back;
            Vector3 ledge = new Vector3(0f, GrimoireBoardY, 0f) - up * (size.y * 0.5f + 0.011f);
            return ledge + normal * 0.04f + Vector3.right * (size.x * 0.5f + 0.07f) + Vector3.up * 0.015f;
        }

        /// <summary>
        /// L20d: atril del grimorio a la izquierda del arco (<see cref="LabArcLayout.GrimoireDeg"/>). Tablero inclinado con un tope
        /// abajo, donde se acopla el MISMO grimorio del jugador (<see cref="LabGrimoireLectern"/>), y a su derecha (hacia el frente)
        /// un estante con el botón «Grimorio» (<see cref="LabBenchAction.OpenGrimoire"/>).
        /// </summary>
        private static void GrimoireLectern(Transform bench, Material material, LabSealBench sealBench)
        {
            Vector2 size = LabArcLayout.GrimoireSize;
            Quaternion tilt = Quaternion.Euler(LecternTilt, 0f, 0f);
            Vector3 boardCenter = new Vector3(0f, GrimoireBoardY, 0f);
            Vector3 normal = tilt * Vector3.back;   // cara del tablero: hacia el jugador y arriba
            var b = new LowPolyMesh();
            // atriles25: el atril de libro estándar (D), tabla maciza con repisa abajo donde el libro «apoya».
            var (colCenter, colSize) = CanvasDesigns.BookStand(b, Matrix4x4.identity, boardCenter, LecternTilt, size, 0f, 0f);
            var lectern = Part("LabGrimoireLectern", bench, Save("Lab20_GrimoireLectern", b), material,
                LabArcLayout.Point(LabArcLayout.GrimoireDeg, LabArcLayout.GrimoireRadius), LabArcLayout.Facing(LabArcLayout.GrimoireDeg));
            lectern.isStatic = true;
            var col = lectern.AddComponent<BoxCollider>();
            col.center = colCenter;
            col.size = colSize;

            // Pose del libro: centrado sobre el tablero, un poco por encima, inclinado igual (+Z alejándose del jugador).
            var dock = Child(lectern.transform, "GrimoireDock", boardCenter + normal * 0.03f).transform;
            dock.localRotation = tilt;

            // lab30: copia propia del grimorio, fija en el atril y siempre abierta en Hechizos (no se lleva ni se cierra). Se copian los
            // campos del grimorio del jugador (diccionario, hechizos, materiales) y Grimoire.UpdateLabFixed la abre cuando hay catálogo.
            SpellSimulator.Learning.Grimoire playerBook = null;
            foreach (var g in Object.FindObjectsByType<SpellSimulator.Learning.Grimoire>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (!g.IsLabCopy) playerBook = g;
            if (playerBook != null)
            {
                var copyGo = Child(dock, "LabGrimoire", Vector3.zero);
                var copy = copyGo.AddComponent<SpellSimulator.Learning.Grimoire>();
                EditorUtility.CopySerialized(playerBook, copy);
                copy.MarkAsLabCopy();
                EditorUtility.SetDirty(copy);
            }
            else Debug.LogWarning("[MapLab] no hay Grimoire en la escena: el atril del laboratorio queda sin la copia del grimorio.");

            var comp = lectern.AddComponent<LabGrimoireLectern>();
            comp.Configure(dock, bench, sealBench);
            EditorUtility.SetDirty(comp);
        }

        /// <summary>
        /// L20c: fantasmas del campo (<see cref="LabFieldGhosts"/>): flecha en el piso donde aparece el viento y aro donde prende el
        /// fuego, con las variables actuales. Solo emisivo, sin sombras ni colliders.
        /// </summary>
        private static void FieldGhosts(Transform root, Material material, LabSpawner spawner)
        {
            if (spawner == null) return;
            var sso = new SerializedObject(spawner);
            var windAnchor = sso.FindProperty("windAnchor").objectReferenceValue as Transform;
            var fireAnchor = sso.FindProperty("fireAnchor").objectReferenceValue as Transform;
            if (windAnchor == null || fireAnchor == null) { Debug.LogWarning("[MapLab] el spawner no tiene anclas de viento o fuego: sin fantasmas."); return; }
            Mesh arrow = Cached("Lab20_WindGhost", () =>
            {
                var b = new LowPolyMesh();
                b.Box(Matrix4x4.Translate(new Vector3(0f, 0.005f, 0.36f)), new Vector3(0.08f, 0.01f, 0.72f), WindGhostGlow);
                b.Box(Matrix4x4.TRS(new Vector3(-0.07f, 0.005f, 0.86f), Quaternion.Euler(0f, 40f, 0f), Vector3.one), new Vector3(0.07f, 0.01f, 0.26f), WindGhostGlow);
                b.Box(Matrix4x4.TRS(new Vector3(0.07f, 0.005f, 0.86f), Quaternion.Euler(0f, -40f, 0f), Vector3.one), new Vector3(0.07f, 0.01f, 0.26f), WindGhostGlow);
                return b;
            });
            Mesh ring = Cached("Lab20_FireGhost", () =>
            {
                var b = new LowPolyMesh();
                const int dashes = 20;
                for (int i = 0; i < dashes; i++)
                {
                    float a = i * 360f / dashes;
                    Quaternion q = Quaternion.Euler(0f, a, 0f);
                    b.Box(Matrix4x4.TRS(q * new Vector3(0f, 0.005f, 1f), q, Vector3.one), new Vector3(0.17f, 0.01f, 0.05f), FireGhostGlow);
                }
                return b;
            });
            var windGo = Part("LabGhost_Wind", root, arrow, material, Vector3.zero, Quaternion.identity);
            var fireGo = Part("LabGhost_Fire", root, ring, material, Vector3.zero, Quaternion.identity);
            foreach (var go in new[] { windGo, fireGo }) go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var ghosts = windGo.AddComponent<LabFieldGhosts>();
            ghosts.Configure(windAnchor, fireAnchor, windGo.transform, fireGo.transform, windGo.GetComponent<MeshRenderer>(), fireGo.GetComponent<MeshRenderer>());
            EditorUtility.SetDirty(ghosts);
            // Pose inicial con los valores por defecto del catálogo (en runtime la pone LabFieldGhosts.Apply).
            windGo.transform.position = windAnchor.position + Vector3.up * 0.03f;
            windGo.transform.localScale = new Vector3(1f, 1f, LabGhostMath.WindLength(6f));
            fireGo.transform.position = fireAnchor.position + Vector3.up * 0.03f;
        }

        // ---------------------------------------------------------------- tableros sobre los escritorios

        /// <summary>Panel avanzado (alzado detrás del escritorio del sello): el resto de las variables del sello, flechas ◀ ▶.</summary>
        private static void AdvancedPanel(Transform bench, Material material, LabSealBench sealBench)
        {
            Transform s = StandingPanel(bench, material, "LabPanel_Advanced", AdvancedPanelLocal, "Sello avanzado",
                "Tocá las flechas para cambiar un paso. También arrastrá o usá la [Rueda]; doble [Clic]: valor inicial.",
                "Tocá las flechas para cambiar un paso.");
            var items = new (Ctl ctl, string label)[]
            {
                (new Ctl(LabSealVarId.SigilScale, LabControlKind.Slider, "Tamaño del sigilo"), "Tamaño del sigilo"),
                (new Ctl(LabSealVarId.RingFill, LabControlKind.Slider, "Llenado"), "Llenado del anillo"),
                (new Ctl(LabSealVarId.BaseAngle, LabControlKind.Slider, "Ángulo"), "Ángulo de los signos"),
                (new Ctl(LabSealVarId.TurnDeg, LabControlKind.Selector, "Sentido"), "Hacia adentro / afuera"),
                (new Ctl(LabSealVarId.SignLength, LabControlKind.Slider, "Largo"), "Largo del signo"),
                (new Ctl(LabSealVarId.SignDistance, LabControlKind.Slider, "Distancia"), "Distancia del signo"),
                (new Ctl(LabSealVarId.Asymmetry, LabControlKind.Slider, "Asimetría"), "Asimetría"),
                (new Ctl(LabSealVarId.Tremor, LabControlKind.Slider, "Temblor"), "Prolijidad (temblor)"),
                (new Ctl(LabSealVarId.PaperFace, LabControlKind.Selector, "Disparo"), "Sentido del disparo"),
                (new Ctl(LabSealVarId.PenWidth, LabControlKind.Selector, "Pluma"), "Grosor de pluma"),
            };
            PanelSteppers(s, material, sealBench, items);
        }

        /// <summary>Panel del objeto elegido y el entorno (alzado detrás del escritorio del campo): posición del objeto, masa, viento y fuego.</summary>
        private static void EnvironmentPanel(Transform bench, Material material, LabSealBench sealBench)
        {
            Transform s = StandingPanel(bench, material, "LabPanel_Environment", EnvironmentPanelLocal, "Objeto elegido y entorno",
                "Elegí un objeto en el escritorio (P = papel) y movelo con las flechas. Viento y fuego cambian en vivo.");
            var items = new (Ctl ctl, string label)[]
            {
                (new Ctl(LabFieldVar.X, LabControlKind.Slider, "Lado"), "Lado"),
                (new Ctl(LabFieldVar.Distance, LabControlKind.Slider, "Distancia"), "Distancia"),
                (new Ctl(LabFieldVar.Yaw, LabControlKind.Slider, "Giro"), "Giro"),
                (new Ctl(LabFieldVar.Height, LabControlKind.Slider, "Altura"), "Altura"),
                (new Ctl(LabFieldVar.Tilt, LabControlKind.Slider, "Inclinación"), "Inclinación"),
                (new Ctl(LabVariableId.Mass, LabControlKind.Selector, "Masa caja"), "Masa de la caja"),
                (new Ctl(LabVariableId.WindYaw, LabControlKind.Slider, "Dirección"), "Viento: dirección"),
                (new Ctl(LabVariableId.WindSpeed, LabControlKind.Slider, "Velocidad"), "Viento: velocidad"),
                (new Ctl(LabVariableId.FireSeedRadius, LabControlKind.Slider, "Semilla"), "Fuego: semilla"),
                (new Ctl(LabVariableId.FireDecay, LabControlKind.Slider, "Merma"), "Fuego: debilitamiento"),
                (new Ctl(LabVariableId.FireMaxGenerations, LabControlKind.Selector, "Generac."), "Fuego: generaciones"),
            };
            PanelSteppers(s, material, sealBench, items);
        }

        /// <summary>
        /// Tablero de pie (madera con marco salvia, inclinado 12° hacia atrás, centro a LabArcLayout.HutchCenterY) mirando al jugador, con título arriba y
        /// tira de ayuda abajo (<see cref="LabHelpStrip"/>). Devuelve el marco de su cara: +X a lo ancho, +Z hacia arriba, +Y la normal.
        /// </summary>
        private static Transform StandingPanel(Transform bench, Material material, string name, Vector3 local, string title, string idle, string idleVr = null)
        {
            // L20a: alzado detrás del escritorio (el borde de abajo pasa por encima del respaldo del escritorio, 1,22 m), pies cortos
            // que no se meten debajo del escritorio.
            const float width = 0.98f, height = 0.8f, centerY = LabArcLayout.HutchCenterY, thickness = 0.04f;
            Quaternion tilt = Quaternion.Euler(12f, 0f, 0f);
            Vector3 center = new Vector3(0f, centerY, 0f);
            var b = new LowPolyMesh();
            foreach (float sx in new[] { -0.42f, 0.42f })
            {
                b.Box(Matrix4x4.Translate(new Vector3(sx, centerY * 0.5f, 0.05f)), new Vector3(0.05f, centerY, 0.05f), WoodB);
                b.Box(Matrix4x4.Translate(new Vector3(sx, 0.02f, 0.05f)), new Vector3(0.08f, 0.04f, LabArcLayout.HutchSize.y), WoodB);
            }
            b.Box(Matrix4x4.TRS(center, tilt, Vector3.one), new Vector3(width, height, thickness), WoodA, Plank);
            // Marco salvia y cara crema.
            b.Box(Matrix4x4.TRS(center + tilt * new Vector3(0f, 0f, -thickness * 0.5f - 0.004f), tilt, Vector3.one), new Vector3(width - 0.03f, height - 0.03f, 0.008f), Sage);
            b.Box(Matrix4x4.TRS(center + tilt * new Vector3(0f, 0f, -thickness * 0.5f - 0.009f), tilt, Vector3.one), new Vector3(width - 0.07f, height - 0.07f, 0.004f), PlaqueCream);
            // Copete: listón salvia oscuro arriba con dos remates de latón.
            b.Box(Matrix4x4.TRS(center + tilt * new Vector3(0f, height * 0.5f + 0.02f, 0f), tilt, Vector3.one), new Vector3(width + 0.04f, 0.04f, 0.06f), SageDark);
            foreach (float sx in new[] { -1f, 1f })
                b.Frustum(Matrix4x4.TRS(center + tilt * new Vector3(sx * (width * 0.5f + 0.01f), height * 0.5f + 0.04f, 0f), tilt, Vector3.one), 0.025f, 0.01f, 0f, 0.05f, 8, Brass);

            var panel = Part(name, bench, Save("Lab7_" + name, b), material, local, Quaternion.LookRotation(Flat(local).normalized));
            var col = panel.AddComponent<BoxCollider>();   // solo las patas (la cara la ocupan los botones por toque)
            float legs = centerY - height * 0.5f;
            col.center = new Vector3(0f, legs * 0.5f, 0.05f);
            col.size = new Vector3(0.9f, legs, 0.1f);
            panel.isStatic = true;

            Vector3 n = tilt * Vector3.back, up = tilt * Vector3.up;
            var face = Child(panel.transform, "Face", center + n * (thickness * 0.5f + 0.011f)).transform;
            face.localRotation = Quaternion.LookRotation(up, n);
            var titleText = Text(face, "Title", new Vector3(0f, SurfaceTextY, height * 0.5f - 0.055f), Lying, new Vector2(width - 0.12f, 0.048f), 0.34f,
                new Color(0.3f, 0.2f, 0.1f), title);
            titleText.fontStyle = FontStyles.Bold;
            var help = Text(face, "Help", new Vector3(0f, SurfaceTextY, -height * 0.5f + 0.045f), Lying, new Vector2(width - 0.12f, 0.045f), 0.15f, TextDark, idle);
            help.textWrappingMode = TextWrappingModes.Normal;
            var strip = panel.AddComponent<LabHelpStrip>();
            strip.Configure(help, panel.transform, idle, idleVr);
            EditorUtility.SetDirty(strip);
            return face;
        }

        /// <summary>Flechas ◀ ▶ en dos columnas y hasta 6 filas sobre la cara de un tablero de pie.</summary>
        private static void PanelSteppers(Transform face, Material material, LabSealBench sealBench, (Ctl ctl, string label)[] items)
        {
            // Una sola placa encendida por tablero: se muda a la lectura apuntada (LabControl.SetHovered). Apenas más grande que la fija.
            var hover = Part("HoverPlate", face, LabMesh(PlateModel, "Lab7_Plate"), material, Vector3.zero, Quaternion.identity).GetComponent<MeshRenderer>();
            hover.transform.localScale = Vector3.Scale(PlateScale(PanelPlateWidth), new Vector3(1.01f, 1.07f, 1.01f));
            hover.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            hover.enabled = false;
            for (int i = 0; i < items.Length; i++)
            {
                float u = i % 2 == 0 ? -0.235f : 0.235f;
                float v = 0.24f - (i / 2) * 0.105f;
                ControlStepper(face, material, sealBench, items[i].ctl, items[i].label, u, v, hover);
            }
        }

        /// <summary>Ancho (m) de la ventanita de lectura en los tableros de pie.</summary>
        private const float PanelPlateWidth = 0.19f;

        /// <summary>Escala de la placa del FBX (0,14 m de ancho) para una lectura de <paramref name="width"/> m.</summary>
        private static Vector3 PlateScale(float width) => new Vector3(width / 0.14f, 1f, 1.6f);

        /// <summary>
        /// Una variable con flechas sobre un <see cref="LabControl"/>: rótulo arriba, ventanita con la lectura (es el control: también
        /// se arrastra o gira con la rueda, doble clic = valor inicial) y ◀ ▶ por toque a los costados.
        /// </summary>
        private static void ControlStepper(Transform face, Material material, LabSealBench sealBench, Ctl c, string label, float u, float v,
            Renderer hoverPlate)
        {
            const float half = 0.165f, plateWidth = PanelPlateWidth;
            var ctlGo = Child(face, "LabCtl_" + c.Key, new Vector3(u, 0f, v));
            var box = ctlGo.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 0.015f, 0f);
            box.size = new Vector3(plateWidth, 0.03f, 0.05f);
            var plate = Fixed(Part("Plate", ctlGo.transform, LabMesh(PlateModel, "Lab7_Plate"), material, Vector3.zero, Quaternion.identity));
            plate.transform.localScale = PlateScale(plateWidth);
            var readout = Text(ctlGo.transform, "Readout", new Vector3(0f, 0.006f + SurfaceTextY, 0.004f), Lying, new Vector2(plateWidth - 0.01f, 0.04f), 0.24f, TextDark, "-");
            readout.fontStyle = FontStyles.Bold;
            var title = Text(face, ctlGo.name + "_Label", new Vector3(u, SurfaceTextY, v + 0.05f), Lying, new Vector2(0.24f, 0.03f), 0.19f, new Color(0.3f, 0.2f, 0.1f), label);   // entre el − y el +
            title.fontStyle = FontStyles.Bold;
            Transform fill = ValueBar(ctlGo.transform, material, new Vector3(0f, SurfaceTextY, -0.03f), plateWidth);

            var binding = ctlGo.AddComponent<LabControlBinding>();
            binding.Configure(c.Source, c.Var, c.Kind, null, null, null, readout, sealBench);
            EditorUtility.SetDirty(binding);
            Assign(ctlGo.GetComponent<LabControl>(), "hoverPlate", hoverPlate);
            controlCount++;

            LabPokeButton minus = Arrow(face, material, ctlGo.name + "_Minus", new Vector3(u - half, 0f, v), true, "Bajar: " + label, StepScalePanel);
            LabPokeButton plus = Arrow(face, material, ctlGo.name + "_Plus", new Vector3(u + half, 0f, v), false, "Subir: " + label, StepScalePanel);
            var row = ctlGo.AddComponent<LabStepperRow>();
            row.Configure(ctlGo.GetComponent<LabControl>(), minus, plus);
            row.SetFill(fill);
            EditorUtility.SetDirty(row);
        }

        /// <summary>Variable del banco con flechas (escritorio izquierdo): rótulo arriba, lectura en el medio y ◀ ▶.</summary>
        private static void BenchStepper(Transform s, Material material, LabSealBench sealBench, LabSealVarId id, string label, float u, float v,
            float half, float plateWidth)
        {
            var go = Child(s, "LabStep_" + id, new Vector3(u, 0f, v));
            var plate = Fixed(Part("Plate", go.transform, LabMesh(PlateModel, "Lab7_Plate"), material, Vector3.zero, Quaternion.identity));
            plate.transform.localScale = PlateScale(plateWidth);
            var readout = Text(go.transform, "Readout", new Vector3(0f, 0.006f + SurfaceTextY, 0.004f), Lying, new Vector2(plateWidth - 0.008f, 0.04f), 0.16f, TextDark, "-");
            readout.fontStyle = FontStyles.Bold;
            var title = Text(s, go.name + "_Label", new Vector3(u, SurfaceTextY, v + 0.052f), Lying, new Vector2(plateWidth + 0.14f, 0.026f), 0.16f, TextDark, label);
            title.fontStyle = FontStyles.Bold;
            Transform fill = ValueBar(go.transform, material, new Vector3(0f, SurfaceTextY, -0.03f), plateWidth);
            LabPokeButton minus = Arrow(s, material, go.name + "_Minus", new Vector3(u - half, 0f, v), true, "Bajar: " + label, StepScaleDesk);
            LabPokeButton plus = Arrow(s, material, go.name + "_Plus", new Vector3(u + half, 0f, v), false, "Subir: " + label, StepScaleDesk);
            var row = go.AddComponent<LabStepperRow>();
            row.Configure(sealBench, id, minus, plus, readout);
            row.SetFill(fill);
            EditorUtility.SetDirty(row);
        }

        // ---------------------------------------------------------------- botones por toque

        /// <summary>
        /// Botón FBX (marco + tapa que se hunde) con la cara en <paramref name="local"/> (+Y = normal) y collider disparador; el objeto
        /// del botón no tiene escala (lo pide <see cref="LabPokeButton"/>): la escala va en las mallas hijas.
        /// </summary>
        private static GameObject TouchButton(Transform parent, Material material, string name, string model, Vector3 local, float scale, Color capColor,
            out Transform cap, bool flip = false)
        {
            // L22: la cara (y = 0 del objeto, la usa LabPokeButton) queda ButtonLift sobre la superficie; el marco se apoya en ella.
            var go = Child(parent, name, local + Vector3.up * (ButtonLift * scale));
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            float h = (ButtonHalf + 0.004f) * scale;
            col.center = new Vector3(0f, -0.01f, 0f);
            col.size = new Vector3(h * 2f, 0.05f, h * 2f);
            Quaternion turn = flip ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
            Vector3 below = new Vector3(0f, -ButtonFaceY * scale, 0f);
            var frame = Fixed(Part("Frame", go.transform, LabMesh(model, "Lab7_" + model + "_Frame", n => !n.StartsWith("P_Boton_Tapa", System.StringComparison.Ordinal)),
                material, below, turn));
            frame.transform.localScale = Vector3.one * scale;
            string key = "Lab7_" + model + "_Cap_" + ColorUtility.ToHtmlStringRGB(capColor);
            var capGo = Part("Cap", go.transform, LabMesh(model, key, n => n.StartsWith("P_Boton_Tapa", System.StringComparison.Ordinal), capColor),
                material, below, turn);
            capGo.transform.localScale = Vector3.one * scale;
            cap = capGo.transform;
            return go;
        }

        /// <summary>Agrega el <see cref="LabPokeButton"/> (toque en VR; en PC el clic lo toma el primer IPressable del objeto).</summary>
        private static LabPokeButton Poke(GameObject go, Transform cap, float scale, string prompt, MonoBehaviour forwardTo)
        {
            var poke = go.AddComponent<LabPokeButton>();
            float h = ButtonHalf * scale;
            poke.Configure(new Vector2(h, h), cap, prompt, forwardTo);
            EditorUtility.SetDirty(poke);
            return poke;
        }

        /// <summary>
        /// L20b: botón − (<paramref name="minus"/>) o + con el ícono grabado en la tapa (se hunde con ella) y tapa de color (−
        /// terracota, + salvia): se entiende qué hace sin leer. Reemplaza a las flechas ◀ ▶.
        /// </summary>
        private static LabPokeButton Arrow(Transform parent, Material material, string name, Vector3 local, bool minus, string prompt, float scale)
        {
            var go = TouchButton(parent, material, name, ButtonModel, local, scale, minus ? MinusCap : PlusCap, out Transform cap);
            var capFilter = cap.GetComponent<MeshFilter>();
            capFilter.sharedMesh = StepCap(capFilter.sharedMesh, minus);
            return Poke(go, cap, scale, prompt, null);
        }

        /// <summary>
        /// L20b: barra de valor bajo la lectura: canal oscuro de lado a lado y relleno dorado que crece desde la izquierda
        /// (<see cref="LabStepperRow"/> escala el relleno en X, 0..1). Devuelve el relleno.
        /// </summary>
        private static Transform ValueBar(Transform parent, Material material, Vector3 local, float width)
        {
            string key = "Lab20_Bar_" + Mathf.RoundToInt(width * 1000f);
            Mesh track = Cached(key + "_Track", () =>
            {
                var b = new LowPolyMesh();
                b.Box(Matrix4x4.Translate(new Vector3(0f, 0.001f, 0f)), new Vector3(width, 0.002f, BarDepth), BarTrack);
                return b;
            });
            Mesh fillMesh = Cached(key + "_Fill", () =>
            {
                var b = new LowPolyMesh();
                b.Box(Matrix4x4.Translate(new Vector3(width * 0.5f, 0.0025f, 0f)), new Vector3(width, 0.002f, BarDepth * 0.7f), BarFill);
                return b;
            });
            Fixed(Part("Bar", parent, track, material, local, Quaternion.identity));
            var fillGo = Part("BarFill", parent, fillMesh, material, local + new Vector3(-width * 0.5f, 0f, 0f), Quaternion.identity);
            fillGo.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            fillGo.transform.localScale = new Vector3(0.5f, 1f, 1f);
            return fillGo.transform;
        }

        private static void MaterializeTouch(Transform s, Material material, LabSpawnKind kind, string text, Color color, float u, float v)
        {
            var go = TouchButton(s, material, "LabMaterialize_" + kind, ButtonModel, new Vector3(u, 0f, v), 1f, color, out Transform cap);
            var button = go.AddComponent<LabMaterializeButton>();
            AssignInt(button, "kind", (int)kind);
            Assign(button, "highlight", cap.GetComponent<MeshRenderer>());
            Poke(go, cap, 1f, text, button);
            ButtonLabel(s, go.name + "_Label", new Vector3(u + 0.045f + 0.065f, 0f, v), 0.13f, text, TextAlignmentOptions.Left);
        }

        private static void BenchTouch(Transform s, Material material, LabSealBench sealBench, LabBenchAction action, string name, string text, Color color, float u, float v)
        {
            var go = TouchButton(s, material, name, ButtonModel, new Vector3(u, 0f, v), 1f, color, out Transform cap);
            var button = go.AddComponent<LabBenchButton>();
            button.Configure(action, sealBench, cap.GetComponent<MeshRenderer>());
            EditorUtility.SetDirty(button);
            Poke(go, cap, 1f, text, button);
            ButtonLabel(s, name + "_Label", new Vector3(u + 0.045f + 0.085f, 0f, v), 0.17f, text, TextAlignmentOptions.Left);
        }

        /// <summary>
        /// Fila de opciones a la vista (<see cref="LabOptionRow"/>): un botón por valor, con texto en la tapa (<paramref name="onCap"/>) o
        /// debajo, y una rayita encendida bajo el elegido. <paramref name="caps"/>: color de cada tapa (null = madera).
        /// </summary>
        private static void OptionRow(Transform s, Material material, LabSealBench sealBench, LabSealVarId id, string name, float u0, float v, float pitch,
            string[] labels, float[] values, Color[] caps, bool onCap)
        {
            int n = values.Length;
            var buttons = new LabPokeButton[n];
            for (int i = 0; i < n; i++)
            {
                float u = u0 + i * pitch;
                Color capColor = caps != null && i < caps.Length ? caps[i] : CapWood;
                var go = TouchButton(s, material, name + "_" + i, ButtonModel, new Vector3(u, 0f, v), 1f, capColor, out Transform cap);
                string text = i < labels.Length ? labels[i] : values[i].ToString();
                buttons[i] = Poke(go, cap, 1f, LabSealCatalog.Get(id).Label + ": " + text, null);
                if (onCap) CapText(cap, text);
                else ButtonLabel(s, go.name + "_Label", new Vector3(u, 0f, v - 0.062f), pitch - 0.004f, text, TextAlignmentOptions.Center, 0.12f);
            }
            var row = Child(s, name, Vector3.zero).AddComponent<LabOptionRow>();
            row.Configure(sealBench, id, buttons, values, null);
            OptionMark(row, buttons[0], material);
            EditorUtility.SetDirty(row);
        }

        /// <summary>
        /// L20b: marca de la opción elegida: marco dorado encendido (HDR, brilla con el bloom) alrededor del botón y una tilde en la
        /// esquina. Junto con la tecla hundida (<see cref="LabPokeButton.Latched"/>) se ve de lejos cuál está elegida. lab31: una sola por
        /// fila, que la fila muda al botón elegido; en la escena queda en <paramref name="first"/>.
        /// </summary>
        private static void OptionMark(LabOptionRow row, LabPokeButton first, Material material)
        {
            Mesh mesh = Cached("Lab20_OptionMark", () =>
            {
                var b = new LowPolyMesh();
                float c = ButtonHalf * 2f + 0.016f, bar = 0.007f, h = 0.004f;
                foreach (float k in new[] { -1f, 1f })
                {
                    b.Box(Matrix4x4.Translate(new Vector3(0f, h * 0.5f, k * (c * 0.5f - bar * 0.5f))), new Vector3(c, h, bar), RingGlow);
                    b.Box(Matrix4x4.Translate(new Vector3(k * (c * 0.5f - bar * 0.5f), h * 0.5f, 0f)), new Vector3(bar, h, c), RingGlow);
                }
                // Tilde (dos trazos) arriba a la derecha, por fuera del marco.
                Vector3 at = new Vector3(c * 0.5f + 0.012f, h * 0.5f, c * 0.5f + 0.004f);
                b.Box(Matrix4x4.TRS(at + new Vector3(-0.006f, 0f, -0.004f), Quaternion.Euler(0f, -45f, 0f), Vector3.one), new Vector3(0.012f, h, 0.005f), RingGlow);
                b.Box(Matrix4x4.TRS(at + new Vector3(0.004f, 0f, 0.002f), Quaternion.Euler(0f, 55f, 0f), Vector3.one), new Vector3(0.022f, h, 0.005f), RingGlow);
                return b;
            });
            Vector3 offset = new Vector3(0f, -ButtonLift, 0f);   // L22: sobre la superficie (antes quedaba 3 cm adentro)
            var mark = Part("Mark", row.transform, mesh, material, first.transform.localPosition + offset, Quaternion.identity);
            mark.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            row.SetSharedMark(mark.transform, offset);
        }

        /// <summary>Texto en la tapa de un botón (se hunde con ella): números y letras cortas.</summary>
        private static void CapText(Transform cap, string text)
        {
            var t = Text(cap, "Label", new Vector3(0f, ButtonFaceY + 0.002f, 0f), Lying, new Vector2(0.065f, 0.06f), 0.42f, TextDark, text);
            t.fontStyle = FontStyles.Bold;
        }

        private static TextMeshPro ButtonLabel(Transform s, string name, Vector3 local, float width, string text,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center, float fontSize = 0.16f)
        {
            var t = Text(s, name, local + Vector3.up * SurfaceTextY, Lying, new Vector2(width, 0.034f), fontSize, TextDark, text);
            t.fontStyle = FontStyles.Bold;
            t.alignment = alignment;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Truncate;
            return t;
        }

        /// <summary>Título de una fila del escritorio (izquierda): el de las fichas pasa a mostrar «Sigilo: Fuego».</summary>
        private static TextMeshPro RowTitle(Transform s, string name, float u, float v, string text)
        {
            var t = Text(s, name, new Vector3(u, SurfaceTextY, v), Lying, new Vector2(0.15f, 0.05f), 0.18f, new Color(0.3f, 0.2f, 0.1f), text);
            t.fontStyle = FontStyles.Bold;
            t.textWrappingMode = TextWrappingModes.Normal;
            return t;
        }

        /// <summary>Fichas de todos los glifos (<see cref="LabGlyphGrid"/>, celdas por toque) con el marco dorado del elegido.</summary>
        private static void GlyphGrid(Transform s, Material material, LabSealVarId variable, Vector3 center, int columns, int maxRows, TextMeshPro nameText,
            string prefix, LabSealBench bench, Material iconMaterial)
        {
            var go = Child(s, "LabGrid_" + variable, center);
            Mesh frameMesh = Cached("Lab20_GridSelection", () =>
            {
                var b = new LowPolyMesh();
                float c = GlyphPitch, bar = 0.009f, h = 0.004f;   // L20b: más grueso
                foreach (float k in new[] { -1f, 1f })
                {
                    b.Box(Matrix4x4.Translate(new Vector3(0f, h * 0.5f, k * (c * 0.5f - bar * 0.5f))), new Vector3(c, h, bar), RingGlow);
                    b.Box(Matrix4x4.Translate(new Vector3(k * (c * 0.5f - bar * 0.5f), h * 0.5f, 0f)), new Vector3(bar, h, c), RingGlow);
                }
                return b;
            });
            var frame = Part("Selection", go.transform, frameMesh, material, new Vector3(0f, 0.0005f, 0f), Quaternion.identity);
            frame.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var grid = go.AddComponent<LabGlyphGrid>();
            grid.Configure(variable, bench, iconMaterial, frame.transform, nameText, maxRows, prefix);
            grid.ConfigureLayout(columns, GlyphPitch, GlyphSize, true);
            EditorUtility.SetDirty(grid);
        }

        /// <summary>
        /// Dos faroles de pie entre los escritorios y los atriles (solo emisivo + bloom), fuera de la vista de la pista. estandares24: el mismo
        /// poste con el farol estandar arriba (farol de cristal de luz24, WhaProps.CocoLanternInto: encendido por el vidrio HDR, con pie porque
        /// se apoya; el vidrio transparente se lo pone LanternGlassSetup al final del Build) en vez del farol viejo de vidrio cubico.
        /// </summary>
        private static void LampsV7(Transform bench, Material material)
        {
            Mesh lamp = Cached("Lab_BenchLamp", () =>
            {
                var b = new LowPolyMesh();
                b.Frustum(Matrix4x4.identity, 0.03f, 0.025f, 0f, 1.85f, 6, WoodB);
                b.Box(Matrix4x4.Translate(new Vector3(0f, 1.865f, 0f)), new Vector3(0.12f, 0.03f, 0.12f), Iron);
                WhaProps.CocoLanternInto(b, new Vector3(0f, LabLampTop, 0f), LabLampHeight, TowerBuilder.LanternGlow);
                return b;
            });
            foreach (float sx in new[] { -1f, 1f })
                Part(sx < 0f ? "LabLamp_L" : "LabLamp_R", bench, lamp, material, LabArcLayout.Point(sx * LabArcLayout.LampDeg, LabArcLayout.LampRadius), Quaternion.identity).isStatic = true;
        }

        /// <summary>Rumbo (°, - a la izquierda) y radio (m) de la pizarra de hechizos recientes: detrás del farol izquierdo, a la vista girando la cabeza.</summary>
        private const float ResultsDeg = -72f, ResultsRadius = 2.4f;

        /// <summary>
        /// mapa28: pizarra de hechizos recientes (<see cref="LabResultsBoard"/>) del lado izquierdo del banco, de pie sobre dos postes, mirando al
        /// jugador (dentro del arco: ningún mueble pasa de ±85°). Se actualiza con cada lanzamiento del banco.
        /// </summary>
        private static void ResultsBoard(Transform bench, Material material, SpellCaster caster)
        {
            const float width = 1.4f, height = 1f, bottom = 0.75f, thickness = 0.03f; // lab30: más grande (era 0,82 × 0,5) para los datos nuevos
            float centerY = bottom + height * 0.5f;
            Quaternion tilt = Quaternion.Euler(10f, 0f, 0f);
            var b = new LowPolyMesh();
            foreach (float sx in new[] { -0.66f, 0.66f })
            {
                b.Box(Matrix4x4.Translate(new Vector3(sx, centerY * 0.5f, 0.04f)), new Vector3(0.05f, centerY, 0.05f), WoodB);
                b.Box(Matrix4x4.Translate(new Vector3(sx, 0.015f, 0.04f)), new Vector3(0.1f, 0.03f, 0.3f), WoodB);
            }
            Vector3 center = new Vector3(0f, centerY, 0f);
            b.Box(Matrix4x4.TRS(center, tilt, Vector3.one), new Vector3(width, height, thickness), WoodA, Plank);
            b.Box(Matrix4x4.TRS(center + tilt * new Vector3(0f, 0f, -thickness * 0.5f - 0.003f), tilt, Vector3.one), new Vector3(width - 0.03f, height - 0.03f, 0.006f), Sage);
            b.Box(Matrix4x4.TRS(center + tilt * new Vector3(0f, 0f, -thickness * 0.5f - 0.007f), tilt, Vector3.one), new Vector3(width - 0.07f, height - 0.07f, 0.003f), PlaqueCream);
            var board = Part("LabResultsBoard", bench, Save("Lab28_ResultsBoard", b), material, LabArcLayout.Point(ResultsDeg, ResultsRadius), LabArcLayout.Facing(ResultsDeg));
            board.isStatic = true;
            var col = board.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, centerY * 0.5f + 0.05f, 0.04f);
            col.size = new Vector3(width, centerY + 0.1f, 0.2f);

            // Texto en el plano inclinado, de frente al jugador (-Z local del tablero): título y los últimos lanzamientos.
            Vector3 face = center + tilt * new Vector3(0f, 0f, -thickness * 0.5f - 0.012f);
            var label = Text(board.transform, "Text", face, tilt, new Vector2(width - 0.12f, height - 0.1f), 0.4f, TextDark, "");
            label.alignment = TextAlignmentOptions.TopLeft;
            label.richText = true;
            var results = board.AddComponent<LabResultsBoard>();
            results.Configure(caster, label);
            EditorUtility.SetDirty(results);
        }

        /// <summary>Rumbo (°) y radio (m) de la mesita de herramientas: simétrica a la pizarra, a la derecha, detrás del farol.</summary>
        private const float ToolTableDeg = 72f, ToolTableRadius = 2.4f;
        private static readonly string[] LabTableTools = { "Pen", "Inkwell", "Pencil", "Eraser", "Pencil", "Rag" };

        /// <summary>
        /// lab30 (Tamara: «una mesita con algunos lápices y herramientas»): mesa chica del mueble estándar (SM_Mesa) con plumas, lápices, goma,
        /// trapo y un tintero fijo, clonados del campo con los mismos modelos y la misma reposición que las mesas de la torre
        /// (<see cref="TowerProps.ToolsAt"/>). Del lado derecho del arco, de cara al jugador.
        /// </summary>
        private static void ToolTable(Transform bench, Material material)
        {
            const float width = 1.2f, depth = 0.5f;
            Vector3 at = bench.TransformPoint(LabArcLayout.Point(ToolTableDeg, ToolTableRadius));
            float yaw = bench.eulerAngles.y + ToolTableDeg;
            TowerBuilder.Table(bench, material, "LabToolTable", at - bench.position, yaw, width, depth);
        }

        /// <summary>
        /// lab30: las herramientas de la mesita. Se clonan DESPUÉS de <c>TowerProps.Build</c> (MapBuilder): ese borra las herramientas sueltas
        /// con nombre «Pen_n_m» y las plantillas del campo recién existen tras <c>ToolModels.Apply</c>.
        /// </summary>
        public static void ToolTableTools(Material material)
        {
            var table = GameObject.Find("LabToolTable");
            if (table == null) return;
            const float width = 1.2f, depth = 0.5f;
            Transform bench = table.transform.parent;
            TowerProps.ToolsAt(table.transform.position, bench.eulerAngles.y + ToolTableDeg, width, depth, LabTableTools, 0.3f, 0f, material, 70);
        }

        /// <summary>Base (m, sobre el piso) y alto del farol de cristal de los faroles del laboratorio: apoyado en la chapa del poste.</summary>
        internal const float LabLampTop = 1.88f, LabLampHeight = 0.38f;
    }
}
