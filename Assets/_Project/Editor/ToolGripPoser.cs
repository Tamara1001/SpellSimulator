using System.Collections.Generic;
using System.IO;
using SpellSimulator.Player;
using SpellSimulator.World;
using UnityEditor;
using UnityEngine;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// manos-pc: ventana para posar a ojo cómo se toma una herramienta (menú SpellSimulator/Manos/Posar herramienta).
    /// Arma en la escena abierta (sin guardarse) la mano derecha de PC con la herramienta, en el lugar de la primera persona
    /// (cabeza en <see cref="Origin"/>, mirando a +Z). Se mueve y gira la herramienta con los gizmos de siempre (W/E), se cierran los
    /// dedos con los deslizadores y «Guardar pose» escribe en el <see cref="ToolGripPose"/>. Lo mismo por código (MCP):
    /// <see cref="Open"/>, <see cref="SetTool"/>, <see cref="SetCurls"/>, <see cref="Save"/>, <see cref="Capture"/>, <see cref="Teardown"/>.
    /// Ver Docs/HARNESS.md («Posar herramientas»).
    /// </summary>
    public sealed class ToolGripPoser : EditorWindow
    {
        public const string DefaultPosePath = "Assets/_Project/Data/Tools/Agarres/Pluma.asset";
        /// <summary>Cabeza de la primera persona del poseador: arriba de todo, lejos del mapa.</summary>
        public static readonly Vector3 Origin = new Vector3(0f, 120f, 0f);

        private const string RootName = "PoseadorDeAgarre";
        private static ToolGripPose pose;
        private static GameObject root, tool;
        private static VrArmsRig.Arm arm, leftArm;
        private static Vector3 tipLocal = Vector3.forward * 0.07f;
        private static Quaternion tipLocalRot = Quaternion.identity;
        private static readonly float[] curls = new float[VrGripPose.DigitCount];
        private static readonly string[] DigitNames = { "Pulgar", "Índice", "Mayor", "Anular", "Meñique" };

        [MenuItem("SpellSimulator/Manos/Posar herramienta")]
        private static void ShowWindow()
        {
            var window = GetWindow<ToolGripPoser>("Posar herramienta");
            window.minSize = new Vector2(300f, 360f);
            if (pose == null) pose = AssetDatabase.LoadAssetAtPath<ToolGripPose>(DefaultPosePath);
        }

        private void OnEnable() => SceneView.duringSceneGui += DrawGizmos;
        private void OnDisable() => SceneView.duringSceneGui -= DrawGizmos;

        private void OnGUI()
        {
            EditorGUILayout.HelpBox("1) Elegí la pose y «Armar». 2) Seleccioná la herramienta en la escena y movela/girala (W/E). " +
                                    "3) Cerrá los dedos. 4) «Guardar pose». La pose es de la mano derecha; la izquierda usa el espejo.", MessageType.Info);
            pose = (ToolGripPose)EditorGUILayout.ObjectField("Pose", pose, typeof(ToolGripPose), false);
            using (new EditorGUI.DisabledScope(pose == null))
            {
                if (GUILayout.Button(root == null ? "Armar" : "Rearmar (vuelve a lo guardado)")) Debug.Log(Open(pose));
            }
            if (root == null) return;

            EditorGUILayout.Space();
            EditorGUI.BeginChangeCheck();
            for (int digit = 0; digit < curls.Length; digit++)
                curls[digit] = EditorGUILayout.Slider(DigitNames[digit], curls[digit], 0f, 1f);
            if (EditorGUI.EndChangeCheck()) ApplyCurls();

            EditorGUILayout.Space();
            if (GUILayout.Button("Seleccionar herramienta")) Selection.activeGameObject = tool;
            if (GUILayout.Button("Mirar como en primera persona")) LookFirstPerson();
            if (GUILayout.Button("Aplicar muñeca (pcWristPosition/Euler del asset)")) ApplyWrist();
            EditorGUILayout.Space();
            if (GUILayout.Button("Guardar pose", GUILayout.Height(30f))) Debug.Log(Save());
            if (GUILayout.Button("Capturas (frente, costado del pulgar, primera persona)")) Debug.Log(Capture(null));
            if (GUILayout.Button("Cerrar")) Teardown();
        }

        /// <summary>Arma la mano y la herramienta con la pose guardada. Devuelve un renglón para el log.</summary>
        public static string Open(ToolGripPose target, GameObject source = null)
        {
            Teardown();
            pose = target != null ? target : AssetDatabase.LoadAssetAtPath<ToolGripPose>(DefaultPosePath);
            if (pose == null) return "[Poseador] Falta la pose (" + DefaultPosePath + ").";
            GameObject asset = Resources.Load<GameObject>(VrArmsRig.ModelResource);
            if (asset == null || !VrGripBake.Available) return "[Poseador] Falta el modelo de brazos o su pose horneada.";

            root = new GameObject(RootName);
            root.transform.position = Origin;
            GameObject model = Instantiate(asset, root.transform);
            model.name = "Brazos";
            var bones = new Dictionary<string, Transform>();
            foreach (Transform bone in model.GetComponentsInChildren<Transform>(true)) bones[bone.name] = bone;
            arm = new VrArmsRig.Arm(null, true);
            leftArm = new VrArmsRig.Arm(null, false);
            VrGripBake.Apply(bones, false);
            if (!arm.Bind(bones, "R") || !leftArm.Bind(bones, "L")) { Teardown(); return "[Poseador] El esqueleto de manos está incompleto."; }
            VrGripBake.Apply(bones, true);
            arm.CaptureClosed();
            leftArm.CaptureClosed();
            VrGripBake.Apply(bones, false);
            if (model.TryGetComponent(out Animator animator)) animator.enabled = false;
            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
            if (skin != null)
            {
                skin.localBounds = new Bounds(skin.localBounds.center, Vector3.one * 3f);
                Material material = VrArmsRig.SkinMaterial();
                if (material != null) skin.sharedMaterial = material;
            }
            // Hombros como en el juego (VrArmsRig.FollowPc): debajo y detrás de la cabeza, el modelo mirando a +Z.
            Vector3 across = model.transform.InverseTransformDirection(bones["upper_arm.R"].position - bones["upper_arm.L"].position);
            Quaternion modelToBody = Quaternion.Inverse(Quaternion.LookRotation(Vector3.Cross(across, Vector3.up), Vector3.up));
            model.transform.SetPositionAndRotation(Origin + new Vector3(0f, -VrArmsRig.PcShoulderDrop, -VrArmsRig.PcShoulderBack), modelToBody);

            tool = BuildTool(source);
            tool.transform.SetParent(root.transform, true);
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.DontSave;

            for (int digit = 0; digit < curls.Length; digit++) curls[digit] = pose.Curl(digit);
            PlaceWrist();
            PlaceLeftRest();
            PlaceToolFromPose();
            Selection.activeGameObject = tool;
            LookFirstPerson();
            return $"[Poseador] Armado con {pose.name}: herramienta {tool.name}, muñeca {pose.pcWristPosition}, palma {pose.pcWristEuler}.";
        }

        /// <summary>[MCP] Pone la herramienta en la mano (marco de la palma, mano derecha) sin guardar.</summary>
        public static string SetTool(Vector3 position, Vector3 euler)
        {
            if (tool == null) return "[Poseador] No está armado.";
            HandToolPoseMath.ToWorld(arm.WristPosition, arm.PalmRotation, position, Quaternion.Euler(euler), out Vector3 p, out Quaternion r);
            tool.transform.SetPositionAndRotation(p, r);
            return Describe();
        }

        /// <summary>
        /// [MCP] Apunta la herramienta: la punta hacia <paramref name="tipDirection"/> (marco del cuerpo: x derecha, y arriba, z adelante)
        /// y el punto a <paramref name="fromTip"/> m de la punta entre las yemas del pulgar y el índice, corrido <paramref name="nudge"/>
        /// (marco de la palma). <paramref name="roll"/> gira la herramienta sobre su eje.
        /// </summary>
        public static string AimTool(Vector3 tipDirection, float fromTip, Vector3 nudge, float roll = 0f)
        {
            if (tool == null) return "[Poseador] No está armado.";
            Vector3 thumb = arm.Grip.Joint(0, VrGripPose.SegmentCount).position;
            Vector3 index = arm.Grip.Joint(1, VrGripPose.SegmentCount).position;
            Vector3 grip = (thumb + index) * 0.5f + arm.PalmRotation * nudge;
            Vector3 d = tipDirection.normalized;
            Quaternion r = Quaternion.FromToRotation(tool.transform.rotation * tipLocalRot * Vector3.forward, d) * tool.transform.rotation;
            r = Quaternion.AngleAxis(roll, d) * r;
            tool.transform.SetPositionAndRotation(grip + d * fromTip - r * tipLocal, r);
            return Describe();
        }

        /// <summary>[MCP] Cierre de los dedos (pulgar..meñique) sin guardar.</summary>
        public static string SetCurls(float thumb, float index, float middle, float ring, float pinky)
        {
            curls[0] = thumb; curls[1] = index; curls[2] = middle; curls[3] = ring; curls[4] = pinky;
            ApplyCurls();
            return Describe();
        }

        /// <summary>[MCP] Mueve la muñeca de PC (marco del cuerpo, mano derecha) y deja la herramienta en la misma pose respecto de la mano.</summary>
        public static string SetWrist(Vector3 position, Vector3 euler)
        {
            if (pose == null) return "[Poseador] No está armado.";
            Undo.RecordObject(pose, "Muñeca de PC");
            pose.pcWristPosition = position;
            pose.pcWristEuler = euler;
            EditorUtility.SetDirty(pose);
            ApplyWrist();
            return Describe();
        }

        /// <summary>Guarda en el asset la herramienta (respecto de la palma) y el cierre de los dedos.</summary>
        public static string Save()
        {
            if (tool == null || pose == null) return "[Poseador] No está armado.";
            HandToolPoseMath.ToLocal(arm.WristPosition, arm.PalmRotation, tool.transform.position, tool.transform.rotation,
                out Vector3 local, out Quaternion localRot);
            Undo.RecordObject(pose, "Guardar pose de agarre");
            pose.toolPosition = Round(local, 4);
            pose.toolEuler = Round(localRot.eulerAngles, 1);
            for (int digit = 0; digit < curls.Length; digit++) pose.SetCurl(digit, Mathf.Round(curls[digit] * 100f) / 100f);
            EditorUtility.SetDirty(pose);
            AssetDatabase.SaveAssetIfDirty(pose);
            return "[Poseador] Guardado. " + Describe();
        }

        /// <summary>
        /// Tres capturas a <paramref name="directory"/> (por defecto Docs/Capturas/manos-pc): frente, costado y primera persona.
        /// <paramref name="prefix"/> distingue tandas (antes/después).
        /// </summary>
        public static string Capture(string directory, string prefix = "pose")
        {
            if (tool == null) return "[Poseador] No está armado.";
            directory ??= Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "Capturas", "manos-pc"));
            Vector3 pinch = TipWorld(out _) * 0.5f + arm.WristPosition * 0.5f;
            float fov = SpellSimulator.Player.PlayerSettings.FieldOfView;
            // En edición la malla con huesos no se vuelve a calcular dentro del mismo comando: se hornea en una malla fija para la foto.
            var skin = root.GetComponentInChildren<SkinnedMeshRenderer>();
            GameObject baked = null;
            if (skin != null)
            {
                var mesh = new Mesh();
                skin.BakeMesh(mesh, true);
                baked = new GameObject("ManoHorneada") { hideFlags = HideFlags.HideAndDontSave };
                baked.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
                baked.AddComponent<MeshFilter>().sharedMesh = mesh;
                // Doble faz: el modelo de brazos de primera persona no tiene las caras que no ve la cámara (desde afuera parecen hojas).
                Material[] source = skin.sharedMaterials;
                var twoSided = new Material[source.Length];
                for (int i = 0; i < source.Length; i++)
                {
                    twoSided[i] = new Material(source[i]) { hideFlags = HideFlags.HideAndDontSave };
                    if (twoSided[i].HasProperty("_Cull")) twoSided[i].SetFloat("_Cull", 0f);
                    twoSided[i].doubleSidedGI = true;
                }
                baked.AddComponent<MeshRenderer>().sharedMaterials = twoSided;
                skin.enabled = false;
            }
            try
            {
                return CaptureViews(directory, prefix, pinch, fov);
            }
            finally
            {
                if (skin != null) skin.enabled = true;
                if (baked != null)
                {
                    foreach (Material m in baked.GetComponent<MeshRenderer>().sharedMaterials) DestroyImmediate(m);
                    DestroyImmediate(baked.GetComponent<MeshFilter>().sharedMesh);
                    DestroyImmediate(baked);
                }
            }
        }

        private static string CaptureViews(string directory, string prefix, Vector3 pinch, float fov)
        {
            string front = HarnessCapture.Capture(Path.Combine(directory, prefix + "_frente.png"), pinch + new Vector3(-0.08f, 0.07f, 0.55f), pinch, 900, 700, 26f);
            string side = HarnessCapture.Capture(Path.Combine(directory, prefix + "_costado_pulgar.png"), pinch + new Vector3(-0.55f, 0.1f, 0.06f), pinch, 900, 700, 26f);
            string first = HarnessCapture.Capture(Path.Combine(directory, prefix + "_primera.png"), Origin, Origin + Vector3.forward, 960, 540, fov);
            return $"[Poseador] Capturas: {front} | {side} | {first}";
        }

        public static void Teardown()
        {
            if (root != null) DestroyImmediate(root);
            // Tras recompilar se pierden las estáticas: se borran también los que hayan quedado de antes (no se guardan, pero se ven).
            foreach (GameObject stale in Resources.FindObjectsOfTypeAll<GameObject>())
                if (stale != null && stale.name == RootName && stale.transform.parent == null && !EditorUtility.IsPersistent(stale)) DestroyImmediate(stale);
            root = null;
            tool = null;
            arm = leftArm = null;
        }

        private static string Describe()
        {
            HandToolPoseMath.ToLocal(arm.WristPosition, arm.PalmRotation, tool.transform.position, tool.transform.rotation,
                out Vector3 local, out Quaternion localRot);
            Vector3 tip = TipWorld(out Vector3 tipDir);
            float below = Vector3.Angle(Vector3.ProjectOnPlane(tipDir, Vector3.up), tipDir) * (tipDir.y < 0f ? 1f : -1f);
            float pinchGap = Vector3.Distance(tip, arm.PinchPoint);
            return $"herramienta {local.ToString("F4")} giro {localRot.eulerAngles.ToString("F1")}; punta {below:0}° bajo el horizonte, " +
                   $"a {pinchGap * 100f:0.0} cm de la pinza; dedos {curls[0]:0.00}/{curls[1]:0.00}/{curls[2]:0.00}/{curls[3]:0.00}/{curls[4]:0.00}";
        }

        private static GameObject BuildTool(GameObject source)
        {
            if (source == null)
            {
                // La pluma de la escena («Pen») si usa esta pose; si no, cualquier otra que la use.
                GameObject main = GameObject.Find("Pen");
                if (main != null && main.TryGetComponent(out PhysicalTool mainTool) && mainTool.GripPose == pose) source = main;
            }
            if (source == null)
                foreach (PhysicalTool candidate in Object.FindObjectsByType<PhysicalTool>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (candidate.Kind == PhysicalTool.ToolKind.Pen && candidate.GripPose == pose) { source = candidate.gameObject; break; }
            if (source == null)
                foreach (PhysicalTool candidate in Object.FindObjectsByType<PhysicalTool>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (candidate.Kind == PhysicalTool.ToolKind.Pen) { source = candidate.gameObject; break; }
            if (source == null)
            {
                // Sin herramienta en la escena: un cilindro de lapicera (14 cm) con la punta en +Z.
                var stand = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.DestroyImmediate(stand.GetComponent<Collider>());
                stand.name = "Lapicera";
                stand.transform.localScale = new Vector3(0.012f, 0.07f, 0.012f);
                var holder = new GameObject("Herramienta");
                stand.transform.SetParent(holder.transform, false);
                stand.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                tipLocal = new Vector3(0f, 0f, 0.07f);
                tipLocalRot = Quaternion.identity;
                return holder;
            }

            GameObject copy = Instantiate(source);
            copy.name = source.name + " (pose)";
            copy.transform.localScale = source.transform.lossyScale;
            Transform tip = null;
            if (source.TryGetComponent(out PhysicalTool sourceTool))
            {
                var so = new SerializedObject(sourceTool);
                tip = so.FindProperty("raycastOrigin").objectReferenceValue as Transform;
            }
            if (tip != null && tip != source.transform)
            {
                tipLocal = source.transform.InverseTransformPoint(tip.position);
                tipLocalRot = Quaternion.Inverse(source.transform.rotation) * tip.rotation;
                tipLocal = Vector3.Scale(tipLocal, source.transform.lossyScale);
            }
            // Solo lo que se ve: sin scripts, física ni colisiones (nada corre en edición, pero así no molesta).
            foreach (MonoBehaviour behaviour in copy.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(behaviour);
            foreach (Joint joint in copy.GetComponentsInChildren<Joint>(true)) DestroyImmediate(joint);
            foreach (Rigidbody body in copy.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(body);
            foreach (Collider collider in copy.GetComponentsInChildren<Collider>(true)) DestroyImmediate(collider);
            copy.SetActive(true);
            return copy;
        }

        private static Vector3 TipWorld(out Vector3 direction)
        {
            Transform t = tool.transform;
            direction = t.rotation * tipLocalRot * Vector3.forward;
            return t.position + t.rotation * tipLocal;
        }

        private static void ApplyCurls()
        {
            if (arm == null) return;
            for (int digit = 0; digit < curls.Length; digit++) arm.Grip.Drive(digit, curls[digit], 0f);
            SceneView.RepaintAll();
        }

        private static void PlaceWrist()
        {
            Quaternion frame = Quaternion.identity;
            Vector3 target = Origin + frame * pose.pcWristPosition;
            Quaternion palm = frame * pose.PcWristRotation;
            Vector3 bend = Vector3.right * 0.6f + Vector3.down - Vector3.forward * 0.2f;
            arm.Follow(target, palm, bend, Vector3.forward, true);
            ApplyCurls();
        }

        private static void PlaceLeftRest()
        {
            Vector3 forward = (Vector3.forward - Vector3.down * 0.30f + Vector3.right * 0.12f).normalized;
            Vector3 normal = (Vector3.right - Vector3.down * -0.25f).normalized;
            Quaternion palm = Quaternion.LookRotation(forward, normal);
            Vector3 bend = Vector3.left * 0.6f + Vector3.down - Vector3.forward * 0.2f;
            // Abajo y atrás, fuera de las fotos del costado del pulgar (la mano izquierda no importa para la pose).
            leftArm.Follow(Origin + new Vector3(-0.35f, -0.65f, 0.05f), palm, bend, Vector3.forward, true);
            for (int digit = 0; digit < VrGripPose.DigitCount; digit++) leftArm.Grip.Drive(digit, VrArmsRig.PcRestGrip, 0f);
        }

        private static void PlaceToolFromPose()
        {
            HandToolPoseMath.ToWorld(arm.WristPosition, arm.PalmRotation, pose.toolPosition, pose.ToolRotation, out Vector3 p, out Quaternion r);
            tool.transform.SetPositionAndRotation(p, r);
        }

        private static void ApplyWrist()
        {
            if (tool == null) return;
            HandToolPoseMath.ToLocal(arm.WristPosition, arm.PalmRotation, tool.transform.position, tool.transform.rotation,
                out Vector3 local, out Quaternion localRot);
            PlaceWrist();
            HandToolPoseMath.ToWorld(arm.WristPosition, arm.PalmRotation, local, localRot, out Vector3 p, out Quaternion r);
            tool.transform.SetPositionAndRotation(p, r);
        }

        private static void LookFirstPerson()
        {
            SceneView view = SceneView.lastActiveSceneView;
            if (view == null || arm == null) return;
            view.LookAt(arm.WristPosition, Quaternion.LookRotation(Vector3.forward), 0.35f);
            view.Repaint();
        }

        private static void DrawGizmos(SceneView view)
        {
            if (tool == null || arm == null) return;
            Vector3 wrist = arm.WristPosition;
            Quaternion palm = arm.PalmRotation;
            const float size = 0.05f;
            Handles.color = Color.red; Handles.DrawLine(wrist, wrist + palm * Vector3.right * size, 2f);
            Handles.color = Color.green; Handles.DrawLine(wrist, wrist + palm * Vector3.up * size, 2f);
            Handles.color = Color.blue; Handles.DrawLine(wrist, wrist + palm * Vector3.forward * size, 2f);
            Handles.Label(wrist, "muñeca (Z nudillos, Y palma)");
            Vector3 tip = TipWorld(out Vector3 dir);
            Handles.color = Color.yellow;
            Handles.SphereHandleCap(0, tip, Quaternion.identity, 0.006f, EventType.Repaint);
            Handles.DrawLine(tip, tip + dir * 0.03f, 2f);
            Handles.Label(tip, "punta");
            Handles.color = Color.cyan;
            Handles.SphereHandleCap(0, arm.PinchPoint, Quaternion.identity, 0.006f, EventType.Repaint);
            Handles.Label(arm.PinchPoint, "pinza");
        }

        private static Vector3 Round(Vector3 v, int digits)
        {
            float k = Mathf.Pow(10f, digits);
            return new Vector3(Mathf.Round(v.x * k) / k, Mathf.Round(v.y * k) / k, Mathf.Round(v.z * k) / k);
        }

        /// <summary>Crea (por código, nunca a mano) la pose de la pluma y la asigna a Lapiz y Pincel (las plumas del juego) si no tienen.</summary>
        [MenuItem("SpellSimulator/Manos/Crear pose de la pluma")]
        public static string EnsurePenPose()
        {
            var created = AssetDatabase.LoadAssetAtPath<ToolGripPose>(DefaultPosePath);
            if (created == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(DefaultPosePath));
                created = CreateInstance<ToolGripPose>();
                AssetDatabase.CreateAsset(created, DefaultPosePath);
            }
            string log = "[Poseador] Pose " + DefaultPosePath;
            foreach (string name in new[] { "Lapiz", "Pincel" })
            {
                var def = AssetDatabase.LoadAssetAtPath<ToolDefinition>($"Assets/_Project/Data/Tools/{name}.asset");
                if (def == null || def.grip != null) continue;
                Undo.RecordObject(def, "Pose de la pluma");
                def.grip = created;
                EditorUtility.SetDirty(def);
                log += $"; asignada a {name}";
            }
            AssetDatabase.SaveAssets();
            return log;
        }
    }
}
