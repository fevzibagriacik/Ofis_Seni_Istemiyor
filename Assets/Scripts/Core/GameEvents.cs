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
        // The player reached the elevator with the signed form.
        public static event Action LevelCompleted;
        // The suspicion bar is full: game over.
        public static event Action SuspicionFull;

        public static void RaisePlayerCaught(GameObject npc) => PlayerCaught?.Invoke(npc);
        public static void RaiseLevelCompleted() => LevelCompleted?.Invoke();
        public static void RaiseSuspicionFull() => SuspicionFull?.Invoke();
    }
}
