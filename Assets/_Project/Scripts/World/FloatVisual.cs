using UnityEngine;
using SpellSimulator.Rendering;

namespace SpellSimulator.World
{
    /// <summary>
    /// Efecto de «dejado flotando» (pedido de Tamara, 2026-12-07): un anillo de luz tenue debajo del objeto que late despacio y
    /// unas motas doradas que suben, con un destello corto al aparecer. Tambien sirve de carga mientras se mantiene el boton de
    /// soltar (<see cref="ShowCharge"/>: el anillo se va completando). Barato para Quest: un LineRenderer de 33 puntos y
    /// <see cref="MoteCount"/> esferitas sin collider, animados en LateUpdate sin allocations; materiales de
    /// <see cref="RuntimeMaterials"/> (los que URP dibuja en la build).
    /// Uso: <see cref="Attach"/> / <see cref="Detach"/> sobre cualquier objeto (con o sin Rigidbody). Con un Rigidbody, un
    /// <see cref="PhysicalCanvas"/> o un <see cref="Holdable"/>, se quita solo cuando el objeto deja de flotar (lo agarran,
    /// cae o se acopla a un atril) y con el reinicio del mundo; sin ellos queda hasta <see cref="Detach"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FloatVisual : MonoBehaviour
    {
        public const int MoteCount = 5;
        private const int Segments = 32;
        private const float PulseHz = 1.2f;
        private const float RingWidth = 0.008f, FlashWidth = 0.03f, FlashSeconds = 0.35f;
        private const float MoteRise = 0.35f, MoteSeconds = 2.4f, MoteSize = 0.016f;
        private const float MinRadius = 0.1f, MaxRadius = 0.8f;
        private static readonly Color Gold = new Color(1f, 0.82f, 0.42f);

        private static Material ringMaterial, moteMaterial;

        private enum Mode { None, Charging, Floating }

        private Mode mode;
        private float charge;
        private float startedAt;
        private Renderer[] renderers;
        private Rigidbody body;
        private PhysicalCanvas sheet;
        private Holdable holdable;
        private PinnedBody pinned;
        private GameObject fx;
        private LineRenderer ring;
        private Transform[] motes;
        private float[] motePhase;
        private readonly Vector3[] points = new Vector3[Segments + 1];

        /// <summary>True si el objeto muestra el efecto de flotando (no la carga).</summary>
        public static bool IsFloatingVisual(GameObject go) =>
            go != null && go.TryGetComponent(out FloatVisual v) && v.mode == Mode.Floating;

        /// <summary>Pone el efecto de flotando (con destello). Devuelve el componente.</summary>
        public static FloatVisual Attach(GameObject go)
        {
            if (go == null) return null;
            FloatVisual v = Ensure(go);
            v.mode = Mode.Floating;
            v.charge = 1f;
            v.startedAt = Time.time;
            v.CacheWatchers();
            return v;
        }

        /// <summary>Carga del boton de soltar (0 a 1): el anillo se va completando. Se quita con <see cref="Detach"/>.</summary>
        public static void ShowCharge(GameObject go, float charge01)
        {
            if (go == null) return;
            FloatVisual v = Ensure(go);
            v.mode = Mode.Charging;
            v.charge = Mathf.Clamp01(charge01);
        }

        /// <summary>Quita el efecto (si lo tenia).</summary>
        public static void Detach(GameObject go)
        {
            // No se destruye aca: un Attach en el mismo cuadro lo revive (Destroy es diferido y se llevaria el nuevo efecto).
            if (go != null && go.TryGetComponent(out FloatVisual v)) v.Hide();
        }

        private void Hide()
        {
            mode = Mode.None;
            if (ring != null) ring.positionCount = 0;
            if (motes != null) for (int i = 0; i < motes.Length; i++) if (motes[i] != null) motes[i].gameObject.SetActive(false);
        }

        private static FloatVisual Ensure(GameObject go)
        {
            if (!go.TryGetComponent(out FloatVisual v)) v = go.AddComponent<FloatVisual>();
            return v;
        }

        private void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
            if (ringMaterial == null) ringMaterial = RuntimeMaterials.Unlit(Gold, "FloatRing");
            if (moteMaterial == null) moteMaterial = RuntimeMaterials.Unlit(Color.Lerp(Gold, Color.white, 0.35f), "FloatMote");
            fx = new GameObject("FloatVisual_" + name);
            ring = fx.AddComponent<LineRenderer>();
            ring.sharedMaterial = ringMaterial;
            ring.useWorldSpace = true;
            ring.loop = false;
            ring.numCapVertices = 0;
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.receiveShadows = false;
            ring.positionCount = 0;
            motes = new Transform[MoteCount];
            motePhase = new float[MoteCount];
            for (int i = 0; i < MoteCount; i++)
            {
                GameObject m = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Collider moteCollider = m.GetComponent<Collider>();
                moteCollider.enabled = false;
                Destroy(moteCollider);
                m.GetComponent<Renderer>().sharedMaterial = moteMaterial;
                m.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                m.transform.SetParent(fx.transform, false);
                m.transform.localScale = Vector3.one * MoteSize;
                m.SetActive(false);
                motes[i] = m.transform;
                motePhase[i] = i / (float)MoteCount + Random.value * 0.15f;
            }
            Reactions.MagicWorld.WorldReset += OnWorldReset;
        }

