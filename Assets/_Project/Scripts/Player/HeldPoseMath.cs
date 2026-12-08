using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Pose de un lienzo llevado en la mano (KI-176): la cara visible mira a la cabeza, derecho respecto del piso, y la mano
    /// queda en el BORDE DE ABAJO (como una tabla de dibujo), asi la hoja entera queda libre para la pluma de la otra mano.
    /// Logica pura (test EditMode).
    /// </summary>
    public static class HeldPoseMath
    {
        /// <summary>Hueco (m) entre la mano y el borde de abajo de la hoja.</summary>
        public const float GripMargin = 0.03f;

        /// <summary>Hueco (m) de la hoja delante de la mano cuando se la toma por un punto de la cara (la mano queda por detras).</summary>
        public const float HandBehind = 0.02f;

        /// <summary>Mueve <paramref name="t"/> (sin rotarlo) para que su punto local <paramref name="anchorLocal"/> quede en <paramref name="hand"/>.</summary>
        public static void AnchorAt(Transform t, Vector3 anchorLocal, Vector3 hand) =>
            t.position += hand - t.TransformPoint(anchorLocal);

        /// <summary>
        /// Rotacion que lleva la normal local de la cara (<paramref name="faceNormalLocal"/>) hacia <paramref name="towardViewer"/>
        /// y el «arriba» de la hoja (su Y local, o su Z si la Y es la normal) lo mas cerca posible de <paramref name="up"/>.
        /// </summary>
        public static Quaternion FaceToward(Quaternion rotation, Vector3 faceNormalLocal, Vector3 towardViewer, Vector3 up)
        {
            Vector3 face = towardViewer.sqrMagnitude > 1e-8f ? towardViewer.normalized : Vector3.forward;
            Vector3 currentFace = rotation * faceNormalLocal;
            Quaternion r = Quaternion.FromToRotation(currentFace, face) * rotation;
            Vector3 currentTop = Vector3.ProjectOnPlane(r * Vector3.up, face);
            if (currentTop.sqrMagnitude < 1e-6f) currentTop = Vector3.ProjectOnPlane(r * Vector3.forward, face);
            Vector3 wantedTop = Vector3.ProjectOnPlane(up, face);
            if (currentTop.sqrMagnitude < 1e-6f || wantedTop.sqrMagnitude < 1e-6f) return r;
            return Quaternion.AngleAxis(Vector3.SignedAngle(currentTop, wantedTop, face), face) * r;
        }

        /// <summary>
        /// Centro de la hoja (de media altura vertical <paramref name="halfHeight"/>) para que su borde de abajo quede
        /// <see cref="GripMargin"/> por encima de la mano.
        /// </summary>
        public static Vector3 BottomGripCenter(Vector3 hand, Vector3 up, float halfHeight) =>
            hand + up.normalized * (Mathf.Max(0f, halfHeight) + GripMargin);
    }
}
