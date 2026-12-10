using System.Collections.Generic;
using NUnit.Framework;
using SpellSimulator.Player;
using SpellSimulator.Rendering;

namespace SpellSimulator.Tests
{
    /// <summary>rendimiento26: presets Bajo/Medio/Alto/Ultra, «Personalizado», migración, grupos de la hoja y ajustes nuevos.</summary>
    public class PerformancePresetsTests
    {
        private const int A = GraphicsOptions.Auto;
        private static readonly GraphicsPlatform[] Platforms = { GraphicsPlatform.Pc, GraphicsPlatform.Vr, GraphicsPlatform.WebGL };

        private static int[] AllAuto()
        {
            var c = new int[GraphicsOptions.SettingCount];
            for (int i = 0; i < c.Length; i++) c[i] = A;
            return c;
        }

        [Test]
        public void Ultra_SoloEnPc()
        {
            Assert.AreEqual(4, GraphicsOptions.PresetCount(GraphicsPlatform.Pc));
            Assert.AreEqual(3, GraphicsOptions.PresetCount(GraphicsPlatform.Vr));
            Assert.AreEqual(3, GraphicsOptions.PresetCount(GraphicsPlatform.WebGL));
            Assert.AreEqual(GraphicsOptions.PresetHigh, GraphicsOptions.ClampPreset(GraphicsOptions.PresetUltra, GraphicsPlatform.Vr));
            Assert.AreEqual(GraphicsQualityLevel.High, GraphicsOptions.LevelOf(GraphicsOptions.PresetUltra));
            Assert.AreEqual("Ultra", GraphicsOptions.PresetLabel(GraphicsOptions.PresetUltra));
        }

        [Test]
        public void Ultra_EsAltoConSombrasA80YMsaa8()
        {
            var high = GraphicsOptions.Resolve(GraphicsPlatform.Pc, GraphicsOptions.PresetHigh, AllAuto());
            var ultra = GraphicsOptions.Resolve(GraphicsPlatform.Pc, GraphicsOptions.PresetUltra, AllAuto());
            Assert.AreEqual(60f, high.ShadowDistance, 1e-4f);
            Assert.AreEqual(80f, ultra.ShadowDistance, 1e-4f);
            Assert.AreEqual(4, ultra.ShadowCascades);
            Assert.AreEqual(4, high.MsaaSamples);
            Assert.AreEqual(8, ultra.MsaaSamples);
            Assert.AreEqual(high.RenderScale, ultra.RenderScale, 1e-4f);
            Assert.AreEqual(high.FoliageDistance, ultra.FoliageDistance, 1e-4f);
        }

        [Test]
        public void Presets_BajoMedioAltoSonLaCalidadDeSiempre()
        {
            foreach (GraphicsPlatform platform in Platforms)
            foreach (GraphicsQualityLevel level in System.Enum.GetValues(typeof(GraphicsQualityLevel)))
            {
                var byLevel = GraphicsOptions.Resolve(platform, level, A, A, A, A, A, A, A, A);
                var byPreset = GraphicsOptions.Resolve(platform, (int)level, AllAuto());
                string what = platform + " " + level;
                Assert.AreEqual(byLevel.RenderScale, byPreset.RenderScale, 1e-4f, what);
                Assert.AreEqual(byLevel.ShadowDistance, byPreset.ShadowDistance, 1e-4f, what);
                Assert.AreEqual(byLevel.PostQuality, byPreset.PostQuality, what);
                Assert.AreEqual(byLevel.MsaaSamples, byPreset.MsaaSamples, what);
                Assert.AreEqual(byLevel.FoliageDistance, byPreset.FoliageDistance, 1e-4f, what);
            }
        }

