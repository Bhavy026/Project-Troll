using System.Collections.Generic;
using UnityEngine;

namespace ProjectTroll.Audio
{
    /// <summary>All clips by name. One asset at Resources/AudioLibrary, written by Build All Levels.</summary>
    public class AudioLibrary : ScriptableObject
    {
        public List<AudioClip> sfx = new List<AudioClip>();
        public List<AudioClip> music = new List<AudioClip>();

        private Dictionary<string, AudioClip> sfxByName, musicByName;

        public AudioClip Sfx(string name) => Lookup(ref sfxByName, sfx, name);
        public AudioClip Music(string name) => Lookup(ref musicByName, music, name);

        private static AudioClip Lookup(ref Dictionary<string, AudioClip> map, List<AudioClip> list, string name)
        {
            if (map == null)
            {
                map = new Dictionary<string, AudioClip>();
                foreach (var c in list) if (c != null) map[c.name] = c;
            }
            return name != null && map.TryGetValue(name, out var clip) ? clip : null;
        }

        private static AudioLibrary instance;
        public static AudioLibrary Get() => instance != null ? instance : instance = Resources.Load<AudioLibrary>("AudioLibrary");
    }
}
