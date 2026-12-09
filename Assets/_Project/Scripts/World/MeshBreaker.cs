using System;
using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Reactions;

namespace SpellSimulator.World
{
    /// <summary>
    /// Wall Breaker: abre un hueco esferico en todas las estructuras <see cref="Breakable"/> que toca y deja escombros. Respeta lo
    /// <see cref="Indestructible"/> (libros, portales): no corta cerca de ellos. Registra cada corte para que la red lo repita en quien entra tarde.
    /// Se limpia con el reinicio del mundo.
    /// </summary>
    public static class MeshBreaker
    {
        /// <summary>Distancia (m) alrededor de un libro o portal donde nunca se corta.</summary>
        public const float ProtectedRadius = 1.6f;
        public const int DebrisPerCut = 14;
        /// <summary>Cortes guardados para quien entra tarde a una sala.</summary>
        public const int MaxLoggedCuts = 64;

        public struct CutRecord
        {
            public Vector3 Center;
            public float Radius;
        }

        /// <summary>(centro, radio) cada vez que se corta algo en esta maquina (la red lo anuncia).</summary>
        public static event Action<Vector3, float> Broke;
        /// <summary>Estilo de escombro del ultimo corte (audio20: madera, piedra, tejas), valido al recibir <see cref="Broke"/>.</summary>
        public static StructureBreakMath.Debris LastDebris { get; private set; }

        public static readonly List<CutRecord> Log = new List<CutRecord>();

        private static readonly List<Vector3> protectedPoints = new List<Vector3>();
        private static readonly List<Vector3> centroids = new List<Vector3>();
        private static bool subscribed;

        /// <summary>Corta la esfera. Devuelve los triangulos sacados (0 = no habia nada que romper).</summary>
        public static int Break(Vector3 center, float radius, bool announce = true)
        {
            Subscribe();
            // fisica-romper1: nunca un corte que toque los huecos de un exhibidor (DisplayStock) de un puesto: la tienda sigue andando.
            if (StructureBreak.StockNear(center, radius)) { Debug.Log($"[Romper] sin cortes en {center}: hay un exhibidor cerca"); return 0; }
            protectedPoints.Clear();
            var safe = Indestructible.All;
            for (int i = 0; i < safe.Count; i++) if (safe[i] != null) protectedPoints.Add(safe[i].transform.position);

            centroids.Clear();
            int total = 0;
            Material material = null;
            StructureBreakMath.Debris style = StructureBreakMath.Debris.Default;
            bool styled = false;
            for (int i = Breakable.All.Count - 1; i >= 0; i--)
            {
                Breakable breakable = Breakable.All[i];
                if (breakable == null) continue;
                if (breakable.Bounds.SqrDistance(center) > radius * radius) continue;
                if (StructureBreakMath.TowerProtected(breakable.name)) continue;   // fisica-romper2: de la torre solo cascara y techo
                long probe = PhysicsProbe.Begin();
                int n = breakable.Cut(center, radius, protectedPoints, ProtectedRadius, centroids, DebrisPerCut);
                PhysicsProbe.End(PhysicsProbe.Kind.BreakableCut, probe, DebrisPool.ActiveCount);
                if (n > 0 && material == null && breakable.TryGetComponent(out MeshRenderer r)) material = r.sharedMaterial;
                if (n > 0 && !styled) { style = StructureBreak.DebrisFor(breakable); styled = true; }
                total += n;
            }
            if (total == 0)
            {
                int near = 0;
                for (int i = 0; i < Breakable.All.Count; i++)
                    if (Breakable.All[i] != null && Breakable.All[i].Bounds.SqrDistance(center) <= radius * radius) near++;
                Debug.Log($"[Romper] sin cortes en {center} (radio {radius:F1}): {Breakable.All.Count} rompibles, {near} cerca, {protectedPoints.Count} protegidos");
                return 0;
            }

            SpawnDebris(material, center, style);
            Puffs.Emit(Puffs.Kind.Dust, center, Mathf.Clamp(radius * 0.6f, 0.5f, 1.2f), style == StructureBreakMath.Debris.Default ? 2 : 5);
            if (Log.Count < MaxLoggedCuts) Log.Add(new CutRecord { Center = center, Radius = radius });
            LastDebris = style;
            if (announce) Broke?.Invoke(center, radius);
            return total;
        }

        /// <summary>
        /// Saca del registro los cortes que caen en <paramref name="zone"/> (una pared que se regenero): quien entre tarde a la sala
        /// no debe ver un hueco que ya se cerro (KI-158).
        /// </summary>
        public static int ForgetCuts(Bounds zone)
        {
            int before = Log.Count;
            Log.RemoveAll(c => zone.SqrDistance(c.Center) <= c.Radius * c.Radius);
            return before - Log.Count;
        }

        /// <summary>R-27: el corte toca la esfera de la re-forma (las dos esferas se cruzan).</summary>
        public static bool Touches(CutRecord cut, Vector3 center, float radius)
        {
            float reach = cut.Radius + radius;
            return (cut.Center - center).sqrMagnitude < reach * reach;
        }

