using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Vista de frente (agarre-vr5, pedido de Tamara): el lienzo apuntado viene a flotar delante de los ojos, de frente y al
    /// alcance de la pluma. En VR la camara no se mueve (marea): se mueve el lienzo. Logica pura, con test EditMode.
    /// </summary>
    public static class VrCanvasViewMath
    {
        /// <summary>Distancia a los ojos (m): lo que pide encuadrar el lienzo, pero siempre al alcance del brazo.</summary>
        public const float MinDistance = 0.45f, MaxDistance = 0.65f;
        /// <summary>Angulo vertical de la vista que ocupa el lado mayor del lienzo cuando entra en el rango de distancias.</summary>
        public const float ViewDegrees = 60f;
        /// <summary>El centro queda un poco debajo de los ojos (se dibuja con el brazo mas comodo).</summary>
        public const float BelowEyes = 0.08f;
        /// <summary>Si el jugador se aleja mas que esto (horizontal) del lienzo presentado, el lienzo vuelve solo a su lugar.</summary>
        public const float ReturnDistance = 2.5f;

        /// <summary>Distancia a la que se presenta un lienzo de ese tamaño (m).</summary>
        public static float Distance(Vector2 size)
        {
            float side = Mathf.Max(size.x, size.y);
            float fit = side * 0.5f / Mathf.Tan(ViewDegrees * 0.5f * Mathf.Deg2Rad);
            return Mathf.Clamp(fit, MinDistance, MaxDistance);
        }

        /// <summary>Centro del lienzo presentado: adelante de la cabeza en horizontal (mirar abajo no lo tira al piso).</summary>
        public static Vector3 Center(Vector3 eye, Vector3 headForward, float distance)
        {
            Vector3 flat = new Vector3(headForward.x, 0f, headForward.z);
            if (flat.sqrMagnitude < 1e-6f) flat = Vector3.forward;
            return eye + flat.normalized * distance + Vector3.down * BelowEyes;
        }

        /// <summary>
        /// Rotacion para que la cara con tinta (<paramref name="faceNormal"/>, en mundo con la rotacion <paramref name="current"/>)
        /// mire a los ojos y el «arriba» del dibujo (el eje Y local del lienzo) quede arriba.
        /// </summary>
        public static Quaternion Facing(Quaternion current, Vector3 faceNormal, Vector3 center, Vector3 eye)
        {
            Vector3 normalLocal = Quaternion.Inverse(current) * faceNormal;
            if (normalLocal.sqrMagnitude < 1e-8f) normalLocal = Vector3.back;
            normalLocal.Normalize();
            Vector3 upLocal = Vector3.ProjectOnPlane(Vector3.up, normalLocal);
            if (upLocal.sqrMagnitude < 1e-6f) upLocal = Vector3.ProjectOnPlane(Vector3.forward, normalLocal);
            Vector3 toEye = eye - center;
            if (toEye.sqrMagnitude < 1e-8f) toEye = Vector3.back;
            toEye.Normalize();
            Vector3 upWorld = Vector3.ProjectOnPlane(Vector3.up, toEye);
            if (upWorld.sqrMagnitude < 1e-6f) upWorld = Vector3.forward;
            return Quaternion.LookRotation(-toEye, upWorld) * Quaternion.Inverse(Quaternion.LookRotation(-normalLocal, upLocal));
        }

        /// <summary>True si el jugador se alejo del lienzo presentado (se devuelve solo).</summary>
        public static bool ShouldReturn(Vector3 player, Vector3 viewCenter)
        {
            Vector3 d = viewCenter - player;
            d.y = 0f;
            return d.sqrMagnitude > ReturnDistance * ReturnDistance;
        }
    }
}
