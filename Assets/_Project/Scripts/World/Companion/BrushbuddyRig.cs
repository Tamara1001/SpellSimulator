using UnityEngine;

namespace SpellSimulator.World.Companion
{
    /// <summary>
    /// Anima por código el esqueleto del Brushbuddy (sin clips). Gatea como oruga (una joroba que viaja de la cola a la cabeza, con
    /// un serpenteo chico); quieto respira, mira alrededor y levanta la cabeza cuando lo ven; gira cabeza y cuello hacia la cara del
    /// jugador y, si lo miran de cerca, mueve la cola y da un saltito (decidido con Tamara, 2026-12-07; curvas en
    /// <see cref="BrushbuddyMotion"/>). Además tiembla al huir, se sacude mojado y patalea en el aire. Reacciones (2026-12-08): se
    /// asusta (agacha la cabeza, tiembla y da un respingo; también al arrancar a huir del fuego), festeja un sello bien lanzado con dos
    /// saltos y ladea la cabeza curioso cuando el jugador se queda quieto. Los ejes se miden en la pose de reposo respecto de la raíz,
    /// así no depende de cómo el FBX orientó cada hueso.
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

        // Cuánto levanta cada hueso de la columna cuando se para a mirar: BrushbuddyPoseMath.LiftProfile (brushbuddy22: la cabeza ya
        // no levanta, se endereza; antes terminaba mirando al cielo y el sombrero se iba para atrás).
        private static float[] LiftProfile => BrushbuddyPoseMath.LiftProfile;

        private const float HumpAngle = 9f, HumpAngleFlee = 12f;   // joroba de la oruga (grados) a velocidad de marcha
        private const float SideAngle = 5f, SideAngleFlee = 7f;    // serpenteo lateral (antes 11/16: ahora manda la joroba)
        private const float NoticeLift = 0.6f;                     // «te vio»: cuánto más levanta la cabeza (fracción del perfil)

        private IBuddyMotion buddy;
        // LOD de la copia de red (opt-faseB-red): cada cuántos cuadros se posa; el local queda en 1 (todos).
        private int lodInterval = 1, lodStagger;
        private float pendingDt;

        /// <summary>LOD de la copia de un jugador remoto: se posa cada <paramref name="interval"/> cuadros, desfasado por <paramref name="stagger"/>.</summary>
        public void SetLod(int interval, int stagger)
        {
            lodInterval = Mathf.Max(1, interval);
            lodStagger = stagger;
        }
        private Transform root, model;
        private Transform[] spine;
        private Transform[] legs;
        private Quaternion[] spineRest, legRest;
        private Vector3[] spineUp, spineRight, spineForward, legRight;   // ejes de la raíz expresados en cada hueso
        private Vector3 modelRest;
        // Agarrado (brushbuddy-agarrar): cuelga de la cabeza. Solo el local (la copia de red no sabe si lo tienen agarrado).
        private Brushbuddy local;
        private Quaternion modelRestRot;
        private Vector3 headOffset;   // cabeza − modelo, en reposo, en el espacio de la raíz
        private float hang;
        // brushbuddy22: dónde están las patitas (todas adelante: el bicho se para ahí y la cola se arrastra) y la cabeza, en reposo,
        // en el espacio del modelo. Los huesos cuelgan de la punta de la cola (Spine_0): sin esto, todo giro de la cola (alegría,
        // serpenteo, vaivén agarrado) barría el cuerpo entero alrededor de la punta de la cola: el «no» de la build intermedia 8.
        private Vector3 legAnchorRest, legAxisRest, headRestLocal;
        private float restSegment;
        private const int LegBone = BrushbuddyMotion.ShakeFirstBone;   // Spine_6: su pivote está sobre las patitas traseras
        /// <summary>Punto que lleva el movedor: el centro de la cápsula (BrushbuddySpawner: BodyRadius + 5 mm). Ahí queda la cabeza.</summary>
        private static readonly Vector3 HangAnchor = new Vector3(0f, 0.075f, 0f);
        private const float HeldNeckBend = 20f;   // grados por hueso (los 3 del cuello): colgando, la cara mira al jugador
        private const float HeldTailSway = 6f;    // la cola se mece
        private const float HeldLegs = 25f;       // patalea, más tranquilo que en el aire (50)
        private float phase, humpPhase, lift, shiver, wiggle, lookWeight, idleWeight;
        private float sinceSeen = 99f, sinceHappy = 99f, happyCooldown, sinceStartle = 99f;
        private bool wasSeen, celebrating;
        private BuddyState lastState;
        private int seed;

