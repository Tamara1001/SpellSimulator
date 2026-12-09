using System.Text;
using NUnit.Framework;
using SpellSimulator.Casting;
using SpellSimulator.Compiler;
using SpellSimulator.Glyphs;
using SpellSimulator.Lab;
using UnityEngine;

namespace SpellSimulator.Tests
{
    /// <summary>lentes22: textos de las placas de las lentes de tinta (lienzo y objeto) y numeros sin allocations.</summary>
    public class InkLensTextTests
    {
        private static string Plain(StringBuilder sb) => System.Text.RegularExpressions.Regex.Replace(sb.ToString(), "<[^>]+>", "");

        [Test]
        public void NumerosConComaYCifraACifra()
        {
            var sb = new StringBuilder();
            InkLensText.AppendInt(sb, 0); sb.Append('|');
            InkLensText.AppendInt(sb, 1203); sb.Append('|');
            InkLensText.AppendInt(sb, -45); sb.Append('|');
            InkLensText.AppendDecimal(sb, 2f, 1); sb.Append('|');
            InkLensText.AppendDecimal(sb, 1.25f, 1); sb.Append('|');
            InkLensText.AppendDecimal(sb, 0.05f, 2); sb.Append('|');
            InkLensText.AppendDecimal(sb, -3.14f, 2);
            Assert.AreEqual("0|1203|-45|2,0|1,3|0,05|-3,14", sb.ToString());
        }

        [Test]
        public void MasaEnGramosKilosYEnteros()
        {
            var sb = new StringBuilder();
            InkLensText.AppendMass(sb, 0.35f); sb.Append('|');
            InkLensText.AppendMass(sb, 2f); sb.Append('|');
            InkLensText.AppendMass(sb, 150.4f); sb.Append('|');
            InkLensText.AppendMass(sb, 0f);
            Assert.AreEqual("350 g|2,0 kg|150 kg|— kg", sb.ToString());
        }

        [Test]
        public void PotenciaDeCeroACinco()
        {
            Assert.AreEqual(0, InkLensText.PowerDots(0f, 1f));
            Assert.AreEqual(1, InkLensText.PowerDots(0.05f, 1f), "un sello minimo igual muestra un punto");
            Assert.AreEqual(4, InkLensText.PowerDots(1f, 1f), "sello regular con tinta comun");
            Assert.AreEqual(5, InkLensText.PowerDots(1f, 2.5f), "la tinta poderosa llena la barra");
            Assert.AreEqual(2, InkLensText.PowerDots(0.5f, 1f));
        }

        [Test]
        public void FormaSegunElPlan()
        {
            Assert.AreEqual("estallido", InkLensText.FormName(null));
            Assert.AreEqual("chorro", InkLensText.FormName(new SpellPlan { Primitives = PlanPrimitive.Jet }));
            Assert.AreEqual("aguja", InkLensText.FormName(new SpellPlan { Primitives = PlanPrimitive.Jet | PlanPrimitive.Lance }));
            Assert.AreEqual("abanico", InkLensText.FormName(new SpellPlan { Primitives = PlanPrimitive.Fan }));
            Assert.AreEqual("orbe que flota", InkLensText.FormName(new SpellPlan { Primitives = PlanPrimitive.Hold }));
            Assert.AreEqual("succión", InkLensText.FormName(new SpellPlan { Primitives = PlanPrimitive.Intake }));
        }

        [Test]
        public void EncabezadoSegunLaFase()
        {
            Assert.AreEqual("Anillo abierto · cerralo para lanzar", InkLensText.Heading(SealPhase.Prepared, true, true));
            Assert.AreEqual("Sello leído · se lanzó", InkLensText.Heading(SealPhase.Spent, true, true));
            Assert.AreEqual("Sello ilegible", InkLensText.Heading(SealPhase.Spent, false, false));
            Assert.AreEqual("Sello armado · espera el golpe", InkLensText.Heading(SealPhase.Armed, true, false));
            StringAssert.StartsWith("Dibujando", InkLensText.Heading(SealPhase.Drawing, true, true));
        }

