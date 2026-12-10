using System;
using System.Text;
using UnityEngine;
using SpellSimulator.Casting;
using SpellSimulator.Compiler;
using SpellSimulator.Glyphs;

namespace SpellSimulator.Lab
{
    /// <summary>Lo que las lentes dicen de un objeto mirado (lentes22). Lo arma <see cref="InkLensObjectReadout"/> al cambiar de objetivo.</summary>
    public struct InkLensObjectFacts
    {
        /// <summary>Nombre visible (IHudInfo o el nombre del objeto ya limpio). Nunca null al armar el texto.</summary>
        public string Name;
        public bool HasMass;
        public float Mass;
        /// <summary>Tiene perfil de material (ElementReactive): solo entonces se dice si arde.</summary>
        public bool HasMaterial;
        /// <summary>Nombre del material en minusculas («madera»); null o vacio = no se dice.</summary>
        public string Material;
        public bool Flammable;
        public bool Burning;
        /// <summary>0..1, cuanto se consumio ardiendo.</summary>
        public float BurnProgress;
        /// <summary>0..1.</summary>
        public float Wetness;
        public bool Broken;
        /// <summary>Tiene un lienzo (DrawingCanvas): se puede escribir encima.</summary>
        public bool Inscribable;
        /// <summary>Se puede recargar tinta de el (IInkSource).</summary>
        public bool InkSource;
        /// <summary>Su sello no se lanza al cerrar sino con un golpe o presion (ISealTrigger).</summary>
        public bool SealTrigger;
        /// <summary>Materia de un elemento (IElementMatter); None = no se dice.</summary>
        public ElementType Matter;
    }

    /// <summary>
    /// Textos de las lentes de tinta (lentes22): la placa de cada lienzo leido y la del objeto mirado. Logica pura: escribe en el
    /// StringBuilder que le pasan, sin crear strings (los numeros se escriben cifra a cifra, con coma decimal), asi que se puede
    /// llamar desde LateUpdate. Las cadenas de nombres (glifos, material) se resuelven antes, en el evento.
    /// </summary>
    public static class InkLensText
    {
        public const string LabelColor = "#D9B98A", AccentColor = "#FFB347", DimColor = "#5A4632", GoodColor = "#9FE39F", BadColor = "#FF9A86";

        /// <summary>Puntos de la barra de potencia.</summary>
        public const int PowerDotCount = 5;
        /// <summary>Tipos de signo que se nombran; el resto va como «+N».</summary>
        public const int MaxSignKinds = 2;
        /// <summary>Datos de la segunda linea del objeto.</summary>
        public const int MaxObjectFacts = 4;

        private const string Dot = "•";

        // ------------------------------------------------------------------ encabezado de lienzo

        /// <summary>
        /// Encabezado de la placa segun la fase del sello y la ultima lectura. Cadenas constantes: se puede llamar por cuadro.
        /// </summary>
        public static string Heading(SealPhase phase, bool valid, bool active)
        {
            switch (phase)
            {
                case SealPhase.Drawing: return "Dibujando… · última lectura";
                case SealPhase.Prepared: return "Anillo abierto · cerralo para lanzar";
                case SealPhase.Armed: return "Sello armado · espera el golpe";
                case SealPhase.Charging: return "Sello leído · cargando…";
            }
            if (!valid) return "Sello ilegible";
            return active ? "Sello leído · se lanzó" : "Sello leído · no se lanzó";
        }

        /// <summary>Color del encabezado: verde si la ultima lectura sale, rojizo si es ilegible, crema si esta en curso.</summary>
        public static string HeadingColor(SealPhase phase, bool valid)
        {
            if (phase == SealPhase.Drawing || phase == SealPhase.Prepared) return "#FFE8B8";
            return valid ? GoodColor : BadColor;
        }

        /// <summary>
        /// lentes26: encabezado de un lienzo leido sin lanzar (atril, papel del laboratorio, lienzo de tutorial): dice si saldria algo al lanzarlo.
        /// </summary>
        public static string PreviewHeading(bool valid, bool active)
        {
            if (!valid) return "Lectura sin lanzar · ilegible";
            return active ? "Lectura sin lanzar · saldría" : "Lectura sin lanzar · no saldría";
        }

