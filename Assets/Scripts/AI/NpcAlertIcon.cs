using UnityEngine;

namespace OfisChibi.AI
{
    // Shows "?" over the NPC's head while investigating and "!" while chasing.
    // Updates only when the state changes (event), not every frame.
    public class NpcAlertIcon : MonoBehaviour
    {
        [SerializeField] NpcBrain brain;
        [SerializeField] SpriteRenderer icon;
        [SerializeField] Sprite suspicious;   // "?"
        [SerializeField] Sprite alert;        // "!"

        void OnEnable() => brain.StateChanged += Show;
        void OnDisable() => brain.StateChanged -= Show;

        void Show(NpcStateId state)
        {
            icon.sprite = state == NpcStateId.Chase ? alert : state == NpcStateId.Investigate ? suspicious : null;
            icon.enabled = icon.sprite != null;
        }
    }
}