        [Test]
        public void Tabla_DefaultsLivianosDeQuestYNavegador()
        {
            var questMedium = GraphicsOptions.Resolve(GraphicsPlatform.Vr, GraphicsOptions.PresetMedium, AllAuto());
            Assert.AreEqual(72f, questMedium.RefreshRate, 1e-4f);
            Assert.AreEqual(1f, questMedium.Foveation, 1e-4f, "foveated Alto");
            Assert.AreEqual(80, questMedium.DebrisCapacity, "lo de siempre en el visor");
            Assert.AreEqual(0.5f, questMedium.MirrorRange, 1e-4f, "espejo Cerca");
            Assert.AreEqual(GraphicsQualityLevel.Low, questMedium.AmbientLevel);
            Assert.AreEqual(4, questMedium.MsaaSamples);
            Assert.AreEqual(0, questMedium.FrameRate, "el visor manda con su frecuencia");

            var questHigh = GraphicsOptions.Resolve(GraphicsPlatform.Vr, GraphicsOptions.PresetHigh, AllAuto());
            Assert.AreEqual(90f, questHigh.RefreshRate, 1e-4f);
            Assert.AreEqual(0.66f, questHigh.Foveation, 1e-4f);

            var webLow = GraphicsOptions.Resolve(GraphicsPlatform.WebGL, GraphicsOptions.PresetLow, AllAuto());
            Assert.AreEqual(30, webLow.FrameRate);
            Assert.AreEqual(40, webLow.DebrisCapacity);
            Assert.AreEqual(0.5f, webLow.GrassDensity, 1e-4f);
            Assert.IsTrue(webLow.BackgroundSaving);
            Assert.AreEqual(0f, webLow.RefreshRate, 1e-4f);

            var webHigh = GraphicsOptions.Resolve(GraphicsPlatform.WebGL, GraphicsOptions.PresetHigh, AllAuto());
            Assert.AreEqual(0, webHigh.FrameRate, "Pantalla");
            Assert.AreEqual(2, webHigh.MsaaSamples);

            var pcHigh = GraphicsOptions.Resolve(GraphicsPlatform.Pc, GraphicsOptions.PresetHigh, AllAuto());
            Assert.AreEqual(0, pcHigh.FrameRate, "sin límite");
            Assert.AreEqual(160, pcHigh.DebrisCapacity, "lo de siempre en PC");
            Assert.AreEqual(1f, pcHigh.MirrorRange, 1e-4f);
            Assert.AreEqual(1.5f, pcHigh.RemoteLodScale, 1e-4f);
            Assert.AreEqual(GraphicsQualityLevel.High, pcHigh.AmbientLevel);
        }

        [Test]
        public void AmbienteVivo_ConservaLoQueSeguiaAPartículas()
        {
            // Antes las motas seguían a «Partículas»: PC Pocas/Normales/Muchas; navegador Pocas/Pocas/Normales. Siguen igual por defecto.
            foreach (GraphicsQualityLevel level in System.Enum.GetValues(typeof(GraphicsQualityLevel)))
            {
                foreach (GraphicsPlatform platform in new[] { GraphicsPlatform.Pc, GraphicsPlatform.WebGL })
                {
                    var p = GraphicsOptions.Resolve(platform, (int)level, AllAuto());
                    Assert.AreEqual(p.ParticleLevel, p.AmbientLevel, platform + " " + level);
                }
            }
        }

        [Test]
        public void Personalizado_SoloSiAlgoCambiaDelPreset()
        {
            int[] c = AllAuto();
            Assert.IsFalse(GraphicsOptions.IsCustom(GraphicsPlatform.Pc, GraphicsOptions.PresetHigh, c));
            c[(int)GraphicsSetting.Foliage] = GraphicsOptions.DefaultAt(GraphicsSetting.Foliage, GraphicsPlatform.Pc, GraphicsOptions.PresetHigh);
            Assert.IsFalse(GraphicsOptions.IsCustom(GraphicsPlatform.Pc, GraphicsOptions.PresetHigh, c), "elegir lo mismo que el preset no cuenta");
            c[(int)GraphicsSetting.Foliage] = 0;
            Assert.IsTrue(GraphicsOptions.IsCustom(GraphicsPlatform.Pc, GraphicsOptions.PresetHigh, c));
            // Una elección de un ajuste que el visor no usa (tope de cuadros) no lo vuelve personalizado.
            int[] vr = AllAuto();
            vr[(int)GraphicsSetting.FrameRate] = 0;
            Assert.IsFalse(GraphicsOptions.IsCustom(GraphicsPlatform.Vr, GraphicsOptions.PresetMedium, vr));
            Assert.IsFalse(GraphicsOptions.IsCustom(GraphicsPlatform.Pc, 0, null));
        }

