using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Compiler;
using SpellSimulator.Core;
using SpellSimulator.DebugTools;
using SpellSimulator.Glyphs;
using SpellSimulator.Output;
using SpellSimulator.Parsing;
using SpellSimulator.Recognition;

namespace SpellSimulator.Casting
{
    /// <summary>
    /// Firma barata de lo dibujado en un lienzo: revision de la sesion, cantidad de trazos y de puntos, y el espacio isotropico.
    /// Si dos firmas son iguales, una lectura del sello hecha con la primera sigue valiendo (A1: la carga lee una vez y el
    /// lanzamiento reutiliza esa lectura). La revision sube con cada cambio por la API; los puntos cubren un trazo que crece
    /// sin pasar por ella.
    /// </summary>
    public readonly struct SealReadStamp : System.IEquatable<SealReadStamp>
    {
        public readonly int Revision;
        public readonly int Strokes;
        public readonly int Points;
        public readonly Vector2 Isotropic;

        public SealReadStamp(int revision, int strokes, int points, Vector2 isotropic)
        {
            Revision = revision; Strokes = strokes; Points = points; Isotropic = isotropic;
        }

        public static SealReadStamp Of(DrawingSession session, Vector2 isotropic)
        {
            if (session == null) return new SealReadStamp(-1, 0, 0, isotropic);
            int points = 0;
            for (int i = 0; i < session.Strokes.Count; i++) points += session.Strokes[i].Points.Count;
            return new SealReadStamp(session.Revision, session.Strokes.Count, points, isotropic);
        }

        public bool Equals(SealReadStamp other) =>
            Revision == other.Revision && Strokes == other.Strokes && Points == other.Points && Isotropic == other.Isotropic;

        public override bool Equals(object obj) => obj is SealReadStamp other && Equals(other);

        public override int GetHashCode() => System.HashCode.Combine(Revision, Strokes, Points, Isotropic);
    }

    /// <summary>
    /// Unico punto de entrada para lanzar un hechizo desde un lienzo. Orquesta el pipeline:
    /// limpiar -> parsear (anillo, candidatos) -> reconocer (ONNX) -> armar GlyphAST -> compilar -> salida.
    /// Cada etapa es logica pura salvo el reconocedor y la salida.
    /// </summary>
    public class SpellCaster : MonoBehaviour
    {
        [Header("Dependencias")]
        [SerializeField] private SentisGlyphClassifier classifier;
        [SerializeField] private GlyphDictionaryAsset dictionary;
        [SerializeField] private SpellOutputController output;

        [Header("Limpieza de trazos")]
        [SerializeField, Range(0.001f, 0.05f), Tooltip("Tolerancia de Douglas-Peucker. Mayor = mas simplificado.")]
        private float simplificationTolerance = StrokeCleaner.DefaultTolerance;
        [SerializeField, Range(1, 10), Tooltip("Resolucion del Catmull-Rom. Mayor = curvas mas suaves.")]
        private int splineResolution = StrokeCleaner.DefaultSplineResolution;

        [Header("Retardo de lanzamiento")]
        [SerializeField, Tooltip("Los sellos sin disparador cargan 0,5-2 s (segun el tamano del anillo) antes de lanzarse.")]
        private bool castDelayEnabled = true;
        [SerializeField, Tooltip("La lectura que arranca la carga corre en un hilo de fondo (sin trabar el cuadro); la carga empieza al terminar. " +
                 "Apagado (o con -lectura-sincronica) se lee en el hilo principal, como antes.")]
        private bool backgroundRead = true;

        [Header("Pruebas")]
        [SerializeField, Tooltip("Guarda cada sello lanzado en persistentDataPath/Sellos para reproducirlo como fixture. Solo en el Editor y en builds de desarrollo.")]
        private bool recordSeals = true;

        /// <summary>Ultimo hechizo compilado (valido o no). Util para UI y tests.</summary>
        public SpellIR LastSpell { get; private set; }

        /// <summary>
        /// Lo dibujado en el ultimo sello simple que se lanzo bien (trazos en UV, centro del anillo, tamano del lienzo): lo que el grimorio guarda como hechizo
        /// propio. Null si todavia no se lanzo ninguno (los sellos compuestos no se guardan).
        /// </summary>
        public CastSnapshot LastCast { get; private set; }

        /// <summary>Diccionario de glifos (con las plantillas de cada sigilo y signo); null si falta asignarlo. Lo usan las pruebas para dibujar sellos.</summary>
        public SpellSimulator.Glyphs.GlyphDictionary Glyphs => dictionary != null ? dictionary.Dictionary : null;

        /// <summary>
        /// Se emite tras cada cast con la lectura completa (AST) ademas del hechizo: para overlays sobre el papel y
        /// herramientas de aprendizaje. Para reaccionar al hechizo en si, usar SpellCompiled.
        /// </summary>
        public event System.Action<GlyphAST, SpellIR, DrawingCanvas> SealAnalyzed;

        /// <summary>Se emite tras cada cast con el resultado compilado.</summary>
        public event System.Action<SpellIR, DrawingCanvas> SpellCompiled;

        /// <summary>Se emite cuando cambia la fase de un sello (para feedback en el lienzo, hapticos, sonido).</summary>
        public event System.Action<DrawingCanvas, SealPhase> SealPhaseChanged;

        /// <summary>
        /// Se emite al terminar de reevaluar un lienzo (trazo terminado, borrado o deshacer). Lo escucha
        /// CanvasJoinSystem para mantener la lista de mitades candidatas.
        /// </summary>
        public event System.Action<DrawingCanvas> CanvasEdited;

        /// <summary>Un sello sin disparador empezo a cargar su retardo de lanzamiento.</summary>
        public event System.Action<SealChargeInfo> SealCharging;

        /// <summary>Termino la carga de un sello: fired = true si se lanzo, false si se cancelo.</summary>
        public event System.Action<DrawingCanvas, bool> SealChargeEnded;

