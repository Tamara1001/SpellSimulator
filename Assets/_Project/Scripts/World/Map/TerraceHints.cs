using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.World.Map
{
    /// <summary>
    /// iconos23 (Tamara): pista de primeras veces en la terraza. Si el jugador está junto a la viga (o al muro bajo) unos segundos y no se
    /// agacha (o no salta), sale cómo hacerlo con el control del dispositivo en uso. La muestra <see cref="TowerTutorial"/> con
    /// <see cref="Hints"/>; acá solo la lógica pura (zonas, demora y textos).
    /// </summary>
    public static class TerraceHints
    {
        public const string CrouchTopic = "terraza.agacharse", JumpTopic = "terraza.saltar";
        /// <summary>Segundos junto al obstáculo sin pasarlo antes de que salga la pista.</summary>
        public const float Delay = 4f;
        /// <summary>Cuánto más ancha que la franja de la viga o el muro es la zona de «estar junto a» (m a cada lado).</summary>
        public const float NearMargin = 1.4f;
        public const float Seconds = 6f;

        /// <summary>Está junto a la viga (punto en coordenadas de la torre).</summary>
        public static bool NearBeam(Vector3 local) => TerraceRules.OnLine(local, TerraceRules.BeamAngle, TerraceRules.StripHalfWidth + NearMargin);

        /// <summary>Está junto al muro bajo.</summary>
        public static bool NearWall(Vector3 local) => TerraceRules.OnLine(local, TerraceRules.JumpWallAngle, TerraceRules.StripHalfWidth + 0.2f + NearMargin);

        /// <summary>
        /// Suma el tiempo junto al obstáculo (vuelve a 0 al alejarse o si ya lo pasó). True una sola vez por visita, al cumplirse
        /// <see cref="Delay"/>: ahí se muestra la pista.
        /// </summary>
        public static bool Tick(ref float timer, ref bool shown, bool near, bool done, float dt)
        {
            if (done || !near) { timer = 0f; shown = false; return false; }
            timer += dt;
            if (shown || timer < Delay) return false;
            shown = true;
            return true;
        }

        public static string CrouchText(HintDevice device)
        {
            switch (device)
            {
                case HintDevice.Controllers: return "<sprite name=\"vr_stick_updown\"> Stick derecho <b>abajo</b>: agacharse y pasar bajo la viga";
                case HintDevice.Hands: return "<sprite name=\"hand_crouch\"> Puño con el pulgar arriba y un golpe <b>hacia abajo</b>: agacharse";
                default: return "<b>C</b>: agacharse y pasar bajo la viga";
            }
        }

        public static string JumpText(HintDevice device)
        {
            switch (device)
            {
                case HintDevice.Controllers: return "<sprite name=\"vr_stick_updown\"> Stick derecho <b>arriba</b>: saltar el muro";
                case HintDevice.Hands: return "<sprite name=\"hand_jump\"> Puño con el pulgar arriba y un golpe <b>hacia arriba</b>: saltar";
                default: return "<b>Espacio</b>: saltar el muro";
            }
        }
    }
}
