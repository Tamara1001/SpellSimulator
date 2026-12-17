using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.Compiler;
using SpellSimulator.Core;
using SpellSimulator.Interfaces;
using SpellSimulator.Output;
using SpellSimulator.Reactions;
using UnityEngine;

namespace SpellSimulator.World.Companion
{
    /// <summary>
    /// Brushbuddy: mascota que sigue al jugador local, huye del fuego, sale volando con el viento y se sacude si
    /// lo mojan. Las decisiones están en <see cref="BrushbuddyBrain"/>; acá se juntan los sentidos (8 veces por
    /// segundo, sin allocations) y se mueve el cuerpo físico. La animación de huesos la hace <see cref="BrushbuddyRig"/>.
    /// Reacciones (2026-12-08): un hechizo que aparece cerca lo asusta y recula; un sello bien lanzado (SpellCaster.SpellCompiled)
    /// lo hace festejar; si el jugador se queda quieto, se acerca curioso (curvas en <see cref="BrushbuddyMotion"/>).
    /// Es local: en multijugador cada cliente tiene el suyo y lo manda (Net.NetPlayer) para que los demás vean una copia (<see cref="BrushbuddyPuppet"/>).
    /// Se agarra (brushbuddy-agarrar): como mide 1 m lo lleva el movedor de objetos (ObjectMover), en PC y en VR. Agarrado no decide nada,
    /// la cápsula queda acostada y el modelo cuelga de la cabeza (<see cref="BrushbuddyRig"/>). Al soltarlo cae dando vueltas (estado
    /// Airborne) y al tocar el piso se alegra o se asusta (<see cref="BrushbuddyGrabMath.LandingFor"/>). Solo lo agarra su dueño: la copia
    /// de red no tiene collider.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Brushbuddy : MonoBehaviour, IBuddyMotion, IInteractable
    {
        private const float SenseInterval = 0.125f;
        private const float Steering = 9f;           // m/s² para alcanzar la velocidad deseada (el viento llega a 45)
        private const float TurnSpeed = 300f;        // grados por segundo
        private const float GroundProbe = 0.1f;
        private const int MaxFires = 24;
        /// <summary>Contacto con piso (normal hacia arriba más que esto, ~60° de pendiente) que cuenta como «apoyado» durante este tiempo (s).</summary>
        private const float WalkableNormalY = 0.5f, GroundContactGrace = 0.12f;
        private float groundContactTime = -10f;

        public BuddyState State { get; private set; } = BuddyState.Idle;
        public float TimeInState { get; private set; }
        /// <summary>Rapidez horizontal actual (la usa el rig para la ondulación).</summary>
        public float GroundSpeed { get; private set; }
        /// <summary>Hacia dónde mira la cabeza cuando está quieto (mundo), o cero.</summary>
        public Vector3 LookTarget { get; private set; }
        /// <summary>El jugador local lo está mirando (último tick de sentidos); lo usa el rig para «te vio» y la alegría.</summary>
        public bool PlayerLooking { get; private set; }
        /// <summary>Lo último que percibió (para el harness y la depuración).</summary>
        public BuddySenses Senses => senses;
        /// <summary>Segundos que lleva quieto el jugador local (para la curiosidad).</summary>
        public float PlayerStillTime { get; private set; }
        /// <summary>Distancia horizontal (m) al jugador local (último tick de sentidos).</summary>
        public float DistanceToPlayer => senses.DistanceToPlayer;
        /// <summary>Festejos y sustos desde que nació (contadores que dan la vuelta; la red los manda para que la copia reaccione igual).</summary>
        public byte Celebrations { get; private set; }
        public byte Startles { get; private set; }

        private Rigidbody body;
        private BuddySenses senses;
        private float senseTimer;
        private float stuckTime;
        private Vector3 moveDir = Vector3.forward;
        private readonly Vector3[] fires = new Vector3[MaxFires];
        private readonly Vector3[] grassPos = new Vector3[16];
        private readonly byte[] grassGen = new byte[16];
        private int fireCount;
        private bool wetLatch;
        private BrushbuddyRig rig;
        private SpellCaster caster;
        private float casterRetry;
        private int nearSpells;
        private Vector3 lastPlayerPos;
        private bool hasLastPlayer;
        /// <summary>Capa «Ignore Raycast»: los rayos de piso y de escalón del jugador (PlayerMovement.groundLayer) no lo ven.</summary>
        private const int IgnoreRaycastLayer = 2;
        /// <summary>Cada cuánto vuelve a ignorar los colliders del jugador (aparecen nuevos: manos de VR, lo que lleva agarrado).</summary>
        private const float PlayerIgnoreRetry = 2f;
        private readonly System.Collections.Generic.List<Collider> playerColliders = new System.Collections.Generic.List<Collider>(16);
        private Collider ownCollider;
        private float playerIgnoreTimer;
        // --- sonidos (audio21, BrushbuddySounds)
        private float stepTravel, lastStep = -10f, nextSqueak, lastScared = -10f;
        // --- agua (audio21): al salir del agua se sacude
        private bool wasInWater;
        private float dryOffUntil = -10f;
        // --- agarrar (brushbuddy-agarrar)
        private const string GrabHandleName = "Brushbuddy_Agarre";
        private const float GrabHandleExtra = 0.03f;   // un poco más gordo que la cápsula: más fácil de apuntar
        private Holdable holdable;
        private bool held, fromHand, measureRelease;
        private float releaseSpeed, releaseIgnoreUntil;
        /// <summary>Lo tiene agarrado un jugador (lo lleva el movedor de objetos). Lo lee el rig para colgarlo de la cabeza.</summary>
        public bool IsHeld => held;
        private const float CasterRetry = 2f;

        private BrushbuddyRig Rig => rig != null ? rig : (rig = GetComponent<BrushbuddyRig>());

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.mass = 0.6f;
            body.linearDamping = 0.4f;
            body.angularDamping = 2f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.constraints = RigidbodyConstraints.FreezeRotation;
            senses.DistanceToPlayer = float.PositiveInfinity;
            senses.Grounded = true;
            // modelos17 (Tamara, build 15: «al bajar la escalera se buguea y frena al jugador»): no es un obstáculo ni un piso para el jugador.
            gameObject.layer = IgnoreRaycastLayer;
            ownCollider = GetComponent<Collider>();
            holdable = Holdable.GetOrAdd(gameObject);
            CreateGrabHandle();
        }