        /// <summary>
        /// Se lanzo un sello compuesto (circulos dentro de un gran circulo): cuantos sub-hechizos salieron. Cada uno ademas
        /// publica su propio SpellCompiled.
        /// </summary>
        public event System.Action<DrawingCanvas, int> NestedCompiled;

        private struct ActiveCharge
        {
            public DrawingCanvas canvas;
            public float startTime;
            public float seconds;
            /// <summary>La lectura hecha al empezar la carga; al lanzar se usa si el lienzo no cambio.</summary>
            public CachedRead read;
        }

        /// <summary>
        /// A1 (auditoria de CPU 2026-12-08): la lectura del sello que se hizo al empezar la carga, para lanzar con ella en vez de
        /// leer otra vez (cada lectura cuesta entre 74 y 418 ms en el hilo principal). Solo vale si el lienzo sigue igual
        /// (<see cref="SealReadStamp"/>); si no, se lee de nuevo.
        /// </summary>
        private struct CachedRead
        {
            public bool valid;
            public SealReadStamp stamp;
            /// <summary>Sello compuesto (no null) o sello simple (null: <see cref="reading"/>, <see cref="boost"/> y <see cref="pivot"/>).</summary>
            public NestedReading nested;
            public SealReading reading;
            public float boost;
            public Vector2 pivot;

            public bool Matches(DrawingCanvas canvas) => valid && canvas != null && stamp.Equals(SealReadStamp.Of(canvas.Session, canvas.UvToIsotropic));
        }

        private const int MaxCharges = 8;
        private readonly List<ActiveCharge> charges = new List<ActiveCharge>(MaxCharges);

        private readonly Dictionary<DrawingCanvas, SealPhase> phases = new Dictionary<DrawingCanvas, SealPhase>();

        private void Start()
        {
            // La pose del modelo da la orientacion de cada signo; se calibra con las plantillas del diccionario.
            if (classifier != null && dictionary != null) classifier.CalibratePose(dictionary.Dictionary.TemplateSessions());
            if (GetComponent<SealGlowDirector>() == null) gameObject.AddComponent<SealGlowDirector>();
            if (GetComponent<World.CanvasJoinSystem>() == null) gameObject.AddComponent<World.CanvasJoinSystem>();
        }

        private void Update()
        {
            PumpBackgroundRead();
            for (int i = charges.Count - 1; i >= 0; i--)
            {
                ActiveCharge charge = charges[i];
                if (charge.canvas == null || !charge.canvas.isActiveAndEnabled)
                {
                    charges.RemoveAt(i);
                    if (charge.canvas != null) SetPhase(charge.canvas, SealPhase.Prepared);
                    else phases.Remove(charge.canvas);
                    SealChargeEnded?.Invoke(charge.canvas, false);
                    continue;
                }
                if (GameClock.Time - charge.startTime < charge.seconds) continue;

                charges.RemoveAt(i);
                // A1: se lanza con la lectura de la carga; si el lienzo cambio (o la carga no la guardo), Cast lee de nuevo.
                SpellIR spell = CastWith(charge.canvas, charge.read);
                SetPhase(charge.canvas, SealActivation.AfterCast(spell.valid && spell.active));
                SealChargeEnded?.Invoke(charge.canvas, true);
            }
        }

        // Despues de Update del resto (y de que la GPU avanzo un poco mas): una vuelta mas por cuadro acorta la lectura de fondo.
        private void LateUpdate() => PumpBackgroundRead();

        private void OnDisable() => DropBackgroundRead();

        public bool IsCharging(DrawingCanvas canvas) => IndexOfCharge(canvas) >= 0;

        /// <summary>El sello del lienzo se esta leyendo en segundo plano (la carga empieza, o el hechizo sale, cuando termine).</summary>
        public bool IsReading(DrawingCanvas canvas) => canvas != null && background != null && background.canvas == canvas;

        private int IndexOfCharge(DrawingCanvas canvas)
        {
            for (int i = 0; i < charges.Count; i++)
                if (charges[i].canvas == canvas) return i;
            return -1;
        }

        /// <summary>Cancela la carga de un lienzo (si la hay) y devuelve su fase a Prepared.</summary>
        private void CancelCharge(DrawingCanvas canvas)
        {
            if (IsReading(canvas)) DropBackgroundRead();
            int index = IndexOfCharge(canvas);
            if (index < 0) return;
            charges.RemoveAt(index);
            SetPhase(canvas, SealPhase.Prepared);
            SealChargeEnded?.Invoke(canvas, false);
        }

        /// <summary>
        /// Compila la lectura del sello; si es valida y activa y hay lugar, empieza la carga y devuelve true.
        /// Si no, devuelve false y el llamador lanza (o falla) de inmediato como siempre, con <paramref name="read"/> (la
        /// lectura que ya se hizo, si se hizo) para no leer dos veces en el mismo cuadro.
        /// </summary>
        private bool TryStartCharge(DrawingCanvas canvas, out CachedRead read)
        {
            read = default;
            if (!castDelayEnabled || charges.Count >= MaxCharges || classifier == null || dictionary == null) return false;
            SealReadStamp stamp = SealReadStamp.Of(canvas.Session, canvas.UvToIsotropic);
            if (TryAnalyzeNested(canvas, out NestedReading nested))
                read = new CachedRead { valid = true, stamp = stamp, nested = nested };
            else
            {
                SealReading single = SealReader.Read(Clean(canvas, out float boost, out Vector2 pivot), classifier, dictionary.Dictionary, GameClock.Time);
                read = new CachedRead { valid = true, stamp = stamp, reading = single, boost = boost, pivot = pivot };
            }
            return ChargeFromRead(canvas, read);
        }

