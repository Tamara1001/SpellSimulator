using System.Collections;
using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.Player;
using SpellSimulator.Player.Spectator;
using SpellSimulator.Trailer;

namespace SpellSimulator.EditorTools.Trailer
{
    /// <summary>
    /// Smoke del trailer (Docs/TRAILER_PLAN.md): una toma mínima con un actor que dibuja fuego y lanza. Revisa que el actor se registre
    /// como jugador no local (lo ve el espectador), que tenga cuerpo, lienzo y trazos, que el hechizo salga activo y que al terminar se
    /// borre todo y se salga del modo espectador. Lo corre HarnessPlaySmoke.
    /// </summary>
    public static class HarnessTrailer
    {
        private const int MaxFrames = 900;

        public static IEnumerator Run(System.Action<bool, string> check)
        {
            var shot = new TrailerShot
            {
                id = "smoke",
                seconds = 1f,
                preroll = 0f,
                anchor = "world",
                offset = new[] { -6f, 0f, -33f },
                camera = new TrailerCameraSpec { mode = "spectator", shot = "Group" },
                actors = new[]
                {
                    new TrailerActorSpec
                    {
                        name = "Smoke",
                        look = new[] { 1, 1, 1, 1, 1, 1 },
                        actions = new[]
                        {
                            new TrailerActionSpec { type = "draw", sigil = "fire", seconds = 0.4f,
                                signs = new[] { new TrailerSignSpec { id = "column", angle = 270f }, new TrailerSignSpec { id = "column", angle = 90f } } },
                            new TrailerActionSpec { type = "cast" },
                        },
                    },
                },
            };
            int before = PlayerRegistry.Count;
            TrailerDirector director = TrailerDirector.Run(shot);
            TrailerActor actor = director.Actors.Count > 0 ? director.Actors[0] : null;
            yield return null;
            bool registered = actor != null && PlayerRegistry.ById(actor.OwnerId) == (IPlayerContext)actor && !actor.IsLocal;
            bool body = actor != null && actor.transform.Find("CuerpoRemoto") != null && actor.transform.Find("CuerpoRemoto").childCount > 0;
            check(registered && body && actor.Canvas != null,
                $"trailer: el actor se registra como jugador no local, con cuerpo y lienzo (registrado {registered}, cuerpo {body}, lienzo {actor != null && actor.Canvas != null})");
            if (actor == null) { director.Stop(); yield break; }

            int frames = 0;
            while (actor.Casts == 0 && frames++ < MaxFrames) yield return null;
            int strokes = actor.Canvas != null ? actor.Canvas.Session.Strokes.Count : 0;
            check(actor.Casts == 1 && actor.LastCastValid == 1 && strokes >= 3,
                $"trailer: el actor dibuja el sello y lanza un hechizo activo ({strokes} trazos, {actor.Casts} lanzamientos, válido {actor.LastCastValid}, {frames} cuadros)");
            check(SpectatorState.Active && SpectatorCamera.Instance != null && !SpectatorCamera.Instance.Overlay,
                "trailer: la toma entra al modo espectador sin el cartel de ayuda");

            director.Stop();
            yield return null;
            yield return null;
            check(PlayerRegistry.Count == before && !SpectatorState.Active && GameObject.Find("Trailer_Smoke") == null,
                $"trailer: al terminar se borran los actores y sale del espectador (jugadores {PlayerRegistry.Count}/{before}, espectador {SpectatorState.Active})");
            if (SpectatorCamera.Instance != null) SpectatorCamera.Instance.Overlay = true;

            // Entrada de PC grabada: 30 cuadros con W mueven al jugador hacia adelante y al terminar vuelven los dispositivos reales.
            IPlayerContext local = PlayerRegistry.Local;
            var spawn = Object.FindFirstObjectByType<SpellSimulator.Player.PlayerSpawn>();
            if (local == null || local.Root == null || spawn == null) { check(false, "trailer: entrada de PC: falta el jugador"); yield break; }
            Vector3 start = local.Root.position;
            Quaternion startRot = local.Root.rotation;
            var rec = new PcInputRecording();
            for (int i = 0; i < 30; i++) rec.frames.Add(new PcInputFrame { keys = new[] { (int)UnityEngine.InputSystem.Key.W } });
            int realBefore = 0;
            foreach (var d in UnityEngine.InputSystem.InputSystem.devices) if (d is UnityEngine.InputSystem.Keyboard && d.enabled) realBefore++;
            bool began = TrailerInput.BeginReplay(rec);
            int guard = 0;
            while (TrailerInput.Replaying && guard++ < 120) yield return null;
            for (int i = 0; i < 5; i++) yield return null;
            float moved = Vector3.ProjectOnPlane(local.Root.position - start, Vector3.up).magnitude;
            int fed = TrailerInput.Frames;
            TrailerInput.Stop();
            yield return null;
            int realAfter = 0;
            foreach (var d in UnityEngine.InputSystem.InputSystem.devices) if (d is UnityEngine.InputSystem.Keyboard && d.enabled) realAfter++;
            check(began && moved > 0.3f && realAfter == realBefore,
                $"trailer: la entrada de PC grabada mueve al jugador ({moved:0.00} m en {fed} cuadros) y devuelve los teclados reales ({realAfter}/{realBefore})");
            spawn.PlaceAt(start, startRot.eulerAngles.y);
        }
        /// <summary>
        /// Entrada de VR grabada sobre el rig simulado (parte 5). Va al final del smoke, después de la torre de VR (deja el rig de VR
        /// prendido). Una grabación sintética de 3 s: 1,5 s con mandos y el stick izquierdo adelante (la cabeza inclinada 20°) y 1,5 s
        /// con las manos rastreadas. Revisa que camine, que la cabeza siga lo grabado, que la cámara estabilizada no se incline, que
        /// pase a modo manos y que al terminar no queden mandos virtuales.
        /// </summary>
        public static IEnumerator RunVr(System.Action<bool, string> check)
        {
            var shot = new TrailerShot
            {
                id = "smoke-vr",
                seconds = 4f,
                preroll = 0f,
                anchor = "world",
                offset = new[] { -6f, 0f, -33f },
                camera = new TrailerCameraSpec { mode = "vr", fov = 75f },
                playerStart = new[] { 0f, 0f, 6f },
                playerYaw = 180f,
            };
            TrailerDirector director = TrailerDirector.Run(shot);
            for (int i = 0; i < 5; i++) yield return null;
            Camera stableCam = director.StableCamera != null ? director.StableCamera.Camera : null;
            check(director.SimulatedVr && PlatformDetector.IsVR && stableCam != null && stableCam.depth > (Camera.main != null ? Camera.main.depth : 0f),
                $"trailer VR: sin visor la toma simula el rig y filma una cámara estabilizada encima (simulado {director.SimulatedVr}, cámara {stableCam != null})");
            IPlayerContext local = PlayerRegistry.Local;
            var hands = Object.FindFirstObjectByType<VrHandInput>();
            if (local == null || local.Root == null || hands == null) { check(false, "trailer VR: falta el jugador o VrHandInput"); director.Stop(); yield break; }

            Vector3 headPos = new Vector3(0f, 1.6f, 0f);
            Quaternion headRot = Quaternion.Euler(0f, 0f, 20f);
            var rec = new VrInputRecording();
            for (int i = 0; i < 180; i++)
            {
                bool walk = i < 90;
                var frame = new VrInputFrame
                {
                    t = i / 60f,
                    headPos = headPos,
                    headRot = headRot,
                    anyController = walk,
                    anyHand = !walk,
                    left = Controller(-0.25f, walk ? 1f : 0f, walk),
                    right = Controller(0.25f, 0f, walk),
                    leftHand = Hand(-0.25f, !walk),
                    rightHand = Hand(0.25f, !walk),
                };
                rec.frames.Add(frame);
            }
            Vector3 start = local.Root.position;
            bool began = TrailerVrInput.BeginReplay(rec);
            for (float end = Time.time + 1.3f; Time.time < end;) yield return null;
            float moved = Vector3.ProjectOnPlane(local.Root.position - start, Vector3.up).magnitude;
            Camera head = Camera.main;
            float headErr = head != null ? Vector3.Distance(head.transform.localPosition, headPos) : 99f;
            float headRoll = head != null ? Mathf.DeltaAngle(0f, head.transform.eulerAngles.z) : 0f;
            float camRoll = stableCam != null ? Mathf.DeltaAngle(0f, stableCam.transform.eulerAngles.z) : 99f;
            check(began && moved > 0.3f && headErr < 0.01f,
                $"trailer VR: la entrada grabada camina con el stick izquierdo ({moved:0.00} m) y la cabeza sigue lo grabado (error {headErr * 100f:0.0} cm)");
            check(Mathf.Abs(headRoll) > 15f && Mathf.Abs(camRoll) < 1f,
                $"trailer VR: la cámara estabilizada mantiene el horizonte (cabeza {headRoll:0.0}°, cámara {camRoll:0.0}°)");

            for (float end = Time.time + 1.5f; Time.time < end;) yield return null;
            bool handsOn = PlatformDetector.HandsActive && hands.Get(true).Tracked && hands.Get(false).Tracked;
            TrailerVrInput.Stop();
            director.Stop();
            yield return null;
            int virtualLeft = 0;
            foreach (var d in UnityEngine.InputSystem.InputSystem.devices) if (d.layout == TrailerVrInput.Layout) virtualLeft++;
            check(handsOn && virtualLeft == 0 && !VrHandInput.ReplayOn,
                $"trailer VR: con las manos grabadas pasa a modo manos ({handsOn}) y al terminar no quedan mandos virtuales ({virtualLeft})");
        }

        private static VrControllerFrame Controller(float x, float stickY, bool tracked) => new VrControllerFrame
        {
            stickY = stickY,
            buttons = tracked ? 16 : 0,
            devicePos = new Vector3(x, 1.1f, 0.3f),
            pointerPos = new Vector3(x, 1.1f, 0.3f),
            localPos = new Vector3(x, 1.1f, 0.3f),
            deviceRot = Quaternion.identity,
            pointerRot = Quaternion.identity,
            localRot = Quaternion.identity,
        };

        /// <summary>Una mano abierta quieta (dedos separados hacia adelante), en espacio de rastreo.</summary>
        private static VrHandFrame Hand(float x, bool tracked)
        {
            if (!tracked) return new VrHandFrame { joints = new Vector3[0] };
            var joints = new Vector3[VrHandInput.JointCount];
            for (int j = 0; j < joints.Length; j++)
                joints[j] = new Vector3(x + ((j % 5) - 2) * 0.025f, 1.1f, 0.3f + 0.012f * j);
            return new VrHandFrame { tracked = true, joints = joints };
        }
    }
}