        /// <summary>Encabezado + cuerpo ya armado. Limpia <paramref name="sb"/>. <paramref name="nested"/> &gt; 1 = sello compuesto.</summary>
        public static void ComposeCanvas(StringBuilder sb, SealPhase phase, bool valid, bool active, int nested, string body)
            => ComposeCanvas(sb, phase, valid, active, nested, body, false);

        /// <summary>
        /// Como el de arriba; con <paramref name="preview"/> (lentes26) la lectura es de un lienzo sin lanzar y el encabezado es
        /// <see cref="PreviewHeading"/> en vez del de la fase del sello.
        /// </summary>
        public static void ComposeCanvas(StringBuilder sb, SealPhase phase, bool valid, bool active, int nested, string body, bool preview)
        {
            if (sb == null) return;
            sb.Clear();
            string heading = preview ? PreviewHeading(valid, active) : Heading(phase, valid, active);
            string color = preview ? (valid ? GoodColor : BadColor) : HeadingColor(phase, valid);
            sb.Append("<b><color=").Append(color).Append('>').Append(heading).Append("</color></b>");
            if (nested > 1) { sb.Append("  <color=").Append(LabelColor).Append(">("); AppendInt(sb, nested); sb.Append(" círculos)</color>"); }
            if (!string.IsNullOrEmpty(body)) sb.Append('\n').Append(body);
        }

        // ------------------------------------------------------------------ cuerpo de lienzo

        /// <summary>
        /// Cuerpo de la placa de un lienzo: sigilo, elemento, signos, forma, potencia y que sale. Limpia <paramref name="sb"/>.
        /// <paramref name="nameOf"/> traduce ids de glifo a nombres (GlyphLore); null = el id. Se llama en el evento de lectura.
        /// </summary>
        public static void BuildCanvasBody(GlyphAST ast, in SpellIR spell, Func<string, string> nameOf, StringBuilder sb)
        {
            if (sb == null) return;
            sb.Clear();

            // Sigilo
            Label(sb, "Sigilo");
            GlyphRecognition sigil = ast != null ? ast.PrimarySigil : null;
            string sigilId = sigil != null && sigil.Entry != null ? sigil.Entry.Id : spell.sigilId;
            if (string.IsNullOrEmpty(sigilId)) sb.Append("ninguno");
            else
            {
                sb.Append(Name(sigilId, nameOf));
                float confidence = sigil != null ? sigil.Confidence : spell.elementConfidence;
                sb.Append(' ');
                AppendPercent(sb, confidence, confidence >= 0.6f ? AccentColor : BadColor);
            }

            // Elemento
            sb.Append('\n');
            Label(sb, "Elemento");
            sb.Append(ElementName(spell.element));

            // Signos
            sb.Append('\n');
            Label(sb, "Signos");
            AppendSigns(sb, ast, spell.plan, nameOf);

            // Forma
            sb.Append('\n');
            Label(sb, "Forma");
            if (!spell.valid) sb.Append("—");
            else
            {
                sb.Append(FormName(spell.plan));
                if (spell.plan != null && spell.plan.Focus > 1.05f) { sb.Append(" · enfoque "); AppendDecimal(sb, spell.plan.Focus, 1); }
                if (spell.plan != null && spell.plan.Leak) sb.Append(" · fuga lenta");
            }

            // Potencia
            sb.Append('\n');
            Label(sb, "Potencia");
            AppendDots(sb, spell.valid ? PowerDots(spell.strength, spell.inkPower) : 0);
            sb.Append("  ").Append(InkName(spell.inkPower, spell.waterproof));

            // Que sale
            sb.Append("\n<b>→ ");
            if (spell.valid)
            {
                string form = FormName(spell.plan);
                sb.Append(char.ToUpperInvariant(form[0])).Append(form, 1, form.Length - 1);
                if (spell.element != ElementType.None) sb.Append(" de ").Append(ElementName(spell.element));
                sb.Append(", alcance ").Append(RangeName(spell.range));
            }
            else
            {
                sb.Append("No sale nada");
                if (!string.IsNullOrEmpty(spell.status)) sb.Append(": ").Append(spell.status);
            }
            sb.Append("</b>");
        }

