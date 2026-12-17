using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Net;

namespace SpellSimulator.World
{
    /// <summary>
    /// Exhibidor de un puesto del Archivo: cada hueco (<see cref="slots"/>) muestra un objeto REAL (pluma, frasco de tinta, sello) clonado de
    /// <see cref="template"/>, quieto y agarrable. Cuando el jugador se lo lleva (agarrado, guardado como cartucho o arrojado) el hueco repone
    /// otro igual. Los llevados cuentan para un tope (se borra el mas viejo que nadie sostenga). Sin allocations en Update.
    /// </summary>
    public class DisplayStock : MonoBehaviour, IQueuedSpawner
    {
        [SerializeField, Tooltip("Plantilla desactivada (sin Respawnable) que se clona en cada hueco.")]
        private GameObject template;
        [SerializeField] private Transform[] slots;
        [SerializeField, Tooltip("Segundos hasta reponer lo que se llevaron.")]
        private float refillDelay = 0.6f;
        [SerializeField, Tooltip("Distancia (m) del hueco a partir de la cual se considera llevado.")]
        private float takenDistance = 0.12f;
        [SerializeField, Tooltip("Tope de cosas sacadas de este exhibidor que siguen sueltas en el mundo.")]
        private int maxLoose = 16;

        private GameObject[] items;
        private float[] refillAt;
        private bool[] spawned;
        // auditoria-quickwins (#10): el hueco pidió su pieza a SpawnQueue y espera su cuadro (no se vuelve a pedir).
        private bool[] queued;
        private Rigidbody[] bodies;
        private readonly List<GameObject> loose = new List<GameObject>();

        /// <summary>Huecos del exhibidor (solo lectura): el corte de estructuras no los toca (fisica-romper1, StructureBreak).</summary>
        public System.Collections.Generic.IReadOnlyList<Transform> Slots => slots;

        public void Configure(GameObject template, Transform[] slots)
        {
            this.template = template;
            this.slots = slots;
        }

        private void Awake()
        {
            int n = slots != null ? slots.Length : 0;
            items = new GameObject[n];
            refillAt = new float[n];
            spawned = new bool[n];
            queued = new bool[n];
            bodies = new Rigidbody[n];
        }

        private void OnEnable() => Reactions.MagicWorld.WorldReset += OnWorldReset;
        private void OnDisable() => Reactions.MagicWorld.WorldReset -= OnWorldReset;

        /// <summary>
        /// Reinicio del mundo: el exhibidor vuelve a su estado inicial (una pieza nueva y quieta por hueco, nada suelto). Antes el reinicio
        /// sacaba la pieza del hueco (PhysicalCanvas.ResetToInitial la desemparenta y la vuelve dinamica), el hueco reponía otra en el mismo
        /// lugar, las dos se superponían y salían volando, y cada reinicio sumaba más (tanda 4 de PC2).
        /// </summary>
        private void OnWorldReset()
        {
            if (items == null) return;
            for (int i = 0; i < loose.Count; i++)
            {
                GameObject go = loose[i];
                if (go != null && !(go.TryGetComponent(out Holdable h) && h.IsHeld)) Destroy(go);
            }
            loose.Clear();
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] != null) Destroy(items[i]);
                items[i] = null;
                bodies[i] = null;
                spawned[i] = false;
                refillAt[i] = 0f; // se repone en el próximo Update, ya con la pieza vieja destruida
            }
        }

        private void Update()
        {
            if (template == null || slots == null) return;
            float sqrTaken = takenDistance * takenDistance;
            for (int i = 0; i < slots.Length; i++)
            {
                if (spawned[i])
                {
                    GameObject item = items[i];
                    if (item != null)
                    {
                        Transform t = item.transform;
                        bool away = t.parent != slots[i] || (t.position - slots[i].position).sqrMagnitude > sqrTaken;
                        if (!away)
                        {
                            // Quieta en el hueco: si algo le saco lo cinematico (el reinicio de PhysicalCanvas vuelve al estado de su Awake,
                            // que era dinamico), rebotaba en bucle contra la tienda y su SealTrigger llenaba el log (tanda 3 de PC2).
                            Rigidbody body = bodies[i];
                            if (body != null && !body.isKinematic)
                            {
                                body.linearVelocity = Vector3.zero;
                                body.angularVelocity = Vector3.zero;
                                body.isKinematic = true;
                                t.SetPositionAndRotation(slots[i].position, slots[i].rotation);
                            }
                            continue;
                        }
                        TrackLoose(item);
                    }
                    items[i] = null;
                    bodies[i] = null;
                    spawned[i] = false;
                    refillAt[i] = Time.time + refillDelay;
                }
                if (!queued[i] && Time.time >= refillAt[i])
                {
                    queued[i] = true;
                    SpawnQueue.Enqueue(this, i, slots[i].position);
                }
            }
        }

        /// <summary>Le toca al hueco <paramref name="i"/> (cola de spawn): crea la pieza si todavía falta.</summary>
        public void SpawnQueued(int i)
        {
            if (queued == null || i < 0 || i >= queued.Length) return;
            queued[i] = false;
            if (spawned[i] || template == null || slots[i] == null) return;
            Spawn(i);
        }

        private void Spawn(int i)
        {
            // tanda28 (KI-240): en una sala tambien se llenan los huecos. Antes no se sacaba nada en red y la tienda de plumas quedaba vacia;
            // cada jugador ve y agarra sus propias piezas (no se sincronizan, como las herramientas en la mano).
            GameObject go = Instantiate(template, slots[i].position, slots[i].rotation, slots[i]);
            go.name = template.name.Replace("Template", "Display");
            // El reinicio del mundo de las piezas lo maneja el exhibidor (OnWorldReset): sin Respawnable, RespawnAll no las saca del hueco.
            foreach (Respawnable r in go.GetComponentsInChildren<Respawnable>(true)) DestroyImmediate(r);
            go.SetActive(true);
            if (go.TryGetComponent(out Rigidbody body)) body.isKinematic = true; // quieto en el hueco hasta que se lo lleven
            bodies[i] = body;
            items[i] = go;
            spawned[i] = true;
        }

        private void TrackLoose(GameObject go)
        {
            for (int i = loose.Count - 1; i >= 0; i--)
            {
                if (loose[i] == null) loose.RemoveAt(i);
            }
            loose.Add(go);
            while (loose.Count > maxLoose)
            {
                int victim = -1;
                for (int i = 0; i < loose.Count; i++)
                {
                    GameObject item = loose[i];
                    if (item == null || !(item.TryGetComponent(out Holdable h) && h.IsHeld))
                    {
                        victim = i;
                        break;
                    }
                }
                if (victim < 0) break;
                if (loose[victim] != null) Destroy(loose[victim]);
                loose.RemoveAt(victim);
            }
        }
    }
}
