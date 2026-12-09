using UnityEngine;

namespace SpellSimulator.World.Map
{
    /// <summary>
    /// piso-dibujo20 (Tamara, 2026-12-09): atriles del piso de dibujo de la torre, inclinados 45° para dibujar comodo, y el recorrido del
    /// piso en el orden del camino. Medidas en el marco del atril: «afuera» = de quien dibuja hacia el atril (m), «alto» = sobre el piso.
    /// La tabla esta sostenida por UN poste bajo su borde de abajo (del lado de quien dibuja): debajo y detras del papel queda libre, que es
    /// donde nace la piedra del atril 6 (el hechizo sale por la cara opuesta a quien dibuja) y cae sobre el pedestal bajo de atras.
    /// </summary>
    public static class TutorialLecternRules
    {
        /// <summary>Inclinacion de la tabla (grados desde la vertical; 90 seria acostada).</summary>
        public const float Tilt = 45f;
        /// <summary>Alto del centro del papel.</summary>
        public const float PaperCenterY = 1.05f;
        /// <summary>Borde de la tabla alrededor del papel (m, por lado).</summary>
        public const float BoardMargin = 0.05f;
        /// <summary>Medio ancho del poste (m, en el sentido de «afuera»).</summary>
        public const float PostHalf = 0.05f;
        /// <summary>Separacion de la roca al papel al nacer: la de RockSpell.SpawnGap (privada alla).</summary>
        public const float RockGap = 0.1f;
        /// <summary>Pedestal bajo de atras (atril 6): alto de la tapa, centro hacia afuera y medio lado.</summary>
        public const float CatchTop = 0.2f, CatchCenter = 0.3f, CatchHalf = 0.35f;
        /// <summary>Radios de roca que tiene que aguantar el atril 6 (papel de practica con tinta comun o poderosa).</summary>
        public const float MinRock = 0.15f, MaxRock = 0.4f;

        /// <summary>
        /// Recorrido del piso de dibujo en grados (0 = este, 90 = norte), en el orden del camino desde la escalera (sentido horario, hacia la
        /// puerta de 195): mesa 1 (de punta, tapa el paso), atriles 2 a 5 y el atril 6 de la piedra.
        /// </summary>
        public const float TableAngle = 345f, SigilAngle = 322f, SignsAngle = 300f, RingAngle = 278f, EraseAngle = 256f, FinalAngle = 230f;
        /// <summary>Radio de los atriles 2 a 5 y del 6.</summary>
        public const float LecternR = 3.9f, FinalR = 3.7f;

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

        /// <summary>¿La roca nace sin tocar el poste (que esta bajo el borde de abajo)?</summary>
        public static bool ClearOfPost(float rockRadius, float paper) =>
            RockSpawn(rockRadius).x - rockRadius >= LowerEdge(paper).x + PostHalf;

        /// <summary>¿La roca nace encima del pedestal de atras (cae ahi y no al piso ni entre patas)?</summary>
        public static bool LandsOnCatch(float rockRadius)
        {
            Vector2 p = RockSpawn(rockRadius);
            return Mathf.Abs(p.x - CatchCenter) <= CatchHalf && p.y - rockRadius >= CatchTop;
        }

        /// <summary>¿El pedestal de atras queda separado del poste?</summary>
        public static bool CatchClearOfPost(float paper) => CatchCenter - CatchHalf >= LowerEdge(paper).x + PostHalf;

        /// <summary>Paso horario (grados) desde la llegada de la escalera (0°): sirve para comprobar el orden del recorrido.</summary>
        public static float AlongPath(float angle) => Mathf.Repeat(360f - angle, 360f);
    }
}
