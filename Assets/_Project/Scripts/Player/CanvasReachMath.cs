namespace SpellSimulator.Player
{
    /// <summary>
    /// lienzos20: una hoja o libreta agarrada va en la mano (KI-176, para dibujar en el aire), pero se puede alejar para dejarla en un
    /// lugar concreto. PC: rueda hacia adelante o clic derecho (rotar) la pasan al movedor a distancia; VR: el stick derecho hacia
    /// adelante. Acercarla del todo (rueda atras o stick atras con la distancia en el minimo) la devuelve a la mano. Logica pura.
    /// </summary>
    public static class CanvasReachMath
    {
        /// <summary>[VR] Stick derecho vertical: mas que esto hacia adelante saca la hoja de la mano; hacia atras, la devuelve.</summary>
        public const float StickOut = 0.5f, StickIn = -0.5f;
        /// <summary>[PC] Distancia (m) a la que queda delante de la camara al sacarla de la mano (la misma del agarre a distancia de antes).</summary>
        public const float PcOutDistance = 0.9f;

        /// <summary>
        /// True si este cuadro la hoja en la mano tiene que pasar a distancia. <paramref name="wheelFree"/>: la rueda no es de una
        /// perilla, no se corre (Shift + rueda) y no hay vista completa.
        /// </summary>
        public static bool GoOut(bool vr, float stickY, float scroll, bool wheelFree, bool rotateHeld) =>
            vr ? stickY > StickOut : (scroll > 0f && wheelFree) || rotateHeld;

        /// <summary>True si la hoja a distancia vuelve a la mano: se sigue acercando y ya esta en la distancia minima.</summary>
        public static bool GoBack(bool vr, float stickY, float scroll, bool wheelFree, float distance, float minDistance) =>
            distance <= minDistance + 0.001f && (vr ? stickY < StickIn : scroll < 0f && wheelFree);
    }
}
