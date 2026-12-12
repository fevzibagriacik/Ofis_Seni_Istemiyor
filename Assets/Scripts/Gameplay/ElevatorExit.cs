using OfisChibi.Core;
using UnityEngine;

namespace OfisChibi.Gameplay
{
    // The way out. Only works once the signed form is in the player's pocket.
    [RequireComponent(typeof(Collider2D))]
    public class ElevatorExit : MonoBehaviour
    {
        void OnTriggerEnter2D(Collider2D other)
        {
            var inventory = other.GetComponentInParent<PlayerInventory>();
            if (inventory != null && inventory.HasForm) GameEvents.RaiseLevelCompleted();
        }
    }
}
