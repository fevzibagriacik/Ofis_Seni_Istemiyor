using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OfisChibi.UI
{
    // Keyboard / gamepad menus: when this panel opens, its first visible button is selected, so the
    // arrows, WASD or the stick move between buttons and Enter / A presses them. If the selection is
    // lost (a mouse click on empty space, or a sub-panel closing) it is given back to the panel
    // opened last, so a panel on top (Kontroller) keeps the focus from the menu behind it.
    public class UiFocus : MonoBehaviour
    {
        [Tooltip("Tried in order; the first one that is visible gets the focus.")]
        [SerializeField] Selectable[] candidates;
        [Tooltip("Seconds after opening in which the first button keeps the focus, so a movement key still held from gameplay does not move it.")]
        [SerializeField] float settleTime = 0.4f;

        static readonly List<UiFocus> open = new List<UiFocus>();
        float settleUntil;

        void OnEnable()
        {
            open.Add(this);
            settleUntil = Time.unscaledTime + settleTime; // unscaled: the game may be paused or over
            Focus();
        }

        void OnDisable() => open.Remove(this);

        void Update()
        {
            if (open[open.Count - 1] != this) return;
            var events = EventSystem.current;
            if (events == null) return;
            var selected = events.currentSelectedGameObject;
            // The top panel owns the focus: nothing selected, a hidden button, or a button of the
            // menu behind it -> take it back.
            if (selected == null || !selected.activeInHierarchy || !selected.transform.IsChildOf(transform)
                || Time.unscaledTime < settleUntil) Focus();
        }

        void Focus()
        {
            var events = EventSystem.current;
            if (events == null) return;
            foreach (var candidate in candidates)
            {
                // activeInHierarchy, not isActiveAndEnabled: inside OnEnable the children are active
                // but have not run their own OnEnable yet.
                if (candidate != null && candidate.gameObject.activeInHierarchy && candidate.enabled && candidate.interactable)
                {
                    events.SetSelectedGameObject(candidate.gameObject);
                    return;
                }
            }
        }
    }
}
