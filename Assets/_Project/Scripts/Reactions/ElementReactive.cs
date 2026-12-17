using System;
using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Interfaces;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Objeto que reacciona a la magia segun su material: arde, se apaga, se moja, se carboniza y se rompe.
    /// MagicWorld le suma exposicion y lo avanza en cada tick; aca solo hay estado y aspecto.
    /// </summary>
    public class ElementReactive : MonoBehaviour, ISurfaceTint, IElementMatter
    {
        /// <summary>Todos los reactivos de la escena, activos o rotos (para el reinicio).</summary>
        public static readonly List<ElementReactive> All = new List<ElementReactive>();

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int BurnOriginId = Shader.PropertyToID("_BurnOrigin");
        private static readonly int BurnParamsId = Shader.PropertyToID("_BurnParams");
        private static readonly int EmberColorId = Shader.PropertyToID("_EmberColor");
        private static readonly int CharColorId = Shader.PropertyToID("_CharColor");

        [SerializeField] private MaterialProfile profile;
        [SerializeField, Tooltip("Pintar carbonizado/mojado en el renderer. Apagarlo si otro componente maneja el color (ej. SealFeedback en el papel).")]
        private bool tintRenderer = true;

        [SerializeField] private ReactiveState state = ReactiveState.Fresh;

        /// <summary>Se emite con cada cambio de fase (encendido, apagado, empapado, roto...).</summary>
        public event Action<ElementReactive, ReactionEvents> Reacted;
        /// <summary>Lo mismo para cualquier reactivo de la escena (audio, estadisticas).</summary>
        public static event Action<ElementReactive, ReactionEvents> AnyReacted;
        /// <summary>Red: llegó el estado del anfitrión (<see cref="NetApply"/>), sin eventos de fase. Lo usa FracturedProp para despertarse.</summary>
        public event Action<ElementReactive> StateApplied;

        public MaterialProfile Profile => profile;
        /// <summary>Lo que arde es fuego; si no, el elemento de su material.</summary>
        public Compiler.ElementType Element => state.Burning ? Compiler.ElementType.Fire : profile != null ? profile.element : Compiler.ElementType.None;
        public ReactiveState State => state;
        private bool crystallized;
        /// <summary>Cristalizado por el hechizo de cristal: no arde, no se moja ni se rompe mientras dure. Al soltarlo se repinta.</summary>
        public bool Crystallized
        {
            get => crystallized;
            set
            {
                crystallized = value;
                pending = default;
                if (value) return;
                // Crystallized devuelve el bloque que habia antes; si era vacio, que no quede un bloque vacio (SRP Batcher).
                if (!lookApplied && rend != null && rend.HasPropertyBlock())
                {
                    rend.GetPropertyBlock(block);
                    if (block.isEmpty) rend.SetPropertyBlock(null);
                }
                RefreshLook();
            }
        }
        public Bounds WorldBounds => rend != null ? rend.bounds : new Bounds(transform.position, Vector3.one * 0.5f);

        /// <summary>Time.time antes del cual no vuelve a soltar hojas (viento sobre un arbol).</summary>
        public float NextLeafShed { get; set; }

        private Vector3 burnOrigin;
        private bool hasBurnOrigin;
        /// <summary>Hay un foco de quemado anotado (para que <see cref="FracturedProp"/> se caiga desde ahi).</summary>
        public bool HasBurnOrigin => hasBurnOrigin;
        public Vector3 BurnOrigin => burnOrigin;
        private bool shaderBurn;

        /// <summary>
        /// Anota de donde viene el calor (hechizo o vecino que arde) mientras todavia no empezo a quemarse: el quemado
        /// progresivo avanza desde el punto del objeto mas cercano a esa fuente.
        /// </summary>
        public void NoteHeatSource(Vector3 from)
        {
            if (state.Burning || state.BurnProgress > 0.01f) return;
            burnOrigin = WorldBounds.ClosestPoint(from);
            hasBurnOrigin = true;
        }

        /// <summary>
        /// follaje18: el carbon se va de a poco (un arbol quemado que se recupera, <see cref="FoliageBurn"/>). Baja el quemado en
        /// <paramref name="amount"/> si no esta ardiendo ni roto; con el quemado progresivo el frente de carbon se achica hacia donde
        /// empezo. Solo el anfitrion (los clientes reciben el estado). Devuelve true si cambio algo.
        /// </summary>
        public bool FadeChar(float amount)
        {
            if (amount <= 0f || state.Burning || state.Broken || state.BurnProgress <= 0f) return false;
            state.BurnProgress = Mathf.Max(0f, state.BurnProgress - amount);
            if (state.BurnProgress <= 0f) hasBurnOrigin = false;
            QueueLook();
            return true;
        }

        private Exposure pending;
        private Renderer rend;
        private MaterialPropertyBlock block;
        private Color baseColor = Color.white;
        private ParticleSystem flames;
        private Rigidbody body;

        private void Awake()
        {
            rend = GetComponentInChildren<Renderer>();
            body = GetComponent<Rigidbody>();
            block = new MaterialPropertyBlock();
            if (rend != null && rend.sharedMaterial != null && rend.sharedMaterial.HasProperty(BaseColorId))
                baseColor = rend.sharedMaterial.GetColor(BaseColorId);
            shaderBurn = rend != null && rend.sharedMaterial != null && rend.sharedMaterial.HasProperty(BurnParamsId);
            All.Add(this);
            // Un estado inicial no fresco (carbonizado o mojado de fabrica) se pinta aunque nunca salga del reposo.
            QueueLook();
        }

        private void OnDestroy()
        {
            All.Remove(this);
            if (wantsFlames) Flaming.Remove(this);
        }

        /// <summary>Asigna el material (objetos creados en runtime, ej. rocas que emergen).</summary>
        public void SetProfile(MaterialProfile material)
        {
            profile = material;
            RefreshLook();
        }

        public void AddExposure(in Exposure exposure, float scale) { if (!crystallized) pending.Add(exposure, scale); }

        /// <summary>Avanza el estado con lo acumulado desde el ultimo tick. Lo llama MagicWorld.</summary>
        public ReactionEvents Tick(float dt)
        {
            if (profile == null || crystallized) { pending = default; return ReactionEvents.None; }
            // Quieto y sin exposicion: Step no cambiaria nada, ni el aspecto (opt-batcher, auditoria de CPU B1).
            if (pending.IsZero && ReactionModel.IsAtRest(state, profile.parameters)) return ReactionEvents.None;
            ReactionEvents events = ReactionModel.Step(ref state, profile.parameters, pending, dt, Core.DestructibleWorld.On);
            pending = default;
            if (events != ReactionEvents.None)
            {
                Reacted?.Invoke(this, events);
                AnyReacted?.Invoke(this, events);
            }
            QueueLook();
            return events;
        }

        // Repintado repartido (opt-batcher): el tick de MagicWorld encola y FlushLooks repinta unos pocos por cuadro hasta el
        // tick siguiente, en vez de todos en el mismo cuadro. El estado y los eventos siguen siendo inmediatos; solo el color llega
        // unos cuadros despues (menos de 1/15 s).
        private static readonly Queue<ElementReactive> LookQueue = new Queue<ElementReactive>(256);
        private static int lookBudget = MinLooksPerFrame;
        private const int MinLooksPerFrame = 8;
        private bool lookQueued;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLookQueue()
        {
            LookQueue.Clear();
            lookBudget = MinLooksPerFrame;
        }

        private void QueueLook()
        {
            if (lookQueued || !tintRenderer || rend == null) return;
            lookQueued = true;
            LookQueue.Enqueue(this);
        }

        /// <summary>MagicWorld, despues de su tick: reparte lo encolado en <paramref name="frames"/> cuadros.</summary>
        public static void SpreadLooks(int frames)
        {
            int n = LookQueue.Count;
            lookBudget = Mathf.Max(MinLooksPerFrame, (n + Mathf.Max(1, frames) - 1) / Mathf.Max(1, frames));
        }

        /// <summary>[Harness] Repinta ya todo lo encolado (para leer el aspecto justo despues de un Tick).</summary>
        public static void FlushAllLooks()
        {
            lookBudget = int.MaxValue;
            FlushLooks();
            lookBudget = MinLooksPerFrame;
        }

        /// <summary>Repinta hasta el presupuesto del cuadro. Lo llama MagicWorld en cada cuadro.</summary>
        public static void FlushLooks()
        {
            int n = Mathf.Min(lookBudget, LookQueue.Count);
            for (int i = 0; i < n; i++)
            {
                ElementReactive reactive = LookQueue.Dequeue();
                if (reactive == null) continue;
                reactive.lookQueued = false;
                reactive.RefreshLook();
            }
        }

        /// <summary>Color con carbon y humedad aplicados sobre un color base (lo usa SealFeedback para el papel).</summary>
        public Color Tint(Color color)
        {
            if (profile == null) return color;
            // Con quemado progresivo el carbon lo pinta el shader (desde el punto de impacto), no el tinte uniforme.
            if (!UsesShaderBurn) color = Color.Lerp(color, profile.charColor, state.BurnProgress * 0.9f);
            Color wet = color * (1f - profile.wetDarkening);
            wet.a = color.a;
            return Color.Lerp(color, wet, state.Wetness);
        }

        /// <summary>True si el carbon avanza en el shader (el material lo soporta y el perfil lo pide).</summary>
        private bool UsesShaderBurn => shaderBurn && profile != null && profile.progressiveBurn;

        /// <summary>Red: un cliente recibe del anfitrion el estado del objeto (no lo simula por su cuenta).</summary>
        public void NetApply(ReactiveState next, bool isCrystallized)
        {
            state = next;
            pending = default;
            if (crystallized != isCrystallized) { crystallized = isCrystallized; }
            RefreshLook();
            StateApplied?.Invoke(this);
        }

        /// <summary>Vuelve a su estado inicial (reinicio del mundo).</summary>
        public void ResetState()
        {
            state = ReactiveState.Fresh;
            pending = default;
            hasBurnOrigin = false;
            gameObject.SetActive(true);
            SetFlames(null, false);
            RefreshLook();
        }

        /// <summary>
        /// Prende o apaga las llamas visibles. MagicWorld pasa el look del fuego. Auditoría #13: con muchos objetos ardiendo solo los
        /// <see cref="FlameCapMath.Cap"/> más cercanos al jugador local las muestran (ver <see cref="RebalanceFlames"/>); el resto
        /// arde igual y se ve con el carbón y las brasas del shader.
        /// </summary>
        public void SetFlames(Output.ElementLook fireLook, bool on)
        {
            if (fireLook != null) flameLook = fireLook;
            if (!on)
            {
                if (wantsFlames) { wantsFlames = false; Flaming.Remove(this); }
                ShowFlames(false);
                return;
            }
            if (!wantsFlames)
            {
                wantsFlames = true;
                Flaming.Add(this);
                HookFlameRebalance();
            }
            // Hasta el próximo reparto: se muestra si ya se veía o si queda lugar (un fuego chico arranca sin esperar).
            if (flameShown || ShownFlameCount() < FlameCap) ShowFlames(true);
        }

        private void ShowFlames(bool show)
        {
            if (show && flames == null && flameLook != null) flames = BurnEffect.Create(transform, WorldBounds, flameLook);
            flameShown = show && flames != null;
            if (flames == null) return;
            if (show && !flames.isPlaying) flames.Play();
            else if (!show && flames.isPlaying) flames.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        // ---------------------------------------------------------------- tope de llamas visibles (auditoría #13)

        /// <summary>Los que arden ahora (con o sin llamas visibles). Alta y baja en SetFlames; se recorre cada 0,25 s.</summary>
        private static readonly List<ElementReactive> Flaming = new List<ElementReactive>(64);
        private static float[] flameScores = new float[64];
        private static bool[] flameChosen = new bool[64];
        private static float nextFlameRebalance;
        private static bool flameRebalanceHooked;
        private Output.ElementLook flameLook;
        private bool wantsFlames;
        private bool flameShown;

        /// <summary>Llamas visibles ahora (para medir y para el harness).</summary>
        public static int VisibleFlameCount => ShownFlameCount();

        /// <summary>Objetos ardiendo ahora, con o sin llamas visibles.</summary>
        public static int BurningCount => Flaming.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetFlameCap()
        {
            Flaming.Clear();
            nextFlameRebalance = 0f;
            flameRebalanceHooked = false;
        }

        private static int FlameCap => FlameCapMath.Disabled ? int.MaxValue : FlameCapMath.Cap(Player.PlatformDetector.IsVR);

        private static int ShownFlameCount()
        {
            int n = 0;
            for (int i = 0; i < Flaming.Count; i++)
                if (Flaming[i] != null && Flaming[i].flameShown) n++;
            return n;
        }

        private static void HookFlameRebalance()
        {
            if (flameRebalanceHooked) return;
            Rendering.FrameBudget.Ensure();
            Rendering.FrameBudget.FrameStarted += RebalanceFlames;
            flameRebalanceHooked = true;
        }

        /// <summary>
        /// Cada <see cref="FlameCapMath.RebalanceInterval"/> s reparte las llamas entre los que arden más cerca del jugador local
        /// (también en los clientes: es visual). No aloca salvo que se pase la capacidad de los arreglos (se agrandan una vez).
        /// </summary>
        private static void RebalanceFlames()
        {
            if (Flaming.Count == 0) return;
            float now = Time.unscaledTime;
            if (now < nextFlameRebalance) return;
            nextFlameRebalance = now + FlameCapMath.RebalanceInterval;

            var viewer = Core.PlayerRegistry.Local;
            if (viewer == null || viewer.Head == null) return;   // sin jugador local: queda el reparto que hay
            Vector3 eye = viewer.Head.position;

            for (int i = Flaming.Count - 1; i >= 0; i--)
                if (Flaming[i] == null) Flaming.RemoveAt(i);
            int count = Flaming.Count;
            if (flameScores.Length < count)
            {
                int size = Mathf.NextPowerOfTwo(count);
                flameScores = new float[size];
                flameChosen = new bool[size];
            }
            for (int i = 0; i < count; i++)
            {
                var r = Flaming[i];
                flameScores[i] = FlameCapMath.Score((r.WorldBounds.center - eye).sqrMagnitude, r.flameShown, r.isActiveAndEnabled);
            }
            FlameCapMath.SelectNearest(flameScores, count, FlameCap, flameChosen);
            // Primero se apagan las que salen y después se prenden las que entran.
            for (int i = 0; i < count; i++) if (!flameChosen[i] && Flaming[i].flameShown) Flaming[i].ShowFlames(false);
            for (int i = 0; i < count; i++) if (flameChosen[i] && !Flaming[i].flameShown) Flaming[i].ShowFlames(true);
        }

        // Lo ultimo que se escribio en el renderer (opt-batcher). Sin bloque propio el renderer queda con el material tal cual y
        // entra al SRP Batcher; con bloque (tenido, mojado o quemandose) sale, como antes.
        private const float LookColorEpsilon = 0.0015f;   // por debajo de un escalon de 8 bits (1/255)
        private const float LookFrontEpsilon = 0.0005f;
        private const float LookReachEpsilon = 0.005f;    // m
        private bool lookApplied;
        private Color lastTint;
        private Vector4 lastBurn;
        private Vector3 lastOrigin;

        private void RefreshLook()
        {
            if (!tintRenderer || rend == null || crystallized) return;
            Color tint = Tint(baseColor);
            bool burnLook = false;
            Vector4 burn = Vector4.zero;
            if (UsesShaderBurn)
            {
                float front = ElementPhysicsMath.BurnFront(state.BurnProgress);
                if (front > 0f)
                {
                    if (!hasBurnOrigin) { burnOrigin = WorldBounds.center; hasBurnOrigin = true; }
                    burn = new Vector4(front, ElementPhysicsMath.BurnReach(burnOrigin, WorldBounds), 0.25f, 0f);
                    burnLook = true;
                }
            }

            // Sin carbon, humedad ni frente de quemado el aspecto es el del material: sin MaterialPropertyBlock.
            if (!burnLook && tint == baseColor)
            {
                if (lookApplied)
                {
                    rend.SetPropertyBlock(null);
                    lookApplied = false;
                }
                return;
            }
            if (lookApplied && SameLook(tint, burnLook, burn)) return;

            rend.GetPropertyBlock(block);
            block.SetColor(BaseColorId, tint);
            if (UsesShaderBurn)
            {
                if (burnLook)
                {
                    block.SetVector(BurnOriginId, new Vector4(burnOrigin.x, burnOrigin.y, burnOrigin.z, 0f));
                    block.SetVector(BurnParamsId, burn);
                    block.SetColor(EmberColorId, profile.emberColor);
                    block.SetColor(CharColorId, profile.charColor);
                }
                else block.SetVector(BurnParamsId, Vector4.zero);
            }
            rend.SetPropertyBlock(block);
            lookApplied = true;
            lastTint = tint;
            lastBurn = burn;
            lastOrigin = burnOrigin;
        }

        private bool SameLook(Color tint, bool burnLook, Vector4 burn)
        {
            if (Mathf.Abs(tint.r - lastTint.r) > LookColorEpsilon || Mathf.Abs(tint.g - lastTint.g) > LookColorEpsilon
                || Mathf.Abs(tint.b - lastTint.b) > LookColorEpsilon || Mathf.Abs(tint.a - lastTint.a) > LookColorEpsilon) return false;
            if (!burnLook) return lastBurn.x <= 0f;
            return lastBurn.x > 0f && Mathf.Abs(burn.x - lastBurn.x) <= LookFrontEpsilon
                && Mathf.Abs(burn.y - lastBurn.y) <= LookReachEpsilon && burnOrigin == lastOrigin;
        }

        /// <summary>Masa para repartir entre fragmentos.</summary>
        public float Mass => body != null ? body.mass : 1f;
    }
}
