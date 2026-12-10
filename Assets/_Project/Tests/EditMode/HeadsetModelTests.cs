using System.Collections.Generic;
using NUnit.Framework;
using SpellSimulator.Player;
using SpellSimulator.Rendering;

namespace SpellSimulator.Tests
{
    /// <summary>quest2_27: qué visor es, el preset del primer arranque en Quest 2 y la fila «Frecuencia» con lo que ofrece el visor.</summary>
    public class HeadsetModelTests
    {
        [TestCase("Oculus Quest 2", HeadsetKind.Quest2)]
        [TestCase("Meta Quest 2", HeadsetKind.Quest2)]
        [TestCase("Oculus Quest2", HeadsetKind.Quest2)]
        [TestCase("Oculus Quest Pro", HeadsetKind.QuestPro)]
        [TestCase("Meta Quest Pro", HeadsetKind.QuestPro)]
        [TestCase("Oculus Quest 3", HeadsetKind.Quest3)]
        [TestCase("Meta Quest 3", HeadsetKind.Quest3)]
        [TestCase("Oculus Quest 3S", HeadsetKind.Quest3S)]
        [TestCase("Meta Quest 3s", HeadsetKind.Quest3S)]
        [TestCase("Oculus Quest", HeadsetKind.Quest1)]
        [TestCase("hollywood", HeadsetKind.Quest2)]
        [TestCase("seacliff", HeadsetKind.QuestPro)]
        [TestCase("eureka", HeadsetKind.Quest3)]
        [TestCase("panther", HeadsetKind.Quest3S)]
        [TestCase("Valve Index", HeadsetKind.Unknown)]
        [TestCase("Questionable PC", HeadsetKind.Unknown)]
        [TestCase("", HeadsetKind.Unknown)]
        [TestCase(null, HeadsetKind.Unknown)]
        public void Nombre_DaElVisor(string name, HeadsetKind expected)
        {
            Assert.AreEqual(expected, HeadsetModel.FromName(name));
        }

        [Test]
        public void QuestASecas_LoDesempataLaGpu()
        {
            Assert.AreEqual(HeadsetKind.Quest2, HeadsetModel.Detect("Oculus Quest", null, "Adreno (TM) 650"));
            Assert.AreEqual(HeadsetKind.Quest1, HeadsetModel.Detect("Oculus Quest", null, "Adreno (TM) 540"));
            Assert.AreEqual(HeadsetKind.Quest1, HeadsetModel.Detect("Oculus Quest", "", ""));
        }

        [Test]
        public void ElNombreDeLaCabeza_CorrigeUnModeloViejo()
        {
            Assert.AreEqual(HeadsetKind.Quest2, HeadsetModel.Detect("Oculus Quest", "Oculus Quest2", "Adreno (TM) 740"));
            Assert.AreEqual(HeadsetKind.Quest3, HeadsetModel.Detect("Meta Quest 3", "Oculus Quest2", null), "el modelo de Android manda");
            Assert.AreEqual(HeadsetKind.Quest3S, HeadsetModel.Detect(null, "Meta Quest 3S", null));
        }

        [Test]
        public void SinPistas_EsDesconocidoYNoCambiaNada()
        {
            Assert.AreEqual(HeadsetKind.Unknown, HeadsetModel.Detect("PC de escritorio", null, "NVIDIA GeForce GTX 1060"));
            Assert.AreEqual(HeadsetKind.Unknown, HeadsetModel.Detect(null, null, null));
            Assert.AreEqual(HeadsetKind.Unknown, HeadsetModel.Detect(null, null, "Adreno (TM) 650"), "la GPU sola no alcanza");
            Assert.AreEqual(1, HeadsetModel.FirstRunPreset(true, HeadsetKind.Unknown, 1));
        }

