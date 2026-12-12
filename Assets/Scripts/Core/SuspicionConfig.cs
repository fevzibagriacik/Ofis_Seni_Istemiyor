using UnityEngine;

namespace OfisChibi.Core
{
    // How fast the boss's patience runs out.
    [CreateAssetMenu(menuName = "OfisChibi/Suspicion Config", fileName = "SuspicionConfig")]
    public class SuspicionConfig : ScriptableObject
    {
        public float max = 100f;
        [Tooltip("Gained per second for each NPC that is chasing the player.")]
        public float risePerChaser = 12f;
        [Tooltip("Lost per second while nobody is chasing.")]
        public float decayPerSecond = 2f;
        [Tooltip("Added at once when an NPC catches the player.")]
        public float catchPenalty = 40f;
    }
}
