using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using SpellSimulator.Combat;
using SpellSimulator.Core;
using SpellSimulator.Player;

namespace SpellSimulator.Net
{
    /// <summary>
    /// Contacto entre jugadores en red: manotazos con las manos de VR y objetos que golpean a otro jugador. Autoridad:
    /// <list type="bullet">
    /// <item>El ANFITRIÓN decide cada golpe una sola vez: valida el manotazo que pide el atacante (distancia, velocidad, enfriamiento por par
    /// atacante-víctima y tope de frecuencia) y detecta él mismo los objetos que tocan a un jugador remoto (<see cref="NetPlayerContact"/>,
    /// porque él simula lo suelto).</item>
    /// <item>La VÍCTIMA aplica el efecto en su propio cuerpo (cada uno manda sobre el suyo): empuje y, en Libre, el daño con sus propias reglas
    /// (respeta «sin daño»). En Duelo el daño lo pone el anfitrión en la vida del duelo y a la víctima solo le llega el empuje.</item>
    /// <item>Un cliente no se lastima con los choques locales contra cuerpos de red (ver <c>ImpactDamage</c>): esos los decide el anfitrión.
    /// El anfitrión, que simula los objetos, se lastima con sus choques reales como siempre.</item>
    /// </list>
    /// Manotazo: lo detecta el atacante (sus manos son exactas en su máquina) cuando una mano de VR rápida entra al cuerpo de otro jugador.
    /// fisica31: en PC se pega con el clic mirando a otro jugador de cerca (<see cref="TryPunch"/>, lo pide <c>PlayerInteractor</c>) o tirando
    /// objetos. El empuje va por <see cref="PlayerMovement.Knock"/>: antes se sumaba como fuerza y el freno del movimiento se lo comía.
    /// </summary>
    public sealed class NetContact
    {
        private const string MHit = "pc.hit", MApply = "pc.apply";
        private const byte KindSlap = 0, KindObject = 1;
        private const float HandVelocityRate = 30f;
        private const float HandMargin = 0.07f;
        /// <summary>Tolerancia (m) del anfitrión entre la mano que informa el atacante y el cuerpo de la víctima en su copia (latencia).</summary>
        private const float ServerHandSlack = 0.7f;
        /// <summary>Velocidad de mano máxima que se acepta (m/s); más es un error o una trampa.</summary>
        private const float MaxHandSpeed = 14f;
        /// <summary>Masa (kg) de un brazo para el daño de Duelo.</summary>
        private const float ArmMass = 4f;

        public static NetContact Active { get; private set; }

        private readonly NetworkManager nm;
        private readonly NetRateLimiter limiter;
        private readonly Dictionary<ulong, float> lastHit = new Dictionary<ulong, float>(16);      // anfitrión: (atacante, víctima)
        private readonly Dictionary<ulong, float> lastObjectHit = new Dictionary<ulong, float>(32); // anfitrión: (objeto, víctima)
        private readonly Dictionary<ulong, float> localTries = new Dictionary<ulong, float>(8);    // atacante: no insistir
        private readonly Vector3[] handPrev = new Vector3[2];
        private readonly Vector3[] handVel = new Vector3[2];
        /// <summary>Más rápido que esto (m/s) no es un brazo: es el giro por pasos o un traslado.</summary>
        private const float HandJump = 15f;
        private readonly bool[] handSeen = new bool[2];
        private Rigidbody localBody;
        private PlayerMovement localMovement;
        private Health localHealth;
        private ImpactDamage localImpact;
        private Transform localRoot;

        /// <summary>Golpes que el anfitrión aceptó / rechazó (diagnóstico y pruebas con dos equipos).</summary>
        public int HitsApproved { get; private set; }
        public int HitsDenied { get; private set; }
        /// <summary>Golpes que recibió este jugador (los aplicó en su cuerpo).</summary>
        public int HitsReceived { get; private set; }

        public NetContact(NetworkManager manager, NetRateLimiter rateLimiter)
        {
            nm = manager;
            limiter = rateLimiter;
        }

        public void Begin()
        {
            Active = this;
            var cm = nm.CustomMessagingManager;
            cm.RegisterNamedMessageHandler(MHit, OnHitMessage);
            cm.RegisterNamedMessageHandler(MApply, OnApplyMessage);
        }

