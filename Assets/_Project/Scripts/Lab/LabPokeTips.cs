using SpellSimulator.Player;
using UnityEngine;

namespace SpellSimulator.Lab
{
    /// <summary>
    /// Yemas que aprietan los botones por toque del laboratorio v7 (<see cref="LabPokeButton"/>). Con hand tracking es la punta del
    /// índice real; con mandos, una punta virtual <see cref="ControllerReach"/> m delante del mando, sobre su rayo. En PC no hay
    /// yemas (se usa el clic). Se calcula una sola vez por frame y la comparten todos los botones; sin allocations.
    /// </summary>
    public static class LabPokeTips
    {
        /// <summary>Distancia (m) de la punta virtual delante del mando, sobre su rayo de apuntado.</summary>
        public const float ControllerReach = 0.06f;
        private const float SearchSeconds = 2f;

        private static readonly Vector3[] tips = new Vector3[2];
        private static readonly bool[] right = new bool[2];
        private static int count, frame = -1;
        private static PlayerInteractor interactor;
        private static float nextSearch;

        /// <summary>Cantidad de yemas este frame (0 en PC o sin jugador).</summary>
        public static int Count { get { Refresh(); return count; } }

        /// <summary>Posición en el mundo de la yema i (0..Count-1).</summary>
        public static Vector3 Tip(int i) { Refresh(); return tips[i]; }

        /// <summary>True si la yema i es de la mano derecha (para el pulso háptico).</summary>
        public static bool IsRight(int i) { Refresh(); return right[i]; }

        private static void Refresh()
        {
            if (frame == Time.frameCount) return;
            frame = Time.frameCount;
            count = 0;
            if (!PlatformDetector.IsVR) return;
            if (interactor == null)
            {
                if (Time.unscaledTime < nextSearch) return;
                nextSearch = Time.unscaledTime + SearchSeconds;
                interactor = Object.FindFirstObjectByType<PlayerInteractor>();
                if (interactor == null) return;
            }
            Add(false);
            Add(true);
        }

        private static void Add(bool isRight)
        {
            Vector3 tip;
            if (PlatformDetector.HandsActive)
            {
                tip = interactor.VrIndexTip(isRight);
                if (tip == Vector3.zero) return; // mano sin rastrear
            }
            else
            {
                Ray ray = interactor.VrPointerRay(isRight);
                tip = ray.origin + ray.direction * ControllerReach;
            }
            tips[count] = tip;
            right[count] = isRight;
            count++;
        }
    }
}
