using System;
using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Core;

namespace SpellSimulator.Parsing
{
    /// <summary>Un grupo posible de trazos de un componente: mascara de bits + su valor para la particion.</summary>
    public struct GroupHypothesis
    {
        public int Mask;
        public float Wholeness;
        public float Value;
    }

    /// <summary>
    /// Agrupado por busqueda de particiones: la afinidad propone grupos, "wholeness" (cuanto se lee como un glifo entero,
    /// lo aporta el reconocedor) y la cohesion les dan valor, y la mejor cobertura exacta de cada componente son los
    /// candidatos. Port de parser/grouping/{components,hypotheses,groupValue,partition,decomposition}.ts. Logica pura.
    /// </summary>
    public static class PartitionGrouper
    {
        // parser/grouping/constants.ts y config.recognition.grouping
        public const float SelfAffinity = 0.5f;
        public const float WholenessFloor = 0.3f;
        public const float MaxSymbolSizeNorm = 0.58f;
        public const int MaxGroupStrokes = 20;
        public const int MaxComponentStrokes = 30;
        public const float LeftoverMinWholeness = 0.4f;
        public const int LeftoverMaxSeeds = 6;
        public const int StateBudget = 100000;
        public const float WholenessWeight = 0.8f;
        public const float GroupCost = 0.02f;

        /// <summary>Grupos de trazos (sin el anillo), en orden de dibujo.</summary>
        public static List<DrawingSession> Group(DrawingSession cleaned, RingInfo ring, Func<DrawingSession, float> wholeness)
        {
            var strokes = new List<Stroke>();
            foreach (var s in cleaned.Strokes)
                if (!ring.Contains(s) && s.Points.Count > 0) strokes.Add(s);

            int n = strokes.Count;
            var bounds = new (Vector2 min, Vector2 max)[n];
            for (int i = 0; i < n; i++)
            {
                GeometryUtils.GetBounds(new[] { strokes[i] }, out var min, out var max);
                bounds[i] = (min, max);
            }
            var affinity = new float[n, n];
            for (int i = 0; i < n; i++)
                for (int j = i + 1; j < n; j++)
                    affinity[i, j] = affinity[j, i] = StrokeGrouper.Affinity(strokes[i], bounds[i], strokes[j], bounds[j], ring);

            var all = new List<int>(n);
            for (int i = 0; i < n; i++) all.Add(i);

            var groups = new List<List<int>>();
            foreach (var component in Components(all, affinity, StrokeGrouper.ComponentAffinityMin))
                foreach (var bounded in BoundedComponents(component, affinity, StrokeGrouper.ComponentAffinityMin))
                    PartitionComponent(bounded, strokes, affinity, ring, wholeness, groups);
            groups.Sort((a, b) => a[0].CompareTo(b[0]));

            var result = new List<DrawingSession>(groups.Count);
            foreach (var group in groups)
            {
                var session = Session(strokes, group);
                session.GetBounds(out Vector2 min, out Vector2 max);
                // Un grupo mas grande que un simbolo se descarta (candidatesFromGroups).
                if (Mathf.Max(max.x - min.x, max.y - min.y) / (2f * ring.Radius) <= MaxSymbolSizeNorm) result.Add(session);
            }
            return result;
        }

        private static DrawingSession Session(IReadOnlyList<Stroke> strokes, List<int> members)
        {
            var session = new DrawingSession();
            foreach (int i in members) session.AddStroke(strokes[i]);
            return session;
        }

        /// <summary>Componentes conexas con afinidad mayor o igual que el minimo, cada una ordenada.</summary>
        public static List<List<int>> Components(List<int> indexes, float[,] affinity, float minAffinity)
        {
            var visited = new HashSet<int>();
            var components = new List<List<int>>();
            var queue = new Queue<int>();
            foreach (int start in indexes)
            {
                if (!visited.Add(start)) continue;
                var component = new List<int>();
                queue.Enqueue(start);
                while (queue.Count > 0)
                {
                    int current = queue.Dequeue();
                    component.Add(current);
                    foreach (int next in indexes)
                        if (!visited.Contains(next) && affinity[current, next] >= minAffinity)
                        {
                            visited.Add(next);
                            queue.Enqueue(next);
                        }
                }
                component.Sort();
                components.Add(component);
            }
            return components;
        }