        /// <summary>
        /// Con la lectura ya hecha (en este cuadro o en segundo plano): si es valida y activa y hay lugar, empieza la carga y
        /// devuelve true. En un compuesto, <see cref="FinishNested"/> ya tiene que haber corrido.
        /// </summary>
        private bool ChargeFromRead(DrawingCanvas canvas, CachedRead read)
        {
            if (!castDelayEnabled || charges.Count >= MaxCharges) return false;
            // Sello compuesto: el retardo es la suma de los interiores (tope 4 s); el brillo usa el anillo EXTERIOR y el
            // elemento del interior mas grande.
            NestedReading nested = read.nested;
            if (nested != null)
            {
                var perInner = new float[nested.Subs.Count];
                for (int i = 0; i < perInner.Length; i++) perInner[i] = SealCharge.Duration(nested.Subs[i].Spell.sealRadius);
                NestedSubReading largest = nested.Subs[nested.LargestIndex()];
                Vector2 isoN = canvas.UvToIsotropic;
                Vector2 outerCenter = nested.Layout.Outer.Center;
                return StartCharge(canvas, SealCharge.NestedDuration(perInner), largest.Spell.element, largest.Reading.Ast.PrimarySigil?.Id,
                    new Vector2(outerCenter.x / Mathf.Max(isoN.x, 1e-6f), outerCenter.y / Mathf.Max(isoN.y, 1e-6f)),
                    nested.Layout.Outer.Radius * Mathf.Max(canvas.WorldSize.x, canvas.WorldSize.y), read);
            }

            SealReading reading = read.reading;
            float boost = read.boost;
            Vector2 pivot = read.pivot;
            if (!reading.Spell.valid || !reading.Spell.active) return false;

            Vector2 iso = canvas.UvToIsotropic;
            Vector2 worldSize = canvas.WorldSize;
            RingInfo readRing = reading.Ast.Ring;
            float radiusWorld = readRing.Radius * Mathf.Max(worldSize.x, worldSize.y) / boost;
            Vector2 ringCenter = boost > 1f ? pivot + (readRing.Center - pivot) / boost : readRing.Center;
            return StartCharge(canvas, SealCharge.Duration(radiusWorld), reading.Spell.element, reading.Ast.PrimarySigil?.Id,
                new Vector2(ringCenter.x / Mathf.Max(iso.x, 1e-6f), ringCenter.y / Mathf.Max(iso.y, 1e-6f)), radiusWorld, read);
        }

        // ---------------------------------------------------------------- lectura en segundo plano (opt-faseB-cpu, fase C)

        /// <summary>Una lectura de sello corriendo en un hilo de fondo (una a la vez).</summary>
        private sealed class BackgroundRead
        {
            public DrawingCanvas canvas;
            public SealReadStamp stamp;
            public AsyncGlyphRelay relay;
            public CancellationTokenSource cancel;
            public Task<SealReadResult> task;
            public float startedAt;
            public int startFrame;
            public bool measure;
        }

        private BackgroundRead background;

        /// <summary>
        /// Arranca la lectura del sello en un hilo de fondo si corresponde (<see cref="SealReadPolicy"/>). Todo lo que depende del
        /// hilo principal (trazos, hora, opciones, diccionario) se resuelve aca; la red la sigue agendando el hilo principal
        /// (<see cref="PumpBackgroundRead"/>). Al terminar, <see cref="ContinueCast"/> hace lo mismo que hacia Reevaluate.
        /// </summary>
        private bool TryStartBackgroundRead(DrawingCanvas canvas)
        {
            if (!SealReadPolicy.ShouldReadInBackground(backgroundRead, SealReadPolicy.ThreadsAvailable, SealReadPolicy.ForcedSync,
                    Application.isPlaying, castDelayEnabled, charges.Count, MaxCharges, background != null))
                return false;
            if (classifier == null || !classifier.IsReady || dictionary == null) return false;

            var cancel = new CancellationTokenSource();
            AsyncGlyphRelay relay = classifier.CreateRelay(cancel.Token);
            if (relay == null) return false;
            Vector2 iso = canvas.UvToIsotropic;
            DrawingSession scaled = canvas.Session.Scaled(iso);
            GlyphDictionary glyphs = dictionary.Dictionary;
            RecognitionOptions options = RecognitionOptions.Default;
            float time = GameClock.Time;
            float tolerance = simplificationTolerance;
            int resolution = splineResolution;
            background = new BackgroundRead
            {
                canvas = canvas,
                stamp = SealReadStamp.Of(canvas.Session, iso),
                relay = relay,
                cancel = cancel,
                startedAt = Time.realtimeSinceStartup,
                startFrame = Time.frameCount,
                measure = RecognitionOptions.Measure,
            };
            background.task = Task.Run(() => SealReadJob.Run(scaled, tolerance, resolution, relay, glyphs, time, options), cancel.Token);
            return true;
        }

        /// <summary>Hilo principal: avanza la red de la lectura de fondo y, si termino, sigue con la carga o el lanzamiento.</summary>
        private void PumpBackgroundRead()
        {
            BackgroundRead read = background;
            if (read == null) return;
            if (read.canvas == null || !read.canvas.isActiveAndEnabled || classifier == null)
            {
                DropBackgroundRead();
                return;
            }
            classifier.Pump(read.relay);
            if (!read.task.IsCompleted) return;

            background = null;
            if (read.task.IsCanceled) return;
            DrawingCanvas canvas = read.canvas;
            if (read.task.IsFaulted)
            {
                // Lo que haya fallado en el hilo de fondo se reintenta en el hilo principal, como antes de la fase C.
                Debug.LogWarning($"[Reconocimiento] la lectura en segundo plano fallo; se lee en el hilo principal: {read.task.Exception?.GetBaseException().Message}");
                ContinueCast(canvas, default);
                return;
            }
            SealReadResult result = read.task.Result;
            if (read.measure)
                Debug.Log($"[Reconocimiento] lectura en segundo plano: {result.Milliseconds:F1} ms de trabajo fuera del cuadro, " +
                          $"{(Time.realtimeSinceStartup - read.startedAt) * 1000f:F0} ms hasta el resultado ({Time.frameCount - read.startFrame} cuadros, " +
                          $"{read.relay.Requests} inferencias)");

            var cached = new CachedRead
            {
                valid = true, stamp = read.stamp, nested = result.Nested, reading = result.Reading, boost = result.Boost, pivot = result.Pivot
            };
            // Si el lienzo cambio sin pasar por Reevaluate (que habria cancelado la lectura), se lee otra vez aca.
            if (!cached.Matches(canvas)) cached = default;
            else if (cached.nested != null) FinishNested(canvas, cached.nested);
            ContinueCast(canvas, cached);
        }

