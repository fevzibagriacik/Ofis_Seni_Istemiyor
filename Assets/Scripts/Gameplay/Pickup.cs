using UnityEngine;

namespace OfisChibi.Gameplay
{
    public enum PickupKind { Caffeine, Excuse, Form }

    // Coffee cup, excuse note or the signature form lying on the floor. Walk over it to take it.
    // If the pocket is full it stays where it is.
    [RequireComponent(typeof(Collider2D))]
    public class Pickup : MonoBehaviour
    {
        [SerializeField] PickupKind kind;

        void OnTriggerEnter2D(Collider2D other)
        {
            var inventory = other.GetComponentInParent<PlayerInventory>();
            if (inventory == null) return;

            bool taken = kind switch
            {
                PickupKind.Caffeine => inventory.AddCaffeine(),
                PickupKind.Excuse => inventory.AddExcuse(),
                _ => Take(inventory),
            };
            if (taken) gameObject.SetActive(false);
        }

        static bool Take(PlayerInventory inventory)
        {
            inventory.CollectForm();
            return true;
        }
    }
}
