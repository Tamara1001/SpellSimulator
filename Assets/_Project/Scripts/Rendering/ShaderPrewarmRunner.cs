using UnityEngine;

namespace SpellSimulator.Rendering
{
    /// <summary>Avanza <see cref="ShaderPrewarm"/> un paso por cuadro y se destruye al terminar (o guarda la grabación al salir).</summary>
    [AddComponentMenu("")]
    public sealed class ShaderPrewarmRunner : MonoBehaviour
    {
        private void Update()
        {
            if (!ShaderPrewarm.Step()) Destroy(gameObject);
        }

        private void OnApplicationQuit() => ShaderPrewarm.SaveRecording();

        private void OnDestroy() => ShaderPrewarm.Finish();
    }
}
