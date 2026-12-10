using UnityEngine;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Colliders de los trozos del suelo hechos en el Build del mapa (optim27a, C1; los arma <c>SoftGroundBake</c>). Van en la escena
    /// <b>apagados</b>: en el editor sigue mandando el collider entero del suelo, que leen otros pasos del Build. Al cargar,
    /// <see cref="SoftGround"/> los prende y apaga el entero, en vez de crear y cocinar uno por trozo. Con «Prebake Collision Meshes»
    /// (PhysicsSettingsSetup) su colisión ya viene cocinada en el build.
    /// Si el suelo cambió y no se volvió a hacer el Build (otra malla u otro reparto), <see cref="Match"/> devuelve null y el suelo
    /// blando los arma en juego como antes.
    /// </summary>
    public sealed class SoftGroundColliders : MonoBehaviour
    {
        [SerializeField, Tooltip("Malla del suelo de la que salieron los trozos.")] private Mesh source;
        [SerializeField, Tooltip("Trozos por lado del reparto con que se hicieron.")] private int chunksPerSide;
        [SerializeField, Tooltip("Collider de cada trozo, por índice (vacío donde el trozo no tiene suelo).")] private MeshCollider[] chunks;
        [SerializeField, Tooltip("Índices (3 por triángulo) de cada trozo, para comprobar que el reparto es el mismo.")] private int[] indexCounts;

        public int Count => chunks != null ? chunks.Length : 0;

        /// <summary>Lo llama el Build del mapa.</summary>
        public void Set(Mesh sourceMesh, int perSide, MeshCollider[] colliders, int[] counts)
        {
            source = sourceMesh;
            chunksPerSide = perSide;
            chunks = colliders;
            indexCounts = counts;
        }

        /// <summary>
        /// Los colliders, si salieron de <paramref name="sourceMesh"/> con el mismo reparto (<paramref name="chunkCount"/> de
        /// <see cref="SoftGroundSplit.Split"/>); si no, null.
        /// </summary>
        public MeshCollider[] Match(Mesh sourceMesh, int[] chunkCount)
        {
            if (sourceMesh == null || source != sourceMesh || chunksPerSide != SoftGroundMath.ChunksPerSide) return null;
            if (chunks == null || indexCounts == null || chunkCount == null) return null;
            if (chunks.Length != chunkCount.Length || indexCounts.Length != chunkCount.Length) return null;
            for (int k = 0; k < chunkCount.Length; k++)
            {
                if (indexCounts[k] != chunkCount[k]) return null;
                if (chunkCount[k] > 0 && (chunks[k] == null || chunks[k].sharedMesh == null)) return null;
            }
            return chunks;
        }

        /// <summary>No sirven (otro reparto): quedan apagados para que no choquen dos veces.</summary>
        public void DisableAll()
        {
            if (chunks == null) return;
            for (int i = 0; i < chunks.Length; i++) if (chunks[i] != null) chunks[i].enabled = false;
        }
    }
}
