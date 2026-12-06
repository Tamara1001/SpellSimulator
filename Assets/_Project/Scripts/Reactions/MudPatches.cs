using UnityEngine;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Parches de barro que deja el agua en el suelo (FISICAS_PLAN F1): el jugador que los pisa se frena
    /// (<see cref="ElementPhysicsMath.MudSpeedFactor"/>). Arreglo fijo (sin objetos): el parche mas viejo se reemplaza; se
    /// secan solos y el reinicio del mundo los borra. La marca visual es el charco de <see cref="GroundMarks"/>.
    /// </summary>
    public static class MudPatches
    {
        public const int Max = 8;
        public const float DefaultRadius = 1.4f;
        public const float DefaultLife = 25f;

        private static readonly Vector3[] centers = new Vector3[Max];
        private static readonly float[] radii = new float[Max];
        private static readonly float[] born = new float[Max];
        private static readonly float[] lives = new float[Max];
        private static int next;
        private static bool subscribed;

        /// <summary>Se engancha a las marcas de agua del suelo y al reinicio; idempotente.</summary>
        public static void Subscribe()
        {
            if (subscribed) return;
            subscribed = true;
            GroundMarks.Marked += OnMarked;
            MagicWorld.WorldReset += Clear;
        }

        private static void OnMarked(Compiler.ElementType element, Vector3 point)
        {
            if (element != Compiler.ElementType.Water) return;
            // Agua + tierra: si hay un hechizo de tierra vivo, el barro es mas grande y dura mas.
            bool earth = false;
            var fields = Output.MagicField.Active;
            for (int i = 0; i < fields.Count; i++) if (fields[i].Element == Compiler.ElementType.Earth) { earth = true; break; }
            bool combo = ElementPhysicsMath.ComboFor(Compiler.ElementType.Water, false, 0f, earth) == ElementPhysicsMath.Combo.Mud;
            Add(point, combo ? DefaultRadius * 1.4f : DefaultRadius, combo ? DefaultLife * 1.6f : DefaultLife);
            if (combo) Puffs.Emit(Puffs.Kind.Dust, point + Vector3.up * 0.1f, 0.6f, 3);
        }

        public static void Add(Vector3 point, float radius, float life)
        {
            // Si ya hay uno encima, se refresca en vez de apilar parches.
            for (int i = 0; i < Max; i++)
            {
                if (radii[i] <= 0f || (centers[i] - point).sqrMagnitude > radius * radius * 0.25f) continue;
                born[i] = Time.time; lives[i] = Mathf.Max(lives[i], life); radii[i] = Mathf.Max(radii[i], radius);
                return;
            }
            centers[next] = point; radii[next] = radius; born[next] = Time.time; lives[next] = life;
            next = (next + 1) % Max;
        }

        /// <summary>Factor de velocidad (0.45-1) en una posicion del mundo; 1 si no hay barro. Sin allocations.</summary>
        public static float SpeedFactorAt(Vector3 position)
        {
            float factor = 1f;
            for (int i = 0; i < Max; i++)
            {
                if (radii[i] <= 0f) continue;
                Vector3 d = position - centers[i];
                d.y = 0f;
                if (Mathf.Abs(position.y - centers[i].y) > 2f) continue;
                float f = ElementPhysicsMath.MudSpeedFactor(d.magnitude, radii[i], ElementPhysicsMath.MudVigor(Time.time - born[i], lives[i]));
                if (f < factor) factor = f;
            }
            return factor;
        }

        public static void Clear()
        {
            for (int i = 0; i < Max; i++) radii[i] = 0f;
            next = 0;
        }
    }
}
