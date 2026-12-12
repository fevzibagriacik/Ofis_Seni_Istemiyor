using OfisChibi.Audio;
using UnityEngine;
using UnityEngine.UI;

namespace OfisChibi.UI
{
    // Click sound for a UI button.
    [RequireComponent(typeof(Button))]
    public class ButtonSound : MonoBehaviour
    {
        [SerializeField] AudioClip click;

        void Awake() => GetComponent<Button>().onClick.AddListener(() => SfxPlayer.Play(click));
    }
}
