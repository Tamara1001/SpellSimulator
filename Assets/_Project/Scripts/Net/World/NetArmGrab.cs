using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.Player;

namespace SpellSimulator.Net
{
    /// <summary>
    /// Agarrar del brazo a otro jugador y moverlo (fisica31), en VR (con la mano) y en PC (E mirándolo de cerca). Quien agarra manda a 20 Hz
    /// a dónde lleva esa muñeca; el ANFITRIÓN valida (distancia, un solo dueño por brazo, frecuencia) y se lo pasa a la VÍCTIMA, que mueve
    /// su propio brazo (<see cref="ArmReach"/>, lo ven todos) y, si tiran más allá del largo del brazo, deja que le arrastren el cuerpo
    /// (<see cref="PlayerMovement.Tow"/>). Saltar zafa. Sin noticias por <see cref="ArmGrabMath.Timeout"/> s, se suelta solo. En Duelo no se puede.
    /// </summary>
    public sealed class NetArmGrab
    {
        private const string MHold = "pa.hold", MPull = "pa.pull", MFree = "pa.free";
        private const byte Right = 1, HandRight = 2, First = 4, End_ = 8;
        private const float SendInterval = 0.05f;

        public static NetArmGrab Active { get; private set; }

        /// <summary>Lo que agarra una mano de este jugador.</summary>
        private struct Hold { public bool On, ArmRight, Sent; public ulong Victim; public Vector3 Target; public float MovedAt, NextSend; }
        /// <summary>Un brazo de este jugador que tiene otro.</summary>
        private struct Pull { public bool On, HandRight; public ulong Grabber; public Vector3 Target; public float At; }
        /// <summary>Anfitrión: quién tiene cada brazo.</summary>
        private struct Owner { public ulong Grabber; public bool HandRight; public float At; }

        private readonly NetworkManager nm;
        private readonly NetRateLimiter limiter;
        private readonly Hold[] holds = new Hold[2];
        private readonly Pull[] pulls = new Pull[2];
        private readonly Dictionary<ulong, Owner> owners = new Dictionary<ulong, Owner>(8);
        private float freeUntil = -1f;
        private Transform localRoot;
        private PlayerMovement movement;

        /// <summary>Agarres que el anfitrión aceptó y rechazó (diagnóstico).</summary>
        public int Accepted { get; private set; }
        public int Denied { get; private set; }
        /// <summary>True mientras otro jugador tiene alguno de los brazos de este.</summary>
        public bool IsPulled => pulls[0].On || pulls[1].On;

        public NetArmGrab(NetworkManager manager, NetRateLimiter rateLimiter)
        {
            nm = manager;
            limiter = rateLimiter;
        }

        public void Begin()
        {
            Active = this;
            var cm = nm.CustomMessagingManager;
            cm.RegisterNamedMessageHandler(MHold, OnHold);
            cm.RegisterNamedMessageHandler(MPull, OnPull);
            cm.RegisterNamedMessageHandler(MFree, OnFree);
        }

        public void End()
        {
            if (Active == this) Active = null;
            if (nm != null && nm.CustomMessagingManager != null)
            {
                nm.CustomMessagingManager.UnregisterNamedMessageHandler(MHold);
                nm.CustomMessagingManager.UnregisterNamedMessageHandler(MPull);
                nm.CustomMessagingManager.UnregisterNamedMessageHandler(MFree);
            }
            owners.Clear();
            holds[0] = holds[1] = default;
            pulls[0] = pulls[1] = default;
        }

        // ---------------------------------------------------------------- quien agarra

        /// <summary>Esa mano (PC: la derecha) tiene el brazo de otro.</summary>
        public bool Holding(bool hand) => holds[hand ? 1 : 0].On;

        /// <summary>VR: agarra el brazo de otro jugador más cercano a la mano, si hay uno al alcance.</summary>
        public bool TryBegin(bool hand, Vector3 point)
        {
            float best = ArmGrabMath.HandRadius;
            ulong victim = 0;
            bool arm = false, found = false;
            var players = PlayerRegistry.Players;
            for (int i = 0; i < players.Count; i++)
            {
                NetPlayer p = Other(players[i]);
                if (p == null) continue;
                for (int a = 0; a < 2; a++)
                {
                    if (!p.TryGetForearm(a == 1, out Vector3 elbow, out Vector3 wrist)) continue;
                    // Hasta la palma: la mano sigue unos centímetros más allá de la muñeca.
                    float d = ArmGrabMath.SegmentDistance(point, elbow, wrist + (wrist - elbow).normalized * 0.1f);
                    if (d >= best) continue;
                    best = d; victim = p.OwnerClientId; arm = a == 1; found = true;
                }
            }
            return found && Start(hand, victim, arm, point);
        }

