using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Compiler;
using SpellSimulator.Core;
using SpellSimulator.World;

namespace SpellSimulator.Output
{
    /// <summary>
    /// Hechizo de piedra (tierra, no cristal): crea UNA roca fisica delante del papel. Se forma flotando (0 a 1 de escala, con
    /// temblor), despues cae. Se puede agarrar y arrojar (Movable), sirve de muro, proyectil y escalon, y desaparece a los
    /// 120 s. Maximo 10 vivas: al pasarse, la mas vieja se achica. Ver PLAN_OCTAVA_TANDA seccion 3.
    /// </summary>
    public static class RockSpell
    {
        private const int Variants = 6;   // cueva-tierra18: mas formas distintas (antes 4)
        internal const int VariantCount = Variants;
        private const float SpawnGap = 0.1f;

        /// <summary>bolos21: la variante despues de las rocas es la pelota de piedra (tierra + Orbe). Viaja en RockData como las otras; EarthShapes no la usa.</summary>
        internal const int BallVariant = Variants;
        /// <summary>bolos21: grano de la pelota (fraccion del radio): redonda, pero no una bola de billar.</summary>
        internal const float BallGrain = 0.012f;
        private const int BallSeed = 4242;
        private static readonly Mesh[] meshes = new Mesh[Variants + 1];
        private static readonly List<ExpiringBody> rocks = new List<ExpiringBody>();
        private static readonly List<int> rockOwners = new List<int>(); // paralela a rocks
        // Gris tibio de poca saturacion: StylizedLit (_ROCK_TEX, SpellRock.mat) lo pinta con la textura de piedra (torre17).
        internal static readonly Color Low = new Color(0.43f, 0.41f, 0.39f), High = new Color(0.64f, 0.62f, 0.58f);

