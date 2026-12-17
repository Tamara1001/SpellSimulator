using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Prop pre-fracturado (FISICAS_PLAN F2): las piezas (patas, cubierta, tablas) se arman en el editor
    /// (<c>FracturedPropSetup</c>) como hijas apagadas de <see cref="piecesRoot"/>, con su malla, collider y Rigidbody.
    /// Al romperse se apaga el original y se sueltan las piezas con impulso desde el golpe (en vez de los cubos de <see cref="Shatter"/>).
    /// Quemar por partes: al prenderse se cambia el original por las piezas quietas (se ven igual) y, a medida que avanza el quemado,
    /// se sueltan de a una empezando por las mas cercanas al foco. El reinicio del mundo deja todo como estaba.
    /// Tope global de piezas dinamicas (las mas viejas se congelan), que tambien respeta el tope comun de escombros
    /// (<see cref="DebrisPool.TotalWithPhysics"/>); una pieza quieta se congela y, suelta y congelada 20 s, se encoge y se apaga hasta el
    /// reinicio. Las sueltas van a la capa <see cref="DebrisLayer"/>. Sin Instantiate/Destroy ni GC por frame.
    /// </summary>
    [RequireComponent(typeof(ElementReactive))]
    public sealed class FracturedProp : MonoBehaviour
    {
        public static readonly List<FracturedProp> All = new List<FracturedProp>();

        private const float RestSpeedSqr = 0.02f;

        [SerializeField, Tooltip("Hijo apagado con las piezas pre-armadas.")] private Transform piecesRoot;
        [SerializeField, Tooltip("Mientras arde se cae por partes, empezando por el foco del fuego.")] private bool burnByParts = true;

        private ElementReactive reactive;
        private Renderer[] originals;
        private Collider[] originalColliders;
        private Rigidbody ownBody;
        private bool ownBodyWasKinematic;

        private Transform[] pieces;
        private Rigidbody[] bodies;
        private Renderer[] pieceRenderers;
        private Vector3[] homePositions;
        private Quaternion[] homeRotations;
        private float[] releaseTimes;
        private float[] resting;
        private float[] frozenFor;      // fase B: segundos que una pieza suelta lleva congelada (a los 20 s se encoge y se apaga)
        private Vector3[] homeScales;
        private int[] homeLayers;       // capa original (las sueltas van a DebrisLayer)
        private bool[] dynamic;
        private bool[] released;
        private int[] order;
        private float[] orderKey;
        private int releasedCount;
        private bool swapped;
        private MaterialPropertyBlock block;

        /// <summary>Tiene piezas para romperse (si no, se usa <see cref="Shatter"/>).</summary>
        public bool HasPieces => pieces != null && pieces.Length > 0;
        public int PieceCount => pieces != null ? pieces.Length : 0;
        /// <summary>Piezas sueltas (rotas o caidas al quemarse).</summary>
        public int ReleasedCount => releasedCount;
        /// <summary>Piezas con fisica en este momento, sumando todos los props (tope: <see cref="Capacity"/>).</summary>
        public static int DynamicCount { get; private set; }
        public static int Capacity => DebrisBudget.Capacity(PlatformDetector.IsVR) / 2;

        /// <summary>Suma de las masas de las piezas (para el viento).</summary>
        public float TotalMass { get; private set; }
        /// <summary>El viento fuerte lo desarma (los que tienen Rigidbody propio ya los empuja el viento entero).</summary>
        public bool WindLoosens => HasPieces && ownBody == null;

        private const float WindPieceSpeed = 3.5f;
        private const float WindMemory = 0.5f;
        private Vector3 windDirection;
        private float windTime = -10f;

        /// <summary>El viento lo esta empujando hacia <paramref name="direction"/>: si se rompe ahora, las piezas salen para ese lado.</summary>
        public void NoteWind(Vector3 direction)
        {
            windDirection = direction;
            windTime = Time.time;
        }

        /// <summary>Lo arma el editor: raiz de piezas y si se quema por partes.</summary>
        public void Configure(Transform root, bool byParts)
        {
            piecesRoot = root;
            burnByParts = byParts;
        }

        private void Awake()
        {
            reactive = GetComponent<ElementReactive>();
            ownBody = GetComponent<Rigidbody>();
            block = new MaterialPropertyBlock();
            CollectOriginals();
            CollectPieces();
            // auditoria-quickwins (#5): dormido (enabled = false, sin Update) hasta que arde o se rompe; despiertan el evento de fase del
            // reactivo, el estado que llega por red y Swap. Antes, ~37 Update por cuadro que salían en la segunda línea.
            if (reactive != null)
            {
                reactive.Reacted += OnReacted;
                reactive.StateApplied += OnStateApplied;
            }
        }

        private void OnReacted(ElementReactive source, ReactionEvents events)
        {
            if ((events & ReactionEvents.Ignited) != 0) Wake();
        }

        private void OnStateApplied(ElementReactive source)
        {
            if (source.State.Burning) Wake();
        }

        private void Wake()
        {
            if (!enabled) enabled = true;
        }

        /// <summary>Sin piezas sueltas ni fuego no hay nada que mirar. En un cliente no se duerme (el estado llega por red).</summary>
        private void Sleep()
        {
            if (!Net.NetCast.IsClientOnly) enabled = false;
        }

        private void OnEnable()
        {
            if (!All.Contains(this)) All.Add(this);
            MagicWorld.WorldReset += Restore;
        }

        private void OnDisable()
        {
            MagicWorld.WorldReset -= Restore;
        }

        private void OnDestroy()
        {
            All.Remove(this);
            if (reactive != null)
            {
                reactive.Reacted -= OnReacted;
                reactive.StateApplied -= OnStateApplied;
            }
            if (pieces == null) return;
            // Las piezas sueltas no son hijas: se van con el prop.
            for (int i = 0; i < pieces.Length; i++)
                if (released[i] && pieces[i] != null) Destroy(pieces[i].gameObject);
            for (int i = 0; i < pieces.Length; i++) if (dynamic[i]) DynamicCount--;
        }

        /// <summary>Solo el renderer y los colliders del propio objeto: los hijos (lienzos, libros) no se tocan.</summary>
        private void CollectOriginals()
        {
            originals = GetComponents<Renderer>();
            var cs = GetComponents<Collider>();
            int nc = 0;
            foreach (var c in cs) if (!c.isTrigger) nc++;
            originalColliders = new Collider[nc];
            nc = 0;
            foreach (var c in cs) if (!c.isTrigger) originalColliders[nc++] = c;
        }

        private void CollectPieces()
        {
            if (piecesRoot == null) return;
            int n = piecesRoot.childCount;
            pieces = new Transform[n];
            bodies = new Rigidbody[n];
            pieceRenderers = new Renderer[n];
            homePositions = new Vector3[n];
            homeRotations = new Quaternion[n];
            releaseTimes = new float[n];
            resting = new float[n];
            frozenFor = new float[n];
            homeScales = new Vector3[n];
            homeLayers = new int[n];
            dynamic = new bool[n];
            released = new bool[n];
            order = new int[n];
            orderKey = new float[n];
            for (int i = 0; i < n; i++)
            {
                Transform p = piecesRoot.GetChild(i);
                pieces[i] = p;
                bodies[i] = p.GetComponent<Rigidbody>();
                pieceRenderers[i] = p.GetComponent<Renderer>();
                homePositions[i] = p.localPosition;
                homeRotations[i] = p.localRotation;
                homeScales[i] = p.localScale;
                homeLayers[i] = p.gameObject.layer;
                if (bodies[i] != null) { bodies[i].isKinematic = true; TotalMass += bodies[i].mass; }
            }
            piecesRoot.gameObject.SetActive(false);
        }

        /// <summary>Se rompe: suelta todas las piezas que quedan, con impulso desde <paramref name="origin"/>.</summary>
        public void Break(Vector3 origin, float impulse)
        {
            if (!HasPieces) return;
            Swap();
            Bounds b = reactive.WorldBounds;
            float reach = Mathf.Max(b.extents.magnitude * 2f, 1f);
            bool windy = Time.time - windTime < WindMemory;
            for (int i = 0; i < pieces.Length; i++)
            {
                if (released[i]) continue;
                Release(i);
                if (bodies[i] == null) continue;
                bodies[i].AddExplosionForce(impulse / Mathf.Max(1, pieces.Length), origin, reach, 0.3f, ForceMode.Impulse);
                if (windy) bodies[i].AddForce(windDirection * WindPieceSpeed, ForceMode.VelocityChange);
            }
        }

        /// <summary>Cambia el original por las piezas quietas (se ven igual). Las piezas siguen siendo hijas hasta soltarse.</summary>
        private void Swap()
        {
            if (swapped) return;
            swapped = true;
            Wake();
            for (int i = 0; i < originals.Length; i++) if (originals[i] != null) originals[i].enabled = false;
            for (int i = 0; i < originalColliders.Length; i++) if (originalColliders[i] != null) originalColliders[i].enabled = false;
            if (ownBody != null)
            {
                World.FarFreeze.Thaw(ownBody);   // optim27a (F1): el original es el de antes de congelarlo por lejanía
                ownBodyWasKinematic = ownBody.isKinematic;
                ownBody.isKinematic = true;
            }
            piecesRoot.gameObject.SetActive(true);
            CopyLook();
            SortByBurnOrigin();
        }

        private void Release(int i)
        {
            if (released[i]) return;
            released[i] = true;
            releasedCount++;
            pieces[i].SetParent(null, true);
            DebrisLayer.Assign(pieces[i].gameObject); // fase B: suelta no choca con lienzos, herramientas ni el cuerpo visual
            frozenFor[i] = 0f;
            if (bodies[i] == null) return;
            // Tope propio y tope global de escombros (pool + props + rocas): si no hay lugar se congela la pieza mas vieja.
            if (DynamicCount >= Capacity || DebrisBudget.MustRecycle(DynamicCount, DebrisPool.TotalWithPhysics, DebrisPool.GlobalCapacity))
                FreezeOldest();
            bodies[i].isKinematic = false;
            bodies[i].WakeUp();
            dynamic[i] = true;
            DynamicCount++;
            releaseTimes[i] = Time.time;
            resting[i] = 0f;
        }

        private void Freeze(int i)
        {
            if (!dynamic[i]) return;
            dynamic[i] = false;
            DynamicCount--;
            bodies[i].isKinematic = true;
        }

        /// <summary>Congela la pieza dinamica mas vieja de todos los props (tope global).</summary>
        private static void FreezeOldest()
        {
            FracturedProp best = null;
            int bestIndex = -1;
            float bestTime = float.MaxValue;
            for (int p = 0; p < All.Count; p++)
            {
                var prop = All[p];
                if (prop == null || !prop.HasPieces) continue;
                int i = FractureMath.OldestDynamic(prop.releaseTimes, prop.dynamic, prop.pieces.Length);
                if (i >= 0 && prop.releaseTimes[i] < bestTime) { best = prop; bestIndex = i; bestTime = prop.releaseTimes[i]; }
            }
            if (best != null) best.Freeze(bestIndex);
        }

        /// <summary>Orden de caida al quemar: primero lo mas cercano al foco (o al centro, si no hay foco).</summary>
        private void SortByBurnOrigin()
        {
            Vector3 focus = reactive.HasBurnOrigin ? reactive.BurnOrigin : reactive.WorldBounds.center;
            for (int i = 0; i < pieces.Length; i++)
            {
                order[i] = i;
                orderKey[i] = (pieces[i].position - focus).sqrMagnitude;
            }
            for (int i = 1; i < order.Length; i++)
            {
                int v = order[i];
                float k = orderKey[v];
                int j = i - 1;
                while (j >= 0 && orderKey[order[j]] > k) { order[j + 1] = order[j]; j--; }
                order[j + 1] = v;
            }
        }

        /// <summary>Las piezas llevan el mismo color/quemado que el original (MaterialPropertyBlock).</summary>
        private void CopyLook()
        {
            if (originals.Length == 0 || originals[0] == null) return;
            originals[0].GetPropertyBlock(block);
            for (int i = 0; i < pieceRenderers.Length; i++) if (pieceRenderers[i] != null) pieceRenderers[i].SetPropertyBlock(block);
        }

        private void Update()
        {
            if (!HasPieces) { Sleep(); return; }
            ReactiveState s = reactive.State;
            // destruible22: con el mundo no destruible arde entero, sin soltar piezas (las ya sueltas quedan hasta el reinicio).
            if (burnByParts && s.Burning && !s.Broken && Core.DestructibleWorld.On)
            {
                Swap();
                int target = FractureMath.ReleasedCount(s.BurnProgress, pieces.Length);
                // Nunca se cae la ultima pieza por quemarse: eso lo decide la rotura (o el material, si se consume).
                if (target >= pieces.Length) target = pieces.Length - 1;
                for (int k = 0; k < pieces.Length && releasedCount < target; k++) Release(order[k]);
            }
            if (!swapped)
            {
                if (!s.Burning) Sleep();
                return;
            }
            if (!s.Broken) CopyLook();
            float dt = Time.deltaTime;
            for (int i = 0; i < pieces.Length; i++)
            {
                Rigidbody rb = bodies[i];
                if (dynamic[i])
                {
                    resting[i] = rb.IsSleeping() || rb.linearVelocity.sqrMagnitude < RestSpeedSqr ? resting[i] + dt : 0f;
                    if (resting[i] >= DebrisBudget.RestSeconds) Freeze(i);
                    continue;
                }
                // Fase B: la pieza suelta y congelada se encoge a los 20 s y se apaga (vuelve con el reinicio del mundo). La que alguien
                // agarra o volvio a tener fisica no cuenta.
                if (!released[i] || rb == null || pieces[i] == null || !pieces[i].gameObject.activeSelf) continue;
                if (!rb.isKinematic || PlayerHeld.IsHeld(pieces[i]) || PlayerHeld.IsHeldByMover(rb))
                {
                    if (frozenFor[i] > DebrisBudget.FrozenPieceSeconds) pieces[i].localScale = homeScales[i];
                    frozenFor[i] = 0f;
                    continue;
                }
                frozenFor[i] += dt;
                if (frozenFor[i] < DebrisBudget.FrozenPieceSeconds) continue;
                if (DebrisBudget.FrozenPieceGone(frozenFor[i])) pieces[i].gameObject.SetActive(false);
                else pieces[i].localScale = homeScales[i] * DebrisBudget.FrozenPieceScale(frozenFor[i]);
            }
        }

        /// <summary>Reinicio del mundo: piezas a su lugar y apagadas, original visible.</summary>
        public void Restore()
        {
            if (!HasPieces || !swapped) return;
            for (int i = 0; i < pieces.Length; i++)
            {
                if (pieces[i] == null) continue;
                Freeze(i);
                if (bodies[i] != null) { bodies[i].linearVelocity = Vector3.zero; bodies[i].angularVelocity = Vector3.zero; bodies[i].isKinematic = true; }
                pieces[i].SetParent(piecesRoot, false);
                pieces[i].SetLocalPositionAndRotation(homePositions[i], homeRotations[i]);
                pieces[i].localScale = homeScales[i];
                pieces[i].gameObject.layer = homeLayers[i];
                if (!pieces[i].gameObject.activeSelf) pieces[i].gameObject.SetActive(true);
                frozenFor[i] = 0f;
                released[i] = false;
            }
            releasedCount = 0;
            swapped = false;
            piecesRoot.gameObject.SetActive(false);
            for (int i = 0; i < originals.Length; i++) if (originals[i] != null) originals[i].enabled = true;
            for (int i = 0; i < originalColliders.Length; i++) if (originalColliders[i] != null) originalColliders[i].enabled = true;
            if (ownBody != null) ownBody.isKinematic = ownBodyWasKinematic;
        }
    }
}