        public void End()
        {
            if (Active == this) Active = null;
            if (nm != null && nm.CustomMessagingManager != null)
            {
                nm.CustomMessagingManager.UnregisterNamedMessageHandler(MHit);
                nm.CustomMessagingManager.UnregisterNamedMessageHandler(MApply);
            }
            lastHit.Clear();
            lastObjectHit.Clear();
            localTries.Clear();
        }

        // ---------------------------------------------------------------- atacante: manotazos de VR

        /// <summary>Cada paso físico: mira si una mano de VR local entró rápido al cuerpo de otro jugador.</summary>
        public void Tick(float dt)
        {
            VrArmsRig rig = PlatformDetector.IsVR && ResolveLocal() ? VrArmsRig.LocalVr : null;
            NetArmGrab arms = NetArmGrab.Active;
            for (int h = 0; h < 2; h++)
            {
                bool right = h == 1;
                // fisica31: el puño, no la muñeca (quedaba ~10 cm atrás y casi nunca entraba al cuerpo del otro).
                if (rig == null || !rig.TryGetFist(right, out Vector3 hand)) { handSeen[h] = false; continue; }
                // La mano respecto del propio cuerpo: caminar hacia alguien no es pegarle. Un salto brusco (giro por pasos, traslado) tampoco.
                Vector3 local = localRoot.InverseTransformPoint(hand);
                if (handSeen[h] && (local - handPrev[h]).sqrMagnitude > HandJump * HandJump * dt * dt) handSeen[h] = false;
                if (!handSeen[h]) { handPrev[h] = local; handVel[h] = Vector3.zero; handSeen[h] = true; continue; }
                handVel[h] = PlayerContactMath.SmoothVelocity(handVel[h], handPrev[h], local, dt, HandVelocityRate);
                Vector3 middle = localRoot.TransformPoint((handPrev[h] + local) * 0.5f);
                handPrev[h] = local;
                if (arms != null && (arms.Holding(right) || arms.IsPulled)) continue; // la mano que lleva un brazo, o a la que llevan, no pega
                float speed = handVel[h].magnitude;
                if (PlayerContactMath.SlapStrength(speed) <= 0f) continue;
                Vector3 velocity = localRoot.TransformDirection(handVel[h]);
                if (!TrySlap(hand, velocity, right)) TrySlap(middle, velocity, right); // un golpe rápido cruza el cuerpo entre dos pasos
            }
        }

        /// <summary>PC (fisica31): el jugador que está en la mira a menos de <paramref name="reach"/> m (el más cercano), o -1.</summary>
        public int AimPlayer(Ray ray, float reach, out float distance)
        {
            var players = PlayerRegistry.Players;
            int best = -1;
            distance = reach;
            for (int i = 0; i < players.Count; i++)
            {
                IPlayerContext p = players[i];
                if (p == null || p.IsLocal || p.Root == null || p.OwnerId < 0) continue;
                if (!PlayerContactMath.AimHits(ray.origin, ray.direction, p.Root.position, distance, out float along)) continue;
                best = p.OwnerId;
                distance = along;
            }
            return best;
        }

        /// <summary>
        /// PC (fisica31): empujón con el puño a ese jugador, por el mismo camino que el manotazo de VR. Correr hacia él pega más fuerte.
        /// False si todavía no pasó el enfriamiento.
        /// </summary>
        public bool TryPunch(int victimId, Ray ray, float distance)
        {
            if (victimId < 0 || !ResolveLocal()) return false;
            ulong me = (ulong)PlayerRegistry.LocalOwnerId, victim = (ulong)victimId;
            ulong key = PlayerContactMath.PairKey(me, victim);
            float now = Time.time;
            if (!PlayerContactMath.PairReady(localTries.TryGetValue(key, out float last) ? last : -1f, now)) return false;
            localTries[key] = now;
            float run = localBody != null ? Mathf.Max(0f, Vector3.Dot(localBody.linearVelocity, ray.direction)) : 0f;
            Vector3 velocity = ray.direction * Mathf.Min(PlayerContactMath.PunchSpeed + run * 0.4f, PlayerContactMath.PunchMaxSpeed);
            Vector3 point = ray.GetPoint(distance);
            if (nm.IsServer) ServerSlap(me, victim, point, velocity);
            else SendHit(victim, point, velocity);
            HitSound(point, 0.8f);
            return true;
        }

