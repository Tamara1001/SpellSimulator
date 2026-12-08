using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Rendering;
using SpellSimulator.World;
using SpellSimulator.World.Map;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Baldosas del camino (A2 de ARTE_REWORK_PLAN; más tramos en KI-206): primer tramo del camino Nexo -> laboratorio, la columna torre -> Nexo ->
    /// Archivo, un arco frente a la torre y las entradas de las zonas (<see cref="Runs"/>). Raíz "WhaTiles" con <see cref="WhaTilePath"/>
    /// (enganche de PORTALES; MapGlowTiles les pone el brillo al pisarlas y AmbientTileMotes las motitas).
    /// Arte-mapa3 (Tamara, 2026-12-08: «quedaron muy tiesas, rectas y uniformes … caminos irregulares formados por baldosas de distintos
    /// tamaños, formas e inclinaciones (tampoco te pases, optimizá)»): ya no son las baldosas rectas del FBX en fila, sino lajas de piedra
    /// gruesas de contorno irregular (<see cref="SlabVariants"/> mallas facetadas compartidas, 63-84 tris cada una), cada una con su escala,
    /// giro, corrimiento al costado e inclinación por semilla, y de vez en cuando dos lajas chicas lado a lado. Sin collider sólido: se camina
    /// sobre el piso de abajo y asoman como mucho <see cref="Rise"/> + la inclinación (no hay escalones que traben el paso, tampoco en VR).
    /// </summary>
    public static class MapWhaTiles
    {
        // Tramo: del Nexo (ValleyShape.Spawn) hacia el primer quiebre del camino al laboratorio.
        public static readonly Vector2 To = new Vector2(8f, -7f);
        private const float StartOffset = 1.4f;   // deja libre el centro del Nexo
        private const float EndOffset = 0.4f;

        // ---- lajas
        /// <summary>Mallas de laja distintas (contornos), compartidas por todas las baldosas.</summary>
        public const int SlabVariants = 6;
        /// <summary>Espesor de la laja (casi todo enterrado: se ve el canto donde el piso baja).</summary>
        private const float SlabThickness = 0.18f;
        /// <summary>El borde de arriba de la laja queda esto sobre el punto más alto del piso bajo ella.</summary>
        private const float Rise = 0.045f;
        private const float MaxStep = 0.13f;       // desnivel máximo bajo una laja, ya inclinada (más: escalón o borde de un piso, no va)
        private const float WidthMin = 0.72f, WidthMax = 1.02f;    // ancho (de costado al camino)
        private const float DepthMin = 0.46f, DepthMax = 0.76f;    // largo (a lo largo del camino)
        private const float GapMin = 0.04f, GapMax = 0.12f;        // junta de tierra entre lajas
        private const float YawJitter = 11f;       // giro respecto del camino (grados, ±)
        private const float SideWander = 0.12f;    // corrimiento al costado del eje (m, ±), con ruido suave a lo largo del tramo
        private const float TiltMax = 4.5f;        // inclinación extra (grados, ±), recortada para que el borde no suba más de TiltRise
        private const float TiltRise = 0.035f;
        private const float PairChance = 0.16f;    // a veces dos lajas chicas lado a lado en vez de una
        private static readonly Color StoneTint = new Color(0.6f, 0.58f, 0.56f);   // piedra gris (como las baldosas de antes: contrasta con la tierra)

        // Postes de farol WHA en las dos puntas del tramo, a un costado y alternados (aprobado por Tamara 2026-12-07).
        // Sin luz propia (Quest: ya hay muchas luces adicionales); el vidrio va encendido por color HDR.
        public const float PostHeight = 2.3f;
        public const float PostSide = 0.95f;       // m al costado del eje de las baldosas

        public static int Build(Transform map, Material material)
        {
            Physics.SyncTransforms();
            var root = new GameObject("WhaTiles").transform;
            root.SetParent(map, false);
            var meshes = new Mesh[SlabVariants];
            var tris = new int[SlabVariants];
            for (int v = 0; v < SlabVariants; v++) meshes[v] = SlabMesh(v, out tris[v]);

            Vector2 from = ValleyShape.Spawn;
            Vector2 dir = (To - from).normalized;
            float length = Vector2.Distance(from, To) - EndOffset;
            float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
            var renderers = new List<Renderer>();
            int n = 0, triangles = 0;
            // Tramo de la prueba A2 (Nexo -> laboratorio), con sus dos postes.
            LayRun(root, meshes, tris, material, new[] { from, To }, StartOffset, EndOffset, renderers, ref n, ref triangles);
            int first = renderers.Count;
            // KI-206 (pedido de Tamara): mas baldosas en los caminos principales, en las entradas de las zonas y frente a la torre.
            foreach (var run in Runs)
                LayRun(root, meshes, tris, material, run.points, run.start, run.end, renderers, ref n, ref triangles);
            root.gameObject.AddComponent<WhaTilePath>().Configure(renderers.ToArray());
            LanternPosts(root, material, from, dir, yaw, length);
            Debug.Log($"[Mapa] baldosas (lajas): {renderers.Count} ({first} en el tramo Nexo -> laboratorio, {renderers.Count - first} en caminos, " +
                      $"entradas y torre), {triangles} tris, {SlabVariants} mallas");
            return renderers.Count;
        }

        /// <summary>
        /// Tramos de KI-206 (polilineas en XZ, con lo que se deja libre al principio y al final). Siguen el eje de los caminos de
        /// <see cref="ValleyShape.Paths"/>: columna torre -> Nexo -> primer quiebre hacia el Archivo, un arco frente a la puerta de la torre y
        /// los ultimos metros de cada rama, donde entra a su zona. Sin postes nuevos (Quest: luces) ni baldosas sobre objetos.
        /// </summary>
        private static readonly (Vector2[] points, float start, float end)[] Runs =
        {
            // Columna: puerta de la torre (radio 6,4 desde (0, 16)) -> Nexo, y Nexo -> curva hacia el Archivo.
            (new[] { new Vector2(0f, 9.1f), new Vector2(0f, 5f), ValleyShape.Spawn }, 0f, StartOffset),
            (new[] { ValleyShape.Spawn, new Vector2(0f, -13f), new Vector2(4f, -19f) }, StartOffset, 0f),
            // Arco frente a la puerta de la torre (radio 8,3, de 135 a 225 grados de rumbo); donde cruza la columna, no se repite.
            (TowerArc(8.3f, 135f, 225f, 7), 0f, 0f),
            // Entradas de zona: los ultimos metros de cada rama, desde el borde de la zona hacia afuera.
            (new[] { new Vector2(1f, -37f), new Vector2(3.1f, -33.5f) }, 0f, 0f),              // Archivo, puerta norte
            (new[] { new Vector2(-21f, -14f), new Vector2(-16.9f, -12.2f) }, 0f, 0f),          // orilla del lago
            (new[] { new Vector2(14.2f, -7.7f), new Vector2(10f, -7.25f) }, 0f, 0f),           // laboratorio
            (new[] { new Vector2(-21.5f, -38.5f), new Vector2(-17.6f, -40.8f) }, 0f, 0f),      // campo de agua
            (new[] { new Vector2(-9f, -46f), new Vector2(-12.9f, -43.7f) }, 0f, 0f),           // Archivo, arco oeste
            (new[] { new Vector2(10.8f, -48.1f), new Vector2(9f, -46f) }, 0f, 0f),             // campo de tierra
            (new[] { new Vector2(18.7f, -37.4f), new Vector2(14.6f, -39.3f) }, 0f, 0f),        // campo de viento
            (new[] { new Vector2(-12f, -55.5f), new Vector2(-7.8f, -57f) }, 0f, 0f),           // campo de fuego (calle del bazar)
            (new[] { new Vector2(1f, 26f), new Vector2(1f, 30.5f) }, 0f, 0f),                  // torre, bajada al norte
        };

        /// <summary>Puntos de un arco alrededor de la torre (rumbo: 0 = +Z, 90 = +X).</summary>
        private static Vector2[] TowerArc(float radius, float fromDeg, float toDeg, int points)
        {
            var p = new Vector2[points];
            for (int i = 0; i < points; i++)
            {
                float a = Mathf.Lerp(fromDeg, toDeg, i / (points - 1f)) * Mathf.Deg2Rad;
                p[i] = ValleyShape.TowerCenter + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * radius;
            }
            return p;
        }

        /// <summary>Número pseudoaleatorio estable 0-1 para la laja <paramref name="n"/> y el uso <paramref name="k"/> (mismo mapa en cada Build).</summary>
        private static float Hash01(int n, int k)
        {
            unchecked
            {
                uint h = (uint)(n * 73856093) ^ (uint)(k * 19349663) ^ 0x9E3779B9u;
                h ^= h >> 16; h *= 0x7FEB352Du; h ^= h >> 15; h *= 0x846CA68Bu; h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }

        /// <summary>
        /// Lajas sobre la polilinea <paramref name="points"/>, dejando <paramref name="start"/> y <paramref name="end"/> m libres: cada una con su
        /// malla, ancho, largo, junta, giro y corrimiento al costado por semilla (a veces un par de lajas chicas). Salta las que caerían sobre
        /// una laja de otro tramo (cruces) o encima de un objeto con collider, y las que no apoyan (escalón).
        /// </summary>
        private static void LayRun(Transform root, Mesh[] meshes, int[] tris, Material material, Vector2[] points, float start, float end,
            List<Renderer> renderers, ref int n, ref int triangles)
        {
            float total = 0f;
            for (int i = 1; i < points.Length; i++) total += Vector2.Distance(points[i - 1], points[i]);
            float length = total - end;
            int runFirst = renderers.Count;
            for (float s = start; ; n++)
            {
                bool pair = Hash01(n, 1) < PairChance;
                float depth = Mathf.Lerp(DepthMin, DepthMax, Hash01(n, 2)) * (pair ? 0.85f : 1f);
                float center = s + depth * 0.5f;
                if (center + depth * 0.5f > length) break;
                s += depth + Mathf.Lerp(GapMin, GapMax, Hash01(n, 3));
                Vector2 p = PointAt(points, center, out Vector2 dir);
                Vector2 side = new Vector2(dir.y, -dir.x);
                p += side * ((Mathf.PerlinNoise(center * 0.45f, n * 0.013f + 7.3f) - 0.5f) * 2f * SideWander);
                float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                if (!pair)
                {
                    float width = Mathf.Lerp(WidthMin, WidthMax, Hash01(n, 4));
                    Lay(root, meshes, tris, material, p, yaw, width, depth, n, 0, renderers, runFirst, ref triangles);
                    continue;
                }
                // Par: dos lajas chicas a los costados del eje, cada una con su giro.
                for (int j = 0; j < 2; j++)
                {
                    float width = Mathf.Lerp(0.4f, 0.5f, Hash01(n, 10 + j));
                    float offset = (j == 0 ? -1f : 1f) * (width * 0.5f + 0.04f);
                    Lay(root, meshes, tris, material, p + side * offset, yaw, width, depth * Mathf.Lerp(0.85f, 1f, Hash01(n, 12 + j)), n, j + 1,
                        renderers, runFirst, ref triangles);
                }
            }
        }

        /// <summary>Una laja centrada en <paramref name="p"/> (XZ): elige malla, giro e inclinación por semilla, la apoya en el piso y la escala.</summary>
        private static void Lay(Transform root, Mesh[] meshes, int[] tris, Material material, Vector2 p, float yaw, float width, float depth, int n, int part,
            List<Renderer> renderers, int runFirst, ref int triangles)
        {
            if (Crowded(renderers, runFirst, p) || Blocked(p, width, depth)) return;
            int seed = n * 3 + part;
            int variant = Mathf.Min(SlabVariants - 1, (int)(Hash01(seed, 5) * SlabVariants));
            yaw += (Hash01(seed, 6) - 0.5f) * 2f * YawJitter;
            // Inclinación: hasta TiltMax, pero sin que el borde suba más de TiltRise (la laja más larga se inclina menos).
            float limit = Mathf.Min(TiltMax, Mathf.Asin(Mathf.Clamp01(TiltRise / (0.5f * Mathf.Max(width, depth)))) * Mathf.Rad2Deg);
            var tilt = Quaternion.Euler((Hash01(seed, 7) - 0.5f) * 2f * limit, 0f, (Hash01(seed, 8) - 0.5f) * 2f * limit);
            if (!FitTile(p, yaw, tilt, width * 0.5f, depth * 0.5f, out Vector3 at, out Quaternion rotation)) return;
            var go = MapBuilder.Place($"WhaTile_{renderers.Count}", root, meshes[variant], material, at, rotation);
            go.transform.localScale = new Vector3(width, 1f, depth);
            go.isStatic = false;   // PORTALES las enciende una por una
            renderers.Add(go.GetComponent<Renderer>());
            triangles += tris[variant];
        }

        /// <summary>Punto a <paramref name="s"/> m del principio de la polilinea y direccion del tramo en el que cae.</summary>
        private static Vector2 PointAt(Vector2[] points, float s, out Vector2 dir)
        {
            for (int i = 1; i < points.Length; i++)
            {
                float d = Vector2.Distance(points[i - 1], points[i]);
                dir = (points[i] - points[i - 1]).normalized;
                if (s <= d || i == points.Length - 1) return points[i - 1] + dir * Mathf.Min(s, d);
                s -= d;
            }
            dir = Vector2.up;
            return points[0];
        }

        /// <summary>Ya hay una laja de OTRO tramo cerca (donde se cruzan dos tramos no se apilan). Las del mismo tramo no cuentan: van pegadas.</summary>
        private static bool Crowded(List<Renderer> placed, int runFirst, Vector2 p)
        {
            for (int i = 0; i < runFirst; i++)
            {
                Vector3 q = placed[i].transform.position;
                if ((new Vector2(q.x, q.z) - p).sqrMagnitude < 0.5f * 0.5f) return true;
            }
            return false;
        }

        /// <summary>
        /// Apoya una laja en el piso real (arte-mapa3: en el terreno y en el piso del Archivo clippeaban). Mide el piso en el centro y en las
        /// cuatro esquinas, la inclina con la pendiente y además con <paramref name="tilt"/> (su inclinación propia, de pocos grados), y la sube
        /// hasta que el borde de arriba quede <see cref="Rise"/> m sobre la muestra más alta: nunca queda tapada y el canto grueso tapa el
        /// hueco donde el piso baja. Si el piso salta más de <see cref="MaxStep"/> bajo la laja (un escalón, el borde de un piso), no la pone.
        /// </summary>
        private static bool FitTile(Vector2 p, float yaw, Quaternion tilt, float halfWidth, float halfDepth, out Vector3 position, out Quaternion rotation)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 right = turn * Vector3.right * halfWidth, forward = turn * Vector3.forward * halfDepth;
            Vector3 c = Floor(p);
            Vector3 fr = Floor(p + XZ(right + forward)), fl = Floor(p + XZ(-right + forward));
            Vector3 br = Floor(p + XZ(right - forward)), bl = Floor(p + XZ(-right - forward));
            Vector3 normal = Vector3.Cross(fr - bl, fl - br).normalized;   // diagonales: plano medio de las cuatro esquinas
            if (normal.y < 0f) normal = -normal;
            if (normal.y < 0.85f) normal = Vector3.up;                       // más de ~30°: no es un piso, la deja derecha
            rotation = Quaternion.FromToRotation(Vector3.up, normal) * turn * tilt;
            Vector3 up = rotation * Vector3.up;
            Vector3 mid = (fr + fl + br + bl) * 0.25f;
            // Altura de cada muestra respecto del plano de la laja (que pasa por el promedio de las esquinas).
            float lift = float.NegativeInfinity, low = float.PositiveInfinity;
            foreach (Vector3 q in new[] { c, fr, fl, br, bl })
            {
                float d = Vector3.Dot(q - mid, up);
                lift = Mathf.Max(lift, d);
                low = Mathf.Min(low, d);
            }
            position = mid + up * (lift + Rise);
            return lift - low <= MaxStep && lift - low + Rise < SlabThickness;
        }

        private static Vector2 XZ(Vector3 v) => new Vector2(v.x, v.z);

        /// <summary>
        /// Piso real en un punto: lo primero sólido (no trigger) que encuentra un rayo hacia abajo entre 1,6 m arriba y 0,6 m abajo del
        /// terreno de ValleyShape (así toma también el piso del Archivo y las plataformas); si no hay nada, el terreno.
        /// </summary>
        private static Vector3 Floor(Vector2 p)
        {
            Vector3 fallback = MapBuilder.Ground(p.x, p.y);
            var from = new Vector3(p.x, fallback.y + 1.6f, p.y);
            return Physics.Raycast(from, Vector3.down, out RaycastHit hit, 2.2f, ~0, QueryTriggerInteraction.Ignore) ? hit.point : fallback;
        }

        /// <summary>Hay un collider solido (banco, cartel, roca...) entre 0,2 y 1,1 m sobre el piso donde iria la laja.</summary>
        private static bool Blocked(Vector2 p, float width, float depth)
        {
            Vector3 g = Floor(p);
            float half = Mathf.Max(width, depth) * 0.45f;
            return Physics.CheckBox(g + Vector3.up * 0.65f, new Vector3(half, 0.45f, half), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
        }

        // ---------------------------------------------------------------- malla de la laja

        /// <summary>
        /// Laja facetada de la variante <paramref name="variant"/>, de 1 x 1 m en planta (la escala del objeto le da ancho y largo) y
        /// <see cref="SlabThickness"/> de espesor, con el borde de arriba en y = 0. Contorno irregular de 9-12 puntos (rectángulo redondeado
        /// mordido), cara de arriba en abanico desde un centro apenas corrido y levantado (facetas que agarran la luz), chaflán, y canto en
        /// dos tramos con una panza (piedra partida). Sin cara de abajo (queda enterrada). Malla compartida: se guarda una vez por variante.
        /// </summary>
        private static Mesh SlabMesh(int variant, out int triangles)
        {
            int count = 9 + (int)(Hash01(variant, 20) * 4f);               // 9-12 puntos
            var outline = new Vector3[count];
            float rot = Hash01(variant, 21) * 360f / count;
            for (int i = 0; i < count; i++)
            {
                float a = (rot + (i + (Hash01(variant * 31 + i, 22) - 0.5f) * 0.75f) * 360f / count) * Mathf.Deg2Rad;
                Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                // Rectángulo redondeado (superelipse p = 6) de medio lado 0,5, mordido hasta un 26 % en cada punto (casi siempre poco).
                float r = 0.5f / Mathf.Pow(Mathf.Pow(Mathf.Abs(d.x), 6f) + Mathf.Pow(Mathf.Abs(d.y), 6f), 1f / 6f);
                r *= 1f - Mathf.Pow(Hash01(variant * 31 + i, 23), 1.6f) * 0.26f;
                outline[i] = new Vector3(d.x * r, 0f, d.y * r);
            }
            var b = new LowPolyMesh();
            b.SetDetail(DetailClassifier.Stone);
            Color top = LowPolyMesh.Jitter(StoneTint, 0.06f, variant * 13 + 5);
            Color warm = new Color(top.r * 1.04f, top.g * 1.01f, top.b * 0.95f);
            Color bevel = top * 0.88f, sideHigh = top * 0.74f, sideLow = top * 0.62f;
            var peak = new Vector3((Hash01(variant, 24) - 0.5f) * 0.18f, 0.012f, (Hash01(variant, 25) - 0.5f) * 0.18f);
            const float inset = 0.055f, chamfer = 0.022f, belly = 0.018f;
            for (int i = 0; i < count; i++)
            {
                int j = (i + 1) % count;
                Vector3 o0 = outline[i], o1 = outline[j];
                // Borde interno del chaflán: hacia el centro, a la altura del borde (y = 0) con una pizca de ruido (facetas).
                Vector3 i0 = Inset(o0, inset, Hash01(variant * 31 + i, 26)), i1 = Inset(o1, inset, Hash01(variant * 31 + j, 26));
                Vector3 e0 = o0 + Vector3.down * chamfer, e1 = o1 + Vector3.down * chamfer;
                Color face = (i & 1) == 0 ? top : warm;
                b.Tri(peak, i1, i0, face);                                        // arriba (abanico)
                b.Quad(i0, i1, e1, e0, bevel);                                    // chaflán
                Vector3 m0 = Bulge(o0, belly) + Vector3.down * (SlabThickness * 0.42f), m1 = Bulge(o1, belly) + Vector3.down * (SlabThickness * 0.42f);
                Vector3 d0 = o0 + Vector3.down * SlabThickness, d1 = o1 + Vector3.down * SlabThickness;
                b.Quad(e0, e1, m1, m0, sideHigh);                                 // canto, tramo de arriba
                b.Quad(m0, m1, d1, d0, sideLow);                                  // canto, tramo de abajo
            }
            b.ClearDetail();
            triangles = b.TriangleCount;
            return MapBuilder.SaveMesh(b.Build($"Wha_Laja_{variant}"));
        }

        private static Vector3 Inset(Vector3 p, float amount, float noise)
        {
            Vector3 flat = new Vector3(p.x, 0f, p.z);
            float k = Mathf.Max(0f, 1f - amount * (0.7f + noise * 0.6f) / Mathf.Max(0.05f, flat.magnitude));
            return new Vector3(p.x * k, (noise - 0.5f) * 0.008f, p.z * k);
        }

        private static Vector3 Bulge(Vector3 p, float amount)
        {
            Vector3 flat = new Vector3(p.x, 0f, p.z);
            return p + flat.normalized * amount;
        }

        // ---------------------------------------------------------------- postes

        /// <summary>Un poste al inicio (a la izquierda) y otro al final (a la derecha) del tramo, con collider de cápsula.</summary>
        private static void LanternPosts(Transform root, Material material, Vector2 from, Vector2 dir, float yaw, float length)
        {
            var postMesh = MakePostMesh();
            Vector2 side = new Vector2(dir.y, -dir.x);
            Vector2[] at = { from + dir * StartOffset - side * PostSide, from + dir * length + side * PostSide };
            for (int i = 0; i < at.Length; i++)
            {
                var go = MapBuilder.Place($"WhaLanternPost_{i}", root, postMesh, material, GroundAt(at[i]), Quaternion.Euler(0f, yaw + 90f, 0f));
                go.isStatic = true;
                var col = go.AddComponent<CapsuleCollider>();
                col.radius = 0.12f;
                col.height = PostHeight;
                col.center = Vector3.up * PostHeight * 0.5f;
            }
        }

        /// <summary>Malla del poste WHA con la base en el origen y <see cref="PostHeight"/> m de alto.</summary>
        public static Mesh MakePostMesh()
        {
            var b = new LowPolyMesh();
            WhaProps.Bake(b, WhaProps.LanternPost, WhaProps.BaseFit(WhaProps.LanternPost, PostHeight, Vector3.zero, Quaternion.identity));
            return MapBuilder.SaveMesh(b.Build("Wha_LanternPost"));
        }

        /// <summary>Piso real (colliders que no son trigger); si no hay nada, el terreno de ValleyShape.</summary>
        private static Vector3 GroundAt(Vector2 p)
        {
            Vector3 fallback = MapBuilder.Ground(p.x, p.y);
            var from = new Vector3(p.x, fallback.y + 3f, p.y);
            float best = float.NegativeInfinity;
            foreach (RaycastHit hit in Physics.RaycastAll(from, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore))
                if (hit.point.y > fallback.y - 0.5f && hit.point.y < fallback.y + 0.5f) best = Mathf.Max(best, hit.point.y);
            if (!float.IsNegativeInfinity(best)) fallback.y = best;
            return fallback;
        }
    }
}
