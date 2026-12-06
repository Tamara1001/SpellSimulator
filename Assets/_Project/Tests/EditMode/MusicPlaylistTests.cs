using NUnit.Framework;
using SpellSimulator.Audio;

namespace SpellSimulator.Tests
{
    /// <summary>Musica de fondo: la intro suena una vez y despues se alternan los demas temas en bucle.</summary>
    public class MusicPlaylistTests
    {
        [Test]
        public void IntroOnce_ThenTheOthersAlternate()
        {
            int i = MusicPlaylist.Next(-1, 3);
            Assert.AreEqual(0, i);
            int[] expected = { 1, 2, 1, 2, 1 };
            foreach (int e in expected)
            {
                i = MusicPlaylist.Next(i, 3);
                Assert.AreEqual(e, i);
            }
        }

        [Test]
        public void OneOrTwoClips()
        {
            Assert.AreEqual(0, MusicPlaylist.Next(-1, 1));
            Assert.AreEqual(0, MusicPlaylist.Next(0, 1));
            Assert.AreEqual(1, MusicPlaylist.Next(0, 2));
            Assert.AreEqual(1, MusicPlaylist.Next(1, 2));
        }
    }
}
