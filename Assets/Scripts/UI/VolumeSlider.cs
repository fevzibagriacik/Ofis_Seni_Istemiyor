using OfisChibi.Audio;
using UnityEngine;
using UnityEngine.UI;

namespace OfisChibi.UI
{
    // A slider for the music or the effect volume.
    [RequireComponent(typeof(Slider))]
    public class VolumeSlider : MonoBehaviour
    {
        [SerializeField] VolumeChannel channel;

        Slider slider;

        void Awake() => slider = GetComponent<Slider>();

        void OnEnable()
        {
            slider.SetValueWithoutNotify(AudioSettingsStore.Get(channel));
            slider.onValueChanged.AddListener(OnChanged);
        }

        void OnDisable() => slider.onValueChanged.RemoveListener(OnChanged);

        void OnChanged(float value) => AudioSettingsStore.Set(channel, value);
    }
}