        private void CacheWatchers()
        {
            TryGetComponent(out body);
            if (body == null) body = GetComponentInParent<Rigidbody>();
            TryGetComponent(out sheet);
            holdable = GetComponentInParent<Holdable>();
            TryGetComponent(out pinned);
        }

        private void OnWorldReset()
        {
            if (mode == Mode.Floating && (body != null || sheet != null || holdable != null)) Hide();
        }

        private void OnDestroy()
        {
            Reactions.MagicWorld.WorldReset -= OnWorldReset;
            if (fx != null) Destroy(fx);
        }

        /// <summary>True mientras el objeto sigue flotando (si no, el efecto se quita solo).</summary>
        private bool StillFloating()
        {
            if (holdable != null && holdable.IsHeld) return false;
            if (sheet != null) return sheet.IsFloating && !sheet.Docked && !sheet.IsHeld;
            if (pinned == null) TryGetComponent(out pinned);
            if (pinned != null) return true;
            if (body != null) return body.isKinematic; // un cuerpo que vuelve a simularse ya no flota
            return true;
        }

        private void LateUpdate()
        {
            if (mode == Mode.Floating && !StillFloating()) Hide();
            if (mode == Mode.None) { Destroy(this); return; }
            if (!TryBounds(out Bounds b)) return;

            float radius = Mathf.Clamp(Mathf.Max(b.extents.x, b.extents.z) * 1.15f, MinRadius, MaxRadius);
            Vector3 center = new Vector3(b.center.x, b.min.y - 0.02f, b.center.z);
            float t = Time.time; // visual
            float since = t - startedAt;

            int count = mode == Mode.Charging ? Mathf.Clamp(Mathf.CeilToInt(charge * Segments), 0, Segments) + (charge > 0f ? 1 : 0) : Segments + 1;
            for (int i = 0; i < count; i++)
            {
                float a = i / (float)Segments * Mathf.PI * 2f;
                points[i] = center + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
            }
            ring.positionCount = count;
            if (count > 0) ring.SetPositions(points);
            float pulse = 0.75f + 0.25f * Mathf.Sin(t * PulseHz * Mathf.PI * 2f);
            float width = mode == Mode.Charging ? RingWidth * 1.2f : RingWidth * pulse;
            if (mode == Mode.Floating && since < FlashSeconds) width = Mathf.Lerp(FlashWidth, width, since / FlashSeconds);
            ring.widthMultiplier = width;

            bool showMotes = mode == Mode.Floating;
            for (int i = 0; i < MoteCount; i++)
            {
                Transform m = motes[i];
                if (m.gameObject.activeSelf != showMotes) m.gameObject.SetActive(showMotes);
                if (!showMotes) continue;
                float u = Mathf.Repeat(t / MoteSeconds + motePhase[i], 1f);
                float a = (motePhase[i] * 6.28f) + u * 1.2f;
                float r = radius * (0.85f - 0.35f * u);
                m.position = center + new Vector3(Mathf.Cos(a) * r, u * MoteRise, Mathf.Sin(a) * r);
                m.localScale = Vector3.one * (MoteSize * Mathf.Sin(u * Mathf.PI));
            }
        }

        private bool TryBounds(out Bounds b)
        {
            b = default;
            bool any = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy || r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
                if (any) b.Encapsulate(r.bounds);
                else { b = r.bounds; any = true; }
            }
            if (!any) { b = new Bounds(transform.position, Vector3.one * 0.2f); any = true; }
            return any;
        }
    }
}