        /// <summary>
        /// R-27, crush invertido: los cortes del registro que tocan la esfera se cierran. Las estructuras que tenian alguno vuelven
        /// enteras y se recortan otra vez solo con los cortes que quedan (sin escombros). Deja en <paramref name="taken"/> los
        /// cortes cerrados, en el orden en que se hicieron, para volver a romperlos al terminar el hechizo. Devuelve cuantas
        /// estructuras rehizo. Como la regeneracion (Regrowth), corre en cada maquina; el registro de quien entra tarde los olvida.
        /// </summary>
        public static int Reform(Vector3 center, float radius, List<CutRecord> taken)
        {
            Subscribe();
            taken.Clear();
            for (int i = 0; i < Log.Count; i++) if (Touches(Log[i], center, radius)) taken.Add(Log[i]);
            if (taken.Count == 0) return 0;
            Log.RemoveAll(c => Touches(c, center, radius));

            protectedPoints.Clear();
            var safe = Indestructible.All;
            for (int i = 0; i < safe.Count; i++) if (safe[i] != null) protectedPoints.Add(safe[i].transform.position);

            int restored = 0;
            for (int i = 0; i < Breakable.All.Count; i++)
            {
                Breakable breakable = Breakable.All[i];
                if (breakable == null || !breakable.IsBroken) continue;
                Bounds bounds = breakable.Bounds;
                bool hit = false;
                for (int k = 0; k < taken.Count && !hit; k++) hit = bounds.SqrDistance(taken[k].Center) <= taken[k].Radius * taken[k].Radius;
                if (!hit) continue;
                breakable.Restore();
                restored++;
                for (int k = 0; k < Log.Count; k++)
                {
                    if (bounds.SqrDistance(Log[k].Center) > Log[k].Radius * Log[k].Radius) continue;
                    centroids.Clear();
                    breakable.Cut(Log[k].Center, Log[k].Radius, protectedPoints, ProtectedRadius, centroids, 0);
                }
            }
            if (restored > 0) Puffs.Emit(Puffs.Kind.Dust, center, Mathf.Clamp(radius, 0.6f, 2.5f), Regrowth.RegrowPuffs);
            return restored;
        }

        /// <summary>Todo vuelve a su lugar (reinicio del mundo).</summary>
        public static void RestoreAll()
        {
            for (int i = 0; i < Breakable.All.Count; i++) if (Breakable.All[i] != null) Breakable.All[i].Restore();
            Log.Clear();
            DebrisPool.ClearAll();
        }

        private static void Subscribe()
        {
            if (subscribed) return;
            subscribed = true;
            MagicWorld.WorldReset += RestoreAll;
        }

        /// <summary>
        /// Escombros desde los triángulos sacados (tope común del DebrisPool). fisica-romper1: según la estructura, tablas largas y revoque
        /// (cabañas y puestos) o piedras del color de la roca (peñascos, menhires, santuario); el resto, los bloques de siempre.
        /// </summary>
        private static void SpawnDebris(Material material, Vector3 center, StructureBreakMath.Debris style)
        {
            for (int i = 0; i < centroids.Count; i++)
            {
                Vector3 scale;
                Color color;
                float mass = 6f;
                switch (style)
                {
                    case StructureBreakMath.Debris.Wood when (i & 1) == 0:   // tabla
                        scale = new Vector3(UnityEngine.Random.Range(0.45f, 0.7f), 0.05f, UnityEngine.Random.Range(0.11f, 0.16f));
                        float w = UnityEngine.Random.Range(0.85f, 1.1f);
                        color = new Color(0.55f * w, 0.38f * w, 0.22f * w);
                        mass = 3f;
                        break;
                    case StructureBreakMath.Debris.Wood:                     // revoque
                        float p = UnityEngine.Random.Range(0.12f, 0.22f);
                        scale = new Vector3(p, p * 0.4f, p * UnityEngine.Random.Range(0.7f, 1f));
                        float c = UnityEngine.Random.Range(0.85f, 1f);
                        color = new Color(0.86f * c, 0.8f * c, 0.68f * c);
                        mass = 2f;
                        break;
                    case StructureBreakMath.Debris.Ashlar:                   // sillares de la torre (fisica-romper2)
                        float a = UnityEngine.Random.Range(0.2f, 0.32f);
                        scale = new Vector3(a * 1.6f, a * 0.8f, a);
                        float t = UnityEngine.Random.Range(0.85f, 1.05f);
                        color = new Color(0.74f * t, 0.68f * t, 0.56f * t);
                        mass = 12f;
                        break;
                    case StructureBreakMath.Debris.Tile:                     // tejas del techo de la torre
                        float l = UnityEngine.Random.Range(0.22f, 0.3f);
                        scale = new Vector3(l, 0.035f, l * 0.6f);
                        float rt = UnityEngine.Random.Range(0.8f, 1.05f);
                        color = new Color(0.66f * rt, 0.27f * rt, 0.2f * rt);
                        mass = 1.5f;
                        break;
                    case StructureBreakMath.Debris.Stone:
                        float s = UnityEngine.Random.Range(0.16f, 0.36f);
                        scale = new Vector3(s, s * UnityEngine.Random.Range(0.6f, 1f), s * UnityEngine.Random.Range(0.7f, 1f));
                        float k = UnityEngine.Random.Range(0.75f, 1.05f);
                        color = Map.ValleyShape.Rock * k;
                        color.a = 1f;
                        mass = 9f;
                        break;
                    default:
                        float size = UnityEngine.Random.Range(0.14f, 0.34f);
                        scale = new Vector3(size, size * UnityEngine.Random.Range(0.5f, 1f), size);
                        float shade = UnityEngine.Random.Range(0.45f, 0.7f);
                        color = new Color(shade, shade * 0.92f, shade * 0.8f);
                        break;
                }
                Rigidbody rb = DebrisPool.Spawn(centroids[i], UnityEngine.Random.rotation, scale, material, color, mass);
                if (rb == null) continue;
                Vector3 away = centroids[i] - center;
                rb.AddExplosionForce(6f, center, Mathf.Max(away.magnitude * 2f, 2f), 0.4f, ForceMode.Impulse);
            }
        }
    }
}
