using UnityEngine;

namespace OfisChibi.Gameplay
{
    // Anything the player can use with the Interact key (desk, microwave, copier, coffee machine).
    public interface IInteractable
    {
        void Interact(GameObject player);
    }
}