        /// <summary>Signos reconocidos agrupados por id: «2 × Columna (adentro) 88 %», hasta <see cref="MaxSignKinds"/> tipos y «+N».</summary>
        private static void AppendSigns(StringBuilder sb, GlyphAST ast, SpellPlan plan, Func<string, string> nameOf)
        {
            int kinds = 0, extra = 0;
            if (ast != null)
            {
                for (int i = 0; i < ast.Signs.Count; i++)
                {
                    GlyphRecognition sign = ast.Signs[i];
                    if (!IsCountable(sign) || FirstIndexOf(ast, sign.Entry.Id) != i) continue;
                    if (kinds == MaxSignKinds) { extra++; continue; }
                    int count = 0; float minConfidence = 1f;
                    for (int k = i; k < ast.Signs.Count; k++)
                    {
                        GlyphRecognition other = ast.Signs[k];
                        if (!IsCountable(other) || other.Entry.Id != sign.Entry.Id) continue;
                        count++;
                        if (other.Confidence < minConfidence) minConfidence = other.Confidence;
                    }
                    if (kinds > 0) sb.Append(" · ");
                    if (count > 1) { AppendInt(sb, count); sb.Append(" × "); }
                    sb.Append(Name(sign.Entry.Id, nameOf));
                    int inward = 0, outward = 0;
                    CountFacing(plan, sign.Entry.Id, ref inward, ref outward);
                    if (inward > 0 && outward == 0) sb.Append(" (adentro)");
                    else if (outward > 0 && inward == 0) sb.Append(" (afuera)");
                    sb.Append(' ');
                    AppendPercent(sb, minConfidence, minConfidence >= 0.6f ? AccentColor : BadColor);
                    kinds++;
                }
            }
            if (kinds == 0) sb.Append("ninguno");
            if (extra > 0) { sb.Append(" +"); AppendInt(sb, extra); }
        }

        private static bool IsCountable(GlyphRecognition sign) => sign != null && sign.Recognized && sign.Entry != null && !string.IsNullOrEmpty(sign.Entry.Id);

        private static int FirstIndexOf(GlyphAST ast, string id)
        {
            for (int i = 0; i < ast.Signs.Count; i++) if (IsCountable(ast.Signs[i]) && ast.Signs[i].Entry.Id == id) return i;
            return -1;
        }

        /// <summary>Cuantos signos de ese id apuntan hacia el centro del sello y cuantos hacia afuera (los de orientacion dudosa no cuentan).</summary>
        public static void CountFacing(SpellPlan plan, string id, ref int inward, ref int outward)
        {
            if (plan == null) return;
            for (int i = 0; i < plan.Signs.Count; i++)
            {
                SignReading s = plan.Signs[i];
                if (s.Id != id || s.At.sqrMagnitude < 1e-6f || s.Facing.sqrMagnitude < 1e-6f) continue;
                float toCenter = Vector2.Dot(s.Facing.normalized, -s.At.normalized);
                if (toCenter > 0.3f) inward++;
                else if (toCenter < -0.3f) outward++;
            }
        }

        // ------------------------------------------------------------------ nombres

        /// <summary>Forma principal del plan en español (minusculas). Plan nulo = «estallido».</summary>
        public static string FormName(SpellPlan plan)
        {
            if (plan == null) return "estallido";
            if (plan.Has(PlanPrimitive.Lance)) return "aguja";
            if (plan.Has(PlanPrimitive.Thunderhead)) return "nube de lluvia";
            if (plan.Has(PlanPrimitive.Jet)) return plan.Has(PlanPrimitive.Vortex) ? "chorro en remolino" : "chorro";
            if (plan.Has(PlanPrimitive.Spray)) return "lluvia de arcos";
            if (plan.Has(PlanPrimitive.Fan)) return "abanico";
            if (plan.Has(PlanPrimitive.Whirlpool)) return "remolino que traga";
            if (plan.Has(PlanPrimitive.Vortex)) return "vórtice";
            if (plan.Has(PlanPrimitive.Hold)) return "orbe que flota";
            if (plan.Has(PlanPrimitive.Intake)) return "succión";
            if (plan.Orb > 0f) return "esfera";
            return "estallido";
        }

        public static string ElementName(ElementType element)
        {
            switch (element)
            {
                case ElementType.Fire: return "fuego";
                case ElementType.Water: return "agua";
                case ElementType.Wind: return "viento";
                case ElementType.Earth: return "tierra";
                case ElementType.Light: return "luz";
                default: return "ninguno";
            }
        }

