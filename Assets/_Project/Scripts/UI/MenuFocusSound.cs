using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace LastMinute
{
    public sealed class MenuFocusSound : MonoBehaviour, IPointerEnterHandler
    {
        internal WorkshopUI ui;

        public void OnPointerEnter(PointerEventData pointer)
        {
            // Touch synthesizes a pointer enter and a click for a single tap.
            if (pointer is ExtendedPointerEventData data && data.device is Touchscreen) return;
            ui.FocusTick();
        }
    }
}
