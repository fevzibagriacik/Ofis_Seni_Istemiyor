using System;
using System.Collections;
using OfisChibi.AI;
using UnityEngine;

namespace OfisChibi.Gameplay
{
    // Kat 2: the wall button. Opens the security door for a while and beeps;
    // NPCs who hear the beep come to look (the player's window to run for the door).
    public class SecurityButton : MonoBehaviour, IInteractable
    {
        [SerializeField] SecurityDoor door;
        [SerializeField] SpriteRenderer spriteRenderer;
        [SerializeField] Sprite offSprite;
        [SerializeField] Sprite onSprite;
        [SerializeField] float openSeconds = 12f;
        [SerializeField] float beepRadius = 7f;

        bool pressed;

        public event Action Pressed; // for sound

        public void Interact(GameObject player)
        {
            if (pressed) return;
            StartCoroutine(Press());
        }

        IEnumerator Press()
        {
            pressed = true;
            spriteRenderer.sprite = onSprite;
            door.OpenFor(openSeconds);
            NoiseBus.Emit(transform.position, beepRadius);
            Pressed?.Invoke();
            yield return new WaitForSeconds(openSeconds);
            spriteRenderer.sprite = offSprite;
            pressed = false;
        }
    }
}
