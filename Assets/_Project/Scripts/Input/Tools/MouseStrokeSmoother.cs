using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Core;

namespace SpellSimulator.Input.Tools
{
    /// <summary>Cuanto se suaviza el trazo del mouse. Las unidades son UV del lienzo (0-1) y segundos.</summary>
    public struct MouseSmoothing
    {
        /// <summary>Corte minimo del filtro One Euro (Hz): mas bajo = menos temblor al ir despacio, mas retraso.</summary>
        public float MinCutoff;
        /// <summary>Cuanto sube el corte con la velocidad (One Euro): mas alto = menos retraso al ir rapido.</summary>
        public float Beta;
        /// <summary>Distancia entre puntos de control de la curva: mas grande = mas redondo, menos detalle.</summary>
        public float ControlSpacing;
        public string Name;

        public MouseSmoothing(string name, float minCutoff, float beta, float controlSpacing)
        {
            Name = name; MinCutoff = minCutoff; Beta = beta; ControlSpacing = controlSpacing;
        }

        /// <summary>Corte del filtro de la derivada (One Euro, valor del paper).</summary>
        public const float DerivativeCutoff = 1f;

        public static readonly MouseSmoothing Soft = new MouseSmoothing("suave", 4f, 6f, 0.008f);
        public static readonly MouseSmoothing Medium = new MouseSmoothing("medio", 2f, 4f, 0.012f);
        public static readonly MouseSmoothing Strong = new MouseSmoothing("fuerte", 1f, 2f, 0.018f);

        /// <summary>Nivel que usa el juego en PC. Lo elige Tamara mirando las capturas (HarnessStrokeSmoothing).</summary>
        public static MouseSmoothing Default = Medium;
    }

    /// <summary>
    /// Suaviza el trazo del mouse en PC: filtro One Euro sobre el cursor (Casiez, Roussel y Vogel, CHI 2012) y una curva
    /// Catmull-Rom entre puntos de control, remuestreada cada <see cref="PenTool.MinPointSpacing"/>. Los puntos que devuelve
    /// son los que se dibujan Y los que se guardan en el trazo, asi el reconocimiento lee lo mismo que se ve.
    /// Sin allocations por muestra: el que llama pasa una lista reutilizable.
    /// </summary>
    public sealed class MouseStrokeSmoother
    {
        private MouseSmoothing settings;
        private Vector2 filtered, derivative;
        private bool started;
        // Ultimos cuatro puntos de control (c0 el mas viejo). count = cuantos hay validos (hasta 4).
        private Vector2 c0, c1, c2, c3;
        private int count;
        private Vector2 lastRaw;

        public MouseStrokeSmoother(MouseSmoothing settings) { this.settings = settings; }

        public MouseSmoothing Settings { get => settings; set => settings = value; }

        /// <summary>Empieza un trazo en <paramref name="uv"/>. Ese punto lo agrega el que llama (es el primero del trazo).</summary>
        public void Begin(Vector2 uv)
        {
            filtered = uv;
            derivative = Vector2.zero;
            started = true;
            c0 = c1 = c2 = c3 = uv;
            count = 1;
            lastRaw = uv;
        }

        /// <summary>Agrega una muestra del cursor; suma a <paramref name="output"/> los puntos nuevos de la curva.</summary>
        public void Add(Vector2 uv, float deltaTime, List<Vector2> output)
        {
            if (!started) { Begin(uv); return; }
            lastRaw = uv;
            Filter(uv, deltaTime);
            Vector2 last = count >= 4 ? c3 : count == 3 ? c2 : count == 2 ? c1 : c0;
            if ((filtered - last).sqrMagnitude < settings.ControlSpacing * settings.ControlSpacing) return;
            PushControl(filtered, output);
        }

