using System;
using OfisChibi.Core;
using UnityEngine;

namespace OfisChibi.Gameplay
{
    // The way out of a level (Kat 1: elevator, Kat 2: emergency exit).
    // Works only once the level's goal item is in the player's pocket; then it shows its "open" picture.
    [RequireComponent(typeof(Collider2D))]
    public class LevelExit : MonoBehaviour
    {
        [SerializeField] SpriteRenderer spriteRenderer;
        [Tooltip("Optional: pictures for locked / open (emergency exit). Leave empty to keep one picture.")]
        [SerializeField] Sprite lockedSprite;
        [SerializeField] Sprite openSprite;

        PlayerInventory inventory;

        public event Action Unlocked; // for sound

        void Start()
        {
            inventory = FindAnyObjectByType<PlayerInventory>(); // found once
            if (inventory == null) return;
            inventory.FormCollected += Unlock;
            if (lockedSprite != null) spriteRenderer.sprite = inventory.HasForm ? openSprite : lockedSprite;
        }

        void OnDestroy()
        {
            if (inventory != null) inventory.FormCollected -= Unlock;
        }

        void Unlock()
        {
            if (openSprite == null) return; // an exit without pictures (Kat 1 elevator) has nothing to show
            spriteRenderer.sprite = openSprite;
            Unlocked?.Invoke();
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            var visitor = other.GetComponentInParent<PlayerInventory>();
            if (visitor != null && visitor.HasForm) GameEvents.RaiseLevelCompleted();
        }
    }
}
