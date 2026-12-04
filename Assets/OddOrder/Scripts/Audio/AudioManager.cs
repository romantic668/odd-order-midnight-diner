using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace OddOrder
{
    /// <summary>The three things the player can hear. Each has its own volume and mute in Settings.</summary>
    public enum AudioBus { Music, Gameplay, Ui }

    /// <summary>
    /// The game's mixer, written in code. Three buses (music, gameplay sounds, UI sounds) each with their own
    /// sources, saved volume and mute; a limit on how often and how many copies of one sound can play, and a
    /// crowd-based gain so a busy kitchen never gets louder than a quiet one; music ducking under stingers; and
    /// a clean crossfade between the menu bed and the shift bed. Uses recorded clips from the database when
    /// present and synthesised placeholders otherwise.
    /// </summary>
    /// <remarks>
    /// This is deliberately not a Unity AudioMixer asset: mixer groups cannot be authored reliably from code,
    /// and everything a mixer would do here (per-bus volume and mute, ducking, a ceiling) is done below. If an
    /// audio designer wants a mixer, route the sources created in <see cref="CreateSource"/> into it.
    /// </remarks>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [SerializeField] private GameDatabase database;

        [Header("Base levels (the player's sliders scale these)")]
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.85f;
        [SerializeField, Range(0f, 1f)] private float uiVolume = 0.8f;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.42f;

        [Header("Limiting")]
        [Tooltip("The same sound cannot start again within this many seconds.")]
        [SerializeField, Min(0f)] private float minRepeatSeconds = 0.05f;
        [Tooltip("Most copies of one gameplay sound that may play at the same time.")]
        [SerializeField, Min(1)] private int maxCopiesPerSound = 3;
        [Tooltip("Each extra sound playing lowers the next one a little, so busy moments stay at a steady loudness.")]
        [SerializeField, Min(0f)] private float crowdGainSlope = 0.35f;

        [Header("Music")]
        [SerializeField, Min(0.1f)] private float crossfadeSeconds = 1.4f;

        private const int GameplayVoices = 10;
        private const int UiVoices = 3;

        private class Voice
        {
            public AudioSource source;
            public Sfx id;
            public float startedAt;
        }

        private readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
        private readonly Dictionary<Sfx, float> lastStarted = new Dictionary<Sfx, float>();
        private readonly List<Voice> gameplayVoices = new List<Voice>();
        private readonly List<Voice> uiVoices = new List<Voice>();
        private AudioSource loopSource;
        private AudioSource menuMusic;
        private AudioSource shiftMusic;

        private MusicScene scene = MusicScene.Menu;
        private float menuLevel = 1f;
        private float shiftLevel;
        private float musicPitchTarget = 1f;
        private float pauseDuck = 1f;
        private float duck = 1f;
        private float duckHoldUntil;
        private float duckDepth = 1f;

        public MusicScene Scene => scene;
        /// <summary>True once the music beds are synthesised or assigned (they are built off the main thread).</summary>
        public bool MusicReady { get; private set; }
        /// <summary>Current gain of a bus including the player's volume and mute, 0..1.</summary>
        public float BusGain(AudioBus bus)
        {
            var s = SaveSystem.Settings;
            switch (bus)
            {
                case AudioBus.Music: return s.musicOn ? Curve(s.musicVolume) * musicVolume : 0f;
                case AudioBus.Ui: return s.soundOn ? Curve(s.soundVolume) * uiVolume : 0f;
                default: return s.soundOn ? Curve(s.soundVolume) * sfxVolume : 0f;
            }
        }

        /// <summary>Slider position to loudness: squared, so the lower half of a slider is still usable.</summary>
        public static float Curve(float slider) => Mathf.Clamp01(slider) * Mathf.Clamp01(slider);

        public static AudioBus BusOf(Sfx id) => id == Sfx.UiTap || id == Sfx.UiBack || id == Sfx.Toggle ? AudioBus.Ui : AudioBus.Gameplay;

        public void Configure(GameDatabase db) => database = db;

        private void Awake()
        {
            Instance = this;

            for (int i = 0; i < GameplayVoices; i++) gameplayVoices.Add(new Voice { source = CreateSource("Gameplay Sfx " + i, false) });
            for (int i = 0; i < UiVoices; i++) uiVoices.Add(new Voice { source = CreateSource("Ui Sfx " + i, false) });
            loopSource = CreateSource("Cooking Loop", true);
            menuMusic = CreateSource("Music Menu", true);
            shiftMusic = CreateSource("Music Shift", true);
            menuMusic.priority = 0;
            shiftMusic.priority = 0;

            foreach (Sfx id in System.Enum.GetValues(typeof(Sfx)))
                clips[id] = FindOverride(id) ?? ProceduralAudio.Build(id);
        }

        private void OnEnable() => SaveSystem.SettingsChanged += ApplySettings;
        private void OnDisable() => SaveSystem.SettingsChanged -= ApplySettings;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private IEnumerator Start()
        {
            ApplySettings();
            // The scene gets its first frame before the music is built.
            yield return null;

            var library = database != null ? database.audio : null;
            yield return BuildBed(MusicScene.Menu, library != null ? library.menuMusic : null, menuMusic);
            yield return BuildBed(MusicScene.Shift, library != null ? library.music : null, shiftMusic);
            MusicReady = true;
            ApplySettings();
        }

        /// <summary>Uses the recorded clip when assigned, otherwise synthesises the placeholder on a worker thread.</summary>
        private IEnumerator BuildBed(MusicScene which, AudioClip recorded, AudioSource target)
        {
            if (recorded != null)
            {
                target.clip = recorded;
                yield break;
            }

            var task = Task.Run(() => ProceduralAudio.BuildMusicSamples(which));
            while (!task.IsCompleted) yield return null;
            if (task.IsFaulted)
            {
                Debug.LogWarning("[OddOrder] Placeholder music could not be built: " + task.Exception?.GetBaseException().Message);
                yield break;
            }
            if (this == null) yield break;
            target.clip = ProceduralAudio.ToClip(which == MusicScene.Menu ? "DinerMenuLoop" : "DinerLoop", task.Result);
        }

        private AudioSource CreateSource(string sourceName, bool loop)
        {
            var go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            return source;
        }

        private AudioClip FindOverride(Sfx id)
        {
            if (database == null || database.audio == null || database.audio.sfx == null) return null;
            foreach (var entry in database.audio.sfx)
                if (entry.id == id && entry.clip != null) return entry.clip;
            return null;
        }

        // ------------------------------------------------------------------ settings

        private void ApplySettings()
        {
            float gameplay = BusGain(AudioBus.Gameplay);
            loopSource.mute = gameplay <= 0f;
            loopSource.volume = gameplay * loopScale;
            UpdateMusic(0f);
        }

        private float loopScale = 0.6f;

        // --------------------------------------------------------------------- music

        /// <summary>Crossfades to the menu bed or the shift bed. Calling it again with the same scene does nothing.</summary>
        public void SetMusicScene(MusicScene next) => scene = next;

        private void Update()
        {
            // Unscaled so the music keeps breathing while the game is paused.
            UpdateMusic(Time.unscaledDeltaTime);
        }

        private void UpdateMusic(float dt)
        {
            // Duck: dip under a stinger, hold, then recover.
            float duckTarget = Time.unscaledTime < duckHoldUntil ? duckDepth : 1f;
            duck = dt <= 0f ? duck : Mathf.MoveTowards(duck, duckTarget, dt * (duckTarget < duck ? 6f : 0.9f));

            float fade = dt / Mathf.Max(0.1f, crossfadeSeconds);
            menuLevel = Mathf.MoveTowards(menuLevel, scene == MusicScene.Menu ? 1f : 0f, fade);
            shiftLevel = Mathf.MoveTowards(shiftLevel, scene == MusicScene.Shift ? 1f : 0f, fade);

            float bus = BusGain(AudioBus.Music) * duck * pauseDuck;
            DriveBed(menuMusic, menuLevel, bus, dt);
            DriveBed(shiftMusic, shiftLevel, bus, dt);

            // Gameplay loop (cooking) follows the sound volume live, too.
            float gameplay = BusGain(AudioBus.Gameplay);
            loopSource.mute = gameplay <= 0f;
            loopSource.volume = gameplay * loopScale;
        }

        private void DriveBed(AudioSource bed, float level, float bus, float dt)
        {
            if (bed == null || bed.clip == null) return;
            bool audible = bus > 0.0005f && level > 0.001f;
            if (audible)
            {
                if (!bed.isPlaying) bed.Play();
                bed.pitch = dt <= 0f ? bed.pitch : Mathf.MoveTowards(bed.pitch, musicPitchTarget, dt * 0.6f);
                bed.volume = bus * level;
            }
            else if (bed.isPlaying)
            {
                bed.Stop();
            }
        }

        /// <summary>Briefly lowers the music so a stinger is heard clearly (0.5 = half volume for the given time).</summary>
        public void DuckMusic(float depth = 0.5f, float seconds = 1.1f)
        {
            duckDepth = Mathf.Clamp(depth, 0.1f, 1f);
            duckHoldUntil = Mathf.Max(duckHoldUntil, Time.unscaledTime + seconds);
        }

        // ----------------------------------------------------------------------- sfx

        /// <summary>Sounds that deserve the music stepping aside for a moment.</summary>
        private static bool IsStinger(Sfx id) =>
            id == Sfx.EventSting || id == Sfx.CriticSting || id == Sfx.RushBell || id == Sfx.PowerDown || id == Sfx.PowerUp
            || id == Sfx.ShiftComplete || id == Sfx.Perfect || id == Sfx.Walkout;

        public void Play(Sfx id, float volume = 1f, float pitch = 1f)
        {
            var bus = BusOf(id);
            float gain = BusGain(bus);
            if (gain <= 0f) return;
            if (!clips.TryGetValue(id, out var clip) || clip == null) return;

            float now = Time.unscaledTime;
            if (lastStarted.TryGetValue(id, out float last) && now - last < minRepeatSeconds) return;

            var voices = bus == AudioBus.Ui ? uiVoices : gameplayVoices;

            // Limit copies of the same sound, and count what is playing right now.
            int sameCopies = 0;
            int active = 0;
            Voice idle = null;
            Voice oldest = null;
            foreach (var voice in voices)
            {
                if (!voice.source.isPlaying)
                {
                    if (idle == null) idle = voice;
                    continue;
                }
                active++;
                if (voice.id == id) sameCopies++;
                if (oldest == null || voice.startedAt < oldest.startedAt) oldest = voice;
            }
            int copyLimit = bus == AudioBus.Ui ? 1 : maxCopiesPerSound;
            if (sameCopies >= copyLimit) return;

            var chosen = idle ?? oldest;
            if (chosen == null) return;

            // Steady loudness: every sound already playing lowers this one a little.
            float crowd = 1f / Mathf.Sqrt(1f + crowdGainSlope * active);
            var source = chosen.source;
            source.pitch = pitch;
            source.volume = Mathf.Clamp01(gain * volume * crowd);
            source.clip = clip;
            source.Play();
            chosen.id = id;
            chosen.startedAt = now;
            lastStarted[id] = now;

            if (IsStinger(id)) DuckMusic(id == Sfx.Walkout ? 0.7f : 0.5f, clip.length * 0.9f);
        }

        /// <summary>Null-safe shortcut used all over the game.</summary>
        public static void PlaySfx(Sfx id, float volume = 1f, float pitch = 1f)
        {
            if (Instance != null) Instance.Play(id, volume, pitch);
        }

        public void StartLoop(Sfx id, float volume = 0.6f)
        {
            if (!clips.TryGetValue(id, out var clip) || clip == null) return;
            loopScale = volume;
            loopSource.clip = clip;
            loopSource.volume = BusGain(AudioBus.Gameplay) * loopScale;
            loopSource.Play();
        }

        public void StopLoop()
        {
            if (loopSource != null && loopSource.isPlaying) loopSource.Stop();
        }

        /// <summary>Pause keeps time frozen; this pauses or resumes the cooking loop and softens the music with it.</summary>
        public void SetGameplayPaused(bool paused)
        {
            if (paused) loopSource.Pause(); else loopSource.UnPause();
            pauseDuck = paused ? 0.45f : 1f;
        }

        /// <summary>Used by the power-outage event: the jukebox winds down, then back up.</summary>
        public void SetMusicWarp(float pitch) => musicPitchTarget = Mathf.Clamp(pitch, 0.5f, 1.2f);

        public void ResetMix()
        {
            StopLoop();
            musicPitchTarget = 1f;
            pauseDuck = 1f;
            duckHoldUntil = 0f;
        }
    }
}
