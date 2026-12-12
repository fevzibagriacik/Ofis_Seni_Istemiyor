using System.Collections;
using OfisChibi.Characters;
using OfisChibi.Core;
using OfisChibi.Player;
using UnityEngine;

namespace OfisChibi.Gameplay
{
    // Caught but not yet fired: the player flinches (Hit animation), then is sent back
    // to the elevator lobby where the level started.
    public class PlayerRespawn : MonoBehaviour
    {
        [SerializeField] PlayerBusyFake busyFake;
        [SerializeField] PlayerMovement movement;
        [SerializeField] CharacterAnimator characterAnimator;
        [SerializeField] float flinchTime = 0.6f;

        Vector2 start;
        Rigidbody2D body;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            start = body.position;
        }

        void OnEnable() => GameEvents.PlayerCaught += OnCaught;
        void OnDisable() => GameEvents.PlayerCaught -= OnCaught;

        void OnCaught(GameObject npc) => StartCoroutine(SendBack());

        IEnumerator SendBack()
        {
            busyFake.End();
            movement.Locked = true;
            characterAnimator.PlayHit();
            yield return new WaitForSeconds(flinchTime);

            body.position = start;
            body.linearVelocity = Vector2.zero;
            movement.Locked = false;
        }
    }
}
