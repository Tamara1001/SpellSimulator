using System.Text;
using TMPro;
using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.Interfaces;
using SpellSimulator.Player;
using SpellSimulator.Reactions;
using SpellSimulator.UI;
using DrawingCanvas = SpellSimulator.Canvas.DrawingCanvas;

namespace SpellSimulator.Lab
{
    /// <summary>
    /// Lentes de tinta, placa de objeto (lentes22): con las lentes puestas, el objeto que se mira de frente muestra encima pocas lineas:
    /// nombre y masa, y si arde, si esta mojado, si se puede escribir encima, si es un tintero, si su sello se lanza con un golpe o de
    /// que elemento es su materia. Una sola placa. Esfera de <see cref="Radius"/> desde los ojos hasta <see cref="MaxDistance"/>, a 10 Hz
    /// con SphereCastNonAlloc. Los componentes y el nombre se buscan solo al cambiar de objeto; despues solo se leen valores y el texto
    /// se rearma si cambia lo que muestra (<see cref="InkLensText.ObjectKey"/>). Las cajas del campo del laboratorio ya tienen su
    /// etiqueta (<see cref="LabGazeTagPresenter"/>, con la masa): se saltean.
    /// </summary>
    public sealed class InkLensObjectReadout : MonoBehaviour
    {
        public const float Radius = 0.12f, MaxDistance = 4f;
        private const float PollSeconds = 0.1f;
        private static readonly Vector2 PlateSize = new Vector2(0.66f, 0.15f);
        private const float TextSize = 0.26f;
        /// <summary>Altura de la placa sobre el tope del objeto (m).</summary>
        private const float Lift = 0.06f;
        private const float ScaleFromDistance = 1.5f, MaxScale = 2f;

        private readonly RaycastHit[] hits = new RaycastHit[12];
        private readonly StringBuilder text = new StringBuilder(256);
        private InkLensPlate plate;
        private Material borderMaterial, faceMaterial;
        private Camera cameraCache;
        private float nextPoll;
        private LabField field;
        private bool fieldSearched;

        // Objetivo actual y lo que se busco de el al cambiar.
        private Collider target;
        private bool targetInteresting;
        private Rigidbody body;
        private ElementReactive reactive;
        private IElementMatter matter;
        private InkLensObjectFacts facts;
        private int lastKey = int.MinValue;

        /// <summary>Objeto mirado ahora (pruebas); null si no hay placa.</summary>
        public Collider Target => targetInteresting ? target : null;

        private void Awake()
        {
            borderMaterial = InkLensPlate.NewMaterial(InkLensPlate.BorderColor);
            faceMaterial = InkLensPlate.NewMaterial(InkLensPlate.FaceColor);
            plate = new InkLensPlate(transform, "InkLensObjectPlate", PlateSize, TextSize, TextAlignmentOptions.Center, borderMaterial, faceMaterial);
        }

        private void OnDestroy()
        {
            if (borderMaterial != null) Destroy(borderMaterial);
            if (faceMaterial != null) Destroy(faceMaterial);
        }

        private void LateUpdate()
        {
            if (Time.unscaledTime < nextPoll) return;
            nextPoll = Time.unscaledTime + PollSeconds;
            if (!LabOverlay.Visible || !LabLensGate.TryGetViewer(ref cameraCache, out Vector3 eye, out Vector3 forward)) { Hide(); return; }

            Collider hit = Look(eye, forward);
            if (hit != target) Retarget(hit);
            if (!targetInteresting) { Hide(); return; }

            Refresh();
            int key = InkLensText.ObjectKey(facts);
            if (key != lastKey || !plate.Visible)
            {
                InkLensText.BuildObject(facts, text);
                plate.SetText(text);
                lastKey = key;
            }
            Bounds bounds = target.bounds;
            float distance = Vector3.Distance(bounds.center, eye);
            float scale = Mathf.Clamp(distance / ScaleFromDistance, 1f, MaxScale);
            Vector3 position = bounds.center + Vector3.up * (bounds.extents.y + Lift + PlateSize.y * 0.5f * scale);
            plate.Place(position, eye);
            plate.Transform.localScale = new Vector3(scale, scale, 1f);
            plate.Show(true);
        }