        /// <summary>Cierra el trazo: lleva la curva hasta donde se solto el cursor.</summary>
        public void End(List<Vector2> output)
        {
            if (!started) return;
            Vector2 last = count >= 4 ? c3 : count == 3 ? c2 : count == 2 ? c1 : c0;
            // El final real del gesto (sin el retraso del filtro): importa para cerrar el anillo donde empezo.
            if ((lastRaw - last).sqrMagnitude > 1e-10f) PushControl(lastRaw, output);
            // Los dos ultimos tramos quedan pendientes: se cierran repitiendo el ultimo punto.
            if (count >= 2)
            {
                Vector2 tail = count >= 4 ? c3 : count == 3 ? c2 : c1;
                PushControl(tail, output, force: true);
                if (count >= 4) PushControl(tail, output, force: true);
            }
            started = false;
        }

        private void Filter(Vector2 x, float dt)
        {
            dt = Mathf.Max(dt, 1e-4f);
            Vector2 dx = (x - filtered) / dt;
            derivative = Vector2.Lerp(derivative, dx, Alpha(MouseSmoothing.DerivativeCutoff, dt));
            float cutoff = settings.MinCutoff + settings.Beta * derivative.magnitude;
            filtered = Vector2.Lerp(filtered, x, Alpha(cutoff, dt));
        }

        private static float Alpha(float cutoff, float dt)
        {
            float tau = 1f / (2f * Mathf.PI * cutoff);
            return 1f / (1f + tau / dt);
        }

        private void PushControl(Vector2 p, List<Vector2> output, bool force = false)
        {
            if (count < 4)
            {
                if (count == 1) c1 = p;
                else if (count == 2) c2 = p;
                else c3 = p;
                count++;
                // Primer tramo (c0 -> c1) cuando ya se conoce c2: se usa c0 repetido como punto anterior.
                if (count == 3) Emit(c0, c0, c1, c2, output);
                else if (count == 4) Emit(c0, c1, c2, c3, output);
                return;
            }
            c0 = c1; c1 = c2; c2 = c3; c3 = p;
            if (!force || (c2 - c1).sqrMagnitude > 1e-12f) Emit(c0, c1, c2, c3, output);
        }

        /// <summary>Tramo Catmull-Rom uniforme de p1 a p2, sin incluir p1 (ya emitido) e incluyendo p2.</summary>
        private static void Emit(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, List<Vector2> output)
        {
            float length = (p2 - p1).magnitude;
            if (length <= 1e-6f) return;
            int steps = Mathf.Max(1, Mathf.CeilToInt(length / PenTool.MinPointSpacing));
            for (int i = 1; i <= steps; i++)
                output.Add(CatmullRom(p0, p1, p2, p3, (float)i / steps));
        }

        public static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3);
        }

        // ---------------------------------------------------------------- fuera de juego (banco, tests, capturas)

        /// <summary>Pasa un trazo crudo (una muestra por frame de <paramref name="deltaTime"/> s) por el suavizador.</summary>
        public static List<Vector2> Apply(IReadOnlyList<Vector2> raw, float deltaTime, MouseSmoothing settings)
        {
            var result = new List<Vector2>(raw.Count * 2);
            if (raw.Count == 0) return result;
            var smoother = new MouseStrokeSmoother(settings);
            smoother.Begin(raw[0]);
            result.Add(raw[0]);
            for (int i = 1; i < raw.Count; i++) smoother.Add(raw[i], deltaTime, result);
            smoother.End(result);
            return result;
        }

        /// <summary>Copia de la sesion con cada trazo suavizado (para medir con el banco de sellos).</summary>
        public static DrawingSession ApplySession(DrawingSession session, float deltaTime, MouseSmoothing settings)
        {
            var copy = new DrawingSession();
            foreach (var stroke in session.Strokes)
                copy.Strokes.Add(new Stroke(Apply(stroke.Points, deltaTime, settings)) { Width = stroke.Width, Ink = stroke.Ink, OwnerId = stroke.OwnerId, StrokeId = stroke.StrokeId });
            return copy;
        }
    }
}
