using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Lab;
using SpellSimulator.Reactions;
using SpellSimulator.World;
using SpellSimulator.World.Map;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Atriles de practica del Archivo y de las zonas de elementos (Docs/TUTORIALES_PLAN.md). Se arman desde <see cref="TutorialChallenges"/>
    /// (unica fuente: lo que mide HarnessTutorials es lo que se construye): un lienzo FIJO por estacion, apuntado exactamente como el papel
    /// del harness, sobre un poste (o acostado en el piso), con <see cref="TutorialPaperGuide"/> en modo paginas (plantilla visible en el
    /// Archivo; oculta hasta 2 fallos en las zonas), farolito de «hecho», boton de pagina si hay varios ejercicios, la lampara de la luz y
    /// las cajas livianas. Todo cuelga de la raiz del sitio (Struct_*): si el sitio se mueve, los atriles van con el.
    /// </summary>
    public static class MapTutorialStations
    {
        public const string StationPrefix = "TutStation_";
        /// <summary>
        /// Lado REAL del papel de las estaciones (m): el del banco con que se midio (LabSealSpec.DefaultPaperSize, 0,45) ajustado a la hoja
        /// valida mas parecida, como hace CanvasDesigns.FixedAt (cuadrada mediana, 0,55). Antes era 0,45 a secas y el marco, la base y el
        /// farolito se armaban para 0,45 con el papel de 0,55 encima: lo tapaba ~5 cm por lado (aviso de tutoriales, tanda torre-t3fix).
        /// </summary>
        public static readonly float CanvasSize = CanvasRules.Dimensions(CanvasRules.Nearest(CanvasKind.Sheet, LabSealSpec.DefaultPaperSize, LabSealSpec.DefaultPaperSize)).x;
        /// <summary>Lanzamientos fallidos antes de mostrar la plantilla en las zonas (decision de Tamara, 2026-12-06).</summary>
        public const int ZoneHelpAfterFailures = 2;

        private static readonly Color Wood = new Color(0.55f, 0.38f, 0.22f), DarkWood = new Color(0.36f, 0.24f, 0.14f);
        private static readonly Color Iron = new Color(0.25f, 0.25f, 0.28f);
        /// <summary>Linterna de Coco del farolito: vidrio apagado y encendido (HDR, mismos valores que los faroles de MapTutorial).</summary>
        private static readonly Color GlassOff = new Color(0.28f, 0.26f, 0.24f), GlowColor = new Color(3.8f, 2.6f, 1.1f);
        private const float LanternHeight = 0.32f;
        private static readonly Color ButtonColor = new Color(0.86f, 0.72f, 0.35f), LampLitColor = new Color(1f, 0.93f, 0.6f);

        /// <summary>
        /// Apagado hasta el turno de Build de TUTORIALES (coordinacion 2026-12-06: otra sesion regenera el mapa con lo que hay en disco).
        /// Prenderlo en ese turno.
        /// </summary>
        public static bool Enabled = true;

        public static void Build(Transform map, Material material)
        {
            if (!Enabled) { Debug.Log("[Tutoriales] atriles de practica apagados (MapTutorialStations.Enabled)."); return; }
            var template = GameObject.Find("PaperCanvas");
            if (template == null) { Debug.LogWarning("[Tutoriales] sin PaperCanvas: no se arman los atriles."); return; }
            Physics.SyncTransforms();
            int built = 0;
            foreach (string station in TutorialChallenges.Stations())
            {
                var pages = TutorialChallenges.StationPages(station);
                if (pages.Count == 0) continue;
                if (BuildStation(template, material, station, pages)) built++;
            }
            Debug.Log($"[Tutoriales] {built} atriles de practica armados.");
            ToyBellSign(material);
        }

        /// <summary>
        /// Arma un atril de practica que NO esta en el catalogo (<see cref="TutorialChallenges"/>; HarnessTutorials no lo mide): lo usan otras
        /// sesiones para ejercicios propios con el mismo sistema de «trazá este hechizo» (lienzo, guia por sigilo, hojita, farolito, boton de
        /// pagina). <paramref name="doneExternally"/>: el farolito lo prende el ejercicio con <see cref="TutorialPaperGuide.MarkDone"/>, no el
        /// sello. Devuelve la guia del lienzo, o null si falta el sitio o la plantilla.
        /// </summary>
        public static TutorialPaperGuide BuildCustom(Material material, string station, List<TutorialChallenge> pages, bool doneExternally)
        {
            var template = GameObject.Find("PaperCanvas");
            if (template == null || pages == null || pages.Count == 0) return null;
            Physics.SyncTransforms();
            if (!BuildStation(template, material, station, pages)) return null;
            var canvasGo = GameObject.Find(TutorialChallenges.CanvasName(station));
            var guide = canvasGo != null ? canvasGo.GetComponent<TutorialPaperGuide>() : null;
            if (guide == null) return null;
            var gso = new SerializedObject(guide);
            gso.FindProperty("doneExternally").boolValue = doneExternally;
            gso.ApplyModifiedProperties();
            EditorUtility.SetDirty(guide);
            return guide;
        }

        private static bool BuildStation(GameObject template, Material material, string station, List<TutorialChallenge> pages)
        {
            TutorialChallenge c0 = pages[0];
            var siteGo = GameObject.Find(c0.Site);
            if (siteGo == null) { Debug.LogWarning($"[Tutoriales] falta el sitio {c0.Site} para {station}."); return false; }
            Transform site = siteGo.transform;
            string rootName = StationPrefix + station.Replace('.', '_');
            foreach (string stale in new[] { rootName, TutorialChallenges.CanvasName(station), "TutLamp_" + station.Replace('.', '_') })
            {
                var old = GameObject.Find(stale);
                if (old != null) Object.DestroyImmediate(old);
            }

            bool flat = c0.Canvas == ChallengeCanvas.PaperFlat;
            Vector3 center = At(site, c0.CanvasAt);
            // Los blancos que arma este Build van ANTES de la mira (tanda 11: earth.pulverize apuntaba derecho porque AimOf no encontraba la
            // roca, que recien se creaba al final, y la emision quedaba a 37° del blanco).
            foreach (var p in pages) EnsureTargets(site, material, p);
            Vector3 aim = AimOf(c0, center);
            Vector3 groundAt = At(site, new Vector3(c0.CanvasAt.x, 0f, c0.CanvasAt.z));
            Vector3 viewerSide = Flat(At(site, c0.StandAt) - center);
            if (viewerSide.sqrMagnitude < 1e-6f) viewerSide = -site.forward;

            var root = new GameObject(rootName).transform;
            root.SetParent(site, true);
            root.position = groundAt;
            root.rotation = Quaternion.LookRotation(-viewerSide.normalized);   // +Z: de quien dibuja hacia el lienzo
            Undo.RegisterCreatedObjectUndo(root.gameObject, rootName);

            // Lienzo fijo: la cara con tinta (-Z del lienzo) mira a quien dibuja; parado dispara por detras (AwayFromViewer) en la direccion
            // del catalogo; acostado dispara por la cara (hacia arriba).
            Quaternion rot = flat
                ? Quaternion.LookRotation(Vector3.down, -viewerSide.normalized)
                : Quaternion.LookRotation(aim, Mathf.Abs(aim.y) > 0.95f ? site.forward : Vector3.up);
            var canvasGo = CanvasDesigns.FixedAt(template, material, TutorialChallenges.CanvasName(station), center, rot, CanvasSize, CanvasSize);
            canvasGo.transform.SetParent(root, true);
            var dc = canvasGo.GetComponent<DrawingCanvas>();
            if (dc != null)
            {
                var so = new SerializedObject(dc);
                so.FindProperty("emissionSide").enumValueIndex = (int)(flat ? EmissionSide.InkSide : EmissionSide.AwayFromViewer);
                so.ApplyModifiedProperties();
            }

            // Soporte: caballete con marco (parado, KI-198) o una tabla baja (acostado), farolito y pata del boton.
            Vector3 local = root.InverseTransformPoint(center);
            // Juguete (Docs/TUTORIALCITOS_JUGUETES.md): sin farolito de «hecho»; la respuesta es el juguete.
            bool toy = c0.Toy;
            var b = Support(root, local, Quaternion.Inverse(root.rotation) * rot, flat, pages.Count > 1, out Vector3 lampTop, out Vector3 btnLocal, !toy);
            var support = MapBuilder.Place(rootName + "_Support", root, MapBuilder.SaveMesh(b.Build("Tut_" + rootName)), material, root.position, root.rotation);
            support.isStatic = true;
            GameObject glow = null;
            if (!toy)
            {
                // Vidrio encendido (color HDR, como LampLit de la torre), con el origen en su centro: el pulso de TutorialLampGlow lo escala ahi.
                float glassY = WhaProps.CocoGlassCenterY(LanternHeight);
                var glowMesh = new LowPolyMesh();
                WhaProps.CocoGlassInto(glowMesh, Vector3.down * glassY, LanternHeight, GlowColor);
                glow = MapBuilder.Place("DoneGlow", root, MapBuilder.SaveMesh(glowMesh.Build("Tut_" + rootName + "_Glow")), material,
                    root.TransformPoint(lampTop + Vector3.up * glassY), root.rotation);
                glow.AddComponent<TutorialLampGlow>();
                glow.SetActive(false);
            }

            // Paginas (mismo sello que dibuja el harness) y ayudas.
            var guide = canvasGo.AddComponent<TutorialPaperGuide>();
            var gso = new SerializedObject(guide);
            var arr = gso.FindProperty("pages");
            arr.arraySize = pages.Count;
            for (int i = 0; i < pages.Count; i++)
            {
                var e = arr.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("sigil").stringValue = pages[i].Sigil;
                e.FindPropertyRelative("signId").stringValue = pages[i].SignId ?? "";
                e.FindPropertyRelative("signCount").intValue = pages[i].SignId != null ? pages[i].SignCount : 0;
                e.FindPropertyRelative("signAngle").floatValue = pages[i].SignAngle;
            }
            gso.FindProperty("page").intValue = 0;
            gso.FindProperty("hiddenUntilFailures").intValue = c0.Guided ? 0 : ZoneHelpAfterFailures;
            gso.FindProperty("doneGlow").objectReferenceValue = glow;
            gso.FindProperty("showAim").boolValue = !flat;
            gso.FindProperty("aimLength").floatValue = 2.2f;
            gso.FindProperty("sigil").stringValue = c0.Sigil ?? "";
            gso.ApplyModifiedProperties();

            // Zonas: hojita con el sello de la pagina actual, clavada al parante izquierdo del caballete (o a una estaca baja si el papel va
            // acostado), en la misma tinta guia que el lienzo (Docs/TRAZA_UNIFICADA_PLAN.md, opcion a). La plantilla del lienzo aparece tras 2 fallos.
            if (!c0.Guided)
            {
                var sheetGo = TutorialSheet(root, material, rootName, guide, local, Quaternion.Inverse(root.rotation) * rot, flat);
                // Juguetes: la tablita de pista va apoyada arriba de la hojita (colgada de ella, no flotando).
                if (toy && !string.IsNullOrEmpty(c0.Hint))
                {
                    Vector3 hintAt = new Vector3(0f, SheetSize * 0.5f + HintBoard.y * 0.5f, 0f);
                    var hm = new LowPolyMesh();
                    hm.Box(Matrix4x4.Translate(hintAt + new Vector3(0f, 0f, 0.012f)), HintBoard, new Color(0.72f, 0.57f, 0.38f), Wood);
                    var board = MapBuilder.Place("HintBoard", sheetGo.transform, MapBuilder.SaveMesh(hm.Build("Tut_" + rootName + "_Hint")), material, sheetGo.transform.position, sheetGo.transform.rotation);
                    board.isStatic = false;
                    HintLabel(sheetGo.transform, hintAt, c0.Hint);
                }
            }

            // Boton de pagina (solo si hay varios ejercicios en este lienzo).
            if (pages.Count > 1)
            {
                var btnMesh = new LowPolyMesh();
                btnMesh.Box(Matrix4x4.identity, new Vector3(0.14f, 0.08f, 0.06f), ButtonColor);
                var btn = MapBuilder.Place("PageButton", root, MapBuilder.SaveMesh(btnMesh.Build("Tut_" + rootName + "_Button")), material, root.TransformPoint(btnLocal), root.rotation);
                btn.isStatic = false;
                btn.AddComponent<BoxCollider>().size = new Vector3(0.16f, 0.1f, 0.08f);
                btn.AddComponent<TutorialPageButton>().Configure(guide);
                EditorUtility.SetDirty(btn);
            }

            // Lampara de la luz (Archivo): receptor en el punto apuntado; su pantalla prendida es una caja calida.
            foreach (var p in pages)
            {
                if (p.Goal != ChallengeGoal.LampLit) continue;
                Vector3 at = center + site.TransformVector(p.AimPoint - p.CanvasAt);   // relativo al lienzo (otro rayo al suelo pegaria en el poste recien armado)
                var lamp = new GameObject("TutLamp_" + station.Replace('.', '_'));
                lamp.transform.SetParent(site, true);
                lamp.transform.position = at;
                var litMesh = new LowPolyMesh();
                litMesh.Box(Matrix4x4.identity, new Vector3(0.2f, 0.18f, 0.2f), LampLitColor);
                var lit = MapBuilder.Place("Lit", lamp.transform, MapBuilder.SaveMesh(litMesh.Build("Tut_" + station + "_LampLit")), material, at, Quaternion.identity);
                lit.SetActive(false);
                lamp.AddComponent<LightCatchLamp>().Configure(lit, null);
                Undo.RegisterCreatedObjectUndo(lamp, lamp.name);
            }

            // Cristal (Archivo): el prisma del rincon destella cuando le pasa cerca una esquirla (PrismFlash). Cuelga del atril.
            foreach (var p in pages)
                if (p.PrismFlash) PrismGlow(root, material, rootName, center + site.TransformVector(p.AimPoint - p.CanvasAt));
            // Runas: mesita a la izquierda de quien dibuja, con una runa de piedra que se repone y el farolito «la runa disparo».
            foreach (var p in pages)
                if (p.RuneLesson) RuneTable(root, material, rootName, local, At(site, p.StandAt));

            // Blancos del plan: bloque rompible, cajas livianas y la caja apoyada sobre el lienzo acostado. Los juguetes no tocan sus
            // blancos (son de fisica; las tablas del puente recien existen en Play): solo los usa el harness para medir.
            foreach (var p in pages)
            {
                if (p.Toy) continue;
                for (int i = 0; i < p.Targets.Length; i++)
                {
                    var target = GameObject.Find(p.Targets[i]);
                    if (target == null) { Debug.LogWarning($"[Tutoriales] {p.Id}: falta el blanco {p.Targets[i]}."); continue; }
                    var rb = target.GetComponent<Rigidbody>();
                    if (p.TargetMass > 0f && rb != null) { rb.mass = p.TargetMass; EditorUtility.SetDirty(rb); }
                    if (p.TargetOnCanvas && i == 0)
                    {
                        var col = target.GetComponentInChildren<Collider>();
                        float half = col != null ? col.bounds.extents.y : 0.15f;
                        float pivotToBottom = col != null ? target.transform.position.y - col.bounds.min.y : half;
                        target.transform.position = center + Vector3.up * (pivotToBottom + 0.03f);
                        EditorUtility.SetDirty(target.transform);
                    }
                }
            }
            EditorUtility.SetDirty(guide);
            return true;
        }

        private static readonly Color PrismGlowColor = new Color(1.6f, 2.6f, 3.4f);
        /// <summary>Distancia (m) de la mesita de las runas al centro del lienzo, a la izquierda de quien dibuja.</summary>
        public const float RuneTableSide = 0.95f;
        /// <summary>Segundos para reponer la runa de la mesita (como las de piedra del puesto de suministros).</summary>
        public const float RuneRestockSeconds = 45f;

        /// <summary>Destello del prisma del rincon del cristal: bipiramide un poco mas grande que la de la malla, apagada, con PrismFlash.</summary>
        private static void PrismGlow(Transform root, Material material, string rootName, Vector3 at)
        {
            var m = new LowPolyMesh();
            const float radius = 0.13f, half = 0.2f;
            m.Frustum(Matrix4x4.identity, radius, 0f, 0f, half, 6, PrismGlowColor);
            m.Frustum(Matrix4x4.identity, 0f, radius, -half, 0f, 6, PrismGlowColor, false);
            var prism = new GameObject("TutPrism").transform;
            prism.SetParent(root, false);
            prism.position = at;
            var flash = MapBuilder.Place("Flash", prism, MapBuilder.SaveMesh(m.Build("Tut_" + rootName + "_PrismFlash")), material, at, Quaternion.identity);
            flash.isStatic = false;
            flash.SetActive(false);
            prism.gameObject.AddComponent<PrismFlash>().Configure(flash);
        }

        /// <summary>
        /// Mesita de las runas (pedido de Tamara 2026-12-07): a la izquierda del lienzo, una runa de piedra que se repone (SupplyPoint, como
        /// el puesto de suministros), el farolito que se prende para siempre cuando una runa dispara cerca (RuneLessonLamp) y el cartel.
        /// </summary>
        private static void RuneTable(Transform root, Material material, string rootName, Vector3 canvasLocal, Vector3 standAt)
        {
            const float top = 0.72f, w = 0.6f, d = 0.45f;
            Vector3 at = new Vector3(canvasLocal.x - RuneTableSide, 0f, canvasLocal.z);
            var b = new LowPolyMesh();
            b.Box(Matrix4x4.Translate(at + Vector3.up * (top - 0.025f)), new Vector3(w, 0.05f, d), DarkWood, Wood);
            foreach (var (sx, sz) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) })
                b.Box(Matrix4x4.Translate(at + new Vector3(sx * (w * 0.5f - 0.05f), (top - 0.05f) * 0.5f, sz * (d * 0.5f - 0.05f))), new Vector3(0.05f, top - 0.05f, 0.05f), DarkWood);
            // Farolito en la esquina de atras, como el de «hecho» pero sobre la mesa.
            Vector3 lampAt = at + new Vector3(-w * 0.5f + 0.06f, top, d * 0.5f - 0.06f);
            const float lampH = 0.3f;
            b.Box(Matrix4x4.Translate(lampAt + Vector3.up * (lampH * 0.5f)), new Vector3(0.03f, lampH, 0.03f), Iron);
            WhaProps.CocoLanternInto(b, lampAt + Vector3.up * lampH, LanternHeight, GlassOff);
            var table = MapBuilder.Place("RuneTable", root, MapBuilder.SaveMesh(b.Build("Tut_" + rootName + "_RuneTable")), material, root.position, root.rotation);
            table.isStatic = true;
            var col = table.AddComponent<BoxCollider>();
            col.center = at + Vector3.up * (top * 0.5f);
            col.size = new Vector3(w, top, d);

            float glassY = WhaProps.CocoGlassCenterY(LanternHeight);
            var glowMesh = new LowPolyMesh();
            WhaProps.CocoGlassInto(glowMesh, Vector3.down * glassY, LanternHeight, GlowColor);
            var glow = MapBuilder.Place("RuneGlow", root, MapBuilder.SaveMesh(glowMesh.Build("Tut_" + rootName + "_RuneGlow")), material,
                root.TransformPoint(lampAt + Vector3.up * (lampH + glassY)), root.rotation);
            glow.AddComponent<TutorialLampGlow>();
            glow.SetActive(false);

            // La runa: plantilla apagada bajo un punto de reposicion en el centro de la mesa (aparece sola y vuelve a aparecer al gastarse).
            var host = new GameObject("RuneSupply").transform;
            host.SetParent(root, false);
            host.localPosition = at + Vector3.up * top;
            host.localRotation = Quaternion.identity;
            host.gameObject.AddComponent<RuneLessonLamp>().Configure(glow);
            var rune = MapContraptions.CreateRune(RuneKind.Stone, "RuneLesson_Stone", host.position, material);
            if (rune != null)
            {
                var anchor = new GameObject("SpawnAnchor").transform;
                anchor.SetParent(host, false);
                anchor.localPosition = new Vector3(0.08f, 0.07f, -0.04f);
                anchor.rotation = Quaternion.Euler(90f, host.eulerAngles.y, 0f);
                rune.transform.SetParent(host, true);
                rune.transform.SetPositionAndRotation(anchor.position, anchor.rotation);
                rune.SetActive(false);
                host.gameObject.AddComponent<SupplyPoint>().Configure(rune, anchor, RuneRestockSeconds, 1, "rune-lesson");
            }
            else Debug.LogWarning("[Tutoriales] sin PaperCanvas: la mesita de las runas queda sin runa.");

            // Cartel al otro lado de la mesa, de cara a quien dibuja.
            Vector3 signAt = root.TransformPoint(at + Vector3.left * 0.75f);
            Vector3 toViewer = standAt - signAt; toViewer.y = 0f;
            CanvasDesigns.Sign(root, material, "Sign_RuneLesson", signAt, toViewer.sqrMagnitude > 1e-4f ? toViewer.normalized : -root.forward,
                "Sellos en runas", "En el papel, el sello\nsale al cerrar el anillo.\nEn una <b>runa</b> se guarda:\ntirala y sale donde pega");
        }

        /// <summary>
        /// Malla del soporte de un atril en el marco de <paramref name="root"/> (Y = 0 en el suelo bajo el papel): atril alto (papel parado) o
        /// tabla baja (acostado), el poste con la linterna de «hecho» y, acostado con varias paginas, la pata del boton. Devuelve la punta
        /// del poste de la linterna y donde va el boton. Publico para las capturas de antes y despues (Logs/tanda/atriles).
        /// </summary>
        public static LowPolyMesh Support(Transform root, Vector3 local, Quaternion canvasRot, bool flat, bool pageButton, out Vector3 lampTop, out Vector3 buttonAt, bool lamp = true)
        {
            var b = new LowPolyMesh();
            Vector3 side = Vector3.right * (CanvasSize * 0.5f + 0.12f);
            Vector3 easelButton = Vector3.zero;
            if (flat)
                b.Box(Matrix4x4.Translate(new Vector3(local.x, 0.01f, local.z)), new Vector3(CanvasSize + 0.14f, 0.02f, CanvasSize + 0.14f), DarkWood, Wood);
            else
            {
                // atriles24: el atril alto del laboratorio con el marco abierto (el hechizo sale por detras) y la columna bajo el borde de
                // abajo. Solo la columna tiene colision («Col_Post»: HarnessTutorials.GroundY la ignora). El boton de pagina va en la columna,
                // del lado de quien dibuja.
                float board = CanvasSize + 2f * TutorialLecternRules.BoardMargin;
                var (colCenter, colSize) = LabLectern(b, Matrix4x4.identity, local, canvasRot, new Vector2(board, board), CanvasSize);
                var col = new GameObject("Col_Post");
                col.transform.SetParent(root, false);
                col.transform.localPosition = colCenter;
                col.AddComponent<BoxCollider>().size = colSize;
                easelButton = new Vector3(colCenter.x, Mathf.Clamp(local.y - CanvasSize * 0.5f - 0.18f, 0.6f, 0.95f), colCenter.z - LabCollar - 0.04f);
            }
            // Farolito de «hecho» al costado: linterna de Coco sobre un poste de hierro, como los faroles de la torre (KI-169: antes era
            // un cubito de 10 cm con el material del mapa, beige y sin brillo, que no se notaba al prenderse). Parado va por fuera del
            // parante derecho del caballete.
            Vector3 lampAt = new Vector3(local.x, 0f, local.z) + side * (flat ? 1.15f : 1.5f) + (flat ? Vector3.zero : Vector3.forward * 0.05f);
            float lampH = flat ? 0.7f : Mathf.Max(0.7f, local.y + 0.1f);
            if (lamp)
            {
                b.Box(Matrix4x4.Translate(lampAt + Vector3.up * (lampH * 0.5f)), new Vector3(0.04f, lampH, 0.04f), Iron);
                b.Box(Matrix4x4.Translate(lampAt + Vector3.up * 0.02f), new Vector3(0.16f, 0.04f, 0.16f), Iron);
                WhaProps.CocoLanternInto(b, lampAt + Vector3.up * lampH, LanternHeight, GlassOff);
            }
            lampTop = lampAt + Vector3.up * lampH;
            buttonAt = flat ? new Vector3(local.x, 0.35f, local.z) - side : easelButton;
            if (flat && pageButton)
                b.Box(Matrix4x4.Translate(new Vector3(buttonAt.x, buttonAt.y * 0.5f - 0.03f, buttonAt.z)), new Vector3(0.05f, buttonAt.y - 0.06f, 0.05f), Wood);
            return b;
        }

        /// <summary>Lado (m) de la hojita del sello de las zonas, y de su dibujo.</summary>
        public const float SheetSize = 0.3f, SheetDrawing = 0.26f;
        /// <summary>Giro (grados) de la hojita sobre su clavo: apenas torcida, como un papel clavado a mano.</summary>
        public const float SheetTilt = -4f;
        private static readonly Color SheetPaper = new Color(0.96f, 0.93f, 0.82f), Nail = new Color(0.3f, 0.27f, 0.25f);

        /// <summary>
        /// Hojita del sello de un atril de las zonas (en el marco de <paramref name="root"/>). Parado: colgada por fuera del liston de laton izquierdo
        /// del atril (el farolito va del otro lado) a la altura del centro del lienzo, con un clavo y una grapa de madera que la une al liston. Acostado: sobre una estaca baja al pie del lienzo, inclinada hacia quien dibuja. Publico para que otras sesiones
        /// (fisica: ejercicios de la rampa de tierra) usen la misma hojita: ver Docs/TRAZA_UNIFICADA_PLAN.md.
        /// </summary>
        public static GameObject TutorialSheet(Transform root, Material material, string rootName, TutorialPaperGuide guide, Vector3 local, Quaternion canvasRotLocal, bool flat)
        {
            Vector3 at;
            Quaternion rotLocal;
            var m = new LowPolyMesh();
            // Papel fino (la cara dibujada es -Z, como la de los lienzos) y el clavo arriba al centro.
            m.Box(Matrix4x4.Translate(new Vector3(0f, 0f, 0.002f)), new Vector3(SheetSize, SheetSize, 0.004f), SheetPaper);
            m.Box(Matrix4x4.Translate(new Vector3(0f, SheetSize * 0.5f - 0.025f, -0.004f)), new Vector3(0.022f, 0.022f, 0.01f), Nail);
            if (flat)
            {
                // Estaca baja delante del lienzo acostado, del lado de quien dibuja (-Z del root), con la hojita inclinada 35 grados hacia el.
                const float stakeH = 0.7f;
                at = new Vector3(local.x - CanvasSize * 0.5f - SheetSize * 0.5f - 0.1f, stakeH, local.z - CanvasSize * 0.5f);
                rotLocal = Quaternion.Euler(35f, 0f, SheetTilt);
                var stake = new LowPolyMesh();
                stake.Box(Matrix4x4.Translate(new Vector3(at.x, stakeH * 0.5f, at.z + 0.03f)), new Vector3(0.045f, stakeH, 0.045f), Wood);
                var stakeGo = MapBuilder.Place(rootName + "_SheetStake", root, MapBuilder.SaveMesh(stake.Build("Tut_" + rootName + "_SheetStake")), material, root.position, root.rotation);
                stakeGo.isStatic = true;
            }
            else
            {
                // Mismas cuentas que LabLectern: el liston de laton izquierdo esta a railOut del centro, en el eje X del lienzo aplanado.
                Vector3 right = canvasRotLocal * Vector3.right, fwd = canvasRotLocal * Vector3.forward;
                Vector3 hr = Flat(right).normalized;
                float railOut = CanvasSize * 0.5f + TutorialLecternRules.BoardMargin + 0.0125f;
                const float gap = 0.03f;
                at = local + fwd * 0.02f - hr * (railOut + gap + SheetSize * 0.5f);
                rotLocal = Quaternion.LookRotation(Flat(fwd).sqrMagnitude > 1e-4f ? Flat(fwd).normalized : Vector3.forward, Vector3.up) * Quaternion.Euler(0f, 0f, SheetTilt);
                // Grapa: listoncito detras del papel que llega hasta el liston de laton.
                float arm = gap + 0.0125f + 0.02f;
                m.Box(Matrix4x4.Translate(new Vector3(SheetSize * 0.5f + arm * 0.5f - 0.03f, SheetSize * 0.5f - 0.025f, 0.012f)), new Vector3(arm + 0.06f, 0.03f, 0.016f), DarkWood);
            }
            var go = MapBuilder.Place("SealPlaque", root, MapBuilder.SaveMesh(m.Build("Tut_" + rootName + "_Sheet")), material, root.TransformPoint(at), root.rotation * rotLocal);
            go.isStatic = false;
            go.AddComponent<SealPlaque>().Configure(guide, SheetDrawing);
            return go;
        }

        /// <summary>Cuánto se mete el marco del atril bajo los bordes del papel (m): el centro queda abierto (el hechizo sale por detrás).</summary>
        public const float BackingOverlap = 0.03f;

        // ---------------------------------------------------------------- atril alto del laboratorio (atriles24)

        // Paleta de los muebles WHA (Tools/Blender/WHA/muebles.py: wood 8F6138, wood_dark 5C3B24, salvia 7E9C6E, brass DBA83F).
        private static readonly Color LabWood = new Color(0.561f, 0.380f, 0.220f), LabWoodDark = new Color(0.361f, 0.231f, 0.141f);
        private static readonly Color LabSalvia = new Color(0.494f, 0.612f, 0.431f), LabBrass = new Color(0.859f, 0.659f, 0.247f);
        /// <summary>Grosor del cabezal (m) y radio del collar de arriba de la columna (TutorialLecternRules.PostHalf).</summary>
        private const float LabHeadThick = 0.04f, LabCollar = 0.06f;

        /// <summary>Atriles de libro (el del viento, el de la alquimia, los 11 de afuera y el grimorio del laboratorio): alto del centro de la
        /// tabla (como el papel de los del piso de dibujo), grados desde la vertical (el libro a 25° de la horizontal, como antes) y tabla.</summary>
        internal const float BookLecternY = TutorialLecternRules.PaperCenterY, BookLecternTilt = 65f;
        internal static readonly Vector2 BookLecternBoard = new Vector2(0.52f, 0.42f);
        /// <summary>Giro del libro apoyado en un atril de libro (en el marco del atril): su +Y es la cara de la tabla.</summary>
        internal static Quaternion BookOnLectern => Quaternion.Euler(BookLecternTilt - 90f, 0f, 0f);

        /// <summary>
        /// atriles24 (Tamara: «teníamos un estándar muy lindo, hay unos en el laboratorio»): el atril alto B del laboratorio
        /// (Tools/Blender/WHA/laboratorio.py easel_B, SM_Lab_AtrilAlto) armado para cualquier giro de la tabla, porque el FBX la trae fija a
        /// 15° y los demas van parados (tutoriales de afuera), a 45° (piso de dibujo), a 50° (grimorio) o a 65° (libros). Es el UNICO
        /// generador de atriles de dibujo y de libro del mapa. Pie en cruz, columna torneada con anillo de latón y collar oscuro, cabezal
        /// salvia con listones de latón a los costados, repisa con labio abajo y dos perillas de latón arriba.
        /// Marco <paramref name="frame"/>: origen en el piso al pie del atril, +Z de quien lo usa hacia el atril, +Y arriba.
        /// <paramref name="center"/> es el centro de la cara de la tabla (papel o libro; la madera queda detrás) y <paramref name="headRot"/> su
        /// giro, como el de un lienzo: la cara (-Z) mira a quien lo usa. <paramref name="board"/>: ancho y alto de la tabla.
        /// Con <paramref name="paper"/> &gt; 0 (lado del papel) el cabezal es un marco ABIERTO que entra <see cref="BackingOverlap"/> bajo los
        /// bordes del papel (el hechizo sale por detrás, modelos17) y la repisa apoya el borde de abajo del papel; sin papel es macizo.
        /// La columna va bajo el punto de la tabla a <paramref name="columnAlong"/> medias alturas del centro (-1: el borde de abajo, que deja
        /// libre lo de debajo y detrás, como la piedra del atril 7; 0: el centro). El pie no pasa de <paramref name="footMaxZ"/> hacia afuera.
        /// Devuelve centro y tamaño (en el marco) de la caja de colisión de la columna.
        /// </summary>
        internal static (Vector3 center, Vector3 size) LabLectern(LowPolyMesh b, Matrix4x4 frame, Vector3 center, Quaternion headRot, Vector2 board,
            float paper = 0f, float columnAlong = -1f, float footMaxZ = float.MaxValue)
        {
            Vector3 n = headRot * Vector3.back, up = headRot * Vector3.up, right = headRot * Vector3.right;   // n: la cara, hacia quien lo usa
            Matrix4x4 Head(Vector3 at) => frame * Matrix4x4.TRS(at, headRot, Vector3.one);
            float hw = board.x * 0.5f, hh = board.y * 0.5f;

            // Cabezal salvia (la cara al ras del centro): macizo, o marco abierto alrededor del papel.
            Vector3 slab = center - n * (LabHeadThick * 0.5f + 0.002f);
            if (paper <= 0f) b.Box(Head(slab), new Vector3(board.x, board.y, LabHeadThick), LabSalvia);
            else
            {
                float inner = paper * 0.5f - BackingOverlap;
                float bandX = hw - inner, bandY = hh - inner;
                foreach (float s in new[] { -1f, 1f })
                {
                    b.Box(Head(slab + up * (s * (inner + bandY * 0.5f))), new Vector3(board.x, bandY, LabHeadThick), LabSalvia);
                    b.Box(Head(slab + right * (s * (inner + bandX * 0.5f))), new Vector3(bandX, inner * 2f, LabHeadThick), LabSalvia);
                }
            }
            // Listones de latón a los costados, repisa con labio (bajo el papel, o bajo la tabla) y perillas arriba.
            foreach (float s in new[] { -1f, 1f })
                b.Box(Head(center + right * (s * (hw + 0.0125f)) + n * 0.005f), new Vector3(0.025f, board.y + 0.02f, 0.025f), LabBrass);
            Vector3 low = center - up * ((paper > 0f ? paper * 0.5f : hh) + 0.011f);
            b.Box(Head(low + n * 0.03f), new Vector3(board.x + 0.02f, 0.022f, 0.07f), LabWoodDark);
            b.Box(Head(low + n * 0.06f + up * 0.017f), new Vector3(board.x + 0.02f, 0.035f, 0.012f), LabWoodDark);
            Vector3 top = center + up * hh;
            foreach (float s in new[] { -1f, 1f })
                b.Frustum(Head(top + right * (s * (hw + 0.0125f))), 0.022f, 0.01f, 0f, 0.05f, 8, LabBrass);

            // Columna: vertical bajo la cara de atrás del cabezal, en el punto elegido de la tabla.
            Vector3 hold = center - n * (LabHeadThick + 0.002f) + up * (hh * Mathf.Clamp(columnAlong, -1f, 1f));
            Vector3 foot = new Vector3(hold.x, 0f, hold.z);
            float topY = hold.y - 0.005f;
            Matrix4x4 At(float y) => frame * Matrix4x4.Translate(foot + Vector3.up * y);
            // Pie en cruz, no mas grande que la tabla (el atril entra en su lugar); hacia quien lo usa hasta 25 cm, para no pisarlo, y hacia
            // afuera mas corto si hay algo atrás.
            float xHalf = Mathf.Min(0.31f, hw), zBack = Mathf.Min(Mathf.Min(0.31f, hh), footMaxZ - foot.z), zFront = Mathf.Min(0.25f, hh);
            float zMid = (zBack - zFront) * 0.5f;
            b.Box(frame * Matrix4x4.Translate(foot + new Vector3(0f, 0.035f, 0f)), new Vector3(xHalf * 2f, 0.07f, 0.08f), LabWoodDark);
            b.Box(frame * Matrix4x4.Translate(foot + new Vector3(0f, 0.035f, zMid)), new Vector3(0.08f, 0.07f, zBack + zFront), LabWoodDark);
            b.Frustum(At(0f), 0.09f, 0.07f, 0.07f, 0.12f, 8, LabWood);
            // Proporciones del easel_B (columna de 1,12 m): anillo de latón a la mitad, collar oscuro de 7 cm arriba.
            float ring = 0.55f * Mathf.Max(0.3f, topY) / 1.12f, collar = topY - 0.07f;
            b.Frustum(At(0f), 0.045f, 0.035f, 0.12f, ring, 8, LabWood);
            b.Frustum(At(0f), 0.05f, 0.05f, ring, ring + 0.05f, 8, LabBrass);
            b.Frustum(At(0f), 0.035f, 0.04f, ring + 0.05f, collar, 8, LabWood);
            b.Frustum(At(0f), LabCollar, 0.05f, collar, topY, 8, LabWoodDark);
            return (foot + Vector3.up * (topY * 0.5f), new Vector3(LabCollar * 2f, topY, LabCollar * 2f));
        }

        /// <summary>Atril con la tabla inclinada <paramref name="tilt"/> grados desde la vertical (hacia atrás); ver la otra sobrecarga.</summary>
        internal static (Vector3 center, Vector3 size) LabLectern(LowPolyMesh b, Matrix4x4 frame, Vector3 center, float tilt, Vector2 board,
            float paper = 0f, float columnAlong = -1f, float footMaxZ = float.MaxValue)
            => LabLectern(b, frame, center, Quaternion.Euler(tilt, 0f, 0f), board, paper, columnAlong, footMaxZ);

        /// <summary>
        /// Atril de libro (el mismo modelo, columna al centro) en el marco <paramref name="frame"/> (pie en el piso, +Z de quien lee hacia el
        /// atril). Devuelve la pose del libro apoyado en la tabla, en el mismo marco.
        /// </summary>
        internal static (Vector3 at, Quaternion rot) BookLectern(LowPolyMesh b, Matrix4x4 frame)
        {
            Vector3 face = new Vector3(0f, BookLecternY, 0f);
            LabLectern(b, frame, face, BookLecternTilt, BookLecternBoard, 0f, 0f);
            return (face, BookOnLectern);
        }

        /// <summary>
        /// Bloque de piedra rompible del nicho de formas (como la piedra de la puerta de la torre: MeshCollider + Breakable). Si ya existe lo
        /// devuelve. Lo usa tambien HarnessTutorials para medir antes del Build (en Play).
        /// </summary>
        public static GameObject EnsureCrushBlock(Transform archive, Material material)
        {
            var existing = GameObject.Find(TutorialChallenges.ArchiveCrushBlock);
            if (existing != null) return existing;
            if (archive == null) return null;
            Vector3 size = TutorialChallenges.ArchiveCrushBlockSize;
            var stone = new Color(0.55f, 0.53f, 0.5f);
            var b = new LowPolyMesh();
            b.Box(Matrix4x4.Translate(new Vector3(0f, size.y * 0.5f, 0f)), size, stone, stone * 1.1f);
            b.Box(Matrix4x4.TRS(new Vector3(0f, size.y * 0.62f, 0f), Quaternion.Euler(0f, 14f, 0f), Vector3.one), size * 0.86f, stone * 0.9f);
            Mesh mesh = b.Build("Tut_Archive_CrushBlock");
            if (!Application.isPlaying) mesh = MapBuilder.SaveMesh(mesh);
            Vector3 at = At(archive, TutorialChallenges.ArchiveCrushBlockAt);
            var go = new GameObject(TutorialChallenges.ArchiveCrushBlock);
            go.transform.SetParent(archive, true);
            go.transform.SetPositionAndRotation(at, archive.rotation);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.AddComponent<Breakable>();
            if (!Application.isPlaying)
            {
                GameObjectUtility.SetStaticEditorFlags(go, (StaticEditorFlags)~0 & ~StaticEditorFlags.BatchingStatic);
                Undo.RegisterCreatedObjectUndo(go, go.name);
            }
            return go;
        }

        /// <summary>Blancos que arma el Build de los atriles (bloque del Archivo, roca y murito del Taller); los demas ya estan en el mapa.</summary>
        private static void EnsureTargets(Transform site, Material material, TutorialChallenge p)
        {
            foreach (string name in p.Targets)
            {
                if (name == TutorialChallenges.ArchiveCrushBlock) EnsureCrushBlock(site, material);
                else if (name == TutorialChallenges.EarthCrushRock) EnsureEarthCrushRock(site, material);
                else if (name == TutorialChallenges.EarthCrushWall) EnsureEarthCrushWall(site, material);
            }
        }

        /// <summary>
        /// Roca suelta del Taller de piedra que la tierra con crush pulveriza (info8). Armado que paso fisica (como hara
        /// <c>CrushTargets.MakeRock</c> de fisica-suelo2): Rigidbody, collider y ElementReactive con el perfil Piedra (fracturable,
        /// fuerza 3); Respawnable para volver con el reinicio. Si ya existe la devuelve. Tambien la usa HarnessTutorials en Play.
        /// </summary>
        public static GameObject EnsureEarthCrushRock(Transform workshop, Material material)
        {
            var existing = GameObject.Find(TutorialChallenges.EarthCrushRock);
            if (existing != null) return existing;
            if (workshop == null) return null;
            float s = TutorialChallenges.EarthCrushRockSize;
            var stone = new Color(0.52f, 0.5f, 0.47f);
            var b = new LowPolyMesh();
            // Bocha irregular: dos troncos de cono de 7 lados, el de arriba girado y corrido (low-poly, como las piedras del mapa).
            b.Frustum(Matrix4x4.identity, s * 0.42f, s * 0.5f, 0f, s * 0.45f, 7, stone, false, true);
            b.Frustum(Matrix4x4.TRS(new Vector3(0.03f, 0f, -0.02f), Quaternion.Euler(0f, 26f, 0f), Vector3.one), s * 0.5f, s * 0.22f, s * 0.45f, s * 0.85f, 7, stone * 1.08f);
            Mesh mesh = b.Build("Tut_Earth_CrushRock");
            if (!Application.isPlaying) mesh = MapBuilder.SaveMesh(mesh);
            var go = new GameObject(TutorialChallenges.EarthCrushRock);
            go.transform.SetParent(workshop, true);
            go.transform.SetPositionAndRotation(At(workshop, TutorialChallenges.EarthCrushRockAt), workshop.rotation * Quaternion.Euler(0f, 17f, 0f));
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            var col = go.AddComponent<MeshCollider>();
            col.sharedMesh = mesh;
            col.convex = true;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 60f;   // pesada: no la mueven las cajas ni el viento
            go.AddComponent<Respawnable>();
            var reactive = go.AddComponent<ElementReactive>();
            var profile = AssetDatabase.LoadAssetAtPath<MaterialProfile>("Assets/_Project/Data/Materials/Piedra.asset");
            if (profile != null)
            {
                var so = new SerializedObject(reactive);
                so.FindProperty("profile").objectReferenceValue = profile;
                so.ApplyModifiedProperties();
            }
            else Debug.LogWarning("[Tutoriales] falta Data/Materials/Piedra.asset: la roca de earth.pulverize no se va a romper.");
            if (!Application.isPlaying) Undo.RegisterCreatedObjectUndo(go, go.name);
            return go;
        }

        /// <summary>
        /// Murito de piedra aparte del Taller (info8) que la tierra con crush perfora: MeshCollider + Breakable, sin batching estatico, como
        /// el bloque del Archivo (fisica: <c>CrushTargets.MakeWall</c>). Va 1,2 m delante del muro del fondo para no cortar el edificio.
        /// </summary>
        public static GameObject EnsureEarthCrushWall(Transform workshop, Material material)
        {
            var existing = GameObject.Find(TutorialChallenges.EarthCrushWall);
            if (existing != null) return existing;
            if (workshop == null) return null;
            Vector3 size = TutorialChallenges.EarthCrushWallSize;
            var stone = new Color(0.58f, 0.55f, 0.5f);
            var b = new LowPolyMesh();
            // Tres hiladas de bloques corridos y una tapa de laja: se lee como pirca chica y el hueco del corte se nota.
            int rows = 3;
            float h = size.y / rows;
            for (int r = 0; r < rows; r++)
            {
                float shift = (r % 2 == 0 ? 0f : 0.5f) * (size.x / 4f);
                for (int k = 0; k < 4; k++)
                {
                    float x0 = -size.x * 0.5f + k * size.x / 4f + shift, x1 = Mathf.Min(x0 + size.x / 4f, size.x * 0.5f);
                    x0 = Mathf.Max(x0, -size.x * 0.5f);
                    if (x1 - x0 < 0.05f) continue;
                    var c = LowPolyMesh.Jitter(stone, 0.06f, 7100 + r * 8 + k);
                    b.Box(Matrix4x4.Translate(new Vector3((x0 + x1) * 0.5f, h * (r + 0.5f), 0f)), new Vector3(x1 - x0 - 0.01f, h - 0.01f, size.z), c, c * 1.06f);
                }
            }
            b.Box(Matrix4x4.Translate(new Vector3(0f, size.y + 0.03f, 0f)), new Vector3(size.x + 0.08f, 0.06f, size.z + 0.08f), stone * 1.12f);
            Mesh mesh = b.Build("Tut_Earth_CrushWall");
            if (!Application.isPlaying) mesh = MapBuilder.SaveMesh(mesh);
            var go = new GameObject(TutorialChallenges.EarthCrushWall);
            go.transform.SetParent(workshop, true);
            go.transform.SetPositionAndRotation(At(workshop, TutorialChallenges.EarthCrushWallAt), workshop.rotation);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.AddComponent<Breakable>();
            if (!Application.isPlaying)
            {
                GameObjectUtility.SetStaticEditorFlags(go, (StaticEditorFlags)~0 & ~StaticEditorFlags.BatchingStatic);
                Undo.RegisterCreatedObjectUndo(go, go.name);
            }
            return go;
        }

        /// <summary>
        /// Hacia donde sale el hechizo de un ejercicio (mundo): arriba si el papel va acostado; si el catalogo deja Aim = adelante y hay
        /// blancos, hacia el blanco mas cercano (o el centro del aro); si no, Aim llevado al marco del sitio. Lo usa tambien el harness.
        /// </summary>
        public static Vector3 AimOf(TutorialChallenge c, Vector3 canvasCenter)
        {
            if (c.Canvas == ChallengeCanvas.PaperFlat || c.Aim == Vector3.up) return Vector3.up;
            var siteGo = GameObject.Find(c.Site);
            Transform t = siteGo != null ? siteGo.transform : null;
            if (t != null && c.Goal == ChallengeGoal.TargetThroughRing)
            {
                float legX = MapStructures.WfRingRadius + 0.12f;
                Vector3 g = t.TransformPoint(new Vector3(0f, 0f, MapStructures.WfRingZ));
                g.y = Mathf.Max(GroundY(t.TransformPoint(new Vector3(-legX, 0f, MapStructures.WfRingZ))), GroundY(t.TransformPoint(new Vector3(legX, 0f, MapStructures.WfRingZ)))) + MapStructures.WfRingCenter;
                return (g - canvasCenter).normalized;
            }
            if (c.Aim == Vector3.forward && c.Targets.Length > 0)
            {
                Vector3 best = Vector3.zero;
                float bestD = float.MaxValue;
                foreach (string name in c.Targets)
                {
                    var go = GameObject.Find(name);
                    if (go == null) continue;
                    var r = go.GetComponentInChildren<Renderer>();
                    Vector3 p = r != null ? r.bounds.center : go.transform.position;
                    float d = (p - canvasCenter).sqrMagnitude;
                    if (d < bestD) { bestD = d; best = p; }
                }
                if (bestD < float.MaxValue) return (best - canvasCenter).normalized;
            }
            return t != null ? t.TransformDirection(c.Aim).normalized : c.Aim.normalized;
        }

        /// <summary>Punto local al sitio (Y sobre el suelo de ese punto) llevado al mundo.</summary>
        public static Vector3 At(Transform site, Vector3 local)
        {
            Vector3 p = site.TransformPoint(new Vector3(local.x, 0f, local.z));
            // Juguetes sin sitio (raiz Map, en el origen): el rayo arranca desde el terreno de ese punto, no desde y = 0.
            if (site.parent == null && site.name == TutorialChallenges.WorldSite) p.y = MapBuilder.Ground(p.x, p.z).y;
            p.y = GroundY(p) + local.y;
            return p;
        }

        private static float GroundY(Vector3 p)
        {
            var hits = Physics.RaycastAll(p + Vector3.up * 2.2f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MinValue;
            foreach (var h in hits)
            {
                if (h.rigidbody != null && !h.rigidbody.isKinematic) continue;   // ni cajas ni plumas
                if (h.collider.GetComponentInParent<DrawingCanvas>() != null) continue;
                if (h.point.y > best) best = h.point.y;
            }
            return best > float.MinValue ? best : p.y;
        }

        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        // ---------------------------------------------------------------- juguetes (Docs/TUTORIALCITOS_JUGUETES.md)

        /// <summary>Tablita con la linea «Probá: …» de un juguete, encima de la plaquita del sello.</summary>
        private static readonly Vector3 HintBoard = new Vector3(0.62f, 0.24f, 0.02f); // textos24: 0,24 de alto para tres renglones legibles (antes 0,17)
        private const string InfoIconsPath = "Assets/_Project/Resources/UI/InfoIcons.asset";
        /// <summary>Cartelito de la campana de la torre (no lleva atril: la torre es de los tutoriales de la torre, KI-169).</summary>
        public const string BellSignName = "Toy_BellSign";
        /// <summary>El cartelito va entre la campana (Polar 4,3 m, 298°; la arma MapTowerJoints) y el centro de la torre.</summary>
        private const float BellSignRadius = 3.5f, BellSignAngle = 298f;

        private static void HintLabel(Transform parent, Vector3 at, string text)
        {
            var go = new GameObject("Hint");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at + new Vector3(0f, 0f, -0.004f);
            var label = go.AddComponent<TMPro.TextMeshPro>();
            var font = FontBuilder.LoadBookFont();
            if (font != null) label.font = font;
            label.rectTransform.sizeDelta = new Vector2(HintBoard.x - 0.04f, HintBoard.y - 0.02f);
            label.alignment = TMPro.TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 0.12f;
            label.fontSizeMax = 0.42f;
            label.textWrappingMode = TMPro.TextWrappingModes.NoWrap; // textos24: los saltos vienen escritos en el desafío; el tamaño se achica hasta que entren
            label.color = CanvasDesigns.SignInk;
            label.spriteAsset = AssetDatabase.LoadAssetAtPath<TMPro.TMP_SpriteAsset>(InfoIconsPath);
            label.text = SpellSimulator.UI.ControlScheme.ToRich(text);
        }

        /// <summary>
        /// Cartelito «empujala / soplala» junto a la campana de la torre, si fisica6 ya la colgo (si no, no hace nada). El texto mira al centro.
        /// textos24: con las medidas, la tinta y el ícono de los carteles de madera (CanvasDesigns.Sign), apoyado en el piso de la torre. En PC
        /// la campana (boca a 2,55 m) no se alcanza con el cuerpo: el texto y el ícono de PC dicen solo Ráfaga; en VR, empujarla con la mano.
        /// </summary>
        private static void ToyBellSign(Material material)
        {
            var old = GameObject.Find(BellSignName);
            if (old != null) Object.DestroyImmediate(old);
            var bell = GameObject.Find("Tower_Bell");
            var tower = GameObject.Find("Tower");
            if (bell == null || tower == null) return;
            Vector3 origin = MapBuilder.TowerOrigin();
            Vector3 at = origin + TowerBuilder.Polar(BellSignRadius, BellSignAngle, 0f);
            Vector3 viewer = Flat(origin - at).normalized;
            // Mismo tablero que CanvasDesigns.Sign (1 x 0,55 sobre un poste de 1,7 m); Sign no sirve tal cual porque apoya el cartel en el
            // terreno y este va sobre el piso de la torre.
            const float boardW = 1.0f, boardH = 0.55f, boardY = 1.45f;
            var b = new LowPolyMesh();
            b.Box(Matrix4x4.Translate(new Vector3(0f, 0.85f, 0.07f)), new Vector3(0.1f, 1.7f, 0.09f), CanvasDesigns.SignPost);
            b.Box(Matrix4x4.Translate(new Vector3(0f, boardY, 0f)), new Vector3(boardW, boardH, 0.05f), CanvasDesigns.SignBoard);
            var go = MapBuilder.Place(BellSignName, tower.transform, MapBuilder.SaveMesh(b.Build(BellSignName + "_v2")), material, at, Quaternion.LookRotation(-viewer));
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.85f, 0.04f);
            col.size = new Vector3(boardW, 1.7f, 0.18f);
            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(go.transform, false);
            labelGo.transform.localPosition = new Vector3(0f, boardY, -0.03f);
            var label = labelGo.AddComponent<TMPro.TextMeshPro>();
            var font = FontBuilder.LoadBookFont();
            if (font != null) label.font = font;
            label.spriteAsset = AssetDatabase.LoadAssetAtPath<TMPro.TMP_SpriteAsset>(InfoIconsPath);
            label.rectTransform.sizeDelta = new Vector2(boardW - 0.05f, boardH - 0.05f);
            label.alignment = TMPro.TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 0.2f;
            label.fontSizeMax = 0.7f;
            label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            label.color = CanvasDesigns.SignInk;
            float iconWidth = SignIcons.Add(go, material, new Vector3(0f, boardY, 0f), boardW, boardH, -0.025f);
            if (iconWidth > 0f)
            {
                label.rectTransform.sizeDelta = new Vector2(boardW - iconWidth - 0.04f, boardH - 0.05f);
                labelGo.transform.localPosition = new Vector3((iconWidth - 0.04f) * 0.5f, boardY, -0.03f);
            }
            go.AddComponent<SpellSimulator.World.DeviceText>().Setup(label, "<b>Soplala</b>\ncon <b>Ráfaga</b>", "<b>Empujala</b>\no soplala con <b>Ráfaga</b>");
            Undo.RegisterCreatedObjectUndo(go, BellSignName);
        }
    }
}
