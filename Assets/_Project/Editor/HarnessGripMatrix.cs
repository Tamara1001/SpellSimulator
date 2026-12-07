using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using SpellSimulator.Player;
using SpellSimulator.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Matriz de agarre (pedido de Tamara 2026-12-07): en Play, para cada modo (PC, VR con mandos simulados, VR con manos
    /// rastreadas simuladas) agarra cada item tipico (lapiz, plumas, pinceles, lienzo, libreta, tintero, sello, libro, caja, roca y
    /// un objeto lejano), mide si lo agarra, a que distancia queda de la mano, hacia donde apunta la punta, si se mete en la
    /// camara o el cuerpo y si sale volando al agarrar o al soltar, y saca dos capturas (vista del jugador y costado).
    /// Uso: menu SpellSimulator/Harness/Run Grip Matrix (o HarnessGripMatrix.Run()) y leer Logs/agarre/grip.txt (DONE al final);
    /// capturas en Docs/Capturas/agarre/. Solo PRUEBA: no arregla nada.
    /// Limites: los mandos no tienen grip simulado (el agarre va por PlayerInteractor.GrabItem, como el resto del Harness; lo que
    /// si se mide es si el rayo del mando encuentra el objeto); con manos el puño y el pellizco recorren la cadena real
    /// (VrHandInput.Feed -> PlayerInputReader -> PlayerInteractor), con poses sinteticas y el componente apagado (sin XR Hands).
    /// </summary>
    public static class HarnessGripMatrix
    {
        private const string FlagKey = "HarnessGripMatrix.Active";
        private const string LogName = "grip.txt";
        private static string LogDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "agarre"));
        private static string ShotDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "Capturas", "agarre"));

        private enum Mode { Pc, VrMandos, VrManos }

        private sealed class ItemSpec
        {
            public string Id, Label;
            public System.Func<GameObject, bool> Match;
            public bool Far;
        }

        private static IEnumerator routine;
        private static int lastFrame = -1;
        private static readonly StringBuilder log = new StringBuilder();

        // Manos simuladas: pose actual de cada mano (espacio del rig) que se le pasa a VrHandInput cada cuadro.
        private static VrHandInput hands;
        private static bool feeding;
        private static HandSample poseL, poseR;
        private static Transform headT;

        [MenuItem("SpellSimulator/Harness/Run Grip Matrix")]
        public static void Run()
        {
            Directory.CreateDirectory(LogDir);
            Directory.CreateDirectory(ShotDir);
            File.WriteAllText(Path.Combine(LogDir, LogName), "RUNNING");
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Pradera.unity");
            SessionState.SetBool(FlagKey, true);
            EditorApplication.isPlaying = true;
        }

        [InitializeOnLoadMethod]
        private static void Hook() => EditorApplication.update += Tick;

        private static void Tick()
        {
            if (!SessionState.GetBool(FlagKey, false)) return;
            if (!EditorApplication.isPlaying) { routine = null; feeding = false; return; }
            if (Time.frameCount == lastFrame) return;
            lastFrame = Time.frameCount;
            if (feeding) FeedHands();
            if (routine == null) { log.Clear(); routine = Main(); }
            bool more;
            try { more = routine.MoveNext(); }
            catch (System.Exception e)
            {
                Line("EXCEPCION " + e.GetType().Name + ": " + e.Message + " | " + e.StackTrace.Split('\n')[0]);
                more = false;
            }
            if (more) return;
            File.WriteAllText(Path.Combine(LogDir, LogName), log + "DONE\n");
            SessionState.SetBool(FlagKey, false);
            routine = null;
            feeding = false;
            EditorApplication.isPlaying = false;
        }

        private static void Line(string s)
        {
            log.Append(s).Append('\n');
            File.WriteAllText(Path.Combine(LogDir, LogName), log + "RUNNING\n");
        }

        private static IEnumerator Wait(int frames)
        {
            for (int i = 0; i < frames; i++) yield return null;
        }

        // ---------------------------------------------------------------- items

        private static bool NameHas(GameObject go, params string[] parts)
        {
            string n = go.name.ToLowerInvariant();
            foreach (string p in parts) if (n.Contains(p)) return true;
            return false;
        }

        private static bool IsBook(GameObject go) =>
            NameHas(go, "book", "libro") && !NameHas(go, "notebook", "libreta", "shelf", "estante") && go.GetComponent<Rigidbody>() != null;

        private static readonly ItemSpec[] Items =
        {
            new ItemSpec { Id = "lapiz", Label = "Lápiz", Match = g => g.name == "Pencil" && g.GetComponent<PhysicalTool>() != null },
            new ItemSpec { Id = "pluma", Label = "Pluma fina", Match = g => g.name == "Pen" && g.GetComponent<PhysicalTool>() != null },
            new ItemSpec { Id = "pincel", Label = "Pincel", Match = g => g.name == "Brush" && g.GetComponent<PhysicalTool>() != null },
            new ItemSpec { Id = "brocha", Label = "Brocha", Match = g => g.name == "BigBrush" && g.GetComponent<PhysicalTool>() != null },
            new ItemSpec { Id = "lienzo", Label = "Lienzo fino", Match = g => g.GetComponent<PhysicalCanvas>() != null && g.GetComponent<NotebookPages>() == null
                && !NameHas(g, "notebook", "libreta") && !ObjectMover.PrefersRemote(g.GetComponent<Rigidbody>()) },
            new ItemSpec { Id = "libreta", Label = "Libreta", Match = g => g.GetComponent<NotebookPages>() != null || (g.GetComponent<PhysicalCanvas>() != null && NameHas(g, "notebook", "libreta")) },
            new ItemSpec { Id = "tintero", Label = "Frasco de tinta", Match = g => g.TryGetComponent(out Inkwell w) && w.Portable },
            new ItemSpec { Id = "sello", Label = "Sello", Match = g => g.GetComponent<Stamp>() != null },
            new ItemSpec { Id = "libro", Label = "Libro", Match = IsBook },
            new ItemSpec { Id = "caja", Label = "Caja", Match = g => g.TryGetComponent(out Movable m) && m.CanLift && NameHas(g, "box", "caja", "crate") },
            new ItemSpec { Id = "roca", Label = "Roca", Match = g => g.TryGetComponent(out Movable m) && m.CanLift && NameHas(g, "rock", "roca", "piedra", "stone", "boulder") },
            new ItemSpec { Id = "lejos", Label = "Caja lejana (a distancia)", Far = true, Match = g => g.TryGetComponent(out Movable m) && m.CanLift && NameHas(g, "box", "caja", "crate") },
        };

        private static GameObject Find(ItemSpec spec, Vector3 near)
        {
            GameObject best = null;
            float bestD = float.MaxValue;
            foreach (Rigidbody rb in Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
            {
                GameObject g = rb.gameObject;
                if (!g.activeInHierarchy || g.GetComponentInParent<PlayerInteractor>() != null) continue;
                if (g.TryGetComponent(out PhysicalCanvas c) && (c.Docked || c.IsHeld)) continue;
                if (!spec.Match(g)) continue;
                float d = (g.transform.position - near).sqrMagnitude;
                if (d < bestD) { bestD = d; best = g; }
            }
            if (best != null || spec.Id != "libro") return best;
            // Sin libro suelto: el grimorio (se aclara en el log).
            var grim = Object.FindFirstObjectByType<SpellSimulator.Learning.GrimoireGrab>();
            return grim != null ? grim.gameObject : null;
        }

        private static bool TryBounds(GameObject go, out Bounds b)
        {
            b = default;
            bool any = false;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
                if (any) b.Encapsulate(r.bounds); else { b = r.bounds; any = true; }
            }
            return any;
        }

        // ---------------------------------------------------------------- principal

        private static IEnumerator Main()
        {
            Line("# Matriz de agarre " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            Line("modo\titem\tobjeto\tagarra\tmano_cm\tpunta\tcamara_cm\tcuerpo\tvel_agarre\tvel_suelta\tdesplaz_suelta\tnotas");
            for (int i = 0; i < 90; i++)
            {
                if (GameObject.Find("Player") != null && i > 60) break;
                yield return null;
            }
            var menu = SpellSimulator.UI.MainMenu.Instance;
            if (menu != null && SpellSimulator.UI.MainMenu.IsActive) menu.EnterSandbox();
            yield return Wait(150);

            var player = GameObject.Find("Player");
            var interactor = player != null ? player.GetComponent<PlayerInteractor>() : null;
            if (interactor == null) { Line("FALTA Player/PlayerInteractor"); yield break; }
            interactor.ClearHands();
            yield return Wait(10);

            foreach (Mode mode in new[] { Mode.Pc, Mode.VrMandos, Mode.VrManos })
            {
                if (mode == Mode.VrMandos)
                {
                    if (!PlatformDetector.SimulateVrForHarness()) { Line("VR: no se pudo simular el rig"); yield break; }
                    yield return Wait(3);
                    SetupVrHead();
                    yield return Wait(10);
                }
                if (mode == Mode.VrManos)
                {
                    interactor.ClearHands();
                    if (!StartHands()) { Line("VR manos: no hay VrHandInput en el rig"); yield break; }
                    yield return Wait(30);
                }
                foreach (ItemSpec spec in Items)
                {
                    IEnumerator one = Case(mode, spec, interactor);
                    while (one.MoveNext()) yield return null;
                }
            }
        }

        private static void SetupVrHead()
        {
            Camera head = Camera.main;
            if (head == null) return;
            headT = head.transform;
            foreach (var b in head.GetComponents<Behaviour>()) if (b != null && b.GetType().Name == "TrackedPoseDriver") b.enabled = false;
            headT.localPosition = new Vector3(0f, 1.62f, 0f);
            headT.localRotation = Quaternion.identity;
            foreach (Transform c in Controllers())
                if (c != null) foreach (var b in c.GetComponents<Behaviour>()) if (b != null && b.GetType().Name == "TrackedPoseDriver") b.enabled = false;
        }

        private static Transform[] Controllers()
        {
            var interactor = Object.FindFirstObjectByType<PlayerInteractor>();
            if (interactor == null) return new Transform[2];
            var so = new SerializedObject(interactor);
            return new[]
            {
                so.FindProperty("vrLeftController").objectReferenceValue as Transform,
                so.FindProperty("vrRightController").objectReferenceValue as Transform,
            };
        }

        private static IEnumerator Case(Mode mode, ItemSpec spec, PlayerInteractor interactor)
        {
            string modeId = mode == Mode.Pc ? "pc" : mode == Mode.VrMandos ? "vr-mandos" : "vr-manos";
            Camera cam = Camera.main;
            if (cam == null) { Line(modeId + "\t" + spec.Id + "\t-\tSIN CAMARA"); yield break; }
            Transform ct = cam.transform;
            GameObject item = Find(spec, ct.position);
            if (item == null) { Line(modeId + "\t" + spec.Id + "\t-\tNO HAY OBJETO EN LA ESCENA"); yield break; }
            Rigidbody rb = item.GetComponentInParent<Rigidbody>();
            var notes = new List<string>();

            // Pedestal y objeto delante (cerca: 0,45 m y 0,5 m abajo de los ojos; lejos: 3 m).
            Vector3 flat = Vector3.ProjectOnPlane(ct.forward, Vector3.up);
            if (flat.sqrMagnitude < 1e-4f) flat = Vector3.ProjectOnPlane(ct.up, Vector3.up);
            flat.Normalize();
            float dist = spec.Far ? 3f : 0.45f;
            Vector3 top = ct.position + flat * dist + Vector3.down * (spec.Far ? 0.9f : 0.5f);
            var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pedestal.name = "HarnessGripPedestal";
            pedestal.transform.position = top + Vector3.down * 0.03f;
            pedestal.transform.localScale = new Vector3(0.7f, 0.06f, 0.7f);
            Physics.SyncTransforms();
            float lift = TryBounds(item, out Bounds b0) ? b0.extents.y + 0.01f : 0.1f;
            Quaternion rest = Quaternion.LookRotation(flat, Vector3.up);
            if (rb != null && !rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.position = top + Vector3.up * lift;
                rb.rotation = rest;
            }
            item.transform.SetPositionAndRotation(top + Vector3.up * lift, rest);
            Physics.SyncTransforms();
            yield return Wait(15);

            // ---- agarrar
            Transform[] ctrls = mode == Mode.Pc ? null : Controllers();
            Transform hand = ctrls != null ? ctrls[1] : null;
            bool viaRay = false, realChain = false;
            if (mode == Mode.VrMandos && hand != null)
            {
                // Mano encima del objeto, apuntando hacia adelante (pose natural): ¿el rayo lo encuentra?
                Vector3 c = TryBounds(item, out Bounds bb) ? bb.center : item.transform.position;
                hand.position = spec.Far ? ct.position + ct.right * 0.2f + Vector3.down * 0.3f : c + Vector3.up * 0.06f - flat * 0.05f;
                hand.rotation = Quaternion.LookRotation(flat, Vector3.up);
                yield return Wait(3);
                bool naturalHover = Hovers(interactor, item);
                // Apuntando el rayo justo al objeto.
                Vector3 d = (c - hand.position).normalized;
                hand.rotation = Quaternion.LookRotation(d, Vector3.up);
                Ray ray = interactor.VrPointerRay(true);
                hand.rotation = Quaternion.FromToRotation(ray.direction, d) * hand.rotation;
                yield return Wait(3);
                viaRay = Hovers(interactor, item);
                notes.Add("rayo pose natural: " + (naturalHover ? "sí" : "NO") + ", apuntando: " + (viaRay ? "sí" : "NO"));
                interactor.GrabItem(item);
            }
            else if (mode == Mode.VrManos)
            {
                Vector3 c = TryBounds(item, out Bounds bb) ? bb.center : item.transform.position;
                Vector3 rigC = hands.Rig.InverseTransformPoint(c);
                Vector3 headL = hands.Rig.InverseTransformPoint(headT.position);
                Vector3 fwd = (rigC - headL); fwd.y = 0f; fwd.Normalize();
                if (spec.Far)
                {
                    // Mano a la altura del pecho apuntando al objeto lejano, puño.
                    Vector3 palm = headL + new Vector3(0f, -0.35f, 0f) + fwd * 0.3f + Vector3.Cross(Vector3.up, fwd) * 0.15f;
                    Quaternion r = Quaternion.LookRotation((rigC - palm).normalized, Vector3.up);
                    poseR = Place(Open(true), r, palm);
                    yield return Wait(8);
                    poseR = Place(Fist(true), r, palm);
                }
                else
                {
                    // Palma justo encima, dedos hacia adelante; despues puño.
                    Quaternion r = Quaternion.LookRotation(fwd, Vector3.up);
                    Vector3 palm = rigC + Vector3.up * (lift * 0.5f + 0.03f);
                    poseR = Place(Open(true), r, palm);
                    yield return Wait(8);
                    Collider near = hands.Get(true).Near;
                    notes.Add("mano cerca detecta: " + (near == null ? "NADA" : near.transform.IsChildOf(item.transform) || item.transform.IsChildOf(near.transform) || near.attachedRigidbody == rb ? "sí" : near.name));
                    poseR = Place(Fist(true), r, palm);
                }
                yield return Wait(6);
                realChain = Holds(interactor, item, rb);
                if (!realChain)
                {
                    notes.Add("puño NO agarró (cadena real); se fuerza con GrabItem");
                    interactor.GrabItem(item);
                }
                else notes.Add("puño agarró (cadena real)");
            }
            else
            {
                if (spec.Far) notes.Add("PC: GrabItem a 3 m");
                interactor.GrabItem(item);
            }

            // Velocidad al agarrar (desde el cuadro 5).
            float grabSpeed = 0f;
            Vector3 prev = item.transform.position;
            for (int i = 0; i < 30; i++)
            {
                yield return null;
                Vector3 now = item.transform.position;
                if (i >= 5 && Time.deltaTime > 0f) grabSpeed = Mathf.Max(grabSpeed, (now - prev).magnitude / Time.deltaTime);
                prev = now;
            }
            bool held = Holds(interactor, item, rb);
            float handCm = HandDistance(mode, interactor, item, hand) * 100f;
            string tip = TipText(item, ct);
            float camCm = TryBounds(item, out Bounds hb) ? Mathf.Sqrt(hb.SqrDistance(ct.position)) * 100f : -1f;
            bool body = InBody(interactor, hb);

            // Capturas: vista del jugador y costado.
            string baseName = modeId + "-" + spec.Id;
            Vector3 look = held ? hb.center : ct.position + ct.forward;
            HarnessCapture.Capture(Path.Combine(ShotDir, baseName + "-jugador.png"), ct.position, ct.position + ct.forward, 640, 360, cam.fieldOfView);
            Vector3 mid = (ct.position + look) * 0.5f;
            Vector3 side = mid + ct.right * 1.1f + flat * 0.2f + Vector3.up * 0.1f;
            HarnessCapture.Capture(Path.Combine(ShotDir, baseName + "-costado.png"), side, mid, 640, 360, 50f);

            // ---- soltar (manos: abrir la mano = cadena real; los demas: ClearHands)
            Vector3 before = item.transform.position;
            if (mode == Mode.VrManos)
            {
                Quaternion r = HandGestureMath.GripRotation(poseR);
                poseR = Place(Open(true), Quaternion.LookRotation(r * Vector3.forward, Vector3.up), HandGestureMath.Palm(poseR));
                yield return Wait(4);
                if (Holds(interactor, item, rb)) { notes.Add("abrir la mano NO suelta (agarre pegado/herramienta)"); interactor.ClearHands(); }
            }
            else interactor.ClearHands();
            float relSpeed = 0f;
            prev = item.transform.position;
            for (int i = 0; i < 45; i++)
            {
                yield return null;
                Vector3 now = item.transform.position;
                if (Time.deltaTime > 0f) relSpeed = Mathf.Max(relSpeed, (now - prev).magnitude / Time.deltaTime);
                prev = now;
            }
            float moved = Vector3.Distance(before, item.transform.position);

            if (spec.Id == "libro" && item.GetComponent<SpellSimulator.Learning.GrimoireGrab>() != null) notes.Add("no hay libro suelto: se usó el grimorio");
            Line(string.Join("\t", modeId, spec.Id, item.name, held ? "SI" : "NO", handCm.ToString("F0"), tip, camCm.ToString("F0"),
                body ? "SI" : "no", grabSpeed.ToString("F1"), relSpeed.ToString("F1"), moved.ToString("F2"), string.Join("; ", notes)));
            Object.Destroy(pedestal);
            yield return Wait(5);
        }

        private static bool Hovers(PlayerInteractor interactor, GameObject item)
        {
            GameObject h = interactor.HoveredObject;
            return h != null && (h == item || h.transform.IsChildOf(item.transform) || item.transform.IsChildOf(h.transform));
        }

        private static bool Holds(PlayerInteractor interactor, GameObject item, Rigidbody rb)
        {
            if (interactor.MainItem == item || interactor.SecondaryItem == item) return true;
            var mover = interactor.GetComponentInChildren<ObjectMover>();
            if (mover == null) mover = Object.FindFirstObjectByType<ObjectMover>();
            return mover != null && rb != null && mover.HeldBody == rb;
        }

        private static float HandDistance(Mode mode, PlayerInteractor interactor, GameObject item, Transform vrHand)
        {
            if (mode == Mode.Pc)
            {
                var arms = Object.FindFirstObjectByType<VrArmsRig>();
                if (arms == null) return -0.01f;
                bool right = interactor.MainItem == item ? SpellSimulator.Player.PlayerSettings.MainHandRight : false;
                float e = arms.PcGripError(right);
                if (e >= 0f) return e;
                // Arrastre: distancia del puño no disponible; se mide hold izquierdo -> objeto.
                return -0.01f;
            }
            if (vrHand == null || !TryBounds(item, out Bounds b)) return -0.01f;
            return Mathf.Sqrt(b.SqrDistance(vrHand.position));
        }

        /// <summary>Angulo de la punta (raycastOrigin de la herramienta) contra la mirada; vacio si no es herramienta.</summary>
        private static string TipText(GameObject item, Transform cam)
        {
            if (!item.TryGetComponent(out PhysicalTool tool)) return "-";
            var tipT = new SerializedObject(tool).FindProperty("raycastOrigin").objectReferenceValue as Transform;
            Vector3 dir = tipT != null ? tipT.forward : item.transform.forward;
            float fwd = Vector3.Angle(dir, cam.forward);
            float down = Vector3.Angle(dir, Vector3.down);
            return $"{fwd:F0}° mirada/{down:F0}° abajo";
        }

        private static bool InBody(PlayerInteractor interactor, Bounds held)
        {
            foreach (CapsuleCollider c in interactor.GetComponentsInChildren<CapsuleCollider>())
                if (!c.isTrigger && c.bounds.Intersects(held)) return true;
            return false;
        }

        // ---------------------------------------------------------------- manos simuladas

        private static bool StartHands()
        {
            hands = Object.FindFirstObjectByType<VrHandInput>();
            if (hands == null || hands.Rig == null || headT == null) return false;
            hands.enabled = false; // sin XR Hands su Update leeria un subsistema nulo; las poses entran por Feed
            PlatformDetector.HandsActive = true;
            foreach (Transform c in Controllers())
                if (c != null) foreach (var b in c.GetComponents<Behaviour>()) if (b != null && b.GetType().Name == "TrackedPoseDriver") b.enabled = false;
            Vector3 headL = hands.Rig.InverseTransformPoint(headT.position);
            poseL = Place(Open(false), Quaternion.identity, headL + new Vector3(-0.25f, -0.6f, 0.1f));
            poseR = Place(Open(true), Quaternion.identity, headL + new Vector3(0.25f, -0.6f, 0.1f));
            feeding = true;
            return true;
        }

        private static void FeedHands()
        {
            if (hands == null || headT == null) { feeding = false; return; }
            Vector3 headL = hands.Rig.InverseTransformPoint(headT.position);
            Vector3 headF = hands.Rig.InverseTransformDirection(headT.forward);
            hands.Feed(false, poseL, true, headL, headF);
            hands.Feed(true, poseR, true, headL, headF);
            FillJoints(hands.Get(false), poseL);
            FillJoints(hands.Get(true), poseR);
        }

        /// <summary>Articulaciones aproximadas (orden XRHandJointID menos 1) desde la muestra, para que el brazo modelado siga los dedos.</summary>
        private static void FillJoints(VrHandInput.Hand hand, in HandSample s)
        {
            Vector3[] j = hand.Joints;
            if (j == null || j.Length < 26) return;
            j[0] = s.Wrist;
            j[1] = HandGestureMath.Palm(s);
            j[2] = Vector3.Lerp(s.Wrist, s.ThumbTip, 0.25f); j[3] = Vector3.Lerp(s.Wrist, s.ThumbTip, 0.5f);
            j[4] = Vector3.Lerp(s.Wrist, s.ThumbTip, 0.75f); j[5] = s.ThumbTip;
            Finger(j, 6, s.Wrist, s.IndexKnuckle, s.IndexTip);
            Finger(j, 11, s.Wrist, s.MiddleKnuckle, s.MiddleTip);
            Finger(j, 16, s.Wrist, s.RingKnuckle, s.RingTip);
            Finger(j, 21, s.Wrist, s.LittleKnuckle, s.LittleTip);
        }

        private static void Finger(Vector3[] j, int i, Vector3 wrist, Vector3 knuckle, Vector3 tip)
        {
            j[i] = Vector3.Lerp(wrist, knuckle, 0.5f);
            j[i + 1] = knuckle;
            j[i + 2] = Vector3.Lerp(knuckle, tip, 0.4f);
            j[i + 3] = Vector3.Lerp(knuckle, tip, 0.75f);
            j[i + 4] = tip;
        }

        // Mano abierta, palma abajo, dedos +Z (igual que HarnessVrHands).
        private static HandSample Open(bool right)
        {
            float m = right ? 1f : -1f;
            return new HandSample
            {
                Wrist = Vector3.zero,
                IndexKnuckle = new Vector3(-0.025f * m, 0f, 0.09f), MiddleKnuckle = new Vector3(0f, 0f, 0.09f),
                RingKnuckle = new Vector3(0.02f * m, 0f, 0.085f), LittleKnuckle = new Vector3(0.04f * m, 0f, 0.075f),
                ThumbTip = new Vector3(-0.09f * m, 0f, 0.07f), IndexTip = new Vector3(-0.03f * m, 0f, 0.18f),
                MiddleTip = new Vector3(0f, 0f, 0.19f), RingTip = new Vector3(0.025f * m, 0f, 0.175f),
                LittleTip = new Vector3(0.055f * m, 0f, 0.145f),
            };
        }

        private static HandSample Fist(bool right)
        {
            float m = right ? 1f : -1f;
            HandSample s = Open(right);
            s.IndexTip = new Vector3(-0.025f * m, -0.02f, 0.07f);
            s.MiddleTip = new Vector3(0f, -0.02f, 0.065f);
            s.RingTip = new Vector3(0.02f * m, -0.02f, 0.06f);
            s.LittleTip = new Vector3(0.035f * m, -0.02f, 0.055f);
            s.ThumbTip = new Vector3(-0.025f * m, -0.02f, 0.075f);
            return s;
        }

        /// <summary>Gira la muestra con <paramref name="r"/> y la lleva para que la palma quede en <paramref name="palm"/> (espacio del rig).</summary>
        private static HandSample Place(HandSample s, Quaternion r, Vector3 palm)
        {
            Vector3 p0 = HandGestureMath.Palm(s);
            Vector3 T(Vector3 v) => r * (v - p0) + palm;
            s.Wrist = T(s.Wrist); s.ThumbTip = T(s.ThumbTip); s.IndexTip = T(s.IndexTip); s.MiddleTip = T(s.MiddleTip);
            s.RingTip = T(s.RingTip); s.LittleTip = T(s.LittleTip); s.IndexKnuckle = T(s.IndexKnuckle);
            s.MiddleKnuckle = T(s.MiddleKnuckle); s.RingKnuckle = T(s.RingKnuckle); s.LittleKnuckle = T(s.LittleKnuckle);
            s.MiddleMid = T(s.MiddleMid);
            return s;
        }
    }
}
