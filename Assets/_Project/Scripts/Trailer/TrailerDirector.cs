using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.Player;
using SpellSimulator.Player.Spectator;
using SpellSimulator.UI;

namespace SpellSimulator.Trailer
{
    /// <summary>
    /// Corre UNA toma del trailer en Play (Docs/TRAILER_PLAN.md): cierra el menú, arma los actores, pone la cámara (una toma del modo
    /// espectador o un recorrido entre poses) y cuenta el tiempo. El grabador (Editor/Trailer/TrailerRecorder) la lanza, graba desde
    /// <see cref="RecordFrom"/> hasta <see cref="Done"/> y la termina con <see cref="Stop"/>. Corre después del espectador
    /// (orden 10010) para que el recorrido de cámara mande.
    /// </summary>
    [DefaultExecutionOrder(10010)]
    public sealed class TrailerDirector : MonoBehaviour
    {
        public static TrailerDirector Current { get; private set; }

        public TrailerShot Shot { get; private set; }
        /// <summary>Tiempo de juego desde que arrancó la toma.</summary>
        public float Elapsed { get; private set; }
        /// <summary>Desde acá se graba (tras el preroll).</summary>
        public float RecordFrom => Shot != null ? Mathf.Max(0f, Shot.preroll) : 0f;
        public bool Done => Shot != null && Elapsed >= RecordFrom + Mathf.Max(0.1f, Shot.seconds);
        public IReadOnlyList<TrailerActor> Actors => actors;
        public Vector3 Anchor { get; private set; }

        private readonly List<TrailerActor> actors = new List<TrailerActor>();
        private readonly List<float> keyTimes = new List<float>();
        private readonly List<Vector3> keyPositions = new List<Vector3>();
        private readonly List<Quaternion> keyRotations = new List<Quaternion>();
        private bool path;
        private bool enteredSpectator;
        private bool savedOverlay = true;
        private Camera cam;
        private TrailerStableCamera stable;

        /// <summary>Toma de VR sin visor: el rig de VR se simuló (la entrada grabada lo mueve) y filma la cámara estabilizada.</summary>
        public bool SimulatedVr { get; private set; }
        public TrailerStableCamera StableCamera => stable;
        /// <summary>Primer choque de la cámara con algo de la escena mientras se grababa (o null): el grabador marca la toma como FAIL.</summary>
        public string CameraHit => clearance.Hit;
        private readonly TrailerClearanceProbe clearance = new TrailerClearanceProbe();

        /// <summary>Arranca una toma (Play Mode). Si ya había una, la termina.</summary>
        public static TrailerDirector Run(TrailerShot shot)
        {
            if (Current != null) Current.Stop();
            var go = new GameObject("TrailerDirector");
            var director = go.AddComponent<TrailerDirector>();
            director.Begin(shot ?? new TrailerShot());
            return director;
        }

        private void Begin(TrailerShot shot)
        {
            Current = this;
            Shot = shot;
            MainMenu menu = MainMenu.Instance;
            if (MainMenu.IsActive && menu != null) menu.EnterSandbox();

            IPlayerContext local = PlayerRegistry.Local;
            Vector3 origin = shot.anchor == "world" || local == null || local.Root == null ? Vector3.zero : local.Root.position;
            Anchor = origin + TrailerMath.Vec(shot.offset);

            var specs = shot.actors ?? new TrailerActorSpec[0];
            for (int i = 0; i < specs.Length; i++)
                actors.Add(TrailerActor.Create(specs[i], TrailerActor.FirstOwnerId + i, Anchor, transform));

            bool vr = shot.camera != null && shot.camera.mode == "vr";
            if (vr && !HeadsetRunning()) SimulateVr();
            if (shot.camera != null && (shot.camera.mode == "player" || vr)) PlacePlayer(shot);
            SetupCamera(shot.camera ?? new TrailerCameraSpec());
            clearance.Begin(transform);
            Debug.Log($"[Trailer] toma «{shot.id}»: {actors.Count} actores, cámara {shot.camera?.mode}/{shot.camera?.shot}, {shot.seconds:0.0} s");
        }

        /// <summary>Toma con la cámara del jugador: sin tutorial (barreras y guías apagadas) y en la pose de los datos.</summary>
        private void PlacePlayer(TrailerShot shot)
        {
            World.TowerTutorial tutorial = World.TowerTutorial.Instance;
            if (tutorial != null) tutorial.Skip();
            var spawn = FindFirstObjectByType<PlayerSpawn>();
            if (spawn != null && shot.playerStart != null && shot.playerStart.Length >= 2)
            {
                var movement = spawn.GetComponent<PlayerMovement>();
                Vector3 p = TrailerActor.GroundBelow(Anchor + TrailerMath.Vec(shot.playerStart), movement != null ? movement.FeetOffset : 0.85f);
                spawn.PlaceAt(p, shot.playerYaw);
            }
            var look = FindFirstObjectByType<PlayerLook>();
            if (look != null) look.ResetPitch();
        }

        /// <summary>Hay un visor de verdad (XR inicializado, p. ej. por Link): se graba con él y no se toca la cabeza.</summary>
        private static bool HeadsetRunning()
        {
            var xr = UnityEngine.XR.Management.XRGeneralSettings.Instance;
            return xr != null && xr.Manager != null && xr.Manager.isInitializationComplete;
        }

