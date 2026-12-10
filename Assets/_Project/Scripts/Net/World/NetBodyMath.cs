using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Net
{
    /// <summary>Resultado de un pedido de agarre al servidor.</summary>
    public enum GrabVerdict { Ok, AlreadyHeld, TooFar, UnknownBody }

    /// <summary>
    /// Lo puro de la replicacion de cuerpos (F2 de MULTIPLAYER_PLAN): codificar la rotacion en 4 shorts, decidir si un cuerpo cambio lo
    /// bastante para reenviarlo, validar un agarre, suavizado del seguidor y la huella de la lista de cuerpos (para detectar que dos
    /// jugadores tienen versiones distintas del mundo). Con tests EditMode.
    /// </summary>
    public static class NetBodyMath
    {
        /// <summary>Alcance maximo (m) entre el jugador y lo que pide agarrar: el movedor alcanza 12 m, mas margen por el retraso.</summary>
        public const float MaxGrabDistance = 20f;

        /// <summary>mpbarrido25d: segundos sin confirmación del anfitrión tras los que el cliente repite el «agarro» (pudo descartarlo el límite de mensajes).</summary>
        public const float GrabResendSeconds = 1f;

        /// <summary>mpbarrido25d: el cliente repite el «agarro» si lo sigue sosteniendo, no le llegó la confirmación y ya pasó <see cref="GrabResendSeconds"/>.</summary>
        public static bool ShouldResendGrab(bool awaitingAck, bool localHeld, float sinceSent) =>
            awaitingAck && localHeld && sinceSent >= GrabResendSeconds;
        /// <summary>Un cuerpo seguidor mas lejos que esto de su objetivo salta de golpe en vez de deslizarse.</summary>
        public const float SnapDistance = 3f;
        public const float PositionEpsilon = 0.003f;
        public const float AngleEpsilon = 0.25f;

        private const float QuatScale = 32767f;

        /// <summary>Rotacion en 4 shorts (componentes normalizadas por 32767; q y -q son la misma rotacion, se fija w >= 0).</summary>
        public static void PackRotation(Quaternion q, out short x, out short y, out short z, out short w)
        {
            float mag = Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            if (mag < 1e-6f) { x = y = z = 0; w = (short)QuatScale; return; }
            float sign = q.w < 0f ? -1f : 1f;
            float k = sign / mag * QuatScale;
            x = (short)Mathf.Clamp(Mathf.Round(q.x * k), -32767f, 32767f);
            y = (short)Mathf.Clamp(Mathf.Round(q.y * k), -32767f, 32767f);
            z = (short)Mathf.Clamp(Mathf.Round(q.z * k), -32767f, 32767f);
            w = (short)Mathf.Clamp(Mathf.Round(q.w * k), -32767f, 32767f);
        }

        public static Quaternion UnpackRotation(short x, short y, short z, short w)
        {
            var q = new Quaternion(x / QuatScale, y / QuatScale, z / QuatScale, w / QuatScale);
            float mag = Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            if (mag < 1e-6f) return Quaternion.identity;
            float inv = 1f / mag;
            return new Quaternion(q.x * inv, q.y * inv, q.z * inv, q.w * inv);
        }

        /// <summary>True si la pose cambio lo bastante respecto de la ultima enviada.</summary>
        public static bool NeedsSend(Vector3 lastPos, Quaternion lastRot, Vector3 pos, Quaternion rot)
        {
            if ((pos - lastPos).sqrMagnitude > PositionEpsilon * PositionEpsilon) return true;
            return Quaternion.Angle(lastRot, rot) > AngleEpsilon;
        }

        /// <summary>Más cerca que esto (m) del objetivo, un seguidor ya llegó (bastante menos que <see cref="PositionEpsilon"/>, lo mínimo que se manda).</summary>
        public const float SettleDistance = 0.0005f;

        /// <summary>Ídem en grados (bastante menos que <see cref="AngleEpsilon"/>).</summary>
        public const float SettleAngle = 0.05f;

        /// <summary>¿Un seguidor llegó a su pose objetivo? Entonces se deja quieto hasta la próxima pose (NetBody.Step).</summary>
        public static bool Arrived(Vector3 pos, Quaternion rot, Vector3 targetPos, Quaternion targetRot) =>
            (targetPos - pos).sqrMagnitude <= SettleDistance * SettleDistance && Quaternion.Angle(rot, targetRot) <= SettleAngle;

        /// <summary>Valida un pedido de agarre: existe, nadie mas lo tiene (heldBy distinto de requester) y esta al alcance.</summary>
        public static GrabVerdict ValidateGrab(bool bodyExists, int heldBy, int noOwner, int requester, float distance)
        {
            if (!bodyExists) return GrabVerdict.UnknownBody;
            if (heldBy != noOwner && heldBy != requester) return GrabVerdict.AlreadyHeld;
            if (distance > MaxGrabDistance) return GrabVerdict.TooFar;
            return GrabVerdict.Ok;
        }

        /// <summary>Factor de suavizado exponencial para un paso de dt segundos (0 = no se mueve, 1 = llega).</summary>
        public static float FollowAlpha(float rate, float dt) => 1f - Mathf.Exp(-Mathf.Max(0f, rate) * Mathf.Max(0f, dt));

        /// <summary>Cuantos mensajes de perPacket hacen falta para count elementos.</summary>
        public static int ChunkCount(int count, int perPacket) => perPacket <= 0 ? 0 : (count + perPacket - 1) / perPacket;

        // ---------------------------------------------------------------- optim27b (R1): tope de cuerpos por sw.snap

        /// <summary>Como mucho esta cantidad de cuerpos por envío del mundo (un paquete). El resto entra en el envío siguiente.</summary>
        public const int MaxBodiesPerSnap = 40;

        /// <summary>Sin ningún jugador vivo, todo cuenta como a esta distancia (m).</summary>
        public const float NoPlayerDistance = 1000f;

        /// <summary>Cada envío en que un cuerpo se quedó afuera cuenta como esta cantidad de metros más cerca: lo lejano espera, pero llega.</summary>
        public const float WaitMetersPerSnap = 20f;

        /// <summary>
        /// Urgencia de un cuerpo que hay que mandar: menos es antes. Es una distancia (m) al jugador más cercano, menos lo que ya esperó.
        /// Lo que aparece, se apaga o se prende (<paramref name="mustSend"/>) y lo que alguien tiene en la mano van primero (0 o menos).
        /// <paramref name="sqrDistToPlayer"/> negativo = no hay jugadores.
        /// </summary>
        public static float SnapUrgency(bool mustSend, bool held, float sqrDistToPlayer, int snapsWaiting)
        {
            float wait = Mathf.Max(0, snapsWaiting) * WaitMetersPerSnap;
            if (mustSend) return -2f * NoPlayerDistance - wait;
            if (held) return -NoPlayerDistance - wait;
            float d = sqrDistToPlayer < 0f ? NoPlayerDistance : Mathf.Sqrt(sqrDistToPlayer);
            return d - wait;
        }

        /// <summary>
        /// Marca en <paramref name="picked"/> los <paramref name="limit"/> índices de menor urgencia entre los primeros
        /// <paramref name="count"/>. A igual urgencia, el de índice menor. Devuelve cuántos marcó. Sin allocations
        /// (O(count · limit), con count de unos cientos a 15 Hz).
        /// </summary>
        public static int PickMostUrgent(float[] urgency, int count, int limit, bool[] picked)
        {
            if (urgency == null || picked == null) return 0;
            count = Mathf.Min(count, Mathf.Min(urgency.Length, picked.Length));
            for (int i = 0; i < count; i++) picked[i] = false;
            int n = Mathf.Min(Mathf.Max(0, limit), count);
            for (int k = 0; k < n; k++)
            {
                int best = -1;
                for (int i = 0; i < count; i++)
                    if (!picked[i] && (best < 0 || urgency[i] < urgency[best])) best = i;
                picked[best] = true;
            }
            return n;
        }

        /// <summary>Huella FNV-1a de la lista de claves (ordenadas): igual en dos maquinas si tienen el mismo mundo.</summary>
        public static uint Fingerprint(IReadOnlyList<string> sortedKeys)
        {
            uint h = 2166136261u;
            for (int i = 0; i < sortedKeys.Count; i++)
            {
                string key = sortedKeys[i];
                for (int c = 0; c < key.Length; c++) { h ^= key[c]; h *= 16777619u; }
                h ^= 0x1F; h *= 16777619u; // separador entre claves
            }
            return h;
        }

        /// <summary>
        /// Clave estable de un transform entre maquinas con la misma escena: nombre#indice de hermano desde la raiz. Los objetos de la RAIZ
        /// de la escena no usan el indice (en un ejecutable todos devuelven 0, en el editor tienen su orden): se distinguen por el nombre y la
        /// posicion de arranque en centimetros.
        /// </summary>
        public static string PathKey(Transform t)
        {
            if (t == null) return "";
            var parts = new List<string>(8);
            for (Transform cur = t; cur != null; cur = cur.parent)
            {
                if (cur.parent == null)
                {
                    Vector3 p = cur.position;
                    parts.Add(cur.name + "@" + p.x.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + ","
                              + p.y.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + ","
                              + p.z.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
                }
                else parts.Add(cur.name + "#" + cur.GetSiblingIndex());
            }
            parts.Reverse();
            return string.Join("/", parts);
        }

        /// <summary>Orden de las claves (ordinal: igual en todas las maquinas).</summary>
        public static int CompareKeys(string a, string b) => string.CompareOrdinal(a, b);
    }
}
