using UnityEngine;
using SpellSimulator.Compiler;
using SpellSimulator.Output;
using SpellSimulator.World.Ambient;

namespace SpellSimulator.World
{
    /// <summary>
    /// Para un objeto que flota fijo (<see cref="PinnedBody"/>, kinematico) y que el viento del hechizo tiene que poder llevarse
    /// (ambiente 6: los papeles agarrables del Archivo). Mientras flota, si un hechizo de viento lo alcanza
    /// (<see cref="MagicField.ExposureAt"/> &gt;= <see cref="AmbientFloatMath.UnpinExposure"/>), lo desfija con un empujoncito a
    /// lo largo del viento; desde ahi lo mueve la fisica de siempre (el viento del hechizo, <see cref="Flutter"/> al caer). Vuelve
    /// a flotar en su lugar con el reinicio del mundo (<see cref="StartsFloating"/> + <see cref="Respawnable"/>).
    /// Sin allocations; con ningun hechizo vivo no hace nada.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class WindUnpins : MonoBehaviour
    {
        private Rigidbody rb;

        private void Awake() => rb = GetComponent<Rigidbody>();

        private void FixedUpdate()
        {
            var fields = MagicField.Active;
            if (fields.Count == 0 || rb == null || !rb.isKinematic || !TryGetComponent(out PinnedBody _)) return;
            if (Player.PlayerHeld.IsAttachedToAnyPlayer(transform)) return;
            Vector3 at = rb.position;
            for (int i = 0; i < fields.Count; i++)
            {
                var f = fields[i];
                if (f == null || f.Element != ElementType.Wind) continue;
                if (f.IsFromOrigin(transform)) continue; // atriles14: su propio viento no lo desfija
                float e = f.ExposureAt(at);
                if (!AmbientFloatMath.ShouldUnpin(e)) continue;
                Vector3 dir = AmbientFloatMath.PushDirection(at, f.Frame.Origin, f.MainDirection);
                PinnedBody.Unpin(rb);
                if (!rb.isKinematic) rb.linearVelocity = dir * (AmbientFloatMath.UnpinKick * Mathf.Clamp01(e) + 0.4f);
                return;
            }
        }
    }
}
