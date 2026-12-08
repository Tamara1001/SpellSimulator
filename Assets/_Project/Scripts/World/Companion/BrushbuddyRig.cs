using UnityEngine;

namespace SpellSimulator.World.Companion
{
    /// <summary>
    /// Anima por código el esqueleto del Brushbuddy (sin clips). Gatea como oruga (una joroba que viaja de la cola a la cabeza, con
    /// un serpenteo chico); quieto respira, mira alrededor y levanta la cabeza cuando lo ven; gira cabeza y cuello hacia la cara del
    /// jugador y, si lo miran de cerca, mueve la cola y da un saltito (decidido con Tamara, 2026-12-07; curvas en
    /// <see cref="BrushbuddyMotion"/>). Además tiembla al huir, se sacude mojado y patalea en el aire. Los ejes se miden en la pose de
    /// reposo respecto de la raíz, así no depende de cómo el FBX orientó cada hueso.
    /// </summary>
    public class BrushbuddyRig : MonoBehaviour
    {
        private static readonly string[] SpineNames = { "Spine_0", "Spine_1", "Spine_2", "Spine_3", "Spine_4", "Spine_5", "Spine_6", "Head" };
        private static readonly string[] LegNames = { "Leg_FL", "Leg_FR", "Leg_BL", "Leg_BR" };
        private static readonly float[] LegPhase = { 0f, Mathf.PI, Mathf.PI, 0f };

        /// <summary>
        /// Signo del cabeceo de los huesos: con -1, un ángulo «arriba» positivo levanta la cabeza. Si en las capturas la cabeza
        /// baja en vez de subir, se da vuelta acá y nada más (KI-160: el signo de LiftProfile nunca se verificó en Play).
        /// </summary>
        public const float UpSign = -1f;

        // Cuánto levanta cada hueso de la columna cuando se para a mirar (grados hacia arriba; los 3 delanteros).
        // ~60 % del perfil original: con los huesos de 12,5 cm la cara terminaba mirando al cielo (WHA_MODELOS §2).
        private static readonly float[] LiftProfile = { 0f, 0f, 0f, 0f, 4f, 13f, 18f, 11f };

        private const float HumpAngle = 9f, HumpAngleFlee = 12f;   // joroba de la oruga (grados) a velocidad de marcha
        private const float SideAngle = 5f, SideAngleFlee = 7f;    // serpenteo lateral (antes 11/16: ahora manda la joroba)
        private const float NoticeLift = 0.6f;                     // «te vio»: cuánto más levanta la cabeza (fracción del perfil)

        private Brushbuddy buddy;
        private Transform root, model;
        private Transform[] spine;
        private Transform[] legs;
        private Quaternion[] spineRest, legRest;
        private Vector3[] spineUp, spineRight, legRight;   // ejes de la raíz expresados en cada hueso
        private Vector3 modelRest;
        private float phase, humpPhase, lift, shiver, wiggle, lookWeight, idleWeight;
        private float sinceSeen = 99f, sinceHappy = 99f, happyCooldown;
        private bool wasSeen;
        private int seed;