        /// <summary>Parte un componente demasiado grande exigiendo enlaces cada vez mas fuertes.</summary>
        private static IEnumerable<List<int>> BoundedComponents(List<int> component, float[,] affinity, float minAffinity)
        {
            float stricter = minAffinity + 0.2f;
            if (component.Count <= MaxComponentStrokes || stricter > 0.95f)
            {
                yield return component;
                yield break;
            }
            foreach (var piece in Components(component, affinity, stricter))
                foreach (var bounded in BoundedComponents(piece, affinity, stricter))
                    yield return bounded;
        }

        private static void PartitionComponent(List<int> component, List<Stroke> strokes, float[,] affinity, RingInfo ring,
            Func<DrawingSession, float> wholeness, List<List<int>> output)
        {
            int count = component.Count;
            if (count == 1 || count > MaxComponentStrokes)
            {
                output.Add(component);
                return;
            }

            var local = new float[count, count];
            var inkShare = new float[count];
            var bounds = new (Vector2 min, Vector2 max)[count];
            float totalInk = 0f;
            for (int a = 0; a < count; a++)
            {
                for (int b = 0; b < count; b++) local[a, b] = affinity[component[a], component[b]];
                inkShare[a] = Mathf.Max(GeometryUtils.StrokeLength(strokes[component[a]]), 1e-6f);
                totalInk += inkShare[a];
                GeometryUtils.GetBounds(new[] { strokes[component[a]] }, out var min, out var max);
                bounds[a] = (min, max);
            }
            for (int a = 0; a < count; a++) inkShare[a] /= totalInk;

            var seen = new HashSet<int>();
            var valued = new List<GroupHypothesis>();
            var members = new List<int>(count);

            void Propose(int mask)
            {
                if (mask == 0 || !seen.Add(mask)) return;
                members.Clear();
                Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
                for (int i = 0; i < count; i++)
                {
                    if ((mask & (1 << i)) == 0) continue;
                    members.Add(component[i]);
                    min = Vector2.Min(min, bounds[i].min);
                    max = Vector2.Max(max, bounds[i].max);
                }
                bool fits = members.Count <= MaxGroupStrokes &&
                            Mathf.Max(max.x - min.x, max.y - min.y) / (2f * ring.Radius) <= MaxSymbolSizeNorm;
                // Un trazo suelto siempre entra: sin el, un trazo enorme dejaria el componente sin cobertura posible.
                if (!fits && members.Count > 1) return;
                float whole = wholeness(Session(strokes, members));
                valued.Add(new GroupHypothesis { Mask = mask, Wholeness = whole, Value = GroupValue(mask, whole, local, inkShare) });
            }

            ProposeByAffinity(count, local, Propose);

            // Lo que queda del componente sin uno o dos glifos limpios tambien es candidato (proposeLeftovers).
            var clean = valued.FindAll(g => g.Wholeness >= LeftoverMinWholeness);
            clean.Sort((a, b) => b.Wholeness != a.Wholeness ? b.Wholeness.CompareTo(a.Wholeness) : a.Mask.CompareTo(b.Mask));
            if (clean.Count > LeftoverMaxSeeds) clean.RemoveRange(LeftoverMaxSeeds, clean.Count - LeftoverMaxSeeds);
            int full = FullMask(count);
            foreach (var first in clean)
            {
                Propose(full & ~first.Mask);
                foreach (var second in clean)
                    if ((second.Mask & first.Mask) == 0) Propose(full & ~first.Mask & ~second.Mask);
            }

            foreach (var group in BestPartition(count, valued))
            {
                var chosen = new List<int>();
                for (int i = 0; i < count; i++)
                    if ((group.Mask & (1 << i)) != 0) chosen.Add(component[i]);
                output.Add(chosen);
            }
        }

        private static int FullMask(int count) => (int)((1L << count) - 1);

