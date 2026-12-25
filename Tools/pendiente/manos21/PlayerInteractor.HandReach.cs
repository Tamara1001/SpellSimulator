using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Interfaces;

namespace SpellSimulator.Player
{
    /// <summary>
    /// manos21 (paridad con mandos): con manos rastreadas, alejar o acercar lo sostenido tenía el mismo gesto que saltar / agacharse
    /// (el joystick de la mano principal) y una hoja en la mano no podía salir a distancia. Ahora hay un gesto propio: <b>pellizcar con
    /// la otra mano y arrastrar hacia adelante o hacia atrás</b>.
    /// <list type="bullet">
    /// <item>Hoja o libreta en una mano: pellizcarla con la otra mano (libre) la saca a distancia, tomada de donde la tenía la mano, y
    /// arrastrar la aleja; traerla del todo la devuelve a la mano (como el stick con mandos, <see cref="HandleCanvasReach"/>).</item>
    /// <item>Algo sostenido a distancia (movedor): pellizcar con la otra mano y arrastrar lo aleja o lo acerca.</item>
    /// </list>
    /// La decisión del pellizco la toma <see cref="VrHandInput"/> (PinchUse.Reach) al empezar; acá solo se ejecuta.
    /// </summary>
    public partial class PlayerInteractor
    {
        /// <summary>El pellizco tiene que empezar a esto (m) de la hoja para sacarla de la mano.</summary>
        public const float HandReachTouch = 0.1f;
        private readonly List<Collider> reachColliders = new List<Collider>(4);

        /// <summary>[VR manos] Al empezar un pellizco: ¿esa mano acerca / aleja algo de la otra?</summary>
        internal bool HandReachCan(bool pinchRight, Vector3 pinchPoint)
        {
            if (!PlatformDetector.HandsActive || inputReader.Gate != InputGate.Full || IsHandOccupied(pinchRight)) return false;
            var book = Learning.Grimoire.Instance;
            if (book != null && book.IsOpen) return false;
            // Lo agarrado de cerca (controles21) sigue a la mano: no se aleja con el pellizco.
            if (IsDragging) return !mover.IsNearHold && rayRight != pinchRight;
            if (secondaryRight == pinchRight || !HandCanvasCanReach(out Rigidbody body)) return false;
            if (VrPageFlip.Busy || VrHeldBook.IsReading) return false;
            body.GetComponentsInChildren(reachColliders);
            for (int i = 0; i < reachColliders.Count; i++)
            {
                Collider c = reachColliders[i];
                if (c == null || !c.enabled) continue;
                Vector3 closest = c.bounds.ClosestPoint(pinchPoint);
                if ((closest - pinchPoint).sqrMagnitude <= HandReachTouch * HandReachTouch) return true;
            }
            return false;
        }

        /// <summary>[VR manos] Empieza el arrastre: si la hoja estaba en la mano, sale a distancia.</summary>
        internal void HandReachBegin()
        {
            if (!IsDragging && HandCanvasCanReach(out Rigidbody body)) SendCanvasOut(body);
        }

        /// <summary>
        /// [VR manos] Arrastre del pellizco (m, ya con la ganancia): positivo aleja, negativo acerca. Traer del todo una hoja la devuelve
        /// a la mano.
        /// </summary>
        internal void HandReachMove(float delta)
        {
            if (!IsDragging || delta == 0f) return;
            if (delta < 0f && mover.HoldDistance <= mover.MinHoldDistance + 0.02f && DraggedCanvasCanReturn(out Rigidbody sheet))
            {
                ReturnCanvasToHand(sheet);
                return;
            }
            mover.AddHandDistance(delta);
        }

        /// <summary>[VR manos] Para la pista: esa mano lleva una hoja que se puede alejar.</summary>
        internal bool HandHoldsReachSheet(bool right) => secondaryRight == right && HandCanvasCanReach(out _);
    }
}
