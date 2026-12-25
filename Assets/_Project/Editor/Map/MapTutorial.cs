using UnityEditor;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.World;
using SpellSimulator.World.Map;
using SpellSimulator.Lab;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Torre-tutorial (Docs/MAPA_FLUJO_PLAN.md, §17). Genera, bajo <c>TowerTutorial</c> (al pie de la torre):
    /// - la barrera magica (prisma de colliders por fuera del muro + rejas de luz en la terraza y en la puerta) y la palanca
    ///   de salteo, que solo existen mientras el tutorial esta activo;
    /// - un farol por nivel (se enciende al pasarlo; malla emisiva, sin luz);
    /// - nivel 1, la terraza (movilidad basica): barandas en el hueco, un murete para saltar, una viga para pasar agachado y tres carteles fijos en los postes del techo;
    /// - nivel 2, el piso 2 (mover objetos): baranda en el hueco de la rampa, una pila de cajas y un barril sobre el descanso y dos notas;
/// - nivel 3, el piso 1 (dibujo): la misma baranda, siete estaciones y una puerta con bisagra y traba que tapa la bajada (la abre la piedra, pisos24).
    /// Angulos como en TowerBuilder: 0 = este, 90 = norte, 270 = sur (puerta).
    /// </summary>
    public static class MapTutorial
    {
        public const string RootName = "TowerTutorial";

        /// <summary>
        /// Terraza: el hueco de la rampa va de HoleFrom a HoleTo (la rampa llega arriba en 180, al oeste). Se empieza justo donde termina
        /// el hueco (terraza18: a 50 grados, con todo el ancho de la terraza; antes en el balcon angosto del norte).
        /// El camino del oeste esta cerrado por una valla alta (FenceAngle); el del este es un recorrido en serie que cruza todo el
        /// ancho de la terraza: primero una viga baja (BeamAngle: hay que agacharse) y despues un muro bajo (JumpWallAngle: hay que saltar).
        /// </summary>
        public const float HoleFrom = 61f, HoleTo = 180f;
        public const float FenceAngle = 115f + TerraceRules.TutorialShift, BeamAngle = TerraceRules.BeamAngle, JumpWallAngle = TerraceRules.JumpWallAngle;
        /// <summary>La viga y el muro van de la baranda del hueco (al otro lado del centro) hasta el parapeto: no se les da la vuelta por el medio.</summary>
        public const float ObstacleFrom = TowerBuilder.RampInner;
        public const float LowWallHeight = 0.7f, BeamClearance = 1.3f, FenceHeight = 2.4f;

        /// <summary>
        /// Piso 2: la rampa de arriba llega en 0 (este) y la de abajo sale en 180 (oeste); la plaza sur queda entre las dos.
        /// La pila tapa el descanso en PileAngle y la baranda cierra el borde del hueco hasta RailEnd: para bajar hay que mover la pila.
        /// </summary>
        public const float PileAngle = 198f, RailEnd = 205f, RailHeight = 1f;
        /// <summary>
        /// barandas23 (Tamara eligio la opcion A, 2026-12-09): las barandas del tutorial se pueden saltar siempre, tambien las del hueco y
        /// las del centro (antes 2,2 m, paredes invisibles). Quien se tira por el hueco se saltea pasos, y esta bien asi.
        /// </summary>
        public const float RailColliderHeight = TowerBuilder.JumpableRail;
        /// <summary>Collider de la reja del paso al centro (barrotes de ~1,9 m que se ven): esa sigue cerrando hasta agacharse y saltar.</summary>
        public const float GateColliderHeight = 2.2f;
        public const string PropsName = "TutorialProps";

        /// <summary>
        /// Piso 1: igual que el piso 2 (misma baranda), pero la bajada la tapa una puerta de madera en StoneDoorAngle, de pared a baranda.
        /// pisos24 (Tamara): antes una cortina que se abria sola al lanzar el primer hechizo; ahora la puerta se abre USANDO la piedra que sale
        /// del atril 7 (World.StoneDoor): bisagra con fisica y una traba del lado de atras que solo suelta un golpe fuerte de la piedra.
        /// </summary>
        public const float StoneDoorAngle = 195f, StoneDoorHeight = 2.3f, StoneDoorLift = 0.08f, StoneDoorThickness = 0.08f, StoneDoorMass = 60f;
        public const string StoneDoorName = "TutorialStoneDoor";

        /// <summary>
        /// Planta baja: la puerta empieza trabada y se destraba con el viento: un sensor invisible delante de la hoja (el «pestillo», 270).
        /// El contrapeso (arte-mapa3) y la piedra rompible con Crush (arte-mapa4b, Tamara: «es feo») se sacaron.
        /// </summary>
        public const float LatchAngle = 270f;
        /// <summary>Separacion (m) entre la barra del pestillo y el muro: la barra cruza la puerta por dentro (la hoja abre hacia adentro y choca con ella).</summary>
        public const float LatchGap = 0.4f;
        public const string DoorLatchesName = "DoorLatches";

        /// <summary>Color de la plantilla fantasma de cada tutorial: viento azul, tierra marron.</summary>
        private static readonly Color WindGhost = new Color(0.25f, 0.5f, 0.95f, 0.75f), EarthGhost = new Color(0.62f, 0.4f, 0.18f, 0.85f);
        private static readonly Color Wood = new Color(0.5f, 0.33f, 0.2f);
        private static readonly Color WoodDark = new Color(0.3f, 0.19f, 0.12f);
        private static readonly Color Stone = new Color(0.62f, 0.58f, 0.52f);
        private static readonly Color Iron = new Color(0.2f, 0.2f, 0.23f);
        private static readonly Color Brass = new Color(0.72f, 0.56f, 0.28f);
        private static readonly Color GlassOff = new Color(0.28f, 0.26f, 0.24f);
        private static readonly Color Magic = new Color(1.5f, 0.7f, 2.6f);
        /// <summary>Llama de los faroles encendidos: HDR mas fuerte que el farol comun de la torre (el emisivo la hace brillar sin luz real).</summary>
        private static readonly Color LampLit = new Color(3.8f, 2.6f, 1.1f);
        private static readonly Color LeverRed = new Color(0.72f, 0.16f, 0.12f);

        public static TowerTutorial Build(Transform map, Material material, Vector3 origin)
        {
            Transform old = map.Find(RootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject(RootName);
            root.transform.SetParent(map, false);
            root.transform.position = origin;

            var activeOnly = new GameObject("TutorialActive");
            activeOnly.transform.SetParent(root.transform, false);
            Barrier(activeOnly.transform, material);
            SkipLever(activeOnly.transform, material);
            RestartLever(root.transform, material);   // mapa28: fuera de TutorialActive, existe siempre
            TerraceGate(activeOnly.transform, material, out var gate, out var crouchGlow, out var jumpGlow);
            TerraceCenterBarrier center = CenterGate(activeOnly.transform, material);
            MapBarrierCurtains.AddAll(root.transform);   // barreras14: velo con runas, ondas y chispas entre los barrotes

            GameObject[] glows = Lamps(root.transform, material);
            Terrace(root.transform, material);
            var props = new GameObject(PropsName).transform;
            props.SetParent(root.transform, false);
            ObjectsFloor(root.transform, props, material);
            MagicFloor(root.transform, props, material);
            DoorLocks(root.transform, props, material, out var latches);

            var tutorial = root.AddComponent<TowerTutorial>();
            tutorial.Configure(activeOnly, glows, props);
            tutorial.ConfigureTerrace(gate, crouchGlow, jumpGlow, center);
            var doorGo = GameObject.Find("TowerDoor");
            tutorial.ConfigureDoor(doorGo != null ? doorGo.GetComponent<TowerDoor>() : null, latches, null);   // sin piedra (arte-mapa4b)
            // En la escena queda apagado: solo se enciende al elegir «Hacer el tutorial».
            activeOnly.SetActive(false);
            EditorUtility.SetDirty(tutorial);
            Debug.Log("[Mapa] torre-tutorial: barrera, palanca de salteo, 4 faroles, terraza, piso 2, piso 1 y la puerta");
            return tutorial;
        }

        // ---------------------------------------------------------------- barrera

        private static void Barrier(Transform parent, Material material)
        {
            const int sides = TowerBuilder.Sides;
            float step = 360f / sides;
            float width = 2f * TutorialRules.BarrierRadius * Mathf.Tan(step * 0.5f * Mathf.Deg2Rad) + 0.15f;
            float top = TowerBuilder.TerraceY + 5f, bottom = -1.5f;
            for (int s = 0; s < sides; s++)
            {
                float angle = (s + 0.5f) * step;
                var wall = new GameObject($"BarrierWall_{s}");
                wall.transform.SetParent(parent, false);
                wall.transform.localPosition = TowerBuilder.Polar(TutorialRules.BarrierRadius + 0.15f, angle, (top + bottom) * 0.5f);
                wall.transform.localRotation = Quaternion.Euler(0f, TowerBuilder.TangentYaw(angle), 0f);
                wall.AddComponent<BoxCollider>().size = new Vector3(width, top - bottom, 0.3f);
            }

            // Rejas de luz: sobre las almenas de la terraza y delante de la puerta.
            var b = new LowPolyMesh();
            float y0 = TowerBuilder.TerraceY + TowerBuilder.ParapetHeight, y1 = TowerBuilder.TerraceY + 3.3f;
            const int bars = 60;
            for (int i = 0; i < bars; i++)
            {
                float angle = i * 360f / bars;
                b.Box(Matrix4x4.Translate(TowerBuilder.Polar(TowerBuilder.TerraceRadius + 0.25f, angle, (y0 + y1) * 0.5f)), new Vector3(0.035f, y1 - y0, 0.035f), Magic);
            }
            foreach (float y in new[] { y0 + 0.55f, y1 - 0.4f })
                for (int i = 0; i < bars; i++)
                {
                    float a0 = i * 360f / bars, a1 = (i + 1) * 360f / bars;
                    Vector3 p0 = TowerBuilder.Polar(TowerBuilder.TerraceRadius + 0.25f, a0, y), p1 = TowerBuilder.Polar(TowerBuilder.TerraceRadius + 0.25f, a1, y);
                    b.Box(Matrix4x4.TRS((p0 + p1) * 0.5f, Quaternion.LookRotation(p1 - p0), Vector3.one), new Vector3(0.03f, 0.03f, (p1 - p0).magnitude), Magic);
                }
            for (int i = 0; i < 6; i++)
            {
                float x = (i - 2.5f) * TowerBuilder.DoorWidth / 5f;
                b.Box(Matrix4x4.Translate(new Vector3(x, TowerBuilder.DoorHeight * 0.5f, -(TowerBuilder.BaseRadius + 0.1f))),
                    new Vector3(0.035f, TowerBuilder.DoorHeight, 0.035f), Magic);
            }
            var cage = MapBuilder.Place("BarrierCage", parent, MapBuilder.SaveMesh(b.Build("Tutorial_BarrierCage")), material,
                parent.position, Quaternion.identity);
            cage.isStatic = false;
        }

        // ---------------------------------------------------------------- palanca de salteo

        private const string SkipLeverModel = WhaProps.Furniture + "SM_Palanca_Salteo";
        /// <summary>Pieza del modelo que es el brazo (varilla, mango y perilla): la que gira.</summary>
        private const string SkipLeverArmPiece = "P_Palanca";
        /// <summary>Eje de la palanca (local del pie, m): AXLE de palanca.py.</summary>
        private static readonly Vector3 SkipLeverAxle = new Vector3(0f, 0.985f, 0f);
        /// <summary>Perilla en el espacio del mango (m): 0,44 m por ARM_DIR, inclinado 22° hacia quien llega (-Z).</summary>
        private static readonly Vector3 SkipLeverKnob = new Vector3(0f, 0.44f * 0.927f, -0.44f * 0.375f);
        /// <summary>Tope de abajo (grados, eje X local): el brazo baja 45° más hacia quien llega (-Z), de -22° a -67° de la vertical.</summary>
        private const float SkipLeverDownAngle = -45f;

        /// <summary>Piezas de relieve con el texto «SALTEAR TUTORIAL» de la placa del modelo (palanca.py): la gemela de «Volver al tutorial» no las lleva.</summary>
        private const string SkipLeverTextPiece = "P_Texto";

        /// <summary>
        /// Mallas del cuerpo (<paramref name="b"/>) y del brazo con el pivote en el eje (<paramref name="hb"/>) de la palanca WHA. mapa28:
        /// <paramref name="plaqueText"/> false deja la placa en blanco (la gemela de volver al tutorial no puede decir «SALTEAR TUTORIAL»).
        /// </summary>
        private static void LeverMeshes(bool plaqueText, out LowPolyMesh b, out LowPolyMesh hb)
        {
            b = new LowPolyMesh();
            hb = new LowPolyMesh();
            // Modelo WHA (Tools/Blender/WHA/palanca.py): pie de madera oscura con fajas de latón, placa «SALTEAR TUTORIAL» del lado del
            // jugador (-Z) y brazo de latón con mango claro, inclinado -22° como el de antes. Entra en el mismo BoxCollider.
            // palancas17: el brazo (pieza P_Palanca) va en su propio objeto «Handle», con el pivote en el eje, para que PullLever lo baje.
            Matrix4x4 toAxle = Matrix4x4.Translate(-SkipLeverAxle);
            if (AssetDatabase.LoadAssetAtPath<GameObject>($"{WhaProps.Folder}/{SkipLeverModel}.fbx") != null)
            {
                bool text = plaqueText;
                WhaProps.BakePieces(b, SkipLeverModel, Matrix4x4.identity, null,
                    n => !n.StartsWith(SkipLeverArmPiece, System.StringComparison.Ordinal) && (text || !n.StartsWith(SkipLeverTextPiece, System.StringComparison.Ordinal)));
                WhaProps.BakePieces(hb, SkipLeverModel, toAxle, null, n => n.StartsWith(SkipLeverArmPiece, System.StringComparison.Ordinal));
            }
            else
            {
                b.Box(Matrix4x4.Translate(new Vector3(0f, 0.45f, 0f)), new Vector3(0.3f, 0.9f, 0.3f), Stone, Stone * 0.9f);
                b.Box(Matrix4x4.Translate(new Vector3(0f, 0.93f, 0f)), new Vector3(0.38f, 0.06f, 0.38f), Iron);
                hb.Box(toAxle * Matrix4x4.TRS(new Vector3(0f, 1.14f, -0.06f), Quaternion.Euler(-22f, 0f, 0f), Vector3.one), new Vector3(0.05f, 0.42f, 0.05f), Iron);
                hb.Box(toAxle * Matrix4x4.Translate(new Vector3(0f, 1.36f, -0.14f)), new Vector3(0.13f, 0.13f, 0.13f), LeverRed);
            }
        }

        /// <summary>Cuerpo con su BoxCollider y brazo «Handle» de una palanca; el componente de la acción se agrega ANTES de <see cref="PullLever"/> (toma su ILeverTarget en Awake).</summary>
        private static GameObject PlaceLever(Transform parent, Material material, string name, string meshName, LowPolyMesh b, LowPolyMesh hb, Vector3 at, Quaternion rotation)
        {
            var go = MapBuilder.Place(name, parent, MapBuilder.SaveMesh(b.Build(meshName)), material, at, rotation);
            go.isStatic = false;
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.72f, -0.04f);
            col.size = new Vector3(0.42f, 1.46f, 0.46f);
            return go;
        }

        private static void AddLeverHandle(GameObject go, Material material, string handleMeshName, LowPolyMesh hb)
        {
            var handle = MapBuilder.Place("Handle", go.transform, MapBuilder.SaveMesh(hb.Build(handleMeshName)), material,
                go.transform.TransformPoint(SkipLeverAxle), go.transform.rotation);
            handle.isStatic = false;
            go.AddComponent<PullLever>().Configure(handle.transform, 0f, SkipLeverDownAngle, SkipLeverKnob);
        }

        private static void SkipLever(Transform parent, Material material)
        {
            LeverMeshes(true, out LowPolyMesh b, out LowPolyMesh hb);
            Vector3 at = parent.position + TowerBuilder.Polar(7.4f, 102f + TerraceRules.TutorialShift, TowerBuilder.TerraceY);
            Vector3 spawn = SpawnPoint(parent);
            Vector3 toSpawn = spawn - at;
            toSpawn.y = 0f;
            var go = PlaceLever(parent, material, "TutorialSkipLever", "Tutorial_SkipLever", b, hb, at, Quaternion.LookRotation(-toSpawn.normalized));
            go.AddComponent<TutorialSkipLever>();
            AddLeverHandle(go, material, "Tutorial_SkipLever_Handle", hb);
            // Cartel contra el parapeto, entre la palanca y la valla (torre23; antes en el poste del techo de al lado, en medio del paso).
            TerraceCard(parent, material, "Note_Tutorial_Skip", TerraceRules.SkipCardAngle, TowerBuilder.TerraceY, spawn - parent.position, "<b>Saltear tutorial</b>", "[E] en la palanca: al Nexo");
        }

        // ---------------------------------------------------------------- palanca de «Volver al tutorial» (mapa28)

        public const string RestartLeverName = "TutorialRestartLever", RestartCardName = "Note_Tutorial_Restart";
        /// <summary>Radio (m) y ángulo (grados, 270 = la puerta) de la palanca de volver al tutorial: a un costado del camino de salida, a 2 m de su eje.</summary>
        private const float RestartLeverRadius = 7.6f, RestartLeverAngle = TutorialRules.DoorAngle + 15f;

        /// <summary>
        /// mapa28 (Tamara: «una palanca justo a la salida de la torre que permita volver al tutorial»): copia del modelo y de la función de la palanca de
        /// saltear, pero FUERA de <c>TutorialActive</c> (existe siempre), sobre el terreno a un costado del camino de salida y de cara a él, con su cartel
        /// «Volver al tutorial» (ícono de palanca) en un poste detrás. Al bajarla hasta el tope llama a <c>TutorialRestart.Restart()</c>.
        /// </summary>
        private static void RestartLever(Transform parent, Material material)
        {
            foreach (string stale in new[] { RestartLeverName, RestartCardName })
            {
                Transform old = parent.Find(stale);
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }
            LeverMeshes(false, out LowPolyMesh b, out LowPolyMesh hb);
            Vector3 origin = parent.position;
            Vector3 flat = TowerBuilder.Polar(RestartLeverRadius, RestartLeverAngle, 0f);
            Vector3 at = MapBuilder.Ground(origin.x + flat.x, origin.z + flat.z);
            // De cara al eje del camino de salida (el centro de la puerta, a la misma distancia): quien sale ve la placa y el brazo de perfil.
            Vector3 path = origin + TowerBuilder.Polar(RestartLeverRadius, TutorialRules.DoorAngle, 0f);
            Vector3 toPath = path - at;
            toPath.y = 0f;
            Quaternion rot = Quaternion.LookRotation(-toPath.normalized);
            var go = PlaceLever(parent, material, RestartLeverName, "Tutorial_RestartLever", b, hb, at, rot);
            go.AddComponent<TutorialRestartLever>();
            AddLeverHandle(go, material, "Tutorial_RestartLever_Handle", hb);

            // Cartel: arriba y 0,4 m detrás de la palanca (por encima del brazo), en un poste que baja hasta el piso.
            Vector3 back = -toPath.normalized;
            const float signY = 1.95f, signBack = 0.4f;
            Vector3 cardAt = at + back * signBack + Vector3.up * signY;
            var card = Note(parent, material, RestartCardName, cardAt, cardAt + toPath.normalized, "<b>Volver al tutorial</b>\n[E] en la palanca", CardWidth, CardHeight, 0.62f, false, false);
            var post = new LowPolyMesh();
            post.Box(Matrix4x4.Translate(new Vector3(0f, -signY * 0.5f, NoteDepth * 0.5f + 0.05f)), new Vector3(0.08f, signY, 0.06f), CanvasDesigns.SignPost);
            var postGo = MapBuilder.Place("Stake", card.transform, MapBuilder.SaveMesh(post.Build("Tutorial_RestartCardStake")), material, card.transform.position, card.transform.rotation);
            postGo.isStatic = true;
        }

        // ---------------------------------------------------------------- reja de la terraza

        /// <summary>
        /// Reja de luz que tapa la rampa entre las barandas del hueco (se apaga al agacharse bajo la viga y saltar el muro) y dos faroles testigo,
        /// uno junto a la viga y otro junto al muro, que se encienden al hacer cada cosa.
        /// </summary>
        private static void TerraceGate(Transform parent, Material material, out GameObject gate, out GameObject crouchGlow, out GameObject jumpGlow)
        {
            float y = TowerBuilder.TerraceY;
            float a = TerraceRules.GateAngle;
            var b = new LowPolyMesh();
            const float bottom = -0.4f, top = 3f, r0 = TowerBuilder.RampInner - 0.1f, r1 = TowerBuilder.TerraceRadius + 0.05f;
            int bars = 14;
            for (int i = 0; i <= bars; i++)
            {
                float r = Mathf.Lerp(r0, r1, i / (float)bars);
                b.Box(Matrix4x4.Translate(TowerBuilder.Polar(r, a, y + (bottom + top) * 0.5f)), new Vector3(0.05f, top - bottom, 0.05f), Magic);
            }
            foreach (float h in new[] { 0.3f, 1.2f, 2.1f, top - 0.1f })
            {
                Vector3 p0 = TowerBuilder.Polar(r0, a, y + h), p1 = TowerBuilder.Polar(r1, a, y + h);
                b.Box(Matrix4x4.TRS((p0 + p1) * 0.5f, Quaternion.LookRotation(p1 - p0), Vector3.one), new Vector3(0.04f, 0.04f, (p1 - p0).magnitude), Magic);
            }
            var go = MapBuilder.Place("TerraceGate", parent, MapBuilder.SaveMesh(b.Build("Tutorial_TerraceGate")), material, parent.position, Quaternion.identity);
            go.isStatic = false;
            var col = new GameObject("GateCollider");
            col.transform.SetParent(go.transform, false);
            col.transform.localPosition = TowerBuilder.Polar((r0 + r1) * 0.5f, a, y + 0.5f);
            col.transform.localRotation = Quaternion.Euler(0f, -a, 0f);
            col.AddComponent<BoxCollider>().size = new Vector3(r1 - r0 + 0.1f, 6f, 0.3f);
            gate = go;

            // farol22 (Tamara, 4.ª vez): ningún farol en la viga, en el muro ni en el paso. Los testigos de agacharse y saltar ya no son
            // farolitos (estaban sobre la viga y sobre el muro, r 5,0, en medio del paso): son el marco de luz del cartel que explica cada
            // cosa, clavado en su poste del techo. Se enciende igual (TutorialLampGlow, el mismo GameObject que recibe TowerTutorial).
            crouchGlow = CardGlow(parent, material, "TerraceCheck_Crouch", CrouchCardAngle, y, CrouchCardViewer(y));
            jumpGlow = CardGlow(parent, material, "TerraceCheck_Jump", JumpCardAngle, y, JumpCardViewer(y));
        }

        /// <summary>
        /// Barrera de luz en el hueco de la baranda interior (TerraceRules.CenterGateAngle): tapa el paso al disco central de cristal hasta que el
        /// jugador se agacho y salto (Tamara, 2026-12-07). Barrotes con la base en el piso (se hunden al abrirse), un aro de luz que sube y un collider.
        /// Va bajo TutorialActive: fuera del tutorial no existe y el paso queda libre.
        /// </summary>
        private static TerraceCenterBarrier CenterGate(Transform parent, Material material)
        {
            float y = TowerBuilder.TerraceY, a = TerraceRules.CenterGateAngle, r = TowerBuilder.RampInner - 0.05f;
            float width = 2f * TowerBuilder.RampInner * Mathf.Sin(TerraceRules.CenterGateHalfArc * Mathf.Deg2Rad);
            const float height = 2.1f;
            Vector3 outward = TowerBuilder.Polar(1f, a, 0f);
            Quaternion rot = Quaternion.LookRotation(outward);   // +X local: a lo largo del hueco
            Vector3 at = parent.position + TowerBuilder.Polar(r, a, y);

            var root = new GameObject("TerraceCenterGate");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(at, rot);

            var b = new LowPolyMesh();
            const int bars = 9;
            for (int i = 0; i < bars; i++)
            {
                float x = Mathf.Lerp(-width * 0.5f + 0.06f, width * 0.5f - 0.06f, i / (float)(bars - 1));
                float h = height * (0.86f + 0.14f * Mathf.Sin(i / (float)(bars - 1) * Mathf.PI));   // arco suave arriba
                b.Box(Matrix4x4.Translate(new Vector3(x, h * 0.5f, 0f)), new Vector3(0.04f, h, 0.04f), Magic);
            }
            foreach (float h in new[] { 0.35f, 1.05f, 1.75f })
                b.Box(Matrix4x4.Translate(new Vector3(0f, h, 0f)), new Vector3(width - 0.08f, 0.03f, 0.03f), Magic);
            var barsGo = MapBuilder.Place("Bars", root.transform, MapBuilder.SaveMesh(b.Build("Tutorial_CenterGateBars")), material, at, rot);
            barsGo.isStatic = false;

            var ringMesh = new LowPolyMesh();
            const int seg = 16;
            float ringR = width * 0.5f + 0.1f;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                Vector3 p0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * ringR, p1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * ringR;
                ringMesh.Box(Matrix4x4.TRS((p0 + p1) * 0.5f + Vector3.up * 0.04f, Quaternion.LookRotation(p1 - p0), Vector3.one), new Vector3(0.05f, 0.05f, (p1 - p0).magnitude), Magic);
            }
            var ringGo = MapBuilder.Place("Ring", root.transform, MapBuilder.SaveMesh(ringMesh.Build("Tutorial_CenterGateRing")), material, at, rot);
            ringGo.isStatic = false;
            ringGo.SetActive(false);

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, GateColliderHeight * 0.5f, 0f);
            col.size = new Vector3(width + 0.1f, GateColliderHeight, 0.3f);
            var barrier = root.AddComponent<TerraceCenterBarrier>();
            barrier.Configure(barsGo.transform, ringGo.transform, col);
            return barrier;
        }

        // ---------------------------------------------------------------- carteles de agacharse y saltar (y sus testigos, farol22)

        /// <summary>Ángulos de los carteles de agacharse y saltar, contra el parapeto 10° antes de la viga y del muro (torre23; antes en los postes 0° y 324°).</summary>
        public const float CrouchCardAngle = TerraceRules.CrouchCardAngle, JumpCardAngle = TerraceRules.JumpCardAngle;

        /// <summary>Desde dónde se lee cada cartel (local a la torre): quien llega por el camino, antes de la viga o del muro.</summary>
        public static Vector3 CrouchCardViewer(float terraceY) => TowerBuilder.Polar(6.6f, 60f + TerraceRules.TutorialShift, terraceY);
        public static Vector3 JumpCardViewer(float terraceY) => TowerBuilder.Polar(6.6f, 18f + TerraceRules.TutorialShift, terraceY);

        /// <summary>Marco de luz alrededor del cartel: sobresale esto de cada lado del tablero (m) y tiene este grosor.</summary>
        public const float CardGlowMargin = 0.07f, CardGlowThick = 0.05f;
        private const float CardWidth = 1.3f, CardHeight = 0.5f;

        /// <summary>
        /// Testigo como marco de luz (vidrio encendido del farol, HDR: brilla por el bloom) detrás del cartel de la terraza en <paramref name="cardAngle"/>:
        /// asoma alrededor del tablero. Apagado al armar, se enciende con la acción (TutorialLampGlow). Sin collider. Devuelve la luz.
        /// </summary>
        private static GameObject CardGlow(Transform parent, Material material, string name, float cardAngle, float floorY, Vector3 viewerLocal)
        {
            Vector3 at = TerraceRules.CardPose(cardAngle, floorY, viewerLocal, out Vector3 look);
            float w = CardWidth + 0.07f + CardGlowMargin * 2f, h = CardHeight + 0.07f + CardGlowMargin * 2f, z = NoteDepth * 0.5f + 0.014f, k = CardGlowThick;
            var b = new LowPolyMesh();
            b.Box(Matrix4x4.Translate(new Vector3(0f, (h - k) * 0.5f, z)), new Vector3(w, k, 0.01f), LampLit);
            b.Box(Matrix4x4.Translate(new Vector3(0f, -(h - k) * 0.5f, z)), new Vector3(w, k, 0.01f), LampLit);
            b.Box(Matrix4x4.Translate(new Vector3((w - k) * 0.5f, 0f, z)), new Vector3(k, h - 2f * k, 0.01f), LampLit);
            b.Box(Matrix4x4.Translate(new Vector3(-(w - k) * 0.5f, 0f, z)), new Vector3(k, h - 2f * k, 0.01f), LampLit);
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = parent.position + at;
            var lit = MapBuilder.Place("Glow", root.transform, MapBuilder.SaveMesh(b.Build("Tutorial_" + name + "Glow")), material,
                parent.position + at, Quaternion.LookRotation(-look.normalized));
            lit.isStatic = false;
            lit.AddComponent<TutorialLampGlow>();
            lit.SetActive(false);
            return lit;
        }

        /// <summary>Farolito apagado con su luz como hijo (se enciende al cumplir la accion). Devuelve la luz.</summary>
        private static GameObject CheckLamp(Transform parent, Material material, string name, Vector3 local, float pole = 0f, Vector3 hookDir = default, float hookHeight = 0f)
        {
            // Linterna de Coco (modelo WHA, A2) apagada, centrada en el origen; la "Glow" es su vidrio encendido.
            const float height = 0.32f;
            var lanternBase = new Vector3(0f, -0.135f, 0f);
            var body = new LowPolyMesh();
            WhaProps.CocoLanternInto(body, lanternBase, height, GlassOff);
            // Poste de hierro hasta el piso: el farol queda alto y se ve desde lejos.
            if (pole > 0.2f)
            {
                body.Box(Matrix4x4.Translate(new Vector3(0f, -0.12f - (pole - 0.12f) * 0.5f, 0f)), new Vector3(0.05f, pole - 0.12f, 0.05f), Iron);
                body.Box(Matrix4x4.Translate(new Vector3(0f, -pole + 0.03f, 0f)), new Vector3(0.24f, 0.06f, 0.24f), Iron);
            }
            // Gancho de hierro (estaciones de la torre): poste desde el piso a un costado, brazo por encima y una cadenita de la que cuelga.
            if (hookDir.sqrMagnitude > 0.01f && hookHeight > 0.2f)
            {
                Vector3 side = new Vector3(hookDir.x, 0f, hookDir.z).normalized * HookReach;
                float top = HookArmY, postH = hookHeight + top;
                body.Box(Matrix4x4.Translate(side + new Vector3(0f, top - postH * 0.5f, 0f)), new Vector3(0.045f, postH, 0.045f), Iron);
                body.Box(Matrix4x4.Translate(side + new Vector3(0f, -hookHeight + 0.03f, 0f)), new Vector3(0.2f, 0.06f, 0.2f), Iron);
                body.Box(Matrix4x4.TRS(side * 0.5f + new Vector3(0f, top, 0f), Quaternion.LookRotation(side), Vector3.one), new Vector3(0.035f, 0.035f, HookReach + 0.04f), Iron);
                body.Box(Matrix4x4.Translate(new Vector3(0f, top - 0.02f, 0f)), new Vector3(0.05f, 0.025f, 0.05f), Brass);
                float chainTop = top - 0.03f, chainBottom = lanternBase.y + height;
                body.Box(Matrix4x4.Translate(new Vector3(0f, (chainTop + chainBottom) * 0.5f, 0f)), new Vector3(0.014f, chainTop - chainBottom, 0.014f), Iron);
            }
            var glow = new LowPolyMesh();
            WhaProps.CocoGlassInto(glow, lanternBase, height, LampLit);
            Vector3 at = parent.position + local;
            var lamp = MapBuilder.Place(name, parent, MapBuilder.SaveMesh(body.Build("Tutorial_" + name)), material, at, Quaternion.identity);
            lamp.isStatic = false;
            var lit = MapBuilder.Place("Glow", lamp.transform, MapBuilder.SaveMesh(glow.Build("Tutorial_" + name + "Glow")), material, at, Quaternion.identity);
            lit.isStatic = false;
            lit.AddComponent<TutorialLampGlow>();
            lit.SetActive(false);
            return lit;
        }

        /// <summary>Gancho del farolito: distancia del poste al farol y altura del brazo sobre el centro del farol (m).</summary>
        private const float HookReach = 0.22f, HookArmY = 0.36f;

        private static Vector3 SpawnPoint(Transform parent) =>
            parent.position + new Vector3(SpawnRules.TerraceOffset.x, TowerBuilder.TerraceY, SpawnRules.TerraceOffset.y);

        // ---------------------------------------------------------------- faroles de nivel

        private static GameObject[] Lamps(Transform parent, Material material)
        {
            // Uno por nivel, en el muro, donde se llega al pasarlo: pie de cada rampa y, el ultimo, sobre la puerta.
            (float angle, float y)[] spots =
            {
                (TowerBuilder.RampStart[2] - 14f, TowerBuilder.FloorHeight * 2f + 3.1f),
                (TowerBuilder.RampStart[1] - 14f, TowerBuilder.FloorHeight + 3.1f),
                (TowerBuilder.RampStart[0] - 14f, 3.1f),
                (TutorialRules.DoorAngle, TowerBuilder.DoorHeight + 0.45f),
            };
            var body = new LowPolyMesh();
            // Farol de pared grande (1,5x): brazo largo al muro, tapa con remate y base; se ve desde el otro lado del piso.
            // Linterna de Coco (modelo WHA, A2) con el brazo de hierro al muro.
            const float height = 0.62f;
            var lanternBase = new Vector3(0f, -0.29f, 0f);
            WhaProps.CocoLanternInto(body, lanternBase, height, GlassOff);
            body.Box(Matrix4x4.Translate(new Vector3(0f, 0f, 0.2f)), new Vector3(0.07f, 0.07f, 0.34f), Iron);
            body.Box(Matrix4x4.Translate(new Vector3(0f, -0.1f, 0.3f)), new Vector3(0.05f, 0.36f, 0.05f), Iron);
            Mesh bodyMesh = MapBuilder.SaveMesh(body.Build("Tutorial_Lamp"));
            var glow = new LowPolyMesh();
            WhaProps.CocoGlassInto(glow, lanternBase, height, LampLit);
            Mesh glowMesh = MapBuilder.SaveMesh(glow.Build("Tutorial_LampGlow"));

            var glows = new GameObject[spots.Length];
            for (int i = 0; i < spots.Length; i++)
            {
                Vector3 at = parent.position + TowerBuilder.Polar(TowerBuilder.InnerRadius - 0.28f, spots[i].angle, spots[i].y);
                Vector3 outward = at - parent.position;
                outward.y = 0f;
                var lamp = MapBuilder.Place($"TutorialLamp_{i + 1}", parent, bodyMesh, material, at, Quaternion.LookRotation(outward.normalized));
                var lit = MapBuilder.Place("Glow", lamp.transform, glowMesh, material, at, lamp.transform.rotation);
                lit.isStatic = false;
                lit.AddComponent<TutorialLampGlow>();
                lit.SetActive(false);
                glows[i] = lit;
            }
            return glows;
        }

        // ---------------------------------------------------------------- carteles

        /// <summary>
        /// Cartel de la terraza PARADO contra el parapeto en <paramref name="cardAngle"/>, sobre una estaca, de frente al centro y girado hacia
        /// <paramref name="viewerLocal"/> (<see cref="TerraceRules.CardPose"/>): al costado del camino, fuera del pasillo de juego (torre23; antes
        /// clavado en un poste del techo, en medio del paso). Fijo: no flota ni lo mueve el viento.
        /// </summary>
        private static void TerraceCard(Transform parent, Material material, string name, float cardAngle, float floorY, Vector3 viewerLocal, string line1, string line2)
        {
            Vector3 at = TerraceRules.CardPose(cardAngle, floorY, viewerLocal, out Vector3 facing);
            var card = Note(parent, material, name, parent.position + at, parent.position + at + facing, line1 + "\n" + line2, CardWidth, CardHeight, 0.62f, false, false);
            // Estaca de la madera oscura del marco, del centro del tablero al piso, por detras del marco de luz del testigo.
            var stake = new LowPolyMesh();
            float h = TerraceRules.CardHeight;
            stake.Box(Matrix4x4.Translate(new Vector3(0f, -h * 0.5f, NoteDepth * 0.5f + 0.05f)), new Vector3(0.08f, h, 0.06f), CanvasDesigns.SignPost);
            var stakeGo = MapBuilder.Place("Stake", card.transform, MapBuilder.SaveMesh(stake.Build("Tutorial_TerraceCardStake")), material,
                card.transform.position, card.transform.rotation);
            stakeGo.isStatic = true;
        }

        /// <summary>
        /// Cartel PEGADO al muro, de frente al centro (nunca en diagonal ni en el pasillo): <paramref name="faceAngle"/> tiene que ser el centro de una
        /// cara del muro (multiplo de 18 grados) sin ventana ni puerta; <paramref name="height"/> es la altura del centro sobre el piso del nivel.
        /// </summary>
        private static void WallCard(Transform parent, Material material, string name, float faceAngle, float floorY, string line1, string line2, float height = 1.6f)
        {
            Vector3 at = parent.position + TowerBuilder.Polar(TowerBuilder.WallRadius(faceAngle, 0.07f), faceAngle, floorY + height);
            Vector3 viewer = parent.position + new Vector3(0f, floorY + height, 0f);
            // carteles21: fijo contra el muro (antes flotaba a 7 cm: un golpe o el viento lo despegaba y quedaba suelto en el paso).
            Note(parent, material, name, at, viewer, line1 + "\n" + line2, 1.3f, 0.5f, 0.62f, false, false);
        }

        /// <summary>Mini-rotulo de estacion opcional (0,90 x 0,28 m, una linea).</summary>
        private static void Tag(Transform parent, Material material, string name, Vector3 localAt, Vector3 viewerLocal, string text) =>
            Note(parent, material, name, parent.position + localAt, parent.position + viewerLocal, text, 0.9f, 0.28f, 0.5f);

        // ---------------------------------------------------------------- nivel 1: terraza

        private static void Terrace(Transform parent, Material material)
        {
            float y = TowerBuilder.TerraceY;
            Vector3 o = parent.position;
            var b = new LowPolyMesh();

            // Baranda circular COMPLETA en el borde interior de la rampa: sella el disco central (no se camina por el medio) y el hueco.
            // ... salvo el paso al centro de cristal (TerraceRules.CenterGateAngle), que tapa la barrera de CenterGate hasta agacharse y saltar.
            // Arte-mapa4: de esta baranda quedan solo los colliders; la que se ve (torneada, con pilares en las puntas del paso) la arma TowerTerrace.
            Rails(null, parent, "Tutorial_TerraceRailIn", TowerBuilder.RampInner, 0f, TerraceRules.CenterGateAngle - TerraceRules.CenterGateHalfArc, y);
            Rails(null, parent, "Tutorial_TerraceRailIn", TowerBuilder.RampInner, TerraceRules.CenterGateAngle + TerraceRules.CenterGateHalfArc, 360f, y);
            // Borde exterior del hueco (lado del balcon): el pozo se cierra hasta unos grados antes de la boca de la rampa.
            Rails(b, parent, "Tutorial_TerraceRailOut", TowerBuilder.InnerRadius, HoleFrom, HoleTo - 12f, y);
            RailSegment(b, parent, "Tutorial_TerraceRailEnd", TowerBuilder.Polar(TowerBuilder.RampInner, HoleFrom, y), TowerBuilder.Polar(TowerBuilder.InnerRadius, HoleFrom, y));

            // Camino del oeste: una valla alta de tablas que cierra el balcon (no se salta ni se pasa).
            float wallLen = TowerBuilder.TerraceRadius - TowerBuilder.InnerRadius, wallMid = (TowerBuilder.TerraceRadius + TowerBuilder.InnerRadius) * 0.5f;
            Matrix4x4 fence = Radial(wallMid, FenceAngle, y);
            b.Box(fence * Matrix4x4.Translate(new Vector3(0f, FenceHeight * 0.5f, 0f)), new Vector3(wallLen, FenceHeight, 0.16f), Wood, WoodDark);
            for (int i = 0; i < 4; i++)
                b.Box(fence * Matrix4x4.Translate(new Vector3(-wallLen * 0.5f + 0.15f + i * (wallLen - 0.3f) / 3f, FenceHeight * 0.5f, 0f)), new Vector3(0.14f, FenceHeight + 0.1f, 0.26f), WoodDark);
            Collider(parent, "Tutorial_Fence", wallMid, FenceAngle, y + FenceHeight * 0.5f, new Vector3(wallLen, FenceHeight, 0.2f));

            // Camino del este, primera parte: una viga que cruza el pasillo de la baranda interior al parapeto (hay que agacharse).
            float span = TowerBuilder.TerraceRadius - ObstacleFrom, spanMid = (TowerBuilder.TerraceRadius + ObstacleFrom) * 0.5f;
            Matrix4x4 beam = Radial(spanMid, BeamAngle, y);
            const float beamThick = 0.2f;
            b.Box(beam * Matrix4x4.Translate(new Vector3(0f, BeamClearance + beamThick * 0.5f, 0f)), new Vector3(span, beamThick, 0.22f), Wood, WoodDark);
            foreach (float end in new[] { -span * 0.5f + 0.06f, span * 0.5f - 0.06f })
                b.Box(beam * Matrix4x4.Translate(new Vector3(end, (BeamClearance + beamThick) * 0.5f, 0f)), new Vector3(0.12f, BeamClearance + beamThick, 0.12f), WoodDark);
            Collider(parent, "Tutorial_Beam", spanMid, BeamAngle, y + BeamClearance + 0.5f, new Vector3(span, 1f, 0.22f));

            // Segunda parte: un muro bajo que tambien cruza todo el pasillo (hay que saltar).
            Matrix4x4 jump = Radial(spanMid, JumpWallAngle, y);
            b.Box(jump * Matrix4x4.Translate(new Vector3(0f, LowWallHeight * 0.5f, 0f)), new Vector3(span, LowWallHeight, 0.3f), Stone, Stone * 1.08f);
            Collider(parent, "Tutorial_JumpWall", spanMid, JumpWallAngle, y + LowWallHeight * 0.5f, new Vector3(span, LowWallHeight, 0.3f));

            var props = MapBuilder.Place("Tutorial_Terrace", parent, MapBuilder.SaveMesh(b.Build("Tutorial_Terrace")), material, o, Quaternion.identity);
            props.isStatic = true;

            // Carteles 2-5 (carteles.md), cada uno ANTES de lo que explica y de cara a quien llega por el camino (el 1 va con la palanca).
            Vector3 spawn = SpawnPoint(parent) - o;
            // torre23: parados contra el parapeto, al costado del camino y de su obstáculo (antes clavados en los postes del techo, en medio del paso).
            TerraceCard(parent, material, "Note_Tutorial_Move", TerraceRules.MoveCardAngle, y, spawn, "<b>Caminar</b> · [WASD]", "<b>Mirar</b> · [Mouse]");
            TerraceCard(parent, material, "Note_Tutorial_Crouch", CrouchCardAngle, y, CrouchCardViewer(y), "<b>Agacharse</b>", "[C] · bajo la viga");
            TerraceCard(parent, material, "Note_Tutorial_Jump", JumpCardAngle, y, JumpCardViewer(y), "<b>Saltar</b>", "[Espacio] · sobre el muro");
        }

        // ---------------------------------------------------------------- nivel 2: mover objetos

        public const string GuideName2 = "Tutorial_Guide_2", GrabStepName = "Tutorial_Grab", PileStepName = "Tutorial_Pile";
        /// <summary>Cartel de la estacion 1 del piso 2: cuanto pasa el pedestal (sobre la linea de vista) y cuanto se corre hacia el centro (m).</summary>
        private const float GrabSignAhead = 0.5f, GrabSignSide = 0.85f;

        private static void ObjectsFloor(Transform parent, Transform props, Material material)
        {
            float y = TowerBuilder.FloorHeight * 2f;
            Vector3 o = parent.position;
            var b = new LowPolyMesh();
            HoleRail(b, parent, material, "Tutorial_Rail", y, o);

            // 5 · FINAL: la pila tapa el pasillo entre la baranda y el muro en PileAngle (= GrabFloorRules.PileAngle): dos cajas grandes de ancho y
            // una chica arriba de cada una (asi no se salta). Para bajar hay que moverla. Tamara (build c8d8a002): se sacaron la caja de atras y el barril.
            float yaw = TowerBuilder.TangentYaw(PileAngle);
            MovablesSetup.Prop(props, material, "TutorialCrate_A", MovablesSetup.Kind.BigBox, o + TowerBuilder.Polar(4.58f, PileAngle, y + 0.02f), yaw + 2f);
            MovablesSetup.Prop(props, material, "TutorialCrate_B", MovablesSetup.Kind.BigBox, o + TowerBuilder.Polar(5.34f, PileAngle, y + 0.02f), yaw - 3f);
            MovablesSetup.Prop(props, material, "TutorialBox_A", MovablesSetup.Kind.SmallBox, o + TowerBuilder.Polar(4.58f, PileAngle, y + 0.84f), yaw + 20f);
            MovablesSetup.Prop(props, material, "TutorialBox_B", MovablesSetup.Kind.SmallBox, o + TowerBuilder.Polar(5.34f, PileAngle, y + 0.84f), yaw - 15f);

            // Carteles de pared: el de la llegada (342°, a la izquierda de quien baja) dice como seguir; el 5, en la cara del muro detras de la
            // pila (198°, sin ventana en este piso), es el final.
            WallCard(parent, material, "Note_Tutorial_Practice", 342f, y, FloorTwoText.Arrival1, FloorTwoText.Arrival2);
            WallCard(parent, material, "Note_Tutorial_Pile", 198f, y, FloorTwoText.Pile1, FloorTwoText.Pile2);

            Exercises(parent, props, material, y, o);
        }

        /// <summary>Textos de los carteles del piso 2 (PC; en VR los cambia World.VrTutorialTexts por el nombre del cartel).</summary>
        private static class FloorTwoText
        {
            public const string Arrival1 = "<b>Estaciones 1 a 5</b>";
            public const string Arrival2 = "Brilla la que sigue\n[E] agarra · [Q] arroja";
            public const string Grab = "<b>1 · Agarrar y soltar</b>\nApuntá y [E]: agarrás\n[E] otra vez: soltás\nTambién de lejos";
            public const string Pin = "<b>2 · Que flote en el cubo</b>\nAgarralo y mantené [E]\nUn toque lo suelta";
            // piso2-23 (Tamara): el lienzo agarrado queda pegado a la mano; el cartel enseña a alejarlo y acercarlo (CanvasReachMath).
            public const string Upright = "<b>3 · Acomodá el lienzo</b>\n[Rueda]: alejar o acercar\nAl mínimo vuelve a la mano\n[Clic der.] + mouse: girar\nAl fantasma: mantené [E]";
            public const string Target = "<b>4 · Tirá a la diana</b>\nDesde la alfombra:\n[Q] arroja la caja\nMantené [Q]: más fuerte";
            public const string Pile1 = "<b>5 · Mové las cajas</b>";
            public const string Pile2 = "[E] · despejá la bajada";
        }

        // pisos22 (Tamara, 2026-12-09; Docs/Torre/v3c/piso2.svg): como la escena vieja, las estaciones siguen la baranda del hueco, del lado de
        // adentro, cada una con su cartel de madera DETRAS (en la baranda o en la zanca de la escalera). La 1 queda adelante de quien baja.
        // pisos24 (Tamara: «falta lugar para caminar»): sin el cerco de macetas alrededor de las alfombras del centro ni la silla suelta, y el
        // estante alto lejos de la bajada y de las cajas. Guia: el farol de la estacion que sigue (World.TutorialFloorGuide).
        // Alrededor de la 2 hay objetos que arrancan flotando sobre el centro: se agarran de lejos y, con un toque de E, caen. La caja de ejemplo
        // arranca APOYADA (flotar14): pisos24, sobre el pedestal del cubo, para levitarla desde ahi.
        private const float PedestalTop = 0.9f, GhostHeight = 1.55f, PaperSize = 0.5f;
        /// <summary>Caja de ejemplo de la estacion 2 (DEJAR FLOTANDO): arranca apoyada sobre el pedestal del cubo, no flotando (flotar14, pisos24).</summary>
        public const string ExampleBoxName = "FloatProp_Box_A";
        /// <summary>
        /// Cubo fantasma de la estacion FLOTAR: lado (m) y altura de su centro sobre el piso. pisos24: la caja de ejemplo (0,4 m) esta apoyada
        /// en el pedestal (tapa a 0,9 m): el cubo va a 1,7 m para que quede justo encima, sin tocarla.
        /// </summary>
        public const float PinCube = 0.5f, PinCubeY = 1.7f;
        /// <summary>Alfombra de tiro: ancho / largo (el radio esta en GrabFloorRules.ThrowMatR).</summary>
        private const float ThrowMatW = 0.6f, ThrowMatL = GrabFloorRules.ThrowMatHalf * 2f;
        /// <summary>Colores del pedestal: madera de la torre, madera de los marcos y el dorado de los marcos (los mismos de TowerDecor).</summary>
        private static readonly Color PedestalWood = new Color(0.38f, 0.23f, 0.14f), PedestalWoodLight = new Color(0.42f, 0.26f, 0.15f), PedestalTrim = new Color(0.78f, 0.6f, 0.3f);
        /// <summary>Alfombritas de las estaciones (lana roja con guarda crema) y el oro del cubo fantasma (HDR suave: brilla con el bloom).</summary>
        private static readonly Color RugRed = new Color(0.55f, 0.2f, 0.16f), RugBorder = new Color(0.86f, 0.74f, 0.52f), RugBlue = new Color(0.2f, 0.28f, 0.45f);
        private static readonly Color GhostGold = new Color(1.6f, 1.2f, 0.45f);

        private static void Exercises(Transform parent, Transform props, Material material, float y, Vector3 o)
        {
            Vector3 At(float r, float angle, float dy) => o + TowerBuilder.Polar(r, angle, y + dy);
            var steps = new TutorialExercise[GrabFloorRules.StationAngles.Length];

            var (grabStep, grabTargets) = GrabStation(parent, material, props, y);
            steps[0] = grabStep;

            // Caja de ejemplo de la estacion 2: apoyada sobre el pedestal del cubo, sin StartsFloating (flotar14). pisos24 (Tamara): estaba en el
            // piso del pasillo y estorbaba; desde el pedestal se la levanta al cubo de arriba. Apoyada no cuenta para el cubo: TutorialPinStation
            // solo mira lo fijado con PinnedBody.
            MovablesSetup.Prop(props, material, ExampleBoxName, MovablesSetup.Kind.SmallBox, At(GrabFloorRules.StationR, GrabFloorRules.PinAngle, PedestalTop + 0.01f),
                TowerBuilder.TangentYaw(GrabFloorRules.PinAngle) + 8f);

            // Objetos que arrancan flotando (World.StartsFloating) sobre las alfombras del centro, frente a la estacion 2 (no se los choca al
            // caminar): se agarran de lejos (E), un toque de E los suelta y caen, y E mantenida los deja flotando otra vez.
            (string name, MovablesSetup.Kind kind, float angle, float h)[] floaters =
            {
                ("FloatProp_Book", MovablesSetup.Kind.Book, GrabFloorRules.PinAngle + 14f, 1.5f),
                ("FloatProp_Candle", MovablesSetup.Kind.Candle, GrabFloorRules.PinAngle + 2f, 1.35f),
                ("FloatProp_Pot", MovablesSetup.Kind.Pot, GrabFloorRules.PinAngle - 11f, 1.1f),
            };
            foreach (var f in floaters)
            {
                var go = MovablesSetup.Prop(props, material, f.name, f.kind, At(1.5f, f.angle, f.h), f.angle * 3f);
                if (go != null) go.AddComponent<StartsFloating>();
            }

            var template = GameObject.Find("PaperCanvas");
            steps[1] = PinStation(parent, material, GrabFloorRules.PinAngle, y);
            steps[2] = PaperStation(parent, material, props, template, "Exercise_Upright", GrabFloorRules.UprightAngle, y, TutorialExercise.Kind.Upright, "Note_Tutorial_Upright", FloorTwoText.Upright);
            steps[3] = Target(parent, material, props, GrabFloorRules.TargetAngle, y);
            var pileGo = new GameObject(PileStepName);
            pileGo.transform.SetParent(parent, false);
            pileGo.transform.position = At(4.95f, PileAngle, 0.9f);
            steps[4] = pileGo.AddComponent<TutorialExercise>();
            steps[4].Configure(TutorialExercise.Kind.Clear, null);   // el final: no se cumple, su farol queda prendido hasta bajar

            // Alfombras del centro y el estante alto (pisos24: sin el cerco de macetas, que tapaba el camino).
            CenterRugs(parent, material, y, "Tutorial_Rugs_2");
            Shelf(parent, material, y);

            // Faroles de guia y puntos donde se para quien usa cada estacion.
            int n = steps.Length;
            var guides = new Light[n];
            var stands = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 st = GrabFloorRules.Station(i);
                guides[i] = GuideLight(parent, $"Tutorial_Guide_2_{i + 1}", st.x, st.y, y);
                Vector2 s = GrabFloorRules.StandXZ(i);
                stands[i] = new Vector2(o.x + s.x, o.z + s.y);
            }
            var guideGo = new GameObject(GuideName2);
            guideGo.transform.SetParent(parent, false);
            var guide = guideGo.AddComponent<TutorialFloorGuide>();
            guide.Configure(steps, stands, guides, new GameObject[0], new GameObject[0], new GameObject[0], null, null, "", -1);
            guide.ConfigureGrab(grabTargets, 0);
            EditorUtility.SetDirty(guide);
        }

        /// <summary>
        /// Estante alto (piso 2), radial, de GrabFloorRules.ShelfInner al muro en GrabFloorRules.ShelfAngle. pisos24 (Tamara): lejos de la
        /// bajada y de las cajas, para que se pase libre. Madera con estantes y lomos de libros, con su collider.
        /// </summary>
        private static void Shelf(Transform parent, Material material, float y)
        {
            float a = GrabFloorRules.ShelfAngle, h = GrabFloorRules.ShelfHeight, d = GrabFloorRules.ShelfDepth;
            float r0 = GrabFloorRules.ShelfInner, r1 = TowerBuilder.WallRadius(a, 0.05f);
            float mid = (r0 + r1) * 0.5f, len = r1 - r0;
            Matrix4x4 m = Radial(mid, a, y);
            var b = new LowPolyMesh();
            foreach (float x in new[] { -len * 0.5f + 0.03f, len * 0.5f - 0.03f })
                b.Box(m * Matrix4x4.Translate(new Vector3(x, h * 0.5f, 0f)), new Vector3(0.06f, h, d), WoodDark);
            b.Box(m * Matrix4x4.Translate(new Vector3(0f, h * 0.5f, 0f)), new Vector3(len, h, 0.03f), Wood * 0.8f);   // fondo (los dos lados son frente)
            Color[] spines = { new Color(0.55f, 0.2f, 0.16f), new Color(0.2f, 0.32f, 0.5f), new Color(0.3f, 0.45f, 0.25f), new Color(0.7f, 0.55f, 0.3f) };
            for (int k = 0; k <= 4; k++)
            {
                float sy = 0.05f + k * (h - 0.1f) / 4f;
                b.Box(m * Matrix4x4.Translate(new Vector3(0f, sy, 0f)), new Vector3(len, 0.04f, d), Wood);
                if (k == 4) break;
                for (int i = 0; i < 9; i++)
                {
                    float bx = -len * 0.5f + 0.2f + i * (len - 0.4f) / 8f, bh = 0.24f + (i * 7 % 5) * 0.025f;
                    foreach (float side in new[] { -1f, 1f })
                        b.Box(m * Matrix4x4.Translate(new Vector3(bx, sy + 0.02f + bh * 0.5f, side * d * 0.25f)), new Vector3(0.08f, bh, d * 0.42f), spines[(i + k + (side > 0 ? 1 : 0)) % spines.Length]);
                }
            }
            var go = MapBuilder.Place("Tutorial_Shelf_2", parent, MapBuilder.SaveMesh(b.Build("Tutorial_Shelf_2")), material, parent.position, Quaternion.identity);
            go.isStatic = true;
            Collider(parent, "Tutorial_Shelf_2_Collider", mid, a, y + h * 0.5f, new Vector3(len, h, d));
        }

        /// <summary>
        /// Alfombra larga y angosta (azul con guarda crema) por los puntos (radio, angulo) de <paramref name="path"/>, con chevrones crema que
        /// apuntan hacia donde se va. Sin collider (no se tropieza). La usa la llegada del piso 1.
        /// </summary>
        private static void Runner(Transform parent, Material material, float y, string name, Vector2[] path, float w)
        {
            var b = new LowPolyMesh();
            for (int i = 0; i + 1 < path.Length; i++)
            {
                Vector3 a = TowerBuilder.Polar(path[i].x, path[i].y, y), c = TowerBuilder.Polar(path[i + 1].x, path[i + 1].y, y);
                Vector3 d = c - a;
                float len = d.magnitude;
                if (len < 0.01f) continue;
                Quaternion rot = Quaternion.LookRotation(d / len);
                Vector3 mid = (a + c) * 0.5f;
                // Un poco mas largo que el tramo: las juntas se solapan y no quedan cunas en las curvas.
                b.Box(Matrix4x4.TRS(mid + Vector3.up * 0.003f, rot, Vector3.one), new Vector3(w + 0.06f, 0.006f, len + 0.08f), RugBorder);
                b.Box(Matrix4x4.TRS(mid + Vector3.up * 0.005f, rot, Vector3.one), new Vector3(w - 0.04f, 0.006f, len + 0.12f), RugBlue);
                // Chevron al medio del tramo (dos listones en V que apuntan hacia adelante).
                foreach (float side in new[] { -1f, 1f })
                    b.Box(Matrix4x4.TRS(mid + Vector3.up * 0.008f + rot * new Vector3(side * 0.07f, 0f, -0.04f), rot * Quaternion.Euler(0f, -side * 40f, 0f), Vector3.one),
                        new Vector3(0.035f, 0.004f, 0.2f), RugBorder);
            }
            MapBuilder.Place(name, parent, MapBuilder.SaveMesh(b.Build(name)), material, parent.position, Quaternion.identity).isStatic = true;
        }

        /// <summary>Cartel de madera estatico detras de una estacion del piso 2 (a la altura de los ojos, de cara al pasillo).</summary>
        private static void GrabSign(Transform parent, Material material, string name, float angle, float y, string text, float radius = 0f)
        {
            Vector3 at = parent.position + TowerBuilder.Polar(radius > 0f ? radius : GrabFloorRules.StationR + TutorialLecternRules.SignBehind(angle), angle, y + SignY);
            Vector3 viewer = parent.position + TowerBuilder.Polar(GrabFloorRules.AisleR, angle, y + SignY);
            PostSign(parent, material, name, at, viewer, text);
        }

        /// <summary>Cartel de madera estatico en dos postes, en <paramref name="at"/> (centro, a la altura de los ojos) y de cara a <paramref name="viewer"/>.</summary>
        private static void PostSign(Transform parent, Material material, string name, Vector3 at, Vector3 viewer, string text)
        {
            Note(parent, material, name, at, viewer, text, SignW, SignH, 0.5f, false, false);
            // Dos postes al piso: no flota.
            var posts = new LowPolyMesh();
            float postH = SignY - SignH * 0.5f;
            foreach (float side in new[] { -1f, 1f })
                posts.Box(Matrix4x4.Translate(new Vector3(side * (SignW * 0.5f - 0.06f), postH * 0.5f, 0.03f)), new Vector3(0.05f, postH, 0.05f), WoodDark);
            Vector3 foot = at - Vector3.up * SignY;
            Vector3 look = foot - (viewer - Vector3.up * SignY);
            look.y = 0f;
            MapBuilder.Place(name + "_Posts", parent, MapBuilder.SaveMesh(posts.Build("Tutorial_" + name + "_Posts")), material, foot, Quaternion.LookRotation(look.normalized)).isStatic = true;
        }

        /// <summary>
        /// 1 · AGARRAR Y SOLTAR: un pedestal adelante de quien baja la escalera (GrabFloorRules.GrabR, en su linea de vista) con un libro (de
        /// cerca) y, mas alla, contra el muro, otro pedestal con una maceta que se agarra de lejos, apuntando. Agarrar cualquiera de los dos
        /// cumple la estacion (World.TutorialFloorGuide); el farolito va al costado del cartel, que esta en postes pasando el pedestal.
        /// </summary>
        private static (TutorialExercise exercise, Transform[] targets) GrabStation(Transform parent, Material material, Transform props, float y)
        {
            float a = GrabFloorRules.GrabAngle, R = GrabFloorRules.GrabR;
            Vector3 foot = parent.position + TowerBuilder.Polar(R, a, y);
            Vector2 sight = TowerArrivalRules.Sight(GrabFloorRules.Flat(R, a));
            Pedestal(parent, material, "Exercise_Grab", foot, TowerBuilder.TangentYaw(a));
            var near = MovablesSetup.Prop(props, material, "Grab_Near_Book", MovablesSetup.Kind.Book, foot + Vector3.up * (PedestalTop + 0.05f), a + 20f);
            Vector3 far = parent.position + TowerBuilder.Polar(GrabFloorRules.FarGrabR, GrabFloorRules.FarGrabAngle, y);
            Pedestal(parent, material, "Exercise_GrabFar", far, TowerBuilder.TangentYaw(GrabFloorRules.FarGrabAngle));
            var pot = MovablesSetup.Prop(props, material, "Grab_Far_Pot", MovablesSetup.Kind.Pot, far + Vector3.up * (PedestalTop + 0.05f), a);

            // El cartel va pasando el pedestal y corrido hacia el centro: la maceta (a la izquierda, contra el muro) se apunta sin que lo tape.
            Vector3 side = new Vector3(sight.y, 0f, -sight.x);   // a la derecha de quien llega (hacia el centro)
            Vector3 signAt = foot + new Vector3(sight.x, 0f, sight.y) * GrabSignAhead + side * GrabSignSide + Vector3.up * SignY;
            PostSign(parent, material, "Note_Tutorial_Grab", signAt, TowerArrivalViewer(parent, y), FloorTwoText.Grab);
            var glow = CheckLamp(parent, material, GrabStepName + "_Lamp", signAt - parent.position + side * (SignW * 0.5f + 0.22f) + Vector3.up * 0.1f, SignY + 0.1f);

            var stepGo = new GameObject(GrabStepName);
            stepGo.transform.SetParent(parent, false);
            stepGo.transform.position = foot + Vector3.up * PedestalTop;
            var exercise = stepGo.AddComponent<TutorialExercise>();
            exercise.Configure(TutorialExercise.Kind.Grab, glow);
            var targets = new System.Collections.Generic.List<Transform>(2);
            if (near != null) targets.Add(near.transform);
            if (pot != null) targets.Add(pot.transform);
            return (exercise, targets.ToArray());
        }

        /// <summary>Alfombrita redonda (local a la torre): guarda crema, campo de color y un rombo central; 1-2 cm sobre el piso.</summary>
        private static void StationRug(LowPolyMesh b, Vector3 center, Color field)
        {
            b.Frustum(Matrix4x4.Translate(center + Vector3.up * 0.004f), 0.38f, 0.38f, 0f, 0.008f, 16, RugBorder);
            b.Frustum(Matrix4x4.Translate(center + Vector3.up * 0.006f), 0.33f, 0.33f, 0f, 0.008f, 16, field);
            b.Frustum(Matrix4x4.Translate(center + Vector3.up * 0.008f), 0.12f, 0.12f, 0f, 0.008f, 4, RugBorder);
        }

        /// <summary>
        /// 2 · DEJAR FLOTANDO: pedestal con un cubo fantasma dorado encima (solo aristas, sin collider). Dejar cualquier objeto movible flotando
        /// adentro del cubo (E mantenida / Agarre mantenido) prende el farolito (World.TutorialPinStation).
        /// </summary>
        private static TutorialExercise PinStation(Transform parent, Material material, float angle, float y)
        {
            const string name = "Exercise_Pin";
            float R = GrabFloorRules.StationR;
            Vector3 foot = parent.position + TowerBuilder.Polar(R, angle, y);
            float yaw = TowerBuilder.TangentYaw(angle);
            Pedestal(parent, material, name, foot, yaw);

            // Cubo de aristas (12 listones finos).
            var cube = new LowPolyMesh();
            float h = PinCube * 0.5f;
            const float bar = 0.018f;
            foreach (float u in new[] { -h, h })
                foreach (float v in new[] { -h, h })
                {
                    cube.Box(Matrix4x4.Translate(new Vector3(u, 0f, v)), new Vector3(bar, PinCube, bar), GhostGold);
                    cube.Box(Matrix4x4.Translate(new Vector3(0f, u, v)), new Vector3(PinCube, bar, bar), GhostGold);
                    cube.Box(Matrix4x4.Translate(new Vector3(u, v, 0f)), new Vector3(bar, bar, PinCube), GhostGold);
                }
            Vector3 cubeAt = foot + Vector3.up * PinCubeY;
            var frame = MapBuilder.Place(name + "_Frame", parent, MapBuilder.SaveMesh(cube.Build("Tutorial_PinCube")), material, cubeAt, Quaternion.Euler(0f, yaw, 0f));
            frame.isStatic = false;

            var exerciseGo = new GameObject(name);
            exerciseGo.transform.SetParent(parent, false);
            exerciseGo.transform.SetPositionAndRotation(cubeAt, Quaternion.Euler(0f, yaw, 0f));
            var glow = LecternLamp(parent, material, name, angle, R, y, TutorialLecternRules.SignBehind(angle));
            var exercise = exerciseGo.AddComponent<TutorialExercise>();
            exercise.Configure(TutorialExercise.Kind.Pin, glow);
            var station = exerciseGo.AddComponent<TutorialPinStation>();
            station.Configure(exercise, h);
            EditorUtility.SetDirty(station);
            GrabSign(parent, material, "Note_Tutorial_Pin", angle, y, FloorTwoText.Pin);
            return exercise;
        }

        /// <summary>
        /// 3 · LIENZO: un pedestal con una hoja acostada encima, un papel fantasma parado flotando donde hay que dejarla, el farolito de «hecho»
        /// al costado del cartel y el cartel detras.
        /// </summary>
        private static TutorialExercise PaperStation(Transform parent, Material material, Transform props, GameObject template, string name, float angle, float y,
            TutorialExercise.Kind kind, string noteName, string text)
        {
            float R = GrabFloorRules.StationR;
            Vector3 foot = parent.position + TowerBuilder.Polar(R, angle, y);
            float yaw = TowerBuilder.TangentYaw(angle);

            Pedestal(parent, material, name, foot, yaw);

            // Hoja acostada sobre el pedestal (se agarra con E).
            PhysicalCanvas paper = null;
            if (template != null)
            {
                var sheet = CanvasDesigns.SheetAt(template, name + "_Paper", foot + Vector3.up * (PedestalTop + 0.015f), Quaternion.Euler(90f, yaw, 0f), PaperSize, false);
                sheet.transform.SetParent(props, true);
                paper = sheet.GetComponent<PhysicalCanvas>();
            }

            // Fantasma encima del pedestal; el farolito al costado del cartel.
            var spot = new GameObject(name);
            spot.transform.SetParent(parent, false);
            spot.transform.position = foot + Vector3.up * GhostHeight;
            var glow = LecternLamp(parent, material, name, angle, R, y, TutorialLecternRules.SignBehind(angle));
            var exercise = spot.AddComponent<TutorialExercise>();
            exercise.Configure(kind, glow);
            exercise.ConfigurePaper(paper, PaperSize, yaw);
            GrabSign(parent, material, noteName, angle, y, text);
            return exercise;
        }

        /// <summary>Pedestal de piedra (zocalo, fuste y tapa) con su collider; el pie queda en <paramref name="foot"/> y la tapa a <see cref="PedestalTop"/>.</summary>
        private static void Pedestal(Transform parent, Material material, string name, Vector3 foot, float yaw)
        {
            var b = new LowPolyMesh();
            // Madera oscura con cantos dorados, con la paleta de los muebles y marcos de la torre (TowerDecor); la tapa queda a PedestalTop como antes.
            b.Box(Matrix4x4.Translate(new Vector3(0f, 0.06f, 0f)), new Vector3(0.62f, 0.12f, 0.62f), PedestalWood, PedestalWood * 1.1f);
            b.Box(Matrix4x4.Translate(new Vector3(0f, 0.125f, 0f)), new Vector3(0.64f, 0.014f, 0.64f), PedestalTrim);
            b.Box(Matrix4x4.Translate(new Vector3(0f, 0.48f, 0f)), new Vector3(0.4f, 0.72f, 0.4f), PedestalWoodLight, PedestalWoodLight * 1.08f);
            foreach (float band in new[] { 0.26f, 0.7f })
                b.Box(Matrix4x4.Translate(new Vector3(0f, band, 0f)), new Vector3(0.42f, 0.022f, 0.42f), PedestalTrim);
            b.Box(Matrix4x4.Translate(new Vector3(0f, PedestalTop - 0.085f, 0f)), new Vector3(0.69f, 0.014f, 0.69f), PedestalTrim);
            b.Box(Matrix4x4.Translate(new Vector3(0f, PedestalTop - 0.04f, 0f)), new Vector3(0.66f, 0.08f, 0.66f), PedestalWood * 1.12f, PedestalWood);
            var pedestal = MapBuilder.Place(name + "_Pedestal", parent, MapBuilder.SaveMesh(b.Build("Tutorial_" + name + "Pedestal")), material, foot, Quaternion.Euler(0f, yaw, 0f));
            pedestal.isStatic = true;
            var col = pedestal.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, PedestalTop * 0.5f, 0f);
            col.size = new Vector3(0.66f, PedestalTop, 0.66f);
        }

        // ---------------------------------------------------------------- piso 1: el piso de dibujo (pisos22)

        /// <summary>
        /// pisos22 (Tamara, 2026-12-09; plano Docs/Torre/v3c/piso1.svg): la mesa 1 tapa la salida de la escalera (con 1 m para rodearla) y despues
        /// seis atriles van del lado de ADENTRO de la baranda del hueco, en orden (sentido antihorario): 2 el libro «Cómo se arma un hechizo», 3-5
        /// los calcos (sigilo de Tierra, Columna, circulo), 6 borrar y 7 el primer hechizo, sin plantilla: su piedra abre la puerta de la bajada
        /// (pisos24). Un circulo chico de sogas bajas arma el borde de adentro del pasillo (pisos24: sin macetas ni alfombras en el centro); entre
        /// estacion y estacion hay una cuerda baja que cae al terminar la anterior, la estacion que sigue tiene su farol prendido (y las hechas
        /// tambien) y, si alguien se saltea pasos, se le avisa (World.TutorialFloorGuide).
        /// Cada cartel va detras de su estacion, en la baranda (o en la pared, el de la mesa). Angulos y radios: TutorialLecternRules.
        /// </summary>
        public const string RefillName = "Tutorial_Refill", EraseName = "Tutorial_Erase", BookStationName = "Tutorial_Book", CastName = "Tutorial_Cast";
        public const string GuideName = "Tutorial_Guide_1";
        /// <summary>Pluma fantasma que se mete en el tintero (pista de RECARGAR, sobre todo para VR): punta sobre la boca del tintero y recorrido (m).</summary>
        private const float DipHintTop = 0.2f, DipHintTravel = 0.17f;
        /// <summary>Herramientas de la mesa 1 (TowerProps.ToolsAt: impares en la fila de adelante, la que mira al centro) y su corrimiento hacia
        /// la punta que da a la escalera (+X). El tintero (indice 1) queda adelante, en la primera columna.</summary>
        private static readonly string[] TableTools = { "Pen", "Inkwell", "Pencil", "Pen" };
        private const float TableToolsShift = 0.3f, TableToolsStep = 0.2f;
        /// <summary>Cartel de madera detras de cada atril: distancia del atril 7 (detras de su pedestal de la piedra), alto del centro y medidas (m).</summary>
        private const float SignBehindFinal = 0.9f, SignY = 1.75f, SignW = 1.05f, SignH = 0.62f;
        /// <summary>Farol de guia de cada estacion (World.TutorialFloorGuide prende el de la que sigue): alto, alcance e intensidad.</summary>
        private const float GuideLightY = 2.4f, GuideLightRange = 3.2f, GuideLightIntensity = 2.2f;
        private static readonly Color GuideLightColor = new Color(1f, 0.8f, 0.5f);
        private static readonly Color RopeColor = new Color(0.78f, 0.6f, 0.32f), RopeTassel = new Color(0.62f, 0.17f, 0.15f);
        /// <summary>Sendero de la llegada (radio, angulo): de la boca de la escalera dobla hacia el lado de adentro de la mesa 1.</summary>
        private static readonly Vector2[] ArrivalRunner = { new Vector2(4.95f, 6f), new Vector2(4.75f, 354f), new Vector2(4.25f, 349f), new Vector2(3.95f, 338f) };

        /// <summary>
        /// 1 · MESA de herramientas (TowerProps.StudyTableCenter, la arma TowerBuilder.Interior): adelante de quien baja la escalera, de punta,
        /// a lo largo de su linea de vista (TutorialLecternRules.TableYaw). Lleva dos plumas, un lapiz y el tintero FIJO de RECARGAR (con la
        /// pluma fantasma que se mete en el) en la punta que da a la escalera, del lado de adentro; el farolito en la otra punta y el cartel en
        /// postes, pasando la mesa, de cara a la escalera.
        /// </summary>
        private static TutorialExercise TableStation(Transform parent, Material material, float y)
        {
            Vector3 desk = parent.position + TowerProps.StudyTableCenter;
            Quaternion rot = Quaternion.Euler(0f, TowerProps.StudyTableYaw, 0f);
            float halfZ = TowerProps.StudyTableDepth * 0.5f - 0.08f;
            // ToolsAt: indice 1 -> fila 1 (z = +halfZ/2), columna 0 (x = -paso/2 + corrimiento); los tinteros fijos van a ras de la cubierta (0,82).
            Vector3 inkwell = desk + rot * new Vector3(-0.5f * TableToolsStep + TableToolsShift, 0f, 0.5f * halfZ) + Vector3.up * 0.82f;

            var exerciseGo = new GameObject(RefillName);
            exerciseGo.transform.SetParent(parent, false);
            exerciseGo.transform.position = inkwell;
            var glow = CheckLamp(parent, material, RefillName + "_Lamp",
                TowerProps.StudyTableCenter + rot * new Vector3(-TowerProps.StudyTableWidth * 0.5f + 0.1f, 0.82f + 0.15f, TowerProps.StudyTableDepth * 0.5f - 0.13f));
            var exercise = exerciseGo.AddComponent<TutorialExercise>();
            exercise.Configure(TutorialExercise.Kind.Refill, glow);
            var station = exerciseGo.AddComponent<TutorialRefillStation>();
            station.Configure(exercise);
            EditorUtility.SetDirty(station);

            // Indices 50+: nombres distintos de los de otras mesas; TowerProps los borra y este metodo los vuelve a clonar en cada Build.
            TowerProps.ToolsAt(desk, TowerProps.StudyTableYaw, TowerProps.StudyTableWidth, TowerProps.StudyTableDepth, TableTools, TableToolsStep, TableToolsShift, material, 50);
            DipHint(parent, material, exercise, inkwell + Vector3.up * 0.07f, y);
            Vector2 sign = TutorialLecternRules.TableSignXZ;
            PostSign(parent, material, "Note_Tutorial_Refill", parent.position + new Vector3(sign.x, y + SignY, sign.y), TowerArrivalViewer(parent, y),
                StationText.Table1 + "\n" + StationText.Table2);
            return exercise;
        }

        /// <summary>Ojos de quien llega por la escalera (para orientar los carteles de la estacion 1).</summary>
        private static Vector3 TowerArrivalViewer(Transform parent, float y)
        {
            Vector2 foot = TowerArrivalRules.Foot;
            return parent.position + new Vector3(foot.x, y + SignY, foot.y);
        }

        /// <summary>Pluma fantasma dorada que baja y sube metiendose en el tintero (World.TutorialDipHint: se apaga al cumplir RECARGAR).</summary>
        private static void DipHint(Transform parent, Material material, TutorialExercise exercise, Vector3 inkwellTop, float y)
        {
            var ghost = new LowPolyMesh();
            Quaternion lean = Quaternion.Euler(0f, 0f, 12f);
            ghost.Box(Matrix4x4.TRS(lean * new Vector3(0f, 0.012f, 0f), lean, Vector3.one), new Vector3(0.008f, 0.024f, 0.008f), GhostGold);           // punta
            ghost.Box(Matrix4x4.TRS(lean * new Vector3(0f, 0.1f, 0f), lean, Vector3.one), new Vector3(0.014f, 0.16f, 0.014f), GhostGold * 0.8f);       // cana
            ghost.Box(Matrix4x4.TRS(lean * new Vector3(0.018f, 0.21f, 0f), lean * Quaternion.Euler(0f, 0f, -14f), Vector3.one), new Vector3(0.035f, 0.13f, 0.006f), GhostGold); // pluma
            // Flechita que apunta abajo, al costado.
            ghost.Box(Matrix4x4.TRS(new Vector3(-0.07f, 0.12f, 0f), Quaternion.identity, Vector3.one), new Vector3(0.01f, 0.08f, 0.01f), GhostGold);
            ghost.Box(Matrix4x4.TRS(new Vector3(-0.08f, 0.085f, 0f), Quaternion.Euler(0f, 0f, -40f), Vector3.one), new Vector3(0.01f, 0.035f, 0.01f), GhostGold);
            ghost.Box(Matrix4x4.TRS(new Vector3(-0.06f, 0.085f, 0f), Quaternion.Euler(0f, 0f, 40f), Vector3.one), new Vector3(0.01f, 0.035f, 0.01f), GhostGold);
            var hint = new GameObject(RefillName + "_DipHint");
            hint.transform.SetParent(parent, false);
            Vector3 toCenter = parent.position + new Vector3(0f, y, 0f) - inkwellTop;
            toCenter.y = 0f;
            hint.transform.SetPositionAndRotation(inkwellTop, Quaternion.LookRotation(-toCenter.normalized));   // se ve de perfil desde el centro
            var hintVisual = MapBuilder.Place("Visual", hint.transform, MapBuilder.SaveMesh(ghost.Build("Tutorial_DipHint")), material,
                inkwellTop + Vector3.up * DipHintTop, hint.transform.rotation);
            hintVisual.isStatic = false;
            var dip = hint.AddComponent<TutorialDipHint>();
            dip.Configure(exercise, hintVisual.transform, DipHintTravel);
            EditorUtility.SetDirty(dip);
        }

        /// <summary>
        /// Textos de los carteles del piso de dibujo (PC; en VR los cambia World.VrTutorialTexts por el nombre del cartel). Cada cartel dice solo
        /// QUE hacer: la teoria (que es el sigilo, los simbolos y el circulo) esta una sola vez, en el libro del atril 2.
        /// </summary>
        private static class StationText
        {
            public const string Table1 = "<b>1 · Pluma y tinta</b>";
            public const string Table2 = "[E]: agarrá la pluma\nApuntá al tintero\ny [R]: cargala";
            public const string Book = "<b>2 · Cómo es un hechizo</b>\n[E]: leé el libro";
            public const string Sigil = "<b>3 · El sigilo</b>\nCalcá el de <b>Tierra</b>";
            public const string Signs = "<b>4 · Los símbolos</b>\nCalcá la <b>Columna</b>\nalrededor";
            public const string Ring = "<b>5 · El círculo</b>\nCerralo de un trazo:\nasí se lanza";
            public const string Erase = "<b>6 · Borrar</b>\nSacá las dos rayas de más\nGoma: un trazo\n[Ctrl+Z] o [G]: deshacer\nTrapo: todo";
            // torre24 (Tamara, 2026-12-10): cartel arriba de la puerta de madera; uno viene de crear la piedra y se olvida de que se tira.
            public const string Stone = "<b>Tirá la piedra</b>\n[Q] arroja lo que tenés\nen la mano: ¡a la puerta!";
            public const string Final = "<b>7 · Tu primer hechizo</b>\nDibujá <b>Tierra</b> sin plantilla\nCon la piedra, golpeá\nfuerte la puerta";
        }

        /// <summary>
        /// Atril de 45° (piso de dibujo): papel FIJO inclinado sobre el atril estándar del grimorio (atriles25, D: CanvasDesigns.BookStand),
        /// con la columna bajo el borde de abajo de la tabla (del lado de quien dibuja), y el cartel de madera detras, sobre dos postes.
        /// <paramref name="ground"/> es el pie del atril y <paramref name="aim"/> la direccion (horizontal) de quien dibuja hacia el atril.
        /// Devuelve el lienzo (null sin la plantilla PaperCanvas: el atril del libro). Medidas: <see cref="TutorialLecternRules"/>; la cara con
        /// tinta (-Z) mira arriba y a quien dibuja. <paramref name="footMaxZ"/>: hasta donde llega el pie hacia afuera (el pedestal del atril 7).
        /// </summary>
        /// <summary>plumas26: portaplumas de los atriles con papel (m desde el pie del atril: al costado y hacia quien dibuja) y del caballete de la puerta.</summary>
        /// <summary>torre24: los dos atriles del piso de dibujo que llevan portaplumas (el del sigilo, al empezar a calcar, y el de la piedra, al final).</summary>
        public static readonly string[] TowerPenLecterns = { "Trace_Earth_Lectern", EaselEarthName };
        private const float LecternPenSide = 0.62f, LecternPenFront = 0.2f, EaselPenSide = 0.85f, EaselPenFront = 0.35f;

        private static GameObject Lectern(Transform parent, Transform canvasParent, Material material, GameObject template, string name, string canvasName,
            Vector3 ground, Vector3 aim, float paper, string signName, string signText, float signBehind, float footMaxZ = float.MaxValue)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, true);
            root.SetPositionAndRotation(ground, Quaternion.LookRotation(aim));
            Quaternion tilt = Quaternion.Euler(TutorialLecternRules.Tilt, 0f, 0f);
            Vector3 centerLocal = new Vector3(0f, TutorialLecternRules.PaperCenterY, 0f);
            float board = paper + TutorialLecternRules.BoardMargin * 2f;
            Vector2 edge = TutorialLecternRules.LowerEdge(paper);

            var b = new LowPolyMesh();
            // Con papel: marco abierto (la piedra del atril 7 sale por detras). El del libro (sin plantilla): tabla maciza.
            var (postCenter, postSize) = CanvasDesigns.BookStand(b, Matrix4x4.identity, centerLocal, TutorialLecternRules.Tilt,
                new Vector2(board, board), template != null ? paper : 0f, -1f, footMaxZ);
            // Postes del cartel.
            float postH = SignY - SignH * 0.5f;
            foreach (float side in new[] { -1f, 1f })
                b.Box(Matrix4x4.Translate(new Vector3(side * (SignW * 0.5f - 0.06f), postH * 0.5f, signBehind + 0.03f)), new Vector3(0.05f, postH, 0.05f), WoodDark);
            var support = MapBuilder.Place(name + "_Support", root, MapBuilder.SaveMesh(b.Build("Tutorial_" + name + "_Support")), material, root.position, root.rotation);
            // Sin batching: el resplandor del tutorial copia esta malla (KI-227).
            UnityEditor.GameObjectUtility.SetStaticEditorFlags(support, (UnityEditor.StaticEditorFlags)~0 & ~UnityEditor.StaticEditorFlags.BatchingStatic);
            var postCol = support.AddComponent<BoxCollider>();
            postCol.center = postCenter;
            postCol.size = postSize;
            var boardCol = support.AddComponent<BoxCollider>();   // la tabla, en caja: lo que se le apoye no se cae a traves
            boardCol.center = new Vector3(0f, TutorialLecternRules.PaperCenterY, 0.02f);
            boardCol.size = new Vector3(board, 0.05f, 0.05f);

            Vector3 signAt = root.TransformPoint(new Vector3(0f, SignY, signBehind));
            Note(parent, material, signName, signAt, root.TransformPoint(new Vector3(0f, SignY, -1f)), signText, SignW, SignH, 0.5f, false, false);

            if (template == null) return null;
            // plumas26: portaplumas con una pluma al costado del atril, del lado de quien dibuja (los postes del cartel quedan detras).
            // torre24 (Tamara, 2026-12-10): eran demasiadas (una por atril); queda un par por grupo (TowerPenLecterns).
            if (System.Array.IndexOf(TowerPenLecterns, name) >= 0)
                PenRests.OnPost(parent, material, name, root.TransformPoint(new Vector3(-LecternPenSide, 0f, -LecternPenFront)), root.eulerAngles.y);
            var canvasGo = CanvasDesigns.FixedAt(template, material, canvasName, root.TransformPoint(centerLocal), root.rotation * tilt, paper, paper);
            canvasGo.transform.SetParent(canvasParent != null ? canvasParent : root, true);
            return canvasGo;
        }

        /// <summary>Pie y direccion de un atril del recorrido: en <paramref name="angle"/> a <paramref name="r"/>, mirando hacia la baranda.</summary>
        private static (Vector3 ground, Vector3 aim) LecternSpot(Transform parent, float angle, float r, float y) =>
            (parent.position + TowerBuilder.Polar(r, angle, y), TowerBuilder.Polar(1f, angle, 0f));

        /// <summary>Farolito de «hecho» de un atril: en un poste, al costado del cartel.</summary>
        private static GameObject LecternLamp(Transform parent, Material material, string name, float angle, float r, float y, float signBehind)
        {
            Vector3 side = TowerBuilder.Polar(1f, angle - 90f, 0f);
            Vector3 local = TowerBuilder.Polar(r + signBehind, angle, y + SignY + 0.1f) + side * (SignW * 0.5f + 0.22f);
            return CheckLamp(parent, material, name + "_Lamp", local, SignY + 0.1f);
        }

        /// <summary>
        /// 2 · EL LIBRO: atril de 45° sin papel; encima esta el libro «Cómo se arma un hechizo» (lo pone MapDetails.LibraryBooks en el mismo lugar,
        /// con TutorialLecternRules). Leerlo cumple la estacion (World.TutorialFloorGuide).
        /// </summary>
        private static TutorialExercise BookLectern(Transform parent, Material material, float y)
        {
            float angle = TutorialLecternRules.BookAngle, r = TutorialLecternRules.BookR, behind = TutorialLecternRules.SignBehind(angle);
            var (ground, aim) = LecternSpot(parent, angle, r, y);
            var exerciseGo = new GameObject(BookStationName);
            exerciseGo.transform.SetParent(parent, false);
            exerciseGo.transform.position = ground + Vector3.up * TutorialLecternRules.PaperCenterY;
            var exercise = exerciseGo.AddComponent<TutorialExercise>();
            exercise.Configure(TutorialExercise.Kind.Read, LecternLamp(parent, material, BookStationName, angle, r, y, behind));
            Lectern(parent, null, material, null, BookStationName + "_Lectern", "", ground, aim, PaperSize, "Note_Tutorial_Book", StationText.Book, behind);
            return exercise;
        }

        /// <summary>
        /// Atriles 3 a 5: calco (<paramref name="glyphId"/>: "earth", "column" o el circulo) sobre el papel fijo inclinado. Al dibujar encima algo
        /// que la copia (Lab.TutorialTraceStation + TutorialTraceRules) se completa el TutorialExercise y se enciende el farolito.
        /// </summary>
        private static TutorialExercise TraceLectern(Transform parent, Material material, Transform props, GameObject template, string name, float angle, float y,
            string glyphId, string signName, string signText)
        {
            float r = TutorialLecternRules.LecternR, behind = TutorialLecternRules.SignBehind(angle);
            var (ground, aim) = LecternSpot(parent, angle, r, y);
            var exerciseGo = new GameObject(name);
            exerciseGo.transform.SetParent(parent, false);
            exerciseGo.transform.position = ground + Vector3.up * TutorialLecternRules.PaperCenterY;
            var exercise = exerciseGo.AddComponent<TutorialExercise>();
            exercise.Configure(TutorialExercise.Kind.Trace, LecternLamp(parent, material, name, angle, r, y, behind));

            var sheet = Lectern(parent, props, material, template, name + "_Lectern", name + "_Paper", ground, aim, PaperSize, signName, signText, behind);
            if (sheet == null) return exercise;
            var guide = sheet.AddComponent<TutorialPaperGuide>();
            var gso = new SerializedObject(guide);
            gso.FindProperty("glyphId").stringValue = glyphId;
            gso.FindProperty("showAim").boolValue = false;
            gso.FindProperty("ghostColor").colorValue = EarthGhost;
            gso.ApplyModifiedProperties();
            var trace = sheet.AddComponent<TutorialTraceStation>();
            trace.Configure(exercise);
            EditorUtility.SetDirty(trace);
            return exercise;
        }

        /// <summary>
        /// Atril 6 · BORRAR: papel fijo inclinado que ya trae un dibujo (el sigilo de tierra) y dos rayas de mas; sacar las dos rayas (goma o
        /// deshacer) sin borrar el dibujo completa el ejercicio (Lab.TutorialEraseStation). Al costado, un pedestal con una goma y un trapo.
        /// </summary>
        private static TutorialExercise EraseLectern(Transform parent, Material material, Transform props, GameObject template, float angle, float y)
        {
            float r = TutorialLecternRules.LecternR, behind = TutorialLecternRules.SignBehind(angle);
            var (ground, aim) = LecternSpot(parent, angle, r, y);
            var exerciseGo = new GameObject(EraseName);
            exerciseGo.transform.SetParent(parent, false);
            exerciseGo.transform.position = ground + Vector3.up * TutorialLecternRules.PaperCenterY;
            var exercise = exerciseGo.AddComponent<TutorialExercise>();
            exercise.Configure(TutorialExercise.Kind.Erase, LecternLamp(parent, material, EraseName, angle, r, y, behind));

            var sheet = Lectern(parent, props, material, template, EraseName + "_Lectern", EraseName + "_Paper", ground, aim, PaperSize, "Note_Tutorial_Erase", StationText.Erase, behind);
            if (sheet != null)
            {
                var erase = sheet.AddComponent<TutorialEraseStation>();
                erase.Configure(exercise);
                EditorUtility.SetDirty(erase);
            }

            // Goma y trapo sobre un pedestal al costado (indices 60+, se vuelven a clonar en cada Build).
            Vector3 foot = parent.position + TowerBuilder.Polar(r, TutorialLecternRules.EraseToolsAngle, y);
            float yaw = TowerBuilder.TangentYaw(TutorialLecternRules.EraseToolsAngle);
            Pedestal(parent, material, EraseName + "_Tools", foot, yaw);
            TowerProps.ToolsAt(foot + Vector3.up * (PedestalTop - 0.82f), yaw, 0.66f, 0.66f, new[] { "Eraser", "Rag" }, 0.3f, 0f, material, 60);
            return exercise;
        }

        /// <summary>
        /// Atril 7 · TU PRIMER HECHIZO (Easel_Earth): papel fijo inclinado con la plantilla del sello de Tierra (sigilo + circulo; pisos24, Tamara:
        /// «el atril de tierra no tiene la plantilla»). El hechizo sale por la cara opuesta a quien dibuja (AwayFromViewer), abajo y detras del
        /// papel, y una piedra cae en el pedestal bajo con borde (Easel_Earth_Catch). Lanzar cualquier hechizo desde este papel cumple la estacion;
        /// con la piedra se abre la puerta de la bajada (World.TutorialFloorGuide, World.StoneDoor). Mantiene los nombres Easel_Earth y Easel_Earth_Canvas
        /// (harness, InteractHint).
        /// </summary>
        private static (TutorialExercise exercise, DrawingCanvas canvas) FinalLectern(Transform parent, Material material, float y)
        {
            var template = GameObject.Find("PaperCanvas");
            foreach (string stale in new[] { EaselEarthName + "_Canvas", EaselEarthName })
            {
                var old = GameObject.Find(stale);
                if (old != null) Object.DestroyImmediate(old);
            }
            float angle = TutorialLecternRules.FinalAngle, r = TutorialLecternRules.FinalR;
            var (ground, aim) = LecternSpot(parent, angle, r, y);
            var exerciseGo = new GameObject(CastName);
            exerciseGo.transform.SetParent(parent, false);
            exerciseGo.transform.position = ground + Vector3.up * TutorialLecternRules.PaperCenterY;
            var exercise = exerciseGo.AddComponent<TutorialExercise>();
            exercise.Configure(TutorialExercise.Kind.Cast, LecternLamp(parent, material, CastName, angle, r, y, SignBehindFinal));

            var canvasGo = Lectern(parent, null, material, template, EaselEarthName, EaselEarthName + "_Canvas", ground, aim,
                MapTutorialStations.CanvasSize, "Note_Tutorial_Final", StationText.Final, SignBehindFinal,
                TutorialLecternRules.CatchCenter - TutorialLecternRules.CatchHalf - 0.02f);
            Transform root = parent.Find(EaselEarthName);

            // Pedestal bajo de atras con borde: la piedra cae adentro y no rueda.
            var c = new LowPolyMesh();
            float top = TutorialLecternRules.CatchTop, half = TutorialLecternRules.CatchHalf, zc = TutorialLecternRules.CatchCenter;
            const float rim = 0.07f, wall = 0.04f;
            c.Box(Matrix4x4.Translate(new Vector3(0f, top * 0.5f, zc)), new Vector3(half * 2f, top, half * 2f), PedestalWood, PedestalWood * 1.1f);
            c.Box(Matrix4x4.Translate(new Vector3(0f, top + 0.004f, zc)), new Vector3(half * 2f - wall * 2f, 0.008f, half * 2f - wall * 2f), new Color(0.4f, 0.36f, 0.3f));
            var rims = new (Vector3 at, Vector3 size)[]
            {
                (new Vector3(-half + wall * 0.5f, top + rim * 0.5f, zc), new Vector3(wall, rim, half * 2f)),
                (new Vector3(half - wall * 0.5f, top + rim * 0.5f, zc), new Vector3(wall, rim, half * 2f)),
                (new Vector3(0f, top + rim * 0.5f, zc - half + wall * 0.5f), new Vector3(half * 2f, rim, wall)),
                (new Vector3(0f, top + rim * 0.5f, zc + half - wall * 0.5f), new Vector3(half * 2f, rim, wall)),
            };
            foreach (var (at, size) in rims) c.Box(Matrix4x4.Translate(at), size, PedestalTrim);
            var catchGo = MapBuilder.Place(EaselEarthName + "_Catch", root, MapBuilder.SaveMesh(c.Build("Tutorial_EarthCatch")), material, root.position, root.rotation);
            catchGo.isStatic = true;
            var baseCol = catchGo.AddComponent<BoxCollider>();
            baseCol.center = new Vector3(0f, top * 0.5f, zc);
            baseCol.size = new Vector3(half * 2f, top, half * 2f);
            foreach (var (at, size) in rims)
            {
                var rc = catchGo.AddComponent<BoxCollider>();
                rc.center = at;
                rc.size = size;
            }

            if (canvasGo == null) { Debug.LogWarning("[Mapa] sin PaperCanvas: el atril final queda sin papel"); return (exercise, null); }
            var dc = canvasGo.GetComponent<DrawingCanvas>();
            if (dc != null)
            {
                var so = new SerializedObject(dc);
                so.FindProperty("emissionSide").enumValueIndex = (int)EmissionSide.AwayFromViewer;
                so.ApplyModifiedProperties();
            }
            // pisos24: plantilla del sello de Tierra dibujada en el papel, como en los calcos (sigilo de tierra + el circulo que lo lanza: la
            // piedra comun, la misma del taller de piedra de afuera). Sin paginas: no cuenta aciertos ni fallos, solo se ve.
            var guide = canvasGo.AddComponent<TutorialPaperGuide>();
            var gso = new SerializedObject(guide);
            gso.FindProperty("glyphId").stringValue = "earth";
            gso.FindProperty("withRing").boolValue = true;
            gso.FindProperty("showAim").boolValue = false;
            gso.FindProperty("ghostColor").colorValue = EarthGhost;
            gso.ApplyModifiedProperties();
            EditorUtility.SetDirty(guide);
            return (exercise, dc);
        }

        /// <summary>
        /// pisos24 (Tamara: «sacá lo del centro; las sogas forman ese circulo, en tramos cortos atados a postecitos»): circulo de sogas bajas
        /// (TutorialLecternRules.RopeHeight, se saltan) en TutorialLecternRules.RingR, con un postecito cada TutorialLecternRules.RingPosts y la
        /// soga un poco caida entre poste y poste. Un collider fino por tramo. Es el borde de adentro del pasillo del piso de dibujo.
        /// </summary>
        public const string RopeRingName = "Tutorial_RopeRing_1";

        private static void RopeRing(Transform parent, Material material, float y)
        {
            int n = TutorialLecternRules.RingPosts;
            float r = TutorialLecternRules.RingR, h = TutorialLecternRules.RopeHeight;
            const float sag = 0.05f;
            var b = new LowPolyMesh();
            for (int k = 0; k < n; k++)
            {
                float a0 = 360f * k / n, a1 = 360f * (k + 1) / n;
                Vector3 p0 = TowerBuilder.Polar(r, a0, y), p1 = TowerBuilder.Polar(r, a1, y);
                // Postecito de madera con remate de bronce y pie de hierro.
                b.Box(Matrix4x4.Translate(p0 + Vector3.up * ((h + 0.06f) * 0.5f)), new Vector3(0.06f, h + 0.06f, 0.06f), WoodDark);
                b.Box(Matrix4x4.Translate(p0 + Vector3.up * (h + 0.07f)), new Vector3(0.08f, 0.03f, 0.08f), Brass);
                b.Box(Matrix4x4.Translate(p0 + Vector3.up * 0.015f), new Vector3(0.14f, 0.03f, 0.14f), Iron);
                // Soga en dos tramos que bajan al medio (atada arriba de cada poste).
                Vector3 top0 = p0 + Vector3.up * h, top1 = p1 + Vector3.up * h, low = (p0 + p1) * 0.5f + Vector3.up * (h - sag);
                RopeSpan(b, top0, low);
                RopeSpan(b, low, top1);
                Vector3 d = p1 - p0;
                var col = new GameObject($"{RopeRingName}_{k + 1}");
                col.transform.SetParent(parent, false);
                col.transform.localPosition = (p0 + p1) * 0.5f + Vector3.up * (h * 0.5f);
                col.transform.localRotation = Quaternion.LookRotation(d.normalized);
                col.AddComponent<BoxCollider>().size = new Vector3(0.1f, h, d.magnitude);
                col.isStatic = true;
            }
            MapBuilder.Place(RopeRingName, parent, MapBuilder.SaveMesh(b.Build(RopeRingName)), material, parent.position, Quaternion.identity).isStatic = true;
        }

        /// <summary>Tramo recto de soga de <paramref name="a"/> a <paramref name="b"/> (un poco mas largo: las juntas no se abren).</summary>
        private static void RopeSpan(LowPolyMesh mesh, Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            mesh.Box(Matrix4x4.TRS((a + b) * 0.5f, Quaternion.LookRotation(d.normalized), Vector3.one), new Vector3(0.03f, 0.03f, d.magnitude + 0.02f), RopeColor);
        }

        /// <summary>
        /// Cuerda baja (TutorialLecternRules.RopeHeight, se salta) de <paramref name="r0"/> a <paramref name="r1"/> en ese angulo: dos postes,
        /// la cuerda un poco caida y una borla al medio. Se puede apagar (no es estatica): la apaga World.TutorialFloorGuide.
        /// </summary>
        private static GameObject Rope(Transform parent, Material material, string name, float angle, float r0, float r1, float y)
        {
            float h = TutorialLecternRules.RopeHeight, mid = (r0 + r1) * 0.5f, half = (r1 - r0) * 0.5f;
            var b = new LowPolyMesh();
            Matrix4x4 m = Radial(mid, angle, y);
            foreach (float x in new[] { -half, half })
            {
                b.Box(m * Matrix4x4.Translate(new Vector3(x, (h + 0.08f) * 0.5f, 0f)), new Vector3(0.06f, h + 0.08f, 0.06f), Brass);
                b.Box(m * Matrix4x4.Translate(new Vector3(x, 0.02f, 0f)), new Vector3(0.18f, 0.04f, 0.18f), Iron);
            }
            // Cuerda en dos tramos que bajan 6 cm al medio.
            float sag = 0.06f, slope = Mathf.Atan2(sag, half) * Mathf.Rad2Deg;
            b.Box(m * Matrix4x4.TRS(new Vector3(-half * 0.5f, h - sag * 0.5f, 0f), Quaternion.Euler(0f, 0f, -slope), Vector3.one), new Vector3(half + 0.02f, 0.035f, 0.035f), RopeColor);
            b.Box(m * Matrix4x4.TRS(new Vector3(half * 0.5f, h - sag * 0.5f, 0f), Quaternion.Euler(0f, 0f, slope), Vector3.one), new Vector3(half + 0.02f, 0.035f, 0.035f), RopeColor);
            b.Box(m * Matrix4x4.Translate(new Vector3(0f, h - sag - 0.07f, 0f)), new Vector3(0.05f, 0.12f, 0.05f), RopeTassel);
            var go = MapBuilder.Place(name, parent, MapBuilder.SaveMesh(b.Build("Tutorial_" + name)), material, parent.position, Quaternion.identity);
            go.isStatic = false;
            var col = new GameObject("Collider");
            col.transform.SetParent(go.transform, false);
            col.transform.localPosition = TowerBuilder.Polar(mid, angle, y + h * 0.5f);
            col.transform.localRotation = Quaternion.Euler(0f, -angle, 0f);
            col.AddComponent<BoxCollider>().size = new Vector3(r1 - r0, h, 0.12f);
            return go;
        }

        /// <summary>Alfombras del centro del piso 2 (solo decoracion, sin collider): una grande redonda y cuatro chicas alrededor.</summary>
        private static void CenterRugs(Transform parent, Material material, float y, string name)
        {
            var b = new LowPolyMesh();
            b.Frustum(Matrix4x4.Translate(new Vector3(0f, y + 0.004f, 0f)), 1.5f, 1.5f, 0f, 0.008f, 24, RugBorder);
            b.Frustum(Matrix4x4.Translate(new Vector3(0f, y + 0.006f, 0f)), 1.38f, 1.38f, 0f, 0.008f, 24, RugRed);
            b.Frustum(Matrix4x4.Translate(new Vector3(0f, y + 0.008f, 0f)), 0.8f, 0.8f, 0f, 0.008f, 24, RugBlue);
            b.Frustum(Matrix4x4.Translate(new Vector3(0f, y + 0.01f, 0f)), 0.3f, 0.3f, 0f, 0.008f, 4, RugBorder);
            foreach (float a in new[] { 45f, 135f, 225f, 315f })
                StationRug(b, TowerBuilder.Polar(1.6f, a, y + 0.004f), RugBlue);
            MapBuilder.Place(name, parent, MapBuilder.SaveMesh(b.Build(name)), material, parent.position, Quaternion.identity).isStatic = true;
        }

        /// <summary>Farol de guia de una estacion (luz puntual, apagada): World.TutorialFloorGuide prende el de la que sigue.</summary>
        private static Light GuideLight(Transform parent, string name, float r, float angle, float y)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = TowerBuilder.Polar(r, angle, y + GuideLightY);
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = GuideLightRange;
            light.intensity = GuideLightIntensity;
            light.color = GuideLightColor;
            light.shadows = LightShadows.None;
            light.enabled = false;
            return light;
        }

        /// <summary>Cartel de aviso «Te salteaste el paso N» (apagado; el texto lo pone World.TutorialFloorGuide), sobre el cartel de la estacion.</summary>
        private static GameObject SkipSign(Transform parent, Material material, int station, Vector3 at, Vector3 viewer)
        {
            var go = Note(parent, material, $"Note_Tutorial_Skip_{station + 1}", at, viewer, "Te salteaste un paso", SignW, 0.38f, 0.45f, false, false);
            go.isStatic = false;
            go.SetActive(false);
            return go;
        }

        /// <summary>
        /// 5 · DIANA: colgada frente al muro (GrabFloorRules.TargetR, cara del muro sin ventana), de cara al centro, con su farolito al costado y
        /// el cartel al otro costado; enfrente, la alfombra de tiro con tres cajitas, por afuera del sendero.
        /// </summary>
        private static TutorialExercise Target(Transform parent, Material material, Transform props, float angle, float y)
        {
            Vector3 at = parent.position + TowerBuilder.Polar(GrabFloorRules.TargetR, angle, y + 1.3f);
            Quaternion rot = Quaternion.LookRotation(-TowerBuilder.Polar(1f, angle, 0f));   // la cara mira al centro
            // Diana redonda: tablero de madera, anillos rojo / blanco / rojo / blanco y un centro dorado en relieve (+Z mira al centro del piso);
            // dos postes detras la apoyan en el piso (el eje Y de los frustums se gira a +Z con Rx(90)).
            // Tamara (build c8d8a002): «dejá un blanco claro para practicar el tiro». La diana es un 25 % mas grande (radio 0,65 m), con el
            // centro a 1,25 m, y enfrente hay una alfombra de tiro con tres cajitas, a ~1,5 m: se tira desde ahi sin buscar nada.
            const float S = 1.25f;
            var b = new LowPolyMesh();
            Matrix4x4 R = Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f));
            Color red = new Color(0.82f, 0.18f, 0.14f), white = new Color(0.95f, 0.91f, 0.8f), gold = new Color(1.4f, 1.0f, 0.3f);
            b.Frustum(R, 0.52f * S, 0.52f * S, -0.06f, 0.04f, 20, WoodDark, true, true);
            (float r, float z0, float z1, Color c)[] rings =
            {
                (0.46f * S, 0.04f, 0.055f, red), (0.37f * S, 0.055f, 0.07f, white), (0.28f * S, 0.07f, 0.085f, red), (0.19f * S, 0.085f, 0.1f, white),
            };
            foreach (var ring in rings) b.Frustum(R, ring.r, ring.r, ring.z0, ring.z1, 20, ring.c, true, false);
            b.Frustum(R, 0.1f * S, 0.03f, 0.1f, 0.2f, 12, gold, true, false);
            b.Box(Matrix4x4.Translate(new Vector3(-0.38f, -0.62f, -0.14f)), new Vector3(0.08f, 1.25f, 0.08f), WoodDark);
            b.Box(Matrix4x4.Translate(new Vector3(0.38f, -0.62f, -0.14f)), new Vector3(0.08f, 1.25f, 0.08f), WoodDark);
            b.Box(Matrix4x4.Translate(new Vector3(0f, -0.3f, -0.14f)), new Vector3(0.84f, 0.07f, 0.07f), WoodDark);
            var plate = MapBuilder.Place("Exercise_Target", parent, MapBuilder.SaveMesh(b.Build("Tutorial_Target")), material, at, rot);
            // Sin batching: su resplandor (InteractHint) copia la malla y en Quest seria la combinada del lote (KI-227).
            UnityEditor.GameObjectUtility.SetStaticEditorFlags(plate, (UnityEditor.StaticEditorFlags)~0 & ~UnityEditor.StaticEditorFlags.BatchingStatic);
            var targetCol = plate.AddComponent<BoxCollider>();
            targetCol.center = new Vector3(0f, 0f, 0.02f);
            targetCol.size = new Vector3(1.04f * S, 1.04f * S, 0.2f);
            // Farolito en un poste al costado de la diana (del lado de donde se viene), fuera del blanco.
            var glow = CheckLamp(parent, material, "Exercise_Target_Lamp", TowerBuilder.Polar(GrabFloorRules.TargetR, angle - 11f, y + 2.1f), 2.1f);
            var exercise = plate.AddComponent<TutorialExercise>();
            exercise.Configure(TutorialExercise.Kind.Hit, glow);

            // Alfombra de tiro (azul con guarda crema y una raya de tiza del lado de la diana) y tres cajas chicas en fila en su borde de atras.
            Vector3 matAt = TowerBuilder.Polar(GrabFloorRules.ThrowMatR, angle, y);
            Quaternion matRot = Quaternion.LookRotation(TowerBuilder.Polar(1f, angle, 0f));   // +Z hacia la diana
            var mat = new LowPolyMesh();
            // Va sobre las alfombras del centro (hasta 1,4 cm): 1,2 cm mas arriba que antes.
            mat.Box(Matrix4x4.TRS(matAt + Vector3.up * 0.017f, matRot, Vector3.one), new Vector3(ThrowMatW + 0.08f, 0.01f, ThrowMatL + 0.08f), RugBorder);
            mat.Box(Matrix4x4.TRS(matAt + Vector3.up * 0.021f, matRot, Vector3.one), new Vector3(ThrowMatW, 0.01f, ThrowMatL), RugRed);
            mat.Box(Matrix4x4.TRS(matAt + matRot * new Vector3(0f, 0.024f, ThrowMatL * 0.5f - 0.06f), matRot, Vector3.one), new Vector3(ThrowMatW - 0.06f, 0.008f, 0.035f), RugBorder);
            MapBuilder.Place("Tutorial_ThrowMat", parent, MapBuilder.SaveMesh(mat.Build("Tutorial_ThrowMat")), material, parent.position, Quaternion.identity).isStatic = true;
            for (int i = 0; i < 3; i++)
            {
                Vector3 boxAt = matAt + matRot * new Vector3((i - 1) * 0.46f, 0.035f, -ThrowMatL * 0.5f + 0.1f);   // cajas chicas de 0,4 m: en fila, sin tocarse
                MovablesSetup.Prop(props, material, "Throw_Box_" + (char)('A' + i), MovablesSetup.Kind.SmallBox, parent.position + boxAt, angle * 2f + i * 25f);
            }
            // Rotulo acostado sobre la alfombra, legible desde la diana hacia atras (desde donde se para quien tira).
            var tagGo = new GameObject("Tutorial_ThrowMat_Label");
            tagGo.transform.SetParent(parent, false);
            tagGo.transform.SetPositionAndRotation(parent.position + matAt + matRot * new Vector3(0f, 0.032f, 0.12f), matRot * Quaternion.Euler(90f, 0f, 0f));
            var tag = tagGo.AddComponent<TMPro.TextMeshPro>();
            SignFont(tag);
            tag.rectTransform.sizeDelta = new Vector2(ThrowMatW - 0.08f, 0.3f);
            tag.alignment = TMPro.TextAlignmentOptions.Center;
            tag.enableAutoSizing = true;
            tag.fontSizeMin = 0.1f;
            tag.fontSizeMax = 0.5f;
            tag.color = RugBorder;
            tag.text = "tirá desde acá";

            // Cartel al costado de la diana (del lado de la pila), en la baranda, a la altura de los ojos: no tapa el blanco.
            GrabSign(parent, material, "Note_Tutorial_Target", angle + 16f, y, FloorTwoText.Target);
            return exercise;
        }

        /// <summary>Baranda del borde interior del hueco de la rampa en un piso (la misma en el piso 2 y en el piso 1).</summary>
        private static void HoleRail(LowPolyMesh b, Transform parent, Material material, string name, float y, Vector3 origin)
        {
            Rails(b, parent, name, TowerBuilder.RampInner, HoleFrom, RailEnd, y);
            // El cierre del hueco cruza la rampa que sube por encima (a 61 grados esta 1,7 m sobre el piso); barandas23: se salta como las otras.
            RailSegment(b, parent, name + "_End", TowerBuilder.Polar(TowerBuilder.RampInner, HoleFrom, y), TowerBuilder.Polar(TowerBuilder.InnerRadius, HoleFrom, y));
            var rail = MapBuilder.Place(name, parent, MapBuilder.SaveMesh(b.Build(name)), material, origin, Quaternion.identity);
            rail.isStatic = true;
        }

        // ---------------------------------------------------------------- nivel 3: objetos magicos

        /// <summary>Caballete del viento (planta baja): posicion (angulo/radio). El atril de la tierra del piso 1 esta en TutorialLecternRules.FinalAngle.</summary>
        public const float EaselDoorAngle = 250f, EaselDoorR = 3.8f;
        public const string EaselEarthName = "Easel_Earth", EaselDoorName = "Easel_Door";

        private static void MagicFloor(Transform parent, Transform props, Material material)
        {
            float y = TowerBuilder.FloorHeight;
            Vector3 o = parent.position;
            var rails = new LowPolyMesh();
            HoleRail(rails, parent, material, "Tutorial_Rail_1", y, o);

            // pisos24 (Tamara): la bajada la tapa una puerta con bisagra y traba que se abre USANDO la piedra del atril 7 (antes una cortina
            // que se abria sola al lanzar el hechizo).
            StoneDoor stoneDoor = BuildStoneDoor(parent, props, material, y);
            StoneDoorSign(parent, material, y);

            // Restos de versiones anteriores que cuelgan de la raiz de la escena o de la torre (no los borra el Build): el caballete del viento
            // viejo y la mesa chica de cuadernos y sus hojas.
            foreach (string retired in new[] { "Easel_Wind_Canvas", "Easel_Wind", "NotebookTable", "Study_Sheet_A", "Study_Sheet_B" })
            {
                var stale = GameObject.Find(retired);
                if (stale != null) Object.DestroyImmediate(stale);
            }

            // Las 7 estaciones en el orden del recorrido (TutorialLecternRules.StationAngles).
            var template = GameObject.Find("PaperCanvas");
            var steps = new TutorialExercise[TutorialLecternRules.StationAngles.Length];
            steps[0] = TableStation(parent, material, y);
            steps[1] = BookLectern(parent, material, y);
            steps[2] = TraceLectern(parent, material, props, template, "Trace_Earth", TutorialLecternRules.SigilAngle, y, "earth", "Note_Tutorial_TraceEarth", StationText.Sigil);
            steps[3] = TraceLectern(parent, material, props, template, "Trace_Column", TutorialLecternRules.SignsAngle, y, "column", "Note_Tutorial_TraceColumn", StationText.Signs);
            steps[4] = TraceLectern(parent, material, props, template, "Trace_Ring", TutorialLecternRules.RingAngle, y, TutorialPaperGuide.RingId, "Note_Tutorial_TraceRing", StationText.Ring);
            steps[5] = EraseLectern(parent, material, props, template, TutorialLecternRules.EraseAngle, y);
            var (castStep, finalCanvas) = FinalLectern(parent, material, y);
            steps[6] = castStep;

            // El pasillo: circulo chico de sogas en el centro (pisos24: sin macetas ni alfombras), sendero de la llegada y cuerdas, que salen del
            // circulo y van atadas a sus propios postecitos.
            RopeRing(parent, material, y);
            Runner(parent, material, y, "Tutorial_Runner_1", ArrivalRunner, 0.5f);
            float ropeFrom = TutorialLecternRules.RingOuter + 0.04f;
            var ropes = new GameObject[TutorialLecternRules.RopeAngles.Length];
            for (int i = 0; i < ropes.Length; i++)
            {
                float a = TutorialLecternRules.RopeAngles[i];
                ropes[i] = Rope(parent, material, $"Tutorial_Rope_1_{i + 1}", a, ropeFrom, TutorialLecternRules.RopeOuter(a), y);
            }
            var shortcuts = new GameObject[TutorialLecternRules.ShortcutRopeAngles.Length];
            for (int i = 0; i < shortcuts.Length; i++)
            {
                float a = TutorialLecternRules.ShortcutRopeAngles[i];
                shortcuts[i] = Rope(parent, material, $"Tutorial_Rope_1_Shortcut_{i + 1}", a, ropeFrom, TowerBuilder.WallRadius(a, 0.1f), y);
            }

            // Faroles de guia, avisos de salteo y puntos donde se para quien usa cada estacion.
            int n = steps.Length;
            var guides = new Light[n];
            var skips = new GameObject[n];
            var stands = new Vector2[n];
            Vector3 eye = o + new Vector3(0f, y + SignY, 0f);
            for (int i = 0; i < n; i++)
            {
                float a = TutorialLecternRules.StationAngles[i];
                float r = i == 0 ? TutorialLecternRules.TableR : i == 1 ? TutorialLecternRules.BookR : i == n - 1 ? TutorialLecternRules.FinalR : TutorialLecternRules.LecternR;
                guides[i] = GuideLight(parent, $"Tutorial_Guide_1_{i + 1}", r, a, y);
                Vector2 tableSign = TutorialLecternRules.TableSignXZ;
                Vector3 skipAt = i == 0
                    ? o + new Vector3(tableSign.x, y + SignY + SignH * 0.5f + 0.27f, tableSign.y)
                    : o + TowerBuilder.Polar(r + (i == n - 1 ? SignBehindFinal : TutorialLecternRules.SignBehind(a)), a, y + SignY + SignH * 0.5f + 0.27f);
                skips[i] = SkipSign(parent, material, i, skipAt, eye);
                Vector2 s = TutorialLecternRules.Stand(i);
                Vector3 standAt = o + TowerBuilder.Polar(s.x, s.y, 0f);
                stands[i] = new Vector2(standAt.x, standAt.z);
            }

            var guideGo = new GameObject(GuideName);
            guideGo.transform.SetParent(parent, false);
            var guide = guideGo.AddComponent<TutorialFloorGuide>();
            guide.Configure(steps, stands, guides, ropes, shortcuts, skips, stoneDoor, finalCanvas, BasicsBookId, 1);
            EditorUtility.SetDirty(guide);
        }

        /// <summary>
        /// pisos24 (Tamara: «la puerta se abre USANDO la piedra, empujandola o tirandola; toda con fisica»): puerta de madera de pared a baranda
        /// en <see cref="StoneDoorAngle"/>. La hoja es un Rigidbody con HingeJoint de eje vertical anclado al muro (su origen es la bisagra; la hoja
        /// va por su -X local, hacia la baranda) y lleva Movable: el jugador la agarra o la empuja, pero trabada solo se mueve el juego de la
        /// bisagra. La traba es un pasador de hierro del lado de atras (-Z, hacia la bajada), en la punta libre, metido en una grapa de la
        /// baranda: el jugador no llega. La suelta un golpe fuerte de la piedra (World.StoneDoor, StoneDoorRules) y el pasador cae con fisica.
        /// </summary>
        private static StoneDoor BuildStoneDoor(Transform parent, Transform props, Material material, float y)
        {
            float a = StoneDoorAngle, H = StoneDoorHeight, T = StoneDoorThickness;
            float hingeR = TowerBuilder.WallRadius(a, 0.1f), freeR = TowerBuilder.RampInner + 0.1f, width = hingeR - freeR;
            Vector3 o = parent.position;
            Quaternion rot = Quaternion.Euler(0f, -a, 0f);   // +X radial hacia afuera; +Z hacia los angulos crecientes (el lado de quien llega)
            Vector3 hinge = o + TowerBuilder.Polar(hingeR, a, y + StoneDoorLift);

            // Hoja: tablas verticales, dos flejes de hierro con sus bisagras y, del lado de quien llega, una chapa con un tirador.
            var m = new LowPolyMesh();
            const int planks = 6;
            float pw = width / planks;
            for (int i = 0; i < planks; i++)
                m.Box(Matrix4x4.Translate(new Vector3(-pw * (i + 0.5f), H * 0.5f, 0f)), new Vector3(pw - 0.012f, H - (i % 2) * 0.03f, T), i % 2 == 0 ? Wood : Wood * 0.88f, WoodDark);
            foreach (float band in new[] { 0.35f, H - 0.35f })
            {
                m.Box(Matrix4x4.Translate(new Vector3(-width * 0.5f, band, 0f)), new Vector3(width - 0.03f, 0.08f, T + 0.016f), Iron);
                m.Box(Matrix4x4.Translate(new Vector3(-0.03f, band, 0f)), new Vector3(0.1f, 0.15f, T + 0.03f), Iron);
            }
            m.Box(Matrix4x4.Translate(new Vector3(-width + 0.2f, 1.05f, T * 0.5f + 0.006f)), new Vector3(0.12f, 0.22f, 0.012f), Iron);
            m.Box(Matrix4x4.Translate(new Vector3(-width + 0.2f, 1.05f, T * 0.5f + 0.04f)), new Vector3(0.04f, 0.14f, 0.04f), Brass);
            var go = MapBuilder.Place(StoneDoorName, props, MapBuilder.SaveMesh(m.Build("Tutorial_StoneDoor")), material, hinge, rot);
            go.isStatic = false;
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(-width * 0.5f, H * 0.5f, 0f);
            col.size = new Vector3(width, H, T);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = StoneDoorMass;
            rb.useGravity = true;
            rb.angularDamping = 1.2f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var joint = go.AddComponent<HingeJoint>();
            joint.anchor = Vector3.zero;
            joint.axis = Vector3.up;
            joint.autoConfigureConnectedAnchor = true;   // anclada al mundo en la pose cerrada
            joint.useSpring = false;
            joint.useLimits = true;
            joint.limits = new JointLimits { min = -StoneDoorRules.LatchedPlay, max = StoneDoorRules.LatchedPlay };

            // Traba: pasador del lado de atras, en la punta libre; sobresale de la hoja y entra en la grapa de la baranda.
            var bm = new LowPolyMesh();
            bm.Box(Matrix4x4.identity, new Vector3(0.26f, 0.05f, 0.05f), Iron);
            bm.Box(Matrix4x4.Translate(new Vector3(0.06f, 0.05f, 0f)), new Vector3(0.025f, 0.08f, 0.025f), Iron);
            Vector3 boltLocal = new Vector3(-width + 0.03f, 1.05f, -T * 0.5f - 0.035f);
            var bolt = MapBuilder.Place(StoneDoorName + "_Bolt", go.transform, MapBuilder.SaveMesh(bm.Build("Tutorial_StoneDoorBolt")), material,
                go.transform.TransformPoint(boltLocal), rot);
            bolt.isStatic = false;
            bolt.AddComponent<BoxCollider>().size = new Vector3(0.26f, 0.09f, 0.06f);   // solo cuando cae (World.StoneDoor la apaga mientras traba)

            // Grapa de la baranda (fija, sin collider) y la viga de arriba (dintel).
            var fixedParts = new LowPolyMesh();
            Vector3 staple = go.transform.TransformPoint(new Vector3(-width - 0.05f, 1.05f, -T * 0.5f - 0.035f)) - o;
            fixedParts.Box(Matrix4x4.TRS(staple, rot, Vector3.one), new Vector3(0.05f, 0.14f, 0.09f), Iron);
            float mid = (TowerBuilder.RampInner + TowerBuilder.InnerRadius) * 0.5f;
            fixedParts.Box(Radial(mid, a, y + StoneDoorLift + H + 0.1f), new Vector3(TowerBuilder.InnerRadius - TowerBuilder.RampInner + 0.1f, 0.14f, 0.16f), Wood, WoodDark);
            MapBuilder.Place(StoneDoorName + "_Frame", parent, MapBuilder.SaveMesh(fixedParts.Build("Tutorial_StoneDoorFrame")), material, o, Quaternion.identity).isStatic = true;

            var movable = go.AddComponent<Movable>();
            var so = new SerializedObject(movable);
            so.FindProperty("objectName").stringValue = "puerta";
            so.ApplyModifiedPropertiesWithoutUndo();
            var door = go.AddComponent<StoneDoor>();
            door.Configure(bolt.transform);
            EditorUtility.SetDirty(door);
            return door;
        }

        /// <summary>torre24: nombre del cartel de arriba de la puerta de madera del piso 1 («Tirá la piedra»; en VR lo cambia World.VrTutorialTexts).</summary>
        public const string StoneSignName = "Note_Tutorial_Stone";

        /// <summary>
        /// torre24 (Tamara): cartel fijo arriba de la puerta de madera (apoyado en el dintel), del lado de quien llega desde el atril 7, que recuerda
        /// que [Q] arroja lo que se tiene en la mano: la piedra se crea en el atril y hay que tirarla contra la puerta.
        /// </summary>
        private static void StoneDoorSign(Transform parent, Material material, float y)
        {
            float a = StoneDoorAngle, mid = (TowerBuilder.RampInner + TowerBuilder.InnerRadius) * 0.5f;
            Quaternion rot = Quaternion.Euler(0f, -a, 0f);   // +Z: hacia los angulos crecientes (el lado de quien llega)
            const float height = 0.5f, width = 1.3f;
            float cy = y + StoneDoorLift + StoneDoorHeight + 0.1f + 0.07f + height * 0.5f + 0.02f;   // sobre el dintel (0,14 m de alto, a StoneDoorHeight + 0,1)
            Vector3 at = parent.position + TowerBuilder.Polar(mid, a, cy) + rot * new Vector3(0f, 0f, 0.14f);
            Vector3 viewer = at + rot * new Vector3(0f, -0.4f, 3f);
            Note(parent, material, StoneSignName, at, viewer, StationText.Stone, width, height, 0.62f, false, false);
        }

        /// <summary>Libro del atril 2 del piso de dibujo (glifos.json; lo pone MapDetails.LibraryBooks).</summary>
        public const string BasicsBookId = "basics";

        /// <summary>
        /// Caballete con lienzo fijo de cara al jugador que apunta a <paramref name="target"/>. El lienzo emite por detras (lado opuesto
        /// a quien mira), asi que el caballete se gira con la cara visible hacia el lado contrario al objetivo.
        /// </summary>
        private static void MakeEasel(Material material, string name, Vector3 ground, Vector3 target, bool guide, string recipe, Color ghost, string glyph = "")
        {
            var template = GameObject.Find("PaperCanvas");
            if (template == null) { Debug.LogWarning("[Mapa] sin PaperCanvas: no se arma el caballete " + name); return; }
            Vector3 toTarget = target - ground;
            toTarget.y = 0f;
            float yaw = Mathf.Atan2(-toTarget.x, -toTarget.z) * Mathf.Rad2Deg;   // el +Z del caballete (cara visible) mira al lado contrario
            // estandares24: caballete estandar de 1 × 1,4 (el papel ya salia de esa medida y desbordaba el caballete de 0,9 × 1,2).
            CanvasDesigns.Easel(template, material, name, ground, yaw, false, 1f, 1.4f);
            // plumas26: portaplumas al costado del caballete, del lado de quien dibuja (+Z, la cara visible). No cuelga del caballete: es
            // un cuerpo movible y la bandeja se moveria con el.
            PenRests.OnPost(null, material, name, ground + Quaternion.Euler(0f, yaw, 0f) * new Vector3(EaselPenSide, 0f, EaselPenFront), yaw);
            // torre24: un par en la planta baja (una pluma a cada lado del caballete).
            PenRests.OnPost(null, material, name + "_B", ground + Quaternion.Euler(0f, yaw, 0f) * new Vector3(-EaselPenSide, 0f, EaselPenFront), yaw);
            var canvas = GameObject.Find(name + "_Canvas");
            // El hechizo sale por el lado contrario a quien dibuja (hacia el objetivo), no por la cara con tinta.
            var dc = canvas != null ? canvas.GetComponent<DrawingCanvas>() : null;
            if (dc != null)
            {
                var so = new SerializedObject(dc);
                so.FindProperty("emissionSide").enumValueIndex = (int)EmissionSide.AwayFromViewer;
                so.ApplyModifiedProperties();
            }
            if (canvas != null && guide)
            {
                var paperGuide = canvas.GetComponent<SpellSimulator.Lab.TutorialPaperGuide>();
                if (paperGuide == null) paperGuide = canvas.AddComponent<SpellSimulator.Lab.TutorialPaperGuide>();
                var gso = new SerializedObject(paperGuide);
                gso.FindProperty("recipeId").stringValue = recipe;
                // Con glifo: sigilo + anillo (sin signos), mas chico que el anillo para que se lea como sello.
                if (!string.IsNullOrEmpty(glyph))
                {
                    gso.FindProperty("glyphId").stringValue = glyph;
                    gso.FindProperty("withRing").boolValue = true;
                    gso.FindProperty("glyphSize").floatValue = 0.3f;
                }
                gso.FindProperty("ghostColor").colorValue = ghost;
                gso.ApplyModifiedProperties();
            }
        }

        // ---------------------------------------------------------------- nivel 4: la puerta

        private static void DoorLocks(Transform parent, Transform props, Material material, out Transform latches)
        {
            Vector3 o = parent.position;
            latches = new GameObject(DoorLatchesName).transform;
            latches.SetParent(props, false);

            // Sensor de viento de la puerta: una placa INVISIBLE del tamano de la hoja, justo delante de ella, con resorte. El viento la empuja y,
            // al apartarse, la puerta se destraba y se abre sola (la hoja es lo que se ve moverse; no hay pestillo ni barra que desaparezca).
            var sensor = new LowPolyMesh();
            sensor.Box(Matrix4x4.identity, new Vector3(0.1f, 0.1f, 0.1f), Wood);
            LatchBody(latches, material, "DoorLatch_Bar", sensor, o + TowerBuilder.Polar(TowerBuilder.WallRadius(LatchAngle, 0.12f) - LatchGap, LatchAngle, 1.5f), LatchAngle, new Vector3(0.12f, 2.6f, 1.6f), TowerTutorial.DoorSensorMass, false);
            var sensorGo = latches.Find("DoorLatch_Bar");
            Object.DestroyImmediate(sensorGo.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(sensorGo.GetComponent<MeshFilter>());

            // arte-mapa3 (Tamara): se saca el contrapeso colgado (288°). Sin cartel ni rótulo, en el Quest se leía como un «cuadrado gris»
            // que no hace nada, aun hecho pesa (KI-187); el muro de 288° queda para el espejo (WhaMirror.TowerAngle).
            // arte-mapa4b (Tamara: «es feo»): se saca también la piedra que la tierra con Crush rompía (234°, atajo sin cartel). La puerta
            // se abre solo con el viento (la solución con cartel y caballete) o salteando el tutorial.

            // Caballete de la planta baja (lienzo fijo apuntando al pestillo) y el cartel 14. Plantilla fantasma del viento tambien.
            MakeEasel(material, EaselDoorName, o + TowerBuilder.Polar(EaselDoorR, EaselDoorAngle, 0f), latches.Find("DoorLatch_Bar").position, true, "gust", WindGhost);
            // piso-dibujo20: la puerta de abajo no se abre empujando (está trabada hasta que el viento mueve el sensor); el cartel lo dice.
            WallCard(parent, material, "Note_Tutorial_Door", 342f, 0f, "<b>La puerta está trabada</b>", "Dibujá <b>viento</b> en el lienzo\ny apuntá a la puerta");
        }

        private static void LatchBody(Transform parent, Material material, string name, LowPolyMesh mesh, Vector3 at, float angle, Vector3 colliderSize, float mass, bool liftOnly)
        {
            var go = MapBuilder.Place(name, parent, MapBuilder.SaveMesh(mesh.Build("Tutorial_" + name)), material, at, Quaternion.Euler(0f, -angle, 0f));
            go.isStatic = false;
            go.AddComponent<BoxCollider>().size = colliderSize;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            var cloth = go.AddComponent<TutorialCloth>();
            cloth.SetLiftOnly(liftOnly);
            cloth.SetDrops(!liftOnly);   // el pestillo cae al piso; el contrapeso se queda levantado
        }

        /// <summary>Baranda en arco, a ese radio, entre dos angulos (un tramo cada 12 grados).</summary>
        private static void Rails(LowPolyMesh b, Transform parent, string name, float radius, float from, float to, float y)
        {
            const float span = 12f;
            bool prevSkipped = false;
            for (float a = from; a < to - 0.01f; a += span)
            {
                float a1 = Mathf.Min(a + span, to);
                // El collider se corre 10 cm hacia afuera del pasillo de la rampa (el borde interno hacia el centro, el externo hacia el muro): asi quien
                // sube o baja pegado a la baranda de la rampa no lo roza ni se traba.
                bool inner = radius <= TowerBuilder.RampInner + 0.01f;
                float push = inner ? -0.1f : radius >= TowerBuilder.InnerRadius - 0.01f ? 0.1f : 0f;
                // KI-187: en la boca de la escalera que llega desde abajo (StairRailFrom..RampTurn) ya está su baranda de madera torneada
                // a 4 cm de este radio: las dos se cruzaban. Ahí queda solo el collider (invisible, pegado a la baranda de la escalera).
                float mid = (a + a1) * 0.5f;
                bool overStair = inner && mid >= StairRailFrom && mid <= TowerBuilder.RampTurn + 1f;
                RailSegment(overStair ? null : b, parent, $"{name}_{Mathf.RoundToInt(mid)}", TowerBuilder.Polar(radius, a, y), TowerBuilder.Polar(radius, a1, y),
                    RailColliderHeight, push, firstPost: a == from || prevSkipped);
                prevSkipped = overStair;
            }
        }

        /// <summary>
        /// Ángulo desde el que el pasamanos de la escalera que sube del piso de abajo asoma sobre el piso (RailHeight 0,9 de 5 m de subida
        /// en 180°: 180 · (1 − 0,9/5) ≈ 148°). Ver <see cref="Rails"/>.
        /// </summary>
        private const float StairRailFrom = 146f;

        /// <summary>
        /// Tramo de baranda de p0 a p1 (locales a la torre): postes, pasamanos y travesaño, con un collider. Con <paramref name="b"/> nulo,
        /// solo el collider. <paramref name="firstPost"/> en false no repite el poste de p0 (lo puso el tramo anterior).
        /// </summary>
        private static void RailSegment(LowPolyMesh b, Transform parent, string name, Vector3 p0, Vector3 p1, float colliderHeight = RailColliderHeight, float pushRadial = 0f,
            bool firstPost = true)
        {
            Vector3 d = p1 - p0, mid = (p0 + p1) * 0.5f;
            Quaternion rot = Quaternion.LookRotation(d.normalized);
            if (b != null)
            {
                // KI-187: el poste termina 1 cm bajo la cara de arriba del pasamanos (antes coincidían y parpadeaban los dos colores de madera),
                // y cada poste se dibuja una sola vez aunque lo compartan dos tramos.
                const float postHeight = RailHeight - 0.01f;
                if (firstPost) b.Box(Matrix4x4.Translate(p0 + Vector3.up * postHeight * 0.5f), new Vector3(0.08f, postHeight, 0.08f), WoodDark);
                b.Box(Matrix4x4.Translate(p1 + Vector3.up * postHeight * 0.5f), new Vector3(0.08f, postHeight, 0.08f), WoodDark);
                b.Box(Matrix4x4.TRS(mid + Vector3.up * (RailHeight - 0.03f), rot, Vector3.one), new Vector3(0.1f, 0.06f, d.magnitude), Wood);
                b.Box(Matrix4x4.TRS(mid + Vector3.up * (RailHeight * 0.5f), rot, Vector3.one), new Vector3(0.05f, 0.05f, d.magnitude), Wood);
            }
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Vector3 flatMid = new Vector3(mid.x, 0f, mid.z);
            Vector3 push = flatMid.sqrMagnitude > 0.01f ? flatMid.normalized * pushRadial : Vector3.zero;
            go.transform.localPosition = mid + push + Vector3.up * RailHeight * 0.5f;
            go.transform.localRotation = rot;
            var railCol = go.AddComponent<BoxCollider>();
            railCol.center = new Vector3(0f, (colliderHeight - RailHeight) * 0.5f, 0f);
            // Fino (4 cm): el jugador que va pegado a la baranda interna de la rampa no roza este collider y no se traba.
            railCol.size = new Vector3(0.04f, colliderHeight, d.magnitude + 0.08f);
            go.isStatic = true;
        }

        /// <summary>Marco local con +X a lo largo del radio en ese angulo, centrado a esa distancia del eje de la torre.</summary>
        private static Matrix4x4 Radial(float radius, float angle, float y) =>
            Matrix4x4.TRS(TowerBuilder.Polar(radius, angle, y), Quaternion.Euler(0f, -angle, 0f), Vector3.one);

        private static void Collider(Transform parent, string name, float radius, float angle, float y, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = TowerBuilder.Polar(radius, angle, y);
            go.transform.localRotation = Quaternion.Euler(0f, -angle, 0f);
            go.AddComponent<BoxCollider>().size = size;
            go.isStatic = true;
        }

        /// <summary>
        /// Nota flotante: una tarjeta de pergamino con dos o tres palabras, centrada en <paramref name="at"/> y de cara a viewer.
        /// Es un cuerpo fisico sin gravedad (World.FloatingNote): el viento o un golpe la mueven y vuelve sola a su lugar.
        /// Con <paramref name="floating"/> en false queda fija (sin Rigidbody), como los carteles clavados en los postes de la terraza.
        /// </summary>
        /// <summary>Espesor del tablero de los carteles de adentro (el texto va 4 mm delante de cada cara).</summary>
        private const float NoteDepth = 0.03f;

        /// <summary>Letras de los carteles de la torre en Lora, como los de afuera y las tiendas (si la fuente no esta, queda la de TMP).</summary>
        private static void SignFont(TMPro.TextMeshPro label)
        {
            var font = FontBuilder.LoadBookFont();
            if (font != null) label.font = font;
        }

        private static GameObject Note(Transform parent, Material material, string name, Vector3 at, Vector3 viewer, string text, float width = 0.92f, float height = 0.34f, float fontMax = 0f, bool bothSides = false, bool floating = true)
        {
            // tutorial17 (Tamara): el mismo estilo que los carteles de madera de afuera (CanvasDesigns.Sign): tablero de madera clara,
            // marco de la madera oscura del poste y letras en Lora. Antes era una tarjeta de pergamino con un marco finito.
            var b = new LowPolyMesh();
            b.Box(Matrix4x4.identity, new Vector3(width, height, NoteDepth), CanvasDesigns.SignBoard);
            Color trim = CanvasDesigns.SignPost;
            const float t = 0.035f;
            b.Box(Matrix4x4.Translate(new Vector3(0f, height * 0.5f, 0.004f)), new Vector3(width + t * 2f, t, NoteDepth + 0.012f), trim);
            b.Box(Matrix4x4.Translate(new Vector3(0f, -height * 0.5f, 0.004f)), new Vector3(width + t * 2f, t, NoteDepth + 0.012f), trim);
            b.Box(Matrix4x4.Translate(new Vector3(width * 0.5f, 0f, 0.004f)), new Vector3(t, height, NoteDepth + 0.012f), trim);
            b.Box(Matrix4x4.Translate(new Vector3(-width * 0.5f, 0f, 0.004f)), new Vector3(t, height, NoteDepth + 0.012f), trim);
            Vector3 look = viewer - at;
            look.y = 0f;
            // El texto se lee desde -Z.
            var go = MapBuilder.Place(name, parent, MapBuilder.SaveMesh(b.Build($"Tutorial_Note_{Mathf.RoundToInt(width * 100f)}x{Mathf.RoundToInt(height * 100f)}")), material, at, Quaternion.LookRotation(-look.normalized));
            go.isStatic = false;
            go.AddComponent<BoxCollider>().size = new Vector3(width, height, 0.04f);
            if (floating)
            {
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = 0.3f;
                rb.useGravity = false;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                go.AddComponent<FloatingNote>();
            }
            else go.isStatic = true;

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(go.transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 0f, -NoteDepth * 0.5f - 0.004f);
            var label = labelGo.AddComponent<TMPro.TextMeshPro>();
            SignFont(label);
            label.rectTransform.sizeDelta = new Vector2(width - 0.08f, height - 0.08f);
            label.alignment = TMPro.TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 0.2f;
            label.fontSizeMax = fontMax > 0f ? fontMax : height > 0.4f ? 1.1f : 1.4f;
            // textos23: los saltos de línea van escritos (título, acción y control, cada uno en su renglón); sin cortes de TMP, el
            // auto-size achica hasta que entren todos (medido con Tools/pendiente/textos23/medir.mjs).
            label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            label.color = CanvasDesigns.SignInk;
            // textos23: [E], [Gatillo de abajo]... en negrita y rojo (ControlScheme.ToRich); el sprite asset deja poner íconos en el texto
            // (los gatillos de VR, que VrTutorialTexts escribe en este mismo label).
            label.spriteAsset = AssetDatabase.LoadAssetAtPath<TMPro.TMP_SpriteAsset>(InfoIconsBuilder.SpriteAssetPath);
            label.text = SpellSimulator.UI.ControlScheme.ToRich(text);
            if (bothSides)
            {
                // Misma leyenda por detras (el texto de TextMeshPro no se ve desde el reves).
                var back = Object.Instantiate(labelGo, go.transform);
                back.name = "LabelBack";
                back.transform.localPosition = new Vector3(0f, 0f, NoteDepth * 0.5f + 0.004f);
                back.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }
            // iconos23: ícono de la acción u objeto a la izquierda (SignIconMath por el nombre); el texto se corre a la derecha. La cara de atrás no lo lleva.
            float iconWidth = SignIcons.Add(go, material, Vector3.zero, width, height, -NoteDepth * 0.5f);
            if (iconWidth > 0f)
            {
                label.rectTransform.sizeDelta = new Vector2(width - iconWidth - 0.04f, height - 0.08f);
                // anchoredPosition3D y no transform.localPosition: los carteles que quedan apagados se guardaron en x 0, encima del ícono.
                label.rectTransform.anchoredPosition3D = new Vector3((iconWidth - 0.04f) * 0.5f, 0f, -NoteDepth * 0.5f - 0.004f);
                label.alignment = TMPro.TextAlignmentOptions.Left;
            }
            return go;
        }
    }
}