        /// <summary>Busca los huesos debajo de <paramref name="model"/>; la raíz física es este GameObject.</summary>
        public bool Bind(Transform model)
        {
            buddy = GetComponent<IBuddyMotion>();   // el local (Brushbuddy) o la copia de red (BrushbuddyPuppet): agregarlo antes de Bind
            root = transform;
            this.model = model;
            modelRest = model.localPosition;
            modelRestRot = model.localRotation;
            local = GetComponent<Brushbuddy>();
            seed = GetInstanceID();
            spine = new Transform[SpineNames.Length];
            legs = new Transform[LegNames.Length];
            for (int i = 0; i < SpineNames.Length; i++) spine[i] = Find(model, SpineNames[i]);
            for (int i = 0; i < LegNames.Length; i++) legs[i] = Find(model, LegNames[i]);
            for (int i = 0; i < spine.Length; i++) if (spine[i] == null) { Debug.LogWarning($"[Brushbuddy] Falta el hueso {SpineNames[i]}"); return false; }
            headOffset = root.InverseTransformPoint(spine[spine.Length - 1].position) - modelRest;   // el modelo es hijo directo de la raíz
            legAnchorRest = model.InverseTransformPoint(spine[LegBone].position);
            legAxisRest = model.InverseTransformDirection(spine[LegBone].position - spine[LegBone - 1].position);
            headRestLocal = model.InverseTransformPoint(spine[spine.Length - 1].position);
            restSegment = Vector3.Distance(spine[spine.Length - 1].position, spine[spine.Length - 2].position);

            spineRest = new Quaternion[spine.Length];
            spineUp = new Vector3[spine.Length];
            spineRight = new Vector3[spine.Length];
            spineForward = new Vector3[spine.Length];
            for (int i = 0; i < spine.Length; i++)
            {
                spineRest[i] = spine[i].localRotation;
                Quaternion inv = Quaternion.Inverse(spine[i].rotation) * root.rotation;
                spineUp[i] = inv * Vector3.up;
                spineRight[i] = inv * Vector3.right;
                spineForward[i] = inv * Vector3.forward;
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

        /// <summary>Cuánto está parado (0 a 1, sigue la transición): lo usa el sombrero para ir a la punta de la cabeza (brushbuddy22).</summary>
        public float Stand => BrushbuddyPoseMath.StandWeight(lift);

        /// <summary>Hace que se alegre ahora (harness y capturas), sin esperar a que lo miren.</summary>
        public void Cheer()
        {
            sinceHappy = 0f;
            celebrating = false;
            happyCooldown = BrushbuddyMotion.HappyCooldown;
        }

        /// <summary>Festeja un sello bien lanzado: alegría con dos saltos (<see cref="BrushbuddyMotion.CelebrateHop"/>).</summary>
        public void Celebrate()
        {
            sinceHappy = 0f;
            celebrating = true;
            happyCooldown = BrushbuddyMotion.HappyCooldown;
        }

        /// <summary>Se asusta ahora (visual: el reculón lo da <see cref="Brushbuddy"/>). Corta el festejo.</summary>
        public void Startle()
        {
            sinceStartle = 0f;
            sinceHappy = 99f;
            happyCooldown = Mathf.Max(happyCooldown, 2f);
        }

        /// <summary>Susto actual (0 a 1), para el harness.</summary>
        public float Fright => BrushbuddyMotion.Startle(sinceStartle);

        private void LateUpdate()
        {
            if (buddy == null || spine == null) return;
            pendingDt += Time.deltaTime;
            if (lodInterval > 1)
            {
                int r = (Time.frameCount + lodStagger) % lodInterval;
                if ((r < 0 ? r + lodInterval : r) != 0) return;
            }
            float dt = pendingDt;
            pendingDt = 0f;
            float t = Time.time;
            BuddyState st = buddy.State;
            float speed = buddy.GroundSpeed;

            bool idle = st == BuddyState.Idle, flee = st == BuddyState.Flee, air = st == BuddyState.Airborne, shake = st == BuddyState.Shake;
            bool held = local != null && local.IsHeld;
            if (held) air = false;   // agarrado está en Airborne (para la red), pero cuelga tranquilo
            hang = Mathf.MoveTowards(hang, held ? 1f : 0f, dt * BrushbuddyGrabMath.BlendSpeed);
            float walk = Mathf.Clamp01(speed / BrushbuddyBrain.FollowSpeed);
            float sideAmp = walk * (flee ? SideAngleFlee : SideAngle);
            float humpAmp = air ? 0f : walk * (flee ? HumpAngleFlee : HumpAngle);
            phase += dt * (5f + speed * 7f) * (air ? 2.5f : 1f);
            humpPhase += dt * (3f + speed * 4f);   // la oruga ondula más lento que el serpenteo: se ve cada joroba
            if (phase > 1000f) phase -= 1000f;
            if (humpPhase > 1000f) humpPhase -= 1000f;
            lift = Mathf.MoveTowards(lift, idle ? 1f : flee ? 0.55f : air || held ? 0f : 0.2f, dt * 2.5f);
            shiver = Mathf.MoveTowards(shiver, flee ? 1f : 0f, dt * 4f);
            wiggle = shake ? BrushbuddyMotion.ShakeEnvelope(buddy.TimeInState) : Mathf.MoveTowards(wiggle, 0f, dt * 3f);
            idleWeight = Mathf.MoveTowards(idleWeight, idle ? 1f : 0f, dt * 2f);

            // Susto: al arrancar a huir del fuego también (lo da Brushbuddy con un hechizo cerca). Curiosidad: el jugador quieto.
            if (flee && lastState != BuddyState.Flee) Startle();
            lastState = st;
            sinceStartle = Mathf.Min(sinceStartle + dt, 99f);
            float fright = BrushbuddyMotion.Startle(sinceStartle);
            float shiverNow = Mathf.Max(shiver, fright);
            float tilt = BrushbuddyMotion.CuriousTilt(t, BrushbuddyMotion.Curious(buddy.PlayerStillTime) * idleWeight);

            // «Te vio» y alegría: el jugador lo mira (quieto) desde cerca.
            bool looking = buddy.PlayerLooking;
            float dist = buddy.DistanceToPlayer;
            bool seen = idle && looking && dist < BrushbuddyMotion.NoticeRange;
            sinceSeen = seen && !wasSeen ? 0f : sinceSeen + dt;
            wasSeen = seen;
            happyCooldown -= dt;
            if (BrushbuddyMotion.ShouldGetHappy(idle, looking, dist, happyCooldown))
            {
                Cheer();
                // audio21: el meneo de lado a lado cuando lo mirás de cerca suena con «cute moves» del equipo.
                Audio.AudioDirector director = Audio.AudioDirector.Instance;
                if (director != null) director.Play("buddy_wiggle", transform.position);
            }
            sinceHappy += dt;
            if (sinceHappy > 99f) sinceHappy = 99f;
            if (sinceSeen > 99f) sinceSeen = 99f;
            float notice = BrushbuddyMotion.Notice(sinceSeen);
            float happy = BrushbuddyMotion.Happy(sinceHappy);

            // Mirarte (cerca o si lo miran) o, si no, mirar alrededor. El giro: de las patitas traseras para adelante (Spine_6 y Head, como
            // el «no»; brushbuddy22). El cabeceo para mirarte: los 3 huesos delanteros.
            bool attend = idle && buddy.LookTarget != Vector3.zero && (looking || dist < BrushbuddyBrain.FollowStart);
            lookWeight = Mathf.MoveTowards(lookWeight, attend ? 1f : 0f, dt * 3f);
            Vector2 look = Vector2.zero;
            if (buddy.LookTarget != Vector3.zero)
                look = BrushbuddyMotion.LookAngles(root.InverseTransformPoint(buddy.LookTarget), root.InverseTransformPoint(spine[spine.Length - 1].position));
            const int turnFrom = BrushbuddyMotion.ShakeFirstBone;
            float headYaw = (look.x * lookWeight + BrushbuddyMotion.LookAroundYaw(t, seed) * (1f - lookWeight) * idleWeight) / (spine.Length - turnFrom);
            float headPitch = Mathf.Min(look.y, BrushbuddyPoseMath.LookPitchMax) * lookWeight / 3f;   // brushbuddy22: los ojos no se van a la frente
            float neckStand = 0f;   // lo que levantó el cuello al pararse: la cabeza lo deshace (BrushbuddyPoseMath.HeadCounterPitch)

            for (int i = 0; i < spine.Length; i++)
            {
                bool neck = i >= 5;
                float yaw = BrushbuddyBrain.CrawlAngle(phase, i, sideAmp)
                            + BrushbuddyMotion.ShakeYaw(t, i, wiggle)
                            + shiverNow * 2.5f * Mathf.Sin(t * 47f + i * 2.1f)
                            + BrushbuddyMotion.Wag(t, i, happy)
                            + (held ? HeldTailSway * Mathf.Sin(t * 3.1f + i * 0.7f) : 0f)
                            + (i >= turnFrom ? headYaw : 0f);
                bool head = i == spine.Length - 1;
                float stand = LiftProfile[i] * (lift + notice * NoticeLift) * (1f - 0.7f * fright);
                if (head) stand += BrushbuddyPoseMath.HeadCounterPitch(neckStand);
                else neckStand += stand;
                float up = stand
                           + BrushbuddyMotion.CaterpillarPitch(humpPhase, i, humpAmp)
                           + BrushbuddyMotion.Breath(t, i) * idleWeight
                           + (neck ? headPitch - BrushbuddyMotion.StartleDuck * fright - (held ? HeldNeckBend : 0f) : 0f);
                if (air) up += 14f * Mathf.Sin(phase * 0.7f + i * 0.8f);   // se enrosca y estira en el aire
                // La cabeza cabecea primero y gira después: el «no» y el mirar alrededor van sobre su propio eje vertical (enderezada,
                // casi el del mundo), no sobre el del cuello inclinado. El resto de la columna, como siempre.
                Quaternion r = head
                    ? spineRest[i] * Quaternion.AngleAxis(UpSign * up, spineRight[i]) * Quaternion.AngleAxis(yaw, spineUp[i])
                    : spineRest[i] * Quaternion.AngleAxis(yaw, spineUp[i]) * Quaternion.AngleAxis(UpSign * up, spineRight[i]);
                if (i == spine.Length - 1 && tilt != 0f) r *= Quaternion.AngleAxis(tilt, spineForward[i]);   // ladea la cabeza
                spine[i].localRotation = r;
            }

            float legAmp = held ? HeldLegs : air ? 50f : walk * 35f;
            for (int i = 0; i < legs.Length; i++)
            {
                if (legs[i] == null) continue;
                float a = legAmp * Mathf.Sin(phase * 2f + LegPhase[i]);
                legs[i].localRotation = legRest[i] * Quaternion.AngleAxis(a, legRight[i]);
            }

            // Saltitos (alegría, festejo, respingo) y rebote de la sacudida: visuales (el cuerpo físico sigue en el piso, así no cuenta como volar).
            float hop = (celebrating ? BrushbuddyMotion.CelebrateHop(sinceHappy) : BrushbuddyMotion.Hop(sinceHappy))
                        + BrushbuddyMotion.StartleHop(sinceStartle) + BrushbuddyMotion.ShakeBob(t, wiggle);
            if (model == null) return;
            Vector3 pos = modelRest + Vector3.up * hop;
            Quaternion rot = modelRestRot;
            AnchorAtLegs(ref pos, ref rot, 1f - Mathf.SmoothStep(0f, 1f, hang));
            if (hang > 0f)
            {
                // Agarrado: cuelga de la cabeza, con la cola abajo, y se hamaca (BrushbuddyGrabMath). Entra y sale suave.
                BrushbuddyGrabMath.DanglePose(headOffset, HangAnchor, t, out Vector3 hangPos, out Quaternion hangRot);
                float w = Mathf.SmoothStep(0f, 1f, hang);
                pos = Vector3.Lerp(pos, hangPos, w);
                rot = Quaternion.Slerp(rot, hangRot * modelRestRot, w);
                // La cabeza queda en la mano aunque la cola se meza o el cuello se doble (antes el vaivén también giraba desde la cola).
                Vector3 headNow = model.InverseTransformPoint(spine[spine.Length - 1].position);
                pos -= rot * Vector3.Scale(model.localScale, headNow - headRestLocal) * w;
            }
            model.localPosition = pos;
            model.localRotation = rot;
            if (hang > 0f) FoldOnFloor(Mathf.SmoothStep(0f, 1f, hang));
        }

        /// <summary>
        /// Plantado en las patitas (brushbuddy22): corrige el modelo para que Spine_6 (sobre las patitas traseras) y el rumbo de Spine_5
        /// queden donde estarían en reposo, en el plano del piso. Así la cola se menea, serpentea y se sacude detrás, y lo de adelante
        /// (cuello, cabeza, el «no») no barre alrededor de la punta de la cola. No toca la altura ni el cabeceo (pararse, joroba, respirar).
        /// </summary>
        private void AnchorAtLegs(ref Vector3 pos, ref Quaternion rot, float weight)
        {
            if (weight <= 0f) return;
            Vector3 scale = model.localScale;
            Vector3 legNow = model.InverseTransformPoint(spine[LegBone].position);
            Vector3 axisNow = rot * Vector3.Scale(scale, model.InverseTransformDirection(spine[LegBone].position - spine[LegBone - 1].position));
            Vector3 axisRest = rot * Vector3.Scale(scale, legAxisRest);
            axisNow.y = 0f; axisRest.y = 0f;
            if (axisNow.sqrMagnitude < 1e-8f || axisRest.sqrMagnitude < 1e-8f) return;
            Quaternion fix = Quaternion.AngleAxis(-Vector3.SignedAngle(axisRest, axisNow, Vector3.up) * weight, Vector3.up);
            Vector3 move = rot * Vector3.Scale(scale, legAnchorRest) - fix * rot * Vector3.Scale(scale, legNow);
            move.y = 0f;
            pos += move * weight;
            rot = fix * rot;
        }

        /// <summary>
        /// Agarrado (brushbuddy22, Tamara: «cuelga lindo pero se entierra en el piso»): si el piso está más cerca que el largo del cuerpo,
        /// lo dobla donde llega (BrushbuddyPoseMath.FoldJoint) y lo que sigue queda acostado en el piso, hacia donde ya colgaba la cola.
        /// Gira la parte de la cola alrededor de esa articulación y deja todo lo de adelante (y la cabeza en la mano) como estaba.
        /// </summary>
        private void FoldOnFloor(float weight)
        {
            if (local == null || weight <= 0f || restSegment <= 0f) return;
            Transform head = spine[spine.Length - 1];
            if (!local.FloorBelow(head.position, out float floorY)) return;
            float segment = restSegment * Mathf.Sin(BrushbuddyGrabMath.HangPitch * Mathf.Deg2Rad);
            float k = BrushbuddyPoseMath.FoldJoint(head.position.y - floorY - BrushbuddyPoseMath.FloorClearance, segment, spine.Length - 1);
            if (k <= 0f) return;
            Vector3 flat = spine[0].position - head.position; flat.y = 0f;
            if (flat.sqrMagnitude < 1e-6f) { flat = -root.forward; flat.y = 0f; }
            if (flat.sqrMagnitude < 1e-6f) return;
            Quaternion lie = Quaternion.FromToRotation(Vector3.down, flat.normalized);
            int j = Mathf.FloorToInt(k);
            float f = k - j;
            BendTail(j + 1, lie, f * weight);          // primero la articulación de adelante
            BendTail(j, lie, (1f - f) * weight);
        }

        /// <summary>Gira todo lo que está detrás del hueso <paramref name="joint"/> (hacia la cola) alrededor de su pivote; lo de adelante no se mueve.</summary>
        private void BendTail(int joint, Quaternion lie, float amount)
        {
            if (joint < 1 || joint >= spine.Length || amount <= 0f) return;
            Quaternion d = Quaternion.Slerp(Quaternion.identity, lie, Mathf.Min(amount, 1f));
            Vector3 p = spine[joint].position;
            Quaternion keep = spine[joint].rotation;
            model.SetPositionAndRotation(p + d * (model.position - p), d * model.rotation);
            spine[joint].rotation = keep;
        }
    }
}
