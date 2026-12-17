using NUnit.Framework;
using SpellSimulator.Rendering;

namespace SpellSimulator.Tests
{
    /// <summary>spacewarp (KI-253): reglas de Application SpaceWarp y su fila en Ajustes → Rendimiento.</summary>
    public class AppSpaceWarpTests
    {
        private static int[] AllAuto()
        {
            var c = new int[GraphicsOptions.SettingCount];
            for (int i = 0; i < c.Length; i++) c[i] = GraphicsOptions.Auto;
            return c;
        }

        [Test]
        public void Corre_SoloConSoporteYPedidoYSinSuspenderNiCorte()
        {
            Assert.IsTrue(AppSpaceWarpMath.ShouldRun(true, true, 0, 0));
            Assert.IsFalse(AppSpaceWarpMath.ShouldRun(false, true, 0, 0), "sin soporte");
            Assert.IsFalse(AppSpaceWarpMath.ShouldRun(true, false, 0, 0), "el ajuste en No");
            Assert.IsFalse(AppSpaceWarpMath.ShouldRun(true, true, 1, 0), "suspendido");
            Assert.IsFalse(AppSpaceWarpMath.ShouldRun(true, true, 0, 1), "corte de cámara");
        }

        [Test]
        public void Corte_DuraDosCuadrosYNoBajaDeCero()
        {
            int left = AppSpaceWarpMath.CutFrames;
            Assert.AreEqual(2, left);
            left = AppSpaceWarpMath.Tick(left);
            Assert.IsFalse(AppSpaceWarpMath.ShouldRun(true, true, 0, left));
            left = AppSpaceWarpMath.Tick(left);
            Assert.IsTrue(AppSpaceWarpMath.ShouldRun(true, true, 0, left));
            Assert.AreEqual(0, AppSpaceWarpMath.Tick(0));
        }

        [Test]
        public void Ritmo_LaMitadDeLaFrecuencia()
        {
            Assert.AreEqual(36f, AppSpaceWarpMath.RenderRate(72f, true), 1e-4f);
            Assert.AreEqual(45f, AppSpaceWarpMath.RenderRate(90f, true), 1e-4f);
            Assert.AreEqual(72f, AppSpaceWarpMath.RenderRate(72f, false), 1e-4f);
        }

        [Test]
        public void Fila_SoloEnElVisorPrendidaEnBajoYMedio()
        {
            Assert.IsTrue(GraphicsOptions.Visible(GraphicsSetting.SpaceWarp, GraphicsPlatform.Vr));
            Assert.IsFalse(GraphicsOptions.Visible(GraphicsSetting.SpaceWarp, GraphicsPlatform.Pc));
            Assert.IsFalse(GraphicsOptions.Visible(GraphicsSetting.SpaceWarp, GraphicsPlatform.WebGL));
            Assert.AreEqual(2, GraphicsOptions.Count(GraphicsSetting.SpaceWarp, GraphicsPlatform.Vr));
            Assert.AreEqual("Sí", GraphicsOptions.Label(GraphicsSetting.SpaceWarp, GraphicsPlatform.Vr, 1));
            Assert.AreEqual("SpaceWarp", GraphicsOptions.RowName(GraphicsSetting.SpaceWarp, GraphicsPlatform.Vr));

            Assert.IsTrue(GraphicsOptions.Resolve(GraphicsPlatform.Vr, GraphicsOptions.PresetLow, AllAuto()).SpaceWarp);
            Assert.IsTrue(GraphicsOptions.Resolve(GraphicsPlatform.Vr, GraphicsOptions.PresetMedium, AllAuto()).SpaceWarp);
            Assert.IsFalse(GraphicsOptions.Resolve(GraphicsPlatform.Vr, GraphicsOptions.PresetHigh, AllAuto()).SpaceWarp);
            Assert.IsFalse(GraphicsOptions.Resolve(GraphicsPlatform.Pc, GraphicsOptions.PresetLow, AllAuto()).SpaceWarp);
            Assert.IsFalse(GraphicsOptions.Resolve(GraphicsPlatform.WebGL, GraphicsOptions.PresetLow, AllAuto()).SpaceWarp);
        }

        [Test]
        public void Fila_ElegidaASueltasYPersonalizado()
        {
            int[] c = AllAuto();
            c[(int)GraphicsSetting.SpaceWarp] = 0;
            Assert.IsFalse(GraphicsOptions.Resolve(GraphicsPlatform.Vr, GraphicsOptions.PresetMedium, c).SpaceWarp);
            Assert.IsTrue(GraphicsOptions.IsCustom(GraphicsPlatform.Vr, GraphicsOptions.PresetMedium, c));
            c[(int)GraphicsSetting.SpaceWarp] = 1;
            Assert.IsTrue(GraphicsOptions.Resolve(GraphicsPlatform.Vr, GraphicsOptions.PresetHigh, c).SpaceWarp);
            // En PC la elección guardada no cuenta (la fila no existe).
            Assert.IsFalse(GraphicsOptions.Resolve(GraphicsPlatform.Pc, GraphicsOptions.PresetHigh, c).SpaceWarp);
            Assert.IsFalse(GraphicsOptions.IsCustom(GraphicsPlatform.Pc, GraphicsOptions.PresetHigh, c));
        }

        [Test]
        public void Bench_LosCasosViejosVanSinSpaceWarp()
        {
            int preset = 0;
            int[] c = new int[GraphicsOptions.SettingCount];
            GraphicsBench.Parse("preset=1,SpaceWarp=0", ref preset, c);
            Assert.AreEqual(1, preset);
            Assert.AreEqual(0, c[(int)GraphicsSetting.SpaceWarp]);
        }
    }
}
