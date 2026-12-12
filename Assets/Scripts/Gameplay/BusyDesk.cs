using UnityEngine;

namespace OfisChibi.Gameplay
{
    // Meşgul Taklidi: sit at a free desk and look busy. The screen switches to the "busy" chart.
    public class BusyDesk : MonoBehaviour, IInteractable
    {
        [SerializeField] SpriteRenderer spriteRenderer;
        [SerializeField] Sprite idleSprite;
        [SerializeField] Sprite busySprite;
        [Tooltip("Where the player stands while faking work, relative to the desk.")]
        [SerializeField] Vector2 seatOffset = new Vector2(0f, -0.35f);

        public Vector2 Seat => (Vector2)transform.position + seatOffset;

        public void Interact(GameObject player) => player.GetComponent<PlayerBusyFake>()?.Begin(this);

        public void SetBusy(bool busy) => spriteRenderer.sprite = busy ? busySprite : idleSprite;
    }
}
