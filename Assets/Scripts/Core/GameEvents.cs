using System;
using UnityEngine;

namespace OfisChibi.Core
{
    // Game-wide events. Systems raise them; the HUD and the game-state manager listen.
    // Nobody polls every frame.
    public static class GameEvents
    {
        // An NPC caught the player. The argument is the NPC that did it.
        public static event Action<GameObject> PlayerCaught;

        public static void RaisePlayerCaught(GameObject npc) => PlayerCaught?.Invoke(npc);
    }
}
