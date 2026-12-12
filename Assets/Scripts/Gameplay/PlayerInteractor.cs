using System.Collections.Generic;
using OfisChibi.Player;
using UnityEngine;

namespace OfisChibi.Gameplay
{
    // When Interact is pressed, uses the closest interactable object within reach.
    // No on-screen prompt: the player discovers what can be used by walking up and trying (project rule).
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] PlayerInputReader input;
        [SerializeField] PlayerAbilityConfig config;
        [Tooltip("Layers of usable objects (Props, Triggers).")]
        [SerializeField] LayerMask interactableLayers;

        readonly List<Collider2D> nearby = new List<Collider2D>();

        void OnEnable() => input.InteractPressed += TryInteract;
        void OnDisable() => input.InteractPressed -= TryInteract;

        void TryInteract()
        {
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = interactableLayers, useTriggers = true };
            int count = Physics2D.OverlapCircle(transform.position, config.interactRadius, filter, nearby);

            IInteractable best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var interactable = nearby[i].GetComponentInParent<IInteractable>();
                if (interactable == null) continue;
                float d = Vector2.Distance(transform.position, nearby[i].ClosestPoint(transform.position));
                if (d < bestDistance) { best = interactable; bestDistance = d; }
            }
            best?.Interact(gameObject);
        }
    }
}
