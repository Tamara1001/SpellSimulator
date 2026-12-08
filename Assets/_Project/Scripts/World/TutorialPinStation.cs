using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Estacion 1 del piso 2 de la torre-tutorial, DEJAR FLOTANDO: un cubo fantasma sobre un pedestal. Cuando cualquier objeto movible queda
    /// flotando (fijado con <see cref="PinnedBody"/>: E mantenida en PC, Agarre mantenido en VR) con el centro adentro del cubo, completa el
    /// <see cref="TutorialExercise"/> de la estacion (farolito de «hecho»). Revisa cada <see cref="CheckPeriod"/> s, sin allocations.
    /// </summary>
    public class TutorialPinStation : MonoBehaviour
    {
        [SerializeField, Tooltip("Ejercicio (farolito) que se completa al dejar algo flotando en el cubo.")] private TutorialExercise exercise;
        [SerializeField, Tooltip("Mitad del lado del cubo (m). El cubo esta centrado en este objeto y girado como el.")] private float halfSize = 0.25f;

        private const float CheckPeriod = 0.2f;
        private float timer;

        public void Configure(TutorialExercise target, float half)
        {
            exercise = target;
            halfSize = half;
        }

        /// <summary>Ejercicio de la estacion (para el harness).</summary>
        public TutorialExercise Exercise => exercise;

        private void Update()
        {
            if (exercise == null || exercise.Done) return;
            timer += Time.deltaTime;
            if (timer < CheckPeriod) return;
            timer = 0f;
            Step();
        }

        /// <summary>Un paso de la revision (publico para que el harness no tenga que esperar). True si encontro algo flotando adentro.</summary>
        public bool Step()
        {
            if (exercise == null || exercise.Done) return false;
            IReadOnlyList<Movable> all = Movable.All;
            Vector3 center = transform.position;
            float yaw = transform.eulerAngles.y;
            for (int i = 0; i < all.Count; i++)
            {
                Movable m = all[i];
                if (m == null) continue;
                Rigidbody body = m.Body;
                if (body == null || !body.isKinematic || !body.TryGetComponent(out PinnedBody _)) continue;
                if (!TutorialExerciseRules.InsideCube(body.worldCenterOfMass, center, yaw, halfSize)) continue;
                exercise.Complete();
                return true;
            }
            return false;
        }
    }
}