        /// <summary>PC: agarra el brazo de ese jugador que está más cerca de la mira.</summary>
        public bool TryBeginAimed(int victimId, Ray ray, out float distance)
        {
            distance = 0f;
            NetPlayer p = victimId >= 0 ? NetPlayer.ByOwner((ulong)victimId) : null;
            if (p == null) return false;
            float best = float.MaxValue;
            bool arm = false;
            for (int a = 0; a < 2; a++)
            {
                if (!p.TryGetForearm(a == 1, out _, out Vector3 wrist)) continue;
                float d = ArmGrabMath.RayDistance(ray.origin, ray.direction, wrist, out float along);
                if (d >= best || along > ArmGrabMath.PcReach) continue;
                best = d; arm = a == 1; distance = along;
            }
            // Mirando al cuerpo alcanza: toma el brazo más cercano a la mira.
            return best < ArmGrabMath.AimRadius * 2f && Start(true, p.OwnerClientId, arm, ray.GetPoint(distance));
        }

        private static NetPlayer Other(IPlayerContext p) =>
            p == null || p.IsLocal || p.OwnerId < 0 || p.Root == null ? null : NetPlayer.ByOwner((ulong)p.OwnerId);

        private bool Start(bool hand, ulong victim, bool arm, Vector3 target)
        {
            NetDuel duel = NetDuel.Active;
            if (duel != null && duel.InDuel) return false;
            holds[hand ? 1 : 0] = new Hold { On = true, ArmRight = arm, Victim = victim, Target = target, MovedAt = Time.time };
            Send(hand, false);
            return holds[hand ? 1 : 0].On; // el anfitrión puede haberlo rechazado en el acto
        }

        /// <summary>A dónde lleva la muñeca agarrada (mundo). Llamar cada cuadro mientras se sostiene.</summary>
        public void Move(bool hand, Vector3 target)
        {
            ref Hold h = ref holds[hand ? 1 : 0];
            if (!h.On) return;
            h.Target = target;
            h.MovedAt = Time.time;
        }

        /// <summary>Muñeca de la víctima como se ve acá (para el brazo del que agarra en PC).</summary>
        public bool TryGetHeldWrist(bool hand, out Vector3 wrist)
        {
            wrist = Vector3.zero;
            Hold h = holds[hand ? 1 : 0];
            NetPlayer p = h.On ? NetPlayer.ByOwner(h.Victim) : null;
            return p != null && p.TryGetForearm(h.ArmRight, out _, out wrist);
        }

        public void Release(bool hand)
        {
            if (!holds[hand ? 1 : 0].On) return;
            Send(hand, true);
            holds[hand ? 1 : 0] = default;
        }

        private void Send(bool hand, bool end)
        {
            ref Hold h = ref holds[hand ? 1 : 0];
            bool first = !h.Sent;
            h.Sent = true;
            h.NextSend = Time.unscaledTime + SendInterval;
            byte flags = (byte)((h.ArmRight ? Right : 0) | (hand ? HandRight : 0) | (first ? First : 0) | (end ? End_ : 0));
            ulong victim = h.Victim;
            Vector3 target = h.Target;
            if (nm.IsServer) { ServerHold(nm.LocalClientId, victim, flags, target); return; }
            using (var w = new FastBufferWriter(8 + 1 + 12, Allocator.Temp))
            {
                w.WriteValueSafe(victim);
                w.WriteValueSafe(flags);
                w.WriteValueSafe(target);
                nm.CustomMessagingManager.SendNamedMessage(MHold, NetworkManager.ServerClientId, w,
                    NetworkDelivery.ReliableSequenced); // todo en orden: un movimiento no puede llegar antes que su agarre
            }
        }

        // ---------------------------------------------------------------- anfitrión

