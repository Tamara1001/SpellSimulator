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
        public const int Rows = 4;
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

        private void OnSpell(SpellIR spell, DrawingCanvas canvas) => Add(DescribeSpell(spell, System.DateTime.Now));

        private static readonly System.Globalization.CultureInfo Es = System.Globalization.CultureInfo.GetCultureInfo("es-AR");
        private const string Faded = "#6b5a3e";

        /// <summary>
        /// lab30: la entrada de la pizarra con todo lo que sabe el compilador, en tres renglones: hora, elemento, estado y forma; potencia,
        /// alcance y duración; foco, dispersión, calidad y glifos usados (sigilo y signos). Lógica pura (test).
        /// </summary>
        public static string DescribeSpell(SpellIR spell, System.DateTime time)
        {
            var sb = new StringBuilder(160);
            sb.Append("<color=").Append(Faded).Append('>').Append(time.ToString("HH:mm:ss", Es)).Append("</color>  ");
            sb.Append(spell.valid ? ElementName(spell.element) + (spell.active ? " · lanzado" : " · sin activar") : "sin elemento · no válido");
            if (spell.valid && !string.IsNullOrEmpty(spell.primaryManifestation) && spell.primaryManifestation != Manifestations.None)
                sb.Append(" · ").Append(ManifestationName(spell.primaryManifestation));
            if (!spell.valid)
            {
                if (!string.IsNullOrEmpty(spell.status)) sb.Append("\n<size=85%><color=").Append(Faded).Append('>').Append(spell.status).Append("</color></size>");
                return sb.ToString();
            }
            sb.Append("\n<size=85%>Potencia ").Append(Percent(spell.strength)).Append(" · Alcance ").Append(Percent(spell.range))
              .Append(" · Duración ").Append(spell.duration.ToString("0.0", Es)).Append(" s");
            sb.Append("\nFoco ").Append(Percent(spell.focus)).Append(" · Dispersión ").Append(Percent(spell.spread))
              .Append(" · Calidad ").Append(Percent(spell.quality));
            sb.Append("\n<color=").Append(Faded).Append(">Glifos: ").Append(string.IsNullOrEmpty(spell.sigilId) ? "—" : spell.sigilId);
            if (spell.manifestations != null)
                for (int i = 0; i < spell.manifestations.Length && i < 3; i++)
                    if (spell.manifestations[i].Strength > 0.05f) sb.Append(", ").Append(ManifestationName(spell.manifestations[i].Id));
            sb.Append("</color></size>");
            return sb.ToString();
        }

        private static string Percent(float v) => Mathf.RoundToInt(Mathf.Clamp01(v) * 100f).ToString(Es) + " %";

        /// <summary>Nombre en español de una manifestación (id del diccionario); los desconocidos salen con su id.</summary>
        public static string ManifestationName(string id)
        {
            switch (id)
            {
                case Manifestations.Aura: return "aura";
                case Manifestations.Column: return "columna";
                case Manifestations.Dispersion: return "dispersión";
                case Manifestations.Levitation: return "levitación";
                case Manifestations.Float: return "flotar";
                case Manifestations.Pull: return "succión";
                case Manifestations.Crush: return "aplastar";
                case Manifestations.Directed: return "chorro";
                case Manifestations.Convergence: return "convergencia";
                case Manifestations.Collection: return "reunir";
                case Manifestations.Billowing: return "oleaje";
                case Manifestations.Repetition: return "repetir";
                case Manifestations.Weave: return "tejer";
                case Manifestations.Cool: return "enfriar";
                case Manifestations.Empower: return "potenciar";
                case Manifestations.Entwine: return "entrelazar";
                case Manifestations.Focus: return "enfocar";
                case Manifestations.Gather: return "juntar";
                case Manifestations.Orb: return "orbe";
                default: return string.IsNullOrEmpty(id) ? "—" : id;
            }
        }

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
            for (int i = count - 1; i >= 0; i--) builder.Append("\n<size=35%> </size>\n").Append(lines[i]);
            text.text = builder.ToString();
            SpellSimulator.World.WorldTextFit.Fit(text);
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