        [Test]
        public void Migracion_LoGuardadoSigueValiendo()
        {
            // gfxQuality 0-2 de antes = los mismos niveles; Ultra guardado en una plataforma sin Ultra = Alto; basura = el default.
            foreach (GraphicsPlatform platform in Platforms)
                for (int stored = 0; stored <= 2; stored++)
                    Assert.AreEqual(stored, GraphicsOptions.SanitizePreset(stored, platform, 1), platform + " " + stored);
            Assert.AreEqual(3, GraphicsOptions.SanitizePreset(3, GraphicsPlatform.Pc, 1));
            Assert.AreEqual(2, GraphicsOptions.SanitizePreset(3, GraphicsPlatform.Vr, 1));
            Assert.AreEqual(1, GraphicsOptions.SanitizePreset(-1, GraphicsPlatform.WebGL, 1));
            Assert.AreEqual(2, GraphicsOptions.SanitizePreset(99, GraphicsPlatform.Pc, 2));

            // Las elecciones sueltas de antes (índices 0-7) conservan su significado y las nuevas arrancan en automático.
            int[] old = AllAuto();
            old[(int)GraphicsSetting.Particles] = 0;
            old[(int)GraphicsSetting.Foliage] = 1;
            var p = GraphicsOptions.Resolve(GraphicsPlatform.Pc, GraphicsOptions.PresetHigh, old);
            Assert.AreEqual(GraphicsQualityLevel.Low, p.ParticleLevel);
            Assert.AreEqual(50f, p.FoliageDistance, 1e-4f);
            Assert.AreEqual(160, p.DebrisCapacity);

            // Un arreglo viejo más corto (8 ajustes) se lee igual: lo que falta es automático.
            var shortChoices = new List<int> { A, A, A, A, 0, A, A, A };
            Assert.AreEqual(GraphicsQualityLevel.Low, GraphicsOptions.Resolve(GraphicsPlatform.Pc, 2, shortChoices).ParticleLevel);
        }

        [Test]
        public void Hoja_CadaAjusteEnUnSoloGrupoYConCosto()
        {
            var seen = new HashSet<GraphicsSetting>();
            for (int g = 0; g < GraphicsOptions.GroupCount; g++)
            {
                Assert.IsNotEmpty(GraphicsOptions.GroupName((GraphicsGroup)g));
                foreach (GraphicsSetting s in GraphicsOptions.Rows((GraphicsGroup)g))
                    Assert.IsTrue(seen.Add(s), s + " está en dos grupos");
            }
            Assert.AreEqual(GraphicsOptions.SettingCount, seen.Count, "todos los ajustes tienen grupo");
            foreach (GraphicsSetting s in seen)
                foreach (GraphicsPlatform platform in Platforms)
                {
                    int cost = GraphicsOptions.Cost(s, platform);
                    Assert.That(cost, Is.InRange(1, 3), s + " " + platform);
                    Assert.AreEqual(cost, GraphicsOptions.CostMark(s, platform).Length);
                    Assert.IsNotEmpty(GraphicsOptions.RowName(s, platform));
                }
        }

        [Test]
        public void Visibilidad_PorPlataforma()
        {
            Assert.IsTrue(GraphicsOptions.Visible(GraphicsSetting.RefreshRate, GraphicsPlatform.Vr));
            Assert.IsFalse(GraphicsOptions.Visible(GraphicsSetting.RefreshRate, GraphicsPlatform.Pc));
            Assert.IsTrue(GraphicsOptions.Visible(GraphicsSetting.Foveation, GraphicsPlatform.Vr));
            Assert.IsFalse(GraphicsOptions.Visible(GraphicsSetting.Foveation, GraphicsPlatform.WebGL));
            Assert.IsFalse(GraphicsOptions.Visible(GraphicsSetting.FrameRate, GraphicsPlatform.Vr));
            Assert.IsFalse(GraphicsOptions.Visible(GraphicsSetting.Msaa, GraphicsPlatform.Vr));
            Assert.IsFalse(GraphicsOptions.Visible(GraphicsSetting.Background, GraphicsPlatform.Vr));
            Assert.AreEqual(1, GraphicsOptions.Count(GraphicsSetting.FrameRate, GraphicsPlatform.Vr));
            Assert.AreEqual(3, GraphicsOptions.Count(GraphicsSetting.FrameRate, GraphicsPlatform.WebGL));
            Assert.AreEqual(5, GraphicsOptions.Count(GraphicsSetting.FrameRate, GraphicsPlatform.Pc));
            Assert.AreEqual("Pantalla", GraphicsOptions.Label(GraphicsSetting.FrameRate, GraphicsPlatform.WebGL, 2));
            Assert.AreEqual("8x", GraphicsOptions.Label(GraphicsSetting.Msaa, GraphicsPlatform.Pc, 3));
            Assert.AreEqual("90 Hz", GraphicsOptions.Label(GraphicsSetting.RefreshRate, GraphicsPlatform.Vr, 2));
            Assert.AreEqual("Apagado", GraphicsOptions.Label(GraphicsSetting.Mirror, GraphicsPlatform.Pc, 0));
        }

