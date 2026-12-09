using NUnit.Framework;
using UnityEditor;
using SpellSimulator.Audio;
using SpellSimulator.Compiler;
using SpellSimulator.World.Companion;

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
                "book_flip", "ui_select", "stamp",
                // audio21: sonidos del equipo
                "buddy_pickup", "buddy_squeak", "buddy_wiggle", "buddy_step", "lamp_lit", "wind_trees", "stream",
                "splash_small", "grab_paper", "impact_paper", "buddy_shake"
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
        public void TeamSounds_ReplaceSynthAndKenney_AndRepeatsVaryPitch()
        {
            var lib = AssetDatabase.LoadAssetAtPath<AudioLibrary>(LibraryPath);
            // Los reemplazos de audio21 suenan con los clips del equipo (Audio/Equipo), no con los sintetizados ni Kenney.
            foreach (string id in new[] { "wind", "waterfall", "fire_loop", "splash", "step_wood", "book_flip", "door_open",
                                          "buddy_happy", "buddy_startle", "lamp_lit", "wind_trees", "stream",
                                          "step_grass", "splash_small", "grab_paper", "impact_paper", "buddy_shake" })
                foreach (var clip in lib.Get(id).clips)
                    StringAssert.Contains("/Audio/Equipo/", AssetDatabase.GetAssetPath(clip), $"'{id}' usa {clip.name}");
            // Lo que se repite varía el pitch; los loops de ambiente no.
            foreach (string id in new[] { "step_wood", "book_flip", "splash", "door_open", "buddy_happy", "buddy_step", "buddy_pickup", "lamp_lit", "grab" })
                Assert.Greater(lib.Get(id).pitch.y - lib.Get(id).pitch.x, 0.1f, $"'{id}' sin variación de pitch");
            foreach (string id in new[] { "wind", "waterfall", "wind_trees", "stream" })
                Assert.AreEqual(lib.Get(id).pitch.x, lib.Get(id).pitch.y, $"'{id}' es un loop: pitch fijo");
            Assert.AreEqual(0f, lib.Get("wind").spatialBlend, "el bosque es el fondo 2D");
            Assert.IsTrue(SpellSimulator.EditorTools.AudioImportRules.IsStereoBed("Assets/_Project/Audio/Equipo/forest_bed_loop.mp3"));
            Assert.IsFalse(SpellSimulator.EditorTools.AudioImportRules.IsStereoBed("Assets/_Project/Audio/Equipo/stream_loop.mp3"));
        }

        [Test]
        public void Fire_SoundsWhileThereAreFlames()
        {
            // El hechizo: no en la carga; sí desde el golpe hasta media liberación.
            Assert.IsFalse(FireAudioMath.SpellFlaming(-0.1f, 0.32f, 2f, 0.76f), "carga");
            Assert.IsTrue(FireAudioMath.SpellFlaming(0f, 0.32f, 2f, 0.76f), "golpe");
            Assert.IsTrue(FireAudioMath.SpellFlaming(2.5f, 0.32f, 2f, 0.76f), "llama achicándose");
            Assert.IsFalse(FireAudioMath.SpellFlaming(3f, 0.32f, 2f, 0.76f), "terminó");
            // El pasto: más celdas cerca, más fuerte; ninguna, silencio.
            Assert.AreEqual(0f, FireAudioMath.GrassVolume(0));
            Assert.AreEqual(FireAudioMath.GrassMinVolume, FireAudioMath.GrassVolume(1), 1e-4f);
            Assert.Less(FireAudioMath.GrassVolume(3), FireAudioMath.GrassVolume(8));
            Assert.AreEqual(FireAudioMath.GrassMaxVolume, FireAudioMath.GrassVolume(40), 1e-4f);
            var samples = new[] { new UnityEngine.Vector3(10f, 0f, 0f), new UnityEngine.Vector3(2f, 0f, 1f), new UnityEngine.Vector3(-5f, 0f, 0f) };
            Assert.AreEqual(1, FireAudioMath.Nearest(samples, 3, UnityEngine.Vector3.zero));
            Assert.AreEqual(-1, FireAudioMath.Nearest(samples, 0, UnityEngine.Vector3.zero));
            // Agua: lo liviano hace plop. Piedra: mezcla equipo + Kenney con mucho pitch.
            Assert.AreEqual("splash_small", GameAudio.SplashCue(0.2f));
            Assert.AreEqual("splash", GameAudio.SplashCue(0.8f));
            var lib = AssetDatabase.LoadAssetAtPath<AudioLibrary>(LibraryPath);
            var stone = lib.Get("impact_stone");
            Assert.GreaterOrEqual(stone.pitch.y - stone.pitch.x, 0.3f - 1e-4f);
            Assert.IsTrue(System.Array.Exists(stone.clips, c => c.name == "rock_impact"));
            Assert.IsTrue(System.Array.Exists(stone.clips, c => c.name.StartsWith("impactMining")));
        }

        [Test]
        public void AmbienceMix_MenuAndTower()
        {
            Assert.Less(AmbienceMix.EmittersTarget(true), 0.3f, "menu: la cascada baja bastante");
            Assert.AreEqual(1f, AmbienceMix.EmittersTarget(false));
            Assert.Less(AmbienceMix.BedTarget(true), 0.5f, "en la torre los pajaros se oyen menos");
            Assert.AreEqual(1f, AmbienceMix.BedTarget(false));
            float v = 1f;
            v = AmbienceMix.Step(v, 0f, AmbienceMix.FadeSeconds * 0.5f);
            Assert.AreEqual(0.5f, v, 1e-4f, "fundido, no salto");
            v = AmbienceMix.Step(v, 0f, 10f);
            Assert.AreEqual(0f, v);
            Assert.Greater(SpellSimulator.World.Companion.BrushbuddyBrain.DryOffWindow, 1f, "tiempo para salir del agua y sacudirse");
        }

        [Test]
        public void Brushbuddy_SoundTiming()
        {
            Assert.IsFalse(BrushbuddySounds.PickupSpeaks(0.1f), "a veces no dice nada al levantarlo");
            Assert.IsTrue(BrushbuddySounds.PickupSpeaks(0.9f));
            float travelled = 0f, last = -10f;
            Assert.IsFalse(BrushbuddySounds.Step(ref travelled, 0.05f, 1f, 0f, ref last), "quieto no hay pasos");
            Assert.IsFalse(BrushbuddySounds.Step(ref travelled, 1f, 0.2f, 0f, ref last), "0,2 m: todavía no");
            Assert.IsTrue(BrushbuddySounds.Step(ref travelled, 1f, 0.25f, 1f, ref last), "0,45 m: un pasito");
            Assert.AreEqual(0f, travelled);
            Assert.IsFalse(BrushbuddySounds.Step(ref travelled, 10f, 0.1f, 1.05f, ref last), "corriendo no ametralla");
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
