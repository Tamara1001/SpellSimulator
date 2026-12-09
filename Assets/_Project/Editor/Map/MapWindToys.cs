using UnityEngine;
using SpellSimulator.World;
using SpellSimulator.World.Map;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Juguetes del campo de viento (KI-204, Tamara 2026-12-07: «aro y molino», sin premio). El aro que ya existe (MapStructures.WindField,
    /// local (0, 9)) gana un contador de pasadas (<see cref="RingCounter"/>). Se suma un molino (<see cref="Windmill"/>) que el viento hace
    /// girar y sube un balde con una soga. Se arma en el marco del sitio «WindField» (+Z = hacia el aro).
    /// </summary>
    public static class MapWindToys
    {
        private const float RingRadius = 0.9f, RingCenter = 0.75f, RingZ = 9f, RingLegX = 1.02f;   // copia de MapStructures.WindField
        private const float MillX = -3.8f, MillZ = 4.6f, MillHeight = 2.3f, BladeLength = 1.05f;   // fisica9: al alcance del viento
        private const int Beads = 10;
        private static readonly Color Bead = new Color(0.55f, 0.5f, 0.42f), Bar = new Color(0.33f, 0.21f, 0.13f);
        private static readonly Color Blade = new Color(0.92f, 0.88f, 0.78f), BladeFrame = new Color(0.45f, 0.3f, 0.19f), Metal = new Color(0.45f, 0.45f, 0.48f);

        public static void Build(Transform map, Material lit)
        {
            if (!MapStructures.TryGetSite("WindField", out Vector2 site, out Vector2 front))
            {
                Debug.LogWarning("[Juguetes] falta el sitio «WindField»: no se arman el aro que cuenta ni el molino.");
                return;
            }
            var root = new GameObject("WindToys").transform;
            root.SetParent(map, false);
            root.SetPositionAndRotation(MapBuilder.Ground(site.x, site.y), Quaternion.LookRotation(new Vector3(front.x, 0f, front.y)));
            RingCount(root, lit);
            Mill(root, lit);
        }

        private static float Rel(Transform t, float x, float z)
        {
            Vector3 w = t.TransformPoint(new Vector3(x, 0f, z));
            return ValleyShape.Height(w.x, w.z) - t.position.y;
        }

        private static void RingCount(Transform t, Material lit)
        {
            float cy = Mathf.Max(Rel(t, -RingLegX, RingZ), Rel(t, RingLegX, RingZ)) + RingCenter;
            var go = new GameObject("WindField_RingCounter");
            go.transform.SetParent(t, false);
            go.transform.localPosition = new Vector3(0f, cy, RingZ);
            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(RingRadius * 1.6f, RingRadius * 1.6f, 0.12f);

            // Barra con diez cuentas arriba del aro.
            float barY = cy + RingRadius + 0.32f;
            var bar = new LowPolyMesh();
            bar.Box(Matrix4x4.Translate(new Vector3(0f, barY, RingZ)), new Vector3(1.5f, 0.06f, 0.1f), Bar);
            foreach (float sx in new[] { -0.7f, 0.7f })
                bar.Box(Matrix4x4.Translate(new Vector3(sx, (cy + RingRadius * 0.6f + barY) * 0.5f, RingZ)), new Vector3(0.04f, barY - cy - RingRadius * 0.6f, 0.04f), Bar);
            MapBuilder.Place("WindField_RingBar", t, MapBuilder.SaveMesh(bar.Build("WindField_RingBar")), lit, t.position, t.rotation);
            var beadMesh = new LowPolyMesh();
            beadMesh.Box(Matrix4x4.identity, new Vector3(0.09f, 0.09f, 0.09f), Bead);
            var savedBead = MapBuilder.SaveMesh(beadMesh.Build("WindField_RingBead"));
            var beads = new Renderer[Beads];
            for (int i = 0; i < Beads; i++)
            {
                Vector3 local = new Vector3(-0.585f + i * 0.13f, barY + 0.08f, RingZ);
                var b = MapBuilder.Place($"WindField_RingBead_{i}", go.transform, savedBead, lit, t.TransformPoint(local), t.rotation);
                beads[i] = b.GetComponent<Renderer>();
            }
            var lightGo = new GameObject("WindField_RingFlash");
            lightGo.transform.SetParent(go.transform, false);
            var flash = lightGo.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.range = 4f;
            flash.intensity = 3f;
            flash.color = new Color(1f, 0.85f, 0.4f);
            flash.shadows = LightShadows.None;

            var counter = go.AddComponent<RingCounter>();
            var so = new UnityEditor.SerializedObject(counter);
            var arr = so.FindProperty("beads");
            arr.arraySize = Beads;
            for (int i = 0; i < Beads; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = beads[i];
            so.FindProperty("flash").objectReferenceValue = flash;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Mill(Transform t, Material lit)
        {
            float g = Rel(t, MillX, MillZ);
            var mill = new GameObject("WindField_Windmill").transform;
            mill.SetParent(t, false);
            mill.localPosition = new Vector3(MillX, g, MillZ);
            // La cara de las palas mira al centro del campo (de donde sale el viento de quien dibuja).
            Vector3 toCenter = new Vector3(-MillX, 0f, -MillZ).normalized;
            mill.localRotation = Quaternion.LookRotation(toCenter);

            // Poste y caballete (estatico, con colision). El rotor va adelante del poste; el tambor y el balde, al costado.
            var post = new LowPolyMesh();
            post.Box(Matrix4x4.Translate(new Vector3(0f, MillHeight * 0.5f - 0.15f, 0f)), new Vector3(0.22f, MillHeight + 0.3f, 0.22f), BladeFrame);
            post.Box(Matrix4x4.Translate(new Vector3(0f, MillHeight, 0.0f)), new Vector3(0.3f, 0.3f, 0.5f), BladeFrame, Metal);
            post.Box(Matrix4x4.Translate(new Vector3(0.35f, MillHeight, -0.1f)), new Vector3(0.5f, 0.06f, 0.06f), Metal);                 // eje al tambor
            post.Frustum(Matrix4x4.TRS(new Vector3(0.6f, MillHeight, -0.1f), Quaternion.Euler(0f, 0f, 90f), Vector3.one), 0.12f, 0.12f, -0.1f, 0.1f, 8, BladeFrame);
            post.Box(Matrix4x4.Translate(new Vector3(0.6f, 0.05f, -0.1f)), new Vector3(0.6f, 0.1f, 0.6f), Metal);                           // base del balde
            var postGo = MapBuilder.Place("WindField_Windmill_Post", mill, MapBuilder.SaveMesh(post.Build("WindField_Windmill_Post")), lit, mill.position, mill.rotation);
            var pc = postGo.AddComponent<BoxCollider>();
            pc.center = new Vector3(0f, MillHeight * 0.5f, 0f);
            pc.size = new Vector3(0.22f, MillHeight, 0.22f);

            // Rotor: cubo y cuatro palas de lona con marco (cuerpo con fisica, colliders por pala).
            var rotorMesh = new LowPolyMesh();
            rotorMesh.Frustum(Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f)), 0.12f, 0.08f, -0.08f, 0.1f, 8, Metal);
            for (int k = 0; k < 4; k++)
            {
                Quaternion spin = Quaternion.Euler(0f, 0f, 45f + 90f * k);
                rotorMesh.Box(Matrix4x4.TRS(spin * new Vector3(0f, BladeLength * 0.5f + 0.1f, 0f), spin * Quaternion.Euler(0f, 18f, 0f), Vector3.one),
                    new Vector3(0.26f, BladeLength, 0.02f), Blade, Blade);
                rotorMesh.Box(Matrix4x4.TRS(spin * new Vector3(0f, BladeLength * 0.5f + 0.1f, 0.02f), spin, Vector3.one), new Vector3(0.04f, BladeLength + 0.05f, 0.04f), BladeFrame);
            }
            Vector3 hub = new Vector3(0f, MillHeight, 0.35f);
            var rotorGo = MapBuilder.Place("WindField_Windmill_Rotor", mill, MapBuilder.SaveMesh(rotorMesh.Build("WindField_Windmill_Rotor")), lit,
                mill.TransformPoint(hub), mill.rotation);
            for (int k = 0; k < 4; k++)
            {
                var c = new GameObject($"WindField_Windmill_Blade_{k}");
                c.transform.SetParent(rotorGo.transform, false);
                Quaternion spin = Quaternion.Euler(0f, 0f, 45f + 90f * k);
                c.transform.localPosition = spin * new Vector3(0f, BladeLength * 0.5f + 0.1f, 0f);
                c.transform.localRotation = spin;
                c.AddComponent<BoxCollider>().size = new Vector3(0.26f, BladeLength, 0.06f);
            }
            var rb = rotorGo.AddComponent<Rigidbody>();
            rb.mass = 8f;
            rb.angularDamping = 0.6f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            var j = rotorGo.AddComponent<ConfigurableJoint>();
            // fisica21b: el ancla en el eje del rotor. Unity le da a una junta nueva un ancla que no es el centro del cuerpo ((0; 0,90; 0)
            // en este rotor): el rotor giraba alrededor de un punto 0,9 m arriba del cubo y las palas se trababan contra el suelo y el poste.
            j.anchor = Vector3.zero;
            j.autoConfigureConnectedAnchor = true;
            j.axis = Vector3.forward;            // eje del rotor: gira sobre el y se corre a lo largo (el viento)
            j.secondaryAxis = Vector3.up;
            j.xMotion = ConfigurableJointMotion.Free;
            j.yMotion = j.zMotion = ConfigurableJointMotion.Locked;
            j.angularXMotion = ConfigurableJointMotion.Free;
            j.angularYMotion = j.angularZMotion = ConfigurableJointMotion.Locked;
            j.xDrive = new JointDrive { positionSpring = 2000f, positionDamper = 60f, maximumForce = float.MaxValue };

            // Balde (cinematico: lo mueve el molino) y soga.
            var bucketMesh = new LowPolyMesh();
            bucketMesh.Frustum(Matrix4x4.identity, 0.14f, 0.18f, 0f, 0.3f, 8, BladeFrame);
            bucketMesh.Box(Matrix4x4.Translate(new Vector3(0f, 0.36f, 0f)), new Vector3(0.36f, 0.02f, 0.02f), Metal);
            Vector3 bucketLocal = new Vector3(0.6f, 0.1f, -0.1f);
            var bucket = MapBuilder.Place("WindField_Windmill_Bucket", mill, MapBuilder.SaveMesh(bucketMesh.Build("WindField_Windmill_Bucket")), lit,
                mill.TransformPoint(bucketLocal), mill.rotation);
            var bc = bucket.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.15f, 0f);
            bc.size = new Vector3(0.36f, 0.3f, 0.36f);
            var brb = bucket.AddComponent<Rigidbody>();
            brb.isKinematic = true;
            var ropeMesh = new LowPolyMesh();
            ropeMesh.Box(Matrix4x4.identity, new Vector3(0.025f, 1f, 0.025f), new Color(0.78f, 0.66f, 0.45f));
            var rope = MapBuilder.Place("WindField_Windmill_Rope", mill, MapBuilder.SaveMesh(ropeMesh.Build("WindField_Windmill_Rope")), lit, mill.position, mill.rotation);

            var windmill = mill.gameObject.AddComponent<Windmill>();
            var so = new UnityEditor.SerializedObject(windmill);
            so.FindProperty("rotor").objectReferenceValue = rb;
            so.FindProperty("axleLocal").vector3Value = Vector3.forward;
            so.FindProperty("bucket").objectReferenceValue = bucket.transform;
            so.FindProperty("rope").objectReferenceValue = rope.transform;
            so.FindProperty("drumLocal").vector3Value = new Vector3(0.6f, MillHeight - 0.12f, -0.1f);
            so.FindProperty("bucketTravel").floatValue = MillHeight - 0.9f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