        /// <summary>Prende el rig de VR sin visor; la cabeza deja de seguir al visor (la mueve la entrada grabada).</summary>
        private void SimulateVr()
        {
            SimulatedVr = PlatformDetector.SimulateVrForHarness();
            if (SimulatedVr)
            {
                var interactor = FindFirstObjectByType<PlayerInteractor>();
                if (interactor != null) interactor.EnsureVrForHarness();
            }
            Camera head = SimulatedVr ? Camera.main : null;
            if (head == null) return;
            foreach (Behaviour b in head.GetComponents<Behaviour>())
                if (b != null && b.GetType().Name == "TrackedPoseDriver") b.enabled = false;
            head.transform.localPosition = new Vector3(0f, VrStandingEye, 0f);
            head.transform.localRotation = Quaternion.identity;
        }

        /// <summary>Altura de la cabeza (m) sobre el piso del rig hasta que llega el primer cuadro grabado.</summary>
        private const float VrStandingEye = 1.62f;

        private void SetupCamera(TrailerCameraSpec spec)
        {
            if (spec.mode == "player") return; // la cámara del jugador, tal cual (con HUD)
            if (spec.mode == "vr")
            {
                // Grabando con el visor puesto se ve lo del visor; reproduciendo sin visor, la cámara estabilizada.
                if (SimulatedVr) stable = TrailerStableCamera.Create(Camera.main, spec.fov, transform);
                return;
            }
            SpectatorCamera spectator = SpectatorCamera.Instance;
            enteredSpectator = spectator != null && spectator.Enter();
            cam = Camera.main;
            if (enteredSpectator) { savedOverlay = spectator.Overlay; spectator.Overlay = false; }
            if (spec.mode == "orbit")
            {
                orbit = spec;
                orbitCenter = Anchor + TrailerMath.Vec(spec.center);
                if (enteredSpectator) spectator.SetShot(SpectatorShot.Free, int.MinValue, 0f);
            }
            else if (spec.mode == "path" && spec.keys != null && spec.keys.Length > 0)
            {
                path = true;
                for (int i = 0; i < spec.keys.Length; i++)
                {
                    keyTimes.Add(spec.keys[i].t);
                    keyPositions.Add(Anchor + TrailerMath.Vec(spec.keys[i].position));
                    keyRotations.Add(Quaternion.Euler(TrailerMath.Vec(spec.keys[i].euler)));
                }
                if (enteredSpectator) spectator.SetShot(SpectatorShot.Free, int.MinValue, 0f);
            }
            else if (enteredSpectator)
            {
                SpectatorShot shot = spec.mode == "actor" ? SpectatorShot.FirstPerson : ParseShot(spec.shot);
                int owner = spec.actor >= 0 && spec.actor < actors.Count ? actors[spec.actor].OwnerId : int.MinValue;
                if (spec.mode == "actor" && owner != int.MinValue) actors[spec.actor].FirstPersonView = true;
                spectator.SetShot(shot, owner, 0f);
                spectator.SetDirector(spec.director);
            }
            // Más cerrado que el del juego: se ve más cinematográfico (pedido de Tamara, 2026-12-09).
            fov = spec.fov > 1f ? spec.fov : DefaultFov;
            if (cam != null) { savedFov = cam.fieldOfView; cam.fieldOfView = fov; }
            if (path) ApplyPath();
            if (orbit != null) ApplyOrbit();
        }

        /// <summary>FOV vertical de las tomas que no lo dicen (grados).</summary>
        public const float DefaultFov = 36f;
        private float fov, savedFov = -1f;
        private TrailerCameraSpec orbit;
        private Vector3 orbitCenter;

        private void ApplyOrbit()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null || Shot == null) return;
            float u = Mathf.Clamp01((Elapsed - RecordFrom) / Mathf.Max(0.1f, Shot.seconds));
            float angle = Mathf.Lerp(orbit.from, orbit.to, TrailerMath.Ease(u));
            Pose p = TrailerMath.Orbit(orbitCenter, orbit.radius, orbit.height, angle, orbit.lookHeight);
            cam.transform.SetPositionAndRotation(p.position, p.rotation);
        }

        private static SpectatorShot ParseShot(string name)
        {
            if (!string.IsNullOrEmpty(name) && System.Enum.TryParse(name, true, out SpectatorShot s)) return s;
            return SpectatorShot.Aerial;
        }

        private void Update() => Elapsed += Time.deltaTime;

        private void LateUpdate()
        {
            if (path) ApplyPath();
            if (orbit != null) ApplyOrbit();
            if (cam != null && fov > 1f) cam.fieldOfView = fov; // el espectador puede tocarlo
            if (Shot != null && Elapsed >= RecordFrom)
            {
                Camera shooting = stable != null && stable.Camera != null ? stable.Camera : cam != null ? cam : Camera.main;
                if (shooting != null) clearance.Tick(shooting.transform.position, Elapsed - RecordFrom);
            }
        }

        private void ApplyPath()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            Pose p = TrailerMath.CameraAt(keyTimes, keyPositions, keyRotations, Elapsed - RecordFrom);
            cam.transform.SetPositionAndRotation(p.position, p.rotation);
        }

        /// <summary>Termina la toma: borra los actores y sale del modo espectador.</summary>
        public void Stop()
        {
            for (int i = 0; i < actors.Count; i++) if (actors[i] != null) Destroy(actors[i].gameObject);
            actors.Clear();
            if (enteredSpectator && SpectatorCamera.Instance != null)
            {
                SpectatorCamera.Instance.Overlay = savedOverlay;
                SpectatorCamera.Instance.Exit();
            }
            enteredSpectator = false;
            if (cam != null && savedFov > 1f) cam.fieldOfView = savedFov;
            if (Current == this) Current = null;
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }
    }
}
