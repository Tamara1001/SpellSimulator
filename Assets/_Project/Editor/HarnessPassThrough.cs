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
            CanvasEasel easel = Object.FindFirstObjectByType<CanvasEasel>();
            if (sheet == null || easel == null) return "KI-193: falta una hoja suelta o un atril para copiar";
            Vector3 off = Measure(sheet, easel, false, out string offError);
            Vector3 on = Measure(sheet, easel, true, out string onError);
            report = $"sin proteccion: hoja {off.x * 100f:F1} cm, atril {off.y * 100f:F1} cm, el jugador avanza {off.z:F2}/{Walk:F2} m"
                + $" | con proteccion: hoja {on.x * 100f:F1} cm, atril {on.y * 100f:F1} cm, avanza {on.z:F2} m";
            if (offError != null) return "KI-193: " + offError;
            if (onError != null) return "KI-193: " + onError;
            if (on.x > 0.02f) return $"KI-193: el jugador empuja la hoja del piso ({on.x * 100f:F1} cm)";
            if (on.y > 0.02f) return $"KI-193: el jugador empuja el atril ({on.y * 100f:F1} cm)";
            if (on.z < Walk * 0.9f) return $"KI-193: el atril frena al jugador (avanza {on.z:F2} de {Walk:F2} m)";
            // La medicion sin proteccion tiene que mostrar el bug (si no, el chequeo no prueba nada).
            if (off.x <= 0.02f && off.y <= 0.02f && off.z > Walk - 0.3f) return "KI-193: sin proteccion el jugador no choca (el escenario de prueba ya no reproduce el bug)";
            return null;
        }

        private static PhysicalCanvas FindLooseSheet()
        {
            foreach (PhysicalCanvas c in Object.FindObjectsByType<PhysicalCanvas>(FindObjectsSortMode.None))
            {
                Rigidbody rb = c.GetComponent<Rigidbody>();
                Collider col = c.GetComponent<Collider>();
                if (c.Docked || c.IsHeld || c.transform.parent != null || rb == null || rb.isKinematic || col == null) continue;
                if (col.bounds.size.magnitude < 0.1f) continue;
                return c;
            }
            return null;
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
                GameObject easelRoot = easelSource.GetComponentInParent<Rigidbody>() != null ? easelSource.GetComponentInParent<Rigidbody>().gameObject : easelSource.gameObject;
                GameObject easel = Object.Instantiate(easelRoot, origin + new Vector3(0.1f, 0f, 0.9f), easelRoot.transform.rotation);
                SceneManager.MoveGameObjectToScene(easel, scene);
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
