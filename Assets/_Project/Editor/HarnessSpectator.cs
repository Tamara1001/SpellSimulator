using System.Collections;
using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.Player;
using SpellSimulator.Player.Spectator;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Smoke del modo espectador (para grabar el multijugador): entra, va a un punto guardado con la camara, el grupo sin otros
    /// jugadores cae a vuelo libre, y al salir la camara, la entrada y el estado vuelven como estaban. Lo corre HarnessPlaySmoke.
    /// </summary>
    public static class HarnessSpectator
    {
        public static IEnumerator Run(System.Action<bool, string> check)
        {
            SpectatorCamera spec = SpectatorCamera.Instance;
            Camera cam = Camera.main;
            var input = Object.FindFirstObjectByType<PlayerInputReader>();
            check(spec != null && cam != null && input != null, "espectador: SpectatorCamera se crea sola y hay camara y entrada");
            if (spec == null || cam == null || input == null) yield break;

            Vector3 savedLocal = cam.transform.localPosition;
            InputGate gateBefore = input.Gate;
            bool entered = spec.Enter();
            check(entered && SpectatorState.Active && input.Gate == InputGate.None,
                $"espectador: F8 entra, cierra la entrada del juego (entro {entered}, activo {SpectatorState.Active}, compuerta {input.Gate})");
            if (!entered) yield break;

            Vector3 spot = cam.transform.position + new Vector3(3f, 18f, -4f);
            Quaternion look = Quaternion.Euler(50f, 20f, 0f);
            spec.AddPointForTest(new Pose(spot, look));
            spec.SetShot(SpectatorShot.Point, int.MinValue, 0f);
            { int wfEnd = Time.frameCount + 4; while (Time.frameCount < wfEnd) yield return null; } // cuadros de juego de verdad (smoke28)
            float off = (cam.transform.position - spot).magnitude;
            check(spec.Shot == SpectatorShot.Point && off < 0.5f, $"espectador: la toma de punto guardado lleva la camara ahi ({off:0.00} m)");

            spec.SetShot(SpectatorShot.Group);
            { int wfEnd = Time.frameCount + 2; while (Time.frameCount < wfEnd) yield return null; } // LateUpdate tiene que correr: cuadros de juego de verdad (smoke28)
            check(spec.Shot == SpectatorShot.Free, $"espectador: sin otros jugadores la toma de grupo pasa a vuelo libre ({spec.Shot})");

            spec.Exit();
            yield return null;
            float back = (cam.transform.localPosition - savedLocal).magnitude;
            check(!SpectatorState.Active && input.Gate == (gateBefore == InputGate.None ? InputGate.Full : gateBefore) && back < 0.01f,
                $"espectador: al salir vuelven la camara ({back:0.000} m), la entrada ({input.Gate}) y el estado");
        }
    }
}
