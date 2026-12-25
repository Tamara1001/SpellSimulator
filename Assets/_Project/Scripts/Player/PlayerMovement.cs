using UnityEngine;

namespace SpellSimulator.Player
{
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(PlayerInputReader))]
    public class PlayerMovement : MonoBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField] private float moveForce = 50f;
        [SerializeField, Tooltip("Velocidad al caminar (m/s).")] private float walkSpeed = 4.2f;
        [SerializeField, Tooltip("Velocidad al correr (Shift).")] private float runSpeed = 7.4f;
        [SerializeField, Tooltip("Velocidad agachado.")] private float crouchSpeed = 2f;
        [SerializeField, Range(0f, 1f)] private float friction = 0.175f;
        /// <summary>KI-192 (Tamara, 2026-12-07): altura del salto (m), +20 % sobre los ~0,83 m de antes. Const y no campo serializado: el prefab guardaba el impulso viejo (5).</summary>
        public const float JumpHeight = 1.0f;
        
        [Header("Physics Settings")]
        [SerializeField] private float customGravity = -15f;
        [SerializeField] private LayerMask groundLayer = Physics.DefaultRaycastLayers;
        [SerializeField, Tooltip("Altura total del jugador para calcular cuando toca el suelo")] 
        private float playerHeight = 2f;

        [Header("Escalones y pendientes")]
        [SerializeField, Tooltip("Altura maxima (m) que se sube sola al caminar contra un borde (umbral, escalon, roca chica).")]
        private float maxStepHeight = 0.35f;
        [SerializeField, Tooltip("Radio del cuerpo para detectar escalones (m).")]
        private float bodyRadius = 0.3f;

        [Header("Agacharse")]
        [SerializeField, Tooltip("Altura del cuerpo agachado (m).")] private float crouchHeight = 1.1f;
        [SerializeField, Tooltip("Cuanto baja la camara agachado (m).")] private float crouchCameraDrop = 0.5f;
        [SerializeField, Tooltip("Rapidez de la transicion (1/s).")] private float crouchBlend = 12f;

        private Rigidbody rb;
        private PlayerInputReader inputReader;
        private CapsuleCollider body;
        private Transform cameraRoot;
        private float standHeight, standCameraY;
        private float stanceT; // 0 = de pie, 1 = agachado (terraza18: ya no hay tumbado)
        private bool crouching;
        // terraza18: C (o el clic del stick derecho del mando) alterna agacharse; queda agachado hasta otro toque o Espacio.
        private bool crouchLatched;
        // terraza18: quiso pararse y no hay lugar arriba (el aviso sale una vez por intento).
        private bool standBlocked;

        // VR: movimiento mas suave para no marear (aceleracion y frenada graduales y sprint moderado).
        private const float VrWalkSpeed = 2.6f;
        private const float VrSprintSpeed = 3.9f;
        private const float VrCrouchSpeed = 1.2f;
        private const float VrMoveForce = 14f;
        private const float VrFriction = 0.45f;
        private bool vrTuned;
        // sprint18: correr queda prendido hasta quedarse quieto (SprintLatch).
        private readonly SprintLatch sprint = new SprintLatch();

        /// <summary>Corriendo (sprint18: sigue hasta que el jugador se queda quieto).</summary>
        public bool IsSprinting => sprint.On;

        private bool isGrounded;
        /// <summary>Agachado o tumbado (lo lee el tutorial de la terraza).</summary>
        public bool IsLow => stanceT > 0.5f;
        /// <summary>Distancia (m) del centro del cuerpo a los pies de pie (la altura fija del cuerpo es standHeight).</summary>
        public float FeetOffset => standHeight > 0f ? standHeight * 0.5f : playerHeight * 0.5f;
        /// <summary>True mientras el cuerpo esta en espera (menu de VR antes de jugar): sin gravedad ni movimiento.</summary>
        public bool IsHeld { get; private set; }

        /// <summary>
        /// Deja al cuerpo quieto (cinematico, sin gravedad) o lo libera. El menu de VR lo usa para que el jugador espere
        /// en un lugar seguro antes de empezar; <see cref="PlayerSpawn"/> lo libera al ubicarlo.
        /// </summary>
        public void Hold(bool value)
        {
            if (rb == null) rb = GetComponent<Rigidbody>();
            if (IsHeld == value) return;
            IsHeld = value;
            if (value) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
            rb.isKinematic = value;
        }
        /// <summary>Con los pies en el piso (lo lee el tutorial de la terraza).</summary>
        public bool IsGrounded => isGrounded;
        /// <summary>Dirección planar de movimiento solicitada, con la intensidad del stick en VR.</summary>
        public Vector3 MoveIntent { get; private set; }
        private Vector3 groundNormal = Vector3.up;
        // escalera17: ultima normal de suelo caminable (para sostenerse en la rampa si el suelo se pierde un instante).
        private Vector3 lastGroundNormal = Vector3.up;
        private bool hasInput;
        private bool readyToJump = true;
        // manos13: suelo con margen y salto con margen (MovementMath).
        private readonly RaycastHit[] groundHits = new RaycastHit[8];
        private float lastGroundedAt = -10f, jumpPressedAt = -10f, jumpedAt = -10f;

        private void Awake()
        {
            // Contexto de jugador para PlayerRegistry (F0 de MULTIPLAYER_PLAN).
            if (!TryGetComponent<LocalPlayerContext>(out _)) gameObject.AddComponent<LocalPlayerContext>();
            rb = GetComponent<Rigidbody>();
            inputReader = GetComponent<PlayerInputReader>();

            // Configuracion vital del Rigidbody para FPS
            rb.freezeRotation = true; // Evita que caigamos como un bolo
            rb.useGravity = false;    // Usaremos gravedad matematica personalizada
            rb.mass = 1f;            
            rb.linearDamping = 0f;

            // El cuerpo real es la capsula activa (la del objeto raiz puede estar apagada).
            foreach (var capsule in GetComponentsInChildren<CapsuleCollider>())
                if (capsule.enabled && !capsule.isTrigger) { body = capsule; break; }
            if (body != null) standHeight = body.height;
            // opt-faseB-fisica2: el cuerpo va a la capa «Player» (atraviesa los escombros, ver DebrisLayer). groundLayer ya la incluye.
            PlayerLayer.Apply(gameObject);
            var cam = Camera.main;
            if (cam != null && !PlatformDetector.IsVR && cam.transform.parent != null)
            {
                cameraRoot = cam.transform.parent;
                standCameraY = cameraRoot.localPosition.y;
            }
        }

        private void Update()
        {
            // VR: el cuerpo se mueve en FixedUpdate; sin interpolacion la cabeza se ve a saltos (50 Hz contra 72-90 Hz del visor) y marea.
            if (!vrTuned && PlatformDetector.IsVR)
            {
                vrTuned = true;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                // Altura: el origen del visor va a los pies del cuerpo; la altura de ojos la fija LateUpdate (VrHeadHeight).
                var xrOrigin = GetComponentInChildren<Unity.XR.CoreUtils.XROrigin>(true);
                if (xrOrigin != null)
                {
                    xrOrigin.RequestedTrackingOriginMode = Unity.XR.CoreUtils.XROrigin.TrackingOriginMode.Floor;
                    // Solo la altura: el corrimiento horizontal lo maneja PlayerSpawn para centrar la cabeza sobre el cuerpo (KI-168).
                    Vector3 originAt = xrOrigin.transform.localPosition;
                    xrOrigin.transform.localPosition = new Vector3(originAt.x, -standHeight * 0.5f, originAt.z);
                    Transform offset = xrOrigin.CameraFloorOffsetObject != null ? xrOrigin.CameraFloorOffsetObject.transform : null;
                    if (offset != null)
                    {
                        offset.localPosition = Vector3.zero;
                        cameraRoot = offset;
                        standCameraY = 0f;
                    }
                    vrOrigin = xrOrigin;
                }
                // Sin friccion contra paredes y esquinas: se desliza en vez de quedar pegado (el frenado ya es propio).
                if (body != null)
                    body.sharedMaterial = new PhysicsMaterial("VrBody") { dynamicFriction = 0f, staticFriction = 0f, frictionCombine = PhysicsMaterialCombine.Minimum };
            }
            CheckGrounded();
            HandleStance();
            HandleJump();
            UpdateSprint();
        }

        /// <summary>
        /// sprint18: Shift o el clic del stick izquierdo (VR) prenden correr y queda prendido hasta que el cuerpo se queda quieto
        /// (antes lo apagaba centrar el stick o soltar Shift). Otro clic del stick en VR lo apaga. Con manos rastreadas sigue como
        /// antes: corre mientras el pellizco de caminar está lejos.
        /// </summary>
        private void UpdateSprint()
        {
            if (inputReader.SprintCancelled) sprint.Stop();
            bool held = inputReader.IsRunning;
            if (PlatformDetector.HandsActive || IsHeld)
            {
                sprint.Stop();
                return;
            }
            Vector3 v = rb.linearVelocity;
            float planar = Mathf.Sqrt(v.x * v.x + v.z * v.z);
            bool moving = inputReader.MoveValue.sqrMagnitude >= 0.01f;
            bool wasOn = sprint.On;
            if (!sprint.Step(held, planar, moving, Time.deltaTime) && wasOn) inputReader.StopSprint(); // quieto: tambien el pestillo de VR
        }

        // ---- VR: altura de cabeza fija (VrHeadHeight)
        private Unity.XR.CoreUtils.XROrigin vrOrigin;
        private Transform vrHead;
        private float vrHeadBaseline = float.NaN;
        private float vrPlayingSince = -1f;
        private float vrSmoothBodyY = float.NaN;
        private bool crouchToggled;

        /// <summary>Agachado (estado del personaje, no del cuerpo real en VR).</summary>
        public bool IsCrouched => crouching;

        /// <summary>
        /// Alterna agacharse como estado del personaje (VR: baja la altura fija de ojos). Lo puede llamar un boton o una UI;
        /// se suma a la accion de agacharse de <see cref="PlayerInputReader"/>. Levantarse solo ocurre si hay lugar arriba.
        /// </summary>
        public void ToggleCrouch() => crouchToggled = !crouchToggled;

        /// <summary>Fija el estado de agacharse pedido desde codigo (ver <see cref="ToggleCrouch"/>).</summary>
        public void SetCrouch(bool value) => crouchToggled = value;

        /// <summary>
        /// VR: despues de que el visor movio la camara, el pivote se acomoda con una referencia tomada UNA vez al empezar a jugar
        /// (KI-171): en ese momento los ojos quedan a la altura del personaje, sentado o parado, y despues el movimiento vertical
        /// real pasa entero (agacharse de verdad funciona). Agacharse con el boton baja la altura fija. Mantener el clic del
        /// stick izq. 2,5 s vuelve a fijar la referencia.
        /// </summary>
        private void LateUpdate()
        {
            if (!vrTuned || vrOrigin == null || cameraRoot == null) return;
            if (vrHead == null) { var cam = Camera.main; if (cam == null) return; vrHead = cam.transform; }
            float headY = vrHead.localPosition.y; // relativo al pivote (CameraFloorOffset)
            if (inputReader.VrRecalibrate)
            {
                vrHeadBaseline = float.NaN;
                Hud.Notify("vrcal", "Altura re-centrada", 2f);
            }
            // KI-171: la referencia se toma una vez al empezar a jugar (al salir de la espera del menu) y no se corrige mas.
            // En espera (menu de VR) no hay referencia: los ojos siguen a la altura de personaje con la cabeza actual.
            if (IsHeld) { vrHeadBaseline = float.NaN; vrPlayingSince = -1f; }
            else if (float.IsNaN(vrHeadBaseline))
            {
                if (vrPlayingSince < 0f) vrPlayingSince = Time.unscaledTime;
                vrHeadBaseline = VrHeadHeight.Fix(vrHeadBaseline, headY, Time.unscaledTime - vrPlayingSince);
                if (!float.IsNaN(vrHeadBaseline))
                    Debug.Log($"[PlayerMovement] VR: altura de cabeza fijada (visor a {headY:F2} m sobre el piso real)", this);
            }
            // KI-188: la vista sigue la altura del cuerpo suavizada (escalones y bordes del terreno sin saltos de un cuadro).
            float bodyY = transform.position.y;
            vrSmoothBodyY = IsHeld ? bodyY : VrHeadHeight.SmoothBodyY(vrSmoothBodyY, bodyY, Time.deltaTime);
            var p = cameraRoot.localPosition;
            p.y = VrHeadHeight.RigOffset(headY, vrHeadBaseline, VrHeadHeight.EyeTarget(stanceT)) + (vrSmoothBodyY - bodyY);
            cameraRoot.localPosition = p;
        }

        /// <summary>
        /// Postura: de pie (0) o agachado (1) con un unico valor continuo stanceT. terraza18 (Tamara, 2026-12-08): se saco tumbarse
        /// (mantener C te acostaba y costaba levantarse); C alterna agacharse (<see cref="CrouchRules"/>), Ctrl sigue siendo mantener.
        /// Pararse solo pasa si hay lugar arriba: si no, sigue agachado, avisa una vez y se para solo al salir de abajo del techo.
        /// </summary>
        private void HandleStance()
        {
            if (body == null) return;
            // VR: agacharse baja la altura de la capsula y el pivote de la camara (la altura real de la cabeza la pone el visor encima).
            if (PlatformDetector.IsVR && cameraRoot == null)
            {
                var vrCam = Camera.main;
                if (vrCam != null && vrCam.transform.parent != null)
                {
                    cameraRoot = vrCam.transform.parent;
                    standCameraY = cameraRoot.localPosition.y;
                }
            }

            crouchLatched = CrouchRules.Toggle(crouchLatched, inputReader.IsTogglingCrouch);
            // VR: agacharse es un estado del personaje (boton/toggle del lector); el cuerpo real ya no cuenta (altura fija).
            bool wantLow = crouchLatched || inputReader.IsCrouching || crouchToggled;
            // El SphereCast solo corre cuando esta agachado y quiere pararse.
            bool headroom = !crouching || wantLow || HasHeadroom(standHeight);
            bool blocked = CrouchRules.StandBlocked(crouching, wantLow, headroom);
            if (blocked && !standBlocked) NotifyNoRoomToStand();
            standBlocked = blocked;
            crouching = CrouchRules.StaysLow(crouching, wantLow, headroom);
            float target = crouching ? 1f : 0f;

            float previousT = stanceT;
            stanceT = Mathf.MoveTowards(stanceT, target, crouchBlend * Time.deltaTime);
            if (stanceT == previousT) return; // quieto: no se toca el collider ni la camara
            float height = StanceHeight(stanceT);
            body.height = height;
            // Los pies quedan en el mismo lugar: el centro se desplaza la mitad de lo que cambia la altura.
            body.center = new Vector3(0f, (height - standHeight) * 0.5f, 0f);
            // VR con visor: la altura de ojos la pone LateUpdate (VrHeadHeight).
            if (cameraRoot != null && vrOrigin == null)
            {
                var p = cameraRoot.localPosition;
                p.y = standCameraY - StanceCameraDrop(stanceT);
                cameraRoot.localPosition = p;
            }
        }

        /// <summary>Altura de la capsula para la postura t (0 de pie, 1 agachado).</summary>
        private float StanceHeight(float t) => Mathf.Lerp(standHeight, crouchHeight, t);

        /// <summary>Cuanto baja la camara para la postura t.</summary>
        private float StanceCameraDrop(float t) => crouchCameraDrop * t;

        /// <summary>terraza18: aviso de que no hay lugar para pararse (en VR, el cartelito junto a la mano; en PC, la HUD). Solo al pasar.</summary>
        private static void NotifyNoRoomToStand()
        {
            ActionFeedback.Denied(PlayerAction.Stand, "Sin lugar arriba");
            if (!PlatformDetector.IsVR) Hud.Notify("stand", "No hay lugar para levantarte: salí de abajo y te parás solo", 2f);
        }

        /// <summary>SphereCast hacia arriba desde la cabeza actual: hay lugar si nada bloquea hasta targetHeight.</summary>
        private bool HasHeadroom(float targetHeight)
        {
            float radius = body.radius * 0.9f;
            float currentHeight = body.height;
            // Los pies estan fijos en -standHeight/2 (ver HandleStance): la esfera arranca bajo la cabeza actual.
            Vector3 from = transform.position + Vector3.up * (-standHeight * 0.5f + currentHeight - radius);
            float room = targetHeight - currentHeight + 0.05f;
            if (room <= 0f) return true;
            return !Physics.SphereCast(from, radius, Vector3.up, out _, room, groundLayer, QueryTriggerInteraction.Ignore);
        }

        // sprint18: el pestillo (hasta quedarse quieto) o, con manos rastreadas, el pellizco lejos como antes.
        private bool Running => sprint.On || (PlatformDetector.HandsActive && inputReader.IsRunning);

        private float CurrentMaxSpeed
        {
            get
            {
                if (PlatformDetector.IsVR)
                    return crouching ? VrCrouchSpeed : Running ? VrSprintSpeed : VrWalkSpeed;
                return crouching ? crouchSpeed : Running ? runSpeed : walkSpeed;
            }
        }

        private void FixedUpdate()
        {
            if (IsHeld) { knockLeft = 0f; LastVelocity = Vector3.zero; return; }
            HandleMovement();
            ApplyCustomGravity();
            LastVelocity = rb.linearVelocity;
        }

        private void CheckGrounded()
        {
            // Raycast desde el centro hacia abajo. La mitad de la altura + 0.1f de margen.
            isGrounded = Physics.Raycast(transform.position, Vector3.down, out RaycastHit hit, (playerHeight * 0.5f) + 0.1f, groundLayer, QueryTriggerInteraction.Ignore);
            groundNormal = isGrounded ? hit.normal : Vector3.up;
            // manos13: el rayo solo mira bajo el centro; en un borde o entre piedras «no habia suelo» y se resbalaba o no se podia
            // saltar. Una esfera del ancho del cuerpo encuentra el apoyo (si es caminable).
            if (!isGrounded && TryGroundSphere(out Vector3 sphereNormal)) { isGrounded = true; groundNormal = sphereNormal; }
            if (isGrounded)
            {
                lastGroundedAt = Time.time;
                if (MovementMath.IsWalkable(groundNormal)) lastGroundNormal = groundNormal;
            }
        }

        private bool TryGroundSphere(out Vector3 normal)
        {
            normal = Vector3.up;
            float radius = Mathf.Max(0.05f, bodyRadius * 0.9f);
            float distance = playerHeight * 0.5f - radius + 0.1f;
            if (distance <= 0f) return false;
            int n = Physics.SphereCastNonAlloc(transform.position, radius, Vector3.down, groundHits, distance, groundLayer, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            bool found = false;
            Transform self = transform.root;
            for (int i = 0; i < n; i++)
            {
                RaycastHit h = groundHits[i];
                if (h.distance <= 0f || h.collider == null || h.collider.transform.root == self) continue; // solapado al empezar o el propio cuerpo
                if (!MovementMath.IsWalkable(h.normal) || h.distance >= best) continue;
                best = h.distance;
                normal = h.normal;
                found = true;
            }
            return found;
        }

        // ---- fisica31: golpes, empujones y tirones de afuera (KnockMath). Sin esto el freno y el tope de velocidad se los comían.
        private float knockTotal, knockLeft, knockSpeed;
        private float blownUntil = -1f, towUntil = -1f;
        private Vector3 tow;
        /// <summary>Control del jugador con viento fuerte o mientras lo arrastran del brazo, y tope de velocidad del viento (m/s).</summary>
        private const float BlownGrip = 0.4f, TowGrip = 0.35f, BlownMaxPc = 7f, BlownMaxVr = 3.5f, BlownAccel = 10f, TowAccel = 25f;

        /// <summary>Velocidad al terminar el último paso físico (antes de los choques de este paso).</summary>
        public Vector3 LastVelocity { get; private set; }
        /// <summary>True mientras se tambalea o vuela por un golpe.</summary>
        public bool IsKnocked => knockLeft > 0f;

        /// <summary>
        /// Lo empujaron (otro jugador, un objeto, una explosión): lleva el cuerpo a esa velocidad y por un momento lo deja tambalear o volar.
        /// Devuelve false si fue un roce o el cuerpo está en espera.
        /// </summary>
        public bool Knock(Vector3 push)
        {
            if (rb == null || IsHeld || rb.isKinematic) return false;
            push = KnockMath.Shape(push, PlatformDetector.IsVR);
            float size = push.magnitude;
            if (size <= 0f) return false;
            rb.WakeUp();
            rb.linearVelocity = KnockMath.Raise(rb.linearVelocity, push);
            float seconds = KnockMath.Seconds(size);
            if (seconds >= knockLeft) { knockTotal = knockLeft = seconds; knockSpeed = new Vector2(push.x, push.z).magnitude; }
            return true;
        }

        /// <summary>Viento, agua o magia que lo empuja en este paso (aceleración en m/s²): si es fuerte, pierde pie y lo lleva.</summary>
        public void Blown(Vector3 acceleration)
        {
            if (acceleration.sqrMagnitude > BlownAccel * BlownAccel) blownUntil = Time.time + 0.1f;
        }

        /// <summary>Lo arrastran (del brazo) con esa velocidad horizontal. Renovar mientras dure.</summary>
        public void Tow(Vector3 planarVelocity)
        {
            tow = new Vector3(planarVelocity.x, 0f, planarVelocity.z);
            towUntil = Time.time + 0.1f;
        }

        /// <summary>Control (0..1) que le queda al jugador este paso y tope de velocidad mientras algo de afuera lo mueve.</summary>
        private float OutsideGrip(bool vr, out float speedCap)
        {
            speedCap = 0f;
            float grip = 1f;
            if (knockLeft > 0f)
            {
                grip = KnockMath.Grip(knockLeft, knockTotal);
                speedCap = knockSpeed;
                knockLeft = KnockMath.Step(knockLeft, isGrounded, Time.fixedDeltaTime);
            }
            if (Time.time < blownUntil) { grip = Mathf.Min(grip, BlownGrip); speedCap = Mathf.Max(speedCap, vr ? BlownMaxVr : BlownMaxPc); }
            if (Time.time < towUntil)
            {
                grip = Mathf.Min(grip, TowGrip);
                float speed = tow.magnitude;
                speedCap = Mathf.Max(speedCap, speed);
                if (speed > 0.01f)
                {
                    Vector3 dir = tow / speed;
                    float missing = speed - Vector3.Dot(rb.linearVelocity, dir);
                    if (missing > 0f) rb.AddForce(dir * Mathf.Min(missing, TowAccel * Time.fixedDeltaTime), ForceMode.VelocityChange);
                }
            }
            return grip;
        }

        private void HandleMovement()
        {
            // Direccion
            Vector2 input = inputReader.MoveValue;
            bool vr = PlatformDetector.IsVR;
            float rawMagnitude = input.magnitude;
            // VR: respuesta cuadratica del stick (fino al empezar a empujar) y fuerza / frenada propias, mas suaves.
            if (vr) input *= rawMagnitude;
            float force = vr ? VrMoveForce : moveForce;
            float brake = vr ? VrFriction : friction;
            float grip = OutsideGrip(vr, out float outsideCap);
            force *= grip; // el freno es force * brake: también afloja

            // Usar la camara principal como referencia para saber hacia donde estamos mirando
            Transform refTransform = Camera.main != null ? Camera.main.transform : transform;
            
            Vector3 forward = refTransform.forward;
            Vector3 right = refTransform.right;
            
            // Ignorar la inclinacion vertical (Pitch) para no volar ni hundirnos
            forward.y = 0f;
            right.y = 0f;
            forward.Normalize();
            right.Normalize();

            Vector3 moveDir = right * input.x + forward * input.y;
            // PC: siempre a fuerza plena. VR: la fuerza sigue al stick (empujar poco = andar despacio).
            if (vr) moveDir = Vector3.ClampMagnitude(moveDir, 1f);
            else moveDir.Normalize();
            hasInput = rawMagnitude >= 0.1f;
            if (!hasInput) moveDir = Vector3.zero;   // escalera17: un stick que deriva (< 0,1) no empuja (en PC se normalizaba a fuerza plena)
            MoveIntent = hasInput ? moveDir : Vector3.zero;
            if (hasInput) TryStepUp(moveDir);

            // Velocidad actual plana (ignorando la Y de gravedad)
            Vector3 flatVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

            // Counter movement (Friccion custom) para frenar rapido cuando soltamos las teclas.
            // escalera17: en el suelo (o recien perdido) la frenada va sobre la pendiente y lo lento se para entero: sin input no se
            // baja solo por la rampa de la torre (en VR el cuerpo no tiene friccion y la frenada solo horizontal no alcanzaba).
            if (!hasInput)
            {
                if (GroundHoldMath.ShouldHold(false, Time.time, lastGroundedAt, jumpedAt, lastGroundNormal))
                {
                    if (grip >= 1f) rb.linearVelocity = GroundHoldMath.StopIfSlow(rb.linearVelocity, lastGroundNormal);
                    rb.AddForce(GroundHoldMath.IdleBrake(rb.linearVelocity, lastGroundNormal, force * brake), ForceMode.Acceleration);
                }
                else rb.AddForce(-flatVel * force * brake, ForceMode.Acceleration);
            }

            // Aplicar fuerza de movimiento
            if (isGrounded || float.IsFinite(stepTargetFeetY))
            {
                // manos13: el empuje va sobre la pendiente (cuesta arriba no frena contra el piso, cuesta abajo no lo despega).
                Vector3 push = isGrounded ? MovementMath.AlongGround(moveDir, groundNormal) : moveDir;
                rb.AddForce(push * force, ForceMode.Acceleration);
                if (hasInput)
                {
                    // Al girar se frena lo que no va hacia donde se empuja (antes la frenada era solo sin input y se patinaba).
                    rb.AddForce(MovementMath.TurnBrake(flatVel, moveDir, force * brake * MovementMath.TurnBrakeScale), ForceMode.Acceleration);
                    if (isGrounded && push.y < -0.05f && Time.time - jumpedAt > 0.3f && !float.IsFinite(stepTargetFeetY))
                        rb.AddForce(Vector3.down * MovementMath.DownhillSnap, ForceMode.Acceleration);
                }
            }
            else
            {
                // En el aire, menos control (manos13: 35 %, antes 20 %).
                rb.AddForce(moveDir * force * MovementMath.AirControl, ForceMode.Acceleration);
            }

            // Limitar velocidad maxima para no acelerar infinitamente
            flatVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            float maxSpeed = CurrentMaxSpeed * Reactions.MudPatches.SpeedFactorAt(transform.position); // barro: frena
            // VR (manos21): la velocidad sigue a cuánto se empuja (antes solo la fuerza: siempre terminaba a velocidad plena).
            if (vr && hasInput) maxSpeed *= MovementMath.VrSpeedFraction(rawMagnitude);
            maxSpeed = Mathf.Max(maxSpeed, outsideCap);
            if (flatVel.magnitude > maxSpeed)
            {
                Vector3 limitedVel = flatVel.normalized * maxSpeed;
                rb.linearVelocity = new Vector3(limitedVel.x, rb.linearVelocity.y, limitedVel.z);
            }
        }

        private void HandleJump()
        {
            if (crouchLatched && inputReader.IsJumping)
            {
                // terraza18: agachado con C, Espacio primero te para (si hay lugar; si no, avisa) y no salta todavia, como en VR.
                crouchLatched = false;
                return;
            }
            // manos13: el botón se recuerda un momento (apretar justo antes de tocar el suelo) y se puede saltar justo después de salir
            // de un borde («coyote»). readyToJump sigue evitando el doble salto.
            if (inputReader.IsJumping) jumpPressedAt = Time.time;
            if (MovementMath.CanJump(Time.time, lastGroundedAt, jumpPressedAt) && readyToJump && !crouching)
            {
                readyToJump = false;
                jumpPressedAt = -10f;
                jumpedAt = Time.time;
                
                // Resetear velocidad Y antes de saltar para que caidas previas no lo anulen
                rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
                
                rb.AddForce(Vector3.up * (rb.mass * JumpSpeed(JumpHeight, customGravity)), ForceMode.Impulse);
                
                Invoke(nameof(ResetJump), 0.25f);
            }
        }

        private void ResetJump()
        {
            readyToJump = true;
        }

        /// <summary>
        /// Sube bordes bajos (umbral de la torre, inicio de una rampa, roca chica) sin saltar: si a la altura de los pies
        /// hay una pared casi vertical y a la altura maxima de escalon no, se sube el cuerpo a la cima del borde.
        /// </summary>
        private const float VrStepHeight = 0.5f, VrClimbSpeed = 2.2f;
        private float stepTargetFeetY = float.NegativeInfinity;
        private float stepClimbUntil;

        private void TryStepUp(Vector3 moveDir)
        {
            bool vr = PlatformDetector.IsVR;
            // VR: sube el borde deslizandose hacia arriba (no de un salto, que marea) y mira tambien de costado para no
            // quedar trabado en esquinas y umbrales.
            if (vr && float.IsFinite(stepTargetFeetY))
            {
                float feetY = rb.position.y - playerHeight * 0.5f;
                // KI-188: se acerca a la cima sin pasarse y al llegar no queda empuje hacia arriba (antes seguia de largo: saltito).
                float vy = VrHeadHeight.StepClimbSpeed(feetY, stepTargetFeetY, rb.linearVelocity.y, VrClimbSpeed, Time.fixedDeltaTime);
                rb.linearVelocity = new Vector3(rb.linearVelocity.x, vy, rb.linearVelocity.z);
                if (feetY >= stepTargetFeetY - 0.02f || Time.time > stepClimbUntil) stepTargetFeetY = float.NegativeInfinity;
                else return;
            }
            if (!isGrounded) return;
            if (TryStep(moveDir, vr)) return;
            if (!vr) return;
            Quaternion left = Quaternion.AngleAxis(-40f, Vector3.up), right = Quaternion.AngleAxis(40f, Vector3.up);
            if (!TryStep(left * moveDir, true)) TryStep(right * moveDir, true);
        }

        private bool TryStep(Vector3 dir, bool vr)
        {
            float stepMax = vr ? VrStepHeight : maxStepHeight;
            float reach = bodyRadius + 0.2f;
            Vector3 feet = transform.position + Vector3.down * (playerHeight * 0.5f - 0.04f);
            if (!Physics.Raycast(feet, dir, out RaycastHit low, reach, groundLayer, QueryTriggerInteraction.Ignore)) return false;
            if (Vector3.Angle(low.normal, Vector3.up) < 50f) return false; // es una pendiente, no un escalon
            Vector3 top = feet + Vector3.up * stepMax;
            if (Physics.Raycast(top, dir, reach, groundLayer, QueryTriggerInteraction.Ignore)) return false; // muy alto
            if (!Physics.Raycast(top + dir * reach, Vector3.down, out RaycastHit landing, stepMax, groundLayer, QueryTriggerInteraction.Ignore)) return false;
            float rise = landing.point.y - (feet.y - 0.04f);
            if (rise <= 0.01f || rise > stepMax) return false;
            if (vr)
            {
                stepTargetFeetY = landing.point.y;
                stepClimbUntil = Time.time + 0.6f;
                float vy = VrHeadHeight.StepClimbSpeed(feet.y - 0.04f, stepTargetFeetY, rb.linearVelocity.y, VrClimbSpeed, Time.fixedDeltaTime);
                rb.linearVelocity = new Vector3(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, vy), rb.linearVelocity.z);
            }
            else rb.position += Vector3.up * (rise + 0.02f);
            return true;
        }

        /// <summary>Velocidad vertical inicial (m/s) para que un salto suba <paramref name="height"/> con la gravedad dada (KI-192).</summary>
        public static float JumpSpeed(float height, float gravity) => Mathf.Sqrt(2f * Mathf.Abs(gravity) * Mathf.Max(0f, height));

        private void ApplyCustomGravity()
        {
            // Quieto sobre una rampa: la gravedad empuja contra el piso (no a lo largo) para no resbalar.
            Vector3 gravity = Vector3.up * customGravity;
            // escalera17: tambien un instante despues de perder el suelo (borde, empujon), contra la ultima pendiente caminable:
            // antes volvia a tirar derecho hacia abajo y, sin friccion (VR), arrancaba a bajar solo.
            if (GroundHoldMath.ShouldHold(hasInput, Time.time, lastGroundedAt, jumpedAt, lastGroundNormal))
                gravity = -lastGroundNormal * Mathf.Abs(customGravity);
            // Corriente de aire ascendente (hechizo de viento hacia arriba): planea con poca gravedad y sube suave hasta la velocidad de la columna.
            float updraft = Output.WindColumn.UpdraftAt(rb.position);
            if (updraft > 0f)
            {
                gravity = Vector3.up * (customGravity * 0.2f);
                float missing = updraft - rb.linearVelocity.y;
                if (missing > 0f) gravity += Vector3.up * Mathf.Min(missing * 8f, 30f);
            }
            rb.AddForce(gravity, ForceMode.Acceleration);
        }
    }
}