        /// <summary>Rocas vivas que no empezaron a achicarse (cuentan para el tope global de escombros, <c>DebrisBudget</c>). Sin GC.</summary>
        public static int LiveCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < rocks.Count; i++) if (rocks[i] != null && !rocks[i].IsExpiring) n++;
                return n;
            }
        }

        public static void Spawn(SpellIR spell, SealFrame frame, ElementLook look, DrawingCanvas source, GameObject spellGo)
        {
            // Dueno: el del lienzo emisor (el de su ultimo trazo) si lo hay; 0 = jugador local.
            int ownerId = 0;
            if (source != null && source.Session != null && source.Session.Strokes.Count > 0)
                ownerId = source.Session.Strokes[source.Session.Strokes.Count - 1].OwnerId;
            Spawn(spell, frame, look, source, spellGo, ownerId);
        }

        public static void Spawn(SpellIR spell, SealFrame frame, ElementLook look, DrawingCanvas source, GameObject spellGo, int ownerId)
        {
            SpellPlan plan = spell.plan ?? SpellPlan.Inert();
            // Crush (Wall Breaker): destruye en vez de crear (MagicField + MeshBreaker); columna/dispersion: muro, puente o estacas.
            if (plan.Crush > 0f) return;
            if (EarthShapes.IsShape(plan))
            {
                int pieces = EarthShapes.Spawn(spell, frame, look, spellGo != null && spellGo.TryGetComponent(out MagicField shapeField) ? shapeField.Origin : null);
                Debug.Log($"[Roca] forma solida de {pieces} piezas ({(plan.Has(PlanPrimitive.Jet) ? "columna" : "estacas")}){(RockMath.IsPermanent(plan.Focus) ? " fija" : "")}");
                return;
            }
            // bolos21: con el signo Orbe (plan.Orb, que sale del diccionario) la piedra es una pelota: redonda, del tamaño justo y que rueda.
            bool ball = RockMath.IsBall(plan.Orb);
            // cueva-tierra18: cada roca de un tamaño algo distinto (el radio viaja en RockData, los clientes lo copian).
            float radius = Mathf.Clamp(RockMath.Radius(frame.Radius, spell.inkPower) * (ball ? 1f : RockMath.SizeJitter(Random.value)), RockMath.MinRadius, RockMath.MaxRadius);
            float formSeconds = RockMath.FormSeconds(radius);
            float mass = RockMath.Mass(radius);
            int variant = ball ? BallVariant : Random.Range(0, Variants);

            var go = new GameObject("Roca");
            go.transform.SetPositionAndRotation(frame.Origin + frame.Normal * (radius + SpawnGap), Random.rotation);
            go.transform.localScale = Vector3.zero;

            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = MeshFor(variant);
            var meshRenderer = go.AddComponent<MeshRenderer>();
            if (look != null && look.material != null) meshRenderer.sharedMaterial = look.material;

            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.useGravity = false;
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            // Una roca pesada que nace solapada con el jugador lo corre despacio, no lo catapulta.
            rb.maxDepenetrationVelocity = 2f;
            // cueva-tierra18: la roca rueda poco y se asienta. bolos21: la pelota rueda.
            rb.angularDamping = ball ? RockMath.BallAngularDamping : RockMath.AngularDamping;

            Collider col = AddCollider(go, variant, filter.sharedMesh);
            col.enabled = false; // mientras se forma no estorba ni se puede agarrar

            var movable = go.AddComponent<Movable>();
            movable.SetName(ball ? "pelota de piedra" : "roca");

            var expiring = go.AddComponent<ExpiringBody>();
            expiring.Init(RockMath.LifeSeconds, RockMath.ShrinkSeconds);

            go.AddComponent<Reactions.GroundImpact>();   // fisica-suelo2: al caer o pegar fuerte en el suelo hunde un crater
            go.AddComponent<HeavyRock>();                 // cueva-tierra18: cae pesada y levanta polvo al pegar
            var forming = go.AddComponent<RockForming>();
            forming.Init(rb, col, radius, formSeconds);
            // atriles14: mientras siga encimada no choca con el papel ni con su atril (una roca grande caia sobre las patas y lo tiraba).
            OriginCollisionGuard.Attach(go, col, spellGo != null && spellGo.TryGetComponent(out MagicField rockField) ? rockField.Origin : null);
            // Levitacion: la roca queda flotando donde nace. Region (directed): sale lanzada.
            if (plan.Has(PlanPrimitive.Hold)) forming.Hover();
            else if (plan.Directed > 0f) forming.Launch(LaunchDirection(frame) * RockMath.LaunchSpeed(spell.force));

            Register(expiring, ownerId);
            // En red el anfitrion crea la roca de verdad y los clientes arman una copia que sigue sus poses.
            Net.NetWorld net = Net.NetWorld.Active;
            if (net != null && net.IsServer)
                net.RegisterSpawned(go, Net.NetSpawnKind.Rock, Net.NetSpawn.EncodeRock(new Net.NetSpawn.RockData
                {
                    pos = go.transform.position, rot = go.transform.rotation, variant = (byte)variant, radius = radius, formSeconds = formSeconds, elapsed = 0f
                }));
            Debug.Log($"[Roca] {(ball ? "pelota, " : "")}radio {radius:F2} m masa {mass:F0} kg formacion {formSeconds:F1} s tinta x{spell.inkPower:F2}");
        }

        /// <summary>Hacia donde sale lanzada: en el piso, lejos de quien dibuja (y un poco arriba); en una pared, hacia afuera del papel.</summary>
        private static Vector3 LaunchDirection(SealFrame frame)
        {
            return frame.Normal.y > 0.5f
                ? (frame.Outward * 0.9f + Vector3.up * 0.35f).normalized
                : (frame.Normal + Vector3.up * 0.12f).normalized;
        }

        /// <summary>
        /// Copia de una roca para un cliente de red: mismo aspecto y misma formacion (crece de 0 a 1), pero cinematica; su pose la manda el anfitrion.
        /// No expira por su cuenta (el anfitrion avisa cuando desaparece). <paramref name="elapsed"/> = segundos que la roca original ya lleva formandose.
        /// </summary>
        public static GameObject BuildReplica(Vector3 position, Quaternion rotation, int variant, float radius, float formSeconds, float elapsed, ElementLook look)
        {
            variant = Mathf.Clamp(variant, 0, BallVariant);
            var go = new GameObject("Roca");
            go.transform.SetPositionAndRotation(position, rotation);
            go.transform.localScale = Vector3.zero;
            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = MeshFor(variant);
            var meshRenderer = go.AddComponent<MeshRenderer>();
            if (look != null && look.material != null) meshRenderer.sharedMaterial = look.material;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = RockMath.Mass(radius);
            rb.useGravity = false;
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Collider col = AddCollider(go, variant, filter.sharedMesh);
            col.enabled = false;
            go.AddComponent<Movable>().SetName(variant == BallVariant ? "pelota de piedra" : "roca");
            go.AddComponent<RockForming>().InitReplica(col, radius, formSeconds, elapsed);
            return go;
        }

        private static void Register(ExpiringBody body, int ownerId)
        {
            for (int i = rocks.Count - 1; i >= 0; i--)
            {
                if (rocks[i] != null) continue;
                rocks.RemoveAt(i);
                rockOwners.RemoveAt(i);
            }
            rocks.Add(body);
            rockOwners.Add(ownerId);

            // Limites: 10 totales y, con varios jugadores, 4 por duenio.
            bool limitPerOwner = PlayerRegistry.Count > 1;
            int aliveTotal = 0, aliveOwner = 0;
            for (int i = 0; i < rocks.Count; i++)
            {
                if (rocks[i].IsExpiring) continue;
                aliveTotal++;
                if (rockOwners[i] == ownerId) aliveOwner++;
            }
            // Primero el tope por duenio (solo rocas suyas) y despues el total (la mas vieja de cualquiera).
            for (int i = 0; i < rocks.Count && limitPerOwner && aliveOwner > RockMath.MaxRocksPerOwner; i++)
            {
                if (rocks[i].IsExpiring || rockOwners[i] != ownerId) continue;
                rocks[i].BeginExpire();
                aliveOwner--;
                aliveTotal--;
            }
            for (int i = 0; i < rocks.Count && RockMath.OverLimit(aliveTotal, aliveOwner, limitPerOwner); i++)
            {
                if (rocks[i].IsExpiring) continue;
                rocks[i].BeginExpire();
                aliveTotal--;
            }
        }

        private static PhysicsMaterial heavyMaterial;

        /// <summary>
        /// Material fisico de las rocas del hechizo (cueva-tierra18): casi sin rebote y con friccion alta, para que pegue seco y no
        /// patine. UNO para todas (se crea una vez), como el hielo de WaterMeshes.
        /// </summary>
        internal static PhysicsMaterial HeavyMaterial => heavyMaterial != null ? heavyMaterial : heavyMaterial = new PhysicsMaterial("RocaPesada")
        {
            bounciness = 0.02f,
            dynamicFriction = 0.7f,
            staticFriction = 0.85f,
            bounceCombine = PhysicsMaterialCombine.Minimum,
        };

        /// <summary>
        /// Collider de la piedra con el material pesado: la roca, convexo de su malla; la pelota (bolos21), una esfera de radio 1 (el de su
        /// malla): rueda pareja, sin las aristas del convexo de 80 caras.
        /// </summary>
        private static Collider AddCollider(GameObject go, int variant, Mesh mesh)
        {
            Collider col;
            if (variant == BallVariant)
            {
                var sphere = go.AddComponent<SphereCollider>();
                sphere.radius = 1f;
                col = sphere;
            }
            else
            {
                var hull = go.AddComponent<MeshCollider>();
                hull.convex = true;
                hull.sharedMesh = mesh;
                col = hull;
            }
            col.sharedMaterial = HeavyMaterial;
            return col;
        }

        internal static Mesh MeshFor(int variant)
        {
            if (meshes[variant] == null) meshes[variant] = variant == BallVariant ? BuildRock(BallSeed, true) : BuildRock(1000 + variant * 7919);
            return meshes[variant];
        }

        // ---------------------------------------------------------------- malla: icosaedro subdividido, tallado y suave

        /// <summary>
        /// Roca de radio ~1 (80 triangulos, apta para collider convexo). Determinista por semilla (la red manda solo la variante).
        /// torre17 (Tamara: «feas, muy brillantes y poco piedrosas»): en vez de un radio al azar por vertice (bollo con granos) lleva
        /// 3 lomos suaves y 2-3 cortes planos (las caras talladas de una piedra partida), normales suaves salvo en las aristas de mas de
        /// <see cref="EdgeAngle"/> grados, y color gris tibio de poca saturacion: el material compartido (SpellRock.mat, mismo aspecto que
        /// StylizedRock del mapa) le pone encima la textura de piedra con su mapa de normales, teñida de marron y sin el filo de luz.
        /// </summary>
        /// <remarks>bolos21: con <paramref name="ball"/> sale la pelota de piedra: otra subdivision (320 triangulos), sin lomos ni cortes, radio 1 con un grano de <see cref="BallGrain"/>.</remarks>
        internal static Mesh BuildRock(int seed, bool ball = false)
        {
            var rng = new System.Random(seed);
            float R(float lo, float hi) => lo + (float)rng.NextDouble() * (hi - lo);
            Vector3 RandomDir() => new Vector3(R(-1f, 1f), R(-1f, 1f), R(-1f, 1f)).normalized;
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var verts = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            for (int i = 0; i < verts.Count; i++) verts[i] = verts[i].normalized;
            int[] faces =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
            };

            // Una subdivision: cada triangulo en 4, con los puntos medios compartidos por arista.
            var mid = new Dictionary<long, int>();
            var tri = new List<int>();
            for (int i = 0; i < faces.Length; i += 3)
            {
                int a = faces[i], b = faces[i + 1], c = faces[i + 2];
                int ab = Midpoint(verts, mid, a, b), bc = Midpoint(verts, mid, b, c), ca = Midpoint(verts, mid, c, a);
                tri.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }

            if (ball)
            {
                var fine = new List<int>(tri.Count * 4);
                for (int i = 0; i < tri.Count; i += 3)
                {
                    int a = tri[i], b = tri[i + 1], c = tri[i + 2];
                    int ab = Midpoint(verts, mid, a, b), bc = Midpoint(verts, mid, b, c), ca = Midpoint(verts, mid, c, a);
                    fine.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                tri = fine;
            }

            // Lomos suaves (3 direcciones) y un poco de grano: la forma general deja de ser una esfera.
            var lumps = new Vector3[3];
            var lumpAmp = new float[3];
            for (int k = 0; k < lumps.Length; k++) { lumps[k] = RandomDir(); lumpAmp[k] = R(0.12f, 0.24f); }
            var squash = new Vector3(R(0.92f, 1.12f), R(0.7f, 0.86f), R(0.88f, 1.05f));
            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 v = verts[i];
                if (ball) { verts[i] = v * (1f + R(-BallGrain, BallGrain)); continue; }
                float r = 0.86f + R(-0.03f, 0.03f);
                for (int k = 0; k < lumps.Length; k++)
                {
                    float d = Mathf.Max(0f, Vector3.Dot(v, lumps[k]));
                    r += lumpAmp[k] * d * d;
                }
                v *= r;
                verts[i] = new Vector3(v.x * squash.x, v.y * squash.y, v.z * squash.z);
            }
            // Cortes planos: todo lo que pasa del plano se aplasta contra el (cara tallada).
            int cuts = ball ? 0 : 2 + rng.Next(2);
            for (int k = 0; k < cuts; k++)
            {
                Vector3 n = RandomDir();
                float plane = R(0.62f, 0.8f);
                for (int i = 0; i < verts.Count; i++)
                {
                    float over = Vector3.Dot(verts[i], n) - plane;
                    if (over > 0f) verts[i] -= n * over * 0.9f;
                }
            }

            // Normal de cada cara (hacia afuera) y, por vertice compartido, las caras que lo tocan.
            int faceCount = tri.Count / 3;
            var faceNormal = new Vector3[faceCount];
            var touching = new List<int>[verts.Count];
            for (int i = 0; i < verts.Count; i++) touching[i] = new List<int>(6);
            for (int f = 0; f < faceCount; f++)
            {
                int a = tri[f * 3], b = tri[f * 3 + 1], c = tri[f * 3 + 2];
                Vector3 nrm = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]).normalized;
                if (Vector3.Dot(nrm, (verts[a] + verts[b] + verts[c]) / 3f) < 0f) { tri[f * 3 + 1] = c; tri[f * 3 + 2] = b; nrm = -nrm; }
                faceNormal[f] = nrm;
                touching[a].Add(f); touching[b].Add(f); touching[c].Add(f);
            }
            float cut = Mathf.Cos(EdgeAngle * Mathf.Deg2Rad);
            // Tono gris tibio por vertice (saturacion < 0,08: el shader lo toma como piedra), un poco mas claro arriba.
            var tone = new float[verts.Count];
            for (int i = 0; i < verts.Count; i++) tone[i] = Mathf.Clamp01(0.45f + 0.35f * verts[i].normalized.y + R(-0.15f, 0.15f));

            int n3 = tri.Count;
            var pos = new Vector3[n3];
            var normals = new Vector3[n3];
            var colors = new Color[n3];
            var uvs = new Vector2[n3];
            var idx = new int[n3];
            for (int f = 0; f < faceCount; f++)
            {
                float faceShade = R(0.95f, 1.05f);
                for (int k = 0; k < 3; k++)
                {
                    int i = f * 3 + k, v = tri[i];
                    Vector3 smooth = Vector3.zero;
                    foreach (int g in touching[v])
                        if (Vector3.Dot(faceNormal[g], faceNormal[f]) >= cut) smooth += faceNormal[g];
                    pos[i] = verts[v];
                    normals[i] = smooth.sqrMagnitude > 1e-8f ? smooth.normalized : faceNormal[f];
                    Color c = Color.Lerp(Low, High, tone[v]) * faceShade;
                    c.a = 1f;
                    colors[i] = c;
                    uvs[i] = new Vector2(k == 1 ? 1f : 0f, k == 2 ? 1f : 0f);
                    idx[i] = i;
                }
            }
            var mesh = new Mesh { name = ball ? "RockBall" : "RockBody" };
            mesh.vertices = pos;
            mesh.normals = normals;
            mesh.colors = colors;
            mesh.uv = uvs;
            mesh.triangles = idx;
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Aristas de mas de este angulo quedan marcadas (cortes); el resto, suave.</summary>
        internal const float EdgeAngle = 50f;

        private static int Midpoint(List<Vector3> verts, Dictionary<long, int> cache, int a, int b)
        {
            long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
            if (cache.TryGetValue(key, out int m)) return m;
            verts.Add(((verts[a] + verts[b]) * 0.5f).normalized);
            m = verts.Count - 1;
            cache[key] = m;
            return m;
        }
    }
}
