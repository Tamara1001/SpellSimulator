using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.Interfaces;
using SpellSimulator.Learning;
using SpellSimulator.Rendering;
using SpellSimulator.World.Map;

namespace SpellSimulator.World
{
    /// <summary>
    /// Resplandor de lo que hay que tocar en la torre-tutorial (Docs/INFORMACION_PLAN.md §E7, estilo A: contorno de tinta dorada que late).
    /// Se agrega solo a la <see cref="TowerTutorial"/> al cargar la escena (no toca la escena ni el diseño del tutorial). Junta una vez los
    /// objetos de la torre (plumas, tinteros, libros, papeles de ejercicio, diana, cajas de la pila, caballetes y la piedra de la puerta),
    /// les arma su propio contorno (<see cref="OutlineHighlight"/>, apagado) y, mientras el tutorial esta activo, prende los del paso actual
    /// del piso del jugador (<see cref="InteractHintRules"/>). Un solo latido compartido; sin allocations por cuadro.
    /// </summary>
    public sealed class InteractHint : MonoBehaviour
    {
        /// <summary>Distancia (m) maxima del tintero de la estacion RECARGAR a «Tutorial_Refill» (sesion tutoriales).</summary>
        private const float RefillInkwellRadius = 0.5f;
        private const float CheckPeriod = 0.2f;

        /// <summary>Piso forzado para el harness y las capturas (-1 = el del jugador).</summary>
        public static int DebugFloor = -1;

        private struct Entry
        {
            public GameObject Go;
            public HintKind Kind;
            public int Floor;
            public float BaseWidth;
            public OutlineHighlight Outline;
            public bool Used, Shown;
            /// <summary>Apagado porque el jugador lo esta apuntando: manda el contorno crema de AimOutline (sesion agarre).</summary>
            public bool AimHidden;
            public Vector3 Start;
            public TutorialExercise Exercise;
            public LibraryBook Book;
        }

        private TowerTutorial tutorial;
        private readonly List<Entry> entries = new List<Entry>(48);
        private readonly int[] total = new int[InteractHintRules.KindCount];
        private readonly int[] used = new int[InteractHintRules.KindCount];
        private TowerDoor door;
        private StoneDoor stoneDoor;
        private bool gathered, wasActive;
        private int floor = -1, step = -1;
        private float checkTimer;

        /// <summary>Cuantos objetos brillan ahora (harness).</summary>
        public int ShownCount { get; private set; }
        /// <summary>Paso actual del piso del jugador (-1: ninguno). Harness.</summary>
        public int CurrentStep => step;
        public int CurrentFloor => floor;

        public static InteractHint Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Attach()
        {
            var t = Object.FindFirstObjectByType<TowerTutorial>();
            if (t != null && t.GetComponent<InteractHint>() == null) t.gameObject.AddComponent<InteractHint>();
        }

        private void Awake()
        {
            Instance = this;
            tutorial = GetComponent<TowerTutorial>();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            PhysicalTool.PickedUp += OnToolPickedUp;
            PhysicalTool.Refilled += OnToolRefilled;
            LibraryBook.BookRead += OnBookRead;
        }

        private void OnDisable()
        {
            PhysicalTool.PickedUp -= OnToolPickedUp;
            PhysicalTool.Refilled -= OnToolRefilled;
            LibraryBook.BookRead -= OnBookRead;
        }

        private void Start() => Gather();

        // ------------------------------------------------------------ objetos

