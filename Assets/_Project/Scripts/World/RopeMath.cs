using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Cuentas puras de puentes colgantes y sogas (KI-205, Docs/FISICAS_PLAN.md «Joints»): donde va cada tabla de un tramo que
    /// cuelga entre dos anclajes, donde se articulan y el tope global de eslabones con fisica (PC / Quest).
    /// </summary>
    public static class RopeMath
    {
        /// <summary>Tope de eslabones (tablas, campanas, faroles) con fisica a la vez en PC.</summary>
        public const int MaxLinksPc = 120;
        /// <summary>Tope en Quest: la mitad (FISICAS_PLAN, riesgos de CPU del visor).</summary>
        public const int MaxLinksVr = 60;

        /// <summary>Punto del tramo en la fraccion <paramref name="t"/> (0 = anclaje A, 1 = B), con caida parabolica <paramref name="sag"/> (m) al medio.</summary>
        public static Vector3 PointAt(Vector3 a, Vector3 b, float sag, float t)
        {
            t = Mathf.Clamp01(t);
            Vector3 p = Vector3.Lerp(a, b, t);
            p.y -= sag * 4f * t * (1f - t);
            return p;
        }

        /// <summary>Centro de la tabla <paramref name="index"/> de <paramref name="count"/>.</summary>
        public static Vector3 PlankCenter(Vector3 a, Vector3 b, float sag, int index, int count)
            => PointAt(a, b, sag, (index + 0.5f) / Mathf.Max(1, count));

        /// <summary>Articulacion <paramref name="index"/> (0 = anclaje A, <paramref name="count"/> = anclaje B): el borde entre dos tablas.</summary>
        public static Vector3 JointPoint(Vector3 a, Vector3 b, float sag, int index, int count)
            => PointAt(a, b, sag, index / (float)Mathf.Max(1, count));

        /// <summary>Largo de cada tabla a lo largo del tramo, dejando una rendija <paramref name="gap"/> (m) entre tablas.</summary>
        public static float PlankLength(Vector3 a, Vector3 b, int count, float gap)
        {
            Vector2 flat = new Vector2(b.x - a.x, b.z - a.z);
            return Mathf.Max(0.05f, flat.magnitude / Mathf.Max(1, count) - gap);
        }

        /// <summary>Cuantas tablas entran en un tramo de <paramref name="span"/> m con tablas de unos <paramref name="plankDepth"/> m (minimo 3).</summary>
        public static int PlankCount(float span, float plankDepth)
            => Mathf.Max(3, Mathf.RoundToInt(span / Mathf.Max(0.05f, plankDepth)));

        /// <summary>¿Entran <paramref name="links"/> eslabones mas si ya hay <paramref name="inUse"/>? (tope por plataforma).</summary>
        public static bool FitsBudget(int inUse, int links, bool vr)
            => inUse + links <= (vr ? MaxLinksVr : MaxLinksPc);

        /// <summary>Impulso (kg·m/s) desde el que un golpe suelta la tabla: una roca de tierra (~120 kg) que cae de 1,5 m si; una caja o una piedra tirada, no.</summary>
        public const float DefaultCutImpulse = 600f;

        /// <summary>
        /// ¿El golpe de un cuerpo de <paramref name="mass"/> kg a <paramref name="speed"/> m/s corta las sogas de la tabla? (t3fix: el corte por
        /// breakForce de PhysX no es confiable con 400 kg sobre tablas de 5 kg: el solver estira las juntas en vez de reportar la fuerza.)
        /// </summary>
        public static bool CutsPlank(float speed, float mass, float cutImpulse)
            => mass > 0f && speed > 0f && speed * mass >= cutImpulse;

        /// <summary>puente18: cuanto (m) puede bajar una tabla de su lugar de reposo antes de contar como caida (un hamaqueo fuerte no llega).</summary>
        public const float FallenDrop = 1.2f;

        /// <summary>
        /// puente18: ¿el puente se rompio solo y tiene que quedar fijo? Si una junta se corto sin un golpe pesado (la corta PhysX por fuerza,
        /// p. ej. tablas que nacen encimadas con el suelo o el solver que se dispara al armar) o una tabla cayo mas de <see cref="FallenDrop"/>
        /// sin que nadie la haya cortado.
        /// </summary>
        public static bool BrokeOnItsOwn(bool jointBrokeByForce, bool anyCutByHit, float worstDrop)
            => !anyCutByHit && (jointBrokeByForce || worstDrop > FallenDrop);
    }
}
