using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SpellSimulator.Audio;
using SpellSimulator.Casting;
using SpellSimulator.Reactions;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Arma la biblioteca de audio (sintetizados de Tools/Audio/synth_audio.py + Kenney CC0) y equipa una escena:
    /// AudioDirector + GameAudio en SystemManagers, pasos en el jugador y golpes en los cuerpos fisicos.
    /// Menu: SpellSimulator > Audio > Setup Current Scene.
    /// audio20: la musica es la lista de los OST del equipo (Audio/Music, ost_01_intro primero: suena una vez y despues se alternan los demas);
    /// el pad sintetizado ya no se usa (no entra al build). Cues nuevos (portales, puertas, palanca, roturas por material, agarrar/soltar,
    /// salto, aterrizaje, daño, Brushbuddy, tutorial, tinta agotada, impacto y carga del sello) con clips de Kenney que estaban sin usar, y
    /// prioridad de voz por cue (<see cref="VoicePriority"/>). Lo arma esta funcion: «Setup Current Scene» ya no pisa la musica.
    /// </summary>
    public static class AudioSetup
    {
        public const string LibraryPath = "Assets/_Project/Data/AudioLibrary.asset";
        private const string Synth = "Assets/_Project/Audio/Synth";
        private const string Kenney = "Assets/_Project/Audio/Kenney";
        public const string Music = "Assets/_Project/Audio/Music";
        /// <summary>audio21: sonidos grabados/elegidos por el artista del equipo (Lucio). Reemplazan a los sintetizados y a algunos de Kenney.</summary>
        public const string Team = "Assets/_Project/Audio/Equipo";

        /// <summary>
        /// audio21: los sintetizados que reemplazan los sonidos del equipo (viento de fondo, cascada, fuego, salpicadura) quedan desactivados, no
        /// borrados: en true vuelven a sonar ellos (y hay que volver a correr «Setup Current Scene»). Los pajaritos se prenden en el AudioDirector.
        /// </summary>
        public static readonly bool UseSynthInsteadOfTeam = false;

        private static AudioClip[] TeamOr(string teamPrefix, AudioClip[] synth) => UseSynthInsteadOfTeam ? synth : Clips(Team, teamPrefix);

        /// <summary>Temas de la carpeta de musica (mp3, ogg o wav) en orden de nombre: ost_01_intro, ost_02, ost_03.</summary>
        public static AudioClip[] MusicClips()
        {
            if (!Directory.Exists(Music)) return new AudioClip[0];
            return Directory.GetFiles(Music)
                .Where(f => f.EndsWith(".mp3") || f.EndsWith(".ogg") || f.EndsWith(".wav"))
                .OrderBy(f => f)
                .Select(f => AssetDatabase.LoadAssetAtPath<AudioClip>(f.Replace('\\', '/')))
                .Where(c => c != null)
                .ToArray();
        }

        private static SoundCue With(this SoundCue cue, VoicePriority priority) { cue.priority = priority; return cue; }

        private static AudioClip[] Clips(string folder, string prefix)
        {
            return Directory.GetFiles(folder)
                .Where(f => (f.EndsWith(".wav") || f.EndsWith(".ogg") || f.EndsWith(".mp3")) && Path.GetFileNameWithoutExtension(f).StartsWith(prefix))
                .OrderBy(f => f)
                .Select(f => AssetDatabase.LoadAssetAtPath<AudioClip>(f.Replace('\\', '/')))
                .Where(c => c != null)
                .ToArray();
        }

        private static SoundCue Cue(string id, AudioClip[] clips, float volume = 0.8f, SoundCategory category = SoundCategory.Sfx,
            float spatial = 1f, float maxDistance = 30f, float pitchSpread = 0.05f)
        {
            return new SoundCue
            {
                id = id, clips = clips, volume = volume, category = category, spatialBlend = spatial,
                maxDistance = maxDistance, minDistance = 1.5f, pitch = new Vector2(1f - pitchSpread, 1f + pitchSpread)
            };
        }

        private static AudioClip[] Join(params AudioClip[][] sets) => sets.SelectMany(s => s).ToArray();

        public static AudioLibrary BuildLibrary()
        {
            var lib = AssetDatabase.LoadAssetAtPath<AudioLibrary>(LibraryPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<AudioLibrary>();
                AssetDatabase.CreateAsset(lib, LibraryPath);
            }
            string rpg = $"{Kenney}/RPG", impact = $"{Kenney}/Impact", ui = $"{Kenney}/Interface";
            lib.cues = new List<SoundCue>
            {
                // Sello y hechizos (sintetizados).
                Cue("seal_prepared", Clips(Synth, "seal_prepared"), 0.6f).With(VoicePriority.High),
                Cue("cast_fire", Clips(Synth, "cast_fire"), 0.9f, maxDistance: 40f).With(VoicePriority.High),
                Cue("cast_water", Clips(Synth, "cast_water"), 0.9f, maxDistance: 40f).With(VoicePriority.High),
                Cue("cast_wind", Clips(Synth, "cast_wind"), 0.9f, maxDistance: 40f).With(VoicePriority.High),
                Cue("cast_earth", Clips(Synth, "cast_earth"), 1f, maxDistance: 45f).With(VoicePriority.High),
                Cue("cast_light", Clips(Synth, "cast_light"), 0.8f, maxDistance: 40f).With(VoicePriority.High),
                Cue("cast_fizzle", Clips(Synth, "cast_fizzle"), 0.7f).With(VoicePriority.High),
                Cue("seal_break", Join(Clips(Synth, "seal_break"), Clips(ui, "scratch_")), 0.7f).With(VoicePriority.High),
                // Herramientas.
                Cue("pen_loop", Clips(Synth, "pen_loop"), 0.35f, maxDistance: 8f),
                Cue("eraser_loop", Clips(Synth, "eraser_loop"), 0.35f, maxDistance: 8f),
                Cue("rag_wipe", Join(Clips(Synth, "rag_wipe"), Clips(rpg, "cloth")), 0.5f, maxDistance: 10f, pitchSpread: 0.1f).With(VoicePriority.Low),
                Cue("ink_refill", Clips(Synth, "ink_refill"), 0.6f, maxDistance: 10f),
                Cue("pickup", Join(Clips(rpg, "handleSmallLeather"), Clips(rpg, "clothBelt")), 0.5f, maxDistance: 10f, pitchSpread: 0.1f),
                // Mundo.
                Cue("ignite", Clips(Synth, "ignite"), 0.8f),
                Cue("fire_loop", TeamOr("fire_loop", Clips(Synth, "fire_loop")), 0.5f, SoundCategory.Ambience, maxDistance: 18f, pitchSpread: 0f),   // audio21
                Cue("hiss", Clips(Synth, "hiss"), 0.7f),
                Cue("splash_small", Clips(Team, "water_plop"), 0.7f, pitchSpread: 0.12f),   // audio21: lo liviano que cae al agua
                Cue("splash", TeamOr("splash_water", Clips(Synth, "splash")), 0.8f, pitchSpread: 0.1f),   // audio21
                Cue("crack_wood", Join(Clips(Synth, "crack_wood"), Clips(impact, "impactWood_heavy")), 0.9f),
                Cue("crack_stone", Join(Clips(Synth, "crack_stone"), Clips(impact, "impactMining"), Clips(Team, "rock_impact")), 0.9f, pitchSpread: 0.12f),   // audio21: + roca del equipo
                Cue("thud", Join(Clips(Synth, "thud"), Clips(impact, "impactSoft_heavy")), 0.8f),
                Cue("rock_rise", Clips(Synth, "rock_rise"), 0.9f, maxDistance: 40f),
                Cue("reset_chime", Clips(Synth, "reset_chime"), 0.6f, spatial: 0f).With(VoicePriority.High),
                Cue("impact_wood", Join(Clips(impact, "impactWood_light"), Clips(impact, "impactWood_medium"), Clips(impact, "impactPlank_medium")), 0.7f, pitchSpread: 0.1f).With(VoicePriority.Low),
                Cue("impact_stone", Join(Clips(impact, "impactMining"), Clips(Team, "rock_impact")), 0.7f, pitchSpread: 0.15f).With(VoicePriority.Low),   // audio21: roca del equipo + Kenney, mucho pitch
                Cue("impact_soft", Clips(impact, "impactSoft_medium"), 0.6f, pitchSpread: 0.1f).With(VoicePriority.Low),
                // Pasos.
                Cue("step_grass", Clips(Team, "grass_step"), 0.22f, maxDistance: 12f, pitchSpread: 0.14f).With(VoicePriority.Low),
                Cue("step_wood", Clips(Team, "step_wood"), 0.4f, maxDistance: 12f, pitchSpread: 0.08f).With(VoicePriority.Low),   // audio21 (antes Kenney footstep_wood)
                Cue("step_stone", Clips(impact, "footstep_concrete"), 0.35f, maxDistance: 12f, pitchSpread: 0.08f).With(VoicePriority.Low),
                // Libro (M6) e interfaz.
                Cue("book_open", Clips(rpg, "bookOpen"), 0.6f).With(VoicePriority.High),
                Cue("stamp", Join(Clips(rpg, "bookPlace"), Clips(impact, "impactSoft_medium")), 0.7f, pitchSpread: 0.08f),
                Cue("book_close", Clips(rpg, "bookClose"), 0.6f).With(VoicePriority.High),
                Cue("book_flip", Clips(Team, "page_turn"), 0.6f, pitchSpread: 0.08f),   // audio21 (antes Kenney bookFlip)
                Cue("ui_select", Clips(ui, "select_"), 0.5f, spatial: 0f).With(VoicePriority.High),
                Cue("ui_confirm", Clips(ui, "confirmation_"), 0.5f, spatial: 0f).With(VoicePriority.High),
                // Menu principal (plan estetico 8): pasar por un boton y volver.
                Cue("ui_hover", Clips(ui, "tick_"), 0.3f, spatial: 0f, pitchSpread: 0.08f).With(VoicePriority.Low),
                Cue("ui_back", Clips(ui, "back_"), 0.45f, spatial: 0f).With(VoicePriority.High),
                // audio20: sonidos nuevos con clips que estaban sin usar.
                Cue("seal_charge", Join(Clips(ui, "maximize_"), Clips(Synth, "seal_prepared")), 0.55f, pitchSpread: 0.04f).With(VoicePriority.High),
                Cue("seal_cancel", Clips(ui, "minimize_"), 0.45f),
                Cue("spell_impact", Join(Clips(Synth, "thud"), Clips(impact, "impactPunch_heavy")), 0.85f, maxDistance: 40f, pitchSpread: 0.1f).With(VoicePriority.High),
                Cue("portal_open", Join(Clips(Synth, "cast_light"), Clips(ui, "glass_")), 0.7f, maxDistance: 35f).With(VoicePriority.High),
                Cue("portal_travel", Join(Clips(ui, "maximize_"), Clips(Synth, "cast_wind")), 0.6f, spatial: 0f).With(VoicePriority.High),
                Cue("portal_body", Clips(ui, "glass_"), 0.5f, maxDistance: 20f, pitchSpread: 0.1f),
                Cue("door_open", Join(Clips(Team, "door_open"), Clips(Team, "door_creak")), 0.7f, maxDistance: 20f, pitchSpread: 0.08f),   // audio21 (antes Kenney doorOpen + creak)
                Cue("door_close", Clips(rpg, "doorClose_"), 0.7f, maxDistance: 20f, pitchSpread: 0.06f),
                Cue("door_locked", Join(Clips(rpg, "metalLatch"), Clips(rpg, "metalClick")), 0.8f, maxDistance: 15f, pitchSpread: 0.08f).With(VoicePriority.High),
                Cue("door_unlock", Clips(rpg, "metalClick"), 0.8f, maxDistance: 20f).With(VoicePriority.High),
                Cue("lever", Join(Clips(rpg, "metalClick"), Clips(impact, "impactMetal_light")), 0.65f, maxDistance: 15f, pitchSpread: 0.06f).With(VoicePriority.High),
                Cue("crack_tile", Join(Clips(impact, "impactPlate_heavy"), Clips(impact, "impactPlate_medium")), 0.85f, pitchSpread: 0.1f),
                Cue("impact_glass", Clips(impact, "impactGlass_light"), 0.6f, pitchSpread: 0.1f).With(VoicePriority.Low),
                Cue("grab", Join(Clips(rpg, "handleSmallLeather"), Clips(rpg, "cloth")), 0.4f, maxDistance: 8f, pitchSpread: 0.1f),
                Cue("grab_paper", Clips(Team, "paper_rustle"), 0.5f, maxDistance: 8f, pitchSpread: 0.1f),   // audio21: agarrar papel (soltar sigue con cuero)
                Cue("impact_paper", Clips(Team, "paper_rustle"), 0.45f, maxDistance: 10f, pitchSpread: 0.12f).With(VoicePriority.Low),   // audio21: papel que choca
                Cue("drop_item", Join(Clips(rpg, "dropLeather"), Clips(ui, "drop_")), 0.4f, maxDistance: 10f, pitchSpread: 0.1f),
                Cue("jump", Clips(rpg, "cloth"), 0.35f, maxDistance: 8f, pitchSpread: 0.12f).With(VoicePriority.Low),
                Cue("land", Join(Clips(impact, "impactSoft_medium"), Clips(impact, "footstep_snow")), 0.6f, maxDistance: 12f, pitchSpread: 0.08f).With(VoicePriority.Low),
                Cue("hurt", Join(Clips(impact, "impactPunch_medium"), Clips(impact, "impactPunch_heavy")), 0.7f, pitchSpread: 0.1f).With(VoicePriority.High),
                // audio21: Brushbuddy con las voces del equipo (antes Kenney pluck/glitch). Solo sonido, sin particulas.
                Cue("buddy_happy", Clips(Team, "buddy_chirp"), 0.55f, maxDistance: 15f, pitchSpread: 0.12f),
                Cue("buddy_startle", Clips(Team, "buddy_scared"), 0.55f, maxDistance: 15f, pitchSpread: 0.12f),
                Cue("buddy_pickup", Join(Clips(Team, "buddy_squeak"), Clips(Team, "buddy_chirp")), 0.55f, maxDistance: 10f, pitchSpread: 0.12f),
                Cue("buddy_squeak", Clips(Team, "buddy_squeak"), 0.45f, maxDistance: 12f, pitchSpread: 0.12f).With(VoicePriority.Low),
                Cue("buddy_wiggle", Clips(Team, "buddy_wiggle"), 0.5f, maxDistance: 12f, pitchSpread: 0.12f).With(VoicePriority.Low),
                Cue("buddy_shake", Clips(Team, "buddy_shake"), 0.5f, maxDistance: 12f, pitchSpread: 0.12f),
                Cue("buddy_step", Clips(Team, "buddy_step"), 0.25f, maxDistance: 8f, pitchSpread: 0.12f).With(VoicePriority.Low),
                Cue("lamp_lit", Clips(Team, "lamp_lit"), 0.5f, maxDistance: 20f, pitchSpread: 0.08f),   // audio21: un farol que se prende
                Cue("discover", Join(Clips(ui, "confirmation_"), Clips(ui, "glass_")), 0.55f, spatial: 0f).With(VoicePriority.High),
                Cue("level_passed", Clips(ui, "bong_"), 0.6f, spatial: 0f).With(VoicePriority.High),
                Cue("tutorial_complete", Join(Clips(ui, "bong_"), Clips(Synth, "reset_chime")), 0.7f, spatial: 0f, pitchSpread: 0f).With(VoicePriority.High),
                Cue("ink_empty", Clips(ui, "error_"), 0.45f, maxDistance: 8f),
                // Fondo.
                Cue("music", MusicClips(), 0.45f, SoundCategory.Music, spatial: 0f, pitchSpread: 0f),   // audio20: OST del equipo (antes music_pad)
                // audio21: el fondo 2D es el bosque con pajaros del equipo (el AudioDirector lo pide como «wind»); antes, viento sintetizado.
                Cue("wind", TeamOr("forest_bed", Clips(Synth, "wind_loop")), 0.15f, SoundCategory.Ambience, spatial: 0f, pitchSpread: 0f),
                Cue("waterfall", TeamOr("waterfall_loop", Clips(Synth, "waterfall_loop")), 0.6f, SoundCategory.Ambience, maxDistance: 45f, pitchSpread: 0f),
                // audio21: viento entre los arboles (3D, en las arboledas) y el arroyo (MapAmbience pone los emisores).
                Cue("wind_trees", Clips(Team, "wind_trees_loop"), 0.25f, SoundCategory.Ambience, maxDistance: 35f, pitchSpread: 0f),
                Cue("stream", Clips(Team, "stream_loop"), 0.6f, SoundCategory.Ambience, maxDistance: 22f, pitchSpread: 0f),
                Cue("bird", Clips(Synth, "bird_"), 0.35f, SoundCategory.Ambience, maxDistance: 40f, pitchSpread: 0.1f).With(VoicePriority.Low),
            };
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            return lib;
        }

        [MenuItem("SpellSimulator/Audio/Setup Current Scene")]
        public static string SetupCurrentScene()
        {
            var lib = BuildLibrary();
            var scene = EditorSceneManager.GetActiveScene();
            var sys = GameObject.Find("SystemManagers");
            if (sys == null) return "Sin SystemManagers";

            var director = sys.GetComponent<AudioDirector>() ?? sys.AddComponent<AudioDirector>();
            var dso = new SerializedObject(director);
            dso.FindProperty("library").objectReferenceValue = lib;
            dso.ApplyModifiedProperties();

            var game = sys.GetComponent<GameAudio>() ?? sys.AddComponent<GameAudio>();
            var gso = new SerializedObject(game);
            gso.FindProperty("caster").objectReferenceValue = sys.GetComponent<SpellCaster>();
            gso.ApplyModifiedProperties();

            var player = GameObject.Find("Player");
            if (player != null && player.GetComponent<FootstepAudio>() == null) player.AddComponent<FootstepAudio>();

            int bodies = 0;
            foreach (var rb in Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
            {
                if (rb.gameObject == player) continue;
                var reactive = rb.GetComponent<ElementReactive>();
                if (reactive == null || reactive.Profile == null) continue;
                var audio = rb.GetComponent<CollisionAudio>() ?? rb.gameObject.AddComponent<CollisionAudio>();
                string name = reactive.Profile.displayName;
                string cue = name == "Piedra" ? "impact_stone" : name == "Papel" ? "impact_paper" : name == "Tela" || name == "Trapo" ? "impact_soft" : name == "Vidrio" ? "impact_glass" : "impact_wood";
                audio.SetCue(cue);
                EditorUtility.SetDirty(audio);
                bodies++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return $"Audio en {scene.name}: {lib.cues.Count} cues, {bodies} cuerpos con golpes.";
        }
    }
}
