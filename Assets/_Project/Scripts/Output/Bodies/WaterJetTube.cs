using UnityEngine;
using UnityEngine.Rendering;
using SpellSimulator.Reactions;

namespace SpellSimulator.Output
{
    /// <summary>
    /// Chorro de agua continuo tipo manguera (pedido de Tamara 2026-12-06): un tubo de malla que sale del sello por
    /// <see cref="MagicField.MainDirection"/>, crece al lanzarse, se corta donde choca y salpica en la punta.
    /// Las gotas quedan solo como rocio. Un objeto por hechizo, malla compartida.
    /// </summary>
    public sealed class WaterJetTube : MonoBehaviour
    {
        public const int Sides = 10;
        public const int Rings = 8;

        private const float GrowSpeed = 30f;
        private const float RayInterval = 0.1f;
        private const float MouthOffset = 0.12f;
        private const float RadiusFactor = 0.45f;
        private const float MinEnvelope = 0.03f;
        private const float SplashInterval = 0.12f;
        private const int SplashCount = 6;
        private const float SplashSpeed = 2.5f;

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int FoamColorId = Shader.PropertyToID("_FoamColor");
        private static readonly int SpeedId = Shader.PropertyToID("_Speed");
        private static readonly int StreaksId = Shader.PropertyToID("_Streaks");
        private static readonly int LengthId = Shader.PropertyToID("_Length");

        private static Mesh sharedMesh;
        private static Material sharedMaterial;
        private static bool shaderWarned;

        private MagicField field;
        private MeshRenderer rend;
        private MaterialPropertyBlock block;
        private ParticleSystem splash;
        private Vector3 parentLossyScale;
        private float visibleLength;
        private float targetLength;
        private float nextRay;
        private float nextSplash;
        private Vector3 hitPoint;
        private bool hitSomething;

        /// <summary>
        /// Construye una malla nueva de tubo abierto a lo largo de +Z (z de 0 a 1, radio 1 en la boca afinado a 0.75 en la punta).
        /// Expuesta para pruebas unitarias; en ejecucion se reutiliza la instancia compartida de <see cref="TubeMesh"/>.
        /// </summary>
        public static Mesh BuildTubeMesh()
        {
            int cols = Sides + 1;
            int vertCount = cols * (Rings + 1);
            var verts = new Vector3[vertCount];
            var normals = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];

            for (int r = 0; r <= Rings; r++)
            {
                float z = (float)r / Rings;
                float taper = Mathf.Lerp(1f, 0.75f, z);
                for (int s = 0; s <= Sides; s++)
                {
                    float angle = (float)s / Sides * Mathf.PI * 2f;
                    float cos = Mathf.Cos(angle);
                    float sin = Mathf.Sin(angle);
                    int i = r * cols + s;
                    verts[i] = new Vector3(cos * taper, sin * taper, z);
                    normals[i] = new Vector3(cos, sin, 0f);
                    // Los bordes del shader Waterfall caen en la silueta del tubo.
                    uvs[i] = new Vector2(0.5f + 0.3f * cos, z);
                }
            }

            var tris = new int[Sides * Rings * 6];
            int t = 0;
            for (int r = 0; r < Rings; r++)
            {
                int row = r * cols;
                int nextRow = (r + 1) * cols;
                for (int s = 0; s < Sides; s++)
                {
                    int a = row + s;
                    int b = a + 1;
                    int c = nextRow + s;
                    int d = c + 1;
                    tris[t++] = a;
                    tris[t++] = b;
                    tris[t++] = c;
                    tris[t++] = b;
                    tris[t++] = d;
                    tris[t++] = c;
                }
            }

            var mesh = new Mesh { name = "WaterJetTube" };
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh TubeMesh()
        {
            if (sharedMesh == null) sharedMesh = BuildTubeMesh();
            return sharedMesh;
        }

