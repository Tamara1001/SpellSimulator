using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using SpellSimulator.World.Map;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Ubica al jugador local: en la terraza de la torre al empezar el tutorial, en el nexo si lo saltea y de vuelta en el nexo
    /// cuando reaparece (hoy: si se cae del mundo; cualquier muerte futura llama a <see cref="Respawn"/>).
    /// Las posiciones salen de <see cref="SpawnRules"/> (logica pura).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerSpawn : MonoBehaviour
    {
        /// <summary>Clave de PlayerPrefs: 1 si el jugador ya salteo o termino el tutorial alguna vez.</summary>
        public const string TutorialSeenKey = "tutorial.seen";

        // Revision barata de la caida (cada 0,5 s, sin allocations).
        private const float CheckPeriod = 0.5f;

        /// <summary>El jugador reaparecio en el nexo.</summary>
        public static event Action<PlayerSpawn> Respawned;

        /// <summary>inicio27: empezo una partida (<see cref="Begin"/>); true si salteo el tutorial. En una sala da el kit inicial (NetStarterKit).</summary>
        public static event Action<PlayerSpawn, bool> Started;

        /// <summary>inicio27: id con el que se eligio el ultimo lugar del nexo (-1 si no se lo puso en el nexo) y donde quedo.</summary>
        public int NexusPlacedAs { get; private set; } = -1;
        public Vector3 NexusPlacedAt { get; private set; }

        // VR: durante unos segundos tras ubicar al jugador, la cabeza se mantiene en el punto de aparicion aunque el tracking
        // llegue tarde o se recentre (el visor recien puesto, o el boton de recentrar del casco).
        private const float SettleSeconds = 2.5f, HeadTolerance = 0.05f;

        private Rigidbody body;
        private PlayerMovement movement;
        private PlayerInputReader inputReader;
        private Camera head;
        private float checkTimer;
        private Vector3 spawnPoint;
        private float settleUntil = -1f;
        private bool originUpdated, hasLastHead;
        private Vector3 lastHead, lastHeadLocal;
        // KI-190: vigilancia de la terraza tras empezar el tutorial (si se cae del balcon, se lo vuelve a poner una vez).
        private float guardUntil = -1f;
        private Vector3 guardPoint;
        private float guardYaw;
        private int guardRetries;
        private readonly List<XRInputSubsystem> xrSubsystems = new List<XRInputSubsystem>(2);

        public static bool TutorialSeen
        {
            get => PlayerPrefs.GetInt(TutorialSeenKey, 0) == 1;
            set => PlayerPrefs.SetInt(TutorialSeenKey, value ? 1 : 0);
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            movement = GetComponent<PlayerMovement>();
            inputReader = GetComponent<PlayerInputReader>();
            // La caida del jugador la maneja este componente (vuelve al nexo): un Respawnable lo devolveria a su pose inicial.
            if (TryGetComponent(out World.Respawnable legacy)) legacy.enabled = false;
        }

        private void OnEnable() => SubscribeTracking(true);
        private void OnDisable() => SubscribeTracking(false);

        private void SubscribeTracking(bool on)
        {
            if (!on && xrSubsystems.Count == 0) return;
            if (on) SubsystemManager.GetSubsystems(xrSubsystems);
            foreach (XRInputSubsystem subsystem in xrSubsystems)
            {
                subsystem.trackingOriginUpdated -= OnTrackingOriginUpdated;
                if (on) subsystem.trackingOriginUpdated += OnTrackingOriginUpdated;
            }
            if (!on) xrSubsystems.Clear();
        }

        private void OnTrackingOriginUpdated(XRInputSubsystem subsystem) => originUpdated = true;

        /// <summary>
        /// VR, cada frame: mantiene la cabeza en el punto de aparicion durante el asentamiento (si el tracking llega tarde o se
        /// recentra) y, fuera de el, conserva el lugar real de la cabeza si el visor se recentra jugando (si no, el mundo "salta").
        /// </summary>
        private void LateUpdate()
        {
            if (!PlatformDetector.IsVR) return;
            if (head == null) { head = Camera.main; if (head == null) return; }
            Vector3 headPosition = head.transform.position;
            bool moving = inputReader != null && inputReader.MoveValue.sqrMagnitude > 0.01f;
            if (Time.unscaledTime < settleUntil)
            {
                originUpdated = false;
                if (!moving && VrRigMath.HeadError(spawnPoint, headPosition) > HeadTolerance) PlaceHead(spawnPoint, headPosition);
                return;
            }
            // KI-190: en el visor el recentrado no siempre avisa (trackingOriginUpdated); un salto de la pose local que ninguna
            // cabeza real hace en un cuadro se trata igual. La pose local no cambia al girar ni al mover el cuerpo o el rig.
            Vector3 headLocal = head.transform.localPosition;
            bool jumped = hasLastHead && VrRigMath.IsTrackingJump(lastHeadLocal, headLocal);
            if ((originUpdated || jumped) && hasLastHead)
            {
                if (jumped && !originUpdated) Debug.Log($"[Spawn] VR: el tracking salto {VrRigMath.HeadError(lastHeadLocal, headLocal):F2} m sin aviso (recentrado): se mantiene la cabeza en su lugar", this);
                originUpdated = false;
                // El mundo no se mueve: la cabeza vuelve al lugar donde estaba antes del recentrado (se corre el rig; el cuerpo queda).
                ShiftRig(lastHead, headPosition);
                headPosition = head.transform.position;
            }
            headPosition = KeepHeadOutOfWalls(headPosition);
            lastHead = headPosition;
            lastHeadLocal = headLocal;
            hasLastHead = true;
        }

        /// <summary>
        /// Deja el cuerpo en XZ del punto dado y corre el origen del rig (XR Origin) para que la cabeza quede justo encima (KI-168).
        /// Antes se movia solo el cuerpo lo que la cabeza estaba corrida del centro del area de juego: la capsula podia quedar
        /// sobre el parapeto del balcon de la terraza, o del otro lado, y el jugador caia de la torre.
        /// </summary>
        private void PlaceHead(Vector3 target, Vector3 headPosition)
        {
            if (body == null) return;
            Vector3 placed = new Vector3(target.x, body.position.y, target.z); // la altura la fija el piso
            Vector3 delta = placed - transform.position; // la cabeza cuelga del transform (interpolado), no del cuerpo fisico
            body.position = placed;
            transform.position = placed;
            ShiftRig(target, headPosition + delta);
        }

        /// <summary>Corre solo el origen del rig (XR Origin) en el plano para que la cabeza quede en XZ del punto dado.</summary>
        private void ShiftRig(Vector3 target, Vector3 headPosition)
        {
            if (rig == null) rig = GetComponentInChildren<Unity.XR.CoreUtils.XROrigin>();
            if (rig != null) rig.transform.position += VrRigMath.RigShiftToHead(target, headPosition);
            Physics.SyncTransforms();
            Rendering.AppSpaceWarp.NotifyCameraCut(); // spacewarp: la cámara saltó (Application SpaceWarp se apaga un par de cuadros)
        }

        private Unity.XR.CoreUtils.XROrigin rig;
        private static readonly RaycastHit[] HeadHits = new RaycastHit[8];

        /// <summary>
        /// VR: la cabeza real no lleva collider y, caminando de verdad en la habitacion, puede alejarse de la capsula y meterse en una
        /// pared (planta baja de la torre, 2026-12-07). Se lanza una esfera desde el cuerpo (a la altura de la cabeza) hasta la cabeza: si
        /// choca algo fijo antes, se corre el rig para que la cabeza quede de este lado. El cuerpo no se mueve. Ignora al jugador, los
        /// triggers y todo lo que tenga Rigidbody (objetos agarrados, lienzos, atriles, la puerta).
        /// </summary>
        private Vector3 KeepHeadOutOfWalls(Vector3 headPosition)
        {
            Vector3 origin = new Vector3(transform.position.x, headPosition.y, transform.position.z);
            Vector3 toHead = headPosition - origin;
            float distance = toHead.magnitude;
            if (distance < 0.05f) return headPosition;
            Vector3 dir = toHead / distance;
            int n = Physics.SphereCastNonAlloc(origin, VrRigMath.HeadRadius, dir, HeadHits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < n; i++)
            {
                RaycastHit h = HeadHits[i];
                if (h.collider == null || h.distance <= 0f || h.collider.attachedRigidbody != null || h.collider.transform.IsChildOf(transform)) continue;
                if (h.distance < nearest) nearest = h.distance;
            }
            float pull = VrRigMath.HeadPullBack(distance, nearest);
            if (pull <= 0f) return headPosition;
            if (rig == null) rig = GetComponentInChildren<Unity.XR.CoreUtils.XROrigin>();
            if (rig == null) return headPosition;
            Vector3 shift = -dir * pull;
            rig.transform.position += shift;
            return headPosition + shift;
        }

        private void FixedUpdate()
        {
            if (Time.unscaledTime < guardUntil) GuardTerrace();
            checkTimer += Time.fixedDeltaTime;
            if (checkTimer < CheckPeriod) return;
            checkTimer = 0f;
            if (SpawnRules.FellOut(body.position.y)) Respawn();
        }

        /// <summary>
        /// KI-190: si en los primeros segundos del tutorial los pies quedan muy por debajo del piso de la terraza, el jugador se cayo
        /// del balcon (no deberia: queda en el log todo lo necesario para ver por que) y se lo vuelve a poner en la terraza, una vez.
        /// </summary>
        private void GuardTerrace()
        {
            float feet = body.position.y - (movement != null ? movement.FeetOffset : 1f);
            if (!SpawnRules.FellFromSpawn(guardPoint.y, feet)) return;
            Vector3 headPosition = head != null ? head.transform.position : Vector3.zero;
            Debug.LogWarning($"[Spawn] KI-190: el jugador se cayo de la terraza a los {SpawnRules.SpawnGuardSeconds - (guardUntil - Time.unscaledTime):F2} s "
                + $"(cuerpo {body.position}, vel {body.linearVelocity}, cabeza {headPosition}, punto {guardPoint}, kinematico {body.isKinematic}, "
                + $"VR {PlatformDetector.IsVR}); {(guardRetries > 0 ? "se lo vuelve a poner" : "ya se reintento: se deja")}", this);
            if (guardRetries <= 0) { guardUntil = -1f; return; }
            guardRetries--;
            Vector3 point = guardPoint;
            float yaw = guardYaw, until = guardUntil;
            Place(point, yaw);
            guardUntil = until;
        }

        /// <summary>Empieza la partida: en la terraza (tutorial) o en el nexo (salteado).</summary>
        public void Begin(bool skipTutorial)
        {
            Vector3 position = SpawnRules.Start(skipTutorial, out float yaw);
            if (skipTutorial) position = NexusHere(); // mpbarrido25: en red, cada jugador en su lugar del nexo
            Place(position, yaw);
            NoteNexus(skipTutorial);
            guardUntil = skipTutorial ? -1f : Time.unscaledTime + SpawnRules.SpawnGuardSeconds;
            guardPoint = position;
            guardYaw = yaw;
            guardRetries = 1;
            // Nadie empieza con algo en la mano (en VR un agarre accidental antes del tutorial dejaba un lapiz equipado).
            if (TryGetComponent(out PlayerInteractor interactor)) interactor.ClearHands();
            if (skipTutorial) TutorialSeen = true;
            World.TowerTutorial tutorial = World.TowerTutorial.Instance;
            if (tutorial != null)
            {
                if (skipTutorial) tutorial.Skip();
                else tutorial.Begin();
            }
            Debug.Log(skipTutorial ? "[Spawn] tutorial salteado: el jugador aparece en el nexo" : "[Spawn] el jugador empieza el tutorial en la terraza", this);
            Started?.Invoke(this, skipTutorial);
        }

        /// <summary>
        /// VR: ubica al jugador en el nexo y lo deja quieto (sin gravedad ni movimiento) mientras elige en el menu.
        /// <see cref="Begin"/> y <see cref="Respawn"/> lo liberan.
        /// </summary>
        public void HoldAtNexus()
        {
            guardUntil = -1f;
            Place(NexusHere(), SpawnRules.NexusYaw);
            NoteNexus(true);
            if (movement != null) movement.Hold(true);
        }

        /// <summary>Reaparicion: vuelve al nexo.</summary>
        public void Respawn()
        {
            guardUntil = -1f;
            Place(NexusHere(), SpawnRules.NexusYaw);
            NoteNexus(true);
            Debug.Log("[Spawn] el jugador reaparece en el nexo", this);
            Respawned?.Invoke(this);
        }

        /// <summary>Pone al jugador en una pose fija sin la guarda de la terraza (lo usa el trailer: cada toma arranca igual).</summary>
        public void PlaceAt(Vector3 position, float yaw)
        {
            guardUntil = -1f;
            Place(position, yaw);
            NoteNexus(false);
        }

        /// <summary>
        /// mpbarrido25: el nexo de este jugador. En una sala cada uno aparece corrido según su id (antes todos en el mismo punto: en VR el cuerpo
        /// del otro tapaba la vista); sin red, el de siempre.
        /// </summary>
        private static Vector3 NexusHere() =>
            Net.NetSession.InRoom ? SpawnRules.NexusFor(Core.PlayerRegistry.LocalOwnerId) : SpawnRules.Nexus;

        private void NoteNexus(bool atNexus)
        {
            NexusPlacedAs = atNexus ? (Net.NetSession.InRoom ? Core.PlayerRegistry.LocalOwnerId : 0) : -1;
            NexusPlacedAt = transform.position;
        }

        /// <summary>inicio27: deja al jugador en su lugar del nexo de la sala (o el de siempre, sin red), sin la guarda de la terraza ni avisos.</summary>
        public void PlaceAtNexus()
        {
            guardUntil = -1f;
            Place(NexusHere(), SpawnRules.NexusYaw);
            NoteNexus(true);
        }

        private void Place(Vector3 position, float yaw)
        {
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            if (body == null) body = GetComponent<Rigidbody>();
            if (movement == null) movement = GetComponent<PlayerMovement>();
            if (movement != null) movement.Hold(false); // un cuerpo cinematico no acepta velocidades
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = position;
            body.rotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
            Physics.SyncTransforms();
            Rendering.AppSpaceWarp.NotifyCameraCut(); // spacewarp: la cámara saltó (Application SpaceWarp se apaga un par de cuadros)
            if (PlatformDetector.IsVR) SettleHead(position);
        }

        /// <summary>
        /// VR: recentra el visor y pone la CABEZA (no el origen del rig) en el punto de aparicion: si el jugador se movio de verdad
        /// entre ponerse el casco y empezar, el origen del rig quedaba a un costado y podia caer fuera de la torre.
        /// </summary>
        private void SettleHead(Vector3 position)
        {
            spawnPoint = position;
            settleUntil = Time.unscaledTime + SettleSeconds;
            originUpdated = false;
            hasLastHead = false;
            SubscribeTracking(true); // el subsistema XR puede haber nacido despues de OnEnable
            foreach (XRInputSubsystem subsystem in xrSubsystems) subsystem.TryRecenter();
            if (head == null) head = Camera.main;
            if (head != null) PlaceHead(position, head.transform.position);
        }
    }
}
