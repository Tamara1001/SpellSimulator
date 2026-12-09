using UnityEngine;

namespace SpellSimulator.World.Ambient
{
    /// <summary>
    /// Marca una tela del mapa (estandarte, banderin) para que flamee con el viento natural (<see cref="AmbientWind"/>). La pone
    /// el Build (Editor/Map/MapCloth): la tela es un objeto aparte, no estatico, con el pivote en el borde de donde cuelga y la
    /// tela hacia -Y local (la cara mira a +Z). En runtime AmbientWind le cambia el material por un clon con _ClothFlutter, y
    /// el shader la ondula por vertice segun la distancia al pivote (sin scripts por frame).
    /// banderas25: al cargar, <see cref="MeasureWall"/> busca pared detras y delante de la tela; el clon lleva ese aire
    /// (_ClothGapBack/_ClothGapFront) y el shader no la deja meterse en la piedra (<see cref="ClothWallMath"/>).
    /// </summary>
    [DisallowMultipleComponent]
    public class AmbientCloth : MonoBehaviour
    {
        public enum Kind { Hanging, Pennant }

        [SerializeField] private Kind kind = Kind.Hanging;

        public Kind ClothKind => kind;

        /// <summary>Aire (m) hasta la pared detras (-Z local) y delante (+Z), ya redondeado; <see cref="ClothWallMath.FreeGap"/> = sin pared.</summary>
        public float GapBack { get; private set; } = ClothWallMath.FreeGap;
        public float GapFront { get; private set; } = ClothWallMath.FreeGap;
        /// <summary>Cuanto se la separo del muro al cargar (m; 0 casi siempre).</summary>
        public float Separated { get; private set; }

        /// <summary>Amplitud (m en la punta, intensidad media) y largo de referencia (m) del flameo por tipo.</summary>
        public static Vector2 Flutter(Kind k) => k == Kind.Pennant ? new Vector2(0.05f, 0.3f) : new Vector2(0.1f, 1.4f);

        /// <summary>
        /// Alto (m) de las filas en que se corta la malla de la tela (Editor/Map/ClothSlicer) y en que el shader arma la onda
        /// lineal por tramos: tela y adornos se mueven juntos. Tiene que coincidir con <c>CLOTH_ROW</c> de StylizedLit.shader
        /// (lo chequea ClothSlicerTests).
        /// </summary>
        public const float RowStep = 0.1f;

        public void Configure(Kind k) => kind = k;

        private static readonly RaycastHit[] hits = new RaycastHit[8];
        private const float Lead = 0.1f;

        /// <summary>
        /// banderas25: busca pared detras y delante de la tela (rayos desde 9 puntos de la tela sobre su normal, contra colliders fijos: muros,
        /// pisos; se ignoran los cuerpos con Rigidbody y la tela misma) y guarda el aire en <see cref="GapBack"/>/<see cref="GapFront"/>. Si cuelga
        /// pegada a un muro la separa un poco hacia el lado libre. Una vez al cargar (AmbientWind), no por frame.
        /// </summary>
        public void MeasureWall()
        {
            var filter = GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) return;
            Bounds b = filter.sharedMesh.bounds;
            float back = Probe(b, -1f, -b.min.z), front = Probe(b, 1f, b.max.z);
            // Pegada al muro de un lado y libre del otro: se la corre lo justo hacia el lado libre.
            float sepBack = ClothWallMath.Separation(back), sepFront = ClothWallMath.Separation(front);
            if (sepBack > 0f && front >= ClothWallMath.MinGap + sepBack) { Shift(sepBack); back += sepBack; front -= sepBack; }
            else if (sepFront > 0f && back >= ClothWallMath.MinGap + sepFront) { Shift(-sepFront); front += sepFront; back -= sepFront; }
            GapBack = ClothWallMath.Quantize(back);
            GapFront = ClothWallMath.Quantize(front);
        }

        private void Shift(float meters)
        {
            // Una tela hija de otra (el Glow del estandarte de campo) ya se mueve con su madre.
            if (transform.parent != null && transform.parent.GetComponentInParent<AmbientCloth>() != null) return;
            transform.position += transform.forward * meters;
            Separated = Mathf.Abs(meters);
        }

        /// <summary>Menor aire hacia <paramref name="dir"/> (-1 detras, +1 delante) sobre 9 puntos de la tela.</summary>
        private float Probe(Bounds b, float dir, float extent)
        {
            float gap = ClothWallMath.FreeGap;
            Vector3 normal = transform.forward * dir;
            for (int ix = 0; ix < 3; ix++)
            for (int iy = 0; iy < 3; iy++)
            {
                float x = Mathf.Lerp(b.min.x, b.max.x, 0.1f + 0.4f * ix);
                float y = Mathf.Lerp(b.max.y, b.min.y, 0.05f + 0.45f * iy);
                // El rayo arranca un poco del otro lado (Lead): si la tela ya estaba metida en el muro, igual lo encuentra (un rayo que nace
                // adentro de un collider no lo ve).
                Vector3 from = transform.TransformPoint(new Vector3(x, y, 0f)) - normal * Lead;
                int n = Physics.RaycastNonAlloc(from, normal, hits, ClothWallMath.Probe + Lead, ~0, QueryTriggerInteraction.Ignore);
                float nearest = float.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    Collider c = hits[i].collider;
                    if (c == null || c.attachedRigidbody != null || c.transform.IsChildOf(transform)) continue;
                    // Del tramo de adelanto solo cuenta lo que esta dentro del espesor de la tela (muro en que ya estaba metida), no lo que tiene enfrente.
                    if (hits[i].distance - Lead < -(extent * transform.lossyScale.z + 0.02f)) continue;
                    if (hits[i].distance - Lead < nearest) nearest = hits[i].distance - Lead;
                }
                gap = Mathf.Min(gap, ClothWallMath.Gap(nearest, extent * transform.lossyScale.z, nearest < float.MaxValue));
            }
            return gap;
        }
    }
}
