using OfisChibi.Gameplay;
using UnityEngine;

namespace OfisChibi.Feedback
{
    // Particle effects driven by gameplay events: dust when dashing, sparkles on pickup,
    // a sound-wave ring where a device goes off.
    public class GameplayVfx : MonoBehaviour
    {
        [SerializeField] PlayerInventory inventory;
        [SerializeField] CaffeineDash dash;
        [SerializeField] ParticleSystem dustPuff;
        [SerializeField] ParticleSystem pickupSparkle;
        [SerializeField] ParticleSystem soundWave;

        void Start()
        {
            foreach (var device in FindObjectsByType<NoisyDevice>(FindObjectsSortMode.None))
                device.WentOff += at => Spawn(soundWave, at + Vector2.up * 0.8f);
        }

        void OnEnable()
        {
            inventory.ItemAdded += OnItem;
            dash.Dashed += OnDash;
        }

        void OnDisable()
        {
            inventory.ItemAdded -= OnItem;
            dash.Dashed -= OnDash;
        }

        void OnItem(PickupKind kind) => Spawn(pickupSparkle, (Vector2)inventory.transform.position + Vector2.up * 0.6f);
        void OnDash() => Spawn(dustPuff, dash.transform.position);

        // Each effect is a prefab that plays once and destroys itself (Stop Action = Destroy).
        static void Spawn(ParticleSystem prefab, Vector2 at)
        {
            if (prefab != null) Instantiate(prefab, at, Quaternion.identity);
        }
    }
}
