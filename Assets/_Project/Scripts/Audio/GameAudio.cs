using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.Combat;
using SpellSimulator.Learning;
using SpellSimulator.Compiler;
using SpellSimulator.Player;
using SpellSimulator.Reactions;
using SpellSimulator.World;
using SpellSimulator.World.Companion;

namespace SpellSimulator.Audio
{
    /// <summary>
    /// Traduce eventos del juego a sonidos (AudioDirector). Ningun sistema depende del audio: este componente escucha
    /// sus eventos. Sello preparado, lanzamiento por elemento, chisporroteo si falla, pluma/goma/trapo mientras se usan,
    /// recarga de tinta, fuego que arde (loop), apagado, roturas, salpicaduras, crateres, sellos rotos, reinicio.
    /// audio20: carga del sello, impacto del hechizo (crater), portales, roturas de estructuras por material, agarrar y soltar, daño,
    /// tinta agotada, Brushbuddy que aparece, tutorial superado y el libro en la mano en VR. Los libros, los descubrimientos y el reinicio
    /// suenan en 2D (<see cref="AudioDirector.Play2D"/>), sin buscar el oyente en cada evento.
    /// </summary>
    public class GameAudio : MonoBehaviour
    {
        [SerializeField] private SpellCaster caster;
        [SerializeField, Tooltip("Cada cuanto suena el trapo mientras se frota (s).")]
        private float ragInterval = 0.35f;

        /// <summary>Topes (s) de los sonidos que pueden llegar en rafaga: daño continuo (fuego), aviso de sin tinta.</summary>
        private const float HurtCooldown = 0.3f, InkEmptyCooldown = 2f;
        /// <summary>Un objeto soltado antes de esto (s) no suena al soltar (el empujon de la palma lo marca y lo suelta en el mismo cuadro).</summary>
        private const float MinHeldSeconds = 0.15f;

        private readonly List<PhysicalTool> ragsInUse = new List<PhysicalTool>();
        private float nextRag, nextHurt, nextInkEmpty;
        private Holdable lastHeld;
        private float lastHeldAt;

        private AudioDirector Director => AudioDirector.Instance;

        private void OnEnable()
        {
            if (caster != null)
            {
                caster.SealPhaseChanged += OnPhase;
                caster.SpellCompiled += OnCompiled;
                caster.SealCharging += OnCharging;
                caster.SealChargeEnded += OnChargeEnded;
            }
            PhysicalTool.UseChanged += OnToolUse;
            PhysicalTool.Refilled += OnRefill;
            PhysicalTool.PickedUp += OnPickUp;
            PhysicalTool.InkRanOut += OnInkRanOut;
            ElementReactive.AnyReacted += OnReacted;
            WaterVolume.Splashed += OnSplash;
            GroundMarks.Marked += OnMarked;
            SoftGround.Cratered += OnCratered;
            SealBreaker.SealBroken += OnSealBroken;
            Health.AnyDied += OnDied;
            Health.AnyDamaged += OnDamaged;
            MagicWorld.WorldReset += OnReset;
            Grimoire.Opened += OnBookOpened;
            Grimoire.Closed += OnBookClosed;
            Grimoire.PageTurned += OnPageTurned;
            VrHeldBook.OpenChanged += OnHeldBookOpen;
            VrHeldBook.PageTurned += OnPageTurned;
            LibraryBook.BookRead += OnBookRead;
            Discovery.Discovered += OnDiscovered;
            Stamp.Stamped += OnStamped;
            Stamp.Loaded += OnStampLoaded;
            Portal.Traveled += OnTraveled;
            Portal.BodyTraveled += OnBodyTraveled;
            Portal.RouteOpened += OnRouteOpened;
            MeshBreaker.Broke += OnStructureBroke;
            Holdable.AnyHeldChanged += OnHeldChanged;
            BrushbuddySpawner.Spawned += OnBuddySpawned;
            TowerTutorial.LevelPassed += OnLevelPassed;
            TowerTutorial.Completed += OnTutorialCompleted;
        }

