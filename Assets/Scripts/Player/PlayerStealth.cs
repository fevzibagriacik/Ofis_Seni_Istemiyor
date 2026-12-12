using UnityEngine;

namespace OfisChibi.Player
{
    // The player's stealth status, read by NPC eyes.
    // IsBusyFaking is switched on by the desk interaction (Meşgul Taklidi), added later.
    public class PlayerStealth : MonoBehaviour
    {
        public bool IsBusyFaking { get; set; }
    }
}