        private static void HitSound(Vector3 at, float volume)
        {
            if (Audio.AudioDirector.Instance != null) Audio.AudioDirector.Instance.Play("impact_wood", at, volume);
        }

        private bool TrySlap(Vector3 hand, Vector3 velocity, bool right)
        {
            var players = PlayerRegistry.Players;
            ulong me = (ulong)PlayerRegistry.LocalOwnerId;
            float now = Time.time;
            for (int i = 0; i < players.Count; i++)
            {
                IPlayerContext p = players[i];
                if (p == null || p.IsLocal || p.Root == null || p.OwnerId < 0) continue;
                if (!PlayerContactMath.HandTouches(hand, p.Root.position, HandMargin)) continue;
                ulong victim = (ulong)p.OwnerId;
                ulong key = PlayerContactMath.PairKey(me, victim);
                if (!PlayerContactMath.PairReady(localTries.TryGetValue(key, out float last) ? last : -1f, now)) continue;
                localTries[key] = now; // el atacante no insiste mientras va el pedido (el anfitrión tiene su propio enfriamiento)
                Haptics.Pulse(right ? Interfaces.HandType.Right : Interfaces.HandType.Left, 0.5f, 0.06f);
                if (nm.IsServer) ServerSlap(me, victim, hand, velocity);
                else SendHit(victim, hand, velocity);
                HitSound(hand, 0.8f);
                return true; // una mano golpea a uno por paso
            }
            return false;
        }

        private void SendHit(ulong victim, Vector3 hand, Vector3 velocity)
        {
            using (var w = new FastBufferWriter(8 + 12 + 12, Allocator.Temp))
            {
                w.WriteValueSafe(victim);
                w.WriteValueSafe(hand);
                w.WriteValueSafe(velocity);
                nm.CustomMessagingManager.SendNamedMessage(MHit, NetworkManager.ServerClientId, w, NetworkDelivery.Reliable);
            }
        }

        // ---------------------------------------------------------------- anfitrión: valida y reparte

        private void OnHitMessage(ulong sender, FastBufferReader r)
        {
            if (!nm.IsServer || !limiter.Allow(sender, NetChannel.Contact, Time.unscaledTime)) return;
            r.ReadValueSafe(out ulong victim);
            r.ReadValueSafe(out Vector3 hand);
            r.ReadValueSafe(out Vector3 velocity);
            ServerSlap(sender, victim, hand, velocity);
        }

        private void ServerSlap(ulong attacker, ulong victim, Vector3 hand, Vector3 velocity)
        {
            IPlayerContext a = PlayerRegistry.ById((int)attacker), v = PlayerRegistry.ById((int)victim);
            float speed = velocity.magnitude;
            bool ok = attacker != victim && a != null && a.Root != null && v != null && v.Root != null
                      && speed <= MaxHandSpeed && !float.IsNaN(speed)
                      && Vector3.Distance(a.Root.position, v.Root.position) <= PlayerContactMath.SlapReach
                      && PlayerContactMath.CapsuleDistance(hand, v.Root.position) <= ServerHandSlack
                      && PairReady(lastHit, attacker, victim);
            if (!ok) { HitsDenied++; return; }
            HitsApproved++;
            float duelDamage = DamageModel.DuelImpactDamage(speed, ArmMass);
            Deliver(victim, KindSlap, PlayerContactMath.SlapPush(velocity), speed, ArmMass, duelDamage);
            Debug.Log($"[Contacto] manotazo de {attacker} a {victim} ({speed:F1} m/s)");
        }

        /// <summary>
        /// Anfitrión: un objeto que simula él tocó a un jugador remoto (lo llama <see cref="NetPlayerContact"/>). <paramref name="sourceKey"/>
        /// identifica al objeto para el enfriamiento (el mismo objeto no golpea dos veces seguidas al mismo jugador).
        /// </summary>
        public void ServerObjectHit(ulong victim, Vector3 objectVelocity, float mass, Vector3 towardVictim, ulong sourceKey)
        {
            if (!nm.IsServer) return;
            float speed = objectVelocity.magnitude;
            if (speed < PlayerContactMath.ObjectMinSpeed) return;
            if (!PairReady(lastObjectHit, sourceKey, victim)) return;
            HitsApproved++;
            Vector3 push = PlayerContactMath.ObjectPush(towardVictim.normalized * speed, mass);
            Deliver(victim, KindObject, push, speed, mass, DamageModel.DuelImpactDamage(speed, mass));
            Debug.Log($"[Contacto] objeto contra {victim} ({speed:F1} m/s, {mass:F1} kg)");
        }

