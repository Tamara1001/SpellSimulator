using NUnit.Framework;
using static SpellSimulator.Rendering.AdaptiveBloomMath;

namespace SpellSimulator.Tests.EditMode
{
    public sealed class AdaptiveBloomTests
    {
        [TestCase(LightLevel.Dark, 0.25f)]
        [TestCase(LightLevel.Indoor, 0.5f)]
        [TestCase(LightLevel.Bright, 1f)]
        public void ThresholdsByLightLevel(LightLevel level, float expected) => Assert.That(Threshold(level), Is.EqualTo(expected));

        [TestCase(0f, 0.5f)]
        [TestCase(2.5f, 2.75f)]
        [TestCase(5f, 5f)]
        [TestCase(15f, 5f)]
        public void DurationDependsOnTimeInPreviousLevel(float seconds, float expected) =>
            Assert.That(Duration(seconds), Is.EqualTo(expected));

        [Test]
        public void TransitionStartsFromCurrentValueAndEasesAtBothEnds()
        {
            const float start = 0.5f;
            const float end = 1f;
            const float duration = 0.5f;
            Assert.That(Interpolate(start, end, 0f, duration), Is.EqualTo(start));
            Assert.That(Interpolate(start, end, duration, duration), Is.EqualTo(end));
            float midway = Interpolate(start, end, 0.25f, duration);
            Assert.That(midway, Is.EqualTo(0.75f));
            Assert.That(Interpolate(start, end, 0.125f, duration), Is.LessThan(0.625f));
            Assert.That(Interpolate(start, end, 0.375f, duration), Is.GreaterThan(0.875f));
            Assert.That(Interpolate(midway, 0.25f, 0f, 5f), Is.EqualTo(midway));
        }

        [TestCase(LightLevel.Indoor, LightLevel.Bright, 0.35f, LightLevel.Bright)]
        [TestCase(LightLevel.Dark, LightLevel.Bright, 0.79f, LightLevel.Bright)]
        [TestCase(LightLevel.Dark, LightLevel.Bright, 0.8f, LightLevel.Dark)]
        [TestCase(LightLevel.Dark, LightLevel.Indoor, 0f, LightLevel.Dark)]
        public void OnlyRecentBrightLightDelaysDimming(LightLevel measured, LightLevel previous, float seconds, LightLevel expected) =>
            Assert.That(RetainBrightLevel(measured, previous, seconds), Is.EqualTo(expected));

        [TestCase(0.03f, LightLevel.Bright, LightLevel.Dark)]
        [TestCase(0.12f, LightLevel.Dark, LightLevel.Dark)]
        [TestCase(0.12f, LightLevel.Indoor, LightLevel.Indoor)]
        [TestCase(0.32f, LightLevel.Bright, LightLevel.Bright)]
        [TestCase(0.32f, LightLevel.Indoor, LightLevel.Indoor)]
        [TestCase(0.7f, LightLevel.Dark, LightLevel.Bright)]
        public void LightLevelKeepsPreviousBandNearItsEdge(float luminance, LightLevel previous, LightLevel expected) =>
            Assert.That(Classify(luminance, previous, 0.12f, 0.32f), Is.EqualTo(expected));
    }
}