        private void OnDisable()
        {
            if (caster != null)
            {
                caster.SealPhaseChanged -= OnPhase;
                caster.SpellCompiled -= OnCompiled;
                caster.SealCharging -= OnCharging;
                caster.SealChargeEnded -= OnChargeEnded;
            }
            PhysicalTool.UseChanged -= OnToolUse;
            PhysicalTool.Refilled -= OnRefill;
            PhysicalTool.PickedUp -= OnPickUp;
            PhysicalTool.InkRanOut -= OnInkRanOut;
            ElementReactive.AnyReacted -= OnReacted;
            WaterVolume.Splashed -= OnSplash;
            GroundMarks.Marked -= OnMarked;
            SoftGround.Cratered -= OnCratered;
            SealBreaker.SealBroken -= OnSealBroken;
            Health.AnyDied -= OnDied;
            Health.AnyDamaged -= OnDamaged;
            MagicWorld.WorldReset -= OnReset;
            Grimoire.Opened -= OnBookOpened;
            Grimoire.Closed -= OnBookClosed;
            Grimoire.PageTurned -= OnPageTurned;
            VrHeldBook.OpenChanged -= OnHeldBookOpen;
            VrHeldBook.PageTurned -= OnPageTurned;
            LibraryBook.BookRead -= OnBookRead;
            Discovery.Discovered -= OnDiscovered;
            Stamp.Stamped -= OnStamped;
            Stamp.Loaded -= OnStampLoaded;
            Portal.Traveled -= OnTraveled;
            Portal.BodyTraveled -= OnBodyTraveled;
            Portal.RouteOpened -= OnRouteOpened;
            MeshBreaker.Broke -= OnStructureBroke;
            Holdable.AnyHeldChanged -= OnHeldChanged;
            BrushbuddySpawner.Spawned -= OnBuddySpawned;
            TowerTutorial.LevelPassed -= OnLevelPassed;
            TowerTutorial.Completed -= OnTutorialCompleted;
        }

        private void Update()
        {
            if (ragsInUse.Count == 0 || Time.time < nextRag || Director == null) return;
            nextRag = Time.time + ragInterval;
            for (int i = 0; i < ragsInUse.Count; i++)
                if (ragsInUse[i] != null) Director.Play("rag_wipe", ragsInUse[i].transform.position);
        }

        // ---------------------------------------------------------------- sello

        private void OnPhase(DrawingCanvas canvas, SealPhase phase)
        {
            if ((phase == SealPhase.Prepared || phase == SealPhase.Armed) && Director != null) Director.Play("seal_prepared", canvas.transform.position);
        }

        private void OnCharging(SealChargeInfo info)
        {
            if (Director != null && info.canvas != null) Director.Play("seal_charge", info.canvas.transform.position);
        }

        private void OnChargeEnded(DrawingCanvas canvas, bool cast)
        {
            // Lanzado: ya suena el lanzamiento (OnCompiled). Cancelado (se solto o cambio el lienzo): un suspiro corto.
            if (!cast && Director != null && canvas != null) Director.Play("seal_cancel", canvas.transform.position);
        }

        private void OnCompiled(SpellIR spell, DrawingCanvas canvas)
        {
            if (Director == null) return;
            Vector3 at = canvas.transform.position;
            if (spell.valid && spell.active) Director.Play(CastCue(spell.element), at);
            else Director.Play("cast_fizzle", at); // Cast solo ocurre con el anillo cerrado: invalido = sello fallido.
        }

        public static string CastCue(ElementType element)
        {
            switch (element)
            {
                case ElementType.Fire: return "cast_fire";
                case ElementType.Water: return "cast_water";
                case ElementType.Wind: return "cast_wind";
                case ElementType.Earth: return "cast_earth";
                case ElementType.Light: return "cast_light";
                default: return "cast_fizzle";
            }
        }

        private void OnSealBroken(DrawingCanvas canvas)
        {
            if (Director != null) Director.Play("seal_break", canvas.transform.position);
        }

        // ---------------------------------------------------------------- herramientas

        private void OnToolUse(PhysicalTool tool, bool using_)
        {
            if (Director == null) return;
            if (tool.Kind == PhysicalTool.ToolKind.Rag)
            {
                if (using_) { if (!ragsInUse.Contains(tool)) ragsInUse.Add(tool); }
                else ragsInUse.Remove(tool);
                return;
            }
            if (using_) Director.StartLoop(tool, tool.Kind == PhysicalTool.ToolKind.Eraser ? "eraser_loop" : "pen_loop", tool.transform);
            else Director.StopLoop(tool);
        }

        private void OnRefill(PhysicalTool tool)
        {
            if (Director != null) Director.Play("ink_refill", tool.transform.position);
        }

        private void OnPickUp(PhysicalTool tool)
        {
            if (Director != null) Director.Play("pickup", tool.transform.position);
        }

        private void OnInkRanOut(PhysicalTool tool)
        {
            if (Director == null || Time.unscaledTime < nextInkEmpty) return;
            nextInkEmpty = Time.unscaledTime + InkEmptyCooldown;
            Director.Play("ink_empty", tool.transform.position);
        }

        // ---------------------------------------------------------------- agarrar

        private void OnHeldChanged(Holdable item, int owner)
        {
            if (Director == null || item == null) return;
            if (item.TryGetComponent(out PhysicalTool _)) return;   // las herramientas tienen su propio sonido (pickup)
            if (owner != Holdable.NoOwner)
            {
                lastHeld = item;
                lastHeldAt = Time.unscaledTime;
                Director.Play("grab", item.transform.position);
                return;
            }
            if (item == lastHeld && Time.unscaledTime - lastHeldAt < MinHeldSeconds) return;
            Director.Play("drop_item", item.transform.position);
        }

