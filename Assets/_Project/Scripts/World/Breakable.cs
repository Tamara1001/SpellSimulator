using System.Collections.Generic;
using Unity.Jobs;
using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Estructura fija (pared de la torre, cabana, muro de piedra...) que la tierra con el signo Crush puede romper (<see cref="MeshBreaker"/>).
    /// Al primer corte se arma una copia de la malla (hija "Corte", sin batching estatico) con su propio MeshCollider y se apagan el renderer y los
    /// colliders originales; los cortes siguientes sacan mas triangulos de esa copia. <see cref="Restore"/> lo deja como estaba (reinicio del mundo).
    /// El marcado lo hacen los constructores del mapa (editor); no se puede romper lo que lleva <see cref="Indestructible"/> (libros, portales).
    /// Lo caro de un corte es volver a cocinar el MeshCollider: con <see cref="DeferColliderBake"/> se cocina en un hilo de trabajo y se asigna
    /// en un frame siguiente (FISICAS_PLAN F0, «repartir el corte en frames»).
    /// </summary>
    public sealed class Breakable : MonoBehaviour
    {
        public static readonly List<Breakable> All = new List<Breakable>();

        /// <summary>
        /// Si es <c>true</c> (por defecto desde opt-romper, A10 de la auditoria de fisica), el collider del corte se cocina en un job
        /// (<c>Physics.BakeMesh</c>) y se asigna cuando termina; el frame del corte solo paga sacar triangulos. Los cocinados van en cola:
        /// como mucho UNO nuevo y UNA asignacion por frame entre todos los rompibles, y varios cortes seguidos al mismo rompible se juntan
        /// en un solo cocinado. Mientras tanto el collider viejo sigue activo (el hueco tarda unos frames en dejar pasar). Apagado: todo en
        /// el mismo frame, como antes.
        /// </summary>
        public static bool DeferColliderBake = true;

        [SerializeField, Tooltip("Solo se corta lo que se ve: sin collider del corte ni recocinado (cascara de la torre y techo, fisica-romper2). La colision queda en los colliders que ya tenia.")]
        private bool visualOnly;

        /// <summary>Solo se corta la malla visible: los colliders no cambian y no se cocina nada (fisica-romper2).</summary>
        public bool VisualOnly { get => visualOnly; set => visualOnly = value; }

        private MeshFilter filter;
        private MeshRenderer sourceRenderer;
        private Mesh cutMesh;
        private GameObject cutView;
        private MeshCollider cutCollider;
        private readonly List<Collider> disabled = new List<Collider>();
        private readonly List<int> kept = new List<int>();
        private Vector3[] worldVertices;
        private bool broken;
        private bool collidersSwapped;
        private bool bakePending;
        // opt-romper: hay que cocinar el collider con el ultimo corte, pero todavia no se lanzo el job (espera su turno en BakeRunner).
        private bool bakeQueued;
        private JobHandle bakeHandle;

        public bool IsBroken => broken;
        /// <summary>Time.time del ultimo corte (para <see cref="Regrowth"/>).</summary>
        public float LastCutTime { get; private set; }
        /// <summary>Caja que cubre todos los cortes desde que se rompio.</summary>
        public Bounds CutZone { get; private set; }
        public Bounds Bounds => sourceRenderer != null ? sourceRenderer.bounds : new Bounds(transform.position, Vector3.zero);
        /// <summary>Hay un collider esperando turno o cocinandose en un job (solo con <see cref="DeferColliderBake"/>).</summary>
        public bool BakePending => bakePending || bakeQueued;

        private void OnEnable() => All.Add(this);

        private void OnDisable()
        {
            All.Remove(this);
            FinishBake(true);
            bakeQueued = false;
        }

        private void Awake()
        {
            filter = GetComponent<MeshFilter>();
            sourceRenderer = GetComponent<MeshRenderer>();
        }

        /// <summary>Saca los triangulos dentro de la esfera. Devuelve cuantos se sacaron (0 si no tocaba nada o la malla no se puede leer).</summary>
        public int Cut(Vector3 center, float radius, IList<Vector3> protectedPoints, float protectedRadius, List<Vector3> removedCentroids, int maxCentroids)
        {
            if (filter == null || filter.sharedMesh == null || sourceRenderer == null) return 0;
            if (!broken && !filter.sharedMesh.isReadable)
            {
                Debug.LogWarning($"[Romper] {name}: la malla no es legible, no se puede cortar.");
                return 0;
            }
            if (!broken) Begin();
            // La malla no se puede tocar mientras un job la cocina.
            FinishBake(true);

            Matrix4x4 toWorld = cutView.transform.localToWorldMatrix;
            Vector3[] local = cutMesh.vertices;
            if (worldVertices == null || worldVertices.Length != local.Length) worldVertices = new Vector3[local.Length];
            for (int i = 0; i < local.Length; i++) worldVertices[i] = toWorld.MultiplyPoint3x4(local[i]);

            int removedTotal = 0;
            for (int s = 0; s < cutMesh.subMeshCount; s++)
            {
                int[] tris = cutMesh.GetTriangles(s);
                int removed = MeshCut.Select(worldVertices, tris, center, radius, protectedPoints, protectedRadius, kept, removedCentroids, maxCentroids);
                if (removed == 0) continue;
                cutMesh.SetTriangles(kept, s);
                removedTotal += removed;
            }
            if (removedTotal > 0)
            {
                var sphere = new Bounds(center, Vector3.one * (radius * 2f));
                if (LastCutTime <= 0f || CutZone.size == Vector3.zero) CutZone = sphere;
                else { Bounds zone = CutZone; zone.Encapsulate(sphere); CutZone = zone; }
                LastCutTime = Time.time;
                Regrowth.Ensure();
                cutMesh.RecalculateBounds();
                if (visualOnly) { }   // lo que choca no cambia
                else if (DeferColliderBake && HasTriangles(cutMesh)) QueueBake();
                else ApplyColliderMesh(); // vuelve a cocinar el collider con el hueco en este frame
            }
            return removedTotal;
        }

        /// <summary>Asigna la malla cortada al collider (si ya se cocino en un job, Unity reusa ese resultado) y apaga los colliders originales.</summary>
        private void ApplyColliderMesh()
        {
            cutCollider.sharedMesh = null;
            // Si el corte se llevo todo (piezas chicas, p. ej. el bloque de practica del Archivo), no queda nada que cocinar.
            if (HasTriangles(cutMesh)) cutCollider.sharedMesh = cutMesh;
            if (!collidersSwapped) DisableOwnColliders();
        }

        private struct BakeJob : IJob
        {
            public EntityId MeshId;
            public MeshColliderCookingOptions Options;

            public void Execute() => Physics.BakeMesh(MeshId, false, Options);
        }

        /// <summary>Pide un cocinado con la malla actual: lo lanza <see cref="BakeRunner"/> cuando le toca (uno por frame).</summary>
        private void QueueBake()
        {
            bakeQueued = true;
            BakeRunner.Track(this);
        }

        /// <summary>Lanza el job del cocinado que estaba en cola (lo llama BakeRunner, de a uno por frame).</summary>
        private void StartQueuedBake()
        {
            bakeQueued = false;
            if (!broken || cutMesh == null || cutCollider == null) return;
            if (!HasTriangles(cutMesh)) { ApplyColliderMesh(); return; }
            bakeHandle = new BakeJob { MeshId = cutMesh.GetEntityId(), Options = cutCollider.cookingOptions }.Schedule();
            JobHandle.ScheduleBatchedJobs();
            bakePending = true;
        }

        /// <summary>
        /// Termina el cocinado pendiente. Con <paramref name="force"/> espera al job; sin el, solo si ya termino.
        /// Devuelve <c>true</c> si no queda nada pendiente.
        /// </summary>
        internal bool FinishBake(bool force)
        {
            if (!bakePending) return true;
            if (!force && !bakeHandle.IsCompleted) return false;
            bakeHandle.Complete();
            bakePending = false;
            if (cutMesh == null || cutCollider == null) return true;
            long probe = Reactions.PhysicsProbe.Begin();
            ApplyColliderMesh();
            Reactions.PhysicsProbe.End(Reactions.PhysicsProbe.Kind.ColliderAssign, probe, 0);
            return true;
        }

        /// <summary>
        /// Revisa una vez por frame los cocinados (solo existe si alguna vez se uso <see cref="DeferColliderBake"/>). opt-romper: en cada frame
        /// asigna como mucho UN collider ya cocinado y lanza como mucho UN cocinado nuevo, en el orden en que se rompieron.
        /// </summary>
        private sealed class BakeRunner : MonoBehaviour
        {
            private static readonly List<Breakable> pending = new List<Breakable>();
            private static BakeRunner instance;

            public static void Track(Breakable b)
            {
                if (!pending.Contains(b)) pending.Add(b);
                if (instance != null) return;
                var go = new GameObject("BreakableBake");
                if (Application.isPlaying) DontDestroyOnLoad(go);
                instance = go.AddComponent<BakeRunner>();
            }

            private void LateUpdate()
            {
                bool assigned = false, started = false;
                int i = 0;
                while (i < pending.Count)
                {
                    Breakable b = pending[i];
                    if (b == null) { pending.RemoveAt(i); continue; }
                    if (b.bakePending) { if (!assigned && b.FinishBake(false)) assigned = true; }
                    else if (b.bakeQueued && !started) { b.StartQueuedBake(); started = true; }
                    if (!b.bakePending && !b.bakeQueued) { pending.RemoveAt(i); continue; }
                    i++;
                }
            }
        }

        private static bool HasTriangles(Mesh mesh)
        {
            for (int s = 0; s < mesh.subMeshCount; s++)
                if (mesh.GetIndexCount(s) > 0) return true;
            return false;
        }

        private void Begin()
        {
            broken = true;
            cutMesh = Instantiate(filter.sharedMesh);
            cutMesh.name = filter.sharedMesh.name + "_Corte";
            cutView = new GameObject("Corte");
            cutView.transform.SetParent(transform, false);
            cutView.layer = gameObject.layer;
            cutView.AddComponent<MeshFilter>().sharedMesh = cutMesh;
            var view = cutView.AddComponent<MeshRenderer>();
            view.sharedMaterials = sourceRenderer.sharedMaterials;
            // El collider se cocina recien con el hueco (ApplyColliderMesh): cocinar aca la malla entera era pagar dos veces el primer corte.
            // Hasta entonces siguen los colliders originales.
            if (!visualOnly) cutCollider = cutView.AddComponent<MeshCollider>();
            sourceRenderer.enabled = false;
        }

        /// <summary>Lo que se ve es lo que choca: se apagan los colliders propios (no los de libros, portales ni cuerpos sueltos).</summary>
        private void DisableOwnColliders()
        {
            collidersSwapped = true;
            foreach (Collider c in GetComponentsInChildren<Collider>(true))
            {
                if (c == cutCollider || !c.enabled || c.isTrigger) continue;
                if (c.attachedRigidbody != null && c.attachedRigidbody.gameObject != gameObject) continue;
                if (c.GetComponentInParent<Indestructible>() != null) continue;
                if (c.GetComponentInParent<Breakable>() != this) continue;
                // Solo los colliders propios de la estructura (en su raiz o hijos "...Collider"), no los de cofres, tableros ni otros objetos.
                if (c.gameObject != gameObject && !c.gameObject.name.EndsWith("Collider")) continue;
                c.enabled = false;
                disabled.Add(c);
            }
        }

        /// <summary>Vuelve a la malla y los colliders originales.</summary>
        public void Restore()
        {
            if (!broken) return;
            FinishBake(true);
            bakeQueued = false;
            broken = false;
            collidersSwapped = false;
            CutZone = default;
            if (cutView != null) Destroy(cutView);
            if (cutMesh != null) Destroy(cutMesh);
            cutView = null;
            cutMesh = null;
            cutCollider = null;
            if (sourceRenderer != null) sourceRenderer.enabled = true;
            foreach (Collider c in disabled) if (c != null) c.enabled = true;
            disabled.Clear();
        }
    }

    /// <summary>Marca lo que ningun hechizo puede destruir ni dejar sin apoyo cerca: libros de los tutoriales, portales y sus placas.</summary>
    public sealed class Indestructible : MonoBehaviour
    {
        public static readonly List<Indestructible> All = new List<Indestructible>();

        private void OnEnable() => All.Add(this);

        private void OnDisable() => All.Remove(this);
    }
}
