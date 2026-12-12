using UnityEngine;

namespace OfisChibi.Player
{
    // Movement tuning lives in an asset, so it can be changed in the Inspector without touching code.
    [CreateAssetMenu(menuName = "OfisChibi/Player Movement Config", fileName = "PlayerMovementConfig")]
    public class PlayerMovementConfig : ScriptableObject
    {
        [Tooltip("Top walking speed in tiles per second.")]
        public float maxSpeed = 3.5f;

        [Tooltip("How fast the player reaches max speed (tiles/s per second). Higher = snappier start.")]
        public float acceleration = 28f;

        [Tooltip("How fast the player stops when the key is released. Higher = less sliding.")]
        public float deceleration = 36f;
    }
}
