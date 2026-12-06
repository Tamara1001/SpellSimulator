using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Cuentas puras de la barra de la muñeca de VR (<see cref="VrWristHotbar"/>): cuándo la muñeca está girada hacia la cara, qué celda
    /// hay bajo un punto del panel y si la otra mano la está tocando. Las medidas del panel están en pixeles de su textura (las mismas
    /// que usa la interfaz para ubicar las celdas), así la detección coincide con el dibujo. Sin escena: se testea en EditMode.
    /// </summary>
    public static class VrWristMath
    {
        /// <summary>Muñeca girada hacia la cara (coseno entre el dorso y la dirección a los ojos): para mostrar / para seguir mostrando.</summary>
        public const float ShowFace = 0.55f, HideFace = 0.3f;
        /// <summary>Muñeca dentro de la mirada (coseno): para mostrar / para seguir mostrando.</summary>
        public const float ShowGaze = 0.75f, HideGaze = 0.55f;
        /// <summary>Más lejos que esto de los ojos (m) no se muestra.</summary>
        public const float MaxDistance = 0.75f;

        /// <summary>Textura del panel (px) y ancho en el mundo (m).</summary>
        public const int PanelWidth = 640, PanelHeight = 340;
        public const float PanelMeters = 0.24f;
        /// <summary>Celdas: primera a la izquierda, separación, ancho y alto tocables (px). Coinciden con la clase «slot» de la HUD.</summary>
        public const float CellsLeft = 20f, CellsTop = 22f, CellPitch = 82f, CellWidth = 76f, CellHeight = 92f;
        /// <summary>Celdas como máximo: 3 de la barra + 3 tintas + el grimorio.</summary>
        public const int MaxCells = 7;
        /// <summary>Espesor (m) de la «capa» del panel donde un dedo cuenta como toque (de cada lado).</summary>
        public const float TouchDepth = 0.045f;

        /// <summary>
        /// Gesto de mirar el reloj con la muñeca izquierda: dorso girado hacia la cara, muñeca en la mirada y cerca, y sin menú abierto.
        /// Con histéresis (<paramref name="shown"/>) para que no parpadee en el borde.
        /// </summary>
        public static bool Wants(bool shown, float faceDot, float gazeDot, float distance, bool busy)
        {
            if (busy || distance > MaxDistance) return false;
            return faceDot >= (shown ? HideFace : ShowFace) && gazeDot >= (shown ? HideGaze : ShowGaze);
        }

        /// <summary>Punto local del cuadro (-0,5..0,5, +Y arriba) a pixeles del panel (origen arriba a la izquierda).</summary>
        public static Vector2 LocalToPixel(Vector2 local) =>
            new Vector2((local.x + 0.5f) * PanelWidth, (0.5f - local.y) * PanelHeight);

        /// <summary>X (px) del borde izquierdo de la celda <paramref name="index"/>.</summary>
        public static float CellX(int index) => CellsLeft + CellPitch * index;

        /// <summary>Celda bajo el pixel (0 a count-1) o -1 si cae afuera o entre celdas.</summary>
        public static int CellAt(Vector2 pixel, int count)
        {
            if (count <= 0 || pixel.y < CellsTop || pixel.y > CellsTop + CellHeight) return -1;
            float x = pixel.x - CellsLeft;
            if (x < 0f) return -1;
            int index = Mathf.FloorToInt(x / CellPitch);
            if (index >= Mathf.Min(count, MaxCells)) return -1;
            return x - index * CellPitch <= CellWidth ? index : -1;
        }

        /// <summary>
        /// True si un dedo (punto local del cuadro, en metros en Z: el cuadro tiene escala 1 en Z) toca el panel: dentro del rectángulo
        /// y a menos de <see cref="TouchDepth"/> del plano.
        /// </summary>
        public static bool IsTouching(Vector3 local) =>
            Mathf.Abs(local.x) <= 0.5f && Mathf.Abs(local.y) <= 0.5f && Mathf.Abs(local.z) <= TouchDepth;
    }
}