        [Test]
        public void Quest2_ArrancaEnBajo_ConFoveatedAltoY72Hz()
        {
            Assert.AreEqual(GraphicsOptions.PresetLow, HeadsetModel.FirstRunPreset(true, HeadsetKind.Quest2, 1));
            Assert.AreEqual(GraphicsOptions.PresetLow, HeadsetModel.FirstRunPreset(true, HeadsetKind.Quest1, 1));
            Assert.AreEqual(1, HeadsetModel.FirstRunPreset(true, HeadsetKind.Quest3, 1));
            Assert.AreEqual(1, HeadsetModel.FirstRunPreset(true, HeadsetKind.Quest3S, 1));
            Assert.AreEqual(2, HeadsetModel.FirstRunPreset(false, HeadsetKind.Quest2, 2), "fuera del visor no cuenta");

            GraphicsProfile low = GraphicsOptions.Resolve(GraphicsPlatform.Vr, GraphicsOptions.PresetLow, new int[GraphicsOptions.SettingCount].Fill(GraphicsOptions.Auto));
            Assert.AreEqual(72f, low.RefreshRate);
            Assert.AreEqual(1f, low.Foveation, 1e-4f, "foveated Alto");
        }

        [Test]
        public void LoGuardado_NoSePisa()
        {
            // SanitizePreset respeta un preset guardado aunque el del primer arranque sea Bajo.
            Assert.AreEqual(2, GraphicsOptions.SanitizePreset(2, GraphicsPlatform.Vr, HeadsetModel.FirstRunPreset(true, HeadsetKind.Quest2, 1)));
            Assert.AreEqual(0, GraphicsOptions.SanitizePreset(-1, GraphicsPlatform.Vr, HeadsetModel.FirstRunPreset(true, HeadsetKind.Quest2, 1)));
        }

        [Test]
        public void SeguimientoDeOjos_SoloQuestPro()
        {
            Assert.IsTrue(HeadsetModel.HasEyeTracking(HeadsetKind.QuestPro));
            Assert.IsFalse(HeadsetModel.HasEyeTracking(HeadsetKind.Quest2));
            Assert.IsFalse(HeadsetModel.HasEyeTracking(HeadsetKind.Quest3));
            Assert.IsFalse(HeadsetModel.MayHaveEyeTracking(HeadsetKind.Quest2));
            Assert.IsTrue(HeadsetModel.MayHaveEyeTracking(HeadsetKind.Unknown));
            Assert.IsFalse(HeadsetModel.HasColorPassthrough(HeadsetKind.Quest2));
            Assert.IsTrue(HeadsetModel.HasColorPassthrough(HeadsetKind.Quest3S));
        }

        [Test]
        public void Frecuencia_SoloLasQueOfreceElVisor()
        {
            var quest2 = new List<float> { 60f, 72f, 80f, 90f };          // 120 Hz apagado en los ajustes del visor
            var quest1 = new List<float> { 72f };
            var none = new List<float>();

            Assert.AreEqual(3, GraphicsOptions.SupportedRefreshCount(quest2));
            Assert.AreEqual(1, GraphicsOptions.SupportedRefreshCount(quest1));
            Assert.AreEqual(4, GraphicsOptions.SupportedRefreshCount(none), "sin lista: no se sabe, se ofrecen todas");

            // 72 → 80 → 90 → (saltea 120) → 72.
            Assert.AreEqual(1, GraphicsOptions.StepRefresh(0, 1, quest2));
            Assert.AreEqual(2, GraphicsOptions.StepRefresh(1, 1, quest2));
            Assert.AreEqual(0, GraphicsOptions.StepRefresh(2, 1, quest2));
            Assert.AreEqual(2, GraphicsOptions.StepRefresh(0, -1, quest2));
            Assert.AreEqual(0, GraphicsOptions.StepRefresh(0, 1, quest1), "una sola: se queda");

            Assert.AreEqual(2, GraphicsOptions.NearestSupportedRefreshOption(3, quest2), "120 sin ofrecer se muestra como 90");
            Assert.AreEqual(0, GraphicsOptions.NearestSupportedRefreshOption(2, quest1));
            Assert.AreEqual(1, GraphicsOptions.NearestSupportedRefreshOption(1, quest2));
        }
    }

    internal static class ArrayFillExtension
    {
        public static int[] Fill(this int[] a, int value)
        {
            for (int i = 0; i < a.Length; i++) a[i] = value;
            return a;
        }
    }
}