        /// <summary>Cada trazo suelto y cada nodo del arbol de union por enlace simple (proposeByAffinity).</summary>
        public static void ProposeByAffinity(int count, float[,] affinity, Action<int> propose)
        {
            for (int i = 0; i < count; i++) propose(1 << i);

            var edges = new List<(int a, int b, float weight)>();
            for (int a = 0; a < count; a++)
                for (int b = a + 1; b < count; b++)
                    if (affinity[a, b] > 0f) edges.Add((a, b, affinity[a, b]));
            edges.Sort((x, y) => y.weight != x.weight ? y.weight.CompareTo(x.weight) : x.a != y.a ? x.a.CompareTo(y.a) : x.b.CompareTo(y.b));

            var parent = new int[count];
            var mask = new int[count];
            for (int i = 0; i < count; i++)
            {
                parent[i] = i;
                mask[i] = 1 << i;
            }
            int Find(int x) { while (parent[x] != x) x = parent[x] = parent[parent[x]]; return x; }

            foreach (var edge in edges)
            {
                int a = Find(edge.a), b = Find(edge.b);
                if (a == b) continue;
                parent[b] = a;
                mask[a] |= mask[b];
                propose(mask[a]);
            }
        }

        /// <summary>
        /// Valor de un grupo: su parte de la tinta por la mezcla de wholeness y cohesion (cuanta afinidad de cada miembro
        /// queda adentro), menos un costo fijo por grupo (groupValue).
        /// </summary>
        public static float GroupValue(int mask, float wholeness, float[,] affinity, float[] inkShare)
        {
            int count = inkShare.Length;
            float ink = 0f;
            for (int i = 0; i < count; i++)
                if ((mask & (1 << i)) != 0) ink += inkShare[i];

            float cohesion = 0f;
            for (int i = 0; i < count; i++)
            {
                if ((mask & (1 << i)) == 0) continue;
                float held = SelfAffinity, total = SelfAffinity;
                for (int other = 0; other < count; other++)
                {
                    if (other == i) continue;
                    total += affinity[i, other];
                    if ((mask & (1 << other)) != 0) held += affinity[i, other];
                }
                cohesion += inkShare[i] / ink * (held / total);
            }

            float shaped = Mathf.Clamp01((wholeness - WholenessFloor) / (1f - WholenessFloor));
            return ink * (WholenessWeight * shaped + (1f - WholenessWeight) * cohesion) - GroupCost;
        }

        /// <summary>
        /// Cobertura exacta de mayor valor total (programacion dinamica sobre mascaras). Pasado el presupuesto de estados
        /// cae a una cobertura voraz. Requiere que los trazos sueltos esten entre las hipotesis.
        /// </summary>
        public static List<GroupHypothesis> BestPartition(int count, List<GroupHypothesis> groups)
        {
            int full = FullMask(count);
            var byLowestBit = new List<GroupHypothesis>[count];
            for (int i = 0; i < count; i++) byLowestBit[i] = new List<GroupHypothesis>();
            foreach (var g in groups) byLowestBit[LowestBit(g.Mask)].Add(g);

            var memo = new Dictionary<int, (float value, GroupHypothesis choice)>();
            bool overBudget = false;

            float Solve(int covered)
            {
                if (covered == full) return 0f;
                if (memo.TryGetValue(covered, out var known)) return known.value;
                if (memo.Count > StateBudget)
                {
                    overBudget = true;
                    return float.NegativeInfinity;
                }
                float best = float.NegativeInfinity;
                GroupHypothesis choice = default;
                foreach (var group in byLowestBit[LowestBit(full & ~covered)])
                {
                    if ((group.Mask & covered) != 0) continue;
                    float value = group.Value + Solve(covered | group.Mask);
                    if (value > best)
                    {
                        best = value;
                        choice = group;
                    }
                }
                memo[covered] = (best, choice);
                return best;
            }

            float root = Solve(0);
            var chosen = new List<GroupHypothesis>();
            if (overBudget || float.IsNegativeInfinity(root))
            {
                var ranked = new List<GroupHypothesis>(groups);
                ranked.Sort((a, b) => b.Value.CompareTo(a.Value));
                int used = 0;
                foreach (var group in ranked)
                {
                    if ((group.Mask & used) != 0) continue;
                    chosen.Add(group);
                    used |= group.Mask;
                }
                return chosen;
            }
            for (int covered = 0; covered != full; covered |= chosen[chosen.Count - 1].Mask)
                chosen.Add(memo[covered].choice);
            return chosen;
        }

        private static int LowestBit(int mask)
        {
            int bit = 0;
            while ((mask & (1 << bit)) == 0) bit++;
            return bit;
        }
    }
}
