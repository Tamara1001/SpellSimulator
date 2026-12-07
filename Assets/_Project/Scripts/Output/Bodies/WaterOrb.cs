using UnityEngine;
using UnityEngine.Rendering;
using SpellSimulator.Reactions;

namespace SpellSimulator.Output
{
    /// <summary>
    /// Masa de agua que flota sobre el sello (FISICAS_PLAN, Plan W c; Tamara la aprobó el 2026-12-07): con un hechizo de agua que
    /// sostiene (Hold), una esfera de agua tiembla en el punto del agarre mientras dura el cuerpo del hechizo y gotea; cuando el
    /// hechizo se apaga cae como un globo y revienta al tocar algo (salpicadura y charco). Un objeto por hechizo, sin allocations
    /// por frame. Cuentas en <see cref="WaterOrbMath"/>.
    /// </summary>
    public sealed class WaterOrb : MonoBehaviour
    {
        private const float MinEnvelope = 0.05f;
        private const float GrowSeconds = 0.35f;
        private const float MaxFallSeconds = 4f;
        private const int BurstDrops = 18;
        private const float BurstSpeed = 3.2f;

        private static Mesh sphereMesh;

        private enum State { Waiting, Floating, Falling, Done }

        private MagicField field;
        private MeshRenderer rend;
        private ParticleSystem drops;
        private State state;
        private float radius, grow, dripTimer, fallTime, inkPower;
        private Vector3 velocity;

        /// <summary>Radio de la masa (m), para el test de humo.</summary>
        public float Radius => radius;
        /// <summary>¿Está flotando sobre el sello? (para el test de humo).</summary>
        public bool Floating => state == State.Floating;

        private static Mesh SphereMesh()
        {
            if (sphereMesh != null) return sphereMesh;
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphereMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmp);
            return sphereMesh;
        }

        /// <summary>Crea la masa si el hechizo de agua sostiene algo (Hold) o lleva signos de esfera. Queda suelta en la escena: cae después del hechizo.</summary>
        public static WaterOrb Create(MagicField field, ElementLook look)
        {
            if (field == null || !field.HasWaterMass) return null;
            Material mat = WaterJetTube.SharedMaterial();
            if (mat == null) return null;

            var go = new GameObject("WaterOrb");
            go.transform.position = field.WaterMassPoint;
            go.AddComponent<MeshFilter>().sharedMesh = SphereMesh();
            var rend = go.AddComponent<MeshRenderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;
            rend.enabled = false;

            var orb = go.AddComponent<WaterOrb>();
            orb.field = field;
            orb.rend = rend;
            orb.inkPower = field.InkPower;
            orb.radius = WaterOrbMath.Radius(field.HoldRadius, orb.inkPower);
            go.transform.localScale = Vector3.zero;
            if (look != null) orb.drops = WaterEffects.Create("WaterOrbDrops", go.transform, look, 0.9f, 1f);
            MagicWorld.WorldReset += orb.OnWorldReset;
            return orb;
        }

        private void OnDestroy() => MagicWorld.WorldReset -= OnWorldReset;

        private void OnWorldReset()
        {
            if (this != null) Destroy(gameObject);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            switch (state)
            {
                case State.Waiting:
                    if (field == null) { Destroy(gameObject); return; }
                    if (field.SinceStrike < 0f || field.BodyEnvelope < MinEnvelope) return;
                    state = State.Floating;
                    rend.enabled = true;
                    break;

                case State.Floating:
                    if (field == null || field.BodyEnvelope < MinEnvelope) { Release(); return; }
                    grow = Mathf.Min(1f, grow + dt / GrowSeconds);
                    float env = Mathf.Clamp01(field.BodyEnvelope);
                    transform.position = field.WaterMassPoint;
                    transform.localScale = WaterOrbMath.Wobble(Time.time, 1f) * (radius * 2f * grow * Mathf.Lerp(0.85f, 1f, env));
                    Drip(dt);
                    break;

                case State.Falling:
                    fallTime += dt;
                    Vector3 from = transform.position;
                    Vector3 to = WaterOrbMath.Fall(from, ref velocity, Physics.gravity, dt);
                    Vector3 step = to - from;
                    float len = step.magnitude;
                    if (len > 1e-5f && Physics.SphereCast(from, radius * 0.6f, step / len, out RaycastHit hit, len, ~0, QueryTriggerInteraction.Ignore))
                    {
                        Burst(hit.point, hit.normal);
                        return;
                    }
                    transform.position = to;
                    transform.localScale = WaterOrbMath.Wobble(Time.time * 1.8f, 0.6f) * (radius * 2f);
                    if (fallTime > MaxFallSeconds) Burst(transform.position, Vector3.up);
                    break;
            }
        }

        private void Drip(float dt)
        {
            if (drops == null) return;
            dripTimer += dt * WaterOrbMath.DripsPerSecond * Mathf.Max(0.5f, inkPower);
            if (dripTimer < 1f) return;
            dripTimer -= 1f;
            Vector3 bottom = transform.position + Vector3.down * radius * 0.9f;
            WaterEffects.Stream(drops, bottom, Vector3.down * 0.4f, 0.9f, 1);
        }

        /// <summary>El hechizo se apagó: la masa queda libre y cae.</summary>
        private void Release()
        {
            state = State.Falling;
            velocity = Vector3.zero;
            fallTime = 0f;
            field = null;
        }

        private void Burst(Vector3 point, Vector3 normal)
        {
            state = State.Done;
            rend.enabled = false;
            if (drops != null)
            {
                drops.transform.SetParent(null, true);
                WaterEffects.Burst(drops, point + normal * 0.05f, BurstDrops, BurstSpeed);
                Destroy(drops.gameObject, 2f);
            }
            if (normal.y > 0.5f && !WaterPuddleManager.InsideWater(point))
                WaterPuddleManager.AddImpact(point, normal, WaterOrbMath.PuddleLiters(radius), inkPower);
            Destroy(gameObject);
        }
    }
}
