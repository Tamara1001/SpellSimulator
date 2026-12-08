using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Compiler
{
    /// <summary>
    /// Lectura de un signo para el plan (SignReading de la referencia). Espacio-sello: origen en el centro del anillo,
    /// 1 unidad = radio del anillo, X derecha, Y arriba, Z afuera del papel.
    /// </summary>
    public struct SignReading
    {
        public string Id;
        public string Manifestation;
        /// <summary>Posicion del signo en el sello.</summary>
        public Vector2 At;
        /// <summary>Largo de tinta en radios del anillo.</summary>
        public float Length;
        /// <summary>Hacia donde apunta el signo (unitario).</summary>
        public Vector2 Facing;
        /// <summary>Confianza en la orientacion. Bajo el piso, el signo aporta potencia pero no direccion (R-06).</summary>
        public float FacingTrust;
        public bool FacingFromPose;
    }

    /// <summary>Plan de sostener (levitacion): resorte que mantiene la magia a una altura.</summary>
    public class HoldSpec
    {
        /// <summary>Posicion del orbe en espacio-sello (z = altura sobre el papel, en radios).</summary>
        public Vector3 At;
        public float Grip;
        /// <summary>Giro del orbe (positivo = antihorario visto desde el papel).</summary>
        public float Spin;
        public float Budget;
    }

    /// <summary>Plan de succion (pull): acople con la materia ambiente del mismo elemento.</summary>
    public class IntakeSpec
    {
        public float Budget;
        /// <summary>Atraccion hacia el sello (positivo = hacia adentro).</summary>
        public float Draw;
        public float Swirl;
        public Vector2 Lateral;
    }

    /// <summary>
    /// R-29 (plan/footprint.ts): como las columnas aprietan el cuerpo. Es un momento y nunca una cuenta: tres signos parejos y
    /// cuatro dan el mismo pie redondo; dos enfrentados lo aprietan en una lamina a traves de su linea.
    /// </summary>
    public struct Footprint
    {
        /// <summary>0 redondo, 1 lamina.</summary>
        public float Squeeze;
        /// <summary>Linea del papel (espacio-sello, unitaria, x &gt;= 0) a lo largo de la que se aprieta: ahi el cuerpo es fino.</summary>
        public Vector2 Axis;

        public static readonly Footprint Round = new Footprint { Squeeze = 0f, Axis = Vector2.right };
    }

    /// <summary>R-33 (plan/spray.ts): lo que tiran los signos de dispersion, en arcos que caen sobre el papel.</summary>
    public class SpraySpec
    {
        /// <summary>Tinta de dispersion, en radios de anillo.</summary>
        public float Ink;
        /// <summary>Parte de la tinta de la familia columna que es dispersion (0..1).</summary>
        public float Share;
        /// <summary>0 = signos hacia afuera, tira bajo y abierto; 1 = signos hacia adentro, tira derecho para arriba.</summary>
        public float Loft;
    }

    public enum PlanMode { Create, Manipulate }

    /// <summary>Primitivas que la manifestacion 3D tiene que ejecutar.</summary>
    [System.Flags]
    /// <summary>
    /// Lance y Whirlpool son formas (plan/forms.ts de la referencia): no agregan presupuesto, cambian como se ve y empuja
    /// la primitiva que acompanan. Lance va con Jet (R-34, la columna bajo el lente es una aguja) y Whirlpool con Intake
    /// (R-35, el pull derecho arremolina lo que traga). Spray (R-33) son los arcos de la dispersion: reemplaza a las particulas del
    /// abanico, pero el empuje del abanico (Fan) sigue. Thunderhead (R-36) es la nube de billowing parada en la copa de la
    /// columna: la columna se sigue viendo y la nube llueve.
    /// </summary>
    public enum PlanPrimitive { None = 0, Burst = 1, Jet = 2, Fan = 4, Vortex = 8, Hold = 16, Intake = 32, Lance = 64, Whirlpool = 128, Spray = 256, Thunderhead = 512 }

    /// <summary>
    /// Que hace el hechizo en el espacio (SpellPlan de la referencia, compiler/plan/). Cada familia de signos tiene su
    /// propio presupuesto y verbo (R-13): columna = motor, levitacion = resorte, pull = succion, convergencia = lente.
    /// </summary>
    public class SpellPlan
    {
        public PlanMode Mode;
        /// <summary>Direccion del chorro en espacio-sello: (P lateral, max(C, 0)). Cero = sin chorro.</summary>
        public Vector3 Aim;
        /// <summary>Abanico radial pegado al papel (columnas hacia afuera).</summary>
        public float Dispersion;
        /// <summary>Remolino alrededor del eje del sello (positivo = antihorario).</summary>
        public float Circulation;
        /// <summary>Presupuesto total de tinta de los signos (columnas + potencia).</summary>
        public float Budget;
        public HoldSpec Hold;
        public IntakeSpec Intake;
        /// <summary>Lente de convergencia: 1 = sin enfoque; mayor = mas angosto.</summary>
        public float Focus = 1f;
        /// <summary>Dispersion como fuga lenta (mas larga, menos intensa) en vez de rafaga (R-08).</summary>
        public bool Leak;
        /// <summary>R-29: forma del pie de la columna.</summary>
        public Footprint Footprint = Footprint.Round;
        /// <summary>R-33: arcos de la dispersion. Null si no hay signos de dispersion.</summary>
        public SpraySpec Spray;
        public float Quality;
        /// <summary>
        /// Signos con efecto propio (suma de sus largos, en radios de anillo; 0 = no hay). Crush destruye, Collection reune, Billow vuelve
        /// livianos (nube), Repetition rebobina, Weave trenza (suma giro al remolino) y Directed apunta (tierra: lanza la roca). Ver SignEffects.
        /// </summary>
        public float Crush, Collection, Billow, Repetition, Weave, Directed;
        /// <summary>
        /// R-27: tinta de crush dibujado hacia afuera (invertido). Re-forma lo roto hasta que termina el hechizo, en vez de romper.
        /// Un sello tiene Crush o Reform, nunca los dos (plan/verbs.ts: crush negativo).
        /// </summary>
        public float Reform;
        /// <summary>Signos de la wiki de Witch Hat Atelier: enfriar, fortalecer, enroscar, fijar objetivo (Sights Set), reunir material y esfera (Orb).</summary>
        public float Cool, Empower, Entwine, Target, Gather, Orb;
        public PlanPrimitive Primitives;
        public readonly List<string> Notes = new List<string>();
        /// <summary>Lectura de cada signo que entro al plan (para diagnostico y overlays).</summary>
        public readonly List<SignReading> Signs = new List<SignReading>();

        public static SpellPlan Inert() => new SpellPlan { Primitives = PlanPrimitive.Burst };

        /// <summary>True si algun signo con efecto propio (crush, collection, billowing, repetition) esta presente.</summary>
        public bool HasAreaSigns => Crush > 0f || Reform > 0f || Collection > 0f || Billow > 0f || Repetition > 0f ||
                                       Cool > 0f || Empower > 0f || Entwine > 0f || Target > 0f || Gather > 0f || Orb > 0f;

        public bool Has(PlanPrimitive primitive) => (Primitives & primitive) != 0;
    }
}
