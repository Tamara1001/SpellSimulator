using UnityEngine;
using SpellSimulator.Combat;
using SpellSimulator.Player;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Vidrio que se rompe de un golpe (el disco del piso de la terraza). Lo rompe un objeto que llega rapido con impulso
    /// suficiente (una piedra tirada) o uno muy pesado aunque venga lento (la roca de tierra); el jugador caminando o saltando
    /// encima, lo que lleva en la mano y lo que apoya despacio, no (<see cref="GlassBreakMath.ShouldBreak"/>).
    /// Al romperse se apagan su malla, la de sus hijos (el grabado) y sus colliders, salen esquirlas planas de <see cref="DebrisPool"/>
    /// (30 en PC, 14 en Quest) con el mismo material y suena a vidrio. Quien estaba parado encima cae sin daño: queda invulnerable
    /// hasta un rato despues de tocar el piso. El reinicio del mundo lo deja entero (las esquirlas las borra el pool).
    /// Sin GC por frame; lo que aloca (buscar quien esta encima) pasa solo al romperse.
    /// </summary>
    public sealed class ImpactBreakable : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private const int MaxRiders = 4;
        /// <summary>Segundos despues de aterrizar en que sigue sin recibir daño (las esquirlas que caen detras).</summary>
        private const float GraceAfterLanding = 0.8f;
        /// <summary>Tope de la invulnerabilidad aunque no aterrice (cae por fuera de la torre, se queda colgado).</summary>
        private const float GraceMax = 5f;
        /// <summary>Distancia horizontal a un jugador encima en la que no se crea esquirla (no aparecer dentro de su cuerpo).</summary>
        private const float RiderClearance = 0.7f;

        [Header("Golpe que lo rompe")]
        [SerializeField, Tooltip("m/s desde los que un objeto liviano rompe (piedra tirada ~7, soltada ~4).")]
        private float minSpeed = GlassBreakMath.DefaultMinSpeed;
        [SerializeField, Tooltip("Impulso minimo (kg·m/s) de un objeto rapido.")]
        private float lightImpulse = GlassBreakMath.DefaultLightImpulse;
        [SerializeField, Tooltip("Impulso que rompe aunque venga lento (roca de tierra de ~120 kg).")]
        private float heavyImpulse = GlassBreakMath.DefaultHeavyImpulse;

        [Header("Sonido")]
        [SerializeField] private AudioSource source;
        [SerializeField, Tooltip("Golpes de vidrio: se tocan dos juntos al romperse.")] private AudioClip[] clips;

        private Renderer[] renderers;
        private Collider[] colliders;
        private Renderer mainRenderer;
        private MeshFilter filter;
        private int nextClip;
        private float breakTime;

        private readonly Collider[] overlap = new Collider[32];
        private readonly PlayerMovement[] riders = new PlayerMovement[MaxRiders];
        private readonly Health[] riderHealth = new Health[MaxRiders];
        private readonly bool[] shielded = new bool[MaxRiders];
        private readonly float[] landedAt = new float[MaxRiders];
        // smoke16: cuerpo y altura de cada jugador al romperse (para saber si ya aterrizo de verdad).
        private readonly Rigidbody[] riderBody = new Rigidbody[MaxRiders];
        private readonly float[] riderStartY = new float[MaxRiders];
        private int riderCount;

        /// <summary>Esta roto (hasta el reinicio del mundo).</summary>
        public bool Broken { get; private set; }
        /// <summary>Veces que se rompio (harness).</summary>
        public int Breaks { get; private set; }
        /// <summary>Esquirlas que solto la ultima vez (harness).</summary>
        public int LastShards { get; private set; }
        /// <summary>Jugadores que estaban encima la ultima vez (harness).</summary>
        public int LastRiders { get; private set; }

        /// <summary>Lo arma el editor: fuente de sonido y golpes de vidrio.</summary>
        public void Configure(AudioSource audio, AudioClip[] glassClips)
        {
            source = audio;
            clips = glassClips;
        }

        private void Awake()
        {
            mainRenderer = GetComponent<Renderer>();
            filter = GetComponent<MeshFilter>();
            renderers = GetComponentsInChildren<Renderer>(true);
            var all = GetComponents<Collider>();
            int n = 0;
            foreach (var c in all) if (!c.isTrigger) n++;
            colliders = new Collider[n];
            n = 0;
            foreach (var c in all) if (!c.isTrigger) colliders[n++] = c;
        }

        private void OnEnable() => MagicWorld.WorldReset += Restore;

        private void OnDisable()
        {
            MagicWorld.WorldReset -= Restore;
            EndAllGrace();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (Broken || !Core.DestructibleWorld.On) return; // destruible22: con el mundo no destruible el vidrio aguanta
            Rigidbody other = collision.rigidbody;
            if (other == null || other.isKinematic) return;
            // El jugador (caminar, saltar, caer encima) y lo que lleva no lo rompen.
            if (other.GetComponentInParent<PlayerMovement>() != null) return;
            if (PlayerHeld.IsHeld(other.transform) || PlayerHeld.IsHeldByMover(other)) return;
            float speed = collision.relativeVelocity.magnitude;
            if (!GlassBreakMath.ShouldBreak(speed, other.mass, minSpeed, lightImpulse, heavyImpulse)) return;
            Vector3 hit = collision.contactCount > 0 ? collision.GetContact(0).point : other.position;
            Break(hit, 0.4f + speed * other.mass / Mathf.Max(heavyImpulse, 1f));
            // Lo que lo rompio sigue de largo (pierde algo de velocidad) en vez de rebotar en un piso que ya no esta.
            Vector3 v = other.linearVelocity;
            other.linearVelocity = new Vector3(v.x * 0.6f, -Mathf.Max(1f, Mathf.Abs(v.y) * 0.5f), v.z * 0.6f);
        }

        /// <summary>Se rompe desde <paramref name="hit"/>; <paramref name="strength"/> (0-1) es cuanto salen despedidas las esquirlas.</summary>
        public void Break(Vector3 hit, float strength)
        {
            if (Broken) return;
            Broken = true;
            Breaks++;
            breakTime = Time.time;

            Bounds local = filter != null && filter.sharedMesh != null ? filter.sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.one);
            Vector3 scale = transform.lossyScale;
            float radius = Mathf.Max(local.extents.x * scale.x, local.extents.z * scale.z);
            float thick = Mathf.Max(local.size.y * scale.y, 0.02f);
            Vector3 center = transform.TransformPoint(local.center);

            FindRiders(center, radius, thick);
            for (int i = 0; i < colliders.Length; i++) if (colliders[i] != null) colliders[i].enabled = false;
            for (int i = 0; i < renderers.Length; i++) if (renderers[i] != null) renderers[i].enabled = false;
            SpawnShards(center, radius, thick, hit, strength);
            PlaySound(center);
        }

        /// <summary>Jugadores parados encima: caen sin daño (invulnerables hasta un rato despues de aterrizar).</summary>
        private void FindRiders(Vector3 center, float radius, float thick)
        {
            EndAllGrace();
            Vector3 up = transform.up;
            Vector3 half = new Vector3(radius, 1.1f, radius);
            int n = Physics.OverlapBoxNonAlloc(center + up * (thick * 0.5f + 1.1f), half, overlap, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n && riderCount < MaxRiders; i++)
            {
                var player = overlap[i].GetComponentInParent<PlayerMovement>();
                if (player == null) continue;
                bool seen = false;
                for (int k = 0; k < riderCount; k++) if (riders[k] == player) { seen = true; break; }
                if (seen) continue;
                var health = player.GetComponentInParent<Health>();
                riders[riderCount] = player;
                riderHealth[riderCount] = health;
                // Proteccion apilable (Health.AddShield), no Invulnerable: PlayerVitality reescribe Invulnerable cada 0,25 s (KI-216).
                shielded[riderCount] = health != null;
                if (health != null) health.AddShield();
                landedAt[riderCount] = -1f;
                riderBody[riderCount] = player.GetComponent<Rigidbody>();
                riderStartY[riderCount] = player.transform.position.y;
                riderCount++;
            }
            LastRiders = riderCount;
        }

        private void SpawnShards(Vector3 center, float radius, float thick, Vector3 hit, float strength)
        {
            int count = PlatformDetector.IsVR ? GlassBreakMath.ShardsVR : GlassBreakMath.ShardsPC;
            Material material = mainRenderer != null ? mainRenderer.sharedMaterial : null;
            Color tint = material != null && material.HasProperty(BaseColorId) ? material.GetColor(BaseColorId) : new Color(0.8f, 0.92f, 1f, 0.45f);
            Vector3 right = transform.right, forward = transform.forward;
            Quaternion rot = transform.rotation;
            float reach = radius * 1.2f;
            int spawned = 0;
            for (int i = 0; i < count; i++)
            {
                GlassBreakMath.Shard(i, count, radius, out Vector2 p, out float side, out float yaw);
                Vector3 at = center + right * p.x + forward * p.y;
                if (NearRider(at)) continue;
                float tilt = (GlassBreakMath.Hash01(i + 211) - 0.5f) * 16f;
                Quaternion shardRot = rot * Quaternion.Euler(tilt, yaw, 0f);
                Vector3 size = new Vector3(side * GlassBreakMath.Hash01(i + 307) * 0.4f + side * 0.6f, thick, side);
                Rigidbody rb = DebrisPool.Spawn(at, shardRot, size, material, tint, GlassBreakMath.ShardMass);
                if (rb == null) continue;
                spawned++;
                rb.linearVelocity = GlassBreakMath.ShardVelocity(at, hit, reach, strength);
                rb.angularVelocity = new Vector3(GlassBreakMath.Hash01(i + 401) - 0.5f, 0f, GlassBreakMath.Hash01(i + 503) - 0.5f) * 6f;
            }
            LastShards = spawned;
        }

        private bool NearRider(Vector3 at)
        {
            for (int k = 0; k < riderCount; k++)
            {
                if (riders[k] == null) continue;
                Vector3 d = riders[k].transform.position - at;
                d.y = 0f;
                if (d.sqrMagnitude < RiderClearance * RiderClearance) return true;
            }
            return false;
        }

        private void PlaySound(Vector3 at)
        {
            if (source == null || clips == null || clips.Length == 0) return;
            source.transform.position = at;
            float volume = Audio.AudioDirector.EffectsScale;   // audio20: slider de Efectos
            source.pitch = Random.Range(0.92f, 1.08f);   // audio21: cada rotura suena un poco distinta
            source.PlayOneShot(clips[nextClip % clips.Length], volume);
            if (clips.Length > 1) source.PlayOneShot(clips[(nextClip + 2) % clips.Length], 0.7f * volume);   // con un solo clip (el del equipo) no se dobla
            nextClip = (nextClip + 1) % clips.Length;
        }

        private void Update()
        {
            if (riderCount == 0) return;
            float elapsed = Time.time - breakTime;
            bool any = false;
            for (int k = 0; k < riderCount; k++)
            {
                if (riders[k] == null) continue;
                // smoke16: aterrizado = en el piso, casi quieto en vertical y mas abajo que al empezar. Si vuelve a caer (estaba apoyado en algo
                // que tambien se iba), se espera otra vez: la proteccion solo vence GraceAfterLanding despues del apoyo de verdad.
                float vy = riderBody[k] != null ? riderBody[k].linearVelocity.y : 0f;
                bool landed = elapsed > 0.3f && GlassBreakMath.RiderLanded(riders[k].IsGrounded, vy, riderStartY[k] - riders[k].transform.position.y);
                if (landed) { if (landedAt[k] < 0f) landedAt[k] = Time.time; }
                else if (vy < -GlassBreakMath.LandedMaxFallSpeed) landedAt[k] = -1f;
                bool done = elapsed > GraceMax || (landedAt[k] >= 0f && Time.time - landedAt[k] > GraceAfterLanding);
                if (done) EndGrace(k);
                else any = true;
            }
            if (!any) riderCount = 0;
        }

        private void EndGrace(int k)
        {
            if (shielded[k] && riderHealth[k] != null) riderHealth[k].RemoveShield();
            shielded[k] = false;
            riders[k] = null;
            riderHealth[k] = null;
            riderBody[k] = null;
        }

        private void EndAllGrace()
        {
            for (int k = 0; k < riderCount; k++) EndGrace(k);
            riderCount = 0;
        }

        /// <summary>Reinicio del mundo: entero, visible y solido de nuevo.</summary>
        public void Restore()
        {
            EndAllGrace();
            if (!Broken) return;
            Broken = false;
            for (int i = 0; i < colliders.Length; i++) if (colliders[i] != null) colliders[i].enabled = true;
            for (int i = 0; i < renderers.Length; i++) if (renderers[i] != null) renderers[i].enabled = true;
        }
    }
}