        /// <summary>
        /// Lo que hace Reevaluate cuando el sello se lanza: si corresponde, carga; si no, lanza (o falla) ya. Con
        /// <paramref name="read"/> invalida lee en el hilo principal.
        /// </summary>
        private void ContinueCast(DrawingCanvas canvas, CachedRead read)
        {
            if (read.valid ? ChargeFromRead(canvas, read) : TryStartCharge(canvas, out read)) return;
            SpellIR spell = CastWith(canvas, read);
            SetPhase(canvas, SealActivation.AfterCast(spell.valid && spell.active));
        }

        /// <summary>
        /// Cancela la lectura de fondo: el hilo deja de esperar a la red enseguida y su resultado se descarta. Una inferencia que haya
        /// quedado a medio camino la descarta el clasificador en su proximo uso.
        /// </summary>
        private void DropBackgroundRead()
        {
            if (background == null) return;
            background.cancel.Cancel();
            // Si igual termina con error, se lo da por visto (si no, aparece despues como excepcion sin observar).
            background.task?.ContinueWith(t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously);
            background = null;
        }

        private bool StartCharge(DrawingCanvas canvas, float seconds, ElementType element, string sigilId, Vector2 ringCenterUV, float radiusWorld,
            CachedRead read)
        {
            charges.Add(new ActiveCharge { canvas = canvas, startTime = GameClock.Time, seconds = seconds, read = read });
            SetPhase(canvas, SealPhase.Charging);
            SealCharging?.Invoke(new SealChargeInfo
            {
                canvas = canvas,
                element = element,
                sigilId = sigilId,
                seconds = seconds,
                ringCenterUV = ringCenterUV,
                ringRadiusWorld = radiusWorld,
                ink = InkMath.Dominant(canvas.Session.Strokes)
            });
            return true;
        }

        public SealPhase GetPhase(DrawingCanvas canvas)
        {
            return canvas != null && phases.TryGetValue(canvas, out var phase) ? phase : SealPhase.Drawing;
        }

        /// <summary>Llamar al terminar un trazo de tinta: si el anillo quedo cerrado, el hechizo se lanza (canon).</summary>
        public void OnStrokeFinished(DrawingCanvas canvas)
        {
            Reevaluate(canvas, castAllowed: true);
            CanvasEdited?.Invoke(canvas);
        }

        /// <summary>Llamar tras borrar o deshacer: actualiza la fase sin lanzar.</summary>
        public void OnSealEdited(DrawingCanvas canvas)
        {
            Reevaluate(canvas, castAllowed: false);
            CanvasEdited?.Invoke(canvas);
        }

        /// <summary>
        /// True si los trazos (UV [0,1] de un lienzo de worldSize metros) forman un anillo cerrado. Es la misma lectura
        /// que hace Reevaluate; la usa la union de mitades para saber si vale la pena lanzar.
        /// </summary>
        public bool IsRingClosed(DrawingSession session, Vector2 worldSize)
        {
            if (session == null || session.IsEmpty) return false;
            float largest = Mathf.Max(worldSize.x, worldSize.y, 1e-6f);
            var iso = new Vector2(worldSize.x / largest, worldSize.y / largest);
            RingInfo ring = RingDetector.Detect(Clean(session, iso, out _, out _));
            return ring.Found && ring.Complete;
        }

        /// <summary>
        /// Union de mitades: decide si la sesion fusionada forma un anillo cerrado, curando la costura si hace falta. Si
        /// <paramref name="halfACount"/> &gt;= 0 (los primeros trazos son de la mitad A), exige que cada mitad aporte al menos
        /// <see cref="CanvasJoinMath.MinHalfShare"/> de la circunferencia. Con cobertura &gt;= 0,85 pero sin cerrar, agrega trazos
        /// puente (<see cref="CanvasJoinMath.HealSeam"/>) y los conserva solo si el anillo queda cerrado. No toca el camino de un
        /// solo lienzo.
        /// </summary>
        public bool TryCloseRing(ref DrawingSession merged, Vector2 worldSize, int halfACount = -1)
        {
            if (merged == null || merged.IsEmpty) return false;
            float largest = Mathf.Max(worldSize.x, worldSize.y, 1e-6f);
            var iso = new Vector2(worldSize.x / largest, worldSize.y / largest);

            // Anillo en crudo (sin limpiar): sirve para medir el aporte de cada mitad y para saber donde esta la costura.
            DrawingSession scaled = merged.Scaled(iso);
            RingInfo ring = RingDetector.Detect(scaled);
            if (!ring.Found) { Debug.Log($"[Mitades] no se unen: no hay anillo en el conjunto (envolvente {worldSize.x:F2} x {worldSize.y:F2} m)."); return false; }
            if (halfACount >= 0 && !CanvasJoinMath.EachHalfContributes(scaled, halfACount, ring))
            {
                Debug.Log($"[Mitades] no se unen: una mitad aporta menos del 25 % del anillo (cobertura {ring.Completeness:P0}).");
                return false;
            }
            if (IsRingClosed(merged, worldSize)) return true;

            int before = merged.Strokes.Count;
            if (CanvasJoinMath.HealSeam(merged, ring, iso) == 0) { Debug.Log($"[Mitades] no se unen: la costura no se pudo cerrar (cobertura {ring.Completeness:P0}, completo={ring.Complete})."); return false; }
            if (IsRingClosed(merged, worldSize)) return true;
            merged.Strokes.RemoveRange(before, merged.Strokes.Count - before); // no cerro: se deshace el puente
            Debug.Log($"[Mitades] no se unen: el puente no cerro el anillo (cobertura {ring.Completeness:P0}).");
            return false;
        }

