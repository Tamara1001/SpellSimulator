using UnityEngine;

namespace SpellSimulator.World.Companion
{
    /// <summary>
    /// Anima por código el esqueleto del Brushbuddy (sin clips): ondula al gatear, levanta la cabeza para mirar al
    /// jugador, tiembla al huir, se sacude mojado y patalea en el aire. Los ejes se miden en la pose de reposo
    /// respecto de la raíz, así no depende de cómo el FBX orientó cada hueso.
    /// </summary>
    public class BrushbuddyRig : MonoBehaviour
    {
        private static readonly string[] SpineNames = { "Spine_0", "Spine_1", "Spine_2", "Spine_3", "Spine_4", "Spine_5", "Spine_6", "Head" };
        private static readonly string[] LegNames = { "Leg_FL", "Leg_FR", "Leg_BL", "Leg_BR" };
        private static readonly float[] LegPhase = { 0f, Mathf.PI, Mathf.PI, 0f };
        // Cuánto levanta cada hueso de la columna cuando se para a mirar (grados; los 3 delanteros).
        // ~60 % del perfil original: con los huesos de 12,5 cm la cara terminaba mirando al cielo (WHA_MODELOS §2).
        private static readonly float[] LiftProfile = { 0f, 0f, 0f, 0f, -4f, -13f, -18f, -11f };

        private Brushbuddy buddy;
        private Transform root;
        private Transform[] spine;
        private Transform[] legs;
        private Quaternion[] spineRest, legRest;
        private Vector3[] spineUp, spineRight, legRight;   // ejes de la raíz expresados en cada hueso
        private float phase, lift, shiver, wiggle;

        /// <summary>Busca los huesos debajo de <paramref name="model"/>; la raíz física es este GameObject.</summary>
        public bool Bind(Transform model)
        {
            buddy = GetComponent<Brushbuddy>();
            root = transform;
            spine = new Transform[SpineNames.Length];
            legs = new Transform[LegNames.Length];
            for (int i = 0; i < SpineNames.Length; i++) spine[i] = Find(model, SpineNames[i]);
            for (int i = 0; i < LegNames.Length; i++) legs[i] = Find(model, LegNames[i]);
            for (int i = 0; i < spine.Length; i++) if (spine[i] == null) { Debug.LogWarning($"[Brushbuddy] Falta el hueso {SpineNames[i]}"); return false; }

            spineRest = new Quaternion[spine.Length];
            spineUp = new Vector3[spine.Length];
            spineRight = new Vector3[spine.Length];
            for (int i = 0; i < spine.Length; i++)
            {
                spineRest[i] = spine[i].localRotation;
                Quaternion inv = Quaternion.Inverse(spine[i].rotation) * root.rotation;
                spineUp[i] = inv * Vector3.up;
                spineRight[i] = inv * Vector3.right;
            }
            legRest = new Quaternion[legs.Length];
            legRight = new Vector3[legs.Length];
            for (int i = 0; i < legs.Length; i++)
            {
                if (legs[i] == null) continue;
                legRest[i] = legs[i].localRotation;
                legRight[i] = (Quaternion.Inverse(legs[i].rotation) * root.rotation) * Vector3.right;
            }
            return true;
        }

        private static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                Transform r = Find(t.GetChild(i), name);
                if (r != null) return r;
            }
            return null;
        }

        private void LateUpdate()
        {
            if (buddy == null || spine == null) return;
            float dt = Time.deltaTime;
            BuddyState st = buddy.State;
            float speed = buddy.GroundSpeed;

            bool flee = st == BuddyState.Flee, air = st == BuddyState.Airborne, shake = st == BuddyState.Shake;
            float crawlAmp = Mathf.Clamp01(speed / BrushbuddyBrain.FollowSpeed) * (flee ? 16f : 11f);
            phase += dt * (5f + speed * 7f) * (air ? 2.5f : 1f);
            if (phase > 1000f) phase -= 1000f;
            lift = Mathf.MoveTowards(lift, st == BuddyState.Idle ? 1f : flee ? 0.55f : air ? 0f : 0.2f, dt * 2.5f);
            shiver = Mathf.MoveTowards(shiver, flee ? 1f : 0f, dt * 4f);
            wiggle = shake ? Mathf.Max(0f, 1f - buddy.TimeInState / BrushbuddyBrain.ShakeTime) : Mathf.MoveTowards(wiggle, 0f, dt * 3f);

            // Giro de la cabeza hacia el jugador (solo quieto), repartido entre los 3 huesos delanteros.
            float lookYaw = 0f;
            if (st == BuddyState.Idle && buddy.LookTarget != Vector3.zero)
            {
                Vector3 to = root.InverseTransformPoint(buddy.LookTarget);
                lookYaw = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -45f, 45f) / 3f;
            }

            for (int i = 0; i < spine.Length; i++)
            {
                float yaw = BrushbuddyBrain.CrawlAngle(phase, i, crawlAmp)
                            + wiggle * 28f * Mathf.Sin(Time.time * 26f + i * 1.3f)
                            + shiver * 2.5f * Mathf.Sin(Time.time * 47f + i * 2.1f)
                            + (i >= 5 ? lookYaw : 0f);
                float pitch = LiftProfile[i] * lift;
                if (air) pitch += 14f * Mathf.Sin(phase * 0.7f + i * 0.8f);   // se enrosca y estira en el aire
                spine[i].localRotation = spineRest[i]
                                         * Quaternion.AngleAxis(yaw, spineUp[i])
                                         * Quaternion.AngleAxis(pitch, spineRight[i]);
            }

            float legAmp = air ? 50f : Mathf.Clamp01(speed / BrushbuddyBrain.FollowSpeed) * 35f;
            for (int i = 0; i < legs.Length; i++)
            {
                if (legs[i] == null) continue;
                float a = legAmp * Mathf.Sin(phase * 2f + LegPhase[i]);
                legs[i].localRotation = legRest[i] * Quaternion.AngleAxis(a, legRight[i]);
            }
        }
    }
}
