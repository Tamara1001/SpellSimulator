using System.Text;
using TMPro;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.Compiler;

namespace SpellSimulator.Lab
{
    /// <summary>
    /// Pizarra de hechizos recientes del laboratorio (tanda mapa28; Tamara: «falta la pizarra de hechizos recientes»; era la «pizarra de
    /// resultados» del plan v7, que el arco del L20a dejó afuera): anota los últimos <see cref="Rows"/> lanzamientos (elemento, si fue
    /// válido y si se activó, con el alcance) sin salir del banco. Se actualiza solo cuando llega un hechizo (<c>SpellCaster.SpellCompiled</c>);
    /// el texto se rearma en un <see cref="StringBuilder"/> reutilizado. Sin Update.
    /// </summary>
    public class LabResultsBoard : MonoBehaviour
    {
        /// <summary>Lanzamientos que muestra la pizarra.</summary>
        public const int Rows = 5;
        public const string Title = "Hechizos recientes";
        public const string EmptyLine = "—  todavía no lanzaste nada";

        [SerializeField] private SpellCaster caster;
        [SerializeField] private TMP_Text text;

        private readonly string[] lines = new string[Rows];
        private int count;
        private readonly StringBuilder builder = new StringBuilder(256);

        /// <summary>Hechizos anotados (hasta <see cref="Rows"/>).</summary>
        public int Count => count;

        /// <summary>Texto de la pizarra tal como se muestra (solo lectura, para el smoke).</summary>
        public string Text => text != null ? text.text : string.Empty;

        /// <summary>Lo arma el generador del mapa (MapLab).</summary>
        public void Configure(SpellCaster caster, TMP_Text text)
        {
            this.caster = caster;
            this.text = text;
        }

        private void OnEnable()
        {
            if (caster != null) caster.SpellCompiled += OnSpell;
            Rebuild();
        }

        private void OnDisable()
        {
            if (caster != null) caster.SpellCompiled -= OnSpell;
        }

        private void OnSpell(SpellIR spell, DrawingCanvas canvas) => Add(Describe(spell.valid, spell.active, spell.element, spell.range));

        /// <summary>Anota una linea al final (la mas vieja sale cuando pasan las <see cref="Rows"/>) y rearma el texto.</summary>
        public void Add(string line)
        {
            if (count == Rows)
            {
                for (int i = 1; i < Rows; i++) lines[i - 1] = lines[i];
                count--;
            }
            lines[count++] = line;
            Rebuild();
        }

        /// <summary>Borra la pizarra.</summary>
        public void Clear()
        {
            count = 0;
            Rebuild();
        }

        private void Rebuild()
        {
            if (text == null) return;
            builder.Length = 0;
            builder.Append("<b>").Append(Title).Append("</b>");
            if (count == 0) builder.Append('\n').Append(EmptyLine);
            // El más nuevo arriba.
            for (int i = count - 1; i >= 0; i--) builder.Append('\n').Append(lines[i]);
            text.text = builder.ToString();
        }

        /// <summary>Una línea de la pizarra: «fuego · lanzado · 6,5 m», «luz · sin activar» o «no válido». Lógica pura (test).</summary>
        public static string Describe(bool valid, bool active, ElementType element, float range)
        {
            if (!valid) return "sin elemento · no válido";
            string line = ElementName(element) + (active ? " · lanzado" : " · sin activar");
            if (active && range > 0.05f) line += " · " + range.ToString("0.0", System.Globalization.CultureInfo.GetCultureInfo("es-AR")) + " m";
            return line;
        }

        private static string ElementName(ElementType element)
        {
            switch (element)
            {
                case ElementType.Fire: return "fuego";
                case ElementType.Water: return "agua";
                case ElementType.Wind: return "viento";
                case ElementType.Earth: return "tierra";
                case ElementType.Light: return "luz";
                default: return "sin elemento";
            }
        }
    }
}
