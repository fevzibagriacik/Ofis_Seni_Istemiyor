using System.Collections;
using UnityEngine;

namespace OfisChibi.Gameplay
{
    // Pours one coffee (one Caffeine Dash charge). Standing still while it pours is the risk.
    public class CoffeeMachine : MonoBehaviour, IInteractable
    {
        [SerializeField] SpriteRenderer spriteRenderer;
        [SerializeField] Sprite idleSprite;
        [SerializeField] Sprite pouringSprite;
        [SerializeField] float pourTime = 1.2f;

        bool pouring;

        public void Interact(GameObject player)
        {
            var inventory = player.GetComponent<PlayerInventory>();
            if (!pouring && inventory != null) StartCoroutine(Pour(inventory));
        }

        IEnumerator Pour(PlayerInventory inventory)
        {
            pouring = true;
            spriteRenderer.sprite = pouringSprite;
            yield return new WaitForSeconds(pourTime);
            spriteRenderer.sprite = idleSprite;
            inventory.AddCaffeine();
            pouring = false;
        }
    }
}
