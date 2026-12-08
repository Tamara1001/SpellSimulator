using UnityEngine;
using SpellSimulator.World;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Articulaciones dentro de la torre (KI-205, Tamara 2026-12-07: «campanas y lámparas colgadas»): los dos faroles colgados de la planta
    /// baja (TowerBuilder.Lights: Lantern_Wind y Lantern_Water) pasan a ser péndulos que el viento, el agua o un golpe hamacan, y se cuelga
    /// una campana con badajo junto a la puerta, que suena al hamacarse (<see cref="BellRinger"/>). Corre después de TowerBuilder.
    /// </summary>
    public static class MapTowerJoints
    {
        private static readonly string[] Lanterns = { "Lantern_Wind", "Lantern_Water" };
        private const float LanternBottom = 2.5f, BellBottom = 2.55f, BellRadius = 4.3f, BellAngle = 298f;
        private static readonly Color Bronze = new Color(0.72f, 0.52f, 0.24f), BronzeDark = new Color(0.5f, 0.35f, 0.15f), Iron = new Color(0.25f, 0.24f, 0.25f);

        public static void Build(Transform map, Material lit, Vector3 towerOrigin)
        {
            float ceiling = TowerBuilder.FloorHeight - TowerBuilder.FloorThickness - 0.18f;
            // fisica-t3fix2: péndulo de los faroles APAGADO (en la tanda 4 no se movía con un empujón y después quedaba corrido). Quedan fijos,
            // como antes de fisica6. Para volver a probarlo: descomentar.
            // foreach (string name in Lanterns) Pendulum(GameObject.Find(name), towerOrigin.y + ceiling);
            var tower = GameObject.Find("Tower");
            Bell(tower != null ? tower.transform : map, lit, towerOrigin, ceiling);
        }

        /// <summary>Un farol estatico colgado pasa a péndulo: cuerpo liviano, collider y una junta esferica en el gancho del techo.</summary>
        private static void Pendulum(GameObject go, float hookY)
        {
            if (go == null) { Debug.LogWarning("[Torre] falta un farol colgado: no se hace péndulo."); return; }
            UnityEditor.GameObjectUtility.SetStaticEditorFlags(go, 0);
            if (!go.TryGetComponent(out BoxCollider col)) col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, TowerBuilder.HangingLanternHeight * 0.5f, 0f);
            col.size = new Vector3(0.3f, TowerBuilder.HangingLanternHeight, 0.3f);
            if (!go.TryGetComponent(out Rigidbody rb)) rb = go.AddComponent<Rigidbody>();
            rb.mass = 2f;
            // t3fix: con 0,1 / 0,6 un empujon lo hamacaba ~20 s (el pendulo pierde casi solo por el arrastre lineal). Asi se calma en ~5 s.
            rb.linearDamping = 0.5f;
            rb.angularDamping = 1.5f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            if (!go.TryGetComponent(out ConfigurableJoint j)) j = go.AddComponent<ConfigurableJoint>();
            Vector3 hook = new Vector3(go.transform.position.x, hookY, go.transform.position.z);
            Swing(j, go.transform.InverseTransformPoint(hook), null, hook, 35f);
        }

        private static void Swing(ConfigurableJoint j, Vector3 localAnchor, Rigidbody connected, Vector3 worldHook, float limit)
        {
            j.axis = Vector3.right;
            j.secondaryAxis = Vector3.forward;   // el tercer eje queda vertical: angularZ = giro sobre si mismo
            j.anchor = localAnchor;
            j.connectedBody = connected;
            if (connected == null)
            {
                j.autoConfigureConnectedAnchor = false;
                j.connectedAnchor = worldHook;
            }
            j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked;
            j.angularXMotion = j.angularYMotion = j.angularZMotion = ConfigurableJointMotion.Limited;
            j.lowAngularXLimit = new SoftJointLimit { limit = -limit };
            j.highAngularXLimit = new SoftJointLimit { limit = limit };
            j.angularYLimit = new SoftJointLimit { limit = limit };
            j.angularZLimit = new SoftJointLimit { limit = 15f };
        }

        private static void Bell(Transform tower, Material lit, Vector3 origin, float ceiling)
        {
            Vector3 local = TowerBuilder.Polar(BellRadius, BellAngle, 0f);
            Vector3 at = origin + local + Vector3.up * BellBottom;
            float chain = ceiling - BellBottom - 0.5f;

            var mesh = new LowPolyMesh();
            mesh.Frustum(Matrix4x4.identity, 0.3f, 0.2f, 0f, 0.12f, 10, Bronze, false, false);              // boca
            mesh.Frustum(Matrix4x4.identity, 0.2f, 0.13f, 0.12f, 0.42f, 10, Bronze, false, false);         // pollera
            mesh.Frustum(Matrix4x4.identity, 0.13f, 0.06f, 0.42f, 0.5f, 10, BronzeDark, true, false);      // corona
            mesh.Box(Matrix4x4.Translate(new Vector3(0f, 0.5f + chain * 0.5f, 0f)), new Vector3(0.03f, chain, 0.03f), Iron);
            var bell = MapBuilder.Place("Tower_Bell", tower, MapBuilder.SaveMesh(mesh.Build("Tower_Bell")), lit, at, Quaternion.identity);
            // Pollera hueca: cuatro paredes finas y la corona (el badajo pega adentro).
            for (int k = 0; k < 4; k++)
            {
                var wall = new GameObject($"Tower_Bell_Wall_{k}");
                wall.transform.SetParent(bell.transform, false);
                Quaternion around = Quaternion.Euler(0f, 90f * k, 0f);
                wall.transform.localPosition = around * new Vector3(0f, 0.22f, 0.21f);
                wall.transform.localRotation = around;
                wall.AddComponent<BoxCollider>().size = new Vector3(0.36f, 0.42f, 0.04f);
            }
            var crown = bell.AddComponent<BoxCollider>();
            crown.center = new Vector3(0f, 0.47f, 0f);
            crown.size = new Vector3(0.26f, 0.08f, 0.26f);
            var rb = bell.AddComponent<Rigidbody>();
            rb.mass = 6f;
            rb.angularDamping = 0.4f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            Vector3 hook = at + Vector3.up * (0.5f + chain);
            Swing(bell.AddComponent<ConfigurableJoint>(), new Vector3(0f, 0.5f + chain, 0f), null, hook, 40f);

            var source = bell.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.minDistance = 2f;
            source.maxDistance = 25f;

            // Badajo: varilla con bola, colgado de adentro de la corona; choca con la pollera (y no con el gancho).
            var clapperMesh = new LowPolyMesh();
            clapperMesh.Box(Matrix4x4.Translate(new Vector3(0f, -0.15f, 0f)), new Vector3(0.025f, 0.3f, 0.025f), Iron);
            clapperMesh.Frustum(Matrix4x4.Translate(new Vector3(0f, -0.36f, 0f)), 0.05f, 0.05f, 0f, 0.09f, 8, Iron, true, true);
            Vector3 pivot = at + Vector3.up * 0.44f;
            var clapper = MapBuilder.Place("Tower_Bell_Clapper", bell.transform, MapBuilder.SaveMesh(clapperMesh.Build("Tower_Bell_Clapper")), lit, pivot, Quaternion.identity);
            var ball = clapper.AddComponent<SphereCollider>();
            ball.center = new Vector3(0f, -0.32f, 0f);
            ball.radius = 0.055f;
            var crb = clapper.AddComponent<Rigidbody>();
            crb.mass = 0.5f;
            crb.angularDamping = 0.2f;
            crb.interpolation = RigidbodyInterpolation.Interpolate;
            var cj = clapper.AddComponent<ConfigurableJoint>();
            Swing(cj, Vector3.zero, rb, Vector3.zero, 60f);
            cj.enableCollision = true;

            var clips = new AudioClip[5];
            for (int i = 0; i < clips.Length; i++)
                clips[i] = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Project/Audio/Kenney/Impact/impactBell_heavy_00{i}.ogg");
            var ringer = clapper.AddComponent<BellRinger>();
            var so = new UnityEditor.SerializedObject(ringer);
            so.FindProperty("source").objectReferenceValue = source;
            var arr = so.FindProperty("clips");
            arr.arraySize = clips.Length;
            for (int i = 0; i < clips.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
