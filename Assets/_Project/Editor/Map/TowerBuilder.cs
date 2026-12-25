using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Rendering;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// La torre del modo Libre (referencias: torre de piedra con almenas + torre de Rapunzel): muro cilindrico de
    /// piedra calida con puerta al sur y ventanas enmarcadas, tres pisos (biblioteca, estudio, terraza) unidos por rampas
    /// en espiral pegadas al muro (el jugador es un Rigidbody: se pisa una rampa, se ven escalones), almenas y techo conico de teja roja
    /// con bandera. Interior: vigas, alfombras, cortinas, faroles colgantes, estantes con libros, mesas y sillas.
    /// Afuera: estandartes y faroles a los lados de la puerta. La puerta se abre y cierra con E (World.TowerDoor).
    /// Planta baja (E5): entrada con el atril del libro de los cuatro elementos, estacion de viento al sureste y estacion
    /// de agua al oeste (ver TowerProps); el fuego queda para la terraza y el exterior.
    /// Angulos: 0 = este (+X), 90 = norte (+Z), 270 = sur (puerta).
    /// </summary>
    public static class TowerBuilder
    {
        public const float OuterRadius = 6.4f;
        public const float Wall = 0.6f;
        public const float InnerRadius = OuterRadius - Wall;
        /// <summary>
        /// Torre destruible nivel 1 (fisica-romper2, Tamara 2026-12-08): la mitad de afuera del muro es la cascara <c>TowerShell</c>, que se
        /// rompe (solo lo que se ve); la de adentro (<c>TowerWall</c>) nunca. Aca esta la cara de fondo que queda a la vista en un hueco.
        /// </summary>
        public const float MidRadius = OuterRadius - Wall * 0.5f;
        /// <summary>Lo mismo en el parapeto de la terraza (entre su cara interior y la exterior).</summary>
        public const float TerraceMid = (TerraceRadius + TerraceOuter) * 0.5f;
        public const float FloorHeight = 5f;
        public const int Floors = 3;
        public const float TerraceY = FloorHeight * Floors;
        public const float ParapetHeight = JumpableRail;   // barandas23: antes 1 m (el salto, de 1 m, no lo pasaba)
        /// <summary>
        /// barandas23 (Tamara, 2026-12-09: «sin paredes invisibles en las barandas»): alto del collider de una baranda o parapeto que se
        /// puede saltar, 20 cm bajo el salto del jugador (KI-192). La madera que se ve puede ser un poco mas alta (pasamanos a 0,9-1 m):
        /// el collider llega hasta el travesaño, asi que caminando no se pasa ni se cae nada rodando, y saltando o tirando cosas, si.
        /// </summary>
        public const float JumpableRail = SpellSimulator.Player.PlayerMovement.JumpHeight - 0.2f;
        /// <summary>
        /// Silueta (rework 2026-11-17): la torre es mas ancha abajo y arriba que en el medio. El interior no cambia (cilindro de
        /// InnerRadius): abajo hay un talud de piedra hasta BaseRadius y arriba la terraza vuela sobre mensulas hasta TerraceRadius.
        /// </summary>
        public const float TerraceRadius = 7.7f, TerraceOuter = TerraceRadius + 0.5f;
        public const float BaseRadius = 8.2f, BaseTop = 1.4f;
        /// <summary>Postes del techo: sobre el muro (macizo en toda la vuelta), uno cada 36 grados.</summary>
        public const float PostRadius = 6.1f, RoofPostHeight = 3.8f;
        public const int RoofPosts = 10;
        public const int Sides = 20;
        /// <summary>Una fila de sillares: 1/8 de piso (las ventanas y la puerta se cortan por filas).</summary>
        public const float Row = FloorHeight / 8f;

        // Rampas: radio interno/externo, giro total y angulo de inicio por piso.
        public const float RampInner = 4.1f;
        /// <summary>
        /// Arte-mapa4 (Tamara: «Me encanta el piso de cristal»): la losa de la terraza tiene un agujero de este radio en el centro, que tapa el
        /// disco de cristal rompible de <c>TowerTerraceGlass</c> (si se rompe, se cae al piso 2). Deja 0,2 m de piedra bajo la baranda interior.
        /// </summary>
        public const float TerraceGlassRadius = 3.9f;
        public const float RampOuter = InnerRadius - 0.05f;
        public const float RampTurn = 180f;
        /// <summary>
        /// Todas arrancan en el mismo angulo (0 = este) y giran media vuelta por el norte hasta 180 (oeste): se sube de 0 a 180 y se
        /// baja de 180 a 0. En cada piso queda libre el disco central (r < RampInner) y el arco sur (180..360): la plaza. Rework 2026-11-17.
        /// </summary>
        public static readonly float[] RampStart = { 0f, 0f, 0f };
        /// <summary>Altura libre sobre la rampa (el jugador mide ~2.1 m; prueba manual 2026-10-07: chocaba con 2.0).</summary>
        public const float Headroom = 3f;
        public const float FloorThickness = 0.3f;

        /// <summary>Puerta: ancho, alto, giro cerrada y abierta (grados, contra el muro oeste de la entrada) y duracion del giro.</summary>
        public const float DoorWidth = 1.8f, DoorHeight = 3.1f, DoorClosedYaw = 0f, DoorOpenYaw = 90f, DoorSwing = 0.5f;

        // Escalera de caracol visual (Docs/Arte/spec_torre_entorno.md §2.2; prototipo torre_entorno.py). Lo que se pisa es RampMesh.
        public const int StairSteps = 28;                    // contrahuella 5/28 = 0,179 m; huella ~0,55 m en el medio
        private const float StairSoffit = 0.5f;              // losa: 0,5 m bajo la linea de la rampa
        private const float RailRadius = RampInner - 0.04f;  // baranda donde estaba la de piedra: el collider coincide
        private const float RailHeight = 0.9f;
        private const float StringerIn = RailRadius - 0.08f, StringerOut = RailRadius + 0.08f, StringerTop = 0.16f;
        private const float StairInner = StringerOut;        // los escalones arrancan en la cara de la zanca
        private const float NoseOut = 0.035f, NoseIn = 0.07f, NoseHeight = 0.06f;
        private const int BracketEvery = 4;                  // mensula cada 4 escalones (en k % 4 == 2)
        private const float BracketHalfWidth = 0.19f;
        /// <summary>Hiladas de la mensula, de arriba abajo: (vuelo, alto).</summary>
        private static readonly Vector2[] BracketTiers = { new Vector2(0.42f, 0.16f), new Vector2(0.30f, 0.14f), new Vector2(0.18f, 0.14f) };
        // Perfiles torneados (fraccion de alto, radio).
        private static readonly Vector2[] BalusterProfile =
        {
            new Vector2(0f, 0.042f), new Vector2(0.10f, 0.026f), new Vector2(0.32f, 0.022f), new Vector2(0.42f, 0.040f),
            new Vector2(0.54f, 0.022f), new Vector2(0.88f, 0.020f), new Vector2(1f, 0.034f),
        };
        private static readonly Vector2[] KnobProfile = { new Vector2(0f, 0.03f), new Vector2(0.35f, 0.07f), new Vector2(0.7f, 0.06f), new Vector2(1f, 0f) };

        // Interior (spec §3; bloque «item 3: interior» de torre_entorno.py).
        private const float SkirtHeight = 0.45f, SkirtDepth = 0.07f, SkirtCapHeight = 0.04f, SkirtCapDepth = 0.10f;
        private const float BoardWidth = 0.4f, BoardLength = 2.4f, BoardStagger = 0.83f;
        private const float PlateHeight = 0.22f, PlateDepth = 0.14f;
        private const float CorbelWidth = 0.22f, CorbelHeight = 0.42f, CorbelDepth = 0.5f;
        private const float SillHeight = 0.08f, SillDepth = 0.14f, SillOver = 0.14f;
        private const float LintelHeight = 0.18f;
        /// <summary>Vuelo maximo del marco interior: las cortinas arrancan a 0,045 m de la cara del muro.</summary>
        private const float FrameClear = 0.04f;

        // Piedra calida (afuera arenisca, adentro revoque crema), madera con veta y teja roja.
        private static readonly Color StoneA = new Color(0.76f, 0.7f, 0.58f);
        private static readonly Color StoneB = new Color(0.66f, 0.6f, 0.49f);
        private static readonly Color Plaster = new Color(0.93f, 0.87f, 0.74f);
        private static readonly Color InnerB = new Color(0.73f, 0.61f, 0.47f);
        private static readonly Color WoodFloor = new Color(0.6f, 0.41f, 0.25f);
        private static readonly Color WoodFloorB = new Color(0.52f, 0.34f, 0.2f);
        private static readonly Color WoodDark = new Color(0.38f, 0.23f, 0.14f);
        private static readonly Color Roof = new Color(0.66f, 0.27f, 0.2f);
        private static readonly Color RoofDark = new Color(0.5f, 0.19f, 0.15f);
        private static readonly Color Gold = new Color(0.95f, 0.78f, 0.35f);
        private static readonly Color Iron = new Color(0.2f, 0.19f, 0.2f);
        private static readonly Color Cloth = new Color(0.62f, 0.17f, 0.15f);
        private static readonly Color ClothDark = new Color(0.45f, 0.11f, 0.1f);
        private static readonly Color Ochre = new Color(0.86f, 0.62f, 0.28f);
        /// <summary>Vidrio de farol encendido: color HDR (> 1) para que el bloom lo haga brillar.</summary>
        public static readonly Color LanternGlow = new Color(2.4f, 1.6f, 0.7f);

        /// <summary>Alto de la linterna de Coco colgada (sin cadena), como el farol de hierro que reemplaza.</summary>
        public const float HangingLanternHeight = 0.52f;
        public static readonly Color WarmLight = new Color(1f, 0.72f, 0.42f);

        public static int Build(Transform map, Material material, Vector3 origin)
        {
            var root = new GameObject("Tower").transform;
            root.SetParent(map, false);
            root.position = origin;
            int tris = 0;

            var shell = new LowPolyMesh();   // fisica-romper2: la cascara rompible (mitad de afuera del muro y cara del parapeto)
            tris += Solid(root, "TowerWall", WallMesh(shell), material);
            WallSolids(root.Find("TowerWall"));
            for (int f = 0; f <= Floors; f++)
                tris += Solid(root, $"TowerFloor_{f}", FloorMesh(f), material, f < Floors ? (System.Action<Mesh>)AlignBoardGrain : null);
            for (int f = 0; f < Floors; f++) tris += SolidWithCollider(root, $"TowerRamp_{f}", StairMesh(f), RampMesh(f), material);
            tris += Solid(root, "TowerTop", TopMesh(shell), material);
            tris += Shell(root, shell, material);
            tris += BuildRoof(root, material);
            tris += Visual(root, "TowerTrim", TrimMesh(), material);
            tris += MapCloth.Flush(root, material);   // estandartes de la puerta, que flamean (los encola Banner en TrimMesh, justo antes)
            tris += Visual(root, "TowerBeams", BeamsMesh(), material);
            tris += Visual(root, "TowerRugs", RugsMesh(), material);
            tris += Door(root, material);
            tris += Interior(root, material);
            Lights(root, material);
            return tris;
        }

        private static int Solid(Transform parent, string name, LowPolyMesh b, Material material, System.Action<Mesh> finish = null)
        {
            Mesh built = b.Build(name);
            finish?.Invoke(built);
            var mesh = MapBuilder.SaveMesh(built);
            PlaceSolid(parent, name, mesh, mesh, material);
            return b.TriangleCount;
        }

        /// <summary>Como <see cref="Solid"/>, pero se ve una malla y se choca con otra. Devuelve los tris de la visual.</summary>
        private static int SolidWithCollider(Transform parent, string name, LowPolyMesh visual, LowPolyMesh collider, Material material)
        {
            var mesh = MapBuilder.SaveMesh(visual.Build(name));
            var colliderMesh = MapBuilder.SaveMesh(collider.Build(name + "_Collider"));
            PlaceSolid(parent, name, mesh, colliderMesh, material);
            return visual.TriangleCount;
        }

        /// <summary>
        /// Muro de adentro, pisos, rampas y terraza: NO se rompen (fisica-romper2, nivel 1: antes el crush los agujereaba de lado a lado).
        /// Sin <see cref="World.Breakable"/> pueden ir con batching estatico (comparten material: menos draw calls que antes).
        /// </summary>
        private static void PlaceSolid(Transform parent, string name, Mesh mesh, Mesh colliderMesh, Material material)
        {
            var go = MapBuilder.Place(name, parent, mesh, material, parent.position, Quaternion.identity);
            go.AddComponent<MeshCollider>().sharedMesh = colliderMesh;
            go.isStatic = true;
        }

        /// <summary>
        /// Cascara exterior rompible (fisica-romper2): un piedrazo o un crush le saca sillares (hueco de 0,5 a 1 m) y deja ver la cara de
        /// fondo del muro (<see cref="MidRadius"/>). Se corta solo lo que se ve (<see cref="World.Breakable.VisualOnly"/>): la colision
        /// sigue en las cajas macizas del muro, asi que un golpe no recocina ningun collider ni puede comprometer las rampas.
        /// </summary>
        private static int Shell(Transform root, LowPolyMesh b, Material material)
        {
            var mesh = MapBuilder.SaveMesh(b.Build("TowerShell"));
            var go = MapBuilder.Place("TowerShell", root, mesh, material, root.position, Quaternion.identity);
            go.AddComponent<World.Breakable>().VisualOnly = true;
            UnityEditor.GameObjectUtility.SetStaticEditorFlags(go, (UnityEditor.StaticEditorFlags)~0 & ~UnityEditor.StaticEditorFlags.BatchingStatic); // sin batching: la malla se tiene que poder leer
            return b.TriangleCount;
        }

        /// <summary>
        /// Muro macizo (planta baja en VR, 2026-12-07): el MeshCollider del muro es una cascara (un triangulo de espesor), y si algo mete la
        /// capsula hasta la mitad, el depenetrado la puede sacar del otro lado. Se suma una caja del espesor del muro por cada segmento y
        /// tramo de filas sin hueco (respeta puerta, ventanas y aspilleras): su cara interior coincide con la del muro y la de afuera es solida.
        /// Son hijas de TowerWall, que no se rompe (fisica-romper2): siguen enteras aunque la cascara tenga huecos.
        /// </summary>
        private static void WallSolids(Transform wall)
        {
            if (wall == null) return;
            int rows = Mathf.RoundToInt(TerraceY / Row);
            for (int s = 0; s < Sides; s++)
            for (int r = 0; r < rows;)
            {
                if (IsOpening(s, r)) { r++; continue; }
                int end = r;
                while (end < rows && !IsOpening(s, end)) end++;
                WallSolidBox(s, r * Row, end * Row, out Vector3 center, out Vector3 size, out Quaternion rotation);
                var go = new GameObject($"TowerWallSolid_{s}_{r}");
                go.transform.SetParent(wall, false);
                go.transform.SetLocalPositionAndRotation(center, rotation);
                go.AddComponent<BoxCollider>().size = size;
                UnityEditor.GameObjectUtility.SetStaticEditorFlags(go, (UnityEditor.StaticEditorFlags)~0 & ~UnityEditor.StaticEditorFlags.BatchingStatic);
                r = end;
            }
        }

        /// <summary>Caja de colision del muro para el segmento <paramref name="segment"/> entre las alturas y0 e y1 (local a la torre; +Z local hacia afuera).</summary>
        public static void WallSolidBox(int segment, float y0, float y1, out Vector3 center, out Vector3 size, out Quaternion rotation)
        {
            float step = 360f / Sides, half = step * 0.5f * Mathf.Deg2Rad, a = segment * step;
            float cos = Mathf.Cos(half);
            Vector3 mid = Polar((InnerRadius + OuterRadius) * 0.5f * cos, a, (y0 + y1) * 0.5f);
            center = mid;
            // Ancho = cuerda de la cara interior (+1 cm): no asoma hacia adentro en las juntas; afuera quedan cunas angostas, sin importancia.
            size = new Vector3(2f * InnerRadius * Mathf.Sin(half) + 0.01f, y1 - y0, Wall * cos);
            Vector3 outward = Polar(1f, a, 0f);
            rotation = Quaternion.LookRotation(outward, Vector3.up);
        }

        /// <summary>True si el segmento y la fila del muro son un hueco (puerta, ventana o aspillera). Publico para los tests.</summary>
        public static bool WallOpening(int segment, int row) => IsOpening(segment, row);

        private static int Visual(Transform parent, string name, LowPolyMesh b, Material material)
        {
            var mesh = MapBuilder.SaveMesh(b.Build(name));
            MapBuilder.Place(name, parent, mesh, material, parent.position, Quaternion.identity).isStatic = true;
            return b.TriangleCount;
        }

        public static Vector3 Polar(float radius, float angleDeg, float y) =>
            new Vector3(Mathf.Cos(angleDeg * Mathf.Deg2Rad) * radius, y, Mathf.Sin(angleDeg * Mathf.Deg2Rad) * radius);

        /// <summary>Yaw (grados de Unity) que deja el +X local tangente al muro en ese angulo (y el -Z local mirando al centro).</summary>
        public static float TangentYaw(float angleDeg) => 270f - angleDeg;

        /// <summary>
        /// Radio del centro de un mueble de <paramref name="depth"/> metros de fondo para que quede PEGADO a la cara interior del muro
        /// (poligono de <see cref="Sides"/> lados) en ese angulo. Con yaw = <see cref="TangentYaw"/> el fondo es el eje local Z. Para que el mueble
        /// quede paralelo al muro, el angulo tiene que ser el CENTRO de una cara (multiplo de 18 grados).
        /// </summary>
        public static float WallRadius(float angleDeg, float depth)
        {
            float step = 360f / Sides;
            // Las caras del poligono estan CENTRADAS en los multiplos de 18 grados (vertices en 9, 27...): en ellos el muro esta a la apotema.
            float delta = (Mathf.Repeat(angleDeg + step * 0.5f, step) - step * 0.5f) * Mathf.Deg2Rad;
            float apothem = InnerRadius * Mathf.Cos(step * 0.5f * Mathf.Deg2Rad);
            return apothem / Mathf.Cos(delta) - depth * 0.5f - 0.03f;
        }

        /// <summary>Altura de la superficie de la rampa del piso indicado sobre ese angulo, o NaN si la rampa no pasa por ahi.</summary>
        public static float RampY(int ramp, float angleDeg)
        {
            float d = Mathf.Repeat(angleDeg - RampStart[ramp], 360f);
            return d > RampTurn ? float.NaN : ramp * FloorHeight + FloorHeight * d / RampTurn;
        }

        /// <summary>True si ninguna rampa (superficie, baranda y espesor) cruza la franja de alturas en ese arco del anillo exterior.</summary>
        public static bool RampClear(float fromDeg, float toDeg, float yLow, float yHigh)
        {
            for (float a = fromDeg; a <= toDeg + 0.01f; a += 1f)
                for (int r = 0; r < Floors; r++)
                {
                    float y = RampY(r, a);
                    if (float.IsNaN(y)) continue;
                    if (y + 1.2f > yLow && y - 0.35f < yHigh) return false;
                }
            return true;
        }

        // ---------------------------------------------------------------- muro

        /// <summary>Ventanas por piso (segmentos del muro de 20 lados).</summary>
        /// <summary>
        /// Ventanas bajas (de 2 a 5 filas sobre el piso) en el arco oeste-sur-este, donde no pasa ninguna rampa (segmento s = angulo s*18);
        /// se evitan el 15 (puerta), el 0 y el 19 (llegada de rampas y faroles de nivel) y el 11 del piso 2 (pila de cajas).
        /// </summary>
        private static readonly int[][] WindowSegments =
        {
            new[] { 9, 11, 13, 17 },
            new[] { 10, 12, 14, 16, 18 },
            new[] { 9, 13, 16, 18 },
        };

        /// <summary>
        /// Ventanas altas y angostas (filas 5 y 6) en el arco norte, sobre la rampa de ese piso (la rampa pasa por debajo): asi la torre
        /// tiene luz y ventanas por todos lados sin que ninguna rampa las tape. Todos los pisos menos el ultimo: ahi afuera pasa el
        /// voladizo de la terraza (TowerTop) y la ventana mostraba su cara de abajo, oscura (KI-228).
        /// </summary>
        private static readonly int[] SlitSegments = { 2, 4, 6 };
        private static readonly int[] NoSegments = System.Array.Empty<int>();

        /// <summary>Segmentos con ventana alta en ese piso (ninguno en el ultimo, KI-228).</summary>
        private static int[] SlitsOf(int floor) => floor < Floors - 1 ? SlitSegments : NoSegments;

        private const int DoorSegment = 15;
        private const float WindowBottom = Row * 2f, WindowTop = Row * 5f, SlitBottom = Row * 5f, SlitTop = Row * 7f;

        /// <summary>Huecos (puerta y ventanas): segmento y filas.</summary>
        private static bool IsOpening(int segment, int row)
        {
            if (segment == DoorSegment && row < 5) return true;               // puerta (sur)
            int floor = row / 8, local = row % 8;
            if (floor >= Floors) return false;
            if (local >= 2 && local < 5 && System.Array.IndexOf(WindowSegments[floor], segment) >= 0) return true;
            return local >= 5 && local < 7 && System.Array.IndexOf(SlitsOf(floor), segment) >= 0;
        }

        /// <summary>Muro de adentro (revoque, cara de fondo, mitad interior de jambas y dinteles y talud). La mitad de afuera va a <paramref name="shell"/>.</summary>
        private static LowPolyMesh WallMesh(LowPolyMesh shell)
        {
            var b = new LowPolyMesh();
            int rows = Mathf.RoundToInt(TerraceY / Row);
            float step = 360f / Sides;
            for (int s = 0; s < Sides; s++)
            for (int r = 0; r < rows; r++)
            {
                if (IsOpening(s, r)) continue;
                // Sillares: el color varia por celda (sin desfasaje: los bordes de puerta y ventanas quedan limpios).
                float a0 = s * step - step * 0.5f, a1 = a0 + step;
                float y0 = r * Row, y1 = y0 + Row;
                Color c = LowPolyMesh.Jitter((s + r) % 3 == 0 ? StoneB : StoneA, 0.08f, s * 97 + r * 13);
                Color inner = LowPolyMesh.Jitter(Plaster, 0.015f, s * 31 + r * 57);
                // Cara exterior (en la cascara rompible) y cara interior (revoque crema parejo, sin damero).
                shell.Quad(Polar(OuterRadius, a0, y0), Polar(OuterRadius, a0, y1), Polar(OuterRadius, a1, y1), Polar(OuterRadius, a1, y0), c);
                b.SetDetail(DetailClassifier.Plaster);
                b.Quad(Polar(InnerRadius, a1, y0), Polar(InnerRadius, a1, y1), Polar(InnerRadius, a0, y1), Polar(InnerRadius, a0, y0), inner);
                b.ClearDetail();
                // Cara de fondo (fisica-romper2): piedra oscura a mitad del espesor, a la vista solo cuando la cascara pierde sillares.
                b.Quad(Polar(MidRadius, a0, y0), Polar(MidRadius, a0, y1), Polar(MidRadius, a1, y1), Polar(MidRadius, a1, y0), LowPolyMesh.Jitter(StoneB * 0.72f, 0.06f, s * 41 + r * 3));
                // Jambas, dintel y alfeizar alrededor de los huecos: la mitad de adentro aca, la de afuera en la cascara.
                if (IsOpening(Wrap(s - 1), r))
                {
                    b.Quad(Polar(InnerRadius, a0, y0), Polar(InnerRadius, a0, y1), Polar(MidRadius, a0, y1), Polar(MidRadius, a0, y0), StoneB);
                    shell.Quad(Polar(MidRadius, a0, y0), Polar(MidRadius, a0, y1), Polar(OuterRadius, a0, y1), Polar(OuterRadius, a0, y0), StoneB);
                }
                if (IsOpening(Wrap(s + 1), r))
                {
                    shell.Quad(Polar(OuterRadius, a1, y0), Polar(OuterRadius, a1, y1), Polar(MidRadius, a1, y1), Polar(MidRadius, a1, y0), StoneB);
                    b.Quad(Polar(MidRadius, a1, y0), Polar(MidRadius, a1, y1), Polar(InnerRadius, a1, y1), Polar(InnerRadius, a1, y0), StoneB);
                }
                if (r > 0 && IsOpening(s, r - 1))
                {
                    shell.Quad(Polar(OuterRadius, a0, y0), Polar(OuterRadius, a1, y0), Polar(MidRadius, a1, y0), Polar(MidRadius, a0, y0), StoneB);
                    b.Quad(Polar(MidRadius, a0, y0), Polar(MidRadius, a1, y0), Polar(InnerRadius, a1, y0), Polar(InnerRadius, a0, y0), StoneB);
                }
                if (r + 1 < rows && IsOpening(s, r + 1))
                {
                    b.Quad(Polar(InnerRadius, a0, y1), Polar(InnerRadius, a1, y1), Polar(MidRadius, a1, y1), Polar(MidRadius, a0, y1), StoneB);
                    shell.Quad(Polar(MidRadius, a0, y1), Polar(MidRadius, a1, y1), Polar(OuterRadius, a1, y1), Polar(OuterRadius, a0, y1), StoneB);
                }
            }
            // Talud: la base se abre hasta BaseRadius y sube hasta justo debajo de las ventanas de la planta baja. En la puerta
            // se corta y deja un zaguan entre dos mejillas de piedra (sin escalon: la entrada sigue a nivel del piso).
            for (int s = 0; s < Sides; s++)
            {
                if (s == DoorSegment) continue;
                float a0 = s * step - step * 0.5f, a1 = a0 + step;
                Color plinth = LowPolyMesh.Jitter(StoneB * 0.9f, 0.06f, s * 7);
                Color ledge = LowPolyMesh.Jitter(StoneA, 0.05f, s * 11);
                const float lip = OuterRadius + 0.3f;
                b.Quad(Polar(BaseRadius, a0, -1.5f), Polar(lip, a0, BaseTop - 0.25f), Polar(lip, a1, BaseTop - 0.25f), Polar(BaseRadius, a1, -1.5f), plinth);
                b.Quad(Polar(lip, a0, BaseTop - 0.25f), Polar(lip, a0, BaseTop), Polar(lip, a1, BaseTop), Polar(lip, a1, BaseTop - 0.25f), ledge);
                b.Quad(Polar(lip, a0, BaseTop), Polar(OuterRadius, a0, BaseTop), Polar(OuterRadius, a1, BaseTop), Polar(lip, a1, BaseTop), ledge);
                // Mejillas del zaguan: cierran el talud a los lados de la puerta (dos caras: se ven desde el paso).
                foreach (float edge in new[] { a0, a1 })
                {
                    bool door = Wrap(s + (edge == a0 ? -1 : 1)) == DoorSegment;
                    if (!door) continue;
                    Vector3 c0 = Polar(OuterRadius, edge, -1.5f), c1 = Polar(OuterRadius, edge, BaseTop), c2 = Polar(lip, edge, BaseTop),
                        c3 = Polar(lip, edge, BaseTop - 0.25f), c4 = Polar(BaseRadius, edge, -1.5f);
                    b.Tri(c0, c1, c2, StoneB); b.Tri(c0, c2, c3, StoneB); b.Tri(c0, c3, c4, StoneB);
                    b.Tri(c2, c1, c0, StoneB); b.Tri(c3, c2, c0, StoneB); b.Tri(c4, c3, c0, StoneB);
                }
            }
            return b;
        }

        private static int Wrap(int s) => (s % Sides + Sides) % Sides;

        // ---------------------------------------------------------------- pisos y rampas

        /// <summary>El piso f tiene un hueco donde llega la rampa de abajo y no hay altura para pasar.</summary>
        private static bool FloorHole(int floor, float angle)
        {
            if (floor == 0) return false;
            float start = RampStart[floor - 1];
            float d = Mathf.Repeat(angle - start, 360f);
            float holeFrom = RampTurn * (1f - (Headroom + FloorThickness) / FloorHeight);
            return d >= holeFrom && d <= RampTurn;
        }

        private static LowPolyMesh FloorMesh(int floor)
        {
            var b = new LowPolyMesh();
            float y = floor * FloorHeight + (floor == 0 ? 0.05f : 0f);
            const float thickness = FloorThickness;
            const int sectors = 36;
            bool isTerrace = floor == Floors;
            if (!isTerrace) b.SetDetail(DetailClassifier.Planks);
            for (int i = 0; i < sectors; i++)
            {
                float a0 = i * 360f / sectors, a1 = (i + 1) * 360f / sectors;
                // Pisos de tablas en tres tonos; la terraza sigue siendo de piedra.
                Color topColor = isTerrace ? LowPolyMesh.Jitter(StoneA, 0.08f, i * 7) : WoodFloor;
                bool hole = FloorHole(floor, (a0 + a1) * 0.5f);
                // Centro: siempre (en la terraza, un anillo alrededor del agujero del cristal). Anillo externo: salvo el hueco de la rampa.
                if (isTerrace)
                {
                    const float g = TerraceGlassRadius;
                    b.Quad(Polar(g, a0, y), Polar(g, a1, y), Polar(RampInner, a1, y), Polar(RampInner, a0, y), topColor);
                    b.Quad(Polar(g, a1, y - thickness), Polar(g, a0, y - thickness), Polar(RampInner, a0, y - thickness), Polar(RampInner, a1, y - thickness), WoodDark);
                    b.Quad(Polar(g, a1, y - thickness), Polar(g, a1, y), Polar(g, a0, y), Polar(g, a0, y - thickness), StoneB);
                }
                else Boards(b, a0, a1, hole, y);
                if (floor > 0 && !isTerrace) b.Tri(new Vector3(0f, y - thickness, 0f), Polar(RampInner, a0, y - thickness), Polar(RampInner, a1, y - thickness), WoodDark);
                if (hole)
                {
                    // Borde del hueco.
                    b.Quad(Polar(RampInner, a0, y - thickness), Polar(RampInner, a0, y), Polar(RampInner, a1, y), Polar(RampInner, a1, y - thickness), WoodDark);
                    continue;
                }
                if (isTerrace) b.Quad(Polar(RampInner, a0, y), Polar(RampInner, a1, y), Polar(InnerRadius + 0.05f, a1, y), Polar(InnerRadius + 0.05f, a0, y), topColor * 0.96f);
                if (floor > 0) b.Quad(Polar(RampInner, a1, y - thickness), Polar(RampInner, a0, y - thickness), Polar(InnerRadius + 0.05f, a0, y - thickness), Polar(InnerRadius + 0.05f, a1, y - thickness), WoodDark);
            }
            if (!isTerrace) b.ClearDetail();
            return b;
        }

        /// <summary>
        /// Cara de arriba de un gajo del piso cortada en tablas de <see cref="BoardWidth"/> (juntas en x) y largos de
        /// <see cref="BoardLength"/> trabados (juntas en z corridas por tabla).
        /// </summary>
        private static void Boards(LowPolyMesh b, float a0, float a1, bool hole, float y)
        {
            Vector2 At(float radius, float angle)
            {
                Vector3 p = Polar(radius, angle, 0f);
                return new Vector2(p.x, p.z);
            }
            // Poligono convexo en (x, z), en sentido horario visto desde arriba (la cara mira hacia arriba).
            var sector = new List<Vector2> { Vector2.zero, At(RampInner, a1) };
            if (!hole)
            {
                sector.Add(At(InnerRadius + 0.05f, a1));
                sector.Add(At(InnerRadius + 0.05f, a0));
            }
            sector.Add(At(RampInner, a0));

            Range(sector, 0, out float minX, out float maxX);
            for (int kx = Mathf.FloorToInt(minX / BoardWidth); kx < Mathf.CeilToInt(maxX / BoardWidth); kx++)
            {
                List<Vector2> strip = Clip(Clip(sector, 0, kx * BoardWidth, true), 0, (kx + 1) * BoardWidth, false);
                if (strip.Count < 3) continue;
                float offset = Mathf.Repeat(kx * BoardStagger, BoardLength);
                Range(strip, 1, out float minZ, out float maxZ);
                for (int kz = Mathf.FloorToInt((minZ - offset) / BoardLength); kz < Mathf.CeilToInt((maxZ - offset) / BoardLength); kz++)
                {
                    List<Vector2> piece = Clip(Clip(strip, 1, offset + kz * BoardLength, true), 1, offset + (kz + 1) * BoardLength, false);
                    int tone = ((kx * 7 + kz * 3) % 3 + 3) % 3;
                    Color color = WoodFloor * (tone == 0 ? 1f : tone == 1 ? 0.92f : 1.07f);
                    for (int i = 1; i + 1 < piece.Count; i++)
                    {
                        Vector3 p0 = new Vector3(piece[0].x, y, piece[0].y);
                        Vector3 p1 = new Vector3(piece[i].x, y, piece[i].y);
                        Vector3 p2 = new Vector3(piece[i + 1].x, y, piece[i + 1].y);
                        if (Vector3.Cross(p1 - p0, p2 - p0).sqrMagnitude < 1e-10f) continue;   // astillas del recorte
                        b.Tri(p0, p1, p2, color);
                    }
                }
            }
        }

        private static void Range(List<Vector2> poly, int axis, out float min, out float max)
        {
            min = float.MaxValue;
            max = float.MinValue;
            foreach (Vector2 p in poly)
            {
                min = Mathf.Min(min, p[axis]);
                max = Mathf.Max(max, p[axis]);
            }
        }

        /// <summary>Sutherland-Hodgman de un poligono 2D contra la recta coordenada[axis] = value.</summary>
        private static List<Vector2> Clip(List<Vector2> poly, int axis, float value, bool keepGreater)
        {
            var result = new List<Vector2>(poly.Count + 2);
            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 p = poly[i], q = poly[(i + 1) % poly.Count];
                bool pIn = (p[axis] >= value) == keepGreater, qIn = (q[axis] >= value) == keepGreater;
                if (pIn) result.Add(p);
                if (pIn != qIn) result.Add(Vector2.Lerp(p, q, (value - p[axis]) / (q[axis] - p[axis])));
            }
            return result;
        }

        /// <summary>La veta de la textura de tablones sigue a las tablas (eje Z) en las caras de arriba (UV2 de DetailGrain).</summary>
        private static void AlignBoardGrain(Mesh mesh)
        {
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var uv = new List<Vector4>();
            mesh.GetUVs(2, uv);
            for (int i = 0; i < vertices.Length; i++)
                if (normals[i].y > 0.5f) uv[i] = new Vector4(vertices[i].x, vertices[i].z, 1f, 0f);
            mesh.SetUVs(2, uv);
        }

        private static LowPolyMesh RampMesh(int floor)
        {
            var b = new LowPolyMesh();
            float start = RampStart[floor];
            float baseY = floor * FloorHeight;
            const int steps = 54;
            const float thickness = 0.5f, rail = JumpableRail;   // barandas23: collider de la baranda de la rampa (antes 0,9; la que se ve sigue a 0,9)
            for (int i = 0; i < steps; i++)
            {
                float t0 = i / (float)steps, t1 = (i + 1) / (float)steps;
                float a0 = start + RampTurn * t0, a1 = start + RampTurn * t1;
                float y0 = baseY + FloorHeight * t0 + 0.02f, y1 = baseY + FloorHeight * t1 + 0.02f;
                Color c = LowPolyMesh.Jitter((i & 1) == 0 ? StoneA : StoneB, 0.05f, i + floor * 61);
                // Superficie y parte de abajo de la rampa en piedra irregular (Cobble); la baranda vuelve a clasificacion normal.
                b.SetDetail(DetailClassifier.Cobble);
                b.Quad(Polar(RampInner, a0, y0), Polar(RampInner, a1, y1), Polar(RampOuter, a1, y1), Polar(RampOuter, a0, y0), c);
                b.Quad(Polar(RampOuter, a0, y0 - thickness), Polar(RampOuter, a1, y1 - thickness), Polar(RampInner, a1, y1 - thickness), Polar(RampInner, a0, y0 - thickness), StoneB * 0.9f);
                b.ClearDetail();
                if (t0 < 0.97f)
                {
                    b.Quad(Polar(RampInner, a0, y0 - thickness), Polar(RampInner, a0, y0 + rail), Polar(RampInner, a1, y1 + rail), Polar(RampInner, a1, y1 - thickness), StoneB * 0.92f);
                    b.Quad(Polar(RampInner - 0.08f, a1, y1 - thickness), Polar(RampInner - 0.08f, a1, y1 + rail), Polar(RampInner - 0.08f, a0, y0 + rail), Polar(RampInner - 0.08f, a0, y0 - thickness), StoneB * 0.85f);
                    // Pasamanos claro arriba de la baranda.
                    b.Quad(Polar(RampInner - 0.1f, a0, y0 + rail), Polar(RampInner - 0.1f, a1, y1 + rail), Polar(RampInner + 0.02f, a1, y1 + rail), Polar(RampInner + 0.02f, a0, y0 + rail), WoodFloor);
                }
            }
            return b;
        }

        // ---------------------------------------------------------------- escalera visual

        /// <summary>
        /// Escalera de caracol que se ve sobre la rampa del piso (spec §2.2): escalones de piedra con nariz de madera, losa,
        /// zanca, mensulas, balaustres, pilares y pasamanos. Todas las caras son de un solo lado.
        /// </summary>
        private static LowPolyMesh StairMesh(int floor)
        {
            var b = new LowPolyMesh();
            float start = RampStart[floor];
            float baseY = floor * FloorHeight;
            float stepDeg = RampTurn / StairSteps;
            float arrival = baseY + FloorHeight;
            float midRadius = (StairInner + RampOuter) * 0.5f;
            Color under = StoneB * 0.85f, side = StoneB * 0.92f;

            // Los angulos de aca son relativos al arranque de la rampa.
            Vector3 P(float radius, float a, float y) => Polar(radius, start + a, y);
            Vector3 Out(float a) => Polar(1f, start + a, 0f);              // radial, hacia el muro
            Vector3 Ahead(float a) => Polar(1f, start + a + 90f, 0f);      // tangente, hacia donde se sube
            float Line(float a) => baseY + FloorHeight * a / RampTurn + 0.02f;
            // En el arranque de los pisos altos la losa se pega al cielorraso de abajo (no cuelga).
            float Soffit(float a) => floor > 0 ? Mathf.Max(Line(a) - StairSoffit, baseY - FloorThickness) : Line(a) - StairSoffit;
            float Tread(int k) => baseY + FloorHeight * (k + 0.5f) / StairSteps + 0.02f;

            for (int k = 0; k < StairSteps; k++)
            {
                float a0 = k * stepDeg, a1 = a0 + stepDeg, am = a0 + stepDeg * 0.5f;
                float y = Tread(k);
                float low = k > 0 ? Tread(k - 1) : Soffit(a0);
                Color c = LowPolyMesh.Jitter((k & 1) == 0 ? StoneA : StoneB, 0.05f, k + floor * 61);
                b.SetDetail(DetailClassifier.Stone);
                Facing(b, P(StairInner, a0, y), P(StairInner, a1, y), P(RampOuter, a1, y), P(RampOuter, a0, y), Vector3.up, c);
                Facing(b, P(StairInner, a0, low), P(RampOuter, a0, low), P(RampOuter, a0, y), P(StairInner, a0, y), -Ahead(a0), c);
                Facing(b, P(StringerIn, a0, Soffit(a0)), P(RampOuter, a0, Soffit(a0)), P(RampOuter, a1, Soffit(a1)), P(StringerIn, a1, Soffit(a1)), Vector3.down, under);
                // Nariz de madera (sin la cara contra el muro).
                b.ClearDetail();
                ArcBox(b, StairInner, RampOuter - 0.02f, start + a0 - NoseOut / midRadius * Mathf.Rad2Deg, start + a0 + NoseIn / midRadius * Mathf.Rad2Deg,
                    y - NoseHeight + 0.012f, y + 0.012f, WoodFloor);
                if (k % BracketEvery != BracketEvery / 2) continue;
                // Mensula de piedra contra el muro: hiladas apiladas hacia abajo.
                b.SetDetail(DetailClassifier.Stone);
                float half = BracketHalfWidth / RampOuter * Mathf.Rad2Deg;
                float top = Soffit(am) + 0.04f;
                foreach (Vector2 tier in BracketTiers)
                {
                    ArcBox(b, RampOuter - tier.x, RampOuter + 0.04f, start + am - half, start + am + half, top - tier.y, top, StoneA);
                    top -= tier.y;
                    half *= 0.82f;
                }
                b.ClearDetail();
            }

            // Zanca (de a medio escalon): tapa el serrucho y lleva los balaustres; no asoma por el hueco del piso de arriba.
            b.SetDetail(DetailClassifier.Stone);
            for (int i = 0; i < StairSteps * 2; i++)
            {
                float a0 = i * stepDeg * 0.5f, a1 = (i + 1) * stepDeg * 0.5f, am = (a0 + a1) * 0.5f;
                float t0 = Mathf.Min(Line(a0) + StringerTop, arrival), t1 = Mathf.Min(Line(a1) + StringerTop, arrival);
                float tread = Tread(i / 2) - 0.02f;
                Facing(b, P(StringerIn, a0, t0), P(StringerIn, a1, t1), P(StringerOut, a1, t1), P(StringerOut, a0, t0), Vector3.up, side);
                Facing(b, P(StringerIn, a0, Soffit(a0)), P(StringerIn, a1, Soffit(a1)), P(StringerIn, a1, t1), P(StringerIn, a0, t0), -Out(am), under);
                Facing(b, P(StringerOut, a0, tread), P(StringerOut, a0, t0), P(StringerOut, a1, t1), P(StringerOut, a1, tread), Out(am), side);
            }
            float footTop = Line(0f) + StringerTop;
            Facing(b, P(StringerIn, 0f, Soffit(0f)), P(StringerIn, 0f, footTop), P(StringerOut, 0f, footTop), P(StringerOut, 0f, Soffit(0f)), -Ahead(0f), under);
            // Cierre de la llegada: sin esto desde abajo se ve el cielo entre el final de la escalera y el canto del piso.
            Facing(b, P(StringerIn, RampTurn, Soffit(RampTurn)), P(RampOuter, RampTurn, Soffit(RampTurn)), P(RampOuter, RampTurn, arrival), P(StringerIn, RampTurn, arrival),
                Ahead(RampTurn), under);
            float lastAngle = (StairSteps - 1) * stepDeg, lastY = Tread(StairSteps - 1);
            Facing(b, P(StairInner, lastAngle, lastY), P(StairInner, RampTurn, lastY), P(StairInner, RampTurn, arrival), P(StairInner, lastAngle, arrival),
                -Out((lastAngle + RampTurn) * 0.5f), side);
            b.ClearDetail();

            // Balaustres torneados, uno por escalon.
            float railEnd = RampTurn * 0.97f;
            for (int k = 1; k < StairSteps - 1; k++)
            {
                float a = (k + 0.5f) * stepDeg;
                if (a > railEnd - 2f) break;
                Turned(b, P(RailRadius, a, 0f), Line(a) + StringerTop, Line(a) + RailHeight - 0.06f, BalusterProfile, WoodFloorB);
            }
            // Pilares con sombrerete y perilla en el arranque y la llegada.
            for (int end = 0; end < 2; end++)
            {
                float a = end == 0 ? stepDeg * 0.5f : railEnd - stepDeg * 0.3f;
                float y0 = end == 0 ? baseY + (floor == 0 ? 0.05f : 0f) : Tread(StairSteps - 1);
                float y1 = Line(a) + RailHeight + 0.18f;
                var at = Matrix4x4.TRS(P(RailRadius, a, 0f), Quaternion.Euler(0f, 45f, 0f), Vector3.one);
                b.Frustum(at, 0.09f, 0.09f, y0, y1, 4, WoodDark, false);
                b.Frustum(at, 0.12f, 0.12f, y1, y1 + 0.06f, 4, WoodDark, true, true);
                Turned(b, P(RailRadius, a, 0f), y1 + 0.06f, y1 + 0.24f, KnobProfile, WoodDark);
            }
            // Pasamanos (con tapas en las puntas, que asoman de los pilares).
            int segments = (int)(railEnd / (stepDeg * 0.5f));
            const float r0 = RailRadius - 0.065f, r1 = RailRadius + 0.065f, below = 0.07f, above = 0.03f;
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * railEnd / segments, a1 = (i + 1) * railEnd / segments, am = (a0 + a1) * 0.5f;
                float y0 = Line(a0) + RailHeight, y1 = Line(a1) + RailHeight;
                Facing(b, P(r0, a0, y0 + above), P(r0, a1, y1 + above), P(r1, a1, y1 + above), P(r1, a0, y0 + above), Vector3.up, WoodFloor);
                Facing(b, P(r0, a0, y0 - below), P(r1, a0, y0 - below), P(r1, a1, y1 - below), P(r0, a1, y1 - below), Vector3.down, WoodFloor);
                Facing(b, P(r0, a0, y0 - below), P(r0, a1, y1 - below), P(r0, a1, y1 + above), P(r0, a0, y0 + above), -Out(am), WoodFloor);
                Facing(b, P(r1, a0, y0 - below), P(r1, a0, y0 + above), P(r1, a1, y1 + above), P(r1, a1, y1 - below), Out(am), WoodFloor);
            }
            foreach (float a in new[] { 0f, railEnd })
            {
                float y = Line(a) + RailHeight;
                Facing(b, P(r0, a, y - below), P(r1, a, y - below), P(r1, a, y + above), P(r0, a, y + above), a > 0f ? Ahead(a) : -Ahead(a), WoodFloor);
            }
            return b;
        }

        /// <summary>Cuadrilatero de un solo lado que mira hacia outward (se invierte el orden si hace falta).</summary>
        private static void Facing(LowPolyMesh b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 outward, Color color)
        {
            if (Vector3.Dot(Vector3.Cross(p2 - p0, p3 - p1), outward) >= 0f) b.Quad(p0, p1, p2, p3, color);
            else b.Quad(p0, p3, p2, p1, color);
        }

        /// <summary>Caja curva (sector de anillo) sin la cara exterior, que queda contra el muro.</summary>
        private static void ArcBox(LowPolyMesh b, float rIn, float rOut, float a0, float a1, float y0, float y1, Color color)
        {
            Vector3 radial = Polar(1f, (a0 + a1) * 0.5f, 0f);
            Facing(b, Polar(rIn, a0, y1), Polar(rIn, a1, y1), Polar(rOut, a1, y1), Polar(rOut, a0, y1), Vector3.up, color);
            Facing(b, Polar(rIn, a0, y0), Polar(rOut, a0, y0), Polar(rOut, a1, y0), Polar(rIn, a1, y0), Vector3.down, color);
            Facing(b, Polar(rIn, a0, y0), Polar(rIn, a0, y1), Polar(rOut, a0, y1), Polar(rOut, a0, y0), -Polar(1f, a0 + 90f, 0f), color);
            Facing(b, Polar(rIn, a1, y0), Polar(rOut, a1, y0), Polar(rOut, a1, y1), Polar(rIn, a1, y1), Polar(1f, a1 + 90f, 0f), color);
            Facing(b, Polar(rIn, a0, y0), Polar(rIn, a1, y0), Polar(rIn, a1, y1), Polar(rIn, a0, y1), -radial, color);
        }

        /// <summary>Pieza torneada de 6 lados sin tapas: anillos del perfil entre y0 e y1 sobre el eje que pasa por center.</summary>
        private static void Turned(LowPolyMesh b, Vector3 center, float y0, float y1, Vector2[] profile, Color color)
        {
            var at = Matrix4x4.TRS(center, Quaternion.Euler(0f, 30f, 0f), Vector3.one);
            float height = y1 - y0;
            for (int i = 0; i + 1 < profile.Length; i++)
                b.Frustum(at, profile[i].y, profile[i + 1].y, y0 + profile[i].x * height, y0 + profile[i + 1].x * height, 6, color, false);
        }

        // ---------------------------------------------------------------- terraza y techo

        /// <summary>Terraza, mensulas, parapeto y postes. La cara de afuera del parapeto (almenas) va a la cascara rompible <paramref name="shell"/>.</summary>
        private static LowPolyMesh TopMesh(LowPolyMesh shell)
        {
            var b = new LowPolyMesh();
            float step = 360f / Sides;
            float y0 = TerraceY, y1 = TerraceY + ParapetHeight;
            for (int s = 0; s < Sides; s++)
            {
                float a0 = s * step - step * 0.5f, a1 = a0 + step;
                Color c = LowPolyMesh.Jitter(StoneA, 0.08f, s * 17);
                Color slab = LowPolyMesh.Jitter(StoneA, 0.06f, s * 29 + 5);
                // Balcon: el piso de la terraza sigue por encima del muro y vuela hasta TerraceRadius (toda la vuelta).
                b.Quad(Polar(InnerRadius, a0, y0), Polar(InnerRadius, a1, y0), Polar(TerraceOuter, a1, y0), Polar(TerraceOuter, a0, y0), slab);
                // Mensula: cornisa en voladizo desde el muro hasta el borde del balcon, con un escalon de piedra oscura.
                b.Quad(Polar(OuterRadius, a0, y0 - 2.2f), Polar(TerraceOuter - 0.5f, a0, y0 - 0.6f), Polar(TerraceOuter - 0.5f, a1, y0 - 0.6f), Polar(OuterRadius, a1, y0 - 2.2f), StoneB);
                b.Quad(Polar(TerraceOuter - 0.5f, a0, y0 - 0.6f), Polar(TerraceOuter, a0, y0 - 0.35f), Polar(TerraceOuter, a1, y0 - 0.35f), Polar(TerraceOuter - 0.5f, a1, y0 - 0.6f), StoneB * 0.85f);
                // Parapeto con almenas: un segmento si, uno no, mas alto.
                float top = (s & 1) == 0 ? y1 + 0.9f : y1;
                shell.Quad(Polar(TerraceOuter, a0, y0 - 0.35f), Polar(TerraceOuter, a0, top), Polar(TerraceOuter, a1, top), Polar(TerraceOuter, a1, y0 - 0.35f), c);
                // Fondo del parapeto (fisica-romper2): se ve si una almena pierde piedras; cierra la terraza (tambien en la colision).
                b.Quad(Polar(TerraceMid, a0, y0), Polar(TerraceMid, a0, top), Polar(TerraceMid, a1, top), Polar(TerraceMid, a1, y0), LowPolyMesh.Jitter(StoneB * 0.72f, 0.06f, s * 23));
                b.Quad(Polar(TerraceRadius, a1, y0), Polar(TerraceRadius, a1, top), Polar(TerraceRadius, a0, top), Polar(TerraceRadius, a0, y0), InnerB);
                b.Quad(Polar(TerraceRadius, a0, top), Polar(TerraceRadius, a1, top), Polar(TerraceOuter, a1, top), Polar(TerraceOuter, a0, top), StoneA);
                if ((s & 1) == 0)
                {
                    b.Quad(Polar(TerraceRadius, a0, y1), Polar(TerraceRadius, a0, top), Polar(TerraceOuter, a0, top), Polar(TerraceOuter, a0, y1), StoneB);
                    b.Quad(Polar(TerraceOuter, a1, y1), Polar(TerraceOuter, a1, top), Polar(TerraceRadius, a1, top), Polar(TerraceRadius, a1, y1), StoneB);
                }
            }
            // Postes que sostienen el techo: sobre el muro (macizo en toda la vuelta), asi el centro de la terraza queda libre.
            for (int p = 0; p < RoofPosts; p++)
                b.Frustum(Matrix4x4.Translate(Polar(PostRadius, p * 360f / RoofPosts, TerraceY)), 0.16f, 0.16f, 0f, RoofPostHeight, 6, WoodDark);
            return b;
        }

        /// <summary>Lados de los conos del techo (24: se ve redondo con las tejas).</summary>
        private const int RoofSides = 24;
        /// <summary>Veces que la textura de tejas da la vuelta al techo.</summary>
        public const float RoofTileRepeats = 10f;
        /// <summary>Metros de altura que cubre la textura de tejas una vez.</summary>
        public const float RoofTileHeight = 1.8f;
        public const string RoofMaterialPath = "Assets/_Project/Materials/StylizedRoof.mat";

        private static int BuildRoof(Transform root, Material fallback)
        {
            var roofMat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(RoofMaterialPath);
            Mesh mesh = BuildRoofMesh(out int tris);
            var roof = MapBuilder.Place("TowerRoof", root, mesh, roofMat != null ? roofMat : fallback, root.position, Quaternion.identity);
            // fisica-romper2: el techo pierde tejas con un piedrazo o un crush (solo lo que se ve: su collider de KI-194 queda entero).
            // Sin batching estatico (la malla se tiene que poder leer); tiene su propio material, asi que no suma draw calls.
            roof.AddComponent<World.Breakable>().VisualOnly = true;
            UnityEditor.GameObjectUtility.SetStaticEditorFlags(roof, (UnityEditor.StaticEditorFlags)~0 & ~UnityEditor.StaticEditorFlags.BatchingStatic);
            // KI-194: el techo no tenia colision (hechizos, objetos lanzados y el jugador lo atravesaban).
            roof.AddComponent<MeshCollider>().sharedMesh = mesh;
            return tris;
        }

        /// <summary>Malla del techo con UVs de tejas (guardada en Art/Generated/TowerRoof).</summary>
        public static Mesh BuildRoofMesh(out int tris)
        {
            LowPolyMesh b = RoofMesh();
            tris = b.TriangleCount;
            Mesh built = b.Build("TowerRoof");
            RoofSurface(built);
            return MapBuilder.SaveMesh(built);
        }

        /// <summary>
        /// Tejas del techo: UV cilindrica (u da la vuelta alrededor del eje, v sube con la altura) solo en las caras de teja
        /// (color Roof/RoofDark mirando hacia afuera); UV0.z = 1 marca teja y 0 lo demas (aro y aguja dorados, bandera,
        /// cara de abajo del alero), que conserva su color. Las caras de teja llevan normales suaves (redondo, sin facetas).
        /// </summary>
        private static void RoofSurface(Mesh mesh)
        {
            var v = mesh.vertices;
            var c = mesh.colors;
            var tris = mesh.triangles;
            var n = mesh.normals;
            var uv = new Vector4[v.Length];
            var tile = new bool[v.Length];
            var sum = new System.Collections.Generic.Dictionary<Vector3Int, Vector3>();
            Vector3Int Key(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 100f), Mathf.RoundToInt(p.y * 100f), Mathf.RoundToInt(p.z * 100f));
            for (int i = 0; i < tris.Length; i += 3)
            {
                int a = tris[i], bb = tris[i + 1], cc = tris[i + 2];
                Vector3 face = Vector3.Cross(v[bb] - v[a], v[cc] - v[a]);
                bool isTile = (SameRgb(c[a], Roof) || SameRgb(c[a], RoofDark)) && face.normalized.y > -0.3f;
                if (!isTile) continue;
                float u0 = Angle(v[a]), u1 = Angle(v[bb]), u2 = Angle(v[cc]);
                // La costura (donde el angulo vuelve a 0): el triangulo que la cruza se arma del mismo lado.
                float max = Mathf.Max(u0, Mathf.Max(u1, u2));
                if (max - Mathf.Min(u0, Mathf.Min(u1, u2)) > 0.5f)
                {
                    if (u0 < 0.5f) u0 += 1f;
                    if (u1 < 0.5f) u1 += 1f;
                    if (u2 < 0.5f) u2 += 1f;
                }
                // En la punta (radio 0) el angulo no existe: se usa el del centro del triangulo.
                float center = Angle((v[a] + v[bb] + v[cc]) / 3f);
                if (Flat(v[a]) < 0.01f) u0 = Near(center, u1, u2);
                if (Flat(v[bb]) < 0.01f) u1 = Near(center, u0, u2);
                if (Flat(v[cc]) < 0.01f) u2 = Near(center, u0, u1);
                uv[a] = new Vector4(u0 * RoofTileRepeats, v[a].y / RoofTileHeight, 1f, 0f);
                uv[bb] = new Vector4(u1 * RoofTileRepeats, v[bb].y / RoofTileHeight, 1f, 0f);
                uv[cc] = new Vector4(u2 * RoofTileRepeats, v[cc].y / RoofTileHeight, 1f, 0f);
                tile[a] = tile[bb] = tile[cc] = true;
                for (int k = 0; k < 3; k++)
                {
                    var key = Key(v[tris[i + k]]);
                    sum.TryGetValue(key, out Vector3 acc);
                    sum[key] = acc + face;
                }
            }
            for (int i = 0; i < v.Length; i++)
                if (tile[i] && sum.TryGetValue(Key(v[i]), out Vector3 s)) n[i] = s.normalized;
            mesh.SetUVs(0, new System.Collections.Generic.List<Vector4>(uv));
            mesh.normals = n;
        }

        private static float Angle(Vector3 p) => Mathf.Repeat(Mathf.Atan2(p.z, p.x) / (2f * Mathf.PI), 1f);
        private static float Flat(Vector3 p) => new Vector2(p.x, p.z).magnitude;
        /// <summary>Mismo color sin mirar el alfa (DetailClassifier guarda ahi el id de textura de detalle).</summary>
        private static bool SameRgb(Color a, Color b) => Mathf.Abs(a.r - b.r) < 0.01f && Mathf.Abs(a.g - b.g) < 0.01f && Mathf.Abs(a.b - b.b) < 0.01f;
        /// <summary>El angulo del centro, llevado al mismo lado de la costura que los otros dos vertices.</summary>
        private static float Near(float center, float x, float y)
        {
            float mid = (x + y) * 0.5f;
            while (center - mid > 0.5f) center -= 1f;
            while (mid - center > 0.5f) center += 1f;
            return center;
        }

        private static LowPolyMesh RoofMesh()
        {
            var b = new LowPolyMesh();
            float y = TerraceY + RoofPostHeight;
            // Radios escalados con PostRadius (rework 2026-11-17: la torre paso de 5,5 a 6,8 m de radio exterior).
            const float k = PostRadius / 5.2f;
            b.Frustum(Matrix4x4.identity, 5.0f * k, 5.5f * k, y - 0.4f, y, 12, Gold, true, true);     // aro dorado sobre los postes
            b.Frustum(Matrix4x4.identity, TerraceOuter + 0.6f, 4.6f * k, y, y + 2.2f, RoofSides, RoofDark, false, true);  // alero: cubre el balcon
            // Cono alto de teja roja en cuatro franjas (alternadas) y una aguja dorada.
            b.Frustum(Matrix4x4.identity, 4.6f * k, 3.3f * k, y + 2.2f, y + 5f, RoofSides, Roof, false);
            b.Frustum(Matrix4x4.identity, 3.3f * k, 2.1f * k, y + 5f, y + 8f, RoofSides, RoofDark, false);
            b.Frustum(Matrix4x4.identity, 2.1f * k, 1.0f * k, y + 8f, y + 11f, RoofSides, Roof, false);
            b.Frustum(Matrix4x4.identity, 1.0f * k, 0f, y + 11f, y + 14f, RoofSides, RoofDark, false);
            b.Frustum(Matrix4x4.identity, 0.12f, 0f, y + 13.6f, y + 16.2f, 6, Gold, false);      // aguja
            var orb = Matrix4x4.Translate(new Vector3(0f, y + 14.7f, 0f));
            b.Frustum(orb, 0.3f, 0f, 0f, 0.35f, 8, Gold, false, true);
            b.Frustum(orb, 0.3f, 0f, 0f, -0.35f, 8, Gold, false);
            y += 6.5f;   // la bandera sube con la aguja
            // Bandera en la aguja, sobre la esfera: triangulo de dos caras hacia el este.
            Vector3 f0 = new Vector3(0.03f, y + 8.75f, 0f), f1 = new Vector3(0.03f, y + 9.4f, 0f), tip = new Vector3(1.3f, y + 9.0f, 0.06f);
            b.Tri(f0, f1, tip, Cloth);
            b.Tri(f1, f0, tip, ClothDark);
            Vector3 g0 = new Vector3(0.03f, y + 8.95f, 0.002f), g1 = new Vector3(0.03f, y + 9.2f, 0.002f), gTip = new Vector3(0.6f, y + 9.06f, 0.03f);
            b.Tri(g0, g1, gTip, Gold);
            b.Tri(g1, g0, gTip, Gold);
            return b;
        }

        // ---------------------------------------------------------------- detalles del muro

        /// <summary>
        /// Marcos de madera en ventanas y puerta, cruces de ventana, estandartes y soportes de faroles afuera; adentro zocalo,
        /// alfeizar, dintel, jambas y cortinas (marcos y cortinas solo donde ninguna rampa pasa por delante).
        /// </summary>
        private static LowPolyMesh TrimMesh()
        {
            var b = new LowPolyMesh();
            float step = 360f / Sides;
            float halfOut = OuterRadius * Mathf.Sin(step * 0.5f * Mathf.Deg2Rad);
            float faceOut = OuterRadius * Mathf.Cos(step * 0.5f * Mathf.Deg2Rad);
            float halfIn = InnerRadius * Mathf.Sin(step * 0.5f * Mathf.Deg2Rad);
            float faceIn = InnerRadius * Mathf.Cos(step * 0.5f * Mathf.Deg2Rad);

            for (int f = 0; f < Floors; f++)
                for (int pass = 0; pass < 2; pass++)
                foreach (int s in pass == 0 ? WindowSegments[f] : SlitsOf(f))
                {
                    float c = s * step;
                    float y0 = f * FloorHeight + (pass == 0 ? WindowBottom : SlitBottom), y1 = f * FloorHeight + (pass == 0 ? WindowTop : SlitTop);
                    Matrix4x4 outside = FaceFrame(c, faceOut);
                    // Marco exterior: jambas, dintel, alfeizar saliente y cruz.
                    Frame(b, outside, halfOut, y0, y1, 0.04f);
                    b.Box(outside * Matrix4x4.Translate(new Vector3(0f, y0 - 0.06f, 0.1f)), new Vector3(halfOut * 2f + 0.3f, 0.1f, 0.26f), StoneB * 0.95f);
                    b.Box(outside * Matrix4x4.Translate(new Vector3(0f, (y0 + y1) * 0.5f, -0.05f)), new Vector3(0.06f, y1 - y0, 0.06f), WoodDark);
                    b.Box(outside * Matrix4x4.Translate(new Vector3(0f, y0 + (y1 - y0) * 0.55f, -0.05f)), new Vector3(halfOut * 2f, 0.06f, 0.06f), WoodDark);
                    if (!RampClear(c - 12f, c + 12f, y0 - 0.3f, y1 + 0.25f)) continue;
                    InnerFrame(b, FaceFrame(c, faceIn), halfIn, y0, y1);
                    // Cortinas recogidas a los lados (rojo con lazo dorado), del lado de adentro.
                    if (pass == 0) Curtains(b, FaceFrame(c, faceIn - 0.06f), halfIn, y0, y1);
                }

            Skirting(b, halfIn, faceIn);

            // Puerta: marco de madera adentro y afuera, y dintel grueso afuera.
            float door = DoorSegment * step;
            Frame(b, FaceFrame(door, faceOut), halfOut, 0f, Row * 5f, 0.05f);
            b.Box(FaceFrame(door, faceOut) * Matrix4x4.Translate(new Vector3(0f, Row * 5f + 0.12f, 0.06f)), new Vector3(halfOut * 2f + 0.5f, 0.24f, 0.16f), WoodDark);
            Frame(b, FaceFrame(door, faceIn - 0.12f), halfIn, 0f, Row * 5f, 0.04f);

            // Estandartes a los lados de la puerta (segmentos 14 y 16), sobre los faroles.
            foreach (int s in new[] { DoorSegment - 1, DoorSegment + 1 })
                Banner(b, FaceFrame(s * step, faceOut));
            return b;
        }

        /// <summary>Zocalo de piedra con moldura, cara por cara (no en la puerta ni sobre el hueco de la escalera).</summary>
        private static void Skirting(LowPolyMesh b, float half, float faceDistance)
        {
            float step = 360f / Sides;
            b.SetDetail(DetailClassifier.Stone);
            for (int f = 0; f < Floors; f++)
            {
                float y = f * FloorHeight + (f == 0 ? 0.05f : 0f);
                for (int s = 0; s < Sides; s++)
                {
                    if (f == 0 ? s == DoorSegment : OverHole(s * step)) continue;
                    Matrix4x4 face = FaceFrame(s * step, faceDistance);
                    b.Box(face * Matrix4x4.Translate(new Vector3(0f, y + SkirtHeight * 0.5f, -SkirtDepth * 0.5f)), new Vector3(half * 2f, SkirtHeight, SkirtDepth), StoneB);
                    b.Box(face * Matrix4x4.Translate(new Vector3(0f, y + SkirtHeight + SkirtCapHeight * 0.5f, -SkirtCapDepth * 0.5f)),
                        new Vector3(half * 2f, SkirtCapHeight, SkirtCapDepth), StoneA);
                }
            }
            b.ClearDetail();
        }

        /// <summary>Alfeizar de piedra, dintel y jambas de madera del lado de adentro de una ventana.</summary>
        private static void InnerFrame(LowPolyMesh b, Matrix4x4 face, float half, float y0, float y1)
        {
            b.SetDetail(DetailClassifier.Stone);
            b.Box(face * Matrix4x4.Translate(new Vector3(0f, y0 - SillHeight * 0.5f + 0.01f, SillDepth * 0.5f - FrameClear)),
                new Vector3(half * 2f + SillOver * 2f, SillHeight, SillDepth), StoneA);
            b.ClearDetail();
            b.Box(face * Matrix4x4.Translate(new Vector3(0f, y1 + LintelHeight * 0.5f, -FrameClear * 0.5f)), new Vector3(half * 2f + 0.4f, LintelHeight, FrameClear), WoodDark);
            foreach (float side in new[] { -1f, 1f })
                b.Box(face * Matrix4x4.Translate(new Vector3(side * (half + 0.05f), (y0 + y1) * 0.5f, -FrameClear * 0.5f)), new Vector3(0.1f, y1 - y0, FrameClear), WoodDark);
        }

        /// <summary>Sistema local de una cara del muro: +Z hacia afuera, origen en el centro de la cara a altura 0.</summary>
        private static Matrix4x4 FaceFrame(float angleDeg, float distance)
        {
            Vector3 outward = Polar(1f, angleDeg, 0f);
            return Matrix4x4.TRS(outward * distance, Quaternion.LookRotation(outward), Vector3.one);
        }

        private static void Frame(LowPolyMesh b, Matrix4x4 face, float half, float y0, float y1, float proud)
        {
            const float bar = 0.12f;
            b.Box(face * Matrix4x4.Translate(new Vector3(-half - bar * 0.3f, (y0 + y1) * 0.5f, proud)), new Vector3(bar, y1 - y0 + bar, 0.1f), WoodDark);
            b.Box(face * Matrix4x4.Translate(new Vector3(half + bar * 0.3f, (y0 + y1) * 0.5f, proud)), new Vector3(bar, y1 - y0 + bar, 0.1f), WoodDark);
            b.Box(face * Matrix4x4.Translate(new Vector3(0f, y1 + bar * 0.4f, proud)), new Vector3(half * 2f + bar * 2f, bar, 0.1f), WoodDark);
        }

        private static void Curtains(LowPolyMesh b, Matrix4x4 face, float half, float y0, float y1)
        {
            // Barral de hierro con remates dorados.
            b.Box(face * Matrix4x4.Translate(new Vector3(0f, y1 + 0.16f, -0.02f)), new Vector3(half * 2f + 0.3f, 0.035f, 0.035f), Iron);
            foreach (float side in new[] { -1f, 1f })
            {
                b.Box(face * Matrix4x4.Translate(new Vector3(side * (half + 0.17f), y1 + 0.16f, -0.02f)), new Vector3(0.07f, 0.07f, 0.07f), Gold);
                float x = side * (half - 0.12f);
                float tie = y0 + (y1 - y0) * 0.45f;
                // Pano de arriba (ancho), lazo y caida de abajo (mas angosta, pegada al costado).
                b.Box(face * Matrix4x4.Translate(new Vector3(x, (tie + y1 + 0.14f) * 0.5f, -0.05f)), new Vector3(0.4f, y1 + 0.14f - tie, 0.05f), Cloth);
                b.Box(face * Matrix4x4.Translate(new Vector3(x + side * 0.04f, tie, -0.06f)), new Vector3(0.24f, 0.07f, 0.07f), Gold);
                b.Box(face * Matrix4x4.Translate(new Vector3(x + side * 0.06f, (tie + y0 - 0.25f) * 0.5f, -0.05f)), new Vector3(0.28f, tie - y0 + 0.25f, 0.05f), ClothDark);
            }
        }

        /// <summary>Estandarte de tela roja con borde y rombo dorados, colgado de un barral, y debajo el soporte de un farol.</summary>
        private static void Banner(LowPolyMesh b, Matrix4x4 face)
        {
            const float top = 5.7f, width = 0.8f, length = 2.1f, z = 0.06f;
            b.Box(face * Matrix4x4.Translate(new Vector3(0f, top + 0.05f, z + 0.03f)), new Vector3(width + 0.25f, 0.06f, 0.06f), WoodDark);
            // La tela va aparte (MapCloth, ambiente vivo): pivote bajo el barral y cuelga en -Y, para que flamee.
            var c = new LowPolyMesh();
            c.Box(Matrix4x4.Translate(new Vector3(0f, -length * 0.5f + 0.1f, 0f)), new Vector3(width, length - 0.2f, 0.03f), Cloth);
            // Punta en V (cola de golondrina) abajo.
            Vector3 P(float x, float y) => new Vector3(x, y, 0.016f);
            float yb = -length + 0.2f;
            c.Tri(P(-width * 0.5f, yb), P(0f, yb - 0.25f), P(0f, yb), Cloth);
            c.Tri(P(0f, yb), P(0f, yb - 0.25f), P(width * 0.5f, yb), Cloth);
            c.Box(Matrix4x4.Translate(new Vector3(0f, -0.12f, 0.02f)), new Vector3(width, 0.06f, 0.02f), Gold);
            c.Box(Matrix4x4.Translate(new Vector3(0f, yb + 0.12f, 0.02f)), new Vector3(width, 0.05f, 0.02f), Gold);
            var emblem = Matrix4x4.TRS(new Vector3(0f, -length * 0.45f, 0.025f), Quaternion.Euler(0f, 0f, 45f), Vector3.one);
            c.Box(emblem, new Vector3(0.36f, 0.36f, 0.02f), Gold);
            c.Box(emblem * Matrix4x4.Translate(new Vector3(0f, 0f, 0.012f)), new Vector3(0.2f, 0.2f, 0.02f), ClothDark);
            MapCloth.Queue("TowerBanner", face * Matrix4x4.Translate(new Vector3(0f, top, z)), c);
            // Soporte del farol (el farol con su luz lo pone Lights).
            b.Box(face * Matrix4x4.Translate(new Vector3(0f, 2.75f, 0.2f)), new Vector3(0.06f, 0.06f, 0.42f), Iron);
            b.Box(face * Matrix4x4.Translate(new Vector3(0f, 2.62f, 0.03f)), new Vector3(0.16f, 0.36f, 0.05f), Iron);
        }

        // ---------------------------------------------------------------- vigas y alfombras

        /// <summary>Angulo sobre el hueco de la escalera (con 10 grados de margen): ahi no van zocalo, solera ni vigas hasta el muro.</summary>
        private static bool OverHole(float angle)
        {
            float d = Mathf.Repeat(angle - RampStart[0], 360f);
            float holeFrom = RampTurn * (1f - (Headroom + FloorThickness) / FloorHeight);
            return d >= holeFrom - 10f && d <= RampTurn + 10f;
        }

        /// <summary>
        /// Techos de los tres pisos: vigas radiales y anillo en el borde del disco, solera contra el muro y canecillos bajo las
        /// vigas que llegan al muro; un floron central bajo el piso del estudio.
        /// </summary>
        private static LowPolyMesh BeamsMesh()
        {
            var b = new LowPolyMesh();
            float step = 360f / Sides;
            float half = InnerRadius * Mathf.Sin(step * 0.5f * Mathf.Deg2Rad);
            float face = InnerRadius * Mathf.Cos(step * 0.5f * Mathf.Deg2Rad);
            for (int f = 1; f <= Floors; f++)
            {
                float ceiling = f * FloorHeight - FloorThickness;
                for (int s = 0; s < Sides; s++)
                {
                    if (OverHole(s * step)) continue;
                    b.Box(FaceFrame(s * step, face) * Matrix4x4.Translate(new Vector3(0f, ceiling - PlateHeight * 0.5f, -PlateDepth * 0.5f)),
                        new Vector3(half * 2f, PlateHeight, PlateDepth), WoodFloorB);
                }
                float y = ceiling - 0.09f;
                for (int i = 0; i < 6; i++)
                {
                    float a = 30f + i * 60f;
                    // Hasta el muro solo fuera del arco de la rampa de abajo y del hueco del piso.
                    bool overHole = OverHole(a);
                    float outer = overHole ? RampInner - 0.08f : InnerRadius - 0.05f;
                    Vector3 dir = Polar(1f, a, 0f);
                    Quaternion rot = Quaternion.LookRotation(dir);
                    // Bajo la terraza la viga arranca en el borde del agujero del cristal (si no, se veria cruzando el cristal y el que cae la atravesaria).
                    float inner = f == Floors ? TerraceGlassRadius : 0.3f;
                    if (outer - inner > 0.2f)
                        b.Box(Matrix4x4.TRS(dir * (outer + inner) * 0.5f + Vector3.up * y, rot, Vector3.one), new Vector3(0.18f, 0.18f, outer - inner), WoodDark);
                    if (overHole) continue;
                    // Canecillo de dos piezas.
                    float under = ceiling - 0.18f;
                    b.Box(Matrix4x4.TRS(dir * (outer - CorbelDepth * 0.5f) + Vector3.up * (under - CorbelHeight * 0.5f), rot, Vector3.one),
                        new Vector3(CorbelWidth, CorbelHeight, CorbelDepth), WoodDark);
                    b.Box(Matrix4x4.TRS(dir * (outer - CorbelDepth * 0.3f) + Vector3.up * (under - CorbelHeight - 0.06f), rot, Vector3.one),
                        new Vector3(CorbelWidth * 0.9f, 0.12f, CorbelDepth * 0.6f), WoodDark);
                }
                // Anillo de vigas en el borde del disco.
                for (int i = 0; i < 12; i++)
                {
                    float a = i * 30f + 15f;
                    Vector3 dir = Polar(1f, a, 0f);
                    b.Box(Matrix4x4.TRS(dir * (RampInner - 0.16f) + Vector3.up * (y - 0.02f), Quaternion.LookRotation(Polar(1f, a + 90f, 0f)), Vector3.one),
                        new Vector3(0.14f, 0.14f, 2f * (RampInner - 0.16f) * Mathf.Sin(15f * Mathf.Deg2Rad) + 0.1f), WoodFloorB);
                }
            }
            b.Frustum(Matrix4x4.Translate(Vector3.up * (FloorHeight - FloorThickness)), 0.35f, 0.45f, -0.35f, 0f, 8, WoodDark, false, true);
            return b;
        }

        /// <summary>Alfombras chatas (visuales): pasillo de la puerta al centro y redonda bajo el escritorio.</summary>
        private static LowPolyMesh RugsMesh()
        {
            var b = new LowPolyMesh();
            const float y = 0.05f;
            // Pasillo de la puerta (r = InnerRadius) al centro: de z = -(InnerRadius - 0.3) a z = -2,3.
            float aisleLen = InnerRadius - 0.3f - 2.3f, aisleZ = -(InnerRadius - 0.3f + 2.3f) * 0.5f;
            b.Box(Matrix4x4.Translate(new Vector3(0f, y + 0.006f, aisleZ)), new Vector3(1.15f, 0.012f, aisleLen), Ochre);
            b.Box(Matrix4x4.Translate(new Vector3(0f, y + 0.008f, aisleZ)), new Vector3(0.95f, 0.012f, aisleLen - 0.2f), Cloth);
            b.Box(Matrix4x4.Translate(new Vector3(0f, y + 0.01f, aisleZ)), new Vector3(0.3f, 0.012f, aisleLen - 0.6f), ClothDark);
            var round = Matrix4x4.Translate(new Vector3(0f, y, 0.3f));
            b.Frustum(round, 1.75f, 1.75f, 0f, 0.012f, 20, ClothDark, true, false);
            b.Frustum(round, 1.55f, 1.55f, 0f, 0.015f, 20, Ochre, true, false);
            b.Frustum(round, 1.4f, 1.4f, 0f, 0.018f, 20, Cloth, true, false);
            b.Frustum(round, 0.55f, 0.55f, 0f, 0.021f, 10, Ochre, true, false);
            return b;
        }

        // ---------------------------------------------------------------- puerta

        /// <summary>Puerta de tablones con herrajes y aldaba; la abre y cierra World.TowerDoor (arranca abierta).</summary>
        private static int Door(Transform root, Material material)
        {
            var b = new LowPolyMesh();
            const float width = DoorWidth, height = DoorHeight;
            for (int i = 0; i < 4; i++)
            {
                float x = width / 8f + i * width / 4f;
                b.Box(Matrix4x4.Translate(new Vector3(x, height / 2f, 0f)), new Vector3(width / 4f - 0.02f, height, 0.08f),
                    LowPolyMesh.Jitter(new Color(0.55f, 0.34f, 0.2f), 0.1f, i * 13));
            }
            // Herrajes de los dos lados, clavos y tiradores (afuera = -Z local con la puerta cerrada).
            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float y in new[] { 0.5f, 2.3f })
                {
                    b.Box(Matrix4x4.Translate(new Vector3(width / 2f, y, side * 0.05f)), new Vector3(width * 0.95f, 0.1f, 0.03f), Iron);
                    for (int k = 0; k < 4; k++)
                        b.Box(Matrix4x4.Translate(new Vector3(width / 8f + k * width / 4f, y, side * 0.07f)), new Vector3(0.035f, 0.035f, 0.02f), Gold * 0.8f);
                }
                b.Box(Matrix4x4.Translate(new Vector3(width - 0.2f, 1.2f, side * 0.07f)), new Vector3(0.06f, 0.12f, 0.06f), Gold);
            }
            // Aldaba (aro) afuera.
            b.Frustum(Matrix4x4.TRS(new Vector3(width * 0.5f, 1.45f, -0.08f), Quaternion.Euler(90f, 0f, 0f), Vector3.one), 0.09f, 0.09f, -0.01f, 0.01f, 8, Gold, true, true);
            var mesh = MapBuilder.SaveMesh(b.Build("TowerDoor"));
            // Bisagra en el borde oeste del hueco (segmento 15, centrado en 270 grados).
            // La puerta cierra en la cara EXTERIOR del muro y se abre hacia afuera (+90 grados: queda perpendicular al muro, contra la mejilla del zaguan).
            Vector3 hinge = root.position + Polar(OuterRadius, 270f - 360f / Sides * 0.5f, 0.05f) + new Vector3(0.05f, 0f, 0.06f);
            var go = MapBuilder.Place("TowerDoor", root, mesh, material, hinge, Quaternion.Euler(0f, DoorOpenYaw, 0f));
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(width / 2f, height / 2f, 0f);
            col.size = new Vector3(width, height, 0.1f);
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            go.AddComponent<SpellSimulator.World.TowerDoor>().Configure(DoorClosedYaw, DoorOpenYaw, DoorSwing);
            return b.TriangleCount;
        }

        // ---------------------------------------------------------------- interior

        private static int Interior(Transform root, Material material)
        {
            int tris = 0;
            var props = new GameObject("Interior").transform;
            props.SetParent(root, false);
            props.position = root.position;

            // Biblioteca (planta baja). Estantes altos donde la rampa deja altura (228 junto al atril, 292 al lado de la
            // puerta) y uno bajo bajo la rampa (143). El sureste queda para la estacion de viento y el oeste para la de agua.
            tris += Shelf(props, material, 216f, 0f);
            // (el estante de 292 grados se quito: ahi van las trabas de la puerta de la torre-tutorial, ver MapTutorial.DoorLocks)
            tris += Shelf(props, material, 144f, 0f, null, 3);
            // Estudio (primer piso): sin estantes (taparian la llegada de la rampa); los libros van en la mesa del centro.

            // Escritorio central (sobre la alfombra redonda) y mesa de lectura al este; el pasillo puerta-centro queda libre.
            tris += Table(props, material, "LibraryDesk", new Vector3(0f, 0f, 0.3f), 0f, 1.8f, 0.9f);
            tris += Table(props, material, "ReadingTable", new Vector3(1.85f, 0f, 0.5f), 90f, 1.3f, 0.8f);
            tris += Chair(props, material, new Vector3(0f, 0f, 1.15f), 180f);
            tris += Chair(props, material, new Vector3(1.85f, 0f, -0.55f), 0f);
            // piso-dibujo20: la mesa larga de punta desde el muro, estacion 1 del piso de dibujo (TowerProps); sin silla, se trabaja parado.
            tris += Table(props, material, "StudyTable", TowerProps.StudyTableCenter, TowerProps.StudyTableYaw, TowerProps.StudyTableWidth, TowerProps.StudyTableDepth);
            return tris;
        }

        /// <summary>Estante contra el muro (radio por defecto) o exento a un radio dado; levels = estantes (4 = alto, 2.3 m).</summary>
        public static int Shelf(Transform parent, Material material, float angle, float y, float? radius = null, int levels = 4)
        {
            int trisOut;
            var b = new LowPolyMesh();
            const float width = 1.5f, depth = 0.45f;
            float height = 0.25f + levels * 0.52f + 0.01f;
            b.Box(Matrix4x4.Translate(new Vector3(0f, height / 2f, 0.02f)), new Vector3(width, height, depth - 0.04f), WoodDark);
            // Cornisa arriba y zocalo.
            b.Box(Matrix4x4.Translate(new Vector3(0f, height + 0.03f, -0.02f)), new Vector3(width + 0.08f, 0.06f, depth + 0.04f), WoodFloorB);
            b.Box(Matrix4x4.Translate(new Vector3(0f, 0.06f, -0.03f)), new Vector3(width + 0.02f, 0.12f, depth), WoodFloorB);
            // Estantes con libros de colores (hacia el centro de la torre = -Z local).
            Color[] books = { new Color(0.7f, 0.2f, 0.18f), new Color(0.2f, 0.35f, 0.6f), new Color(0.25f, 0.48f, 0.3f), new Color(0.78f, 0.6f, 0.25f), new Color(0.5f, 0.3f, 0.2f), new Color(0.85f, 0.78f, 0.6f) };
            int seed = Mathf.RoundToInt(angle * 7f + y);
            for (int shelf = 0; shelf < levels; shelf++)
            {
                float sy = 0.25f + shelf * 0.52f;
                b.Box(Matrix4x4.Translate(new Vector3(0f, sy, -0.05f)), new Vector3(width - 0.1f, 0.05f, depth), WoodFloor);
                float x = -width / 2f + 0.1f;
                int k = 0;
                while (x < width / 2f - 0.15f)
                {
                    float w = 0.06f + 0.05f * Mathf.PerlinNoise(seed + k * 0.37f, shelf);
                    float h = 0.3f + 0.12f * Mathf.PerlinNoise(k * 0.71f, seed * 0.13f + shelf);
                    // Algun hueco y algun libro inclinado para que no parezca una pared de colores.
                    float gap = Mathf.PerlinNoise(k * 1.3f + seed, shelf * 2.1f);
                    if (gap > 0.78f) { x += 0.08f; k++; continue; }
                    float lean = gap < 0.12f ? 12f : 0f;
                    b.Box(Matrix4x4.TRS(new Vector3(x + w / 2f, sy + 0.025f + h / 2f, -0.12f), Quaternion.Euler(0f, 0f, lean), Vector3.one),
                        new Vector3(w * 0.92f, h, 0.28f), books[(k + shelf + seed) % books.Length]);
                    x += w + (lean > 0f ? 0.04f : 0f);
                    k++;
                }
            }
            // KI-191: estante de Muebles/ (4 o 3 niveles, mismo ancho, fondo, alto y frente -Z); si no hay FBX, el de arriba.
            string meshName = $"Shelf_{Mathf.RoundToInt(angle)}_{Mathf.RoundToInt(y)}";
            string model = levels == 4 ? "SM_Estante_4niveles" : levels == 3 ? "SM_Estante_3niveles" : null;
            Mesh mesh;
            if (HasFurniture(model)) { mesh = WhaProps.PiecesMesh(WhaProps.Furniture + model, meshName); trisOut = mesh.triangles.Length / 3; }
            else { mesh = MapBuilder.SaveMesh(b.Build(meshName)); trisOut = b.TriangleCount; }
            Vector3 pos = parent.position + Polar(radius ?? InnerRadius - depth / 2f - 0.05f, angle, y + 0.05f);
            // Frente (-Z local) hacia el centro.
            var rot = Quaternion.LookRotation(new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), 0f, Mathf.Sin(angle * Mathf.Deg2Rad)));
            var go = MapBuilder.Place("Bookshelf", parent, mesh, material, pos, rot);
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, height / 2f, 0f);
            col.size = new Vector3(width, height, depth);
            go.isStatic = true;
            return trisOut;
        }

        /// <summary>True si existe el FBX <paramref name="model"/> en Art/Models/WHA/Muebles (KI-191).</summary>
        internal static bool HasFurniture(string model) =>
            model != null && UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"{WhaProps.Folder}/{WhaProps.Furniture}{model}.fbx") != null;

        public static int Table(Transform parent, Material material, string name, Vector3 local, float yaw, float width, float depth)
        {
            var b = new LowPolyMesh();
            const float height = 0.82f;
            b.Box(Matrix4x4.Translate(new Vector3(0f, height - 0.04f, 0f)), new Vector3(width, 0.08f, depth), WoodFloor);
            // Faldon bajo la cubierta y patas torneadas (dos tramos).
            b.Box(Matrix4x4.Translate(new Vector3(0f, height - 0.13f, 0f)), new Vector3(width - 0.16f, 0.1f, depth - 0.16f), WoodDark);
            for (int i = 0; i < 4; i++)
            {
                float x = (i & 1) == 0 ? -width / 2f + 0.1f : width / 2f - 0.1f;
                float z = i < 2 ? -depth / 2f + 0.1f : depth / 2f - 0.1f;
                b.Box(Matrix4x4.Translate(new Vector3(x, (height - 0.08f) / 2f, z)), new Vector3(0.08f, height - 0.08f, 0.08f), WoodDark);
                b.Box(Matrix4x4.Translate(new Vector3(x, 0.04f, z)), new Vector3(0.11f, 0.08f, 0.11f), WoodFloorB);
            }
            // KI-191: mesa de Muebles/ del mismo tamaño (SM_Mesa_<ancho>x<fondo> en cm, cubierta a 0,82, pivot en la base);
            // si no hay FBX de ese tamaño, la de arriba.
            string model = $"SM_Mesa_{Mathf.RoundToInt(width * 100f)}x{Mathf.RoundToInt(depth * 100f)}";
            bool fbx = HasFurniture(model);
            var mesh = fbx ? WhaProps.PiecesMesh(WhaProps.Furniture + model, $"Table_{name}") : MapBuilder.SaveMesh(b.Build($"Table_{name}"));
            var go = MapBuilder.Place(name, parent, mesh, material, parent.position + local, Quaternion.Euler(0f, yaw, 0f));
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, height / 2f, 0f);
            col.size = new Vector3(width, height, depth);
            if (!fbx) Debug.Log($"[Muebles] sin FBX {model}: {name} sigue con la mesa por código");
            return fbx ? mesh.triangles.Length / 3 : b.TriangleCount;
        }

        public static int Chair(Transform parent, Material material, Vector3 local, float yaw)
        {
            var b = new LowPolyMesh();
            b.Box(Matrix4x4.Translate(new Vector3(0f, 0.45f, 0f)), new Vector3(0.45f, 0.06f, 0.45f), new Color(0.65f, 0.2f, 0.18f));
            b.Box(Matrix4x4.Translate(new Vector3(0f, 0.8f, -0.2f)), new Vector3(0.45f, 0.65f, 0.06f), WoodDark);
            for (int i = 0; i < 4; i++)
            {
                float x = (i & 1) == 0 ? -0.18f : 0.18f, z = i < 2 ? -0.18f : 0.18f;
                b.Box(Matrix4x4.Translate(new Vector3(x, 0.21f, z)), new Vector3(0.05f, 0.42f, 0.05f), WoodDark);
            }
            // KI-191: silla de Muebles/ (pivot en la base, respaldo hacia -Z, 1,0 m como esta); si no hay FBX, la de arriba.
            bool fbx = HasFurniture("SM_Silla");
            var mesh = fbx ? WhaProps.PiecesMesh(WhaProps.Furniture + "SM_Silla", "Chair") : MapBuilder.SaveMesh(b.Build("Chair"));
            var go = MapBuilder.Place("Chair", parent, mesh, material, parent.position + local, Quaternion.Euler(0f, yaw, 0f));
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.5f, 0f);
            col.size = new Vector3(0.45f, 1f, 0.45f);
            return fbx ? mesh.triangles.Length / 3 : b.TriangleCount;
        }

        // ---------------------------------------------------------------- luces y faroles

        private static void Lights(Transform root, Material material)
        {
            // Luz general calida de la biblioteca (sin luces violetas: pegaban manchas magenta en el cielorraso).
            PointLight(root, "LibraryWarm", new Vector3(0f, 3.2f, 0f), WarmLight, 8.5f, 3.2f);
            PointLight(root, "StudyWarm", new Vector3(0f, FloorHeight + 3.2f, 0f), WarmLight, 8f, 2.8f);
            PointLight(root, "AlchemyWarm", new Vector3(0f, FloorHeight * 2 + 2.6f, 0f), new Color(1f, 0.8f, 0.5f), 6f, 2.2f);

            // Faroles colgados de las vigas sobre las dos estaciones (viento al sureste, agua al oeste).
            float ceiling = FloorHeight - FloorThickness - 0.18f;
            HangingLantern(root, material, "Lantern_Wind", Polar(2.3f, 330f, 0f), ceiling, 2.5f);
            HangingLantern(root, material, "Lantern_Water", Polar(2.3f, 210f, 0f), ceiling, 2.5f);
            // Faroles de pared afuera, a los lados de la puerta (bajo los estandartes).
            float step = 360f / Sides;
            float face = OuterRadius * Mathf.Cos(step * 0.5f * Mathf.Deg2Rad);
            foreach (int s in new[] { DoorSegment - 1, DoorSegment + 1 })
            {
                Vector3 at = Polar(face + 0.38f, s * step, 0f);
                HangingLantern(root, material, $"Lantern_Door_{s}", at, 2.72f, 2.2f, false);
            }
        }

        private static Light PointLight(Transform root, string name, Vector3 local, Color color, float range, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = root.position + local;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            return l;
        }

        /// <summary>Farol de hierro con vidrio encendido (color HDR) colgado de una cadena hasta hangY, con su luz.</summary>
        public static void HangingLantern(Transform root, Material material, string name, Vector3 local, float hangY, float bottomY, bool chain = true)
        {
            // Linterna de Coco (modelo WHA, A2) con su cadena hasta el gancho.
            float top = hangY - bottomY;
            var mesh = WhaProps.CocoLanternMesh($"Lantern_{(chain ? "Hanging" : "Wall")}", HangingLanternHeight, LanternGlow,
                chain && top > HangingLanternHeight + 0.05f ? top - HangingLanternHeight : 0f);
            var go = MapBuilder.Place(name, root, mesh, material, root.position + local + Vector3.up * bottomY, Quaternion.Euler(0f, 45f, 0f));
            go.isStatic = true;
            var light = PointLight(go.transform, name + "_Light", Vector3.zero, WarmLight, 5f, 1.5f);
            light.transform.localPosition = new Vector3(0f, WhaProps.CocoGlassCenterY(HangingLanternHeight), 0f);
        }
    }
}