        /// <summary>Busca los huesos debajo de <paramref name="model"/>; la raíz física es este GameObject.</summary>
        public bool Bind(Transform model)
        {
            buddy = GetComponent<Brushbuddy>();
            root = transform;
            this.model = model;
            modelRest = model.localPosition;
            seed = GetInstanceID();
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

        /// <summary>Alegría actual (0 a 1), para el harness.</summary>
        public float Happiness => BrushbuddyMotion.Happy(sinceHappy);

        /// <summary>Hace que se alegre ahora (harness y capturas), sin esperar a que lo miren.</summary>
        public void Cheer()
        {
            sinceHappy = 0f;
            happyCooldown = BrushbuddyMotion.HappyCooldown;
        }

        private void LateUpdate()
        {
            if (buddy == null || spine == null) return;
            float dt = Time.deltaTime;
            float t = Time.time;
            BuddyState st = buddy.State;
            float speed = buddy.GroundSpeed;

            bool idle = st == BuddyState.Idle, flee = st == BuddyState.Flee, air = st == BuddyState.Airborne, shake = st == BuddyState.Shake;
            float walk = Mathf.Clamp01(speed / BrushbuddyBrain.FollowSpeed);
            float sideAmp = walk * (flee ? SideAngleFlee : SideAngle);
            float humpAmp = air ? 0f : walk * (flee ? HumpAngleFlee : HumpAngle);
            phase += dt * (5f + speed * 7f) * (air ? 2.5f : 1f);
            humpPhase += dt * (3f + speed * 4f);   // la oruga ondula más lento que el serpenteo: se ve cada joroba
            if (phase > 1000f) phase -= 1000f;
            if (humpPhase > 1000f) humpPhase -= 1000f;
            lift = Mathf.MoveTowards(lift, idle ? 1f : flee ? 0.55f : air ? 0f : 0.2f, dt * 2.5f);
            shiver = Mathf.MoveTowards(shiver, flee ? 1f : 0f, dt * 4f);
            wiggle = shake ? Mathf.Max(0f, 1f - buddy.TimeInState / BrushbuddyBrain.ShakeTime) : Mathf.MoveTowards(wiggle, 0f, dt * 3f);
            idleWeight = Mathf.MoveTowards(idleWeight, idle ? 1f : 0f, dt * 2f);

            // «Te vio» y alegría: el jugador lo mira (quieto) desde cerca.
            bool looking = buddy.PlayerLooking;
            float dist = buddy.Senses.DistanceToPlayer;
            bool seen = idle && looking && dist < BrushbuddyMotion.NoticeRange;
            sinceSeen = seen && !wasSeen ? 0f : sinceSeen + dt;
            wasSeen = seen;
            happyCooldown -= dt;
            if (BrushbuddyMotion.ShouldGetHappy(idle, looking, dist, happyCooldown)) Cheer();
            sinceHappy += dt;
            if (sinceHappy > 99f) sinceHappy = 99f;
            if (sinceSeen > 99f) sinceSeen = 99f;
            float notice = BrushbuddyMotion.Notice(sinceSeen);
            float happy = BrushbuddyMotion.Happy(sinceHappy);

            // Mirarte (cerca o si lo miran) o, si no, mirar alrededor. Cabeza y cuello: los 3 huesos delanteros.
            bool attend = idle && buddy.LookTarget != Vector3.zero && (looking || dist < BrushbuddyBrain.FollowStart);
            lookWeight = Mathf.MoveTowards(lookWeight, attend ? 1f : 0f, dt * 3f);
            Vector2 look = Vector2.zero;
            if (buddy.LookTarget != Vector3.zero)
                look = BrushbuddyMotion.LookAngles(root.InverseTransformPoint(buddy.LookTarget), root.InverseTransformPoint(spine[spine.Length - 1].position));
            float headYaw = (look.x * lookWeight + BrushbuddyMotion.LookAroundYaw(t, seed) * (1f - lookWeight) * idleWeight) / 3f;
            float headPitch = look.y * lookWeight / 3f;

            for (int i = 0; i < spine.Length; i++)
            {
                bool neck = i >= 5;
                float yaw = BrushbuddyBrain.CrawlAngle(phase, i, sideAmp)
                            + wiggle * 28f * Mathf.Sin(t * 26f + i * 1.3f)
                            + shiver * 2.5f * Mathf.Sin(t * 47f + i * 2.1f)
                            + BrushbuddyMotion.Wag(t, i, happy)
                            + (neck ? headYaw : 0f);
                float up = LiftProfile[i] * (lift + notice * NoticeLift)
                           + BrushbuddyMotion.CaterpillarPitch(humpPhase, i, humpAmp)
                           + BrushbuddyMotion.Breath(t, i) * idleWeight
                           + (neck ? headPitch : 0f);
                if (air) up += 14f * Mathf.Sin(phase * 0.7f + i * 0.8f);   // se enrosca y estira en el aire
                spine[i].localRotation = spineRest[i]
                                         * Quaternion.AngleAxis(yaw, spineUp[i])
                                         * Quaternion.AngleAxis(UpSign * up, spineRight[i]);
            }

            float legAmp = air ? 50f : walk * 35f;
            for (int i = 0; i < legs.Length; i++)
            {
                if (legs[i] == null) continue;
                float a = legAmp * Mathf.Sin(phase * 2f + LegPhase[i]);
                legs[i].localRotation = legRest[i] * Quaternion.AngleAxis(a, legRight[i]);
            }

            // Saltito de alegría: visual (el cuerpo físico sigue en el piso, así no cuenta como volar).
            if (model != null) model.localPosition = modelRest + Vector3.up * BrushbuddyMotion.Hop(sinceHappy);
        }
    }
}