        private void Reevaluate(DrawingCanvas canvas, bool castAllowed)
        {
            if (canvas == null) return;

            // Cualquier edicion durante la carga la cancela; despues se reevalua normalmente (un trazo nuevo la reinicia).
            CancelCharge(canvas);

            // En un sello compuesto el anillo detectado es el EXTERIOR (el mas grande): la fase la decide su cierre, como
            // en el canon; la lectura por circulos la hacen TryStartCharge/Cast.
            RingInfo ring = canvas.Session.IsEmpty
                ? RingInfo.NotFound()
                : RingDetector.Detect(Clean(canvas));
            SealPhase previous = GetPhase(canvas);
            bool deferred = canvas.GetComponentInParent<Interfaces.ISealTrigger>() != null;
            SealPhase next = SealActivation.Evaluate(ring, previous, castAllowed, deferred, out bool shouldCast);
            // Runa agotada: ni se arma ni se lanza; un anillo cerrado queda como gastado.
            if (IsBlocked(canvas))
            {
                shouldCast = false;
                if (ring.Found && ring.Complete) next = SealPhase.Spent;
            }

            if (shouldCast)
            {
                // opt-faseB-cpu (fase C): la lectura va a un hilo de fondo; la fase queda como estaba hasta que termine.
                if (TryStartBackgroundRead(canvas)) return;
                if (TryStartCharge(canvas, out CachedRead read)) return;
                // Si la carga ya leyo el sello (y no salio valido y activo) se lanza con esa lectura: es el mismo cuadro.
                SpellIR spell = CastWith(canvas, read);
                next = SealActivation.AfterCast(spell.valid && spell.active);
            }
            else if (next == SealPhase.Prepared && previous != SealPhase.Prepared)
            {
                DiagnosticBus.OnDiagnosticsUpdated?.Invoke(
                    $"<b>[Sello] Preparado</b>\nAnillo abierto ({ring.Completeness:P0}). Cerralo para lanzar.");
            }

            if (next == SealPhase.Armed && previous != SealPhase.Armed)
                DiagnosticBus.OnDiagnosticsUpdated?.Invoke(
                    "<b>[Sello] Armado</b>\nEl sello se lanza cuando se active su disparador (impacto o presion).");

            SetPhase(canvas, next);
        }

        /// <summary>Dispara un sello armado (lo llaman los disparadores). Devuelve si se lanzo.</summary>
        public bool Trigger(DrawingCanvas canvas)
        {
            if (canvas == null || !SealActivation.ShouldFire(GetPhase(canvas)) || IsBlocked(canvas)) return false;
            if (Net.NetCast.IsClientOnly) return false; // en red los disparadores (runas, placas) los decide solo el anfitrion
            SpellIR spell = Cast(canvas);
            bool launched = spell.valid && spell.active;
            SetPhase(canvas, launched ? SealPhase.Spent : SealPhase.Armed);
            return launched;
        }

        /// <summary>Vuelve a armar un sello gastado (sellos permanentes). El anillo sigue cerrado en el papel.</summary>
        public void Rearm(DrawingCanvas canvas)
        {
            if (canvas == null || IsBlocked(canvas)) return;
            SetPhase(canvas, SealActivation.Rearm(GetPhase(canvas)));
        }

        /// <summary>Marca un sello como gastado (lo usan las fusiones de runas, que lanzan sin pasar por Trigger).</summary>
        public void MarkSpent(DrawingCanvas canvas)
        {
            if (canvas != null) SetPhase(canvas, SealPhase.Spent);
        }

        private static bool IsBlocked(DrawingCanvas canvas)
        {
            var gate = canvas.GetComponentInParent<Interfaces.ISealGate>();
            return gate != null && gate.SealBlocked;
        }

        private void SetPhase(DrawingCanvas canvas, SealPhase phase)
        {
            if (GetPhase(canvas) == phase) return;
            phases[canvas] = phase;
            SealPhaseChanged?.Invoke(canvas, phase);
        }


        private DrawingSession Clean(DrawingCanvas canvas) => Clean(canvas, out _, out _);

        private DrawingSession Clean(DrawingCanvas canvas, out float boost, out Vector2 pivot)
            => Clean(canvas.Session, canvas.UvToIsotropic, out boost, out pivot);

        // Los trazos estan en UV; en un lienzo no cuadrado se pasan a un espacio isotropico (y un dibujo chico se agranda).
        private DrawingSession Clean(DrawingSession session, Vector2 isotropic, out float boost, out Vector2 pivot)
            => SealReadJob.CleanScaled(session.Scaled(isotropic), simplificationTolerance, splineResolution, out boost, out pivot);

        /// <summary>Compila y lanza lo que haya en el lienzo, sin mirar la fase. Lo usan la auto-activacion y los tests.</summary>
        public SpellIR Cast(DrawingCanvas canvas) => CastWith(canvas, default);

        /// <summary>
        /// Como <see cref="Cast(DrawingCanvas)"/>, pero con quien lanza: su cabeza decide por que cara del papel sale el hechizo (en vez de la
        /// del jugador local). Lo usan los actores del trailer (Trailer.TrailerActor).
        /// </summary>
        public SpellIR Cast(DrawingCanvas canvas, IPlayerContext caster)
        {
            castBy = caster;
            try { return CastWith(canvas, default); }
            finally { castBy = null; }
        }

        /// <summary>Lanzador de la llamada en curso a <see cref="Cast(DrawingCanvas, IPlayerContext)"/> (null = el jugador local).</summary>
        private IPlayerContext castBy;