        /// <summary>Material de agua compartido (tubo y masa de agua). Null si falta el shader.</summary>
        internal static Material SharedMaterial()
        {
            if (sharedMaterial != null) return sharedMaterial;
            var shader = Shader.Find("SpellSimulator/Waterfall");
            if (shader == null)
            {
                if (!shaderWarned)
                {
                    shaderWarned = true;
                    Debug.LogWarning("[WaterJetTube] Shader 'SpellSimulator/Waterfall' no encontrado; el tubo de agua queda desactivado.");
                }
                return null;
            }

            var mat = new Material(shader) { name = "WaterJetTube" };
            mat.SetColor(ColorId, new Color(0.55f, 0.82f, 0.97f, 0.8f));
            mat.SetColor(FoamColorId, new Color(0.96f, 0.99f, 1f, 0.95f));
            mat.SetFloat(SpeedId, 2.5f);
            mat.SetFloat(StreaksId, 10f);
            sharedMaterial = mat;
            return sharedMaterial;
        }

        /// <summary>Crea el tubo de agua como hijo del <see cref="MagicField"/> si el hechizo tiene chorro.</summary>
        public static WaterJetTube Create(MagicField field, ElementLook look)
        {
            if (field == null || !field.HasJet) return null;

            var go = new GameObject("WaterJetTube");
            go.transform.SetParent(field.transform, false);

            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = TubeMesh();

            var mat = SharedMaterial();
            var rend = go.AddComponent<MeshRenderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;
            rend.enabled = false;

            var tube = go.AddComponent<WaterJetTube>();
            tube.field = field;
            tube.rend = rend;
            tube.block = new MaterialPropertyBlock();
            tube.parentLossyScale = field.transform.lossyScale;

            if (mat == null)
            {
                tube.enabled = false;
                return tube;
            }

            if (look != null)
                tube.splash = WaterEffects.Create("WaterJetSplash", go.transform, look, 0.6f, 1f);

            return tube;
        }

        private void LateUpdate()
        {
            if (field == null)
            {
                if (rend != null) rend.enabled = false;
                return;
            }

            float env = field.BodyEnvelope;
            if (field.SinceStrike < 0f || env < MinEnvelope)
            {
                rend.enabled = false;
                visibleLength = 0f;
                return;
            }

            rend.enabled = true;

            Vector3 rawDir = field.MainDirection;
            Vector3 dir = rawDir.sqrMagnitude > 1e-6f ? rawDir.normalized : Vector3.forward;
            Vector3 mouth = field.Frame.Origin + dir * MouthOffset;

            float now = Time.time;
            if (now >= nextRay)
            {
                nextRay = now + RayInterval;
                float maxLen = Mathf.Max(field.ConeLength, 0.01f);
                bool blocked = false;
                if (Physics.Raycast(mouth, dir, out RaycastHit hit, maxLen, ~0, QueryTriggerInteraction.Ignore))
                {
                    Transform hitTr = hit.collider.transform;
                    bool isSelf = hitTr.IsChildOf(field.transform)
                                  || (field.Source != null && hitTr.IsChildOf(field.Source.transform));
                    if (!isSelf)
                    {
                        blocked = true;
                        targetLength = hit.distance;
                        hitPoint = hit.point;
                    }
                }
                hitSomething = blocked;
                if (!blocked) targetLength = maxLen;
            }

            visibleLength = Mathf.MoveTowards(visibleLength, targetLength, GrowSpeed * Time.deltaTime);
            float radius = field.JetRadius * RadiusFactor * Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(env));

            transform.SetPositionAndRotation(mouth, Quaternion.LookRotation(dir));
            float sx = Mathf.Abs(parentLossyScale.x) > 1e-5f ? parentLossyScale.x : 1f;
            float sy = Mathf.Abs(parentLossyScale.y) > 1e-5f ? parentLossyScale.y : 1f;
            float sz = Mathf.Abs(parentLossyScale.z) > 1e-5f ? parentLossyScale.z : 1f;
            transform.localScale = new Vector3(radius / sx, radius / sy, Mathf.Max(visibleLength, 0.01f) / sz);

            block.SetFloat(LengthId, visibleLength);
            rend.SetPropertyBlock(block);

            if (hitSomething && splash != null && visibleLength >= targetLength - 0.05f && now >= nextSplash)
            {
                WaterEffects.Burst(splash, hitPoint, SplashCount, SplashSpeed);
                nextSplash = now + SplashInterval;
            }
        }
    }
}