        /// <summary>Junta una vez los objetos de la torre y les arma el contorno (apagado). Lo puede llamar el harness.</summary>
        public void Gather()
        {
            if (gathered || tutorial == null) return;
            gathered = true;
            Transform t = tutorial.transform;
            foreach (var ex in t.GetComponentsInChildren<TutorialExercise>(true))
            {
                // RECARGAR y BORRAR son objetos vacios (solo el ejercicio): brilla el tintero del pedestal (o el pedestal) y el papel de borrar.
                if (ex.name == TowerTutorialNames.Refill) { Add(RefillGlowTarget(ex.transform), HintKind.Refill, ex); continue; }
                if (ex.name == TowerTutorialNames.Erase)
                {
                    var erasePaper = GameObject.Find(ex.name + "_Paper");
                    Add(erasePaper != null ? erasePaper : ex.gameObject, HintKind.Erase, ex);
                    continue;
                }
                if (ex.Mode == TutorialExercise.Kind.Hit) { Add(ex.gameObject, HintKind.Target, ex); continue; }
                // Papel del ejercicio; si no tiene (Exercise_Pin, el cubo fantasma), la malla «_Frame»; si tampoco, Add lo saltea (sin renderers).
                var paper = GameObject.Find(ex.name + TowerTutorialNames.PaperSuffix);
                if (paper == null) paper = GameObject.Find(ex.name + TowerTutorialNames.FrameSuffix);
                Add(paper != null ? paper : ex.gameObject, ex.Mode == TutorialExercise.Kind.Trace ? HintKind.Trace : HintKind.Paper, ex);
            }
            foreach (var tool in FindObjectsByType<PhysicalTool>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (tool.UsesInk) Add(tool.gameObject, HintKind.Tool);
            foreach (var well in FindObjectsByType<Inkwell>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) Add(well.gameObject, HintKind.Inkwell);
            foreach (var book in FindObjectsByType<LibraryBook>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) Add(book.gameObject, HintKind.Book, null, book);
            Transform props = t.Find(TowerTutorialNames.Props);
            if (props != null)
                for (int i = 0; i < props.childCount; i++)
                {
                    Transform c = props.GetChild(i);
                    if (IsCrateName(c.name)) Add(c.gameObject, HintKind.Crate);
                }
            // Cajas para tirar del piso 2 (sobre la alfombra de tiro; puede que no cuelguen de TutorialProps).
            foreach (string box in TowerTutorialNames.ThrowBoxes) AddNamed(box, HintKind.Crate);
            AddNamed(TowerTutorialNames.EaselEarth, HintKind.Easel);
            AddNamed(TowerTutorialNames.EaselDoor, HintKind.Easel);
            door = FindFirstObjectByType<TowerDoor>();
            var stoneDoorGo = GameObject.Find(TowerTutorialNames.StoneDoor);
            stoneDoor = stoneDoorGo != null ? stoneDoorGo.GetComponent<StoneDoor>() : null;
            Rearm();
        }

        /// <summary>Lo que brilla por la estacion RECARGAR: el tintero a menos de <see cref="RefillInkwellRadius"/> m, si no el pedestal, si no ella.</summary>
        private static GameObject RefillGlowTarget(Transform station)
        {
            Inkwell best = null;
            float bestSq = RefillInkwellRadius * RefillInkwellRadius;
            foreach (var well in FindObjectsByType<Inkwell>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                float d = (well.transform.position - station.position).sqrMagnitude;
                if (d <= bestSq) { bestSq = d; best = well; }
            }
            if (best != null) return best.gameObject;
            var pedestal = GameObject.Find(station.name + TowerTutorialNames.PedestalSuffix);
            return pedestal != null ? pedestal : station.gameObject;
        }

        /// <summary>Cajas de la pila y para tirar (las de la tanda tutoriales-torre2 y las viejas).</summary>
        public static bool IsCrateName(string name) =>
            name.StartsWith("TutorialCrate") || name.StartsWith("TutorialBox") || name.StartsWith("TutorialBarrel") || name.StartsWith(TowerTutorialNames.ThrowBoxPrefix);

        private void AddNamed(string name, HintKind kind)
        {
            var go = GameObject.Find(name);
            if (go != null) Add(go, kind);
        }

        private void Add(GameObject go, HintKind kind, TutorialExercise exercise = null, LibraryBook book = null)
        {
            Vector3 local = tutorial.transform.InverseTransformPoint(go.transform.position);
            if (!TutorialRules.InsideTower(local)) return;
            for (int i = 0; i < entries.Count; i++) if (entries[i].Go == go) return;
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            // contorno23: en hojas y lienzos (finos) el ancho por lado mayor quedaba como un marco grueso: se recorta.
            float width = AimOutlineMath.ThinCap(InteractHintRules.BaseWidth(Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z))), OutlineHighlight.PieceSize(go));
            // Contorno propio (si el objeto ya tiene el calido de libros y herramientas, este va aparte y no lo pisa).
            var outline = go.AddComponent<OutlineHighlight>();
            outline.SetStyle(width, InteractHintRules.GoldLow);
            outline.SetVisible(false);
            entries.Add(new Entry
            {
                Go = go, Kind = kind, Floor = TutorialRules.FloorOf(local.y), BaseWidth = width, Outline = outline,
                Start = go.transform.position, Exercise = exercise, Book = book,
            });
        }