        private void OnEnable()
        {
            MagicWorld.WorldReset += OnWorldReset;
            casterRetry = 0f;
            if (holdable != null) holdable.HeldChanged += OnHeldChanged;
        }

        private void OnDisable()
        {
            MagicWorld.WorldReset -= OnWorldReset;
            if (holdable != null) holdable.HeldChanged -= OnHeldChanged;
            if (caster != null) caster.SpellCompiled -= OnSpellCompiled;
            caster = null;
        }

        /// <summary>Un sello bien lanzado cerca del jugador: festeja (si está tranquilo).</summary>
        private void OnSpellCompiled(SpellIR spell, DrawingCanvas canvas)
        {
            if (BrushbuddyMotion.ShouldCheer(spell.valid, spell.active, senses.DistanceToPlayer, State) && Rig != null) { Rig.Celebrate(); Celebrations++; }
        }

        /// <summary>Se asusta con un hechizo en <paramref name="from"/>: respingo (rig) y reculón, si está en el piso.</summary>
        public void StartleAt(Vector3 from)
        {
            if (Rig != null) Rig.Startle();
            Startles++;
            ScaredSound();
            if (State == BuddyState.Airborne || !senses.Grounded) return;
            Vector3 away = body.position - from; away.y = 0f;
            float d = away.magnitude;
            away = d > 1e-3f ? away / d : -transform.forward;
            body.AddForce(away * BrushbuddyMotion.StartleKickSpeed(d), ForceMode.VelocityChange);
        }

        private void OnWorldReset() => TeleportBehindPlayer();

