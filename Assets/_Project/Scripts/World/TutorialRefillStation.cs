using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Mini tutorial de RECARGAR (piso 1 de la torre): un tintero fijo sobre un pedestal. Cuando una pluma se recarga cerca de la
    /// estacion (PC: R apuntando al tintero; VR: mojar la punta; o un cartucho/frasco del cinturon), completa el
    /// <see cref="TutorialExercise"/> de la estacion (farolito de «hecho»). Escucha <see cref="PhysicalTool.Refilled"/>.
    /// </summary>
    public class TutorialRefillStation : MonoBehaviour
    {
        [SerializeField, Tooltip("Ejercicio (farolito) que se completa al recargar.")] private TutorialExercise exercise;
        [SerializeField, Tooltip("Distancia (m) de la pluma a la estacion para que la recarga cuente.")]
        private float radius = TutorialExerciseRules.RefillRadius;

        public void Configure(TutorialExercise target) => exercise = target;

        /// <summary>Ejercicio de la estacion (para el harness).</summary>
        public TutorialExercise Exercise => exercise;

        private void OnEnable() => PhysicalTool.Refilled += OnRefilled;

        private void OnDisable() => PhysicalTool.Refilled -= OnRefilled;

        private void OnRefilled(PhysicalTool tool)
        {
            if (exercise == null || exercise.Done || tool == null) return;
            if (TutorialExerciseRules.NearStation(tool.transform.position, transform.position, radius)) exercise.Complete();
        }
    }
}
