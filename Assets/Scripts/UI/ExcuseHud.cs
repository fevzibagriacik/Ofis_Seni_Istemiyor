using OfisChibi.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace OfisChibi.UI
{
    // Excuse note counter next to its icon.
    public class ExcuseHud : MonoBehaviour
    {
        [SerializeField] PlayerInventory inventory;
        [SerializeField] Text label;

        void OnEnable() { inventory.ExcusesChanged += Show; Show(inventory.Excuses); }
        void OnDisable() => inventory.ExcusesChanged -= Show;

        void Show(int count) => label.text = "×" + count;
    }
}