        /// <summary>
        /// Como <see cref="Cast"/>, pero con una lectura ya hecha (la de la carga) si todavia corresponde al lienzo: en ese caso
        /// no se vuelve a leer. Lo barato (tamano en metros, centro, tinta, amplificacion) se recalcula igual, con el lienzo de ahora.
        /// </summary>
        private SpellIR CastWith(DrawingCanvas canvas, CachedRead read)
        {
            if (canvas == null || canvas.Session.IsEmpty)
            {
                Debug.LogWarning("[Cast] El lienzo esta vacio.");
                return SpellIR.Invalid("Lienzo vacio", null);
            }
            if (classifier == null || dictionary == null)
            {
                Debug.LogError("[Cast] Falta asignar el clasificador o el diccionario en SpellCaster.", this);
                return SpellIR.Invalid("Sin reconocedor", null);
            }

            // Sello compuesto (circulos dentro de un gran circulo): cada interior sale a la vez desde su centro. Por aca
            // pasan tambien Trigger (runas), la carga y la union de mitades (CanvasJoinSystem), que llaman a Cast.
            SpellIR spell;
            GlyphAST ast;
            GlyphPrediction[] predictions;
            Vector2 iso, ringCenterUV;
            if (read.Matches(canvas))
            {
                if (read.nested != null)
                {
                    FinishNested(canvas, read.nested);
                    return CastNested(canvas, read.nested);
                }
                spell = FinishSingle(canvas, read.reading, read.boost, read.pivot, out ast, out predictions, out iso, out ringCenterUV);
            }
            else
            {
                if (TryAnalyzeNested(canvas, out NestedReading nested)) return CastNested(canvas, nested);
                spell = Analyze(canvas, out ast, out predictions, out iso, out ringCenterUV);
            }

            LastSpell = spell;
            string summary = PublishDiagnostics(ast, spell, predictions, dictionary.Dictionary);
            if (recordSeals && DevOutputs.Enabled) Record(canvas, iso, summary);
            SealAnalyzed?.Invoke(ast, spell, canvas);
            SpellCompiled?.Invoke(spell, canvas);

            if (spell.valid && spell.active) LastCast = CastSnapshot.Capture(canvas, spell, ringCenterUV);
            if (spell.valid && spell.active && output != null)
                output.SpawnSpellEffect(spell, canvas, ringCenterUV, castBy);
            return spell;
        }

        /// <summary>
        /// Lee y compila el lienzo sin lanzar nada ni publicar eventos (para fusionar runas). Devuelve true si el
        /// hechizo es valido y activo. Es la misma lectura que usa <see cref="Cast"/>.
        /// </summary>
        public bool Compile(DrawingCanvas canvas, out SpellIR spell, out Vector2 ringCenterUV)
        {
            ringCenterUV = new Vector2(0.5f, 0.5f);
            if (canvas == null || canvas.Session.IsEmpty || classifier == null || dictionary == null)
            {
                spell = SpellIR.Invalid("Sin lectura", null);
                return false;
            }
            // Sello compuesto: devuelve el interior mas grande que se lanza, ya amplificado (v1: la fusion de runas usa
            // un solo hechizo por runa).
            if (TryAnalyzeNested(canvas, out NestedReading nested))
            {
                NestedSubReading largest = nested.Subs[nested.LargestIndex()];
                spell = largest.Spell;
                ringCenterUV = largest.CenterUV;
                return spell.valid && spell.active;
            }
            spell = Analyze(canvas, out _, out _, out _, out ringCenterUV);
            return spell.valid && spell.active;
        }

        /// <summary>
        /// lentes26: lee el lienzo como <see cref="Cast"/> (compuesto o de un solo circulo) sin lanzar nada, sin publicar eventos y sin
        /// tocar la fase. Devuelve la lectura del circulo (el interior mas grande si es compuesto) y cuantos circulos tiene. La usan las
        /// lentes de tinta para mostrar lo que se reconoce en un lienzo con dibujo que todavia no se lanzo.
        /// </summary>
        public bool Inspect(DrawingCanvas canvas, out GlyphAST ast, out SpellIR spell, out int circles)
        {
            ast = null;
            circles = 0;
            if (canvas == null || canvas.Session.IsEmpty || classifier == null || dictionary == null)
            {
                spell = SpellIR.Invalid("Sin lectura", null);
                return false;
            }
            if (TryAnalyzeNested(canvas, out NestedReading nested))
            {
                NestedSubReading largest = nested.Subs[nested.LargestIndex()];
                ast = largest.Reading.Ast;
                spell = largest.Spell;
                circles = nested.Subs.Count;
                return true;
            }
            spell = Analyze(canvas, out ast, out _, out _, out _);
            circles = 1;
            return true;
        }

        /// <summary>
        /// Como <see cref="Compile"/>, pero devuelve TODOS los hechizos que saldrian (un sello compuesto lanza cada interior valido, no solo el mayor).
        /// Lo usa el servidor del duelo para ejecutar su propia lectura completa. Las listas se vacian antes.
        /// </summary>
        public bool CompileAll(DrawingCanvas canvas, List<SpellIR> spells, List<Vector2> centers)
        {
            spells.Clear(); centers.Clear();
            if (canvas == null || canvas.Session.IsEmpty || classifier == null || dictionary == null) return false;
            if (TryAnalyzeNested(canvas, out NestedReading nested))
            {
                foreach (NestedSubReading sub in nested.Subs)
                {
                    if (!sub.Launches || !sub.Spell.valid || !sub.Spell.active) continue;
                    spells.Add(sub.Spell); centers.Add(sub.CenterUV);
                }
                return spells.Count > 0;
            }
            SpellIR single = Analyze(canvas, out _, out _, out _, out Vector2 uv);
            if (!single.valid || !single.active) return false;
            spells.Add(single); centers.Add(uv);
            return true;
        }

        /// <summary>
        /// Lee el sello del lienzo (compuesto o de un solo circulo) y lo reduce a ids y confianzas, sin lanzar nada ni publicar
        /// eventos. Es la misma lectura que usa <see cref="Cast"/>; la usan los portales para comparar con su receta.
        /// </summary>
        public bool ReadSeal(DrawingCanvas canvas, out PortalReading reading)
        {
            reading = null;
            if (canvas == null || canvas.Session.IsEmpty || classifier == null || dictionary == null) return false;
            if (TryAnalyzeNested(canvas, out NestedReading nested))
            {
                reading = PortalReading.FromNested(nested);
                return true;
            }
            reading = PortalReading.FromAst(SealReader.Read(Clean(canvas), classifier, dictionary.Dictionary, GameClock.Time).Ast);
            return true;
        }

