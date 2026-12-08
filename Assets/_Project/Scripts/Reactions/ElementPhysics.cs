using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Compiler;
using SpellSimulator.Output;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Efectos fisicos por elemento que MagicWorld dispara en cada tick (FISICAS_PLAN F1): hojas del viento, tinta lavada por
    /// el agua, vapor/polvo/ceniza de los combos. La respuesta de cada material es data (<see cref="MaterialProfile"/>); las
    /// cuentas estan en <see cref="ElementPhysicsMath"/>. Buffers fijos: sin allocations por tick.
    /// </summary>
    public static class ElementPhysics
    {
        private const int MaxWashed = 12;
        private static readonly Collider[] hits = new Collider[64];
        private static readonly DrawingCanvas[] washCanvas = new DrawingCanvas[MaxWashed];
        private static readonly float[] washValue = new float[MaxWashed];
        private static readonly bool[] washSeen = new bool[MaxWashed];
        private static bool initialized;

        /// <summary>Prepara el sistema (idempotente): material de las bocanadas, barro y reinicio. Lo llama MagicWorld.</summary>
        public static void Ensure(SpellOutputController output)
        {
            if (!initialized)
            {
                initialized = true;
                MudPatches.Subscribe();
                MagicWorld.WorldReset += Reset;
            }
            if (output == null) return;
            var fire = output.LookFor(ElementType.Fire);
            if (fire != null) Puffs.Ensure(fire.surfaceSmokeMaterial != null ? fire.surfaceSmokeMaterial : fire.material);
        }

        private static void Reset()
        {
            for (int i = 0; i < MaxWashed; i++) { washCanvas[i] = null; washValue[i] = 0f; }
            Puffs.Clear();
            LeafBurst.Clear();
            FoliageDrips.Clear();
        }

        /// <summary>Viento sobre un reactivo: un arbol suelta hojas viento abajo (y su copa se ralea); lo que arde se aviva y suelta brasas.</summary>
        public static void WindOnReactive(MagicField field, ElementReactive reactive, float intensity)
        {
            // follaje-reacciona: el viento le arranca hojas a la copa (se ralea y las hojas salen volando; FoliageBurn).
            bool bare = false;
            if (reactive.TryGetComponent(out FoliageBurn crown) && crown.ThinsWithElements)
            {
                crown.NoteWind(intensity, field.MainDirection);
                bare = crown.Bare;
            }
            // F2: el viento fuerte suelta las uniones de los props pre-fracturados (y las piezas salen viento abajo).
            if (!reactive.State.Broken && reactive.TryGetComponent(out FracturedProp prop) && prop.WindLoosens)
            {
                float impact = FractureMath.WindLoosenImpact(intensity, prop.TotalMass);
                if (impact > 0f)
                {
                    reactive.AddExposure(new Exposure { Impact = impact }, 1f);
                    prop.NoteWind(field.MainDirection);
                }
            }
            if (Time.time < reactive.NextLeafShed) return;
            var profile = reactive.Profile;
            Bounds b = reactive.WorldBounds;
            if (profile != null && profile.windShedsLeaves)
            {
                if (bare) return; // copa pelada: ya no le quedan hojas que soltar
                var leaves = World.AmbientLeaves.Current;
                int count = leaves != null ? ElementPhysicsMath.LeafShedCount(intensity, Rendering.ParticleBudget.Scale) : 0;
                if (count <= 0) return;
                reactive.NextLeafShed = Time.time + ElementPhysicsMath.LeafShedCooldown;
                leaves.Shed(b.center + Vector3.up * (b.extents.y * 0.5f), field.MainDirection, count, Mathf.Max(b.extents.x, b.extents.z));
                return;
            }
            var combo = ElementPhysicsMath.ComboFor(ElementType.Wind, reactive.State.Burning, reactive.State.BurnProgress, false);
            if (combo == ElementPhysicsMath.Combo.FannedFlames && intensity > 0.2f)
            {
                reactive.NextLeafShed = Time.time + ElementPhysicsMath.LeafShedCooldown * 0.6f;
                Puffs.Emit(Puffs.Kind.Ash, b.center + Vector3.up * b.extents.y, Mathf.Max(0.3f, b.extents.magnitude * 0.4f), 2);
            }
        }

        /// <summary>Cambio de fase de un reactivo: vapor al apagarse, ceniza al consumirse, polvo si lo quemado se rompe.</summary>
        public static void OnReacted(ElementReactive reactive, ReactionEvents events)
        {
            Bounds b = reactive.WorldBounds;
            float size = Mathf.Clamp(b.extents.magnitude * 0.6f, 0.3f, 1.5f);
            if ((events & ReactionEvents.Extinguished) != 0) Puffs.Emit(Puffs.Kind.Steam, b.center, size, 4);
            if ((events & ReactionEvents.BurnedOut) != 0) Puffs.Emit(Puffs.Kind.Ash, b.center, size, 4);
            if ((events & ReactionEvents.Broken) != 0)
            {
                var combo = ElementPhysicsMath.ComboFor(ElementType.Earth, false, reactive.State.BurnProgress, false);
                bool dust = reactive.Profile != null && reactive.Profile.dustWhenBurntAndHit;
                if (combo == ElementPhysicsMath.Combo.Dust && dust) Puffs.Emit(Puffs.Kind.Dust, b.center, size, 5);
            }
        }

        /// <summary>El agua de los hechizos lava la tinta de los lienzos que moja; cuando se acumula lo bastante, se borra.</summary>
        public static void WashCanvases(System.Collections.Generic.List<MagicField> fields, Casting.SpellCaster caster, float dt)
        {
            for (int i = 0; i < MaxWashed; i++) washSeen[i] = false;
            for (int f = 0; f < fields.Count; f++)
            {
                var field = fields[f];
                if (field.Element != ElementType.Water) continue;
                int n = Physics.OverlapSphereNonAlloc(field.Frame.Origin, field.ReachRadius, hits, ~0, QueryTriggerInteraction.Ignore);
                for (int h = 0; h < n; h++)
                {
                    var canvas = hits[h].GetComponentInParent<DrawingCanvas>();
                    if (canvas == null || canvas.Session.IsEmpty) continue;
                    if (field.Source != null && canvas.transform.IsChildOf(field.Source.transform)) continue; // no se lava el sello que lanza el hechizo
                    if (canvas.GetComponentInParent<Learning.Grimoire>() != null) continue;
                    float exposure = field.ExposureAt(canvas.WorldCenter);
                    if (exposure <= 0f) continue;
                    int slot = SlotFor(canvas);
                    if (slot < 0) continue;
                    washSeen[slot] = true;
                    washValue[slot] = ElementPhysicsMath.Wash(washValue[slot], exposure, dt);
                    if (washValue[slot] >= ElementPhysicsMath.WashThreshold)
                    {
                        canvas.Clear();
                        if (caster != null) caster.OnSealEdited(canvas);
                        Puffs.Emit(Puffs.Kind.Steam, canvas.WorldCenter, 0.35f, 2);
                        washCanvas[slot] = null; washValue[slot] = 0f;
                        Debug.Log($"[Mundo] El agua borro la tinta de {canvas.name}.");
                    }
                }
            }
            for (int i = 0; i < MaxWashed; i++)
            {
                if (washCanvas[i] == null || washSeen[i]) continue;
                washValue[i] = ElementPhysicsMath.Wash(washValue[i], 0f, dt);
                if (washValue[i] <= 0f) washCanvas[i] = null;
            }
        }

        private static int SlotFor(DrawingCanvas canvas)
        {
            int free = -1;
            for (int i = 0; i < MaxWashed; i++)
            {
                if (washCanvas[i] == canvas) return i;
                if (washCanvas[i] == null && free < 0) free = i;
            }
            if (free >= 0) { washCanvas[free] = canvas; washValue[free] = 0f; }
            return free;
        }
    }
}
