using UnityEngine;
using UnityEngine.Rendering;
using SpellSimulator.Reactions;

namespace SpellSimulator.Output
{
    /// <summary>Como termina el chorro de agua segun su arco (agua29).</summary>
    public enum JetEnding
    {
        /// <summary>Todavia crece o no hay arco.</summary>
        None,
        /// <summary>Hacia arriba: llega al apice y se abre en corona; las gotas caen alrededor como lluvia.</summary>
        Crown,
        /// <summary>De costado: pega lejos (piso o pared) con salpicadura, anillo de espuma y charco.</summary>
        SideSplash,
        /// <summary>Hacia abajo: pega cerca con anillo de salpicadura, niebla y gotas que rebotan.</summary>
        DownSplash,
        /// <summary>No pega con nada (cae a un barranco): la punta se afina y se parte en gotas.</summary>
        Drip,
    }

    /// <summary>
    /// Chorro de agua continuo tipo manguera (pedido de Tamara 2026-12-06; agua29 2026-12-10: arco segun el angulo de tiro).
    /// Una malla de <see cref="Rings"/> tramos que sigue el arco de <see cref="MagicField.Arc"/> (el mismo que usa la fisica),
    /// con ondulacion leve en los vertices y punta afinada que se desvanece (shader Waterfall, _TipFade). Al final:
    /// corona hacia arriba, salpicadura + espuma + charco de costado, anillo + niebla + rebote hacia abajo, gotas si no pega.
    /// Malla propia por chorro, actualizada sin GC (arreglos preasignados).
    /// </summary>
    public sealed class WaterJetTube : MonoBehaviour
    {
        public const int Sides = 10;
        public const int Rings = JetArcMath.Segments;
        /// <summary>Radio relativo de la punta cuando el agua no pega (se afina y se parte en gotas).</summary>
        public const float TipTaperOpen = 0.3f;
        /// <summary>Radio relativo de la punta cuando el agua pega contra algo.</summary>
        public const float TipTaperHit = 0.85f;
        /// <summary>Fraccion del largo que se desvanece en la punta (shader).</summary>
        public const float TipFadeOpen = 0.3f, TipFadeHit = 0.06f;

        private const float GrowSpeed = 30f;
        private const float RadiusFactor = 0.45f;
        private const float MinEnvelope = 0.03f;
        /// <summary>Ondulacion de la superficie: amplitud relativa, ondas a lo largo y velocidad.</summary>
        private const float WobbleAmp = 0.08f, WobbleWaves = 2.5f, WobbleSpeed = 9f, SideRipple = 0.05f;
        private const float SplashInterval = 0.12f, FoamInterval = 0.2f, CrownInterval = 0.08f, MistInterval = 0.15f;
        private const float PuddleInterval = 0.3f, DripInterval = 0.1f;
        private const int SplashCount = 6;
        private const float SplashSpeed = 2.5f;
        /// <summary>Gotas de charco que suma cada <see cref="PuddleInterval"/> donde pega el chorro.</summary>
        private const float PuddleDrops = 6f;
        private const float MinGroundNormalY = 0.6f;

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int FoamColorId = Shader.PropertyToID("_FoamColor");
        private static readonly int SpeedId = Shader.PropertyToID("_Speed");
        private static readonly int StreaksId = Shader.PropertyToID("_Streaks");
        private static readonly int LengthId = Shader.PropertyToID("_Length");
        private static readonly int TipFadeId = Shader.PropertyToID("_TipFade");

        private static Material sharedMaterial;
        private static bool shaderWarned;
        private static readonly float[] sideCos = new float[Sides + 1];
        private static readonly float[] sideSin = new float[Sides + 1];
        private static bool sidesReady;

        private MagicField field;
        private MeshRenderer rend;
        private Mesh mesh;
        private Vector3[] verts;
        private Vector3[] normals;
        private MaterialPropertyBlock block;
        private ParticleSystem splash, crown, mist;
        private Vector3 parentLossyScale;
        private float visibleLength;
        private float nextSplash, nextFoam, nextCrown, nextMist, nextPuddle, nextDrip;

        /// <summary>Final que mostro el chorro en el ultimo cuadro (para el harness).</summary>
        public JetEnding Ending { get; private set; }
        /// <summary>Veces que el final emitio particulas (corona, salpicadura o gotas): para el harness.</summary>
        public int EndingBursts { get; private set; }
        /// <summary>Largo visible del tubo (m).</summary>
        public float VisibleLength => visibleLength;

        /// <summary>Final que corresponde a un arco: corona en el apice, salpicadura de costado o abajo, gotas si no pega.</summary>
        public static JetEnding EndingFor(bool hit, JetAim aim, bool endsAtApex)
        {
            if (endsAtApex) return JetEnding.Crown;
            if (!hit) return JetEnding.Drip;
            return aim == JetAim.Down ? JetEnding.DownSplash : JetEnding.SideSplash;
        }

