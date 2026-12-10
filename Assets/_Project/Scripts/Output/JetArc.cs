using UnityEngine;

namespace SpellSimulator.Output
{
    /// <summary>
    /// Arco vivo de un chorro de agua (agua29): lo recalcula <see cref="MagicField"/> en cada paso de fisica y lo leen el empuje,
    /// el mojado (<see cref="MagicField.ExposureAt"/>) y el tubo (<see cref="WaterJetTube"/>). Buffers propios preasignados: sin GC.
    /// El choque se busca por tramos (un rayo por tramo), ignorando el propio hechizo, su lienzo, su atril y al jugador.
    /// </summary>
    public sealed class JetArc
    {
        /// <summary>La boca del chorro sale un poco delante del sello (igual que el tubo de antes).</summary>
        public const float MouthOffset = 0.12f;
        private const int RayBuffer = 8;
        private static readonly RaycastHit[] rayHits = new RaycastHit[RayBuffer];

        /// <summary>Puntos del arco (de la boca a la punta o al choque); validos de 0 a <see cref="Count"/>-1.</summary>
        public readonly Vector3[] Points = new Vector3[JetArcMath.Segments + 1];
        /// <summary>Largo acumulado en cada punto.</summary>
        public readonly float[] Cumulative = new float[JetArcMath.Segments + 1];
        public int Count { get; private set; }
        /// <summary>Largo total del arco (m).</summary>
        public float Length { get; private set; }
        public JetAim Aim { get; private set; }
        public bool Hit { get; private set; }
        public Vector3 HitPoint { get; private set; }
        public Vector3 HitNormal { get; private set; }
        public Vector3 Mouth { get; private set; }
        public Vector3 Direction { get; private set; }
        /// <summary>Velocidad del agua al salir (m/s).</summary>
        public float Speed { get; private set; }
        /// <summary>Velocidad del agua en la punta (choque, apice o ultimo punto).</summary>
        public Vector3 EndVelocity { get; private set; }
        /// <summary>El arco llego al apice sin chocar (tiro hacia arriba): termina en corona.</summary>
        public bool EndsAtApex => Aim == JetAim.Up && !Hit;
        public bool Valid => Count >= 2;
        /// <summary>Punta del arco.</summary>
        public Vector3 End => Count > 0 ? Points[Count - 1] : Mouth;

        /// <summary>
        /// Recalcula el arco desde <paramref name="origin"/> (centro del sello) en la direccion <paramref name="dir"/>.
        /// <paramref name="self"/> y <paramref name="spellOrigin"/>: lo que el agua atraviesa (el propio hechizo, el lienzo y su atril).
        /// </summary>
        public void Trace(Vector3 origin, Vector3 dir, float coneLength, float inkPower, Transform self, SpellOrigin spellOrigin)
        {
            Vector3 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector3.forward;
            float g = Mathf.Max(-Physics.gravity.y, 0.1f);
            Direction = d;
            Mouth = origin + d * MouthOffset;
            Aim = JetArcMath.Classify(d);
            Speed = JetArcMath.LaunchSpeed(coneLength, inkPower, g);
            Vector3 v0 = d * Speed;
            float endTime = JetArcMath.EndTime(v0, g, Aim);
            int n = JetArcMath.Sample(Mouth, v0, g, endTime, Points);
            float tipTime = endTime;

            Hit = false;
            for (int i = 0; i < n - 1; i++)
            {
                Vector3 a = Points[i];
                Vector3 seg = Points[i + 1] - a;
                float len = seg.magnitude;
                if (len < 1e-5f) continue;
                if (!NearestHit(a, seg / len, len, self, spellOrigin, out RaycastHit hit)) continue;
                float f = hit.distance / len;
                n = JetArcMath.Truncate(Points, n, i, f);
                Points[n - 1] = hit.point;
                Hit = true;
                HitPoint = hit.point;
                HitNormal = hit.normal;
                tipTime = endTime * (i + f) / (JetArcMath.Segments);
                break;
            }
            Count = n;
            Length = JetArcMath.Accumulate(Points, n, Cumulative);
            EndVelocity = JetArcMath.VelocityAt(v0, g, tipTime);
        }

        /// <summary>Apaga el arco (el hechizo no tiene chorro de agua o ya termino).</summary>
        public void Clear()
        {
            Count = 0;
            Length = 0f;
            Hit = false;
        }

        /// <summary>Distancia de <paramref name="p"/> al eje del arco, con el largo recorrido y la tangente en el punto mas cercano.</summary>
        public float DistanceTo(Vector3 p, out float along, out Vector3 tangent) =>
            JetArcMath.DistanceToPath(Points, Cumulative, Count, p, out along, out tangent);

        /// <summary>Punto y tangente a <paramref name="length"/> m de la boca.</summary>
        public Vector3 PointAt(float length, out Vector3 tangent) =>
            JetArcMath.PointAtLength(Points, Cumulative, Count, length, out tangent);

        /// <summary>Donde el arco cruza la altura <paramref name="y"/> (p. ej. la superficie de un lago).</summary>
        public bool CrossHeight(float y, out Vector3 point)
        {
            point = Vector3.zero;
            if (!JetArcMath.CrossHeight(Points, Count, y, out int seg, out float f)) return false;
            point = Vector3.Lerp(Points[seg], Points[Mathf.Min(seg + 1, Count - 1)], f);
            return true;
        }

        private static bool NearestHit(Vector3 from, Vector3 dir, float len, Transform self, SpellOrigin origin, out RaycastHit best)
        {
            best = default;
            int count = Physics.RaycastNonAlloc(from, dir, rayHits, len, ~0, QueryTriggerInteraction.Ignore);
            float bestDist = float.MaxValue;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                var h = rayHits[i];
                if (h.distance >= bestDist || h.collider == null) continue;
                Transform t = h.collider.transform;
                if (self != null && t.IsChildOf(self)) continue;
                if (origin != null && origin.Owns(h.collider)) continue;            // atriles14: ni el lienzo ni su atril
                var rb = h.rigidbody;
                if (rb != null && rb.GetComponent<Player.PlayerMovement>() != null) continue; // el chorro no se corta en quien lo lanza
                bestDist = h.distance;
                best = h;
                found = true;
            }
            return found;
        }
    }
}
