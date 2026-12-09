using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR manos] Teletransporte con la mano libre (la que no es la principal, KI-174): al señalar (indice estirado, los otros
    /// tres doblados, lejos de un lienzo) sale un arco desde la yema; pellizcar enseguida (manos18) o tocar el costado del dedo mayor con
    /// el pulgar lleva al jugador ahi. Es la opción: lo principal para moverse con las manos es caminar con el pellizco. Solo a piso
    /// caminable (casi horizontal, no algo que se mueve) y con lugar para pararse. Mueve el cuerpo como los portales (no toca
    /// <see cref="PlayerMovement"/>). Sin allocations por cuadro.
    /// </summary>
    public class VrHandTeleport : MonoBehaviour
    {
        /// <summary>Velocidad de salida del arco (m/s): 9 llega a ~8 m en llano (antes 7: ~5 m).</summary>
        public const float Speed = 9f, Gravity = 9.81f, TimeStep = 0.04f;
        public const int MaxPoints = 50;
        /// <summary>Normal minima (y) del piso de llegada.</summary>
        public const float MinUp = 0.7f;
        public const float Radius = 0.28f;
        private const float Lift = 0.05f, Cooldown = 0.3f, LineWidth = 0.012f, CanvasClearance = 0.25f;
        /// <summary>
        /// El toque del pulgar mueve la mano y el arco: se usa el último destino válido de hasta este tiempo (s) antes del toque.
        /// Antes, si en el cuadro del toque el arco temblaba a un lugar inválido, no pasaba nada.
        /// </summary>
        public const float TapGrace = 0.25f;
        /// <summary>
        /// manos18: al pasar de señalar a pellizcar el índice deja de «señalar» antes de que el pellizco cuente; se usa el último destino
        /// válido de hasta este tiempo (s). El rayo estabilizado no se mueve al doblar el dedo, así que el destino es el que se veía.
        /// </summary>
        public const float PinchGrace = 0.35f;
        private static readonly Color Valid = new Color(0.45f, 0.95f, 0.75f, 0.9f);
        private static readonly Color Invalid = new Color(0.95f, 0.45f, 0.4f, 0.6f);

        private VrHandInput hands;
        private PlayerInputReader input;
        private PlayerMovement movement;
        private Rigidbody body;
        private Transform root;
        private LineRenderer line;
        private Transform marker;
        private Material material;
        private readonly Vector3[] points = new Vector3[MaxPoints];
        private readonly RaycastHit[] hits = new RaycastHit[8];
        private readonly Collider[] overlap = new Collider[8];
        private bool wasTap;
        private float readyAt;
        private Vector3 lastValid;
        private float lastValidAt = -10f;

        /// <summary>Teletransportes hechos en la sesion (para el harness y el log).</summary>
        public static int Count { get; private set; }
        public bool HasTarget { get; private set; }
        public Vector3 Target { get; private set; }

        public void Init(VrHandInput source, PlayerInputReader reader)
        {
            hands = source;
            input = reader;
            movement = GetComponentInParent<PlayerMovement>();
            root = movement != null ? movement.transform : transform;
            body = root.GetComponent<Rigidbody>();
        }

        private void OnDestroy()
        {
            if (line != null) Destroy(line.gameObject);
            if (marker != null) Destroy(marker.gameObject);
            if (material != null) Destroy(material);
        }

        private void LateUpdate()
        {
            if (hands == null || input == null) return;
            bool right = !hands.MainRight;
            VrHandInput.Hand hand = hands.Get(right);
            // Con el indice cerca de un lienzo se esta pintando con el dedo: no sale el arco (KI-179).
            bool aiming = PlatformDetector.HandsActive && hand.Tracked && hand.Placed && hand.Gesture.Point && input.Gate == InputGate.Full
                          && !NearCanvas(hand.IndexTip);
            if (!aiming)
            {
                Show(false);
                HasTarget = false;
                wasTap = false;
                // lastValidAt queda: el pellizco que sigue a señalar confirma (ConfirmByPinch, PinchGrace).
                return;
            }

            bool valid = Trace(hand.IndexTip, hand.AimDirection, root, StandHeight, points, hits, overlap, out int count, out Vector3 target);
            HasTarget = valid;
            Target = target;
            Draw(count, valid);
            bool tap = hand.Gesture.ThumbTap;
            if (valid) { lastValid = target; lastValidAt = Time.unscaledTime; }
            if (tap && !wasTap && Time.unscaledTime >= readyAt && Time.unscaledTime - lastValidAt <= TapGrace) { lastValidAt = -10f; Go(lastValid); }
            wasTap = tap;
        }

        /// <summary>
        /// [manos18] Lo llama <see cref="VrHandInput"/> al empezar un pellizco de la mano libre: si hace menos de <see cref="PinchGrace"/> s
        /// se veía un destino válido, va ahí y devuelve true (ese pellizco ya no camina).
        /// </summary>
        public bool ConfirmByPinch()
        {
            float now = Time.unscaledTime;
            if (now < readyAt || now - lastValidAt > PinchGrace) return false;
            lastValidAt = -10f;
            Go(lastValid);
            return true;
        }

        private bool NearCanvas(Vector3 tip)
        {
            int n = Physics.OverlapSphereNonAlloc(tip, CanvasClearance, overlap, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
                if (overlap[i].TryGetComponent(out SpellSimulator.Canvas.DrawingCanvas _)) return true;
            return false;
        }

        private float StandHeight => movement != null ? movement.FeetOffset * 2f : 1.7f;

        /// <summary>Lleva al jugador parado sobre el punto (los pies ahi).</summary>
        public void Go(Vector3 point)
        {
            float feet = movement != null ? movement.FeetOffset : StandHeight * 0.5f;
            Vector3 position = point + Vector3.up * (feet + Lift);
            if (body != null)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.position = position;
            }
            root.position = position;
            Physics.SyncTransforms();
            readyAt = Time.unscaledTime + Cooldown;
            Count++;
            Debug.Log($"[VrHandTeleport] Teletransporte a {point}.");
        }

        /// <summary>
        /// Arco balistico desde <paramref name="origin"/>: devuelve true si cae en piso caminable con lugar para pararse.
        /// <paramref name="points"/> recibe el arco dibujado (count puntos). Ignora los colliders de <paramref name="ignore"/>.
        /// </summary>
        public static bool Trace(Vector3 origin, Vector3 direction, Transform ignore, float height, Vector3[] points,
            RaycastHit[] hits, Collider[] overlap, out int count, out Vector3 target)
        {
            target = origin;
            Vector3 position = origin;
            Vector3 velocity = (direction.sqrMagnitude > 1e-8f ? direction.normalized : Vector3.forward) * Speed;
            points[0] = position;
            count = 1;
            while (count < points.Length)
            {
                Vector3 next = position + velocity * TimeStep;
                velocity += Vector3.down * (Gravity * TimeStep);
                Vector3 step = next - position;
                float length = step.magnitude;
                if (length > 1e-5f && FirstHit(position, step / length, length, ignore, hits, out RaycastHit hit))
                {
                    points[count++] = hit.point;
                    target = hit.point;
                    return CanStand(hit, ignore, height, overlap);
                }
                points[count++] = next;
                position = next;
            }
            return false;
        }

        private static bool FirstHit(Vector3 from, Vector3 dir, float length, Transform ignore, RaycastHit[] hits, out RaycastHit best)
        {
            int n = Physics.RaycastNonAlloc(from, dir, hits, length, ~0, QueryTriggerInteraction.Ignore);
            best = default;
            float nearest = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (ignore != null && hits[i].collider.transform.IsChildOf(ignore)) continue;
                if (hits[i].distance < nearest) { nearest = hits[i].distance; best = hits[i]; }
            }
            return nearest < float.MaxValue;
        }

        private static bool CanStand(RaycastHit hit, Transform ignore, float height, Collider[] overlap)
        {
            if (hit.normal.y < MinUp) return false;
            Rigidbody moving = hit.rigidbody;
            if (moving != null && !moving.isKinematic) return false;
            Vector3 bottom = hit.point + Vector3.up * (Radius + Lift + 0.02f);
            Vector3 top = hit.point + Vector3.up * Mathf.Max(Radius + Lift + 0.03f, height - Radius);
            int n = Physics.OverlapCapsuleNonAlloc(bottom, top, Radius, overlap, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (ignore == null || !overlap[i].transform.IsChildOf(ignore)) return false;
            return true;
        }

        private void Show(bool on)
        {
            if (line != null && line.enabled != on) line.enabled = on;
            if (marker != null && !on && marker.gameObject.activeSelf) marker.gameObject.SetActive(false);
        }

        private void Draw(int count, bool valid)
        {
            if (line == null) Build();
            Show(true);
            line.positionCount = count;
            line.SetPositions(points);
            Color color = valid ? Valid : Invalid;
            line.startColor = color;
            line.endColor = color;
            if (marker.gameObject.activeSelf != valid) marker.gameObject.SetActive(valid);
            if (valid) marker.position = Target + Vector3.up * 0.01f;
        }

        private void Build()
        {
            material = new Material(Shader.Find("Sprites/Default")) { name = "VrTeleport" };
            line = new GameObject("ArcoTeletransporte").AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.sharedMaterial = material;
            line.widthMultiplier = LineWidth;
            line.numCapVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "DestinoTeletransporte";
            Destroy(ring.GetComponent<Collider>());
            ring.transform.localScale = new Vector3(Radius * 2f, 0.005f, Radius * 2f);
            var renderer = ring.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            block.SetColor("_Color", Valid);
            renderer.SetPropertyBlock(block);
            marker = ring.transform;
            marker.gameObject.SetActive(false);
        }
    }
}