        /// <summary>
        /// Radio relativo a lo largo del tubo (u de 0 en la boca a 1 en la punta): se abre un poco al alejarse y en el ultimo
        /// 30 % se afina hasta <paramref name="tipTaper"/>.
        /// </summary>
        public static float RadiusProfile(float u, float tipTaper)
        {
            u = Mathf.Clamp01(u);
            float body = 1f + 0.15f * Mathf.Min(u, 0.7f) / 0.7f;
            if (u <= 0.7f) return body;
            float k = Mathf.SmoothStep(0f, 1f, (u - 0.7f) / 0.3f);
            return Mathf.Lerp(body, tipTaper, k);
        }

        private static void EnsureSides()
        {
            if (sidesReady) return;
            for (int s = 0; s <= Sides; s++)
            {
                float angle = (float)s / Sides * Mathf.PI * 2f;
                sideCos[s] = Mathf.Cos(angle);
                sideSin[s] = Mathf.Sin(angle);
            }
            sidesReady = true;
        }

        /// <summary>
        /// Construye una malla nueva de tubo abierto recto a lo largo de +Z (z de 0 a 1) con el perfil de <see cref="RadiusProfile"/>
        /// (punta abierta). En ejecucion cada chorro la deforma siguiendo su arco. Expuesta para pruebas unitarias.
        /// </summary>
        public static Mesh BuildTubeMesh()
        {
            EnsureSides();
            int cols = Sides + 1;
            int vertCount = cols * (Rings + 1);
            var verts = new Vector3[vertCount];
            var normals = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];

            for (int r = 0; r <= Rings; r++)
            {
                float z = (float)r / Rings;
                float taper = RadiusProfile(z, TipTaperOpen);
                for (int s = 0; s <= Sides; s++)
                {
                    int i = r * cols + s;
                    verts[i] = new Vector3(sideCos[s] * taper, sideSin[s] * taper, z);
                    normals[i] = new Vector3(sideCos[s], sideSin[s], 0f);
                    // Los bordes del shader Waterfall caen en la silueta del tubo.
                    uvs[i] = new Vector2(0.5f + 0.3f * sideCos[s], z);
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

            var tube = go.AddComponent<WaterJetTube>();
            tube.mesh = BuildTubeMesh();
            tube.mesh.MarkDynamic();
            tube.verts = tube.mesh.vertices;
            tube.normals = tube.mesh.normals;

            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = tube.mesh;

            var mat = SharedMaterial();
            var rend = go.AddComponent<MeshRenderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;
            rend.enabled = false;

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
            {
                tube.splash = WaterEffects.Create("WaterJetSplash", go.transform, look, 0.6f, 1f);
                // Corona y gotas que caen alrededor como lluvia (y las gotas de la punta abierta).
                tube.crown = WaterEffects.Create("WaterJetCrown", go.transform, look, 1.3f, 1f);
                // Niebla del chorro que pega hacia abajo: gotas grandes y lentas que casi flotan.
                tube.mist = WaterEffects.Create("WaterJetMist", go.transform, look, 0.9f, -0.05f);
                var mistMain = tube.mist.main;
                mistMain.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.4f);
            }

            return tube;
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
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
                Ending = JetEnding.None;
                return;
            }

            if (!field.HasWaterArc) field.RefreshArc(); // primer cuadro, antes del primer paso de fisica
            JetArc arc = field.Arc;
            if (arc == null || !arc.Valid)
            {
                rend.enabled = false;
                return;
            }
            rend.enabled = true;

            visibleLength = Mathf.MoveTowards(visibleLength, arc.Length, GrowSpeed * Time.deltaTime);
            bool reached = visibleLength >= arc.Length - 0.05f;
            Ending = reached ? EndingFor(arc.Hit, arc.Aim, arc.EndsAtApex) : JetEnding.Drip;
            bool hitEnd = Ending == JetEnding.SideSplash || Ending == JetEnding.DownSplash;
            float radius = field.JetRadius * RadiusFactor * Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(env));

            BuildArcMesh(arc, radius, hitEnd ? TipTaperHit : TipTaperOpen);

            block.SetFloat(LengthId, visibleLength);
            block.SetFloat(TipFadeId, hitEnd ? TipFadeHit : TipFadeOpen);
            rend.SetPropertyBlock(block);