        private void Update()
        {
            float dt = Time.deltaTime;
            TimeInState += dt;
            senseTimer -= dt;
            if (senseTimer > 0f) return;
            senseTimer = SenseInterval;
            if (caster == null && (casterRetry -= SenseInterval) <= 0f)
            {
                // Una vez (o cada 2 s hasta que aparezca): el lanzador del jugador local.
                casterRetry = CasterRetry;
                caster = FindFirstObjectByType<SpellCaster>();
                if (caster != null) caster.SpellCompiled += OnSpellCompiled;
            }
            Sense();
            if (held) { senses.GotWet = false; PlayerLooking = false; return; }   // en la mano no decide nada ni reaparece

            BuddyState next = BrushbuddyBrain.Next(State, TimeInState, senses);
            senses.GotWet = false;
            if (next != State) Enter(next);

            IPlayerContext player = PlayerRegistry.Local;
            if (player != null && player.Root != null)
            {
                bool looking = PlayerLooksAt(player);
                PlayerLooking = looking;
                float height = body.position.y - PlayerFeet(player).y;
                if (BrushbuddyBrain.ShouldTeleport(senses.DistanceToPlayer, height, stuckTime, senses.AirTime, State == BuddyState.Airborne, looking))
                {
                    Debug.Log($"[Brushbuddy] reaparece junto al jugador (a {senses.DistanceToPlayer:F1} m, altura {height:F1} m, " +
                              $"trabado {stuckTime:F1} s, en el aire {senses.AirTime:F1} s, {State})");
                    TeleportBehindPlayer();
                }
            }
            else PlayerLooking = false;
        }

        private void Enter(BuddyState next)
        {
            if (next == BuddyState.Airborne)
            {
                body.constraints = RigidbodyConstraints.None;   // que dé vueltas
            }
            else if (State == BuddyState.Airborne)
            {
                // Se recompone: derecho, mirando hacia donde iba.
                Vector3 f = transform.forward; f.y = 0f;
                if (f.sqrMagnitude < 1e-4f) f = Vector3.forward;
                body.angularVelocity = Vector3.zero;
                body.MoveRotation(Quaternion.LookRotation(f.normalized, Vector3.up));
                body.constraints = RigidbodyConstraints.FreezeRotation;
            }
            if (next == BuddyState.Flee || next == BuddyState.Airborne)
                Debug.Log($"[Brushbuddy] {State} -> {next}");
            if (fromHand && State == BuddyState.Airborne && next != BuddyState.Airborne) Land();
            // audio21: huye del fuego -> susto; arranca a seguirte -> a veces chilla.
            if (next == BuddyState.Flee && State != BuddyState.Flee) ScaredSound();
            else if (next == BuddyState.Shake && State != BuddyState.Shake) { BuddySound("buddy_shake"); dryOffUntil = -10f; }   // lo mojaron: se sacude
            else if (next == BuddyState.Follow && State != BuddyState.Follow)
            {
                if (Random.value < BrushbuddySounds.SqueakOnFollowChance && Time.time >= nextSqueak) BuddySound("buddy_squeak");
                nextSqueak = Time.time + Random.Range(BrushbuddySounds.SqueakMin, BrushbuddySounds.SqueakMax);
            }
            State = next;
            TimeInState = 0f;
            stuckTime = 0f;
        }

