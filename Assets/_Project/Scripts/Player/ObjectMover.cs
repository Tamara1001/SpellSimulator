using UnityEngine;
using SpellSimulator.Interfaces;
using SpellSimulator.World;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Mover objetos a distancia estilo Garry's Mod (PC): el interactor (E sobre algo movible) llama a <see cref="TryBegin"/>
    /// y el objeto se sostiene con fisica delante de la camara. Rueda = distancia, Shift + rueda = girar sobre el eje de la
    /// mira, clic derecho + mouse = rotar el objeto (la vista queda quieta). Otra E lo suelta; el clic de la rueda lo deja
    /// flotando donde esta (<see cref="End"/>). En VR no hace nada. Lo que solo gira sobre la vertical (el Brushbuddy, que cuelga de la
    /// cabeza) gira por su rumbo con esos mismos controles, y en VR con la muñeca (<see cref="HeldYawMath"/>).
    /// </summary>
    [RequireComponent(typeof(PlayerInputReader))]
    public class ObjectMover : MonoBehaviour
    {
        private const float PickRange = 12f;
        private const float MinDistance = 0.8f;
        private const float MaxDistance = 7f;
        private const float DistanceStep = 0.35f;
        private const float RollStep = 15f;
        private const float RotateDegreesPerUnit = 0.6f;
        private const float FollowGain = 18f;
        private const float MaxLinearSpeed = 25f;
        private const float RotationGain = 12f;
        private const float MaxAngularSpeed = 20f;
        private const float GenericDamping = 3f;

        private static readonly RaycastHit[] pickHits = new RaycastHit[16];

        private PlayerInputReader inputReader;
        private PlayerInteractor interactor;
        private Camera cam;
        private Rigidbody playerBody;

        private bool holding;
        private bool pinRequested;
        private Rigidbody held;
        private IRemoteGrabbable grabbable;
        // Marca de "quien lo sostiene" (dato, F0): se fija al empezar y se limpia en ClearHeld.
        private Holdable heldHoldable;
        private float holdDistance;
        private float minHoldDistance = MinDistance, maxHoldDistance = MaxDistance;
        // [VR] Punto agarrado (espacio del cuerpo, sin escala): lo sostenido sigue al rayo por ahi y no por su centro (GrabAnchorMath).
        private bool anchored;
        private Vector3 anchorOffset;
        // colgantes30: cuerpo con joint (puertas, dummies, banderines, molinitos): se lo toma del punto tocado y se lo tira con una fuerza
        // en ese punto (no se le fuerza ni la posicion ni el giro), asi la joint decide como se mueve. swingLateral: el punto en el espacio de la mira.
        private bool swing;
        private Vector3 swingLocal, swingLateral;
        private Quaternion relativeRotation;
        // [VR] Agarre de cerca de lo grande (controles21): sigue al mando con la pose que tenia al agarrarlo (offset natural).
        private Transform nearHand;
        private Vector3 nearLocalPosition;
        private Quaternion nearLocalRotation;
        // brushbuddy26: lo que solo gira sobre la vertical (el Brushbuddy agarrado, HeldYawMath): rumbo = rumbo de la mira + yawOffset.
        private bool yawOnly;
        private float yawOffset, aimYaw, wristRoll;
        private bool wristValid;

        // Valores originales del objeto genérico (sin IRemoteGrabbable), para restaurarlos al soltar.
        private bool savedGravity, savedKinematic;
        private float savedLinearDamping, savedAngularDamping;

        // Colliders del objeto y del jugador que se ignoraron mientras se sostiene (se revierte al soltar).
        private Collider[] heldColliders;
        private Collider[] playerColliders;

        /// <summary>True mientras se sostiene un objeto a distancia.</summary>
        public bool IsHolding => holding;
        /// <summary>Distancia (m) actual y minima a la que se sostiene (lienzos20: acercar una hoja del todo la devuelve a la mano).</summary>
        public float HoldDistance => holdDistance;

        // manos21: con manos rastreadas la distancia la cambia el pellizco de la otra mano (PlayerInteractor.HandReachMove), no el
        // joystick de la mano principal (que también salta y agacha).
        private float handDistanceDelta;

        /// <summary>[VR manos] Suma a la distancia de lo sostenido (m); se aplica en el próximo Update.</summary>
        public void AddHandDistance(float delta) => handDistanceDelta += delta;
        public float MinHoldDistance => minHoldDistance;
        /// <summary>True si se sostiene y el clic derecho esta apretado: el mouse rota el objeto y no la vista.</summary>
        public bool IsRotating => holding && inputReader.IsRotateHeld;

        private void Awake()
        {
            inputReader = GetComponent<PlayerInputReader>();
            interactor = GetComponent<PlayerInteractor>();
            cam = Camera.main;
            playerBody = GetComponent<Rigidbody>();
        }

        private void OnDisable()
        {
            if (holding) ClearHeld();
        }

        private void Update()
        {
            if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
            if (cam == null) return;

            if (!holding) return;

            // Objeto destruido o desactivado: se suelta sin callbacks.
            if (held == null || !held.gameObject.activeInHierarchy)
            {
                ClearHeld();
                return;
            }

            if (PlatformDetector.IsVR)
            {
                // De cerca sigue a la mano: el stick no lo mueve.
                if (nearHand != null) { handDistanceDelta = 0f; return; }
                if (PlatformDetector.HandsActive)
                {
                    if (handDistanceDelta != 0f) holdDistance = Mathf.Clamp(holdDistance + handDistanceDelta, minHoldDistance, maxHoldDistance);
                    handDistanceDelta = 0f;
                    return;
                }
                // Stick der. adelante/atras: acerca o aleja lo que se sostiene (analogico, ~2 m/s a fondo).
                float push = inputReader.VrStickRight.y;
                if (Mathf.Abs(push) > 0.3f) holdDistance = Mathf.Clamp(holdDistance + push * 2f * Time.deltaTime, minHoldDistance, maxHoldDistance);
                return;
            }

            float scroll = inputReader.Scroll;
            // La rueda sobre una perilla o deslizador es del control: no cambia la distancia.
            if (scroll != 0f && !(interactor != null && interactor.WheelOwnedByManipulable))
            {
                float step = Mathf.Sign(scroll);
                if (inputReader.IsRunning && yawOnly)
                    yawOffset += step * RollStep;   // brushbuddy26: lo que cuelga gira sobre la vertical
                else if (inputReader.IsRunning)
                    relativeRotation = Quaternion.AngleAxis(step * RollStep, Vector3.forward) * relativeRotation;
                else if (!FocusMode.CanvasView)
                    holdDistance = Mathf.Clamp(holdDistance + step * DistanceStep, minHoldDistance, maxHoldDistance);
            }

            if (inputReader.IsRotateHeld && yawOnly)
            {
                yawOffset += inputReader.LookValue.x * RotateDegreesPerUnit;   // brushbuddy26: de costado gira; arriba/abajo no (cuelga)
            }
            else if (inputReader.IsRotateHeld)
            {
                Vector2 look = inputReader.LookValue * RotateDegreesPerUnit;
                // Multiplicar por la izquierda rota alrededor de los ejes de la camara (la rotacion relativa vive en ese espacio).
                relativeRotation = Quaternion.AngleAxis(look.x, Vector3.up) * relativeRotation;
                relativeRotation = Quaternion.AngleAxis(-look.y, Vector3.right) * relativeRotation;
            }
        }

        private void FixedUpdate()
        {
            if (!holding || held == null || cam == null) return;
            // Vista completa (V) de lo que se sostiene: la camara se coloca frente al objeto, asi que seguirla lo haria huir
            // sin parar. Mientras dura, el objeto queda quieto donde esta.
            if (SurfaceFocus.IsActive)
            {
                if (!held.isKinematic) { held.linearVelocity = Vector3.zero; held.angularVelocity = Vector3.zero; }
                return;
            }
            GetAim(out Vector3 aimOrigin, out Vector3 aimDirection, out Quaternion aimRotation);
            Vector3 point = aimOrigin + aimDirection * holdDistance;
            Quaternion relative = relativeRotation;
            if (nearHand != null)
            {
                // De cerca: el cuerpo va a su lugar respecto del mando (sin ancla ni distancia).
                point = nearHand.TransformPoint(nearLocalPosition);
                aimRotation = nearHand.rotation;
                relative = nearLocalRotation;
            }
            if (held.isKinematic)
            {
                // Cinematicos conducidos (el grimorio): se llevan con MovePosition/MoveRotation. Los demas (lienzo fijo a la camara) no.
                if (grabbable != null && grabbable.DriveKinematic)
                {
                    Quaternion driven = aimRotation * relative;
                    held.MovePosition(anchored ? GrabAnchorMath.BodyTarget(point, driven, anchorOffset) : point);
                    held.MoveRotation(driven);
                }
                return;
            }
            if (swing)
            {
                SwingPull(point: aimOrigin + aimRotation * (swingLateral + Vector3.forward * holdDistance));
                return;
            }
            // VR: el punto agarrado (no el centro) va a la punta del rayo; con la rotacion actual, asi el ancla converge mientras gira.
            if (anchored) point = GrabAnchorMath.BodyTarget(point, held.rotation, anchorOffset);
            held.linearVelocity = Vector3.ClampMagnitude((point - held.position) * FollowGain, MaxLinearSpeed);

            // brushbuddy26: lo que solo gira sobre la vertical (el Brushbuddy agarrado) no puede seguir la rotación completa: se lleva su rumbo.
            if (HeldYawMath.IsYawOnly(held.constraints))
            {
                held.angularVelocity = Vector3.up * HeldYawMath.AngularSpeed(held.rotation.eulerAngles.y, HeldYaw(aimRotation), RotationGain, MaxAngularSpeed);
                return;
            }
            yawOnly = false;

            Quaternion targetRotation = aimRotation * relative;
            Quaternion delta = targetRotation * Quaternion.Inverse(held.rotation);
            delta.ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180f) angle -= 360f;
            Vector3 angular = axis * (angle * Mathf.Deg2Rad * RotationGain);
            held.angularVelocity = Vector3.ClampMagnitude(angular, MaxAngularSpeed);
        }

        private const float SwingGain = 10f, SwingMaxSpeed = 8f, SwingStiff = 14f, SwingMaxAccel = 140f;

        /// <summary>
        /// colgantes30: tira del punto agarrado hacia <paramref name="point"/> con una fuerza en ese punto (velocidad deseada menos la
        /// actual, acotada por una aceleracion maxima): la joint (limites, resorte) decide como se mueve el cuerpo. Sin allocations.
        /// </summary>
        private void SwingPull(Vector3 point)
        {
            Vector3 at = held.transform.TransformPoint(swingLocal);
            Vector3 desired = Vector3.ClampMagnitude((point - at) * SwingGain, SwingMaxSpeed);
            Vector3 force = (desired - held.GetPointVelocity(at)) * (held.mass * SwingStiff);
            held.AddForceAtPosition(Vector3.ClampMagnitude(force, held.mass * SwingMaxAccel), at, ForceMode.Force);
        }

        /// <summary>
        /// brushbuddy26: rumbo (grados) al que se lleva lo que solo gira sobre la vertical. Sigue a la mira; al empezar mira a quien lo
        /// sostiene; en VR girar la muñeca lo gira (en PC lo giran clic derecho + mouse y Shift + rueda, en Update).
        /// </summary>
        private float HeldYaw(Quaternion aim)
        {
            bool hasHeading = HeldYawMath.Heading(aim * Vector3.forward, out float heading);
            if (!yawOnly)
            {
                yawOnly = true;
                yawOffset = HeldYawMath.FaceHolderOffset;
                aimYaw = hasHeading ? heading : held.rotation.eulerAngles.y - yawOffset;
                wristValid = HeldYawMath.WristRoll(aim, out wristRoll);
                return aimYaw + yawOffset;
            }
            if (hasHeading) aimYaw = heading;
            if (PlatformDetector.IsVR && HeldYawMath.WristRoll(aim, out float roll))
            {
                if (wristValid) yawOffset += HeldYawMath.RollToYaw(Mathf.DeltaAngle(wristRoll, roll));
                wristRoll = roll;
                wristValid = true;
            }
            else wristValid = false;
            return aimYaw + yawOffset;
        }

        private bool aimRight = true;

        /// <summary>De donde se lo sostiene: la camara en PC; en VR el rayo de la mano que lo agarro (gira con la muñeca).</summary>
        private void GetAim(out Vector3 origin, out Vector3 direction, out Quaternion rotation)
        {
            if (PlatformDetector.IsVR && interactor != null)
            {
                Ray ray = interactor.VrPointerRay(aimRight);
                origin = ray.origin;
                direction = ray.direction;
                rotation = interactor.VrHandRotation(aimRight);
                return;
            }
            origin = cam.transform.position;
            direction = cam.transform.forward;
            rotation = cam.transform.rotation;
        }

        /// <summary>
        /// colgantes30: True si el cuerpo cuelga de una joint (puerta, dummy, banderin, molinito): se agarra del punto tocado y se lo
        /// tira con fuerza, sin forzarle posicion ni giro. Solo cuerpos dinamicos; la joint puede ser de cualquier tipo.
        /// </summary>
        public static bool IsSwing(Rigidbody rb) => rb != null && !rb.isKinematic && rb.TryGetComponent(out Joint _);

        /// <summary>True si lo que se agarra es grande o un objeto de escena especial (grimorio): en VR no va a la mano, se sostiene a distancia.</summary>
        public static bool PrefersRemote(Rigidbody rb)
        {
            if (rb == null) return false;
            if (IsSwing(rb)) return true;   // colgantes30: nunca va a la mano (la mano lo sacaria de su joint)
            // KI-176: hojas y cuadernos van a la mano (para dibujar en el aire); solo los lienzos grandes de atril siguen a distancia.
            if (rb.TryGetComponent(out PhysicalCanvas _)) return BoundsRadius(rb) > VrHandCanvasMaxRadius;
            return rb.GetComponentInParent<IRemoteGrabbable>() != null || BoundsRadius(rb) > 0.28f;
        }

        /// <summary>[VR] Radio (m) maximo de un lienzo que se lleva en la mano; los mayores (atriles, ~0,95 m) se sostienen a distancia.</summary>
        public const float VrHandCanvasMaxRadius = 0.6f;

        /// <summary>Da vuelta lo que se arrastra media vuelta sobre su propio eje vertical (F).</summary>
        public void Flip()
        {
            if (holding && yawOnly) yawOffset += 180f;
            else if (holding) relativeRotation = relativeRotation * Quaternion.Euler(0f, 180f, 0f);
        }

        /// <summary>
        /// [VR] Agarre de cerca de algo grande (controles21): lo sostiene con fisica siguiendo a <paramref name="hand"/> con la pose
        /// relativa que tenia (se acomoda un atril o un lienzo grande un poquito, sin que salte ni se enderece). Devuelve false si ya
        /// se movia algo.
        /// </summary>
        public bool TryBeginNear(Rigidbody rb, Transform hand)
        {
            if (hand == null) return false;
            if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
            if (holding || rb == null || cam == null) return false;
            Vector3 position = rb.position;
            Quaternion rotation = rb.rotation;
            Begin(rb, MinDistance, false, Vector3.zero);
            nearHand = hand;
            nearLocalPosition = hand.InverseTransformPoint(position);
            nearLocalRotation = Quaternion.Inverse(hand.rotation) * rotation;
            return true;
        }

        /// <summary>True si se sostiene de cerca (sigue al mando; ver <see cref="TryBeginNear"/>).</summary>
        public bool IsNearHold => holding && nearHand != null;

        /// <summary>Cuerpo que se esta moviendo (null si ninguno).</summary>
        public Rigidbody HeldBody => holding ? held : null;

        /// <summary>Empieza a mover el cuerpo a la distancia dada. Devuelve false si ya se esta moviendo algo.</summary>
        public bool TryBegin(Rigidbody rb, float distance) => TryBegin(rb, distance, false, Vector3.zero);

        /// <summary>
        /// Igual, con el punto que toco el rayo (<paramref name="grabPoint"/>, si <paramref name="hasPoint"/>): en VR lo sostenido
        /// queda tomado de ahi y <paramref name="distance"/> es la distancia de la mano a ese punto.
        /// </summary>
        public bool TryBegin(Rigidbody rb, float distance, bool hasPoint, Vector3 grabPoint)
        {
            if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
            if (holding || rb == null || cam == null) return false;
            Begin(rb, distance, hasPoint, grabPoint);
            return true;
        }

        private static readonly System.Collections.Generic.List<Collider> boundsBuffer = new System.Collections.Generic.List<Collider>(16);

        /// <summary>Radio aproximado del cuerpo (mitad de la diagonal de sus colliders).</summary>
        private static float BoundsRadius(Rigidbody rb) => BoundsRadius(rb, out _);

        private static float BoundsRadius(Rigidbody rb, out Vector3 center)
        {
            center = rb.position;
            rb.GetComponentsInChildren(false, boundsBuffer);
            if (boundsBuffer.Count == 0) return 0.3f;
            Bounds b = boundsBuffer[0].bounds;
            for (int i = 1; i < boundsBuffer.Count; i++) b.Encapsulate(boundsBuffer[i].bounds);
            center = b.center;
            return b.extents.magnitude;
        }

        /// <summary>
        /// [VR] Cara que se lee de lo sostenido a distancia (lienzos de atril: la de la tinta; el grimorio: -Z). Al agarrarlo esa cara
        /// mira a los ojos, derecha: antes conservaba la rotacion del mundo y, agarrado de atras, el libro quedaba al reves.
        /// </summary>
        private static bool TryReadableFace(Rigidbody rb, out Vector3 faceLocal)
        {
            faceLocal = Vector3.back;
            if (rb.TryGetComponent(out Canvas.DrawingCanvas sheet)) { faceLocal = sheet.SurfaceNormalLocal; return true; }
            return rb.GetComponentInParent<Learning.Grimoire>() != null;
        }

        /// <summary>
        /// lienzos20: deja de mover el cuerpo SIN soltarlo (sin OnRemoteRelease: no cae ni se acopla a un atril) y sin liberar quien lo
        /// sostiene; el interactor lo pasa a la mano en el mismo cuadro. Devuelve el cuerpo (null si no se movia nada).
        /// </summary>
        public Rigidbody Transfer()
        {
            if (!holding) return null;
            Rigidbody rb = held;
            nearHand = null;
            IgnorePlayerCollisions(false);
            holding = false;
            pinRequested = false;
            anchored = false;
            held = null;
            grabbable = null;
            heldHoldable = null; // sigue marcado por el jugador: no se libera
            return rb;
        }

        /// <summary>Suelta lo que se mueve: cae, o queda flotando donde esta si pin es true.</summary>
        public void End(bool pin)
        {
            if (!holding) return;
            pinRequested = pin;
            Release();
        }

        private void Begin(Rigidbody rb, float distance, bool hasPoint, Vector3 grabPoint)
        {
            held = rb;
            holding = true;
            pinRequested = false;
            grabbable = rb.GetComponentInParent<IRemoteGrabbable>();
            bool vr = PlatformDetector.IsVR;
            // PC: lo grande (rocas) queda lejos y no se atraviesa al caminar. VR: se puede traer hasta cerca del cuerpo (Tamara, 2026-12-08).
            float radius = BoundsRadius(rb, out Vector3 center);
            minHoldDistance = GrabAnchorMath.MinHoldDistance(vr, radius, grabbable != null);
            maxHoldDistance = Mathf.Max(Mathf.Max(MaxDistance, distance), minHoldDistance + 1.5f);
            holdDistance = Mathf.Clamp(Mathf.Max(distance, minHoldDistance), minHoldDistance, maxHoldDistance);
            if (vr && interactor != null) aimRight = interactor.VrRayRight;
            GetAim(out Vector3 aimOriginAtGrab, out _, out Quaternion aimRotationAtGrab);
            Quaternion startRotation = rb.rotation;
            swing = IsSwing(rb);
            anchored = !swing && vr && hasPoint && GrabAnchorMath.IsUsableAnchor(center, radius, grabPoint);
            if (swing)
            {
                // Del punto tocado (o del centro, sin rayo) y a la distancia real; el punto queda fijo a la mira, sin saltos.
                Vector3 world = hasPoint && GrabAnchorMath.IsUsableAnchor(center, radius, grabPoint) ? grabPoint : center;
                swingLocal = rb.transform.InverseTransformPoint(world);
                Vector3 inAim = Quaternion.Inverse(aimRotationAtGrab) * (world - aimOriginAtGrab);
                swingLateral = new Vector3(inAim.x, inAim.y, 0f);
                minHoldDistance = Mathf.Min(GrabAnchorMath.VrMinHoldDistance, Mathf.Max(0.05f, inAim.z));
                maxHoldDistance = Mathf.Max(MaxDistance, inAim.z + 1.5f);
                holdDistance = Mathf.Clamp(inAim.z, minHoldDistance, maxHoldDistance);
            }
            if (!swing && vr && TryReadableFace(rb, out Vector3 faceLocal))
            {
                Vector3 from = anchored ? grabPoint : center;
                startRotation = HeldPoseMath.FaceToward(rb.rotation, faceLocal, cam.transform.position - from, Vector3.up);
            }
            relativeRotation = Quaternion.Inverse(aimRotationAtGrab) * startRotation;
            if (anchored) anchorOffset = GrabAnchorMath.BodyOffset(rb.position, rb.rotation, grabPoint);

            if (grabbable != null)
            {
                grabbable.OnRemoteGrab();
            }
            else if (swing)
            {
                // colgantes30: conserva gravedad, amortiguacion y la joint tal cual (restaurar es no tocar nada).
                PinnedBody.Unpin(rb);
                FarFreeze.Thaw(rb);
                savedGravity = rb.useGravity;
                savedKinematic = rb.isKinematic;
                savedLinearDamping = rb.linearDamping;
                savedAngularDamping = rb.angularDamping;
                rb.WakeUp();
            }
            else
            {
                // Si estaba fijado en el aire, se desfija primero: asi savedKinematic guarda el estado original y no "fijo".
                PinnedBody.Unpin(rb);
                FarFreeze.Thaw(rb);   // optim27a (F1): idem con lo congelado por lejanía
                savedGravity = rb.useGravity;
                savedKinematic = rb.isKinematic;
                savedLinearDamping = rb.linearDamping;
                savedAngularDamping = rb.angularDamping;
                rb.useGravity = false;
                rb.isKinematic = false;
                rb.linearDamping = GenericDamping;
                rb.angularDamping = GenericDamping;
            }
            // Evita que atraviese el piso al chocar fuerte (ver KI de fisicas).
            if (!rb.isKinematic && !swing) rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            IgnorePlayerCollisions(true);

            heldHoldable = Holdable.GetOrAdd(rb.gameObject);
            heldHoldable.SetHeldBy(Holdable.LocalOwnerId);
        }

        /// <summary>Suelta el objeto: avisa a IRemoteGrabbable, o restaura los valores originales del generico.</summary>
        private void Release()
        {
            bool pin = pinRequested && !swing;   // colgantes30: lo que cuelga de una joint no se deja flotando
            Rigidbody rb = held;
            IRemoteGrabbable target = grabbable;
            ClearHeld();

            if (rb == null) return;
            if (target != null)
            {
                target.OnRemoteRelease(pin);
                return;
            }

            rb.useGravity = savedGravity;
            rb.linearDamping = savedLinearDamping;
            rb.angularDamping = savedAngularDamping;
            if (pin)
            {
                PinnedBody.Pin(rb, savedKinematic, savedGravity);
            }
            else
            {
                rb.isKinematic = savedKinematic;
            }
        }

        /// <summary>Limpia el estado de sujecion y revierte las colisiones ignoradas. No llama callbacks.</summary>
        private void ClearHeld()
        {
            nearHand = null;
            IgnorePlayerCollisions(false);
            holding = false;
            pinRequested = false;
            anchored = false;
            swing = false;
            yawOnly = false;
            held = null;
            grabbable = null;
            // Despues de limpiar: quien escuche HeldChanged ve el movedor ya libre.
            Holdable holdable = heldHoldable;
            heldHoldable = null;
            if (holdable != null) holdable.Release();
        }

        private void IgnorePlayerCollisions(bool ignore)
        {
            if (ignore)
            {
                heldColliders = held != null ? held.GetComponentsInChildren<Collider>() : null;
                playerColliders = GetComponentsInChildren<Collider>();
            }
            if (heldColliders == null || playerColliders == null) return;

            foreach (var mine in heldColliders)
            {
                if (mine == null) continue;
                foreach (var theirs in playerColliders)
                    if (theirs != null) Physics.IgnoreCollision(mine, theirs, ignore);
            }

            if (!ignore)
            {
                heldColliders = null;
                playerColliders = null;
            }
        }
    }
}
