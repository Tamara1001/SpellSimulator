using UnityEngine;

namespace SpellSimulator.Lab
{
    /// <summary>
    /// Matematica pura del manejo con la mano en VR de perillas y selectores. Desde KI-175 (2026-12-07) se giran con la MUÑECA,
    /// como una perilla de verdad: el giro del mando alrededor del rayo (que apunta a la perilla, o sea su eje) mueve el valor y la
    /// pieza gira hacia el mismo lado que la mano. Antes se arrastraba la mano en el plano de la vista (0,28 m todo el rango) y en
    /// el visor hacia falta mover la mano ~2 m: girar la muñeca, que es lo natural, no movia nada.
    /// </summary>
    public static class LabHandDrag
    {
        /// <summary>Giro de muñeca (grados) que recorre todo el rango: ±75° desde el centro, comodo sin soltar el mando.</summary>
        public const float FullRangeDegrees = 150f;

        /// <summary>Recorrido de mano (m) que recorre todo el rango (arrastre viejo; queda para el deslizador y como referencia).</summary>
        public const float FullRangeMeters = 0.28f;

        /// <summary>
        /// Valor tras girar la muñeca <paramref name="rollDeltaDeg"/> grados desde que se agarro (positivo = antihorario visto
        /// desde atras del mando, como lo mide <c>PlayerInteractor</c>). La pieza gira con la mano: con <paramref name="visualSign"/>
        /// = −1 (eje hacia quien la agarra, ver <see cref="VisualSign"/>) girar en sentido horario sube; con +1, antihorario sube.
        /// </summary>
        public static float TwistValue(float startValue, float rollDeltaDeg, float visualSign, float min, float max,
            float fullRangeDegrees = FullRangeDegrees) =>
            LabControlMath.DeltaToValue(startValue, rollDeltaDeg * (visualSign >= 0f ? 1f : -1f), min, max, fullRangeDegrees);

        /// <summary>
        /// +1 si el eje Z de la pieza (sobre el que gira, Euler Z local que sube con el valor) apunta hacia donde mira el rayo, −1 si
        /// apunta hacia quien la gira. En Unity un angulo positivo se ve ANTIHORARIO mirando a lo largo del eje (igual que el roll de
        /// la muñeca medido con SignedAngle sobre el rayo), asi que con +1 subir el valor gira la pieza antihorario para quien la agarra.
        /// Lo comprobo el smoke (CheckKnobWristTwist) el 2026-12-07.
        /// </summary>
        public static float VisualSign(Vector3 knobAxisWorld, Vector3 rayDirection) =>
            Vector3.Dot(knobAxisWorld, rayDirection) >= 0f ? 1f : -1f;

        /// <summary>Desplazamiento firmado (m): componente sobre la derecha de la vista mas componente sobre la arriba de la vista.</summary>
        public static float ViewPlaneDelta(Vector3 handDelta, Vector3 viewRight, Vector3 viewUp) =>
            Vector3.Dot(handDelta, viewRight) + Vector3.Dot(handDelta, viewUp);

        /// <summary>Valor tras arrastrar la mano desde su posicion inicial, recortado a [min, max] (arrastre viejo, sin uso en perillas).</summary>
        public static float Value(float startValue, Vector3 handDelta, Vector3 viewRight, Vector3 viewUp, float min, float max,
            float fullRangeMeters = FullRangeMeters) =>
            LabControlMath.DeltaToValue(startValue, ViewPlaneDelta(handDelta, viewRight, viewUp), min, max, fullRangeMeters);
    }
}