        private void Sense()
        {
            Vector3 pos = body.position;
            IPlayerContext player = PlayerRegistry.Local;
            if (player != null && player.Root != null)
            {
                Vector3 d = player.Root.position - pos; d.y = 0f;
                senses.DistanceToPlayer = d.magnitude;
                Vector3 moved = player.Root.position - lastPlayerPos; moved.y = 0f;
                float playerSpeed = hasLastPlayer ? moved.magnitude / SenseInterval : 0f;
                PlayerStillTime = BrushbuddyMotion.PlayerStill(PlayerStillTime, playerSpeed, SenseInterval);
                lastPlayerPos = player.Root.position;
                hasLastPlayer = true;
                // Recién soltado, en cada tick: el movedor (ObjectMover) y la gracia de HeldBodySafety le devuelven el choque con el jugador.
                if ((playerIgnoreTimer -= SenseInterval) <= 0f || Time.time < releaseIgnoreUntil) { playerIgnoreTimer = PlayerIgnoreRetry; IgnorePlayer(player.Root); }
                LookTarget = player.Head != null ? player.Head.position : player.Root.position;
            }
            else
            {
                senses.DistanceToPlayer = float.PositiveInfinity;
                LookTarget = Vector3.zero;
                PlayerStillTime = 0f;
                hasLastPlayer = false;
            }

            // --- fuego: pasto ardiendo, objetos que arden y hechizos de fuego activos
            fireCount = 0;
            float range = BrushbuddyBrain.CalmRadius;
            float nearest = float.PositiveInfinity;
            GrassFire grass = GrassFire.Current;
            if (grass != null)
            {
                int n = grass.SampleBurning(pos, range, grassPos, grassGen);
                for (int i = 0; i < n; i++) AddFire(grassPos[i], pos, ref nearest);
            }
            var reactives = ElementReactive.All;
            for (int i = 0; i < reactives.Count && fireCount < MaxFires; i++)
            {
                ElementReactive r = reactives[i];
                if (r == null || !r.isActiveAndEnabled || !r.State.Burning) continue;
                Vector3 c = r.WorldBounds.center;
                if (FlatSq(c - pos) < range * range) AddFire(c, pos, ref nearest);
            }
            bool wet = false;
            int near = 0;
            Vector3 nearestSpell = pos;
            float nearestSpellSq = float.PositiveInfinity;
            var fields = MagicField.Active;
            for (int i = 0; i < fields.Count; i++)
            {
                MagicField f = fields[i];
                if (f == null) continue;
                Vector3 o = f.Frame.Origin;
                float reach = f.ReachRadius;
                float flatSq = FlatSq(o - pos);
                if (flatSq < BrushbuddyMotion.StartleRange * BrushbuddyMotion.StartleRange)
                {
                    near++;
                    if (flatSq < nearestSpellSq) { nearestSpellSq = flatSq; nearestSpell = o; }
                }
                if (f.Element == Compiler.ElementType.Fire && FlatSq(o - pos) < (range + reach) * (range + reach))
                    AddFire(o, pos, ref nearest);
                else if (f.Element == Compiler.ElementType.Water && (o - pos).sqrMagnitude < (reach + 0.5f) * (reach + 0.5f))
                    wet = true;
            }
            // Susto: apareció un hechizo cerca (de cualquiera) desde el tick anterior.
            if (BrushbuddyMotion.ShouldStartle(near, nearSpells, State)) StartleAt(nearestSpell);
            nearSpells = near;
            senses.FireNear = fireCount > 0;
            senses.FireDistance = nearest;
            // Se moja una vez por hechizo: hasta que el agua se va no vuelve a contar.
            senses.GotWet = wet && !wetLatch;
            wetLatch = wet;

            // --- piso y aire
            senses.Grounded = IsGrounded(pos);
            senses.Speed = body.linearVelocity.magnitude;

            // audio21: al salir del lago o del rio tambien se moja (antes solo con hechizos de agua): se sacude apenas pisa tierra.
            bool inWater = InWater(pos);
            if (wasInWater && !inWater) dryOffUntil = Time.time + BrushbuddyBrain.DryOffWindow;
            wasInWater = inWater;
            if (!inWater && Time.time < dryOffUntil && senses.Grounded && State != BuddyState.Airborne && State != BuddyState.Shake)
                senses.GotWet = true;
        }

        /// <summary>Esta dentro de un volumen de agua (lago, rio). Sin allocations.</summary>
        private static bool InWater(Vector3 pos)
        {
            var all = Reactions.WaterVolume.All;
            for (int i = 0; i < all.Count; i++)
                if (all[i] != null && all[i].Contains(pos)) return true;
            return false;
        }

        private void AddFire(Vector3 p, Vector3 self, ref float nearest)
        {
            if (fireCount >= MaxFires) return;
            fires[fireCount++] = p;
            float d = Mathf.Sqrt(FlatSq(p - self));
            if (d < nearest) nearest = d;
        }

        /// <summary>
        /// buddy-escalera (Tamara: «no puede bajar escaleras»): la cápsula es horizontal (1 m) y no rota, así que en una rampa o escalera
        /// apoya solo la punta de atrás y el vientre queda a más de <see cref="GroundProbe"/> del piso: el rayo decía «en el aire», se quedaba
        /// sin impulso y alternaba con Airborne. Ahora también cuenta el contacto físico con una superficie caminable (<see cref="OnCollisionStay"/>).
        /// </summary>
        private bool IsGrounded(Vector3 pos) =>
            Time.time - groundContactTime < GroundContactGrace
            || Physics.Raycast(pos + Vector3.up * 0.05f, Vector3.down, GroundProbe, ~0, QueryTriggerInteraction.Ignore);

        private void OnCollisionStay(Collision collision)
        {
            for (int i = 0; i < collision.contactCount; i++)
                if (collision.GetContact(i).normal.y > WalkableNormalY) { groundContactTime = Time.time; return; }
        }

        private void OnCollisionEnter(Collision collision) => OnCollisionStay(collision);

