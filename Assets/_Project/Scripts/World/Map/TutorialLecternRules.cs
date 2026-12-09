using UnityEngine;

namespace SpellSimulator.World.Map
{
    /// <summary>
    /// piso-dibujo20 (Tamara, 2026-12-09): atriles del piso de dibujo de la torre, inclinados 45° para dibujar comodo, y el recorrido del
    /// piso en el orden del camino (pisos22: sobre la baranda, con cuerdas y farol en la que sigue). Medidas en el marco del atril: «afuera» = de quien dibuja hacia el atril (m), «alto» = sobre el piso.
    /// La tabla esta sostenida por UNA columna bajo su borde de abajo (del lado de quien dibuja): debajo y detras del papel queda libre, que es
    /// donde nace la piedra del atril 7 (el hechizo sale por la cara opuesta a quien dibuja) y cae sobre el pedestal bajo de atras.
    /// atriles24 (Tamara): el modelo es el del atril alto del laboratorio (MapTutorialStations.LabLectern, de laboratorio.py easel_B) y
    /// el papel sube a la altura de los tutoriales de afuera.
    /// </summary>
    public static class TutorialLecternRules
    {
        /// <summary>Inclinacion de la tabla (grados desde la vertical; 90 seria acostada).</summary>
        public const float Tilt = 45f;
        /// <summary>Alto del centro del papel. atriles24: 1,05 era muy bajo; los papeles parados de afuera van a 1,25-1,30.</summary>
        public const float PaperCenterY = 1.2f;
        /// <summary>Alto minimo del centro del papel: parecido a los de los tutoriales de afuera (TutorialChallenges.MinUprightCanvasHeight).</summary>
        public const float MinPaperCenterY = 1.15f;
        /// <summary>Borde de la tabla alrededor del papel (m, por lado).</summary>
        public const float BoardMargin = 0.05f;
        /// <summary>Medio ancho de la columna (m, en el sentido de «afuera»): el collar de arriba (LabLectern), el lugar mas ancho.</summary>
        public const float PostHalf = 0.06f;
        /// <summary>Grosor de la tabla detras de la cara del papel (m): la columna sube hasta la cara de atras (LabLectern).</summary>
        public const float HeadBack = 0.042f;
        /// <summary>Separacion de la roca al papel al nacer: la de RockSpell.SpawnGap (privada alla).</summary>
        public const float RockGap = 0.1f;
        /// <summary>Pedestal bajo de atras (atril 7): alto de la tapa, centro hacia afuera y medio lado.</summary>
        public const float CatchTop = 0.2f, CatchCenter = 0.3f, CatchHalf = 0.35f;
        /// <summary>Radios de roca que tiene que aguantar el atril 7 (papel de practica con tinta comun o poderosa).</summary>
        public const float MinRock = 0.15f, MaxRock = 0.4f;

        /// <summary>
        /// pisos22 (Tamara, 2026-12-09): recorrido del piso de dibujo en grados (0 = este, 90 = norte). Se llega por la escalera al este y la
        /// mesa 1 queda adelante, en la linea de vista de quien baja (TowerArrivalRules), con ~1 m para rodearla; despues los atriles van del lado de ADENTRO de la baranda del hueco, en
        /// sentido antihorario (angulos crecientes), hasta el atril 7 junto al final de la baranda y la puerta de la bajada (195°, pisos24).
        /// </summary>
        public const float TableAngle = 338f, BookAngle = 40f, SigilAngle = 76f, SignsAngle = 104f, RingAngle = 132f, EraseAngle = 160f, FinalAngle = 200f;
        /// <summary>Angulos de las 7 estaciones en el orden del recorrido.</summary>
        public static readonly float[] StationAngles = { TableAngle, BookAngle, SigilAngle, SignsAngle, RingAngle, EraseAngle, FinalAngle };
        /// <summary>
        /// Radio del centro de la mesa 1 y sus medidas (SM_Mesa_130x55). Va a lo largo de la linea de vista desde el pie de la escalera (de
        /// punta hacia quien llega, <see cref="TableYaw"/>): queda ~0,9 m hasta el muro y ~2 m hasta el cerco. Las herramientas y quien la usa
        /// van del lado de adentro.
        /// </summary>
        public const float TableR = 4.58f, TableLength = 1.3f, TableDepth = 0.55f;
        /// <summary>Centro de la mesa 1 (x, z).</summary>
        public static Vector2 TableXZ => TowerArrivalRules.Flat(TableR, TableAngle);
        /// <summary>Giro de la mesa 1: +Z hacia el centro (donde se para quien la usa), +X hacia la escalera.</summary>
        public static float TableYaw => TowerArrivalRules.AlongSightYaw(TableXZ);
        /// <summary>Donde se para quien usa la mesa (x, z): del lado de adentro, al medio.</summary>
        public static Vector2 TableStandXZ
        {
            get
            {
                Vector2 u = TowerArrivalRules.Sight(TableXZ);
                return TableXZ + new Vector2(u.y, -u.x) * (TableDepth * 0.5f + 0.35f);
            }
        }
        /// <summary>Cartel de la mesa 1 (x, z): en postes, pasando la punta de la mesa, sobre la linea de vista.</summary>
        public static Vector2 TableSignXZ => TableXZ + TowerArrivalRules.Sight(TableXZ) * (TableLength * 0.5f + 0.3f);
        /// <summary>Radio de los atriles 3 a 6, del atril del libro (2, bajo la escalera) y del atril 7 (con su pedestal de la piedra detras).</summary>
        public const float LecternR = 3.5f, BookR = 3.4f, FinalR = 3.0f;
        /// <summary>Goma y trapo del atril 6, en un pedestal al costado (antes de la cuerda que lleva al 7).</summary>
        public const float EraseToolsAngle = 172f;
        /// <summary>
        /// pisos24 (Tamara: «sacá lo del centro»): ya no hay cerco de macetas ni alfombras en el centro. El borde de adentro del pasillo es un
        /// circulo de sogas bajas en tramos cortos, atadas a postecitos (<see cref="RingPosts"/>), mucho mas chico: queda lugar para caminar
        /// entre los atriles. <see cref="RingOuter"/> es por donde pasa lo mas afuera del circulo (postes y collider de la soga).
        /// </summary>
        public const float RingR = 1.2f, RingOuter = RingR + 0.08f;
        /// <summary>Postecitos del circulo de sogas (tramos de ~0,47 m).</summary>
        public const int RingPosts = 16;
        /// <summary>Ancho minimo del pasillo entre el circulo de sogas y lo mas adentro de un atril (m): Tamara pidio mucho mas lugar.</summary>
        public const float MinAisle = 1.2f;
        /// <summary>
        /// Lo mas adentro de un atril de 45° respecto de su pie (m): la columna del atril del laboratorio va bajo el borde de abajo de la tabla y
        /// su pie en cruz avanza <see cref="FootFront"/> hacia quien lo usa (MapTutorialStations.LabLectern, atriles24), mas 3 cm de margen.
        /// </summary>
        public static float LecternInnerReach(float paper) => -LowerEdge(paper).x + FootFront + 0.03f;
        /// <summary>Lo que avanza el pie en cruz del atril hacia quien lo usa, desde la columna (m; MapTutorialStations.LabLectern).</summary>
        public const float FootFront = 0.25f;
        /// <summary>Donde se para quien usa un atril (radio): sirve para el aviso «Te salteaste el paso N».</summary>
        public const float StandR = 2.8f;
        /// <summary>
        /// Cuerdas bajas entre estacion y estacion: la de indice i va despues de la estacion i y cae al terminarla (se puede saltar). Del circulo
        /// de sogas a la baranda (o a la zanca de la escalera, entre 0 y 61°).
        /// </summary>
        public static readonly float[] RopeAngles = { 22f, 58f, 90f, 118f, 146f, 181f };
        /// <summary>Cuerdas fijas que cierran el rincon de las ventanas: desde la llegada (detras de la mesa) y hacia la salida.</summary>
        public static readonly float[] ShortcutRopeAngles = { 322f, 224f };
        /// <summary>Alto de las cuerdas (m): se saltan.</summary>
        public const float RopeHeight = 0.5f;
        /// <summary>Angulo donde empieza a medirse el recorrido (antes de la mesa 1).</summary>
        public const float PathStart = 320f;
        /// <summary>Fin de la escalera que sube (0..61°): ahi la cara de adentro es la zanca, no la baranda.</summary>
        public const float StairEnd = 61f;