        private void OnHold(ulong sender, FastBufferReader r)
        {
            if (!nm.IsServer) return;
            r.ReadValueSafe(out ulong victim);
            r.ReadValueSafe(out byte flags);
            r.ReadValueSafe(out Vector3 target);
            // El final siempre pasa: si se descartara, el brazo quedaría tomado hasta el tiempo de espera.
            if ((flags & End_) == 0 && !limiter.Allow(sender, NetChannel.ArmGrab, Time.unscaledTime)) return;
            ServerHold(sender, victim, flags, target);
        }

        private void ServerHold(ulong grabber, ulong victim, byte flags, Vector3 target)
        {
            ulong key = victim * 2UL + ((flags & Right) != 0 ? 1UL : 0UL);
            float now = Time.time;
            bool hand = (flags & HandRight) != 0;
            bool taken = owners.TryGetValue(key, out Owner o) && now - o.At < ArmGrabMath.Timeout;
            bool mine = taken && o.Grabber == grabber && o.HandRight == hand;
            if ((flags & End_) != 0)
            {
                if (!mine) return;
                owners.Remove(key);
                Relay(victim, grabber, flags, target);
                return;
            }
            // Un movimiento que venía en camino no vuelve a tomar un brazo ya soltado.
            if (!mine && (flags & First) == 0) { SendFree(grabber, hand, victim); return; }
            IPlayerContext a = PlayerRegistry.ById((int)grabber), v = PlayerRegistry.ById((int)victim);
            NetDuel duel = NetDuel.Active;
            bool ok = grabber != victim && (!taken || mine) && a != null && a.Root != null && v != null && v.Root != null
                      && (duel == null || !duel.InDuel) && ArmGrabMath.Plausible(a.Root.position, v.Root.position, target);
            if (!ok)
            {
                Denied++;
                if (mine) { owners.Remove(key); Relay(victim, grabber, (byte)(flags | End_), target); }
                SendFree(grabber, hand, victim);
                return;
            }
            if (!mine) { Accepted++; Debug.Log($"[Contacto] {grabber} agarra del brazo a {victim}"); }
            owners[key] = new Owner { Grabber = grabber, HandRight = hand, At = now };
            Relay(victim, grabber, flags, target);
        }

        private void Relay(ulong victim, ulong grabber, byte flags, Vector3 target)
        {
            if (victim == nm.LocalClientId) { ApplyPull(grabber, flags, target); return; }
            using (var w = new FastBufferWriter(8 + 1 + 12, Allocator.Temp))
            {
                w.WriteValueSafe(grabber);
                w.WriteValueSafe(flags);
                w.WriteValueSafe(target);
                nm.CustomMessagingManager.SendNamedMessage(MPull, victim, w,
                    NetworkDelivery.ReliableSequenced);
            }
        }

        /// <summary>Le avisa a quien agarra que ya no tiene ese brazo.</summary>
        private void SendFree(ulong grabber, bool hand, ulong victim)
        {
            if (grabber == nm.LocalClientId) { Lose(hand, victim); return; }
            using (var w = new FastBufferWriter(8 + 1, Allocator.Temp))
            {
                w.WriteValueSafe(victim);
                w.WriteValueSafe((byte)(hand ? HandRight : 0));
                nm.CustomMessagingManager.SendNamedMessage(MFree, grabber, w, NetworkDelivery.ReliableSequenced);
            }
        }

        /// <summary>Esa mano pierde el brazo de esa víctima (un aviso atrasado no corta el agarre a otro).</summary>
        private void Lose(bool hand, ulong victim)
        {
            ref Hold h = ref holds[hand ? 1 : 0];
            if (h.On && h.Victim == victim) h = default;
        }

        /// <summary>Cliente que agarraba: el anfitrión avisa que se cortó. Anfitrión: una víctima se zafó (flags: qué brazo suyo).</summary>
        private void OnFree(ulong sender, FastBufferReader r)
        {
            r.ReadValueSafe(out ulong other); // al que agarraba: la víctima. Al anfitrión: quién la tenía.
            r.ReadValueSafe(out byte flags);
            if (nm.IsServer) ServerFree(sender, (flags & Right) != 0, other);
            else if (sender == NetworkManager.ServerClientId) Lose((flags & HandRight) != 0, other);
        }

        private void ServerFree(ulong victim, bool arm, ulong grabber)
        {
            ulong key = victim * 2UL + (arm ? 1UL : 0UL);
            if (!owners.TryGetValue(key, out Owner o) || o.Grabber != grabber) return;
            owners.Remove(key);
            SendFree(o.Grabber, o.HandRight, victim);
        }

