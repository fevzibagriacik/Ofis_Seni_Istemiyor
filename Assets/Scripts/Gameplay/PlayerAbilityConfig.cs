using UnityEngine;

namespace OfisChibi.Gameplay
{
    // Tuning for the player's tricks: pockets, Caffeine Dash, excuse throw, interaction reach.
    [CreateAssetMenu(menuName = "OfisChibi/Player Ability Config", fileName = "PlayerAbilityConfig")]
    public class PlayerAbilityConfig : ScriptableObject
    {
        [Header("Pockets")]
        public int maxCaffeine = 3;
        [Tooltip("At most 3 excuse notes (teslim/001 map notes).")]
        public int maxExcuses = 3;

        [Header("Caffeine Dash")]
        public float dashSpeedMultiplier = 2.3f;
        public float dashDuration = 0.35f;
        public float dashCooldown = 0.6f;

        [Header("Excuse throw")]
        public float throwSpeed = 8f;
        [Tooltip("Tiles the note flies before it drops.")]
        public float throwRange = 6f;
        [Tooltip("A dropped note makes a small sound NPCs can hear (HR walks over to look).")]
        public float dropNoiseRadius = 3f;

        [Header("Interaction")]
        [Tooltip("How close the player must be to use a desk, microwave, copier or coffee machine.")]
        public float interactRadius = 1f;
    }
}
