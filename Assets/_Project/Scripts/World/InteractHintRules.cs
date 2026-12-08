using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>Que clase de cosa resalta <see cref="InteractHint"/> en la torre-tutorial.</summary>
    public enum HintKind
    {
        /// <summary>Pluma o pincel del tutorial (se apaga al agarrarla).</summary>
        Tool,
        /// <summary>Tintero (se apaga al cargar una pluma).</summary>
        Inkwell,
        /// <summary>Libro de la biblioteca (se apaga al leerlo).</summary>
        Book,
        /// <summary>Papel de un ejercicio opcional: flotar, parado o calcar (se apaga al cumplirlo).</summary>
        Paper,
        /// <summary>Diana del ejercicio de tiro (se apaga al acertarle).</summary>
        Target,
        /// <summary>Caja o barril de la pila que tapa la bajada (se apaga al moverlo).</summary>
        Crate,
        /// <summary>Caballete con lienzo: el de la tierra (tela) o el de la puerta.</summary>
        Easel,
        /// <summary>Piedra que traba la puerta (se apaga al abrirse la puerta).</summary>
        DoorStone,
        /// <summary>Estacion RECARGAR del piso 1 («Tutorial_Refill», tanda tutoriales-torre): se apaga al cumplir su ejercicio.</summary>
        Refill,
        /// <summary>Papel de la estacion BORRAR del piso 1 («Tutorial_Erase_Paper»): se apaga al cumplir «Tutorial_Erase».</summary>
        Erase,
        /// <summary>Papel de un calco del piso 1 (TutorialExercise.Kind.Trace, pedestales 2 a 4).</summary>
        Trace,
    }

    /// <summary>Un paso de un piso: que clases brillan y cual lo da por cumplido (alguna o todas usadas).</summary>
    public readonly struct HintStep
    {
        public readonly HintKind[] Kinds;
        public readonly HintKind Key;
        public readonly bool KeyAll;

        public HintStep(HintKind key, bool keyAll, params HintKind[] kinds)
        {
            Key = key;
            KeyAll = keyAll;
            Kinds = kinds;
        }

        public bool Shows(HintKind kind)
        {
            for (int i = 0; i < Kinds.Length; i++) if (Kinds[i] == kind) return true;
            return false;
        }
    }

    /// <summary>
    /// Reglas del resplandor de lo que hay que tocar (Docs/INFORMACION_PLAN.md §E7, estilo A elegido el 2026-12-07: contorno de tinta dorada que
    /// late). Es data: una tabla piso → pasos, en el orden de las notas de la torre, sin cambiar el diseño del tutorial. En cada piso brilla el
    /// paso actual; cada objeto se apaga al usarlo y, cumplido el paso, brilla el siguiente. Logica pura. Un paso sin objetos de su clave se
    /// saltea: RECARGAR y BORRAR (tanda tutoriales-torre) brillan solo si sus estaciones existen.
    /// </summary>
    public static class InteractHintRules
    {
        /// <summary>Periodo del latido (s).</summary>
        public const float PulsePeriod = 1.6f;
        /// <summary>Ancho del contorno en el valle y en el pico del latido, como fraccion del ancho base.</summary>
        public const float PulseMin = 0.85f, PulseMax = 1.25f;
        /// <summary>Ancho base del contorno: fraccion del tamaño del objeto, entre un minimo (pluma) y un maximo (caballete).</summary>
        public const float WidthPerMeter = 0.035f, MinWidth = 0.004f, MaxWidth = 0.016f;
        /// <summary>Tinta dorada en el valle y en el pico del latido (la del prototipo elegido).</summary>
        public static readonly Color GoldLow = new Color(1f, 0.74f, 0.18f, 1f), GoldHigh = new Color(1f, 0.9f, 0.5f, 1f);
        /// <summary>Distancia (m) que tiene que correrse una caja para contar como movida (la de los ejercicios de los campos).</summary>
        public const float CrateMoved = 0.4f;

        /// <summary>
        /// Pasos de cada piso (indice = <see cref="TutorialRules.FloorOf"/>: 0 planta baja, 1 piso 1 «magia», 2 piso 2 «objetos» y terraza).
        /// Piso 2: mover la pila y, de paso, los ejercicios opcionales. Piso 1 (orden de la sesion tutoriales, 2026-12-07): pluma y tintero,
        /// RECARGAR, el Tomo II, BORRAR, y el caballete de la tierra con los papeles de calcar. Planta baja: el caballete del viento y la piedra de la puerta.
        /// </summary>
        public static readonly HintStep[][] Floors =
        {
            new[] { new HintStep(HintKind.Easel, false, HintKind.Easel, HintKind.DoorStone) },
            new[]
            {
                // Orden de la tanda tutoriales-torre2 («Seguí los pedestales 1 a 5»): 1 pluma y tinta, 2-4 calcos, 5 borrar; despues el Tomo II
                // y el caballete de la tierra. El paso de los tinteros sueltos queda para la torre vieja (sin ellos, se saltea).
                new HintStep(HintKind.Inkwell, false, HintKind.Tool, HintKind.Inkwell),
                new HintStep(HintKind.Refill, false, HintKind.Refill, HintKind.Tool),
                new HintStep(HintKind.Trace, true, HintKind.Trace),
                new HintStep(HintKind.Erase, false, HintKind.Erase),
                new HintStep(HintKind.Book, false, HintKind.Book),
                new HintStep(HintKind.Easel, false, HintKind.Easel, HintKind.Paper),
            },
            new[] { new HintStep(HintKind.Crate, true, HintKind.Crate, HintKind.Paper, HintKind.Target) },
        };

        public static int KindCount => (int)HintKind.Trace + 1;

        /// <summary>Pasos del piso (vacio si el piso no tiene).</summary>
        public static HintStep[] StepsOf(int floor) => floor >= 0 && floor < Floors.Length ? Floors[floor] : System.Array.Empty<HintStep>();

        /// <summary>¿Esta cumplido el paso? total/used por clase (indice = (int)HintKind). Sin nada de la clave en el piso, no hay nada que esperar.</summary>
        public static bool StepDone(HintStep step, IReadOnlyList<int> total, IReadOnlyList<int> used)
        {
            int k = (int)step.Key;
            if (total[k] == 0) return true;
            return step.KeyAll ? used[k] >= total[k] : used[k] > 0;
        }

        /// <summary>Indice del primer paso sin cumplir del piso, o -1 si ya estan todos (o el piso no tiene).</summary>
        public static int CurrentStep(int floor, IReadOnlyList<int> total, IReadOnlyList<int> used)
        {
            HintStep[] steps = StepsOf(floor);
            for (int i = 0; i < steps.Length; i++) if (!StepDone(steps[i], total, used)) return i;
            return -1;
        }

        /// <summary>¿Brilla un objeto? Solo con el tutorial activo, en el piso del jugador, si su clase es del paso actual y todavia no se uso.</summary>
        public static bool Visible(bool active, int playerFloor, int objectFloor, int step, HintKind kind, bool objectUsed)
        {
            if (!active || objectUsed || step < 0 || playerFloor != objectFloor) return false;
            HintStep[] steps = StepsOf(playerFloor);
            return step < steps.Length && steps[step].Shows(kind);
        }

        /// <summary>¿Es el mismo objeto que el apuntado (o uno cuelga del otro)? Sin apuntado, no. Para ceder el lugar al contorno de AimOutline.</summary>
        public static bool SameObject(Transform entry, Transform aimed) =>
            entry != null && aimed != null && (entry == aimed || entry.IsChildOf(aimed) || aimed.IsChildOf(entry));

        /// <summary>Latido en [0,1] (0 valle, 1 pico).</summary>
        public static float Pulse(float time) => 0.5f + 0.5f * Mathf.Sin(time * (2f * Mathf.PI / PulsePeriod));

        /// <summary>Ancho base del contorno para un objeto de ese tamaño (m, lado mayor de sus bounds).</summary>
        public static float BaseWidth(float size) => Mathf.Clamp(size * WidthPerMeter, MinWidth, MaxWidth);

        /// <summary>Ancho con el latido aplicado.</summary>
        public static float Width(float baseWidth, float pulse) => baseWidth * Mathf.Lerp(PulseMin, PulseMax, Mathf.Clamp01(pulse));

        /// <summary>Color con el latido aplicado.</summary>
        public static Color Tint(float pulse) => Color.Lerp(GoldLow, GoldHigh, Mathf.Clamp01(pulse));
    }
}
