using UnityEngine;

namespace SpellSimulator.World.Map
{
    /// <summary>
    /// pisos22 (Tamara, 2026-12-09; plano Docs/Torre/v3c/piso2.svg): el piso 2 de la torre (agarrar y tirar) vuelve al esquema de la escena
    /// vieja: las estaciones siguen la baranda del hueco, del lado de adentro, en sentido antihorario. Se llega al este (0°) y la estacion 1
    /// queda adelante, en la linea de vista (TowerArrivalRules); la pila final (198°) queda del otro lado de la ronda y un estante alto (224°)
    /// impide ir derecho desde la llegada. Guia: farol en la estacion que sigue y numeros, sin cuerdas. Grados: 0 = este, 90 = norte.
    /// </summary>
    public static class GrabFloorRules
    {
        /// <summary>
        /// Estaciones en orden: 1 agarrar y soltar, 2 dejar flotando (el cubo, bajo la escalera), 3 el lienzo (al fantasma, parado), 4 la diana
        /// (colgada de la baranda, de cara al centro) y 5 la pila (final: despejar la bajada).
        /// </summary>
        public const float GrabAngle = 339f, PinAngle = 40f, UprightAngle = 80f, TargetAngle = 125f, PileAngle = 198f;
        /// <summary>Angulos de las 5 estaciones en el orden del recorrido.</summary>
        public static readonly float[] StationAngles = { GrabAngle, PinAngle, UprightAngle, TargetAngle, PileAngle };
        /// <summary>Radio del pedestal 1 (frente a la escalera: ~0,9 m hasta el muro), de los pedestales 2 y 3 y de la diana.</summary>
        public const float GrabR = 4.55f, StationR = 3.5f, TargetR = 3.85f;
        /// <summary>Pedestal del objeto «lejos» de la estacion 1 (se agarra apuntando, desde el pedestal 1).</summary>
        public const float FarGrabAngle = 306f, FarGrabR = 5.1f;
        /// <summary>Alfombra de tiro: en el centro, frente a la diana (se tira por el hueco del cerco).</summary>
        public const float ThrowMatR = 0.9f, ThrowMatHalf = 0.45f;
        /// <summary>Medio lado de un pedestal.</summary>
        public const float PedestalHalf = 0.33f;
        /// <summary>Medio del pasillo entre el cerco y la baranda (desde ahi se leen los carteles).</summary>
        public const float AisleR = 2.9f;
        /// <summary>Hueco del cerco de macetas frente a la diana (grados): por ahi se tira desde el centro.</summary>
        public const float FenceGapFrom = 112f, FenceGapTo = 140f;
        /// <summary>Estante alto que va del cerco al muro y corta el camino directo de la llegada a la pila.</summary>
        public const float ShelfAngle = 224f, ShelfHeight = 2.2f, ShelfDepth = 0.4f;
        /// <summary>Angulo donde empieza a medirse el recorrido (antes de la estacion 1).</summary>
        public const float PathStart = 320f;

        /// <summary>Punto del plano (x, z) en ese radio y angulo, como TowerBuilder.Polar sin altura.</summary>
        public static Vector2 Flat(float r, float angleDeg) => TowerArrivalRules.Flat(r, angleDeg);

        /// <summary>Avance (grados, antihorario) desde <see cref="PathStart"/>: sirve para comprobar el orden.</summary>
        public static float AlongPath(float angle) => Mathf.Repeat(angle - PathStart, 360f);

        /// <summary>¿Una maceta del cerco en ese angulo cae en el hueco de la diana?</summary>
        public static bool InFenceGap(float angle)
        {
            float a = Mathf.Repeat(angle, 360f);
            return a > FenceGapFrom && a < FenceGapTo;
        }

        /// <summary>Radio y angulo de la estacion i (para el farol de guia).</summary>
        public static Vector2 Station(int i) =>
            i == 0 ? new Vector2(GrabR, GrabAngle) : i == 3 ? new Vector2(TargetR, TargetAngle) : i == 4 ? new Vector2(4.95f, PileAngle) : new Vector2(StationR, StationAngles[i]);

        /// <summary>Donde se para quien usa la estacion i (x, z).</summary>
        public static Vector2 StandXZ(int i)
        {
            if (i == 0)
            {
                Vector2 grab = Flat(GrabR, GrabAngle);
                return grab - TowerArrivalRules.Sight(grab) * 0.75f;   // entre la escalera y el pedestal
            }
            if (i == 3) return Flat(ThrowMatR, TargetAngle);
            if (i == 4) return Flat(4.3f, 210f);
            return Flat(AisleR, StationAngles[i]);
        }
    }
}