        private static float FlatSq(Vector3 v) => v.x * v.x + v.z * v.z;

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (held) { HoldStep(dt); return; }
            if (measureRelease)
            {
                // LaunchBody le pone la velocidad de la mano DESPUÉS de soltarlo (ObjectMover.End): se mide en el primer paso libre.
                measureRelease = false;
                releaseSpeed = body.linearVelocity.magnitude;
            }
            bool grounded = IsGrounded(body.position);
            senses.AirTime = grounded ? 0f : senses.AirTime + dt;
            if (!grounded && State != BuddyState.Airborne && senses.AirTime >= BrushbuddyBrain.AirborneAfter)
                Enter(BuddyState.Airborne);   // reacción inmediata al viento, sin esperar el próximo tick
            if (State == BuddyState.Airborne) { GroundSpeed = 0f; return; }

            Vector3 v = body.linearVelocity;
            Vector3 flat = new Vector3(v.x, 0f, v.z);
            GroundSpeed = flat.magnitude;
            if (grounded) CrawlSounds(dt);

            float speed = BrushbuddyBrain.SpeedFor(State, senses.DistanceToPlayer);
            if (State == BuddyState.Idle) speed = BrushbuddyMotion.CuriousWalk(PlayerStillTime, senses.DistanceToPlayer);   // se acerca curioso
            Vector3 wanted = Vector3.zero;
            if (speed > 0f)
            {
                if (State == BuddyState.Flee)
                    moveDir = BrushbuddyBrain.FleeDirection(body.position, fires, fireCount, transform.forward);
                else
                {
                    IPlayerContext player = PlayerRegistry.Local;
                    if (player != null && player.Root != null)
                    {
                        Vector3 to = player.Root.position - body.position; to.y = 0f;
                        if (to.sqrMagnitude > 1e-4f) moveDir = to.normalized;
                    }
                }
                wanted = moveDir * speed;
                stuckTime = State != BuddyState.Idle && GroundSpeed < 0.15f ? stuckTime + dt : 0f;   // la marcha curiosa no lo hace reaparecer
            }
            if (!grounded) wanted = flat;   // en un saltito no se impulsa en el aire

            Vector3 accel = Vector3.ClampMagnitude((wanted - flat) * Steering, Steering * 3f);
            body.AddForce(accel, ForceMode.Acceleration);

