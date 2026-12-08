using NUnit.Framework;
using SpellSimulator.EditorTools;

namespace SpellSimulator.Tests
{
    public class QuestKeyboardManifestTests
    {
        private const string Manifest =
            "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<manifest xmlns:android=\"http://schemas.android.com/apk/res/android\">\n  <application />\n</manifest>";

        [Test]
        public void Inject_AddsFeatureInsideManifestOnce()
        {
            string once = QuestKeyboardManifest.Inject(Manifest);
            StringAssert.Contains(QuestKeyboardManifest.Feature, once);
            Assert.Less(once.IndexOf("<manifest"), once.IndexOf("overlay_keyboard"));
            Assert.Less(once.IndexOf("overlay_keyboard"), once.IndexOf("<application"));
            Assert.AreEqual(once, QuestKeyboardManifest.Inject(once), "no se duplica");
        }

        [Test]
        public void Inject_LeavesOddInputAlone()
        {
            Assert.AreEqual("", QuestKeyboardManifest.Inject(""));
            Assert.AreEqual("<foo/>", QuestKeyboardManifest.Inject("<foo/>"));
        }
    }
}