        /// <summary>
        /// Lee el lienzo como sello compuesto (ver NestedSealReader). True si lo es; cada sub-lectura queda con su hechizo
        /// final: radio en metros, centro en UV, tinta de sus propios trazos y la amplificacion del exterior aplicada.
        /// Si devuelve false, el lienzo se lee por el camino de siempre (un solo circulo).
        /// </summary>
        private bool TryAnalyzeNested(DrawingCanvas canvas, out NestedReading nested)
        {
            nested = null;
            if (canvas == null || canvas.Session.IsEmpty || classifier == null || dictionary == null) return false;

            Vector2 iso = canvas.UvToIsotropic;
            if (!NestedSealReader.TryRead(canvas.Session.Scaled(iso), simplificationTolerance, splineResolution,
                    classifier, dictionary.Dictionary, GameClock.Time, out nested))
                return false;
            FinishNested(canvas, nested);
            return true;
        }

        /// <summary>
        /// Lo barato de un sello compuesto ya leido: el hechizo final de cada interior (radio en metros, centro en UV, tinta,
        /// amplificacion y hora de activacion). Parte siempre de <c>sub.Reading.Spell</c>, asi que se puede repetir sobre la
        /// misma lectura (la carga lo hace al empezar y otra vez al lanzar) sin acumular la amplificacion.
        /// </summary>
        private static void FinishNested(DrawingCanvas canvas, NestedReading nested)
        {
            Vector2 iso = canvas.UvToIsotropic;
            Vector2 worldSize = canvas.WorldSize;
            float worldScale = Mathf.Max(worldSize.x, worldSize.y);
            float amplification = nested.Amplification;
            var own = new List<Core.Stroke>();
            foreach (var sub in nested.Subs)
            {
                SpellIR spell = sub.Reading.Spell;
                spell.analysisBoost = sub.Boost;
                spell.analysisPivot = sub.Pivot;
                spell.sealRadius = sub.RadiusIso * worldScale;
                sub.CenterUV = new Vector2(sub.CenterIso.x / Mathf.Max(iso.x, 1e-6f), sub.CenterIso.y / Mathf.Max(iso.y, 1e-6f));

                own.Clear();
                foreach (int index in sub.Inner.StrokeIndices) own.Add(canvas.Session.Strokes[index]);
                InkKind inkKind = InkMath.Dominant(own);
                spell.inkPower = InkKindInfo.PowerMultiplier(inkKind) * amplification;
                spell.waterproof = InkKindInfo.IsWaterproof(inkKind);
                spell.strength *= amplification;
                spell.effectScale *= NestedMath.EffectScaleFactor(amplification);
                // Hora en que sale (la lectura pudo hacerse al empezar la carga); es lo que SpellCompiler pone con la hora del cuadro.
                spell.activatedAt = spell.active ? GameClock.Time : -1f;
                sub.Spell = spell;
            }
        }

        /// <summary>
        /// Publica y lanza todos los interiores de un sello compuesto en el mismo instante, cada uno desde su centro con el
        /// mismo marco del lienzo. Devuelve el hechizo del interior mas grande que se lanzo (para la fase del sello).
        /// </summary>
        private SpellIR CastNested(DrawingCanvas canvas, NestedReading nested)
        {
            var summary = new StringBuilder();
            summary.AppendLine($"[Sello compuesto] {nested.Subs.Count} circulos, amplificacion x{nested.Amplification:F2}");
            int launched = 0;
            for (int i = 0; i < nested.Subs.Count; i++)
            {
                NestedSubReading sub = nested.Subs[i];
                summary.Append(PublishDiagnostics(sub.Reading.Ast, sub.Spell, sub.Reading.Predictions, dictionary.Dictionary));
                SealAnalyzed?.Invoke(sub.Reading.Ast, sub.Spell, canvas);
                // Solo los interiores que salen publican SpellCompiled: un interior fallido no debe marcar el sello como fallado.
                if (!sub.Launches) continue;
                launched++;
                SpellCompiled?.Invoke(sub.Spell, canvas);
                if (output != null) output.SpawnSpellEffect(sub.Spell, canvas, sub.CenterUV, castBy);
            }

            SpellIR primary = nested.Subs[nested.LargestIndex()].Spell;
            LastSpell = primary;
            string text = summary.ToString();
            DiagnosticBus.OnDiagnosticsUpdated?.Invoke($"<b>[Sello compuesto]</b> {launched} de {nested.Subs.Count} circulos lanzados (x{nested.Amplification:F2})");
            if (recordSeals && DevOutputs.Enabled) Record(canvas, canvas.UvToIsotropic, text);
            NestedCompiled?.Invoke(canvas, launched);
            return primary;
        }

        /// <summary>Publica un hechizo ya compilado (eventos) y lo instancia en el mundo desde el lienzo dado.</summary>
        public void Emit(SpellIR spell, DrawingCanvas canvas, Vector2 ringCenterUV)
        {
            LastSpell = spell;
            SpellCompiled?.Invoke(spell, canvas);
            if (spell.valid && spell.active && output != null)
                output.SpawnSpellEffect(spell, canvas, ringCenterUV, castBy);
        }

        private SpellIR Analyze(DrawingCanvas canvas, out GlyphAST ast, out GlyphPrediction[] predictions, out Vector2 iso, out Vector2 ringCenterUV)
        {
            SealReading reading = SealReader.Read(Clean(canvas, out float boost, out Vector2 pivot), classifier, dictionary.Dictionary, GameClock.Time);
            return FinishSingle(canvas, reading, boost, pivot, out ast, out predictions, out iso, out ringCenterUV);
        }

