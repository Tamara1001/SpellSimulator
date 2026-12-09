using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using SpellSimulator.Lab;

namespace SpellSimulator.Net
{
    /// <summary>
    /// labred25: el laboratorio en red (antes no hacía nada en una sala: «solo en modo Libre»). Comparte el estado (el sello del banco y la mesa
    /// de variables, <see cref="LabNetMath"/>): cada 0,1 s se compara con lo último mandado o recibido y, si cambió en esta máquina, se manda
    /// entero (cliente → anfitrión → los demás; el último que escribe gana). Quien entra tarde recibe el estado del anfitrión. El papel de prueba
    /// lo arma solo el anfitrión (sus trazos viajan por <see cref="NetCanvasSync"/>) y LANZAR (<see cref="LabSealBench.Launch"/>, que pasa por
    /// SpellCaster.Cast y <see cref="NetCast"/>) y «Limpiar efectos» desde un cliente se le piden al anfitrión (<see cref="Request"/>).
    /// Mensajes con nombre, sin NetworkObject (como NetCanvasSync).
    /// </summary>
    public sealed class NetLab
    {
        private const string MState = "lab.st", MOp = "lab.op";
        private const float SendInterval = 0.1f, OpCooldown = 0.5f;
        private const int MaxStateBytes = 4096;

        /// <summary>Pedidos de un cliente al anfitrión.</summary>
        public const byte OpLaunch = 1, OpClearEffects = 2;

        /// <summary>Instancia de la sesión actual (null sin red).</summary>
        public static NetLab Current { get; private set; }

        private readonly NetworkManager nm;
        private readonly bool isServer;
        private readonly MemoryStream stream = new MemoryStream(512);
        private readonly BinaryWriter writer;
        private readonly List<ulong> targets = new List<ulong>(8);
        private readonly Dictionary<ulong, float> lastOp = new Dictionary<ulong, float>(4);
        private float[] values;
        private byte[] last;      // último estado mandado o recibido (lo que ya conocen los demás)
        private byte[] readBuffer = new byte[512];
        private float timer;

        public int StatesSent { get; private set; }
        public int StatesReceived { get; private set; }

        public NetLab(NetworkManager manager)
        {
            nm = manager;
            isServer = manager.IsServer;
            writer = new BinaryWriter(stream);
        }

        public void Begin()
        {
            Current = this;
            nm.CustomMessagingManager.RegisterNamedMessageHandler(MState, OnState);
            nm.CustomMessagingManager.RegisterNamedMessageHandler(MOp, OnOp);
        }

        public void End()
        {
            if (Current == this) Current = null;
            if (nm != null && nm.CustomMessagingManager != null)
            {
                nm.CustomMessagingManager.UnregisterNamedMessageHandler(MState);
                nm.CustomMessagingManager.UnregisterNamedMessageHandler(MOp);
            }
        }

        /// <summary>
        /// Cliente: pide al anfitrión una acción del laboratorio (<see cref="OpLaunch"/>, <see cref="OpClearEffects"/>). True si se mandó (en el
        /// anfitrión o sin red, false: la hace quien llama).
        /// </summary>
        public static bool Request(byte op)
        {
            NetLab lab = Current;
            if (lab == null || lab.isServer) return false;
            lab.Tick(SendInterval); // que el anfitrión tenga el último estado antes de lanzar (llegan en orden)
            using (var w = new FastBufferWriter(4, Allocator.Temp))
            {
                w.WriteValueSafe(op);
                lab.nm.CustomMessagingManager.SendNamedMessage(MOp, NetworkManager.ServerClientId, w, NetworkDelivery.ReliableSequenced);
            }
            return true;
        }

        // ---------------------------------------------------------------- bucle

        public void Tick(float dt)
        {
            timer += dt;
            if (timer < SendInterval) return;
            timer = 0f;
            if (!Encode()) return;
            int length = (int)stream.Length;
            if (LabNetMath.Same(stream.GetBuffer(), length, last)) return;
            last = stream.ToArray();
            Send(last, isServer ? ulong.MaxValue : NetworkManager.ServerClientId, ulong.MaxValue);
        }

        /// <summary>Anfitrión: el estado del laboratorio para quien entra tarde.</summary>
        public void SendFull(ulong clientId)
        {
            if (!isServer || !Encode()) return;
            last = stream.ToArray();
            Send(last, clientId, ulong.MaxValue);
        }

        /// <summary>Arma el estado actual en el búfer. False si no hay laboratorio en la escena.</summary>
        private bool Encode()
        {
            LabSealBench bench = LabSealBench.Current;
            LabParameters parameters = LabParameters.Current;
            if (bench == null || parameters == null) return false;
            if (values == null) values = new float[LabCatalog.Count];
            parameters.CopyValues(values);
            LabNetMath.Encode(stream, writer, bench.NetSpec, values);
            return true;
        }

        /// <summary>Manda un estado. <paramref name="to"/>: un cliente, el anfitrión o ulong.MaxValue = todos los clientes menos <paramref name="except"/>.</summary>
        private void Send(byte[] data, ulong to, ulong except)
        {
            if (data.Length > MaxStateBytes) return;
            targets.Clear();
            if (to == ulong.MaxValue)
            {
                foreach (ulong id in nm.ConnectedClientsIds) if (id != NetworkManager.ServerClientId && id != except) targets.Add(id);
            }
            else targets.Add(to);
            if (targets.Count == 0) return;
            using (var w = new FastBufferWriter(data.Length + 8, Allocator.Temp))
            {
                w.WriteValueSafe(data.Length);
                w.WriteBytesSafe(data);
                nm.CustomMessagingManager.SendNamedMessage(MState, targets, w, NetworkDelivery.ReliableFragmentedSequenced);
            }
            StatesSent++;
        }

        // ---------------------------------------------------------------- red -> local

        private void OnState(ulong sender, FastBufferReader r)
        {
            r.ReadValueSafe(out int length);
            if (length <= 0 || length > MaxStateBytes) return;
            if (readBuffer.Length < length) readBuffer = new byte[Mathf.NextPowerOfTwo(length)];
            r.ReadBytesSafe(ref readBuffer, length);
            LabSealBench bench = LabSealBench.Current;
            LabParameters parameters = LabParameters.Current;
            if (bench == null || parameters == null) return;
            if (values == null) values = new float[LabCatalog.Count];
            if (!LabNetMath.TryDecode(readBuffer, length, out LabSealSpec spec, values)) return;
            StatesReceived++;
            last = new byte[length];
            System.Array.Copy(readBuffer, last, length);
            bench.ApplyNetSpec(spec);
            parameters.ApplyNetValues(values);
            // Anfitrión: lo que cambió un cliente lo ven los demás.
            if (isServer) Send(last, ulong.MaxValue, sender);
        }

        private void OnOp(ulong sender, FastBufferReader r)
        {
            if (!isServer) return;
            r.ReadValueSafe(out byte op);
            float now = Time.unscaledTime;
            if (lastOp.TryGetValue(sender, out float at) && now - at < OpCooldown) return;
            lastOp[sender] = now;
            switch (op)
            {
                case OpLaunch:
                    if (LabSealBench.Current != null) LabSealBench.Current.Launch();
                    break;
                case OpClearEffects:
                    LabEffects.Clear();
                    break;
            }
        }
    }
}