        [Test]
        public void Densidad_RepartoEstableYProporcional()
        {
            int hidden = 0;
            for (int i = 0; i < 4000; i++)
            {
                bool h = GraphicsOptions.GrassThinned(i, 0.5f);
                Assert.AreEqual(h, GraphicsOptions.GrassThinned(i, 0.5f), "siempre la misma mata");
                if (h) hidden++;
                if (GraphicsOptions.GrassThinned(i, 0.75f)) Assert.IsTrue(h, "lo que oculta 75 % también lo oculta 50 %");
                Assert.IsFalse(GraphicsOptions.GrassThinned(i, 1f));
            }
            Assert.That(hidden, Is.InRange(1800, 2200), "más o menos la mitad");
        }

        [Test]
        public void TopeDeCuadros_YSegundoPlano()
        {
            Assert.AreEqual(30, GraphicsOptions.TargetFrameRate(30, true, true));
            Assert.AreEqual(-1, GraphicsOptions.TargetFrameRate(0, true, true), "sin tope");
            Assert.AreEqual(GraphicsOptions.BackgroundFrameRate, GraphicsOptions.TargetFrameRate(0, true, false), "sin foco, ahorra");
            Assert.AreEqual(60, GraphicsOptions.TargetFrameRate(60, false, false), "«Sigue igual»");
        }

        [Test]
        public void Frecuencia_LaMasCercanaQueOfreceElVisor()
        {
            var quest3 = new List<float> { 72f, 80f, 90f, 120f };
            Assert.AreEqual(90f, GraphicsOptions.NearestRefreshRate(90f, quest3), 1e-4f);
            var quest2 = new List<float> { 60f, 72f, 90f };
            Assert.AreEqual(90f, GraphicsOptions.NearestRefreshRate(120f, quest2), 1e-4f, "sin 120: la más alta");
            Assert.AreEqual(72f, GraphicsOptions.NearestRefreshRate(80f, new List<float> { 72f, 88f }), 1e-4f, "empate: la menor");
            Assert.AreEqual(0f, GraphicsOptions.NearestRefreshRate(90f, new List<float>()), 1e-4f);
            Assert.AreEqual(0f, GraphicsOptions.NearestRefreshRate(0f, quest3), 1e-4f);
        }

        [Test]
        public void JugadoresLejanos_CercaNuncaBajaDeLaDelEspejo()
        {
            RemoteLodMath.Distances(0.66f, out float near, out float far);
            Assert.AreEqual(RemoteLodMath.NearDistance, near, 1e-4f, "cubre el espejo falso");
            Assert.Greater(far, near + RemoteLodMath.Hysteresis);
            Assert.Less(far, RemoteLodMath.FarDistance);
            RemoteLodMath.Distances(1f, out near, out far);
            Assert.AreEqual(RemoteLodMath.NearDistance, near, 1e-4f);
            Assert.AreEqual(RemoteLodMath.FarDistance, far, 1e-4f);
            RemoteLodMath.Distances(1.5f, out near, out far);
            Assert.AreEqual(RemoteLodMath.FarDistance * 1.5f, far, 1e-4f);
            // A 25 m: con «Simples» ya es lejos; con «Normal», media distancia.
            Assert.AreEqual(RemoteLod.Far, RemoteLodMath.Level(25f, true, RemoteLod.Mid, 0.66f));
            Assert.AreEqual(RemoteLod.Mid, RemoteLodMath.Level(25f, true, RemoteLod.Mid, 1f));
            Assert.AreEqual(RemoteLod.Near, RemoteLodMath.Level(10f, false, RemoteLod.Near, 0.66f));
        }
    }
}