        /// <summary>
        /// Lo barato de un sello simple ya leido: tamano real, centro del anillo en UV, tinta y hora de activacion. Se puede
        /// repetir sobre la misma lectura (SealReading.Spell es un struct: cada llamada parte de la copia original).
        /// </summary>
        private static SpellIR FinishSingle(DrawingCanvas canvas, SealReading reading, float boost, Vector2 pivot,
            out GlyphAST ast, out GlyphPrediction[] predictions, out Vector2 iso, out Vector2 ringCenterUV)
        {
            ast = reading.Ast;
            SpellIR spell = reading.Spell;
            // Hora en que sale (la lectura pudo hacerse al empezar la carga); es lo que SpellCompiler pone con la hora del cuadro.
            spell.activatedAt = spell.active ? GameClock.Time : -1f;

            // Tamanio real del sello: el pipeline trabaja en espacio isotropico (lado mayor del lienzo = 1).
            iso = canvas.UvToIsotropic;
            Vector2 worldSize = canvas.WorldSize;
            spell.analysisBoost = boost;
            spell.analysisPivot = pivot;
            spell.sealRadius = ast.Ring.Radius * Mathf.Max(worldSize.x, worldSize.y) / boost;
            // Centro del anillo en el espacio original (deshace el agrandado alrededor del pivote).
            Vector2 ringCenter = boost > 1f ? pivot + (ast.Ring.Center - pivot) / boost : ast.Ring.Center;
            ringCenterUV = new Vector2(ringCenter.x / Mathf.Max(iso.x, 1e-6f), ringCenter.y / Mathf.Max(iso.y, 1e-6f));
            predictions = reading.Predictions;

            InkKind inkKind = InkMath.Dominant(canvas.Session.Strokes);
            spell.inkPower = InkKindInfo.PowerMultiplier(inkKind);
            spell.waterproof = InkKindInfo.IsWaterproof(inkKind);
            return spell;
        }

        private static void Record(DrawingCanvas canvas, Vector2 iso, string summary)
        {
            var record = new SealRecord
            {
                Iso = iso,
                Session = canvas.Session.Scaled(Vector2.one),
                Summary = System.Text.RegularExpressions.Regex.Replace(summary, "<[^>]+>", "")
            };
            string path = SealRecord.Save(record);
            if (path != null) Debug.Log($"[Cast] Sello guardado: {path}");
        }

        private static string PublishDiagnostics(GlyphAST ast, SpellIR spell, GlyphPrediction[] predictions, GlyphDictionary dictionary)
        {
            var predictionsLog = new StringBuilder("<b>IA Top 3 (sigilo):</b>\n");
            // El primer candidato es el central (sigilo) cuando hay tinta en el centro.
            if (predictions.Length > 0) AppendTop3(predictionsLog, predictions[0], dictionary);
            DiagnosticBus.OnPredictionUpdated?.Invoke(predictionsLog.ToString());

            var log = new StringBuilder();
            log.AppendLine($"<b>[Hechizo] {spell.status}</b>");
            log.AppendLine($"- Anillo: {(ast.Ring.Found ? (ast.Ring.Complete ? "cerrado" : $"abierto ({ast.Ring.Completeness:P0})") : "no")}");
            log.AppendLine($"- Sigilo: {Describe(ast.PrimarySigil)}");
            log.Append($"- Signos ({ast.Signs.Count}):");
            foreach (var s in ast.Signs) log.Append($" {Describe(s)}");
            log.AppendLine();
            if (ast.Unknowns.Count > 0)
            {
                log.Append($"- Desconocidos ({ast.Unknowns.Count}):");
                foreach (var u in ast.Unknowns) log.Append($" {u.Id}?{u.Confidence:F2}({u.RejectReason})");
                log.AppendLine();
            }

            if (spell.valid)
            {
                log.AppendLine($"\n<b>[Parametros]</b> {spell.element} / {spell.primaryManifestation}");
                log.AppendLine($"Escala {spell.effectScale:F2} | Dur {spell.duration:F1}s | Fuerza {spell.force:F2}");
                log.AppendLine($"Foco {spell.focus:F2} | Disp {spell.spread:F2} | Alcance {spell.range:F2}");
                log.AppendLine($"Grav {spell.gravity:F2} | Calidad {spell.quality:F2} | Estab {spell.stability:F2}");
                var plan = spell.plan;
                if (plan != null)
                {
                    log.AppendLine($"<b>[Plan]</b> {plan.Primitives}");
                    log.AppendLine($"Chorro ({plan.Aim.x:F1}, {plan.Aim.y:F1}, {plan.Aim.z:F1}) | Abanico {plan.Dispersion:F1} | Giro {plan.Circulation:F1} | Lente {plan.Focus:F1}");
                    foreach (var reading in plan.Signs) log.AppendLine($"- {PlanResolver.DescribeSign(reading)}");
                    if (plan.Notes.Count > 0) log.AppendLine($"Notas: {string.Join(", ", plan.Notes)}");
                }
            }

            foreach (var w in spell.warnings) log.AppendLine($"<color=#e0a040>! {GlyphWarnings.Describe(w)}</color>");

            string text = log.ToString();
            Debug.Log(text);
            DiagnosticBus.OnDiagnosticsUpdated?.Invoke(text);
            return text;
        }

        private static string Describe(GlyphRecognition r)
        {
            return r == null ? "ninguno" : $"{r.Id}({r.Confidence:F2})";
        }

        private static void AppendTop3(StringBuilder sb, GlyphPrediction prediction, GlyphDictionary dictionary)
        {
            float[] p = prediction.Probabilities;
            int first = -1, second = -1, third = -1;
            for (int i = 0; i < p.Length; i++)
            {
                if (first < 0 || p[i] > p[first]) { third = second; second = first; first = i; }
                else if (second < 0 || p[i] > p[second]) { third = second; second = i; }
                else if (third < 0 || p[i] > p[third]) third = i;
            }
            foreach (int i in new[] { first, second, third })
                if (i >= 0) sb.AppendLine($"- {dictionary.Get(i).Id} ({p[i]:F2})");
        }
    }
}