        // ---------------------------------------------------------------- víctima

        private void OnPull(ulong sender, FastBufferReader r)
        {
            if (sender != NetworkManager.ServerClientId) return;
            r.ReadValueSafe(out ulong grabber);
            r.ReadValueSafe(out byte flags);
            r.ReadValueSafe(out Vector3 target);
            ApplyPull(grabber, flags, target);
        }

        private void ApplyPull(ulong grabber, byte flags, Vector3 target)
        {
            bool arm = (flags & Right) != 0;
            ref Pull p = ref pulls[arm ? 1 : 0];
            if ((flags & End_) != 0) { if (p.On && p.Grabber == grabber) p = default; return; }
            if (!p.On && (flags & First) == 0) return; // ya se soltó: un movimiento atrasado
            if (Time.time < freeUntil) { Free(arm, grabber); return; }
            if (!p.On)
            {
                if (PlatformDetector.IsVR) Haptics.Pulse(arm ? Interfaces.HandType.Right : Interfaces.HandType.Left, 0.5f, 0.1f);
                Hud.Notify("arm.pulled", "Te agarraron del brazo: saltá para zafarte", 2.5f);
            }
            p = new Pull { On = true, Grabber = grabber, HandRight = (flags & HandRight) != 0, Target = target, At = Time.time };
        }

        private void Free(bool arm) => Free(arm, pulls[arm ? 1 : 0].Grabber);

        private void Free(bool arm, ulong grabber)
        {
            pulls[arm ? 1 : 0] = default;
            if (nm.IsServer) { ServerFree(nm.LocalClientId, arm, grabber); return; }
            using (var w = new FastBufferWriter(8 + 1, Allocator.Temp))
            {
                w.WriteValueSafe(grabber);
                w.WriteValueSafe((byte)(arm ? Right : 0));
                nm.CustomMessagingManager.SendNamedMessage(MFree, NetworkManager.ServerClientId, w, NetworkDelivery.ReliableSequenced);
            }
        }

        /// <summary>Cada cuadro, desde el jugador local: saltar con el brazo agarrado zafa; leer o dibujar en vista completa también.</summary>
        public void LocalFrame(bool breakFree)
        {
            if (!breakFree || !IsPulled) return;
            freeUntil = Time.time + ArmGrabMath.FreeSeconds;
            if (pulls[0].On) Free(false);
            if (pulls[1].On) Free(true);
        }

        // ---------------------------------------------------------------- paso físico

        public void Tick()
        {
            float now = Time.time;
            for (int h = 0; h < 2; h++)
            {
                if (!holds[h].On) continue;
                bool gone = NetPlayer.ByOwner(holds[h].Victim) == null;
                if (gone || now - holds[h].MovedAt > ArmGrabMath.Timeout) Release(h == 1); // menú abierto, desmayo, se fue
                else if (Time.unscaledTime >= holds[h].NextSend) Send(h == 1, false);
            }
            if (!IsPulled) return;
            IPlayerContext local = PlayerRegistry.Local;
            if (local == null || local.Root == null || local.Head == null) { if (pulls[0].On) Free(false); if (pulls[1].On) Free(true); return; }
            if (localRoot != local.Root) { localRoot = local.Root; movement = localRoot.GetComponent<PlayerMovement>(); }
            Vector3 right = Vector3.ProjectOnPlane(local.Head.right, Vector3.up).normalized;
            Vector3 tow = Vector3.zero;
            for (int a = 0; a < 2; a++)
            {
                if (!pulls[a].On) continue;
                if (now - pulls[a].At > ArmGrabMath.Timeout) { Free(a == 1); continue; } // que quien agarra se entere
                Vector3 target = pulls[a].Target, shoulder = ArmGrabMath.Shoulder(local.Head.position, right, a == 1);
                if (ArmGrabMath.Stretch(shoulder, target) > ArmGrabMath.BreakStretch) { Free(a == 1); continue; }
                ArmReach.Set(a == 1, target, 0.15f);
                Vector3 pull = ArmGrabMath.Tow(shoulder, target, PlatformDetector.IsVR);
                if (pull.sqrMagnitude > tow.sqrMagnitude) tow = pull;
            }
            if (tow.sqrMagnitude > 0f && movement != null) movement.Tow(tow);
        }
    }
}
