using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Audio
{
    /// <summary>
    /// Reproduce los sonidos de AudioLibrary: one-shots desde un pool fijo de AudioSources, loops ligados a un objeto
    /// (fuego en una caja, rasgueo de la pluma), musica y viento de fondo, y pajaros al azar cerca del oyente.
    /// Volumen por categoria (musica, ambiente, efectos). Sin GC en Update.
    /// audio20: el pool elige voz por prioridad (<see cref="VoicePoolMath"/>); los sliders de Opciones refrescan tambien los loops que ya
    /// suenan; <see cref="Play2D"/> para la interfaz y los libros (sin buscar el oyente); la musica baja en el menu de pausa y se pausa al
    /// perder el foco; <see cref="EffectsScale"/> para los pocos que tienen su propio AudioSource (vidrio que se rompe, campana).
    /// </summary>
    public class AudioDirector : MonoBehaviour
    {
        public static AudioDirector Instance { get; private set; }

        [SerializeField] private AudioLibrary library;
        [SerializeField, Range(0f, 1f)] private float master = 1f;
        [SerializeField, Range(0f, 1f)] private float music = 0.5f;
        [SerializeField, Range(0f, 1f)] private float ambience = 0.7f;
        [SerializeField, Range(0f, 1f)] private float sfx = 0.9f;
        [SerializeField] private int poolSize = 24;

        [Header("Fondo")]
        [SerializeField] private string musicCue = "music";
        [SerializeField] private string windCue = "wind";
        [SerializeField] private string birdCue = "bird";
        [SerializeField, Tooltip("audio21: pajaritos sintetizados al azar. Apagados: el fondo del bosque del equipo ya trae pajaros (no se borraron).")]
        private bool syntheticBirds;
        [SerializeField, Tooltip("Segundos entre pajaros (min, max).")]
        private Vector2 birdInterval = new Vector2(5f, 14f);
        [SerializeField, Range(0f, 1f), Tooltip("Volumen de la musica con el menu de pausa abierto (fraccion).")]
        private float pausedMusic = 0.35f;

        private AudioSource[] pool;
        private bool[] poolBusy;
        private VoicePriority[] poolPriority;
        private float[] poolStarted;
        private int next;

        private struct LoopVoice { public AudioSource source; public SoundCue cue; public float scale; }
        private readonly Dictionary<Object, LoopVoice> loops = new Dictionary<Object, LoopVoice>();
        private AudioSource musicSource, windSource;
        private float nextBird;
        private Transform listener;
        // Sin listener (cambio de rig, carga de escena) se busca cada ListenerRetrySeconds, no en cada cuadro.
        private const float ListenerRetrySeconds = 1f;
        private float nextListenerSearch;

        // Musica en lista (MusicPlaylist): dos fuentes que se pasan la posta con un fundido corto.
        [SerializeField, Tooltip("Segundos de fundido entre un tema y el siguiente.")]
        private float musicCrossfade = 2.5f;
        private readonly AudioSource[] musicDeck = new AudioSource[2];
        private SoundCue musicPlaylistCue;
        private int musicActive, musicIndex = -1;
        private float musicFade = -1f;
        // Pausa (menu) y foco: la musica baja a pausedMusic con un fundido corto; sin foco se pausa.
        private float duck = 1f, duckTarget = 1f;
        private bool musicPaused;

        public AudioLibrary Library => library;

        /// <summary>Volumen de efectos actual (para los AudioSource propios: vidrio que se rompe, campana).</summary>
        public static float EffectsScale => Instance != null ? Instance.VolumeOf(SoundCategory.Sfx) : Learning.GrimoireOptions.EffectsVolume;

        private void Awake()
        {
            Instance = this;
            pool = new AudioSource[poolSize];
            poolBusy = new bool[poolSize];
            poolPriority = new VoicePriority[poolSize];
            poolStarted = new float[poolSize];
            for (int i = 0; i < poolSize; i++)
            {
                var go = new GameObject($"Sfx_{i}");
                go.transform.SetParent(transform, false);
                pool[i] = go.AddComponent<AudioSource>();
                pool[i].playOnAwake = false;
                pool[i].rolloffMode = AudioRolloffMode.Linear;
            }
            nextBird = Time.time + birdInterval.x;
        }

        private void OnEnable()
        {
            Learning.GrimoireOptions.VolumesChanged += OnVolumesChanged;
            UI.MainMenu.ActiveChanged += OnMenuChanged;
        }

        private void OnDisable()
        {
            Learning.GrimoireOptions.VolumesChanged -= OnVolumesChanged;
            UI.MainMenu.ActiveChanged -= OnMenuChanged;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Volumenes de musica/efectos de las Opciones del grimorio: refresca la musica, el fondo y los loops al instante.</summary>
        private void OnVolumesChanged(int category)
        {
            RefreshBackground(musicSource, musicCue, duck);
            RefreshBackground(windSource, windCue, bedMix);
            if (musicPlaylistCue != null && musicFade < 0f && musicDeck[musicActive] != null)
                musicDeck[musicActive].volume = MusicVolume();
            foreach (var pair in loops)
            {
                LoopVoice loop = pair.Value;
                if (loop.source != null && loop.cue != null) loop.source.volume = LoopVolume(pair.Key, loop);
            }
        }

        // ---------------------------------------------------------------- mezcla de ambiente (audio21)

        private float emitterMix = 1f, bedMix = 1f, nextIndoorCheck;
        private bool indoors, mixSnapped;

        /// <summary>La primera vez el menu fija la mezcla sin fundido: al iniciar el juego la cascada no arranca fuerte y despues baja.</summary>
        private void SnapAmbienceMix()
        {
            if (mixSnapped) return;
            mixSnapped = true;
            emitterMix = AmbienceMix.EmittersTarget(UI.MainMenu.IsActive);
        }

        /// <summary>Volumen de un loop: los emisores del mapa (AmbientEmitter) bajan con el menu abierto.</summary>
        private float LoopVolume(Object key, LoopVoice loop) =>
            loop.cue.volume * loop.scale * VolumeOf(loop.cue.category) * (key is AmbientEmitter ? emitterMix : 1f);

        /// <summary>Menu abierto: cascada, arroyo y viento casi no se oyen. Dentro de la torre: el bosque (pajaros) baja. Sin allocations.</summary>
        private void TickAmbienceMix()
        {
            if (listener != null && Time.unscaledTime >= nextIndoorCheck)
            {
                nextIndoorCheck = Time.unscaledTime + AmbienceMix.IndoorCheck;
                var tower = World.TowerTutorial.Instance;
                indoors = tower != null && World.Map.TutorialRules.InsideTower(tower.transform.InverseTransformPoint(listener.position));
            }
            SnapAmbienceMix();
            float dt = Time.unscaledDeltaTime;
            float emitters = AmbienceMix.Step(emitterMix, AmbienceMix.EmittersTarget(UI.MainMenu.IsActive), dt);
            float bed = AmbienceMix.Step(bedMix, AmbienceMix.BedTarget(indoors), dt);
            if (bed != bedMix) { bedMix = bed; RefreshBackground(windSource, windCue, bedMix); }
            if (emitters == emitterMix) return;
            emitterMix = emitters;
            foreach (var pair in loops)
            {
                if (!(pair.Key is AmbientEmitter)) continue;
                LoopVoice loop = pair.Value;
                if (loop.source != null && loop.cue != null) loop.source.volume = LoopVolume(pair.Key, loop);
            }
        }

        /// <summary>Menu abierto en medio del juego (pausa): la musica baja; al volver, sube.</summary>
        private void OnMenuChanged(bool pausedMenu) => duckTarget = pausedMenu ? pausedMusic : 1f;

        private void OnApplicationFocus(bool focus) => SetMusicPaused(!focus);
        private void OnApplicationPause(bool paused) => SetMusicPaused(paused);

        private void SetMusicPaused(bool paused)
        {
            if (musicPaused == paused) return;
            musicPaused = paused;
            for (int i = 0; i < musicDeck.Length; i++) PauseSource(musicDeck[i], paused);
            PauseSource(musicSource, paused);
        }

        private static void PauseSource(AudioSource source, bool paused)
        {
            if (source == null) return;
            if (paused) source.Pause();
            else source.UnPause();
        }

        private float MusicVolume() => musicPlaylistCue.volume * VolumeOf(musicPlaylistCue.category) * duck;

        /// <summary>
        /// Con dos o mas clips en el cue de musica: el primero suena una vez (intro) y despues los demas se alternan en
        /// bucle (MusicPlaylist). Sigue sonando igual en el menu y en el juego (misma escena).
        /// </summary>
        private bool StartPlaylist()
        {
            var cue = library != null ? library.Get(musicCue) : null;
            if (cue == null || cue.clips == null || cue.clips.Length < 2) return false;
            musicPlaylistCue = cue;
            for (int i = 0; i < musicDeck.Length; i++)
            {
                var go = new GameObject($"Music_{i}");
                go.transform.SetParent(transform, false);
                var source = go.AddComponent<AudioSource>();
                Configure(source, cue, 1f);
                source.pitch = 1f;
                source.loop = false;
                source.playOnAwake = false;
                source.priority = 0;   // la musica nunca se virtualiza
                musicDeck[i] = source;
            }
            musicIndex = MusicPlaylist.Next(-1, cue.clips.Length);
            musicActive = 0;
            var first = musicDeck[0];
            first.clip = cue.clips[musicIndex];
            first.volume = MusicVolume();
            first.Play();
            return true;
        }

        /// <summary>Pasa al tema siguiente un poco antes de que termine el actual, con fundido cruzado. Sin GC.</summary>
        private void TickPlaylist()
        {
            if (musicPlaylistCue == null || musicPaused) return;
            AudioSource current = musicDeck[musicActive];
            if (current == null) return;
            if (musicFade >= 0f)
            {
                musicFade += Time.unscaledDeltaTime / Mathf.Max(0.01f, musicCrossfade);
                float t = Mathf.Clamp01(musicFade);
                float v = MusicVolume();
                AudioSource previous = musicDeck[1 - musicActive];
                current.volume = v * t;
                if (previous != null) previous.volume = v * (1f - t);
                if (t >= 1f)
                {
                    musicFade = -1f;
                    if (previous != null) previous.Stop();
                }
                return;
            }
            AudioClip clip = current.clip;
            if (clip == null) return;
            float remaining = clip.length - current.time;
            if (current.isPlaying && remaining > musicCrossfade) return;
            // Toca el siguiente: entra en la otra fuente y se cruzan los volumenes.
            musicIndex = MusicPlaylist.Next(musicIndex, musicPlaylistCue.clips.Length);
            musicActive = 1 - musicActive;
            AudioSource next = musicDeck[musicActive];
            next.clip = musicPlaylistCue.clips[musicIndex];
            next.volume = 0f;
            next.Play();
            musicFade = 0f;
        }

        /// <summary>Fundido de la musica hacia el volumen de pausa o el normal (solo mientras cambia).</summary>
        private void TickDuck()
        {
            if (Mathf.Approximately(duck, duckTarget)) return;
            duck = Mathf.MoveTowards(duck, duckTarget, Time.unscaledDeltaTime * 1.5f);
            if (musicPlaylistCue != null && musicFade < 0f && musicDeck[musicActive] != null) musicDeck[musicActive].volume = MusicVolume();
            RefreshBackground(musicSource, musicCue, duck);
        }

        private void RefreshBackground(AudioSource source, string id, float scale)
        {
            var cue = library != null ? library.Get(id) : null;
            if (source != null && cue != null) source.volume = cue.volume * VolumeOf(cue.category) * scale;
        }

        private void Start()
        {
            if (!StartPlaylist()) musicSource = Background(musicCue);
            windSource = Background(windCue);
        }

        private void Update()
        {
            TickPlaylist();
            TickDuck();
            TickAmbienceMix();
            if (listener == null && Time.unscaledTime >= nextListenerSearch)
            {
                nextListenerSearch = Time.unscaledTime + ListenerRetrySeconds;
                var l = FindAnyObjectByType<AudioListener>();
                if (l != null) listener = l.transform;
            }
            if (syntheticBirds && listener != null && Time.time >= nextBird)
            {
                nextBird = Time.time + Random.Range(birdInterval.x, birdInterval.y);
                Vector2 r = Random.insideUnitCircle.normalized * Random.Range(8f, 25f);
                Play(birdCue, listener.position + new Vector3(r.x, Random.Range(3f, 8f), r.y));
            }
        }

        public float VolumeOf(SoundCategory category)
        {
            switch (category)
            {
                // El volumen general lo aplica AudioListener.volume (GrimoireOptions.MasterVolume); aca solo musica y efectos.
                case SoundCategory.Music: return master * music * Learning.GrimoireOptions.MusicVolume;
                case SoundCategory.Ambience: return master * ambience * Learning.GrimoireOptions.EffectsVolume;
                default: return master * sfx * Learning.GrimoireOptions.EffectsVolume;
            }
        }

        /// <summary>Sonido suelto en un punto del mundo (o 2D si el cue lo es).</summary>
        public void Play(string id, Vector3 position, float volumeScale = 1f) => PlayCue(id, position, volumeScale, false);

        /// <summary>Sonido de interfaz o de algo que se tiene en la mano (libros, descubrimientos): siempre 2D, sin buscar el oyente.</summary>
        public void Play2D(string id, float volumeScale = 1f) => PlayCue(id, Vector3.zero, volumeScale, true);

        private void PlayCue(string id, Vector3 position, float volumeScale, bool flat)
        {
            var cue = library != null ? library.Get(id) : null;
            var clip = cue?.Pick();
            if (clip == null) return;
            for (int i = 0; i < pool.Length; i++) poolBusy[i] = pool[i].isPlaying;
            int slot = VoicePoolMath.Pick(poolBusy, poolPriority, poolStarted, cue.priority, next);
            if (slot < 0) return;   // todo ocupado con sonidos mas importantes
            next = (slot + 1) % pool.Length;
            var source = pool[slot];
            poolPriority[slot] = cue.priority;
            poolStarted[slot] = Time.unscaledTime;
            Configure(source, cue, volumeScale);
            if (flat) source.spatialBlend = 0f;
            source.transform.position = position;
            source.clip = clip;
            source.loop = false;
            source.Play();
        }

        /// <summary>Loop pegado a un objeto (uno por clave). Si ya suena, no hace nada.</summary>
        public void StartLoop(Object key, string id, Transform follow, float volumeScale = 1f)
        {
            if (key == null || loops.TryGetValue(key, out var existing) && existing.source != null) return;
            var cue = library != null ? library.Get(id) : null;
            var clip = cue?.Pick();
            if (clip == null || follow == null) return;
            var go = new GameObject($"Loop_{id}");
            go.transform.SetParent(follow, false);
            var source = go.AddComponent<AudioSource>();
            Configure(source, cue, volumeScale);
            if (key is AmbientEmitter) { SnapAmbienceMix(); source.volume *= emitterMix; }   // audio21: con el menu abierto nace bajo
            source.clip = clip;
            source.loop = true;
            source.time = Random.Range(0f, clip.length);
            source.Play();
            loops[key] = new LoopVoice { source = source, cue = cue, scale = volumeScale };
        }

        /// <summary>audio21: el loop de <paramref name="key"/> está sonando.</summary>
        public bool IsLooping(Object key) => key != null && loops.TryGetValue(key, out var loop) && loop.source != null;

        /// <summary>audio21: cambia el volumen de un loop que ya suena (el incendio crece o se achica). Sin allocations.</summary>
        public void SetLoopVolume(Object key, float volumeScale)
        {
            if (key == null || !loops.TryGetValue(key, out var loop) || loop.source == null || loop.cue == null) return;
            loop.scale = volumeScale;
            loop.source.volume = LoopVolume(key, loop);
            loops[key] = loop;
        }

        /// <summary>audio21: el oyente (camara del jugador), o null mientras no aparece.</summary>
        public Transform Listener => listener;

        public void StopLoop(Object key)
        {
            // audio21: ReferenceEquals, no ==: si el objeto ya se destruyó igual hay que sacar su entrada (si no, queda colgada).
            if (ReferenceEquals(key, null) || !loops.TryGetValue(key, out var loop)) return;
            loops.Remove(key);
            if (loop.source != null) Destroy(loop.source.gameObject);
        }

        private AudioSource Background(string id)
        {
            var cue = library != null ? library.Get(id) : null;
            var clip = cue?.Pick();
            if (clip == null) return null;
            var go = new GameObject($"Background_{id}");
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            Configure(source, cue, 1f);
            source.clip = clip;
            source.loop = true;
            source.priority = 0;
            source.Play();
            return source;
        }

        private void Configure(AudioSource source, SoundCue cue, float volumeScale)
        {
            source.volume = cue.volume * volumeScale * VolumeOf(cue.category);
            source.pitch = Random.Range(cue.pitch.x, cue.pitch.y);
            source.spatialBlend = cue.spatialBlend;
            source.minDistance = cue.minDistance;
            source.maxDistance = cue.maxDistance;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.dopplerLevel = 0f;
            source.priority = VoicePoolMath.UnityPriority(cue.priority);
        }
    }
}
