using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.Core;
using SpellSimulator.Learning;
using SpellSimulator.Player;
using SpellSimulator.World;

namespace SpellSimulator.Trailer
{
    /// <summary>
    /// «Jugador» de mentira para el trailer (Docs/TRAILER_PLAN.md, parte 3): el cuerpo del vestidor con un aspecto propio
    /// (<see cref="PlayerAvatar.CreateRemote"/>), registrado en <see cref="PlayerRegistry"/> como no local para que el modo espectador lo
    /// siga y lo encuadre, con un lienzo clonado de la escena en la mano izquierda y una pluma (solo visual) en la derecha. Hace una lista
    /// de acciones fija (caminar, girar, dibujar un sello, lanzar, esperar): la toma sale igual en cada versión.
    /// Solo existe mientras graba el trailer (lo crea <see cref="TrailerDirector"/>).
    /// </summary>
    public sealed class TrailerActor : MonoBehaviour, IPlayerContext
    {
        /// <summary>Ids de los actores: lejos de los de Netcode (0, 1, 2...).</summary>
        public const int FirstOwnerId = 9000;
        /// <summary>Altura de la cabeza sobre la raíz (NetPlayer.StandingHead).</summary>
        private static readonly Vector3 HeadLocal = new Vector3(0f, 0.7f, 0f);
        /// <summary>Manos sueltas (NetPlayer.DefaultMain/DefaultSecondary).</summary>
        private static readonly Vector3 RestRight = new Vector3(0.3f, 0.2f, 0.3f);
        private static readonly Vector3 RestLeft = new Vector3(-0.3f, 0.2f, 0.3f);
        /// <summary>Lienzo sostenido: centro respecto de la raíz y lado mayor (m).</summary>
        private static readonly Vector3 CanvasHold = new Vector3(-0.1f, 0.5f, 0.48f);
        /// <summary>
        /// Giro del lienzo al dibujar (grados, el borde izquierdo hacia adelante): abierto 45° hacia afuera del cuerpo, así desde adelante
        /// se ve la cara del dibujo y no el canto (Tamara, 2026-12-09: «deberían estar 45 grados hacia afuera»).
        /// </summary>
        private const float DrawYaw = 45f;
        private const float CanvasSide = 0.4f;
        /// <summary>Inclinación del lienzo hacia atrás (grados): se ve de frente desde los ojos.</summary>
        private const float CanvasTilt = 24f;
        /// <summary>Giro máximo al caminar o girar (grados por segundo).</summary>
        private const float TurnSpeed = 240f;
        /// <summary>Distancia de la muñeca a la punta de la pluma (m), hacia el actor y abajo.</summary>
        private const float WristFromTip = 0.11f;
        /// <summary>
        /// Lanzar: el lienzo sube derecho y adelante (un poco hacia arriba, así el hechizo sale apenas sobre la horizontal y no al piso),
        /// se lanza a los <see cref="RaiseSeconds"/>, se sostiene <see cref="CastHold"/> y después baja al costado (suelto, no tieso).
        /// </summary>
        private static readonly Vector3 CanvasPresent = new Vector3(0f, 0.42f, 0.55f);
        private const float PresentTilt = -8f;
        /// <summary>
        /// Lienzo bajo, al costado izquierdo: girado <see cref="LoweredYaw"/> para que la cara con el dibujo mire 45° hacia afuera y
        /// adelante, casi derecho (antes quedaba de canto, pegado al cuerpo; pedido de Tamara, 2026-12-09).
        /// </summary>
        private static readonly Vector3 CanvasLowered = new Vector3(-0.36f, -0.08f, 0.2f);
        private const float LoweredTilt = 20f, LoweredYaw = 135f;
        /// <summary>
        /// Con la cámara en sus ojos (toma en primera persona): el lienzo más bajo y lejos, inclinado hacia los ojos, y la cabeza menos
        /// gacha, así el papel ocupa la parte de abajo del cuadro y se ve el mundo detrás (antes la cámara quedaba adentro del papel).
        /// </summary>
        private static readonly Vector3 FirstPersonHold = new Vector3(-0.04f, 0.44f, 0.6f);
        private const float FirstPersonTilt = 30f, FirstPersonDrawPitch = 14f;
        private const float RaiseSeconds = 0.55f, CastHold = 0.7f;
        /// <summary>Cuánto tarda el lienzo en cambiar de pose (por segundo) y cuánto mira alrededor la cabeza quieta (grados).</summary>
        private const float CanvasRate = 7f, IdleLookYaw = 24f, IdleLookPitch = 5f;