        /// <summary>Todo sin usar (el tutorial arranca de nuevo); los libros ya leidos quedan usados.</summary>
        public void Rearm()
        {
            var state = Discovery.Instance != null ? Discovery.Instance.State : null;
            for (int i = 0; i < entries.Count; i++)
            {
                Entry e = entries[i];
                e.Used = e.Book != null && state != null && state.HasRead(e.Book.BookId);
                e.Start = e.Go != null ? e.Go.transform.position : e.Start;
                entries[i] = e;
            }
        }

        private void MarkUsed(GameObject go)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].Go != go) continue;
                Entry e = entries[i];
                e.Used = true;
                entries[i] = e;
            }
        }

        private void OnToolPickedUp(PhysicalTool tool) { if (tool != null) MarkUsed(tool.gameObject); }

        private void OnBookRead(LibraryBook book, int learned) { if (book != null) MarkUsed(book.gameObject); }

        /// <summary>Cargar una pluma cumple los tinteros del piso de esa pluma.</summary>
        private void OnToolRefilled(PhysicalTool tool)
        {
            if (tool == null || tool.Ink.IsEmpty || tutorial == null) return;
            int f = TutorialRules.FloorOf(tutorial.transform.InverseTransformPoint(tool.transform.position).y);
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].Kind != HintKind.Inkwell || entries[i].Floor != f) continue;
                Entry e = entries[i];
                e.Used = true;
                entries[i] = e;
            }
            MarkUsed(tool.gameObject);
        }

        /// <summary>Lo que se mide mirando el mundo (ejercicios, cajas, puertas).</summary>
        private void Poll()
        {
            bool doorOpen = door != null && !door.Locked;
            bool stoneDoorOpen = stoneDoor != null && !stoneDoor.Latched;   // pisos24: el atril 7 deja de brillar al destrabar la puerta con la piedra
            for (int i = 0; i < entries.Count; i++)
            {
                Entry e = entries[i];
                if (e.Used || e.Go == null) continue;
                switch (e.Kind)
                {
                    case HintKind.Paper:
                    case HintKind.Refill:
                    case HintKind.Erase:
                    case HintKind.Trace:
                    case HintKind.Target: e.Used = e.Exercise != null && e.Exercise.Done; break;
                    case HintKind.Crate: e.Used = (e.Go.transform.position - e.Start).sqrMagnitude > InteractHintRules.CrateMoved * InteractHintRules.CrateMoved; break;
                    case HintKind.Easel: e.Used = e.Floor == 0 ? doorOpen : stoneDoorOpen; break;
                }
                entries[i] = e;
            }
        }

        // ------------------------------------------------------------ cuadro

        private void Update()
        {
            if (!gathered || tutorial == null) return;
            bool active = tutorial.IsActive;
            if (active && !wasActive) Rearm();
            wasActive = active;

            checkTimer += Time.deltaTime;
            if (checkTimer >= CheckPeriod)
            {
                checkTimer = 0f;
                Refresh(active);
            }
            if (ShownCount == 0) return;
            float pulse = InteractHintRules.Pulse(Time.time);
            Color tint = InteractHintRules.Tint(pulse);
            // Lo que el jugador apunta lleva el contorno crema de AimOutline: el dorado se apaga ahi para no dibujar un borde doble.
            GameObject aimed = AimOutline.Current;
            for (int i = 0; i < entries.Count; i++)
            {
                Entry e = entries[i];
                if (!e.Shown || e.Outline == null || e.Go == null) continue;
                bool hide = InteractHintRules.SameObject(e.Go.transform, aimed != null ? aimed.transform : null);
                if (hide != e.AimHidden)
                {
                    e.AimHidden = hide;
                    e.Outline.SetVisible(!hide);
                    entries[i] = e;
                }
                if (!hide) e.Outline.SetStyle(InteractHintRules.Width(e.BaseWidth, pulse), tint);
            }
        }

        /// <summary>Recalcula el paso y quien brilla (cada <see cref="CheckPeriod"/> s). Publico para el harness.</summary>
        public void Refresh(bool active)
        {
            if (active) Poll();
            floor = DebugFloor >= 0 ? DebugFloor : PlayerFloor();
            for (int k = 0; k < total.Length; k++) total[k] = used[k] = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].Floor != floor || entries[i].Go == null) continue;
                total[(int)entries[i].Kind]++;
                if (entries[i].Used) used[(int)entries[i].Kind]++;
            }
            step = InteractHintRules.CurrentStep(floor, total, used);
            int shown = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                Entry e = entries[i];
                bool show = e.Go != null && e.Go.activeInHierarchy && InteractHintRules.Visible(active, floor, e.Floor, step, e.Kind, e.Used);
                if (!show) e.AimHidden = false;
                if (show != e.Shown && e.Outline != null) e.Outline.SetVisible(show && !e.AimHidden);
                e.Shown = show;
                if (show) shown++;
                entries[i] = e;
            }
            ShownCount = shown;
        }

        private int PlayerFloor()
        {
            IPlayerContext local = PlayerRegistry.Local;
            if (local == null || local.Root == null) return -1;
            Vector3 p = tutorial.transform.InverseTransformPoint(local.Root.position);
            return TutorialRules.InsideTower(p) ? TutorialRules.FloorOf(p.y) : -1;
        }

        /// <summary>Objetos que brillan ahora (harness y capturas). Llena la lista que le pasan.</summary>
        public void ShownObjects(List<GameObject> into)
        {
            into.Clear();
            for (int i = 0; i < entries.Count; i++) if (entries[i].Shown) into.Add(entries[i].Go);
        }
    }

    /// <summary>Nombres de la torre-tutorial que arma MapTutorial (Editor): copiados aca porque el runtime no ve el ensamblado del Editor.</summary>
    public static class TowerTutorialNames
    {
        public const string Props = "TutorialProps", StoneDoor = "TutorialStoneDoor";
        public const string EaselEarth = "Easel_Earth", EaselDoor = "Easel_Door";
        /// <summary>Estaciones RECARGAR y BORRAR del piso 1 (tanda tutoriales-torre; si no estan, esos pasos se saltean).</summary>
        public const string Refill = "Tutorial_Refill", Erase = "Tutorial_Erase", PedestalSuffix = "_Pedestal";
        /// <summary>Lo que brilla de un ejercicio: su papel o, si no tiene (Exercise_Pin), la malla del cubo fantasma.</summary>
        public const string PaperSuffix = "_Paper", FrameSuffix = "_Frame";
        public const string ThrowBoxPrefix = "Throw_Box_";
        public static readonly string[] ThrowBoxes = { "Throw_Box_A", "Throw_Box_B", "Throw_Box_C" };
    }
}
