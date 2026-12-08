using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Core;

namespace SpellSimulator.Compiler
{
    /// <summary>
    /// Lectura del sello y resolucion del plan. Port de compiler/reading/ (orientacion, confianza) y compiler/plan/
    /// (columns, hold, intake, focus, spinUp, resolvePlan) de wha-spell-simulator. Logica pura.
    /// Diferencias: la orientacion sale de la pose del modelo o, si no hay, se asume hacia adentro; region, weave y
    /// orb todavia no se modelan (aportan potencia y una nota).
    /// </summary>
    public static class PlanResolver
    {
        private const float MaxRadiusNorm = 1.2f;
        private const float DeadBandDeg = 12f;
        private const float Negligible = 1e-6f;
        /// <summary>R-27: convergencia de los crush por debajo de esto = dibujados hacia afuera, re-forman (INVERTED_BELOW, plan/verbs.ts).</summary>
        public const float CrushInvertedBelow = -1e-6f;
        // Bajo esto el pie cuenta como redondo: tres signos parejos dan ~1e-7 en float y no deben girar el cuerpo.
        private const float RoundSqueeze = 1e-4f;

        // reading/trust.ts
        public const float FacingTrustFloor = 0.2f;
        private const float PoseTrust = 0.92f;
        private const float CanonicalTrust = 0.3f;

        // plan/hold.ts
        private const float HoldRestHeightPerLength = 0.9f;
        private const float HoldLateralSlide = 0.35f;
        private const float HoldFloor = 0.05f;

        // plan/focus.ts
        private const float LensPerLength = 0.6f;

        /// <summary>Weave trenza: cada radio de tinta suma este giro al remolino (el chorro se vuelve helicoidal).</summary>
        public const float WeaveSwirl = 0.8f;

        // plan/spinUp.ts
        private const float SpinMinClash = 0.3f, SpinMinSwirl = 0.55f, SpinMinTwistShare = 0.35f;
        private const float SpinClashGain = 6f, SpinDrawGain = 1.5f;

        private enum Family { Column, Levitation, Pull, Convergence, Power }

        private static Family FamilyOf(string manifestation)
        {
            switch (manifestation)
            {
                case Manifestations.Column:
                case Manifestations.Dispersion: return Family.Column;
                case Manifestations.Levitation:
                // La referencia le da a float familia y verbo propios (plan/families.ts, plan/verbs.ts R-26).
                // Hasta portar ese verbo, float sostiene igual que levitation (como cuando el JSON decia "levitation").
                case Manifestations.Float: return Family.Levitation;
                case Manifestations.Pull: return Family.Pull;
                case Manifestations.Convergence: return Family.Convergence;
                default: return Family.Power; // crush, directed (region), weave, collection, billowing, repetition
            }
        }

        // ---------------------------------------------------------------- lectura

        public static List<SignReading> ReadSigns(GlyphAST ast)
        {
            var readings = new List<SignReading>();
            foreach (var sign in ast.Signs)
            {
                string manifestation = sign.Entry.Semantic.manifestation;
                if (string.IsNullOrEmpty(manifestation)) continue;

                var c = sign.Candidate;
                float bearing = c.AngleDeg;
                float inward = bearing + 180f;
                bool fromPose = !float.IsNaN(sign.RotationDeg);
                // Plantillas de signo: abajo del anillo (270) apuntando arriba (90). Rotacion r => apunta a 90 + r.
                float facingDeg = fromPose ? 90f + sign.RotationDeg : inward;
                // Zona muerta: el ruido de pose no debe crear direcciones o giros fantasma. Se ajusta a la clase
                // canonica mas cercana (adentro, afuera, tangencial) si esta a menos de DeadBandDeg.
                float twist = PoseMathDelta(inward, facingDeg);
                float snapped = Mathf.Round(twist / 90f) * 90f;
                if (Mathf.Abs(twist - snapped) < DeadBandDeg) facingDeg = inward + snapped;

                float drawing = 0.5f + 0.5f * Mathf.Clamp01(sign.Confidence * c.Neatness);
                readings.Add(new SignReading
                {
                    Id = sign.Id,
                    Manifestation = manifestation,
                    At = GeometryUtils.VectorFromAngleDeg(bearing) * Mathf.Clamp(c.RadiusNorm, 0f, MaxRadiusNorm),
                    Length = c.LengthNorm * 2f * Mathf.PI,
                    Facing = GeometryUtils.VectorFromAngleDeg(facingDeg),
                    FacingTrust = Mathf.Clamp01((fromPose ? PoseTrust : CanonicalTrust) * drawing),
                    FacingFromPose = fromPose
                });
            }
            return readings;
        }

