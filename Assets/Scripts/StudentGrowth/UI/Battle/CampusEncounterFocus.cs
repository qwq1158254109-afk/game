using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StudentGrowth
{
    // Stay on the existing uGUI input module. A release following a redraw must
    // not play the new card that has moved into the old pointer's slot.
    public sealed class CampusEncounterFocus : Button
    {
        internal Action<CampusEncounterFocus, bool> Preview;
        internal string Hint;
        internal int Generation;
        int pointerGeneration = -1;

        public override void OnSelect(BaseEventData data)
        {
            base.OnSelect(data);
            Preview?.Invoke(this, true);
        }

        public override void OnPointerEnter(PointerEventData data)
        {
            base.OnPointerEnter(data);
            if (IsInteractable() && EventSystem.current != null && !EventSystem.current.alreadySelecting)
                Select(); // The gold frame and the next keyboard submit must agree.
        }

        public override void OnPointerExit(PointerEventData data)
        {
            base.OnPointerExit(data);
            Preview?.Invoke(this, false);
        }

        public override void OnPointerDown(PointerEventData data)
        {
            pointerGeneration = Generation;
            base.OnPointerDown(data);
        }

        public override void OnPointerClick(PointerEventData data)
        {
            int pressed = pointerGeneration;
            pointerGeneration = -1;
            if (data.clickCount <= 1 && (pressed == -1 || pressed == Generation)) base.OnPointerClick(data);
        }

        internal void Connect(Button left, Button right, Button up, Button down)
        {
            navigation = new Navigation { mode = Navigation.Mode.Explicit,
                selectOnLeft = left, selectOnRight = right, selectOnUp = up, selectOnDown = down };
        }
    }
}
