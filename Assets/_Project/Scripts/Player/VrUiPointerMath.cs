using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Reglas puras del puntero de la interfaz en VR (<see cref="VrUiPanel"/>, KI-167): de un punto del cuadro a coordenadas del
    /// panel de UI Toolkit, y el gatillo / pellizco con histeresis (apretar y soltar con umbrales distintos, sin rebotes).
    /// La cubre VrUiPointerMathTests.
    /// </summary>
    public static class VrUiPointerMath
    {
        /// <summary>Gatillo (o pellizco) a partir del cual cuenta como apretado.</summary>
        public const float PressThreshold = 0.6f;

        /// <summary>Por debajo de esto cuenta como suelto (histeresis: un gatillo a medias no rebota).</summary>
        public const float ReleaseThreshold = 0.35f;

        /// <summary>Posicion fuera de cualquier panel: mover el puntero ahi apaga el hover (PointerLeave).</summary>
        public static readonly Vector2 Outside = new Vector2(-10000f, -10000f);

        /// <summary>
        /// Punto local de un Quad de Unity (x, y en [-0,5; 0,5], +y arriba) a coordenadas del panel (origen arriba a la izquierda,
        /// +y abajo) de <paramref name="width"/> × <paramref name="height"/>. False si cae fuera del cuadro.
        /// </summary>
        public static bool TryPanelPoint(Vector3 local, float width, float height, out Vector2 panel)
        {
            if (Mathf.Abs(local.x) > 0.5f || Mathf.Abs(local.y) > 0.5f)
            {
                panel = Outside;
                return false;
            }
            panel = new Vector2((local.x + 0.5f) * width, (0.5f - local.y) * height);
            return true;
        }

        /// <summary>Estado del gatillo con histeresis: aprieta al pasar <see cref="PressThreshold"/>, suelta bajo <see cref="ReleaseThreshold"/>.</summary>
        public static bool Pressed(bool wasPressed, float trigger) =>
            wasPressed ? trigger >= ReleaseThreshold : trigger >= PressThreshold;

        /// <summary>Que mandarle al panel en este cuadro (puede ser mas de una cosa).</summary>
        [System.Flags]
        public enum PointerAction
        {
            None = 0,
            /// <summary>Soltar el boton en la posicion vieja antes de pasar el puntero a la otra mano.</summary>
            UpBeforeSwitch = 1,
            /// <summary>Apretar (PointerDown) donde apunta la mano activa.</summary>
            Down = 2,
            /// <summary>Soltar (PointerUp): completa el clic si sigue sobre el mismo boton.</summary>
            Up = 4,
        }

        /// <summary>Estado del puntero de la interfaz: que mano manda, si esta apretado y el gatillo de cada mano.</summary>
        public struct PointerState
        {
            /// <summary>Manda la mano izquierda (por defecto, la derecha).</summary>
            public bool Left;
            /// <summary>Hay un PointerDown sin su PointerUp.</summary>
            public bool Down;
            public bool PressL, PressR;
        }

        /// <summary>
        /// Un cuadro del puntero con el menu abierto, para cualquiera de los dos mandos (o pellizco de las manos): apretar el gatillo
        /// apuntando al panel aprieta con esa mano (y pasa a ser la activa); soltarlo suelta. Si la mano activa deja de apuntar al
        /// panel y la otra lo apunta, manda la otra. Un gatillo que ya venia apretado no aprieta: hace falta el flanco.
        /// </summary>
        public static PointerAction Step(ref PointerState s, bool inL, bool inR, float triggerL, float triggerR)
        {
            bool pressL = Pressed(s.PressL, triggerL), pressR = Pressed(s.PressR, triggerR);
            bool edgeL = pressL && !s.PressL, edgeR = pressR && !s.PressR;
            s.PressL = pressL;
            s.PressR = pressR;

            PointerAction action = PointerAction.None;
            bool nextLeft = s.Left;
            if (edgeR && inR) nextLeft = false;
            else if (edgeL && inL) nextLeft = true;
            else if (!s.Down && !(s.Left ? inL : inR) && (s.Left ? inR : inL)) nextLeft = !s.Left;
            if (nextLeft != s.Left)
            {
                if (s.Down) action |= PointerAction.UpBeforeSwitch;
                s.Down = false;
                s.Left = nextLeft;
            }

            bool inside = s.Left ? inL : inR;
            bool press = s.Left ? pressL : pressR;
            bool edge = s.Left ? edgeL : edgeR;
            if (edge && inside && !s.Down) { s.Down = true; action |= PointerAction.Down; }
            else if (s.Down && !press) { s.Down = false; action |= PointerAction.Up; }
            return action;
        }

        /// <summary>Con el menu cerrado el gatillo es del juego: solo se sigue su estado para que al abrir el menu no cuente como clic.</summary>
        public static void Track(ref PointerState s, float triggerL, float triggerR)
        {
            s.PressL = Pressed(s.PressL, triggerL);
            s.PressR = Pressed(s.PressR, triggerR);
        }

        /// <summary>
        /// Distancia del rayo al plano del cuadro (normal <paramref name="normal"/> por <paramref name="planePoint"/>); negativo si
        /// es paralelo o el plano queda detras.
        /// </summary>
        public static float RayPlane(Vector3 origin, Vector3 direction, Vector3 planePoint, Vector3 normal)
        {
            float denom = Vector3.Dot(normal, direction);
            if (Mathf.Abs(denom) < 1e-4f) return -1f;
            return Vector3.Dot(planePoint - origin, normal) / denom;
        }
    }
}