            EmitEnding(arc, radius, env);
        }

        /// <summary>Deforma la malla siguiendo el arco (anillos a largos iguales), con ondulacion leve. Sin GC.</summary>
        private void BuildArcMesh(JetArc arc, float radius, float tipTaper)
        {
            Vector3 mouth = arc.Mouth;
            transform.SetPositionAndRotation(mouth, Quaternion.identity);
            float sx = Mathf.Abs(parentLossyScale.x) > 1e-5f ? parentLossyScale.x : 1f;
            float sy = Mathf.Abs(parentLossyScale.y) > 1e-5f ? parentLossyScale.y : 1f;
            float sz = Mathf.Abs(parentLossyScale.z) > 1e-5f ? parentLossyScale.z : 1f;
            transform.localScale = new Vector3(1f / sx, 1f / sy, 1f / sz);

            // La parabola es plana: un mismo eje lateral para todo el arco (sin giros raros del tubo).
            Vector3 side = Vector3.Cross(arc.Direction, Vector3.up);
            side = side.sqrMagnitude > 1e-4f ? side.normalized : Vector3.right;

            float time = Time.time;
            float length = Mathf.Max(visibleLength, 0.01f);
            int cols = Sides + 1;
            for (int r = 0; r <= Rings; r++)
            {
                float u = (float)r / Rings;
                Vector3 center = arc.PointAt(length * u, out Vector3 tangent) - mouth;
                Vector3 up = Vector3.Cross(tangent, side);
                up = up.sqrMagnitude > 1e-6f ? up.normalized : Vector3.up;
                Vector3 lateral = Vector3.Cross(up, tangent);
                float wobble = 1f + WobbleAmp * Mathf.Sin(u * WobbleWaves * Mathf.PI * 2f - time * WobbleSpeed);
                float ringRadius = radius * RadiusProfile(u, tipTaper) * wobble;
                float ripplePhase = time * WobbleSpeed * 0.7f + u * 5f;
                int row = r * cols;
                for (int s = 0; s <= Sides; s++)
                {
                    Vector3 n = lateral * sideCos[s] + up * sideSin[s];
                    float ripple = 1f + SideRipple * Mathf.Sin(3f * s * Mathf.PI * 2f / Sides + ripplePhase);
                    verts[row + s] = center + n * (ringRadius * ripple);
                    normals[row + s] = n;
                }
            }
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.RecalculateBounds();
        }

        /// <summary>Particulas del final del chorro segun el angulo (estilo cartoon: pocas gotas grandes, anillos claros).</summary>
        private void EmitEnding(JetArc arc, float radius, float env)
        {
            if (splash == null) return;
            float now = Time.time;
            Vector3 end = arc.End;
            float ink = field.InkPower;
            switch (Ending)
            {
                case JetEnding.Crown:
                    if (now >= nextCrown)
                    {
                        nextCrown = now + CrownInterval;
                        // Corona que se abre: un anillo de gotas hacia afuera que despues cae alrededor como lluvia.
                        float open = 1.4f + 0.15f * arc.Speed * env;
                        WaterEffects.Ring(crown, end, Vector3.up, 10, open, 0.9f, radius);
                        WaterEffects.Burst(splash, end, 3, 1.2f);
                        EndingBursts++;
                    }
                    break;
                case JetEnding.SideSplash:
                    if (now >= nextSplash)
                    {
                        nextSplash = now + SplashInterval;
                        WaterEffects.Burst(splash, end, SplashCount, SplashSpeed);
                        EndingBursts++;
                    }
                    if (now >= nextFoam)
                    {
                        nextFoam = now + FoamInterval;
                        WaterEffects.Ring(splash, end, arc.HitNormal, 8, 1.4f, 0.35f, radius * 0.8f); // anillo de espuma
                    }
                    Puddle(arc, ink, now);
                    break;
                case JetEnding.DownSplash:
                    if (now >= nextSplash)
                    {
                        nextSplash = now + SplashInterval;
                        WaterEffects.Ring(splash, end, arc.HitNormal, 10, 2.2f, 0.7f, radius); // anillo de salpicadura
                        WaterEffects.Burst(splash, end, 4, 3.6f);                               // gotas que rebotan alto
                        EndingBursts++;
                    }
                    if (now >= nextMist)
                    {
                        nextMist = now + MistInterval;
                        WaterEffects.Ring(mist, end, arc.HitNormal, 4, 0.5f, 0.35f, radius); // niebla
                    }
                    Puddle(arc, ink, now);
                    break;
                case JetEnding.Drip:
                    if (now >= nextDrip)
                    {
                        nextDrip = now + DripInterval;
                        // La punta se parte en gotas que siguen la caida del agua.
                        Vector3 tip = arc.PointAt(visibleLength, out Vector3 tangent);
                        WaterEffects.Stream(crown, tip, tangent * (arc.Speed * 0.5f), 0.9f, 3);
                        EndingBursts++;
                    }
                    break;
            }
        }

        /// <summary>Donde el chorro pega en el piso se junta agua (mismo charco que las gotas).</summary>
        private void Puddle(JetArc arc, float ink, float now)
        {
            if (now < nextPuddle || arc.HitNormal.y < MinGroundNormalY) return;
            nextPuddle = now + PuddleInterval;
            WaterPuddleManager.AddImpact(arc.HitPoint, arc.HitNormal, WaterMath.DropVolume(ink) * PuddleDrops, ink);
        }
    }
}
