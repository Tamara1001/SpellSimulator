using UnityEngine;

namespace SpellSimulator.Rendering
{
    /// <summary>Muestrea <see cref="FrameBudget"/> y dispara sus trabajos diferidos una vez por cuadro.</summary>
    [AddComponentMenu("")]
    [DefaultExecutionOrder(-50)]
    public sealed class FrameBudgetRunner : MonoBehaviour
    {
        private void Update() => FrameBudget.Tick(Time.unscaledTime);
    }
}