        /// <summary>Alcance 0..1 en palabras.</summary>
        public static string RangeName(float range) => range < 0.34f ? "corto" : range < 0.67f ? "medio" : "largo";

        public static string InkName(float inkPower, bool waterproof)
            => waterproof ? "tinta resistente" : inkPower > 1.5f ? "tinta poderosa" : "tinta común";

        /// <summary>
        /// Puntos de potencia (0..5): la fuerza del dibujo (0..1, por tamano) por la tinta (1 comun, 2,5 poderosa). Un sello regular
        /// con tinta comun da 4; la tinta poderosa llena la barra.
        /// </summary>
        public static int PowerDots(float strength, float inkPower)
        {
            float power = Mathf.Clamp01(strength) * Mathf.Max(0f, inkPower);
            if (!(power > 0f)) return 0;
            return Mathf.Clamp(Mathf.RoundToInt(power * 4f), 1, PowerDotCount);
        }

        // ------------------------------------------------------------------ objeto

        /// <summary>
        /// Placa del objeto: «Nombre · 2,0 kg» y una segunda linea con hasta <see cref="MaxObjectFacts"/> datos (material, si arde, humedad,
        /// roto, se puede escribir, tintero, disparador, materia). Sin datos, solo el nombre. Limpia <paramref name="sb"/>.
        /// </summary>
        public static void BuildObject(in InkLensObjectFacts f, StringBuilder sb)
        {
            if (sb == null) return;
            sb.Clear();
            sb.Append("<b>").Append(string.IsNullOrEmpty(f.Name) ? "Objeto" : f.Name).Append("</b>");
            if (f.HasMass) { sb.Append(" · "); AppendMass(sb, f.Mass); }

            int facts = 0;
            if (!string.IsNullOrEmpty(f.Material)) Fact(sb, ref facts, f.Material, null);
            if (f.HasMaterial)
            {
                if (f.Burning)
                {
                    if (facts < MaxObjectFacts)
                    {
                        Separator(sb, ref facts);
                        sb.Append("<color=").Append(AccentColor).Append(">ardiendo ");
                        AppendInt(sb, Mathf.RoundToInt(Mathf.Clamp01(f.BurnProgress) * 100f));
                        sb.Append(" %</color>");
                    }
                }
                else Fact(sb, ref facts, f.Flammable ? "arde" : "no arde", f.Flammable ? AccentColor : null);
                if (f.Wetness >= 0.05f && facts < MaxObjectFacts)
                {
                    Separator(sb, ref facts);
                    sb.Append("<color=#9AD0FF>mojado ");
                    AppendInt(sb, Mathf.RoundToInt(Mathf.Clamp01(f.Wetness) * 100f));
                    sb.Append(" %</color>");
                }
            }
            if (f.Broken) Fact(sb, ref facts, "roto", BadColor);
            if (f.Inscribable) Fact(sb, ref facts, "se puede escribir", GoodColor);
            if (f.InkSource) Fact(sb, ref facts, "tintero: recarga tinta", null);
            if (f.SealTrigger) Fact(sb, ref facts, "su sello se lanza con un golpe", null);
            if (f.Matter != ElementType.None && !f.Burning)
            {
                if (facts < MaxObjectFacts) { Separator(sb, ref facts); sb.Append("materia de ").Append(ElementName(f.Matter)); }
            }
        }

        /// <summary>
        /// Clave de lo que se ve de un objeto (redondeado a lo que muestra el texto): si no cambia, no hace falta rearmar la placa.
        /// </summary>
        public static int ObjectKey(in InkLensObjectFacts f)
        {
            unchecked
            {
                int key = f.HasMass ? Mathf.RoundToInt(f.Mass * 10f) : -1;
                key = key * 31 + (f.Burning ? Mathf.RoundToInt(Mathf.Clamp01(f.BurnProgress) * 100f) + 1 : 0);
                key = key * 31 + (f.Wetness >= 0.05f ? Mathf.RoundToInt(Mathf.Clamp01(f.Wetness) * 100f) + 1 : 0);
                key = key * 31 + (f.Flammable ? 1 : 0) + (f.Broken ? 2 : 0) + (f.Inscribable ? 4 : 0) + (f.InkSource ? 8 : 0) + (f.SealTrigger ? 16 : 0)
                      + (f.HasMaterial ? 32 : 0);
                key = key * 31 + (int)f.Matter;
                return key;
            }
        }

