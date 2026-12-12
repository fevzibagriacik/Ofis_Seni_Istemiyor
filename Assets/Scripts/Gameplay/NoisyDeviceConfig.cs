using UnityEngine;

namespace OfisChibi.Gameplay
{
    // Settings of a device that makes noise when used (microwave DING, copier jam).
    [CreateAssetMenu(menuName = "OfisChibi/Noisy Device Config", fileName = "NoisyDeviceConfig")]
    public class NoisyDeviceConfig : ScriptableObject
    {
        [Tooltip("Seconds it runs before the noise (the player's head start to walk away).")]
        public float runTime = 2f;
        [Tooltip("How far the noise carries, in tiles.")]
        public float noiseRadius = 9f;
        [Tooltip("How long the 'ding' / 'jammed' picture stays.")]
        public float alertTime = 1.5f;
        [Tooltip("Seconds before the device can be used again.")]
        public float cooldown = 6f;

        [Header("Sound")]
        public AudioClip runSound;
        public AudioClip alertSound;
    }
}
