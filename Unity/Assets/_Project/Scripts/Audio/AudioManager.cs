using UnityEngine;

namespace ProjectTroll.Audio
{
    /// <summary>
    /// Plays music and sound effects. Lives across scenes. Mixing is three volume buses
    /// (master, music, sfx) taken from the save's settings; music crossfades between tracks
    /// and ducks slightly under the pause menu. Holds the scene's only AudioListener.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private const int Voices = 10;
        private const float CrossfadeTime = 0.8f;

        public static AudioManager Instance { get; private set; }

        public float MasterVolume { get; private set; } = 1f;
        public float MusicVolume { get; private set; } = 0.8f;
        public float SfxVolume { get; private set; } = 1f;
        public string CurrentMusic { get; private set; }
        public string LastSfx { get; private set; }
        /// <summary>The last few sound effects requested, newest last (for tests and debugging).</summary>
        public System.Collections.Generic.IReadOnlyList<string> RecentSfx => recent;
        private readonly System.Collections.Generic.List<string> recent = new System.Collections.Generic.List<string>();
        public bool Ducked { get; set; }

        private AudioSource[] musicSources;
        private int activeMusic;
        private float fade = 1f;
        private AudioSource[] voices;
        private int nextVoice;
        private AudioLibrary library;

        public static AudioManager Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("Audio Manager");
            DontDestroyOnLoad(go);
            return go.AddComponent<AudioManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            library = AudioLibrary.Get();
            gameObject.AddComponent<AudioListener>();
            musicSources = new AudioSource[2];
            for (int i = 0; i < 2; i++)
            {
                musicSources[i] = gameObject.AddComponent<AudioSource>();
                musicSources[i].loop = true;
                musicSources[i].playOnAwake = false;
                musicSources[i].ignoreListenerPause = true;
            }
            voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
                voices[i].ignoreListenerPause = true;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetVolumes(float master, float music, float sfx)
        {
            MasterVolume = Mathf.Clamp01(master);
            MusicVolume = Mathf.Clamp01(music);
            SfxVolume = Mathf.Clamp01(sfx);
            ApplyMusicVolume();
        }

        public void PlayMusic(string track)
        {
            if (track == CurrentMusic) return;
            CurrentMusic = track;
            var clip = library != null ? library.Music(track) : null;
            activeMusic = 1 - activeMusic;
            var src = musicSources[activeMusic];
            src.clip = clip;
            if (clip != null) src.Play(); else src.Stop();
            fade = 0f;
            ApplyMusicVolume();
        }

        public void Play(string name, float volume = 1f, float pitch = 1f)
        {
            LastSfx = name;
            recent.Add(name);
            if (recent.Count > 8) recent.RemoveAt(0);
            var clip = library != null ? library.Sfx(name) : null;
            if (clip == null) return;
            var v = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            v.clip = clip;
            v.pitch = pitch;
            v.volume = volume * SfxVolume * MasterVolume;
            v.Play();
        }

        private void Update()
        {
            if (fade < 1f)
            {
                fade = Mathf.Min(1f, fade + Time.unscaledDeltaTime / CrossfadeTime);
                ApplyMusicVolume();
                if (fade >= 1f) musicSources[1 - activeMusic].Stop();
            }
            else ApplyMusicVolume();
        }

        private void ApplyMusicVolume()
        {
            if (musicSources == null) return;
            float bus = MusicVolume * MasterVolume * (Ducked ? 0.45f : 1f) * 0.7f;
            musicSources[activeMusic].volume = bus * fade;
            musicSources[1 - activeMusic].volume = bus * (1f - fade);
        }
    }

    /// <summary>Fire-and-forget sound effects from gameplay code; silent if there is no AudioManager.</summary>
    public static class GameAudio
    {
        public static void Play(string name, float volume = 1f, float pitch = 1f)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.Play(name, volume, pitch);
        }

        /// <summary>Slight random pitch so repeated sounds don't feel mechanical.</summary>
        public static void PlayVaried(string name, float volume = 1f) =>
            Play(name, volume, Random.Range(0.93f, 1.07f));
    }
}