            Vector3 face = speed > 0f ? moveDir : (LookTarget != Vector3.zero ? LookTarget - body.position : transform.forward);
            face.y = 0f;
            if (face.sqrMagnitude > 1e-4f)
            {
                Quaternion target = Quaternion.LookRotation(face.normalized, Vector3.up);
                body.MoveRotation(Quaternion.RotateTowards(body.rotation, target, TurnSpeed * dt * (speed > 0f ? 1f : 0.35f)));
            }
        }

        private bool PlayerLooksAt(IPlayerContext player)
        {
            Transform head = player.Head != null ? player.Head : player.Root;
            Vector3 to = body.position - head.position;
            if (to.sqrMagnitude < 1e-4f) return true;
            return Vector3.Dot(head.forward, to.normalized) > 0.45f;
        }

        /// <summary>
        /// Lo pone junto al jugador local, en el piso: detrás si se puede (fuera de su vista); si ahí hay una pared en el medio o no
        /// hay piso a la altura de sus pies (de espaldas al muro de la torre, al borde de la rampa), prueba a los lados y más cerca.
        /// </summary>
        public void TeleportBehindPlayer()
        {
            IPlayerContext player = PlayerRegistry.Local;
            if (player == null || player.Root == null) return;
            Transform head = player.Head != null ? player.Head : player.Root;
            Vector3 feet = PlayerFeet(player);
            Vector3 p = feet;
            for (int i = 0; i < BrushbuddyBrain.RespawnOffsets.Length; i++)
            {
                if (TryRespawnPoint(feet, BrushbuddyBrain.RespawnCandidate(feet, head.forward, i), out Vector3 ground))
                {
                    p = ground;
                    break;
                }
            }
            body.position = p + Vector3.up * 0.02f;
            transform.position = body.position;
            Rendering.MotionVectorReset.Reset(gameObject); // spacewarp: saltó, sin estela en el cuadro inventado
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            Vector3 f = player.Root.position - p; f.y = 0f;
            if (f.sqrMagnitude > 1e-4f) body.rotation = Quaternion.LookRotation(f.normalized, Vector3.up);
            body.constraints = RigidbodyConstraints.FreezeRotation;
            fromHand = false;
            State = BuddyState.Idle;
            TimeInState = 0f;
            stuckTime = 0f;
            senses.AirTime = 0f;
        }

        private const float RespawnClimb = 0.6f, RespawnDrop = 1.2f, SightHeight = 0.3f;

        /// <summary>Piso en <paramref name="candidate"/> a la altura de los pies (±) y sin pared entre el jugador y ese punto.</summary>
        private bool TryRespawnPoint(Vector3 feet, Vector3 candidate, out Vector3 ground)
        {
            ground = candidate;
            Vector3 from = candidate + Vector3.up * RespawnClimb;
            if (!Physics.Raycast(from, Vector3.down, out RaycastHit hit, RespawnClimb + RespawnDrop, ~0, QueryTriggerInteraction.Ignore))
                return false;
            if (hit.rigidbody == body) return false;
            ground = hit.point;
            Vector3 eye = feet + Vector3.up * SightHeight, target = ground + Vector3.up * SightHeight;
            return !Physics.Linecast(eye, target, out RaycastHit wall, ~0, QueryTriggerInteraction.Ignore) || wall.rigidbody == body
                   || IsPlayer(wall.collider);
        }

        /// <summary>
        /// Pies del jugador: el piso debajo de su raíz (la raíz es el centro de la cápsula, ~1 m más arriba; el smoke de la tanda 1
        /// midió −0,98 m). El rayo arranca adentro de su cápsula, así que no la toca. Sin piso cerca: la raíz menos 1 m.
        /// </summary>
        private static Vector3 PlayerFeet(IPlayerContext player)
        {
            Vector3 r = player.Root.position;
            if (Physics.Raycast(r, Vector3.down, out RaycastHit hit, PlayerFeetProbe, ~0, QueryTriggerInteraction.Ignore) && !IsPlayer(hit.collider))
                return new Vector3(r.x, hit.point.y, r.z);
            return r + Vector3.down;
        }

        private const float PlayerFeetProbe = 2.5f;

        /// <summary>
        /// Piso debajo de <paramref name="from"/> (brushbuddy22: agarrado, para que el cuerpo colgando se apoye en vez de atravesarlo). No
        /// ve su propia cápsula (Ignore Raycast) ni los triggers; si lo primero que encuentra es el jugador, no cuenta.
        /// </summary>
        public bool FloorBelow(Vector3 from, out float floorY)
        {
            floorY = 0f;
            if (!Physics.Raycast(from + Vector3.up * 0.05f, Vector3.down, out RaycastHit hit, HeldFloorProbe, ~(1 << IgnoreRaycastLayer), QueryTriggerInteraction.Ignore))
                return false;
            if (hit.rigidbody == body || IsPlayer(hit.collider)) return false;
            floorY = hit.point.y;
            return true;
        }

        private const float HeldFloorProbe = 3f;

        // ---------------------------------------------------------------- agarrar (brushbuddy-agarrar)

        public HandType PreferredHand => HandType.Both;
        public string GetInteractionPrompt() => "Agarrar a Brushbuddy";
        /// <summary>No hace nada: lo lleva el movedor de objetos y el cambio se ve en <see cref="Holdable.HeldChanged"/> (OnHeldChanged).</summary>
        public void OnInteract(Transform holdPoint) { }
        public void OnDrop() { }

        /// <summary>
        /// El rayo de agarrar (PlayerInteractor.interactLayer) no ve la capa Ignore Raycast (modelos17): lo que se apunta es un trigger hijo
        /// en la capa Default, del tamaño de la cápsula. Al ser trigger no choca con nada, y los rayos de piso y escalón del jugador
        /// (QueryTriggerInteraction.Ignore) tampoco lo ven. El agarre de cerca (VrNearGrab) encuentra igual la cápsula.
        /// </summary>
        private void CreateGrabHandle()
        {
            if (!(ownCollider is CapsuleCollider capsule) || transform.Find(GrabHandleName) != null) return;
            var go = new GameObject(GrabHandleName) { layer = 0 };
            go.transform.SetParent(transform, false);
            var handle = go.AddComponent<CapsuleCollider>();
            handle.direction = capsule.direction;
            handle.radius = capsule.radius + GrabHandleExtra;
            handle.height = capsule.height + GrabHandleExtra * 2f;
            handle.center = capsule.center;
            handle.isTrigger = true;
        }

        /// <summary>Lo agarraron o lo soltaron (Holdable, lo marca el movedor de objetos).</summary>
        private void OnHeldChanged(int owner)
        {
            bool now = owner != Holdable.NoOwner;
            if (now == held) return;
            held = now;
            if (held)
            {
                if (BrushbuddySounds.PickupSpeaks(Random.value)) BuddySound("buddy_pickup");   // audio21: chillido o gorjeo, o nada
                fromHand = true;
                measureRelease = false;
                Enter(BuddyState.Airborne);   // la copia de red patalea; en la mano no decide nada (Update)
                // La cápsula queda acostada y el modelo cuelga (BrushbuddyRig). brushbuddy26 (Tamara: «al agarrarlo no se puede rotar»): antes
                // se congelaba toda la rotación y se lo giraba solo hacia el jugador; ahora gira sobre la vertical y lo gira quien lo sostiene
                // como a los demás objetos (ObjectMover / Player.HeldYawMath: arranca mirándolo).
                body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
                return;
            }
            body.constraints = RigidbodyConstraints.None;   // cae dando vueltas, como con el viento; al aterrizar se endereza (Enter)
            measureRelease = true;
            releaseSpeed = 0f;
            releaseIgnoreUntil = Time.time + BrushbuddyGrabMath.ReleaseIgnoreWindow;
            IPlayerContext player = PlayerRegistry.Local;
            if (player != null && player.Root != null) IgnorePlayer(player.Root);   // ObjectMover acaba de devolverle el choque
        }

        /// <summary>
        /// Agarrado: el movedor lo lleva y lo gira (brushbuddy26: sobre la vertical, con los controles de rotar; arranca mirando a quien
        /// lo sostiene). Acá no decide nada.
        /// </summary>
        private void HoldStep(float dt)
        {
            GroundSpeed = 0f;
            senses.AirTime = 0f;
        }

        /// <summary>Tocó el piso después de que lo soltaron: dejado con cuidado se alegra (dos saltitos); tirado se asusta.</summary>
        private void Land()
        {
            fromHand = false;
            if (Rig == null) return;
            if (BrushbuddyGrabMath.LandingFor(releaseSpeed) == BuddyLanding.Startled) { Rig.Startle(); Startles++; ScaredSound(); }
            else { Rig.Celebrate(); Celebrations++; BuddySound("buddy_happy"); }
        }

        private void BuddySound(string cue)
        {
            Audio.AudioDirector director = Audio.AudioDirector.Instance;
            if (director != null) director.Play(cue, transform.position);
        }

        /// <summary>audio21: susto (sobresalto o fuego cerca); dos seguidos suenan una vez.</summary>
        private void ScaredSound()
        {
            if (Time.time - lastScared < BrushbuddySounds.ScaredCooldown) return;
            lastScared = Time.time;
            BuddySound("buddy_startle");
        }

        /// <summary>audio21: pasitos al gatear y, mientras te sigue, un chillido cada tanto. Sin allocations (FixedUpdate).</summary>
        private void CrawlSounds(float dt)
        {
            if (BrushbuddySounds.Step(ref stepTravel, GroundSpeed, dt, Time.time, ref lastStep)) BuddySound("buddy_step");
            if (State != BuddyState.Follow || Time.time < nextSqueak) return;
            nextSqueak = Time.time + Random.Range(BrushbuddySounds.SqueakMin, BrushbuddySounds.SqueakMax);
            BuddySound("buddy_squeak");
        }

        /// <summary>El jugador lo atraviesa (y él al jugador): ignora la colisión con todos los colliders del jugador local.</summary>
        private void IgnorePlayer(Transform playerRoot)
        {
            if (ownCollider == null) return;
            playerRoot.GetComponentsInChildren(true, playerColliders);
            for (int i = 0; i < playerColliders.Count; i++)
                if (playerColliders[i] != null && playerColliders[i] != ownCollider) Physics.IgnoreCollision(ownCollider, playerColliders[i], true);
        }

        private static bool IsPlayer(Collider c)
        {
            IPlayerContext player = PlayerRegistry.Local;
            return player != null && player.Root != null && c != null && c.transform.IsChildOf(player.Root);
        }
    }
}
