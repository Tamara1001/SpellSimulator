using SpellSimulator.Casting;
using SpellSimulator.Core;
using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Anillos de un portal (Windowway, como en Witch Hat Atelier). En reposo muestran el código del propio portal; si un
    /// jugador los gira hasta formar el código de OTRO portal, se abre la ruta entre los dos (30 s, la maneja
    /// <see cref="Portal"/>). Mientras está abierta, los anillos del destino muestran el código del origen. Al cerrarse, o si
    /// quedan en un código que no lleva a ningún lado durante <see cref="IdleReturnSeconds"/>, vuelven solos a su código.
    /// </summary>
    [RequireComponent(typeof(Portal))]
    public sealed class PortalDials : MonoBehaviour
    {
        /// <summary>Segundos quieto en un código inválido antes de volver al propio.</summary>
        public const float IdleReturnSeconds = 20f;

        [SerializeField] private PortalRing[] rings;

        private Portal portal;
        private PortalDialMath.DialLayout layout;
        private int[] own, scratch;
        private bool ready;
        private float lastTouch = -1f;

        public bool CanTurn => portal == null || portal.State == PortalState.Dormant || portal.State == PortalState.Cooldown;
        public int RingCount => rings != null ? rings.Length : 0;
        public PortalRing Ring(int i) => rings[i];

        /// <summary>Lo llama el builder (anillos de afuera hacia adentro: sigilos, signos...).</summary>
        public void Configure(PortalRing[] portalRings) => rings = portalRings;

        private void Awake() => portal = GetComponent<Portal>();

        private void OnEnable()
        {
            Portal.StateChanged += OnStateChanged;
            Portal.RouteOpened += OnRouteOpened;
        }

        private void OnDisable()
        {
            Portal.StateChanged -= OnStateChanged;
            Portal.RouteOpened -= OnRouteOpened;
        }

        private void Start()
        {
            PortalRecipes recipes = portal.Recipes;
            layout = PortalDialMath.Layout(recipes.Identities);
            own = new int[Mathf.Max(1, layout.RingCount)];
            scratch = new int[own.Length];
            ready = rings != null && rings.Length == layout.RingCount && PortalDialMath.DefaultSlots(layout, portal.Identity, own);
            if (!ready)
            {
                Debug.LogWarning($"[PortalDials] {portal.Id}: los anillos no coinciden con portals.json (reconstruir el mapa).", this);
                return;
            }
            for (int r = 0; r < rings.Length; r++)
                if (rings[r].Slots != layout.Slots(r).Length)
                {
                    ready = false;
                    Debug.LogWarning($"[PortalDials] {portal.Id}: el anillo {r} tiene {rings[r].Slots} símbolos y portals.json {layout.Slots(r).Length}.", this);
                    return;
                }
            ShowOwn(true);
        }

        /// <summary>Un jugador agarró un anillo.</summary>
        public void Touched() => lastTouch = GameClock.Time;

        /// <summary>Un anillo terminó de girar. Si lo giró un jugador y ya no se mueve ninguno, se compara el código.</summary>
        public void RingSettled(PortalRing ring)
        {
            if (!ready || !ring.MovedByUser || !CanTurn) return;
            lastTouch = GameClock.Time;
            for (int r = 0; r < rings.Length; r++)
                if (!rings[r].Settled) return;
            Selected(scratch);
            int index = PortalDialMath.Match(layout, scratch, portal.Recipes.Identities);
            if (index < 0) return;
            PortalDefinition def = portal.Recipes.Portals[index];
            if (def.Id == portal.Id) return;   // su propio código: nada que abrir
            Portal target = Portal.Find(def.Id);
            Debug.Log($"[PortalDials] {portal.Id}: código de {def.Id}", this);
            if (target == null) { Player.Hud.Notify("portal", "El portal no responde", 3f); return; }
            portal.RequestRoute(target);
        }

        /// <summary>Símbolos elegidos ahora (uno por anillo).</summary>
        public void Selected(int[] result)
        {
            for (int r = 0; r < rings.Length && r < result.Length; r++) result[r] = rings[r].SelectedSlot;
        }

        /// <summary>
        /// Gira los anillos hasta el código de <paramref name="portalId"/> como si lo hiciera un jugador (al encajar se compara y,
        /// si es otro portal, se abre la ruta). Para el harness y la depuración. False si no existe ese código.
        /// </summary>
        public bool DialTo(string portalId)
        {
            if (!ready || !CanTurn) return false;
            PortalDefinition def = portal.Recipes.Find(portalId);
            if (def == null || !PortalDialMath.DefaultSlots(layout, def.Identity, scratch)) return false;
            lastTouch = GameClock.Time;
            for (int r = 0; r < rings.Length; r++) rings[r].SetSlot(scratch[r], false, true);
            return true;
        }

        /// <summary>Vuelve al código propio (girando, o de golpe).</summary>
        public void ShowOwn(bool instant)
        {
            if (!ready) return;
            for (int r = 0; r < rings.Length; r++) rings[r].SetSlot(own[r], instant);
            lastTouch = -1f;
        }

        private void Update()
        {
            // Código que no lleva a ningún lado: al rato vuelve solo.
            if (!ready || lastTouch < 0f || portal.State != PortalState.Dormant) return;
            if (GameClock.Time - lastTouch < IdleReturnSeconds) return;
            for (int r = 0; r < rings.Length; r++)
                if (rings[r].Held) { lastTouch = GameClock.Time; return; }
            ShowOwn(false);
        }

        private void OnStateChanged(Portal changed)
        {
            if (changed != portal || !ready) return;
            if (changed.State == PortalState.Cooldown) ShowOwn(false);   // pasaron los 30 s (o se cortó la ruta)
        }

        private void OnRouteOpened(Portal from, Portal to)
        {
            if (!ready || (to != portal && from != portal)) return;
            // El destino muestra el código del origen, como si alguien lo hubiera marcado de este lado. El origen muestra el del destino:
            // en el que marcó ya está así; en red, los demás jugadores ven los anillos girar al código que se marcó.
            Portal other = to == portal ? from : to;
            if (other == null || !PortalDialMath.DefaultSlots(layout, other.Identity, scratch)) return;
            for (int r = 0; r < rings.Length; r++) rings[r].SetSlot(scratch[r], false);
        }
    }
}
