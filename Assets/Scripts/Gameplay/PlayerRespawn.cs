using OfisChibi.Core;
using UnityEngine;

namespace OfisChibi.Gameplay
{
    // Caught but not yet fired: the player is sent back to the elevator lobby where the level started.
    public class PlayerRespawn : MonoBehaviour
    {
        [SerializeField] PlayerBusyFake busyFake;

        Vector2 start;
        Rigidbody2D body;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            start = body.position;
        }

        void OnEnable() => GameEvents.PlayerCaught += OnCaught;
        void OnDisable() => GameEvents.PlayerCaught -= OnCaught;

        void OnCaught(GameObject npc)
        {
            busyFake.End();
            body.position = start;
            body.linearVelocity = Vector2.zero;
        }
    }
}
