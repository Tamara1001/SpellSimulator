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
        private Vector3 lastHead;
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
            if (originUpdated && hasLastHead)
            {
                originUpdated = false;
                // El mundo no se mueve: la cabeza vuelve al lugar donde estaba antes del recentrado (se corre el rig; el cuerpo queda).
                ShiftRig(lastHead, headPosition);
                headPosition = head.transform.position;
            }
            lastHead = headPosition;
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
        }

        private Unity.XR.CoreUtils.XROrigin rig;

        private void FixedUpdate()
        {
            checkTimer += Time.fixedDeltaTime;
            if (checkTimer < CheckPeriod) return;
            checkTimer = 0f;
            if (SpawnRules.FellOut(body.position.y)) Respawn();
        }

        /// <summary>Empieza la partida: en la terraza (tutorial) o en el nexo (salteado).</summary>
        public void Begin(bool skipTutorial)
        {
            Vector3 position = SpawnRules.Start(skipTutorial, out float yaw);
            Place(position, yaw);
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
        }

        /// <summary>
        /// VR: ubica al jugador en el nexo y lo deja quieto (sin gravedad ni movimiento) mientras elige en el menu.
        /// <see cref="Begin"/> y <see cref="Respawn"/> lo liberan.
        /// </summary>
        public void HoldAtNexus()
        {
            Place(SpawnRules.Nexus, SpawnRules.NexusYaw);
            if (movement != null) movement.Hold(true);
        }

        /// <summary>Reaparicion: vuelve al nexo.</summary>
        public void Respawn()
        {
            Place(SpawnRules.Nexus, SpawnRules.NexusYaw);
            Debug.Log("[Spawn] el jugador reaparece en el nexo", this);
            Respawned?.Invoke(this);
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
