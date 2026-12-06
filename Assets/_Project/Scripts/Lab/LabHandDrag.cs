using UnityEngine;

namespace SpellSimulator.Lab
{
    /// <summary>
    /// Matematica pura del arrastre con la mano en VR (perillas y selectores): el desplazamiento de la mano se proyecta en el
    /// plano de la vista y derecha + arriba suman, izquierda + abajo restan (igual que el arrastre del mouse en PC).
    /// </summary>
    public static class LabHandDrag
    {
        /// <summary>Recorrido de mano (m) que recorre todo el rango de una perilla o selector en VR.</summary>
        public const float FullRangeMeters = 0.28f;

        /// <summary>Desplazamiento firmado (m): componente sobre la derecha de la vista mas componente sobre la arriba de la vista.</summary>
        public static float ViewPlaneDelta(Vector3 handDelta, Vector3 viewRight, Vector3 viewUp) =>
            Vector3.Dot(handDelta, viewRight) + Vector3.Dot(handDelta, viewUp);

        /// <summary>Valor tras arrastrar la mano desde su posicion inicial, recortado a [min, max].</summary>
        public static float Value(float startValue, Vector3 handDelta, Vector3 viewRight, Vector3 viewUp, float min, float max,
            float fullRangeMeters = FullRangeMeters) =>
            LabControlMath.DeltaToValue(startValue, ViewPlaneDelta(handDelta, viewRight, viewUp), min, max, fullRangeMeters);
    }
}
