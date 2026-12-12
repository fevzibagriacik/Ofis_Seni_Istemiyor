using System;
using System.Collections;
using OfisChibi.AI;
using UnityEngine;

namespace OfisChibi.Gameplay
{
    // Microwave (Mikrodalga DİNG!) and copier (Fotokopi Yemi): start it, walk away,
    // and when it goes off every NPC in earshot comes to look.
    public class NoisyDevice : MonoBehaviour, IInteractable
    {
        [SerializeField] NoisyDeviceConfig config;
        [SerializeField] SpriteRenderer spriteRenderer;
        [SerializeField] Sprite idleSprite;
        [SerializeField] Sprite runningSprite;
        [SerializeField] Sprite alertSprite;     // "ding" or "jammed"

        bool busy;

        public event Action Started;             // for sound
        public event Action<Vector2> WentOff;    // for sound and effects
        public NoisyDeviceConfig Config => config;

        public void Interact(GameObject player)
        {
            if (!busy) StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            busy = true;
            spriteRenderer.sprite = runningSprite;
            Started?.Invoke();
            yield return new WaitForSeconds(config.runTime);

            spriteRenderer.sprite = alertSprite;
            NoiseBus.Emit(transform.position, config.noiseRadius);
            WentOff?.Invoke(transform.position);
            yield return new WaitForSeconds(config.alertTime);

            spriteRenderer.sprite = idleSprite;
            yield return new WaitForSeconds(config.cooldown);
            busy = false;
        }
    }
}
