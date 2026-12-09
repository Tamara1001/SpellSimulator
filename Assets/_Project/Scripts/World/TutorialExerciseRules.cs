using System.Collections.Generic;
using SpellSimulator.Core;
using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>Reglas puras de los ejercicios opcionales de la torre (dejar flotando, girar el lienzo, arrojar, borrar, recargar).</summary>
    public static class TutorialExerciseRules
    {
        /// <summary>
        /// mpbarrido25d: ejercicios que en red los decide el anfitrión y les avisa a los demás. Son los de física (dejar flotando, parado, la
        /// diana, fijar en el aire): en un cliente los cuerpos compartidos van cinemáticos y sin flotar propio, así que ahí no se detectaban. Y
        /// borrar, que en un cliente no se evalúa (el papel lo arma el anfitrión). El resto se cuenta en la máquina de cada jugador.
        /// </summary>
        public static bool SharedByHost(TutorialExercise.Kind kind) =>
            kind == TutorialExercise.Kind.Float || kind == TutorialExercise.Kind.Upright || kind == TutorialExercise.Kind.Hit
            || kind == TutorialExercise.Kind.Pin || kind == TutorialExercise.Kind.Erase;

        /// <summary>mpbarrido25d: distancia (m) para reconocer en otra máquina el ejercicio que avisó el anfitrión (el mismo, en la misma escena).</summary>
        public const float NetMatchDistance = 0.5f;

        /// <summary>mpbarrido25d: true si el ejercicio en <paramref name="spot"/> es el que el anfitrión avisó en <paramref name="announced"/>.</summary>
        public static bool SameExercise(Vector3 spot, Vector3 announced) => (spot - announced).sqrMagnitude <= NetMatchDistance * NetMatchDistance;

        /// <summary>Segundos que el lienzo debe quedar quieto dentro del marco para contar.</summary>
        public const float HoldSeconds = 0.4f;

        /// <summary>Velocidad relativa minima (m/s) de un golpe para que cuente como «arrojado».</summary>
        public const float ThrowSpeed = 3f;

        /// <summary>Tolerancia: cuanto puede inclinarse la normal del lienzo respecto de la horizontal para estar «parado».</summary>
        public const float UprightTolerance = 0.35f;

        /// <summary>El lienzo esta parado (de canto al suelo) si su normal es casi horizontal.</summary>
        public static bool Upright(Vector3 normal) => Mathf.Abs(normal.y) < UprightTolerance;

        /// <summary>El golpe fue lo bastante fuerte para ser un tiro y no un roce.</summary>
        public static bool HardEnough(float speed) => speed >= ThrowSpeed;
        /// <summary>Distancia maxima (m) del centro del lienzo al lugar marcado por el papel fantasma.</summary>
        public const float SpotRadius = 0.45f;

        /// <summary>El lienzo esta acostado (normal casi vertical) dentro de la misma tolerancia que «parado».</summary>
        public static bool Flat(Vector3 normal) => Mathf.Abs(normal.y) >= 1f - UprightTolerance;

        /// <summary>
        /// El lienzo quedo donde marca el papel fantasma: su centro dentro de <see cref="SpotRadius"/> y en la postura pedida
        /// (parado si <paramref name="upright"/>, acostado si no). Solo cuenta el lienzo del pedestal, no cualquiera que flote cerca.
        /// </summary>
        public static bool PaperAtSpot(Vector3 paperCenter, Vector3 paperNormal, Vector3 spot, bool upright) =>
            (paperCenter - spot).sqrMagnitude <= SpotRadius * SpotRadius && (upright ? Upright(paperNormal) : Flat(paperNormal));

        /// <summary>
        /// Estacion FLOTAR (piso 2): el centro del objeto quedo adentro del cubo fantasma (lado 2 * <paramref name="halfSize"/>, girado
        /// <paramref name="cubeYaw"/> grados sobre Y, centrado en <paramref name="cubeCenter"/>).
        /// </summary>
        public static bool InsideCube(Vector3 point, Vector3 cubeCenter, float cubeYaw, float halfSize)
        {
            Vector3 local = Quaternion.Euler(0f, -cubeYaw, 0f) * (point - cubeCenter);
            return Mathf.Abs(local.x) <= halfSize && Mathf.Abs(local.y) <= halfSize && Mathf.Abs(local.z) <= halfSize;
        }

        /// <summary>
        /// Recorrido (0 a 1) de la pluma fantasma de RECARGAR en la fase <paramref name="phase"/> (radianes): baja, se queda adentro del tintero
        /// un momento y vuelve a subir. 0 = arriba, 1 = metida.
        /// </summary>
        public static float DipCurve(float phase)
        {
            float c = 0.5f - 0.5f * Mathf.Cos(phase);
            return Mathf.Clamp01(c * 1.25f);
        }

        /// <summary>Distancia maxima (m) de la pluma a la estacion de RECARGAR para que la recarga cuente (alcanza con el tintero a mano).</summary>
        public const float RefillRadius = 2.5f;

        /// <summary>La pluma se recargo cerca de la estacion (dentro de <paramref name="radius"/>).</summary>
        public static bool NearStation(Vector3 toolPosition, Vector3 station, float radius) =>
            (toolPosition - station).sqrMagnitude <= radius * radius;

        /// <summary>Estado del ejercicio de BORRAR.</summary>
        public enum EraseState { Pending, Done, Reseed }

        /// <summary>Cuantos de <paramref name="wanted"/> siguen en <paramref name="session"/> (por referencia: el mismo trazo, no uno parecido). Sin allocations.</summary>
        public static int CountPresent(IReadOnlyList<Stroke> session, IReadOnlyList<Stroke> wanted)
        {
            if (session == null || wanted == null) return 0;
            int count = 0;
            for (int i = 0; i < wanted.Count; i++)
                for (int j = 0; j < session.Count; j++)
                    if (ReferenceEquals(session[j], wanted[i])) { count++; break; }
            return count;
        }

        /// <summary>
        /// BORRAR: cumplido si ya no queda ninguna raya de mas y sigue al menos un trazo del dibujo. Si el papel quedo vacio (trapo, reinicio)
        /// o se borro todo el dibujo, hay que volver a armarlo. Si quedan rayas, sigue pendiente. Lo que dibuje el jugador no cuenta.
        /// </summary>
        public static EraseState EraseProgress(IReadOnlyList<Stroke> session, IReadOnlyList<Stroke> keep, IReadOnlyList<Stroke> extras)
        {
            if (session == null || session.Count == 0) return EraseState.Reseed;
            if (CountPresent(session, extras) > 0) return EraseState.Pending;
            return CountPresent(session, keep) > 0 ? EraseState.Done : EraseState.Reseed;
        }
    }
}