        /// <summary>
        /// Giro del signo respecto de "hacia adentro", en grados (-180..180]. 0 = adentro, 180 = afuera,
        /// +90 = horario, -90 = antihorario (Y arriba, igual que PlanTests).
        /// </summary>
        public static float TwistFromInwardDeg(SignReading s)
        {
            if (s.At.sqrMagnitude < 1e-9f) return 0f;
            float inward = GeometryUtils.AngleDeg(-s.At);
            return PoseMathDelta(inward, GeometryUtils.AngleDeg(s.Facing));
        }

        /// <summary>Descripcion corta en espanol: "abajo -> adentro (3)".</summary>
        public static string DescribeSign(SignReading s)
        {
            string where = s.At.sqrMagnitude < 0.04f ? "centro" : SideName(GeometryUtils.AngleDeg(s.At));
            float twist = TwistFromInwardDeg(s);
            float a = Mathf.Abs(twist);
            string facing = a <= 45f ? "adentro" : a >= 135f ? "afuera" : twist > 0f ? "horario" : "antihorario";
            string trust = s.FacingTrust < FacingTrustFloor ? " sin direccion" : s.FacingFromPose ? "" : " asumido";
            return $"{s.Id} {where} -> {facing} ({twist:F0}){trust}";
        }

        private static string SideName(float bearingDeg)
        {
            float b = GeometryUtils.NormalizeAngleDeg(bearingDeg);
            if (b < 22.5f || b >= 337.5f) return "derecha";
            if (b < 67.5f) return "arriba-der";
            if (b < 112.5f) return "arriba";
            if (b < 157.5f) return "arriba-izq";
            if (b < 202.5f) return "izquierda";
            if (b < 247.5f) return "abajo-izq";
            if (b < 292.5f) return "abajo";
            return "abajo-der";
        }

        private static float PoseMathDelta(float fromDeg, float toDeg)
        {
            float d = GeometryUtils.NormalizeAngleDeg(toDeg - fromDeg);
            return d > 180f ? d - 360f : d;
        }

        // ---------------------------------------------------------------- columnas

        public struct Aggregate
        {
            public float Budget;
            public Vector2 Lateral;
            public float Convergence;
            public float Circulation;
        }

        /// <summary>Ley vectorial de columnas (R-05): S, P, C y Gamma.</summary>
        public static Aggregate Fold(IEnumerable<SignReading> signs)
        {
            var a = new Aggregate();
            foreach (var s in signs)
            {
                a.Budget += s.Length;
                if (s.FacingTrust < FacingTrustFloor) continue; // R-06: potencia sin direccion

                float radius = s.At.magnitude;
                Vector2 radial = radius > 1e-9f ? s.At / radius : Vector2.zero;
                // Tangente antihoraria con Y arriba (la referencia usa Y abajo).
                Vector2 tangential = new Vector2(-radial.y, radial.x);
                float weight = Mathf.Min(radius, 1f);

                a.Lateral += s.Length * s.Facing;
                a.Convergence -= s.Length * weight * Vector2.Dot(s.Facing, radial);
                a.Circulation += s.Length * weight * Vector2.Dot(s.Facing, tangential);
            }
            return a;
        }

        /// <summary>
        /// R-29 (plan/footprint.ts resolveFootprint): segundo momento de las orientaciones de la familia columna. Cada signo
        /// aprieta el cuerpo sobre la linea en la que empuja; la linea se escribe con x positiva para que un plan se serialice igual.
        /// </summary>
        public static Footprint ResolveFootprint(List<SignReading> columns)
        {
            float xx = 0f, xy = 0f, yy = 0f;
            foreach (var s in columns)
            {
                if (s.FacingTrust < FacingTrustFloor) continue; // R-06: potencia sin direccion
                xx += s.Length * s.Facing.x * s.Facing.x;
                xy += s.Length * s.Facing.x * s.Facing.y;
                yy += s.Length * s.Facing.y * s.Facing.y;
            }
            float total = xx + yy;
            if (total <= Negligible) return Footprint.Round;
            float squeeze = Mathf.Sqrt((xx - yy) * (xx - yy) + 4f * xy * xy) / total;
            if (squeeze <= RoundSqueeze) return Footprint.Round;
            float angle = 0.5f * Mathf.Atan2(2f * xy, xx - yy);
            var axis = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            if (axis.x < -Negligible || (Mathf.Abs(axis.x) <= Negligible && axis.y < 0f)) axis = -axis;
            return new Footprint { Squeeze = squeeze, Axis = axis };
        }