        private static void Fact(StringBuilder sb, ref int facts, string text, string color)
        {
            if (facts >= MaxObjectFacts) return;
            Separator(sb, ref facts);
            if (color != null) sb.Append("<color=").Append(color).Append('>').Append(text).Append("</color>");
            else sb.Append(text);
        }

        private static void Separator(StringBuilder sb, ref int facts)
        {
            sb.Append(facts == 0 ? "\n" : " · ");
            facts++;
        }

        // ------------------------------------------------------------------ numeros sin allocations

        /// <summary>Masa: «2,0 kg» (una decimal), «150 kg» desde 100 kg, «350 g» por debajo de 1 kg.</summary>
        public static void AppendMass(StringBuilder sb, float kg)
        {
            if (!(kg > 0f)) { sb.Append("— kg"); return; }
            if (kg < 1f) { AppendInt(sb, Mathf.RoundToInt(kg * 1000f)); sb.Append(" g"); return; }
            if (kg >= 100f) AppendInt(sb, Mathf.RoundToInt(kg));
            else AppendDecimal(sb, kg, 1);
            sb.Append(" kg");
        }

        /// <summary>«92 %» en el color dado.</summary>
        public static void AppendPercent(StringBuilder sb, float fraction, string color)
        {
            sb.Append("<color=").Append(color).Append('>');
            AppendInt(sb, Mathf.RoundToInt(Mathf.Clamp01(fraction) * 100f));
            sb.Append(" %</color>");
        }

        /// <summary>Barra de <see cref="PowerDotCount"/> puntos: los llenos en ambar, el resto apagados.</summary>
        public static void AppendDots(StringBuilder sb, int filled)
        {
            filled = Mathf.Clamp(filled, 0, PowerDotCount);
            if (filled > 0) { sb.Append("<color=").Append(AccentColor).Append('>'); for (int i = 0; i < filled; i++) sb.Append(Dot); sb.Append("</color>"); }
            if (filled < PowerDotCount) { sb.Append("<color=").Append(DimColor).Append('>'); for (int i = filled; i < PowerDotCount; i++) sb.Append(Dot); sb.Append("</color>"); }
        }

        /// <summary>Entero en decimal, cifra a cifra (StringBuilder.Append(int) crea un string en Mono/IL2CPP).</summary>
        public static void AppendInt(StringBuilder sb, int value)
        {
            if (value < 0) { sb.Append('-'); value = value == int.MinValue ? int.MaxValue : -value; }
            if (value == 0) { sb.Append('0'); return; }
            int divisor = 1;
            while (value / divisor >= 10) divisor *= 10;
            while (divisor > 0) { sb.Append((char)('0' + value / divisor % 10)); divisor /= 10; }
        }

        /// <summary>Numero con <paramref name="decimals"/> decimales (0..3) y coma decimal.</summary>
        public static void AppendDecimal(StringBuilder sb, float value, int decimals)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) { sb.Append('—'); return; }
            decimals = Mathf.Clamp(decimals, 0, 3);
            int scale = decimals == 0 ? 1 : decimals == 1 ? 10 : decimals == 2 ? 100 : 1000;
            long scaled = (long)Math.Round((double)value * scale, MidpointRounding.AwayFromZero);
            if (scaled < 0) { sb.Append('-'); scaled = -scaled; }
            AppendInt(sb, (int)Math.Min(scaled / scale, int.MaxValue));
            if (decimals == 0) return;
            sb.Append(',');
            int fraction = (int)(scaled % scale);
            for (int d = scale / 10; d > 0; d /= 10) { sb.Append((char)('0' + fraction / d % 10)); }
        }

        private static void Label(StringBuilder sb, string label) => sb.Append("<color=").Append(LabelColor).Append('>').Append(label).Append("</color>  ");

        private static string Name(string id, Func<string, string> nameOf)
        {
            string name = nameOf != null ? nameOf(id) : null;
            return string.IsNullOrEmpty(name) ? id : name;
        }
    }
}
