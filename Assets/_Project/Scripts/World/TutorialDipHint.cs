using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Pista de la estacion «pluma y tinta» del piso 1 de la torre-tutorial: una pluma fantasma dorada que baja, se mete en el tintero y vuelve
    /// a subir (en VR no se entendia que hay que meter la pluma en el tintero; Tamara, build c8d8a002). Se apaga cuando el ejercicio se cumple y
    /// vuelve si el tutorial se rearma. Sin allocations por cuadro.
    /// </summary>
    public class TutorialDipHint : MonoBehaviour
    {
        [SerializeField, Tooltip("Ejercicio de RECARGAR: al cumplirse, la pista se apaga.")] private TutorialExercise exercise;
        [SerializeField, Tooltip("Malla de la pluma fantasma (se mueve en su eje Y local del padre).")] private Transform visual;
        [SerializeField, Tooltip("Cuanto baja (m) hasta quedar metida en el tintero.")] private float travel = 0.17f;
        [SerializeField, Tooltip("Velocidad del vaiven (radianes por segundo): ~2,6 s por metida.")] private float speed = 2.4f;

        private Vector3 top;
        private bool hasTop;

        public void Configure(TutorialExercise target, Transform pen, float dip)
        {
            exercise = target;
            visual = pen;
            travel = dip;
        }

        private void Start()
        {
            if (visual == null) return;
            top = visual.localPosition;
            hasTop = true;
        }

        private void Update()
        {
            if (visual == null || !hasTop) return;
            bool show = exercise == null || !exercise.Done;
            if (visual.gameObject.activeSelf != show) visual.gameObject.SetActive(show);
            if (!show) return;
            visual.localPosition = top + Vector3.down * (travel * TutorialExerciseRules.DipCurve(Time.time * speed));
        }
    }
}
