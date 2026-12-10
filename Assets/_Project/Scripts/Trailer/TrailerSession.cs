using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SpellSimulator.Trailer
{
    /// <summary>
    /// Registro de un acto de la partida grabada para el trailer (Docs/TRAILER_GUION.md): la pose del jugador a <see cref="TrailerSessionMath.Rate"/>
    /// por segundo, la tinta que puso en cada lienzo, los hechizos que lanzó y las marcas (F9). Lo escribe <see cref="TrailerSessionRecorder"/>
    /// y lo repiten los actores fantasma (<see cref="TrailerActor"/> con <c>replay</c>) desde cualquier cámara y en cualquier lugar.
    /// </summary>
    [Serializable]
    public sealed class TrailerSession
    {
        public int version = 1;
        /// <summary>Aspecto del jugador al empezar (las 6 opciones del vestidor).</summary>
        public int[] look = new int[0];
        /// <summary>Duración del acto (s).</summary>
        public float seconds;
        /// <summary>Nombre (ruta en la jerarquía) de cada lienzo que recibió tinta; los índices de <see cref="SessionInk.canvas"/> apuntan acá.</summary>
        public List<string> canvases = new List<string>();
        public List<SessionFrame> frames = new List<SessionFrame>();
        public List<SessionInk> ink = new List<SessionInk>();
        public List<SessionEvent> events = new List<SessionEvent>();

        /// <summary>True si el HUD estaba visible en <paramref name="t"/> (según los eventos <c>hud</c>; sin ninguno, visible).</summary>
        public bool HudVisibleAt(float t)
        {
            bool visible = true;
            foreach (SessionEvent e in events)
            {
                if (e.t > t) break;
                if (e.type == "hud") visible = e.valid;
            }
            return visible;
        }

        public static TrailerSession Load(string path)
        {
            if (!File.Exists(path)) return null;
            try { return JsonUtility.FromJson<TrailerSession>(File.ReadAllText(path)); }
            catch (Exception e) { Debug.LogWarning($"[Trailer] no se pudo leer la partida {path}: {e.Message}"); return null; }
        }

        public void Save(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonUtility.ToJson(this));
        }
    }

    /// <summary>Un cuadro de la pose: raíz, rumbo, cabeza (relativa al rumbo) y el lienzo que usa (relativo al rumbo, -1 = ninguno).</summary>
    [Serializable]
    public struct SessionFrame
    {
        public float t;
        public Vector3 root;
        public float yaw;
        /// <summary>Mirada relativa al rumbo del cuerpo (pitch, yaw en grados).</summary>
        public float pitch, lookYaw;
        public int canvas;
        /// <summary>Centro del lienzo y sus ejes de la UV (X y Y), en el marco del rumbo del cuerpo.</summary>
        public Vector3 canvasCenter, canvasAxisX, canvasAxisY;
    }

    /// <summary>Puntos nuevos de un trazo (desde <see cref="from"/>): si <see cref="from"/> es 0, empieza el trazo.</summary>
    [Serializable]
    public struct SessionInk
    {
        public float t;
        public int canvas;
        public int stroke;
        public int from;
        public float width;
        public Vector2[] points;
    }

    /// <summary>
    /// <c>cast</c> (lanzó el lienzo), <c>trim</c> (el lienzo quedó con <see cref="keep"/> trazos: borrar o deshacer), <c>mark</c> (F9) o
    /// <c>hud</c> (F11; <see cref="valid"/> = el HUD quedó visible; el primero, al empezar el acto, es escondido).
    /// </summary>
    [Serializable]
    public struct SessionEvent
    {
        public float t;
        public string type;
        public int canvas;
        public int keep;
        public bool valid;
        public string element;
    }

    /// <summary>Cuentas puras del registro y de su repetición (las prueba EditMode).</summary>
    public static class TrailerSessionMath
    {
        /// <summary>Cuadros de pose por segundo.</summary>
        public const float Rate = 30f;
        /// <summary>El lienzo sigue siendo «el que usa» hasta tantos segundos después de su última tinta o lanzamiento.</summary>
        public const float ActiveCanvasHold = 2.5f;
        /// <summary>La tinta solo cuenta si el lienzo está a menos de esto de la cabeza (los lienzos que se dibujan solos quedan afuera).</summary>
        public const float InkReach = 3.5f;

        /// <summary>Índice del último cuadro con t ≤ <paramref name="t"/> (búsqueda binaria; -1 si t es anterior al primero).</summary>
        public static int FrameAt(List<SessionFrame> frames, float t)
        {
            int lo = 0, hi = frames.Count - 1, best = -1;
            while (lo <= hi)
            {
                int mid = (lo + hi) >> 1;
                if (frames[mid].t <= t) { best = mid; lo = mid + 1; }
                else hi = mid - 1;
            }
            return best;
        }

        /// <summary>Pose interpolada en <paramref name="t"/> (posición, rumbo y mirada; el lienzo es el del cuadro anterior).</summary>
        public static SessionFrame Sample(List<SessionFrame> frames, float t)
        {
            if (frames == null || frames.Count == 0) return default;
            int i = FrameAt(frames, t);
            if (i < 0) return frames[0];
            if (i >= frames.Count - 1) return frames[frames.Count - 1];
            SessionFrame a = frames[i], b = frames[i + 1];
            float u = b.t > a.t ? Mathf.Clamp01((t - a.t) / (b.t - a.t)) : 0f;
            SessionFrame f = a;
            f.t = t;
            f.root = Vector3.Lerp(a.root, b.root, u);
            f.yaw = Mathf.LerpAngle(a.yaw, b.yaw, u);
            f.pitch = Mathf.LerpAngle(a.pitch, b.pitch, u);
            f.lookYaw = Mathf.LerpAngle(a.lookYaw, b.lookYaw, u);
            if (a.canvas == b.canvas && a.canvas >= 0)
            {
                f.canvasCenter = Vector3.Lerp(a.canvasCenter, b.canvasCenter, u);
                f.canvasAxisX = Vector3.Slerp(a.canvasAxisX, b.canvasAxisX, u);
                f.canvasAxisY = Vector3.Slerp(a.canvasAxisY, b.canvasAxisY, u);
            }
            return f;
        }

        /// <summary>
        /// Lleva una posición grabada al lugar del fantasma: gira <paramref name="turnDeg"/> alrededor del punto de partida
        /// <paramref name="origin"/> y lo deja en <paramref name="place"/>.
        /// </summary>
        public static Vector3 Relocate(Vector3 recorded, Vector3 origin, Vector3 place, float turnDeg) =>
            place + Quaternion.Euler(0f, turnDeg, 0f) * (recorded - origin);

        /// <summary>
        /// Aspecto de un fantasma: el del jugador con otras paletas (pelo, túnica, capa y color de pelo corridos según
        /// <paramref name="variant"/>; la cara y la piel también, para que no parezcan mellizos). <paramref name="counts"/> = opciones de cada ranura.
        /// </summary>
        public static int[] LookVariant(int[] look, int variant, int[] counts)
        {
            var result = new int[6];
            for (int i = 0; i < 6; i++)
            {
                int baseValue = look != null && i < look.Length ? look[i] : 0;
                int count = counts != null && i < counts.Length ? Mathf.Max(1, counts[i]) : 1;
                // paso 1 en cada ranura: mientras la variante sea menor que la cantidad de opciones, nunca vuelve a la ropa de Tamara
                result[i] = ((baseValue + variant) % count + count) % count;
            }
            return result;
        }
    }
}