        // ---------------------------------------------------------------- mundo

        private void OnReacted(ElementReactive reactive, ReactionEvents events)
        {
            if (Director == null) return;
            Vector3 at = reactive.WorldBounds.center;
            if ((events & ReactionEvents.Ignited) != 0)
            {
                Director.Play("ignite", at);
                Director.StartLoop(reactive, "fire_loop", reactive.transform);
            }
            if ((events & (ReactionEvents.Extinguished | ReactionEvents.BurnedOut | ReactionEvents.Broken)) != 0)
                Director.StopLoop(reactive);
            if ((events & ReactionEvents.Extinguished) != 0) Director.Play("hiss", at);
            if ((events & ReactionEvents.Broken) != 0)
                Director.Play(reactive.Profile != null && reactive.Profile.element == ElementType.Earth ? "crack_stone" : "crack_wood", at);
        }

        private void OnSplash(Vector3 at, float strength)
        {
            if (Director != null) Director.Play("splash", at, Mathf.Lerp(0.4f, 1f, strength));
        }

        private void OnMarked(ElementType element, Vector3 at)
        {
            if (Director != null && element == ElementType.Earth) Director.Play("rock_rise", at);
        }

        /// <summary>Impacto del hechizo: el crater que deja en el piso blando (volumen segun el tamaño).</summary>
        private void OnCratered(Vector3 at, float radius, float depth)
        {
            if (Director != null) Director.Play("spell_impact", at, Mathf.Clamp(0.4f + radius * 0.3f, 0.4f, 1f));
        }

        /// <summary>Se rompio una estructura (cabaña, peñasco, torre): el sonido segun el material del escombro.</summary>
        private void OnStructureBroke(Vector3 center, float radius)
        {
            if (Director == null) return;
            Director.Play(BreakCue(MeshBreaker.LastDebris), center, Mathf.Clamp(0.5f + radius * 0.25f, 0.5f, 1f));
        }

        public static string BreakCue(StructureBreakMath.Debris debris)
        {
            switch (debris)
            {
                case StructureBreakMath.Debris.Wood: return "crack_wood";
                case StructureBreakMath.Debris.Tile: return "crack_tile";
                default: return "crack_stone";   // piedra, sillares y lo que no tiene estilo (peñascos, menhires)
            }
        }

        private void OnDied(Health health)
        {
            if (Director != null) Director.Play("thud", health.Center);
        }

        private void OnDamaged(Health health, float amount)
        {
            if (Director == null || Time.unscaledTime < nextHurt) return;
            nextHurt = Time.unscaledTime + HurtCooldown;
            Director.Play("hurt", health.Center, Mathf.Clamp(0.5f + amount * 0.02f, 0.5f, 1f));
        }

        // ---------------------------------------------------------------- portales

        private void OnTraveled(Portal from, Portal to)
        {
            if (Director != null) Director.Play2D("portal_travel");
        }

        private void OnBodyTraveled(Portal from, Portal to, Rigidbody body)
        {
            if (Director != null && body != null) Director.Play("portal_body", body.position);
        }

        private void OnRouteOpened(Portal origin, Portal destination)
        {
            if (Director == null) return;
            if (origin != null) Director.Play("portal_open", origin.transform.position);
            if (destination != null) Director.Play("portal_open", destination.transform.position);
        }

        // ---------------------------------------------------------------- libros y tutorial

        private void OnBookOpened() { if (Director != null) Director.Play2D("book_open"); }
        private void OnBookClosed() { if (Director != null) Director.Play2D("book_close"); }
        private void OnPageTurned() { if (Director != null) Director.Play2D("book_flip"); }
        private void OnHeldBookOpen(bool open) { if (Director != null) Director.Play2D(open ? "book_open" : "book_close"); }

        private void OnBookRead(LibraryBook book, int learned)
        {
            if (Director != null) Director.Play("book_flip", book.transform.position);
        }

        private void OnDiscovered(string glyph, string source)
        {
            if (Director != null && glyph != null) Director.Play2D("discover");
        }

        private void OnStamped(Stamp stamp, DrawingCanvas canvas)
        {
            if (Director != null) Director.Play("stamp", canvas.transform.position);
        }

        private void OnStampLoaded(Stamp stamp, string glyph)
        {
            if (Director != null) Director.Play("ui_select", stamp.transform.position);
        }

        private void OnBuddySpawned(GameObject buddy, bool local)
        {
            if (Director != null && buddy != null) Director.Play("buddy_happy", buddy.transform.position);
        }

        private void OnLevelPassed(int level) { if (Director != null) Director.Play2D("level_passed"); }
        private void OnTutorialCompleted() { if (Director != null) Director.Play2D("tutorial_complete"); }

        private void OnReset()
        {
            if (Director != null) Director.Play2D("reset_chime");
        }
    }
}