        /// <summary>
        /// R-33 (plan/spray.ts resolveSpray): la dispersion se pliega como una columna (R-08), pero lo que tira son arcos. La
        /// tinta da el tamano, Share cuanto de la familia es dispersion y Loft hacia donde miran: afuera tiran bajo, adentro alto.
        /// </summary>
        public static SpraySpec ResolveSpray(List<SignReading> columns)
        {
            var thrown = new List<SignReading>();
            float whole = 0f;
            foreach (var s in columns)
            {
                whole += s.Length;
                if (s.Manifestation == Manifestations.Dispersion) thrown.Add(s);
            }
            var own = Fold(thrown);
            if (own.Budget <= Negligible) return null;
            // La convergencia va de -tinta (todos hacia afuera) a +tinta (todos hacia adentro); un signo mas cerca del centro cuenta menos (R-05).
            float turnedIn = own.Convergence / own.Budget;
            return new SpraySpec { Ink = own.Budget, Share = Mathf.Min(1f, own.Budget / whole), Loft = Mathf.Clamp01(0.5f + 0.5f * turnedIn) };
        }

        // ---------------------------------------------------------------- plan

        public static SpellPlan Resolve(List<SignReading> signs, string sigilId, string element, float quality)
        {
            var columns = new List<SignReading>();
            var levitation = new List<SignReading>();
            var pulls = new List<SignReading>();
            float lensBudget = 0f, power = 0f;
            float weave = 0f;
            bool leak = false;
            var unmodeled = new SortedSet<string>();

            foreach (var s in signs)
            {
                switch (FamilyOf(s.Manifestation))
                {
                    case Family.Column:
                        columns.Add(s);
                        leak |= s.Manifestation == Manifestations.Dispersion;
                        break;
                    case Family.Levitation: levitation.Add(s); break;
                    case Family.Pull: pulls.Add(s); break;
                    case Family.Convergence: lensBudget += s.Length; break;
                    default:
                        power += s.Length;
                        if (s.Manifestation == Manifestations.Weave) weave += s.Length;
                        else if (!IsVerb(s.Manifestation)) unmodeled.Add(s.Manifestation);
                        break;
                }
            }

            var agg = Fold(columns);
            var plan = new SpellPlan
            {
                Mode = ModeOf(sigilId, element),
                Aim = new Vector3(agg.Lateral.x, agg.Lateral.y, Mathf.Max(agg.Convergence, 0f)),
                Dispersion = Mathf.Max(-agg.Convergence, 0f),
                Circulation = agg.Circulation + WeaveSwirl * weave,
                Budget = agg.Budget + power,
                Hold = ResolveHold(levitation),
                Intake = ResolveIntake(pulls),
                Focus = 1f + LensPerLength * lensBudget,
                Leak = leak,
                Footprint = ResolveFootprint(columns),
                Spray = ResolveSpray(columns),
                Quality = quality
            };

            ResolveVerbs(plan, signs);
            if (plan.Reform > 0f) plan.Notes.Add("crush-inverted");
            if (SpinUp(plan)) plan.Notes.Add("spun-column");
            if (levitation.Count > 0 && plan.Hold == null)
                plan.Notes.Add(Fold(levitation).Convergence < -HoldFloor ? "levitation-inverted" : "levitation-inert");
            foreach (var s in signs)
                if (s.FacingTrust < FacingTrustFloor) { plan.Notes.Add("facing-untrusted"); break; }
            if (leak) plan.Notes.Add("dispersion-leak");
            foreach (string m in unmodeled) plan.Notes.Add("unmodeled-" + m);

            plan.Signs.AddRange(signs);
            plan.Primitives = Primitives(plan);
            return plan;
        }

        /// <summary>Signos con efecto propio: pagan potencia y su largo queda en su propio campo del plan (ver <see cref="ResolveVerbs"/>).</summary>
        private static bool IsVerb(string manifestation)
        {
            switch (manifestation)
            {
                case Manifestations.Crush: case Manifestations.Collection: case Manifestations.Billowing: case Manifestations.Repetition:
                case Manifestations.Weave: case Manifestations.Directed: case Manifestations.Cool: case Manifestations.Empower:
                case Manifestations.Entwine: case Manifestations.Focus: case Manifestations.Gather: case Manifestations.Orb:
                    return true;
                default: return false;
            }
        }

