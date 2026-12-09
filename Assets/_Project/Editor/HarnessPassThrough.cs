using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using SpellSimulator.Player;
using SpellSimulator.World;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Chequeo del smoke para KI-193, sin visor: en una escena de fisica aparte (simulada a mano) un jugador como el real
    /// (Rigidbody dinamico + capsula) camina contra una copia de una hoja suelta apoyada en el piso y contra una copia de un atril
    /// real. Mide cuanto se mueven y cuanto avanza el jugador (el atril de 25 kg no se corre: frena al jugador y no lo deja acercarse). Corre dos veces: sin <see cref="PlayerPassThrough"/> (la medicion del bug) y con el (lo que se
    /// chequea). Devuelve null si pasa; <paramref name="report"/> trae las mediciones.
    /// fisica21: la hoja y el atril se eligen siempre igual (hoja de papel mas chica, atril de ~25 kg) y no arrancan tocandose.
    /// </summary>
    public static class HarnessPassThrough
    {
        private const float Dt = 0.02f;
        private const int SettleSteps = 25, WalkSteps = 90;
        private const float WalkSpeed = 1.4f;
        private const float Walk = WalkSpeed * WalkSteps * Dt; // lo que avanza el jugador si nada lo frena
        private static int sceneCount; // nombres unicos: la escena se descarga asincronica

        public static string Run(out string report)
        {
            report = "";
            PhysicalCanvas sheet = FindLooseSheet();
            CanvasEasel easel = FindEasel();
            if (sheet == null || easel == null) return "KI-193: falta una hoja suelta o un atril para copiar";
            string picked = $"hoja «{sheet.name}», atril «{RootOf(easel).name}»";
            Vector3 off = Measure(sheet, easel, false, out string offError);
            Vector3 on = Measure(sheet, easel, true, out string onError);
            report = $"{picked} | sin proteccion: hoja {off.x * 100f:F1} cm, atril {off.y * 100f:F1} cm, el jugador avanza {off.z:F2}/{Walk:F2} m"
                + $" | con proteccion: hoja {on.x * 100f:F1} cm, atril {on.y * 100f:F1} cm, avanza {on.z:F2} m";
            if (offError != null) return "KI-193: " + offError;
            if (onError != null) return "KI-193: " + onError;
            if (on.x > 0.02f) return $"KI-193: el jugador empuja la hoja del piso ({on.x * 100f:F1} cm; {picked})";
            if (on.y > 0.02f) return $"KI-193: el jugador empuja el atril ({on.y * 100f:F1} cm; {picked})";
            if (on.z < Walk * 0.9f) return $"KI-193: el atril frena al jugador (avanza {on.z:F2} de {Walk:F2} m; {picked})";
            // La medicion sin proteccion tiene que mostrar el bug (si no, el chequeo no prueba nada).
            if (off.x <= 0.02f && off.y <= 0.02f && off.z > Walk - 0.3f) return "KI-193: sin proteccion el jugador no choca (el escenario de prueba ya no reproduce el bug)";
            return null;
        }

        /// <summary>
        /// fisica21: siempre la misma hoja, una de papel comun (hasta <see cref="MaxSheetMass"/> kg) y la mas chica que se pueda pisar.
        /// Antes tomaba la primera que devolvia Unity, que cambia con cada mapa regenerado: si salia la hoja gigante del campo
        /// (1 x 1,4 m), tocaba el atril de la prueba y el atril la corria aunque el jugador la atravesara.
        /// </summary>
        private static PhysicalCanvas FindLooseSheet()
        {
            PhysicalCanvas best = null;
            float bestSize = float.MaxValue;
            foreach (PhysicalCanvas c in Object.FindObjectsByType<PhysicalCanvas>(FindObjectsSortMode.None))
            {
                Rigidbody rb = c.GetComponent<Rigidbody>();
                Collider col = c.GetComponent<Collider>();
                if (c.Docked || c.IsHeld || c.transform.parent != null || rb == null || rb.isKinematic || col == null) continue;
                if (rb.mass > MaxSheetMass) continue;
                float size = col.bounds.size.magnitude;
                if (size < 0.1f) continue;
                if (size < bestSize - 1e-4f || (Mathf.Abs(size - bestSize) <= 1e-4f && string.CompareOrdinal(c.name, best.name) < 0))
                {
                    best = c;
                    bestSize = size;
                }
            }
            return best;
        }

        private const float MaxSheetMass = 1.5f;
        private const float EaselMass = 25f; // el atril comun del mapa (KI-193 se midio con uno de 25 kg)
        private const float SheetEaselGap = 0.2f; // la hoja y el atril de la prueba no se tocan

        /// <summary>fisica21: siempre el mismo atril, el de masa mas cercana a la del atril comun (no el del lienzo gigante, de 80 kg).</summary>
        private static CanvasEasel FindEasel()
        {
            CanvasEasel best = null;
            float bestScore = float.MaxValue;
            foreach (CanvasEasel e in Object.FindObjectsByType<CanvasEasel>(FindObjectsSortMode.None))
            {
                Rigidbody rb = e.GetComponentInParent<Rigidbody>();
                if (rb == null || rb.isKinematic) continue;
                float score = Mathf.Abs(rb.mass - EaselMass);
                if (score < bestScore - 1e-3f || (Mathf.Abs(score - bestScore) <= 1e-3f && string.CompareOrdinal(RootOf(e).name, RootOf(best).name) < 0))
                {
                    best = e;
                    bestScore = score;
                }
            }
            return best;
        }

        private static GameObject RootOf(CanvasEasel easel)
        {
            Rigidbody rb = easel.GetComponentInParent<Rigidbody>();
            return rb != null ? rb.gameObject : easel.gameObject;
        }

        /// <summary>Caja que envuelve los colliders solidos de un objeto (y sus hijos).</summary>
        private static bool SolidBounds(GameObject root, out Bounds bounds)
        {
            bounds = default;
            bool any = false;
            foreach (Collider c in root.GetComponentsInChildren<Collider>())
            {
                if (!c.enabled || c.isTrigger) continue;
                if (any) bounds.Encapsulate(c.bounds); else { bounds = c.bounds; any = true; }
            }
            return any;
        }

        /// <summary>Devuelve (desplazamiento de la hoja, desplazamiento del atril, avance del jugador) en metros.</summary>
        private static Vector3 Measure(PhysicalCanvas sheetSource, CanvasEasel easelSource, bool protect, out string error)
        {
            error = null;
            Vector3 moved = Vector3.zero;
            Scene scene = SceneManager.CreateScene("HarnessPassThrough" + (protect ? "On" : "Off") + (++sceneCount), new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            PhysicsScene physics = scene.GetPhysicsScene();
            Vector3 origin = new Vector3(40f, -420f, 0f);
            try
            {
                var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
                SceneManager.MoveGameObjectToScene(ground, scene);
                ground.transform.position = origin + Vector3.down * 0.5f;
                ground.transform.localScale = new Vector3(20f, 1f, 20f);

                var player = new GameObject("HarnessPlayer");
                SceneManager.MoveGameObjectToScene(player, scene);
                player.transform.position = origin + new Vector3(0f, 1.005f, -1.5f); // pies apenas sobre el piso
                var body = player.AddComponent<Rigidbody>();
                body.mass = 1f;
                body.useGravity = false;
                body.freezeRotation = true;
                var capsule = player.AddComponent<CapsuleCollider>();
                capsule.height = 2f;
                capsule.radius = 0.3f;

                // Hoja acostada en el piso, en el camino; atril un poco mas adelante y al costado.
                GameObject sheet = Object.Instantiate(sheetSource.gameObject, origin + new Vector3(0f, 0.05f, -0.3f), Quaternion.identity);
                SceneManager.MoveGameObjectToScene(sheet, scene);
                Rigidbody sheetBody = sheet.GetComponent<Rigidbody>();
                sheet.transform.rotation = sheetSource.transform.rotation;
                GameObject easelRoot = RootOf(easelSource);
                GameObject easel = Object.Instantiate(easelRoot, origin + new Vector3(0.1f, 0f, 0.9f), easelRoot.transform.rotation);
                SceneManager.MoveGameObjectToScene(easel, scene);
                // fisica21: la hoja y el atril no pueden arrancar tocandose (si no, el atril corre la hoja y el chequeo culpa al jugador).
                Physics.SyncTransforms();
                if (SolidBounds(sheet, out Bounds sheetBox) && SolidBounds(easel, out Bounds easelBox))
                {
                    float push = sheetBox.max.z + SheetEaselGap - easelBox.min.z;
                    if (push > 0f) easel.transform.position += Vector3.forward * push;
                }
                Rigidbody easelBody = easel.GetComponent<Rigidbody>();
                if (sheetBody == null || easelBody == null) { error = "las copias no tienen Rigidbody"; return moved; }
                sheetBody.isKinematic = false;
                easelBody.isKinematic = false;
                var nearby = new Collider[96];
                var playerColliders = new List<Collider>(8);
                var scratch = new List<Collider>(16);

                // Que todo se asiente antes de medir.
                for (int i = 0; i < SettleSteps; i++) physics.Simulate(Dt);
                Vector3 sheetStart = sheetBody.position, easelStart = easelBody.position;
                float playerStart = body.position.z;

                if (protect && PlayerPassThrough.Scan(player.transform, physics, nearby, playerColliders, scratch) == 0)
                {
                    error = "el escaneo no encontro la hoja ni el atril";
                    return moved;
                }
                if (protect)
                {
                    // fisica21: que la hoja haya quedado ignorada de verdad (si no, el desplazamiento seria del jugador y no de otra cosa).
                    foreach (Collider c in sheet.GetComponentsInChildren<Collider>())
                        if (c.enabled && !c.isTrigger && !Physics.GetIgnoreCollision(c, capsule))
                        {
                            error = $"el escaneo no ignoro el collider «{c.name}» de la hoja";
                            return moved;
                        }
                }
                for (int i = 0; i < WalkSteps; i++)
                {
                    body.linearVelocity = Vector3.forward * WalkSpeed; // camina derecho hacia la hoja y el atril
                    physics.Simulate(Dt);
                }
                Vector3 ds = sheetBody.position - sheetStart, de = easelBody.position - easelStart;
                moved = new Vector3(new Vector2(ds.x, ds.z).magnitude, new Vector2(de.x, de.z).magnitude, body.position.z - playerStart);
            }
            catch (System.Exception e)
            {
                error = "excepcion: " + e.Message;
            }
            finally
            {
                // Descargar la escena destruye todo lo creado.
                SceneManager.UnloadSceneAsync(scene);
            }
            return moved;
        }
    }
}
