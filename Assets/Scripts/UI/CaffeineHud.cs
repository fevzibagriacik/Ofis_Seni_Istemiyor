using OfisChibi.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace OfisChibi.UI
{
    // Caffeine bar: one segment per coffee in the pocket. Updated only when the count changes.
    public class CaffeineHud : MonoBehaviour
    {
        [SerializeField] PlayerInventory inventory;
        [SerializeField] PlayerAbilityConfig config;
        [SerializeField] Image fill;

        void OnEnable() { inventory.CaffeineChanged += Show; Show(inventory.Caffeine); }
        void OnDisable() => inventory.CaffeineChanged -= Show;

        void Show(int count) => fill.fillAmount = (float)count / config.maxCaffeine;
    }
}