        private static bool PairReady(Dictionary<ulong, float> table, ulong source, ulong victim)
        {
            ulong key = PlayerContactMath.PairKey(source, victim);
            float now = Time.time;
            if (!PlayerContactMath.PairReady(table.TryGetValue(key, out float last) ? last : -1f, now)) return false;
            table[key] = now;
            return true;
        }

        /// <summary>Anfitrión: en Duelo pone el daño en la vida del duelo; después manda el golpe a la víctima (o lo aplica, si es él).</summary>
        private void Deliver(ulong victim, byte kind, Vector3 push, float speed, float mass, float duelDamage)
        {
            bool duelHandled = false;
            NetDuel duel = NetDuel.Active;
            if (duel != null && duel.InDuel)
            {
                // En un duelo el daño entre jugadores es solo entre los duelistas y lo pone el anfitrión (los espectadores no se lastiman).
                int index = duel.IndexOf(victim);
                duelHandled = true;
                if (index >= 0 && duel.CastsAllowed)
                {
                    Health h = duel.PlayerHealth(index);
                    if (h != null) h.Damage(duelDamage);
                }
            }
            if (victim == nm.LocalClientId) { Apply(kind, push, speed, mass, duelHandled); return; }
            using (var w = new FastBufferWriter(1 + 12 + 4 + 4 + 1, Allocator.Temp))
            {
                w.WriteValueSafe(kind);
                w.WriteValueSafe(push);
                w.WriteValueSafe(speed);
                w.WriteValueSafe(mass);
                w.WriteValueSafe(duelHandled);
                nm.CustomMessagingManager.SendNamedMessage(MApply, victim, w, NetworkDelivery.Reliable);
            }
        }

        // ---------------------------------------------------------------- víctima: aplica en su cuerpo

        private void OnApplyMessage(ulong sender, FastBufferReader r)
        {
            if (sender != NetworkManager.ServerClientId) return; // solo el anfitrión reparte golpes
            r.ReadValueSafe(out byte kind);
            r.ReadValueSafe(out Vector3 push);
            r.ReadValueSafe(out float speed);
            r.ReadValueSafe(out float mass);
            r.ReadValueSafe(out bool duelHandled);
            Apply(kind, push, speed, mass, duelHandled);
        }

        private void Apply(byte kind, Vector3 push, float speed, float mass, bool duelHandled)
        {
            if (!ResolveLocal()) return;
            HitsReceived++;
            if (localMovement != null && push.sqrMagnitude < 100f && localMovement.Knock(push)) HitSound(localRoot.position, 0.9f);
            if (!duelHandled)
            {
                if (kind == KindSlap) { if (localHealth != null) localHealth.Damage(PlayerContactMath.SlapDamage(speed)); }
                else if (localImpact != null) localImpact.ApplyRemoteHit(speed, mass);
            }
            if (PlatformDetector.IsVR)
            {
                float amplitude = kind == KindSlap ? 0.45f : 0.7f;
                Haptics.Pulse(Interfaces.HandType.Left, amplitude, 0.08f);
                Haptics.Pulse(Interfaces.HandType.Right, amplitude, 0.08f);
            }
        }

        private bool ResolveLocal()
        {
            IPlayerContext local = PlayerRegistry.Local;
            Transform root = local != null ? local.Root : null;
            if (root == null) return false;
            if (root != localRoot)
            {
                localRoot = root;
                localBody = root.GetComponent<Rigidbody>();
                localMovement = root.GetComponent<PlayerMovement>();
                localHealth = root.GetComponent<Health>();
                localImpact = root.GetComponent<ImpactDamage>();
            }
            else if (localHealth == null) { localHealth = root.GetComponent<Health>(); localImpact = root.GetComponent<ImpactDamage>(); }
            return true;
        }
    }
}
