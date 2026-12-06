using UnityEngine;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Fractura simple: reemplaza el objeto por una grilla de bloques (n x n x n) con su material y color, que salen
    /// despedidos. Estilizado y barato; la fractura pre-calculada para mesas y paredes es la fase F2 de FISICAS_PLAN.
    /// Los bloques salen de <see cref="DebrisPool"/> (tope global, sin crear ni destruir objetos en el momento).
    /// </summary>
    public static class Shatter
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public static void Break(ElementReactive target, Vector3 impulseOrigin, float impulse)
        {
            var source = target.GetComponentInChildren<Renderer>();
            Transform t = source != null ? source.transform : target.transform;
            var filter = t.GetComponent<MeshFilter>();
            Bounds local = filter != null && filter.sharedMesh != null ? filter.sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.one);
            int n = target.Profile != null ? Mathf.Clamp(target.Profile.fragmentsPerAxis, 1, 4) : 2;

            Vector3 lossy = t.lossyScale;
            Vector3 piece = Vector3.Scale(local.size, lossy) / n;
            float mass = Mathf.Max(target.Mass / (n * n * n), 0.05f);
            Material material = source != null ? source.sharedMaterial : null;
            Color tint = target.Tint(material != null && material.HasProperty(BaseColorId) ? material.GetColor(BaseColorId) : Color.white);
            float reach = piece.magnitude * n * 2f;

            for (int x = 0; x < n; x++)
            for (int y = 0; y < n; y++)
            for (int z = 0; z < n; z++)
            {
                Vector3 cell = local.min + Vector3.Scale(local.size, new Vector3((x + 0.5f) / n, (y + 0.5f) / n, (z + 0.5f) / n));
                Rigidbody rb = DebrisPool.Spawn(t.TransformPoint(cell), t.rotation, piece * 0.96f, material, tint, mass);
                if (rb != null) rb.AddExplosionForce(impulse, impulseOrigin, reach, 0.3f, ForceMode.Impulse);
            }
            target.gameObject.SetActive(false);
        }

        /// <summary>Borra todos los fragmentos (reinicio del mundo, laboratorio).</summary>
        public static void ClearAll() => DebrisPool.ClearAll();
    }
}
