using System;
using UnityEngine;

namespace OfisChibi.AI
{
    // Sounds in the level (microwave DING, copier) are sent here; every NPC's ears listen.
    // The noise maker does not need to know which NPCs exist.
    public static class NoiseBus
    {
        public static event Action<Vector2, float> NoiseMade;

        public static void Emit(Vector2 position, float radius) => NoiseMade?.Invoke(position, radius);
    }
}
