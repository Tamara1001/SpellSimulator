using UnityEngine;
using UnityEngine.SceneManagement;
using SpellSimulator.Player;
using SpellSimulator.World;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Chequeo del smoke para soltar desde la mano principal (matriz de agarre): en una escena de fisica aparte, una copia de una
    /// herramienta real se suelta con el collider prendido adentro de la capsula de un jugador como el real, como pasa al soltar
    /// en la mano. Mide la velocidad horizontal maxima (la gravedad no aporta nada horizontal: todo es el empujon de la capsula).
    /// Corre sin y con <see cref="HeldBodySafety.ReleaseGrace"/>. Devuelve null si con la proteccion casi no se mueve de costado.
    /// </summary>
    public static class HarnessToolDrop
    {
        private const float Dt = 0.02f;
        private const int Steps = 25;
        private const float MaxProtected = 0.3f; // m/s horizontales
        private static int sceneCount; // nombres unicos: la escena se descarga asincronica

        public static string Run(out string report)
        {
            report = "";
            PhysicalTool source = null;
            foreach (PhysicalTool t in Object.FindObjectsByType<PhysicalTool>(FindObjectsSortMode.None))
                if (t.Kind == PhysicalTool.ToolKind.Pen && t.GetComponent<Rigidbody>() != null && t.GetComponentInChildren<Collider>(true) != null) { source = t; break; }
            if (source == null) return "soltar: no hay una pluma para copiar";
            float off = Measure(source, false, out string offError);
            float on = Measure(source, true, out string onError);
            report = $"pluma soltada adentro de la capsula: sin proteccion sale a {off:F2} m/s de costado, con proteccion {on:F2} m/s";
            if (offError != null || onError != null) return "soltar: " + (offError ?? onError);
            return on <= MaxProtected ? null : $"soltar: la pluma sale disparada aunque se ignore al jugador ({on:F2} m/s)";
        }

        private static float Measure(PhysicalTool source, bool protect, out string error)
        {
            error = null;
            float maxSide = 0f;
            Scene scene = SceneManager.CreateScene("HarnessToolDrop" + (++sceneCount), new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            PhysicsScene physics = scene.GetPhysicsScene();
            Vector3 origin = new Vector3(-60f, -440f, 0f);
            try
            {
                var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
                SceneManager.MoveGameObjectToScene(ground, scene);
                ground.transform.position = origin + Vector3.down * 0.5f;
                ground.transform.localScale = new Vector3(10f, 1f, 10f);

                var player = new GameObject("HarnessPlayer");
                SceneManager.MoveGameObjectToScene(player, scene);
                player.transform.position = origin + new Vector3(0f, 1.005f, 0f);
                var body = player.AddComponent<Rigidbody>();
                body.mass = 1f;
                body.useGravity = false;
                body.isKinematic = true; // quieto: lo que se mide es la pluma
                var capsule = player.AddComponent<CapsuleCollider>();
                capsule.height = 2f;
                capsule.radius = 0.3f;

                // Donde queda la mano al soltar en PC: adelante y a la derecha, adentro del radio de la capsula.
                GameObject tool = Object.Instantiate(source.gameObject, origin + new Vector3(0.12f, 1.35f, 0.18f), source.transform.rotation);
                SceneManager.MoveGameObjectToScene(tool, scene);
                tool.transform.SetParent(null);
                foreach (Collider c in tool.GetComponentsInChildren<Collider>(true)) { c.enabled = true; c.isTrigger = false; }
                Rigidbody rb = tool.GetComponent<Rigidbody>();
                rb.isKinematic = false;
                rb.useGravity = true;
                rb.linearVelocity = Vector3.zero;
                if (protect && HeldBodySafety.ReleaseGrace(tool, player.transform) == null)
                {
                    error = "ReleaseGrace no aplico";
                    return 0f;
                }
                for (int i = 0; i < Steps; i++)
                {
                    physics.Simulate(Dt);
                    Vector3 v = rb.linearVelocity;
                    maxSide = Mathf.Max(maxSide, new Vector2(v.x, v.z).magnitude);
                }
            }
            catch (System.Exception e)
            {
                error = "excepcion: " + e.Message;
            }
            finally
            {
                SceneManager.UnloadSceneAsync(scene);
            }
            return maxSide;
        }
    }
}
