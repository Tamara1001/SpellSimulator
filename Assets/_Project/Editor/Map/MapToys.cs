using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.World;
using SpellSimulator.World.Map;
using SpellSimulator.Canvas;
using SpellSimulator.Lab;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Juguetes de fisica de las zonas (KI-203/204, Tamara 2026-12-07: «zonas para experimentar», sin objetivo ni premio).
    /// Bolos del taller de piedra (Tamara 2026-12-07, en lugar de la rampa de troncos automatica: «crear una piedra redonda y tirarla por
    /// la rampa para voltear los bolos» y, despues, «una pared de tierra para desviarla») y la fogata del campo de fuego.
    /// </summary>
    public static class MapToys
    {
        // Rampa de los bolos, en el espacio local del taller de piedra (+Z = hacia el muro de practica, +X = derecha mirando al muro).
        // Misma rampa que la de troncos (fisica3); arriba, una plataforma plana con escalera atras donde va el papel del ejercicio 1.
        internal const float ChuteZ = 4.4f, ChuteTopX = 8.6f, ChuteFootX = 5.2f, ChuteTopY = 1.4f, ChuteWidth = 1.4f, TopLength = 1.4f;
        /// <summary>Papel del ejercicio 1 (acostado sobre la plataforma) y donde se para quien dibuja (local del taller; para info-tutoriales).</summary>
        public static readonly Vector3 BowlCanvasAt = new Vector3(9.1f, 0.03f, ChuteZ), BowlStandAt = new Vector3(9.65f, 0f, ChuteZ);
        /// <summary>
        /// Muro del ejercicio 2: centro y normal (la cara que mira a la roca que baja, del lado de la rampa). bolos16: espejado hacia −Z.
        /// Del lado +Z la roca resbalaba por la cara del muro (el material por defecto no rebota) y terminaba contra la caja del taller
        /// (3,40; 5,60), lejos de los B; del lado −Z no hay nada en el camino y baja derecho hacia los B.
        /// </summary>
        public static readonly Vector2 WallCenter = new Vector2(4.2f, ChuteZ), WallNormal = new Vector2(0.79f, -0.61f);
        /// <summary>Del papel del ejercicio 2 al centro del muro: el sello de tierra en el piso lo levanta 0,9 m adelante (EarthShapes.Wall).</summary>
        public const float WallFromCanvas = 0.9f, StandFromCanvas = 0.8f;
        /// <summary>Papel del ejercicio 2 (acostado en el piso, sobre la normal del muro) y donde se para quien dibuja (detras, en la misma linea).</summary>
        public static readonly Vector3 DeflectCanvasAt = OnWallAxis(WallFromCanvas, 0.03f), DeflectStandAt = OnWallAxis(WallFromCanvas + StandFromCanvas, 0f);
        /// <summary>
        /// bolos16: punta y direccion de los bolos B. Con rebote 0 la roca no sale reflejada: resbala por la cara del muro y baja casi
        /// derecho hacia −Z por x ≈ 4,3–4,6. Simulado sin Play (escena de previsualizacion, colliders del mapa): con el muro girado
        /// de −6° a +6° voltea 4 a 6 de los 6 B entre 3,4 y 5,6 s. Lejos de la linea recta (los A), del papel de la canaleta y del cartel.
        /// </summary>
        public static readonly Vector2 PinsBApex = new Vector2(4.45f, 2.5f), PinsBAlong = new Vector2(0f, -1f);

        /// <summary>Punto sobre la normal del muro, a <paramref name="fromWall"/> m de su centro (local del taller).</summary>
        public static Vector3 OnWallAxis(float fromWall, float y)
        {
            Vector2 p = WallCenter + WallNormal.normalized * fromWall;
            return new Vector3(p.x, y, p.y);
        }
        public const string PinsA = "EarthPins_A", PinsB = "EarthPins_B";
        /// <summary>bolos21b: pista del Orbe junto al ejercicio 1 (la busca el smoke).</summary>
        public const string OrbHint = "Tierra + Orbe: la piedra sale como una pelota que rueda.\nEl Orbe está en «Signos raros» (Archivo) y en la plaquita del atril.";
        /// <summary>Atriles de los dos ejercicios (fuera del catalogo de TutorialChallenges: <see cref="MapTutorialStations.BuildCustom"/>).</summary>
        public const string BowlStation = "earth.bowl", DeflectStation = "earth.deflect", BowlingSite = "Toy_Bowling";
        /// <summary>Lienzos fijos de los dos ejercicios (los busca el smoke): TutCanvas_earth_bowl y TutCanvas_earth_deflect.</summary>
        public static string BowlCanvas => TutorialChallenges.CanvasName(BowlStation);
        public static string DeflectCanvas => TutorialChallenges.CanvasName(DeflectStation);

        public static void Build(Transform map, Material lit)
        {
            var root = new GameObject("Toys").transform;
            root.SetParent(map, false);
            if (MapStructures.TryGetSite("EarthWorkshop", out Vector2 site, out Vector2 front)) Bowling(root, lit, site, front);
            else Debug.LogWarning("[Juguetes] falta el sitio «EarthWorkshop»: no se arman los bolos.");
            if (MapStructures.TryGetSite("FireField", out Vector2 fire, out Vector2 fireFront)) Campfire(root, lit, fire, fireFront);
            else Debug.LogWarning("[Juguetes] falta el sitio «FireField»: no se arma la fogata.");
        }

        // Fogata: en el pozo de la fogata del campo de fuego (MapStructures.FireField, «2. Fogata apagada», local (0, -2)).
        private const float PitX = 0f, PitZ = -2.0f;
        private const string TreeProfilePath = "Assets/_Project/Data/Materials/Arbol.asset", PaperProfilePath = "Assets/_Project/Data/Materials/Papel.asset";
        private static readonly Color Paper = new Color(0.95f, 0.86f, 0.62f), PaperRim = new Color(0.78f, 0.36f, 0.22f);

        private static void Campfire(Transform root, Material lit, Vector2 site, Vector2 front)
        {
            var t = new GameObject("Toy_Campfire").transform;
            t.SetParent(root, false);
            t.SetPositionAndRotation(MapBuilder.Ground(site.x, site.y), Quaternion.LookRotation(new Vector3(front.x, 0f, front.y)));
            Vector3 pit = new Vector3(PitX, Rel(t, PitX, PitZ), PitZ);

            // Leña en tipi: es lo que arde (madera de arbol: no se rompe al consumirse; Campfire la repone).
            var logs = new LowPolyMesh();
            for (int k = 0; k < 5; k++)
            {
                Quaternion around = Quaternion.Euler(0f, 30f + 72f * k, 0f);
                Vector3 c = around * Vector3.forward * 0.17f + Vector3.up * 0.2f;
                logs.Box(Matrix4x4.TRS(c, around * Quaternion.Euler(35f, 0f, 0f), Vector3.one), new Vector3(0.1f, 0.1f, 0.62f),
                    (k & 1) == 0 ? MapStructures.WoodB : MapStructures.WoodA, MapStructures.Plank);
            }
            var go = MapBuilder.Place("Campfire_Logs", t, MapBuilder.SaveMesh(logs.Build("Campfire_Logs")), lit, t.TransformPoint(pit), t.rotation);
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.22f, 0f);
            col.size = new Vector3(0.6f, 0.44f, 0.6f);
            var tree = UnityEditor.AssetDatabase.LoadAssetAtPath<Reactions.MaterialProfile>(TreeProfilePath);
            var reactive = go.AddComponent<Reactions.ElementReactive>();
            var rso = new UnityEditor.SerializedObject(reactive);
            rso.FindProperty("profile").objectReferenceValue = tree;
            rso.ApplyModifiedPropertiesWithoutUndo();
            go.AddComponent<Reactions.Campfire>();

            // Tres farolitos de papel sobre la mesa del campo (local (3, -2.9), tablero a 0,82 m): sobre la fogata encendida suben y flotan.
            var paper = UnityEditor.AssetDatabase.LoadAssetAtPath<Reactions.MaterialProfile>(PaperProfilePath);
            for (int i = 0; i < 3; i++)
            {
                var lantern = new LowPolyMesh();
                lantern.Frustum(Matrix4x4.identity, 0.11f, 0.14f, 0f, 0.26f, 8, Paper, true, false);
                lantern.Frustum(Matrix4x4.identity, 0.115f, 0.115f, 0f, 0.025f, 8, PaperRim, false, false);
                // Entre el tintero (x 2,45) y la bandeja de papeles (3,45; -2,9): dos adelante y uno atras (limpieza-atriles, 2026-12-07).
                float lx = i == 2 ? 2.94f : 2.8f + i * 0.28f, lz = i == 2 ? -3.12f : -2.75f;
                float tmin = Mathf.Min(Mathf.Min(Rel(t, 2.2f, -3.25f), Rel(t, 3.8f, -3.25f)), Mathf.Min(Rel(t, 2.2f, -2.55f), Rel(t, 3.8f, -2.55f)));
                Vector3 at = t.TransformPoint(new Vector3(lx, tmin + 0.83f, lz));
                var l = MapBuilder.Place($"Campfire_Lantern_{i}", t, MapBuilder.SaveMesh(lantern.Build($"Campfire_Lantern_{i}")), lit, at, t.rotation);
                var lc = l.AddComponent<BoxCollider>();
                lc.center = new Vector3(0f, 0.13f, 0f);
                lc.size = new Vector3(0.26f, 0.26f, 0.26f);
                var rb = l.AddComponent<Rigidbody>();
                rb.mass = 0.15f;
                rb.linearDamping = 1.6f;
                rb.angularDamping = 0.8f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                var movable = l.AddComponent<Movable>();
                var mso = new UnityEditor.SerializedObject(movable);
                mso.FindProperty("objectName").stringValue = "Farolito de papel";
                mso.ApplyModifiedPropertiesWithoutUndo();
                if (paper != null)
                {
                    var pr = l.AddComponent<Reactions.ElementReactive>();
                    var pso = new UnityEditor.SerializedObject(pr);
                    pso.FindProperty("profile").objectReferenceValue = paper;
                    pso.ApplyModifiedPropertiesWithoutUndo();
                }
                l.AddComponent<Respawnable>();
            }
        }

        private static float Rel(Transform t, float x, float z)
        {
            Vector3 w = t.TransformPoint(new Vector3(x, 0f, z));
            return ValleyShape.Height(w.x, w.z) - t.position.y;
        }

        private static readonly Color PinWhite = new Color(0.95f, 0.93f, 0.88f), PinRed = new Color(0.78f, 0.22f, 0.18f);

        /// <summary>
        /// Bolos: la rampa de siempre con una plataforma plana arriba (barandas a los costados, escalera atras y un empujon suave hacia la
        /// rampa: <see cref="RampKicker"/>), seis bolos al pie en la linea recta (ejercicio 1) y otros seis fuera de esa linea, a donde llega
        /// la roca si un muro de tierra la desvia (ejercicio 2). Cada ejercicio tiene su papel fijo acostado con la guia del sello y la hojita
        /// ocre de la traza unificada (formato de info-tutoriales, Docs/TRAZA_UNIFICADA_PLAN.md), y su farolito de «hecho», que prenden los
        /// bolos al caer (no el sello). Los bolos se vuelven a parar solos a los 6 s (<see cref="BowlingPins"/>).
        /// </summary>
        private static void Bowling(Transform root, Material lit, Vector2 site, Vector2 front)
        {
            var t = new GameObject(BowlingSite).transform;
            t.SetParent(root, false);
            t.SetPositionAndRotation(MapBuilder.Ground(site.x, site.y), Quaternion.LookRotation(new Vector3(front.x, 0f, front.y)));

            float footY = Rel(t, ChuteFootX, ChuteZ), topGround = Rel(t, ChuteTopX, ChuteZ);
            float topY = Mathf.Max(footY, topGround) + ChuteTopY;
            Vector3 foot = new Vector3(ChuteFootX, footY, ChuteZ), top = new Vector3(ChuteTopX, topY, ChuteZ);
            Vector3 run = top - foot;
            float length = run.magnitude;
            Quaternion tilt = Quaternion.FromToRotation(Vector3.right, run / length);
            Vector3 mid = (foot + top) * 0.5f;

            var b = new LowPolyMesh();
            const float thick = 0.12f;
            Vector3 deckCenter = mid + tilt * new Vector3(0f, -thick * 0.5f, 0f);
            b.Box(Matrix4x4.TRS(deckCenter, tilt, Vector3.one), new Vector3(length, thick, ChuteWidth), MapStructures.WoodB, MapStructures.Plank);
            Collider(t, "Toy_Bowling_Deck", deckCenter, tilt, new Vector3(length, thick, ChuteWidth));
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 c = mid + tilt * new Vector3(0f, 0.15f, side * (ChuteWidth * 0.5f + 0.05f));
                b.Box(Matrix4x4.TRS(c, tilt, Vector3.one), new Vector3(length, 0.3f, 0.1f), MapStructures.WoodA);
                Collider(t, $"Toy_Bowling_Rail_{(side < 0f ? "L" : "R")}", c, tilt, new Vector3(length, 0.3f, 0.1f));
            }
            // Plataforma de arriba (plana: ahi se para quien dibuja), barandas a los costados y escalera atras.
            float topEnd = ChuteTopX + TopLength;
            Vector3 deckTop = new Vector3((ChuteTopX + topEnd) * 0.5f, topY - thick * 0.5f, ChuteZ);
            b.Box(Matrix4x4.Translate(deckTop), new Vector3(TopLength, thick, ChuteWidth + 0.2f), MapStructures.WoodB, MapStructures.Plank);
            Collider(t, "Toy_Bowling_Top", deckTop, Quaternion.identity, new Vector3(TopLength, thick, ChuteWidth + 0.2f));
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 c = new Vector3(deckTop.x, topY + 0.15f, ChuteZ + side * (ChuteWidth * 0.5f + 0.15f));
                b.Box(Matrix4x4.Translate(c), new Vector3(TopLength, 0.3f, 0.1f), MapStructures.WoodA);
                Collider(t, $"Toy_Bowling_TopRail_{(side < 0f ? "L" : "R")}", c, Quaternion.identity, new Vector3(TopLength, 0.3f, 0.1f));
            }
            float stairGround = Rel(t, topEnd + 0.9f, ChuteZ);
            int steps = Mathf.Max(2, Mathf.CeilToInt((topY - stairGround) / 0.22f));
            float rise = (topY - stairGround) / steps;
            for (int k = 1; k < steps; k++)
            {
                float stepTop = topY - rise * k, x = topEnd + 0.15f + 0.3f * (k - 1);
                float bottom = Mathf.Min(stairGround, Rel(t, x, ChuteZ)) - 0.2f;
                var c = new Vector3(x, (stepTop + bottom) * 0.5f, ChuteZ);
                var size = new Vector3(0.3f, stepTop - bottom, 0.9f);
                b.Box(Matrix4x4.Translate(c), size, MapStructures.WoodA, MapStructures.Plank);
                Collider(t, $"Toy_Bowling_Step_{k}", c, Quaternion.identity, size);
            }
            foreach (float lx in new[] { topEnd - 0.05f, ChuteTopX + 0.05f, (ChuteTopX + ChuteFootX) * 0.5f })
                foreach (float lz in new[] { ChuteZ - ChuteWidth * 0.5f, ChuteZ + ChuteWidth * 0.5f })
                {
                    float g = Rel(t, lx, lz);
                    float y = lx >= ChuteTopX ? topY - thick : Mathf.Lerp(footY, topY, (lx - ChuteFootX) / (ChuteTopX - ChuteFootX)) - thick;
                    if (y - g < 0.1f) continue;
                    b.Box(Matrix4x4.Translate(new Vector3(lx, (g + y) * 0.5f - 0.1f, lz)), new Vector3(0.12f, y - g + 0.2f, 0.12f), MapStructures.WoodA);
                }

            // Empujon suave hacia la rampa en la parte de adelante de la plataforma (no donde se para quien dibuja).
            var kick = new GameObject("Toy_Bowling_Kicker");
            kick.transform.SetParent(t, false);
            kick.transform.localPosition = new Vector3(ChuteTopX + 0.5f, topY + 0.45f, ChuteZ);
            var kc = kick.AddComponent<BoxCollider>();
            kc.isTrigger = true;
            kc.size = new Vector3(1.0f, 0.9f, ChuteWidth);
            kick.AddComponent<RampKicker>();

            // Bolos A: en la linea recta de la rampa (la roca baja hacia -X). Bolos B: a donde la manda el muro del ejercicio 2 (PinsBApex).
            Vector3 alongA = Vector3.left;
            // Atriles: papel acostado sobre la plataforma (1, roca) y en el piso (2, muro). Los colliders recien hechos ya cuentan como piso.
            // bolos21: el ejercicio 1 pide tierra + Orbe (la pelota de piedra que rueda); la plaquita del atril muestra el sello.
            var doneA = Station(lit, BowlStation, BowlCanvasAt, BowlStandAt, "orb", 1, null);
            // bolos21b: si todavia no sabe el Orbe, al acercarse sale una pista de primeras veces (HUD en PC, cartelito en VR) con donde aprenderlo.
            if (doneA != null) doneA.gameObject.AddComponent<SpellSimulator.Learning.GlyphHintSpot>().Configure("orb", OrbHint, SpellSimulator.Learning.GlyphHintMath.DefaultRadius);
            var doneB = Station(lit, DeflectStation, DeflectCanvasAt, DeflectStandAt, "column", 2, "stone_wall");
            Pins(t, lit, PinsA, new Vector2(3.65f, ChuteZ), alongA, doneA);
            Pins(t, lit, PinsB, PinsBApex, new Vector3(PinsBAlong.x, 0f, PinsBAlong.y), doneB);

            var mesh = MapBuilder.SaveMesh(b.Build("Toy_Bowling"));
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = lit;

            CanvasDesigns.Sign(t, lit, "Sign_Bowling", t.TransformPoint(new Vector3(6.0f, 0f, 2.5f)), -t.right,
                "Bolos", "1 · Arriba: tierra + Orbe, una pelota\nde piedra que voltee los bolos.\n2 · Abajo: un muro que la desvíe\nhacia los otros bolos.");
        }

        /// <summary>Seis bolos en triangulo (1-2-3) con la punta hacia la roca que llega por <paramref name="along"/> y su <see cref="BowlingPins"/>, que prende el farolito de <paramref name="guide"/>.</summary>
        private static void Pins(Transform t, Material lit, string name, Vector2 apex, Vector3 along, TutorialPaperGuide guide)
        {
            var group = new GameObject(name).transform;
            group.SetParent(t, false);
            group.localPosition = new Vector3(apex.x, Rel(t, apex.x, apex.y), apex.y);
            group.localRotation = Quaternion.LookRotation(along);   // +Z del grupo = hacia donde va la roca
            var saved = MapBuilder.SaveMesh(PinMesh().Build("Toy_BowlingPin"));
            var bodies = new Rigidbody[6];
            int k = 0;
            for (int row = 0; row < 3; row++)
                for (int i = 0; i <= row; i++, k++)
                {
                    Vector3 local = new Vector3((i - row * 0.5f) * 0.26f, 0f, row * 0.26f);
                    Vector3 w = group.TransformPoint(local);
                    w.y = ValleyShape.Height(w.x, w.z) + 0.005f;
                    var pin = MapBuilder.Place($"{name}_{k}", group, saved, lit, w, group.rotation);
                    // Collider convexo de la misma malla (bolos14): base plana de 10 lados como el dibujo. La cápsula de antes lo paraba sobre
                    // la punta de su media esfera (radio 0,055 contra una base de 0,045) y se tambaleaba solo.
                    var hull = pin.AddComponent<MeshCollider>();
                    hull.sharedMesh = saved;
                    hull.convex = true;
                    var rb = pin.AddComponent<Rigidbody>();
                    rb.mass = 1.5f;
                    rb.centerOfMass = new Vector3(0f, 0.13f, 0f);
                    rb.interpolation = RigidbodyInterpolation.Interpolate;
                    rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                    bodies[k] = rb;
                }
            var pins = group.gameObject.AddComponent<BowlingPins>();
            var so = new UnityEditor.SerializedObject(pins);
            var arr = so.FindProperty("pins");
            arr.arraySize = bodies.Length;
            for (int i = 0; i < bodies.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = bodies[i];
            so.FindProperty("guide").objectReferenceValue = guide;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Malla de un bolo (0,38 m): cinco tramos de 10 lados, blanco con una franja roja. CERRADA (bolos14, Tamara 2026-12-08: «les falta la
        /// cara de abajo»): tapa abajo en el primer tramo, tapa arriba solo en el último y ninguna en las uniones, que quedaban adentro y
        /// torcían hacia arriba la normal suavizada del contorno de tinta en cada anillo.
        /// </summary>
        public static LowPolyMesh PinMesh()
        {
            var pin = new LowPolyMesh();
            pin.Frustum(Matrix4x4.identity, 0.045f, 0.06f, 0f, 0.12f, PinSides, PinWhite, false, true);
            pin.Frustum(Matrix4x4.identity, 0.06f, 0.05f, 0.12f, 0.2f, PinSides, PinWhite, false, false);
            pin.Frustum(Matrix4x4.identity, 0.05f, 0.028f, 0.2f, 0.26f, PinSides, PinRed, false, false);
            pin.Frustum(Matrix4x4.identity, 0.028f, 0.04f, 0.26f, 0.32f, PinSides, PinWhite, false, false);
            pin.Frustum(Matrix4x4.identity, 0.04f, 0.015f, 0.32f, 0.38f, PinSides, PinWhite, true, false);
            return pin;
        }

        /// <summary>Lados del bolo.</summary>
        public const int PinSides = 10;

        /// <summary>
        /// Atril de un ejercicio con el sistema de los de las zonas (info4, <see cref="MapTutorialStations.BuildCustom"/>): papel acostado, tabla
        /// baja, guia ocre del sigilo tierra (oculta hasta 2 fallos), hojita en el parante y farolito. El farolito lo prenden los bolos
        /// (<c>doneExternally</c>): el sello correcto no prende nada ni cuenta como fallo. Posiciones en el marco de «Toy_Bowling»
        /// (Y sobre el piso real, que puede ser la plataforma). Devuelve la guia del lienzo (null si falta PaperCanvas).
        /// </summary>
        private static TutorialPaperGuide Station(Material lit, string station, Vector3 canvasAt, Vector3 standAt, string signId, int signCount, string recipe)
        {
            var page = new TutorialChallenge
            {
                Id = station, Site = BowlingSite, Sign = "Sign_Bowling", Sigil = "earth", SignId = signId, SignCount = signCount, SignAngle = 0f,
                Recipe = recipe, Guided = false, Canvas = ChallengeCanvas.PaperFlat, CanvasAt = canvasAt, Aim = Vector3.up, StandAt = standAt,
                Goal = ChallengeGoal.EarthBody,
            };
            var guide = MapTutorialStations.BuildCustom(lit, station, new List<TutorialChallenge> { page }, true);
            if (guide == null) Debug.LogWarning($"[Juguetes] no se armo el atril {station} (¿falta PaperCanvas?): se puede usar la bandeja.");
            return guide;
        }

        private static void Collider(Transform parent, string name, Vector3 localCenter, Quaternion localRot, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localCenter;
            go.transform.localRotation = localRot;
            go.AddComponent<BoxCollider>().size = size;
        }
    }
}
