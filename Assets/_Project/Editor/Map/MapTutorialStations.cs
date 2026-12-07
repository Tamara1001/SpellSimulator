using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Lab;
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
        /// <summary>Lado del lienzo (m): el del papel del banco con que se midio (LabSealSpec.DefaultPaperSize).</summary>
        public const float CanvasSize = LabSealSpec.DefaultPaperSize;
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

            // Soporte: poste hasta el borde de abajo del lienzo (parado) o una tabla baja (acostado).
            var b = new LowPolyMesh();
            Vector3 local = root.InverseTransformPoint(center);
            Vector3 side = Vector3.right * (CanvasSize * 0.5f + 0.12f);
            if (flat)
                b.Box(Matrix4x4.Translate(new Vector3(local.x, 0.01f, local.z)), new Vector3(CanvasSize + 0.14f, 0.02f, CanvasSize + 0.14f), DarkWood, Wood);
            else
            {
                float bottom = Mathf.Max(0.1f, local.y - CanvasSize * 0.5f);
                b.Box(Matrix4x4.Translate(new Vector3(local.x, bottom * 0.5f, local.z + 0.05f)), new Vector3(0.07f, bottom, 0.07f), Wood);
                b.Box(Matrix4x4.Translate(new Vector3(local.x, 0.03f, local.z + 0.05f)), new Vector3(0.34f, 0.06f, 0.34f), DarkWood);
                var col = new GameObject("Col_Post");
                col.transform.SetParent(root, false);
                col.transform.localPosition = new Vector3(local.x, bottom * 0.5f, local.z + 0.05f);
                col.AddComponent<BoxCollider>().size = new Vector3(0.1f, bottom, 0.1f);
            }
            // Farolito de «hecho» al costado: linterna de Coco sobre un poste de hierro, como los faroles de la torre (KI-169: antes era
            // un cubito de 10 cm con el material del mapa, beige y sin brillo, que no se notaba al prenderse).
            Vector3 lampAt = new Vector3(local.x, 0f, local.z) + side * 1.15f + (flat ? Vector3.zero : Vector3.forward * 0.05f);
            float lampH = flat ? 0.7f : Mathf.Max(0.7f, local.y + 0.1f);
            b.Box(Matrix4x4.Translate(lampAt + Vector3.up * (lampH * 0.5f)), new Vector3(0.04f, lampH, 0.04f), Iron);
            b.Box(Matrix4x4.Translate(lampAt + Vector3.up * 0.02f), new Vector3(0.16f, 0.04f, 0.16f), Iron);
            WhaProps.CocoLanternInto(b, lampAt + Vector3.up * lampH, LanternHeight, GlassOff);
            Vector3 btnLocal = flat ? new Vector3(local.x, 0.35f, local.z) - side : new Vector3(local.x, 0.65f, local.z - 0.02f) - side * 0.6f;
            if (flat && pages.Count > 1)
                b.Box(Matrix4x4.Translate(new Vector3(btnLocal.x, btnLocal.y * 0.5f - 0.03f, btnLocal.z)), new Vector3(0.05f, btnLocal.y - 0.06f, 0.05f), Wood);
            var support = MapBuilder.Place(rootName + "_Support", root, MapBuilder.SaveMesh(b.Build("Tut_" + rootName)), material, root.position, root.rotation);
            support.isStatic = true;
            // Vidrio encendido (color HDR, como LampLit de la torre), con el origen en su centro: el pulso de TutorialLampGlow lo escala ahi.
            float glassY = WhaProps.CocoGlassCenterY(LanternHeight);
            var glowMesh = new LowPolyMesh();
            WhaProps.CocoGlassInto(glowMesh, Vector3.down * glassY, LanternHeight, GlowColor);
            var glow = MapBuilder.Place("DoneGlow", root, MapBuilder.SaveMesh(glowMesh.Build("Tut_" + rootName + "_Glow")), material,
                root.TransformPoint(lampAt + Vector3.up * (lampH + glassY)), root.rotation);
            glow.AddComponent<TutorialLampGlow>();
            glow.SetActive(false);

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
            gso.FindProperty("ghostColor").colorValue = GhostColor(c0.Sigil);
            gso.ApplyModifiedProperties();

            // Zonas: plaquita con el sello de la pagina actual (la plantilla del lienzo aparece recien tras 2 fallos).
            if (!c0.Guided)
            {
                const float plaque = 0.32f;
                Vector3 plaqueLocal = flat ? new Vector3(local.x, 0.75f, local.z + CanvasSize * 0.5f + 0.2f) : new Vector3(local.x, local.y + CanvasSize * 0.5f + plaque * 0.5f + 0.08f, local.z + 0.05f);
                var pm = new LowPolyMesh();
                pm.Box(Matrix4x4.Translate(new Vector3(0f, 0f, 0.012f)), new Vector3(plaque + 0.04f, plaque + 0.04f, 0.02f), new Color(0.93f, 0.89f, 0.78f), Wood);
                if (flat) pm.Box(Matrix4x4.Translate(new Vector3(0f, -plaqueLocal.y * 0.5f, 0.03f)), new Vector3(0.05f, plaqueLocal.y, 0.05f), Wood);
                Quaternion plaqueRot = flat ? root.rotation : rot;
                var plaqueGo = MapBuilder.Place("SealPlaque", root, MapBuilder.SaveMesh(pm.Build("Tut_" + rootName + "_Plaque")), material, root.TransformPoint(plaqueLocal), plaqueRot);
                plaqueGo.isStatic = false;
                plaqueGo.AddComponent<SealPlaque>().Configure(guide, plaque - 0.04f);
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

            // Blancos del plan: bloque rompible, cajas livianas y la caja apoyada sobre el lienzo acostado.
            foreach (var p in pages)
            {
                for (int i = 0; i < p.Targets.Length; i++)
                {
                    if (p.Targets[i] == TutorialChallenges.ArchiveCrushBlock) EnsureCrushBlock(site, material);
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

        private static Color GhostColor(string sigil)
        {
            switch (sigil)
            {
                case "earth": return new Color(0.62f, 0.4f, 0.18f, 0.85f);
                case "crystal": return new Color(0.35f, 0.7f, 0.85f, 0.85f);
                case "fire": return new Color(0.9f, 0.4f, 0.15f, 0.85f);
                case "water": return new Color(0.2f, 0.45f, 0.9f, 0.8f);
                case "light": return new Color(0.85f, 0.7f, 0.2f, 0.9f);
                default: return new Color(0.25f, 0.5f, 0.95f, 0.75f);
            }
        }
    }
}
