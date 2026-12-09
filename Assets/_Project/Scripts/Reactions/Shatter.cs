using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Fractura simple: reemplaza el objeto por una grilla de bloques (n x n x n) con su material y color, que salen
    /// despedidos. Estilizado y barato; la fractura pre-calculada para mesas y paredes es la fase F2 de FISICAS_PLAN.
    /// Los bloques salen de <see cref="DebrisPool"/> (tope global, sin crear ni destruir objetos en el momento).
    /// <para>opt-romper (auditoria de fisica, punto 3): en VR como mucho 3³ = 27 bloques, y se activan de a <see cref="ShatterMath.PiecesPerFrame"/>
    /// por frame (el primer grupo en el mismo frame de la rotura, el resto en los siguientes): una rotura de 64 bloques ya no cae en un solo frame.</para>
    /// </summary>
    public static class Shatter
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private struct Piece
        {
            public Vector3 Position, Size, ImpulseOrigin;
            public Quaternion Rotation;
            public Material Material;
            public Color Tint;
            public float Mass, Impulse, Reach;
        }

        // Bloques que esperan su frame (en orden). Se reusa: sin allocations despues de la primera rotura grande.
        private static readonly List<Piece> queue = new List<Piece>(128);
        private static int head;
        private static Runner runner;

        public static void Break(ElementReactive target, Vector3 impulseOrigin, float impulse)
        {
            var source = target.GetComponentInChildren<Renderer>();
            Transform t = source != null ? source.transform : target.transform;
            var filter = t.GetComponent<MeshFilter>();
            Bounds local = filter != null && filter.sharedMesh != null ? filter.sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.one);
            int n = ShatterMath.PerAxis(target.Profile != null, target.Profile != null ? target.Profile.fragmentsPerAxis : 0, PlatformDetector.IsVR);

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
                queue.Add(new Piece
                {
                    Position = t.TransformPoint(cell), Rotation = t.rotation, Size = piece * 0.96f, Material = material, Tint = tint,
                    Mass = mass, Impulse = impulse, ImpulseOrigin = impulseOrigin, Reach = reach,
                });
            }
            target.gameObject.SetActive(false);
            // El primer grupo sale ya (el objeto no desaparece sin nada en su lugar); el resto, en los frames siguientes.
            SpawnQueued(ShatterMath.PiecesPerFrame);
            if (head < queue.Count) EnsureRunner();
        }

        /// <summary>Saca hasta <paramref name="budget"/> bloques de la cola.</summary>
        private static void SpawnQueued(int budget)
        {
            while (budget > 0 && head < queue.Count)
            {
                Piece p = queue[head++];
                budget--;
                Rigidbody rb = DebrisPool.Spawn(p.Position, p.Rotation, p.Size, p.Material, p.Tint, p.Mass);
                if (rb != null) rb.AddExplosionForce(p.Impulse, p.ImpulseOrigin, p.Reach, 0.3f, ForceMode.Impulse);
            }
            if (head >= queue.Count) { queue.Clear(); head = 0; }
        }

        /// <summary>Bloques que todavia no salieron (harness).</summary>
        public static int Queued => queue.Count - head;

        private static void EnsureRunner()
        {
            if (!Application.isPlaying) { SpawnQueued(int.MaxValue); return; }   // fuera de Play (tests, editor): todo junto
            if (runner != null) return;
            var go = new GameObject("ShatterQueue");
            Object.DontDestroyOnLoad(go);
            runner = go.AddComponent<Runner>();
        }

        /// <summary>Borra todos los fragmentos y los que esperaban su frame (reinicio del mundo, laboratorio).</summary>
        public static void ClearAll()
        {
            queue.Clear();
            head = 0;
            DebrisPool.ClearAll();
        }

        /// <summary>Saca un grupo de bloques por frame mientras quede cola.</summary>
        private sealed class Runner : MonoBehaviour
        {
            private void Update()
            {
                if (head < queue.Count) SpawnQueued(ShatterMath.PiecesPerFrame);
            }
        }
    }
}