        /// <summary>El collider mas cercano en la mirada que no sea del jugador ni un trigger.</summary>
        private Collider Look(Vector3 eye, Vector3 forward)
        {
            int count = Physics.SphereCastNonAlloc(eye, Radius, forward, hits, MaxDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            IPlayerContext player = PlayerRegistry.Local;
            Transform playerRoot = player != null ? player.Root : null;
            Collider best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider c = hits[i].collider;
                // Distancia 0 = ya se tocaba al empezar (la cabeza dentro de algo): no cuenta.
                if (c == null || hits[i].distance <= 0f || hits[i].distance >= bestDistance) continue;
                if (c is CharacterController || (playerRoot != null && c.transform.IsChildOf(playerRoot))) continue;
                best = c;
                bestDistance = hits[i].distance;
            }
            return best;
        }

        /// <summary>
        /// Busca lo que se puede decir del objeto nuevo. Solo corre al cambiar de objetivo (GetComponentInParent y el nombre crean
        /// algo de basura una vez, no por cuadro).
        /// </summary>
        private void Retarget(Collider hit)
        {
            target = hit;
            targetInteresting = false;
            body = null; reactive = null; matter = null;
            facts = default;
            lastKey = int.MinValue;
            if (hit == null) return;

            body = hit.attachedRigidbody;
            GameObject root = body != null ? body.gameObject : hit.gameObject;
            if (IsLabBox(root)) return;

            reactive = root.GetComponentInParent<ElementReactive>();
            matter = root.GetComponentInParent<IElementMatter>();
            facts.Inscribable = root.GetComponentInChildren<DrawingCanvas>() != null || root.GetComponentInParent<DrawingCanvas>() != null;
            facts.InkSource = root.GetComponentInParent<IInkSource>() != null;
            facts.SealTrigger = root.GetComponentInParent<ISealTrigger>() != null;
            facts.HasMass = body != null && !body.isKinematic;
            facts.HasMaterial = reactive != null && reactive.Profile != null;
            targetInteresting = facts.HasMass || facts.HasMaterial || facts.Inscribable || facts.InkSource || facts.SealTrigger;
            if (!targetInteresting) return;

            IHudInfo info = root.GetComponentInParent<IHudInfo>();
            facts.Name = info != null && !string.IsNullOrEmpty(info.HudName) ? info.HudName : HudText.PrettyName(root.name);
            if (facts.HasMaterial && !string.IsNullOrEmpty(reactive.Profile.displayName))
            {
                string material = reactive.Profile.displayName.ToLowerInvariant();
                // «Caja de madera» ya dice el material.
                if (facts.Name.IndexOf(material, System.StringComparison.OrdinalIgnoreCase) < 0) facts.Material = material;
            }
        }

        /// <summary>Valores que cambian mientras se mira (masa, fuego, humedad): lecturas, sin allocations.</summary>
        private void Refresh()
        {
            if (body != null) facts.Mass = body.mass;
            if (facts.HasMaterial && reactive != null)
            {
                ReactiveState state = reactive.State;
                facts.Flammable = reactive.Profile.parameters.flammable;
                facts.Burning = state.Burning;
                facts.BurnProgress = state.BurnProgress;
                facts.Wetness = state.Wetness;
                facts.Broken = state.Broken;
            }
            facts.Matter = matter != null ? matter.Element : Compiler.ElementType.None;
        }

        private bool IsLabBox(GameObject root)
        {
            if (!fieldSearched) { field = FindFirstObjectByType<LabField>(); fieldSearched = true; }
            if (field == null) return false;
            for (int slot = 1; slot <= LabSpawner.MaxBoxCount; slot++)
            {
                GameObject box = field.BoxAt(slot);
                if (box != null && (box == root || root.transform.IsChildOf(box.transform))) return true;
            }
            return false;
        }

        private void Hide()
        {
            if (plate != null) plate.Show(false);
        }
    }
}