        [Test]
        public void LienzoDiceSigiloSignosFormaYQueSale()
        {
            var ast = new GlyphAST();
            ast.PrimarySigil = Recognition("fire", GlyphKind.Sigil, 0.92f);
            ast.Signs.Add(Recognition("column", GlyphKind.Sign, 0.9f));
            ast.Signs.Add(Recognition("column", GlyphKind.Sign, 0.88f));
            var plan = new SpellPlan { Primitives = PlanPrimitive.Jet };
            // Dos columnas a los costados apuntando al centro.
            plan.Signs.Add(new SignReading { Id = "column", At = new Vector2(-0.6f, 0f), Facing = Vector2.right });
            plan.Signs.Add(new SignReading { Id = "column", At = new Vector2(0.6f, 0f), Facing = Vector2.left });
            var spell = new SpellIR
            {
                valid = true, active = true, element = ElementType.Fire, sigilId = "fire", strength = 1f, inkPower = 1f,
                range = 0.5f, plan = plan
            };
            var sb = new StringBuilder();
            InkLensText.BuildCanvasBody(ast, spell, id => id == "fire" ? "Fuego" : id == "column" ? "Columna" : id, sb);
            string text = Plain(sb);
            StringAssert.Contains("Sigilo  Fuego 92 %", text);
            StringAssert.Contains("Elemento  fuego", text);
            StringAssert.Contains("Signos  2 × Columna (adentro) 88 %", text);
            StringAssert.Contains("Forma  chorro", text);
            StringAssert.Contains("tinta común", text);
            StringAssert.Contains("→ Chorro de fuego, alcance medio", text);
            Assert.AreEqual(6, text.Split('\n').Length, "seis renglones de cuerpo (el encabezado se suma aparte)");
        }

        [Test]
        public void LienzoIlegibleDiceElMotivo()
        {
            SpellIR spell = SpellIR.Invalid("Sigilo ambiguo", null);
            var sb = new StringBuilder();
            InkLensText.BuildCanvasBody(new GlyphAST(), spell, null, sb);
            string text = Plain(sb);
            StringAssert.Contains("Sigilo  ninguno", text);
            StringAssert.Contains("Signos  ninguno", text);
            StringAssert.Contains("→ No sale nada: Sigilo ambiguo", text);
        }

        [Test]
        public void SignosDeMasSeResumenConMas()
        {
            var ast = new GlyphAST();
            ast.Signs.Add(Recognition("column", GlyphKind.Sign, 0.9f));
            ast.Signs.Add(Recognition("pull", GlyphKind.Sign, 0.8f));
            ast.Signs.Add(Recognition("orb", GlyphKind.Sign, 0.7f));
            ast.Signs.Add(Recognition("focus", GlyphKind.Sign, 0.7f));
            var unknown = Recognition("crush", GlyphKind.Sign, 0.3f);
            unknown.Recognized = false;
            ast.Signs.Add(unknown);
            var sb = new StringBuilder();
            InkLensText.BuildCanvasBody(ast, SpellIR.Invalid("x", null), null, sb);
            StringAssert.Contains("Signos  column 90 % · pull 80 % +2", Plain(sb));
        }

        [Test]
        public void ObjetoDiceMasaYPocosDatos()
        {
            var facts = new InkLensObjectFacts
            {
                Name = "Caja", HasMass = true, Mass = 2f, HasMaterial = true, Material = "madera", Flammable = true, Wetness = 0.4f,
                Inscribable = true
            };
            var sb = new StringBuilder();
            InkLensText.BuildObject(facts, sb);
            Assert.AreEqual("Caja · 2,0 kg\nmadera · arde · mojado 40 % · se puede escribir", Plain(sb));

            facts.Burning = true; facts.BurnProgress = 0.6f; facts.InkSource = true;
            InkLensText.BuildObject(facts, sb);
            Assert.AreEqual("Caja · 2,0 kg\nmadera · ardiendo 60 % · mojado 40 % · se puede escribir", Plain(sb),
                "como mucho cuatro datos");
        }

        [Test]
        public void ObjetoSinMaterialNoDiceSiArde()
        {
            var facts = new InkLensObjectFacts { Name = "Tintero", InkSource = true };
            var sb = new StringBuilder();
            InkLensText.BuildObject(facts, sb);
            Assert.AreEqual("Tintero\ntintero: recarga tinta", Plain(sb));
        }

        [Test]
        public void LaClaveCambiaSoloConLoQueSeVe()
        {
            var a = new InkLensObjectFacts { HasMass = true, Mass = 2f, HasMaterial = true, Wetness = 0.401f };
            var b = a; b.Wetness = 0.404f;
            Assert.AreEqual(InkLensText.ObjectKey(a), InkLensText.ObjectKey(b), "40 % y 40 %");
            b.Wetness = 0.5f;
            Assert.AreNotEqual(InkLensText.ObjectKey(a), InkLensText.ObjectKey(b));
            b = a; b.Burning = true;
            Assert.AreNotEqual(InkLensText.ObjectKey(a), InkLensText.ObjectKey(b));
        }

        private static GlyphRecognition Recognition(string id, GlyphKind kind, float confidence)
            => new GlyphRecognition { Entry = new GlyphEntry { Id = id, DisplayName = id, Kind = kind }, Confidence = confidence, Recognized = true };
    }
}
