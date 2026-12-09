using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>Lo que mide el gesto de mirar el reloj en un cuadro (cosenos, distancia y velocidad). Ver <see cref="VrWristWatchMath"/>.</summary>
    public struct WristPose
    {
        /// <summary>Coseno entre el dorso de la mano y la dirección de la muñeca a los ojos (1 = el dorso mira a los ojos).</summary>
        public float Back;
        /// <summary>Coseno entre la mirada y la dirección de los ojos a la muñeca (1 = la muñeca está en el centro de la vista).</summary>
        public float Gaze;
        /// <summary>|coseno| entre el eje del antebrazo (adelante del mando o la mano) y la línea de la vista (0 = cruza la vista de costado).</summary>
        public float Across;
        /// <summary>Distancia de los ojos a la muñeca (m).</summary>
        public float Distance;
        /// <summary>Velocidad de la mano (m/s, suavizada).</summary>
        public float Speed;
    }

    /// <summary>
    /// [VR] Gesto «mirar el reloj» de los menús de muñeca (munecas21, aprobado por Tamara): el antebrazo cruza delante del pecho y la
    /// muñeca gira hacia adentro hasta que el DORSO mira a los ojos, como al mirar la hora. El mismo en las dos muñecas, con mandos y con
    /// manos (el eje del dorso es −palma: la palma es +X del mando izquierdo y −X del derecho, igual que <c>HandGestureMath.PalmNormal</c>).
    /// Antes se abría mostrando la palma, que además es el gesto del sistema del Quest con manos.
    /// Para que no se dispare sin querer: dorso a los ojos, muñeca en la mirada y cerca, antebrazo de costado, mano casi quieta y el gesto
    /// sostenido <see cref="Dwell"/>. Con histéresis para que no parpadee. Lógica pura con test EditMode.
    /// </summary>
    public static class VrWristWatchMath
    {
        /// <summary>Dorso hacia los ojos (coseno): para abrir / para seguir abierto.</summary>
        public const float ShowBack = 0.6f, HideBack = 0.35f;
        /// <summary>Muñeca dentro de la mirada (coseno): para abrir / para seguir abierto.</summary>
        public const float ShowGaze = 0.8f, HideGaze = 0.6f;
        /// <summary>Antebrazo de costado (|coseno| con la línea de la vista, como máximo): para abrir / para seguir abierto.</summary>
        public const float ShowAcross = 0.7f, HideAcross = 0.85f;
        /// <summary>Distancia de los ojos a la muñeca (m): más lejos no abre; más cerca que el mínimo, la medida no sirve.</summary>
        public const float MaxDistance = 0.75f, MinDistance = 0.05f;
        /// <summary>Para abrir, la mano casi quieta (m/s).</summary>
        public const float MaxSpeed = 0.45f;
        /// <summary>Segundos que hay que sostener el gesto para abrir.</summary>
        public const float Dwell = 0.25f;

        /// <summary>Dirección del dorso de la mano a partir del +X del mando o de la mano (la palma es +X a la izquierda y −X a la derecha).</summary>
        public static Vector3 BackOfHand(Vector3 handRight, bool right) => right ? handRight : -handRight;

        /// <summary>Mide el gesto con la pose de la mano y de la cabeza (todo en el mismo espacio).</summary>
        public static WristPose Measure(Vector3 handPosition, Vector3 handRight, Vector3 handForward, bool right, Vector3 eye,
            Vector3 headForward, float speed)
        {
            Vector3 to = handPosition - eye;
            float distance = to.magnitude;
            var pose = new WristPose { Distance = distance, Speed = speed, Across = 1f };
            if (distance < 1e-4f) return pose;
            to /= distance;
            pose.Back = Vector3.Dot(BackOfHand(handRight, right).normalized, -to);
            pose.Gaze = Vector3.Dot(headForward.normalized, to);
            pose.Across = Mathf.Abs(Vector3.Dot(handForward.normalized, to));
            return pose;
        }

        /// <summary>
        /// True si el menú quiere estar abierto. <paramref name="shown"/>: ya está abierto (umbrales para seguir, sin pedir quietud).
        /// <paramref name="busy"/>: algo lo impide (menú, libro, gatillo de esa mano al abrir, la otra muñeca abierta).
        /// </summary>
        public static bool Wants(bool shown, in WristPose p, bool busy)
        {
            if (busy || p.Distance > MaxDistance || p.Distance < MinDistance) return false;
            if (shown) return p.Back >= HideBack && p.Gaze >= HideGaze && p.Across <= HideAcross;
            return p.Back >= ShowBack && p.Gaze >= ShowGaze && p.Across <= ShowAcross && p.Speed <= MaxSpeed;
        }

        /// <summary>
        /// Sostener antes de abrir: abierto sigue mientras lo quiera; cerrado abre recién cuando lo quiso <see cref="Dwell"/> segundos
        /// seguidos. Devuelve si queda abierto.
        /// </summary>
        public static bool StepDwell(ref float held, bool wants, bool shown, float dt)
        {
            if (shown || !wants)
            {
                held = 0f;
                return shown && wants;
            }
            held += dt;
            return held >= Dwell;
        }
    }
}
