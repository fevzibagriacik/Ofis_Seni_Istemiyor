using System.Collections;
using UnityEngine;

namespace OfisChibi.Audio
{
    // Background music with two moods: calm while sneaking, tense while someone chases the player.
    // Switching crossfades between two AudioSources. Volume follows the music slider.
    public class MusicPlayer : MonoBehaviour
    {
        [SerializeField] AudioClip calm;
        [SerializeField] AudioClip tense;
        [SerializeField] float fadeTime = 0.8f;

        AudioSource calmSource, tenseSource;
        float calmWeight = 1f;
        Coroutine fade;

        public bool IsTense { get; private set; }

        void Awake()
        {
            calmSource = CreateSource(calm);
            tenseSource = tense != null ? CreateSource(tense) : null;
            Apply();
        }

        void OnEnable() => AudioSettingsStore.Changed += Apply;
        void OnDisable() => AudioSettingsStore.Changed -= Apply;

        AudioSource CreateSource(AudioClip clip)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.Play();
            return source;
        }

        public void SetTense(bool tenseNow)
        {
            if (tenseNow == IsTense || tenseSource == null) return;
            IsTense = tenseNow;
            if (fade != null) StopCoroutine(fade);
            fade = StartCoroutine(Fade(tenseNow ? 0f : 1f));
        }

        // Unscaled time, so the music still fades when the game is paused or over.
        IEnumerator Fade(float target)
        {
            while (!Mathf.Approximately(calmWeight, target))
            {
                calmWeight = Mathf.MoveTowards(calmWeight, target, Time.unscaledDeltaTime / fadeTime);
                Apply();
                yield return null;
            }
        }

        void Apply()
        {
            float volume = AudioSettingsStore.Get(VolumeChannel.Music);
            calmSource.volume = volume * calmWeight;
            if (tenseSource != null) tenseSource.volume = volume * (1f - calmWeight);
        }
    }
}
