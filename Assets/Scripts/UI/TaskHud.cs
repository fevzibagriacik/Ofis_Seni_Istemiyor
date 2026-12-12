using OfisChibi.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace OfisChibi.UI
{
    // The form icon: faded until the signed form is picked up.
    public class TaskHud : MonoBehaviour
    {
        [SerializeField] PlayerInventory inventory;
        [SerializeField] Image icon;
        [SerializeField] float fadedAlpha = 0.3f;

        void OnEnable() { inventory.FormCollected += Show; SetAlpha(inventory.HasForm ? 1f : fadedAlpha); }
        void OnDisable() => inventory.FormCollected -= Show;

        void Show() => SetAlpha(1f);

        void SetAlpha(float a)
        {
            var c = icon.color;
            c.a = a;
            icon.color = c;
        }
    }
}
