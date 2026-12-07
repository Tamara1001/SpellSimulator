using UnityEngine;
using UnityEngine.SceneManagement;
using SpellSimulator.Player;
using SpellSimulator.World;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Chequeo del smoke para el agarre de lienzos en VR (KI-176), sin visor: en una escena de fisica aparte (simulada a mano, no
    /// toca el mundo) arma un jugador como el real (Rigidbody dinamico + capsula), dos manos (la derecha con un collider solido
    /// que hace de mano/pluma) y una caja suelta. Agarra una copia de una hoja real con la mano izquierda, la pone en pose de tabla
    /// (<see cref="PlayerInteractor.PlaceSheetInHand"/>) y la pasea a traves de la caja, el cuerpo y la otra mano; despues la
    /// suelta encimada a la capsula. Mide la velocidad que toman el jugador, la caja y la hoja. Corre dos veces: sin la proteccion
    /// (<see cref="HeldBodySafety"/>, la medicion del bug) y con ella (lo que se chequea).
    /// </summary>
    public static class HarnessVrHeld
    {
        private const float Dt = 0.02f;
        private const int SweepSteps = 40, ReleaseSteps = 25;

        public struct Result
        {
            public string Error;
            public float HandToCenter, BottomGap, PlayerSpeed, BystanderSpeed, HeldSpeed, ReleaseHorizontalSpeed, ReleasePlayerSpeed;

            public override string ToString() =>
                $"mano-centro {HandToCenter:F2} m, borde {BottomGap * 100f:F0} cm, jugador {PlayerSpeed:F2} m/s, caja {BystanderSpeed:F2} m/s, " +
                $"hoja en mano {HeldSpeed:F2} m/s, al soltar: hoja {ReleaseHorizontalSpeed:F2} m/s horiz., jugador {ReleasePlayerSpeed:F2} m/s";
        }

        /// <summary>Devuelve null si pasa o el motivo del fallo; <paramref name="report"/> trae las mediciones (con y sin proteccion).</summary>
        public static string Run(out string report)
        {
            report = "";
            PhysicalCanvas source = FindSheet();
            if (source == null) return "agarre VR (KI-176): no hay una hoja suelta para copiar";
            Result before = Measure(source, false);
            Result after = Measure(source, true);
            report = $"sin proteccion: {before} | con proteccion: {after}";
            if (after.Error != null) return "agarre VR (KI-176): " + after.Error;
            if (after.HandToCenter > 0.45f) return $"agarre VR (KI-176): la hoja queda lejos de la mano ({after.HandToCenter:F2} m)";
            if (after.BottomGap < 0f || after.BottomGap > 0.08f) return $"agarre VR (KI-176): la mano no queda en el borde de abajo ({after.BottomGap * 100f:F1} cm)";
            if (after.PlayerSpeed > 0.05f) return $"agarre VR (KI-176): la hoja en la mano empuja al jugador ({after.PlayerSpeed:F2} m/s)";
            if (after.BystanderSpeed > 0.05f) return $"agarre VR (KI-176): la hoja en la mano empuja lo que toca ({after.BystanderSpeed:F2} m/s)";
            if (after.ReleaseHorizontalSpeed > 0.5f) return $"agarre VR (KI-176): soltada contra el cuerpo sale disparada ({after.ReleaseHorizontalSpeed:F2} m/s)";
            if (after.ReleasePlayerSpeed > 0.1f) return $"agarre VR (KI-176): al soltarla empuja al jugador ({after.ReleasePlayerSpeed:F2} m/s)";
            return null;
        }

        private static PhysicalCanvas FindSheet()
        {
            foreach (PhysicalCanvas c in Object.FindObjectsByType<PhysicalCanvas>(FindObjectsSortMode.None))
            {
                if (c.Docked || c.IsHeld || c.transform.parent != null) continue;
                Rigidbody rb = c.GetComponent<Rigidbody>();
                Collider col = c.GetComponent<Collider>();
                if (rb == null || col == null || col.bounds.size.magnitude < 0.1f) continue;
                if (ObjectMover.PrefersRemote(rb)) continue; // en VR se sostiene a distancia: no es de este caso
                return c;
            }
            return null;
        }

        private static Result Measure(PhysicalCanvas source, bool protect)
        {
            var result = new Result();
            Scene scene = SceneManager.CreateScene("HarnessVrHeld" + (protect ? "On" : "Off"), new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            PhysicsScene physics = scene.GetPhysicsScene();
            Vector3 origin = new Vector3(0f, -400f, 0f); // lejos de atriles y del mundo (TrySnap mira distancias)
            GameObject sheetGo = null;
            try
            {
                // Jugador como el real: raiz con Rigidbody dinamico (masa 1, sin gravedad propia) y capsula de 2 m.
                var player = new GameObject("HarnessPlayer");
                SceneManager.MoveGameObjectToScene(player, scene);
                player.transform.position = origin;
                var body = player.AddComponent<Rigidbody>();
                body.mass = 1f;
                body.useGravity = false;
                body.freezeRotation = true;
                var capsule = player.AddComponent<CapsuleCollider>();
                capsule.height = 2f;
                capsule.radius = 0.3f;
                var head = new GameObject("Head").transform;
                head.SetParent(player.transform, false);
                head.localPosition = new Vector3(0f, 0.7f, 0f);
                var left = new GameObject("LeftHand").transform;
                left.SetParent(player.transform, false);
                left.localPosition = new Vector3(-0.2f, 0.2f, 0.5f);
                var right = new GameObject("RightHand").transform;
                right.SetParent(player.transform, false);
                right.localPosition = new Vector3(0.15f, 0.3f, 0.35f);
                var rightSolid = right.gameObject.AddComponent<SphereCollider>(); // mano/pluma solida de la otra mano
                rightSolid.radius = 0.06f;

                // Caja suelta por donde pasa la hoja.
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                SceneManager.MoveGameObjectToScene(box, scene);
                box.transform.localScale = Vector3.one * 0.15f;
                box.transform.position = origin + new Vector3(-0.45f, 0.35f, 0.6f);
                var boxBody = box.AddComponent<Rigidbody>();
                boxBody.useGravity = false;
                boxBody.mass = 1f;

                // Copia de la hoja, agarrada con la izquierda.
                sheetGo = Object.Instantiate(source.gameObject, left.position + Vector3.forward * 0.3f, source.transform.rotation);
                SceneManager.MoveGameObjectToScene(sheetGo, scene);
                var sheet = sheetGo.GetComponent<PhysicalCanvas>();
                var sheetBody = sheetGo.GetComponent<Rigidbody>();
                sheet.OnInteract(left);
                PlayerInteractor.PlaceSheetInHand(sheetGo, left, head.position);
                if (protect) HeldBodySafety.BeginHold(sheetGo, player.transform);

                Bounds b = VisualBounds(sheetGo);
                result.HandToCenter = Vector3.Distance(left.position, b.center);
                result.BottomGap = b.min.y - left.position.y;

                // Paseo: adelante -> por la caja -> dentro del cuerpo -> hasta la otra mano.
                Vector3 start = left.localPosition;
                Vector3 throughBox = box.transform.position - player.transform.position + Vector3.down * 0.1f;
                Vector3 intoBody = new Vector3(0f, 0.1f, 0.05f);
                Vector3 toOther = right.localPosition + Vector3.left * 0.05f;
                for (int i = 1; i <= SweepSteps; i++)
                {
                    float s = i / (float)SweepSteps * 3f;
                    left.localPosition = s < 1f ? Vector3.Lerp(start, throughBox, s)
                        : s < 2f ? Vector3.Lerp(throughBox, intoBody, s - 1f)
                        : Vector3.Lerp(intoBody, toOther, s - 2f);
                    physics.Simulate(Dt);
                    result.PlayerSpeed = Mathf.Max(result.PlayerSpeed, body.linearVelocity.magnitude);
                    result.BystanderSpeed = Mathf.Max(result.BystanderSpeed, boxBody.linearVelocity.magnitude);
                    if (!sheetBody.isKinematic) result.HeldSpeed = Mathf.Max(result.HeldSpeed, sheetBody.linearVelocity.magnitude);
                }

                // Soltar encimada al cuerpo (lo que pasa al bajar la mano con la hoja contra el pecho).
                left.localPosition = intoBody;
                physics.Simulate(Dt);
                body.linearVelocity = Vector3.zero;
                if (protect) HeldBodySafety.EndHold(sheetGo);
                sheet.OnDrop();
                for (int i = 0; i < ReleaseSteps; i++)
                {
                    physics.Simulate(Dt);
                    Vector3 v = sheetBody.isKinematic ? Vector3.zero : sheetBody.linearVelocity;
                    result.ReleaseHorizontalSpeed = Mathf.Max(result.ReleaseHorizontalSpeed, new Vector3(v.x, 0f, v.z).magnitude);
                    result.ReleasePlayerSpeed = Mathf.Max(result.ReleasePlayerSpeed, body.linearVelocity.magnitude);
                }
            }
            catch (System.Exception e)
            {
                result.Error = "excepcion: " + e.Message;
            }
            finally
            {
                // Descargar la escena destruye todo lo creado (la copia de la hoja incluida).
                SceneManager.UnloadSceneAsync(scene);
            }
            return result;
        }

        private static Bounds VisualBounds(GameObject go)
        {
            Bounds b = default;
            bool any = false;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
                if (any) b.Encapsulate(r.bounds);
                else { b = r.bounds; any = true; }
            }
            return b;
        }
    }
}
