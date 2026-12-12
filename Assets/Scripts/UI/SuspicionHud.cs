using OfisChibi.Core;
using UnityEngine;
using UnityEngine.UI;

namespace OfisChibi.UI
{
    // Suspicion / patience bar. The meter tells it when the value changes.
    public class SuspicionHud : MonoBehaviour
    {
        [SerializeField] SuspicionMeter meter;
        [SerializeField] Image fill;

        void OnEnable() { meter.Changed += Show; Show(meter.Normalized); }
        void OnDisable() => meter.Changed -= Show;

        void Show(float normalized) => fill.fillAmount = normalized;
    }
}
