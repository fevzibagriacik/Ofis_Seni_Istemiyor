using System;
using UnityEngine;

namespace OfisChibi.Audio
{
    public enum VolumeChannel { Music, Sfx }

    // Music and effect volumes, saved between sessions (PlayerPrefs).
    // Sliders write here; music and effect players listen to Changed.
    public static class AudioSettingsStore
    {
        const string MusicKey = "volume.music";
        const string SfxKey = "volume.sfx";

        public static event Action Changed;

        public static float Get(VolumeChannel channel) =>
            channel == VolumeChannel.Music ? PlayerPrefs.GetFloat(MusicKey, 0.6f) : PlayerPrefs.GetFloat(SfxKey, 0.8f);

        public static void Set(VolumeChannel channel, float value)
        {
            PlayerPrefs.SetFloat(channel == VolumeChannel.Music ? MusicKey : SfxKey, Mathf.Clamp01(value));
            Changed?.Invoke();
        }
    }
}
