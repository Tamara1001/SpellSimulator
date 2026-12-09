using UnityEngine;
using SpellSimulator.World;
using SpellSimulator.World.Map;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Jardín de viento del campo de aire (KI-204, Tamara 2026-12-07: «NADA DE LO QUE HAY ACÁ REACCIONA AL AIRE!!! Está todo tieso!»).
    /// Todo lo que se mueve lleva un <see cref="WindCatcher"/>: el viento de un hechizo le llega aunque el chorro (0,2-0,4 m de radio) no
    /// pase justo por encima, empuja en cada vela y una brisa suave lo mueve siempre un poco. A lo que ya había (veletas, mangas y ropa
    /// tendida, a 1,6-6,6 m del costado y a 2-3,3 m de alto: fuera del chorro) se le suma un juguete por tipo de articulación:
    /// muñecos de práctica con resorte, molinetes, carillón, péndulo con cadena, banderín de tela articulada, puerta con resorte y aro
    /// colgante, más una pila de piedras para tirarles. Deja libre la línea de las cajas de los tutoriales (x de -1 a 1). Corre
    /// después de MapStructures y de MapWindToys (al molino le da velas y lo acerca, ver fisica9.md).
    /// Marco del sitio «WindField»: +Z = hacia el aro, +X = derecha; quien dibuja está en el centro.
    /// </summary>
    public static class MapWindGarden
    {
        private static readonly Color Wood = new Color(0.55f, 0.38f, 0.22f), DarkWood = new Color(0.36f, 0.24f, 0.14f), Iron = new Color(0.3f, 0.3f, 0.33f);
        private static readonly Color Straw = new Color(0.86f, 0.72f, 0.38f), StrawDark = new Color(0.7f, 0.55f, 0.26f), Sack = new Color(0.8f, 0.74f, 0.6f);
        private static readonly Color Red = new Color(0.78f, 0.28f, 0.22f), Blue = new Color(0.3f, 0.5f, 0.75f), Yellow = new Color(0.93f, 0.76f, 0.3f), Green = new Color(0.4f, 0.62f, 0.32f);
        private static readonly Color Brass = new Color(0.8f, 0.64f, 0.3f), Stone = new Color(0.56f, 0.54f, 0.5f);

        private static Transform site;
        private static Vector3 breeze;
        private static Material lit;

        public static void Build(Transform map, Material material)
        {
            if (!MapStructures.TryGetSite("WindField", out Vector2 pos, out Vector2 front))
            {
                Debug.LogWarning("[Viento] falta el sitio «WindField»: no se arma el jardín de viento.");
                return;
            }
            lit = material;
            var root = new GameObject("WindGarden").transform;
            root.SetParent(map, false);
            root.SetPositionAndRotation(MapBuilder.Ground(pos.x, pos.y), Quaternion.LookRotation(new Vector3(front.x, 0f, front.y)));
            site = root;
            // Brisa de la zona: hacia adelante y un poco a la derecha (así las veletas no quedan todas de frente a quien dibuja).
            breeze = root.TransformDirection(new Vector3(0.45f, 0f, 1f).normalized);

            var statics = new LowPolyMesh();
            Existing();
            Dummy(statics, "WindGarden_Dummy_A", DummyA);
            Dummy(statics, "WindGarden_Dummy_B", new Vector2(-2.5f, 8.4f));
            Pinwheel(statics, "WindGarden_Pinwheel_1", new Vector2(1.0f, 3.7f), 1.25f, Red);
            Pinwheel(statics, "WindGarden_Pinwheel_2", new Vector2(0.75f, 4.7f), 1.4f, Blue);
            Pinwheel(statics, "WindGarden_Pinwheel_3", new Vector2(2.2f, 5.1f), 1.55f, Yellow);
            Chimes(statics, ChimesAt);
            Gallows(statics, new Vector2(2.7f, 7.6f), new Vector2(4.3f, 7.6f));
            Banner(statics, new Vector2(-1.9f, 3.4f));
            Door(statics, new Vector2(-2.3f, 7.0f));
            Rocks(new Vector2(1.3f, 0.1f));
            var mesh = MapBuilder.SaveMesh(statics.Build("WindGarden_Static"));
            var st = MapBuilder.Place("WindGarden_Static", root, mesh, lit, root.position, root.rotation);
            st.isStatic = true;

            CanvasDesigns.Sign(root, lit, "Sign_WindGarden", root.TransformPoint(new Vector3(1.8f, 0f, -0.2f)), root.TransformDirection(new Vector3(-0.5f, 0f, -1f).normalized),
                "<color=#4D85B3>Jardín de viento</color>", "Soplá con <b>Viento</b>\no tirales piedras:\n¡todo se mueve!");
            Debug.Log("[Viento] jardín de viento armado.");
        }

        // ---------------------------------------------------------------- lo que ya había (MapStructures.WindField y fisica5)

        private static void Existing()
        {
            for (int i = 1; i <= 3; i++)
                Catch($"WindField_Vane_{i}", new[] { Plate(new Vector3(0f, 0.07f, -0.33f), Vector3.right, 0.044f), Plate(new Vector3(0f, 0.02f, 0.3f), Vector3.right, 0.02f) });
            for (int i = 1; i <= 2; i++)
                Catch($"WindField_Sock_{i}_Tela", new[] { Bluff(new Vector3(0f, 0f, 0.25f), 0.06f), Bluff(new Vector3(0f, 0f, 0.6f), 0.06f) });
            float[] widths = { 0.5f, 0.42f, 0.6f, 0.38f, 0.52f }, heights = { 0.62f, 0.5f, 0.45f, 0.7f, 0.55f };   // copia de WfLaundry
            for (int i = 0; i < widths.Length; i++)
                Catch($"WindField_Laundry_{i}", new[] { Plate(new Vector3(0f, -heights[i] * 0.55f, 0f), Vector3.forward, widths[i] * heights[i]) });
            // Molino de fisica5: palas de lona inclinadas 18° (copia de MapWindToys.Mill: largo 1,05, desde 0,1 del cubo).
            var rotor = GameObject.Find("WindField_Windmill_Rotor");
            if (rotor != null)
            {
                var sails = new WindCatcher.Sail[4];
                for (int k = 0; k < 4; k++)
                {
                    Quaternion spin = Quaternion.Euler(0f, 0f, 45f + 90f * k);
                    sails[k] = Plate(spin * new Vector3(0f, 0.62f, 0f), spin * Quaternion.Euler(0f, 18f, 0f) * Vector3.forward, 0.27f);
                }
                Catch(rotor.name, sails);
            }
        }

        private static void Catch(string name, WindCatcher.Sail[] sails, float gain = 3f)
        {
            var go = GameObject.Find(name);
            if (go == null || !go.TryGetComponent(out Rigidbody rb)) { Debug.LogWarning($"[Viento] falta {name}: queda sin WindCatcher."); return; }
            Catch(go, rb, sails, gain);
        }

        private static void Catch(GameObject go, Rigidbody rb, WindCatcher.Sail[] sails, float gain = 3f, float breezeSpeed = 2.2f)
        {
            if (!go.TryGetComponent(out WindCatcher wc)) wc = go.AddComponent<WindCatcher>();
            wc.Configure(rb, sails, breeze, breezeSpeed, gain);
            UnityEditor.EditorUtility.SetDirty(wc);
        }

        private static WindCatcher.Sail Plate(Vector3 local, Vector3 normal, float area) => new WindCatcher.Sail { local = local, normal = normal, area = area };
        private static WindCatcher.Sail Bluff(Vector3 local, float area) => new WindCatcher.Sail { local = local, normal = Vector3.zero, area = area };

        // ---------------------------------------------------------------- utilidades

        private static Vector3 Ground(Vector2 local)
        {
            Vector3 w = site.TransformPoint(new Vector3(local.x, 0f, local.y));
            return new Vector3(w.x, ValleyShape.Height(w.x, w.z), w.z);
        }

        /// <summary>Punto local del jardín (estática) sobre el suelo de (x, z).</summary>
        private static Vector3 L(Vector2 xz, float y) => site.InverseTransformPoint(Ground(xz) + Vector3.up * y);

        private static Quaternion FacingCenter(Vector2 at)
        {
            Vector3 toCenter = site.TransformDirection(new Vector3(-at.x, 0f, -at.y));
            return Quaternion.LookRotation(toCenter.sqrMagnitude > 1e-4f ? toCenter.normalized : -site.forward);
        }

        private static void StaticBox(LowPolyMesh b, Vector3 localCenter, Vector3 size, Color color, Quaternion? rot = null)
        {
            b.Box(Matrix4x4.TRS(localCenter, rot ?? Quaternion.identity, Vector3.one), size, color);
            var col = new GameObject("WindGarden_Col").transform;
            col.SetParent(site, false);
            col.localPosition = localCenter;
            col.localRotation = rot ?? Quaternion.identity;
            col.gameObject.AddComponent<BoxCollider>().size = size;
            col.gameObject.isStatic = true;
        }

        private static GameObject Body(string name, LowPolyMesh mesh, Vector3 worldPos, Quaternion worldRot, float mass, float linDamp, float angDamp)
        {
            var go = MapBuilder.Place(name, site, MapBuilder.SaveMesh(mesh.Build(name)), lit, worldPos, worldRot);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.linearDamping = linDamp;
            rb.angularDamping = angDamp;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            return go;
        }

        private static BoxCollider Box(GameObject go, Vector3 center, Vector3 size)
        {
            var c = go.AddComponent<BoxCollider>();
            c.center = center;
            c.size = size;
            return c;
        }

        /// <summary>Junta esférica limitada: articulación de soga o gancho (péndulo, cadena, tubos, aro).</summary>
        private static ConfigurableJoint Swing(GameObject go, Vector3 localAnchor, Rigidbody connected, Vector3 worldHook, float limit, float twist = 20f)
        {
            var j = go.AddComponent<ConfigurableJoint>();
            j.axis = Vector3.right;
            j.secondaryAxis = Vector3.forward;
            j.anchor = localAnchor;
            j.connectedBody = connected;
            j.autoConfigureConnectedAnchor = connected != null;
            if (connected == null) j.connectedAnchor = worldHook;
            j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked;
            j.angularXMotion = j.angularYMotion = j.angularZMotion = ConfigurableJointMotion.Limited;
            j.lowAngularXLimit = new SoftJointLimit { limit = -limit };
            j.highAngularXLimit = new SoftJointLimit { limit = limit };
            j.angularYLimit = new SoftJointLimit { limit = limit };
            j.angularZLimit = new SoftJointLimit { limit = twist };
            return j;
        }

        // ---------------------------------------------------------------- muñeco de práctica (resorte)

        /// <summary>
        /// Caja de colision del poste del muñeco (fisica-viento11): empieza a esta altura sobre el pivote, no en el suelo. Con la caja
        /// apoyada en el pivote, al inclinarse el borde de abajo se metia en el terreno; la junta no deja subir el pivote, asi que el
        /// contacto frenaba el giro (la piedra lo inclinaba 4° en vez de ~20°). Lo de abajo es la base de piedra (sin collider).
        /// </summary>
        public const float DummyPostBottom = 0.16f, DummyPostTop = 0.64f, DummyPostHalfWidth = 0.04f, DummyMaxTilt = 55f;
        /// <summary>fisica21b: resorte (N·m/rad) y amortiguador del tentetieso. Antes 160 y 7: tardaba mas de 4 s en quedarse quieto.</summary>
        public const float DummySpring = 250f, DummyDamper = 35f;

        /// <summary>
        /// smoke16 (KI-204): lugar del muñeco A y del carillón (espacio local del jardin). En (2,7; 3,4) la punta del travesaño de los brazos
        /// quedaba a ~2 cm del poste del carillón: con apenas 3° de giro lo tocaba a los 4-6° de inclinacion y la piedra del smoke lo hamacaba
        /// 4° en vez de ~20° (RESULTADOS_PC1: «muñeco 4° → 2°»). Se corre 0,5 m hacia el centro, lejos del poste y de los tubos.
        /// </summary>
        public const string ChimeClipPath = "Assets/_Project/Audio/Equipo/glass_chime.mp3";
        public static readonly Vector2 DummyA =new Vector2(2.35f, 3.75f), ChimesAt = new Vector2(3.6f, 3.2f);
        /// <summary>Poste del carillón (corrido en X local desde <see cref="ChimesAt"/>) y travesaño de los brazos del muñeco.</summary>
        public const float ChimePostX = -0.45f, ChimePostHalfWidth = 0.04f, DummyArmHalfLength = 0.42f, DummyArmHalfThick = 0.05f;

        /// <summary>Lugar libre (m, en planta) entre la punta del travesaño de un muñeco en <paramref name="dummy"/> y el poste del carillón, con el muñeco girado como sea. Publico para los tests.</summary>
        public static float DummyArmClearance(Vector2 dummy)
        {
            Vector2 post = ChimesAt + new Vector2(ChimePostX, 0f);
            float dx = Mathf.Max(0f, Mathf.Abs(dummy.x - post.x) - ChimePostHalfWidth), dz = Mathf.Max(0f, Mathf.Abs(dummy.y - post.y) - ChimePostHalfWidth);
            float reach = Mathf.Sqrt(DummyArmHalfLength * DummyArmHalfLength + DummyArmHalfThick * DummyArmHalfThick);
            return Mathf.Sqrt(dx * dx + dz * dz) - reach;
        }

        /// <summary>Altura (sobre el pivote) de la esquina mas baja del poste inclinado <paramref name="tiltDeg"/> grados. Publico para los tests.</summary>
        public static float DummyPostLowestCorner(float tiltDeg)
        {
            float a = tiltDeg * Mathf.Deg2Rad;
            return DummyPostBottom * Mathf.Cos(a) - DummyPostHalfWidth * Mathf.Sin(a);
        }

        /// <summary>Muñeco de paja sobre un poste con resorte en la base (tentetieso): el viento lo inclina, una piedra lo hamaca y vuelve.</summary>
        private static void Dummy(LowPolyMesh statics, string name, Vector2 at)
        {
            Vector3 g = L(at, 0f);
            statics.Frustum(Matrix4x4.Translate(g), 0.28f, 0.24f, -0.1f, 0.08f, 8, Stone);
            var m = new LowPolyMesh();
            m.Box(Matrix4x4.Translate(new Vector3(0f, 0.32f, 0f)), new Vector3(0.07f, 0.64f, 0.07f), DarkWood);
            m.Frustum(Matrix4x4.identity, 0.18f, 0.21f, 0.6f, 0.95f, 8, Straw);
            m.Frustum(Matrix4x4.identity, 0.21f, 0.16f, 0.95f, 1.28f, 8, StrawDark);
            m.Box(Matrix4x4.Translate(new Vector3(0f, 1.12f, 0f)), new Vector3(DummyArmHalfLength * 2f - 0.02f, 0.08f, 0.08f), DarkWood);
            foreach (float s in new[] { -1f, 1f }) m.Frustum(Matrix4x4.Translate(new Vector3(s * 0.42f, 1.04f, 0f)), 0.06f, 0.05f, 0f, 0.14f, 6, Straw);
            m.Frustum(Matrix4x4.identity, 0.08f, 0.14f, 1.3f, 1.42f, 8, Sack);
            m.Frustum(Matrix4x4.identity, 0.14f, 0.07f, 1.42f, 1.58f, 8, Sack);
            m.Box(Matrix4x4.Translate(new Vector3(0f, 1.0f, -0.205f)), new Vector3(0.16f, 0.16f, 0.02f), Red);   // blanco en el pecho, hacia el centro
            var go = Body(name, m, Ground(at), FacingCenter(at) * Quaternion.Euler(0f, 180f, 0f), 5f, 0.3f, 1.2f);
            Box(go, new Vector3(0f, (DummyPostBottom + DummyPostTop) * 0.5f, 0f), new Vector3(DummyPostHalfWidth * 2f, DummyPostTop - DummyPostBottom, DummyPostHalfWidth * 2f));
            Box(go, new Vector3(0f, 0.95f, 0f), new Vector3(0.42f, 0.68f, 0.38f));
            Box(go, new Vector3(0f, 1.12f, 0f), new Vector3(DummyArmHalfLength * 2f, DummyArmHalfThick * 2f, DummyArmHalfThick * 2f));
            Box(go, new Vector3(0f, 1.44f, 0f), new Vector3(0.26f, 0.28f, 0.26f));
            var rb = go.GetComponent<Rigidbody>();
            rb.centerOfMass = new Vector3(0f, 0.7f, 0f);
            var j = go.AddComponent<ConfigurableJoint>();
            j.anchor = Vector3.zero;
            j.autoConfigureConnectedAnchor = false;
            j.connectedAnchor = Ground(at);
            j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked;
            j.angularXMotion = j.angularYMotion = j.angularZMotion = ConfigurableJointMotion.Limited;
            j.lowAngularXLimit = new SoftJointLimit { limit = -DummyMaxTilt };
            j.highAngularXLimit = new SoftJointLimit { limit = DummyMaxTilt };
            j.angularYLimit = new SoftJointLimit { limit = DummyMaxTilt };
            j.angularZLimit = new SoftJointLimit { limit = 40f };
            j.rotationDriveMode = RotationDriveMode.Slerp;
            // 5 kg con el centro a 0,7 m tumba con ~34 N·m/rad: el resorte lo para y lo devuelve. fisica21b: con 160/7 la piedra del smoke
            // (que desde smoke16 le pega de lleno) lo llevaba al tope de 55° y a los 3 s seguia hamacandose 6-9° (el chequeo pide < 6°,
            // por eso pasaba una vez si y otra no). Con 250/35 vuelve en ~2 s (< 0,5° a los 3 s) y una rafaga lo inclina algo menos.
            j.slerpDrive = new JointDrive { positionSpring = DummySpring, positionDamper = DummyDamper, maximumForce = float.MaxValue };
            j.targetRotation = Quaternion.identity;
            Catch(go, rb, new[] { Bluff(new Vector3(0f, 0.95f, 0f), 0.26f), Bluff(new Vector3(0f, 1.44f, 0f), 0.06f) });
        }

        // ---------------------------------------------------------------- molinete (bisagra)

        /// <summary>Molinete de papel en un palito: cuatro aspas inclinadas 35° sobre una bisagra; gira con cualquier viento.</summary>
        private static void Pinwheel(LowPolyMesh statics, string name, Vector2 at, float height, Color color)
        {
            Vector3 g = L(at, 0f);
            statics.Box(Matrix4x4.Translate(g + Vector3.up * (height * 0.5f - 0.05f)), new Vector3(0.04f, height + 0.1f, 0.04f), Wood);
            Quaternion face = FacingCenter(at);
            var m = new LowPolyMesh();
            m.Frustum(Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f)), 0.03f, 0.02f, -0.03f, 0.03f, 6, Brass);
            var sails = new WindCatcher.Sail[4];
            for (int k = 0; k < 4; k++)
            {
                Quaternion spin = Quaternion.Euler(0f, 0f, 90f * k);
                Quaternion blade = spin * Quaternion.Euler(0f, 35f, 0f);
                Vector3 c = spin * new Vector3(0f, 0.13f, 0f);
                m.Box(Matrix4x4.TRS(c, blade, Vector3.one), new Vector3(0.12f, 0.2f, 0.006f), (k & 1) == 0 ? color : Color.Lerp(color, Color.white, 0.55f));
                sails[k] = Plate(c, blade * Vector3.forward, 0.024f);
            }
            Vector3 hub = Ground(at) + Vector3.up * height + face * Vector3.forward * 0.05f;   // apenas delante del palito, hacia el centro
            var go = Body(name, m, hub, face, 0.25f, 0.05f, 0.25f);
            var rb = go.GetComponent<Rigidbody>();
            rb.maxAngularVelocity = 30f;
            Box(go, Vector3.zero, new Vector3(0.36f, 0.36f, 0.04f));
            var h = go.AddComponent<HingeJoint>();
            h.anchor = Vector3.zero;
            h.axis = Vector3.forward;
            Catch(go, rb, sails, 3f);
        }

        // ---------------------------------------------------------------- carillón (tubos colgados + badajo que suena)

        private static void Chimes(LowPolyMesh statics, Vector2 at)
        {
            const float top = 2.05f;
            Vector3 g = L(at, 0f);
            StaticBox(statics, g + new Vector3(ChimePostX, top * 0.5f, 0f), new Vector3(ChimePostHalfWidth * 2f, top + 0.05f, ChimePostHalfWidth * 2f), DarkWood);
            statics.Box(Matrix4x4.Translate(g + new Vector3(-0.2f, top + 0.02f, 0f)), new Vector3(0.6f, 0.06f, 0.06f), DarkWood);
            statics.Frustum(Matrix4x4.Translate(g + new Vector3(0f, top - 0.02f, 0f)), 0.17f, 0.17f, -0.03f, 0.0f, 10, Wood);
            Vector3 center = Ground(at) + Vector3.up * (top - 0.05f);
            float[] lengths = { 0.72f, 0.64f, 0.56f, 0.5f, 0.44f };
            for (int i = 0; i < lengths.Length; i++)
            {
                float a = i * Mathf.PI * 2f / lengths.Length;
                Vector3 hook = center + site.rotation * new Vector3(Mathf.Cos(a) * 0.13f, 0f, Mathf.Sin(a) * 0.13f);
                var tm = new LowPolyMesh();
                tm.Box(Matrix4x4.Translate(new Vector3(0f, -0.06f, 0f)), new Vector3(0.006f, 0.12f, 0.006f), Iron);
                tm.Frustum(Matrix4x4.identity, 0.022f, 0.022f, -0.12f - lengths[i], -0.12f, 8, Brass);
                var go = Body($"WindGarden_Chime_{i}", tm, hook, site.rotation, 0.25f, 0.1f, 0.15f);
                Box(go, new Vector3(0f, -0.12f - lengths[i] * 0.5f, 0f), new Vector3(0.045f, lengths[i], 0.045f));
                Swing(go, Vector3.zero, null, hook, 40f);
                Catch(go, go.GetComponent<Rigidbody>(), new[] { Bluff(new Vector3(0f, -0.12f - lengths[i] * 0.5f, 0f), 0.035f) });
            }
            // Badajo: disco al medio de los tubos y, abajo, una vela de madera que el viento empuja.
            var cm = new LowPolyMesh();
            cm.Box(Matrix4x4.Translate(new Vector3(0f, -0.25f, 0f)), new Vector3(0.006f, 0.5f, 0.006f), Iron);
            cm.Frustum(Matrix4x4.identity, 0.07f, 0.07f, -0.52f, -0.48f, 10, Wood);
            cm.Box(Matrix4x4.Translate(new Vector3(0f, -0.85f, 0f)), new Vector3(0.006f, 0.6f, 0.006f), Iron);
            cm.Box(Matrix4x4.Translate(new Vector3(0f, -1.2f, 0f)), new Vector3(0.22f, 0.16f, 0.008f), Blue);
            var clapper = Body("WindGarden_Chime_Clapper", cm, center, site.rotation, 0.3f, 0.1f, 0.2f);
            var disc = clapper.AddComponent<SphereCollider>();
            disc.center = new Vector3(0f, -0.5f, 0f);
            disc.radius = 0.07f;
            Swing(clapper, Vector3.zero, null, center, 45f, 45f);
            Catch(clapper, clapper.GetComponent<Rigidbody>(), new[] { Plate(new Vector3(0f, -1.2f, 0f), Vector3.forward, 0.035f), Bluff(new Vector3(0f, -1.2f, 0f), 0.02f) }, 4f);
            var source = clapper.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.minDistance = 1.5f;
            source.maxDistance = 20f;
            // audio21: la campanilla de vidrio del equipo (antes golpes de vidrio de Kenney); BellRinger le varía el pitch en cada toque.
            var clips = new[] { UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(ChimeClipPath) };
            var ringer = clapper.AddComponent<BellRinger>();
            var so = new UnityEditor.SerializedObject(ringer);
            so.FindProperty("source").objectReferenceValue = source;
            var arr = so.FindProperty("clips");
            arr.arraySize = clips.Length;
            for (int i = 0; i < clips.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
            so.FindProperty("minSpeed").floatValue = 0.25f;
            so.FindProperty("fullSpeed").floatValue = 1.5f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- pórtico: péndulo con cadena y aro colgante

        private static void Gallows(LowPolyMesh statics, Vector2 a, Vector2 b)
        {
            const float top = 2.3f;
            foreach (var p in new[] { a, b })
                StaticBox(statics, L(p, top * 0.5f - 0.1f), new Vector3(0.12f, top + 0.2f, 0.12f), DarkWood);
            Vector3 la = L(a, top), lb = L(b, top);
            float beamY = Mathf.Max(la.y, lb.y) + 0.04f;
            Vector3 mid = (la + lb) * 0.5f; mid.y = beamY;
            statics.Box(Matrix4x4.Translate(mid), new Vector3(Mathf.Abs(lb.x - la.x) + 0.3f, 0.1f, 0.12f), DarkWood);

            // Péndulo: cadena de 4 eslabones y una bola de piedra de 3 kg.
            Vector3 hook = site.TransformPoint(new Vector3(Mathf.Lerp(a.x, b.x, 0.25f), beamY - 0.05f, a.y));
            Rigidbody prev = null;
            Vector3 at = hook;
            for (int i = 0; i < 4; i++)
            {
                var lm = new LowPolyMesh();
                lm.Box(Matrix4x4.Translate(new Vector3(0f, -0.12f, 0f)), new Vector3(0.05f, 0.22f, 0.02f), Iron);
                lm.Box(Matrix4x4.Translate(new Vector3(0f, -0.12f, 0f)), new Vector3(0.02f, 0.14f, 0.05f), Iron);
                var link = Body($"WindGarden_Chain_{i}", lm, at, site.rotation, 0.4f, 0.05f, 0.1f);
                Box(link, new Vector3(0f, -0.12f, 0f), new Vector3(0.05f, 0.24f, 0.05f));
                Swing(link, Vector3.zero, prev, at, 70f, 30f);
                prev = link.GetComponent<Rigidbody>();
                at += Vector3.down * 0.25f;
            }
            var bm = new LowPolyMesh();
            bm.Frustum(Matrix4x4.identity, 0.1f, 0.17f, -0.17f, 0f, 10, Stone);
            bm.Frustum(Matrix4x4.identity, 0.17f, 0.1f, -0.34f, -0.17f, 10, Stone * 0.9f);
            var ball = Body("WindGarden_Pendulum", bm, at, site.rotation, 3f, 0.05f, 0.1f);
            var sc = ball.AddComponent<SphereCollider>();
            sc.center = new Vector3(0f, -0.17f, 0f);
            sc.radius = 0.17f;
            Swing(ball, Vector3.zero, prev, at, 70f, 30f);
            Catch(ball, ball.GetComponent<Rigidbody>(), new[] { Bluff(new Vector3(0f, -0.17f, 0f), 0.09f) }, 4f);

            // Aro colgante de 0,45 m con cintas: se hamaca, gira y se le puede tirar una piedra por adentro.
            Vector3 ringHook = site.TransformPoint(new Vector3(Mathf.Lerp(a.x, b.x, 0.75f), beamY - 0.05f, a.y));
            const float ringR = 0.45f, ropeLen = 0.4f;
            var rm = new LowPolyMesh();
            rm.Box(Matrix4x4.Translate(new Vector3(0f, -ropeLen * 0.5f, 0f)), new Vector3(0.015f, ropeLen, 0.015f), Sack);
            for (int k = 0; k < 12; k++)
            {
                float ang = k * 30f;
                Vector3 c = new Vector3(Mathf.Sin(ang * Mathf.Deg2Rad) * ringR, -ropeLen - ringR + Mathf.Cos(ang * Mathf.Deg2Rad) * ringR, 0f);
                rm.Box(Matrix4x4.TRS(c, Quaternion.Euler(0f, 0f, -ang), Vector3.one), new Vector3(0.25f, 0.05f, 0.05f), (k & 1) == 0 ? Red : Yellow);
            }
            for (int k = 0; k < 3; k++)
                rm.Box(Matrix4x4.Translate(new Vector3((k - 1) * 0.18f, -ropeLen - ringR * 2f - 0.15f, 0f)), new Vector3(0.05f, 0.3f, 0.004f), k == 1 ? Blue : Green);
            var ring = Body("WindGarden_Hoop", rm, ringHook, site.rotation, 1.2f, 0.1f, 0.3f);
            for (int k = 0; k < 12; k++)
            {
                float ang = k * 30f;
                var c = new GameObject($"WindGarden_Hoop_Col_{k}");
                c.transform.SetParent(ring.transform, false);
                c.transform.localPosition = new Vector3(Mathf.Sin(ang * Mathf.Deg2Rad) * ringR, -ropeLen - ringR + Mathf.Cos(ang * Mathf.Deg2Rad) * ringR, 0f);
                c.transform.localRotation = Quaternion.Euler(0f, 0f, -ang);
                c.AddComponent<BoxCollider>().size = new Vector3(0.25f, 0.05f, 0.05f);
            }
            Swing(ring, Vector3.zero, null, ringHook, 50f, 60f);
            Catch(ring, ring.GetComponent<Rigidbody>(), new[] { Plate(new Vector3(0f, -ropeLen - ringR * 2f - 0.15f, 0f), Vector3.forward, 0.05f), Bluff(new Vector3(0f, -ropeLen - ringR, 0f), 0.06f) }, 4f);
        }

        // ---------------------------------------------------------------- banderín de tela articulada (cadena de bisagras)

        private static void Banner(LowPolyMesh statics, Vector2 at)
        {
            const float top = 2.1f, segH = 0.3f, segW = 0.42f;
            Vector3 g = L(at, 0f);
            StaticBox(statics, g + Vector3.up * (top * 0.5f + 0.05f), new Vector3(0.07f, top + 0.1f, 0.07f), DarkWood);
            Vector3 arm = site.TransformDirection(Vector3.right);   // el brazo sale hacia el lado del chorro
            statics.Box(Matrix4x4.Translate(g + Vector3.up * top + Vector3.right * 0.3f), new Vector3(0.62f, 0.05f, 0.05f), DarkWood);
            Vector3 hang = Ground(at) + Vector3.up * (top - 0.03f) + arm * 0.32f;
            Color[] tones = { Red, Yellow, Blue, Green };
            Rigidbody prev = null;
            for (int i = 0; i < 4; i++)
            {
                var sm = new LowPolyMesh();
                sm.Box(Matrix4x4.Translate(new Vector3(0f, -segH * 0.5f, 0f)), new Vector3(segW - i * 0.04f, segH - 0.01f, 0.008f), tones[i]);
                Vector3 pos = hang + Vector3.down * (segH * i);
                var seg = Body($"WindGarden_Banner_{i}", sm, pos, site.rotation, 0.06f, 0.6f, 0.4f);
                Box(seg, new Vector3(0f, -segH * 0.5f, 0f), new Vector3(segW - i * 0.04f, segH, 0.02f));
                var h = seg.AddComponent<HingeJoint>();
                h.anchor = Vector3.zero;
                h.axis = Vector3.right;
                h.connectedBody = prev;
                if (prev == null) { h.autoConfigureConnectedAnchor = false; h.connectedAnchor = pos; }
                h.useLimits = true;
                h.limits = new JointLimits { min = -75f, max = 75f };
                Catch(seg, seg.GetComponent<Rigidbody>(), new[] { Plate(new Vector3(0f, -segH * 0.5f, 0f), Vector3.forward, (segW - i * 0.04f) * segH) });
                prev = seg.GetComponent<Rigidbody>();
            }
        }

        // ---------------------------------------------------------------- puerta con resorte (bisagra + resorte)

        private static void Door(LowPolyMesh statics, Vector2 at)
        {
            const float w = 0.9f, h = 1.4f, bottom = 0.15f;
            Quaternion face = FacingCenter(at);
            Quaternion localFace = Quaternion.Inverse(site.rotation) * face;
            Vector3 g = L(at, 0f);
            Vector3 right = localFace * Vector3.right;
            foreach (float s in new[] { -1f, 1f })
                StaticBox(statics, g + right * (s * (w * 0.5f + 0.06f)) + Vector3.up * ((bottom + h + 0.1f) * 0.5f), new Vector3(0.08f, bottom + h + 0.1f, 0.08f), DarkWood, localFace);
            statics.Box(Matrix4x4.TRS(g + Vector3.up * (bottom + h + 0.12f), localFace, Vector3.one), new Vector3(w + 0.24f, 0.08f, 0.1f), DarkWood);
            var dm = new LowPolyMesh();
            for (int k = 0; k < 5; k++)
                dm.Box(Matrix4x4.Translate(new Vector3(w * 0.5f, h * (k + 0.5f) / 5f, 0f)), new Vector3(w - 0.02f, h / 5f - 0.02f, 0.035f), (k & 1) == 0 ? Wood : Color.Lerp(Wood, Yellow, 0.25f));
            dm.Box(Matrix4x4.Translate(new Vector3(w * 0.5f, h * 0.5f, 0f)), new Vector3(0.06f, h, 0.045f), DarkWood);
            Vector3 hinge = Ground(at) + Vector3.up * bottom + face * Vector3.right * (-w * 0.5f);
            var door = Body("WindGarden_Door", dm, hinge, face, 3f, 0.2f, 0.4f);
            Box(door, new Vector3(w * 0.5f, h * 0.5f, 0f), new Vector3(w, h, 0.05f));
            var j = door.AddComponent<HingeJoint>();
            j.anchor = Vector3.zero;
            j.axis = Vector3.up;
            j.autoConfigureConnectedAnchor = false;
            j.connectedAnchor = hinge;
            j.useSpring = true;
            j.spring = new JointSpring { spring = 35f, damper = 2f, targetPosition = 0f };
            j.useLimits = true;
            j.limits = new JointLimits { min = -110f, max = 110f };
            Catch(door, door.GetComponent<Rigidbody>(), new[] { Plate(new Vector3(w * 0.5f, h * 0.5f, 0f), Vector3.forward, w * h) });
        }

        // ---------------------------------------------------------------- piedras para tirar

        private static void Rocks(Vector2 at)
        {
            for (int i = 0; i < 6; i++)
            {
                float s = 0.11f + 0.025f * (i % 3);
                // piedras-flores14: roca de verdad (octaedro subdividido, normales suaves) en vez de dos cajas; cabe en el mismo collider.
                var rm = MapBuilder.RockShape(20 + i, 1, new Vector3(s * 0.55f, s * 0.62f, s * 0.55f));
                Vector2 p = at + new Vector2((i % 3) * 0.24f, (i / 3) * 0.24f);
                var go = MapBuilder.Place($"WindGarden_Rock_{i}", site, MapBuilder.SaveMesh(rm.Build($"WindGarden_Rock_{i}")), MapBuilder.RockMaterial(), Ground(p) + Vector3.up * (s * 0.5f + 0.02f), site.rotation * Quaternion.Euler(0f, 40f * i, 0f));
                go.AddComponent<BoxCollider>().size = new Vector3(s * 1.3f, s, s * 1.1f);
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = 0.8f + 0.25f * i;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                var movable = go.AddComponent<Movable>();
                var so = new UnityEditor.SerializedObject(movable);
                so.FindProperty("objectName").stringValue = "piedra";
                so.ApplyModifiedPropertiesWithoutUndo();
                go.AddComponent<Respawnable>();
            }
        }
    }
}
