using UnityEngine;

namespace OfisChibi.Audio
{
    // Plays short sound effects from a small pool of AudioSources, at the saved effect volume.
    // One per scene; others call SfxPlayer.Play(clip).
    public class SfxPlayer : MonoBehaviour
    {
        [SerializeField] int voices = 8;

        static SfxPlayer instance;
        AudioSource[] sources;
        int next;

        void Awake()
        {
            instance = this;
            sources = new AudioSource[voices];
            for (int i = 0; i < voices; i++)
            {
                sources[i] = gameObject.AddComponent<AudioSource>();
                sources[i].playOnAwake = false;
            }
        }

        void OnDestroy() { if (instance == this) instance = null; }

        public static void Play(AudioClip clip, float volume = 1f)
        {
            if (instance == null || clip == null) return;
            var source = instance.sources[instance.next];
            instance.next = (instance.next + 1) % instance.sources.Length; // oldest voice is reused
            source.volume = volume * AudioSettingsStore.Get(VolumeChannel.Sfx);
            source.clip = clip;
            source.Play();
        }
    }
}