        /// <summary>
        /// Los signos con efecto propio, sumados por largo (no se pliegan: su orientacion no cuenta, plan/verbs.ts). Crush es la
        /// excepcion (R-27): si su convergencia queda negativa (dibujados hacia afuera) la tinta va a <see cref="SpellPlan.Reform"/>.
        /// Se llama al resolver y otra vez donde el plan se arma sin pasar por aca (red y fusion), desde las lecturas que viajan.
        /// </summary>
        public static void ResolveVerbs(SpellPlan plan, IReadOnlyList<SignReading> signs)
        {
            float crush = 0f, collection = 0f, billow = 0f, repetition = 0f, weave = 0f, directed = 0f;
            float cool = 0f, empower = 0f, entwine = 0f, target = 0f, gather = 0f, orb = 0f;
            List<SignReading> crushes = null;
            for (int i = 0; i < signs.Count; i++)
            {
                SignReading s = signs[i];
                switch (s.Manifestation)
                {
                    case Manifestations.Crush:
                        crush += s.Length;
                        (crushes ?? (crushes = new List<SignReading>())).Add(s);
                        break;
                    case Manifestations.Collection: collection += s.Length; break;
                    case Manifestations.Billowing: billow += s.Length; break;
                    case Manifestations.Repetition: repetition += s.Length; break;
                    case Manifestations.Weave: weave += s.Length; break;
                    case Manifestations.Directed: directed += s.Length; break;
                    case Manifestations.Cool: cool += s.Length; break;
                    case Manifestations.Empower: empower += s.Length; break;
                    case Manifestations.Entwine: entwine += s.Length; break;
                    case Manifestations.Focus: target += s.Length; break;
                    case Manifestations.Gather: gather += s.Length; break;
                    case Manifestations.Orb: orb += s.Length; break;
                }
            }
            bool inverted = crushes != null && Fold(crushes).Convergence < CrushInvertedBelow;
            plan.Crush = inverted ? 0f : crush;
            plan.Reform = inverted ? crush : 0f;
            plan.Collection = collection; plan.Billow = billow; plan.Repetition = repetition; plan.Weave = weave; plan.Directed = directed;
            plan.Cool = cool; plan.Empower = empower; plan.Entwine = entwine; plan.Target = target; plan.Gather = gather; plan.Orb = orb;
        }

        private static PlanMode ModeOf(string sigilId, string element)
        {
            if (sigilId == "crystal" || sigilId == "aeroform") return PlanMode.Create;
            return element == "wind" || element == "earth" ? PlanMode.Manipulate : PlanMode.Create;
        }

        private static HoldSpec ResolveHold(List<SignReading> levitation)
        {
            if (levitation.Count == 0) return null;
            var a = Fold(levitation);
            float grip = Mathf.Max(a.Convergence, 0f);
            if (grip <= HoldFloor && Mathf.Abs(a.Circulation) <= HoldFloor) return null;
            float meanLength = a.Budget / levitation.Count;
            return new HoldSpec
            {
                At = new Vector3(-a.Lateral.x * HoldLateralSlide, -a.Lateral.y * HoldLateralSlide, meanLength * HoldRestHeightPerLength),
                Grip = grip,
                Spin = a.Circulation,
                Budget = a.Budget
            };
        }

        private static IntakeSpec ResolveIntake(List<SignReading> pulls)
        {
            if (pulls.Count == 0) return null;
            var a = Fold(pulls);
            return new IntakeSpec { Budget = a.Budget, Draw = a.Convergence, Swirl = a.Circulation, Lateral = a.Lateral };
        }

        /// <summary>
        /// R-21: una succion helicoidal que alimenta un chorro de choque se resuelve como un unico vortice. Toma la columna
        /// entera (plan/spinUp.ts, PR #112): lo que una mano dejo desparejo no queda como inclinacion lateral del vortice.
        /// </summary>
        private static bool SpinUp(SpellPlan plan)
        {
            var intake = plan.Intake;
            if (intake == null || plan.Aim.z < SpinMinClash || intake.Draw < 0f) return false;
            float slant = Mathf.Sqrt(intake.Draw * intake.Draw + intake.Swirl * intake.Swirl);
            float twistShare = slant > Negligible ? Mathf.Abs(intake.Swirl) / slant : 0f;
            if (Mathf.Abs(intake.Swirl) < SpinMinSwirl || twistShare < SpinMinTwistShare) return false;
            if (Mathf.Abs(plan.Circulation) > Negligible && plan.Circulation * intake.Swirl < 0f) return false;

            float transfer = Mathf.Sign(intake.Swirl) *
                             (Mathf.Abs(intake.Swirl) + SpinClashGain * plan.Aim.z + SpinDrawGain * intake.Draw);
            plan.Aim = Vector3.zero;
            plan.Circulation += transfer;
            plan.Intake = null;
            return true;
        }