        public int OwnerId { get; private set; }
        public bool IsLocal => false;
        public Transform Root => transform;
        public Transform Head { get; private set; }
        public Transform MainHand { get; private set; }
        public Transform SecondaryHand { get; private set; }
        public bool IsAlive => this != null && isActiveAndEnabled;
        /// <summary>
        /// La cámara de la toma mira por sus ojos (la pone el director): sostiene el lienzo más bajo y su cuerpo queda solo como sombra
        /// (el brazo de cerca tapaba el cuadro; visto por Tamara). La pluma, el lienzo y la sombra se siguen viendo.
        /// </summary>
        public bool FirstPersonView
        {
            get => firstPersonView;
            set
            {
                firstPersonView = value;
                if (bodyPivot == null) return;
                foreach (var r in bodyPivot.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = value ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
            }
        }
        private bool firstPersonView;
        private Transform bodyPivot;

        /// <summary>Lienzo que sostiene (clon de la escena; null si no se pudo).</summary>
        public DrawingCanvas Canvas { get; private set; }
        /// <summary>Acción en curso (para el log); null al terminar la lista.</summary>
        public string CurrentAction => index < actions.Length ? actions[index].type : null;
        /// <summary>Hechizos que lanzó (para el log y el smoke).</summary>
        public int Casts { get; private set; }
        public int LastCastValid { get; private set; } = -1;

        private TrailerActionSpec[] actions = new TrailerActionSpec[0];
        private int index;
        private float actionTime;
        private bool actionStarted;
        private float yaw;
        private float feetOffset = 0.85f;
        private Vector3 anchor;
        private Transform pen;
        private Vector3 penTipLocal, penAxisLocal = Vector3.forward;
        private RemoteAvatarPose pose;
        private SpellCaster caster;

        // dibujo en curso
        private readonly List<List<Vector2>> seal = new List<List<Vector2>>();
        private float sealLength;
        private int drawnStroke, drawnPoints;
        private Vector2 penUv = new Vector2(0.5f, 0.5f);
        private bool drawing;
        private float present, lowered, presentTarget, loweredTarget;
        private bool castDone, hasAim;
        private Vector3 aim;
        private float alive, sinceCast = 99f, lookYaw, lookPitch;
        private float seed;
        private Vector3 rightWrist = RestRight, leftWrist = RestLeft;

        /// <summary>Arma un actor. <paramref name="anchor"/>: origen de las posiciones de la toma.</summary>
        public static TrailerActor Create(TrailerActorSpec spec, int ownerId, Vector3 anchor, Transform parent)
        {
            var go = new GameObject("Trailer_" + (spec != null ? spec.name : "Actor"));
            if (parent != null) go.transform.SetParent(parent, false);
            var actor = go.AddComponent<TrailerActor>();
            actor.Setup(spec ?? new TrailerActorSpec(), ownerId, anchor);
            return actor;
        }

        /// <summary>Ancho de la tinta de los actores (m): el pincel por defecto del lienzo (5 cm) se ve grueso en cámara.</summary>
        private const float InkWidth = 0.02f;
        /// <summary>Motas de luz por segundo que suelta la pluma al dibujar.</summary>
        private const float PenMotesPerSecond = 22f;
        /// <summary>Dónde camina el Brushbuddy respecto del actor (m, en su marco: al costado y un poco atrás).</summary>
        private static readonly Vector3 BuddyOffset = new Vector3(0.75f, 0f, -0.35f);
        private const float BuddyStillSpeed = 0.15f;

        private SpellSimulator.World.Companion.BrushbuddyPuppet buddy;
        private float buddySide = 1f, moteDebt, stillTime;
        private byte cheers;
        private Vector3 lastPos;

        private void Setup(TrailerActorSpec spec, int ownerId, Vector3 origin)
        {
            OwnerId = ownerId;
            anchor = origin;
            actions = spec.actions ?? new TrailerActionSpec[0];
            yaw = spec.yaw;
            floatHold = spec.canvasHold == "float";
            seed = (ownerId - FirstOwnerId) * 2.39f; // cada actor mira alrededor a su ritmo
            var movement = FindFirstObjectByType<PlayerMovement>(FindObjectsInactive.Include);
            if (movement != null) feetOffset = movement.FeetOffset;
            caster = FindFirstObjectByType<SpellCaster>();

            Vector3 start = anchor + TrailerMath.Vec(spec.start);
            transform.SetPositionAndRotation(GroundFromAbove(start), Quaternion.Euler(0f, yaw, 0f));
            if (!string.IsNullOrEmpty(spec.replay)) SetupReplay(spec, start);

            Head = new GameObject("Cabeza").transform;
            Head.SetParent(transform, false);
            Head.localPosition = HeadLocal;
            MainHand = new GameObject("ManoDerecha").transform;
            MainHand.SetParent(transform, false);
            MainHand.localPosition = RestRight;
            SecondaryHand = new GameObject("ManoIzquierda").transform;
            SecondaryHand.SetParent(transform, false);
            SecondaryHand.localPosition = RestLeft;

            // Cuerpo: igual que NetPlayer (pivote hijo de la raíz; RemoteAvatarPose lee cabeza y manos en el marco de la raíz).
            PlayerAvatar source = FindFirstObjectByType<PlayerAvatar>(FindObjectsInactive.Include);
            var pivot = new GameObject("CuerpoRemoto").transform;
            pivot.SetParent(transform, false);
            bodyPivot = pivot;
            AvatarAppearance look = source != null ? source.CreateRemote(pivot, out _, out pose) : null;
            if (look == null) Debug.LogWarning($"[Trailer] {name}: no se pudo armar el cuerpo del vestidor.", this);
            else if (spec.look != null && spec.look.Length >= 6) look.ApplyLook(spec.look);
            else if (replay != null) look.ApplyLook(ReplayLook(spec.replayVariant));

            Canvas = CloneCanvas(spec.canvas);
            // El papel de la escena emite siempre por un lado fijo; el del actor, del lado contrario a quien lanza (sale para adelante
            // aunque el lienzo esté girado para que la tinta le mire a él).
            if (Canvas != null) Canvas.SetEmissionSide(SpellSimulator.Canvas.EmissionSide.AwayFromViewer);
            pen = ClonePen();
            PlaceCanvas();
            lastPos = transform.position;
            if (spec.buddy)
            {
                buddy = SpellSimulator.World.Companion.BrushbuddySpawner.SpawnPuppet();
                if (buddy != null)
                {
                    buddy.name = $"Brushbuddy_{spec.name}";
                    buddy.SetOwner(transform, Head);
                    buddySide = (ownerId & 1) == 0 ? 1f : -1f;
                    UpdateBuddy(0f, true);
                }
            }
        }

        private void OnEnable() => PlayerRegistry.Register(this);
        private void OnDisable() => PlayerRegistry.Unregister(this);

        private void Update() => Advance(Time.deltaTime);

        /// <summary>Un paso de la lista de acciones y de la pose del cuerpo.</summary>
        public void Advance(float dt)
        {
            alive += dt;
            sinceCast += dt;
            if (replay != null) { AdvanceReplay(dt); return; }
            RunAction(dt);
            float k = 1f - Mathf.Exp(-CanvasRate * dt);
            present = Mathf.Lerp(present, presentTarget, k);
            lowered = Mathf.Lerp(lowered, loweredTarget, k);
            transform.SetPositionAndRotation(Ground(transform.position), Quaternion.Euler(0f, yaw, 0f));
            PlaceCanvas();
            UpdateHands(dt);
            UpdatePenMotes(dt);
            UpdateBuddy(dt, false);
            if (pose != null)
            {
                // Cabeza: mira abajo mientras dibuja, al frente al lanzar (y un rato después, siguiendo el hechizo) y, quieto, mira
                // alrededor despacio (el cuerpo sigue a la cabeza): así nadie queda tieso.
                TrailerMath.IdleLook(alive, seed, out float wanderYaw, out float wanderPitch);
                bool still = !drawing && present < 0.2f && sinceCast > 1.4f && CurrentAction != "walk";
                float wantYaw = still ? wanderYaw * IdleLookYaw : 0f;
                float wantPitch = drawing ? (FirstPersonView ? FirstPersonDrawPitch : 24f) : present > 0.5f || sinceCast < 1.4f ? -2f : 4f + (still ? wanderPitch * IdleLookPitch : 0f);
                float h = 1f - Mathf.Exp(-3f * dt);
                lookYaw = Mathf.Lerp(lookYaw, wantYaw, h);
                lookPitch = Mathf.Lerp(lookPitch, wantPitch, 1f - Mathf.Exp(-6f * dt));
                Quaternion headLocal = Quaternion.Euler(lookPitch, lookYaw, 0f);
                Head.localRotation = headLocal; // la primera persona del espectador mira por acá: al dibujar, ve el papel
                pose.Tick(dt, headLocal, leftWrist, rightWrist, false, false, default, Canvas != null, Canvas != null || pen != null);
            }
        }

        // ================================================================ acciones

        private void RunAction(float dt)
        {
            if (index >= actions.Length) return;
            TrailerActionSpec a = actions[index];
            if (!actionStarted) { actionStarted = true; actionTime = 0f; Begin(a); }
            actionTime += dt;
            bool done;
            switch (a.type)
            {
                case "walk":
                {
                    Vector3 p = transform.position, to = anchor + TrailerMath.Vec(a.to);
                    Vector3 dir = to - p; dir.y = 0f;
                    if (dir.sqrMagnitude > 0.01f) yaw = TrailerMath.TurnTowards(yaw, TrailerMath.YawOf(dir), TurnSpeed * dt);
                    done = TrailerMath.Step(ref p, to, a.speed, dt);
                    transform.position = p;
                    break;
                }
                case "face":
                    yaw = TrailerMath.TurnTowards(yaw, a.yaw, TurnSpeed * dt);
                    done = Mathf.Abs(Mathf.DeltaAngle(yaw, a.yaw)) < 0.5f && actionTime >= a.seconds;
                    break;
                case "draw":
                    done = StepDraw(Mathf.Clamp01(actionTime / Mathf.Max(0.1f, a.seconds)));
                    break;
                case "cast":
                    if (hasAim)
                    {
                        Vector3 dir = aim - transform.position; dir.y = 0f;
                        if (dir.sqrMagnitude > 0.01f) yaw = TrailerMath.TurnTowards(yaw, TrailerMath.YawOf(dir), TurnSpeed * dt);
                    }
                    if (!castDone && actionTime >= RaiseSeconds) { castDone = true; Cast(); sinceCast = 0f; }
                    done = actionTime >= RaiseSeconds + CastHold;
                    break;
                default: // idle
                    done = actionTime >= a.seconds;
                    break;
            }
            if (!done) return;
            End(a);
            index++;
            actionStarted = false;
        }

        private void Begin(TrailerActionSpec a)
        {
            if (a.type == "draw") { presentTarget = 0f; loweredTarget = 0f; ReleaseToFloat(); BeginDraw(a); }
            else if (a.type == "cast")
            {
                castDone = false;
                hasAim = a.at != null && a.at.Length >= 2;
                aim = hasAim ? anchor + TrailerMath.Vec(a.at) : Vector3.zero;
                presentTarget = 1f;
                loweredTarget = 0f;
            }
        }

        private void End(TrailerActionSpec a)
        {
            if (a.type == "draw") drawing = false;
            else if (a.type == "cast") { presentTarget = 0f; loweredTarget = 1f; }
        }

        // ================================================================ dibujo

        private void BeginDraw(TrailerActionSpec a)
        {
            seal.Clear();
            drawnStroke = 0; drawnPoints = 0;
            if (Canvas == null || caster == null || caster.Glyphs == null) return;
            var def = new SpellDef { Sigil = a.sigil, GapDeg = a.gap };
            if (a.signs != null)
                foreach (var s in a.signs) def.Signs.Add(new SpellSign(s.id, s.angle, s.turn));
            var dictionary = caster.Glyphs;
            List<List<Vector2>> ring = SpellStrokeBuilder.Build(def, id =>
            {
                if (string.IsNullOrEmpty(id)) return null;
                var g = dictionary.Get(id);
                return g != null ? g.TemplateStrokes : null;
            });
            Vector2 iso = Canvas.UvToIsotropic;
            for (int s = 0; s < ring.Count; s++)
            {
                var uv = new List<Vector2>(ring[s].Count);
                for (int i = 0; i < ring[s].Count; i++) uv.Add(TrailerMath.RingToUv(ring[s][i], iso));
                seal.Add(uv);
            }
            sealLength = TrailerMath.TotalLength(seal);
            Canvas.Clear();
            Canvas.NoteInkViewer(Head.position);
            drawing = true;
        }

        /// <summary>Avanza la pluma hasta <paramref name="progress"/>: pinta en el acto y, al cerrar cada trazo, lo suma a la sesión.</summary>
        private bool StepDraw(float progress)
        {
            if (Canvas == null || seal.Count == 0) return progress >= 1f;
            TrailerMath.PenProgress(seal, sealLength, TrailerMath.Ease(progress), out int stroke, out int points);
            while (drawnStroke < seal.Count && (drawnStroke < stroke || (drawnStroke == stroke && drawnPoints < points)))
            {
                var pts = seal[drawnStroke];
                int upTo = drawnStroke < stroke ? pts.Count : points;
                for (int i = drawnPoints; i < upTo; i++)
                {
                    Canvas.DrawAt(pts[i], i == 0, InkWidth);
                    penUv = pts[i];
                }
                drawnPoints = upTo;
                if (drawnPoints >= pts.Count)
                {
                    var done = new Stroke();
                    for (int i = 0; i < pts.Count; i++) done.AddPoint(pts[i]);
                    Canvas.Session.AddStroke(done);
                    drawnStroke++;
                    drawnPoints = 0;
                }
                else break;
            }
            return drawnStroke >= seal.Count;
        }

        private void Cast()
        {
            if (Canvas == null || caster == null || Canvas.Session.IsEmpty) return;
            Compiler.SpellIR spell = caster.Cast(Canvas, this);
            Casts++;
            LastCastValid = spell.valid && spell.active ? 1 : 0;
            if (LastCastValid == 1) cheers++; // el Brushbuddy festeja
            Debug.Log($"[Trailer] {name} lanza: valido {spell.valid}, activo {spell.active}, elemento {spell.element}");
        }

        // ================================================================ repetición de la partida grabada (Docs/TRAILER_GUION.md)

        private TrailerSession replay;
        private float replayClock, replayEnd, replayTurnDeg, lastInkAt = -99f;
        private Vector3 replayOrigin, replayPlace;
        private int replayInk, replayEvent, shownCanvas = -1;
        private bool replayCanvasOn, replayStarted;
        /// <summary>Más lejos que esto (m, en el piso) el lienzo grabado era del mundo: el papel del fantasma va a <see cref="ReplayHoldReach"/>.</summary>
        private const float ReplayMaxReach = 0.7f, ReplayHoldReach = 0.5f;
        private Vector3 replayCenter, replayRight, replayUp;
        /// <summary>Trazos de cada lienzo grabado (por índice de lienzo): el fantasma tiene un solo papel y muestra el último que usó.</summary>
        private readonly List<List<List<Vector2>>> replayStrokes = new List<List<List<Vector2>>>();
        private readonly List<float> replayWidths = new List<float>();

        /// <summary>Carga la partida y deja al fantasma en su primer cuadro (lo que pasó antes de <c>replayFrom</c> se aplica sin lanzar).</summary>
        private void SetupReplay(TrailerActorSpec spec, Vector3 start)
        {
            string path = System.IO.Path.Combine(Application.dataPath, "..", "Recordings", spec.replay + ".json");
            replay = TrailerSession.Load(path);
            if (replay == null || replay.frames.Count == 0)
            {
                Debug.LogWarning($"[Trailer] {spec.name}: no está la partida {path}; queda quieto.", this);
                replay = null;
                return;
            }
            replayClock = Mathf.Max(0f, spec.replayFrom);
            replayEnd = spec.replayTo > 0f ? spec.replayTo : replay.seconds;
            replayTurnDeg = spec.replayTurn;
            SessionFrame f0 = TrailerSessionMath.Sample(replay.frames, replayClock);
            replayOrigin = f0.root;
            replayPlace = spec.start != null && spec.start.Length >= 2 ? GroundFromAbove(start) : f0.root;
            yaw = f0.yaw + replayTurnDeg;
            transform.SetPositionAndRotation(ReplayPoint(f0.root), Quaternion.Euler(0f, yaw, 0f));
        }

        private int[] ReplayLook(int variant)
        {
            var counts = new int[6];
            for (int i = 0; i < 6; i++) counts[i] = AvatarAppearance.Count((AvatarOption)i);
            return TrailerSessionMath.LookVariant(replay.look, variant, counts);
        }

        /// <summary>Posición grabada llevada al lugar del fantasma (la altura sigue a la grabación: saltos y vuelos incluidos).</summary>
        private Vector3 ReplayPoint(Vector3 recorded)
        {
            Vector3 p = TrailerSessionMath.Relocate(recorded, replayOrigin, replayPlace, replayTurnDeg);
            p.y = recorded.y + (replayPlace.y - replayOrigin.y);
            return p;
        }

        private void AdvanceReplay(float dt)
        {
            bool first = !replayStarted;
            replayStarted = true;
            if (!first && replayClock < replayEnd) replayClock = Mathf.Min(replayEnd, replayClock + dt);
            // tinta y eventos hasta ahora (al empezar, lo anterior a replayFrom sin lanzar)
            while (replayInk < replay.ink.Count || replayEvent < replay.events.Count)
            {
                float ti = replayInk < replay.ink.Count ? replay.ink[replayInk].t : float.MaxValue;
                float te = replayEvent < replay.events.Count ? replay.events[replayEvent].t : float.MaxValue;
                if (Mathf.Min(ti, te) > replayClock) break;
                if (ti <= te) ApplyInk(replay.ink[replayInk++]);
                else ApplyEvent(replay.events[replayEvent++], !first);
            }

            SessionFrame f = TrailerSessionMath.Sample(replay.frames, replayClock);
            yaw = f.yaw + replayTurnDeg;
            Quaternion body = Quaternion.Euler(0f, yaw, 0f);
            transform.SetPositionAndRotation(ReplayPoint(f.root), body);
            replayCanvasOn = f.canvas >= 0 && Canvas != null;
            if (replayCanvasOn)
            {
                if (f.canvas != shownCanvas) ShowCanvas(f.canvas);
                // un atril o un lienzo del mundo queda lejos del cuerpo: el fantasma lo dibuja en su hoja, en las manos, con la misma orientación
                Vector3 c = f.canvasCenter;
                var flat = new Vector3(c.x, 0f, c.z);
                if (flat.magnitude > ReplayMaxReach) { c = flat.normalized * ReplayHoldReach; c.y = Mathf.Clamp(f.canvasCenter.y, 0.2f, 0.65f); }
                replayCenter = transform.position + body * c;
                replayRight = body * f.canvasAxisX;
                replayUp = body * f.canvasAxisY;
            }
            drawing = replayClock - lastInkAt < 0.3f;
            float k = 1f - Mathf.Exp(-CanvasRate * dt);
            present = 0f;
            lowered = Mathf.Lerp(lowered, replayCanvasOn ? 0f : 1f, first ? 1f : k);
            PlaceCanvas();
            UpdateHands(dt);
            UpdatePenMotes(dt);
            UpdateBuddy(dt, first);
            if (pose != null)
            {
                Quaternion headLocal = Quaternion.Euler(f.pitch, f.lookYaw, 0f);
                Head.localRotation = headLocal;
                pose.Tick(dt, headLocal, leftWrist, rightWrist, false, false, default, Canvas != null, Canvas != null || pen != null);
            }
        }

        private List<List<Vector2>> StrokesOf(int canvas)
        {
            while (replayStrokes.Count <= canvas) { replayStrokes.Add(new List<List<Vector2>>()); replayWidths.Add(0f); }
            return replayStrokes[canvas];
        }

        private void ApplyInk(SessionInk ink)
        {
            List<List<Vector2>> strokes = StrokesOf(ink.canvas);
            while (strokes.Count <= ink.stroke) strokes.Add(new List<Vector2>());
            List<Vector2> pts = strokes[ink.stroke];
            if (ink.from == 0) pts.Clear();
            else if (pts.Count > ink.from) pts.RemoveRange(ink.from, pts.Count - ink.from);
            int before = pts.Count;
            pts.AddRange(ink.points);
            replayWidths[ink.canvas] = ink.width;
            lastInkAt = ink.t;
            if (Canvas == null) return;
            if (ink.canvas != shownCanvas) { ShowCanvas(ink.canvas); return; } // ShowCanvas ya lo pinta todo
            float w = ink.width > 0f ? ink.width : InkWidth;
            for (int i = before; i < pts.Count; i++) Canvas.DrawAt(pts[i], i == 0, w);
            penUv = pts[pts.Count - 1];
            SyncSession(ink.canvas);
        }

        private void ApplyEvent(SessionEvent e, bool live)
        {
            if (e.type == "trim" && e.canvas >= 0)
            {
                List<List<Vector2>> strokes = StrokesOf(e.canvas);
                if (strokes.Count > e.keep) strokes.RemoveRange(e.keep, strokes.Count - e.keep);
                if (e.canvas == shownCanvas) ShowCanvas(e.canvas);
            }
            else if (e.type == "cast" && live && e.canvas >= 0)
            {
                if (e.canvas != shownCanvas) ShowCanvas(e.canvas);
                Cast();
                sinceCast = 0f;
            }
        }

        /// <summary>Vuelve a pintar el papel con los trazos del lienzo grabado <paramref name="canvas"/> y arma su sesión.</summary>
        private void ShowCanvas(int canvas)
        {
            shownCanvas = canvas;
            if (Canvas == null) return;
            Canvas.Clear();
            List<List<Vector2>> strokes = StrokesOf(canvas);
            float w = replayWidths[canvas] > 0f ? replayWidths[canvas] : InkWidth;
            for (int s = 0; s < strokes.Count; s++)
                for (int i = 0; i < strokes[s].Count; i++) Canvas.DrawAt(strokes[s][i], i == 0, w);
            SyncSession(canvas);
        }

        /// <summary>La sesión del papel (lo que reconoce el lanzamiento) igual a los trazos grabados del lienzo.</summary>
        private void SyncSession(int canvas)
        {
            List<List<Vector2>> strokes = StrokesOf(canvas);
            DrawingSession session = Canvas.Session;
            while (session.Strokes.Count > strokes.Count) session.Strokes.RemoveAt(session.Strokes.Count - 1);
            for (int s = 0; s < strokes.Count; s++)
            {
                if (s >= session.Strokes.Count) { var st = new Stroke(); st.Points.AddRange(strokes[s]); session.AddStroke(st); continue; }
                List<Vector2> have = session.Strokes[s].Points;
                if (have.Count != strokes[s].Count) { have.Clear(); have.AddRange(strokes[s]); }
            }
            session.MarkChanged();
        }

        /// <summary>Gira el papel para que sus ejes de UV queden como los del lienzo grabado y su centro en <paramref name="center"/>.</summary>
        private void AlignCanvas(Vector3 center, Vector3 axisX, Vector3 axisY)
        {
            Transform t = Canvas.transform;
            t.rotation = Quaternion.identity;
            Vector3 ux = t.InverseTransformDirection(Canvas.UVToWorld(new Vector2(1f, 0.5f)) - Canvas.UVToWorld(new Vector2(0f, 0.5f)));
            Vector3 uy = t.InverseTransformDirection(Canvas.UVToWorld(new Vector2(0.5f, 1f)) - Canvas.UVToWorld(new Vector2(0.5f, 0f)));
            Quaternion from = Quaternion.LookRotation(Vector3.Cross(ux, uy), uy);
            Quaternion to = Quaternion.LookRotation(Vector3.Cross(axisX, axisY), axisY);
            t.rotation = to * Quaternion.Inverse(from);
            t.position += center - Canvas.UVToWorld(new Vector2(0.5f, 0.5f));
        }

        // ================================================================ cuerpo, lienzo y pluma

        /// <summary>
        /// Apoya la raíz en el piso (la raíz va a <see cref="feetOffset"/> sobre los pies, como el jugador): rayo hacia abajo desde la
        /// altura de las rodillas, así sube escalones y no se sube a los techos ni a las copas. Si no encuentra piso (la altura de los
        /// datos quedó debajo del terreno), busca desde arriba.
        /// </summary>
        private Vector3 Ground(Vector3 p)
        {
            Vector3 from = new Vector3(p.x, p.y - feetOffset + 0.6f, p.z);
            if (Physics.Raycast(from, Vector3.down, out RaycastHit hit, 20f, ~0, QueryTriggerInteraction.Ignore))
            {
                p.y = hit.point.y + feetOffset;
                return p;
            }
            return GroundFromAbove(p);
        }

        private Vector3 GroundFromAbove(Vector3 p) => GroundBelow(p, feetOffset);

        /// <summary>
        /// Piso más bajo con cara hacia arriba bajo el punto, mirando desde 60 m (pasa por debajo de copas y techos), más
        /// <paramref name="feetOffset"/>. Si no hay piso, devuelve el punto.
        /// </summary>
        public static Vector3 GroundBelow(Vector3 p, float feetOffset)
        {
            int n = Physics.RaycastNonAlloc(new Vector3(p.x, p.y + 60f, p.z), Vector3.down, GroundHits, 200f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.PositiveInfinity;
            for (int i = 0; i < n; i++)
                if (GroundHits[i].normal.y > 0.6f && GroundHits[i].point.y < best) best = GroundHits[i].point.y;
            if (!float.IsPositiveInfinity(best)) p.y = best + feetOffset;
            return p;
        }

        private static readonly RaycastHit[] GroundHits = new RaycastHit[32];

        private void PlaceCanvas()
        {
            if (Canvas == null) return;
            if (replay != null && replayCanvasOn) { AlignCanvas(replayCenter, replayRight, replayUp); return; }
            Transform t = Canvas.transform;
            Quaternion body = Quaternion.Euler(0f, floating ? floatYaw : yaw, 0f);
            Vector3 basePos = floating ? floatAt : transform.position;
            // sostenido para dibujar -> de frente para lanzar -> bajo al costado después; flotando, quieto donde lo soltó
            Vector3 drawHold = FirstPersonView ? FirstPersonHold : CanvasHold;
            float drawTilt = FirstPersonView ? FirstPersonTilt : CanvasTilt;
            Vector3 hold = floating ? Vector3.zero : Vector3.Lerp(Vector3.Lerp(drawHold, CanvasPresent, present), CanvasLowered, lowered);
            float tilt = floating ? FloatTilt : Mathf.Lerp(Mathf.Lerp(drawTilt, PresentTilt, present), LoweredTilt, lowered);
            float drawYaw = FirstPersonView ? 0f : DrawYaw;
            Quaternion turn = Quaternion.Euler(0f, floating ? 0f : Mathf.Lerp(Mathf.Lerp(drawYaw, 0f, present), LoweredYaw, lowered), 0f);
            t.position = basePos + body * hold;
            // ejes UV del lienzo -> derecha y arriba (inclinado hacia atrás) del actor, en marco local de la malla. La cara con tinta
            // mira al actor: el eje X de la UV va a su izquierda (con X a la derecha la tinta quedaba del lado de afuera y parecía
            // que dibujaba en el dorso; visto por Tamara).
            Vector3 right = body * (turn * Vector3.left);
            Vector3 up = body * (turn * (Quaternion.Euler(-tilt, 0f, 0f) * Vector3.up));
            t.rotation = Quaternion.identity;
            Vector3 ux = t.InverseTransformDirection(Canvas.UVToWorld(new Vector2(1f, 0.5f)) - Canvas.UVToWorld(new Vector2(0f, 0.5f)));
            Vector3 uy = t.InverseTransformDirection(Canvas.UVToWorld(new Vector2(0.5f, 1f)) - Canvas.UVToWorld(new Vector2(0.5f, 0f)));
            Quaternion from = Quaternion.LookRotation(Vector3.Cross(ux, uy), uy);
            Quaternion to = Quaternion.LookRotation(Vector3.Cross(right, up), up);
            t.rotation = to * Quaternion.Inverse(from);
            t.position += basePos + body * hold - Canvas.UVToWorld(new Vector2(0.5f, 0.5f));
        }

        /// <summary>Lienzo flotando: delante del pecho, derecho (un poco hacia atrás), donde estaba el actor al empezar a dibujar.</summary>
        private static readonly Vector3 FloatOffset = new Vector3(0f, 0.38f, 0.5f);
        private const float FloatTilt = 8f;
        private bool floatHold, floating;
        private Vector3 floatAt;
        private float floatYaw;

        private void ReleaseToFloat()
        {
            if (!floatHold || floating || Canvas == null) return;
            floating = true;
            floatYaw = yaw;
            floatAt = transform.position + Quaternion.Euler(0f, yaw, 0f) * FloatOffset;
        }

        private void UpdateHands(float dt)
        {
            Vector3 targetLeft = RestLeft, targetRight = RestRight;
            if (Canvas != null)
            {
                // la mano izquierda toma el borde que le queda a la izquierda (la X de la UV va hacia ahí); flotando, cuelga
                if (!floating) targetLeft = transform.InverseTransformPoint(Canvas.UVToWorld(new Vector2(0.98f, 0.35f)));
            }
            // con el lienzo abajo, la mano de la pluma cuelga suelta
            bool penOnCanvas = Canvas != null && lowered < 0.5f;
            Vector3 tipWorld = penOnCanvas ? Canvas.UVToWorld(drawing ? penUv : new Vector2(0.15f, 0.2f)) : transform.TransformPoint(RestRight);
            Vector3 toward = (Head.position - tipWorld).normalized;
            if (penOnCanvas)
            {
                Vector3 tipOff = tipWorld + toward * (drawing ? 0.0f : 0.06f);
                targetRight = transform.InverseTransformPoint(tipOff + (toward + Vector3.down * 0.4f).normalized * WristFromTip);
                tipWorld = tipOff;
            }
            float k = 1f - Mathf.Exp(-18f * dt);
            leftWrist = Vector3.Lerp(leftWrist, targetLeft, k);
            rightWrist = Vector3.Lerp(rightWrist, targetRight, k);
            SecondaryHand.localPosition = leftWrist;
            MainHand.localPosition = rightWrist;
            if (pen != null)
            {
                // la punta en el papel y el cuerpo de la pluma hacia la muñeca
                Vector3 wrist = transform.TransformPoint(rightWrist);
                Vector3 axis = (tipWorld - wrist).normalized;
                if (axis.sqrMagnitude < 0.5f) axis = transform.forward;
                pen.rotation = Quaternion.FromToRotation(pen.TransformDirection(penAxisLocal), axis) * pen.rotation;
                pen.position += tipWorld - pen.TransformPoint(penTipLocal);
            }
        }

        private DrawingCanvas CloneCanvas(string sourceName)
        {
            GameObject source = string.IsNullOrEmpty(sourceName) ? null : GameObject.Find(sourceName);
            if (source == null || source.GetComponent<DrawingCanvas>() == null)
            {
                var any = FindFirstObjectByType<DrawingCanvas>();
                source = any != null ? any.gameObject : null;
            }
            if (source == null) { Debug.LogWarning($"[Trailer] {name}: no hay lienzo para clonar ({sourceName})."); return null; }
            GameObject copy = CloneStripped(source, typeof(DrawingCanvas));
            copy.name = name + "_Lienzo";
            var canvas = copy.GetComponent<DrawingCanvas>();
            Vector2 size = canvas.WorldSize;
            float side = Mathf.Max(size.x, size.y);
            if (side > 1e-4f) copy.transform.localScale *= CanvasSide / side;
            return canvas;
        }

        private Transform ClonePen()
        {
            PhysicalTool tool = null;
            GameObject named = GameObject.Find("Pen");
            if (named != null) tool = named.GetComponent<PhysicalTool>();
            if (tool == null || !tool.TryGetPenTip(out _, out _))
            {
                tool = null;
                foreach (var t in FindObjectsByType<PhysicalTool>(FindObjectsSortMode.None))
                    if (t.TryGetPenTip(out _, out _)) { tool = t; break; }
            }
            if (tool == null) return null;
            tool.TryGetPenTip(out Vector3 tip, out Vector3 dir);
            Transform src = tool.transform;
            penTipLocal = src.InverseTransformPoint(tip);
            penAxisLocal = src.InverseTransformDirection(dir).normalized;
            GameObject copy = CloneStripped(tool.gameObject, null);
            copy.name = name + "_Pluma";
            return copy.transform;
        }

        /// <summary>
        /// Copia solo visual de un objeto de la escena: se clona apagado (no corre el Awake de nadie), se le sacan los componentes
        /// salvo malla, renderers y <paramref name="keep"/>, y recién ahí se prende. Sin física ni interacción.
        /// </summary>
        private GameObject CloneStripped(GameObject source, System.Type keep)
        {
            bool was = source.activeSelf;
            source.SetActive(false);
            GameObject copy = Instantiate(source, transform.parent, false);
            source.SetActive(was);
            copy.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
            copy.transform.localScale = source.transform.lossyScale;
            // Primero los scripts (de atrás para adelante: los que se agregaron después suelen depender de los anteriores) y después
            // física, audio y el resto, para que ningún RequireComponent frene un borrado.
            Component[] all = copy.GetComponentsInChildren<Component>(true);
            for (int pass = 0; pass < 2; pass++)
                for (int i = all.Length - 1; i >= 0; i--)
                {
                    Component c = all[i];
                    if (c == null || c is Transform || c is MeshFilter || c is Renderer) continue;
                    if (keep != null && keep.IsInstanceOfType(c) && c.gameObject == copy) continue;
                    if ((pass == 0) != (c is MonoBehaviour)) continue;
                    DestroyImmediate(c);
                }
            copy.SetActive(true);
            return copy;
        }

        private void OnDestroy()
        {
            if (Canvas != null) Destroy(Canvas.gameObject);
            if (pen != null) Destroy(pen.gameObject);
            if (buddy != null) Destroy(buddy.gameObject);
        }

        // ================================================================ magia alrededor

        /// <summary>Mientras dibuja, la punta de la pluma suelta motas de luz (las mismas del rastro de la herramienta perdida).</summary>
        private void UpdatePenMotes(float dt)
        {
            if (!drawing || Canvas == null || pen == null) { moteDebt = 0f; return; }
            moteDebt += PenMotesPerSecond * dt;
            Vector3 tip = pen.TransformPoint(penTipLocal);
            while (moteDebt >= 1f)
            {
                moteDebt -= 1f;
                SpellSimulator.Player.LostToolBeacon.EmitMote(tip, Vector3.zero);
            }
        }

        /// <summary>El Brushbuddy camina a un costado del actor, se queda mirándolo cuando está quieto y festeja cada hechizo válido.</summary>
        private void UpdateBuddy(float dt, bool snap)
        {
            if (buddy == null) return;
            Vector3 pos = transform.position;
            float speed = dt > 0f ? Vector3.ProjectOnPlane(pos - lastPos, Vector3.up).magnitude / dt : 0f;
            lastPos = pos;
            stillTime = speed < BuddyStillSpeed ? stillTime + dt : 0f;
            Vector3 local = new Vector3(BuddyOffset.x * buddySide, 0f, BuddyOffset.z);
            Vector3 at = GroundBelow(transform.TransformPoint(local), 0f);
            Vector3 look = stillTime > 0.6f ? Head.position - at : transform.forward;
            look.y = 0f;
            Quaternion rot = look.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(look.normalized, Vector3.up) : transform.rotation;
            var state = speed >= BuddyStillSpeed ? SpellSimulator.World.Companion.BuddyState.Follow : SpellSimulator.World.Companion.BuddyState.Idle;
            buddy.SetTarget(at, rot, state, speed, stillTime, stillTime > 0.6f, cheers, 0);
        }
    }
}
