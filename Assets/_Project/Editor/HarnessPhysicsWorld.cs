using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.Compiler;
using SpellSimulator.Core;
using SpellSimulator.Lab;
using SpellSimulator.Output;
using SpellSimulator.Reactions;
using SpellSimulator.World;
using Object = UnityEngine.Object;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// fisica30: chequeos de la fisica general del mundo (Tamara: «el viento afecta poco a todo», «no se ve que el agua afecte al lago»,
    /// «la cascada deberia empujar al player», puente). Lo llama <see cref="HarnessPlaySmoke"/> con una linea.
    /// 1) Viento: cajas de varias masas en el chorro de la receta gust (banco del laboratorio), antes (masa real) y despues (masa efectiva).
    /// 2) Puente: un papel con viento se mueve junto al tablero y el tablero se hamaca de costado.
    /// 3) Corriente: el jugador y una caja que flota, en el arroyo al pie de la cascada, avanzan hacia el fin del lago.
    /// 4) Lago: un papel con chorro de agua junto al lago agita la superficie y sube el nivel un poco; despues vuelve.
    /// </summary>
    public static class HarnessPhysicsWorld
    {
        // ---- corrida suelta (sin el smoke completo): HarnessPhysicsWorld.RunStandalone() por MCP; resultado en Logs/harness-physics30.txt
        private const string FlagKey = "HarnessPhysicsWorld.State";
        private static readonly string ResultPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "harness-physics30.txt"));
        private static IEnumerator running;
        private static readonly StringBuilder results = new StringBuilder();

        public static void RunStandalone()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ResultPath));
            File.WriteAllText(ResultPath, "RUNNING");
            SessionState.SetInt(FlagKey, 1);
            EditorApplication.isPlaying = true;
        }

        [InitializeOnLoadMethod]
        private static void Hook() => EditorApplication.update += Tick;

        private static void Tick()
        {
            if (SessionState.GetInt(FlagKey, 0) == 0 || !EditorApplication.isPlaying) return;
            if (running == null)
            {
                if (Time.frameCount < 90) return;
                results.Clear();
                running = Run(Object.FindFirstObjectByType<LabSealBench>(), Object.FindFirstObjectByType<MagicWorld>(),
                    (ok, msg) => results.AppendLine((ok ? "PASS " : "FAIL ") + msg)).GetEnumerator();
            }
            bool more;
            try { more = running.MoveNext(); }
            catch (Exception e) { results.AppendLine("EXCEPCION " + e); more = false; }
            if (more) return;
            running = null;
            SessionState.SetInt(FlagKey, 0);
            File.WriteAllText(ResultPath, results.ToString());
            EditorApplication.isPlaying = false;
        }

        public const float WindBoxMinMoved = 0.5f;   // m que debe moverse en 0,8 s la caja de 5 kg
        private static readonly float[] Masses = { 0.5f, 2f, 5f, 20f };

        public static IEnumerable Run(LabSealBench bench, MagicWorld world, Action<bool, string> check)
        {
            // ------------------------------------------------------------ 1) viento sobre cajas
            var report = new StringBuilder();
            float[] before = new float[Masses.Length], after = new float[Masses.Length];
            if (bench != null && world != null)
            {
                float saved = WindMath.WindMassExponent;
                for (int pass = 0; pass < 2; pass++)
                {
                    WindMath.WindMassExponent = pass == 0 ? 1f : saved;
                    for (int m = 0; m < Masses.Length; m++)
                    {
                        world.ResetWorld();
                        bench.ApplyRecipe("gust");
                        bench.SetVar(LabSealVarId.Tremor, 0f);
                        bench.Launch();
                        MagicField field = null;
                        for (float end = Time.realtimeSinceStartup + 1.5f; Time.realtimeSinceStartup < end && field == null;)
                        {
                            yield return null;
                            foreach (var f in MagicField.Active)
                                if (f != null && f.Element == ElementType.Wind && f.BodyEnvelope > 0.3f) { field = f; break; }
                        }
                        float moved = -1f;
                        if (field != null)
                        {
                            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                            box.name = "Smoke_Fisica30_Box";
                            box.transform.position = field.Frame.Origin + field.MainDirection * (field.ConeLength * 0.3f);
                            box.transform.localScale = Vector3.one * 0.4f;
                            var rb = box.AddComponent<Rigidbody>();
                            rb.mass = Masses[m];
                            rb.useGravity = false;
                            Physics.SyncTransforms();
                            Vector3 start = rb.position;
                            for (float end = Time.time + 0.8f; Time.time < end && rb != null;) yield return null;
                            if (rb != null) moved = Vector3.Distance(rb.position, start);
                            Object.Destroy(box);
                        }
                        if (pass == 0) before[m] = moved; else after[m] = moved;
                    }
                }
                WindMath.WindMassExponent = saved;
                world.ResetWorld();
                yield return null;
            }
            for (int m = 0; m < Masses.Length; m++) report.Append($"{Masses[m]:0.#} kg: {before[m]:F2}→{after[m]:F2} m; ");
            bool windOk = after[2] >= WindBoxMinMoved && after[2] > before[2] && after[3] < after[2] && after[0] >= after[1];
            check(windOk, $"fisica30: el viento mueve cajas de varias masas (en 0,8 s, antes→después: {report}la de 5 kg pide ≥ {WindBoxMinMoved:F1} m y las pesadas se mueven menos)");

            // ------------------------------------------------------------ 2) puente con viento
            var bridgeGo = GameObject.Find("RopeBridge_Arroyo");
            var bridge = bridgeGo != null ? bridgeGo.GetComponent<RopeBridge>() : null;
            var paper = GameObject.Find("Paper_S");
            var canvas = paper != null ? paper.GetComponent<DrawingCanvas>() : null;
            float swayMax = 0f, windSeen = 0f;
            string bridgeInfo = "sin puente o sin papel";
            if (bridge != null && canvas != null && world != null)
            {
                Vector3 a = bridge.AnchorA, b = bridge.AnchorB;
                Vector3 across = (b - a).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, new Vector3(across.x, 0f, across.z)).normalized;
                Vector3 mid = (a + b) * 0.5f + Vector3.up * 0.15f; // el chorro pasa un poco bajo el punto de prueba del puente (0,4 m sobre el tablero)
                foreach (object step in CastAt(canvas, world, mid - side * 2.5f, side)) yield return step;
                var dbg = new StringBuilder();
                foreach (var f in MagicField.Active)
                    if (f != null) dbg.Append($" [{f.Element} origen {f.Frame.Origin} dir {f.MainDirection} largo {f.ConeLength:F1} env {f.BodyEnvelope:F2} viento en el medio {f.WindVelocityAt((a + b) * 0.5f)}]");
                dbg.Append($" papel en {paper.transform.position}, medio del puente {(a + b) * 0.5f}, lado {side}");
                for (float end = Time.time + 2.5f; Time.time < end;)
                {
                    yield return null;
                    swayMax = Mathf.Max(swayMax, Mathf.Abs(bridge.Sway));
                    windSeen = Mathf.Max(windSeen, Mathf.Abs(bridge.WindSpeed));
                }
                bridgeInfo = dbg + $" viento de costado máx {windSeen:F1} m/s, vaivén máx {swayMax:F3} m (pide ≥ {BridgeSwayMath.MaxSway * 2f:F2} m; el paso del jugador llega a {BridgeSwayMath.MaxSway:F2} m)";
                world.ResetWorld();
                RestorePaper(paper);
                for (float end = Time.time + 2.5f; Time.time < end;) yield return null; // el tablero se aquieta
            }
            check(swayMax >= BridgeSwayMath.MaxSway * 2f, $"fisica30: el puente colgante se balancea con el viento ({bridgeInfo})");

            // ------------------------------------------------------------ 3) corriente de la cascada
            var player = PlayerRegistry.Local;
            var prb = player != null && player.Root != null ? player.Root.GetComponent<Rigidbody>() : null;
            float playerMoved = 0f, playerAlong = 0f, boxAlong = 0f;
            bool inWater = false;
            if (prb != null)
            {
                Vector3 savedPos = prb.position;
                Vector2 foot = WaterCurrentMath.Path[0], mouth = WaterCurrentMath.Path[1];
                Vector2 dir2 = (mouth - foot).normalized;
                Vector2 spot = foot + dir2 * 4f;
                Vector3 spawn = new Vector3(spot.x, SpellSimulator.World.Map.ValleyShape.WaterLevel + 0.3f, spot.y);
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                box.name = "Smoke_Fisica30_Float";
                box.transform.position = spawn + Vector3.right * 0.0f + new Vector3(dir2.y, 0f, -dir2.x) * 1.2f;
                box.transform.localScale = Vector3.one * 0.4f;
                var brb = box.AddComponent<Rigidbody>();
                brb.mass = 1f;
                prb.position = spawn;
                prb.linearVelocity = Vector3.zero;
                Physics.SyncTransforms();
                Vector3 pStart = prb.position, bStart = brb.position;
                Vector3 flowDir = new Vector3(dir2.x, 0f, dir2.y);
                for (float end = Time.time + 2f; Time.time < end;)
                {
                    yield return null;
                    foreach (var wv in WaterVolume.All) if (wv.Contains(prb.worldCenterOfMass)) inWater = true;
                }
                playerMoved = Vector3.Distance(prb.position, pStart);
                playerAlong = Vector3.Dot(prb.position - pStart, flowDir);
                boxAlong = Vector3.Dot(brb.position - bStart, flowDir);
                Object.Destroy(box);
                prb.position = savedPos;
                prb.linearVelocity = Vector3.zero;
            }
            check(inWater && playerAlong > 1.0f && boxAlong > 1.0f,
                $"fisica30: la corriente de la cascada empuja al jugador y a lo que flota hacia el fin del lago (en el agua {inWater}; en 2 s el jugador avanzó {playerAlong:F2} m de {playerMoved:F2} m, la caja {boxAlong:F2} m; pide > 1 m)");

            // ------------------------------------------------------------ 4) el lago reacciona al agua
            WaterVolume lake = null;
            foreach (var wv in WaterVolume.All)
                if (wv.name == "WaterVolume" && (wv.Bounds.size.x > 20f)) { lake = wv; break; }
            float agit = 0f, rise = 0f, settled = -1f;
            string lakeInfo = "sin lago o sin papel";
            if (lake != null && canvas != null && world != null)
            {
                Vector3 center = lake.Bounds.center;
                Vector3 shore = new Vector3(center.x + lake.Bounds.extents.x * 0.35f, lake.SurfaceY + 1.2f, center.z);
                foreach (object step in CastAt(canvas, world, shore, Vector3.left, "water")) yield return step;
                for (float end = Time.time + 3f; Time.time < end;)
                {
                    yield return null;
                    agit = Mathf.Max(agit, lake.Agitation);
                    rise = Mathf.Max(rise, lake.LevelOffset);
                }
                world.ResetWorld();
                RestorePaper(paper);
                for (float end = Time.time + 4f; Time.time < end;) yield return null;
                settled = lake.LevelOffset;
                lakeInfo = $"agitación máx {agit:F2}, nivel +{rise * 100f:F1} cm, 4 s después +{settled * 100f:F1} cm";
            }
            check(agit > 0.3f && rise > 0.02f && settled < rise, $"fisica30: un hechizo de agua agita el lago y sube su nivel un poco, y vuelve ({lakeInfo})");
        }

        private static Vector3 paperPos;
        private static Quaternion paperRot;

        private static void RestorePaper(GameObject paper)
        {
            if (paper == null) return;
            var rb = paper.GetComponent<Rigidbody>();
            if (rb != null) { rb.isKinematic = false; rb.position = paperPos; rb.rotation = paperRot; }
            paper.transform.SetPositionAndRotation(paperPos, paperRot);
            Physics.SyncTransforms();
        }

        /// <summary>
        /// Lanza un hechizo desde el papel puesto en <paramref name="at"/> con el chorro apuntando a <paramref name="desired"/>. Primero se lanza donde esta
        /// el papel para ver hacia donde sale el chorro, se gira el papel para que salga hacia <paramref name="desired"/> y se vuelve a lanzar.
        /// </summary>
        private static IEnumerable CastAt(DrawingCanvas canvas, MagicWorld world, Vector3 at, Vector3 desired, string sigil = "wind-directs-air")
        {
            var paper = canvas.gameObject;
            paperPos = paper.transform.position;
            paperRot = paper.transform.rotation;
            var rb = paper.GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;
            var caster = Object.FindFirstObjectByType<SpellCaster>();
            (string, float)[] signs = { ("column", 270f), ("column", 90f) };
            canvas.Clear();
            HarnessSeals.Draw(canvas, sigil, signs);
            caster.Cast(canvas);
            MagicField probe = null;
            for (int i = 0; i < 40 && probe == null; i++)
            {
                yield return null;
                if (MagicField.Active.Count > 0) probe = MagicField.Active[MagicField.Active.Count - 1];
            }
            Vector3 d0 = probe != null ? probe.MainDirection : paper.transform.forward;
            world.ResetWorld();
            yield return null;
            Quaternion turn = Quaternion.FromToRotation(d0, desired);
            Quaternion rot = turn * paper.transform.rotation;
            paper.transform.SetPositionAndRotation(at, rot);
            if (rb != null) { rb.position = at; rb.rotation = rot; }
            Physics.SyncTransforms();
            canvas.Clear();
            HarnessSeals.Draw(canvas, sigil, signs);
            caster.Cast(canvas);
            for (int i = 0; i < 10; i++) yield return null;
        }
    }
}