        /// <summary>Distancia del cartel detras de su atril: bajo la escalera la zanca esta mas cerca que la baranda.</summary>
        public static float SignBehind(float angle) => angle < StairEnd ? 0.3f : 0.45f;

        /// <summary>Radio hasta donde llega una cuerda en ese angulo: la zanca de la escalera o la baranda del hueco.</summary>
        public static float RopeOuter(float angle) => angle < StairEnd ? 3.95f : 4.02f;

        /// <summary>Donde se para quien usa la estacion i (radio, angulo).</summary>
        public static Vector2 Stand(int station) => station == 0 ? TowerArrivalRules.ToPolar(TableStandXZ) : new Vector2(StandR, StationAngles[station]);

        private static float Sin => Mathf.Sin(Tilt * Mathf.Deg2Rad);
        private static float Cos => Mathf.Cos(Tilt * Mathf.Deg2Rad);

        /// <summary>Borde de abajo de la tabla (afuera, alto) para un papel de ese lado: ahi va el poste.</summary>
        public static Vector2 LowerEdge(float paper)
        {
            float h = paper * 0.5f + BoardMargin;
            return new Vector2(-h * Sin, PaperCenterY - h * Cos);
        }

        /// <summary>Centro de la roca al nacer (afuera, alto): sale por la cara opuesta a quien dibuja, abajo y atras del papel.</summary>
        public static Vector2 RockSpawn(float rockRadius)
        {
            float d = rockRadius + RockGap;
            return new Vector2(d * Cos, PaperCenterY - d * Sin);
        }

        /// <summary>Centro de la columna (afuera): bajo el borde de abajo de la tabla, en su cara de atras (LabLectern, columna a -1).</summary>
        public static float PostCenter(float paper) => LowerEdge(paper).x + HeadBack * Cos;

        /// <summary>¿La roca nace sin tocar la columna (que esta bajo el borde de abajo)?</summary>
        public static bool ClearOfPost(float rockRadius, float paper) =>
            RockSpawn(rockRadius).x - rockRadius >= PostCenter(paper) + PostHalf;

        /// <summary>¿La roca nace encima del pedestal de atras (cae ahi y no al piso ni entre patas)?</summary>
        public static bool LandsOnCatch(float rockRadius)
        {
            Vector2 p = RockSpawn(rockRadius);
            return Mathf.Abs(p.x - CatchCenter) <= CatchHalf && p.y - rockRadius >= CatchTop;
        }

        /// <summary>¿El pedestal de atras queda separado del poste?</summary>
        public static bool CatchClearOfPost(float paper) => CatchCenter - CatchHalf >= PostCenter(paper) + PostHalf;

        /// <summary>Avance (grados, antihorario) desde <see cref="PathStart"/>: sirve para comprobar el orden del recorrido.</summary>
        public static float AlongPath(float angle) => Mathf.Repeat(angle - PathStart, 360f);
    }
}
