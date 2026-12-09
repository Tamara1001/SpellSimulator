using NUnit.Framework;
using UnityEditor;
using SpellSimulator.Audio;
using SpellSimulator.Compiler;

namespace SpellSimulator.Tests
{
    /// <summary>Audio: cada evento pide un sonido que existe en la biblioteca y tiene clips.</summary>
    public class AudioTests
    {
        private const string LibraryPath = "Assets/_Project/Data/AudioLibrary.asset";

        [Test]
        public void EveryCueUsedByCode_ExistsWithClips()
        {
            var lib = AssetDatabase.LoadAssetAtPath<AudioLibrary>(LibraryPath);
            Assert.IsNotNull(lib, "Falta la biblioteca: SpellSimulator > Audio > Setup Current Scene.");
            string[] used =
            {
                "seal_prepared", "cast_fizzle", "seal_break", "pen_loop", "eraser_loop", "rag_wipe", "ink_refill", "pickup",
                "ignite", "fire_loop", "hiss", "splash", "crack_wood", "crack_stone", "thud", "rock_rise", "reset_chime",
                "impact_wood", "impact_stone", "impact_soft", "step_grass", "step_wood", "step_stone",
                "music", "wind", "waterfall", "bird",
                // audio20
                "seal_charge", "seal_cancel", "spell_impact", "portal_open", "portal_travel", "portal_body", "door_open", "door_close",
                "door_locked", "door_unlock", "lever", "crack_tile", "impact_glass", "grab", "drop_item", "jump", "land", "hurt",
                "buddy_happy", "buddy_startle", "discover", "level_passed", "tutorial_complete", "ink_empty", "book_open", "book_close",
                "book_flip", "ui_select", "stamp"
            };
            foreach (string id in used)
            {
                var cue = lib.Get(id);
                Assert.IsNotNull(cue, $"Falta el cue '{id}'.");
                Assert.IsNotEmpty(cue.clips, $"El cue '{id}' no tiene clips.");
            }
            foreach (ElementType e in new[] { ElementType.Fire, ElementType.Water, ElementType.Wind, ElementType.Earth, ElementType.Light })
                Assert.IsNotNull(lib.Get(GameAudio.CastCue(e)), $"Falta el sonido de lanzar {e}.");
        }

        [Test]
        public void Music_IsTheTeamOst_NotThePad()
        {
            var lib = AssetDatabase.LoadAssetAtPath<AudioLibrary>(LibraryPath);
            var music = lib.Get("music");
            Assert.That(music.clips.Length, Is.GreaterThanOrEqualTo(3), "los 3 OST de Audio/Music");
            Assert.That(music.clips[0].name, Does.StartWith("ost_01"), "la intro primero (suena una vez)");
            foreach (var clip in music.clips) Assert.That(clip.name, Does.Not.Contain("music_pad"));
            Assert.AreEqual("crack_wood", GameAudio.BreakCue(SpellSimulator.World.StructureBreakMath.Debris.Wood));
            Assert.AreEqual("crack_tile", GameAudio.BreakCue(SpellSimulator.World.StructureBreakMath.Debris.Tile));
            Assert.AreEqual("crack_stone", GameAudio.BreakCue(SpellSimulator.World.StructureBreakMath.Debris.Ashlar));
        }

        [Test]
        public void Footsteps_DependOnTheSurface()
        {
            Assert.AreEqual("step_grass", FootstepAudio.SurfaceCue("Terrain"));
            Assert.AreEqual("step_wood", FootstepAudio.SurfaceCue("TowerFloor_1"));
            Assert.AreEqual("step_stone", FootstepAudio.SurfaceCue("TowerFloor_0"));
            Assert.AreEqual("step_stone", FootstepAudio.SurfaceCue("TowerRamp_2"));
        }
    }
}
