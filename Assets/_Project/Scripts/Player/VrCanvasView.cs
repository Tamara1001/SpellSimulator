using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Lleva un lienzo delante de los ojos y lo devuelve EXACTAMENTE a donde estaba (mismo padre, misma pose local y el mismo
    /// estado del cuerpo fisico). No cambia de padre: un lienzo de atril, de poste o del piso sigue siendo hijo de su soporte, asi
    /// que el tutorial, la guia (hija del lienzo) y la lectura del sello no se enteran. Mientras esta presentado se re-aplica la
    /// pose cada cuadro (nada lo arrastra). Sin MonoBehaviour: lo maneja <see cref="PlayerInteractor"/>; sin allocations por cuadro.
    /// </summary>
    public sealed class VrCanvasView
    {
        private Transform target;
        private Transform parent;
        private bool hadParent;
        private Vector3 localPosition, worldPosition;
        private Quaternion localRotation, worldRotation;
        private Rigidbody body;
        private bool wasKinematic;
        private RigidbodyInterpolation interpolation;
        private Vector3 viewPosition;
        private Quaternion viewRotation;

        /// <summary>True si hay un lienzo presentado.</summary>
        public bool Active => target != null;
        /// <summary>El lienzo presentado (null si nada).</summary>
        public Transform Target => target != null ? target : null;
        /// <summary>Centro del lienzo presentado (mundo).</summary>
        public Vector3 ViewCenter { get; private set; }

        /// <summary>
        /// Presenta <paramref name="canvas"/> delante de <paramref name="eye"/>. <paramref name="size"/>: ancho x alto (m);
        /// <paramref name="faceNormal"/>: normal de la cara con tinta (mundo); <paramref name="centerOffset"/>: del pivote al centro
        /// de la superficie, en ejes locales y ya escalado (DrawingCanvas.CenterOffsetLocalScaled).
        /// </summary>
        public void Present(Transform canvas, Vector2 size, Vector3 faceNormal, Vector3 centerOffset, Vector3 eye, Vector3 headForward)
        {
            if (canvas == null) return;
            if (Active) Return();
            target = canvas;
            parent = canvas.parent;
            hadParent = parent != null;
            localPosition = canvas.localPosition;
            localRotation = canvas.localRotation;
            worldPosition = canvas.position;
            worldRotation = canvas.rotation;
            body = canvas.GetComponent<Rigidbody>();
            if (body != null)
            {
                wasKinematic = body.isKinematic;
                interpolation = body.interpolation;
                if (!body.isKinematic) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
                body.isKinematic = true;
                body.interpolation = RigidbodyInterpolation.None;
            }
            float distance = VrCanvasViewMath.Distance(size);
            Vector3 center = VrCanvasViewMath.Center(eye, headForward, distance);
            viewRotation = VrCanvasViewMath.Facing(canvas.rotation, faceNormal, center, eye);
            viewPosition = center - viewRotation * centerOffset;
            ViewCenter = center;
            Apply();
            Physics.SyncTransforms();
        }

        /// <summary>
        /// Una vez por cuadro (LateUpdate). Lo devuelve solo si se desactivo o el jugador se alejo; si lo agarraron
        /// (<paramref name="heldBySomeone"/>) lo suelta de la vista sin moverlo (ahora manda la mano).
        /// </summary>
        public void Tick(Vector3 player, bool heldBySomeone)
        {
            if (!Active) { if (!ReferenceEquals(target, null)) Clear(); return; }
            if (heldBySomeone) { Forget(); return; }
            if (!target.gameObject.activeInHierarchy || VrCanvasViewMath.ShouldReturn(player, ViewCenter)) { Return(); return; }
            Apply();
        }

        /// <summary>Devuelve el lienzo a donde estaba, con su estado fisico de antes.</summary>
        public void Return()
        {
            if (target != null)
            {
                if (hadParent && parent == null) target.SetPositionAndRotation(worldPosition, worldRotation); // el soporte ya no esta
                else target.SetLocalPositionAndRotation(localPosition, localRotation);
                if (body != null)
                {
                    body.position = target.position;
                    body.rotation = target.rotation;
                    body.isKinematic = wasKinematic;
                    body.interpolation = interpolation;
                    if (!wasKinematic) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
                }
                Physics.SyncTransforms();
            }
            Clear();
        }

        /// <summary>Deja de presentarlo sin moverlo (lo agarro una mano): solo devuelve la interpolacion.</summary>
        public void Forget()
        {
            if (target != null && body != null) body.interpolation = interpolation;
            Clear();
        }

        private void Apply()
        {
            target.SetPositionAndRotation(viewPosition, viewRotation);
            if (body != null) { body.position = viewPosition; body.rotation = viewRotation; }
        }

        private void Clear()
        {
            target = null;
            parent = null;
            body = null;
        }
    }
}
