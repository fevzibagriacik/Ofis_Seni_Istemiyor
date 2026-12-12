using System;
using UnityEngine;

namespace OfisChibi.Gameplay
{
    // Kat 2: the locked glass door of the general manager's room.
    // The wall button opens it for a few seconds. It never closes on the player, and it lets the
    // player out from the inside (so nobody gets locked in the room).
    public class SecurityDoor : MonoBehaviour
    {
        [SerializeField] SpriteRenderer spriteRenderer;
        [SerializeField] Collider2D blocker;
        [SerializeField] Sprite lockedSprite;
        [SerializeField] Sprite openSprite;
        [Tooltip("Within this distance the door stays open for the player.")]
        [SerializeField] float keepOpenDistance = 1.2f;

        Transform player;
        float openUntil;

        public bool IsOpen { get; private set; }
        public event Action Opened;

        void Start()
        {
            var inventory = FindAnyObjectByType<PlayerInventory>(); // found once
            if (inventory != null) player = inventory.transform;
            SetOpen(false);
        }

        public void OpenFor(float seconds)
        {
            openUntil = Time.time + seconds;
            if (!IsOpen) { SetOpen(true); Opened?.Invoke(); }
        }

        void Update()
        {
            bool playerNear = player != null && Vector2.Distance(player.position, transform.position) < keepOpenDistance;
            bool playerInside = player != null && player.position.y > transform.position.y; // the room is north of the door

            if (!IsOpen && playerNear && playerInside) OpenFor(1f);          // exit from the inside
            else if (IsOpen && Time.time > openUntil && !playerNear) SetOpen(false);
        }

        void SetOpen(bool open)
        {
            IsOpen = open;
            blocker.enabled = !open;
            spriteRenderer.sprite = open ? openSprite : lockedSprite;
        }
    }
}
