using UnityEngine;

namespace OfisChibi.AI
{
    public enum ExcuseReaction { TakeNotes, Retreat }

    // Everything that makes one NPC type different from another. One asset per type
    // (NpcConfig_Micromanager, NpcConfig_HR); tune them in the Inspector.
    [CreateAssetMenu(menuName = "OfisChibi/NPC Config", fileName = "NpcConfig")]
    public class NpcConfig : ScriptableObject
    {
        [Header("Movement (tiles per second)")]
        public float walkSpeed = 1.6f;
        public float chaseSpeed = 2.8f;

        [Header("Sight")]
        [Tooltip("How far the NPC can see, in tiles.")]
        public float viewDistance = 5f;
        [Tooltip("Width of the view cone in degrees.")]
        public float viewAngle = 110f;
        [Tooltip("Closer than this the NPC notices you in any direction (if no wall is between).")]
        public float nearSenseDistance = 1.2f;

        [Header("Hearing")]
        [Tooltip("Multiplies the radius of every noise. 1 = normal ears, 1.5 = hears from farther.")]
        public float hearingMultiplier = 1f;

        [Header("Timing (seconds)")]
        public float investigateWait = 2.5f;
        [Tooltip("How long the NPC keeps chasing after losing sight of the player.")]
        public float giveUpAfter = 2f;
        public float distractedTime = 3f;
        public float repathInterval = 0.3f;

        [Header("Catching")]
        public float catchDistance = 0.7f;

        [Header("Personality")]
        [Tooltip("If true, pretending to work at a desk (Meşgul Taklidi) fools this NPC.")]
        public bool fooledByBusyFake = true;
        [Tooltip("What happens when an excuse note hits this NPC.")]
        public ExcuseReaction excuseReaction = ExcuseReaction.TakeNotes;
    }
}
