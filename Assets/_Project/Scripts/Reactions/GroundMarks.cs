using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Compiler;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Marcas que dejan los hechizos en el suelo (SYSTEMS_DESIGN 5, "Suelo"): crater con rocas que emergen (tierra),
    /// quemadura (fuego) y charco que se seca (agua). Quads con el shader GroundMark; las rocas son piedra reactiva
    /// (el pull de tierra las atrae una vez sueltas). Presupuestos fijos: lo mas viejo se borra primero.
    /// </summary>
    public static class GroundMarks
    {
        public const int MaxMarks = 24;
        public const int MaxRocks = 30;
        public const float PuddleSeconds = 20f;

        /// <summary>(elemento, punto) cada vez que un hechizo marca el suelo.</summary>
        public static event System.Action<ElementType, Vector3> Marked;

        private static readonly Queue<GameObject> marks = new Queue<GameObject>();
        private static readonly Queue<GameObject> rocks = new Queue<GameObject>();
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int RimId = Shader.PropertyToID("_Rim");
        private static readonly int SeedId = Shader.PropertyToID("_Seed");

        /// <summary>Deja la marca del elemento. radius en metros. Devuelve false si el elemento no marca el suelo.</summary>
        public static bool Mark(ElementType element, Vector3 point, Vector3 normal, float radius, Material markMaterial,
            Material rockMaterial, MaterialProfile rockProfile, Output.ElementLook earthLook = null)
        {
            if (markMaterial == null) return false;
            if (element == ElementType.Earth || element == ElementType.Fire || element == ElementType.Water) Marked?.Invoke(element, point);
            switch (element)
            {
                case ElementType.Earth:
                    // En una zona de bloques (FISICAS_PLAN F3) el golpe abre un hueco de verdad: el hueco es la marca.
                    if (BlockTerrainZone.DigAnyAt(point)) return true;
                    bool crystal = earthLook != null && earthLook.crystalline;
                    Material stakeMaterial = earthLook != null && earthLook.mesh != null ? earthLook.material : rockMaterial;
                    // Suelo blando (destrucción C): en el pasto del valle el golpe hunde un cráter de verdad; las estacas brotan en el borde.
                    // Donde no se puede (caminos, agua, montaña, objetos fijos cerca), la marca de siempre.
                    if (SoftGround.Crater(point, CraterRadius(radius), CraterDepth(radius)))
                    {
                        SpawnRocks(point, normal, radius, stakeMaterial, rockProfile, crystal, StakeRingOnCrater);
                        SpawnDust(point, normal, radius, earthLook);
                        return true;
                    }
                    Spawn(point, normal, radius * 1.2f, markMaterial,
                        crystal ? new Color(0.72f, 0.93f, 1f, 0.5f) : new Color(0.18f, 0.13f, 0.09f, 0.85f), crystal ? 0f : 1f, 0f);
                    // Con el look de tierra, las estacas usan su material (StylizedLit con borde claro y color por vertice).
                    SpawnRocks(point, normal, radius, stakeMaterial, rockProfile, crystal);
                    SpawnDust(point, normal, radius, earthLook);
                    return true;
                case ElementType.Fire:
                    Spawn(point, normal, radius, markMaterial, new Color(0.05f, 0.04f, 0.035f, 0.75f), 0f, 0f);
                    return true;
                case ElementType.Water:
                    Spawn(point, normal, radius * 1.3f, markMaterial, new Color(0.15f, 0.25f, 0.32f, 0.45f), 0f, PuddleSeconds);
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Radio y hondura del cráter de un golpe de tierra de radio <paramref name="radius"/> (0,25-1,5 m): 0,9-1,8 m y 0,3-0,7 m.</summary>
        public static float CraterRadius(float radius) => Mathf.Clamp(radius * 1.1f, 0.9f, 1.8f);
        public static float CraterDepth(float radius) => Mathf.Clamp(radius * 0.45f, 0.3f, 0.7f);
        /// <summary>Con cráter, las estacas brotan más afuera (en el borde, no en el fondo).</summary>
        private const float StakeRingOnCrater = 1.35f;

        /// <summary>Material de las marcas para quien no lo tiene a mano (golpes de roca, crush): lo pone <see cref="GroundReactions"/> al arrancar.</summary>
        public static Material MarkMaterial { get; set; }

        /// <summary>
        /// Calco de impacto (destrucción E, fisica-suelo2): donde el suelo no se hunde (caminos, piedra, cerca de objetos fijos) un golpe fuerte
        /// deja una marca oscura con borde, polvo y un par de astillas. Devuelve false sin material.
        /// </summary>
        public static bool Impact(Vector3 point, Vector3 normal, float radius)
        {
            if (MarkMaterial == null) return false;
            Spawn(point, normal, radius, MarkMaterial, new Color(0.14f, 0.12f, 0.1f, 0.7f), 1f, 0f);
            Puffs.Emit(Puffs.Kind.Dust, point + normal * 0.15f, Mathf.Clamp(radius * 0.6f, 0.4f, 1f), 3);
            for (int i = 0; i < ImpactChips; i++)
            {
                Vector2 around = Random.insideUnitCircle * radius * 0.4f;
                var rb = DebrisPool.Spawn(point + new Vector3(around.x, 0.2f, around.y), Random.rotation, Vector3.one * (0.08f + Random.value * 0.08f),
                    null, World.Map.ValleyShape.Rock, 0.5f);
                if (rb == null) break;
                rb.AddForce(new Vector3(around.x, 1.5f + Random.value, around.y) * 2.5f, ForceMode.VelocityChange);
            }
            return true;
        }

        private const int ImpactChips = 2;

        public static void ClearAll()
        {
            while (marks.Count > 0) { var m = marks.Dequeue(); if (m != null) Object.Destroy(m); }
            while (rocks.Count > 0) { var r = rocks.Dequeue(); if (r != null) Object.Destroy(r); }
        }

        private static void Spawn(Vector3 point, Vector3 normal, float radius, Material material, Color color, float rim, float fadeSeconds)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "GroundMark";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetPositionAndRotation(point + normal * 0.005f,
                Quaternion.LookRotation(-normal) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));
            go.transform.localScale = Vector3.one * radius * 2f;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, color);
            block.SetFloat(RimId, rim);
            block.SetFloat(SeedId, Random.Range(0f, 100f));
            r.SetPropertyBlock(block);
            if (fadeSeconds > 0f) go.AddComponent<MarkFade>().Init(fadeSeconds);
            Track(marks, go, MaxMarks);
        }

        private static void SpawnRocks(Vector3 point, Vector3 normal, float radius, Material material, MaterialProfile profile, bool crystal = false, float ring = 1f)
        {
            if (material == null) return;
            int count = Random.Range(3, 6);
            for (int i = 0; i < count; i++)
            {
                Vector2 around = Random.insideUnitCircle.normalized * radius * Random.Range(0.6f, 1f) * ring;
                Vector3 tangent = Vector3.Cross(normal, Vector3.forward).sqrMagnitude > 1e-3f ? Vector3.Cross(normal, Vector3.forward).normalized : Vector3.right;
                Vector3 bitangent = Vector3.Cross(normal, tangent);
                Vector3 at = point + tangent * around.x + bitangent * around.y;
                float size = radius * Random.Range(0.32f, 0.55f);

                // Estaca facetada (cabe en el cubo unitario: el BoxCollider del cubo sigue sirviendo).
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Rock";
                go.GetComponent<MeshFilter>().sharedMesh = StakeMesh(i, crystal);
                go.transform.localScale = new Vector3(size * 1.15f, size * Random.Range(1.6f, 2.8f), size * 1.15f);
                // Inclinadas hacia afuera del crater, como empujadas desde abajo.
                Vector3 outward = (at - point).normalized;
                go.transform.rotation = Quaternion.FromToRotation(Vector3.up, (normal + outward * 0.5f).normalized) * Quaternion.Euler(0f, Random.Range(0f, 90f), 0f);
                go.GetComponent<Renderer>().sharedMaterial = material;
                var rb = go.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.mass = size * size * size * 2500f;
                if (profile != null)
                {
                    var reactive = go.AddComponent<ElementReactive>();
                    reactive.SetProfile(profile);
                }
                go.AddComponent<RockRise>().Init(at, go.transform.rotation, go.transform.localScale.y);
                Track(rocks, go, MaxRocks);
            }
        }

        /// <summary>Polvo y cascotes cuando las rocas brotan: los impactos del look de tierra, en anillo.</summary>
        private static void SpawnDust(Vector3 point, Vector3 normal, float radius, Output.ElementLook earthLook)
        {
            if (earthLook == null || earthLook.impacts == null) return;
            foreach (var impact in earthLook.impacts)
            {
                if (impact == null) continue;
                Output.ElementVfx.OneShot("RockDust", impact, point + normal * 0.05f, normal, radius * 0.9f,
                    impact.impactCount * DustPerImpact, Mathf.Clamp(radius, 0.3f, 1.2f));
            }
        }

        private const int DustPerImpact = 3;
        private static readonly Mesh[] stakeMeshes = new Mesh[3];

        private static readonly Mesh[] crystalMeshes = new Mesh[3];

        private static Mesh StakeMesh(int index, bool crystal)
        {
            int i = Mathf.Abs(index) % stakeMeshes.Length;
            var cache = crystal ? crystalMeshes : stakeMeshes;
            if (cache[i] == null) cache[i] = crystal ? Output.LowPolyMeshes.CrystalStake(23 + i * 29) : Output.LowPolyMeshes.Stake(17 + i * 31);
            return cache[i];
        }

        private static void Track(Queue<GameObject> queue, GameObject go, int max)
        {
            queue.Enqueue(go);
            while (queue.Count > max) { var old = queue.Dequeue(); if (old != null) Object.Destroy(old); }
        }
    }
}
