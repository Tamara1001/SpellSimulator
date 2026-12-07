using UnityEngine;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Cuentas puras de la fisica por elemento (plan FISICAS_PLAN F1): torque del viento, hojas que suelta un arbol,
    /// golpes que danan, tinta que se lava, barro que frena, quemado progresivo y combos. Sin estado ni MonoBehaviour
    /// (testeable en EditMode); las usan MagicField, MagicWorld, ImpactDamage, el lienzo y el jugador.
    /// </summary>
    public static class ElementPhysicsMath
    {
        /// <summary>KI-183: desde esta masa (kg) el empuje del agua baja como (masa/m)²: 40 kg → 0,56, 60 kg → 0,25, 100 kg → 0,09.</summary>
        public const float WaterHeavyMass = 30f;
        /// <summary>KI-183: el agua no levanta cuerpos de mas de esta masa (kg): solo los corre por el piso.</summary>
        public const float WaterNoLiftMass = 20f;

        /// <summary>Escala del empuje del agua por masa (1 hasta <see cref="WaterHeavyMass"/>).</summary>
        public static float WaterMassScale(float mass)
        {
            if (mass <= WaterHeavyMass) return 1f;
            float r = WaterHeavyMass / mass;
            return r * r;
        }

        // ------------------------------------------------------------------ viento

        /// <summary>Aceleracion angular maxima (rad/s2) que el viento le imprime a un cuerpo.</summary>
        public const float MaxWindTorque = 7f;
        /// <summary>Exposicion al viento (0-1) minima para que un arbol suelte hojas.</summary>
        public const float LeafShedMinExposure = 0.25f;
        /// <summary>Segundos minimos entre dos rafagas de hojas del mismo arbol.</summary>
        public const float LeafShedCooldown = 1.5f;

        /// <summary>
        /// Aceleracion angular (para ForceMode.Acceleration) con la que el viento hace rodar un cuerpo: eje horizontal
        /// perpendicular al viento (rueda a favor) mas un giro alrededor de la vertical segun <paramref name="phase01"/>
        /// (0-1, fijo por cuerpo: asi no tiembla). Los livianos giran mas. Cero si no hay viento.
        /// </summary>
        public static Vector3 WindTorque(Vector3 windDirection, float mass, float strength, float gain, float phase01)
        {
            windDirection.y = 0f;
            if (windDirection.sqrMagnitude < 1e-6f || strength <= 0f || gain <= 0f) return Vector3.zero;
            windDirection.Normalize();
            Vector3 roll = Vector3.Cross(Vector3.up, windDirection);
            float spin = (Mathf.Clamp01(phase01) - 0.5f) * 1.2f;
            float light = Mathf.Min(1f / Mathf.Sqrt(Mathf.Max(mass, 0.25f)), 2f);
            Vector3 t = (roll + Vector3.up * spin) * (MaxWindTorque * 0.5f * Mathf.Min(strength, 2f) * gain * light);
            return Vector3.ClampMagnitude(t, MaxWindTorque);
        }

        /// <summary>Hojas que suelta un arbol con esa exposicion al viento (0 si es poca). <paramref name="scale"/>: presupuesto de particulas.</summary>
        public static int LeafShedCount(float exposure, float scale)
        {
            if (exposure < LeafShedMinExposure) return 0;
            return Mathf.Max(1, Mathf.RoundToInt((1f + Mathf.Clamp01(exposure) * 4f) * Mathf.Clamp(scale, 0.25f, 1f)));
        }

        // ------------------------------------------------------------------ impacto sobre el jugador (piedra/tierra)

        /// <summary>Velocidad relativa (m/s) bajo la cual un golpe de escombro no hace nada (el umbral del plan).</summary>
        public const float PlayerImpactMinSpeed = 3f;

        /// <summary>
        /// Energia efectiva de un golpe (masa x exceso de velocidad al cuadrado / 2); 0 bajo el umbral. El daño real sale
        /// de DamageModel; esto decide ademas la vibracion del control.
        /// </summary>
        public static float ImpactEnergy(float relativeSpeed, float mass)
        {
            float excess = relativeSpeed - PlayerImpactMinSpeed;
            if (excess <= 0f) return 0f;
            return 0.5f * Mathf.Clamp(mass, 0.05f, 50f) * excess * excess;
        }

        /// <summary>Amplitud (0-1) y duracion (s) de la vibracion del control segun la energia del golpe. Nunca mueve la camara.</summary>
        public static void ImpactHaptic(float energy, out float amplitude, out float seconds)
        {
            float t = Mathf.Clamp01(energy / 40f);
            amplitude = energy <= 0f ? 0f : Mathf.Lerp(0.25f, 1f, t);
            seconds = energy <= 0f ? 0f : Mathf.Lerp(0.06f, 0.3f, t);
        }

        // ------------------------------------------------------------------ agua: tinta y barro

        /// <summary>Lavado acumulado (0-1) a partir del cual la tinta de un lienzo se borra.</summary>
        public const float WashThreshold = 1f;
        /// <summary>Cuanto lava el agua por unidad de exposicion y segundo.</summary>
        public const float WashRate = 0.9f;
        /// <summary>El lavado se pierde solo (por segundo) cuando el agua deja de tocar el lienzo.</summary>
        public const float WashDecay = 0.15f;

        /// <summary>Avanza el lavado de un lienzo: sube con la exposicion al agua, baja solo sin ella. Acotado a [0, 1.5].</summary>
        public static float Wash(float accumulated, float waterExposure, float dt)
        {
            float next = accumulated + (waterExposure > 0f ? waterExposure * WashRate : -WashDecay) * dt;
            return Mathf.Clamp(next, 0f, 1.5f);
        }

        /// <summary>Fraccion de la velocidad que conserva el jugador sobre el barro (MinMudSpeed en el centro).</summary>
        public const float MinMudSpeed = 0.45f;

        /// <summary>
        /// Factor de velocidad (MinMudSpeed..1) de quien camina a <paramref name="distance"/> del centro de un parche de barro de
        /// radio <paramref name="radius"/>; <paramref name="vigor"/> (0-1) es cuanto barro queda (se seca con el tiempo).
        /// </summary>
        public static float MudSpeedFactor(float distance, float radius, float vigor)
        {
            if (radius <= 0f || distance >= radius || vigor <= 0f) return 1f;
            float edge = Mathf.SmoothStep(0f, 1f, 1f - distance / radius);
            return 1f - (1f - MinMudSpeed) * edge * Mathf.Clamp01(vigor);
        }

        /// <summary>Vigor (1 -> 0) de un parche de barro segun su edad: pleno la mitad de su vida, despues se seca.</summary>
        public static float MudVigor(float age, float life)
        {
            if (life <= 0f || age >= life) return 0f;
            float t = age / life;
            return t < 0.5f ? 1f : 1f - (t - 0.5f) * 2f;
        }

        // ------------------------------------------------------------------ fuego: quemado progresivo

        /// <summary>
        /// Avance del frente de quemado, 0-1, hacia el que va el shader: igual al progreso de combustion. Existe para tener un
        /// punto unico (y testeable) donde acotar y suavizar.
        /// </summary>
        public static float BurnFront(float burnProgress) => Mathf.Clamp01(burnProgress);

        /// <summary>Distancia (m) del origen del quemado al punto mas lejano del objeto, con un minimo para que el frente nunca sea 0.</summary>
        public static float BurnReach(Vector3 origin, Bounds bounds)
        {
            Vector3 c = bounds.center, e = bounds.extents;
            float far = 0f;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z);
                far = Mathf.Max(far, Vector3.Distance(origin, corner));
            }
            return Mathf.Max(far, 0.1f);
        }

        // ------------------------------------------------------------------ chorro

        /// <summary>
        /// Punto de la caja <paramref name="box"/> mas cercano al segmento que sale de <paramref name="origin"/> por
        /// <paramref name="dir"/> (normalizada) con largo <paramref name="length"/>. Si el segmento atraviesa la caja, devuelve un
        /// punto del eje. Lo usa el chorro para decidir si toca un cuerpo por su borde y no solo por su centro de masa.
        /// Tres pasadas alternadas (eje -> caja -> eje) alcanzan para cajas de props; sin allocations.
        /// </summary>
        public static Vector3 ClosestOnBoundsToSegment(Bounds box, Vector3 origin, Vector3 dir, float length)
        {
            Vector3 q = box.center;
            for (int k = 0; k < 3; k++)
            {
                float t = Mathf.Clamp(Vector3.Dot(q - origin, dir), 0f, length);
                q = box.ClosestPoint(origin + dir * t);
            }
            return q;
        }

        // ------------------------------------------------------------------ combos

        public enum Combo { None, Steam, Mud, FannedFlames, Dust }

        /// <summary>Humedad por encima de la cual un objeto cuenta como mojado para los combos.</summary>
        public const float WetCombo = 0.3f;
        /// <summary>Progreso de quemado desde el cual un golpe lo desintegra en polvo.</summary>
        public const float BurntCombo = 0.4f;

        /// <summary>
        /// Combo de lo que llega con lo que ya tiene el objeto: agua sobre algo que arde -> vapor; viento sobre algo que arde
        /// -> aviva; golpe sobre algo quemado -> polvo; agua con tierra presente -> barro (el objeto no importa).
        /// </summary>
        public static Combo ComboFor(Compiler.ElementType incoming, bool targetBurning, float targetBurnProgress, bool earthPresent)
        {
            switch (incoming)
            {
                case Compiler.ElementType.Water:
                    if (targetBurning) return Combo.Steam;
                    return earthPresent ? Combo.Mud : Combo.None;
                case Compiler.ElementType.Wind:
                    return targetBurning ? Combo.FannedFlames : Combo.None;
                case Compiler.ElementType.Earth:
                    return targetBurnProgress >= BurntCombo ? Combo.Dust : Combo.None;
                default:
                    return Combo.None;
            }
        }
    }
}
