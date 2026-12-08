using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.Interfaces;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Parte de <see cref="PlayerInteractor"/>: vista de frente en VR (agarre-vr5). Clic del stick derecho sobre un lienzo apuntado:
    /// el lienzo viene a flotar delante de los ojos (<see cref="VrCanvasView"/>); otro clic lo devuelve a donde estaba. Tambien
    /// vuelve solo al lanzarse el sello (el hechizo sale desde su lugar de siempre, no desde la cara del jugador), si se arma un
    /// sello con disparador, si el jugador se aleja o si se desactiva. Sirve para lienzos fijos (atriles, postes, piso, tutoriales)
    /// y sueltos; no para el grimorio ni para las paredes dibujables.
    /// </summary>
    public partial class PlayerInteractor
    {
        private readonly VrCanvasView vrCanvasView = new VrCanvasView();
        private DrawingCanvas vrViewCanvas;
        private World.PhysicalCanvas vrViewPhysical;
        private SpellCaster vrViewCaster;

        /// <summary>El lienzo que esta en vista de frente (null si ninguno). Lo usa el harness.</summary>
        internal DrawingCanvas VrViewCanvas => vrCanvasView.Active ? vrViewCanvas : null;

        /// <summary>El boton de la vista en VR: presenta el lienzo apuntado o devuelve el presentado.</summary>
        private void ToggleVrCanvasView()
        {
            if (vrCanvasView.Active) { EndVrCanvasView(true); return; }
            DrawingCanvas canvas = FindVrViewCanvas();
            if (canvas == null)
            {
                Hud.Notify("vrview", "Apuntá a un lienzo para traerlo delante", 2f);
                return;
            }
            PresentVrCanvas(canvas, cameraTransform);
        }

        /// <summary>Presenta ese lienzo delante de <paramref name="head"/> (el harness pasa una cabeza de prueba). False si no se puede.</summary>
        internal bool PresentVrCanvas(DrawingCanvas canvas, Transform head)
        {
            if (!IsVrViewable(canvas) || head == null) return false;
            EndVrCanvasView(true);
            vrViewCanvas = canvas;
            vrViewPhysical = canvas.GetComponent<World.PhysicalCanvas>();
            vrCanvasView.Present(canvas.transform, canvas.WorldSize, canvas.FaceNormal, canvas.CenterOffsetLocalScaled, head.position, head.forward);
            if (vrViewCaster == null) vrViewCaster = FindFirstObjectByType<SpellCaster>();
            if (vrViewCaster != null)
            {
                vrViewCaster.SpellCompiled += OnVrViewSpell;
                vrViewCaster.SealCharging += OnVrViewCharging;
                vrViewCaster.SealPhaseChanged += OnVrViewPhase;
            }
            if (PlatformDetector.IsVR) Haptics.Pulse(rayRight ? HandType.Right : HandType.Left, 0.25f, 0.06f);
            return true;
        }

        /// <summary>Termina la vista de frente: devuelve el lienzo (<paramref name="restore"/>) o lo suelta donde esta.</summary>
        internal void EndVrCanvasView(bool restore)
        {
            Unsubscribe();
            if (vrCanvasView.Active)
            {
                if (restore) vrCanvasView.Return();
                else vrCanvasView.Forget();
            }
            vrViewCanvas = null;
            vrViewPhysical = null;
        }

        /// <summary>Una vez por cuadro, despues de Update (desde el LateUpdate del contorno).</summary>
        private void TickVrCanvasView()
        {
            if (vrViewCanvas == null && !vrCanvasView.Active) return;
            vrCanvasView.Tick(transform.position, vrViewPhysical != null && vrViewPhysical.IsHeld);
            if (!vrCanvasView.Active) { Unsubscribe(); vrViewCanvas = null; vrViewPhysical = null; }
        }

        private void Unsubscribe()
        {
            if (vrViewCaster == null) return;
            vrViewCaster.SpellCompiled -= OnVrViewSpell;
            vrViewCaster.SealCharging -= OnVrViewCharging;
            vrViewCaster.SealPhaseChanged -= OnVrViewPhase;
        }

        // El sello se lanza (o empieza a cargar, o se arma): el lienzo vuelve ANTES de que salga el efecto (los eventos corren antes
        // de SpawnSpellEffect), asi el hechizo sale desde su lugar y apunta a lo que apuntaba (tutoriales con blanco, lamparas).
        internal void OnVrViewSpell(Compiler.SpellIR spell, DrawingCanvas canvas)
        {
            if (canvas != null && canvas == vrViewCanvas && spell.valid && spell.active) EndVrCanvasView(true);
        }

        private void OnVrViewCharging(SealChargeInfo info)
        {
            if (info.canvas != null && info.canvas == vrViewCanvas) EndVrCanvasView(true);
        }

        private void OnVrViewPhase(DrawingCanvas canvas, SealPhase phase)
        {
            if (canvas != null && canvas == vrViewCanvas && phase == SealPhase.Armed) EndVrCanvasView(true);
        }

        /// <summary>El lienzo apuntado por el rayo de la mano (o el del atril apuntado). Null si no hay uno que se pueda traer.</summary>
        private DrawingCanvas FindVrViewCanvas()
        {
            // Con mandos, el rayo de la mano; con las manos (el gesto del marco) o sin mandos, lo que se mira.
            Transform hand = PlatformDetector.HandsActive ? null : VrRayController;
            Ray ray = hand != null ? VrPointerRay(rayRight) : new Ray(cameraTransform.position, cameraTransform.forward);
            if (!PickHit(ray.origin, ray.direction, out RaycastHit hit)) return null;
            DrawingCanvas canvas = hit.collider.GetComponentInParent<DrawingCanvas>();
            if (canvas == null)
            {
                World.CanvasEasel easel = hit.collider.GetComponentInParent<World.CanvasEasel>();
                if (easel != null && easel.Occupant != null) canvas = easel.Occupant.GetComponent<DrawingCanvas>();
            }
            return IsVrViewable(canvas) ? canvas : null;
        }

        private bool IsVrViewable(DrawingCanvas canvas) => VrViewBlocker(canvas) == null;

        /// <summary>
        /// Por que ese lienzo no se puede traer (null si se puede): no el grimorio, no la calcomania de un sello dibujado en una
        /// pared o un objeto (<see cref="World.InscribedDecal"/>), no lo que ya se lleva en la mano. OJO: no mirar
        /// <see cref="World.Inscribable"/> en los padres: lo tienen todos los Movable (los atriles) y la Torre, y dejaba afuera a
        /// los lienzos de atril y de los tutoriales de la torre (smoke: «Easel_Door_Canvas: no se presenta»).
        /// </summary>
        internal string VrViewBlocker(DrawingCanvas canvas)
        {
            if (canvas == null) return "no hay lienzo";
            if (!canvas.isActiveAndEnabled) return "esta apagado";
            if (canvas.GetComponentInParent<Learning.Grimoire>() != null) return "es del grimorio";
            if (canvas.GetComponent<World.InscribedDecal>() != null) return "es un sello dibujado en una superficie";
            if (canvas.TryGetComponent(out World.PhysicalCanvas physical) && physical.IsHeld) return "lo tiene una mano";
            return IsInMyHands(canvas.transform) ? "lo lleva el jugador" : null;
        }
    }
}
