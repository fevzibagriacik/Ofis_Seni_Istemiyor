using OfisChibi.Core;
using UnityEngine;

namespace OfisChibi.CameraRig
{
    // A short shake when the player is caught. CameraFollow adds Offset on top of its smooth position.
    public class CameraShake : MonoBehaviour
    {
        [SerializeField] float strength = 0.25f;
        [SerializeField] float duration = 0.35f;

        float timeLeft;

        public Vector3 Offset { get; private set; }

        void OnEnable() => GameEvents.PlayerCaught += OnCaught;
        void OnDisable() => GameEvents.PlayerCaught -= OnCaught;

        void OnCaught(GameObject npc) => Shake();

        public void Shake() => timeLeft = duration;

        void Update()
        {
            if (timeLeft <= 0f) { Offset = Vector3.zero; return; }
            timeLeft -= Time.unscaledDeltaTime;
            float fadeOut = timeLeft / duration; // strongest at the start
            Offset = (Vector3)(Random.insideUnitCircle * strength * fadeOut);
        }
    }
}
