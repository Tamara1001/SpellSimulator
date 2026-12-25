using UnityEditor;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.World;
using SpellSimulator.World.Map;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// atriles25 (Tamara: «siempre caballetes/atriles estándar»): el catálogo de soportes del mapa.
    /// - A: caballete de la familia (<see cref="Easel"/>, FBX de Muebles/ de Tools/Blender/WHA/muebles.py), 1 × 1,4 y 1 × 1.
    /// - B: el grande y ancho, el mismo caballete con el marco de 1,4 × 1,6 (<see cref="Easel"/> con frame), para el papel L.
    /// - C: el caballete de los tutoriales exteriores (<see cref="MapTutorialStations.Easel"/>); suelto y sin hojita ni farolito es
    ///   <see cref="FieldEasel"/>, el móvil de todos los días.
    /// - D: el atril de libro del grimorio (<see cref="BookStand"/>): tabla sobre una columna; con papel a 45° es el del piso de dibujo.
    /// Los soportes con slot comparten <see cref="MountSlot"/>: lienzo agarrable, CanvasEasel, botón de invertir y física de objeto pesado.
    /// </summary>
    public static partial class CanvasDesigns
    {
        // ---------------------------------------------------------------- D: atril de libro (el del grimorio)

        private static readonly Color StandWood = new Color(0.561f, 0.380f, 0.220f), StandDark = new Color(0.361f, 0.231f, 0.141f);
        private static readonly Color StandBrass = new Color(0.859f, 0.659f, 0.247f);
        /// <summary>Grosor de la tabla (m; la columna queda <see cref="TutorialLecternRules.HeadBack"/> detrás de la cara) y lado de la columna.</summary>
        private const float StandBoardThick = 0.04f, StandColumn = 0.07f;

        /// <summary>Atriles de libro (los 11 de afuera, el del viento, el de la alquimia y el grimorio del laboratorio): alto del centro de la
        /// tabla (como el papel del piso de dibujo), grados desde la vertical (el libro a 25° de la horizontal) y tabla.</summary>
        internal const float BookLecternY = TutorialLecternRules.PaperCenterY, BookLecternTilt = 65f;
        internal static readonly Vector2 BookLecternBoard = new Vector2(0.52f, 0.42f);
        /// <summary>Giro del libro apoyado en un atril de libro (en el marco del atril): su +Y es la cara de la tabla.</summary>
        internal static Quaternion BookOnLectern => Quaternion.Euler(BookLecternTilt - 90f, 0f, 0f);

        /// <summary>
        /// D, el atril del grimorio (Tamara: «debe ser estándar, pero más alto y sin el palo del costado»): base de madera oscura, columna
        /// cuadrada, tabla de madera y tope de latón abajo, donde apoya el libro o el papel. Para cualquier giro de la tabla: libros a 65° de la
        /// vertical, el grimorio a 50° y el piso de dibujo a 45°.
        /// Marco <paramref name="frame"/>: origen en el piso al pie del atril, +Z de quien lo usa hacia el atril, +Y arriba.
        /// <paramref name="center"/> es el centro de la cara de la tabla y <paramref name="headRot"/> su giro, como el de un lienzo: la cara (-Z)
        /// mira a quien lo usa. <paramref name="board"/>: ancho y alto de la tabla.
        /// Con <paramref name="paper"/> &gt; 0 (lado del papel) la tabla es un marco ABIERTO que entra <see cref="MapTutorialStations.BackingOverlap"/>
        /// bajo los bordes del papel (el hechizo sale por detrás, modelos17) y la repisa apoya el borde de abajo del papel.
        /// La columna va bajo el punto de la tabla a <paramref name="columnAlong"/> medias alturas del centro (-1: el borde de abajo, que deja
        /// libre lo de debajo y detrás, como la piedra del atril 7; 0: el centro). La base no pasa de <paramref name="footMaxZ"/> hacia afuera
        /// y hacia quien lo usa avanza hasta <see cref="TutorialLecternRules.FootFront"/>.
        /// Devuelve centro y tamaño (en el marco) de la caja de colisión de la columna.
        /// </summary>
        internal static (Vector3 center, Vector3 size) BookStand(LowPolyMesh b, Matrix4x4 frame, Vector3 center, Quaternion headRot, Vector2 board,
            float paper = 0f, float columnAlong = -1f, float footMaxZ = float.MaxValue)
        {
            Vector3 n = headRot * Vector3.back, up = headRot * Vector3.up, right = headRot * Vector3.right;   // n: la cara, hacia quien lo usa
            Matrix4x4 Head(Vector3 at) => frame * Matrix4x4.TRS(at, headRot, Vector3.one);
            float hw = board.x * 0.5f, hh = board.y * 0.5f;
            if (TowerBuilder.HasFurniture(StandKit)) return BookStandKit(b, frame, center, headRot, board, paper, columnAlong, footMaxZ);

            // Tabla (la cara al ras del centro): maciza, o marco abierto alrededor del papel.
            Vector3 slab = center - n * (StandBoardThick * 0.5f + 0.002f);
            if (paper <= 0f) b.Box(Head(slab), new Vector3(board.x, board.y, StandBoardThick), StandWood, StandDark);
            else
            {
                float inner = paper * 0.5f - MapTutorialStations.BackingOverlap;
                float bandX = hw - inner, bandY = hh - inner;
                foreach (float s in new[] { -1f, 1f })
                {
                    b.Box(Head(slab + up * (s * (inner + bandY * 0.5f))), new Vector3(board.x, bandY, StandBoardThick), StandWood, StandDark);
                    b.Box(Head(slab + right * (s * (inner + bandX * 0.5f))), new Vector3(bandX, inner * 2f, StandBoardThick), StandWood, StandDark);
                }
            }
            // Repisa bajo el libro o el papel, con su tope de latón.
            Vector3 low = center - up * ((paper > 0f ? paper * 0.5f : hh) + 0.011f);
            b.Box(Head(low + n * 0.03f), new Vector3(board.x, 0.022f, 0.07f), StandDark);
            b.Box(Head(low + n * 0.06f + up * 0.017f), new Vector3(board.x, 0.035f, 0.012f), StandBrass);

            // Columna cuadrada, vertical bajo la cara de atrás de la tabla, en el punto elegido.
            Vector3 hold = center - n * (StandBoardThick + 0.002f) + up * (hh * Mathf.Clamp(columnAlong, -1f, 1f));
            Vector3 foot = new Vector3(hold.x, 0f, hold.z);
            float topY = hold.y - 0.005f;
            b.Box(frame * Matrix4x4.Translate(foot + Vector3.up * (topY * 0.5f + 0.02f)), new Vector3(StandColumn, topY - 0.04f, StandColumn), StandDark);
            // Base: placa como la del grimorio, no mas ancha que la tabla; hacia quien lo usa hasta FootFront y hacia afuera mas corta si hay algo.
            float xHalf = Mathf.Min(0.2f, hw), zBack = Mathf.Min(Mathf.Min(0.2f, hh), footMaxZ - foot.z), zFront = Mathf.Min(TutorialLecternRules.FootFront, hh);
            b.Box(frame * Matrix4x4.Translate(foot + new Vector3(0f, 0.02f, (zBack - zFront) * 0.5f)), new Vector3(xHalf * 2f, 0.04f, zBack + zFront), StandDark);
            return (foot + Vector3.up * (topY * 0.5f), new Vector3(TutorialLecternRules.PostHalf * 2f, topY, TutorialLecternRules.PostHalf * 2f));
        }

        private const string StandKit = "SM_Atril_Libro";
        /// <summary>Medidas nominales de las piezas de SM_Atril_Libro (Tools/Blender/WHA/props31.py): tabla, listón, base, y dónde empieza y termina el fuste.</summary>
        private const float KitBoardW = 0.52f, KitBoardH = 0.42f, KitSlat = 0.08f, KitBase = 0.4f, KitShaftFrom = 0.115f, KitShaftBelowTop = 0.1f;

        /// <summary>
        /// modelos31: el mismo atril con las piezas del FBX (tabla con copete, repisa, columna torneada y base ochavada), en las posiciones y
        /// medidas de <see cref="BookStand(LowPolyMesh, Matrix4x4, Vector3, Quaternion, Vector2, float, float, float)"/>. Devuelve el mismo collider.
        /// </summary>
        private static (Vector3 center, Vector3 size) BookStandKit(LowPolyMesh b, Matrix4x4 frame, Vector3 center, Quaternion headRot, Vector2 board,
            float paper, float columnAlong, float footMaxZ)
        {
            Vector3 n = headRot * Vector3.back, up = headRot * Vector3.up, right = headRot * Vector3.right;
            float hw = board.x * 0.5f, hh = board.y * 0.5f;
            void Piece(string name, Vector3 at, Quaternion rot, Vector3 scale) =>
                WhaProps.BakePieces(b, WhaProps.Furniture + StandKit, frame * Matrix4x4.TRS(at, rot, scale), null, part => part == name);

            if (paper <= 0f) Piece("P_Tabla", center, headRot, new Vector3(board.x / KitBoardW, board.y / KitBoardH, 1f));
            else
            {
                float inner = paper * 0.5f - MapTutorialStations.BackingOverlap;
                float bandX = hw - inner, bandY = hh - inner;
                Quaternion upright = headRot * Quaternion.Euler(0f, 0f, 90f);
                foreach (float s in new[] { -1f, 1f })
                {
                    Piece("P_Liston", center + up * (s * (inner + bandY * 0.5f)), headRot, new Vector3(board.x, bandY / KitSlat, 1f));
                    Piece("P_Liston", center + right * (s * (inner + bandX * 0.5f)), upright, new Vector3(inner * 2f, bandX / KitSlat, 1f));
                }
            }
            Piece("P_Repisa", center - up * ((paper > 0f ? paper * 0.5f : hh) + 0.011f), headRot, new Vector3(board.x / KitBoardW, 1f, 1f));

            Vector3 hold = center - n * (StandBoardThick + 0.002f) + up * (hh * Mathf.Clamp(columnAlong, -1f, 1f));
            Vector3 foot = new Vector3(hold.x, 0f, hold.z);
            float topY = hold.y - 0.005f;
            float xHalf = Mathf.Min(0.2f, hw), zBack = Mathf.Min(Mathf.Min(0.2f, hh), footMaxZ - foot.z), zFront = Mathf.Min(TutorialLecternRules.FootFront, hh);
            Quaternion id = Quaternion.identity;
            Piece("P_Base", foot + new Vector3(0f, 0f, (zBack - zFront) * 0.5f), id, new Vector3(xHalf * 2f / KitBase, 1f, (zBack + zFront) / KitBase));
            Piece("P_Zocalo", foot, id, Vector3.one);
            Piece("P_Fuste", foot + Vector3.up * KitShaftFrom, id, new Vector3(1f, topY - KitShaftFrom - KitShaftBelowTop, 1f));
            Piece("P_Cabezal", foot + Vector3.up * topY, id, Vector3.one);
            return (foot + Vector3.up * (topY * 0.5f), new Vector3(TutorialLecternRules.PostHalf * 2f, topY, TutorialLecternRules.PostHalf * 2f));
        }

        /// <summary>Atril con la tabla inclinada <paramref name="tilt"/> grados desde la vertical (hacia atrás); ver la otra sobrecarga.</summary>
        internal static (Vector3 center, Vector3 size) BookStand(LowPolyMesh b, Matrix4x4 frame, Vector3 center, float tilt, Vector2 board,
            float paper = 0f, float columnAlong = -1f, float footMaxZ = float.MaxValue)
            => BookStand(b, frame, center, Quaternion.Euler(tilt, 0f, 0f), board, paper, columnAlong, footMaxZ);

        /// <summary>
        /// Atril de libro (columna al centro) en el marco <paramref name="frame"/> (pie en el piso, +Z de quien lee hacia el atril). Devuelve
        /// la pose del libro apoyado en la tabla, en el mismo marco.
        /// </summary>
        internal static (Vector3 at, Quaternion rot) BookLectern(LowPolyMesh b, Matrix4x4 frame)
        {
            Vector3 face = new Vector3(0f, BookLecternY, 0f);
            BookStand(b, frame, face, BookLecternTilt, BookLecternBoard, 0f, 0f);
            return (face, BookOnLectern);
        }

        // ---------------------------------------------------------------- C: caballete de tutorial exterior, suelto

        /// <summary>Alto (m) del centro del papel del caballete suelto: el de los tutoriales exteriores parados (TutorialChallenges).</summary>
        public const float FieldEaselPaperY = 1.25f;
        /// <summary>Masa (kg) del caballete suelto: se lleva fácil, mas liviano que los de la familia.</summary>
        private const float FieldEaselMass = 10f;

        /// <summary>
        /// C suelto (Tamara: «los que más usaríamos»): el caballete de los tutoriales exteriores sin la hojita ni el farolito, con el papel M
        /// de las estaciones (<see cref="MapTutorialStations.CanvasSize"/>) en un slot. Mismas funciones que los de la familia: poner, sacar y
        /// cambiar el lienzo, invertir el disparo, agarrarlo, tirarlo y moverlo. Como <see cref="Easel"/>, el lienzo mira a +Z de
        /// <paramref name="yaw"/> (hacia quien dibuja) y el caballete queda en la raíz de la escena con ese nombre.
        /// </summary>
        internal static void FieldEasel(GameObject template, Material material, string name, Vector3 ground, float yaw)
        {
            var old = GameObject.Find(name);
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject(name);
            root.transform.SetPositionAndRotation(ground, Quaternion.Euler(0f, yaw, 0f));
            float size = MapTutorialStations.CanvasSize;
            Vector3 local = new Vector3(0f, FieldEaselPaperY, 0f);
            // MapTutorialStations.Easel arma el papel con la tinta hacia -Z de su giro: girado 180° la tinta mira a +Z, a quien dibuja.
            Quaternion canvasRot = Quaternion.Euler(0f, 180f, 0f);
            var b = new LowPolyMesh();
            Vector3 button = MapTutorialStations.Easel(b, root.transform, local, canvasRot, size);
            root.AddComponent<MeshFilter>().sharedMesh = MapBuilder.SaveMesh(b.Build($"Stand_{name}"));
            root.AddComponent<MeshRenderer>().sharedMaterial = material;
            MountSlot(root, template, material, name + "_Canvas", local + Vector3.forward * 0.006f, Vector3.forward, Vector3.up, size, size, false,
                button + Vector3.forward * 0.03f, Quaternion.identity, true, FieldEaselMass, CanvasRules.SmallSlotMaxSide);
            Undo.RegisterCreatedObjectUndo(root, name);
        }

        // ---------------------------------------------------------------- slot común

        /// <summary>
        /// Lo que tiene todo soporte con slot (A, B y C): el lienzo agarrable acoplado al arrancar en <paramref name="centerLocal"/> (cara hacia
        /// <paramref name="faceLocal"/>, arriba <paramref name="topLocal"/>), el slot de CanvasEasel, el botón de invertir el disparo y las físicas
        /// de los objetos pesados (rigidbody + Movable: agarrar, empujar, tirar y reinicio). Con <paramref name="maxCanvasSide"/> &gt; 0 el slot no
        /// acepta lienzos mas grandes (atriles25b: el caballete chico no lleva la hoja L).
        /// </summary>
        private static CanvasEasel MountSlot(GameObject root, GameObject template, Material material, string canvasId, Vector3 centerLocal,
            Vector3 faceLocal, Vector3 topLocal, float width, float height, bool reversed, Vector3 buttonLocal, Quaternion buttonRot, bool icon, float mass, float maxCanvasSide = 0f)
        {
            Quaternion canvasRotation = Quaternion.LookRotation(-(root.transform.rotation * faceLocal), root.transform.rotation * topLocal);
            var canvas = Grabbable(template, material, canvasId, root.transform.TransformPoint(centerLocal), canvasRotation, width, height, Dressing.None);
            canvas.GetComponent<Rigidbody>().isKinematic = true;
            canvas.transform.SetParent(root.transform, true);
            var respawn = canvas.GetComponent<Respawnable>();
            if (respawn != null) Object.DestroyImmediate(respawn);
            var slot = new GameObject("Slot").transform;
            slot.SetParent(root.transform, false);
            slot.localPosition = centerLocal;
            slot.localRotation = Quaternion.LookRotation(faceLocal, topLocal);
            var easel = root.AddComponent<CanvasEasel>();
            easel.Configure(slot, canvas.GetComponent<PhysicalCanvas>(), reversed, maxCanvasSide);
            ReverseButton(root.transform, easel, buttonLocal, buttonRot, icon);
            MovablesSetup.MakeMovable(root, mass, "atril", MovablesSetup.WoodProfile());
            EditorUtility.SetDirty(easel);
            return easel;
        }
    }
}