        /// <summary>
        /// Una primitiva se ejecuta si su magnitud es al menos esta fraccion del presupuesto de columnas. La referencia
        /// usa un umbral casi nulo porque su render escala con la magnitud; aca cada pista tiene costo fijo.
        /// </summary>
        public const float MinPrimitiveShare = 0.2f;

        // plan/columns.ts FLAT_AIM: seno de la elevacion bajo la cual un chorro no tiene altura para pararse.
        public const float FlatAim = 0.2f;
        // plan/forms.ts STRAIGHT_PULL: seno de la inclinacion bajo la cual un pull todavia traga derecho.
        public const float StraightPull = 0.3f;

        /// <summary>plan/columns.ts standsUp: el chorro sube del papel (no corre pegado a el).</summary>
        public static bool StandsUp(Vector3 aim)
        {
            float size = aim.magnitude;
            return size > Negligible && aim.z >= FlatAim * size;
        }

        /// <summary>
        /// R-34 (plan/forms.ts isLance): una columna parada bajo el lente es una aguja. La referencia tambien enfoca el gasto
        /// por defecto de un sello sin nada mas; aca eso queda sin portar (cambiaria lo que hace un lente solo).
        /// </summary>
        public static bool IsLance(SpellPlan plan, PlanPrimitive primitives) =>
            (primitives & PlanPrimitive.Jet) != 0 && plan.Focus > 1f + Negligible && StandsUp(plan.Aim);

        /// <summary>Debajo de esta parte de la tinta de la familia columna no hay columna propia (FAINTEST_COLUMN, plan/forms.ts).</summary>
        public const float FaintestColumn = 0.02f;

        /// <summary>
        /// plan/forms.ts standsColumn: el sello para una columna propia. No es una aguja (R-34) ni una columna que es toda
        /// dispersion (R-33).
        /// </summary>
        public static bool StandsColumn(SpellPlan plan, PlanPrimitive primitives)
        {
            bool drawn = 1f - (plan.Spray != null ? plan.Spray.Share : 0f) > FaintestColumn;
            return drawn && (primitives & PlanPrimitive.Jet) != 0 && StandsUp(plan.Aim) && (primitives & PlanPrimitive.Lance) == 0;
        }

        /// <summary>R-36 (plan/forms.ts isThunderhead): billowing sobre una columna parada; la columna es de lo que se hace la nube.</summary>
        public static bool IsThunderhead(SpellPlan plan, PlanPrimitive primitives) => plan.Billow > Negligible && StandsColumn(plan, primitives);

        /// <summary>R-35 (plan/forms.ts isWhirlpool): un pull que traga derecho gira mientras drena.</summary>
        public static bool IsWhirlpool(IntakeSpec intake)
        {
            if (intake == null || intake.Draw < -Negligible) return false;
            float slant = Mathf.Sqrt(intake.Draw * intake.Draw + intake.Swirl * intake.Swirl);
            return slant <= Negligible || Mathf.Abs(intake.Swirl) <= StraightPull * slant;
        }

        private static PlanPrimitive Primitives(SpellPlan plan)
        {
            // Ley de la referencia: una semilla solo-pull no emite rafaga propia (manipula lo que hay).
            bool intakeOnly = plan.Intake != null && plan.Budget <= Negligible && plan.Hold == null;
            var p = intakeOnly ? PlanPrimitive.None : PlanPrimitive.Burst;
            float floor = Mathf.Max(plan.Budget * MinPrimitiveShare, Negligible);
            if (plan.Aim.magnitude > floor) p |= PlanPrimitive.Jet;
            if (plan.Dispersion > floor) p |= PlanPrimitive.Fan;
            if (Mathf.Abs(plan.Circulation) > floor) p |= PlanPrimitive.Vortex;
            if (plan.Hold != null) p |= PlanPrimitive.Hold;
            if (plan.Intake != null) p |= PlanPrimitive.Intake;
            if (IsLance(plan, p)) { p |= PlanPrimitive.Lance; plan.Notes.Add("lance"); }
            if (IsWhirlpool(plan.Intake)) { p |= PlanPrimitive.Whirlpool; plan.Notes.Add("whirlpool"); }
            if (plan.Spray != null) { p |= PlanPrimitive.Spray; plan.Notes.Add("spray"); }
            if (IsThunderhead(plan, p)) { p |= PlanPrimitive.Thunderhead; plan.Notes.Add("thunderhead"); }
            if (intakeOnly) plan.Notes.Add("intake-only");
            return p;
        }
    }
}
